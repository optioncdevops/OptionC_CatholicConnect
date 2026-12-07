-- Institutions, phase IN5: checks of scripts 682 to 692 (staff tracking): the lookups (682), dbo.fn_InstitutionSafeEnvironmentStatus (683), Institution.usp_SafeEnvironment_Manage
-- (686), usp_StaffCredential_Manage (687), usp_StaffRecognition_Manage (688), usp_StaffExit_Manage (689), usp_ComplianceRenewal_Manage (690),
-- usp_ComplianceReminder_Manage (691) and dbo.usp_InstitutionCompliance_Get (692, the owner report).
-- Part 1 runs inside one transaction that is rolled back: no row is left behind. It uses an existing diocese, creates institution A through dbo.usp_Institution_Manage v3
-- (662) with an invited Admin (661), adds two entered persons through Institution.usp_Staff_Manage (666): Paul (since 2015, a Staff login, an expired safe-environment
-- record, a licence due in 45 days) and Nina (a safe-environment renewal due in 20 days). The congregation row checks use an existing dbo.CongregationMember and
-- dbo.CongregationRole (SKIP when there is none). Exit reason 7 is switched off inside the transaction for the -4 checks.
-- The refusals of 686 (-2), 688 (-3) and 689 (-9 / -2 / -1 / -7) COMMIT the procedure's empty transaction, so they run in part 1 with INSERT ... EXEC.
-- Part 2: 689 -11 rolls back inside the procedure, so it runs in its own transaction with its own fixture (institution X whose only Admin records the own exit), with a
-- plain EXEC after a PRINT of the expected Result; the check reads @@TRANCOUNT 0 and error 266 caught. Part 3: the unknown ActionId THROWs, outside any transaction.
-- Fictional data only (names "Zz ...", e-mails zz.in5.*@example.org, which no real account uses; fixed fictional 64-character token hashes).
-- Procedures with several result sets (688 service record, 690 list, 692 report page) run with a plain EXEC after a printed EXPECT line.
-- The owner report (692) is checked on the difference of its totals (action 2, diocese scope) before and after the fixture, so existing institutions do not matter.
-- Run after applying 619 to 692 in order:  sqlcmd -C -I -b -S <server> -d optionccom_parish -U <user> -i db-test-682-692-tracking.sql   (password in SQLCMDPASSWORD)
-- Each check prints PASS, FAIL or SKIP; the last line gives the totals. Status: written 2026-12-04, NOT run (no database in the session).

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @R int, @A int, @X int, @AdminUser int, @AdminStaff int, @XUser int, @XAdminStaff int, @PaulUser int, @Teacher int, @StaffRole int, @Chaplain int;
DECLARE @Paul int, @Nina int, @SC int, @Assign int, @SePaul int, @SeNina int, @Cred int, @Award int, @Exit int, @Extra int = 0, @Err int, @Tc int;
DECLARE @Out TABLE (Result int);
DECLARE @Invite TABLE (UserId int, StaffId int, FirstName nvarchar(100), Email nvarchar(255), InstitutionName nvarchar(200), IsNewAccount bit);
DECLARE @ExitRow TABLE (Id int, StaffId int, ExitOn date, ExitReasonId int, ExitReasonName nvarchar(100), EligibleToRehire bit, Note nvarchar(500), IsCurrent bit,
                        IsCongregationAssigned bit, AdminOnly bit);
DECLARE @Reason TABLE (Id int, Name nvarchar(100));
DECLARE @Renewal TABLE (Overdue int, DueIn30 int, DueIn60 int, DueIn90 int, SafeEnvironmentExpired int, SafeEnvironmentNotCleared int, CurrentStaff int);
DECLARE @Due TABLE (InstitutionId int, InstitutionName nvarchar(200), LogKind tinyint, ItemKind tinyint, ItemId int, FirstName nvarchar(100), LastName nvarchar(100),
                    ItemName nvarchar(150), DueOn date, DaysLeft int, Threshold smallint);
DECLARE @Recipient TABLE (InstitutionId int, UserId int, Email nvarchar(255), FirstName nvarchar(100), SeesSafeEnvironment bit, SeesCredentials bit);
DECLARE @Added TABLE (RowsAdded int);
DECLARE @Totals TABLE (Phase tinyint, Institutions int, CurrentStaff int, Compliant int, DueSoon int, Expired int, NotCleared int, InstitutionsNeedingAttention int);
DECLARE @Totals0 TABLE (Institutions int, CurrentStaff int, Compliant int, DueSoon int, Expired int, NotCleared int, InstitutionsNeedingAttention int);
DECLARE @Check TABLE (Seq int IDENTITY (1, 1), Name nvarchar(250), Ok bit);   -- a table variable keeps its rows after a rollback; Ok NULL = SKIP
DECLARE @Items nvarchar(max);

