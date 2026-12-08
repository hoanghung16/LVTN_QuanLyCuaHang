using LVTN_HoangHung.Configuration;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LVTN_HoangHung.Data;
using LVTN_HoangHung.Services;
using LVTN_HoangHung.ViewModels;
using LVTN_HoangHung.Views.Settings;
using LVTN_HoangHung.Views.Shell;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

static class Program
{
    static int checks;
    static readonly string folder = Path.Combine(Path.GetTempPath(), "HungShopDatabaseSmoke-" + Guid.NewGuid().ToString("N"));
    const string fallback = "Server=legacy-server;Database=legacy-db;Integrated Security=true;TrustServerCertificate=true";
    static readonly DatabaseConnectionOptions options = new() { Server = "server-a", Database = "store-a" };
    static void Check(bool ok, string label) { if (!ok) throw new Exception(label); checks++; Console.WriteLine("PASS: " + label); }

    [STAThread] static int Main()
    {
        try
        {
            StorageAndGuardAsync().GetAwaiter().GetResult();
            Ui();
            Console.WriteLine($"PASS: {checks} database/startup checks; simulated SQL results and temporary files only.");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex.GetType().Name + ": " + ex.Message); return 1; }
    }

    static async Task StorageAndGuardAsync()
    {
        var integrated = options with { UserName = "unused", Password = "unused" };
        var builder = new SqlConnectionStringBuilder(integrated.ToConnectionString());
        Check(builder.IntegratedSecurity && builder.UserID == "" && builder.Password == "" && builder.ConnectTimeout == 5,
            "Windows authentication strips SQL credentials and has a bounded timeout");
        var sql = options with { UseWindowsAuthentication = false, UserName = "test-user", Password = "smoke-only;=secret" };
        builder = new SqlConnectionStringBuilder(sql.ToConnectionString());
        Check(!builder.IntegratedSecurity && builder.Password == sql.Password && builder.InitialCatalog == options.Database,
            "Connection builder safely handles password delimiters");
        Check(!sql.ToString().Contains(sql.Password), "Diagnostic string never exposes password");
        var store = new DatabaseSettingsStore(folder, fallback);
        Check(store.GetConfiguredOptions().Server == "legacy-server", "Existing appsettings connection is the initial fallback");
        await store.SaveAsync(sql);
        var storedText = await File.ReadAllTextAsync(Path.Combine(folder, "database.json"));
        Check(!storedText.Contains(sql.Password) && storedText.Contains("ProtectedPassword"), "SQL password is protected instead of stored as plaintext");
        Check(new DatabaseSettingsStore(folder, fallback).GetConfiguredOptions() == sql, "Protected connection survives reopening on the same Windows account");
        await store.SaveAsync(options);
        Check(new DatabaseSettingsStore(folder, fallback).GetConfiguredOptions().Server == options.Server, "Saved connection takes precedence over legacy configuration");
        var broken = Path.Combine(folder, "broken"); Directory.CreateDirectory(broken);
        await File.WriteAllTextAsync(Path.Combine(broken, "database.json"), "invalid-json");
        var blocked = new DatabaseSettingsStore(broken, fallback);
        try { blocked.GetConfiguredOptions(); throw new Exception("Damaged override was silently accepted"); }
        catch (InvalidOperationException) { Check(true, "Damaged override blocks startup instead of selecting a different database"); }
        var failedTester = new FakeTester(false);
        var vm = new DatabaseSettingsViewModel(store, failedTester) { Server = "server-b" };
        await vm.SaveCommand.ExecuteAsync(null);
        Check(vm.HasError && store.Current.Server == options.Server, "Failed connection cannot overwrite the saved configuration");
        var successfulTester = new FakeTester(true);
        vm = new DatabaseSettingsViewModel(store, successfulTester) { Server = "server-b" };
        await vm.TestCommand.ExecuteAsync(null);
        Check(!vm.HasError && store.Current.Server == options.Server, "Test connection does not save or switch databases");
        await vm.SaveCommand.ExecuteAsync(null);
        Check(store.Current.Server == "server-b", "Successful verification allows saving the connection");
        vm.Server = "unsaved"; vm.ResetCommand.Execute(null);
        Check(vm.Server == "server-b", "Cancel restores the saved connection fields");

        var startup = new StartupConnectionViewModel(() => options, new FakeTester(false, true));
        Check(!await startup.VerifyAsync() && startup.IsFailed && startup.VerifiedConnectionString == null,
            "Unreachable database blocks main-window startup");
        Check(await startup.VerifyAsync() && !startup.IsFailed && startup.VerifiedConnectionString != null,
            "A successful retry supplies the verified connection for startup");
        var controlled = new ControlledTester();
        startup = new StartupConnectionViewModel(() => options, controlled);
        using var cancellation = new CancellationTokenSource();
        var pending = startup.VerifyAsync(cancellation.Token);
        cancellation.Cancel(); controlled.Completion.SetResult(new(true, "connected"));
        Check(!await pending && startup.VerifiedConnectionString == null, "Closing during verification cannot open the app after a late success");
        startup = new StartupConnectionViewModel(() => blocked.GetConfiguredOptions(), new FakeTester(true));
        Check(!await startup.VerifyAsync() && startup.IsFailed, "Configuration load errors also keep startup blocked");

        DbConnection.UseForSession(options.ToConnectionString());
        await store.SaveAsync(options with { Server = "server-next", Database = "store-next" });
        using var db = DbConnection.CreateContext();
        Check(db.Database.GetDbConnection().DataSource == options.Server && db.Database.GetDbConnection().Database == options.Database,
            "Changing saved settings never switches the database of the active session");
    }

    static void Pump()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }
    static void Until(Task task)
    {
        var watch = Stopwatch.StartNew();
        while (!task.IsCompleted && watch.Elapsed < TimeSpan.FromSeconds(4)) Pump();
        if (!task.IsCompleted) throw new Exception("UI task did not complete");
        task.GetAwaiter().GetResult();
    }
    static void Capture(FrameworkElement view, string name)
    {
        var output = "D:/LuanVan/build-check/database-startup-smoke"; Directory.CreateDirectory(output);
        var bitmap = new RenderTargetBitmap((int)view.ActualWidth, (int)view.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(view);
        using var file = File.Create(Path.Combine(output, name));
        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap)); encoder.Save(file);
    }
    static void Ui()
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/LVTN_HoangHung;component/Resources/Styles/Controls.xaml", UriKind.Relative) });
        var guard = new StartupConnectionViewModel(() => options, new FakeTester(false, true));
        var loader = new LoadingWindow(guard) { Left = -10000, Top = 0, WindowStartupLocation = WindowStartupLocation.Manual, ShowInTaskbar = false };
        loader.Show(); var waiting = loader.WaitForDatabaseAsync(); Pump();
        Check(guard.IsFailed && !waiting.IsCompleted && !app.Windows.OfType<MainWindow>().Any(), "Failed startup leaves only the loading window open");
        Capture(loader, "loading-failed.png");
        ((Button)loader.FindName("RetryButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Until(waiting);
        Check(waiting.Result != null, "Actual retry button resumes verification");
        loader.Close();
        var controlled = new ControlledTester();
        loader = new LoadingWindow(new StartupConnectionViewModel(() => options, controlled))
            { Left = -10000, WindowStartupLocation = WindowStartupLocation.Manual, ShowInTaskbar = false };
        loader.Show(); var closing = loader.WaitForDatabaseAsync(); Pump(); loader.Close();
        controlled.Completion.SetResult(new(true, "connected")); Until(closing);
        Check(closing.Result == null, "Closing the loading window cancels startup even if the server answers later");
        var store = new DatabaseSettingsStore(folder, fallback);
        var vm = new DatabaseSettingsViewModel(store, new FakeTester(true)) { UseWindowsAuthentication = false, UserName = "test-user", Password = "masked-test-password" };
        var editor = new DatabaseConnectionEditor { DataContext = vm };
        var host = new Window { Width = 650, Height = 750, Left = -10000, ShowInTaskbar = false,
            Content = new ScrollViewer { Content = new Border { Padding = new Thickness(24), Background = Brushes.White, Child = editor }, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } };
        host.Show(); Pump();
        Check(((PasswordBox)editor.FindName("DatabasePassword")).Password == vm.Password, "SQL password editor uses a masked PasswordBox");
        Capture((FrameworkElement)host.Content, "database-editor.png");
        host.Close();
        var recoveryVm = new DatabaseSettingsViewModel(store, new FakeTester(true));
        var recovery = new DatabaseSettingsWindow(recoveryVm)
            { Left = -10000, WindowStartupLocation = WindowStartupLocation.Manual, ShowInTaskbar = false };
        recovery.ContentRendered += async (_, _) => await recoveryVm.SaveCommand.ExecuteAsync(null);
        Check(recovery.ShowDialog() == true && !recoveryVm.IsBusy, "Startup recovery dialog closes successfully after verified settings are saved");
        app.Shutdown();
    }

    sealed class FakeTester(params bool[] results) : IDatabaseConnectionTester
    {
        int index;
        public Task<DatabaseConnectionResult> TestAsync(DatabaseConnectionOptions value, CancellationToken token = default)
        {
            token.ThrowIfCancellationRequested();
            var success = results[Math.Min(index++, results.Length - 1)];
            return Task.FromResult(new DatabaseConnectionResult(success, success ? "Kết nối thành công." : "Không kết nối được SQL Server. Kiểm tra máy chủ và mạng."));
        }
    }
    sealed class ControlledTester : IDatabaseConnectionTester
    {
        public TaskCompletionSource<DatabaseConnectionResult> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task<DatabaseConnectionResult> TestAsync(DatabaseConnectionOptions value, CancellationToken token = default) => Completion.Task;
    }
}
