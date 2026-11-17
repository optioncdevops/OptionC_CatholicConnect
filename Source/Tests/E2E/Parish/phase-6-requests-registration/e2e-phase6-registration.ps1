# End-to-end checks of Parish phase 6 step B (the public online registration and its approval on New Registrations, P35 to P37) against a running Parish API and
# the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase6-registration.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with two parishes (the administrator of parish one is its pastor), a reader role with Read Only on New Registrations, two
# administrators and a reader with sign-in (e-mails ending @e2e.catholicconnect.local, random passwords generated here) and one family of parish two, and removes
# everything it created (registrations, families, members, notifications, counters, settings) in the finally block. No existing row is changed. The last case
# exhausts the rate limit of the public endpoints for this address for one minute.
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

function New-Person([string]$first, [string]$last, [bool]$isHead = $false, [hashtable]$changes = @{})
{
    $person = @{ firstName = $first; lastName = $last; dateOfBirth = '1982-02-02'; gender = 1; ethnicityId = 1; relationshipTypeId = 2; mobile = '5551110002';
                 bloodGroupId = 1; isHead = $isHead }
    foreach ($key in $changes.Keys) { $person[$key] = $changes[$key] }
    return $person
}

function New-MemberRegistration([string]$first, [string]$last, [hashtable]$changes = @{})
{
    # The member registration with the member's own address (P62); the profile fields are added by the caller.
    $member = New-Person $first $last $false @{ key = $key; addressLine1 = '7 Member Lane'; city = 'Town'; stateId = $stateId; zipCode = '12345'; countryId = 1 }
    foreach ($k in $changes.Keys) { $member[$k] = $changes[$k] }
    return $member
}

function New-Family([string]$key, [hashtable]$changes = @{})
{
    $family = @{ key = $key; name = "Newcomers$tag"; homePhone = '5552220000'; email = "$tag.newcomers$domain"; addressLine1 = '9 Road'; city = 'Town'; stateId = $stateId;
                 zipCode = '12345'; countryId = 1; isMailingSameAsPhysical = $true;
                 members = @((New-Person 'Paul' "Newcomers$tag" $false @{ gender = 0; email = "$tag.paul$domain"; maritalStatus = 2 }), (New-Person 'Mary' "Newcomers$tag" $true)) }
    foreach ($k in $changes.Keys) { $family[$k] = $changes[$k] }
    return $family
}
#endregion

$tag = "e6b$(Get-Random -Minimum 100000 -Maximum 999999)"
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
 (@DioceseId, @ParishId,  N'$($mail.admin)',  @pa, N'Paul', N'Pastor$tag', 1, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)', @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.reader)', @pr, N'E2E', N'Reader', @ReaderRoleId, 1, 0, 0, 1);
UPDATE dbo.Parish SET PastorId = (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.admin)') WHERE Id = @ParishId;
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @ReaderRoleId, 3, 2);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, StateId, ZipCode, CountryId) VALUES
 (@Parish2Id, N'$tag-F9', N'Far$tag', N'5559990000', N'$tag.f9$domain', N'9 Far Road', N'Otherville', @StateId, N'12346', 1);
-- The Data Acquisition lists of the member registration (P62): a study level with a program and an occupation of parish one, an occupation of parish two.
INSERT INTO Parish.StudyLevel (ParishId, Name) VALUES (@ParishId, N'Graduate $tag');
DECLARE @StudyLevelId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.Program (ParishId, StudyLevelId, Name) VALUES (@ParishId, @StudyLevelId, N'Nursing $tag');
DECLARE @ProgramId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.Occupation (ParishId, Name) VALUES (@ParishId, N'Nurse $tag');
DECLARE @OccupationId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.Occupation (ParishId, Name) VALUES (@Parish2Id, N'Far Job $tag');
DECLARE @FarOccupationId int = CAST(SCOPE_IDENTITY() AS int);
SELECT CAST(@ParishId AS varchar(12)) + '|' + CAST(@StateId AS varchar(12)) + '|' + CAST((SELECT Id FROM Parish.Family WHERE Code = N'$tag-F9') AS varchar(12))
     + '|' + CAST((SELECT TOP (1) Id FROM dbo.State WHERE CountryId <> 1 AND IsActive = 1 ORDER BY Id) AS varchar(12))
     + '|' + CAST(@StudyLevelId AS varchar(12)) + '|' + CAST(@ProgramId AS varchar(12)) + '|' + CAST(@OccupationId AS varchar(12)) + '|' + CAST(@FarOccupationId AS varchar(12));
