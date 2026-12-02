# End-to-end checks of owner decisions O16 (2026-11-20), O17 and O18 (2026-11-23; since O18 the copies run in the background worker of the Diocese API from
# dbo.LegacySyncQueue, signed with the sync-only key; only a new diocese with its typed password is created inline by the ParishAcutis API): a diocese or parish created, updated or deleted in Catholic Connect is created,
# updated or (soft-)deleted in the legacy OptionC database through the CatholicConnectSync endpoints of the legacy Diocese API, and the legacy ids are kept in
# the cross-reference tables dbo.LegacyDioceseXref, dbo.LegacyParishXref and dbo.LegacyUserXref (the administrator's own login) (script 156). The real ParishAcutis API (Acutis diocese and parish screens) and the real Diocese API (the diocese
# portal's parish screen) run against the database; the legacy API is fake-legacy-api.js (node), which checks the token the way the legacy API does, requires
# the sync claim on the sync endpoints and records each call (a password in a body is logged only as its length).
# Usage (nothing may listen on the API ports; the script starts both APIs itself, because the legacy address and signing key must be in their environment):
#   dotnet build Source\Backend\CatholicConnect.slnx
#   powershell -File e2e-phase11-sync.ps1 [-UseUserSecrets] [-SqlServer .\SQLEXPRESS] [-Database optionccom_parish_local] [-AcutisPort 5081] [-DiocesePort 5083] [-LegacyPort 5399]
# No password or key is written to a file or printed: the account passwords and the signing key are random, live in this process (and the environment of
# the processes it starts) and die with it. Fictional data only: dioceses and parishes named "E2E Sync ...", accounts ending @e2esync.catholicconnect.local,
# all removed in the finally block (guarded), the counts compared with the start.
param(
    [string]$SqlServer = '.\SQLEXPRESS',
    [string]$Database = 'optionccom_parish_local',
    [switch]$UseUserSecrets,
    [int]$AcutisPort = 5081,
    [int]$DiocesePort = 5083,
    [int]$LegacyPort = 5399
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$domain = '@e2esync.catholicconnect.local'
$suffix = [guid]::NewGuid().ToString('N').Substring(0, 6)
$acutisBase = "http://localhost:$AcutisPort/api/v1"
$dioceseBase = "http://localhost:$DiocesePort/api/v1"
$acutisProject = Join-Path $repo 'Source\Backend\src\Services\ParishAcutis\CatholicConnect.ParishAcutis.API'
$dioceseProject = Join-Path $repo 'Source\Backend\src\Services\Diocese\CatholicConnect.Diocese.API'

#region Database access (as e2e-phase11-legacy.ps1)
$sqlArguments = @('-S', $SqlServer, '-d', $Database, '-C', '-I', '-b', '-W', '-h', '-1', '-s', '|')
if ($UseUserSecrets)
{
    $line = (dotnet user-secrets list --project $dioceseProject) | Where-Object { $_ -like 'ConnectionStrings:ConnString*' } | Select-Object -First 1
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

$http = New-Object System.Net.Http.HttpClient
$http.Timeout = [TimeSpan]::FromSeconds(120)
function Send([System.Net.Http.HttpRequestMessage]$request, [string]$token)
{
    if ($token) { $request.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
    $response = $http.SendAsync($request).GetAwaiter().GetResult()
    $raw = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $json = $null; try { $json = $raw | ConvertFrom-Json } catch { }
    return [pscustomobject]@{ Status = [int]$response.StatusCode; Raw = $raw; Json = $json; Message = $(if ($json) { $json.statusMessage } else { '' }) }
}

function Call-Json([string]$method, [string]$url, $body, [string]$token)
{
    $request = New-Object System.Net.Http.HttpRequestMessage((New-Object System.Net.Http.HttpMethod($method)), $url)
    if ($null -ne $body) { $request.Content = New-Object System.Net.Http.StringContent(($body | ConvertTo-Json -Compress -Depth 6), [Text.Encoding]::UTF8, 'application/json') }
    return Send $request $token
}

function Call-Form([string]$method, [string]$url, [hashtable]$fields, [string]$token)
{
    $content = New-Object System.Net.Http.MultipartFormDataContent
    foreach ($k in $fields.Keys) { foreach ($v in @($fields[$k])) { $content.Add((New-Object System.Net.Http.StringContent([string]$v)), $k) } }
    $request = New-Object System.Net.Http.HttpRequestMessage((New-Object System.Net.Http.HttpMethod($method)), $url)
    $request.Content = $content
    return Send $request $token
}

function Read-LegacyLog
{
    if (-not (Test-Path $legacyLog)) { return @() }
    return , @(Get-Content $legacyLog | Where-Object { $_ } | ForEach-Object { $_ | ConvertFrom-Json })
}

function Get-DioceseLink([int]$dioceseId)
{
    # The legacy diocese of the diocese and the legacy login of its administrator, as 'legacyDiocese/siteLogin' (0 for a missing one).
    return Get-One "SELECT CONCAT(ISNULL((SELECT LegacyDioceseId FROM dbo.LegacyDioceseXref WHERE DioceseId = $dioceseId), 0), '/', ISNULL((SELECT u.LegacySiteLoginId FROM dbo.LegacyUserXref AS u INNER JOIN dbo.Diocese AS d ON d.AdminUserId = u.UserId WHERE d.Id = $dioceseId), 0))"
}

function Get-ParishLink([int]$parishId)
{
    return Get-One "SELECT ISNULL((SELECT LegacyParishId FROM dbo.LegacyParishXref WHERE ParishId = $parishId), 0)"
}

function Sync-Calls([string]$action, [int]$from)
{
    # The comma keeps a one-item result an array (Windows PowerShell 5.1 gives a single PSCustomObject no Count).
    return , @((Read-LegacyLog) | Select-Object -Skip $from | Where-Object { $_.url -like "/api/v1/CatholicConnectSync/$action*" })
}

function Wait-SyncCalls([string]$action, [int]$from, [int]$count = 1, [int]$seconds = 30)
{
    # O18: most copies are made by the background worker of the Diocese API (a round every second here), so wait until the calls arrive.
    for ($i = 0; $i -lt $seconds * 4; $i++)
    {
        $calls = Sync-Calls $action $from
        if ($calls.Count -ge $count) { return , $calls }
        Start-Sleep -Milliseconds 250
    }
    return , (Sync-Calls $action $from)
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

function Start-Legacy
{
    $env:FAKE_LEGACY_KEY = $signingKey
    $env:FAKE_LEGACY_SYNC_KEY = $syncSigningKey
    $process = Start-Process node -ArgumentList @((Join-Path $PSScriptRoot 'fake-legacy-api.js'), $LegacyPort, $legacyLog) -PassThru -WindowStyle Hidden
    Remove-Item Env:FAKE_LEGACY_KEY, Env:FAKE_LEGACY_SYNC_KEY
    if (-not (Wait-Port $LegacyPort 15)) { throw 'The fake legacy API did not start.' }
    return $process
}

function Start-Api([string]$project, [string]$exeName, [int]$port)
{
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:ASPNETCORE_URLS = "http://localhost:$port"
    $env:LegacyDioceseApi__BaseUrl = "http://127.0.0.1:$LegacyPort"
    # O18: every API gets only the sync-only key; the shared key only the Diocese API (its school-page forwarder), which also runs the worker every second.
    $env:LegacyDioceseApi__SyncSigningKey = $syncSigningKey
    if ($exeName -like '*Diocese.API*') { $env:LegacyDioceseApi__SigningKey = $signingKey; $env:LegacyDioceseApi__QueueIntervalSeconds = '1' }
    $env:LegacyDioceseApi__SyncTimeoutSeconds = '5'
    $exe = Join-Path $project "bin\Debug\net10.0\$exeName"
    if (-not (Test-Path $exe)) { throw "Build the solution first ($exeName is missing)." }
    $process = Start-Process $exe -WorkingDirectory $project -PassThru -WindowStyle Hidden
    Remove-Item Env:LegacyDioceseApi__SigningKey, Env:LegacyDioceseApi__SyncSigningKey, Env:LegacyDioceseApi__QueueIntervalSeconds -ErrorAction SilentlyContinue
    if (-not (Wait-Port $port 90)) { throw "$exeName did not start." }
    return $process
}

function Get-Counts
{
    return Get-One "SELECT CONCAT((SELECT COUNT(*) FROM dbo.Diocese), '/', (SELECT COUNT(*) FROM dbo.Parish), '/', (SELECT COUNT(*) FROM dbo.UserDetails), '/', (SELECT COUNT(*) FROM ParishAcutis.UserDetails), '/', (SELECT COUNT(*) FROM Diocese.ModuleRight))"
}

function Remove-E2eData
{
    Invoke-Sql @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @d TABLE (Id int PRIMARY KEY); INSERT INTO @d SELECT Id FROM dbo.Diocese WHERE Name LIKE N'E2E Sync%';
DECLARE @p TABLE (Id int PRIMARY KEY); INSERT INTO @p SELECT Id FROM dbo.Parish WHERE DioceseId IN (SELECT Id FROM @d);
IF EXISTS (SELECT 1 FROM dbo.UserDetails WHERE (DioceseId IN (SELECT Id FROM @d) OR ParishId IN (SELECT Id FROM @p)) AND Email NOT LIKE N'%$domain')
    THROW 50001, 'Guard: an e2e diocese or parish has an account that is not an e2e account; nothing was removed.', 1;
DELETE FROM dbo.LegacySyncQueue WHERE (Kind IN (1, 3) AND EntityId IN (SELECT Id FROM @d)) OR (Kind IN (2, 4) AND EntityId IN (SELECT Id FROM @p));
DELETE FROM dbo.ParishClergy WHERE ParishId IN (SELECT Id FROM @p);
UPDATE dbo.Parish SET AdminUserId = NULL, PastorId = NULL, MainParishId = NULL, CreatedBy = NULL, UpdatedBy = NULL WHERE Id IN (SELECT Id FROM @p);
UPDATE dbo.UserDetails SET ParishId = NULL, CreatedBy = NULL, UpdatedBy = NULL WHERE Email LIKE N'%$domain';
DELETE FROM dbo.Parish WHERE Id IN (SELECT Id FROM @p);
UPDATE dbo.Diocese SET AdminUserId = NULL, BishopId = NULL, CreatedBy = NULL, UpdatedBy = NULL WHERE Id IN (SELECT Id FROM @d);
DELETE FROM Diocese.ModuleRight WHERE DioceseId IN (SELECT Id FROM @d);
DELETE FROM Diocese.DioceseSetting WHERE DioceseId IN (SELECT Id FROM @d);
DELETE FROM dbo.Vicariate WHERE DioceseId IN (SELECT Id FROM @d);
DELETE FROM dbo.UserRole WHERE UserId IN (SELECT Id FROM dbo.UserDetails WHERE Email LIKE N'%$domain');
DELETE FROM dbo.Role WHERE DioceseId IN (SELECT Id FROM @d);
DELETE FROM dbo.UserDetails WHERE Email LIKE N'%$domain';
DELETE FROM ParishAcutis.UserDetails WHERE Email LIKE N'%$domain';
DELETE FROM dbo.Diocese WHERE Id IN (SELECT Id FROM @d);
COMMIT TRANSACTION;
"@ | Out-Null
}
#endregion

$stateId = $null
function Diocese-Form([string]$code, [string]$name, [string]$adminEmail, [string]$password)
{
    return @{
        code = $code; name = $name; startedOn = '2000-01-15'; establishedOn = '2001-06-01'; addressLine1 = '1 Cathedral Square'; city = 'Springfield'; stateId = "$stateId"
        zipCode = '95014'; countryId = '1'; email = "office-$code$domain"; mobile = '(555) 123-4567'; isClosed = 'false'
        adminFirstName = 'Ada'; adminLastName = 'Sync'; adminGender = '1'; adminEmail = $adminEmail; password = $password; confirmPassword = $password
    }
}

function Parish-Form([int]$dioceseId, [string]$code, [string]$name, [string]$password)
{
    return @{
        dioceseId = "$dioceseId"; code = $code; name = $name; patron = 'Saint Test'; startedOn = '1990-03-01'; establishedOn = '1991-05-02'
        addressLine1 = '2 Church Road'; city = 'Springfield'; stateId = "$stateId"; zipCode = '95014'; countryId = '1'
        mobile = '(555) 222-3333'; email = "$($code.ToLower())$domain"; website = 'https://e2e.catholicconnect.local'; isMemberRegistrationEnabled = 'false'
        adminFirstName = 'Pat'; adminLastName = 'Sync'; adminGender = '0'; adminEmail = "admin-$($code.ToLower())$domain"; password = $password; confirmPassword = $password
    }
}

$baseline = $null
$acutisApi = $null; $dioceseApi = $null; $legacy = $null
$legacyLog = Join-Path ([System.IO.Path]::GetTempPath()) ("e2e-phase11-sync-" + [guid]::NewGuid().ToString('N') + '.jsonl')
$signingKey = [guid]::NewGuid().ToString('N') + [guid]::NewGuid().ToString('N')
$syncSigningKey = [guid]::NewGuid().ToString('N') + [guid]::NewGuid().ToString('N')
try
{
    foreach ($port in @($AcutisPort, $DiocesePort, $LegacyPort)) { if (Wait-Port $port 0) { throw "Port $port is in use: stop the APIs first (this script starts them with the legacy settings)." } }
    $baseline = Get-Counts
    Remove-E2eData
    $stateId = [int](Get-One 'SELECT TOP 1 Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 AND Code IS NOT NULL ORDER BY Id')
    $stateCode = Get-One "SELECT Code FROM dbo.State WHERE Id = $stateId"

    #region Acutis administrator (ParishAcutis.UserDetails, role 1) and the three processes
    $acutisSecret = New-Secret
    $env:E2E_SECRET = $acutisSecret
    Invoke-Sql "DECLARE @p varbinary(512); EXEC dbo.usp_Password_Encrypt @Password = N'`$(E2E_SECRET)', @PasswordEncrypted = @p OUTPUT; INSERT INTO ParishAcutis.UserDetails (Email, PasswordEncrypted, FirstName, LastName, RoleId, IsActive, IsLocked) VALUES (N'acutis$domain', @p, N'E2e', N'Sync', 1, 1, 0);" | Out-Null
    Remove-Item Env:E2E_SECRET
    $legacy = Start-Legacy
    $acutisApi = Start-Api $acutisProject 'CatholicConnect.ParishAcutis.API.exe' $AcutisPort
    $dioceseApi = Start-Api $dioceseProject 'CatholicConnect.Diocese.API.exe' $DiocesePort
    Start-Sleep -Seconds 2
    $acutis = (Call-Json 'POST' "$acutisBase/Authentication/SignIn" @{ email = "acutis$domain"; password = $acutisSecret } $null).Json.resultData.token
    Add-Case 'SET-1' 'The Acutis administrator signs in to the ParishAcutis API' 'token' $(if ($acutis) { 'token' } else { 'none' }) ([bool]$acutis)
    if (-not $acutis) { throw 'Cannot continue without the Acutis token.' }
    #endregion

    #region Diocese insert -> legacy diocese and login, link stored
    $adminSecret = New-Secret
    $from = (Read-LegacyLog).Count
    $a = Call-Form 'POST' "$acutisBase/Diocese/SaveDiocese" (Diocese-Form "E2ESA$suffix" 'E2E Sync Diocese A' "admin-a$domain" $adminSecret) $acutis
    $dA = [int]$a.Json.resultData
    $calls = Wait-SyncCalls 'CreateDiocese' $from
    $link = Get-DioceseLink $dA
    $sent = if ($calls.Count -eq 1) { $calls[0].bodyText | ConvertFrom-Json } else { $null }
    $answered = ''
    if ($calls.Count -eq 1) { $answered = "$($calls[0].claims.CatholicConnectSync)" }
    Add-Case 'SYNC-1' 'Acutis SaveDiocese: 201, one legacy CreateDiocese call, dbo.LegacyDioceseXref and the administrator''s dbo.LegacyUserXref row stored (ids from the legacy answer)' '201, 1 call, ids > 0' "$($a.Status), $($calls.Count) call, link $link" (($a.Status -eq 201) -and ($calls.Count -eq 1) -and ($link -match '^[1-9]\d*/[1-9]\d*$'))
    Add-Case 'SYNC-2' 'The legacy call carries a valid sync token (claim CatholicConnectSync = true, UserId 0, no DioceseID / SiteLoginID claim)' 'valid, true, 0, none' "$(if ($calls.Count) { "$($calls[0].tokenValid), $answered, $($calls[0].claims.UserId), $($calls[0].claims.DioceseID)$($calls[0].claims.SiteLoginID)" })" (($calls.Count -eq 1) -and $calls[0].tokenValid -and ($answered -eq 'true') -and ("$($calls[0].claims.UserId)" -eq '0') -and (-not $calls[0].claims.DioceseID) -and (-not $calls[0].claims.SiteLoginID))
    Add-Case 'SYNC-3' 'The legacy body: the diocese name, the administrator e-mail and names, the state code, the typed password (only its length is logged), no dioceseId' "name, admin-a, $stateCode, length $($adminSecret.Length)" "$(if ($sent) { "$($sent.name), $($sent.adminEmail), $($sent.state), length $($calls[0].passwordLength)" })" ($sent -and ($sent.name -eq 'E2E Sync Diocese A') -and ($sent.adminEmail -eq "admin-a$domain") -and ($sent.adminFirstName -eq 'Ada') -and ($sent.state -eq $stateCode) -and ($calls[0].passwordLength -eq $adminSecret.Length) -and ($sent.password -eq '***') -and ($null -eq $sent.dioceseId))
    Add-Case 'SYNC-4' 'No password in the answer of the Acutis API' 'absent' $(if ($a.Raw -match [regex]::Escape($adminSecret)) { 'PRESENT' } else { 'absent' }) (-not ($a.Raw -match [regex]::Escape($adminSecret)))
    $legacyDiocese = [int]($link -split '/')[0]
    #endregion

    #region Parish insert / delete through the Acutis API
    $from = (Read-LegacyLog).Count
    $p1 = Call-Form 'POST' "$acutisBase/Parish/SaveParish" (Parish-Form $dA "E2ESP1$suffix" 'E2E Sync Parish One' (New-Secret)) $acutis
    $parish1 = [int]$p1.Json.resultData
    $calls = Wait-SyncCalls 'CreateParish' $from
    Start-Sleep -Milliseconds 500
    $legacyParish1 = Get-ParishLink $parish1
    $from = (Read-LegacyLog).Count
    $up1 = Call-Form 'PUT' "$acutisBase/Parish/UpdateParish" ((Parish-Form $dA "E2ESP1$suffix" 'E2E Sync Parish One Renamed' (New-Secret)) + @{ id = "$parish1" }) $acutis
    $updateCalls = Wait-SyncCalls 'UpdateParish' $from
    $upSent = if ($updateCalls.Count -eq 1) { $updateCalls[0].bodyText | ConvertFrom-Json } else { $null }
    $createAgain = (Sync-Calls 'CreateParish' $from).Count
    $sent = if ($calls.Count -eq 1) { $calls[0].bodyText | ConvertFrom-Json } else { $null }
    Add-Case 'SYNC-5' 'Acutis SaveParish in a linked diocese: 201, one CreateParish call for the legacy diocese (name, code), the negative legacy id stored' "201, 1 call, $legacyDiocese, id < 0" "$($p1.Status), $($calls.Count) call, $(if ($sent) { "$($sent.legacyDioceseId), $($sent.name), $($sent.code)" }), id $legacyParish1" (($p1.Status -eq 201) -and ($calls.Count -eq 1) -and $sent -and ($sent.legacyDioceseId -eq $legacyDiocese) -and ($sent.name -eq 'E2E Sync Parish One') -and ($sent.code -eq "E2ESP1$suffix") -and ([int]$legacyParish1 -lt 0))
    Add-Case 'UPD-1' 'O17: Acutis UpdateParish of a linked parish: 200, no CreateParish, one UpdateParish call with both legacy ids and the new name' "200, 0 create, 1 update, $legacyDiocese/$legacyParish1, E2E Sync Parish One Renamed" "$($up1.Status) $($up1.Message), $createAgain create, $($updateCalls.Count) update, $(if ($upSent) { "$($upSent.legacyDioceseId)/$($upSent.legacyParishId), $($upSent.name)" })" (($up1.Status -eq 200) -and ($createAgain -eq 0) -and ($updateCalls.Count -eq 1) -and $upSent -and ($upSent.legacyDioceseId -eq $legacyDiocese) -and ([string]$upSent.legacyParishId -eq [string]$legacyParish1) -and ($upSent.name -eq 'E2E Sync Parish One Renamed'))
    $from = (Read-LegacyLog).Count
    $del = Call-Json 'DELETE' "$acutisBase/Parish/DeleteParish?id=$parish1" $null $acutis
    $calls = Wait-SyncCalls 'DeleteParish' $from
    $sent = if ($calls.Count -eq 1) { $calls[0].bodyText | ConvertFrom-Json } else { $null }
    $kept = Get-One "SELECT CONCAT(p.IsDeleted, ' ', ISNULL(x.LegacyParishId, 0)) FROM dbo.Parish AS p LEFT JOIN dbo.LegacyParishXref AS x ON x.ParishId = p.Id WHERE p.Id = $parish1"
    Add-Case 'SYNC-6' 'Acutis DeleteParish: 200, one DeleteParish call with the legacy diocese and parish ids; the soft-deleted row keeps its legacy id' "200, 1 call, $legacyDiocese/$legacyParish1, 1 $legacyParish1" "$($del.Status), $($calls.Count) call, $(if ($sent) { "$($sent.legacyDioceseId)/$($sent.legacyParishId)" }), $kept" (($del.Status -eq 200) -and ($calls.Count -eq 1) -and $sent -and ($sent.legacyDioceseId -eq $legacyDiocese) -and ("$($sent.legacyParishId)" -eq $legacyParish1) -and ($kept -eq "1 $legacyParish1"))
    #endregion

    #region Parish insert / delete through the Diocese API (the diocese administrator of diocese A)
    $dioToken = (Call-Json 'POST' "$dioceseBase/Authentication/SignIn" @{ email = "admin-a$domain"; password = $adminSecret } $null).Json.resultData.token
    $parishSecret = New-Secret
    $from = (Read-LegacyLog).Count
    $p2 = Call-Json 'POST' "$dioceseBase/Parish/SaveParish" @{ code = "E2ESP2$suffix"; name = 'E2E Sync Parish Two'; patron = 'Saint Test'; startedOn = '1990-03-01'; establishedOn = '1991-05-02'; addressLine1 = '3 Church Road'; city = 'Springfield'; stateId = $stateId; zipCode = '95014'; countryId = 1; mobile = '(555) 222-4444'; email = "e2esp2$suffix$domain"; adminFirstName = 'Pat'; adminLastName = 'Two'; adminGender = 0; adminEmail = "admin-e2esp2$suffix$domain"; adminPassword = $parishSecret; adminConfirmPassword = $parishSecret } $dioToken
    $parish2 = [int]$p2.Json.resultData
    $calls = Wait-SyncCalls 'CreateParish' $from
    Start-Sleep -Milliseconds 500
    $legacyParish2 = if ($parish2 -gt 0) { Get-ParishLink $parish2 } else { '0' }
    Add-Case 'SYNC-7' 'Diocese API SaveParish (diocese portal): 201, one CreateParish call, the legacy id stored' '201, 1 call, id < 0' "$($p2.Status) $($p2.Message), $($calls.Count) call, id $legacyParish2" (($p2.Status -eq 201) -and ($calls.Count -eq 1) -and ([int]$legacyParish2 -lt 0))
    $from = (Read-LegacyLog).Count
    $p2Body = @{ id = $parish2; code = "E2ESP2$suffix"; name = 'E2E Sync Parish Two Renamed'; patron = 'Saint Test'; startedOn = '1990-03-01'; establishedOn = '1991-05-02'; addressLine1 = '4 Church Road'; city = 'Springfield'; stateId = $stateId; zipCode = '95014'; countryId = 1; mobile = '(555) 222-4444'; email = "e2esp2$suffix$domain"; adminFirstName = 'Pat'; adminLastName = 'Two'; adminGender = 0; adminEmail = "admin-e2esp2$suffix$domain"; adminPassword = $parishSecret; adminConfirmPassword = $parishSecret }
    $up2 = if ($parish2 -gt 0) { Call-Json 'PUT' "$dioceseBase/Parish/UpdateParish" $p2Body $dioToken } else { [pscustomobject]@{ Status = 0 } }
    $updateCalls = Wait-SyncCalls 'UpdateParish' $from
    $upSent = if ($updateCalls.Count -eq 1) { $updateCalls[0].bodyText | ConvertFrom-Json } else { $null }
    Add-Case 'UPD-2' 'O17: Diocese API UpdateParish (diocese portal) of a linked parish: 200 and one UpdateParish call with its legacy id and the new name and address' "200, 1 call, $legacyParish2, E2E Sync Parish Two Renamed, 4 Church Road" "$($up2.Status) $($up2.Message), $($updateCalls.Count) call, $(if ($upSent) { "$($upSent.legacyParishId), $($upSent.name), $($upSent.address)" })" (($up2.Status -eq 200) -and ($updateCalls.Count -eq 1) -and $upSent -and ([string]$upSent.legacyParishId -eq [string]$legacyParish2) -and ($upSent.name -eq 'E2E Sync Parish Two Renamed') -and ($upSent.address -eq '4 Church Road'))
    $from = (Read-LegacyLog).Count
    $profile = Call-Json 'PUT' "$dioceseBase/Diocese/UpdateDiocese" @{ name = 'E2E Sync Diocese A'; startedOn = '2000-01-01'; establishedOn = '2000-01-01'; addressLine1 = 'E2E Profile Road 9'; city = 'Springfield'; stateId = $stateId; countryId = 1; zipCode = '95014'; email = "diocese-a$domain"; mobile = '5551234567' } $dioToken
    $updateCalls = Wait-SyncCalls 'UpdateDiocese' $from
    $upSent = if ($updateCalls.Count -eq 1) { $updateCalls[0].bodyText | ConvertFrom-Json } else { $null }
    Add-Case 'UPD-3' 'O17: the Diocese Profile save of the diocese portal: 200 and one UpdateDiocese call with the legacy diocese and the new address' "200, 1 call, $legacyDiocese, E2E Profile Road 9" "$($profile.Status) $($profile.Message), $($updateCalls.Count) call, $(if ($upSent) { "$($upSent.legacyDioceseId), $($upSent.address)" })" (($profile.Status -eq 200) -and ($updateCalls.Count -eq 1) -and $upSent -and ($upSent.legacyDioceseId -eq $legacyDiocese) -and ($upSent.address -eq 'E2E Profile Road 9'))
    $from = (Read-LegacyLog).Count
    $del = if ($parish2 -gt 0) { Call-Json 'DELETE' "$dioceseBase/Parish/DeleteParish?id=$parish2" $null $dioToken } else { [pscustomobject]@{ Status = 0 } }
    $calls = Wait-SyncCalls 'DeleteParish' $from
    Add-Case 'SYNC-8' 'Diocese API DeleteParish: 200 and one DeleteParish call' '200, 1 call' "$($del.Status), $($calls.Count) call" (($del.Status -eq 200) -and ($calls.Count -eq 1))
    #endregion

    #region Legacy API down: the save succeeds, the link stays empty; the next update retries (random password) and copies the waiting parish
    Stop-Process -Id $legacy.Id -Force; $legacy = $null
    Start-Sleep -Milliseconds 500
    $b = Call-Form 'POST' "$acutisBase/Diocese/SaveDiocese" (Diocese-Form "E2ESB$suffix" 'E2E Sync Diocese B' "admin-b$domain" (New-Secret)) $acutis
    $dB = [int]$b.Json.resultData
    $linkB = Get-DioceseLink $dB
    Add-Case 'DOWN-1' 'Legacy API down: Acutis SaveDiocese still answers 201 "Saved successfully." and the link stays empty' '201 Saved successfully. 0/0' "$($b.Status) $($b.Message) $linkB" (($b.Status -eq 201) -and ($b.Message -eq 'Saved successfully.') -and ($linkB -eq '0/0'))
    $p3 = Call-Form 'POST' "$acutisBase/Parish/SaveParish" (Parish-Form $dB "E2ESP3$suffix" 'E2E Sync Parish Three' (New-Secret)) $acutis
    $parish3 = [int]$p3.Json.resultData
    $before = (Read-LegacyLog).Count
    $legacy = Start-Legacy
    $p3link = Get-ParishLink $parish3
    Add-Case 'DOWN-2' 'A parish of the unlinked diocese B is saved (201) and not copied (no legacy link)' '201 0' "$($p3.Status) $p3link" (($p3.Status -eq 201) -and ($p3link -eq '0'))
    $from = (Read-LegacyLog).Count
    $form = Diocese-Form "E2ESB$suffix" 'E2E Sync Diocese B' "admin-b$domain" ''
    $form['id'] = "$dB"
    $u = Call-Form 'PUT' "$acutisBase/Diocese/UpdateDiocese" $form $acutis
    $createCalls = Wait-SyncCalls 'CreateDiocese' $from
    $parishCalls = Wait-SyncCalls 'CreateParish' $from
    Start-Sleep -Milliseconds 500
    $linkB = Get-DioceseLink $dB
    $p3link = Get-ParishLink $parish3
    Add-Case 'RETRY-1' 'The next Acutis UpdateDiocese (no new password) retries: 200, one CreateDiocese call with a random 16-character password, link stored' '200, 1 call, length 16, ids > 0' "$($u.Status), $($createCalls.Count) call, length $(if ($createCalls.Count) { $createCalls[0].passwordLength }), $linkB" (($u.Status -eq 200) -and ($createCalls.Count -eq 1) -and ($createCalls[0].passwordLength -eq 16) -and ($linkB -match '^[1-9]\d*/[1-9]\d*$'))
    Add-Case 'RETRY-2' 'After the late link the waiting parish of diocese B is copied (one CreateParish call, legacy id stored)' '1 call, id < 0' "$($parishCalls.Count) call, id $p3link" (($parishCalls.Count -eq 1) -and ([int]$p3link -lt 0))
    $from = (Read-LegacyLog).Count
    $form['name'] = 'E2E Sync Diocese B Renamed'
    $form['isClosed'] = 'true'
    $u2 = Call-Form 'PUT' "$acutisBase/Diocese/UpdateDiocese" $form $acutis
    $legacyB = [int]($linkB -split '/')[0]
    $updateCalls = Wait-SyncCalls 'UpdateDiocese' $from
    $upSent = if ($updateCalls.Count -eq 1) { $updateCalls[0].bodyText | ConvertFrom-Json } else { $null }
    Add-Case 'RETRY-3' 'O17: an update of a linked diocese creates nothing and sends one UpdateDiocese call with the legacy diocese, the new name and the closed state' "200, 0 create, 1 update, $legacyB, E2E Sync Diocese B Renamed, True" "$($u2.Status), $((Sync-Calls 'Create' $from).Count) create, $($updateCalls.Count) update, $(if ($upSent) { "$($upSent.legacyDioceseId), $($upSent.name), $($upSent.isClosed)" })" (($u2.Status -eq 200) -and ((Sync-Calls 'Create' $from).Count -eq 0) -and ($updateCalls.Count -eq 1) -and $upSent -and ($upSent.legacyDioceseId -eq $legacyB) -and ($upSent.name -eq 'E2E Sync Diocese B Renamed') -and ($upSent.isClosed -eq $true))
    #endregion

    #region Diocese delete -> legacy soft delete
    $null = Call-Json 'DELETE' "$acutisBase/Parish/DeleteParish?id=$parish3" $null $acutis
    $from = (Read-LegacyLog).Count
    $legacyB = [int]($linkB -split '/')[0]
    $dd = Call-Json 'DELETE' "$acutisBase/Diocese/DeleteDiocese?id=$dB" $null $acutis
    $calls = Wait-SyncCalls 'DeleteDiocese' $from
    $sent = if ($calls.Count -eq 1) { $calls[0].bodyText | ConvertFrom-Json } else { $null }
    Add-Case 'SYNC-9' 'Acutis DeleteDiocese: 200 and one DeleteDiocese call with the legacy diocese id' "200, 1 call, $legacyB" "$($dd.Status) $($dd.Message), $($calls.Count) call, $(if ($sent) { $sent.legacyDioceseId })" (($dd.Status -eq 200) -and ($calls.Count -eq 1) -and $sent -and ($sent.legacyDioceseId -eq $legacyB))
    $logText = Get-Content $legacyLog -Raw
    $leak = ($logText -match [regex]::Escape($adminSecret)) -or ($logText -match [regex]::Escape($acutisSecret))
    Add-Case 'SEC-1' 'No password reaches the fake legacy log (bodies logged with "***")' 'none' $(if ($leak) { 'LEAKED' } else { 'none' }) (-not $leak)
    $allSync = @((Read-LegacyLog) | Where-Object { $_.url -like '/api/v1/CatholicConnectSync/*' })
    $invalid = @($allSync | Where-Object { -not $_.tokenValid }).Count
    Add-Case 'KEY-1' 'O18: every sync call (also the inline CreateDiocese of the ParishAcutis API, which has no shared key) is signed with the sync-only key' "$($allSync.Count) calls, 0 invalid" "$($allSync.Count) calls, $invalid invalid" (($allSync.Count -gt 0) -and ($invalid -eq 0))
    Start-Sleep -Seconds 2
    $waiting = Get-One "SELECT COUNT(*) FROM dbo.LegacySyncQueue WHERE (Kind IN (1, 3) AND EntityId IN ($dA, $dB)) OR (Kind IN (2, 4) AND EntityId IN ($parish1, $parish2, $parish3))"
    Add-Case 'QUEUE-1' 'O18: the worker ended every queue row of this run (none waiting, none given up)' '0' $waiting ($waiting -eq '0')
    #endregion
}
finally
{
    foreach ($process in @($acutisApi, $dioceseApi, $legacy)) { if ($process) { Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue } }
    Remove-Item Env:LegacyDioceseApi__BaseUrl, Env:LegacyDioceseApi__SyncTimeoutSeconds, Env:ASPNETCORE_URLS -ErrorAction SilentlyContinue
    try { Remove-E2eData } catch { Write-Output "Cleanup failed: $($_.Exception.Message)" }
    if ($baseline) { $after = Get-Counts; Add-Case 'CLEAN-1' 'Every e2e row is removed (dioceses / parishes / users / Acutis users / rights as at the start)' $baseline $after ($after -eq $baseline) }
    Remove-Item $legacyLog -ErrorAction SilentlyContinue
    Remove-Item Env:SQLCMDPASSWORD -ErrorAction SilentlyContinue
}

$results | Format-Table -AutoSize -Wrap | Out-String -Width 250
$failed = @($results | Where-Object Status -ne 'Pass').Count
Write-Output "Result: $($results.Count - $failed) of $($results.Count) passed"
exit $failed
