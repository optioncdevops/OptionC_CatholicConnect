-- Institutions, phase IN3: checks of scripts 727 to 733 (the screens of the Institution portal): Institution.usp_InstitutionProfile_Manage (727), usp_JobRole_Manage (728),
-- usp_InstitutionDocument_Manage (729), usp_Staff_Manage (730), usp_StaffAccess_Manage (731), usp_StaffImport_Manage (732) and usp_Dashboard_Get (733).
-- Part 1 runs inside one transaction that is rolled back: no row is left behind. It uses an existing diocese, an existing active country with states and another active
-- country, creates two institutions (A with an invited Admin, B for the scope checks and the dashboard) through dbo.usp_Institution_Manage v3 (726) and invites through
-- Institution.usp_Invitation_Manage (725). The congregation-assignment checks use an existing dbo.CongregationMember and dbo.CongregationRole (SKIP when there is none).
-- Part 2: a few refusals end the caller's transaction inside the procedure (728 -2 / 0 / -7 and 730 -7 / -11 roll back; 730 insert -7 rolls back too since
-- the review fixes: the insert runs in the procedure's own transaction), so they can run neither in the part 1 transaction nor in an INSERT ... EXEC (error 3915). Each runs in its own transaction
-- with its own fixture, after a PRINT of the expected Result, with a plain EXEC; the check reads the transaction state the procedure left (rolled back: @@TRANCOUNT 0 and
-- error 266 caught; doomed: XACT_STATE() -1), then the block rolls back what is left. Part 3: the unknown ActionId / bad JSON THROWs, outside any transaction.
-- Fictional data only (names "Zz ...", e-mails zz.in3.*@example.org, which no real account uses; fixed fictional 64-character token hashes).
-- Procedures with several result sets (727 get, 728 / 729 / 730 lists, 730 get by id, 731 get, 732 commit) run with a plain EXEC after a printed EXPECT line; their effect
-- is checked on the table rows.
-- Run after applying 619 to 733 in order:  sqlcmd -C -I -b -S <server> -d optionccom_parish -U <user> -i db-test-727-733-screens.sql   (password in SQLCMDPASSWORD)
-- Each check prints PASS, FAIL or SKIP; the last line gives the totals. Status: written 2026-12-02, NOT run (no database in the session).
-- Updated 2026-12-02 for the IN3 review fixes of 730 (S1 -1 on any update of an Admin row by a non-Admin, -20 e-mail read only; S3 -1 on end / delete of a row with a
-- login by a non-Admin; finding 1 rename keeps the history, -21; finding 2 -19; S2 person search prefix / 3 characters / no contact data). The -6 of 730 action 1 and
-- the -21 of action 2 now COMMIT the procedure's empty transaction, so they still run in part 1.

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @R int, @A int, @B int, @AdminUser int, @AdminStaff int, @BAdminStaff int, @PaulUser int, @PaulIU int, @AdminIU int;
DECLARE @Principal int, @Teacher int, @Chaplain int, @Secretary int, @StaffRole int, @BTeacher int, @NewRole int, @NewRole2 int;
DECLARE @S1 int, @S1b int, @S1c int, @SN int, @SC int, @Assign int, @Doc int, @BDoc int, @Tmp int;
DECLARE @Out TABLE (Result int);
DECLARE @Out2 TABLE (Result int, FileName nvarchar(255));
DECLARE @Invite TABLE (UserId int, StaffId int, FirstName nvarchar(100), Email nvarchar(255), InstitutionName nvarchar(200), IsNewAccount bit);
DECLARE @Logo TABLE (LogoFileName nvarchar(255));
DECLARE @Role TABLE (Id int, Name nvarchar(100), RoleCategoryId int, CategoryName nvarchar(100), SystemCode nvarchar(30), DisplayOrder int, IsActive bit, CurrentStaffCount int);
DECLARE @Options TABLE (Id int, Name nvarchar(100), RoleCategoryId int, CategoryName nvarchar(100), SystemCode nvarchar(30));
DECLARE @Category TABLE (Id int, Name nvarchar(100));
DECLARE @File TABLE (FileName nvarchar(255), OriginalFileName nvarchar(255), ContentType nvarchar(100));
DECLARE @Finding TABLE (RowNumber int, ResultCode int, Severity tinyint);
DECLARE @Dash TABLE (CurrentStaff int, SignInStaff int, Documents int, DocumentsExpiring int, JobRoles int);
DECLARE @Check TABLE (Seq int IDENTITY (1, 1), Name nvarchar(250), Ok bit);   -- a table variable keeps its rows after a rollback; Ok NULL = SKIP

DECLARE @AdminEmail nvarchar(255) = N'zz.in3.admin@example.org', @BAdminEmail nvarchar(255) = N'zz.in3.badmin@example.org', @PaulEmail nvarchar(255) = N'zz.in3.paul@example.org';
DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);     -- the procedures use the UTC date (726 Admin row DateFrom, 733 expiry window)
DECLARE @DioceseId int = (SELECT TOP (1) Id FROM dbo.Diocese WHERE IsDeleted = 0 ORDER BY Id);
DECLARE @CountryS int = (SELECT TOP (1) c.Id FROM dbo.Country AS c WHERE c.IsActive = 1 AND EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id AND s.IsActive = 1) ORDER BY c.Id);
DECLARE @StateS int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = @CountryS AND IsActive = 1 ORDER BY Id);
DECLARE @CountryO int = (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 AND Id <> @CountryS ORDER BY Id);
DECLARE @CongMember int = (SELECT TOP (1) Id FROM dbo.CongregationMember WHERE IsDeleted = 0 ORDER BY Id);
DECLARE @CongRole int = (SELECT TOP (1) Id FROM dbo.CongregationRole ORDER BY Id);
DECLARE @TemplateRoles int = (SELECT COUNT(1) FROM Institution.JobRoleTemplate WHERE InstitutionTypeId = 1);

IF @DioceseId IS NULL
    THROW 50000, 'No diocese: the test needs one.', 1;
IF @CountryS IS NULL OR @CountryO IS NULL
    THROW 50000, 'The test needs an active country with active states and a second active country.', 1;
IF EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Email LIKE N'zz.in3.%@example.org' AND IsDeleted = 0)
    THROW 50000, 'A fictional e-mail of the test is used by an account.', 1;
IF @@TRANCOUNT <> 0
    THROW 50000, 'Run the test outside a transaction.', 1;

-- =============================================================================================================
-- Part 1: one transaction, rolled back at the end
-- =============================================================================================================
BEGIN TRANSACTION;

-- Institution A (type 1, Elementary School: its starter job roles) with an Admin, invited (725 action 1); institution B with an Admin, not invited yet
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz IN3 Portal School', @InstitutionTypeId = 1, @SponsorKind = 1,
     @AdminFirstName = N'Zz Ada', @AdminLastName = N'Screens', @AdminEmail = @AdminEmail, @CreatedBy = 1;
SELECT @A = Result FROM @Out; DELETE @Out;
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz IN3 Other School', @InstitutionTypeId = 1, @SponsorKind = 1,
     @AdminFirstName = N'Zz Bea', @AdminLastName = N'Other', @AdminEmail = @BAdminEmail, @CreatedBy = 1;
SELECT @B = Result FROM @Out; DELETE @Out;
IF ISNULL(@A, 0) <= 0 OR ISNULL(@B, 0) <= 0
    THROW 50000, 'dbo.usp_Institution_Manage did not create the two test institutions.', 1;

INSERT INTO @Invite EXEC Institution.usp_Invitation_Manage @ActionId = 1, @InstitutionId = @A, @Password = N'Zz-Random-Unknown-1!', @TokenHash = '1111111111111111111111111111111111111111111111111111111111111111', @CreatedBy = 1;
SELECT @AdminUser = UserId, @AdminStaff = StaffId FROM @Invite; DELETE @Invite;
SELECT @AdminIU = Id FROM Institution.InstitutionUser WHERE UserId = @AdminUser AND InstitutionId = @A;
SELECT @BAdminStaff = Id FROM dbo.InstitutionStaff WHERE InstitutionId = @B AND IsPortalAdmin = 1 AND IsDeleted = 0;

SELECT @Principal = Id FROM Institution.JobRole WHERE InstitutionId = @A AND SystemCode = N'PRINCIPAL' AND IsDeleted = 0;
SELECT @Teacher = Id FROM Institution.JobRole WHERE InstitutionId = @A AND SystemCode = N'TEACHER' AND IsDeleted = 0;
SELECT @Chaplain = Id FROM Institution.JobRole WHERE InstitutionId = @A AND SystemCode = N'CHAPLAIN' AND IsDeleted = 0;
SELECT @Secretary = Id FROM Institution.JobRole WHERE InstitutionId = @A AND SystemCode = N'SECRETARY' AND IsDeleted = 0;
SELECT @StaffRole = Id FROM Institution.JobRole WHERE InstitutionId = @A AND SystemCode = N'STAFF' AND IsDeleted = 0;
SELECT @BTeacher = Id FROM Institution.JobRole WHERE InstitutionId = @B AND SystemCode = N'TEACHER' AND IsDeleted = 0;
INSERT INTO @Check SELECT N'setup: A has an Admin login (PortalRole 1) on its Admin staff row', CASE WHEN @AdminUser IS NOT NULL AND @AdminStaff IS NOT NULL
     AND EXISTS (SELECT 1 FROM Institution.InstitutionUser WHERE Id = @AdminIU AND PortalRole = 1 AND IsActive = 1 AND StaffId = @AdminStaff) THEN 1 ELSE 0 END;

-- ---------------------------------------------------------------------------------------------------------------
-- 727 Institution.usp_InstitutionProfile_Manage
-- ---------------------------------------------------------------------------------------------------------------
INSERT INTO @Out2 EXEC Institution.usp_InstitutionProfile_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @AddressLine1 = N'  Zz 1 Test Road ', @City = N'Zz Town',
     @StateId = @StateS, @ZipCode = N'00001', @CountryId = @CountryS, @Phone = N'555-0100', @Email = N'zz.in3.office@example.org', @Website = N'https://example.org',
     @Motto = N'Zz Motto', @Vision = N'Zz Vision', @Mission = N'Zz Mission', @LogoFileName = N'zz-in3-logo-1.png';
INSERT INTO @Check SELECT N'727 update saves the institution fields (trimmed) and a first logo; no previous logo', CASE WHEN (SELECT Result FROM @Out2) = 1 AND (SELECT FileName FROM @Out2) IS NULL
     AND EXISTS (SELECT 1 FROM dbo.Institution WHERE Id = @A AND AddressLine1 = N'Zz 1 Test Road' AND StateId = @StateS AND CountryId = @CountryS AND Motto = N'Zz Motto'
                 AND LogoFileName = N'zz-in3-logo-1.png' AND UpdatedBy = @AdminUser) THEN 1 ELSE 0 END;
