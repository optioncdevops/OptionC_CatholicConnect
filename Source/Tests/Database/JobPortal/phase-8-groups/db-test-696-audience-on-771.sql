-- Port of phase-2-visibility/db-test-696-audience.sql to the group contract of script 771 (JP8): the same cases, unchanged except that every save
-- (usp_JobAudience_Manage 2) also sends @Groups = N'[]' (no group limit; a missing list is refused -6 since 771, never read as "no groups"), and V22 uses ActionId 5 as the unknown one (4 is the group picker since 771).
-- The original file is kept as the test of the JP2 contract (since 771 its saves answer -6).
-- Database test of script 696 (Job Portal phase JP2, who can see a job: JobPortal.JobAudience, JobAudienceHistory, fn_VisibleJob, usp_JobAudience_Manage 1 to 3,
-- usp_Job_Manage 1, 6, 8 and 9). Cases V1 to V22 of .claude/phases/JobPortal/phase-2-visibility/TEST.md, the visibility matrix (V10), then a plan check of
-- fn_VisibleJob on 3,000 rolled-back jobs and of the place picker on the real dbo.Parish volume.
-- Fictional rows (e-mails at example.invalid, jobs titled "JP2 ...") are created inside one transaction that is rolled back at the end, so nothing stays. The
-- THROW case comes last: a THROW inside the transaction dooms it, so it is rolled back there.
-- The picker (ActionId 3) and the get (ActionId 1) return two result sets of different shapes, which INSERT ... EXEC cannot capture: they are run and printed
-- (V5, V18 to V20), and the end-to-end script asserts their JSON.
-- Run: sqlcmd -C -I -b -i db-test-696-audience.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(300), @Ok bit, @Got nvarchar(max);
DECLARE @R TABLE (Result int);
DECLARE @D1 int, @V1 int, @V2 int, @P1 int, @P2 int, @P3 int, @D2 int, @P4 int, @DeletedDiocese int, @Org int = 990001;

-- the places: a diocese with two vicariates, two parishes of the first vicariate, one of the second; another diocese with a parish
SELECT TOP (1) @D1 = v.DioceseId, @V1 = v.Id
FROM dbo.Vicariate AS v
JOIN dbo.Diocese AS d ON d.Id = v.DioceseId AND d.IsDeleted = 0
WHERE v.IsDeleted = 0 AND (SELECT COUNT(1) FROM dbo.Parish AS p WHERE p.VicariateId = v.Id AND p.IsDeleted = 0) >= 2
  AND EXISTS (SELECT 1 FROM dbo.Vicariate AS v2 JOIN dbo.Parish AS p2 ON p2.VicariateId = v2.Id AND p2.IsDeleted = 0 WHERE v2.DioceseId = v.DioceseId AND v2.Id <> v.Id AND v2.IsDeleted = 0)
ORDER BY v.Id;
SELECT TOP (1) @P1 = Id FROM dbo.Parish WHERE VicariateId = @V1 AND IsDeleted = 0 ORDER BY Id;
SELECT TOP (1) @P2 = Id FROM dbo.Parish WHERE VicariateId = @V1 AND IsDeleted = 0 AND Id <> @P1 ORDER BY Id;
SELECT TOP (1) @V2 = v.Id, @P3 = p.Id FROM dbo.Vicariate AS v JOIN dbo.Parish AS p ON p.VicariateId = v.Id AND p.IsDeleted = 0
WHERE v.DioceseId = @D1 AND v.Id <> @V1 AND v.IsDeleted = 0 ORDER BY v.Id, p.Id;
SELECT TOP (1) @P4 = p.Id, @D2 = p.DioceseId FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.DioceseId <> @D1 ORDER BY p.Id;
SELECT TOP (1) @DeletedDiocese = Id FROM dbo.Diocese WHERE IsDeleted = 1 ORDER BY Id;
PRINT CONCAT(N'Places: D1 ', @D1, N' (V1 ', @V1, N': P1 ', @P1, N', P2 ', @P2, N'; V2 ', @V2, N': P3 ', @P3, N'), D2 ', @D2, N' (P4 ', @P4, N'), deleted diocese ', ISNULL(CAST(@DeletedDiocese AS nvarchar(20)), N'none'));

-- accounts: Diocese Poster of D1, Parish Posters of P1 and P4, an Organization Poster; seekers in P1, P2, P3, P4, one without a place, one inactive (in P1)
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted)
VALUES (@D1, NULL, N'jp2-diocese@example.invalid', 0x00, N'Diocese', N'Poster', 1, 1, 0, 0),
       (@D1, @P1, N'jp2-parish@example.invalid', 0x00, N'Parish', N'Poster', 1, 1, 0, 0),
       (@D2, @P4, N'jp2-parish4@example.invalid', 0x00, N'Other', N'Poster', 1, 1, 0, 0),
       (@D1, @P1, N'jp2-s1@example.invalid', 0x00, N'Seeker', N'One', 1, 1, 0, 0),
       (@D1, @P2, N'jp2-s2@example.invalid', 0x00, N'Seeker', N'Two', 1, 1, 0, 0),
       (@D1, @P3, N'jp2-s3@example.invalid', 0x00, N'Seeker', N'Three', 1, 1, 0, 0),
       (@D2, @P4, N'jp2-s4@example.invalid', 0x00, N'Seeker', N'Four', 1, 1, 0, 0),
       (@D1, @P1, N'jp2-s6@example.invalid', 0x00, N'Seeker', N'Inactive', 1, 1, 0, 0);
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, VicariateId, ParishId, IsAdult, IsActive, LastSignInAt)
SELECT u.Email, 1, u.Id, u.FirstName, u.LastName, u.PrimaryRoleId,
       CASE WHEN u.Email = N'jp2-diocese@example.invalid' THEN 2 WHEN u.Email IN (N'jp2-parish@example.invalid', N'jp2-parish4@example.invalid') THEN 3 ELSE 1 END,
       u.DioceseId, p.VicariateId, u.ParishId, 1, CASE WHEN u.Email = N'jp2-s6@example.invalid' THEN 0 ELSE 1 END, SYSUTCDATETIME()
