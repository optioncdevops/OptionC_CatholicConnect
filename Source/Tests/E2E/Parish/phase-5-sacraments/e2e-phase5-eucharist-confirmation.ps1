# End-to-end checks of Parish phase 5 step B (the Holy Eucharist and Confirmation registers, the baptism rule of P31 and the baptism delete rule) against a running
# Parish API and the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase5-eucharist-confirmation.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with two parishes (parish one with a pastor), a reader role with Read Only on Holy Eucharist and Confirmation, Read Only on
# both for the parishioner role 10 of parish one, two administrators, a reader, a pastor and a parishioner with sign-in (e-mails ending @e2e.catholicconnect.local,
# random passwords generated here), three families with four members in parish one (Zack baptised by an entry, Xena baptised on the member profile only, Nate not
# baptised) and one member in parish two, and removes everything it created in the finally block. No existing row is changed.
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

function New-Eucharist([hashtable]$changes = @{})
{
    $entry = @{ firstName = 'Visitor'; lastName = "Guest$tag"; eucharistDate = '2023-05-06'; place = "E2E Parish $tag"; ministerName = "Paul Pastor$tag" }
    foreach ($key in $changes.Keys) { $entry[$key] = $changes[$key] }
    return $entry
}

function New-Confirmation([hashtable]$changes = @{})
{
    $entry = @{ firstName = 'Visitor'; lastName = "Guest$tag"; confirmationDate = '2024-06-09'; place = "E2E Parish $tag"; ministerName = 'Bishop Test' }
    foreach ($key in $changes.Keys) { $entry[$key] = $changes[$key] }
    return $entry
}
#endregion

$tag = "e5c$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passReader = New-Password; $passMember = New-Password
$mail = @{ admin = "$tag.admin$domain"; admin2 = "$tag.admin2$domain"; reader = "$tag.reader$domain"; pastor = "$tag.pastor$domain"; member = "$tag.member$domain" }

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
 (@DioceseId, @ParishId,  N'$($mail.admin)',  @pa, N'E2E', N'Admin',  1, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)', @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.reader)', @pr, N'E2E', N'Reader', @ReaderRoleId, 1, 0, 0, 1),
 (@DioceseId, NULL,       N'$($mail.pastor)', @pa, N'Paul', N'Pastor$tag', 6, 1, 0, 0, 0),
 (@DioceseId, @ParishId,  N'$($mail.member)', @pm, N'Zoe', N'Zed$tag', 10, 1, 0, 0, 1);
UPDATE dbo.Parish SET PastorId = (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.pastor)') WHERE Id = @ParishId;
-- The reader role and the parishioner role 10: Read Only on Holy Eucharist (10) and Confirmation (11) in parish one.
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @ReaderRoleId, 10, 2), (@ParishId, @ReaderRoleId, 11, 2), (@ParishId, 10, 10, 2), (@ParishId, 10, 11, 2);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId) VALUES
 (@ParishId,  N'$tag-F1', N'Zed$tag', N'5551110000', N'$tag.f1$domain', N'1 Family Road', N'Testville', N'12345', 1),
 (@ParishId,  N'$tag-F3', N'Xan$tag', N'5553330000', N'$tag.f3$domain', N'3 Family Road', N'Testville', N'12345', 1),
 (@Parish2Id, N'$tag-F2', N'Yod$tag', N'5552220000', N'$tag.f2$domain', N'2 Family Road', N'Otherville', N'12346', 1);
