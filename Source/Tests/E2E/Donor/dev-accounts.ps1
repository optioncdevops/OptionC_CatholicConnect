# Development sign-in accounts for clicking through the Donor app against optionccom_ed (fictional, one per role):
#   superadmin@dev.catholicconnect.local (SuperAdmin 1), admin@dev.catholicconnect.local (Admin 2), donor@dev.catholicconnect.local (Donor 3)
# in the organisation 'Dev Test Org' (DMS on, licence from today for one year; its e-mail is the Admin's, as the legacy first Admin).
# Usage:
#   powershell -File dev-accounts.ps1            # creates them (or, when they exist, sets a new password); prints the password once
#   powershell -File dev-accounts.ps1 -Remove    # deletes the three accounts, their memberships and groups, and the organisation
# The connection string is read from the user-secrets of the Donor API project (as the e2e scripts do); the password is generated here,
# encrypted with dbo.usp_Password_Encrypt and never written to a file.
param([switch]$Remove)

$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..')
$project = Join-Path $repo 'Source\Backend\src\Services\Donor\CatholicConnect.Donor.API'

$line = (dotnet user-secrets list --project $project) | Where-Object { $_ -like 'ConnectionStrings:ConnString*' } | Select-Object -First 1
if (-not $line) { throw 'ConnectionStrings:ConnString is not in the user-secrets of the Donor API project.' }
$parts = @{}
foreach ($pair in $line.Substring($line.IndexOf('=') + 1).Trim().Split(';')) { if ($pair -match '^\s*([^=]+)=(.*)$') { $parts[$Matches[1].Trim().ToLower()] = $Matches[2].Trim() } }
$server = $parts['server']; if (-not $server) { $server = $parts['data source'] }
$database = $parts['database']; if (-not $database) { $database = $parts['initial catalog'] }
$user = $parts['user id']; if (-not $user) { $user = $parts['uid'] }
$env:SQLCMDPASSWORD = $parts['password']; if (-not $env:SQLCMDPASSWORD) { $env:SQLCMDPASSWORD = $parts['pwd'] }
if ($database -ne 'optionccom_ed') { throw "The Donor connection string points at $database, not optionccom_ed." }

function Invoke-Sql([string]$query)
{
    $output = & sqlcmd -S $server -U $user -d $database -C -I -b -W -h -1 -s '|' -Q "SET NOCOUNT ON; $query"
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $output" }
    return $output
}

$org = 'Dev Test Org'
$emails = "'superadmin@dev.catholicconnect.local', 'admin@dev.catholicconnect.local', 'donor@dev.catholicconnect.local'"

if ($Remove)
{
    Invoke-Sql @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @Org int = (SELECT TOP (1) OrganizationId FROM dbo.Organizations WHERE OrganizationName = N'$org');
DECLARE @Users TABLE (UserId int PRIMARY KEY);
INSERT INTO @Users SELECT UserId FROM dbo.UserDetails WHERE Email IN ($emails);
DELETE FROM Donor.DonorGroupMembers WHERE DonorId IN (SELECT UserId FROM @Users) OR GroupId IN (SELECT GroupId FROM Donor.GroupsDetails WHERE OrgId = @Org OR CreatedBy IN (SELECT UserId FROM @Users));
DELETE FROM Donor.GroupsDetails WHERE OrgId = @Org OR CreatedBy IN (SELECT UserId FROM @Users);
DELETE FROM Donor.Ref_DonorDetails WHERE DonorId IN (SELECT UserId FROM @Users) OR OrgId = @Org;
DELETE FROM Donor.LastImporteddonors WHERE OrgId = @Org;
DELETE FROM dbo.UserDetails WHERE UserId IN (SELECT UserId FROM @Users) OR OrgId = @Org;
DELETE FROM dbo.Organizations WHERE OrganizationId = @Org;
COMMIT TRANSACTION;
"@ | Out-Null
    Write-Host "Removed the development accounts and '$org'."
    return
}

# 16 characters from the sign-in alphabet [A-Za-z0-9!@#$%&], with at least one upper, lower, digit and special.
$sets = 'ABCDEFGHJKLMNPQRSTUVWXYZ', 'abcdefghijkmnpqrstuvwxyz', '23456789', '!@#$%&'
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
function Get-RandomChar([string]$set) { $b = New-Object byte[] 4; $rng.GetBytes($b); return $set[[BitConverter]::ToUInt32($b, 0) % $set.Length] }
$chars = @($sets | ForEach-Object { Get-RandomChar $_ }) + @(1..12 | ForEach-Object { Get-RandomChar ($sets -join '') })
$password = -join ($chars | Sort-Object { $b = New-Object byte[] 4; $rng.GetBytes($b); [BitConverter]::ToUInt32($b, 0) })

Invoke-Sql @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @Today date = CAST(GETDATE() AS date);
IF NOT EXISTS (SELECT 1 FROM dbo.Organizations WHERE OrganizationName = N'$org')
    INSERT INTO dbo.Organizations (OrganizationName, IsDMSAccess, DMSStartDate, DMSEndDate, CreatedDate, SchoolEMail, OrgState, OrgCountry)
    VALUES (N'$org', 1, @Today, DATEADD(YEAR, 1, @Today), @Today, 'admin@dev.catholicconnect.local', 'NY', 'United States');
DECLARE @Org int = (SELECT TOP (1) OrganizationId FROM dbo.Organizations WHERE OrganizationName = N'$org');
DECLARE @p varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$password', @PasswordEncrypted = @p OUTPUT;
MERGE dbo.UserDetails AS t
USING (VALUES ('superadmin@dev.catholicconnect.local', 'Dev', 'SuperAdmin', 1, '5550001001'),
              ('admin@dev.catholicconnect.local',      'Dev', 'Admin',      2, '5550001002'),
              ('donor@dev.catholicconnect.local',      'Dev', 'Donor',      3, '5550001003')) AS s (Email, FirstName, LastName, RoleId, Phone)
ON t.Email = s.Email
WHEN MATCHED THEN UPDATE SET PasswordEncrypted = @p, OrgId = @Org, DMSRoleId = s.RoleId, IsDMSAccess = 1, IsDeleted = 0
WHEN NOT MATCHED THEN INSERT (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, CreatedDate, CreatedBy, DMSRoleId, IsDMSAccess, IsDeleted, IsLastInsertedRow, JoinedDate, PhoneNumber, Gender)
    VALUES (@Org, 0, s.FirstName, s.LastName, s.Email, @p, GETDATE(), 0, s.RoleId, 1, 0, 0, GETDATE(), s.Phone, 1);
COMMIT TRANSACTION;
"@ | Out-Null

Write-Host "Organisation: $org"
Write-Host 'SuperAdmin:   superadmin@dev.catholicconnect.local'
Write-Host 'Admin:        admin@dev.catholicconnect.local'
Write-Host 'Donor:        donor@dev.catholicconnect.local'
Write-Host "Password:     $password   (same for all three; shown once, not stored)"
