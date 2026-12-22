-- Optional manual upgrade when the application account cannot ALTER tables.
-- Existing invoices remain NULL: their warranty period is not inferred.
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @lockResult int;
EXEC @lockResult = sys.sp_getapplock @Resource=N'HungShop.WarrantySchema',
    @LockMode=N'Exclusive', @LockOwner=N'Transaction', @LockTimeout=10000;
IF @lockResult < 0 THROW 51000, N'Không thể cập nhật cấu trúc bảo hành. Hãy thử lại.', 1;
IF COL_LENGTH(N'dbo.CT_HOA_DON', N'so_thang_bao_hanh') IS NULL
    ALTER TABLE dbo.CT_HOA_DON ADD so_thang_bao_hanh int NULL
        CONSTRAINT CK_CT_HOA_DON_BaoHanh CHECK (so_thang_bao_hanh IN (0,3,6,12,24));
IF COL_LENGTH(N'dbo.THIET_BI', N'ngay_bat_dau_bao_hanh') IS NULL
    ALTER TABLE dbo.THIET_BI ADD ngay_bat_dau_bao_hanh date NULL;
IF COL_LENGTH(N'dbo.THIET_BI', N'ngay_ket_thuc_bao_hanh') IS NULL
    ALTER TABLE dbo.THIET_BI ADD ngay_ket_thuc_bao_hanh date NULL;
COMMIT;
