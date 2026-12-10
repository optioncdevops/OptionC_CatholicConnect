# End-to-end checks of Parish phase 6 step A (the in-app notifications and the certificate / correction requests about register entries, P34 and P38) against a
# running Parish API and the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase6-requests.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with two parishes (the administrator of parish one is its pastor), a reader role with Read Only on New Registrations,
# Read Only on Baptism and Bereavement And Funerals for the parishioner role 10 of parish one, two administrators, a reader and a parishioner with sign-in (e-mails
# ending @e2e.catholicconnect.local, random passwords generated here), two families with three members in parish one (Zoe the parishioner and Zack in one family,
# Xena in another) and a baptism entry for Zack and for Xena, and removes everything it created in the finally block. No existing row is changed.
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

function New-Baptism([hashtable]$changes = @{})
{
    $baptism = @{ firstName = 'Visitor'; lastName = "Guest$tag"; gender = 0; dateOfBirth = '2019-03-02'; placeOfBirth = 'Elsewhere'; fatherName = 'Mark Guest'; motherName = 'Ruth Guest';
                  baptismName = 'Paul'; baptismDate = '2019-04-14'; place = "E2E Parish $tag"; ministerName = "Paul Pastor$tag"; godfatherName = 'Tom Sponsor' }
    foreach ($key in $changes.Keys) { $baptism[$key] = $changes[$key] }
    return $baptism
}
#endregion

$tag = "e6a$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passReader = New-Password; $passMember = New-Password
$mail = @{ admin = "$tag.admin$domain"; admin2 = "$tag.admin2$domain"; reader = "$tag.reader$domain"; member = "$tag.member$domain" }

try
{
    #region Setup
    $setup = @"
DECLARE @StateId int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id);
DECLARE @pa varbinary(512), @pr varbinary(512), @pm varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pa OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passReader', @PasswordEncrypted = @pr OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passMember', @PasswordEncrypted = @pm OUTPUT;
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
 (@DioceseId, @ParishId,  N'$($mail.admin)',  @pa, N'Paul', N'Pastor$tag', 1, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)', @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.reader)', @pr, N'E2E', N'Reader', @ReaderRoleId, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.member)', @pm, N'Zoe', N'Zed$tag', 10, 1, 0, 0, 1);
-- The administrator of parish one is its pastor, so the requests of the parish reach the bell of a user who signs in to the Parish Portal.
UPDATE dbo.Parish SET PastorId = (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.admin)') WHERE Id = @ParishId;
-- The reader role: Read Only on New Registrations (3). The parishioner role 10: Read Only on Baptism (9) and Bereavement And Funerals (15).
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @ReaderRoleId, 3, 2), (@ParishId, 10, 9, 2), (@ParishId, 10, 15, 2);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId) VALUES
 (@ParishId, N'$tag-F1', N'Zed$tag', N'5551110000', N'$tag.f1$domain', N'1 Family Road', N'Testville', N'12345', 1),
 (@ParishId, N'$tag-F3', N'Xan$tag', N'5553330000', N'$tag.f3$domain', N'3 Family Road', N'Testville', N'12345', 1);
DECLARE @Family1 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F1'), @Family3 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F3');
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, HasPortalAccess) VALUES
 (@ParishId, @Family1, (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.member)'), N'$tag-M1', N'Zoe', N'Zed$tag', '1980-01-01', 1, 1, 1, N'5551110001', 1, 1),
 (@ParishId, @Family1, NULL, N'$tag-M3', N'Zack', N'Zed$tag', '2019-03-02', 0, 1, 1, N'5551110003', 1, 0),
 (@ParishId, @Family3, NULL, N'$tag-M4', N'Xena', N'Xan$tag', '2018-02-03', 1, 1, 1, N'5553330001', 1, 0);
-- Zoe is the head of her family: since scripts 849 and 850 (phase 16 step B, F4) only the head asks about another family member's entry.
UPDATE Parish.Family SET HeadMemberId = (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1') WHERE Id = @Family1;
SELECT CAST(@ParishId AS varchar(12)) + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M3') AS varchar(12)) + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M4') AS varchar(12));
"@
    $ids = (Get-Scalar $setup).Split('|')
    $parishId = [int]$ids[0]; $zackMember = [int]$ids[1]; $xenaMember = [int]$ids[2]

    $tokens = @{}
    $signIns = @()
    foreach ($who in @('admin', 'admin2', 'reader', 'member'))
    {
        $password = switch ($who) { 'reader' { $passReader } 'member' { $passMember } default { $passAdmin } }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }

    $bz = Invoke-Api $BaseUrl 'POST' 'Baptism' 'SaveBaptism' (New-Baptism @{ memberId = $zackMember; firstName = 'Zack'; lastName = "Zed$tag"; dateOfBirth = '2019-03-02' }) $tokens.admin
    $bx = Invoke-Api $BaseUrl 'POST' 'Baptism' 'SaveBaptism' (New-Baptism @{ memberId = $xenaMember; firstName = 'Xena'; lastName = "Xan$tag"; gender = 1; dateOfBirth = '2018-02-03'; baptismDate = '2018-04-01' }) $tokens.admin
    $zackBaptism = [int]$bz.Data; $xenaBaptism = [int]$bx.Data
    $zackCode = Get-Scalar "SELECT Code FROM Parish.Baptism WHERE Id = $zackBaptism;"
    Add-Case 'E6A-01' 'Setup: the two administrators, the reader and the parishioner (role 10) sign in; the baptisms of Zack and Xena are saved' '200 x4; 201, 201' "$($signIns -join ', '); $($bz.Status), $($bx.Status)" (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0 -and $bz.Status -eq 201 -and $bx.Status -eq 201)
    #endregion

    #region Access and validation
    $n0 = Invoke-Api $BaseUrl 'GET' 'Notification' 'GetNotificationSummary' $null ''
    $r0 = Invoke-Api $BaseUrl 'POST' 'SacramentRequest' 'RequestBaptismEntry' @{ entryId = $zackBaptism; requestFor = 2; reason = 'School.' } ''
    $re = Invoke-Api $BaseUrl 'POST' 'SacramentRequest' 'RequestEucharistEntry' @{ entryId = 1; requestFor = 2; reason = 'School.' } $tokens.member
    $rr = Invoke-Api $BaseUrl 'POST' 'SacramentRequest' 'RequestBaptismEntry' @{ entryId = $zackBaptism; requestFor = 2; reason = 'School.' } $tokens.reader
    $rv = Invoke-Api $BaseUrl 'POST' 'SacramentRequest' 'RequestBaptismEntry' @{ entryId = $zackBaptism; requestFor = 3; reason = '' } $tokens.member
    Add-Case 'E6A-02' 'No token on the bell and on a request; the parishioner asks about the eucharist register (no right); the reader (no right on Baptism) asks; an invalid body (request for 3, no reason)' '401, 401; 403; 403; 400 with both messages' "$($n0.Status), $($r0.Status); $($re.Status); $($rr.Status); $($rv.Status)" ($n0.Status -eq 401 -and $r0.Status -eq 401 -and $re.Status -eq 403 -and $rr.Status -eq 403 -and $rv.Status -eq 400 -and $rv.Raw -like '*Request For Must Be Correction.*' -and $rv.Raw -like '*Request Reason Is Required.*')
    $rc = Invoke-Api $BaseUrl 'POST' 'SacramentRequest' 'RequestBaptismEntry' @{ entryId = $zackBaptism; requestFor = 1; reason = 'For the school admission.' } $tokens.member
    Add-Case 'E6A-02b' 'A request for a certificate is refused: certificates are asked through My Family > Certificate Requests since phase 16 step C (F8)' '400 Certificates Are Requested Through My Family > Certificate Requests.' "$($rc.Status)" ($rc.Status -eq 400 -and $rc.Raw -like '*Certificates Are Requested Through My Family > Certificate Requests.*')
    #endregion

    #region Requests
    $q1 = Invoke-Api $BaseUrl 'POST' 'SacramentRequest' 'RequestBaptismEntry' @{ entryId = $zackBaptism; requestFor = 2; reason = 'For the school admission.' } $tokens.member
    $q1Id = [int]$q1.Data
    $q2 = Invoke-Api $BaseUrl 'POST' 'SacramentRequest' 'RequestBaptismEntry' @{ entryId = $zackBaptism; requestFor = 2; reason = 'The name is misspelt.' } $tokens.member
    $q3 = Invoke-Api $BaseUrl 'POST' 'SacramentRequest' 'RequestBaptismEntry' @{ entryId = $xenaBaptism; requestFor = 2; reason = 'For a visa.' } $tokens.member
    $q4 = Invoke-Api $BaseUrl 'POST' 'SacramentRequest' 'RequestFuneralEntry' @{ entryId = 2147483000; requestFor = 2; reason = 'For the records.' } $tokens.member
    $q5 = Invoke-Api $BaseUrl 'POST' 'SacramentRequest' 'RequestBaptismEntry' @{ entryId = $zackBaptism; requestFor = 2; reason = 'Again.' } $tokens.admin2
    Add-Case 'E6A-03' 'RequestBaptismEntry by the parishioner: the baptism of Zack (own family); again while open; the baptism of Xena (another family); a funeral that does not exist; the administrator of parish two asks about the entry of parish one' '201 Request Sent Successfully.; 409 A Request For This Entry Is Already Open.; 404; 404; 404' "$($q1.Status) $($q1.Message); $($q2.Status) $($q2.Message); $($q3.Status); $($q4.Status); $($q5.Status)" ($q1.Status -eq 201 -and $q1.Message -eq 'Request Sent Successfully.' -and $q1Id -gt 0 -and $q2.Status -eq 409 -and $q2.Message -eq 'A Request For This Entry Is Already Open.' -and $q3.Status -eq 404 -and $q4.Status -eq 404 -and $q5.Status -eq 404)

    $b1 = Invoke-Api $BaseUrl 'GET' 'Notification' 'GetNotificationSummary' $null $tokens.admin
    $l1 = Invoke-Api $BaseUrl 'GET' 'Notification' 'GetNotifications' $null $tokens.admin '?pageNumber=1&pageSize=10'
    $b2 = Invoke-Api $BaseUrl 'GET' 'Notification' 'GetNotificationSummary' $null $tokens.admin2
    $b3 = Invoke-Api $BaseUrl 'GET' 'Notification' 'GetNotificationSummary' $null $tokens.member
    $latest = @($b1.Data.latest)[0]
    $expectedTitle = "Request For A Correction Of Baptism $zackCode"
    Add-Case 'E6A-04' 'The pastor (administrator of parish one) is told: the bell (count, title, text, link, sender); the list; nobody else is told' "1, $expectedTitle, For the school admission., /registrations, Zoe Zed$tag; 1; 0, 0" "$($b1.Data.unreadCount), $($latest.title), $($latest.content), $($latest.linkPath), $($latest.fromName); $($l1.Data.totalCount); $($b2.Data.unreadCount), $($b3.Data.unreadCount)" ($b1.Status -eq 200 -and $b1.Data.unreadCount -eq 1 -and $latest.title -eq $expectedTitle -and $latest.content -eq 'For the school admission.' -and $latest.linkPath -eq '/registrations' -and $latest.fromName -eq "Zoe Zed$tag" -and $l1.Data.totalCount -eq 1 -and $b2.Data.unreadCount -eq 0 -and $b3.Data.unreadCount -eq 0)
    #endregion

    #region The list of requests
    $g1 = Invoke-Api $BaseUrl 'GET' 'SacramentRequest' 'GetSacramentRequests' $null $tokens.reader '?pageNumber=1&pageSize=10'
    $row = @($g1.Data.items)[0]
    $g2 = Invoke-Api $BaseUrl 'GET' 'SacramentRequest' 'GetSacramentRequests' $null $tokens.admin '?status=2'
    $g3 = Invoke-Api $BaseUrl 'GET' 'SacramentRequest' 'GetSacramentRequests' $null $tokens.admin "?search=Zed$tag&kind=1&status=1"
    $g4 = Invoke-Api $BaseUrl 'GET' 'SacramentRequest' 'GetSacramentRequests' $null $tokens.admin '?kind=6'
    $g5 = Invoke-Api $BaseUrl 'GET' 'SacramentRequest' 'GetSacramentRequests' $null $tokens.member
    $g6 = Invoke-Api $BaseUrl 'GET' 'SacramentRequest' 'GetSacramentRequests' $null $tokens.admin2
    Add-Case 'E6A-05' 'GetSacramentRequests: the reader (Read Only on New Registrations) sees the request (register, code, person, what, reason, status, requester); approved only; search by the requester name with the filters; a register 6; the parishioner; parish two' "1: 1 $zackCode Zack Zed$tag 1 For the school admission. 1 Zoe Zed$tag; 0; 1; 400; 403; 0" "$($g1.Data.totalCount): $($row.kind) $($row.entryCode) $($row.personName) $($row.requestFor) $($row.reason) $($row.status) $($row.requestedByName); $($g2.Data.totalCount); $($g3.Data.totalCount); $($g4.Status); $($g5.Status); $($g6.Data.totalCount)" ($g1.Status -eq 200 -and $g1.Data.totalCount -eq 1 -and $row.kind -eq 1 -and $row.entryCode -eq $zackCode -and $row.personName -eq "Zack Zed$tag" -and $row.requestFor -eq 2 -and $row.reason -eq 'For the school admission.' -and $row.status -eq 1 -and $row.requestedByName -eq "Zoe Zed$tag" -and $g2.Data.totalCount -eq 0 -and $g3.Data.totalCount -eq 1 -and $g4.Status -eq 400 -and $g4.Raw -like '*The Register Is Not Valid.*' -and $g5.Status -eq 403 -and $g6.Data.totalCount -eq 0)
    #endregion

    #region Decisions
    $d1 = Invoke-Api $BaseUrl 'PUT' 'SacramentRequest' 'ApproveSacramentRequest' @{ id = $q1Id } $tokens.reader
    $d2 = Invoke-Api $BaseUrl 'PUT' 'SacramentRequest' 'ApproveSacramentRequest' @{ id = $q1Id } $tokens.admin2
    $d3 = Invoke-Api $BaseUrl 'PUT' 'SacramentRequest' 'RejectSacramentRequest' @{ id = $q1Id; note = '' } $tokens.admin
    $d4 = Invoke-Api $BaseUrl 'PUT' 'SacramentRequest' 'ApproveSacramentRequest' @{ id = $q1Id; note = 'Collect it after Sunday Mass.' } $tokens.admin
    $d5 = Invoke-Api $BaseUrl 'PUT' 'SacramentRequest' 'ApproveSacramentRequest' @{ id = $q1Id } $tokens.admin
    $d6 = Invoke-Api $BaseUrl 'PUT' 'SacramentRequest' 'RejectSacramentRequest' @{ id = $q1Id; note = 'Too late.' } $tokens.admin
    $g7 = Invoke-Api $BaseUrl 'GET' 'SacramentRequest' 'GetSacramentRequests' $null $tokens.admin '?status=2'
    $decided = @($g7.Data.items)[0]
    Add-Case 'E6A-06' 'Approve and reject: the reader (Read Only); parish two; a rejection without a reason; the approval with a note; approve again; reject after the approval; the approved list (decider, note)' "403; 404; 400 A Reason For The Rejection Is Required.; 200 Request Approved Successfully.; 409 This Request Was Already Approved Or Rejected.; 409; 1 Paul Pastor$tag Collect it after Sunday Mass." "$($d1.Status); $($d2.Status); $($d3.Status); $($d4.Status) $($d4.Message); $($d5.Status) $($d5.Message); $($d6.Status); $($g7.Data.totalCount) $($decided.decidedByName) $($decided.decisionNote)" ($d1.Status -eq 403 -and $d2.Status -eq 404 -and $d3.Status -eq 400 -and $d3.Raw -like '*A Reason For The Rejection Is Required.*' -and $d4.Status -eq 200 -and $d4.Message -eq 'Request Approved Successfully.' -and $d5.Status -eq 409 -and $d5.Message -eq 'This Request Was Already Approved Or Rejected.' -and $d6.Status -eq 409 -and $g7.Data.totalCount -eq 1 -and $decided.decidedByName -eq "Paul Pastor$tag" -and $decided.decisionNote -eq 'Collect it after Sunday Mass.')
    #endregion

    #region The requester's notifications
    $m1 = Invoke-Api $BaseUrl 'GET' 'Notification' 'GetNotificationSummary' $null $tokens.member
    $mine = @($m1.Data.latest)[0]
    $k1 = Invoke-Api $BaseUrl 'PUT' 'Notification' 'MarkNotificationRead' @{ id = $mine.id } $tokens.admin2
    $k2 = Invoke-Api $BaseUrl 'DELETE' 'Notification' 'DeleteNotification' $null $tokens.admin "?id=$($mine.id)"
    $k3 = Invoke-Api $BaseUrl 'PUT' 'Notification' 'MarkNotificationRead' @{ id = $mine.id } $tokens.member
    $k4 = Invoke-Api $BaseUrl 'PUT' 'Notification' 'MarkNotificationRead' @{ id = $mine.id } $tokens.member
    $k5 = Invoke-Api $BaseUrl 'PUT' 'Notification' 'MarkNotificationRead' @{ id = 0 } $tokens.member
    $m2 = Invoke-Api $BaseUrl 'GET' 'Notification' 'GetNotificationSummary' $null $tokens.member
    $m3 = Invoke-Api $BaseUrl 'GET' 'Notification' 'GetNotifications' $null $tokens.member '?unreadOnly=false'
    $k6 = Invoke-Api $BaseUrl 'DELETE' 'Notification' 'DeleteNotification' $null $tokens.member "?id=$($mine.id)"
    $k7 = Invoke-Api $BaseUrl 'DELETE' 'Notification' 'DeleteNotification' $null $tokens.member "?id=$($mine.id)"
    $m4 = Invoke-Api $BaseUrl 'GET' 'Notification' 'GetNotifications' $null $tokens.member
    $read = @($m3.Data.items)[0]
    Add-Case 'E6A-07' 'The parishioner is told the decision (title, note); another parish marks it read and another user deletes it; the parishioner marks it read, again, an id 0; the bell and the list after; deletes it twice; the list' '1 Your Correction Request For Baptism Was Approved / Collect it after Sunday Mass.; 404; 404; 200 Updated successfully.; 404; 400; 0, 1 read; 200 Deleted successfully.; 404; 0' "$($m1.Data.unreadCount) $($mine.title) / $($mine.content); $($k1.Status); $($k2.Status); $($k3.Status) $($k3.Message); $($k4.Status); $($k5.Status); $($m2.Data.unreadCount), $($m3.Data.totalCount) $(if ($read.readAt) { 'read' } else { 'unread' }); $($k6.Status) $($k6.Message); $($k7.Status); $($m4.Data.totalCount)" ($m1.Data.unreadCount -eq 1 -and $mine.title -eq 'Your Correction Request For Baptism Was Approved' -and $mine.content -eq 'Collect it after Sunday Mass.' -and $k1.Status -eq 404 -and $k2.Status -eq 404 -and $k3.Status -eq 200 -and $k3.Message -eq 'Updated successfully.' -and $k4.Status -eq 404 -and $k5.Status -eq 400 -and $k5.Raw -like '*The Selected Notification Is Not Valid.*' -and $m2.Data.unreadCount -eq 0 -and $m3.Data.totalCount -eq 1 -and $read.readAt -and $k6.Status -eq 200 -and $k6.Message -eq 'Deleted successfully.' -and $k7.Status -eq 404 -and $m4.Data.totalCount -eq 0)
    #endregion

    #region A second request, the rejection and mark all read
    $s1 = Invoke-Api $BaseUrl 'POST' 'SacramentRequest' 'RequestBaptismEntry' @{ entryId = $zackBaptism; requestFor = 2; reason = 'The name is misspelt.' } $tokens.member
    $s2 = Invoke-Api $BaseUrl 'PUT' 'SacramentRequest' 'RejectSacramentRequest' @{ id = [int]$s1.Data; note = 'The entry matches the register book.' } $tokens.admin
    $m5 = Invoke-Api $BaseUrl 'GET' 'Notification' 'GetNotificationSummary' $null $tokens.member
    $a1 = Invoke-Api $BaseUrl 'GET' 'Notification' 'GetNotificationSummary' $null $tokens.admin
    $a2 = Invoke-Api $BaseUrl 'PUT' 'Notification' 'MarkAllNotificationsRead' $null $tokens.admin
    $a3 = Invoke-Api $BaseUrl 'GET' 'Notification' 'GetNotificationSummary' $null $tokens.admin
    $a4 = Invoke-Api $BaseUrl 'GET' 'Notification' 'GetNotifications' $null $tokens.admin '?unreadOnly=true'
    $a5 = Invoke-Api $BaseUrl 'GET' 'Notification' 'GetNotifications' $null $tokens.admin
    $a6 = Invoke-Api $BaseUrl 'PUT' 'Notification' 'MarkAllNotificationsRead' $null $tokens.admin
    Add-Case 'E6A-08' 'After the decision the parishioner asks for a correction; the pastor rejects it with a reason; the parishioner is told; the pastor has two unread, marks all read, the bell, the unread list, the whole list, mark all again' '201; 200 Request Rejected Successfully.; Your Correction Request For Baptism Was Rejected / The entry matches the register book.; 2; 200 2; 0; 0; 2; 200 0' "$($s1.Status); $($s2.Status) $($s2.Message); $(@($m5.Data.latest)[0].title) / $(@($m5.Data.latest)[0].content); $($a1.Data.unreadCount); $($a2.Status) $($a2.Data); $($a3.Data.unreadCount); $($a4.Data.totalCount); $($a5.Data.totalCount); $($a6.Status) $($a6.Data)" ($s1.Status -eq 201 -and $s2.Status -eq 200 -and $s2.Message -eq 'Request Rejected Successfully.' -and @($m5.Data.latest)[0].title -eq 'Your Correction Request For Baptism Was Rejected' -and @($m5.Data.latest)[0].content -eq 'The entry matches the register book.' -and $a1.Data.unreadCount -eq 2 -and $a2.Status -eq 200 -and $a2.Data -eq 2 -and $a3.Data.unreadCount -eq 0 -and $a4.Data.totalCount -eq 0 -and $a5.Data.totalCount -eq 2 -and $a6.Status -eq 200 -and $a6.Data -eq 0)
    #endregion

    #region My Requests (P60)
    $c1 = Invoke-Api $BaseUrl 'POST' 'SacramentRequest' 'RequestBaptismEntry' @{ entryId = $zackBaptism; requestFor = 2; reason = 'The minister name is wrong.' } $tokens.member
    $c2 = Invoke-Api $BaseUrl 'PUT' 'SacramentRequest' 'ApproveSacramentRequest' @{ id = [int]$c1.Data; note = 'Corrected in the register.' } $tokens.admin
    $fix = New-Baptism @{ memberId = $zackMember; firstName = 'Zack'; lastName = "Zed$tag"; dateOfBirth = '2019-03-02'; ministerName = 'Fr. Corrected' }
    $fix['id'] = $zackBaptism
    $c3 = Invoke-Api $BaseUrl 'PUT' 'Baptism' 'UpdateBaptism' $fix $tokens.admin
    $y0 = Invoke-Api $BaseUrl 'GET' 'MySacramentRequest' 'GetMySacramentRequests' $null ''
    $y1 = Invoke-Api $BaseUrl 'GET' 'MySacramentRequest' 'GetMySacramentRequests' $null $tokens.member '?pageNumber=1&pageSize=10'
    $y2 = Invoke-Api $BaseUrl 'GET' 'MySacramentRequest' 'GetMySacramentRequests' $null $tokens.member '?status=2'
    $y3 = Invoke-Api $BaseUrl 'GET' 'MySacramentRequest' 'GetMySacramentRequests' $null $tokens.member '?kind=6'
    $y4 = Invoke-Api $BaseUrl 'GET' 'MySacramentRequest' 'GetMySacramentRequests' $null $tokens.admin
    $y5 = Invoke-Api $BaseUrl 'GET' 'Notification' 'GetNotificationSummary' $null $tokens.member
    $newest = @($y1.Data.items)[0]
    $rejected = @($y1.Data.items) | Where-Object { $_.status -eq 3 } | Select-Object -First 1
    Add-Case 'E6A-09' 'My Requests (P60): the parishioner asks for a correction, the pastor approves it and corrects the minister; no token; the parishioner''s list (newest: approved, the corrected minister, EntryChanged; the rejected one without entry values); approved only; a register 6; the pastor''s own list; the decision notification links to /my-requests' "201; 200; 200; 401; 3: 2 Fr. Corrected True Corrected in the register., rejected entry none; 2; 400; 0; /my-requests" "$($c1.Status); $($c2.Status); $($c3.Status); $($y0.Status); $($y1.Data.totalCount): $($newest.status) $($newest.entryMinister) $($newest.entryChanged) $($newest.decisionNote), rejected entry $(if ($null -eq $rejected.entryMinister -and $null -eq $rejected.entryDate) { 'none' } else { $rejected.entryMinister }); $($y2.Data.totalCount); $($y3.Status); $($y4.Data.totalCount); $(@($y5.Data.latest)[0].linkPath)" ($c1.Status -eq 201 -and $c2.Status -eq 200 -and $c3.Status -eq 200 -and $y0.Status -eq 401 -and $y1.Status -eq 200 -and $y1.Data.totalCount -eq 3 -and $newest.status -eq 2 -and $newest.entryMinister -eq 'Fr. Corrected' -and $newest.entryChanged -eq $true -and $newest.decisionNote -eq 'Corrected in the register.' -and $null -ne $rejected -and $null -eq $rejected.entryMinister -and $null -eq $rejected.entryDate -and $y2.Data.totalCount -eq 2 -and $y3.Status -eq 400 -and $y4.Status -eq 200 -and $y4.Data.totalCount -eq 0 -and @($y5.Data.latest)[0].linkPath -eq '/my-requests')
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DELETE n FROM Parish.Notification AS n INNER JOIN dbo.Parish AS p ON p.Id = n.ParishId WHERE p.DioceseId = @DioceseId;
DELETE r FROM Parish.SacramentRequest AS r INNER JOIN dbo.Parish AS p ON p.Id = r.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.Baptism AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE c FROM Parish.CodeCounter AS c INNER JOIN dbo.Parish AS p ON p.Id = c.ParishId WHERE p.DioceseId = @DioceseId;
DELETE s FROM Parish.ParishSetting AS s INNER JOIN dbo.Parish AS p ON p.Id = s.ParishId WHERE p.DioceseId = @DioceseId;
DELETE ms FROM Parish.MemberSacrament AS ms INNER JOIN Parish.Member AS m ON m.Id = ms.MemberId INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId WHERE p.DioceseId = @DioceseId;
UPDATE f SET f.HeadMemberId = NULL FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE m FROM Parish.Member AS m INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId WHERE p.DioceseId = @DioceseId;
DELETE f FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @DioceseId;
UPDATE dbo.Parish SET PastorId = NULL WHERE DioceseId = @DioceseId;
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.Baptism WHERE LastName LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.Member WHERE Code LIKE N'$tag%') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'E6A-99' 'Cleanup: the test diocese, parishes, counters, role, rights, families, members, baptisms, requests, notifications and accounts are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
