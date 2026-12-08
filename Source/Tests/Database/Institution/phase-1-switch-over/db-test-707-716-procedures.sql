-- Institutions, phase IN1 (item IN1-6): checks of scripts 707 to 716, the procedures that read the register dbo.Institution instead of Parish.Institution, Parish.InstitutionMember
-- and dbo.CongregationWork. Everything runs inside one transaction that is rolled back: no row is left behind. Fictional data only: it uses an existing diocese and congregation
-- (a diocese has too many required columns to create one here), and creates a main parish with a mission parish, a second main parish, a presence of the congregation, one
-- institution of every kind (and deleted and inactive ones), a supporting link, a job role and two staff rows.
-- Run after applying 619 to 700, the IN1-4 assignment column script (dbo.CongregationAssignment.InstitutionId) and 707 to 716:
--   sqlcmd -C -I -b -S <server> -d optionccom_parish -U <user> -i db-test-707-716-procedures.sql   (password in SQLCMDPASSWORD)
-- Part 1 prints PASS or FAIL per check and the totals. Part 2 runs the read procedures that answer several result sets (INSERT ... EXEC cannot capture them): each EXPECT line
-- says what the next result sets must show; compare by eye.

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @R int;
DECLARE @Out TABLE (Result int);
DECLARE @Out2 TABLE (Result int, PreviousLogoFileName nvarchar(255));
DECLARE @Managed TABLE (PresenceId int, IsPortalManaged bit);
DECLARE @Check TABLE (Name nvarchar(200), Ok bit);
DECLARE @Expect TABLE (RowNo int IDENTITY (1, 1), Line nvarchar(400));

DECLARE @DioceseId int = (SELECT TOP (1) d.Id FROM dbo.Diocese AS d WHERE d.IsDeleted = 0
                          AND EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.DioceseId = d.Id AND p.IsDeleted = 0) ORDER BY d.Id);
DECLARE @Template int = (SELECT TOP (1) Id FROM dbo.Parish WHERE DioceseId = @DioceseId AND IsDeleted = 0 ORDER BY Id);
DECLARE @CongregationId int, @CongregationType tinyint;
SELECT TOP (1) @CongregationId = c.Id, @CongregationType = c.CongregationType
FROM dbo.Congregation AS c
WHERE NOT EXISTS (SELECT 1 FROM dbo.CongregationPresence AS p WHERE p.CongregationId = c.Id AND p.DioceseId = @DioceseId AND p.IsDeleted = 0)
ORDER BY c.Id;

IF @DioceseId IS NULL
    THROW 50000, 'No diocese with a parish: the test needs one (its parish is the template of the fictional parishes).', 1;
IF @CongregationId IS NULL
    THROW 50000, 'No congregation that is not present in the diocese: the test needs one.', 1;

BEGIN TRANSACTION;

-- ------------------------------------------------------------------ fictional data
DECLARE @Parish int, @Mission int, @Parish2 int, @Presence int;

INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email, CreatedBy)
SELECT @DioceseId, NULL, N'ZZIN1-P1', N'Zz IN1 Test Parish', p.Patron, p.StartedOn, p.EstablishedOn, p.AddressLine1, N'Zz City', p.StateId, p.ZipCode, p.CountryId, p.Mobile,
       N'zz.in1.p1@example.test', 1
FROM dbo.Parish AS p WHERE p.Id = @Template;
SET @Parish = CAST(SCOPE_IDENTITY() AS int);

INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email, CreatedBy)
SELECT @DioceseId, @Parish, N'ZZIN1-M1', N'Zz IN1 Test Mission', p.Patron, p.StartedOn, p.EstablishedOn, p.AddressLine1, N'Zz Town', p.StateId, p.ZipCode, p.CountryId, p.Mobile,
       N'zz.in1.m1@example.test', 1
FROM dbo.Parish AS p WHERE p.Id = @Template;
SET @Mission = CAST(SCOPE_IDENTITY() AS int);

INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email, CreatedBy)
SELECT @DioceseId, NULL, N'ZZIN1-P2', N'Zz IN1 Test Parish Two', p.Patron, p.StartedOn, p.EstablishedOn, p.AddressLine1, N'Zz Village', p.StateId, p.ZipCode, p.CountryId, p.Mobile,
       N'zz.in1.p2@example.test', 1
FROM dbo.Parish AS p WHERE p.Id = @Template;
SET @Parish2 = CAST(SCOPE_IDENTITY() AS int);

INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, Status, CreatedBy) VALUES (@DioceseId, @CongregationId, 1, 1);
SET @Presence = CAST(SCOPE_IDENTITY() AS int);

-- A kind 2 owned by the mission; B kind 1 located in the parish; C kind 4 supported by the parish; D kind 3 of the presence located in the parish;
-- E kind 2 owned by parish two; F kind 3 of the presence located in parish two; G kind 2 owned by the parish, deleted; H kind 3 of the presence, deleted;
-- I kind 3 of the presence, inactive, located nowhere.
DECLARE @A int, @B int, @C int, @D int, @E int, @F int, @G int, @H int, @I int;
INSERT INTO dbo.Institution (InstitutionTypeId, Name, SponsorKind, DioceseId, SponsorParishId, City, Phone, EstablishedOn, CreatedBy)
VALUES (1, N'Zz IN1 Test A Mission School', 2, @DioceseId, @Mission, N'Zz Town', N'5550001', '2001-01-01', 1);
SET @A = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Institution (InstitutionTypeId, Name, SponsorKind, DioceseId, LocatedInParishId, CreatedBy)
VALUES (2, N'Zz IN1 Test B Diocesan High School', 1, @DioceseId, @Parish, 1);
SET @B = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Institution (InstitutionTypeId, Name, SponsorKind, DioceseId, CatholicRecognitionOn, CreatedBy)
VALUES (2, N'Zz IN1 Test C Independent Academy', 4, @DioceseId, '2010-05-01', 1);
SET @C = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.InstitutionParish (InstitutionId, ParishId, StartedOn, CreatedBy) VALUES (@C, @Parish, '2020-01-01', 1);
INSERT INTO dbo.Institution (InstitutionTypeId, Name, SponsorKind, DioceseId, SponsorPresenceId, LocatedInParishId, City, EstablishedOn, CreatedBy)
VALUES (5, N'Zz IN1 Test D Congregation Clinic', 3, @DioceseId, @Presence, @Parish, N'Zz City', '1999-03-01', 1);
SET @D = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Institution (InstitutionTypeId, Name, SponsorKind, DioceseId, SponsorParishId, CreatedBy)
VALUES (1, N'Zz IN1 Test E Parish Two School', 2, @DioceseId, @Parish2, 1);
SET @E = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Institution (InstitutionTypeId, Name, SponsorKind, DioceseId, SponsorPresenceId, LocatedInParishId, CreatedBy)
VALUES (2, N'Zz IN1 Test F Congregation College', 3, @DioceseId, @Presence, @Parish2, 1);
SET @F = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Institution (InstitutionTypeId, Name, SponsorKind, DioceseId, SponsorParishId, IsDeleted, CreatedBy)
VALUES (1, N'Zz IN1 Test G Deleted School', 2, @DioceseId, @Parish, 1, 1);
SET @G = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Institution (InstitutionTypeId, Name, SponsorKind, DioceseId, SponsorPresenceId, IsDeleted, CreatedBy)
VALUES (1, N'Zz IN1 Test H Deleted Work', 3, @DioceseId, @Presence, 1, 1);
SET @H = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Institution (InstitutionTypeId, Name, SponsorKind, DioceseId, SponsorPresenceId, IsActive, CreatedBy)
VALUES (1, N'Zz IN1 Test I Inactive Work', 3, @DioceseId, @Presence, 0, 1);
SET @I = CAST(SCOPE_IDENTITY() AS int);