DECLARE @AdminEmail nvarchar(255) = N'zz.in5.admin@example.org', @PaulEmail nvarchar(255) = N'zz.in5.paul@example.org', @NinaEmail nvarchar(255) = N'zz.in5.nina@example.org';
DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);     -- the procedures use the UTC date
DECLARE @DioceseId int = (SELECT TOP (1) Id FROM dbo.Diocese WHERE IsDeleted = 0 ORDER BY Id);
DECLARE @CongMember int = (SELECT TOP (1) Id FROM dbo.CongregationMember WHERE IsDeleted = 0 ORDER BY Id);
DECLARE @CongRole int = (SELECT TOP (1) Id FROM dbo.CongregationRole ORDER BY Id);

IF @DioceseId IS NULL
    THROW 50000, 'No diocese: the test needs one.', 1;
IF EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Email LIKE N'zz.in5.%@example.org' AND IsDeleted = 0)
    THROW 50000, 'A fictional e-mail of the test is used by an account.', 1;
IF @@TRANCOUNT <> 0
    THROW 50000, 'Run the test outside a transaction.', 1;

-- =============================================================================================================
-- Part 1: one transaction, rolled back at the end
-- =============================================================================================================
BEGIN TRANSACTION;

-- 682 lookups
INSERT INTO @Check SELECT N'682 nine credential types (kinds 1 to 3 and Other) and seven exit reasons', CASE WHEN (SELECT COUNT(1) FROM Institution.CredentialType WHERE Id BETWEEN 1 AND 9) = 9
     AND EXISTS (SELECT 1 FROM Institution.CredentialType WHERE Id = 9 AND CredentialKind IS NULL) AND (SELECT COUNT(1) FROM Institution.ExitReason WHERE Id BETWEEN 1 AND 7) = 7 THEN 1 ELSE 0 END;

-- 692 totals of the diocese before the fixture
INSERT INTO @Totals0 EXEC dbo.usp_InstitutionCompliance_Get @ActionId = 2, @DioceseId = @DioceseId;
INSERT INTO @Totals SELECT 0, * FROM @Totals0; DELETE @Totals0;

-- Institution A with an invited Admin; Paul (Teacher since 2015, a Staff login) and Nina (Staff)
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz IN5 Tracking School', @InstitutionTypeId = 1, @SponsorKind = 1,
     @AdminFirstName = N'Zz Ada', @AdminLastName = N'Tracking', @AdminEmail = @AdminEmail, @CreatedBy = 1;
SELECT @A = Result FROM @Out; DELETE @Out;
IF ISNULL(@A, 0) <= 0
    THROW 50000, 'dbo.usp_Institution_Manage did not create the test institution.', 1;
INSERT INTO @Invite EXEC Institution.usp_Invitation_Manage @ActionId = 1, @InstitutionId = @A, @Password = N'Zz-Random-Unknown-51!', @TokenHash = '5151515151515151515151515151515151515151515151515151515151515151', @CreatedBy = 1;
SELECT @AdminUser = UserId, @AdminStaff = StaffId FROM @Invite; DELETE @Invite;
SELECT @Teacher = Id FROM Institution.JobRole WHERE InstitutionId = @A AND SystemCode = N'TEACHER' AND IsDeleted = 0;
SELECT @StaffRole = Id FROM Institution.JobRole WHERE InstitutionId = @A AND SystemCode = N'STAFF' AND IsDeleted = 0;
SELECT @Chaplain = Id FROM Institution.JobRole WHERE InstitutionId = @A AND SystemCode = N'CHAPLAIN' AND IsDeleted = 0;

INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @PersonSource = 1, @FirstName = N'Zz Paul', @LastName = N'Tracked',
     @Email = @PaulEmail, @JobRoleId = @Teacher, @DateFrom = '2015-09-01';
SELECT @Paul = Result FROM @Out; DELETE @Out;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @PersonSource = 1, @FirstName = N'Zz Nina', @LastName = N'Tracked',
     @Email = @NinaEmail, @JobRoleId = @StaffRole, @DateFrom = '2024-01-08';
SELECT @Nina = Result FROM @Out; DELETE @Out;
INSERT INTO @Out EXEC Institution.usp_Staff_Manage @ActionId = 7, @InstitutionId = @A, @UserId = @AdminUser, @Id = @Paul;
DELETE @Out;
INSERT INTO @Invite EXEC Institution.usp_Invitation_Manage @ActionId = 1, @InstitutionId = @A, @StaffId = @Paul, @Password = N'Zz-Random-Unknown-52!', @TokenHash = '5252525252525252525252525252525252525252525252525252525252525252', @CreatedBy = @AdminUser;
SELECT @PaulUser = UserId FROM @Invite; DELETE @Invite;
INSERT INTO @Check SELECT N'setup: A, its Admin login, Paul with a Staff login and Nina', CASE WHEN @AdminUser > 0 AND @Paul > 0 AND @Nina > 0 AND @PaulUser > 0
     AND EXISTS (SELECT 1 FROM Institution.InstitutionUser WHERE UserId = @PaulUser AND InstitutionId = @A AND PortalRole = 2 AND IsActive = 1) THEN 1 ELSE 0 END;

