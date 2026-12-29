using System.Net;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using LVTN_HoangHung.Configuration;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Services;
using LVTN_HoangHung.ViewModels;

internal static class SePayChecks
{
    private const string TestToken = "local-test-value";
    private sealed class FakeHttp : HttpMessageHandler
    {
        internal HttpStatusCode Status = HttpStatusCode.OK;
        internal object[] Rows = [];
        internal bool More;
        internal int Calls;
        internal string? Body;
        internal bool Offline;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Calls++;
            if (Offline) throw new HttpRequestException(HttpRequestError.NameResolutionError);
            Check(request.Method == HttpMethod.Get && request.RequestUri?.Host == "userapi.sepay.vn" &&
                request.Headers.Authorization?.ToString() == "Bearer " + TestToken &&
                !request.RequestUri.Query.Contains(TestToken), "API request");
            return Task.FromResult(new HttpResponseMessage(Status)
            {
                Content = new StringContent(Body ?? JsonSerializer.Serialize(new { status = "success", data = Rows,
                    meta = new { pagination = new { total = Rows.Length, has_more = More } } }))
            });
        }
    }

    private static StoreSettings Settings() => VietQrChecks.Recipient with
    {
        Phone = "0900000000", Address = "Thử nghiệm", SePayAccountId = Guid.NewGuid(),
        ProtectedSePayToken = SePayClient.BaoVe(TestToken)
    };
    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception("SePay " + message);
    }

    private static object Row(StoreSettings settings, string code, decimal amount, string reference = "FT123", string direction = "in") =>
        new { id = Guid.NewGuid(), bank_account_id = settings.SePayAccountId, account_number = settings.BankAccount,
            transfer_type = direction, amount_in = amount, amount_out = 0, transaction_content = "CK " + code + ".",
            reference_number = reference, transaction_date = "2026-12-28 23:59:58" };

    internal static async Task RunAsync()
    {
        var settings = Settings();
        var stub = new FakeHttp();
        using var http = new HttpClient(stub);
        var api = new SePayClient(http);
        var draft = new SettingsDraft(settings);
        Check(draft.TaoCaiDat() == settings && !JsonSerializer.Serialize(settings).Contains(TestToken), "encrypted settings");
        draft.UseSePay = false;
        Check(!draft.TaoCaiDat().SePayEnabled && draft.TaoCaiDat().ProtectedSePayToken == "", "disable and forget");
        stub.Rows = [new { id = settings.SePayAccountId, bank_bin = settings.BankBin, account_number = settings.BankAccount, active = 1 }];
        var folder = Path.Combine(AppContext.BaseDirectory, "test-store");
        var store = new AppSettingsStore(folder);
        var fresh = new SettingsDraft(draft.TaoCaiDat()) { UseSePay = true, NewProtectedToken = settings.ProtectedSePayToken };
        var config = new SettingsViewModel(store, api) { Draft = fresh };
        var before = store.Current;
        async Task TestConnection(bool error, string part)
        {
            await config.KiemTraSePayCommand.ExecuteAsync(null);
            Check(config.SePayError == error && config.SePayMessage.Contains(part) && store.Current == before &&
                !config.SePayMessage.Contains(TestToken), "check without save: " + config.SePayMessage);
        }
        await TestConnection(false, "Token hợp lệ");
        stub.Status = HttpStatusCode.Unauthorized;
        await TestConnection(true, "401");
        stub.Status = HttpStatusCode.Forbidden;
        await TestConnection(true, "403");
        stub.Status = HttpStatusCode.BadGateway;
        await TestConnection(true, "502");
        stub.Status = HttpStatusCode.OK;
        stub.Offline = true;
        await TestConnection(true, "DNS");
        stub.Offline = false;
        stub.Body = "<html>Proxy</html>";
        await TestConnection(true, "JSON");
        stub.Body = """{"status":"success","data":[{"id":"local-test-value"}]}""";
        await TestConnection(true, "trường id");
        stub.Body = null;
        stub.Rows = [];
        await TestConnection(true, "liên kết");
        stub.Rows = [new { id = settings.SePayAccountId, bank_bin = 970436, account_number = settings.BankAccount, active = false }];
        await TestConnection(true, "ngừng kết nối");
        stub.Rows = [new { id = settings.SePayAccountId, bank_bin = 970436, account_number = settings.BankAccount, active = true }];
        await TestConnection(false, "Token hợp lệ");
        fresh.BankAccount = "12345";
        await TestConnection(true, "Số tài khoản");
        fresh.BankAccount = settings.BankAccount;
        stub.Body = JsonSerializer.Serialize(new { status = "success", data = new[] { new { id = settings.SePayAccountId,
            bank_bin = settings.BankBin, account_number = settings.BankAccount, active = "1" } },
            meta = new { pagination = new { total = "1", has_more = 0 } } });
        await TestConnection(false, "Token hợp lệ");
        Console.WriteLine("PASS SePay check without save, response formats, offline, HTTP, linked account and sanitized errors");
        await store.LuuAsync(await fresh.TaoCaiDatSePayAsync(api));
        stub.Body = null;
        var restored = new AppSettingsStore(folder);
        Check(restored.Current == settings && !File.ReadAllText(Path.Combine(folder, "settings.json")).Contains(TestToken),
            "store verified bank link and reload encrypted token");
        var disable = new SettingsDraft(restored.Current) { UseSePay = false };
        await restored.LuuAsync(await disable.TaoCaiDatSePayAsync(api));
        Check(!new AppSettingsStore(folder).Current.SePayEnabled, "disable saved config");
        var form = new SalePaymentForm(500000, invoiceCode:"HD261228-001", recipient:settings) { MethodIndex = 1 };
        var code = form.TransferDescription;
        Check(SePayClient.LaKhoanCho(settings, 1, form.Rows.Single()) &&
            !SePayClient.LaKhoanCho(settings, 2, form.Rows.Single()), "reference binding");
        var vm = new SaleManagementViewModel { CheckoutForm = form, IsDialogOpen = true };
        Task Poll() => vm.DoiChieuSePayAsync(api, settings, CancellationToken.None);
        var valid = Row(settings, code, 500000.00m);
        foreach (object[] rows in new object[][] {
            [], [Row(settings, code, 500001)], [Row(settings, code, 500000, direction:"out")],
            [Row(settings with { BankAccount = "12345" }, code, 500000)],
            [Row(Settings(), code, 500000)], [Row(settings, code+"B", 500000)],
            [Row(settings, code + " " + code, 500000)], [Row(settings, code, 500000, "a b")], [valid, valid] })
        {
            stub.Rows = rows;
            await Poll();
            Check(form.Reference == "" && !form.Verified, "reject ambiguous or unmatched");
        }
        stub.Rows = [valid];
        stub.More = true;
        await Poll();
        Check(!form.Verified, "partial response");
        stub.More = false;
        stub.Status = HttpStatusCode.Unauthorized;
        await Poll();
        Check(!form.Verified && form.SePayStatus.Contains("Token"), "expired token");
        stub.Status = HttpStatusCode.OK;
        await Poll();
        Check(form.Verified && form.Reference == "FT123" && form.Rows.Single().State == PaymentItem.Success, "checkout");
        form.CashText = "250000";
        Check(!form.Verified && form.Reference == "", "amount change clears receipt");
        form.TachKhoanThanhToanCommand.Execute(null);
        Check(form.TransferDescription != code && form.Rows.Select(x => x.Reference).Distinct().Count() == 2, "split amounts");
        form.NhanKetQuaSePay(code, 250000, new("late", DateTime.Now));
        Check(!form.Verified, "ignore late result");
        form.Reference = "MANUAL";
        form.Verified = true;
        var calls = stub.Calls;
        await Poll();
        Check(form.Reference == "MANUAL" && stub.Calls == calls, "manual fallback");
        var loan = new SalePaymentForm(500000, invoiceCode:"HD261228-002", recipient:settings)
            { MethodIndex = 2, DownText = "200000", DownMethod = 1 };
        vm.CheckoutForm = loan;
        stub.Rows = [Row(settings, loan.TransferDescription, 200000)];
        stub.Status = HttpStatusCode.ServiceUnavailable;
        await Poll();
        Check(loan.Reference == "" && !loan.Verified, "service unavailable");
        stub.Status = HttpStatusCode.OK;
        await Poll();
        Check(loan.Reference == "FT123" && !loan.Verified && !loan.CanConfirm, "finance approval remains manual");
        loan.Reference = "";
        stub.Status = HttpStatusCode.TooManyRequests;
        calls = stub.Calls;
        await Poll();
        await Poll();
        Check(stub.Calls == calls + 1 && loan.Reference == "", "rate limit backoff");
        Console.WriteLine("PASS SePay encrypted settings, bank link, API, mismatch, stale response, pagination, split and manual fallback");
    }

    internal static async Task SettleAsync(SaleRepository sales, SaleInvoiceItem draft, Func<Task<int>> stock)
    {
        var settings = Settings();
        var store = new AppSettingsStore(Path.Combine(AppContext.BaseDirectory, "test-checkout"));
        await store.LuuAsync(settings);
        var checkout = new SaleManagementViewModel(sales, new CustomerRepository(), store);
        await checkout.TaiDuLieuAsync();
        checkout.SelectedHistory = checkout.History.Single(x => x.Id == draft.Id);
        await checkout.MoLichSuHoaDonCommand.ExecuteAsync(null);
        await checkout.ThanhToanCommand.ExecuteAsync(null);
        var form = checkout.CheckoutForm ?? throw new Exception(checkout.Error);
        form.MethodIndex = 1;
        var originalCode = form.TransferDescription;
        checkout.DongHopThoaiCommand.Execute(null);
        await checkout.ThanhToanCommand.ExecuteAsync(null);
        Check(checkout.CheckoutForm?.TransferDescription == originalCode && checkout.CheckoutForm.QrImage != null,
            "restore draft QR after backing out");
        var before = await stock();
        await checkout.XacNhanCommand.ExecuteAsync(null);
        await checkout.XemQrHoaDonCommand.ExecuteAsync(null);
        Check(checkout.TransferQr?.Description == originalCode && checkout.HasPendingTransfer, "current invoice QR");
        var saved = await sales.TaiDuLieuAsync(draft.Id);
        var vm = new SaleManagementViewModel(sales, new CustomerRepository(), store);
        await vm.TaiDuLieuAsync();
        vm.ViewedInvoice = saved;
        vm.IsDetailsOpen = true;
        await vm.XemLaiQrCommand.ExecuteAsync(saved.Payments.Single());
        Check(vm.TransferQr?.Description == originalCode && vm.TransferQr.Image.SequenceEqual(form.QrImage!) &&
            !vm.IsDialogOpen && await stock() == before, "saved QR after restarting checkout");
        var stub = new FakeHttp { Rows = [Row(settings, form.TransferDescription, draft.Total - 1)] };
        using var http = new HttpClient(stub);
        var api = new SePayClient(http);
        Task Poll() => vm.DoiChieuSePayAsync(api, settings, CancellationToken.None);
        await Poll();
        Check(!(await sales.TaiDuLieuAsync(saved.Id)).Paid && await stock() == before, "wrong amount");
        var reference = Guid.NewGuid().ToString("N");
        stub.Rows = [Row(settings, form.TransferDescription, draft.Total, reference)];
        await Poll();
        await Poll();
        var updated = await sales.TaiDuLieuAsync(saved.Id);
        Check(!vm.IsQrOpen && vm.ViewedInvoice!.Paid && updated.Paid && updated.Payments.Single().Reference == reference &&
            updated.Payments.Single().Time == new DateTime(2026,12,28,23,59,58) && await stock() == before - 1 &&
            stub.Calls == 2, "SQL reconciliation once: " + vm.SePayMessage);
        checkout.DongChiTietCommand.Execute(null);
        await checkout.XemLaiQrCommand.ExecuteAsync(checkout.ViewedInvoice!.Payments.Single());
        Check(!checkout.IsQrOpen && checkout.ViewedInvoice.Paid, "another terminal already settled");
        Console.WriteLine("PASS SePay draft and saved QR, wrong amount ignored, bank time, stock deducted once, stale QR refused");
    }
}