-- Staff of A: one current, one ended (the institutions report counts the current one only).
DECLARE @JobRole int;
INSERT INTO Institution.JobRole (InstitutionId, Name, RoleCategoryId, CreatedBy) VALUES (@A, N'Zz Principal', 1, 1);
SET @JobRole = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.InstitutionStaff (InstitutionId, FirstName, LastName, JobRoleId, DateFrom, CreatedBy) VALUES (@A, N'Zz', N'Current', @JobRole, '2020-01-01', 1);
INSERT INTO dbo.InstitutionStaff (InstitutionId, FirstName, LastName, JobRoleId, DateFrom, DateTo, CreatedBy) VALUES (@A, N'Zz', N'Former', @JobRole, '2010-01-01', '2015-01-01', 1);

-- ------------------------------------------------------------------ part 1: PASS / FAIL
-- 707 Parish.fn_ParishInstitutions, Parish.fn_ParishCounts (the dashboard tile and result set 7, the Parish 360 count)
INSERT INTO @Check SELECT N'707 parish: owned by its mission, located in, supported, congregation located in (A B C D)',
    CASE WHEN (SELECT COUNT(1) FROM Parish.fn_ParishInstitutions(@Parish)) = 4
          AND NOT EXISTS (SELECT 1 FROM (VALUES (@A), (@B), (@C), (@D)) AS v (Id) WHERE v.Id NOT IN (SELECT InstitutionId FROM Parish.fn_ParishInstitutions(@Parish))) THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'707 parish: not another parish''s (E F), not deleted (G)',
    CASE WHEN NOT EXISTS (SELECT 1 FROM Parish.fn_ParishInstitutions(@Parish) WHERE InstitutionId IN (@E, @F, @G)) THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'707 mission alone: only what it owns (A)',
    CASE WHEN (SELECT COUNT(1) FROM Parish.fn_ParishInstitutions(@Mission)) = 1 AND EXISTS (SELECT 1 FROM Parish.fn_ParishInstitutions(@Mission) WHERE InstitutionId = @A) THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'707 parish two: owned and located in (E F)',
    CASE WHEN (SELECT COUNT(1) FROM Parish.fn_ParishInstitutions(@Parish2)) = 2 THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'707 fn_ParishCounts.Institutions = 4', CASE WHEN (SELECT Institutions FROM Parish.fn_ParishCounts(@Parish)) = 4 THEN 1 ELSE 0 END;
UPDATE dbo.InstitutionParish SET EndedOn = '2024-12-31' WHERE InstitutionId = @C AND ParishId = @Parish;
INSERT INTO @Check SELECT N'707 an ended supporting link no longer counts (3)', CASE WHEN (SELECT Institutions FROM Parish.fn_ParishCounts(@Parish)) = 3 THEN 1 ELSE 0 END;
UPDATE dbo.InstitutionParish SET EndedOn = NULL WHERE InstitutionId = @C AND ParishId = @Parish;
INSERT INTO @Check SELECT N'707 dashboard and counts read the register, not Parish.Institution',
    CASE WHEN OBJECT_DEFINITION(OBJECT_ID(N'Parish.usp_Dashboard_Get')) LIKE N'%Parish.fn_ParishInstitutions%'
          AND OBJECT_DEFINITION(OBJECT_ID(N'Parish.usp_Dashboard_Get')) NOT LIKE N'%Parish.Institution %'
          AND OBJECT_DEFINITION(OBJECT_ID(N'Parish.fn_ParishCounts')) NOT LIKE N'%Parish.Institution %' THEN 1 ELSE 0 END;

-- 714 dbo.usp_CongregationPresence_Manage: action 4 WorkCount (one result set: captured as text), action 3 guard
CREATE TABLE #Presence (c1 nvarchar(max), c2 nvarchar(max), c3 nvarchar(max), c4 nvarchar(max), c5 nvarchar(max), c6 nvarchar(max), c7 nvarchar(max), c8 nvarchar(max),
    c9 nvarchar(max), c10 nvarchar(max), c11 nvarchar(max), c12 nvarchar(max), c13 nvarchar(max), c14 nvarchar(max), c15 nvarchar(max), c16 nvarchar(max), c17 nvarchar(max),
    c18 nvarchar(max), c19 nvarchar(max), c20 nvarchar(max), c21 nvarchar(max), c22 nvarchar(max), c23 nvarchar(max), c24 nvarchar(max), c25 nvarchar(max), c26 nvarchar(max),
    c27 nvarchar(max), c28 nvarchar(max), c29 nvarchar(max), HouseCount nvarchar(max), ParishCount nvarchar(max), DocumentCount nvarchar(max), MemberCount nvarchar(max),
    AwayNowCount nvarchar(max), WorkCount nvarchar(max));