-- A congregation row (IN25), when the database has a member and a role
IF @CongMember IS NOT NULL AND @CongRole IS NOT NULL
BEGIN
    INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, InstitutionId, InstitutionJobRoleId, RoleId, StartDate, CreatedBy)
    VALUES (@CongMember, 2, @A, @Chaplain, @CongRole, '2025-01-01', 1);
    SET @Assign = CAST(SCOPE_IDENTITY() AS int);
    INSERT INTO dbo.InstitutionStaff (InstitutionId, FirstName, LastName, Email, JobRoleId, DateFrom, IsActive, CongregationAssignmentId, CreatedBy)
    VALUES (@A, N'Zz Rita', N'Assigned', N'zz.in5.rita@example.org', @Chaplain, '2025-01-01', 1, @Assign, 1);
    SET @SC = CAST(SCOPE_IDENTITY() AS int);
    SET @Extra = 1;
END

-- ---------------------------------------------------------------------------------------------------------------
-- 686 Institution.usp_SafeEnvironment_Manage and 683 dbo.fn_InstitutionSafeEnvironmentStatus
-- ---------------------------------------------------------------------------------------------------------------
INSERT INTO @Out EXEC Institution.usp_SafeEnvironment_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @StaffId = @Paul, @BackgroundCheckOn = '2024-01-10',
     @BackgroundCheckResult = 1, @TrainingProgram = N'Zz Programme', @TrainingCompletedOn = '2024-02-01', @RenewalDueOn = '2024-01-31';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'686 insert with the renewal before the training answers -7', CASE WHEN @R = -7 THEN 1 ELSE 0 END;

DECLARE @PaulDue date = DATEADD(DAY, -10, @Today), @NinaDue date = DATEADD(DAY, 20, @Today), @LicenceDue date = DATEADD(DAY, 45, @Today);
INSERT INTO @Out EXEC Institution.usp_SafeEnvironment_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @StaffId = @Paul, @BackgroundCheckOn = '2023-01-10',
     @BackgroundCheckResult = 1, @TrainingProgram = N'Zz Programme', @TrainingCompletedOn = '2023-02-01', @RenewalDueOn = @PaulDue;
SELECT @SePaul = Result FROM @Out; DELETE @Out;
INSERT INTO @Out EXEC Institution.usp_SafeEnvironment_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @StaffId = @Nina, @BackgroundCheckOn = '2024-01-02',
     @BackgroundCheckResult = 1, @TrainingProgram = N'Zz Programme', @TrainingCompletedOn = '2024-01-05', @RenewalDueOn = @NinaDue;
SELECT @SeNina = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'686 insert saves the record on the staff row (CreatedBy the caller)', CASE WHEN @SePaul > 0 AND @SeNina > 0
     AND EXISTS (SELECT 1 FROM dbo.InstitutionSafeEnvironment WHERE Id = @SePaul AND StaffId = @Paul AND InstitutionId = @A AND RenewalDueOn = @PaulDue AND CreatedBy = @AdminUser) THEN 1 ELSE 0 END;

INSERT INTO @Out EXEC Institution.usp_SafeEnvironment_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @StaffId = @Paul, @BackgroundCheckOn = '2023-01-10',
     @BackgroundCheckResult = 1, @TrainingCompletedOn = '2023-02-01';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'686 a second record for the same person answers -2 (one live record per person)', CASE WHEN @R = -2 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_SafeEnvironment_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @StaffId = -1, @BackgroundCheckResult = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'686 a staff row not found here answers 0', CASE WHEN @R = 0 THEN 1 ELSE 0 END;

INSERT INTO @Check SELECT N'683 status: Paul Expired (3), Nina Due Soon (2), the Admin without a record Not Cleared (4)', CASE
     WHEN (SELECT Status FROM dbo.fn_InstitutionSafeEnvironmentStatus(@Today) WHERE InstitutionId = @A AND StaffId = @Paul) = 3
      AND (SELECT Status FROM dbo.fn_InstitutionSafeEnvironmentStatus(@Today) WHERE InstitutionId = @A AND StaffId = @Nina) = 2
      AND (SELECT Status FROM dbo.fn_InstitutionSafeEnvironmentStatus(@Today) WHERE InstitutionId = @A AND StaffId = @AdminStaff) = 4 THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'683 one row per current person of A', CASE WHEN (SELECT COUNT(1) FROM dbo.fn_InstitutionSafeEnvironmentStatus(@Today) WHERE InstitutionId = @A) = 3 + @Extra THEN 1 ELSE 0 END;

-- ---------------------------------------------------------------------------------------------------------------
-- 687 Institution.usp_StaffCredential_Manage
-- ---------------------------------------------------------------------------------------------------------------
INSERT INTO @Out EXEC Institution.usp_StaffCredential_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @StaffId = @Paul, @CredentialKind = 1, @CredentialTypeId = 4,
     @IssuedOn = '2024-01-01';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'687 a type of another kind answers -6 (Licence with CPR / First Aid)', CASE WHEN @R = -6 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_StaffCredential_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @StaffId = @Paul, @CredentialKind = 1, @CredentialTypeId = 1,
     @IssuedOn = '2024-01-01', @ExpiresOn = '2023-12-31';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'687 an expiry before the issue date answers -7', CASE WHEN @R = -7 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_StaffCredential_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @StaffId = -1, @CredentialKind = 1, @CredentialTypeId = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'687 a staff row not found here answers 0', CASE WHEN @R = 0 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_StaffCredential_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @StaffId = @Paul, @CredentialKind = 1, @CredentialTypeId = 1,
     @Number = N'ZZ-IN5-1', @IssuedBy = N'Zz Board', @IssuedOn = '2024-01-01', @ExpiresOn = @LicenceDue;
