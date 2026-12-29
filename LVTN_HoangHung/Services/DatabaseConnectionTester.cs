using LVTN_HoangHung.Configuration;
using LVTN_HoangHung.Models;
using Microsoft.Data.SqlClient;

namespace LVTN_HoangHung.Services;

public sealed record DatabaseConnectionResult(bool Success, string Message);

public interface IDatabaseConnectionTester
{
    Task<DatabaseConnectionResult> KiemTraKetNoiAsync(DatabaseConnectionOptions options, CancellationToken cancellationToken = default);
}

public sealed class DatabaseConnectionTester : IDatabaseConnectionTester
{
    public async Task<DatabaseConnectionResult> KiemTraKetNoiAsync(DatabaseConnectionOptions options, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var connection = new SqlConnection(options.TaoChuoiKetNoi());
            await connection.OpenAsync(cancellationToken);
            using var command = connection.CreateCommand();
            command.CommandTimeout = 5;
            command.CommandText = """
                SELECT COUNT(*) FROM sys.tables
                WHERE schema_id = SCHEMA_ID(N'dbo') AND name IN
                (N'DANH_MUC',N'THUONG_HIEU',N'SAN_PHAM',N'BIEN_THE_SAN_PHAM',N'MAU_SAC',N'DUNG_LUONG',N'RAM',
                 N'ANH_SAN_PHAM',N'NHA_CUNG_CAP',N'PHIEU_NHAP',N'CT_PHIEU_NHAP',N'KHACH_HANG',N'HOA_DON',
                 N'CT_HOA_DON',N'KHUYEN_MAI',N'CT_KHUYEN_MAI',N'THIET_BI',N'PHIEU_BAO_HANH',N'CONG_TY_TAI_CHINH',N'THANH_TOAN')
                """;
            var count = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
            if (count != 20)
                return new(false, "Cơ sở dữ liệu thiếu bảng bắt buộc.");

            command.CommandText = """
                SELECT COUNT(*) FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.SAN_PHAM')
                    AND name=N'quan_ly_seri' AND system_type_id=TYPE_ID('bit') AND is_nullable=0
                """;
            if (Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken)) != 1)
                return new(false, "CSDL thiếu cấu hình quản lý sê-ri theo sản phẩm. Hãy kiểm tra phiên bản CSDL.");

            command.CommandText = """
                SELECT COUNT(*) FROM (VALUES
                    ('CHUC_VU','ma_chuc_vu'), ('CHUC_VU','ten_chuc_vu'),
                    ('TAI_KHOAN','ma_tk'), ('TAI_KHOAN','ten_dang_nhap'), ('TAI_KHOAN','ho_ten'),
                    ('TAI_KHOAN','ma_chuc_vu'), ('TAI_KHOAN','mat_khau_hash'),
                    ('TAI_KHOAN','mat_khau_salt'), ('TAI_KHOAN','trang_thai')
                ) c(bang,cot) WHERE COL_LENGTH('dbo.' + c.bang, c.cot) IS NULL
                """;
            if (Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken)) != 0)
                return new(false, "Thiếu cấu trúc đăng nhập. Hãy kiểm tra phiên bản CSDL.");

            command.CommandText = "SELECT COUNT(*) FROM dbo.CHUC_VU WHERE ma_chuc_vu IN ('QUAN_LY','NHAN_VIEN')";
            if (Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken)) != 2)
                return new(false, "Thiếu chức vụ Quản lý hoặc Nhân viên. Hãy kiểm tra bảng CHUC_VU.");

            command.CommandText = """
                SELECT COUNT(*) FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID('dbo.HOA_DON')
                    AND name = 'FK_HOA_DON_TAI_KHOAN' AND is_disabled = 0 AND is_not_trusted = 0
                    AND COL_LENGTH('dbo.HOA_DON','ma_tk_ban') = 4 AND COL_LENGTH('dbo.HOA_DON','ten_nguoi_ban') = 200
                """;
            if (Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken)) != 1)
                return new(false, "Thiếu thông tin người bán. Hãy kiểm tra phiên bản CSDL.");

            command.CommandText = """
                SELECT COUNT(*) FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.HOA_DON')
                    AND name IN ('tong_tien','tien_giam') AND system_type_id=TYPE_ID('decimal')
                    AND precision=18 AND scale=2 AND is_nullable=0
                    AND COL_LENGTH('dbo.HOA_DON','tong_thanh_toan') IS NULL
                    AND COL_LENGTH('dbo.HOA_DON','da_thanh_toan') IS NULL
                    AND EXISTS (SELECT 1 FROM sys.triggers WHERE parent_id=OBJECT_ID(N'dbo.THANH_TOAN')
                        AND name=N'TR_HS_ThanhToan_GioiHanThu' AND is_disabled=0)
                    AND EXISTS (SELECT 1 FROM sys.triggers WHERE parent_id=OBJECT_ID(N'dbo.HOA_DON')
                        AND name=N'TR_HS_HoaDon_GioiHanThu' AND is_disabled=0)
                """;
            if (Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken)) != 2)
                return new(false, "Cấu trúc dữ liệu hóa đơn không tương thích.");

            command.CommandText = """
                SELECT COUNT(*) FROM sys.indexes
                WHERE object_id=OBJECT_ID(N'dbo.THANH_TOAN') AND name=N'IX_HS_Payment_Company'
                    AND is_unique=0 AND is_disabled=0 AND INDEX_COL(N'dbo.THANH_TOAN',index_id,1)=N'ma_cttc'
                    AND COL_LENGTH(N'dbo.THANH_TOAN',N'ghi_chu')=1200
                    AND EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N'dbo.THANH_TOAN')
                        AND name=N'CK_HS_Partner' AND is_disabled=0 AND is_not_trusted=0)
                """;
            if (Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken)) != 1)
                return new(false, "Cấu trúc thanh toán chưa tương thích. Hãy kiểm tra phiên bản CSDL.");

            command.CommandText = """
                SELECT CASE WHEN
                    EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.KHACH_HANG')
                        AND name='UX_KHACH_HANG_SDT' AND is_unique=1 AND is_disabled=0)
                    AND EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.SAN_PHAM')
                        AND name='UX_SAN_PHAM_Ten' AND is_unique=1 AND is_disabled=0)
                    AND EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.CT_KHUYEN_MAI')
                        AND is_primary_key=1 AND is_disabled=0
                        AND INDEX_COL('dbo.CT_KHUYEN_MAI',index_id,1)='ma_km'
                        AND INDEX_COL('dbo.CT_KHUYEN_MAI',index_id,2)='ma_sp'
                        AND INDEX_COL('dbo.CT_KHUYEN_MAI',index_id,3) IS NULL)
                    AND NOT EXISTS (SELECT 1 FROM (VALUES
                    ('dbo.THIET_BI','ma_ct_pn'), ('dbo.THIET_BI','ngay_bat_dau_bao_hanh'),
                    ('dbo.THIET_BI','ngay_ket_thuc_bao_hanh'), ('dbo.CT_HOA_DON','so_thang_bao_hanh'),
                    ('dbo.HOA_DON','ngay_xac_nhan'), ('dbo.KHACH_HANG','so_dien_thoai'),
                    ('dbo.THANH_TOAN','ma_thanh_toan'), ('dbo.CONG_TY_TAI_CHINH','ma_cttc'),
                    ('dbo.SAN_PHAM','ten_sp')) AS c(bang,cot)
                WHERE COL_LENGTH(c.bang,c.cot) IS NULL) THEN 1 ELSE 0 END
                """;
            return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken)) == 1
                ? new(true, "Kết nối thành công.")
                : new(false, "Cấu trúc cơ sở dữ liệu không tương thích.");
        }
        catch (OperationCanceledException) { throw; }
        catch (SqlException ex)
        {
            var message = ex.Number switch
            {
                229 or 230 or 916 => "Tài khoản không đủ quyền truy cập CSDL. Liên hệ quản trị viên để được cấp quyền.",
                18487 or 18488 => "Mật khẩu SQL Server cần được đổi. Liên hệ quản trị viên rồi cập nhật cấu hình.",
                18456 => "Đăng nhập SQL Server thất bại. Kiểm tra tài khoản, mật khẩu hoặc quyền Windows.",
                4060 => "Không mở được CSDL đã chọn. Kiểm tra tên CSDL và quyền truy cập.",
                _ => "Không kết nối được SQL Server. Kiểm tra máy chủ, mạng, dịch vụ SQL Server và chứng chỉ kết nối."
            };
            return new(false, message);
        }
        catch (InvalidOperationException ex) { return new(false, ex.Message); }
        catch (Exception) { return new(false, "Không kiểm tra được kết nối. Hãy kiểm tra lại cấu hình CSDL."); }
    }
}
