-- Check of script 871 (Family Formation: the partner lookup by Member Reference and date of birth removed; owner request 2026-12-11): ActionId 8 is retired
-- and THROWs like an unknown value, the lookup parameters and the miss limit are gone, ActionId 13 (the other parish's members) and the audit table stay.
-- Nothing is written. Run on the development database after script 871 (connection values only from the user-secrets, the password through SQLCMDPASSWORD):
--   sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-871-family-formation-remove-lookup.sql
SET NOCOUNT ON;
DECLARE @Results TABLE (No int IDENTITY (1, 1), Name nvarchar(200) NOT NULL, Pass bit NOT NULL);
DECLARE @Text nvarchar(max) = OBJECT_DEFINITION(OBJECT_ID(N'Parish.usp_FamilyFormation_Manage'));
DECLARE @ParishId int = (SELECT TOP (1) Id FROM dbo.Parish WHERE IsDeleted = 0 AND MainParishId IS NULL ORDER BY Id);
DECLARE @UserId int = (SELECT TOP (1) Id FROM dbo.UserDetails ORDER BY Id);
DECLARE @Error int = 0;

BEGIN TRY
    EXEC Parish.usp_FamilyFormation_Manage @ActionId = 8, @ParishId = @ParishId, @UserId = @UserId, @RoleId = 1, @PartnerParishId = @ParishId;
END TRY
BEGIN CATCH
    SET @Error = ERROR_NUMBER();
END CATCH;
INSERT INTO @Results (Name, Pass) SELECT N'1 ActionId 8 is retired: it THROWs 50001 like an unknown value', CASE WHEN @Error = 50001 THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'2 the procedure has no ActionId 8 branch and no lookup miss limit',
    CASE WHEN @Text NOT LIKE N'%IF @ActionId = 8%' AND @Text NOT LIKE N'%@LookupBlocked%' AND @Text NOT LIKE N'%@LookupMissLimit%' THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'3 the parameters @MemberCode and @DateOfBirth are gone',
    CASE WHEN NOT EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'Parish.usp_FamilyFormation_Manage') AND name IN (N'@MemberCode', N'@DateOfBirth')) THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'4 ActionId 13 (the other parish''s members) and @Members stay',
    CASE WHEN @Text LIKE N'%IF @ActionId = 13%' AND EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'Parish.usp_FamilyFormation_Manage') AND name = N'@Members') THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'5 Parish.FamilyFormationLookup stays as the audit of ActionIds 1 and 13',
    CASE WHEN OBJECT_ID(N'Parish.FamilyFormationLookup') IS NOT NULL AND (LEN(@Text) - LEN(REPLACE(@Text, N'INSERT INTO Parish.FamilyFormationLookup', N''))) / LEN(N'INSERT INTO Parish.FamilyFormationLookup') = 2 THEN 1 ELSE 0 END;

SELECT No, CASE WHEN Pass = 1 THEN 'PASS' ELSE 'FAIL' END AS Outcome, Name FROM @Results ORDER BY No;
SELECT CONCAT((SELECT COUNT(1) FROM @Results WHERE Pass = 1), '/', (SELECT COUNT(1) FROM @Results), ' passed') AS Summary;
IF EXISTS (SELECT 1 FROM @Results WHERE Pass = 0) THROW 50000, 'db-test-871: a check failed.', 1;
