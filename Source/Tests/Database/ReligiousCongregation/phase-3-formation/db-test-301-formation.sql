-- Database cases of scripts 300 and 301 (phase RC3): the three new men's stages (seeded, offered by type, accepted by the religious person save of a seminarian and refused
-- for the wrong type), every ActionId of dbo.usp_CongregationFormation_Manage (1 formation list: the in-formation rule, current stage and since, kind, stage filter, search,
-- sort, paging, other type, other diocese; 2 member history: religious person, pastor, other type, other diocese; 3 stage options of each type) and the unknown ActionId.
-- Everything runs inside ONE transaction on fictional dioceses, masters, presences, persons and a pastor and is rolled back at the end; no row stays. Single-result actions are
-- asserted (a Pass / FAIL line per case and a summary); actions 1 and 2 return two result sets each, so they are read by row-count probes where possible and otherwise printed
-- with the expected rows in the PRINT line above them (as in RC1 and RC2).
-- Run: sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-301-formation.sql   (the password only through SQLCMDPASSWORD, never in a file)
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @log TABLE (No int IDENTITY (1, 1), CaseName nvarchar(200), Actual int NULL, Expected int NULL);
DECLARE @r2 TABLE (Result int, PreviousPhotoFileName nvarchar(255));
DECLARE @opt TABLE (Id int, Name nvarchar(100));
DECLARE @v int;

-- ===== script 300: the seeded stages =====
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'S1 stages 15 to 17 exist, active, for men', COUNT(1), 3 FROM dbo.FormationStage WHERE Id IN (15, 16, 17) AND IsActive = 1 AND IsForWomen = 0;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'S2 names Temporary Professed / Perpetually Professed / Diaconate', COUNT(1), 3 FROM dbo.FormationStage
WHERE (Id = 15 AND Name = N'Temporary Professed') OR (Id = 16 AND Name = N'Perpetually Professed') OR (Id = 17 AND Name = N'Diaconate');
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'S3 the 14 earlier stages unchanged in count', COUNT(1), 14 FROM dbo.FormationStage WHERE Id BETWEEN 1 AND 14;

-- ===== test data =====
DECLARE @d int, @o int;
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ RC3 Test Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ RC3 Other Diocese'); SET @o = SCOPE_IDENTITY();
DECLARE @country int = (SELECT TOP (1) c.Id FROM dbo.Country AS c WHERE c.IsActive = 1 AND NOT EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id AND s.IsActive = 1) ORDER BY c.Id);
DECLARE @desig int = (SELECT TOP (1) Id FROM dbo.Designation WHERE IsForReligious = 1 AND IsActive = 1 ORDER BY Id);

DECLARE @cm int, @cw int;
INSERT INTO dbo.Congregation (CongregationType, Name, Abbreviation, CanonicalRight, InstituteForm) VALUES (1, N'ZZ RC3 Men One', N'ZR3M', 1, 1); SET @cm = SCOPE_IDENTITY();
INSERT INTO dbo.Congregation (CongregationType, Name, Abbreviation, CanonicalRight, InstituteForm) VALUES (2, N'ZZ RC3 Women One', N'ZR3W', 1, 1); SET @cw = SCOPE_IDENTITY();
DECLARE @pm int, @pw int, @po int;
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId) VALUES (@d, @cm); SET @pm = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId) VALUES (@d, @cw); SET @pw = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId) VALUES (@o, @cm); SET @po = SCOPE_IDENTITY();

