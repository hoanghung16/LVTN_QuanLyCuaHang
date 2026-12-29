using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LVTN_HoangHung.ViewModels;

namespace LVTN_HoangHung.Views.Products.Dialogs;

public partial class SpecificationForm : UserControl
{
    public event RoutedEventHandler? CloseRequested;

    public SpecificationForm()
    {
        InitializeComponent();
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible)
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (IsVisible)
                        ValueInput.Focus();
                }));
        };
    }

    void DongBieuMauThongSo(object sender, RoutedEventArgs e)
    {
        if (DataContext is SpecificationManagementViewModel { IsBusy: true })
            return;
        CloseRequested?.Invoke(this, e);
    }

    void XuLyPhimBieuMau(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            DongBieuMauThongSo(sender, e);
            e.Handled = true;
        }
    }
}
