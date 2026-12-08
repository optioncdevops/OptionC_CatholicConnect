-- Database test of script 704 (Job Portal JP3: JobPortal.fn_SeekerAccount, fn_AccountBadge, usp_Profile_Manage).
-- Cases B1 to B9 (badges) and P1 to P12 (the section saves) of .claude/phases/JobPortal/phase-3-seeker-profile/TEST.md. Fictional rows (e-mails at example.invalid,
-- names "JP3 ...") and every change to existing dbo rows (a parish priest set, a skill made inactive) happen inside one transaction that is rolled back at the end.
-- The reads (ActionIds 1 and 2) return several result sets, which INSERT ... EXEC cannot take: they are checked by the end-to-end script (e2e-phase3.ps1).
-- Run: sqlcmd -C -I -b -i db-test-704-profile.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(300), @Ok bit, @Got nvarchar(max), @Json nvarchar(max);
DECLARE @R TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Result int);
DECLARE @D int, @P int, @V int, @Family int, @Member int, @Member2 int, @U1 int, @U2 int, @U3 int, @Ministry int, @Ministry2 int, @Presence int,
        @Institution int, @JobRole int, @Staff int;
DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);

-- places: a live main parish with a vicariate in a live diocese
SELECT TOP (1) @P = p.Id, @D = p.DioceseId, @V = p.VicariateId
FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL AND p.VicariateId IS NOT NULL
ORDER BY p.Id;

-- people: U1 a parish staff seeker (role 7), U2 a parish admin (a Poster), U3 another seeker (role 10 Member)
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted)
VALUES (@D, @P, N'jp3-seeker@example.invalid', 0x00, N'JP3', N'Seeker', 7, 1, 0, 0),
       (@D, @P, N'jp3-poster@example.invalid', 0x00, N'JP3', N'Poster', 1, 1, 0, 0),
       (@D, @P, N'jp3-other@example.invalid', 0x00, N'JP3', N'Other', 10, 1, 0, 0);
SELECT @U1 = Id FROM dbo.UserDetails WHERE Email = N'jp3-seeker@example.invalid';
SELECT @U2 = Id FROM dbo.UserDetails WHERE Email = N'jp3-poster@example.invalid';
SELECT @U3 = Id FROM dbo.UserDetails WHERE Email = N'jp3-other@example.invalid';

-- a family, the parishioner row of U1 and a parishioner M2 with no sign-in row (a kind-2 account)
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, IsActive, IsDeleted)
SELECT TOP (1) @P, N'JP3TEST', N'JP3 Family', N'0000000000', N'jp3-family@example.invalid', N'Test Street', N'Test City', N'00000', f.CountryId, 1, 0 FROM Parish.Family AS f;
SET @Family = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, IsActive, IsArchived, IsDeleted)
SELECT TOP (1) @P, @Family, @U1, N'JP3TEST1', N'JP3', N'Seeker', '1990-01-01', m.Gender, m.EthnicityId, m.RelationshipTypeId, N'0000000000', m.BloodGroupId, 1, 0, 0 FROM Parish.Member AS m;
SET @Member = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, Email, IsActive, IsArchived, IsDeleted)
SELECT TOP (1) @P, @Family, N'JP3TEST2', N'JP3', N'Parishioner', '1985-01-01', m.Gender, m.EthnicityId, m.RelationshipTypeId, N'0000000000', m.BloodGroupId, N'jp3-member@example.invalid', 1, 0, 0 FROM Parish.Member AS m;
SET @Member2 = SCOPE_IDENTITY();

-- accounts: seeker U1, poster U2, seeker U3, parishioner M2 (kind 2), an organization user (kind 3) and an inactive seeker
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, VicariateId, ParishId, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp3-seeker@example.invalid', 1, @U1, N'JP3', N'Seeker', 7, 1, @D, @V, @P, 1, 1, SYSUTCDATETIME()),
       (N'jp3-poster@example.invalid', 1, @U2, N'JP3', N'Poster', 1, 3, @D, @V, @P, 1, 1, SYSUTCDATETIME()),
       (N'jp3-other@example.invalid', 1, @U3, N'JP3', N'Other', 10, 1, @D, @V, @P, 1, 1, SYSUTCDATETIME()),
       (N'jp3-member@example.invalid', 2, @Member2, N'JP3', N'Parishioner', 10, 1, @D, @V, @P, 1, 1, SYSUTCDATETIME());
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp3-org@example.invalid', 3, 990311, N'JP3', N'Org', 3, 1, 990311, N'JP3 Organization', 1, 1, SYSUTCDATETIME()),
       (N'jp3-gone@example.invalid', 3, 990312, N'JP3', N'Gone', 3, 1, 990312, N'JP3 Gone', 1, 0, SYSUTCDATETIME());
