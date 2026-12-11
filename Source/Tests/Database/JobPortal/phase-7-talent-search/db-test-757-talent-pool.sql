-- Database test of scripts 757 and 761 (Job Portal JP7 speed pass: JobPortal.TalentPool, its two triggers, the fill, the kind-10 mail stamp).
-- Cases P1 to P6 of .claude/phases/JobPortal/phase-7-talent-search/TEST.md. Fictional rows (e-mails at example.invalid, organization ids 990861 to 990869) inside
-- one transaction that is rolled back at the end. fn_TalentPoolReach against fn_TalentReach on the reach matrix: db-test-750-talent-reach.sql M4.
-- Run: sqlcmd -C -I -b -i db-test-757-talent-pool.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(300), @Ok bit, @Got nvarchar(max);
DECLARE @Now datetime2(3) = SYSUTCDATETIME();
DECLARE @D int = (SELECT TOP (1) d.Id FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 ORDER BY d.Id);

-- P1 an account insert adds its pool row (not listed until Open to Work); a Poster account is never a seeker
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp7-p-s1@example.invalid', 3, 990861, N'Pia', N'Pool', 3, 1, @D, 990869, N'JP7 Pool', 1, 1, @Now),
       (N'jp7-p-pa@example.invalid', 3, 990862, N'Pat', N'Poster', 2, 4, NULL, 990862, N'JP7 Pool Org', 1, 1, @Now);
DECLARE @S1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-p-s1@example.invalid'), @PA int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-p-pa@example.invalid');
SELECT @Got = STRING_AGG(CONCAT(p.FirstName, N':', p.DioceseId, N':', CAST(p.IsSeekerOk AS int), N':', CAST(p.OpenToWork AS int)), N',') WITHIN GROUP (ORDER BY p.AccountId)
FROM JobPortal.TalentPool AS p WHERE p.AccountId IN (@S1, @PA);
SET @Case = N'P1 an account insert writes its pool row (seeker ok, Open to Work off); a Poster account is not a seeker';
SET @Ok = CASE WHEN @Got = CONCAT(N'Pia:', @D, N':1:0,Pat::0:0') THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- P2 Open to Work through the preference save (usp_Preference_Manage 2): on, then off, then on; OpenToWorkSince follows the save
DECLARE @R TABLE (Result int);
INSERT INTO @R EXEC JobPortal.usp_Preference_Manage @ActionId = 2, @AccountId = @S1, @OpenToWork = 1, @EmploymentTypeIds = N'[]', @WorkplaceTypeIds = N'[]', @Places = N'[]';
SET @Got = (SELECT CONCAT(CAST(OpenToWork AS int), N':', CASE WHEN OpenToWorkSince IS NOT NULL THEN N'since' END) FROM JobPortal.TalentPool WHERE AccountId = @S1);
INSERT INTO @R EXEC JobPortal.usp_Preference_Manage @ActionId = 2, @AccountId = @S1, @OpenToWork = 0, @EmploymentTypeIds = N'[]', @WorkplaceTypeIds = N'[]', @Places = N'[]';
SET @Got = CONCAT(@Got, N'|', (SELECT CAST(OpenToWork AS int) FROM JobPortal.TalentPool WHERE AccountId = @S1));
INSERT INTO @R EXEC JobPortal.usp_Preference_Manage @ActionId = 2, @AccountId = @S1, @OpenToWork = 1, @EmploymentTypeIds = N'[]', @WorkplaceTypeIds = N'[]', @Places = N'[]';
SET @Got = CONCAT(@Got, N'|', (SELECT CAST(OpenToWork AS int) FROM JobPortal.TalentPool WHERE AccountId = @S1), N'|', (SELECT STRING_AGG(CONCAT(Result, N''), N',') FROM @R));
SET @Case = N'P2 the preference save keeps the pool in step in its own transaction: on (with since), off, on';
SET @Ok = CASE WHEN @Got = N'1:since|0|1|1,1,1' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- P3 the account refresh: not adult, inactive, a role change and a move each change the pool row at once; a LastSignInAt-only update changes nothing
UPDATE JobPortal.Account SET IsAdult = 0 WHERE Id = @S1;
SET @Got = (SELECT CAST(IsSeekerOk AS int) FROM JobPortal.TalentPool WHERE AccountId = @S1);
UPDATE JobPortal.Account SET IsAdult = 1, IsActive = 0 WHERE Id = @S1;
SET @Got = CONCAT(@Got, (SELECT CAST(IsSeekerOk AS int) FROM JobPortal.TalentPool WHERE AccountId = @S1));
UPDATE JobPortal.Account SET IsActive = 1, PortalRole = 4, OrganizationId = 990863 WHERE Id = @S1;
SET @Got = CONCAT(@Got, (SELECT CAST(IsSeekerOk AS int) FROM JobPortal.TalentPool WHERE AccountId = @S1));
UPDATE JobPortal.Account SET PortalRole = 1, DioceseId = NULL, FirstName = N'Pina' WHERE Id = @S1;
SET @Got = CONCAT(@Got, N'|', (SELECT CONCAT(CAST(IsSeekerOk AS int), N':', ISNULL(DioceseId, 0), N':', FirstName) FROM JobPortal.TalentPool WHERE AccountId = @S1));
UPDATE JobPortal.TalentPool SET FirstName = N'Marker' WHERE AccountId = @S1;
UPDATE JobPortal.Account SET LastSignInAt = SYSUTCDATETIME() WHERE Id = @S1;
SET @Got = CONCAT(@Got, N'|', (SELECT FirstName FROM JobPortal.TalentPool WHERE AccountId = @S1));
SET @Case = N'P3 the account refresh: not adult 0, inactive 0, a Poster role 0, back to a seeker with a new place and name; a sign-in stamp alone does not touch the pool';
SET @Ok = CASE WHEN @Got = N'000|1:0:Pina|Marker' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- P4 a deleted preference row clears Open to Work; deleting the account removes the pool row (cascade)
DELETE FROM JobPortal.Preference WHERE AccountId = @S1;
SET @Got = (SELECT CAST(OpenToWork AS int) FROM JobPortal.TalentPool WHERE AccountId = @S1);
DELETE FROM JobPortal.Account WHERE Id = @S1;
SET @Got = CONCAT(@Got, N'|', (SELECT COUNT(1) FROM JobPortal.TalentPool WHERE AccountId = @S1));
SET @Case = N'P4 a deleted preference clears Open to Work; the account delete removes the pool row';
SET @Ok = CASE WHEN @Got = N'0|0' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- P6 (761) a person who stops being listed: the unread, unmailed kind-10 notices are stamped (the mail digest skips them); other kinds and read ones untouched
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp7-p-s2@example.invalid', 3, 990864, N'Pol', N'Mail', 3, 1, @D, 990869, N'JP7 Pool', 1, 1, @Now),
       (N'jp7-p-s3@example.invalid', 3, 990865, N'Pru', N'Mail', 3, 1, @D, 990869, N'JP7 Pool', 1, 1, @Now);
