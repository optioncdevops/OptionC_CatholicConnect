# End-to-end checks of Parish phase 14 step P14-B (Mass Requests, owner decision O7: MassRequestController feature 62 and MassRequestReportController feature 75)
# against a running Parish API and the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase14-mass-requests.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with two parishes (parish one has a mission parish), a reader role with Read Only on Mass Requests and on the Mass
# Request report, two administrators (one per parish), a reader and two parishioners of role 10 with sign-in (e-mails ending @e2e.catholicconnect.local, random
# passwords generated here), two families with three members in parish one (Zoe the parishioner and Zack in one family, Xena the second parishioner in another),
# and removes everything it created in the finally block. The rights of the administrators and of role 10 are the default rows of script 148 (role 10:
# Read/Write on Mass Requests, no right on the report). No existing row is changed.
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

function ConvertTo-Answer([int]$status, [string]$raw, [string]$contentType)
{
    $parsed = $null
    if ($raw -and $contentType -like '*json*') { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = $status; Raw = $raw; Body = $parsed; ContentType = $contentType; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }) }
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
        $type = [string]$response.Headers['Content-Type']
        $raw = if ($type -like '*json*') { [string]$response.Content } else { "$($response.RawContentLength) bytes" }
        return ConvertTo-Answer ([int]$response.StatusCode) $raw $type
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        return ConvertTo-Answer ([int]$failure.StatusCode) ((New-Object System.IO.StreamReader($failure.GetResponseStream())).ReadToEnd()) 'application/json'
    }
}

function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}
#endregion

$tag = "e14b$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passReader = New-Password; $passMember = New-Password
$mail = @{ admin = "$tag.admin$domain"; admin2 = "$tag.admin2$domain"; reader = "$tag.reader$domain"; member = "$tag.member$domain"; member2 = "$tag.member2$domain" }
$first = (Get-Date).AddDays(60).ToString('yyyy-MM-dd'); $second = (Get-Date).AddDays(67).ToString('yyyy-MM-dd'); $other = (Get-Date).AddDays(90).ToString('yyyy-MM-dd')
$from = (Get-Date).AddDays(-1).ToString('yyyy-MM-dd'); $to = (Get-Date).AddDays(1).ToString('yyyy-MM-dd')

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
INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, @ParishId, N'$tag-M', N'E2E Mission $tag', N'Saint Mission', '2000-01-01', '2000-01-01', N'2 Test Street', N'Testville', @StateId, N'12345', 1, N'5551234568', N'$tag.mission$domain');
DECLARE @MissionId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag-2', N'E2E Parish Two $tag', N'Saint Other', '2000-01-01', '2000-01-01', N'9 Other Street', N'Otherville', @StateId, N'12346', 1, N'5559876543', N'$tag.parish2$domain');
DECLARE @Parish2Id int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E Reader $tag', 2, 0, @ParishId);
DECLARE @ReaderRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId,  N'$($mail.admin)',   @pa, N'Paul', N'Pastor$tag', 1, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)',  @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.reader)',  @pr, N'E2E', N'Reader', @ReaderRoleId, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.member)',  @pm, N'Zoe', N'Zed$tag', 10, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.member2)', @pm, N'Xena', N'Xan$tag', 10, 1, 0, 0, 1);
-- The reader role: Read Only on Mass Requests (62) and on the Mass Request report (75).
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @ReaderRoleId, 62, 2), (@ParishId, @ReaderRoleId, 75, 2);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId) VALUES
 (@ParishId, N'$tag-F1', N'Zed$tag', N'5551110000', N'$tag.f1$domain', N'1 Family Road', N'Testville', N'12345', 1),
 (@ParishId, N'$tag-F3', N'Xan$tag', N'5553330000', N'$tag.f3$domain', N'3 Family Road', N'Testville', N'12345', 1);
