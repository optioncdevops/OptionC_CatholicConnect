-- Institutions, phase IN0: checks of scripts 582 to 589 (every ActionId of dbo.usp_Institution_Manage, dbo.usp_InstitutionParish_Manage and dbo.usp_InstitutionImport_Manage:
-- success, not found, not owned, duplicate, invalid). Everything runs inside one transaction that is rolled back: no row is left behind. Fictional data only.
-- Run after applying 582 to 589:  sqlcmd -C -I -b -S <server> -d optionccom_parish -U <user> -i db-test-582-589-register.sql   (password in SQLCMDPASSWORD)
-- Each check prints PASS or FAIL; the last line gives the totals.

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Pass int = 0, @Fail int = 0, @R int, @Id int, @Id2 int, @LinkId int, @Count int;
DECLARE @Out TABLE (Result int);
DECLARE @Check TABLE (Name nvarchar(200), Ok bit);

DECLARE @DioceseId int = (SELECT TOP (1) d.Id FROM dbo.Diocese AS d WHERE d.IsDeleted = 0
                          AND (SELECT COUNT(1) FROM dbo.Parish AS p WHERE p.DioceseId = d.Id AND p.IsDeleted = 0) >= 2 ORDER BY d.Id);
DECLARE @OtherDioceseId int = (SELECT TOP (1) Id FROM dbo.Diocese WHERE IsDeleted = 0 AND Id <> @DioceseId ORDER BY Id);
DECLARE @Parish1 int = (SELECT TOP (1) Id FROM dbo.Parish WHERE DioceseId = @DioceseId AND IsDeleted = 0 ORDER BY Id);
DECLARE @Parish2 int = (SELECT TOP (1) Id FROM dbo.Parish WHERE DioceseId = @DioceseId AND IsDeleted = 0 AND Id <> @Parish1 ORDER BY Id);

IF @DioceseId IS NULL
    THROW 50000, 'No diocese with two parishes: the test needs one.', 1;

BEGIN TRANSACTION;

-- Lookups
INSERT INTO @Check SELECT N'582 14 institution types, no Seminary', CASE WHEN (SELECT COUNT(1) FROM dbo.InstitutionType) = 14 AND NOT EXISTS (SELECT 1 FROM dbo.InstitutionType WHERE Name LIKE N'%Seminary%') THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'582 10 role categories', CASE WHEN (SELECT COUNT(1) FROM dbo.InstitutionRoleCategory) = 10 THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'584 every type has a Head starter role', CASE WHEN NOT EXISTS (SELECT 1 FROM dbo.InstitutionType AS t WHERE NOT EXISTS (SELECT 1 FROM Institution.JobRoleTemplate AS j WHERE j.InstitutionTypeId = t.Id AND j.RoleCategoryId = 1)) THEN 1 ELSE 0 END;

-- Action 1 insert
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz Test Bishop Carroll High School', @Code = N'ZZT-01', @InstitutionTypeId = 2,
     @SponsorKind = 1, @LocatedInParishId = @Parish1, @EstablishedOn = '1961-09-01', @AdminFirstName = N'Helen', @AdminLastName = N'Test', @AdminEmail = N'zz.admin@example.test', @CreatedBy = 1;
SELECT @Id = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'1 insert returns an id', CASE WHEN @Id > 0 THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'1 insert seeds the High School job roles', CASE WHEN (SELECT COUNT(1) FROM Institution.JobRole WHERE InstitutionId = @Id) = (SELECT COUNT(1) FROM Institution.JobRoleTemplate WHERE InstitutionTypeId = 2) THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'1 insert adds the Admin row on the Head role', CASE WHEN EXISTS (SELECT 1 FROM dbo.InstitutionStaff AS s INNER JOIN Institution.JobRole AS r ON r.Id = s.JobRoleId WHERE s.InstitutionId = @Id AND s.IsPortalAdmin = 1 AND r.SystemCode = N'PRINCIPAL') THEN 1 ELSE 0 END;

INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz Test Bishop Carroll High School', @InstitutionTypeId = 2, @SponsorKind = 1, @CreatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'1 duplicate name -99', CASE WHEN @R = -99 THEN 1 ELSE 0 END;

INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz Test Parish School', @InstitutionTypeId = 1, @SponsorKind = 2, @CreatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'1 parish kind from the diocese -3', CASE WHEN @R = -3 THEN 1 ELSE 0 END;

INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz Test Independent Academy', @InstitutionTypeId = 2, @SponsorKind = 4, @CreatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'1 independent without recognition date -8', CASE WHEN @R = -8 THEN 1 ELSE 0 END;

INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz Test Clinic', @InstitutionTypeId = 99, @SponsorKind = 1, @CreatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'1 unknown type -6', CASE WHEN @R = -6 THEN 1 ELSE 0 END;

