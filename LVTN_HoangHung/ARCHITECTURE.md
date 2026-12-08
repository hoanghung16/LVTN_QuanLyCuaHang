# Bản đồ mã nguồn và hướng dẫn tra cứu

## Nút và màu trạng thái dùng chung

- `Resources/Styles/Controls.xaml` định nghĩa `AppButton`, `AppPrimaryButton`, `AppDangerButton`, `AppDestructiveButton` và `AppIconButton`. Nút thao tác dùng Segoe UI 14, cao tối thiểu 40 px, bo góc 2 px. Các style `ToolbarButton`, `PrimaryButton`, `DangerButton`, `SaleToolbarButton`, `SalePrimaryButton` chỉ kế thừa các style chung.
- Thao tác chính dùng xanh dương; thao tác phụ dùng nền trắng; xóa/ngừng/hủy phiếu dùng đỏ; nút đóng hoặc hủy chỉnh sửa dùng màu trung tính. Nút xác nhận thao tác phá hủy dùng nền đỏ và chữ trắng. Hiệu ứng rê chuột/nhấn giữ màu vai trò và độ rõ của chữ.
- `Views/Common/Converters/StatusBrushConverter.cs` chọn màu từ bộ brush chung theo mã CSDL hoặc nhãn hiển thị. Đang sử dụng/đang kinh doanh/hoàn tất dùng xanh lá; đang xử lý/chưa thanh toán dùng cam; hủy/hỏng dùng đỏ; sắp diễn ra dùng xanh dương; nháp/tiếp nhận/tồn kho/ngừng/đã kết thúc dùng xám.
- Dùng `UnifiedStatusBadge` và `UnifiedStatusText` hoặc hai converter `StatusBackgroundBrush` / `StatusForegroundBrush` khi đường dẫn binding khác `Status`. Không đặt mã màu trạng thái trong Item.
- `verification/AppearanceSmoke` kiểm tra độ tương phản chữ, kích thước và góc nút, nạp các trang/hộp thoại ở hai chiều rộng, và xuất ảnh kiểm tra. Bộ kiểm tra không kết nối CSDL.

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
| `Views/Shell/LoadingWindow.xaml` | Màn hình loading với logo và thanh chờ khi khởi động |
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

## Khởi động ứng dụng

`App.OnStartup()` mở trực tiếp `LoadingWindow`, nhường lượt cho WPF vẽ giao diện rồi khởi tạo `MainWindow` trên luồng UI. Loading hiển thị tối thiểu một giây và đóng khi cửa sổ chính phát `ContentRendered`. Thanh chờ chuyển động không biểu diễn phần trăm hay kiểm tra CSDL; các trang vẫn tải dữ liệu theo luồng hiện có. Đóng loading bằng nút đóng hay Alt+F4 sẽ thoát ứng dụng. Sau khi mở cửa sổ chính, `ShutdownMode.OnMainWindowClose` bảo đảm đóng cửa sổ chính sẽ kết thúc tiến trình.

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

Bộ lọc dùng `Items/ProductFilterOption` với CheckBox cho thương hiệu, danh mục và trạng thái. Chọn nhiều mục trong một nhóm dùng HOẶC; giữa các nhóm và ô tìm tên/mã dùng VÀ. Nhóm không tích mục nào có nghĩa là tất cả. `ProductManagementViewModel.ClearFiltersCommand` bỏ toàn bộ lựa chọn và từ khóa; khi tải lại, các lựa chọn thương hiệu/danh mục được giữ theo ID. `verification/ProductFilterSmoke` kiểm tra kết hợp bộ lọc, đổi tên thương hiệu, tải lại, bỏ lọc và binding CheckBox bằng dữ liệu giả lập.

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


## Cài đặt cửa hàng

- `Views/Settings/SettingsView` và `ViewModels/SettingsViewModel` quản lý bản nháp riêng, xem trước hóa đơn, chọn logo, lưu và hủy thay đổi. Menu Cài đặt giữ bản nháp khi đổi trang.
- `Items/SettingsDraft` dùng validation theo trường; `Validation/SettingsValidation` kiểm tra điện thoại và email. `Configuration/StoreSettings` chứa thông tin cửa hàng; `Configuration/DatabaseConnectionOptions` chứa tùy chọn kết nối. `Models/` chỉ chứa các entity ánh xạ bảng CSDL.
- `Services/AppSettingsStore` lưu JSON tại `%LOCALAPPDATA%/HungShop/settings.json` theo tài khoản Windows trên từng máy. Ghi qua tệp tạm rồi thay thế tệp chính; chỉ công bố cấu hình sau khi ghi thành công. Logo PNG/JPG ≤ 2 MB được sao chép riêng để không phụ thuộc tệp nguồn. Chưa đồng bộ cấu hình giữa các máy qua SQL Server.
- Tên/logo áp dụng lên thanh điều hướng, tiêu đề và bản in. Hóa đơn in lại dùng thông tin cửa hàng hiện tại, chưa lưu ảnh chụp cấu hình theo thời điểm bán.
- Ngưỡng tồn thấp là điều kiện `Stock <= LowStockThreshold`, hiển thị ở danh sách sản phẩm. Trang Tổng quan đọc dữ liệu thật và dùng ngưỡng này cho cảnh báo tồn kho.
- Chạy `verification/SettingsSmoke` để kiểm tra lưu/đọc, validation, ảnh, ghi lỗi, bản in và bố cục WPF ở hai kích thước. Bộ kiểm tra chỉ ghi vào thư mục tạm, không kết nối CSDL hoặc thay đổi cài đặt người dùng.

