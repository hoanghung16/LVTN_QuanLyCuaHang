# HungShop · Đăng nhập và vận hành cửa hàng

Xem [cách cài trên laptop](../../README.md) và [cách bật SePay](SePay.md).

## Đăng nhập lần đầu

1. Khi cài mới, chạy [01_TaoCSDL.sql](../../database/01_TaoCSDL.sql). Nếu cần dữ liệu minh họa, chạy tiếp [02_SeedDuLieu.sql](../../database/02_SeedDuLieu.sql). Dùng cùng một máy chủ SQL Server cho cả hai tệp và ứng dụng.
2. Trước khi giao máy cho nhân viên, mở ứng dụng bằng kết nối SQL thuộc nhóm `db_owner`. Tại **Tạo tài khoản quản lý**, nhập họ tên, tên đăng nhập không có khoảng trắng và mật khẩu tùy chọn. Mật khẩu không được để trống hoặc chỉ gồm khoảng trắng. Nhập lại chính xác mật khẩu rồi bấm **Tạo tài khoản**. Mỗi CSDL chỉ cho khởi tạo khi chưa có tài khoản nào.
3. Nhập lại mật khẩu để đăng nhập. Quản lý vào **Trang tổng quan**, sử dụng toàn bộ màn hình. Chọn **Quản lý tài khoản → Thêm nhân viên** để tạo tài khoản có chức vụ `NHAN_VIEN`.
4. Chọn **Đăng xuất** để đổi người dùng. Nhân viên vào thẳng **Bán hàng**, có thể chuyển sang **Khách hàng** và **Bảo hành**. Tên và chức vụ hiển thị trên thanh tiêu đề.

Khi tạo tài khoản hoặc đăng nhập, bấm biểu tượng con mắt bên phải từng ô để hiện hoặc ẩn mật khẩu. Ứng dụng tự ẩn mật khẩu khi bạn chuyển sang cửa sổ khác hoặc gửi biểu mẫu.

Ứng dụng báo lỗi dưới từng ô khi nhập hoặc rời ô. Họ và tên tối đa 100 ký tự. Tên đăng nhập tối đa 50 ký tự, không chứa khoảng trắng ở giữa. Mật khẩu nhập lại phải khớp chính xác. Sửa xong các lỗi để bật nút **Đăng nhập** hoặc **Tạo tài khoản**.

Khi thêm nhân viên, ứng dụng kiểm tra tên đăng nhập sau khi bạn ngừng gõ. Tên của tài khoản đã khóa vẫn được giữ. Nếu chưa tra cứu được, ứng dụng sẽ kiểm tra khi lưu. Ở màn hình đăng nhập, ứng dụng chỉ xác thực với CSDL khi bạn gửi biểu mẫu.

Tên đăng nhập không phân biệt hoa thường. Mật khẩu phân biệt hoa thường và giữ nguyên khoảng trắng. Ứng dụng lưu giá trị băm PBKDF2-HMAC-SHA256 với 600.000 vòng và salt ngẫu nhiên riêng cho mỗi tài khoản. Khi `trang_thai = 0`, tài khoản không thể đăng nhập. Thay đổi chức vụ có hiệu lực ở lần đăng nhập tiếp theo.

Phân quyền màn hình áp dụng trong ứng dụng WPF. Quyền kết nối trực tiếp SQL Server do quản trị viên CSDL cấp riêng. Không cấp quyền chủ CSDL cho người dùng tại quầy. Khi đổi CSDL trong Cài đặt, đóng và mở lại ứng dụng để xác thực trên CSDL mới.

Để kiểm tra trên LocalDB riêng, chạy `tests/Plan18Smoke/Prepare.ps1 -instance HSApp22_LoginTest` với tên phiên mới, rồi chạy `dotnet run --project tests/Plan18Smoke -- HSApp22_LoginTest --auth`. Tài khoản thử được tạo trong giao dịch tự hoàn tác. Chạy `dotnet run --project tests/FeedbackSmoke` để kiểm tra các màn hình và quyền điều hướng.

## Đổi mật khẩu cá nhân

Quản lý và nhân viên chọn **Đổi mật khẩu** ngay trên **Đăng xuất** ở cuối thanh bên. Kiểm tra họ tên và chức vụ, nhập mật khẩu hiện tại, mật khẩu mới và xác nhận mật khẩu mới. Mỗi ô có nút con mắt riêng. Chuyển sang cửa sổ khác hoặc gửi biểu mẫu sẽ ẩn cả ba ô.