DELETE @Out2;
INSERT INTO @Check SELECT N'727 update never writes an owner field (name, type, diocese kept)', CASE WHEN EXISTS (SELECT 1 FROM dbo.Institution WHERE Id = @A AND Name = N'Zz IN3 Portal School'
     AND InstitutionTypeId = 1 AND DioceseId = @DioceseId AND IsActive = 1 AND ClosedOn IS NULL) THEN 1 ELSE 0 END;

INSERT INTO @Logo EXEC Institution.usp_InstitutionProfile_Manage @ActionId = 4, @InstitutionId = @A;
INSERT INTO @Check SELECT N'727 logo answers the stored name', CASE WHEN (SELECT LogoFileName FROM @Logo) = N'zz-in3-logo-1.png' THEN 1 ELSE 0 END;
DELETE @Logo;

INSERT INTO @Out2 EXEC Institution.usp_InstitutionProfile_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @AddressLine1 = N'Zz 1 Test Road', @City = N'Zz Town',
     @StateId = @StateS, @CountryId = @CountryS, @LogoFileName = N'zz-in3-logo-2.png';
INSERT INTO @Check SELECT N'727 a new logo answers the replaced file for the API to delete', CASE WHEN (SELECT Result FROM @Out2) = 1 AND (SELECT FileName FROM @Out2) = N'zz-in3-logo-1.png'
     AND EXISTS (SELECT 1 FROM dbo.Institution WHERE Id = @A AND LogoFileName = N'zz-in3-logo-2.png') THEN 1 ELSE 0 END;
DELETE @Out2;
INSERT INTO @Out2 EXEC Institution.usp_InstitutionProfile_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @AddressLine1 = N'Zz 1 Test Road', @City = N'Zz Town',
     @StateId = @StateS, @CountryId = @CountryS;
INSERT INTO @Check SELECT N'727 neither a new logo nor remove keeps the logo (no previous file)', CASE WHEN (SELECT Result FROM @Out2) = 1 AND (SELECT FileName FROM @Out2) IS NULL
     AND EXISTS (SELECT 1 FROM dbo.Institution WHERE Id = @A AND LogoFileName = N'zz-in3-logo-2.png') THEN 1 ELSE 0 END;
DELETE @Out2;
INSERT INTO @Out2 EXEC Institution.usp_InstitutionProfile_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @AddressLine1 = N'Zz 1 Test Road', @City = N'Zz Town',
     @StateId = @StateS, @CountryId = @CountryS, @RemoveLogo = 1;
INSERT INTO @Check SELECT N'727 remove clears the logo and answers the removed file', CASE WHEN (SELECT Result FROM @Out2) = 1 AND (SELECT FileName FROM @Out2) = N'zz-in3-logo-2.png'
     AND EXISTS (SELECT 1 FROM dbo.Institution WHERE Id = @A AND LogoFileName IS NULL) THEN 1 ELSE 0 END;
DELETE @Out2;

INSERT INTO @Out2 EXEC Institution.usp_InstitutionProfile_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @AddressLine1 = N'Zz Changed Road', @CountryId = -1;
SELECT @R = Result FROM @Out2; DELETE @Out2;
INSERT INTO @Check SELECT N'727 an unknown country (-4)', CASE WHEN @R = -4 THEN 1 ELSE 0 END;
INSERT INTO @Out2 EXEC Institution.usp_InstitutionProfile_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @AddressLine1 = N'Zz Changed Road', @CountryId = @CountryO,
     @StateId = @StateS;
SELECT @R = Result FROM @Out2; DELETE @Out2;
INSERT INTO @Check SELECT N'727 a state outside the country (-5)', CASE WHEN @R = -5 THEN 1 ELSE 0 END;
INSERT INTO @Out2 EXEC Institution.usp_InstitutionProfile_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @AddressLine1 = N'Zz Changed Road', @CountryId = @CountryS;
SELECT @R = Result FROM @Out2; DELETE @Out2;
INSERT INTO @Check SELECT N'727 a country with states and no state (-6)', CASE WHEN @R = -6 THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'727 the refused updates changed nothing', CASE WHEN EXISTS (SELECT 1 FROM dbo.Institution WHERE Id = @A AND AddressLine1 = N'Zz 1 Test Road' AND CountryId = @CountryS)
     THEN 1 ELSE 0 END;
INSERT INTO @Out2 EXEC Institution.usp_InstitutionProfile_Manage @ActionId = 2, @InstitutionId = -1, @UserId = @AdminUser, @AddressLine1 = N'Zz Changed Road';
SELECT @R = Result FROM @Out2; DELETE @Out2;
INSERT INTO @Check SELECT N'727 update of an unknown institution (0)', CASE WHEN @R = 0 THEN 1 ELSE 0 END;
INSERT INTO @Logo EXEC Institution.usp_InstitutionProfile_Manage @ActionId = 4, @InstitutionId = -1;
INSERT INTO @Check SELECT N'727 logo of an unknown institution gives no row', CASE WHEN NOT EXISTS (SELECT 1 FROM @Logo) THEN 1 ELSE 0 END;
DELETE @Logo;

PRINT N'EXPECT 727 get (A): result 1 one row Name "Zz IN3 Portal School", AddressLine1 "Zz 1 Test Road", HasLogo 0; result 2 no supporting parish.';
EXEC Institution.usp_InstitutionProfile_Manage @ActionId = 1, @InstitutionId = @A;

-- ---------------------------------------------------------------------------------------------------------------
-- 728 Institution.usp_JobRole_Manage (the refusals that roll back inside the procedure are in part 2)
-- ---------------------------------------------------------------------------------------------------------------
INSERT INTO @Check SELECT N'728 setup: A got the starter roles of its type', CASE WHEN (SELECT COUNT(1) FROM Institution.JobRole WHERE InstitutionId = @A AND IsDeleted = 0) = @TemplateRoles
     AND @Teacher IS NOT NULL AND @Chaplain IS NOT NULL AND @Secretary IS NOT NULL AND @StaffRole IS NOT NULL AND @BTeacher IS NOT NULL THEN 1 ELSE 0 END;

INSERT INTO @Out EXEC Institution.usp_JobRole_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @Name = N'  Zz Lab Assistant ', @RoleCategoryId = 9, @DisplayOrder = 30;
SELECT @NewRole = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'728 insert a role (trimmed name, no system code)', CASE WHEN @NewRole > 0 AND EXISTS (SELECT 1 FROM Institution.JobRole WHERE Id = @NewRole AND InstitutionId = @A
     AND Name = N'Zz Lab Assistant' AND SystemCode IS NULL AND IsActive = 1 AND DisplayOrder = 30 AND CreatedBy = @AdminUser) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_JobRole_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @Name = N'Zz Bad Category', @RoleCategoryId = 99;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'728 insert with an unknown category (-3)', CASE WHEN @R = -3 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_JobRole_Manage @ActionId = 1, @InstitutionId = -1, @UserId = @AdminUser, @Name = N'Zz No Institution', @RoleCategoryId = 9;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'728 insert for an unknown institution (0)', CASE WHEN @R = 0 THEN 1 ELSE 0 END;

INSERT INTO @Out EXEC Institution.usp_JobRole_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @Id = @NewRole, @Name = N'Zz Lab Technician', @RoleCategoryId = 3;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'728 update renames and moves the category', CASE WHEN @R = 1 AND EXISTS (SELECT 1 FROM Institution.JobRole WHERE Id = @NewRole AND Name = N'Zz Lab Technician'
     AND RoleCategoryId = 3 AND DisplayOrder = 30 AND UpdatedBy = @AdminUser) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_JobRole_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @Id = @Secretary, @Name = N'Zz Office Secretary', @RoleCategoryId = 6;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'728 a renamed seeded role keeps its system code', CASE WHEN @R = 1 AND EXISTS (SELECT 1 FROM Institution.JobRole WHERE Id = @Secretary AND Name = N'Zz Office Secretary'
     AND SystemCode = N'SECRETARY') THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_JobRole_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @Id = @NewRole, @Name = N'Zz Lab Technician', @RoleCategoryId = 99;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'728 update with an unknown category (-3)', CASE WHEN @R = -3 THEN 1 ELSE 0 END;

INSERT INTO @Role EXEC Institution.usp_JobRole_Manage @ActionId = 4, @InstitutionId = @A, @Id = @Principal;
INSERT INTO @Check SELECT N'728 get by id: the Principal is held by the Admin row (CurrentStaffCount 1)', CASE WHEN (SELECT CurrentStaffCount FROM @Role) = 1
     AND (SELECT SystemCode FROM @Role) = N'PRINCIPAL' THEN 1 ELSE 0 END;
DELETE @Role;
INSERT INTO @Role EXEC Institution.usp_JobRole_Manage @ActionId = 4, @InstitutionId = @A, @Id = @BTeacher;
INSERT INTO @Check SELECT N'728 get by id of a role of another institution gives no row', CASE WHEN NOT EXISTS (SELECT 1 FROM @Role) THEN 1 ELSE 0 END;
DELETE @Role;

INSERT INTO @Out EXEC Institution.usp_JobRole_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @Id = @NewRole, @Name = N'Zz Lab Technician', @RoleCategoryId = 3, @IsActive = 0;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Options EXEC Institution.usp_JobRole_Manage @ActionId = 6, @InstitutionId = @A;
INSERT INTO @Check SELECT N'728 options leave out a deactivated role and keep the active ones', CASE WHEN @R = 1 AND NOT EXISTS (SELECT 1 FROM @Options WHERE Id = @NewRole)
     AND EXISTS (SELECT 1 FROM @Options WHERE Id = @Teacher) AND NOT EXISTS (SELECT 1 FROM @Options WHERE Id = @BTeacher) THEN 1 ELSE 0 END;
DELETE @Options;
INSERT INTO @Category EXEC Institution.usp_JobRole_Manage @ActionId = 7, @InstitutionId = @A;
INSERT INTO @Check SELECT N'728 categories: the ten active categories', CASE WHEN (SELECT COUNT(1) FROM @Category) = 10 THEN 1 ELSE 0 END;
DELETE @Category;

INSERT INTO @Out EXEC Institution.usp_JobRole_Manage @ActionId = 3, @InstitutionId = @A, @UserId = @AdminUser, @Id = @NewRole;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'728 delete a role nobody holds (soft)', CASE WHEN @R = 1 AND EXISTS (SELECT 1 FROM Institution.JobRole WHERE Id = @NewRole AND IsDeleted = 1) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_JobRole_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @Name = N'Zz Lab Technician', @RoleCategoryId = 3;
SELECT @NewRole2 = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'728 the name of a deleted role can be used again', CASE WHEN @NewRole2 > 0 AND @NewRole2 <> @NewRole THEN 1 ELSE 0 END;

PRINT N'EXPECT 728 list (A, search "Zz"): one row "Zz Lab Technician"; TotalCount 1.';
EXEC Institution.usp_JobRole_Manage @ActionId = 5, @InstitutionId = @A, @Search = N'Zz Lab';

