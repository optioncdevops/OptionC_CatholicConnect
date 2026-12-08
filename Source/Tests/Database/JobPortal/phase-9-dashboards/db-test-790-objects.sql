-- Database test of script 790 (Job Portal JP9: IX_Interview_StartsAt, JobPortal.fn_ProfileCompleteness, JobPortal.fn_AccountUnderAge).
-- Cases O1 to O3 of .claude/phases/JobPortal/phase-9-dashboards/TEST.md. Fictional rows (e-mails at example.invalid, organization ids 990901 to 990909, family
-- code JP9DBT) inside one transaction that is rolled back at the end.
-- O1 compares the function with the eight rules of D3-6 written out again here (the procedure's ninth result set cannot be captured by INSERT ... EXEC; the
-- equality with usp_Profile_Manage 1 through the API is E9-02 of e2e-phase9.ps1).
-- Run: sqlcmd -C -I -b -i db-test-790-objects.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(300), @Ok bit, @Got nvarchar(max);
DECLARE @Now datetime2(3) = SYSUTCDATETIME();
DECLARE @D int = (SELECT TOP (1) d.Id FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 ORDER BY d.Id);
DECLARE @P int = (SELECT TOP (1) p.Id FROM dbo.Parish AS p WHERE p.IsDeleted = 0 ORDER BY p.Id);
DECLARE @Skill1 int, @Skill2 int, @Skill3 int;
SELECT @Skill1 = MIN(Id) FROM JobPortal.Skill;
SELECT @Skill2 = MIN(Id) FROM JobPortal.Skill WHERE Id > @Skill1;
SELECT @Skill3 = MIN(Id) FROM JobPortal.Skill WHERE Id > @Skill2;

-- seven profiles (source 3, organization seekers): empty, partial, full, 2 skills, 3 skills, no résumé, no preference
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp9-o-empty@example.invalid', 3, 990901, N'Emma', N'Empty', 3, 1, @D, 990901, N'JP9 Org O', 1, 1, @Now),
       (N'jp9-o-part@example.invalid', 3, 990902, N'Paul', N'Partial', 3, 1, @D, 990901, N'JP9 Org O', 1, 1, @Now),
       (N'jp9-o-full@example.invalid', 3, 990903, N'Fay', N'Full', 3, 1, @D, 990901, N'JP9 Org O', 1, 1, @Now),
       (N'jp9-o-two@example.invalid', 3, 990904, N'Tom', N'Two', 3, 1, @D, 990901, N'JP9 Org O', 1, 1, @Now),
       (N'jp9-o-three@example.invalid', 3, 990905, N'Tia', N'Three', 3, 1, @D, 990901, N'JP9 Org O', 1, 1, @Now),
       (N'jp9-o-nores@example.invalid', 3, 990906, N'Nora', N'NoResume', 3, 1, @D, 990901, N'JP9 Org O', 1, 1, @Now),
       (N'jp9-o-nopref@example.invalid', 3, 990907, N'Ned', N'NoPref', 3, 1, @D, 990901, N'JP9 Org O', 0, 1, @Now);
DECLARE @Profiles TABLE (Id int PRIMARY KEY, Name nvarchar(20));
INSERT INTO @Profiles SELECT Id, LastName FROM JobPortal.Account WHERE Email LIKE N'jp9-o-%@example.invalid';
DECLARE @Part int = (SELECT Id FROM @Profiles WHERE Name = N'Partial'), @Full int = (SELECT Id FROM @Profiles WHERE Name = N'Full'),
        @Two int = (SELECT Id FROM @Profiles WHERE Name = N'Two'), @Three int = (SELECT Id FROM @Profiles WHERE Name = N'Three'),
        @NoRes int = (SELECT Id FROM @Profiles WHERE Name = N'NoResume'), @NoPref int = (SELECT Id FROM @Profiles WHERE Name = N'NoPref');

INSERT INTO JobPortal.Profile (AccountId, Headline, About) VALUES (@Part, N'Organist', NULL), (@Full, N'Sacristan', N'About Fay.'), (@NoRes, N'Cook', N'About Nora.'), (@NoPref, N'Cantor', N'About Ned.'), (@Two, NULL, NULL), (@Three, NULL, NULL);
INSERT INTO JobPortal.ProfileExperience (AccountId, SortOrder, Title, Organization, StartMonth)
SELECT a, 1, N'Helper', N'Parish', '2020-01-01' FROM (VALUES (@Full), (@NoRes), (@NoPref)) AS v (a);
INSERT INTO JobPortal.ProfileEducation (AccountId, SortOrder, School)
SELECT a, 1, N'School' FROM (VALUES (@Full), (@NoRes), (@NoPref)) AS v (a);
INSERT INTO JobPortal.ProfileSkill (AccountId, SkillId, SortOrder)
SELECT a, s, o FROM (VALUES (@Full, @Skill1, 1), (@Full, @Skill2, 2), (@Full, @Skill3, 3), (@Two, @Skill1, 1), (@Two, @Skill2, 2), (@Three, @Skill1, 1), (@Three, @Skill2, 2), (@Three, @Skill3, 3),
                           (@NoRes, @Skill1, 1), (@NoRes, @Skill2, 2), (@NoRes, @Skill3, 3), (@NoPref, @Skill1, 1), (@NoPref, @Skill2, 2), (@NoPref, @Skill3, 3)) AS v (a, s, o);
