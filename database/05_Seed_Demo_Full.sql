/* Seed demo v1 - SQL Server. Chọn đúng server của ứng dụng rồi chạy toàn bộ file.
   Không xóa/sửa dữ liệu cũ. Chạy lại sẽ bỏ qua toàn bộ bộ mẫu đã tạo.
   Không tạo ảnh giả; sản phẩm dùng ảnh mặc định của ứng dụng.
   Không chạy đồng thời ứng dụng trong lúc seed. */
USE [QuanLyCuaHangDienThoai];
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @lock int;
    EXEC @lock = sys.sp_getapplock @Resource=N'HungShop.SeedDemo.v1',
        @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000;
    IF @lock < 0 THROW 51000, N'Không lấy được khóa seed.', 1;

    IF EXISTS (SELECT 1 FROM dbo.SAN_PHAM WHERE ten_sp LIKE N'[[]SEED-V1] %')
    BEGIN
        PRINT N'Bộ SEED-V1 đã tồn tại. Bỏ qua, không thay đổi dữ liệu.';
        COMMIT;
        RETURN;
    END;

    DECLARE @today date = CONVERT(date,GETDATE());
    DECLARE @brand int, @category int, @color int, @ram int, @storage int, @supplier int;
    INSERT dbo.THUONG_HIEU(ten_thuong_hieu,mo_ta,trang_thai)
        VALUES(N'[SEED-V1] Demo Mobile',N'Thương hiệu mẫu',N'DANG_SU_DUNG');
    SET @brand = SCOPE_IDENTITY();
    INSERT dbo.DANH_MUC(ten_danh_muc,mo_ta,trang_thai)
        VALUES(N'[SEED-V1] Điện thoại',N'Dữ liệu trình diễn',N'DANG_SU_DUNG');
    SET @category = SCOPE_IDENTITY();
    SELECT @color=ma_mau FROM dbo.MAU_SAC WHERE ten_mau=N'Đen';
    IF @color IS NULL BEGIN INSERT dbo.MAU_SAC(ten_mau) VALUES(N'Đen'); SET @color=SCOPE_IDENTITY(); END;
    SELECT @ram=ma_ram FROM dbo.RAM WHERE dung_luong_ram=N'8GB';
    IF @ram IS NULL BEGIN INSERT dbo.RAM(dung_luong_ram) VALUES(N'8GB'); SET @ram=SCOPE_IDENTITY(); END;
    SELECT @storage=ma_dung_luong FROM dbo.DUNG_LUONG WHERE ten_dung_luong=N'128GB';
    IF @storage IS NULL BEGIN INSERT dbo.DUNG_LUONG(ten_dung_luong) VALUES(N'128GB'); SET @storage=SCOPE_IDENTITY(); END;
    INSERT dbo.NHA_CUNG_CAP(ten_ncc,so_dien_thoai,email,dia_chi,trang_thai,ghi_chu)
        VALUES(N'[SEED-V1] Nhà cung cấp mẫu',N'0900000000',N'supplier@example.com',N'Địa chỉ mẫu',N'DANG_SU_DUNG',N'Dữ liệu giả lập');
    SET @supplier=SCOPE_IDENTITY();

    DECLARE @customers TABLE(n int PRIMARY KEY, id int);
    DECLARE @n int=1, @id int;
    WHILE @n<=10
    BEGIN
        INSERT dbo.KHACH_HANG(ten_kh,so_dien_thoai,email,dia_chi,ghi_chu)
        VALUES(CONCAT(N'[SEED-V1] Khách hàng ',@n),CONCAT(N'090000',RIGHT('0000'+CONVERT(varchar(4),@n),4)),
            CONCAT(N'customer',@n,N'@example.com'),N'Địa chỉ mẫu',N'Dữ liệu giả lập');
        INSERT @customers VALUES(@n,SCOPE_IDENTITY());
        SET @n+=1;
    END;

    DECLARE @products TABLE(n int PRIMARY KEY, name nvarchar(200), price decimal(18,2), variant int, product int);
    INSERT @products(n,name,price) VALUES
        (1,N'iPhone 15',15000000),(2,N'Galaxy S24',16000000),
        (3,N'Redmi Note 13',5000000),(4,N'OPPO Reno11',8000000),
        (5,N'vivo V30',9000000),(6,N'Điện thoại thử tồn thấp',3000000);
    DECLARE @product int,@variant int,@receipt int,@invoice int,@line int,@customer int,
        @price decimal(18,2),@cost decimal(18,2),@discount decimal(18,2),@qty int,
        @date date,@serial nvarchar(100),@i int,@j int;
    SET @n=1;
    WHILE @n<=6
    BEGIN
        SELECT @price=price FROM @products WHERE n=@n;
        SET @cost=@price*0.8;
        INSERT dbo.SAN_PHAM(ma_danh_muc,ten_sp,thuong_hieu,mo_ta,trang_thai)
        SELECT @category,N'[SEED-V1] '+name,@brand,N'Sản phẩm giả lập để trình diễn',N'DANG_KINH_DOANH'
        FROM @products WHERE n=@n;
        SET @product=SCOPE_IDENTITY();
        INSERT dbo.BIEN_THE_SAN_PHAM(ma_sp,ma_mau,ma_dung_luong,ma_ram,gia_ban,so_luong_ton,trang_thai)
            VALUES(@product,@color,@storage,@ram,@price,0,N'DANG_KINH_DOANH');
        SET @variant=SCOPE_IDENTITY();
        UPDATE @products SET product=@product,variant=@variant WHERE n=@n;
        SET @qty=CASE WHEN @n=6 THEN 12 ELSE 30 END;
        INSERT dbo.PHIEU_NHAP(ma_ncc,ngay_nhap,tong_tien,da_thanh_toan,trang_thai,ghi_chu)
            VALUES(@supplier,DATEADD(day,-95,@today),@qty*@cost,CASE WHEN @n%2=0 THEN 0 ELSE 1 END,N'DA_XAC_NHAN',N'[SEED-V1] Phiếu nhập đã xác nhận');
        SET @receipt=SCOPE_IDENTITY();
        INSERT dbo.CT_PHIEU_NHAP(ma_phieu_nhap,ma_bt,so_luong,don_gia_nhap) VALUES(@receipt,@variant,@qty,@cost);
        UPDATE dbo.BIEN_THE_SAN_PHAM SET so_luong_ton=@qty WHERE ma_bien_the=@variant;
        SET @n+=1;
    END;

    -- 60 hóa đơn đã thanh toán, trải đều 90 ngày; mỗi máy có một seri riêng.
    SET @i=1;
    WHILE @i<=60
    BEGIN
        SET @n=(@i-1)%6+1;
        SELECT @variant=variant,@price=price FROM @products WHERE n=@n;
        SELECT @customer=id FROM @customers WHERE n=(@i-1)%10+1;
        SET @date=DATEADD(day,-(91-@i*3/2),@today);
        SET @discount=CASE WHEN @i%3=0 THEN 100000 ELSE 0 END;
        INSERT dbo.HOA_DON(ma_kh,ngay_lap,tong_tien_hang,tong_tien_giam,tong_thanh_toan,da_thanh_toan,trang_thai)
            VALUES(@customer,DATEADD(hour,10,CONVERT(datetime2(0),@date)),@price,@discount,@price-@discount,1,N'DA_XAC_NHAN');
        SET @invoice=SCOPE_IDENTITY();
        INSERT dbo.CT_HOA_DON(ma_hd,ma_bien_the,so_luong,don_gia_ban,giam_gia)
            VALUES(@invoice,@variant,1,@price,@discount);
        SET @line=SCOPE_IDENTITY();
        SET @serial=CONCAT(N'SEED-V1-',RIGHT('0000'+CONVERT(varchar(4),@i),4));
        INSERT dbo.THIET_BI(ma_seri,ma_bien_the,ma_ct_hd,trang_thai) VALUES(@serial,@variant,@line,N'DA_BAN');
        UPDATE dbo.BIEN_THE_SAN_PHAM SET so_luong_ton=so_luong_ton-1 WHERE ma_bien_the=@variant;
        SET @i+=1;
    END;

    -- Tương thích cả schema cũ chưa có cột thời hạn bảo hành.
    IF COL_LENGTH(N'dbo.THIET_BI',N'ngay_bat_dau_bao_hanh') IS NOT NULL
       AND COL_LENGTH(N'dbo.THIET_BI',N'ngay_ket_thuc_bao_hanh') IS NOT NULL
        EXEC sys.sp_executesql N'
            UPDATE t SET ngay_bat_dau_bao_hanh=CONVERT(date,h.ngay_lap),
                ngay_ket_thuc_bao_hanh=DATEADD(month,12,CONVERT(date,h.ngay_lap))
            FROM dbo.THIET_BI t JOIN dbo.CT_HOA_DON c ON c.ma_ct_hd=t.ma_ct_hd
            JOIN dbo.HOA_DON h ON h.ma_hd=c.ma_hd
            WHERE t.ma_seri LIKE N''SEED-V1-%'';';

    -- Mỗi trạng thái một phiếu bảo hành; seri 1..5 thuộc các hóa đơn đã bán.
    SET @i=1;
    WHILE @i<=5
    BEGIN
        SET @serial=CONCAT(N'SEED-V1-',RIGHT('0000'+CONVERT(varchar(4),@i),4));
        INSERT dbo.PHIEU_BAO_HANH(ma_seri,ngay_tiep_nhan,ngay_hen_tra,ngay_tra,mo_ta_loi,noi_dung_xu_ly,trang_thai,ghi_chu)
        VALUES(@serial,DATEADD(day,-7,@today),DATEADD(day,2,@today),CASE WHEN @i=4 THEN DATEADD(day,-1,@today) END,
            N'Máy sạc chậm, cần kiểm tra pin và cổng sạc.',
            CASE WHEN @i IN (3,4) THEN N'Đã kiểm tra và vệ sinh cổng sạc.' ELSE N'' END,
            CASE @i WHEN 1 THEN N'TIEP_NHAN' WHEN 2 THEN N'DANG_XU_LY' WHEN 3 THEN N'DA_XU_LY' WHEN 4 THEN N'DA_TRA' ELSE N'HUY' END,
            N'[SEED-V1] Phiếu bảo hành mẫu');
        IF @i<=3 UPDATE dbo.THIET_BI SET trang_thai=N'DANG_BAO_HANH' WHERE ma_seri=@serial;
        SET @i+=1;
    END;

    -- Các chương trình không trùng sản phẩm trong cùng thời gian.
    SET @i=1;
    WHILE @i<=3
    BEGIN
        INSERT dbo.KHUYEN_MAI(ten_km,loai_km,gia_tri_km,ngay_bat_dau,ngay_ket_thuc,mo_ta,ghi_chu)
        VALUES(CONCAT(N'[SEED-V1] Khuyến mãi ',@i),N'PHAN_TRAM',5,
            DATEADD(day,CASE @i WHEN 1 THEN -10 WHEN 2 THEN 10 ELSE -60 END,@today),
            DATEADD(day,CASE @i WHEN 1 THEN 10 WHEN 2 THEN 30 ELSE -30 END,@today),
            N'Chương trình mẫu',N'Không áp dụng hồi tố cho hóa đơn đã tạo');
        SET @id=SCOPE_IDENTITY();
        INSERT dbo.CT_KHUYEN_MAI(ma_km,ma_sp) SELECT @id,product FROM @products WHERE n=@i;
        SET @i+=1;
    END;

    -- Phiếu nháp/hủy không làm thay đổi tồn kho và không có seri bán.
    SET @i=1;
    WHILE @i<=2
    BEGIN
        SELECT @variant=variant,@price=price FROM @products WHERE n=@i;
        SELECT @customer=id FROM @customers WHERE n=@i;
        INSERT dbo.HOA_DON(ma_kh,ngay_lap,tong_tien_hang,tong_tien_giam,tong_thanh_toan,da_thanh_toan,trang_thai)
        VALUES(@customer,DATEADD(day,-1,@today),@price,0,@price,0,CASE WHEN @i=1 THEN N'NHAP' ELSE N'DA_HUY' END);
        SET @invoice=SCOPE_IDENTITY();
        INSERT dbo.CT_HOA_DON(ma_hd,ma_bien_the,so_luong,don_gia_ban,giam_gia) VALUES(@invoice,@variant,1,@price,0);
        INSERT dbo.PHIEU_NHAP(ma_ncc,ngay_nhap,tong_tien,da_thanh_toan,trang_thai,ghi_chu)
        VALUES(@supplier,@today,@price*0.8,0,CASE WHEN @i=1 THEN N'NHAP' ELSE N'DA_HUY' END,N'[SEED-V1] Không cộng tồn');
        SET @receipt=SCOPE_IDENTITY();
        INSERT dbo.CT_PHIEU_NHAP(ma_phieu_nhap,ma_bt,so_luong,don_gia_nhap) VALUES(@receipt,@variant,1,@price*0.8);
        SET @i+=1;
    END;

    IF EXISTS (SELECT 1 FROM @products p JOIN dbo.BIEN_THE_SAN_PHAM v ON v.ma_bien_the=p.variant
        WHERE v.so_luong_ton<>CASE WHEN p.n=6 THEN 2 ELSE 20 END)
        THROW 51001,N'Tồn kho mẫu không khớp.',1;
    IF (SELECT COUNT(*) FROM dbo.THIET_BI WHERE ma_seri LIKE N'SEED-V1-%')<>60
        THROW 51002,N'Số lượng seri mẫu không khớp.',1;
    COMMIT;
    PRINT N'Đã tạo: 6 sản phẩm/biến thể, 10 khách, 8 phiếu nhập, 62 hóa đơn, 60 seri, 5 phiếu bảo hành, 3 khuyến mãi.';
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK;
    THROW;
END CATCH;
GO
SELECT p.ten_sp,v.gia_ban,v.so_luong_ton
FROM dbo.SAN_PHAM p JOIN dbo.BIEN_THE_SAN_PHAM v ON v.ma_sp=p.ma_sp
WHERE p.ten_sp LIKE N'[[]SEED-V1] %' ORDER BY p.ma_sp;