-- ---------------------------------------------------------------------------------------------------------------
-- 729 Institution.usp_InstitutionDocument_Manage
-- ---------------------------------------------------------------------------------------------------------------
INSERT INTO @Out EXEC Institution.usp_InstitutionDocument_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @DocumentTypeId = 4, @Title = N'  Zz Operating Licence ',
     @DocumentDate = '2026-01-15', @ValidTo = '2027-01-14', @Notes = N'Zz note', @FileName = N'zz-in3-doc-1.pdf', @OriginalFileName = N'licence.pdf', @ContentType = N'application/pdf',
     @SizeBytes = 1024;
SELECT @Doc = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'729 insert a document (trimmed title, file columns, uploader)', CASE WHEN @Doc > 0 AND EXISTS (SELECT 1 FROM dbo.InstitutionDocument WHERE Id = @Doc AND InstitutionId = @A
     AND Title = N'Zz Operating Licence' AND FileName = N'zz-in3-doc-1.pdf' AND ContentType = N'application/pdf' AND SizeBytes = 1024 AND CreatedBy = @AdminUser AND IsDeleted = 0) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_InstitutionDocument_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @DocumentTypeId = 99, @Title = N'Zz Bad Type',
     @FileName = N'zz-in3-doc-x.pdf', @OriginalFileName = N'x.pdf', @ContentType = N'application/pdf', @SizeBytes = 10;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'729 insert with an unknown type (-6)', CASE WHEN @R = -6 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_InstitutionDocument_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @DocumentTypeId = 4, @Title = N'Zz Bad Dates',
     @DocumentDate = '2026-06-01', @ValidTo = '2026-05-31', @FileName = N'zz-in3-doc-x.pdf', @OriginalFileName = N'x.pdf', @ContentType = N'application/pdf', @SizeBytes = 10;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'729 insert with Expires On before Issued On (-7)', CASE WHEN @R = -7 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_InstitutionDocument_Manage @ActionId = 1, @InstitutionId = -1, @UserId = @AdminUser, @DocumentTypeId = 4, @Title = N'Zz No Institution',
     @FileName = N'zz-in3-doc-x.pdf', @OriginalFileName = N'x.pdf', @ContentType = N'application/pdf', @SizeBytes = 10;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'729 insert for an unknown institution (0)', CASE WHEN @R = 0 THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'729 the refused inserts stored nothing', CASE WHEN NOT EXISTS (SELECT 1 FROM dbo.InstitutionDocument WHERE FileName = N'zz-in3-doc-x.pdf') THEN 1 ELSE 0 END;

INSERT INTO @Out EXEC Institution.usp_InstitutionDocument_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @Id = @Doc, @DocumentTypeId = 5, @Title = N'Zz Accreditation',
     @DocumentDate = '2026-02-01', @ValidTo = NULL, @Notes = NULL;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'729 update the described fields; the file is kept', CASE WHEN @R = 1 AND EXISTS (SELECT 1 FROM dbo.InstitutionDocument WHERE Id = @Doc AND DocumentTypeId = 5
     AND Title = N'Zz Accreditation' AND ValidTo IS NULL AND Notes IS NULL AND FileName = N'zz-in3-doc-1.pdf' AND UpdatedBy = @AdminUser) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_InstitutionDocument_Manage @ActionId = 2, @InstitutionId = @B, @UserId = @AdminUser, @Id = @Doc, @DocumentTypeId = 5, @Title = N'Zz Other Scope';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'729 update of a document of another institution (0)', CASE WHEN @R = 0 AND EXISTS (SELECT 1 FROM dbo.InstitutionDocument WHERE Id = @Doc AND Title = N'Zz Accreditation')
     THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_InstitutionDocument_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @Id = @Doc, @DocumentTypeId = 99, @Title = N'Zz Accreditation';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'729 update with an unknown type (-6)', CASE WHEN @R = -6 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_InstitutionDocument_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @Id = @Doc, @DocumentTypeId = 5, @Title = N'Zz Accreditation',
     @DocumentDate = '2026-06-01', @ValidTo = '2026-05-31';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'729 update with Expires On before Issued On (-7)', CASE WHEN @R = -7 THEN 1 ELSE 0 END;

INSERT INTO @File EXEC Institution.usp_InstitutionDocument_Manage @ActionId = 6, @InstitutionId = @A, @Id = @Doc;
INSERT INTO @Check SELECT N'729 file answers the stored name and the checked type', CASE WHEN (SELECT FileName FROM @File) = N'zz-in3-doc-1.pdf' AND (SELECT ContentType FROM @File) = N'application/pdf'
     THEN 1 ELSE 0 END;
DELETE @File;
INSERT INTO @File EXEC Institution.usp_InstitutionDocument_Manage @ActionId = 6, @InstitutionId = @B, @Id = @Doc;
INSERT INTO @Check SELECT N'729 file of a document of another institution gives no row', CASE WHEN NOT EXISTS (SELECT 1 FROM @File) THEN 1 ELSE 0 END;
DELETE @File;

PRINT N'EXPECT 729 list (A): one row "Zz Accreditation", UploadedByName "Zz Ada Screens"; TotalCount 1.';
EXEC Institution.usp_InstitutionDocument_Manage @ActionId = 5, @InstitutionId = @A;

INSERT INTO @Out2 EXEC Institution.usp_InstitutionDocument_Manage @ActionId = 3, @InstitutionId = @B, @UserId = @AdminUser, @Id = @Doc;
INSERT INTO @Check SELECT N'729 delete of a document of another institution (0, no file)', CASE WHEN (SELECT Result FROM @Out2) = 0 AND (SELECT FileName FROM @Out2) IS NULL
     AND EXISTS (SELECT 1 FROM dbo.InstitutionDocument WHERE Id = @Doc AND IsDeleted = 0) THEN 1 ELSE 0 END;
DELETE @Out2;
INSERT INTO @Out2 EXEC Institution.usp_InstitutionDocument_Manage @ActionId = 3, @InstitutionId = @A, @UserId = @AdminUser, @Id = @Doc;
INSERT INTO @Check SELECT N'729 delete is soft and answers the stored file name', CASE WHEN (SELECT Result FROM @Out2) = 1 AND (SELECT FileName FROM @Out2) = N'zz-in3-doc-1.pdf'
     AND EXISTS (SELECT 1 FROM dbo.InstitutionDocument WHERE Id = @Doc AND IsDeleted = 1) THEN 1 ELSE 0 END;
DELETE @Out2;
INSERT INTO @Out2 EXEC Institution.usp_InstitutionDocument_Manage @ActionId = 3, @InstitutionId = @A, @UserId = @AdminUser, @Id = @Doc;
INSERT INTO @File EXEC Institution.usp_InstitutionDocument_Manage @ActionId = 6, @InstitutionId = @A, @Id = @Doc;
INSERT INTO @Check SELECT N'729 a deleted document: delete again answers 0, file gives no row', CASE WHEN (SELECT Result FROM @Out2) = 0 AND NOT EXISTS (SELECT 1 FROM @File) THEN 1 ELSE 0 END;
DELETE @Out2; DELETE @File;

-- ---------------------------------------------------------------------------------------------------------------
-- 730 Institution.usp_Staff_Manage (caller: the Admin of A unless stated; -1 = a caller with no Admin login here)
-- ---------------------------------------------------------------------------------------------------------------
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @PersonSource = 1, @FirstName = N'  Zz Paul ', @LastName = N'Entered',
     @Email = @PaulEmail, @Phone = N'555-0101', @City = N'Zz Town', @JobRoleId = @Teacher, @DateFrom = '2025-09-01';
SELECT @S1 = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 add an entered person (trimmed, current, person key from the e-mail)', CASE WHEN @S1 > 0 AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @S1
     AND InstitutionId = @A AND FirstName = N'Zz Paul' AND Email = @PaulEmail AND City = N'Zz Town' AND JobRoleId = @Teacher AND DateTo IS NULL AND IsActive = 1 AND AccountUserId IS NULL
     AND PersonKey = N'E' + @PaulEmail AND CreatedBy = @AdminUser) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @PersonSource = 1, @FirstName = N'Zz Wrong', @LastName = N'Role',
     @JobRoleId = @BTeacher, @DateFrom = '2025-09-01';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 add with a job role of another institution (-4)', CASE WHEN @R = -4 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @PersonSource = 1, @FirstName = N'Zz Wrong', @LastName = N'Role',
     @JobRoleId = @NewRole, @DateFrom = '2025-09-01';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 add with a deleted job role (-4)', CASE WHEN @R = -4 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @PersonSource = 3, @PersonId = -1, @JobRoleId = @Teacher, @DateFrom = '2025-09-01';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 add a picked member who is not in the diocese (-5)', CASE WHEN @R = -5 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @PersonSource = 1, @FirstName = N'Zz Noemail', @LastName = N'Person',
     @JobRoleId = @StaffRole, @DateFrom = '2025-09-01';
SELECT @SN = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 add an entered person with no e-mail (person key from the names)', CASE WHEN @SN > 0 AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @SN
     AND Email IS NULL AND PersonKey = N'Nzz noemail person') THEN 1 ELSE 0 END;

-- The row of a congregation assignment (IN25): read only here, Can Sign In and Admin allowed, a second current row of the same person refused
IF @CongMember IS NOT NULL AND @CongRole IS NOT NULL
BEGIN
    INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, InstitutionId, InstitutionJobRoleId, RoleId, StartDate, CreatedBy)
    VALUES (@CongMember, 2, @A, @Chaplain, @CongRole, '2025-01-01', 1);
    SET @Assign = CAST(SCOPE_IDENTITY() AS int);
    INSERT INTO dbo.InstitutionStaff (InstitutionId, FirstName, LastName, Email, JobRoleId, DateFrom, IsActive, CongregationAssignmentId, CreatedBy)
    VALUES (@A, N'Zz Rita', N'Assigned', N'zz.in3.rita@example.org', @Chaplain, '2025-01-01', 1, @Assign, 1);
    SET @SC = CAST(SCOPE_IDENTITY() AS int);

    INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @PersonSource = 1, @FirstName = N'Zz Rita', @LastName = N'Assigned',
         @Email = N'zz.in3.rita@example.org', @JobRoleId = @Teacher, @DateFrom = '2025-09-01';
    SELECT @R = Result FROM @Out; DELETE @Out;
    INSERT INTO @Check SELECT N'730 add a person assigned here by the congregation (-6)', CASE WHEN @R = -6 THEN 1 ELSE 0 END;
    INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @Id = @SC, @FirstName = N'Zz Rita', @LastName = N'Changed',
         @Email = N'zz.in3.rita@example.org', @JobRoleId = @Chaplain, @DateFrom = '2025-01-01';
    SELECT @R = Result FROM @Out; DELETE @Out;
    INSERT INTO @Check SELECT N'730 update of a congregation row (-2)', CASE WHEN @R = -2 AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @SC AND LastName = N'Assigned') THEN 1 ELSE 0 END;
    INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 6, @InstitutionId = @A, @UserId = @AdminUser, @Id = @SC, @DateTo = '2026-06-30';
    SELECT @R = Result FROM @Out; DELETE @Out;
    INSERT INTO @Check SELECT N'730 end of a congregation row (-2)', CASE WHEN @R = -2 AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @SC AND DateTo IS NULL) THEN 1 ELSE 0 END;
    INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 3, @InstitutionId = @A, @UserId = @AdminUser, @Id = @SC;
    SELECT @R = Result FROM @Out; DELETE @Out;
    INSERT INTO @Check SELECT N'730 delete of a congregation row (-2)', CASE WHEN @R = -2 AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @SC AND IsDeleted = 0) THEN 1 ELSE 0 END;
    INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 7, @InstitutionId = @A, @UserId = @AdminUser, @Id = @SC;
    SELECT @R = Result FROM @Out; DELETE @Out;
    INSERT INTO @Check SELECT N'730 Can Sign In on is allowed on a congregation row (answers the staff id)', CASE WHEN @R = @SC THEN 1 ELSE 0 END;
    INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 9, @InstitutionId = @A, @UserId = @AdminUser, @Id = @SC, @IsPortalAdmin = 1;
    SELECT @R = Result FROM @Out; DELETE @Out;
    INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 9, @InstitutionId = @A, @UserId = @AdminUser, @Id = @SC, @IsPortalAdmin = 0;
    SELECT @Tmp = Result FROM @Out; DELETE @Out;
    INSERT INTO @Check SELECT N'730 the Admin flag is allowed on a congregation row (on, then off)', CASE WHEN @R = 1 AND @Tmp = 1
         AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @SC AND IsPortalAdmin = 0) THEN 1 ELSE 0 END;