FROM dbo.UserDetails AS u LEFT JOIN dbo.Parish AS p ON p.Id = u.ParishId
WHERE u.Email LIKE N'jp2-%@example.invalid';
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, LastSignInAt)
VALUES (N'jp2-org@example.invalid', 3, 990001, N'Org', N'Poster', 2, 4, @Org, N'JP2 Organization', 1, SYSUTCDATETIME()),
       (N'jp2-s5@example.invalid', 3, 990002, N'Seeker', N'Five', 3, 1, NULL, NULL, 1, SYSUTCDATETIME());
DECLARE @PD int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp2-diocese@example.invalid'),
        @PP int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp2-parish@example.invalid'),
        @PP4 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp2-parish4@example.invalid'),
        @PO int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp2-org@example.invalid');
DECLARE @Seeker TABLE (Tag char(2) NOT NULL PRIMARY KEY, AccountId int NOT NULL);
INSERT INTO @Seeker (Tag, AccountId)
SELECT CASE Email WHEN N'jp2-s1@example.invalid' THEN 'S1' WHEN N'jp2-s2@example.invalid' THEN 'S2' WHEN N'jp2-s3@example.invalid' THEN 'S3'
                  WHEN N'jp2-s4@example.invalid' THEN 'S4' WHEN N'jp2-s5@example.invalid' THEN 'S5' ELSE 'S6' END, Id
FROM JobPortal.Account WHERE Email IN (N'jp2-s1@example.invalid', N'jp2-s2@example.invalid', N'jp2-s3@example.invalid', N'jp2-s4@example.invalid', N'jp2-s5@example.invalid', N'jp2-s6@example.invalid');
DECLARE @Category int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @Closing date = DATEADD(DAY, 30, CAST(SYSUTCDATETIME() AS date));
DECLARE @Job int, @Job2 int, @Copy int, @OrgJob int;

-- V1 default audience of a new job (usp_Job_Manage 1): a diocese job its diocese, a parish job its parish, an organization job none
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 1, @AccountId = @PD, @HiringKind = 1, @HiringId = @D1, @Title = N'JP2 Default D', @CategoryId = @Category,
     @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'<p>x</p>', @WorkplaceTypeId = 1, @Location = N'Here', @ClosingDate = @Closing, @ApplyMethod = 1, @ResumeMode = 1, @CoverLetterMode = 2;
SELECT @Job = Result FROM @R; DELETE FROM @R;
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 1, @AccountId = @PP, @HiringKind = 2, @HiringId = @P1, @Title = N'JP2 Default P', @CategoryId = @Category,
     @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'<p>x</p>', @WorkplaceTypeId = 1, @Location = N'Here', @ClosingDate = @Closing, @ApplyMethod = 1, @ResumeMode = 1, @CoverLetterMode = 2;
SELECT @Job2 = Result FROM @R; DELETE FROM @R;
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 1, @AccountId = @PO, @HiringKind = 3, @HiringId = @Org, @Title = N'JP2 Default O', @CategoryId = @Category,
     @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'<p>x</p>', @WorkplaceTypeId = 1, @Location = N'Here', @ClosingDate = @Closing, @ApplyMethod = 1, @ResumeMode = 1, @CoverLetterMode = 2;