DECLARE @A1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp3-seeker@example.invalid'),
        @A2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp3-poster@example.invalid'),
        @A3 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp3-other@example.invalid'),
        @AM int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp3-member@example.invalid'),
        @AO int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp3-org@example.invalid'),
        @AX int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp3-gone@example.invalid');

-- badge sources of U1: other clergy of P (role 11) and parish priest of P, an active ministry membership (and an exited one), a congregation membership, an
-- institution staff row
INSERT INTO dbo.ParishClergy (ParishId, UserId, RoleId) VALUES (@P, @U1, 11);
UPDATE dbo.Parish SET PastorId = @U1 WHERE Id = @P;
INSERT INTO Diocese.Ministry (DioceseId, Kind, Name, EstablishedOn, IsActive) VALUES (@D, 2, N'JP3 Council', '2000-01-01', 1);
SET @Ministry = SCOPE_IDENTITY();
INSERT INTO Diocese.Ministry (DioceseId, Kind, Name, EstablishedOn, IsActive) VALUES (@D, 2, N'JP3 Old Council', '2000-01-01', 1);
SET @Ministry2 = SCOPE_IDENTITY();
INSERT INTO Diocese.MinistryMember (MinistryId, UserId, ManagementRoleId, DateFrom, DateTo, Status)
SELECT @Ministry, @U1, MIN(Id), '2020-01-01', NULL, 1 FROM dbo.ManagementRole
UNION ALL
SELECT @Ministry2, @U1, MIN(Id), '2010-01-01', '2015-01-01', 3 FROM dbo.ManagementRole;
SELECT TOP (1) @Presence = cp.Id FROM dbo.CongregationPresence AS cp JOIN dbo.Congregation AS c ON c.Id = cp.CongregationId
WHERE cp.IsDeleted = 0 AND cp.Status = 1 AND c.IsDeleted = 0 AND c.IsActive = 1 ORDER BY cp.Id;
INSERT INTO dbo.CongregationMember (PresenceId, UserId, MemberStatus) VALUES (@Presence, @U1, 1);
INSERT INTO dbo.Institution (InstitutionTypeId, Name, SponsorKind, DioceseId, IsActive) SELECT TOP (1) Id, N'JP3 Institution', 1, @D, 1 FROM dbo.InstitutionType ORDER BY Id;
SET @Institution = SCOPE_IDENTITY();
INSERT INTO Institution.JobRole (InstitutionId, Name, RoleCategoryId) SELECT TOP (1) @Institution, N'JP3 Teacher', Id FROM dbo.InstitutionRoleCategory ORDER BY Id;
SET @JobRole = SCOPE_IDENTITY();
INSERT INTO dbo.InstitutionStaff (InstitutionId, UserId, JobRoleId, DateFrom, IsActive) VALUES (@Institution, @U1, @JobRole, '2020-01-01', 1);
SET @Staff = SCOPE_IDENTITY();
PRINT CONCAT(N'Setup: parish ', @P, N', accounts ', @A1, N' ', @A2, N' ', @A3, N' ', @AM, N' ', @AO, N' ', @AX, N', presence ', @Presence, N', institution ', @Institution);

-- B1 every badge kind 1 to 6 of the parish staff seeker, one each
SET @Case = N'B1 seeker U1: badge kinds 1,2,3,4,5,6 (one each)';
SELECT @Got = STRING_AGG(CONCAT(Kind, N''), N',') WITHIN GROUP (ORDER BY Kind) FROM JobPortal.fn_AccountBadge(@A1);
SET @Ok = CASE WHEN @Got = N'1,2,3,4,5,6' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- B2 the labels: parishioner of P, the parish priest wins over the other-clergy row of the same parish, the role of the user, the ministry, the congregation, the institution
SET @Case = N'B2 labels of kinds 1 to 6 (Pastor at P, not Associate Pastor)';
SELECT @Got = STRING_AGG(Label, N' | ') WITHIN GROUP (ORDER BY Kind) FROM JobPortal.fn_AccountBadge(@A1);
SET @Ok = CASE WHEN @Got = CONCAT(N'Parishioner of ', (SELECT Name FROM dbo.Parish WHERE Id = @P), N' | Pastor at ', (SELECT Name FROM dbo.Parish WHERE Id = @P),
                                  N' | Staff of ', (SELECT Name FROM dbo.Parish WHERE Id = @P), N' | Member of JP3 Council | Member of ',
                                  (SELECT c.Name FROM dbo.CongregationPresence AS cp JOIN dbo.Congregation AS c ON c.Id = cp.CongregationId WHERE cp.Id = @Presence),
                                  N' | Staff of JP3 Institution') THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- B3 the source ids: member, parish, user, ministry, congregation, institution
