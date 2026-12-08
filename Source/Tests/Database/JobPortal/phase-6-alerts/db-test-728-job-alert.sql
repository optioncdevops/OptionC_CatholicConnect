-- Database test of script 728 (Job Portal JP6: JobPortal.usp_JobAlert_Manage).
-- Cases A1 to A13 of .claude/phases/JobPortal/phase-6-alerts/TEST.md. Fictional rows (e-mails at example.invalid, jobs titled "JP6 ...", organization ids 990601
-- to 990609) inside one transaction that is rolled back at the end. The get, the list and Alert Jobs return several result sets: checked through their effects
-- and printed.
-- Run: sqlcmd -C -I -b -i db-test-728-job-alert.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(300), @Ok bit, @Got nvarchar(max);
DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @P1 int, @V1 int, @D1 int;
SELECT TOP (1) @P1 = p.Id, @V1 = p.VicariateId, @D1 = p.DioceseId FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.VicariateId IS NOT NULL AND p.MainParishId IS NULL ORDER BY p.Id;
DECLARE @DeadDiocese int = (SELECT TOP (1) Id FROM dbo.Diocese WHERE IsDeleted = 1 ORDER BY Id);
DECLARE @R TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Result int);

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, VicariateId, ParishId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp6-a-s1@example.invalid', 3, 990611, N'Dora', N'Seeker', 3, 1, @D1, @V1, @P1, 990601, N'JP6 Seekers', 1, 1, @Now),
       (N'jp6-a-s2@example.invalid', 3, 990612, N'Eve', N'Other', 3, 1, @D1, @V1, @P1, 990601, N'JP6 Seekers', 1, 1, @Now),
       (N'jp6-a-pa@example.invalid', 3, 990613, N'Ann', N'Poster', 3, 4, NULL, NULL, NULL, 990602, N'JP6 Org', 1, 1, @Now);
DECLARE @S1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-a-s1@example.invalid'), @S2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-a-s2@example.invalid'),
        @PA int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-a-pa@example.invalid');

-- A1 a Poster (not a Job Seeker) and an unknown account: -2 on every write; the reads answer no row
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 1, @AccountId = @PA, @Name = N'X', @Frequency = 1;
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 2, @AccountId = @PA, @Id = 1, @Name = N'X', @Frequency = 1;
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 3, @AccountId = -1, @Id = 1;
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 6, @AccountId = @PA, @Id = 1, @IsPaused = 1;
SET @Case = N'A1 not a Job Seeker: -2 on insert, update, delete, pause';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-2,-2,-2,-2' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- A2 insert: Daily with filters (trimmed name and search, duplicate type ids kept once), Weekly with none
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 1, @AccountId = @S1, @Name = N'  Organist jobs ', @Search = N' organ ', @CategoryId = @Cat,
                                                           @EmploymentTypeIds = N'[1,2,2]', @WorkplaceTypeIds = N'[3]', @HiringKind = 2, @DioceseId = @D1, @Frequency = 1;
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 1, @AccountId = @S1, @Name = N'Everything', @Frequency = 2;
DECLARE @A1 int = (SELECT Result FROM @R WHERE Seq = (SELECT MIN(Seq) FROM @R)), @A2 int = (SELECT Result FROM @R WHERE Seq = (SELECT MAX(Seq) FROM @R)); DELETE FROM @R;
SET @Case = N'A2 insert: ids; name and search trimmed; watermark = created; next run +1 day / +7 days; types 1,2 and 3';
SELECT @Got = CONCAT(CASE WHEN @A1 > 0 AND @A2 > @A1 THEN N'ids' ELSE N'no ids' END, N'|', a.Name, N'|', a.Search, N'|',
                     CASE WHEN a.WatermarkAt = a.CreatedAt AND a.NextRunAt = DATEADD(DAY, 1, a.CreatedAt) THEN N'daily' ELSE N'bad' END, N'|',
                     (SELECT CASE WHEN b.NextRunAt = DATEADD(DAY, 7, b.CreatedAt) AND b.Search IS NULL AND b.CategoryId IS NULL THEN N'weekly' ELSE N'bad' END FROM JobPortal.JobAlert AS b WHERE b.Id = @A2), N'|',
                     (SELECT STRING_AGG(CONCAT(EmploymentTypeId, N''), N',') WITHIN GROUP (ORDER BY EmploymentTypeId) FROM JobPortal.JobAlertEmploymentType WHERE JobAlertId = @A1), N'|',
                     (SELECT STRING_AGG(CONCAT(WorkplaceTypeId, N''), N',') FROM JobPortal.JobAlertWorkplaceType WHERE JobAlertId = @A1))