SELECT @OrgJob = Result FROM @R; DELETE FROM @R;
SET @Case = N'V1 default audience: diocese job (1, D1), parish job (3, P1), organization job none';
SET @Ok = CASE WHEN (SELECT STRING_AGG(CONCAT(PlaceKind, N':', PlaceId), N',') FROM JobPortal.JobAudience WHERE JobId = @Job) = CONCAT(N'1:', @D1)
                AND (SELECT STRING_AGG(CONCAT(PlaceKind, N':', PlaceId), N',') FROM JobPortal.JobAudience WHERE JobId = @Job2) = CONCAT(N'3:', @P1)
                AND NOT EXISTS (SELECT 1 FROM JobPortal.JobAudience WHERE JobId = @OrgJob) THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- V2 publish an organization job without audience: -9; after an audience is saved: 1
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 6, @AccountId = @PO, @Id = @OrgJob;
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PO, @Id = @OrgJob, @OpenToMovers = 0, @Places = N'[{"PlaceKind":0,"PlaceId":0}]';
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 6, @AccountId = @PO, @Id = @OrgJob;
SET @Case = N'V2 publish without audience -9, save Everyone 1, publish 1';
SET @Ok = CASE WHEN (SELECT STRING_AGG(Result, ',') FROM @R) = N'-9,1,1' THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- V3 reopen a Closed job whose audience rows are gone (removed by SQL to reach the case): -9; with an audience again: 1
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 7, @AccountId = @PO, @Id = @OrgJob;
DELETE FROM JobPortal.JobAudience WHERE JobId = @OrgJob;
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 8, @AccountId = @PO, @Id = @OrgJob, @ClosingDate = @Closing;
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) VALUES (@OrgJob, 0, 0);
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 8, @AccountId = @PO, @Id = @OrgJob, @ClosingDate = @Closing;
SET @Case = N'V3 close 1, reopen without audience -9, reopen with audience 1';
SELECT @Got = STRING_AGG(Result, ',') FROM @R;
SET @Ok = CASE WHEN @Got = N'1,-9,1' THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- V4 -9 comes after the earlier refusals: a Draft without audience whose closing date has passed answers -5
UPDATE JobPortal.Job SET ClosingDate = DATEADD(DAY, -3, CAST(SYSUTCDATETIME() AS date)) WHERE Id = @Job;
DELETE FROM JobPortal.JobAudience WHERE JobId = @Job;
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 6, @AccountId = @PD, @Id = @Job;
SET @Case = N'V4 Draft without audience and a passed closing date: -5 (the closing date first)';
SET @Ok = CASE WHEN (SELECT Result FROM @R) = -5 THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END
UPDATE JobPortal.Job SET ClosingDate = @Closing WHERE Id = @Job;

-- V5 get the audience (ActionId 1): two result sets, printed
PRINT N'V5 ActionId 1 of the parish job (expected: JobId, OpenToMovers 0, AnyPlace 0; one place: the parish with "vicariate, diocese"):';
EXEC JobPortal.usp_JobAudience_Manage @ActionId = 1, @AccountId = @PP, @Id = @Job2;
PRINT N'V5 ActionId 1 of the same job by another unit (expected: no job row, no place):';
EXEC JobPortal.usp_JobAudience_Manage @ActionId = 1, @AccountId = @PP4, @Id = @Job2;
SET @Pass += 1; PRINT N'PASS V5 get the audience runs (result sets above)';

-- V6 a Parish Poster may choose Everyone and its own parish, vicariate and diocese
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PP, @Id = @Job2, @OpenToMovers = 1,
     @Places = N'[{"PlaceKind":1,"PlaceId":0},{"PlaceKind":2,"PlaceId":0},{"PlaceKind":3,"PlaceId":0}]';
SET @Got = CONCAT(N'[{"PlaceKind":1,"PlaceId":', @D1, N'},{"PlaceKind":2,"PlaceId":', @V1, N'},{"PlaceKind":3,"PlaceId":', @P1, N'}]');
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PP, @Id = @Job2, @OpenToMovers = 1, @Places = @Got;
SET @Case = N'V6 Parish Poster own diocese, vicariate and parish: ids 0 refused -6, own three 1, OpenToMovers stored, Draft not logged';
SET @Ok = CASE WHEN (SELECT STRING_AGG(Result, ',') FROM @R) = N'-6,1' AND (SELECT COUNT(1) FROM JobPortal.JobAudience WHERE JobId = @Job2) = 3
                AND (SELECT OpenToMovers FROM JobPortal.Job WHERE Id = @Job2) = 1 AND NOT EXISTS (SELECT 1 FROM JobPortal.JobAudienceHistory WHERE JobId = @Job2) THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- V7 a Parish Poster choosing another parish, another vicariate of its diocese, another diocese: -6 each, the set unchanged
SET @Got = CONCAT(N'[{"PlaceKind":3,"PlaceId":', @P2, N'}]');
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PP, @Id = @Job2, @OpenToMovers = 0, @Places = @Got;
SET @Got = CONCAT(N'[{"PlaceKind":2,"PlaceId":', @V2, N'}]');
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PP, @Id = @Job2, @OpenToMovers = 0, @Places = @Got;
SET @Got = CONCAT(N'[{"PlaceKind":1,"PlaceId":', @D2, N'}]');
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PP, @Id = @Job2, @OpenToMovers = 0, @Places = @Got;
SET @Got = CONCAT(N'[{"PlaceKind":3,"PlaceId":', @P1, N'},{"PlaceKind":3,"PlaceId":', @P4, N'}]');
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PP, @Id = @Job2, @OpenToMovers = 0, @Places = @Got;
SET @Case = N'V7 Parish Poster: another parish, another vicariate, another diocese, own + another parish: -6 x4, set and flag unchanged';
SET @Ok = CASE WHEN (SELECT STRING_AGG(Result, ',') FROM @R) = N'-6,-6,-6,-6' AND (SELECT COUNT(1) FROM JobPortal.JobAudience WHERE JobId = @Job2) = 3
                AND (SELECT OpenToMovers FROM JobPortal.Job WHERE Id = @Job2) = 1 THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- V8 invalid sets (Diocese Poster, Draft): each -6 and nothing written
