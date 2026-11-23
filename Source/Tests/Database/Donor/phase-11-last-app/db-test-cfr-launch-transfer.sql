-- Check of script 044 (dbo.CfrLaunchTransfer and dbo.usp_CfrLaunchTransfer_Manage) in optionccom_ed. Everything runs inside a transaction that is rolled back at the end,
-- so no row stays. Run after 044: sqlcmd -C -I -b -d optionccom_ed -i db-test-cfr-launch-transfer.sql
-- Every check prints PASS or FAIL; the script ends with the number of FAILs (must be 0).
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Fails int = 0, @CfrUser uniqueidentifier = NEWID(), @Product uniqueidentifier = NEWID(), @Token char(64);
DECLARE @Created TABLE (TransferToken char(64));
DECLARE @Redeemed TABLE (Email nvarchar(255), CfrUserId uniqueidentifier, CfrLaunchToken nvarchar(2000), CfrProductId uniqueidentifier);

-- 1 create returns a 64-character token and stores the row for about 2 minutes
INSERT INTO @Created EXEC dbo.usp_CfrLaunchTransfer_Manage @ActionId = 1, @Email = N'zz-transfer-test@example.invalid', @CfrUserId = @CfrUser, @CfrLaunchToken = N'cfr-token', @CfrProductId = @Product;
SELECT @Token = TransferToken FROM @Created;
IF @Token IS NOT NULL AND LEN(@Token) = 64 PRINT 'PASS 1 create returns a 64-character token'; ELSE BEGIN PRINT 'FAIL 1 create returns a 64-character token'; SET @Fails += 1; END
IF EXISTS (SELECT 1 FROM dbo.CfrLaunchTransfer WHERE TransferToken = @Token AND ExpiresAt > SYSUTCDATETIME() AND ExpiresAt <= DATEADD(MINUTE, 3, SYSUTCDATETIME())) PRINT 'PASS 1 the row lives about 2 minutes';
ELSE BEGIN PRINT 'FAIL 1 the row lives about 2 minutes'; SET @Fails += 1; END

-- 2 redeem returns what was stored and deletes the row
INSERT INTO @Redeemed EXEC dbo.usp_CfrLaunchTransfer_Manage @ActionId = 2, @TransferToken = @Token;
IF EXISTS (SELECT 1 FROM @Redeemed WHERE Email = N'zz-transfer-test@example.invalid' AND CfrUserId = @CfrUser AND CfrLaunchToken = N'cfr-token' AND CfrProductId = @Product) PRINT 'PASS 2 redeem returns the stored values';
ELSE BEGIN PRINT 'FAIL 2 redeem returns the stored values'; SET @Fails += 1; END
IF NOT EXISTS (SELECT 1 FROM dbo.CfrLaunchTransfer WHERE TransferToken = @Token) PRINT 'PASS 2 the row is deleted'; ELSE BEGIN PRINT 'FAIL 2 the row is deleted'; SET @Fails += 1; END
DELETE FROM @Redeemed;

-- 3 a second redeem of the same token answers nothing (single use)
INSERT INTO @Redeemed EXEC dbo.usp_CfrLaunchTransfer_Manage @ActionId = 2, @TransferToken = @Token;
IF NOT EXISTS (SELECT 1 FROM @Redeemed) PRINT 'PASS 3 a used token answers nothing'; ELSE BEGIN PRINT 'FAIL 3 a used token answers nothing'; SET @Fails += 1; END

-- 4 an unknown token answers nothing
INSERT INTO @Redeemed EXEC dbo.usp_CfrLaunchTransfer_Manage @ActionId = 2, @TransferToken = 'unknown';
IF NOT EXISTS (SELECT 1 FROM @Redeemed) PRINT 'PASS 4 an unknown token answers nothing'; ELSE BEGIN PRINT 'FAIL 4 an unknown token answers nothing'; SET @Fails += 1; END

-- 5 an expired token answers nothing, and the next create removes it
DELETE FROM @Created;
INSERT INTO @Created EXEC dbo.usp_CfrLaunchTransfer_Manage @ActionId = 1, @Email = N'zz-transfer-test@example.invalid', @CfrUserId = @CfrUser, @CfrLaunchToken = N'cfr-token', @CfrProductId = @Product;
SELECT @Token = TransferToken FROM @Created;
UPDATE dbo.CfrLaunchTransfer SET ExpiresAt = DATEADD(MINUTE, -1, SYSUTCDATETIME()) WHERE TransferToken = @Token;
INSERT INTO @Redeemed EXEC dbo.usp_CfrLaunchTransfer_Manage @ActionId = 2, @TransferToken = @Token;
IF NOT EXISTS (SELECT 1 FROM @Redeemed) PRINT 'PASS 5 an expired token answers nothing'; ELSE BEGIN PRINT 'FAIL 5 an expired token answers nothing'; SET @Fails += 1; END
DELETE FROM @Created;
INSERT INTO @Created EXEC dbo.usp_CfrLaunchTransfer_Manage @ActionId = 1, @Email = N'zz-transfer-test@example.invalid', @CfrUserId = @CfrUser, @CfrLaunchToken = N'cfr-token', @CfrProductId = @Product;
IF NOT EXISTS (SELECT 1 FROM dbo.CfrLaunchTransfer WHERE ExpiresAt < SYSUTCDATETIME()) PRINT 'PASS 5 the next create removes expired rows'; ELSE BEGIN PRINT 'FAIL 5 the next create removes expired rows'; SET @Fails += 1; END

-- 6 two creates give two different tokens
DECLARE @Second char(64);
SELECT @Token = TransferToken FROM @Created;
DELETE FROM @Created;
INSERT INTO @Created EXEC dbo.usp_CfrLaunchTransfer_Manage @ActionId = 1, @Email = N'zz-transfer-test@example.invalid', @CfrUserId = @CfrUser, @CfrLaunchToken = N'cfr-token', @CfrProductId = @Product;
SELECT @Second = TransferToken FROM @Created;
IF @Second <> @Token PRINT 'PASS 6 tokens differ'; ELSE BEGIN PRINT 'FAIL 6 tokens differ'; SET @Fails += 1; END

-- 7 an unknown ActionId ends in THROW
BEGIN TRY
    EXEC dbo.usp_CfrLaunchTransfer_Manage @ActionId = 99;
    PRINT 'FAIL unknown ActionId did not throw'; SET @Fails += 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() = 50001 PRINT 'PASS unknown ActionId -> THROW 50001'; ELSE BEGIN PRINT 'FAIL unknown ActionId threw ' + CAST(ERROR_NUMBER() AS varchar(20)); SET @Fails += 1; END
END CATCH

ROLLBACK TRANSACTION;
PRINT 'FAILS: ' + CAST(@Fails AS varchar(10));
