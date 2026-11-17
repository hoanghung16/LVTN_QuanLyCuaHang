# Kiểm tra các lỗi sau review

Chạy từ thư mục chứa `LVTN_HoangHung.sln`, với Windows và .NET 9 SDK:

```powershell
dotnet build LVTN_HoangHung.sln
dotnet run --project verification/ValidationSmoke/ValidationSmoke.csproj
dotnet run --project verification/PurchaseSmoke/PurchaseSmoke.csproj
dotnet run --project verification/RegressionSmoke/RegressionSmoke.csproj
```

Ba bộ kiểm tra trên không kết nối hay ghi CSDL. `RegressionSmoke` kiểm tra giữ dữ liệu từng dòng phiếu nhập khi chuyển/lọc dòng, ngăn đổi cấu hình đã có tồn/giao dịch, bản chỉnh sửa cũ, danh mục ngừng sử dụng và lỗi tải lại sau khi ghi thành công. Các ca lỗi sau khi ghi dùng Repository giả; lỗi ghi đồng thời dùng EF interceptor trước khi mở kết nối.

## CSDL đang sử dụng

Chạy `database/02_Unique_Supplier_Name.sql` trên SQL Server để thêm index duy nhất cho tên nhà cung cấp. Script có transaction, chạy lại được, chuẩn hóa khoảng trắng ở hai đầu tên và dừng nếu có tên trùng/rỗng; không xóa hoặc tự gộp nhà cung cấp. Ứng dụng cũng kiểm tra trùng tên trong transaction Serializable để bảo vệ các máy chạy cùng phiên bản trước khi index được áp dụng.

Cơ chế chống ghi đè dùng các trường hiện có làm concurrency token của EF, không cần thêm cột. Bản gốc được giữ trong `OriginalState` từ lúc đọc, truyền qua bản sao chỉnh sửa và đối chiếu trước khi ghi. EF tiếp tục dùng giá trị gốc trong điều kiện UPDATE/DELETE để chặn thay đổi xảy ra sau lần đối chiếu. Tồn kho không nằm trong token thông tin biến thể; sửa giá/trạng thái không ghi lại tồn kho.

## Ca tích hợp cần SQL Server thử nghiệm

- Tạo hai bản sửa của cùng thương hiệu, danh mục, sản phẩm, biến thể hoặc nhà cung cấp; lưu bản thứ nhất, sau đó lưu bản cũ: bản cũ phải bị từ chối, dữ liệu bản mới còn nguyên.
- Ngừng nhà cung cấp ở máy B, sửa số điện thoại bằng bản cũ ở máy A: không được tự bật lại trạng thái.
- Hai máy cùng thêm tên nhà cung cấp giống nhau: tối đa một bản ghi; trường hợp deadlock có thể yêu cầu thử lại.
- Đổi RAM/dung lượng/màu của biến thể còn tồn hoặc có phiếu nhập/hóa đơn/thiết bị: bị từ chối. Sửa giá hoặc trạng thái vẫn được phép và không đổi tồn.
- Đồng thời xác nhận nhập và sửa cấu hình: sau commit, cấu hình có giao dịch không được đổi; lỗi giữa transaction phải rollback toàn bộ.
- Ngừng thương hiệu/danh mục, mở lại trang sản phẩm: vẫn thấy sản phẩm và tồn; thêm mới không được chọn các danh mục đã ngừng.
- Chạy script index hai lần; trên CSDL có tên trùng, kiểm tra script báo danh sách và rollback mà không mất dữ liệu.