"@
    $ids = (Get-Scalar $setup).Split('|')
    $parishId = [int]$ids[0]; $stateId = [int]$ids[1]; $farFamily = [int]$ids[2]; $foreignState = [int]$ids[3]
    $studyLevelId = [int]$ids[4]; $programId = [int]$ids[5]; $occupationId = [int]$ids[6]; $farOccupationId = [int]$ids[7]

    $tokens = @{}
    $signIns = @()
    foreach ($who in @('admin', 'admin2', 'reader'))
    {
        $password = if ($who -eq 'reader') { $passReader } else { $passAdmin }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'E6B-01' 'Setup: the two administrators and the reader (Read Only on New Registrations) sign in' '200 x3' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region E6B-02 the link
    $l0 = Invoke-Api $BaseUrl 'GET' 'Registration' 'GetRegistrationLink' $null ''
    $l1 = Invoke-Api $BaseUrl 'GET' 'Registration' 'GetRegistrationLink' $null $tokens.reader
    $l2 = Invoke-Api $BaseUrl 'GET' 'Registration' 'GetRegistrationLink' $null $tokens.reader
    $l3 = Invoke-Api $BaseUrl 'GET' 'Registration' 'GetRegistrationLink' $null $tokens.admin2
    $key = $l1.Data.registrationKey; $key2 = $l3.Data.registrationKey
    Add-Case 'E6B-02' 'GetRegistrationLink: no token; the reader (the setting row and key created, the switch off); again (the same key); the administrator of parish two (another key)' '401; 200 key, False; same; another' "$($l0.Status); $($l1.Status) $([bool]$key), $($l1.Data.isOpen); $($l2.Data.registrationKey -eq $key); $($key2 -ne $key)" ($l0.Status -eq 401 -and $l1.Status -eq 200 -and $key -and $l1.Data.isOpen -eq $false -and $l2.Data.registrationKey -eq $key -and $key2 -and $key2 -ne $key)
    #endregion

    #region E6B-03 the public page
    $f0 = Invoke-Api $BaseUrl 'GET' 'PublicRegistration' 'GetRegistrationForm' $null '' "?key=$([guid]::NewGuid())"
    $f1 = Invoke-Api $BaseUrl 'GET' 'PublicRegistration' 'GetRegistrationForm' $null '' "?key=$([guid]::Empty)"
    $f2 = Invoke-Api $BaseUrl 'GET' 'PublicRegistration' 'GetRegistrationForm' $null '' "?key=$key"
    $card = $f2.Data.parish
    $leaks = $f2.Raw.Contains("$tag.parish$domain") -or $f2.Raw.Contains('5551234567') -or $f2.Raw.Contains($mail.admin)
    Add-Case 'E6B-03' 'GetRegistrationForm without a token: an unknown key; an empty key; the key of parish one (the card with the pastor name, closed, no e-mail or phone; the lists)' '404 This Registration Link Is Not Valid.; 404; 200 E2E Parish / Paul Pastor / False / no contact / lists' "$($f0.Status) $($f0.Message); $($f1.Status); $($f2.Status) $($card.parishName) / $($card.pastorName) / $($card.isOpen) / leaks $leaks / $(@($f2.Data.countries).Count) countries, $(@($f2.Data.relationshipTypes).Count) relationships" ($f0.Status -eq 404 -and $f0.Message -eq 'This Registration Link Is Not Valid.' -and $f1.Status -eq 404 -and $f2.Status -eq 200 -and $card.parishName -eq "E2E Parish $tag" -and $card.pastorName -eq "Paul Pastor$tag" -and $card.isOpen -eq $false -and -not $leaks -and @($f2.Data.countries).Count -gt 0 -and @($f2.Data.relationshipTypes).Count -gt 0)
    #endregion

    #region E6B-04 closed, then the rules
    $c1 = Invoke-Api $BaseUrl 'POST' 'PublicRegistration' 'RegisterFamily' (New-Family $key) ''
    Invoke-Sql "UPDATE dbo.Parish SET IsMemberRegistrationEnabled = 1 WHERE Id = $parishId;" | Out-Null
    $c2 = Invoke-Api $BaseUrl 'POST' 'PublicRegistration' 'RegisterFamily' (New-Family $key @{ members = @() }) ''
    $c3 = Invoke-Api $BaseUrl 'POST' 'PublicRegistration' 'RegisterFamily' (New-Family $key @{ stateId = $foreignState; email = "$tag.state$domain" }) ''
    $c4 = Invoke-Api $BaseUrl 'POST' 'PublicRegistration' 'RegisterMember' (New-MemberRegistration 'John' "Single$tag") ''
    $c5 = Invoke-Api $BaseUrl 'POST' 'PublicRegistration' 'RegisterFamily' (New-Family $key2) ''
    Add-Case 'E6B-04' 'RegisterFamily while the switch is off; then (switch on) no member; a state of another country; RegisterMember without an e-mail; a family to parish two (its switch off)' '409 Online Registration Is Closed For This Parish.; 400; 422; 400 Email Is Required.; 409' "$($c1.Status) $($c1.Message); $($c2.Status); $($c3.Status) $($c3.Message); $($c4.Status) $($c4.Body.errors[0].errorMessage); $($c5.Status)" ($c1.Status -eq 409 -and $c1.Message -eq 'Online Registration Is Closed For This Parish.' -and $c2.Status -eq 400 -and $c3.Status -eq 422 -and $c4.Status -eq 400 -and $c4.Raw.Contains('Email Is Required.') -and $c5.Status -eq 409)
    #endregion

    #region E6B-05 the submissions
    $s1 = Invoke-Api $BaseUrl 'POST' 'PublicRegistration' 'RegisterFamily' (New-Family $key) ''
    $s2 = Invoke-Api $BaseUrl 'POST' 'PublicRegistration' 'RegisterFamily' (New-Family $key @{ name = "Again$tag" }) ''
    $s3 = Invoke-Api $BaseUrl 'POST' 'PublicRegistration' 'RegisterMember' (New-MemberRegistration 'John' "Single$tag" @{ email = "$tag.john$domain"; relationshipTypeId = 8 }) ''
    $s4 = Invoke-Api $BaseUrl 'POST' 'PublicRegistration' 'RegisterMember' (New-MemberRegistration 'Jane' "Single$tag" @{ email = "$tag.jane$domain" }) ''
    $bell = Invoke-Api $BaseUrl 'GET' 'Notification' 'GetNotificationSummary' $null $tokens.admin
    $titles = @($bell.Data.latest | ForEach-Object { $_.title })
    Add-Case 'E6B-05' 'RegisterFamily (two people, the second head): created without an id; the same e-mail again; RegisterMember John and Jane; the pastor''s bell' "201 Registration Sent Successfully. The Parish Will Contact You. / no data; 409; 201; 201; 3 unread incl. New Family Registration: Newcomers$tag -> /registrations" "$($s1.Status) $($s1.Message) / data $($s1.Data); $($s2.Status) $($s2.Message); $($s3.Status); $($s4.Status); $($bell.Data.unreadCount) unread: $($titles -join ' | ') -> $(@($bell.Data.latest)[-1].linkPath)" ($s1.Status -eq 201 -and $s1.Message -eq 'Registration Sent Successfully. The Parish Will Contact You.' -and $null -eq $s1.Data -and $s2.Status -eq 409 -and $s2.Message -eq 'A Family Or A Waiting Registration With This Email Already Exists.' -and $s3.Status -eq 201 -and $s4.Status -eq 201 -and $bell.Data.unreadCount -eq 3 -and $titles -contains "New Family Registration: Newcomers$tag" -and $titles -contains "New Member Registration: Single$tag, John" -and @($bell.Data.latest | Where-Object { $_.linkPath -ne '/registrations' }).Count -eq 0)
    #endregion

    #region E6B-06 the staff list and the detail
    $g0 = Invoke-Api $BaseUrl 'GET' 'Registration' 'GetRegistrations' $null '' '?kind=1'
    $g1 = Invoke-Api $BaseUrl 'GET' 'Registration' 'GetRegistrations' $null $tokens.reader '?kind=1&status=1'
    $g2 = Invoke-Api $BaseUrl 'GET' 'Registration' 'GetRegistrations' $null $tokens.reader '?kind=2&sortBy=name&pageSize=50'
    $g3 = Invoke-Api $BaseUrl 'GET' 'Registration' 'GetRegistrations' $null $tokens.admin2 ''
    $g4 = Invoke-Api $BaseUrl 'GET' 'Registration' 'GetRegistrations' $null $tokens.reader '?kind=3'
    $familyRow = @($g1.Data.items)[0]
    $d1 = Invoke-Api $BaseUrl 'GET' 'Registration' 'GetRegistration' $null $tokens.reader "?id=$($familyRow.id)"
    $d2 = Invoke-Api $BaseUrl 'GET' 'Registration' 'GetRegistration' $null $tokens.admin2 "?id=$($familyRow.id)"
    $people = @($d1.Data.members)
    Add-Case 'E6B-06' 'GetRegistrations: no token; the reader (families waiting); the members by name; parish two; a type 3; GetRegistration by the reader (head first, lookup names) and by parish two' "401; 200 1 row Newcomers$tag, 2 people, head Newcomers$tag, Mary; 2 rows Jane, John; 0; 400; 200 Mary (head), Paul, the state name; 404" "$($g0.Status); $($g1.Status) $($g1.Data.totalCount) row $($familyRow.name), $($familyRow.memberCount) people, head $($familyRow.headName); $($g2.Data.totalCount) rows $(@($g2.Data.items | ForEach-Object { $_.name }) -join ' / '); $($g3.Data.totalCount); $($g4.Status); $($d1.Status) $($people[0].firstName) ($($people[0].isHead)), $($people[1].firstName), $($d1.Data.registration.stateName); $($d2.Status)" ($g0.Status -eq 401 -and $g1.Status -eq 200 -and $g1.Data.totalCount -eq 1 -and $familyRow.name -eq "Newcomers$tag" -and $familyRow.memberCount -eq 2 -and $familyRow.headName -eq "Newcomers$tag, Mary" -and $g2.Data.totalCount -eq 2 -and @($g2.Data.items)[0].name -eq "Single$tag, Jane" -and $g3.Data.totalCount -eq 0 -and $g4.Status -eq 400 -and $d1.Status -eq 200 -and $people[0].firstName -eq 'Mary' -and $people[0].isHead -eq $true -and $people[1].firstName -eq 'Paul' -and $d1.Data.registration.stateName -and $d2.Status -eq 404)
    #endregion

    #region E6B-07 the approval of the family
    $a1 = Invoke-Api $BaseUrl 'PUT' 'Registration' 'ApproveRegistration' @{ id = $familyRow.id } $tokens.reader
    $a2 = Invoke-Api $BaseUrl 'PUT' 'Registration' 'ApproveRegistration' @{ id = $familyRow.id } $tokens.admin2
    $a3 = Invoke-Api $BaseUrl 'PUT' 'Registration' 'ApproveRegistration' @{ id = $familyRow.id } $tokens.admin
    $a4 = Invoke-Api $BaseUrl 'PUT' 'Registration' 'ApproveRegistration' @{ id = $familyRow.id } $tokens.admin
    $newFamily = [int]$a3.Data
    $check = Get-Scalar @"
SELECT CONCAT((SELECT COUNT(*) FROM Parish.Family WHERE Id = $newFamily AND ParishId = $parishId AND Name = N'Newcomers$tag' AND IsActive = 1), '|',
              (SELECT COUNT(*) FROM Parish.Member WHERE FamilyId = $newFamily AND UserId IS NULL AND HasPortalAccess = 0), '|',
              (SELECT m.FirstName FROM Parish.Family AS f INNER JOIN Parish.Member AS m ON m.Id = f.HeadMemberId WHERE f.Id = $newFamily), '|',
              (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email IN (N'$tag.paul$domain', N'$tag.newcomers$domain')), '|',
              (SELECT COUNT(*) FROM Parish.MemberSacrament AS s INNER JOIN Parish.Member AS m ON m.Id = s.MemberId WHERE m.FamilyId = $newFamily));
"@
    $d3 = Invoke-Api $BaseUrl 'GET' 'Registration' 'GetRegistration' $null $tokens.reader "?id=$($familyRow.id)"
    Add-Case 'E6B-07' 'ApproveRegistration of the family: the reader (Read Only); parish two; the pastor; again; the new family (2 members, Mary head, no sign-in account, sacrament rows); the detail after' '403; 404; 200 Registration Approved Successfully. with the family id; 409 This Registration Was Already Approved Or Rejected.; 1|2|Mary|0|2; approved, the decider, the family code, the member codes' "$($a1.Status); $($a2.Status); $($a3.Status) $($a3.Message) $newFamily; $($a4.Status) $($a4.Message); $check; status $($d3.Data.registration.status), $($d3.Data.registration.decidedByName), $($d3.Data.registration.familyCode), $(@($d3.Data.members | ForEach-Object { $_.memberCode }) -join ' / ')" ($a1.Status -eq 403 -and $a2.Status -eq 404 -and $a3.Status -eq 200 -and $a3.Message -eq 'Registration Approved Successfully.' -and $newFamily -gt 0 -and $a4.Status -eq 409 -and $a4.Message -eq 'This Registration Was Already Approved Or Rejected.' -and $check -eq '1|2|Mary|0|2' -and $d3.Data.registration.status -eq 2 -and $d3.Data.registration.decidedByName -eq "Paul Pastor$tag" -and $d3.Data.registration.familyCode -and @($d3.Data.members | Where-Object { -not $_.memberCode }).Count -eq 0)
    #endregion

    #region E6B-08 the member registrations: the family picker, approve, reject
    $members = @($g2.Data.items)
    $jane = $members | Where-Object { $_.name -eq "Single$tag, Jane" }; $john = $members | Where-Object { $_.name -eq "Single$tag, John" }
    $p1 = Invoke-Api $BaseUrl 'GET' 'Registration' 'SearchRegistrationFamilies' $null $tokens.reader "?search=Newcomers$tag"
    $p2 = Invoke-Api $BaseUrl 'GET' 'Registration' 'SearchRegistrationFamilies' $null $tokens.admin2 "?search=Newcomers$tag"
    $m1 = Invoke-Api $BaseUrl 'PUT' 'Registration' 'ApproveRegistration' @{ id = $john.id; familyId = $farFamily } $tokens.admin
    $m2 = Invoke-Api $BaseUrl 'PUT' 'Registration' 'ApproveRegistration' @{ id = $john.id; familyId = 0 } $tokens.admin
    $m3 = Invoke-Api $BaseUrl 'PUT' 'Registration' 'ApproveRegistration' @{ id = $john.id; familyId = $newFamily } $tokens.admin
    $joined = Get-Scalar "SELECT COUNT(*) FROM Parish.Member WHERE FamilyId = $newFamily AND FirstName = N'John' AND LastName = N'Single$tag' AND RelationshipTypeId = 8;"
    $r1 = Invoke-Api $BaseUrl 'PUT' 'Registration' 'RejectRegistration' @{ id = $jane.id; reason = '' } $tokens.admin
    $r2 = Invoke-Api $BaseUrl 'PUT' 'Registration' 'RejectRegistration' @{ id = $jane.id; reason = 'Please register with your family.' } $tokens.admin
    $r3 = Invoke-Api $BaseUrl 'PUT' 'Registration' 'RejectRegistration' @{ id = $jane.id; reason = 'Again.' } $tokens.admin
    $r4 = Invoke-Api $BaseUrl 'PUT' 'Registration' 'ApproveRegistration' @{ id = $jane.id; familyId = $newFamily } $tokens.admin
    $g5 = Invoke-Api $BaseUrl 'GET' 'Registration' 'GetRegistrations' $null $tokens.reader '?status=3'
    Add-Case 'E6B-08' 'SearchRegistrationFamilies (the reader; parish two); approve John with a family of parish two, with a family id 0, with the new family (he joins it); reject Jane without a reason, with one, again; approve her after; the rejected list' '200 1; 0; 422 The Selected Family Is Not Valid.; 400; 200 the family id, 1; 400; 200 Registration Rejected Successfully.; 409; 409; 1 with the reason' "$($p1.Status) $($p1.Data.totalCount); $($p2.Data.totalCount); $($m1.Status) $($m1.Message); $($m2.Status); $($m3.Status) $($m3.Data), $joined; $($r1.Status); $($r2.Status) $($r2.Message); $($r3.Status); $($r4.Status); $($g5.Data.totalCount) $(@($g5.Data.items)[0].reason)" ($p1.Status -eq 200 -and $p1.Data.totalCount -eq 1 -and $p2.Data.totalCount -eq 0 -and $m1.Status -eq 422 -and $m1.Message -eq 'The Selected Family Is Not Valid.' -and $m2.Status -eq 400 -and $m3.Status -eq 200 -and [int]$m3.Data -eq $newFamily -and $joined -eq '1' -and $r1.Status -eq 400 -and $r2.Status -eq 200 -and $r2.Message -eq 'Registration Rejected Successfully.' -and $r3.Status -eq 409 -and $r4.Status -eq 409 -and $g5.Data.totalCount -eq 1 -and @($g5.Data.items)[0].reason -eq 'Please register with your family.')
    #endregion

    #region E6B-10 the member registration with its address and profile, approved without a family (P61, P62)
    $f3 = Invoke-Api $BaseUrl 'GET' 'PublicRegistration' 'GetRegistrationForm' $null '' "?key=$key"
    $program = @($f3.Data.programs) | Where-Object { $_.id -eq $programId } | Select-Object -First 1
    $n1 = Invoke-Api $BaseUrl 'POST' 'PublicRegistration' 'RegisterMember' (New-Person 'Ann' "Solo$tag" $false @{ key = $key; email = "$tag.ann$domain" }) ''
    $n2 = Invoke-Api $BaseUrl 'POST' 'PublicRegistration' 'RegisterMember' (New-MemberRegistration 'Ann' "Solo$tag" @{ email = "$tag.ann$domain"; occupationId = $farOccupationId }) ''
    $n3 = Invoke-Api $BaseUrl 'POST' 'PublicRegistration' 'RegisterMember' (New-MemberRegistration 'Ann' "Solo$tag" @{ email = "$tag.ann$domain"; annualIncome = -5 }) ''
    $n4 = Invoke-Api $BaseUrl 'POST' 'PublicRegistration' 'RegisterMember' (New-MemberRegistration 'Ann' "Solo$tag" @{ email = "$tag.ann$domain"; studyLevelId = $studyLevelId; programId = $programId; occupationId = $occupationId; annualIncome = 41000.5 }) ''
    $annRow = @((Invoke-Api $BaseUrl 'GET' 'Registration' 'GetRegistrations' $null $tokens.admin "?kind=2&status=1&search=Solo$tag").Data.items)[0]
    $n5 = Invoke-Api $BaseUrl 'GET' 'Registration' 'GetRegistration' $null $tokens.admin "?id=$($annRow.id)"
    $annPerson = @($n5.Data.members)[0]
    $n6 = Invoke-Api $BaseUrl 'PUT' 'Registration' 'ApproveRegistration' @{ id = $annRow.id } $tokens.admin
    $soloFamily = [int]$n6.Data
    $solo = Get-Scalar @"
SELECT CONCAT((SELECT COUNT(*) FROM Parish.Family AS f INNER JOIN Parish.Member AS m ON m.Id = f.HeadMemberId
               WHERE f.Id = $soloFamily AND f.ParishId = $parishId AND f.Name = N'Solo$tag' AND f.AddressLine1 = N'7 Member Lane' AND f.HomePhone = N'5551110002'
                 AND f.Email = N'$tag.ann$domain' AND m.FirstName = N'Ann' AND m.FamilyId = $soloFamily AND m.StudyLevelId = $studyLevelId AND m.ProgramId = $programId
                 AND m.OccupationId = $occupationId AND m.AnnualIncome = 41000.50), '|', (SELECT COUNT(*) FROM Parish.Member WHERE FamilyId = $soloFamily));
"@
    # A member registration sent before script 099 has no address: approving it without a family is refused, choosing a family still works.
    $oldId = Get-Scalar @"
INSERT INTO Parish.Registration (ParishId, Kind, Name, HomePhone, Email) VALUES ($parishId, 2, N'Old$tag, Reg', N'5550003333', N'$tag.old$domain');
DECLARE @OldId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.RegistrationMember (RegistrationId, RowNo, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId)
VALUES (@OldId, 1, N'Reg', N'Old$tag', '1980-01-01', 0, 1, 2, N'5550003333', 1);
SELECT CAST(@OldId AS varchar(12));
"@
    $n7 = Invoke-Api $BaseUrl 'PUT' 'Registration' 'ApproveRegistration' @{ id = [int]$oldId } $tokens.admin
    $n8 = Invoke-Api $BaseUrl 'PUT' 'Registration' 'ApproveRegistration' @{ id = [int]$oldId; familyId = $soloFamily } $tokens.admin
    Add-Case 'E6B-10' 'P61 / P62: the form lists the study level, program (with its level) and occupation; RegisterMember without an address; with an occupation of parish two; a negative income; with the address and the four fields; the detail (address, profile names); approved without a family (a one-person family named after her, her address, mobile and e-mail, she is head, her profile kept); an old registration without an address approved without a family, then into her family' "1 1 1, level ok; 400 Address Line 1 Is Required.; 422; 400 Enter A Valid Annual Income.; 201; 7 Member Lane, Graduate $tag / Nursing $tag / Nurse $tag / 41000.5; 200 Registration Approved Successfully., 1|1; 422 This Registration Has No Address. Choose A Family For The Member.; 200" "$(@($f3.Data.studyLevels).Count) $(@($f3.Data.programs).Count) $(@($f3.Data.occupations).Count), level $(if ($program.studyLevelId -eq $studyLevelId) { 'ok' } else { $program.studyLevelId }); $($n1.Status) $(if ($n1.Raw -like '*Address Line 1 Is Required.*') { 'Address Line 1 Is Required.' }); $($n2.Status); $($n3.Status) $(if ($n3.Raw -like '*Enter A Valid Annual Income.*') { 'Enter A Valid Annual Income.' }); $($n4.Status); $($n5.Data.registration.addressLine1), $($annPerson.studyLevelName) / $($annPerson.programName) / $($annPerson.occupationName) / $($annPerson.annualIncome); $($n6.Status) $($n6.Message), $solo; $($n7.Status) $($n7.Message); $($n8.Status)" (@($f3.Data.studyLevels).Count -eq 1 -and @($f3.Data.programs).Count -eq 1 -and @($f3.Data.occupations).Count -eq 1 -and $program.studyLevelId -eq $studyLevelId -and $n1.Status -eq 400 -and $n1.Raw -like '*Address Line 1 Is Required.*' -and $n2.Status -eq 422 -and $n3.Status -eq 400 -and $n3.Raw -like '*Enter A Valid Annual Income.*' -and $n4.Status -eq 201 -and $n5.Data.registration.addressLine1 -eq '7 Member Lane' -and $annPerson.studyLevelName -eq "Graduate $tag" -and $annPerson.programName -eq "Nursing $tag" -and $annPerson.occupationName -eq "Nurse $tag" -and [decimal]$annPerson.annualIncome -eq 41000.5 -and $n6.Status -eq 200 -and $n6.Message -eq 'Registration Approved Successfully.' -and $soloFamily -gt 0 -and $solo -eq '1|1' -and $n7.Status -eq 422 -and $n7.Message -eq 'This Registration Has No Address. Choose A Family For The Member.' -and $n8.Status -eq 200)
    #endregion

    #region E6B-09 the rate limit of the public endpoints
    $statuses = @()
    $limited = $null
    for ($i = 0; $i -lt 30 -and -not $limited; $i++)
    {
        $x = Invoke-Api $BaseUrl 'GET' 'PublicRegistration' 'GetRegistrationForm' $null '' "?key=$key"
        $statuses += $x.Status
        if ($x.Status -eq 429) { $limited = $x }
    }
    $staffAfter = Invoke-Api $BaseUrl 'GET' 'Registration' 'GetRegistrationLink' $null $tokens.reader
    Add-Case 'E6B-09' 'The public page asked again and again from one address within a minute; a staff call after (not limited)' '429 Too Many Requests. Try Again In A Minute. after at most 20 calls in the minute; 200' "$(@($statuses | Where-Object { $_ -eq 200 }).Count) x 200 then $($limited.Status) $($limited.Message); $($staffAfter.Status)" ($null -ne $limited -and $limited.Message -eq 'Too Many Requests. Try Again In A Minute.' -and @($statuses | Where-Object { $_ -eq 200 }).Count -le 20 -and $staffAfter.Status -eq 200)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DELETE n FROM Parish.Notification AS n INNER JOIN dbo.Parish AS p ON p.Id = n.ParishId WHERE p.DioceseId = @DioceseId;
DELETE r FROM Parish.Registration AS r INNER JOIN dbo.Parish AS p ON p.Id = r.ParishId WHERE p.DioceseId = @DioceseId;
UPDATE f SET HeadMemberId = NULL FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE ms FROM Parish.MemberSacrament AS ms INNER JOIN Parish.Member AS m ON m.Id = ms.MemberId INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId WHERE p.DioceseId = @DioceseId;
DELETE m FROM Parish.Member AS m INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId WHERE p.DioceseId = @DioceseId;
DELETE f FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE c FROM Parish.CodeCounter AS c INNER JOIN dbo.Parish AS p ON p.Id = c.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.Program AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.StudyLevel AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.Occupation AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE s FROM Parish.ParishSetting AS s INNER JOIN dbo.Parish AS p ON p.Id = s.ParishId WHERE p.DioceseId = @DioceseId;
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @DioceseId;
UPDATE dbo.Parish SET PastorId = NULL WHERE DioceseId = @DioceseId;
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.Registration WHERE Name LIKE N'%$tag%') + (SELECT COUNT(*) FROM Parish.Member WHERE LastName LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.Family WHERE Name LIKE N'%$tag') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'E6B-99' 'Cleanup: the test diocese, parishes, settings, counters, role, rights, registrations, families, members, notifications and accounts are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
