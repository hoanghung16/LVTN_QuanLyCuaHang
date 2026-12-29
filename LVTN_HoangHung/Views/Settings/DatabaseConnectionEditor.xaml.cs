using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using LVTN_HoangHung.ViewModels;

namespace LVTN_HoangHung.Views.Settings;

public partial class DatabaseConnectionEditor : UserControl
{
    public DatabaseConnectionEditor()
    {
        InitializeComponent();
        DataContextChanged += (_, e) =>
        {
            if (e.OldValue is DatabaseSettingsViewModel old)
                old.PropertyChanged -= XuLyThayDoiCauHinh;
            if (e.NewValue is DatabaseSettingsViewModel current)
                current.PropertyChanged += XuLyThayDoiCauHinh;
            CapNhatMatKhau();
        };
    }

    private void XuLyThayDoiCauHinh(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DatabaseSettingsViewModel.Password))
            CapNhatMatKhau();
    }

    private void CapNhatMatKhau()
    {
        if (DataContext is DatabaseSettingsViewModel vm && DatabasePassword.Password != vm.Password)
            DatabasePassword.Password = vm.Password;
    }

    private void XuLyNhapMatKhau(object sender, RoutedEventArgs e)
    {
        if (DataContext is DatabaseSettingsViewModel vm)
            vm.Password = DatabasePassword.Password;
    }
}
