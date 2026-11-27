# End-to-end checks of Diocese phase 11 steps D11-A to D11-H: the guarded forwarder to the legacy OptionC Diocese API (LegacyDioceseController) and
# the menu rows of script 142, the pages' legacy calls, the notifications to parishes of script 146, and the diocese link of script 152 (owner decision O15: the link is a dbo.Diocese row, not a
# setting; corrected 2026-11-20 by script 154: it is set only by SQL, the Acutis API and form no longer take it), against the real Diocese API and the database that
# scripts 001 to 154 were applied to. The link is set here with SQL UPDATE dbo.Diocese, as the administrator does; nothing calls the ParishAcutis API.
# The legacy API is replaced by fake-legacy-api.js (node), which checks the token the way the legacy API does and records what it receives, so the
# whole chain (our sign-in, the allow-list, the menu right, the diocese link, the signed legacy token, the forwarded request and answer) is tested
# without the real legacy system and without its key.
# Usage (nothing may listen on the API port; the script starts the Diocese API itself, because the legacy address and signing key must be in its environment):
#   dotnet build Source\Backend\CatholicConnect.slnx
#   powershell -File e2e-phase11-legacy.ps1 [-UseUserSecrets] [-SqlServer .\SQLEXPRESS] [-Database optionccom_parish_local] [-ApiPort 5083] [-LegacyPort 5399]
# No password or key is written to a file or printed: the account passwords and the signing key are random, live in this process (and the
# environment of the processes it starts) and die with it. Method as e2e-phase8.ps1: two fictional dioceses (name starting "E2E Phase11"), accounts
# ending @e2e.catholicconnect.local, every case through the real API, a guarded cleanup in `finally`, the counts compared with the start.
param(
    [string]$SqlServer = '.\SQLEXPRESS',
    [string]$Database = 'optionccom_parish_local',
    [switch]$UseUserSecrets,
    [int]$ApiPort = 5083,
    [int]$LegacyPort = 5399
)

$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$domain = '@e2e.catholicconnect.local'
$dioceseA = 'E2E Phase11 Diocese A'
$dioceseB = 'E2E Phase11 Diocese B'
$BaseUrl = "http://localhost:$ApiPort"
$apiProject = Join-Path $repo 'Source\Backend\src\Services\Diocese\CatholicConnect.Diocese.API'

#region Database access
$sqlArguments = @('-S', $SqlServer, '-d', $Database, '-C', '-I', '-b', '-W', '-h', '-1', '-s', '|')
if ($UseUserSecrets)
{
    $line = (dotnet user-secrets list --project $apiProject) | Where-Object { $_ -like 'ConnectionStrings:ConnString*' } | Select-Object -First 1
    if (-not $line) { throw 'ConnectionStrings:ConnString is not in the user-secrets of the Diocese API project.' }
    $parts = @{}
    foreach ($pair in $line.Substring($line.IndexOf('=') + 1).Trim().Split(';')) { if ($pair -match '^\s*([^=]+)=(.*)$') { $parts[$Matches[1].Trim().ToLower()] = $Matches[2].Trim() } }
    $server = $parts['server']; if (-not $server) { $server = $parts['data source'] }
    $db = $parts['database']; if (-not $db) { $db = $parts['initial catalog'] }
    $user = $parts['user id']; if (-not $user) { $user = $parts['uid'] }
    $env:SQLCMDPASSWORD = $parts['password']; if (-not $env:SQLCMDPASSWORD) { $env:SQLCMDPASSWORD = $parts['pwd'] }
    $sqlArguments = @('-S', $server, '-U', $user, '-d', $db, '-C', '-I', '-b', '-W', '-h', '-1', '-s', '|')
}
else
{
    $sqlArguments += '-E'
}

function Invoke-Sql([string]$query)
{
    $output = & sqlcmd @sqlArguments -Q "SET NOCOUNT ON; $query"
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $output" }
    return $output
}

function Get-One([string]$query) { $first = Invoke-Sql $query | Select-Object -First 1; return "$first".Trim() }
#endregion

#region Helpers
$results = New-Object System.Collections.Generic.List[object]
function Add-Case([string]$id, [string]$case, [string]$expected, [string]$actual, [bool]$pass)
{
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Expected = $expected; Actual = $actual; Status = $(if ($pass) { 'Pass' } else { 'Fail' }) })
}

function New-Secret { return ('Aa1!' + [guid]::NewGuid().ToString('N').Substring(0, 16)) }

function Invoke-Raw([string]$method, [string]$path, [string]$token, [string]$contentType = '', [byte[]]$body = $null, [hashtable]$extraHeaders = @{})
{
    $request = [System.Net.HttpWebRequest]::Create("$BaseUrl$path")
    $request.Method = $method
    $request.AllowAutoRedirect = $false
    if ($token) { $request.Headers['Authorization'] = "Bearer $token" }
    foreach ($k in $extraHeaders.Keys) { if ($k -eq 'Referer') { $request.Referer = $extraHeaders[$k] } else { $request.Headers[$k] = $extraHeaders[$k] } }
    if ($null -ne $body)
    {
        $request.ContentType = $contentType
        $request.ContentLength = $body.Length
        $stream = $request.GetRequestStream(); $stream.Write($body, 0, $body.Length); $stream.Close()
    }
    try { $response = $request.GetResponse() } catch [System.Net.WebException] { $response = $_.Exception.Response; if (-not $response) { throw } }
    $memory = New-Object System.IO.MemoryStream
    $response.GetResponseStream().CopyTo($memory)
    $bytes = $memory.ToArray()
    $text = [System.Text.Encoding]::UTF8.GetString($bytes)
    $parsed = $null
    if ($response.ContentType -like 'application/json*') { try { $parsed = $text | ConvertFrom-Json } catch { $parsed = $null } }
    $answer = [pscustomobject]@{ Status = [int]$response.StatusCode; ContentType = $response.ContentType; Bytes = $bytes; Text = $text; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); SetCookie = $response.Headers['Set-Cookie']; NoSniff = $response.Headers['X-Content-Type-Options']; Csp = $response.Headers['Content-Security-Policy']; Disposition = $response.Headers['Content-Disposition']; PoweredBy = $response.Headers['X-Powered-By'] }
    $response.Close()
    return $answer
}

function Invoke-Json([string]$method, [string]$path, [string]$token, $body = $null)
{
    if ($null -eq $body) { return Invoke-Raw $method $path $token }
    return Invoke-Raw $method $path $token 'application/json; charset=utf-8' ([System.Text.Encoding]::UTF8.GetBytes(($body | ConvertTo-Json -Compress -Depth 6)))
}

function Get-Token([string]$email, [string]$password)
{
    $answer = Invoke-Json 'POST' '/api/v1/Authentication/SignIn' $null @{ email = $email; password = $password }
    if ($answer.Status -ne 200) { return $null }
    return [string]$answer.Body.resultData.token
}

function New-Account([int]$dioceseId, [string]$name, [int]$role, [string]$secret)
{
    $env:E2E_SECRET = $secret
    $id = Get-One "DECLARE @p varbinary(512); EXEC dbo.usp_Password_Encrypt @Password = N'`$(E2E_SECRET)', @PasswordEncrypted = @p OUTPUT; INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess) VALUES ($dioceseId, N'$name$domain', @p, N'E2e$name', N'Phase11', $role, 1, 0, 1); SELECT SCOPE_IDENTITY();"
    Remove-Item Env:E2E_SECRET
    return [int]$id
}

function Set-Right([int]$dioceseId, [int]$role, [int]$feature, [int]$value)
{
    Invoke-Sql "IF EXISTS (SELECT 1 FROM Diocese.ModuleRight WHERE DioceseId = $dioceseId AND RoleId = $role AND FeatureId = $feature) UPDATE Diocese.ModuleRight SET AccessRight = $value WHERE DioceseId = $dioceseId AND RoleId = $role AND FeatureId = $feature ELSE INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight) VALUES ($dioceseId, $role, $feature, $value)" | Out-Null
}

