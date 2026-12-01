# Quản lý khách hàng

Luồng dữ liệu: `CustomerManagementView` → `CustomerManagementViewModel` → `CustomerRepository` → SQL Server. Giữ nguyên các bảng DB First hiện có, không cần chạy migration.

| Vị trí | Trách nhiệm |
|---|---|
| `Views/Customers/CustomerManagementView.xaml` | Danh sách, phân trang, khung thông tin và lịch sử mua hàng |
| `Views/Customers/CustomerManagementView.xaml.cs` | Mở rộng khung khi chọn dòng, focus, Escape và hộp thoại in |
| `Views/Customers/Dialogs/` | Xác nhận/thông báo xóa và xem chi tiết hóa đơn |
| `ViewModels/CustomerManagementViewModel.cs` | Chọn khách hàng, tìm kiếm, bản nháp chỉnh sửa, điều phối lưu/xóa |
| `Items/CustomerItem.cs` | Dữ liệu binding khách hàng, hóa đơn và dòng hóa đơn |
| `Validation/CustomerValidation.cs` | Validation chung cho bản nháp và Repository |
| `Data/Repositories/CustomerRepository.cs` | Đọc dữ liệu, lưu thông tin và kiểm tra liên kết khi xóa |
| `Resources/Styles/CustomerControls.xaml` | Kiểu ô nhập và nội dung bảng; kế thừa style chung |

## Thao tác

- Vào **Khách hàng**, bấm một dòng để mở thông tin và lịch sử tương ứng. Mặc định chưa chọn khách hàng và chưa mở khung chi tiết.
- **Sửa** mở bản nháp riêng. **Hủy** hoặc Escape khôi phục thông tin gốc. Trong lúc sửa, tìm kiếm/chuyển dòng/phân trang bị khóa để tránh mất dữ liệu nhập.
- **Thêm khách hàng** mở hộp thoại riêng trong `Dialogs/AddCustomerForm.xaml`, giữ nguyên khách hàng đang chọn. Hủy, nút × hoặc Escape đóng hộp thoại; mở lại tạo bản nháp trống. Lưu thất bại giữ dữ liệu đã nhập. Chỉ họ tên bắt buộc, tối đa 150 ký tự; điện thoại 8–15 chữ số nếu có, email 150 ký tự, địa chỉ 300 ký tự, ghi chú 500 ký tự. Khách hàng có thể trùng tên.
- Mã `KH001` là cách hiển thị của khóa số tự tăng, không phải cột mã bổ sung.
- Lịch sử hiển thị mọi hóa đơn liên kết; số đơn, chi tiêu và ngày mua gần nhất chỉ tính hóa đơn đã thanh toán, loại nháp/hủy.
- **Xóa** chỉ thực hiện sau xác nhận và khi không có bất kỳ hóa đơn liên kết nào. Repository kiểm tra lại trong giao dịch và dùng khóa ngoại bảo vệ dữ liệu; không xóa dây chuyền.
- Chọn một hóa đơn rồi **Mở hóa đơn** (hoặc bấm đúp dòng) để xem; **In lại hóa đơn** mở hộp chọn máy in. Chỉ gửi lệnh in sau khi người dùng xác nhận ở hộp này.
- **Tải lại** đọc lại dữ liệu. Cập nhật/xóa dùng fingerprint và concurrency token để phát hiện thông tin bị thay đổi từ máy khác.

## Kiểm tra

Từ thư mục chứa solution:

```powershell
dotnet run --project verification/CustomerSmoke/CustomerSmoke.csproj
```

Bộ kiểm tra dùng Repository giả và control WPF thật: lựa chọn, binding, validation, bản nháp, thống kê hóa đơn, tìm kiếm không dấu, phân trang, xác nhận xóa, lưu và khôi phục khi tải lại thất bại. Không ghi CSDL và không gửi lệnh in.

Có thể thêm `-- --database-read` để kiểm tra truy vấn với CSDL trong cấu hình hiện tại; chế độ này chỉ đọc. Việc thêm/sửa/xóa trên SQL Server thật cần kiểm thử với CSDL thử nghiệm riêng.
