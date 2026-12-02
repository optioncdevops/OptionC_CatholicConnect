-- Row-level check of scripts 065, 067 (the AppKey per organisation) , 068 (the void / refund claim) and 069 (the legacy payment type text) (Donor phase 9 rework): every ActionId of Donor.usp_PaymentMethod_Manage, dbo.usp_OrganizationPayment_Manage (071),
-- usp_Payment_Manage and usp_PaymentRefund_Manage, inside one transaction that is rolled back (nothing stays). Uses the demo donor 1638 of
-- organisation 1040 and fictional tokens and keys. Run: sqlcmd -C -I -b -d optionccom_ed -i db-test-065-payment-method.sql
-- Each check returns one row: CHECK <name> PASS or FAIL.

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Donor int = 1638, @Org int = 1040, @Other int = (SELECT TOP (1) OrganizationId FROM dbo.Organizations WHERE OrganizationId <> 1040 ORDER BY OrganizationId);
DECLARE @r TABLE (Outcome int, PaymentMethodId int, IsPrimary bit);
DECLARE @p TABLE (Outcome int, OrganizationId int, CanPay bit);
DECLARE @a TABLE (Outcome int, DonationId int, PaymentStatusId int, ProviderReference varchar(100));
DECLARE @f TABLE (Outcome int, RefundId int, PaymentStatusId int);
DECLARE @m1 int, @m2 int, @d int, @n int;

BEGIN TRANSACTION;

-- The demo donor may hold real saved methods from browser tests: hide them for this run (rolled back with the rest).
UPDATE Donor.PaymentMethod SET IsPrimary = 0, IsDeleted = 1 WHERE DonorId = @Donor;

-- usp_PaymentMethod_Manage 1: first method becomes Primary, a second does not, the same token revives, a non-member is refused
INSERT @r EXEC Donor.usp_PaymentMethod_Manage @ActionId = 1, @DonorId = @Donor, @OrganizationId = @Org, @MethodType = 1, @Token = 'TEST-TOK-1', @Last4 = '1111', @CardType = 4, @ExpirationMonth = 12, @ExpirationYear = 2030, @HolderFirstName = N'Test', @HolderLastName = N'Donor';
SELECT @m1 = PaymentMethodId FROM @r;
SELECT 'CHECK add-first-primary ' + CASE WHEN EXISTS (SELECT 1 FROM @r WHERE Outcome = 1 AND IsPrimary = 1) THEN 'PASS' ELSE 'FAIL' END; DELETE @r;
INSERT @r EXEC Donor.usp_PaymentMethod_Manage @ActionId = 1, @DonorId = @Donor, @OrganizationId = @Org, @MethodType = 2, @Token = 'TEST-TOK-2', @Last4 = '6789', @AchHolderType = 0, @HolderFirstName = N'Test', @HolderLastName = N'Donor';
SELECT @m2 = PaymentMethodId FROM @r;
SELECT 'CHECK add-second-not-primary ' + CASE WHEN EXISTS (SELECT 1 FROM @r WHERE Outcome = 1 AND IsPrimary = 0) THEN 'PASS' ELSE 'FAIL' END; DELETE @r;
INSERT @r EXEC Donor.usp_PaymentMethod_Manage @ActionId = 1, @DonorId = @Donor, @OrganizationId = @Other, @MethodType = 1, @Token = 'TEST-TOK-3', @Last4 = '1111', @CardType = 4, @HolderFirstName = N'Test', @HolderLastName = N'Donor';
SELECT 'CHECK add-not-member ' + CASE WHEN EXISTS (SELECT 1 FROM @r WHERE Outcome = 2) OR EXISTS (SELECT 1 FROM Donor.fn_UserOrganization(@Donor) WHERE OrganizationId = @Other AND IsDeleted = 0 AND Isaccepted = 1) THEN 'PASS' ELSE 'FAIL' END; DELETE @r;