DECLARE @Family1 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F1'), @Family2 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F2'),
        @Family3 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F3');
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, HasPortalAccess) VALUES
 (@ParishId,  @Family1, (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.member)'), N'$tag-M1', N'Zoe', N'Zed$tag', '1980-01-01', 1, 1, 1, N'5551110001', 1, 1),
 (@ParishId,  @Family1, NULL, N'$tag-M3', N'Zack', N'Zed$tag', '2014-07-09', 0, 1, 1, N'5551110003', 1, 0),
 (@ParishId,  @Family1, NULL, N'$tag-M5', N'Nate', N'Zed$tag', '2015-03-01', 0, 1, 1, N'5551110005', 1, 0),
 (@ParishId,  @Family3, NULL, N'$tag-M4', N'Xena', N'Xan$tag', '2013-02-03', 1, 1, 1, N'5553330001', 1, 0),
 (@Parish2Id, @Family2, NULL, N'$tag-M2', N'Yuri', N'Yod$tag', '1981-01-01', 0, 1, 1, N'5552220001', 1, 0);
-- Zoe, the parishioner with sign-in, is the head of family Zed: since script 849 (phase 16 step B, F4) only the head sees the family's entries.
UPDATE Parish.Family SET HeadMemberId = (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1') WHERE Id = @Family1;
-- Xena was baptised elsewhere: only the member profile summary holds the date (P31 accepts it).
INSERT INTO Parish.MemberSacrament (MemberId, BaptismDate, BaptismPlace, BaptismParish) VALUES ((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M4'), '2013-03-10', N'Far Chapel', N'Far Parish');
SELECT CAST(@ParishId AS varchar(12)) + '|' + CAST(@Parish2Id AS varchar(12)) + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1') AS varchar(12))
     + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M2') AS varchar(12)) + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M3') AS varchar(12))
     + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M4') AS varchar(12)) + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M5') AS varchar(12));