SELECT @Cred = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'687 insert saves a licence on the person', CASE WHEN @Cred > 0 AND EXISTS (SELECT 1 FROM Institution.StaffCredential WHERE Id = @Cred AND InstitutionId = @A
     AND StaffId = @Paul AND CredentialKind = 1 AND CredentialTypeId = 1 AND ExpiresOn = @LicenceDue AND CreatedBy = @AdminUser) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_StaffCredential_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @StaffId = @Nina, @CredentialKind = 3, @CredentialTypeId = 9,
     @Level = N'Zz Level', @Hours = 12.5, @IssuedOn = '2024-06-01';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'687 the Other type is offered for every kind (catechist, no expiry)', CASE WHEN @R > 0 THEN 1 ELSE 0 END;

-- ---------------------------------------------------------------------------------------------------------------
-- 688 Institution.usp_StaffRecognition_Manage
-- ---------------------------------------------------------------------------------------------------------------
INSERT INTO @Out EXEC Institution.usp_StaffRecognition_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @StaffId = @Paul, @Title = N'5 Years Of Service',
     @AwardedBy = N'Zz Board', @AwardedOn = '2020-09-01', @MilestoneYears = 5;
SELECT @Award = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'688 insert saves a milestone award', CASE WHEN @Award > 0 AND EXISTS (SELECT 1 FROM Institution.StaffRecognition WHERE Id = @Award AND StaffId = @Paul
     AND MilestoneYears = 5) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_StaffRecognition_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @StaffId = @Paul, @Title = N'Zz Again', @AwardedOn = '2021-01-01',
     @MilestoneYears = 5;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'688 a second live award for the same milestone answers -3', CASE WHEN @R = -3 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_StaffRecognition_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @StaffId = -1, @Title = N'Zz None', @AwardedOn = '2021-01-01';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'688 a staff row not found here answers 0', CASE WHEN @R = 0 THEN 1 ELSE 0 END;
PRINT N'EXPECT 688 service record of Paul: (1) one row, YearsOfService >= 11, FirstDateFrom 2015-09-01, IsCurrent 1; (2) one Teacher row; (3) the 10-year milestone only.';
EXEC Institution.usp_StaffRecognition_Manage @ActionId = 6, @InstitutionId = @A, @StaffId = @Paul;

-- ---------------------------------------------------------------------------------------------------------------
-- 690 Institution.usp_ComplianceRenewal_Manage (before the exit)
-- ---------------------------------------------------------------------------------------------------------------
INSERT INTO @Renewal EXEC Institution.usp_ComplianceRenewal_Manage @ActionId = 2, @InstitutionId = @A;
INSERT INTO @Check SELECT N'690 summary: 1 overdue, 1 due in 30, 2 due in 60 and 90, 1 expired, the not cleared and the current staff', CASE WHEN EXISTS (SELECT 1 FROM @Renewal
     WHERE Overdue = 1 AND DueIn30 = 1 AND DueIn60 = 2 AND DueIn90 = 2 AND SafeEnvironmentExpired = 1 AND SafeEnvironmentNotCleared = 1 + @Extra AND CurrentStaff = 3 + @Extra) THEN 1 ELSE 0 END;
DELETE @Renewal;
PRINT N'EXPECT 690 list, default window: Paul Safe Environment (Overdue), Nina Safe Environment (Due Soon), Paul State Teaching Licence (Due Soon), soonest first; TotalCount 3.';
EXEC Institution.usp_ComplianceRenewal_Manage @ActionId = 1, @InstitutionId = @A;
PRINT N'EXPECT 690 list, window 1 (overdue only): Paul Safe Environment only; TotalCount 1.';
EXEC Institution.usp_ComplianceRenewal_Manage @ActionId = 1, @InstitutionId = @A, @Window = 1;

-- ---------------------------------------------------------------------------------------------------------------
-- 691 Institution.usp_ComplianceReminder_Manage
-- ---------------------------------------------------------------------------------------------------------------
INSERT INTO @Due EXEC Institution.usp_ComplianceReminder_Manage @ActionId = 1;
DELETE @Due WHERE InstitutionId <> @A;
INSERT INTO @Check SELECT N'691 due items of A: Paul safe environment (threshold 0), Nina (30), the licence (60)', CASE WHEN (SELECT COUNT(1) FROM @Due) = 3
     AND EXISTS (SELECT 1 FROM @Due WHERE LogKind = 1 AND ItemId = @SePaul AND Threshold = 0)
     AND EXISTS (SELECT 1 FROM @Due WHERE LogKind = 1 AND ItemId = @SeNina AND Threshold = 30 AND DueOn = @NinaDue)
     AND EXISTS (SELECT 1 FROM @Due WHERE LogKind = 2 AND ItemId = @Cred AND Threshold = 60) THEN 1 ELSE 0 END;
