# HungShop

Ứng dụng quản lý cửa hàng điện thoại trên Windows, dùng WPF, .NET 9 và SQL Server.

## Cài trên laptop

1. Cài .NET 9 SDK và SQL Server 2017 trở lên. Có thể dùng SQL Server Express hoặc LocalDB. Mở thư mục chứa `LVTN_HoangHung.sln`.
2. Trong SQL Server Management Studio, kết nối đúng máy chủ và chạy toàn bộ [01_TaoCSDL.sql](database/01_TaoCSDL.sql). Tệp tạo `QuanLyCuaHangDienThoai`, 22 bảng, các khóa, ràng buộc, chỉ mục, hai trigger kiểm soát khoản thu và hai chức vụ bắt buộc.
3. Nếu cần dữ liệu minh họa, chạy tiếp [02_SeedDuLieu.sql](database/02_SeedDuLieu.sql) trên cùng máy chủ. Dữ liệu gồm 14 sản phẩm, 16 biến thể, 30 khách hàng, 62 hóa đơn và 69 khoản thanh toán. Tệp bỏ qua cửa hàng đã có dữ liệu nghiệp vụ.
4. Mở solution bằng Visual Studio có công cụ phát triển .NET desktop hoặc dùng PowerShell từ thư mục gốc.

```powershell
dotnet restore LVTN_HoangHung.sln
dotnet run --project LVTN_HoangHung -c Release
```

5. Mặc định ứng dụng dùng xác thực Windows trên máy chủ `.`. Nếu dùng Express hoặc LocalDB, nhập đúng tên máy chủ trong cấu hình kết nối, ví dụ `.\SQLEXPRESS` hoặc `(localdb)\MSSQLLocalDB`. Chọn `QuanLyCuaHangDienThoai`, kiểm tra kết nối rồi lưu.
6. Lần đầu, dùng kết nối có quyền `db_owner` và tạo tài khoản quản lý trong ứng dụng. Dữ liệu mẫu không đặt sẵn mật khẩu. Xem [hướng dẫn sử dụng](docs/HungShop/TrienKhai.md).

**Nếu cần chuyển dữ liệu thật**, hãy sao lưu và khôi phục CSDL tương thích trên laptop, đồng thời chuyển riêng ảnh sản phẩm và logo. Hai script trên dành cho cài mới. Script đầu bỏ qua CSDL đã có bảng. Hãy giữ bản sao lưu trước khi đổi máy. Cần cấu hình lại tài khoản nhận VietQR và token SePay trên laptop.

## Xem lại QR chuyển khoản

- Vừa đóng bằng **Quay lại** hoặc Esc, bấm **Thanh toán** trên cùng hóa đơn chưa thay đổi. Với khoản thu bù, bấm lại **Thu bù phần thiếu**. Ứng dụng giữ lần nhập gần nhất trong phiên bán hàng.
- Khi đã **Lưu thanh toán** và còn chờ tiền, bấm **Xem lại mã QR** trên hóa đơn hiện tại hoặc mở **Bán hàng → Lịch sử hóa đơn**, nhấp đúp hóa đơn và chọn **Xem lại QR** đúng dòng. Mỗi khoản dùng đúng số tiền và nội dung đã lưu.
- Nếu đã đổi tài khoản nhận hoặc thiếu thông tin mã gốc, kiểm tra giao dịch thủ công. Xem [cấu hình và đối chiếu SePay](docs/HungShop/SePay.md).

## Kiểm thử

Kiểm tra QR trên giao diện với phản hồi SePay giả lập, không cần token hay kết nối ngân hàng.

```powershell
dotnet run --project tests/PaymentSmoke -- --sepay
dotnet run --project tests/FeedbackSmoke
```

Để kiểm tra cửa hàng mẫu ngay sau khi nạp, chạy `dotnet run --project tests/PaymentSmoke -- --read-sample "."`. Thay `.` bằng tên máy chủ SQL Server vừa cài. Lệnh này dùng xác thực Windows và chỉ đọc dữ liệu.

Để kiểm tra toàn bộ luồng ghi dữ liệu, cần LocalDB và `sqlcmd`. Dùng tên phiên thử mới cho mỗi lần chạy. Tệp chuẩn bị tạo dữ liệu thử riêng, bỏ qua bước nạp mẫu của cửa hàng.

```powershell
$instance = "HSAppTest_" + (Get-Date -Format yyyyMMddHHmmss)
.\tests\Plan18Smoke\Prepare.ps1 -instance $instance
dotnet run --project tests/Plan18Smoke -- $instance --auth
dotnet run --project tests/Plan18Smoke -- $instance
dotnet run --project tests/PaymentSmoke -- --localdb $instance
```
