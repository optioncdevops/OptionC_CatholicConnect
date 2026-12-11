-- Plan check of the JP5 lists (scripts 719 to 723) on rolled-back volume (the 100,000-row check of rule 0.28; not waived for Job Portal). Cases P1 to P8 of
-- .claude/phases/JobPortal/phase-5-hiring/TEST.md.
--   Accounts: two Organization Posters of one unit (990581) and 100,000 Job Seekers.
--   Applications: 100,000 to one job (JBig; status by i % 10: 0 Withdrawn, 1 Shortlisted, 2 Selected, 3 Not Selected, else Applied; every 7th not qualified,
--   every 3rd viewed) and 100,000 spread over 1,000 other jobs of the same unit (100 each).
--   Messages: 100,000 on 1,000 applications of JBig (100 each, half from the poster, half from the applicant; all older than the rate window except the last
--   one of each thread). Notices: 100,000 of the poster (1,000 unread). Interviews: one Proposed on each of the first 1,000 Shortlisted applications.
--   Measured, each run twice (the warm run is reported): the applicants list (usp_Applicant_Manage 5) of JBig with every sort, the search, the filters and a deep
--   page, and of a small job; the counts (3); the detail (4); the thread (usp_ApplicationMessage_Manage 2) and a send (1) with the poster's 50,000 older messages;
--   the notices (usp_Notice_Manage 4), the badge (3); My Applications (usp_Application_Manage 5); an apply to JBig with the coalesced notices
--   (usp_Application_Manage 1); since 725 / 726 also a status change with the coalesced kind-3 notice (P8, usp_Applicant_Manage 2). SET STATISTICS IO prints the logical reads per table in the warm run.
-- Everything runs inside one transaction that is rolled back. Run: sqlcmd -C -I -b -i db-plan-719-applicants.sql against optionccom_parish.

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date), @Msg nvarchar(4000), @Start datetime2(7), @Run int;
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @Bucket TABLE (Name nvarchar(100), Ms int, Run int);
DECLARE @R TABLE (Result int);

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp5-plan-pa@example.invalid', 3, 990591, N'Plan', N'Poster', 3, 4, 990581, N'Plan Org', 1, 1, @Now),
       (N'jp5-plan-pa2@example.invalid', 3, 990592, N'Plan', N'Colleague', 3, 4, 990581, N'Plan Org', 1, 1, @Now);
;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b)
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
SELECT CONCAT(N'jp5-plan-s', i, N'@example.invalid'), 3, 9100000 + i, N'Plan', CONCAT(N'S', i), 3, 1, 990583, N'Plan Seekers', CASE WHEN i % 20 = 0 THEN 0 ELSE 1 END, 1, @Now FROM n;
DECLARE @PA int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-plan-pa@example.invalid');
SELECT a.Id, CAST(a.SourceId - 9100000 AS int) AS n INTO #S FROM JobPortal.Account AS a WHERE a.SourceKind = 3 AND a.SourceId BETWEEN 9100001 AND 9200000;
CREATE UNIQUE CLUSTERED INDEX CX_S ON #S (n);

INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ApplyMethod, ResumeMode, CoverLetterMode, Openings, CreatedBy)
VALUES (3, 990581, 3, 990581, N'Plan Org', N'JP5 Plan Big', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(DAY, -1, @Now), 1, 2, 2, 5, @PA);
DECLARE @JBig int = SCOPE_IDENTITY();
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) VALUES (@JBig, 0, 0);
;WITH n AS (SELECT TOP (1000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_columns)
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ApplyMethod, ResumeMode, CoverLetterMode, Openings, CreatedBy)
SELECT 3, 990581, 3, 990581, N'Plan Org', CONCAT(N'JP5 Plan ', i), @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(DAY, -1, @Now), 1, 2, 2, 1, @PA FROM n;
SELECT j.Id, ROW_NUMBER() OVER (ORDER BY j.Id) - 1 AS n INTO #J FROM JobPortal.Job AS j WHERE j.OwnerKind = 3 AND j.OwnerId = 990581 AND j.Id <> @JBig;
CREATE UNIQUE CLUSTERED INDEX CX_J ON #J (n);
DECLARE @JSmall int = (SELECT Id FROM #J WHERE n = 500);

INSERT INTO JobPortal.Application (JobId, AccountId, Status, CoverLetter, IsNotQualified, ProfileSnapshot, AppliedAt, FirstViewedAt, StatusChangedAt)
SELECT @JBig, s.Id, CASE s.n % 10 WHEN 0 THEN 5 WHEN 1 THEN 2 WHEN 2 THEN 3 WHEN 3 THEN 4 ELSE 1 END, N'Cover', CASE WHEN s.n % 7 = 0 THEN 1 ELSE 0 END,
       CONCAT(N'{"FirstName":"Plan","LastName":"S', s.n, N'","Headline":"Headline ', s.n, N'"}'), DATEADD(SECOND, -s.n, @Now),
       CASE WHEN s.n % 3 = 0 THEN @Now END, @Now
FROM #S AS s;
INSERT INTO JobPortal.Application (JobId, AccountId, Status, CoverLetter, IsNotQualified, ProfileSnapshot, AppliedAt, FirstViewedAt, StatusChangedAt)
SELECT j.Id, s.Id, 1, NULL, 0, CONCAT(N'{"FirstName":"Plan","LastName":"S', s.n, N'"}'), DATEADD(SECOND, -(j.n * 100 + s.n), @Now), NULL, @Now
FROM #J AS j
JOIN #S AS s ON s.n BETWEEN 1 AND 100;
INSERT INTO JobPortal.ApplicationHistory (ApplicationId, Status, ChangedAt, ChangedBy)
SELECT a.Id, 1, a.AppliedAt, a.AccountId FROM JobPortal.Application AS a WHERE a.JobId = @JBig AND a.AccountId IN (SELECT Id FROM #S WHERE n <= 1000);

SELECT TOP (1000) a.Id, a.AccountId, ROW_NUMBER() OVER (ORDER BY a.Id) AS k INTO #T
FROM JobPortal.Application AS a WHERE a.JobId = @JBig AND a.Status = 2 ORDER BY a.Id;
CREATE UNIQUE CLUSTERED INDEX CX_T ON #T (k);
;WITH n AS (SELECT TOP (100) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_columns)
INSERT INTO JobPortal.ApplicationMessage (ApplicationId, SenderSide, SenderAccountId, Body, SentAt, ReadAt)
SELECT t.Id, CASE WHEN n.i % 2 = 0 THEN 1 ELSE 2 END, CASE WHEN n.i % 2 = 0 THEN @PA ELSE t.AccountId END, CONCAT(N'Message ', n.i),
       CASE WHEN n.i = 100 THEN DATEADD(MINUTE, -5, @Now) ELSE DATEADD(MINUTE, -(1000 + t.k * 100 + n.i), @Now) END, CASE WHEN n.i < 99 THEN @Now END
FROM #T AS t CROSS JOIN n;
INSERT INTO JobPortal.Interview (ApplicationId, Status, StartsAt, TimeZoneId, DurationMinutes, Mode, Location, ProposedBy, ProposedAt)
SELECT t.Id, 1, DATEADD(DAY, 2 + t.k % 30, @Now), 'UTC', 30, 3, N'Call', @PA, @Now FROM #T AS t;
;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b)
INSERT INTO JobPortal.Notice (AccountId, Kind, JobId, ApplicationId, [Count], CreatedAt, ReadAt)
SELECT @PA, CASE WHEN i % 2 = 0 THEN 4 ELSE 2 END, @JBig, (SELECT Id FROM #T WHERE k = 1 + i % 1000), 1, DATEADD(SECOND, -i, @Now), CASE WHEN i > 1000 THEN @Now END FROM n;

UPDATE STATISTICS JobPortal.Account;
UPDATE STATISTICS JobPortal.Application;
UPDATE STATISTICS JobPortal.ApplicationMessage;
UPDATE STATISTICS JobPortal.Interview;
UPDATE STATISTICS JobPortal.Notice;

DECLARE @App int = (SELECT Id FROM #T WHERE k = 10), @Seeker int = (SELECT Id FROM #S WHERE n = 100001 - 1);
SET @Msg = CONCAT(N'Rows: applications ', (SELECT COUNT(1) FROM JobPortal.Application WHERE JobId IN (SELECT Id FROM #J) OR JobId = @JBig), N', messages ',
                  (SELECT COUNT(1) FROM JobPortal.ApplicationMessage WHERE ApplicationId IN (SELECT Id FROM #T)), N', notices ', (SELECT COUNT(1) FROM JobPortal.Notice WHERE AccountId = @PA),
                  N', accounts ', (SELECT COUNT(1) FROM #S));
PRINT @Msg;

-- a seeker with no application yet, for the apply (P7)
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp5-plan-new1@example.invalid', 3, 990593, N'Plan', N'New1', 3, 1, 990583, N'Plan Seekers', 1, 1, @Now),
       (N'jp5-plan-new2@example.invalid', 3, 990594, N'Plan', N'New2', 3, 1, 990583, N'Plan Seekers', 1, 1, @Now);

SET @Run = 1;
WHILE @Run <= 2
BEGIN
    PRINT CONCAT(N'===== run ', @Run, CASE WHEN @Run = 1 THEN N' (cold)' ELSE N' (warm, reported)' END);
    IF @Run = 2 SET STATISTICS IO ON;

    PRINT N'--- P1a applicants of JBig, default (active, sort 1, page 1 of 20)';
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_Applicant_Manage @ActionId = 5, @AccountId = @PA, @JobId = @JBig, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'P1a list sort 1', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), @Run);

    PRINT N'--- P1b sort 2 (oldest)';
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_Applicant_Manage @ActionId = 5, @AccountId = @PA, @JobId = @JBig, @SortBy = N'2', @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'P1b list sort 2', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), @Run);

    PRINT N'--- P1c sort 3 (name)';
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_Applicant_Manage @ActionId = 5, @AccountId = @PA, @JobId = @JBig, @SortBy = N'3', @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'P1c list sort 3', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), @Run);

    PRINT N'--- P1d sort 4 (status)';
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_Applicant_Manage @ActionId = 5, @AccountId = @PA, @JobId = @JBig, @SortBy = N'4', @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'P1d list sort 4', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), @Run);

    PRINT N'--- P1e search "S4242"';
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_Applicant_Manage @ActionId = 5, @AccountId = @PA, @JobId = @JBig, @Search = N'S4242', @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'P1e list search', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), @Run);

    PRINT N'--- P1f status 2, not qualified, not viewed';
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_Applicant_Manage @ActionId = 5, @AccountId = @PA, @JobId = @JBig, @Status = 2, @NotQualified = 1, @NotViewed = 1, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'P1f list filters', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), @Run);

    PRINT N'--- P1g withdrawn, sort 3, page 100 of 20';
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_Applicant_Manage @ActionId = 5, @AccountId = @PA, @JobId = @JBig, @Status = 5, @SortBy = N'3', @PageNumber = 100, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'P1g list withdrawn deep page', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), @Run);

    PRINT N'--- P1h a job of 100 applications, sort 1';
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_Applicant_Manage @ActionId = 5, @AccountId = @PA, @JobId = @JSmall, @PageNumber = 1, @PageSize = 50;
    INSERT INTO @Bucket VALUES (N'P1h list small job', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), @Run);

    PRINT N'--- P2 counts of JBig';
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_Applicant_Manage @ActionId = 3, @AccountId = @PA, @JobId = @JBig;
    INSERT INTO @Bucket VALUES (N'P2 counts', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), @Run);

    PRINT N'--- P3 one applicant';
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_Applicant_Manage @ActionId = 4, @AccountId = @PA, @Id = @App;
    INSERT INTO @Bucket VALUES (N'P3 detail', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), @Run);

    PRINT N'--- P4a the thread (poster, page 1 of 20)';
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 2, @AccountId = @PA, @Id = @App, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'P4a thread', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), @Run);

    PRINT N'--- P4b a send of the poster (50,000 older messages of the account)';
    SET @Start = SYSDATETIME();
    INSERT INTO @R EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 1, @AccountId = @PA, @Id = @App, @Body = N'Plan message';
    INSERT INTO @Bucket VALUES (N'P4b send', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), @Run);

    PRINT N'--- P5a the notices of the poster (100,000; page 1 of 20)';
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_Notice_Manage @ActionId = 4, @AccountId = @PA, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'P5a notices', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), @Run);

    PRINT N'--- P5b unread only';
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_Notice_Manage @ActionId = 4, @AccountId = @PA, @UnreadOnly = 1, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'P5b notices unread', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), @Run);

    PRINT N'--- P5c the badge';
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_Notice_Manage @ActionId = 3, @AccountId = @PA;
    INSERT INTO @Bucket VALUES (N'P5c badge', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), @Run);

    PRINT N'--- P6 My Applications of a seeker';
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_Application_Manage @ActionId = 5, @AccountId = @Seeker, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'P6 My Applications', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), @Run);

    PRINT N'--- P7 an apply to JBig (the coalesced notices of the unit)';
    DECLARE @New int = (SELECT Id FROM JobPortal.Account WHERE Email = CONCAT(N'jp5-plan-new', @Run, N'@example.invalid'));
    SET @Start = SYSDATETIME();
    EXEC JobPortal.usp_Application_Manage @ActionId = 1, @AccountId = @New, @JobId = @JBig, @CoverLetter = N'Plan';
    INSERT INTO @Bucket VALUES (N'P7 apply', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), @Run);

    PRINT N'--- P8 a status change of the poster (725: the seeker''s kind-3 notice coalesced while unread)';
    DECLARE @Cur tinyint = (SELECT Status FROM JobPortal.Application WHERE Id = @App);
    DECLARE @To tinyint = CASE @Cur WHEN 1 THEN 2 WHEN 2 THEN 4 ELSE 2 END;
    SET @Start = SYSDATETIME();
    INSERT INTO @R EXEC JobPortal.usp_Applicant_Manage @ActionId = 2, @AccountId = @PA, @Id = @App, @ExpectedStatus = @Cur, @Status = @To;
    INSERT INTO @Bucket VALUES (N'P8 status change', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), @Run);

    SET STATISTICS IO OFF;
    SET @Run += 1;
END

SELECT b1.Name, b1.Ms AS ColdMs, b2.Ms AS WarmMs FROM @Bucket AS b1 JOIN @Bucket AS b2 ON b2.Name = b1.Name AND b2.Run = 2 WHERE b1.Run = 1 ORDER BY b1.Name;
ROLLBACK TRANSACTION;
