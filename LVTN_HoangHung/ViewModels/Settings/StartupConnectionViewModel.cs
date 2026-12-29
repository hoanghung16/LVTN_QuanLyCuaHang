using LVTN_HoangHung.Configuration;
using CommunityToolkit.Mvvm.ComponentModel;
using LVTN_HoangHung.Services;

namespace LVTN_HoangHung.ViewModels;

public partial class StartupConnectionViewModel : ObservableObject
{
    private readonly Func<DatabaseConnectionOptions> getOptions;
    private readonly IDatabaseConnectionTester tester;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLoading))]
    private bool isChecking;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLoading))]
    private bool isOpening;
    public bool IsLoading => IsChecking || IsOpening;
    [ObservableProperty] private bool isFailed;
    [ObservableProperty] private string message = "Đang kiểm tra kết nối CSDL…";
    public string? VerifiedConnectionString { get; private set; }

    public StartupConnectionViewModel() : this(DatabaseSettingsStore.Instance.LayCauHinhKetNoi, new DatabaseConnectionTester()) { }
    public StartupConnectionViewModel(Func<DatabaseConnectionOptions> getOptions, IDatabaseConnectionTester tester)
    { this.getOptions = getOptions; this.tester = tester; }

    public async Task<bool> XacMinhKetNoiAsync(CancellationToken cancellationToken = default)
    {
        if (IsChecking) return false;
        IsChecking = true; IsOpening = false; IsFailed = false; VerifiedConnectionString = null;
        Message = "Đang kiểm tra kết nối CSDL…";
        try
        {
            var options = getOptions();
            var result = await tester.KiemTraKetNoiAsync(options, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (result.Success)
            {
                VerifiedConnectionString = options.TaoChuoiKetNoi();
                IsOpening = true;
                Message = "Kết nối thành công. Đang mở ứng dụng…";
                return true;
            }
            Message = result.Message;
        }
        catch (OperationCanceledException) { Message = "Đã dừng khởi động."; return false; }
        catch (InvalidOperationException ex) { Message = ex.Message; }
        catch (Exception) { Message = "Không kiểm tra được kết nối CSDL. Hãy sửa cấu hình hoặc thử lại."; }
        finally { IsChecking = false; }
        IsFailed = true;
        return false;
    }
}