## Lưu hình ảnh

- Ảnh dùng trong ứng dụng nằm trong `Resources/Images` cạnh file thực thi: `Resources/Images/logo` cho logo cửa hàng và `Resources/Images/products` cho ảnh sản phẩm. Build/publish tạo sẵn hai thư mục này.
- `Services/ImageStorage` sao chép ảnh được chọn bằng tên GUID để tránh trùng tên; lưu lại ảnh đã nằm trong đúng thư mục sẽ không tạo bản sao mới.
- `AppSettingsStore` lưu đường dẫn logo vào JSON; `ProductRepository` lưu đường dẫn bản sao vào `ANH_SAN_PHAM`, gồm cả ảnh khi thêm sản phẩm và ảnh thêm/sửa trong tab Hình ảnh. Nếu ghi dữ liệu thất bại, bản sao vừa tạo được dọn dẹp.
- Đường dẫn tuyệt đối cũ vẫn đọc được. Khi lưu lại logo/ảnh, ứng dụng sao chép vào cấu trúc mới; không xóa ảnh gốc. Xóa bản ghi ảnh không xóa tệp để tránh ảnh hưởng dữ liệu đang tham chiếu.
- Khi chuyển máy hoặc sao lưu cần giữ cả thư mục `Resources/Images`; đường dẫn hiện lưu là đường dẫn tuyệt đối trên máy chạy. Nhiều máy dùng chung SQL Server cần truy cập được cùng đường dẫn ảnh.

## Cấu hình CSDL và điều kiện khởi động

- `DatabaseSettingsStore` đọc kết nối cũ từ `appsettings.json` nếu chưa có bản cấu hình riêng; cấu hình mới ghi tại `%LOCALAPPDATA%/HungShop/database.json`. Mật khẩu SQL không được serialize trong `DatabaseConnectionOptions`; chỉ lưu bản mã DPAPI `CurrentUser`. Bản cấu hình riêng bị hỏng sẽ chặn kết nối, không tự chuyển về một CSDL khác.
- `DatabaseConnectionEditor` dùng chung ở trang Cài đặt và cửa sổ sửa kết nối khi loading thất bại. Nút Kiểm tra không lưu; nút Lưu kết nối chỉ ghi sau khi kiểm tra thành công. Phần CSDL lưu riêng với thông tin cửa hàng.
- `DatabaseConnectionTester` mở kết nối với timeout 5 giây và kiểm tra 18 bảng nghiệp vụ; câu truy vấn kiểm tra có timeout 5 giây. Thông báo lỗi không chứa connection string hay mật khẩu.
- `App.OnStartup` chờ `LoadingWindow.WaitForDatabaseAsync` thành công trước khi tạo `MainWindow`. Lỗi thì giữ loading với Thử lại / Cấu hình CSDL / Thoát. Đóng loading trong lúc kiểm tra không được mở cửa sổ chính khi kết quả trả về muộn.
- `DbConnection.UseForSession` cố định chuỗi đã kiểm tra cho toàn bộ phiên làm việc. Đổi cấu hình trong Cài đặt chỉ có hiệu lực lần khởi động sau, tránh ghi hóa đơn đang soạn sang CSDL khác.
- `verification/DatabaseStartupSmoke` kiểm tra cấu hình, DPAPI, thử kết nối không lưu, lưu sau khi kiểm tra, chặn khởi động, thử lại và đóng cửa sổ trong lúc chờ. Dùng kết quả SQL giả lập và tệp tạm; không thay đổi CSDL hay cấu hình thật.


## Thanh điều hướng co giãn