"@
    $ids = (Get-Scalar $setup).Split('|')
    $parishId = [int]$ids[0]; $member2 = [int]$ids[3]; $zackMember = [int]$ids[4]; $xenaMember = [int]$ids[5]; $nateMember = [int]$ids[6]

    $tokens = @{}
    $signIns = @()
    foreach ($who in @('admin', 'admin2', 'reader', 'member'))
    {
        $password = switch ($who) { 'reader' { $passReader } 'member' { $passMember } default { $passAdmin } }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    $zackBaptism = @{ memberId = $zackMember; firstName = 'Zack'; lastName = "Zed$tag"; gender = 0; dateOfBirth = '2014-07-09'; fatherName = 'Adam Zed'; motherName = "Zoe Zed$tag";
                      baptismName = 'Zachary'; baptismDate = '2014-08-17'; place = "E2E Parish $tag"; ministerName = "Paul Pastor$tag"; godfatherName = 'Tom Sponsor' }
    $bz = Invoke-Api $BaseUrl 'POST' 'Baptism' 'SaveBaptism' $zackBaptism $tokens.admin
    $zackBaptismId = [int]$bz.Data
    Add-Case 'E5B-01' 'Setup: the two administrators, the reader and the parishioner (role 10) sign in; the baptism of Zack is entered' '200 x4; 201' "$($signIns -join ', '); $($bz.Status)" ((@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0) -and $bz.Status -eq 201)
    #endregion

    #region Access, defaults and the member prefill
    $r = Invoke-Api $BaseUrl 'GET' 'Eucharist' 'GetEucharists' $null ''
    $c = Invoke-Api $BaseUrl 'GET' 'Confirmation' 'GetConfirmationCertificate' $null '' '?id=1'
    $o = Invoke-Api $BaseUrl 'GET' 'Eucharist' 'GetEucharistOptions' $null $tokens.admin
    $oc = Invoke-Api $BaseUrl 'GET' 'Confirmation' 'GetConfirmationOptions' $null $tokens.admin
    $g = Invoke-Api $BaseUrl 'GET' 'Eucharist' 'GetEucharistMember' $null $tokens.admin "?memberId=$zackMember"
    $gx = Invoke-Api $BaseUrl 'GET' 'Confirmation' 'GetConfirmationMember' $null $tokens.admin "?memberId=$xenaMember"
    $ps = Invoke-Api $BaseUrl 'GET' 'Confirmation' 'SearchConfirmationMembers' $null $tokens.member "?search=Zed$tag"
    Add-Case 'E5B-02' 'No token on GetEucharists and GetConfirmationCertificate; the defaults of both forms; the prefill of Zack (parents from his baptism) and of Xena (the profile date); the parishioner searches' "401, 401; automatic, the parish name, Paul Pastor$tag (x2); Adam Zed / Zoe Zed$tag, baptism 2014-08-17; Xena baptism 2013-03-10 Far Chapel, no entry; 403" "$($r.Status), $($c.Status); $($o.Data.isAutomaticCode) $($o.Data.parishName) $($o.Data.pastorName) / $($oc.Data.isAutomaticCode) $($oc.Data.pastorName); $($g.Data.fatherName) / $($g.Data.motherName), baptism $($g.Data.baptismDate); Xena baptism $($gx.Data.baptismDate) $($gx.Data.baptismPlace), entry '$($gx.Data.baptismId)'; $($ps.Status)" ($r.Status -eq 401 -and $c.Status -eq 401 -and $o.Data.isAutomaticCode -eq $true -and $o.Data.parishName -eq "E2E Parish $tag" -and $o.Data.pastorName -eq "Paul Pastor$tag" -and $oc.Data.isAutomaticCode -eq $true -and $oc.Data.pastorName -eq "Paul Pastor$tag" -and $g.Data.fatherName -eq 'Adam Zed' -and $g.Data.motherName -eq "Zoe Zed$tag" -and ([string]$g.Data.baptismDate).StartsWith('2014-08-17') -and ([string]$gx.Data.baptismDate).StartsWith('2013-03-10') -and $gx.Data.baptismPlace -eq 'Far Chapel' -and $null -eq $gx.Data.baptismId -and $ps.Status -eq 403)
    #endregion

    #region Eucharist saves and the baptism rule
    $zackEucharist = New-Eucharist @{ memberId = $zackMember; firstName = 'Zack'; lastName = "Zed$tag"; fatherName = 'Adam Zed'; motherName = "Zoe Zed$tag"; eucharistDate = '2025-05-04'; reconciliationDate = '2025-04-12'; bookNumber = '2'; bookPage = '9'; entryNumber = '5' }
    $e1 = Invoke-Api $BaseUrl 'POST' 'Eucharist' 'SaveEucharist' $zackEucharist $tokens.admin
    $zackEucharistId = [int]$e1.Data
    $e2 = Invoke-Api $BaseUrl 'POST' 'Eucharist' 'SaveEucharist' $zackEucharist $tokens.admin
    $e3 = Invoke-Api $BaseUrl 'POST' 'Eucharist' 'SaveEucharist' (New-Eucharist @{ memberId = $nateMember; firstName = 'Nate'; lastName = "Zed$tag" }) $tokens.admin
    $e4 = Invoke-Api $BaseUrl 'POST' 'Eucharist' 'SaveEucharist' (New-Eucharist @{ memberId = $xenaMember; firstName = 'Xena'; lastName = "Xan$tag"; eucharistDate = '2024-05-05' }) $tokens.admin
    $xenaEucharistId = [int]$e4.Data
    $e5 = Invoke-Api $BaseUrl 'POST' 'Eucharist' 'SaveEucharist' (New-Eucharist) $tokens.reader
    $e6 = Invoke-Api $BaseUrl 'POST' 'Eucharist' 'SaveEucharist' (New-Eucharist @{ reconciliationDate = '2023-06-01' }) $tokens.admin
    $e7 = Invoke-Api $BaseUrl 'POST' 'Eucharist' 'SaveEucharist' (New-Eucharist @{ memberId = $member2 }) $tokens.admin
    $code = Get-Scalar "SELECT Code FROM Parish.Eucharist WHERE Id = $zackEucharistId;"
    Add-Case 'E5B-03' 'SaveEucharist: Zack (baptised by an entry); Zack again; Nate (no baptism); Xena (the profile date); the reader saves; the reconciliation after the eucharist; a member of parish two' '201 Saved successfully. code 1; 409 This Member Already Has A Holy Eucharist Entry.; 422 This Member Has No Baptism Entry Or Baptism Date.; 201; 403; 400 Date Of Reconciliation Cannot Be After The Date Of Holy Eucharist.; 422' "$($e1.Status) $($e1.Message) code $code; $($e2.Status) $($e2.Message); $($e3.Status) $($e3.Message); $($e4.Status); $($e5.Status); $($e6.Status); $($e7.Status)" ($e1.Status -eq 201 -and $e1.Message -eq 'Saved successfully.' -and $code -eq '1' -and $e2.Status -eq 409 -and $e2.Message -eq 'This Member Already Has A Holy Eucharist Entry.' -and $e3.Status -eq 422 -and $e3.Message -eq 'This Member Has No Baptism Entry Or Baptism Date.' -and $e4.Status -eq 201 -and $e5.Status -eq 403 -and $e6.Status -eq 400 -and $e6.Raw -like '*Date Of Reconciliation Cannot Be After The Date Of Holy Eucharist.*' -and $e7.Status -eq 422)
    #endregion

    #region Confirmation saves and codes
    $zackConfirmation = New-Confirmation @{ memberId = $zackMember; firstName = 'Zack'; lastName = "Zed$tag"; fatherName = 'Adam Zed'; motherName = "Zoe Zed$tag"; confirmationName = 'Michael'; sponsorName = 'Tom Sponsor'; confirmationDate = '2026-05-10' }
    $c1 = Invoke-Api $BaseUrl 'POST' 'Confirmation' 'SaveConfirmation' $zackConfirmation $tokens.admin
    $zackConfirmationId = [int]$c1.Data
    $c2 = Invoke-Api $BaseUrl 'POST' 'Confirmation' 'SaveConfirmation' (New-Confirmation @{ memberId = $nateMember; firstName = 'Nate'; lastName = "Zed$tag" }) $tokens.admin
    $c3 = Invoke-Api $BaseUrl 'POST' 'Confirmation' 'SaveConfirmation' (New-Confirmation) $tokens.admin
    $c4 = Invoke-Api $BaseUrl 'POST' 'Confirmation' 'SaveConfirmation' $zackConfirmation $tokens.admin
    Invoke-Sql "INSERT INTO Parish.ParishSetting (ParishId, IsAutomaticCode, EucharistCodePrefix) VALUES ($parishId, 1, N'E');" | Out-Null
    $v = Invoke-Api $BaseUrl 'POST' 'Eucharist' 'SaveEucharist' (New-Eucharist @{ code = 'IGNORED' }) $tokens.admin
    $visitorEucharistId = [int]$v.Data
    Invoke-Sql "UPDATE Parish.ParishSetting SET IsAutomaticCode = 0 WHERE ParishId = $parishId;" | Out-Null
    $m1 = Invoke-Api $BaseUrl 'POST' 'Eucharist' 'SaveEucharist' (New-Eucharist @{ firstName = 'Manual' }) $tokens.admin
    $m2 = Invoke-Api $BaseUrl 'POST' 'Eucharist' 'SaveEucharist' (New-Eucharist @{ firstName = 'Manual'; code = 'E3' }) $tokens.admin
    $m3 = Invoke-Api $BaseUrl 'POST' 'Eucharist' 'SaveEucharist' (New-Eucharist @{ firstName = 'Manual'; eucharistDate = '2022-05-07'; code = "MAN-$tag".Substring(0, 12) }) $tokens.admin
    Invoke-Sql "UPDATE Parish.ParishSetting SET IsAutomaticCode = 1 WHERE ParishId = $parishId;" | Out-Null
    $ccodes = Get-Scalar "SELECT STRING_AGG(Code, ',') WITHIN GROUP (ORDER BY Id) FROM Parish.Confirmation WHERE ParishId = $parishId;"
    $ecodes = Get-Scalar "SELECT STRING_AGG(Code, ',') WITHIN GROUP (ORDER BY Id) FROM Parish.Eucharist WHERE ParishId = $parishId;"
    Add-Case 'E5B-04' 'SaveConfirmation: Zack; Nate (no baptism); a non-member; Zack again. Eucharist codes: prefix E (E3, a typed code ignored); the parish types its codes: none, E3, a new code' '201; 422 This Member Has No Baptism Entry Or Baptism Date.; 201; 409 This Member Already Has A Confirmation Entry.; confirmation codes 1,2; 201; 422 Eucharist Id Is Required.; 409 A Holy Eucharist Entry With This Id Already Exists.; 201; eucharist codes 1,2,E3,MAN-...' "$($c1.Status); $($c2.Status) $($c2.Message); $($c3.Status); $($c4.Status) $($c4.Message); confirmation codes $ccodes; $($v.Status); $($m1.Status) $($m1.Message); $($m2.Status) $($m2.Message); $($m3.Status); eucharist codes $ecodes" ($c1.Status -eq 201 -and $c2.Status -eq 422 -and $c2.Message -eq 'This Member Has No Baptism Entry Or Baptism Date.' -and $c3.Status -eq 201 -and $c4.Status -eq 409 -and $c4.Message -eq 'This Member Already Has A Confirmation Entry.' -and $ccodes -eq '1,2' -and $v.Status -eq 201 -and $m1.Status -eq 422 -and $m1.Message -eq 'Eucharist Id Is Required.' -and $m2.Status -eq 409 -and $m2.Message -eq 'A Holy Eucharist Entry With This Id Already Exists.' -and $m3.Status -eq 201 -and $ecodes -like '1,2,E3,MAN-*')
    #endregion

    #region Read, update and the baptism rules
    $gc = Invoke-Api $BaseUrl 'GET' 'Confirmation' 'GetConfirmation' $null $tokens.admin "?id=$zackConfirmationId"
    $ge = Invoke-Api $BaseUrl 'GET' 'Eucharist' 'GetEucharist' $null $tokens.admin "?id=$zackEucharistId"
    $u = Invoke-Api $BaseUrl 'PUT' 'Eucharist' 'UpdateEucharist' ($zackEucharist + @{ id = $zackEucharistId; code = 'CHANGED'; remarks = 'First communion class.' }) $tokens.admin
    $ge2 = Invoke-Api $BaseUrl 'GET' 'Eucharist' 'GetEucharist' $null $tokens.admin "?id=$zackEucharistId"
    $un = Invoke-Api $BaseUrl 'PUT' 'Eucharist' 'UpdateEucharist' ((New-Eucharist @{ memberId = $nateMember; firstName = 'Nate'; lastName = "Zed$tag" }) + @{ id = $visitorEucharistId }) $tokens.admin
    Add-Case 'E5B-05' 'GetConfirmation of Zack (his baptism: Zachary, 2014-08-17, the parish); GetEucharist (member code, book references); UpdateEucharist adds remarks (the code stays); the visitor entry moved to Nate (no baptism)' "200 Michael, Tom Sponsor, baptism Zachary 2014-08-17 E2E Parish $tag; 200 $tag-M3 2/9/5 reconciliation 2025-04-12; 200 Updated successfully.; code 1, First communion class.; 422" "$($gc.Status) $($gc.Data.confirmationName), $($gc.Data.sponsorName), baptism $($gc.Data.baptismName) $($gc.Data.baptismDate) $($gc.Data.baptismParishName); $($ge.Status) $($ge.Data.memberCode) $($ge.Data.bookNumber)/$($ge.Data.bookPage)/$($ge.Data.entryNumber) reconciliation $($ge.Data.reconciliationDate); $($u.Status) $($u.Message); code $($ge2.Data.code), $($ge2.Data.remarks); $($un.Status)" ($gc.Status -eq 200 -and $gc.Data.confirmationName -eq 'Michael' -and $gc.Data.sponsorName -eq 'Tom Sponsor' -and $gc.Data.baptismName -eq 'Zachary' -and ([string]$gc.Data.baptismDate).StartsWith('2014-08-17') -and $gc.Data.baptismParishName -eq "E2E Parish $tag" -and $ge.Data.memberCode -eq "$tag-M3" -and $ge.Data.bookPage -eq '9' -and ([string]$ge.Data.reconciliationDate).StartsWith('2025-04-12') -and $u.Status -eq 200 -and $u.Message -eq 'Updated successfully.' -and $ge2.Data.code -eq '1' -and $ge2.Data.remarks -eq 'First communion class.' -and $un.Status -eq 422)

    $bd = Invoke-Api $BaseUrl 'DELETE' 'Baptism' 'DeleteBaptism' $null $tokens.admin "?id=$zackBaptismId"
    $unlinked = $zackBaptism.Clone(); $unlinked['memberId'] = $null; $unlinked['id'] = $zackBaptismId
    $bu = Invoke-Api $BaseUrl 'PUT' 'Baptism' 'UpdateBaptism' $unlinked $tokens.admin
    $bk = Invoke-Api $BaseUrl 'PUT' 'Baptism' 'UpdateBaptism' ($zackBaptism + @{ id = $zackBaptismId; notations = 'First communion 2025.' }) $tokens.admin
    Add-Case 'E5B-06' 'The baptism of Zack, who has a eucharist and a confirmation: delete; unlink the member; an update that keeps the member' '409 This Baptism Cannot Be Deleted Or Moved While The Member Has A Later Sacrament Entry. (x2); 200' "$($bd.Status) $($bd.Message); $($bu.Status) $($bu.Message); $($bk.Status)" ($bd.Status -eq 409 -and $bd.Message -eq 'This Baptism Cannot Be Deleted Or Moved While The Member Has A Later Sacrament Entry.' -and $bu.Status -eq 409 -and $bu.Message -eq $bd.Message -and $bk.Status -eq 200)
    #endregion

    #region Scope
    $a = Invoke-Api $BaseUrl 'GET' 'Eucharist' 'GetEucharist' $null $tokens.admin2 "?id=$zackEucharistId"
    $b = Invoke-Api $BaseUrl 'PUT' 'Confirmation' 'UpdateConfirmation' ((New-Confirmation) + @{ id = $zackConfirmationId }) $tokens.admin2
    $d = Invoke-Api $BaseUrl 'DELETE' 'Eucharist' 'DeleteEucharist' $null $tokens.admin2 "?id=$zackEucharistId"
    $e = Invoke-Api $BaseUrl 'GET' 'Confirmation' 'GetConfirmationCertificate' $null $tokens.admin2 "?id=$zackConfirmationId"
    $f = Invoke-Api $BaseUrl 'GET' 'Eucharist' 'GetEucharists' $null $tokens.admin2
    $f2 = Invoke-Api $BaseUrl 'GET' 'Confirmation' 'GetConfirmations' $null $tokens.admin2
    Add-Case 'E5B-07' 'Scope: parish two cannot read, update, delete or print the entries of parish one, and its lists are empty' '404, 404, 404, 404, 0, 0' "$($a.Status), $($b.Status), $($d.Status), $($e.Status), $($f.Data.totalCount), $($f2.Data.totalCount)" ($a.Status -eq 404 -and $b.Status -eq 404 -and $d.Status -eq 404 -and $e.Status -eq 404 -and $f.Data.totalCount -eq 0 -and $f2.Data.totalCount -eq 0)
    #endregion

    #region Lists
    $l = Invoke-Api $BaseUrl 'GET' 'Eucharist' 'GetEucharists' $null $tokens.reader '?pageNumber=1&pageSize=2'
    $s = Invoke-Api $BaseUrl 'GET' 'Eucharist' 'GetEucharists' $null $tokens.admin "?search=Zed$tag"
    $dr = Invoke-Api $BaseUrl 'GET' 'Eucharist' 'GetEucharists' $null $tokens.admin '?fromDate=2024-01-01&toDate=2024-12-31'
    $sn = Invoke-Api $BaseUrl 'GET' 'Confirmation' 'GetConfirmations' $null $tokens.reader '?sortBy=confirmationName&sortDescending=true'
    $bad = Invoke-Api $BaseUrl 'GET' 'Confirmation' 'GetConfirmations' $null $tokens.admin '?fromDate=2019-01-01&toDate=2018-01-01'
    $first = @($l.Data.items)[0]
    Add-Case 'E5B-08' 'Lists: the reader reads eucharist page 1 of size 2 of 4, the newest first; the search by last name; a 2024 range; the reader sorts confirmations by name descending; a reversed range' '2 of 4, first Zack 2025-05-04 reconciliation 2025-04-12; 1 (Zack, family Zed); 1 (Xena); first Michael; 400' "$(@($l.Data.items).Count) of $($l.Data.totalCount), first $($first.firstName) $($first.eucharistDate) reconciliation $($first.reconciliationDate); $($s.Data.totalCount) ($(@($s.Data.items)[0].firstName), $(@($s.Data.items)[0].familyName)); $($dr.Data.totalCount) ($(@($dr.Data.items)[0].firstName)); first $(@($sn.Data.items)[0].confirmationName); $($bad.Status)" ($l.Status -eq 200 -and @($l.Data.items).Count -eq 2 -and $l.Data.totalCount -eq 4 -and $first.firstName -eq 'Zack' -and ([string]$first.eucharistDate).StartsWith('2025-05-04') -and ([string]$first.reconciliationDate).StartsWith('2025-04-12') -and $s.Data.totalCount -eq 1 -and @($s.Data.items)[0].familyName -eq "Zed$tag" -and $dr.Data.totalCount -eq 1 -and @($dr.Data.items)[0].firstName -eq 'Xena' -and $sn.Status -eq 200 -and @($sn.Data.items)[0].confirmationName -eq 'Michael' -and $bad.Status -eq 400)

    $pl = Invoke-Api $BaseUrl 'GET' 'Eucharist' 'GetEucharists' $null $tokens.member
    $pc = Invoke-Api $BaseUrl 'GET' 'Confirmation' 'GetConfirmations' $null $tokens.member
    $pg = Invoke-Api $BaseUrl 'GET' 'Eucharist' 'GetEucharist' $null $tokens.member "?id=$xenaEucharistId"
    $pk = Invoke-Api $BaseUrl 'GET' 'Confirmation' 'GetConfirmationCertificate' $null $tokens.member "?id=$zackConfirmationId"
    $pw = Invoke-Api $BaseUrl 'POST' 'Confirmation' 'SaveConfirmation' (New-Confirmation) $tokens.member
    Add-Case 'E5B-09' 'Parishioner (role 10, Read Only): the eucharist and confirmation lists hold only the own family (Zack); the eucharist of Xena (another family); the confirmation certificate of Zack; a save' '1 (Zack), 1 (Zack); 404; 200; 403' "$($pl.Data.totalCount) ($(@($pl.Data.items)[0].firstName)), $($pc.Data.totalCount) ($(@($pc.Data.items)[0].firstName)); $($pg.Status); $($pk.Status); $($pw.Status)" ($pl.Status -eq 200 -and $pl.Data.totalCount -eq 1 -and @($pl.Data.items)[0].id -eq $zackEucharistId -and $pc.Data.totalCount -eq 1 -and @($pc.Data.items)[0].id -eq $zackConfirmationId -and $pg.Status -eq 404 -and $pk.Status -eq 200 -and $pw.Status -eq 403)
    #endregion

    #region Certificates and deletes
    $today = (Get-Date).ToUniversalTime().ToString('yyyy-MM-dd')
    $ce = Invoke-Api $BaseUrl 'GET' 'Eucharist' 'GetEucharistCertificate' $null $tokens.reader "?id=$zackEucharistId"
    $cc = Invoke-Api $BaseUrl 'GET' 'Confirmation' 'GetConfirmationCertificate' $null $tokens.reader "?id=$zackConfirmationId"
    $cx = Invoke-Api $BaseUrl 'GET' 'Confirmation' 'GetConfirmationCertificate' $null $tokens.admin "?id=$([int]$c3.Data)"
    Add-Case 'E5B-10' 'Certificates (the reader may print): the eucharist of Zack with the parish header; the confirmation of Zack with his baptism; the confirmation of a non-member has no baptism; no logo file name sent' "200 Zack, 2025-05-04, E2E Parish $tag, E2E Diocese $tag, Paul Pastor$tag, issued $today; 200 Michael, Zachary 2014-08-17; 200 no baptism; no logoFileName" "$($ce.Status) $($ce.Data.entry.firstName), $($ce.Data.entry.eucharistDate), $($ce.Data.parish.parishName), $($ce.Data.parish.dioceseName), $($ce.Data.parish.pastorName), issued $($ce.Data.issuedOn); $($cc.Status) $($cc.Data.entry.confirmationName), $($cc.Data.entry.baptismName) $($cc.Data.entry.baptismDate); $($cx.Status) baptism '$($cx.Data.entry.baptismDate)'; file name in body $($ce.Raw -like '*logoFileName*' -or $cc.Raw -like '*logoFileName*')" ($ce.Status -eq 200 -and $ce.Data.entry.firstName -eq 'Zack' -and ([string]$ce.Data.entry.eucharistDate).StartsWith('2025-05-04') -and $ce.Data.parish.parishName -eq "E2E Parish $tag" -and $ce.Data.parish.dioceseName -eq "E2E Diocese $tag" -and $ce.Data.parish.pastorName -eq "Paul Pastor$tag" -and ([string]$ce.Data.issuedOn).StartsWith($today) -and $cc.Status -eq 200 -and $cc.Data.entry.confirmationName -eq 'Michael' -and $cc.Data.entry.baptismName -eq 'Zachary' -and ([string]$cc.Data.entry.baptismDate).StartsWith('2014-08-17') -and $cx.Status -eq 200 -and $null -eq $cx.Data.entry.baptismDate -and -not ($ce.Raw -like '*logoFileName*') -and -not ($cc.Raw -like '*logoFileName*'))

    $rd = Invoke-Api $BaseUrl 'DELETE' 'Eucharist' 'DeleteEucharist' $null $tokens.reader "?id=$zackEucharistId"
    $d1 = Invoke-Api $BaseUrl 'DELETE' 'Eucharist' 'DeleteEucharist' $null $tokens.admin "?id=$zackEucharistId"
    $d1b = Invoke-Api $BaseUrl 'DELETE' 'Baptism' 'DeleteBaptism' $null $tokens.admin "?id=$zackBaptismId"
    $d2 = Invoke-Api $BaseUrl 'DELETE' 'Confirmation' 'DeleteConfirmation' $null $tokens.admin "?id=$zackConfirmationId"
    $again = Invoke-Api $BaseUrl 'DELETE' 'Confirmation' 'DeleteConfirmation' $null $tokens.admin "?id=$zackConfirmationId"
    $d3 = Invoke-Api $BaseUrl 'DELETE' 'Baptism' 'DeleteBaptism' $null $tokens.admin "?id=$zackBaptismId"
    $readd = Invoke-Api $BaseUrl 'POST' 'Eucharist' 'SaveEucharist' $zackEucharist $tokens.admin
    Add-Case 'E5B-11' 'Deletes: the reader deletes; the eucharist of Zack; his baptism while the confirmation remains; the confirmation; a second delete; then the baptism; Zack has no baptism any more' '403; 200 Deleted successfully.; 409; 200; 404; 200 Deleted successfully.; 422' "$($rd.Status); $($d1.Status) $($d1.Message); $($d1b.Status); $($d2.Status); $($again.Status); $($d3.Status) $($d3.Message); $($readd.Status)" ($rd.Status -eq 403 -and $d1.Status -eq 200 -and $d1.Message -eq 'Deleted successfully.' -and $d1b.Status -eq 409 -and $d2.Status -eq 200 -and $again.Status -eq 404 -and $d3.Status -eq 200 -and $d3.Message -eq 'Deleted successfully.' -and $readd.Status -eq 422)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DELETE e FROM Parish.Eucharist AS e INNER JOIN dbo.Parish AS p ON p.Id = e.ParishId WHERE p.DioceseId = @DioceseId;
DELETE c FROM Parish.Confirmation AS c INNER JOIN dbo.Parish AS p ON p.Id = c.ParishId WHERE p.DioceseId = @DioceseId;
DELETE b FROM Parish.Baptism AS b INNER JOIN dbo.Parish AS p ON p.Id = b.ParishId WHERE p.DioceseId = @DioceseId;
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
     + (SELECT COUNT(*) FROM Parish.Eucharist WHERE LastName LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.Confirmation WHERE LastName LIKE N'%$tag')
     + (SELECT COUNT(*) FROM Parish.Baptism WHERE LastName LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.Member WHERE Code LIKE N'$tag%') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'E5B-99' 'Cleanup: the test diocese, parishes, setting, counters, role, rights, families, members, registers and accounts are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
