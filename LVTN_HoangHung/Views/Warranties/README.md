# Module bảo hành

Module giữ cấu trúc hiện tại của dự án, không thêm tầng Service hay lớp xử lý chung mới.

| Thư mục / tệp | Trách nhiệm |
|---|---|
| `Items/WarrantyItem.cs` | Dữ liệu một phiếu, bản nhập độc lập, thông tin thiết bị và nhãn trạng thái |
| `Validation/WarrantyValidation.cs` | Kiểm tra mô tả lỗi, giới hạn ký tự, trạng thái và ngày nhận / trả |
| `Data/Repositories/WarrantyRepository.cs` | Đọc danh sách, tra cứu sê-ri, lịch sử và ghi giao dịch SQL Server |
| `ViewModels/WarrantyManagementViewModel.cs` | Lựa chọn, tìm / lọc / phân trang, tiếp nhận, sửa, hủy và bàn giao |
| `Views/Warranties/WarrantyManagementView.*` | Bố cục danh sách và chi tiết; tạo bản in |
| `Views/Warranties/WarrantyEditor.*` | Form dùng chung cho tiếp nhận và chỉnh sửa |
| `Views/Warranties/Dialogs/` | Hộp tiếp nhận, xác nhận hủy và bàn giao |
| `Views/Shell/Layout.*` | Nối menu Bảo hành vào trang |

## Luồng lưu

1. Người dùng nhập sê-ri, bấm Tra cứu. ViewModel đọc thông tin thiết bị và lịch sử qua Repository.
2. Điền mô tả lỗi, ngày nhận, trạng thái; ngày hẹn trả, nội dung xử lý và ghi chú tùy chọn.
3. ViewModel kiểm tra dữ liệu rồi gọi `SaveAsync`. Repository kiểm tra lại dữ liệu, tìm sê-ri trong CSDL và kiểm tra phiếu đang mở.
4. Repository ghi phiếu và trạng thái thiết bị trong một giao dịch Serializable. Nếu lỗi, toàn bộ giao dịch được hoàn tác.
5. ViewModel tải lại danh sách và chọn phiếu vừa lưu. Nếu tải lại lỗi sau khi ghi thành công, thông báo rõ rằng phiếu đã lưu.

## Quy tắc

- Một sê-ri chỉ có một phiếu chưa kết thúc: Tiếp nhận / Đang xử lý / Đã xử lý.
- Khi có phiếu đang mở, thiết bị ở trạng thái Đang bảo hành. Không thay đổi số lượng tồn của biến thể.
- Không đổi sê-ri của phiếu đã lưu. Nếu nhập lại sê-ri trong form mới, phải tra cứu đúng mã trước khi lưu.
- Phiếu Đã trả / Hủy được giữ lại, không cho sửa hoặc xóa. Có thể tiếp nhận phiếu mới sau đó.
- Ngày hẹn trả, ngày trả không trước ngày tiếp nhận. Trạng thái Đã trả yêu cầu ngày trả thực tế; nút Bàn giao mặc định chọn hôm nay.
- Hủy phiếu giữ lại ghi chú / lý do hủy. Nút hủy và bàn giao dùng thông tin đã lưu; khi đang sửa phải lưu hoặc hủy chỉnh sửa trước.
- Khi kết thúc bảo hành, thiết bị Đang bảo hành trở về Đã bán nếu thuộc hóa đơn bán đã xác nhận, còn lại về Tồn kho. Trạng thái Hỏng / Hủy không bị ghi đè khi đóng phiếu.
- `CatalogConcurrency` so sánh dữ liệu gốc và bổ sung điều kiện UPDATE, tránh ghi đè phiếu đã bị sửa trên máy khác.
- Mã hiển thị `BHyyMMdd-id`, dùng khóa identity của SQL Server nên không tự đếm mã theo ngày.

## Thời hạn bảo hành

Model EF hiện tại chưa có hai thuộc tính ngày bắt đầu / kết thúc. Repository chỉ đọc hai cột `ngay_bat_dau_bao_hanh`, `ngay_ket_thuc_bao_hanh` khi CSDL có đủ hai cột. CSDL cũ vẫn dùng được, hiển thị Chưa có; không tự suy ra thời hạn 12 tháng. Module chỉ tra cứu, không chỉnh sửa thời hạn bảo hành của thiết bị.

## Kiểm tra

`verification/WarrantySmoke` kiểm tra validation, tìm kiếm / lọc / phân trang, bản sửa độc lập, tra cứu sê-ri, hủy, bàn giao, concurrency mapping, binding WPF, hộp thoại và nội dung in. Repository giả lập phục vụ kiểm tra ViewModel; không ghi dữ liệu thật.

```powershell
dotnet run --project verification/WarrantySmoke/WarrantySmoke.csproj
```

Thêm `--database-read` để chỉ đọc danh sách từ CSDL cấu hình hiện tại. Việc ghi giao dịch và vận hành nhiều máy cần kiểm tra trên CSDL thử nghiệm. In dùng hộp chọn máy in của Windows.
