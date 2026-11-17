# Quản lý nhập hàng

Mở bằng mục **Nhập hàng** trên thanh điều hướng. Luồng xử lý giữ theo cấu trúc hiện có:

`PurchaseManagementView → PurchaseManagementViewModel → PurchaseRepository → AppDbContext → SQL Server`.

## Tổ chức giao diện

- `PurchaseManagementView.xaml`: bố cục trang nhập hàng và tham chiếu lớp hộp thoại.
- `Dialogs/PurchaseDialogHost.xaml`: nền mờ, khung, tiêu đề, lỗi và các nút thao tác chung.
- `Dialogs/ConfirmPurchaseDialog.xaml`: thông báo xác nhận nhập và tổng kết tăng tồn.
- `Dialogs/CancelPurchaseDialog.xaml`: thông báo hủy phiếu và ô nhập lý do.
- `Dialogs/DiscardChangesDialog.xaml`: thông báo bỏ thay đổi chưa lưu.
- `Dialogs/SelectProductForm.xaml`, `Dialogs/SupplierForm.xaml`: form chọn biến thể và thêm/sửa nhanh nhà cung cấp.
- `Resources/Styles/PurchaseControls.xaml`: style dùng chung cho trang và các hộp thoại/form.

Các control trong `Dialogs` kế thừa DataContext của trang, tiếp tục dùng lệnh và trạng thái trong `PurchaseManagementViewModel`. `PurchaseDialogHost.FocusFirstElement()` xử lý focus khi mở; phím Escape và trả focus vẫn được điều phối tại trang.

## Thao tác

- Chọn nhà cung cấp đang sử dụng, ngày nhập và trạng thái thanh toán; ghi chú tối đa 500 ký tự.
- **Chọn sản phẩm** mở danh sách các biến thể đang kinh doanh thuộc sản phẩm đang kinh doanh. Chọn lại biến thể đã có sẽ chọn dòng hiện có, không tạo dòng trùng.
- Chọn dòng để sửa số lượng và đơn giá, rồi **Cập nhật dòng**. Khi lưu/xác nhận, nội dung đang nhập của dòng được cập nhật trước khi kiểm tra phiếu.
- Đơn giá dùng định dạng Việt Nam: `22.000.000`, `22000000` hoặc `22000000,50`. Số lượng phải là số nguyên dương. Đơn giá bằng 0 được phép theo ràng buộc CSDL.
- **Lưu nháp** lưu thông tin và chi tiết, chưa cộng tồn. Có thể lưu nháp chưa có mặt hàng nhưng phải chọn nhà cung cấp và ngày hợp lệ.
- **Xác nhận nhập** mở hộp xác nhận; không cho xác nhận phiếu rỗng. Phiếu và tồn kho được cập nhật trong cùng một giao dịch.
- **Hủy phiếu** chỉ áp dụng cho phiếu nháp đã lưu; giữ thông tin/chi tiết đã lưu, ghi thêm lý do hủy nếu có, không thay đổi tồn. Các chỉnh sửa chưa lưu được bỏ khi hủy.
- Phiếu đã xác nhận hoặc đã hủy chỉ xem; không sửa, xác nhận lại hoặc hủy tiếp. Việc hoàn tác phiếu đã xác nhận chưa thuộc luồng này.
- Lịch sử lọc theo ngày, trạng thái, mã phiếu, mã/tên nhà cung cấp. Nút **Mở** luôn đọc lại phiếu từ CSDL.
- Tạo/mở phiếu khác khi còn thay đổi sẽ yêu cầu xác nhận bỏ thay đổi. Chuyển sang trang khác rồi trở lại vẫn giữ phiên nhập hàng hiện tại trong cửa sổ ứng dụng.
- Khung nhà cung cấp dùng lại `SupplierItem`, `SupplierRepository`, `SupplierValidation` để thêm/sửa thông tin nhanh.

## Tính nhất quán

`NHAP → DA_XAC_NHAN` hoặc `NHAP → DA_HUY`. Dùng giao dịch Serializable và khóa cập nhật trên phiếu để ngăn hai máy cùng xử lý phiếu. Đối chiếu toàn bộ dữ liệu đã tải để từ chối ghi đè bản sửa mới hơn. Cộng tồn bằng biểu thức SQL, kiểm tra nhà cung cấp/biến thể/sản phẩm ngay trong giao dịch. Bất kỳ lỗi ghi nào trước commit đều rollback toàn bộ.

Mã hiển thị `PNyyMMdd-id` được tạo từ ngày nhập và khóa INT IDENTITY, không thêm cột hoặc sửa schema. Khi chưa lưu, màn hình ghi “mã tự sinh khi lưu”.

Không nhập seri khi nhập hàng. Không thay đổi giá bán. CSDL hiện không có cột giá vốn bình quân nên màn hình này không tạo giá vốn mới.

## Kiểm tra

Từ thư mục chứa solution:

```powershell
dotnet run --project verification/PurchaseSmoke/PurchaseSmoke.csproj
```

Kiểm tra XAML/binding, tổng tiền theo ảnh mẫu, lọc không đổi tổng, chặn phiếu rỗng, số lượng/đơn giá lỗi, dòng trùng, bỏ thay đổi và khóa trạng thái. Bộ kiểm tra tạo ảnh trang và các hộp thoại, không ghi CSDL.

Đọc dữ liệu SQL Server hiện tại, không ghi:

```powershell
dotnet run --project verification/PurchaseSmoke/PurchaseSmoke.csproj -- --db-read
```

Các ca ghi CSDL cần kiểm tra trên dữ liệu thử: lưu/mở lại nháp; xác nhận một lần và đối chiếu tồn; hai máy cùng xác nhận; sửa bản cũ; lỗi giữa giao dịch không để lại tăng tồn; hủy nháp giữ chi tiết và ghi chú. Không chạy thử các ca này bằng phiếu nghiệp vụ thật.
