-- One-time: creates the first diocese and its first administrator, so somebody can sign in to the empty database
-- (decision D3 of Doc/Migration/DiocesePortal/README.md: no legacy rows are copied).
-- Run by hand with sqlcmd (or SSMS in SQLCMD mode) after 2.Script has been applied, after a backup. Nothing secret is stored here:
-- the values are sqlcmd variables given on the command line, and the password is passed only as its hash.
--   1. Make the hash:  powershell -File Source\Database\1.GoLiveScript\New-PasswordHash.ps1   (asks for the password, prints the hash)
--   2. Run:            sqlcmd -S <server> -d <database> -E -i 001_dbo_FirstDioceseAdministrator.sql
--                        -v DioceseName="..." AdminEmail="..." AdminFirstName="..." AdminLastName="..." AdminPasswordHash="v1.600000...."
-- The administrator gets role 1 (Admin) and Read/Write (1) on every feature of the Diocese portal in the new diocese. Other roles get
-- rights through the User Rights screen. Safe to run more than once: nothing is created when the e-mail already has an account.

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @DioceseName nvarchar(250) = N'$(DioceseName)';
DECLARE @AdminEmail nvarchar(255) = N'$(AdminEmail)';
DECLARE @AdminFirstName nvarchar(100) = N'$(AdminFirstName)';
DECLARE @AdminLastName nvarchar(100) = N'$(AdminLastName)';
DECLARE @AdminPasswordHash varchar(200) = '$(AdminPasswordHash)';
DECLARE @AdminRoleId int = 1;

IF EXISTS (SELECT 1 FROM dbo.UserAccount WHERE Email = @AdminEmail AND IsDeleted = 0)
BEGIN
    PRINT 'An account with this e-mail already exists: nothing was created.';
    RETURN;
END

IF @AdminPasswordHash NOT LIKE 'v1.%'
    THROW 50002, 'AdminPasswordHash must be the output of New-PasswordHash.ps1.', 1;

BEGIN TRANSACTION;

DECLARE @DioceseId int;
INSERT INTO dbo.Diocese (Name) VALUES (@DioceseName);
SET @DioceseId = CAST(SCOPE_IDENTITY() AS int);

DECLARE @UserId int;
INSERT INTO dbo.UserAccount (DioceseId, Email, PasswordHash, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess)
VALUES (@DioceseId, @AdminEmail, @AdminPasswordHash, @AdminFirstName, NULLIF(@AdminLastName, N''), @AdminRoleId, 1);
SET @UserId = CAST(SCOPE_IDENTITY() AS int);

UPDATE dbo.Diocese SET CreatedBy = @UserId WHERE Id = @DioceseId;
UPDATE dbo.UserAccount SET CreatedBy = @UserId WHERE Id = @UserId;

INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight, CreatedBy)
SELECT @DioceseId, @AdminRoleId, f.Id, 1, @UserId
FROM Diocese.ModuleFeature AS f
WHERE f.RoutePath IS NOT NULL;

COMMIT TRANSACTION;

PRINT CONCAT('Created diocese ', @DioceseId, ' and administrator account ', @UserId, '.');
