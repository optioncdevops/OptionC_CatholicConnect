-- Database test of script 706 (Job Portal JP3: JobPortal.fn_PlaceOverlap, fn_VisibleJob re-created, usp_Preference_Manage).
-- Cases S1 to S7 (the save) and M1 to M8 (the movers' rule matrix) of .claude/phases/JobPortal/phase-3-seeker-profile/TEST.md. Fictional rows (e-mails at
-- example.invalid, jobs titled "JP3M ...") and every change to dbo rows (a parish marked deleted) happen inside one transaction that is rolled back at the end.
-- The reads (ActionIds 1 and 3) return several result sets, which INSERT ... EXEC cannot take: they are checked by e2e-phase3.ps1 and db-plan-706-visibility.sql.
-- Run: sqlcmd -C -I -b -i db-test-706-preference.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(300), @Ok bit, @Got nvarchar(max), @Expect nvarchar(max), @Json nvarchar(max);
DECLARE @R TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Result int);
DECLARE @D1 int, @V1 int, @P1 int, @P2 int, @PQ int, @DN int, @PN int;

-- the places: a live diocese D1 with a vicariate V1 (two live main parishes P1, P2) and a live main parish PQ outside V1; the seekers live in parish PN of another
-- live diocese DN, so their own places never match a JP3M job
SELECT TOP (1) @D1 = v.DioceseId, @V1 = v.Id
FROM dbo.Vicariate AS v
JOIN dbo.Diocese AS d ON d.Id = v.DioceseId AND d.IsDeleted = 0
WHERE v.IsDeleted = 0
  AND (SELECT COUNT(1) FROM dbo.Parish AS p WHERE p.VicariateId = v.Id AND p.IsDeleted = 0 AND p.MainParishId IS NULL) >= 2
  AND EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.DioceseId = v.DioceseId AND p.IsDeleted = 0 AND p.MainParishId IS NULL AND (p.VicariateId IS NULL OR p.VicariateId <> v.Id))
ORDER BY v.Id;
SELECT TOP (1) @P1 = Id FROM dbo.Parish WHERE VicariateId = @V1 AND IsDeleted = 0 AND MainParishId IS NULL ORDER BY Id;
SELECT TOP (1) @P2 = Id FROM dbo.Parish WHERE VicariateId = @V1 AND IsDeleted = 0 AND MainParishId IS NULL AND Id > @P1 ORDER BY Id;
SELECT TOP (1) @PQ = Id FROM dbo.Parish WHERE DioceseId = @D1 AND IsDeleted = 0 AND MainParishId IS NULL AND (VicariateId IS NULL OR VicariateId <> @V1) ORDER BY Id;
SELECT TOP (1) @PN = p.Id, @DN = p.DioceseId FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL AND p.DioceseId <> @D1 ORDER BY p.Id;
PRINT CONCAT(N'Places: D1 ', @D1, N' V1 ', @V1, N' (P1 ', @P1, N', P2 ', @P2, N'), PQ ', @PQ, N'; seekers in PN ', @PN, N' of DN ', @DN);

-- accounts: an adult seeker, a minor seeker, a Poster, an inactive seeker (organization users: no dbo rows needed); the movers' seeker lives in PN
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp3-p1@example.invalid', 3, 990331, N'JP3', N'Adult', 3, 1, 990331, N'JP3 Organization', 1, 1, SYSUTCDATETIME()),
       (N'jp3-p2@example.invalid', 3, 990332, N'JP3', N'Minor', 3, 1, 990331, N'JP3 Organization', 0, 1, SYSUTCDATETIME()),
       (N'jp3-p3@example.invalid', 3, 990333, N'JP3', N'Poster', 2, 4, 990331, N'JP3 Organization', 1, 1, SYSUTCDATETIME()),
       (N'jp3-p4@example.invalid', 3, 990334, N'JP3', N'Gone', 3, 1, 990331, N'JP3 Organization', 1, 0, SYSUTCDATETIME());
