-- Database test of script 642 (Report Settings: the parish's own certificate templates designed in the Report API designer; Parish.usp_CertificateTemplate_Manage
-- ActionIds 1 to 8): every rule in ONE transaction that is rolled back at the end, with fictional data (a temporary diocese, two parishes, one user). Nothing is
-- left behind. Each case prints Seq, CaseName, Expected, Actual, Pass.
-- Covered: create blank, create as a copy of a built-in layout (BaseCode) and of a parish template (layout copied, independent afterwards), name unique per
-- parish and sacrament, a source of another sacrament or parish refused, layout read and save, rename, choose a parish template and read it back as the selected
-- code, delete (soft, the choice removed, the default printed again), and every read and change refused for the other parish.
-- Run after 642: sqlcmd -S <server> -d <database> -U <user> -C -I -b -i db-test-642-certificate-template-designer.sql      (password through SQLCMDPASSWORD)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
BEGIN TRANSACTION;

CREATE TABLE #x (Result int);
CREATE TABLE #c (Result int, Id int, Code varchar(30));
CREATE TABLE #l (Id int, Code varchar(30), BaseCode varchar(30), Layout varbinary(max));
CREATE TABLE #list (Id int, SacramentType tinyint, Code varchar(30), Name nvarchar(100), Description nvarchar(300), IsDefault bit, IsSelected bit, IsCustom bit, ModifiedAt datetime2(3));
CREATE TABLE #sel (SacramentType tinyint, Code varchar(30));
GO

DECLARE @r TABLE (Seq int IDENTITY (1, 1), CaseName nvarchar(300), Expected nvarchar(200), Actual nvarchar(200));
DECLARE @d int, @p int, @p2 int, @u int, @blank int, @blankCode varchar(30), @copy int, @copyCode varchar(30), @copy2 int, @copy2Code varchar(30), @other int, @otherCode varchar(30);

INSERT INTO dbo.Diocese (Name, TimeZoneId) VALUES (N'ZZ Template Test Diocese', N'America/New_York'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'ZTPL1', N'ZZ Template Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'5550100', N'office@zz.test', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'ZTPL2', N'ZZ Template Other Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'5550200', N'other@zz.test', 0); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.template.admin@test.local', 0x01, N'Ada', N'Admin', 1);
SET @u = SCOPE_IDENTITY();

-- 4 create: blank, a copy of the built-in Classic Baptism layout (Id 5), a name already used, a source of another sacrament
INSERT INTO #c EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 4, @ParishId = @p, @SacramentType = 1, @Name = N'Parish Baptism', @Description = N'Blank', @UpdatedBy = @u;
SELECT @blank = Id, @blankCode = Code FROM #c WHERE Result = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'4 create blank: Result 1, code Custom + Id', N'1|1', CONCAT((SELECT Result FROM #c), N'|', CASE WHEN @blankCode = CONCAT('Custom', @blank) THEN 1 ELSE 0 END); DELETE FROM #c;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'4 create blank: parish row, no BaseCode, no Layout, CreatedBy, not default', N'1|1|1|1|0',
    (SELECT CONCAT(CASE WHEN ParishId = @p THEN 1 ELSE 0 END, N'|', CASE WHEN BaseCode IS NULL THEN 1 ELSE 0 END, N'|', CASE WHEN Layout IS NULL THEN 1 ELSE 0 END, N'|', CASE WHEN CreatedBy = @u THEN 1 ELSE 0 END, N'|', CAST(IsDefault AS int)) FROM Parish.CertificateTemplate WHERE Id = @blank);

INSERT INTO #c EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 4, @ParishId = @p, @SacramentType = 1, @SourceTemplateId = 5, @Name = N'Parish Classic', @UpdatedBy = @u;
SELECT @copy = Id, @copyCode = Code FROM #c WHERE Result = 1; DELETE FROM #c;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'4 copy of a built-in layout: BaseCode is its code, no Layout', N'Classic|1',
    (SELECT CONCAT(BaseCode, N'|', CASE WHEN Layout IS NULL THEN 1 ELSE 0 END) FROM Parish.CertificateTemplate WHERE Id = @copy);

INSERT INTO #c EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 4, @ParishId = @p, @SacramentType = 1, @Name = N'Parish Baptism', @UpdatedBy = @u;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'4 create: a name used for the sacrament is refused (-2)', N'-2', (SELECT CAST(Result AS nvarchar(5)) FROM #c); DELETE FROM #c;
INSERT INTO #c EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 4, @ParishId = @p, @SacramentType = 2, @Name = N'Parish Baptism', @UpdatedBy = @u;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'4 create: the same name for another sacrament is accepted', N'1', (SELECT CAST(Result AS nvarchar(5)) FROM #c); DELETE FROM #c;
INSERT INTO #c EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 4, @ParishId = @p, @SacramentType = 1, @SourceTemplateId = 7, @Name = N'Wrong Source', @UpdatedBy = @u;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'4 create: a source of another sacrament is refused (-1)', N'-1', (SELECT CAST(Result AS nvarchar(5)) FROM #c); DELETE FROM #c;
INSERT INTO #c EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 4, @ParishId = -1, @SacramentType = 1, @Name = N'No Parish', @UpdatedBy = @u;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'4 create: a parish that does not exist (0)', N'0', (SELECT CAST(Result AS nvarchar(5)) FROM #c); DELETE FROM #c;

