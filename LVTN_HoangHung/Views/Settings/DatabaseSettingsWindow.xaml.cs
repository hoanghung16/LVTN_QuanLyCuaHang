using System.Windows;
using LVTN_HoangHung.ViewModels;

namespace LVTN_HoangHung.Views.Settings;

public partial class DatabaseSettingsWindow : Window
{
    public DatabaseSettingsWindow() : this(new DatabaseSettingsViewModel()) { }
    public DatabaseSettingsWindow(DatabaseSettingsViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
        vm.Saved += () => Dispatcher.BeginInvoke(new Action(() => DialogResult = true));
        Closing += (_, e) => { if (vm.IsBusy) e.Cancel = true; };
    }
}
