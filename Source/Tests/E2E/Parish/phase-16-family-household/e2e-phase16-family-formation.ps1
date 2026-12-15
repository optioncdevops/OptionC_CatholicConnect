# End-to-end checks of Parish phase 16 step F (Family Formations: the request of parish staff, the other parish's member picker, the
# approvals of the partner and destination
# parishes, the completion, reject and cancel, the History tab and the Family Formation History) against a running Parish API and the development database
# (scripts 857, 895 and 896 applied; 895: one to 20 members of any age, an adult head, at most one other parish; 896: the Member Reference lookup removed). Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase16-family-formation.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates two fictional dioceses with parish P (automatic codes) and parish Q, an Admin and a Staff user of P, the Admin of Q, a parishioner who
# signs in, four families with six members (e-mails ending @e2e.catholicconnect.local, random passwords generated here), and removes everything it created
# in the finally block. No existing row is changed.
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

$domain = '@e2e.catholicconnect.local'
$tag = "e16f$(Get-Random -Minimum 10000 -Maximum 99999)"
$who = @('admin', 'staff', 'adminq', 'amy')
$pass = @{}; foreach ($w in $who) { $pass[$w] = New-Password }
$mail = @{}; foreach ($w in $who) { $mail[$w] = "$tag.$w$domain" }

try
{
    #region Setup
    $setup = @"
DECLARE @StateId int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id);
DECLARE @p1 varbinary(512), @p2 varbinary(512), @p3 varbinary(512), @p4 varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.admin)', @PasswordEncrypted = @p1 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.staff)', @PasswordEncrypted = @p2 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.adminq)', @PasswordEncrypted = @p3 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.amy)', @PasswordEncrypted = @p4 OUTPUT;
INSERT INTO dbo.Diocese (Code, Name, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Email, Mobile)
VALUES (N'$tag', N'E2E Diocese One $tag', '1900-01-01', '1900-01-01', N'1 Cathedral Way', N'Testopolis', @StateId, N'10000', 1, N'$tag.diocese$domain', N'5550000000');
DECLARE @D1 int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Diocese (Code, Name, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Email, Mobile)
VALUES (N'$tag-2', N'E2E Diocese Two $tag', '1900-01-01', '1900-01-01', N'2 Cathedral Way', N'Otheropolis', @StateId, N'10001', 1, N'$tag.diocese2$domain', N'5550000001');
DECLARE @D2 int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@D1, N'$tag', N'E2E Parish P $tag', N'Saint Test', '2000-01-01', '2000-01-01', N'1 Test Street', N'Testville', @StateId, N'12345', 1, N'5551234567', N'$tag.parish$domain');
DECLARE @P int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@D2, N'$tag-2', N'E2E Parish Q $tag', N'Saint Other', '2000-01-01', '2000-01-01', N'9 Other Street', N'Otherville', @StateId, N'12346', 1, N'5559876543', N'$tag.parish2$domain');
DECLARE @Q int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.ParishSetting (ParishId, IsAutomaticCode, FamilyCodePrefix) VALUES (@P, 1, N'$tag-N');
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@D1, @P, N'$($mail.admin)',  @p1, N'Ada', N'AdminP', 1, 1, 0, 0, 1),
 (@D1, @P, N'$($mail.staff)',  @p2, N'Sam', N'StaffP', 7, 1, 0, 0, 1),
 (@D2, @Q, N'$($mail.adminq)', @p3, N'Abe', N'AdminQ', 1, 1, 0, 0, 1),
 (@D1, @P, N'$($mail.amy)',    @p4, N'Amy', N'One$tag', 10, 1, 0, 0, 1);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId) VALUES
 (@P, N'$tag-F1', N'One$tag', N'5551110000', N'$tag.f1$domain', N'1 Family Road', N'Testville', N'12345', 1),
 (@P, N'$tag-F2', N'Two$tag', N'5552220000', N'$tag.f2$domain', N'2 Family Road', N'Testville', N'12345', 1),
 (@P, N'$tag-F4', N'Four$tag', N'5554440000', N'$tag.f4$domain', N'4 Family Road', N'Testville', N'12345', 1),
 (@Q, N'$tag-F3', N'Three$tag', N'5553330000', N'$tag.f3$domain', N'3 Family Road', N'Otherville', N'12346', 1);