END
ELSE
    INSERT INTO @Check SELECT N'730 congregation-row checks (-6, -2 on update / end / delete, Can Sign In and Admin allowed): no congregation member or role in the database', NULL;

-- Update (same role) and Can Sign In on
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @Id = @S1, @FirstName = N'  Zz Paulo ', @LastName = N'Entered',
     @Email = @PaulEmail, @Phone = N' 555-0102 ', @Notes = N'Zz note', @JobRoleId = @Teacher, @DateFrom = '2025-09-01';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 update with the same role saves in place (same id)', CASE WHEN @R = @S1 AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @S1 AND FirstName = N'Zz Paulo'
     AND Phone = N'555-0102' AND Notes = N'Zz note' AND DateTo IS NULL AND UpdatedBy = @AdminUser) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 7, @InstitutionId = @A, @UserId = -1, @Id = @S1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 Can Sign In on by a caller who is not the Admin (-1)', CASE WHEN @R = -1 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 7, @InstitutionId = @A, @UserId = @AdminUser, @Id = @S1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 Can Sign In on answers the staff id to invite', CASE WHEN @R = @S1 THEN 1 ELSE 0 END;
INSERT INTO @Invite EXEC Institution.usp_Invitation_Manage @ActionId = 1, @InstitutionId = @A, @StaffId = @S1, @Password = N'Zz-Random-Unknown-2!', @TokenHash = '2222222222222222222222222222222222222222222222222222222222222222', @CreatedBy = @AdminUser;
SELECT @PaulUser = UserId FROM @Invite;
SELECT @PaulIU = Id FROM Institution.InstitutionUser WHERE UserId = @PaulUser AND InstitutionId = @A;
INSERT INTO @Check SELECT N'730 + 725 Can Sign In on: a Staff login (PortalRole 2), the account flag, the staff row linked', CASE WHEN (SELECT IsNewAccount FROM @Invite) = 1 AND (SELECT StaffId FROM @Invite) = @S1
     AND EXISTS (SELECT 1 FROM Institution.InstitutionUser WHERE Id = @PaulIU AND PortalRole = 2 AND IsActive = 1 AND StaffId = @S1)
     AND EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = @PaulUser AND HasInstitutionPortalAccess = 1)
     AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @S1 AND AccountUserId = @PaulUser) THEN 1 ELSE 0 END;
DELETE @Invite;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 7, @InstitutionId = @A, @UserId = @AdminUser, @Id = @S1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 Can Sign In on a row that already signs in (-16)', CASE WHEN @R = -16 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 7, @InstitutionId = @A, @UserId = @AdminUser, @Id = @SN;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 Can Sign In on a row with no e-mail (-10)', CASE WHEN @R = -10 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 7, @InstitutionId = @A, @UserId = @AdminUser, @Id = @BAdminStaff;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 Can Sign In on a row of another institution (0)', CASE WHEN @R = 0 AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @BAdminStaff AND AccountUserId IS NULL)
     THEN 1 ELSE 0 END;

-- Role change: the current row ends the day before, a new row carries the new role, the login moves (history, IN29)
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @Id = @S1, @FirstName = N'Zz Paulo', @LastName = N'Entered',
     @Email = @PaulEmail, @Phone = N'555-0102', @Notes = N'Zz note', @JobRoleId = @Chaplain, @DateFrom = '2025-09-01';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 role change with a Date From not after the current one (-8)', CASE WHEN @R = -8 AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @S1 AND JobRoleId = @Teacher
     AND DateTo IS NULL) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @Id = @S1, @FirstName = N'Zz Paulo', @LastName = N'Entered',
     @Email = @PaulEmail, @Phone = N'555-0102', @Notes = N'Zz note', @JobRoleId = @Chaplain, @DateFrom = '2026-01-01';
SELECT @S1b = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 role change ends the old row the day before (history kept)', CASE WHEN @S1b > 0 AND @S1b <> @S1 AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @S1
     AND JobRoleId = @Teacher AND DateTo = '2025-12-31' AND IsActive = 0 AND AccountUserId IS NULL AND IsDeleted = 0) THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'730 role change adds a current row with the new role and the login', CASE WHEN EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @S1b AND InstitutionId = @A
     AND JobRoleId = @Chaplain AND DateFrom = '2026-01-01' AND DateTo IS NULL AND IsActive = 1 AND AccountUserId = @PaulUser AND FirstName = N'Zz Paulo' AND PersonKey = N'E' + @PaulEmail)
     AND EXISTS (SELECT 1 FROM Institution.InstitutionUser WHERE Id = @PaulIU AND StaffId = @S1b AND IsActive = 1) THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'730 the person has two live rows here (the role history of get by id)', CASE WHEN (SELECT COUNT(1) FROM dbo.InstitutionStaff WHERE InstitutionId = @A
     AND PersonKey = N'E' + @PaulEmail AND IsDeleted = 0) = 2 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @Id = @S1, @FirstName = N'Zz Paulo', @LastName = N'Entered',
     @Email = @PaulEmail, @JobRoleId = @Teacher, @DateFrom = '2025-09-01';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 update of an ended row (-9)', CASE WHEN @R = -9 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @Id = @S1b, @FirstName = N'Zz Paulo', @LastName = N'Entered',
     @Email = @PaulEmail, @JobRoleId = @BTeacher, @DateFrom = '2026-03-01';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 update to a job role of another institution (-4)', CASE WHEN @R = -4 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @Id = @BAdminStaff, @FirstName = N'Zz Bea', @LastName = N'Changed',
     @Email = @BAdminEmail, @JobRoleId = @BTeacher, @DateFrom = '2026-03-01';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 update of a row of another institution (0)', CASE WHEN @R = 0 AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @BAdminStaff AND LastName = N'Other')
     THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 2, @InstitutionId = @A, @UserId = -1, @Id = @AdminStaff, @FirstName = N'Zz Ada', @LastName = N'Screens',
     @Email = @AdminEmail, @JobRoleId = @Teacher, @DateFrom = @Today;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 role change of an Admin row by a caller who is not the Admin (-1)', CASE WHEN @R = -1 AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @AdminStaff
     AND JobRoleId = @Principal AND DateTo IS NULL) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 3, @InstitutionId = @A, @UserId = -1, @Id = @AdminStaff;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 delete of an Admin row by a caller who is not the Admin (-1)', CASE WHEN @R = -1 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 6, @InstitutionId = @A, @UserId = -1, @Id = @AdminStaff, @DateTo = @Today;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 end of an Admin row by a caller who is not the Admin (-1)', CASE WHEN @R = -1 THEN 1 ELSE 0 END;
-- Review fixes (IN3): S1, S3, finding 1, finding 2
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 2, @InstitutionId = @A, @UserId = -1, @Id = @AdminStaff, @FirstName = N'Zz Ada', @LastName = N'Screens',
     @Email = @AdminEmail, @Notes = N'Zz changed by staff', @JobRoleId = @Principal, @DateFrom = @Today;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 update of an Admin row by a caller who is not the Admin, same role (-1, S1)', CASE WHEN @R = -1 AND NOT EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @AdminStaff
     AND Notes = N'Zz changed by staff') THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 6, @InstitutionId = @A, @UserId = -1, @Id = @S1b, @DateTo = @Today;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 end of a row with a login by a caller who is not the Admin (-1, S3)', CASE WHEN @R = -1 AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @S1b AND DateTo IS NULL
     AND AccountUserId = @PaulUser) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 3, @InstitutionId = @A, @UserId = -1, @Id = @S1b;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 delete of a row with a login by a caller who is not the Admin (-1, S3)', CASE WHEN @R = -1 AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @S1b AND IsDeleted = 0)
     THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @Id = @S1b, @FirstName = N'Zz Paulo', @LastName = N'Entered',
     @Email = @PaulEmail, @JobRoleId = @Teacher, @DateFrom = DATEADD(DAY, 1, @Today);
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 role change with a Date From in the future (-19)', CASE WHEN @R = -19 AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @S1b AND JobRoleId = @Chaplain
     AND DateTo IS NULL) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @Id = @S1b, @FirstName = N'Zz Paulo', @LastName = N'Entered',
     @Email = N'zz.in3.paul.new@example.org', @JobRoleId = @Chaplain, @DateFrom = '2026-01-01';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 the e-mail of a person with a login is read only (-20, S1)', CASE WHEN @R = -20 AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @S1b AND Email = @PaulEmail)
     THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @Id = @SN, @FirstName = N'Zz Noemail', @LastName = N'Person',
     @Email = @PaulEmail, @JobRoleId = @StaffRole, @DateFrom = '2025-09-01';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 an edit giving an entered person the key of another person here (-21; the caller''s transaction stays open)', CASE WHEN @R = -21 AND @@TRANCOUNT = 1
     AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @SN AND Email IS NULL AND PersonKey = N'Nzz noemail person') THEN 1 ELSE 0 END;