-- persons (last names sort in this order): A brother in temporary vows, B seminarian, C brother In Formation with a perpetual date, D brother without any stage row,
-- E brother perpetually professed (date), F brother whose latest stage is 16, G ordained priest without a perpetual date, H retired brother, I sister, J man of the other diocese
DECLARE @pA int, @pB int, @pC int, @pD int, @pE int, @pF int, @pG int, @pH int, @pI int, @pJ int;
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (8, @d, N'Zzadam', N'Zzrcthree A Brother', '1995-01-01', @desig, N'0000000000', N'zz.rc3.a@example.org', N'Line', N'Town', N'00001', @country); SET @pA = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (35, @d, N'Zzbasil', N'Zzrcthree B Seminarian', '2000-01-01', @desig, N'0000000000', N'zz.rc3.b@example.org', N'Line', N'Town', N'00001', @country); SET @pB = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (8, @d, N'Zzcyril', N'Zzrcthree C Brother', '1990-01-01', @desig, N'0000000000', N'zz.rc3.c@example.org', N'Line', N'Town', N'00001', @country); SET @pC = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (8, @d, N'Zzdavid', N'Zzrcthree D Brother', '1998-01-01', @desig, N'0000000000', N'zz.rc3.d@example.org', N'Line', N'Town', N'00001', @country); SET @pD = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (8, @d, N'Zzeli', N'Zzrcthree E Brother', '1980-01-01', @desig, N'0000000000', N'zz.rc3.e@example.org', N'Line', N'Town', N'00001', @country); SET @pE = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (8, @d, N'Zzfelix', N'Zzrcthree F Brother', '1981-01-01', @desig, N'0000000000', N'zz.rc3.f@example.org', N'Line', N'Town', N'00001', @country); SET @pF = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (8, @d, N'Zzgreg', N'Zzrcthree G Priest', '1975-01-01', @desig, N'0000000000', N'zz.rc3.g@example.org', N'Line', N'Town', N'00001', @country); SET @pG = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPersonSacrament (PersonId, OrdinationDate) VALUES (@pG, '2005-06-01');
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (8, @d, N'Zzhugo', N'Zzrcthree H Brother', '1950-01-01', @desig, N'0000000000', N'zz.rc3.h@example.org', N'Line', N'Town', N'00001', @country); SET @pH = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (9, @d, N'Zzirene', N'Zzrcthree I Sister', '1999-01-01', @desig, N'0000000000', N'zz.rc3.i@example.org', N'Line', N'Town', N'00001', @country); SET @pI = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (8, @o, N'Zzjonah', N'Zzrcthree J Other', '1996-01-01', @desig, N'0000000000', N'zz.rc3.j@example.org', N'Line', N'Town', N'00001', @country); SET @pJ = SCOPE_IDENTITY();

INSERT INTO dbo.ReligiousPersonFormation (PersonId, FormationStageId, Institution, HeadOfInstitution, DateFrom, DateTo, SortOrder) VALUES
    (@pA, 7, N'Novitiate House', N'Head', '2016-08-01', '2017-08-01', 2), (@pA, 5, N'Postulancy House', N'Head', '2015-08-01', '2016-07-31', 1),
    (@pA, 15, N'Scholasticate', N'Head', '2017-08-15', '2024-08-15', 3),
    (@pB, 2, N'Philosophy College', N'Rector', '2019-06-01', '2022-04-30', 1), (@pB, 4, N'Theology College', N'Rector', '2022-06-01', '2026-04-30', 2),
    (@pC, 15, N'Scholasticate', N'Head', '2012-01-01', '2018-01-01', 1),
    (@pE, 15, N'Scholasticate', N'Head', '2005-01-01', '2010-01-01', 1),
    (@pF, 15, N'Scholasticate', N'Head', '2006-01-01', '2011-01-01', 1), (@pF, 16, N'Province', N'Provincial', '2011-01-02', '2011-01-02', 2),
    (@pH, 7, N'Novitiate House', N'Head', '1970-01-01', '1971-01-01', 1),
    (@pI, 11, N'Novitiate', N'Mistress', '2020-01-01', '2021-01-01', 1), (@pI, 12, N'Juniorate', N'Mistress', '2021-02-01', '2025-02-01', 2),
    (@pJ, 7, N'Novitiate House', N'Head', '2020-01-01', '2021-01-01', 1);

-- pastor (a men's member; his formation lives in Diocese.PersonFormation)
DECLARE @uP int;
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, N'zz.rc3.pastor@example.org', 0x00, N'Zzkevin', N'Zzrcthree K Pastor', 6); SET @uP = SCOPE_IDENTITY();
INSERT INTO Diocese.Person (UserId, DioceseId) VALUES (@uP, @d);
INSERT INTO Diocese.PersonFormation (UserId, FormationStageId, Institution, DateFrom, DateTo, Head) VALUES (@uP, 4, N'Major Seminary', '1990-06-01', '1994-04-30', N'Rector'), (@uP, 17, N'Cathedral', '1994-05-01', '1995-05-01', N'Bishop');