-- 6 save and 5 read a layout
INSERT INTO #x EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 6, @ParishId = @p, @SacramentType = 1, @Code = @blankCode, @Layout = 0x0102, @UpdatedBy = @u;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'6 save layout: Result 1, UpdatedBy stamped', N'1|1', CONCAT((SELECT Result FROM #x), N'|', (SELECT CASE WHEN UpdatedBy = @u AND UpdatedAt IS NOT NULL THEN 1 ELSE 0 END FROM Parish.CertificateTemplate WHERE Id = @blank)); DELETE FROM #x;
INSERT INTO #l EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 5, @ParishId = @p, @SacramentType = 1, @Code = @blankCode;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'5 read layout: the saved bytes', N'0x0102', (SELECT CONVERT(nvarchar(20), Layout, 1) FROM #l); DELETE FROM #l;
INSERT INTO #l EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 5, @ParishId = @p, @SacramentType = 1, @Code = 'Standard';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'5 read layout: a built-in code is not a parish template (no row)', N'0', (SELECT CAST(COUNT(1) AS nvarchar(5)) FROM #l); DELETE FROM #l;
INSERT INTO #l EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 5, @ParishId = @p, @SacramentType = 2, @Code = @blankCode;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'5 read layout: the code under another sacrament (no row)', N'0', (SELECT CAST(COUNT(1) AS nvarchar(5)) FROM #l); DELETE FROM #l;

-- 4 copy of a parish template: the layout is copied and stays independent
INSERT INTO #c EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 4, @ParishId = @p, @SacramentType = 1, @SourceTemplateId = @blank, @Name = N'Parish Baptism Copy', @UpdatedBy = @u;
SELECT @copy2 = Id, @copy2Code = Code FROM #c WHERE Result = 1; DELETE FROM #c;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'4 copy of a parish template: its layout is copied', N'0x0102', (SELECT CONVERT(nvarchar(20), Layout, 1) FROM Parish.CertificateTemplate WHERE Id = @copy2);
INSERT INTO #x EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 6, @ParishId = @p, @SacramentType = 1, @Code = @copy2Code, @Layout = 0x09, @UpdatedBy = @u; DELETE FROM #x;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'6 save of the copy leaves the source unchanged', N'0x0102|0x09',
    CONCAT((SELECT CONVERT(nvarchar(20), Layout, 1) FROM Parish.CertificateTemplate WHERE Id = @blank), N'|', (SELECT CONVERT(nvarchar(20), Layout, 1) FROM Parish.CertificateTemplate WHERE Id = @copy2));

