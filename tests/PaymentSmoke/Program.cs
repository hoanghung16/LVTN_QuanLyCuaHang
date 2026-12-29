using System.IO;
using LVTN_HoangHung.Data;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.ViewModels;
using LVTN_HoangHung.Services;
using Microsoft.EntityFrameworkCore;
using static LVTN_HoangHung.Items.PaymentItem;
using static LVTN_HoangHung.Items.SalePayment;

VietQrChecks.Run();
if (args is ["--sepay"])
{
    await SePayChecks.RunAsync();
    Preview.Render(qrOnly: true);
    return;
}
if (args is ["--vietqr"])
{
    Preview.Render(qrOnly: true);
    return;
}

if (args is ["--read-current"] or ["--read-sample", _])
{
    var options = args.Length == 1 ? DatabaseSettingsStore.Instance.LayCauHinhKetNoi()
        : new LVTN_HoangHung.Configuration.DatabaseConnectionOptions { Server = args[1] };
    var result = await new DatabaseConnectionTester().KiemTraKetNoiAsync(options);
    Check(result.Success, "Application startup schema test");
    DbConnection.DatKetNoiChoPhien(options.TaoChuoiKetNoi());
    await using var connection = DbConnection.TaoNguCanhDuLieu();
    await ModelAudit.VerifyAsync(connection);
    await ReconcileAsync(connection);
    var history = await new SaleRepository().TaiLichSuAsync();
    var entries = history.SelectMany(x=>x.Payments).ToList();
    Console.WriteLine($"READ ONLY invoices={history.Count}, transactions={entries.Count}, received={history.Sum(i=>i.Received)}, pending={entries.Where(x=>x.Pending).Sum(x=>x.Amount)}");
    Check(history.All(i=>i.Paid==(i.Status=="DA_XAC_NHAN" && i.Received==i.Total)), "Invoice reconciliation");
    if (args.Length == 2)
    {
        Check(history.Count == 62 && entries.Count == 69 &&
            history.Where(i => i.Status == "DA_XAC_NHAN").All(i => i.CanPrint && i.Unallocated == 0),
            "Seeded sales and payment allocations");
        Check(await connection.SAN_PHAMs.CountAsync() == 14 && await connection.BIEN_THE_SAN_PHAMs.CountAsync() == 16 &&
            await connection.KHACH_HANGs.CountAsync() == 30 && await connection.THIET_BIs.CountAsync() == 119,
            "Seeded catalog, customers and serials");
    }
    return;
}
if (args is ["--localdb", var instance] && System.Text.RegularExpressions.Regex.IsMatch(instance, @"^HSApp[a-zA-Z0-9_]+$"))
{
    DbConnection.DatKetNoiChoPhien($@"Server=(localdb)\{instance};Database=QuanLyCuaHangDienThoai;Integrated Security=True;TrustServerCertificate=True");
    await using var fixture = DbConnection.TaoNguCanhDuLieu();
    Check(await fixture.Database.SqlQueryRaw<int>("SELECT CONVERT(int,SERVERPROPERTY('IsLocalDB')) AS [Value]").SingleAsync()==1 &&
        await fixture.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM sys.database_files WHERE file_id=1 AND name='HSAPP20'").SingleAsync()==1 &&
        await fixture.SAN_PHAMs.AnyAsync(x=>x.ma_sp==1 && x.ten_sp=="Máy A"), "Plan18Smoke LocalDB fixture");
}
else if (args.Length == 1 && System.Text.RegularExpressions.Regex.IsMatch(args[0], @"^HungShop_QA_[a-zA-Z0-9_]+$"))
    DbConnection.DatKetNoiChoPhien($"Server=.;Database={args[0]};Integrated Security=True;TrustServerCertificate=True");
else
    throw new ArgumentException("Provide a disposable HungShop_QA_* database or --localdb followed by a Plan18Smoke test instance.");
if (Environment.GetEnvironmentVariable("HS_PREVIEW_ONLY")=="1") { Preview.Render(); return; }
await using var db = DbConnection.TaoNguCanhDuLieu();
await ModelAudit.VerifyAsync(db);
await ReconcileAsync(db);
if (Environment.GetEnvironmentVariable("HS_AUDIT_ONLY")=="1") return;

