-- Virtual Store (Parish): the payment settings read (Parish.usp_StorePayment_Manage ActionId 1) answers AccountReady, the database's own "can the parish take payments" answer (Parish.fn_StorePaymentCanPay, script 670).
-- Why: the Store Settings switch "Online Payment Enabled" decided "account ready" in the browser from HasKey, IsActive and IsCardEnabled, while the rule of script 670 also needs the Application Key and a method (card or eCheck),
--      so a parish without an Application Key got an enabled switch and the save was refused with -47 "Online payment is not available at the moment."
-- Change: ONE column added to the ActionId 1 select (cp.AccountReady). The rest of the procedure is the live definition, patched in place; nothing else changes. Re-runnable: a procedure that already answers AccountReady is left as it is.
-- Only for the Parish database (optionccom_parish). Depends on 598 and 670. Run with sqlcmd -C -I -b -d optionccom_parish.
-- Check: Source/Tests/Database/Parish/virtual-store/db-test-926-settings-account-ready.sql.

DECLARE @Definition nvarchar(max) = OBJECT_DEFINITION(OBJECT_ID(N'Parish.usp_StorePayment_Manage'));

IF @Definition IS NULL
    THROW 50001, 'Parish.usp_StorePayment_Manage does not exist: run 595 and 598 first.', 1;

IF @Definition NOT LIKE N'%cp.AccountReady%'
BEGIN
    DECLARE @Old nvarchar(100) = N'pa.LastSettingsPushAt, cp.CanPay',
            @New nvarchar(100) = N'pa.LastSettingsPushAt, cp.CanPay, cp.AccountReady';

    IF @Definition NOT LIKE N'%' + @Old + N'%'
        THROW 50002, 'The ActionId 1 select of Parish.usp_StorePayment_Manage is not the expected text: check 598 before running this script.', 1;

    SET @Definition = REPLACE(@Definition, @Old, @New);
    SET @Definition = REPLACE(@Definition, N'CREATE OR ALTER PROCEDURE', N'ALTER PROCEDURE');
    SET @Definition = REPLACE(@Definition, N'CREATE PROCEDURE', N'ALTER PROCEDURE');

    EXEC sys.sp_executesql @Definition;
END
GO
