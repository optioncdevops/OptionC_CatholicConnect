-- Port of phase-2-visibility/db-test-697-review-fixes.sql to the group contract of script 771 (JP8): the same cases, unchanged except that every save
-- (usp_JobAudience_Manage 2) also sends @Groups = N'[]' (no group limit; a missing list is refused -6 since 771, never read as "no groups").
-- The original file is kept as the test of the JP2 contract (since 771 its saves answer -6).
-- Database test of script 697 (Job Portal JP2 review fixes: JobPortal.fn_AudiencePlaceAllowed, usp_JobAudience_Manage 2 and usp_Job_Manage 6, 8, 9 re-created).
-- Cases W1 to W9 of .claude/phases/JobPortal/phase-2-visibility/TEST.md. Fictional rows (e-mails at example.invalid, jobs titled "JP2R ...") and every change to
-- dbo rows (a vicariate or parish marked deleted, a parish made a mission parish) happen inside one transaction that is rolled back at the end, so nothing stays.
-- Run: sqlcmd -C -I -b -i db-test-697-review-fixes.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(300), @Ok bit, @Got nvarchar(max), @Big nvarchar(max);
DECLARE @R TABLE (Result int);
DECLARE @D1 int, @V1 int, @P1 int, @P2 int, @P3 int, @PN int, @DN int, @PX int;

-- the places: a vicariate with three live main parishes in a live diocese; a live main parish without a vicariate (PN in DN); another parish PX to delete later
SELECT TOP (1) @D1 = v.DioceseId, @V1 = v.Id
FROM dbo.Vicariate AS v
JOIN dbo.Diocese AS d ON d.Id = v.DioceseId AND d.IsDeleted = 0
WHERE v.IsDeleted = 0 AND (SELECT COUNT(1) FROM dbo.Parish AS p WHERE p.VicariateId = v.Id AND p.IsDeleted = 0 AND p.MainParishId IS NULL) >= 3
ORDER BY v.Id;
SELECT TOP (1) @P1 = Id FROM dbo.Parish WHERE VicariateId = @V1 AND IsDeleted = 0 AND MainParishId IS NULL ORDER BY Id;
SELECT TOP (1) @P2 = Id FROM dbo.Parish WHERE VicariateId = @V1 AND IsDeleted = 0 AND MainParishId IS NULL AND Id > @P1 ORDER BY Id;
SELECT TOP (1) @P3 = Id FROM dbo.Parish WHERE VicariateId = @V1 AND IsDeleted = 0 AND MainParishId IS NULL AND Id > @P2 ORDER BY Id;
SELECT TOP (1) @PN = p.Id, @DN = p.DioceseId FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL AND p.VicariateId IS NULL ORDER BY p.Id;
SELECT TOP (1) @PX = p.Id FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL AND p.DioceseId = @DN AND p.Id <> @PN ORDER BY p.Id;
PRINT CONCAT(N'Places: D1 ', @D1, N' V1 ', @V1, N' (P1 ', @P1, N', P2 ', @P2, N', P3 ', @P3, N'); no vicariate: PN ', @PN, N' in DN ', @DN, N'; PX ', @PX);

-- accounts: a Diocese Poster of D1, a Parish Poster of PN (no vicariate), a Parish Poster of PX (its parish is deleted in W3), an Organization Poster
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted)
VALUES (@D1, NULL, N'jp2r-diocese@example.invalid', 0x00, N'Diocese', N'Poster', 1, 1, 0, 0),
       (@DN, @PN, N'jp2r-parishn@example.invalid', 0x00, N'Parish', N'Poster', 1, 1, 0, 0),
       (@DN, @PX, N'jp2r-parishx@example.invalid', 0x00, N'Parish', N'Poster', 1, 1, 0, 0);
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, VicariateId, ParishId, IsAdult, IsActive, LastSignInAt)
SELECT u.Email, 1, u.Id, u.FirstName, u.LastName, u.PrimaryRoleId, CASE WHEN u.ParishId IS NULL THEN 2 ELSE 3 END,
       u.DioceseId, p.VicariateId, u.ParishId, 1, 1, SYSUTCDATETIME()
