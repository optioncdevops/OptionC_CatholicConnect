# End-to-end checks of the family member requests of the Member Portal (script 908, owner request 2026-12-14): the Head of Family asks for a new family member
# from the Family Profile (FamilyMemberRequest controller), the request waits on New Registrations with the source Application (Registration controller), the
# approval adds the person to the head's family whatever family is sent, a rejection shows its reason to the head; against a running Parish API and the
# development database (script 908 applied).
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase16-family-member-request.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with one parish, an administrator, two parishioners (role 10) with sign-in (a head of family and his adult son;
# e-mails ending @e2e.catholicconnect.local, random passwords generated here) and two families, and removes everything it created (the registrations, the
# member the approval made and the parish's code counters with them) in the finally block. No existing row is changed.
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

# The body of a request for one person (the Add Family Member dialog).
function New-Person([string]$first, [string]$last, [string]$birth)
{
    return @{ firstName = $first; lastName = $last; dateOfBirth = $birth; gender = 1; ethnicityId = $ethnicity; relationshipTypeId = $relationship; mobile = '(555) 555-0101'; isHead = $true }
}
#endregion

$tag = "e16r$(Get-Random -Minimum 10000 -Maximum 99999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passMember = New-Password
$mail = @{ admin = "$tag.admin$domain"; head = "$tag.head$domain"; kid = "$tag.kid$domain" }
$messages = @{
    submitted = 'Request Sent Successfully. The Parish Will Review It.'
    notHead   = 'Only The Head Of Family Can Request A New Family Member.'
    exists    = 'This Person Is Already A Member Of Your Family Or Has A Waiting Request.'
    inactive  = 'The Family Is Inactive.'
    approved  = 'Registration Approved Successfully.'
    rejected  = 'Registration Rejected Successfully.'
}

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
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId, N'$($mail.admin)', @pa, N'E2E',  N'Admin',   1, 1, 0, 0, 1),
 (@DioceseId, @ParishId, N'$($mail.head)',  @pm, N'Hank', N'One$tag', 10, 1, 0, 0, 1),
 (@DioceseId, @ParishId, N'$($mail.kid)',   @pm, N'Kurt', N'One$tag', 10, 1, 0, 0, 1);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, StateId, ZipCode, CountryId) VALUES
 (@ParishId, N'$tag-F1', N'One$tag', N'5551110000', N'$tag.f1$domain', N'1 Family Road', N'Testville', @StateId, N'12345', 1),
 (@ParishId, N'$tag-F2', N'Two$tag', N'5552220000', N'$tag.f2$domain', N'2 Family Road', N'Testville', @StateId, N'12345', 1);
