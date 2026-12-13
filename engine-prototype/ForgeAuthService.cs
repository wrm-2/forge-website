using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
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
        "For email sign-in, configure the email templates and a sender. " +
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

    public async Task SendEmailCodeAsync(string email)
    {
        EnsureConfigured();

        await SendRequestAsync(
            "/auth/v1/otp",
            new { email, create_user = true });
    }

    public async Task<ForgeAuthUser> VerifyEmailCodeAsync(string email, string code)
    {
        EnsureConfigured();

        using var document = await SendForJsonAsync(
            "/auth/v1/verify",
            new { email, token = code, type = "email" });

        return ParseAuthUser(document.RootElement);
    }

    public async Task<ForgeAuthUser> SignInWithGoogleAsync()
    {
        EnsureConfigured();

        // Bind the listener first so the selected loopback port cannot be claimed
        // by another local process between selecting it and starting the listener.
        using var listener = new TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        var port = ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;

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
                           "<h2>You're signed in to FORGE</h2><p>You can close this browser tab and return to the FORGE app.</p></body></html>";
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

    private static string ExtractErrorMessage(string responseText, System.Net.HttpStatusCode statusCode)
    {
        try
        {
            using var document = JsonDocument.Parse(responseText);
            var root = document.RootElement;
            foreach (var property in new[] { "msg", "message", "error_description", "error" })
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
        foreach (var pair in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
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