SET @Items = (SELECT InstitutionId, LogKind, ItemId, DueOn, Threshold FROM @Due WHERE LogKind = 1 AND ItemId = @SeNina FOR JSON PATH);
INSERT INTO @Added EXEC Institution.usp_ComplianceReminder_Manage @ActionId = 3, @Items = @Items;
INSERT INTO @Added EXEC Institution.usp_ComplianceReminder_Manage @ActionId = 3, @Items = @Items;
INSERT INTO @Check SELECT N'691 record sent adds the item once (1 then 0)', CASE WHEN (SELECT SUM(RowsAdded) FROM @Added) = 1 AND (SELECT MIN(RowsAdded) FROM @Added) = 0 THEN 1 ELSE 0 END;
DELETE @Due;
INSERT INTO @Due EXEC Institution.usp_ComplianceReminder_Manage @ActionId = 1;
DELETE @Due WHERE InstitutionId <> @A;
INSERT INTO @Check SELECT N'691 a threshold already mailed is not answered again', CASE WHEN (SELECT COUNT(1) FROM @Due) = 2 AND NOT EXISTS (SELECT 1 FROM @Due WHERE ItemId = @SeNina AND LogKind = 1) THEN 1 ELSE 0 END;
DELETE @Due;
SET @Items = N'[' + CAST(@A AS nvarchar(20)) + N']';
INSERT INTO @Recipient EXEC Institution.usp_ComplianceReminder_Manage @ActionId = 2, @InstitutionIds = @Items;
INSERT INTO @Check SELECT N'691 recipients: the Admin of A (SKIP when the invited account is not active yet), never Paul without access', CASE
     WHEN NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = @AdminUser AND IsActive = 1 AND HasInstitutionPortalAccess = 1) THEN NULL
     WHEN EXISTS (SELECT 1 FROM @Recipient WHERE UserId = @AdminUser AND SeesSafeEnvironment = 1 AND SeesCredentials = 1) AND NOT EXISTS (SELECT 1 FROM @Recipient WHERE UserId = @PaulUser) THEN 1 ELSE 0 END;
DELETE @Recipient;
UPDATE dbo.UserDetails SET IsLocked = 1 WHERE Id = @AdminUser;
INSERT INTO @Recipient EXEC Institution.usp_ComplianceReminder_Manage @ActionId = 2, @InstitutionIds = @Items;
UPDATE dbo.UserDetails SET IsLocked = 0 WHERE Id = @AdminUser;
INSERT INTO @Check SELECT N'691 recipients: a locked account is never mailed (the sign-in rule)', CASE WHEN NOT EXISTS (SELECT 1 FROM @Recipient WHERE UserId = @AdminUser) THEN 1 ELSE 0 END;
DELETE @Recipient;

-- ---------------------------------------------------------------------------------------------------------------
-- 692 dbo.usp_InstitutionCompliance_Get (before the exit)
-- ---------------------------------------------------------------------------------------------------------------
INSERT INTO @Totals0 EXEC dbo.usp_InstitutionCompliance_Get @ActionId = 2, @DioceseId = @DioceseId;
INSERT INTO @Totals SELECT 1, * FROM @Totals0; DELETE @Totals0;
INSERT INTO @Check SELECT N'692 totals grow by A: 1 institution, its current staff, 1 due soon, 1 expired, the not cleared, 1 needing attention', CASE WHEN EXISTS (
     SELECT 1 FROM @Totals AS b INNER JOIN @Totals AS a ON b.Phase = 0 AND a.Phase = 1
     WHERE a.Institutions - b.Institutions = 1 AND a.CurrentStaff - b.CurrentStaff = 3 + @Extra AND a.Compliant = b.Compliant AND a.DueSoon - b.DueSoon = 1
       AND a.Expired - b.Expired = 1 AND a.NotCleared - b.NotCleared = 1 + @Extra AND a.InstitutionsNeedingAttention - b.InstitutionsNeedingAttention = 1) THEN 1 ELSE 0 END;
PRINT N'EXPECT 692 report, search "Zz IN5", status 3: one row Zz IN5 Tracking School, CurrentStaff 3 (4 with the congregation row), DueSoon 1, Expired 1, CompliantPercent 0; TotalCount 1.';
EXEC dbo.usp_InstitutionCompliance_Get @ActionId = 1, @DioceseId = @DioceseId, @Search = N'Zz IN5', @ComplianceStatus = 3;
PRINT N'EXPECT 692 report, search "Zz IN5", status 1 (all compliant): no row; TotalCount 0.';
EXEC dbo.usp_InstitutionCompliance_Get @ActionId = 1, @DioceseId = @DioceseId, @Search = N'Zz IN5', @ComplianceStatus = 1;