DECLARE @mA int, @mB int, @mC int, @mD int, @mE int, @mF int, @mG int, @mH int, @mI int, @mJ int, @mP int;
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, EntryDate, FirstProfessionDate, MemberStatus) VALUES (@pm, @pA, '2015-08-01', '2017-08-15', 1); SET @mA = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, EntryDate, MemberStatus) VALUES (@pm, @pB, '2019-06-01', 1); SET @mB = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, EntryDate, FirstProfessionDate, PerpetualProfessionDate, MemberStatus) VALUES (@pm, @pC, '2010-01-01', '2012-01-01', '2018-01-01', 2); SET @mC = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, EntryDate, MemberStatus) VALUES (@pm, @pD, '2024-01-01', 1); SET @mD = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, FirstProfessionDate, PerpetualProfessionDate, MemberStatus) VALUES (@pm, @pE, '2005-01-01', '2010-01-01', 1); SET @mE = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, MemberStatus) VALUES (@pm, @pF, 1); SET @mF = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, MemberStatus) VALUES (@pm, @pG, 1); SET @mG = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, MemberStatus) VALUES (@pm, @pH, 3); SET @mH = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, EntryDate, FirstProfessionDate, MemberStatus) VALUES (@pw, @pI, '2019-01-01', '2021-02-01', 1); SET @mI = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, MemberStatus) VALUES (@po, @pJ, 2); SET @mJ = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationMember (PresenceId, UserId, MemberStatus) VALUES (@pm, @uP, 2); SET @mP = SCOPE_IDENTITY();

-- ===== action 3: stage options =====
DELETE FROM @opt; INSERT INTO @opt EXEC dbo.usp_CongregationFormation_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'O1 men options: 10 stages', COUNT(1), 10 FROM @opt;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'O2 men options hold 15, 16, 17', COUNT(1), 3 FROM @opt WHERE Id IN (15, 16, 17);
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'O3 men options hold no women stage', COUNT(1), 0 FROM @opt WHERE Id BETWEEN 8 AND 14;
DELETE FROM @opt; INSERT INTO @opt EXEC dbo.usp_CongregationFormation_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 2;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'O4 women options: stages 8 to 14 only', COUNT(1), 7 FROM @opt WHERE Id BETWEEN 8 AND 14;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'O5 women options hold no men stage', COUNT(1), 0 FROM @opt WHERE Id NOT BETWEEN 8 AND 14;

-- ===== the religious person form accepts the new stages for its type =====
DECLARE @fs dbo.ReligiousFormationType;
INSERT INTO @fs (RowNo, FormationStageId, Institution, HeadOfInstitution, DateFrom, DateTo) VALUES (1, 4, N'Theology College', N'Rector', '2022-06-01', '2026-04-30'),
    (2, 15, N'Scholasticate', N'Head', '2023-01-01', '2024-01-01'), (3, 17, N'Cathedral', N'Bishop', '2024-02-01', '2024-06-01');
DELETE FROM @r2; INSERT INTO @r2 EXEC dbo.usp_ReligiousPerson_Manage @ActionId = 2, @DioceseId = @d, @PersonType = 35, @Id = @pB, @FirstName = N'Zzbasil', @LastName = N'Zzrcthree B Seminarian',
    @DateOfBirth = '2000-01-01', @DesignationId = @desig, @Mobile = N'0000000000', @Email = N'zz.rc3.b@example.org', @AddressLine1 = N'Line', @City = N'Town', @ZipCode = N'00001',
    @CountryId = @country, @Formations = @fs, @UpdatedBy = 1;
SELECT @v = Result FROM @r2; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'P1 seminarian save with Temporary Professed and Diaconate', @v, 1);
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'P2 the three rows are stored', COUNT(1), 3 FROM dbo.ReligiousPersonFormation WHERE PersonId = @pB;
DECLARE @fw dbo.ReligiousFormationType;
INSERT INTO @fw (RowNo, FormationStageId, Institution, HeadOfInstitution, DateFrom, DateTo) VALUES (1, 12, N'Juniorate', N'Mistress', '2023-01-01', '2024-01-01');
DELETE FROM @r2; INSERT INTO @r2 EXEC dbo.usp_ReligiousPerson_Manage @ActionId = 2, @DioceseId = @d, @PersonType = 35, @Id = @pB, @FirstName = N'Zzbasil', @LastName = N'Zzrcthree B Seminarian',
    @DateOfBirth = '2000-01-01', @DesignationId = @desig, @Mobile = N'0000000000', @Email = N'zz.rc3.b@example.org', @AddressLine1 = N'Line', @City = N'Town', @ZipCode = N'00001',
    @CountryId = @country, @Formations = @fw, @UpdatedBy = 1;
SELECT @v = Result FROM @r2; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'P3 seminarian save with a women''s stage refused', @v, -11);
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'P4 the refused save left the rows', COUNT(1), 3 FROM dbo.ReligiousPersonFormation WHERE PersonId = @pB;
-- the stored rows of B are now Theology 2022, Temporary Professed 2023, Diaconate 2024 -> current stage Diaconate since 2024-02-01