INSERT INTO JobPortal.ProfileLanguage (AccountId, SortOrder, Name, LevelId) SELECT a, 1, N'English', 3 FROM (VALUES (@Full), (@NoRes), (@NoPref)) AS v (a);
INSERT INTO JobPortal.Resume (AccountId, Name, FileName, FileType, SizeBytes, IsDefault)
SELECT a, N'CV', CONCAT(N'jp9-', a, N'.pdf'), N'pdf', 100, 1 FROM (VALUES (@Full), (@NoPref), (@Part)) AS v (a);
INSERT INTO JobPortal.Preference (AccountId, OpenToWork) SELECT a, 0 FROM (VALUES (@Full), (@NoRes), (@Two)) AS v (a);

-- O1 the function equals the eight rules of D3-6 for every profile, in order
SET @Got = (SELECT STRING_AGG(CONCAT(pf.Name, N':', f.SortOrder, f.Code, N'=', CAST(f.IsDone AS int)), N' ') WITHIN GROUP (ORDER BY pf.Id, f.SortOrder)
            FROM @Profiles AS pf
            CROSS APPLY JobPortal.fn_ProfileCompleteness(pf.Id) AS f
            CROSS APPLY (VALUES
                (1, N'headline', CASE WHEN (SELECT Headline FROM JobPortal.Profile WHERE AccountId = pf.Id) IS NULL THEN 0 ELSE 1 END),
                (2, N'about', CASE WHEN (SELECT About FROM JobPortal.Profile WHERE AccountId = pf.Id) IS NULL THEN 0 ELSE 1 END),
                (3, N'experience', SIGN((SELECT COUNT(1) FROM JobPortal.ProfileExperience WHERE AccountId = pf.Id))),
                (4, N'education', SIGN((SELECT COUNT(1) FROM JobPortal.ProfileEducation WHERE AccountId = pf.Id))),
                (5, N'skills', CASE WHEN (SELECT COUNT(1) FROM JobPortal.ProfileSkill WHERE AccountId = pf.Id) >= 3 THEN 1 ELSE 0 END),
                (6, N'languages', SIGN((SELECT COUNT(1) FROM JobPortal.ProfileLanguage WHERE AccountId = pf.Id))),
                (7, N'resume', SIGN((SELECT COUNT(1) FROM JobPortal.Resume WHERE AccountId = pf.Id))),
                (8, N'preferences', SIGN((SELECT COUNT(1) FROM JobPortal.Preference WHERE AccountId = pf.Id)))) AS e (SortOrder, Code, IsDone)
            WHERE e.SortOrder = f.SortOrder AND (e.Code <> f.Code OR e.IsDone <> f.IsDone));
SET @Case = N'O1 fn_ProfileCompleteness equals the D3-6 rules for 7 profiles (no row differs)';
SET @Ok = CASE WHEN @Got IS NULL AND (SELECT COUNT(1) FROM @Profiles AS pf CROSS APPLY JobPortal.fn_ProfileCompleteness(pf.Id) AS f) = 56 THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N'row count'); END

SET @Got = (SELECT STRING_AGG(CONCAT(f.Code, N'=', CAST(f.IsDone AS int)), N',') WITHIN GROUP (ORDER BY f.SortOrder) FROM JobPortal.fn_ProfileCompleteness(@Part) AS f)
           + N' | ' + (SELECT STRING_AGG(CAST(f.IsDone AS nchar(1)), N'') WITHIN GROUP (ORDER BY f.SortOrder) FROM JobPortal.fn_ProfileCompleteness(@Full) AS f)
           + N' | ' + (SELECT STRING_AGG(CAST(f.IsDone AS nchar(1)), N'') WITHIN GROUP (ORDER BY f.SortOrder) FROM JobPortal.fn_ProfileCompleteness(@Two) AS f)
           + N' | ' + (SELECT STRING_AGG(CAST(f.IsDone AS nchar(1)), N'') WITHIN GROUP (ORDER BY f.SortOrder) FROM JobPortal.fn_ProfileCompleteness(@Three) AS f)
           + N' | ' + CONCAT((SELECT COUNT(1) FROM JobPortal.fn_ProfileCompleteness(NULL)), N'');