-- ---------------------------------------------------------------------------------------------------------------
-- 689 Institution.usp_StaffExit_Manage
-- ---------------------------------------------------------------------------------------------------------------
INSERT INTO @Reason EXEC Institution.usp_StaffExit_Manage @ActionId = 4, @InstitutionId = @A;
INSERT INTO @Check SELECT N'689 reasons: the seven active reasons', CASE WHEN (SELECT COUNT(1) FROM @Reason WHERE Id BETWEEN 1 AND 7) = 7 THEN 1 ELSE 0 END;
DELETE @Reason;

INSERT INTO @ExitRow EXEC Institution.usp_StaffExit_Manage @ActionId = 3, @InstitutionId = @A, @StaffId = @Paul;
INSERT INTO @Check SELECT N'689 get before the exit: no exit, current, Admin only (Paul has a login)', CASE WHEN EXISTS (SELECT 1 FROM @ExitRow WHERE Id IS NULL AND IsCurrent = 1
     AND IsCongregationAssigned = 0 AND AdminOnly = 1) THEN 1 ELSE 0 END;
DELETE @ExitRow;
INSERT INTO @ExitRow EXEC Institution.usp_StaffExit_Manage @ActionId = 3, @InstitutionId = @A, @StaffId = -1;
INSERT INTO @Check SELECT N'689 get of a staff row not found here answers no row', CASE WHEN NOT EXISTS (SELECT 1 FROM @ExitRow) THEN 1 ELSE 0 END;

INSERT INTO @Out EXEC Institution.usp_StaffExit_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @StaffId = -1, @ExitOn = @Today, @ExitReasonId = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'689 exit of a staff row not found here answers 0', CASE WHEN @R = 0 THEN 1 ELSE 0 END;
UPDATE Institution.ExitReason SET IsActive = 0 WHERE Id = 7;
INSERT INTO @Out EXEC Institution.usp_StaffExit_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @StaffId = @Paul, @ExitOn = @Today, @ExitReasonId = 7;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'689 exit with a reason that is not active answers -4', CASE WHEN @R = -4 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_StaffExit_Manage @ActionId = 1, @InstitutionId = @A, @UserId = -1, @StaffId = @Paul, @ExitOn = @Today, @ExitReasonId = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'689 exit of a person with a login by a caller who is not the Admin answers -1', CASE WHEN @R = -1 THEN 1 ELSE 0 END;
SET @R = NULL;
DECLARE @Tomorrow date = DATEADD(DAY, 1, @Today);
INSERT INTO @Out EXEC Institution.usp_StaffExit_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @StaffId = @Paul, @ExitOn = @Tomorrow, @ExitReasonId = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Out EXEC Institution.usp_StaffExit_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @StaffId = @Paul, @ExitOn = '2015-08-31', @ExitReasonId = 1;
SELECT @Tc = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'689 exit in the future or before the Date From answers -7 (nothing written)', CASE WHEN @R = -7 AND @Tc = -7
     AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @Paul AND DateTo IS NULL AND IsActive = 1) THEN 1 ELSE 0 END;
IF @SC IS NOT NULL
BEGIN
    INSERT INTO @ExitRow EXEC Institution.usp_StaffExit_Manage @ActionId = 3, @InstitutionId = @A, @StaffId = @SC;
    INSERT INTO @Out EXEC Institution.usp_StaffExit_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @StaffId = @SC, @ExitOn = @Today, @ExitReasonId = 1;
    SELECT @R = Result FROM @Out; DELETE @Out;
    INSERT INTO @Check SELECT N'689 a congregation row: get marks it, exit answers -2', CASE WHEN @R = -2 AND EXISTS (SELECT 1 FROM @ExitRow WHERE IsCongregationAssigned = 1) THEN 1 ELSE 0 END;
END
ELSE
    INSERT INTO @Check SELECT N'689 a congregation row answers -2 (no congregation member or role in the database)', NULL;
DELETE @ExitRow;

INSERT INTO @Out EXEC Institution.usp_StaffExit_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @StaffId = @Paul, @ExitOn = @Today, @ExitReasonId = 1,
     @EligibleToRehire = 1, @Note = N'  Zz moved away ';
SELECT @Exit = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'689 exit saves the exit on the newest current row (note trimmed)', CASE WHEN @Exit > 0 AND EXISTS (SELECT 1 FROM Institution.StaffExit WHERE Id = @Exit
     AND InstitutionId = @A AND StaffId = @Paul AND ExitOn = @Today AND ExitReasonId = 1 AND EligibleToRehire = 1 AND Note = N'Zz moved away' AND CreatedBy = @AdminUser) THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'689 exit ends every current row of the person on the date (inactive, no account link)', CASE WHEN NOT EXISTS (SELECT 1 FROM dbo.InstitutionStaff
     WHERE InstitutionId = @A AND PersonKey = (SELECT PersonKey FROM dbo.InstitutionStaff WHERE Id = @Paul) AND IsDeleted = 0 AND (DateTo IS NULL OR AccountUserId IS NOT NULL))
     AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @Paul AND DateTo = @Today AND IsActive = 0 AND UpdatedBy = @AdminUser) THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'689 exit switches the login off (login inactive, tokens used, portal flag cleared)', CASE WHEN NOT EXISTS (SELECT 1 FROM Institution.InstitutionUser
     WHERE UserId = @PaulUser AND InstitutionId = @A AND IsActive = 1) AND NOT EXISTS (SELECT 1 FROM Institution.PasswordReset WHERE UserId = @PaulUser AND UsedAt IS NULL)
     AND EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = @PaulUser AND HasInstitutionPortalAccess = 0) THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'689 exit keeps the Admin login', CASE WHEN EXISTS (SELECT 1 FROM Institution.InstitutionUser WHERE UserId = @AdminUser AND InstitutionId = @A AND IsActive = 1
     AND PortalRole = 1) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_StaffExit_Manage @ActionId = 1, @InstitutionId = @A, @UserId = @AdminUser, @StaffId = @Paul, @ExitOn = @Today, @ExitReasonId = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'689 a second exit of a person who has left answers -9', CASE WHEN @R = -9 THEN 1 ELSE 0 END;

