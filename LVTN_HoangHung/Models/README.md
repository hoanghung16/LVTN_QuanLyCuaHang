# Các lớp ánh xạ CSDL

Các lớp trong thư mục này mô tả bảng và quan hệ của SQL Server. Cấu hình khóa, chỉ mục, kiểu dữ liệu và ràng buộc nằm trong `Data/AppDbContext.cs`; cấu trúc gốc nằm ở `database/01_Create_QuanLyCuaHangDienThoai.sql`.

| Nhóm | Lớp |
|---|---|
| Hàng hóa | `SAN_PHAM`, `BIEN_THE_SAN_PHAM`, `ANH_SAN_PHAM` |
| Thuộc tính và phân loại | `THUONG_HIEU`, `DANH_MUC`, `RAM`, `DUNG_LUONG`, `MAU_SAC` |
| Nhập hàng | `NHA_CUNG_CAP`, `PHIEU_NHAP`, `CT_PHIEU_NHAP` |
| Bán hàng | `KHACH_HANG`, `HOA_DON`, `CT_HOA_DON` |
| Khuyến mãi | `KHUYEN_MAI`, `CT_KHUYEN_MAI` |
| Thiết bị và bảo hành | `THIET_BI`, `PHIEU_BAO_HANH` |

Dữ liệu phục vụ giao diện đặt trong `Items/`; xử lý đọc/ghi và ánh xạ đặt trong `Data/Repositories/`. Khi thay đổi model, kiểm tra đồng thời schema, DbContext và Repository. Không đưa code hiển thị hoặc truy vấn trực tiếp vào các entity.

Cấu hình ứng dụng đặt riêng trong `Configuration/`: `StoreSettings` chứa thông tin cửa hàng; `DatabaseConnectionOptions` chứa tùy chọn kết nối SQL Server. Hai lớp này không ánh xạ bảng và không thuộc `Models/`.

Cộng dồn khuyến mãi giữ nguyên 18 bảng: chương trình được chọn trong phiên bán, chỉ tổng tiền giảm được lưu vào `CT_HOA_DON.giam_gia`. Không lưu lịch sử tên/mã chương trình trên hóa đơn. Mở lại nháp có tiền giảm cần chọn lại ưu đãi trước khi xác nhận bán.