static async Task ReconcileAsync(AppDbContext context)
{
    var mismatches = await context.HOA_DONs.CountAsync(h =>
        h.Payments.Where(p=>p.trang_thai==Success).Sum(p=>p.so_tien) > h.tong_tien - h.tien_giam
        || h.tong_tien != h.CT_HOA_DONs.Sum(l=>l.so_luong*l.don_gia_ban)
        || h.tien_giam != h.CT_HOA_DONs.Sum(l=>l.giam_gia));
    Check(mismatches==0, "Invoice gross and discount match details, receipts within balance");
}
static void Check(bool pass, string message)
{
    if (!pass) throw new Exception(message);
    Console.WriteLine($"PASS {message}");
}
static async Task Reject(Func<Task> action, string message)
{
    try { await action(); }
    catch (InvalidOperationException) { Check(true, message); return; }
    throw new Exception(message);
}
var (manager, employee) = await SaleUsers.CreateAsync();
var sales = new SaleRepository(employee);
var supervisor = new SaleRepository(manager);
var finance = new FinanceCompanyRepository();
var purchases = new PurchaseRepository();
var reports = new ReportRepository();
var token = Guid.NewGuid().ToString("N")[..10];
var date = (await DbConnection.LayGioMayChuAsync(db)).Date;
var customer = (await sales.TaiKhachHangAsync()).First().Id;
var legacy = await sales.TaiLichSuAsync();
Check(legacy.Any(x=>x.Payments.Count==0) && legacy.Any(x=>x.Payments.Count!=0) &&
    legacy.Where(x=>x.Payments.Count==0).All(x=>!x.MethodText.Contains("Tiền mặt")), "Legacy invoices with and without known methods");
var variant = (await sales.TaiBienTheAsync()).First(x=>!x.RequiresSerial);
const decimal total = 20_000_000;
var stock = db.BIEN_THE_SAN_PHAMs.Where(x=>x.ma_bien_the==variant.Id);
await stock.ExecuteUpdateAsync(s=>s.SetProperty(x=>x.gia_ban,total).SetProperty(x=>x.so_luong_ton,50));
Task<int> Stock() => stock.Select(x=>x.so_luong_ton).SingleAsync();
async Task<SaleInvoiceItem> Draft() => await sales.LuuAsync(new() {CustomerId=customer, Lines=[
    new(){ VariantId=variant.Id, Quantity=1, Price=total, SkipPromotions=true }
]},null,"NHAP");
Task<SaleInvoiceItem> Submit(SaleInvoiceItem invoice, List<PaymentItem> rows)
{
    invoice.Payments=rows;
    return sales.LuuAsync(invoice,invoice.Fingerprint,"DA_XAC_NHAN");
}
var supplier = (await new SupplierRepository().TaiDuLieuAsync()).First(x=>x.Status==SupplierItem.Active && x.Receipts.Count>0);
var old = await purchases.TaiDuLieuAsync(supplier.Receipts.First().Id);
var receipt = await purchases.LuuAsync(new() {SupplierId=supplier.Id, Date=date, Lines=[
    new(){ VariantId=variant.Id, Category=variant.Category, Price=100, Quantity=1 }
]},null,"NHAP");
var imported = await purchases.LuuAsync(receipt,receipt.Fingerprint,"DA_XAC_NHAN");
Check(imported.SupplierId==old.SupplierId && await Stock()==51, "KT01 supplier, old receipt and new confirmed receipt");
var id = await finance.LuuAsync(new(){Name="Tài chính mẫu "+token});
var partner = (await finance.TaiDuLieuAsync(true)).Single(x=>x.Id==id);
var tempId = await finance.LuuAsync(new(){Name="Xóa "+token});
await finance.XoaAsync((await finance.TaiDuLieuAsync()).Single(x=>x.Id==tempId));
Check(!(await finance.TaiDuLieuAsync()).Any(x=>x.Id==tempId), "KT02 delete unused partner");
var form = new SalePaymentForm(total) {CashText="5.000.000"};
form.TachKhoanThanhToanCommand.Execute(null);
form.MethodIndex=1;
form.Reference=token;
form.Verified=true;
Check(form.CanConfirm && form.Rows.Count==2 && form.Rows.Last().Amount==15_000_000,"KT03 split checkout form");
var firstDraft = await supervisor.LuuAsync(new() {CustomerId=customer, SellerId=employee.Id, SellerName="Fake", Lines=[
    new(){ VariantId=variant.Id, Quantity=1, Price=total, SkipPromotions=true }
]}, null, "NHAP");
Check(firstDraft.SellerId==manager.Id && firstDraft.SellerName==manager.FullName,"Draft ignores caller-supplied seller");
var paid = await Submit(firstDraft,form.Rows);
Check(paid.SellerId==employee.Id && paid.SellerName==employee.FullName, "Checkout records actual seller");
var employeeRow = (await AuthenticationService.TaiNhanVienAsync(manager)).Single(x => x.Id == employee.Id);
Check(await AuthenticationService.SuaNhanVienAsync(manager,employeeRow,"Tên sau khi sửa",employeeRow.Username)==null,
    "Change seller name");