-- ===== action 1: formation list =====
PRINT '--- F1 men list (default sort name): A Brother (Brother, Temporary Professed, since 2017-08-15), B Seminarian (Seminarian, Diaconate, 2024-02-01),';
PRINT '    C Brother (Brother, Temporary Professed, 2012-01-01, In Formation with a perpetual date), D Brother (Brother, no stage); total 4';
PRINT '    (left out: E perpetual date, F latest stage 16, G ordained, H retired, the pastor, the sister and the man of the other diocese)';
EXEC dbo.usp_CongregationFormation_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @PageSize = 50;
PRINT '--- F2 men list, stage filter 15: A Brother, C Brother; total 2';
EXEC dbo.usp_CongregationFormation_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @FormationStageId = 15, @PageSize = 50;
PRINT '--- F3 men list, search Zzbas: B Seminarian; total 1';
EXEC dbo.usp_CongregationFormation_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @Search = N'Zzbas';
PRINT '--- F4 men list, sort since descending, page 1 of size 2: B Seminarian (2024-02-01), A Brother (2017-08-15); total 4';
EXEC dbo.usp_CongregationFormation_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @SortBy = N'since', @SortDescending = 1, @PageSize = 2;
PRINT '--- F5 men list, sort stage ascending (D no stage, B Diaconate, A and C Temporary Professed by name), page 2 of size 2: A Brother, C Brother; total 4';
EXEC dbo.usp_CongregationFormation_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @SortBy = N'stage', @PageNumber = 2, @PageSize = 2;
PRINT '--- F6 women list: I Sister (Sister, Professed Sister/Temporary Professed Sister, 2021-02-01); total 1';
EXEC dbo.usp_CongregationFormation_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 2, @PresenceId = @pw;
PRINT '--- F7 the men presence asked with the Women type: no row; total 0';
EXEC dbo.usp_CongregationFormation_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 2, @PresenceId = @pm;
PRINT '--- F8 the presence of the other diocese asked by the test diocese: no row; total 0';
EXEC dbo.usp_CongregationFormation_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @po;

-- ===== action 2: member history =====
PRINT '--- H1 history of A: member (A, kind 2); rows Postulancy 2015, Novitiate 2016, Temporary Professed 2017 (date order, not SortOrder)';
EXEC dbo.usp_CongregationFormation_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 1, @Id = @mA;
PRINT '--- H2 history of the pastor: member (UserId, kind 1); rows Theology 1990, Diaconate 1994 (Head as HeadOfInstitution)';
EXEC dbo.usp_CongregationFormation_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 1, @Id = @mP;
PRINT '--- H3 history of the sister: member (kind 4); rows Novice 2020, Professed Sister/Temporary Professed Sister 2021';
EXEC dbo.usp_CongregationFormation_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 2, @Id = @mI;
PRINT '--- H4 history of A asked with the Women type: no member row, no stage row';
EXEC dbo.usp_CongregationFormation_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 2, @Id = @mA;
PRINT '--- H5 history of J (other diocese) asked by the test diocese: no member row, no stage row';
EXEC dbo.usp_CongregationFormation_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 1, @Id = @mJ;
UPDATE dbo.CongregationMember SET IsDeleted = 1 WHERE Id = @mD;
PRINT '--- H6 history of an unlinked (deleted) member: no member row, no stage row';
EXEC dbo.usp_CongregationFormation_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 1, @Id = @mD;
PRINT '--- F9 men list after D was unlinked: A, B, C; total 3';
EXEC dbo.usp_CongregationFormation_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm;

PRINT '--- Assertions';
SELECT No, CaseName, Actual, Expected, CASE WHEN Actual = Expected THEN N'Pass' ELSE N'FAIL' END AS Outcome FROM @log ORDER BY No;
SELECT COUNT(1) AS Cases, SUM(CASE WHEN Actual = Expected THEN 1 ELSE 0 END) AS Passed FROM @log;

ROLLBACK TRANSACTION;
GO

-- unknown ActionId (after the rollback: nothing to undo)
BEGIN TRY EXEC dbo.usp_CongregationFormation_Manage @ActionId = 4, @DioceseId = 0, @CongregationType = 1; PRINT 'U1 FAIL'; END TRY BEGIN CATCH PRINT CONCAT('U1 Pass: usp_CongregationFormation_Manage 4 -> ', ERROR_MESSAGE()); END CATCH
SELECT (SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'ZZ RC3%') AS LeftoverMasters, (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'ZZ RC3%') AS LeftoverDioceses,
       (SELECT COUNT(1) FROM dbo.ReligiousPerson WHERE LastName LIKE N'Zzrcthree%') AS LeftoverPersons, (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email LIKE N'zz.rc3.%') AS LeftoverUsers;
GO