Mật khẩu mới phải khác mật khẩu hiện tại, không để trống hoặc chỉ gồm khoảng trắng. Ô xác nhận phải khớp chính xác. Ứng dụng báo lỗi ngay khi nhập và kiểm tra mật khẩu hiện tại với CSDL khi bấm **Đổi mật khẩu**. Nếu nhập sai mật khẩu hiện tại, chỉ cần nhập lại ô này. Đổi thành công sẽ giữ phiên đang làm việc. Dùng mật khẩu mới cho lần đăng nhập tiếp theo.

## Quản lý tài khoản

Mở **Quản lý tài khoản** ở cuối thanh bên. Chỉ quản lý xem được danh sách nhân viên. Tìm theo mã, họ tên hoặc tên đăng nhập và lọc theo trạng thái. Mỗi dòng có các thao tác sau.

- **Sửa** kiểm tra họ tên và tên đăng nhập ngay khi nhập. Có thể giữ tên đăng nhập hiện tại. Khi đổi tên, nút **Lưu thay đổi** tạm khóa trong lúc kiểm tra trùng với các tài khoản khác, kể cả tài khoản đã khóa.
- **Đặt lại mật khẩu** kiểm tra cả hai ô khi nhập, kể cả khi bật hiển thị mật khẩu. Nút xác nhận chỉ bật khi mật khẩu có ký tự khác khoảng trắng và hai ô khớp chính xác. Thao tác này giữ nguyên trạng thái khóa và không hiển thị mật khẩu cũ.
- **Khóa** hoặc **Mở khóa** cần xác nhận. Tài khoản bị khóa không thể đăng nhập, ghi hóa đơn hay đối soát thanh toán. Thao tác này không tự đóng phiên đã mở ở máy khác.

## Người bán trên hóa đơn

Khi lưu nháp lần đầu, ứng dụng ghi người lập. Khi xác nhận thanh toán, ứng dụng lưu mã tài khoản đang thao tác vào `HOA_DON.ma_tk_ban` và họ tên tại thời điểm đó vào `ten_nguoi_ban`, kể cả với khoản chuyển đang chờ xác nhận. Việc đổi họ tên, khóa tài khoản hoặc đối soát sau này không thay đổi tên đã ghi.

Vào **Bán hàng → Lịch sử hóa đơn** để tìm theo tên người bán. Tên cũng xuất hiện trong chi tiết hóa đơn ở Bán hàng và Khách hàng, cùng bản in. Hóa đơn cũ chưa có thông tin hiển thị **Chưa ghi nhận**.

## Cấu hình VietQR

Trên từng máy, mở **Cài đặt → Tài khoản nhận VietQR**, chọn ngân hàng, nhập số tài khoản và tên chủ tài khoản rồi bấm **Lưu cài đặt**. Giữ nguyên số 0 ở đầu. Ở lần thiết lập đầu tiên, điền cả tên, điện thoại và địa chỉ cửa hàng. Hãy quét thử và đối chiếu người nhận trên ứng dụng ngân hàng trước khi sử dụng. Tên chủ tài khoản nhập tại quầy chỉ để hiển thị.

HungShop tạo mã trên máy từ mã BIN, số tài khoản, số tiền nguyên đồng và mã hóa đơn. Ứng dụng không dùng ảnh QR tĩnh đã lưu trước đây. Chọn **Không dùng VietQR** để tắt và xóa thông tin người nhận khi lưu. Vẫn có thể ghi nhận chuyển khoản thủ công.

Để kiểm tra trên máy phát triển, chạy `dotnet run --project tests/PaymentSmoke -- --vietqr` từ thư mục giải pháp. Bộ thử dùng tài khoản mẫu, giải mã ảnh WPF và đối chiếu số tiền, tài khoản và mã hóa đơn mà không cần kết nối ngân hàng hay CSDL.

## Thao tác tại quầy

