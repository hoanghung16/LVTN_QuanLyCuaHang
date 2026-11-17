# Bản đồ mã nguồn và hướng dẫn tra cứu

## Chạy và kiểm tra

Chạy tại thư mục gốc của workspace, với Windows, .NET 9 SDK và SQL Server:

```powershell
dotnet build LVTN_HoangHung/LVTN_HoangHung/LVTN_HoangHung.csproj
dotnet run --project LVTN_HoangHung/LVTN_HoangHung/LVTN_HoangHung.csproj
dotnet run --project verification/ProductSmoke/ProductSmoke.csproj
```

Tạo CSDL theo `database/01_Create_QuanLyCuaHangDienThoai.sql`, cấu hình `ConnectionStrings:DefaultConnection` trong `appsettings.json`. Dữ liệu mẫu và hướng dẫn ở `database/HUONG_DAN_SEED.md`. Không đưa thông tin kết nối thật vào tài liệu hoặc thông báo giao diện.

Nếu ứng dụng đang chạy và khóa tệp đầu ra, kiểm tra ở thư mục riêng:

```powershell
dotnet build LVTN_HoangHung/LVTN_HoangHung/LVTN_HoangHung.csproj --no-restore -p:OutputPath=../../build-check/app/ -p:UseAppHost=false
dotnet build verification/ProductSmoke/ProductSmoke.csproj --no-restore -p:OutputPath=out/ -p:UseAppHost=false
dotnet verification/ProductSmoke/out/ProductSmoke.dll
```

Bộ kiểm tra `ProductSmoke` không ghi CSDL: khởi tạo XAML, binding, chọn/chuyển sản phẩm, tab, dialog, nhập chữ, bản chỉnh sửa độc lập, validation, màu trạng thái, ảnh tùy chọn, số GB và điều kiện sử dụng lại. Ảnh kiểm tra sinh trong `verification/ProductSmoke/artifacts/`. Cần kiểm tra riêng việc đọc/ghi và dữ liệu liên kết trên SQL Server thực tế.

## Trách nhiệm từng thư mục

Các đường dẫn sau tính từ `LVTN_HoangHung/LVTN_HoangHung/`.

| Nơi | Trách nhiệm |
|---|---|
| `App.xaml`, `App.xaml.cs` | Tài nguyên chung, cửa sổ khởi động |
| `Views/Shell/` | Cửa sổ, thanh tiêu đề và chuyển trang |
| `Views/Overview/` | Giao diện tổng quan |
| `Views/Brands/`, `Views/Categories/`, `Views/Products/` | XAML của từng chức năng và code-behind chỉ xử lý giao diện |
| `Views/.../Dialogs/` | Form thêm/sửa và hộp xác nhận; mặc định ẩn |
| `Resources/Styles/Controls.xaml` | Màu, nút và cấu trúc giao diện dùng chung |
| `Resources/Styles/*Controls.xaml` | Style/control template của từng trang |
| `Resources/Icons/` | Ảnh biểu tượng |
| `ViewModels/` | Trạng thái, lựa chọn, bản chỉnh sửa, lệnh và điều phối lưu dữ liệu |
| `Items/` | Dữ liệu hiển thị/chỉnh sửa có thông báo thay đổi thuộc tính |
| `Data/Repositories/` | Truy vấn, ghi CSDL, kiểm tra liên kết và ánh xạ sang Item |
| `Data/DbConnection.cs` | Tạo kết nối từ cấu hình |
| `Data/AppDbContext.cs`, `Models/` | Ánh xạ bảng, khóa, quan hệ CSDL; xem `Models/README.md` |
| `Validation/` | Quy tắc kiểm tra trường nhập và chuẩn hóa đơn vị GB |
| `Converters/` | Hiển thị ảnh và thông báo lỗi WPF |
| `Behaviors/` | Tương tác dùng chung, như chuyển con lăn giữa các vùng cuộn |

`Models` mô tả CSDL; `Items` phục vụ binding. Khi sửa giao diện, ưu tiên View/Style; khi sửa nghiệp vụ, tìm ViewModel/Validation/Repository tương ứng. Không sửa tệp sinh trong `bin/`, `obj/`, `.vs/`, `build-check/`.

## Tìm nhanh theo vấn đề