FROM dbo.UserDetails AS u LEFT JOIN dbo.Parish AS p ON p.Id = u.ParishId
WHERE u.Email LIKE N'jp2r-%@example.invalid';
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, LastSignInAt)
VALUES (N'jp2r-org@example.invalid', 3, 990301, N'Org', N'Poster', 2, 4, 990301, N'JP2R Organization', 1, SYSUTCDATETIME());
DECLARE @PD int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp2r-diocese@example.invalid'),
        @PPN int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp2r-parishn@example.invalid'),
        @PPX int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp2r-parishx@example.invalid'),
        @PO int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp2r-org@example.invalid');
DECLARE @Category int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @Closing date = DATEADD(DAY, 30, CAST(SYSUTCDATETIME() AS date));
DECLARE @JobN int, @JobX int, @JobD int, @JobO int, @Copy int;
DECLARE @Places nvarchar(max);

INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 1, @AccountId = @PPN, @HiringKind = 2, @HiringId = @PN, @Title = N'JP2R Parish N', @CategoryId = @Category,
     @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'<p>x</p>', @WorkplaceTypeId = 1, @Location = N'Here', @ClosingDate = @Closing, @ApplyMethod = 1, @ResumeMode = 1, @CoverLetterMode = 2;
SELECT @JobN = Result FROM @R; DELETE FROM @R;
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 1, @AccountId = @PPX, @HiringKind = 2, @HiringId = @PX, @Title = N'JP2R Parish X', @CategoryId = @Category,
     @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'<p>x</p>', @WorkplaceTypeId = 1, @Location = N'Here', @ClosingDate = @Closing, @ApplyMethod = 1, @ResumeMode = 1, @CoverLetterMode = 2;
SELECT @JobX = Result FROM @R; DELETE FROM @R;
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 1, @AccountId = @PD, @HiringKind = 1, @HiringId = @D1, @Title = N'JP2R Diocese', @CategoryId = @Category,
     @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'<p>x</p>', @WorkplaceTypeId = 1, @Location = N'Here', @ClosingDate = @Closing, @ApplyMethod = 1, @ResumeMode = 1, @CoverLetterMode = 2;
SELECT @JobD = Result FROM @R; DELETE FROM @R;
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 1, @AccountId = @PO, @HiringKind = 3, @HiringId = 990301, @Title = N'JP2R Org', @CategoryId = @Category,
     @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'<p>x</p>', @WorkplaceTypeId = 1, @Location = N'Here', @ClosingDate = @Closing, @ApplyMethod = 1, @ResumeMode = 1, @CoverLetterMode = 2;
SELECT @JobO = Result FROM @R; DELETE FROM @R;

