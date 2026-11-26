-- Database test of script 492 (owner request 2026-11-26: the administrator account is asked for only when a parish is added).
-- Proves that Diocese.usp_Parish_Manage ActionId 2 (update) keeps the administrator account exactly as it is, whatever @Admin* values a caller sends:
-- dbo.Parish.AdminUserId and the administrator's dbo.UserDetails row (e-mail, names, gender, encrypted password, active flag, role, updated-at) are unchanged; an
-- update of a parish without an administrator answers 1 (not -7) and creates no account; an administrator e-mail that another account uses does not stop the update
-- (no -96); and ActionId 1 (insert) still creates the administrator.
-- Uses the first live main parish of the database that has an administrator and a state of its country, and one fictional parish (accounts @zza.local). Everything
-- runs inside one transaction that is rolled back at the end: the successful update and insert paths only commit their own nested transaction, and every step checks
-- that the outer transaction is still open (a procedure that rolled back would stop the script there).
-- Run: sqlcmd -S <server> -d <database> -C -I -b -i db-test-492-admin-on-add-only.sql      (prints Seq, CaseName, Expected, Actual, Pass; then the summary)
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE TABLE #o (Result int);
GO

DECLARE @res TABLE (Seq int IDENTITY (1, 1), CaseName nvarchar(160), Expected nvarchar(400), Actual nvarchar(400));  -- a table variable keeps its rows after the rollback
BEGIN TRANSACTION;

DECLARE @me int, @p int, @d int, @admin int, @before nvarchar(400), @after nvarchar(400), @t nvarchar(400), @otherEmail nvarchar(255), @users int;
SELECT TOP (1) @me = Id FROM dbo.UserDetails WHERE IsDeleted = 0 ORDER BY Id;

SELECT TOP (1) @p = p.Id
FROM dbo.Parish AS p
INNER JOIN dbo.UserDetails AS u ON u.Id = p.AdminUserId AND u.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL
  AND EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.Id = p.StateId AND s.CountryId = p.CountryId)
  AND (p.VicariateId IS NULL OR EXISTS (SELECT 1 FROM dbo.Vicariate AS v WHERE v.Id = p.VicariateId AND v.DioceseId = p.DioceseId AND v.IsDeleted = 0))
ORDER BY p.Id;
SELECT @admin = AdminUserId, @d = DioceseId FROM dbo.Parish WHERE Id = @p;
SELECT TOP (1) @otherEmail = Email FROM dbo.UserDetails WHERE IsDeleted = 0 AND Id <> @admin AND Email IS NOT NULL ORDER BY Id;
SELECT @before = CONCAT(p.AdminUserId, N'|', u.Email, N'|', u.FirstName, N'|', ISNULL(u.LastName, N'-'), N'|', ISNULL(CAST(u.Gender AS nvarchar(5)), N'-'), N'|',
                        CONVERT(nvarchar(64), HASHBYTES('SHA2_256', u.PasswordEncrypted), 2), N'|', u.IsActive, N'|', u.PrimaryRoleId, N'|', CONVERT(nvarchar(30), u.UpdatedAt, 126))
FROM dbo.Parish AS p INNER JOIN dbo.UserDetails AS u ON u.Id = p.AdminUserId WHERE p.Id = @p;

DECLARE @name nvarchar(250), @patron nvarchar(250), @vic int, @so date, @eo date, @a1 nvarchar(255), @a2 nvarchar(255), @city nvarchar(100), @state int, @zip nvarchar(10),
        @country int, @mobile nvarchar(20), @landline nvarchar(20), @email nvarchar(255), @web nvarchar(255), @landmark nvarchar(255), @history nvarchar(max), @notes nvarchar(max);
SELECT @name = Name, @patron = Patron, @vic = VicariateId, @so = StartedOn, @eo = EstablishedOn, @a1 = AddressLine1, @a2 = AddressLine2, @city = City, @state = StateId,
       @zip = ZipCode, @country = CountryId, @mobile = Mobile, @landline = Landline, @email = Email, @web = Website, @landmark = Landmark, @history = History, @notes = Notes
FROM dbo.Parish WHERE Id = @p;

-- ===== update with other administrator values =====
DELETE #o;
INSERT #o EXEC Diocese.usp_Parish_Manage @ActionId = 2, @DioceseId = @d, @Id = @p, @Name = @name, @Patron = N'ZZ Admin Kept', @VicariateId = @vic, @StartedOn = @so,
    @EstablishedOn = @eo, @AddressLine1 = @a1, @AddressLine2 = @a2, @City = @city, @StateId = @state, @ZipCode = @zip, @CountryId = @country, @Mobile = @mobile,
    @Landline = @landline, @Email = @email, @Website = @web, @Landmark = @landmark, @History = @history, @Notes = @notes, @AdminEmail = @otherEmail,
    @AdminFirstName = N'ZZ Changed', @AdminLastName = NULL, @AdminGender = 1, @AdminPassword = N'Zz1!ChangedPassword', @UpdatedBy = @me;
