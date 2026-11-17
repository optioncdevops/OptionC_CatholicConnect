# End-to-end checks of Diocese phase 9 (Dashboard, general reports and custom reports): items 1.1, 1.4, 6.2 to 6.6, against a running Diocese API and the database that scripts 001 to 108 were applied to.
# Usage (start the API first; direct: http://localhost:5083, through the gateway: http://localhost:5080/diocese):
#   $env:ASPNETCORE_ENVIRONMENT = 'Development'; $env:ApplicationFilePath__Doc_BasePath = '<a scratch folder>'
#   dotnet run --project Source\Backend\src\Services\Diocese\CatholicConnect.Diocese.API --launch-profile http --no-build
#   powershell -File e2e-phase9.ps1 [-BaseUrl http://localhost:5083] [-UseUserSecrets] [-SqlServer .\SQLEXPRESS] [-Database optionccom_parish_local]
# The database is reached with Windows authentication (-E) unless -UseUserSecrets is given, which reads ConnectionStrings:ConnString from the user-secrets of the Diocese API project (the shared
# development server). No password is written to a file or printed: every password of this script is random, lives in this process (and the environment of the sqlcmd it starts) and dies with it.
# Method (memory note "local-scratch-database"): the script creates TWO temporary fictional dioceses (name starting "E2E Phase9") with fictional people (e-mail ending @e2e.catholicconnect.local,
# names starting E2e), parishes, institutes, ministry bodies and postings, the first diocese administrator of each with 1.GoLiveScript/001_dbo_FirstDioceseAdministrator.sql, runs every case through
# the real API, and removes everything it made in one guarded transaction (the `finally` block); the counts of every table it touched are compared with the counts it started from.
param(
    [string]$BaseUrl = 'http://localhost:5083',
    [string]$SqlServer = '.\SQLEXPRESS',
    [string]$Database = 'optionccom_parish_local',
    [switch]$UseUserSecrets
)

$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$domain = '@e2e.catholicconnect.local'
$dioceseA = 'E2E Phase9 Diocese A'
$dioceseB = 'E2E Phase9 Diocese B'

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
    $id = Get-One "DECLARE @p varbinary(512); EXEC dbo.usp_Password_Encrypt @Password = N'`$(E2E_SECRET)', @PasswordEncrypted = @p OUTPUT; INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess) VALUES ($dioceseId, N'$name$domain', @p, N'E2e$name', N'Phase9', $role, 1, 0, 1); SELECT SCOPE_IDENTITY();"
    Remove-Item Env:E2E_SECRET
    return [int]$id
}

function Set-Right([int]$dioceseId, [int]$role, [int]$feature, [int]$value)
{
    Invoke-Sql "IF EXISTS (SELECT 1 FROM Diocese.ModuleRight WHERE DioceseId = $dioceseId AND RoleId = $role AND FeatureId = $feature) UPDATE Diocese.ModuleRight SET AccessRight = $value WHERE DioceseId = $dioceseId AND RoleId = $role AND FeatureId = $feature ELSE INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight) VALUES ($dioceseId, $role, $feature, $value)" | Out-Null
}

function Get-Counts
{
    return Get-One "SELECT CONCAT((SELECT COUNT(*) FROM dbo.Diocese), '/', (SELECT COUNT(*) FROM dbo.UserDetails), '/', (SELECT COUNT(*) FROM dbo.Role), '/', (SELECT COUNT(*) FROM Diocese.ModuleRight), '/', (SELECT COUNT(*) FROM dbo.UserRole), '/', (SELECT COUNT(*) FROM dbo.Announcement), '/', (SELECT COUNT(*) FROM dbo.AnnouncementAudience), '/', (SELECT COUNT(*) FROM Diocese.BishopMessage), '/', (SELECT COUNT(*) FROM Diocese.Ministry), '/', (SELECT COUNT(*) FROM Diocese.MinistryMember), '/', (SELECT COUNT(*) FROM dbo.Parish), '/', (SELECT COUNT(*) FROM Diocese.Person), '/', (SELECT COUNT(*) FROM Diocese.PersonSacrament), '/', (SELECT COUNT(*) FROM Diocese.Staff), '/', (SELECT COUNT(*) FROM dbo.PriestHistory), '/', (SELECT COUNT(*) FROM dbo.ReligiousPerson), '/', (SELECT COUNT(*) FROM Diocese.Institute), '/', (SELECT COUNT(*) FROM dbo.ParishClergy), '/', (SELECT COUNT(*) FROM Diocese.CustomReport), '/', (SELECT COUNT(*) FROM Diocese.CustomReportColumn), '/', (SELECT COUNT(*) FROM Diocese.PersonEducation))"
}

function Remove-E2eData
{
    Invoke-Sql @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @d TABLE (Id int PRIMARY KEY);
INSERT INTO @d SELECT Id FROM dbo.Diocese WHERE Name LIKE N'E2E Phase9%';
DECLARE @u TABLE (Id int PRIMARY KEY);
INSERT INTO @u SELECT Id FROM dbo.UserDetails WHERE Email LIKE N'%$domain';
IF EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id IN (SELECT Id FROM @u) AND ISNULL(DioceseId, 0) NOT IN (SELECT Id FROM @d))
    THROW 50001, 'Guard: an e2e account belongs to a diocese that is not an e2e diocese; nothing was removed.', 1;
IF EXISTS (SELECT 1 FROM dbo.UserDetails WHERE ISNULL(DioceseId, 0) IN (SELECT Id FROM @d) AND Id NOT IN (SELECT Id FROM @u))
    THROW 50002, 'Guard: an e2e diocese has an account that is not an e2e account; nothing was removed.', 1;
DELETE cc FROM Diocese.CustomReportColumn AS cc WHERE cc.ReportId IN (SELECT Id FROM Diocese.CustomReport WHERE DioceseId IN (SELECT Id FROM @d));
DELETE FROM Diocese.CustomReport WHERE DioceseId IN (SELECT Id FROM @d);
DELETE aa FROM dbo.AnnouncementAudience AS aa WHERE aa.AnnouncementId IN (SELECT Id FROM dbo.Announcement WHERE DioceseId IN (SELECT Id FROM @d));
DELETE FROM dbo.Announcement WHERE DioceseId IN (SELECT Id FROM @d);
DELETE FROM Diocese.BishopMessage WHERE DioceseId IN (SELECT Id FROM @d);
DELETE FROM Diocese.MinistryMember WHERE MinistryId IN (SELECT Id FROM Diocese.Ministry WHERE DioceseId IN (SELECT Id FROM @d));
DELETE FROM Diocese.Ministry WHERE DioceseId IN (SELECT Id FROM @d);
DELETE FROM dbo.PriestHistory WHERE UserId IN (SELECT Id FROM @u);
DELETE FROM dbo.ParishClergy WHERE ParishId IN (SELECT Id FROM dbo.Parish WHERE DioceseId IN (SELECT Id FROM @d));
UPDATE dbo.Parish SET PastorId = NULL WHERE DioceseId IN (SELECT Id FROM @d);
UPDATE dbo.UserDetails SET ParishId = NULL WHERE Id IN (SELECT Id FROM @u);
DELETE FROM dbo.Parish WHERE DioceseId IN (SELECT Id FROM @d) AND MainParishId IS NOT NULL;
DELETE FROM dbo.Parish WHERE DioceseId IN (SELECT Id FROM @d);
DELETE FROM Diocese.PersonEducation WHERE UserId IN (SELECT Id FROM @u);
DELETE FROM Diocese.PersonSacrament WHERE UserId IN (SELECT Id FROM @u);
DELETE FROM Diocese.Person WHERE UserId IN (SELECT Id FROM @u) OR DioceseId IN (SELECT Id FROM @d);
DELETE FROM Diocese.Staff WHERE UserId IN (SELECT Id FROM @u) OR DioceseId IN (SELECT Id FROM @d);
DELETE FROM Diocese.Institute WHERE DioceseId IN (SELECT Id FROM @d);
DELETE rs FROM dbo.ReligiousPersonSacrament AS rs WHERE rs.PersonId IN (SELECT Id FROM dbo.ReligiousPerson WHERE DioceseId IN (SELECT Id FROM @d));
DELETE FROM dbo.ReligiousPerson WHERE DioceseId IN (SELECT Id FROM @d);
UPDATE dbo.UserDetails SET CreatedBy = NULL, UpdatedBy = NULL WHERE Id IN (SELECT Id FROM @u);
UPDATE dbo.Diocese SET CreatedBy = NULL, UpdatedBy = NULL, BishopId = NULL, BishopSecretaryId = NULL, VicarGeneralId = NULL, AdministratorId = NULL WHERE Id IN (SELECT Id FROM @d);
UPDATE dbo.Role SET CreatedBy = NULL, UpdatedBy = NULL WHERE DioceseId IN (SELECT Id FROM @d);
DELETE FROM Diocese.PasswordReset WHERE UserId IN (SELECT Id FROM @u);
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
function Names($rows, [string]$property = 'name') { return (@($rows | ForEach-Object { $_.$property }) -join '|') }
function Date-Of($value) { return ([datetime]$value).ToString('yyyy-MM-dd') }
function Get-Rows([string]$sql) { return [int](Get-One $sql) }
function Join-Query([hashtable]$values)
{
    $pairs = @()
    foreach ($key in $values.Keys) { if ($null -ne $values[$key] -and "$($values[$key])" -ne '') { foreach ($item in @($values[$key])) { $pairs += "$key=$([uri]::EscapeDataString([string]$item))" } } }
    if ($pairs.Count -eq 0) { return '' }
    return '?' + ($pairs -join '&')
}
#endregion

