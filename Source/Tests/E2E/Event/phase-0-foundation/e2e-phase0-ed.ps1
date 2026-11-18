# Sign-in checks of the Event API against the legacy database optionccom_ed (script 104_Event_Authentication_LegacyED.sql).
# Usage (the Event API must be running; Visual Studio's https profile: https://localhost:5085, dotnet run --launch-profile http: http://localhost:5085):
#   powershell -File e2e-phase0-ed.ps1 [-BaseUrl https://localhost:5085]
# Database access: ConnectionStrings:ConnString from the environment or the Event API user-secrets (SQL login, Get-EventConnectionString.ps1; no longer in appsettings.Development.json). Nothing secret is printed.
# Creates two fictional organisations (one with a current EMS licence, one expired) and fictional accounts (e-mail ending
# @e2e.catholicconnect.local, random passwords), runs the cases, and deletes everything it created in the finally block. The UserDetails
# triggers (AFTER UPDATE of Email, names, Password, OrgId, IsDeleted) are not fired: rows are only inserted and deleted, and the password
# change writes PasswordEncrypted and ModifiedDate only.
param([string]$BaseUrl = 'https://localhost:5085')

$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$settings = Get-Content (Join-Path $repo 'Source\Backend\src\Services\Event\CatholicConnect.Event.API\appsettings.Development.json') -Raw | ConvertFrom-Json
. (Join-Path $PSScriptRoot '..\Get-EventConnectionString.ps1')
$parts = @{}
foreach ($pair in (Get-EventConnectionString $repo).Split(';')) { if ($pair -match '^\s*([^=]+)=(.*)$') { $parts[$Matches[1].Trim().ToLower()] = $Matches[2].Trim() } }
$Server = $parts['server']; $Database = $parts['database']; $SqlUser = $parts['user id']; $env:SQLCMDPASSWORD = $parts['password']

function Invoke-Sql([string]$query)
{
    $output = & sqlcmd -S $Server -U $SqlUser -d $Database -C -I -b -W -h -1 -s '|' -Q "SET NOCOUNT ON; $query"
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $output" }
    return $output
}

$results = New-Object System.Collections.Generic.List[object]
function Add-Case([string]$id, [string]$case, [string]$expected, [string]$actual, [bool]$pass)
{
    $results.Add([pscustomobject]@{ Id = $id; Status = $(if ($pass) { 'Pass' } else { 'Fail' }); Case = $case; Expected = $expected; Actual = $actual })
}

function Invoke-Api([string]$method, [string]$action, $body, [string]$token)
{
    $headers = @{}
    if ($token) { $headers['Authorization'] = "Bearer $token" }
    $arguments = @{ Uri = "$BaseUrl/api/v1/Authentication/$action"; Method = $method; Headers = $headers; UseBasicParsing = $true; TimeoutSec = 60 }
    if ($null -ne $body) { $arguments['Body'] = ($body | ConvertTo-Json -Compress); $arguments['ContentType'] = 'application/json' }
    try
    {
        $response = Invoke-WebRequest @arguments
        $raw = $response.Content; $status = [int]$response.StatusCode
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        $status = [int]$failure.StatusCode
        $raw = (New-Object System.IO.StreamReader($failure.GetResponseStream())).ReadToEnd()
    }
    $parsed = $null
    if ($raw) { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = $status; Raw = $raw; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }) }
}

function New-Password { return "E2e!$(-join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) }))$(Get-Random -Minimum 100 -Maximum 999)Aa" }

function Get-Claims([string]$token)
{
    $payload = $token.Split('.')[1].Replace('-', '+').Replace('_', '/')
    while ($payload.Length % 4) { $payload += '=' }
    return [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($payload)) | ConvertFrom-Json
}

$tag = "e2e$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passMgr = New-Password; $passOther = New-Password; $passNew = New-Password
$mail = @{ mgr = "$tag.mgr$domain"; plain = "$tag.plain$domain"; expired = "$tag.expired$domain"; ref = "$tag.ref$domain" }