1. Vào **Quản lý đối tác → Công ty tài chính**. Tìm theo mã, tên hoặc liên hệ và lọc trạng thái. Nhấp đúp một dòng để xem chi tiết. Mở **…** để sửa, ngừng hợp tác, hợp tác lại hoặc xóa. Chỉ xóa được công ty chưa có giao dịch. Công ty ngừng hợp tác vẫn xuất hiện trong lịch sử.
2. Vào **Bán hàng → Xác nhận thanh toán**. Ứng dụng lưu nháp trước khi mở hộp thoại. Với tiền mặt, nhập số khách đưa để xem tiền thừa. Để chia khoản, nhập ít hơn số còn lại, bấm **Thêm khoản** rồi chọn phương thức tiếp theo. Xác nhận một lần để lưu cả danh sách.
3. Chọn **Chuyển khoản (QR)**. VietQR cập nhật theo số tiền của khoản đang nhập. Ví dụ hóa đơn 20 triệu đã tách 5 triệu tiền mặt thì VietQR hiển thị 15 triệu. Khách có thể quét mã hoặc nhập thông tin thủ công. Nếu tiền chưa về, để trống mã đối chiếu và chưa tích ô đã nhận rồi lưu chờ. Khi thấy tiền về, nhập mã giao dịch thực tế của ngân hàng và tích xác nhận. Mỗi mã ngân hàng chỉ dùng một lần.
4. Với **Trả góp**, chọn công ty và nhập số tiền trả trước. Chọn **Cách trả trước → Chuyển khoản (QR)** để tạo mã cho đúng khoản này. Nếu khách trả trước 6 triệu trên hóa đơn 20 triệu, QR ghi 6 triệu. Nhập mã giao dịch ngân hàng và số tiền đối tác đã duyệt. Chỉ xác nhận khi đã nhận đủ tiền trả trước và đối tác đã duyệt đủ phần còn lại. Khoản tài trợ 14 triệu được ghi chờ đối tác. Khi trả trước 0 đồng, ứng dụng không tạo mã hoặc dòng thu trả trước.
5. Mở **Bán hàng → Lịch sử hóa đơn**, lọc **Chờ thanh toán** hoặc **Chờ đối tác**, mở chi tiết và bấm **Đã nhận** đúng dòng. Nhập mã thực tế nếu là chuyển khoản. Nếu giao dịch ngân hàng thất bại hoặc hủy, có thể **Thu bù phần thiếu**. VietQR dùng mã hóa đơn ban đầu và số tiền cần thu bù. Khi toàn bộ giao dịch đã hủy hoặc thất bại và chưa thu tiền, có thể hủy hóa đơn để trả sê-ri.
6. **Báo cáo → Thanh toán** tổng hợp giao dịch thành công theo ngày nhận. Bộ lọc hàng hóa lấy toàn bộ khoản thu của hóa đơn có hàng phù hợp. Đối chiếu với doanh thu theo ngày xác nhận bán và các khoản đang chờ. Dữ liệu cũ thiếu mã giao dịch hoặc cách trả trước được ghi chú riêng.

## Vận hành tại quầy

**Từ Quản lý đối tác** — Chọn **Nhà cung cấp**, chọn nhà cung cấp cần trả tiền rồi bấm **Đến xác nhận thanh toán** ở dòng phiếu chưa thanh toán hoặc trong **Xem phiếu**. Ứng dụng chuyển đến **Nhập hàng** và mở hộp xác nhận của đúng phiếu. Bấm **Hủy** để xem lại chi tiết mà vẫn giữ nguyên trạng thái thanh toán.

**Thanh toán phiếu nhập** — Trong **Nhập hàng → Lịch sử nhập hàng**, chọn **Xác nhận đã thanh toán** ở cột **Thanh toán** hoặc trong **Xem phiếu**. Kiểm tra mã phiếu, nhà cung cấp và tổng tiền, rồi xác nhận. Thao tác này chỉ ghi nhận đã trả đủ tiền cho nhà cung cấp. Phiếu nháp vẫn cần **Xác nhận nhập** để tăng tồn kho. Nếu ghi nhận nhầm, chọn **Mở phiếu → Đánh dấu chưa thanh toán**.