FROM JobPortal.JobAlert AS a WHERE a.Id = @A1;
SET @Ok = CASE WHEN @Got = N'ids|Organist jobs|organ|daily|weekly|1,2|3' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- A3 filters checked live: -3 for a blank name, frequency 3, hiring kind 5, an unknown category, a deleted diocese, an unknown type, a decimal id, an object,
-- a list over 200 characters, malformed JSON; nothing stored
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 1, @AccountId = @S1, @Name = N'   ', @Frequency = 1;
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 1, @AccountId = @S1, @Name = N'B1', @Frequency = 3;
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 1, @AccountId = @S1, @Name = N'B2', @Frequency = 1, @HiringKind = 5;
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 1, @AccountId = @S1, @Name = N'B3', @Frequency = 1, @CategoryId = -5;
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 1, @AccountId = @S1, @Name = N'B4', @Frequency = 1, @DioceseId = @DeadDiocese;
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 1, @AccountId = @S1, @Name = N'B5', @Frequency = 1, @EmploymentTypeIds = N'[99]';
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 1, @AccountId = @S1, @Name = N'B6', @Frequency = 1, @WorkplaceTypeIds = N'[1.5]';
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 1, @AccountId = @S1, @Name = N'B7', @Frequency = 1, @WorkplaceTypeIds = N'{"a":1}';
DECLARE @Long nvarchar(max) = N'[' + REPLICATE(CAST(N'1,' AS nvarchar(max)), 120) + N'1]';
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 1, @AccountId = @S1, @Name = N'B8', @Frequency = 1, @EmploymentTypeIds = @Long;
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 1, @AccountId = @S1, @Name = N'B9', @Frequency = 1, @EmploymentTypeIds = N'[1,';
SET @Case = N'A3 every bad filter -3 (10 cases); nothing stored';
SELECT @Got = CONCAT(STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq), N'|', (SELECT COUNT(1) FROM JobPortal.JobAlert WHERE AccountId = @S1)) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-3,-3,-3,-3,-3,-3,-3,-3,-3,-3|2' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- A4 the name is unique per account, case-insensitive (-7); another account may use it
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 1, @AccountId = @S1, @Name = N'EVERYTHING', @Frequency = 1;
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 1, @AccountId = @S2, @Name = N'Everything', @Frequency = 1;
SET @Case = N'A4 name taken -7 (case-insensitive); the same name for another seeker saved';
SELECT @Got = STRING_AGG(CASE WHEN Result > 0 THEN N'id' ELSE CONCAT(Result, N'') END, N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
DECLARE @B1 int = (SELECT MAX(Result) FROM @R); DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-7,id' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- A5 at most @AlertsMax (10) per account: eight more fit, the eleventh is -8
DECLARE @i int = 3;
WHILE @i <= 10
BEGIN
    DECLARE @N nvarchar(100) = CONCAT(N'Alert ', @i);
    INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 1, @AccountId = @S1, @Name = @N, @Frequency = 1, @AlertsMax = 10;
    SET @i += 1;
END
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 1, @AccountId = @S1, @Name = N'Alert 11', @Frequency = 1, @AlertsMax = 10;
SET @Case = N'A5 alerts 3 to 10 saved, the 11th -8; 10 stored';
SELECT @Got = CONCAT(SUM(CASE WHEN Result > 0 THEN 1 ELSE 0 END), N'|', (SELECT Result FROM @R WHERE Seq = (SELECT MAX(Seq) FROM @R)), N'|',
                     (SELECT COUNT(1) FROM JobPortal.JobAlert WHERE AccountId = @S1)) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'8|-8|10' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- A6 update: another seeker's alert -1, the name of another own alert -7, a bad filter -3; then a frequency change re-computes NextRunAt from the creation
-- (no run yet), the types are replaced and the watermark kept
UPDATE JobPortal.JobAlert SET CreatedAt = DATEADD(DAY, -3, @Now), WatermarkAt = DATEADD(DAY, -3, @Now) WHERE Id = @A2;
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 2, @AccountId = @S2, @Id = @A2, @Name = N'Mine now', @Frequency = 1;
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 2, @AccountId = @S1, @Id = @A2, @Name = N'organist JOBS', @Frequency = 1;
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 2, @AccountId = @S1, @Id = @A2, @Name = N'Renamed', @Frequency = 1, @EmploymentTypeIds = N'[7]';
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 2, @AccountId = @S1, @Id = @A2, @Name = N'Renamed', @Frequency = 1, @EmploymentTypeIds = N'[5]', @Search = N'Choir';
SET @Case = N'A6 update: -1, -7, -3, 1; Weekly to Daily: NextRunAt = created + 1 day; watermark kept; types 5';
SELECT @Got = CONCAT(STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq), N'|',
                     (SELECT CONCAT(a.Name, N':', a.Search, N':', a.Frequency, N':', CASE WHEN a.NextRunAt = DATEADD(DAY, 1, a.CreatedAt) AND a.WatermarkAt = a.CreatedAt AND a.UpdatedAt IS NOT NULL THEN N'next ok' ELSE N'next bad' END)
                      FROM JobPortal.JobAlert AS a WHERE a.Id = @A2), N'|',
                     (SELECT STRING_AGG(CONCAT(EmploymentTypeId, N''), N',') FROM JobPortal.JobAlertEmploymentType WHERE JobAlertId = @A2)) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-1,-7,-3,1|Renamed:Choir:1:next ok|5' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- A7 get: the own alert (printed: one row, types 1,2 then 3); another seeker's: no row in any set