DECLARE @Bad TABLE (Position int IDENTITY(1, 1) PRIMARY KEY, Places nvarchar(max) NULL);
INSERT INTO @Bad (Places) VALUES (NULL), (N'not json'), (N'{"PlaceKind":0,"PlaceId":0}'), (N'[1,2]'), (N'[{"PlaceKind":4,"PlaceId":1}]'),
       (N'[{"PlaceKind":0,"PlaceId":5}]'), (N'[{"PlaceKind":1,"PlaceId":0}]'), (N'[{"PlaceKind":1,"PlaceId":-3}]'), (N'[{"PlaceKind":"abc","PlaceId":1}]'),
       (N'[{"PlaceKind":1,"PlaceId":"x"}]'), (N'[{"PlaceKind":1}]'), (CONCAT(N'[{"PlaceKind":0,"PlaceId":0},{"PlaceKind":1,"PlaceId":', @D1, N'}]')),
       (CONCAT(N'[{"PlaceKind":1,"PlaceId":', @D1, N'},{"PlaceKind":1,"PlaceId":', @D1, N'}]')), (N'[{"PlaceKind":1,"PlaceId":2147483647}]'),
       (N'[{"PlaceKind":2,"PlaceId":2147483647}]'), (N'[{"PlaceKind":3,"PlaceId":2147483647}]'), (N'[{"PlaceKind":1,"PlaceId":99999999999}]'),
       (CONCAT(N'[{"PlaceKind":1,"PlaceId":', ISNULL(@DeletedDiocese, 2147483646), N'}]')),
       ((SELECT CONCAT(N'[', STRING_AGG(CAST(CONCAT(N'{"PlaceKind":3,"PlaceId":', p.Id, N'}') AS nvarchar(max)), N','), N']') FROM (SELECT TOP (51) Id FROM dbo.Parish WHERE IsDeleted = 0 ORDER BY Id) AS p)),
       (CONCAT(N'[{"PlaceKind":0,"PlaceId":0}', REPLICATE(CAST(N' ' AS nvarchar(max)), 10000), N']'));
DECLARE @Position int = 1, @Count int = (SELECT COUNT(1) FROM @Bad), @Places nvarchar(max);
SET @Job = (SELECT TOP (1) Id FROM JobPortal.Job WHERE Title = N'JP2 Default D');
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) VALUES (@Job, 1, @D1);
WHILE @Position <= @Count
BEGIN
    SELECT @Places = Places FROM @Bad WHERE Position = @Position;
    INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PD, @Id = @Job, @OpenToMovers = 1, @Places = @Places;
    SET @Position += 1;
END
SELECT @Got = STRING_AGG(Result, ',') FROM @R;
SET @Case = CONCAT(N'V8 ', @Count, N' invalid sets (NULL, not JSON, object, scalars, kind 4, Everyone with id, id 0 / negative, kind "abc", id "x", no id, Everyone mixed, duplicate, unknown diocese / vicariate / parish, id over int, deleted diocese, 51 places, over 10,000 characters): -6 each, set and flag unchanged');
SET @Ok = CASE WHEN NOT EXISTS (SELECT 1 FROM @R WHERE Result <> -6) AND (SELECT COUNT(1) FROM @R) = @Count
                AND (SELECT STRING_AGG(CONCAT(PlaceKind, N':', PlaceId), N',') FROM JobPortal.JobAudience WHERE JobId = @Job) = CONCAT(N'1:', @D1)
                AND (SELECT OpenToMovers FROM JobPortal.Job WHERE Id = @Job) = 0 THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- V9 another unit's job -1; a Job Seeker -2; an unknown job -1
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PP4, @Id = @Job, @OpenToMovers = 0, @Places = N'[{"PlaceKind":0,"PlaceId":0}]';
DECLARE @S1 int = (SELECT AccountId FROM @Seeker WHERE Tag = 'S1');
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @S1, @Id = @Job, @OpenToMovers = 0, @Places = N'[{"PlaceKind":0,"PlaceId":0}]';
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PD, @Id = -5, @OpenToMovers = 0, @Places = N'[{"PlaceKind":0,"PlaceId":0}]';
SELECT @Got = STRING_AGG(Result, ',') FROM @R;
SET @Case = N'V9 other unit -1, Job Seeker -2, unknown job -1';
SET @Ok = CASE WHEN @Got = N'-1,-2,-1' THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- V9b an empty array is valid (no audience): saved 1, every place removed, then publish -9; the flag is stored as sent with Everyone (saved 1, flag 1)
SET @Job = (SELECT TOP (1) Id FROM JobPortal.Job WHERE Title = N'JP2 Default D');
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PD, @Id = @Job, @OpenToMovers = 0, @Places = N'[]';
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 6, @AccountId = @PD, @Id = @Job;
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PD, @Id = @Job, @OpenToMovers = 1, @Places = N'[{"PlaceKind":0,"PlaceId":0}]';
SELECT @Got = STRING_AGG(Result, ',') FROM @R;
SET @Case = N'V9b empty set saved 1 (no place left), publish -9, Everyone with OpenToMovers 1 saved 1 and the flag kept';
SET @Ok = CASE WHEN @Got = N'1,-9,1' AND (SELECT OpenToMovers FROM JobPortal.Job WHERE Id = @Job) = 1
                AND (SELECT STRING_AGG(CONCAT(PlaceKind, N':', PlaceId), N',') FROM JobPortal.JobAudience WHERE JobId = @Job) = N'0:0' THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- V10 the visibility matrix: posters D (diocese D1), P (parish P1), O (organization) x audiences E (Everyone), D1, V1, P1, D2, P4 (a Parish Poster only E, D1, V1,
-- P1: the others are refused, V7) x seekers S1 (P1), S2 (P2, same vicariate), S3 (P3, other vicariate of D1), S4 (P4, other diocese), S5 (no place), S6 (inactive,
-- in P1); every matrix job Open. States (Diocese Poster, Everyone): Draft, Scheduled, Closed by hand, closing date passed, deleted: never visible.
DECLARE @Spec TABLE (Tag varchar(20) NOT NULL PRIMARY KEY, Poster char(1) NOT NULL, Audience varchar(2) NOT NULL, State varchar(10) NOT NULL, JobId int NULL);
INSERT INTO @Spec (Tag, Poster, Audience, State)
SELECT CONCAT(p.Poster, '-', a.Audience), p.Poster, a.Audience, 'Open'
FROM (VALUES ('D'), ('P'), ('O')) AS p (Poster) CROSS JOIN (VALUES ('E'), ('D1'), ('V1'), ('P1'), ('D2'), ('P4')) AS a (Audience)
WHERE NOT (p.Poster = 'P' AND a.Audience IN ('D2', 'P4'));
INSERT INTO @Spec (Tag, Poster, Audience, State) VALUES ('D-E-Draft', 'D', 'E', 'Draft'), ('D-E-Scheduled', 'D', 'E', 'Scheduled'), ('D-E-Closed', 'D', 'E', 'Closed'),
       ('D-E-Passed', 'D', 'E', 'Passed'), ('D-E-Deleted', 'D', 'E', 'Deleted');