INSERT INTO @Out EXEC Institution.usp_StaffExit_Manage @ActionId = 2, @InstitutionId = @A, @UserId = -1, @Id = @Exit, @ExitReasonId = 2, @EligibleToRehire = 0, @Note = N'Zz not allowed';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'689 update of the exit of a person who had a login by a caller who is not the Admin answers -1 (nothing written)', CASE WHEN @R = -1
     AND EXISTS (SELECT 1 FROM Institution.StaffExit WHERE Id = @Exit AND ExitReasonId = 1 AND Note = N'Zz moved away' AND UpdatedBy IS NULL) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_StaffExit_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @Id = @Exit, @ExitReasonId = 2, @EligibleToRehire = 0, @Note = N'Zz retired';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'689 update changes the reason, the rehire flag and the note, keeps the date', CASE WHEN @R = 1 AND EXISTS (SELECT 1 FROM Institution.StaffExit WHERE Id = @Exit
     AND ExitReasonId = 2 AND EligibleToRehire = 0 AND Note = N'Zz retired' AND ExitOn = @Today AND UpdatedBy = @AdminUser) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_StaffExit_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @Id = @Exit, @ExitReasonId = 7;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Out EXEC Institution.usp_StaffExit_Manage @ActionId = 2, @InstitutionId = @A, @UserId = @AdminUser, @Id = -1, @ExitReasonId = 1;
SELECT @Tc = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'689 update with a reason that is not active answers -4; an exit not found answers 0', CASE WHEN @R = -4 AND @Tc = 0 THEN 1 ELSE 0 END;
INSERT INTO @ExitRow EXEC Institution.usp_StaffExit_Manage @ActionId = 3, @InstitutionId = @A, @StaffId = @Paul;
INSERT INTO @Check SELECT N'689 get after the exit: the exit, not current, Admin only (Paul had a login: only the Admin edits the exit)', CASE WHEN EXISTS (SELECT 1 FROM @ExitRow
     WHERE Id = @Exit AND ExitReasonId = 2 AND ExitReasonName IS NOT NULL AND IsCurrent = 0 AND AdminOnly = 1) THEN 1 ELSE 0 END;
DELETE @ExitRow;

-- 690 and 692 after the exit: Paul's items and status are gone (records stay, a person who left is not counted)
INSERT INTO @Renewal EXEC Institution.usp_ComplianceRenewal_Manage @ActionId = 2, @InstitutionId = @A;
INSERT INTO @Check SELECT N'690 after the exit: no overdue item, Nina only due, Paul not counted', CASE WHEN EXISTS (SELECT 1 FROM @Renewal WHERE Overdue = 0 AND DueIn90 = 1
     AND SafeEnvironmentExpired = 0 AND CurrentStaff = 2 + @Extra) AND EXISTS (SELECT 1 FROM dbo.InstitutionSafeEnvironment WHERE Id = @SePaul AND IsDeleted = 0) THEN 1 ELSE 0 END;
DELETE @Renewal;
INSERT INTO @Totals0 EXEC dbo.usp_InstitutionCompliance_Get @ActionId = 2, @DioceseId = @DioceseId;
INSERT INTO @Totals SELECT 2, * FROM @Totals0; DELETE @Totals0;
INSERT INTO @Check SELECT N'692 after the exit: one current person and the expired person fewer', CASE WHEN EXISTS (SELECT 1 FROM @Totals AS b INNER JOIN @Totals AS a ON b.Phase = 1 AND a.Phase = 2
     WHERE b.CurrentStaff - a.CurrentStaff = 1 AND b.Expired - a.Expired = 1 AND a.DueSoon = b.DueSoon) THEN 1 ELSE 0 END;
INSERT INTO @Totals0 EXEC dbo.usp_InstitutionCompliance_Get @ActionId = 2, @CongregationId = -1;
INSERT INTO @Check SELECT N'692 a congregation with no institution sees zero institutions (scope from the parameters only)', CASE WHEN (SELECT Institutions FROM @Totals0) = 0 THEN 1 ELSE 0 END;
DELETE @Totals0;

ROLLBACK TRANSACTION;