SET @Case = N'B3 source ids of kinds 1 to 6';
SELECT @Got = STRING_AGG(CONCAT(Kind, N':', SourceId), N',') WITHIN GROUP (ORDER BY Kind) FROM JobPortal.fn_AccountBadge(@A1);
SET @Ok = CASE WHEN @Got = CONCAT(N'1:', @Member, N',2:', @P, N',3:', @U1, N',4:', @Ministry, N',5:',
                                  (SELECT CongregationId FROM dbo.CongregationPresence WHERE Id = @Presence), N',6:', @Institution) THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- B4 not live / not current: the parish priest removed (the other-clergy row then shows), the membership left (status 6), the staff row ended yesterday, the
-- ministry inactive, the parishioner archived: kinds 1, 4, 5, 6 disappear, kind 2 becomes Associate Pastor
UPDATE dbo.Parish SET PastorId = NULL WHERE Id = @P;
UPDATE dbo.CongregationMember SET MemberStatus = 6 WHERE UserId = @U1;
UPDATE dbo.InstitutionStaff SET DateTo = DATEADD(DAY, -1, @Today) WHERE Id = @Staff;
UPDATE Diocese.Ministry SET IsActive = 0 WHERE Id = @Ministry;
UPDATE Parish.Member SET IsArchived = 1 WHERE Id = @Member;
SET @Case = N'B4 not live: only kinds 2 (Associate Pastor) and 3 remain';
SELECT @Got = STRING_AGG(CONCAT(Kind, N':', LEFT(Label, 16)), N',') WITHIN GROUP (ORDER BY Kind) FROM JobPortal.fn_AccountBadge(@A1);
SET @Ok = CASE WHEN @Got = N'2:Associate Pastor,3:Staff of ' + LEFT((SELECT Name FROM dbo.Parish WHERE Id = @P), 7) THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END
UPDATE dbo.Parish SET PastorId = @U1 WHERE Id = @P;
UPDATE dbo.CongregationMember SET MemberStatus = 1 WHERE UserId = @U1;
UPDATE dbo.InstitutionStaff SET DateTo = NULL WHERE Id = @Staff;
UPDATE Diocese.Ministry SET IsActive = 1 WHERE Id = @Ministry;
UPDATE Parish.Member SET IsArchived = 0 WHERE Id = @Member;

-- B5 an organization user: kind 7; B6 a parishioner without a sign-in row: kind 1 of its own member row; an inactive account: nothing
SET @Case = N'B5 organization account: 7:User of JP3 Organization; inactive account: no badge';
SELECT @Got = STRING_AGG(CONCAT(Kind, N':', SourceId, N':', Label), N',') FROM JobPortal.fn_AccountBadge(@AO);
SET @Ok = CASE WHEN @Got = N'7:990311:User of JP3 Organization' AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_AccountBadge(@AX)) THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

SET @Case = N'B6 parishioner account (kind 2): 1:its member; U3 (role 10, no source row): no badge';
SELECT @Got = STRING_AGG(CONCAT(Kind, N':', SourceId), N',') FROM JobPortal.fn_AccountBadge(@AM);
SET @Ok = CASE WHEN @Got = CONCAT(N'1:', @Member2) AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_AccountBadge(@A3)) THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- B7 save the badge choices: kind 3 shown, kind 4 hidden -> stored; B8 a badge that does not exist now -4; B9 the same badge twice -3, a kind as text -3
SET @Json = CONCAT(N'[{"Kind":3,"SourceId":', @U1, N',"IsShown":true},{"Kind":4,"SourceId":', @Ministry, N',"IsShown":false}]');
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 9, @AccountId = @A1, @Items = @Json;
SET @Case = N'B7 save badges: 1, kind 3 shown, kind 4 hidden';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
SET @Ok = CASE WHEN @Got = N'1' AND (SELECT STRING_AGG(CONCAT(Kind, N':', CAST(IsShown AS int)), N',') WITHIN GROUP (ORDER BY Kind) FROM JobPortal.ProfileBadge WHERE AccountId = @A1) = N'3:1,4:0' THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 9, @AccountId = @A1, @Items = N'[{"Kind":4,"SourceId":999999,"IsShown":true}]';
SET @Json = CONCAT(N'[{"Kind":4,"SourceId":', @Ministry, N',"IsShown":true}]');
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 9, @AccountId = @A3, @Items = @Json;        -- another account's badge
SET @Case = N'B8 a badge that does not exist now -4; another account''s badge -4; the stored choices unchanged';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
SET @Ok = CASE WHEN @Got = N'-4,-4' AND (SELECT COUNT(1) FROM JobPortal.ProfileBadge WHERE AccountId = @A1) = 2 THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