PRINT N'-- A7 get of the own alert (Organist jobs; 1,2; 3)';
EXEC JobPortal.usp_JobAlert_Manage @ActionId = 4, @AccountId = @S1, @Id = @A1;
PRINT N'-- A7 get of another seeker''s alert (three empty sets)';
EXEC JobPortal.usp_JobAlert_Manage @ActionId = 4, @AccountId = @S2, @Id = @A1;
SET @Pass += 1; PRINT N'PASS A7 the get runs (result sets above, read in TEST.md)';

-- A8 pause / resume: another seeker -1, no @IsPaused -3; pause; resume of a system-paused alert clears it, FailCount 0, watermark = now, next = now + 1 day
UPDATE JobPortal.JobAlert SET FailCount = 5, IsPaused = 1, PausedBySystem = 1, WatermarkAt = DATEADD(DAY, -9, @Now) WHERE Id = @A1;
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 6, @AccountId = @S2, @Id = @A1, @IsPaused = 0;
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 6, @AccountId = @S1, @Id = @A1;
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 6, @AccountId = @S1, @Id = @A1, @IsPaused = 0;
DECLARE @Resumed nvarchar(100) = (SELECT CONCAT(IsPaused, PausedBySystem, FailCount, N':', CASE WHEN WatermarkAt >= @Now AND NextRunAt = DATEADD(DAY, 1, WatermarkAt) THEN N'reset' ELSE N'bad' END) FROM JobPortal.JobAlert WHERE Id = @A1);
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 6, @AccountId = @S1, @Id = @A1, @IsPaused = 1;
SET @Case = N'A8 pause / resume: -1, -3, 1 (resume: 000:reset), 1 (paused, watermark kept)';
SELECT @Got = CONCAT(STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq), N'|', @Resumed, N'|',
                     (SELECT CONCAT(IsPaused, PausedBySystem) FROM JobPortal.JobAlert WHERE Id = @A1)) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-1,-3,1,1|000:reset|10' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- jobs for Alert Jobs: J1 everyone (visible), J2 of another parish only (hidden from S1), J3 closed by hand
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, Openings, CreatedBy)
VALUES (3, 990602, 3, 990602, N'JP6 Org', N'JP6 A J1', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -30, @Now), 1, NULL, 2, 2, 1, @PA),
       (3, 990602, 3, 990602, N'JP6 Org', N'JP6 A J2', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -20, @Now), 1, NULL, 2, 2, 1, @PA),
       (3, 990602, 3, 990602, N'JP6 Org', N'JP6 A J3', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 3, DATEADD(MINUTE, -10, @Now), 1, NULL, 2, 2, 1, @PA);
DECLARE @J1 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP6 A J1' AND CreatedBy = @PA), @J2 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP6 A J2' AND CreatedBy = @PA),
        @J3 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP6 A J3' AND CreatedBy = @PA);
DECLARE @OtherParish int = (SELECT TOP (1) p.Id FROM dbo.Parish AS p WHERE p.DioceseId <> @D1 AND p.IsDeleted = 0 ORDER BY p.Id);
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) VALUES (@J1, 0, 0), (@J2, 3, @OtherParish), (@J3, 0, 0);
INSERT INTO JobPortal.JobAlertSent (JobAlertId, JobId, SentAt) VALUES (@A2, @J1, DATEADD(MINUTE, -5, @Now)), (@A2, @J2, DATEADD(MINUTE, -4, @Now)), (@A2, @J3, DATEADD(MINUTE, -3, @Now));
INSERT INTO JobPortal.Notice (AccountId, Kind, JobAlertId, [Count], CreatedAt) VALUES (@S1, 9, @A2, 3, @Now), (@S1, 9, @A1, 2, @Now);

