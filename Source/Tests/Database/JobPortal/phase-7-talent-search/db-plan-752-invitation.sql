-- Plan check of the invitations (scripts 752 and 760: JobPortal.usp_Invitation_Manage; and usp_Notice_Manage with kind 10) on rolled-back data (rule 0.28, not waived for
-- Job Portal; PHASE.md D7-15). Cases Q5 to Q8 of .claude/phases/JobPortal/phase-7-talent-search/TEST.md. Two data sets, each in its own transaction that is
-- rolled back:
--   W, the worst case of the design: one unit (organization 997701) with 100 Open jobs (audience Everyone) and 100,000 invitations (1,000 people x 100 jobs,
--      sent over the last 300 days, a quarter Not Interested, a tenth Withdrawn), one kind-10 notice per invitation that is not withdrawn (90,000); the
--      measured person has 100 invitations and 90 notices. (The 100,000 TalentView rows of a poster are measured by db-plan-751-talent-search.sql, Q4a.)
--   R, the realistic platform the owner expects (about 10,000 records, 2026-12-07): 100 units with 10 Open jobs each and 100 invitations each (10,000
--      invitations, 10,000 notices).
-- Measured (ms), each three times (the first right after the data); the warm figure is the best of runs 2 and 3. Target (warm): every action under 100 ms.
-- Run: sqlcmd -C -I -b -i db-plan-752-invitation.sql against optionccom_parish (the result sets are printed; read the PLAN lines).

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- ===== W
BEGIN TRANSACTION;

DECLARE @Units int = 1, @JobsPerUnit int = 100, @People int = 1000, @PerUnit int = 100000;
DECLARE @Msg nvarchar(4000), @Start datetime2(7), @i int;
DECLARE @Bucket TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Name nvarchar(200), Ms int);
DECLARE @R TABLE (Result int);
DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @D int = (SELECT TOP (1) d.Id FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 ORDER BY d.Id);

-- the posters (one per unit) and the people
;WITH n AS (SELECT TOP (@Units) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k FROM sys.all_columns)
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
SELECT CONCAT(N'jp7-plan2-W-p', k, N'@example.invalid'), 3, 9977000 + k, N'Plan', CONCAT(N'Poster', k), 2, 4, 9977000 + k, CONCAT(N'JP7 Plan Unit ', k), 1, 1, @Now FROM n;
;WITH n AS (SELECT TOP (@People) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b)
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
SELECT CONCAT(N'jp7-plan2-W-s', k, N'@example.invalid'), 3, 9978000 + k, CONCAT(N'First', k), CONCAT(N'Last', k % 977), 3, 1, @D, 9979999, N'JP7 Plan Seekers', 1, 1, @Now FROM n;
SELECT ROW_NUMBER() OVER (ORDER BY a.Id) AS k, a.Id INTO #U FROM JobPortal.Account AS a WHERE a.Email LIKE N'jp7-plan2-W-p%';
SELECT ROW_NUMBER() OVER (ORDER BY a.Id) AS k, a.Id INTO #S FROM JobPortal.Account AS a WHERE a.Email LIKE N'jp7-plan2-W-s%';
CREATE UNIQUE CLUSTERED INDEX CX_U ON #U (k); CREATE UNIQUE CLUSTERED INDEX CX_S ON #S (k);
INSERT INTO JobPortal.Preference (AccountId, OpenToWork, CreatedAt) SELECT Id, 1, @Now FROM #S;
-- three more people with no invitation, invited by the measured invite (one per run)
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp7-plan2-W-x1@example.invalid', 3, 9976001, N'Fresh', N'One', 3, 1, @D, 9979999, N'JP7 Plan Seekers', 1, 1, @Now),
       (N'jp7-plan2-W-x2@example.invalid', 3, 9976002, N'Fresh', N'Two', 3, 1, @D, 9979999, N'JP7 Plan Seekers', 1, 1, @Now),
       (N'jp7-plan2-W-x3@example.invalid', 3, 9976003, N'Fresh', N'Three', 3, 1, @D, 9979999, N'JP7 Plan Seekers', 1, 1, @Now);
