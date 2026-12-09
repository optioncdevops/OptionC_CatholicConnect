-- Database test of script 751 (Job Portal JP7: JobPortal.usp_TalentSearch_Manage).
-- Cases S1 to S4 of .claude/phases/JobPortal/phase-7-talent-search/TEST.md. Fictional rows (e-mails at example.invalid, organization ids 990741 to 990749) inside
-- one transaction that is rolled back at the end. The filters, the search and a profile that is answered return several result sets, which INSERT ... EXEC
-- cannot take: their success is checked through their effects (TalentView) and by the end-to-end script (e2e-phase7.ps1: the rows, filters and sorts); every
-- refusal answers the Result only and is checked here.
-- Run: sqlcmd -C -I -b -i db-test-751-talent-search.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(300), @Ok bit, @Got nvarchar(max);
DECLARE @Now datetime2(3) = SYSUTCDATETIME();
DECLARE @R TABLE (Seq int IDENTITY (1, 1) PRIMARY KEY, Result int);
DECLARE @P1 int, @V1 int, @D1 int, @D2 int, @Skill int = (SELECT MIN(Id) FROM JobPortal.Skill);
SELECT TOP (1) @P1 = p.Id, @V1 = p.VicariateId, @D1 = p.DioceseId FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL AND p.VicariateId IS NOT NULL ORDER BY p.Id;
SELECT TOP (1) @D2 = d.Id FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 AND d.Id <> @D1 ORDER BY d.Id;

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, VicariateId, ParishId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp7-s-op@example.invalid', 3, 990741, N'Otto', N'Org', 2, 4, NULL, NULL, NULL, 990741, N'JP7 S Org', 1, 1, @Now),
       (N'jp7-s-pp@example.invalid', 3, 990742, N'Pam', N'Parish', 2, 3, @D1, @V1, @P1, NULL, NULL, 1, 1, @Now),
       (N'jp7-s-s1@example.invalid', 3, 990743, N'Sam', N'One', 3, 1, @D1, @V1, @P1, NULL, NULL, 1, 1, @Now),
       (N'jp7-s-s2@example.invalid', 3, 990744, N'Sue', N'Two', 3, 1, @D1, @V1, @P1, NULL, NULL, 1, 1, @Now);
DECLARE @OP int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-s-op@example.invalid'), @PP int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-s-pp@example.invalid'),
        @S1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-s-s1@example.invalid'), @S2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-s-s2@example.invalid');
INSERT INTO JobPortal.Preference (AccountId, OpenToWork, CreatedAt) VALUES (@S1, 1, @Now), (@S2, 1, @Now);

-- S1 a Job Seeker or an unknown account: -2 on the filters, the search and the profile
INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 1, @AccountId = @S1;
INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @S1;
INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 3, @AccountId = @S1, @Id = @S2;
INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = -1;
SET @Case = N'S1 not a current Poster: -2 on actions 1, 2, 3 (a Job Seeker and an unknown account)';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-2,-2,-2,-2' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- S2 every refused filter answers -3: a kind without an id, an id without a kind, kind 0 (Everyone is not a filter), kind 4, a place a Parish Poster may not
-- choose (another diocese), 6 skills, an unknown skill, a decimal id, an object, a malformed list, an unknown employment type, an unknown workplace type, a list
-- over 200 characters
INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @PlaceKind = 1;
INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @PlaceId = @D1;
INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @PlaceKind = 0, @PlaceId = 0;
INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @PlaceKind = 4, @PlaceId = @D1;
INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @PP, @PlaceKind = 1, @PlaceId = @D2;
DECLARE @Six nvarchar(max) = (SELECT CONCAT(N'[', STRING_AGG(CONCAT(x.Id, N''), N','), N']') FROM (SELECT TOP (6) Id FROM JobPortal.Skill ORDER BY Id) AS x);
INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @SkillIds = @Six;
INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @SkillIds = N'[999999999]';
INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @SkillIds = N'[1.5]';
INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @SkillIds = N'{"a":1}';
INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @SkillIds = N'[1,';
INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @EmploymentTypeIds = N'[99]';
INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @WorkplaceTypeIds = N'[9]';
DECLARE @Long nvarchar(max) = N'[' + REPLICATE(CAST(N'1,' AS nvarchar(max)), 120) + N'1]';
INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @EmploymentTypeIds = @Long;
SET @Case = N'S2 every refused filter of the search answers -3 (13 cases)';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-3,-3,-3,-3,-3,-3,-3,-3,-3,-3,-3,-3,-3' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- S2b (759) the scraping guard: a page past the first 1,000 rows answers -13 (page 51 of 20, page 2 of 501 is refused by the validator first); page 50 of 20 is
-- allowed (answered with several result sets: checked by its effect, no error)
INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @PageNumber = 51, @PageSize = 20;
INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @PageNumber = 2, @PageSize = 501, @SearchMaxRows = 1000;
SET @Case = N'S2b a page past 1,000 rows answers -13';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-13,-13' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- S3 the profile: the first opening writes TalentView (1), re-opening counts (2); with a cap of 1 another person is -10 and nothing written, re-opening the first
-- is free; an opening older than the window does not count; the clean-up deletes at most 50 of the poster's rows older than 180 days
PRINT N'(S3 output of the answered profiles follows)';
EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 3, @AccountId = @OP, @Id = @S1;
EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 3, @AccountId = @OP, @Id = @S1;
SELECT @Got = CONCAT(v.ViewCount, N'|', CASE WHEN v.LastViewedAt >= v.FirstViewedAt THEN N'times' ELSE N'bad' END) FROM JobPortal.TalentView AS v WHERE v.PosterAccountId = @OP AND v.SeekerAccountId = @S1;
INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 3, @AccountId = @OP, @Id = @S2, @ViewsMax = 1;
EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 3, @AccountId = @OP, @Id = @S1, @ViewsMax = 1;
SET @Got = CONCAT(@Got, N'|', (SELECT MAX(Result) FROM @R), N'|', (SELECT COUNT(1) FROM JobPortal.TalentView WHERE PosterAccountId = @OP),
                  N'|', (SELECT ViewCount FROM JobPortal.TalentView WHERE PosterAccountId = @OP AND SeekerAccountId = @S1)); DELETE FROM @R;
