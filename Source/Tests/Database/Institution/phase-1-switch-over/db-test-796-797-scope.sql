-- Institutions, phase IN1: checks of scripts 796 and 797 (dbo.usp_Institution_Manage v2 and dbo.usp_InstitutionParish_Manage v2, the caller's portal: diocese, parish with its
-- missions, congregation with its presences). Everything runs inside one transaction that is rolled back: no row is left behind. Fictional data only; it uses an existing diocese
-- with two parishes and an existing congregation, and creates the presences, two provinces of that congregation (the active presence belongs to the first), the institutions
-- and the links it needs.
-- Run after applying 619 to 797:  sqlcmd -C -I -b -S <server> -d optionccom_parish -U <user> -i db-test-796-797-scope.sql   (password in SQLCMDPASSWORD)
-- Each check prints PASS or FAIL; the last line gives the totals. A mission-parish check runs only when the chosen parish has a mission parish (it prints SKIP otherwise).

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @R int, @Id int, @ParishOwned int, @CongOwned int, @Located int, @Supported int;
DECLARE @Out TABLE (Result int);
DECLARE @Check TABLE (Name nvarchar(200), Ok bit);

DECLARE @DioceseId int = (SELECT TOP (1) d.Id FROM dbo.Diocese AS d WHERE d.IsDeleted = 0
                          AND (SELECT COUNT(1) FROM dbo.Parish AS p WHERE p.DioceseId = d.Id AND p.IsDeleted = 0 AND p.MainParishId IS NULL) >= 2 ORDER BY d.Id);
DECLARE @OtherDioceseId int = (SELECT TOP (1) Id FROM dbo.Diocese WHERE IsDeleted = 0 AND Id <> @DioceseId ORDER BY Id);
-- The parish of the test: a main parish, preferably one with a mission parish.
DECLARE @Parish int = (SELECT TOP (1) p.Id FROM dbo.Parish AS p WHERE p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND p.MainParishId IS NULL
                       ORDER BY CASE WHEN EXISTS (SELECT 1 FROM dbo.Parish AS m WHERE m.MainParishId = p.Id AND m.IsDeleted = 0) THEN 0 ELSE 1 END, p.Id);
DECLARE @Mission int = (SELECT TOP (1) Id FROM dbo.Parish WHERE MainParishId = @Parish AND IsDeleted = 0 ORDER BY Id);
DECLARE @OtherParish int = (SELECT TOP (1) Id FROM dbo.Parish WHERE DioceseId = @DioceseId AND IsDeleted = 0 AND Id <> @Parish AND ISNULL(MainParishId, 0) <> @Parish ORDER BY Id);
DECLARE @CongregationId int = (SELECT TOP (1) c.Id FROM dbo.Congregation AS c
                               WHERE NOT EXISTS (SELECT 1 FROM dbo.CongregationPresence AS p WHERE p.CongregationId = c.Id AND p.IsDeleted = 0
                                                 AND p.DioceseId IN (@DioceseId, ISNULL(@OtherDioceseId, 0)))
                               ORDER BY c.Id);   -- not present yet in either diocese (one presence per diocese and congregation)
DECLARE @Presence int, @WithdrawnPresence int, @Province int, @OtherProvince int;

IF @DioceseId IS NULL OR @OtherParish IS NULL
    THROW 50000, 'No diocese with two main parishes: the test needs one.', 1;
IF @CongregationId IS NULL
    THROW 50000, 'No congregation without a presence in the two dioceses: the test needs one.', 1;

BEGIN TRANSACTION;

-- Two fictional provinces of the congregation (a Provincial's token carries one: Congregation.fn_PortalScope keeps the presences of that province).
INSERT INTO dbo.CongregationProvince (CongregationId, Name, CreatedBy) VALUES (@CongregationId, N'Zz Scope Province A', 1);
SET @Province = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.CongregationProvince (CongregationId, Name, CreatedBy) VALUES (@CongregationId, N'Zz Scope Province B', 1);
SET @OtherProvince = CAST(SCOPE_IDENTITY() AS int);

-- A fictional active presence of the congregation in the diocese (in the first province), and a withdrawn one in another diocese.
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, ProvinceId, Status, CreatedBy) VALUES (@DioceseId, @CongregationId, @Province, 1, 1);
SET @Presence = CAST(SCOPE_IDENTITY() AS int);
IF @OtherDioceseId IS NOT NULL
BEGIN
    INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, Status, WithdrawnOn, CreatedBy) VALUES (@OtherDioceseId, @CongregationId, 2, '2020-01-01', 1);
    SET @WithdrawnPresence = CAST(SCOPE_IDENTITY() AS int);
END