| Cần chỉnh hoặc lỗi | Tệp/hàm cần xem |
|---|---|
| Không chuyển được trang | `Views/Shell/Layout.xaml.cs` |
| Sai màu, kích thước hoặc chữ trong ô nhập | `Resources/Styles/*Controls.xaml`, template `FieldBox`, `DesignComboBox` |
| Danh sách thương hiệu/danh mục | `BrandManagementViewModel.cs`, `CategoryManagementViewModel.cs` và Repository tương ứng |
| Biểu đồ tồn kho danh mục | `Views/Categories/CategoryManagementView.xaml.cs`: `UpdateStockChart()` |
| Danh sách/tìm kiếm sản phẩm | `ProductManagementView.xaml`; `ProductManagementViewModel`: `LoadAsync()`, `Filter()` |
| Chi tiết không khớp dòng đang chọn | `ProductManagementViewModel`: `SelectedProduct`, `UpdateProductDetails()` |
| Ba tab chi tiết | `ProductDetailView.xaml`; `SelectedDetailTab` trong ViewModel |
| Thêm hoặc lưu sản phẩm | `AddProductForm.xaml`; `SaveDraftAsync()`; `ProductRepository.SaveAsync()` |
| Biến thể | `VariantForm.xaml`; nhóm thao tác biến thể trong ViewModel/Repository |
| Ảnh/ảnh đại diện | Tab Hình ảnh, nhóm thư viện ảnh, `ProductImageConverter.cs` |
| RAM/dung lượng/màu sắc | `SpecificationForm.xaml`, `SpecificationManagementViewModel.cs` |
| Chỉ nhập 8 thay vì 8 GB | `SpecificationValidation.cs`: `Input()`, `Normalize()`, `Equivalent()` |
| Lỗi theo từng ô nhập | `Items/Product*Item.cs`, `ProductFieldValidation.cs`, `ValidationMessageConverter.cs` |
| Nút dùng lại/ngừng kinh doanh | `CanEnable`, `CanDisable`, `CanEnableVariant`, `CanDisableVariant`; các lệnh tương ứng |
| Form tự mở | Visibility của các overlay trong `ProductManagementView.xaml`; `IsAddOpen`, `IsVariantOpen`, `IsSpecificationOpen` |
| Designer chỉ hiện tiêu đề tab | FallbackValue của `DetailTabs.SelectedIndex` và trigger theo `DetailTabs` |
| Kết nối CSDL | `appsettings.json`, `Data/DbConnection.cs` |

## Luồng trang sản phẩm

1. Repository đọc entity và ánh xạ sang `ProductItem`, `ProductVariantItem`, `ProductImageItem`.
2. Chọn dòng tạo `EditDraft` riêng; danh sách thương hiệu/danh mục được cập nhật trước bản chỉnh sửa để không mất giá trị chọn.
3. `ProductDetailView` kế thừa DataContext của trang chính. Chuyển tab giữ bản chỉnh sửa; nút Sửa chuyển về tab Thông tin chung và focus tên.
4. Danh sách biến thể nằm trên khung sửa. Hủy bỏ dữ liệu đang sửa và đóng khung; thêm biến thể mở dialog.
5. Tab ảnh có các thẻ chọn được. Chỉ mở editor khi thêm/chọn ảnh. Sản phẩm có thể không có ảnh; đường dẫn bắt buộc khi lưu một ảnh.
6. Quản lý thuộc tính nằm trong tab Biến thể, mở form có ba tab RAM/Dung lượng/Màu sắc. Đổi danh sách thuộc tính giữ dữ liệu biến thể đang nhập.
7. Khi lưu hợp lệ, Repository cập nhật CSDL rồi ViewModel nạp lại danh sách. Các nút đổi trạng thái không sửa tồn kho.

## Các điểm cần giữ khi sửa

- Tồn kho biến thể mới là 0; chỉ cập nhật qua nhập/bán hàng, không có ô nhập tồn kho trong form biến thể.
- Biến thể không trùng RAM/dung lượng/màu. Không xóa khi còn tồn kho, giao dịch hoặc thiết bị liên kết.
- Ảnh đại diện được cập nhật trong giao dịch; không xóa tệp gốc trên máy khi xóa bản ghi ảnh.
- RAM/dung lượng nhập số, chuẩn hóa thành GB; so trùng cả các định dạng cũ `8GB`, `8 GB`, `008`.
- Validation khi nhập và khi lưu dùng chung quy tắc. Khi đổi template TextBox, kiểm tra vùng chữ thực tế để tránh tính padding hai lần.
- Với chỉ số tab kiểu int, chỉ dùng FallbackValue=0; không dùng TargetNullValue=0 vì có thể đổi ngược số 0 thành null khi click tab đầu.
- Giữ riêng Visibility lúc chạy và `d:Visibility` trong designer; không để formatter làm mất một trong hai thuộc tính.
- `BrandFeedbackRequest`, `CategoryFeedbackRequest`, `ProductFeedbackRequest` chứa yêu cầu hiển thị thông báo; View thực hiện mở dialog.