DECLARE @Family1 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F1'), @Family3 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F3');
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, HasPortalAccess, Email) VALUES
 (@ParishId, @Family1, (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.member)'), N'$tag-M1', N'Zoe', N'Zed$tag', '1980-01-01', 1, 1, 1, N'5551110001', 1, 1, NULL),
 (@ParishId, @Family1, NULL, N'$tag-M3', N'Zack', N'Zed$tag', '2010-03-02', 0, 1, 1, N'5551110003', 1, 0, N'$tag.zack$domain'),
 (@ParishId, @Family3, (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.member2)'), N'$tag-M4', N'Xena', N'Xan$tag', '1985-02-03', 1, 1, 1, N'5553330001', 1, 1, NULL);
SELECT CONCAT(@ParishId, '|', @MissionId, '|', @Parish2Id, '|', @Family1, '|', @Family3, '|', (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1'), '|', (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M3'), '|', (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M4'));
"@
    $ids = (Get-Scalar $setup).Split('|')
    $parishId = [int]$ids[0]; $missionId = [int]$ids[1]; $parish2Id = [int]$ids[2]; $family1 = [int]$ids[3]; $family3 = [int]$ids[4]
    $zoeMember = [int]$ids[5]; $zackMember = [int]$ids[6]; $xenaMember = [int]$ids[7]

    $tokens = @{}
    $signIns = @()
    foreach ($who in @('admin', 'admin2', 'reader', 'member', 'member2'))
    {
        $password = switch ($who) { 'reader' { $passReader } { $_ -like 'member*' } { $passMember } default { $passAdmin } }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'E14B-01' 'Setup: the two administrators, the reader and the two parishioners (role 10) sign in' '200 x5' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region Access and validation
    $a0 = Invoke-Api $BaseUrl 'GET' 'MassRequest' 'GetMassRequests' $null ''
    $a1 = Invoke-Api $BaseUrl 'GET' 'MassRequest' 'GetMassRequests' $null $tokens.reader
    $a2 = Invoke-Api $BaseUrl 'POST' 'MassRequest' 'SaveMassRequest' @{ requesterKind = 1; memberId = $zackMember; intention = 'Thanksgiving'; firstChoiceDate = $first } $tokens.reader
    $a3 = Invoke-Api $BaseUrl 'POST' 'MassRequest' 'SaveMassRequest' @{ requesterKind = 2; intention = ''; firstChoiceDate = $first; secondChoiceDate = $first } $tokens.admin
    $a4 = Invoke-Api $BaseUrl 'GET' 'MassRequestReport' 'GetMassRequestReport' $null $tokens.member "?fromDate=$from&toDate=$to"
    Add-Case 'E14B-02' 'No token; the reader (Read Only on 62) lists and tries to save; an invalid visitor body; a parishioner on the report (no right on 75)' '401; 200; 403; 400 with the visitor, intention and date messages; 403' "$($a0.Status); $($a1.Status); $($a2.Status); $($a3.Status); $($a4.Status)" ($a0.Status -eq 401 -and $a1.Status -eq 200 -and $a2.Status -eq 403 -and $a3.Status -eq 400 -and $a3.Raw -like '*First Name Is Required.*' -and $a3.Raw -like '*Email Is Required.*' -and $a3.Raw -like '*Mobile Number Is Required.*' -and $a3.Raw -like '*Intention Is Required.*' -and $a3.Raw -like '*Second Choice Date Must Be After The First Choice Date.*' -and $a4.Status -eq 403)
    #endregion

    #region Staff saves
    $s1 = Invoke-Api $BaseUrl 'POST' 'MassRequest' 'SaveMassRequest' @{ requesterKind = 1; familyId = $family1; memberId = $zackMember; dedicatedTo = 'Our grandparents'; intention = 'Thanksgiving'; firstChoiceDate = $first; secondChoiceDate = $second } $tokens.admin
    $zackRequest = [int]$s1.Data
    $s2 = Invoke-Api $BaseUrl 'POST' 'MassRequest' 'SaveMassRequest' @{ requesterKind = 3; memberId = $zackMember; intention = 'Again'; firstChoiceDate = $first } $tokens.admin
    $s3 = Invoke-Api $BaseUrl 'POST' 'MassRequest' 'SaveMassRequest' @{ requesterKind = 2; firstName = 'Vic'; lastName = "Visitor$tag"; email = "$tag.visitor$domain"; mobile = '(555) 010-0100'; intention = 'Repose'; firstChoiceDate = $first; churchId = $missionId } $tokens.admin
    $visitorRequest = [int]$s3.Data
    $s4 = Invoke-Api $BaseUrl 'POST' 'MassRequest' 'SaveMassRequest' @{ requesterKind = 1; familyId = $family3; memberId = $zackMember; intention = 'X'; firstChoiceDate = $other } $tokens.admin
    $s5 = Invoke-Api $BaseUrl 'POST' 'MassRequest' 'SaveMassRequest' @{ requesterKind = 2; firstName = 'Val'; lastName = "Visitor$tag"; email = "$tag.val$domain"; mobile = '5550100101'; intention = 'X'; firstChoiceDate = $other; churchId = $parish2Id } $tokens.admin
    $s6 = Invoke-Api $BaseUrl 'POST' 'MassRequest' 'SaveMassRequest' @{ requesterKind = 3; memberId = $zackMember; intention = 'X'; firstChoiceDate = $other } $tokens.admin2
    $row1 = Invoke-Api $BaseUrl 'GET' 'MassRequest' 'GetMassRequest' $null $tokens.admin "?id=$zackRequest"
    Add-Case 'E14B-03' 'Staff: a family request for Zack (names, e-mail and mobile from the member); the same member and date again; a visitor at the mission parish; a family request whose member is of another family; a church of another parish; parish two asks for a member of parish one' "201 Saved Successfully.; 409 A Mass Request For This Member On The First Choice Date Already Exists.; 201; 422 The Requester Does Not Match The Request By Choice.; 404; 404; get: Zack Zed$tag 5551110003 Zed$tag $tag.zack$domain" "$($s1.Status) $($s1.Message); $($s2.Status) $($s2.Message); $($s3.Status); $($s4.Status) $($s4.Message); $($s5.Status); $($s6.Status); get: $($row1.Data.firstName) $($row1.Data.lastName) $($row1.Data.mobile) $($row1.Data.familyName) $($row1.Data.email)" ($s1.Status -eq 201 -and $s1.Message -eq 'Saved Successfully.' -and $zackRequest -gt 0 -and $s2.Status -eq 409 -and $s2.Message -eq 'A Mass Request For This Member On The First Choice Date Already Exists.' -and $s3.Status -eq 201 -and $s4.Status -eq 422 -and $s4.Message -eq 'The Requester Does Not Match The Request By Choice.' -and $s5.Status -eq 404 -and $s6.Status -eq 404 -and $row1.Data.firstName -eq 'Zack' -and $row1.Data.mobile -eq '5551110003' -and $row1.Data.familyName -eq "Zed$tag" -and $row1.Data.email -eq "$tag.zack$domain")
    #endregion

    #region Role 10 saves (own member only)
    $m1 = Invoke-Api $BaseUrl 'POST' 'MassRequest' 'SaveMassRequest' @{ requesterKind = 2; memberId = $zackMember; firstName = 'Fake'; lastName = 'Person'; email = "$tag.fake$domain"; mobile = '5559999999'; intention = 'Birthday'; firstChoiceDate = $second } $tokens.member
    $zoeRequest = [int]$m1.Data
    $m2 = Invoke-Api $BaseUrl 'POST' 'MassRequest' 'SaveMassRequest' @{ requesterKind = 3; memberId = $xenaMember; intention = 'Anniversary'; firstChoiceDate = $second } $tokens.member2
    $xenaRequest = [int]$m2.Data
    $saved = (Get-Scalar "SELECT CONCAT(RequesterKind, '|', MemberId, '|', FamilyId, '|', FirstName, '|', Email, '|', Mobile) FROM Parish.MassRequest WHERE Id = $zoeRequest;").Split('|')
    Add-Case 'E14B-04' 'Role 10: Zoe sends a visitor body naming Zack, fake names, e-mail and mobile; Xena asks for herself; the row of Zoe holds her own member, family, name, login e-mail and mobile' "201, 201; 3 Zoe's member and family, Zoe, $($mail.member), 5551110001" "$($m1.Status), $($m2.Status); $($saved[0]) $(if ([int]$saved[1] -eq $zoeMember) { "Zoe's member" } else { $saved[1] }) $(if ([int]$saved[2] -eq $family1) { 'and family' } else { $saved[2] }), $($saved[3]), $($saved[4]), $($saved[5])" ($m1.Status -eq 201 -and $m2.Status -eq 201 -and $saved[0] -eq '3' -and [int]$saved[1] -eq $zoeMember -and [int]$saved[2] -eq $family1 -and $saved[3] -eq 'Zoe' -and $saved[4] -eq $mail.member -and $saved[5] -eq '5551110001')
    #endregion

    #region Lists and options
    $l1 = Invoke-Api $BaseUrl 'GET' 'MassRequest' 'GetMassRequests' $null $tokens.admin '?pageNumber=1&pageSize=10'
    $l2 = Invoke-Api $BaseUrl 'GET' 'MassRequest' 'GetMassRequests' $null $tokens.member
    $l3 = Invoke-Api $BaseUrl 'GET' 'MassRequest' 'GetMassRequests' $null $tokens.member2
    $l4 = Invoke-Api $BaseUrl 'GET' 'MassRequest' 'GetMassRequests' $null $tokens.admin2
    $l5 = Invoke-Api $BaseUrl 'GET' 'MassRequest' 'GetMassRequests' $null $tokens.admin "?churchId=$missionId"
    $l6 = Invoke-Api $BaseUrl 'GET' 'MassRequest' 'GetMassRequests' $null $tokens.admin "?search=Visitor$tag&status=1"
    $l7 = Invoke-Api $BaseUrl 'GET' 'MassRequest' 'GetMassRequests' $null $tokens.admin '?status=4'
    $o1 = Invoke-Api $BaseUrl 'GET' 'MassRequest' 'GetMassRequestOptions' $null $tokens.admin
    $o2 = Invoke-Api $BaseUrl 'GET' 'MassRequest' 'GetMassRequestOptions' $null $tokens.member
    $newest = @($l1.Data.items)[0]
    Add-Case 'E14B-05' 'Lists: staff (all four, newest first); Zoe (her own); Xena (her own); parish two; the mission parish; search with status; an unknown status; the options of staff and of Zoe' "4 newest Xan$tag; 1 Zoe; 1 Xena; 0; 1; 1; 400; staff 2 churches member view False; Zoe True Zoe Zed$tag" "$($l1.Data.totalCount) newest $($newest.lastName); $($l2.Data.totalCount) $(@($l2.Data.items)[0].firstName); $($l3.Data.totalCount) $(@($l3.Data.items)[0].firstName); $($l4.Data.totalCount); $($l5.Data.totalCount); $($l6.Data.totalCount); $($l7.Status); staff $(@($o1.Data.churches).Count) churches member view $($o1.Data.isMemberView); Zoe $($o2.Data.isMemberView) $($o2.Data.ownMember.firstName) $($o2.Data.ownMember.familyName)" ($l1.Data.totalCount -eq 4 -and $newest.lastName -eq "Xan$tag" -and $l2.Data.totalCount -eq 1 -and @($l2.Data.items)[0].firstName -eq 'Zoe' -and $l3.Data.totalCount -eq 1 -and @($l3.Data.items)[0].firstName -eq 'Xena' -and $l4.Data.totalCount -eq 0 -and $l5.Data.totalCount -eq 1 -and $l6.Data.totalCount -eq 1 -and $l7.Status -eq 400 -and @($o1.Data.churches).Count -eq 2 -and $o1.Data.isMemberView -eq $false -and $o2.Data.isMemberView -eq $true -and $o2.Data.ownMember.firstName -eq 'Zoe' -and $o2.Data.ownMember.familyName -eq "Zed$tag")
    #endregion

    #region Role 10 own-only
    $r1 = Invoke-Api $BaseUrl 'GET' 'MassRequest' 'GetMassRequest' $null $tokens.member "?id=$zackRequest"
    $r2 = Invoke-Api $BaseUrl 'PUT' 'MassRequest' 'UpdateMassRequest' @{ id = $xenaRequest; requesterKind = 3; memberId = $zoeMember; intention = 'Mine now'; firstChoiceDate = $other } $tokens.member
    $r3 = Invoke-Api $BaseUrl 'DELETE' 'MassRequest' 'DeleteMassRequest' $null $tokens.member "?id=$xenaRequest"
    $r4 = Invoke-Api $BaseUrl 'PUT' 'MassRequest' 'UpdateMassRequest' @{ id = $zoeRequest; requesterKind = 3; memberId = $zoeMember; dedicatedTo = 'Grandma'; intention = 'Birthday Mass'; firstChoiceDate = $second } $tokens.member
    $r5 = Invoke-Api $BaseUrl 'GET' 'MassRequest' 'GetMassRequest' $null $tokens.member "?id=$zoeRequest"
    $r6 = Invoke-Api $BaseUrl 'GET' 'MassRequest' 'SearchMassRequestMembers' $null $tokens.member '?search=Zed'
    $r7 = Invoke-Api $BaseUrl 'GET' 'MassRequest' 'SearchMassRequestMembers' $null $tokens.admin "?search=Zed$tag"
    Add-Case 'E14B-06' "Role 10 own-only: Zoe reads Zack's request, updates and deletes Xena's, updates her own, reads it; the member search for Zoe and for staff" "404; 404; 404; 200 Updated Successfully.; Birthday Mass Grandma; 403; 200 2 members" "$($r1.Status); $($r2.Status); $($r3.Status); $($r4.Status) $($r4.Message); $($r5.Data.intention) $($r5.Data.dedicatedTo); $($r6.Status); $($r7.Status) $($r7.Data.totalCount) members" ($r1.Status -eq 404 -and $r2.Status -eq 404 -and $r3.Status -eq 404 -and $r4.Status -eq 200 -and $r4.Message -eq 'Updated Successfully.' -and $r5.Data.intention -eq 'Birthday Mass' -and $r5.Data.dedicatedTo -eq 'Grandma' -and $r6.Status -eq 403 -and $r7.Status -eq 200 -and $r7.Data.totalCount -eq 2)
    #endregion

    #region Decisions (staff only)
    $d1 = Invoke-Api $BaseUrl 'PUT' 'MassRequest' 'ApproveMassRequest' @{ id = $zoeRequest; paymentAmount = 10 } $tokens.member
    $d2 = Invoke-Api $BaseUrl 'PUT' 'MassRequest' 'ApproveMassRequest' @{ id = $zackRequest; paymentAmount = 10 } $tokens.reader
    $d3 = Invoke-Api $BaseUrl 'PUT' 'MassRequest' 'ApproveMassRequest' @{ id = $zackRequest; paymentAmount = 10 } $tokens.admin2
    $d4 = Invoke-Api $BaseUrl 'PUT' 'MassRequest' 'ApproveMassRequest' @{ id = $zackRequest } $tokens.admin
    $d5 = Invoke-Api $BaseUrl 'PUT' 'MassRequest' 'ApproveMassRequest' @{ id = $zackRequest; paymentAmount = 25.5 } $tokens.admin
    $d6 = Invoke-Api $BaseUrl 'PUT' 'MassRequest' 'ApproveMassRequest' @{ id = $zackRequest; paymentAmount = 25.5 } $tokens.admin
    $d7 = Invoke-Api $BaseUrl 'PUT' 'MassRequest' 'RejectMassRequest' @{ id = $visitorRequest; reason = '' } $tokens.admin
    $d8 = Invoke-Api $BaseUrl 'PUT' 'MassRequest' 'RejectMassRequest' @{ id = $visitorRequest; reason = 'No slot is free on that day.' } $tokens.admin
    $d9 = Invoke-Api $BaseUrl 'PUT' 'MassRequest' 'RejectMassRequest' @{ id = $xenaRequest; reason = 'Mine.' } $tokens.member2
    $decided = Invoke-Api $BaseUrl 'GET' 'MassRequest' 'GetMassRequest' $null $tokens.admin "?id=$zackRequest"
    $rejected = Invoke-Api $BaseUrl 'GET' 'MassRequest' 'GetMassRequest' $null $tokens.admin "?id=$visitorRequest"
    Add-Case 'E14B-07' "Staff-only decisions: Zoe approves her own (Read/Write, role 10); the reader (Read Only); parish two; no amount; the approval of Zack's; again; a rejection without a reason; with the reason; Xena rejects her own; the decided rows" "403 You Do Not Have Permission To Perform This Action.; 403; 404; 400 Amount Is Required.; 200 Mass Request Approved Successfully.; 409 This Mass Request Was Already Approved Or Rejected.; 400; 200 Mass Request Rejected Successfully.; 403; 2 25.5 Paul Pastor$tag no reason; 3 no amount No slot is free on that day." "$($d1.Status) $($d1.Message); $($d2.Status); $($d3.Status); $($d4.Status) $(if ($d4.Raw -like '*Amount Is Required.*') { 'Amount Is Required.' }); $($d5.Status) $($d5.Message); $($d6.Status) $($d6.Message); $($d7.Status); $($d8.Status) $($d8.Message); $($d9.Status); $($decided.Data.status) $($decided.Data.paymentAmount) $($decided.Data.decidedByName) $(if ($null -eq $decided.Data.decisionReason) { 'no reason' }); $($rejected.Data.status) $(if ($null -eq $rejected.Data.paymentAmount) { 'no amount' }) $($rejected.Data.decisionReason)" ($d1.Status -eq 403 -and $d1.Message -eq 'You Do Not Have Permission To Perform This Action.' -and $d2.Status -eq 403 -and $d3.Status -eq 404 -and $d4.Status -eq 400 -and $d4.Raw -like '*Amount Is Required.*' -and $d5.Status -eq 200 -and $d5.Message -eq 'Mass Request Approved Successfully.' -and $d6.Status -eq 409 -and $d6.Message -eq 'This Mass Request Was Already Approved Or Rejected.' -and $d7.Status -eq 400 -and $d8.Status -eq 200 -and $d8.Message -eq 'Mass Request Rejected Successfully.' -and $d9.Status -eq 403 -and $decided.Data.status -eq 2 -and $decided.Data.paymentAmount -eq 25.5 -and $decided.Data.decidedByName -eq "Paul Pastor$tag" -and $null -eq $decided.Data.decisionReason -and $rejected.Data.status -eq 3 -and $null -eq $rejected.Data.paymentAmount -and $rejected.Data.decisionReason -eq 'No slot is free on that day.')
    #endregion

    #region Status rules
    $u1 = Invoke-Api $BaseUrl 'PUT' 'MassRequest' 'UpdateMassRequest' @{ id = $zackRequest; requesterKind = 3; memberId = $zackMember; intention = 'Changed'; firstChoiceDate = $first } $tokens.admin
    $u2 = Invoke-Api $BaseUrl 'DELETE' 'MassRequest' 'DeleteMassRequest' $null $tokens.admin "?id=$zackRequest"
    $u3 = Invoke-Api $BaseUrl 'POST' 'MassRequest' 'SaveMassRequest' @{ requesterKind = 1; memberId = $zackMember; intention = 'Again'; firstChoiceDate = $first } $tokens.admin
    $u4 = Invoke-Api $BaseUrl 'DELETE' 'MassRequest' 'DeleteMassRequest' $null $tokens.member "?id=$zoeRequest"
    $u5 = Invoke-Api $BaseUrl 'DELETE' 'MassRequest' 'DeleteMassRequest' $null $tokens.member "?id=$zoeRequest"
    $u6 = Invoke-Api $BaseUrl 'GET' 'MassRequest' 'GetMassRequests' $null $tokens.member
    Add-Case 'E14B-08' "Status rules: update and delete of the approved request; Zack again on the approved date (approved still blocks); Zoe deletes her Requested request, again; her list" '409; 409; 409; 200 Deleted Successfully.; 404; 0' "$($u1.Status); $($u2.Status); $($u3.Status); $($u4.Status) $($u4.Message); $($u5.Status); $($u6.Data.totalCount)" ($u1.Status -eq 409 -and $u2.Status -eq 409 -and $u3.Status -eq 409 -and $u4.Status -eq 200 -and $u4.Message -eq 'Deleted Successfully.' -and $u5.Status -eq 404 -and $u6.Data.totalCount -eq 0)
    #endregion

    #region Report 75
    $p1 = Invoke-Api $BaseUrl 'GET' 'MassRequestReport' 'GetMassRequestReport' $null $tokens.reader "?fromDate=$from&toDate=$to&pageNumber=1&pageSize=10"
    $p2 = Invoke-Api $BaseUrl 'GET' 'MassRequestReport' 'GetMassRequestReport' $null $tokens.reader "?fromDate=$from&toDate=$to&status=2"
    $p3 = Invoke-Api $BaseUrl 'GET' 'MassRequestReport' 'PrintMassRequestReport' $null $tokens.reader "?fromDate=$from&toDate=$to"
    $p4 = Invoke-Api $BaseUrl 'GET' 'MassRequestReport' 'ExportMassRequestReport' $null $tokens.reader "?fromDate=$from&toDate=$to"
    $p5 = Invoke-Api $BaseUrl 'GET' 'MassRequestReport' 'GetMassRequestReport' $null $tokens.admin2 "?fromDate=$from&toDate=$to"
    $p6 = Invoke-Api $BaseUrl 'GET' 'MassRequestReport' 'GetMassRequestReport' $null $tokens.reader "?fromDate=$to&toDate=$from"
    Add-Case 'E14B-09' 'Report 75: the reader (Read Only) lists the range (3 live requests), approved only, prints (title, letterhead, rows), exports Excel; parish two sees none of parish one (the legacy listed every parish); reversed dates' "3; 1; 200 Mass Request Report E2E Parish $tag 3; 200 xlsx; 0; 400" "$($p1.Data.totalCount); $($p2.Data.totalCount); $($p3.Status) $($p3.Data.title) $($p3.Data.header.parishName) $(@($p3.Data.rows).Count); $($p4.Status) $(if ($p4.ContentType -like '*spreadsheetml*') { 'xlsx' } else { $p4.ContentType }); $($p5.Data.totalCount); $($p6.Status)" ($p1.Status -eq 200 -and $p1.Data.totalCount -eq 3 -and $p2.Data.totalCount -eq 1 -and $p3.Status -eq 200 -and $p3.Data.title -eq 'Mass Request Report' -and $p3.Data.header.parishName -eq "E2E Parish $tag" -and @($p3.Data.rows).Count -eq 3 -and $p4.Status -eq 200 -and $p4.ContentType -like '*spreadsheetml*' -and $p5.Status -eq 200 -and $p5.Data.totalCount -eq 0 -and $p6.Status -eq 400)
    #endregion

    #region People picker of Institutions (security review 2026-11-19)
    $q1 = Invoke-Api $BaseUrl 'GET' 'InstitutionMember' 'SearchPeople' $null $tokens.member "?personType=10&search=Zed$tag"
    $q2 = Invoke-Api $BaseUrl 'GET' 'InstitutionMember' 'SearchPeople' $null $tokens.admin "?personType=10&search=Zed$tag"
    Add-Case 'E14B-10' 'The staff people picker of Institutions (role 10 reads 100 Institutions since script 148): Zoe (role 10) is refused; the administrator searches' '403 You Do Not Have Permission To Perform This Action.; 200' "$($q1.Status) $($q1.Message); $($q2.Status)" ($q1.Status -eq 403 -and $q1.Message -eq 'You Do Not Have Permission To Perform This Action.' -and $q2.Status -eq 200)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DELETE r FROM Parish.MassRequest AS r INNER JOIN dbo.Parish AS p ON p.Id = r.ParishId WHERE p.DioceseId = @DioceseId;
DELETE c FROM Parish.CodeCounter AS c INNER JOIN dbo.Parish AS p ON p.Id = c.ParishId WHERE p.DioceseId = @DioceseId;
DELETE s FROM Parish.ParishSetting AS s INNER JOIN dbo.Parish AS p ON p.Id = s.ParishId WHERE p.DioceseId = @DioceseId;
DELETE m FROM Parish.Member AS m INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId WHERE p.DioceseId = @DioceseId;
DELETE f FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @DioceseId;
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId AND MainParishId IS NOT NULL;
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.Member WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.Family WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.MassRequest WHERE LastName LIKE N'%$tag') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'E14B-99' 'Cleanup: the test diocese, parishes, role, rights, families, members, mass requests and accounts are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$results | Where-Object { $_.Status -ne 'Pass' } | Format-List Id, Expected, Actual | Out-String -Width 400
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
