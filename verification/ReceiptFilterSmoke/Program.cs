using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.ViewModels;
using LVTN_HoangHung.Views.Purchases;
using LVTN_HoangHung.Views.Suppliers;

static class Program
{
    static int checks;
    static readonly DateTime day=DateTime.Today;
    static void Check(bool result,string message)
    { if (!result) throw new Exception(message); checks++; Console.WriteLine("PASS: "+message); }
    static void Ids(IEnumerable<int> actual,string message,params int[] expected)
        => Check(actual.Order().SequenceEqual(expected.Order()),message);
    static IEnumerable<int> ReceiptIds(SupplierManagementViewModel vm) => vm.Receipts.Select(x=>x.Id);
    static IEnumerable<int> HistoryIds(PurchaseManagementViewModel vm) => vm.HistoryView.Cast<PurchaseReceiptItem>().Select(x=>x.Id);

    [STAThread] static int Main()
    {
        try
        {
            var app=new Application { ShutdownMode=ShutdownMode.OnExplicitShutdown };
            app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source=new Uri("/LVTN_HoangHung;component/Resources/Styles/Controls.xaml",UriKind.Relative) });
            var errors=new BindingErrors(); PresentationTraceSources.DataBindingSource.Listeners.Add(errors);
            var supplier=new SupplierManagementViewModel();
            var one=new SupplierItem { Id=1,Name="Nhà cung cấp A",Phone="0901234567",Receipts=Rows().ToList() };
            var two=new SupplierItem { Id=2,Name="Nhà cung cấp B",Receipts=new() { new SupplierReceiptItem { Id=6,Date=DateOnly.FromDateTime(day),Status="Đã xác nhận",Paid=false } } };
            typeof(SupplierManagementViewModel).GetField("all",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(supplier,new List<SupplierItem> { one,two });
            supplier.SearchCommand.Execute(null);
            Ids(ReceiptIds(supplier),"supplier initially shows every receipt",1,2,3,4,5);
            supplier.ReceiptPaymentFilter="Đã thanh toán";
            Ids(ReceiptIds(supplier),"supplier paid filter uses actual payment flag",1,5);
            supplier.ReceiptFilter="Đã xác nhận";
            Ids(ReceiptIds(supplier),"supplier status and payment combine",1);
            supplier.ReceiptPaymentFilter="Chưa thanh toán";
            Ids(ReceiptIds(supplier),"supplier unpaid confirmed receipts",2);
            supplier.ReceiptSearch=one.Receipts.Single(x=>x.Id==2).Code;
            Ids(ReceiptIds(supplier),"supplier receipt search combines with payment",2);
            supplier.ReceiptSearch=one.Receipts.Single(x=>x.Id==1).Code;
            Ids(ReceiptIds(supplier),"supplier incompatible filters show no rows");
            supplier.SelectedSupplier=two;
            Check(supplier.ReceiptPaymentFilter==supplier.PaymentFilters[0] && supplier.ReceiptFilter==supplier.ReceiptStatuses[0] && supplier.ReceiptSearch=="","changing supplier resets linked receipt filters");
            Ids(ReceiptIds(supplier),"changing supplier uses only its linked receipts",6);
            supplier.SelectedSupplier=one;

            var purchase=new PurchaseManagementViewModel();
            foreach(var row in one.Receipts)
                purchase.History.Add(new PurchaseReceiptItem { Id=row.Id,Date=day,SupplierId=1,SupplierName="Nhà cung cấp A",Paid=row.Paid,
                    Status=row.Status=="Đã xác nhận"?"DA_XAC_NHAN":row.Status=="Nháp"?"NHAP":"DA_HUY" });
            Ids(HistoryIds(purchase),"purchase initially shows all history",1,2,3,4,5);
            purchase.HistoryPaymentFilter="Đã thanh toán";
            Ids(HistoryIds(purchase),"purchase paid filter",1,5);
            purchase.HistoryStatus="Đã xác nhận";
            Ids(HistoryIds(purchase),"purchase status and payment combine",1);
            purchase.FromDate=day.AddDays(1);
            Ids(HistoryIds(purchase),"purchase start date combines with payment");
            purchase.FromDate=null;purchase.ToDate=day.AddDays(-1);
            Ids(HistoryIds(purchase),"purchase end date combines with payment");
            purchase.ToDate=null;purchase.HistorySearch="cung cấp a";
            Ids(HistoryIds(purchase),"purchase supplier search combines with payment",1);
            purchase.HistoryPaymentFilter="Chưa thanh toán";
            Ids(HistoryIds(purchase),"purchase unpaid confirmed receipt",2);
            purchase.HistoryStatus="Nháp";
            Ids(HistoryIds(purchase),"purchase unpaid draft receipt",3);
            purchase.HistoryPaymentFilter="Đã thanh toán";
            Ids(HistoryIds(purchase),"purchase incompatible filters show no rows");
            purchase.HistoryPaymentFilter=purchase.PaymentFilters[0];purchase.HistoryStatus=purchase.StatusFilters[0];purchase.HistorySearch="";

            var host=new Window { Width=1240,Height=1000,Left=-10000,ShowInTaskbar=false };
            var supplierView=new SupplierManagementView(supplier,false);host.Content=supplierView;host.Show();Pump();
            var linked=(DataGrid)supplierView.FindName("ReceiptList");
            foreach(var width in new[] { 1240,1000 })
            {
                host.Width=width;Pump();
                linked.ScrollIntoView(linked.Items[0],linked.Columns.Last());Pump();
                var viewButtons=Children<Button>(linked).Where(x=>x.Content as string=="Xem phiếu").ToList();
                Check(viewButtons.Count>0 && viewButtons.All(Fits),$"supplier view receipt label fits at {width}");
                Check(linked.Columns.Last().ActualWidth>=viewButtons[0].ActualWidth+16,$"supplier action column fits its button at {width}");
                var supplierList=(DataGrid)supplierView.FindName("SupplierList");
                supplierList.ScrollIntoView(one,supplierList.Columns.Last());Pump();
                var codeButtons=Children<Button>(supplierList).Where(x=>x.Content as string==one.LatestReceipt!.Code).ToList();
                Check(codeButtons.Count>0 && codeButtons.All(Fits),$"full linked receipt code fits at {width}");
                Capture(supplierView,$"supplier-{width}.png");
            }
            ((ComboBox)supplierView.FindName("ReceiptPaymentFilterBox")).SelectedItem="Đã thanh toán";Pump();
            Ids(ReceiptIds(supplier),"supplier payment ComboBox updates rows",1,5);
            supplier.ReceiptPaymentFilter=supplier.PaymentFilters[0];

            var purchaseView=new PurchaseManagementView(purchase,false);host.Content=purchaseView;host.Width=1240;Pump();
            var history=(DataGrid)purchaseView.FindName("HistoryList");
            history.ScrollIntoView(history.Items[0],history.Columns.Last());Pump();
            var actions=Children<Button>(history).Where(x=>x.Content as string is "Xem phiếu" or "Mở").ToList();
            Check(actions.Count>0 && actions.All(Fits),"purchase action labels fit buttons");
            Check(history.Columns.Last().ActualWidth>=176,"purchase action column fits both buttons and spacing");
            Capture(purchaseView,"purchase-1240.png");
            host.Width=900;Pump();Capture(purchaseView,"purchase-900.png");
            Check(history.Columns[0].ActualWidth>=140,"narrow history keeps full receipt code column and can scroll");
            ((ComboBox)purchaseView.FindName("HistoryPaymentFilterBox")).SelectedItem="Chưa thanh toán";Pump();
            Ids(HistoryIds(purchase),"purchase payment ComboBox updates rows",2,3,4);
            Check(errors.Messages.Count==0,"no binding errors: "+string.Join(" | ",errors.Messages));
            host.Close();app.Shutdown();
            Console.WriteLine($"PASS: {checks} receipt filter/layout checks; no SQL access or writes.");return 0;
        }
        catch(Exception ex) { Console.Error.WriteLine(ex);return 1; }
    }
    static IEnumerable<SupplierReceiptItem> Rows()
    {
        for(int id=1;id<=5;id++) yield return new SupplierReceiptItem { Id=id,Date=DateOnly.FromDateTime(day),
            Status=id<=2?"Đã xác nhận":id==3?"Nháp":"Đã hủy",Paid=id is 1 or 5,Total=266666664m,Quantity=12 };
    }
    static bool Fits(Button button)
    {
        var formatted=new FormattedText(button.Content?.ToString()??"",CultureInfo.GetCultureInfo("vi-VN"),FlowDirection.LeftToRight,
            new Typeface(button.FontFamily,button.FontStyle,button.FontWeight,button.FontStretch),button.FontSize,Brushes.Black,1);
        return button.ActualWidth-button.Padding.Left-button.Padding.Right-button.BorderThickness.Left-button.BorderThickness.Right >= formatted.WidthIncludingTrailingWhitespace-1;
    }
    static void Pump() => Dispatcher.CurrentDispatcher.Invoke(()=>{},DispatcherPriority.ContextIdle);
    static IEnumerable<T> Children<T>(DependencyObject root) where T:DependencyObject
    {
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
        {
            var child=VisualTreeHelper.GetChild(root,i);if(child is T value) yield return value;
            foreach(var descendant in Children<T>(child)) yield return descendant;
        }
    }
    static void Capture(FrameworkElement view,string file)
    {
        Directory.CreateDirectory("artifacts");var bitmap=new RenderTargetBitmap((int)view.ActualWidth,(int)view.ActualHeight,96,96,PixelFormats.Pbgra32);
        bitmap.Render(view);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream=File.Create(Path.Combine("artifacts",file));encoder.Save(stream);
    }
    sealed class BindingErrors:TraceListener
    {
        public List<string> Messages {get;}=new();
        public override void Write(string? message){}
        public override void WriteLine(string? message){if(!string.IsNullOrEmpty(message))Messages.Add(message);}
    }
}