UPDATE JobPortal.TalentView SET LastViewedAt = DATEADD(HOUR, -25, @Now) WHERE PosterAccountId = @OP AND SeekerAccountId = @S1;
EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 3, @AccountId = @OP, @Id = @S2, @ViewsMax = 1;
SET @Got = CONCAT(@Got, N'|', (SELECT COUNT(1) FROM JobPortal.TalentView WHERE PosterAccountId = @OP));
SET @Case = N'S3a TalentView written and counted; the cap of 1 refuses another person -10 with nothing written; re-opening is free; a view outside the window does not count';
SET @Ok = CASE WHEN @Got = N'2|times|-10|1|3|2' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- S3c (759) the cap is checked before the reach: with the cap of 1 reached (S1 opened inside the window above), an id out of reach and an unknown id answer -10
UPDATE JobPortal.TalentView SET LastViewedAt = @Now WHERE PosterAccountId = @OP AND SeekerAccountId = @S1;
INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 3, @AccountId = @OP, @Id = -5, @ViewsMax = 1;
INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 3, @AccountId = @OP, @Id = @PP, @ViewsMax = 2;
INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 3, @AccountId = @OP, @Id = @PP, @ViewsMax = 5;
SET @Case = N'S3c the cap first: at the cap any id answers -10; under the cap an id out of reach answers -1';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-10,-10,-1' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- 60 old rows of the poster (fictional people), then one opening: 50 deleted, 10 left
;WITH n AS (SELECT TOP (60) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k FROM sys.all_columns)
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
SELECT CONCAT(N'jp7-s-old', k, N'@example.invalid'), 3, 990800 + k, N'Old', CONCAT(N'Person', k), 3, 1, 990749, N'JP7 Old', 1, 1, @Now FROM n;
INSERT INTO JobPortal.TalentView (PosterAccountId, SeekerAccountId, FirstViewedAt, LastViewedAt, ViewCount)
SELECT @OP, a.Id, DATEADD(DAY, -200, @Now), DATEADD(DAY, -190, @Now), 1 FROM JobPortal.Account AS a WHERE a.Email LIKE N'jp7-s-old%@example.invalid';
EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 3, @AccountId = @OP, @Id = @S1;
SET @Got = CONCAT((SELECT COUNT(1) FROM JobPortal.TalentView WHERE PosterAccountId = @OP AND LastViewedAt < DATEADD(DAY, -180, @Now)), N'|',
                  (SELECT COUNT(1) FROM JobPortal.TalentView WHERE PosterAccountId = @OP));
SET @Case = N'S3b the bounded clean-up: of 60 rows older than 180 days, 50 are deleted per opening (10 left; 2 recent rows kept)';
SET @Ok = CASE WHEN @Got = N'10|12' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

ROLLBACK TRANSACTION;

-- S4 an unknown ActionId of a Poster: THROW 50001 (outside the transaction, which the error would doom; a committed Poster removed at once)
SET @Got = NULL;
BEGIN TRANSACTION;
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp7-s-op4@example.invalid', 3, 990748, N'Otto', N'Four', 2, 4, 990748, N'JP7 S4 Org', 1, 1, SYSUTCDATETIME());
DECLARE @OP4 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-s-op4@example.invalid');
COMMIT TRANSACTION;
BEGIN TRY
    EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 4, @AccountId = @OP4;
END TRY
BEGIN CATCH
    SET @Got = CONCAT(ERROR_NUMBER(), N'');
END CATCH
DELETE FROM JobPortal.Account WHERE Id = @OP4;
SET @Case = N'S4 unknown ActionId 4 of a Poster: THROW 50001';
SET @Ok = CASE WHEN @Got = N'50001' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
IF @Fail > 0 THROW 50000, N'db-test-751-talent-search failed.', 1;