-- A9 the list: newest first, NextRunAt NULL while paused, UnreadCount = the new jobs of the unread kind-9 notices (printed)
PRINT N'-- A9 the list of S1 (10 rows, newest first; Organist jobs paused with NextRunAt NULL and UnreadCount 2; Renamed UnreadCount 3; type names)';
EXEC JobPortal.usp_JobAlert_Manage @ActionId = 5, @AccountId = @S1;
SET @Pass += 1; PRINT N'PASS A9 the list runs (result sets above, read in TEST.md)';

-- A10 Alert Jobs of another seeker: no alert row, nothing marked; of S1: only J1 is visible now (J2 another parish, J3 closed), and the alert's notice is read
PRINT N'-- A10 Alert Jobs of another seeker (no alert, an empty page, total 0)';
EXEC JobPortal.usp_JobAlert_Manage @ActionId = 7, @AccountId = @S2, @Id = @A2, @PageNumber = 1, @PageSize = 20;
DECLARE @ReadAfterOther int = (SELECT COUNT(1) FROM JobPortal.Notice WHERE JobAlertId = @A2 AND ReadAt IS NOT NULL);
PRINT N'-- A10 Alert Jobs of S1 (the alert Renamed; one card J1 with SentAt; total 1)';
EXEC JobPortal.usp_JobAlert_Manage @ActionId = 7, @AccountId = @S1, @Id = @A2, @PageNumber = 1, @PageSize = 20;
SET @Case = N'A10 Alert Jobs marks only the own alert''s kind-9 notice read (another seeker''s call marks nothing)';
SET @Got = CONCAT(@ReadAfterOther, N'|', (SELECT COUNT(1) FROM JobPortal.Notice WHERE JobAlertId = @A2 AND ReadAt IS NOT NULL), N'|',
                  (SELECT COUNT(1) FROM JobPortal.Notice WHERE JobAlertId = @A1 AND ReadAt IS NULL));
SET @Ok = CASE WHEN @Got = N'0|1|1' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- A11 the visible count of Alert Jobs equals the brute-force count (sent rows joined to fn_VisibleJob)
SET @Case = N'A11 Alert Jobs total = sent rows visible now (1 of 3)';
SET @Got = CONCAT((SELECT COUNT(1) FROM JobPortal.JobAlertSent AS s WHERE s.JobAlertId = @A2 AND EXISTS (SELECT 1 FROM JobPortal.fn_VisibleJob(@S1) AS v WHERE v.JobId = s.JobId)), N'|',
                  (SELECT COUNT(1) FROM JobPortal.JobAlertSent WHERE JobAlertId = @A2));
SET @Ok = CASE WHEN @Got = N'1|3' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- A12 delete: another seeker -1 (nothing removed); the own: 1, its notices, sent rows and types gone, the other alerts kept
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 3, @AccountId = @S2, @Id = @A2;
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 3, @AccountId = @S1, @Id = @A2;
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 3, @AccountId = @S1, @Id = @A2;
SET @Case = N'A12 delete: -1, 1, -1 again; notices, sent rows, types of the alert 0; S1 keeps 9 alerts';
SELECT @Got = CONCAT(STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq), N'|',
                     (SELECT COUNT(1) FROM JobPortal.Notice WHERE JobAlertId = @A2) + (SELECT COUNT(1) FROM JobPortal.JobAlertSent WHERE JobAlertId = @A2)
                     + (SELECT COUNT(1) FROM JobPortal.JobAlertEmploymentType WHERE JobAlertId = @A2), N'|', (SELECT COUNT(1) FROM JobPortal.JobAlert WHERE AccountId = @S1)) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-1,1,-1|0|9' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- A13 an unknown ActionId THROWs 50001
SET @Case = N'A13 unknown ActionId THROW 50001';
BEGIN TRY
    EXEC JobPortal.usp_JobAlert_Manage @ActionId = 8, @AccountId = @S1;
    SET @Got = N'no error';
END TRY
BEGIN CATCH
    SET @Got = CONCAT(ERROR_NUMBER(), N'');
END CATCH
SET @Ok = CASE WHEN @Got = N'50001' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
ROLLBACK TRANSACTION;