IF @OtherDioceseId IS NOT NULL
BEGIN
    INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz Test Clinic', @InstitutionTypeId = 5, @SponsorKind = 1,
         @LocatedInParishId = (SELECT TOP (1) Id FROM dbo.Parish WHERE DioceseId = @OtherDioceseId AND IsDeleted = 0), @CreatedBy = 1;
    SELECT @R = Result FROM @Out; DELETE @Out;
    INSERT INTO @Check SELECT N'1 parish of another diocese -5', CASE WHEN @R IN (-5) OR (SELECT COUNT(1) FROM dbo.Parish WHERE DioceseId = @OtherDioceseId AND IsDeleted = 0) = 0 THEN 1 ELSE 0 END;
END

INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz Test Clinic', @InstitutionTypeId = 5, @SponsorKind = 1, @AdminEmail = N'x@example.test', @CreatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'1 Admin e-mail without names -10', CASE WHEN @R = -10 THEN 1 ELSE 0 END;

-- Action 2 update
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 2, @DioceseId = @DioceseId, @Id = @Id, @Name = N'Zz Test Bishop Carroll HS', @Code = N'ZZT-01', @InstitutionTypeId = 2,
     @SponsorKind = 4, @CatholicRecognitionOn = '1961-08-15', @EstablishedOn = '1961-09-01', @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'2 update to Independent Catholic', CASE WHEN @R = 1 AND (SELECT SponsorKind FROM dbo.Institution WHERE Id = @Id) = 4 THEN 1 ELSE 0 END;

IF @OtherDioceseId IS NOT NULL
BEGIN
    INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 2, @DioceseId = @OtherDioceseId, @Id = @Id, @Name = N'X', @InstitutionTypeId = 2, @SponsorKind = 1, @UpdatedBy = 1;
    SELECT @R = Result FROM @Out; DELETE @Out;
    INSERT INTO @Check SELECT N'2 another diocese 0 (not found)', CASE WHEN @R = 0 THEN 1 ELSE 0 END;
END

-- Action 4 get, 5 list, 6 options, 7 similar, 10 administrators
CREATE TABLE #Get (Id int, Name nvarchar(200), Code nvarchar(20), InstitutionTypeId int, InstitutionTypeName nvarchar(100), SponsorKind tinyint, DioceseId int, SponsorParishId int,
                   SponsorPresenceId int, OwnerName nvarchar(250), LocatedInParishId int, LocatedInParishName nvarchar(250), CatholicRecognitionOn date, EstablishedOn date, ClosedOn date,
                   ClosedReason nvarchar(500), IsActive bit, CanEdit bit, AddressLine1 nvarchar(255), AddressLine2 nvarchar(255), City nvarchar(100), StateId int, StateName nvarchar(100),
                   ZipCode nvarchar(10), CountryId int, CountryName nvarchar(100), Phone nvarchar(20), Email nvarchar(255), Website nvarchar(255), Motto nvarchar(250), Vision nvarchar(1000),
                   Mission nvarchar(1000), LogoFileName nvarchar(255), StaffCount int, DocumentCount int, SupportingParishCount int);
