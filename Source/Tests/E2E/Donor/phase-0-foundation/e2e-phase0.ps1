# End-to-end checks of Donor phase 0 (sign-in, organisation chooser, role switch, session, password change, forgot / reset password,
# public sign-up, server-side access) against a running Donor API and the development database optionccom_ed. Usage (the API must be
# running; direct: http://localhost:5086, through the gateway: http://localhost:5080/donor):
#   powershell -File e2e-phase0.ps1 [-BaseUrl http://localhost:5086]
# The connection string is read from the user-secrets of the Donor API project (ConnectionStrings:ConnString); nothing secret is printed
# or written. The script creates fictional organisations (two with a licence running into the future, one with an expired licence) and
# fictional accounts (e-mail ending @e2e.catholicconnect.local, random passwords generated here and encrypted with dbo.usp_Password_Encrypt),
# and removes everything it created in the finally block. It never updates the columns the legacy trigger dbo.EDV_SSOUserInsert watches
# (Email, FirstName, LastName, Password, OrgId, IsDeleted).
param([string]$BaseUrl = 'http://localhost:5086')

$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$project = Join-Path $repo 'Source\Backend\src\Services\Donor\CatholicConnect.Donor.API'

#region Database access
$line = (dotnet user-secrets list --project $project) | Where-Object { $_ -like 'ConnectionStrings:ConnString*' } | Select-Object -First 1
if (-not $line) { throw 'ConnectionStrings:ConnString is not in the user-secrets of the Donor API project.' }
$parts = @{}
foreach ($pair in $line.Substring($line.IndexOf('=') + 1).Trim().Split(';')) { if ($pair -match '^\s*([^=]+)=(.*)$') { $parts[$Matches[1].Trim().ToLower()] = $Matches[2].Trim() } }
$server = $parts['server']; if (-not $server) { $server = $parts['data source'] }
$database = $parts['database']; if (-not $database) { $database = $parts['initial catalog'] }
$user = $parts['user id']; if (-not $user) { $user = $parts['uid'] }
$env:SQLCMDPASSWORD = $parts['password']; if (-not $env:SQLCMDPASSWORD) { $env:SQLCMDPASSWORD = $parts['pwd'] }

function Invoke-Sql([string]$query)
{
    $output = & sqlcmd -S $server -U $user -d $database -C -I -b -W -h -1 -s '|' -Q "SET NOCOUNT ON; $query"
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $output" }
    return $output
}

function Get-SqlValue([string]$query)
{
    return "$(Invoke-Sql $query | Where-Object { $_ -ne '' } | Select-Object -Last 1)".Trim()
}
#endregion

#region Helpers
$results = New-Object System.Collections.Generic.List[object]
function Add-Case([string]$id, [string]$case, [string]$expected, [string]$actual, [bool]$pass)
{
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Expected = $expected; Actual = $actual; Status = $(if ($pass) { 'Pass' } else { 'Fail' }) })
}

function Invoke-Api([string]$method, [string]$path, $body, [string]$token)
{
    $headers = @{}
    if ($token) { $headers['Authorization'] = "Bearer $token" }
    $arguments = @{ Uri = "$BaseUrl/api/v1/$path"; Method = $method; Headers = $headers; UseBasicParsing = $true }
    if ($null -ne $body) { $arguments['Body'] = ($body | ConvertTo-Json -Compress); $arguments['ContentType'] = 'application/json' }
    try
    {
        $response = Invoke-WebRequest @arguments
        $raw = $response.Content
        $status = [int]$response.StatusCode
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        $status = [int]$failure.StatusCode
        $reader = New-Object System.IO.StreamReader($failure.GetResponseStream())
        $raw = $reader.ReadToEnd()
    }
    $parsed = $null
    if ($raw) { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = $status; Raw = $raw; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }) }
}

function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}

function Get-Claims([string]$token)
{
    if (-not $token) { return [pscustomobject]@{ OrganizationId = ''; RoleId = '' } }
    $payload = $token.Split('.')[1].Replace('-', '+').Replace('_', '/')
    while ($payload.Length % 4) { $payload += '=' }
    return [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($payload)) | ConvertFrom-Json
}

function Get-Sha256Hex([string]$value)
{
    $sha = [Security.Cryptography.SHA256]::Create()
    try { return (($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($value)) | ForEach-Object { $_.ToString('x2') }) -join '') } finally { $sha.Dispose() }
}

