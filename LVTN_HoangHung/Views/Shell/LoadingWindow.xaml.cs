using System.Windows;
using LVTN_HoangHung.ViewModels;
using LVTN_HoangHung.Views.Settings;

namespace LVTN_HoangHung.Views.Shell;

// Màn hình chờ; App điều phối việc chuyển sang cửa sổ chính.
public partial class LoadingWindow : Window
{
    private readonly StartupConnectionViewModel viewModel;
    private readonly CancellationTokenSource closing = new();
    private TaskCompletionSource<bool>? retry;
    public LoadingWindow()
        : this(new StartupConnectionViewModel()) { }

    public LoadingWindow(StartupConnectionViewModel viewModel)
    {
        InitializeComponent();
        this.viewModel = viewModel;
        DataContext = viewModel;
        Closed += (_, _) => { closing.Cancel(); retry?.TrySetResult(false); };
    }

    public async Task<string?> ChoKetNoiCoSoDuLieuAsync()
    {
        while (IsVisible && !closing.IsCancellationRequested)
        {
            retry = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            if (await viewModel.XacMinhKetNoiAsync(closing.Token))
                return IsVisible && !closing.IsCancellationRequested ? viewModel.VerifiedConnectionString : null;
            if (!IsVisible || closing.IsCancellationRequested || !await retry.Task)
                return null;
        }
        return null;
    }

    private void ThuKetNoiLai(object sender, RoutedEventArgs e) => retry?.TrySetResult(true);

    private void MoCauHinhKetNoi(object sender, RoutedEventArgs e)
    {
        if (viewModel.IsChecking) return;
        var configuration = new DatabaseSettingsWindow { Owner = this };
        if (configuration.ShowDialog() == true) retry?.TrySetResult(true);
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