INSERT INTO #Presence EXEC dbo.usp_CongregationPresence_Manage @ActionId = 4, @DioceseId = @DioceseId, @CongregationType = @CongregationType, @Id = @Presence;
INSERT INTO @Check SELECT N'714 4 WorkCount = live kind 3 institutions of the presence (D F I = 3)', CASE WHEN (SELECT WorkCount FROM #Presence) = N'3' THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC dbo.usp_CongregationPresence_Manage @ActionId = 3, @DioceseId = @DioceseId, @CongregationType = @CongregationType, @Id = @Presence, @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'714 3 a presence that owns institutions is in use -4', CASE WHEN @R = -4 AND (SELECT IsDeleted FROM dbo.CongregationPresence WHERE Id = @Presence) = 0 THEN 1 ELSE 0 END;

-- 715 dbo.usp_CongregationPresence_PortalManaged, item kind 6 = an institution of kind 3
INSERT INTO @Managed EXEC dbo.usp_CongregationPresence_PortalManaged @DioceseId = @DioceseId, @CongregationType = @CongregationType, @ItemKind = 6, @Id = @D;
INSERT INTO @Check SELECT N'715 kind 3 institution -> its presence', CASE WHEN (SELECT PresenceId FROM @Managed) = @Presence AND (SELECT IsPortalManaged FROM @Managed) IS NOT NULL THEN 1 ELSE 0 END;
DELETE @Managed;
INSERT INTO @Managed EXEC dbo.usp_CongregationPresence_PortalManaged @DioceseId = @DioceseId, @CongregationType = @CongregationType, @ItemKind = 6, @Id = @A;
INSERT INTO @Check SELECT N'715 kind 2 institution -> no presence', CASE WHEN (SELECT COUNT(1) FROM @Managed) = 1 AND (SELECT PresenceId FROM @Managed) IS NULL THEN 1 ELSE 0 END;
DELETE @Managed;
INSERT INTO @Managed EXEC dbo.usp_CongregationPresence_PortalManaged @DioceseId = @DioceseId, @CongregationType = @CongregationType, @ItemKind = 6, @Id = @H;
INSERT INTO @Check SELECT N'715 deleted kind 3 institution -> no presence', CASE WHEN (SELECT PresenceId FROM @Managed) IS NULL THEN 1 ELSE 0 END;
DELETE @Managed;

-- 712, 713, 716: the changed reads name the register only (their results are checked by eye in part 2)
INSERT INTO @Check SELECT N'712 Diocese.usp_Report_Manage no longer reads Parish.Institution / InstitutionMember',
    CASE WHEN OBJECT_DEFINITION(OBJECT_ID(N'Diocese.usp_Report_Manage')) NOT LIKE N'%Parish.Institution%' AND OBJECT_DEFINITION(OBJECT_ID(N'Diocese.usp_Report_Manage')) LIKE N'%dbo.InstitutionStaff%' THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'713 dbo.usp_CongregationParishView_Get reads neither Parish.Institution nor dbo.CongregationWork',
    CASE WHEN OBJECT_DEFINITION(OBJECT_ID(N'dbo.usp_CongregationParishView_Get')) NOT LIKE N'%Parish.Institution %'
          AND OBJECT_DEFINITION(OBJECT_ID(N'dbo.usp_CongregationParishView_Get')) NOT LIKE N'%dbo.CongregationWork%'
          AND OBJECT_DEFINITION(OBJECT_ID(N'dbo.usp_CongregationParishView_Get')) NOT LIKE N'%ParishInstitutionId%' THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'716 dbo.usp_CongregationReport_Get reads neither Parish.Institution nor dbo.CongregationWork',
    CASE WHEN OBJECT_DEFINITION(OBJECT_ID(N'dbo.usp_CongregationReport_Get')) NOT LIKE N'%Parish.Institution %'
          AND OBJECT_DEFINITION(OBJECT_ID(N'dbo.usp_CongregationReport_Get')) NOT LIKE N'%dbo.CongregationWork%'
          AND OBJECT_DEFINITION(OBJECT_ID(N'dbo.usp_CongregationReport_Get')) NOT LIKE N'%a.WorkId%' THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'714 / 715 read neither dbo.CongregationWork',
    CASE WHEN OBJECT_DEFINITION(OBJECT_ID(N'dbo.usp_CongregationPresence_Manage')) NOT LIKE N'%dbo.CongregationWork%'
          AND OBJECT_DEFINITION(OBJECT_ID(N'dbo.usp_CongregationPresence_PortalManaged')) NOT LIKE N'%dbo.CongregationWork%' THEN 1 ELSE 0 END;

-- 710 Diocese.usp_Parish_Manage and 711 ParishAcutis.usp_Parish_Manage: delete of a parish that owns (E) and houses (F) institutions
INSERT INTO @Out EXEC Diocese.usp_Parish_Manage @ActionId = 3, @DioceseId = @DioceseId, @Id = @Parish2, @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'710 Diocese parish delete: owns / houses institutions -10', CASE WHEN @R = -10 AND (SELECT IsDeleted FROM dbo.Parish WHERE Id = @Parish2) = 0 THEN 1 ELSE 0 END;
INSERT INTO @Out2 EXEC ParishAcutis.usp_Parish_Manage @ActionId = 3, @Id = @Parish2, @UpdatedBy = 1;
SELECT @R = Result FROM @Out2; DELETE @Out2;
INSERT INTO @Check SELECT N'711 ParishAcutis parish delete: owns / houses institutions -14', CASE WHEN @R = -14 AND (SELECT IsDeleted FROM dbo.Parish WHERE Id = @Parish2) = 0 THEN 1 ELSE 0 END;
UPDATE dbo.Institution SET SponsorKind = 1, SponsorParishId = NULL WHERE Id = @E;   -- E no longer owned; F still lies in parish two
INSERT INTO @Out EXEC Diocese.usp_Parish_Manage @ActionId = 3, @DioceseId = @DioceseId, @Id = @Parish2, @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'710 Diocese parish delete: houses only -10', CASE WHEN @R = -10 THEN 1 ELSE 0 END;
UPDATE dbo.Institution SET SponsorKind = 2, SponsorParishId = @Parish2 WHERE Id = @E;

-- ------------------------------------------------------------------ part 2: several result sets, checked by eye (before the mission is deleted below)
INSERT INTO @Expect (Line) VALUES (N'712 Diocese.usp_Report_Manage 7 (search "Zz IN1 Test"): 2 rows, A (ParishName "Zz IN1 Test Mission, Zz Town", Mobile 5550001, IsManagedByParish 1, MemberCount 1) and E (MemberCount 0); TotalCount 2.');
INSERT INTO @Expect (Line) VALUES (N'713 dbo.usp_CongregationParishView_Get 1 (parish "Zz IN1 Test Parish"): 1 row, the test presence, WorkCount 1, HouseCount 0, ServingCount 0; TotalCount 1.');
INSERT INTO @Expect (Line) VALUES (N'713 dbo.usp_CongregationParishView_Get 3 (the test presence): profile row; no house; 1 work row D "Zz IN1 Test D Congregation Clinic", WorkTypeName = type 5, ParishInstitutionName NULL, StartedOn 1999-03-01.');
INSERT INTO @Expect (Line) VALUES (N'716 dbo.usp_CongregationReport_Get 1 (the test presence): WorkCount 2 (D F; I inactive, H deleted).');
INSERT INTO @Expect (Line) VALUES (N'716 dbo.usp_CongregationReport_Get 5 (the test presence): 3 rows D (ParishName "Zz IN1 Test Parish"), F (ParishName "Zz IN1 Test Parish Two"), I (IsActive 0, no parish); HeadName NULL; TotalCount 3.');
INSERT INTO @Expect (Line) VALUES (N'707 Parish.usp_Dashboard_Get (role 1): result set 7 lists A B C D by name (when role 1 may read feature 100); result set 3 tile 100 = 4.');
SELECT Line AS [EXPECT (part 2, in this order)] FROM @Expect ORDER BY RowNo;

EXEC Diocese.usp_Report_Manage @ActionId = 7, @DioceseId = @DioceseId, @Search = N'Zz IN1 Test';
EXEC dbo.usp_CongregationParishView_Get @ActionId = 1, @DioceseId = @DioceseId, @ParishId = @Parish;
EXEC dbo.usp_CongregationParishView_Get @ActionId = 3, @DioceseId = @DioceseId, @ParishId = @Parish, @Id = @Presence;
EXEC dbo.usp_CongregationReport_Get @ActionId = 1, @DioceseId = @DioceseId, @PresenceId = @Presence;
EXEC dbo.usp_CongregationReport_Get @ActionId = 5, @DioceseId = @DioceseId, @PresenceId = @Presence;
EXEC Parish.usp_Dashboard_Get @ParishId = @Parish, @UserId = 1, @RoleId = 1;

-- ------------------------------------------------------------------ part 1 again: the mission parish delete guards (708, 709), last because the final check deletes the mission
INSERT INTO @Out EXEC Parish.usp_MissionParish_Manage @ActionId = 3, @ParishId = @Parish, @Id = @Mission, @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'708 Parish portal mission delete: owns an institution -10', CASE WHEN @R = -10 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Diocese.usp_MissionParish_Manage @ActionId = 3, @DioceseId = @DioceseId, @Id = @Mission, @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'709 Diocese mission delete: owns an institution -10', CASE WHEN @R = -10 THEN 1 ELSE 0 END;
UPDATE dbo.Institution SET SponsorKind = 1, SponsorParishId = NULL, LocatedInParishId = @Mission WHERE Id = @A;   -- A now only lies in the mission
INSERT INTO @Out EXEC Parish.usp_MissionParish_Manage @ActionId = 3, @ParishId = @Parish, @Id = @Mission, @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'708 Parish portal mission delete: houses an institution -10', CASE WHEN @R = -10 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Diocese.usp_MissionParish_Manage @ActionId = 3, @DioceseId = @DioceseId, @Id = @Mission, @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'709 Diocese mission delete: houses an institution -10', CASE WHEN @R = -10 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Diocese.usp_MissionParish_Manage @ActionId = 3, @DioceseId = ISNULL((SELECT TOP (1) Id FROM dbo.Diocese WHERE Id <> @DioceseId AND IsDeleted = 0 ORDER BY Id), -1),
     @Id = @Mission, @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'709 mission of another diocese: not found 0 (no -10)', CASE WHEN @R = 0 THEN 1 ELSE 0 END;
UPDATE dbo.Institution SET LocatedInParishId = NULL WHERE Id = @A;
INSERT INTO @Out EXEC Parish.usp_MissionParish_Manage @ActionId = 3, @ParishId = @Parish, @Id = @Mission, @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'708 mission with no institution is deleted (1)', CASE WHEN @R = 1 AND (SELECT IsDeleted FROM dbo.Parish WHERE Id = @Mission) = 1 THEN 1 ELSE 0 END;

ROLLBACK TRANSACTION;

DROP TABLE IF EXISTS #Presence;

SELECT CASE WHEN Ok = 1 THEN N'PASS  ' ELSE N'FAIL  ' END + Name AS Result FROM @Check;
SELECT SUM(CASE WHEN Ok = 1 THEN 1 ELSE 0 END) AS Passed, SUM(CASE WHEN Ok = 0 THEN 1 ELSE 0 END) AS Failed, COUNT(1) AS Total FROM @Check;