function New-Token
{
    $bytes = New-Object byte[] 32
    [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
    return (($bytes | ForEach-Object { $_.ToString('x2') }) -join '')
}
#endregion

$tag = "e2e$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$pass = @{ donor = New-Password; admin = New-Password; multi = New-Password; deact = New-Password; expired = New-Password; sa = New-Password; reset = New-Password; existing = New-Password }
$passNew = New-Password; $passReset = New-Password; $passSignUp = New-Password
$mail = @{ donor = "$tag.donor$domain"; admin = "$tag.admin$domain"; multi = "$tag.multi$domain"; deact = "$tag.deact$domain"; expired = "$tag.expired$domain"; sa = "$tag.sa$domain"; reset = "$tag.reset$domain"; existing = "$tag.existing$domain"; signup = "$tag.signup$domain"; nobody = "$tag.nobody$domain" }

try
{
    #region Setup
    $setup = @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @Today date = CAST(GETDATE() AS date);
INSERT INTO dbo.Organizations (OrganizationName, IsDMSAccess, DMSStartDate, DMSEndDate, CreatedDate) VALUES
 ('E2E Org A $tag', 1, DATEADD(DAY, -1, @Today), DATEADD(YEAR, 1, @Today), @Today),
 ('E2E Org B $tag', 1, DATEADD(DAY, -1, @Today), DATEADD(YEAR, 1, @Today), @Today),
 ('E2E Org C $tag', 1, DATEADD(YEAR, -2, @Today), DATEADD(DAY, -1, @Today), @Today);
DECLARE @A int = (SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName = 'E2E Org A $tag');
DECLARE @B int = (SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName = 'E2E Org B $tag');
DECLARE @C int = (SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName = 'E2E Org C $tag');
DECLARE @p1 varbinary(512), @p2 varbinary(512), @p3 varbinary(512), @p4 varbinary(512), @p5 varbinary(512), @p6 varbinary(512), @p7 varbinary(512), @p8 varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.donor)', @PasswordEncrypted = @p1 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.admin)', @PasswordEncrypted = @p2 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.multi)', @PasswordEncrypted = @p3 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.deact)', @PasswordEncrypted = @p4 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.expired)', @PasswordEncrypted = @p5 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.sa)', @PasswordEncrypted = @p6 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.reset)', @PasswordEncrypted = @p7 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.existing)', @PasswordEncrypted = @p8 OUTPUT;
INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, CreatedDate, CreatedBy, DMSRoleId, IsDMSAccess, IsDeleted, IsLastInsertedRow) VALUES
 (@A, 0, 'E2E', 'Donor',    '$($mail.donor)',    @p1, GETDATE(), 0, 3, 1, 0, 0),
 (@A, 0, 'E2E', 'Admin',    '$($mail.admin)',    @p2, GETDATE(), 0, 2, 1, 0, 0),
 (@A, 0, 'E2E', 'Multi',    '$($mail.multi)',    @p3, GETDATE(), 0, 2, 1, 0, 0),
 (@A, 0, 'E2E', 'Deact',    '$($mail.deact)',    @p4, GETDATE(), 0, 3, 0, 0, 0),
 (@C, 0, 'E2E', 'Expired',  '$($mail.expired)',  @p5, GETDATE(), 0, 3, 1, 0, 0),
 (@A, 0, 'E2E', 'Super',    '$($mail.sa)',       @p6, GETDATE(), 0, 1, 1, 0, 0),
 (@A, 0, 'E2E', 'Reset',    '$($mail.reset)',    @p7, GETDATE(), 0, 3, 1, 0, 0),
 (@B, 0, 'E2E', 'Existing', '$($mail.existing)', @p8, GETDATE(), 0, 3, 1, 0, 0);
