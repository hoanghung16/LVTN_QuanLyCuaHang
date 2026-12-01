# Quản lý khuyến mãi

- Mở từ menu **Khuyến mãi**. Ban đầu chỉ hiện danh sách; chọn một dòng để mở thông tin bên phải. Nút × đóng thông tin.
- **Thêm khuyến mãi** mở form riêng. Mã KM sinh từ ID sau khi lưu. **Sửa** tạo bản nháp độc lập, **Hủy** khôi phục thông tin đã lưu.
- Tìm theo mã/tên không phân biệt dấu; lọc trạng thái và phân trang 5 chương trình/trang.
- Chọn loại giảm phần trăm hoặc số tiền. Nhập `500.000` cho 500 nghìn đồng hoặc `10,5` cho 10,5%. Giá trị phải dương; phần trăm tối đa 100; tối đa 2 chữ số thập phân.
- Chọn **Ưu đãi đặc biệt (HSSV, ...)** để nhập một loại riêng như HSSV, Khách thân thiết hoặc Giáo viên. Nhập tên loại (tối đa 60 ký tự), chọn cách tính %/số tiền và nhập điều kiện ở Mô tả. Loại này chỉ được người bán chọn trong khung hóa đơn, không tự áp dụng như khuyến mãi thường. Chương trình HSSV đã tạo trước đây cần được mở Sửa và chuyển sang loại đặc biệt.
- Ngày kết thúc không trước ngày bắt đầu. Hiệu lực bao gồm cả ngày bắt đầu và kết thúc, được tính từ ngày của máy chạy ứng dụng.
- Tìm và chọn sản phẩm rồi bấm **Thêm sản phẩm**. Bấm **Bỏ** để gỡ khỏi bản nháp; cần lưu để cập nhật CSDL. Chỉ thêm sản phẩm đang kinh doanh; có thể giữ/gỡ sản phẩm cũ đã ngừng.
- **Áp dụng cho tất cả sản phẩm đang kinh doanh** bao gồm cả sản phẩm được thêm mới sau này. Khi chọn, danh sách hiện các sản phẩm đang kinh doanh và khóa thêm/bỏ riêng. Bỏ chọn giữ danh sách hiện tại để chỉnh sửa từng sản phẩm. Lưu chương trình để cập nhật phạm vi.
- Ô chọn sản phẩm cập nhật ngay khi đổi chương trình, thêm/bỏ hoặc tìm kiếm; không đưa sản phẩm đã áp dụng vào lựa chọn. Nút Thêm nhận trực tiếp đối tượng từ ô chọn của form và báo kết quả ngay dưới nút.
- Một sản phẩm được tham gia nhiều chương trình cùng thời gian. Người bán chọn các chương trình đủ điều kiện để cộng dồn; ưu đãi HSSV không tự động áp dụng cho mọi khách.
- **Điều chỉnh thời hạn** thay đổi hai ngày trên bản sao của chương trình hiện tại.
- Chỉ xóa chương trình không còn dòng `CT_KHUYEN_MAI`. Có hộp xác nhận; Repository kiểm tra lại liên kết trước khi xóa. Hóa đơn chỉ lưu tổng tiền giảm, không lưu liên kết chương trình, nên không có lịch sử doanh số theo từng ưu đãi.
- So sánh bản gốc gồm thông tin chương trình và danh sách sản phẩm để phát hiện sửa/xóa từ máy khác. Cộng dồn sử dụng cấu trúc CSDL 18 bảng hiện có, không thêm bảng/cột.
- `PromotionAudienceCodec` lưu nhãn loại đặc biệt có phiên bản trong trường `ghi_chu` hiện có, tách nhãn khỏi ghi chú khi đọc để người dùng không thấy mã lưu trữ. `loai_km` vẫn chỉ chứa `PHAN_TRAM`/`SO_TIEN`, giữ nguyên ràng buộc SQL. Validation kiểm tra tổng độ dài nhãn và ghi chú không vượt 500 ký tự. Ghi chú thường cũ được giữ nguyên; không suy đoán loại từ tên chương trình.
- Phạm vi tất cả cũng được lưu có phiên bản trong `ghi_chu`, kết hợp được với loại đặc biệt. Khi lưu, Repository xác định lại sản phẩm đang kinh doanh từ CSDL và đồng bộ `CT_KHUYEN_MAI`. Khi bán, phạm vi tất cả được kiểm tra trực tiếp trên chương trình, không phụ thuộc việc sản phẩm mới đã có dòng liên kết hay chưa. Không thêm bảng/cột; ghi chú vẫn được kiểm tra giới hạn 500 ký tự.

## Các phần mã nguồn

| Thư mục | Tệp / vai trò |
|---|---|
| Items | PromotionItem.cs: dữ liệu danh sách, bản nháp, sản phẩm áp dụng |
| Validation | PromotionValidation.cs: quy tắc theo từng trường và khi lưu |
| Data/Repositories | PromotionRepository.cs: tải, lưu và xóa qua EF Core |
| ViewModels | PromotionManagementViewModel.cs: lựa chọn, lọc, phân trang và các lệnh |
| Views/Promotions | Trang danh sách và PromotionEditor dùng chung cho thêm/sửa |
| Views/Promotions/Dialogs | Form thêm, hộp điều chỉnh thời hạn, thông báo/xác nhận |
| Resources/Styles | PromotionControls.xaml: kế thừa style và validation hiện có |
| Views/Shell | Layout.xaml(.cs): menu và điều hướng |

## Kiểm tra

`verification/PromotionSmoke` chạy WPF bằng repository giả lập: chọn dòng, bản nháp, validation, thêm/bỏ sản phẩm, tạo/sửa/xóa, modal, tìm kiếm, phân trang và lỗi binding. Không ghi CSDL thật. Cần kiểm tra bổ sung đọc/ghi và xung đột đồng thời trên SQL Server đã cấu hình trước khi sử dụng chính thức.
