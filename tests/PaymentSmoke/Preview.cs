using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Services;
using LVTN_HoangHung.ViewModels;
using LVTN_HoangHung.Views.Suppliers;
using LVTN_HoangHung.Views.Sales.Dialogs;
using LVTN_HoangHung.Views.Reports;

internal static class Preview
{
    public static void Render(bool qrOnly = false)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try { Draw(qrOnly); }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw error;
    }

    private static void Draw(bool qrOnly)
    {
        var app = new Application();
        app.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("/LVTN_HoangHung;component/Resources/Styles/Controls.xaml",UriKind.Relative)
        });
        var dir = Path.Combine(AppContext.BaseDirectory, "preview");
        Directory.CreateDirectory(dir);
        RenderTargetBitmap Save(FrameworkElement view, string name, int width, int height)
        {
            var host = new Border { Background = Brushes.White, Child = view };
            host.Measure(new Size(width,height));
            host.Arrange(new Rect(0,0,width,height));
            host.UpdateLayout();
            Dispatcher.CurrentDispatcher.Invoke(() => {},DispatcherPriority.ApplicationIdle);
            host.UpdateLayout();
            var bmp = new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
            bmp.Render(host);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bmp));
            using var stream=File.Create(Path.Combine(dir,name+".png"));
            png.Save(stream);
            host.Child = null;
            return bmp;
        }
        VietQrChecks.CheckDialog(Save);
        var settingsVm = new SettingsViewModel(new AppSettingsStore(Path.Combine(dir, "settings-test")));
        var settings = new LVTN_HoangHung.Views.Settings.SettingsView(settingsVm);
        settingsVm.Draft = new SettingsDraft(VietQrChecks.Recipient) { UseSePay = true };
        var password = (PasswordBox)settings.FindName("SePayTokenInput");
        password.Password = "mock-token";
        if (string.IsNullOrEmpty(settingsVm.Draft.NewProtectedToken) || settingsVm.Draft.NewProtectedToken.Contains("mock-token"))
            throw new Exception("Token input");
        Save(settings, "sepay-settings", 1200, 1550);
        settingsVm.HuyCommand.Execute(null);
        if (password.Password.Length > 0 || settingsVm.HasChanges) throw new Exception("Cancel settings");
        Console.WriteLine("PASS WPF SePay settings, masked input and cancellation");
        if (qrOnly) return;
        var supplier = new SupplierManagementViewModel();
        var screen = new SupplierManagementView(supplier,false);
        var tabs = (TabControl)screen.Content;
        tabs.SelectedIndex = 1;
        supplier.Finance.TaiLaiCommand.ExecuteAsync(null).GetAwaiter().GetResult();
        Save(screen,"finance-list",1190,810);
        supplier.Finance.Query = "Tài chính mẫu";
        supplier.Finance.Selected = supplier.Finance.Rows.First();
        supplier.Finance.XemChiTietCommand.Execute(null);
        Save(screen,"finance-details",1190,810);
        supplier.Finance.SuaCommand.Execute(null);
        if (supplier.Finance.Draft is { } example)
        {
            example.Name="Tài chính Minh An";
            example.Phone="028 0000 0000";
            example.Email="doisoat@example.com";
            example.Address="Quận 1, TP. Hồ Chí Minh";
            example.Notes="Đối chiếu theo mã hóa đơn.";
        }
        Save(screen,"partners",1190,810);
        if (supplier.Finance.Draft == null || tabs.SelectedIndex != 1) throw new Exception("Partner tab");
        supplier.Finance.DongChiTietCommand.Execute(null);
        supplier.Finance.ThemCommand.Execute(null);
        Save(screen,"finance-add",1000,700);
        if (!supplier.Finance.IsAdding || supplier.Finance.CanSave) throw new Exception("New company form");
        var company = new FinanceCompanyItem { Id=1, Name="Tài chính Minh An" };
        var form = new SalePaymentForm(20_000_000,[company]) { MethodIndex=2,Partner=company,
            DownText="6.000.000",ApprovedText="14.000.000",Verified=true };
        var sales = new SaleManagementViewModel { CheckoutForm=form,DialogTitle="Xác nhận thanh toán",
            DialogMessage="HD261226-007 · Khách hàng mẫu\n1 sản phẩm · Giảm 1.000.000 ₫", ConfirmText="Lưu thanh toán" };
        var dialog = new SaleFeedbackDialog { DataContext=sales };
        sales.SelectedCustomer = new SaleCustomerOption(1,"Khách hàng mẫu","");
        sales.TaoHoaDonMoiCommand.Execute(null);
        sales.DialogTitle="Xác nhận thanh toán";
        sales.DialogMessage="HD261226-007 · Khách hàng mẫu\n1 sản phẩm · Giảm 1.000.000 ₫";
        sales.ConfirmText="Lưu thanh toán";
        sales.IsDestructive=false;
        Save(dialog,"checkout",720,840);
        if (!form.CanConfirm || form.MethodIndex!=2) throw new Exception($"Checkout binding {form.MethodIndex} {form.Error}");
        var date = new DateTime(2026,12,26,9,15,0);
        sales.ViewedInvoice = new() { Id=7, Date=date, CustomerName="Khách hàng mẫu",Status="DA_XAC_NHAN",
            Lines=[new() {Name="Điện thoại mẫu",Description="256 GB · Xanh", Price=21_000_000, Quantity=1, Discount=1_000_000,
                Serials=["HS-007"]}], Payments=form.Rows.Select(p=>p with { Time=date }).ToList() };
        Save(new InvoiceDetailsDialog { DataContext=sales },"details",1080,640);
        var report = new ReportViewModel { Kind="Thanh toán",From=date.Date,To=date.Date };
        report.Data=new ReportSnapshot { Filter=new(date.Date,date.Date,Label:"Tất cả thương hiệu • Tất cả danh mục • Tất cả sản phẩm"),
            Sales=[],Purchases=[],Stock=[],Warranties=[],Updated=date,Payments=[
            new("TIEN_MAT",null,2,11_000_000),new("CHUYEN_KHOAN",null,1,15_000_000),new("TRA_GOP",company.Name,1,14_000_000)]};
        Save(new ReportView(report,false),"report",1180,780);
        Console.WriteLine("PASS WPF render partners, checkout, details, report");
    }
}
