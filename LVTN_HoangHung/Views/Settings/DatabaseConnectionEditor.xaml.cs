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
                old.PropertyChanged -= ViewModelChanged;
            if (e.NewValue is DatabaseSettingsViewModel current)
                current.PropertyChanged += ViewModelChanged;
            UpdatePassword();
        };
    }

    private void ViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DatabaseSettingsViewModel.Password))
            UpdatePassword();
    }

    private void UpdatePassword()
    {
        if (DataContext is DatabaseSettingsViewModel vm && DatabasePassword.Password != vm.Password)
            DatabasePassword.Password = vm.Password;
    }

    private void DatabasePassword_Changed(object sender, RoutedEventArgs e)
    {
        if (DataContext is DatabaseSettingsViewModel vm)
            vm.Password = DatabasePassword.Password;
    }
}