-- (an organization-user row carrying home places: fn_AccountCurrent needs no source row for it, and the JP2 part of the rule reads only the places)
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, DioceseId, VicariateId,
                               ParishId, IsAdult, IsActive, LastSignInAt)
SELECT N'jp3-mover@example.invalid', 3, 990335, N'JP3', N'Mover', 3, 1, 990331, N'JP3 Organization', p.DioceseId, p.VicariateId, p.Id, 1, 1, SYSUTCDATETIME()
FROM dbo.Parish AS p WHERE p.Id = @PN;
DECLARE @SA int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp3-p1@example.invalid'),
        @SM int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp3-p2@example.invalid'),
        @SP int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp3-p3@example.invalid'),
        @SX int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp3-p4@example.invalid'),
        @MV int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp3-mover@example.invalid');

-- S1 a valid set: saved; saved again (replace) with other values
SET @Json = CONCAT(N'[{"Kind":3,"Id":', @P1, N'},{"Kind":1,"Id":', @D1, N'}]');
INSERT INTO @R (Result) EXEC JobPortal.usp_Preference_Manage @ActionId = 2, @AccountId = @SA, @EmploymentTypeIds = N'[1,2]', @WorkplaceTypeIds = N'[1]', @Places = @Json, @OpenToWork = 1;
SET @Case = N'S1 save: 1, two types, one workplace, two places, Open to Work';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') FROM @R;
SET @Ok = CASE WHEN @Got = N'1' AND (SELECT OpenToWork FROM JobPortal.Preference WHERE AccountId = @SA) = 1
                AND (SELECT COUNT(1) FROM JobPortal.PreferenceEmploymentType WHERE AccountId = @SA) = 2
                AND (SELECT COUNT(1) FROM JobPortal.PreferenceWorkplaceType WHERE AccountId = @SA) = 1
                AND (SELECT COUNT(1) FROM JobPortal.PreferencePlace WHERE AccountId = @SA) = 2 THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

INSERT INTO @R (Result) EXEC JobPortal.usp_Preference_Manage @ActionId = 2, @AccountId = @SA, @EmploymentTypeIds = N'[3]', @WorkplaceTypeIds = N'[]', @Places = N'[]', @OpenToWork = 0;
SET @Case = N'S2 save again: 1, the set replaced (one type, no workplace, no place, not open)';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') FROM @R;
SET @Ok = CASE WHEN @Got = N'1' AND (SELECT OpenToWork FROM JobPortal.Preference WHERE AccountId = @SA) = 0
                AND (SELECT STRING_AGG(CONCAT(EmploymentTypeId, N''), N',') FROM JobPortal.PreferenceEmploymentType WHERE AccountId = @SA) = N'3'
                AND NOT EXISTS (SELECT 1 FROM JobPortal.PreferenceWorkplaceType WHERE AccountId = @SA)
                AND NOT EXISTS (SELECT 1 FROM JobPortal.PreferencePlace WHERE AccountId = @SA) THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- S3 the set breaks a rule: 6 places, a place twice, kind 4, a place not an object, id 0, a type twice, a type as text, not JSON, an object not an array, a null
-- list, ids over 1,000 characters, places over 2,000 characters
DECLARE @Bad TABLE (Position int IDENTITY(1, 1) PRIMARY KEY, Emp nvarchar(max), Wrk nvarchar(max), Places nvarchar(max));
INSERT INTO @Bad (Emp, Wrk, Places)
VALUES (N'[]', N'[]', CONCAT(N'[{"Kind":1,"Id":', @D1, N'},{"Kind":2,"Id":', @V1, N'},{"Kind":3,"Id":', @P1, N'},{"Kind":3,"Id":', @P2, N'},{"Kind":3,"Id":', @PQ, N'},{"Kind":3,"Id":', @PN, N'}]')),
       (N'[]', N'[]', CONCAT(N'[{"Kind":3,"Id":', @P1, N'},{"Kind":3,"Id":', @P1, N'}]')),
       (N'[]', N'[]', N'[{"Kind":4,"Id":1}]'),
       (N'[]', N'[]', N'[3]'),
       (N'[]', N'[]', N'[{"Kind":3,"Id":0}]'),
       (N'[1,1]', N'[]', N'[]'),
       (N'["a"]', N'[]', N'[]'),
       (N'[1', N'[]', N'[]'),
       (N'[]', N'{"Id":1}', N'[]'),
       (NULL, N'[]', N'[]'),
       (N'[' + REPLICATE(CAST(N'1,' AS nvarchar(max)), 500) + N'1]', N'[]', N'[]'),
       (N'[]', N'[]', N'[' + REPLICATE(CAST(N' ' AS nvarchar(max)), 2000) + N']');