SET @Json = CONCAT(N'[{"Kind":3,"SourceId":', @U1, N',"IsShown":true},{"Kind":3,"SourceId":', @U1, N',"IsShown":false}]');
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 9, @AccountId = @A1, @Items = @Json;
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 9, @AccountId = @A1, @Items = N'[{"Kind":"x","SourceId":1,"IsShown":true}]';
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 9, @AccountId = @A1, @Items = N'[{"Kind":3,"SourceId":1,"IsShown":"yes"}]';
SET @Case = N'B9 badges: twice -3, a kind as text -3, IsShown not a boolean -3';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
SET @Ok = CASE WHEN @Got = N'-3,-3,-3' THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- P1 not a seeker: a Poster, an inactive account, an unknown account: -2 on every save
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 3, @AccountId = @A2, @Headline = N'x';
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 4, @AccountId = @AX, @Items = N'[]';
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 7, @AccountId = -1, @SkillIds = N'[]';
SET @Case = N'P1 not a current Job Seeker (Poster, inactive, unknown) -2 x3, nothing stored';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
SET @Ok = CASE WHEN @Got = N'-2,-2,-2' AND NOT EXISTS (SELECT 1 FROM JobPortal.Profile WHERE AccountId IN (@A2, @AX)) THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- P2 the summary: saved trimmed; a headline of 151 characters -3; whitespace only = NULL
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 3, @AccountId = @A1, @Headline = N'  Parish secretary  ', @About = N'About me.';
DECLARE @Long nvarchar(max) = REPLICATE(N'a', 151);
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 3, @AccountId = @A1, @Headline = @Long, @About = NULL;
SET @Long = REPLICATE(N'a', 2001);
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 3, @AccountId = @A1, @Headline = N'x', @About = @Long;
SET @Case = N'P2 summary: 1 (trimmed), headline 151 -3, about 2001 -3';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
SET @Ok = CASE WHEN @Got = N'1,-3,-3' AND (SELECT Headline FROM JobPortal.Profile WHERE AccountId = @A1) = N'Parish secretary' THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- P3 experiences: two saved in order (the second current, the first with end = start); refusals
SET @Json = N'[{"Title":"Secretary","Organization":"St. Example","Location":"Here","StartMonth":"2020-01-01T00:00:00","EndMonth":"2020-01-01","Description":"Office."},'
          + N'{"Title":"Clerk","Organization":"Diocese","Location":null,"StartMonth":"2021-03-01","EndMonth":null,"Description":null}]';
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 4, @AccountId = @A1, @Items = @Json;
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 4, @AccountId = @A1, @Items = N'[{"Title":"X","Organization":"Y","StartMonth":"2021-03-01","EndMonth":"2021-02-01"}]';
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 4, @AccountId = @A1, @Items = N'[{"Title":"X","Organization":"Y","StartMonth":"2021-03-02"}]';
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 4, @AccountId = @A1, @Items = N'[{"Title":"  ","Organization":"Y","StartMonth":"2021-03-01"}]';
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 4, @AccountId = @A1, @Items = N'[{"Title":"X","Organization":"Y","StartMonth":"March"}]';
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 4, @AccountId = @A1, @Items = N'{"Title":"X"}';
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 4, @AccountId = @A1, @Items = N'[1, 2]';
SELECT @Json = N'[' + STRING_AGG(CAST(N'{"Title":"T","Organization":"O","StartMonth":"2020-01-01"}' AS nvarchar(max)), N',') + N']' FROM (SELECT TOP (21) 1 AS x FROM sys.objects) AS t;
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 4, @AccountId = @A1, @Items = @Json;
SET @Json = REPLICATE(CAST(N' ' AS nvarchar(max)), 1000001);
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 4, @AccountId = @A1, @Items = @Json;
SET @Case = N'P3 experiences: 1; end before start, not the 1st, blank title, not a date, not an array, not objects, 21 rows, over 1,000,000 chars: -3 x8';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
SET @Ok = CASE WHEN @Got = N'1,-3,-3,-3,-3,-3,-3,-3,-3'
                AND (SELECT STRING_AGG(CONCAT(SortOrder, N':', Title, N':', StartMonth, N':', ISNULL(CONVERT(char(10), EndMonth, 23), N'-')), N',') WITHIN GROUP (ORDER BY SortOrder)
                     FROM JobPortal.ProfileExperience WHERE AccountId = @A1) = N'1:Secretary:2020-01-01:2020-01-01,2:Clerk:2021-03-01:-' THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- P4 education: saved; unknown level -4; year 1949 -3; end before start -3; 11 rows -3
