-- Plan check of the JP8 group rule (scripts 770 to 775; rule 0.28, the 100,000-row gate of PHASE.md D8-14, not waived for Job Portal). Cases Q1 to Q8 of
-- .claude/phases/JobPortal/phase-8-groups/TEST.md, in three scenarios, each built and rolled back in its own transaction:
--   R    realistic: 10,000 jobs, 10 % of them limited to 1 to 5 groups
--   W10  100,000 jobs, 10 % limited
--   W50  100,000 jobs, 50 % limited (the worst case: reported)
-- Every scenario: jobs of a Diocese Poster shaped as db-plan-709-find-jobs.sql (states by i % 10: 0-5 Open, 6 Scheduled, 7 Closed, 8 Draft, 9 past closing;
-- audiences by (i / 10) % 100: 0 Everyone, 1-3 the seekers' diocese, vicariate and parish, 4-39 other dioceses, 40-59 other vicariates, 60-99 other parishes);
-- the group rows of a limited job are 1 to 5 of: Clergy, Religious, Staff, one of 1,000 ministry bodies, one of 500 congregations; 100,000 users (sign-in rows)
-- of whom 100,000 Diocese.MinistryMember rows (10 ministries each for 10,000 of them) and 100,000 dbo.CongregationMember rows (one each); three seekers of the
-- home parish in 0 (a Seminarian), 1 (a Pastor) and 10 groups (a Staff member of 9 ministries); 200 seekers (sign-in users, members of groups) with one alert
-- each for the alert batch.
-- Measured cold and warm (warm reported): Q1 fn_VisibleJob page of 20 by PublishAt and the count per seeker; Q2 Find Jobs no filter, search, page 500, the job
-- page, Saved Jobs; Q3 Jobs for You; Q4 one alert batch of 200; Q5 the invite form and an invite; Q6 the group picker (ministry bodies no filter, by diocese,
-- a search; congregations a search), the audience get and save; Q7 fn_AccountGroup of the 10-group seeker (average of 100 calls); Q8 = the W50 rows.
-- Run: sqlcmd -C -I -b -i db-plan-770-groups.sql against optionccom_parish (several minutes; everything is rolled back).

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Scenario TABLE (Seq int PRIMARY KEY, Code nvarchar(10), Jobs int, Pct int);
INSERT INTO @Scenario VALUES (1, N'R', 10000, 10), (2, N'W10', 100000, 10), (3, N'W50', 100000, 50);
DECLARE @Result TABLE (Scenario nvarchar(10), Name nvarchar(80), Run int, Ms int);
DECLARE @Seq int = 1, @Code nvarchar(10), @Jobs int, @Pct int;

WHILE @Seq <= 3
BEGIN
    SELECT @Code = Code, @Jobs = Jobs, @Pct = Pct FROM @Scenario WHERE Seq = @Seq;
    BEGIN TRANSACTION;

    DECLARE @D int, @V int, @P int, @Msg nvarchar(4000), @Start datetime2(7), @Run int, @k int, @Dummy int;
    DECLARE @MgmtRole int = (SELECT TOP (1) Id FROM dbo.ManagementRole ORDER BY Id);
    DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
    DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
    SELECT TOP (1) @D = p.DioceseId, @V = p.VicariateId, @P = p.Id
    FROM dbo.Parish AS p JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId AND v.IsDeleted = 0 JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
    WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL ORDER BY p.Id;
    UPDATE JobPortal.JobLease SET Holder = NULL, LeaseUntil = '2000-01-01', AcquiredAt = NULL WHERE Name = 'JobPortalWorker';
    UPDATE JobPortal.JobAlert SET NextRunAt = DATEADD(YEAR, 1, @Now) WHERE NextRunAt <= DATEADD(DAY, 30, @Now);

    CREATE TABLE #D (n int IDENTITY(0, 1) PRIMARY KEY, Id int NOT NULL);
    CREATE TABLE #V (n int IDENTITY(0, 1) PRIMARY KEY, Id int NOT NULL);
    CREATE TABLE #P (n int IDENTITY(0, 1) PRIMARY KEY, Id int NOT NULL);
    INSERT INTO #D (Id) SELECT Id FROM dbo.Diocese WHERE IsDeleted = 0 AND Id <> @D ORDER BY Id;
    INSERT INTO #V (Id) SELECT v.Id FROM dbo.Vicariate AS v JOIN dbo.Diocese AS d ON d.Id = v.DioceseId AND d.IsDeleted = 0 WHERE v.IsDeleted = 0 AND v.Id <> @V ORDER BY v.Id;
    INSERT INTO #P (Id) SELECT TOP (5000) Id FROM dbo.Parish WHERE IsDeleted = 0 AND MainParishId IS NULL AND Id <> @P ORDER BY Id;
    DECLARE @Dn int = (SELECT COUNT(1) FROM #D), @Vn int = (SELECT COUNT(1) FROM #V), @Pn int = (SELECT COUNT(1) FROM #P);

    -- 100,000 users of the home parish (u 1 to 100,000); u 1 to 3 are the seekers S0 (Seminarian), S1 (Pastor), S10 (Staff), u 4 to 203 the alert seekers
    ;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS u FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b)
    INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId)
    SELECT @D, @P, CONCAT('jp8-plan-u', u, '@example.invalid'), 0x00, N'Plan', CONCAT(N'U', u),
           CASE WHEN u = 1 THEN 35 WHEN u = 2 THEN 6 WHEN u = 3 THEN 7 ELSE CASE u % 5 WHEN 0 THEN 6 WHEN 1 THEN 7 WHEN 2 THEN 9 ELSE 35 END END
    FROM n;
    SELECT u.Id AS UserId, CAST(SUBSTRING(u.Email, 11, CHARINDEX('@', u.Email) - 11) AS int) AS u INTO #U FROM dbo.UserDetails AS u WHERE u.Email LIKE 'jp8-plan-u%@example.invalid';
    CREATE UNIQUE CLUSTERED INDEX CX_U ON #U (u);
    INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, VicariateId, ParishId, IsAdult, IsActive, LastSignInAt)
    SELECT ud.Email, 1, ud.Id, ud.FirstName, ud.LastName, ud.PrimaryRoleId, 1, @D, @V, @P, 1, 1, @Now FROM #U AS x JOIN dbo.UserDetails AS ud ON ud.Id = x.UserId WHERE x.u <= 203;
    INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@D, NULL, 'jp8-plan-poster@example.invalid', 0x00, N'Plan', N'Poster', 1);
    INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, IsAdult, IsActive, LastSignInAt)
    SELECT Email, 1, Id, FirstName, LastName, 1, 2, @D, 1, 1, @Now FROM dbo.UserDetails WHERE Email = 'jp8-plan-poster@example.invalid';
    DECLARE @Poster int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp8-plan-poster@example.invalid');
    DECLARE @S0 int = (SELECT a.Id FROM JobPortal.Account AS a JOIN #U ON #U.UserId = a.SourceId AND a.SourceKind = 1 WHERE #U.u = 1),
            @S1 int = (SELECT a.Id FROM JobPortal.Account AS a JOIN #U ON #U.UserId = a.SourceId AND a.SourceKind = 1 WHERE #U.u = 2),
            @S10 int = (SELECT a.Id FROM JobPortal.Account AS a JOIN #U ON #U.UserId = a.SourceId AND a.SourceKind = 1 WHERE #U.u = 3);

    -- 1,000 ministry bodies (half in the home diocese) and 500 congregations present in the home diocese
    ;WITH n AS (SELECT TOP (1000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS m FROM sys.all_columns)
    INSERT INTO Diocese.Ministry (DioceseId, Kind, Name, EstablishedOn, IsActive, IsDeleted)
    SELECT CASE WHEN m % 2 = 0 THEN @D ELSE (SELECT Id FROM #D WHERE n = m % @Dn) END, CAST(1 + m % 4 AS tinyint), CONCAT(N'JP8 Plan Ministry ', m), '2020-01-01', 1, 0 FROM n;
    SELECT mi.Id, CAST(SUBSTRING(mi.Name, 19, 10) AS int) AS m INTO #M FROM Diocese.Ministry AS mi WHERE mi.Name LIKE N'JP8 Plan Ministry %';
    CREATE UNIQUE CLUSTERED INDEX CX_M ON #M (m);
    ;WITH n AS (SELECT TOP (500) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS c FROM sys.all_columns)
    INSERT INTO dbo.Congregation (CongregationType, Name, Abbreviation, CanonicalRight, InstituteForm, IsActive, IsDeleted)
    SELECT 1, CONCAT(N'JP8 Plan Congregation ', c), CONCAT(N'JPP', c), 1, 1, 1, 0 FROM n;
    SELECT c.Id, CAST(SUBSTRING(c.Name, 23, 10) AS int) AS c INTO #C FROM dbo.Congregation AS c WHERE c.Name LIKE N'JP8 Plan Congregation %' AND c.IsDeleted = 0;
    CREATE UNIQUE CLUSTERED INDEX CX_C ON #C (c);
    INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, Status, IsDeleted) SELECT @D, Id, 1, 0 FROM #C;
    SELECT cp.Id, c.c INTO #CP FROM dbo.CongregationPresence AS cp JOIN #C AS c ON c.Id = cp.CongregationId;
    CREATE UNIQUE CLUSTERED INDEX CX_CP ON #CP (c);
    -- 100,000 ministry memberships: users 4 to 10,003 in 10 ministries each; S10 (u 3) in ministries 1 to 9 (with Staff: 10 groups)
    INSERT INTO Diocese.MinistryMember (MinistryId, UserId, ManagementRoleId, DateFrom, Status, IsDeleted)
    SELECT m.Id, x.UserId, @MgmtRole, '2024-01-01', 1, 0 FROM #U AS x CROSS JOIN (VALUES (0), (1), (2), (3), (4), (5), (6), (7), (8), (9)) AS t (k)
    JOIN #M AS m ON m.m = 1 + (x.u * 7 + t.k * 97) % 1000 WHERE x.u BETWEEN 4 AND 10003;
    INSERT INTO Diocese.MinistryMember (MinistryId, UserId, ManagementRoleId, DateFrom, Status, IsDeleted)
    SELECT m.Id, x.UserId, @MgmtRole, '2024-01-01', 1, 0 FROM #U AS x JOIN #M AS m ON m.m BETWEEN 1 AND 9 WHERE x.u = 3;
    -- 100,000 congregation memberships: every user but the three seekers in one congregation
    INSERT INTO dbo.CongregationMember (PresenceId, UserId, MemberStatus, IsDeleted)
    SELECT cp.Id, x.UserId, 1, 0 FROM #U AS x JOIN #CP AS cp ON cp.c = 1 + x.u % 500 WHERE x.u > 3;

    -- the jobs
    ;WITH n AS (SELECT TOP (@Jobs) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b)
    INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                               Status, PublishAt, CreatedBy)
    SELECT 1, @D, 1, @D, N'Plan Diocese', CONCAT(N'JP8 Plan ', i), @Cat, 1 + i % 6, N'<p>x</p>', 1 + i % 3, N'Somewhere',
           CASE WHEN i % 10 = 9 THEN DATEADD(DAY, -5, @Today) ELSE DATEADD(DAY, 1 + i % 60, @Today) END,
           CASE WHEN i % 10 = 7 THEN 3 WHEN i % 10 = 8 THEN 1 ELSE 2 END,
           CASE WHEN i % 10 = 8 THEN NULL WHEN i % 10 = 6 THEN DATEADD(DAY, 3, @Now) ELSE DATEADD(MINUTE, -i, @Now) END, @Poster
    FROM n;
    SELECT j.Id, CAST(SUBSTRING(j.Title, 10, 10) AS int) AS i INTO #J FROM JobPortal.Job AS j WHERE j.CreatedBy = @Poster;
    CREATE UNIQUE CLUSTERED INDEX CX_J ON #J (i);
    INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId)
    SELECT j.Id, x.PlaceKind, x.PlaceId
    FROM #J AS j
    CROSS APPLY (SELECT (j.i / 10) % 100 AS b) AS k
    CROSS APPLY (SELECT CAST(CASE WHEN k.b = 0 THEN 0 WHEN k.b = 1 OR k.b BETWEEN 4 AND 39 THEN 1 WHEN k.b = 2 OR k.b BETWEEN 40 AND 59 THEN 2 ELSE 3 END AS tinyint) AS PlaceKind,
                        CASE WHEN k.b = 0 THEN 0 WHEN k.b = 1 THEN @D WHEN k.b = 2 THEN @V WHEN k.b = 3 THEN @P
                             WHEN k.b BETWEEN 4 AND 39 THEN (SELECT Id FROM #D WHERE n = j.i % @Dn)
                             WHEN k.b BETWEEN 40 AND 59 THEN (SELECT Id FROM #V WHERE n = j.i % @Vn)
                             ELSE (SELECT Id FROM #P WHERE n = j.i % @Pn) END AS PlaceId) AS x;
    -- groups: a job is limited when (i * 37) % 100 < @Pct; 1 to 5 rows: t = 0 a role kind (1 + i % 3), 1 a ministry, 2 a congregation, 3 a ministry, 4 a role kind
    INSERT INTO JobPortal.JobAudienceGroup (JobId, GroupKind, GroupId)
    SELECT DISTINCT j.Id, g.GroupKind, g.GroupId
    FROM #J AS j
    CROSS JOIN (VALUES (0), (1), (2), (3), (4)) AS t (t)
    CROSS APPLY (SELECT CAST(CASE t.t WHEN 1 THEN 4 WHEN 3 THEN 4 WHEN 2 THEN 5 WHEN 0 THEN 1 + j.i % 3 ELSE 1 + (j.i + 1) % 3 END AS tinyint) AS GroupKind,
                        CASE t.t WHEN 1 THEN (SELECT Id FROM #M WHERE m = 1 + j.i % 1000) WHEN 3 THEN (SELECT Id FROM #M WHERE m = 1 + (j.i * 3) % 1000)
                                 WHEN 2 THEN (SELECT Id FROM #C WHERE c = 1 + j.i % 500) ELSE 0 END AS GroupId) AS g
    WHERE (j.i * 37) % 100 < @Pct AND t.t < 1 + j.i % 5;

    -- signals and saved jobs of S10 (Jobs for You, Saved Jobs), open to work for the invite form
    INSERT INTO JobPortal.Preference (AccountId, OpenToWork, CreatedAt) VALUES (@S10, 1, @Now), (@S0, 1, @Now), (@S1, 1, @Now);
    INSERT INTO JobPortal.PreferenceEmploymentType (AccountId, EmploymentTypeId) VALUES (@S10, 1), (@S10, 2);
    INSERT INTO JobPortal.PreferenceWorkplaceType (AccountId, WorkplaceTypeId) VALUES (@S10, 2);
    INSERT INTO JobPortal.SavedJob (AccountId, JobId, SavedAt) SELECT TOP (200) @S10, v.JobId, @Now FROM JobPortal.fn_VisibleJob(@S10) AS v ORDER BY v.JobId;
    -- 200 alerts (u 4 to 203), no filter, watermark one day ago
    INSERT INTO JobPortal.JobAlert (AccountId, Name, Frequency, WatermarkAt, NextRunAt, CreatedAt)
    SELECT a.Id, N'JP8 Plan', 1, DATEADD(DAY, -1, @Now), DATEADD(MINUTE, -1, @Now), DATEADD(DAY, -2, @Now)
    FROM JobPortal.Account AS a JOIN #U AS x ON x.UserId = a.SourceId AND a.SourceKind = 1 WHERE x.u BETWEEN 4 AND 203;
    UPDATE STATISTICS JobPortal.Job; UPDATE STATISTICS JobPortal.JobAudience; UPDATE STATISTICS JobPortal.JobAudienceGroup; UPDATE STATISTICS Diocese.MinistryMember;
    UPDATE STATISTICS dbo.CongregationMember; UPDATE STATISTICS JobPortal.SavedJob;

    SET @Msg = CONCAT(N'===== scenario ', @Code, N': jobs ', (SELECT COUNT(1) FROM #J), N', limited ', (SELECT COUNT(DISTINCT g.JobId) FROM JobPortal.JobAudienceGroup AS g JOIN #J ON #J.Id = g.JobId),
                      N' (', (SELECT COUNT(1) FROM JobPortal.JobAudienceGroup AS g JOIN #J ON #J.Id = g.JobId), N' group rows), ministry members ',
                      (SELECT COUNT(1) FROM Diocese.MinistryMember AS mm JOIN #M ON #M.Id = mm.MinistryId), N', congregation members ',
                      (SELECT COUNT(1) FROM dbo.CongregationMember AS cm JOIN #CP ON #CP.Id = cm.PresenceId), N'; groups of S0 / S1 / S10: ',
                      (SELECT COUNT(1) FROM JobPortal.fn_AccountGroup(@S0)), N' / ', (SELECT COUNT(1) FROM JobPortal.fn_AccountGroup(@S1)), N' / ', (SELECT COUNT(1) FROM JobPortal.fn_AccountGroup(@S10)),
                      N'; visible to S0 / S1 / S10: ', (SELECT COUNT(1) FROM JobPortal.fn_VisibleJob(@S0)), N' / ', (SELECT COUNT(1) FROM JobPortal.fn_VisibleJob(@S1)), N' / ',
                      (SELECT COUNT(1) FROM JobPortal.fn_VisibleJob(@S10)));
    PRINT @Msg;

    DECLARE @Job int = (SELECT TOP (1) v.JobId FROM JobPortal.fn_VisibleJob(@S10) AS v WHERE EXISTS (SELECT 1 FROM JobPortal.JobAudienceGroup AS g WHERE g.JobId = v.JobId) ORDER BY v.JobId DESC);
    DECLARE @Draft int = (SELECT TOP (1) j.Id FROM #J AS j WHERE j.i % 10 = 8 ORDER BY j.i);
    DECLARE @Page TABLE (JobId int);
    DECLARE @Inv TABLE (Result int);
    DECLARE @Save TABLE (Result int);
    DECLARE @B TABLE (Result int, AlertsClaimed int, AlertsRun int, AlertsFailed int, JobsSent int, NoticesWritten int, NoticesRaised int, FailedAccountId int, FailedErrorNumber int);
    DECLARE @Groups nvarchar(max) = CONCAT(N'[{"GroupKind":1,"GroupId":0},{"GroupKind":4,"GroupId":', (SELECT Id FROM #M WHERE m = 2), N'},{"GroupKind":5,"GroupId":', (SELECT Id FROM #C WHERE c = 2), N'}]');
    DECLARE @Seeker TABLE (Code nvarchar(4), AccountId int);
    DELETE FROM @Seeker; INSERT INTO @Seeker VALUES (N'S0', @S0), (N'S1', @S1), (N'S10', @S10);
    DECLARE @SCode nvarchar(4), @SId int;

    SET @Run = 1;
    WHILE @Run <= 2
    BEGIN
        -- Q1 fn_VisibleJob page of 20 and count, per seeker
        DECLARE c CURSOR LOCAL FAST_FORWARD FOR SELECT Code, AccountId FROM @Seeker;
        OPEN c; FETCH NEXT FROM c INTO @SCode, @SId;
        WHILE @@FETCH_STATUS = 0
        BEGIN
            SET @Start = SYSDATETIME();
            DELETE FROM @Page; INSERT INTO @Page SELECT TOP (20) v.JobId FROM JobPortal.fn_VisibleJob(@SId) AS v ORDER BY v.PublishAt DESC, v.JobId DESC;
            SELECT @Dummy = COUNT(1) FROM JobPortal.fn_VisibleJob(@SId);
            INSERT INTO @Result VALUES (@Code, CONCAT(N'Q1 fn_VisibleJob page + count, ', @SCode), @Run, DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
            FETCH NEXT FROM c INTO @SCode, @SId;
        END
        CLOSE c; DEALLOCATE c;

        -- Q2 Find Jobs, the job page, Saved Jobs (S10)
        SET @Start = SYSDATETIME(); EXEC JobPortal.usp_JobSearch_Manage @ActionId = 2, @AccountId = @S10, @PageNumber = 1, @PageSize = 20, @SortBy = '1';
        INSERT INTO @Result VALUES (@Code, N'Q2a Find Jobs no filter', @Run, DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
        SET @Start = SYSDATETIME(); EXEC JobPortal.usp_JobSearch_Manage @ActionId = 2, @AccountId = @S10, @Search = N'Plan 12', @PageNumber = 1, @PageSize = 20, @SortBy = '3';
        INSERT INTO @Result VALUES (@Code, N'Q2b Find Jobs search', @Run, DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
        SET @Start = SYSDATETIME(); EXEC JobPortal.usp_JobSearch_Manage @ActionId = 2, @AccountId = @S10, @PageNumber = 100, @PageSize = 20, @SortBy = '1';
        INSERT INTO @Result VALUES (@Code, N'Q2c Find Jobs deep page (100)', @Run, DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
        SET @Start = SYSDATETIME(); EXEC JobPortal.usp_JobSearch_Manage @ActionId = 3, @AccountId = @S10, @Id = @Job;
        INSERT INTO @Result VALUES (@Code, N'Q2d job page (group-limited job)', @Run, DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
        SET @Start = SYSDATETIME(); EXEC JobPortal.usp_SavedJob_Manage @ActionId = 3, @AccountId = @S10, @PageNumber = 1, @PageSize = 20;
        INSERT INTO @Result VALUES (@Code, N'Q2e Saved Jobs', @Run, DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
        -- Q3 Jobs for You
        SET @Start = SYSDATETIME(); EXEC JobPortal.usp_JobForYou_Manage @ActionId = 1, @AccountId = @S10, @PageNumber = 1, @PageSize = 20;
        INSERT INTO @Result VALUES (@Code, N'Q3 Jobs for You', @Run, DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
        -- Q5 the invite form and an invite (a group-limited job: -15 at once; a job without groups)
        SET @Start = SYSDATETIME(); EXEC JobPortal.usp_Invitation_Manage @ActionId = 4, @AccountId = @Poster, @SeekerId = @S10, @PageNumber = 1, @PageSize = 20;
        INSERT INTO @Result VALUES (@Code, N'Q5a invite form', @Run, DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
        SET @Start = SYSDATETIME(); DELETE FROM @Inv; INSERT INTO @Inv EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @Poster, @SeekerId = @S10, @JobId = @Job;
        INSERT INTO @Result VALUES (@Code, CONCAT(N'Q5b invite, group-limited job (', (SELECT TOP (1) Result FROM @Inv), N')'), @Run, DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
        -- Q6 the group picker, the audience get and save
        SET @Start = SYSDATETIME(); EXEC JobPortal.usp_JobAudience_Manage @ActionId = 4, @AccountId = @Poster, @GroupKind = 4, @PageNumber = 1, @PageSize = 20;
        INSERT INTO @Result VALUES (@Code, N'Q6a picker ministry bodies, no filter', @Run, DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
        SET @Start = SYSDATETIME(); EXEC JobPortal.usp_JobAudience_Manage @ActionId = 4, @AccountId = @Poster, @GroupKind = 4, @DioceseId = @D, @Search = N'JP8 Plan Ministry 1', @PageNumber = 2, @PageSize = 20;
        INSERT INTO @Result VALUES (@Code, N'Q6b picker ministry bodies, diocese + search, page 2', @Run, DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
        SET @Start = SYSDATETIME(); EXEC JobPortal.usp_JobAudience_Manage @ActionId = 4, @AccountId = @Poster, @GroupKind = 5, @Search = N'JPP1', @PageNumber = 1, @PageSize = 20;
        INSERT INTO @Result VALUES (@Code, N'Q6c picker congregations, abbreviation search', @Run, DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
        SET @Start = SYSDATETIME(); EXEC JobPortal.usp_JobAudience_Manage @ActionId = 1, @AccountId = @Poster, @Id = @Job;
        INSERT INTO @Result VALUES (@Code, N'Q6d audience get', @Run, DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
        SET @Start = SYSDATETIME(); DELETE FROM @Save; INSERT INTO @Save EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @Poster, @Id = @Draft, @OpenToMovers = 0, @Places = N'[{"PlaceKind":0,"PlaceId":0}]', @Groups = @Groups;
        INSERT INTO @Result VALUES (@Code, CONCAT(N'Q6e audience save (', (SELECT TOP (1) Result FROM @Save), N')'), @Run, DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
        -- Q7 fn_AccountGroup of S10, 100 calls
        SET @Start = SYSDATETIME(); SET @k = 0;
        WHILE @k < 100 BEGIN SELECT @Dummy = COUNT(1) FROM JobPortal.fn_AccountGroup(@S10); SET @k += 1; END
        INSERT INTO @Result VALUES (@Code, N'Q7 fn_AccountGroup x100 (S10, 10 groups)', @Run, DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
        SET @Run += 1;
    END

    -- Q4 one alert batch of 200 (cold, then warm with the alerts made due again) and Q11: the sent pairs equal fn_VisibleJob's newest 100 per account
    SET @Run = 1;
    WHILE @Run <= 2
    BEGIN
        UPDATE JobPortal.JobLease SET Holder = NULL, LeaseUntil = '2000-01-01', AcquiredAt = NULL WHERE Name = 'JobPortalWorker';
        IF @Run = 2
        BEGIN
            DELETE x FROM JobPortal.JobAlertSent AS x JOIN JobPortal.JobAlert AS a ON a.Id = x.JobAlertId WHERE a.Name = N'JP8 Plan';
            DELETE n FROM JobPortal.Notice AS n JOIN JobPortal.JobAlert AS a ON a.Id = n.JobAlertId WHERE a.Name = N'JP8 Plan';
            UPDATE JobPortal.JobAlert SET WatermarkAt = DATEADD(DAY, -1, @Now), NextRunAt = DATEADD(MINUTE, -1, SYSUTCDATETIME()) WHERE Name = N'JP8 Plan';
        END
        DELETE FROM @B;
        SET @Start = SYSDATETIME();
        INSERT INTO @B EXEC JobPortal.usp_AlertRun_Manage @ActionId = 3, @Name = 'JobPortalWorker', @Holder = 'Plan8', @LeaseMinutes = 10, @BatchSize = 200, @JobsPerRunMax = 100;
        INSERT INTO @Result VALUES (@Code, N'Q4 alert batch of 200', @Run, DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
        SET @Msg = CONCAT(N'Q4 scenario ', @Code, N' run ', @Run, N': result ', (SELECT TOP (1) Result FROM @B), N', claimed ', (SELECT TOP (1) AlertsClaimed FROM @B), N', failed ',
                          (SELECT TOP (1) AlertsFailed FROM @B), N', sent ', (SELECT TOP (1) JobsSent FROM @B));
        PRINT @Msg;
        SET @Run += 1;
    END
    DECLARE @Q11 int = (SELECT COUNT(1) FROM (
        SELECT a.AccountId, x.JobId FROM JobPortal.JobAlertSent AS x JOIN JobPortal.JobAlert AS a ON a.Id = x.JobAlertId WHERE a.Name = N'JP8 Plan'
        EXCEPT
        SELECT a.AccountId, v.JobId FROM JobPortal.JobAlert AS a CROSS APPLY (SELECT TOP (100) f.JobId FROM JobPortal.fn_VisibleJob(a.AccountId) AS f
                                                                              WHERE f.PublishAt > DATEADD(DAY, -1, @Now) ORDER BY f.PublishAt DESC, f.JobId DESC) AS v
        WHERE a.Name = N'JP8 Plan') AS d);
    SET @Msg = CONCAT(N'Q11 scenario ', @Code, N': sent pairs not in the newest 100 of fn_VisibleJob: ', @Q11, N'; group-limited pairs sent ',
                      (SELECT COUNT(1) FROM JobPortal.JobAlertSent AS x JOIN JobPortal.JobAlert AS a ON a.Id = x.JobAlertId WHERE a.Name = N'JP8 Plan' AND EXISTS (SELECT 1 FROM JobPortal.JobAudienceGroup AS g WHERE g.JobId = x.JobId)));
    PRINT @Msg;

    ROLLBACK TRANSACTION;        -- the temporary tables were created inside the transaction: the rollback removes them too
    SET @Seq += 1;
END

PRINT N'===== timings (ms): cold / warm';
SELECT CONCAT(r1.Scenario, N' ', r1.Name, N': ', r1.Ms, N' / ', r2.Ms) AS Timing
FROM @Result AS r1 JOIN @Result AS r2 ON r2.Scenario = r1.Scenario AND r2.Name = r1.Name AND r2.Run = 2
WHERE r1.Run = 1
ORDER BY CASE r1.Scenario WHEN N'R' THEN 1 WHEN N'W10' THEN 2 ELSE 3 END, r1.Name;
PRINT N'db-plan-770: rolled back.';
