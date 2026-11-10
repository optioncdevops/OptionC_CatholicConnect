-- One-time: creates the first diocese and its first administrator, so somebody can sign in to the empty database
-- (decision D3 of Doc/Migration/DiocesePortal/README.md: no legacy rows are copied).
-- Run by hand with sqlcmd (or SSMS in SQLCMD mode) after 2.Script has been applied (042 creates the password key), after a backup. Nothing
-- secret is stored here: the values are sqlcmd variables, and the password is given as the environment variable AdminPassword (never with -v,
-- which would leave it in the command history). The database encrypts it with dbo.usp_Password_Encrypt (042_dbo_PasswordEncryption.sql).
--   PowerShell:  $env:AdminPassword = Read-Host 'Password'      (8 to 40 characters, no single quote)
--                sqlcmd -S <server> -d <database> -E -C -I -b -i 001_dbo_FirstDioceseAdministrator.sql
--                       -v DioceseName="..." AdminEmail="..." AdminFirstName="..." AdminLastName="..."
--                Remove-Item Env:AdminPassword
-- The script ends by clearing the cached ad-hoc plans, so the batch text that carried the password does not stay in the plan cache (needs
-- ALTER SERVER STATE, which the person running a go-live script has).
-- The administrator gets role 1 (Admin) and Read/Write (1) on every feature of the Diocese portal in the new diocese. Other roles get
-- rights through the User Rights screen. Safe to run more than once: nothing is created when the e-mail already has an account.

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @DioceseName nvarchar(250) = N'$(DioceseName)';
DECLARE @AdminEmail nvarchar(255) = N'$(AdminEmail)';
DECLARE @AdminFirstName nvarchar(100) = N'$(AdminFirstName)';
DECLARE @AdminLastName nvarchar(100) = N'$(AdminLastName)';
DECLARE @AdminPassword nvarchar(50) = N'$(AdminPassword)';
DECLARE @AdminRoleId int = 1;

IF EXISTS (SELECT 1 FROM dbo.UserAccount WHERE Email = @AdminEmail AND IsDeleted = 0)
BEGIN
    PRINT 'An account with this e-mail already exists: nothing was created.';
    RETURN;
END

IF LEN(@AdminPassword) NOT BETWEEN 8 AND 40
    THROW 50002, 'AdminPassword must have 8 to 40 characters.', 1;

DECLARE @AdminPasswordEncrypted varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = @AdminPassword, @PasswordEncrypted = @AdminPasswordEncrypted OUTPUT;

BEGIN TRANSACTION;

DECLARE @DioceseId int;
INSERT INTO dbo.Diocese (Name) VALUES (@DioceseName);
SET @DioceseId = CAST(SCOPE_IDENTITY() AS int);

DECLARE @UserId int;
INSERT INTO dbo.UserAccount (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess)
VALUES (@DioceseId, @AdminEmail, @AdminPasswordEncrypted, @AdminFirstName, NULLIF(@AdminLastName, N''), @AdminRoleId, 1);
SET @UserId = CAST(SCOPE_IDENTITY() AS int);

UPDATE dbo.Diocese SET CreatedBy = @UserId WHERE Id = @DioceseId;
UPDATE dbo.UserAccount SET CreatedBy = @UserId WHERE Id = @UserId;

INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight, CreatedBy)
SELECT @DioceseId, @AdminRoleId, f.Id, 1, @UserId
FROM Diocese.ModuleFeature AS f
WHERE f.RoutePath IS NOT NULL;

COMMIT TRANSACTION;

PRINT CONCAT('Created diocese ', @DioceseId, ' and administrator account ', @UserId, '.');
GO

DBCC FREESYSTEMCACHE (N'SQL Plans') WITH NO_INFOMSGS;
GO