- **Thông báo kết quả** — Sau khi ghi, màn hình hiển thị kết quả thao tác. Thông báo xanh trên thanh tiêu đề tự ẩn sau 5 giây hoặc khi tiếp tục thao tác. Khi in ra giấy, thông báo chỉ xác nhận ứng dụng đã gửi lệnh in.
- **Lưu hóa đơn PDF** — Chọn **Microsoft Print to PDF**. Tại màn hình bán hàng, lịch sử hóa đơn và hồ sơ khách hàng, tên tệp mặc định là mã hóa đơn kèm đuôi `.pdf`. Bản mẫu dùng `HoaDon-Mau.pdf`. Có thể đổi tên, chọn thư mục hoặc hủy lưu. Ứng dụng báo đã lưu sau khi tạo tệp thành công.
- **Đếm mã khi nhập hàng** — Số mã cần nhập cập nhật ngay theo ô **Số lượng**. Dấu gạch ngang cho biết số lượng đang trống hoặc chưa hợp lệ. Nút **Cập nhật dòng** áp dụng số lượng và đơn giá vào bảng.
- **Hóa đơn** — Bấm **Hóa đơn mới** chỉ mở mẫu chưa lưu. Lưu nháp cấp mã hóa đơn và chưa trừ tồn. Khi thanh toán, ứng dụng lưu nháp trước khi hỏi xác nhận. Kiểm tra mã hóa đơn và số tiền trong thông báo sau khi thanh toán.
- **Xóa sản phẩm** — Nếu chỉ có liên kết khuyến mãi, bấm **Xóa sản phẩm** và xác nhận để gỡ sản phẩm khỏi các chương trình cùng lúc với việc xóa. Chương trình và các sản phẩm khác được giữ nguyên. Nếu còn tồn, thiết bị, phiếu nhập hoặc hóa đơn liên quan, có thể chọn **Ngừng kinh doanh** để giữ lịch sử.
- **Quản lý sản phẩm** — Mọi danh mục đều có hai lựa chọn độc lập. Giữ **Không có biến thể** để tạo một mã hàng chung và nhập giá bán. Bỏ chọn để khai báo cấu hình hoặc chọn **Tạo biến thể sau**. Với sản phẩm cũ chưa có mã hàng, chọn **Sửa sản phẩm → Biến thể → Thiết lập giá bán**.
- **Quản lý theo sê-ri** — Bật ở màn hình thêm hoặc sửa sản phẩm nếu cần quét từng chiếc, áp dụng cho mọi biến thể. Mặc định sản phẩm mới quản lý theo số lượng. Chỉ đổi khi hết tồn, không có thiết bị thất lạc, phiếu nhập nháp, hóa đơn nháp hoặc hóa đơn chờ thanh toán. Đổi tên hoặc chuyển danh mục giữ nguyên lựa chọn.
- **Nhập hàng** — Với sản phẩm quản lý theo sê-ri, nhập mỗi thiết bị một dòng, ví dụ `SN-001`. Mỗi sê-ri mới dài 1–12 ký tự, có ít nhất một chữ hoặc số, không chứa khoảng trắng ở giữa, ký tự điều khiển hay ký tự định dạng ẩn. Hệ thống bỏ khoảng trắng hai đầu, chuyển chữ thành chữ hoa và giữ số 0 đầu. Ô nhập báo dòng sai hoặc trùng ngay khi nhập. Khi xác nhận, số mã phải bằng số lượng và không được trùng giữa các dòng hàng hoặc với thiết bị đã ghi nhận. Có thể lưu nháp trước khi đủ mã. Mã quét chỉ giữ trong phiên nhập. Đóng phiên rồi mở lại nháp phải quét lại. Khi xác nhận, thiết bị được gắn với chi tiết nhập và tồn tăng một lần. Phụ kiện thông thường chỉ ghi số lượng.
- **Nhập hàng → Kiểm kê** — Chọn biến thể, quét các máy có mặt rồi bấm **Đối chiếu danh sách**. Nếu thực tế không còn máy nào, để trống và xác nhận số đếm bằng 0. Đối chiếu không thay đổi tồn. **Ghi mã tồn cũ** chỉ bổ sung các mã ngoài danh sách cho máy đã tính vào tồn, trong giới hạn số lượng thiếu mã. Kiểm tra tem trước khi ghi. Giới hạn 12 ký tự cũng áp dụng khi ghi mã tồn cũ. Khi số mã đã khớp số tồn, có thể mở **Xem … mã chưa quét để báo mất**. Cửa sổ mới chỉ liệt kê các mã chưa quét còn trong kho của đúng biến thể. Không có mã nào được chọn sẵn.
- **Nhập hàng → Báo mất** — Chọn biến thể và chọn **Báo mất** để giảm tồn hoặc **Tìm lại** để tăng tồn. Tìm theo sê-ri, đánh dấu từng thiết bị đã xác minh, xem lại toàn bộ danh sách bên phải và số tồn dự kiến rồi xác nhận. Đổi biến thể, đổi thao tác hoặc tải lại sẽ bỏ các dấu chọn. Không thể chọn máy đang được hóa đơn giữ. Hai cửa sổ chỉ áp dụng với thiết bị quản lý theo mã. Không lưu lịch sử từng lần kiểm kê.
- **Bán hàng** — Chọn khách trước khi lưu. Khi thêm nhanh, nếu chỉ trùng tên, xem các gợi ý và chọn đúng hồ sơ hoặc bấm **Tạo khách mới** cho người khác. Khi trùng số, thông báo **Đây là khách hàng cũ** hiện kèm mã, tên và số điện thoại. Bấm **Dùng khách này** hoặc **Nhập lại**. Số điện thoại có thể để trống. Dùng sê-ri đã nhập kho để bán. Các sê-ri cũ dài hơn 12 ký tự, kể cả IMEI, vẫn dùng nguyên vẹn khi bán, kiểm kê, báo mất, tìm lại và tra cứu bảo hành. Ứng dụng từ chối mã chưa vào kho. Đóng xác nhận thanh toán giữ nháp và các mã đã gắn. Hủy nháp để trả mã.
- **Khi mạng gián đoạn** — Nếu mất phản hồi lúc xác nhận giao dịch, ứng dụng tra cứu mã phiếu hoặc hóa đơn đã cấp. Khi chưa đọc được, thao tác ghi bị khóa. Bấm **Kiểm tra kết quả** sau khi khôi phục kết nối. Nếu đã đóng ứng dụng, tra lịch sử trước khi tạo phiếu khác. Kiểm kê yêu cầu tải lại trạng thái trước khi điều chỉnh tiếp.
- **Bảo hành** — Tra sê-ri để xem máy, khách, hóa đơn và kỳ hạn. Với sản phẩm không có sê-ri, hóa đơn có thể ghi thời hạn bảo hành nhưng chưa thể lập phiếu bảo hành theo hóa đơn. Có phiếu mở thì xử lý phiếu hiện tại. Tiếp nhận theo ngày máy chủ, bao gồm ngày cuối kỳ. Máy tiếp nhận hợp lệ vẫn trả được sau khi hết hạn.
- **Doanh thu** — Tổng quan và báo cáo dùng thời điểm xác nhận bán, kể cả hóa đơn trả góp đủ điều kiện giao máy đang chờ tiền. Hóa đơn cũ thiếu thời điểm này dùng ngày lập. Giữ nguyên ngày lập gốc.