DECLARE @F1 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F1'), @F2 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F2'),
        @F3 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F3'), @F4 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F4');
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, HasPortalAccess) VALUES
 (@P, @F1, (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.amy)'), N'$tag-MA', N'Amy', N'One$tag', '1990-01-01', 0, 1, 2, N'5551110001', 1, 1),
 (@P, @F1, NULL, N'$tag-MK', N'Ken', N'One$tag', '2000-01-01', 1, 1, 8, N'5551110002', 1, 0),
 (@P, @F2, NULL, N'$tag-MB', N'Bob', N'Two$tag', '1989-01-01', 1, 1, 1, N'5552220001', 1, 0),
 (@P, @F4, NULL, N'$tag-MD', N'Dan', N'Four$tag', '1988-01-01', 1, 1, 1, N'5554440001', 1, 0),
 (@Q, @F3, NULL, N'$tag-MH', N'Hal', N'Three$tag', '1960-01-01', 1, 1, 1, N'5553330001', 1, 0),
 (@Q, @F3, NULL, N'$tag-MC', N'Cal', N'Three$tag', '1991-05-06', 0, 1, 10, N'5553330002', 1, 0);
UPDATE Parish.Family SET HeadMemberId = (SELECT Id FROM Parish.Member WHERE Code = N'$tag-MA') WHERE Id = @F1;
UPDATE Parish.Family SET HeadMemberId = (SELECT Id FROM Parish.Member WHERE Code = N'$tag-MB') WHERE Id = @F2;
UPDATE Parish.Family SET HeadMemberId = (SELECT Id FROM Parish.Member WHERE Code = N'$tag-MD') WHERE Id = @F4;
UPDATE Parish.Family SET HeadMemberId = (SELECT Id FROM Parish.Member WHERE Code = N'$tag-MH') WHERE Id = @F3;
SELECT CAST(@P AS varchar(12)) + '|' + CAST(@Q AS varchar(12)) + '|' + CAST(@F1 AS varchar(12)) + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-MA') AS varchar(12))
     + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-MK') AS varchar(12)) + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-MB') AS varchar(12))
     + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-MD') AS varchar(12)) + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-MC') AS varchar(12));