DECLARE @Tag varchar(20), @Poster char(1), @Audience varchar(2), @State varchar(10), @Account int, @HiringKind tinyint, @HiringId int, @Title nvarchar(150);
DECLARE spec CURSOR LOCAL FAST_FORWARD FOR SELECT Tag, Poster, Audience, State FROM @Spec;
OPEN spec;
FETCH NEXT FROM spec INTO @Tag, @Poster, @Audience, @State;
WHILE @@FETCH_STATUS = 0
BEGIN
    SELECT @Account = CASE @Poster WHEN 'D' THEN @PD WHEN 'P' THEN @PP ELSE @PO END,
           @HiringKind = CASE @Poster WHEN 'D' THEN 1 WHEN 'P' THEN 2 ELSE 3 END,
           @HiringId = CASE @Poster WHEN 'D' THEN @D1 WHEN 'P' THEN @P1 ELSE @Org END,
           @Places = CASE @Audience WHEN 'E' THEN N'[{"PlaceKind":0,"PlaceId":0}]' WHEN 'D1' THEN CONCAT(N'[{"PlaceKind":1,"PlaceId":', @D1, N'}]')
                                    WHEN 'V1' THEN CONCAT(N'[{"PlaceKind":2,"PlaceId":', @V1, N'}]') WHEN 'P1' THEN CONCAT(N'[{"PlaceKind":3,"PlaceId":', @P1, N'}]')
                                    WHEN 'D2' THEN CONCAT(N'[{"PlaceKind":1,"PlaceId":', @D2, N'}]') ELSE CONCAT(N'[{"PlaceKind":3,"PlaceId":', @P4, N'}]') END,
           @Title = CONCAT(N'JP2 Matrix ', @Tag);
    INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 1, @AccountId = @Account, @HiringKind = @HiringKind, @HiringId = @HiringId, @Title = @Title, @CategoryId = @Category,
         @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'<p>x</p>', @WorkplaceTypeId = 1, @Location = N'Here', @ClosingDate = @Closing, @ApplyMethod = 1, @ResumeMode = 1, @CoverLetterMode = 2;
    SELECT @Job = Result FROM @R; DELETE FROM @R;
    UPDATE @Spec SET JobId = @Job WHERE Tag = @Tag;
    INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @Account, @Id = @Job, @OpenToMovers = 0, @Places = @Places;
    IF @State = 'Scheduled'
    BEGIN
        DECLARE @Later datetime2(3) = DATEADD(DAY, 2, SYSUTCDATETIME());
        INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 6, @AccountId = @Account, @Id = @Job, @PublishAt = @Later;
    END
    ELSE IF @State <> 'Draft'
        INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 6, @AccountId = @Account, @Id = @Job;
    IF @State = 'Closed'
        INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 7, @AccountId = @Account, @Id = @Job;
    IF @State = 'Passed'
        UPDATE JobPortal.Job SET ClosingDate = DATEADD(DAY, -2, CAST(SYSUTCDATETIME() AS date)) WHERE Id = @Job;
    IF @State = 'Deleted'
        UPDATE JobPortal.Job SET IsDeleted = 1 WHERE Id = @Job;
    SELECT @Got = STRING_AGG(Result, ',') FROM @R WHERE Result <> 1;
    IF @Got IS NOT NULL PRINT CONCAT(N'  setup of ', @Tag, N' was refused: ', @Got);
    DELETE FROM @R;
    FETCH NEXT FROM spec INTO @Tag, @Poster, @Audience, @State;
END
CLOSE spec;
DEALLOCATE spec;

DECLARE @Expected TABLE (Seeker char(2) NOT NULL, Tag varchar(20) NOT NULL, PRIMARY KEY (Seeker, Tag));
INSERT INTO @Expected (Seeker, Tag)
SELECT s.Seeker, sp.Tag
FROM @Spec AS sp
JOIN (VALUES ('E', 'S1'), ('E', 'S2'), ('E', 'S3'), ('E', 'S4'), ('E', 'S5'), ('D1', 'S1'), ('D1', 'S2'), ('D1', 'S3'), ('V1', 'S1'), ('V1', 'S2'), ('P1', 'S1'),
             ('D2', 'S4'), ('P4', 'S4')) AS s (Audience, Seeker) ON s.Audience = sp.Audience
