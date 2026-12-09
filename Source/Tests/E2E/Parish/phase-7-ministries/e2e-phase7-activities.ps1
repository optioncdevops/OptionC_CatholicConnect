# End-to-end checks of Parish phase 7 step C (the activities of the church, the councils and the programs, and the calendar; decisions
# P43 and P44) against a running Parish API and the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase7-activities.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with two parishes, a reader role with Read Only on Council (40) only, two administrators and a reader with sign-in
# (e-mails ending @e2e.catholicconnect.local, random passwords generated here), a family in a base community (kept data: the base community activities were removed by script 851), a council with a member, a program and a council of
# parish two, and removes everything it created in the finally block. No existing row is changed.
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

$tag = "e7c$(Get-Random -Minimum 100000 -Maximum 999999)"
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
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @ReaderRoleId, 40, 2);
INSERT INTO Parish.BaseCommunity (ParishId, Name, AreaCovered, EstablishedOn) VALUES (@ParishId, N'Ward $tag', N'North', '2005-01-01');
DECLARE @Bec int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, StateId, ZipCode, CountryId, BaseCommunityId) VALUES
 (@ParishId, N'$tag-F1', N'Act$tag', N'5551110000', N'$tag.f1$domain', N'1 Family Road', N'Testville', @StateId, N'12345', 1, @Bec);
DECLARE @FamilyId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId) VALUES
 (@ParishId, @FamilyId, N'$tag-M1', N'Anna', N'Act$tag', '1980-01-01', 1, 1, 1, N'5551110001', 1);