DECLARE @Position int = 1, @Count int = (SELECT COUNT(1) FROM @Bad), @E nvarchar(max), @W nvarchar(max), @Pl nvarchar(max);
WHILE @Position <= @Count
BEGIN
    SELECT @E = Emp, @W = Wrk, @Pl = Places FROM @Bad WHERE Position = @Position;
    INSERT INTO @R (Result) EXEC JobPortal.usp_Preference_Manage @ActionId = 2, @AccountId = @SA, @EmploymentTypeIds = @E, @WorkplaceTypeIds = @W, @Places = @Pl, @OpenToWork = 1;
    SET @Position += 1;
END
SET @Case = N'S3 twelve malformed sets: -3 x12, the stored set unchanged';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
SET @Ok = CASE WHEN @Got = N'-3,-3,-3,-3,-3,-3,-3,-3,-3,-3,-3,-3' AND (SELECT OpenToWork FROM JobPortal.Preference WHERE AccountId = @SA) = 0 THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- S4 unknown ids and places that are not live: employment type 99, workplace type 99, an unknown parish, a deleted parish, a mission parish -> -4
DECLARE @Mission int = (SELECT TOP (1) Id FROM dbo.Parish WHERE IsDeleted = 0 AND MainParishId IS NOT NULL ORDER BY Id);
INSERT INTO @R (Result) EXEC JobPortal.usp_Preference_Manage @ActionId = 2, @AccountId = @SA, @EmploymentTypeIds = N'[99]', @WorkplaceTypeIds = N'[]', @Places = N'[]';
INSERT INTO @R (Result) EXEC JobPortal.usp_Preference_Manage @ActionId = 2, @AccountId = @SA, @EmploymentTypeIds = N'[]', @WorkplaceTypeIds = N'[99]', @Places = N'[]';
INSERT INTO @R (Result) EXEC JobPortal.usp_Preference_Manage @ActionId = 2, @AccountId = @SA, @EmploymentTypeIds = N'[]', @WorkplaceTypeIds = N'[]', @Places = N'[{"Kind":3,"Id":999999999}]';
UPDATE dbo.Parish SET IsDeleted = 1 WHERE Id = @PQ;
SET @Json = CONCAT(N'[{"Kind":3,"Id":', @PQ, N'}]');
INSERT INTO @R (Result) EXEC JobPortal.usp_Preference_Manage @ActionId = 2, @AccountId = @SA, @EmploymentTypeIds = N'[]', @WorkplaceTypeIds = N'[]', @Places = @Json;
UPDATE dbo.Parish SET IsDeleted = 0 WHERE Id = @PQ;
SET @Json = CONCAT(N'[{"Kind":3,"Id":', ISNULL(@Mission, 999999998), N'}]');
INSERT INTO @R (Result) EXEC JobPortal.usp_Preference_Manage @ActionId = 2, @AccountId = @SA, @EmploymentTypeIds = N'[]', @WorkplaceTypeIds = N'[]', @Places = @Json;
SET @Case = N'S4 unknown employment type, unknown workplace type, unknown parish, deleted parish, mission parish: -4 x5';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
SET @Ok = CASE WHEN @Got = N'-4,-4,-4,-4,-4' THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- S5 a minor: Open to Work -6 (nothing stored); the same set without it 1
INSERT INTO @R (Result) EXEC JobPortal.usp_Preference_Manage @ActionId = 2, @AccountId = @SM, @EmploymentTypeIds = N'[1]', @WorkplaceTypeIds = N'[]', @Places = N'[]', @OpenToWork = 1;
INSERT INTO @R (Result) EXEC JobPortal.usp_Preference_Manage @ActionId = 2, @AccountId = @SM, @EmploymentTypeIds = N'[1]', @WorkplaceTypeIds = N'[]', @Places = N'[]', @OpenToWork = 0;
SET @Case = N'S5 minor: Open to Work -6 and nothing stored, then without it 1 (not open)';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
SET @Ok = CASE WHEN @Got = N'-6,1' AND (SELECT OpenToWork FROM JobPortal.Preference WHERE AccountId = @SM) = 0 THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- S6 not a current Job Seeker: a Poster, an inactive seeker, an unknown account -> -2, nothing stored
INSERT INTO @R (Result) EXEC JobPortal.usp_Preference_Manage @ActionId = 2, @AccountId = @SP, @EmploymentTypeIds = N'[]', @WorkplaceTypeIds = N'[]', @Places = N'[]';
INSERT INTO @R (Result) EXEC JobPortal.usp_Preference_Manage @ActionId = 2, @AccountId = @SX, @EmploymentTypeIds = N'[]', @WorkplaceTypeIds = N'[]', @Places = N'[]';
INSERT INTO @R (Result) EXEC JobPortal.usp_Preference_Manage @ActionId = 2, @AccountId = -1, @EmploymentTypeIds = N'[]', @WorkplaceTypeIds = N'[]', @Places = N'[]';
SET @Case = N'S6 Poster, inactive, unknown: -2 x3, no preference row';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
SET @Ok = CASE WHEN @Got = N'-2,-2,-2' AND NOT EXISTS (SELECT 1 FROM JobPortal.Preference WHERE AccountId IN (@SP, @SX)) THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- the movers' matrix: eight Open jobs of D1 (OpenToMovers 1 unless noted), each with one audience row
DECLARE @Category int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @Closing date = DATEADD(DAY, 30, CAST(SYSUTCDATETIME() AS date));
DECLARE @Jobs TABLE (Code nvarchar(10) PRIMARY KEY, PlaceKind tinyint, PlaceId int, Movers bit, Closing date);
INSERT INTO @Jobs (Code, PlaceKind, PlaceId, Movers, Closing)
VALUES (N'P1', 3, @P1, 1, @Closing), (N'V1', 2, @V1, 1, @Closing), (N'D1', 1, @D1, 1, @Closing), (N'P2', 3, @P2, 1, @Closing), (N'PQ', 3, @PQ, 1, @Closing),
       (N'P1noMove', 3, @P1, 0, @Closing), (N'P1closed', 3, @P1, 1, DATEADD(DAY, -2, CAST(SYSUTCDATETIME() AS date))), (N'All', 0, 0, 0, @Closing);
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           PublishAt, Status, OpenToMovers, CreatedBy)
SELECT 1, @D1, 1, @D1, N'JP3M', N'JP3M ' + Code, @Category, 1, N'<p>x</p>', 1, N'Here', Closing, DATEADD(MINUTE, -5, SYSUTCDATETIME()), 2, Movers, @SP FROM @Jobs;
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId)
SELECT j.Id, x.PlaceKind, x.PlaceId FROM JobPortal.Job AS j JOIN @Jobs AS x ON j.Title = N'JP3M ' + x.Code;

