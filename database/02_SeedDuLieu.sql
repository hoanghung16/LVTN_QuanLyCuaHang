-- HungShop | Dữ liệu mẫu tùy chọn cho cửa hàng trống sau 01_TaoCSDL.sql.
-- Tất cả thông tin liên hệ, chứng từ, giá và số sê-ri đều là giả lập.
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
    THROW 51200, N'Hãy chọn đúng CSDL cửa hàng.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    -- Không trộn dữ liệu minh họa với dữ liệu cửa hàng có sẵn.
    IF EXISTS (SELECT 1 FROM dbo.CONG_TY_TAI_CHINH WITH (TABLOCKX, HOLDLOCK))
        OR EXISTS (SELECT 1 FROM dbo.THUONG_HIEU WITH (TABLOCKX, HOLDLOCK))
        OR EXISTS (SELECT 1 FROM dbo.DANH_MUC WITH (TABLOCKX, HOLDLOCK))
        OR EXISTS (SELECT 1 FROM dbo.MAU_SAC WITH (TABLOCKX, HOLDLOCK))
        OR EXISTS (SELECT 1 FROM dbo.RAM WITH (TABLOCKX, HOLDLOCK))
        OR EXISTS (SELECT 1 FROM dbo.DUNG_LUONG WITH (TABLOCKX, HOLDLOCK))
        OR EXISTS (SELECT 1 FROM dbo.NHA_CUNG_CAP WITH (TABLOCKX, HOLDLOCK))
        OR EXISTS (SELECT 1 FROM dbo.KHACH_HANG WITH (TABLOCKX, HOLDLOCK))
        OR EXISTS (SELECT 1 FROM dbo.HOA_DON WITH (TABLOCKX, HOLDLOCK))
        OR EXISTS (SELECT 1 FROM dbo.KHUYEN_MAI WITH (TABLOCKX, HOLDLOCK))
    BEGIN
        PRINT N'Cửa hàng đã có dữ liệu. Bỏ qua bước nạp dữ liệu mẫu.';
        COMMIT;
        RETURN;
    END;

    -- Trừ một giây để khi làm tròn về datetime2(0), giờ xác nhận không nằm trong tương lai.
    DECLARE @nay datetime2(0) = DATEADD(second,-1,SYSDATETIME());
    DECLARE @homNay date = CONVERT(date, @nay);

    INSERT dbo.CONG_TY_TAI_CHINH (ten_cttc) VALUES (N'Home Credit'), (N'HD SAISON');

    INSERT dbo.NHA_CUNG_CAP (ten_ncc, so_dien_thoai, email, dia_chi) VALUES
        (N'Công ty TNHH Phân phối Minh Phát', '02873024168', 'kho@minhphat.example', N'Bình Thạnh, TP.HCM'),
        (N'Công ty Cổ phần Công nghệ An Khang', '02873035927', 'donhang@ankhang.example', N'Tân Bình, TP.HCM'),
        (N'Công ty TNHH Thiết bị số Nam Việt', '02927308536', 'kinhdoanh@namviet.example', N'Ninh Kiều, Cần Thơ'),
        (N'Công ty TNHH Phụ kiện Gia Hưng', '02927304695', 'phanphoi@giahung.example', N'Cái Răng, Cần Thơ');

    INSERT dbo.KHACH_HANG (ten_kh, so_dien_thoai, dia_chi) VALUES
        (N'Nguyễn Minh Quân', '0903814627', N'Ninh Kiều, Cần Thơ'),
        (N'Trần Hoài An', '0936428517', N'Bình Thủy, Cần Thơ'),
        (N'Lê Thảo Vy', '0837251639', N'Cái Răng, Cần Thơ'),
        (N'Võ Quốc Bảo', '0973168254', N'Ô Môn, Cần Thơ'),
        (N'Phạm Đức Huy', '0914627583', N'Long Xuyên, An Giang'),
        (N'Đỗ Thanh Trúc', '0968527314', N'Ninh Kiều, Cần Thơ'),
        (N'Bùi Gia Hân', '0386124975', N'Bình Thủy, Cần Thơ'),
        (N'Huỳnh Như Ý', '0851637429', N'Phong Điền, Cần Thơ'),
        (N'Ngô Tuấn Kiệt', '0793852614', N'Cái Răng, Cần Thơ'),
        (N'Trương Ngọc Mai', '0346275819', N'Bình Minh, Vĩnh Long'),
        (N'Đặng Anh Thư', '0895741362', N'Ninh Kiều, Cần Thơ'),
        (N'Phan Hữu Phước', '0702386491', N'Ô Môn, Cần Thơ'),
        (N'Nguyễn Khánh Linh', '0917835462', N'Bình Thủy, Cần Thơ'),
        (N'Trần Nhật Minh', '0364291587', N'Ninh Kiều, Cần Thơ'),
        (N'Lý Thành Đạt', '0786412539', N'Phong Điền, Cần Thơ'),
        (N'Vũ Quỳnh Chi', '0938564172', N'Cái Răng, Cần Thơ'),
        (N'Mai Hoàng Nam', '0842736195', N'Thốt Nốt, Cần Thơ'),
        (N'Lê Bích Ngọc', '0982651743', N'Bình Minh, Vĩnh Long'),
        (N'Cao Hải Đăng', '0375419286', N'Ninh Kiều, Cần Thơ'),
        (N'Hồ Mỹ Duyên', '0813495267', N'Bình Thủy, Cần Thơ'),
        (N'Võ Phương Nhi', '0948326715', N'Long Xuyên, An Giang'),
        (N'Nguyễn Trọng Nghĩa', '0396812574', N'Phong Điền, Cần Thơ'),
        (N'Đinh Kim Oanh', '0763582149', N'Cái Răng, Cần Thơ'),
        (N'Phạm Minh Khoa', '0905782361', N'Ô Môn, Cần Thơ'),
        (N'Dương Ánh Tuyết', '0885413962', N'Ninh Kiều, Cần Thơ'),
        (N'Lâm Anh Dũng', '0326584971', N'Bình Thủy, Cần Thơ'),
        (N'Tạ Khánh Ngân', '0931786254', N'Thốt Nốt, Cần Thơ'),
        (N'Bùi Trung Hiếu', '0774926315', N'Ninh Kiều, Cần Thơ'),
        (N'Tô Thu Hà', '0352789416', N'Cái Răng, Cần Thơ'),
        (N'Ngô Văn Phúc', '0829753164', N'Bình Minh, Vĩnh Long');

    -- Mỗi dòng là một cấu hình. Tiền tố lô chỉ có ở hàng theo dõi từng thiết bị.
    DECLARE @hang TABLE (
        stt int PRIMARY KEY, hang nvarchar(50), nhom nvarchar(50), ten nvarchar(100),
        mau nvarchar(30), ram nvarchar(10), bo_nho nvarchar(10), gia_nhap int, gia_ban int,
        sl int, lo varchar(8), nha_cung_cap varchar(12), bt int
    );
    INSERT @hang (stt, hang, nhom, ten, mau, ram, bo_nho, gia_nhap, gia_ban, sl, lo, nha_cung_cap) VALUES
        (1, 'Apple', N'Điện thoại', 'iPhone 15', N'Đen', '6GB', '128GB', 13500000, 15490000, 12, 'F2L7K6PA', '02873024168'),
        (2, 'Apple', N'Điện thoại', 'iPhone 15', N'Hồng', '6GB', '256GB', 16000000, 17990000, 8, 'F2L8M3QC', '02873024168'),
        (3, 'Apple', N'Điện thoại', 'iPhone 16', N'Xanh lưu ly', '8GB', '128GB', 17100000, 19490000, 10, 'G9T5D2HJ', '02873024168'),
        (4, 'Samsung', N'Điện thoại', 'Samsung Galaxy S24', N'Xám', '8GB', '256GB', 12900000, 14990000, 9, 'R5CX8K2L', '02873035927'),
        (5, 'Samsung', N'Điện thoại', 'Samsung Galaxy A55 5G', N'Xanh đậm', '8GB', '128GB', 6900000, 7990000, 14, 'R7AW3J6N', '02873035927'),
        (6, 'Samsung', N'Điện thoại', 'Samsung Galaxy A55 5G', N'Tím', '8GB', '256GB', 7600000, 8690000, 5, 'R7BV4P9V', '02873035927'),
        (7, 'Xiaomi', N'Điện thoại', 'Redmi Note 13', N'Đen', '6GB', '128GB', 3490000, 4190000, 16, 'XM4N7A3C', '02927308536'),
        (8, 'OPPO', N'Điện thoại', 'OPPO Reno12 5G', N'Bạc', '12GB', '256GB', 8990000, 10490000, 9, 'CN6B5Q8S', '02927308536'),
        (9, 'vivo', N'Điện thoại', 'vivo V30 5G', N'Xanh ngọc', '12GB', '512GB', 9690000, 11490000, 7, 'VN7J2W9F', '02927308536'),
        (10, 'Xiaomi', N'Điện thoại', 'Xiaomi 14T', N'Xám', '12GB', '256GB', 8650000, 9990000, 11, 'XM9L1V7K', '02927308536'),
        (11, 'Apple', N'Tai nghe', 'AirPods 4', N'Trắng', NULL, NULL, 2550000, 3190000, 10, 'H8QD9C5T', '02873024168'),
        (12, 'Samsung', N'Tai nghe', 'Galaxy Buds FE', N'Đen', NULL, NULL, 960000, 1290000, 8, 'RF4Z3M8D', '02873035927'),
        (13, 'Anker', N'Củ sạc', N'Củ sạc Anker Nano 20W', N'Trắng', NULL, NULL, 195000, 290000, 24, NULL, '02927304695'),
        (14, 'UGREEN', N'Cáp sạc', N'Cáp UGREEN USB-C 60W 1 m', N'Đen', NULL, NULL, 85000, 149000, 30, NULL, '02927304695'),
        (15, 'Spigen', N'Ốp lưng', N'Ốp lưng Spigen Ultra Hybrid cho iPhone 15', N'Trong suốt', NULL, NULL, 290000, 449000, 10, NULL, '02927304695'),
        (16, 'Anker', N'Phụ kiện', N'Pin dự phòng Anker Zolo 10.000 mAh', N'Đen', NULL, NULL, 410000, 590000, 17, NULL, '02927304695');

    INSERT dbo.THUONG_HIEU (ten_thuong_hieu) SELECT DISTINCT hang FROM @hang;
    INSERT dbo.DANH_MUC (ten_danh_muc) SELECT DISTINCT nhom FROM @hang;
    INSERT dbo.MAU_SAC (ten_mau) SELECT DISTINCT mau FROM @hang;
    INSERT dbo.RAM (dung_luong_ram) SELECT DISTINCT ram FROM @hang WHERE ram IS NOT NULL;
    INSERT dbo.DUNG_LUONG (ten_dung_luong) SELECT DISTINCT bo_nho FROM @hang WHERE bo_nho IS NOT NULL;
    INSERT dbo.SAN_PHAM (ma_danh_muc, ten_sp, thuong_hieu, quan_ly_seri)
    SELECT DISTINCT d.ma_danh_muc, h.ten, t.ma_thuong_hieu, IIF(h.lo IS NULL, 0, 1)
    FROM @hang h JOIN dbo.DANH_MUC d ON d.ten_danh_muc=h.nhom JOIN dbo.THUONG_HIEU t ON t.ten_thuong_hieu=h.hang;

    INSERT dbo.BIEN_THE_SAN_PHAM (ma_sp, ma_mau, ma_ram, ma_dung_luong, gia_ban, so_luong_ton)
    SELECT s.ma_sp, m.ma_mau, r.ma_ram, d.ma_dung_luong, h.gia_ban, h.sl
    FROM @hang h JOIN dbo.SAN_PHAM s ON s.ten_sp=h.ten JOIN dbo.MAU_SAC m ON m.ten_mau=h.mau
    LEFT JOIN dbo.RAM r ON r.dung_luong_ram=h.ram LEFT JOIN dbo.DUNG_LUONG d ON d.ten_dung_luong=h.bo_nho;

    UPDATE h SET bt=b.ma_bien_the
    FROM @hang h JOIN dbo.SAN_PHAM s ON s.ten_sp=h.ten JOIN dbo.MAU_SAC m ON m.ten_mau=h.mau
    LEFT JOIN dbo.RAM r ON r.dung_luong_ram=h.ram LEFT JOIN dbo.DUNG_LUONG d ON d.ten_dung_luong=h.bo_nho
    JOIN dbo.BIEN_THE_SAN_PHAM b ON b.ma_sp=s.ma_sp AND b.ma_mau=m.ma_mau
        AND ISNULL(b.ma_ram,0)=ISNULL(r.ma_ram,0) AND ISNULL(b.ma_dung_luong,0)=ISNULL(d.ma_dung_luong,0);
    IF EXISTS (SELECT 1 FROM @hang WHERE bt IS NULL)
        THROW 51203, N'Không xác định được biến thể cho lô nhập.', 1;

    INSERT dbo.PHIEU_NHAP (ma_ncc, ngay_nhap, tong_tien, da_thanh_toan, trang_thai, ghi_chu)
    SELECT n.ma_ncc, DATEADD(day, -55+MIN(h.stt), @homNay), SUM(h.sl*h.gia_nhap), 1, 'DA_XAC_NHAN',
           CASE WHEN MIN(h.stt)=13 THEN N'Nhập phụ kiện cho quầy bán lẻ' ELSE N'Đã đối chiếu sê-ri khi nhận hàng' END
    FROM @hang h JOIN dbo.NHA_CUNG_CAP n ON n.so_dien_thoai=h.nha_cung_cap GROUP BY n.ma_ncc;

    INSERT dbo.CT_PHIEU_NHAP (ma_phieu_nhap, ma_bt, so_luong, don_gia_nhap)
    SELECT p.ma_phieu_nhap, h.bt, h.sl, h.gia_nhap
    FROM @hang h JOIN dbo.NHA_CUNG_CAP n ON n.so_dien_thoai=h.nha_cung_cap
    JOIN dbo.PHIEU_NHAP p ON p.ma_ncc=n.ma_ncc;

    DECLARE @maxSl int = (SELECT MAX(sl) FROM @hang);
    ;WITH so AS (SELECT 1 AS i UNION ALL SELECT i+1 FROM so WHERE i < @maxSl)
    INSERT dbo.THIET_BI (ma_seri, ma_bien_the, ma_ct_pn)
    SELECT h.lo + RIGHT('0000'+CONVERT(varchar(4), so.i),4), h.bt, c.ma_ct_pn
    FROM @hang h JOIN dbo.CT_PHIEU_NHAP c ON c.ma_bt=h.bt JOIN so ON so.i<=h.sl WHERE h.lo IS NOT NULL;

    -- Phiếu chưa xác nhận không tăng tồn và không cấp sê-ri.
    INSERT dbo.PHIEU_NHAP (ma_ncc, ngay_nhap, tong_tien, trang_thai, ghi_chu)
    SELECT n.ma_ncc, @homNay, h.gia_nhap*6, x.trang_thai, x.ly_do
    FROM (VALUES (6, 'NHAP', N'Đang chờ giao thêm máy màu tím'),
                 (12, 'DA_HUY', N'Nhà cung cấp báo hết hàng')) x(stt,trang_thai,ly_do)
    JOIN @hang h ON h.stt=x.stt JOIN dbo.NHA_CUNG_CAP n ON n.so_dien_thoai=h.nha_cung_cap;
    INSERT dbo.CT_PHIEU_NHAP (ma_phieu_nhap, ma_bt, so_luong, don_gia_nhap)
    SELECT p.ma_phieu_nhap, h.bt, 6, h.gia_nhap FROM dbo.PHIEU_NHAP p
    JOIN @hang h ON (p.trang_thai='NHAP' AND h.stt=6) OR (p.trang_thai='DA_HUY' AND h.stt=12);

    INSERT dbo.KHUYEN_MAI (ten_km, loai_km, gia_tri_km, ngay_bat_dau, ngay_ket_thuc) VALUES
        (N'Ưu đãi dòng Galaxy A', 'SO_TIEN', 300000, DATEADD(day,-35,@homNay), DATEADD(day,7,@homNay)),
        (N'Tuần lễ phụ kiện Anker', 'PHAN_TRAM', 10, DATEADD(day,-21,@homNay), DATEADD(day,-15,@homNay)),
        (N'Âm thanh di động', 'PHAN_TRAM', 5, DATEADD(day,3,@homNay), DATEADD(day,12,@homNay));
    INSERT dbo.CT_KHUYEN_MAI (ma_km, ma_sp)
    SELECT k.ma_km, s.ma_sp FROM dbo.KHUYEN_MAI k CROSS JOIN dbo.SAN_PHAM s
    WHERE (k.ten_km=N'Ưu đãi dòng Galaxy A' AND s.ten_sp=N'Samsung Galaxy A55 5G')
       OR (k.ten_km=N'Tuần lễ phụ kiện Anker' AND s.ten_sp LIKE N'%Anker%')
       OR (k.ten_km=N'Âm thanh di động' AND s.ten_sp IN ('AirPods 4','Galaxy Buds FE'));

    -- Ba lượt bán, mỗi lượt 10 điện thoại, 4 tai nghe và 6 đơn phụ kiện.
    DECLARE @khach TABLE (stt int PRIMARY KEY, ma_kh int);
    INSERT @khach SELECT ROW_NUMBER() OVER (ORDER BY ma_kh), ma_kh FROM dbo.KHACH_HANG;
    DECLARE @i int=1, @viTri int, @stt int, @bt int, @sl int, @gia int, @giam int, @tong int,
            @luc datetime2(0), @pt varchar(20), @hd int, @ct int, @seri varchar(12), @thang int,
            @traTruoc int, @doiTacNhan datetime2(0);
    WHILE @i<=60
    BEGIN
        SET @viTri=(@i*7)%20+1;
        SET @stt=CASE @viTri WHEN 17 THEN 11 WHEN 18 THEN 12 WHEN 19 THEN 13 WHEN 20 THEN 14 ELSE @viTri END;
        SET @luc=CASE WHEN @i=60 THEN @nay ELSE
            DATEADD(minute, 540+(@i*137)%620, CONVERT(datetime2, DATEADD(day,-((61-@i)/2),@homNay))) END;
        SELECT @bt=bt, @gia=gia_ban, @thang=IIF(lo IS NULL,0,12) FROM @hang WHERE stt=@stt;
        SET @sl=IIF(@viTri IN (19,20),2,1);
        SET @giam=COALESCE((
            SELECT CASE k.loai_km WHEN 'SO_TIEN' THEN k.gia_tri_km ELSE @gia*k.gia_tri_km/100 END
            FROM dbo.KHUYEN_MAI k JOIN dbo.CT_KHUYEN_MAI c ON c.ma_km=k.ma_km
            JOIN dbo.BIEN_THE_SAN_PHAM b ON b.ma_sp=c.ma_sp
            WHERE b.ma_bien_the=@bt AND CONVERT(date,@luc) BETWEEN k.ngay_bat_dau AND k.ngay_ket_thuc
        ),0)*@sl;
        SET @tong=@gia*@sl-@giam;
        SET @pt=CASE WHEN @stt IN (1,4,8) THEN 'TRA_GOP' WHEN @i%2=0 THEN 'CHUYEN_KHOAN' ELSE 'TIEN_MAT' END;

        INSERT dbo.HOA_DON (ma_kh, ngay_lap, ngay_xac_nhan, trang_thai, tong_tien, tien_giam)
        SELECT ma_kh, DATEADD(minute,-4,@luc), @luc, 'DA_XAC_NHAN', @gia*@sl, @giam
        FROM @khach WHERE stt=(@i-1)%30+1;
        SET @hd=SCOPE_IDENTITY();

        IF @pt='TRA_GOP'
        BEGIN
            SET @traTruoc=ROUND(@tong*0.3,-5);
            SET @doiTacNhan=DATEADD(day,2,@luc);
            INSERT dbo.THANH_TOAN (ma_hd, phuong_thuc, so_tien, ngay_thanh_toan, trang_thai, ghi_chu)
            VALUES (@hd, 'TIEN_MAT', @traTruoc, @luc, 'THANH_CONG', N'Trả trước');

            INSERT dbo.THANH_TOAN (ma_hd, ma_cttc, phuong_thuc, so_tien, ngay_thanh_toan, trang_thai)
            SELECT @hd, ma_cttc, @pt, @tong-@traTruoc,
                   IIF(@doiTacNhan<=@nay, @doiTacNhan, @luc),
                   IIF(@doiTacNhan<=@nay, 'THANH_CONG', 'CHO_XAC_NHAN')
            FROM dbo.CONG_TY_TAI_CHINH WHERE ten_cttc=IIF(@i%2=0,N'Home Credit',N'HD SAISON');
        END
        ELSE
            INSERT dbo.THANH_TOAN (ma_hd, phuong_thuc, so_tien, ma_giao_dich, ngay_thanh_toan, trang_thai)
            VALUES (@hd, @pt, @tong, IIF(@pt='CHUYEN_KHOAN', CONCAT('DEMO-',@hd), NULL), @luc, 'THANH_CONG');

        INSERT dbo.CT_HOA_DON (ma_hd,ma_bien_the,so_luong,don_gia_ban,giam_gia,so_thang_bao_hanh)
        VALUES (@hd,@bt,@sl,@gia,@giam,@thang);
        SET @ct=SCOPE_IDENTITY();
        UPDATE dbo.BIEN_THE_SAN_PHAM SET so_luong_ton=so_luong_ton-@sl WHERE ma_bien_the=@bt;
        IF @thang>0
        BEGIN
            SELECT @seri=MIN(ma_seri) FROM dbo.THIET_BI WHERE ma_bien_the=@bt AND trang_thai='TON_KHO';
            IF @seri IS NULL THROW 51201, N'Không đủ thiết bị có sê-ri để bán.', 1;
            UPDATE dbo.THIET_BI SET ma_ct_hd=@ct, trang_thai='DA_BAN',
                ngay_bat_dau_bao_hanh=@luc, ngay_ket_thuc_bao_hanh=DATEADD(month,@thang,@luc)
            WHERE ma_seri=@seri;

            INSERT dbo.PHIEU_BAO_HANH (ma_seri,ngay_tiep_nhan,ngay_hen_tra,ngay_tra,mo_ta_loi,noi_dung_xu_ly,trang_thai)
            SELECT @seri, DATEADD(day,-tu,@homNay), DATEADD(day,5-tu,@homNay), DATEADD(day,-tra,@homNay), loi, xu_ly, tt
            FROM (VALUES
                (1, 14, 11, N'Máy mất kết nối Wi-Fi', N'Đã cập nhật phần mềm và kiểm tra kết nối', 'DA_TRA'),
                (3, 8, 5, N'Loa thoại nhỏ', N'Đã vệ sinh lưới loa và kiểm tra cuộc gọi', 'DA_TRA'),
                (6, 3, NULL, N'Sạc chập chờn', N'Đã thay cụm chân sạc, chờ khách đến nhận', 'DA_XU_LY'),
                (9, 2, NULL, N'Camera khó lấy nét', N'Đang kiểm tra cụm camera sau', 'DANG_XU_LY'),
                (12, 0, NULL, N'Màn hình nhấp nháy khi giảm độ sáng', NULL, 'TIEP_NHAN')
            ) w(so,tu,tra,loi,xu_ly,tt) WHERE w.so=@i;
        END;
        SET @i+=1;
    END;
    UPDATE t SET trang_thai='DANG_BAO_HANH' FROM dbo.THIET_BI t
    JOIN dbo.PHIEU_BAO_HANH p ON p.ma_seri=t.ma_seri WHERE p.trang_thai IN ('TIEP_NHAN','DANG_XU_LY','DA_XU_LY');

    -- Nháp và đơn hủy chỉ chứa phụ kiện, không giữ máy hay trừ tồn.
    INSERT dbo.HOA_DON (ma_kh,ngay_lap,tong_tien,trang_thai)
    SELECT k.ma_kh,@nay,h.gia_ban,IIF(h.stt=14,'NHAP','DA_HUY')
    FROM @hang h JOIN @khach k ON k.stt=h.stt WHERE h.stt IN (14,16);
    INSERT dbo.CT_HOA_DON (ma_hd,ma_bien_the,so_luong,don_gia_ban,so_thang_bao_hanh)
    SELECT d.ma_hd,h.bt,1,h.gia_ban,0 FROM dbo.HOA_DON d JOIN @hang h
        ON (d.trang_thai='NHAP' AND h.stt=14) OR (d.trang_thai='DA_HUY' AND h.stt=16);

    IF EXISTS (
        SELECT 1 FROM @hang h JOIN dbo.BIEN_THE_SAN_PHAM b ON b.ma_bien_the=h.bt
        OUTER APPLY (SELECT SUM(c.so_luong) sl FROM dbo.CT_HOA_DON c JOIN dbo.HOA_DON d ON d.ma_hd=c.ma_hd
                     WHERE c.ma_bien_the=h.bt AND d.trang_thai='DA_XAC_NHAN') ban
        OUTER APPLY (SELECT COUNT(*) sl, SUM(IIF(t.trang_thai='TON_KHO',1,0)) ton
                     FROM dbo.THIET_BI t WHERE t.ma_bien_the=h.bt) may
        WHERE b.so_luong_ton<>h.sl-COALESCE(ban.sl,0) OR (h.lo IS NULL AND may.sl<>0)
           OR (h.lo IS NOT NULL AND (may.sl<>h.sl OR may.ton<>b.so_luong_ton))
    ) OR EXISTS (SELECT 1 FROM dbo.THIET_BI WHERE LEN(ma_seri)<>12 OR ma_ct_pn IS NULL)
      OR (SELECT COUNT(*) FROM dbo.HOA_DON WHERE trang_thai='DA_XAC_NHAN')<>60
      OR EXISTS (
          SELECT 1 FROM dbo.HOA_DON d
          WHERE d.trang_thai='DA_XAC_NHAN' AND d.tong_tien-d.tien_giam <>
              (SELECT COALESCE(SUM(p.so_tien),0) FROM dbo.THANH_TOAN p WHERE p.ma_hd=d.ma_hd)
      )
      OR (SELECT COUNT(*) FROM dbo.PHIEU_BAO_HANH)<>5
        THROW 51202, N'Dữ liệu nhập, bán, tồn hoặc bảo hành chưa khớp.', 1;

    COMMIT;
    PRINT N'Đã nạp dữ liệu mẫu cửa hàng.';
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK;
    THROW;
END CATCH;
GO
