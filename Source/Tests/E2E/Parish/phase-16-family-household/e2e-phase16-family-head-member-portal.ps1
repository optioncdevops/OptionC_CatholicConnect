# End-to-end checks of Parish phase 16 steps A and B (the Head of Family: candidates, change, history, report; the Member Portal: Family Profile and
# Sacramental Records) against a running Parish API and the development database (scripts 748 to 850 applied).
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase16-family-head-member-portal.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with two parishes, an administrator, a reader role with Read Only on Families, three parishioners (role 10) with
# sign-in (a head of family, his adult son, and one without a member row; e-mails ending @e2e.catholicconnect.local, random passwords generated here), two
# families in parish one and two baptisms (the son's in parish one, the father's in parish two), and removes everything it created in the finally block.
# No existing row is changed.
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

$tag = "e16$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passReader = New-Password; $passMember = New-Password
$mail = @{ admin = "$tag.admin$domain"; reader = "$tag.reader$domain"; head = "$tag.head$domain"; kid = "$tag.kid$domain"; lone = "$tag.lone$domain" }
$today = (Get-Date).ToString('yyyy-MM-dd')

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
VALUES (@DioceseId, N'$tag-2', N'E2E Old Parish $tag', N'Saint Other', '2000-01-01', '2000-01-01', N'9 Other Street', N'Otherville', @StateId, N'12346', 1, N'5559876543', N'$tag.parish2$domain');
DECLARE @Parish2Id int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E Reader $tag', 2, 0, @ParishId);
DECLARE @ReaderRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId, N'$($mail.admin)',  @pa, N'E2E',  N'Admin',  1, 1, 0, 0, 1),
 (@DioceseId, @ParishId, N'$($mail.reader)', @pr, N'E2E',  N'Reader', @ReaderRoleId, 1, 0, 0, 1),
 (@DioceseId, @ParishId, N'$($mail.head)',   @pm, N'Hank', N'One$tag', 10, 1, 0, 0, 1),
 (@DioceseId, @ParishId, N'$($mail.kid)',    @pm, N'Kurt', N'One$tag', 10, 1, 0, 0, 1),
 (@DioceseId, @ParishId, N'$($mail.lone)',   @pm, N'Lone', N'User$tag', 10, 1, 0, 0, 1);
-- The reader role: Read Only on Families (5) in parish one.
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @ReaderRoleId, 5, 2);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId) VALUES
 (@ParishId, N'$tag-F1', N'One$tag', N'5551110000', N'$tag.f1$domain', N'1 Family Road', N'Testville', N'12345', 1),
 (@ParishId, N'$tag-F2', N'Two$tag', N'5552220000', N'$tag.f2$domain', N'2 Family Road', N'Testville', N'12345', 1),
 (@Parish2Id, N'$tag-F3', N'Three$tag', N'5553330000', N'$tag.f3$domain', N'3 Family Road', N'Otherville', N'12346', 1);
DECLARE @Family1 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F1'), @Family2 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F2'),
        @Family3 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F3');
