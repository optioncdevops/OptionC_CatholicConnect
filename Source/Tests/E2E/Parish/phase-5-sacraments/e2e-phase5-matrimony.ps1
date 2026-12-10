# End-to-end checks of Parish phase 5 step C (the Matrimony register, the baptism rule of P31 for each linked spouse and the baptism delete rule extended to
# matrimony) against a running Parish API and the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase5-matrimony.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with two parishes (parish one with a pastor), a reader role with Read Only on Matrimony, Read Only on it for the
# parishioner role 10 of parish one, two administrators, a reader, a pastor and a parishioner with sign-in (e-mails ending @e2e.catholicconnect.local, random
# passwords generated here), two families with four members in parish one (Zack baptised by an entry, Xena baptised on the member profile only, Nate not baptised,
# Zoe the parishioner) and one member in parish two, and removes everything it created in the finally block. No existing row is changed.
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

function New-Matrimony([hashtable]$changes = @{})
{
    $entry = @{ groomFirstName = 'Visitor'; groomLastName = "Groom$tag"; brideFirstName = 'Visitor'; brideLastName = "Bride$tag"; marriageDate = '2023-05-06';
                firstWitnessName = 'Witness One'; secondWitnessName = 'Witness Two'; place = "E2E Parish $tag"; ministerName = "Paul Pastor$tag" }
    foreach ($key in $changes.Keys) { $entry[$key] = $changes[$key] }
    return $entry
}
#endregion

$tag = "e5m$(Get-Random -Minimum 100000 -Maximum 999999)"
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
-- The reader role and the parishioner role 10: Read Only on Matrimony (12) in parish one.
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @ReaderRoleId, 12, 2), (@ParishId, 10, 12, 2);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId) VALUES
 (@ParishId,  N'$tag-F1', N'Zed$tag', N'5551110000', N'$tag.f1$domain', N'1 Family Road', N'Testville', N'12345', 1),
 (@ParishId,  N'$tag-F3', N'Xan$tag', N'5553330000', N'$tag.f3$domain', N'3 Family Road', N'Testville', N'12345', 1),
 (@Parish2Id, N'$tag-F2', N'Yod$tag', N'5552220000', N'$tag.f2$domain', N'2 Family Road', N'Otherville', N'12346', 1);