-- W1 a Parish Poster of a parish without a vicariate: another vicariate, a parish of another diocese and another diocese are refused (696 let them through)
SET @Places = CONCAT(N'[{"PlaceKind":2,"PlaceId":', @V1, N'}]');
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PPN, @Id = @JobN, @OpenToMovers = 0, @Places = @Places;
SET @Places = CONCAT(N'[{"PlaceKind":3,"PlaceId":', @P1, N'}]');
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PPN, @Id = @JobN, @OpenToMovers = 0, @Places = @Places;
SET @Places = CONCAT(N'[{"PlaceKind":1,"PlaceId":', @D1, N'}]');
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PPN, @Id = @JobN, @OpenToMovers = 0, @Places = @Places;
SET @Case = N'W1 Parish Poster without a vicariate: another vicariate, another parish, another diocese -6 x3, the default audience unchanged';
SELECT @Got = STRING_AGG(Result, ',') FROM @R;
SET @Ok = CASE WHEN @Got = N'-6,-6,-6' AND (SELECT STRING_AGG(CONCAT(PlaceKind, N':', PlaceId), N',') FROM JobPortal.JobAudience WHERE JobId = @JobN) = CONCAT(N'3:', @PN) THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- W2 the same poster: its own diocese and parish, and Everyone, are accepted
SET @Places = CONCAT(N'[{"PlaceKind":1,"PlaceId":', @DN, N'},{"PlaceKind":3,"PlaceId":', @PN, N'}]');
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PPN, @Id = @JobN, @OpenToMovers = 0, @Places = @Places;
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PPN, @Id = @JobN, @OpenToMovers = 0, @Places = N'[{"PlaceKind":0,"PlaceId":0}]';
SET @Case = N'W2 Parish Poster without a vicariate: own diocese and parish 1, Everyone 1';
SELECT @Got = STRING_AGG(Result, ',') FROM @R;
SET @Ok = CASE WHEN @Got = N'1,1' THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- W3 a Parish Poster whose parish is deleted: save -2 (also Everyone and its old parish); publish of its job -10 or earlier, never 1
UPDATE dbo.Parish SET IsDeleted = 1 WHERE Id = @PX;
SET @Places = CONCAT(N'[{"PlaceKind":1,"PlaceId":', @D1, N'}]');
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PPX, @Id = @JobX, @OpenToMovers = 0, @Places = @Places;
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PPX, @Id = @JobX, @OpenToMovers = 0, @Places = N'[{"PlaceKind":0,"PlaceId":0}]';
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 6, @AccountId = @PPX, @Id = @JobX;
SET @Case = N'W3 Parish Poster whose parish is deleted: save another diocese -2, save Everyone -2, publish refused (not 1)';
SELECT @Got = STRING_AGG(Result, ',') FROM @R;
SET @Ok = CASE WHEN @Got LIKE N'-2,-2,-%' THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case + N' (' + @Got + N')'; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END
UPDATE dbo.Parish SET IsDeleted = 0 WHERE Id = @PX;

-- W4 a stored place that is no longer live: publish -10; the place live again: publish 1
SET @Places = CONCAT(N'[{"PlaceKind":2,"PlaceId":', @V1, N'},{"PlaceKind":3,"PlaceId":', @P2, N'}]');
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PD, @Id = @JobD, @OpenToMovers = 1, @Places = @Places;
UPDATE dbo.Vicariate SET IsDeleted = 1 WHERE Id = @V1;
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 6, @AccountId = @PD, @Id = @JobD;
SET @Case = N'W4 save V1 + P2 1, V1 deleted afterwards: publish -10';
SELECT @Got = STRING_AGG(Result, ',') FROM @R;
SET @Ok = CASE WHEN @Got = N'1,-10' AND (SELECT Status FROM JobPortal.Job WHERE Id = @JobD) = 1 THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- W5 duplicate: the copy keeps P2 and OpenToMovers, drops the deleted V1
DECLARE @D TABLE (Result int, CoverFileName nvarchar(100), DescriptionFileName nvarchar(100), DescriptionFileTitle nvarchar(150));
INSERT INTO @D EXEC JobPortal.usp_Job_Manage @ActionId = 9, @AccountId = @PD, @Id = @JobD;
SELECT @Copy = Result FROM @D;
SET @Case = N'W5 duplicate copies only the places still allowed: P2 kept, deleted V1 dropped, OpenToMovers 1';
SET @Ok = CASE WHEN @Copy > 0 AND (SELECT STRING_AGG(CONCAT(PlaceKind, N':', PlaceId), N',') FROM JobPortal.JobAudience WHERE JobId = @Copy) = CONCAT(N'3:', @P2)
                AND (SELECT OpenToMovers FROM JobPortal.Job WHERE Id = @Copy) = 1 THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + CONCAT(N' copy ', @Copy); END

