# End-to-end checks of Diocese phase 8 (Communication): 5.3 Announcements and 5.4 the Bishop's Message, against a running Diocese API and the database that scripts 001 to 100 were applied to.
# Usage (start the API first; direct: http://localhost:5083, through the gateway: http://localhost:5080/diocese):
#   $env:ASPNETCORE_ENVIRONMENT = 'Development'
#   dotnet run --project Source\Backend\src\Services\Diocese\CatholicConnect.Diocese.API --launch-profile http --no-build
#   powershell -File e2e-phase8.ps1 [-BaseUrl http://localhost:5083] [-UseUserSecrets] [-SqlServer .\SQLEXPRESS] [-Database optionccom_parish_local]
# The database is reached with Windows authentication (-E) unless -UseUserSecrets is given, which reads ConnectionStrings:ConnString from the user-secrets of the Diocese API project (the shared
# development server). No password is written to a file or printed: every password of this script is random, lives in this process (and the environment of the sqlcmd it starts) and dies with it.
# Method (memory note "local-scratch-database"): the script creates TWO temporary fictional dioceses (name starting "E2E Phase8") and their accounts (e-mail ending @e2e.catholicconnect.local), the
# first diocese administrator with 1.GoLiveScript/001_dbo_FirstDioceseAdministrator.sql, runs every case through the real API, and removes everything it made in one guarded transaction (the
# `finally` block); the counts of dioceses, accounts, roles, rights, announcements, audiences, messages, ministries and parishes are compared with the counts it started from. The announcements
# visibility matrix is checked with ten accounts of diocese A (Admin, Bishop, Pastor, two Staff, a ministry Director, a Director of a closed ministry, a plain ministry member, a Religious Men
# user, a Staff user with an added role) and the other diocese.
param(
    [string]$BaseUrl = 'http://localhost:5083',
    [string]$SqlServer = '.\SQLEXPRESS',
    [string]$Database = 'optionccom_parish_local',
    [switch]$UseUserSecrets
)

$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$domain = '@e2e.catholicconnect.local'
$dioceseA = 'E2E Phase8 Diocese A'
$dioceseB = 'E2E Phase8 Diocese B'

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

function Get-One([string]$query) { $first = Invoke-Sql $query | Select-Object -First 1; return "$first".Trim() }
#endregion

#region Helpers
$results = New-Object System.Collections.Generic.List[object]
function Add-Case([string]$id, [string]$case, [string]$expected, [string]$actual, [bool]$pass)
{
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Expected = $expected; Actual = $actual; Status = $(if ($pass) { 'Pass' } else { 'Fail' }) })
}

function New-Secret { return ('Aa1!' + [guid]::NewGuid().ToString('N').Substring(0, 16)) }

function ConvertTo-Answer([int]$status, [string]$raw)
{
    $parsed = $null
    if ($raw) { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = $status; Raw = $raw; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }); Errors = $(if ($parsed) { @($parsed.errors) } else { @() }) }
}

function Invoke-Api([string]$method, [string]$controller, [string]$action, $body, [string]$token, [string]$query = '')
{
    $headers = @{}
    if ($token) { $headers['Authorization'] = "Bearer $token" }
    $arguments = @{ Uri = "$BaseUrl/api/v1/$controller/$action$query"; Method = $method; Headers = $headers; UseBasicParsing = $true }
    if ($null -ne $body) { $arguments['Body'] = ($body | ConvertTo-Json -Compress -Depth 8); $arguments['ContentType'] = 'application/json; charset=utf-8' }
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

function Get-Token([string]$email, [string]$password)
{
    $answer = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $email; password = $password } $null
    if ($answer.Status -ne 200) { return $null }
    return [string]$answer.Data.token
}

function New-Account([int]$dioceseId, [string]$name, [int]$role, [string]$secret)
{
    $env:E2E_SECRET = $secret
    $id = Get-One "DECLARE @p varbinary(512); EXEC dbo.usp_Password_Encrypt @Password = N'`$(E2E_SECRET)', @PasswordEncrypted = @p OUTPUT; INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess) VALUES ($dioceseId, N'$name$domain', @p, N'E2e$name', N'Phase8', $role, 1, 0, 1); SELECT SCOPE_IDENTITY();"
    Remove-Item Env:E2E_SECRET
    return [int]$id
}

function Set-Right([int]$dioceseId, [int]$role, [int]$feature, [int]$value)
{
    Invoke-Sql "IF EXISTS (SELECT 1 FROM Diocese.ModuleRight WHERE DioceseId = $dioceseId AND RoleId = $role AND FeatureId = $feature) UPDATE Diocese.ModuleRight SET AccessRight = $value WHERE DioceseId = $dioceseId AND RoleId = $role AND FeatureId = $feature ELSE INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight) VALUES ($dioceseId, $role, $feature, $value)" | Out-Null
}

function Get-Counts
{
    return Get-One "SELECT CONCAT((SELECT COUNT(*) FROM dbo.Diocese), '/', (SELECT COUNT(*) FROM dbo.UserDetails), '/', (SELECT COUNT(*) FROM dbo.Role), '/', (SELECT COUNT(*) FROM Diocese.ModuleRight), '/', (SELECT COUNT(*) FROM dbo.UserRole), '/', (SELECT COUNT(*) FROM dbo.Announcement), '/', (SELECT COUNT(*) FROM dbo.AnnouncementAudience), '/', (SELECT COUNT(*) FROM Diocese.BishopMessage), '/', (SELECT COUNT(*) FROM Diocese.Ministry), '/', (SELECT COUNT(*) FROM Diocese.MinistryMember), '/', (SELECT COUNT(*) FROM dbo.Parish))"
}

function Remove-E2eData
{
    Invoke-Sql @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @d TABLE (Id int PRIMARY KEY);
INSERT INTO @d SELECT Id FROM dbo.Diocese WHERE Name LIKE N'E2E Phase8%';
DECLARE @u TABLE (Id int PRIMARY KEY);
INSERT INTO @u SELECT Id FROM dbo.UserDetails WHERE Email LIKE N'%$domain';
IF EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id IN (SELECT Id FROM @u) AND ISNULL(DioceseId, 0) NOT IN (SELECT Id FROM @d))
    THROW 50001, 'Guard: an e2e account belongs to a diocese that is not an e2e diocese; nothing was removed.', 1;
IF EXISTS (SELECT 1 FROM dbo.UserDetails WHERE ISNULL(DioceseId, 0) IN (SELECT Id FROM @d) AND Id NOT IN (SELECT Id FROM @u))
    THROW 50002, 'Guard: an e2e diocese has an account that is not an e2e account; nothing was removed.', 1;
DELETE aa FROM dbo.AnnouncementAudience AS aa WHERE aa.AnnouncementId IN (SELECT Id FROM dbo.Announcement WHERE DioceseId IN (SELECT Id FROM @d));
DELETE FROM dbo.Announcement WHERE DioceseId IN (SELECT Id FROM @d);
DELETE FROM Diocese.BishopMessage WHERE DioceseId IN (SELECT Id FROM @d);
DELETE FROM Diocese.MinistryMember WHERE MinistryId IN (SELECT Id FROM Diocese.Ministry WHERE DioceseId IN (SELECT Id FROM @d));
DELETE FROM Diocese.Ministry WHERE DioceseId IN (SELECT Id FROM @d);
DELETE FROM dbo.Parish WHERE DioceseId IN (SELECT Id FROM @d);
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

$today = (Get-Date).ToUniversalTime().Date
function Day([int]$offset) { return $today.AddDays($offset).ToString('yyyy-MM-dd') }
function New-Body([string]$title, [string]$content, [string]$from, $to, [int[]]$audience) { return @{ title = $title; content = $content; dateFrom = $from; dateTo = $to; audienceIds = @($audience) } }
function Get-Titles([string]$token, [string]$query = '?pageNumber=1&pageSize=100')
{
    $answer = Invoke-Api 'GET' 'Announcement' 'GetAnnouncements' $null $token $query
    if ($answer.Status -ne 200) { return "HTTP $($answer.Status)" }
    return ((@($answer.Data.items | ForEach-Object { $_.title }) | Sort-Object) -join '|')
}
function Join-Titles([string[]]$titles) { return (($titles | Sort-Object) -join '|') }
function Find-Row($answer, [string]$title) { return @($answer.Data.items | Where-Object { $_.title -eq $title })[0] }
function Get-AnnouncementId([int]$dioceseId, [string]$title) { return [int](Get-One "SELECT Id FROM dbo.Announcement WHERE DioceseId = $dioceseId AND Title = N'$title' AND ParishId IS NULL AND IsDeleted = 0") }
function Get-Rows([string]$sql) { return [int](Get-One $sql) }
#endregion