try
{
    $setup = @"
DECLARE @pm varbinary(512), @po varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passMgr', @PasswordEncrypted = @pm OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passOther', @PasswordEncrypted = @po OUTPUT;
INSERT INTO dbo.Organizations (OrganizationName, IsEMSAccess, IsDMSAccess, DMSStartDate, DMSEndDate) VALUES ('E2E Org $tag A', 1, 0, DATEADD(day, -1, CAST(GETDATE() AS date)), DATEADD(day, 30, CAST(GETDATE() AS date)));
DECLARE @A int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Organizations (OrganizationName, IsEMSAccess, IsDMSAccess, DMSStartDate, DMSEndDate) VALUES ('E2E Org $tag B', 1, 0, DATEADD(day, -60, CAST(GETDATE() AS date)), DATEADD(day, -10, CAST(GETDATE() AS date)));
DECLARE @B int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, CreatedDate, CreatedBy, IsEMSAccess, EMSRoleId, IsDeleted) VALUES
 (@A, 0, 'E2E', 'Manager', '$($mail.mgr)',     @pm, GETDATE(), 0, 1, 2, 0),
 (@A, 0, 'E2E', 'Plain',   '$($mail.plain)',   @po, GETDATE(), 0, 0, 0, 0),
 (@B, 0, 'E2E', 'Expired', '$($mail.expired)', @po, GETDATE(), 0, 1, 2, 0),
 (@B, 0, 'E2E', 'Ref',     '$($mail.ref)',     @po, GETDATE(), 0, 1, 2, 0);
