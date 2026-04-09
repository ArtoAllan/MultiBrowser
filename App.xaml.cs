using System.Windows;

namespace MultiBrowser;

public partial class App : System.Windows.Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        this.DispatcherUnhandledException += App_DispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
    }

    private void App_DispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
    {
        LogException(e.Exception);
        System.Windows.MessageBox.Show($"Application Startup Error: {e.Exception.Message}\n\nSee crash_log.txt for details.", "Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        e.Handled = true;
    }

    private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            LogException(ex);
            System.Windows.MessageBox.Show($"Critical Error: {ex.Message}\n\nSee crash_log.txt for details.", "Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    private void LogException(Exception ex)
    {
        try 
        {
            var content = $"[{DateTime.Now}] {ex.Message}\nStack Trace: {ex.StackTrace}\n\n";
            if (ex.InnerException != null)
            {
                content += $"Inner Exception: {ex.InnerException.Message}\nStack Trace: {ex.InnerException.StackTrace}\n\n";
            }
            System.IO.File.AppendAllText("crash_log.txt", content);
        }
        catch { }
    }
}