DECLARE @Family1 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F1'), @Family2 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F2');
-- Family one: Hank (father, head, sign-in), Kurt (adult son, sign-in), Wendy (wife). Family two: Olga.
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, Email, HasPortalAccess) VALUES
 (@ParishId, @Family1, (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.head)'), N'$tag-M1', N'Hank',  N'One$tag', '1970-01-01', 1, 1, 1,  N'5551110001', 1, N'$tag.hank$domain', 1),
 (@ParishId, @Family1, (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.kid)'),  N'$tag-M2', N'Kurt',  N'One$tag', '1995-01-01', 1, 1, 8,  N'5551110002', 1, N'$tag.kurt$domain', 1),
 (@ParishId, @Family1, NULL, N'$tag-M3', N'Wendy', N'One$tag', '1972-01-01', 0, 1, 13, N'5551110003', 1, NULL, 0),
 (@ParishId, @Family2, NULL, N'$tag-M4', N'Olga',  N'Two$tag', '1975-01-01', 0, 1, 2,  N'5552220001', 1, NULL, 0);
UPDATE Parish.Family SET HeadMemberId = (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1') WHERE Id = @Family1;
UPDATE Parish.Family SET HeadMemberId = (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M4') WHERE Id = @Family2;
SELECT CAST(@ParishId AS varchar(12)) + '|' + CAST(@Family1 AS varchar(12)) + '|' + CAST(@Family2 AS varchar(12))
     + '|' + CAST((SELECT TOP (1) Id FROM dbo.Ethnicity WHERE IsActive = 1 ORDER BY Id) AS varchar(12))
     + '|' + CAST((SELECT TOP (1) Id FROM Parish.RelationshipType WHERE IsActive = 1 ORDER BY Id) AS varchar(12));
"@
    $ids = (Get-Scalar $setup).Split('|')
    $parishId = [int]$ids[0]; $family1 = [int]$ids[1]; $family2 = [int]$ids[2]; $ethnicity = [int]$ids[3]; $relationship = [int]$ids[4]

    $tokens = @{}
    $signIns = @()
    foreach ($who in @('admin', 'head', 'kid'))
    {
        $password = if ($who -eq 'admin') { $passAdmin } else { $passMember }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'FMR-01' 'Setup: the administrator, the head of family and his son (role 10) sign in' '200 x3' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region The head's request
    $a = Invoke-Api $BaseUrl 'GET' 'FamilyMemberRequest' 'GetMyFamilyMemberRequests' $null ''
    $b = Invoke-Api $BaseUrl 'GET' 'FamilyMemberRequest' 'GetFamilyMemberRequestOptions' $null ''
    $c = Invoke-Api $BaseUrl 'POST' 'FamilyMemberRequest' 'AddMyFamilyMemberRequest' (New-Person 'Anna' "One$tag" '2020-01-15') ''
    Add-Case 'FMR-02' 'The three actions without a token' '401, 401, 401' "$($a.Status), $($b.Status), $($c.Status)" ($a.Status -eq 401 -and $b.Status -eq 401 -and $c.Status -eq 401)

    $o = Invoke-Api $BaseUrl 'GET' 'FamilyMemberRequest' 'GetFamilyMemberRequestOptions' $null $tokens.head
    Add-Case 'FMR-03' 'GetFamilyMemberRequestOptions (the head): prefixes, ethnicities, blood groups and relationship types' '200; four lists with rows' "$($o.Status); $(@($o.Data.prefixes).Count)/$(@($o.Data.ethnicities).Count)/$(@($o.Data.bloodGroups).Count)/$(@($o.Data.relationshipTypes).Count)" ($o.Status -eq 200 -and @($o.Data.prefixes).Count -gt 0 -and @($o.Data.ethnicities).Count -gt 0 -and @($o.Data.bloodGroups).Count -gt 0 -and @($o.Data.relationshipTypes).Count -gt 0)

    $e = Invoke-Api $BaseUrl 'GET' 'FamilyMemberRequest' 'GetMyFamilyMemberRequests' $null $tokens.head
    $adm = Invoke-Api $BaseUrl 'GET' 'FamilyMemberRequest' 'GetMyFamilyMemberRequests' $null $tokens.admin
    Add-Case 'FMR-04' 'GetMyFamilyMemberRequests: the head has none yet; the administrator holds no right on the Member Portal' '200, 0 rows; 403' "$($e.Status), $(@($e.Data).Count) rows; $($adm.Status)" ($e.Status -eq 200 -and @($e.Data).Count -eq 0 -and $adm.Status -eq 403)

    $kl = Invoke-Api $BaseUrl 'GET' 'FamilyMemberRequest' 'GetMyFamilyMemberRequests' $null $tokens.kid
    $ka = Invoke-Api $BaseUrl 'POST' 'FamilyMemberRequest' 'AddMyFamilyMemberRequest' (New-Person 'Anna' "One$tag" '2020-01-15') $tokens.kid
    Add-Case 'FMR-05' 'The son (not the head) can neither list nor send a request' "403 $($messages.notHead) (both)" "$($kl.Status) $($kl.Message), $($ka.Status) $($ka.Message)" ($kl.Status -eq 403 -and $kl.Message -eq $messages.notHead -and $ka.Status -eq 403 -and $ka.Message -eq $messages.notHead)

    $bad = New-Person '' "One$tag" '2999-01-01'
    $v = Invoke-Api $BaseUrl 'POST' 'FamilyMemberRequest' 'AddMyFamilyMemberRequest' $bad $tokens.head
    Add-Case 'FMR-06' 'A request without a first name and with a future date of birth' '400' "$($v.Status)" ($v.Status -eq 400)

    $ok = Invoke-Api $BaseUrl 'POST' 'FamilyMemberRequest' 'AddMyFamilyMemberRequest' (New-Person 'Anna' "One$tag" '2020-01-15') $tokens.head
    Add-Case 'FMR-07' 'The head asks for a new member (Anna)' "201 $($messages.submitted)" "$($ok.Status) $($ok.Message)" ($ok.Status -eq 201 -and $ok.Message -eq $messages.submitted)

    $again = Invoke-Api $BaseUrl 'POST' 'FamilyMemberRequest' 'AddMyFamilyMemberRequest' (New-Person 'Anna' "One$tag" '2020-01-15') $tokens.head
    $wendy = Invoke-Api $BaseUrl 'POST' 'FamilyMemberRequest' 'AddMyFamilyMemberRequest' (New-Person 'Wendy' "One$tag" '1972-01-01') $tokens.head
    Add-Case 'FMR-08' 'The same person again (a waiting request), and the wife (a member already)' "409 $($messages.exists) (both)" "$($again.Status) $($again.Message), $($wendy.Status)" ($again.Status -eq 409 -and $again.Message -eq $messages.exists -and $wendy.Status -eq 409 -and $wendy.Message -eq $messages.exists)

    $mine = Invoke-Api $BaseUrl 'GET' 'FamilyMemberRequest' 'GetMyFamilyMemberRequests' $null $tokens.head
    $anna = @($mine.Data)[0]
    Add-Case 'FMR-09' 'The head lists the request: Anna, waiting, no member id yet' '1 row; Anna, status 1, no member id' "$(@($mine.Data).Count) row; $($anna.firstName), status $($anna.status), member '$($anna.memberCode)'" (@($mine.Data).Count -eq 1 -and $anna.firstName -eq 'Anna' -and $anna.status -eq 1 -and -not $anna.memberCode)
    #endregion

    #region New Registrations
    $list = Invoke-Api $BaseUrl 'GET' 'Registration' 'GetRegistrations' $null $tokens.admin "?kind=2&status=1&pageSize=100&search=$tag"
    $row = @($list.Data.items | Where-Object { $_.id -eq $anna.id })[0]
    $src = Invoke-Api $BaseUrl 'GET' 'Registration' 'GetRegistrations' $null $tokens.admin "?kind=2&status=1&pageSize=100&search=Application"
    Add-Case 'FMR-10' 'New Registrations (Member Requests, waiting): the request is there with the source Application and family one; the search Application finds it' "200; isFromApplication true, family $tag-F1; found" "$($list.Status); isFromApplication $($row.isFromApplication), family $($row.familyCode); found $(@($src.Data.items | Where-Object { $_.id -eq $anna.id }).Count)" ($list.Status -eq 200 -and $row.isFromApplication -eq $true -and $row.familyCode -eq "$tag-F1" -and @($src.Data.items | Where-Object { $_.id -eq $anna.id }).Count -eq 1)

    $one = Invoke-Api $BaseUrl 'GET' 'Registration' 'GetRegistration' $null $tokens.admin "?id=$($anna.id)"
    Add-Case 'FMR-11' 'The View dialog: source Application, sent by the head, the family''s address' "200; True; Hank One$tag; 1 Family Road" "$($one.Status); $($one.Data.registration.isFromApplication); $($one.Data.registration.submittedByName); $($one.Data.registration.addressLine1)" ($one.Status -eq 200 -and $one.Data.registration.isFromApplication -eq $true -and $one.Data.registration.submittedByName -eq "Hank One$tag" -and $one.Data.registration.addressLine1 -eq '1 Family Road')

    $ap = Invoke-Api $BaseUrl 'PUT' 'Registration' 'ApproveRegistration' @{ id = $anna.id; familyId = $family2 } $tokens.admin
    $joined = Get-Scalar "SELECT CAST(COUNT(*) AS varchar(12)) + '|' + ISNULL(CAST(MAX(FamilyId) AS varchar(12)), '') FROM Parish.Member WHERE ParishId = $parishId AND FirstName = N'Anna';"
    Add-Case 'FMR-12' 'The approval sends family two, but the person joins the head''s family (one)' "200 $($messages.approved); 1 member in family $family1" "$($ap.Status) $($ap.Message); $joined" ($ap.Status -eq 200 -and $ap.Message -eq $messages.approved -and $joined -eq "1|$family1")

    $mine = Invoke-Api $BaseUrl 'GET' 'FamilyMemberRequest' 'GetMyFamilyMemberRequests' $null $tokens.head
    $profile = Invoke-Api $BaseUrl 'GET' 'FamilyProfile' 'GetMyFamilyProfile' $null $tokens.head
    $done = @($mine.Data | Where-Object { $_.id -eq $anna.id })[0]
    Add-Case 'FMR-13' 'The head sees the request approved with the new member id, and four members on the Family Profile' 'status 2, a member id; 4 members' "status $($done.status), member '$($done.memberCode)'; $(@($profile.Data.members).Count) members" ($done.status -eq 2 -and $done.memberCode -and @($profile.Data.members).Count -eq 4)

    $second = Invoke-Api $BaseUrl 'POST' 'FamilyMemberRequest' 'AddMyFamilyMemberRequest' (New-Person 'Bella' "One$tag" '2021-02-01') $tokens.head
    $bellaId = [int](Get-Scalar "SELECT CAST(MAX(r.Id) AS varchar(12)) FROM Parish.Registration AS r WHERE r.FamilyId = $family1 AND r.Name LIKE N'One$tag, Bella';")
    $rj = Invoke-Api $BaseUrl 'PUT' 'Registration' 'RejectRegistration' @{ id = $bellaId; reason = 'E2E: please come to the office.' } $tokens.admin
    $mine = Invoke-Api $BaseUrl 'GET' 'FamilyMemberRequest' 'GetMyFamilyMemberRequests' $null $tokens.head
    $bella = @($mine.Data | Where-Object { $_.id -eq $bellaId })[0]
    Add-Case 'FMR-14' 'A second request (Bella) is rejected: the head sees the reason, newest first' "201; 200 $($messages.rejected); status 3 with the reason, first row" "$($second.Status); $($rj.Status) $($rj.Message); status $($bella.status) '$($bella.reason)', first $(@($mine.Data)[0].id -eq $bellaId)" ($second.Status -eq 201 -and $rj.Status -eq 200 -and $rj.Message -eq $messages.rejected -and $bella.status -eq 3 -and $bella.reason -eq 'E2E: please come to the office.' -and @($mine.Data)[0].id -eq $bellaId)
    #endregion

    #region Inactive family
    Invoke-Sql "UPDATE Parish.Family SET IsActive = 0 WHERE Id = $family1;" | Out-Null
    $off = Invoke-Api $BaseUrl 'POST' 'FamilyMemberRequest' 'AddMyFamilyMemberRequest' (New-Person 'Carl' "One$tag" '2022-03-01') $tokens.head
    Invoke-Sql "UPDATE Parish.Family SET IsActive = 1 WHERE Id = $family1;" | Out-Null
    Add-Case 'FMR-15' 'An inactive family cannot ask for a member' "409 $($messages.inactive)" "$($off.Status) $($off.Message)" ($off.Status -eq 409 -and $off.Message -eq $messages.inactive)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DELETE n FROM Parish.Notification AS n INNER JOIN dbo.Parish AS p ON p.Id = n.ParishId WHERE p.DioceseId = @DioceseId;
DELETE r FROM Parish.Registration AS r INNER JOIN dbo.Parish AS p ON p.Id = r.ParishId WHERE p.DioceseId = @DioceseId;
DELETE s FROM Parish.MemberSacrament AS s INNER JOIN Parish.Member AS m ON m.Id = s.MemberId INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId WHERE p.DioceseId = @DioceseId;
UPDATE f SET f.HeadMemberId = NULL FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE m FROM Parish.Member AS m INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId WHERE p.DioceseId = @DioceseId;
DELETE f FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE c FROM Parish.CodeCounter AS c INNER JOIN dbo.Parish AS p ON p.Id = c.ParishId WHERE p.DioceseId = @DioceseId;
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.Member WHERE LastName = N'One$tag' OR LastName = N'Two$tag') + (SELECT COUNT(*) FROM Parish.Family WHERE Code LIKE N'$tag%')
     + (SELECT COUNT(*) FROM Parish.Registration WHERE Name LIKE N'One$tag,%') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'FMR-99' 'Cleanup: the test diocese, parish, accounts, families, members (the approved one too), registrations, notifications and code counters are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