employeeRow = (await AuthenticationService.TaiNhanVienAsync(manager)).Single(x => x.Id == employee.Id);
Check(await AuthenticationService.DoiTrangThaiAsync(manager,employeeRow)==null,"Disable signed-in seller");
await Reject(async () => await Draft(), "Block disabled seller during session");
Check((await supervisor.TaiDuLieuAsync(paid.Id)).SellerName==employee.FullName,"Preserve historical name after rename and lock");
Check(await AuthenticationService.DoiTrangThaiAsync(manager,employeeRow with {Active=false})==null,"Re-enable seller");
Check(paid.Paid && paid.Received==total && paid.Unallocated==0 && paid.Payments.Count==2 && await Stock()==50,
    $"KT03 invoice {paid.Id}, cash 5000000 + transfer 15000000, balance 0");
var qrDraft = await Draft();
Check(qrDraft.SellerName==employeeRow.FullName, "New invoice reads current name");
var qrForm = new SalePaymentForm(total,invoiceCode:qrDraft.Code,recipient:VietQrChecks.Recipient){MethodIndex=1};
var qr = await Submit(qrDraft,qrForm.Rows);
Check(qr.Payments.Single().Method==Transfer && qrForm.QrImage!=null,"VietQR uses the transfer method");
// Mô phỏng hóa đơn QR cũ trên CSDL thử để kiểm tra cả đối soát và báo cáo chung.
await db.Payments.Where(p=>p.ma_hd==qrDraft.Id).ExecuteUpdateAsync(s=>s.SetProperty(p=>p.phuong_thuc,Qr));
qr = await sales.TaiDuLieuAsync(qrDraft.Id);
Check(qrForm.CanConfirm && !qr.Paid && qr.Status=="CHO_THANH_TOAN" && qr.Received==0 && await Stock()==50,
    $"KT04 QR invoice {qr.Id} waiting, received 0, stock unchanged");
Task<SaleInvoiceItem> Receive(SaleInvoiceItem inv, string? code=null) =>
    supervisor.CapNhatThanhToanAsync(inv.Id, inv.Fingerprint, inv.Payments.Single(x=>x.Pending).Id, Success, code);
await Reject(()=>Receive(qr,token),"KT04 same reference across QR and transfer rejected");
var loanDraft = await Draft();
var loanForm = new SalePaymentForm(total,[partner],invoiceCode:loanDraft.Code,recipient:VietQrChecks.Recipient)
    {MethodIndex=2,Partner=partner,DownText="6000000",DownMethod=1,Reference="DOWN"+token,
    ApprovedText="14000000",Verified=true};
Check(loanForm.CanConfirm && loanForm.QrImage!=null,"KT05 approved finance form with VietQR");
var loan = await Submit(loanDraft,loanForm.Rows);
Check(loan.Payments.Single(p=>p.Method==Transfer).Amount==6_000_000,"KT05 received only down payment by transfer");
Check(loan.Received==6_000_000 && loan.PendingPartner && !loan.Paid && loan.CanPrint &&
    loan.Status=="DA_XAC_NHAN" && loan.Payments.Single(p=>p.Pending).Amount==14_000_000 && await Stock()==49,
    $"KT05 invoice {loan.Id}, received 6000000, pending 14000000, delivered once");
await Reject(()=>finance.XoaAsync(partner),"KT02 referenced company deletion blocked");
var changed=partner.SaoChep();
changed.Active=false;
await finance.LuuAsync(changed,partner);
Check(!(await finance.TaiDuLieuAsync(true)).Any(c=>c.Id==partner.Id) &&
    (await sales.TaiDuLieuAsync(loan.Id)).PaymentDetails.Contains(partner.Name),"KT02 inactive excluded, history preserved");
