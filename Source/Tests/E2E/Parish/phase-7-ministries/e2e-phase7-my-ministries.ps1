# End-to-end checks of Parish phase 7 step E (the Groups page: the signed-in user's ministries, read only, feature 102) against a running Parish API and the
# development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase7-my-ministries.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with two parishes, two parishioner accounts (Anna, a member of a council and an inactive member of an association; Ben,
# a member of no ministry) with Read Only on Groups (102) for role 10 in the test parish, two administrators (e-mails ending @e2e.catholicconnect.local, random
# passwords generated here), activities and a meeting of the council, and one PDF attachment uploaded by the administrator. The finally block removes the
# attachment through the API (so its file is deleted) and then every row it created. No existing row is changed.
param([string]$BaseUrl = 'http://localhost:5084')

$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$project = Join-Path $repo 'Source\Backend\src\Services\Parish\CatholicConnect.Parish.API'
Add-Type -AssemblyName System.Net.Http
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

#region File calls
function Invoke-Upload([string]$base, [string]$controller, [int]$meetingId, [byte[]]$bytes, [string]$fileName, [string]$token)
{
    $client = New-Object System.Net.Http.HttpClient
    try
    {
        if ($token) { $client.DefaultRequestHeaders.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
        $content = New-Object System.Net.Http.MultipartFormDataContent
        $content.Add((New-Object System.Net.Http.StringContent([string]$meetingId)), 'MeetingId')
        $file = New-Object System.Net.Http.ByteArrayContent(, $bytes)
        $file.Headers.ContentType = [System.Net.Http.Headers.MediaTypeHeaderValue]::Parse('application/pdf')
        $content.Add($file, 'File', $fileName)
        $response = $client.PostAsync("$base/api/v1/$controller/SaveMeetingAttachment", $content).Result
        return ConvertTo-Answer ([int]$response.StatusCode) ($response.Content.ReadAsStringAsync().Result)
    }
    finally { $client.Dispose() }
}

function Invoke-Download([string]$base, [string]$controller, [int]$meetingId, [int]$id, [string]$token)
{
    $client = New-Object System.Net.Http.HttpClient
    try
    {
        if ($token) { $client.DefaultRequestHeaders.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
        $response = $client.GetAsync("$base/api/v1/$controller/GetMeetingAttachment?meetingId=$meetingId&id=$id").Result
        $type = if ($response.Content.Headers.ContentType) { $response.Content.Headers.ContentType.MediaType } else { '' }
        return [pscustomobject]@{ Status = [int]$response.StatusCode; Type = $type; Bytes = $response.Content.ReadAsByteArrayAsync().Result }
    }
    finally { $client.Dispose() }
}

function New-Pdf([int]$size)
{
    $bytes = New-Object byte[] $size
    $head = [Text.Encoding]::ASCII.GetBytes("%PDF-1.4`n% e2e`n")
    [Array]::Copy($head, $bytes, $head.Length)
    for ($k = $head.Length; $k -lt $size; $k++) { $bytes[$k] = 32 }
    return , $bytes
}
function Invoke-MyDownload([string]$base, [int]$ministryId, [int]$meetingId, [int]$id, [string]$token)
{
    $client = New-Object System.Net.Http.HttpClient
    try
    {
        if ($token) { $client.DefaultRequestHeaders.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
        $response = $client.GetAsync("$base/api/v1/MyMinistry/GetMyMinistryAttachment?ministryId=$ministryId&meetingId=$meetingId&id=$id").Result
        $type = if ($response.Content.Headers.ContentType) { $response.Content.Headers.ContentType.MediaType } else { '' }
        return [pscustomobject]@{ Status = [int]$response.StatusCode; Type = $type; Bytes = $response.Content.ReadAsByteArrayAsync().Result }
    }
    finally { $client.Dispose() }
}
#endregion
$tag = "e7e$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passMember = New-Password
$mail = @{ admin = "$tag.admin$domain"; admin2 = "$tag.admin2$domain"; anna = "$tag.anna$domain"; ben = "$tag.ben$domain" }
$tokens = @{}

try
{
    #region Setup
    $setup = @"
DECLARE @StateId int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id);
DECLARE @pa varbinary(512), @pm varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pa OUTPUT;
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
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId,  N'$($mail.admin)',  @pa, N'E2E', N'Admin', 1, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)', @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.anna)',   @pm, N'Anna', N'Grp$tag', 10, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.ben)',    @pm, N'Ben', N'Grp$tag', 10, 1, 0, 0, 1);
DECLARE @AnnaUser int = (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.anna)'), @BenUser int = (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.ben)');
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, 10, 102, 2);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, StateId, ZipCode, CountryId) VALUES
 (@ParishId, N'$tag-F1', N'Grp$tag', N'5551110000', N'$tag.f1$domain', N'1 Family Road', N'Testville', @StateId, N'12345', 1);
