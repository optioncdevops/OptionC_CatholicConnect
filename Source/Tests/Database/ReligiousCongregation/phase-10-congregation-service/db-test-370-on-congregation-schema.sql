-- RC10 copy of phase-8-approvals/db-test-370-congregation-approval.sql with the moved objects renamed (dbo.usp_CongregationPortal*_Manage -> Congregation.usp_*_Manage, dbo.fn_CongregationPortalScope -> Congregation.fn_PortalScope,
-- dbo.usp_CongregationAuthentication_Manage / dbo.usp_CongregationPasswordReset_Manage -> Congregation.usp_Authentication_Manage / usp_PasswordReset_Manage, scripts 443 to 453);
-- the cases and expected values are unchanged, so a pass shows the moved procedures behave as before. Rolled back like the original.
-- Database cases of scripts 370 to 378 (phase RC8): every ActionId of dbo.usp_CongregationApproval_Manage (list filters, search, paging, default order, scope by diocese and type,
-- get, approve, decline with and without a note, approve or decline a row that is not pending, pending counts), dbo.usp_CongregationPresence_PortalManaged (each item kind, a
-- Provincial of the province, of another province, a Local Superior, an inactive account, another diocese or type) and the PendingApprovalCount of Congregation.usp_Portal_Manage v2.
-- Depends on the RC7 columns (scripts 390 and 403, applied). Everything runs inside ONE transaction on fictional dioceses, masters, presences and persons and is rolled back at the end;
-- no row stays. The unknown-ActionId case runs after the rollback. The list cases (L1 to L15) are printed with the expected rows (a list answers two result sets, which INSERT ... EXEC cannot hold).
-- Run: sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-370-congregation-approval.sql   (the password only through SQLCMDPASSWORD, never in a file)
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @log TABLE (No int IDENTITY (1, 1), CaseName nvarchar(200), Actual int NULL, Expected int NULL, Positive bit NOT NULL DEFAULT (0));
DECLARE @r TABLE (Result int);
DECLARE @row TABLE (No int IDENTITY (1, 1), ItemKind tinyint, Id int, PresenceId int, CongregationName nvarchar(250), CongregationAbbreviation nvarchar(20), MemberId int, FirstName nvarchar(100),
                    LastName nvarchar(100), AssignmentKind tinyint, LinkKind tinyint, PlaceName nvarchar(500), PlaceDetail nvarchar(500), RoleName nvarchar(100), StartDate date,
                    ProposedOn datetime2(3), ApprovalStatus tinyint, ApprovalNote nvarchar(1000), ApprovedAt datetime2, ApprovedByName nvarchar(250), RoleNote nvarchar(100),
                    IsTemporary bit, ExpectedEndDate date, EndDate date, AgreementValidTo date, Notes nvarchar(1000));
DECLARE @pc TABLE (PresenceId int, PendingCount int);
DECLARE @pm TABLE (PresenceId int, IsPortalManaged bit);
DECLARE @dash TABLE (DioceseCount int, HouseCount int, MemberCount int, InFormationCount int, AwayNowCount int, OverdueCount int, PendingApprovalCount int);
DECLARE @pres TABLE (Id int, DioceseId int, DioceseName nvarchar(250), ProvinceId int, ProvinceName nvarchar(150), ArrivedOn date, Status tinyint, AgreementValidTo date, HouseCount int,
                     MemberCount int, AwayNowCount int, WithdrawnOn date NULL, AgreementSignedOn date NULL, ContactName nvarchar(150) NULL, ContactEmail nvarchar(255) NULL,
                     ContactPhone nvarchar(20) NULL, Notes nvarchar(max) NULL, ParishCount int NULL);

-- ===== test data =====
DECLARE @country int = (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 ORDER BY Id);
DECLARE @desig int = (SELECT TOP (1) Id FROM dbo.Designation ORDER BY Id);
DECLARE @approver int = (SELECT TOP (1) Id FROM dbo.UserDetails WHERE IsDeleted = 0 ORDER BY Id);
DECLARE @portalUser int = (SELECT TOP (1) u.Id FROM dbo.UserDetails AS u WHERE u.IsDeleted = 0 AND NOT EXISTS (SELECT 1 FROM dbo.CongregationUser AS cu WHERE cu.UserId = u.Id) ORDER BY u.Id DESC);
DECLARE @d1 int, @d2 int;
INSERT INTO dbo.Diocese (Name, CountryId) VALUES (N'ZZ RC8 Diocese One', @country); SET @d1 = SCOPE_IDENTITY();
INSERT INTO dbo.Diocese (Name, CountryId) VALUES (N'ZZ RC8 Diocese Two', @country); SET @d2 = SCOPE_IDENTITY();
DECLARE @c int, @cw int;
INSERT INTO dbo.Congregation (CongregationType, Name, Abbreviation, CanonicalRight, InstituteForm) VALUES (1, N'ZZ RC8 Men', N'ZZM', 1, 1); SET @c = SCOPE_IDENTITY();
INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm) VALUES (2, N'ZZ RC8 Women', 1, 1); SET @cw = SCOPE_IDENTITY();
DECLARE @vA int, @vB int;
INSERT INTO dbo.CongregationProvince (CongregationId, Name) VALUES (@c, N'ZZ RC8 Province A'); SET @vA = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationProvince (CongregationId, Name) VALUES (@c, N'ZZ RC8 Province B'); SET @vB = SCOPE_IDENTITY();
DECLARE @p1 int, @p2 int, @pw int;
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, ProvinceId) VALUES (@d1, @c, @vA); SET @p1 = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, ProvinceId) VALUES (@d2, @c, @vB); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId) VALUES (@d1, @cw); SET @pw = SCOPE_IDENTITY();
DECLARE @h1 int, @h2 int;
INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId) VALUES (@p1, N'ZZ RC8 House One', 1); SET @h1 = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId) VALUES (@p2, N'ZZ RC8 House Two', 1); SET @h2 = SCOPE_IDENTITY();
DECLARE @pa1 int;
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@d1, N'ZZRC8P1', N'ZZ RC8 Parish One', N'Patron', '2000-01-01', '2000-01-01', N'Line', N'Parish Town', N'00001', @country, N'0000000000'); SET @pa1 = SCOPE_IDENTITY();
DECLARE @rA int, @rW int, @rD int;
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (8, @d1, N'Zza', N'Zzrceight A', '1970-01-01', @desig, N'0000000000', N'zz.rc8.a@example.org', N'Line', N'Town', N'00001', @country); SET @rA = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (9, @d1, N'Zzw', N'Zzrceight W', '1971-01-01', @desig, N'0000000000', N'zz.rc8.w@example.org', N'Line', N'Town', N'00001', @country); SET @rW = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (8, @d2, N'Zzd', N'Zzrceight D', '1972-01-01', @desig, N'0000000000', N'zz.rc8.d@example.org', N'Line', N'Town', N'00001', @country); SET @rD = SCOPE_IDENTITY();
DECLARE @mA int, @mW int, @mD int;
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId) VALUES (@p1, @rA); SET @mA = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId) VALUES (@pw, @rW); SET @mW = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId) VALUES (@p2, @rD); SET @mD = SCOPE_IDENTITY();
DECLARE @a1 int, @a2 int, @a3 int, @a4 int, @aw int, @ad int, @abs int, @wk int;
INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, ParishId, RoleId, StartDate, ApprovalStatus) VALUES (@mA, 4, @pa1, 8, '2026-01-01', 1); SET @a1 = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, PlaceName, RoleId, StartDate, ApprovalStatus) VALUES (@mA, 5, N'ZZ RC8 Chancery', 13, '2026-02-01', 1); SET @a2 = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, ParishId, RoleId, StartDate, EndDate, ApprovalStatus) VALUES (@mA, 4, @pa1, 9, '2020-01-01', '2021-01-01', 2); SET @a3 = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, HouseId, RoleId, StartDate) VALUES (@mA, 1, @h1, 7, '2020-01-01'); SET @a4 = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, PlaceName, RoleId, StartDate, ApprovalStatus) VALUES (@mW, 5, N'ZZ RC8 Office W', 13, '2026-01-01', 1); SET @aw = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, PlaceName, RoleId, StartDate, ApprovalStatus) VALUES (@mD, 5, N'ZZ RC8 Office D', 13, '2026-01-01', 1); SET @ad = SCOPE_IDENTITY();
DECLARE @l1 int, @lw int;
INSERT INTO dbo.CongregationParish (PresenceId, ParishId, LinkKind, StartedOn, ApprovalStatus) VALUES (@p1, @pa1, 1, '2026-03-01', 1); SET @l1 = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationParish (PresenceId, ParishId, LinkKind, StartedOn, ApprovalStatus) VALUES (@pw, @pa1, 1, '2026-03-01', 1); SET @lw = SCOPE_IDENTITY();
DECLARE @purpose int = (SELECT TOP (1) Id FROM dbo.AbsencePurpose ORDER BY Id);
INSERT INTO dbo.CongregationAbsence (MemberId, AbsencePurposeId, CountryId, City, StartDate) VALUES (@mA, @purpose, @country, N'Away Town', '2026-01-01'); SET @abs = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationWork (PresenceId, Name, WorkTypeId) VALUES (@p1, N'ZZ RC8 Work', (SELECT TOP (1) Id FROM dbo.CongregationWorkType ORDER BY Id)); SET @wk = SCOPE_IDENTITY();

-- ===== 1 list =====
PRINT '--- L1 diocese One, men: a1, a2, a3, l1 (not the residence, not another diocese or type) (expected 4 row(s);)';
PRINT '--- L2 default order: the approved row last (expected 1 row(s) WHERE No = 4 AND ApprovalStatus = 2;)';
PRINT '--- L3 default order: pending first, newest proposal first; rows of one transaction share CreatedAt, so the tie-breaker kind then id: a1, a2, l1, then a3';
PRINT '--- L4 place names: parish, office, link parish (expected 4 row(s) WHERE PlaceName IN (N''ZZ RC8 Parish One'', N''ZZ RC8 Chancery'');)';
PRINT '--- L5 member names on assignments only (expected 3 row(s) WHERE LastName = N''Zzrceight A'';)';
EXEC dbo.usp_CongregationApproval_Manage @ActionId = 1, @DioceseId = @d1, @CongregationType = 1, @PageSize = 50;
PRINT '--- L6 status Pending (expected 3 row(s);)';
EXEC dbo.usp_CongregationApproval_Manage @ActionId = 1, @DioceseId = @d1, @CongregationType = 1, @ApprovalStatus = 1, @PageSize = 50;
PRINT '--- L7 item kind Parish Link (expected 1 row(s) WHERE ItemKind = 2;)';
EXEC dbo.usp_CongregationApproval_Manage @ActionId = 1, @DioceseId = @d1, @CongregationType = 1, @ItemKind = 2, @PageSize = 50;
PRINT '--- L8 assignment kind 5 (links left out) (expected 1 row(s) WHERE Id = @a2;)';
EXEC dbo.usp_CongregationApproval_Manage @ActionId = 1, @DioceseId = @d1, @CongregationType = 1, @AssignmentKind = 5, @PageSize = 50;
PRINT '--- L9 search member last name (expected 3 row(s);)';
EXEC dbo.usp_CongregationApproval_Manage @ActionId = 1, @DioceseId = @d1, @CongregationType = 1, @Search = N'Zzrceight', @PageSize = 50;
PRINT '--- L10 search place name (expected 3 row(s);)';
EXEC dbo.usp_CongregationApproval_Manage @ActionId = 1, @DioceseId = @d1, @CongregationType = 1, @Search = N'ZZ RC8 Parish', @PageSize = 50;
PRINT '--- L11 search congregation abbreviation (expected 4 row(s);)';
EXEC dbo.usp_CongregationApproval_Manage @ActionId = 1, @DioceseId = @d1, @CongregationType = 1, @Search = N'ZZM', @PageSize = 50;
PRINT '--- L12 presence of another diocese: none (expected 0 row(s);)';
EXEC dbo.usp_CongregationApproval_Manage @ActionId = 1, @DioceseId = @d1, @CongregationType = 1, @PresenceId = @p2, @PageSize = 50;
PRINT '--- L13 women type: aw and lw only (expected 2 row(s);)';
EXEC dbo.usp_CongregationApproval_Manage @ActionId = 1, @DioceseId = @d1, @CongregationType = 2, @PageSize = 50;
PRINT '--- L14 page 2 of size 3: one row (expected 1 row(s);)';
EXEC dbo.usp_CongregationApproval_Manage @ActionId = 1, @DioceseId = @d1, @CongregationType = 1, @PageNumber = 2, @PageSize = 3;
PRINT '--- L15 sort place descending: the parish first (expected 1 row(s) WHERE No = 1 AND PlaceName = N''ZZ RC8 Parish One'';)';
EXEC dbo.usp_CongregationApproval_Manage @ActionId = 1, @DioceseId = @d1, @CongregationType = 1, @SortBy = N'place', @SortDescending = 1, @PageSize = 50;

