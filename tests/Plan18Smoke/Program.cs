using LVTN_HoangHung.Data;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Models;
using LVTN_HoangHung.ViewModels;
using LVTN_HoangHung.Validation;
using Microsoft.EntityFrameworkCore;
using System.Windows.Threading;

var instance = args.FirstOrDefault() ?? throw new ArgumentException("Use the new LocalDB instance from Prepare.ps1.");
if (!System.Text.RegularExpressions.Regex.IsMatch(instance, @"^HSApp[a-zA-Z0-9_]+$")) throw new ArgumentException("LocalDB test instance required");
DbConnection.DatKetNoiChoPhien($@"Server=(localdb)\{instance};Database=QuanLyCuaHangDienThoai;Integrated Security=True;TrustServerCertificate=True");
await using var db = DbConnection.TaoNguCanhDuLieu();
static void Check(bool ok, string name)
{
    if (!ok) throw new Exception(name);
    Console.WriteLine("PASS " + name);
}
static async Task Reject(Func<Task> operation, string name)
{
    try { await operation(); }
    catch (InvalidOperationException e) { Console.WriteLine($"PASS {name} / {e.Message}"); return; }
    throw new Exception(name);
}
var inventory = new StockCheckRepository();
var purchases = new PurchaseRepository();
var warranty = new WarrantyRepository();
async Task<StockCheckItem> Phone() => (await inventory.TaiDuLieuAsync()).Single(x => x.Id == 1);
Check(await db.Database.SqlQueryRaw<int>("SELECT CONVERT(int,SERVERPROPERTY('IsLocalDB')) AS [Value]").SingleAsync()==1 &&
    await db.SAN_PHAMs.AnyAsync(x=>x.ma_sp==1 && x.ten_sp=="Máy A"), "isolated fixture");
var startup = await new LVTN_HoangHung.Services.DatabaseConnectionTester().KiemTraKetNoiAsync(
    new LVTN_HoangHung.Configuration.DatabaseConnectionOptions { Server = $@"(localdb)\{instance}" });
Check(startup.Success, "startup schema");
if (args is [_, "--auth"])
{
    await AccountChecks.RunAsync();
    return;
}
var saleUsers = await SaleUsers.CreateAsync();
var sales = new SaleRepository(saleUsers.Employee);
Check(await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM sys.columns WHERE object_id=OBJECT_ID('dbo.HOA_DON') AND name='da_thanh_toan'").SingleAsync()==0,
    "invoice payments are derived");
Check(await db.KHACH_HANGs.AnyAsync(k=>k.ma_kh==1 && k.so_dien_thoai=="0981234567") &&
    (await new CustomerRepository().TimTheoSoDienThoaiAsync("098 123.45-67", 0))?.Id == 1, "migrated phone and formatted lookup");
Check(await db.Database.SqlQueryRaw<int>("""
    SELECT COUNT(*) AS [Value] FROM sys.columns WHERE
    (object_id=OBJECT_ID('dbo.KHACH_HANG') AND name='sdt_hs_chuan') OR
    (object_id=OBJECT_ID('dbo.SAN_PHAM') AND name='ten_hs_chuan') OR
    (object_id=OBJECT_ID('dbo.CT_KHUYEN_MAI') AND name='ma_ct_km')
    """).SingleAsync()==0, "version 13 removes redundant columns");
var original = await Phone();
Check(original.Kind == DeviceKind.Serial && (await inventory.TaiDuLieuAsync()).Any(x=>x.Id==3), "migrated devices retain serial tracking");
foreach (var bad in new[] { "A 123", "---", "SN\u200B1", " ", "", "A\u0001B" })
    Check(DeviceCodes.LayLoi(bad, DeviceKind.Serial) != null, "reject malformed serial");
foreach (var valid in new[] { "0", "01234567890", "01234567890X", "SN-01" })
    Check(DeviceCodes.LayLoi(valid, original.Kind) == null, "variable length phone serial");
foreach (var size in new[] { 9, 10, 11 })
    Check((DeviceCodes.LayLoi(new string('S',size),DeviceKind.Serial,10) == null) == (size == 10), "configured length");
Check(DeviceCodes.LayLoi(new string('S',13),DeviceKind.Serial) != null &&
      DeviceCodes.LayLoiDanhSachMa("SN-01\n0123456789012", original.Kind)?.Contains("Dòng 2") == true, "reject 13 characters on second line");
Check(await db.SAN_PHAMs.AnyAsync(x=>x.ma_sp==4 && x.quan_ly_seri) &&
    await db.SAN_PHAMs.AnyAsync(x=>x.ma_sp==2 && !x.quan_ly_seri), "migration preserves old rules without existing devices");
var day = (await DbConnection.LayGioMayChuAsync(db)).Date;
WarrantyDeviceItem Period(DateTime last) => new() { Status="DA_BAN", Confirmed=true, ServerDate=day,
    WarrantyStart=day.AddMonths(-12), WarrantyEnd=last, WarrantyMonths=12 };
Check(WarrantyValidation.LayLoiTiepNhan(Period(day),day) == null &&
    WarrantyValidation.LayLoiTiepNhan(Period(day.AddDays(-1)),day) != null, "last day is covered");