var before = await reports.TaiDuLieuAsync(new(date,date));
var completed = await Receive(loan);
Check(completed.SellerId==employee.Id && completed.SellerName==employeeRow.FullName, "Settlement preserves original seller");
var after = await reports.TaiDuLieuAsync(new(date,date));
Check(completed.Paid && completed.Received==total && completed.ConfirmedAt==loan.ConfirmedAt &&
    await Stock()==49 && after.Net==before.Net && after.Collected-before.Collected==14_000_000 &&
    after.Payments.Any(x=>x.Company==partner.Name && x.Amount==14_000_000), "KT05 settled 20000000, stock and revenue unchanged");
loanForm.ApprovedText="12000000";
loanForm.Verified=true;
Check(!loanForm.CanConfirm && loanForm.Error.Contains("2.000.000"),"KT06 shortage 2000000");
loanForm.DownText="21000000";
loanForm.Partner=null;
loanForm.Verified=true;
Check(!loanForm.CanConfirm && loanForm.DownError!="" && loanForm.PartnerError!="","KT07 field errors and blocked checkout");
loanForm.Partner=partner;
loanForm.DownText="0";
loanForm.ApprovedText="20000000";
loanForm.Verified=true;
Check(loanForm.Rows.Count==1 && loanForm.Rows.Single().Method==Finance,"KT07 zero deposit omitted");
var rollback=await Draft();
await Reject(()=>Submit(rollback,loanForm.Rows),"KT08 inactive company rejected after stock update");
var original=await sales.TaiDuLieuAsync(rollback.Id);
Check(original.Status=="NHAP" && original.Payments.Count==0 && original.Fingerprint==rollback.Fingerprint &&
    await Stock()==49,"KT08 rollback invoice, details, payments and stock");
async Task<bool> TrySettle()
{
    try { await Receive(qr,"BANK"+token); return true; }
    catch(InvalidOperationException) { return false; }
}
var attempts = await Task.WhenAll(TrySettle(),TrySettle());
Check(attempts.Count(x=>x)==1 && await Stock()==48 && (await sales.TaiDuLieuAsync(qr.Id)).Paid,"KT08 two confirmations, one success, one stock deduction");
var baseline = await reports.TaiDuLieuAsync(new(date,date));
var bank = baseline.Payments.Single(x=>x.Method==Transfer);
var priorBank = after.Payments.Single(x=>x.Method==Transfer);
Check(!baseline.Payments.Any(x=>x.Method==Qr) && bank.Count==priorBank.Count+1 && bank.Amount==priorBank.Amount+total &&
    (await sales.TaiDuLieuAsync(qr.Id)).Payments.Single().Method==Qr, "Legacy QR retained and aggregated with transfers");
var retry=await Submit(await Draft(),[new(Cash,5_000_000,Success),new(Transfer,15_000_000,Waiting,"TRY"+token)]);
var failed=await sales.CapNhatThanhToanAsync(retry.Id,retry.Fingerprint,retry.Payments.Single(x=>x.Pending).Id,Failed,null);
var testStore = new AppSettingsStore(Path.Combine(AppContext.BaseDirectory, "test-collection"));
await testStore.LuuAsync(VietQrChecks.Recipient with { Phone="0900000000", Address="Thử nghiệm" });
var collection = new SaleManagementViewModel(sales,new CustomerRepository(),testStore) { ViewedInvoice=failed, IsDetailsOpen=true };
collection.ThuBuCommand.Execute(null);
Check(collection.CheckoutForm is {AllowFinance:false} topUp && topUp.TransferDescription==failed.Code &&
    topUp.TotalText==SaleInvoiceItem.DinhDangTien(15_000_000), "Collect uses the unpaid amount and same invoice code");
collection.CheckoutForm!.MethodIndex = 1;
var topUpQr = collection.CheckoutForm.QrImage!;
collection.DongHopThoaiCommand.Execute(null);
collection.ThuBuCommand.Execute(null);
Check(collection.CheckoutForm?.QrImage?.SequenceEqual(topUpQr) == true, "Reopen top-up QR");
collection.DongHopThoaiCommand.Execute(null);
var end=await sales.ThuBuAsync(failed.Id,failed.Fingerprint,[new(Qr,15_000_000,Success,"FINAL"+token)]);
var final=await reports.TaiDuLieuAsync(new(date,date));
Check(end.Payments.Single(x=>x.IsBank && !x.Pending && x.State==Success).Method==Transfer, "Legacy caller saves a new transfer");
Check(end.Paid && end.Payments.Count==3 && end.Received==total && final.Net-baseline.Net==total &&
    final.Collected-baseline.Collected==total && final.InvoiceCount==baseline.InvoiceCount+1 && await Stock()==47,
    $"KT09 invoice {end.Id}, two successes + one failure, receipts +20000000, revenue +20000000");