-- =============================================================================================================
-- Part 2: refusals that roll back the transaction inside the procedure: one transaction and one fixture each
-- =============================================================================================================
BEGIN TRANSACTION;
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz IN5 R11 School', @InstitutionTypeId = 1, @SponsorKind = 1,
     @AdminFirstName = N'Zz Ivy', @AdminLastName = N'Only', @AdminEmail = N'zz.in5.r11@example.org', @CreatedBy = 1;
SELECT @X = Result FROM @Out; DELETE @Out;
INSERT INTO @Invite EXEC Institution.usp_Invitation_Manage @ActionId = 1, @InstitutionId = @X, @Password = N'Zz-Random-Unknown-53!', @TokenHash = '5353535353535353535353535353535353535353535353535353535353535353', @CreatedBy = 1;
SELECT @XUser = UserId, @XAdminStaff = StaffId FROM @Invite; DELETE @Invite;
PRINT N'EXPECT R11 689 the only Admin records the own exit: Result -11 (then error 266, caught).';
SET @Err = NULL;
BEGIN TRY EXEC Institution.usp_StaffExit_Manage @ActionId = 1, @InstitutionId = @X, @UserId = @XUser, @StaffId = @XAdminStaff, @ExitOn = @Today, @ExitReasonId = 1; END TRY BEGIN CATCH SET @Err = ERROR_NUMBER(); END CATCH
SELECT @Tc = @@TRANCOUNT; IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
INSERT INTO @Check SELECT N'689 the exit of the last Admin is refused (-11, the procedure rolls back)', CASE WHEN @XAdminStaff > 0 AND @Tc = 0 AND ISNULL(@Err, 266) = 266 THEN 1 ELSE 0 END;

-- =============================================================================================================
-- Part 3: THROWs (outside any transaction; no row is touched)
-- =============================================================================================================
SET @Err = NULL;
BEGIN TRY EXEC Institution.usp_SafeEnvironment_Manage @ActionId = 6, @InstitutionId = -1; END TRY BEGIN CATCH SET @Err = ERROR_NUMBER(); END CATCH
INSERT INTO @Check SELECT N'686 an unknown ActionId throws 50001', CASE WHEN @Err = 50001 THEN 1 ELSE 0 END;
SET @Err = NULL;
BEGIN TRY EXEC Institution.usp_StaffCredential_Manage @ActionId = 8, @InstitutionId = -1; END TRY BEGIN CATCH SET @Err = ERROR_NUMBER(); END CATCH
INSERT INTO @Check SELECT N'687 an unknown ActionId throws 50001', CASE WHEN @Err = 50001 THEN 1 ELSE 0 END;
SET @Err = NULL;
BEGIN TRY EXEC Institution.usp_StaffRecognition_Manage @ActionId = 7, @InstitutionId = -1; END TRY BEGIN CATCH SET @Err = ERROR_NUMBER(); END CATCH
INSERT INTO @Check SELECT N'688 an unknown ActionId throws 50001', CASE WHEN @Err = 50001 THEN 1 ELSE 0 END;
SET @Err = NULL;
BEGIN TRY EXEC Institution.usp_StaffExit_Manage @ActionId = 5, @InstitutionId = -1; END TRY BEGIN CATCH SET @Err = ERROR_NUMBER(); END CATCH
INSERT INTO @Check SELECT N'689 an unknown ActionId throws 50001', CASE WHEN @Err = 50001 THEN 1 ELSE 0 END;
SET @Err = NULL;
BEGIN TRY EXEC Institution.usp_ComplianceRenewal_Manage @ActionId = 3, @InstitutionId = -1; END TRY BEGIN CATCH SET @Err = ERROR_NUMBER(); END CATCH
INSERT INTO @Check SELECT N'690 an unknown ActionId throws 50001', CASE WHEN @Err = 50001 THEN 1 ELSE 0 END;
SET @Err = NULL;
BEGIN TRY EXEC Institution.usp_ComplianceReminder_Manage @ActionId = 4; END TRY BEGIN CATCH SET @Err = ERROR_NUMBER(); END CATCH
INSERT INTO @Check SELECT N'691 an unknown ActionId throws 50001', CASE WHEN @Err = 50001 THEN 1 ELSE 0 END;
SET @Err = NULL;
BEGIN TRY EXEC dbo.usp_InstitutionCompliance_Get @ActionId = 3; END TRY BEGIN CATCH SET @Err = ERROR_NUMBER(); END CATCH
INSERT INTO @Check SELECT N'692 an unknown ActionId throws 50001', CASE WHEN @Err = 50001 THEN 1 ELSE 0 END;

IF @@TRANCOUNT > 0
    ROLLBACK TRANSACTION;

SELECT CASE WHEN Ok = 1 THEN N'PASS  ' WHEN Ok = 0 THEN N'FAIL  ' ELSE N'SKIP  ' END + Name AS Result FROM @Check ORDER BY Seq;
SELECT SUM(CASE WHEN Ok = 1 THEN 1 ELSE 0 END) AS Passed, SUM(CASE WHEN Ok = 0 THEN 1 ELSE 0 END) AS Failed, SUM(CASE WHEN Ok IS NULL THEN 1 ELSE 0 END) AS Skipped,
       COUNT(1) AS Total FROM @Check;