Check(await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM sys.tables WHERE is_ms_shipped=0").SingleAsync() == 22, "22 tables");
Check((await new CustomerRepository().TimTheoSoDienThoaiAsync("0981234567", 0))?.Id == 1, "phone");
Check(await new CustomerRepository().TimTheoSoDienThoaiAsync("0981234567", 1) == null, "exclude self");
Check(DeviceCodes.TachMa("012345678901\r\n 00ab-c1 ", original.Kind).SequenceEqual(["012345678901","00AB-C1"]), "leading zeros and uppercase");
await Reject(() => Task.FromResult(DeviceCodes.TachMa("SN-A\nSN 02\nSN-C", original.Kind)), "batch");
await Reject(() => Task.Run(() => PurchaseValidation.KiemTraMaThietBi([
    new() { VariantId=1, NeedsCodes=true, Quantity=1, CodeInput="Sn-001" },
    new() { VariantId=3, NeedsCodes=true, Quantity=1, CodeInput=" sn-001 " }
])), "duplicate across receipt lines");
await Reject(() => Task.FromResult(DeviceCodes.TachMa("a1\nA1", DeviceKind.Serial)), "duplicate");
await Reject(() => Task.FromResult(DeviceCodes.TachMa(new string('A',101), DeviceKind.Serial)), "length");
const string old = "000000000000001";
const string registered = "000000000002";
if (original.Difference == 2)
{
    await Reject(() => inventory.DieuChinhTonKhoAsync(original, registered + "\n0000000000003", StockAction.Register), "cannot register 13 characters");
    Check((await Phone()).Difference == 2, "no partial registration");
    await inventory.DieuChinhTonKhoAsync(original, registered + "\n000000000003", StockAction.Register);
}
Check((await Phone()).DoiChieu(old).Extra.Count == 0 && (await warranty.TimThietBiAsync(old))?.Serial == old,
    "legacy 15 character serial remains available for comparison and warranty lookup");
Check((await Phone()).Difference == 0 && (await Phone()).Stock == original.Stock, "old devices");
await inventory.DieuChinhTonKhoAsync(await Phone(), old, StockAction.Missing);
Check((await Phone()).Stock == original.Stock - 1, "missing");
await Reject(()=>warranty.LuuAsync(new WarrantyItem { Serial=old, ReceivedDate=day, Problem="Thử" }),"lost warranty");
await Reject(()=>sales.KiemTraSeriAsync(old,1,0), "lost");
await inventory.DieuChinhTonKhoAsync(await Phone(), old, StockAction.Found);
await Reject(async ()=> await inventory.DieuChinhTonKhoAsync(await Phone(), old, StockAction.Found), "found twice");
Check((await Phone()).Stock == original.Stock, "found");
await sales.KiemTraSeriAsync(old, 1, 0);
var digits = "0" + DateTime.UtcNow.ToString("MMddHHmmssffff");
var code = "SN-" + digits[^9..];
var receipt = new PurchaseReceiptItem { Date=DateTime.Today, SupplierId=1, Lines=[
    new() { VariantId=1, NeedsCodes=true, Price=100, Quantity=1, CodeInput=code },
    new() { VariantId=2, Category="Phụ kiện", Price=0, Quantity=2 }
]};
await Reject(() => purchases.LuuAsync(receipt,null,"DA_XAC_NHAN"), "require purchase ID");
foreach (var count in new[] { 2, 4 })
    await Reject(() => Task.FromResult(PurchaseValidation.DocMaThietBi(new PurchaseLineItem { VariantId=1, Quantity=3,
        NeedsCodes=true, CodeInput=string.Join("\n",Enumerable.Range(1,count).Select(i=>i.ToString("D12"))) })), "code count");
var draft = await purchases.LuuAsync(receipt, null, "NHAP");
Check((await purchases.TaiDuLieuAsync(draft.Id)).Lines.All(x => x.CodeInput == "") && (await Phone()).Stock == original.Stock, "purchase draft");
draft.Lines[0].CodeInput=registered;
await Reject(() => purchases.LuuAsync(draft, draft.Fingerprint, "DA_XAC_NHAN"), "duplicate device");
Check((await Phone()).Stock == original.Stock, "rollback");
draft.Lines[0].CodeInput=code+"X";
await Reject(() => purchases.LuuAsync(draft, draft.Fingerprint, "DA_XAC_NHAN"), "reject 13 character purchase serial");
Check((await Phone()).Stock == original.Stock && !await db.THIET_BIs.AnyAsync(t=>t.ma_seri==code),
    "oversized purchase does not create truncated serial");
draft.Lines[0].CodeInput="SN 001";
await Reject(() => purchases.LuuAsync(draft, draft.Fingerprint, "DA_XAC_NHAN"), "invalid serial at repository");
Check((await Phone()).Stock == original.Stock, "invalid serial leaves stock unchanged");
draft.Lines[0].CodeInput=code.ToLowerInvariant();
var result = await purchases.LuuAsync(draft, draft.Fingerprint, "DA_XAC_NHAN");
await Reject(() => purchases.LuuAsync(draft, draft.Fingerprint, "DA_XAC_NHAN"), "repeated purchase");
Check((await Phone()).Stock == original.Stock + 1 && await db.THIET_BIs.AnyAsync(t=>t.ma_seri==code && t.ma_ct_pn!=null && t.ngay_bat_dau_bao_hanh==null), "purchase");
Check((await Phone()).InStock.Any(d => d.Code == code) && (await Phone()).DoiChieu(code.ToLowerInvariant()).Extra.Count == 0,
    "normalized phone serial matches inventory");
await sales.KiemTraSeriAsync(code.ToLowerInvariant(),1,0);
await Reject(() => sales.KiemTraSeriAsync(code,4,0), "wrong variant");
await Reject(() => sales.KiemTraSeriAsync("999999999999999",1,0), "unknown");
SaleInvoiceItem Cart(int? customer) => new() {CustomerId=customer, Lines=[
    new() {VariantId=1, Price=200, Quantity=1, RequiresSerial=true, Serials=[code], WarrantyMonths=12 }
]};
await Reject(() => sales.LuuAsync(Cart(null),null,"NHAP"), "no customer");
await Reject(() => sales.LuuAsync(Cart(999999),null,"NHAP"), "customer removed");
await Reject(() => sales.LuuAsync(Cart(0),null,"NHAP"), "zero customer");
var held = await sales.LuuAsync(Cart(1),null,"NHAP");
await Reject(async () => await inventory.DieuChinhTonKhoAsync(await Phone(), old + "\n" + code, StockAction.Missing), "inventory batch");
Check((await Phone()).InStock.Any(t=>t.Code==old) && (await Phone()).Stock==original.Stock+1, "inventory rollback");
await sales.KiemTraSeriAsync(code,1,held.Id);
await Reject(() => sales.KiemTraSeriAsync(code,1,0), "reserved");
await Reject(async () => await inventory.DieuChinhTonKhoAsync(await Phone(), code, StockAction.Missing), "reserved inventory");
await sales.LuuAsync(held,held.Fingerprint,"DA_HUY");
await sales.KiemTraSeriAsync(code,1,0);
async Task<T?> TryWrite<T>(Func<Task<T>> action) where T : class
{
    try { return await action(); }
    catch (InvalidOperationException ex) { Console.WriteLine("Conflict: " + ex.Message); return null; }
}
var carts = await Task.WhenAll(Enumerable.Range(0,2).Select(_=>TryWrite(()=>sales.LuuAsync(Cart(1),null,"NHAP"))));
var sale = carts.Single(x=>x != null)!;
Check(carts.Count(x=>x==null)==1, "two counters reserve one device");
await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.HOA_DON SET ngay_lap=DATEADD(month,-1,ngay_lap) WHERE ma_hd={sale.Id}");
sale = await sales.TaiDuLieuAsync(sale.Id);
await Reject(() => sales.LuuAsync(sale, sale.Fingerprint, "DA_XAC_NHAN"), "require payment method");
sale.Payments = [new(SalePayment.Cash, sale.Total - 1, PaymentItem.Success)];
await Reject(() => sales.LuuAsync(sale, sale.Fingerprint, "DA_XAC_NHAN"), "short cash");
var partners = new FinanceCompanyRepository();
var partnerId = await partners.LuuAsync(new() { Name = "Công ty mẫu " + code });
PaymentItem Loan(decimal amount) => new(SalePayment.Finance, amount, PaymentItem.Waiting, CompanyId:partnerId);
sale.Payments = [Loan(0)];
await Reject(() => sales.LuuAsync(sale, sale.Fingerprint, "DA_XAC_NHAN"), "no financed balance");
sale.Payments = [new(SalePayment.Cash,50,PaymentItem.Success),Loan(sale.Total-50)];
var confirmed = await sales.LuuAsync(sale,sale.Fingerprint,"DA_XAC_NHAN");
var financed = await sales.TaiDuLieuAsync(confirmed.Id);
Check(!financed.Paid && financed.Received == 50, "only successful payments count for a financed invoice");
Check(financed.PendingPartner && financed.Payments.Single(p=>p.Pending).Amount == financed.Total - 50 &&
    financed.Payments.Single(p=>p.Pending).CompanyId == partnerId, "partner and pending amount persisted");
await Reject(() => sales.LuuAsync(sale,sale.Fingerprint,"DA_XAC_NHAN"), "repeated sale");
Check(confirmed.ConfirmedAt.HasValue && (await Phone()).Stock == original.Stock, "confirmed");
var device = (await warranty.TimThietBiAsync(code))!;
Check(device.Confirmed && device.WarrantyStart==confirmed.ConfirmedAt!.Value.Date && device.WarrantyEnd==device.WarrantyStart.Value.AddMonths(12), "warranty");
Check((await warranty.TaiLichSuAsync(code)).Count==0, "first warranty lookup");
await Reject(()=>warranty.LuuAsync(new WarrantyItem { Serial=old, ReceivedDate=day, Problem="Thử" }),"stock warranty");
var ticket = new WarrantyItem { Serial=code, Problem="Kiểm tra", ReceivedDate=device.ServerDate.Date };
await Reject(() => sales.KiemTraSeriAsync(code,1,0), "sold");
ticket.ReceivedDate=day.AddDays(1);
await Reject(() => warranty.LuuAsync(ticket), "future");
ticket.ReceivedDate=day.AddDays(-1);
await Reject(() => warranty.LuuAsync(ticket), "no backdating");
ticket.ReceivedDate=day;
var tickets = await Task.WhenAll(Enumerable.Range(0,2).Select(_=>TryWrite(async ()=>(await warranty.LuuAsync(ticket)).ToString())));
Check(tickets.Count(t=>t!=null)==1, "concurrent tickets");
await Reject(() => warranty.LuuAsync(ticket), "active ticket");
await Reject(() => sales.KiemTraSeriAsync(code,1,0), "device under warranty");
var open = (await warranty.TaiDuLieuAsync()).Single(t=>t.Serial==code);
open.ReceivedDate=day.AddDays(-1);
await Reject(() => warranty.LuuAsync(open), "immutable reception date");
open.ReceivedDate=day;
// Mô phỏng chuyển sang ngày sau hạn bằng cách lùi ngày của hồ sơ thử.
await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.THIET_BI SET ngay_bat_dau_bao_hanh=DATEADD(month,-13,{day}), ngay_ket_thuc_bao_hanh=DATEADD(month,-1,{day}) WHERE ma_seri={code}");
await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.PHIEU_BAO_HANH SET ngay_tiep_nhan=DATEADD(month,-2,{day}) WHERE ma_seri={code}");
open = (await warranty.TaiDuLieuAsync()).Single(t=>t.Serial==code);
open.ReturnedDate=day;
open.Status="DA_TRA";
await warranty.LuuAsync(open);
var returned = (await warranty.TimThietBiAsync(code))!;
Check(returned.Status=="DA_BAN" && returned.WarrantyEnd<day && (await Phone()).Stock==original.Stock, "handover after expiry");
var dashboard = await new DashboardRepository().TaiDuLieuAsync(day,5);
var report = await new ReportRepository().TaiDuLieuAsync(new ReportFilter(day,day));
Check(report.Sales.Any(x=>x.InvoiceId==sale.Id && x.Date.Date==day) &&
    dashboard.RevenueDays.Single(x=>x.Date==day).Revenue==report.Net, "recognition date and totals");
var customers = new CustomerRepository();
Check((await customers.TaiDuLieuAsync()).Single(c=>c.Id==1).Invoices.Single(i=>i.Id==confirmed.Id).Payments.Any(p=>p.Pending),
    "pending finance in customer history");
var settled = await sales.CapNhatThanhToanAsync(financed.Id, financed.Fingerprint, financed.Payments.Single(p=>p.Pending).Id, PaymentItem.Success,null);
Check(settled.Paid && !settled.PendingPartner && settled.ConfirmedAt == confirmed.ConfirmedAt &&
      (await Phone()).Stock == original.Stock && (await new ReportRepository().TaiDuLieuAsync(new ReportFilter(day,day))).Net == report.Net
      && (await new ReportRepository().TaiDuLieuAsync(new ReportFilter(day,day))).PaymentSummary.Contains("Trả góp"), "settlement changes neither stock nor sales");
await Reject(()=>sales.CapNhatThanhToanAsync(financed.Id, financed.Fingerprint, financed.Payments.Single(p=>p.Pending).Id, PaymentItem.Success,null), "duplicate partner settlement");
await Reject(()=>customers.XoaAsync(1,null), "customer history protected");
var number = digits[..11] + digits[^3..];
var people = await Task.WhenAll(new[] {number, number.Insert(4,"-")}.Select(n=>
    TryWrite(async ()=>(await customers.LuuAsync(new CustomerItem { Name="Thử", Phone=n })).ToString())));
Check(people.Count(p=>p!=null)==1, "phone race");
var products = new ProductRepository();
var name = "Cáp " + code;
var created = await Task.WhenAll(new[] {name, name.ToUpperInvariant().Replace(" ","  ")}.Select(n=>
    TryWrite(async ()=>(await products.LuuAsync(new ProductItem { Name=n, BrandId=1, CategoryId=2 },true)).ToString())));
Check(created.Count(p=>p!=null)==1, "product race");
var accessory = (await products.TaiDuLieuAsync()).Single(x=>x.Id.ToString()==created.Single(z=>z!=null));
Check(accessory.Variants.Count==1, "one accessory variant");
var accessoryId = accessory.Variants.Single().Id;
KHUYEN_MAI ProgramFor(string name, params int[] ids) => new()
{
    ten_km = name, loai_km = "PHAN_TRAM", gia_tri_km = 5,
    ngay_bat_dau = DateOnly.FromDateTime(day), ngay_ket_thuc = DateOnly.FromDateTime(day.AddDays(1)),
    CT_KHUYEN_MAIs = ids.Select(id => new CT_KHUYEN_MAI { ma_sp = id }).ToList()
};
var shared = ProgramFor("Chung " + code, accessory.Id, 1);
var single = ProgramFor("Riêng " + code, accessory.Id);
db.KHUYEN_MAIs.AddRange(shared, single);
await db.SaveChangesAsync();
var promotions = new PromotionRepository();
var changing = (await promotions.TaiDuLieuAsync()).Single(x => x.Id == single.ma_km);
changing.Products.Add(new(1, "Máy A", true));
await promotions.LuuAsync(changing);
changing = (await promotions.TaiDuLieuAsync()).Single(x => x.Id == single.ma_km);
Check(changing.Products.Count == 2, "add product to second promotion");
changing.Products.Remove(changing.Products.Single(x => x.Id == 1));
await promotions.LuuAsync(changing);
Check(await db.CT_KHUYEN_MAIs.CountAsync(x => x.ma_sp == 1) == 1 &&
    await db.CT_KHUYEN_MAIs.AnyAsync(x => x.ma_sp == 1 && x.ma_km == shared.ma_km),
    "composite key removes only the selected link");
var oldProgram = (await promotions.TaiDuLieuAsync()).Single(x => x.Id == shared.ma_km);
await products.XoaSanPhamAsync(accessory.Id,accessory.OriginalState);
Check(!await db.SAN_PHAMs.AnyAsync(x => x.ma_sp == accessory.Id) &&
    !await db.CT_KHUYEN_MAIs.AnyAsync(x => x.ma_sp == accessory.Id) &&
    await db.CT_KHUYEN_MAIs.AnyAsync(x => x.ma_km == shared.ma_km && x.ma_sp == 1) &&
    await db.KHUYEN_MAIs.AnyAsync(x => x.ma_km == single.ma_km && !x.CT_KHUYEN_MAIs.Any()),
    "delete only target product links, keep shared and empty promotions");
await Reject(() => promotions.LuuAsync(oldProgram), "stale promotion cannot restore a deleted product");
Check(!(await purchases.TaiBienTheAsync()).Any(x=>x.Id==accessoryId) &&
      !(await sales.TaiBienTheAsync()).Any(x=>x.Id==accessoryId), "deleted accessory stays deleted");
var catalog = await products.TaiDuLieuAsync();
var phone = catalog.Single(x=>x.Id==1);
await products.LuuAsync(phone,false);
Check(phone.Id==1, "edit product with unchanged name");
var secondPhone = catalog.Single(x=>x.Id==4);
secondPhone.Name="MÁY\t  A";
await Reject(()=>products.LuuAsync(secondPhone,false), "duplicate product on edit");
await Reject(()=>products.LuuBienTheAsync(new ProductVariantItem { ProductId=1, RamId=1, CapacityId=1, ColorId=1, Price=200 }),"duplicate variant");
await Reject(()=>products.LuuThongSoAsync("RAM",1,"8GB",true),"linked RAM");
var discontinued = new ProductItem {Name="Máy "+code, BrandId=1, CategoryId=1, Status="NGUNG_KINH_DOANH"};
await products.LuuAsync(discontinued,true);
await Reject(()=>products.LuuAsync(new ProductItem {Name=discontinued.Name, BrandId=1, CategoryId=1},true),"inactive product");
var brands = new BrandRepository();
var categories = new CategoryRepository();
await Reject(()=>brands.LuuAsync(null,"Hãng mẫu","","Đang sử dụng"),"duplicate brand");
await Reject(()=>brands.XoaAsync(1,null),"linked brand");
await Reject(()=>categories.LuuAsync(null,"Điện thoại","","Đang sử dụng"),"duplicate category");
await Reject(()=>categories.XoaAsync(1,null),"linked category");
await Reject(()=>new SupplierRepository().XoaAsync(1,null),"linked supplier");
await Reject(()=>products.XoaSanPhamAsync(1,phone.OriginalState), "stock protected");
Check(await db.CT_KHUYEN_MAIs.AnyAsync(x => x.ma_km == shared.ma_km && x.ma_sp == 1),
    "blocked delete retains promotion link");
// Hai sản phẩm hết tồn, mỗi sản phẩm chỉ vướng một loại chứng từ.
async Task<ProductItem> EmptyAccessory(string label)
{
    var id = await products.LuuAsync(new ProductItem { Name=label+" "+code, BrandId=1, CategoryId=2 }, true);
    return (await products.TaiDuLieuAsync()).Single(x => x.Id == id);
}
var onReceipt = await EmptyAccessory("Cáp nhập");
var onInvoice = await EmptyAccessory("Cáp bán");
var linked = ProgramFor("Chứng từ " + code, onReceipt.Id, onInvoice.Id);
db.KHUYEN_MAIs.Add(linked);
await db.SaveChangesAsync();
await purchases.LuuAsync(new PurchaseReceiptItem { SupplierId=1, Date=day, Lines=[
    new() { VariantId=onReceipt.Variants.Single().Id, Category="Phụ kiện", Quantity=1, Price=100 }
] },null,"NHAP");
var saleVariant = onInvoice.Variants.Single().Id;
await db.BIEN_THE_SAN_PHAMs.Where(x => x.ma_bien_the == saleVariant)
    .ExecuteUpdateAsync(s => s.SetProperty(x => x.so_luong_ton, 1).SetProperty(x => x.gia_ban, 200m));
var toSell = await sales.LuuAsync(new SaleInvoiceItem { CustomerId=1, Lines=[
    new() { VariantId=saleVariant, Price=200, Quantity=1, SkipPromotions=true }
] }, null, "NHAP");
toSell.Payments = [Loan(100), Loan(toSell.Total - 100)];
await Reject(() => sales.LuuAsync(toSell, toSell.Fingerprint, "DA_XAC_NHAN"), "duplicate financing on one invoice");
toSell.Payments = [new(SalePayment.Transfer,toSell.Total,PaymentItem.Success,code)];
var transfer = await sales.LuuAsync(toSell, toSell.Fingerprint, "DA_XAC_NHAN");
Check(transfer.Payments.Single().Method == SalePayment.Transfer && !transfer.PendingPartner, "bank transfer persisted");
await Reject(()=>sales.CapNhatThanhToanAsync(transfer.Id,transfer.Fingerprint,transfer.Payments.Single().Id,PaymentItem.Success,code), "transfer cannot be settled as finance");
foreach (var (product, reason) in new[] { (onReceipt, "phiếu nhập"), (onInvoice, "hóa đơn") })
{
    try
    {
        await products.XoaSanPhamAsync(product.Id, product.OriginalState);
        throw new Exception("Deleted product with " + reason);
    }
    catch (InvalidOperationException ex)
    {
        Check(ex.Message.Contains(reason) && await db.CT_KHUYEN_MAIs.AnyAsync(x =>
            x.ma_km == linked.ma_km && x.ma_sp == product.Id), "preserve links at zero stock / " + reason);
    }
}
// Các ICollectionView của màn hình nhập hàng phải được cập nhật trên cùng luồng WPF.
var paymentFrame = new DispatcherFrame();
var paymentTest = Dispatcher.CurrentDispatcher.InvokeAsync(async () =>
{
    try
    {
        var page = new PurchaseManagementViewModel();
        var supplier = (await new SupplierRepository().TaiDuLieuAsync()).Single(x => x.Id == result.SupplierId);
        Check(supplier.Receipts.Single(r => r.Id == result.Id).CanConfirmPayment, "supplier shows unpaid receipt link");
        await page.MoThanhToanTuDoiTacAsync(result.Id, supplier.Id + 1);
        Check(!page.HasDialog, "supplier mismatch blocked");
        await page.MoThanhToanTuDoiTacAsync(result.Id, supplier.Id);
        Check(page.IsPayment && page.ViewedReceipt?.Id == result.Id && !(await purchases.TaiDuLieuAsync(result.Id)).Paid,
            "partner link opens the correct confirmation without paying");
        page.DongHopThoaiCommand.Execute(null);
        Check(page.IsPreview, "cancel partner payment returns to details");
        page.DongHopThoaiCommand.Execute(null);
        var unpaid = page.History.Single(x => x.Id == result.Id);
        page.HistoryPaymentFilter = "Chưa thanh toán";
        page.MoThanhToanTuLichSuCommand.Execute(unpaid);
        await page.XacNhanThanhToanCommand.ExecuteAsync(null);
        var paid = page.History.Single(x => x.Id == unpaid.Id);
        Check(paid.Paid && !page.HasDialog && !page.IsEditorOpen && !page.HistoryView.Contains(paid),
            "payment from history updates unpaid filter");
        await page.MoThanhToanTuDoiTacAsync(result.Id, supplier.Id);
        Check(page.IsPreview && !page.CanPayPreview && page.ViewedReceipt?.Paid == true,
            "stale supplier link does not reopen a payment");
        page.DongHopThoaiCommand.Execute(null);
        await Reject(() => purchases.CapNhatThanhToanAsync(unpaid.Id, true, unpaid.Fingerprint),
            "stale receipt cannot confirm payment again");
        await page.MoPhieuNhapCommand.ExecuteAsync(paid);
        page.MoCapNhatThanhToanCommand.Execute(null);
        await page.XacNhanThanhToanCommand.ExecuteAsync(null);
        Check(!page.Paid && page.CanChangePayment, "editor can correct paid status");
        page.HienLichSuNhapHangCommand.Execute(null);
        page.TaoPhieuNhapMoiCommand.Execute(null);
        page.Notes = "Đang nhập phiếu khác";
        await page.MoThanhToanTuDoiTacAsync(result.Id, supplier.Id);
        page.DongHopThoaiCommand.Execute(null);
        page.MoThanhToanTuLichSuCommand.Execute(page.ViewedReceipt);
        Check(page.IsPayment, "can resume supplier payment from preview over another draft");
        await page.XacNhanThanhToanCommand.ExecuteAsync(null);
        Check(page.IsPreview && page.ViewedReceipt?.Paid == true && !page.CanPayPreview,
            "confirmation returns to updated receipt preview");
        page.DongHopThoaiCommand.Execute(null);
        Check(page.IsEditorOpen && page.HasChanges && page.Notes == "Đang nhập phiếu khác",
            "payment from supplier preserves unrelated unsaved receipt");
        Check(!(await new SupplierRepository().TaiDuLieuAsync()).Single(x => x.Id == supplier.Id)
            .Receipts.Single(r => r.Id == result.Id).CanConfirmPayment, "paid supplier receipt hides the link");
    }
    finally { paymentFrame.Continue = false; }
});
Dispatcher.PushFrame(paymentFrame);
await paymentTest.Task.Unwrap();
var payment = await purchases.TaiDuLieuAsync(result.Id);
Check(payment.Paid && payment.Total == result.Total && payment.Status == result.Status &&
    (await Phone()).Stock==original.Stock, "payment preserves receipt total, status and stock");
var next = await purchases.LuuAsync(receipt,null,"NHAP");
var another = await purchases.LuuAsync(receipt,null,"NHAP");
next.Lines[0].CodeInput = another.Lines[0].CodeInput = "1" + code[1..];
var race = await Task.WhenAll(new[]{ next,another }.Select(row=>
    TryWrite(()=>purchases.LuuAsync(row,row.Fingerprint,"DA_XAC_NHAN"))));
Check(race.Count(x=>x!=null)==1 && (await Phone()).Stock==original.Stock+1, "two receipts one device");
var prior = await db.Database.SqlQueryRaw<int>("INSERT dbo.HOA_DON(ma_kh) OUTPUT INSERTED.ma_hd AS [Value] VALUES(NULL),(NULL)").ToListAsync();
var legacy = await sales.TaiDuLieuAsync(prior[0]);
Check(legacy.CustomerId==null && legacy.CustomerName=="Chưa có thông tin khách hàng","legacy invoice");
await sales.LuuAsync(legacy,legacy.Fingerprint,"DA_HUY");
var other = await sales.TaiDuLieuAsync(prior[1]);
var repaired = await sales.LuuAsync(new SaleInvoiceItem { Id=other.Id, CustomerId=1, Lines=[
    new() { VariantId=2, Quantity=1, Price=200, RequiresSerial=false }] },other.Fingerprint,"NHAP");
Check(repaired.CustomerId==1 && (await sales.TaiDuLieuAsync(legacy.Id)).Status=="DA_HUY", "legacy drafts");

repaired.Payments = new SalePaymentForm(repaired.Total) { CashText = (repaired.Total+500).ToString("0") }.Rows;
var older = await sales.LuuAsync(repaired, repaired.Fingerprint,"DA_XAC_NHAN");
Check(older.Received == older.Total && older.PaymentDetails.Contains("500"), "cash change persisted");
await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.HOA_DON SET ngay_xac_nhan=NULL, ma_kh=NULL WHERE ma_hd={older.Id}");
var historical = await sales.TaiDuLieuAsync(older.Id);
Check(historical.Paid && historical.CustomerId==null &&
      (await new ReportRepository().TaiDuLieuAsync(new ReportFilter(day,day))).Sales.Any(x=>x.InvoiceId==older.Id && x.Date==historical.Date),
      "historical date fallback");
var first = (await customers.TaiDuLieuAsync()).Single(c=>c.Id==1);
await customers.LuuAsync(first);
first.Phone = number;
await Reject(()=>customers.LuuAsync(first), "customer edit duplicate");
foreach (var phoneNumber in new[] {"", "", "0" + digits[^10..]})
    await customers.LuuAsync(new CustomerItem { Name = "Cùng tên", Phone=phoneNumber });
Check((await customers.TaiDuLieuAsync()).Count(x=>x.Name=="Cùng tên")>=3,"same name and empty phones");
var lookupRepo = new PhoneTestRepository();
var lookup = new CustomerPhoneLookup(lookupRepo, _=>{});
var profile = new CustomerItem {Phone="0900000001"};
lookup.TheoDoi(profile);
var oldLookup = lookup.KiemTraSoDienThoaiAsync();
profile.Phone="0900000002";
await lookup.KiemTraSoDienThoaiAsync();
lookupRepo.Slow.SetResult(new SaleCustomerOption(1,"A","0900000001"));
await oldLookup;
Check(lookup.Match?.Id==2,"late phone lookup ignored");
lookup.TheoDoi(null);

async Task<StockCheckItem> Earphone() => (await inventory.TaiDuLieuAsync()).Single(x=>x.Id==3);
Check((await Earphone()).InStock.Any(x=>x.Code == new string('A',100)), "legacy 100 character serial retained");
await Reject(async ()=>await inventory.DieuChinhTonKhoAsync(await Earphone(), new string('A',101), StockAction.Missing),"long stock code");
var current = (await Earphone()).Stock;
var batch = Enumerable.Range(0,9).Select(i=>$"T{digits[^9..]}-{i}").ToArray();
var goods = new PurchaseReceiptItem { SupplierId=1, Date=day, Lines=[
    new() {VariantId=3, NeedsCodes=true, Price=100, Quantity=9, CodeInput=string.Join("\n",batch)} ]};
var delivery = await purchases.LuuAsync(goods,null,"NHAP");
var received = await purchases.LuuAsync(delivery,delivery.Fingerprint,"DA_XAC_NHAN");
var beforeCheck = await Earphone();
var actual = beforeCheck.InStock.Select(d => d.Code).Except(batch.Take(2)).ToArray();
var comparison = beforeCheck.DoiChieu(string.Join("\n", actual).ToLowerInvariant());
Check(comparison.Missing.SetEquals(batch.Take(2)) && comparison.Extra.Count == 0 && comparison.Scanned == actual.Length,
    "comparison isolates only the two unscanned devices");
Check(beforeCheck.DoiChieu("").Missing.Count == beforeCheck.Stock && beforeCheck.DoiChieu(string.Join("\n", actual.Append("UNKNOWN"))).Extra.Single() == "UNKNOWN",
    "empty count and extra code");
Check(!(await Phone()).LayThietBiCanDieuChinh(StockAction.Missing, comparison).Any()
      && !beforeCheck.LayThietBiCanDieuChinh(StockAction.Found, comparison).Any(), "comparison restricted to original variant and missing action");
var toReport = beforeCheck.LayThietBiCanDieuChinh(StockAction.Missing, comparison).Select(d => d.Code).ToArray();
Check(toReport.Length == 2 && !toReport.Intersect(actual).Any() && (await Earphone()).Stock == beforeCheck.Stock,
    "comparison does not change stock or offer scanned devices for loss");
await inventory.DieuChinhTonKhoAsync(beforeCheck,string.Join("\n",toReport), StockAction.Missing);
var afterCheck = await Earphone();
Check(!afterCheck.LayThietBiCanDieuChinh(StockAction.Missing, comparison).Any()
      && afterCheck.LayThietBiCanDieuChinh(StockAction.Found).Any(x => x.Code == batch[0])
      && actual.All(c => afterCheck.InStock.Any(x => x.Code == c)), "reported devices leave the list and scanned devices stay in stock");
Check((await Earphone()).Stock==current+7 && (await purchases.TaiDuLieuAsync(received.Id)).Quantity==9, "two missing, original quantity retained");
await inventory.DieuChinhTonKhoAsync(await Earphone(),batch[0], StockAction.Found);
await Reject(async ()=>await inventory.DieuChinhTonKhoAsync(await Earphone(),batch[0], StockAction.Found), "found only once");
var accessoryStock = await db.BIEN_THE_SAN_PHAMs.Where(x=>x.ma_bien_the==2).Select(x=>x.so_luong_ton).SingleAsync();
var five = await purchases.LuuAsync(new PurchaseReceiptItem { SupplierId=1, Date=day, Lines=[
    new() {VariantId=2, Category="Phụ kiện", Price=0, Quantity=5} ]},null,"NHAP");
var stale = await purchases.TaiDuLieuAsync(five.Id);
await purchases.LuuAsync(five,five.Fingerprint,"DA_XAC_NHAN");
Check((await purchases.TaiDuLieuAsync(five.Id)).Status=="DA_XAC_NHAN", "recover purchase by ID");
await Reject(()=>purchases.LuuAsync(stale,stale.Fingerprint,"DA_XAC_NHAN"),"stale draft");
Check(await db.BIEN_THE_SAN_PHAMs.AnyAsync(x=>x.ma_bien_the==2 && x.so_luong_ton==accessoryStock+5) &&
      !await db.THIET_BIs.AnyAsync(x=>x.ma_bien_the==2),"five accessories added once");
var testStore = new LVTN_HoangHung.Services.AppSettingsStore(System.IO.Path.Combine(AppContext.BaseDirectory, "test-store"));
var vm = new SaleManagementViewModel(sales, customers, testStore);
var messages = new List<string>();
vm.OperationSucceeded += messages.Add;
await vm.TaiDuLieuAsync();
void AddAccessory()
{
    vm.SelectedCustomer = vm.Customers.Single(x => x.Id == 1);
    vm.SelectedVariant = vm.Variants.Single(x => x.Id == 2);
    vm.ThemDongHangCommand.Execute(null);
}
vm.TaoHoaDonMoiCommand.Execute(null);
Check(vm.Notice.Contains("chưa được lưu") && messages.Count == 0, "new invoice is unsaved");
AddAccessory();
await vm.LuuHoaDonNhapCommand.ExecuteAsync(null);
var draftCode = vm.InvoiceTitle;
Check(vm.LayDuLieuHoaDon().Id > 0 && messages.Single().Contains("Đã thêm hóa đơn nháp " + draftCode), "draft added with ID");
await vm.LuuHoaDonNhapCommand.ExecuteAsync(null);
Check(messages.Count == 2 && messages.Last().Contains("Đã cập nhật hóa đơn nháp " + draftCode), "draft updated");
await vm.ThanhToanCommand.ExecuteAsync(null);
Check(vm.IsDialogOpen && messages.Count == 2 && !vm.LayDuLieuHoaDon().Paid, "no payment success before confirmation");
var form = vm.CheckoutForm!;
Check(form.TransferDescription == draftCode, "VietQR references persisted invoice code");
form.MethodIndex = 1;
form.Verified = true;
await vm.XacNhanCommand.ExecuteAsync(null);
Check(vm.IsDialogOpen && !form.CanConfirm && !vm.LayDuLieuHoaDon().Paid, "confirmed transfer requires bank reference");
form.Reference = code;
form.Verified = true;
Check(form.CanConfirm, "manual transfer accepted");
form.MethodIndex = 2;
Check(!form.Verified && !form.CanConfirm, "approval resets when switching payment method");
form.Partner = form.Companies.Single(c=>c.Id==partnerId);
form.DownText = "0";
form.Verified = true;
Check(form.CanConfirm, "approved finance with no deposit");
form.DownText = "10";
Check(!form.CanConfirm, "changed deposit requires new approval");
vm.DongHopThoaiCommand.Execute(null);
Check(vm.Notice.Contains(draftCode) && messages.Count == 2, "back preserves draft without payment");
vm.HuyHoaDonCommand.Execute(null);
await vm.XacNhanCommand.ExecuteAsync(null);
Check(messages.Count == 3 && messages.Last().Contains("Đã hủy hóa đơn nháp " + draftCode), "draft cancelled");
vm.TaoHoaDonMoiCommand.Execute(null);
AddAccessory();
await vm.ThanhToanCommand.ExecuteAsync(null);
await vm.XacNhanCommand.ExecuteAsync(null);
Check(messages.Count == 4 && messages.Last().Contains("Đã thanh toán " + vm.InvoiceTitle)
    && (await sales.TaiDuLieuAsync(vm.LayDuLieuHoaDon().Id)).Paid, "paid invoice confirmed once with ID");
vm.TaoHoaDonMoiCommand.Execute(null);
AddAccessory();
vm.SelectedCustomer = new SaleCustomerOption(999999, "Missing", "");
await vm.LuuHoaDonNhapCommand.ExecuteAsync(null);
Check(vm.IsDialogOpen && vm.Error.Length > 0 && messages.Count == 4, "failed save never reports success");
vm.DongHopThoaiCommand.Execute(null);
vm.SelectedCustomer = vm.Customers.Single(x => x.Id == 1);
await vm.ThanhToanCommand.ExecuteAsync(null);
var credit = vm.CheckoutForm!;
credit.CashText = "1.000.000";
Check(credit.Preview.Contains("Tiền thừa"), "Vietnamese thousands separators");
credit.CashText = "1,000";
Check(!credit.CanConfirm, "ambiguous amount rejected");
credit.MethodIndex = 2;
credit.Partner = credit.Companies.Single(c=>c.Id==partnerId);
credit.DownText = "10";
credit.ApprovedText = (vm.LayDuLieuHoaDon().Total - 10).ToString("0");
credit.Verified = true;
await vm.XacNhanCommand.ExecuteAsync(null);
Check(vm.LayDuLieuHoaDon().PendingPartner && vm.CanPrint && !vm.IsEditable, "finance checkout printable with pending partner");
vm.HistoryStatus = "Chờ đối tác";
var creditCode = vm.InvoiceTitle;
vm.HistorySearch = creditCode;
vm.SelectedHistory = vm.History.Single();
await vm.XemChiTietCommand.ExecuteAsync(null);
vm.XacNhanDaNhanTienCommand.Execute(vm.ViewedInvoice!.Payments.Single(p=>p.Pending));
Check(vm.IsDialogOpen && vm.DialogMessage.Contains(creditCode) && vm.DialogMessage.Contains(credit.Partner.Name),
    "settlement identifies the correct invoice and finance company");
await vm.XacNhanCommand.ExecuteAsync(null);
Check(!vm.IsDialogOpen && vm.History.Count == 0 && (await sales.TaiDuLieuAsync(vm.LayDuLieuHoaDon().Id)).Paid,
    "history settles just once and removes invoice from pending filter");
Check(await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM sys.tables WHERE is_ms_shipped=0").SingleAsync() == 22,"still 22 tables");

var partnerPage = new SupplierManagementViewModel();
var financePage = partnerPage.Finance;
var notifications = 0;
partnerPage.OperationSucceeded += _ => notifications++;
await financePage.TaiLaiCommand.ExecuteAsync(null);
financePage.Query = "cong ty mau " + code;
Check(financePage.Selected?.Id == partnerId && financePage.Selected.PaymentCount > 0, "find partner by unaccented name");
financePage.XoaCommand.Execute(null);
Check(financePage.IsDialogOpen && !financePage.HasConfirmAction, "block deletion with payments");
financePage.DongHopThoaiCommand.Execute(null);
financePage.ThemCommand.Execute(null);
Check(financePage.IsAdding && !financePage.CanSave && !financePage.CanBrowse, "company add requires a name");
financePage.Draft!.Name = financePage.Selected!.Name;
Check(!financePage.CanSave, "duplicate partner blocked");
financePage.Draft.Name = "Tài chính mẫu " + code;
financePage.Draft.Email = "bad";
Check(!financePage.CanSave, "invalid company email blocked");
financePage.Draft.Email = "contact@example.com";
Check(financePage.CanSave, "company valid");
await financePage.LuuCommand.ExecuteAsync(null);
var addedId = financePage.Selected!.Id;
Check(addedId != partnerId && financePage.CanBrowse && notifications==1, "save selects company and sends feedback");
financePage.XemChiTietCommand.Execute(null);
Check(financePage.IsDetailOpen && !financePage.IsEditing, "company details");
financePage.SuaCommand.Execute(null);
financePage.Draft!.Name = "Discard";
financePage.DongChiTietCommand.Execute(null);
Check(financePage.Selected.Name != "Discard", "discard company changes");
financePage.VoHieuHoaCommand.Execute(null);
financePage.DongHopThoaiCommand.Execute(null);
Check(financePage.Selected.Active && notifications==1, "cancel status change");
financePage.VoHieuHoaCommand.Execute(null);
await financePage.XacNhanCommand.ExecuteAsync(null);
Check(financePage.CanEnable && !(await partners.TaiDuLieuAsync(true)).Any(c=>c.Id==addedId), "disable removes company from checkout");
financePage.SelectedFilter = FinanceCompanyItem.Inactive;
financePage.Query = financePage.Selected!.Code;
Check(financePage.Rows.Single().Id == addedId, "company code and status filter");
financePage.KichHoatCommand.Execute(null);
await financePage.XacNhanCommand.ExecuteAsync(null);
Check(financePage.Rows.Count == 0 && financePage.Selected == null, "re-enable updates filtered list");
financePage.SelectedFilter = financePage.StatusFilters[0];
financePage.XoaCommand.Execute(null);
Check(financePage.HasConfirmAction && financePage.IsDestructive, "confirm delete unused company");
await financePage.XacNhanCommand.ExecuteAsync(null);
Check(financePage.Rows.Count == 0 && notifications == 4, "delete unused company and refresh");
partnerPage.ThemCommand.Execute(null);
Check(!partnerPage.CanSaveNew, "supplier required name");
partnerPage.AddDraft.Name = "Một nhà cung cấp";
Check(partnerPage.CanSaveNew, "supplier contact rules still work");

// Hai sản phẩm cùng danh mục có thể chọn cách quản lý kho khác nhau.
var legacyEarphones = new SAN_PHAM { ten_sp = "Tai nghe cũ " + code, thuong_hieu = 1, ma_danh_muc = 3, trang_thai = "DANG_KINH_DOANH" };
db.SAN_PHAMs.Add(legacyEarphones);
await db.SaveChangesAsync();
var editor = new ProductManagementViewModel(products);
await editor.TaiDuLieuAsync();
editor.SelectedProduct = editor.VisibleProducts.Single(p => p.Id == legacyEarphones.ma_sp);
editor.SuaCommand.Execute(null);
editor.ThemBienTheCommand.Execute(null);
Check(editor.HasNoVariants && editor.VariantDraft.IsSimple, "existing earphones default to no configuration");
editor.VariantPrice = "450000";
await editor.LuuBienTheCommand.ExecuteAsync(null);
Check(editor.SelectedProduct!.Variants.Single() is { IsSimple: true, Price: 450000 } && !editor.CanAddVariant,
    "existing earphones get exactly one stock item");
editor.HuyCommand.Execute(null);
editor.ThemCommand.Execute(null);
editor.NewDraft.Name = "Tai nghe mới " + code;
editor.NewDraft.BrandId = 1;
editor.NewDraft.CategoryId = 3;
editor.NewDraft.RequiresSerial = true;
Check(editor.InitialVariant.IsSimple && !editor.CanSaveNewProduct, "earphones require a sale price");
editor.InitialPrice = "500000";
editor.InitialVariant.IsSimple = false;
Check(!editor.CanSaveNewProduct, "configured mode cannot silently create an unpriced item");
editor.InitialVariant.IsSimple = true;
Check(editor.CanSaveNewProduct, "no specifications required for simple earphones");
await editor.LuuMoiCommand.ExecuteAsync(null);
var simple = editor.VisibleProducts.Single(p => p.Name == editor.NewDraft.Name);
var stockId = simple.Variants.Single().Id;
Check(simple.ConfigurationLabel == "Không có biến thể" && simple.Stock == 0 &&
    await db.BIEN_THE_SAN_PHAMs.AnyAsync(v => v.ma_bien_the == stockId && v.ma_ram == null &&
        v.ma_dung_luong == null && v.ma_mau == null && v.gia_ban == 500000), "simple earphones start at zero stock");
await Reject(() => products.LuuBienTheAsync(new() { ProductId=simple.Id, RamId=1, CapacityId=1, ColorId=1 }),
    "no extra variant alongside a simple item");
var choices = await purchases.TaiBienTheAsync();
Check(choices.Any(x => x.Name == legacyEarphones.ten_sp && x.IsActive && !x.RequiresSerial), "basic earphones use quantity");
var choice = choices.Single(x => x.Id == stockId && x.IsActive);
var incoming = await purchases.LuuAsync(new PurchaseReceiptItem { SupplierId=1, Date=day, Lines=[
    choice.TaoDongNhap().SaoChepVoiSoLuongVaGia(2, 300000)
] }, null, "NHAP");
await Reject(() => purchases.LuuAsync(incoming, incoming.Fingerprint, "DA_XAC_NHAN"), "earphones still require serials");
var firstCode = "E1" + digits[^9..];
var secondCode = "E2" + digits[^9..];
incoming.Lines.Single().CodeInput = firstCode + "\n" + secondCode;
await purchases.LuuAsync(incoming, incoming.Fingerprint, "DA_XAC_NHAN");
var counter = new SaleManagementViewModel(sales, customers);
await counter.TaiDuLieuAsync();
counter.TaoHoaDonMoiCommand.Execute(null);
counter.SelectedCustomer = counter.Customers.Single(x => x.Id == 1);
counter.SelectedVariant = counter.Variants.Single(x => x.Id == stockId);
Check(counter.SelectedVariant is { Stock: 2, Price: 500000, RequiresSerial: true }, "sale sees two serialized earphones");
counter.SerialInput = firstCode;
await counter.QuetSeriCommand.ExecuteAsync(null);
counter.ThemDongHangCommand.Execute(null);
Check(counter.Lines.Single() is { Quantity: 1, Price: 500000 }, "scan one simple earphone");
await counter.ThanhToanCommand.ExecuteAsync(null);
await counter.XacNhanCommand.ExecuteAsync(null);
Check((await sales.TaiDuLieuAsync(counter.LayDuLieuHoaDon().Id)).Paid &&
    (await products.TaiDuLieuAsync()).Single(p => p.Id == simple.Id).Stock == 1 &&
    await db.THIET_BIs.AnyAsync(t => t.ma_bien_the == stockId && t.ma_seri == firstCode && t.trang_thai == "DA_BAN") &&
    await db.THIET_BIs.AnyAsync(t => t.ma_bien_the == stockId && t.ma_seri == secondCode && t.trang_thai == "TON_KHO"),
    "paid sale leaves one earphone and preserves the other serial");
await Reject(() => sales.KiemTraSeriAsync(firstCode, stockId, 0), "cannot resell a sold earphone");

// Một phiếu có cả danh mục mới quản lý số lượng và điện thoại theo sê-ri.
var customCategory = await categories.LuuAsync(null, "Đồ trang trí " + code, "", "Đang sử dụng");
await editor.TaiDuLieuAsync();
async Task<ProductItem> CreateSimple(int category, string name, string price, bool serial = false)
{
    editor.ThemCommand.Execute(null);
    editor.NewDraft.Name = name + " " + code;
    editor.NewDraft.BrandId = 1;
    editor.NewDraft.CategoryId = category;
    editor.NewDraft.RequiresSerial = serial;
    editor.InitialPrice = price;
    Check(editor.InitialVariant.IsSimple && editor.CanSaveNewProduct, name + " supports no variants");
    await editor.LuuMoiCommand.ExecuteAsync(null);
    var item = editor.VisibleProducts.Single(x => x.Name == editor.NewDraft.Name);
    Check(item.Variants.Single().IsSimple, name + " has one simple stock item");
    return item;
}
var simplePhone = await CreateSimple(1, "Điện thoại đơn", "2000000", true);
var decoration = await CreateSimple(customCategory, "Móc khóa", "25000");
var simplePhoneId = simplePhone.Variants.Single().Id;
var decorationId = decoration.Variants.Single().Id;
var serialPhone = "P" + digits[^9..];
var pick = (await purchases.TaiBienTheAsync()).Where(x => x.IsActive).ToDictionary(x => x.Id);
var phoneInput = pick[simplePhoneId].TaoDongNhap().SaoChepVoiSoLuongVaGia(1, 1500000);
phoneInput.CodeInput = serialPhone;
var mixedReceipt = await purchases.LuuAsync(new PurchaseReceiptItem { SupplierId=1, Date=day, Lines=[
    phoneInput, pick[decorationId].TaoDongNhap().SaoChepVoiSoLuongVaGia(5, 10000)
] }, null, "NHAP");
Check(mixedReceipt.Lines.Single(x => x.VariantId == simplePhoneId).NeedsCodes &&
    !mixedReceipt.Lines.Single(x => x.VariantId == decorationId).NeedsCodes, "serial rule independent of configuration");
await purchases.LuuAsync(mixedReceipt, mixedReceipt.Fingerprint, "DA_XAC_NHAN");
var mixedCounter = new SaleManagementViewModel(sales, customers);
await mixedCounter.TaiDuLieuAsync();
mixedCounter.TaoHoaDonMoiCommand.Execute(null);
mixedCounter.SelectedCustomer = mixedCounter.Customers.Single(x => x.Id == 1);
mixedCounter.SelectedVariant = mixedCounter.Variants.Single(x => x.Id == simplePhoneId);
mixedCounter.SerialInput = serialPhone;
await mixedCounter.QuetSeriCommand.ExecuteAsync(null);
mixedCounter.ThemDongHangCommand.Execute(null);
mixedCounter.SelectedVariant = mixedCounter.Variants.Single(x => x.Id == decorationId);
mixedCounter.QuantityText = "2";
mixedCounter.ThemDongHangCommand.Execute(null);
Check(mixedCounter.Lines.Count == 2 && mixedCounter.LayDuLieuHoaDon().Total == 2050000, "mixed invoice uses both sale prices");
await mixedCounter.ThanhToanCommand.ExecuteAsync(null);
await mixedCounter.XacNhanCommand.ExecuteAsync(null);
var updatedProducts = await products.TaiDuLieuAsync();
Check((await sales.TaiDuLieuAsync(mixedCounter.LayDuLieuHoaDon().Id)).Paid &&
    updatedProducts.Single(x => x.Id == simplePhone.Id).Stock == 0 &&
    updatedProducts.Single(x => x.Id == decoration.Id).Stock == 3 &&
    await db.THIET_BIs.AnyAsync(x => x.ma_seri == serialPhone && x.trang_thai == "DA_BAN") &&
    !await db.THIET_BIs.AnyAsync(x => x.ma_bien_the == decorationId), "phone sold by serial and custom item sold by quantity");
decoration.CategoryId = 1;
await products.LuuAsync(decoration, false);
Check(!(await sales.TaiBienTheAsync()).Single(x=>x.Id==decorationId).RequiresSerial, "changing categories keeps tracking unchanged");
decoration.RequiresSerial = true;
await Reject(() => products.LuuAsync(decoration, false), "existing stock cannot silently switch serial tracking");
simplePhone.RequiresSerial = false;
await products.LuuAsync(simplePhone, false);
Check((await sales.TaiDuLieuAsync(mixedCounter.LayDuLieuHoaDon().Id)).Lines.Single(x=>x.VariantId==simplePhoneId).RequiresSerial &&
    (await warranty.TimThietBiAsync(serialPhone))?.Confirmed == true, "tracking change preserves sold serial and warranty history");

var chargerCategory = await categories.LuuAsync(null, "Củ sạc", "", "Đang sử dụng");
await editor.TaiDuLieuAsync();
var charger = await CreateSimple(chargerCategory, "Sạc chính hãng", "250000");
var chargerId = charger.Variants.Single().Id;
var oldChoice = (await purchases.TaiBienTheAsync()).Single(x => x.Id == chargerId);
editor.SelectedProduct = charger;
editor.SuaCommand.Execute(null);
editor.EditDraft!.RequiresSerial = true;
await editor.LuuCommand.ExecuteAsync(null);
await Reject(() => purchases.LuuAsync(new() { SupplierId=1, Date=day, Lines=[oldChoice.TaoDongNhap()] }, null, "NHAP"),
    "stale quantity picker cannot skip new serial policy");
var chargerLine = (await purchases.TaiBienTheAsync()).Single(x => x.Id == chargerId).TaoDongNhap();
var chargerSerial = "C" + digits[^9..];
chargerLine.CodeInput = chargerSerial;
var chargerReceipt = await purchases.LuuAsync(new() { SupplierId=1, Date=day, Lines=[chargerLine] }, null, "NHAP");
var editedCharger = (await products.TaiDuLieuAsync()).Single(x => x.Id == charger.Id);
editedCharger.RequiresSerial = false;
await Reject(() => products.LuuAsync(editedCharger, false), "open receipt protects the serial option");
await purchases.LuuAsync(chargerReceipt, chargerReceipt.Fingerprint, "DA_XAC_NHAN");
Check((await inventory.TaiDuLieuAsync()).Single(x => x.Id == chargerId).InStock.Any(t => t.Code == chargerSerial),
    "branded charger enters serialized stock");
await sales.KiemTraSeriAsync(chargerSerial, chargerId, 0);
var chargerSale = await sales.LuuAsync(new SaleInvoiceItem { CustomerId=1, Lines=[
    new() { VariantId=chargerId, Quantity=1, Price=250000, RequiresSerial=true, Serials=[chargerSerial], WarrantyMonths=12 }
] }, null, "NHAP");
chargerSale.Payments = [new(SalePayment.Cash, chargerSale.Total, PaymentItem.Success)];
await sales.LuuAsync(chargerSale, chargerSale.Fingerprint, "DA_XAC_NHAN");
Check((await warranty.TimThietBiAsync(chargerSerial)) is { Confirmed: true, WarrantyMonths: 12 } &&
    await warranty.LuuAsync(new WarrantyItem { Serial=chargerSerial, ReceivedDate=day, Problem="Sạc không vào điện" }) > 0,
    "sold charger with enabled serial receives a warranty ticket");
await Reject(() => warranty.LuuAsync(new WarrantyItem { Serial="", ReceivedDate=day, Problem="Hàng không có sê-ri" }),
    "current warranty intake requires a serial");

sealed class PhoneTestRepository : ICustomerRepository
{
    public TaskCompletionSource<SaleCustomerOption?> Slow { get; } = new();
    public Task<SaleCustomerOption?> TimTheoSoDienThoaiAsync(string phone, int exceptId) => phone.EndsWith('1')
        ? Slow.Task : Task.FromResult<SaleCustomerOption?>(new(2,"B",phone));
    public Task<List<CustomerItem>> TaiDuLieuAsync() => throw new NotSupportedException();
    public Task<int> LuuAsync(CustomerItem item) => throw new NotSupportedException();
    public Task XoaAsync(int id,string? originalState) => throw new NotSupportedException();
}