- `Layout` tự thu thanh trái còn 76 px khi chiều rộng khả dụng dưới 1320 px; chế độ đầy đủ rộng 232 px. Nút menu trên thanh tiêu đề cho phép người dùng thu/mở thủ công trong phiên hiện tại.
- Logo và nút Cài đặt nằm ngoài vùng cuộn; danh sách chức năng cuộn riêng khi chiều cao không đủ. Cửa sổ thấp dưới 850 px dùng nút cao 40 px, khoảng cách nhóm gọn hơn.
- Chế độ biểu tượng ẩn nhãn và tiêu đề nhóm, giữ tooltip cùng tên truy cập đầy đủ. Tên cửa hàng dài dùng dấu ba chấm; tiêu đề cửa sổ có cột riêng để không chồng lên nút menu hoặc nút đóng.
- `verification/NavigationSmoke` kiểm tra chế độ tự động, thu/mở thủ công, giữ vị trí logo/Cài đặt khi cuộn, tên dài, tooltip và trạng thái đang chọn. Không gọi SQL hoặc ghi cấu hình người dùng.


## Phóng to cửa sổ và mẫu in hóa đơn

- `MainWindow` xử lý `WM_GETMINMAXINFO` theo work area của màn hình chứa cửa sổ, dùng tọa độ pixel Win32; không để nội dung cuối thanh nav nằm dưới taskbar khi maximize. Khi maximize bỏ giới hạn MinWidth/MinHeight của chế độ thường để phù hợp màn hình DPI cao; khôi phục giới hạn khi về cửa sổ thường.
- `Services/InvoiceDocumentBuilder` tạo tài liệu A4 dùng chung cho hóa đơn thật và mẫu minh họa: thông tin cửa hàng, khách hàng, sản phẩm/sê-ri, số lượng, tiền giảm, tổng tiền, chữ ký và ghi chú. Độ rộng cột tính theo vùng in được chọn; hóa đơn nhiều dòng tự phân trang.
- Trong Cài đặt → Nội dung hóa đơn, nút Xem/in hóa đơn mẫu mở `SampleInvoiceWindow` bằng bản nháp thông tin hiện tại. Mẫu có nhãn BẢN MẪU, không lưu hóa đơn hoặc trừ tồn; chỉ gửi máy in sau khi người dùng xác nhận PrintDialog.
- `verification/InvoiceAndMaximizeSmoke` kiểm tra hook native, vị trí Cài đặt trong vùng làm việc, số tiền mẫu, phân trang, kích thước in và cửa sổ xem trước. Không gọi SQL hoặc gửi lệnh máy in.


## Tổng quan dùng dữ liệu thật

- `DashboardRepository` chỉ đọc dữ liệu, không sửa kho hoặc tạo dữ liệu minh họa. Doanh thu dùng `tong_thanh_toan` của hóa đơn `DA_XAC_NHAN` và `da_thanh_toan = true`, theo ngày lập; khoảng ngày từ 00:00 đến trước 00:00 ngày kế tiếp. Biểu đồ lấy ngày chọn và sáu ngày trước đó, bổ sung các ngày doanh thu bằng 0.
- Tồn kho là tổng `so_luong_ton` của toàn bộ mã hàng hiện tại (kể cả hàng ngừng kinh doanh), dùng `long`. Cảnh báo chỉ áp dụng sản phẩm đang kinh doanh và tổng tồn không vượt ngưỡng Cài đặt, gồm sản phẩm chưa có biến thể; hiển thị tối đa 5 mục, ưu tiên hết hàng.
- Danh sách gần đây lấy tối đa 8 hóa đơn đến hết ngày chọn, gồm nháp/đã hủy với trạng thái rõ ràng. Tóm tắt vận hành phản ánh hiện tại: phiếu nhập nháp, hóa đơn nháp, bảo hành chưa trả không bị hủy, hẹn trả hôm nay và quá hẹn. Chọn ngày quá khứ không biến các số tồn kho/vận hành thành dữ liệu lịch sử.
- `DashboardViewModel` hủy yêu cầu cũ khi đổi ngày, không để phản hồi cũ ghi đè ngày mới. Tải lỗi khi đổi ngày hiển thị dấu gạch thay vì dùng số ngày khác; làm mới cùng ngày lỗi giữ dữ liệu cũ kèm cảnh báo và mốc cập nhật.
- `DashboardView` tải khi mở lại trang; hỗ trợ tải lại, hôm nay và bố cục 4/2 thẻ cùng các khung xếp dọc khi hẹp. Các nút điều hướng qua shell đến bán hàng, nhập hàng, sản phẩm, lịch sử. Xem hóa đơn từ Tổng quan mở chi tiết đọc lại từ CSDL, không thay thế hóa đơn đang soạn trong Bán hàng.
- `verification/DashboardSmoke` kiểm tra phép tính, ngày rỗng, phản hồi chậm, dữ liệu rỗng, truy vấn SQL được EF dịch và bố cục WPF. Tham số `--database-read` chỉ dùng để đọc thử SQL thật, không ghi dữ liệu.
- `Layout(false)` dành cho kiểm tra giao diện độc lập để không tự đọc SQL khi mở Tổng quan trong bộ test. Ứng dụng thật dùng constructor mặc định và tự tải dữ liệu.