SET @Json = N'[{"School":"St. Example School","Qualification":"Diploma","Field":"Accounts","EducationLevelId":3,"StartYear":2005,"EndYear":2008},{"School":"College","EducationLevelId":null,"StartYear":null,"EndYear":null}]';
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 5, @AccountId = @A1, @Items = @Json;
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 5, @AccountId = @A1, @Items = N'[{"School":"X","EducationLevelId":99}]';
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 5, @AccountId = @A1, @Items = N'[{"School":"X","StartYear":1949}]';
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 5, @AccountId = @A1, @Items = N'[{"School":"X","StartYear":2010,"EndYear":2009}]';
SELECT @Json = N'[' + STRING_AGG(CAST(N'{"School":"S"}' AS nvarchar(max)), N',') + N']' FROM (SELECT TOP (11) 1 AS x FROM sys.objects) AS t;
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 5, @AccountId = @A1, @Items = @Json;
SET @Case = N'P4 education: 1; unknown level -4; 1949 -3; end before start -3; 11 rows -3';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
SET @Ok = CASE WHEN @Got = N'1,-4,-3,-3,-3' AND (SELECT COUNT(1) FROM JobPortal.ProfileEducation WHERE AccountId = @A1) = 2 THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- P5 certifications: saved (expires = issued); http link -3; expires before issued -3; 21 rows -3
SET @Json = N'[{"Name":"First Aid","Issuer":"Red Cross","IssuedMonth":"2022-05-01","ExpiresMonth":"2022-05-01","Link":"https://example.org/c","Description":null}]';
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 6, @AccountId = @A1, @Items = @Json;
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 6, @AccountId = @A1, @Items = N'[{"Name":"X","Link":"http://example.org"}]';
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 6, @AccountId = @A1, @Items = N'[{"Name":"X","IssuedMonth":"2022-05-01","ExpiresMonth":"2022-04-01"}]';
SELECT @Json = N'[' + STRING_AGG(CAST(N'{"Name":"N"}' AS nvarchar(max)), N',') + N']' FROM (SELECT TOP (21) 1 AS x FROM sys.objects) AS t;
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 6, @AccountId = @A1, @Items = @Json;
SET @Case = N'P5 certifications: 1; http link -3; expires before issued -3; 21 rows -3';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
SET @Ok = CASE WHEN @Got = N'1,-3,-3,-3' AND (SELECT COUNT(1) FROM JobPortal.ProfileCertification WHERE AccountId = @A1) = 1 THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- P6 skills: three active saved in order; then one made inactive stays; an inactive skill not on the profile -4; unknown -4; twice -3; 51 -3; 0 -3
DECLARE @K1 int, @K2 int, @K3 int, @K4 int;
SELECT @K1 = MIN(Id) FROM JobPortal.Skill WHERE IsActive = 1;
SELECT @K2 = MIN(Id) FROM JobPortal.Skill WHERE IsActive = 1 AND Id > @K1;
SELECT @K3 = MIN(Id) FROM JobPortal.Skill WHERE IsActive = 1 AND Id > @K2;
SELECT @K4 = MIN(Id) FROM JobPortal.Skill WHERE IsActive = 1 AND Id > @K3;
SET @Json = CONCAT(N'[', @K3, N',', @K1, N',', @K2, N']');
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 7, @AccountId = @A1, @SkillIds = @Json;
UPDATE JobPortal.Skill SET IsActive = 0 WHERE Id IN (@K3, @K4);
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 7, @AccountId = @A1, @SkillIds = @Json;
SET @Json = CONCAT(N'[', @K1, N',', @K4, N']');
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 7, @AccountId = @A1, @SkillIds = @Json;
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 7, @AccountId = @A1, @SkillIds = N'[999999]';
SET @Json = CONCAT(N'[', @K1, N',', @K1, N']');
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 7, @AccountId = @A1, @SkillIds = @Json;
SELECT @Json = N'[' + STRING_AGG(CAST(Id AS nvarchar(max)), N',') + N']' FROM (SELECT TOP (51) Id FROM JobPortal.Skill WHERE IsActive = 1 ORDER BY Id) AS t;
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 7, @AccountId = @A1, @SkillIds = @Json;
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 7, @AccountId = @A1, @SkillIds = N'[0]';
SET @Case = N'P6 skills: 1; an inactive one already on the profile kept 1; inactive not on it -4; unknown -4; twice -3; 51 -3; 0 -3';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
SET @Ok = CASE WHEN @Got = N'1,1,-4,-4,-3,-3,-3'
                AND (SELECT STRING_AGG(CONCAT(SkillId, N''), N',') WITHIN GROUP (ORDER BY SortOrder) FROM JobPortal.ProfileSkill WHERE AccountId = @A1) = CONCAT(@K3, N',', @K1, N',', @K2)
               THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- P7 languages: saved; the same name in another letter case -3; unknown level -4; 11 rows -3; a name of 51 -3
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 8, @AccountId = @A1, @Items = N'[{"Name":"English","LevelId":4},{"Name":"Spanish","LevelId":2}]';
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 8, @AccountId = @A1, @Items = N'[{"Name":"English","LevelId":4},{"Name":"english","LevelId":2}]';
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 8, @AccountId = @A1, @Items = N'[{"Name":"French","LevelId":9}]';
SELECT @Json = N'[' + STRING_AGG(CAST(CONCAT(N'{"Name":"L', n, N'","LevelId":1}') AS nvarchar(max)), N',') + N']' FROM (SELECT TOP (11) ROW_NUMBER() OVER (ORDER BY object_id) AS n FROM sys.objects) AS t;
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 8, @AccountId = @A1, @Items = @Json;
SET @Json = CONCAT(N'[{"Name":"', REPLICATE(N'x', 51), N'","LevelId":1}]');
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 8, @AccountId = @A1, @Items = @Json;
SET @Case = N'P7 languages: 1; same name other case -3; unknown level -4; 11 rows -3; name 51 -3';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
SET @Ok = CASE WHEN @Got = N'1,-3,-4,-3,-3' AND (SELECT COUNT(1) FROM JobPortal.ProfileLanguage WHERE AccountId = @A1) = 2 THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- P8 another account: U3 saves its own experience; U1's rows are unchanged, U3 never reaches them
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 4, @AccountId = @A3, @Items = N'[{"Title":"Other","Organization":"O","StartMonth":"2019-01-01"}]';
SET @Case = N'P8 other account: 1, each account keeps its own rows';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') FROM @R;
SET @Ok = CASE WHEN @Got = N'1' AND (SELECT COUNT(1) FROM JobPortal.ProfileExperience WHERE AccountId = @A1) = 2
                AND (SELECT COUNT(1) FROM JobPortal.ProfileExperience WHERE AccountId = @A3) = 1 THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- P9 an empty list clears a section; the profile row stays
INSERT INTO @R (Result) EXEC JobPortal.usp_Profile_Manage @ActionId = 6, @AccountId = @A1, @Items = N'[]';
SET @Case = N'P9 empty certifications: 1, the section is empty';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') FROM @R;
SET @Ok = CASE WHEN @Got = N'1' AND NOT EXISTS (SELECT 1 FROM JobPortal.ProfileCertification WHERE AccountId = @A1) AND EXISTS (SELECT 1 FROM JobPortal.Profile WHERE AccountId = @A1) THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- P10 an unknown ActionId THROWs 50001
SET @Case = N'P10 unknown ActionId: THROW 50001';
BEGIN TRY
    SAVE TRANSACTION BeforeThrow;
    EXEC JobPortal.usp_Profile_Manage @ActionId = 10, @AccountId = @A1;
    SET @Got = N'no error';
END TRY
BEGIN CATCH
    SET @Got = CONCAT(ERROR_NUMBER(), N'');
END CATCH
SET @Ok = CASE WHEN @Got = N'50001' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
