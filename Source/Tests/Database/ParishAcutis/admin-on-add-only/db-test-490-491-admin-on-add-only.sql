-- Database test of scripts 490 and 491 (owner request 2026-11-26: the administrator account is asked for only when a diocese or parish is added).
-- Proves that ParishAcutis.usp_Diocese_Manage and ParishAcutis.usp_Parish_Manage ActionId 2 (update) keep the administrator account exactly as it is, whatever
-- @Admin* / @Password values a caller sends: dbo.Diocese.AdminUserId / dbo.Parish.AdminUserId and the administrator's dbo.UserDetails row (e-mail, names, gender,
-- encrypted password, active flag, role, updated-at) are unchanged; an update of a record without an administrator answers 1 (not -8) and creates no account; an
-- administrator e-mail that another account uses does not stop the update (no -3); and ActionId 1 (insert) still creates the administrator.
-- Uses the first live diocese and main parish of the database that have an administrator and pass the country and state checks, and two fictional records
-- (code ZZA9X, accounts @zza.local). Everything runs inside one transaction that is rolled back at the end: the successful update and insert paths only commit
-- their own nested transaction, and every step checks that the outer transaction is still open (a procedure that rolled back would stop the script there).
-- Run: sqlcmd -S <server> -d <database> -C -I -b -i db-test-490-491-admin-on-add-only.sql      (prints Seq, CaseName, Expected, Actual, Pass; then the summary)
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO


CREATE TABLE #o (Result int, PreviousLogoFileName nvarchar(255));
GO

DECLARE @res TABLE (Seq int IDENTITY (1, 1), CaseName nvarchar(160), Expected nvarchar(400), Actual nvarchar(400));  -- a table variable keeps its rows after the rollback
BEGIN TRANSACTION;

DECLARE @me int, @d int, @p int, @admin int, @before nvarchar(400), @after nvarchar(400), @t nvarchar(400), @otherEmail nvarchar(255), @users int;
SELECT TOP (1) @me = Id FROM dbo.UserDetails WHERE IsDeleted = 0 ORDER BY Id;

-- A live diocese with a live administrator that passes the country and state checks of the update.
SELECT TOP (1) @d = d.Id
FROM dbo.Diocese AS d
INNER JOIN dbo.UserDetails AS u ON u.Id = d.AdminUserId AND u.IsDeleted = 0
INNER JOIN dbo.Country AS c ON c.Id = d.CountryId AND c.IsActive = 1
WHERE d.IsDeleted = 0
  AND ((d.StateId IS NULL AND NOT EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = d.CountryId AND s.IsActive = 1))
       OR EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.Id = d.StateId AND s.CountryId = d.CountryId AND s.IsActive = 1))
ORDER BY d.Id;
SELECT @admin = AdminUserId FROM dbo.Diocese WHERE Id = @d;
SELECT TOP (1) @otherEmail = Email FROM dbo.UserDetails WHERE IsDeleted = 0 AND Id <> @admin AND Email IS NOT NULL ORDER BY Id;

SELECT @before = CONCAT(d.AdminUserId, N'|', u.Email, N'|', u.FirstName, N'|', ISNULL(u.LastName, N'-'), N'|', ISNULL(CAST(u.Gender AS nvarchar(5)), N'-'), N'|',
                        CONVERT(nvarchar(64), HASHBYTES('SHA2_256', u.PasswordEncrypted), 2), N'|', u.IsActive, N'|', u.PrimaryRoleId, N'|', CONVERT(nvarchar(30), u.UpdatedAt, 126))
FROM dbo.Diocese AS d INNER JOIN dbo.UserDetails AS u ON u.Id = d.AdminUserId WHERE d.Id = @d;

-- ===== 490: update a diocese with other administrator values =====
DECLARE @code nvarchar(20), @name nvarchar(250), @motto nvarchar(50), @so date, @eo date, @a1 nvarchar(255), @a2 nvarchar(255), @city nvarchar(50), @state int, @zip nvarchar(10),
        @country int, @email nvarchar(255), @mobile nvarchar(20), @phone nvarchar(20), @fax nvarchar(15), @web nvarchar(255), @closed bit;
SELECT @code = Code, @name = Name, @motto = Motto, @so = StartedOn, @eo = EstablishedOn, @a1 = AddressLine1, @a2 = AddressLine2, @city = City, @state = StateId, @zip = ZipCode,
       @country = CountryId, @email = Email, @mobile = Mobile, @phone = Phone, @fax = Fax, @web = Website, @closed = IsClosed
FROM dbo.Diocese WHERE Id = @d;

DELETE #o;
INSERT #o EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 2, @Id = @d, @Code = @code, @Name = @name, @Motto = N'ZZ Admin Kept', @StartedOn = @so, @EstablishedOn = @eo,
    @AddressLine1 = @a1, @AddressLine2 = @a2, @City = @city, @StateId = @state, @ZipCode = @zip, @CountryId = @country, @Email = @email, @Mobile = @mobile, @Phone = @phone,
    @Fax = @fax, @Website = @web, @IsClosed = @closed, @AdminEmail = @otherEmail, @AdminFirstName = N'ZZ Changed', @AdminLastName = N'', @AdminGender = 1,
    @Password = N'Zz1!ChangedPassword', @UpdatedBy = @me;
IF @@TRANCOUNT <> 1 THROW 50001, 'The procedure ended the test transaction.', 1;
SET @t = CAST((SELECT TOP (1) Result FROM #o) AS nvarchar(20));
INSERT @res (CaseName, Expected, Actual) VALUES (N'490 update with another administrator e-mail, name, gender and password answers 1 (no -3)', N'1', @t);
SET @t = (SELECT Motto FROM dbo.Diocese WHERE Id = @d);
INSERT @res (CaseName, Expected, Actual) VALUES (N'490 the diocese columns are saved', N'ZZ Admin Kept', @t);
SELECT @after = CONCAT(d.AdminUserId, N'|', u.Email, N'|', u.FirstName, N'|', ISNULL(u.LastName, N'-'), N'|', ISNULL(CAST(u.Gender AS nvarchar(5)), N'-'), N'|',
                       CONVERT(nvarchar(64), HASHBYTES('SHA2_256', u.PasswordEncrypted), 2), N'|', u.IsActive, N'|', u.PrimaryRoleId, N'|', CONVERT(nvarchar(30), u.UpdatedAt, 126))
FROM dbo.Diocese AS d INNER JOIN dbo.UserDetails AS u ON u.Id = d.AdminUserId WHERE d.Id = @d;
INSERT @res (CaseName, Expected, Actual) VALUES (N'490 AdminUserId and the administrator row are unchanged', @before, @after);

-- ===== 490: a diocese without an administrator stays without one =====
UPDATE dbo.Diocese SET AdminUserId = NULL WHERE Id = @d;
SET @users = (SELECT COUNT(1) FROM dbo.UserDetails);
DELETE #o;
INSERT #o EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 2, @Id = @d, @Code = @code, @Name = @name, @Motto = @motto, @StartedOn = @so, @EstablishedOn = @eo,
    @AddressLine1 = @a1, @AddressLine2 = @a2, @City = @city, @StateId = @state, @ZipCode = @zip, @CountryId = @country, @Email = @email, @Mobile = @mobile, @Phone = @phone,
    @Fax = @fax, @Website = @web, @IsClosed = @closed, @UpdatedBy = @me;
IF @@TRANCOUNT <> 1 THROW 50001, 'The procedure ended the test transaction.', 1;
SET @t = CONCAT((SELECT TOP (1) Result FROM #o), N'|', ISNULL(CAST((SELECT AdminUserId FROM dbo.Diocese WHERE Id = @d) AS nvarchar(20)), N'NULL'), N'|', (SELECT COUNT(1) FROM dbo.UserDetails) - @users);
INSERT @res (CaseName, Expected, Actual) VALUES (N'490 update without administrator and without password: Result 1, AdminUserId NULL, no account added', N'1|NULL|0', @t);
UPDATE dbo.Diocese SET AdminUserId = @admin WHERE Id = @d;

-- ===== 490: the insert still creates the administrator =====
DELETE #o;
INSERT #o EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 1, @Code = N'ZZA9X', @Name = N'ZZ Admin Diocese', @StartedOn = @so, @EstablishedOn = @eo, @AddressLine1 = N'1 Test Street',
    @City = N'Test City', @StateId = @state, @ZipCode = @zip, @CountryId = @country, @Email = N'diocese@zza.local', @Mobile = N'5555555555', @AdminEmail = N'admin-diocese@zza.local',
    @AdminFirstName = N'ZZ', @AdminLastName = N'Admin', @AdminGender = 0, @Password = N'Zz1!AdminPassword', @CreatedBy = @me;
IF @@TRANCOUNT <> 1 THROW 50001, 'The procedure ended the test transaction.', 1;
SET @t = (SELECT CONCAT(u.Email, N'|', u.PrimaryRoleId, N'|', CASE WHEN u.PasswordEncrypted IS NULL THEN N'no password' ELSE N'password' END)
          FROM dbo.Diocese AS d INNER JOIN dbo.UserDetails AS u ON u.Id = d.AdminUserId WHERE d.Id = (SELECT TOP (1) Result FROM #o));
INSERT @res (CaseName, Expected, Actual) VALUES (N'490 insert creates the administrator (role 1, encrypted password)', N'admin-diocese@zza.local|1|password', @t);

-- ===== 491: update a main parish with other administrator values =====
SELECT TOP (1) @p = p.Id
FROM dbo.Parish AS p
INNER JOIN dbo.UserDetails AS u ON u.Id = p.AdminUserId AND u.IsDeleted = 0
INNER JOIN dbo.Country AS c ON c.Id = p.CountryId AND c.IsActive = 1
WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL
  AND ((p.StateId IS NULL AND NOT EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = p.CountryId AND s.IsActive = 1))
       OR EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.Id = p.StateId AND s.CountryId = p.CountryId AND s.IsActive = 1))
ORDER BY p.Id;
SELECT @admin = AdminUserId FROM dbo.Parish WHERE Id = @p;
SELECT TOP (1) @otherEmail = Email FROM dbo.UserDetails WHERE IsDeleted = 0 AND Id <> @admin AND Email IS NOT NULL ORDER BY Id;
SELECT @before = CONCAT(p.AdminUserId, N'|', u.Email, N'|', u.FirstName, N'|', ISNULL(u.LastName, N'-'), N'|', ISNULL(CAST(u.Gender AS nvarchar(5)), N'-'), N'|',
                        CONVERT(nvarchar(64), HASHBYTES('SHA2_256', u.PasswordEncrypted), 2), N'|', u.IsActive, N'|', u.PrimaryRoleId, N'|', CONVERT(nvarchar(30), u.UpdatedAt, 126))
FROM dbo.Parish AS p INNER JOIN dbo.UserDetails AS u ON u.Id = p.AdminUserId WHERE p.Id = @p;

DECLARE @patron nvarchar(250), @pcity nvarchar(100), @landline nvarchar(20), @reg bit, @pd int;
SELECT @pd = DioceseId, @code = Code, @name = Name, @patron = Patron, @so = StartedOn, @eo = EstablishedOn, @a1 = AddressLine1, @a2 = AddressLine2, @pcity = City, @state = StateId,
       @zip = ZipCode, @country = CountryId, @mobile = Mobile, @landline = Landline, @email = Email, @web = Website, @reg = IsMemberRegistrationEnabled
FROM dbo.Parish WHERE Id = @p;

DELETE #o;
INSERT #o EXEC ParishAcutis.usp_Parish_Manage @ActionId = 2, @Id = @p, @Code = @code, @Name = @name, @Patron = N'ZZ Admin Kept', @StartedOn = @so, @EstablishedOn = @eo,
    @AddressLine1 = @a1, @AddressLine2 = @a2, @City = @pcity, @StateId = @state, @ZipCode = @zip, @CountryId = @country, @Mobile = @mobile, @Landline = @landline, @Email = @email,
    @Website = @web, @IsMemberRegistrationEnabled = @reg, @AdminEmail = @otherEmail, @AdminFirstName = N'ZZ Changed', @AdminLastName = N'', @AdminGender = 1,
    @Password = N'Zz1!ChangedPassword', @UpdatedBy = @me;
IF @@TRANCOUNT <> 1 THROW 50001, 'The procedure ended the test transaction.', 1;
SET @t = CAST((SELECT TOP (1) Result FROM #o) AS nvarchar(20));
INSERT @res (CaseName, Expected, Actual) VALUES (N'491 update with another administrator e-mail, name, gender and password answers 1 (no -3)', N'1', @t);
SET @t = (SELECT Patron FROM dbo.Parish WHERE Id = @p);
INSERT @res (CaseName, Expected, Actual) VALUES (N'491 the parish columns are saved', N'ZZ Admin Kept', @t);
SELECT @after = CONCAT(p.AdminUserId, N'|', u.Email, N'|', u.FirstName, N'|', ISNULL(u.LastName, N'-'), N'|', ISNULL(CAST(u.Gender AS nvarchar(5)), N'-'), N'|',
                       CONVERT(nvarchar(64), HASHBYTES('SHA2_256', u.PasswordEncrypted), 2), N'|', u.IsActive, N'|', u.PrimaryRoleId, N'|', CONVERT(nvarchar(30), u.UpdatedAt, 126))
FROM dbo.Parish AS p INNER JOIN dbo.UserDetails AS u ON u.Id = p.AdminUserId WHERE p.Id = @p;
INSERT @res (CaseName, Expected, Actual) VALUES (N'491 AdminUserId and the administrator row are unchanged', @before, @after);

-- ===== 491: a parish without an administrator stays without one =====
UPDATE dbo.Parish SET AdminUserId = NULL WHERE Id = @p;
SET @users = (SELECT COUNT(1) FROM dbo.UserDetails);
DELETE #o;
INSERT #o EXEC ParishAcutis.usp_Parish_Manage @ActionId = 2, @Id = @p, @Code = @code, @Name = @name, @Patron = @patron, @StartedOn = @so, @EstablishedOn = @eo,
    @AddressLine1 = @a1, @AddressLine2 = @a2, @City = @pcity, @StateId = @state, @ZipCode = @zip, @CountryId = @country, @Mobile = @mobile, @Landline = @landline, @Email = @email,
    @Website = @web, @IsMemberRegistrationEnabled = @reg, @UpdatedBy = @me;
IF @@TRANCOUNT <> 1 THROW 50001, 'The procedure ended the test transaction.', 1;
SET @t = CONCAT((SELECT TOP (1) Result FROM #o), N'|', ISNULL(CAST((SELECT AdminUserId FROM dbo.Parish WHERE Id = @p) AS nvarchar(20)), N'NULL'), N'|', (SELECT COUNT(1) FROM dbo.UserDetails) - @users);
INSERT @res (CaseName, Expected, Actual) VALUES (N'491 update without administrator and without password: Result 1, AdminUserId NULL, no account added', N'1|NULL|0', @t);
UPDATE dbo.Parish SET AdminUserId = @admin WHERE Id = @p;

-- ===== 491: the insert still creates the administrator =====
DELETE #o;
INSERT #o EXEC ParishAcutis.usp_Parish_Manage @ActionId = 1, @DioceseId = @pd, @Code = N'ZZA9X', @Name = N'ZZ Admin Parish', @Patron = N'ZZ Patron', @StartedOn = @so,
    @EstablishedOn = @eo, @AddressLine1 = N'1 Test Street', @City = N'Test City', @StateId = @state, @ZipCode = @zip, @CountryId = @country, @Mobile = N'5555555555',
    @Email = N'parish@zza.local', @AdminEmail = N'admin-parish@zza.local', @AdminFirstName = N'ZZ', @AdminLastName = N'Admin', @AdminGender = 0,
    @Password = N'Zz1!AdminPassword', @CreatedBy = @me;
IF @@TRANCOUNT <> 1 THROW 50001, 'The procedure ended the test transaction.', 1;
SET @t = (SELECT CONCAT(u.Email, N'|', u.PrimaryRoleId, N'|', CASE WHEN u.PasswordEncrypted IS NULL THEN N'no password' ELSE N'password' END)
          FROM dbo.Parish AS p INNER JOIN dbo.UserDetails AS u ON u.Id = p.AdminUserId WHERE p.Id = (SELECT TOP (1) Result FROM #o));
INSERT @res (CaseName, Expected, Actual) VALUES (N'491 insert creates the administrator (role 1, encrypted password)', N'admin-parish@zza.local|1|password', @t);

ROLLBACK TRANSACTION;

SELECT Seq, CaseName, Expected, Actual, CASE WHEN Expected = Actual THEN 'Pass' ELSE 'FAIL' END AS Pass FROM @res ORDER BY Seq;
SELECT COUNT(1) AS Cases, SUM(CASE WHEN Expected = Actual THEN 1 ELSE 0 END) AS Passed, SUM(CASE WHEN Expected = Actual THEN 0 ELSE 1 END) AS Failed FROM @res;
SELECT (SELECT COUNT(1) FROM dbo.Diocese WHERE Code = N'ZZA9X') + (SELECT COUNT(1) FROM dbo.Parish WHERE Code = N'ZZA9X') + (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email LIKE N'%@zza.local') AS TestRowsLeft;
GO
