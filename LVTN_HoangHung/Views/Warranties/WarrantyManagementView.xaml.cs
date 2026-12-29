using CommunityToolkit.Mvvm.Input;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Services;
using LVTN_HoangHung.ViewModels;

namespace LVTN_HoangHung.Views.Warranties;

public partial class WarrantyManagementView : UserControl
{
    private readonly WarrantyManagementViewModel viewModel;
    private IInputElement? previousFocus;
    private bool overlayWasOpen;

    public WarrantyManagementView() : this(new WarrantyManagementViewModel()) { }
    public WarrantyManagementView(WarrantyManagementViewModel viewModel, bool loadOnOpen = true)
    {
        InitializeComponent();
        this.viewModel = viewModel;
        DataContext = viewModel;
        DetailsOverlay.SaveCommand = new RelayCommand(ReceiptEditor.LuuPhieuHienTai);
        viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is not (nameof(viewModel.IsAddOpen) or nameof(viewModel.IsDialogOpen)))
                return;
            var isOpen = viewModel.IsAddOpen || viewModel.IsDialogOpen;
            if (isOpen == overlayWasOpen)
                return;
            overlayWasOpen = isOpen;
            if (isOpen)
            {
                previousFocus = Keyboard.FocusedElement;
                Dispatcher.BeginInvoke(() =>
                {
                    if (viewModel.IsDialogOpen)
                        ConfirmOverlay.FocusConfirm();
                    else if (viewModel.IsAddOpen)
                        AddOverlay.FocusSerial();
                });
            }
            else
                previousFocus?.Focus();
        };
        if (loadOnOpen)
            Loaded += async (_, _) => await viewModel.TaiDuLieuAsync();
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape || viewModel.IsBusy)
                return;
            if (viewModel.IsDialogOpen)
                viewModel.DongHopThoaiCommand.Execute(null);
            else if (viewModel.IsAddOpen)
                viewModel.HuySuaCommand.Execute(null);
            else
                return;
            e.Handled = true;
        };
    }

    private void InPhieuBaoHanh(object sender, RoutedEventArgs e)
    {
        if (!viewModel.CanPrint || viewModel.SelectedReceipt is not { } receipt)
            return;
        try
        {
            var dialog = new PrintDialog();
            if (dialog.ShowDialog() != true)
                return;
            var document = TaoBanInPhieuBaoHanh(receipt);
            document.PageWidth = dialog.PrintableAreaWidth;
            document.PageHeight = dialog.PrintableAreaHeight;
            dialog.PrintDocument(((IDocumentPaginatorSource)document).DocumentPaginator, receipt.Code);
            MessageBox.Show(Window.GetWindow(this), $"Đã gửi lệnh in phiếu bảo hành {receipt.Code}.", "In phiếu bảo hành", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            MessageBox.Show(Window.GetWindow(this), "Không thể in phiếu. Hãy kiểm tra máy in và thử lại.", "In phiếu bảo hành", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    public static FlowDocument TaoBanInPhieuBaoHanh(WarrantyItem item)
    {
        var document = new FlowDocument
        {
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 12,
            PagePadding = new Thickness(36),
            ColumnWidth = double.PositiveInfinity
        };
        document.Blocks.Add(new Paragraph(new Run(AppSettingsStore.Instance.Current.StoreName)) { FontSize = 18, FontWeight = FontWeights.Bold });
        document.Blocks.Add(new Paragraph(new Run("PHIẾU BẢO HÀNH")) { FontSize = 22, FontWeight = FontWeights.Bold });
        foreach (var line in new[] { $"Mã phiếu: {item.Code}", $"Thiết bị: {item.Product}", $"Sê-ri: {item.Serial}",
            $"Khách hàng: {item.Customer} · {item.Phone}", $"Hóa đơn: {item.Device?.Invoice}",
            item.Device?.WarrantyPeriod ?? "", $"Ngày nhận: {item.ReceivedText} · Hẹn trả: {item.DueText}",
            $"Trạng thái: {item.StatusText} · Ngày trả: {item.ReturnedText}", $"Lỗi / tình trạng: {item.Problem}",
            $"Nội dung xử lý: {item.Resolution}", $"Ghi chú: {item.Notes}", "\nNgười tiếp nhận                                      Khách hàng" })
            document.Blocks.Add(new Paragraph(new Run(line)));
        return document;
    }
}