-- ===== 2 get =====
DELETE FROM @row; INSERT INTO @row (ItemKind, Id, PresenceId, CongregationName, CongregationAbbreviation, MemberId, FirstName, LastName, AssignmentKind, LinkKind, PlaceName, PlaceDetail, RoleName, StartDate, ProposedOn, ApprovalStatus, ApprovalNote, ApprovedAt, ApprovedByName, RoleNote, IsTemporary, ExpectedEndDate, EndDate, AgreementValidTo, Notes) EXEC dbo.usp_CongregationApproval_Manage @ActionId = 2, @DioceseId = @d1, @CongregationType = 1, @ItemKind = 1, @Id = @a1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'G1 get a1: parish, role, member', COUNT(1), 1 FROM @row WHERE Id = @a1 AND PlaceName = N'ZZ RC8 Parish One' AND RoleName IS NOT NULL AND MemberId = @mA;
DELETE FROM @row; INSERT INTO @row (ItemKind, Id, PresenceId, CongregationName, CongregationAbbreviation, MemberId, FirstName, LastName, AssignmentKind, LinkKind, PlaceName, PlaceDetail, RoleName, StartDate, ProposedOn, ApprovalStatus, ApprovalNote, ApprovedAt, ApprovedByName, RoleNote, IsTemporary, ExpectedEndDate, EndDate, AgreementValidTo, Notes) EXEC dbo.usp_CongregationApproval_Manage @ActionId = 2, @DioceseId = @d1, @CongregationType = 1, @ItemKind = 2, @Id = @l1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'G2 get l1: link kind, parish', COUNT(1), 1 FROM @row WHERE Id = @l1 AND LinkKind = 1 AND PlaceName = N'ZZ RC8 Parish One';
DELETE FROM @row; INSERT INTO @row (ItemKind, Id, PresenceId, CongregationName, CongregationAbbreviation, MemberId, FirstName, LastName, AssignmentKind, LinkKind, PlaceName, PlaceDetail, RoleName, StartDate, ProposedOn, ApprovalStatus, ApprovalNote, ApprovedAt, ApprovedByName, RoleNote, IsTemporary, ExpectedEndDate, EndDate, AgreementValidTo, Notes) EXEC dbo.usp_CongregationApproval_Manage @ActionId = 2, @DioceseId = @d1, @CongregationType = 1, @ItemKind = 1, @Id = @ad;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'G3 get an item of another diocese: none', COUNT(1), 0 FROM @row;
DELETE FROM @row; INSERT INTO @row (ItemKind, Id, PresenceId, CongregationName, CongregationAbbreviation, MemberId, FirstName, LastName, AssignmentKind, LinkKind, PlaceName, PlaceDetail, RoleName, StartDate, ProposedOn, ApprovalStatus, ApprovalNote, ApprovedAt, ApprovedByName, RoleNote, IsTemporary, ExpectedEndDate, EndDate, AgreementValidTo, Notes) EXEC dbo.usp_CongregationApproval_Manage @ActionId = 2, @DioceseId = @d1, @CongregationType = 1, @ItemKind = 1, @Id = @aw;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'G4 get an item of the other type: none', COUNT(1), 0 FROM @row;
DELETE FROM @row; INSERT INTO @row (ItemKind, Id, PresenceId, CongregationName, CongregationAbbreviation, MemberId, FirstName, LastName, AssignmentKind, LinkKind, PlaceName, PlaceDetail, RoleName, StartDate, ProposedOn, ApprovalStatus, ApprovalNote, ApprovedAt, ApprovedByName, RoleNote, IsTemporary, ExpectedEndDate, EndDate, AgreementValidTo, Notes) EXEC dbo.usp_CongregationApproval_Manage @ActionId = 2, @DioceseId = @d1, @CongregationType = 1, @ItemKind = 1, @Id = @a4;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'G5 get a row without approval status: none', COUNT(1), 0 FROM @row;