DECLARE @Anna int = CAST(SCOPE_IDENTITY() AS int);
UPDATE Parish.Family SET HeadMemberId = @Anna WHERE Id = @FamilyId;
INSERT INTO Parish.MinistryKey (Kind) VALUES (2);
DECLARE @Council int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.Council (Id, ParishId, Name, EstablishedOn) VALUES (@Council, @ParishId, N'Council $tag', '2010-01-01');
INSERT INTO Parish.MinistryKey (Kind) VALUES (2);
DECLARE @OtherCouncil int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.Council (Id, ParishId, Name, EstablishedOn) VALUES (@OtherCouncil, @Parish2Id, N'Other Council $tag', '2010-01-01');
INSERT INTO Parish.MinistryMemberKey (Kind) VALUES (2);
DECLARE @AnnaRow int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.CouncilMember (Id, CouncilId, PersonType, MemberId, ManagementRoleId, DateFrom, Status) VALUES (@AnnaRow, @Council, 10, @Anna, 1, '2011-01-01', 1);
INSERT INTO Parish.ParishProgram (ParishId, Name, EstablishedOn, Status) VALUES (@ParishId, N'Program $tag', '2020-01-01', 2);
DECLARE @Program int = CAST(SCOPE_IDENTITY() AS int);
SELECT CONCAT(@Bec, '|', @Anna, '|', @Council, '|', @OtherCouncil, '|', @AnnaRow, '|', @Program);
"@
    $ids = (Get-Scalar $setup).Split('|')
    $bec = [int]$ids[0]; $anna = [int]$ids[1]; $council = [int]$ids[2]; $otherCouncil = [int]$ids[3]; $annaRow = [int]$ids[4]; $program = [int]$ids[5]

    $tokens = @{}
    $signIns = @()
    foreach ($who in @('admin', 'admin2', 'reader'))
    {
        $password = if ($who -eq 'reader') { $passReader } else { $passAdmin }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'E7C-01' 'Setup: the two administrators and the reader (Read Only on Council only) sign in' '200 x3' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region E7C-02 rights
    $r0 = Invoke-Api $BaseUrl 'GET' 'Activity' 'GetActivities' $null ''
    $r1 = Invoke-Api $BaseUrl 'GET' 'CouncilActivity' 'GetActivities' $null $tokens.reader "?parentId=$council"
    $r2 = Invoke-Api $BaseUrl 'GET' 'Activity' 'GetActivities' $null $tokens.reader
    $r3 = Invoke-Api $BaseUrl 'POST' 'CouncilActivity' 'SaveActivity' @{ parentId = $council; title = 'Nope'; startsAt = '2024-09-01T09:00:00'; organizerIds = @($annaRow) } $tokens.reader
    Add-Case 'E7C-02' 'Rights: no token; the reader lists a council''s activities (Council Read Only), the church activities (no Activities right), adds a council activity (Read Only)' '401; 200; 403; 403' "$($r0.Status); $($r1.Status); $($r2.Status); $($r3.Status)" ($r0.Status -eq 401 -and $r1.Status -eq 200 -and $r2.Status -eq 403 -and $r3.Status -eq 403)
    #endregion

    #region E7C-03 church activities
    $o1 = Invoke-Api $BaseUrl 'GET' 'Activity' 'GetActivityOptions' $null $tokens.admin
    $c1 = Invoke-Api $BaseUrl 'POST' 'Activity' 'SaveActivity' @{ title = "Feast $tag"; startsAt = '2024-08-15T10:00:00'; status = 1; organizerIds = @($council); sponsoredBy = 'Parish' } $tokens.admin
    $church = [int]$c1.Data
    $c2 = Invoke-Api $BaseUrl 'POST' 'Activity' 'SaveActivity' @{ title = "Feast $tag"; startsAt = '2024-08-15T18:00:00'; organizerIds = @($council) } $tokens.admin
    $c3 = Invoke-Api $BaseUrl 'POST' 'Activity' 'SaveActivity' @{ title = "Wrong $tag"; startsAt = '2024-08-15T18:00:00'; organizerIds = @($otherCouncil) } $tokens.admin
    $c4 = Invoke-Api $BaseUrl 'POST' 'Activity' 'SaveActivity' @{ title = ''; startsAt = $null; status = 9; organizerIds = @(); participantsMen = 10000; expenses = -1 } $tokens.admin
    $c5 = Invoke-Api $BaseUrl 'PUT' 'Activity' 'UpdateActivity' @{ id = $church; title = "Feast $tag"; startsAt = '2024-08-15T11:00:00'; status = 4; organizerIds = @($council); participantsMen = 10; participantsWomen = 12; participantsChildren = 5; expenses = 1250.5; results = 'Good' } $tokens.admin
    $c6 = Invoke-Api $BaseUrl 'GET' 'Activity' 'GetActivity' $null $tokens.admin "?id=$church"
    $offered = @($o1.Data.headedBy | Where-Object { $_.id -eq $council }).Count
    Add-Case 'E7C-03' 'Church: the options offer the council; SaveActivity; the same title that day; a council of parish two; an invalid body; UpdateActivity; GetActivity' "parish $tag offered 1; 201; 409 An Activity With This Title Already Exists On This Day.; 422 A Selected Organizer Does Not Belong To This Activity.; 400; 200; status 4, 1250.5, Council $tag" "$($o1.Data.parent.name) offered $offered; $($c1.Status); $($c2.Status) $($c2.Message); $($c3.Status) $($c3.Message); $($c4.Status); $($c5.Status); status $($c6.Data.status), $($c6.Data.expenses), $(@($c6.Data.organizers)[0].name)" ($o1.Data.parent.name -eq "E2E Parish $tag" -and $offered -eq 1 -and $c1.Status -eq 201 -and $c2.Status -eq 409 -and $c2.Message -eq 'An Activity With This Title Already Exists On This Day.' -and $c3.Status -eq 422 -and $c3.Message -eq 'A Selected Organizer Does Not Belong To This Activity.' -and $c4.Status -eq 400 -and $c5.Status -eq 200 -and $c6.Data.status -eq 4 -and $c6.Data.expenses -eq 1250.5 -and @($c6.Data.organizers)[0].name -eq "Council $tag")
    #endregion

    #region E7C-04 a council's activities
    $m1 = Invoke-Api $BaseUrl 'GET' 'CouncilActivity' 'GetActivityOptions' $null $tokens.reader "?parentId=$council"
    $m2 = Invoke-Api $BaseUrl 'POST' 'CouncilActivity' 'SaveActivity' @{ parentId = $council; title = "Retreat $tag"; startsAt = '2024-09-01T09:00:00'; organizerIds = @($annaRow) } $tokens.admin
    $councilActivity = [int]$m2.Data
    $m3 = Invoke-Api $BaseUrl 'POST' 'CouncilActivity' 'SaveActivity' @{ parentId = $council; title = "Self $tag"; startsAt = '2024-09-01T09:00:00'; organizerIds = @($council) } $tokens.admin
    $m4 = Invoke-Api $BaseUrl 'POST' 'CouncilActivity' 'SaveActivity' @{ parentId = $council; title = "Old $tag"; startsAt = '2009-09-01T09:00:00'; organizerIds = @($annaRow) } $tokens.admin
    $m5 = Invoke-Api $BaseUrl 'POST' 'AssociationActivity' 'SaveActivity' @{ parentId = $council; title = "Wrong kind $tag"; startsAt = '2024-09-01T09:00:00'; organizerIds = @($annaRow) } $tokens.admin
    $m6 = Invoke-Api $BaseUrl 'GET' 'CouncilActivity' 'GetActivities' $null $tokens.reader "?parentId=$council"
    Add-Case 'E7C-04' 'Council: options (the council, Anna); SaveActivity headed by Anna''s row; by the council itself; before the establishment; through the association controller; the list read by the reader' "Council $tag, 1 choice; 201; 422; 422 The Activity Cannot Start Before The Establishment Date.; 404; 1 row headed by Act$tag, Anna" "$($m1.Data.parent.name), $(@($m1.Data.headedBy).Count) choice; $($m2.Status); $($m3.Status); $($m4.Status) $($m4.Message); $($m5.Status); $($m6.Data.totalCount) row headed by $(@($m6.Data.items)[0].headedBy)" ($m1.Data.parent.name -eq "Council $tag" -and @($m1.Data.headedBy).Count -eq 1 -and $m2.Status -eq 201 -and $m3.Status -eq 422 -and $m4.Status -eq 422 -and $m4.Message -eq 'The Activity Cannot Start Before The Establishment Date.' -and $m5.Status -eq 404 -and $m6.Data.totalCount -eq 1 -and @($m6.Data.items)[0].headedBy -eq "Act$tag, Anna")
    #endregion

    #region E7C-05 program, and the removed base community activities
    $b1 = Invoke-Api $BaseUrl 'POST' 'BaseCommunityActivity' 'SaveActivity' @{ parentId = $bec; title = "Rosary $tag"; startsAt = '2024-10-01T19:00:00'; organizerIds = @($anna) } $tokens.admin
    $b2 = Invoke-Api $BaseUrl 'POST' 'ProgramActivity' 'SaveActivity' @{ parentId = $program; title = "Early $tag"; startsAt = '2019-11-01T19:00:00'; organizerIds = @($council) } $tokens.admin
    $b3 = Invoke-Api $BaseUrl 'POST' 'ProgramActivity' 'SaveActivity' @{ parentId = $program; title = "Kickoff $tag"; startsAt = '2024-10-20T19:00:00'; organizerIds = @($council) } $tokens.admin
    $b4 = Invoke-Api $BaseUrl 'GET' 'BaseCommunityActivity' 'GetActivityOptions' $null $tokens.admin "?parentId=$bec"
    Add-Case 'E7C-05' 'Base community activity (removed, script 851); program activity before the program; program activity; the base community''s choices (removed)' '404; 422; 201; 404' "$($b1.Status); $($b2.Status); $($b3.Status); $($b4.Status)" ($b1.Status -eq 404 -and $b2.Status -eq 422 -and $b3.Status -eq 201 -and $b4.Status -eq 404)
    #endregion

    #region E7C-06 an inactive council
    Invoke-Sql "UPDATE Parish.Council SET IsActive = 0 WHERE Id = $council;" | Out-Null
    $i1 = Invoke-Api $BaseUrl 'PUT' 'CouncilActivity' 'UpdateActivity' @{ id = $councilActivity; title = "Retreat $tag"; startsAt = '2024-09-01T09:00:00'; organizerIds = @($annaRow) } $tokens.admin
    $i2 = Invoke-Api $BaseUrl 'DELETE' 'CouncilActivity' 'DeleteActivity' $null $tokens.admin "?id=$councilActivity"
    $i3 = Invoke-Api $BaseUrl 'GET' 'CouncilActivity' 'GetActivity' $null $tokens.admin "?id=$councilActivity"
    Invoke-Sql "UPDATE Parish.Council SET IsActive = 1 WHERE Id = $council;" | Out-Null
    Add-Case 'E7C-06' 'The council made inactive: update and delete its activity; read it' '409 This Group Is Inactive, So Its Activities Cannot Be Changed.; 409; 200 parent inactive' "$($i1.Status) $($i1.Message); $($i2.Status); $($i3.Status) parent $(if ($i3.Data.parentIsActive) { 'active' } else { 'inactive' })" ($i1.Status -eq 409 -and $i1.Message -eq 'This Group Is Inactive, So Its Activities Cannot Be Changed.' -and $i2.Status -eq 409 -and $i3.Status -eq 200 -and -not $i3.Data.parentIsActive)
    #endregion

    #region E7C-07 calendar
    $k1 = Invoke-Api $BaseUrl 'GET' 'Activity' 'GetActivityCalendar' $null $tokens.admin '?fromDate=2024-08-01&toDate=2024-09-30'
    $k2 = Invoke-Api $BaseUrl 'GET' 'Activity' 'GetActivityCalendar' $null $tokens.admin '?fromDate=2024-09-15&toDate=2024-10-31'
    $k3 = Invoke-Api $BaseUrl 'GET' 'Activity' 'GetActivityCalendar' $null $tokens.admin '?fromDate=2024-08-01&toDate=2024-12-31'
    $k4 = Invoke-Api $BaseUrl 'GET' 'Activity' 'GetActivityCalendar' $null $tokens.reader '?fromDate=2024-08-01&toDate=2024-09-30'
    $k5 = Invoke-Api $BaseUrl 'GET' 'Activity' 'GetActivityCalendar' $null $tokens.admin2 '?fromDate=2024-08-01&toDate=2024-09-30'
    $kinds1 = (@($k1.Data) | ForEach-Object { $_.parentKind } | Sort-Object) -join ','
    $kinds2 = (@($k2.Data) | ForEach-Object { $_.parentKind } | Sort-Object) -join ','
    Add-Case 'E7C-07' 'Calendar: August-September (church, council); mid September-October (program); five months; the reader (no Activities right); parish two' '0,2; 6; 400 Choose A Date Range Of At Most 62 Days.; 403; 0 rows' "$kinds1; $kinds2; $($k3.Status) $(@($k3.Body.errors.PSObject.Properties.Value) | Select-Object -First 1); $($k4.Status); $(@($k5.Data).Count) rows" ($kinds1 -eq '0,2' -and $kinds2 -eq '6' -and $k3.Status -eq 400 -and $k3.Raw -like '*Choose A Date Range Of At Most 62 Days.*' -and $k4.Status -eq 403 -and @($k5.Data).Count -eq 0)
    #endregion

    #region E7C-08 delete
    $d1 = Invoke-Api $BaseUrl 'DELETE' 'Activity' 'DeleteActivity' $null $tokens.admin2 "?id=$church"
    $d2 = Invoke-Api $BaseUrl 'DELETE' 'CouncilActivity' 'DeleteActivity' $null $tokens.admin "?id=$church"
    $d3 = Invoke-Api $BaseUrl 'DELETE' 'Activity' 'DeleteActivity' $null $tokens.admin "?id=$church"
    $d4 = Invoke-Api $BaseUrl 'GET' 'Activity' 'GetActivity' $null $tokens.admin "?id=$church"
    Add-Case 'E7C-08' 'DeleteActivity: the church activity by parish two; through the council controller; by the admin; GetActivity after' '404; 404; 200 Deleted successfully.; 404' "$($d1.Status); $($d2.Status); $($d3.Status) $($d3.Message); $($d4.Status)" ($d1.Status -eq 404 -and $d2.Status -eq 404 -and $d3.Status -eq 200 -and $d3.Message -eq 'Deleted successfully.' -and $d4.Status -eq 404)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DELETE o FROM Parish.ActivityOrganizer AS o INNER JOIN Parish.Activity AS a ON a.Id = o.ActivityId INNER JOIN dbo.Parish AS p ON p.Id = a.ParishId WHERE p.DioceseId = @DioceseId;
DELETE a FROM Parish.Activity AS a INNER JOIN dbo.Parish AS p ON p.Id = a.ParishId WHERE p.DioceseId = @DioceseId;
DECLARE @GoneMinistries TABLE (Id int PRIMARY KEY); INSERT INTO @GoneMinistries SELECT g.Id FROM Parish.vw_Ministry AS g INNER JOIN dbo.Parish AS p ON p.Id = g.ParishId WHERE p.DioceseId = @DioceseId;
DECLARE @GoneMembers TABLE (Id int PRIMARY KEY); INSERT INTO @GoneMembers SELECT mm.Id FROM Parish.vw_MinistryMember AS mm WHERE mm.MinistryId IN (SELECT Id FROM @GoneMinistries);
DELETE FROM Parish.AssociationMember WHERE Id IN (SELECT Id FROM @GoneMembers); DELETE FROM Parish.CouncilMember WHERE Id IN (SELECT Id FROM @GoneMembers); DELETE FROM Parish.CommunityMember WHERE Id IN (SELECT Id FROM @GoneMembers);
DELETE FROM Parish.MinistryMemberKey WHERE Id IN (SELECT Id FROM @GoneMembers);
DELETE FROM Parish.Association WHERE Id IN (SELECT Id FROM @GoneMinistries); DELETE FROM Parish.Council WHERE Id IN (SELECT Id FROM @GoneMinistries); DELETE FROM Parish.Community WHERE Id IN (SELECT Id FROM @GoneMinistries);
DELETE FROM Parish.MinistryKey WHERE Id IN (SELECT Id FROM @GoneMinistries);
DELETE g FROM Parish.ParishProgram AS g INNER JOIN dbo.Parish AS p ON p.Id = g.ParishId WHERE p.DioceseId = @DioceseId;
UPDATE f SET BaseCommunityId = NULL, HeadMemberId = NULL FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE b FROM Parish.BaseCommunity AS b INNER JOIN dbo.Parish AS p ON p.Id = b.ParishId WHERE p.DioceseId = @DioceseId;
DELETE m FROM Parish.Member AS m INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId WHERE p.DioceseId = @DioceseId;
DELETE f FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @DioceseId;
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.Activity WHERE Title LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.vw_Ministry WHERE Name LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.Member WHERE Code LIKE N'$tag%') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'E7C-99' 'Cleanup: the test diocese, parishes, role, rights, family, member, community, councils, program, activities and accounts are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
