# End-to-end checks of phase 0 (Acutis sign-in, session, password change, account states) against a RUNNING ParishAcutis API and the
# development database. Read .claude/phases/ParishAcutis/phase-0-foundation/TEST.md for the case list.
#
# Prerequisites: the API is running (dotnet run --project Source/Backend/src/Services/ParishAcutis/CatholicConnect.ParishAcutis.API --launch-profile http),
# scripts 019 to 021, 050 and 051 are applied. No account or password of the system is needed: the script creates its own temporary fictional accounts
# (random password made in the script, stored through dbo.usp_Password_Encrypt as PasswordEncrypted, script 050) in ParishAcutis.UserDetails (script 051),
# including a temporary Acutis Admin (role 1) used for the sign-in, session and password-change cases.
# Secrets are never written in this file: the database comes from the environment of the shell that runs it.
#   $env:SQLCMDSERVER, $env:SQLCMDDBNAME, and for a SQL login $env:SQLCMDUSER, $env:SQLCMDPASSWORD   the development database (used to create and remove temporary accounts)
# Optional: $env:ACUTIS_API_BASE (default http://localhost:5081/api/v1)
#
# The script creates temporary fictional accounts (e-mail ending @e2e.catholicconnect.local) and removes them at the end, whatever the result.
# The account of the former case "no Acutis portal flag" (API-12) is now an account that exists only in dbo.UserDetails (a Diocese or Parish portal account): the Acutis
# sign-in reads ParishAcutis.UserDetails only (script 051), so it must answer 401.
# Result: one line per case (PASS / FAIL) and a count; the exit code is the number of failures.

$ErrorActionPreference = 'Stop'
$base = if ($env:ACUTIS_API_BASE) { $env:ACUTIS_API_BASE } else { 'http://localhost:5081/api/v1' }
$results = New-Object System.Collections.Generic.List[object]

function Call([string]$Method, [string]$Path, $Body = $null, [string]$Token = $null) {
    $headers = @{}
    if ($Token) { $headers['Authorization'] = "Bearer $Token" }
    $args2 = @{ Uri = "$base/$Path"; Method = $Method; Headers = $headers; UseBasicParsing = $true; ContentType = 'application/json' }
    if ($null -ne $Body) { $args2['Body'] = ($Body | ConvertTo-Json -Compress) }
    try {
        $r = Invoke-WebRequest @args2
        return @{ Status = [int]$r.StatusCode; Raw = $r.Content; Json = ($r.Content | ConvertFrom-Json) }
    }
    catch {
        $resp = $_.Exception.Response
        if ($null -eq $resp) { throw }
        $reader = New-Object System.IO.StreamReader($resp.GetResponseStream())
        $raw = $reader.ReadToEnd()
        $json = $null
        try { $json = $raw | ConvertFrom-Json } catch { }
        return @{ Status = [int]$resp.StatusCode; Raw = $raw; Json = $json }
    }
}

function Check([string]$Id, [string]$Case, [bool]$Ok, [string]$Detail = '') {
    $results.Add([pscustomobject]@{ Id = $Id; Case = $Case; Ok = $Ok; Detail = $Detail })
    $mark = if ($Ok) { 'PASS' } else { 'FAIL' }
    Write-Output ('{0}  {1}  {2}  {3}' -f $mark, $Id, $Case, $Detail)
}

function Sql([string]$Query) {
    & sqlcmd -C -I -b -h -1 -W -Q "SET NOCOUNT ON; $Query"
}

$suffix = '@e2e.catholicconnect.local'
$adminEmail = "e2e-admin$suffix"
$adminPassword = 'E2e#Admin' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'a1'
$tempPassword = 'E2e#Temp' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'a1'

