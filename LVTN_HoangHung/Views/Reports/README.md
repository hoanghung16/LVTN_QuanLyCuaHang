# Chức năng báo cáo

## Nghiệp vụ

| Loại | Nguồn và điều kiện | Cách tính |
|---|---|---|
| Doanh thu | HOA_DON đã xác nhận, đã thanh toán, theo ngày lập | Tiền hàng = SL × đơn giá đã lưu; giảm giá = tổng giam_gia của các dòng; thuần = tiền hàng − giảm |
| Bán hàng | Cùng nguồn doanh thu, nhóm theo biến thể | Số hóa đơn đếm phân biệt; tổng hóa đơn không cộng số hóa đơn của từng biến thể |
| Nhập hàng | PHIEU_NHAP đã xác nhận, theo ngày nhập, không phụ thuộc đã thanh toán | Số phiếu phân biệt; SL nhập; tiền nhập = SL × đơn giá nhập đã lưu |
| Tồn kho | Tất cả biến thể phù hợp, kể cả ngừng kinh doanh | SL nhập/bán trong kỳ; tồn hiện tại từ so_luong_ton, không suy ngược tồn cuối kỳ |
| Bảo hành | PHIEU_BAO_HANH theo ngày tiếp nhận | Danh sách và tổng trạng thái hiện tại; không suy ngược trạng thái quá khứ |

- Thương hiệu, danh mục, sản phẩm kết hợp bằng điều kiện VÀ. Danh sách sản phẩm thu hẹp theo thương hiệu/danh mục; bao gồm hàng ngừng để xem giao dịch cũ.
- Ngày bán lọc từ 00:00 ngày đầu đến trước 00:00 ngày kế tiếp ngày cuối. DateOnly nhập/bảo hành bao gồm cả hai đầu.
- Khoảng ngày tối đa 367 ngày; ngày doanh thu không có giao dịch vẫn hiển thị 0. Khoảng >31 ngày dùng biểu đồ tháng, bảng vẫn theo ngày.
- Khi lọc một phần hàng hóa trên hóa đơn, chỉ cộng các dòng hàng phù hợp; không cộng toàn bộ tiền hóa đơn.
- Thời gian báo cáo là ngày lập/nhập/tiếp nhận, không phải ngày thanh toán. Chưa có dữ liệu giá vốn lịch sử để tính lợi nhuận.
- Bấm Xem báo cáo áp dụng bộ lọc. Đổi bộ lọc, ngày không hợp lệ hoặc tải lỗi đều khóa in/xuất, tránh nhầm dữ liệu cũ.
- Cả 5 loại dùng chung một lần tải. Chuyển loại đổi bảng chi tiết; thẻ và biểu đồ vẫn là tổng quan doanh thu, có nhãn rõ ràng.

## Cấu trúc

| File | Vai trò |
|---|---|
| Items/ReportItem.cs | Bộ lọc, dữ liệu chi tiết, phép tính, bảng và biểu đồ |
| Data/Repositories/ReportRepository.cs | Truy vấn chỉ đọc, lọc phía SQL, ánh xạ sang Item |
| ViewModels/ReportViewModel.cs | Bộ lọc, kỳ có sẵn, tải/hủy tải, lỗi, trạng thái và binding |
| Views/Reports/ReportView.xaml | Giao diện co giãn, bộ lọc, 5 loại báo cáo, bảng, biểu đồ |
| Views/Reports/ReportView.xaml.cs | Xử lý giao diện, hộp lưu Excel, xem trước và PrintDialog |
| Services/ReportDocumentBuilder.cs | Excel 6 sheet và tài liệu in tự phân trang |
| Views/Shell/Layout.xaml(.cs) | Nút Báo cáo và trạng thái điều hướng |

Excel xuất cả 5 loại cùng bộ lọc và thời điểm tải, kèm trang thông tin; giữ ô số/ngày đúng kiểu, seri là chuỗi. Tổng cộng chỉ cộng cột cộng được; số hóa đơn toàn kỳ đặt trong trang thông tin để không đếm trùng. In xuất loại báo cáo đang chọn, mở xem trước rồi chọn máy in. Không thay đổi CSDL hoặc cấu hình.

## Kiểm tra

```powershell
dotnet build LVTN_HoangHung/LVTN_HoangHung.csproj
dotnet run --project verification/ReportSmoke/ReportSmoke.csproj
# Tùy chọn: đọc thử CSDL đã cấu hình, không ghi dữ liệu
dotnet run --project verification/ReportSmoke/ReportSmoke.csproj -- --database-read
```

Bộ kiểm tra dùng dữ liệu giả lập để đối chiếu tổng, ngày trống, hóa đơn nhiều dòng, số tồn vượt int, Excel/seri, bộ lọc, lỗi tải, in và bố cục 800/1250px. Ảnh và Excel kiểm tra được tạo trong thư mục ../build-check/report-artifacts (khi chạy từ gốc repository). Cần kiểm tra thực tế với dữ liệu và máy in cửa hàng trước khi sử dụng.

Kết quả kiểm tra ngày 06/12/2026: build thành công; 31 kiểm tra tự động đạt. Môi trường kiểm tra không truy cập được SQL Server (network access denied), nên chưa đối chiếu số liệu với CSDL thật. NuGet có cảnh báo NU1900 do không truy cập được dịch vụ kiểm tra lỗ hổng; không có lỗi biên dịch.