var clients = await new CustomerRepository().TaiDuLieuAsync();
Check(clients.Single(c=>c.Id==customer).Invoices.Single(i=>i.Id==paid.Id).SellerDisplay==employee.FullName,
    "Customer invoice history preserves seller");
Check(clients.Single(c=>c.Id==customer).Invoices.Single(i=>i.Id==end.Id).Payments.Count==3,"Customer history matches invoice");
Check((await new DashboardRepository().TaiDuLieuAsync(date,2)).RevenueDays.Single(x=>x.Date==date).Revenue==final.Net,"Dashboard and report totals agree");
Check(final.TaoBangBaoCao("Thanh toán").Rows.Count==final.Payments.Count,"Payment report grouping");
ReportDocumentBuilder.XuatExcel(final,Path.Combine(AppContext.BaseDirectory,"payment-check.xlsx"));
Console.WriteLine("PASS Excel export");
var phone = (await sales.TaiBienTheAsync()).First(v=>v.RequiresSerial && v.Stock>0);
var device = await db.THIET_BIs.AsNoTracking().FirstAsync(x=>x.ma_bien_the==phone.Id && x.ma_ct_hd==null && x.trang_thai=="TON_KHO");
var held=await sales.LuuAsync(new() { CustomerId=customer, Lines=[
    new(){ VariantId=phone.Id, Quantity=1, Price=phone.Price, SkipPromotions=true, RequiresSerial=true, Serials=[device.ma_seri] }
]},null,"NHAP");
var awaiting=await Submit(held,[new(Qr,held.Total,Waiting,"PHONE"+token)]);
var warranty=new WarrantyRepository();
Check(!(await warranty.TimThietBiAsync(device.ma_seri))!.Confirmed, "Pending QR holds device without warranty");
var vm = new SaleManagementViewModel(sales,new CustomerRepository()) { ViewedInvoice=awaiting,IsDetailsOpen=true };
vm.XacNhanDaNhanTienCommand.Execute(awaiting.Payments.Single());
vm.ConfirmationCode="IN"+token;
await vm.XacNhanCommand.ExecuteAsync(null);
var sold = await warranty.TimThietBiAsync(device.ma_seri);
Check(vm.ViewedInvoice.Paid && sold!.Confirmed && sold.Status=="DA_BAN" && sold.WarrantyStart==date,
    "QR confirmation in invoice details starts warranty and delivers device");
var afterPhone=await reports.TaiDuLieuAsync(new(date,date));
var cancelled = await Submit(await Draft(),[new(Qr,total,Waiting,"CANCEL"+token)]);
var voidable = await sales.CapNhatThanhToanAsync(cancelled.Id,cancelled.Fingerprint,cancelled.Payments.Single().Id,Cancelled,null);
var closed = await sales.LuuAsync(voidable,voidable.Fingerprint,"DA_HUY");
Check(closed.Status=="DA_HUY" && closed.Payments.Single().State==Cancelled && await Stock()==47 &&
    (await reports.TaiDuLieuAsync(new(date,date))).Collected==afterPhone.Collected, "Cancelled QR retained, no money or stock effect");
foreach (var (condition, sql) in new (string,string)[] {
    ("positive", $"INSERT dbo.THANH_TOAN(ma_hd,phuong_thuc,so_tien,trang_thai) VALUES({paid.Id},'TIEN_MAT',0,'THANH_CONG')"),
    ("invoice FK", "INSERT dbo.THANH_TOAN(ma_hd,phuong_thuc,so_tien,trang_thai) VALUES(-1,'TIEN_MAT',1,'THANH_CONG')"),
    ("company required", $"INSERT dbo.THANH_TOAN(ma_hd,phuong_thuc,so_tien,trang_thai) VALUES({paid.Id},'TRA_GOP',1,'CHO_XAC_NHAN')") })
{
    await using var tx=await db.Database.BeginTransactionAsync();
    try { await db.Database.ExecuteSqlRawAsync(sql); throw new Exception("Missing constraint "+condition); }
    catch (Microsoft.Data.SqlClient.SqlException error) when (error.Number==547) { Console.WriteLine("PASS SQL "+condition); }
    finally { await tx.RollbackAsync(); }
}
await SePayChecks.SettleAsync(sales, await Draft(), Stock);
await ReconcileAsync(db);
Preview.Render();
