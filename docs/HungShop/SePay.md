# Đối chiếu chuyển khoản trong HungShop

## Bật trên máy bán hàng

1. Liên kết tài khoản nhận tiền với SePay. Trong chế độ Live, vào **Cấu hình Công ty → API Access** và [tạo API Token](https://developer.sepay.vn/vi/sepay-api/v2/tao-api-token). Ứng dụng chỉ gọi API đọc danh sách tài khoản và giao dịch.
2. Đăng nhập HungShop bằng tài khoản quản lý. Trong **Cài đặt → Tài khoản nhận VietQR**, chọn ngân hàng, nhập số tài khoản và tên chủ tài khoản.
3. Chọn **Tự đối chiếu chuyển khoản qua SePay**, nhập token trực tiếp vào ô **API Token Live** rồi bấm **Kiểm tra SePay** ngay dưới ô token. Nút này chỉ kiểm tra, chưa lưu thay đổi. Nút **Kiểm tra kết nối** trong khung cơ sở dữ liệu chỉ dành cho SQL Server.
4. Khi kiểm tra thành công, bấm **Lưu cài đặt**. HungShop đối chiếu số tài khoản, BIN và trạng thái kết nối với [danh sách tài khoản SePay](https://developer.sepay.vn/vi/sepay-api/v2/tai-khoan-ngan-hang/danh-sach). Nếu kiểm tra thất bại, cấu hình đã lưu vẫn giữ nguyên.

Khi có lỗi, đọc thông báo ngay dưới nút kiểm tra. Với HTTP 401, kiểm tra token Live. Với HTTP 403, kiểm tra quyền API và địa chỉ IP được phép. Nếu token hợp lệ nhưng tài khoản không khớp, kiểm tra liên kết ngân hàng và giữ nguyên các số 0 ở đầu số tài khoản. Với lỗi định dạng JSON, chỉ cần cung cấp dòng lỗi và tên trường để hỗ trợ kỹ thuật.

Token được mã hóa bằng Windows DPAPI cho người dùng Windows hiện tại. Khi đổi máy hoặc đổi tài khoản Windows, hãy cấu hình lại. Bỏ chọn và lưu để xóa token trong HungShop. Muốn thu hồi token đã cấp, thực hiện trên SePay. Không gửi token trong tin nhắn hoặc đưa vào mã nguồn.

## Nhận tiền

1. Mở **Bán hàng → Thanh toán → Chuyển khoản (QR)**. Mỗi khoản có mã riêng, ví dụ `HS123X0123456789AB` cho hóa đơn số 123. Yêu cầu khách giữ nguyên nội dung và số tiền trên QR.
2. Để trống ô mã ngân hàng. Nếu tiền về khi hộp thoại còn mở, HungShop điền mã ngân hàng và đánh dấu đã nhận. Bấm **Lưu thanh toán** để hoàn tất. Với trả góp, người bán vẫn phải xác nhận công ty tài chính đã duyệt.
3. Nếu khách đã quét QR và tiền chưa về, có thể bấm **Lưu thanh toán** để lưu chờ. HungShop tiếp tục kiểm tra các khoản chờ khi trang **Bán hàng** đang mở. Đóng hộp thoại bằng **Quay lại** chỉ giữ nháp và không tạo khoản chờ.

### Mở lại mã QR

- Nếu vừa bấm **Quay lại** hoặc Esc, bấm **Thanh toán** trên cùng bản nháp hoặc **Thu bù phần thiếu** trên cùng hóa đơn. Khi hóa đơn và cài đặt vẫn giữ nguyên, ứng dụng mở lại lần nhập gần nhất trong phiên bán hàng. Muốn giữ mã khi thoát ứng dụng, hãy lưu khoản chờ.
- Với hóa đơn đã lưu, bấm **Xem lại mã QR** trên màn hình lập hóa đơn. Cũng có thể vào **Lịch sử hóa đơn**, nhấp đúp hóa đơn **Chờ thanh toán** rồi bấm **Xem lại QR** ở đúng dòng chuyển khoản. Khi có nhiều khoản, chọn theo số tiền và mã đối chiếu.
- Mở lại mã không tạo khoản thu. Nếu khách đã chuyển, kiểm tra tiền về trước khi yêu cầu chuyển lại. Khi nhận được tiền qua SePay, ứng dụng đóng mã và cập nhật hóa đơn.
- Tài khoản nhận phải khớp với tài khoản lúc tạo mã. Với khoản cũ thiếu thông tin QR gốc, hãy đối chiếu thủ công.

### Tự động đối chiếu

Sau mỗi lần kiểm tra, ứng dụng đợi 5 giây. Ưu tiên QR đang mở, sau đó lần lượt kiểm tra từng khoản chờ trong lịch sử đã tải. Rời trang hoặc thoát ứng dụng sẽ tạm dừng. Khi mở lại trang, các khoản đã lưu được kiểm tra tiếp. Bấm **Tải lại** để lấy hóa đơn mới từ máy khác.

HungShop tra [giao dịch SePay API v2](https://developer.sepay.vn/vi/sepay-api/v2/giao-dich/danh-sach) theo mã riêng và tài khoản. Chỉ khi có đúng một giao dịch tiền vào khớp mã, số tài khoản, ID tài khoản và số tiền, ứng dụng mới sử dụng số tham chiếu ngân hàng và giờ báo có. SQL Server kiểm tra mã trùng và phiên bản hóa đơn trước khi ghi. Hóa đơn chuyển khoản chỉ được giao khi thu đủ.

**Khi cần kiểm tra thủ công**, mở **Lịch sử hóa đơn → Chi tiết**, kiểm tra giao dịch thực tế trên tài khoản nhận, bấm **Đã nhận** và nhập mã ngân hàng. Áp dụng cho các khoản cũ chưa có mã SePay, nội dung bị sửa, khoản nhập mã riêng, nhiều giao dịch cùng mã hoặc khi mất kết nối. Nếu thiếu tiền, giữ chờ để xử lý. Không xác nhận đủ chỉ dựa trên ảnh chụp chuyển khoản.

## Kiểm thử không chuyển tiền

Chạy `dotnet run --project tests/PaymentSmoke -- --sepay` trên Windows từ thư mục chứa solution để thử với phản hồi HTTP giả lập và giải mã QR trên giao diện. Bộ thử không cần token và không gọi SePay. Để kiểm tra ghi tiền và xuất kho, dùng [quy trình LocalDB riêng](../../README.md#kiểm-thử) theo thứ tự Prepare, Plan18Smoke, PaymentSmoke. Môi trường bán hàng chỉ dùng API Live.