try {
    # Temporary accounts in ParishAcutis.UserDetails: an Acutis Admin (role 1), role 2 (Member Service, no rights), disabled, locked, deleted; and a Diocese-style account
    # that exists only in dbo.UserDetails (no row in ParishAcutis.UserDetails).
    Sql "DELETE FROM ParishAcutis.UserDetails WHERE Email LIKE N'%$suffix'; DELETE FROM dbo.UserDetails WHERE Email LIKE N'%$suffix';"
    Sql "DECLARE @pa varbinary(512), @pw varbinary(512);
         EXEC dbo.usp_Password_Encrypt @Password = N'$adminPassword', @PasswordEncrypted = @pa OUTPUT;
         EXEC dbo.usp_Password_Encrypt @Password = N'$tempPassword', @PasswordEncrypted = @pw OUTPUT;
         INSERT INTO ParishAcutis.UserDetails (Email, PasswordEncrypted, FirstName, LastName, RoleId, IsActive, IsLocked, IsDeleted) VALUES
         (N'e2e-admin$suffix',  @pa, N'Admin', N'A',     1, 1, 0, 0),
         (N'norights$suffix',   @pw, N'No',  N'Rights',  2, 1, 0, 0),
         (N'disabled$suffix',   @pw, N'Dis', N'Abled',   2, 0, 0, 0),
         (N'locked$suffix',     @pw, N'Lock', N'Ed',     2, 1, 1, 0),
         (N'deleted$suffix',    @pw, N'Del', N'Eted',    2, 1, 0, 1);
         INSERT INTO dbo.UserDetails (Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted) VALUES
         (N'noportal$suffix',   @pw, N'No',  N'Portal',  1, 1, 0, 0);" | Out-Null

    # --- Sign-in ---
    $ok = Call 'POST' 'Authentication/SignIn' @{ email = $adminEmail; password = $adminPassword }
    $d = $ok.Json.resultData
    Check 'API-1' 'Sign-in with a correct password answers 200 with a token' ($ok.Status -eq 200 -and $ok.Json.statusMessage -eq 'Signed In Successfully.' -and $d.token.Length -gt 100) "status=$($ok.Status)"
    Check 'API-2' 'The answer holds user, one role and the menu of the Acutis Admin role (7 pages + 2 headers)' ($d.user.roleId -eq 1 -and $d.roles.Count -eq 1 -and $d.menu.Count -eq 9) "roleId=$($d.user.roleId) menu=$($d.menu.Count)"
    Check 'API-3' 'No password hash or password appears in the answer' ($ok.Raw -notmatch 'passwordEncrypted' -and $ok.Raw -notmatch 'passwordHash' -and $ok.Raw -notmatch [regex]::Escape($adminPassword)) ''
    $token = $d.token

    $bad = Call 'POST' 'Authentication/SignIn' @{ email = $adminEmail; password = 'Wrong#Password1' }
    $unknown = Call 'POST' 'Authentication/SignIn' @{ email = "nobody$suffix"; password = 'Wrong#Password1' }
    Check 'API-4' 'A wrong password answers 401 "Invalid Email Or Password."' ($bad.Status -eq 401 -and $bad.Json.statusMessage -eq 'Invalid Email Or Password.') "status=$($bad.Status)"
    Check 'API-5' 'An unknown e-mail answers exactly like a wrong password (no user enumeration)' ($unknown.Status -eq $bad.Status -and $unknown.Json.statusMessage -eq $bad.Json.statusMessage) "status=$($unknown.Status)"
    $empty = Call 'POST' 'Authentication/SignIn' @{ email = ''; password = '' }
    Check 'API-6' 'An empty body answers 400 with the field messages' ($empty.Status -eq 400) "status=$($empty.Status)"
    $notMail = Call 'POST' 'Authentication/SignIn' @{ email = 'not-an-email'; password = 'x' }
    Check 'API-7' 'An invalid e-mail address answers 400' ($notMail.Status -eq 400) "status=$($notMail.Status)"
    $noRights = Call 'POST' 'Authentication/SignIn' @{ email = "norights$suffix"; password = $tempPassword }
    Check 'API-8' 'A role without rights signs in with a menu of headers only (no page)' ($noRights.Status -eq 200 -and (@($noRights.Json.resultData.menu | Where-Object { $_.routePath }).Count -eq 0)) "pages=$(@($noRights.Json.resultData.menu | Where-Object { $_.routePath }).Count)"
    $dis = Call 'POST' 'Authentication/SignIn' @{ email = "disabled$suffix"; password = $tempPassword }
    Check 'API-9' 'A disabled account (correct password) answers 403' ($dis.Status -eq 403) "status=$($dis.Status) $($dis.Json.statusMessage)"
    $lock = Call 'POST' 'Authentication/SignIn' @{ email = "locked$suffix"; password = $tempPassword }
    Check 'API-10' 'A locked account (correct password) answers 403' ($lock.Status -eq 403) "status=$($lock.Status) $($lock.Json.statusMessage)"
    $del = Call 'POST' 'Authentication/SignIn' @{ email = "deleted$suffix"; password = $tempPassword }
    Check 'API-11' 'A deleted account answers 401 like a wrong password' ($del.Status -eq 401 -and $del.Json.statusMessage -eq 'Invalid Email Or Password.') "status=$($del.Status)"
    $np = Call 'POST' 'Authentication/SignIn' @{ email = "noportal$suffix"; password = $tempPassword }
    Check 'API-12' 'An account that exists only in dbo.UserDetails (not an Acutis user) cannot sign in (401)' ($np.Status -eq 401) "status=$($np.Status)"
    $wrongDis = Call 'POST' 'Authentication/SignIn' @{ email = "disabled$suffix"; password = 'Wrong#Password1' }
    Check 'API-13' 'A disabled account with a WRONG password is not revealed as disabled (401)' ($wrongDis.Status -eq 401) "status=$($wrongDis.Status)"

    # --- Session ---
    $anon = Call 'GET' 'Authentication/GetSession'
    Check 'API-14' 'GetSession without a token answers 401' ($anon.Status -eq 401) "status=$($anon.Status)"
    $junk = Call 'GET' 'Authentication/GetSession' $null 'not.a.token'
    Check 'API-15' 'GetSession with a bad token answers 401' ($junk.Status -eq 401) "status=$($junk.Status)"
    $sess = Call 'GET' 'Authentication/GetSession' $null $token
    Check 'API-16' 'GetSession with the token answers 200 with the same user and menu' ($sess.Status -eq 200 -and $sess.Json.resultData.user.email -eq $adminEmail -and $sess.Json.resultData.menu.Count -eq 9) "status=$($sess.Status)"

    # --- Password change ---
    $anonChange = Call 'POST' 'Authentication/ChangePassword' @{ currentPassword = 'a'; newPassword = 'B#cdefg1h'; confirmPassword = 'B#cdefg1h' }
    Check 'API-17' 'ChangePassword without a token answers 401' ($anonChange.Status -eq 401) "status=$($anonChange.Status)"
    $mismatch = Call 'POST' 'Authentication/ChangePassword' @{ currentPassword = $adminPassword; newPassword = 'New#Passw0rd1'; confirmPassword = 'Different#1x' } $token
    Check 'API-18' 'A confirmation that differs answers 400' ($mismatch.Status -eq 400) "status=$($mismatch.Status)"
    $weak = Call 'POST' 'Authentication/ChangePassword' @{ currentPassword = $adminPassword; newPassword = 'weakpassword'; confirmPassword = 'weakpassword' } $token
    Check 'API-19' 'A weak new password answers 400' ($weak.Status -eq 400) "status=$($weak.Status)"
    $wrongCur = Call 'POST' 'Authentication/ChangePassword' @{ currentPassword = 'Wrong#Password1'; newPassword = 'New#Passw0rd1'; confirmPassword = 'New#Passw0rd1' } $token
    Check 'API-20' 'A wrong current password answers 422 and changes nothing' ($wrongCur.Status -eq 422 -and $wrongCur.Json.statusMessage -eq 'The Current Password Is Incorrect.') "status=$($wrongCur.Status)"
    $again = Call 'POST' 'Authentication/SignIn' @{ email = $adminEmail; password = $adminPassword }
    Check 'API-21' 'The old password still works after a refused change' ($again.Status -eq 200) "status=$($again.Status)"

    $newPassword = 'Chg#' + [Guid]::NewGuid().ToString('N').Substring(0, 10) + 'A1'
    $change = Call 'POST' 'Authentication/ChangePassword' @{ currentPassword = $adminPassword; newPassword = $newPassword; confirmPassword = $newPassword } $token
    Check 'API-22' 'A correct change answers 200 "Password Changed Successfully."' ($change.Status -eq 200 -and $change.Json.statusMessage -eq 'Password Changed Successfully.') "status=$($change.Status)"
    $oldNow = Call 'POST' 'Authentication/SignIn' @{ email = $adminEmail; password = $adminPassword }
    $newNow = Call 'POST' 'Authentication/SignIn' @{ email = $adminEmail; password = $newPassword }
    Check 'API-23' 'After the change the old password is refused and the new one signs in' ($oldNow.Status -eq 401 -and $newNow.Status -eq 200) "old=$($oldNow.Status) new=$($newNow.Status)"
    $restore = Call 'POST' 'Authentication/ChangePassword' @{ currentPassword = $newPassword; newPassword = $adminPassword; confirmPassword = $adminPassword } $newNow.Json.resultData.token
    Check 'API-24' 'The original password is restored' ($restore.Status -eq 200) "status=$($restore.Status)"

    # --- Token holds no sensitive data ---
    $parts = $token.Split('.')
    $payload = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String(($parts[1].Replace('-', '+').Replace('_', '/') + ('=' * ((4 - $parts[1].Length % 4) % 4)))))
    Check 'API-25' 'The token carries the user and role claims and no diocese claim' ($payload -match '"UserId"' -and $payload -match '"RoleId":"1"' -and $payload -notmatch '"DioceseId"') ''
    Check 'API-26' 'The token carries no password or hash' ($payload -notmatch 'assword') ''

    # --- Swagger ---
    $docs = Call 'GET' '../../swagger/docs.json'
    Check 'API-27' 'The Swagger document list answers 200' ($docs.Status -eq 200) "status=$($docs.Status)"
}
finally {
    Sql "DELETE FROM ParishAcutis.UserDetails WHERE Email LIKE N'%$suffix'; DELETE FROM dbo.UserDetails WHERE Email LIKE N'%$suffix';" | Out-Null
}

$failed = @($results | Where-Object { -not $_.Ok }).Count
Write-Output ''
Write-Output ('{0} cases, {1} passed, {2} failed' -f $results.Count, ($results.Count - $failed), $failed)
exit $failed