-- 3: the Primary one cannot be deleted; the other is deleted; 1 again with its token revives it
INSERT @r EXEC Donor.usp_PaymentMethod_Manage @ActionId = 3, @PaymentMethodId = @m1, @DonorId = @Donor;
SELECT 'CHECK delete-primary-refused ' + CASE WHEN EXISTS (SELECT 1 FROM @r WHERE Outcome = 3) THEN 'PASS' ELSE 'FAIL' END; DELETE @r;
INSERT @r EXEC Donor.usp_PaymentMethod_Manage @ActionId = 3, @PaymentMethodId = @m2, @DonorId = @Donor;
SELECT 'CHECK delete-other ' + CASE WHEN EXISTS (SELECT 1 FROM @r WHERE Outcome = 1) AND EXISTS (SELECT 1 FROM Donor.PaymentMethod WHERE PaymentMethodId = @m2 AND IsDeleted = 1) THEN 'PASS' ELSE 'FAIL' END; DELETE @r;
INSERT @r EXEC Donor.usp_PaymentMethod_Manage @ActionId = 1, @DonorId = @Donor, @OrganizationId = @Org, @MethodType = 2, @Token = 'TEST-TOK-2', @Last4 = '6789', @AchHolderType = 1, @HolderFirstName = N'Test', @HolderLastName = N'Donor';
SELECT 'CHECK revive-same-token ' + CASE WHEN EXISTS (SELECT 1 FROM @r WHERE Outcome = 1 AND PaymentMethodId = @m2 AND IsPrimary = 0) THEN 'PASS' ELSE 'FAIL' END; DELETE @r;

-- 2: make the second one Primary (the first loses it); another donor's method -> 2
INSERT @r EXEC Donor.usp_PaymentMethod_Manage @ActionId = 2, @PaymentMethodId = @m2, @DonorId = @Donor;
SELECT 'CHECK set-primary ' + CASE WHEN EXISTS (SELECT 1 FROM @r WHERE Outcome = 1 AND IsPrimary = 1) AND (SELECT IsPrimary FROM Donor.PaymentMethod WHERE PaymentMethodId = @m1) = 0 THEN 'PASS' ELSE 'FAIL' END; DELETE @r;
INSERT @r EXEC Donor.usp_PaymentMethod_Manage @ActionId = 2, @PaymentMethodId = @m2, @DonorId = 1;
SELECT 'CHECK set-primary-not-owner ' + CASE WHEN EXISTS (SELECT 1 FROM @r WHERE Outcome = 2) THEN 'PASS' ELSE 'FAIL' END; DELETE @r;