-- Parish caller: insert
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @ParishId = @Parish, @Name = N'Zz Scope Parish School', @InstitutionTypeId = 1,
     @SponsorKind = 2, @SponsorParishId = @Parish, @CreatedBy = 1;
SELECT @ParishOwned = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'796 parish inserts kind 2 of itself', CASE WHEN @ParishOwned > 0 AND EXISTS (SELECT 1 FROM dbo.Institution WHERE Id = @ParishOwned AND SponsorKind = 2 AND SponsorParishId = @Parish AND SponsorPresenceId IS NULL) THEN 1 ELSE 0 END;

INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @ParishId = @Parish, @Name = N'Zz Scope Diocesan Clinic', @InstitutionTypeId = 5,
     @SponsorKind = 1, @CreatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'796 parish may not insert kind 1 (-3)', CASE WHEN @R = -3 THEN 1 ELSE 0 END;

INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @ParishId = @Parish, @Name = N'Zz Scope Other Parish School', @InstitutionTypeId = 1,
     @SponsorKind = 2, @SponsorParishId = @OtherParish, @CreatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'796 parish may not give another parish as owner (-5)', CASE WHEN @R = -5 THEN 1 ELSE 0 END;

IF @Mission IS NOT NULL
BEGIN
    INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @ParishId = @Parish, @Name = N'Zz Scope Mission School', @InstitutionTypeId = 1,
         @SponsorKind = 2, @SponsorParishId = @Mission, @CreatedBy = 1;
    SELECT @R = Result FROM @Out; DELETE @Out;
    INSERT INTO @Check SELECT N'796 main parish may own through its mission (IN24)', CASE WHEN @R > 0 THEN 1 ELSE 0 END;

    INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 2, @DioceseId = @DioceseId, @ParishId = @Mission, @Id = @ParishOwned, @Name = N'Zz Scope Parish School',
         @InstitutionTypeId = 1, @SponsorKind = 2, @SponsorParishId = @Mission, @UpdatedBy = 1;
    SELECT @R = Result FROM @Out; DELETE @Out;
    INSERT INTO @Check SELECT N'796 mission user may not edit its main parish''s institution (not found 0)', CASE WHEN @R = 0 THEN 1 ELSE 0 END;
END
ELSE
    INSERT INTO @Check SELECT N'SKIP  796 mission checks (the parish has no mission parish)', 1;

-- Diocese-owned institutions the parish reads: one located in it, one it supports, one it neither houses nor supports.
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz Scope Located Hospital', @InstitutionTypeId = 4, @SponsorKind = 1,
     @LocatedInParishId = @Parish, @CreatedBy = 1;
SELECT @Located = Result FROM @Out; DELETE @Out;
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz Scope Regional High School', @InstitutionTypeId = 2, @SponsorKind = 1,
     @LocatedInParishId = @OtherParish, @CreatedBy = 1;
SELECT @Supported = Result FROM @Out; DELETE @Out;
INSERT INTO @Out EXEC dbo.usp_InstitutionParish_Manage @ActionId = 1, @DioceseId = @DioceseId, @InstitutionId = @Supported, @ParishId = @Parish, @StartedOn = '2020-09-01', @CreatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'797 diocese links a supporting parish', CASE WHEN @R > 0 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz Scope Unrelated Retreat House', @InstitutionTypeId = 9, @SponsorKind = 1,
     @LocatedInParishId = @OtherParish, @CreatedBy = 1;
SELECT @Id = Result FROM @Out; DELETE @Out;

-- Parish caller: get by id and CanEdit (action 4 uses the same visibility rule as the list, action 5; the list answers two result sets, which INSERT ... EXEC cannot
-- capture, so it is checked through action 4 and by the e2e script)
DECLARE @Get TABLE (Id int, Name nvarchar(200), Code nvarchar(20), InstitutionTypeId int, InstitutionTypeName nvarchar(100), SponsorKind tinyint, DioceseId int, SponsorParishId int,
                    SponsorPresenceId int, OwnerName nvarchar(200), LocatedInParishId int, LocatedInParishName nvarchar(200), CatholicRecognitionOn date, EstablishedOn date,
                    ClosedOn date, ClosedReason nvarchar(500), IsActive bit, CanEdit bit, AddressLine1 nvarchar(200), AddressLine2 nvarchar(200), City nvarchar(100), StateId int,
                    StateName nvarchar(100), ZipCode nvarchar(10), CountryId int, CountryName nvarchar(100), Phone nvarchar(20), Email nvarchar(255), Website nvarchar(255),
                    Motto nvarchar(250), Vision nvarchar(1000), Mission nvarchar(1000), LogoFileName nvarchar(255), StaffCount int, DocumentCount int, SupportingParishCount int);

