using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LVTN_HoangHung.ViewModels;

namespace LVTN_HoangHung.Views.Products.Dialogs;
// Form quản lý thuộc tính; xử lý đóng và focus ô nhập.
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

    void Close_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is SpecificationManagementViewModel { IsBusy: true })
            return;
        CloseRequested?.Invoke(this, e);
    }

    void Form_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close_Click(sender, e);
            e.Handled = true;
        }
    }
}
