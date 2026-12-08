# Dữ liệu mẫu đầy đủ

Mở `05_Seed_Demo_Full.sql` bằng SSMS, kết nối đúng SQL Server đang dùng trong ứng dụng và bấm Execute để chạy toàn bộ file. Database `QuanLyCuaHangDienThoai` phải có sẵn 18 bảng theo schema dự án. Không cần chạy script seed cũ trước.

Script tạo 6 sản phẩm và biến thể, 1 thương hiệu, 1 danh mục, 1 nhà cung cấp, 10 khách hàng, 8 phiếu nhập, 62 hóa đơn, 60 seri, 5 phiếu bảo hành và 3 chương trình khuyến mãi. Thông số màu/RAM/dung lượng được dùng lại nếu đã có. Không tạo bản ghi ảnh vì không có file ảnh tương ứng.

- 60 hóa đơn đã xác nhận và thanh toán trong 90 ngày gần nhất; 1 nháp và 1 hủy.
- 6 phiếu nhập đã xác nhận, có cả đã/chưa thanh toán; 1 nháp và 1 hủy. Phiếu nhập xác nhận cách ngày seed 95 ngày: chọn khoảng báo cáo ít nhất 100 ngày để thấy chi phí nhập.
- Tồn mẫu: 5 biến thể còn 20 máy, 1 biến thể còn 2 máy. Tổng nhập 162, bán 60, còn 102. Máy đang bảo hành không cộng lại tồn bán.
- Đủ 5 trạng thái bảo hành; tra seri `SEED-V1-0001` đến `SEED-V1-0060` để xem hóa đơn liên kết.
- Khuyến mãi đang diễn ra, sắp diễn ra và đã kết thúc. Các khoản giảm trong hóa đơn là dữ liệu lịch sử, không áp dụng lại khuyến mãi hiện tại.

Bộ mẫu dùng tiền tố `[SEED-V1]` và `SEED-V1-`. Không thay đổi dữ liệu cũ, không cố định mã IDENTITY. Toàn bộ thao tác nằm trong một transaction; lỗi sẽ rollback. Chạy lại sẽ bỏ qua nếu đã có sản phẩm của bộ mẫu, kể cả khi bạn đã sửa dữ liệu mẫu trong ứng dụng. Không xóa riêng từng phần bộ mẫu rồi chạy lại để bổ sung.

Sau khi chạy, mở lại ứng dụng hoặc tải lại dữ liệu. Giá và thông tin liên hệ chỉ dùng trình diễn. Ngày mẫu tính theo ngày của SQL Server lúc chạy. Nên đóng ứng dụng trong lúc seed.

Script chưa được chạy thử trên SQL Server trong môi trường tạo file vì kết nối tới server cấu hình không thành công.