-- 4, 5, 6: read with / without the token
CREATE TABLE #one (PaymentMethodId int, OrganizationId int, MethodType tinyint, Token varchar(25), TokenSf varchar(25), Last4 char(4), CardType tinyint);
INSERT #one EXEC Donor.usp_PaymentMethod_Manage @ActionId = 4, @PaymentMethodId = @m1, @DonorId = @Donor, @OrganizationId = @Org;
SELECT 'CHECK get-one ' + CASE WHEN (SELECT COUNT(*) FROM #one WHERE Token = 'TEST-TOK-1') = 1 THEN 'PASS' ELSE 'FAIL' END; DELETE #one;
INSERT #one EXEC Donor.usp_PaymentMethod_Manage @ActionId = 4, @PaymentMethodId = @m1, @DonorId = 1, @OrganizationId = @Org;
SELECT 'CHECK get-one-not-owner ' + CASE WHEN (SELECT COUNT(*) FROM #one) = 0 THEN 'PASS' ELSE 'FAIL' END; DELETE #one;
INSERT #one EXEC Donor.usp_PaymentMethod_Manage @ActionId = 6, @DonorId = @Donor, @OrganizationId = @Org;
SELECT 'CHECK get-primary ' + CASE WHEN (SELECT PaymentMethodId FROM #one) = @m2 THEN 'PASS' ELSE 'FAIL' END; DELETE #one;
CREATE TABLE #list (PaymentMethodId int, MethodType tinyint, Last4 char(4), CardType tinyint, ExpirationMonth tinyint, ExpirationYear smallint, AchHolderType tinyint, HolderFirstName nvarchar(32), HolderLastName nvarchar(32), IsPrimary bit, CreatedAt datetime2(0));
INSERT #list EXEC Donor.usp_PaymentMethod_Manage @ActionId = 5, @DonorId = @Donor, @OrganizationId = @Org;
SELECT 'CHECK list-primary-first ' + CASE WHEN (SELECT TOP (1) PaymentMethodId FROM #list) = @m2 AND (SELECT COUNT(*) FROM #list WHERE PaymentMethodId IN (@m1, @m2)) = 2 THEN 'PASS' ELSE 'FAIL' END;

-- dbo.usp_OrganizationPayment_Manage 3, 2, 1 (script 071 moved Donor.usp_PaymentProvider_Manage to dbo, same ActionIds, 2026-12-01): save with a key, read settings (no key), read the key back; another org with the same MattMoney id -> 3
INSERT @p EXEC dbo.usp_OrganizationPayment_Manage @ActionId = 3, @OrganizationId = @Org, @ProviderOrganizationId = 999901, @OrgKey = N'TEST-ORG-KEY', @AppKey = N'TEST-APP-KEY', @EncryptionKey = N'test-passphrase-of-at-least-32-chars!!', @IsCardEnabled = 1, @IsAchEnabled = 1, @UserId = 1;
SELECT 'CHECK settings-save ' + CASE WHEN EXISTS (SELECT 1 FROM @p WHERE Outcome = 1 AND CanPay = 1) AND (SELECT MMOrganizationId FROM dbo.MattMoneyDetails WHERE OrganizationId = @Org) = 999901 THEN 'PASS' ELSE 'FAIL' END; DELETE @p;
CREATE TABLE #key (OrganizationId int, ProviderOrganizationId int, OrgKey nvarchar(200), AppKey nvarchar(200), IsActive bit, IsCardEnabled bit, IsAchEnabled bit);
INSERT #key EXEC dbo.usp_OrganizationPayment_Manage @ActionId = 1, @OrganizationId = @Org, @EncryptionKey = N'test-passphrase-of-at-least-32-chars!!';
SELECT 'CHECK key-roundtrip ' + CASE WHEN (SELECT OrgKey FROM #key) = N'TEST-ORG-KEY' AND (SELECT AppKey FROM #key) = N'TEST-APP-KEY' THEN 'PASS' ELSE 'FAIL' END; DELETE #key;
INSERT @p EXEC dbo.usp_OrganizationPayment_Manage @ActionId = 3, @OrganizationId = @Org, @ProviderOrganizationId = 999901, @OrgKey = NULL, @EncryptionKey = N'test-passphrase-of-at-least-32-chars!!', @IsCardEnabled = 0, @IsAchEnabled = 1, @UserId = 1;
INSERT #key EXEC dbo.usp_OrganizationPayment_Manage @ActionId = 1, @OrganizationId = @Org, @EncryptionKey = N'test-passphrase-of-at-least-32-chars!!';
SELECT 'CHECK settings-keep-key ' + CASE WHEN (SELECT OrgKey FROM #key) = N'TEST-ORG-KEY' AND (SELECT AppKey FROM #key) = N'TEST-APP-KEY' AND (SELECT IsCardEnabled FROM #key) = 0 THEN 'PASS' ELSE 'FAIL' END; DELETE #key; DELETE @p;
INSERT @p EXEC dbo.usp_OrganizationPayment_Manage @ActionId = 3, @OrganizationId = @Other, @ProviderOrganizationId = 999901, @OrgKey = N'X', @EncryptionKey = N'test-passphrase-of-at-least-32-chars!!', @IsCardEnabled = 1, @IsAchEnabled = 0, @UserId = 1;
SELECT 'CHECK settings-duplicate-provider-id ' + CASE WHEN EXISTS (SELECT 1 FROM @p WHERE Outcome = 3) THEN 'PASS' ELSE 'FAIL' END; DELETE @p;
CREATE TABLE #set (OrganizationId int, ProviderOrganizationId int, HasOrgKey bit, HasAppKey bit, IsCardEnabled bit, IsAchEnabled bit, SettingsUpdatedOn datetime2(0));
INSERT #set EXEC dbo.usp_OrganizationPayment_Manage @ActionId = 2, @OrganizationId = @Org;
SELECT 'CHECK settings-read ' + CASE WHEN (SELECT HasOrgKey FROM #set) = 1 AND (SELECT HasAppKey FROM #set) = 1 AND (SELECT ProviderOrganizationId FROM #set) = 999901 THEN 'PASS' ELSE 'FAIL' END;

-- usp_Payment_Manage 1 / 2 / 4 and usp_PaymentRefund_Manage 1 / 2 on a fictional Pending donation of the donor (copied from one of his rows)
SELECT TOP (1) @d = DonationId FROM Donor.Donations WHERE DonorId = @Donor AND DonateToOrgId = @Org AND ISNULL(IsDeleted, 0) = 0 ORDER BY DonationId DESC;
UPDATE Donor.Donations SET PaymentStatusId = 7, ProviderReference = NULL, ProviderFuzeId = NULL, PaymentMethodId = NULL, PaymentMethod = NULL WHERE DonationId = @d;
INSERT @a EXEC Donor.usp_Payment_Manage @ActionId = 1, @DonationId = @d, @PaymentStatusId = 1, @ProviderReference = 'TEST-REF-1', @ProviderFuzeId = 42, @PaymentMethodId = @m2;
SELECT 'CHECK apply-processing ' + CASE WHEN EXISTS (SELECT 1 FROM @a WHERE Outcome = 1 AND PaymentStatusId = 1) AND (SELECT ProviderFuzeId FROM Donor.Donations WHERE DonationId = @d) = 42 THEN 'PASS' ELSE 'FAIL' END; DELETE @a;
SELECT 'CHECK apply-sets-legacy-payment-text ' + CASE WHEN (SELECT PaymentMethod FROM Donor.Donations WHERE DonationId = @d) = 'eCheck' THEN 'PASS' ELSE 'FAIL' END;
CREATE TABLE #find (DonationId int, OrganizationId int, Kind tinyint);
INSERT #find EXEC Donor.usp_Payment_Manage @ActionId = 4, @ProviderReference = 'TEST-REF-1';
SELECT 'CHECK find-sale ' + CASE WHEN (SELECT DonationId FROM #find WHERE Kind = 0) = @d THEN 'PASS' ELSE 'FAIL' END; DELETE #find;
INSERT @a EXEC Donor.usp_Payment_Manage @ActionId = 2, @ProviderReference = 'TEST-REF-1', @PaymentStatusId = 3;
SELECT 'CHECK webhook-funded ' + CASE WHEN EXISTS (SELECT 1 FROM @a WHERE Outcome = 1 AND PaymentStatusId = 3) THEN 'PASS' ELSE 'FAIL' END; DELETE @a;
INSERT @a EXEC Donor.usp_Payment_Manage @ActionId = 2, @ProviderReference = 'TEST-REF-1', @PaymentStatusId = 3;
SELECT 'CHECK webhook-repeat ' + CASE WHEN EXISTS (SELECT 1 FROM @a WHERE Outcome = 4) THEN 'PASS' ELSE 'FAIL' END; DELETE @a;
INSERT @a EXEC Donor.usp_Payment_Manage @ActionId = 2, @ProviderReference = 'TEST-REF-1', @PaymentStatusId = 1;
SELECT 'CHECK webhook-backwards-refused ' + CASE WHEN EXISTS (SELECT 1 FROM @a WHERE Outcome = 3 AND PaymentStatusId = 3) THEN 'PASS' ELSE 'FAIL' END; DELETE @a;
INSERT @a EXEC Donor.usp_Payment_Manage @ActionId = 2, @ProviderReference = 'TEST-REF-UNKNOWN', @PaymentStatusId = 3;
SELECT 'CHECK webhook-unknown ' + CASE WHEN EXISTS (SELECT 1 FROM @a WHERE Outcome = 2) THEN 'PASS' ELSE 'FAIL' END; DELETE @a;

-- usp_PaymentRefund_Manage 1 / 3 / 2 (script 068: claim before MattMoney, one void or refund at a time per donation)
CREATE TABLE #rev (DonationId int, Amount decimal(18,2), PaymentStatusId int, ProviderReference varchar(100), ProviderFuzeId bigint, OrganizationId int, MethodType tinyint, Token varchar(25), TokenSf varchar(25), CardType tinyint, HasReversal bit, IsPending bit);
DECLARE @c1 int, @c2 int, @c3 int;
INSERT #rev EXEC Donor.usp_PaymentRefund_Manage @ActionId = 1, @DonationId = @d, @OrganizationId = @Org;
SELECT 'CHECK reversal-read ' + CASE WHEN (SELECT Token FROM #rev) = 'TEST-TOK-2' AND (SELECT HasReversal FROM #rev) = 0 AND (SELECT IsPending FROM #rev) = 0 THEN 'PASS' ELSE 'FAIL' END; DELETE #rev;
INSERT #rev EXEC Donor.usp_PaymentRefund_Manage @ActionId = 1, @DonationId = @d, @OrganizationId = @Other;
SELECT 'CHECK reversal-read-other-org ' + CASE WHEN (SELECT COUNT(*) FROM #rev) = 0 THEN 'PASS' ELSE 'FAIL' END; DELETE #rev;
INSERT @f EXEC Donor.usp_PaymentRefund_Manage @ActionId = 3, @DonationId = @d, @OrganizationId = @Other, @Kind = 2, @UserId = 1, @ExpiryMinutes = 10;
SELECT 'CHECK claim-other-org ' + CASE WHEN EXISTS (SELECT 1 FROM @f WHERE Outcome = 2 AND RefundId = 0) THEN 'PASS' ELSE 'FAIL' END; DELETE @f;
UPDATE Donor.Donations SET PaymentStatusId = 1 WHERE DonationId = @d;
INSERT @f EXEC Donor.usp_PaymentRefund_Manage @ActionId = 3, @DonationId = @d, @OrganizationId = @Org, @Kind = 2, @UserId = 1, @ExpiryMinutes = 10;
SELECT 'CHECK claim-refund-not-funded ' + CASE WHEN EXISTS (SELECT 1 FROM @f WHERE Outcome = 3 AND RefundId = 0) THEN 'PASS' ELSE 'FAIL' END; DELETE @f;
UPDATE Donor.Donations SET PaymentStatusId = 3 WHERE DonationId = @d;
INSERT @f EXEC Donor.usp_PaymentRefund_Manage @ActionId = 3, @DonationId = @d, @OrganizationId = @Org, @Kind = 1, @UserId = 1, @ExpiryMinutes = 10;
SELECT @c1 = RefundId FROM @f WHERE Outcome = 1;
SELECT 'CHECK claim-void ' + CASE WHEN @c1 > 0 AND EXISTS (SELECT 1 FROM Donor.PaymentRefund WHERE RefundId = @c1 AND IsPending = 1 AND Amount = (SELECT Amount FROM Donor.Donations WHERE DonationId = @d)) THEN 'PASS' ELSE 'FAIL' END; DELETE @f;
INSERT #rev EXEC Donor.usp_PaymentRefund_Manage @ActionId = 1, @DonationId = @d, @OrganizationId = @Org;
SELECT 'CHECK reversal-read-pending ' + CASE WHEN (SELECT IsPending FROM #rev) = 1 THEN 'PASS' ELSE 'FAIL' END; DELETE #rev;
INSERT @f EXEC Donor.usp_PaymentRefund_Manage @ActionId = 3, @DonationId = @d, @OrganizationId = @Org, @Kind = 1, @UserId = 1, @ExpiryMinutes = 10;
SELECT 'CHECK claim-double-click-refused ' + CASE WHEN EXISTS (SELECT 1 FROM @f WHERE Outcome = 4 AND RefundId = 0) AND (SELECT COUNT(*) FROM Donor.PaymentRefund WHERE DonationId = @d AND IsPending = 1) = 1 THEN 'PASS' ELSE 'FAIL' END; DELETE @f;
SELECT 'CHECK one-pending-unique-index ' + CASE WHEN EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Donor.PaymentRefund') AND name = N'UX_PaymentRefund_Pending' AND is_unique = 1 AND has_filter = 1 AND filter_definition LIKE N'%IsPending%=%1%') THEN 'PASS' ELSE 'FAIL' END;
INSERT @f EXEC Donor.usp_PaymentRefund_Manage @ActionId = 2, @RefundId = @c1, @ProviderReference = NULL, @StatusCode = 2, @StatusMessage = N'This transaction is eligible for Refund, not Void.';
SELECT 'CHECK void-failed-recorded ' + CASE WHEN EXISTS (SELECT 1 FROM @f WHERE Outcome = 1 AND RefundId = @c1 AND PaymentStatusId = 3) AND EXISTS (SELECT 1 FROM Donor.PaymentRefund WHERE RefundId = @c1 AND IsPending = 0 AND IsSucceeded = 0) THEN 'PASS' ELSE 'FAIL' END; DELETE @f;
INSERT @f EXEC Donor.usp_PaymentRefund_Manage @ActionId = 2, @RefundId = @c1, @StatusCode = 0, @StatusMessage = N'Again.';
SELECT 'CHECK complete-twice-refused ' + CASE WHEN EXISTS (SELECT 1 FROM @f WHERE Outcome = 2) AND (SELECT PaymentStatusId FROM Donor.Donations WHERE DonationId = @d) = 3 THEN 'PASS' ELSE 'FAIL' END; DELETE @f;
INSERT @f EXEC Donor.usp_PaymentRefund_Manage @ActionId = 3, @DonationId = @d, @OrganizationId = @Org, @Kind = 2, @UserId = 1, @ExpiryMinutes = 10;
SELECT @c2 = RefundId FROM @f WHERE Outcome = 1; DELETE @f;
UPDATE Donor.PaymentRefund SET CreatedAt = DATEADD(MINUTE, -11, SYSDATETIME()) WHERE RefundId = @c2;
INSERT @f EXEC Donor.usp_PaymentRefund_Manage @ActionId = 3, @DonationId = @d, @OrganizationId = @Org, @Kind = 2, @UserId = 1, @ExpiryMinutes = 10;
SELECT @c3 = RefundId FROM @f WHERE Outcome = 1;
SELECT 'CHECK claim-expired-reclaimed ' + CASE WHEN @c2 > 0 AND @c3 > @c2 AND EXISTS (SELECT 1 FROM Donor.PaymentRefund WHERE RefundId = @c2 AND IsPending = 0) THEN 'PASS' ELSE 'FAIL' END; DELETE @f;
INSERT @f EXEC Donor.usp_PaymentRefund_Manage @ActionId = 2, @RefundId = @c3, @ProviderReference = 'TEST-REF-R', @ProviderFuzeId = 43, @StatusCode = 0, @StatusMessage = N'Refund is done successfully.';
SELECT 'CHECK refund-reversal ' + CASE WHEN EXISTS (SELECT 1 FROM @f WHERE Outcome = 1 AND PaymentStatusId = 5) THEN 'PASS' ELSE 'FAIL' END; DELETE @f;
INSERT @f EXEC Donor.usp_PaymentRefund_Manage @ActionId = 3, @DonationId = @d, @OrganizationId = @Org, @Kind = 2, @UserId = 1, @ExpiryMinutes = 10;
SELECT 'CHECK claim-after-refund-refused ' + CASE WHEN EXISTS (SELECT 1 FROM @f WHERE Outcome = 4) THEN 'PASS' ELSE 'FAIL' END; DELETE @f;
INSERT #find EXEC Donor.usp_Payment_Manage @ActionId = 4, @ProviderReference = 'TEST-REF-R';
SELECT 'CHECK find-refund ' + CASE WHEN (SELECT Kind FROM #find) = 2 THEN 'PASS' ELSE 'FAIL' END; DELETE #find;
INSERT @a EXEC Donor.usp_Payment_Manage @ActionId = 2, @ProviderReference = 'TEST-REF-R', @PaymentStatusId = 5;
SELECT 'CHECK webhook-refund-repeat ' + CASE WHEN EXISTS (SELECT 1 FROM @a WHERE Outcome = 4 AND DonationId = @d) THEN 'PASS' ELSE 'FAIL' END; DELETE @a;

-- 3: claim needs a Primary method (the donor has one now) and a payable organisation (999901 above)
UPDATE Donor.Donations SET PaymentStatusId = 7, ProviderReference = NULL, ProviderFuzeId = NULL, IsAutoPayment = 1, AutoChargeOn = NULL, TransactionOn = CAST(GETDATE() AS date),
       IsRecurringstopped = 0, FuzeId = NULL, ACHTransactionRefId = NULL, MMRecurringTransactionId = NULL WHERE DonationId = @d;
CREATE TABLE #due (DonationId int, Amount decimal(18,2), OrganizationId int, DonorId int);
INSERT #due EXEC Donor.usp_Payment_Manage @ActionId = 3, @Today = '2099-12-31', @EarliestDate = '2000-01-01', @BatchSize = 1000;
SELECT 'CHECK claim-with-primary ' + CASE WHEN EXISTS (SELECT 1 FROM #due WHERE DonationId = @d AND DonorId = @Donor) THEN 'PASS' ELSE 'FAIL' END;

BEGIN TRY EXEC Donor.usp_PaymentMethod_Manage @ActionId = 7; SELECT 'CHECK unknown-action FAIL'; END TRY BEGIN CATCH SELECT 'CHECK unknown-action ' + CASE WHEN ERROR_NUMBER() = 50001 THEN 'PASS' ELSE 'FAIL' END; END CATCH

ROLLBACK TRANSACTION;
PRINT 'rolled back';
