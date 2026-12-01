# Module bán hàng

## Cấu trúc

| Tệp | Vai trò |
|---|---|
| `SaleManagementView.xaml` | Hai cột lập hóa đơn và tab lịch sử |
| `SaleManagementView.xaml.cs` | Focus máy quét, phím Enter/Escape, in bằng WPF |
| `Dialogs/SaleFeedbackDialog.*` | Xác nhận thanh toán, hủy nháp, bỏ thay đổi |
| `Dialogs/InvoiceDetailsDialog.*` | Chi tiết hàng, sê-ri và in lại |
| `../../ViewModels/SaleManagementViewModel.cs` | Điều phối chọn hàng, quét sê-ri, giỏ hàng, khách, lưu và mở hóa đơn |
| `../../Items/SaleItem.cs` | Biến thể, dòng bán, hóa đơn và lựa chọn khách hàng |
| `../../Items/SalePromotionItem.cs` | Chương trình có thể chọn và lựa chọn tạm trong phiên bán |
| `../../Validation/SaleValidation.cs` | Quy tắc sê-ri, số lượng, tiền và tìm không dấu |
| `../../Validation/SalePromotionPricing.cs` | Cộng các mức giảm trên giá gốc và phân bổ giới hạn giảm |
| `../../Data/Repositories/SaleRepository.cs` | Đọc SQL Server, kiểm tra lại điều kiện và ghi giao dịch |
| `../../Resources/Styles/SaleControls.xaml` | Kiểu hiển thị riêng, kế thừa style chung |

Form thêm khách tái sử dụng `Views/Customers/Dialogs/AddCustomerForm`. Giữ nguyên CSDL 18 bảng, không cần chạy script cập nhật. Danh sách chương trình được giữ trong bộ nhớ khi đang bán; chỉ tổng tiền giảm được lưu vào `CT_HOA_DON.giam_gia` và các trường tổng tiền hiện có trên `HOA_DON`.

## Quy tắc nghiệp vụ

