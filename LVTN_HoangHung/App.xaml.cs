using System.Windows;
using System.Windows.Threading;
using LVTN_HoangHung.Views.Shell;
using LVTN_HoangHung.Data;

namespace LVTN_HoangHung;
// Điều phối màn hình loading và cửa sổ chính.
public partial class App : System.Windows.Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            var loadingWindow = new LoadingWindow();
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            MainWindow = loadingWindow;
            loadingWindow.Closed += (_, _) =>
            {
                // Đóng loading (kể cả Alt+F4) phải kết thúc ứng dụng đang khởi động.
                if (ShutdownMode == ShutdownMode.OnExplicitShutdown)
                    Shutdown();
            };

            loadingWindow.Show();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);

            if (!loadingWindow.IsVisible)
                return;

            // Giữ loading tối thiểu một giây để tránh chớp cửa sổ trên máy nhanh.
            var minimumDisplay = Task.Delay(TimeSpan.FromSeconds(1));
            var verifiedConnection = await loadingWindow.WaitForDatabaseAsync();
            if (verifiedConnection == null || !loadingWindow.IsVisible)
                return;
            await minimumDisplay;

            if (!loadingWindow.IsVisible)
                return;

            DbConnection.UseForSession(verifiedConnection);
            var mainWindow = new MainWindow();

            void OnMainWindowContentRendered(object? sender, EventArgs args)
            {
                mainWindow.ContentRendered -= OnMainWindowContentRendered;
                loadingWindow.Close();
            }

            mainWindow.ContentRendered += OnMainWindowContentRendered;
            MainWindow = mainWindow;
            ShutdownMode = ShutdownMode.OnMainWindowClose;
            mainWindow.Show();
        }
        catch (Exception exception)
        {
            System.Diagnostics.Trace.TraceError("Không thể khởi động Hưng Shop: {0}", exception);
            System.Windows.MessageBox.Show(
                "Không thể mở giao diện ứng dụng. Vui lòng khởi động lại Hưng Shop.",
                "Không thể khởi động",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }
}