$baseline = $null
$dA = 0; $dB = 0
try
{
    $baseline = Get-Counts
    Remove-E2eData

    #region Fictional dioceses, accounts, rights and data
    $secretAdmin = New-Secret; $secretAdminB = New-Secret
    $env:AdminPassword = $secretAdmin
    $env:DioceseName = $dioceseA; $env:AdminEmail = "admin$domain"; $env:AdminFirstName = 'E2eAdmin'; $env:AdminLastName = 'Phase9'
    & sqlcmd @sqlArguments -i (Join-Path $repo 'Source\Database\1.GoLiveScript\001_dbo_FirstDioceseAdministrator.sql') | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'The go-live script failed for diocese A.' }
    $env:AdminPassword = $secretAdminB; $env:DioceseName = $dioceseB; $env:AdminEmail = "adminb$domain"; $env:AdminFirstName = 'E2eAdminB'
    & sqlcmd @sqlArguments -i (Join-Path $repo 'Source\Database\1.GoLiveScript\001_dbo_FirstDioceseAdministrator.sql') | Out-Null
    $goLiveExit = $LASTEXITCODE
    Remove-Item Env:AdminPassword, Env:DioceseName, Env:AdminEmail, Env:AdminFirstName, Env:AdminLastName
    if ($goLiveExit -ne 0) { throw 'The go-live script failed for diocese B.' }
    $dA = [int](Get-One "SELECT Id FROM dbo.Diocese WHERE Name = N'$dioceseA'")
    $dB = [int](Get-One "SELECT Id FROM dbo.Diocese WHERE Name = N'$dioceseB'")

    # Rights of diocese A. Role 6 Pastor: Read/Write on the dashboard (1), pastors (14), the three reports (32, 37, 44), custom report (42) and announcements (5).
    # Role 7 Staff: Read Only on the dashboard and on custom report only (no people page). Role 8 Religious Men: Read Only on the dashboard (1), religious men (15), custom report (42).
    # Role 5 Vicar General: nothing.
    foreach ($f in @(1, 5, 14, 32, 37, 42, 44)) { Set-Right $dA 6 $f 1 }
    Set-Right $dA 7 1 2; Set-Right $dA 7 42 2
    Set-Right $dA 8 1 2; Set-Right $dA 8 15 2; Set-Right $dA 8 42 2

    $secrets = @{}
    foreach ($n in @('pastor', 'staff', 'staff2', 'reader', 'denied', 'pa', 'pb', 'pc', 'pd')) { $secrets[$n] = New-Secret }
    $ids = @{}
    $ids['pastor'] = New-Account $dA 'pastor' 6 $secrets['pastor']
    $ids['staff'] = New-Account $dA 'staff' 7 $secrets['staff']
    $ids['staff2'] = New-Account $dA 'staff2' 7 $secrets['staff2']
    $ids['reader'] = New-Account $dA 'reader' 8 $secrets['reader']
    $ids['denied'] = New-Account $dA 'denied' 5 $secrets['denied']
    $ids['pa'] = New-Account $dA 'pa' 6 $secrets['pa']
    $ids['pb'] = New-Account $dA 'pb' 11 $secrets['pb']
    $ids['pc'] = New-Account $dA 'pc' 6 $secrets['pc']
    $ids['pd'] = New-Account $dA 'pd' 6 $secrets['pd']

    $year = $today.Year
    $parishSql = "INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)"
    $p1 = [int](Get-One "$parishSql VALUES ($dA, N'E9P1', N'E2E9 Parish One', N'St One', '2000-01-01', '2000-01-01', N'1 Road', N'Springfield', N'11111', 1, N'(111) 111-1111', N'p1$domain', 0); SELECT SCOPE_IDENTITY();")
    $p2 = [int](Get-One "$parishSql VALUES ($dA, N'E9P2', N'E2E9 Parish Two', N'St Two', '2000-01-01', '2000-01-01', N'2 Road', N'Shelbyville', N'22222', 1, N'(222) 222-2222', N'p2$domain', 0); SELECT SCOPE_IDENTITY();")
    $m1 = [int](Get-One "INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled) VALUES ($dA, $p1, N'E9M1', N'E2E9 Mission One', N'St M', '2000-01-01', '2000-01-01', N'3 Road', N'Capital City', N'33333', 1, N'(333) 333-3333', N'm1$domain', 0); SELECT SCOPE_IDENTITY();")
    Invoke-Sql "UPDATE dbo.Parish SET PastorId = $($ids['pa']) WHERE Id = $p1; INSERT INTO dbo.ParishClergy (ParishId, UserId, RoleId) VALUES ($p1, $($ids['pb']), 11); UPDATE dbo.UserDetails SET ParishId = $p1 WHERE Id IN ($($ids['pa']), $($ids['pb']))" | Out-Null
    $i1 = [int](Get-One "INSERT INTO Diocese.Institute (DioceseId, Code, Name, ManageBy) VALUES ($dA, N'E9I1', N'E2E9 Institute One', 1); SELECT SCOPE_IDENTITY();")
    $i2 = [int](Get-One "INSERT INTO Diocese.Institute (DioceseId, Code, Name, ManageBy) VALUES ($dA, N'E9I2', N'E2E9 Institute Two', 2); SELECT SCOPE_IDENTITY();")

    # People: birthdays at +1 (pastor), +3 (staff), +5 (pa); outside the 30 days: pb (+45), staff2 (+100). Ordinations: pa 25 years, pb 40, pc 50, pd 24 (no jubilee).
    function Birth([int]$offset, [int]$age) { return ($today.AddDays($offset).AddYears(-$age)).ToString('yyyy-MM-dd') }
    Invoke-Sql @"
INSERT INTO Diocese.Person (UserId, DioceseId, BirthDate, Mobile, InstituteId, MailingSameAsAddress) VALUES
 ($($ids['pastor']), $dA, '$(Birth 1 60)', N'5550001', NULL, 1), ($($ids['pa']), $dA, '$(Birth 5 50)', N'5550002', $i1, 1), ($($ids['pb']), $dA, '$(Birth 45 45)', N'5550003', $i1, 1),
 ($($ids['pc']), $dA, '$(Birth 200 70)', N'5550004', $i2, 1), ($($ids['pd']), $dA, '$(Birth 300 40)', N'5550005', NULL, 1),
 ($($ids['staff']), $dA, '$(Birth 3 35)', N'5550006', NULL, 1), ($($ids['staff2']), $dA, '$(Birth 100 33)', N'5550007', NULL, 1);
INSERT INTO Diocese.PersonSacrament (UserId, OrdinationDate, BaptismDate, BaptismPlace) VALUES
 ($($ids['pa']), '$($year - 25)-06-01', '1980-01-01', N'Baptism Place A'), ($($ids['pb']), '$($year - 40)-03-15', NULL, NULL), ($($ids['pc']), '$($year - 50)-09-10', NULL, NULL), ($($ids['pd']), '$($year - 24)-05-05', NULL, NULL);
INSERT INTO Diocese.Staff (UserId, DioceseId, Code) VALUES ($($ids['staff']), $dA, N'E9S1'), ($($ids['staff2']), $dA, N'E9S2');
INSERT INTO dbo.PriestHistory (UserId, ParishId, RoleId, DateFrom, DateTo) VALUES
 ($($ids['pa']), $p2, 6, DATEADD(day, -900, '$(Day 0)'), DATEADD(day, -400, '$(Day 0)')), ($($ids['pa']), $p1, 6, DATEADD(day, -399, '$(Day 0)'), NULL),
 ($($ids['pb']), $p1, 11, DATEADD(day, -100, '$(Day 0)'), NULL), ($($ids['pc']), $p2, 6, DATEADD(day, -2000, '$(Day 0)'), DATEADD(day, -1500, '$(Day 0)'));
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId) VALUES
 (8, $dA, N'E2eMan', N'Religious', '$(Birth 10 55)', 1, N'5551001', N'man$domain', N'1 Road', N'Town', N'11111', 1),
 (9, $dA, N'E2eWoman', N'Religious', '$(Birth 20 52)', 1, N'5551002', N'woman$domain', N'1 Road', N'Town', N'11111', 1),
 (35, $dA, N'E2eSeminarian', N'Religious', '$(Birth 2 25)', 1, N'5551003', N'sem$domain', N'1 Road', N'Town', N'11111', 1);
"@ | Out-Null
    $assoc = [int](Get-One "INSERT INTO Diocese.Ministry (DioceseId, Kind, Name, EstablishedOn, IsActive) VALUES ($dA, 1, N'E2E9 Association', '2020-01-01', 1); SELECT SCOPE_IDENTITY();")
    $closed = [int](Get-One "INSERT INTO Diocese.Ministry (DioceseId, Kind, Name, EstablishedOn, IsActive) VALUES ($dA, 1, N'E2E9 Closed Association', '2020-01-01', 0); SELECT SCOPE_IDENTITY();")
    $comm = [int](Get-One "INSERT INTO Diocese.Ministry (DioceseId, Kind, Name, EstablishedOn, IsActive) VALUES ($dA, 4, N'E2E9 Community', '2020-01-01', 1); SELECT SCOPE_IDENTITY();")
    Invoke-Sql "INSERT INTO Diocese.MinistryMember (MinistryId, UserId, ManagementRoleId, DateFrom, Status) VALUES ($assoc, $($ids['pa']), 1, '2020-01-01', 1), ($assoc, $($ids['pb']), 2, '2020-01-01', 1), ($assoc, $($ids['pc']), 8, '2020-01-01', 1), ($closed, $($ids['pd']), 1, '2020-01-01', 1), ($comm, $($ids['pc']), 2, '2020-01-01', 1), ($comm, $($ids['pd']), 8, '2020-01-01', 1)" | Out-Null

    $admin = Get-Token "admin$domain" $secretAdmin
    $adminB = Get-Token "adminb$domain" $secretAdminB
    $t = @{}
    foreach ($n in $secrets.Keys) { $t[$n] = Get-Token "$n$domain" $secrets[$n] }
    $allTokens = $admin -and $adminB -and (@($t.Values | Where-Object { $_ }).Count -eq 9)
    Add-Case 'SET-1' 'Two fictional dioceses and eleven accounts exist and sign in' '11 tokens' "tokens: $([int][bool]$admin + [int][bool]$adminB + @($t.Values | Where-Object { $_ }).Count) of 11" ([bool]$allTokens)
    if (-not $allTokens) { throw 'Cannot continue without the tokens.' }

    # Announcements for the dashboard (admin writes them through the API): started for All, scheduled for the future, started for the Pastor role only.
    $okAll = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' @{ title = 'E2E9 For All'; content = 'Text for all.'; dateFrom = (Day -1); dateTo = $null; audienceIds = @(-1) } $admin
    $okFuture = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' @{ title = 'E2E9 Scheduled'; content = 'Not yet.'; dateFrom = (Day 5); dateTo = $null; audienceIds = @(-1) } $admin
    $okPastor = Invoke-Api 'POST' 'Announcement' 'SaveAnnouncement' @{ title = 'E2E9 Pastors Only'; content = 'For pastors.'; dateFrom = (Day 0); dateTo = (Day 30); audienceIds = @(6) } $admin
    $okMessage = Invoke-Api 'PUT' 'BishopMessage' 'SaveMessage' @{ message = 'E2E9 Peace be with you <b>all</b>.' } $admin
    Add-Case 'SET-2' 'Three announcements and the Bishop''s message are saved through the API' '201, 201, 201, 200' "$($okAll.Status), $($okFuture.Status), $($okPastor.Status), $($okMessage.Status)" ($okAll.Status -eq 201 -and $okFuture.Status -eq 201 -and $okPastor.Status -eq 201 -and $okMessage.Status -eq 200)
    #endregion

    #region Security
    $everyEndpoint = @(
        @('GET', 'Dashboard', 'GetDashboard', ''),
        @('GET', 'Report', 'GetDirectoryParishes', ''), @('GET', 'Report', 'GetDirectoryMissionParishes', ''), @('GET', 'Report', 'GetDirectoryAssociations', ''), @('GET', 'Report', 'GetDirectoryCommunities', ''),
        @('GET', 'Report', 'GetInstituteReport', ''), @('GET', 'Report', 'GetInstituteMemberReport', ''), @('GET', 'Report', 'GetInstitutionReport', ''),
        @('GET', 'Report', 'GetPastorTransferReport', ''), @('GET', 'Report', 'GetPastorTransferReportOptions', ''),
        @('GET', 'CustomReport', 'GetCustomReports', ''), @('GET', 'CustomReport', 'GetCustomReport', '?id=1'), @('GET', 'CustomReport', 'GetCustomReportColumns', '?typeId=4'), @('GET', 'CustomReport', 'RunCustomReport', '?reportId=1'),
        @('POST', 'CustomReport', 'SaveCustomReport', ''), @('PUT', 'CustomReport', 'UpdateCustomReport', ''), @('DELETE', 'CustomReport', 'DeleteCustomReport', '?id=1'))
    $dummyBody = @{ typeId = 4; name = 'E2E9 Security'; description = $null; columnIds = @(402) }
    function Invoke-Endpoint($endpoint, [string]$token)
    {
        $body = $null
        if ($endpoint[0] -eq 'POST') { $body = $dummyBody } elseif ($endpoint[0] -eq 'PUT') { $body = (@{ id = 1 } + $dummyBody) }
        return Invoke-Api $endpoint[0] $endpoint[1] $endpoint[2] $body $token $endpoint[3]
    }
    $a = @($everyEndpoint | ForEach-Object { Invoke-Endpoint $_ $null })
    Add-Case 'SEC-01' 'Every endpoint of the three controllers refuses a request without a token' '401 x17' "$(($a | ForEach-Object { $_.Status }) -join ',')" (@($a | Where-Object { $_.Status -eq 401 }).Count -eq 17)
    $d = @($everyEndpoint | ForEach-Object { Invoke-Endpoint $_ $t['denied'] })
    Add-Case 'SEC-02' 'A role with no right (Vicar General, no rows) gets 403 on every endpoint' '403 x17' "$(($d | ForEach-Object { $_.Status }) -join ',')" (@($d | Where-Object { $_.Status -eq 403 }).Count -eq 17)
    $customBefore = Get-Rows "SELECT COUNT(*) FROM Diocese.CustomReport WHERE DioceseId = $dA"
    $r = @(
        (Invoke-Api 'GET' 'Dashboard' 'GetDashboard' $null $t['reader']), (Invoke-Api 'GET' 'CustomReport' 'GetCustomReports' $null $t['reader']), (Invoke-Api 'GET' 'CustomReport' 'GetCustomReportColumns' $null $t['reader'] '?typeId=4'),
        (Invoke-Api 'POST' 'CustomReport' 'SaveCustomReport' $dummyBody $t['reader']), (Invoke-Api 'PUT' 'CustomReport' 'UpdateCustomReport' (@{ id = 1 } + $dummyBody) $t['reader']), (Invoke-Api 'DELETE' 'CustomReport' 'DeleteCustomReport' $null $t['reader'] '?id=1'),
        (Invoke-Api 'GET' 'Report' 'GetDirectoryParishes' $null $t['reader']), (Invoke-Api 'GET' 'Report' 'GetPastorTransferReport' $null $t['reader']))
    Add-Case 'SEC-03' 'Read Only (role 8 on the dashboard and custom report): reads are allowed, add, update and delete are 403 and write nothing; the reports it has no right on are 403' '200, 200, 200, 403, 403, 403, 403, 403' "$(($r | ForEach-Object { $_.Status }) -join ', ')" ($r[0].Status -eq 200 -and $r[1].Status -eq 200 -and $r[2].Status -eq 200 -and $r[3].Status -eq 403 -and $r[4].Status -eq 403 -and $r[5].Status -eq 403 -and $r[6].Status -eq 403 -and $r[7].Status -eq 403 -and (Get-Rows "SELECT COUNT(*) FROM Diocese.CustomReport WHERE DioceseId = $dA") -eq $customBefore)
    $reportOnly = Invoke-Api 'GET' 'Report' 'GetDirectoryParishes' $null $t['pastor']
    $transferNo = Invoke-Api 'GET' 'Report' 'GetPastorTransferReport' $null $t['staff']
    Add-Case 'SEC-04' 'The right is per report: a Pastor with 32 reads the directory; Staff (no 44) is refused the transfer report' '200, 403' "$($reportOnly.Status), $($transferNo.Status)" ($reportOnly.Status -eq 200 -and $transferNo.Status -eq 403)
    #endregion

    #region Dashboard
    $dash = Invoke-Api 'GET' 'Dashboard' 'GetDashboard' $null $admin
    $c = $dash.Data.counts
    Add-Case 'DASH-01' 'Admin dashboard counts of the diocese: 2 parishes, 1 mission, 0 vicariates, 5 pastors, 2 staff, 1 religious man, 1 woman, 1 seminarian, 2 institutes, 2 active ministry bodies, 0 programs, 0 families, 0 members' '2,1,0,5,2,1,1,1,2,2,0,0,0' "$($c.parishes),$($c.missionParishes),$($c.vicariates),$($c.pastors),$($c.staff),$($c.religiousMen),$($c.religiousWomen),$($c.seminarians),$($c.institutes),$($c.ministryBodies),$($c.programs),$($c.families),$($c.members)" ($dash.Status -eq 200 -and $dash.Message -eq 'Data Retrieved Successfully.' -and $c.parishes -eq 2 -and $c.missionParishes -eq 1 -and $c.vicariates -eq 0 -and $c.pastors -eq 5 -and $c.staff -eq 2 -and $c.religiousMen -eq 1 -and $c.religiousWomen -eq 1 -and $c.seminarians -eq 1 -and $c.institutes -eq 2 -and $c.ministryBodies -eq 2 -and $c.programs -eq 0 -and $c.families -eq 0 -and $c.members -eq 0)
    $dashB = Invoke-Api 'GET' 'Dashboard' 'GetDashboard' $null $adminB
    $cb = $dashB.Data.counts
    Add-Case 'DASH-02' 'Another diocese''s dashboard counts only its own data (all zero) and has no birthdays, jubilees or announcements of diocese A' 'zeros, empty lists, no message' "$($cb.parishes),$($cb.pastors),$($cb.staff),$($cb.institutes); birthdays $(@($dashB.Data.birthdays).Count), jubilees $(@($dashB.Data.jubilees).Count), announcements $(@($dashB.Data.announcements).Count), message $($null -ne $dashB.Data.bishopMessage)" ($cb.parishes -eq 0 -and $cb.pastors -eq 0 -and $cb.staff -eq 0 -and $cb.institutes -eq 0 -and @($dashB.Data.birthdays).Count -eq 0 -and @($dashB.Data.jubilees).Count -eq 0 -and @($dashB.Data.announcements).Count -eq 0 -and $null -eq $dashB.Data.bishopMessage)
    $b = @($dash.Data.birthdays)
    Add-Case 'DASH-03' 'Birthdays of the next 30 days, by date: seminarian +2, staff +3, pastor +5 (pa), man +10, woman +20, the pastor login +1 first; pb (+45) and staff2 (+100) are not listed' '6 names in date order' "$($b.Count): $(Names $b)" ($dash.Data.canSeePeople -eq $true -and $b.Count -eq 6 -and (Names $b) -eq 'E2epastor Phase9|E2eSeminarian Religious|E2estaff Phase9|E2epa Phase9|E2eMan Religious|E2eWoman Religious')
    Add-Case 'DASH-04' 'Each birthday carries its role, birth date, next occurrence and the age turned' 'role, dates and turningAge 50 for pa' "pa: role $(@($b | Where-Object { $_.name -like 'E2epa *' })[0].roleName), next $(Date-Of @($b | Where-Object { $_.name -like 'E2epa *' })[0].nextBirthday), turning $(@($b | Where-Object { $_.name -like 'E2epa *' })[0].turningAge)" ((@($b | Where-Object { $_.name -like 'E2epa *' })[0].roleName -eq 'Pastor') -and (Date-Of @($b | Where-Object { $_.name -like 'E2epa *' })[0].nextBirthday) -eq (Day 5) -and @($b | Where-Object { $_.name -like 'E2epa *' })[0].turningAge -eq 50 -and (@($b | Where-Object { $_.name -like 'E2eMan *' })[0].roleName -eq 'Religious Men'))
    $j = @($dash.Data.jubilees)
    Add-Case 'DASH-05' 'Jubilees of the calendar year at exactly 25 (Silver), 40 (Ruby), 50 (Golden) years by anniversary date; 24 years is not listed' 'Ruby, Silver, Golden (pb, pa, pc)' "$($j.Count): $((@($j | ForEach-Object { "$($_.name) $($_.jubileeName) $($_.years)" })) -join ' | ')" ($j.Count -eq 3 -and (Names $j 'jubileeName') -eq 'Ruby|Silver|Golden' -and (Names $j 'years') -eq '40|25|50' -and (Date-Of $j[1].anniversaryDate) -eq "$year-06-01" -and $j[0].name -like 'E2epb *')
    Add-Case 'DASH-06' 'The Bishop''s message is returned as plain text (the markup stays text) with its time' 'message text, postedOn set' "$($dash.Data.bishopMessage.message) @ $($dash.Data.bishopMessage.postedOn)" ($dash.Data.bishopMessage.message -eq 'E2E9 Peace be with you <b>all</b>.' -and $dash.Data.bishopMessage.postedOn)
    $an = @($dash.Data.announcements)
    Add-Case 'DASH-07' 'Admin sees the started announcements with their text, newest first; the scheduled one is left out' 'E2E9 Pastors Only, E2E9 For All with text' "$($an.Count): $(Names $an 'title')" ($an.Count -eq 2 -and (Names $an 'title') -eq 'E2E9 Pastors Only|E2E9 For All' -and $an[0].content -eq 'For pastors.' -and $an[1].content -eq 'Text for all.' -and $an[1].postTo -eq 'All')
    $dashPastor = Invoke-Api 'GET' 'Dashboard' 'GetDashboard' $null $t['pastor']
    $dashStaff = Invoke-Api 'GET' 'Dashboard' 'GetDashboard' $null $t['staff']
    Add-Case 'DASH-08' 'The announcements follow the visibility rule of the announcement list: a Pastor sees both started ones, Staff only the one posted to All' 'pastor 2, staff 1' "pastor $(@($dashPastor.Data.announcements).Count), staff $(Names $dashStaff.Data.announcements 'title')" (@($dashPastor.Data.announcements).Count -eq 2 -and (Names $dashStaff.Data.announcements 'title') -eq 'E2E9 For All')
    Add-Case 'DASH-09' 'A role with no people page (Staff, dashboard Read Only) gets the counts but empty birthdays and jubilees and canSeePeople false' '200, counts shown, no person data' "$($dashStaff.Status), parishes $($dashStaff.Data.counts.parishes), canSeePeople $($dashStaff.Data.canSeePeople), birthdays $(@($dashStaff.Data.birthdays).Count), jubilees $(@($dashStaff.Data.jubilees).Count)" ($dashStaff.Status -eq 200 -and $dashStaff.Data.counts.parishes -eq 2 -and $dashStaff.Data.canSeePeople -eq $false -and @($dashStaff.Data.birthdays).Count -eq 0 -and @($dashStaff.Data.jubilees).Count -eq 0)
    Add-Case 'DASH-10' 'A role with a people page (Pastor, role 6 with page 14) gets the person data' 'canSeePeople true, 6 birthdays, 3 jubilees' "canSeePeople $($dashPastor.Data.canSeePeople), birthdays $(@($dashPastor.Data.birthdays).Count), jubilees $(@($dashPastor.Data.jubilees).Count)" ($dashPastor.Data.canSeePeople -eq $true -and @($dashPastor.Data.birthdays).Count -eq 6 -and @($dashPastor.Data.jubilees).Count -eq 3)
    Add-Case 'DASH-11' 'The dashboard sends no HTML-bearing field names the page must trust and no secrets' 'no password, hash or token in the answer' "length $($dash.Raw.Length)" ($dash.Raw -notmatch '(?i)password|hash|"token"')
    #endregion

    #region Reports: directory
    $q = Join-Query @{ pageNumber = 1; pageSize = 10 }
    $par = Invoke-Api 'GET' 'Report' 'GetDirectoryParishes' $null $admin $q
    $p = @($par.Data.items)
    Add-Case 'DIR-01' 'Directory parishes: both parishes by name with city, phone, e-mail; mission parishes are not listed' '2 rows, total 2, One then Two' "$($p.Count) rows, total $($par.Data.totalCount): $(Names $p)" ($par.Status -eq 200 -and $par.Message -eq 'Data Retrieved Successfully.' -and $p.Count -eq 2 -and $par.Data.totalCount -eq 2 -and (Names $p) -eq 'E2E9 Parish One|E2E9 Parish Two' -and $p[0].city -eq 'Springfield' -and $p[0].phone -eq '(111) 111-1111')
    Add-Case 'DIR-02' 'Directory parishes: the pastors of a parish as one text (the pastor and the associate pastor); none for a parish without' '"E2epa Phase9 (Pastor); E2epb Phase9 (Associate Pastor)", null' "$($p[0].pastors) / $($p[1].pastors)" ($p[0].pastors -eq 'E2epa Phase9 (Pastor); E2epb Phase9 (Associate Pastor)' -and $null -eq $p[1].pastors)
    $parDesc = Invoke-Api 'GET' 'Report' 'GetDirectoryParishes' $null $admin (Join-Query @{ sortBy = 'name'; sortDescending = 'true' })
    $parCity = Invoke-Api 'GET' 'Report' 'GetDirectoryParishes' $null $admin (Join-Query @{ sortBy = 'city' })
    $parSearch = Invoke-Api 'GET' 'Report' 'GetDirectoryParishes' $null $admin (Join-Query @{ search = 'E2E9 Parish T' })
    $parPage = Invoke-Api 'GET' 'Report' 'GetDirectoryParishes' $null $admin (Join-Query @{ pageNumber = 2; pageSize = 1 })
    Add-Case 'DIR-03' 'Directory parishes: sort by name descending, by city, a prefix search, and page 2 of size 1 (the total stays 2)' 'Two,One; Shelbyville first; 1 hit; page 2 = Two, total 2' "$(Names $parDesc.Data.items); $(Names $parCity.Data.items 'city'); $($parSearch.Data.totalCount); $(Names $parPage.Data.items) total $($parPage.Data.totalCount)" ((Names $parDesc.Data.items) -eq 'E2E9 Parish Two|E2E9 Parish One' -and (Names $parCity.Data.items 'city') -eq 'Shelbyville|Springfield' -and $parSearch.Data.totalCount -eq 1 -and (Names $parPage.Data.items) -eq 'E2E9 Parish Two' -and $parPage.Data.totalCount -eq 2)
    $mis = Invoke-Api 'GET' 'Report' 'GetDirectoryMissionParishes' $null $admin $q
    Add-Case 'DIR-04' 'Directory mission parishes: the mission with its main parish and city' '1 row: E2E9 Mission One, E2E9 Parish One, Capital City' "$($mis.Data.totalCount): $(Names $mis.Data.items) / $(Names $mis.Data.items 'parishName') / $(Names $mis.Data.items 'city')" ($mis.Status -eq 200 -and $mis.Data.totalCount -eq 1 -and $mis.Data.items[0].parishName -eq 'E2E9 Parish One' -and $mis.Data.items[0].city -eq 'Capital City' -and $mis.Data.items[0].code -eq 'E9M1')
    $ass = Invoke-Api 'GET' 'Report' 'GetDirectoryAssociations' $null $admin $q
    Add-Case 'DIR-05' 'Directory associations: only the ACTIVE association, its office-bearers (Director and President, not the plain member) and its 3 active members' '1 row, "Director: E2epa Phase9; President: E2epb Phase9", 3' "$($ass.Data.totalCount): $(Names $ass.Data.items) / $($ass.Data.items[0].officeBearers) / $($ass.Data.items[0].memberCount)" ($ass.Data.totalCount -eq 1 -and $ass.Data.items[0].name -eq 'E2E9 Association' -and $ass.Data.items[0].officeBearers -eq 'Director: E2epa Phase9; President: E2epb Phase9' -and $ass.Data.items[0].memberCount -eq 3)
    $com = Invoke-Api 'GET' 'Report' 'GetDirectoryCommunities' $null $admin $q
    Add-Case 'DIR-06' 'Directory communities: the active community with its president and 2 members' '1 row, E2epc Phase9, 2' "$($com.Data.totalCount): $(Names $com.Data.items) / $($com.Data.items[0].president) / $($com.Data.items[0].memberCount)" ($com.Data.totalCount -eq 1 -and $com.Data.items[0].president -eq 'E2epc Phase9' -and $com.Data.items[0].memberCount -eq 2)
    $dirB = @((Invoke-Api 'GET' 'Report' 'GetDirectoryParishes' $null $adminB $q), (Invoke-Api 'GET' 'Report' 'GetDirectoryMissionParishes' $null $adminB $q), (Invoke-Api 'GET' 'Report' 'GetDirectoryAssociations' $null $adminB $q), (Invoke-Api 'GET' 'Report' 'GetDirectoryCommunities' $null $adminB $q))
    Add-Case 'DIR-07' 'Another diocese sees none of diocese A''s directory rows' '4 x total 0' "$(($dirB | ForEach-Object { $_.Data.totalCount }) -join ',')" (@($dirB | Where-Object { $_.Status -eq 200 -and $_.Data.totalCount -eq 0 }).Count -eq 4)
    $bad = @((Invoke-Api 'GET' 'Report' 'GetDirectoryParishes' $null $admin '?pageNumber=0'), (Invoke-Api 'GET' 'Report' 'GetDirectoryParishes' $null $admin '?pageSize=101'), (Invoke-Api 'GET' 'Report' 'GetDirectoryParishes' $null $admin '?sortBy=name%3Bdrop'))
    Add-Case 'DIR-08' 'Paging rules: page 0, page size 101 and a sort name with SQL text are 400 with field errors' '400 x3' "$(($bad | ForEach-Object { $_.Status }) -join ',')" (@($bad | Where-Object { $_.Status -eq 400 -and @($_.Errors).Count -ge 1 }).Count -eq 3)
    #endregion

    #region Reports: institutes
    $ins = Invoke-Api 'GET' 'Report' 'GetInstituteReport' $null $admin $q
    Add-Case 'INS-01' 'Institute report: the two institutes with manager and member counts (2 and 1)' 'One (Religious Men, 2), Two (Religious Women, 1)' "$($ins.Data.totalCount): $((@($ins.Data.items | ForEach-Object { "$($_.name) $($_.manageByName) $($_.memberCount) $($_.isActive)" })) -join ' | ')" ($ins.Status -eq 200 -and $ins.Data.totalCount -eq 2 -and $ins.Data.items[0].name -eq 'E2E9 Institute One' -and $ins.Data.items[0].manageByName -eq 'Religious Men' -and $ins.Data.items[0].memberCount -eq 2 -and $ins.Data.items[1].manageByName -eq 'Religious Women' -and $ins.Data.items[1].memberCount -eq 1 -and $ins.Data.items[0].isActive -eq $true)
    $insSort = Invoke-Api 'GET' 'Report' 'GetInstituteReport' $null $admin (Join-Query @{ sortBy = 'manageBy'; sortDescending = 'true' })
    $insSearch = Invoke-Api 'GET' 'Report' 'GetInstituteReport' $null $admin (Join-Query @{ search = 'E9I2' })
    Add-Case 'INS-02' 'Institute report: sort by manager descending, search by code prefix' 'Two first; 1 hit' "$(Names $insSort.Data.items); $($insSearch.Data.totalCount)" ((Names $insSort.Data.items) -eq 'E2E9 Institute Two|E2E9 Institute One' -and $insSearch.Data.totalCount -eq 1)
    $mem = Invoke-Api 'GET' 'Report' 'GetInstituteMemberReport' $null $admin $q
    $memOne = Invoke-Api 'GET' 'Report' 'GetInstituteMemberReport' $null $admin (Join-Query @{ instituteId = $i1 })
    $memBad = Invoke-Api 'GET' 'Report' 'GetInstituteMemberReport' $null $admin '?instituteId=0'
    Add-Case 'INS-03' 'Institute members: the three pastors who belong to an institute with role, institute and parish; the filter keeps one institute; institute 0 is 400' '3 rows; 2 for one; 400' "$($mem.Data.totalCount) rows: $(Names $mem.Data.items); one institute $($memOne.Data.totalCount); bad $($memBad.Status)" ($mem.Data.totalCount -eq 3 -and $memOne.Data.totalCount -eq 2 -and @($memOne.Data.items | Where-Object { $_.instituteName -ne 'E2E9 Institute One' }).Count -eq 0 -and $memBad.Status -eq 400 -and (@($mem.Data.items | Where-Object { $_.name -like 'E2epa *' })[0].parishName -eq 'E2E9 Parish One, Springfield') -and (@($mem.Data.items | Where-Object { $_.name -like 'E2epb *' })[0].roleName -eq 'Associate Pastor'))
    $inst = Invoke-Api 'GET' 'Report' 'GetInstitutionReport' $null $admin $q
    Add-Case 'INS-04' 'Institute report: the institutions tab answers an empty page when the diocese has none' '200, total 0' "$($inst.Status), $($inst.Data.totalCount)" ($inst.Status -eq 200 -and $inst.Data.totalCount -eq 0)
    $insB = Invoke-Api 'GET' 'Report' 'GetInstituteReport' $null $adminB $q
    Add-Case 'INS-05' 'Another diocese sees none of the institutes' 'total 0' "$($insB.Data.totalCount)" ($insB.Status -eq 200 -and $insB.Data.totalCount -eq 0)
    #endregion

    #region Reports: pastor transfer
    $tr = Invoke-Api 'GET' 'Report' 'GetPastorTransferReport' $null $admin $q
    Add-Case 'TRF-01' 'Pastor transfer report with no dates: the last 12 months list the two CURRENT postings (the legacy never listed them) with an empty end date; the older ones are out' '2 rows, dateTo null' "$($tr.Data.totalCount): $((@($tr.Data.items | ForEach-Object { "$($_.pastorName) $($_.parishName) $($_.roleName) to=$($_.dateTo)" })) -join ' | ')" ($tr.Status -eq 200 -and $tr.Data.totalCount -eq 2 -and @($tr.Data.items | Where-Object { $null -ne $_.dateTo }).Count -eq 0 -and (Names $tr.Data.items 'pastorName') -eq 'E2epb Phase9|E2epa Phase9')
    $wide = Join-Query @{ fromDate = '2000-01-01'; toDate = (Day 0) }
    $trAll = Invoke-Api 'GET' 'Report' 'GetPastorTransferReport' $null $admin $wide
    Add-Case 'TRF-02' 'A wide range lists all 4 postings, newest first (by date, not as text)' '4 rows in descending start order' "$($trAll.Data.totalCount): $((@($trAll.Data.items | ForEach-Object { Date-Of $_.dateFrom })) -join ' > ')" ($trAll.Data.totalCount -eq 4 -and ((@($trAll.Data.items | ForEach-Object { Date-Of $_.dateFrom })) -join ',') -eq ((@($trAll.Data.items | ForEach-Object { Date-Of $_.dateFrom }) | Sort-Object -Descending) -join ','))
    $overlap = Invoke-Api 'GET' 'Report' 'GetPastorTransferReport' $null $admin (Join-Query @{ fromDate = (Day -1000); toDate = (Day -450) })
    Add-Case 'TRF-03' 'A posting is listed when its period overlaps the range, not only when it lies inside it: the posting of -900 to -400 days appears for a range of -1000 to -450' '1 row: E2epa at Parish Two' "$($overlap.Data.totalCount): $(Names $overlap.Data.items 'pastorName') at $(Names $overlap.Data.items 'parishName')" ($overlap.Data.totalCount -eq 1 -and $overlap.Data.items[0].parishName -eq 'E2E9 Parish Two, Shelbyville' -and $null -ne $overlap.Data.items[0].dateTo)
    $byParish = Invoke-Api 'GET' 'Report' 'GetPastorTransferReport' $null $admin (Join-Query @{ fromDate = '2000-01-01'; toDate = (Day 0); parishId = $p2 })
    Add-Case 'TRF-04' 'The parish filter keeps the postings of Parish Two (the old posting of pa and the one of pc)' '2 rows' "$($byParish.Data.totalCount): $(Names $byParish.Data.items 'pastorName')" ($byParish.Data.totalCount -eq 2 -and @($byParish.Data.items | Where-Object { $_.parishName -ne 'E2E9 Parish Two, Shelbyville' }).Count -eq 0)
    $bySort = Invoke-Api 'GET' 'Report' 'GetPastorTransferReport' $null $admin (Join-Query @{ fromDate = '2000-01-01'; toDate = (Day 0); sortBy = 'pastor'; sortDescending = 'false' })
    $bySortRole = Invoke-Api 'GET' 'Report' 'GetPastorTransferReport' $null $admin (Join-Query @{ fromDate = '2000-01-01'; toDate = (Day 0); sortBy = 'role' })
    $bySortParish = Invoke-Api 'GET' 'Report' 'GetPastorTransferReport' $null $admin (Join-Query @{ fromDate = '2000-01-01'; toDate = (Day 0); sortBy = 'parish' })
    Add-Case 'TRF-05' 'Sort by pastor, role and parish answer 4 rows in the requested order' 'pastor A to Z; Associate Pastor first; Parish One first' "$(Names $bySort.Data.items 'pastorName'); $(Names $bySortRole.Data.items 'roleName'); $(Names $bySortParish.Data.items 'parishName')" ($bySort.Data.totalCount -eq 4 -and (Names $bySort.Data.items 'pastorName') -eq 'E2epa Phase9|E2epa Phase9|E2epb Phase9|E2epc Phase9' -and $bySortRole.Data.items[0].roleName -eq 'Associate Pastor' -and $bySortParish.Data.items[0].parishName -eq 'E2E9 Parish One, Springfield')
    $one = Invoke-Api 'GET' 'Report' 'GetPastorTransferReport' $null $admin '?fromDate=2026-01-01'
    $inverted = Invoke-Api 'GET' 'Report' 'GetPastorTransferReport' $null $admin '?fromDate=2026-06-01&toDate=2026-05-31'
    $zero = Invoke-Api 'GET' 'Report' 'GetPastorTransferReport' $null $admin '?parishId=0'
    Add-Case 'TRF-06' 'Validation: one date only, an inverted range and parish 0 are 400 with the messages' '400 x3 with the texts' "$($one.Status) $($one.Errors[0].message); $($inverted.Status) $($inverted.Errors[0].message); $($zero.Status) $($zero.Errors[0].message)" ($one.Status -eq 400 -and $one.Errors[0].message -eq 'Both From Date And To Date Are Required.' -and $inverted.Status -eq 400 -and $inverted.Errors[0].message -eq 'To Date Cannot Be Before From Date.' -and $zero.Status -eq 400 -and $zero.Errors[0].message -eq 'The Selected Filter Is Not Valid.')
    $opt = Invoke-Api 'GET' 'Report' 'GetPastorTransferReportOptions' $null $admin
    Add-Case 'TRF-07' 'The Parish filter list is the diocese''s two main parishes as "Name, City" (no mission, none of another diocese)' '2 options' "$((@($opt.Data | ForEach-Object { $_.name })) -join ' | ')" ($opt.Status -eq 200 -and @($opt.Data).Count -eq 2 -and (@($opt.Data | ForEach-Object { $_.name }) -join '|') -eq 'E2E9 Parish One, Springfield|E2E9 Parish Two, Shelbyville')
    $trB = Invoke-Api 'GET' 'Report' 'GetPastorTransferReport' $null $adminB $wide
    $trParishB = Invoke-Api 'GET' 'Report' 'GetPastorTransferReport' $null $adminB (Join-Query @{ fromDate = '2000-01-01'; toDate = (Day 0); parishId = $p2 })
    Add-Case 'TRF-08' 'Another diocese sees none of the postings, even when it asks for diocese A''s parish id' 'totals 0, 0' "$($trB.Data.totalCount), $($trParishB.Data.totalCount)" ($trB.Data.totalCount -eq 0 -and $trParishB.Data.totalCount -eq 0)
    #endregion

    #region Custom reports
    $cat = @{}
    foreach ($type in 4..7) { $cat[$type] = Invoke-Api 'GET' 'CustomReport' 'GetCustomReportColumns' $null $admin "?typeId=$type" }
    $catCounts = ($cat.Keys | Sort-Object | ForEach-Object { @($cat[$_].Data | ForEach-Object { @($_.columns).Count } | Measure-Object -Sum).Sum }) -join ','
    Add-Case 'CUS-01' 'Column catalogue: 55 Pastor, 28 Staff, 56 Religious Men, 56 Religious Women columns, grouped by category in order, ids type x 100 + n' '55,28,56,56' $catCounts ($catCounts -eq '55,28,56,56' -and $cat[4].Data[0].category -eq 'Personal Details' -and $cat[4].Data[0].columns[0].id -eq 401 -and $cat[4].Data[0].columns[0].label -eq 'Prefix' -and $cat[7].Data[0].columns[0].id -eq 701)
    $badType = Invoke-Api 'GET' 'CustomReport' 'GetCustomReportColumns' $null $admin '?typeId=3'
    Add-Case 'CUS-02' 'Column catalogue of a type the diocese does not offer (3, a Parish portal type) is 400' '400 Report Type Is Not Valid.' "$($badType.Status) $($badType.Errors[0].message)" ($badType.Status -eq 400 -and $badType.Errors[0].message -eq 'Report Type Is Not Valid.')

    $saved = Invoke-Api 'POST' 'CustomReport' 'SaveCustomReport' @{ typeId = 4; name = 'E2E9 Pastors'; description = 'Pastors and their phone'; columnIds = @(402, 404, 417, 407, 454) } $admin
    $rid = [int]$saved.Data
    $code = Get-One "SELECT Code FROM Diocese.CustomReport WHERE Id = $rid"
    Add-Case 'CUS-03' 'Save a Pastor report: 201 "Saved Successfully." with the new id; the code is built from the identity: CR/PR/DIO-{diocese}/{id}' "201; CR/PR/DIO-$dA/$rid" "$($saved.Status) $($saved.Message); $code" ($saved.Status -eq 201 -and $saved.Message -eq 'Saved Successfully.' -and $rid -gt 0 -and $code -eq "CR/PR/DIO-$dA/$rid")
    $dup = Invoke-Api 'POST' 'CustomReport' 'SaveCustomReport' @{ typeId = 4; name = '  e2e9 pastors '; columnIds = @(402) } $admin
    $sameNameOtherType = Invoke-Api 'POST' 'CustomReport' 'SaveCustomReport' @{ typeId = 5; name = 'E2E9 Pastors'; columnIds = @(501, 503) } $admin
    Add-Case 'CUS-04' 'The name is unique per diocese and type (case and spaces ignored): the same name again is 409, the same name for another type is saved' '409 A Report With This Name Already Exists.; 201' "$($dup.Status) $($dup.Message); $($sameNameOtherType.Status)" ($dup.Status -eq 409 -and $dup.Message -eq 'A Report With This Name Already Exists.' -and $sameNameOtherType.Status -eq 201)
    $foreign = Invoke-Api 'POST' 'CustomReport' 'SaveCustomReport' @{ typeId = 4; name = 'E2E9 Foreign Column'; columnIds = @(402, 502) } $admin
    $unknown = Invoke-Api 'POST' 'CustomReport' 'SaveCustomReport' @{ typeId = 4; name = 'E2E9 Unknown Column'; columnIds = @(402, 999) } $admin
    Add-Case 'CUS-05' 'A column of another type, and an id that is not in the catalogue, are refused: 422 and nothing is saved' '422 x2 One Or More Selected Columns Are Not Valid For This Report Type.' "$($foreign.Status) $($foreign.Message); $($unknown.Status)" ($foreign.Status -eq 422 -and $foreign.Message -eq 'One Or More Selected Columns Are Not Valid For This Report Type.' -and $unknown.Status -eq 422 -and (Get-Rows "SELECT COUNT(*) FROM Diocese.CustomReport WHERE Name IN (N'E2E9 Foreign Column', N'E2E9 Unknown Column')") -eq 0)
    $v = @(
        (Invoke-Api 'POST' 'CustomReport' 'SaveCustomReport' @{ typeId = 4; name = ''; columnIds = @(402) } $admin),
        (Invoke-Api 'POST' 'CustomReport' 'SaveCustomReport' @{ typeId = 4; name = ('x' * 101); columnIds = @(402) } $admin),
        (Invoke-Api 'POST' 'CustomReport' 'SaveCustomReport' @{ typeId = 4; name = 'E2E9 V3'; description = ('d' * 501); columnIds = @(402) } $admin),
        (Invoke-Api 'POST' 'CustomReport' 'SaveCustomReport' @{ typeId = 4; name = 'E2E9 V4'; columnIds = @() } $admin),
        (Invoke-Api 'POST' 'CustomReport' 'SaveCustomReport' @{ typeId = 4; name = 'E2E9 V5'; columnIds = @(401..441) } $admin),
        (Invoke-Api 'POST' 'CustomReport' 'SaveCustomReport' @{ typeId = 4; name = 'E2E9 V6'; columnIds = @(402, 402) } $admin),
        (Invoke-Api 'POST' 'CustomReport' 'SaveCustomReport' @{ typeId = 3; name = 'E2E9 V7'; columnIds = @(402) } $admin))
    Add-Case 'CUS-06' 'Validation of the builder: empty name, name over 100, description over 500, no column, 41 columns, a repeated column, a type that is not offered are 400 with their field and text' '400 x7' "$(($v | ForEach-Object { $_.Status }) -join ',')" (@($v | Where-Object { $_.Status -eq 400 -and @($_.Errors).Count -ge 1 }).Count -eq 7 -and $v[0].Errors[0].message -eq 'Report Name Is Required.' -and $v[1].Errors[0].message -eq 'Report Name Is Too Long.' -and $v[2].Errors[0].message -eq 'Report Description Is Too Long.' -and $v[3].Errors[0].message -eq 'At Least One Column Is Required.' -and $v[4].Errors[0].message -eq 'Too Many Columns Were Selected.' -and $v[5].Errors[0].message -eq 'Every Column Can Be Selected Once.' -and $v[6].Errors[0].message -eq 'Report Type Is Not Valid.')

    $get = Invoke-Api 'GET' 'CustomReport' 'GetCustomReport' $null $admin "?id=$rid"
    Add-Case 'CUS-07' 'Get the report: definition, type name and the column ids in display order' '402,404,417,407,454, Pastor' "$(@($get.Data.columnIds) -join ','), $($get.Data.typeName), $($get.Data.code)" ($get.Status -eq 200 -and (@($get.Data.columnIds) -join ',') -eq '402,404,417,407,454' -and $get.Data.typeName -eq 'Pastor' -and $get.Data.name -eq 'E2E9 Pastors' -and $get.Data.description -eq 'Pastors and their phone')
    $list = Invoke-Api 'GET' 'CustomReport' 'GetCustomReports' $null $admin (Join-Query @{ pageSize = 10 })
    $listSearch = Invoke-Api 'GET' 'CustomReport' 'GetCustomReports' $null $admin (Join-Query @{ search = 'E2E9 P' })
    $listCode = Invoke-Api 'GET' 'CustomReport' 'GetCustomReports' $null $admin (Join-Query @{ search = "CR/SR/DIO-$dA" })
    $listType = Invoke-Api 'GET' 'CustomReport' 'GetCustomReports' $null $admin (Join-Query @{ sortBy = 'type'; sortDescending = 'true' })
    Add-Case 'CUS-08' 'List: both reports of the diocese, search by name prefix and by code prefix, sort by type descending' '2; 2; 1; Staff first' "$($list.Data.totalCount); $($listSearch.Data.totalCount); $($listCode.Data.totalCount); $(Names $listType.Data.items 'typeName')" ($list.Data.totalCount -eq 2 -and $listSearch.Data.totalCount -eq 2 -and $listCode.Data.totalCount -eq 1 -and (Names $listType.Data.items 'typeName') -eq 'Staff|Pastor')

    $cols = Join-Query @{ reportId = $rid; pageNumber = 1; pageSize = 10 }
    $run = Invoke-Api 'GET' 'CustomReport' 'RunCustomReport' $null $admin $cols
    $heads = (@($run.Data.columns | ForEach-Object { $_.label })) -join '|'
    $firstNames = @($run.Data.rows | ForEach-Object { $_[0] })
    Add-Case 'CUS-09' 'Run the saved report: the headers in display order, one array of values per pastor (5), aligned with the headers, sorted by last then first name' 'First Name|Last Name|Mobile Number|Date Of Birth|Education; 5 rows' "$heads; $($run.Data.totalCount) rows; first names $($firstNames -join ',')" ($run.Status -eq 200 -and $heads -eq 'First Name|Last Name|Mobile Number|Date Of Birth|Education' -and $run.Data.totalCount -eq 5 -and @($run.Data.rows).Count -eq 5 -and ($firstNames -join ',') -eq 'E2epa,E2epastor,E2epb,E2epc,E2epd' -and @($run.Data.rows[0]).Count -eq 5 -and $run.Data.rows[0][1] -eq 'Phase9' -and $run.Data.rows[0][2] -eq '5550002' -and $run.Data.rows[0][3] -eq (Birth 5 50))
    $runSearch = Invoke-Api 'GET' 'CustomReport' 'RunCustomReport' $null $admin (Join-Query @{ reportId = $rid; search = 'E2epa' })
    $runPage = Invoke-Api 'GET' 'CustomReport' 'RunCustomReport' $null $admin (Join-Query @{ reportId = $rid; pageNumber = 3; pageSize = 2 })
    $runSort = Invoke-Api 'GET' 'CustomReport' 'RunCustomReport' $null $admin (Join-Query @{ reportId = $rid; sortBy = 'firstName'; sortDescending = 'true' })
    $runEmail = Invoke-Api 'GET' 'CustomReport' 'RunCustomReport' $null $admin (Join-Query @{ reportId = $rid; sortBy = 'email' })
    Add-Case 'CUS-10' 'Run: search by first-name prefix (2: E2epa, E2epastor), page 3 of size 2 (one row, total 5), sort by first name descending, sort by e-mail' '2; 1 row of 5; E2epd first; 5' "$($runSearch.Data.totalCount); $(@($runPage.Data.rows).Count) of $($runPage.Data.totalCount); $($runSort.Data.rows[0][0]); $($runEmail.Data.totalCount)" ($runSearch.Data.totalCount -eq 2 -and @($runPage.Data.rows).Count -eq 1 -and $runPage.Data.totalCount -eq 5 -and $runPage.Data.pageNumber -eq 3 -and $runSort.Data.rows[0][0] -eq 'E2epd' -and $runEmail.Data.totalCount -eq 5)
    $paEdu = Invoke-Sql "INSERT INTO Diocese.PersonEducation (UserId, EducationLevelId, EducationProgramId, Institution, YearOfPassing) VALUES ($($ids['pa']), 1, NULL, N'E2E9 Seminary', 1999)"
    $runEdu = Invoke-Api 'GET' 'CustomReport' 'RunCustomReport' $null $admin (Join-Query @{ reportId = $rid; search = 'E2epa'; pageSize = 1 })
    Add-Case 'CUS-11' 'The Education column is an aggregated text of the education rows of the person' 'the education level, institution and year' "$($runEdu.Data.rows[0][4])" ($runEdu.Status -eq 200 -and "$($runEdu.Data.rows[0][4])" -like '*E2E9 Seminary, 1999*')
    $prev = Invoke-Api 'GET' 'CustomReport' 'RunCustomReport' $null $admin (Join-Query @{ typeId = 5; columnIds = @(503, 505, 501, 507); pageSize = 10 })
    Add-Case 'CUS-12' 'Builder preview of the Staff type: headers in the order sent, 2 staff with their staff ids, no report saved by it' 'First Name|Last Name|Staff Id|Date Of Birth; 2 rows' "$((@($prev.Data.columns | ForEach-Object { $_.label })) -join '|'); $($prev.Data.totalCount): $((@($prev.Data.rows | ForEach-Object { $_[2] })) -join ',')" ($prev.Status -eq 200 -and (@($prev.Data.columns | ForEach-Object { $_.label }) -join '|') -eq 'First Name|Last Name|Staff Id|Date Of Birth' -and $prev.Data.totalCount -eq 2 -and (@($prev.Data.rows | ForEach-Object { $_[2] }) -join ',') -eq 'E9S1,E9S2' -and $prev.Data.columns[3].valueKind -eq 1)
    $relMen = Invoke-Api 'GET' 'CustomReport' 'RunCustomReport' $null $admin (Join-Query @{ typeId = 6; columnIds = @(602, 604, 612, 613) })
    $relWomen = Invoke-Api 'GET' 'CustomReport' 'RunCustomReport' $null $admin (Join-Query @{ typeId = 7; columnIds = @(702, 704, 713) })
    Add-Case 'CUS-13' 'Preview of Religious Men and Religious Women: only the people of the type (the seminarian is in neither)' 'men 1 (E2eMan), women 1 (E2eWoman)' "men $($relMen.Data.totalCount) $($relMen.Data.rows[0][0]) $($relMen.Data.rows[0][2]); women $($relWomen.Data.totalCount) $($relWomen.Data.rows[0][0])" ($relMen.Data.totalCount -eq 1 -and $relMen.Data.rows[0][0] -eq 'E2eMan' -and $relMen.Data.rows[0][2] -eq '5551001' -and $relWomen.Data.totalCount -eq 1 -and $relWomen.Data.rows[0][0] -eq 'E2eWoman')
    $prevBad = Invoke-Api 'GET' 'CustomReport' 'RunCustomReport' $null $admin (Join-Query @{ typeId = 4; columnIds = @(402, 502) })
    $prevUnknown = Invoke-Api 'GET' 'CustomReport' 'RunCustomReport' $null $admin (Join-Query @{ typeId = 4; columnIds = @(999) })
    Add-Case 'CUS-14' 'Preview with a column that belongs to another type, or is not in the catalogue, is refused before anything is read: 422 (the legacy ignored it and returned an empty set)' '422 x2' "$($prevBad.Status) $($prevBad.Message); $($prevUnknown.Status)" ($prevBad.Status -eq 422 -and $prevBad.Message -eq 'One Or More Selected Columns Are Not Valid For This Report Type.' -and $prevUnknown.Status -eq 422)
    $runBad = @(
        (Invoke-Api 'GET' 'CustomReport' 'RunCustomReport' $null $admin ''), (Invoke-Api 'GET' 'CustomReport' 'RunCustomReport' $null $admin "?reportId=$rid&typeId=4"), (Invoke-Api 'GET' 'CustomReport' 'RunCustomReport' $null $admin "?reportId=$rid&columnIds=402"),
        (Invoke-Api 'GET' 'CustomReport' 'RunCustomReport' $null $admin '?typeId=4'), (Invoke-Api 'GET' 'CustomReport' 'RunCustomReport' $null $admin '?typeId=9&columnIds=402'), (Invoke-Api 'GET' 'CustomReport' 'RunCustomReport' $null $admin "?typeId=4&columnIds=402&columnIds=402"),
        (Invoke-Api 'GET' 'CustomReport' 'RunCustomReport' $null $admin "?reportId=$rid&pageSize=101"))
    Add-Case 'CUS-15' 'Run validation: neither a report nor a type, both, a report with columns, a type with no columns, an unknown type, a repeated column and page size 101 are 400' '400 x7' "$(($runBad | ForEach-Object { $_.Status }) -join ',')" (@($runBad | Where-Object { $_.Status -eq 400 }).Count -eq 7 -and $runBad[1].Errors[0].message -eq 'Choose Either A Saved Report, Or A Report Type With Its Columns.')

    $other = @(
        (Invoke-Api 'GET' 'CustomReport' 'GetCustomReport' $null $adminB "?id=$rid"), (Invoke-Api 'GET' 'CustomReport' 'RunCustomReport' $null $adminB "?reportId=$rid"),
        (Invoke-Api 'PUT' 'CustomReport' 'UpdateCustomReport' @{ id = $rid; name = 'Hijacked'; columnIds = @(402) } $adminB), (Invoke-Api 'DELETE' 'CustomReport' 'DeleteCustomReport' $null $adminB "?id=$rid"))
    $afterOther = Invoke-Api 'GET' 'CustomReport' 'GetCustomReport' $null $admin "?id=$rid"
    $listB = Invoke-Api 'GET' 'CustomReport' 'GetCustomReports' $null $adminB $q
    Add-Case 'CUS-16' 'Another diocese: get, run, update and delete of diocese A''s report are all 404 "No Record Found." and change nothing; its list is empty' '404 x4; unchanged; total 0' "$(($other | ForEach-Object { $_.Status }) -join ','); name $($afterOther.Data.name); list $($listB.Data.totalCount)" (@($other | Where-Object { $_.Status -eq 404 -and $_.Message -eq 'No Record Found.' }).Count -eq 4 -and $afterOther.Data.name -eq 'E2E9 Pastors' -and $listB.Data.totalCount -eq 0)
    $runB = Invoke-Api 'GET' 'CustomReport' 'RunCustomReport' $null $adminB (Join-Query @{ typeId = 4; columnIds = @(402, 404) })
    Add-Case 'CUS-17' 'A preview in another diocese returns only that diocese''s people (no pastor of diocese A)' 'total 0' "$($runB.Data.totalCount)" ($runB.Status -eq 200 -and $runB.Data.totalCount -eq 0 -and @($runB.Data.rows).Count -eq 0)

    $upd = Invoke-Api 'PUT' 'CustomReport' 'UpdateCustomReport' @{ id = $rid; name = 'E2E9 Pastors Renamed'; description = $null; columnIds = @(417, 402) } $admin
    $afterUpd = Invoke-Api 'GET' 'CustomReport' 'GetCustomReport' $null $admin "?id=$rid"
    $runUpd = Invoke-Api 'GET' 'CustomReport' 'RunCustomReport' $null $admin "?reportId=$rid"
    Add-Case 'CUS-18' 'Update: 200 "Updated Successfully."; the name, the description and the columns are replaced in the order sent; the type and the code do not change; a run follows the new columns' '200; Mobile Number|First Name; code unchanged' "$($upd.Status) $($upd.Message); $(@($afterUpd.Data.columnIds) -join ','); $($afterUpd.Data.code); $((@($runUpd.Data.columns | ForEach-Object { $_.label })) -join '|')" ($upd.Status -eq 200 -and $upd.Message -eq 'Updated Successfully.' -and $afterUpd.Data.name -eq 'E2E9 Pastors Renamed' -and $null -eq $afterUpd.Data.description -and (@($afterUpd.Data.columnIds) -join ',') -eq '417,402' -and $afterUpd.Data.typeId -eq 4 -and $afterUpd.Data.code -eq $code -and (@($runUpd.Data.columns | ForEach-Object { $_.label }) -join '|') -eq 'Mobile Number|First Name')
    $updDup = Invoke-Api 'PUT' 'CustomReport' 'UpdateCustomReport' @{ id = $rid; name = 'E2E9 Pastors'; columnIds = @(402) } $admin
    $sid = [int](Get-One "SELECT Id FROM Diocese.CustomReport WHERE DioceseId = $dA AND TypeId = 5")
    $updClash = Invoke-Api 'PUT' 'CustomReport' 'UpdateCustomReport' @{ id = $sid; name = 'E2E9 Pastors'; columnIds = @(501) } $admin
    $updSame = Invoke-Api 'PUT' 'CustomReport' 'UpdateCustomReport' @{ id = $rid; name = 'E2E9 Pastors Renamed'; columnIds = @(402) } $admin
    $updBadCol = Invoke-Api 'PUT' 'CustomReport' 'UpdateCustomReport' @{ id = $rid; name = 'E2E9 Pastors Renamed'; columnIds = @(501) } $admin
    $updMissing = Invoke-Api 'PUT' 'CustomReport' 'UpdateCustomReport' @{ id = 999999999; name = 'x'; columnIds = @(402) } $admin
    $updZero = Invoke-Api 'PUT' 'CustomReport' 'UpdateCustomReport' @{ id = 0; name = 'x'; columnIds = @(402) } $admin
    Add-Case 'CUS-19' 'Update: the freed name is usable again (200), a report keeps its own name (the Staff report already named E2E9 Pastors: 200, no clash with the Pastor type), a column of another type is 422, an unknown id is 404, id 0 is 400' '200; 200; 200; 422; 404; 400' "$($updDup.Status); $($updClash.Status); $($updBadCol.Status); $($updMissing.Status); $($updZero.Status) $($updZero.Errors[0].message); same-name $($updSame.Status)" ($updDup.Status -eq 200 -and $updClash.Status -eq 200 -and $updSame.Status -eq 200 -and $updBadCol.Status -eq 422 -and $updMissing.Status -eq 404 -and $updZero.Status -eq 400 -and $updZero.Errors[0].message -eq 'Report Is Required.')
    $a1 = Invoke-Api 'POST' 'CustomReport' 'SaveCustomReport' @{ typeId = 4; name = 'E2E9 Second Pastor Report'; columnIds = @(402) } $admin
    $a2 = Invoke-Api 'PUT' 'CustomReport' 'UpdateCustomReport' @{ id = [int]$a1.Data; name = 'E2E9 Pastors Renamed'; columnIds = @(402) } $admin
    Add-Case 'CUS-20' 'Update to a name another live report of the same type already has is 409' '409 A Report With This Name Already Exists.' "$($a2.Status) $($a2.Message)" ($a1.Status -eq 201 -and $a2.Status -eq 409 -and $a2.Message -eq 'A Report With This Name Already Exists.')

    $del = Invoke-Api 'DELETE' 'CustomReport' 'DeleteCustomReport' $null $admin "?id=$([int]$a1.Data)"
    $delAgain = Invoke-Api 'DELETE' 'CustomReport' 'DeleteCustomReport' $null $admin "?id=$([int]$a1.Data)"
    $getDeleted = Invoke-Api 'GET' 'CustomReport' 'GetCustomReport' $null $admin "?id=$([int]$a1.Data)"
    $runDeleted = Invoke-Api 'GET' 'CustomReport' 'RunCustomReport' $null $admin "?reportId=$([int]$a1.Data)"
    $softDeleted = Get-Rows "SELECT COUNT(*) FROM Diocese.CustomReport WHERE Id = $([int]$a1.Data) AND IsDeleted = 1"
    $reuse = Invoke-Api 'POST' 'CustomReport' 'SaveCustomReport' @{ typeId = 4; name = 'E2E9 Second Pastor Report'; columnIds = @(404) } $admin
    Add-Case 'CUS-21' 'Delete: 200 "Deleted Successfully." and a soft delete; the second delete, a get and a run are 404; the name is free again' '200; 404; 404; 404; row kept deleted; 201' "$($del.Status) $($del.Message); $($delAgain.Status); $($getDeleted.Status); $($runDeleted.Status); soft $softDeleted; reuse $($reuse.Status)" ($del.Status -eq 200 -and $del.Message -eq 'Deleted Successfully.' -and $delAgain.Status -eq 404 -and $getDeleted.Status -eq 404 -and $runDeleted.Status -eq 404 -and $softDeleted -eq 1 -and $reuse.Status -eq 201)
    $withEdu = Invoke-Api 'PUT' 'CustomReport' 'UpdateCustomReport' @{ id = $rid; name = 'E2E9 Pastors Renamed'; columnIds = @(402, 454) } $admin
    Invoke-Sql "UPDATE Diocese.CustomReportColumnCatalog SET IsActive = 0 WHERE Id = 454" | Out-Null
    $runOld = Invoke-Api 'GET' 'CustomReport' 'RunCustomReport' $null $admin "?reportId=$rid"
    $cat454 = Invoke-Api 'GET' 'CustomReport' 'GetCustomReportColumns' $null $admin '?typeId=4'
    $prev454 = Invoke-Api 'GET' 'CustomReport' 'RunCustomReport' $null $admin (Join-Query @{ typeId = 4; columnIds = @(402, 454) })
    Invoke-Sql "UPDATE Diocese.CustomReportColumnCatalog SET IsActive = 1 WHERE Id = 454" | Out-Null
    Add-Case 'CUS-22' 'A deactivated catalogue column (454 deactivated and restored by this script): it leaves the catalogue, a preview with it is 422, a saved report that used it still runs with the other columns' 'catalogue 54; 422; saved run 200' "catalogue $(((@($cat454.Data | ForEach-Object { @($_.columns).Count } | Measure-Object -Sum).Sum))); $($prev454.Status); $($runOld.Status)" ((@($cat454.Data | ForEach-Object { @($_.columns).Count } | Measure-Object -Sum).Sum) -eq 54 -and $prev454.Status -eq 422 -and $runOld.Status -eq 200)
    $secretFree = Invoke-Api 'GET' 'CustomReport' 'RunCustomReport' $null $admin (Join-Query @{ typeId = 4; columnIds = @(415, 416, 402); pageSize = 10 })
    Add-Case 'CUS-23' 'The Login Email column shows the e-mail and never a password: no password, hash or encrypted value in a pastor run with all contact columns' 'e-mails present, no secret' "$($secretFree.Status) rows $($secretFree.Data.totalCount)" ($secretFree.Status -eq 200 -and $secretFree.Raw -match '@e2e' -and $secretFree.Raw -notmatch '(?i)password|hash|0x01')
    #endregion

    #region Export and print
    $pages = @()
    $pageNumber = 1; $total = 0
    do { $pg = Invoke-Api 'GET' 'CustomReport' 'RunCustomReport' $null $admin (Join-Query @{ typeId = 4; columnIds = @(402, 404); pageNumber = $pageNumber; pageSize = 2 }); $pages += @($pg.Data.rows); $total = [int]$pg.Data.totalCount; $pageNumber++ } while ($pages.Count -lt $total -and $pageNumber -lt 10)
    Add-Case 'EXP-01' 'Export-all (the shared table pages through the whole filtered list, 2 rows at a time) collects all 5 pastors exactly once' '5 rows, no duplicate' "$($pages.Count) rows, distinct $(@($pages | ForEach-Object { $_[0] } | Sort-Object -Unique).Count)" ($pages.Count -eq 5 -and @($pages | ForEach-Object { $_[0] } | Sort-Object -Unique).Count -eq 5)
    Add-Case 'EXP-02' 'No report endpoint returns a file or a path (nothing is written to a public folder)' 'JSON envelopes only' "$($par.Raw.Substring(0, 20))" ($par.Raw.TrimStart().StartsWith('{') -and $par.Raw -notmatch '(?i)\.pdf|wwwroot|RDLC')
    #endregion
}
finally
{
    try { Invoke-Sql "UPDATE Diocese.CustomReportColumnCatalog SET IsActive = 1 WHERE Id = 454" | Out-Null } catch { }
    $cleanupError = $null
    try { Remove-E2eData } catch { $cleanupError = $_.Exception.Message }
    $after = $null
    try { $after = Get-Counts } catch { $after = "unreadable: $($_.Exception.Message)" }
    $cleanOk = ($null -eq $cleanupError -and $null -ne $baseline -and $after -eq $baseline)
    Add-Case 'CLN-1' 'Cleanup: the e2e dioceses, accounts, people, parishes, institutes, ministries, postings, announcements, messages and custom reports are removed and every table count is back at its starting value' 'counts equal the baseline' "before $baseline, after $after$(if ($cleanupError) { ', error ' + $cleanupError })" $cleanOk
}

$results | Format-Table Id, Status, Case -AutoSize -Wrap | Out-String -Width 250 | Write-Host
$failed = @($results | Where-Object { $_.Status -ne 'Pass' })
foreach ($f in $failed) { Write-Host "FAIL $($f.Id): $($f.Case)`n   expected: $($f.Expected)`n   actual:   $($f.Actual)" }
Write-Host "e2e-phase9: $(@($results | Where-Object { $_.Status -eq 'Pass' }).Count) / $($results.Count) passed"
if ($failed.Count -gt 0) { exit 1 }
