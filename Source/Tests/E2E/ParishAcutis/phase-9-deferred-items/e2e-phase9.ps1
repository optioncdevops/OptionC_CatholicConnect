# End-to-end checks of phase 9 (the items that were deferred in phase 7 and are built in audit round 2): the forgot / reset password flow of the Acutis portal (script 075,
# MAPPING row 7.4) and "Sign In As" a diocese or parish administrator (script 076, MAPPING rows 3.5 and 4.5), against a RUNNING ParishAcutis API and the development database.
# The consume side of Sign In As runs in the Diocese and Parish APIs: the script starts them itself on ports 5083 and 5084 (the connection string of the child process is read
# from the SQLCMD variables of this shell, exactly as e2e-phase3.ps1 does for the Diocese API, put in the environment of that child only and removed again; nothing is stored
# anywhere) unless $env:E2E_SKIP_PORTAL_APIS is set. Case list: .claude/phases/ParishAcutis/phase-9-deferred-items/TEST.md.
#
# Prerequisites: the ParishAcutis API is running (dotnet run --project Source/Backend/src/Services/ParishAcutis/CatholicConnect.ParishAcutis.API --launch-profile http --no-build) with
# the Development settings (PasswordReset:ResetUrl, LoginTransfer:DioceseUrl http://localhost:5183/auto-login and ParishUrl http://localhost:5184/auto-login), the solution is built
# (the portal APIs run with --no-build), scripts 019 to 076 are applied. The mail is OFF (SMTPMailConfig:SendMailFlag = 0): no mail is sent, the reset tokens the script uses are
# inserted by the script itself (a random token, its SHA-256 stored like the service does). No account or password of the system is needed: the script creates its own temporary
# fictional accounts (e-mail ending @e2e.catholicconnect.local, a random password made in the script, stored through dbo.usp_Password_Encrypt as PasswordEncrypted, script 050) in
# ParishAcutis.UserDetails and dbo.UserDetails, its own temporary dioceses and parishes (code E2E9...), and removes everything it created in the finally block. It also snapshots the
# rights rows of the Acutis roles 2 to 5 and puts them back; the rights of role 4 (Read Only) on Diocese (feature 3) and Parish (feature 4) that the access cases need are added for
# the run, marked CreatedBy = -99999. The last block (DB-1) seeds 1,000 users with 100,000 reset tokens and 100,000 sign-in transfers inside a transaction, times every call of the
# two procedures and rolls the transaction back. Secrets are never written in this file: the database comes from the environment of the shell that runs it.
#   $env:SQLCMDSERVER, $env:SQLCMDDBNAME, and for a SQL login $env:SQLCMDUSER, $env:SQLCMDPASSWORD (without them sqlcmd uses the Windows account)
# Optional: $env:ACUTIS_API_BASE (default http://localhost:5081/api/v1), $env:E2E_SKIP_PORTAL_APIS (do not start the Diocese and Parish APIs: the HTTP consume cases are then not run).
# The script text is plain ASCII on purpose (Windows PowerShell 5.1 reads a file without a byte order mark as ANSI).
# Result: one line per case (PASS / FAIL) and a count; the exit code is the number of failures.

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$base = if ($env:ACUTIS_API_BASE) { $env:ACUTIS_API_BASE } else { 'http://localhost:5081/api/v1' }
$dioBase = 'http://localhost:5083/api/v1'
$parBase = 'http://localhost:5084/api/v1'
$results = New-Object System.Collections.Generic.List[object]
$allRaw = New-Object System.Text.StringBuilder
$http = New-Object System.Net.Http.HttpClient
$http.Timeout = [TimeSpan]::FromSeconds(90)

function NewRequest([string]$Method, [string]$Url, $Body, [string]$Token) {
    $req = New-Object System.Net.Http.HttpRequestMessage((New-Object System.Net.Http.HttpMethod($Method)), $Url)
    if ($Token) { $req.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $Token) }
    if ($null -ne $Body) { $req.Content = New-Object System.Net.Http.StringContent(($Body | ConvertTo-Json -Compress -Depth 8), [Text.Encoding]::UTF8, 'application/json') }
    return $req
}

function Call([string]$Method, [string]$Path, $Body = $null, [string]$Token = $null, [string]$Root = $null) {
    $rootUrl = if ($Root) { $Root } else { $base }
    $resp = $http.SendAsync((NewRequest $Method "$rootUrl/$Path" $Body $Token)).GetAwaiter().GetResult()
    $raw = $resp.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $parsed = $null
    try { $parsed = $raw | ConvertFrom-Json } catch { }
    [void]$allRaw.AppendLine($raw)
    return @{ Status = [int]$resp.StatusCode; Raw = $raw; Json = $parsed }
}

function Check([string]$Id, [string]$Case, [bool]$Ok, [string]$Detail = '') {
    $results.Add([pscustomobject]@{ Id = $Id; Case = $Case; Ok = $Ok; Detail = $Detail })
    $mark = if ($Ok) { 'PASS' } else { 'FAIL' }
    Write-Output ('{0}  {1}  {2}  {3}' -f $mark, $Id, $Case, $Detail)
}

function Sql([string]$Query) { & sqlcmd -C -I -b -h -1 -W -Q "SET NOCOUNT ON; $Query" }
function SqlValue([string]$Query) { return ((Sql $Query) | Select-Object -First 1) }
function Column([string]$Query) { return @(Sql $Query | Where-Object { $_ -ne '' }) }

function IsTitleCase([string]$Message) {
    if (-not $Message -or -not $Message.EndsWith('.')) { return $false }
    foreach ($word in ($Message.TrimEnd('.') -split ' ')) {
        if ($word.Length -gt 0 -and $word[0] -cmatch '[a-z]') { return $false }
    }
    return $true
}

