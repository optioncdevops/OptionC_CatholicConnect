-- Check of script 867 (Enable Registration Link saved on New Registrations, optional id prefixes, owner requests 2026-12-11): calls
-- Parish.usp_ParishSetting_Manage ActionId 6 (set the switch) and ActionId 2 (General Settings save) on one live main parish inside a transaction that is
-- rolled back at the end, so nothing stays changed.
-- Run on the development database after script 867 (connection values only from the user-secrets, the password through SQLCMDPASSWORD):
--   sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-867-registration-link-switch.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @Results TABLE (No int IDENTITY (1, 1), Name nvarchar(200) NOT NULL, Pass bit NOT NULL);
DECLARE @Out TABLE (Result int NOT NULL);
DECLARE @ParishId int = (SELECT TOP (1) Id FROM dbo.Parish WHERE MainParishId IS NULL AND IsDeleted = 0 ORDER BY Id);
DECLARE @MissionId int = (SELECT TOP (1) Id FROM dbo.Parish WHERE MainParishId IS NOT NULL AND IsDeleted = 0 ORDER BY Id);
DECLARE @UserId int = (SELECT TOP (1) Id FROM dbo.UserDetails ORDER BY Id);
DECLARE @Before bit, @MissionBefore bit, @Thrown int = 0;

IF @ParishId IS NULL THROW 50000, 'db-test-867: no live main parish to test with.', 1;

BEGIN TRANSACTION;

-- 1 to 4: ActionId 6 sets only the switch of the parish.
DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_ParishSetting_Manage @ActionId = 6, @ParishId = @ParishId, @IsMemberRegistrationEnabled = 1, @UpdatedBy = @UserId;
INSERT INTO @Results (Name, Pass)
SELECT N'1 ActionId 6 on answers 1 and turns the switch on',
    CASE WHEN (SELECT Result FROM @Out) = 1 AND (SELECT IsMemberRegistrationEnabled FROM dbo.Parish WHERE Id = @ParishId) = 1 THEN 1 ELSE 0 END;

DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_ParishSetting_Manage @ActionId = 6, @ParishId = @ParishId, @IsMemberRegistrationEnabled = 0, @UpdatedBy = @UserId;
INSERT INTO @Results (Name, Pass)
SELECT N'2 ActionId 6 off answers 1 and turns the switch off, UpdatedBy is the caller',
    CASE WHEN (SELECT Result FROM @Out) = 1 AND EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsMemberRegistrationEnabled = 0 AND UpdatedBy = @UserId) THEN 1 ELSE 0 END;

DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_ParishSetting_Manage @ActionId = 6, @ParishId = @ParishId, @IsMemberRegistrationEnabled = NULL, @UpdatedBy = @UserId;
INSERT INTO @Results (Name, Pass)
SELECT N'3 ActionId 6 without a value answers 0 and changes nothing',
    CASE WHEN (SELECT Result FROM @Out) = 0 AND (SELECT IsMemberRegistrationEnabled FROM dbo.Parish WHERE Id = @ParishId) = 0 THEN 1 ELSE 0 END;

DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_ParishSetting_Manage @ActionId = 6, @ParishId = -1, @IsMemberRegistrationEnabled = 1, @UpdatedBy = @UserId;
INSERT INTO @Results (Name, Pass) SELECT N'4 ActionId 6 for an unknown parish answers 0', CASE WHEN (SELECT Result FROM @Out) = 0 THEN 1 ELSE 0 END;

-- 5: a mission parish has no registration link (as usp_Registration_Manage ActionId 7).
IF @MissionId IS NOT NULL
BEGIN
    SET @MissionBefore = (SELECT IsMemberRegistrationEnabled FROM dbo.Parish WHERE Id = @MissionId);
    DELETE FROM @Out;
    INSERT INTO @Out EXEC Parish.usp_ParishSetting_Manage @ActionId = 6, @ParishId = @MissionId, @IsMemberRegistrationEnabled = 1, @UpdatedBy = @UserId;
END
INSERT INTO @Results (Name, Pass)
SELECT N'5 ActionId 6 for a mission parish answers 0 and changes nothing (passes when the database has no mission parish)',
    CASE WHEN @MissionId IS NULL OR ((SELECT Result FROM @Out) = 0 AND (SELECT IsMemberRegistrationEnabled FROM dbo.Parish WHERE Id = @MissionId) = @MissionBefore) THEN 1 ELSE 0 END;

-- 6 to 8: ActionId 2 (General Settings save) keeps the switch and stores blank prefixes as NULL.
DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_ParishSetting_Manage @ActionId = 6, @ParishId = @ParishId, @IsMemberRegistrationEnabled = 1, @UpdatedBy = @UserId;
SET @Before = (SELECT IsMemberRegistrationEnabled FROM dbo.Parish WHERE Id = @ParishId);
DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_ParishSetting_Manage @ActionId = 2, @ParishId = @ParishId, @IsAutomaticCode = 1, @FamilyCodePrefix = N'  ', @MemberCodePrefix = N'',
                     @StaffCodePrefix = NULL, @BaptismCodePrefix = N' BA ', @EucharistCodePrefix = NULL, @ConfirmationCodePrefix = NULL, @MatrimonyCodePrefix = NULL,
                     @AnointingCodePrefix = NULL, @BereavementCodePrefix = NULL, @AllowFamilyHeadUpdate = 0, @AllowMemberContactUpdate = 0, @UpdatedBy = @UserId;
INSERT INTO @Results (Name, Pass)
SELECT N'6 ActionId 2 without the switch answers 1 and keeps the switch on',
    CASE WHEN (SELECT Result FROM @Out) = 1 AND @Before = 1 AND (SELECT IsMemberRegistrationEnabled FROM dbo.Parish WHERE Id = @ParishId) = 1 THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass)
SELECT N'7 ActionId 2 stores blank and missing prefixes as NULL',
    CASE WHEN EXISTS (SELECT 1 FROM Parish.ParishSetting WHERE ParishId = @ParishId AND FamilyCodePrefix IS NULL AND MemberCodePrefix IS NULL AND StaffCodePrefix IS NULL
                                                                  AND EucharistCodePrefix IS NULL AND BereavementCodePrefix IS NULL) THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass)
SELECT N'8 ActionId 2 stores a prefix trimmed',
    CASE WHEN EXISTS (SELECT 1 FROM Parish.ParishSetting WHERE ParishId = @ParishId AND BaptismCodePrefix = N'BA' AND IsAutomaticCode = 1) THEN 1 ELSE 0 END;

IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;

-- 9: an unknown ActionId ends in THROW 50001 (outside the transaction: under XACT_ABORT the THROW would doom it).
BEGIN TRY
    EXEC Parish.usp_ParishSetting_Manage @ActionId = 7, @ParishId = @ParishId;
END TRY
BEGIN CATCH
    SET @Thrown = ERROR_NUMBER();
END CATCH
INSERT INTO @Results (Name, Pass) SELECT N'9 ActionId 7 is unknown and ends in THROW 50001', CASE WHEN @Thrown = 50001 THEN 1 ELSE 0 END;


SELECT No, Name, CASE Pass WHEN 1 THEN 'PASS' ELSE 'FAIL' END AS Result FROM @Results ORDER BY No;
SELECT SUM(CAST(Pass AS int)) AS Passed, COUNT(*) AS Total FROM @Results;
IF EXISTS (SELECT 1 FROM @Results WHERE Pass = 0) THROW 50000, 'db-test-867: a check failed.', 1;
