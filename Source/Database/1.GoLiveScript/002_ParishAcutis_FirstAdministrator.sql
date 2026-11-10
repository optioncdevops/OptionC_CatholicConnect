-- One-time: creates the first Acutis administrator, so somebody can sign in to the empty Acutis portal
-- (decision D3 of Doc/Migration/DiocesePortal/README.md applies here too: no legacy rows are copied).
-- Run by hand with sqlcmd (or SSMS in SQLCMD mode) after 2.Script has been applied (019 to 021), after a backup. Nothing secret is stored here:
-- the values are sqlcmd variables given on the command line, and the password is passed only as its hash.
--   1. Make the hash:  powershell -File Source\Database\1.GoLiveScript\New-PasswordHash.ps1   (asks for the password, prints the hash)
--   2. Run:            sqlcmd -S <server> -d <database> -E -i 002_ParishAcutis_FirstAdministrator.sql
--                        -v AdminEmail="..." AdminFirstName="..." AdminLastName="..." AdminPasswordHash="v1.600000...."
-- The administrator gets role 36 (Acutis Admin), which has Read/Write on every Acutis feature (script 020), no diocese and no parish.
-- Safe to run more than once: nothing is created when the e-mail already has an account.

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @AdminEmail nvarchar(255) = N'$(AdminEmail)';
DECLARE @AdminFirstName nvarchar(100) = N'$(AdminFirstName)';
DECLARE @AdminLastName nvarchar(100) = N'$(AdminLastName)';
DECLARE @AdminPasswordHash varchar(200) = '$(AdminPasswordHash)';
DECLARE @AdminRoleId int = 36;

IF EXISTS (SELECT 1 FROM dbo.UserAccount WHERE Email = @AdminEmail AND IsDeleted = 0)
BEGIN
    PRINT 'An account with this e-mail already exists: nothing was created.';
    RETURN;
END

IF @AdminPasswordHash NOT LIKE 'v1.%'
    THROW 50003, 'AdminPasswordHash must be the output of New-PasswordHash.ps1.', 1;

BEGIN TRANSACTION;

DECLARE @UserId int;
INSERT INTO dbo.UserAccount (Email, PasswordHash, FirstName, LastName, PrimaryRoleId, HasAcutisPortalAccess)
VALUES (@AdminEmail, @AdminPasswordHash, @AdminFirstName, NULLIF(@AdminLastName, N''), @AdminRoleId, 1);
SET @UserId = CAST(SCOPE_IDENTITY() AS int);

UPDATE dbo.UserAccount SET CreatedBy = @UserId WHERE Id = @UserId;

COMMIT TRANSACTION;

PRINT CONCAT('Created Acutis administrator account ', @UserId, '.');