INSERT INTO JobPortal.Preference (AccountId, OpenToWork, CreatedAt) SELECT Id, 1, @Now FROM JobPortal.Account WHERE Email LIKE N'jp7-plan2-W-x%';

-- the jobs: @JobsPerUnit Open jobs of each unit, audience Everyone
;WITH n AS (SELECT TOP (@JobsPerUnit) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS j FROM sys.all_columns)
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ApplyMethod, ResumeMode, CoverLetterMode, Openings, CreatedBy)
SELECT 3, 9977000 + u.k, 3, 9977000 + u.k, CONCAT(N'JP7 Plan Unit ', u.k), CONCAT(N'JP7 Plan Job ', u.k, N'-', n.j), @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2,
       DATEADD(DAY, -60, @Now), 1, 2, 2, 1, u.Id
FROM #U AS u CROSS JOIN n;
SELECT ROW_NUMBER() OVER (PARTITION BY j.OwnerId ORDER BY j.Id) AS j, j.OwnerId - 9977000 AS u, j.Id INTO #J FROM JobPortal.Job AS j JOIN #U AS u ON u.Id = j.CreatedBy;
CREATE UNIQUE CLUSTERED INDEX CX_J ON #J (u, j);
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) SELECT Id, 0, 0 FROM #J;

-- the invitations: unit u invites @PerUnit (person, job) pairs, spread over 300 days; a quarter Not Interested, a tenth Withdrawn
;WITH n AS (SELECT TOP (@PerUnit) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS x FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b)
INSERT INTO JobPortal.Invitation (JobId, SeekerAccountId, UnitKind, UnitId, UnitName, InvitedBy, Message, Status, SentAt, AnsweredAt, WithdrawnAt, WithdrawnBy)
SELECT j.Id, s.Id, 3, 9977000 + u.k, CONCAT(N'JP7 Plan Unit ', u.k), u.Id, CASE WHEN n.x % 3 = 0 THEN N'Please apply.' END,
       CASE WHEN n.x % 10 = 0 THEN 3 WHEN n.x % 4 = 0 THEN 2 ELSE 1 END, DATEADD(MINUTE, -(n.x * 4 + u.k), @Now),
       CASE WHEN n.x % 10 <> 0 AND n.x % 4 = 0 THEN DATEADD(MINUTE, -(n.x * 4), @Now) END,
       CASE WHEN n.x % 10 = 0 THEN DATEADD(MINUTE, -(n.x * 4), @Now) END, CASE WHEN n.x % 10 = 0 THEN u.Id END