- Danh mục có tên chứa “điện thoại” hoặc “tai nghe”, không phân biệt dấu/chữ hoa, bắt buộc quản lý sê-ri. Quy tắc tập trung tại `SaleValidation.RequiresSerial`; nếu đổi tên danh mục sang tên khác cần cập nhật quy tắc tương ứng.
- Chọn biến thể trước, nhập/quét sê-ri rồi Enter. Máy quét dùng chế độ xuất như bàn phím và hậu tố Enter. Quét mã riêng của từng thiết bị, không dùng mã sản phẩm chung. Một bộ tai nghe sử dụng một sê-ri chính.
- Có thể nhập tay. Mã được bỏ khoảng trắng đầu/cuối và chuẩn hóa chữ hoa, tối đa 100 ký tự. Không mặc định tất cả sê-ri là IMEI 15 số.
- Số lượng hàng quản lý sê-ri bằng số mã hợp lệ. Hàng còn lại nhập số nguyên 1–1.000.000. Một dòng cho mỗi biến thể; thêm lại sẽ gộp số lượng và sê-ri. Nút Sửa đưa dòng về vùng nhập để thay đổi danh sách mã/số lượng.
- Chặn trùng mã trong vùng quét, trong giỏ, khác biến thể, thiết bị đã bán hoặc không ở trạng thái `TON_KHO`. Cho ghi nhận mã mới khi bán, không yêu cầu nhập sê-ri từ phiếu nhập.
- Lưu nháp không trừ tồn và không giữ số lượng tồn kho. Với schema hiện có, sê-ri lưu nháp được liên kết dòng hóa đơn để mở lại; không dùng cùng một sê-ri ở nháp khác. Xóa mã khỏi nháp rồi lưu, hoặc hủy nháp, sẽ giải phóng liên kết đó. Bản ghi nhận diện thiết bị vẫn được giữ.
- Khu vực thêm hàng không có phần chọn khuyến mãi. Chương trình thường còn hiệu lực tự áp dụng khi thêm sản phẩm. Khung hóa đơn có mục Ưu đãi đặc biệt để chọn HSSV hoặc loại khác; mặc định không chọn, chỉ hiện các chương trình áp dụng được cho hàng trong hóa đơn. Đánh dấu sẽ cập nhật ngay tiền của các dòng đủ điều kiện, không giảm cho hàng ngoài chương trình.
- Chương trình có phạm vi tất cả áp dụng cho mọi sản phẩm đang kinh doanh, kể cả sản phẩm mới chưa có dòng `CT_KHUYEN_MAI`. Điều kiện ngày hiệu lực và phân biệt ưu đãi thường/đặc biệt vẫn được giữ nguyên.
- Mọi phần trăm và số tiền cố định đều tính trên giá gốc của từng đơn vị. Làm tròn từng mức giảm đến đồng (nửa đồng làm tròn lên), cộng dồn và chặn tổng giảm ở giá bán. Phân bổ theo mã chương trình tăng dần khi chạm giới hạn để tổng giảm không vượt tiền hàng.
- Không lưu mã hoặc tên chương trình trên hóa đơn. Xem lịch sử/in lại chỉ hiển thị số tiền giảm đã lưu; không suy đoán chương trình từ số tiền. Các tên đang thấy ở phiên bán hiện tại chỉ là thông tin tạm trong bộ nhớ.
- Lưu nháp cập nhật các khuyến mãi thường và ưu đãi đặc biệt đã chọn. Ưu đãi đặc biệt hết hạn hoặc bị gỡ khỏi sản phẩm yêu cầu tải lại và chọn lại ở hóa đơn. Nút thanh toán luôn lưu nháp trước rồi hiển thị tổng tiền mới để xác nhận; bước cuối tiếp tục kiểm tra lại.
- Mở lại nháp có giảm giá: giữ nguyên số tiền đã lưu và khóa thanh toán đến khi chọn lại ưu đãi đặc biệt hoặc bấm Áp dụng lại khuyến mãi tại khung hóa đơn. Bỏ chọn ưu đãi đặc biệt vẫn giữ các khuyến mãi thường. Lưu nháp khi chưa rà soát vẫn giữ nguyên giá, số lượng và tiền giảm cũ; không âm thầm xóa ưu đãi.
- Fingerprint so sánh những dữ liệu thực sự lưu trong CSDL, không gồm tên/mã chương trình tạm. Sửa chương trình không làm thay đổi tiền của hóa đơn đã hoàn tất. Không hỗ trợ thống kê lịch sử theo từng chương trình với schema hiện tại.
- Chỉ hóa đơn `NHAP` được sửa/hủy. Hoàn tất dùng `DA_XAC_NHAN` và `da_thanh_toan = true`, thiết bị `DA_BAN`. Hủy nháp dùng `DA_HUY`, không cộng/trừ tồn.
- Giao dịch SQL Server mức Serializable, khóa hóa đơn và sê-ri, trừ tồn có điều kiện `so_luong_ton >= so_luong`. Fingerprint kiểm tra nháp đã bị sửa ở máy khác. Ghi dòng, liên kết thiết bị, cập nhật tồn và trạng thái cùng transaction.
- Mã hóa đơn được tạo trước bước xác nhận cuối. Hóa đơn đã hoàn tất không thể xác nhận lại. Nếu mất kết nối lúc lưu, tra cứu lịch sử trước khi thử lại vì kết quả commit có thể chưa xác định tại máy khách.
- In là thao tác sau khi bán thành công; lỗi máy in không thay đổi giao dịch. Hỗ trợ in lại từ hóa đơn hiện tại hoặc lịch sử. Bản in gồm sê-ri.
- Khách mặc định là khách lẻ. Thêm nhanh sử dụng validation khách hàng; số điện thoại đã có sẽ chọn hồ sơ tương ứng thay vì thêm trùng qua luồng này.
- Ô tìm khách cũ lọc theo tên không dấu, một phần số điện thoại hoặc mã KH, hiển thị tối đa 20 gợi ý từ danh sách đã tải. Chọn bằng chuột hoặc phím lên/xuống và Enter. Chữ đang tìm chưa được coi là hồ sơ khách; phải chọn kết quả hoặc chọn khách lẻ trước khi lưu hóa đơn.
- Trang bán được lưu trong Shell khi chuyển menu. Tải lại dữ liệu không xóa giỏ. Tạo mới/mở hóa đơn khác có xác nhận bỏ thay đổi chưa lưu.
- Không nhập/chỉnh ngày bảo hành hay trạng thái thiết bị thủ công tại màn hình bán hàng.

## Kiểm tra

`verification/SaleSmoke` chạy WPF thật với Repository giả lập, không ghi CSDL. Bao gồm quét nhiều mã, số lượng theo sê-ri, chống trùng/vượt tồn, tiền giảm từng đơn vị, sửa dòng, thêm khách, dialog xác nhận, bảo vệ nháp, khóa hóa đơn hoàn tất, lịch sử theo sê-ri, nội dung in và lỗi binding. Ảnh kiểm tra được render tại `D:/LuanVan/build-check/sale-smoke/`.

```powershell
dotnet run --project verification/SaleSmoke/SaleSmoke.csproj -p:TargetPlatformDisplayName=Windows
```

Có thể chạy binary với `--database-read` để kiểm tra đọc danh mục bán, khách, lịch sử và tra cứu sê-ri trên SQL Server cấu hình hiện tại; không ghi dữ liệu.

Cần kiểm thử ghi trên CSDL thử nghiệm trước khi dùng thực tế: mở/sửa nháp sau khi lưu, gỡ sê-ri, hủy nháp, xác nhận cùng hóa đơn từ hai máy, hai máy tranh tồn cuối, trùng sê-ri, khuyến mãi thay đổi, rollback khi lỗi và mất kết nối lúc commit. Kiểm tra giả lập không thay thế kiểm tra transaction SQL Server.
