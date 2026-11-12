-- One-time: creates the first Acutis administrator, so somebody can sign in to the empty Acutis portal
-- (decision D3 of Doc/Migration/DiocesePortal/README.md applies here too: no legacy rows are copied).
-- Run by hand with sqlcmd (or SSMS in SQLCMD mode) after 2.Script has been applied (042 creates the password key), after a backup. Nothing
-- secret is stored here: the values are sqlcmd variables, and the password is given as the environment variable AdminPassword (never with -v,
-- which would leave it in the command history). The database encrypts it with dbo.usp_Password_Encrypt (042_dbo_PasswordEncryption.sql).
--   PowerShell:  $env:AdminPassword = Read-Host 'Password'      (8 to 40 characters, no single quote)
--                sqlcmd -S <server> -d <database> -E -C -I -b -i 002_ParishAcutis_FirstAdministrator.sql
--                       -v AdminEmail="..." AdminFirstName="..." AdminLastName="..."
--                Remove-Item Env:AdminPassword
-- The script ends by clearing the cached ad-hoc plans, so the batch text that carried the password does not stay in the plan cache (needs
-- ALTER SERVER STATE, which the person running a go-live script has).
-- The administrator is a row of ParishAcutis.UserDetails with role 1 (Acutis Admin of ParishAcutis.Role), which has Read/Write on every Acutis feature
-- (script 051). The e-mail only has to be free among the Acutis users (a Diocese or Parish account may use the same e-mail).
-- Safe to run more than once: nothing is created when the e-mail already has an account.

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @AdminEmail nvarchar(255) = N'$(AdminEmail)';
DECLARE @AdminFirstName nvarchar(100) = N'$(AdminFirstName)';
DECLARE @AdminLastName nvarchar(100) = N'$(AdminLastName)';
DECLARE @AdminPassword nvarchar(50) = N'$(AdminPassword)';
DECLARE @AdminRoleId int = 1;

IF EXISTS (SELECT 1 FROM ParishAcutis.UserDetails WHERE Email = @AdminEmail AND IsDeleted = 0)
BEGIN
    PRINT 'An account with this e-mail already exists: nothing was created.';
    RETURN;
END

IF LEN(@AdminPassword) NOT BETWEEN 8 AND 40
    THROW 50003, 'AdminPassword must have 8 to 40 characters.', 1;

DECLARE @AdminPasswordEncrypted varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = @AdminPassword, @PasswordEncrypted = @AdminPasswordEncrypted OUTPUT;

BEGIN TRANSACTION;

DECLARE @UserId int;
INSERT INTO ParishAcutis.UserDetails (Email, PasswordEncrypted, FirstName, LastName, RoleId)
VALUES (@AdminEmail, @AdminPasswordEncrypted, @AdminFirstName, NULLIF(@AdminLastName, N''), @AdminRoleId);
SET @UserId = CAST(SCOPE_IDENTITY() AS int);

UPDATE ParishAcutis.UserDetails SET CreatedBy = @UserId WHERE Id = @UserId;

COMMIT TRANSACTION;

PRINT CONCAT('Created Acutis administrator account ', @UserId, '.');
GO

DBCC FREESYSTEMCACHE (N'SQL Plans') WITH NO_INFOMSGS;
GO