WHERE sp.State = 'Open';
DECLARE @Actual TABLE (Seeker char(2) NOT NULL, Tag varchar(20) NOT NULL, PRIMARY KEY (Seeker, Tag));
INSERT INTO @Actual (Seeker, Tag)
SELECT s.Tag, sp.Tag FROM @Seeker AS s CROSS APPLY JobPortal.fn_VisibleJob(s.AccountId) AS v JOIN @Spec AS sp ON sp.JobId = v.JobId;
SELECT @Got = STRING_AGG(CONCAT(N'missing ', Seeker, N'/', Tag), N'; ') FROM (SELECT Seeker, Tag FROM @Expected EXCEPT SELECT Seeker, Tag FROM @Actual) AS m;
SET @Got = CONCAT(@Got, N' ', (SELECT STRING_AGG(CONCAT(N'extra ', Seeker, N'/', Tag), N'; ') FROM (SELECT Seeker, Tag FROM @Actual EXCEPT SELECT Seeker, Tag FROM @Expected) AS x));
SET @Case = CONCAT(N'V10 visibility matrix: ', (SELECT COUNT(1) FROM @Spec), N' jobs x 6 seekers, exactly the expected ', (SELECT COUNT(1) FROM @Expected), N' (seeker, job) pairs visible');
SET @Ok = CASE WHEN NOT EXISTS (SELECT Seeker, Tag FROM @Expected EXCEPT SELECT Seeker, Tag FROM @Actual)
                AND NOT EXISTS (SELECT Seeker, Tag FROM @Actual EXCEPT SELECT Seeker, Tag FROM @Expected)
                AND (SELECT COUNT(1) FROM @Spec WHERE JobId IS NULL) = 0 THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N': ' + ISNULL(@Got, N''); END
SELECT @Got = STRING_AGG(CONCAT(s.Tag, N'=', c.Visible), N', ') WITHIN GROUP (ORDER BY s.Tag) FROM @Seeker AS s CROSS APPLY (SELECT COUNT(1) AS Visible FROM @Actual AS a WHERE a.Seeker = s.Tag) AS c;
PRINT N'  per seeker (visible matrix jobs): ' + @Got;

-- V11 OpenToMovers has no effect on the rule until JP3
UPDATE JobPortal.Job SET OpenToMovers = 1 WHERE Id IN (SELECT JobId FROM @Spec);
SET @Case = N'V11 OpenToMovers on every matrix job: the visible pairs are the same';
SET @Ok = CASE WHEN (SELECT COUNT(1) FROM @Seeker AS s CROSS APPLY JobPortal.fn_VisibleJob(s.AccountId) AS v JOIN @Spec AS sp ON sp.JobId = v.JobId) = (SELECT COUNT(1) FROM @Expected) THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END
UPDATE JobPortal.Job SET OpenToMovers = 0 WHERE Id IN (SELECT JobId FROM @Spec);

-- V12 history: an Open job's change is logged once with the old and new places and flags; saving the same set again is not logged
SET @Job = (SELECT JobId FROM @Spec WHERE Tag = 'D-D1');
SET @Places = CONCAT(N'[{"PlaceKind":3,"PlaceId":', @P2, N'},{"PlaceKind":2,"PlaceId":', @V2, N'}]');
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PD, @Id = @Job, @OpenToMovers = 1, @Places = @Places;
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PD, @Id = @Job, @OpenToMovers = 1, @Places = @Places;
SET @Case = N'V12 Open job: change logged once (old [D1] / new [V2, P2] sorted, flags 0 -> 1, ChangedBy), the same set again not logged';
SET @Ok = CASE WHEN (SELECT STRING_AGG(Result, ',') FROM @R) = N'1,1' AND (SELECT COUNT(1) FROM JobPortal.JobAudienceHistory WHERE JobId = @Job) = 1
                AND EXISTS (SELECT 1 FROM JobPortal.JobAudienceHistory WHERE JobId = @Job AND ChangedBy = @PD AND OldOpenToMovers = 0 AND NewOpenToMovers = 1
                            AND OldPlaces = CONCAT(N'[{"PlaceKind":1,"PlaceId":', @D1, N'}]')
                            AND NewPlaces = CONCAT(N'[{"PlaceKind":2,"PlaceId":', @V2, N'},{"PlaceKind":3,"PlaceId":', @P2, N'}]')) THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- V13 a Scheduled job: only the flag changes, logged; a Draft change is not logged (V6)
