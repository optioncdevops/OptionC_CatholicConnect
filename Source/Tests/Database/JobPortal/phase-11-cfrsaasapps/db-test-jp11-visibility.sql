-- =====================================================================================================================
-- JP11 functional check of the Job Portal in CFRSaaSApps (scripts CFRSaaSApps/JobPortal 001 to 014). Everything runs in one
-- transaction that is rolled back: no row stays behind. Run against a CFRSaaSApps that holds CFR users (dev).
-- Cases:
--   V1  a diocese with a Job Portal licence: its staff user is a Diocese Poster (PortalRole 2)
--   V2  a parish without a licence: its staff user stays a Job Seeker (PortalRole 1) and cannot post (-2)
--   V3  the diocese job published to its diocese is seen by the member of a parish of that diocese (PM decision 2026-12-18)
--   V4  a school with a licence: its administrator and its staff are School Posters (PortalRole 4); a student is not
--   V5  a new school job gets its own school as the default audience (014)
--   V6  the school poster's place picker offers its own school only; a diocese poster's offers the schools
--   V7  the school job is seen by a student of the school, not by the diocese user; groups narrow it to the Student group
--   V8  Find Jobs (usp_JobSearch_Manage 2) of the parish member counts the diocese job
--   V9  an expired licence makes the poster a seeker again
-- The users are taken from the data by product, role and place; no e-mail or name is printed.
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

INSERT INTO @Case (CaseName, Expected, Actual) SELECT 'V1', N'2', CAST((SELECT PortalRole FROM JobPortal.fn_AccountCurrent() WHERE AccountId = @ADio) AS nvarchar(100));
INSERT INTO @Case (CaseName, Expected, Actual) SELECT 'V2', N'1', CAST((SELECT PortalRole FROM JobPortal.fn_AccountCurrent() WHERE AccountId = @APar) AS nvarchar(100));
INSERT INTO @Case (CaseName, Expected, Actual) SELECT 'V4', N'4/4/1', CONCAT((SELECT PortalRole FROM JobPortal.fn_AccountCurrent() WHERE AccountId = @AAdm), N'/',
                                                                              (SELECT PortalRole FROM JobPortal.fn_AccountCurrent() WHERE AccountId = @AStf), N'/',
                                                                              (SELECT PortalRole FROM JobPortal.fn_AccountCurrent() WHERE AccountId = @AStu));

DECLARE @Closing date = DATEADD(DAY, 20, CAST(GETUTCDATE() AS date)), @DJob int, @SJob int, @Version bigint;

-- V2: the unlicensed parish cannot post
DELETE FROM @R;
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 1, @AccountId = @APar, @HiringKind = 2, @HiringId = @ParishId, @Title = N'JP11 Test', @CategoryId = 1,
     @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'Test', @WorkplaceTypeId = 1, @Location = N'Test', @ClosingDate = @Closing, @ApplyMethod = 1, @ResumeMode = 1, @CoverLetterMode = 3;
INSERT INTO @Case (CaseName, Expected, Actual) SELECT 'V2b', N'-2', CAST((SELECT Result FROM @R) AS nvarchar(100));

-- V3: the diocese job (default audience: its diocese), published
DELETE FROM @R;
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 1, @AccountId = @ADio, @HiringKind = 1, @HiringId = @DioceseId, @Title = N'JP11 Test Diocese', @CategoryId = 1,
     @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'Test', @WorkplaceTypeId = 1, @Location = N'Test', @ClosingDate = @Closing, @ApplyMethod = 1, @ResumeMode = 1, @CoverLetterMode = 3;
SET @DJob = (SELECT Result FROM @R);
DELETE FROM @R;
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 6, @AccountId = @ADio, @Id = @DJob;
INSERT INTO @Case (CaseName, Expected, Actual) SELECT 'V3a', N'1', CAST((SELECT Result FROM @R) AS nvarchar(100));
INSERT INTO @Case (CaseName, Expected, Actual) SELECT 'V3b', N'1', CAST((SELECT COUNT(1) FROM JobPortal.fn_VisibleJob(@APar) WHERE JobId = @DJob) AS nvarchar(100));
INSERT INTO @Case (CaseName, Expected, Actual) SELECT 'V3c', N'0', CAST((SELECT COUNT(1) FROM JobPortal.fn_VisibleJob(@AStu) WHERE JobId = @DJob) AS nvarchar(100));

-- V5: the school job and its default audience
DELETE FROM @R;
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 1, @AccountId = @AAdm, @HiringKind = 3, @HiringId = @SchoolId, @Title = N'JP11 Test School', @CategoryId = 1,
     @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'Test', @WorkplaceTypeId = 1, @Location = N'Test', @ClosingDate = @Closing, @ApplyMethod = 1, @ResumeMode = 1, @CoverLetterMode = 3;