-- ===== 5 pending counts, portal dashboard =====
INSERT INTO @pc EXEC dbo.usp_CongregationApproval_Manage @ActionId = 5, @DioceseId = @d1, @CongregationType = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'P1 pending count of presence One: a1, a2, l1', ISNULL(SUM(PendingCount), 0), 3 FROM @pc WHERE PresenceId = @p1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'P2 only presences of the diocese and type', COUNT(1), 1 FROM @pc;
INSERT INTO @dash EXEC Congregation.usp_Portal_Manage @ActionId = 1, @CongregationId = @c;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'P3 portal dashboard, whole congregation: a1, a2, ad, l1', PendingApprovalCount, 4 FROM @dash;
DELETE FROM @dash; INSERT INTO @dash EXEC Congregation.usp_Portal_Manage @ActionId = 1, @CongregationId = @c, @ProvinceId = @vA;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'P4 portal dashboard, province A: a1, a2, l1', PendingApprovalCount, 3 FROM @dash;
DELETE FROM @dash; INSERT INTO @dash EXEC Congregation.usp_Portal_Manage @ActionId = 1, @CongregationId = @c, @ProvinceId = @vA, @HouseId = @h1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'P5 portal dashboard, Local Superior of house One: the resident''s a1, a2, no links', PendingApprovalCount, 2 FROM @dash;

-- ===== 3 approve, 4 decline =====
INSERT INTO @r EXEC dbo.usp_CongregationApproval_Manage @ActionId = 3, @DioceseId = @d1, @CongregationType = 1, @ItemKind = 1, @Id = @a1, @UpdatedBy = @approver;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A1 approve a1 without a note', Result, 1 FROM @r;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A2 a1 Approved, by, at', COUNT(1), 1 FROM dbo.CongregationAssignment WHERE Id = @a1 AND ApprovalStatus = 2 AND ApprovedBy = @approver AND ApprovedAt IS NOT NULL AND ApprovalNote IS NULL AND UpdatedBy = @approver;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationApproval_Manage @ActionId = 3, @DioceseId = @d1, @CongregationType = 1, @ItemKind = 1, @Id = @a1, @UpdatedBy = @approver;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A3 approve a1 again: not pending', Result, -1 FROM @r;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationApproval_Manage @ActionId = 3, @DioceseId = @d1, @CongregationType = 1, @ItemKind = 1, @Id = @ad, @UpdatedBy = @approver;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A4 approve an item of another diocese: not found', Result, 0 FROM @r;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationApproval_Manage @ActionId = 3, @DioceseId = @d1, @CongregationType = 1, @ItemKind = 1, @Id = @aw, @UpdatedBy = @approver;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A5 approve an item of the other type: not found', Result, 0 FROM @r;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationApproval_Manage @ActionId = 3, @DioceseId = @d1, @CongregationType = 1, @ItemKind = 1, @Id = @a4, @UpdatedBy = @approver;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A6 approve a row without approval status: not found', Result, 0 FROM @r;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationApproval_Manage @ActionId = 3, @DioceseId = @d1, @CongregationType = 1, @ItemKind = 2, @Id = @l1, @ApprovalNote = N'  Welcome.  ', @UpdatedBy = @approver;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A7 approve link l1 with a note', Result, 1 FROM @r;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A8 l1 Approved, trimmed note', COUNT(1), 1 FROM dbo.CongregationParish WHERE Id = @l1 AND ApprovalStatus = 2 AND ApprovalNote = N'Welcome.' AND ApprovedBy = @approver;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationApproval_Manage @ActionId = 4, @DioceseId = @d1, @CongregationType = 1, @ItemKind = 1, @Id = @a2, @ApprovalNote = N'   ', @UpdatedBy = @approver;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'D1 decline a2 without a note', Result, -2 FROM @r;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'D2 a2 still Pending', COUNT(1), 1 FROM dbo.CongregationAssignment WHERE Id = @a2 AND ApprovalStatus = 1;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationApproval_Manage @ActionId = 4, @DioceseId = @d1, @CongregationType = 1, @ItemKind = 1, @Id = @a2, @ApprovalNote = N'Office is closed.', @UpdatedBy = @approver;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'D3 decline a2 with a note', Result, 1 FROM @r;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'D4 a2 Declined with the note, row kept', COUNT(1), 1 FROM dbo.CongregationAssignment WHERE Id = @a2 AND ApprovalStatus = 3 AND ApprovalNote = N'Office is closed.' AND IsDeleted = 0;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'D4b (v4) the declined assignment is ended: EndDate = its later start date 2026-02-01 or today', COUNT(1), 1 FROM dbo.CongregationAssignment WHERE Id = @a2 AND EndDate = CASE WHEN StartDate > CAST(GETDATE() AS date) THEN StartDate ELSE CAST(GETDATE() AS date) END;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationApproval_Manage @ActionId = 4, @DioceseId = @d1, @CongregationType = 1, @ItemKind = 1, @Id = @a3, @ApprovalNote = N'No.', @UpdatedBy = @approver;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'D5 decline an approved row: not pending', Result, -1 FROM @r;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationApproval_Manage @ActionId = 4, @DioceseId = @d1, @CongregationType = 1, @ItemKind = 2, @Id = @lw, @ApprovalNote = N'No.', @UpdatedBy = @approver;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'D6 decline a link of the other type: not found', Result, 0 FROM @r;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationApproval_Manage @ActionId = 4, @DioceseId = @d1, @CongregationType = 1, @ItemKind = 3, @Id = @a2, @ApprovalNote = N'No.', @UpdatedBy = @approver;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'D7 unknown item kind: not found', Result, 0 FROM @r;
DELETE FROM @row; INSERT INTO @row (ItemKind, Id, PresenceId, CongregationName, CongregationAbbreviation, MemberId, FirstName, LastName, AssignmentKind, LinkKind, PlaceName, PlaceDetail, RoleName, StartDate, ProposedOn, ApprovalStatus, ApprovalNote, ApprovedAt, ApprovedByName, RoleNote, IsTemporary, ExpectedEndDate, EndDate, AgreementValidTo, Notes) EXEC dbo.usp_CongregationApproval_Manage @ActionId = 2, @DioceseId = @d1, @CongregationType = 1, @ItemKind = 1, @Id = @a2;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'D8 get a2: Declined, note, decided at', COUNT(1), 1 FROM @row WHERE ApprovalStatus = 3 AND ApprovalNote = N'Office is closed.' AND ApprovedAt IS NOT NULL;
DELETE FROM @pc; INSERT INTO @pc EXEC dbo.usp_CongregationApproval_Manage @ActionId = 5, @DioceseId = @d1, @CongregationType = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'P6 no pending left in presence One', COUNT(1), 0 FROM @pc;

-- ===== v4: a declined Entrusted proposal ends and frees the parish; v3 portal ParishCount counts current links only =====
DECLARE @pa2 int, @le int, @le2 int;
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@d1, N'ZZRC8P2', N'ZZ RC8 Parish Two', N'Patron', '2000-01-01', '2000-01-01', N'Line', N'Parish Town', N'00002', @country, N'0000000000'); SET @pa2 = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationParish (PresenceId, ParishId, LinkKind, StartedOn, ApprovalStatus) VALUES (@p1, @pa2, 2, '2026-03-01', 1); SET @le = SCOPE_IDENTITY();
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationApproval_Manage @ActionId = 4, @DioceseId = @d1, @CongregationType = 1, @ItemKind = 2, @Id = @le, @ApprovalNote = N'Not now.', @UpdatedBy = @approver;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'E1 decline a Pending Entrusted link', Result, 1 FROM @r;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'E2 the declined link is ended (EndedOn set), not deleted', COUNT(1), 1 FROM dbo.CongregationParish WHERE Id = @le AND ApprovalStatus = 3 AND EndedOn IS NOT NULL AND IsDeleted = 0;
INSERT INTO dbo.CongregationParish (PresenceId, ParishId, LinkKind, StartedOn, ApprovalStatus) VALUES (@p1, @pa2, 2, '2026-04-01', 1); SET @le2 = SCOPE_IDENTITY();
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'E3 a new Entrusted proposal for the same parish is accepted by UX_CongregationParish_Open / _Entrusted', COUNT(1), 1 FROM dbo.CongregationParish WHERE Id = @le2;
INSERT INTO @pres EXEC Congregation.usp_Portal_Manage @ActionId = 3, @CongregationId = @c, @Id = @p1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'E4 portal presence ParishCount: l1 (approved) only, not the Pending le2 nor the declined le', ParishCount, 1 FROM @pres;
PRINT '--- E5 Diocese Parishes list (usp_CongregationParish_Manage v2): ApprovalStatus and ApprovalNote columns (l1 2 Welcome., le 3 Not now., le2 1)';
EXEC dbo.usp_CongregationParish_Manage @ActionId = 5, @DioceseId = @d1, @CongregationType = 1, @PresenceId = @p1, @PageSize = 50;
PRINT '--- E6 Diocese Assignments list (usp_CongregationAssignment_Manage v4): ApprovalStatus and ApprovalNote columns (a1 2, a2 3 Office is closed., a3 2, a4 NULL)';
EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 6, @DioceseId = @d1, @CongregationType = 1, @MemberId = @mA, @PageSize = 50;
-- ===== read-only switch =====
INSERT INTO @pm EXEC dbo.usp_CongregationPresence_PortalManaged @DioceseId = @d1, @CongregationType = 1, @ItemKind = 1, @Id = @p1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'R1 no portal user: not managed', COUNT(1), 1 FROM @pm WHERE PresenceId = @p1 AND IsPortalManaged = 0;
INSERT INTO dbo.CongregationUser (UserId, CongregationId, ProvinceId, PortalRole) VALUES (@portalUser, @c, @vB, 1);
DELETE FROM @pm; INSERT INTO @pm EXEC dbo.usp_CongregationPresence_PortalManaged @DioceseId = @d1, @CongregationType = 1, @ItemKind = 1, @Id = @p1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'R2 a Provincial of another province: not managed', COUNT(1), 1 FROM @pm WHERE IsPortalManaged = 0;
UPDATE dbo.CongregationUser SET ProvinceId = @vA WHERE UserId = @portalUser;
DELETE FROM @pm; INSERT INTO @pm EXEC dbo.usp_CongregationPresence_PortalManaged @DioceseId = @d1, @CongregationType = 1, @ItemKind = 1, @Id = @p1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'R3 a Provincial of the province: managed', COUNT(1), 1 FROM @pm WHERE PresenceId = @p1 AND IsPortalManaged = 1;
DELETE FROM @pm; INSERT INTO @pm EXEC dbo.usp_CongregationPresence_PortalManaged @DioceseId = @d1, @CongregationType = 1, @ItemKind = 2, @Id = @h1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'R4 by house', COUNT(1), 1 FROM @pm WHERE PresenceId = @p1 AND IsPortalManaged = 1;
DELETE FROM @pm; INSERT INTO @pm EXEC dbo.usp_CongregationPresence_PortalManaged @DioceseId = @d1, @CongregationType = 1, @ItemKind = 3, @Id = @mA;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'R5 by member', COUNT(1), 1 FROM @pm WHERE PresenceId = @p1 AND IsPortalManaged = 1;
DELETE FROM @pm; INSERT INTO @pm EXEC dbo.usp_CongregationPresence_PortalManaged @DioceseId = @d1, @CongregationType = 1, @ItemKind = 4, @Id = @a4;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'R6 by assignment', COUNT(1), 1 FROM @pm WHERE PresenceId = @p1 AND IsPortalManaged = 1;
DELETE FROM @pm; INSERT INTO @pm EXEC dbo.usp_CongregationPresence_PortalManaged @DioceseId = @d1, @CongregationType = 1, @ItemKind = 5, @Id = @abs;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'R7 by absence', COUNT(1), 1 FROM @pm WHERE PresenceId = @p1 AND IsPortalManaged = 1;
DELETE FROM @pm; INSERT INTO @pm EXEC dbo.usp_CongregationPresence_PortalManaged @DioceseId = @d1, @CongregationType = 1, @ItemKind = 6, @Id = @wk;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'R8 by work', COUNT(1), 1 FROM @pm WHERE PresenceId = @p1 AND IsPortalManaged = 1;
DELETE FROM @pm; INSERT INTO @pm EXEC dbo.usp_CongregationPresence_PortalManaged @DioceseId = @d1, @CongregationType = 2, @ItemKind = 1, @Id = @p1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'R9 the other type: no presence, not managed', COUNT(1), 1 FROM @pm WHERE PresenceId IS NULL AND IsPortalManaged = 0;
DELETE FROM @pm; INSERT INTO @pm EXEC dbo.usp_CongregationPresence_PortalManaged @DioceseId = @d1, @CongregationType = 1, @ItemKind = 3, @Id = @mD;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'R10 a member of another diocese: no presence', COUNT(1), 1 FROM @pm WHERE PresenceId IS NULL AND IsPortalManaged = 0;
UPDATE dbo.CongregationUser SET PortalRole = 2, HouseId = @h2 WHERE UserId = @portalUser;
DELETE FROM @pm; INSERT INTO @pm EXEC dbo.usp_CongregationPresence_PortalManaged @DioceseId = @d1, @CongregationType = 1, @ItemKind = 1, @Id = @p1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'R11 a Local Superior of a house of another presence: not managed', COUNT(1), 1 FROM @pm WHERE IsPortalManaged = 0;
UPDATE dbo.CongregationUser SET HouseId = @h1 WHERE UserId = @portalUser;
DELETE FROM @pm; INSERT INTO @pm EXEC dbo.usp_CongregationPresence_PortalManaged @DioceseId = @d1, @CongregationType = 1, @ItemKind = 1, @Id = @p1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'R12 a Local Superior of a house of the presence: managed', COUNT(1), 1 FROM @pm WHERE IsPortalManaged = 1;
UPDATE dbo.CongregationUser SET IsActive = 0 WHERE UserId = @portalUser;
DELETE FROM @pm; INSERT INTO @pm EXEC dbo.usp_CongregationPresence_PortalManaged @DioceseId = @d1, @CongregationType = 1, @ItemKind = 1, @Id = @p1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'R13 the account deactivated: not managed', COUNT(1), 1 FROM @pm WHERE IsPortalManaged = 0;

PRINT '--- Assertions';
SELECT No, CaseName, Actual, CASE WHEN Positive = 1 THEN N'> 0' ELSE CAST(Expected AS nvarchar(20)) END AS Expected,
       CASE WHEN (Positive = 1 AND Actual > 0) OR (Positive = 0 AND Actual = Expected) THEN N'Pass' ELSE N'FAIL' END AS Outcome
FROM @log ORDER BY No;
SELECT COUNT(1) AS Cases, SUM(CASE WHEN (Positive = 1 AND Actual > 0) OR (Positive = 0 AND Actual = Expected) THEN 1 ELSE 0 END) AS Passed FROM @log;

ROLLBACK TRANSACTION;
GO

-- unknown ActionId (after the rollback: nothing to undo)
BEGIN TRY EXEC dbo.usp_CongregationApproval_Manage @ActionId = 99, @DioceseId = 0, @CongregationType = 1; PRINT 'X1 FAIL'; END TRY BEGIN CATCH PRINT CONCAT('X1 Pass: usp_CongregationApproval_Manage 99 -> ', ERROR_MESSAGE()); END CATCH
SELECT (SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'ZZ RC8%') AS LeftoverMasters, (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'ZZ RC8%') AS LeftoverDioceses,
       (SELECT COUNT(1) FROM dbo.CongregationUser) AS CongregationUsers;
GO