INSERT INTO dbo.Ref_EventManagerDetails (UserId, OrgId, IsEMSAccess, EMSRoleId) SELECT UserId, @A, 1, 2 FROM dbo.UserDetails WHERE Email = '$($mail.ref)';
SELECT CAST(@A AS varchar(12)) + '|' + CAST(@B AS varchar(12)) + '|' + CAST((SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.mgr)') AS varchar(12));
"@
    $ids = (Invoke-Sql $setup | Select-Object -Last 1).Split('|')
    $orgA = [int]$ids[0]; $orgB = [int]$ids[1]; $mgrId = [int]$ids[2]

    $r = Invoke-Api 'POST' 'SignIn' @{ email = "$tag.nobody$domain"; password = $passMgr } ''
    Add-Case 'ED-01' 'Unknown e-mail' '401 Invalid Email Or Password.' "$($r.Status) $($r.Message)" ($r.Status -eq 401 -and $r.Message -eq 'Invalid Email Or Password.')

    $r = Invoke-Api 'POST' 'SignIn' @{ email = $mail.mgr; password = "$passMgr-x" } ''
    Add-Case 'ED-02' 'Wrong password (same answer)' '401 Invalid Email Or Password.' "$($r.Status) $($r.Message)" ($r.Status -eq 401 -and $r.Message -eq 'Invalid Email Or Password.')

    $r = Invoke-Api 'POST' 'SignIn' @{ email = $mail.mgr; password = $passMgr } ''
    $token = $r.Data.token
    $pages = @($r.Data.menu | Where-Object { $_.routePath }).Count
    $headers = @($r.Data.menu | Where-Object { -not $_.routePath }).Count
    Add-Case 'ED-03' 'Organiser, right password' "200 Signed In Successfully., org $orgA, role 2, 32 pages, 8 headers" "$($r.Status) $($r.Message), org $($r.Data.user.parishId) ($($r.Data.user.parishName)), role $($r.Data.user.roleId) $($r.Data.user.roleName), $pages pages, $headers headers" ($r.Status -eq 200 -and $token -and $r.Data.user.parishId -eq $orgA -and $r.Data.user.roleId -eq 2 -and $pages -eq 32 -and $headers -eq 8)
    Add-Case 'ED-04' 'No password in the answer' 'no "password"' "contains=$($r.Raw -match '(?i)password')" (-not ($r.Raw -match '(?i)password'))

    $claims = Get-Claims $token
    Add-Case 'ED-05' 'Token claims' "ParishId $orgA, RoleId 2, UserId $mgrId" "ParishId $($claims.ParishId), RoleId $($claims.RoleId), UserId $($claims.UserId)" ("$($claims.ParishId)" -eq "$orgA" -and "$($claims.RoleId)" -eq '2' -and "$($claims.UserId)" -eq "$mgrId")

    $r = Invoke-Api 'GET' 'GetSession' $null $token
    Add-Case 'ED-06' 'GetSession with the token' "200, org $orgA" "$($r.Status) org $($r.Data.user.parishId)" ($r.Status -eq 200 -and $r.Data.user.parishId -eq $orgA)

    $r = Invoke-Api 'GET' 'GetSession' $null ''
    Add-Case 'ED-07' 'GetSession without a token' '401' "$($r.Status)" ($r.Status -eq 401)

    $r = Invoke-Api 'POST' 'SignIn' @{ email = $mail.plain; password = $passOther } ''
    Add-Case 'ED-08' 'Account without EMS access' '401 Invalid Email Or Password.' "$($r.Status) $($r.Message)" ($r.Status -eq 401 -and $r.Message -eq 'Invalid Email Or Password.')

    $r = Invoke-Api 'POST' 'SignIn' @{ email = $mail.expired; password = $passOther } ''
    Add-Case 'ED-09' 'Organiser whose licence expired' '403 Your Account Is Disabled. Contact Your Administrator.' "$($r.Status) $($r.Message)" ($r.Status -eq 403 -and $r.Message -eq 'Your Account Is Disabled. Contact Your Administrator.')

    $r = Invoke-Api 'POST' 'SignIn' @{ email = $mail.ref; password = $passOther } ''
    Add-Case 'ED-10' 'Organiser through Ref_EventManagerDetails (home licence expired)' "200, org $orgA" "$($r.Status) org $($r.Data.user.parishId)" ($r.Status -eq 200 -and $r.Data.user.parishId -eq $orgA)

    $r = Invoke-Api 'POST' 'SwitchRole' @{ roleId = 2 } $token
    Add-Case 'ED-11' 'Switch to the held role 2' '200 Role Changed Successfully.' "$($r.Status) $($r.Message)" ($r.Status -eq 200 -and $r.Message -eq 'Role Changed Successfully.')

    $r = Invoke-Api 'POST' 'SwitchRole' @{ roleId = 1 } $token
    Add-Case 'ED-12' 'Switch to a role not held' '403 You Do Not Hold This Role.' "$($r.Status) $($r.Message)" ($r.Status -eq 403 -and $r.Message -eq 'You Do Not Hold This Role.')

    $r = Invoke-Api 'POST' 'ChangePassword' @{ currentPassword = "$passMgr-x"; newPassword = $passNew; confirmPassword = $passNew } $token
    Add-Case 'ED-13' 'Change password, wrong current' '422 The Current Password Is Incorrect.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The Current Password Is Incorrect.')

    $r = Invoke-Api 'POST' 'ChangePassword' @{ currentPassword = $passMgr; newPassword = $passNew; confirmPassword = $passNew } $token
    Add-Case 'ED-14' 'Change password' '200 Password Changed Successfully.' "$($r.Status) $($r.Message)" ($r.Status -eq 200 -and $r.Message -eq 'Password Changed Successfully.')

    $old = Invoke-Api 'POST' 'SignIn' @{ email = $mail.mgr; password = $passMgr } ''
    $new = Invoke-Api 'POST' 'SignIn' @{ email = $mail.mgr; password = $passNew } ''
    Add-Case 'ED-15' 'After the change: old refused, new accepted' '401 then 200' "$($old.Status) then $($new.Status)" ($old.Status -eq 401 -and $new.Status -eq 200)

    function Get-Access([int]$org, [int]$role, [int]$feature) { return (Invoke-Sql "EXEC Event.usp_ModuleRight_GetAccess @ParishId = $org, @UserId = $mgrId, @RoleId = $role, @FeatureId = $feature" | Select-Object -Last 1).Trim() }
    $a1 = Get-Access $orgA 2 3; $a2 = Get-Access $orgB 2 3; $a3 = Get-Access $orgA 1 3; $a4 = Get-Access $orgA 2 31
    Add-Case 'ED-16' 'Access: own org / other org / other role / section header' '1 / 0 / 0 / 0' "$a1 / $a2 / $a3 / $a4" ($a1 -eq '1' -and $a2 -eq '0' -and $a3 -eq '0' -and $a4 -eq '0')
}
finally
{
    $cleanup = @"
DELETE r FROM dbo.Ref_EventManagerDetails AS r INNER JOIN dbo.UserDetails AS u ON u.UserId = r.UserId WHERE u.Email LIKE '$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE '$tag.%$domain';
DELETE FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org $tag %';
SELECT CAST((SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE '$tag.%$domain') + (SELECT COUNT(*) FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org $tag %') AS varchar(12));
"@
    $left = (Invoke-Sql $cleanup | Select-Object -Last 1).Trim()
    Add-Case 'ED-17' 'Cleanup' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