-- Finding 1: renaming an entered person keeps the history joined (every live row of the old key follows). An ended row of the same person is added first.
INSERT INTO dbo.InstitutionStaff (InstitutionId, FirstName, LastName, JobRoleId, DateFrom, DateTo, IsActive, CreatedBy)
VALUES (@A, N'Zz Noemail', N'Person', @Teacher, '2024-09-01', '2025-06-30', 0, 1);
SET @Tmp = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @Id = @SN, @FirstName = N'Zz Renamed', @LastName = N'Person',
     @JobRoleId = @StaffRole, @DateFrom = '2025-09-01';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 renaming an entered person moves every live row of the old key (role history kept)', CASE WHEN @R = @SN
     AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @SN AND PersonKey = N'Nzz renamed person')
     AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @Tmp AND FirstName = N'Zz Renamed' AND PersonKey = N'Nzz renamed person') THEN 1 ELSE 0 END;

-- Person search (10, S2): prefix only, at least 3 characters, no contact data
PRINT N'EXPECT 730 person search with 2 characters: result 1 no row (columns Id, Name, ParishName, Kind); result 2 TotalCount 0.';
EXEC Institution.usp_Staff_Manage @ActionId = 10, @InstitutionId = @A, @UserId = @AdminUser, @PersonSource = 3, @Search = N'Zz';
PRINT N'EXPECT 730 person search "%zz" (a wildcard typed at the start is escaped): result 1 no row; result 2 TotalCount 0.';
EXEC Institution.usp_Staff_Manage @ActionId = 10, @InstitutionId = @A, @UserId = @AdminUser, @PersonSource = 3, @Search = N'%zz';
PRINT N'EXPECT 730 person search of members "Smi": adult, living, not archived members of the diocese whose last name, first name or e-mail starts with "Smi"; columns Id, Name, ParishName, Kind only.';
EXEC Institution.usp_Staff_Manage @ActionId = 10, @InstitutionId = @A, @UserId = @AdminUser, @PersonSource = 3, @Search = N'Smi', @PageSize = 5;

PRINT N'EXPECT 730 get by id (A, the new Chaplain row): result 1 one row FirstName "Zz Paulo", JobRole Chaplain, CanSignIn 1, Source 1; result 2 two rows (Chaplain 2026-01-01, Teacher 2025-09-01 to 2025-12-31).';
EXEC Institution.usp_Staff_Manage @ActionId = 4, @InstitutionId = @A, @UserId = @AdminUser, @Id = @S1b;
PRINT N'EXPECT 730 list (A, current): the Admin, Zz Paulo (Chaplain, CanSignIn 1), Zz Renamed Person (HasEmail 0) and, with congregation data, Zz Rita (Source 2, IsReadOnly 1); TotalCount 3 or 4.';
EXEC Institution.usp_Staff_Manage @ActionId = 5, @InstitutionId = @A, @UserId = @AdminUser, @Status = 1;

-- ---------------------------------------------------------------------------------------------------------------
-- 731 Institution.usp_StaffAccess_Manage (Admin only; the access hangs off the person's login)
-- ---------------------------------------------------------------------------------------------------------------
INSERT INTO @Out EXEC Institution.usp_StaffAccess_Manage @ActionId = 2, @InstitutionId = @A, @UserId = -1, @StaffId = @S1b, @Access = N'[{"FeatureId":3,"AccessLevel":2}]';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'731 save by a caller who is not the Admin (-1)', CASE WHEN @R = -1 AND NOT EXISTS (SELECT 1 FROM Institution.UserModuleAccess WHERE InstitutionUserId = @PaulIU)
     THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_StaffAccess_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @StaffId = @S1b,
     @Access = N'[{"FeatureId":3,"AccessLevel":2},{"FeatureId":4,"AccessLevel":1},{"FeatureId":7,"AccessLevel":2}]';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'731 save: Manage and View rows; a feature that is not grantable is ignored', CASE WHEN @R = 1
     AND EXISTS (SELECT 1 FROM Institution.UserModuleAccess WHERE InstitutionUserId = @PaulIU AND ModuleFeatureId = 3 AND CanView = 1 AND CanManage = 1)
     AND EXISTS (SELECT 1 FROM Institution.UserModuleAccess WHERE InstitutionUserId = @PaulIU AND ModuleFeatureId = 4 AND CanView = 1 AND CanManage = 0)
     AND (SELECT COUNT(1) FROM Institution.UserModuleAccess WHERE InstitutionUserId = @PaulIU) = 2 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_StaffAccess_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @StaffId = @S1b,
     @Access = N'[{"FeatureId":3,"AccessLevel":0},{"FeatureId":4,"AccessLevel":2}]';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'731 save again: None removes the row, View becomes Manage', CASE WHEN @R = 1
     AND NOT EXISTS (SELECT 1 FROM Institution.UserModuleAccess WHERE InstitutionUserId = @PaulIU AND ModuleFeatureId = 3)
     AND EXISTS (SELECT 1 FROM Institution.UserModuleAccess WHERE InstitutionUserId = @PaulIU AND ModuleFeatureId = 4 AND CanView = 1 AND CanManage = 1) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_StaffAccess_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @StaffId = @AdminStaff, @Access = N'[{"FeatureId":3,"AccessLevel":1}]';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'731 save for an Admin (-18)', CASE WHEN @R = -18 AND NOT EXISTS (SELECT 1 FROM Institution.UserModuleAccess WHERE InstitutionUserId = @AdminIU) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_StaffAccess_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @StaffId = @SN, @Access = N'[{"FeatureId":3,"AccessLevel":1}]';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'731 save for a person who cannot sign in (-17)', CASE WHEN @R = -17 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_StaffAccess_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @StaffId = @BAdminStaff, @Access = N'[{"FeatureId":3,"AccessLevel":1}]';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'731 save for a staff row of another institution (0)', CASE WHEN @R = 0 THEN 1 ELSE 0 END;
PRINT N'EXPECT 731 get (Zz Paulo): result 1 Result 1, PortalRole 2; result 2 the six grantable features, Documents AccessLevel 2, the others 0.';
EXEC Institution.usp_StaffAccess_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @StaffId = @S1b;

-- ---------------------------------------------------------------------------------------------------------------
-- 730 Admin flag and the at-least-one-Admin rule (the -11 refusals are in part 2)
-- ---------------------------------------------------------------------------------------------------------------
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 9, @InstitutionId = @A, @UserId = -1, @Id = @S1b, @IsPortalAdmin = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 Admin flag by a caller who is not the Admin (-1)', CASE WHEN @R = -1 AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @S1b AND IsPortalAdmin = 0) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 9, @InstitutionId = @A, @UserId = @AdminUser, @Id = @BAdminStaff, @IsPortalAdmin = 0;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 Admin flag on a row of another institution (0)', CASE WHEN @R = 0 AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @BAdminStaff AND IsPortalAdmin = 1)
     THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 9, @InstitutionId = @A, @UserId = @AdminUser, @Id = @S1b, @IsPortalAdmin = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 Admin flag on: the login becomes PortalRole 1', CASE WHEN @R = 1 AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @S1b AND IsPortalAdmin = 1)
     AND EXISTS (SELECT 1 FROM Institution.InstitutionUser WHERE Id = @PaulIU AND PortalRole = 1) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 9, @InstitutionId = @A, @UserId = @AdminUser, @Id = @AdminStaff, @IsPortalAdmin = 0;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 Admin flag off while another Admin remains: allowed, PortalRole 2', CASE WHEN @R = 1 AND EXISTS (SELECT 1 FROM Institution.InstitutionUser WHERE Id = @AdminIU AND PortalRole = 2)
     AND EXISTS (SELECT 1 FROM Institution.InstitutionUser WHERE Id = @PaulIU AND PortalRole = 1 AND IsActive = 1) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 9, @InstitutionId = @A, @UserId = @PaulUser, @Id = @AdminStaff, @IsPortalAdmin = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 the second Admin gives the flag back', CASE WHEN @R = 1 AND EXISTS (SELECT 1 FROM Institution.InstitutionUser WHERE Id = @AdminIU AND PortalRole = 1) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 9, @InstitutionId = @A, @UserId = @AdminUser, @Id = @S1b, @IsPortalAdmin = 0;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 Admin flag off: the login is back to PortalRole 2', CASE WHEN @R = 1 AND EXISTS (SELECT 1 FROM Institution.InstitutionUser WHERE Id = @PaulIU AND PortalRole = 2) THEN 1 ELSE 0 END;

-- ---------------------------------------------------------------------------------------------------------------
-- 730 end, Can Sign In off, delete: the login moves to another current row or is switched off
-- ---------------------------------------------------------------------------------------------------------------
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @PersonSource = 1, @FirstName = N'Zz Paulo', @LastName = N'Entered',
     @Email = @PaulEmail, @JobRoleId = @Secretary, @DateFrom = '2026-02-01';
SELECT @S1c = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 a second current row of the same person with another role', CASE WHEN @S1c > 0 AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @S1c AND AccountUserId IS NULL)
     THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 6, @InstitutionId = @A, @UserId = @AdminUser, @Id = @S1b, @DateTo = '2026-06-30';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 end a row: the login moves to the other current row of the person', CASE WHEN @R = 1
     AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @S1b AND DateTo = '2026-06-30' AND IsActive = 0 AND AccountUserId IS NULL)
     AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @S1c AND AccountUserId = @PaulUser)
     AND EXISTS (SELECT 1 FROM Institution.InstitutionUser WHERE Id = @PaulIU AND StaffId = @S1c AND IsActive = 1 AND PortalRole = 2) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 6, @InstitutionId = @A, @UserId = @AdminUser, @Id = @S1b, @DateTo = '2026-07-31';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 end of an ended row (-9)', CASE WHEN @R = -9 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 6, @InstitutionId = @A, @UserId = @AdminUser, @Id = @S1c, @DateTo = '2026-01-01';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 end with a Date To before the Date From (-14)', CASE WHEN @R = -14 AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @S1c AND DateTo IS NULL) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 6, @InstitutionId = @A, @UserId = @AdminUser, @Id = @BAdminStaff, @DateTo = @Today;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 end of a row of another institution (0)', CASE WHEN @R = 0 AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @BAdminStaff AND DateTo IS NULL) THEN 1 ELSE 0 END;

INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 8, @InstitutionId = @A, @UserId = -1, @Id = @S1c;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 Can Sign In off by a caller who is not the Admin (-1)', CASE WHEN @R = -1 AND EXISTS (SELECT 1 FROM Institution.InstitutionUser WHERE Id = @PaulIU AND IsActive = 1)
     THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 8, @InstitutionId = @A, @UserId = @AdminUser, @Id = @BAdminStaff;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 Can Sign In off on a row of another institution (0)', CASE WHEN @R = 0 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 8, @InstitutionId = @A, @UserId = @AdminUser, @Id = @S1c;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 Can Sign In off: the login is switched off, tokens used, the account flag cleared', CASE WHEN @R = 1
     AND NOT EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE InstitutionId = @A AND AccountUserId = @PaulUser)
     AND EXISTS (SELECT 1 FROM Institution.InstitutionUser WHERE Id = @PaulIU AND IsActive = 0)
     AND NOT EXISTS (SELECT 1 FROM Institution.PasswordReset WHERE UserId = @PaulUser AND UsedAt IS NULL)
     AND EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = @PaulUser AND HasInstitutionPortalAccess = 0) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 7, @InstitutionId = @A, @UserId = @AdminUser, @Id = @S1c;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Invite EXEC Institution.usp_Invitation_Manage @ActionId = 1, @InstitutionId = @A, @StaffId = @S1c, @Password = N'Zz-Random-Unknown-3!', @TokenHash = '3333333333333333333333333333333333333333333333333333333333333333', @CreatedBy = @AdminUser;
