# End-to-end checks of Parish phase 8 step D (the worship planner: settings, services and templates, the clone, teams of the parish and of a service with
# their members, worship roles, schedule items with songs, rehearsals, and the in-use guards) against a running Parish API and the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase8-worship-planner.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with two parishes, a reader role with Read Only on Worship Services (92) only, two administrators and a reader
# (e-mails ending @e2e.catholicconnect.local, random passwords generated here) and a song, and removes everything it created in the finally block. No existing
# row is changed.
param([string]$BaseUrl = 'http://localhost:5084')

$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$project = Join-Path $repo 'Source\Backend\src\Services\Parish\CatholicConnect.Parish.API'
#region Database access
$line = (dotnet user-secrets list --project $project) | Where-Object { $_ -like 'ConnectionStrings:ConnString*' } | Select-Object -First 1
if (-not $line) { throw 'ConnectionStrings:ConnString is not in the user-secrets of the Parish API project.' }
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

function Get-Scalar([string]$query) { return (Invoke-Sql $query | Where-Object { $_ -and $_.Trim() } | Select-Object -Last 1).Trim() }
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

function Invoke-Api([string]$base, [string]$method, [string]$controller, [string]$action, $body, [string]$token, [string]$query = '')
{
    $headers = @{}
    if ($token) { $headers['Authorization'] = "Bearer $token" }
    $arguments = @{ Uri = "$base/api/v1/$controller/$action$query"; Method = $method; Headers = $headers; UseBasicParsing = $true }
    if ($null -ne $body) { $arguments['Body'] = [Text.Encoding]::UTF8.GetBytes(($body | ConvertTo-Json -Compress -Depth 8)); $arguments['ContentType'] = 'application/json; charset=utf-8' }
    try
    {
        $response = Invoke-WebRequest @arguments
        return ConvertTo-Answer ([int]$response.StatusCode) $response.Content
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        return ConvertTo-Answer ([int]$failure.StatusCode) ((New-Object System.IO.StreamReader($failure.GetResponseStream())).ReadToEnd())
    }
}

function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}
#endregion


$tag = "e8d$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passReader = New-Password
$mail = @{ admin = "$tag.admin$domain"; admin2 = "$tag.admin2$domain"; reader = "$tag.reader$domain" }

try
{
    #region Setup
    $setup = @"
DECLARE @StateId int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id);
DECLARE @pa varbinary(512), @pr varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pa OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passReader', @PasswordEncrypted = @pr OUTPUT;
INSERT INTO dbo.Diocese (Code, Name, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Email, Mobile)
VALUES (N'$tag', N'E2E Diocese $tag', '1900-01-01', '1900-01-01', N'1 Cathedral Way', N'Testopolis', @StateId, N'10000', 1, N'$tag.diocese$domain', N'5550000000');
DECLARE @DioceseId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag', N'E2E Parish $tag', N'Saint Test', '2000-01-01', '2000-01-01', N'1 Test Street', N'Testville', @StateId, N'12345', 1, N'5551234567', N'$tag.parish$domain');
DECLARE @ParishId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag-2', N'E2E Parish Two $tag', N'Saint Other', '2000-01-01', '2000-01-01', N'9 Other Street', N'Otherville', @StateId, N'12346', 1, N'5559876543', N'$tag.parish2$domain');
DECLARE @Parish2Id int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E Reader $tag', 2, 0, @ParishId);
DECLARE @ReaderRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId,  N'$($mail.admin)',  @pa, N'E2E', N'Admin', 1, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)', @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.reader)', @pr, N'E2E', N'Reader', @ReaderRoleId, 1, 0, 0, 1);
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @ReaderRoleId, 92, 2);
INSERT INTO Parish.SongCategory (ParishId, Name) VALUES (@ParishId, N'Hymns $tag');
INSERT INTO Parish.Song (ParishId, CategoryId, Title, Link) VALUES (@ParishId, CAST(SCOPE_IDENTITY() AS int), N'Song $tag', N'https://example.org/song');
DECLARE @SongId int = CAST(SCOPE_IDENTITY() AS int);
SELECT CONCAT(@ParishId, '|', @Parish2Id, '|', @SongId, '|',
              (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.admin)'), '|', (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.reader)'), '|',
              (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.admin2)'));