SET @Case = N'O1b fixed order and values: partial, full 11111111, 2 skills not done, 3 skills done, no row for NULL';
SET @Ok = CASE WHEN @Got = N'headline=1,about=0,experience=0,education=0,skills=0,languages=0,resume=1,preferences=0 | 11111111 | 00000001 | 00001000 | 0' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- O2 the live minor rule. Source 1: a parish-site user whose parish record says 10 years old (stale IsAdult = 1); source 2: parishioners under 18 and adult
-- (the column DateOfBirth is NOT NULL, so the rule's "no birth date" branch cannot be reached with stored data); source 3: the stored flag either way.
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted)
VALUES (@D, @P, N'jp9-o-u1@example.invalid', 0x00, N'Sam', N'Stale', 7, 1, 0, 0), (@D, @P, N'jp9-o-u2@example.invalid', 0x00, N'Ada', N'Adult', 7, 1, 0, 0);
DECLARE @U1 int = (SELECT Id FROM dbo.UserDetails WHERE Email = N'jp9-o-u1@example.invalid'), @U2 int = (SELECT Id FROM dbo.UserDetails WHERE Email = N'jp9-o-u2@example.invalid');
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, IsActive, IsDeleted)
SELECT TOP (1) @P, N'JP9DBT', N'JP9 Test Family', N'0000000000', N'jp9-o-family@example.invalid', N'Test Street', N'Test City', N'00000', f.CountryId, 1, 0 FROM Parish.Family AS f;
DECLARE @Fam int = (SELECT Id FROM Parish.Family WHERE Code = N'JP9DBT' AND Email = N'jp9-o-family@example.invalid');
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, IsActive, IsArchived, IsDeleted)
SELECT @P, @Fam, v.UserId, v.Code, N'Test', v.Code, v.Born, m.Gender, m.EthnicityId, m.RelationshipTypeId, N'0000000000', m.BloodGroupId, 1, 0, 0
FROM Parish.Member AS m
CROSS APPLY (VALUES (@U1, N'JP9DBT1', DATEADD(YEAR, -10, CAST(@Now AS date))), (@U2, N'JP9DBT2', DATEADD(YEAR, -40, CAST(@Now AS date))),
                    (NULL, N'JP9DBT3', DATEADD(YEAR, -16, CAST(@Now AS date))), (NULL, N'JP9DBT5', DATEADD(YEAR, -30, CAST(@Now AS date)))) AS v (UserId, Code, Born)
WHERE m.Id = (SELECT MIN(Id) FROM Parish.Member WHERE FamilyId <> @Fam OR FamilyId IS NULL);
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, ParishId, IsAdult, IsActive, LastSignInAt)
SELECT CONCAT(N'jp9-o-m', v.k, N'@example.invalid'), v.Kind, v.SourceId, N'Age', CONCAT(N'Case', v.k), 7, 1, @D, @P, v.IsAdult, 1, @Now
FROM (VALUES (1, 1, @U1, 1), (2, 1, @U2, 1), (3, 2, (SELECT Id FROM Parish.Member WHERE Code = N'JP9DBT3' AND FamilyId = @Fam), 1),
             (5, 2, (SELECT Id FROM Parish.Member WHERE Code = N'JP9DBT5' AND FamilyId = @Fam), 1),
             (6, 3, 990909, 0)) AS v (k, Kind, SourceId, IsAdult);
SET @Got = (SELECT STRING_AGG(CAST(u.IsUnderAge AS nchar(1)), N'') WITHIN GROUP (ORDER BY a.Email)
            FROM JobPortal.Account AS a CROSS APPLY JobPortal.fn_AccountUnderAge(a.Id) AS u WHERE a.Email LIKE N'jp9-o-m_@example.invalid')
           + N' | ' + (SELECT CONCAT(CAST(u.IsUnderAge AS int), N'') FROM JobPortal.fn_AccountUnderAge(@Full) AS u)
           + N' | ' + (SELECT CONCAT(CAST(u.IsUnderAge AS int), N'') FROM JobPortal.fn_AccountUnderAge(@NoPref) AS u)
           + N' | ' + CONCAT((SELECT COUNT(1) FROM JobPortal.fn_AccountUnderAge(-1)), N'');
SET @Case = N'O2 under age: s1 stale 10y 1, s1 adult 0, s2 16y 1, s2 30y 0 (Parish.Member.DateOfBirth is NOT NULL, so the no-date case cannot be stored), IsAdult 0 1; s3 stored 0 and 1; unknown account no row';
SET @Ok = CASE WHEN @Got = N'10101 | 0 | 1 | 0' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

ROLLBACK TRANSACTION;

-- O3 the index: keys StartsAt, Id; includes ApplicationId, Status
SET @Got = (SELECT STRING_AGG(CONCAT(c.name, CASE WHEN ic.is_included_column = 1 THEN N'+' ELSE N'' END), N',') WITHIN GROUP (ORDER BY ic.is_included_column, ic.key_ordinal, c.name)
            FROM sys.indexes AS i
            JOIN sys.index_columns AS ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
            JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
            WHERE i.object_id = OBJECT_ID(N'JobPortal.Interview') AND i.name = N'IX_Interview_StartsAt');
SET @Case = N'O3 IX_Interview_StartsAt (StartsAt, Id) INCLUDE (ApplicationId, Status)';
SET @Ok = CASE WHEN @Got = N'StartsAt,Id,ApplicationId+,Status+' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
IF @Fail > 0 THROW 50000, N'db-test-790-objects failed.', 1;
