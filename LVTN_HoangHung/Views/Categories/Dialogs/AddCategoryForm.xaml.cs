using System.Windows;
using System.Windows.Controls;
using LVTN_HoangHung.Items;

namespace LVTN_HoangHung.Views.Categories.Dialogs;

public partial class AddCategoryForm : UserControl
{
    public event RoutedEventHandler? SaveRequested;
    public event RoutedEventHandler? CancelRequested;
    public Func<string, bool>? IsDuplicate
    {
        get; set;
    }
    public CategoryItem FormDraft { get; } = new("", "", "", 0, 0, "Đang sử dụng");
    private bool initialized;

    public AddCategoryForm()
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
        NewCategoryName.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        NewCategoryDescription.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        NewCategoryStatus.GetBindingExpression(ComboBox.SelectedValueProperty)?.UpdateSource();
        FormDraft.KiemTraHopLe();
        SaveButton.IsEnabled = !FormDraft.HasErrors;
        NewCategoryError.Visibility = Visibility.Collapsed;
    }

    private void XuLyLuuDanhMuc(object sender, RoutedEventArgs e)
    {
        KiemTraDuLieuNhap();
        if (!FormDraft.HasErrors)
            SaveRequested?.Invoke(this, e);
    }

    private void HuyThemDanhMuc(object sender, RoutedEventArgs e) => CancelRequested?.Invoke(this, e);
}