DECLARE @Family1 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F1'), @Family2 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F2'),
        @Family3 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F3');
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, HasPortalAccess) VALUES
 (@ParishId,  @Family1, (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.member)'), N'$tag-M1', N'Zoe', N'Zed$tag', '1960-01-01', 1, 1, 1, N'5551110001', 1, 1),
 (@ParishId,  @Family1, NULL, N'$tag-M3', N'Zack', N'Zed$tag', '1994-07-09', 0, 1, 1, N'5551110003', 1, 0),
 (@ParishId,  @Family1, NULL, N'$tag-M5', N'Nate', N'Zed$tag', '1995-03-01', 0, 1, 1, N'5551110005', 1, 0),
 (@ParishId,  @Family3, NULL, N'$tag-M4', N'Xena', N'Xan$tag', '1996-02-03', 1, 1, 1, N'5553330001', 1, 0),
 (@Parish2Id, @Family2, NULL, N'$tag-M2', N'Yuri', N'Yod$tag', '1991-01-01', 0, 1, 1, N'5552220001', 1, 0);
-- Zoe, the parishioner with sign-in, is the head of family Zed: since script 849 (phase 16 step B, F4) only the head sees the family's entries.
UPDATE Parish.Family SET HeadMemberId = (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1') WHERE Id = @Family1;
-- Xena was baptised elsewhere: only the member profile summary holds the date (P31 accepts it).
INSERT INTO Parish.MemberSacrament (MemberId, BaptismDate, BaptismPlace, BaptismParish) VALUES ((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M4'), '1996-03-10', N'Far Chapel', N'Far Parish');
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
    $zackBaptism = @{ memberId = $zackMember; firstName = 'Zack'; lastName = "Zed$tag"; gender = 0; dateOfBirth = '1994-07-09'; fatherName = 'Adam Zed'; motherName = "Zoe Zed$tag";
                      baptismName = 'Zachary'; baptismDate = '1994-08-17'; place = "E2E Parish $tag"; ministerName = "Paul Pastor$tag"; godfatherName = 'Tom Sponsor' }
    $bz = Invoke-Api $BaseUrl 'POST' 'Baptism' 'SaveBaptism' $zackBaptism $tokens.admin
    $zackBaptismId = [int]$bz.Data
    Add-Case 'E5C-01' 'Setup: the two administrators, the reader and the parishioner (role 10) sign in; the baptism of Zack is entered' '200 x4; 201' "$($signIns -join ', '); $($bz.Status)" ((@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0) -and $bz.Status -eq 201)
    #endregion

    #region Access, defaults and the member prefill
    $r = Invoke-Api $BaseUrl 'GET' 'Matrimony' 'GetMatrimonies' $null ''
    $c = Invoke-Api $BaseUrl 'GET' 'Matrimony' 'GetMatrimonyCertificate' $null '' '?id=1'
    $o = Invoke-Api $BaseUrl 'GET' 'Matrimony' 'GetMatrimonyOptions' $null $tokens.admin
    $g = Invoke-Api $BaseUrl 'GET' 'Matrimony' 'GetMatrimonyMember' $null $tokens.admin "?memberId=$zackMember"
    $gx = Invoke-Api $BaseUrl 'GET' 'Matrimony' 'GetMatrimonyMember' $null $tokens.admin "?memberId=$xenaMember"
    $ps = Invoke-Api $BaseUrl 'GET' 'Matrimony' 'SearchMatrimonyMembers' $null $tokens.member "?search=Zed$tag"
    $sm = Invoke-Api $BaseUrl 'GET' 'Matrimony' 'SearchMatrimonyMembers' $null $tokens.admin "?search=Xan$tag"
    Add-Case 'E5C-02' 'No token on GetMatrimonies and GetMatrimonyCertificate; the form defaults; the prefill of Zack (date of birth, parents from his baptism) and of Xena (the profile date); the parishioner searches; the administrator searches' "401, 401; automatic, the parish name, Paul Pastor$tag; 1994-07-09 Adam Zed / Zoe Zed$tag; Xena baptism 1996-03-10; 403; 1 (Xena)" "$($r.Status), $($c.Status); $($o.Data.isAutomaticCode) $($o.Data.parishName) $($o.Data.pastorName); $($g.Data.dateOfBirth) $($g.Data.fatherName) / $($g.Data.motherName); Xena baptism $($gx.Data.baptismDate); $($ps.Status); $($sm.Data.totalCount) ($(@($sm.Data.items)[0].name))" ($r.Status -eq 401 -and $c.Status -eq 401 -and $o.Data.isAutomaticCode -eq $true -and $o.Data.parishName -eq "E2E Parish $tag" -and $o.Data.pastorName -eq "Paul Pastor$tag" -and ([string]$g.Data.dateOfBirth).StartsWith('1994-07-09') -and $g.Data.fatherName -eq 'Adam Zed' -and $g.Data.motherName -eq "Zoe Zed$tag" -and ([string]$gx.Data.baptismDate).StartsWith('1996-03-10') -and $ps.Status -eq 403 -and $sm.Data.totalCount -eq 1)
    #endregion

    #region Saves and the rules
    $couple = New-Matrimony @{ groomMemberId = $zackMember; groomFirstName = 'Zack'; groomLastName = "Zed$tag"; groomDateOfBirth = '1994-07-09'; groomFatherName = 'Adam Zed'; groomMotherName = "Zoe Zed$tag";
                               brideMemberId = $xenaMember; brideFirstName = 'Xena'; brideLastName = "Xan$tag"; brideDateOfBirth = '1996-02-03'; marriageDate = '2025-06-14'; bookNumber = '4'; bookPage = '12'; entryNumber = '7' }
    $m1 = Invoke-Api $BaseUrl 'POST' 'Matrimony' 'SaveMatrimony' $couple $tokens.admin
    $coupleId = [int]$m1.Data
    $m2 = Invoke-Api $BaseUrl 'POST' 'Matrimony' 'SaveMatrimony' $couple $tokens.admin
    $m3 = Invoke-Api $BaseUrl 'POST' 'Matrimony' 'SaveMatrimony' (New-Matrimony @{ groomMemberId = $nateMember; groomFirstName = 'Nate'; groomLastName = "Zed$tag" }) $tokens.admin
    $m4 = Invoke-Api $BaseUrl 'POST' 'Matrimony' 'SaveMatrimony' (New-Matrimony @{ groomMemberId = $zackMember; brideMemberId = $zackMember }) $tokens.admin
    $m5 = Invoke-Api $BaseUrl 'POST' 'Matrimony' 'SaveMatrimony' (New-Matrimony) $tokens.reader
    $m6 = Invoke-Api $BaseUrl 'POST' 'Matrimony' 'SaveMatrimony' (New-Matrimony @{ brideMemberId = $member2 }) $tokens.admin
    $m7 = Invoke-Api $BaseUrl 'POST' 'Matrimony' 'SaveMatrimony' (New-Matrimony @{ groomDateOfBirth = '2026-01-01'; secondWitnessName = '' }) $tokens.admin
    $code = Get-Scalar "SELECT Code FROM Parish.Matrimony WHERE Id = $coupleId;"
    Add-Case 'E5C-03' 'SaveMatrimony: Zack (baptised by an entry) and Xena (the profile date); the same couple and date again; Nate (no baptism) with a non-member; Zack as groom and bride; the reader saves; a bride of parish two; a birth after the marriage and no second witness' '201 Saved successfully. code 1; 409 The Groom Or The Bride Already Has A Matrimony Entry On This Date.; 422 The Groom Or The Bride Has No Baptism Entry Or Baptism Date.; 400 The Groom And The Bride Cannot Be The Same Member.; 403; 422; 400 A Date Of Birth Must Be Before The Date Of Marriage. / Witness 2 Is Required.' "$($m1.Status) $($m1.Message) code $code; $($m2.Status) $($m2.Message); $($m3.Status) $($m3.Message); $($m4.Status); $($m5.Status); $($m6.Status); $($m7.Status)" ($m1.Status -eq 201 -and $m1.Message -eq 'Saved successfully.' -and $code -eq '1' -and $m2.Status -eq 409 -and $m2.Message -eq 'The Groom Or The Bride Already Has A Matrimony Entry On This Date.' -and $m3.Status -eq 422 -and $m3.Message -eq 'The Groom Or The Bride Has No Baptism Entry Or Baptism Date.' -and $m4.Status -eq 400 -and $m4.Raw -like '*The Groom And The Bride Cannot Be The Same Member.*' -and $m5.Status -eq 403 -and $m6.Status -eq 422 -and $m7.Status -eq 400 -and $m7.Raw -like '*A Date Of Birth Must Be Before The Date Of Marriage.*' -and $m7.Raw -like '*Witness 2 Is Required.*')
    #endregion

    #region Codes
    $v1 = Invoke-Api $BaseUrl 'POST' 'Matrimony' 'SaveMatrimony' (New-Matrimony @{ code = 'IGNORED' }) $tokens.admin
    $visitorId = [int]$v1.Data
    Invoke-Sql "INSERT INTO Parish.ParishSetting (ParishId, IsAutomaticCode, MatrimonyCodePrefix) VALUES ($parishId, 1, N'M');" | Out-Null
    $v2 = Invoke-Api $BaseUrl 'POST' 'Matrimony' 'SaveMatrimony' (New-Matrimony @{ groomFirstName = 'Second' }) $tokens.admin
    Invoke-Sql "UPDATE Parish.ParishSetting SET IsAutomaticCode = 0 WHERE ParishId = $parishId;" | Out-Null
    $n1 = Invoke-Api $BaseUrl 'POST' 'Matrimony' 'SaveMatrimony' (New-Matrimony @{ groomFirstName = 'Manual' }) $tokens.admin
    $n2 = Invoke-Api $BaseUrl 'POST' 'Matrimony' 'SaveMatrimony' (New-Matrimony @{ groomFirstName = 'Manual'; code = 'M3' }) $tokens.admin
    $n3 = Invoke-Api $BaseUrl 'POST' 'Matrimony' 'SaveMatrimony' (New-Matrimony @{ groomFirstName = 'Manual'; marriageDate = '2022-05-07'; code = "MAN-$tag".Substring(0, 12) }) $tokens.admin
    Invoke-Sql "UPDATE Parish.ParishSetting SET IsAutomaticCode = 1 WHERE ParishId = $parishId;" | Out-Null
    $codes = Get-Scalar "SELECT STRING_AGG(Code, ',') WITHIN GROUP (ORDER BY Id) FROM Parish.Matrimony WHERE ParishId = $parishId;"
    Add-Case 'E5C-04' 'Codes: a non-member couple (a typed code ignored); with prefix M; the parish types its codes: none, M3 again, a new code' '201; 201; 422 Matrimony Id Is Required.; 409 A Matrimony Entry With This Id Already Exists.; 201; codes 1,2,M3,MAN-...' "$($v1.Status); $($v2.Status); $($n1.Status) $($n1.Message); $($n2.Status) $($n2.Message); $($n3.Status); codes $codes" ($v1.Status -eq 201 -and $v2.Status -eq 201 -and $n1.Status -eq 422 -and $n1.Message -eq 'Matrimony Id Is Required.' -and $n2.Status -eq 409 -and $n2.Message -eq 'A Matrimony Entry With This Id Already Exists.' -and $n3.Status -eq 201 -and $codes -like '1,2,M3,MAN-*')
    #endregion

    #region Read, update and the baptism rules
    $gm = Invoke-Api $BaseUrl 'GET' 'Matrimony' 'GetMatrimony' $null $tokens.admin "?id=$coupleId"
    $u = Invoke-Api $BaseUrl 'PUT' 'Matrimony' 'UpdateMatrimony' ($couple + @{ id = $coupleId; code = 'CHANGED'; remarks = 'Nuptial Mass.' }) $tokens.admin
    $gm2 = Invoke-Api $BaseUrl 'GET' 'Matrimony' 'GetMatrimony' $null $tokens.admin "?id=$coupleId"
    $un = Invoke-Api $BaseUrl 'PUT' 'Matrimony' 'UpdateMatrimony' ((New-Matrimony @{ brideMemberId = $nateMember; brideFirstName = 'Nate'; brideLastName = "Zed$tag" }) + @{ id = $visitorId }) $tokens.admin
    Add-Case 'E5C-05' 'GetMatrimony (both member codes and families, book references); UpdateMatrimony adds remarks (the code stays); the visitor entry moved to Nate (no baptism)' "200 $tag-M3 Zed$tag / $tag-M4 Xan$tag 4/12/7; 200 Updated successfully.; code 1, Nuptial Mass.; 422" "$($gm.Status) $($gm.Data.groomMemberCode) $($gm.Data.groomFamilyName) / $($gm.Data.brideMemberCode) $($gm.Data.brideFamilyName) $($gm.Data.bookNumber)/$($gm.Data.bookPage)/$($gm.Data.entryNumber); $($u.Status) $($u.Message); code $($gm2.Data.code), $($gm2.Data.remarks); $($un.Status)" ($gm.Status -eq 200 -and $gm.Data.groomMemberCode -eq "$tag-M3" -and $gm.Data.groomFamilyName -eq "Zed$tag" -and $gm.Data.brideMemberCode -eq "$tag-M4" -and $gm.Data.brideFamilyName -eq "Xan$tag" -and $gm.Data.bookPage -eq '12' -and $u.Status -eq 200 -and $u.Message -eq 'Updated successfully.' -and $gm2.Data.code -eq '1' -and $gm2.Data.remarks -eq 'Nuptial Mass.' -and $un.Status -eq 422)

    $bd = Invoke-Api $BaseUrl 'DELETE' 'Baptism' 'DeleteBaptism' $null $tokens.admin "?id=$zackBaptismId"
    $unlinked = $zackBaptism.Clone(); $unlinked['memberId'] = $null; $unlinked['id'] = $zackBaptismId
    $bu = Invoke-Api $BaseUrl 'PUT' 'Baptism' 'UpdateBaptism' $unlinked $tokens.admin
    $bk = Invoke-Api $BaseUrl 'PUT' 'Baptism' 'UpdateBaptism' ($zackBaptism + @{ id = $zackBaptismId; notations = 'Married 2025.' }) $tokens.admin
    Add-Case 'E5C-06' 'The baptism of Zack, the groom of a live matrimony (no other later sacrament): delete; unlink the member; an update that keeps the member' '409 This Baptism Cannot Be Deleted Or Moved While The Member Has A Later Sacrament Entry. (x2); 200' "$($bd.Status) $($bd.Message); $($bu.Status) $($bu.Message); $($bk.Status)" ($bd.Status -eq 409 -and $bd.Message -eq 'This Baptism Cannot Be Deleted Or Moved While The Member Has A Later Sacrament Entry.' -and $bu.Status -eq 409 -and $bu.Message -eq $bd.Message -and $bk.Status -eq 200)
    #endregion

    #region Scope
    $a = Invoke-Api $BaseUrl 'GET' 'Matrimony' 'GetMatrimony' $null $tokens.admin2 "?id=$coupleId"
    $b = Invoke-Api $BaseUrl 'PUT' 'Matrimony' 'UpdateMatrimony' ((New-Matrimony) + @{ id = $coupleId }) $tokens.admin2
    $d = Invoke-Api $BaseUrl 'DELETE' 'Matrimony' 'DeleteMatrimony' $null $tokens.admin2 "?id=$coupleId"
    $e = Invoke-Api $BaseUrl 'GET' 'Matrimony' 'GetMatrimonyCertificate' $null $tokens.admin2 "?id=$coupleId"
    $f = Invoke-Api $BaseUrl 'GET' 'Matrimony' 'GetMatrimonies' $null $tokens.admin2
    Add-Case 'E5C-07' 'Scope: parish two cannot read, update, delete or print the entries of parish one, and its list is empty' '404, 404, 404, 404, 0' "$($a.Status), $($b.Status), $($d.Status), $($e.Status), $($f.Data.totalCount)" ($a.Status -eq 404 -and $b.Status -eq 404 -and $d.Status -eq 404 -and $e.Status -eq 404 -and $f.Data.totalCount -eq 0)
    #endregion

    #region Lists
    $l = Invoke-Api $BaseUrl 'GET' 'Matrimony' 'GetMatrimonies' $null $tokens.reader '?pageNumber=1&pageSize=2'
    $s = Invoke-Api $BaseUrl 'GET' 'Matrimony' 'GetMatrimonies' $null $tokens.admin "?search=Xan$tag"
    $dr = Invoke-Api $BaseUrl 'GET' 'Matrimony' 'GetMatrimonies' $null $tokens.admin '?fromDate=2022-01-01&toDate=2022-12-31'
    $sn = Invoke-Api $BaseUrl 'GET' 'Matrimony' 'GetMatrimonies' $null $tokens.reader '?sortBy=brideName&sortDescending=true'
    $bad = Invoke-Api $BaseUrl 'GET' 'Matrimony' 'GetMatrimonies' $null $tokens.admin '?fromDate=2019-01-01&toDate=2018-01-01'
    $first = @($l.Data.items)[0]
    Add-Case 'E5C-08' 'Lists: the reader reads page 1 of size 2 of 4, the newest first; the search by the bride''s last name; a 2022 range; the reader sorts by the bride''s name descending; a reversed range' '2 of 4, first Zack and Xena 2025-06-14; 1 (Zack); 1 (Manual); first Xena; 400' "$(@($l.Data.items).Count) of $($l.Data.totalCount), first $($first.groomFirstName) and $($first.brideFirstName) $($first.marriageDate); $($s.Data.totalCount) ($(@($s.Data.items)[0].groomFirstName)); $($dr.Data.totalCount) ($(@($dr.Data.items)[0].groomFirstName)); first $(@($sn.Data.items)[0].brideFirstName); $($bad.Status)" ($l.Status -eq 200 -and @($l.Data.items).Count -eq 2 -and $l.Data.totalCount -eq 4 -and $first.groomFirstName -eq 'Zack' -and $first.brideFirstName -eq 'Xena' -and ([string]$first.marriageDate).StartsWith('2025-06-14') -and $s.Data.totalCount -eq 1 -and @($s.Data.items)[0].groomFirstName -eq 'Zack' -and $dr.Data.totalCount -eq 1 -and @($dr.Data.items)[0].groomFirstName -eq 'Manual' -and $sn.Status -eq 200 -and @($sn.Data.items)[0].brideFirstName -eq 'Xena' -and $bad.Status -eq 400)

    $pl = Invoke-Api $BaseUrl 'GET' 'Matrimony' 'GetMatrimonies' $null $tokens.member
    $pg = Invoke-Api $BaseUrl 'GET' 'Matrimony' 'GetMatrimony' $null $tokens.member "?id=$visitorId"
    $pk = Invoke-Api $BaseUrl 'GET' 'Matrimony' 'GetMatrimonyCertificate' $null $tokens.member "?id=$coupleId"
    $pw = Invoke-Api $BaseUrl 'POST' 'Matrimony' 'SaveMatrimony' (New-Matrimony) $tokens.member
    Add-Case 'E5C-09' 'Parishioner (role 10, Read Only): the list holds only the entry with a spouse of the own family (Zack); the non-member couple; the certificate of Zack and Xena; a save' '1 (Zack); 404; 200; 403' "$($pl.Data.totalCount) ($(@($pl.Data.items)[0].groomFirstName)); $($pg.Status); $($pk.Status); $($pw.Status)" ($pl.Status -eq 200 -and $pl.Data.totalCount -eq 1 -and @($pl.Data.items)[0].id -eq $coupleId -and $pg.Status -eq 404 -and $pk.Status -eq 200 -and $pw.Status -eq 403)
    #endregion

    #region Certificates and deletes
    $today = (Get-Date).ToUniversalTime().ToString('yyyy-MM-dd')
    $cm = Invoke-Api $BaseUrl 'GET' 'Matrimony' 'GetMatrimonyCertificate' $null $tokens.reader "?id=$coupleId"
    Add-Case 'E5C-10' 'Certificate (the reader may print): the entry of Zack and Xena with both families and the witnesses, the parish header; no logo file name sent' "200 Zack / Xena, 2025-06-14, Witness One / Witness Two, E2E Parish $tag, E2E Diocese $tag, Paul Pastor$tag, issued $today; no logoFileName" "$($cm.Status) $($cm.Data.entry.groomFirstName) / $($cm.Data.entry.brideFirstName), $($cm.Data.entry.marriageDate), $($cm.Data.entry.firstWitnessName) / $($cm.Data.entry.secondWitnessName), $($cm.Data.parish.parishName), $($cm.Data.parish.dioceseName), $($cm.Data.parish.pastorName), issued $($cm.Data.issuedOn); file name in body $($cm.Raw -like '*logoFileName*')" ($cm.Status -eq 200 -and $cm.Data.entry.groomFirstName -eq 'Zack' -and $cm.Data.entry.brideFirstName -eq 'Xena' -and ([string]$cm.Data.entry.marriageDate).StartsWith('2025-06-14') -and $cm.Data.entry.secondWitnessName -eq 'Witness Two' -and $cm.Data.parish.parishName -eq "E2E Parish $tag" -and $cm.Data.parish.dioceseName -eq "E2E Diocese $tag" -and $cm.Data.parish.pastorName -eq "Paul Pastor$tag" -and ([string]$cm.Data.issuedOn).StartsWith($today) -and -not ($cm.Raw -like '*logoFileName*'))

    $rd = Invoke-Api $BaseUrl 'DELETE' 'Matrimony' 'DeleteMatrimony' $null $tokens.reader "?id=$coupleId"
    $d1 = Invoke-Api $BaseUrl 'DELETE' 'Matrimony' 'DeleteMatrimony' $null $tokens.admin "?id=$coupleId"
    $again = Invoke-Api $BaseUrl 'DELETE' 'Matrimony' 'DeleteMatrimony' $null $tokens.admin "?id=$coupleId"
    $d2 = Invoke-Api $BaseUrl 'DELETE' 'Baptism' 'DeleteBaptism' $null $tokens.admin "?id=$zackBaptismId"
    $readd = Invoke-Api $BaseUrl 'POST' 'Matrimony' 'SaveMatrimony' $couple $tokens.admin
    Add-Case 'E5C-11' 'Deletes: the reader deletes; the matrimony of Zack and Xena; a second delete; then the baptism of Zack; Zack has no baptism any more' '403; 200 Deleted successfully.; 404; 200 Deleted successfully.; 422' "$($rd.Status); $($d1.Status) $($d1.Message); $($again.Status); $($d2.Status) $($d2.Message); $($readd.Status)" ($rd.Status -eq 403 -and $d1.Status -eq 200 -and $d1.Message -eq 'Deleted successfully.' -and $again.Status -eq 404 -and $d2.Status -eq 200 -and $d2.Message -eq 'Deleted successfully.' -and $readd.Status -eq 422)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DELETE x FROM Parish.Matrimony AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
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
     + (SELECT COUNT(*) FROM Parish.Matrimony WHERE GroomLastName LIKE N'%$tag' OR BrideLastName LIKE N'%$tag')
     + (SELECT COUNT(*) FROM Parish.Baptism WHERE LastName LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.Member WHERE Code LIKE N'$tag%') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'E5C-99' 'Cleanup: the test diocese, parishes, setting, counters, role, rights, families, members, registers and accounts are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