INSERT INTO @Check SELECT N'730 + 725 Can Sign In on again: the same account, the login and the flag back on', CASE WHEN @R = @S1c AND (SELECT IsNewAccount FROM @Invite) = 0
     AND (SELECT UserId FROM @Invite) = @PaulUser AND EXISTS (SELECT 1 FROM Institution.InstitutionUser WHERE Id = @PaulIU AND IsActive = 1 AND StaffId = @S1c)
     AND EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = @PaulUser AND HasInstitutionPortalAccess = 1) THEN 1 ELSE 0 END;
DELETE @Invite;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 6, @InstitutionId = @A, @UserId = @AdminUser, @Id = @S1c, @DateTo = '2026-06-30';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 ending the last current row switches the login off and clears the account flag', CASE WHEN @R = 1
     AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @S1c AND DateTo = '2026-06-30' AND AccountUserId IS NULL)
     AND EXISTS (SELECT 1 FROM Institution.InstitutionUser WHERE Id = @PaulIU AND IsActive = 0)
     AND EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = @PaulUser AND HasInstitutionPortalAccess = 0) THEN 1 ELSE 0 END;

INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 3, @InstitutionId = @A, @UserId = @AdminUser, @Id = @BAdminStaff;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 delete of a row of another institution (0)', CASE WHEN @R = 0 AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @BAdminStaff AND IsDeleted = 0) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 3, @InstitutionId = @A, @UserId = @AdminUser, @Id = @SN;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 delete a row (soft)', CASE WHEN @R = 1 AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @SN AND IsDeleted = 1 AND IsActive = 0) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 3, @InstitutionId = @A, @UserId = @AdminUser, @Id = @SN;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'730 delete of a deleted row (0)', CASE WHEN @R = 0 THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'730 the Admin login of A is untouched by all of the above', CASE WHEN EXISTS (SELECT 1 FROM Institution.InstitutionUser WHERE Id = @AdminIU AND IsActive = 1 AND PortalRole = 1
     AND StaffId = @AdminStaff) THEN 1 ELSE 0 END;

-- ---------------------------------------------------------------------------------------------------------------
-- 732 Institution.usp_StaffImport_Manage
-- ---------------------------------------------------------------------------------------------------------------
DECLARE @Rows nvarchar(max) = N'[
 {"RowNumber":1,"FirstName":"Zz Ann","LastName":"Import","Email":"zz.in3.ann@example.org","Phone":"555-0201","RoleName":"Teacher","DateFrom":"2026-09-01","CanSignIn":true},
 {"RowNumber":2,"FirstName":"Zz Bob","LastName":"Import","Email":null,"RoleName":"Staff","DateFrom":"2026-09-01","CanSignIn":true},
 {"RowNumber":3,"FirstName":"Zz Cid","LastName":"Import","Email":"zz.in3.cid@example.org","RoleName":"Zz No Such Role","DateFrom":"2026-09-01","CanSignIn":false},
 {"RowNumber":4,"FirstName":"Zz Ada","LastName":"Screens","Email":"zz.in3.admin@example.org","RoleName":"Principal","DateFrom":"2026-09-01","CanSignIn":false},
 {"RowNumber":5,"FirstName":"Zz Dee","LastName":"Import","Email":null,"RoleName":"Staff","DateFrom":"2026-09-01","CanSignIn":false},
 {"RowNumber":6,"FirstName":"Zz Dee","LastName":"Import","Email":null,"RoleName":"Staff","DateFrom":"2026-09-02","CanSignIn":false},
 {"RowNumber":7,"FirstName":"Zz Eve","LastName":"Import","Email":null,"RoleName":"Staff","DateFrom":"2026-09-01","CanSignIn":false}
]';

INSERT INTO @Finding EXEC Institution.usp_StaffImport_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @Rows = @Rows;
INSERT INTO @Check SELECT N'732 check: Can Sign In without an e-mail (-10)', CASE WHEN EXISTS (SELECT 1 FROM @Finding WHERE RowNumber = 2 AND ResultCode = -10 AND Severity = 1) THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'732 check: a role name that is not a job role here (-4)', CASE WHEN EXISTS (SELECT 1 FROM @Finding WHERE RowNumber = 3 AND ResultCode = -4) THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'732 check: the person already holds the role here (-7)', CASE WHEN EXISTS (SELECT 1 FROM @Finding WHERE RowNumber = 4 AND ResultCode = -7) THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'732 check: two rows of the file with the same person and role (-7 on both)', CASE WHEN EXISTS (SELECT 1 FROM @Finding WHERE RowNumber = 5 AND ResultCode = -7)
     AND EXISTS (SELECT 1 FROM @Finding WHERE RowNumber = 6 AND ResultCode = -7) THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'732 check: the valid rows have no finding (role matched by name), nothing saved', CASE WHEN NOT EXISTS (SELECT 1 FROM @Finding WHERE RowNumber IN (1, 7))
     AND (SELECT COUNT(1) FROM @Finding) = 5 AND NOT EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE InstitutionId = @A AND LastName = N'Import') THEN 1 ELSE 0 END;
DELETE @Finding;
INSERT INTO @Finding EXEC Institution.usp_StaffImport_Manage @ActionId = 1, @InstitutionId = @A, @UserId = -1, @Rows = @Rows;
INSERT INTO @Check SELECT N'732 check: Can Sign In asked by a caller who is not the Admin (-1)', CASE WHEN EXISTS (SELECT 1 FROM @Finding WHERE RowNumber = 1 AND ResultCode = -1)
     AND NOT EXISTS (SELECT 1 FROM @Finding WHERE RowNumber = 7) THEN 1 ELSE 0 END;
DELETE @Finding;

PRINT N'EXPECT 732 commit (A): result 1 the five findings of rows 2 to 6; result 2 ImportedRows 2; result 3 one StaffId (Zz Ann, Can Sign In).';
EXEC Institution.usp_StaffImport_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @Rows = @Rows;
INSERT INTO @Check SELECT N'732 commit saves the valid rows as entered persons with the role matched by name', CASE WHEN EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE InstitutionId = @A
     AND FirstName = N'Zz Ann' AND Email = N'zz.in3.ann@example.org' AND JobRoleId = @Teacher AND DateFrom = '2026-09-01' AND DateTo IS NULL AND MemberId IS NULL AND AccountUserId IS NULL
     AND CreatedBy = @AdminUser AND IsDeleted = 0)
     AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE InstitutionId = @A AND FirstName = N'Zz Eve' AND JobRoleId = @StaffRole AND IsDeleted = 0) THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'732 commit leaves out every row with an error', CASE WHEN (SELECT COUNT(1) FROM dbo.InstitutionStaff WHERE InstitutionId = @A AND LastName = N'Import') = 2
     AND (SELECT COUNT(1) FROM dbo.InstitutionStaff WHERE InstitutionId = @A AND PersonKey = N'E' + @AdminEmail AND IsDeleted = 0) = 1 THEN 1 ELSE 0 END;

-- ---------------------------------------------------------------------------------------------------------------
-- 733 Institution.usp_Dashboard_Get (on B: its Admin row, its starter roles, documents with and without an expiry)
-- ---------------------------------------------------------------------------------------------------------------
INSERT INTO @Out EXEC Institution.usp_InstitutionDocument_Manage @ActionId = 1, @InstitutionId = @B, @UserId = 1, @DocumentTypeId = 4, @Title = N'Zz Expiring Licence',
     @DocumentDate = DATEADD(DAY, -10, @Today), @ValidTo = DATEADD(DAY, 30, @Today), @FileName = N'zz-in3-b1.pdf', @OriginalFileName = N'b1.pdf', @ContentType = N'application/pdf', @SizeBytes = 100;
DELETE @Out;
INSERT INTO @Out EXEC Institution.usp_InstitutionDocument_Manage @ActionId = 1, @InstitutionId = @B, @UserId = 1, @DocumentTypeId = 1, @Title = N'Zz Charter',
     @DocumentDate = DATEADD(DAY, -10, @Today), @ValidTo = NULL, @FileName = N'zz-in3-b2.pdf', @OriginalFileName = N'b2.pdf', @ContentType = N'application/pdf', @SizeBytes = 100;
DELETE @Out;
INSERT INTO @Out EXEC Institution.usp_InstitutionDocument_Manage @ActionId = 1, @InstitutionId = @B, @UserId = 1, @DocumentTypeId = 5, @Title = N'Zz Accreditation Later',
     @DocumentDate = DATEADD(DAY, -10, @Today), @ValidTo = DATEADD(DAY, 200, @Today), @FileName = N'zz-in3-b3.pdf', @OriginalFileName = N'b3.pdf', @ContentType = N'application/pdf', @SizeBytes = 100;
DELETE @Out;
INSERT INTO @Out EXEC Institution.usp_InstitutionDocument_Manage @ActionId = 1, @InstitutionId = @B, @UserId = 1, @DocumentTypeId = 4, @Title = N'Zz Deleted Licence',
     @DocumentDate = DATEADD(DAY, -10, @Today), @ValidTo = DATEADD(DAY, 20, @Today), @FileName = N'zz-in3-b4.pdf', @OriginalFileName = N'b4.pdf', @ContentType = N'application/pdf', @SizeBytes = 100;
SELECT @BDoc = Result FROM @Out; DELETE @Out;
INSERT INTO @Out2 EXEC Institution.usp_InstitutionDocument_Manage @ActionId = 3, @InstitutionId = @B, @UserId = 1, @Id = @BDoc;
DELETE @Out2;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 1, @InstitutionId = @B, @UserId = 1, @PersonSource = 1, @FirstName = N'Zz Ended', @LastName = N'Person',
     @JobRoleId = @BTeacher, @DateFrom = '2025-09-01';
SELECT @Tmp = Result FROM @Out; DELETE @Out;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 6, @InstitutionId = @B, @UserId = 1, @Id = @Tmp, @DateTo = '2026-06-30';
DELETE @Out;

INSERT INTO @Dash EXEC Institution.usp_Dashboard_Get @InstitutionId = @B;
INSERT INTO @Check SELECT N'733 counts: 1 current staff (an ended row left out), 0 signing in', CASE WHEN (SELECT CurrentStaff FROM @Dash) = 1 AND (SELECT SignInStaff FROM @Dash) = 0 THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'733 counts: 3 live documents (a deleted one left out), 1 expiring within 90 days', CASE WHEN (SELECT Documents FROM @Dash) = 3 AND (SELECT DocumentsExpiring FROM @Dash) = 1
     THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'733 counts: the active job roles (the starter roles of the type)', CASE WHEN (SELECT JobRoles FROM @Dash) = @TemplateRoles THEN 1 ELSE 0 END;