## Quy ước đọc và chỉnh mã

Dùng thụt đầu dòng 4 khoảng trắng theo `.editorconfig`. Chú thích đánh dấu trách nhiệm hoặc điểm dễ sai; không cần chú thích lại câu lệnh hiển nhiên. ViewModel sản phẩm được chia nhóm: trạng thái, binding, khởi tạo, lựa chọn, tải/lọc, sản phẩm, biến thể, ảnh, thuộc tính và validation. Repository chia theo các nhóm dữ liệu tương ứng.

## Cuộn chuột trong trang và form

`Behaviors/MouseWheelScrollBehavior.cs` được gắn vào các ScrollViewer của trang/form. Khi bảng hoặc ô nhập con còn cuộn được theo hướng con lăn, giữ hành vi của vùng con. Khi vùng con hết nội dung hoặc không có nội dung để cuộn, chuyển con lăn ra trang ngoài. Không tạo animation hoặc vòng lặp Dispatcher khi cuộn.

Bảng sản phẩm giới hạn chiều cao 420; các bảng sản phẩm/biến thể dùng row/column virtualization và Recycling. Kiểm tra trong ProductSmoke bao gồm đầu/cuối vùng cuộn, vùng con ngắn và danh sách 500 dòng. Khi sửa chiều cao bảng, cần giữ giới hạn hữu hạn để virtualization hoạt động.

## Validation thống nhất

- Bản nhập kế thừa `Validation/FormModel.cs` (ObservableValidator / INotifyDataErrorInfo). Quy tắc nằm trong `Validation/`, không đặt trong template hay code-behind.
- Các binding ô nhập dùng `UpdateSourceTrigger=PropertyChanged`, `ValidatesOnNotifyDataErrors=True`, `NotifyOnTargetUpdated=True`.
- `Resources/Styles/ValidationControls.xaml` cung cấp `FieldBox`, `DesignComboBox`, `ValidationDatePicker`, thông báo dưới ô và viền đỏ. Các dictionary từng trang chỉ kế thừa để chỉnh khoảng cách, không sao chép template validation.
- `Views/Common/Behaviors/FormValidation.cs` kiểm tra khi hiện ô, thay bản nhập và rời ô, kể cả chuỗi rỗng chưa từng thay đổi. ViewModel vẫn gọi `Validate()` khi mở bản nhập và trước khi lưu. Không dùng trạng thái hợp lệ để khóa cả vùng nhập hoặc nút Hủy.
- Tên trùng được kiểm tra tức thời trên danh sách đang tải; Repository tiếp tục kiểm tra dữ liệu thật khi ghi. Ngày nhập, khoảng ngày lọc, số lượng và đơn giá nhập hàng có kiểm tra theo trường.
- Chạy `dotnet run --project verification/ValidationSmoke/ValidationSmoke.csproj` để kiểm tra vòng đời WPF thật, form trống, thay đổi dữ liệu, lỗi từng ô và trạng thái nút. Bộ kiểm tra không truy cập CSDL.
## Thanh toán, chọn nhiều hàng và xem phiếu nhập

- Phiếu mới chọn trạng thái thanh toán ban đầu. Phiếu đã lưu cập nhật bằng `ShowPaymentCommand` / `ConfirmPaymentCommand`, luôn có xác nhận; phiếu hủy bị chặn.
- `PurchaseRepository.SetPaymentAsync` khóa bản ghi và kiểm tra fingerprint trước khi chỉ cập nhật `da_thanh_toan`. Không chạy lại xác nhận nhập hoặc ghi số lượng tồn. Nếu đang sửa phiếu, cần lưu/bỏ thay đổi trước khi đổi thanh toán.
- Hộp chọn hàng dùng checkbox `PurchaseVariantItem.IsSelected`, giữ lựa chọn khi lọc. `AddSelectedVariantsCommand` thêm một lần cho nhiều biến thể, giữ nguyên dòng đã có, bỏ qua biến thể ngừng kinh doanh. Dữ liệu số lượng/giá đang nhập được áp dụng trước khi mở hộp chọn hàng.
- `Views/Common/PurchaseReceiptDetails.xaml` hiển thị phiếu đầy đủ, dùng chung ở lịch sử nhập hàng và trang nhà cung cấp. Các nút Xem phiếu đọc lại dữ liệu qua `PurchaseRepository.LoadAsync`; nút Mở vẫn chuyển đến phần xử lý phiếu. Hộp xem có tổng tiền riêng và các cột co theo chiều rộng, không dùng hộp thông báo chung.