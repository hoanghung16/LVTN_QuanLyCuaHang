using System.Windows.Controls;
using System.Windows;
using LVTN_HoangHung.ViewModels;

namespace LVTN_HoangHung.Views.Warranties.Dialogs;

public partial class WarrantyConfirmDialog : UserControl
{
    public WarrantyConfirmDialog() => InitializeComponent();
    public void FocusConfirm() => ConfirmButton.Focus();

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is WarrantyManagementViewModel vm && !WarrantyEditor.HasInputError(this))
            vm.ConfirmCommand.Execute(null);
    }
}
