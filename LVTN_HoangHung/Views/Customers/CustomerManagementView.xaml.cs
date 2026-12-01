using LVTN_HoangHung.Items;
using LVTN_HoangHung.ViewModels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace LVTN_HoangHung.Views.Customers;

public partial class CustomerManagementView : UserControl
{
    private readonly CustomerManagementViewModel viewModel;
    private IInputElement? previousFocus;
    private IInputElement? addFocus;

    public CustomerManagementView() : this(new CustomerManagementViewModel()) { }

    public CustomerManagementView(CustomerManagementViewModel viewModel, bool loadOnOpen = true)
    {
        InitializeComponent();
        this.viewModel = viewModel;
        DataContext = viewModel;
        if (loadOnOpen) Loaded += async (_, _) => await viewModel.LoadAsync();
        viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(viewModel.IsAddOpen))
            {
                if (viewModel.IsAddOpen)
                {
                    addFocus = Keyboard.FocusedElement;
                    Dispatcher.BeginInvoke(() => AddOverlay.FocusName());
                }
                else addFocus?.Focus();
            }
            if (e.PropertyName == nameof(viewModel.HasDraft))
            {
                DetailsColumn.Width = viewModel.HasDraft ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
                DetailsColumn.MinWidth = viewModel.HasDraft ? 300 : 0;
                DetailsGap.Width = new GridLength(viewModel.HasDraft ? 20 : 0);
            }
            if (e.PropertyName == nameof(viewModel.IsEditing) && viewModel.IsEditing)
                Dispatcher.BeginInvoke(() => { EditName.Focus(); EditName.SelectAll(); });
            if (e.PropertyName == nameof(viewModel.IsDialogOpen) && viewModel.IsDialogOpen)
            {
                previousFocus = Keyboard.FocusedElement;
                Dispatcher.BeginInvoke(() => FeedbackOverlay.FocusConfirm());
            }
            if (e.PropertyName == nameof(viewModel.IsInvoiceOpen) && viewModel.IsInvoiceOpen)
            {
                previousFocus = Keyboard.FocusedElement;
                Dispatcher.BeginInvoke(() => InvoiceOverlay.FocusClose());
            }
            if ((e.PropertyName == nameof(viewModel.IsDialogOpen) && !viewModel.IsDialogOpen)
                || (e.PropertyName == nameof(viewModel.IsInvoiceOpen) && !viewModel.IsInvoiceOpen))
                previousFocus?.Focus();
        };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape || viewModel.IsBusy) return;
            if (viewModel.IsDialogOpen) viewModel.CloseDialogCommand.Execute(null);
            else if (viewModel.IsInvoiceOpen) viewModel.CloseInvoiceCommand.Execute(null);
            else if (viewModel.IsAddOpen) viewModel.CancelAddCommand.Execute(null);
            else if (viewModel.IsEditing) viewModel.CancelCommand.Execute(null);
            else viewModel.CloseDetailsCommand.Execute(null);
            e.Handled = true;
        };
    }

    private void InvoiceList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ItemsControl.ContainerFromElement(InvoiceList, e.OriginalSource as DependencyObject) is DataGridRow)
            viewModel.OpenInvoiceCommand.Execute(null);
    }

    private void PrintInvoice_Click(object sender, RoutedEventArgs e)
    {
        if (!viewModel.CanViewInvoice || viewModel.SelectedInvoice is not { } invoice) return;
        var print = new PrintDialog();
        if (print.ShowDialog() != true) return;
        try
        {
            var document = CreateInvoiceDocument(invoice, viewModel.SelectedCustomer!);
            document.PageWidth = print.PrintableAreaWidth;
            document.PageHeight = print.PrintableAreaHeight;
            print.PrintDocument(((IDocumentPaginatorSource)document).DocumentPaginator, invoice.Code);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            MessageBox.Show(Window.GetWindow(this), "Không thể in hóa đơn. Hãy kiểm tra máy in và thử lại.", "In hóa đơn", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    public static FlowDocument CreateInvoiceDocument(CustomerInvoiceItem invoice, CustomerItem customer)
    {
        var document = new FlowDocument { FontFamily = new FontFamily("Segoe UI"), FontSize = 12, PagePadding = new Thickness(36), ColumnWidth = double.PositiveInfinity };
        document.Blocks.Add(new Paragraph(new Run("HOÀNG HƯNG · HÓA ĐƠN BÁN HÀNG")) { FontSize = 20, FontWeight = FontWeights.Bold });
        document.Blocks.Add(new Paragraph(new Run($"{invoice.Code} · {invoice.Date:dd/MM/yyyy HH:mm}\n{invoice.StatusText}\nKhách hàng: {customer.Code} · {customer.Name}\nĐiện thoại: {customer.Phone}\nĐịa chỉ: {customer.Address}")));
        var table = new Table { CellSpacing = 0 };
        foreach (var width in new[] { 3d, 1d, 1.7d, 1.7d, 1.7d }) table.Columns.Add(new TableColumn { Width = new GridLength(width, GridUnitType.Star) });
        var group = new TableRowGroup();
        table.RowGroups.Add(group);
        void AddRow(params string[] cells)
        {
            var row = new TableRow();
            foreach (var cell in cells) row.Cells.Add(new TableCell(new Paragraph(new Run(cell))) { Padding = new Thickness(5), BorderBrush = Brushes.LightGray, BorderThickness = new Thickness(0, 0, 0, 1) });
            group.Rows.Add(row);
        }
        AddRow("Sản phẩm / Biến thể", "SL", "Đơn giá", "Giảm giá", "Thành tiền");
        foreach (var line in invoice.Lines) AddRow($"{line.Product}\n{line.Variant}", line.Quantity.ToString(), line.PriceText, CustomerInvoiceItem.Money(line.Discount), line.TotalText);
        document.Blocks.Add(table);
        document.Blocks.Add(new Paragraph(new Run($"Tổng thanh toán: {invoice.TotalText}")) { FontWeight = FontWeights.Bold, TextAlignment = TextAlignment.Right });
        return document;
    }
}
