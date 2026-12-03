# End-to-end checks of Event phase 0 (sign-in, session, role switch, password change, rights) against a running Event API and the
# database it uses. Usage (the API must be running; direct: http://localhost:5085, through the gateway: http://localhost:5080/event):
#   powershell -File e2e-phase0.ps1 [-BaseUrl http://localhost:5085]
# Database access: when the environment variables E2E_SQL_SERVER and E2E_SQL_DATABASE are set the script uses them with Windows
# authentication (a local database); otherwise the connection string is read from the user-secrets of the Event API project
# (ConnectionStrings:ConnString). Nothing secret is printed or written. The script creates a fictional parish and fictional accounts (e-mail ending @e2e.catholicconnect.local, random passwords
# generated here) and removes everything it created in the finally block.
param([string]$BaseUrl = 'http://localhost:5085')

$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$project = Join-Path $repo 'Source\Backend\src\Services\Event\CatholicConnect.Event.API'

#region Database access
$integrated = [bool]($env:E2E_SQL_SERVER -and $env:E2E_SQL_DATABASE)
if ($integrated)
{
    $server = $env:E2E_SQL_SERVER; $database = $env:E2E_SQL_DATABASE
}
else
{
    $line = (dotnet user-secrets list --project $project) | Where-Object { $_ -like 'ConnectionStrings:ConnString*' } | Select-Object -First 1
    if (-not $line) { throw 'ConnectionStrings:ConnString is not in the user-secrets of the Event API project and E2E_SQL_SERVER / E2E_SQL_DATABASE are not set.' }
    $parts = @{}
    foreach ($pair in $line.Substring($line.IndexOf('=') + 1).Trim().Split(';')) { if ($pair -match '^\s*([^=]+)=(.*)$') { $parts[$Matches[1].Trim().ToLower()] = $Matches[2].Trim() } }
    $server = $parts['server']; if (-not $server) { $server = $parts['data source'] }
    $database = $parts['database']; if (-not $database) { $database = $parts['initial catalog'] }
    $user = $parts['user id']; if (-not $user) { $user = $parts['uid'] }
    $env:SQLCMDPASSWORD = $parts['password']; if (-not $env:SQLCMDPASSWORD) { $env:SQLCMDPASSWORD = $parts['pwd'] }
}

function Invoke-Sql([string]$query)
{
    if ($integrated) { $output = & sqlcmd -S $server -E -d $database -C -I -b -W -h -1 -s '|' -Q "SET NOCOUNT ON; $query" }
    else { $output = & sqlcmd -S $server -U $user -d $database -C -I -b -W -h -1 -s '|' -Q "SET NOCOUNT ON; $query" }
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $output" }
    return $output
}
#endregion

#region Helpers
$results = New-Object System.Collections.Generic.List[object]
function Add-Case([string]$id, [string]$case, [string]$expected, [string]$actual, [bool]$pass)
{
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Expected = $expected; Actual = $actual; Status = $(if ($pass) { 'Pass' } else { 'Fail' }) })
}

function Invoke-Api([string]$method, [string]$action, $body, [string]$token)
{
    $headers = @{}
    if ($token) { $headers['Authorization'] = "Bearer $token" }
    $arguments = @{ Uri = "$BaseUrl/api/v1/Authentication/$action"; Method = $method; Headers = $headers; UseBasicParsing = $true }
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
    if (-not $token) { return [pscustomobject]@{ ParishId = ''; DioceseId = ''; RoleId = '' } }
    $payload = $token.Split('.')[1].Replace('-', '+').Replace('_', '/')
    while ($payload.Length % 4) { $payload += '=' }
    return [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($payload)) | ConvertFrom-Json
}
#endregion

$tag = "e2e$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passStaff = New-Password; $passNew = New-Password
$mail = @{ admin = "$tag.admin$domain"; staff = "$tag.staff$domain"; noflag = "$tag.noflag$domain"; disabled = "$tag.disabled$domain"; locked = "$tag.locked$domain"; member = "$tag.member$domain" }