DECLARE @FamilyId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, HasPortalAccess) VALUES
 (@ParishId, @FamilyId, @AnnaUser, N'$tag-M1', N'Anna', N'Grp$tag', '1980-01-01', 1, 1, 1, N'5551110001', 1, 1),
 (@ParishId, @FamilyId, @BenUser, N'$tag-M2', N'Ben', N'Grp$tag', '1982-01-01', 0, 1, 2, N'5551110002', 1, 1);
DECLARE @Anna int = (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1');
UPDATE Parish.Family SET HeadMemberId = @Anna WHERE Id = @FamilyId;
INSERT INTO Parish.MinistryKey (Kind) VALUES (2);
DECLARE @Council int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.Council (Id, ParishId, Name, EstablishedOn, Description) VALUES (@Council, @ParishId, N'Council $tag', '2010-01-01', N'Our council');
INSERT INTO Parish.MinistryKey (Kind) VALUES (1);
DECLARE @Association int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.Association (Id, ParishId, Name, EstablishedOn) VALUES (@Association, @ParishId, N'Association $tag', '2010-01-01');
INSERT INTO Parish.MinistryMemberKey (Kind) VALUES (2);
DECLARE @AnnaRow int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.CouncilMember (Id, CouncilId, PersonType, MemberId, ManagementRoleId, DateFrom, Status) VALUES (@AnnaRow, @Council, 10, @Anna, 1, '2011-01-01', 1);
INSERT INTO Parish.MinistryMemberKey (Kind) VALUES (1); INSERT INTO Parish.AssociationMember (Id, AssociationId, PersonType, MemberId, ManagementRoleId, DateFrom, Status) VALUES (SCOPE_IDENTITY(), @Association, 10, @Anna, 1, '2011-01-01', 2);
INSERT INTO Parish.Activity (ParishId, ParentKind, ParentId, Title, StartsAt, SponsoredBy, Expenses) VALUES
 (@ParishId, 2, @Council, N'Retreat $tag', '2024-09-01 09:00:00', N'Parish', 125.50), (@ParishId, 2, @Council, N'Picnic $tag', '2024-10-01 09:00:00', NULL, NULL);
INSERT INTO Parish.ActivityOrganizer (ActivityId, MinistryMemberId) SELECT Id, @AnnaRow FROM Parish.Activity WHERE ParentKind = 2 AND ParentId = @Council AND Title = N'Retreat $tag';
INSERT INTO Parish.Meeting (MinistryId, Name, Attendees, StartsAt, EndsAt, Agenda) VALUES (@Council, N'September $tag', 12, '2024-09-01 18:00:00', '2024-09-01 20:00:00', N'Plans');
DECLARE @Meeting int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.MeetingActionItem (MeetingId, RowNo, Item, ResponsibleMinistryMemberId, Deadline) VALUES (@Meeting, 1, N'Book the hall', @AnnaRow, '2024-09-10');
SELECT CONCAT(@Council, '|', @Association, '|', @Meeting);
"@
    $ids = (Get-Scalar $setup).Split('|')
    $council = [int]$ids[0]; $association = [int]$ids[1]; $meeting = [int]$ids[2]

    $signIns = @()
    foreach ($who in @('admin', 'admin2', 'anna', 'ben'))
    {
        $password = if ($who -like 'admin*') { $passAdmin } else { $passMember }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    $upload = Invoke-Upload $BaseUrl 'CouncilMeeting' $meeting (New-Pdf 1024) 'minutes.pdf' $tokens.admin
    $attachment = [int]$upload.Data
    Add-Case 'E7E-01' 'Setup: the two administrators and the two parishioners sign in; the administrator attaches a PDF to the council meeting' '200 x4; 201' "$($signIns -join ', '); $($upload.Status)" (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0 -and $upload.Status -eq 201)
    #endregion

    #region E7E-02 rights
    $r0 = Invoke-Api $BaseUrl 'GET' 'MyMinistry' 'GetMyMinistries' $null ''
    $r1 = Invoke-Api $BaseUrl 'GET' 'MyMinistry' 'GetMyMinistries' $null $tokens.anna
    $r2 = Invoke-Api $BaseUrl 'GET' 'CouncilMeeting' 'GetMeetings' $null $tokens.anna "?ministryId=$council"
    $r3 = Invoke-Api $BaseUrl 'GET' 'MyMinistry' 'GetMyMinistries' $null $tokens.admin2
    Add-Case 'E7E-02' 'Rights: no token; Anna (Groups Read Only); Anna on the council meetings (no Council right); the administrator of parish two (Groups by default)' '401; 200; 403; 200' "$($r0.Status); $($r1.Status); $($r2.Status); $($r3.Status)" ($r0.Status -eq 401 -and $r1.Status -eq 200 -and $r2.Status -eq 403 -and $r3.Status -eq 200)
    #endregion

    #region E7E-03 cards
    $c1 = @($r1.Data)
    $c2 = Invoke-Api $BaseUrl 'GET' 'MyMinistry' 'GetMyMinistries' $null $tokens.ben
    $c3 = Invoke-Api $BaseUrl 'GET' 'MyMinistry' 'GetMyMinistries' $null $tokens.admin
    $card = $c1[0]
    Add-Case 'E7E-03' 'Cards: Anna (the council; the association row is inactive); Ben (no ministry); the administrator (not a member)' "1 card: Council $tag, kind 2, Director, 1 member, 2 activities, 1 meeting; 0; 0" "$($c1.Count) card: $($card.name), kind $($card.kind), $($card.myRoles), $($card.memberCount) member, $($card.activityCount) activities, $($card.meetingCount) meeting; $(@($c2.Data).Count); $(@($c3.Data).Count)" ($c1.Count -eq 1 -and $card.name -eq "Council $tag" -and $card.kind -eq 2 -and $card.myRoles -eq 'Director' -and $card.memberCount -eq 1 -and $card.activityCount -eq 2 -and $card.meetingCount -eq 1 -and @($c2.Data).Count -eq 0 -and @($c3.Data).Count -eq 0)
    #endregion

    #region E7E-04 detail
    $d1 = Invoke-Api $BaseUrl 'GET' 'MyMinistry' 'GetMyMinistry' $null $tokens.anna "?id=$council"
    $d2 = Invoke-Api $BaseUrl 'GET' 'MyMinistry' 'GetMyMinistry' $null $tokens.anna "?id=$association"
    $d3 = Invoke-Api $BaseUrl 'GET' 'MyMinistry' 'GetMyMinistry' $null $tokens.ben "?id=$council"
    $d4 = Invoke-Api $BaseUrl 'GET' 'MyMinistry' 'GetMyMinistry' $null $tokens.admin "?id=$council"
    Add-Case 'E7E-04' 'GetMyMinistry: Anna the council; Anna the association (inactive row); Ben the council; the administrator the council (not a member)' "200 Our council, 1 member Grp$tag, Anna; 404; 404; 404" "$($d1.Status) $($d1.Data.description), $(@($d1.Data.members).Count) member $(@($d1.Data.members)[0].name); $($d2.Status); $($d3.Status); $($d4.Status)" ($d1.Status -eq 200 -and $d1.Data.description -eq 'Our council' -and @($d1.Data.members).Count -eq 1 -and @($d1.Data.members)[0].name -eq "Grp$tag, Anna" -and $d2.Status -eq 404 -and $d3.Status -eq 404 -and $d4.Status -eq 404)
    #endregion

    #region E7E-05 pages
    $p1 = Invoke-Api $BaseUrl 'GET' 'MyMinistry' 'GetMyMinistryActivities' $null $tokens.anna "?id=$council"
    $p2 = Invoke-Api $BaseUrl 'GET' 'MyMinistry' 'GetMyMinistryActivities' $null $tokens.ben "?id=$council"
    $p3 = Invoke-Api $BaseUrl 'GET' 'MyMinistry' 'GetMyMinistryMeetings' $null $tokens.anna "?id=$council&search=Sept"
    $p4 = Invoke-Api $BaseUrl 'GET' 'MyMinistry' 'GetMyMinistryMeetings' $null $tokens.anna '?id=0'
    $first = @($p1.Data.items)[0]; $second = @($p1.Data.items)[1]
    Add-Case 'E7E-05' 'Pages: Anna the council activities (latest first); Ben the same; Anna the meetings searched by a prefix; an id of 0' "2 rows, Picnic $tag first, Retreat headed by Grp$tag, Anna, 125.5; 0 rows; 1 row with 12 attendees; 400 The Selected Group Is Not Valid." "$($p1.Data.totalCount) rows, $($first.title) first, $($second.title) headed by $($second.headedBy), $($second.expenses); $($p2.Data.totalCount) rows; $($p3.Data.totalCount) row with $(@($p3.Data.items)[0].attendees) attendees; $($p4.Status)" ($p1.Data.totalCount -eq 2 -and $first.title -eq "Picnic $tag" -and $second.headedBy -eq "Grp$tag, Anna" -and $second.expenses -eq 125.5 -and $p2.Data.totalCount -eq 0 -and $p3.Data.totalCount -eq 1 -and @($p3.Data.items)[0].attendees -eq 12 -and $p4.Status -eq 400 -and $p4.Raw -like '*The Selected Group Is Not Valid.*')
    #endregion

    #region E7E-06 meeting
    $m1 = Invoke-Api $BaseUrl 'GET' 'MyMinistry' 'GetMyMinistryMeeting' $null $tokens.anna "?ministryId=$council&id=$meeting"
    $m2 = Invoke-Api $BaseUrl 'GET' 'MyMinistry' 'GetMyMinistryMeeting' $null $tokens.ben "?ministryId=$council&id=$meeting"
    $m3 = Invoke-Api $BaseUrl 'GET' 'MyMinistry' 'GetMyMinistryMeeting' $null $tokens.anna "?ministryId=$association&id=$meeting"
    Add-Case 'E7E-06' 'GetMyMinistryMeeting: Anna; Ben; Anna through the association' "200 September $tag, 1 item by Grp$tag, Anna, 1 file; 404; 404" "$($m1.Status) $($m1.Data.name), $(@($m1.Data.actionItems).Count) item by $(@($m1.Data.actionItems)[0].responsibleName), $(@($m1.Data.attachments).Count) file; $($m2.Status); $($m3.Status)" ($m1.Status -eq 200 -and $m1.Data.name -eq "September $tag" -and @($m1.Data.actionItems).Count -eq 1 -and @($m1.Data.actionItems)[0].responsibleName -eq "Grp$tag, Anna" -and @($m1.Data.attachments).Count -eq 1 -and $m2.Status -eq 404 -and $m3.Status -eq 404)
    #endregion

    #region E7E-07 attachment
    $f1 = Invoke-MyDownload $BaseUrl $council $meeting $attachment $tokens.anna
    $f2 = Invoke-MyDownload $BaseUrl $council $meeting $attachment $tokens.ben
    $f3 = Invoke-MyDownload $BaseUrl $association $meeting $attachment $tokens.anna
    Add-Case 'E7E-07' 'GetMyMinistryAttachment: Anna; Ben; Anna through the association' '200 application/pdf 1024 bytes; 404; 404' "$($f1.Status) $($f1.Type) $($f1.Bytes.Length) bytes; $($f2.Status); $($f3.Status)" ($f1.Status -eq 200 -and $f1.Type -eq 'application/pdf' -and $f1.Bytes.Length -eq 1024 -and $f2.Status -eq 404 -and $f3.Status -eq 404)
    #endregion

    #region E7E-08 office bearers edit from Groups (P64)
    $benMember = [int](Get-Scalar "SELECT CAST(Id AS varchar(12)) FROM Parish.Member WHERE Code = N'$tag-M2';")
    $e0 = @((Invoke-Api $BaseUrl 'GET' 'MyMinistry' 'GetMyMinistries' $null $tokens.anna).Data)[0]
    $e1 = Invoke-Api $BaseUrl 'GET' 'MyMinistry' 'GetMyMinistryForEdit' $null $tokens.anna "?id=$council"
    $e2 = Invoke-Api $BaseUrl 'GET' 'MyMinistry' 'GetMyMinistryForEdit' $null $tokens.ben "?id=$council"
    $e3 = Invoke-Api $BaseUrl 'GET' 'MyMinistry' 'GetMyMinistryForEdit' $null $tokens.anna "?id=$association"
    $edit = @{ id = $council; name = "Council $tag"; establishedOn = '2010-01-01'; isActive = $true; description = 'Edited by the director' }
    $e4 = Invoke-Api $BaseUrl 'PUT' 'MyMinistry' 'UpdateMyMinistry' $edit $tokens.anna
    $e5 = Invoke-Api $BaseUrl 'PUT' 'Council' 'UpdateMinistry' $edit $tokens.anna
    $e6 = Invoke-Api $BaseUrl 'GET' 'MyMinistry' 'GetMyMinistryOptions' $null $tokens.anna
    $e7 = Invoke-Api $BaseUrl 'GET' 'MyMinistry' 'SearchMyMinistryPeople' $null $tokens.anna "?ministryId=$council&personType=10&search=Grp&pageNumber=1&pageSize=10"
    $e8 = Invoke-Api $BaseUrl 'POST' 'MyMinistry' 'SaveMyMinistryMember' @{ ministryId = $council; personType = 10; personId = $benMember; managementRoleId = 8; dateFrom = '2012-01-01'; status = 1 } $tokens.anna
    $benRow = [int]$e8.Data
    $e9 = Invoke-Api $BaseUrl 'GET' 'MyMinistry' 'GetMyMinistryMembers' $null $tokens.anna "?ministryId=$council"
    $e10 = @((Invoke-Api $BaseUrl 'GET' 'MyMinistry' 'GetMyMinistries' $null $tokens.ben).Data)[0]
    $e11 = Invoke-Api $BaseUrl 'PUT' 'MyMinistry' 'UpdateMyMinistry' $edit $tokens.ben
    $e12 = Invoke-Api $BaseUrl 'PUT' 'MyMinistry' 'UpdateMyMinistryMember' @{ id = $benRow; personType = 10; personId = $benMember; managementRoleId = 8; dateFrom = '2013-01-01'; status = 1 } $tokens.anna
    $e13 = Invoke-Api $BaseUrl 'GET' 'MyMinistry' 'GetMyMinistryMember' $null $tokens.anna "?id=$benRow"
    $e14 = Invoke-Api $BaseUrl 'DELETE' 'MyMinistry' 'DeleteMyMinistryMember' $null $tokens.ben "?id=$benRow"
    $e15 = Invoke-Api $BaseUrl 'DELETE' 'MyMinistry' 'DeleteMyMinistryMember' $null $tokens.anna "?id=$benRow"
    $e16 = (Invoke-Api $BaseUrl 'GET' 'MyMinistry' 'GetMyMinistry' $null $tokens.anna "?id=$council").Data
    Add-Case 'E7E-08' 'P64: Anna (Director) sees Edit; reads the council for the form; Ben (no row) and Anna on the association (inactive row) are refused; Anna updates it from Groups but not through the Council page; the options; the person search; adds Ben as a Member; the members; Ben''s card (a Member is no office bearer) and his update refused; Anna updates and reads Ben''s row; Ben deletes it (refused), Anna deletes it; the detail after' "canEdit True; 200 Council $tag; 403 Only An Office Bearer Of This Ministry Can Change It From Groups.; 403; 200 Updated Successfully.; 403; 200 roles; 200 2+ people; 201; 2 members; canEdit False; 403; 200; 2013-01-01; 403; 200 Deleted Successfully.; Edited by the director, canEdit True, 1 member" "canEdit $($e0.canEdit); $($e1.Status) $($e1.Data.name); $($e2.Status) $($e2.Message); $($e3.Status); $($e4.Status) $($e4.Message); $($e5.Status); $($e6.Status) $(if (@($e6.Data.managementRoles).Count -gt 0) { 'roles' }); $($e7.Status) $($e7.Data.totalCount) people; $($e8.Status); $(@($e9.Data).Count) members; canEdit $($e10.canEdit); $($e11.Status); $($e12.Status); $(([string]$e13.Data.dateFrom).Substring(0, 10)); $($e14.Status); $($e15.Status) $($e15.Message); $($e16.description), canEdit $($e16.canEdit), $(@($e16.members).Count) member" ($e0.canEdit -eq $true -and $e1.Status -eq 200 -and $e1.Data.name -eq "Council $tag" -and $e2.Status -eq 403 -and $e2.Message -eq 'Only An Office Bearer Of This Ministry Can Change It From Groups.' -and $e3.Status -eq 403 -and $e4.Status -eq 200 -and $e4.Message -eq 'Updated Successfully.' -and $e5.Status -eq 403 -and $e6.Status -eq 200 -and @($e6.Data.managementRoles).Count -gt 0 -and $e7.Status -eq 200 -and $e7.Data.totalCount -ge 2 -and $e8.Status -eq 201 -and $benRow -gt 0 -and @($e9.Data).Count -eq 2 -and $e10.canEdit -eq $false -and $e11.Status -eq 403 -and $e12.Status -eq 200 -and ([string]$e13.Data.dateFrom).StartsWith('2013-01-01') -and $e14.Status -eq 403 -and $e15.Status -eq 200 -and $e15.Message -eq 'Deleted Successfully.' -and $e16.description -eq 'Edited by the director' -and $e16.canEdit -eq $true -and @($e16.members).Count -eq 1)
    #endregion
}
finally
{
    #region Cleanup
    $files = @()
    if ($tokens.admin)
    {
        $pending = Invoke-Sql @"
SELECT CONCAT(a.MeetingId, '|', a.Id) FROM Parish.MeetingAttachment AS a INNER JOIN Parish.Meeting AS m ON m.Id = a.MeetingId INNER JOIN Parish.vw_Ministry AS g ON g.Id = m.MinistryId
INNER JOIN dbo.Parish AS p ON p.Id = g.ParishId INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId WHERE d.Code = N'$tag';
"@
        foreach ($entry in @($pending | Where-Object { $_ -and $_.Trim() }))
        {
            $f = $entry.Trim().Split('|')
            $files += (Invoke-Api $BaseUrl 'DELETE' 'CouncilMeeting' 'DeleteMeetingAttachment' $null $tokens.admin "?meetingId=$($f[0])&id=$($f[1])").Status
        }
    }

    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DECLARE @Files int = (SELECT COUNT(*) FROM Parish.MeetingAttachment AS a INNER JOIN Parish.Meeting AS m ON m.Id = a.MeetingId INNER JOIN Parish.vw_Ministry AS g ON g.Id = m.MinistryId INNER JOIN dbo.Parish AS p ON p.Id = g.ParishId WHERE p.DioceseId = @DioceseId);
DELETE a FROM Parish.MeetingAttachment AS a INNER JOIN Parish.Meeting AS m ON m.Id = a.MeetingId INNER JOIN Parish.vw_Ministry AS g ON g.Id = m.MinistryId INNER JOIN dbo.Parish AS p ON p.Id = g.ParishId WHERE p.DioceseId = @DioceseId;
DELETE i FROM Parish.MeetingActionItem AS i INNER JOIN Parish.Meeting AS m ON m.Id = i.MeetingId INNER JOIN Parish.vw_Ministry AS g ON g.Id = m.MinistryId INNER JOIN dbo.Parish AS p ON p.Id = g.ParishId WHERE p.DioceseId = @DioceseId;
DELETE m FROM Parish.Meeting AS m INNER JOIN Parish.vw_Ministry AS g ON g.Id = m.MinistryId INNER JOIN dbo.Parish AS p ON p.Id = g.ParishId WHERE p.DioceseId = @DioceseId;
DELETE o FROM Parish.ActivityOrganizer AS o INNER JOIN Parish.Activity AS a ON a.Id = o.ActivityId INNER JOIN dbo.Parish AS p ON p.Id = a.ParishId WHERE p.DioceseId = @DioceseId;
DELETE a FROM Parish.Activity AS a INNER JOIN dbo.Parish AS p ON p.Id = a.ParishId WHERE p.DioceseId = @DioceseId;
DECLARE @GoneMinistries TABLE (Id int PRIMARY KEY); INSERT INTO @GoneMinistries SELECT g.Id FROM Parish.vw_Ministry AS g INNER JOIN dbo.Parish AS p ON p.Id = g.ParishId WHERE p.DioceseId = @DioceseId;
DECLARE @GoneMembers TABLE (Id int PRIMARY KEY); INSERT INTO @GoneMembers SELECT mm.Id FROM Parish.vw_MinistryMember AS mm WHERE mm.MinistryId IN (SELECT Id FROM @GoneMinistries);
DELETE FROM Parish.AssociationMember WHERE Id IN (SELECT Id FROM @GoneMembers); DELETE FROM Parish.CouncilMember WHERE Id IN (SELECT Id FROM @GoneMembers); DELETE FROM Parish.CommunityMember WHERE Id IN (SELECT Id FROM @GoneMembers);
DELETE FROM Parish.MinistryMemberKey WHERE Id IN (SELECT Id FROM @GoneMembers);
DELETE FROM Parish.Association WHERE Id IN (SELECT Id FROM @GoneMinistries); DELETE FROM Parish.Council WHERE Id IN (SELECT Id FROM @GoneMinistries); DELETE FROM Parish.Community WHERE Id IN (SELECT Id FROM @GoneMinistries);
DELETE FROM Parish.MinistryKey WHERE Id IN (SELECT Id FROM @GoneMinistries);
UPDATE f SET HeadMemberId = NULL FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE m FROM Parish.Member AS m INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId WHERE p.DioceseId = @DioceseId;
DELETE f FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @DioceseId;
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CONCAT(@Files, '|', (SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.Meeting WHERE Name LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.vw_Ministry WHERE Name LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.Member WHERE Code LIKE N'$tag%'));
"@
    $left = (Get-Scalar $cleanup).Split('|')
    Add-Case 'E7E-99' 'Cleanup: the attachment removed through the API (its file deleted), then the test diocese, parishes, rights, family, members, ministries, activities, meeting and accounts' "files removed by the API ($($files.Count)); 0 attachment rows left before the row cleanup; 0 rows left" "removed $(@($files | Where-Object { $_ -eq 200 }).Count) of $($files.Count); $($left[0]) attachment rows; $($left[1]) rows left" ($left[0] -eq '0' -and $left[1] -eq '0' -and @($files | Where-Object { $_ -ne 200 }).Count -eq 0)
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }