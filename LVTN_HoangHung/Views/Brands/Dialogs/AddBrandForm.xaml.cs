using System.Windows;
using System.Windows.Controls;
using LVTN_HoangHung.Items;

namespace LVTN_HoangHung.Views.Brands.Dialogs;

public partial class AddBrandForm : UserControl
{
    public event RoutedEventHandler? SaveRequested;
    public event RoutedEventHandler? CancelRequested;
    public Func<string, bool>? IsDuplicate
    {
        get; set;
    }
    public BrandItem FormDraft { get; } = new("", "", "", 0, 0, "Đang sử dụng");
    private bool initialized;

    public AddBrandForm()
    {
        InitializeComponent();
        FormDraft.NameExists = name => IsDuplicate?.Invoke(name) == true;
        initialized = true;
        IsVisibleChanged += (_, _) => KiemTraDuLieuNhap();
        FormDraft.ErrorsChanged += (_, _) => SaveButton.IsEnabled = !FormDraft.HasErrors;
        KiemTraDuLieuNhap();
    }

    private void XuLyThayDoiDuLieu(object sender, TextChangedEventArgs e) => KiemTraDuLieuNhap();
    private void XuLyThayDoiTrangThai(object sender, SelectionChangedEventArgs e) => KiemTraDuLieuNhap();

    private void KiemTraDuLieuNhap()
    {
        if (!initialized)
            return;
        NewBrandName.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        NewBrandDescription.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        NewBrandStatus.GetBindingExpression(ComboBox.SelectedValueProperty)?.UpdateSource();
        FormDraft.KiemTraHopLe();
        SaveButton.IsEnabled = !FormDraft.HasErrors;
        NewBrandError.Visibility = Visibility.Collapsed;
    }

    private void XuLyLuuThuongHieu(object sender, RoutedEventArgs e)
    {
        KiemTraDuLieuNhap();
        if (!FormDraft.HasErrors)
            SaveRequested?.Invoke(this, e);
    }

    private void HuyThemThuongHieu(object sender, RoutedEventArgs e) => CancelRequested?.Invoke(this, e);
}
