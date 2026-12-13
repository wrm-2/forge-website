using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Forge.Desktop;

public sealed class ForgeAuthService
{
    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(35)
    };

    private readonly string _settingsPath;
    private readonly string? _supabaseUrl;
    private readonly string? _publishableKey;

    public bool IsConfigured { get; }
    public string? CurrentAccessToken { get; private set; }
    public string? CurrentRefreshToken { get; private set; }
    public string ConfigurationMessage =>
        "FORGE sign-in has not been connected on this computer yet.\n\n" +
        "Follow the beginner setup guide at:\n" +
        "https://github.com/wrm-2/forge-website/blob/main/engine-prototype/AUTH_SETUP.md\n\n" +
        "Then add your Supabase Project URL and publishable key to:\n" + _settingsPath +
        "\n\nFor Google sign-in, enable the Google provider in Supabase. " +
        "For email sign-in, enable Email in Supabase Auth. The built-in test mailer only sends to organization team addresses. " +
        "Never put a Google client secret, SMTP password, or service_role / sb_secret key in this file.";

    public ForgeAuthService()
    {
        var configDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FORGE");
        _settingsPath = Path.Combine(configDirectory, "auth-settings.json");

        try
        {
            Directory.CreateDirectory(configDirectory);
            if (!File.Exists(_settingsPath))
            {
                var example = new AuthSettings();
                File.WriteAllText(
                    _settingsPath,
                    JsonSerializer.Serialize(example, new JsonSerializerOptions { WriteIndented = true }));
            }

            var settings = JsonSerializer.Deserialize<AuthSettings>(File.ReadAllText(_settingsPath));
            _supabaseUrl = Environment.GetEnvironmentVariable("FORGE_SUPABASE_URL") ?? settings?.SupabaseUrl;
            _publishableKey = Environment.GetEnvironmentVariable("FORGE_SUPABASE_PUBLISHABLE_KEY") ?? settings?.SupabasePublishableKey;

            IsConfigured =
                Uri.TryCreate(_supabaseUrl, UriKind.Absolute, out var baseUri) &&
                baseUri.Scheme == Uri.UriSchemeHttps &&
                !string.IsNullOrWhiteSpace(_publishableKey) &&
                !_publishableKey.Contains("service_role", StringComparison.OrdinalIgnoreCase) &&
                !_publishableKey.StartsWith("sb_secret_", StringComparison.OrdinalIgnoreCase);

            if (IsConfigured)
                _supabaseUrl = baseUri!.ToString().TrimEnd('/');
        }
        catch
        {
            IsConfigured = false;
        }
    }

    public async Task<ForgeAuthUser> SignInWithEmailLinkAsync(string email)
    {
        EnsureConfigured();

        // Keep the temporary callback listener bound for the entire sign-in so
        // another local process cannot claim the selected port.
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var state = Base64UrlEncode(RandomNumberGenerator.GetBytes(24));
        var redirectUri = $"http://127.0.0.1:{port}/auth/callback/?state={state}";

        try
        {
            var otpPath = "/auth/v1/otp?redirect_to=" + Uri.EscapeDataString(redirectUri);
            await SendRequestAsync(otpPath, new { email, create_user = true });

            // Supabase's default email templates send a clickable link. After
            // verification, the browser returns the session in its URL fragment.
            var sessionFragment = await WaitForEmailCallbackAsync(listener, state);
            var sessionValues = ParseQuery(sessionFragment);

            if (!sessionValues.TryGetValue("access_token", out var accessToken) ||
                string.IsNullOrWhiteSpace(accessToken) ||
                !sessionValues.TryGetValue("refresh_token", out var refreshToken) ||
                string.IsNullOrWhiteSpace(refreshToken))
            {
                throw new InvalidOperationException(
                    "The email link opened, but Supabase did not return a complete sign-in session. Please request a new link.");
            }

            CurrentAccessToken = accessToken;
            CurrentRefreshToken = refreshToken;
            return await FetchSignedInUserAsync(accessToken);
        }
        catch (TimeoutException ex)
        {
            throw new InvalidOperationException(
                "The sign-in link wasn't opened in time. Return to FORGE and try again.", ex);
        }
        finally
        {
            listener.Stop();
        }
    }

    private async Task EnsureGoogleProviderEnabledAsync()
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get, new Uri(_supabaseUrl! + "/auth/v1/settings"));
        request.Headers.TryAddWithoutValidation("apikey", _publishableKey);

        using var response = await Http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                "FORGE couldn't check Google sign-in availability in Supabase. Please review the project settings and try again.");
        }

        var responseText = await response.Content.ReadAsStringAsync();
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(responseText);
        }
        catch (JsonException)
        {
            throw new InvalidOperationException(
                "Supabase returned an unexpected response while FORGE checked Google sign-in settings.");
        }

        using (document)
        {
            var root = document.RootElement;
            var enabled =
                root.TryGetProperty("external", out var external) &&
                external.TryGetProperty("google", out var google) &&
                google.ValueKind == JsonValueKind.True;

            if (!enabled)
            {
                throw new InvalidOperationException(
                    "Google sign-in is not enabled for this FORGE project yet. In Supabase, open Authentication → Sign In / Providers → Google, enable it, and add the Google OAuth Client ID and Client Secret. Use the callback URL shown on that Supabase page in your Google Cloud OAuth client.");
            }
        }
    }

    public async Task<ForgeAuthUser> SignInWithGoogleAsync()
    {
        EnsureConfigured();
        await EnsureGoogleProviderEnabledAsync();

        // Bind the listener first so the selected loopback port cannot be claimed
        // by another local process between selecting it and starting the listener.
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        var redirectUri = $"http://127.0.0.1:{port}/auth/callback/";
        var verifier = Base64UrlEncode(RandomNumberGenerator.GetBytes(48));
        var challenge = Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));

        var authorizeUrl =
            $"{_supabaseUrl}/auth/v1/authorize" +
            $"?provider=google" +
            $"&redirect_to={Uri.EscapeDataString(redirectUri)}" +
            $"&code_challenge={Uri.EscapeDataString(challenge)}" +
            "&code_challenge_method=s256";

        try
        {
            Process.Start(new ProcessStartInfo(authorizeUrl) { UseShellExecute = true });

            using var client = await listener.AcceptTcpClientAsync()
                .WaitAsync(TimeSpan.FromMinutes(5));

            var callback = await ReadCallbackAsync(client, port);
            if (!string.IsNullOrWhiteSpace(callback.Error))
                throw new InvalidOperationException(callback.Error);

            if (string.IsNullOrWhiteSpace(callback.Code))
                throw new InvalidOperationException("Google sign-in did not return an authorization code.");

            using var document = await SendForJsonAsync(
                "/auth/v1/token?grant_type=pkce",
                new { auth_code = callback.Code, code_verifier = verifier });

            return ParseAuthUser(document.RootElement);
        }
        catch (TimeoutException ex)
        {
            throw new InvalidOperationException("Google sign-in timed out. Please try again.", ex);
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            throw new InvalidOperationException("FORGE couldn't open your default browser for Google sign-in.", ex);
        }
        finally
        {
            listener.Stop();
        }
    }

    private async Task<string> WaitForEmailCallbackAsync(TcpListener listener, string expectedState)
    {
        using var callbackClient = await listener.AcceptTcpClientAsync()
            .WaitAsync(TimeSpan.FromMinutes(10));

        var callbackRequest = await ReadHttpRequestAsync(callbackClient);
        if (!string.Equals(callbackRequest.Method, "GET", StringComparison.Ordinal) ||
            !string.Equals(new Uri("http://127.0.0.1" + callbackRequest.Target).AbsolutePath,
                "/auth/callback/", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The email sign-in callback wasn't recognized. Please request a new link.");
        }

        var callbackUri = new Uri("http://127.0.0.1" + callbackRequest.Target);
        var callbackQuery = ParseQuery(callbackUri.Query);
        if (!callbackQuery.TryGetValue("state", out var returnedState) ||
            !string.Equals(returnedState, expectedState, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The email sign-in callback could not be verified. Please request a new link.");
        }

        await WriteHttpResponseAsync(callbackClient, CreateEmailCallbackPage());

        using var completionClient = await listener.AcceptTcpClientAsync()
            .WaitAsync(TimeSpan.FromMinutes(2));
        var completionRequest = await ReadHttpRequestAsync(completionClient);

        if (!string.Equals(completionRequest.Method, "POST", StringComparison.Ordinal) ||
            !string.Equals(new Uri("http://127.0.0.1" + completionRequest.Target).AbsolutePath,
                "/auth/complete", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The browser didn't return the email sign-in session to FORGE.");
        }

        var form = ParseQuery(completionRequest.Body);
        if (!form.TryGetValue("state", out var postedState) ||
            !string.Equals(postedState, expectedState, StringComparison.Ordinal) ||
            !form.TryGetValue("session", out var session) ||
            string.IsNullOrWhiteSpace(session))
        {
            throw new InvalidOperationException("The email sign-in response was incomplete. Please request a new link.");
        }

        await WriteHttpResponseAsync(completionClient, """
            <!doctype html>
            <html lang="en"><head><meta charset="utf-8"><title>FORGE sign-in complete</title></head>
            <body style="font-family:Segoe UI,Arial,sans-serif;background:#0b0d10;color:#f0f2f4;padding:48px">
            <h2>Sign-in complete</h2><p>You can close this tab and return to FORGE.</p>
            </body></html>
            """);

        return session;
    }

    private static string CreateEmailCallbackPage() => """
        <!doctype html>
        <html lang="en">
        <head><meta charset="utf-8"><title>FORGE sign-in</title></head>
        <body style="font-family:Segoe UI,Arial,sans-serif;background:#0b0d10;color:#f0f2f4;padding:48px">
        <h2>Finishing FORGE sign-in</h2><p id="status">Please keep this tab open for a moment.</p>
        <script>
        (async () => {
          const session = window.location.hash.substring(1);
          const state = new URLSearchParams(window.location.search).get('state') || '';
          const status = document.getElementById('status');
          if (!session || !state) {
            status.textContent = 'The sign-in response was incomplete. Return to FORGE and try again.';
            return;
          }
          try {
            const response = await fetch('/auth/complete', {
              method: 'POST',
              headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
              body: new URLSearchParams({ state, session }).toString()
            });
            if (!response.ok) throw new Error('Callback failed');
            status.textContent = 'Sign-in complete. You can close this tab and return to FORGE.';
          } catch {
            status.textContent = 'FORGE could not receive the sign-in response. Return to the app and try again.';
          }
        })();
        </script>
        </body></html>
        """;

    private static async Task<(string Method, string Target, string Body)> ReadHttpRequestAsync(TcpClient client)
    {
        using var reader = new StreamReader(
            client.GetStream(), Encoding.ASCII, false, 1024, leaveOpen: true);

        var requestLine = await reader.ReadLineAsync();
        var parts = requestLine?.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts is null || parts.Length < 2)
            throw new InvalidOperationException("The browser returned an invalid sign-in response.");

        var contentLength = 0;
        string? header;
        while (!string.IsNullOrEmpty(header = await reader.ReadLineAsync()))
        {
            var separator = header.IndexOf(':');
            if (separator > 0 &&
                string.Equals(header[..separator].Trim(), "Content-Length", StringComparison.OrdinalIgnoreCase))
            {
                int.TryParse(header[(separator + 1)..].Trim(), out contentLength);
            }
        }

        if (contentLength < 0 || contentLength > 65536)
            throw new InvalidOperationException("The browser returned an invalid sign-in response.");

        var bodyBuffer = new char[contentLength];
        var offset = 0;
        while (offset < contentLength)
        {
            var read = await reader.ReadAsync(bodyBuffer, offset, contentLength - offset);
            if (read == 0)
                break;
            offset += read;
        }

        return (parts[0], parts[1], new string(bodyBuffer, 0, offset));
    }

    private static async Task WriteHttpResponseAsync(TcpClient client, string html)
    {
        var body = Encoding.UTF8.GetBytes(html);
        var header = Encoding.ASCII.GetBytes(
            "HTTP/1.1 200 OK\r\n" +
            "Content-Type: text/html; charset=utf-8\r\n" +
            "Cache-Control: no-store\r\n" +
            "Connection: close\r\n" +
            $"Content-Length: {body.Length}\r\n\r\n");

        var stream = client.GetStream();
        await stream.WriteAsync(header);
        await stream.WriteAsync(body);
        await stream.FlushAsync();
    }

    private async Task<ForgeAuthUser> FetchSignedInUserAsync(string accessToken)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get, new Uri(_supabaseUrl! + "/auth/v1/user"));
        request.Headers.TryAddWithoutValidation("apikey", _publishableKey);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await Http.SendAsync(request);
        var responseText = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(ExtractErrorMessage(responseText, response.StatusCode));

        using var document = JsonDocument.Parse(responseText);
        var root = document.RootElement;
        var email = root.TryGetProperty("email", out var emailValue) ? emailValue.GetString() : null;
        var id = root.TryGetProperty("id", out var idValue) ? idValue.GetString() : null;

        if (string.IsNullOrWhiteSpace(email))
            throw new InvalidOperationException("Supabase signed you in but did not return an email address.");

        return new ForgeAuthUser(email, id ?? string.Empty);
    }

    private async Task<(string? Code, string? Error)> ReadCallbackAsync(TcpClient client, int port)
    {
        using var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.ASCII, false, 1024, leaveOpen: true);

        var requestLine = await reader.ReadLineAsync();
        string? header;
        while (!string.IsNullOrEmpty(header = await reader.ReadLineAsync()))
        {
            // Consume the HTTP headers before writing the response.
        }

        var parts = requestLine?.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts is null || parts.Length < 2 || !string.Equals(parts[0], "GET", StringComparison.Ordinal))
            throw new InvalidOperationException("The sign-in callback was not a valid browser response.");

        var callbackUri = new Uri($"http://127.0.0.1:{port}{parts[1]}");
        if (!string.Equals(callbackUri.AbsolutePath, "/auth/callback/", StringComparison.Ordinal))
            throw new InvalidOperationException("The sign-in callback path was not recognized.");

        var responseHtml = "<!doctype html><html><head><meta charset='utf-8'><title>FORGE sign-in</title></head>" +
                           "<body style='font-family:Segoe UI,Arial;background:#0b0d10;color:#f0f2f4;padding:48px'>" +
                           "<h2>Google account verified</h2><p>Return to FORGE. The app is still completing sign-in.</p></body></html>";
        var body = Encoding.UTF8.GetBytes(responseHtml);
        var responseHeader = Encoding.ASCII.GetBytes(
            "HTTP/1.1 200 OK\r\nContent-Type: text/html; charset=utf-8\r\nConnection: close\r\n" +
            $"Content-Length: {body.Length}\r\n\r\n");

        await stream.WriteAsync(responseHeader);
        await stream.WriteAsync(body);
        await stream.FlushAsync();

        var query = ParseQuery(callbackUri.Query);
        query.TryGetValue("code", out var code);
        query.TryGetValue("error_description", out var errorDescription);
        query.TryGetValue("error", out var error);

        var errorMessage = !string.IsNullOrWhiteSpace(errorDescription)
            ? errorDescription
            : error is not null ? $"Google sign-in failed: {error}" : null;

        return (code, errorMessage);
    }

    private async Task SendRequestAsync(string path, object payload)
    {
        using var request = CreateRequest(path, payload);
        using var response = await Http.SendAsync(request);
        var responseText = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(ExtractErrorMessage(responseText, response.StatusCode));
    }

    private async Task<JsonDocument> SendForJsonAsync(string path, object payload)
    {
        using var request = CreateRequest(path, payload);
        using var response = await Http.SendAsync(request);
        var responseText = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(ExtractErrorMessage(responseText, response.StatusCode));

        try
        {
            return JsonDocument.Parse(responseText);
        }
        catch (JsonException)
        {
            throw new InvalidOperationException("The account service returned an unexpected response. Please try again.");
        }
    }

    private HttpRequestMessage CreateRequest(string path, object payload)
    {
        EnsureConfigured();

        var request = new HttpRequestMessage(HttpMethod.Post, new Uri(_supabaseUrl! + path));
        request.Headers.TryAddWithoutValidation("apikey", _publishableKey);
        request.Content = new StringContent(
            JsonSerializer.Serialize(payload),
            Encoding.UTF8,
            "application/json");
        return request;
    }

    private ForgeAuthUser ParseAuthUser(JsonElement root)
    {
        if (!root.TryGetProperty("user", out var user))
            throw new InvalidOperationException("The account service did not return a signed-in user.");

        var email = user.TryGetProperty("email", out var emailValue)
            ? emailValue.GetString()
            : null;
        var id = user.TryGetProperty("id", out var idValue)
            ? idValue.GetString()
            : null;

        if (string.IsNullOrWhiteSpace(email))
            throw new InvalidOperationException("The account service did not return an email address.");

        CurrentAccessToken = root.TryGetProperty("access_token", out var accessToken)
            ? accessToken.GetString()
            : null;
        CurrentRefreshToken = root.TryGetProperty("refresh_token", out var refreshToken)
            ? refreshToken.GetString()
            : null;

        return new ForgeAuthUser(email, id ?? string.Empty);
    }

    private static string ExtractErrorMessage(string responseText, HttpStatusCode statusCode)
    {
        if (responseText.Contains("Unsupported provider", StringComparison.OrdinalIgnoreCase))
        {
            return "Google sign-in is not enabled for this FORGE project yet. In Supabase, open Authentication → Sign In / Providers → Google, enable the provider, and add the Google OAuth Client ID and Client Secret. Keep the client secret only in Supabase.";
        }

        try
        {
            using var document = JsonDocument.Parse(responseText);
            var root = document.RootElement;
            foreach (var property in new[] { "msg", "message", "error_description", "error", "error_code", "code", "details", "hint" })
            {
                if (root.TryGetProperty(property, out var value) &&
                    value.ValueKind == JsonValueKind.String &&
                    !string.IsNullOrWhiteSpace(value.GetString()))
                    return value.GetString()!;
            }
        }
        catch (JsonException)
        {
            // Use a generic error when the service response is not JSON.
        }

        var detail = responseText.Trim();
        if (detail.Length > 350)
            detail = detail[..350] + "...";
        if (!string.IsNullOrWhiteSpace(detail))
            return $"The sign-in service returned an error ({(int)statusCode}): {detail}";
        return $"The sign-in service returned an error ({(int)statusCode}). Please try again.";
    }

    private void EnsureConfigured()
    {
        if (!IsConfigured)
            throw new InvalidOperationException(ConfigurationMessage);
    }

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static System.Collections.Generic.Dictionary<string, string> ParseQuery(string query)
    {
        var values = new System.Collections.Generic.Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in query.TrimStart('?', '#').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            var key = Uri.UnescapeDataString(parts[0].Replace("+", " "));
            var value = parts.Length > 1 ? Uri.UnescapeDataString(parts[1].Replace("+", " ")) : string.Empty;
            values[key] = value;
        }

        return values;
    }

    private sealed class AuthSettings
    {
        public AuthSettings() { }
        public string SupabaseUrl { get; set; } = string.Empty;
        public string SupabasePublishableKey { get; set; } = string.Empty;
    }
}

public sealed record ForgeAuthUser(string Email, string UserId);
