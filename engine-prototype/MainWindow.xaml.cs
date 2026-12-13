using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace Forge.Desktop;

public partial class MainWindow : Window
{
    private string _pendingEmail = string.Empty;
    private string _demoVerificationCode = string.Empty;

    public MainWindow()
    {
        InitializeComponent();
    }

    private void GetStarted_Click(object sender, RoutedEventArgs e)
    {
        ShowPanel(SignInPanel);
    }

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        GoogleChooserOverlay.Visibility = Visibility.Collapsed;
        ShowPanel(WelcomePanel);
    }

    private void Google_Click(object sender, RoutedEventArgs e)
    {
        GoogleChooserOverlay.Visibility = Visibility.Visible;
    }

    private void CloseGoogle_Click(object sender, RoutedEventArgs e)
    {
        GoogleChooserOverlay.Visibility = Visibility.Collapsed;
    }

    private async void GoogleAccount_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.Tag is not string accountTag)
            return;

        string[] account = accountTag.Split('|', 2);
        if (account.Length != 2)
            return;

        GoogleChooserOverlay.Visibility = Visibility.Collapsed;
        await RunDemoSignInAsync(account[0], account[1]);
    }

    private void Email_Click(object sender, RoutedEventArgs e)
    {
        EmailInput.Text = string.Empty;
        EmailEntryError.Visibility = Visibility.Collapsed;
        ShowPanel(EmailEntryPanel);
        EmailInput.Focus();
    }

    private void SendCode_Click(object sender, RoutedEventArgs e)
    {
        var email = EmailInput.Text.Trim();
        if (!IsValidEmailForDemo(email))
        {
            EmailEntryError.Text = "Enter a valid email address to continue.";
            EmailEntryError.Visibility = Visibility.Visible;
            EmailInput.Focus();
            return;
        }

        _pendingEmail = email;
        _demoVerificationCode = Random.Shared.Next(100000, 1000000).ToString();
        EmailSentMessage.Text = $"A 6-digit code has been prepared for {_pendingEmail}.";
        DemoEmailCode.Text = _demoVerificationCode;
        VerificationCodeInput.Text = string.Empty;
        VerificationError.Visibility = Visibility.Collapsed;
        ShowPanel(EmailCodePanel);
        VerificationCodeInput.Focus();
    }

    private async void VerifyCode_Click(object sender, RoutedEventArgs e)
    {
        var suppliedCode = VerificationCodeInput.Text.Trim();
        if (!string.Equals(suppliedCode, _demoVerificationCode, StringComparison.Ordinal))
        {
            VerificationError.Text = "That code doesn't match. Check the sample message above and try again.";
            VerificationError.Visibility = Visibility.Visible;
            VerificationCodeInput.Focus();
            return;
        }

        await RunDemoSignInAsync("Email account", _pendingEmail);
    }

    private void BackToMethods_Click(object sender, RoutedEventArgs e)
    {
        ShowPanel(SignInPanel);
    }

    private void BackToEmail_Click(object sender, RoutedEventArgs e)
    {
        ShowPanel(EmailEntryPanel);
        EmailInput.Focus();
    }

    private async Task RunDemoSignInAsync(string method, string account)
    {
        ProgressDetail.Text = $"{method}: {account}";
        ProgressDots.Text = ".";
        ShowPanel(ProgressPanel);

        // Cycles . -> .. -> ... -> . to demonstrate a future authentication request.
        for (int step = 0; step < 9; step++)
        {
            ProgressDots.Text = new string('.', (step % 3) + 1);
            await Task.Delay(320);
        }

        SuccessDetail.Text = $"{account} is signed in to this local FORGE preview.";
        ShowPanel(SuccessPanel);
    }

    private static bool IsValidEmailForDemo(string email)
    {
        int at = email.IndexOf('@');
        return at > 0 &&
               at == email.LastIndexOf('@') &&
               email.IndexOf('.', at + 2, StringComparison.Ordinal) > at + 1 &&
               !email.EndsWith('.');
    }

    private void ShowPanel(FrameworkElement panel)
    {
        WelcomePanel.Visibility = Visibility.Collapsed;
        SignInPanel.Visibility = Visibility.Collapsed;
        EmailEntryPanel.Visibility = Visibility.Collapsed;
        EmailCodePanel.Visibility = Visibility.Collapsed;
        ProgressPanel.Visibility = Visibility.Collapsed;
        SuccessPanel.Visibility = Visibility.Collapsed;

        panel.Visibility = Visibility.Visible;
    }
}