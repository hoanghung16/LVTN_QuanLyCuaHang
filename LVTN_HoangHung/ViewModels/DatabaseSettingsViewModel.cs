using LVTN_HoangHung.Configuration;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Services;

namespace LVTN_HoangHung.ViewModels;

public partial class DatabaseSettingsViewModel : ObservableObject
{
    private readonly DatabaseSettingsStore store;
    private readonly IDatabaseConnectionTester tester;
    [ObservableProperty] private string server = "";
    [ObservableProperty] private string database = "";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsSqlAuthentication))] private bool useWindowsAuthentication;
    [ObservableProperty] private string userName = "";
    [ObservableProperty] private string password = "";
    [ObservableProperty] private bool encrypt;
    [ObservableProperty] private bool trustServerCertificate;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsIdle))] private bool isBusy;
    [ObservableProperty] private bool hasError;
    [ObservableProperty] private string message = "";
    public bool IsSqlAuthentication => !UseWindowsAuthentication;
    public bool IsIdle => !IsBusy;
    public event Action? Saved;

    public DatabaseSettingsViewModel() : this(DatabaseSettingsStore.Instance, new DatabaseConnectionTester()) { }
    public DatabaseSettingsViewModel(DatabaseSettingsStore store, IDatabaseConnectionTester tester)
    {
        this.store = store;
        this.tester = tester;
        Reset();
    }

    public DatabaseConnectionOptions Snapshot() => new DatabaseConnectionOptions
    {
        Server = Server,
        Database = Database,
        UseWindowsAuthentication = UseWindowsAuthentication,
        UserName = UserName,
        Password = Password,
        Encrypt = Encrypt,
        TrustServerCertificate = TrustServerCertificate
    }.Normalize();

    [RelayCommand]
    private void Reset()
    {
        if (IsBusy)
            return;
        var value = store.Current;
        Server = value.Server;
        Database = value.Database;
        UseWindowsAuthentication = value.UseWindowsAuthentication;
        UserName = value.UserName;
        Password = value.Password;
        Encrypt = value.Encrypt;
        TrustServerCertificate = value.TrustServerCertificate;
        Message = store.LoadError;
        HasError = Message.Length > 0;
    }

    [RelayCommand]
    private Task TestAsync() => RunAsync(false);

    [RelayCommand]
    private Task SaveAsync() => RunAsync(true);

    private async Task RunAsync(bool save)
    {
        if (IsBusy)
            return;
        IsBusy = true;
        Message = "Đang kiểm tra kết nối CSDL…";
        HasError = false;
        try
        {
            var options = Snapshot();
            var result = await tester.TestAsync(options);
            HasError = !result.Success;
            Message = result.Message;
            if (result.Success && save)
            {
                await store.SaveAsync(options);
                Message = "Đã lưu kết nối. Kết nối mới áp dụng sau khi khởi động lại ứng dụng.";
                Saved?.Invoke();
            }
        }
        catch (InvalidOperationException ex)
        {
            HasError = true;
            Message = ex.Message;
        }
        catch (Exception)
        {
            HasError = true;
            Message = "Không lưu được cấu hình kết nối trên máy này. Hãy kiểm tra quyền ghi tệp rồi thử lại.";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