"@
    $ids = (Get-Scalar $setup).Split('|')
    $parishP = [int]$ids[0]; $parishQ = [int]$ids[1]; $family1 = [int]$ids[2]; $amy = [int]$ids[3]; $ken = [int]$ids[4]; $bob = [int]$ids[5]; $dan = [int]$ids[6]; $cal = [int]$ids[7]

    $tokens = @{}
    $signIns = @()
    foreach ($w in $who)
    {
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$w]; password = $pass[$w] } ''
        $tokens[$w] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'FF-01' 'Setup: the Admin and the Staff of P, the Admin of Q and a parishioner sign in' '200 x4' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region Access, lists and the other parish's members
    $n = Invoke-Api $BaseUrl 'GET' 'FamilyFormation' 'GetFamilyFormations' $null '' '?pageNumber=1&pageSize=10&box=1'
    $m = Invoke-Api $BaseUrl 'GET' 'FamilyFormation' 'GetFamilyFormations' $null $tokens.amy '?pageNumber=1&pageSize=10&box=1'
    Add-Case 'FF-02' 'No token; a parishioner holds no right on Family Formations (staff only, F23)' '401, 403' "$($n.Status), $($m.Status)" ($n.Status -eq 401 -and $m.Status -eq 403)

    $o = Invoke-Api $BaseUrl 'GET' 'FamilyFormation' 'GetFamilyFormationOptions' $null $tokens.staff
    $husband = @($o.Data.relationships | Where-Object { $_.name -eq 'Husband' })[0]
    $son = @($o.Data.relationships | Where-Object { $_.name -eq 'Son' })[0]
    Add-Case 'FF-03' 'GetFamilyFormationOptions: the relationships with head eligibility, the countries, the parish country' '200; Husband can head, Son cannot; countries; country 1' "$($o.Status); Husband $($husband.isHeadEligible), Son $($son.isHeadEligible); $(@($o.Data.countries).Count) countries; country $($o.Data.setting.parishCountryId)" ($o.Status -eq 200 -and $husband.isHeadEligible -eq $true -and $son.isHeadEligible -eq $false -and @($o.Data.countries).Count -gt 0 -and $o.Data.setting.parishCountryId -eq 1)

    $c = Invoke-Api $BaseUrl 'GET' 'FamilyFormation' 'GetFamilyFormationCandidates' $null $tokens.staff "?pageNumber=1&pageSize=20&search=$tag"
    $pq = Invoke-Api $BaseUrl 'GET' 'FamilyFormation' 'GetFamilyFormationParishes' $null $tokens.staff "?pageNumber=1&pageSize=20&search=$tag"
    $parishNames = @($pq.Data.items | ForEach-Object { $_.name })
    Add-Case 'FF-04' 'Pickers: the four members of P, any age since script 895 (never Q''s members); the parishes offer Q, not P' "200 4; 200 E2E Parish Q $tag" "$($c.Status) $($c.Data.totalCount); $($pq.Status) $($parishNames -join ', ')" ($c.Status -eq 200 -and $c.Data.totalCount -eq 4 -and -not (@($c.Data.items | ForEach-Object { $_.id }) -contains $cal) -and $pq.Status -eq 200 -and $parishNames -contains "E2E Parish Q $tag" -and -not ($parishNames -contains "E2E Parish P $tag"))

    $pcQ = Invoke-Api $BaseUrl 'POST' 'FamilyFormation' 'FindFamilyFormationPartnerCandidates' @{ parishId = $parishQ; pageNumber = 1; pageSize = 20; search = $tag } $tokens.staff
    $pcP = Invoke-Api $BaseUrl 'POST' 'FamilyFormation' 'FindFamilyFormationPartnerCandidates' @{ parishId = $parishP; pageNumber = 1; pageSize = 20; search = $tag } $tokens.staff
    $calRow = @($pcQ.Data.items | Where-Object { $_.id -eq $cal })[0]
    Add-Case 'FF-05' 'FindFamilyFormationPartnerCandidates (POST, script 895): the two members of Q, Cal an adult without a date of birth; the caller''s own parish gives an empty page' '200 2, Cal adult, no date of birth; 200 0' "$($pcQ.Status) $($pcQ.Data.totalCount), $($calRow.isAdult) $($null -eq $calRow.dateOfBirth); $($pcP.Status) $($pcP.Data.totalCount)" ($pcQ.Status -eq 200 -and $pcQ.Data.totalCount -eq 2 -and $calRow.isAdult -eq $true -and $null -eq $calRow.dateOfBirth -and $pcP.Status -eq 200 -and $pcP.Data.totalCount -eq 0)
    #endregion

    #region Same parish: Amy (head of F1, which keeps Ken) and Bob
    function M($id, $relationship) { return @{ memberId = $id; relationshipTypeId = $relationship } }
    function New-Form($members, $head, $destination, $name, $extra)
    {
        $form = @{ members = @($members); headMemberId = $head; destinationParishId = $destination
                   familyName = $name; homePhone = '(555) 123-4567'; email = "$tag.new$(Get-Random -Maximum 9999)$domain"; addressLine1 = '9 New Road'; city = 'Testville'; zipCode = '12345'; countryId = 1 }
        if ($extra) { foreach ($k in $extra.Keys) { $form[$k] = $extra[$k] } }
        return $form
    }
    $v = Invoke-Api $BaseUrl 'POST' 'FamilyFormation' 'SaveFamilyFormation' @{ members = @() } $tokens.staff
    $sf = Invoke-Api $BaseUrl 'POST' 'FamilyFormation' 'SaveFamilyFormation' (New-Form @((M $amy 13), (M $amy 12)) $amy $parishP "Same$tag" $null) $tokens.staff
    Add-Case 'FF-06' 'SaveFamilyFormation refusals: an empty form; the same member twice (script 895)' '400, 400' "$($v.Status), $($sf.Status)" ($v.Status -eq 400 -and $sf.Status -eq 400)

    $add = Invoke-Api $BaseUrl 'POST' 'FamilyFormation' 'SaveFamilyFormation' (New-Form @((M $amy 13), (M $bob 12)) $bob $parishP "Formed One $tag" @{ remarks = 'E2E' }) $tokens.staff
    $request1 = [int]$add.Data
    $code = Get-Scalar "SELECT Code + '|' + CAST(Status AS varchar(3)) FROM Parish.FamilyFormationRequest WHERE Id = $request1;"
    $dup = Invoke-Api $BaseUrl 'POST' 'FamilyFormation' 'SaveFamilyFormation' (New-Form @((M $amy 13), (M $dan 12)) $dan $parishP "Again $tag" $null) $tokens.staff
    Add-Case 'FF-07' 'The staff asks: FF0001 Pending Destination; Amy cannot be asked again while it is open' '201 Saved successfully.; FF0001|2; 409 A Member Already Has An Active Family Formation Or Family Transfer Request.' "$($add.Status) $($add.Message); $code; $($dup.Status) $($dup.Message)" ($add.Status -eq 201 -and $add.Message -eq 'Saved successfully.' -and $code -eq 'FF0001|2' -and $dup.Status -eq 409 -and $dup.Message -eq 'A Member Already Has An Active Family Formation Or Family Transfer Request.')

    $mine = Invoke-Api $BaseUrl 'GET' 'FamilyFormation' 'GetFamilyFormations' $null $tokens.admin '?pageNumber=1&pageSize=10&box=1'
    $det = Invoke-Api $BaseUrl 'GET' 'FamilyFormation' 'GetFamilyFormation' $null $tokens.admin "?id=$request1"
    $other = Invoke-Api $BaseUrl 'GET' 'FamilyFormation' 'GetFamilyFormation' $null $tokens.adminq "?id=$request1"
    Add-Case 'FF-08' 'The list awaiting P shows it as P''s turn; the details hold the two members and Amy heads her family; Q reads nothing' '200 1 turn; 200 2 members, Amy heads; 404' "$($mine.Status) $($mine.Data.totalCount) $(@($mine.Data.items)[0].isMyTurn); $($det.Status) $(@($det.Data.members).Count) $(@($det.Data.members | Where-Object { $_.memberId -eq $amy })[0].isHeadOfPreviousFamily); $($other.Status)" ($mine.Status -eq 200 -and $mine.Data.totalCount -eq 1 -and @($mine.Data.items)[0].isMyTurn -eq $true -and $det.Status -eq 200 -and @($det.Data.members).Count -eq 2 -and @($det.Data.members | Where-Object { $_.memberId -eq $amy })[0].isHeadOfPreviousFamily -eq $true -and $other.Status -eq 404)

    $h1 = Invoke-Api $BaseUrl 'PUT' 'FamilyFormation' 'ApproveFamilyFormation' @{ id = $request1 } $tokens.admin
    Invoke-Sql "UPDATE Parish.Family SET HeadMemberId = $ken WHERE Id = $family1;" | Out-Null
    $h2 = Invoke-Api $BaseUrl 'PUT' 'FamilyFormation' 'ApproveFamilyFormation' @{ id = $request1; note = 'E2E: blessings.' } $tokens.admin
    $done = Get-Scalar "SELECT CAST(r.Status AS varchar(3)) + '|' + LEFT(f.Code, LEN(N'$tag-N')) + '|' + CAST(f.HeadMemberId AS varchar(12)) + '|' + CAST((SELECT COUNT(*) FROM Parish.Member WHERE FamilyId = f.Id) AS varchar(3)) + '|' + CAST((SELECT IsActive FROM Parish.Family WHERE Code = N'$tag-F2') AS varchar(1)) FROM Parish.FamilyFormationRequest AS r INNER JOIN Parish.Family AS f ON f.Id = r.NewFamilyId WHERE r.Id = $request1;"
    Add-Case 'FF-09' 'Amy heads F1, which keeps Ken: refused until the head changes (F25); then approved: the new family with P''s code, Bob its head, both members in it, Bob''s empty family Inactive' "409 A Member Is Head Of A Family That Keeps Other Members: Change The Head Of That Family First.; 200; 5|$tag-N|$bob|2|0" "$($h1.Status) $($h1.Message); $($h2.Status); $done" ($h1.Status -eq 409 -and $h1.Message -eq 'A Member Is Head Of A Family That Keeps Other Members: Change The Head Of That Family First.' -and $h2.Status -eq 200 -and $done -eq "5|$tag-N|$bob|2|0")
    #endregion

    #region Two parishes: Dan (P) and Cal (Q), the new family in P; Q approves first
    $add2 = Invoke-Api $BaseUrl 'POST' 'FamilyFormation' 'SaveFamilyFormation' (New-Form @((M $dan 12), (M $cal 13)) $dan $parishP "Formed Two $tag" @{ partnerParishId = $parishQ }) $tokens.staff
    $request2 = [int]$add2.Data
    $qList = Invoke-Api $BaseUrl 'GET' 'FamilyFormation' 'GetFamilyFormations' $null $tokens.adminq '?pageNumber=1&pageSize=10&box=1'
    $early = Invoke-Api $BaseUrl 'PUT' 'FamilyFormation' 'ApproveFamilyFormation' @{ id = $request2 } $tokens.admin
    $qOk = Invoke-Api $BaseUrl 'PUT' 'FamilyFormation' 'ApproveFamilyFormation' @{ id = $request2; note = 'E2E: released.' } $tokens.adminq
    $pOk = Invoke-Api $BaseUrl 'PUT' 'FamilyFormation' 'ApproveFamilyFormation' @{ id = $request2 } $tokens.admin
    $moved = Get-Scalar "SELECT CAST(m.ParishId AS varchar(12)) + '|' + CAST(r.Status AS varchar(3)) FROM Parish.Member AS m INNER JOIN Parish.FamilyFormationRequest AS r ON r.Id = $request2 AND r.NewFamilyId = m.FamilyId WHERE m.Id = $cal;"
    Add-Case 'FF-10' 'Dan with Cal of Q: Q sees it awaiting; P cannot approve first; Q approves, then P completes and Cal moves to P' "201; 1; 409; 200; 200; $parishP|5" "$($add2.Status); $($qList.Data.totalCount); $($early.Status); $($qOk.Status); $($pOk.Status); $moved" ($add2.Status -eq 201 -and $qList.Data.totalCount -eq 1 -and $early.Status -eq 409 -and $qOk.Status -eq 200 -and $pOk.Status -eq 200 -and $moved -eq "$parishP|5")
    #endregion

    #region Reject and cancel, the History tab and the Family History
    $add3 = Invoke-Api $BaseUrl 'POST' 'FamilyFormation' 'SaveFamilyFormation' (New-Form @((M $ken 8), (M $amy 2)) $amy $parishP "Formed Three $tag" $null) $tokens.staff
    $request3 = [int]$add3.Data
    $r0 = Invoke-Api $BaseUrl 'PUT' 'FamilyFormation' 'RejectFamilyFormation' @{ id = $request3; note = '' } $tokens.admin
    $r1 = Invoke-Api $BaseUrl 'PUT' 'FamilyFormation' 'RejectFamilyFormation' @{ id = $request3; note = 'E2E: not now.' } $tokens.admin
    $add4 = Invoke-Api $BaseUrl 'POST' 'FamilyFormation' 'SaveFamilyFormation' (New-Form @((M $ken 8), (M $amy 2)) $amy $parishP "Formed Four $tag" $null) $tokens.staff
    $c1 = Invoke-Api $BaseUrl 'PUT' 'FamilyFormation' 'CancelFamilyFormation' @{ id = [int]$add4.Data } $tokens.staff
    $c2 = Invoke-Api $BaseUrl 'PUT' 'FamilyFormation' 'CancelFamilyFormation' @{ id = [int]$add4.Data } $tokens.staff
    Add-Case 'FF-11' 'Reject without a reason; with one; a new request is canceled, a second cancel is refused' '201, 400, 200, 201, 200, 409' "$($add3.Status), $($r0.Status), $($r1.Status), $($add4.Status), $($c1.Status), $($c2.Status)" ($add3.Status -eq 201 -and $r0.Status -eq 400 -and $r1.Status -eq 200 -and $add4.Status -eq 201 -and $c1.Status -eq 200 -and $c2.Status -eq 409)

    $hist = Invoke-Api $BaseUrl 'GET' 'FamilyFormation' 'GetFamilyFormations' $null $tokens.admin '?pageNumber=1&pageSize=10&box=2&status=5'
    $fh = Invoke-Api $BaseUrl 'GET' 'FamilyFormationHistory' 'GetFamilyFormationHistory' $null $tokens.admin "?familyId=$family1"
    Add-Case 'FF-12' 'The History tab lists the two completed formations; F1''s Family History lists Amy''s formation and the two Ken took part in' '200 2; 200 3' "$($hist.Status) $($hist.Data.totalCount); $($fh.Status) $(@($fh.Data).Count)" ($hist.Status -eq 200 -and $hist.Data.totalCount -eq 2 -and $fh.Status -eq 200 -and @($fh.Data).Count -eq 3)

    $one = Invoke-Api $BaseUrl 'POST' 'FamilyFormation' 'SaveFamilyFormation' (New-Form @((M $ken 1)) $ken $parishP "Formed Alone $tag" $null) $tokens.staff
    $oneDet = Invoke-Api $BaseUrl 'GET' 'FamilyFormation' 'GetFamilyFormation' $null $tokens.admin "?id=$([int]$one.Data)"
    $oneRow = @((Invoke-Api $BaseUrl 'GET' 'FamilyFormation' 'GetFamilyFormations' $null $tokens.admin "?pageNumber=1&pageSize=10&box=2&search=Alone").Data.items)[0]
    $oneCancel = Invoke-Api $BaseUrl 'PUT' 'FamilyFormation' 'CancelFamilyFormation' @{ id = [int]$one.Data } $tokens.staff
    Add-Case 'FF-13' 'One member forms a family (script 895): Ken alone is requested; the details hold one member, the list row names him; then canceled' "201; 200 1; 1 Ken; 200" "$($one.Status); $($oneDet.Status) $(@($oneDet.Data.members).Count); $($oneRow.memberCount) $($oneRow.memberNames); $($oneCancel.Status)" ($one.Status -eq 201 -and $oneDet.Status -eq 200 -and @($oneDet.Data.members).Count -eq 1 -and $oneRow.memberCount -eq 1 -and $oneRow.memberNames -like "*Ken*" -and $oneCancel.Status -eq 200)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DELETE FROM Parish.FamilyFormationLookup WHERE UserId IN (SELECT Id FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain');
DECLARE @Parishes TABLE (Id int PRIMARY KEY); INSERT INTO @Parishes (Id) SELECT p.Id FROM dbo.Parish AS p INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId WHERE d.Code IN (N'$tag', N'$tag-2');
DECLARE @Requests TABLE (Id int PRIMARY KEY); INSERT INTO @Requests (Id) SELECT Id FROM Parish.FamilyFormationRequest WHERE RequestingParishId IN (SELECT Id FROM @Parishes) OR PartnerParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.FamilyFormationHistory WHERE RequestId IN (SELECT Id FROM @Requests);
DELETE FROM Parish.FamilyFormationMember WHERE RequestId IN (SELECT Id FROM @Requests);
DELETE FROM Parish.FamilyFormationRequest WHERE Id IN (SELECT Id FROM @Requests);
DECLARE @Families TABLE (Id int PRIMARY KEY); INSERT INTO @Families (Id) SELECT Id FROM Parish.Family WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.HouseholdFamily WHERE FamilyId IN (SELECT Id FROM @Families);
DELETE FROM Parish.CodeCounter WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.Notification WHERE ParishId IN (SELECT Id FROM @Parishes);
UPDATE Parish.Family SET HeadMemberId = NULL WHERE Id IN (SELECT Id FROM @Families);
DELETE FROM Parish.FamilyMembership WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.Member WHERE FamilyId IN (SELECT Id FROM @Families);
DELETE FROM Parish.Family WHERE Id IN (SELECT Id FROM @Families);
DELETE FROM Parish.ParishSetting WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.ModuleRight WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Parish WHERE Id IN (SELECT Id FROM @Parishes);
DELETE FROM dbo.Diocese WHERE Code IN (N'$tag', N'$tag-2');
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.Member WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.Family WHERE Code LIKE N'$tag%') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'FF-99' 'Cleanup: the test dioceses, parishes, settings, accounts, families, members, requests, history, counters and notifications are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