DECLARE @Matrix TABLE (Position int IDENTITY(1, 1) PRIMARY KEY, Label nvarchar(200), Places nvarchar(max), Expect nvarchar(max));
INSERT INTO @Matrix (Label, Places, Expect)
VALUES (N'M1 no place: only the Everyone job', N'[]', N'All'),
       (N'M2 parish P1: P1, its vicariate V1 and diocese D1 (not P2, PQ, not OpenToMovers 0, not closed)', CONCAT(N'[{"Kind":3,"Id":', @P1, N'}]'), N'All,D1,P1,V1'),
       (N'M3 vicariate V1: V1, D1 and its parishes P1, P2 (not PQ)', CONCAT(N'[{"Kind":2,"Id":', @V1, N'}]'), N'All,D1,P1,P2,V1'),
       (N'M4 diocese D1: every place of D1', CONCAT(N'[{"Kind":1,"Id":', @D1, N'}]'), N'All,D1,P1,P2,PQ,V1'),
       (N'M5 parish PQ: PQ and D1 only', CONCAT(N'[{"Kind":3,"Id":', @PQ, N'}]'), N'All,D1,PQ'),
       (N'M6 parishes P2 and PQ together: the union', CONCAT(N'[{"Kind":3,"Id":', @P2, N'},{"Kind":3,"Id":', @PQ, N'}]'), N'All,D1,P2,PQ,V1');