-- W6 reopen: V1 live again, publish 1, close 1; V1 deleted again: reopen -10; live again: reopen 1
UPDATE dbo.Vicariate SET IsDeleted = 0 WHERE Id = @V1;
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 6, @AccountId = @PD, @Id = @JobD;
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 7, @AccountId = @PD, @Id = @JobD;
UPDATE dbo.Vicariate SET IsDeleted = 1 WHERE Id = @V1;
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 8, @AccountId = @PD, @Id = @JobD, @ClosingDate = @Closing;
UPDATE dbo.Vicariate SET IsDeleted = 0 WHERE Id = @V1;
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 8, @AccountId = @PD, @Id = @JobD, @ClosingDate = @Closing;
SET @Case = N'W6 publish 1, close 1, reopen with a deleted stored place -10, reopen when live again 1';
SELECT @Got = STRING_AGG(Result, ',') FROM @R;
SET @Ok = CASE WHEN @Got = N'1,1,-10,1' THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- W7 save is as strict as the picker: a mission parish, a vicariate of a deleted diocese and a parish of a deleted diocese are refused
UPDATE dbo.Parish SET MainParishId = @P1 WHERE Id = @P3;
SET @Places = CONCAT(N'[{"PlaceKind":3,"PlaceId":', @P3, N'}]');
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PO, @Id = @JobO, @OpenToMovers = 0, @Places = @Places;
UPDATE dbo.Parish SET MainParishId = NULL WHERE Id = @P3;
UPDATE dbo.Diocese SET IsDeleted = 1 WHERE Id = @D1;
SET @Places = CONCAT(N'[{"PlaceKind":2,"PlaceId":', @V1, N'}]');
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PO, @Id = @JobO, @OpenToMovers = 0, @Places = @Places;
SET @Places = CONCAT(N'[{"PlaceKind":3,"PlaceId":', @P1, N'}]');
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PO, @Id = @JobO, @OpenToMovers = 0, @Places = @Places;
UPDATE dbo.Diocese SET IsDeleted = 0 WHERE Id = @D1;
SET @Places = CONCAT(N'[{"PlaceKind":2,"PlaceId":', @V1, N'},{"PlaceKind":3,"PlaceId":', @P3, N'}]');
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PO, @Id = @JobO, @OpenToMovers = 0, @Places = @Places;
SET @Case = N'W7 Organization Poster: a mission parish -6, a vicariate and a parish of a deleted diocese -6 x2; the same places when live 1';
SELECT @Got = STRING_AGG(Result, ',') FROM @R;
SET @Ok = CASE WHEN @Got = N'-6,-6,-6,1' THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- W8 oversized place sets: 10,001 characters of valid JSON, and 2,000,000 characters that are not JSON, are refused -6 before parsing
SET @Big = N'[' + REPLICATE(CAST(N' ' AS nvarchar(max)), 9999) + N']';
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PO, @Id = @JobO, @OpenToMovers = 0, @Places = @Big;
SET @Big = N'[' + REPLICATE(CAST(N'x' AS nvarchar(max)), 1999999);
DECLARE @Start datetime2(3) = SYSUTCDATETIME();
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @Groups = N'[]', @AccountId = @PO, @Id = @JobO, @OpenToMovers = 0, @Places = @Big;
DECLARE @Ms int = DATEDIFF(MILLISECOND, @Start, SYSUTCDATETIME());
SET @Case = N'W8 a 10,001-character array and a 2,000,000-character non-JSON text: -6, -6; the stored set unchanged';
SELECT @Got = STRING_AGG(Result, ',') FROM @R;
SET @Ok = CASE WHEN @Got = N'-6,-6' AND (SELECT COUNT(1) FROM JobPortal.JobAudience WHERE JobId = @JobO) = 2 THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT CONCAT(N'PASS ', @Case, N' (', @Ms, N' ms for the large one)'); END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- W9 the function directly: NULL own ids never match; an unknown unit kind allows nothing; Everyone for Diocese and Organization Posters
SET @Case = N'W9 fn_AudiencePlaceAllowed: parish without vicariate vs kind 2 none; unit kind 0 none; Everyone for kinds 1 and 3 one row';
SET @Ok = CASE WHEN NOT EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(2, @PN, 2, @V1))
                AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(2, NULL, 1, @D1))
                AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(0, 1, 0, 0))
                AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(NULL, NULL, 0, 0))
                AND EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(1, @D1, 0, 0))
                AND EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(3, 990301, 0, 0)) THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

ROLLBACK TRANSACTION;
PRINT CONCAT(N'db-test-697: ', @Pass, N' passed, ', @Fail, N' failed (rolled back).');
IF @Fail > 0 THROW 50000, N'db-test-697 has failures.', 1;