-- Family one: Hank (father, head, sign-in), Kurt (adult son, sign-in), Wendy (wife). Family two: Olga (no head). Family three (parish two): Otto.
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, Email, HasPortalAccess) VALUES
 (@ParishId,  @Family1, (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.head)'), N'$tag-M1', N'Hank',  N'One$tag',   '1970-01-01', 1, 1, 1,  N'5551110001', 1, N'$tag.hank$domain', 1),
 (@ParishId,  @Family1, (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.kid)'),  N'$tag-M2', N'Kurt',  N'One$tag',   '1995-01-01', 1, 1, 8,  N'5551110002', 1, N'$tag.kurt$domain', 1),
 (@ParishId,  @Family1, NULL, N'$tag-M3', N'Wendy', N'One$tag',   '1972-01-01', 0, 1, 13, N'5551110003', 1, N'$tag.wendy$domain', 0),
 (@ParishId,  @Family2, NULL, N'$tag-M4', N'Olga',  N'Two$tag',   '1975-01-01', 0, 1, 2,  N'5552220001', 1, NULL, 0),
 (@Parish2Id, @Family3, NULL, N'$tag-M5', N'Otto',  N'Three$tag', '1975-01-01', 1, 1, 1,  N'5553330001', 1, NULL, 0);
UPDATE Parish.Family SET HeadMemberId = (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1') WHERE Id = @Family1;
UPDATE Parish.Family SET HeadMemberId = (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M5') WHERE Id = @Family3;
-- The son was baptised in parish one, the father in parish two (the parish the family came from).
INSERT INTO Parish.Baptism (ParishId, Code, MemberId, FirstName, LastName, Gender, FatherName, MotherName, BaptismName, BaptismDate, Place, MinisterName, GodfatherName, BookNumber, BookPage, EntryNumber) VALUES
 (@ParishId,  N'$tag-B1', (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M2'), N'Kurt', N'One$tag', 1, N'Hank One', N'Wendy One', N'Kurt', '1995-03-01', N'E2E Parish $tag', N'Fr Test', N'Tom Sponsor', N'3', N'12', N'45'),
 (@Parish2Id, N'$tag-B2', (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1'), N'Hank', N'One$tag', 1, N'Old One', N'Old Two', N'Hank', '1970-03-01', N'E2E Old Parish $tag', N'Fr Old', N'Tom Sponsor', NULL, NULL, NULL);
SELECT CAST(@ParishId AS varchar(12)) + '|' + CAST(@Family1 AS varchar(12)) + '|' + CAST(@Family2 AS varchar(12)) + '|' + CAST(@Family3 AS varchar(12))
     + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1') AS varchar(12)) + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M2') AS varchar(12))
     + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M3') AS varchar(12)) + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M4') AS varchar(12))
     + '|' + CAST((SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.head)') AS varchar(12));
"@
    $ids = (Get-Scalar $setup).Split('|')
    $parishId = [int]$ids[0]; $family1 = [int]$ids[1]; $family2 = [int]$ids[2]; $family3 = [int]$ids[3]
    $hank = [int]$ids[4]; $kurt = [int]$ids[5]; $wendy = [int]$ids[6]; $olga = [int]$ids[7]; $headUserId = [int]$ids[8]

    $tokens = @{}
    $signIns = @()
    foreach ($who in @('admin', 'reader', 'head', 'kid', 'lone'))
    {
        $password = switch ($who) { 'admin' { $passAdmin } 'reader' { $passReader } default { $passMember } }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'P16-01' 'Setup: the administrator, the reader and the three parishioners (role 10) sign in' '200 x5' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region Step A: Head of Family
    $a = Invoke-Api $BaseUrl 'GET' 'FamilyProfile' 'GetMyFamilyProfile' $null ''
    $b = Invoke-Api $BaseUrl 'GET' 'FamilyHead' 'GetFamilyHeadIssues' $null ''
    Add-Case 'P16-02' 'GetMyFamilyProfile and GetFamilyHeadIssues without a token' '401, 401' "$($a.Status), $($b.Status)" ($a.Status -eq 401 -and $b.Status -eq 401)

    $c = Invoke-Api $BaseUrl 'GET' 'FamilyHead' 'GetFamilyHeadCandidates' $null $tokens.admin "?familyId=$family1"
    $cIds = @($c.Data | ForEach-Object { $_.id })
    Add-Case 'P16-03' 'GetFamilyHeadCandidates: the father (head) and the wife; never the adult son (relationship Son)' '200; 2 (Hank head, Wendy)' "$($c.Status); $($cIds.Count) ($(@($c.Data | Where-Object { $_.isHead }).Count) head)" ($c.Status -eq 200 -and $cIds.Count -eq 2 -and $cIds -contains $hank -and $cIds -contains $wendy -and -not ($cIds -contains $kurt) -and @($c.Data | Where-Object { $_.isHead -and $_.id -eq $hank }).Count -eq 1)

    $son = Invoke-Api $BaseUrl 'POST' 'FamilyHead' 'ChangeFamilyHead' @{ familyId = $family1; memberId = $kurt; effectiveOn = $today; reason = 'E2E' } $tokens.admin
    $same = Invoke-Api $BaseUrl 'POST' 'FamilyHead' 'ChangeFamilyHead' @{ familyId = $family1; memberId = $hank; effectiveOn = $today; reason = 'E2E' } $tokens.admin
    $other = Invoke-Api $BaseUrl 'POST' 'FamilyHead' 'ChangeFamilyHead' @{ familyId = $family3; memberId = $hank; effectiveOn = $today; reason = 'E2E' } $tokens.admin
    $bad = Invoke-Api $BaseUrl 'POST' 'FamilyHead' 'ChangeFamilyHead' @{ familyId = $family1; memberId = $wendy; effectiveOn = '2999-01-01'; reason = '' } $tokens.admin
    Add-Case 'P16-04' 'ChangeFamilyHead refusals: the adult son, the current head, a family of another parish, a future date with no reason' '422 The Selected Member Is Not Eligible To Be The Head Of The Family., 422 The Selected Member Is Already The Head Of The Family., 404, 400' "$($son.Status) $($son.Message), $($same.Status) $($same.Message), $($other.Status), $($bad.Status)" ($son.Status -eq 422 -and $son.Message -eq 'The Selected Member Is Not Eligible To Be The Head Of The Family.' -and $same.Status -eq 422 -and $same.Message -eq 'The Selected Member Is Already The Head Of The Family.' -and $other.Status -eq 404 -and $bad.Status -eq 400)

    $rw = Invoke-Api $BaseUrl 'POST' 'FamilyHead' 'ChangeFamilyHead' @{ familyId = $family1; memberId = $wendy; effectiveOn = $today; reason = 'E2E' } $tokens.reader
    $rh = Invoke-Api $BaseUrl 'GET' 'FamilyHead' 'GetFamilyHeadHistory' $null $tokens.reader "?familyId=$family1"
    $mw = Invoke-Api $BaseUrl 'POST' 'FamilyHead' 'ChangeFamilyHead' @{ familyId = $family1; memberId = $wendy; effectiveOn = $today; reason = 'E2E' } $tokens.kid
    Add-Case 'P16-05' 'The reader (Read Only on Families) cannot change the head but reads the history; a parishioner holds no right on Families' '403, 200, 403' "$($rw.Status), $($rh.Status), $($mw.Status)" ($rw.Status -eq 403 -and $rh.Status -eq 200 -and $mw.Status -eq 403)

    $ok = Invoke-Api $BaseUrl 'POST' 'FamilyHead' 'ChangeFamilyHead' @{ familyId = $family1; memberId = $wendy; effectiveOn = $today; reason = 'E2E: the father works abroad.' } $tokens.admin
    $h = Invoke-Api $BaseUrl 'GET' 'FamilyHead' 'GetFamilyHeadHistory' $null $tokens.admin "?familyId=$family1"
    $top = @($h.Data)[0]
    $note = Get-Scalar "SELECT CAST(COUNT(*) AS varchar(12)) FROM Parish.Notification WHERE ToUserId = $headUserId AND Title LIKE N'Head Of Family Changed:%';"
    Add-Case 'P16-06' 'ChangeFamilyHead makes the wife the head: the history''s latest row is Source 1 with the reason; the previous head (with sign-in) is notified' '200 Updated successfully.; Wendy, previous Hank, Source 1, the reason; 1 notification' "$($ok.Status) $($ok.Message); new $($top.newMemberId), previous $($top.previousMemberId), source $($top.source), '$($top.reason)'; $note notification" ($ok.Status -eq 200 -and $ok.Message -eq 'Updated successfully.' -and $top.newMemberId -eq $wendy -and $top.previousMemberId -eq $hank -and $top.source -eq 1 -and $top.reason -eq 'E2E: the father works abroad.' -and $note -eq '1')

    $back = Invoke-Api $BaseUrl 'POST' 'FamilyHead' 'ChangeFamilyHead' @{ familyId = $family1; memberId = $hank; effectiveOn = $today; reason = 'E2E: back.' } $tokens.admin
    $i = Invoke-Api $BaseUrl 'GET' 'FamilyHead' 'GetFamilyHeadIssues' $null $tokens.admin '?pageSize=100'
    $i1 = Invoke-Api $BaseUrl 'GET' 'FamilyHead' 'GetFamilyHeadIssues' $null $tokens.admin '?issueType=1&pageSize=100'
    $i9 = Invoke-Api $BaseUrl 'GET' 'FamilyHead' 'GetFamilyHeadIssues' $null $tokens.admin '?issueType=9'
    $issueIds = @($i.Data.items | ForEach-Object { $_.id })
    Add-Case 'P16-07' 'The head goes back to the father; the report lists family two (no head) and never family one; the issue filter; an unknown issue' '200; family two issue 1, not family one; family two in issue 1; 400' "$($back.Status); two=$($issueIds -contains $family2) one=$($issueIds -contains $family1); $(@($i1.Data.items | Where-Object { $_.id -eq $family2 }).Count); $($i9.Status)" ($back.Status -eq 200 -and $issueIds -contains $family2 -and -not ($issueIds -contains $family1) -and @($i1.Data.items | Where-Object { $_.id -eq $family2 -and $_.issueType -eq 1 }).Count -eq 1 -and $i9.Status -eq 400)
    #endregion

    #region Step B: Member Portal
    $p = Invoke-Api $BaseUrl 'GET' 'FamilyProfile' 'GetMyFamilyProfile' $null $tokens.kid
    $self = @($p.Data.members | Where-Object { $_.isSelf })[0]
    $father = @($p.Data.members | Where-Object { $_.id -eq $hank })[0]
    Add-Case 'P16-08' 'GetMyFamilyProfile (the son): his family, three members, his own contact details, never his father''s e-mail, mobile or date of birth (F16)' "200; $tag-F1, 3 members, head Hank; own e-mail; father's e-mail, mobile, birth date null" "$($p.Status); $($p.Data.family.code), $(@($p.Data.members).Count) members, head $($p.Data.family.headMemberId); own '$($self.email)'; father '$($father.email)' '$($father.mobile)' '$($father.dateOfBirth)'" ($p.Status -eq 200 -and $p.Data.family.code -eq "$tag-F1" -and @($p.Data.members).Count -eq 3 -and $p.Data.family.headMemberId -eq $hank -and $self.email -eq "$tag.kurt$domain" -and $null -eq $father.email -and $null -eq $father.mobile -and $null -eq $father.dateOfBirth)

    $lone = Invoke-Api $BaseUrl 'GET' 'FamilyProfile' 'GetMyFamilyProfile' $null $tokens.lone
    $lr = Invoke-Api $BaseUrl 'GET' 'SacramentalRecord' 'GetMySacramentalRecordMembers' $null $tokens.lone
    $adm = Invoke-Api $BaseUrl 'GET' 'FamilyProfile' 'GetMyFamilyProfile' $null $tokens.admin
    Add-Case 'P16-09' 'A parishioner without a member row; the administrator holds no right on the Member Portal pages' '404 Your Account Is Not Linked To A Member Of The Parish. (both); 403' "$($lone.Status) $($lone.Message), $($lr.Status); $($adm.Status)" ($lone.Status -eq 404 -and $lone.Message -eq 'Your Account Is Not Linked To A Member Of The Parish.' -and $lr.Status -eq 404 -and $adm.Status -eq 403)

    $km = Invoke-Api $BaseUrl 'GET' 'SacramentalRecord' 'GetMySacramentalRecordMembers' $null $tokens.kid
    $kr = Invoke-Api $BaseUrl 'GET' 'SacramentalRecord' 'GetMySacramentalRecords' $null $tokens.kid
    $kf = Invoke-Api $BaseUrl 'GET' 'SacramentalRecord' 'GetMySacramentalRecords' $null $tokens.kid "?memberId=$hank"
    $krow = @($kr.Data)[0]
    Add-Case 'P16-10' 'The son (not the head): himself only; his own baptism with its register reference; his father''s records are not reachable through the filter (F4)' '1 member; 1 record (Baptism, Book 3, Page 12, Entry 45); 0' "$(@($km.Data).Count) member; $(@($kr.Data).Count) record (kind $($krow.kind), $($krow.bookNumber)/$($krow.bookPage)/$($krow.entryNumber)); $(@($kf.Data).Count)" ($km.Status -eq 200 -and @($km.Data).Count -eq 1 -and @($km.Data)[0].id -eq $kurt -and $kr.Status -eq 200 -and @($kr.Data).Count -eq 1 -and $krow.kind -eq 1 -and $krow.memberId -eq $kurt -and $krow.bookNumber -eq '3' -and $kf.Status -eq 200 -and @($kf.Data).Count -eq 0)

    $hm = Invoke-Api $BaseUrl 'GET' 'SacramentalRecord' 'GetMySacramentalRecordMembers' $null $tokens.head
    $hr = Invoke-Api $BaseUrl 'GET' 'SacramentalRecord' 'GetMySacramentalRecords' $null $tokens.head
    $ho = Invoke-Api $BaseUrl 'GET' 'SacramentalRecord' 'GetMySacramentalRecords' $null $tokens.head "?memberId=$olga"
    $hz = Invoke-Api $BaseUrl 'GET' 'SacramentalRecord' 'GetMySacramentalRecords' $null $tokens.head '?memberId=0'
    $old = @($hr.Data | Where-Object { $_.memberId -eq $hank })[0]
    Add-Case 'P16-11' 'The head: the three members; both baptisms, his own registered in the old parish; another family''s member gives nothing; member 0 is refused' "3 members; 2 records, Hank's from E2E Old Parish $tag; 0; 400" "$(@($hm.Data).Count) members; $(@($hr.Data).Count) records, Hank's from '$($old.parishName)'; $(@($ho.Data).Count); $($hz.Status)" ($hm.Status -eq 200 -and @($hm.Data).Count -eq 3 -and $hr.Status -eq 200 -and @($hr.Data).Count -eq 2 -and $old.parishName -eq "E2E Old Parish $tag" -and $ho.Status -eq 200 -and @($ho.Data).Count -eq 0 -and $hz.Status -eq 400)

    Invoke-Sql "INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES ($parishId, 10, 5, 1);" | Out-Null
    $grant = Invoke-Api $BaseUrl 'POST' 'FamilyHead' 'ChangeFamilyHead' @{ familyId = $family1; memberId = $wendy; effectiveOn = $today; reason = 'E2E' } $tokens.kid
    $stay = Get-Scalar "SELECT CAST(HeadMemberId AS varchar(12)) FROM Parish.Family WHERE Id = $family1;"
    Add-Case 'P16-12' 'Even with Read/Write on Families granted to role 10 by the parish, a parishioner cannot change a head (security review of step A)' "403 Forbidden; the head stays Hank" "$($grant.Status); head $stay" ($grant.Status -eq 403 -and $stay -eq "$hank")
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DELETE n FROM Parish.Notification AS n INNER JOIN dbo.Parish AS p ON p.Id = n.ParishId WHERE p.DioceseId = @DioceseId;
DELETE b FROM Parish.Baptism AS b INNER JOIN dbo.Parish AS p ON p.Id = b.ParishId WHERE p.DioceseId = @DioceseId;
UPDATE f SET f.HeadMemberId = NULL FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE m FROM Parish.Member AS m INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId WHERE p.DioceseId = @DioceseId;
DELETE f FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @DioceseId;
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.Member WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.Family WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.Baptism WHERE Code LIKE N'$tag%') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'P16-99' 'Cleanup: the test diocese, parishes, role, rights, accounts, families, members (their head and membership history with them), baptisms and notifications are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
