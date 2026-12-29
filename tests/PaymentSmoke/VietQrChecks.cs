using System.Windows;
using System.Windows.Media.Imaging;
using LVTN_HoangHung.Configuration;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Services;
using LVTN_HoangHung.ViewModels;
using LVTN_HoangHung.Views.Sales.Dialogs;
using ZXing;

internal static class VietQrChecks
{
    public static readonly StoreSettings Recipient = new()
        { BankBin = "970436", BankAccount = "0000000000", BankAccountName = "TAI KHOAN THU NGHIEM" };

    public static void CheckDialog(Func<FrameworkElement, string, int, int, RenderTargetBitmap> render)
    {
        const string invoice = "HD261227-123";
        var partner = new FinanceCompanyItem { Id = 1, Name = "Tài chính Minh An" };
        var form = new SalePaymentForm(20_000_000, [partner], invoiceCode: invoice, recipient: Recipient);
        var sales = new SaleManagementViewModel { SelectedCustomer = new SaleCustomerOption(1,"Khách hàng mẫu","") };
        sales.TaoHoaDonMoiCommand.Execute(null);
        sales.CheckoutForm = form;
        sales.DialogTitle = "Xác nhận thanh toán";
        sales.DialogMessage = invoice + " · Khách hàng mẫu\n1 sản phẩm · Giảm 1.000.000 ₫";
        sales.ConfirmText = "Lưu thanh toán";
        sales.IsDestructive = false;
        var dialog = new SaleFeedbackDialog { DataContext = sales };
        void Scan(string name, decimal expected, string description = invoice, FrameworkElement? view = null)
        {
            var bmp = render(view ?? dialog, name, 960, 738);
            var pixels = new byte[bmp.PixelWidth * bmp.PixelHeight * 4];
            bmp.CopyPixels(pixels, bmp.PixelWidth * 4, 0);
            var result = new BarcodeReaderGeneric().Decode(pixels, bmp.PixelWidth, bmp.PixelHeight,
                RGBLuminanceSource.BitmapFormat.BGRA32);
            if (result?.Text != VietQrPayload.TaoNoiDungVietQR(Recipient.BankBin, Recipient.BankAccount, expected, description))
                throw new Exception($"Cannot read expected VietQR in {name}.");
            Console.WriteLine($"PASS WPF {name} decoded {expected} VND");
        }
        if (form.Methods.Length != 3 || form.DownMethods.Length != 2 || form.QrImage != null)
            throw new Exception("Unexpected methods or QR for cash.");
        form.MethodIndex = 1;
        Scan("vietqr", 20_000_000);
        form.CashText = "5.000.000";
        Scan("vietqr-split", 5_000_000);
        form.TachKhoanThanhToanCommand.Execute(null);
        Scan("vietqr-balance", 15_000_000);
        foreach (var invalid in new[] { "0", "1,50", "15000001", "x", "" })
        {
            form.CashText = invalid;
            if (form.QrImage != null) throw new Exception("Stale QR for invalid transfer amount.");
        }
        render(dialog, "vietqr-invalid", 960, 738);
        var qrImage = (System.Windows.Controls.Image)dialog.FindName("BankQr");
        if (qrImage.Source != null) throw new Exception("WPF kept an old QR after clearing the amount.");
        form.BoKhoanThanhToanCommand.Execute(form.Parts.Single());
        Scan("vietqr-reset", 20_000_000);
        form.MethodIndex = 2;
        form.Partner = partner;
        form.DownMethod = 1;
        form.DownText = "6.000.000";
        form.ApprovedText = "14.000.000";
        if (form.CanConfirm) throw new Exception("Missing reference and confirmation.");
        form.Reference = "TEST123";
        form.Verified = true;
        Scan("vietqr-finance", 6_000_000);
        if (!form.CanConfirm || form.Rows.Single(x=>x.IsBank).Amount != 6_000_000)
            throw new Exception("Down payment mismatch.");
        form.DownText = "4.000.000";
        if (form.Verified || form.CanConfirm) throw new Exception("Stale verification.");
        Scan("vietqr-adjusted", 4_000_000);
        foreach (var invalid in new[] { "0", "20.000.000", "20000001", "x" })
        {
            form.DownText = invalid;
            if (form.QrImage != null) throw new Exception("Stale down payment QR.");
        }
        form.DownText = "6.000.000";
        form.DownMethod = 0;
        if (form.QrImage != null || form.ShowVietQr) throw new Exception("Cash deposit shows QR.");
        sales.CheckoutForm = new SalePaymentForm(3_000_000, allowFinance:false, invoiceCode:invoice,
            recipient:Recipient) { MethodIndex=1 };
        Scan("vietqr-collect", 3_000_000);
        sales.CheckoutForm = new SalePaymentForm(3_000_000, invoiceCode:invoice,
            recipient:Recipient with { SePayAccountId = Guid.NewGuid(), ProtectedSePayToken = "test" }) { MethodIndex=1 };
        Scan("vietqr-sepay", 3_000_000, sales.CheckoutForm.TransferDescription);
        var transfer = sales.CheckoutForm;
        transfer.CashText = "1.000.000";
        transfer.TachKhoanThanhToanCommand.Execute(null);
        var saved = new SaleInvoiceItem
        {
            Id = 123, Date = new DateTime(2026,12,27), Status = "CHO_THANH_TOAN",
            Lines = [new() { Quantity = 1, Price = 3_000_000 }],
            Payments = transfer.Rows.Select((p, i) => p with { Id = i + 1 }).ToList()
        };
        sales.ViewedInvoice = saved;
        sales.IsDetailsOpen = true;
        var details = new InvoiceDetailsDialog { DataContext = sales };
        render(details, "pending-payments", 960, 738);
        foreach (var row in saved.Payments)
        {
            sales.TransferQr = PendingTransferQr.Tao(saved, row, transfer.Recipient);
            Scan("vietqr-reopen-" + row.Id, row.Amount, row.Reference!, details);
            sales.DongChiTietCommand.Execute(null);
            if (sales.IsQrOpen || !sales.IsDetailsOpen) throw new Exception("Back should leave invoice details open.");
        }
        void Reject(PaymentItem row, StoreSettings settings)
        {
            saved.Payments = [row];
            try { PendingTransferQr.Tao(saved, row, settings); }
            catch (InvalidOperationException) { return; }
            throw new Exception("Unexpected QR for an invalid payment.");
        }
        var pending = saved.Payments.First();
        Reject(pending, transfer.Recipient with { BankAccount = "123456" });
        Reject(pending with { Reference = "HS124X0123456789AB" }, transfer.Recipient);
        Reject(pending with { Amount = 10.5m }, transfer.Recipient);
        Reject(pending with { Method = SalePayment.Finance }, transfer.Recipient);
        foreach (var state in new[] { PaymentItem.Success, PaymentItem.Failed, PaymentItem.Cancelled })
            Reject(pending with { State = state }, transfer.Recipient);
        transfer.Reference = "MANUAL";
        saved.Payments = transfer.Rows;
        sales.TransferQr = PendingTransferQr.Tao(saved, saved.Payments.Last(), transfer.Recipient);
        Scan("vietqr-reopen-manual", 2_000_000, transfer.TransferDescription, details);
        sales.ViewedInvoice = null;
        if (sales.IsQrOpen) throw new Exception("The QR remained visible after a payment update.");
        sales.CheckoutForm = new SalePaymentForm(3_000_000, invoiceCode:invoice, recipient:new()) { MethodIndex=1 };
        render(dialog, "vietqr-unconfigured", 960, 738);
        if (qrImage.Source != null || sales.CheckoutForm.ShowVietQr || !sales.CheckoutForm.CanConfirm ||
            !sales.CheckoutForm.Rows.Single().Pending) throw new Exception("Manual transfer fallback failed.");
    }

