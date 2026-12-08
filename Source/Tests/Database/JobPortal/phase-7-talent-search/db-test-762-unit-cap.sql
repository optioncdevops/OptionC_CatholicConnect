-- Database test of script 762 (Job Portal JP7: the per-unit profile cap of JobPortal.usp_TalentSearch_Manage 3, owner decision 2026-12-07, PHASE.md D7-9).
-- Cases U1 to U5 of .claude/phases/JobPortal/phase-7-talent-search/TEST.md. Fictional rows (e-mails at example.invalid, organization ids 990861 to 990863, source
-- ids 990861 to 990869) inside one transaction that is rolled back at the end. An answered profile returns several result sets, which INSERT ... EXEC cannot
-- take: its success is checked through TalentView; every refusal answers the Result only and is checked here. The caps are set low by parameter.
-- Run: sqlcmd -C -I -b -i db-test-762-unit-cap.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(300), @Ok bit, @Got nvarchar(max);
DECLARE @Now datetime2(3) = SYSUTCDATETIME();
DECLARE @R TABLE (Seq int IDENTITY (1, 1) PRIMARY KEY, Result int);
DECLARE @D int = (SELECT TOP (1) d.Id FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 ORDER BY d.Id);

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp7-c-p1@example.invalid', 3, 990861, N'Una', N'PosterC', 2, 4, NULL, 990861, N'JP7 Org C1', 1, 1, @Now),
       (N'jp7-c-p2@example.invalid', 3, 990862, N'Vic', N'PosterC', 2, 4, NULL, 990861, N'JP7 Org C1', 1, 1, @Now),
       (N'jp7-c-p3@example.invalid', 3, 990863, N'Wes', N'PosterC', 2, 4, NULL, 990862, N'JP7 Org C2', 1, 1, @Now),
       (N'jp7-c-s1@example.invalid', 3, 990864, N'Xia', N'SeekerC', 3, 1, @D, 990863, N'JP7 Seekers C', 1, 1, @Now),
       (N'jp7-c-s2@example.invalid', 3, 990865, N'Yan', N'SeekerC', 3, 1, @D, 990863, N'JP7 Seekers C', 1, 1, @Now),
       (N'jp7-c-s3@example.invalid', 3, 990866, N'Zoe', N'SeekerC', 3, 1, @D, 990863, N'JP7 Seekers C', 1, 1, @Now),
       (N'jp7-c-s4@example.invalid', 3, 990867, N'Abe', N'SeekerC', 3, 1, NULL, 990863, N'JP7 Seekers C', 1, 1, @Now);
DECLARE @P1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-c-p1@example.invalid'), @P2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-c-p2@example.invalid'),
        @P3 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-c-p3@example.invalid'),
        @S1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-c-s1@example.invalid'), @S2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-c-s2@example.invalid'),
        @S3 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-c-s3@example.invalid'), @S4 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-c-s4@example.invalid');
INSERT INTO JobPortal.Preference (AccountId, OpenToWork, CreatedAt) VALUES (@S1, 1, @Now), (@S2, 1, @Now), (@S3, 1, @Now), (@S4, 1, @Now);

-- U1 an opening records the poster's unit (organization 3, 990861) on its TalentView row
PRINT N'(output of the answered profiles follows)';
EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 3, @AccountId = @P1, @Id = @S1, @UnitViewsMax = 2;
SELECT @Got = CONCAT(v.UnitKind, N'|', v.UnitId, N'|', v.ViewCount) FROM JobPortal.TalentView AS v WHERE v.PosterAccountId = @P1 AND v.SeekerAccountId = @S1;
SET @Case = N'U1 the opening writes the poster''s unit on TalentView';
SET @Ok = CASE WHEN @Got = N'3|990861|1' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- U2 a unit cap of 2: the second poster of the unit opens S2 (2 people), then a third person is refused -14 for both posters with nothing written; a person
-- the unit already opened is free, also for the other poster (P2 opens S1 for the first time); at the cap an id out of reach (S4: no place) and an unknown id
-- answer -14 too (the cap before the reach)
EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 3, @AccountId = @P2, @Id = @S2, @UnitViewsMax = 2;
INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 3, @AccountId = @P1, @Id = @S3, @UnitViewsMax = 2;
INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 3, @AccountId = @P2, @Id = @S3, @UnitViewsMax = 2;
INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 3, @AccountId = @P1, @Id = @S4, @UnitViewsMax = 2;
INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 3, @AccountId = @P1, @Id = -5, @UnitViewsMax = 2;
EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 3, @AccountId = @P2, @Id = @S1, @UnitViewsMax = 2;
EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 3, @AccountId = @P1, @Id = @S1, @UnitViewsMax = 2;
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R; DELETE FROM @R;
SET @Got = CONCAT(@Got, N'|', (SELECT COUNT(1) FROM JobPortal.TalentView WHERE PosterAccountId IN (@P1, @P2)), N'|',
                  (SELECT COUNT(1) FROM JobPortal.TalentView WHERE SeekerAccountId = @S3), N'|',
                  (SELECT ViewCount FROM JobPortal.TalentView WHERE PosterAccountId = @P1 AND SeekerAccountId = @S1));
SET @Case = N'U2 a unit cap of 2 shared by two posters: a third person -14 for both, cap before reach, nothing written; a person the unit opened is free';
SET @Ok = CASE WHEN @Got = N'-14,-14,-14,-14|3|0|2' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- U3 another unit is not counted: P3 (organization 990862) opens S3 at the same cap of 2
EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 3, @AccountId = @P3, @Id = @S3, @UnitViewsMax = 2;
SET @Got = CONCAT((SELECT COUNT(1) FROM JobPortal.TalentView WHERE PosterAccountId = @P3 AND SeekerAccountId = @S3 AND UnitKind = 3 AND UnitId = 990862), N'');
SET @Case = N'U3 the cap counts per unit: another unit opens a third person';
SET @Ok = CASE WHEN @Got = N'1' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- U4 the account cap comes first: P1 at both caps (account 1, unit 2) answers -10 for a new person
INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 3, @AccountId = @P1, @Id = @S3, @ViewsMax = 1, @UnitViewsMax = 2;
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R; DELETE FROM @R;
SET @Case = N'U4 at both caps the account cap answers first (-10)';
SET @Ok = CASE WHEN @Got = N'-10' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- U5 the window: the unit's openings older than 24 hours do not count, so P1 opens S3 at the cap of 2
UPDATE JobPortal.TalentView SET LastViewedAt = DATEADD(HOUR, -25, @Now) WHERE PosterAccountId IN (@P1, @P2);
EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 3, @AccountId = @P1, @Id = @S3, @UnitViewsMax = 2;
SET @Got = CONCAT((SELECT COUNT(1) FROM JobPortal.TalentView WHERE PosterAccountId = @P1 AND SeekerAccountId = @S3), N'');
SET @Case = N'U5 openings older than the window do not count for the unit';
SET @Ok = CASE WHEN @Got = N'1' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

ROLLBACK TRANSACTION;

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
IF @Fail > 0 THROW 50000, N'db-test-762-unit-cap failed.', 1;