DELETE @Dash;
INSERT INTO @Invite EXEC Institution.usp_Invitation_Manage @ActionId = 1, @InstitutionId = @B, @Password = N'Zz-Random-Unknown-4!', @TokenHash = '4444444444444444444444444444444444444444444444444444444444444444', @CreatedBy = 1;
DELETE @Invite;
INSERT INTO @Out EXEC Institution.usp_JobRole_Manage @ActionId = 2, @InstitutionId = @B, @UserId = 1, @Id = @BTeacher, @Name = N'Teacher', @RoleCategoryId = 3, @IsActive = 0;
DELETE @Out;
INSERT INTO @Dash EXEC Institution.usp_Dashboard_Get @InstitutionId = @B;
INSERT INTO @Check SELECT N'733 counts follow an invited login and a deactivated role', CASE WHEN (SELECT SignInStaff FROM @Dash) = 1 AND (SELECT JobRoles FROM @Dash) = @TemplateRoles - 1 THEN 1 ELSE 0 END;
DELETE @Dash;
INSERT INTO @Dash EXEC Institution.usp_Dashboard_Get @InstitutionId = -1;
INSERT INTO @Check SELECT N'733 an unknown institution counts nothing', CASE WHEN (SELECT CurrentStaff + SignInStaff + Documents + DocumentsExpiring + JobRoles FROM @Dash) = 0 THEN 1 ELSE 0 END;
DELETE @Dash;

ROLLBACK TRANSACTION;

-- =============================================================================================================
-- Part 2: refusals that roll back (or doom) the transaction inside the procedure: one transaction and one fixture each
-- =============================================================================================================
DECLARE @X int, @Y int, @XUser int, @XAdminStaff int, @XTeacher int, @XChaplain int, @YTeacher int, @Xs1 int, @Tc int, @Xst int, @Err int;

-- 728 insert: a name the institution already has (-2)
BEGIN TRANSACTION;
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz IN3 R1 School', @InstitutionTypeId = 1, @SponsorKind = 1, @CreatedBy = 1;
SELECT @X = Result FROM @Out; DELETE @Out;
PRINT N'EXPECT R1 728 insert "Teacher" again: Result -2 (then error 266, caught).';
SET @Err = NULL;
BEGIN TRY EXEC Institution.usp_JobRole_Manage @ActionId = 1, @InstitutionId = @X, @UserId = 1, @Name = N'Teacher', @RoleCategoryId = 3; END TRY BEGIN CATCH SET @Err = ERROR_NUMBER(); END CATCH
SELECT @Tc = @@TRANCOUNT, @Xst = XACT_STATE(); IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
INSERT INTO @Check SELECT N'728 insert with a name in use is refused (-2, the procedure rolls back)', CASE WHEN @Tc = 0 AND ISNULL(@Err, 266) = 266 THEN 1 ELSE 0 END;

-- 728 update: a name of another live role (-2)
BEGIN TRANSACTION;
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz IN3 R2 School', @InstitutionTypeId = 1, @SponsorKind = 1, @CreatedBy = 1;
SELECT @X = Result FROM @Out; DELETE @Out;
SELECT @XTeacher = Id FROM Institution.JobRole WHERE InstitutionId = @X AND SystemCode = N'TEACHER' AND IsDeleted = 0;
PRINT N'EXPECT R2 728 rename Teacher to "Principal": Result -2 (then error 266, caught).';
SET @Err = NULL;
BEGIN TRY EXEC Institution.usp_JobRole_Manage @ActionId = 2, @InstitutionId = @X, @UserId = 1, @Id = @XTeacher, @Name = N'Principal', @RoleCategoryId = 3; END TRY BEGIN CATCH SET @Err = ERROR_NUMBER(); END CATCH
SELECT @Tc = @@TRANCOUNT; IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
INSERT INTO @Check SELECT N'728 update to a name in use is refused (-2, the procedure rolls back)', CASE WHEN @XTeacher IS NOT NULL AND @Tc = 0 AND ISNULL(@Err, 266) = 266 THEN 1 ELSE 0 END;

-- 728 update: a role of another institution (0; the name is unique, so the rollback can only be the not-found path)
BEGIN TRANSACTION;
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz IN3 R3 School', @InstitutionTypeId = 1, @SponsorKind = 1, @CreatedBy = 1;
SELECT @X = Result FROM @Out; DELETE @Out;
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz IN3 R3 Other School', @InstitutionTypeId = 1, @SponsorKind = 1, @CreatedBy = 1;
SELECT @Y = Result FROM @Out; DELETE @Out;
SELECT @YTeacher = Id FROM Institution.JobRole WHERE InstitutionId = @Y AND SystemCode = N'TEACHER' AND IsDeleted = 0;
PRINT N'EXPECT R3 728 update a role of another institution: Result 0 (then error 266, caught).';
SET @Err = NULL;
BEGIN TRY EXEC Institution.usp_JobRole_Manage @ActionId = 2, @InstitutionId = @X, @UserId = 1, @Id = @YTeacher, @Name = N'Zz Unique Role Name', @RoleCategoryId = 3; END TRY BEGIN CATCH SET @Err = ERROR_NUMBER(); END CATCH
SELECT @Tc = @@TRANCOUNT; IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
INSERT INTO @Check SELECT N'728 update of a role of another institution answers not found (0, the procedure rolls back)', CASE WHEN @YTeacher IS NOT NULL AND @Tc = 0 AND ISNULL(@Err, 266) = 266 THEN 1 ELSE 0 END;

-- 728 delete: a role of another institution (0; checked before the held rule)
BEGIN TRANSACTION;
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz IN3 R4 School', @InstitutionTypeId = 1, @SponsorKind = 1, @CreatedBy = 1;
SELECT @X = Result FROM @Out; DELETE @Out;
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz IN3 R4 Other School', @InstitutionTypeId = 1, @SponsorKind = 1, @CreatedBy = 1;
SELECT @Y = Result FROM @Out; DELETE @Out;
SELECT @YTeacher = Id FROM Institution.JobRole WHERE InstitutionId = @Y AND SystemCode = N'TEACHER' AND IsDeleted = 0;
PRINT N'EXPECT R4 728 delete a role of another institution: Result 0 (then error 266, caught).';
SET @Err = NULL;
BEGIN TRY EXEC Institution.usp_JobRole_Manage @ActionId = 3, @InstitutionId = @X, @UserId = 1, @Id = @YTeacher; END TRY BEGIN CATCH SET @Err = ERROR_NUMBER(); END CATCH
SELECT @Tc = @@TRANCOUNT; IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
INSERT INTO @Check SELECT N'728 delete of a role of another institution answers not found (0, the procedure rolls back)', CASE WHEN @YTeacher IS NOT NULL AND @Tc = 0 AND ISNULL(@Err, 266) = 266 THEN 1 ELSE 0 END;

-- 728 delete: a role held by a current staff row (-7; the role is in scope, so the rollback can only be the held path)
BEGIN TRANSACTION;
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz IN3 R5 School', @InstitutionTypeId = 1, @SponsorKind = 1, @CreatedBy = 1;
SELECT @X = Result FROM @Out; DELETE @Out;
SELECT @XTeacher = Id FROM Institution.JobRole WHERE InstitutionId = @X AND SystemCode = N'TEACHER' AND IsDeleted = 0;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 1, @InstitutionId = @X, @UserId = 1, @PersonSource = 1, @FirstName = N'Zz Holder', @LastName = N'Person',
     @JobRoleId = @XTeacher, @DateFrom = '2025-09-01';
SELECT @Xs1 = Result FROM @Out; DELETE @Out;
PRINT N'EXPECT R5 728 delete the held Teacher role: Result -7 (then error 266, caught).';
SET @Err = NULL;
BEGIN TRY EXEC Institution.usp_JobRole_Manage @ActionId = 3, @InstitutionId = @X, @UserId = 1, @Id = @XTeacher; END TRY BEGIN CATCH SET @Err = ERROR_NUMBER(); END CATCH
SELECT @Tc = @@TRANCOUNT; IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
INSERT INTO @Check SELECT N'728 delete of a role held by a current staff row is refused (-7, the procedure rolls back)', CASE WHEN @Xs1 > 0 AND @Tc = 0 AND ISNULL(@Err, 266) = 266 THEN 1 ELSE 0 END;