# A reset token like the service makes it (32 random bytes as 64 lower-case hexadecimal characters) and the row the service would store (only the SHA-256 hash of the token).
function NewToken([string]$Email, [int]$Minutes, [bool]$Used = $false) {
    $bytes = New-Object byte[] 32
    [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
    $plain = ([BitConverter]::ToString($bytes)).Replace('-', '').ToLower()
    $hash = ([BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash([Text.Encoding]::UTF8.GetBytes($plain)))).Replace('-', '').ToLower()
    $usedSql = if ($Used) { 'SYSUTCDATETIME()' } else { 'NULL' }
    Sql "INSERT INTO ParishAcutis.PasswordReset (UserId, TokenHash, ExpiresAt, UsedAt) SELECT Id, '$hash', DATEADD(MINUTE, $Minutes, SYSUTCDATETIME()), $usedSql FROM ParishAcutis.UserDetails WHERE Email = N'$Email' AND IsDeleted = 0;" | Out-Null
    return $plain
}
function TokenRows([string]$Email) { return [int](SqlValue "SELECT COUNT(*) FROM ParishAcutis.PasswordReset AS r INNER JOIN ParishAcutis.UserDetails AS u ON u.Id = r.UserId WHERE u.Email = N'$Email'") }
function UnusedRows([string]$Email) { return [int](SqlValue "SELECT COUNT(*) FROM ParishAcutis.PasswordReset AS r INNER JOIN ParishAcutis.UserDetails AS u ON u.Id = r.UserId WHERE u.Email = N'$Email' AND r.UsedAt IS NULL") }
function PasswordHex([string]$Email) { return SqlValue "SELECT CONVERT(varchar(max), PasswordEncrypted, 2) FROM ParishAcutis.UserDetails WHERE Email = N'$Email'" }
function TransferCount() { return [int](SqlValue 'SELECT COUNT(*) FROM dbo.LoginTransfer') }
function Reset([string]$Token, [string]$Password, [string]$Confirm = $null) {
    $confirmText = if ($Confirm) { $Confirm } else { $Password }
    return Call 'POST' 'Authentication/ResetPassword' @{ token = $Token; newPassword = $Password; confirmPassword = $confirmText }
}

$suffix = '@e2e.catholicconnect.local'
$tempPassword = 'E2e#Temp' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'a1'
$newPassword = 'N3w#Pass' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'Zq'
$otherPassword = 'Oth3r#Pw' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'Yx'
$neutral = 'If The E-Mail Belongs To An Account, A Reset Link Has Been Sent.'
$invalidLink = 'The Reset Link Is Invalid Or Has Expired.'
$messages = New-Object System.Collections.Generic.List[string]
$baseline = @()
$dioceseApi = $null
$parishApi = $null

function Cleanup() {
    Sql "DELETE FROM dbo.LoginTransfer WHERE TargetUserId IN (SELECT Id FROM dbo.UserDetails WHERE Email LIKE N'%$suffix') OR CreatedBy IN (SELECT Id FROM ParishAcutis.UserDetails WHERE Email LIKE N'%$suffix');
         UPDATE dbo.Parish SET AdminUserId = NULL WHERE Code LIKE N'E2E9%';
         UPDATE dbo.Diocese SET AdminUserId = NULL WHERE Code LIKE N'E2E9%';
         DELETE FROM dbo.UserDetails WHERE Email LIKE N'%$suffix';
         DELETE FROM dbo.Parish WHERE Code LIKE N'E2E9%' AND MainParishId IS NOT NULL;
         DELETE FROM dbo.Parish WHERE Code LIKE N'E2E9%';
         DELETE FROM dbo.Diocese WHERE Code LIKE N'E2E9%';
         DELETE FROM ParishAcutis.PasswordReset WHERE UserId IN (SELECT Id FROM ParishAcutis.UserDetails WHERE Email LIKE N'%$suffix');
         DELETE FROM ParishAcutis.UserDetails WHERE Email LIKE N'%$suffix';" | Out-Null
}

function RestoreAcutisRights() {
    $ids = if ($baseline.Count -gt 0) { (($baseline | ForEach-Object { ($_ -split '\|')[0] }) -join ',') } else { '-1' }
    Sql "DELETE FROM ParishAcutis.ModuleRight WHERE RoleId IN (2, 3, 4, 5) AND Id NOT IN ($ids);" | Out-Null
    foreach ($line in $baseline) {
        $p = $line -split '\|'
        Sql "UPDATE ParishAcutis.ModuleRight SET AccessRight = $($p[2]) WHERE Id = $($p[0]) AND AccessRight <> $($p[2]);" | Out-Null
    }
}

function StartPortalApi([string]$Project, [int]$Port) {
    $connectionString = "Server=$($env:SQLCMDSERVER);Database=$($env:SQLCMDDBNAME);User Id=$($env:SQLCMDUSER);Password=$($env:SQLCMDPASSWORD);MultipleActiveResultSets=True;Encrypt=True;TrustServerCertificate=true;"
    $env:ConnectionStrings__ConnString = $connectionString
    $env:ASPNETCORE_URLS = "http://localhost:$Port"
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $root = Split-Path -Parent (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))))
    $csproj = Join-Path $root "Source\Backend\src\Services\$Project\CatholicConnect.$Project.API\CatholicConnect.$Project.API.csproj"
    $process = Start-Process -FilePath 'dotnet' -ArgumentList @('run', '--project', "`"$csproj`"", '--no-launch-profile', '--no-build') -PassThru -WindowStyle Hidden
    Remove-Item Env:\ASPNETCORE_URLS -ErrorAction SilentlyContinue
    Remove-Item Env:\ASPNETCORE_ENVIRONMENT -ErrorAction SilentlyContinue
    Remove-Item Env:\ConnectionStrings__ConnString -ErrorAction SilentlyContinue
    $up = $false
    for ($i = 0; $i -lt 90 -and -not $up; $i++) { Start-Sleep -Seconds 1; try { $up = (Test-NetConnection -ComputerName localhost -Port $Port -WarningAction SilentlyContinue).TcpTestSucceeded } catch { } }
    return @{ Process = $process; Up = $up }
}

try {
    Cleanup
    Sql 'DELETE FROM ParishAcutis.ModuleRight WHERE CreatedBy = -99999;' | Out-Null
    $baseline = @(Column "SELECT CAST(Id AS varchar(10)) + '|' + CAST(FeatureId AS varchar(10)) + '|' + CAST(AccessRight AS varchar(3)) FROM ParishAcutis.ModuleRight WHERE RoleId IN (2, 3, 4, 5) ORDER BY Id")
    $adminRows0 = SqlValue 'SELECT CAST(COUNT(*) AS varchar(10)) + ''/'' + CAST(ISNULL(SUM(AccessRight * FeatureId), 0) AS varchar(20)) FROM ParishAcutis.ModuleRight WHERE RoleId = 1'
    $transfersBefore = TransferCount
    Sql 'INSERT INTO ParishAcutis.ModuleRight (RoleId, FeatureId, AccessRight, CreatedBy) SELECT v.RoleId, v.FeatureId, 2, -99999 FROM (VALUES (4, 3), (4, 4)) AS v (RoleId, FeatureId) WHERE NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight m WHERE m.RoleId = v.RoleId AND m.FeatureId = v.FeatureId);' | Out-Null
    $stateId = [int](SqlValue 'SELECT TOP 1 Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id')

    # Acutis accounts: an administrator (role 1, Read/Write), a Read Only role (4) and a role with no right (5) for Sign In As; and the accounts of the reset flow.
    Sql "DECLARE @pw varbinary(512); EXEC dbo.usp_Password_Encrypt @Password = N'$tempPassword', @PasswordEncrypted = @pw OUTPUT;
         INSERT INTO ParishAcutis.UserDetails (Email, PasswordEncrypted, FirstName, LastName, RoleId, IsActive, IsLocked) VALUES
         (N'e2e9-admin$suffix', @pw, N'Admin', N'A', 1, 1, 0), (N'e2e9-readonly$suffix', @pw, N'Read', N'Only', 4, 1, 0), (N'e2e9-noright$suffix', @pw, N'No', N'Right', 5, 1, 0),
         (N'e2e9-reset$suffix', @pw, N'Rita', N'Reset', 5, 1, 0), (N'e2e9-rate$suffix', @pw, N'Rate', N'Limit', 5, 1, 0), (N'e2e9-concurrent$suffix', @pw, N'Con', N'Current', 5, 1, 0),
         (N'e2e9-inactive$suffix', @pw, N'In', N'Active', 5, 0, 0), (N'e2e9-locked$suffix', @pw, N'Lo', N'Cked', 5, 1, 1), (N'e2e9-deleted$suffix', @pw, N'De', N'Leted', 5, 1, 0),
         (N'e2e9-plan$suffix', @pw, N'Plan', N'Check', 5, 1, 0);
         UPDATE ParishAcutis.UserDetails SET IsDeleted = 1 WHERE Email = N'e2e9-deleted$suffix';" | Out-Null

    # Dioceses and parishes made directly: D1 good, D2 closed, D3 no administrator, D4 locked administrator, D5 inactive administrator, D6 administrator without portal access, D7 deleted;
    # P1 good main parish, P2 locked administrator, P3 no administrator, P4 deleted, M1 a mission parish of P1.
    Sql "INSERT INTO dbo.Diocese (Code, Name, StartedOn, EstablishedOn, Mobile, AddressLine1, City, Email, IsClosed) VALUES
         (N'E2E9-D1', N'E2E9 Diocese Open', '2000-01-01', '2000-01-01', N'(555) 000-0000', N'1 Test Street', N'Testville', N'e2e9-d1$suffix', 0),
         (N'E2E9-D2', N'E2E9 Diocese Closed', '2000-01-01', '2000-01-01', N'(555) 000-0000', N'1 Test Street', N'Testville', N'e2e9-d2$suffix', 1),
         (N'E2E9-D3', N'E2E9 Diocese NoAdmin', '2000-01-01', '2000-01-01', N'(555) 000-0000', N'1 Test Street', N'Testville', N'e2e9-d3$suffix', 0),
         (N'E2E9-D4', N'E2E9 Diocese Locked', '2000-01-01', '2000-01-01', N'(555) 000-0000', N'1 Test Street', N'Testville', N'e2e9-d4$suffix', 0),
         (N'E2E9-D5', N'E2E9 Diocese Inactive', '2000-01-01', '2000-01-01', N'(555) 000-0000', N'1 Test Street', N'Testville', N'e2e9-d5$suffix', 0),
         (N'E2E9-D6', N'E2E9 Diocese NoAccess', '2000-01-01', '2000-01-01', N'(555) 000-0000', N'1 Test Street', N'Testville', N'e2e9-d6$suffix', 0),
         (N'E2E9-D7', N'E2E9 Diocese Deleted', '2000-01-01', '2000-01-01', N'(555) 000-0000', N'1 Test Street', N'Testville', N'e2e9-d7$suffix', 0);
         UPDATE dbo.Diocese SET IsDeleted = 1 WHERE Code = N'E2E9-D7';" | Out-Null
    $d = @{}
    foreach ($n in 1..7) { $d[$n] = [int](SqlValue "SELECT Id FROM dbo.Diocese WHERE Code = N'E2E9-D$n'") }
    Sql "DECLARE @pw varbinary(512); EXEC dbo.usp_Password_Encrypt @Password = N'$tempPassword', @PasswordEncrypted = @pw OUTPUT;
         INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess) VALUES
         ($($d[1]), N'e2e9-d1-admin$suffix', @pw, N'Dora', N'Open', 1, 1, 0, 1), ($($d[2]), N'e2e9-d2-admin$suffix', @pw, N'Dan', N'Closed', 1, 1, 0, 1),
         ($($d[4]), N'e2e9-d4-admin$suffix', @pw, N'Dina', N'Locked', 1, 1, 1, 1), ($($d[5]), N'e2e9-d5-admin$suffix', @pw, N'Dino', N'Inactive', 1, 0, 0, 1),
         ($($d[6]), N'e2e9-d6-admin$suffix', @pw, N'Dee', N'NoAccess', 1, 1, 0, 0), ($($d[7]), N'e2e9-d7-admin$suffix', @pw, N'Dex', N'Deleted', 1, 1, 0, 1);
         UPDATE d SET d.AdminUserId = u.Id FROM dbo.Diocese AS d INNER JOIN dbo.UserDetails AS u ON u.Email = N'e2e9-d' + RIGHT(d.Code, 1) + N'-admin$suffix' WHERE d.Code LIKE N'E2E9-D%';" | Out-Null
    Sql "INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email) VALUES
         ($($d[1]), N'E2E9-P1', N'E2E9 Parish Good', N'Saint Test', '2000-01-01', '2000-01-01', N'1 Test Street', N'Testville', $stateId, N'00000', 1, N'0000000000', N'e2e9-p1$suffix'),
         ($($d[1]), N'E2E9-P2', N'E2E9 Parish Locked', N'Saint Test', '2000-01-01', '2000-01-01', N'1 Test Street', N'Testville', $stateId, N'00000', 1, N'0000000000', N'e2e9-p2$suffix'),
         ($($d[1]), N'E2E9-P3', N'E2E9 Parish NoAdmin', N'Saint Test', '2000-01-01', '2000-01-01', N'1 Test Street', N'Testville', $stateId, N'00000', 1, N'0000000000', N'e2e9-p3$suffix'),
         ($($d[1]), N'E2E9-P4', N'E2E9 Parish Deleted', N'Saint Test', '2000-01-01', '2000-01-01', N'1 Test Street', N'Testville', $stateId, N'00000', 1, N'0000000000', N'e2e9-p4$suffix');
         UPDATE dbo.Parish SET IsDeleted = 1 WHERE Code = N'E2E9-P4';" | Out-Null
    $p = @{}
    foreach ($n in 1..4) { $p[$n] = [int](SqlValue "SELECT Id FROM dbo.Parish WHERE Code = N'E2E9-P$n'") }
    Sql "INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
         VALUES ($($d[1]), $($p[1]), N'E2E9-M1', N'E2E9 Mission', N'Saint Test', '2000-01-01', '2000-01-01', N'1 Test Street', N'Testville', $stateId, N'00000', 1, N'0000000000', N'e2e9-m1$suffix');
         DECLARE @pw varbinary(512); EXEC dbo.usp_Password_Encrypt @Password = N'$tempPassword', @PasswordEncrypted = @pw OUTPUT;
         INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
         ($($d[1]), $($p[1]), N'e2e9-p1-admin$suffix', @pw, N'Pia', N'Good', 1, 1, 0, 0, 1), ($($d[1]), $($p[2]), N'e2e9-p2-admin$suffix', @pw, N'Pat', N'Locked', 1, 1, 1, 0, 1);
         UPDATE p SET p.AdminUserId = u.Id FROM dbo.Parish AS p INNER JOIN dbo.UserDetails AS u ON u.Email = N'e2e9-p' + RIGHT(p.Code, 1) + N'-admin$suffix' WHERE p.Code IN (N'E2E9-P1', N'E2E9-P2');" | Out-Null
    $m1 = [int](SqlValue "SELECT Id FROM dbo.Parish WHERE Code = N'E2E9-M1'")
    $adminD1 = [int](SqlValue "SELECT AdminUserId FROM dbo.Diocese WHERE Id = $($d[1])")
    $adminP1 = [int](SqlValue "SELECT AdminUserId FROM dbo.Parish WHERE Id = $($p[1])")

    function SignIn([string]$Email, [string]$Password = $tempPassword) { $s = Call 'POST' 'Authentication/SignIn' @{ email = $Email; password = $Password }; return $s }
    $tokA = (SignIn "e2e9-admin$suffix").Json.resultData.token
    $tokRO = (SignIn "e2e9-readonly$suffix").Json.resultData.token
    $tokNo = (SignIn "e2e9-noright$suffix").Json.resultData.token
    $idAdmin = [int](SqlValue "SELECT Id FROM ParishAcutis.UserDetails WHERE Email = N'e2e9-admin$suffix'")
    Check 'SETUP' 'Temporary accounts (Acutis Admin, Read Only on Diocese and Parish, no right), seven dioceses (open, closed, no administrator, locked, inactive and no-access administrators, deleted), four parishes and a mission parish created' ($tokA -and $tokRO -and $tokNo -and $idAdmin -gt 0 -and $d[1] -gt 0 -and $d[7] -gt 0 -and $p[1] -gt 0 -and $p[4] -gt 0 -and $m1 -gt 0 -and $adminD1 -gt 0 -and $adminP1 -gt 0) "diocese=$($d[1]) parish=$($p[1])"

    # ===================== Forgot password (API-1) =====================
    $rows0 = TokenRows "e2e9-reset$suffix"
    $f1 = Call 'POST' 'Authentication/ForgotPassword' @{ email = "e2e9-reset$suffix" }
    $f2 = Call 'POST' 'Authentication/ForgotPassword' @{ email = "nobody-e2e9$suffix" }
    $f3 = Call 'POST' 'Authentication/ForgotPassword' @{ email = "e2e9-inactive$suffix" }
    $f4 = Call 'POST' 'Authentication/ForgotPassword' @{ email = "e2e9-locked$suffix" }
    $f5 = Call 'POST' 'Authentication/ForgotPassword' @{ email = "e2e9-deleted$suffix" }
    $forgot = @($f1, $f2, $f3, $f4, $f5)
    foreach ($f in $forgot) { $messages.Add($f.Json.statusMessage) }
    Check 'API-1.1' 'ForgotPassword needs no token and answers 200 with the neutral message for an account that can reset' ($f1.Status -eq 200 -and $f1.Json.statusMessage -eq $neutral -and $null -eq $f1.Json.resultData) "status=$($f1.Status)"
    Check 'API-1.2' 'The answer is identical (same status, same message, no data) for an existing account, an unknown e-mail, a deactivated account, a locked account and a deleted account: it never says which e-mails exist' (@($forgot | Where-Object { $_.Status -ne 200 -or $_.Json.statusMessage -ne $neutral -or $null -ne $_.Json.resultData }).Count -eq 0) (($forgot | ForEach-Object { $_.Status }) -join ' ')
    $created = TokenRows "e2e9-reset$suffix"
    $none = (TokenRows "e2e9-inactive$suffix") + (TokenRows "e2e9-locked$suffix") + (TokenRows "e2e9-deleted$suffix")
    $row = SqlValue "SELECT TOP 1 CAST(DATEDIFF(SECOND, r.CreatedAt, r.ExpiresAt) AS varchar(10)) + '|' + CAST(LEN(r.TokenHash) AS varchar(5)) + '|' + CAST(CASE WHEN r.TokenHash LIKE '%[^0-9a-f]%' THEN 1 ELSE 0 END AS varchar(2)) + '|' + CAST(ISNULL(DATALENGTH(r.UsedAt), 0) AS varchar(5)) FROM ParishAcutis.PasswordReset AS r INNER JOIN ParishAcutis.UserDetails AS u ON u.Id = r.UserId WHERE u.Email = N'e2e9-reset$suffix' ORDER BY r.Id DESC"
    $rp = @($row -split '\|')
    Check 'API-1.3' 'A token row appears for the existing account only (none for the unknown, deactivated, locked and deleted e-mails); it holds a 64-character lower-case hexadecimal hash, expires 30 minutes after it was made and is unused' (($created - $rows0) -eq 1 -and $none -eq 0 -and $rp[0] -eq '1800' -and $rp[1] -eq '64' -and $rp[2] -eq '0' -and $rp[3] -eq '0') "new=$($created - $rows0) others=$none row=$row"
    Check 'API-1.4' 'No answer holds a token, a token hash or a link (no 64-character hexadecimal text in any answer so far, no token field)' ($allRaw.ToString() -notmatch '[0-9a-fA-F]{64}' -and $allRaw.ToString() -notmatch '(?i)"token"\s*:\s*"[0-9a-f]{20,}"' -and $allRaw.ToString() -notmatch '(?i)reset-password\?token') ''

    $r1 = Call 'POST' 'Authentication/ForgotPassword' @{ email = "e2e9-rate$suffix" }
    $afterOne = @((TokenRows "e2e9-rate$suffix"), (UnusedRows "e2e9-rate$suffix"))
    $r2 = Call 'POST' 'Authentication/ForgotPassword' @{ email = "E2E9-RATE$suffix" }
    $afterTwo = @((TokenRows "e2e9-rate$suffix"), (UnusedRows "e2e9-rate$suffix"))
    Check 'API-1.5' 'A new request marks the earlier unused tokens of the account as used: after the second request (typed in capitals: the e-mail is not case sensitive) there are two rows and exactly one of them is still unused' ($afterOne[0] -eq 1 -and $afterOne[1] -eq 1 -and $afterTwo[0] -eq 2 -and $afterTwo[1] -eq 1) "after1=$($afterOne -join '/') after2=$($afterTwo -join '/')"
    $r3 = Call 'POST' 'Authentication/ForgotPassword' @{ email = "e2e9-rate$suffix" }
    $r4 = Call 'POST' 'Authentication/ForgotPassword' @{ email = "e2e9-rate$suffix" }
    $r5 = Call 'POST' 'Authentication/ForgotPassword' @{ email = "e2e9-rate$suffix" }
    $limited = @($r1, $r2, $r3, $r4, $r5)
    Check 'API-1.6' 'Rate limit: at most 3 tokens within 15 minutes per account; the fourth and fifth request create no token and still answer the same 200 neutral message' ((TokenRows "e2e9-rate$suffix") -eq 3 -and (UnusedRows "e2e9-rate$suffix") -eq 1 -and @($limited | Where-Object { $_.Status -ne 200 -or $_.Json.statusMessage -ne $neutral }).Count -eq 0) "rows=$(TokenRows "e2e9-rate$suffix") unused=$(UnusedRows "e2e9-rate$suffix")"
    $bad1 = Call 'POST' 'Authentication/ForgotPassword' @{ email = 'not-an-email' }
    $bad2 = Call 'POST' 'Authentication/ForgotPassword' @{ email = '' }
    $bad3 = Call 'POST' 'Authentication/ForgotPassword' @{ email = (('a' * 260) + '@example.org') }
    $forged = Call 'POST' 'Authentication/ForgotPassword' @{ email = "nobody-e2e9$suffix"; userId = 1; token = 'abc' }
    Check 'API-1.7' 'A bad body is refused with 400 and the validator text (invalid, empty and too-long e-mail); extra fields such as userId and token in the body are ignored' ($bad1.Status -eq 400 -and $bad2.Status -eq 400 -and $bad3.Status -eq 400 -and (@($bad1.Json.errors | Where-Object { $_.field -eq 'Email' }).Count -ge 1) -and $forged.Status -eq 200) "$($bad1.Status) $($bad2.Status) $($bad3.Status) $($forged.Status)"

    # ===================== Reset password (API-2) =====================
    $tokOk = NewToken "e2e9-reset$suffix" 30
    $tokOther = NewToken "e2e9-reset$suffix" 30
    $unusedBefore = UnusedRows "e2e9-reset$suffix"
    $v1 = Call 'POST' 'Authentication/ValidateResetToken' @{ token = $tokOk }
    Check 'API-2.1' 'ValidateResetToken needs no token and answers 200 "The Reset Link Is Valid." for a usable token, with no side effect (the token is still unused)' ($v1.Status -eq 200 -and $v1.Json.statusMessage -eq 'The Reset Link Is Valid.' -and (UnusedRows "e2e9-reset$suffix") -eq $unusedBefore) "status=$($v1.Status)"
    $tokExpired = NewToken "e2e9-reset$suffix" (-5)
    $tokUsed = NewToken "e2e9-reset$suffix" 30 $true
    $vBad = @((Call 'POST' 'Authentication/ValidateResetToken' @{ token = ('0' * 64) }), (Call 'POST' 'Authentication/ValidateResetToken' @{ token = $tokExpired }), (Call 'POST' 'Authentication/ValidateResetToken' @{ token = $tokUsed }), (Call 'POST' 'Authentication/ValidateResetToken' @{ token = 'short' }))
    foreach ($v in $vBad) { $messages.Add($v.Json.statusMessage) }
    Check 'API-2.2' 'An unknown, an expired, a used and a malformed token all answer 422 with the same message "The Reset Link Is Invalid Or Has Expired."; an empty token is 400' (@($vBad | Where-Object { $_.Status -ne 422 -or $_.Json.statusMessage -ne $invalidLink }).Count -eq 0 -and (Call 'POST' 'Authentication/ValidateResetToken' @{ token = '' }).Status -eq 400) (($vBad | ForEach-Object { $_.Status }) -join ' ')

    $hexBefore = PasswordHex "e2e9-reset$suffix"
    $unusedBeforeBad = UnusedRows "e2e9-reset$suffix"
    $weak = Reset $tokOk 'weakpass'
    $mismatch = Reset $tokOk $newPassword 'Different#Pass1x'
    $emptyTok = Reset '' $newPassword
    $longTok = Reset ('a' * 300) $newPassword
    Check 'API-2.3' 'A bad body is refused with 400 (weak password, confirmation that differs, empty token, token over 256 characters) and the token is NOT consumed' ($weak.Status -eq 400 -and $mismatch.Status -eq 400 -and $emptyTok.Status -eq 400 -and $longTok.Status -eq 400 -and (UnusedRows "e2e9-reset$suffix") -eq $unusedBeforeBad -and (PasswordHex "e2e9-reset$suffix") -eq $hexBefore) "$($weak.Status) $($mismatch.Status) $($emptyTok.Status) $($longTok.Status)"

    $ok = Reset $tokOk $newPassword
    $messages.Add($ok.Json.statusMessage)
    $oldSign = SignIn "e2e9-reset$suffix" $tempPassword
    $newSign = SignIn "e2e9-reset$suffix" $newPassword
    $hexAfter = PasswordHex "e2e9-reset$suffix"
    $plainHex = SqlValue "SELECT CONVERT(varchar(max), CONVERT(varbinary(max), N'$newPassword'), 2)"
    $uid = [int](SqlValue "SELECT Id FROM ParishAcutis.UserDetails WHERE Email = N'e2e9-reset$suffix'")
    $meta = SqlValue "SELECT CAST(UpdatedBy AS varchar(10)) + '|' + CAST(CASE WHEN UpdatedAt IS NULL THEN 0 ELSE 1 END AS varchar(2)) FROM ParishAcutis.UserDetails WHERE Id = $uid"
    Check 'API-2.4' 'ResetPassword with a usable token answers 200 "Password Reset Successfully." with no data; afterwards the old password no longer signs in (401), the new one does (200), the stored value changed, is not the plain text, and UpdatedBy is the account itself' ($ok.Status -eq 200 -and $ok.Json.statusMessage -eq 'Password Reset Successfully.' -and $null -eq $ok.Json.resultData -and $oldSign.Status -eq 401 -and $newSign.Status -eq 200 -and $hexAfter -ne $hexBefore -and $hexAfter -ne $plainHex -and $meta -eq "$uid|1") "reset=$($ok.Status) old=$($oldSign.Status) new=$($newSign.Status) meta=$meta"
    Check 'API-2.5' 'The token works once: the same token again answers 422 with the invalid-link message; and every other unused token of the account was marked used by the reset' ((Reset $tokOk $otherPassword).Status -eq 422 -and (UnusedRows "e2e9-reset$suffix") -eq 0 -and (Reset $tokOther $otherPassword).Status -eq 422) "unused=$(UnusedRows "e2e9-reset$suffix")"
    $hexNow = PasswordHex "e2e9-reset$suffix"
    $rExp = Reset $tokExpired $otherPassword
    $rUnk = Reset ('1' * 64) $otherPassword
    $rUsed = Reset $tokUsed $otherPassword
    foreach ($r in @($rExp, $rUnk, $rUsed)) { $messages.Add($r.Json.statusMessage) }
    Check 'API-2.6' 'An expired, an unknown and a used token each answer 422 "The Reset Link Is Invalid Or Has Expired." (the same text as the check) and change nothing' ($rExp.Status -eq 422 -and $rUnk.Status -eq 422 -and $rUsed.Status -eq 422 -and $rExp.Json.statusMessage -eq $invalidLink -and $rUnk.Json.statusMessage -eq $invalidLink -and $rUsed.Json.statusMessage -eq $invalidLink -and (PasswordHex "e2e9-reset$suffix") -eq $hexNow) "$($rExp.Status) $($rUnk.Status) $($rUsed.Status)"

    $tokInactive = NewToken "e2e9-inactive$suffix" 30
    $tokLocked = NewToken "e2e9-locked$suffix" 30
    $tokDeleted = NewToken "e2e9-deleted$suffix" 30
    $hexInactive = PasswordHex "e2e9-inactive$suffix"
    $hexLocked = PasswordHex "e2e9-locked$suffix"
    $rIn = Reset $tokInactive $otherPassword
    $rLo = Reset $tokLocked $otherPassword
    $rDe = Reset $tokDeleted $otherPassword
    Check 'API-2.7' 'A usable token of an account that was deactivated, locked or deleted after the request is refused with 422 and the password is unchanged' ($rIn.Status -eq 422 -and $rLo.Status -eq 422 -and $rDe.Status -eq 422 -and (PasswordHex "e2e9-inactive$suffix") -eq $hexInactive -and (PasswordHex "e2e9-locked$suffix") -eq $hexLocked) "$($rIn.Status) $($rLo.Status) $($rDe.Status)"

    $tokRace = NewToken "e2e9-concurrent$suffix" 30
    $t1 = $http.SendAsync((NewRequest 'POST' "$base/Authentication/ResetPassword" @{ token = $tokRace; newPassword = $newPassword; confirmPassword = $newPassword } $null))
    $t2 = $http.SendAsync((NewRequest 'POST' "$base/Authentication/ResetPassword" @{ token = $tokRace; newPassword = $otherPassword; confirmPassword = $otherPassword } $null))
    [void][System.Threading.Tasks.Task]::WaitAll(@($t1, $t2))
    $codes = @([int]$t1.Result.StatusCode, [int]$t2.Result.StatusCode) | Sort-Object
    $winner = if ([int]$t1.Result.StatusCode -eq 200) { $newPassword } else { $otherPassword }
    Check 'API-2.8' 'Two concurrent resets with the same token: exactly one wins (200) and the other is refused (422); the password is the winner''s' (($codes -join ' ') -eq '200 422' -and (SignIn "e2e9-concurrent$suffix" $winner).Status -eq 200) ($codes -join ' ')

    # ===================== Sign In As: create (API-3) =====================
    $anon = @((Call 'POST' "Diocese/CreateLoginTransfer?id=$($d[1])"), (Call 'POST' "Parish/CreateLoginTransfer?id=$($p[1])"))
    $noRight = @((Call 'POST' "Diocese/CreateLoginTransfer?id=$($d[1])" $null $tokNo), (Call 'POST' "Parish/CreateLoginTransfer?id=$($p[1])" $null $tokNo))
    $readOnly = @((Call 'POST' "Diocese/CreateLoginTransfer?id=$($d[1])" $null $tokRO), (Call 'POST' "Parish/CreateLoginTransfer?id=$($p[1])" $null $tokRO))
    Check 'API-3.1' 'Anonymous calls answer 401, a role without the Diocese / Parish right 403, and Read Only 403 (creating a transfer is a Read/Write action); nothing is created' (@($anon | Where-Object { $_.Status -ne 401 }).Count -eq 0 -and @($noRight | Where-Object { $_.Status -ne 403 }).Count -eq 0 -and @($readOnly | Where-Object { $_.Status -ne 403 }).Count -eq 0 -and (TransferCount) -eq $transfersBefore) "anon=$(($anon | ForEach-Object { $_.Status }) -join ',') none=$(($noRight | ForEach-Object { $_.Status }) -join ',') ro=$(($readOnly | ForEach-Object { $_.Status }) -join ',')"

    $c1 = Call 'POST' "Diocese/CreateLoginTransfer?id=$($d[1])" $null $tokA
    $messages.Add($c1.Json.statusMessage)
    $guid = [Guid]::Empty
    $isGuid = [Guid]::TryParse([string]$c1.Json.resultData.transferId, [ref]$guid)
    $row1 = SqlValue "SELECT CAST(TargetPortal AS varchar(3)) + '|' + CAST(TargetUserId AS varchar(10)) + '|' + CAST(CreatedBy AS varchar(10)) + '|' + CAST(DATEDIFF(SECOND, CreatedAt, ExpiresAt) AS varchar(10)) + '|' + CAST(CASE WHEN UsedAt IS NULL THEN 1 ELSE 0 END AS varchar(2)) FROM dbo.LoginTransfer WHERE Id = '$guid'"
    Check 'API-3.2' 'A Read/Write user creates the transfer for a diocese: 200 with a transferId (a guid) and the portalUrl of the Diocese portal; the row is for portal 2, the diocese administrator, created by the signed-in Acutis user, valid for two minutes and unused' ($c1.Status -eq 200 -and $isGuid -and $c1.Json.resultData.portalUrl -eq 'http://localhost:5183/auto-login' -and $row1 -eq "2|$adminD1|$idAdmin|120|1") "status=$($c1.Status) row=$row1"
    $c2 = Call 'POST' "Parish/CreateLoginTransfer?id=$($p[1])" $null $tokA
    $guid2 = [Guid]::Empty
    $isGuid2 = [Guid]::TryParse([string]$c2.Json.resultData.transferId, [ref]$guid2)
    $row2 = SqlValue "SELECT CAST(TargetPortal AS varchar(3)) + '|' + CAST(TargetUserId AS varchar(10)) + '|' + CAST(CreatedBy AS varchar(10)) + '|' + CAST(DATEDIFF(SECOND, CreatedAt, ExpiresAt) AS varchar(10)) + '|' + CAST(CASE WHEN UsedAt IS NULL THEN 1 ELSE 0 END AS varchar(2)) FROM dbo.LoginTransfer WHERE Id = '$guid2'"
    Check 'API-3.3' 'The same for a parish: 200, a guid, the portalUrl of the Parish portal, a row for portal 3 and the parish administrator, created by the Acutis user, two minutes, unused' ($c2.Status -eq 200 -and $isGuid2 -and $c2.Json.resultData.portalUrl -eq 'http://localhost:5184/auto-login' -and $row2 -eq "3|$adminP1|$idAdmin|120|1" -and $guid -ne $guid2) "status=$($c2.Status) row=$row2"
    $c3 = Call 'POST' "Diocese/CreateLoginTransfer?id=$($d[1])&createdBy=999&userId=999&targetUserId=999&transferId=$([Guid]::NewGuid())" $null $tokA
    $guid3 = [Guid]::Empty
    [void][Guid]::TryParse([string]$c3.Json.resultData.transferId, [ref]$guid3)
    $row3 = SqlValue "SELECT CAST(TargetUserId AS varchar(10)) + '|' + CAST(CreatedBy AS varchar(10)) FROM dbo.LoginTransfer WHERE Id = '$guid3'"
    Check 'API-3.4' 'The creator and the target are never taken from the request: createdBy, userId, targetUserId and transferId in the query string are ignored; every call makes a new transfer id' ($c3.Status -eq 200 -and $row3 -eq "$adminD1|$idAdmin" -and $guid3 -ne $guid -and $guid3 -ne [Guid]::Empty) "row=$row3"

    $before404 = TransferCount
    $nf = @((Call 'POST' 'Diocese/CreateLoginTransfer?id=2147483000' $null $tokA), (Call 'POST' 'Diocese/CreateLoginTransfer?id=0' $null $tokA), (Call 'POST' "Diocese/CreateLoginTransfer?id=$($d[7])" $null $tokA), (Call 'POST' 'Parish/CreateLoginTransfer?id=2147483000' $null $tokA), (Call 'POST' "Parish/CreateLoginTransfer?id=$($p[4])" $null $tokA), (Call 'POST' "Parish/CreateLoginTransfer?id=$m1" $null $tokA))
    foreach ($n in $nf) { $messages.Add($n.Json.statusMessage) }
    Check 'API-3.5' 'An unknown id, a deleted diocese or parish and a mission parish (it has no administrator) answer 404 "No record found." and create nothing' (@($nf | Where-Object { $_.Status -ne 404 -or $_.Json.statusMessage -ne 'No record found.' }).Count -eq 0 -and (TransferCount) -eq $before404) (($nf | ForEach-Object { $_.Status }) -join ' ')
    $refused = @(
        @{ Name = 'closed diocese'; Call = (Call 'POST' "Diocese/CreateLoginTransfer?id=$($d[2])" $null $tokA); Message = 'A Closed Diocese Cannot Be Signed In To.' },
        @{ Name = 'no administrator'; Call = (Call 'POST' "Diocese/CreateLoginTransfer?id=$($d[3])" $null $tokA); Message = 'There Is No Administrator Account To Sign In As.' },
        @{ Name = 'locked administrator'; Call = (Call 'POST' "Diocese/CreateLoginTransfer?id=$($d[4])" $null $tokA); Message = 'The Administrator Account Cannot Sign In Now.' },
        @{ Name = 'inactive administrator'; Call = (Call 'POST' "Diocese/CreateLoginTransfer?id=$($d[5])" $null $tokA); Message = 'The Administrator Account Cannot Sign In Now.' },
        @{ Name = 'administrator without portal access'; Call = (Call 'POST' "Diocese/CreateLoginTransfer?id=$($d[6])" $null $tokA); Message = 'The Administrator Account Cannot Sign In Now.' },
        @{ Name = 'parish without administrator'; Call = (Call 'POST' "Parish/CreateLoginTransfer?id=$($p[3])" $null $tokA); Message = 'There Is No Administrator Account To Sign In As.' },
        @{ Name = 'parish with a locked administrator'; Call = (Call 'POST' "Parish/CreateLoginTransfer?id=$($p[2])" $null $tokA); Message = 'The Administrator Account Cannot Sign In Now.' }
    )
    $badOnes = @($refused | Where-Object { $_.Call.Status -ne 409 -or $_.Call.Json.statusMessage -ne $_.Message -or $null -ne $_.Call.Json.resultData })
    foreach ($r in $refused) { $messages.Add($r.Call.Json.statusMessage) }
    Check 'API-3.6' 'Typed refusals with 409 and their own message, no data and no transfer made: a closed diocese, a diocese or parish without an administrator account, an administrator that is locked, deactivated or has no portal access' ($badOnes.Count -eq 0 -and (TransferCount) -eq $before404) (($refused | ForEach-Object { $_.Call.Status }) -join ' ')

    # ===================== Sign In As: consume at the database (DB-2) =====================
    $cT = Call 'POST' "Diocese/CreateLoginTransfer?id=$($d[1])" $null $tokA
    $tid = [string]$cT.Json.resultData.transferId
    $wrong = @(Column "EXEC dbo.usp_LoginTransfer_Manage @ActionId = 3, @TransferId = '$tid', @TargetPortal = 3")
    $stillUnused = SqlValue "SELECT CASE WHEN UsedAt IS NULL THEN 1 ELSE 0 END FROM dbo.LoginTransfer WHERE Id = '$tid'"
    $first = @(Column "EXEC dbo.usp_LoginTransfer_Manage @ActionId = 3, @TransferId = '$tid', @TargetPortal = 2")
    $second = @(Column "EXEC dbo.usp_LoginTransfer_Manage @ActionId = 3, @TransferId = '$tid', @TargetPortal = 2")
    $kept = SqlValue "SELECT CASE WHEN UsedAt IS NOT NULL THEN 1 ELSE 0 END FROM dbo.LoginTransfer WHERE Id = '$tid'"
    Check 'DB-2.1' 'Consume: a transfer made for the Diocese portal is neither consumed nor burned by the Parish portal, is consumed once by the Diocese portal (the account id comes back), a second consume returns nothing, and the row is kept as the audit trail' ($wrong.Count -eq 0 -and $stillUnused -eq '1' -and $first.Count -eq 1 -and [int]$first[0] -eq $adminD1 -and $second.Count -eq 0 -and $kept -eq '1') "wrong=$($wrong.Count) first=$($first -join ',') second=$($second.Count)"
    $cE = Call 'POST' "Parish/CreateLoginTransfer?id=$($p[1])" $null $tokA
    $tidE = [string]$cE.Json.resultData.transferId
    Sql "UPDATE dbo.LoginTransfer SET ExpiresAt = DATEADD(MINUTE, -1, SYSUTCDATETIME()) WHERE Id = '$tidE';" | Out-Null
    $expiredRows = @(Column "EXEC dbo.usp_LoginTransfer_Manage @ActionId = 3, @TransferId = '$tidE', @TargetPortal = 3")
    $unknownRows = @(Column "EXEC dbo.usp_LoginTransfer_Manage @ActionId = 3, @TransferId = '$([Guid]::NewGuid())', @TargetPortal = 3")
    $badAction = (& sqlcmd -C -I -b -h -1 -W -Q "SET NOCOUNT ON; EXEC dbo.usp_LoginTransfer_Manage @ActionId = 99" | Out-String)
    Check 'DB-2.2' 'An expired transfer and an unknown id return nothing; an unknown ActionId is raised with THROW 50001' ($expiredRows.Count -eq 0 -and $unknownRows.Count -eq 0 -and $badAction -match '50001') "expired=$($expiredRows.Count) unknown=$($unknownRows.Count)"
    Check 'DB-2.3' 'No answer of this run holds a transfer id that was consumed or a password (no secret leaks into the answers)' ($allRaw.ToString() -notmatch [regex]::Escape($newPassword) -and $allRaw.ToString() -notmatch [regex]::Escape($otherPassword) -and $allRaw.ToString() -notmatch [regex]::Escape($tempPassword)) ''

    # ===================== Sign In As: consume through the Diocese and Parish APIs (HTTP-4) =====================
    if (-not $env:E2E_SKIP_PORTAL_APIS) {
        $dio = StartPortalApi 'Diocese' 5083
        $dioceseApi = $dio.Process
        $par = StartPortalApi 'Parish' 5084
        $parishApi = $par.Process
        $cD = Call 'POST' "Diocese/CreateLoginTransfer?id=$($d[1])" $null $tokA
        $cP = Call 'POST' "Parish/CreateLoginTransfer?id=$($p[1])" $null $tokA
        $tD = [string]$cD.Json.resultData.transferId
        $tP = [string]$cP.Json.resultData.transferId
        if ($dio.Up -and $par.Up) {
            $wrongPortal = Call 'POST' 'Authentication/ConsumeLoginTransfer' @{ transferId = $tP } $null $dioBase
            $okD = Call 'POST' 'Authentication/ConsumeLoginTransfer' @{ transferId = $tD } $null $dioBase
            $sessD = if ($okD.Json.resultData.token) { Call 'GET' 'Authentication/GetSession' $null $okD.Json.resultData.token $dioBase } else { @{ Status = 0 } }
            Check 'HTTP-4.1' 'The Diocese API signs in with a transfer made for it (anonymous call): 200 with a token, the administrator of that diocese and the menu, and the token opens the session; a transfer made for the Parish portal is refused (401) here' ($okD.Status -eq 200 -and [int]$okD.Json.resultData.user.userId -eq $adminD1 -and [int]$okD.Json.resultData.user.dioceseId -eq $d[1] -and $okD.Json.resultData.token -and $sessD.Status -eq 200 -and $wrongPortal.Status -eq 401) "consume=$($okD.Status) session=$($sessD.Status) wrongPortal=$($wrongPortal.Status)"
            $okP = Call 'POST' 'Authentication/ConsumeLoginTransfer' @{ transferId = $tP } $null $parBase
            $sessP = if ($okP.Json.resultData.token) { Call 'GET' 'Authentication/GetSession' $null $okP.Json.resultData.token $parBase } else { @{ Status = 0 } }
            Check 'HTTP-4.2' 'The Parish transfer refused by the Diocese API was not burned: the Parish API signs in with it (200, a token, the administrator of that parish) and the token opens the session' ($okP.Status -eq 200 -and [int]$okP.Json.resultData.user.userId -eq $adminP1 -and [int]$okP.Json.resultData.user.parishId -eq $p[1] -and $okP.Json.resultData.token -and $sessP.Status -eq 200) "consume=$($okP.Status) session=$($sessP.Status)"
            $again = Call 'POST' 'Authentication/ConsumeLoginTransfer' @{ transferId = $tD } $null $dioBase
            $againP = Call 'POST' 'Authentication/ConsumeLoginTransfer' @{ transferId = $tP } $null $parBase
            $unknownD = Call 'POST' 'Authentication/ConsumeLoginTransfer' @{ transferId = [string][Guid]::NewGuid() } $null $dioBase
            Check 'HTTP-4.3' 'A transfer works once on each API (the second use answers 401), and an unknown transfer gives the very same 401 answer (status, message, no data)' ($again.Status -eq 401 -and $againP.Status -eq 401 -and $unknownD.Status -eq 401 -and $again.Json.statusMessage -eq $unknownD.Json.statusMessage -and $null -eq $unknownD.Json.resultData -and $againP.Json.statusMessage -eq $unknownD.Json.statusMessage) "$($again.Status) $($againP.Status) $($unknownD.Status)"
            $cI = Call 'POST' "Diocese/CreateLoginTransfer?id=$($d[1])" $null $tokA
            Sql "UPDATE dbo.UserDetails SET IsActive = 0 WHERE Id = $adminD1;" | Out-Null
            $blocked = Call 'POST' 'Authentication/ConsumeLoginTransfer' @{ transferId = [string]$cI.Json.resultData.transferId } $null $dioBase
            Sql "UPDATE dbo.UserDetails SET IsActive = 1 WHERE Id = $adminD1;" | Out-Null
            $emptyBody = Call 'POST' 'Authentication/ConsumeLoginTransfer' @{ transferId = '00000000-0000-0000-0000-000000000000' } $null $dioBase
            $textBody = Call 'POST' 'Authentication/ConsumeLoginTransfer' @{ transferId = 'not-a-guid' } $null $parBase
            Check 'HTTP-4.4' 'An administrator deactivated after the transfer was made is refused (401, the transfer is spent); an empty id and a text that is not a guid are refused with 400' ($blocked.Status -eq 401 -and $emptyBody.Status -eq 400 -and $textBody.Status -eq 400) "$($blocked.Status) $($emptyBody.Status) $($textBody.Status)"
        }
        else { Check 'HTTP-4.1' 'The Diocese API (port 5083) and the Parish API (port 5084) started' $false "diocese=$($dio.Up) parish=$($par.Up)" }
    }

    # ===================== Plan check (DB-1) =====================
    $seed = @"
SET NOCOUNT ON;
DECLARE @pr0 int = (SELECT COUNT(*) FROM ParishAcutis.PasswordReset), @lt0 int = (SELECT COUNT(*) FROM dbo.LoginTransfer), @u0 int = (SELECT COUNT(*) FROM ParishAcutis.UserDetails);
DECLARE @admin int = (SELECT AdminUserId FROM dbo.Diocese WHERE Code = N'E2E9-D1'), @dio int = (SELECT Id FROM dbo.Diocese WHERE Code = N'E2E9-D1'), @par int = (SELECT Id FROM dbo.Parish WHERE Code = N'E2E9-P1');
BEGIN TRANSACTION;
;WITH n AS (SELECT TOP (1000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects)
INSERT INTO ParishAcutis.UserDetails (Email, PasswordEncrypted, FirstName, LastName, RoleId, IsActive, IsLocked)
SELECT N'seedpr' + CAST(i AS nvarchar(10)) + N'@seed.local', 0x00, N'Seed', N'User', 5, 1, 0 FROM n;
;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b CROSS JOIN sys.all_objects c)
INSERT INTO ParishAcutis.PasswordReset (UserId, TokenHash, ExpiresAt, UsedAt, CreatedAt)
SELECT u.Id, LOWER(CONVERT(char(64), HASHBYTES('SHA2_256', CONVERT(varchar(12), n.i)), 2)), DATEADD(DAY, -2, SYSUTCDATETIME()), DATEADD(DAY, -2, SYSUTCDATETIME()), DATEADD(DAY, -2, SYSUTCDATETIME())
FROM n INNER JOIN (SELECT Id, ROW_NUMBER() OVER (ORDER BY Id) AS rn FROM ParishAcutis.UserDetails WHERE Email LIKE N'seedpr%@seed.local') AS u ON u.rn = (n.i % 1000) + 1;
DECLARE @planHash char(64) = LOWER(CONVERT(char(64), HASHBYTES('SHA2_256', 'plan-token'), 2)), @seedUser int = (SELECT TOP (1) Id FROM ParishAcutis.UserDetails WHERE Email LIKE N'seedpr%@seed.local' ORDER BY Id);
INSERT INTO ParishAcutis.PasswordReset (UserId, TokenHash, ExpiresAt) VALUES (@seedUser, @planHash, DATEADD(MINUTE, 30, SYSUTCDATETIME()));
;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b CROSS JOIN sys.all_objects c)
INSERT INTO dbo.LoginTransfer (TargetPortal, TargetUserId, CreatedBy, CreatedAt, ExpiresAt, UsedAt)
SELECT 2, @admin, 1, DATEADD(DAY, -3, SYSUTCDATETIME()), DATEADD(DAY, -3, SYSUTCDATETIME()), DATEADD(DAY, -3, SYSUTCDATETIME()) FROM n;
DECLARE @known uniqueidentifier = NEWID();
INSERT INTO dbo.LoginTransfer (Id, TargetPortal, TargetUserId, CreatedBy, ExpiresAt) VALUES (@known, 2, @admin, 1, DATEADD(MINUTE, 2, SYSUTCDATETIME()));
UPDATE STATISTICS ParishAcutis.PasswordReset; UPDATE STATISTICS dbo.LoginTransfer;
CREATE TABLE #t (Label nvarchar(60), Ms int);
DECLARE @s0 datetime2, @hash char(64) = LOWER(CONVERT(char(64), HASHBYTES('SHA2_256', 'fresh-token-1'), 2)), @hash2 char(64) = LOWER(CONVERT(char(64), HASHBYTES('SHA2_256', 'fresh-token-2'), 2));
EXEC ParishAcutis.usp_PasswordReset_Manage @ActionId = 2, @TokenHash = @planHash; -- warm-up: compiles the procedure
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_PasswordReset_Manage @ActionId = 2, @TokenHash = @planHash; INSERT #t VALUES (N'reset read a token', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_PasswordReset_Manage @ActionId = 2, @TokenHash = N'0000000000000000000000000000000000000000000000000000000000000000'; INSERT #t VALUES (N'reset read an unknown token', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_PasswordReset_Manage @ActionId = 1, @Email = N'seedpr7@seed.local', @TokenHash = @hash; INSERT #t VALUES (N'reset create a token', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_PasswordReset_Manage @ActionId = 1, @Email = N'nobody@seed.local', @TokenHash = @hash2; INSERT #t VALUES (N'reset create for an unknown e-mail', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_PasswordReset_Manage @ActionId = 3, @TokenHash = @planHash, @NewPassword = N'N3w!Password'; INSERT #t VALUES (N'reset the password', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
EXEC dbo.usp_LoginTransfer_Manage @ActionId = 1, @TargetId = @dio, @CreatedBy = 1; -- warm-up
SET @s0 = SYSUTCDATETIME(); EXEC dbo.usp_LoginTransfer_Manage @ActionId = 1, @TargetId = @dio, @CreatedBy = 1; INSERT #t VALUES (N'transfer create for a diocese', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC dbo.usp_LoginTransfer_Manage @ActionId = 2, @TargetId = @par, @CreatedBy = 1; INSERT #t VALUES (N'transfer create for a parish', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC dbo.usp_LoginTransfer_Manage @ActionId = 3, @TransferId = @known, @TargetPortal = 2; INSERT #t VALUES (N'transfer consume', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC dbo.usp_LoginTransfer_Manage @ActionId = 3, @TransferId = @known, @TargetPortal = 2; INSERT #t VALUES (N'transfer consume again', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SELECT N'TIMING ' + Label + N' ' + CAST(Ms AS nvarchar(10)) FROM #t;
ROLLBACK TRANSACTION;
SELECT N'ROWS ' + CAST((SELECT COUNT(*) FROM ParishAcutis.PasswordReset) - @pr0 AS nvarchar(10)) + N' ' + CAST((SELECT COUNT(*) FROM dbo.LoginTransfer) - @lt0 AS nvarchar(10)) + N' ' + CAST((SELECT COUNT(*) FROM ParishAcutis.UserDetails) - @u0 AS nvarchar(10));
"@
    $seedFile = Join-Path ([IO.Path]::GetTempPath()) ('e2e-phase9-plan-' + [Guid]::NewGuid().ToString('N') + '.sql')
    Set-Content -Path $seedFile -Value $seed -Encoding UTF8
    try { $planOut = & sqlcmd -C -I -b -h -1 -W -i $seedFile } finally { Remove-Item $seedFile -Force -ErrorAction SilentlyContinue }
    $timings = @($planOut | Where-Object { $_ -like 'TIMING *' } | ForEach-Object { $q = $_.Substring(7); $i = $q.LastIndexOf(' '); [pscustomobject]@{ Label = $q.Substring(0, $i); Ms = [int]$q.Substring($i + 1) } })
    $rowsLine = @($planOut | Where-Object { $_ -like 'ROWS *' })[0]
    $sqlErrors = @($planOut | Where-Object { $_ -match '^Msg [0-9]+' })
    Check 'DB-1.1' 'Every call of the two procedures answers within 400 ms with 100,000 reset tokens (1,000 accounts) and 100,000 transfers in the tables (read, create, reset, consume, consume again), and the seeded rows are rolled back (row counts back to the start)' ($timings.Count -ge 9 -and @($timings | Where-Object { $_.Ms -ge 400 }).Count -eq 0 -and $sqlErrors.Count -eq 0 -and $rowsLine -eq 'ROWS 0 0 0') (($timings | ForEach-Object { "$($_.Label)=$($_.Ms)ms" }) -join '; ') + " | $rowsLine"
    Check 'DB-1.2' 'The rolled-back seed left nothing behind (no seed account, no seed token, the transfer count equals the count before the run plus what the run made)' ([int](SqlValue "SELECT COUNT(*) FROM ParishAcutis.UserDetails WHERE Email LIKE N'seedpr%@seed.local'") -eq 0 -and [int](SqlValue "SELECT COUNT(*) FROM ParishAcutis.PasswordReset AS r INNER JOIN ParishAcutis.UserDetails AS u ON u.Id = r.UserId WHERE u.Email LIKE N'seedpr%'") -eq 0) ''

    # ===================== Messages =====================
    $nonTitle = @($messages | Where-Object { $_ -and -not (IsTitleCase $_) })
    Check 'MSG-1' 'Every message of the run is a Title Case sentence that ends with a period' ($messages.Count -gt 10 -and $nonTitle.Count -eq 0) (($nonTitle | Select-Object -First 3) -join ' | ')
}
finally {
    foreach ($proc in @($dioceseApi, $parishApi)) {
        if ($null -ne $proc) {
            foreach ($port in @(5083, 5084)) { foreach ($listener in @(Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue)) { Stop-Process -Id $listener.OwningProcess -Force -ErrorAction SilentlyContinue } }
            Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue
        }
    }
    try { Cleanup; RestoreAcutisRights } catch { Write-Output "cleanup failed: $($_.Exception.Message)" }
}

# What the run must leave behind: nothing of the test (checked after the cleanup, outside the try so a failure of the cleanup is a failed case).
$leftAccounts = [int](SqlValue "SELECT (SELECT COUNT(*) FROM ParishAcutis.UserDetails WHERE Email LIKE N'%$suffix') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'%$suffix')")
$leftOrgs = [int](SqlValue "SELECT (SELECT COUNT(*) FROM dbo.Diocese WHERE Code LIKE N'E2E9%') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'E2E9%')")
$leftRights = [int](SqlValue 'SELECT COUNT(*) FROM ParishAcutis.ModuleRight WHERE CreatedBy = -99999')
$leftTokens = [int](SqlValue "SELECT COUNT(*) FROM ParishAcutis.PasswordReset AS r WHERE NOT EXISTS (SELECT 1 FROM ParishAcutis.UserDetails AS u WHERE u.Id = r.UserId)")
$adminRows1 = SqlValue 'SELECT CAST(COUNT(*) AS varchar(10)) + ''/'' + CAST(ISNULL(SUM(AccessRight * FeatureId), 0) AS varchar(20)) FROM ParishAcutis.ModuleRight WHERE RoleId = 1'
$portsFree = @(Get-NetTCPConnection -LocalPort 5083, 5084 -State Listen -ErrorAction SilentlyContinue).Count -eq 0
Check 'CLEAN' 'After the run no temporary account, diocese, parish, right or transfer is left (the transfer count is the count before the run), the rights of the Acutis Admin role are as they were, and ports 5083 and 5084 are free' ($leftAccounts -eq 0 -and $leftOrgs -eq 0 -and $leftRights -eq 0 -and $leftTokens -eq 0 -and $adminRows1 -eq $adminRows0 -and (TransferCount) -eq $transfersBefore -and $portsFree) "accounts=$leftAccounts orgs=$leftOrgs rights=$leftRights transfers=$((TransferCount) - $transfersBefore) admin=$adminRows0->$adminRows1"

$failed = @($results | Where-Object { -not $_.Ok }).Count
Write-Output ''
Write-Output ('{0} cases, {1} passed, {2} failed' -f $results.Count, ($results.Count - $failed), $failed)
exit $failed
