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

    public App()
    {
        Startup += (_, _) => WriteLog("Application startup.");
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

    internal static void WriteLog(string message)
    {
        try
        {
            Directory.CreateDirectory(LogDirectory);
            File.AppendAllText(
                Path.Combine(LogDirectory, "startup.log"),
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