INSERT INTO @Get EXEC dbo.usp_Institution_Manage @ActionId = 4, @DioceseId = @DioceseId, @ParishId = @Parish, @Id = @ParishOwned;
INSERT INTO @Check SELECT N'796 parish reads its own institution with CanEdit 1', CASE WHEN EXISTS (SELECT 1 FROM @Get WHERE Id = @ParishOwned AND CanEdit = 1) THEN 1 ELSE 0 END;
DELETE @Get;
INSERT INTO @Get EXEC dbo.usp_Institution_Manage @ActionId = 4, @DioceseId = @DioceseId, @ParishId = @Parish, @Id = @Located;
INSERT INTO @Check SELECT N'796 parish reads an institution located in it, CanEdit 0', CASE WHEN EXISTS (SELECT 1 FROM @Get WHERE Id = @Located AND CanEdit = 0) THEN 1 ELSE 0 END;
DELETE @Get;
INSERT INTO @Get EXEC dbo.usp_Institution_Manage @ActionId = 4, @DioceseId = @DioceseId, @ParishId = @Parish, @Id = @Supported;
INSERT INTO @Check SELECT N'796 parish reads an institution it supports, CanEdit 0', CASE WHEN EXISTS (SELECT 1 FROM @Get WHERE Id = @Supported AND CanEdit = 0) THEN 1 ELSE 0 END;
DELETE @Get;
-- A row the caller does not read answers "not found" (0) on a write; action 4 then answers a one-column empty set, which this table cannot take.
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 8, @DioceseId = @DioceseId, @ParishId = @Parish, @Id = @Id, @ClosedOn = '2026-01-31', @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'796 parish does not read an unrelated institution (close answers 0)', CASE WHEN @R = 0 THEN 1 ELSE 0 END;
INSERT INTO @Get EXEC dbo.usp_Institution_Manage @ActionId = 4, @DioceseId = @DioceseId, @Id = @ParishOwned;
INSERT INTO @Check SELECT N'796 diocese reads the parish institution with CanEdit 0', CASE WHEN EXISTS (SELECT 1 FROM @Get WHERE Id = @ParishOwned AND CanEdit = 0) THEN 1 ELSE 0 END;
DELETE @Get;

-- Parish caller: writes on rows it only reads
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 8, @DioceseId = @DioceseId, @ParishId = @Parish, @Id = @Located, @ClosedOn = '2026-01-31', @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'796 parish may not close a diocese institution located in it (-3)', CASE WHEN @R = -3 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 3, @DioceseId = @DioceseId, @ParishId = @Parish, @Id = @Id, @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'796 parish delete of an unrelated institution answers not found (0)', CASE WHEN @R = 0 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 2, @DioceseId = @DioceseId, @Id = @ParishOwned, @Name = N'Zz Scope Parish School', @InstitutionTypeId = 1,
     @SponsorKind = 1, @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'796 diocese may not edit a parish institution (-3)', CASE WHEN @R = -3 THEN 1 ELSE 0 END;

-- Parish caller: supporting parishes (797)
INSERT INTO @Out EXEC dbo.usp_InstitutionParish_Manage @ActionId = 1, @DioceseId = @DioceseId, @UserParishId = @Parish, @InstitutionId = @ParishOwned, @ParishId = @OtherParish,
     @StartedOn = '2021-09-01', @CreatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'797 parish links a supporting parish to its own institution', CASE WHEN @R > 0 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC dbo.usp_InstitutionParish_Manage @ActionId = 1, @DioceseId = @DioceseId, @UserParishId = @Parish, @InstitutionId = @Located, @ParishId = @OtherParish,
     @StartedOn = '2021-09-01', @CreatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'797 parish may not link parishes to a diocese institution (-3)', CASE WHEN @R = -3 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC dbo.usp_InstitutionParish_Manage @ActionId = 1, @DioceseId = @DioceseId, @UserParishId = @Parish, @InstitutionId = @Id, @ParishId = @OtherParish,
     @StartedOn = '2021-09-01', @CreatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'797 parish link on an unrelated institution answers not found (0)', CASE WHEN @R = 0 THEN 1 ELSE 0 END;

-- Congregation caller
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @CongregationId = @CongregationId, @Name = N'Zz Scope Congregation Hospital', @InstitutionTypeId = 4,
     @SponsorKind = 3, @SponsorPresenceId = @Presence, @LocatedInParishId = @Parish, @CreatedBy = 1;
SELECT @CongOwned = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'796 congregation inserts kind 3 in the diocese of its presence', CASE WHEN @CongOwned > 0 AND EXISTS (SELECT 1 FROM dbo.Institution WHERE Id = @CongOwned AND SponsorKind = 3
                                                                                                    AND SponsorPresenceId = @Presence AND DioceseId = @DioceseId) THEN 1 ELSE 0 END;
