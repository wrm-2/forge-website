using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;

namespace Forge.Desktop;

public partial class App : Application
{
    private static readonly string LogDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "FORGE",
        "Logs");

    private static string LogPath => Path.Combine(LogDirectory, "startup.log");

    public App()
    {
        Startup += (_, _) => WriteLog("Application startup event.");
        Exit += (_, _) => WriteLog("Application exit.");

        DispatcherUnhandledException += (_, e) =>
        {
            WriteException("Dispatcher unhandled exception", e.Exception);
        };

        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            WriteException("AppDomain unhandled exception", e.ExceptionObject as Exception);
        };

        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            WriteException("Unobserved task exception", e.Exception);
        };
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        WriteLog("Creating main window.");

        try
        {
            var window = new MainWindow();
            MainWindow = window;
            window.Show();
            WriteLog("Main window shown.");
        }
        catch (Exception ex)
        {
            WriteException("Main window failed to initialize", ex);
            MessageBox.Show(
                "FORGE could not open. A startup log was saved here:\n\n" + LogPath,
                "FORGE startup error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    internal static void WriteLog(string message)
    {
        try
        {
            Directory.CreateDirectory(LogDirectory);
            File.AppendAllText(
                LogPath,
                $"{DateTimeOffset.Now:O} {message}{Environment.NewLine}");
        }
        catch
        {
            // Diagnostics must never stop application startup.
        }
    }

    internal static void WriteException(string source, Exception? exception)
    {
        if (exception is null)
        {
            WriteLog(source + ": no exception details were provided.");
            return;
        }

        WriteLog(source + Environment.NewLine + exception);
    }
}
