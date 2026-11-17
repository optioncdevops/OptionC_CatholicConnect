# End-to-end checks of Diocese phase 3, item 3.6 (Pastor Transfer: list, parish options, transfer with displacement, swap, associate and assistant moves, validation, all-or-nothing, rights)
# against a running Diocese API and a database that scripts 001 to 085 and 1.GoLiveScript/001 were applied to. Usage (the API must be running; direct: http://localhost:5083, through the
# gateway: http://localhost:5080/diocese):
#   $env:E2E_ADMIN_EMAIL = 'admin@local.test'; $env:E2E_ADMIN_PASSWORD = '<the password of the diocese administrator>'
#   powershell -File e2e-phase3-transfer.ps1 [-BaseUrl http://localhost:5083] [-SqlServer .\SQLEXPRESS] [-Database optionccom_parish_local] [-UseUserSecrets]
# The database is reached with Windows authentication (-E) unless -UseUserSecrets is given, which reads ConnectionStrings:ConnString from the user-secrets of the Diocese API project (the shared
# development server). No password is written to a file or printed. Everything the script makes (parishes, pastors, accounts, history) has an e-mail ending @e2e-transfer.local and is removed
# in the finally block, as is the temporary access right.
param(
    [string]$BaseUrl = 'http://localhost:5083',
    [string]$SqlServer = '.\SQLEXPRESS',
    [string]$Database = 'optionccom_parish_local',
    [switch]$UseUserSecrets
)

$ErrorActionPreference = 'Stop'
$email = $env:E2E_ADMIN_EMAIL
$password = $env:E2E_ADMIN_PASSWORD
if (-not $email -or -not $password) { throw 'Set E2E_ADMIN_EMAIL and E2E_ADMIN_PASSWORD (the Diocese administrator) in the environment.' }
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$featureId = 33
$domain = '@e2e-transfer.local'
$strong = 'Tmp#' + ([guid]::NewGuid().ToString('N').Substring(0, 12)) + 'Aa9'

#region Database access
$sqlArguments = @('-S', $SqlServer, '-d', $Database, '-C', '-I', '-b', '-W', '-h', '-1', '-s', '|')
if ($UseUserSecrets)
{
    $project = Join-Path $repo 'Source\Backend\src\Services\Diocese\CatholicConnect.Diocese.API'
    $line = (dotnet user-secrets list --project $project) | Where-Object { $_ -like 'ConnectionStrings:ConnString*' } | Select-Object -First 1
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
#endregion

#region Helpers
$results = New-Object System.Collections.Generic.List[object]
function Add-Case([string]$id, [string]$case, [string]$expected, [string]$actual, [bool]$pass)
{
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Expected = $expected; Actual = $actual; Status = $(if ($pass) { 'Pass' } else { 'Fail' }) })
}

function ConvertTo-Answer([int]$status, [string]$raw)
{
    $parsed = $null
    if ($raw) { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = $status; Raw = $raw; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }) }
}

function Invoke-Api([string]$method, [string]$controller, [string]$action, $body, [string]$token, [string]$query = '')
{
    $headers = @{}
    if ($token) { $headers['Authorization'] = "Bearer $token" }
    $arguments = @{ Uri = "$BaseUrl/api/v1/$controller/$action$query"; Method = $method; Headers = $headers; UseBasicParsing = $true }
    if ($null -ne $body) { $arguments['Body'] = ($body | ConvertTo-Json -Compress -Depth 8); $arguments['ContentType'] = 'application/json' }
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
        $reader = New-Object System.IO.StreamReader($failure.GetResponseStream())
        $raw = $reader.ReadToEnd()
    }
    return ConvertTo-Answer $status $raw
}

function New-PriestBody([string]$first, [string]$last, [string]$contact, [int]$role, $parishId)
{
    return @{
        roleId = $role; parishId = $parishId; firstName = $first; lastName = $last; birthDate = '1970-05-01'; bloodGroupId = $script:bloodGroupId; designationId = $script:designationId
        contactEmail = $contact; mobile = '(555) 123-4567'; addressLine1 = '1 Church Street'; city = 'Springfield'; stateId = $script:stateId; zipCode = '12345'; countryId = $script:countryId
        mailingSameAsAddress = $true; hasPortalAccess = $false; isLocked = $false; isActive = $true
    }
}

function Add-Priest($token, $body) { return Invoke-Api 'POST' 'Priest' 'SavePriest' $body $token }

function New-Move([int]$userId, [int]$parishId, [int]$roleId) { return @{ userId = $userId; targetParishId = $parishId; targetRoleId = $roleId } }

function Send-Transfer($token, [object[]]$moves) { return Invoke-Api 'POST' 'PastorTransfer' 'TransferPastors' @{ moves = $moves } $token }

function Set-Right([int]$dioceseId, [int]$roleId, [int]$value)
{
    Invoke-Sql "IF EXISTS (SELECT 1 FROM Diocese.ModuleRight WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = $featureId) UPDATE Diocese.ModuleRight SET AccessRight = $value WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = $featureId ELSE INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight) VALUES ($dioceseId, $roleId, $featureId, $value)" | Out-Null
}

# The pastor of a parish ('null' when none).
function Get-ParishPastor([int]$parishId) { return Invoke-Sql "SELECT ISNULL(CAST(PastorId AS varchar(12)), 'null') FROM dbo.Parish WHERE Id = $parishId" }

# Where a person serves and with which role: 'parishId|roleId'.
function Get-Person([int]$userId) { return Invoke-Sql "SELECT ISNULL(CAST(ParishId AS varchar(12)), 'null') + '|' + CAST(PrimaryRoleId AS varchar(4)) FROM dbo.UserDetails WHERE Id = $userId" }

# The history of a person: 'open/closed' counts.
function Get-History([int]$userId) { return Invoke-Sql "SELECT CAST(COUNT(CASE WHEN DateTo IS NULL THEN 1 END) AS varchar(4)) + '/' + CAST(COUNT(CASE WHEN DateTo IS NOT NULL THEN 1 END) AS varchar(4)) FROM dbo.PriestHistory WHERE UserId = $userId" }

# The open posting of a person: 'parishId|roleId|transferredBy'.
function Get-OpenPosting([int]$userId) { return Invoke-Sql "SELECT CAST(ParishId AS varchar(12)) + '|' + CAST(RoleId AS varchar(4)) + '|' + ISNULL(CAST(TransferredBy AS varchar(12)), 'null') FROM dbo.PriestHistory WHERE UserId = $userId AND DateTo IS NULL" }

# The associate and assistant pastors of a parish: 'userId:role,...' in user order.
function Get-Clergy([int]$parishId) { return Invoke-Sql "SELECT ISNULL(STRING_AGG(CAST(UserId AS varchar(12)) + ':' + CAST(RoleId AS varchar(4)), ',') WITHIN GROUP (ORDER BY UserId), 'none') FROM dbo.ParishClergy WHERE ParishId = $parishId" }

# Everything a transfer may change, for the fixtures, as one string (to prove that a refused transfer changed nothing).
function Get-Snapshot([int[]]$parishes, [int[]]$people)
{
    $parts = @()
    foreach ($p in $parishes) { $parts += "P$($p):$(Get-ParishPastor $p):$(Get-Clergy $p)" }
    foreach ($u in $people) { $parts += "U$($u):$(Get-Person $u):$(Get-History $u)" }
    return ($parts -join ';')
}

function Remove-E2eData([int]$dioceseId)
{
    Invoke-Sql @"
DECLARE @u TABLE (Id int PRIMARY KEY);
INSERT INTO @u SELECT Id FROM dbo.UserDetails WHERE Email LIKE N'%$domain';
INSERT INTO @u SELECT p.UserId FROM Diocese.Person AS p WHERE p.ContactEmail LIKE N'%$domain' AND p.UserId NOT IN (SELECT Id FROM @u);
DECLARE @p TABLE (Id int PRIMARY KEY);
INSERT INTO @p SELECT Id FROM dbo.Parish WHERE Email LIKE N'%$domain';
DELETE FROM dbo.PriestHistory WHERE UserId IN (SELECT Id FROM @u) OR ParishId IN (SELECT Id FROM @p);
DELETE FROM dbo.ParishClergy WHERE UserId IN (SELECT Id FROM @u) OR ParishId IN (SELECT Id FROM @p);
DELETE FROM Diocese.PersonFormation WHERE UserId IN (SELECT Id FROM @u);
DELETE FROM Diocese.PersonEducation WHERE UserId IN (SELECT Id FROM @u);
DELETE FROM Diocese.PersonSacrament WHERE UserId IN (SELECT Id FROM @u);
DELETE FROM Diocese.Person WHERE UserId IN (SELECT Id FROM @u);
DELETE FROM dbo.UserRole WHERE UserId IN (SELECT Id FROM @u);
UPDATE dbo.Parish SET PastorId = NULL, AdminUserId = NULL WHERE Id IN (SELECT Id FROM @p);
UPDATE dbo.UserDetails SET ParishId = NULL WHERE Id IN (SELECT Id FROM @u);
DELETE FROM dbo.Parish WHERE Id IN (SELECT Id FROM @p);
DELETE FROM dbo.UserDetails WHERE Id IN (SELECT Id FROM @u);
"@ | Out-Null
}
#endregion

