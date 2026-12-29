-- HungShop | Cài mới trên SQL Server 2017 trở lên.
-- Chạy trọn tệp trong SSMS. Không thay thế dữ liệu hoặc nâng cấp CSDL cũ.
USE [master];
GO
IF DB_ID(N'QuanLyCuaHangDienThoai') IS NULL
BEGIN
    -- Các phiên LocalDB dùng chung thư mục mặc định. Đặt tệp cạnh master của từng phiên.
    IF CONVERT(int, SERVERPROPERTY('IsLocalDB')) = 1
    BEGIN
        DECLARE @path nvarchar(4000) = (SELECT physical_name FROM sys.master_files
            WHERE database_id = 1 AND file_id = 1);
        SET @path = REPLACE(LEFT(@path, LEN(@path) - CHARINDEX(N'\', REVERSE(@path)) + 1), N'''', N'''''');
        DECLARE @sql nvarchar(max) = N'CREATE DATABASE [QuanLyCuaHangDienThoai]
            ON (NAME = HungShop, FILENAME = N''' + @path + N'QuanLyCuaHangDienThoai.mdf'')
            LOG ON (NAME = HungShop_log, FILENAME = N''' + @path + N'QuanLyCuaHangDienThoai_log.ldf'')';
        EXEC sys.sp_executesql @sql;
    END
    ELSE
        CREATE DATABASE [QuanLyCuaHangDienThoai];
END;
GO
USE [QuanLyCuaHangDienThoai];
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;

IF DB_NAME() <> N'QuanLyCuaHangDienThoai'
    THROW 51000, N'Không thể mở đúng cơ sở dữ liệu.', 1;
IF EXISTS (SELECT 1 FROM sys.tables WHERE is_ms_shipped = 0)
BEGIN
    PRINT N'Cơ sở dữ liệu đã có bảng. Bỏ qua tạo mới, giữ nguyên dữ liệu.';
    RETURN;
END;

BEGIN TRY
    BEGIN TRANSACTION;

    CREATE TABLE dbo.CHUC_VU (
        ma_chuc_vu varchar(12) NOT NULL,
        ten_chuc_vu nvarchar(50) NOT NULL,
        CONSTRAINT PK_CHUC_VU PRIMARY KEY (ma_chuc_vu),
        CONSTRAINT UQ_CHUC_VU_ten UNIQUE (ten_chuc_vu),
        CONSTRAINT CK_CHUC_VU_ma CHECK (ma_chuc_vu='NHAN_VIEN' OR ma_chuc_vu='QUAN_LY')
    );

    CREATE TABLE dbo.TAI_KHOAN (
        ma_tk int IDENTITY(1,1) NOT NULL,
        ten_dang_nhap nvarchar(50) COLLATE Latin1_General_100_CI_AS NOT NULL,
        ho_ten nvarchar(100) NOT NULL,
        ma_chuc_vu varchar(12) NOT NULL,
        mat_khau_hash varbinary(32) NOT NULL,
        mat_khau_salt varbinary(16) NOT NULL,
        trang_thai bit NOT NULL CONSTRAINT DF_TAI_KHOAN_trang_thai DEFAULT (1),
        CONSTRAINT PK_TAI_KHOAN PRIMARY KEY (ma_tk),
        CONSTRAINT UQ_TAI_KHOAN_ten UNIQUE (ten_dang_nhap),
        CONSTRAINT CK_TAI_KHOAN_mat_khau CHECK (datalength(mat_khau_hash)=(32) AND datalength(mat_khau_salt)=(16)),
        CONSTRAINT CK_TAI_KHOAN_ten CHECK (len(Trim(ten_dang_nhap))>(0) AND len(Trim(ho_ten))>(0)),
        CONSTRAINT FK_TAI_KHOAN_CHUC_VU FOREIGN KEY (ma_chuc_vu)
            REFERENCES dbo.CHUC_VU (ma_chuc_vu)
    );

    CREATE TABLE dbo.THUONG_HIEU (
        ma_thuong_hieu int IDENTITY(1,1) NOT NULL,
        ten_thuong_hieu nvarchar(100) NOT NULL,
        mo_ta nvarchar(500) NULL,
        trang_thai nvarchar(30) NOT NULL CONSTRAINT DF_THUONG_HIEU_trang_thai DEFAULT (N'DANG_SU_DUNG'),
        CONSTRAINT PK_THUONG_HIEU PRIMARY KEY (ma_thuong_hieu),
        CONSTRAINT UQ_THUONG_HIEU_ten UNIQUE (ten_thuong_hieu)
    );

    CREATE TABLE dbo.DANH_MUC (
        ma_danh_muc int IDENTITY(1,1) NOT NULL,
        ten_danh_muc nvarchar(100) NOT NULL,
        mo_ta nvarchar(500) NULL,
        trang_thai nvarchar(30) NOT NULL CONSTRAINT DF_DANH_MUC_trang_thai DEFAULT (N'DANG_SU_DUNG'),
        CONSTRAINT PK_DANH_MUC PRIMARY KEY (ma_danh_muc),
        CONSTRAINT UQ_DANH_MUC_ten UNIQUE (ten_danh_muc)
    );

    CREATE TABLE dbo.MAU_SAC (
        ma_mau int IDENTITY(1,1) NOT NULL,
        ten_mau nvarchar(50) NOT NULL,
        CONSTRAINT PK_MAU_SAC PRIMARY KEY (ma_mau),
        CONSTRAINT UQ_MAU_SAC_ten UNIQUE (ten_mau)
    );

    CREATE TABLE dbo.RAM (
        ma_ram int IDENTITY(1,1) NOT NULL,
        dung_luong_ram nvarchar(50) NOT NULL,
        CONSTRAINT PK_RAM PRIMARY KEY (ma_ram),
        CONSTRAINT UQ_RAM_dung_luong UNIQUE (dung_luong_ram)
    );

    CREATE TABLE dbo.DUNG_LUONG (
        ma_dung_luong int IDENTITY(1,1) NOT NULL,
        ten_dung_luong nvarchar(50) NOT NULL,
        CONSTRAINT PK_DUNG_LUONG PRIMARY KEY (ma_dung_luong),
        CONSTRAINT UQ_DUNG_LUONG_ten UNIQUE (ten_dung_luong)
    );

    CREATE TABLE dbo.SAN_PHAM (
        ma_sp int IDENTITY(1,1) NOT NULL,
        ma_danh_muc int NOT NULL,
        ten_sp nvarchar(200) NOT NULL,
        thuong_hieu int NOT NULL,
        mo_ta nvarchar(1000) NULL,
        trang_thai nvarchar(30) NOT NULL CONSTRAINT DF_SAN_PHAM_trang_thai DEFAULT (N'DANG_KINH_DOANH'),
        quan_ly_seri bit NOT NULL CONSTRAINT DF_SAN_PHAM_quan_ly_seri DEFAULT (0),
        CONSTRAINT PK_SAN_PHAM PRIMARY KEY (ma_sp),
        CONSTRAINT CK_SAN_PHAM_Ten CHECK (len(ten_sp)>(0)
                AND datalength(ten_sp)=datalength(ltrim(rtrim(ten_sp)))
                AND NOT ten_sp like N'%  %'
                AND NOT ten_sp like ((((N'%['+nchar((9)))+nchar((10)))+nchar((13)))+nchar((160)))+N']%'),
        CONSTRAINT FK_SAN_PHAM_DANH_MUC FOREIGN KEY (ma_danh_muc)
            REFERENCES dbo.DANH_MUC (ma_danh_muc),
        CONSTRAINT FK_SAN_PHAM_THUONG_HIEU FOREIGN KEY (thuong_hieu)
            REFERENCES dbo.THUONG_HIEU (ma_thuong_hieu)
    );

    CREATE TABLE dbo.ANH_SAN_PHAM (
        ma_anh int IDENTITY(1,1) NOT NULL,
        ma_sp int NOT NULL,
        duong_dan_anh nvarchar(500) NOT NULL,
        mo_ta nvarchar(500) NULL,
        la_anh_dai_dien bit NOT NULL CONSTRAINT DF_ANH_SAN_PHAM_la_anh_dai_dien DEFAULT (0),
        CONSTRAINT PK_ANH_SAN_PHAM PRIMARY KEY (ma_anh),
        CONSTRAINT FK_ANH_SAN_PHAM_SAN_PHAM FOREIGN KEY (ma_sp)
            REFERENCES dbo.SAN_PHAM (ma_sp)
    );

    CREATE TABLE dbo.BIEN_THE_SAN_PHAM (
        ma_bien_the int IDENTITY(1,1) NOT NULL,
        ma_sp int NOT NULL,
        ma_mau int NULL,
        ma_dung_luong int NULL,
        ma_ram int NULL,
        gia_ban decimal(18,2) NOT NULL CONSTRAINT DF_BIEN_THE_gia_ban DEFAULT (0),
        so_luong_ton int NOT NULL CONSTRAINT DF_BIEN_THE_so_luong_ton DEFAULT (0),
        trang_thai nvarchar(30) NOT NULL CONSTRAINT DF_BIEN_THE_trang_thai DEFAULT (N'DANG_KINH_DOANH'),
        CONSTRAINT PK_BIEN_THE_SAN_PHAM PRIMARY KEY (ma_bien_the),
        CONSTRAINT UQ_BIEN_THE_SAN_PHAM UNIQUE (ma_sp, ma_mau, ma_dung_luong, ma_ram),
        CONSTRAINT CK_BIEN_THE_gia_ban CHECK (gia_ban>=(0)),
        CONSTRAINT CK_BIEN_THE_so_luong_ton CHECK (so_luong_ton>=(0)),
        CONSTRAINT FK_BIEN_THE_SAN_PHAM_DUNG_LUONG FOREIGN KEY (ma_dung_luong)
            REFERENCES dbo.DUNG_LUONG (ma_dung_luong),
        CONSTRAINT FK_BIEN_THE_SAN_PHAM_MAU_SAC FOREIGN KEY (ma_mau)
            REFERENCES dbo.MAU_SAC (ma_mau),
        CONSTRAINT FK_BIEN_THE_SAN_PHAM_RAM FOREIGN KEY (ma_ram)
            REFERENCES dbo.RAM (ma_ram),
        CONSTRAINT FK_BIEN_THE_SAN_PHAM_SAN_PHAM FOREIGN KEY (ma_sp)
            REFERENCES dbo.SAN_PHAM (ma_sp)
    );

    CREATE TABLE dbo.NHA_CUNG_CAP (
        ma_ncc int IDENTITY(1,1) NOT NULL,
        ten_ncc nvarchar(200) NOT NULL,
        so_dien_thoai nvarchar(30) NULL,
        email nvarchar(150) NULL,
        dia_chi nvarchar(300) NULL,
        trang_thai nvarchar(30) NOT NULL CONSTRAINT DF_NHA_CUNG_CAP_trang_thai DEFAULT (N'DANG_SU_DUNG'),
        ghi_chu nvarchar(500) NULL,
        CONSTRAINT PK_NHA_CUNG_CAP PRIMARY KEY (ma_ncc),
        CONSTRAINT UQ_NHA_CUNG_CAP_ten UNIQUE (ten_ncc)
    );

    CREATE TABLE dbo.PHIEU_NHAP (
        ma_phieu_nhap int IDENTITY(1,1) NOT NULL,
        ma_ncc int NOT NULL,
        ngay_nhap date NOT NULL CONSTRAINT DF_PHIEU_NHAP_ngay_nhap DEFAULT (CONVERT(date,getdate())),
        tong_tien decimal(18,2) NOT NULL CONSTRAINT DF_PHIEU_NHAP_tong_tien DEFAULT (0),
        da_thanh_toan bit NOT NULL CONSTRAINT DF_PHIEU_NHAP_da_thanh_toan DEFAULT (0),
        trang_thai nvarchar(30) NOT NULL CONSTRAINT DF_PHIEU_NHAP_trang_thai DEFAULT (N'NHAP'),
        ghi_chu nvarchar(500) NULL,
        CONSTRAINT PK_PHIEU_NHAP PRIMARY KEY (ma_phieu_nhap),
        CONSTRAINT CK_PHIEU_NHAP_tong_tien CHECK (tong_tien>=(0)),
        CONSTRAINT FK_PHIEU_NHAP_NHA_CUNG_CAP FOREIGN KEY (ma_ncc)
            REFERENCES dbo.NHA_CUNG_CAP (ma_ncc)
    );

    CREATE TABLE dbo.CT_PHIEU_NHAP (
        ma_ct_pn int IDENTITY(1,1) NOT NULL,
        ma_phieu_nhap int NOT NULL,
        ma_bt int NOT NULL,
        so_luong int NOT NULL,
        don_gia_nhap decimal(18,2) NOT NULL,
        thanh_tien AS (CONVERT(decimal(18,2),so_luong*don_gia_nhap)) PERSISTED,
        CONSTRAINT PK_CT_PHIEU_NHAP PRIMARY KEY (ma_ct_pn),
        CONSTRAINT UQ_HS_Nguon_BT UNIQUE (ma_ct_pn, ma_bt),
        CONSTRAINT CK_CT_PHIEU_NHAP_don_gia CHECK (don_gia_nhap>=(0)),
        CONSTRAINT CK_CT_PHIEU_NHAP_so_luong CHECK (so_luong>(0)),
        CONSTRAINT FK_CT_PHIEU_NHAP_BIEN_THE FOREIGN KEY (ma_bt)
            REFERENCES dbo.BIEN_THE_SAN_PHAM (ma_bien_the),
        CONSTRAINT FK_CT_PHIEU_NHAP_PHIEU_NHAP FOREIGN KEY (ma_phieu_nhap)
            REFERENCES dbo.PHIEU_NHAP (ma_phieu_nhap)
    );

    CREATE TABLE dbo.KHACH_HANG (
        ma_kh int IDENTITY(1,1) NOT NULL,
        ten_kh nvarchar(150) NOT NULL,
        so_dien_thoai nvarchar(30) NULL,
        email nvarchar(150) NULL,
        dia_chi nvarchar(300) NULL,
        ghi_chu nvarchar(500) NULL,
        CONSTRAINT PK_KHACH_HANG PRIMARY KEY (ma_kh),
        CONSTRAINT CK_KHACH_HANG_SDT CHECK (so_dien_thoai IS NULL
                OR len(so_dien_thoai)>=(8)
                AND len(so_dien_thoai)<=(15)
                AND NOT (so_dien_thoai) collate Latin1_General_100_BIN2 like N'%[^0-9]%'
                AND datalength(so_dien_thoai)=(2)*len(so_dien_thoai))
    );

    CREATE TABLE dbo.KHUYEN_MAI (
        ma_km int IDENTITY(1,1) NOT NULL,
        ten_km nvarchar(200) NOT NULL,
        loai_km nvarchar(30) NOT NULL,
        gia_tri_km decimal(18,2) NOT NULL,
        ngay_bat_dau date NOT NULL,
        ngay_ket_thuc date NOT NULL,
        mo_ta nvarchar(500) NULL,
        ghi_chu nvarchar(500) NULL,
        CONSTRAINT PK_KHUYEN_MAI PRIMARY KEY (ma_km),
        CONSTRAINT CK_KHUYEN_MAI_gia_tri CHECK (gia_tri_km>=(0) AND (loai_km=N'SO_TIEN' OR gia_tri_km<=(100))),
        CONSTRAINT CK_KHUYEN_MAI_loai CHECK (loai_km=N'SO_TIEN' OR loai_km=N'PHAN_TRAM'),
        CONSTRAINT CK_KHUYEN_MAI_ngay CHECK (ngay_ket_thuc>=ngay_bat_dau)
    );

    CREATE TABLE dbo.CT_KHUYEN_MAI (
        ma_km int NOT NULL,
        ma_sp int NOT NULL,
        CONSTRAINT PK_CT_KHUYEN_MAI PRIMARY KEY (ma_km, ma_sp),
        CONSTRAINT FK_CT_KHUYEN_MAI_KHUYEN_MAI FOREIGN KEY (ma_km)
            REFERENCES dbo.KHUYEN_MAI (ma_km),
        CONSTRAINT FK_CT_KHUYEN_MAI_SAN_PHAM FOREIGN KEY (ma_sp)
            REFERENCES dbo.SAN_PHAM (ma_sp)
    );

    CREATE TABLE dbo.CONG_TY_TAI_CHINH (
        ma_cttc int IDENTITY(1,1) NOT NULL,
        ten_cttc nvarchar(200) NOT NULL,
        so_dien_thoai nvarchar(30) NULL,
        email nvarchar(150) NULL,
        dia_chi nvarchar(300) NULL,
        mo_ta nvarchar(500) NULL,
        trang_thai bit NOT NULL CONSTRAINT DF_CONG_TY_TAI_CHINH_trang_thai DEFAULT (1),
        CONSTRAINT PK_CONG_TY_TAI_CHINH PRIMARY KEY (ma_cttc),
        CONSTRAINT UQ_CONG_TY_TAI_CHINH UNIQUE (ten_cttc),
        CONSTRAINT CK_CONG_TY_TAI_CHINH_ten_cttc CHECK (len(Trim(ten_cttc))>(0))
    );

    CREATE TABLE dbo.HOA_DON (
        ma_hd int IDENTITY(1,1) NOT NULL,
        ma_kh int NULL,
        ngay_lap datetime2(0) NOT NULL CONSTRAINT DF_HOA_DON_ngay_lap DEFAULT (sysdatetime()),
        tong_tien decimal(18,2) NOT NULL CONSTRAINT DF_HOA_DON_tong_tien DEFAULT (0),
        tien_giam decimal(18,2) NOT NULL CONSTRAINT DF_HOA_DON_tien_giam DEFAULT (0),
        trang_thai nvarchar(30) NOT NULL CONSTRAINT DF_HOA_DON_trang_thai DEFAULT (N'NHAP'),
        ngay_xac_nhan datetime2(0) NULL,
        ma_tk_ban int NULL,
        ten_nguoi_ban nvarchar(100) NULL,
        CONSTRAINT PK_HOA_DON PRIMARY KEY (ma_hd),
        CONSTRAINT CK_HOA_DON_NguoiBan CHECK (ma_tk_ban IS NULL
                AND ten_nguoi_ban IS NULL
                OR ma_tk_ban IS NOT NULL
                AND ten_nguoi_ban IS NOT NULL
                AND len(Trim(ten_nguoi_ban))>(0)),
        CONSTRAINT CK_HOA_DON_tien_giam CHECK (tien_giam>=(0) AND tien_giam<=tong_tien),
        CONSTRAINT CK_HOA_DON_tong_tien CHECK (tong_tien>=(0)),
        CONSTRAINT FK_HOA_DON_KHACH_HANG FOREIGN KEY (ma_kh)
            REFERENCES dbo.KHACH_HANG (ma_kh),
        CONSTRAINT FK_HOA_DON_TAI_KHOAN FOREIGN KEY (ma_tk_ban)
            REFERENCES dbo.TAI_KHOAN (ma_tk)
    );

    CREATE TABLE dbo.CT_HOA_DON (
        ma_ct_hd int IDENTITY(1,1) NOT NULL,
        ma_hd int NOT NULL,
        ma_bien_the int NOT NULL,
        so_luong int NOT NULL,
        don_gia_ban decimal(18,2) NOT NULL,
        giam_gia decimal(18,2) NOT NULL CONSTRAINT DF_CT_HOA_DON_giam_gia DEFAULT (0),
        thanh_tien AS (CONVERT(decimal(18,2),so_luong*don_gia_ban-giam_gia)) PERSISTED,
        so_thang_bao_hanh int NULL,
        CONSTRAINT PK_CT_HOA_DON PRIMARY KEY (ma_ct_hd),
        CONSTRAINT CK_CT_HOA_DON_BaoHanh CHECK (so_thang_bao_hanh=(24)
                OR so_thang_bao_hanh=(12)
                OR so_thang_bao_hanh=(6)
                OR so_thang_bao_hanh=(3)
                OR so_thang_bao_hanh=(0)),
        CONSTRAINT CK_CT_HOA_DON_don_gia CHECK (don_gia_ban>=(0)),
        CONSTRAINT CK_CT_HOA_DON_giam_gia CHECK (giam_gia>=(0) AND giam_gia<=so_luong*don_gia_ban),
        CONSTRAINT CK_CT_HOA_DON_so_luong CHECK (so_luong>(0)),
        CONSTRAINT FK_CT_HOA_DON_BIEN_THE FOREIGN KEY (ma_bien_the)
            REFERENCES dbo.BIEN_THE_SAN_PHAM (ma_bien_the),
        CONSTRAINT FK_CT_HOA_DON_HOA_DON FOREIGN KEY (ma_hd)
            REFERENCES dbo.HOA_DON (ma_hd)
    );

    CREATE TABLE dbo.THANH_TOAN (
        ma_thanh_toan int IDENTITY(1,1) NOT NULL,
        ma_hd int NOT NULL,
        ma_cttc int NULL,
        phuong_thuc nvarchar(20) NOT NULL,
        so_tien decimal(18,2) NOT NULL,
        ma_giao_dich nvarchar(80) NULL,
        ngay_thanh_toan datetime2(0) NOT NULL CONSTRAINT DF_THANH_TOAN_ngay_thanh_toan DEFAULT (sysdatetime()),
        trang_thai nvarchar(20) NOT NULL,
        ghi_chu nvarchar(600) NULL,
        CONSTRAINT PK_THANH_TOAN PRIMARY KEY (ma_thanh_toan),
        CONSTRAINT CK_THANH_TOAN_so_tien CHECK (so_tien>(0)),
        CONSTRAINT CK_THANH_TOAN_trang_thai CHECK (trang_thai='DA_HUY'
                OR trang_thai='THAT_BAI'
                OR trang_thai='CHO_XAC_NHAN'
                OR trang_thai='THANH_CONG'),
        CONSTRAINT CK_HS_Partner CHECK (phuong_thuc='TRA_GOP'
                AND ma_cttc IS NOT NULL
                OR (phuong_thuc='CHUA_RO'
                OR phuong_thuc='QR'
                OR phuong_thuc='CHUYEN_KHOAN'
                OR phuong_thuc='TIEN_MAT')
                AND ma_cttc IS NULL),
        CONSTRAINT CK_HS_Reference CHECK ((phuong_thuc='QR'
                OR phuong_thuc='CHUYEN_KHOAN')
                AND ma_giao_dich IS NOT NULL
                AND len(Trim(ma_giao_dich))>(0)
                OR phuong_thuc='CHUA_RO'
                AND trang_thai='THANH_CONG'
                AND ma_giao_dich IS NULL
                AND isnull(ghi_chu,'')=N'Bản 08 · Trả trước'
                OR phuong_thuc='CHUYEN_KHOAN'
                AND trang_thai='THANH_CONG'
                AND ma_giao_dich IS NULL
                AND isnull(ghi_chu,'')=N'Bản 08 · Không lưu mã ngân hàng'
                OR (phuong_thuc='TRA_GOP'
                OR phuong_thuc='TIEN_MAT')
                AND ma_giao_dich IS NULL),
        CONSTRAINT FK_THANH_TOAN_CONG_TY_TAI_CHINH FOREIGN KEY (ma_cttc)
            REFERENCES dbo.CONG_TY_TAI_CHINH (ma_cttc),
        CONSTRAINT FK_THANH_TOAN_HOA_DON FOREIGN KEY (ma_hd)
            REFERENCES dbo.HOA_DON (ma_hd)
    );

    CREATE TABLE dbo.THIET_BI (
        ma_seri nvarchar(100) NOT NULL,
        ma_bien_the int NOT NULL,
        ma_ct_hd int NULL,
        ngay_bat_dau_bao_hanh date NULL,
        ngay_ket_thuc_bao_hanh date NULL,
        trang_thai nvarchar(30) NOT NULL CONSTRAINT DF_THIET_BI_trang_thai DEFAULT (N'TON_KHO'),
        ma_ct_pn int NULL,
        CONSTRAINT PK_THIET_BI PRIMARY KEY (ma_seri),
        CONSTRAINT CK_THIET_BI_thoi_han_bao_hanh CHECK (ngay_ket_thuc_bao_hanh IS NULL
                OR ngay_bat_dau_bao_hanh IS NULL
                OR ngay_ket_thuc_bao_hanh>=ngay_bat_dau_bao_hanh),
        CONSTRAINT FK_HS_TB_Nguon FOREIGN KEY (ma_ct_pn, ma_bien_the)
            REFERENCES dbo.CT_PHIEU_NHAP (ma_ct_pn, ma_bt),
        CONSTRAINT FK_THIET_BI_BIEN_THE FOREIGN KEY (ma_bien_the)
            REFERENCES dbo.BIEN_THE_SAN_PHAM (ma_bien_the),
        CONSTRAINT FK_THIET_BI_CT_HOA_DON FOREIGN KEY (ma_ct_hd)
            REFERENCES dbo.CT_HOA_DON (ma_ct_hd)
    );

    CREATE TABLE dbo.PHIEU_BAO_HANH (
        ma_phieu_bh int IDENTITY(1,1) NOT NULL,
        ma_seri nvarchar(100) NOT NULL,
        ngay_tiep_nhan date NOT NULL CONSTRAINT DF_PHIEU_BAO_HANH_ngay_tiep_nhan DEFAULT (CONVERT(date,getdate())),
        ngay_hen_tra date NULL,
        ngay_tra date NULL,
        mo_ta_loi nvarchar(1000) NOT NULL,
        noi_dung_xu_ly nvarchar(1000) NULL,
        trang_thai nvarchar(30) NOT NULL CONSTRAINT DF_PHIEU_BAO_HANH_trang_thai DEFAULT (N'TIEP_NHAN'),
        ghi_chu nvarchar(500) NULL,
        CONSTRAINT PK_PHIEU_BAO_HANH PRIMARY KEY (ma_phieu_bh),
        CONSTRAINT CK_PHIEU_BAO_HANH_ngay_hen CHECK (ngay_hen_tra IS NULL OR ngay_hen_tra>=ngay_tiep_nhan),
        CONSTRAINT CK_PHIEU_BAO_HANH_ngay_tra CHECK (ngay_tra IS NULL OR ngay_tra>=ngay_tiep_nhan),
        CONSTRAINT FK_PHIEU_BAO_HANH_THIET_BI FOREIGN KEY (ma_seri)
            REFERENCES dbo.THIET_BI (ma_seri)
    );

    -- Chỉ mục tra cứu và kiểm soát trùng lặp.
    CREATE INDEX IX_SAN_PHAM_ten_sp ON dbo.SAN_PHAM (ten_sp);
    CREATE UNIQUE INDEX UX_SAN_PHAM_Ten ON dbo.SAN_PHAM (thuong_hieu, ma_danh_muc, ten_sp);
    CREATE INDEX IX_BIEN_THE_SAN_PHAM_ma_sp ON dbo.BIEN_THE_SAN_PHAM (ma_sp);
    CREATE INDEX IX_PHIEU_NHAP_ngay_nhap ON dbo.PHIEU_NHAP (ngay_nhap, trang_thai);
    CREATE UNIQUE INDEX UX_KHACH_HANG_SDT ON dbo.KHACH_HANG (so_dien_thoai) WHERE (so_dien_thoai IS NOT NULL);
    CREATE INDEX IX_HOA_DON_ngay_lap ON dbo.HOA_DON (ngay_lap, trang_thai);
    CREATE INDEX IX_HS_Payment_Company ON dbo.THANH_TOAN (ma_cttc);
    CREATE INDEX IX_HS_Payment_Invoice ON dbo.THANH_TOAN (ma_hd);
    CREATE INDEX IX_HS_Payment_Period ON dbo.THANH_TOAN (trang_thai, ngay_thanh_toan) INCLUDE (so_tien, phuong_thuc, ma_cttc);
    CREATE UNIQUE INDEX UX_HS_Payment_Reference ON dbo.THANH_TOAN (ma_giao_dich) WHERE (ma_giao_dich IS NOT NULL);
    CREATE INDEX IX_THIET_BI_ma_bien_the_trang_thai ON dbo.THIET_BI (ma_bien_the, trang_thai);
    CREATE INDEX IX_PHIEU_BAO_HANH_ma_seri ON dbo.PHIEU_BAO_HANH (ma_seri, trang_thai);

    -- Chặn thu vượt số phải trả khi thay đổi giao dịch hoặc giá trị hóa đơn.
    -- Chạy từng CREATE TRIGGER trong lô riêng, cùng giao dịch tạo bảng.

    EXEC sys.sp_executesql N'
        CREATE TRIGGER dbo.TR_HS_HoaDon_GioiHanThu ON dbo.HOA_DON
        AFTER UPDATE AS
        BEGIN
            SET NOCOUNT ON;
            IF NOT (UPDATE(tong_tien) OR UPDATE(tien_giam)) RETURN;
            IF EXISTS (
                SELECT 1 FROM inserted h
                WHERE (SELECT SUM(p.so_tien) FROM dbo.THANH_TOAN p WITH (HOLDLOCK)
                       WHERE p.ma_hd=h.ma_hd AND p.trang_thai=N''THANH_CONG'') > h.tong_tien-h.tien_giam)
                THROW 51323, N''Số tiền đã nhận vượt số phải trả.'', 1;
        END;';

    EXEC sys.sp_executesql N'
        CREATE TRIGGER dbo.TR_HS_ThanhToan_GioiHanThu ON dbo.THANH_TOAN
        AFTER INSERT, UPDATE AS
        BEGIN
            SET NOCOUNT ON;
            IF EXISTS (
                SELECT 1 FROM (SELECT DISTINCT ma_hd FROM inserted WHERE trang_thai=N''THANH_CONG'') i
                JOIN dbo.HOA_DON h WITH (UPDLOCK,HOLDLOCK) ON h.ma_hd=i.ma_hd
                WHERE (SELECT SUM(p.so_tien) FROM dbo.THANH_TOAN p WITH (HOLDLOCK)
                       WHERE p.ma_hd=h.ma_hd AND p.trang_thai=N''THANH_CONG'') > h.tong_tien-h.tien_giam)
                THROW 51323, N''Số tiền đã nhận vượt số phải trả.'', 1;
        END;';

    -- Hai chức vụ bắt buộc để khởi tạo tài khoản quản lý ngay cả khi bỏ qua dữ liệu mẫu.
    INSERT dbo.CHUC_VU (ma_chuc_vu, ten_chuc_vu)
    VALUES ('QUAN_LY', N'Quản lý'), ('NHAN_VIEN', N'Nhân viên');

    COMMIT;
    PRINT N'Đã tạo 22 bảng, các ràng buộc, chỉ mục và trigger của HungShop.';
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK;
    THROW;
END CATCH;
GO