INSERT INTO Donor.Ref_DonorDetails (DonorId, OrgId, InvitedBy, InvitedOn, IsDeleted, Createdby, IsLastInsertedRow, DMSRoleId, IsDMSAccess)
SELECT UserId, @B, 0, GETDATE(), 0, UserId, 0, 2, 1 FROM dbo.UserDetails WHERE Email = '$($mail.multi)';
COMMIT TRANSACTION;
SELECT CONCAT(@A, '|', @B, '|', @C, '|', (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.donor)'), '|', (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.admin)'), '|', (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.reset)'));
"@
    $ids = (Get-SqlValue $setup).Split('|')
    $orgA = [int]$ids[0]; $orgB = [int]$ids[1]; $orgC = [int]$ids[2]; $donorId = [int]$ids[3]; $adminId = [int]$ids[4]; $resetId = [int]$ids[5]
    #endregion

    #region Sign-in and session
    $r = Invoke-Api 'GET' 'Authentication/GetSession' $null ''
    Add-Case 'D0-01' 'GetSession without a token' '401' "$($r.Status)" ($r.Status -eq 401)

    $r = Invoke-Api 'POST' 'Authentication/SignIn' @{ email = $mail.nobody; password = $pass.donor } ''
    Add-Case 'D0-02' 'Sign-in, unknown e-mail' '401 Invalid Email Or Password.' "$($r.Status) $($r.Message)" ($r.Status -eq 401 -and $r.Message -eq 'Invalid Email Or Password.')

    $r = Invoke-Api 'POST' 'Authentication/SignIn' @{ email = $mail.donor; password = "$($pass.donor)x" } ''
    Add-Case 'D0-03' 'Sign-in, wrong password (same answer, no default password)' '401 Invalid Email Or Password.' "$($r.Status) $($r.Message)" ($r.Status -eq 401 -and $r.Message -eq 'Invalid Email Or Password.')

    $r = Invoke-Api 'POST' 'Authentication/SignIn' @{ email = 'not-an-email'; password = '' } ''
    Add-Case 'D0-04' 'Sign-in, invalid body' '400 with field errors' "$($r.Status) errors=$(@($r.Body.errors).Count)" ($r.Status -eq 400 -and @($r.Body.errors).Count -ge 2)

    $r = Invoke-Api 'POST' 'Authentication/SignIn' @{ email = $mail.donor; password = $pass.donor } ''
    $donorToken = $r.Data.token
    $routes = @($r.Data.menu | Where-Object { $_.routePath } | ForEach-Object { $_.routePath })
    $claims = Get-Claims $donorToken
    Add-Case 'D0-05' 'Sign-in, donor: role 3, home organisation, Donor menu, token claims' "200 role 3 org $orgA /my-giving claim org $orgA" "$($r.Status) role=$($r.Data.user.roleId) org=$($r.Data.user.organizationId) giving=$($routes -contains '/my-giving') claim=$($claims.OrganizationId)" ($r.Status -eq 200 -and $r.Message -eq 'Signed In Successfully.' -and $r.Data.user.roleId -eq 3 -and $r.Data.user.organizationId -eq $orgA -and $routes -contains '/my-giving' -and "$($claims.OrganizationId)" -eq "$orgA" -and "$($claims.RoleId)" -eq '3' -and -not $r.Data.requiresOrganization)
    Add-Case 'D0-06' 'Sign-in answer carries no password' 'no "password" key in the body' "contains=$($r.Raw -match '(?i)"password"')" (-not ($r.Raw -match '(?i)"password"'))
    $access = @($r.Data.menu | ForEach-Object { $_.accessRight } | Sort-Object -Unique)
    Add-Case 'D0-07' 'Menu entries: kind 1 top / 2 child, accessRight 1' 'kinds 1,2; accessRight 1' "kinds=$((@($r.Data.menu | ForEach-Object { $_.kind } | Sort-Object -Unique)) -join ',') access=$($access -join ',')" (($access -join ',') -eq '1' -and ((@($r.Data.menu | ForEach-Object { $_.kind } | Sort-Object -Unique)) -join ',') -eq '1,2')

    $joined = Get-SqlValue "SELECT CONCAT(CASE WHEN JoinedDate IS NULL THEN 0 ELSE 1 END, CASE WHEN LastLoginDate IS NULL THEN 0 ELSE 1 END) FROM dbo.UserDetails WHERE UserId = $donorId"
    Add-Case 'D0-08' 'Sign-in side effects: JoinedDate and LastLoginDate set' '11' $joined ($joined -eq '11')

    $r = Invoke-Api 'GET' 'Authentication/GetSession' $null $donorToken
    Add-Case 'D0-09' 'GetSession with the token' '200 same user and organisation' "$($r.Status) org=$($r.Data.user.organizationId)" ($r.Status -eq 200 -and $r.Data.user.organizationId -eq $orgA -and $r.Data.user.userId -eq $donorId)

    $r = Invoke-Api 'POST' 'Authentication/SignIn' @{ email = $mail.deact; password = $pass.deact } ''
    Add-Case 'D0-10' 'Sign-in, deactivated account, right password' '403 Your Account Has Been Deactivated, Please Contact Administrator.' "$($r.Status) $($r.Message)" ($r.Status -eq 403 -and $r.Message -eq 'Your Account Has Been Deactivated, Please Contact Administrator.')

    $r = Invoke-Api 'POST' 'Authentication/SignIn' @{ email = $mail.expired; password = $pass.expired } ''
    Add-Case 'D0-11' 'Sign-in, organisation licence expired' '403 licence message, no token' "$($r.Status) $($r.Message)" ($r.Status -eq 403 -and $r.Message -eq 'Your Organization Does Not Have An Active Donor Licence, Please Contact Administrator.' -and -not $r.Data.token)

    $r = Invoke-Api 'POST' 'Authentication/SignIn' @{ email = $mail.admin; password = $pass.admin } ''
    $adminToken = $r.Data.token
    $adminRoutes = @($r.Data.menu | Where-Object { $_.routePath } | ForEach-Object { $_.routePath })
    Add-Case 'D0-12' 'Sign-in, Admin of one organisation: chosen automatically' "200 role 2 org $orgA roles 2,3 /donors" "$($r.Status) role=$($r.Data.user.roleId) org=$($r.Data.user.organizationId) roles=$((@($r.Data.roles | ForEach-Object { $_.roleId })) -join ',') donors=$($adminRoutes -contains '/donors')" ($r.Status -eq 200 -and $r.Data.user.roleId -eq 2 -and $r.Data.user.organizationId -eq $orgA -and ((@($r.Data.roles | ForEach-Object { $_.roleId })) -join ',') -eq '2,3' -and $adminRoutes -contains '/donors' -and @($r.Data.organizations).Count -eq 0)
    #endregion

    #region Organisation chooser
    $r = Invoke-Api 'POST' 'Authentication/SignIn' @{ email = $mail.multi; password = $pass.multi } ''
    $limitedToken = $r.Data.token
    Add-Case 'D0-13' 'Sign-in, Admin of two organisations: chooser' '200 requiresOrganization, 2 organisations, no menu, token org 0' "$($r.Status) $($r.Message) requires=$($r.Data.requiresOrganization) orgs=$(@($r.Data.organizations).Count) menu=$(@($r.Data.menu).Count) claim=$((Get-Claims $limitedToken).OrganizationId)" ($r.Status -eq 200 -and $r.Message -eq 'Choose The Organization To Work With.' -and $r.Data.requiresOrganization -eq $true -and @($r.Data.organizations).Count -eq 2 -and @($r.Data.menu).Count -eq 0 -and "$((Get-Claims $limitedToken).OrganizationId)" -eq '0')

    $r = Invoke-Api 'GET' 'Authentication/GetSession' $null $limitedToken
    Add-Case 'D0-14' 'GetSession with the limited token' '200 requiresOrganization, no menu' "$($r.Status) requires=$($r.Data.requiresOrganization) menu=$(@($r.Data.menu).Count)" ($r.Status -eq 200 -and $r.Data.requiresOrganization -eq $true -and @($r.Data.menu).Count -eq 0)

    $a = Get-SqlValue "DECLARE @u int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.multi)'); EXEC Donor.usp_Authentication_GetAccess @UserId = @u, @OrgId = 0, @RoleId = 2;"
    Add-Case 'D0-15' 'The limited token (organisation 0) passes no role check' 'HasAccess 0' $a ($a -eq '0')

    $r = Invoke-Api 'POST' 'Authentication/SelectOrganization' @{ organizationId = $orgC } $limitedToken
    Add-Case 'D0-16' 'Select an organisation the user does not administer' '403 You Are Not An Administrator Of This Organization.' "$($r.Status) $($r.Message)" ($r.Status -eq 403 -and $r.Message -eq 'You Are Not An Administrator Of This Organization.')

    $r = Invoke-Api 'POST' 'Authentication/SelectOrganization' @{ organizationId = $orgB } $limitedToken
    $selectedToken = $r.Data.token
    Add-Case 'D0-17' 'Select organisation B' "200 org $orgB, Admin menu, claim org $orgB" "$($r.Status) $($r.Message) org=$($r.Data.user.organizationId) claim=$((Get-Claims $selectedToken).OrganizationId) menu=$(@($r.Data.menu).Count)" ($r.Status -eq 200 -and $r.Message -eq 'Organization Selected Successfully.' -and $r.Data.user.organizationId -eq $orgB -and "$((Get-Claims $selectedToken).OrganizationId)" -eq "$orgB" -and @($r.Data.menu).Count -gt 0 -and -not $r.Data.requiresOrganization)

    $r = Invoke-Api 'POST' 'Authentication/SelectOrganization' @{ organizationId = $orgA } $donorToken
    Add-Case 'D0-18' 'Select organisation as a donor' '403' "$($r.Status)" ($r.Status -eq 403)

    $r = Invoke-Api 'POST' 'Authentication/SelectOrganization' @{ organizationId = $orgA } ''
    Add-Case 'D0-19' 'Select organisation without a token' '401' "$($r.Status)" ($r.Status -eq 401)
    #endregion

    #region Role switch
    $r = Invoke-Api 'POST' 'Authentication/SwitchRole' @{ roleId = 3 } $adminToken
    $switched = $r.Data.token
    Add-Case 'D0-20' 'Admin switches to Donor (held role)' "200 role 3 org $orgA, claim role 3, Donor menu" "$($r.Status) $($r.Message) role=$($r.Data.user.roleId) org=$($r.Data.user.organizationId) claim=$((Get-Claims $switched).RoleId)" ($r.Status -eq 200 -and $r.Message -eq 'Role Changed Successfully.' -and $r.Data.user.roleId -eq 3 -and $r.Data.user.organizationId -eq $orgA -and "$((Get-Claims $switched).RoleId)" -eq '3' -and (@($r.Data.menu | ForEach-Object { $_.routePath }) -contains '/my-giving'))

    $r = Invoke-Api 'POST' 'Authentication/SwitchRole' @{ roleId = 2 } $switched
    Add-Case 'D0-21' 'Donor (an Admin) switches back to Admin' '200 role 2' "$($r.Status) role=$($r.Data.user.roleId)" ($r.Status -eq 200 -and $r.Data.user.roleId -eq 2)

    $r = Invoke-Api 'POST' 'Authentication/SwitchRole' @{ roleId = 1 } $adminToken
    Add-Case 'D0-22' 'Switch to SuperAdmin, not held (legacy allowed it)' '403 You Do Not Hold This Role.' "$($r.Status) $($r.Message)" ($r.Status -eq 403 -and $r.Message -eq 'You Do Not Hold This Role.')

    $r = Invoke-Api 'POST' 'Authentication/SwitchRole' @{ roleId = 2 } $donorToken
    Add-Case 'D0-23' 'Donor switches to Admin, not held' '403' "$($r.Status) $($r.Message)" ($r.Status -eq 403 -and $r.Message -eq 'You Do Not Hold This Role.')

    $r = Invoke-Api 'POST' 'Authentication/SwitchRole' @{ roleId = 9 } $donorToken
    Add-Case 'D0-24' 'Switch role, invalid role (9, the legacy remap value)' '400' "$($r.Status)" ($r.Status -eq 400)

    $r = Invoke-Api 'POST' 'Authentication/SwitchRole' @{ roleId = 3 } ''
    Add-Case 'D0-25' 'Switch role without a token' '401' "$($r.Status)" ($r.Status -eq 401)

    $r = Invoke-Api 'POST' 'Authentication/SignIn' @{ email = $mail.sa; password = $pass.sa } ''
    $saToken = $r.Data.token
    $saRoutes = @($r.Data.menu | Where-Object { $_.routePath } | ForEach-Object { $_.routePath })
    Add-Case 'D0-26' 'Sign-in, SuperAdmin: no organisation scope, SuperAdmin menu' '200 role 1 org 0 /add-organization' "$($r.Status) role=$($r.Data.user.roleId) org=$($r.Data.user.organizationId) add=$($saRoutes -contains '/add-organization')" ($r.Status -eq 200 -and $r.Data.user.roleId -eq 1 -and $r.Data.user.organizationId -eq 0 -and $saRoutes -contains '/add-organization')

    $r = Invoke-Api 'POST' 'Authentication/SwitchRole' @{ roleId = 3 } $saToken
    Add-Case 'D0-27' 'SuperAdmin switches to Donor: home organisation' "200 role 3 org $orgA" "$($r.Status) role=$($r.Data.user.roleId) org=$($r.Data.user.organizationId)" ($r.Status -eq 200 -and $r.Data.user.roleId -eq 3 -and $r.Data.user.organizationId -eq $orgA)
    #endregion

    #region Access check in the database (Donor.usp_Authentication_GetAccess)
    $a1 = Get-SqlValue "EXEC Donor.usp_Authentication_GetAccess @UserId = $adminId, @OrgId = $orgA, @RoleId = 2;"
    $a2 = Get-SqlValue "EXEC Donor.usp_Authentication_GetAccess @UserId = $adminId, @OrgId = $orgB, @RoleId = 2;"
    $a3 = Get-SqlValue "EXEC Donor.usp_Authentication_GetAccess @UserId = $adminId, @OrgId = 0, @RoleId = 1;"
    $a4 = Get-SqlValue "EXEC Donor.usp_Authentication_GetAccess @UserId = $donorId, @OrgId = $orgA, @RoleId = 3;"
    Add-Case 'D0-28' 'Access: Admin in own organisation 1, other organisation 0, role not held 0, donor 1' '1,0,0,1' "$a1,$a2,$a3,$a4" ("$a1,$a2,$a3,$a4" -eq '1,0,0,1')

    Invoke-Sql "UPDATE dbo.Organizations SET DMSEndDate = DATEADD(DAY, -1, CAST(GETDATE() AS date)) WHERE OrganizationId = $orgA;" | Out-Null
    $a = Get-SqlValue "EXEC Donor.usp_Authentication_GetAccess @UserId = $adminId, @OrgId = $orgA, @RoleId = 2;"
    $s = Invoke-Api 'GET' 'Authentication/GetSession' $null $adminToken
    Add-Case 'D0-29' 'Licence ends while the token is valid: access 0 and session refused (read on every call)' 'access 0, GetSession 401' "access $a, GetSession $($s.Status)" ($a -eq '0' -and $s.Status -eq 401)
    Invoke-Sql "UPDATE dbo.Organizations SET DMSEndDate = DATEADD(YEAR, 1, CAST(GETDATE() AS date)) WHERE OrganizationId = $orgA;" | Out-Null

    Invoke-Sql "UPDATE dbo.UserDetails SET IsDMSAccess = 0 WHERE UserId = $donorId;" | Out-Null
    $s = Invoke-Api 'GET' 'Authentication/GetSession' $null $donorToken
    Add-Case 'D0-30' 'Account deactivated while the token is valid: session refused' '401' "$($s.Status)" ($s.Status -eq 401)
    Invoke-Sql "UPDATE dbo.UserDetails SET IsDMSAccess = 1 WHERE UserId = $donorId;" | Out-Null
    #endregion

    #region Password change
    $r = Invoke-Api 'POST' 'Authentication/ChangePassword' @{ currentPassword = "$($pass.donor)x"; newPassword = $passNew } $donorToken
    Add-Case 'D0-31' 'Change password, wrong current password (legacy reported success)' '422 The Current Password Is Incorrect.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The Current Password Is Incorrect.')

    $r = Invoke-Api 'POST' 'Authentication/ChangePassword' @{ currentPassword = $pass.donor; newPassword = 'weakpass' } $donorToken
    Add-Case 'D0-32' 'Change password, weak new password (rule now on the server)' '400' "$($r.Status)" ($r.Status -eq 400)

    $r = Invoke-Api 'POST' 'Authentication/ChangePassword' @{ currentPassword = $pass.donor; newPassword = $passNew } ''
    Add-Case 'D0-33' 'Change password without a token' '401' "$($r.Status)" ($r.Status -eq 401)

    $r = Invoke-Api 'POST' 'Authentication/ChangePassword' @{ currentPassword = $pass.donor; newPassword = $passNew } $donorToken
    $old = Invoke-Api 'POST' 'Authentication/SignIn' @{ email = $mail.donor; password = $pass.donor } ''
    $new = Invoke-Api 'POST' 'Authentication/SignIn' @{ email = $mail.donor; password = $passNew } ''
    Add-Case 'D0-34' 'Change password; then old refused, new accepted' '200 Password Changed Successfully., 401, 200' "$($r.Status) $($r.Message), $($old.Status), $($new.Status)" ($r.Status -eq 200 -and $r.Message -eq 'Password Changed Successfully.' -and $old.Status -eq 401 -and $new.Status -eq 200)

    $stored = Get-SqlValue "SELECT CASE WHEN CAST(PasswordEncrypted AS varbinary(max)) = CAST(N'$passNew' AS varbinary(max)) THEN 1 ELSE 0 END FROM dbo.UserDetails WHERE UserId = $donorId"
    Add-Case 'D0-35' 'The stored password is not the clear text' '0' $stored ($stored -eq '0')
    #endregion

    #region Forgot / reset password
    $neutral = 'If The Email Belongs To An Account, A Password Reset Link Has Been Sent To It.'
    $f1 = Invoke-Api 'POST' 'Authentication/ForgotPassword' @{ email = $mail.nobody } ''
    $f2 = Invoke-Api 'POST' 'Authentication/ForgotPassword' @{ email = $mail.reset } ''
    Add-Case 'D0-36' 'Forgot password: unknown and known e-mail give the same neutral answer, no token in the answer' "200 neutral twice" "$($f1.Status) / $($f2.Status) data=$($null -ne $f2.Data)" ($f1.Status -eq 200 -and $f2.Status -eq 200 -and $f1.Message -eq $neutral -and $f2.Message -eq $neutral -and $null -eq $f2.Data)

    $row = Get-SqlValue "SELECT TOP (1) CONCAT(DATEDIFF(MINUTE, InsertedDateTime, ExpiresAt), '|', LEN(TokenHash), '|', CASE WHEN TokenHash LIKE '%[^0-9a-f]%' THEN 1 ELSE 0 END, '|', CASE WHEN UsedAt IS NULL THEN 0 ELSE 1 END) FROM Access.PasswordResetRequests WHERE UserID = $resetId ORDER BY InsertedDateTime DESC"
    Add-Case 'D0-37' 'The request stores only a 64-character hash, 24-hour expiry' '1440|64|0|0' $row ($row -eq '1440|64|0|0')

    Invoke-Api 'POST' 'Authentication/ForgotPassword' @{ email = $mail.reset } '' | Out-Null
    Invoke-Api 'POST' 'Authentication/ForgotPassword' @{ email = $mail.reset } '' | Out-Null
    $f4 = Invoke-Api 'POST' 'Authentication/ForgotPassword' @{ email = $mail.reset } ''
    $count = Get-SqlValue "SELECT COUNT(*) FROM Access.PasswordResetRequests WHERE UserID = $resetId"
    $usable = Get-SqlValue "SELECT COUNT(*) FROM Access.PasswordResetRequests WHERE UserID = $resetId AND UsedAt IS NULL"
    Add-Case 'D0-38' 'Rate limit: the 4th request in 15 minutes stores nothing; only the latest token is usable' '200 neutral, 3 rows, 1 usable' "$($f4.Status), $count rows, $usable usable" ($f4.Status -eq 200 -and $f4.Message -eq $neutral -and $count -eq '3' -and $usable -eq '1')

    $token = New-Token
    Invoke-Sql "UPDATE Access.PasswordResetRequests SET UsedAt = GETDATE() WHERE UserID = $resetId AND UsedAt IS NULL; INSERT INTO Access.PasswordResetRequests (PasswordResetRequestID, UserID, InsertedDateTime, TokenHash, ExpiresAt) VALUES (CONVERT(varchar(100), NEWID()), $resetId, GETDATE(), '$(Get-Sha256Hex $token)', DATEADD(MINUTE, 1440, GETDATE()));" | Out-Null
    $r = Invoke-Api 'POST' 'Authentication/ResetPassword' @{ token = $token; newPassword = $passReset } ''
    $old = Invoke-Api 'POST' 'Authentication/SignIn' @{ email = $mail.reset; password = $pass.reset } ''
    $new = Invoke-Api 'POST' 'Authentication/SignIn' @{ email = $mail.reset; password = $passReset } ''
    Add-Case 'D0-39' 'Reset with a usable token; old password refused, new accepted' '200 Password Reset Successfully., 401, 200' "$($r.Status) $($r.Message), $($old.Status), $($new.Status)" ($r.Status -eq 200 -and $r.Message -eq 'Password Reset Successfully.' -and $old.Status -eq 401 -and $new.Status -eq 200)

    $r = Invoke-Api 'POST' 'Authentication/ResetPassword' @{ token = $token; newPassword = $passNew } ''
    Add-Case 'D0-40' 'The same token a second time (single use)' '422 This Password Reset Link Is Invalid Or Has Expired.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'This Password Reset Link Is Invalid Or Has Expired.')

    $expiredToken = New-Token
    Invoke-Sql "INSERT INTO Access.PasswordResetRequests (PasswordResetRequestID, UserID, InsertedDateTime, TokenHash, ExpiresAt) VALUES (CONVERT(varchar(100), NEWID()), $resetId, DATEADD(DAY, -2, GETDATE()), '$(Get-Sha256Hex $expiredToken)', DATEADD(DAY, -1, GETDATE()));" | Out-Null
    $r = Invoke-Api 'POST' 'Authentication/ResetPassword' @{ token = $expiredToken; newPassword = $passNew } ''
    Add-Case 'D0-41' 'An expired token' '422' "$($r.Status)" ($r.Status -eq 422)

    $r = Invoke-Api 'POST' 'Authentication/ResetPassword' @{ token = (New-Token); newPassword = 'weakpass' } ''
    Add-Case 'D0-42' 'Reset with a weak password' '400' "$($r.Status)" ($r.Status -eq 400)
    #endregion

    #region Public sign-up
    $r = Invoke-Api 'GET' 'Registration/GetOrganizations' $null ''
    $orgIds = @($r.Data | ForEach-Object { $_.organizationId })
    Add-Case 'D0-43' 'Organisations open for sign-up (anonymous): active licences only' "A and B listed, C not" "$($r.Status) A=$($orgIds -contains $orgA) B=$($orgIds -contains $orgB) C=$($orgIds -contains $orgC)" ($r.Status -eq 200 -and $orgIds -contains $orgA -and $orgIds -contains $orgB -and -not ($orgIds -contains $orgC))

    $c1 = Invoke-Api 'POST' 'Registration/CheckEmail' @{ organizationId = $orgA; email = $mail.signup } ''
    $c2 = Invoke-Api 'POST' 'Registration/CheckEmail' @{ organizationId = $orgA; email = $mail.existing } ''
    $c3 = Invoke-Api 'POST' 'Registration/CheckEmail' @{ organizationId = $orgA; email = $mail.admin } ''
    Add-Case 'D0-44' 'Check e-mail: new, existing, already a member' 'New, Existing, AlreadyMember' "$($c1.Data.status), $($c2.Data.status), $($c3.Data.status)" ($c1.Data.status -eq 'New' -and $c2.Data.status -eq 'Existing' -and $c3.Data.status -eq 'AlreadyMember')

    $r = Invoke-Api 'POST' 'Registration/SignUp' @{ organizationId = $orgA; firstName = 'E2E'; lastName = 'SignUp'; email = $mail.signup; password = $passSignUp; roleId = 2; dmsRoleId = 2 } ''
    $row = Get-SqlValue "SELECT CONCAT(DMSRoleId, '|', IsDMSAccess, '|', IsPublicUserSignUp, '|', OrgId) FROM dbo.UserDetails WHERE Email = '$($mail.signup)'"
    Add-Case 'D0-45' 'Sign-up of a new e-mail; a role in the body is ignored' "201, row 3|1|1|$orgA" "$($r.Status) $($r.Message), row $row" ($r.Status -eq 201 -and $r.Message -eq 'Signed Up Successfully. Please Sign In.' -and $row -eq "3|1|1|$orgA")

    $s = Invoke-Api 'POST' 'Authentication/SignIn' @{ email = $mail.signup; password = $passSignUp } ''
    Add-Case 'D0-46' 'The new donor signs in as Donor' "200 role 3 org $orgA" "$($s.Status) role=$($s.Data.user.roleId) org=$($s.Data.user.organizationId)" ($s.Status -eq 200 -and $s.Data.user.roleId -eq 3 -and $s.Data.user.organizationId -eq $orgA)

    $r = Invoke-Api 'POST' 'Registration/SignUp' @{ organizationId = $orgA; firstName = 'E2E'; lastName = 'Existing'; email = $mail.existing; password = $passNew } ''
    Add-Case 'D0-47' 'Sign-up of an existing account with a wrong password' '422' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'An Account With This Email Exists. Enter Its Password To Join.')

    $r = Invoke-Api 'POST' 'Registration/SignUp' @{ organizationId = $orgA; firstName = 'E2E'; lastName = 'Existing'; email = $mail.existing; password = $pass.existing } ''
    $ref = Get-SqlValue "SELECT CONCAT(COUNT(*), '|', MAX(r.DMSRoleId)) FROM Donor.Ref_DonorDetails AS r INNER JOIN dbo.UserDetails AS u ON u.UserId = r.DonorId WHERE u.Email = '$($mail.existing)' AND r.OrgId = $orgA"
    Add-Case 'D0-48' 'Sign-up of an existing account with its password: joins as Donor' '200, one membership row with role 3' "$($r.Status) $($r.Message), $ref" ($r.Status -eq 200 -and $r.Message -eq 'You Have Joined The Organization. Please Sign In.' -and $ref -eq '1|3')

    $r = Invoke-Api 'POST' 'Registration/SignUp' @{ organizationId = $orgA; firstName = 'E2E'; lastName = 'Existing'; email = $mail.existing; password = $pass.existing } ''
    Add-Case 'D0-49' 'Sign-up again: already a member' '409' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'You Are Already A Member Of This Organization.')

    $r = Invoke-Api 'POST' 'Registration/SignUp' @{ organizationId = $orgC; firstName = 'E2E'; lastName = 'Closed'; email = "$tag.closed$domain"; password = $passSignUp } ''
    Add-Case 'D0-50' 'Sign-up to an organisation with an expired licence' '422' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'This Organization Is Not Open For Sign Up.')

    $r = Invoke-Api 'POST' 'Registration/SignUp' @{ organizationId = $orgA; firstName = 'E2E'; lastName = 'Weak'; email = "$tag.weak$domain"; password = 'weakpass' } ''
    Add-Case 'D0-51' 'Sign-up with a weak password' '400' "$($r.Status)" ($r.Status -eq 400)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DELETE p FROM Access.PasswordResetRequests AS p INNER JOIN dbo.UserDetails AS u ON u.UserId = p.UserID WHERE u.Email LIKE '$tag.%$domain';
DELETE r FROM Donor.Ref_DonorDetails AS r INNER JOIN dbo.UserDetails AS u ON u.UserId = r.DonorId WHERE u.Email LIKE '$tag.%$domain';
DELETE r FROM Donor.Ref_DonorDetails AS r INNER JOIN dbo.Organizations AS o ON o.OrganizationId = r.OrgId WHERE o.OrganizationName LIKE 'E2E Org _ $tag';
DELETE FROM dbo.UserDetails WHERE Email LIKE '$tag.%$domain';
DELETE FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org _ $tag';
SELECT CAST((SELECT COUNT(*) FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org _ $tag') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE '$tag.%$domain') AS varchar(12));
"@
    $left = Get-SqlValue $cleanup
    Add-Case 'D0-52' 'Cleanup: the test organisations, accounts, memberships and reset rows are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
