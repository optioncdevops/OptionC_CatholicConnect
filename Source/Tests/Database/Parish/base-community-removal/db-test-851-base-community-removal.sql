-- Row checks of script 851_Parish_BaseCommunity_Remove.sql (Base Community removed from the Parish portal, owner request 2026-12-08; the data is kept).
-- Everything is inserted inside ONE transaction that is rolled back at the end; the results live in a table variable, so they survive the rollback.
--   C1 Parish.ModuleFeature 44 is inactive.
--   C2 the Custom Report catalogue has no BaseCommunityName column (rows 7 and 210 gone) and no saved report refers to them.
--   C3 Parish.usp_BaseCommunity_Manage is dropped.
--   C4 Parish.usp_Family_Manage has no @BaseCommunityId parameter.
--   C5 an update (ActionId 2) of a family that belongs to a base community answers 1 and keeps Parish.Family.BaseCommunityId.
--   C6 the update leaves the president of that base community as it was (the presidency step of 511 is gone).
--   C7 the update still changes the other columns (the address).
-- Run on the development database after script 851 (connection values only from the Parish API configuration, the password through SQLCMDPASSWORD):
--   sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-851-base-community-removal.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Results TABLE (Id varchar(10), CaseText nvarchar(200), Expected nvarchar(100), Actual nvarchar(100));
DECLARE @d int, @p int, @state int, @community int, @family int, @head int, @outcome int, @kept int, @president int, @address nvarchar(255);

INSERT INTO @Results SELECT 'C1', N'Menu 44 Base Community inactive', N'0', CAST(IsActive AS nvarchar(5)) FROM Parish.ModuleFeature WHERE Id = 44;
INSERT INTO @Results SELECT 'C2', N'Report catalogue BaseCommunityName rows and saved references', N'0 0',
    CONCAT((SELECT COUNT(*) FROM Parish.CustomReportColumn WHERE ColumnName = N'BaseCommunityName'), N' ', (SELECT COUNT(*) FROM Parish.CustomReportColumnRef WHERE ColumnId IN (7, 210)));
INSERT INTO @Results SELECT 'C3', N'usp_BaseCommunity_Manage dropped', N'dropped', CASE WHEN OBJECT_ID(N'Parish.usp_BaseCommunity_Manage') IS NULL THEN N'dropped' ELSE N'exists' END;
INSERT INTO @Results SELECT 'C4', N'usp_Family_Manage without @BaseCommunityId', N'0',
    CAST((SELECT COUNT(*) FROM sys.parameters WHERE object_id = OBJECT_ID(N'Parish.usp_Family_Manage') AND name = N'@BaseCommunityId') AS nvarchar(5));

BEGIN TRANSACTION;

SET @state = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id);
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ BC851 Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZBC851', N'ZZ BC851 Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', @state, N'12345', 1, N'5550000000', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO Parish.BaseCommunity (ParishId, Name, AreaCovered, EstablishedOn) VALUES (@p, N'ZZ Ward', N'North', '2005-01-01'); SET @community = SCOPE_IDENTITY();
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, StateId, ZipCode, CountryId, BaseCommunityId)
VALUES (@p, N'ZBC851-F1', N'ZZFamily', N'5551110000', N'zz.bc851.f1@plan.local', N'1 Family Road', N'Town', @state, N'12345', 1, @community); SET @family = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId)
VALUES (@p, @family, N'ZBC851-M1', N'Anna', N'ZZFamily', '1980-01-01', 1, 1, 1, N'5551110001', 1); SET @head = SCOPE_IDENTITY();
UPDATE Parish.Family SET HeadMemberId = @head WHERE Id = @family;
UPDATE Parish.BaseCommunity SET PresidentMemberId = @head WHERE Id = @community;

DECLARE @SaveRows TABLE (Result int);
INSERT INTO @SaveRows
EXEC Parish.usp_Family_Manage @ActionId = 2, @ParishId = @p, @Id = @family, @Name = N'ZZFamily', @HomePhone = N'5551110000', @Email = N'zz.bc851.f1@plan.local',
     @AddressLine1 = N'2 Family Road', @City = N'Town', @StateId = @state, @ZipCode = N'12345', @CountryId = 1, @IsMailingSameAsPhysical = 1, @IsActive = 1, @UpdatedBy = 1;
SET @outcome = (SELECT TOP (1) Result FROM @SaveRows);
SELECT @kept = BaseCommunityId, @address = AddressLine1 FROM Parish.Family WHERE Id = @family;
SET @president = (SELECT PresidentMemberId FROM Parish.BaseCommunity WHERE Id = @community);

INSERT INTO @Results VALUES ('C5', N'Update answers 1 and keeps the base community', N'1 kept', CONCAT(@outcome, N' ', CASE WHEN @kept = @community THEN N'kept' ELSE N'lost' END));
INSERT INTO @Results VALUES ('C6', N'Update leaves the president as it was', N'kept', CASE WHEN @president = @head THEN N'kept' ELSE N'cleared' END);
INSERT INTO @Results VALUES ('C7', N'Update changes the address', N'2 Family Road', @address);

ROLLBACK TRANSACTION;

SELECT Id, CASE WHEN Expected = Actual THEN 'Pass' ELSE 'FAIL' END AS Status, CaseText, Expected, Actual FROM @Results ORDER BY Id;
SELECT CONCAT(SUM(CASE WHEN Expected = Actual THEN 1 ELSE 0 END), N'/', COUNT(*), N' passed') AS Summary FROM @Results;
SELECT CASE WHEN NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Code = N'ZBC851') THEN 'Rolled back' ELSE 'ROWS LEFT' END AS Cleanup;