-- The other parish: its own template, and every read or change of this parish's templates refused
INSERT INTO #c EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 4, @ParishId = @p2, @SacramentType = 1, @Name = N'Other Parish Baptism', @UpdatedBy = @u;
SELECT @other = Id, @otherCode = Code FROM #c WHERE Result = 1; DELETE FROM #c;
INSERT INTO #c EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 4, @ParishId = @p2, @SacramentType = 1, @SourceTemplateId = @blank, @Name = N'Stolen', @UpdatedBy = @u;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'other parish: copying this parish''s template is refused (-1)', N'-1', (SELECT CAST(Result AS nvarchar(5)) FROM #c); DELETE FROM #c;
INSERT INTO #l EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 5, @ParishId = @p2, @SacramentType = 1, @Code = @blankCode;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'other parish: reading this parish''s layout finds nothing', N'0', (SELECT CAST(COUNT(1) AS nvarchar(5)) FROM #l); DELETE FROM #l;
INSERT INTO #x EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 6, @ParishId = @p2, @SacramentType = 1, @Code = @blankCode, @Layout = 0xFF, @UpdatedBy = @u;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'other parish: saving this parish''s layout changes nothing (0)', N'0|0x0102', CONCAT((SELECT Result FROM #x), N'|', (SELECT CONVERT(nvarchar(20), Layout, 1) FROM Parish.CertificateTemplate WHERE Id = @blank)); DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 7, @ParishId = @p2, @TemplateId = @blank, @Name = N'Renamed', @UpdatedBy = @u;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'other parish: renaming this parish''s template is refused (0)', N'0', (SELECT CAST(Result AS nvarchar(5)) FROM #x); DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 8, @ParishId = @p2, @TemplateId = @blank, @UpdatedBy = @u;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'other parish: deleting this parish''s template is refused (0)', N'0|1', CONCAT((SELECT Result FROM #x), N'|', (SELECT CAST(IsActive AS int) FROM Parish.CertificateTemplate WHERE Id = @blank)); DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 2, @ParishId = @p2, @SacramentType = 1, @TemplateId = @blank, @UpdatedBy = @u;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'other parish: choosing this parish''s template is refused (-1)', N'-1', (SELECT CAST(Result AS nvarchar(5)) FROM #x); DELETE FROM #x;
INSERT INTO #list EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 1, @ParishId = @p;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'1 list: the built-in rows and the parish''s own, not the other parish''s', N'12|4|0',
    CONCAT((SELECT COUNT(1) FROM #list WHERE IsCustom = 0), N'|', (SELECT COUNT(1) FROM #list WHERE IsCustom = 1), N'|', (SELECT COUNT(1) FROM #list WHERE Id = @other));
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'1 list: a parish template carries ModifiedAt, a built-in one none', N'1|1',
    CONCAT((SELECT CASE WHEN ModifiedAt IS NOT NULL THEN 1 ELSE 0 END FROM #list WHERE Id = @blank), N'|', (SELECT CASE WHEN ModifiedAt IS NULL THEN 1 ELSE 0 END FROM #list WHERE Id = 1)); DELETE FROM #list;

-- 7 rename
INSERT INTO #x EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 7, @ParishId = @p, @TemplateId = @copy, @Name = N'Parish Baptism', @UpdatedBy = @u;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'7 rename: a name used for the sacrament is refused (-2)', N'-2', (SELECT CAST(Result AS nvarchar(5)) FROM #x); DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 7, @ParishId = @p, @TemplateId = @copy, @Name = N'Parish Classic Renamed', @Description = N'New text', @UpdatedBy = @u;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'7 rename: Result 1, name and description changed', N'1|Parish Classic Renamed|New text',
    CONCAT((SELECT Result FROM #x), N'|', (SELECT CONCAT(Name, N'|', Description) FROM Parish.CertificateTemplate WHERE Id = @copy)); DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 7, @ParishId = @p, @TemplateId = 1, @Name = N'Built In', @UpdatedBy = @u;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'7 rename: a built-in template is not found (0)', N'0', (SELECT CAST(Result AS nvarchar(5)) FROM #x); DELETE FROM #x;

-- 2 choose a parish template, 3 read it as the selected code, 8 delete: the choice goes and the default is printed again
INSERT INTO #x EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 2, @ParishId = @p, @SacramentType = 1, @TemplateId = @blank, @UpdatedBy = @u;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'2 choose a parish template: Result 1', N'1', (SELECT CAST(Result AS nvarchar(5)) FROM #x); DELETE FROM #x;
INSERT INTO #sel EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 3, @ParishId = @p;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'3 selected code: the parish template', @blankCode, (SELECT Code FROM #sel WHERE SacramentType = 1); DELETE FROM #sel;
INSERT INTO #x EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 8, @ParishId = @p, @TemplateId = @blank, @UpdatedBy = @u;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'8 delete: Result 1, inactive, the choice removed', N'1|0|0',
    CONCAT((SELECT Result FROM #x), N'|', (SELECT CAST(IsActive AS int) FROM Parish.CertificateTemplate WHERE Id = @blank), N'|', (SELECT COUNT(1) FROM Parish.ParishCertificateTemplate WHERE ParishId = @p AND TemplateId = @blank)); DELETE FROM #x;
INSERT INTO #sel EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 3, @ParishId = @p;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'8 delete: the sacrament prints its default again', N'Standard', (SELECT Code FROM #sel WHERE SacramentType = 1); DELETE FROM #sel;
INSERT INTO #l EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 5, @ParishId = @p, @SacramentType = 1, @Code = @blankCode;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'8 delete: the layout of a deleted template is no longer read', N'0', (SELECT CAST(COUNT(1) AS nvarchar(5)) FROM #l); DELETE FROM #l;
INSERT INTO #c EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 4, @ParishId = @p, @SacramentType = 1, @Name = N'Parish Baptism', @UpdatedBy = @u;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'8 delete: the name of a deleted template can be used again', N'1', (SELECT CAST(Result AS nvarchar(5)) FROM #c); DELETE FROM #c;
INSERT INTO #x EXEC Parish.usp_CertificateTemplate_Manage @ActionId = 8, @ParishId = @p, @TemplateId = 1, @UpdatedBy = @u;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'8 delete: a built-in template is not found (0)', N'0|1', CONCAT((SELECT Result FROM #x), N'|', (SELECT CAST(IsActive AS int) FROM Parish.CertificateTemplate WHERE Id = 1)); DELETE FROM #x;

SELECT Seq, CaseName, Expected, Actual, CASE WHEN Expected = Actual THEN N'Pass' ELSE N'FAIL' END AS Pass FROM @r ORDER BY Seq;
GO

ROLLBACK TRANSACTION;
GO