IF @@TRANCOUNT <> 1 THROW 50001, 'The procedure ended the test transaction.', 1;
SET @t = CAST((SELECT TOP (1) Result FROM #o) AS nvarchar(20));
INSERT @res (CaseName, Expected, Actual) VALUES (N'492 update with another administrator e-mail, name, gender and password answers 1 (no -96)', N'1', @t);
SET @t = (SELECT Patron FROM dbo.Parish WHERE Id = @p);
INSERT @res (CaseName, Expected, Actual) VALUES (N'492 the parish columns are saved', N'ZZ Admin Kept', @t);
SELECT @after = CONCAT(p.AdminUserId, N'|', u.Email, N'|', u.FirstName, N'|', ISNULL(u.LastName, N'-'), N'|', ISNULL(CAST(u.Gender AS nvarchar(5)), N'-'), N'|',
                       CONVERT(nvarchar(64), HASHBYTES('SHA2_256', u.PasswordEncrypted), 2), N'|', u.IsActive, N'|', u.PrimaryRoleId, N'|', CONVERT(nvarchar(30), u.UpdatedAt, 126))
FROM dbo.Parish AS p INNER JOIN dbo.UserDetails AS u ON u.Id = p.AdminUserId WHERE p.Id = @p;
INSERT @res (CaseName, Expected, Actual) VALUES (N'492 AdminUserId and the administrator row are unchanged', @before, @after);

-- ===== a parish without an administrator stays without one =====
UPDATE dbo.Parish SET AdminUserId = NULL WHERE Id = @p;
SET @users = (SELECT COUNT(1) FROM dbo.UserDetails);
DELETE #o;
INSERT #o EXEC Diocese.usp_Parish_Manage @ActionId = 2, @DioceseId = @d, @Id = @p, @Name = @name, @Patron = @patron, @VicariateId = @vic, @StartedOn = @so,
    @EstablishedOn = @eo, @AddressLine1 = @a1, @AddressLine2 = @a2, @City = @city, @StateId = @state, @ZipCode = @zip, @CountryId = @country, @Mobile = @mobile,
    @Landline = @landline, @Email = @email, @Website = @web, @Landmark = @landmark, @History = @history, @Notes = @notes, @AdminEmail = N'new-admin@zza.local',
    @AdminFirstName = N'ZZ', @AdminLastName = N'New', @AdminGender = 0, @UpdatedBy = @me;
IF @@TRANCOUNT <> 1 THROW 50001, 'The procedure ended the test transaction.', 1;
SET @t = CONCAT((SELECT TOP (1) Result FROM #o), N'|', ISNULL(CAST((SELECT AdminUserId FROM dbo.Parish WHERE Id = @p) AS nvarchar(20)), N'NULL'), N'|', (SELECT COUNT(1) FROM dbo.UserDetails) - @users);
INSERT @res (CaseName, Expected, Actual) VALUES (N'492 update without administrator, with an e-mail and no password: Result 1 (no -7), AdminUserId NULL, no account added', N'1|NULL|0', @t);
UPDATE dbo.Parish SET AdminUserId = @admin WHERE Id = @p;

-- ===== the insert still creates the administrator =====
DELETE #o;
INSERT #o EXEC Diocese.usp_Parish_Manage @ActionId = 1, @DioceseId = @d, @Code = N'ZZA9X', @Name = N'ZZ Admin Parish', @Patron = N'ZZ Patron', @StartedOn = @so,
    @EstablishedOn = @eo, @AddressLine1 = N'1 Test Street', @City = N'Test City', @StateId = @state, @ZipCode = @zip, @CountryId = @country, @Mobile = N'5555555555',
    @Email = N'parish@zza.local', @AdminEmail = N'admin-parish@zza.local', @AdminFirstName = N'ZZ', @AdminLastName = N'Admin', @AdminGender = 0,
    @AdminPassword = N'Zz1!AdminPassword', @CreatedBy = @me;
IF @@TRANCOUNT <> 1 THROW 50001, 'The procedure ended the test transaction.', 1;
SET @t = (SELECT CONCAT(u.Email, N'|', u.PrimaryRoleId, N'|', CASE WHEN u.PasswordEncrypted IS NULL THEN N'no password' ELSE N'password' END)
          FROM dbo.Parish AS p INNER JOIN dbo.UserDetails AS u ON u.Id = p.AdminUserId WHERE p.Id = (SELECT TOP (1) Result FROM #o));
INSERT @res (CaseName, Expected, Actual) VALUES (N'492 insert creates the administrator (role 1, encrypted password)', N'admin-parish@zza.local|1|password', @t);

DELETE #o;
INSERT #o EXEC Diocese.usp_Parish_Manage @ActionId = 1, @DioceseId = @d, @Code = N'ZZA9Y', @Name = N'ZZ Admin Parish 2', @Patron = N'ZZ Patron', @StartedOn = @so,
    @EstablishedOn = @eo, @AddressLine1 = N'1 Test Street', @City = N'Test City', @StateId = @state, @ZipCode = @zip, @CountryId = @country, @Mobile = N'5555555555',
    @Email = N'parish2@zza.local', @AdminEmail = N'admin-parish@zza.local', @AdminFirstName = N'ZZ', @AdminLastName = N'Admin', @AdminGender = 0,
    @AdminPassword = N'Zz1!AdminPassword', @CreatedBy = @me;
IF @@TRANCOUNT <> 1 THROW 50001, 'The procedure ended the test transaction.', 1;
SET @t = CAST((SELECT TOP (1) Result FROM #o) AS nvarchar(20));
INSERT @res (CaseName, Expected, Actual) VALUES (N'492 insert with a used administrator e-mail still answers -96', N'-96', @t);

ROLLBACK TRANSACTION;

SELECT Seq, CaseName, Expected, Actual, CASE WHEN Expected = Actual THEN 'Pass' ELSE 'FAIL' END AS Pass FROM @res ORDER BY Seq;
SELECT COUNT(1) AS Cases, SUM(CASE WHEN Expected = Actual THEN 1 ELSE 0 END) AS Passed, SUM(CASE WHEN Expected = Actual THEN 0 ELSE 1 END) AS Failed FROM @res;
SELECT (SELECT COUNT(1) FROM dbo.Parish WHERE Code IN (N'ZZA9X', N'ZZA9Y')) + (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email LIKE N'%@zza.local') AS TestRowsLeft;
GO
