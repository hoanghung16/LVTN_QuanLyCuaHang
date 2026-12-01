-- Connect to the SAME SQL Server as the application (currently HoangHung).
-- Execute this entire file. It selects the application database explicitly.
-- Existing stock, prices, identities and transaction references are preserved.
USE [QuanLyCuaHangDienThoai];
GO

SET XACT_ABORT ON;
SET NOCOUNT ON;

IF DB_NAME() <> N'QuanLyCuaHangDienThoai'
    THROW 51000, 'Wrong database. Select QuanLyCuaHangDienThoai and execute the entire file.', 1;

IF OBJECT_ID(N'dbo.BIEN_THE_SAN_PHAM', N'U') IS NULL
    THROW 51001, 'BIEN_THE_SAN_PHAM was not found. Check the SQL Server and database used by the application.', 1;

IF (SELECT COUNT(*) FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.BIEN_THE_SAN_PHAM')
      AND name IN (N'ma_ram', N'ma_dung_luong', N'ma_mau')) <> 3
    THROW 51002, 'Expected specification columns were not found. Database schema does not match this application.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    IF EXISTS (SELECT 1 FROM sys.columns
        WHERE object_id = OBJECT_ID(N'dbo.BIEN_THE_SAN_PHAM')
          AND name IN (N'ma_ram', N'ma_dung_luong', N'ma_mau') AND is_nullable = 0)
    BEGIN
        IF EXISTS (SELECT 1 FROM sys.key_constraints
            WHERE parent_object_id = OBJECT_ID(N'dbo.BIEN_THE_SAN_PHAM') AND name = N'UQ_BIEN_THE_SAN_PHAM')
            ALTER TABLE dbo.BIEN_THE_SAN_PHAM DROP CONSTRAINT UQ_BIEN_THE_SAN_PHAM;
        ELSE IF EXISTS (SELECT 1 FROM sys.indexes
            WHERE object_id = OBJECT_ID(N'dbo.BIEN_THE_SAN_PHAM') AND name = N'UQ_BIEN_THE_SAN_PHAM')
            DROP INDEX UQ_BIEN_THE_SAN_PHAM ON dbo.BIEN_THE_SAN_PHAM;

        ALTER TABLE dbo.BIEN_THE_SAN_PHAM ALTER COLUMN ma_ram int NULL;
        ALTER TABLE dbo.BIEN_THE_SAN_PHAM ALTER COLUMN ma_dung_luong int NULL;
        ALTER TABLE dbo.BIEN_THE_SAN_PHAM ALTER COLUMN ma_mau int NULL;
        ALTER TABLE dbo.BIEN_THE_SAN_PHAM ADD CONSTRAINT UQ_BIEN_THE_SAN_PHAM
            UNIQUE (ma_sp, ma_mau, ma_dung_luong, ma_ram);
    END;

    IF (SELECT COUNT(*) FROM sys.columns
        WHERE object_id = OBJECT_ID(N'dbo.BIEN_THE_SAN_PHAM')
          AND name IN (N'ma_ram', N'ma_dung_luong', N'ma_mau') AND is_nullable = 1) <> 3
        THROW 51003, 'Update failed: all three specification columns must allow NULL.', 1;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

SELECT CONVERT(nvarchar(128), SERVERPROPERTY('ServerName')) AS [ServerName], DB_NAME() AS [DatabaseName],
    name AS [ColumnName], is_nullable AS [AllowsNull]
FROM sys.columns
WHERE object_id = OBJECT_ID(N'dbo.BIEN_THE_SAN_PHAM')
  AND name IN (N'ma_ram', N'ma_dung_luong', N'ma_mau')
ORDER BY name;

PRINT 'SUCCESS: all three rows must show AllowsNull = 1. Restart the application or click Reload.';
