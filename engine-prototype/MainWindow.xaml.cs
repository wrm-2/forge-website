using System;
using System.Net.Mail;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace Forge.Desktop;

public partial class MainWindow : Window
{
    private readonly ForgeAuthService _authService = new();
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

    private async void SendSignInLink_Click(object sender, RoutedEventArgs e)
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

        EmailEntryError.Visibility = Visibility.Collapsed;

        try
        {
            var user = await RunWithProgressAsync(
                $"A sign-in link is being sent to {email}. Open the link from your inbox in your browser. Keep FORGE open until sign-in finishes.",
                () => _authService.SignInWithEmailLinkAsync(email));

            ShowSuccess(user);
        }
        catch (Exception ex)
        {
            ShowAuthError(ex.Message, EmailEntryPanel);
        }
    }

    private void BackToMethods_Click(object sender, RoutedEventArgs e) => ShowPanel(SignInPanel);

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

    private void ShowPanel(FrameworkElement panel)
    {
        WelcomePanel.Visibility = Visibility.Collapsed;
        SignInPanel.Visibility = Visibility.Collapsed;
        EmailEntryPanel.Visibility = Visibility.Collapsed;
        ProgressPanel.Visibility = Visibility.Collapsed;
        SuccessPanel.Visibility = Visibility.Collapsed;
        AuthErrorPanel.Visibility = Visibility.Collapsed;

        panel.Visibility = Visibility.Visible;
    }
}