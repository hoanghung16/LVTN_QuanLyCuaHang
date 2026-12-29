# Chỉ chạy trên một phiên LocalDB mới dành riêng cho kiểm thử.
param([ValidatePattern('^HSApp[a-zA-Z0-9_]+$')][Parameter(Mandatory)][string]$instance)
$ErrorActionPreference = 'Stop'
if ((sqllocaldb info) -contains $instance) { throw 'Phiên thử đã tồn tại. Dừng để tránh ghi đè.' }
sqllocaldb create $instance -s
if ($LASTEXITCODE) { throw 'Không tạo được phiên LocalDB.' }
$folder = Join-Path $PSScriptRoot "bin/$instance"
New-Item -ItemType Directory -Path $folder -Force | Out-Null
$path = (Resolve-Path -LiteralPath $folder).Path.Replace("'", "''")
sqlcmd -S "(localdb)\$instance" -E -b -Q "CREATE DATABASE QuanLyCuaHangDienThoai ON (NAME='HSAPP20', FILENAME='$path\fixture.mdf') LOG ON (NAME='HSAPP20_log', FILENAME='$path\fixture_log.ldf')"
if ($LASTEXITCODE) { throw 'Không tạo được CSDL thử nghiệm.' }
sqlcmd -S "(localdb)\$instance" -E -b -I -f 65001 -i "$PSScriptRoot/../../database/01_TaoCSDL.sql"
if ($LASTEXITCODE) { throw 'Không tạo được cấu trúc thử nghiệm.' }
# Dữ liệu cố định dành riêng cho các ca kiểm thử bên dưới.
$fixture = @'
USE QuanLyCuaHangDienThoai;
IF ISNULL(CONVERT(int,SERVERPROPERTY('IsLocalDB')),0) <> 1
   OR EXISTS (SELECT 1 FROM dbo.THUONG_HIEU)
   OR EXISTS (SELECT 1 FROM dbo.BIEN_THE_SAN_PHAM)
   OR EXISTS (SELECT 1 FROM dbo.KHACH_HANG)
    THROW 51001, 'Test fixtures require an empty LocalDB instance.', 1;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
INSERT dbo.THUONG_HIEU(ten_thuong_hieu) VALUES(N'Hãng mẫu');
INSERT dbo.DANH_MUC(ten_danh_muc) VALUES(N'Điện thoại'),(N'Phụ kiện'),(N'Tai nghe');
INSERT dbo.MAU_SAC(ten_mau) VALUES(N'Đen');
INSERT dbo.RAM(dung_luong_ram) VALUES(N'8GB');
INSERT dbo.DUNG_LUONG(ten_dung_luong) VALUES(N'64GB');
INSERT dbo.SAN_PHAM(ten_sp,thuong_hieu,ma_danh_muc) VALUES(N'Máy A',1,1),(N'Củ sạc',1,2),(N'Tai nghe',1,3),(N'Máy B',1,1);
UPDATE dbo.SAN_PHAM SET quan_ly_seri=1 WHERE ma_sp IN (1,3,4);
INSERT dbo.BIEN_THE_SAN_PHAM(ma_sp,ma_ram,ma_mau,ma_dung_luong,so_luong_ton) VALUES(1,1,1,1,3),(2,1,1,1,10),(3,1,1,1,1),(4,1,1,1,1);
-- Mã lịch sử đã có trước khi giới hạn sê-ri mới ở 12 ký tự.
INSERT dbo.THIET_BI(ma_seri,ma_bien_the) VALUES(N'000000000000001',1),(REPLICATE(N'A',100),3);
INSERT dbo.KHACH_HANG(ten_kh,so_dien_thoai) VALUES(N'Khách A',N'0981234567'),(N'Khách B',NULL),(N'Khách C',NULL);
INSERT dbo.NHA_CUNG_CAP(ten_ncc) VALUES(N'NCC');
UPDATE dbo.BIEN_THE_SAN_PHAM SET gia_ban=200 WHERE ma_bien_the IN (1,2,3,4);
COMMIT;
'@
sqlcmd -S "(localdb)\$instance" -E -b -I -d QuanLyCuaHangDienThoai -Q $fixture
if ($LASTEXITCODE) { throw 'Không nạp được dữ liệu thử nghiệm.' }