SET @SJob = (SELECT Result FROM @R);
INSERT INTO @Case (CaseName, Expected, Actual) SELECT 'V5', CONCAT(N'4:', @SchoolId), (SELECT STRING_AGG(CONCAT(PlaceKind, N':', PlaceId), N',') FROM JobPortal.JobAudience WHERE JobId = @SJob);

-- V6: the place pickers
INSERT INTO @Case (CaseName, Expected, Actual)
SELECT 'V6a', N'1', CAST((SELECT COUNT(1) FROM JobPortal.fn_AudiencePlaceAllowed(3, @SchoolId, 4, @SchoolId)) AS nvarchar(100));
INSERT INTO @Case (CaseName, Expected, Actual)
SELECT 'V6b', N'0', CAST((SELECT COUNT(1) FROM JobPortal.PlaceSchool AS s CROSS APPLY JobPortal.fn_AudiencePlaceAllowed(3, @SchoolId, 4, s.Id) AS a WHERE s.Id <> @SchoolId) AS nvarchar(100));
INSERT INTO @Case (CaseName, Expected, Actual)
SELECT 'V6c', CAST((SELECT COUNT(1) FROM JobPortal.PlaceSchool WHERE IsDeleted = 0) AS nvarchar(100)),
       CAST((SELECT COUNT(1) FROM JobPortal.PlaceSchool AS s CROSS APPLY JobPortal.fn_AudiencePlaceAllowed(1, @DioceseId, 4, s.Id) AS a WHERE s.IsDeleted = 0) AS nvarchar(100));
EXEC JobPortal.usp_JobAudience_Manage @ActionId = 3, @AccountId = @AAdm, @PlaceKind = 4, @PageNumber = 1, @PageSize = 10;

-- V7: the school job limited to the Student group, saved through usp_JobAudience_Manage 2, published
SELECT @Version = DATEDIFF_BIG(MILLISECOND, CAST('19700101' AS datetime2(3)), ISNULL(j.UpdatedAt, j.CreatedAt)) FROM JobPortal.Job AS j WHERE j.Id = @SJob;
DECLARE @Places nvarchar(200) = CONCAT(N'[{"PlaceKind":4,"PlaceId":', @SchoolId, N'}]');
DELETE FROM @R;
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @AAdm, @Id = @SJob, @OpenToMovers = 0, @Places = @Places,
     @Groups = N'[{"GroupKind":2,"GroupId":0}]', @Version = @Version;
INSERT INTO @Case (CaseName, Expected, Actual) SELECT 'V7a', N'1', CAST((SELECT Result FROM @R) AS nvarchar(100));
DELETE FROM @R;
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 6, @AccountId = @AAdm, @Id = @SJob;
INSERT INTO @Case (CaseName, Expected, Actual) SELECT 'V7b', N'1', CAST((SELECT Result FROM @R) AS nvarchar(100));
INSERT INTO @Case (CaseName, Expected, Actual) SELECT 'V7c', N'1', CAST((SELECT COUNT(1) FROM JobPortal.fn_VisibleJob(@AStu) WHERE JobId = @SJob) AS nvarchar(100));
INSERT INTO @Case (CaseName, Expected, Actual) SELECT 'V7d', N'0', CAST((SELECT COUNT(1) FROM JobPortal.fn_VisibleJob(@AStf) WHERE JobId = @SJob) AS nvarchar(100));
INSERT INTO @Case (CaseName, Expected, Actual) SELECT 'V7e', N'0', CAST((SELECT COUNT(1) FROM JobPortal.fn_VisibleJob(@ADio) WHERE JobId = @SJob) AS nvarchar(100));
INSERT INTO @Case (CaseName, Expected, Actual) SELECT 'V7f', N'1', CAST((SELECT COUNT(1) FROM JobPortal.fn_AccountUnderAge(@AStu)) AS nvarchar(100));

-- V8: Find Jobs of the parish member
EXEC JobPortal.usp_JobSearch_Manage @ActionId = 2, @AccountId = @APar, @PageNumber = 1, @PageSize = 10;

-- V9: the diocese licence ends: the poster is a seeker again
UPDATE lic.OrganizationProduct SET ActiveEndDate = DATEADD(DAY, -2, GETUTCDATE()) WHERE OrganizationProductId = @LicId + 1;
INSERT INTO @Case (CaseName, Expected, Actual) SELECT 'V9', N'1', CAST((SELECT PortalRole FROM JobPortal.fn_AccountCurrent() WHERE AccountId = @ADio) AS nvarchar(100));

DROP TABLE #Acc;
ROLLBACK TRANSACTION;

SELECT CaseName, Expected, Actual, CASE WHEN Expected = Actual THEN 'Pass' ELSE 'FAIL' END AS Outcome FROM @Case ORDER BY Id;
SELECT (SELECT COUNT(1) FROM JobPortal.Account) AS AccountsLeft, (SELECT COUNT(1) FROM JobPortal.Job) AS JobsLeft,
       (SELECT COUNT(1) FROM lic.OrganizationProduct WHERE ProductId = @JP) AS LicencesLeft;