"@
    $ids = (Get-Scalar $setup).Split('|')
    $song = [int]$ids[2]; $adminUser = [int]$ids[3]; $readerUser = [int]$ids[4]; $admin2User = [int]$ids[5]

    $tokens = @{}
    $signIns = @()
    foreach ($who in @('admin', 'admin2', 'reader'))
    {
        $password = if ($who -eq 'reader') { $passReader } else { $passAdmin }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'E8D-01' 'Setup: the two administrators and the reader (Read Only on Worship Services only) sign in' '200 x3' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region E8D-02 rights
    $r0 = Invoke-Api $BaseUrl 'GET' 'WorshipService' 'GetWorshipServices' $null '' '?pageNumber=1&pageSize=10'
    $r1 = Invoke-Api $BaseUrl 'GET' 'WorshipService' 'GetWorshipServices' $null $tokens.reader '?pageNumber=1&pageSize=10'
    $r2 = Invoke-Api $BaseUrl 'GET' 'WorshipSetting' 'GetWorshipSetting' $null $tokens.reader
    $r3 = Invoke-Api $BaseUrl 'POST' 'WorshipService' 'SaveWorshipService' @{ title = 'Nope'; serviceDate = '2099-01-01'; startsAt = '09:00:00'; endsAt = '10:00:00'; place = 'X' } $tokens.reader
    $r4 = Invoke-Api $BaseUrl 'GET' 'WorshipTeam' 'GetWorshipTeams' $null $tokens.reader
    Add-Case 'E8D-02' 'Rights: no token; the reader lists the services (Read Only), reads the settings (no right), adds a service (Read Only), lists the parish teams (no right)' '401; 200; 403; 403; 403' "$($r0.Status); $($r1.Status); $($r2.Status); $($r3.Status); $($r4.Status)" ($r0.Status -eq 401 -and $r1.Status -eq 200 -and $r2.Status -eq 403 -and $r3.Status -eq 403 -and $r4.Status -eq 403)
    #endregion

    #region E8D-03 settings and roles
    $st1 = Invoke-Api $BaseUrl 'POST' 'WorshipSetting' 'SaveWorshipSetting' @{ sundayMassStartsAt = '09:00:00'; sundayMassEndsAt = '10:30:00'; weekdayRehearsalStartsAt = '18:00:00'; weekdayRehearsalEndsAt = '19:00:00' } $tokens.admin
    $st2 = Invoke-Api $BaseUrl 'POST' 'WorshipSetting' 'SaveWorshipSetting' @{ sundayMassStartsAt = '11:00:00'; sundayMassEndsAt = '10:30:00' } $tokens.admin
    $st3 = Invoke-Api $BaseUrl 'GET' 'WorshipService' 'GetWorshipServiceOptions' $null $tokens.admin
    $ro1 = Invoke-Api $BaseUrl 'POST' 'WorshipRole' 'SaveWorshipRole' @{ id = 0; name = "Lector $tag" } $tokens.admin
    $lector = [int]$ro1.Data
    $ro2 = Invoke-Api $BaseUrl 'POST' 'WorshipRole' 'SaveWorshipRole' @{ id = 0; name = "Lector $tag" } $tokens.admin
    $ro3 = Invoke-Api $BaseUrl 'POST' 'WorshipRole' 'SaveWorshipRole' @{ id = 0; name = "Cantor $tag" } $tokens.admin
    $cantor = [int]$ro3.Data
    $ro4 = Invoke-Api $BaseUrl 'POST' 'WorshipRole' 'SaveWorshipRole' @{ id = 0; name = "Lector $tag" } $tokens.admin2
    Add-Case 'E8D-03' 'Settings and roles: save the defaults; an end before its start; the defaults read by the service form; add a role; the same name; a second; the same name in parish two' '200 Saved successfully.; 400; Sunday 09:00:00-10:30:00, week day rehearsal 18:00:00; 201; 409 Role Already Exists.; 201; 201' "$($st1.Status) $($st1.Message); $($st2.Status); Sunday $($st3.Data.sundayMassStartsAt)-$($st3.Data.sundayMassEndsAt), week day rehearsal $($st3.Data.weekdayRehearsalStartsAt); $($ro1.Status); $($ro2.Status) $($ro2.Message); $($ro3.Status); $($ro4.Status)" ($st1.Status -eq 200 -and $st1.Message -eq 'Saved successfully.' -and $st2.Status -eq 400 -and $st3.Data.sundayMassStartsAt -eq '09:00:00' -and $st3.Data.sundayMassEndsAt -eq '10:30:00' -and $st3.Data.weekdayRehearsalStartsAt -eq '18:00:00' -and $ro1.Status -eq 201 -and $ro2.Status -eq 409 -and $ro2.Message -eq 'Role Already Exists.' -and $ro3.Status -eq 201 -and $ro4.Status -eq 201)
    #endregion

    #region E8D-04 services and templates
    $svcBody = @{ title = "Easter Vigil $tag"; serviceDate = '2099-04-11'; startsAt = '20:00:00'; endsAt = '23:00:00'; place = 'Main Church'; scheduleMemo = 'Fire, Exsultet, readings' }
    $v1 = Invoke-Api $BaseUrl 'POST' 'WorshipService' 'SaveWorshipService' $svcBody $tokens.admin
    $vigil = [int]$v1.Data
    $v2 = Invoke-Api $BaseUrl 'POST' 'WorshipService' 'SaveWorshipService' (@{} + $svcBody + @{ }) $tokens.admin
    $v3 = Invoke-Api $BaseUrl 'POST' 'WorshipService' 'SaveWorshipService' @{ title = "Other $tag"; serviceDate = '2099-04-11'; startsAt = '20:00:00'; endsAt = '21:00:00'; place = 'Hall' } $tokens.admin
    $v4 = Invoke-Api $BaseUrl 'POST' 'WorshipService' 'SaveWorshipService' @{ title = "Late $tag"; serviceDate = '2099-04-12'; startsAt = '20:00:00'; endsAt = '19:00:00'; place = 'Hall' } $tokens.admin
    $v5 = Invoke-Api $BaseUrl 'PUT' 'WorshipService' 'UpdateWorshipService' (@{ id = $vigil; isTemplate = $true } + $svcBody) $tokens.admin
    $v6 = Invoke-Api $BaseUrl 'GET' 'WorshipService' 'GetWorshipService' $null $tokens.admin2 "?id=$vigil"
    $v7 = Invoke-Api $BaseUrl 'GET' 'WorshipService' 'GetWorshipServices' $null $tokens.reader "?pageNumber=1&pageSize=10&search=Easter"
    $v8 = Invoke-Api $BaseUrl 'GET' 'WorshipTemplate' 'GetWorshipTemplates' $null $tokens.admin '?pageNumber=1&pageSize=10'
    Add-Case 'E8D-04' 'Services: add; the same title; another at the same date and start; an end before the start; update with Use As A Template; read by parish two; the list searched by the reader; the templates' '201; 409 Service Title Already Exists.; 409 Another Worship Service Starts At This Date And Time.; 400 End Time Must Be After Start Time.; 200; 404; 1 service; 1 template' "$($v1.Status); $($v2.Status) $($v2.Message); $($v3.Status) $($v3.Message); $($v4.Status) $(if ($v4.Raw -like '*End Time Must Be After Start Time.*') { 'End Time Must Be After Start Time.' }); $($v5.Status); $($v6.Status); $($v7.Data.totalCount) service; $($v8.Data.totalCount) template" ($v1.Status -eq 201 -and $v2.Status -eq 409 -and $v2.Message -eq 'Service Title Already Exists.' -and $v3.Status -eq 409 -and $v3.Message -eq 'Another Worship Service Starts At This Date And Time.' -and $v4.Status -eq 400 -and $v4.Raw -like '*End Time Must Be After Start Time.*' -and $v5.Status -eq 200 -and $v6.Status -eq 404 -and $v7.Data.totalCount -eq 1 -and $v8.Data.totalCount -eq 1)
    #endregion

    #region E8D-05 teams
    $members = @(@{ userId = $adminUser; roleId = $lector; isActive = $true }, @{ userId = $readerUser; roleId = $cantor; isActive = $false })
    $t1 = Invoke-Api $BaseUrl 'POST' 'WorshipTeam' 'SaveWorshipTeam' @{ name = "Choir $tag"; description = 'Parish choir'; members = $members } $tokens.admin
    $parishTeam = [int]$t1.Data
    $t2 = Invoke-Api $BaseUrl 'POST' 'WorshipTeam' 'SaveWorshipTeam' @{ name = "Choir $tag"; members = @() } $tokens.admin
    $t3 = Invoke-Api $BaseUrl 'POST' 'WorshipServiceTeam' 'SaveWorshipTeam' @{ serviceId = $vigil; name = "Choir $tag"; members = $members } $tokens.admin
    $serviceTeam = [int]$t3.Data
    $t4 = Invoke-Api $BaseUrl 'POST' 'WorshipServiceTeam' 'SaveWorshipTeam' @{ serviceId = $vigil; name = "Readers $tag"; members = @(@{ userId = $admin2User; roleId = $lector; isActive = $true }) } $tokens.admin
    $t5 = Invoke-Api $BaseUrl 'GET' 'WorshipTeam' 'GetWorshipTeam' $null $tokens.admin "?id=$serviceTeam"
    $t6 = Invoke-Api $BaseUrl 'GET' 'WorshipServiceTeam' 'GetWorshipTeams' $null $tokens.reader "?serviceId=$vigil"
    $t7 = Invoke-Api $BaseUrl 'GET' 'WorshipServiceTeam' 'GetWorshipTeamUsers' $null $tokens.admin "?serviceId=$vigil"
    $t8 = Invoke-Api $BaseUrl 'GET' 'WorshipServiceTeam' 'GetWorshipTeam' $null $tokens.admin "?id=$serviceTeam&serviceId=$vigil"
    $teamRow = @($t6.Data)[0]
    Add-Case 'E8D-05' 'Teams: a parish team with two members; the same name; a service team with the same name; a member of parish two; the service team read as a parish team; the service teams read by the reader; the users; the service team' "201; 409 Team Name Already Exists.; 201; 422 A Selected Member Is Not An Active User Of The Parish.; 404; 1 team, 1 active, 1 inactive; 2 users; 2 members" "$($t1.Status); $($t2.Status) $($t2.Message); $($t3.Status); $($t4.Status) $($t4.Message); $($t5.Status); $(@($t6.Data).Count) team, $($teamRow.activeCount) active, $($teamRow.inactiveCount) inactive; $(@($t7.Data).Count) users; $(@($t8.Data.members).Count) members" ($t1.Status -eq 201 -and $t2.Status -eq 409 -and $t2.Message -eq 'Team Name Already Exists.' -and $t3.Status -eq 201 -and $t4.Status -eq 422 -and $t4.Message -eq 'A Selected Member Is Not An Active User Of The Parish.' -and $t5.Status -eq 404 -and @($t6.Data).Count -eq 1 -and $teamRow.activeCount -eq 1 -and $teamRow.inactiveCount -eq 1 -and @($t7.Data).Count -eq 2 -and @($t8.Data.members).Count -eq 2)
    #endregion

    #region E8D-06 items and rehearsals
    $itemBody = @{ serviceId = $vigil; title = 'Entrance'; duration = '5 minutes'; orderNo = 1; teamId = $serviceTeam; ledBy = 'Choir Lead'; statusId = 1; songIds = @($song) }
    $i1 = Invoke-Api $BaseUrl 'POST' 'WorshipServiceItem' 'SaveWorshipServiceItem' $itemBody $tokens.admin
    $item = [int]$i1.Data
    $i2 = Invoke-Api $BaseUrl 'POST' 'WorshipServiceItem' 'SaveWorshipServiceItem' (@{} + $itemBody) $tokens.admin
    $i3 = Invoke-Api $BaseUrl 'POST' 'WorshipServiceItem' 'SaveWorshipServiceItem' @{ serviceId = $vigil; title = 'Gloria'; duration = '5'; orderNo = 2; teamId = $parishTeam; ledBy = 'X'; statusId = 1; songIds = @() } $tokens.admin
    $i4 = Invoke-Api $BaseUrl 'GET' 'WorshipServiceItem' 'GetWorshipServiceItems' $null $tokens.reader "?serviceId=$vigil"
    $i5 = Invoke-Api $BaseUrl 'GET' 'WorshipServiceItem' 'GetWorshipServiceItem' $null $tokens.admin "?id=$item"
    $h1 = Invoke-Api $BaseUrl 'POST' 'Rehearsal' 'SaveRehearsal' @{ serviceId = $vigil; itemId = $item; title = 'Choir Practice'; rehearsalDate = '2099-04-09'; startsAt = '18:00:00'; endsAt = '19:30:00'; statusId = 1 } $tokens.admin
    $rehearsal = [int]$h1.Data
    $h2 = Invoke-Api $BaseUrl 'GET' 'Rehearsal' 'GetRehearsals' $null $tokens.reader "?serviceId=$vigil"
    $h3 = Invoke-Api $BaseUrl 'GET' 'Rehearsal' 'GetRehearsalOptions' $null $tokens.admin "?serviceId=$vigil"
    Add-Case 'E8D-06' 'Items and rehearsals: an item with a song; the same order no; a parish team on an item; the items read by the reader; the item; a rehearsal; the rehearsals; the rehearsal choices' "201; 409 This Order No Already Exists In The Service.; 422 The Selected Team Is Not A Team Of This Service.; 1 item, songs Song $tag; songs $song; 201; 1 rehearsal of Entrance; 1 choice" "$($i1.Status); $($i2.Status) $($i2.Message); $($i3.Status) $($i3.Message); $(@($i4.Data).Count) item, songs $(@($i4.Data)[0].songs); songs $((@($i5.Data.songIds)) -join ','); $($h1.Status); $(@($h2.Data).Count) rehearsal of $(@($h2.Data)[0].itemTitle); $(@($h3.Data).Count) choice" ($i1.Status -eq 201 -and $i2.Status -eq 409 -and $i2.Message -eq 'This Order No Already Exists In The Service.' -and $i3.Status -eq 422 -and $i3.Message -eq 'The Selected Team Is Not A Team Of This Service.' -and @($i4.Data).Count -eq 1 -and @($i4.Data)[0].songs -eq "Song $tag" -and (@($i5.Data.songIds) -join ',') -eq "$song" -and $h1.Status -eq 201 -and @($h2.Data).Count -eq 1 -and @($h2.Data)[0].itemTitle -eq 'Entrance' -and @($h3.Data).Count -eq 1)
    #endregion

    #region E8D-07 in-use guards
    $g1 = Invoke-Api $BaseUrl 'DELETE' 'WorshipServiceItem' 'DeleteWorshipServiceItem' $null $tokens.admin "?id=$item"
    $g2 = Invoke-Api $BaseUrl 'DELETE' 'WorshipServiceTeam' 'DeleteWorshipTeam' $null $tokens.admin "?id=$serviceTeam&serviceId=$vigil"
    $g3 = Invoke-Api $BaseUrl 'DELETE' 'WorshipRole' 'DeleteWorshipRole' $null $tokens.admin "?id=$lector"
    $g4 = Invoke-Api $BaseUrl 'DELETE' 'Song' 'DeleteSong' $null $tokens.admin "?id=$song"
    Add-Case 'E8D-07' 'In use: delete the item a rehearsal uses; the team an item uses; the role a member holds; the song an item uses' '409 This Schedule Item Is Used By A Rehearsal And Cannot Be Deleted.; 409 This Team Is Used By A Schedule Item And Cannot Be Deleted.; 409 This Role Is Used By A Team And Cannot Be Deleted.; 409 This Song Is Used By A Worship Schedule And Cannot Be Deleted.' "$($g1.Status) $($g1.Message); $($g2.Status) $($g2.Message); $($g3.Status) $($g3.Message); $($g4.Status) $($g4.Message)" ($g1.Status -eq 409 -and $g1.Message -eq 'This Schedule Item Is Used By A Rehearsal And Cannot Be Deleted.' -and $g2.Status -eq 409 -and $g2.Message -eq 'This Team Is Used By A Schedule Item And Cannot Be Deleted.' -and $g3.Status -eq 409 -and $g3.Message -eq 'This Role Is Used By A Team And Cannot Be Deleted.' -and $g4.Status -eq 409 -and $g4.Message -eq 'This Song Is Used By A Worship Schedule And Cannot Be Deleted.')
    #endregion

    #region E8D-08 clone and templates
    $k1 = Invoke-Api $BaseUrl 'POST' 'WorshipService' 'CloneWorshipService' @{ sourceId = $vigil; title = "Vigil Copy $tag"; serviceDate = '2099-05-09'; startsAt = '20:00:00'; endsAt = '23:00:00'; place = 'Main Church' } $tokens.admin
    $copy = [int]$k1.Data
    $k2 = Invoke-Api $BaseUrl 'POST' 'WorshipService' 'CloneWorshipService' @{ sourceId = $vigil; title = "Copy By Two $tag"; serviceDate = '2099-06-09'; startsAt = '20:00:00'; endsAt = '23:00:00'; place = 'Main Church' } $tokens.admin2
    $k3 = Invoke-Api $BaseUrl 'GET' 'Rehearsal' 'GetRehearsals' $null $tokens.admin "?serviceId=$copy"
    $k4 = Invoke-Api $BaseUrl 'GET' 'WorshipServiceItem' 'GetWorshipServiceItems' $null $tokens.admin "?serviceId=$copy"
    $k5 = Invoke-Api $BaseUrl 'GET' 'WorshipServiceTeam' 'GetWorshipTeams' $null $tokens.admin "?serviceId=$copy"
    $k6 = Invoke-Api $BaseUrl 'DELETE' 'WorshipTemplate' 'RemoveWorshipTemplate' $null $tokens.admin "?id=$vigil"
    $k7 = Invoke-Api $BaseUrl 'DELETE' 'WorshipTemplate' 'RemoveWorshipTemplate' $null $tokens.admin "?id=$vigil"
    $k8 = Invoke-Api $BaseUrl 'GET' 'WorshipTemplate' 'GetWorshipTemplates' $null $tokens.admin '?pageNumber=1&pageSize=10'
    Add-Case 'E8D-08' 'Copy: the template into 2099-05-09; a copy by parish two; the rehearsals, items and teams of the copy; remove the template flag twice; the templates' "201; 404; 1 rehearsal on 2099-05-07 status 1; 1 item with Song $tag; 1 team with 1 active and 1 inactive; 200; 404; 0 templates" "$($k1.Status); $($k2.Status); $(@($k3.Data).Count) rehearsal on $(([string]@($k3.Data)[0].rehearsalDate).Substring(0, 10)) status $(@($k3.Data)[0].statusId); $(@($k4.Data).Count) item with $(@($k4.Data)[0].songs); $(@($k5.Data).Count) team with $(@($k5.Data)[0].activeCount) active and $(@($k5.Data)[0].inactiveCount) inactive; $($k6.Status); $($k7.Status); $($k8.Data.totalCount) templates" ($k1.Status -eq 201 -and $k2.Status -eq 404 -and @($k3.Data).Count -eq 1 -and ([string]@($k3.Data)[0].rehearsalDate).StartsWith('2099-05-07') -and @($k3.Data)[0].statusId -eq 1 -and @($k4.Data).Count -eq 1 -and @($k4.Data)[0].songs -eq "Song $tag" -and @($k5.Data).Count -eq 1 -and @($k5.Data)[0].activeCount -eq 1 -and @($k5.Data)[0].inactiveCount -eq 1 -and $k6.Status -eq 200 -and $k7.Status -eq 404 -and $k8.Data.totalCount -eq 0)
    #endregion

    #region E8D-09 deletes
    $x1 = Invoke-Api $BaseUrl 'DELETE' 'Rehearsal' 'DeleteRehearsal' $null $tokens.admin "?id=$rehearsal"
    $x2 = Invoke-Api $BaseUrl 'DELETE' 'WorshipServiceItem' 'DeleteWorshipServiceItem' $null $tokens.admin "?id=$item"
    $x3 = Invoke-Api $BaseUrl 'DELETE' 'WorshipService' 'DeleteWorshipService' $null $tokens.admin2 "?id=$vigil"
    $x4 = Invoke-Api $BaseUrl 'DELETE' 'WorshipService' 'DeleteWorshipService' $null $tokens.admin "?id=$vigil"
    $x5 = Invoke-Api $BaseUrl 'DELETE' 'WorshipService' 'DeleteWorshipService' $null $tokens.admin "?id=$copy"
    $x6 = Invoke-Api $BaseUrl 'DELETE' 'WorshipRole' 'DeleteWorshipRole' $null $tokens.admin "?id=$lector"
    $x7 = Invoke-Api $BaseUrl 'DELETE' 'WorshipTeam' 'DeleteWorshipTeam' $null $tokens.admin "?id=$parishTeam"
    $x8 = Invoke-Api $BaseUrl 'DELETE' 'WorshipRole' 'DeleteWorshipRole' $null $tokens.admin "?id=$lector"
    $x9 = Invoke-Api $BaseUrl 'DELETE' 'Song' 'DeleteSong' $null $tokens.admin "?id=$song"
    Add-Case 'E8D-09' 'Deletes: the rehearsal; the item; the service by parish two; the service; the copy; the role still held in the parish team; the parish team; the role; the song' '200; 200; 404; 200 Deleted successfully.; 200; 409; 200; 200; 200' "$($x1.Status); $($x2.Status); $($x3.Status); $($x4.Status) $($x4.Message); $($x5.Status); $($x6.Status); $($x7.Status); $($x8.Status); $($x9.Status)" ($x1.Status -eq 200 -and $x2.Status -eq 200 -and $x3.Status -eq 404 -and $x4.Status -eq 200 -and $x4.Message -eq 'Deleted successfully.' -and $x5.Status -eq 200 -and $x6.Status -eq 409 -and $x7.Status -eq 200 -and $x8.Status -eq 200 -and $x9.Status -eq 200)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DECLARE @Parishes TABLE (Id int PRIMARY KEY); INSERT INTO @Parishes SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId;
DECLARE @Services TABLE (Id int PRIMARY KEY); INSERT INTO @Services SELECT Id FROM Parish.WorshipService WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE s FROM Parish.WorshipServiceItemSong AS s INNER JOIN Parish.WorshipServiceItem AS i ON i.Id = s.ItemId WHERE i.ServiceId IN (SELECT Id FROM @Services);
DELETE FROM Parish.Rehearsal WHERE ServiceId IN (SELECT Id FROM @Services);
DELETE FROM Parish.WorshipServiceItem WHERE ServiceId IN (SELECT Id FROM @Services);
DELETE m FROM Parish.WorshipTeamMember AS m INNER JOIN Parish.WorshipTeam AS t ON t.Id = m.TeamId WHERE t.ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.WorshipTeam WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.WorshipService WHERE Id IN (SELECT Id FROM @Services);
DELETE FROM Parish.WorshipRole WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.WorshipSetting WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.Song WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.SongCategory WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE mr FROM Parish.ModuleRight AS mr WHERE mr.ParishId IN (SELECT Id FROM @Parishes);
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.WorshipService WHERE Title LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.WorshipRole WHERE Name LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.Song WHERE Title LIKE N'%$tag') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'E8D-99' 'Cleanup: the test diocese, parishes, role, rights, accounts, settings, services, teams, roles, items, rehearsals and the song are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-List Id, Status, Case, Expected, Actual | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }