using System.Windows;
using System.Windows.Threading;
using LVTN_HoangHung.Views.Shell;
using LVTN_HoangHung.Data;
using LVTN_HoangHung.Services;

namespace LVTN_HoangHung;
// Mỗi lần đăng nhập tạo cửa sổ mới để không dùng lại dữ liệu của phiên trước.
public partial class App : System.Windows.Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var exitCode = 0;
        try
        {
            var loadingWindow = new LoadingWindow();
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            MainWindow = loadingWindow;
            loadingWindow.Show();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);

            if (!loadingWindow.IsVisible)
                return;

            var verifiedConnection = await loadingWindow.ChoKetNoiCoSoDuLieuAsync();
            if (verifiedConnection == null || !loadingWindow.IsVisible)
                return;

            DbConnection.DatKetNoiChoPhien(verifiedConnection);
            var setup = await AuthenticationService.CanKhoiTaoAsync();
            if (!loadingWindow.IsVisible) return;
            loadingWindow.Close();

            while (true)
            {
                var login = new LoginWindow(setup);
                MainWindow = login;
                if (login.ShowDialog() != true || login.Session == null) return;
                setup = false;

                var main = new MainWindow(login.Session);
                MainWindow = main;
                var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                main.Closed += (_, _) => closed.TrySetResult();
                main.Show();
                await closed.Task;
                if (!main.LogoutRequested) return;
            }
        }
        catch (Exception exception)
        {
            System.Diagnostics.Trace.TraceError("Không thể khởi động : {0}", exception);
            System.Windows.MessageBox.Show(
                "Không thể mở ứng dụng. Vui lòng khởi động lại.",
                "Không thể khởi động",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            exitCode = 1;
        }
        finally
        {
            Shutdown(exitCode);
        }
    }
}