try
{
    #region Setup
    $setup = @"
DECLARE @DioceseId int = (SELECT TOP (1) Id FROM dbo.Diocese WHERE IsDeleted = 0 ORDER BY Id);
IF @DioceseId IS NULL
BEGIN
    INSERT INTO dbo.Diocese (Name) VALUES (N'E2E Diocese ');
    SET @DioceseId = CAST(SCOPE_IDENTITY() AS int);
END
DECLARE @CountryId int = (SELECT TOP (1) Id FROM dbo.Country ORDER BY Id);
IF @CountryId IS NULL THROW 50000, 'A country is needed.', 1;
DECLARE @pa varbinary(512), @ps varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pa OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passStaff', @PasswordEncrypted = @ps OUTPUT;
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag', N'E2E Parish $tag', N'Saint Test', '2000-01-01', '2000-01-01', N'1 Test Street', N'Testville', N'00000', @CountryId, N'0000000000', N'$tag.parish$domain');
DECLARE @ParishId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasEventPortalAccess) VALUES
 (@DioceseId, @ParishId, N'$($mail.admin)',    @pa, N'E2E', N'Admin',    1,  1, 0, 0, 0),
 (@DioceseId, @ParishId, N'$($mail.staff)',    @ps, N'E2E', N'Staff',    7,  1, 0, 0, 1),
 (@DioceseId, @ParishId, N'$($mail.noflag)',   @ps, N'E2E', N'NoFlag',   7,  1, 0, 0, 0),
 (@DioceseId, @ParishId, N'$($mail.disabled)', @ps, N'E2E', N'Disabled', 7,  0, 0, 0, 1),
 (@DioceseId, @ParishId, N'$($mail.locked)',   @ps, N'E2E', N'Locked',   7,  1, 1, 0, 1),
 (@DioceseId, @ParishId, N'$($mail.member)',   @ps, N'E2E', N'Member',   10, 1, 0, 0, 1);