-- 730 insert: the person already holds that role here (-7 through UX_InstitutionStaff_Current: the insert runs in the procedure's own transaction now, which rolls back)
BEGIN TRANSACTION;
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz IN3 R6 School', @InstitutionTypeId = 1, @SponsorKind = 1, @CreatedBy = 1;
SELECT @X = Result FROM @Out; DELETE @Out;
SELECT @XTeacher = Id FROM Institution.JobRole WHERE InstitutionId = @X AND SystemCode = N'TEACHER' AND IsDeleted = 0;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 1, @InstitutionId = @X, @UserId = 1, @PersonSource = 1, @FirstName = N'Zz Twice', @LastName = N'Person',
     @Email = N'zz.in3.twice@example.org', @JobRoleId = @XTeacher, @DateFrom = '2025-09-01';
SELECT @Xs1 = Result FROM @Out; DELETE @Out;
PRINT N'EXPECT R6 730 add the same person with the same role again: Result -7 (then error 266, caught).';
SET @Err = NULL;
BEGIN TRY EXEC Institution.usp_Staff_Manage @ActionId = 1, @InstitutionId = @X, @UserId = 1, @PersonSource = 1, @FirstName = N'Zz Twice', @LastName = N'Person',
     @Email = N'ZZ.IN3.TWICE@example.org', @JobRoleId = @XTeacher, @DateFrom = '2026-01-01'; END TRY BEGIN CATCH SET @Err = ERROR_NUMBER(); END CATCH
SELECT @Tc = @@TRANCOUNT, @Xst = XACT_STATE(); IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
INSERT INTO @Check SELECT N'730 add a person who already holds the role here is refused (-7, the e-mail compared in lower case; the procedure rolls back)', CASE WHEN @Xs1 > 0 AND ISNULL(@Err, 266) = 266 AND @Tc = 0
     THEN 1 ELSE 0 END;

-- 730 update: a role change into a role the person already holds here (-7, the procedure rolls back)
BEGIN TRANSACTION;
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz IN3 R7 School', @InstitutionTypeId = 1, @SponsorKind = 1, @CreatedBy = 1;
SELECT @X = Result FROM @Out; DELETE @Out;
SELECT @XTeacher = Id FROM Institution.JobRole WHERE InstitutionId = @X AND SystemCode = N'TEACHER' AND IsDeleted = 0;
SELECT @XChaplain = Id FROM Institution.JobRole WHERE InstitutionId = @X AND SystemCode = N'CHAPLAIN' AND IsDeleted = 0;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 1, @InstitutionId = @X, @UserId = 1, @PersonSource = 1, @FirstName = N'Zz Two', @LastName = N'Roles',
     @Email = N'zz.in3.two@example.org', @JobRoleId = @XTeacher, @DateFrom = '2025-09-01';
SELECT @Xs1 = Result FROM @Out; DELETE @Out;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 1, @InstitutionId = @X, @UserId = 1, @PersonSource = 1, @FirstName = N'Zz Two', @LastName = N'Roles',
     @Email = N'zz.in3.two@example.org', @JobRoleId = @XChaplain, @DateFrom = '2025-09-01';
SELECT @Tmp = Result FROM @Out; DELETE @Out;
PRINT N'EXPECT R7 730 change Teacher to the Chaplain role the person already holds: Result -7 (then error 266, caught).';
SET @Err = NULL;
BEGIN TRY EXEC Institution.usp_Staff_Manage @ActionId = 2, @InstitutionId = @X, @UserId = 1, @Id = @Xs1, @FirstName = N'Zz Two', @LastName = N'Roles', @Email = N'zz.in3.two@example.org',
     @JobRoleId = @XChaplain, @DateFrom = '2026-01-01'; END TRY BEGIN CATCH SET @Err = ERROR_NUMBER(); END CATCH
SELECT @Tc = @@TRANCOUNT; IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
INSERT INTO @Check SELECT N'730 role change into a role the person already holds is refused (-7, the procedure rolls back)', CASE WHEN @Xs1 > 0 AND @Tmp > 0 AND @Tc = 0 AND ISNULL(@Err, 266) = 266
     THEN 1 ELSE 0 END;

-- 730 at least one active Admin login (-11): the only Admin removes the flag, ends, switches off or deletes the own row; one fixture each (an institution and its invited Admin)
BEGIN TRANSACTION;
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz IN3 R8 School', @InstitutionTypeId = 1, @SponsorKind = 1,
     @AdminFirstName = N'Zz Ivy', @AdminLastName = N'Only', @AdminEmail = N'zz.in3.r8@example.org', @CreatedBy = 1;
SELECT @X = Result FROM @Out; DELETE @Out;
INSERT INTO @Invite EXEC Institution.usp_Invitation_Manage @ActionId = 1, @InstitutionId = @X, @Password = N'Zz-Random-Unknown-5!', @TokenHash = '5555555555555555555555555555555555555555555555555555555555555555', @CreatedBy = 1;
SELECT @XUser = UserId, @XAdminStaff = StaffId FROM @Invite; DELETE @Invite;
PRINT N'EXPECT R8 730 the only Admin removes the own Admin flag: Result -11 (then error 266, caught).';
SET @Err = NULL;
BEGIN TRY EXEC Institution.usp_Staff_Manage @ActionId = 9, @InstitutionId = @X, @UserId = @XUser, @Id = @XAdminStaff, @IsPortalAdmin = 0; END TRY BEGIN CATCH SET @Err = ERROR_NUMBER(); END CATCH
SELECT @Tc = @@TRANCOUNT; IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
INSERT INTO @Check SELECT N'730 Admin flag off on the last Admin is refused (-11, the procedure rolls back)', CASE WHEN @XAdminStaff > 0 AND @Tc = 0 AND ISNULL(@Err, 266) = 266 THEN 1 ELSE 0 END;

BEGIN TRANSACTION;
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz IN3 R9 School', @InstitutionTypeId = 1, @SponsorKind = 1,
     @AdminFirstName = N'Zz Ivy', @AdminLastName = N'Only', @AdminEmail = N'zz.in3.r9@example.org', @CreatedBy = 1;
SELECT @X = Result FROM @Out; DELETE @Out;
INSERT INTO @Invite EXEC Institution.usp_Invitation_Manage @ActionId = 1, @InstitutionId = @X, @Password = N'Zz-Random-Unknown-6!', @TokenHash = '6666666666666666666666666666666666666666666666666666666666666666', @CreatedBy = 1;
SELECT @XUser = UserId, @XAdminStaff = StaffId FROM @Invite; DELETE @Invite;
PRINT N'EXPECT R9 730 the only Admin ends the own row: Result -11 (then error 266, caught).';
SET @Err = NULL;
BEGIN TRY EXEC Institution.usp_Staff_Manage @ActionId = 6, @InstitutionId = @X, @UserId = @XUser, @Id = @XAdminStaff, @DateTo = @Today; END TRY BEGIN CATCH SET @Err = ERROR_NUMBER(); END CATCH
SELECT @Tc = @@TRANCOUNT; IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
INSERT INTO @Check SELECT N'730 ending the row of the last Admin is refused (-11, the procedure rolls back)', CASE WHEN @XAdminStaff > 0 AND @Tc = 0 AND ISNULL(@Err, 266) = 266 THEN 1 ELSE 0 END;

BEGIN TRANSACTION;
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz IN3 R10 School', @InstitutionTypeId = 1, @SponsorKind = 1,
     @AdminFirstName = N'Zz Ivy', @AdminLastName = N'Only', @AdminEmail = N'zz.in3.r10@example.org', @CreatedBy = 1;
SELECT @X = Result FROM @Out; DELETE @Out;
INSERT INTO @Invite EXEC Institution.usp_Invitation_Manage @ActionId = 1, @InstitutionId = @X, @Password = N'Zz-Random-Unknown-7!', @TokenHash = '7777777777777777777777777777777777777777777777777777777777777777', @CreatedBy = 1;
SELECT @XUser = UserId, @XAdminStaff = StaffId FROM @Invite; DELETE @Invite;
PRINT N'EXPECT R10 730 the only Admin switches the own Can Sign In off: Result -11 (then error 266, caught).';
SET @Err = NULL;
BEGIN TRY EXEC Institution.usp_Staff_Manage @ActionId = 8, @InstitutionId = @X, @UserId = @XUser, @Id = @XAdminStaff; END TRY BEGIN CATCH SET @Err = ERROR_NUMBER(); END CATCH
SELECT @Tc = @@TRANCOUNT; IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
INSERT INTO @Check SELECT N'730 Can Sign In off on the last Admin is refused (-11, the procedure rolls back)', CASE WHEN @XAdminStaff > 0 AND @Tc = 0 AND ISNULL(@Err, 266) = 266 THEN 1 ELSE 0 END;

BEGIN TRANSACTION;
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz IN3 R11 School', @InstitutionTypeId = 1, @SponsorKind = 1,
     @AdminFirstName = N'Zz Ivy', @AdminLastName = N'Only', @AdminEmail = N'zz.in3.r11@example.org', @CreatedBy = 1;
SELECT @X = Result FROM @Out; DELETE @Out;
INSERT INTO @Invite EXEC Institution.usp_Invitation_Manage @ActionId = 1, @InstitutionId = @X, @Password = N'Zz-Random-Unknown-8!', @TokenHash = '8888888888888888888888888888888888888888888888888888888888888888', @CreatedBy = 1;
SELECT @XUser = UserId, @XAdminStaff = StaffId FROM @Invite; DELETE @Invite;
PRINT N'EXPECT R11 730 the only Admin deletes the own row: Result -11 (then error 266, caught).';
SET @Err = NULL;
BEGIN TRY EXEC Institution.usp_Staff_Manage @ActionId = 3, @InstitutionId = @X, @UserId = @XUser, @Id = @XAdminStaff; END TRY BEGIN CATCH SET @Err = ERROR_NUMBER(); END CATCH
SELECT @Tc = @@TRANCOUNT; IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
INSERT INTO @Check SELECT N'730 deleting the row of the last Admin is refused (-11, the procedure rolls back)', CASE WHEN @XAdminStaff > 0 AND @Tc = 0 AND ISNULL(@Err, 266) = 266 THEN 1 ELSE 0 END;

-- =============================================================================================================
-- Part 3: THROWs (outside any transaction; no row is touched)
-- =============================================================================================================
SET @Err = NULL;
BEGIN TRY EXEC Institution.usp_InstitutionProfile_Manage @ActionId = 5, @InstitutionId = -1; END TRY BEGIN CATCH SET @Err = ERROR_NUMBER(); END CATCH
INSERT INTO @Check SELECT N'729 an unknown ActionId throws 50001', CASE WHEN @Err = 50001 THEN 1 ELSE 0 END;
SET @Err = NULL;
BEGIN TRY EXEC Institution.usp_JobRole_Manage @ActionId = 8, @InstitutionId = -1; END TRY BEGIN CATCH SET @Err = ERROR_NUMBER(); END CATCH
INSERT INTO @Check SELECT N'728 an unknown ActionId throws 50001', CASE WHEN @Err = 50001 THEN 1 ELSE 0 END;
SET @Err = NULL;
BEGIN TRY EXEC Institution.usp_InstitutionDocument_Manage @ActionId = 8, @InstitutionId = -1; END TRY BEGIN CATCH SET @Err = ERROR_NUMBER(); END CATCH
INSERT INTO @Check SELECT N'729 an unknown ActionId throws 50001', CASE WHEN @Err = 50001 THEN 1 ELSE 0 END;
SET @Err = NULL;
BEGIN TRY EXEC Institution.usp_Staff_Manage @ActionId = 11, @InstitutionId = -1, @UserId = -1; END TRY BEGIN CATCH SET @Err = ERROR_NUMBER(); END CATCH
INSERT INTO @Check SELECT N'730 an unknown ActionId throws 50001', CASE WHEN @Err = 50001 THEN 1 ELSE 0 END;
SET @Err = NULL;
BEGIN TRY EXEC Institution.usp_StaffAccess_Manage @ActionId = 3, @InstitutionId = -1, @UserId = -1, @StaffId = -1; END TRY BEGIN CATCH SET @Err = ERROR_NUMBER(); END CATCH
INSERT INTO @Check SELECT N'731 an unknown ActionId throws 50001', CASE WHEN @Err = 50001 THEN 1 ELSE 0 END;
SET @Err = NULL;
BEGIN TRY EXEC Institution.usp_StaffImport_Manage @ActionId = 1, @InstitutionId = -1, @UserId = -1, @Rows = N'{"RowNumber":1}'; END TRY BEGIN CATCH SET @Err = ERROR_NUMBER(); END CATCH
INSERT INTO @Check SELECT N'732 rows that are not a JSON array throw 50003', CASE WHEN @Err = 50003 THEN 1 ELSE 0 END;

IF @@TRANCOUNT > 0
    ROLLBACK TRANSACTION;

SELECT CASE WHEN Ok = 1 THEN N'PASS  ' WHEN Ok = 0 THEN N'FAIL  ' ELSE N'SKIP  ' END + Name AS Result FROM @Check ORDER BY Seq;
SELECT SUM(CASE WHEN Ok = 1 THEN 1 ELSE 0 END) AS Passed, SUM(CASE WHEN Ok = 0 THEN 1 ELSE 0 END) AS Failed, SUM(CASE WHEN Ok IS NULL THEN 1 ELSE 0 END) AS Skipped,
       COUNT(1) AS Total FROM @Check;