function Get-Counts
{
    return Get-One "SELECT CONCAT((SELECT COUNT(*) FROM dbo.Diocese), '/', (SELECT COUNT(*) FROM dbo.UserDetails), '/', (SELECT COUNT(*) FROM dbo.Role), '/', (SELECT COUNT(*) FROM Diocese.ModuleRight), '/', (SELECT COUNT(*) FROM dbo.UserRole), '/', (SELECT COUNT(*) FROM Diocese.ModuleFeature), '/', (SELECT COUNT(*) FROM ParishAcutis.DioceseDefaultRight))"
}

function Remove-E2eData
{
    Invoke-Sql @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @d TABLE (Id int PRIMARY KEY);
INSERT INTO @d SELECT Id FROM dbo.Diocese WHERE Name LIKE N'E2E Phase11%';
DECLARE @u TABLE (Id int PRIMARY KEY);
INSERT INTO @u SELECT Id FROM dbo.UserDetails WHERE Email LIKE N'%$domain';
IF EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id IN (SELECT Id FROM @u) AND ISNULL(DioceseId, 0) NOT IN (SELECT Id FROM @d))
    THROW 50001, 'Guard: an e2e account belongs to a diocese that is not an e2e diocese; nothing was removed.', 1;
IF EXISTS (SELECT 1 FROM dbo.UserDetails WHERE ISNULL(DioceseId, 0) IN (SELECT Id FROM @d) AND Id NOT IN (SELECT Id FROM @u))
    THROW 50002, 'Guard: an e2e diocese has an account that is not an e2e account; nothing was removed.', 1;
UPDATE dbo.UserDetails SET CreatedBy = NULL, UpdatedBy = NULL WHERE Id IN (SELECT Id FROM @u);
UPDATE dbo.Diocese SET CreatedBy = NULL, UpdatedBy = NULL, BishopId = NULL, BishopSecretaryId = NULL, VicarGeneralId = NULL, AdministratorId = NULL WHERE Id IN (SELECT Id FROM @d);
UPDATE dbo.Role SET CreatedBy = NULL, UpdatedBy = NULL WHERE DioceseId IN (SELECT Id FROM @d);
DELETE FROM Diocese.PasswordReset WHERE UserId IN (SELECT Id FROM @u);
DELETE FROM Diocese.Person WHERE UserId IN (SELECT Id FROM @u) OR DioceseId IN (SELECT Id FROM @d);
DELETE FROM dbo.UserRole WHERE UserId IN (SELECT Id FROM @u);
DELETE FROM Diocese.ModuleRight WHERE DioceseId IN (SELECT Id FROM @d);
DELETE FROM dbo.UserDetails WHERE Id IN (SELECT Id FROM @u);
DELETE FROM dbo.Role WHERE DioceseId IN (SELECT Id FROM @d);
DELETE FROM dbo.Diocese WHERE Id IN (SELECT Id FROM @d);
COMMIT TRANSACTION;
"@ | Out-Null
}

function Read-LegacyLog
{
    if (-not (Test-Path $legacyLog)) { return @() }
    return @(Get-Content $legacyLog | Where-Object { $_ } | ForEach-Object { $_ | ConvertFrom-Json })
}

function Wait-Port([int]$port, [int]$seconds)
{
    for ($i = 0; $i -lt $seconds * 4; $i++)
    {
        $client = New-Object System.Net.Sockets.TcpClient
        try { $client.Connect('127.0.0.1', $port); $client.Close(); return $true } catch { Start-Sleep -Milliseconds 250 } finally { $client.Dispose() }
    }
    return $false
}
#endregion