SET @Job = (SELECT JobId FROM @Spec WHERE Tag = 'D-E-Scheduled');
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PD, @Id = @Job, @OpenToMovers = 1, @Places = N'[{"PlaceKind":0,"PlaceId":0}]';
SET @Case = N'V13 Scheduled job: a flag-only change is logged (places the same)';
SET @Ok = CASE WHEN (SELECT Result FROM @R) = 1 AND EXISTS (SELECT 1 FROM JobPortal.JobAudienceHistory WHERE JobId = @Job AND OldPlaces = NewPlaces AND OldOpenToMovers = 0 AND NewOpenToMovers = 1) THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- V14 a Closed job (by hand, and by its date): -4, nothing written
SET @Job = (SELECT JobId FROM @Spec WHERE Tag = 'D-E-Closed');
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PD, @Id = @Job, @OpenToMovers = 1, @Places = N'[{"PlaceKind":0,"PlaceId":0}]';
SET @Job = (SELECT JobId FROM @Spec WHERE Tag = 'D-E-Passed');
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PD, @Id = @Job, @OpenToMovers = 1, @Places = N'[{"PlaceKind":0,"PlaceId":0}]';
SET @Case = N'V14 Closed by hand -4, closing date passed -4, no history';
SET @Ok = CASE WHEN (SELECT STRING_AGG(Result, ',') FROM @R) = N'-4,-4'
                AND NOT EXISTS (SELECT 1 FROM JobPortal.JobAudienceHistory AS h JOIN @Spec AS sp ON sp.JobId = h.JobId WHERE sp.Tag IN ('D-E-Closed', 'D-E-Passed')) THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- V15 a deleted job: -1
SET @Job = (SELECT JobId FROM @Spec WHERE Tag = 'D-E-Deleted');
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PD, @Id = @Job, @OpenToMovers = 0, @Places = N'[{"PlaceKind":0,"PlaceId":0}]';
SET @Case = N'V15 deleted job -1';
SET @Ok = CASE WHEN (SELECT Result FROM @R) = -1 THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- V16 duplicate (usp_Job_Manage 9) copies the audience and OpenToMovers into the new Draft
SET @Job = (SELECT JobId FROM @Spec WHERE Tag = 'D-D1');        -- now V2 + P2, OpenToMovers 1 (V12)
DECLARE @D TABLE (Result int, CoverFileName nvarchar(100), DescriptionFileName nvarchar(100), DescriptionFileTitle nvarchar(150));
INSERT INTO @D EXEC JobPortal.usp_Job_Manage @ActionId = 9, @AccountId = @PD, @Id = @Job;
SELECT @Copy = Result FROM @D;
SET @Case = N'V16 duplicate: the copy has the same places and OpenToMovers 1, no history, Draft';
SET @Ok = CASE WHEN @Copy > 0
                AND (SELECT STRING_AGG(CONCAT(PlaceKind, N':', PlaceId), N',') WITHIN GROUP (ORDER BY PlaceKind, PlaceId) FROM JobPortal.JobAudience WHERE JobId = @Copy)
                  = (SELECT STRING_AGG(CONCAT(PlaceKind, N':', PlaceId), N',') WITHIN GROUP (ORDER BY PlaceKind, PlaceId) FROM JobPortal.JobAudience WHERE JobId = @Job)
                AND (SELECT OpenToMovers FROM JobPortal.Job WHERE Id = @Copy) = 1 AND (SELECT Status FROM JobPortal.Job WHERE Id = @Copy) = 1
                AND NOT EXISTS (SELECT 1 FROM JobPortal.JobAudienceHistory WHERE JobId = @Copy) THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- V17 the Organization Poster may choose any live place, mixed kinds (diocese, vicariate, parish of different dioceses)
SET @Job = (SELECT JobId FROM @Spec WHERE Tag = 'O-E');
SET @Places = CONCAT(N'[{"PlaceKind":1,"PlaceId":', @D2, N'},{"PlaceKind":2,"PlaceId":', @V1, N'},{"PlaceKind":3,"PlaceId":', @P3, N'}]');
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PO, @Id = @Job, @OpenToMovers = 0, @Places = @Places;
SET @Case = N'V17 Organization Poster: D2 + V1 + P3 saved 1; S1, S2 (V1), S3 (P3), S4 (D2) see it, S5 no longer';
SET @Ok = CASE WHEN (SELECT Result FROM @R) = 1
                AND (SELECT STRING_AGG(CAST(s.Tag AS nvarchar(2)), N',') WITHIN GROUP (ORDER BY s.Tag) FROM @Seeker AS s WHERE EXISTS (SELECT 1 FROM JobPortal.fn_VisibleJob(s.AccountId) AS v WHERE v.JobId = @Job)) = N'S1,S2,S3,S4'
           THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- V18 to V20 the place picker (ActionId 3), printed
PRINT N'V18 picker of the Parish Poster (expected: exactly its diocese; its vicariate with the diocese as parent; its parish with "vicariate, diocese"; totals 1, 1, 1; a search that misses: 0):';
EXEC JobPortal.usp_JobAudience_Manage @ActionId = 3, @AccountId = @PP, @PlaceKind = 1;
EXEC JobPortal.usp_JobAudience_Manage @ActionId = 3, @AccountId = @PP, @PlaceKind = 2;
EXEC JobPortal.usp_JobAudience_Manage @ActionId = 3, @AccountId = @PP, @PlaceKind = 3;
EXEC JobPortal.usp_JobAudience_Manage @ActionId = 3, @AccountId = @PP, @PlaceKind = 3, @Search = N'zzzz no such parish';
PRINT N'V19 picker of the Diocese Poster (expected: dioceses page 1 of 5 sorted by name with the total of live dioceses; vicariates of D1 page 1; parishes of D2 searched "St" page 2):';
EXEC JobPortal.usp_JobAudience_Manage @ActionId = 3, @AccountId = @PD, @PlaceKind = 1, @PageNumber = 1, @PageSize = 5;
EXEC JobPortal.usp_JobAudience_Manage @ActionId = 3, @AccountId = @PD, @PlaceKind = 2, @DioceseId = @D1, @PageNumber = 1, @PageSize = 5;
EXEC JobPortal.usp_JobAudience_Manage @ActionId = 3, @AccountId = @PD, @PlaceKind = 3, @DioceseId = @D2, @Search = N'St', @PageNumber = 2, @PageSize = 5;
PRINT N'V20 picker: wildcard search "%" escaped (expected total 0 unless a name starts with %); a Job Seeker (expected empty, total 0):';
EXEC JobPortal.usp_JobAudience_Manage @ActionId = 3, @AccountId = @PO, @PlaceKind = 3, @Search = N'%';
EXEC JobPortal.usp_JobAudience_Manage @ActionId = 3, @AccountId = @S1, @PlaceKind = 1;
SET @Pass += 3; PRINT N'PASS V18 to V20 the picker runs for each poster kind (result sets above, read in TEST.md)';

