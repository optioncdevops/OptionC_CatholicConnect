-- Database test of script 909 (defect DEF-089): the search of Parish.usp_ParishNovena_Manage and Parish.usp_ParishReadingPlan_Manage (ActionId 1) matches what the admin lists show: the title, the text
-- (prayer or description), the start date and the end date (12/21/2026 or 2026-12-21, whole or a part) and the status (Active or Inactive, from the start of the word).
-- Run it AFTER 909. A server without 909 finds only the title (the DEF-089 symptom): every date and status term below then shows TotalCount 0.
-- Fictional data (a temporary diocese, one parish, one user): novena "ZZ Evidence Novena" 12/15/2026 to 12/21/2026, Active, prayer "Lord hear us"; reading plan "ZZ QA-TEST Plan" 12/14/2026 to 12/20/2026,
-- Inactive. One transaction that is rolled back. Each list returns two result sets (rows, then TotalCount), which INSERT ... EXEC cannot capture, so each case PRINTs its term and the expected count
-- and the number after "TotalCount" must equal it. Expected: every term below 1, except "zzz" 0 and "Inactive" on the novena 0 (the novena is Active) and "Active" on the plan 0 (it is Inactive).
-- Run: sqlcmd -S <server> -d optionccom_parish -U <user> -C -I -b -W -i db-test-909-novena-readingplan-search.sql      (password through SQLCMDPASSWORD)
SET NOCOUNT ON;
GO

BEGIN TRANSACTION;

DECLARE @d int, @p int, @u int;
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Prayer Search Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZTPS1', N'ZZ Prayer Search Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.ps.staff@test.local', 0x01, N'Sam', N'Staff', 7);
SET @u = SCOPE_IDENTITY();

DECLARE @seed TABLE (Result int);
INSERT INTO @seed EXEC Parish.usp_ParishNovena_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @Id = 0, @Title = N'ZZ Evidence Novena', @StartDate = '2026-12-15', @EndDate = '2026-12-21', @Prayer = N'Lord hear us', @IsActive = 1;
INSERT INTO @seed EXEC Parish.usp_ParishReadingPlan_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @Id = 0, @Title = N'ZZ QA-TEST Plan', @Description = N'Daily psalms', @StartDate = '2026-12-14', @EndDate = '2026-12-20', @IsActive = 0, @ItemsJson = N'[]';

PRINT N'##### NOVENAS';
PRINT N'=== [Evidence]    expected 1'; EXEC Parish.usp_ParishNovena_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @Search = N'Evidence';
PRINT N'=== [hear us]     expected 1 (the prayer text)'; EXEC Parish.usp_ParishNovena_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @Search = N'hear us';
PRINT N'=== [12/21/2026]  expected 1 (end date)'; EXEC Parish.usp_ParishNovena_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @Search = N'12/21/2026';
PRINT N'=== [12/15/2026]  expected 1 (start date)'; EXEC Parish.usp_ParishNovena_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @Search = N'12/15/2026';
PRINT N'=== [2026-12-21]  expected 1'; EXEC Parish.usp_ParishNovena_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @Search = N'2026-12-21';
PRINT N'=== [Active]      expected 1 (status)'; EXEC Parish.usp_ParishNovena_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @Search = N'Active';
PRINT N'=== [Inactive]    expected 0 (the novena is Active)'; EXEC Parish.usp_ParishNovena_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @Search = N'Inactive';
PRINT N'=== [zzz]         expected 0'; EXEC Parish.usp_ParishNovena_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @Search = N'zzz';

PRINT N'##### READING PLANS';
PRINT N'=== [QA-TEST]     expected 1'; EXEC Parish.usp_ParishReadingPlan_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @Search = N'QA-TEST';
PRINT N'=== [psalms]      expected 1 (the description)'; EXEC Parish.usp_ParishReadingPlan_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @Search = N'psalms';
PRINT N'=== [12/20/2026]  expected 1 (end date)'; EXEC Parish.usp_ParishReadingPlan_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @Search = N'12/20/2026';
PRINT N'=== [12/14/2026]  expected 1 (start date)'; EXEC Parish.usp_ParishReadingPlan_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @Search = N'12/14/2026';
PRINT N'=== [2026-12-20]  expected 1'; EXEC Parish.usp_ParishReadingPlan_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @Search = N'2026-12-20';
PRINT N'=== [Inactive]    expected 1 (status)'; EXEC Parish.usp_ParishReadingPlan_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @Search = N'Inactive';
PRINT N'=== [Active]      expected 0 (the plan is Inactive)'; EXEC Parish.usp_ParishReadingPlan_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @Search = N'Active';
PRINT N'=== [zzz]         expected 0'; EXEC Parish.usp_ParishReadingPlan_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @Search = N'zzz';

ROLLBACK TRANSACTION;
GO
