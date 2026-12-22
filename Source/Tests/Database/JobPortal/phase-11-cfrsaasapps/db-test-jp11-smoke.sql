-- =====================================================================================================================
-- JP11 smoke check of the ported Job Portal procedures in CFRSaaSApps: every read and the place-related writes run once with
-- CFR users (a licensed diocese, an unlicensed parish of it, a licensed school), inside one transaction that is rolled back.
-- Each call is recorded as ok or with its error; the result sets of the calls are discarded by the runner (only the log matters).
-- =====================================================================================================================
USE CFRSaaSApps;
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @JP uniqueidentifier = 'D81C34C8-17A8-4D77-A5FD-4A69C60D6FD8', @PDio uniqueidentifier = 'AEB14E6D-03CC-4DEE-ADDA-5B0076E124DF',
        @PPar uniqueidentifier = '3AD13BD7-B241-4D78-A49E-5FE7E87854CF', @PSms uniqueidentifier = '76A16B35-64BF-46A4-B019-6722319611BA';
DECLARE @Case TABLE (Id int IDENTITY, CaseName varchar(10), Expected nvarchar(100), Actual nvarchar(100));
DECLARE @R TABLE (Result int);

-- the places: a parish with a diocese and users, that diocese, and a school with administrator, staff and student users
DECLARE @ParishId int, @DioceseId int, @SchoolId int;
SELECT TOP (1) @ParishId = p.Id, @DioceseId = p.DioceseId
FROM JobPortal.PlaceParish AS p
WHERE p.IsDeleted = 0
  AND EXISTS (SELECT 1 FROM auth.UserProduct AS u WHERE u.ProductId = @PPar AND u.OrgEntityType = 3 AND u.OrgId = p.Id AND u.RoleId = 9 AND u.IsDeleted = 0 AND u.IsActive = 1)
  AND EXISTS (SELECT 1 FROM auth.UserProduct AS u WHERE u.ProductId = @PDio AND u.OrgEntityType = 2 AND u.OrgId = p.DioceseId AND u.RoleId = 9 AND u.IsDeleted = 0 AND u.IsActive = 1)
ORDER BY p.Id;
SELECT TOP (1) @SchoolId = s.Id
FROM JobPortal.PlaceSchool AS s
WHERE s.IsDeleted = 0
  AND (SELECT COUNT(DISTINCT u.RoleId) FROM auth.UserProduct AS u
       WHERE u.ProductId = @PSms AND u.OrgEntityType = 1 AND u.OrgId = s.Id AND u.RoleId IN (3, 4, 9) AND u.IsDeleted = 0 AND u.IsActive = 1 AND ISNULL(u.IsLoginDisabled, 0) = 0) = 3
ORDER BY s.Id;
IF @ParishId IS NULL OR @SchoolId IS NULL
    THROW 50001, N'No parish with diocese users, or no school with administrator, staff and student users, in this database.', 1;

DECLARE @UDio uniqueidentifier, @UPar uniqueidentifier, @UAdm uniqueidentifier, @UStf uniqueidentifier, @UStu uniqueidentifier;
SELECT TOP (1) @UDio = u.CFRUserId FROM auth.UserProduct AS u WHERE u.ProductId = @PDio AND u.OrgEntityType = 2 AND u.OrgId = @DioceseId AND u.RoleId = 9 AND u.IsDeleted = 0 AND u.IsActive = 1 AND ISNULL(u.IsLoginDisabled, 0) = 0 ORDER BY u.CFRUserDetailId;
SELECT TOP (1) @UPar = u.CFRUserId FROM auth.UserProduct AS u WHERE u.ProductId = @PPar AND u.OrgEntityType = 3 AND u.OrgId = @ParishId AND u.RoleId = 9 AND u.IsDeleted = 0 AND u.IsActive = 1 AND ISNULL(u.IsLoginDisabled, 0) = 0 ORDER BY u.CFRUserDetailId;
SELECT TOP (1) @UAdm = u.CFRUserId FROM auth.UserProduct AS u WHERE u.ProductId = @PSms AND u.OrgEntityType = 1 AND u.OrgId = @SchoolId AND u.RoleId = 9 AND u.IsDeleted = 0 AND u.IsActive = 1 AND ISNULL(u.IsLoginDisabled, 0) = 0 ORDER BY u.CFRUserDetailId;
SELECT TOP (1) @UStf = u.CFRUserId FROM auth.UserProduct AS u WHERE u.ProductId = @PSms AND u.OrgEntityType = 1 AND u.OrgId = @SchoolId AND u.RoleId = 4 AND u.IsDeleted = 0 AND u.IsActive = 1 AND ISNULL(u.IsLoginDisabled, 0) = 0
    AND NOT EXISTS (SELECT 1 FROM auth.UserProduct AS x WHERE x.CFRUserId = u.CFRUserId AND x.RoleId = 9 AND x.IsDeleted = 0) ORDER BY u.CFRUserDetailId;