-- V21 an inactive account sees nothing (fn_AccountCurrent), checked again apart from the matrix
SET @Case = N'V21 inactive account S6 (in P1, where S1 sees jobs): no visible job';
SET @Ok = CASE WHEN NOT EXISTS (SELECT 1 FROM @Seeker AS s CROSS APPLY JobPortal.fn_VisibleJob(s.AccountId) AS v WHERE s.Tag = 'S6')
                AND EXISTS (SELECT 1 FROM @Seeker AS s CROSS APPLY JobPortal.fn_VisibleJob(s.AccountId) AS v WHERE s.Tag = 'S1') THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- Plan check of fn_VisibleJob: 3,000 more Open jobs (rolled back), a third Everyone, the rest spread over 300 other parish ids and 30 other diocese ids
;WITH n AS (SELECT TOP (3000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b)
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate, PublishAt, Status, CreatedBy)
SELECT 1, @D1, 1, @D1, N'Plan', CONCAT(N'JP2 Plan ', i), @Category, 1, N'<p>x</p>', 1, N'Here', @Closing, SYSUTCDATETIME(), 2, @PD FROM n;
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId)
SELECT j.Id, CASE WHEN j.Id % 3 = 0 THEN 0 WHEN j.Id % 3 = 1 THEN 3 ELSE 1 END,
       CASE WHEN j.Id % 3 = 0 THEN 0 WHEN j.Id % 3 = 1 THEN 1000000 + j.Id % 300 ELSE 2000000 + j.Id % 30 END
FROM JobPortal.Job AS j WHERE j.Title LIKE N'JP2 Plan %';
DECLARE @PlanJobs int = (SELECT COUNT(1) FROM JobPortal.Job), @PlanAudience int = (SELECT COUNT(1) FROM JobPortal.JobAudience);
PRINT CONCAT(N'Plan rows: ', @PlanJobs, N' jobs, ', @PlanAudience, N' audience rows');
DECLARE @Start datetime2(7), @Visible int;
SET STATISTICS IO ON;
SET @Start = SYSDATETIME();
SELECT @Visible = COUNT(1) FROM JobPortal.fn_VisibleJob(@S1);
PRINT N'fn_VisibleJob(S1) actual plan (expected: Index Seek on IX_JobAudience_Place for the account''s places, PK seeks of Account and UserDetails):';
SET STATISTICS PROFILE ON;
SELECT COUNT(1) AS Visible FROM JobPortal.fn_VisibleJob(@S1);
SET STATISTICS PROFILE OFF;
PRINT CONCAT(N'fn_VisibleJob(S1): ', @Visible, N' visible jobs, ', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), N' ms');
SET @Start = SYSDATETIME();
EXEC JobPortal.usp_JobAudience_Manage @ActionId = 3, @AccountId = @PD, @PlaceKind = 3, @PageNumber = 37, @PageSize = 20;
PRINT CONCAT(N'Picker, every main parish, page 37 of 20: ', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), N' ms');
SET @Start = SYSDATETIME();
EXEC JobPortal.usp_JobAudience_Manage @ActionId = 3, @AccountId = @PD, @PlaceKind = 3, @Search = N'Sacred', @PageNumber = 1, @PageSize = 20;
PRINT CONCAT(N'Picker, parishes "Sacred", page 1 of 20: ', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), N' ms');
SET STATISTICS IO OFF;

-- V22 an unknown ActionId THROWs (the THROW dooms the transaction, so it is rolled back after it)
BEGIN TRY
    EXEC JobPortal.usp_JobAudience_Manage @ActionId = 5, @AccountId = @PD;
    SET @Fail += 1; PRINT N'FAIL V22 usp_JobAudience_Manage unknown ActionId THROWs';
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() = 50001 BEGIN SET @Pass += 1; PRINT N'PASS V22 usp_JobAudience_Manage unknown ActionId THROWs 50001'; END
    ELSE BEGIN SET @Fail += 1; PRINT N'FAIL V22 usp_JobAudience_Manage unknown ActionId: ' + ERROR_MESSAGE(); END
END CATCH

IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
PRINT CONCAT(N'db-test-696: ', @Pass, N' passed, ', @Fail, N' failed (rolled back).');
IF @Fail > 0 THROW 50000, N'db-test-696 failed.', 1;
