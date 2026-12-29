namespace LVTN_HoangHung.Items;

public sealed record DashboardRevenueDay(DateTime Date, decimal Revenue);
public sealed record DashboardChartDay(DateTime Date, decimal Revenue, double Height, bool IsSelected)
{
    public string Label => Date.ToString("dd/MM");
    public string Tooltip => $"{Date:dd/MM/yyyy}: {SaleInvoiceItem.DinhDangTien(Revenue)}";
}
public sealed record DashboardStockItem
{
    public int ProductId { get; init; }
    public string Name { get; init; } = "";
    public string Brand { get; init; } = "";
    public long Stock { get; init; }
    public bool IsActive { get; init; }
    public string Code => $"SP{ProductId:000}";
    public string StockText => Stock == 0 ? "Hết hàng" : $"Còn {Stock.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("vi-VN"))}";
}
public sealed record DashboardInvoiceItem(int Id, DateTime Date, string Customer, decimal Total, string Status, bool Paid)
{
    public string Code => $"HD{Date:yyMMdd}-{Id:000}";
    public string DateText => Date.ToString("dd/MM HH:mm");
    public string TotalText => SaleInvoiceItem.DinhDangTien(Total);
    public bool PendingPartner { get; init; }
    public string StateLabel => Status == "CHO_THANH_TOAN" ? "Chờ thanh toán" : PendingPartner ? "Chờ đối tác" : Status is "DA_HUY" or "HUY" ? "Đã hủy" : Status == "NHAP" ? "Nháp" : Paid ? "Đã thanh toán" : "Chưa thanh toán";
}
public sealed record DashboardSnapshot
{
    public DateTime Day { get; init; }
    public List<DashboardRevenueDay> RevenueDays { get; init; } = new();
    public int CompletedInvoices { get; init; }
    public long TotalStock { get; init; }
    public int ProductCount { get; init; }
    public int StockItemCount { get; init; }
    public int LowStockCount { get; init; }
    public int OutOfStockCount { get; init; }
    public int PendingPurchases { get; init; }
    public int DraftSales { get; init; }
    public int OpenWarranties { get; init; }
    public int WarrantiesDueToday { get; init; }
    public int OverdueWarranties { get; init; }
    public List<DashboardStockItem> LowStock { get; init; } = new();
    public List<DashboardInvoiceItem> RecentInvoices { get; init; } = new();
}
public enum DashboardDestination { Sales, Purchases, Products, SalesHistory }
public sealed record DashboardNavigationRequest(DashboardDestination Destination, int? InvoiceId = null);
