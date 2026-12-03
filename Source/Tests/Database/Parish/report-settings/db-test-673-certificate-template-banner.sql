-- Database test of script 673 (Report Settings: the banner image of a parish certificate template; Parish.usp_CertificateTemplate_Manage ActionIds 1, 8, 9, 10,
-- 11): every rule in ONE transaction that is rolled back at the end, with fictional data (a temporary diocese, two parishes, one user). Nothing is left behind.
-- Each case prints Seq, CaseName, Expected, Actual, Pass.
-- Covered: the list's HasBanner, set (first banner, replace with the previous file returned, UpdatedBy stamped), read, remove (the file returned, then nothing
-- to remove), a copy does not take the banner, delete clears the banner and returns its file, a built-in template has none, and every banner read and change
-- refused for the other parish (the row of parish A unchanged).
-- Run after 673: sqlcmd -S <server> -d <database> -U <user> -C -I -b -i db-test-673-certificate-template-banner.sql      (password through SQLCMDPASSWORD)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
BEGIN TRANSACTION;

CREATE TABLE #c (Result int, Id int, Code varchar(30));
CREATE TABLE #b (Result int, PreviousBannerFileName nvarchar(255));
CREATE TABLE #f (BannerFileName nvarchar(255));
CREATE TABLE #list (Id int, SacramentType tinyint, Code varchar(30), Name nvarchar(100), Description nvarchar(300), IsDefault bit, IsSelected bit, IsCustom bit, HasBanner bit, ModifiedAt datetime2(3));
GO

DECLARE @r TABLE (Seq int IDENTITY (1, 1), CaseName nvarchar(300), Expected nvarchar(200), Actual nvarchar(200));
DECLARE @d int, @p int, @p2 int, @u int, @t int, @copy int;

INSERT INTO dbo.Diocese (Name, TimeZoneId) VALUES (N'ZZ Banner Test Diocese', N'America/New_York'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'ZBNR1', N'ZZ Banner Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'5550100', N'office@zzb.test', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'ZBNR2', N'ZZ Banner Other Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'5550200', N'other@zzb.test', 0); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.banner.admin@test.local', 0x01, N'Ada', N'Admin', 1);
SET @u = SCOPE_IDENTITY();

INSERT INTO #c EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 4, @ParishId = @p, @SacramentType = 1, @Name = N'Banner Baptism', @UpdatedBy = @u;
SELECT @t = Id FROM #c WHERE Result = 1; DELETE FROM #c;

-- 1 list and 9 read before any banner
INSERT INTO #list EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 1, @ParishId = @p;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'1 list: a new parish template has no banner', N'0', (SELECT CAST(HasBanner AS nvarchar(5)) FROM #list WHERE Id = @t); DELETE FROM #list;
INSERT INTO #f EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 9, @ParishId = @p, @TemplateId = @t;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'9 banner file: none yet (NULL)', N'1', (SELECT CAST(COUNT(1) AS nvarchar(5)) FROM #f WHERE BannerFileName IS NULL); DELETE FROM #f;

-- 10 set: first banner, then a replacement that returns the previous file
INSERT INTO #b EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 10, @ParishId = @p, @TemplateId = @t, @BannerFileName = N'first.png', @UpdatedBy = @u;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'10 set banner: Result 1, no previous file, UpdatedBy stamped', N'1|1|1',
    CONCAT((SELECT Result FROM #b), N'|', (SELECT CASE WHEN PreviousBannerFileName IS NULL THEN 1 ELSE 0 END FROM #b), N'|', (SELECT CASE WHEN UpdatedBy = @u AND UpdatedAt IS NOT NULL THEN 1 ELSE 0 END FROM Parish.CertificateTemplate WHERE Id = @t)); DELETE FROM #b;
INSERT INTO #b EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 10, @ParishId = @p, @TemplateId = @t, @BannerFileName = N'second.jpg', @UpdatedBy = @u;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'10 set banner: a replacement returns the previous file', N'1|first.png', (SELECT CONCAT(Result, N'|', PreviousBannerFileName) FROM #b); DELETE FROM #b;
INSERT INTO #f EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 9, @ParishId = @p, @TemplateId = @t;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'9 banner file: the current file', N'second.jpg', (SELECT BannerFileName FROM #f); DELETE FROM #f;
INSERT INTO #list EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 1, @ParishId = @p;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'1 list: HasBanner after the upload; built-in rows have none', N'1|0',
    CONCAT((SELECT CAST(HasBanner AS int) FROM #list WHERE Id = @t), N'|', (SELECT COUNT(1) FROM #list WHERE IsCustom = 0 AND HasBanner = 1)); DELETE FROM #list;

-- the other parish: every read and change refused, parish A's row unchanged
INSERT INTO #f EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 9, @ParishId = @p2, @TemplateId = @t;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'9 banner file: another parish reads no row', N'0', (SELECT CAST(COUNT(1) AS nvarchar(5)) FROM #f); DELETE FROM #f;
INSERT INTO #b EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 10, @ParishId = @p2, @TemplateId = @t, @BannerFileName = N'evil.png', @UpdatedBy = @u;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'10 set banner: another parish is not found (0), the file is unchanged', N'0|second.jpg',
    CONCAT((SELECT Result FROM #b), N'|', (SELECT BannerFileName FROM Parish.CertificateTemplate WHERE Id = @t)); DELETE FROM #b;
INSERT INTO #b EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 11, @ParishId = @p2, @TemplateId = @t, @UpdatedBy = @u;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'11 remove banner: another parish is not found (0), the file is unchanged', N'0|second.jpg',
    CONCAT((SELECT Result FROM #b), N'|', (SELECT BannerFileName FROM Parish.CertificateTemplate WHERE Id = @t)); DELETE FROM #b;
INSERT INTO #b EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 8, @ParishId = @p2, @TemplateId = @t, @UpdatedBy = @u;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'8 delete: another parish is not found (0), the template stays active', N'0|1',
    CONCAT((SELECT Result FROM #b), N'|', (SELECT CAST(IsActive AS int) FROM Parish.CertificateTemplate WHERE Id = @t)); DELETE FROM #b;

-- a built-in template has no banner and cannot get one
INSERT INTO #b EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 10, @ParishId = @p, @TemplateId = 1, @BannerFileName = N'builtin.png', @UpdatedBy = @u;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'10 set banner: a built-in template is not found (0)', N'0|1',
    CONCAT((SELECT Result FROM #b), N'|', (SELECT CASE WHEN BannerFileName IS NULL THEN 1 ELSE 0 END FROM Parish.CertificateTemplate WHERE Id = 1)); DELETE FROM #b;

-- 4 a copy does not take the banner
INSERT INTO #c EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 4, @ParishId = @p, @SacramentType = 1, @SourceTemplateId = @t, @Name = N'Banner Copy', @UpdatedBy = @u;
SELECT @copy = Id FROM #c WHERE Result = 1; DELETE FROM #c;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'4 copy: the copy has no banner', N'1', (SELECT CASE WHEN BannerFileName IS NULL THEN N'1' ELSE N'0' END FROM Parish.CertificateTemplate WHERE Id = @copy);

-- 11 remove, then nothing left to remove
INSERT INTO #b EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 11, @ParishId = @p, @TemplateId = @t, @UpdatedBy = @u;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'11 remove banner: Result 1 with the removed file, the column cleared', N'1|second.jpg|1',
    CONCAT((SELECT Result FROM #b), N'|', (SELECT PreviousBannerFileName FROM #b), N'|', (SELECT CASE WHEN BannerFileName IS NULL THEN 1 ELSE 0 END FROM Parish.CertificateTemplate WHERE Id = @t)); DELETE FROM #b;
INSERT INTO #b EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 11, @ParishId = @p, @TemplateId = @t, @UpdatedBy = @u;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'11 remove banner: no banner left is not found (0)', N'0', (SELECT CAST(Result AS nvarchar(5)) FROM #b); DELETE FROM #b;

-- 8 delete clears the banner and returns its file
INSERT INTO #b EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 10, @ParishId = @p, @TemplateId = @t, @BannerFileName = N'third.png', @UpdatedBy = @u; DELETE FROM #b;
INSERT INTO #b EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 8, @ParishId = @p, @TemplateId = @t, @UpdatedBy = @u;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'8 delete: Result 1 with the banner file, inactive, column cleared', N'1|third.png|0|1',
    CONCAT((SELECT Result FROM #b), N'|', (SELECT PreviousBannerFileName FROM #b), N'|', (SELECT CAST(IsActive AS int) FROM Parish.CertificateTemplate WHERE Id = @t), N'|',
           (SELECT CASE WHEN BannerFileName IS NULL THEN 1 ELSE 0 END FROM Parish.CertificateTemplate WHERE Id = @t)); DELETE FROM #b;
INSERT INTO #f EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 9, @ParishId = @p, @TemplateId = @t;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'9 banner file: a deleted template reads no row', N'0', (SELECT CAST(COUNT(1) AS nvarchar(5)) FROM #f); DELETE FROM #f;
INSERT INTO #b EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 10, @ParishId = @p, @TemplateId = @t, @BannerFileName = N'late.png', @UpdatedBy = @u;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'10 set banner: a deleted template is not found (0)', N'0', (SELECT CAST(Result AS nvarchar(5)) FROM #b); DELETE FROM #b;

SELECT Seq, CaseName, Expected, Actual, CASE WHEN Expected = Actual THEN N'Pass' ELSE N'FAIL' END AS Pass FROM @r ORDER BY Seq;
GO

ROLLBACK TRANSACTION;
GO