DECLARE @S2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-p-s2@example.invalid'), @S3 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-p-s3@example.invalid');
INSERT INTO JobPortal.Preference (AccountId, OpenToWork, CreatedAt) VALUES (@S2, 1, @Now), (@S3, 1, @Now);
INSERT INTO JobPortal.Notice (AccountId, Kind, [Count], CreatedAt, ReadAt) VALUES (@S2, 10, 1, @Now, NULL), (@S2, 10, 1, @Now, @Now), (@S2, 9, 1, @Now, NULL), (@S3, 10, 1, @Now, NULL);
UPDATE JobPortal.Preference SET OpenToWork = 0, UpdatedAt = @Now WHERE AccountId = @S2;        -- Open to Work off
UPDATE JobPortal.Account SET IsAdult = 0 WHERE Id = @S3;                                         -- not adult at the refresh
SELECT @Got = STRING_AGG(CONCAT(CASE WHEN AccountId = @S2 THEN N'S2' ELSE N'S3' END, N':', Kind, N':', CASE WHEN ReadAt IS NULL THEN N'unread' ELSE N'read' END, N':',
                                CASE WHEN MailedAt IS NULL THEN N'mailable' ELSE N'stamped' END), N',') WITHIN GROUP (ORDER BY AccountId, Kind, ReadAt)
FROM JobPortal.Notice WHERE AccountId IN (@S2, @S3);
SET @Case = N'P6 Open to Work off or not adult: the unread kind-10 notices are stamped out of the digest; kind 9 and read notices untouched';
SET @Ok = CASE WHEN @Got = N'S2:9:unread:mailable,S2:10:unread:stamped,S2:10:read:mailable,S3:10:unread:stamped' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- P5 the pool equals its definition for every account of the database (the fill and the triggers agree)
SELECT @Got = CONCAT(COUNT(1), N'') FROM JobPortal.Account AS a
LEFT JOIN JobPortal.Preference AS pr ON pr.AccountId = a.Id
LEFT JOIN JobPortal.TalentPool AS p ON p.AccountId = a.Id
WHERE p.AccountId IS NULL OR p.FirstName <> a.FirstName OR p.LastName <> a.LastName OR ISNULL(p.DioceseId, -1) <> ISNULL(a.DioceseId, -1)
   OR ISNULL(p.VicariateId, -1) <> ISNULL(a.VicariateId, -1) OR ISNULL(p.ParishId, -1) <> ISNULL(a.ParishId, -1)
   OR p.IsSeekerOk <> CAST(CASE WHEN a.PortalRole = 1 AND a.IsActive = 1 AND a.IsAdult = 1 THEN 1 ELSE 0 END AS bit) OR p.OpenToWork <> ISNULL(pr.OpenToWork, 0);
SET @Case = N'P5 every account of the database has its pool row with the same names, places, seeker flag and Open to Work';
SET @Ok = CASE WHEN @Got = N'0' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

ROLLBACK TRANSACTION;
PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
IF @Fail > 0 THROW 50000, N'db-test-757-talent-pool failed.', 1;