$baseline = $null
$apiProcess = $null; $legacyProcess = $null
$legacyLog = Join-Path ([System.IO.Path]::GetTempPath()) ("e2e-phase11-legacy-" + [guid]::NewGuid().ToString('N') + '.jsonl')
$signingKey = [guid]::NewGuid().ToString('N') + [guid]::NewGuid().ToString('N')
$syncSigningKey = [guid]::NewGuid().ToString('N') + [guid]::NewGuid().ToString('N')
try
{
    if (Wait-Port $ApiPort 0) { throw "Port $ApiPort is in use: stop the Diocese API first (this script starts it with the legacy settings)." }
    $baseline = Get-Counts
    Remove-E2eData

    #region Database: script 142
    $tree = Get-One "SELECT STRING_AGG(CONCAT(Id, ':', ISNULL(ParentId, 0), ':', Kind, ':', IsActive), ',') WITHIN GROUP (ORDER BY SortOrder, Id) FROM Diocese.ModuleFeature WHERE Id <= 58"
    $expectedTree = '1:0:1:1,7:0:0:1,8:0:1:1,45:0:1:1,9:0:1:1,10:0:1:1,11:0:1:1,12:0:1:1,46:0:1:1,47:46:2:1,48:46:2:1,49:46:2:1,13:0:1:1,14:13:2:1,15:13:2:1,16:13:2:1,43:13:2:1,17:13:2:1,33:13:2:1,18:0:1:1,50:18:2:1,19:18:2:1,20:18:2:1,21:18:2:1,22:18:2:1,39:18:2:1,41:18:2:1,4:0:0:1,5:0:1:1,6:0:1:1,51:0:1:1,52:0:1:1,2:0:0:1,53:0:1:1,54:0:1:1,55:0:1:1,3:0:1:1,40:0:1:1,56:0:1:0,35:0:1:1,36:0:1:1,57:0:1:1,23:0:0:1,24:0:1:1,25:24:2:1,26:24:2:1,27:24:2:1,28:24:2:1,29:24:2:1,30:24:2:1,31:0:1:1,42:31:2:1,32:31:2:1,37:31:2:1,44:31:2:1,58:0:1:1,34:0:0:0'
    Add-Case 'DB-1' 'Script 142: the Diocese menu tree (id, parent, kind, active) is the owner''s structure of 2026-11-19' 'the 57 rows of the plan' "$(($tree -split ',').Count) rows, $(if ($tree -eq $expectedTree) { 'same tree' } else { 'DIFFERENT: ' + $tree })" ($tree -eq $expectedTree)
    $template = Get-One "SELECT CONCAT((SELECT COUNT(*) FROM ParishAcutis.DioceseDefaultRight WHERE RoleId = 1 AND FeatureId IN (45, 47, 48, 49, 51, 52, 53, 54, 55, 56, 57, 58) AND AccessRight = 1), '/', (SELECT COUNT(*) FROM ParishAcutis.DioceseDefaultRight AS m JOIN ParishAcutis.DioceseDefaultRight AS c ON c.RoleId = m.RoleId AND c.FeatureId = 19 AND c.AccessRight = m.AccessRight WHERE m.FeatureId = 50), '/', (SELECT COUNT(*) FROM ParishAcutis.DioceseDefaultRight WHERE FeatureId = 19))"
    $tp = $template -split '/'
    Add-Case 'DB-2' 'Script 142: the new-diocese template gives role 1 Read/Write on the 12 school rows, and 50 Ministries the right of 19 Council for every role' '12 / n / n' $template (($tp[0] -eq '12') -and ($tp[1] -eq $tp[2]))
    #endregion

    #region Fictional dioceses, accounts and rights
    $secretAdmin = New-Secret; $secretAdminB = New-Secret
    $env:AdminPassword = $secretAdmin
    $env:DioceseName = $dioceseA; $env:AdminEmail = "admin$domain"; $env:AdminFirstName = 'E2eAdmin'; $env:AdminLastName = 'Phase11'
    & sqlcmd @sqlArguments -i (Join-Path $repo 'Source\Database\1.GoLiveScript\001_dbo_FirstDioceseAdministrator.sql') | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'The go-live script failed for diocese A.' }
    $env:AdminPassword = $secretAdminB; $env:DioceseName = $dioceseB; $env:AdminEmail = "adminb$domain"; $env:AdminFirstName = 'E2eAdminB'
    & sqlcmd @sqlArguments -i (Join-Path $repo 'Source\Database\1.GoLiveScript\001_dbo_FirstDioceseAdministrator.sql') | Out-Null
    $goLiveExit = $LASTEXITCODE
    Remove-Item Env:AdminPassword, Env:DioceseName, Env:AdminEmail, Env:AdminFirstName, Env:AdminLastName
    if ($goLiveExit -ne 0) { throw 'The go-live script failed for diocese B.' }
    $dA = [int](Get-One "SELECT Id FROM dbo.Diocese WHERE Name = N'$dioceseA'")
    $dB = [int](Get-One "SELECT Id FROM dbo.Diocese WHERE Name = N'$dioceseB'")
    $adminRights = Get-One "SELECT COUNT(*) FROM Diocese.ModuleRight WHERE DioceseId = $dA AND RoleId = 1 AND FeatureId IN (45, 47, 48, 49, 50, 51, 52, 53, 54, 55, 56, 57, 58) AND AccessRight = 1"
    Add-Case 'DB-3' 'A diocese created after script 142 gives its first administrator Read/Write on the 13 new rows' '13' $adminRights ($adminRights -eq '13')
    # Staff (role 7) of diocese A: no right on Catholic Schools (47), Read Only on School Group List (53).
    Set-Right $dA 7 53 2
    $secretStaff = New-Secret
    $null = New-Account $dA 'staff' 7 $secretStaff
    #endregion

    #region Link diocese A in the database (owner decision O17, script 156: dbo.LegacyDioceseXref; the administrator's own legacy login 900 in dbo.LegacyUserXref, as
    # 1.GoLiveScript/004 or CreateDiocese stores it); diocese B stays unlinked; every other account of A gets its own login from the (fake) SyncUser on first use
    Invoke-Sql "INSERT INTO dbo.LegacyDioceseXref (DioceseId, LegacyDioceseId) VALUES ($dA, 77); INSERT INTO dbo.LegacyUserXref (UserId, LegacyDioceseId, LegacySiteLoginId) SELECT Id, 77, 900 FROM dbo.UserDetails WHERE Email = N'admin$domain' AND IsDeleted = 0;" | Out-Null
    $link = Get-One "SELECT CONCAT(ISNULL((SELECT LegacyDioceseId FROM dbo.LegacyDioceseXref WHERE DioceseId = $dA), 0), '/', ISNULL((SELECT x.LegacySiteLoginId FROM dbo.LegacyUserXref AS x INNER JOIN dbo.UserDetails AS u ON u.Id = x.UserId WHERE u.Email = N'admin$domain'), 0), ' ', ISNULL((SELECT LegacyDioceseId FROM dbo.LegacyDioceseXref WHERE DioceseId = $dB), 0))"
    Add-Case 'DB-4' 'Script 156: diocese A is linked to legacy diocese 77 and its administrator to the own legacy login 900; diocese B is not linked' '77/900 0' $link ($link -eq '77/900 0')
    #endregion

    #region Start the fake legacy API and the Diocese API with the legacy address and key (no diocese link in the settings)
    $env:FAKE_LEGACY_KEY = $signingKey
    $env:FAKE_LEGACY_SYNC_KEY = $syncSigningKey
    $legacyProcess = Start-Process node -ArgumentList @((Join-Path $PSScriptRoot 'fake-legacy-api.js'), $LegacyPort, $legacyLog) -PassThru -WindowStyle Hidden
    Remove-Item Env:FAKE_LEGACY_KEY, Env:FAKE_LEGACY_SYNC_KEY
    if (-not (Wait-Port $LegacyPort 15)) { throw 'The fake legacy API did not start.' }
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:ASPNETCORE_URLS = $BaseUrl
    $env:LegacyDioceseApi__BaseUrl = "http://127.0.0.1:$LegacyPort"
    $env:LegacyDioceseApi__SigningKey = $signingKey
    $env:LegacyDioceseApi__SyncSigningKey = $syncSigningKey
    $env:LegacyDioceseApi__QueueIntervalSeconds = '1'
    $env:LegacyDioceseApi__RemovedUsersSweepMinutes = '1'
    $apiExe = Join-Path $apiProject 'bin\Debug\net10.0\CatholicConnect.Diocese.API.exe'
    if (-not (Test-Path $apiExe)) { throw 'Build the solution first (the API executable is missing).' }
    $apiProcess = Start-Process $apiExe -WorkingDirectory $apiProject -PassThru -WindowStyle Hidden
    Remove-Item Env:LegacyDioceseApi__SigningKey, Env:LegacyDioceseApi__SyncSigningKey, Env:LegacyDioceseApi__QueueIntervalSeconds, Env:LegacyDioceseApi__RemovedUsersSweepMinutes
    if (-not (Wait-Port $ApiPort 90)) { throw 'The Diocese API did not start.' }
    Start-Sleep -Seconds 2
    #endregion

    $admin = Get-Token "admin$domain" $secretAdmin
    $adminB = Get-Token "adminb$domain" $secretAdminB
    $staff = Get-Token "staff$domain" $secretStaff
    Add-Case 'SET-1' 'Two fictional dioceses and three accounts exist and sign in' '3 tokens' "tokens: $([int][bool]$admin + [int][bool]$adminB + [int][bool]$staff) of 3" ([bool]($admin -and $adminB -and $staff))
    if (-not ($admin -and $adminB -and $staff)) { throw 'Cannot continue without the tokens.' }

    #region Menu of the session
    $session = Invoke-Json 'GET' '/api/v1/Authentication/GetSession' $admin
    $menuIds = @($session.Body.resultData.menu | ForEach-Object { [int]$_.featureId })
    $schoolIds = @(45, 46, 47, 48, 49, 50, 51, 52, 53, 54, 55, 57, 58)
    $missing = @($schoolIds | Where-Object { $menuIds -notcontains $_ })
    Add-Case 'MENU-1' 'The administrator''s session menu holds the 13 shown new rows and neither the hidden Settings header 34 nor the deferred Scholarships 56' 'all 13, no 34, no 56' "missing: $($missing -join ',') / 34 present: $($menuIds -contains 34) / 56 present: $($menuIds -contains 56) / status $($session.Status)" (($session.Status -eq 200) -and ($missing.Count -eq 0) -and ($menuIds -notcontains 34) -and ($menuIds -notcontains 56))
    #endregion

    #region Refusals before the legacy API
    $before = (Read-LegacyLog).Count
    $a = Invoke-Json 'GET' '/api/v1/Legacy/CatholicSchool/GetList' $null
    Add-Case 'SEC-1' 'Anonymous call is refused' '401' "$($a.Status)" ($a.Status -eq 401)
    $a = Invoke-Json 'GET' '/api/v1/Legacy/Auth/Login' $admin
    Add-Case 'SEC-2' 'A legacy endpoint outside the allow-list (Auth/Login) is refused' '404 This School System Function Is Not Available.' "$($a.Status) $($a.Message)" (($a.Status -eq 404) -and ($a.Message -eq 'This School System Function Is Not Available.'))
    $a = Invoke-Json 'GET' '/api/v1/Legacy/Parish/GetParishList' $admin
    Add-Case 'SEC-3' 'A legacy endpoint the new portal owns (Parish/GetParishList) is refused' '404' "$($a.Status)" ($a.Status -eq 404)
    $a = Invoke-Json 'GET' '/api/v1/Legacy/ReligiousEdSchool/GetList' $admin
    Add-Case 'SEC-4' 'A Religious Ed endpoint (dropped, O8) is refused' '404' "$($a.Status)" ($a.Status -eq 404)
    $a = Invoke-Json 'GET' '/api/v1/Legacy/Training/DeleteEvent?eventId=1' $admin
    Add-Case 'SEC-5' 'An allowed endpoint with the wrong method (GET Training/DeleteEvent) is refused' '404' "$($a.Status)" ($a.Status -eq 404)
    $a = Invoke-Json 'GET' '/api/v1/Legacy/Catholic-School/GetList' $admin
    Add-Case 'SEC-6' 'A legacy name that is not letters and digits is refused by the validator' '400' "$($a.Status)" ($a.Status -eq 400)
    $a = Invoke-Json 'GET' '/api/v1/Legacy/CatholicSchool/GetList' $staff
    Add-Case 'SEC-7' 'Staff without a right on Catholic Schools (47) is refused' '403' "$($a.Status)" ($a.Status -eq 403)
    $a = Invoke-Json 'POST' '/api/v1/Legacy/SchoolGroup/InsertSchoolGroup' $staff @{ name = 'E2E' }
    Add-Case 'SEC-8' 'Staff with Read Only on School Group List (53) cannot save' '403' "$($a.Status)" ($a.Status -eq 403)
    $a = Invoke-Json 'GET' '/api/v1/Legacy/CatholicSchool/GetList' $adminB
    Add-Case 'SEC-9' 'The administrator of a diocese that is not linked gets the not-linked message' '409 This Diocese Is Not Linked To The School System.' "$($a.Status) $($a.Message)" (($a.Status -eq 409) -and ($a.Message -eq 'This Diocese Is Not Linked To The School System.'))
    $a = Invoke-Json 'GET' '/api/v1/LegacyDiocese/ForwardLegacyGet' $admin
    Add-Case 'SEC-10' 'The controller has no second route through the BaseController template' '404' "$($a.Status)" ($a.Status -eq 404)
    $after = (Read-LegacyLog).Count
    Add-Case 'SEC-11' 'None of the refused calls reached the legacy API' '0 legacy requests' "$($after - $before) legacy requests" ($after -eq $before)
    #endregion

    #region Forwarded calls
    $a = Invoke-Raw 'GET' '/api/v1/Legacy/CatholicSchool/GetList?type=school&page=2' $admin '' $null @{ Cookie = 'portal=1'; Origin = 'http://localhost:5183'; Referer = 'http://localhost:5183/catholic-schools' }
    $seen = (Read-LegacyLog)[-1]
    Add-Case 'FWD-1' 'An allowed read is answered by the legacy API unchanged' '200 Success from the legacy envelope' "$($a.Status) $($a.Message) $($a.Body.resultData.path)" (($a.Status -eq 200) -and ($a.Message -eq 'Success') -and ($a.Body.resultData.path -eq '/api/v1/CatholicSchool/GetList?type=school&page=2&dioceseId=77&siteLoginId=900'))
    Add-Case 'FWD-2' 'The legacy API got the legacy route, the same query string with the linked scope added, and the GET method' 'GET /api/v1/CatholicSchool/GetList?type=school&page=2&dioceseId=77&siteLoginId=900' "$($seen.method) $($seen.url)" (($seen.method -eq 'GET') -and ($seen.url -eq '/api/v1/CatholicSchool/GetList?type=school&page=2&dioceseId=77&siteLoginId=900'))
    Add-Case 'FWD-3' 'The legacy token is valid with the legacy key and carries the linked legacy diocese and user' 'valid, DioceseID 77, UserId 900, SiteLoginID 900, OrgId 77 (the legacy diocese, O15), no sub' "valid $($seen.tokenValid), DioceseID $($seen.claims.DioceseID), UserId $($seen.claims.UserId), SiteLoginID $($seen.claims.SiteLoginID), OrgId $($seen.claims.OrgId), sub $($seen.claims.sub)" (($seen.tokenValid -eq $true) -and ($seen.claims.DioceseID -eq 77) -and ($seen.claims.UserId -eq 900) -and ($seen.claims.SiteLoginID -eq 900) -and ($seen.claims.OrgId -eq 77) -and (-not $seen.claims.sub))
    Add-Case 'FWD-4' 'The browser cookie, Origin and Referer are not sent to the legacy API, and the legacy cookie is not passed back' 'none' "cookie $($seen.hasCookie), origin $($seen.hasOrigin), referer $($seen.hasReferer), set-cookie back '$($a.SetCookie)'" ((-not $seen.hasCookie) -and (-not $seen.hasOrigin) -and (-not $seen.hasReferer) -and (-not $a.SetCookie))

    $a = Invoke-Raw 'GET' '/api/v1/Legacy/StudentSearch/Search?dioceseId=999&searchString=a&DIOCESEID=5&siteLoginId=1&SiteLoginID=2' $admin '' $null @{ 'X-Forwarded-For' = '10.9.9.9'; 'X-Custom' = 'x' }
    $seen = (Read-LegacyLog)[-1]
    Add-Case 'SCOPE-1' 'Another diocese and legacy user in the query (any case, several copies) are replaced by the linked ones' '/api/v1/StudentSearch/Search?searchString=a&dioceseId=77&siteLoginId=900' "$($a.Status) $($seen.url)" (($a.Status -eq 200) -and ($seen.url -eq '/api/v1/StudentSearch/Search?searchString=a&dioceseId=77&siteLoginId=900'))
    $names = @($seen.headerNames) -join ','
    Add-Case 'SCOPE-2' 'Only the allowed headers reach the legacy API (no forwarded-for, no custom header, no portal token)' 'no x-forwarded-for, no x-custom' $names ((@($seen.headerNames) -notcontains 'x-forwarded-for') -and (@($seen.headerNames) -notcontains 'x-custom'))
    $a = Invoke-Json 'POST' '/api/v1/Legacy/Notifications/CancelNotification' $admin @{ notificationId = 4; dioceseId = 999; SiteLoginId = 1 }
    $seen = (Read-LegacyLog)[-1]
    $sentBody = $seen.bodyText | ConvertFrom-Json
    Add-Case 'SCOPE-3' 'Another diocese in a JSON body is replaced by the linked one; the other fields are kept' 'notificationId 4, dioceseId 77, siteLoginId 900' "$($a.Status) $($seen.bodyText)" (($a.Status -eq 200) -and ($sentBody.notificationId -eq 4) -and ($sentBody.dioceseId -eq 77) -and ($sentBody.siteLoginId -eq 900) -and (@($sentBody.PSObject.Properties).Count -eq 3))

    $groupBody = @{ name = 'E2E Phase11 Group'; schoolIds = @(11, 12) }
    $a = Invoke-Json 'POST' '/api/v1/Legacy/SchoolGroup/InsertSchoolGroup' $admin $groupBody
    $seen = (Read-LegacyLog)[-1]
    $sentJson = ($groupBody | ConvertTo-Json -Compress -Depth 6)
    Add-Case 'FWD-5' 'A JSON save is forwarded with the same method and body' "POST, body $sentJson" "$($a.Status) $($seen.method) $($seen.url) body $($seen.bodyText)" (($a.Status -eq 200) -and ($seen.method -eq 'POST') -and ($seen.url -eq '/api/v1/SchoolGroup/InsertSchoolGroup?dioceseId=77&siteLoginId=900') -and ($seen.bodyText -eq $sentJson))

    $boundary = '----e2e' + [guid]::NewGuid().ToString('N')
    $fileBytes = New-Object byte[] 70000; (New-Object System.Random 11).NextBytes($fileBytes)
    $head = [System.Text.Encoding]::ASCII.GetBytes("--$boundary`r`nContent-Disposition: form-data; name=`"title`"`r`n`r`nE2E File`r`n--$boundary`r`nContent-Disposition: form-data; name=`"file`"; filename=`"e2e.bin`"`r`nContent-Type: application/octet-stream`r`n`r`n")
    $tail = [System.Text.Encoding]::ASCII.GetBytes("`r`n--$boundary--`r`n")
    $multipart = New-Object byte[] ($head.Length + $fileBytes.Length + $tail.Length)
    [Array]::Copy($head, 0, $multipart, 0, $head.Length); [Array]::Copy($fileBytes, 0, $multipart, $head.Length, $fileBytes.Length); [Array]::Copy($tail, 0, $multipart, $head.Length + $fileBytes.Length, $tail.Length)
    $sha = -join ([System.Security.Cryptography.SHA256]::Create().ComputeHash($multipart) | ForEach-Object { $_.ToString('x2') })
    $a = Invoke-Raw 'POST' '/api/v1/Legacy/DataRequest/SaveDataRequest' $admin "multipart/form-data; boundary=$boundary" $multipart
    $seen = (Read-LegacyLog)[-1]
    Add-Case 'FWD-6' 'A multipart upload reaches the legacy API byte for byte with its content type' "$($multipart.Length) bytes, same SHA-256, multipart" "$($a.Status) $($seen.bodyLength) bytes, same hash $($seen.bodySha256 -eq $sha), $($seen.contentType)" (($a.Status -eq 200) -and ($seen.bodyLength -eq $multipart.Length) -and ($seen.bodySha256 -eq $sha) -and ($seen.contentType -eq "multipart/form-data; boundary=$boundary"))

    $a = Invoke-Raw 'GET' '/api/v1/Legacy/FileLibrary/PreviewFile?fileId=5' $admin
    Add-Case 'FWD-7' 'A legacy file download comes back with its content type, disposition and bytes, with nosniff and a sandbox policy' 'application/pdf, %PDF-1.4 e2e fake legacy file, nosniff, sandbox' "$($a.Status) $($a.ContentType) $($a.Text) $($a.NoSniff) $($a.Csp) $($a.Disposition)" (($a.Status -eq 200) -and ($a.ContentType -eq 'application/pdf') -and ($a.Text -eq '%PDF-1.4 e2e fake legacy file') -and ($a.NoSniff -eq 'nosniff') -and ($a.Csp -eq 'sandbox') -and ($a.Disposition -like 'inline*'))

    $a = Invoke-Json 'GET' '/api/v1/Legacy/Reports/GetReportListPage?e2eFail=500' $admin
    Add-Case 'DOWN-2' 'A legacy 500 with exception text reaches the caller only as the catalog 503' '503 The School System Is Not Available. Please Try Again Later., no SqlException, no X-Powered-By' "$($a.Status) $($a.Message) $(if ($a.Text -like '*SqlException*') { 'LEAKED' } else { 'no leak' }) $($a.PoweredBy)" (($a.Status -eq 503) -and ($a.Message -eq 'The School System Is Not Available. Please Try Again Later.') -and ($a.Text -notlike '*SqlException*') -and (-not $a.PoweredBy))

    $a = Invoke-Json 'GET' '/api/v1/Legacy/SchoolGroup/GetSchoolGroupListPage' $staff
    Add-Case 'FWD-8' 'Staff with Read Only on School Group List can read it' '200' "$($a.Status)" ($a.Status -eq 200)

    $a = Invoke-Json 'GET' '/api/v1/Legacy/Dashboard/GetDetails' $staff
    $b = Invoke-Json 'GET' '/api/v1/Dashboard/GetDashboard' $staff
    Add-Case 'FWD-9' 'Without a right on the Dashboard (feature 1) the legacy school counts are refused, as the Dashboard itself is' '403 / 403' "$($a.Status) / $($b.Status)" (($a.Status -eq 403) -and ($b.Status -eq 403))
    Set-Right $dA 7 1 2
    $a = Invoke-Json 'GET' '/api/v1/Legacy/Dashboard/GetDetails' $staff
    Add-Case 'FWD-10' 'With Read Only on the Dashboard the legacy school counts are read' '200' "$($a.Status)" ($a.Status -eq 200)
    #endregion

    #region O15: the link belongs to the diocese (dbo.Diocese, script 152), not to a person or a setting
    $state = (Get-One "SELECT TOP (1) CONCAT(s.Id, '/', s.CountryId) FROM dbo.State AS s INNER JOIN dbo.Country AS c ON c.Id = s.CountryId WHERE s.IsActive = 1 AND c.IsActive = 1 ORDER BY s.CountryId, s.Id") -split '/'
    $profileBody = @{ name = $dioceseA; startedOn = '2000-01-01'; establishedOn = '2000-01-01'; addressLine1 = 'E2E Link Road 1'; city = 'E2E City'; stateId = [int]$state[0]; countryId = [int]$state[1]; zipCode = '12345'; email = "diocese$domain"; mobile = '5551234567'; legacyDioceseId = 5; legacyUserId = 1 }
    $a = Invoke-Json 'PUT' '/api/v1/Diocese/UpdateDiocese' $admin $profileBody
    $after = Get-One "SELECT CONCAT(d.AddressLine1, ' ', x.LegacyDioceseId) FROM dbo.Diocese AS d INNER JOIN dbo.LegacyDioceseXref AS x ON x.DioceseId = d.Id WHERE d.Id = $dA"
    Add-Case 'LINK-1' 'The diocese administrator''s own Diocese Profile save, with legacyDioceseId and legacyUserId in its body, is saved but cannot change the link' '200, E2E Link Road 1 77' "$($a.Status) $($a.Message), $after" (($a.Status -eq 200) -and ($after -eq 'E2E Link Road 1 77'))
    $profileSync = @()
    for ($w = 0; ($w -lt 120) -and ($profileSync.Count -lt 1); $w++) { Start-Sleep -Milliseconds 250; $profileSync = @((Read-LegacyLog) | Where-Object { $_.url -like '/api/v1/CatholicConnectSync/UpdateDiocese*' }) }
    $profileSent = if ($profileSync.Count -ge 1) { $profileSync[-1].bodyText | ConvertFrom-Json } else { $null }
    Add-Case 'LINK-1B' 'O17: that Diocese Profile save sent one UpdateDiocese call (sync token) with legacy diocese 77 and the new address' '1 call, true, 77, E2E Link Road 1' "$($profileSync.Count) call, $(if ($profileSync.Count) { "$($profileSync[-1].claims.CatholicConnectSync), $($profileSent.legacyDioceseId), $($profileSent.address)" })" (($profileSync.Count -eq 1) -and ($profileSync[0].claims.CatholicConnectSync -eq 'true') -and ($profileSent.legacyDioceseId -eq 77) -and ($profileSent.address -eq 'E2E Link Road 1'))

    $secretNewAdmin = New-Secret
    $null = New-Account $dA 'newadmin' 1 $secretNewAdmin
    $newAdmin = Get-Token "newadmin$domain" $secretNewAdmin
    $before = (Read-LegacyLog).Count
    $a = Invoke-Json 'GET' '/api/v1/Legacy/CatholicSchool/GetList' $newAdmin
    $newLines = @(Read-LegacyLog | Select-Object -Skip $before)
    $userSync = @($newLines | Where-Object { $_.url -like '/api/v1/CatholicConnectSync/SyncUser*' })
    $seen = $newLines[-1]
    $syncSent = if ($userSync.Count -eq 1) { $userSync[0].bodyText | ConvertFrom-Json } else { $null }
    $own = Get-One "SELECT ISNULL((SELECT CONCAT(x.LegacyDioceseId, '/', x.LegacySiteLoginId) FROM dbo.LegacyUserXref AS x INNER JOIN dbo.UserDetails AS u ON u.Id = x.UserId WHERE u.Email = N'newadmin$domain'), '0/0')"
    $ownLogin = [int]($own -split '/')[1]
    Add-Case 'LINK-2' 'O17: a new account of diocese A gets its OWN legacy login on its first school page (one SyncUser call with its e-mail, login 0) and the call is made as that login, stored in dbo.LegacyUserXref' "200, 1 SyncUser newadmin 0, 77/<new login, not 900>, UserId = SiteLoginID = siteLoginId = that login" "$($a.Status), $($userSync.Count) SyncUser $(if ($syncSent) { "$($syncSent.email) $($syncSent.legacySiteLoginId)" }), $own, UserId $($seen.claims.UserId), SiteLoginID $($seen.claims.SiteLoginID), $($seen.url)" ([bool]$newAdmin -and ($a.Status -eq 200) -and ($userSync.Count -eq 1) -and $syncSent -and ($syncSent.email -eq "newadmin$domain") -and ($syncSent.legacySiteLoginId -eq 0) -and ($ownLogin -gt 0) -and ($ownLogin -ne 900) -and ($own -like '77/*') -and ($seen.claims.UserId -eq $ownLogin) -and ($seen.claims.SiteLoginID -eq $ownLogin) -and ($seen.claims.DioceseID -eq 77) -and ($seen.url -eq "/api/v1/CatholicSchool/GetList?dioceseId=77&siteLoginId=$ownLogin"))
    $before = (Read-LegacyLog).Count
    $a = Invoke-Json 'GET' '/api/v1/Legacy/CatholicSchool/GetList' $newAdmin
    $again = @(Read-LegacyLog | Select-Object -Skip $before)
    Add-Case 'LINK-2B' 'O17: the second school page of that account makes no SyncUser call and acts as the same login' "200, 0 SyncUser, siteLoginId=$ownLogin" "$($a.Status), $(@($again | Where-Object { $_.url -like '*SyncUser*' }).Count) SyncUser, $($again[-1].url)" (($a.Status -eq 200) -and (@($again | Where-Object { $_.url -like '*SyncUser*' }).Count -eq 0) -and ($again[-1].url -like "*siteLoginId=$ownLogin"))
    Invoke-Sql "UPDATE dbo.UserDetails SET IsActive = 0 WHERE Email = N'newadmin$domain'" | Out-Null
    $before = (Read-LegacyLog).Count
    $a = Invoke-Json 'GET' '/api/v1/Legacy/CatholicSchool/GetList' $admin
    # O18: the school page no longer disables anything; the worker's sweep (every minute here) does, within about a minute
    $disable = @()
    for ($w = 0; ($w -lt 300) -and ($disable.Count -lt 1); $w++) { Start-Sleep -Milliseconds 250; $disable = @(Read-LegacyLog | Select-Object -Skip $before | Where-Object { $_.url -like '/api/v1/CatholicConnectSync/DisableUser*' }) }
    $again = @(Read-LegacyLog | Select-Object -Skip $before | Where-Object { $_.url -notlike '/api/v1/CatholicConnectSync/*' })
    $disableSent = if ($disable.Count -eq 1) { $disable[0].bodyText | ConvertFrom-Json } else { $null }
    Start-Sleep -Milliseconds 500
    $disabledAt = Get-One "SELECT CASE WHEN x.DisabledAt IS NULL THEN 'open' ELSE 'disabled' END FROM dbo.LegacyUserXref AS x INNER JOIN dbo.UserDetails AS u ON u.Id = x.UserId WHERE u.Email = N'newadmin$domain'"
    Add-Case 'LINK-2C' 'O18: after that account is deactivated, the worker''s sweep disables its legacy login within about a minute (one DisableUser call, signed with the sync key), marked in dbo.LegacyUserXref; the administrator''s school page still acts as 900' "200, 1 DisableUser 77/$ownLogin, disabled, siteLoginId=900" "$($a.Status), $($disable.Count) DisableUser $(if ($disableSent) { "$($disableSent.legacyDioceseId)/$($disableSent.legacySiteLoginId)" }), $disabledAt, $($again[-1].url)" (($a.Status -eq 200) -and ($disable.Count -eq 1) -and $disableSent -and ($disableSent.legacyDioceseId -eq 77) -and ($disableSent.legacySiteLoginId -eq $ownLogin) -and ($disabledAt -eq 'disabled') -and ($again[-1].url -like '*siteLoginId=900'))
    Invoke-Sql "UPDATE dbo.UserDetails SET IsActive = 1 WHERE Email = N'newadmin$domain'" | Out-Null

    $before = (Read-LegacyLog).Count
    Invoke-Sql "UPDATE dbo.Diocese SET IsClosed = 1 WHERE Id = $dA" | Out-Null
    $a = Invoke-Json 'GET' '/api/v1/Legacy/CatholicSchool/GetList' $admin
    Invoke-Sql "UPDATE dbo.Diocese SET IsClosed = 0 WHERE Id = $dA" | Out-Null
    $b = Invoke-Json 'GET' '/api/v1/Legacy/CatholicSchool/GetList' $admin
    Add-Case 'LINK-3' 'A temporarily closed diocese answers not linked (no legacy call); reopened, it is linked again at once' '409, then 200, 1 legacy request' "$($a.Status) $($a.Message), then $($b.Status), $((Read-LegacyLog).Count - $before) legacy request(s)" (($a.Status -eq 409) -and ($a.Message -eq 'This Diocese Is Not Linked To The School System.') -and ($b.Status -eq 200) -and (((Read-LegacyLog).Count - $before) -eq 1))
    #endregion

    #region D11-C Catholic Schools pages: every endpoint they call goes through with the linked diocese, and only with its own feature right
    $pageCalls = @(
        @{ Id = 'CS-1'; Path = '/api/v1/Legacy/CatholicSchool/GetList'; Legacy = '/api/v1/CatholicSchool/GetList?dioceseId=77&siteLoginId=900' },
        @{ Id = 'CS-2'; Path = '/api/v1/Legacy/CatholicSchool/GetDetails?schoolId=8601'; Legacy = '/api/v1/CatholicSchool/GetDetails?schoolId=8601&dioceseId=77&siteLoginId=900' },
        @{ Id = 'CS-3'; Path = '/api/v1/Legacy/CatholicSchool/GetEnrollmentChartData?schoolId=8601'; Legacy = '/api/v1/CatholicSchool/GetEnrollmentChartData?schoolId=8601&dioceseId=77&siteLoginId=900' },
        @{ Id = 'CS-4'; Path = '/api/v1/Legacy/CatholicSchoolDirectory/GetSchools'; Legacy = '/api/v1/CatholicSchoolDirectory/GetSchools?dioceseId=77&siteLoginId=900' },
        @{ Id = 'CS-5'; Path = '/api/v1/Legacy/CatholicSchoolDirectory/GetContacts?schoolId=8601&type=school-staff'; Legacy = '/api/v1/CatholicSchoolDirectory/GetContacts?schoolId=8601&type=school-staff&dioceseId=77&siteLoginId=900' },
        @{ Id = 'CS-6'; Path = '/api/v1/Legacy/StudentSearch/Search?searchString=Doe'; Legacy = '/api/v1/StudentSearch/Search?searchString=Doe&dioceseId=77&siteLoginId=900' }
    )
    foreach ($call in $pageCalls)
    {
        $a = Invoke-Json 'GET' $call.Path $admin
        $seen = (Read-LegacyLog)[-1]
        Add-Case $call.Id "Catholic Schools page call $($call.Path) reaches the legacy API with the linked diocese" "200 $($call.Legacy)" "$($a.Status) $($seen.url)" (($a.Status -eq 200) -and ($seen.url -eq $call.Legacy))
    }
    $before = (Read-LegacyLog).Count
    $a = Invoke-Json 'GET' '/api/v1/Legacy/CatholicSchoolDirectory/GetContacts?schoolId=8601&type=students' $staff
    $b = Invoke-Json 'GET' '/api/v1/Legacy/StudentSearch/Search?searchString=Doe' $staff
    Add-Case 'CS-7' 'Staff without a right on the Catholic School Directory (48) and Student Search (49) is refused before the legacy API' '403 / 403, 0 legacy requests' "$($a.Status) / $($b.Status), $((Read-LegacyLog).Count - $before) legacy requests" (($a.Status -eq 403) -and ($b.Status -eq 403) -and ((Read-LegacyLog).Count -eq $before))
    #endregion

    #region D11-C part 2 and D11-H: Ministries page (new data), Diocese Directory, School Groups and the dashboard school figures (legacy)
    $a = Invoke-Json 'GET' '/api/v1/MinistryOverview/GetMinistryOverview?pageNumber=1&pageSize=10' $admin
    Add-Case 'MIN-1' 'The administrator reads the Ministries page (every kind)' '200, a page' "$($a.Status) total $($a.Body.resultData.totalCount)" (($a.Status -eq 200) -and ($null -ne $a.Body.resultData.totalCount))
    $a = Invoke-Json 'GET' '/api/v1/MinistryOverview/GetMinistryOverview?pageNumber=1&pageSize=10&kind=9' $admin
    Add-Case 'MIN-2' 'A kind that is not one of the four is refused' '400 Kind Must Be Association, Council, Commission Or Community.' "$($a.Status) $(@($a.Body.errors | ForEach-Object { $_.message }) -join ' ')" (($a.Status -eq 400) -and ((@($a.Body.errors | ForEach-Object { $_.message }) -join ' ') -like '*Kind Must Be Association, Council, Commission Or Community.*'))
    $a = Invoke-Json 'GET' '/api/v1/MinistryOverview/GetMinistryOverview?pageNumber=1&pageSize=10' $staff
    Add-Case 'MIN-3' 'Staff without a right on Ministries (50) is refused' '403' "$($a.Status)" ($a.Status -eq 403)
    $legacyCalls = @(
        @{ Id = 'SG-1'; Method = 'GET'; Path = '/api/v1/Legacy/UsDioceseDirectory/GetDirectory'; Legacy = '/api/v1/UsDioceseDirectory/GetDirectory?dioceseId=77&siteLoginId=900' },
        @{ Id = 'SG-2'; Method = 'GET'; Path = '/api/v1/Legacy/SchoolGroup/GetSchoolGroupListPage'; Legacy = '/api/v1/SchoolGroup/GetSchoolGroupListPage?dioceseId=77&siteLoginId=900' },
        @{ Id = 'SG-3'; Method = 'GET'; Path = '/api/v1/Legacy/SchoolGroup/GetSchoolGroupDetailsPage?schoolGroupId=-1'; Legacy = '/api/v1/SchoolGroup/GetSchoolGroupDetailsPage?schoolGroupId=-1&dioceseId=77&siteLoginId=900' },
        @{ Id = 'SG-4'; Method = 'DELETE'; Path = '/api/v1/Legacy/SchoolGroup/DeleteSchoolGroup?schoolGroupId=5'; Legacy = '/api/v1/SchoolGroup/DeleteSchoolGroup?schoolGroupId=5&dioceseId=77&siteLoginId=900' },
        @{ Id = 'SG-5'; Method = 'GET'; Path = '/api/v1/Legacy/Dashboard/GetDetails'; Legacy = '/api/v1/Dashboard/GetDetails?dioceseId=77&siteLoginId=900' }
    )
    foreach ($call in $legacyCalls)
    {
        $a = Invoke-Json $call.Method $call.Path $admin
        $seen = (Read-LegacyLog)[-1]
        Add-Case $call.Id "$($call.Method) $($call.Path) reaches the legacy API with the linked diocese" "200 $($call.Method) $($call.Legacy)" "$($a.Status) $($seen.method) $($seen.url)" (($a.Status -eq 200) -and ($seen.method -eq $call.Method) -and ($seen.url -eq $call.Legacy))
    }
    $groupSave = @{ schoolGroupId = 0; name = 'E2E Phase11 Group'; schools = @('8601', '8602'); members = @('350') }
    $a = Invoke-Json 'POST' '/api/v1/Legacy/SchoolGroup/InsertSchoolGroup' $admin $groupSave
    $seen = (Read-LegacyLog)[-1]
    $sent = $seen.bodyText | ConvertFrom-Json
    Add-Case 'SG-6' 'A school group save reaches the legacy API with its name, schools and members unchanged' 'POST, name, 2 schools, 1 member' "$($a.Status) $($seen.method) $($sent.name) $(@($sent.schools).Count) $(@($sent.members).Count)" (($a.Status -eq 200) -and ($seen.method -eq 'POST') -and ($sent.name -eq 'E2E Phase11 Group') -and (@($sent.schools).Count -eq 2) -and (@($sent.members).Count -eq 1))
    $before = (Read-LegacyLog).Count
    $a = Invoke-Json 'DELETE' '/api/v1/Legacy/SchoolGroup/DeleteSchoolGroup?schoolGroupId=5' $staff
    Add-Case 'SG-7' 'Staff with Read Only on School Group List (53) cannot delete a group, and the legacy API is not called' '403, 0 legacy requests' "$($a.Status), $((Read-LegacyLog).Count - $before) legacy requests" (($a.Status -eq 403) -and ((Read-LegacyLog).Count -eq $before))
    #endregion

    #region D11-D to D11-G: Notification, Data Request, File Library, Training, Support and School Reports pages, including the 24 endpoints
    # allowed again after the legacy diocese-scope fixes (decision O13): each reaches the legacy API with its method and the linked diocese
    $scope = 'dioceseId=77&siteLoginId=900'
    $moduleCalls = @(
        @{ Id = 'NT-1'; Method = 'GET'; Path = 'Notifications/GetList' },
        @{ Id = 'NT-2'; Method = 'POST'; Path = 'Notifications/SaveNotification' },
        @{ Id = 'DR-1'; Method = 'GET'; Path = 'DataRequest/GetRequestList' },
        @{ Id = 'DR-2'; Method = 'GET'; Path = 'DataRequest/GetSubmissionList?dataRequestId=5' },
        @{ Id = 'DR-3'; Method = 'GET'; Path = 'DataRequest/DownloadSubmissionFile?submissionId=5' },
        @{ Id = 'DR-4'; Method = 'POST'; Path = 'DataRequest/SaveSubmissionDisposition' },
        @{ Id = 'FL-1'; Method = 'GET'; Path = 'FileLibrary/GetFileList' },
        @{ Id = 'FL-2'; Method = 'POST'; Path = 'FileLibrary/SaveFile' },
        @{ Id = 'FL-3'; Method = 'DELETE'; Path = 'FileLibrary/DeleteFile?fileUploadId=5' },
        @{ Id = 'TR-1'; Method = 'GET'; Path = 'Training/GetEventList?monthsBack=12' },
        @{ Id = 'TR-2'; Method = 'POST'; Path = 'Training/SaveEvent' },
        @{ Id = 'TR-3'; Method = 'POST'; Path = 'Training/RegisterUsers' },
        @{ Id = 'TR-4'; Method = 'POST'; Path = 'Training/UpdateEventRegistrationSchool' },
        @{ Id = 'TR-5'; Method = 'POST'; Path = 'CertificationPeriods/UpdateCertificationPeriodsList' },
        @{ Id = 'SUP-1'; Method = 'POST'; Path = 'SecureMessage/SendMessage' },
        @{ Id = 'RP-1'; Method = 'GET'; Path = 'Reports/GetReportListPage' },
        @{ Id = 'RP-2'; Method = 'GET'; Path = 'Reports/GetSchoolFilterAjaxPage?schoolId=8601' },
        @{ Id = 'RP-3'; Method = 'GET'; Path = 'Reports/GetStaffListPage?schoolId=8601' },
        @{ Id = 'RP-4'; Method = 'GET'; Path = 'Reports/GetBusInformationReportData?schoolId=8601&transportationType=1&gradeLevelList=1' },
        @{ Id = 'RP-5'; Method = 'GET'; Path = 'Reports/GetCStarGradesReportData?schoolId=8601&termId=1&gradeLevelList=1&minGrade=0&maxGrade=100' },
        @{ Id = 'RP-6'; Method = 'GET'; Path = 'Reports/GetFreeOrReducedMealsReportData?schoolId=8601&mealType=1&gradeLevelList=1' },
        @{ Id = 'RP-7'; Method = 'GET'; Path = 'Reports/GetStudentRetentionSummaryData?schoolId=8601&targetYearStart=2026' },
        @{ Id = 'RP-8'; Method = 'GET'; Path = 'Reports/GetEnrollmentNextYearReportData?orgOrGroupId=O8601' },
        @{ Id = 'RP-9'; Method = 'GET'; Path = 'Reports/GetEnrollmentNextYearGradeSummaryReportData?orgOrGroupId=O8601' },
        @{ Id = 'RP-10'; Method = 'GET'; Path = 'Reports/GetAdHocStudentResultsPage?orgOrGroupId=O8601' },
        @{ Id = 'RP-11'; Method = 'GET'; Path = 'Reports/GetAdHocStaffResultsPage?orgOrGroupId=O8601' },
        @{ Id = 'RP-12'; Method = 'GET'; Path = 'Reports/GetAdHocParentResultsPage?orgOrGroupId=O8601' },
        @{ Id = 'RP-13'; Method = 'POST'; Path = 'Reports/UpdateSchoolDaysApprovalStatus?schoolId=8601&statusId=2' },
        @{ Id = 'RP-14'; Method = 'POST'; Path = 'Reports/SaveAdHocReport' },
        @{ Id = 'RP-15'; Method = 'DELETE'; Path = 'Reports/DeleteAdHocReport?adHocReportId=5' }
    )
    foreach ($call in $moduleCalls)
    {
        $body = if ($call.Method -eq 'POST') { @{ dioceseId = 999 } } else { $null }
        $a = Invoke-Json $call.Method "/api/v1/Legacy/$($call.Path)" $admin $body
        $seen = (Read-LegacyLog)[-1]
        $joiner = if ($call.Path.Contains('?')) { '&' } else { '?' }
        $expectedUrl = "/api/v1/$($call.Path)$joiner$scope"
        $bodyOk = ($call.Method -ne 'POST') -or (($seen.bodyText | ConvertFrom-Json).dioceseId -eq 77)
        Add-Case $call.Id "$($call.Method) Legacy/$($call.Path) reaches the legacy API with the linked diocese (a POST body's diocese replaced)" "200 $($call.Method) $expectedUrl" "$($a.Status) $($seen.method) $($seen.url) body ok $bodyOk" (($a.Status -eq 200) -and ($seen.method -eq $call.Method) -and ($seen.url -eq $expectedUrl) -and $bodyOk)
    }
    $before = (Read-LegacyLog).Count
    $refused = @('Reports/ExportTerraNovaUserData', 'Reports/GetNysRegentsReportPage', 'Reports/ExportHealthyHighFiveData', 'DataRequest/GetCategoryListByID?categoryId=5', 'Scholarship/GetStudentListPage')
    $statuses = @($refused | ForEach-Object { (Invoke-Json 'GET' "/api/v1/Legacy/$_" $admin).Status })
    Add-Case 'EXC-1' 'The endpoints left out (NYS, Terra Nova, Healthy High Five (O14), GetCategoryListByID, Scholarship (O11)) are refused before the legacy API' '404 x5, 0 legacy requests' "$($statuses -join ','), $((Read-LegacyLog).Count - $before) legacy requests" ((@($statuses | Where-Object { $_ -ne 404 }).Count -eq 0) -and ((Read-LegacyLog).Count -eq $before))
    $staffCalls = @('Notifications/GetList', 'DataRequest/GetRequestList', 'FileLibrary/GetFileList', 'Training/GetEventList', 'Reports/GetReportListPage')
    $statuses = @($staffCalls | ForEach-Object { (Invoke-Json 'GET' "/api/v1/Legacy/$_" $staff).Status })
    $support = Invoke-Json 'POST' '/api/v1/Legacy/SecureMessage/SendMessage' $staff @{ subject = 'E2E'; message = 'E2E' }
    Add-Case 'EXC-2' 'Staff without a right on Notification, Data Request, File Library, Training, School Reports and Support (51, 52, 54, 55, 58, 57) is refused before the legacy API' '403 x6, 0 legacy requests' "$($statuses -join ','),$($support.Status), $((Read-LegacyLog).Count - $before) legacy requests" ((@($statuses | Where-Object { $_ -ne 403 }).Count -eq 0) -and ($support.Status -eq 403) -and ((Read-LegacyLog).Count -eq $before))
    #endregion

    #region D11-D: notifications to parishes (new data, Diocese.usp_ParishNotification_Manage, script 146)
    $a = Invoke-Json 'GET' '/api/v1/ParishNotification/GetParishNotifications?pageNumber=1&pageSize=10' $admin
    Add-Case 'PN-1' 'The administrator reads the parish notifications of the diocese (a page)' '200, total 0' "$($a.Status) total $($a.Body.resultData.totalCount)" (($a.Status -eq 200) -and ($a.Body.resultData.totalCount -eq 0))
    $a = Invoke-Json 'GET' '/api/v1/ParishNotification/GetParishNotificationOptions' $admin
    Add-Case 'PN-2' 'The form options (vicariates and parishes of the diocese) are read' '200' "$($a.Status)" ($a.Status -eq 200)
    $a = Invoke-Json 'POST' '/api/v1/ParishNotification/SaveParishNotification' $admin @{ title = ''; content = 'E2E'; toAdministrators = $true; toStaff = $false; scope = 1; parishIds = @() }
    Add-Case 'PN-3' 'A notification without a title is refused by the validator' '400' "$($a.Status)" ($a.Status -eq 400)
    $a = Invoke-Json 'POST' '/api/v1/ParishNotification/SaveParishNotification' $admin @{ title = 'E2E Phase11'; content = 'E2E'; toAdministrators = $true; toStaff = $true; startDate = '2026-12-01'; endDate = '2026-12-31'; scope = 3; parishIds = @(2147483000) }
    Add-Case 'PN-4' 'A parish that is not the diocese''s is refused and nothing is written' '422' "$($a.Status) $($a.Message)" ($a.Status -eq 422)
    $a = Invoke-Json 'PUT' '/api/v1/ParishNotification/CancelParishNotification' $admin @{ id = 2147483000 }
    Add-Case 'PN-5' 'Cancelling a notification that is not the diocese''s answers not found' '404' "$($a.Status) $($a.Message)" ($a.Status -eq 404)
    $a = Invoke-Json 'GET' '/api/v1/ParishNotification/GetParishNotifications?pageNumber=1&pageSize=10' $staff
    Add-Case 'PN-6' 'Staff without a right on Notification (51) is refused' '403' "$($a.Status)" ($a.Status -eq 403)
    #endregion

    #region The legacy API is down
    Stop-Process -Id $legacyProcess.Id -Force; $legacyProcess = $null
    Start-Sleep -Seconds 1
    $a = Invoke-Json 'GET' '/api/v1/Legacy/CatholicSchool/GetList' $admin
    Add-Case 'DOWN-1' 'When the legacy API does not answer the caller gets 503 with the catalog message' '503 The School System Is Not Available. Please Try Again Later.' "$($a.Status) $($a.Message)" (($a.Status -eq 503) -and ($a.Message -eq 'The School System Is Not Available. Please Try Again Later.'))
    #endregion
}
finally
{
    foreach ($name in @('AdminPassword', 'E2E_SECRET', 'FAKE_LEGACY_KEY', 'FAKE_LEGACY_SYNC_KEY', 'LegacyDioceseApi__SigningKey', 'LegacyDioceseApi__SyncSigningKey', 'LegacyDioceseApi__QueueIntervalSeconds', 'LegacyDioceseApi__RemovedUsersSweepMinutes', 'LegacyDioceseApi__BaseUrl', 'ASPNETCORE_URLS')) { Remove-Item "Env:$name" -ErrorAction SilentlyContinue }
    if ($apiProcess) { Stop-Process -Id $apiProcess.Id -Force -ErrorAction SilentlyContinue }
    if ($legacyProcess) { Stop-Process -Id $legacyProcess.Id -Force -ErrorAction SilentlyContinue }
    Remove-Item Env:ASPNETCORE_ENVIRONMENT -ErrorAction SilentlyContinue
    Remove-Item $legacyLog -ErrorAction SilentlyContinue
    #region Clean up and compare with the baseline
    try { Remove-E2eData } catch { Write-Host "CLEANUP FAILED: $_" }
    $final = $null
    try { $final = Get-Counts } catch { }
    if ($baseline -and $final) { Add-Case 'CLN-1' 'After the guarded cleanup the counts (dioceses/accounts/roles/rights/added roles/menu features/template rights) are the ones the script started from' $baseline $final ($baseline -eq $final) }
    #endregion
}

$results | Select-Object Id, Status, Case, @{ n = 'Actual'; e = { $a = [string]$_.Actual; if ($a.Length -gt 100) { $a.Substring(0, 100) + '...' } else { $a } } } | Format-Table -AutoSize | Out-String -Width 300 | Write-Host
$failed = @($results | Where-Object { $_.Status -ne 'Pass' })
Write-Host "Cases: $($results.Count), passed: $($results.Count - $failed.Count), failed: $($failed.Count)"
foreach ($f in $failed) { Write-Host ("FAIL $($f.Id): expected [$($f.Expected)] actual [$($f.Actual)]") }
if ($failed.Count -gt 0) { exit 1 }
