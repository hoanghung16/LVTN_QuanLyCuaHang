using System.Windows.Controls;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.ViewModels;
using LVTN_HoangHung.Views.Sales;

internal static partial class Program
{
    private sealed class SaleStub : ISaleRepository
    {
        public Task<List<SaleVariantItem>> TaiBienTheAsync()
        {
            var products = new (string Name, string Brand, string Category, string Specs, int Price, int Stock)[]
            {
                ("iPhone 16 Pro", "Apple", "Điện thoại", "256 GB · Titan tự nhiên", 27990000, 8),
                ("Galaxy S25 Ultra", "Samsung", "Điện thoại", "12 GB · 512 GB · Đen", 30990000, 12),
                ("AirPods Pro 2", "Apple", "Tai nghe", "USB-C · Trắng", 5490000, 5),
                ("Cáp sạc USB-C", "Anker", "Phụ kiện", "1 m · Đen", 250000, 28),
                ("iPhone 15", "Apple", "Điện thoại", "128 GB · Hồng", 14990000, 0),
                ("Củ sạc nhanh 25W", "Samsung", "Phụ kiện", "USB-C · Trắng", 490000, 17),
                ("Galaxy Buds3 Pro", "Samsung", "Tai nghe", "Bạc", 4290000, 6),
                ("iPhone 16 Plus", "Apple", "Điện thoại", "256 GB · Xanh", 23990000, 7),
                ("Ốp lưng silicone", "Apple", "Phụ kiện", "iPhone 16 · Xanh", 990000, 22)
            };
            return Task.FromResult(products.Select((p,i) => new SaleVariantItem
            {
                Id=i+1, Name=p.Name, Description=$"BT{i+1:D3} · {p.Specs}", Category=p.Category,
                Stock=p.Stock, Brand=p.Brand, Price=p.Price, RequiresSerial=p.Category!="Phụ kiện",
                AvailablePromotions = i==0 ? [new() { Id=1, Name="Ưu đãi cuối năm", DiscountType="PHAN_TRAM", Value=5 }] : []
            }).ToList());
        }
        public Task<List<SaleCustomerOption>> TaiKhachHangAsync() =>
            Task.FromResult<List<SaleCustomerOption>>([new(1,"Nguyễn Minh Anh","0900000000")]);
        public Task<List<SaleInvoiceItem>> TaiLichSuAsync() => Task.FromResult<List<SaleInvoiceItem>>([]);
        public Task KiemTraSeriAsync(string serial, int variantId, int invoiceId) => Task.CompletedTask;
        private SaleInvoiceItem saved = new();
        public Task<SaleInvoiceItem> TaiDuLieuAsync(int id) => Task.FromResult(new SaleInvoiceItem
        {
            Id = id, CustomerId = saved.CustomerId, CustomerName = saved.CustomerName, CustomerPhone = saved.CustomerPhone,
            Lines = saved.Lines.Select(x => x.SaoChep(false)).ToList(),
            Status = id == 1 ? "NHAP" : "DA_XAC_NHAN",
            Payments = id == 1 ? [] : [new(SalePayment.Cash, saved.Total, PaymentItem.Success)]
        });
        public Task<SaleInvoiceItem> LuuAsync(SaleInvoiceItem draft, string? expected, string action)
        {
            saved = new SaleInvoiceItem
            {
                Id = 1, CustomerId = draft.CustomerId, CustomerName = draft.CustomerName, CustomerPhone = draft.CustomerPhone,
                Lines = draft.Lines, Status = action, SellerName = "Trần Quốc Bảo"
            };
            return Task.FromResult(saved);
        }
        public Task<SaleInvoiceItem> CapNhatThanhToanAsync(int id, string expected, int paymentId, string state, string? bankCode, DateTime? receivedAt = null) => throw new NotSupportedException();
        public Task<SaleInvoiceItem> ThuBuAsync(int id, string expected, IReadOnlyList<PaymentItem> rows) => throw new NotSupportedException();
    }

    private static void CheckInvoiceEditor()
    {
        var vm = new SaleManagementViewModel(new SaleStub(), new CustomerRepository());
        var page = new SaleManagementView(vm, false);
        vm.TaiDuLieuAsync().GetAwaiter().GetResult();
        Render(page, "invoice-empty");
        vm.CustomerSearchText = "minh anh";
        Render(page, "invoice-search", 966, 754);
        vm.ChonKhachHangCommand.Execute(vm.CustomerMatches.Single());
        vm.SearchText = "cap sac";
        vm.SelectedVariant = vm.Variants.Single();
        vm.DieuChinhSoLuongCommand.Execute("+");
        vm.ThemDongHangCommand.Execute(null);
        Check(vm.CanSave && vm.Lines.Single().Quantity == 2, "Find accessory and set quantity");
        vm.DatLaiBoLocCommand.Execute(null);
        vm.SelectedVariant = vm.Variants.First();
        vm.SerialInput = "SN00001";
        vm.QuetSeriCommand.ExecuteAsync(null).GetAwaiter().GetResult();
        Check(!vm.CanSave && !vm.CanChooseVariant, "Pending serial locks selection and save");
        vm.ThemDongHangCommand.Execute(null);
        vm.PromotionChoices.Single().IsSelected = true;
        var before = vm.LayDuLieuHoaDon();
        Check(vm.CanCheckout && before.Total == 27_090_500, "Invoice total with product-specific discount");
        Render(page, "invoice-ready");
        vm.SearchText = "tai nghe";
        vm.SuaDongHangCommand.Execute(vm.Lines[0]);
        vm.QuantityText = "4";
        Render(page, "invoice-edit", 968, 750);
        Check(!vm.CanCheckout && vm.IsEditingLine && vm.LayDuLieuHoaDon().Fingerprint == before.Fingerprint, "Edit filtered line without changing totals");
        vm.HuySuaDongHangCommand.Execute(null);
        Check(vm.CanCheckout && vm.LayDuLieuHoaDon().Fingerprint == before.Fingerprint, "Cancel edit preserves original quantities");
        vm.SuaDongHangCommand.Execute(vm.Lines[1]);
        vm.SerialInput = "SN00002";
        vm.QuetSeriCommand.ExecuteAsync(null).GetAwaiter().GetResult();
        vm.OffersExpanded = true;
        Render(page, "invoice-serial", 968, 710);
        Check(((ScrollViewer)page.FindName("SalesScroller")).ScrollableHeight == 0, "No page scroll at laptop size");
        Check(!((Button)page.FindName("CheckoutButton")).IsEnabled && vm.PendingSerials.Count == 2, "Serial editor blocks payment");
        vm.ThemDongHangCommand.Execute(null);
        Check(vm.CanCheckout && vm.Lines.Count == 2 && vm.Lines[1].Quantity == 2 && vm.LayDuLieuHoaDon().Total == 53_681_000,
            "Updating a serialized line replaces it and retains its promotion");
        vm.SuaDongHangCommand.Execute(vm.Lines[0]);
        vm.QuantityText = "29";
        vm.ThemDongHangCommand.Execute(null);
        Check(vm.IsDialogOpen && vm.IsEditingLine && vm.Lines[0].Quantity == 2, "Out-of-stock edit keeps original line");
        vm.DongHopThoaiCommand.Execute(null);
        vm.QuantityText = "3";
        vm.ThemDongHangCommand.Execute(null);
        Check(vm.CanCheckout && vm.Lines[0].Quantity == 3, "Correct quantity after validation");
        vm.SerialInput = "";
        vm.SelectedVariant = vm.Variants.First();
        vm.SerialInput = "sn00002";
        vm.QuetSeriCommand.ExecuteAsync(null).GetAwaiter().GetResult();
        Check(vm.IsDialogOpen && vm.PendingSerials.Count == 0 && !vm.CanSave, "Reject duplicate serial without changing the invoice");
        vm.DongHopThoaiCommand.Execute(null);
        vm.XoaDanhSachSeriCommand.Execute(null);
        vm.LuuHoaDonNhapCommand.ExecuteAsync(null).GetAwaiter().GetResult();
        Check(vm.CanCancel && !vm.HasChanges && vm.History.Count == 1, "Draft saved without changing totals");
        vm.SelectedTab = 1;
        vm.HistorySearch = "tran quoc bao";
        Check(vm.History.Single().SellerDisplay == "Trần Quốc Bảo", "Search invoices by seller name");
        vm.HistorySearch = "";
        Render(page, "invoice-history", 966, 754);
        vm.SelectedHistory = vm.History.Single();
        vm.MoLichSuHoaDonCommand.ExecuteAsync(null).GetAwaiter().GetResult();
        Render(page, "invoice-draft", 966, 754);
        Check(vm.SelectedTab == 0 && vm.RequiresPromotionSelection && vm.OffersExpanded && !vm.CanCheckout,
            "Reopened draft requires promotion confirmation");
        vm.SelectedHistory = new SaleInvoiceItem { Id = 2 };
        vm.MoLichSuHoaDonCommand.ExecuteAsync(null).GetAwaiter().GetResult();
        Render(page, "invoice-paid", 966, 754);
        Check(!vm.CanEdit && vm.CanPrint && ((Button)page.FindName("PrintButton")).Visibility == System.Windows.Visibility.Visible,
            "Paid invoice is read-only and printable");
    }
}