$token = $null; $dioceseId = $null; $roleId = $null; $rightBefore = $null; $script:bloodGroupId = 0; $script:designationId = 0; $script:stateId = 0; $script:countryId = 0
try
{
    #region Sign in and remember what to restore
    $signIn = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $email; password = $password } $null
    Add-Case 'TR-1' 'Sign in as the diocese administrator' '200 with a token' "$($signIn.Status)" ($signIn.Status -eq 200 -and $signIn.Data.token)
    $token = $signIn.Data.token
    if (-not $token) { throw 'Cannot continue without a token.' }
    $adminId = [int](Invoke-Sql "SELECT Id FROM dbo.UserDetails WHERE Email = N'$email'")
    $dioceseId = [int](Invoke-Sql "SELECT DioceseId FROM dbo.UserDetails WHERE Id = $adminId")
    $roleId = [int]$signIn.Data.roles[0].roleId
    $rightBefore = (Invoke-Sql "SELECT AccessRight FROM Diocese.ModuleRight WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = $featureId")
    Remove-E2eData $dioceseId
    Set-Right $dioceseId $roleId 1
    #endregion

    #region Anonymous
    $anonList = Invoke-Api 'GET' 'PastorTransfer' 'GetTransferPastors' $null $null
    $anonParishes = Invoke-Api 'GET' 'PastorTransfer' 'GetTransferParishes' $null $null
    $anonTransfer = Invoke-Api 'POST' 'PastorTransfer' 'TransferPastors' @{ moves = @(New-Move 1 1 6) } $null
    Add-Case 'TR-2' 'Anonymous calls are refused' 'list 401, parishes 401, transfer 401' "$($anonList.Status) $($anonParishes.Status) $($anonTransfer.Status)" ($anonList.Status -eq 401 -and $anonParishes.Status -eq 401 -and $anonTransfer.Status -eq 401)
    #endregion

    #region Fixture: three parishes (through the real Parish API) and the people (through the real Pastor API)
    $options = (Invoke-Api 'GET' 'Priest' 'GetPriestOptions' $null $token).Data
    $script:bloodGroupId = [int]$options.bloodGroups[0].id; $script:designationId = [int]$options.designations[0].id
    $state = $options.states[0]; $script:stateId = [int]$state.id; $script:countryId = [int]$state.countryId
    $parishIds = @()
    foreach ($n in 1..3)
    {
        $parishBody = @{ code = "E2ET$n"; name = "E2E Transfer Parish $n"; patron = 'Saint Test'; startedOn = '1990-01-01'; establishedOn = '1990-01-01'; addressLine1 = '2 Church Street'; city = 'Springfield'; stateId = $script:stateId; zipCode = '12345'; countryId = $script:countryId
            mobile = '(555) 123-4567'; email = "parish$n$domain"; adminFirstName = 'Parishadmin'; adminLastName = @('Parishone', 'Parishtwo', 'Parishthree')[$n - 1]; adminGender = 0; adminEmail = "parishadmin$n$domain"; adminPassword = $strong; adminConfirmPassword = $strong }
        $made = Invoke-Api 'POST' 'Parish' 'SaveParish' $parishBody $token
        if ($made.Status -ne 201) { throw "Could not create the test parish $($n): $($made.Status) $($made.Raw)" }
        $parishIds += [int]$made.Data
    }
    $p1 = $parishIds[0]; $p2 = $parishIds[1]; $p3 = $parishIds[2]
    $alpha = Add-Priest $token (New-PriestBody 'E2eAlpha' 'E2eXferAlpha' "alpha$domain" 6 $p1); $alphaId = [int]$alpha.Data
    $bravo = Add-Priest $token (New-PriestBody 'E2eBravo' 'E2eXferBravo' "bravo$domain" 6 $p2); $bravoId = [int]$bravo.Data
    $charlie = Add-Priest $token (New-PriestBody 'E2eCharlie' 'E2eXferCharlie' "charlie$domain" 11 $p1); $charlieId = [int]$charlie.Data
    $delta = Add-Priest $token (New-PriestBody 'E2eDelta' 'E2eXferDelta' "delta$domain" 12 $p1); $deltaId = [int]$delta.Data
    $foxtrot = Add-Priest $token (New-PriestBody 'E2eFoxtrot' 'E2eXferFoxtrot' "foxtrot$domain" 6 $null); $foxtrotId = [int]$foxtrot.Data
    $echo = Add-Priest $token (New-PriestBody 'E2eEcho' 'E2eXferEcho' "echo$domain" 4 $null); $echoId = [int]$echo.Data
    if ($echoId -eq 0) { $echoId = [int](Invoke-Sql "SELECT TOP 1 Id FROM dbo.UserDetails WHERE DioceseId = $dioceseId AND PrimaryRoleId = 4 AND IsDeleted = 0 ORDER BY Id") }
    $fixtureOk = ($alphaId -gt 0 -and $bravoId -gt 0 -and $charlieId -gt 0 -and $deltaId -gt 0 -and $foxtrotId -gt 0)
    Add-Case 'TR-3' 'The fixture: 3 parishes, a pastor in parish 1 and in parish 2, an associate and an assistant in parish 1, an unposted pastor' 'all created' "parishes $($parishIds -join ','), people $alphaId,$bravoId,$charlieId,$deltaId,$foxtrotId" $fixtureOk
    if (-not $fixtureOk) { throw 'The fixture could not be created.' }
    $everyone = @($alphaId, $bravoId, $charlieId, $deltaId, $foxtrotId)
    #endregion

    #region Parish options
    $parishes = Invoke-Api 'GET' 'PastorTransfer' 'GetTransferParishes' $null $token
    $listed = @($parishes.Data | ForEach-Object { [int]$_.id })
    $shape = $parishes.Data | Where-Object { $_.id -eq $p1 } | Select-Object -First 1
    Add-Case 'TR-4' 'The parish options list the live main parishes with name and city' '200; the three test parishes with "E2E Transfer Parish 1" and "Springfield"' "$($parishes.Status) listed $($listed.Count)" ($parishes.Status -eq 200 -and $listed -contains $p1 -and $listed -contains $p2 -and $listed -contains $p3 -and $shape.name -eq 'E2E Transfer Parish 1' -and $shape.city -eq 'Springfield')
    #endregion

    #region List
    $list = Invoke-Api 'GET' 'PastorTransfer' 'GetTransferPastors' $null $token '?pageNumber=1&pageSize=50&search=E2e'
    $items = @($list.Data.items)
    $alphaRow = $items | Where-Object { $_.id -eq $alphaId }
    $foxRow = $items | Where-Object { $_.id -eq $foxtrotId }
    Add-Case 'TR-5' 'The list holds the five pastors, associates and assistants and no bishop' '200; total 5; ids match; bishop absent' "$($list.Status) total $($list.Data.totalCount) items $($items.Count)" ($list.Status -eq 200 -and $list.Data.totalCount -eq 5 -and $items.Count -eq 5 -and -not ($items | Where-Object { $_.id -eq $echoId }))
    Add-Case 'TR-6' 'A posted row shows its parish, role and time in post; an unposted row shows none' 'parish "E2E Transfer Parish 1, Springfield", role Pastor, non-empty time; unposted: no parish and an empty time' "alpha: $($alphaRow.parishName) / $($alphaRow.roleName) / $($alphaRow.yearsInPost); foxtrot: $($foxRow.parishName) / [$($foxRow.yearsInPost)]" ($alphaRow.parishName -eq 'E2E Transfer Parish 1, Springfield' -and $alphaRow.roleName -eq 'Pastor' -and $alphaRow.yearsInPost -and $null -eq $foxRow.parishName -and -not $foxRow.yearsInPost)
    $byLast = Invoke-Api 'GET' 'PastorTransfer' 'GetTransferPastors' $null $token '?pageNumber=1&pageSize=50&search=E2e&sortBy=lastName&sortDescending=true'
    $names = @($byLast.Data.items | ForEach-Object { $_.lastName })
    Add-Case 'TR-7' 'Sort by last name, descending' 'Foxtrot first, Alpha last' ($names -join ',') ($names[0] -eq 'E2eXferFoxtrot' -and $names[$names.Count - 1] -eq 'E2eXferAlpha')
    $byRole = Invoke-Api 'GET' 'PastorTransfer' 'GetTransferPastors' $null $token '?pageNumber=1&pageSize=50&search=E2e&sortBy=roleName'
    $byParish = Invoke-Api 'GET' 'PastorTransfer' 'GetTransferPastors' $null $token '?pageNumber=1&pageSize=50&search=E2e&sortBy=parishName'
    $byDate = Invoke-Api 'GET' 'PastorTransfer' 'GetTransferPastors' $null $token '?pageNumber=1&pageSize=50&search=E2e&sortBy=dateFrom&sortDescending=true'
    $unknown = Invoke-Api 'GET' 'PastorTransfer' 'GetTransferPastors' $null $token '?pageNumber=1&pageSize=50&search=E2e&sortBy=password'
    Add-Case 'TR-8' 'Sort by role, by parish and by date; an unknown column falls back to the default order (no error, no leak)' '200 and 5 rows each' "$($byRole.Status) $($byParish.Status) $($byDate.Status) $($unknown.Status)" ($byRole.Status -eq 200 -and $byParish.Status -eq 200 -and $byDate.Status -eq 200 -and $unknown.Status -eq 200 -and @($byRole.Data.items).Count -eq 5 -and @($unknown.Data.items).Count -eq 5)
    $pageTwo = Invoke-Api 'GET' 'PastorTransfer' 'GetTransferPastors' $null $token '?pageNumber=2&pageSize=2&search=E2e&sortBy=firstName'
    Add-Case 'TR-9' 'Paging: page 2 of size 2' '2 rows, total 5, page number 2' "$(@($pageTwo.Data.items).Count) rows, total $($pageTwo.Data.totalCount), page $($pageTwo.Data.pageNumber)" (@($pageTwo.Data.items).Count -eq 2 -and $pageTwo.Data.totalCount -eq 5 -and $pageTwo.Data.pageNumber -eq 2)
    $search = Invoke-Api 'GET' 'PastorTransfer' 'GetTransferPastors' $null $token '?pageNumber=1&pageSize=10&search=E2eXferBr'
    $searchFirst = Invoke-Api 'GET' 'PastorTransfer' 'GetTransferPastors' $null $token '?pageNumber=1&pageSize=10&search=E2eCha'
    Add-Case 'TR-10' 'Search is a prefix of the last or the first name' 'one row each (Bravo, Charlie)' "$($search.Data.totalCount) / $($searchFirst.Data.totalCount)" ($search.Data.totalCount -eq 1 -and $search.Data.items[0].id -eq $bravoId -and $searchFirst.Data.totalCount -eq 1 -and $searchFirst.Data.items[0].id -eq $charlieId)
    $filterP1 = Invoke-Api 'GET' 'PastorTransfer' 'GetTransferPastors' $null $token "?pageNumber=1&pageSize=50&search=E2e&parishId=$p1"
    $filterAll = Invoke-Api 'GET' 'PastorTransfer' 'GetTransferPastors' $null $token '?pageNumber=1&pageSize=50&search=E2e&parishId=0'
    $p1Ids = @($filterP1.Data.items | ForEach-Object { [int]$_.id }) | Sort-Object
    Add-Case 'TR-11' 'The parish filter limits the list; 0 means every parish' 'parish 1: alpha, charlie, delta; 0: all five' "p1 $($p1Ids -join ','), all $($filterAll.Data.totalCount)" ((($p1Ids -join ',') -eq ((@($alphaId, $charlieId, $deltaId) | Sort-Object) -join ',')) -and $filterAll.Data.totalCount -eq 5)
    $badPage = Invoke-Api 'GET' 'PastorTransfer' 'GetTransferPastors' $null $token '?pageNumber=0&pageSize=10'
    $badSize = Invoke-Api 'GET' 'PastorTransfer' 'GetTransferPastors' $null $token '?pageNumber=1&pageSize=1000'
    $badFilter = Invoke-Api 'GET' 'PastorTransfer' 'GetTransferPastors' $null $token '?pageNumber=1&pageSize=10&parishId=-5'
    $badSort = Invoke-Api 'GET' 'PastorTransfer' 'GetTransferPastors' $null $token '?pageNumber=1&pageSize=10&sortBy=a;drop'
    Add-Case 'TR-12' 'Bad list values are refused before the database' '400 for page 0, page size 1000, parish -5 and a sort column with a semicolon' "$($badPage.Status) $($badSize.Status) $($badFilter.Status) $($badSort.Status)" ($badPage.Status -eq 400 -and $badSize.Status -eq 400 -and $badFilter.Status -eq 400 -and $badSort.Status -eq 400)
    #endregion

    #region Transfer: a pastor takes a parish that has a pastor
    $t1 = Send-Transfer $token @(New-Move $bravoId $p1 6)
    Add-Case 'TR-13' 'Move the pastor of parish 2 to parish 1, which has a pastor' '200 Transferred Successfully., 1 person moved' "$($t1.Status) $($t1.Message) data $($t1.Data)" ($t1.Status -eq 200 -and $t1.Message -eq 'Transferred Successfully.' -and $t1.Data -eq 1)
    $afterP1 = Get-ParishPastor $p1; $afterP2 = Get-ParishPastor $p2
    Add-Case 'TR-14' 'Parish 1 now has the moved pastor, parish 2 has none' "p1 $bravoId, p2 null" "p1 $afterP1, p2 $afterP2" ($afterP1 -eq "$bravoId" -and $afterP2 -eq 'null')
    $alphaNow = Get-Person $alphaId; $bravoNow = Get-Person $bravoId
    Add-Case 'TR-15' 'The displaced pastor is detached and keeps his role; the moved pastor is posted to parish 1' "alpha null|6, bravo $p1|6" "alpha $alphaNow, bravo $bravoNow" ($alphaNow -eq 'null|6' -and $bravoNow -eq "$p1|6")
    $alphaHist = Get-History $alphaId; $bravoHist = Get-History $bravoId
    Add-Case 'TR-16' 'History: the displaced pastor has his posting closed; the moved pastor has the old one closed and a new one open' 'alpha 0/1, bravo 1/1' "alpha $alphaHist, bravo $bravoHist" ($alphaHist -eq '0/1' -and $bravoHist -eq '1/1')
    $posting = Get-OpenPosting $bravoId
    Add-Case 'TR-17' 'The new posting names the parish, the role and the signed-in user as the one who transferred (from the token)' "$p1|6|$adminId" "$posting" ($posting -eq "$p1|6|$adminId")
    #endregion

    #region Transfer: a swap between two parishes
    $t2a = Send-Transfer $token @(New-Move $alphaId $p2 6)
    $t2 = Send-Transfer $token @((New-Move $bravoId $p2 6), (New-Move $alphaId $p1 6))
    $swapState = "p1 $(Get-ParishPastor $p1), p2 $(Get-ParishPastor $p2), alpha $(Get-Person $alphaId), bravo $(Get-Person $bravoId)"
    Add-Case 'TR-18' 'Swap two pastors between two parishes in one call' "200; p1 $alphaId, p2 $bravoId; alpha $p1|6, bravo $p2|6" "$($t2a.Status) $($t2.Status) $($t2.Data); $swapState" ($t2a.Status -eq 200 -and $t2.Status -eq 200 -and $t2.Data -eq 2 -and $swapState -eq "p1 $alphaId, p2 $bravoId, alpha $p1|6, bravo $p2|6")
    $swapOpen = (Get-History $alphaId) + ' ' + (Get-History $bravoId)
    Add-Case 'TR-19' 'After the swap each pastor still has exactly one open posting' 'alpha 1/2, bravo 1/2 (two moves each)' $swapOpen ((Get-History $alphaId) -eq '1/2' -and (Get-History $bravoId) -eq '1/2')
    #endregion

    #region Transfer: associate and assistant pastors and an unposted pastor
    $t3 = Send-Transfer $token @((New-Move $charlieId $p3 11), (New-Move $deltaId $p3 12), (New-Move $foxtrotId $p3 6))
    $clergyP1 = Get-Clergy $p1; $clergyP3 = Get-Clergy $p3
    $expectedP3 = ((@("${charlieId}:11", "${deltaId}:12") | Sort-Object { [int]($_.Split(':')[0]) }) -join ',')
    Add-Case 'TR-20' 'Move an associate, an assistant and an unposted pastor to parish 3' "200, 3 moved; parish 1 clergy none; parish 3 clergy $expectedP3 and pastor $foxtrotId" "$($t3.Status) data $($t3.Data); p1 $clergyP1; p3 $clergyP3, pastor $(Get-ParishPastor $p3)" ($t3.Status -eq 200 -and $t3.Data -eq 3 -and $clergyP1 -eq 'none' -and $clergyP3 -eq $expectedP3 -and (Get-ParishPastor $p3) -eq "$foxtrotId")
    $people = "charlie $(Get-Person $charlieId), delta $(Get-Person $deltaId), foxtrot $(Get-Person $foxtrotId)"
    Add-Case 'TR-21' 'The accounts follow: parish and role of each' "charlie $p3|11, delta $p3|12, foxtrot $p3|6" $people ($people -eq "charlie $p3|11, delta $p3|12, foxtrot $p3|6")
    $histBefore = (Get-History $foxtrotId)
    $noop = Send-Transfer $token @(New-Move $foxtrotId $p3 6)
    Add-Case 'TR-22' 'A person who is already in that parish and role is a no-change' '200 No Changes To Save., data 0, history unchanged' "$($noop.Status) $($noop.Message) data $($noop.Data), history $(Get-History $foxtrotId) (was $histBefore)" ($noop.Status -eq 200 -and $noop.Message -eq 'No Changes To Save.' -and $noop.Data -eq 0 -and (Get-History $foxtrotId) -eq $histBefore)
    $role = Send-Transfer $token @(New-Move $charlieId $p3 12)
    Add-Case 'TR-23' 'Change the role in the same parish (associate to assistant)' '200, 1 moved; clergy row and account role follow' "$($role.Status) data $($role.Data), clergy $(Get-Clergy $p3), charlie $(Get-Person $charlieId)" ($role.Status -eq 200 -and $role.Data -eq 1 -and (Get-Clergy $p3) -match "${charlieId}:12" -and (Get-Person $charlieId) -eq "$p3|12")
    #endregion

    #region Validation answers 400 before the database
    $snap = Get-Snapshot $parishIds $everyone
    $empty = Invoke-Api 'POST' 'PastorTransfer' 'TransferPastors' @{ moves = @() } $token
    $noBody = Invoke-Api 'POST' 'PastorTransfer' 'TransferPastors' @{ } $token
    Add-Case 'TR-24' 'No moves' '400 Select At Least One Pastor To Transfer.' "$($empty.Status) $($noBody.Status)" ($empty.Status -eq 400 -and $empty.Raw -match 'Select At Least One Pastor To Transfer' -and $noBody.Status -eq 400)
    $tooMany = Send-Transfer $token @(1..201 | ForEach-Object { New-Move $_ $p1 11 })
    Add-Case 'TR-25' 'More than 200 moves' '400 A Transfer Can Hold At Most 200 Pastors.' "$($tooMany.Status)" ($tooMany.Status -eq 400 -and $tooMany.Raw -match 'At Most 200')
    $badRole = Send-Transfer $token @(New-Move $alphaId $p1 8)
    $badRoleBishop = Send-Transfer $token @(New-Move $alphaId $p1 4)
    Add-Case 'TR-26' 'A target role that is not Pastor, Associate Pastor or Assistant Pastor (religious man, bishop)' '400 The Role Must Be Pastor, Associate Pastor Or Assistant Pastor.' "$($badRole.Status) $($badRoleBishop.Status)" ($badRole.Status -eq 400 -and $badRole.Raw -match 'The Role Must Be' -and $badRoleBishop.Status -eq 400)
    $twice = Send-Transfer $token @((New-Move $alphaId $p2 6), (New-Move $alphaId $p3 11))
    Add-Case 'TR-27' 'A person twice in one transfer' '400 A Pastor Can Be Transferred Only Once.' "$($twice.Status)" ($twice.Status -eq 400 -and $twice.Raw -match 'Transferred Only Once')
    $twoPastors = Send-Transfer $token @((New-Move $alphaId $p2 6), (New-Move $bravoId $p2 6))
    Add-Case 'TR-28' 'Two pastors to the same parish' '400 Only One Pastor Can Be Assigned To A Parish.' "$($twoPastors.Status)" ($twoPastors.Status -eq 400 -and $twoPastors.Raw -match 'Only One Pastor Can Be Assigned')
    $noIds = Send-Transfer $token @(@{ userId = 0; targetParishId = 0; targetRoleId = 6 })
    Add-Case 'TR-29' 'A move with no person and no parish' '400 with both messages' "$($noIds.Status)" ($noIds.Status -eq 400 -and $noIds.Raw -match 'Pastor Is Required' -and $noIds.Raw -match 'Transfer To Parish Is Required')
    Add-Case 'TR-30' 'The refused requests saved nothing' 'the snapshot is unchanged' 'compared' ((Get-Snapshot $parishIds $everyone) -eq $snap)
    #endregion

    #region Server rules answer 422 and save nothing
    $bishopMove = Send-Transfer $token @(New-Move $echoId $p1 6)
    Add-Case 'TR-31' 'A bishop cannot be transferred' "422 Person $echoId Is Not An Active Pastor, Associate Pastor Or Assistant Pastor Of This Diocese." "$($bishopMove.Status) $($bishopMove.Message)" ($bishopMove.Status -eq 422 -and $bishopMove.Message -eq "Person $echoId Is Not An Active Pastor, Associate Pastor Or Assistant Pastor Of This Diocese.")
    $ghost = Send-Transfer $token @(New-Move 2147483000 $p1 6)
    Add-Case 'TR-32' 'A person who does not exist' '422 naming the person' "$($ghost.Status) $($ghost.Message)" ($ghost.Status -eq 422 -and $ghost.Message -like 'Person 2147483000 Is Not*')
    $ghostParish = Send-Transfer $token @(New-Move $alphaId 2147483000 6)
    Add-Case 'TR-33' 'A parish that does not exist' '422 The Parish To Transfer To Is Not Valid.' "$($ghostParish.Status) $($ghostParish.Message)" ($ghostParish.Status -eq 422 -and $ghostParish.Message -eq 'The Parish To Transfer To Is Not Valid.')
    $beforeMixed = Get-Snapshot $parishIds $everyone
    $mixed = Send-Transfer $token @((New-Move $alphaId $p2 6), (New-Move $bravoId 2147483000 6))
    Add-Case 'TR-34' 'All or nothing: one valid move and one invalid move' '422 and the valid move was not saved either' "$($mixed.Status) $($mixed.Message)" ($mixed.Status -eq 422 -and (Get-Snapshot $parishIds $everyone) -eq $beforeMixed)
    Invoke-Sql "UPDATE dbo.UserDetails SET IsActive = 0 WHERE Id = $deltaId" | Out-Null
    $inactive = Send-Transfer $token @(New-Move $deltaId $p1 12)
    Invoke-Sql "UPDATE dbo.UserDetails SET IsActive = 1 WHERE Id = $deltaId" | Out-Null
    Add-Case 'TR-35' 'A disabled account cannot be transferred' '422 naming the person' "$($inactive.Status) $($inactive.Message)" ($inactive.Status -eq 422 -and $inactive.Message -like "Person $deltaId Is Not*")
    #endregion

    #region Another diocese is out of reach
    $other = Invoke-Sql "SELECT TOP 1 Id FROM dbo.Diocese WHERE Id <> $dioceseId ORDER BY Id"
    if ($other -and "$other" -match '^\d+$')
    {
        $otherId = [int]$other
        $foreignUser = [int](Invoke-Sql "INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES ($otherId, N'foreign$domain', 0x01, N'E2eForeign', N'E2eXferForeign', 6); SELECT CAST(SCOPE_IDENTITY() AS int)")
        $foreignParish = [int](Invoke-Sql "INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email) SELECT $otherId, N'E2EF1', N'E2E Foreign Parish', N'Saint', '1990-01-01', '1990-01-01', N'1 St', N'Town', N'12345', $($script:countryId), N'(555) 123-4567', N'foreign-parish$domain'; SELECT CAST(SCOPE_IDENTITY() AS int)")
        $fPerson = Send-Transfer $token @(New-Move $foreignUser $p1 11)
        $fParish = Send-Transfer $token @(New-Move $alphaId $foreignParish 6)
        $fList = Invoke-Api 'GET' 'PastorTransfer' 'GetTransferPastors' $null $token '?pageNumber=1&pageSize=50&search=E2eXferForeign'
        $fOptions = Invoke-Api 'GET' 'PastorTransfer' 'GetTransferParishes' $null $token
        $fRow = Invoke-Sql "SELECT ISNULL(CAST(ParishId AS varchar(12)), 'null') FROM dbo.UserDetails WHERE Id = $foreignUser"
        Add-Case 'TR-36' 'A person or a parish of another diocese cannot be used, listed or offered' 'person 422, parish 422, not listed, parish not offered, row untouched' "$($fPerson.Status) $($fParish.Status) total $($fList.Data.totalCount) offered $(@($fOptions.Data | Where-Object { $_.id -eq $foreignParish }).Count) row $fRow" ($fPerson.Status -eq 422 -and $fParish.Status -eq 422 -and $fList.Data.totalCount -eq 0 -and @($fOptions.Data | Where-Object { $_.id -eq $foreignParish }).Count -eq 0 -and $fRow -eq 'null')
        Invoke-Sql "DELETE FROM dbo.Parish WHERE Id = $foreignParish; DELETE FROM dbo.UserDetails WHERE Id = $foreignUser" | Out-Null
    }
    #endregion

    #region Rights are enforced on the server
    $snapRights = Get-Snapshot $parishIds $everyone
    Set-Right $dioceseId $roleId 2
    $roList = Invoke-Api 'GET' 'PastorTransfer' 'GetTransferPastors' $null $token '?pageNumber=1&pageSize=10'
    $roParishes = Invoke-Api 'GET' 'PastorTransfer' 'GetTransferParishes' $null $token
    $roTransfer = Send-Transfer $token @(New-Move $alphaId $p3 11)
    Add-Case 'TR-37' 'Read Only: reads work, the transfer is refused and nothing changes' 'list 200, parishes 200, transfer 403, snapshot unchanged' "$($roList.Status) $($roParishes.Status) $($roTransfer.Status)" ($roList.Status -eq 200 -and $roParishes.Status -eq 200 -and $roTransfer.Status -eq 403 -and (Get-Snapshot $parishIds $everyone) -eq $snapRights)

    Set-Right $dioceseId $roleId 0
    $denyList = Invoke-Api 'GET' 'PastorTransfer' 'GetTransferPastors' $null $token '?pageNumber=1&pageSize=10'
    $denyParishes = Invoke-Api 'GET' 'PastorTransfer' 'GetTransferParishes' $null $token
    $denyTransfer = Send-Transfer $token @(New-Move $alphaId $p3 11)
    Add-Case 'TR-38' 'Deny: even reading is refused' 'list 403, parishes 403, transfer 403' "$($denyList.Status) $($denyParishes.Status) $($denyTransfer.Status)" ($denyList.Status -eq 403 -and $denyParishes.Status -eq 403 -and $denyTransfer.Status -eq 403 -and (Get-Snapshot $parishIds $everyone) -eq $snapRights)
    #endregion
}
finally
{
    #region Clean up
    if ($dioceseId)
    {
        if ($null -ne $rightBefore -and "$rightBefore" -ne '') { Set-Right $dioceseId $roleId ([int]$rightBefore) }
        else { Invoke-Sql "DELETE FROM Diocese.ModuleRight WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = $featureId" | Out-Null }
        Remove-E2eData $dioceseId
    }
    #endregion
}

$results | Select-Object Id, Status, Case, @{ n = 'Actual'; e = { $a = [string]$_.Actual; if ($a.Length -gt 80) { $a.Substring(0, 80) + '...' } else { $a } } } | Format-Table -AutoSize | Out-String -Width 250 | Write-Host
$failed = @($results | Where-Object { $_.Status -ne 'Pass' })
Write-Host "Cases: $($results.Count), passed: $($results.Count - $failed.Count), failed: $($failed.Count)"
foreach ($f in $failed) { Write-Host ("FAIL $($f.Id): expected [$($f.Expected)] actual [$($f.Actual)]") }
if ($failed.Count -gt 0) { exit 1 }