DECLARE @Label nvarchar(200);
SET @Position = 1; SET @Count = (SELECT COUNT(1) FROM @Matrix);
WHILE @Position <= @Count
BEGIN
    SELECT @Label = Label, @Pl = Places, @Expect = Expect FROM @Matrix WHERE Position = @Position;
    INSERT INTO @R (Result) EXEC JobPortal.usp_Preference_Manage @ActionId = 2, @AccountId = @MV, @EmploymentTypeIds = N'[]', @WorkplaceTypeIds = N'[]', @Places = @Pl;
    SELECT @Got = STRING_AGG(SUBSTRING(j.Title, 6, 20), N',') WITHIN GROUP (ORDER BY SUBSTRING(j.Title, 6, 20))
    FROM JobPortal.fn_VisibleJob(@MV) AS v JOIN JobPortal.Job AS j ON j.Id = v.JobId WHERE j.Title LIKE N'JP3M %';
    SET @Ok = CASE WHEN @Got = @Expect AND (SELECT Result FROM @R) = 1 THEN 1 ELSE 0 END;
    DELETE FROM @R;
    IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Label; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Label + N' got ' + ISNULL(@Got, N''); END
    SET @Position += 1;
END

-- M7 diocese D1 chosen, then parish P2 deleted: the place inside D1 is no longer live and its job drops out (P1 and the rest stay)
SET @Json = CONCAT(N'[{"Kind":1,"Id":', @D1, N'}]');
INSERT INTO @R (Result) EXEC JobPortal.usp_Preference_Manage @ActionId = 2, @AccountId = @MV, @EmploymentTypeIds = N'[]', @WorkplaceTypeIds = N'[]', @Places = @Json;
DELETE FROM @R;
UPDATE dbo.Parish SET IsDeleted = 1 WHERE Id = @P2;
SET @Case = N'M7 diocese D1 with P2 deleted: All,D1,P1,PQ,V1';
SELECT @Got = STRING_AGG(SUBSTRING(j.Title, 6, 20), N',') WITHIN GROUP (ORDER BY SUBSTRING(j.Title, 6, 20))
FROM JobPortal.fn_VisibleJob(@MV) AS v JOIN JobPortal.Job AS j ON j.Id = v.JobId WHERE j.Title LIKE N'JP3M %';
SET @Ok = CASE WHEN @Got = N'All,D1,P1,PQ,V1' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END
UPDATE dbo.Parish SET IsDeleted = 0 WHERE Id = @P2;

-- M8 the same account made inactive: nothing at all (fn_AccountCurrent)
UPDATE JobPortal.Account SET IsActive = 0 WHERE Id = @MV;
SET @Case = N'M8 inactive account: no job, not even Everyone';
SELECT @Got = CONCAT(COUNT(1), N'') FROM JobPortal.fn_VisibleJob(@MV);
SET @Ok = CASE WHEN @Got = N'0' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END
UPDATE JobPortal.Account SET IsActive = 1 WHERE Id = @MV;

-- S7 an unknown ActionId THROWs 50001
SET @Case = N'S7 unknown ActionId: THROW 50001';
BEGIN TRY
    EXEC JobPortal.usp_Preference_Manage @ActionId = 4, @AccountId = @SA;
    SET @Got = N'no error';
END TRY
BEGIN CATCH
    SET @Got = CONCAT(ERROR_NUMBER(), N'');
END CATCH
SET @Ok = CASE WHEN @Got = N'50001' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