$baseline = $null
$dA = 0; $dB = 0
try
{
    $baseline = Get-Counts
    Remove-E2eData

    #region Fictional dioceses, accounts and rights
    $secretAdmin = New-Secret; $secretAdminB = New-Secret
    $env:AdminPassword = $secretAdmin
    $env:DioceseName = $dioceseA; $env:AdminEmail = "admin$domain"; $env:AdminFirstName = 'E2eAdmin'; $env:AdminLastName = 'Phase8'
    & sqlcmd @sqlArguments -i (Join-Path $repo 'Source\Database\1.GoLiveScript\001_dbo_FirstDioceseAdministrator.sql') | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'The go-live script failed for diocese A.' }
    $env:AdminPassword = $secretAdminB; $env:DioceseName = $dioceseB; $env:AdminEmail = "adminb$domain"; $env:AdminFirstName = 'E2eAdminB'
    & sqlcmd @sqlArguments -i (Join-Path $repo 'Source\Database\1.GoLiveScript\001_dbo_FirstDioceseAdministrator.sql') | Out-Null
    $goLiveExit = $LASTEXITCODE
    Remove-Item Env:AdminPassword, Env:DioceseName, Env:AdminEmail, Env:AdminFirstName, Env:AdminLastName
    if ($goLiveExit -ne 0) { throw 'The go-live script failed for diocese B.' }
    $dA = [int](Get-One "SELECT Id FROM dbo.Diocese WHERE Name = N'$dioceseA'")
    $dB = [int](Get-One "SELECT Id FROM dbo.Diocese WHERE Name = N'$dioceseB'")
    $adminId = [int](Get-One "SELECT Id FROM dbo.UserDetails WHERE Email = N'admin$domain'")
    $adminBId = [int](Get-One "SELECT Id FROM dbo.UserDetails WHERE Email = N'adminb$domain'")
    # Rights of diocese A: 4 Bishop Read Only on Announcements (5) and the Bishop's Message (6); 6 Pastor Read/Write on both; 7 Staff Read/Write on 5 and Read Only on 6; 8 Religious Men Read Only on 5
    # and nothing on 6; 5 Vicar General nothing.
    Set-Right $dA 4 5 2; Set-Right $dA 4 6 2
    Set-Right $dA 6 5 1; Set-Right $dA 6 6 1
    Set-Right $dA 7 5 1; Set-Right $dA 7 6 2
    Set-Right $dA 8 5 2
    $ownRoleA = [int](Get-One "INSERT INTO dbo.Role (Name, RoleType, DioceseId) VALUES (N'E2E8 Own Role A', 1, $dA); SELECT SCOPE_IDENTITY();")
    $deletedRoleA = [int](Get-One "INSERT INTO dbo.Role (Name, RoleType, DioceseId, IsDeleted) VALUES (N'E2E8 Deleted Role A', 1, $dA, 1); SELECT SCOPE_IDENTITY();")
    $ownRoleB = [int](Get-One "INSERT INTO dbo.Role (Name, RoleType, DioceseId) VALUES (N'E2E8 Own Role B', 1, $dB); SELECT SCOPE_IDENTITY();")
    $secrets = @{}
    foreach ($n in @('bishop', 'pastor', 'staff', 'staff2', 'head', 'headclosed', 'plain', 'reader', 'denied', 'multi')) { $secrets[$n] = New-Secret }
    $ids = @{}
    $ids['bishop'] = New-Account $dA 'bishop' 4 $secrets['bishop']
    $ids['pastor'] = New-Account $dA 'pastor' 6 $secrets['pastor']
    $ids['staff'] = New-Account $dA 'staff' 7 $secrets['staff']
    $ids['staff2'] = New-Account $dA 'staff2' 7 $secrets['staff2']
    $ids['head'] = New-Account $dA 'head' 7 $secrets['head']
    $ids['headclosed'] = New-Account $dA 'headclosed' 7 $secrets['headclosed']
    $ids['plain'] = New-Account $dA 'plain' 7 $secrets['plain']
    $ids['reader'] = New-Account $dA 'reader' 8 $secrets['reader']
    $ids['denied'] = New-Account $dA 'denied' 5 $secrets['denied']
    $ids['multi'] = New-Account $dA 'multi' 7 $secrets['multi']
    Invoke-Sql "INSERT INTO dbo.UserRole (UserId, RoleId) VALUES ($($ids['multi']), 8)" | Out-Null
    # An active council with a Director (head) and a plain Member (plain), and a closed council whose Director (headclosed) must not count.
    $councilId = [int](Get-One "INSERT INTO Diocese.Ministry (DioceseId, Kind, Name, EstablishedOn, IsActive) VALUES ($dA, 2, N'E2E8 Council', '2020-01-01', 1); SELECT SCOPE_IDENTITY();")
    $closedId = [int](Get-One "INSERT INTO Diocese.Ministry (DioceseId, Kind, Name, EstablishedOn, IsActive) VALUES ($dA, 3, N'E2E8 Closed Commission', '2020-01-01', 0); SELECT SCOPE_IDENTITY();")
    Invoke-Sql "INSERT INTO Diocese.MinistryMember (MinistryId, UserId, ManagementRoleId, DateFrom, Status) VALUES ($councilId, $($ids['head']), 1, '2020-01-01', 1), ($councilId, $($ids['plain']), 8, '2020-01-01', 1), ($closedId, $($ids['headclosed']), 1, '2020-01-01', 1)" | Out-Null

    $admin = Get-Token "admin$domain" $secretAdmin
    $adminB = Get-Token "adminb$domain" $secretAdminB
    $t = @{}
    foreach ($n in $secrets.Keys) { $t[$n] = Get-Token "$n$domain" $secrets[$n] }
    $allTokens = $admin -and $adminB -and (@($t.Values | Where-Object { $_ }).Count -eq 10)
    Add-Case 'SET-1' 'Two fictional dioceses and twelve accounts exist and sign in' '12 tokens' "tokens: $([int][bool]$admin + [int][bool]$adminB + @($t.Values | Where-Object { $_ }).Count) of 12" ([bool]$allTokens)
    if (-not $allTokens) { throw 'Cannot continue without the tokens.' }
    #endregion

    #region Security
    $dummy = New-Body 'E2E8 Security' 'x' (Day 0) $null @(-1)
    $a = @(
        (Invoke-Api 'GET' 'Announcement' 'GetAnnouncements' $null $null), (Invoke-Api 'GET' 'Announcement' 'GetAnnouncement' $null $null '?id=1'), (Invoke-Api 'GET' 'Announcement' 'GetAnnouncementOptions' $null $null),
        (Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' $dummy $null), (Invoke-Api 'PUT' 'Announcement' 'UpdateAnnouncement' (@{ id = 1 } + $dummy) $null), (Invoke-Api 'DELETE' 'Announcement' 'DeleteAnnouncement' $null $null '?id=1'),
        (Invoke-Api 'GET' 'BishopMessage' 'GetMessage' $null $null), (Invoke-Api 'PUT' 'BishopMessage' 'SaveMessage' @{ message = 'x' } $null))
    Add-Case 'SEC-01' 'Every endpoint of both controllers refuses a request without a token' '401 x8' "$(($a | ForEach-Object { $_.Status }) -join ',')" (@($a | Where-Object { $_.Status -eq 401 }).Count -eq 8)

    $d = @(
        (Invoke-Api 'GET' 'Announcement' 'GetAnnouncements' $null $t['denied']), (Invoke-Api 'GET' 'Announcement' 'GetAnnouncement' $null $t['denied'] '?id=1'), (Invoke-Api 'GET' 'Announcement' 'GetAnnouncementOptions' $null $t['denied']),
        (Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' $dummy $t['denied']), (Invoke-Api 'PUT' 'Announcement' 'UpdateAnnouncement' (@{ id = 1 } + $dummy) $t['denied']), (Invoke-Api 'DELETE' 'Announcement' 'DeleteAnnouncement' $null $t['denied'] '?id=1'),
        (Invoke-Api 'GET' 'BishopMessage' 'GetMessage' $null $t['denied']), (Invoke-Api 'PUT' 'BishopMessage' 'SaveMessage' @{ message = 'x' } $t['denied']))
    Add-Case 'SEC-02' 'A role with no right (Deny, no row) gets 403 on every endpoint of both controllers' '403 x8' "$(($d | ForEach-Object { $_.Status }) -join ',')" (@($d | Where-Object { $_.Status -eq 403 }).Count -eq 8)

    $before = Get-Rows "SELECT COUNT(*) FROM dbo.Announcement WHERE DioceseId = $dA"
    $r = @(
        (Invoke-Api 'GET' 'Announcement' 'GetAnnouncements' $null $t['reader']), (Invoke-Api 'GET' 'Announcement' 'GetAnnouncementOptions' $null $t['reader']),
        (Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' $dummy $t['reader']), (Invoke-Api 'PUT' 'Announcement' 'UpdateAnnouncement' (@{ id = 1 } + $dummy) $t['reader']), (Invoke-Api 'DELETE' 'Announcement' 'DeleteAnnouncement' $null $t['reader'] '?id=1'),
        (Invoke-Api 'GET' 'BishopMessage' 'GetMessage' $null $t['reader']))
    Add-Case 'SEC-03' 'Read Only (role 8 on Announcements): reads are allowed, add, update and delete are 403 and write nothing; no right on the Bishop''s Message is 403' '200, 200, 403, 403, 403, 403' "$(($r | ForEach-Object { $_.Status }) -join ', ')" ($r[0].Status -eq 200 -and $r[1].Status -eq 200 -and $r[2].Status -eq 403 -and $r[3].Status -eq 403 -and $r[4].Status -eq 403 -and $r[5].Status -eq 403 -and (Get-Rows "SELECT COUNT(*) FROM dbo.Announcement WHERE DioceseId = $dA") -eq $before)
    #endregion

    #region Audience options
    $o = Invoke-Api 'GET' 'Announcement' 'GetAnnouncementOptions' $null $admin
    $optIds = @($o.Data | ForEach-Object { [int]$_.id })
    $optNames = @($o.Data | ForEach-Object { $_.name })
    $roleNames = @($o.Data | Where-Object { $_.id -gt 0 } | ForEach-Object { $_.name })
    $expectedSpecials = ($optIds[0..3] -join ',') -eq '-1,-3,-5,-6' -and ($optNames[0..3] -join ',') -eq 'All,Parish,Diocese Ministries Head,Parish Ministries Head'
    $hasRoles = (5, 6, 7, 8, 9, 10, 35 | Where-Object { $optIds -contains $_ }).Count -eq 7 -and ($optIds -contains $ownRoleA)
    $hasNot = -not ($optIds | Where-Object { $_ -in @(1, 4, 11, 12, 15, 16, 17, 18, 19, 20, 21, 22, $deletedRoleA, $ownRoleB) })
    Add-Case 'OPT-1' 'Options: the four special audiences first with their names, then the roles by name: global roles of type 0 and 1 and the diocese''s own role; not Admin, Bishop, the two assistants, a ministry position, a deleted role or another diocese''s role' '-1,-3,-5,-6 first; 5-10,35 and the own role; none of 1,4,11,12,15-22' "$($optIds -join ',')" ($o.Status -eq 200 -and $expectedSpecials -and $hasRoles -and $hasNot -and (($roleNames -join ',') -eq (($roleNames | Sort-Object) -join ',')))
    $ob = Invoke-Api 'GET' 'Announcement' 'GetAnnouncementOptions' $null $adminB
    $obIds = @($ob.Data | ForEach-Object { [int]$_.id })
    Add-Case 'OPT-2' 'Another diocese gets its own options: its own role, not diocese A''s' 'own role B yes, own role A no' "B has B role $($obIds -contains $ownRoleB), A role $($obIds -contains $ownRoleA)" ($ob.Status -eq 200 -and ($obIds -contains $ownRoleB) -and -not ($obIds -contains $ownRoleA))
    #endregion

    #region Add: the data the other cases use
    $created = @{}
    $createSpecs = @(
        @{ key = 'all'; who = 'pastor'; title = 'E2E8 All'; aud = @(-1) },
        @{ key = 'staff'; who = 'pastor'; title = 'E2E8 Staff'; aud = @(7) },
        @{ key = 'pastor'; who = 'pastor'; title = 'E2E8 Pastor'; aud = @(6) },
        @{ key = 'head'; who = 'pastor'; title = 'E2E8 Head'; aud = @(-5) },
        @{ key = 'parish'; who = 'pastor'; title = 'E2E8 Parish'; aud = @(-3) },
        @{ key = 'pmh'; who = 'pastor'; title = 'E2E8 PMH'; aud = @(-6) },
        @{ key = 'own'; who = 'pastor'; title = 'E2E8 OwnRole'; aud = @($ownRoleA) },
        @{ key = 'trim'; who = 'pastor'; title = '  E2E8 Trim  '; aud = @(-1, -3, 7) },
        @{ key = 'staffown'; who = 'staff'; title = 'E2E8 StaffOwn'; aud = @(8) },
        @{ key = 'adminonly'; who = 'admin'; title = 'E2E8 Admin Only'; aud = @(5) })
    $statuses = @()
    foreach ($spec in $createSpecs)
    {
        $token = if ($spec.who -eq 'admin') { $admin } else { $t[$spec.who] }
        $answer = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' (New-Body $spec.title "Text of $($spec.key)." (Day -1) (Day 30) $spec.aud) $token
        $statuses += $answer.Status
        $created[$spec.key] = [int]$answer.Data
    }
    $trimRow = Get-One "SELECT CONCAT(Title, '|', CreatedBy, '|', DioceseId, '|', ISNULL(CAST(ParishId AS varchar(12)), 'null'), '|', IsDeleted, '|', (SELECT COUNT(*) FROM dbo.AnnouncementAudience WHERE AnnouncementId = a.Id)) FROM dbo.Announcement AS a WHERE Id = $($created['trim'])"
    Add-Case 'ADD-1' 'Add by the Pastor (Read/Write): 201 Saved successfully. with the new id; the row is the diocese''s own, written by the token user, a diocese announcement (no parish), the title trimmed, three audience rows' "201 x10; row E2E8 Trim|$($ids['pastor'])|$dA|null|0|3" "$($statuses -join ','); $trimRow" (@($statuses | Where-Object { $_ -eq 201 }).Count -eq 10 -and $trimRow -eq "E2E8 Trim|$($ids['pastor'])|$dA|null|0|3")
    $one = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' (New-Body 'E2E8 Creates Message' 'x' (Day 0) $null @(-1)) $t['staff']
    Add-Case 'ADD-2' 'Add answers 201 with the standard text and the id' '201 Saved successfully. id > 0' "$($one.Status) $($one.Message) $($one.Data)" ($one.Status -eq 201 -and $one.Message -eq 'Saved successfully.' -and [int]$one.Data -gt 0)
    Invoke-Api 'DELETE' 'Announcement' 'DeleteAnnouncement' $null $t['staff'] "?id=$($one.Data)" | Out-Null

    $forged = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' (@{ title = 'E2E8 Forged'; content = 'x'; dateFrom = (Day 0); dateTo = $null; audienceIds = @(-1); createdBy = 999999; dioceseId = $dB; parishId = 1 }) $t['staff']
    $forgedRow = Get-One "SELECT CONCAT(CreatedBy, '|', DioceseId, '|', ISNULL(CAST(ParishId AS varchar(12)), 'null')) FROM dbo.Announcement WHERE Id = $([int]$forged.Data)"
    Add-Case 'ADD-3' 'A body that tries to set the author, the diocese or a parish is ignored: the row has the token user and diocese and no parish' "201; $($ids['staff'])|$dA|null" "$($forged.Status); $forgedRow" ($forged.Status -eq 201 -and $forgedRow -eq "$($ids['staff'])|$dA|null")
    Invoke-Api 'DELETE' 'Announcement' 'DeleteAnnouncement' $null $t['staff'] "?id=$($forged.Data)" | Out-Null

    $before = Get-Rows "SELECT COUNT(*) FROM dbo.Announcement WHERE DioceseId = $dA"
    $long = 'x' * 201; $text4001 = 'y' * 4001; $many = @(1..101 | ForEach-Object { $_ })
    $v = @{}
    $v['title'] = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' (New-Body '' 'x' (Day 0) $null @(-1)) $admin
    $v['titleLong'] = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' (New-Body $long 'x' (Day 0) $null @(-1)) $admin
    $v['content'] = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' (New-Body 'E2E8 V' '' (Day 0) $null @(-1)) $admin
    $v['contentLong'] = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' (New-Body 'E2E8 V' $text4001 (Day 0) $null @(-1)) $admin
    $v['from'] = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' @{ title = 'E2E8 V'; content = 'x'; audienceIds = @(-1) } $admin
    $v['toBefore'] = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' (New-Body 'E2E8 V' 'x' (Day 5) (Day 4) @(-1)) $admin
    $v['none'] = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' (New-Body 'E2E8 V' 'x' (Day 0) $null @()) $admin
    $v['many'] = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' (New-Body 'E2E8 V' 'x' (Day 0) $null $many) $admin
    $v['zero'] = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' (New-Body 'E2E8 V' 'x' (Day 0) $null @(0)) $admin
    $v['low'] = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' (New-Body 'E2E8 V' 'x' (Day 0) $null @(-7)) $admin
    $v['twice'] = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' (New-Body 'E2E8 V' 'x' (Day 0) $null @(-1, -1)) $admin
    $v['noId'] = Invoke-Api 'PUT' 'Announcement' 'UpdateAnnouncement' (New-Body 'E2E8 V' 'x' (Day 0) $null @(-1)) $admin
    $msgs = @{ title = 'Announcement Title Is Required.'; titleLong = 'Announcement Title Is Too Long.'; content = 'Announcement Is Required.'; contentLong = 'Announcement Is Too Long.'; from = 'Date From Is Required.'; toBefore = 'Date To Cannot Be Before Date From.'; none = 'Post To Is Required.'; many = 'Too Many Audiences Were Selected.'; zero = 'Every Audience Must Be A Valid Role Or Group, Once.'; low = 'Every Audience Must Be A Valid Role Or Group, Once.'; twice = 'Every Audience Must Be A Valid Role Or Group, Once.'; noId = 'Announcement Is Required.' }
    $bad = @($msgs.Keys | Where-Object { $v[$_].Status -ne 400 -or @($v[$_].Errors).Count -lt 1 -or $v[$_].Errors[0].message -ne $msgs[$_] })
    Add-Case 'ADD-4' 'Validation (400 with the field message, nothing written): no title, a 201-character title, no text, a 4,001-character text, no Date From, Date To before Date From, no audience, 101 audiences, a code 0, a code -7, a code twice, an update without an id' '12 x 400 with the exact text' "$(@($msgs.Keys).Count - $bad.Count) of 12 right; wrong: $(($bad | ForEach-Object { "$_=$($v[$_].Status)/$($v[$_].Errors[0].message)" }) -join '; ')" ($bad.Count -eq 0 -and (Get-Rows "SELECT COUNT(*) FROM dbo.Announcement WHERE DioceseId = $dA") -eq $before)
    $limit = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' (New-Body ('t' * 200) ('c' * 4000) (Day 0) (Day 0) @(-1)) $admin
    Add-Case 'ADD-5' 'A 200-character title, a 4,000-character text and Date To equal to Date From are accepted' '201' "$($limit.Status)" ($limit.Status -eq 201)
    Invoke-Api 'DELETE' 'Announcement' 'DeleteAnnouncement' $null $admin "?id=$($limit.Data)" | Out-Null

    $u1 = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' (New-Body 'E2E8 X1' 'x' (Day 0) $null @(1)) $admin
    $u2 = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' (New-Body 'E2E8 X2' 'x' (Day 0) $null @(4)) $admin
    $u3 = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' (New-Body 'E2E8 X3' 'x' (Day 0) $null @(11)) $admin
    $u4 = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' (New-Body 'E2E8 X4' 'x' (Day 0) $null @(15)) $admin
    $u5 = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' (New-Body 'E2E8 X5' 'x' (Day 0) $null @($deletedRoleA)) $admin
    $u6 = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' (New-Body 'E2E8 X6' 'x' (Day 0) $null @($ownRoleB)) $admin
    $u7 = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' (New-Body 'E2E8 X7' 'x' (Day 0) $null @(-4)) $admin
    $u8 = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' (New-Body 'E2E8 X8' 'x' (Day 0) $null @(-1, 99999)) $admin
    $us = @($u1, $u2, $u3, $u4, $u5, $u6, $u7, $u8)
    Add-Case 'ADD-6' 'An audience the diocese does not offer is 422 One Or More Selected Audiences Are Not Valid. and nothing is saved: Admin, Bishop, Associate Pastor, a ministry position, a deleted role, another diocese''s role, Family Head (-4), an unknown role next to a valid one' '422 x8; no X rows' "$(($us | ForEach-Object { $_.Status }) -join ','); $($us[0].Message); rows $(Get-Rows "SELECT COUNT(*) FROM dbo.Announcement WHERE Title LIKE N'E2E8 X%'")" (@($us | Where-Object { $_.Status -eq 422 -and $_.Message -eq 'One Or More Selected Audiences Are Not Valid.' }).Count -eq 8 -and (Get-Rows "SELECT COUNT(*) FROM dbo.Announcement WHERE Title LIKE N'E2E8 X%'") -eq 0)

    $dup1 = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' (New-Body 'E2E8 All' 'x' (Day 0) $null @(-1)) $t['staff']
    $dup2 = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' (New-Body '  e2e8 all ' 'x' (Day 0) $null @(-1)) $admin
    $otherDiocese = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' (New-Body 'E2E8 All' 'x' (Day 0) $null @(-1)) $adminB
    Add-Case 'ADD-7' 'A title already used in the diocese is 409 An Announcement With This Title Already Exists. (case and surrounding spaces ignored); the same title in another diocese is allowed' '409, 409, 201' "$($dup1.Status) $($dup1.Message); $($dup2.Status); $($otherDiocese.Status)" ($dup1.Status -eq 409 -and $dup1.Message -eq 'An Announcement With This Title Already Exists.' -and $dup2.Status -eq 409 -and $otherDiocese.Status -eq 201)
    #endregion

    #region Visibility: what each user sees
    $all10 = Join-Titles @('E2E8 All', 'E2E8 Staff', 'E2E8 Pastor', 'E2E8 Head', 'E2E8 Parish', 'E2E8 PMH', 'E2E8 OwnRole', 'E2E8 Trim', 'E2E8 StaffOwn', 'E2E8 Admin Only')
    $sAdmin = Get-Titles $admin; $sBishop = Get-Titles $t['bishop']
    Add-Case 'VIS-1' 'Admin and Bishop (Read Only) see every announcement of the diocese (10)' $all10 "admin: $sAdmin; bishop equal: $($sBishop -eq $sAdmin)" ($sAdmin -eq $all10 -and $sBishop -eq $all10)
    $sPastor = Get-Titles $t['pastor']
    $pastorOwn = Join-Titles @('E2E8 All', 'E2E8 Staff', 'E2E8 Pastor', 'E2E8 Head', 'E2E8 Parish', 'E2E8 PMH', 'E2E8 OwnRole', 'E2E8 Trim')
    Add-Case 'VIS-2' 'The Pastor sees the eight he wrote (whatever the audience) and none of the others (the Religious Men one, the Vicar General one)' $pastorOwn $sPastor ($sPastor -eq $pastorOwn)
    $sStaff = Get-Titles $t['staff']; $sStaff2 = Get-Titles $t['staff2']
    $staffExp = Join-Titles @('E2E8 All', 'E2E8 Staff', 'E2E8 Trim', 'E2E8 StaffOwn')
    $staff2Exp = Join-Titles @('E2E8 All', 'E2E8 Staff', 'E2E8 Trim')
    Add-Case 'VIS-3' 'Staff sees what is posted to All and to Staff plus what he or she wrote; a second Staff user sees the first two only' "staff: $staffExp; staff2: $staff2Exp" "staff: $sStaff; staff2: $sStaff2" ($sStaff -eq $staffExp -and $sStaff2 -eq $staff2Exp)
    $sHead = Get-Titles $t['head']; $sClosed = Get-Titles $t['headclosed']; $sPlain = Get-Titles $t['plain']
    $headExp = Join-Titles @('E2E8 All', 'E2E8 Staff', 'E2E8 Trim', 'E2E8 Head')
    Add-Case 'VIS-4' 'An active Director of an active council also sees the Diocese Ministries Head announcement; a Director of a closed commission and a plain member do not' "head: $headExp; closed and plain: $staff2Exp" "head: $sHead; closed: $sClosed; plain: $sPlain" ($sHead -eq $headExp -and $sClosed -eq $staff2Exp -and $sPlain -eq $staff2Exp)
    $sReader = Get-Titles $t['reader']; $sMulti = Get-Titles $t['multi']
    $readerExp = Join-Titles @('E2E8 All', 'E2E8 Trim', 'E2E8 StaffOwn')
    $multiExp = Join-Titles @('E2E8 All', 'E2E8 Staff', 'E2E8 Trim', 'E2E8 StaffOwn')
    Add-Case 'VIS-5' 'A Religious Men user sees All and the Religious Men post; a Staff user with an added Religious Men role sees both audiences' "reader: $readerExp; multi: $multiExp" "reader: $sReader; multi: $sMulti" ($sReader -eq $readerExp -and $sMulti -eq $multiExp)
    $sB = Get-Titles $adminB
    Add-Case 'VIS-6' 'Another diocese''s Admin sees only its own announcement (the one with the same title), none of diocese A''s' 'E2E8 All (its own)' $sB ($sB -eq 'E2E8 All')
    $own = Invoke-Api 'GET' 'Announcement' 'GetAnnouncements' $null $t['pastor'] '?pageNumber=1&pageSize=100'
    $adm = Invoke-Api 'GET' 'Announcement' 'GetAnnouncements' $null $admin '?pageNumber=1&pageSize=100'
    $authorFlags = (@($own.Data.items | Where-Object { $_.isAuthor }).Count -eq 8) -and (@($adm.Data.items | Where-Object { $_.isAuthor }).Count -eq 1) -and ((Find-Row $adm 'E2E8 Admin Only').isAuthor -eq $true)
    $multiRow = Find-Row $adm 'E2E8 Trim'
    Add-Case 'VIS-7' 'isAuthor is true only on the rows the signed-in user wrote (Pastor 8 of 8, Admin 1 of 10); Post To is the audience names joined (All, Parish, Staff)' 'pastor 8, admin 1; "All, Parish, Staff"' "pastor $(@($own.Data.items | Where-Object { $_.isAuthor }).Count), admin $(@($adm.Data.items | Where-Object { $_.isAuthor }).Count); '$($multiRow.postTo)'" ($authorFlags -and $multiRow.postTo -eq 'All, Parish, Staff' -and $multiRow.dateTo -ne $null)
    $ordered = (Find-Row $adm 'E2E8 Head').postTo -eq 'Diocese Ministries Head' -and (Find-Row $adm 'E2E8 PMH').postTo -eq 'Parish Ministries Head' -and (Find-Row $adm 'E2E8 OwnRole').postTo -eq 'E2E8 Own Role A'
    Add-Case 'VIS-8' 'Post To names: the special names, and a diocese''s own role by its name' 'Diocese Ministries Head; Parish Ministries Head; E2E8 Own Role A' "$((Find-Row $adm 'E2E8 Head').postTo); $((Find-Row $adm 'E2E8 PMH').postTo); $((Find-Row $adm 'E2E8 OwnRole').postTo)" $ordered
    #endregion

    #region Paging, search and sort
    $p1 = Invoke-Api 'GET' 'Announcement' 'GetAnnouncements' $null $admin '?pageNumber=1&pageSize=3'
    $p4 = Invoke-Api 'GET' 'Announcement' 'GetAnnouncements' $null $admin '?pageNumber=4&pageSize=3'
    $p5 = Invoke-Api 'GET' 'Announcement' 'GetAnnouncements' $null $admin '?pageNumber=5&pageSize=3'
    Add-Case 'LST-1' 'Paging on the server: page size 3 of 10 gives 3, 3rd page 3, 4th page 1, 5th page 0, the total always 10' '3/10, 1/10, 0/10' "$(@($p1.Data.items).Count)/$($p1.Data.totalCount), $(@($p4.Data.items).Count)/$($p4.Data.totalCount), $(@($p5.Data.items).Count)/$($p5.Data.totalCount); page $($p1.Data.pageNumber) size $($p1.Data.pageSize)" (@($p1.Data.items).Count -eq 3 -and $p1.Data.totalCount -eq 10 -and @($p4.Data.items).Count -eq 1 -and $p4.Data.totalCount -eq 10 -and @($p5.Data.items).Count -eq 0 -and $p1.Data.pageNumber -eq 1 -and $p1.Data.pageSize -eq 3)
    $ta = Invoke-Api 'GET' 'Announcement' 'GetAnnouncements' $null $admin '?pageNumber=1&pageSize=100&sortBy=title&sortDescending=false'
    $td = Invoke-Api 'GET' 'Announcement' 'GetAnnouncements' $null $admin '?pageNumber=1&pageSize=100&sortBy=title&sortDescending=true'
    $titlesAsc = @($ta.Data.items | ForEach-Object { $_.title }); $titlesDesc = @($td.Data.items | ForEach-Object { $_.title })
    Add-Case 'LST-2' 'Sort by title ascending and descending is a real sort on the server' 'ascending A to Z, descending reversed' "$($titlesAsc[0]) ... $($titlesAsc[-1]); $($titlesDesc[0])" (($titlesAsc -join '|') -eq (($titlesAsc | Sort-Object) -join '|') -and ($titlesDesc -join '|') -eq ((@($titlesAsc))[-1..-10] -join '|'))
    $s1 = Invoke-Api 'GET' 'Announcement' 'GetAnnouncements' $null $admin '?pageNumber=1&pageSize=100&search=E2E8%20Pa'
    $s2 = Invoke-Api 'GET' 'Announcement' 'GetAnnouncements' $null $admin '?pageNumber=1&pageSize=100&search=e2e8%20staff'
    $s3 = Invoke-Api 'GET' 'Announcement' 'GetAnnouncements' $null $admin '?pageNumber=1&pageSize=100&search=Nothing'
    Add-Case 'LST-3' 'Search is a prefix of the title, without case: "E2E8 Pa" finds Parish and Pastor, "e2e8 staff" finds Staff and StaffOwn, an unknown prefix finds none' '2, 2, 0 (totals equal)' "$(@($s1.Data.items).Count)/$($s1.Data.totalCount), $(@($s2.Data.items).Count)/$($s2.Data.totalCount), $(@($s3.Data.items).Count)/$($s3.Data.totalCount)" (@($s1.Data.items).Count -eq 2 -and $s1.Data.totalCount -eq 2 -and @($s2.Data.items).Count -eq 2 -and $s2.Data.totalCount -eq 2 -and @($s3.Data.items).Count -eq 0 -and $s3.Data.totalCount -eq 0)
    $bq1 = Invoke-Api 'GET' 'Announcement' 'GetAnnouncements' $null $admin '?pageNumber=0&pageSize=10'
    $bq2 = Invoke-Api 'GET' 'Announcement' 'GetAnnouncements' $null $admin '?pageNumber=1&pageSize=100000'
    Add-Case 'LST-4' 'A page 0 and a page size over the maximum are 400' '400, 400' "$($bq1.Status), $($bq2.Status)" ($bq1.Status -eq 400 -and $bq2.Status -eq 400)
    #endregion

    #region The date rule and the previous-announcements range
    $dates = @(
        @{ title = 'E2E8 DT Past'; from = (Day -30); to = (Day -10) }, @{ title = 'E2E8 DT EndsToday'; from = (Day -5); to = (Day 0) }, @{ title = 'E2E8 DT Scheduled'; from = (Day 5); to = (Day 40) },
        @{ title = 'E2E8 DT OpenEnded'; from = (Day -60); to = $null }, @{ title = 'E2E8 DT OldPast'; from = (Day -100); to = (Day -90) })
    $dst = @($dates | ForEach-Object { (Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' (New-Body $_.title 'x' $_.from $_.to @(-1)) $admin).Status })
    $cur = Get-Titles $admin '?pageNumber=1&pageSize=100&search=E2E8%20DT'
    Add-Case 'DT-1' 'Current announcements (no range): Date To today or later or empty - one that ends today, a scheduled one and an open-ended one show; a past one and an old one do not' 'E2E8 DT EndsToday, OpenEnded, Scheduled' "$($dst -join ',') $cur" (@($dst | Where-Object { $_ -eq 201 }).Count -eq 5 -and $cur -eq (Join-Titles @('E2E8 DT EndsToday', 'E2E8 DT OpenEnded', 'E2E8 DT Scheduled')))
    $rng = Get-Titles $admin "?pageNumber=1&pageSize=100&search=E2E8%20DT&fromDate=$(Day -120)&toDate=$(Day -1)"
    Add-Case 'DT-2' 'Previous announcements (range 120 days back to yesterday): those that start inside it and end empty or not after its end: Past, OldPast and the open-ended one that started inside; not the one that ends today, not the scheduled one' 'E2E8 DT OldPast, OpenEnded, Past' $rng ($rng -eq (Join-Titles @('E2E8 DT OldPast', 'E2E8 DT OpenEnded', 'E2E8 DT Past')))
    $sd = (Invoke-Api 'GET' 'Announcement' 'GetAnnouncements' $null $admin '?pageNumber=1&pageSize=100&search=E2E8%20DT').Data.items | ForEach-Object { $_.title }
    $sf = (Invoke-Api 'GET' 'Announcement' 'GetAnnouncements' $null $admin '?pageNumber=1&pageSize=100&search=E2E8%20DT&sortBy=dateFrom&sortDescending=false').Data.items | ForEach-Object { $_.title }
    $st = (Invoke-Api 'GET' 'Announcement' 'GetAnnouncements' $null $admin '?pageNumber=1&pageSize=100&search=E2E8%20DT&sortBy=dateTo&sortDescending=false').Data.items | ForEach-Object { $_.title }
    $sx = (Invoke-Api 'GET' 'Announcement' 'GetAnnouncements' $null $admin '?pageNumber=1&pageSize=100&search=E2E8%20DT&sortBy=nonsense').Data.items | ForEach-Object { $_.title }
    Add-Case 'DT-3' 'Sort: the default (and an unknown column) is Date From with the latest first; dateFrom ascending reverses it; dateTo ascending puts the open-ended one first' 'default Scheduled, EndsToday, OpenEnded; dateFrom asc OpenEnded, EndsToday, Scheduled; dateTo asc OpenEnded, EndsToday, Scheduled' "$($sd -join ', ') | $($sf -join ', ') | $($st -join ', ') | $($sx -join ', ')" (($sd -join ',') -eq 'E2E8 DT Scheduled,E2E8 DT EndsToday,E2E8 DT OpenEnded' -and ($sx -join ',') -eq ($sd -join ',') -and ($sf -join ',') -eq 'E2E8 DT OpenEnded,E2E8 DT EndsToday,E2E8 DT Scheduled' -and ($st -join ',') -eq 'E2E8 DT OpenEnded,E2E8 DT EndsToday,E2E8 DT Scheduled')
    $rr = Invoke-Api 'GET' 'Announcement' 'GetAnnouncements' $null $t['reader'] "?pageNumber=1&pageSize=10&fromDate=$(Day -120)&toDate=$(Day -1)"
    $rb = Invoke-Api 'GET' 'Announcement' 'GetAnnouncements' $null $t['bishop'] "?pageNumber=1&pageSize=10&fromDate=$(Day -120)&toDate=$(Day -1)"
    $rs = Get-Titles $t['staff'] "?pageNumber=1&pageSize=100&search=E2E8%20DT&fromDate=$(Day -120)&toDate=$(Day -1)"
    Add-Case 'DT-4' 'The range is for users who may change announcements: a Read Only user (Religious Men, the Bishop) asking for it is 403 You Do Not Have Permission To View Previous Announcements.; Staff (Read/Write) gets it' '403, 403, Staff gets the three' "$($rr.Status) $($rr.Message); $($rb.Status); staff $rs" ($rr.Status -eq 403 -and $rr.Message -eq 'You Do Not Have Permission To View Previous Announcements.' -and $rb.Status -eq 403 -and $rs -eq (Join-Titles @('E2E8 DT OldPast', 'E2E8 DT OpenEnded', 'E2E8 DT Past')))
    $rv1 = Invoke-Api 'GET' 'Announcement' 'GetAnnouncements' $null $admin "?fromDate=$(Day -10)"
    $rv2 = Invoke-Api 'GET' 'Announcement' 'GetAnnouncements' $null $admin "?toDate=$(Day -10)"
    $rv3 = Invoke-Api 'GET' 'Announcement' 'GetAnnouncements' $null $admin "?fromDate=$(Day 0)&toDate=$(Day -10)"
    Add-Case 'DT-5' 'Range validation: only a start, only an end, an end before the start are 400 with the field message' '400 Both From Date And To Date Are Required. x2; 400 To Date Cannot Be Before From Date.' "$($rv1.Status) $($rv1.Errors[0].message); $($rv2.Status) $($rv2.Errors[0].message); $($rv3.Status) $($rv3.Errors[0].message)" ($rv1.Status -eq 400 -and $rv1.Errors[0].message -eq 'Both From Date And To Date Are Required.' -and $rv2.Status -eq 400 -and $rv2.Errors[0].message -eq 'Both From Date And To Date Are Required.' -and $rv3.Status -eq 400 -and $rv3.Errors[0].message -eq 'To Date Cannot Be Before From Date.')
    #endregion

    #region Get by id
    $g = Invoke-Api 'GET' 'Announcement' 'GetAnnouncement' $null $admin "?id=$($created['trim'])"
    $gAud = @($g.Data.audiences | ForEach-Object { "$($_.id):$($_.name)" }) -join ','
    Add-Case 'GET-1' 'Get by id (Admin, not the author): the text, the dates, isAuthor false, the audience as { id, name } in the option order' '200; Text of trim.; false; -1:All,-3:Parish,7:Staff' "$($g.Status); $($g.Data.content); $($g.Data.isAuthor); $gAud" ($g.Status -eq 200 -and $g.Data.content -eq 'Text of trim.' -and $g.Data.isAuthor -eq $false -and $g.Data.title -eq 'E2E8 Trim' -and $gAud -eq '-1:All,-3:Parish,7:Staff' -and $g.Data.dateTo)
    $gp = Invoke-Api 'GET' 'Announcement' 'GetAnnouncement' $null $t['pastor'] "?id=$($created['trim'])"
    $gs2 = Invoke-Api 'GET' 'Announcement' 'GetAnnouncement' $null $t['staff2'] "?id=$($created['pastor'])"
    $gs2ok = Invoke-Api 'GET' 'Announcement' 'GetAnnouncement' $null $t['staff2'] "?id=$($created['staff'])"
    $gr = Invoke-Api 'GET' 'Announcement' 'GetAnnouncement' $null $t['reader'] "?id=$($created['head'])"
    $gh = Invoke-Api 'GET' 'Announcement' 'GetAnnouncement' $null $t['head'] "?id=$($created['head'])"
    $gb = Invoke-Api 'GET' 'Announcement' 'GetAnnouncement' $null $adminB "?id=$($created['all'])"
    $gu = Invoke-Api 'GET' 'Announcement' 'GetAnnouncement' $null $admin '?id=99999999'
    Add-Case 'GET-2' 'Visibility on get: the author isAuthor true; an announcement outside the user''s audience, another diocese''s and an unknown id are 404 No record found.; one in the audience (Staff role, ministry Director) is 200' 'author true; 404 (staff2 Pastor-only); 200; 404 reader Head; 200 head; 404 other diocese; 404 unknown' "$($gp.Data.isAuthor); $($gs2.Status); $($gs2ok.Status); $($gr.Status); $($gh.Status); $($gb.Status); $($gu.Status) $($gu.Message)" ($gp.Status -eq 200 -and $gp.Data.isAuthor -eq $true -and $gs2.Status -eq 404 -and $gs2ok.Status -eq 200 -and $gr.Status -eq 404 -and $gh.Status -eq 200 -and $gb.Status -eq 404 -and $gu.Status -eq 404 -and $gu.Message -eq 'No record found.')
    $plain = "<script>alert(1)</script> & <b>bold</b>`nsecond line"
    $pt = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' (New-Body 'E2E8 Plain Text' $plain (Day 0) $null @(-1)) $t['staff']
    $ptg = Invoke-Api 'GET' 'Announcement' 'GetAnnouncement' $null $t['staff'] "?id=$($pt.Data)"
    $dbText = Get-One "SELECT Content FROM dbo.Announcement WHERE Id = $([int]$pt.Data)"
    Add-Case 'GET-3' 'The text is plain text: markup and a line break are stored and returned exactly as typed (the page shows it as text, never as HTML)' 'the same text' "equal: $($ptg.Data.content -eq $plain); db starts: $($dbText.Substring(0, 8))" ($pt.Status -eq 201 -and $ptg.Data.content -eq $plain -and $dbText.StartsWith('<script>'))
    #endregion

    #region Update (the author only)
    $ownId = $created['pastor']
    $up = Invoke-Api 'PUT' 'Announcement' 'UpdateAnnouncement' (@{ id = $ownId } + (New-Body 'E2E8 Pastor Changed' 'New text.' (Day -2) (Day 10) @(-1, 8))) $t['pastor']
    $upRow = Get-One "SELECT CONCAT(Title, '|', Content, '|', CreatedBy, '|', UpdatedBy, '|', DioceseId, '|', (SELECT COUNT(*) FROM dbo.AnnouncementAudience WHERE AnnouncementId = $ownId), '|', (SELECT COUNT(*) FROM dbo.AnnouncementAudience WHERE AnnouncementId = $ownId AND AudienceId IN (-1, 8))) FROM dbo.Announcement WHERE Id = $ownId"
    Add-Case 'UPD-1' 'The author updates: 200 Updated successfully.; the values change, the audience is replaced (6 gone, -1 and 8 now), UpdatedBy is the author, CreatedBy and the diocese are unchanged' "200; E2E8 Pastor Changed|New text.|$($ids['pastor'])|$($ids['pastor'])|$dA|2|2" "$($up.Status) $($up.Message); $upRow" ($up.Status -eq 200 -and $up.Message -eq 'Updated successfully.' -and $upRow -eq "E2E8 Pastor Changed|New text.|$($ids['pastor'])|$($ids['pastor'])|$dA|2|2")
    $same = Invoke-Api 'PUT' 'Announcement' 'UpdateAnnouncement' (@{ id = $ownId } + (New-Body 'E2E8 Pastor Changed' 'New text.' (Day -2) (Day 10) @(-1, 8))) $t['pastor']
    Add-Case 'UPD-2' 'Saving the same values again (same title, the row itself excluded from the title check) succeeds' '200' "$($same.Status)" ($same.Status -eq 200)
    $nb = Invoke-Api 'PUT' 'Announcement' 'UpdateAnnouncement' (@{ id = $ownId } + (New-Body 'E2E8 Pastor Changed' 'Hacked.' (Day 0) $null @(-1))) $admin
    $ns = Invoke-Api 'PUT' 'Announcement' 'UpdateAnnouncement' (@{ id = $ownId } + (New-Body 'E2E8 Pastor Changed' 'Hacked.' (Day 0) $null @(-1))) $t['staff']
    $content = Get-One "SELECT Content FROM dbo.Announcement WHERE Id = $ownId"
    Add-Case 'UPD-3' 'Not the author: even the Admin (Read/Write) is 403 Only The Author Can Edit Or Delete This Announcement.; nothing changes' '403, 403; text still New text.' "$($nb.Status) $($nb.Message); $($ns.Status); $content" ($nb.Status -eq 403 -and $nb.Message -eq 'Only The Author Can Edit Or Delete This Announcement.' -and $ns.Status -eq 403 -and $content -eq 'New text.')
    $xo = Invoke-Api 'PUT' 'Announcement' 'UpdateAnnouncement' (@{ id = $ownId } + (New-Body 'E2E8 Pastor Changed' 'Other diocese.' (Day 0) $null @(-1))) $adminB
    $xu = Invoke-Api 'PUT' 'Announcement' 'UpdateAnnouncement' (@{ id = 99999999 } + (New-Body 'E2E8 Unknown' 'x' (Day 0) $null @(-1))) $admin
    $xr = Invoke-Api 'PUT' 'Announcement' 'UpdateAnnouncement' (@{ id = $ownId } + (New-Body 'E2E8 Pastor Changed' 'Read only.' (Day 0) $null @(-1))) $t['reader']
    Add-Case 'UPD-4' 'Another diocese and an unknown id are 404 No record found. (the legacy updated any diocese''s row); Read Only is 403 before anything else' '404, 404, 403' "$($xo.Status) $($xo.Message); $($xu.Status); $($xr.Status); db diocese $(Get-One "SELECT DioceseId FROM dbo.Announcement WHERE Id = $ownId")" ($xo.Status -eq 404 -and $xo.Message -eq 'No record found.' -and $xu.Status -eq 404 -and $xr.Status -eq 403 -and (Get-One "SELECT DioceseId FROM dbo.Announcement WHERE Id = $ownId") -eq "$dA")
    $uc = Invoke-Api 'PUT' 'Announcement' 'UpdateAnnouncement' (@{ id = $ownId } + (New-Body 'E2E8 All' 'x' (Day 0) $null @(-1))) $t['pastor']
    $ua = Invoke-Api 'PUT' 'Announcement' 'UpdateAnnouncement' (@{ id = $ownId } + (New-Body 'E2E8 Pastor Changed' 'x' (Day 0) $null @(1))) $t['pastor']
    $uv = Invoke-Api 'PUT' 'Announcement' 'UpdateAnnouncement' (@{ id = $ownId } + (New-Body '' 'x' (Day 0) $null @(-1))) $t['pastor']
    Add-Case 'UPD-5' 'A title used by another announcement is 409; an audience not offered is 422; an empty title is 400' '409, 422, 400' "$($uc.Status) $($uc.Message); $($ua.Status) $($ua.Message); $($uv.Status)" ($uc.Status -eq 409 -and $uc.Message -eq 'An Announcement With This Title Already Exists.' -and $ua.Status -eq 422 -and $ua.Message -eq 'One Or More Selected Audiences Are Not Valid.' -and $uv.Status -eq 400)
    #endregion

    #region Delete (the author only)
    $delId = $created['staffown']
    $dn = Invoke-Api 'DELETE' 'Announcement' 'DeleteAnnouncement' $null $admin "?id=$delId"
    $dr = Invoke-Api 'DELETE' 'Announcement' 'DeleteAnnouncement' $null $t['reader'] "?id=$delId"
    $dx = Invoke-Api 'DELETE' 'Announcement' 'DeleteAnnouncement' $null $adminB "?id=$delId"
    $still = Get-One "SELECT IsDeleted FROM dbo.Announcement WHERE Id = $delId"
    Add-Case 'DEL-1' 'Not the author (Admin) is 403 Only The Author Can Edit Or Delete This Announcement.; Read Only 403; another diocese 404; the row is not deleted' '403, 403, 404; IsDeleted 0' "$($dn.Status) $($dn.Message); $($dr.Status); $($dx.Status); $still" ($dn.Status -eq 403 -and $dn.Message -eq 'Only The Author Can Edit Or Delete This Announcement.' -and $dr.Status -eq 403 -and $dx.Status -eq 404 -and $still -eq '0')
    $delByAuthor = Invoke-Api 'DELETE' 'Announcement' 'DeleteAnnouncement' $null $t['staff'] "?id=$delId"
    $row = Get-One "SELECT CONCAT(IsDeleted, '|', UpdatedBy, '|', (SELECT COUNT(*) FROM dbo.AnnouncementAudience WHERE AnnouncementId = $delId)) FROM dbo.Announcement WHERE Id = $delId"
    Add-Case 'DEL-2' 'The author deletes: 200 Deleted successfully.; a soft delete (IsDeleted 1, UpdatedBy the author)' "200; 1|$($ids['staff'])|1" "$($delByAuthor.Status) $($delByAuthor.Message); $row" ($delByAuthor.Status -eq 200 -and $delByAuthor.Message -eq 'Deleted successfully.' -and $row -eq "1|$($ids['staff'])|1")
    $afterList = (Get-Titles $admin) -notlike '*E2E8 StaffOwn*'
    $afterGet = Invoke-Api 'GET' 'Announcement' 'GetAnnouncement' $null $admin "?id=$delId"
    $again = Invoke-Api 'DELETE' 'Announcement' 'DeleteAnnouncement' $null $t['staff'] "?id=$delId"
    $upd = Invoke-Api 'PUT' 'Announcement' 'UpdateAnnouncement' (@{ id = $delId } + (New-Body 'E2E8 StaffOwn' 'x' (Day 0) $null @(8))) $t['staff']
    Add-Case 'DEL-3' 'A deleted announcement is gone from the list and the get (404), cannot be deleted or updated again (404), and its title can be used again' 'not listed; 404, 404, 404' "listed gone $afterList; $($afterGet.Status), $($again.Status), $($upd.Status)" ($afterList -and $afterGet.Status -eq 404 -and $again.Status -eq 404 -and $upd.Status -eq 404)
    $reuse = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' (New-Body 'E2E8 StaffOwn' 'x' (Day 0) $null @(8)) $t['staff']
    Add-Case 'DEL-4' 'The title of a deleted announcement can be used again' '201' "$($reuse.Status)" ($reuse.Status -eq 201)
    #endregion

    #region A Parish-portal row is not reachable through the Diocese API
    $parishId = [int](Get-One "INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email) VALUES ($dA, N'E2E8', N'E2E8 Parish', N'St', '2000-01-01', '2000-01-01', N'1 Main', N'Austin', N'78701', (SELECT TOP 1 Id FROM dbo.Country), N'(555) 555-5555', N'e2e8-parish$domain'); SELECT SCOPE_IDENTITY();")
    $parishAnn = [int](Get-One "INSERT INTO dbo.Announcement (DioceseId, ParishId, Title, Content, DateFrom, CreatedBy) VALUES ($dA, $parishId, N'E2E8 Parish Level', N'parish text', '$(Day -1)', $($ids['pastor'])); SELECT SCOPE_IDENTITY();")
    Invoke-Sql "INSERT INTO dbo.AnnouncementAudience (AnnouncementId, AudienceId) VALUES ($parishAnn, -1)" | Out-Null
    $pl = Get-Titles $admin
    $pg = Invoke-Api 'GET' 'Announcement' 'GetAnnouncement' $null $admin "?id=$parishAnn"
    $pu = Invoke-Api 'PUT' 'Announcement' 'UpdateAnnouncement' (@{ id = $parishAnn } + (New-Body 'E2E8 Parish Level Hacked' 'x' (Day 0) $null @(-1))) $t['pastor']
    $pd = Invoke-Api 'DELETE' 'Announcement' 'DeleteAnnouncement' $null $t['pastor'] "?id=$parishAnn"
    $pdup = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' (New-Body 'E2E8 Parish Level' 'a diocese announcement with a parish-level title' (Day 0) $null @(-1)) $admin
    $prow = Get-One "SELECT CONCAT(Title, '|', IsDeleted, '|', ParishId) FROM dbo.Announcement WHERE Id = $parishAnn"
    Add-Case 'PAR-1' 'A parish-level announcement (written by the Parish portal, same table) is not listed, cannot be read, updated or deleted through the Diocese API (404) and does not take the diocese''s title (201 for the same title); the row is untouched' "not listed; 404, 404, 404; 201; E2E8 Parish Level|0|$parishId" "listed $($pl -like '*Parish Level*'); $($pg.Status), $($pu.Status), $($pd.Status); $($pdup.Status); $prow" (-not ($pl -like '*Parish Level*') -and $pg.Status -eq 404 -and $pu.Status -eq 404 -and $pd.Status -eq 404 -and $pdup.Status -eq 201 -and $prow -eq "E2E8 Parish Level|0|$parishId")
    #endregion

    #region Bishop's Message
    $e1 = Invoke-Api 'GET' 'BishopMessage' 'GetMessage' $null $admin
    Add-Case 'BM-1' 'A diocese with no message yet: 200 with an empty message (not 404)' '200; ""' "$($e1.Status); '$($e1.Data.message)'" ($e1.Status -eq 200 -and $e1.Data.message -eq '' -and $e1.Message -eq 'Data retrieved successfully.')
    $s1 = Invoke-Api 'PUT' 'BishopMessage' 'SaveMessage' @{ message = 'Peace be with you.' } $admin
    $g1 = Invoke-Api 'GET' 'BishopMessage' 'GetMessage' $null $admin
    $row = Get-One "SELECT CONCAT(CreatedBy, '|', ISNULL(CAST(UpdatedBy AS varchar(12)), 'null')) FROM Diocese.BishopMessage WHERE DioceseId = $dA"
    Add-Case 'BM-2' 'The first save inserts: 200 Saved successfully.; the message reads back; CreatedBy is the token user' "200 Saved successfully.; Peace be with you.; $adminId|null" "$($s1.Status) $($s1.Message); $($g1.Data.message); $row" ($s1.Status -eq 200 -and $s1.Message -eq 'Saved successfully.' -and $g1.Data.message -eq 'Peace be with you.' -and $row -eq "$adminId|null")
    $s2 = Invoke-Api 'PUT' 'BishopMessage' 'SaveMessage' @{ message = 'Grace and peace.' } $t['pastor']
    $row = Get-One "SELECT CONCAT(Message, '|', CreatedBy, '|', UpdatedBy, '|', (SELECT COUNT(*) FROM Diocese.BishopMessage WHERE DioceseId = $dA)) FROM Diocese.BishopMessage WHERE DioceseId = $dA"
    $s3 = Invoke-Api 'PUT' 'BishopMessage' 'SaveMessage' @{ message = 'Grace and peace.' } $t['pastor']
    Add-Case 'BM-3' 'A later save by another Read/Write user replaces the one row (UpdatedBy set, CreatedBy kept); saving the same text again succeeds' "200; Grace and peace.|$adminId|$($ids['pastor'])|1; 200" "$($s2.Status); $row; $($s3.Status)" ($s2.Status -eq 200 -and $row -eq "Grace and peace.|$adminId|$($ids['pastor'])|1" -and $s3.Status -eq 200)
    $rs = Invoke-Api 'GET' 'BishopMessage' 'GetMessage' $null $t['staff']
    $rw = Invoke-Api 'PUT' 'BishopMessage' 'SaveMessage' @{ message = 'Staff text.' } $t['staff']
    $rb = Invoke-Api 'PUT' 'BishopMessage' 'SaveMessage' @{ message = 'Bishop text.' } $t['bishop']
    Add-Case 'BM-4' 'Read Only (Staff and the Bishop on feature 6) reads the message but cannot save it (403); the text is unchanged' '200 Grace and peace.; 403; 403' "$($rs.Status) $($rs.Data.message); $($rw.Status); $($rb.Status); $((Invoke-Api 'GET' 'BishopMessage' 'GetMessage' $null $admin).Data.message)" ($rs.Status -eq 200 -and $rs.Data.message -eq 'Grace and peace.' -and $rw.Status -eq 403 -and $rb.Status -eq 403 -and (Invoke-Api 'GET' 'BishopMessage' 'GetMessage' $null $admin).Data.message -eq 'Grace and peace.')
    $bv1 = Invoke-Api 'PUT' 'BishopMessage' 'SaveMessage' @{ message = '' } $admin
    $bv2 = Invoke-Api 'PUT' 'BishopMessage' 'SaveMessage' @{ message = ('m' * 4001) } $admin
    $bv3 = Invoke-Api 'PUT' 'BishopMessage' 'SaveMessage' @{ message = ('m' * 4000) } $admin
    Add-Case 'BM-5' 'Validation: empty is 400 Message Is Required.; 4,001 characters is 400 Message Is Too Long.; exactly 4,000 is accepted' '400, 400, 200' "$($bv1.Status) $($bv1.Errors[0].message); $($bv2.Status) $($bv2.Errors[0].message); $($bv3.Status)" ($bv1.Status -eq 400 -and $bv1.Errors[0].message -eq 'Message Is Required.' -and $bv2.Status -eq 400 -and $bv2.Errors[0].message -eq 'Message Is Too Long.' -and $bv3.Status -eq 200)
    $html = '<h1>Bishop</h1><script>alert(1)</script>'
    Invoke-Api 'PUT' 'BishopMessage' 'SaveMessage' @{ message = $html } $admin | Out-Null
    $hg = Invoke-Api 'GET' 'BishopMessage' 'GetMessage' $null $admin
    Add-Case 'BM-6' 'The message is plain text: markup is stored and returned exactly as typed' 'the same text' "equal $($hg.Data.message -eq $html)" ($hg.Data.message -eq $html)
    $bB = Invoke-Api 'GET' 'BishopMessage' 'GetMessage' $null $adminB
    $bBs = Invoke-Api 'PUT' 'BishopMessage' 'SaveMessage' @{ message = 'Diocese B message.' } $adminB
    $bA = Invoke-Api 'GET' 'BishopMessage' 'GetMessage' $null $admin
    Add-Case 'BM-7' 'Each diocese has its own message: B starts empty, its save does not touch A''s, and there is one row per diocese' "B empty; A unchanged (the markup); 2 rows" "B '$($bB.Data.message)'; A equal $($bA.Data.message -eq $html); rows $(Get-Rows "SELECT COUNT(*) FROM Diocese.BishopMessage WHERE DioceseId IN ($dA, $dB)")" ($bB.Status -eq 200 -and $bB.Data.message -eq '' -and $bBs.Status -eq 200 -and $bA.Data.message -eq $html -and (Get-Rows "SELECT COUNT(*) FROM Diocese.BishopMessage WHERE DioceseId IN ($dA, $dB)") -eq 2)
    #endregion
}
finally
{
    Remove-Item Env:AdminPassword -ErrorAction SilentlyContinue
    Remove-Item Env:E2E_SECRET -ErrorAction SilentlyContinue
    #region Clean up and compare with the baseline
    try { Remove-E2eData } catch { Write-Host "CLEANUP FAILED: $_" }
    $final = $null
    try { $final = Get-Counts } catch { }
    if ($baseline -and $final) { Add-Case 'CLN-1' 'After the guarded cleanup the counts (dioceses/accounts/roles/rights/added roles/announcements/audience rows/messages/ministries/members/parishes) are the ones the script started from' $baseline $final ($baseline -eq $final) }
    #endregion
}

$results | Select-Object Id, Status, Case, @{ n = 'Actual'; e = { $a = [string]$_.Actual; if ($a.Length -gt 100) { $a.Substring(0, 100) + '...' } else { $a } } } | Format-Table -AutoSize | Out-String -Width 300 | Write-Host
$failed = @($results | Where-Object { $_.Status -ne 'Pass' })
Write-Host "Cases: $($results.Count), passed: $($results.Count - $failed.Count), failed: $($failed.Count)"
foreach ($f in $failed) { Write-Host ("FAIL $($f.Id): expected [$($f.Expected)] actual [$($f.Actual)]") }
if ($failed.Count -gt 0) { exit 1 }