## Cách tìm mã nguồn

Các đường dẫn dưới đây tính từ thư mục dự án WPF. Giữ namespace cũ để duy trì liên kết XAML. Các tệp cùng tên lớp được ghép khi biên dịch.

Hàm nghiệp vụ dùng tiếng Việt không dấu theo PascalCase, viết hoa chữ đầu mỗi từ, ví dụ `KiemTraHoaDon` và `CapNhatVietQR`. Hàm bất đồng bộ dùng hậu tố `Async`. Với `[RelayCommand]`, hàm `ThanhToanAsync` tạo lệnh `ThanhToanCommand` cho XAML. Các hàm ghi đè và hàm do thư viện quy định giữ tên tương ứng.

| Vị trí | Nội dung |
|---|---|
| `ViewModels/Sales` | Giỏ và quét mã ở `Cart`, khách ở `Customers`, ưu đãi ở `Promotions`, ghi hóa đơn ở `Invoices`, tra cứu ở `History` |
| `ViewModels/Purchases` | Dòng và mã ở `Lines`, chọn sản phẩm ở `Picker`, nhà cung cấp ở `Suppliers`, ghi phiếu ở `Receipts`, tra cứu ở `History` |
| `ViewModels/Products` | Biểu mẫu ở `Editor`, lọc ở `Filters`, cấu hình ở `Specifications`, biến thể ở `Variants`, ảnh ở `Images` |
| `ViewModels/Customers/CustomerPhoneLookup.cs` | Tra số dùng chung, chờ 500 ms và bỏ qua kết quả cũ |
| `Validation/DeviceCodes.cs` | Phân loại, kiểm tra mã và phát hiện trùng trong lô |
| `Data/Repositories` | Đọc, kiểm tra lại và ghi dữ liệu trong giao dịch. `StockCheckRepository.cs` quản lý kiểm kê |
| `Views/Purchases/Dialogs/StockCheckWindow.xaml` | Cửa sổ kiểm kê |
| `Views/Purchases/Dialogs/StockLossWindow.xaml` | Cửa sổ báo mất và tìm lại thiết bị |
| `Views/Common/Converters/PurchaseConverters.cs` | Bộ chuyển đổi dữ liệu cho XAML nhập hàng |
| `Views/Shell` | Điều hướng, giữ phiên và hỏi trước khi đóng biểu mẫu có thay đổi |
