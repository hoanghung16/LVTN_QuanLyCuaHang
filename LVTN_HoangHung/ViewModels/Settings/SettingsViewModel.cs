using LVTN_HoangHung.Configuration;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Services;

namespace LVTN_HoangHung.ViewModels;

public partial class SettingsViewModel : ObservableObject, IOperationFeedback, IPageFeedback
{
    public PageFeedback Notices { get; } = new("cài đặt");

    public event Action<string>? OperationSucceeded;

    private readonly AppSettingsStore store;
    private readonly SePayClient sePay;
    [ObservableProperty] private string sePayMessage = "";
    [ObservableProperty] private bool sePayError;
    public DatabaseSettingsViewModel DatabaseSettings { get; } = new();
    [ObservableProperty] private SettingsDraft draft;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string message = "";
    [ObservableProperty] private bool hasError;
    public bool HasChanges { get; private set; }
    public bool IsIdle => !IsBusy;
    public event Action? ChooseLogoRequested;
    public event Action<StoreSettings>? PreviewInvoiceRequested;
    public string StockExample => int.TryParse(Draft.LowStockInput, out var threshold)
        ? $"Sản phẩm có tồn kho ≤ {threshold:N0} sẽ được đánh dấu tồn thấp." : "Nhập ngưỡng tồn kho hợp lệ.";

    public SettingsViewModel() : this(AppSettingsStore.Instance) { }
    public SettingsViewModel(AppSettingsStore store) : this(store, SePayClient.Live) { }
    internal SettingsViewModel(AppSettingsStore store, SePayClient sePay)
    {
        this.store = store;
        this.sePay = sePay;
        DatabaseSettings.Saved += () => OperationSucceeded?.Invoke(DatabaseSettings.Message);
        draft = new SettingsDraft(store.Current);
        draft.PropertyChanged += XuLyThayDoiBanNhap;
        Message = store.LoadWarning;
        HasError = Message.Length > 0;
    }

    partial void OnDraftChanged(SettingsDraft? oldValue, SettingsDraft newValue)
    {
        if (oldValue != null)
            oldValue.PropertyChanged -= XuLyThayDoiBanNhap;
        HasChanges = false;
        SePayMessage = "";
        newValue.PropertyChanged += XuLyThayDoiBanNhap;
        OnPropertyChanged(nameof(StockExample));
    }

    private void XuLyThayDoiBanNhap(object? sender, PropertyChangedEventArgs e)
    {
        HasChanges = true;
        if (e.PropertyName is nameof(SettingsDraft.BankBin) or nameof(SettingsDraft.BankAccount) or
            nameof(SettingsDraft.BankAccountName) or nameof(SettingsDraft.UseSePay) or nameof(SettingsDraft.NewProtectedToken))
            SePayMessage = "";
        if (e.PropertyName == nameof(SettingsDraft.LowStockInput))
            OnPropertyChanged(nameof(StockExample));
    }

    partial void OnIsBusyChanged(bool value) => OnPropertyChanged(nameof(IsIdle));

    [RelayCommand]
    private void ChonLogo()
    {
        if (!IsBusy)
            ChooseLogoRequested?.Invoke();
    }

    [RelayCommand]
    private void XemTruocHoaDon()
    {
        if (IsBusy)
            return;
        PreviewInvoiceRequested?.Invoke(new StoreSettings
        {
            StoreName = string.IsNullOrWhiteSpace(Draft.StoreName) ? store.Current.StoreName : Draft.StoreName.Trim(),
            Phone = Draft.Phone.Trim(),
            Address = Draft.Address.Trim(),
            Email = Draft.Email.Trim(),
            LogoPath = Draft.LogoPath,
            ThankYou = Draft.ThankYou,
            InvoiceNote = Draft.InvoiceNote,
            LowStockThreshold = store.Current.LowStockThreshold
        });
    }

    public void DatLogo(string path)
    {
        try
        {
            AppSettingsStore.KiemTraLogo(path);
            Draft.LogoPath = path;
            Message = "Đã chọn logo. Bấm Lưu cài đặt để áp dụng.";
            Notices.PhatThongBao(NoticeKind.Info, Message);
            HasError = false;
        }
        catch (Exception)
        {
            Message = "Không mở được ảnh. Hãy chọn ảnh PNG hoặc JPG có dung lượng tối đa 2 MB.";
            HasError = true;
            Notices.PhatThongBao(NoticeKind.Error, Message);
        }
    }

    [RelayCommand]
    private void BoLogo()
    {
        if (IsBusy) return;
        var draft = Draft;
        var previous = draft.LogoPath;
        HasError = false;
        if (string.IsNullOrEmpty(previous))
        {
            Message = "Chưa chọn logo. Bấm Thay logo để thêm logo.";
            Notices.PhatThongBao(NoticeKind.Info, Message);
            return;
        }
        Draft.LogoPath = "";
        Message = "Đã bỏ logo khỏi bản nháp. Bấm Lưu để áp dụng.";
        Notices.PhatThongBao(NoticeKind.Info, Message, () =>
        {
            if (IsBusy || draft != Draft || !string.IsNullOrEmpty(Draft.LogoPath))
            {
                Notices.PhatThongBao(NoticeKind.Warning, "Cài đặt đã thay đổi. Hãy chọn lại ảnh logo.");
                return;
            }
            Draft.LogoPath = previous;
            Message = "Đã khôi phục logo trong bản nháp.";
            Notices.PhatThongBao(NoticeKind.Info, Message);
        });
    }

    [RelayCommand]
    private void Huy()
    {
        if (IsBusy)
            return;
        Draft = new SettingsDraft(store.Current);
        HasError = false;
        Message = "Đã hủy các thay đổi chưa lưu.";
        Notices.PhatThongBao(NoticeKind.Info, Message);
    }

    [RelayCommand]
    private async Task KiemTraSePayAsync()
    {
        if (IsBusy || !Draft.UseSePay) return;
        IsBusy = true;
        SePayError = false;
        SePayMessage = "Đang kiểm tra token và tài khoản nhận tiền…";
        try
        {
            await Draft.TaoCaiDatSePayAsync(sePay, checkOnly: true);
            SePayMessage = "Token hợp lệ và tài khoản nhận khớp với SePay. Bấm Lưu cài đặt để áp dụng.";
        }
        catch (Exception ex)
        {
            SePayError = true;
            SePayMessage = ex is InvalidOperationException ? ex.Message : "Chưa thể kiểm tra SePay. Hãy thử lại.";
        }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task LuuAsync()
    {
        if (IsBusy)
            return;
        IsBusy = true;
        try
        {
            SePayMessage = "";
            await store.LuuAsync(await Draft.TaoCaiDatSePayAsync(sePay));
            Draft = new SettingsDraft(store.Current);
            HasError = false;
            Message = store.Current.SePayEnabled ? "Đã lưu cài đặt. Tự đối chiếu SePay đang bật trên trang Bán hàng."
                : "Đã lưu cài đặt và áp dụng thay đổi.";
            OperationSucceeded?.Invoke(Message);
        }
        catch (Exception ex)
        {
            HasError = true;
            Message = ex is InvalidOperationException ? ex.Message : "Không lưu được cài đặt. Kiểm tra ảnh logo và quyền ghi tệp, sau đó thử lại.";
            Notices.PhatThongBao(NoticeKind.Error, Message);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
