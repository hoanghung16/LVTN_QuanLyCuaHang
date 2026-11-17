-- Áp dụng cho CSDL đã có bảng NHA_CUNG_CAP. Không xóa hoặc tự gộp nhà cung cấp.
USE QuanLyCuaHangDienThoai;
GO
SET XACT_ABORT ON;
SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
BEGIN TRY
    BEGIN TRANSACTION;

    -- Khóa bảng đến hết giao dịch để kết quả kiểm tra không bị thay đổi giữa chừng.
    IF EXISTS
    (
        SELECT LTRIM(RTRIM(ten_ncc))
        FROM dbo.NHA_CUNG_CAP WITH (TABLOCKX, HOLDLOCK)
        GROUP BY LTRIM(RTRIM(ten_ncc))
        HAVING COUNT(*) > 1
    )
    BEGIN
        SELECT ma_ncc, ten_ncc
        FROM dbo.NHA_CUNG_CAP
        WHERE LTRIM(RTRIM(ten_ncc)) IN
        (
            SELECT LTRIM(RTRIM(ten_ncc))
            FROM dbo.NHA_CUNG_CAP
            GROUP BY LTRIM(RTRIM(ten_ncc)) HAVING COUNT(*) > 1
        );
        THROW 50001, N'Có tên nhà cung cấp trùng. Hãy đổi tên các bản ghi được liệt kê rồi chạy lại; dữ liệu chưa bị thay đổi.', 1;
    END;

    IF EXISTS (SELECT 1 FROM dbo.NHA_CUNG_CAP WHERE LEN(LTRIM(RTRIM(ten_ncc))) = 0)
        THROW 50002, N'Có nhà cung cấp chưa có tên. Hãy bổ sung tên trước khi chạy lại.', 1;

    UPDATE dbo.NHA_CUNG_CAP
        SET ten_ncc = LTRIM(RTRIM(ten_ncc))
        WHERE DATALENGTH(ten_ncc) <> DATALENGTH(LTRIM(RTRIM(ten_ncc)));

    IF NOT EXISTS
    (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.NHA_CUNG_CAP')
          AND name = N'UQ_NHA_CUNG_CAP_ten'
    )
        CREATE UNIQUE INDEX UQ_NHA_CUNG_CAP_ten ON dbo.NHA_CUNG_CAP(ten_ncc);

    COMMIT TRANSACTION;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;
    PRINT N'Đã bảo vệ tên nhà cung cấp duy nhất.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;
    THROW;
END CATCH;
GO