IF @WithdrawnPresence IS NOT NULL
BEGIN
    INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @CongregationId = @CongregationId, @Name = N'Zz Scope Withdrawn Clinic', @InstitutionTypeId = 5,
         @SponsorKind = 3, @SponsorPresenceId = @WithdrawnPresence, @CreatedBy = 1;
    SELECT @R = Result FROM @Out; DELETE @Out;
    INSERT INTO @Check SELECT N'796 congregation without an active presence there (-11, IN23)', CASE WHEN @R = -11 THEN 1 ELSE 0 END;
END
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @CongregationId = @CongregationId, @Name = N'Zz Scope Congregation Clinic', @InstitutionTypeId = 5,
     @SponsorKind = 1, @SponsorPresenceId = @Presence, @CreatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'796 congregation may not insert kind 1 (-3)', CASE WHEN @R = -3 THEN 1 ELSE 0 END;

INSERT INTO @Get EXEC dbo.usp_Institution_Manage @ActionId = 4, @CongregationId = @CongregationId, @Id = @CongOwned;
INSERT INTO @Check SELECT N'796 congregation reads its institution with CanEdit 1', CASE WHEN EXISTS (SELECT 1 FROM @Get WHERE Id = @CongOwned AND CanEdit = 1) THEN 1 ELSE 0 END;
DELETE @Get;
-- Province scope (a Provincial): the province of the presence reads the institution; another province of the congregation does not (close answers 0, nothing changes).
INSERT INTO @Get EXEC dbo.usp_Institution_Manage @ActionId = 4, @CongregationId = @CongregationId, @ProvinceId = @Province, @Id = @CongOwned;
INSERT INTO @Check SELECT N'796 provincial of the presence''s province reads the institution with CanEdit 1', CASE WHEN EXISTS (SELECT 1 FROM @Get WHERE Id = @CongOwned AND CanEdit = 1) THEN 1 ELSE 0 END;
DELETE @Get;
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 8, @CongregationId = @CongregationId, @ProvinceId = @OtherProvince, @Id = @CongOwned, @ClosedOn = '2026-01-31', @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'796 provincial of another province does not read the institution (close answers 0)', CASE WHEN @R = 0 AND EXISTS (SELECT 1 FROM dbo.Institution WHERE Id = @CongOwned AND IsActive = 1) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC dbo.usp_InstitutionParish_Manage @ActionId = 1, @CongregationId = @CongregationId, @ProvinceId = @OtherProvince, @InstitutionId = @CongOwned, @ParishId = @OtherParish,
     @StartedOn = '2022-01-01', @CreatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'797 provincial of another province may not link a parish (not found 0)', CASE WHEN @R = 0 THEN 1 ELSE 0 END;

INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 8, @CongregationId = @CongregationId, @Id = @ParishOwned, @ClosedOn = '2026-01-31', @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'796 congregation does not read a parish institution (close answers 0)', CASE WHEN @R = 0 THEN 1 ELSE 0 END;
INSERT INTO @Get EXEC dbo.usp_Institution_Manage @ActionId = 4, @DioceseId = @DioceseId, @ParishId = @Parish, @Id = @CongOwned;
INSERT INTO @Check SELECT N'796 parish reads the congregation institution located in it, CanEdit 0', CASE WHEN EXISTS (SELECT 1 FROM @Get WHERE Id = @CongOwned AND CanEdit = 0) THEN 1 ELSE 0 END;
DELETE @Get;

INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 8, @CongregationId = @CongregationId, @Id = @CongOwned, @ClosedOn = '2026-01-31', @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'796 congregation closes its institution', CASE WHEN @R = 1 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 9, @CongregationId = @CongregationId, @Id = @CongOwned, @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'796 congregation reopens its institution', CASE WHEN @R = 1 THEN 1 ELSE 0 END;

INSERT INTO @Out EXEC dbo.usp_InstitutionParish_Manage @ActionId = 1, @CongregationId = @CongregationId, @InstitutionId = @CongOwned, @ParishId = @OtherParish,
     @StartedOn = '2022-01-01', @CreatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'797 congregation links a supporting parish of the institution''s diocese', CASE WHEN @R > 0 THEN 1 ELSE 0 END;

INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 3, @CongregationId = @CongregationId, @Id = @CongOwned, @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'796 congregation deletes its institution (no staff)', CASE WHEN @R = 1 THEN 1 ELSE 0 END;

ROLLBACK TRANSACTION;

SELECT CASE WHEN Ok = 1 THEN N'PASS  ' ELSE N'FAIL  ' END + Name AS Result FROM @Check;
SELECT SUM(CASE WHEN Ok = 1 THEN 1 ELSE 0 END) AS Passed, SUM(CASE WHEN Ok = 0 THEN 1 ELSE 0 END) AS Failed, COUNT(1) AS Total FROM @Check;