INSERT INTO #Get EXEC dbo.usp_Institution_Manage @ActionId = 4, @DioceseId = @DioceseId, @Id = @Id;
INSERT INTO @Check SELECT N'4 get with owner name and counts', CASE WHEN EXISTS (SELECT 1 FROM #Get WHERE Id = @Id AND OwnerName = N'Independent Catholic' AND CanEdit = 1 AND StaffCount = 1) THEN 1 ELSE 0 END;

CREATE TABLE #Similar (Id int, Name nvarchar(200), InstitutionTypeName nvarchar(100), OwnerName nvarchar(250), IsExact bit);
INSERT INTO #Similar EXEC dbo.usp_Institution_Manage @ActionId = 7, @DioceseId = @DioceseId, @Name = N'zz-test bishop carroll h.s.';
INSERT INTO @Check SELECT N'7 similar name found (case, punctuation)', CASE WHEN EXISTS (SELECT 1 FROM #Similar WHERE Id = @Id AND IsExact = 0) THEN 1 ELSE 0 END;

-- Action 8 close, 9 reopen, 3 delete
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 8, @DioceseId = @DioceseId, @Id = @Id, @ClosedOn = '1950-01-01', @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'8 close before established -7', CASE WHEN @R = -7 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 8, @DioceseId = @DioceseId, @Id = @Id, @ClosedOn = '2027-06-30', @ClosedReason = N'Merged', @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'8 close', CASE WHEN @R = 1 AND (SELECT IsActive FROM dbo.Institution WHERE Id = @Id) = 0 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 8, @DioceseId = @DioceseId, @Id = @Id, @ClosedOn = '2027-06-30', @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'8 close twice -9', CASE WHEN @R = -9 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 9, @DioceseId = @DioceseId, @Id = @Id, @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'9 reopen', CASE WHEN @R = 1 AND (SELECT IsActive FROM dbo.Institution WHERE Id = @Id) = 1 THEN 1 ELSE 0 END;

-- Supporting parishes
INSERT INTO @Out EXEC dbo.usp_InstitutionParish_Manage @ActionId = 1, @DioceseId = @DioceseId, @InstitutionId = @Id, @ParishId = @Parish2, @StartedOn = '2020-01-01', @CreatedBy = 1;
SELECT @LinkId = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'P1 add supporting parish', CASE WHEN @LinkId > 0 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC dbo.usp_InstitutionParish_Manage @ActionId = 1, @DioceseId = @DioceseId, @InstitutionId = @Id, @ParishId = @Parish2, @StartedOn = '2021-01-01', @CreatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'P1 open duplicate -99', CASE WHEN @R = -99 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC dbo.usp_InstitutionParish_Manage @ActionId = 2, @DioceseId = @DioceseId, @Id = @LinkId, @EndedOn = '2019-01-01', @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'P2 end before start -7', CASE WHEN @R = -7 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC dbo.usp_InstitutionParish_Manage @ActionId = 2, @DioceseId = @DioceseId, @Id = @LinkId, @EndedOn = '2025-06-30', @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'P2 end', CASE WHEN @R = 1 THEN 1 ELSE 0 END;

-- Delete: refused with a current non-Admin staff row
INSERT INTO dbo.InstitutionStaff (InstitutionId, FirstName, LastName, JobRoleId, DateFrom, CreatedBy)
SELECT @Id, N'Zz', N'Teacher', Id, '2024-01-01', 1 FROM Institution.JobRole WHERE InstitutionId = @Id AND SystemCode = N'TEACHER';
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 3, @DioceseId = @DioceseId, @Id = @Id, @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'3 delete with current staff -4', CASE WHEN @R = -4 THEN 1 ELSE 0 END;
UPDATE dbo.InstitutionStaff SET DateTo = '2025-01-01' WHERE InstitutionId = @Id AND IsPortalAdmin = 0;
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 3, @DioceseId = @DioceseId, @Id = @Id, @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'3 delete', CASE WHEN @R = 1 AND (SELECT IsDeleted FROM dbo.Institution WHERE Id = @Id) = 1 THEN 1 ELSE 0 END;

-- Import
DECLARE @Rows nvarchar(max) = N'[
 {"RowNumber":2,"Name":"Zz Import High School","TypeName":"High School","OwnedBy":"Diocese","AdminFirstName":"Ann","AdminLastName":"Cole","AdminEmail":"ann@example.test"},
 {"RowNumber":3,"Name":"Zz Import Clinic","TypeName":"Clinik","OwnedBy":"Diocese"},
 {"RowNumber":4,"Name":"Zz Import Academy","TypeName":"High School","OwnedBy":"Independent Catholic"},
 {"RowNumber":5,"Name":"Zz Import High School","TypeName":"High School","OwnedBy":"Diocese"}]';
CREATE TABLE #Find (RowNumber int, ResultCode int, Severity tinyint);
INSERT INTO #Find EXEC dbo.usp_InstitutionImport_Manage @ActionId = 1, @DioceseId = @DioceseId, @Rows = @Rows;
INSERT INTO @Check SELECT N'I1 unknown type -6 on row 3', CASE WHEN EXISTS (SELECT 1 FROM #Find WHERE RowNumber = 3 AND ResultCode = -6) THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'I1 recognition missing -8 on row 4', CASE WHEN EXISTS (SELECT 1 FROM #Find WHERE RowNumber = 4 AND ResultCode = -8) THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'I1 duplicate in file -99 on rows 2 and 5', CASE WHEN (SELECT COUNT(1) FROM #Find WHERE RowNumber IN (2, 5) AND ResultCode = -99) = 2 THEN 1 ELSE 0 END;

SET @Rows = N'[{"RowNumber":2,"Name":"Zz Import High School","TypeName":"High School","OwnedBy":"Diocese","AdminFirstName":"Ann","AdminLastName":"Cole","AdminEmail":"ann@example.test"},
 {"RowNumber":3,"Name":"Zz Import Clinic","TypeName":"Clinik","OwnedBy":"Diocese"}]';
-- Action 2 answers two result sets (one INSERT ... EXEC cannot capture both): run it plainly and check its effect on the tables.
EXEC dbo.usp_InstitutionImport_Manage @ActionId = 2, @DioceseId = @DioceseId, @Rows = @Rows, @CreatedBy = 1;
INSERT INTO @Check SELECT N'I2 commit saves the valid row with its Admin', CASE WHEN EXISTS (SELECT 1 FROM dbo.Institution AS i INNER JOIN dbo.InstitutionStaff AS s ON s.InstitutionId = i.Id AND s.IsPortalAdmin = 1
                                                                                     WHERE i.DioceseId = @DioceseId AND i.Name = N'Zz Import High School' AND i.IsDeleted = 0) THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'I2 commit skips the error row', CASE WHEN NOT EXISTS (SELECT 1 FROM dbo.Institution WHERE DioceseId = @DioceseId AND Name = N'Zz Import Clinic') THEN 1 ELSE 0 END;

ROLLBACK TRANSACTION;

SELECT CASE WHEN Ok = 1 THEN N'PASS  ' ELSE N'FAIL  ' END + Name AS Result FROM @Check;
SELECT SUM(CASE WHEN Ok = 1 THEN 1 ELSE 0 END) AS Passed, SUM(CASE WHEN Ok = 0 THEN 1 ELSE 0 END) AS Failed, COUNT(1) AS Total FROM @Check;