SELECT TOP (1) @UStu = u.CFRUserId FROM auth.UserProduct AS u WHERE u.ProductId = @PSms AND u.OrgEntityType = 1 AND u.OrgId = @SchoolId AND u.RoleId = 3 AND u.IsDeleted = 0 AND u.IsActive = 1 AND ISNULL(u.IsLoginDisabled, 0) = 0
    AND NOT EXISTS (SELECT 1 FROM auth.UserProduct AS x WHERE x.CFRUserId = u.CFRUserId AND x.RoleId <> 3 AND x.IsDeleted = 0) ORDER BY u.CFRUserDetailId;

BEGIN TRANSACTION;

-- licences: the diocese and the school buy Job Portal; the parish does not
DECLARE @LicId int = (SELECT ISNULL(MAX(OrganizationProductId), 0) FROM lic.OrganizationProduct);
INSERT INTO lic.OrganizationProduct (OrganizationProductId, ProductOrgId, ProductId, AssignStatus, ActiveStartDate, ActiveEndDate, CreatedDate, IsDeleted, OrgEntityType, CFRDioceseId, CFROrgId)
VALUES (@LicId + 1, 0, @JP, 1, DATEADD(DAY, -1, GETUTCDATE()), DATEADD(DAY, 30, GETUTCDATE()), GETUTCDATE(), 0, 2, @DioceseId, NULL),
       (@LicId + 2, 0, @JP, 1, DATEADD(DAY, -1, GETUTCDATE()), DATEADD(DAY, 30, GETUTCDATE()), GETUTCDATE(), 0, 1, NULL, @SchoolId);

-- the accounts (sign-in sync, usp_Account_Manage 1); the rows are kept in #Acc so no name or e-mail is printed
CREATE TABLE #Acc (AccountId int, CFRUserId uniqueidentifier, Email nvarchar(512), FirstName nvarchar(200), LastName nvarchar(200), ProductId uniqueidentifier,
                   SourceRoleId int, UnitKind tinyint, UnitId int, PortalRole tinyint, DioceseId int, DioceseName nvarchar(500), ParishId int,
                   ParishName nvarchar(500), OrganizationId int, OrganizationName nvarchar(500), IsAdult bit, SessionStartedAt datetime2);
INSERT INTO #Acc EXEC JobPortal.usp_Account_Manage @ActionId = 1, @CfrUserId = @UDio;
INSERT INTO #Acc EXEC JobPortal.usp_Account_Manage @ActionId = 1, @CfrUserId = @UPar;
INSERT INTO #Acc EXEC JobPortal.usp_Account_Manage @ActionId = 1, @CfrUserId = @UAdm;
INSERT INTO #Acc EXEC JobPortal.usp_Account_Manage @ActionId = 1, @CfrUserId = @UStf;
INSERT INTO #Acc EXEC JobPortal.usp_Account_Manage @ActionId = 1, @CfrUserId = @UStu;

DECLARE @ADio int = (SELECT Id FROM JobPortal.Account WHERE CFRUserId = @UDio AND UnitKind = 1 AND UnitId = @DioceseId),
        @APar int = (SELECT Id FROM JobPortal.Account WHERE CFRUserId = @UPar AND UnitKind = 2 AND UnitId = @ParishId),
        @AAdm int = (SELECT Id FROM JobPortal.Account WHERE CFRUserId = @UAdm AND UnitKind = 3 AND UnitId = @SchoolId),
        @AStf int = (SELECT Id FROM JobPortal.Account WHERE CFRUserId = @UStf AND UnitKind = 3 AND UnitId = @SchoolId),
        @AStu int = (SELECT Id FROM JobPortal.Account WHERE CFRUserId = @UStu AND UnitKind = 3 AND UnitId = @SchoolId);

DECLARE @Log TABLE (Id int IDENTITY, Step nvarchar(60), Outcome varchar(5), Detail nvarchar(2000));
DECLARE @Closing date = DATEADD(DAY, 20, CAST(GETUTCDATE() AS date)), @DJob int, @SJob int;
DECLARE @Ret TABLE (Result int);