    public static void Run()
    {
        // Đối chiếu toàn bộ chuỗi và CRC với ví dụ công khai tại https://vietqr.hvsc.vn/tai-lieu.
        const string sample = "00020101021238580010A000000727012800069704070114190366888899990208QRIBFTTA" +
            "5303704540725000005802VN62100806HD00126304A938";
        if (VietQrPayload.TaoNoiDungVietQR("970407", "19036688889999", 2_500_000m, "HD0012") != sample)
            throw new Exception("VietQR reference payload mismatch.");

        const string down = "00020101021238570010A00000072701270006970468011300110099504460208QRIBFTTA" +
            "5303704540760000005802VN62160812HD261227-1236304F15F";
        if (VietQrPayload.TaoNoiDungVietQR("970468", "0011009950446", 6_000_000.00m, "HD261227-123") != down)
            throw new Exception("VietQR must preserve the account prefix, whole VND amount and invoice code.");

        foreach (var amount in new[] { -1m, 0m, 0.99m, 1_000.01m, 10_000_000_000_000m })
            if (VietQrPayload.KiemTraHopLe("970468", "0011009950446", amount, "HD1") == null)
                throw new Exception($"Unexpected VietQR amount accepted: {amount}.");

        if (VietQrPayload.KiemTraNguoiNhan("97040A", "0011009950446") == null ||
            VietQrPayload.KiemTraNguoiNhan("970468", "0011 009950446") == null ||
            VietQrPayload.KiemTraNguoiNhan("970468", new string('1', 20)) == null ||
            VietQrPayload.KiemTraHopLe("970468", "0011009950446", 1, new string('X', 26)) == null ||
            VietQrPayload.KiemTraHopLe("970468", "0011009950446", 1, "Hóa đơn 1") == null)
            throw new Exception("Unexpected VietQR recipient or description accepted.");
        Console.WriteLine("PASS VietQR reference, exact amount, invoice code, CRC and validation");
    }
}