UPDATE dbo.Parish SET AdminUserId = (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.admin)') WHERE Id = @ParishId;
INSERT INTO dbo.UserRole (UserId, RoleId) SELECT Id, 12 FROM dbo.UserDetails WHERE Email = N'$($mail.staff)';
SELECT CAST(@ParishId AS varchar(12)) + '|' + CAST(@DioceseId AS varchar(12)) + '|' + CAST((SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.staff)') AS varchar(12)) + '|' + CAST((SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.member)') AS varchar(12));
"@
    $ids = (Invoke-Sql $setup | Select-Object -Last 1).Split('|')
    $parishId = [int]$ids[0]; $dioceseId = [int]$ids[1]; $staffId = [int]$ids[2]; $memberId = [int]$ids[3]
    #endregion

    #region Sign-in and session
    $r = Invoke-Api 'GET' 'GetSession' $null ''
    Add-Case 'E0-01' 'GetSession without a token' '401' "$($r.Status)" ($r.Status -eq 401)

    $r = Invoke-Api 'POST' 'SignIn' @{ email = "$tag.nobody$domain"; password = $passAdmin } ''
    Add-Case 'E0-02' 'Sign-in, unknown e-mail' '401 Invalid email or password.' "$($r.Status) $($r.Message)" ($r.Status -eq 401 -and $r.Message -eq 'Invalid email or password.')

    $r = Invoke-Api 'POST' 'SignIn' @{ email = $mail.admin; password = "$passAdmin-x" } ''
    Add-Case 'E0-03' 'Sign-in, wrong password (same answer as unknown e-mail)' '401 Invalid email or password.' "$($r.Status) $($r.Message)" ($r.Status -eq 401 -and $r.Message -eq 'Invalid email or password.')

    $r = Invoke-Api 'POST' 'SignIn' @{ email = 'not-an-email'; password = '' } ''
    Add-Case 'E0-04' 'Sign-in, invalid body' '400 with field errors' "$($r.Status) errors=$(@($r.Body.errors).Count)" ($r.Status -eq 400 -and @($r.Body.errors).Count -ge 2)

    $r = Invoke-Api 'POST' 'SignIn' @{ email = $mail.admin; password = $passAdmin } ''
    $adminToken = $r.Data.token
    $routes = @($r.Data.menu | Where-Object { $_.routePath } | ForEach-Object { $_.routePath })
    Add-Case 'E0-05' 'Sign-in, parish administrator (no portal flag, AdminUserId)' '200, token, parish, role 1, menu with /events and 32 pages' "$($r.Status) $($r.Message) parish=$($r.Data.user.parishId) role=$($r.Data.user.roleId) pages=$($routes.Count)" ($r.Status -eq 200 -and $adminToken -and $r.Data.user.parishId -eq $parishId -and $r.Data.user.roleId -eq 1 -and $routes -contains '/events' -and $routes.Count -eq 32 -and $r.Message -eq 'Signed in successfully.')
    Add-Case 'E0-06' 'Sign-in answer carries no password' 'no "password" in the body' "contains=$($r.Raw -match '(?i)password')" (-not ($r.Raw -match '(?i)password'))
    Add-Case 'E0-07' 'Menu has section headers and no feature of another service' '8 headers, no /families, no /giving' "headers=$(@($r.Data.menu | Where-Object { -not $_.routePath }).Count) families=$($routes -contains '/families') giving=$($routes -contains '/giving')" (@($r.Data.menu | Where-Object { -not $_.routePath }).Count -eq 8 -and -not ($routes -contains '/families') -and -not ($routes -contains '/giving'))

    $claims = Get-Claims $adminToken
    Add-Case 'E0-08' 'Token claims' "ParishId $parishId, DioceseId $dioceseId, RoleId 1" "ParishId $($claims.ParishId), DioceseId $($claims.DioceseId), RoleId $($claims.RoleId)" ("$($claims.ParishId)" -eq "$parishId" -and "$($claims.DioceseId)" -eq "$dioceseId" -and "$($claims.RoleId)" -eq '1')

    $r = Invoke-Api 'GET' 'GetSession' $null $adminToken
    Add-Case 'E0-09' 'GetSession with the token' '200, same parish' "$($r.Status) parish=$($r.Data.user.parishId) roles=$(@($r.Data.roles).Count)" ($r.Status -eq 200 -and $r.Data.user.parishId -eq $parishId)

    $r = Invoke-Api 'POST' 'SignIn' @{ email = $mail.staff; password = $passStaff } ''
    $staffToken = $r.Data.token
    Add-Case 'E0-10' 'Sign-in, staff with the portal flag' '200, role 7, two roles' "$($r.Status) role=$($r.Data.user.roleId) roles=$(@($r.Data.roles).Count)" ($r.Status -eq 200 -and $r.Data.user.roleId -eq 7 -and @($r.Data.roles).Count -eq 2)

    $r = Invoke-Api 'POST' 'SignIn' @{ email = $mail.noflag; password = $passStaff } ''
    Add-Case 'E0-11' 'Sign-in, account without the portal flag' '401 Invalid email or password.' "$($r.Status) $($r.Message)" ($r.Status -eq 401 -and $r.Message -eq 'Invalid email or password.')

    $r = Invoke-Api 'POST' 'SignIn' @{ email = $mail.disabled; password = $passStaff } ''
    Add-Case 'E0-12' 'Sign-in, disabled account, right password' '403 Your account is disabled. Contact your administrator.' "$($r.Status) $($r.Message)" ($r.Status -eq 403 -and $r.Message -eq 'Your account is disabled. Contact your administrator.')

    $r = Invoke-Api 'POST' 'SignIn' @{ email = $mail.locked; password = $passStaff } ''
    Add-Case 'E0-13' 'Sign-in, locked account, right password' '403 Your account is locked. Contact your administrator.' "$($r.Status) $($r.Message)" ($r.Status -eq 403 -and $r.Message -eq 'Your account is locked. Contact your administrator.')

    $r = Invoke-Api 'POST' 'SignIn' @{ email = $mail.member; password = $passStaff } ''
    $memberRoutes = @($r.Data.menu | Where-Object { $_.routePath })
    Add-Case 'E0-14' 'Sign-in, member role (no default right)' '200, no page in the menu' "$($r.Status) pages=$($memberRoutes.Count)" ($r.Status -eq 200 -and $memberRoutes.Count -eq 0)

    $dioceseMail = (Invoke-Sql "SELECT TOP (1) Email FROM dbo.UserDetails WHERE ParishId IS NULL AND IsDeleted = 0 AND HasDiocesePortalAccess = 1 ORDER BY Id" | Select-Object -Last 1)
    if ($dioceseMail)
    {
        $r = Invoke-Api 'POST' 'SignIn' @{ email = $dioceseMail.Trim(); password = $passAdmin } ''
        Add-Case 'E0-15' 'Sign-in, a diocese account (no parish)' '401 Invalid email or password.' "$($r.Status) $($r.Message)" ($r.Status -eq 401 -and $r.Message -eq 'Invalid email or password.')
    }
    #endregion

    #region Role switch
    $r = Invoke-Api 'POST' 'SwitchRole' @{ roleId = 12 } $staffToken
    $switchedToken = $r.Data.token
    $events = $r.Data.menu | Where-Object { $_.routePath -eq '/events' }
    Add-Case 'E0-16' 'Switch to a held role (12)' '200, role 12, new token with RoleId 12, Events Read/Write' "$($r.Status) $($r.Message) role=$($r.Data.user.roleId) claim=$(if ($switchedToken) { (Get-Claims $switchedToken).RoleId }) events=$($events.accessRight)" ($r.Status -eq 200 -and $r.Data.user.roleId -eq 12 -and $switchedToken -and "$((Get-Claims $switchedToken).RoleId)" -eq '12' -and $events.accessRight -eq 1 -and $r.Message -eq 'Role changed successfully.')

    $r = Invoke-Api 'POST' 'SwitchRole' @{ roleId = 1 } $staffToken
    Add-Case 'E0-17' 'Switch to a role not held (1 Admin)' '403 You do not hold this role.' "$($r.Status) $($r.Message)" ($r.Status -eq 403 -and $r.Message -eq 'You do not hold this role.')

    $r = Invoke-Api 'POST' 'SwitchRole' @{ roleId = 0 } $staffToken
    Add-Case 'E0-18' 'Switch role, invalid body' '400' "$($r.Status)" ($r.Status -eq 400)

    $r = Invoke-Api 'POST' 'SwitchRole' @{ roleId = 12 } ''
    Add-Case 'E0-19' 'Switch role without a token' '401' "$($r.Status)" ($r.Status -eq 401)
    #endregion

    #region Password change
    $r = Invoke-Api 'POST' 'ChangePassword' @{ currentPassword = "$passStaff-x"; newPassword = $passNew; confirmPassword = $passNew } $staffToken
    Add-Case 'E0-20' 'Change password, wrong current password' '422 The current password is incorrect.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The current password is incorrect.')

    $r = Invoke-Api 'POST' 'ChangePassword' @{ currentPassword = $passStaff; newPassword = 'weakpass'; confirmPassword = 'weakpass' } $staffToken
    Add-Case 'E0-21' 'Change password, weak new password' '400' "$($r.Status)" ($r.Status -eq 400)

    $r = Invoke-Api 'POST' 'ChangePassword' @{ currentPassword = $passStaff; newPassword = $passNew; confirmPassword = "$passNew-x" } $staffToken
    Add-Case 'E0-22' 'Change password, confirmation differs' '400' "$($r.Status)" ($r.Status -eq 400)

    $r = Invoke-Api 'POST' 'ChangePassword' @{ currentPassword = $passStaff; newPassword = $passNew; confirmPassword = $passNew } ''
    Add-Case 'E0-23' 'Change password without a token' '401' "$($r.Status)" ($r.Status -eq 401)

    $r = Invoke-Api 'POST' 'ChangePassword' @{ currentPassword = $passStaff; newPassword = $passNew; confirmPassword = $passNew } $staffToken
    Add-Case 'E0-24' 'Change password' '200 Password changed successfully.' "$($r.Status) $($r.Message)" ($r.Status -eq 200 -and $r.Message -eq 'Password changed successfully.')

    $old = Invoke-Api 'POST' 'SignIn' @{ email = $mail.staff; password = $passStaff } ''
    $new = Invoke-Api 'POST' 'SignIn' @{ email = $mail.staff; password = $passNew } ''
    Add-Case 'E0-25' 'After the change: old password refused, new accepted' '401 then 200' "$($old.Status) then $($new.Status)" ($old.Status -eq 401 -and $new.Status -eq 200)

    $stored = (Invoke-Sql "SELECT CASE WHEN CAST(PasswordEncrypted AS varbinary(max)) = CAST(N'$passNew' AS varbinary(max)) THEN 1 ELSE 0 END FROM dbo.UserDetails WHERE Id = $staffId" | Select-Object -Last 1).Trim()
    Add-Case 'E0-26' 'The stored password is not the clear text' '0' $stored ($stored -eq '0')
    #endregion

    #region Rights in the database (Event.usp_ModuleRight_GetAccess and the menu)
    function Get-Access([int]$parish, [int]$userId, [int]$role, [int]$feature)
    {
        return (Invoke-Sql "EXEC Event.usp_ModuleRight_GetAccess @ParishId = $parish, @UserId = $userId, @RoleId = $role, @FeatureId = $feature" | Select-Object -Last 1).Trim()
    }

    $a = Get-Access $parishId $staffId 7 3
    Add-Case 'E0-27' 'Access: Staff on Events (default right)' '1' $a ($a -eq '1')
    $a = Get-Access $parishId $staffId 12 3
    Add-Case 'E0-28' 'Access: Assistant Pastor on Events (default right)' '1' $a ($a -eq '1')
    $a = Get-Access $parishId $memberId 10 3
    Add-Case 'E0-29' 'Access: Member on Events (no default)' '0' $a ($a -eq '0')
    $a = Get-Access $parishId $staffId 1 3
    Add-Case 'E0-30' 'Access: a role the user does not hold' '0' $a ($a -eq '0')
    $a = Get-Access ($parishId + 100000) $staffId 7 3
    Add-Case 'E0-31' 'Access: another parish id' '0' $a ($a -eq '0')

    Invoke-Sql "INSERT INTO Event.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES ($parishId, 7, 3, 0), ($parishId, 10, 8, 2);" | Out-Null
    $a = Get-Access $parishId $staffId 7 3
    Add-Case 'E0-32' 'Access: the parish row (Deny) wins over the default' '0' $a ($a -eq '0')
    $a = Get-Access $parishId $memberId 10 8
    Add-Case 'E0-33' 'Access: a parish row grants what the default does not (Read Only)' '2' $a ($a -eq '2')
    $r = Invoke-Api 'GET' 'GetSession' $null $new.Data.token
    $staffRoutes = @($r.Data.menu | Where-Object { $_.routePath } | ForEach-Object { $_.routePath })
    Add-Case 'E0-34' 'Menu follows the parish row at once (fresh from the database)' 'no /events, still /speakers' "events=$($staffRoutes -contains '/events') speakers=$($staffRoutes -contains '/speakers')" (-not ($staffRoutes -contains '/events') -and ($staffRoutes -contains '/speakers'))

    Invoke-Sql "UPDATE dbo.UserDetails SET IsActive = 0 WHERE Id = $staffId;" | Out-Null
    $a = Get-Access $parishId $staffId 7 8
    $r = Invoke-Api 'GET' 'GetSession' $null $new.Data.token
    Add-Case 'E0-35' 'A disabled account loses access with a still valid token' 'access 0, GetSession 401' "access $a, GetSession $($r.Status)" ($a -eq '0' -and $r.Status -eq 401)
    Invoke-Sql "UPDATE dbo.UserDetails SET IsActive = 1 WHERE Id = $staffId;" | Out-Null

    Invoke-Sql "UPDATE dbo.Parish SET IsDeleted = 1 WHERE Id = $parishId;" | Out-Null
    $r = Invoke-Api 'POST' 'SignIn' @{ email = $mail.admin; password = $passAdmin } ''
    $s = Invoke-Api 'GET' 'GetSession' $null $adminToken
    Add-Case 'E0-36' 'A deleted parish: sign-in and session refused' '401 and 401' "$($r.Status) and $($s.Status)" ($r.Status -eq 401 -and $s.Status -eq 401)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DELETE mr FROM Event.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.Code = N'$tag';
UPDATE dbo.Parish SET AdminUserId = NULL WHERE Code = N'$tag';
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Parish WHERE Code = N'$tag';
DELETE FROM dbo.Diocese WHERE Name = N'E2E Diocese $tag';
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Name = N'E2E Diocese $tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain') AS varchar(12));
"@
    $left = (Invoke-Sql $cleanup | Select-Object -Last 1).Trim()
    Add-Case 'E0-37' 'Cleanup: the test parish and accounts are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }



