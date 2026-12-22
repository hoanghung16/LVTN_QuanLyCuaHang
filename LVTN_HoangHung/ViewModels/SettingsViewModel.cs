using LVTN_HoangHung.Configuration;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Services;

namespace LVTN_HoangHung.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly AppSettingsStore store;
    public DatabaseSettingsViewModel DatabaseSettings { get; } = new();
    [ObservableProperty] private SettingsDraft draft;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string message = "";
    [ObservableProperty] private bool hasError;
    public bool IsIdle => !IsBusy;
    public event Action? ChooseLogoRequested;
    public event Action<StoreSettings>? PreviewInvoiceRequested;
    public string StockExample => int.TryParse(Draft.LowStockInput, out var threshold)
        ? $"Sản phẩm có tồn kho ≤ {threshold:N0} sẽ được đánh dấu tồn thấp." : "Nhập ngưỡng tồn kho hợp lệ.";

    public SettingsViewModel() : this(AppSettingsStore.Instance) { }
    public SettingsViewModel(AppSettingsStore store)
    {
        this.store = store;
        draft = new SettingsDraft(store.Current);
        draft.PropertyChanged += DraftChanged;
        Message = store.LoadWarning;
        HasError = Message.Length > 0;
    }

    partial void OnDraftChanged(SettingsDraft? oldValue, SettingsDraft newValue)
    {
        if (oldValue != null)
            oldValue.PropertyChanged -= DraftChanged;
        newValue.PropertyChanged += DraftChanged;
        OnPropertyChanged(nameof(StockExample));
    }

    private void DraftChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SettingsDraft.LowStockInput))
            OnPropertyChanged(nameof(StockExample));
    }

    partial void OnIsBusyChanged(bool value) => OnPropertyChanged(nameof(IsIdle));

    [RelayCommand]
    private void ChooseLogo()
    {
        if (!IsBusy)
            ChooseLogoRequested?.Invoke();
    }

    [RelayCommand]
    private void PreviewInvoice()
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

    public void SetLogo(string path)
    {
        try
        {
            AppSettingsStore.ValidateLogo(path);
            Draft.LogoPath = path;
            Message = "";
            HasError = false;
        }
        catch (Exception)
        {
            Message = "Không mở được ảnh. Hãy chọn ảnh PNG hoặc JPG có dung lượng tối đa 2 MB.";
            HasError = true;
        }
    }

    [RelayCommand]
    private void RemoveLogo()
    {
        if (!IsBusy)
            Draft.LogoPath = "";
    }

    [RelayCommand]
    private void Cancel()
    {
        if (IsBusy)
            return;
        Draft = new SettingsDraft(store.Current);
        HasError = false;
        Message = "Đã hủy các thay đổi chưa lưu.";
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (IsBusy)
            return;
        IsBusy = true;
        try
        {
            await store.SaveAsync(Draft.ToSettings());
            Draft = new SettingsDraft(store.Current);
            HasError = false;
            Message = "Đã lưu cài đặt và áp dụng thay đổi.";
        }
        catch (Exception ex)
        {
            HasError = true;
            Message = ex is InvalidOperationException ? ex.Message : "Không lưu được cài đặt. Kiểm tra ảnh logo và quyền ghi tệp, sau đó thử lại.";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
