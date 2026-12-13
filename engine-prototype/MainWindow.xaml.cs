using System;
using System.IO;
using System.Net.Mail;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace Forge.Desktop;

public partial class MainWindow : Window
{
    private readonly ForgeAuthService _authService = new();
    private string _pendingEmail = string.Empty;
    private FrameworkElement _errorReturnPanel;

    public MainWindow()
    {
        InitializeComponent();
        _errorReturnPanel = SignInPanel;
    }

    private void GetStarted_Click(object sender, RoutedEventArgs e) => ShowPanel(SignInPanel);

    private void Back_Click(object sender, RoutedEventArgs e) => ShowPanel(WelcomePanel);

    private async void Google_Click(object sender, RoutedEventArgs e)
    {
        if (!EnsureAuthConfigured(SignInPanel))
            return;

        try
        {
            var user = await RunWithProgressAsync(
                "Finish Google sign-in in the browser.",
                _authService.SignInWithGoogleAsync);

            ShowSuccess(user);
        }
        catch (Exception ex)
        {
            ShowAuthError(ex.Message, SignInPanel);
        }
    }

    private void Email_Click(object sender, RoutedEventArgs e)
    {
        EmailInput.Text = string.Empty;
        EmailEntryError.Visibility = Visibility.Collapsed;
        ShowPanel(EmailEntryPanel);
        EmailInput.Focus();
    }

    private async void SendCode_Click(object sender, RoutedEventArgs e)
    {
        var email = EmailInput.Text.Trim();
        if (!IsValidEmail(email))
        {
            EmailEntryError.Text = "Enter a valid email address.";
            EmailEntryError.Visibility = Visibility.Visible;
            EmailInput.Focus();
            return;
        }

        if (!EnsureAuthConfigured(EmailEntryPanel))
            return;

        _pendingEmail = email;
        EmailEntryError.Visibility = Visibility.Collapsed;

        try
        {
            await RunWithProgressAsync(
                "Sending a secure sign-in code to your inbox.",
                async () =>
                {
                    await _authService.SendEmailCodeAsync(_pendingEmail);
                    return true;
                });

            EmailSentMessage.Text = $"We've sent a six-digit sign-in code to {_pendingEmail}. Check your inbox and enter it below.";
            VerificationCodeInput.Text = string.Empty;
            VerificationError.Visibility = Visibility.Collapsed;
            ShowPanel(EmailCodePanel);
            VerificationCodeInput.Focus();
        }
        catch (Exception ex)
        {
            ShowAuthError(ex.Message, EmailEntryPanel);
        }
    }

    private async void VerifyCode_Click(object sender, RoutedEventArgs e)
    {
        var code = VerificationCodeInput.Text.Trim();
        if (code.Length != 6 || !IsSixDigitCode(code))
        {
            VerificationError.Text = "Enter the six-digit code from your email.";
            VerificationError.Visibility = Visibility.Visible;
            VerificationCodeInput.Focus();
            return;
        }

        try
        {
            var user = await RunWithProgressAsync(
                "Verifying your email code with FORGE.",
                () => _authService.VerifyEmailCodeAsync(_pendingEmail, code));

            ShowSuccess(user);
        }
        catch (Exception ex)
        {
            VerificationError.Text = ex.Message;
            VerificationError.Visibility = Visibility.Visible;
            VerificationCodeInput.Focus();
            ShowPanel(EmailCodePanel);
        }
    }

    private void BackToMethods_Click(object sender, RoutedEventArgs e) => ShowPanel(SignInPanel);

    private void BackToEmail_Click(object sender, RoutedEventArgs e)
    {
        ShowPanel(EmailEntryPanel);
        EmailInput.Focus();
    }

    private void BackFromError_Click(object sender, RoutedEventArgs e) => ShowPanel(_errorReturnPanel);

    private bool EnsureAuthConfigured(FrameworkElement returnPanel)
    {
        if (_authService.IsConfigured)
            return true;

        ShowAuthError(_authService.ConfigurationMessage, returnPanel);
        return false;
    }

    private async Task<T> RunWithProgressAsync<T>(string message, Func<Task<T>> operation)
    {
        ProgressDetail.Text = message;
        ProgressDots.Text = ".";
        ShowPanel(ProgressPanel);

        using var cancellation = new CancellationTokenSource();
        var animation = AnimateDotsAsync(cancellation.Token);

        try
        {
            return await operation();
        }
        finally
        {
            cancellation.Cancel();
            await animation;
        }
    }

    private async Task AnimateDotsAsync(CancellationToken cancellationToken)
    {
        var count = 1;
        try
        {
            while (true)
            {
                ProgressDots.Text = new string('.', count);
                count = count % 3 + 1;
                await Task.Delay(300, cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            // The request completed or failed; stop the animation.
        }
    }

    private void ShowSuccess(ForgeAuthUser user)
    {
        SuccessDetail.Text = $"Signed in as {user.Email}.";
        ShowPanel(SuccessPanel);
    }

    private void ShowAuthError(string message, FrameworkElement returnPanel)
    {
        _errorReturnPanel = returnPanel;
        AuthErrorMessage.Text = message;
        ShowPanel(AuthErrorPanel);
    }

    private static bool IsValidEmail(string email)
    {
        try
        {
            var address = new MailAddress(email);
            return string.Equals(address.Address, email, StringComparison.OrdinalIgnoreCase);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static bool IsSixDigitCode(string value)
    {
        foreach (char character in value)
        {
            if (character < '0' || character > '9')
                return false;
        }

        return true;
    }

    private void ShowPanel(FrameworkElement panel)
    {
        WelcomePanel.Visibility = Visibility.Collapsed;
        SignInPanel.Visibility = Visibility.Collapsed;
        EmailEntryPanel.Visibility = Visibility.Collapsed;
        EmailCodePanel.Visibility = Visibility.Collapsed;
        ProgressPanel.Visibility = Visibility.Collapsed;
        SuccessPanel.Visibility = Visibility.Collapsed;
        AuthErrorPanel.Visibility = Visibility.Collapsed;

        panel.Visibility = Visibility.Visible;
    }
}