INSERT INTO @Ret EXEC JobPortal.usp_Job_Manage @ActionId = 1, @AccountId = @ADio, @HiringKind = 1, @HiringId = @DioceseId, @Title = N'JP11 Smoke Diocese', @CategoryId = 1,
     @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'Test', @WorkplaceTypeId = 1, @Location = N'Test', @ClosingDate = @Closing, @ApplyMethod = 1, @ResumeMode = 2, @CoverLetterMode = 3;
SET @DJob = (SELECT Result FROM @Ret);
EXEC JobPortal.usp_Job_Manage @ActionId = 6, @AccountId = @ADio, @Id = @DJob;
DECLARE @Places nvarchar(400) = CONCAT(N'[{"Kind":4,"Id":', @SchoolId, N'},{"Kind":1,"Id":', @DioceseId, N'}]');

BEGIN TRY EXEC JobPortal.usp_Preference_Manage @ActionId = 1, @AccountId = @APar; INSERT @Log VALUES (N'Preference 1', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'Preference 1', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_Preference_Manage @ActionId = 3, @AccountId = @APar, @PlaceKind = 4; INSERT @Log VALUES (N'Preference 3 school', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'Preference 3 school', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_Preference_Manage @ActionId = 3, @AccountId = @APar, @PlaceKind = 3, @DioceseId = @DioceseId; INSERT @Log VALUES (N'Preference 3 parish', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'Preference 3 parish', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_Preference_Manage @ActionId = 2, @AccountId = @APar, @EmploymentTypeIds = N'[1]', @WorkplaceTypeIds = N'[1]', @Places = @Places, @OpenToWork = 1;
          INSERT @Log VALUES (N'Preference 2 save', 'ok', CONCAT(N'places ', (SELECT COUNT(1) FROM JobPortal.PreferencePlace WHERE AccountId = @APar), N', pool ', (SELECT COUNT(1) FROM JobPortal.TalentPool WHERE AccountId = @APar))); END TRY BEGIN CATCH INSERT @Log VALUES (N'Preference 2 save', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_Profile_Manage @ActionId = 1, @AccountId = @APar; INSERT @Log VALUES (N'Profile 1', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'Profile 1', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_Profile_Manage @ActionId = 2, @AccountId = @APar; INSERT @Log VALUES (N'Profile 2', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'Profile 2', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY INSERT @Log SELECT N'Badge parish member', 'ok', STRING_AGG(CONCAT(Kind, N':', Label), N' | ') FROM JobPortal.fn_AccountBadge(@APar); END TRY BEGIN CATCH INSERT @Log VALUES (N'Badge', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY INSERT @Log SELECT N'Badge school staff', 'ok', STRING_AGG(CONCAT(Kind, N':', Label), N' | ') FROM JobPortal.fn_AccountBadge(@AStf); END TRY BEGIN CATCH INSERT @Log VALUES (N'Badge', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 1, @AccountId = @ADio; INSERT @Log VALUES (N'TalentSearch 1', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'TalentSearch 1', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @ADio; INSERT @Log VALUES (N'TalentSearch 2', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'TalentSearch 2', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @AAdm, @PlaceKind = 4, @PlaceId = @SchoolId; INSERT @Log VALUES (N'TalentSearch 2 school', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'TalentSearch 2 school', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 3, @AccountId = @ADio, @Id = @APar; INSERT @Log VALUES (N'TalentSearch 3', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'TalentSearch 3', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_JobForYou_Manage @ActionId = 1, @AccountId = @APar; INSERT @Log VALUES (N'JobForYou parish', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'JobForYou parish', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_JobForYou_Manage @ActionId = 1, @AccountId = @AStu; INSERT @Log VALUES (N'JobForYou student', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'JobForYou student', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_JobSearch_Manage @ActionId = 1, @AccountId = @APar; INSERT @Log VALUES (N'JobSearch 1', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'JobSearch 1', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_JobSearch_Manage @ActionId = 2, @AccountId = @APar, @HiringKind = 1; INSERT @Log VALUES (N'JobSearch 2', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'JobSearch 2', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_JobSearch_Manage @ActionId = 3, @AccountId = @APar, @Id = @DJob; INSERT @Log VALUES (N'JobSearch 3', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'JobSearch 3', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_JobSearch_Manage @ActionId = 4, @AccountId = @APar, @UnitKind = 1, @UnitId = @DioceseId; INSERT @Log VALUES (N'JobSearch 4', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'JobSearch 4', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_JobSearch_Manage @ActionId = 5, @AccountId = @APar, @UnitKind = 1, @UnitId = @DioceseId; INSERT @Log VALUES (N'JobSearch 5', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'JobSearch 5', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_SavedJob_Manage @ActionId = 1, @AccountId = @APar, @Id = @DJob; INSERT @Log VALUES (N'SavedJob 1', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'SavedJob 1', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_Application_Manage @ActionId = 3, @AccountId = @APar, @JobId = @DJob; INSERT @Log VALUES (N'Application 3', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'Application 3', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_Application_Manage @ActionId = 5, @AccountId = @APar; INSERT @Log VALUES (N'Application 5', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'Application 5', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_Applicant_Manage @ActionId = 5, @AccountId = @ADio, @JobId = @DJob; INSERT @Log VALUES (N'Applicant 5', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'Applicant 5', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_Employer_Manage @ActionId = 1, @AccountId = @ADio; INSERT @Log VALUES (N'Employer diocese', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'Employer diocese', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_Employer_Manage @ActionId = 1, @AccountId = @AAdm; INSERT @Log VALUES (N'Employer school', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'Employer school', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_Dashboard_Manage @ActionId = 1, @AccountId = @ADio; INSERT @Log VALUES (N'Dashboard poster', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'Dashboard poster', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_Dashboard_Manage @ActionId = 2, @AccountId = @APar; INSERT @Log VALUES (N'Dashboard seeker', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'Dashboard seeker', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_Report_Manage @ActionId = 1, @AccountId = @ADio; INSERT @Log VALUES (N'Report 1', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'Report 1', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = @ADio; INSERT @Log VALUES (N'Report 2', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'Report 2', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_Invitation_Manage @ActionId = 4, @AccountId = @ADio, @SeekerId = @APar; INSERT @Log VALUES (N'Invitation 4', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'Invitation 4', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @ADio, @SeekerId = @APar, @JobId = @DJob, @Message = N'Test'; INSERT @Log VALUES (N'Invitation 1', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'Invitation 1', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_Invitation_Manage @ActionId = 6, @AccountId = @APar; INSERT @Log VALUES (N'Invitation 6', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'Invitation 6', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_JobAlert_Manage @ActionId = 1, @AccountId = @APar, @Name = N'Smoke', @HiringKind = 3, @Frequency = 1; INSERT @Log VALUES (N'JobAlert 1', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'JobAlert 1', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_JobAlert_Manage @ActionId = 1, @AccountId = @APar, @Name = N'Smoke 2', @DioceseId = @DioceseId, @Frequency = 1; INSERT @Log VALUES (N'JobAlert 1 diocese', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'JobAlert 1 diocese', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_JobAlert_Manage @ActionId = 5, @AccountId = @APar; INSERT @Log VALUES (N'JobAlert 5', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'JobAlert 5', 'ERR', ERROR_MESSAGE()); END CATCH
-- the alerts look back before the diocese job was published and are due now; the worker takes the lease, runs one batch, releases it
UPDATE JobPortal.JobAlert SET WatermarkAt = DATEADD(HOUR, -1, WatermarkAt), NextRunAt = DATEADD(MINUTE, -1, SYSUTCDATETIME()) WHERE AccountId = @APar;
BEGIN TRY EXEC JobPortal.usp_AlertRun_Manage @ActionId = 1, @Name = 'JobPortalWorker', @Holder = 'smoke'; INSERT @Log VALUES (N'AlertRun 1 lease', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'AlertRun 1 lease', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_AlertRun_Manage @ActionId = 3, @Name = 'JobPortalWorker', @Holder = 'smoke'; INSERT @Log VALUES (N'AlertRun 3', 'ok', CONCAT(N'sent rows ', (SELECT COUNT(1) FROM JobPortal.JobAlertSent))); END TRY BEGIN CATCH INSERT @Log VALUES (N'AlertRun 3', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_AlertRun_Manage @ActionId = 2, @Name = 'JobPortalWorker', @Holder = 'smoke'; INSERT @Log VALUES (N'AlertRun 2 release', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'AlertRun 2 release', 'ERR', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC JobPortal.usp_Notice_Manage @ActionId = 4, @AccountId = @APar; INSERT @Log VALUES (N'Notice 4', 'ok', NULL); END TRY BEGIN CATCH INSERT @Log VALUES (N'Notice 4', 'ERR', ERROR_MESSAGE()); END CATCH

IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
SELECT Step, Outcome, Detail FROM @Log ORDER BY Id;
SELECT (SELECT COUNT(1) FROM JobPortal.Account) AS AccountsLeft, (SELECT COUNT(1) FROM JobPortal.Job) AS JobsLeft;