FROM #U AS u CROSS JOIN n
JOIN #J AS j ON j.u = u.k AND j.j = 1 + (n.x / (@PerUnit / @JobsPerUnit)) % @JobsPerUnit
JOIN #S AS s ON s.k = 1 + (n.x % (@PerUnit / @JobsPerUnit) + u.k * 7) % @People;
INSERT INTO JobPortal.Notice (AccountId, Kind, JobId, [Count], CreatedAt, ReadAt)
SELECT i.SeekerAccountId, 10, i.JobId, 1, i.SentAt, CASE WHEN i.Status <> 1 THEN i.SentAt END FROM JobPortal.Invitation AS i JOIN #U AS u ON u.Id = i.InvitedBy WHERE i.Status <> 3;
DECLARE @Poster int = (SELECT Id FROM #U WHERE k = 1), @Person int = (SELECT TOP (1) i.SeekerAccountId FROM JobPortal.Invitation AS i WHERE i.InvitedBy = (SELECT Id FROM #U WHERE k = 1) GROUP BY i.SeekerAccountId ORDER BY COUNT(1) DESC, i.SeekerAccountId);
DECLARE @Fresh int = (SELECT Id FROM #S WHERE k = @People), @OpenJob int = (SELECT Id FROM #J WHERE u = 1 AND j = 1), @Pending int, @Pending2 int;
UPDATE STATISTICS JobPortal.Invitation; UPDATE STATISTICS JobPortal.Notice; UPDATE STATISTICS JobPortal.Account; UPDATE STATISTICS JobPortal.Job;
SET @Msg = CONCAT(N'PLAN W data: units ', @Units, N', jobs ', (SELECT COUNT(1) FROM #J), N', invitations ', (SELECT COUNT(1) FROM JobPortal.Invitation AS i JOIN #U AS u ON u.Id = i.InvitedBy),
                  N', of unit 1 ', (SELECT COUNT(1) FROM JobPortal.Invitation WHERE InvitedBy = @Poster), N', notices ', (SELECT COUNT(1) FROM JobPortal.Notice AS n JOIN #S AS s ON s.Id = n.AccountId),
                  N', invitations of the measured person ', (SELECT COUNT(1) FROM JobPortal.Invitation WHERE SeekerAccountId = @Person),
                  N', notices of the person ', (SELECT COUNT(1) FROM JobPortal.Notice WHERE AccountId = @Person));
PRINT @Msg;

SET @i = 1;
WHILE @i <= 3
BEGIN
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Invitation_Manage @ActionId = 5, @AccountId = @Poster, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q5a Sent Invitations newest, page 1', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Invitation_Manage @ActionId = 5, @AccountId = @Poster, @SortBy = '2', @PageNumber = 50, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q5b Sent Invitations oldest, page 50', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Invitation_Manage @ActionId = 5, @AccountId = @Poster, @SortBy = '3', @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q5c Sent Invitations name', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Invitation_Manage @ActionId = 5, @AccountId = @Poster, @JobId = @OpenJob, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q5d Sent Invitations one job', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Invitation_Manage @ActionId = 5, @AccountId = @Poster, @Status = 1, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q5e Sent Invitations status Pending', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Invitation_Manage @ActionId = 5, @AccountId = @Poster, @Search = N'last12', @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q5f Sent Invitations name search', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Invitation_Manage @ActionId = 4, @AccountId = @Poster, @SeekerId = @Person, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q6a invite form', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Invitation_Manage @ActionId = 6, @AccountId = @Person, @PendingOnly = 0, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q7a My Invitations (all)', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Invitation_Manage @ActionId = 6, @AccountId = @Person, @PendingOnly = 1, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q7b My Invitations (Pending)', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Notice_Manage @ActionId = 4, @AccountId = @Person, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q8a notice list with kind 10', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Notice_Manage @ActionId = 3, @AccountId = @Person;
    INSERT INTO @Bucket VALUES (N'Q8b notice badge', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    -- the invite (a new person and job each run, so it is a real insert with every check and count) and a withdraw of it
    SET @Fresh = (SELECT Id FROM JobPortal.Account WHERE Email = CONCAT(N'jp7-plan2-W-x', @i, N'@example.invalid'));
    DELETE FROM @R;
    SET @Start = SYSDATETIME(); INSERT INTO @R EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @Poster, @SeekerId = @Fresh, @JobId = @OpenJob, @PerPosterMax = 1000000, @PerUnitMax = 1000000;
    INSERT INTO @Bucket VALUES (N'Q6b invite', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Pending = (SELECT MAX(Result) FROM @R);
    DELETE FROM @R;
    SET @Start = SYSDATETIME(); INSERT INTO @R EXEC JobPortal.usp_Invitation_Manage @ActionId = 3, @AccountId = @Poster, @Id = @Pending;
    INSERT INTO @Bucket VALUES (N'Q6c withdraw', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Pending2 = (SELECT TOP (1) i.Id FROM JobPortal.Invitation AS i WHERE i.SeekerAccountId = @Person AND i.Status = 1 ORDER BY i.Id);
    DELETE FROM @R;
    SET @Start = SYSDATETIME(); INSERT INTO @R EXEC JobPortal.usp_Invitation_Manage @ActionId = 2, @AccountId = @Person, @Id = @Pending2, @BlockEmployer = 0;
    INSERT INTO @Bucket VALUES (N'Q7c Not Interested', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @i += 1;
END
SET @Msg = CONCAT(N'PLAN W check: the three invites answered ids: ', (SELECT COUNT(1) FROM JobPortal.Invitation AS i JOIN JobPortal.Account AS a ON a.Id = i.SeekerAccountId WHERE a.Email LIKE N'jp7-plan2-W-x%' AND i.Status = 3), N' of 3 (each withdrawn)');
PRINT @Msg;

PRINT N'PLAN ===== W timings (ms): first run, then runs 2 and 3';
DECLARE @Line nvarchar(400);
DECLARE c CURSOR LOCAL FAST_FORWARD FOR
    SELECT CONCAT(N'PLAN W ', Name, N': ', STRING_AGG(CONCAT(Ms, N''), N' / ') WITHIN GROUP (ORDER BY Seq)) FROM @Bucket GROUP BY Name ORDER BY MIN(Seq);
OPEN c; FETCH NEXT FROM c INTO @Line;
WHILE @@FETCH_STATUS = 0 BEGIN PRINT @Line; FETCH NEXT FROM c INTO @Line; END
CLOSE c; DEALLOCATE c;

ROLLBACK TRANSACTION;
GO

-- ===== R
BEGIN TRANSACTION;

DECLARE @Units int = 100, @JobsPerUnit int = 10, @People int = 1000, @PerUnit int = 100;
DECLARE @Msg nvarchar(4000), @Start datetime2(7), @i int;
DECLARE @Bucket TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Name nvarchar(200), Ms int);
DECLARE @R TABLE (Result int);
DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @D int = (SELECT TOP (1) d.Id FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 ORDER BY d.Id);

-- the posters (one per unit) and the people
;WITH n AS (SELECT TOP (@Units) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k FROM sys.all_columns)
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
SELECT CONCAT(N'jp7-plan2-R-p', k, N'@example.invalid'), 3, 9977000 + k, N'Plan', CONCAT(N'Poster', k), 2, 4, 9977000 + k, CONCAT(N'JP7 Plan Unit ', k), 1, 1, @Now FROM n;
;WITH n AS (SELECT TOP (@People) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b)
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
SELECT CONCAT(N'jp7-plan2-R-s', k, N'@example.invalid'), 3, 9978000 + k, CONCAT(N'First', k), CONCAT(N'Last', k % 977), 3, 1, @D, 9979999, N'JP7 Plan Seekers', 1, 1, @Now FROM n;
SELECT ROW_NUMBER() OVER (ORDER BY a.Id) AS k, a.Id INTO #U FROM JobPortal.Account AS a WHERE a.Email LIKE N'jp7-plan2-R-p%';
SELECT ROW_NUMBER() OVER (ORDER BY a.Id) AS k, a.Id INTO #S FROM JobPortal.Account AS a WHERE a.Email LIKE N'jp7-plan2-R-s%';
CREATE UNIQUE CLUSTERED INDEX CX_U ON #U (k); CREATE UNIQUE CLUSTERED INDEX CX_S ON #S (k);
INSERT INTO JobPortal.Preference (AccountId, OpenToWork, CreatedAt) SELECT Id, 1, @Now FROM #S;
-- three more people with no invitation, invited by the measured invite (one per run)
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp7-plan2-R-x1@example.invalid', 3, 9976001, N'Fresh', N'One', 3, 1, @D, 9979999, N'JP7 Plan Seekers', 1, 1, @Now),
       (N'jp7-plan2-R-x2@example.invalid', 3, 9976002, N'Fresh', N'Two', 3, 1, @D, 9979999, N'JP7 Plan Seekers', 1, 1, @Now),
       (N'jp7-plan2-R-x3@example.invalid', 3, 9976003, N'Fresh', N'Three', 3, 1, @D, 9979999, N'JP7 Plan Seekers', 1, 1, @Now);
INSERT INTO JobPortal.Preference (AccountId, OpenToWork, CreatedAt) SELECT Id, 1, @Now FROM JobPortal.Account WHERE Email LIKE N'jp7-plan2-R-x%';

-- the jobs: @JobsPerUnit Open jobs of each unit, audience Everyone
;WITH n AS (SELECT TOP (@JobsPerUnit) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS j FROM sys.all_columns)
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ApplyMethod, ResumeMode, CoverLetterMode, Openings, CreatedBy)
SELECT 3, 9977000 + u.k, 3, 9977000 + u.k, CONCAT(N'JP7 Plan Unit ', u.k), CONCAT(N'JP7 Plan Job ', u.k, N'-', n.j), @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2,
       DATEADD(DAY, -60, @Now), 1, 2, 2, 1, u.Id
FROM #U AS u CROSS JOIN n;
SELECT ROW_NUMBER() OVER (PARTITION BY j.OwnerId ORDER BY j.Id) AS j, j.OwnerId - 9977000 AS u, j.Id INTO #J FROM JobPortal.Job AS j JOIN #U AS u ON u.Id = j.CreatedBy;
CREATE UNIQUE CLUSTERED INDEX CX_J ON #J (u, j);
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) SELECT Id, 0, 0 FROM #J;

-- the invitations: unit u invites @PerUnit (person, job) pairs, spread over 300 days; a quarter Not Interested, a tenth Withdrawn
;WITH n AS (SELECT TOP (@PerUnit) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS x FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b)
INSERT INTO JobPortal.Invitation (JobId, SeekerAccountId, UnitKind, UnitId, UnitName, InvitedBy, Message, Status, SentAt, AnsweredAt, WithdrawnAt, WithdrawnBy)
SELECT j.Id, s.Id, 3, 9977000 + u.k, CONCAT(N'JP7 Plan Unit ', u.k), u.Id, CASE WHEN n.x % 3 = 0 THEN N'Please apply.' END,
       CASE WHEN n.x % 10 = 0 THEN 3 WHEN n.x % 4 = 0 THEN 2 ELSE 1 END, DATEADD(MINUTE, -(n.x * 4 + u.k), @Now),
       CASE WHEN n.x % 10 <> 0 AND n.x % 4 = 0 THEN DATEADD(MINUTE, -(n.x * 4), @Now) END,
       CASE WHEN n.x % 10 = 0 THEN DATEADD(MINUTE, -(n.x * 4), @Now) END, CASE WHEN n.x % 10 = 0 THEN u.Id END
FROM #U AS u CROSS JOIN n
JOIN #J AS j ON j.u = u.k AND j.j = 1 + (n.x / (@PerUnit / @JobsPerUnit)) % @JobsPerUnit
JOIN #S AS s ON s.k = 1 + (n.x % (@PerUnit / @JobsPerUnit) + u.k * 7) % @People;
INSERT INTO JobPortal.Notice (AccountId, Kind, JobId, [Count], CreatedAt, ReadAt)
SELECT i.SeekerAccountId, 10, i.JobId, 1, i.SentAt, CASE WHEN i.Status <> 1 THEN i.SentAt END FROM JobPortal.Invitation AS i JOIN #U AS u ON u.Id = i.InvitedBy WHERE i.Status <> 3;
DECLARE @Poster int = (SELECT Id FROM #U WHERE k = 1), @Person int = (SELECT TOP (1) i.SeekerAccountId FROM JobPortal.Invitation AS i WHERE i.InvitedBy = (SELECT Id FROM #U WHERE k = 1) GROUP BY i.SeekerAccountId ORDER BY COUNT(1) DESC, i.SeekerAccountId);
DECLARE @Fresh int = (SELECT Id FROM #S WHERE k = @People), @OpenJob int = (SELECT Id FROM #J WHERE u = 1 AND j = 1), @Pending int, @Pending2 int;
UPDATE STATISTICS JobPortal.Invitation; UPDATE STATISTICS JobPortal.Notice; UPDATE STATISTICS JobPortal.Account; UPDATE STATISTICS JobPortal.Job;
SET @Msg = CONCAT(N'PLAN R data: units ', @Units, N', jobs ', (SELECT COUNT(1) FROM #J), N', invitations ', (SELECT COUNT(1) FROM JobPortal.Invitation AS i JOIN #U AS u ON u.Id = i.InvitedBy),
                  N', of unit 1 ', (SELECT COUNT(1) FROM JobPortal.Invitation WHERE InvitedBy = @Poster), N', notices ', (SELECT COUNT(1) FROM JobPortal.Notice AS n JOIN #S AS s ON s.Id = n.AccountId),
                  N', invitations of the measured person ', (SELECT COUNT(1) FROM JobPortal.Invitation WHERE SeekerAccountId = @Person),
                  N', notices of the person ', (SELECT COUNT(1) FROM JobPortal.Notice WHERE AccountId = @Person));
PRINT @Msg;

SET @i = 1;
WHILE @i <= 3
BEGIN
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Invitation_Manage @ActionId = 5, @AccountId = @Poster, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q5a Sent Invitations newest, page 1', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Invitation_Manage @ActionId = 5, @AccountId = @Poster, @SortBy = '2', @PageNumber = 50, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q5b Sent Invitations oldest, page 50', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Invitation_Manage @ActionId = 5, @AccountId = @Poster, @SortBy = '3', @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q5c Sent Invitations name', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Invitation_Manage @ActionId = 5, @AccountId = @Poster, @JobId = @OpenJob, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q5d Sent Invitations one job', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Invitation_Manage @ActionId = 5, @AccountId = @Poster, @Status = 1, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q5e Sent Invitations status Pending', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Invitation_Manage @ActionId = 5, @AccountId = @Poster, @Search = N'last12', @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q5f Sent Invitations name search', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Invitation_Manage @ActionId = 4, @AccountId = @Poster, @SeekerId = @Person, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q6a invite form', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Invitation_Manage @ActionId = 6, @AccountId = @Person, @PendingOnly = 0, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q7a My Invitations (all)', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Invitation_Manage @ActionId = 6, @AccountId = @Person, @PendingOnly = 1, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q7b My Invitations (Pending)', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Notice_Manage @ActionId = 4, @AccountId = @Person, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q8a notice list with kind 10', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Notice_Manage @ActionId = 3, @AccountId = @Person;
    INSERT INTO @Bucket VALUES (N'Q8b notice badge', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    -- the invite (a new person and job each run, so it is a real insert with every check and count) and a withdraw of it
    SET @Fresh = (SELECT Id FROM JobPortal.Account WHERE Email = CONCAT(N'jp7-plan2-R-x', @i, N'@example.invalid'));
    DELETE FROM @R;
    SET @Start = SYSDATETIME(); INSERT INTO @R EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @Poster, @SeekerId = @Fresh, @JobId = @OpenJob, @PerPosterMax = 1000000, @PerUnitMax = 1000000;
    INSERT INTO @Bucket VALUES (N'Q6b invite', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Pending = (SELECT MAX(Result) FROM @R);
    DELETE FROM @R;
    SET @Start = SYSDATETIME(); INSERT INTO @R EXEC JobPortal.usp_Invitation_Manage @ActionId = 3, @AccountId = @Poster, @Id = @Pending;
    INSERT INTO @Bucket VALUES (N'Q6c withdraw', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Pending2 = (SELECT TOP (1) i.Id FROM JobPortal.Invitation AS i WHERE i.SeekerAccountId = @Person AND i.Status = 1 ORDER BY i.Id);
    DELETE FROM @R;
    SET @Start = SYSDATETIME(); INSERT INTO @R EXEC JobPortal.usp_Invitation_Manage @ActionId = 2, @AccountId = @Person, @Id = @Pending2, @BlockEmployer = 0;
    INSERT INTO @Bucket VALUES (N'Q7c Not Interested', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @i += 1;
END
SET @Msg = CONCAT(N'PLAN R check: the three invites answered ids: ', (SELECT COUNT(1) FROM JobPortal.Invitation AS i JOIN JobPortal.Account AS a ON a.Id = i.SeekerAccountId WHERE a.Email LIKE N'jp7-plan2-R-x%' AND i.Status = 3), N' of 3 (each withdrawn)');
PRINT @Msg;

PRINT N'PLAN ===== R timings (ms): first run, then runs 2 and 3';
DECLARE @Line nvarchar(400);
DECLARE c CURSOR LOCAL FAST_FORWARD FOR
    SELECT CONCAT(N'PLAN R ', Name, N': ', STRING_AGG(CONCAT(Ms, N''), N' / ') WITHIN GROUP (ORDER BY Seq)) FROM @Bucket GROUP BY Name ORDER BY MIN(Seq);
OPEN c; FETCH NEXT FROM c INTO @Line;
WHILE @@FETCH_STATUS = 0 BEGIN PRINT @Line; FETCH NEXT FROM c INTO @Line; END
CLOSE c; DEALLOCATE c;

ROLLBACK TRANSACTION;
GO
