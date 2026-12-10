# End-to-end checks of Parish phase 5 step A (the Baptism register, its member picker and its certificate) against a running Parish API and the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase5-baptism.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with two parishes (parish one with a pastor), a reader role with Read Only on Baptism, Read Only on Baptism for the
# parishioner role 10 of parish one, two administrators, a reader, a pastor and a parishioner with sign-in (e-mails ending @e2e.catholicconnect.local, random
# passwords generated here), two families with three members in parish one and one member in parish two, and removes everything it created in the finally block.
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

function New-Baptism([hashtable]$changes = @{})
{
    $baptism = @{ firstName = 'Visitor'; lastName = "Guest$tag"; gender = 0; dateOfBirth = '2019-03-02'; placeOfBirth = 'Elsewhere'; fatherName = 'Mark Guest'; motherName = 'Ruth Guest';
                  baptismName = 'Paul'; baptismDate = '2019-04-14'; place = "E2E Parish $tag"; ministerName = "Paul Pastor$tag"; godfatherName = 'Tom Sponsor' }
    foreach ($key in $changes.Keys) { $baptism[$key] = $changes[$key] }
    return $baptism
}
#endregion

$tag = "e5b$(Get-Random -Minimum 100000 -Maximum 999999)"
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
-- The reader role and the parishioner role 10: Read Only on Baptism (9) in parish one.
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @ReaderRoleId, 9, 2), (@ParishId, 10, 9, 2);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId) VALUES
 (@ParishId,  N'$tag-F1', N'Zed$tag', N'5551110000', N'$tag.f1$domain', N'1 Family Road', N'Testville', N'12345', 1),
 (@ParishId,  N'$tag-F3', N'Xan$tag', N'5553330000', N'$tag.f3$domain', N'3 Family Road', N'Testville', N'12345', 1),
 (@Parish2Id, N'$tag-F2', N'Yod$tag', N'5552220000', N'$tag.f2$domain', N'2 Family Road', N'Otherville', N'12346', 1);
DECLARE @Family1 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F1'), @Family2 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F2'),
        @Family3 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F3');
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, HasPortalAccess) VALUES
 (@ParishId,  @Family1, (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.member)'), N'$tag-M1', N'Zoe', N'Zed$tag', '1980-01-01', 1, 1, 1, N'5551110001', 1, 1),
 (@ParishId,  @Family1, NULL, N'$tag-M3', N'Zack', N'Zed$tag', '2018-07-09', 0, 1, 1, N'5551110003', 1, 0),
 (@ParishId,  @Family3, NULL, N'$tag-M4', N'Xena', N'Xan$tag', '2017-02-03', 1, 1, 1, N'5553330001', 1, 0),
 (@Parish2Id, @Family2, NULL, N'$tag-M2', N'Yuri', N'Yod$tag', '1981-01-01', 0, 1, 1, N'5552220001', 1, 0);
-- Zoe, the parishioner with sign-in, is the head of family Zed: since script 849 (phase 16 step B, F4) only the head sees the family's entries.
UPDATE Parish.Family SET HeadMemberId = (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1') WHERE Id = @Family1;
SELECT CAST(@ParishId AS varchar(12)) + '|' + CAST(@Parish2Id AS varchar(12)) + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1') AS varchar(12))
     + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M2') AS varchar(12)) + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M3') AS varchar(12))
     + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M4') AS varchar(12));
"@
    $ids = (Get-Scalar $setup).Split('|')
    $parishId = [int]$ids[0]; $parish2Id = [int]$ids[1]; $member1 = [int]$ids[2]; $member2 = [int]$ids[3]; $member3 = [int]$ids[4]; $member4 = [int]$ids[5]

    $tokens = @{}
    $signIns = @()
    foreach ($who in @('admin', 'admin2', 'reader', 'member'))
    {
        $password = switch ($who) { 'reader' { $passReader } 'member' { $passMember } default { $passAdmin } }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'E5-01' 'Setup: the two administrators, the reader and the parishioner (role 10) sign in' '200 x4' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region Access, defaults and the member picker
    $r = Invoke-Api $BaseUrl 'GET' 'Baptism' 'GetBaptisms' $null ''
    $c = Invoke-Api $BaseUrl 'GET' 'Baptism' 'GetBaptismCertificate' $null '' '?id=1'
    $o = Invoke-Api $BaseUrl 'GET' 'Baptism' 'GetBaptismOptions' $null $tokens.admin
    Add-Case 'E5-02' 'GetBaptisms and GetBaptismCertificate without a token (the legacy certificate was anonymous); GetBaptismOptions of a parish without a setting row' "401, 401; automatic, no prefix, the parish name, Paul Pastor$tag" "$($r.Status), $($c.Status); automatic $($o.Data.isAutomaticCode), prefix '$($o.Data.codePrefix)', $($o.Data.parishName), $($o.Data.pastorName)" ($r.Status -eq 401 -and $c.Status -eq 401 -and $o.Status -eq 200 -and $o.Data.isAutomaticCode -eq $true -and -not $o.Data.codePrefix -and $o.Data.parishName -eq "E2E Parish $tag" -and $o.Data.pastorName -eq "Paul Pastor$tag")

    $s1 = Invoke-Api $BaseUrl 'GET' 'Baptism' 'SearchBaptismMembers' $null $tokens.admin "?search=Zed$tag"
    $s2 = Invoke-Api $BaseUrl 'GET' 'Baptism' 'SearchBaptismMembers' $null $tokens.admin "?search=Yod$tag"
    $g1 = Invoke-Api $BaseUrl 'GET' 'Baptism' 'GetBaptismMember' $null $tokens.admin "?memberId=$member3"
    $g2 = Invoke-Api $BaseUrl 'GET' 'Baptism' 'GetBaptismMember' $null $tokens.admin "?memberId=$member2"
    $p1 = Invoke-Api $BaseUrl 'GET' 'Baptism' 'SearchBaptismMembers' $null $tokens.member "?search=Zed$tag"
    $p2 = Invoke-Api $BaseUrl 'GET' 'Baptism' 'GetBaptismMember' $null $tokens.member "?memberId=$member1"
    Add-Case 'E5-03' 'Member picker: the two members of family Zed (the member code as detail); a member of parish two; the prefill of Zack; Yuri of parish two; the parishioner searches and reads' "2 (code $tag-M1), 0; Zack Zed, gender 0, born 2018-07-09, family Zed$tag, no baptism; 404; 403, 403" "$($s1.Data.totalCount) (code $(@($s1.Data.items | Where-Object { $_.id -eq $member1 })[0].detail)), $($s2.Data.totalCount); $($g1.Data.firstName) $($g1.Data.lastName), gender $($g1.Data.gender), born $($g1.Data.dateOfBirth), family $($g1.Data.familyName), baptism '$($g1.Data.baptismId)'; $($g2.Status); $($p1.Status), $($p2.Status)" ($s1.Status -eq 200 -and $s1.Data.totalCount -eq 2 -and @($s1.Data.items | Where-Object { $_.id -eq $member1 })[0].detail -eq "$tag-M1" -and $s2.Data.totalCount -eq 0 -and $g1.Data.firstName -eq 'Zack' -and $g1.Data.gender -eq 0 -and ([string]$g1.Data.dateOfBirth).StartsWith('2018-07-09') -and $g1.Data.familyName -eq "Zed$tag" -and $null -eq $g1.Data.baptismId -and $g2.Status -eq 404 -and $p1.Status -eq 403 -and $p2.Status -eq 403)
    #endregion

    #region Saves, codes and rules
    $zack = New-Baptism @{ memberId = $member3; firstName = 'Zack'; lastName = "Zed$tag"; dateOfBirth = '2018-07-09'; fatherName = 'Adam Zed'; motherName = "Zoe Zed$tag"; baptismName = 'Zachary'; baptismDate = '2018-08-19'; bookNumber = '4'; bookPage = '17'; entryNumber = '3' }
    $r = Invoke-Api $BaseUrl 'POST' 'Baptism' 'SaveBaptism' $zack $tokens.admin
    $zackId = [int]$r.Data
    $w = Invoke-Api $BaseUrl 'POST' 'Baptism' 'SaveBaptism' $zack $tokens.admin
    $x = Invoke-Api $BaseUrl 'POST' 'Baptism' 'SaveBaptism' (New-Baptism) $tokens.reader
    $y = Invoke-Api $BaseUrl 'POST' 'Baptism' 'SaveBaptism' @{ firstName = '' } $tokens.admin
    $z = Invoke-Api $BaseUrl 'POST' 'Baptism' 'SaveBaptism' (New-Baptism @{ memberId = $member2 }) $tokens.admin
    $n = Invoke-Api $BaseUrl 'POST' 'Baptism' 'SaveBaptism' (New-Baptism @{ godfatherName = $null }) $tokens.admin
    $code = Get-Scalar "SELECT Code FROM Parish.Baptism WHERE Id = $zackId;"
    Add-Case 'E5-04' 'SaveBaptism for member Zack; Zack again; the reader saves; an empty form; a member of parish two; no godparent' '201 Saved successfully. code 1; 409 This Member Already Has A Baptism Entry.; 403; 400; 422 The Selected Member Is Not Valid.; 400 God Father Name Or God Mother Name Is Required.' "$($r.Status) $($r.Message) code $code; $($w.Status) $($w.Message); $($x.Status); $($y.Status); $($z.Status) $($z.Message); $($n.Status) $(@($n.Body.errors.PSObject.Properties | ForEach-Object { $_.Value })[0])" ($r.Status -eq 201 -and $r.Message -eq 'Saved successfully.' -and $code -eq '1' -and $w.Status -eq 409 -and $w.Message -eq 'This Member Already Has A Baptism Entry.' -and $x.Status -eq 403 -and $y.Status -eq 400 -and $z.Status -eq 422 -and $z.Message -eq 'The Selected Member Is Not Valid.' -and $n.Status -eq 400 -and $n.Raw -like '*God Father Name Or God Mother Name Is Required.*')

    $v = Invoke-Api $BaseUrl 'POST' 'Baptism' 'SaveBaptism' (New-Baptism) $tokens.admin
    $visitorId = [int]$v.Data
    Invoke-Sql "INSERT INTO Parish.ParishSetting (ParishId, IsAutomaticCode, BaptismCodePrefix) VALUES ($parishId, 1, N'B');" | Out-Null
    $b3 = Invoke-Api $BaseUrl 'POST' 'Baptism' 'SaveBaptism' (New-Baptism @{ firstName = 'Third'; code = 'IGNORED' }) $tokens.admin
    Invoke-Sql "UPDATE Parish.ParishSetting SET IsAutomaticCode = 0 WHERE ParishId = $parishId;" | Out-Null
    $o2 = Invoke-Api $BaseUrl 'GET' 'Baptism' 'GetBaptismOptions' $null $tokens.admin
    $m1 = Invoke-Api $BaseUrl 'POST' 'Baptism' 'SaveBaptism' (New-Baptism @{ firstName = 'Manual' }) $tokens.admin
    $m2 = Invoke-Api $BaseUrl 'POST' 'Baptism' 'SaveBaptism' (New-Baptism @{ firstName = 'Manual'; code = 'B3' }) $tokens.admin
    $m3 = Invoke-Api $BaseUrl 'POST' 'Baptism' 'SaveBaptism' (New-Baptism @{ firstName = 'Manual'; code = "MAN-$tag".Substring(0, 12) }) $tokens.admin
    Invoke-Sql "UPDATE Parish.ParishSetting SET IsAutomaticCode = 1 WHERE ParishId = $parishId;" | Out-Null
    $codes = Get-Scalar "SELECT STRING_AGG(Code, ',') WITHIN GROUP (ORDER BY Id) FROM Parish.Baptism WHERE ParishId = $parishId;"
    Add-Case 'E5-05' 'Codes: a non-member (automatic, code 2); prefix B (B3, a typed code ignored); the parish types its codes: none given, B3, a new code' "201 code 2; 201 B3; options manual, prefix B; 422 Baptism Id Is Required.; 409 A Baptism With This Id Already Exists.; 201; codes 1,2,B3,MAN-..." "$($v.Status); $($b3.Status); manual $(-not $o2.Data.isAutomaticCode) prefix $($o2.Data.codePrefix); $($m1.Status) $($m1.Message); $($m2.Status) $($m2.Message); $($m3.Status); codes $codes" ($v.Status -eq 201 -and $b3.Status -eq 201 -and $o2.Data.isAutomaticCode -eq $false -and $o2.Data.codePrefix -eq 'B' -and $m1.Status -eq 422 -and $m1.Message -eq 'Baptism Id Is Required.' -and $m2.Status -eq 409 -and $m2.Message -eq 'A Baptism With This Id Already Exists.' -and $m3.Status -eq 201 -and $codes -like '1,2,B3,MAN-*')
    #endregion

    #region Read, update, scope
    $g = Invoke-Api $BaseUrl 'GET' 'Baptism' 'GetBaptism' $null $tokens.admin "?id=$zackId"
    $u = Invoke-Api $BaseUrl 'PUT' 'Baptism' 'UpdateBaptism' ($zack + @{ id = $zackId; code = 'CHANGED'; godmotherName = 'Martha Sponsor'; notations = 'Confirmed elsewhere.' }) $tokens.admin
    $g2 = Invoke-Api $BaseUrl 'GET' 'Baptism' 'GetBaptism' $null $tokens.admin "?id=$zackId"
    $t = Invoke-Api $BaseUrl 'PUT' 'Baptism' 'UpdateBaptism' ((New-Baptism @{ memberId = $member3 }) + @{ id = $visitorId }) $tokens.admin
    Add-Case 'E5-06' 'GetBaptism of Zack (member code, family, book references); UpdateBaptism adds a godmother and notations (the code stays); the non-member entry takes Zack' "200 $tag-M3, Zed$tag, 4/17/3; 200 Updated successfully.; code 1, Martha Sponsor, Confirmed elsewhere.; 409" "$($g.Status) $($g.Data.memberCode), $($g.Data.familyName), $($g.Data.bookNumber)/$($g.Data.bookPage)/$($g.Data.entryNumber); $($u.Status) $($u.Message); code $($g2.Data.code), $($g2.Data.godmotherName), $($g2.Data.notations); $($t.Status)" ($g.Status -eq 200 -and $g.Data.memberCode -eq "$tag-M3" -and $g.Data.familyName -eq "Zed$tag" -and $g.Data.bookPage -eq '17' -and $u.Status -eq 200 -and $u.Message -eq 'Updated successfully.' -and $g2.Data.code -eq '1' -and $g2.Data.godmotherName -eq 'Martha Sponsor' -and $g2.Data.notations -eq 'Confirmed elsewhere.' -and $t.Status -eq 409)

    $a = Invoke-Api $BaseUrl 'GET' 'Baptism' 'GetBaptism' $null $tokens.admin2 "?id=$zackId"
    $b = Invoke-Api $BaseUrl 'PUT' 'Baptism' 'UpdateBaptism' ((New-Baptism) + @{ id = $zackId }) $tokens.admin2
    $d = Invoke-Api $BaseUrl 'DELETE' 'Baptism' 'DeleteBaptism' $null $tokens.admin2 "?id=$zackId"
    $e = Invoke-Api $BaseUrl 'GET' 'Baptism' 'GetBaptismCertificate' $null $tokens.admin2 "?id=$zackId"
    $f = Invoke-Api $BaseUrl 'GET' 'Baptism' 'GetBaptisms' $null $tokens.admin2
    Add-Case 'E5-07' 'Scope: parish two cannot read, update, delete or print the entries of parish one, and its list is empty' '404, 404, 404, 404, 0' "$($a.Status), $($b.Status), $($d.Status), $($e.Status), $($f.Data.totalCount)" ($a.Status -eq 404 -and $b.Status -eq 404 -and $d.Status -eq 404 -and $e.Status -eq 404 -and $f.Data.totalCount -eq 0)
    #endregion

    #region Lists
    $l = Invoke-Api $BaseUrl 'GET' 'Baptism' 'GetBaptisms' $null $tokens.reader '?pageNumber=1&pageSize=2'
    $s = Invoke-Api $BaseUrl 'GET' 'Baptism' 'GetBaptisms' $null $tokens.admin "?search=Zed$tag"
    $dr = Invoke-Api $BaseUrl 'GET' 'Baptism' 'GetBaptisms' $null $tokens.admin '?fromDate=2018-01-01&toDate=2018-12-31'
    $sn = Invoke-Api $BaseUrl 'GET' 'Baptism' 'GetBaptisms' $null $tokens.admin '?sortBy=name'
    $big = Invoke-Api $BaseUrl 'GET' 'Baptism' 'GetBaptisms' $null $tokens.admin '?pageSize=100000'
    $bad = Invoke-Api $BaseUrl 'GET' 'Baptism' 'GetBaptisms' $null $tokens.admin '?fromDate=2019-01-01&toDate=2018-01-01'
    $first = @($l.Data.items)[0]
    Add-Case 'E5-08' 'GetBaptisms: the reader reads a page of 2 of 4, the newest first; the search by last name; a 2018 date range; the sort by name; an oversized page; a reversed range' '2 of 4, first 2019-04-14; 1 (Zack, family Zed); 1; first Guest; 400; 400' "$(@($l.Data.items).Count) of $($l.Data.totalCount), first $($first.baptismDate); $($s.Data.totalCount) ($(@($s.Data.items)[0].firstName), $(@($s.Data.items)[0].familyName)); $($dr.Data.totalCount); first $(@($sn.Data.items)[0].lastName); $($big.Status); $($bad.Status)" ($l.Status -eq 200 -and @($l.Data.items).Count -eq 2 -and $l.Data.totalCount -eq 4 -and ([string]$first.baptismDate).StartsWith('2019-04-14') -and $s.Data.totalCount -eq 1 -and @($s.Data.items)[0].firstName -eq 'Zack' -and @($s.Data.items)[0].familyName -eq "Zed$tag" -and $dr.Data.totalCount -eq 1 -and @($sn.Data.items)[0].lastName -eq "Guest$tag" -and $big.Status -eq 400 -and $bad.Status -eq 400)

    $xena = Invoke-Api $BaseUrl 'POST' 'Baptism' 'SaveBaptism' (New-Baptism @{ memberId = $member4; firstName = 'Xena'; lastName = "Xan$tag" }) $tokens.admin
    $pl = Invoke-Api $BaseUrl 'GET' 'Baptism' 'GetBaptisms' $null $tokens.member
    $pg = Invoke-Api $BaseUrl 'GET' 'Baptism' 'GetBaptism' $null $tokens.member "?id=$visitorId"
    $pc = Invoke-Api $BaseUrl 'GET' 'Baptism' 'GetBaptismCertificate' $null $tokens.member "?id=$zackId"
    $pw = Invoke-Api $BaseUrl 'POST' 'Baptism' 'SaveBaptism' (New-Baptism) $tokens.member
    Add-Case 'E5-09' 'Parishioner (role 10, Read Only): the list holds only the own family (Zack, not the visitor or Xena of another family); another entry; the certificate of Zack; a save' '201 Xena; 1 (Zack); 404; 200; 403' "$($xena.Status); $($pl.Data.totalCount) ($(@($pl.Data.items)[0].firstName)); $($pg.Status); $($pc.Status); $($pw.Status)" ($xena.Status -eq 201 -and $pl.Status -eq 200 -and $pl.Data.totalCount -eq 1 -and @($pl.Data.items)[0].id -eq $zackId -and $pg.Status -eq 404 -and $pc.Status -eq 200 -and $pw.Status -eq 403)
    #endregion

    #region Certificate and delete
    $cert = Invoke-Api $BaseUrl 'GET' 'Baptism' 'GetBaptismCertificate' $null $tokens.reader "?id=$zackId"
    $today = (Get-Date).ToUniversalTime().ToString('yyyy-MM-dd')
    Add-Case 'E5-10' 'GetBaptismCertificate (the reader may print): the entry, the parish header, the diocese, the pastor, the issue date, no logo, no file name sent' "200; Zachary, Adam Zed / Zoe Zed$tag, 2018-08-19; E2E Parish $tag, 1 Test Street, Testville, E2E Diocese $tag, Paul Pastor$tag; issued $today; no logo; no logoFileName" "$($cert.Status); $($cert.Data.entry.baptismName), $($cert.Data.entry.fatherName) / $($cert.Data.entry.motherName), $($cert.Data.entry.baptismDate); $($cert.Data.parish.parishName), $($cert.Data.parish.addressLine1), $($cert.Data.parish.city), $($cert.Data.parish.dioceseName), $($cert.Data.parish.pastorName); issued $($cert.Data.issuedOn); logo '$($cert.Data.parish.logo)'; file name in body $($cert.Raw -like '*logoFileName*')" ($cert.Status -eq 200 -and $cert.Data.entry.baptismName -eq 'Zachary' -and $cert.Data.entry.motherName -eq "Zoe Zed$tag" -and ([string]$cert.Data.entry.baptismDate).StartsWith('2018-08-19') -and $cert.Data.parish.parishName -eq "E2E Parish $tag" -and $cert.Data.parish.addressLine1 -eq '1 Test Street' -and $cert.Data.parish.dioceseName -eq "E2E Diocese $tag" -and $cert.Data.parish.pastorName -eq "Paul Pastor$tag" -and ([string]$cert.Data.issuedOn).StartsWith($today) -and $null -eq $cert.Data.parish.logo -and -not ($cert.Raw -like '*logoFileName*'))

    $d = Invoke-Api $BaseUrl 'DELETE' 'Baptism' 'DeleteBaptism' $null $tokens.admin "?id=$zackId"
    $again = Invoke-Api $BaseUrl 'DELETE' 'Baptism' 'DeleteBaptism' $null $tokens.admin "?id=$zackId"
    $rd = Invoke-Api $BaseUrl 'DELETE' 'Baptism' 'DeleteBaptism' $null $tokens.reader "?id=$visitorId"
    $gm = Invoke-Api $BaseUrl 'GET' 'Baptism' 'GetBaptismMember' $null $tokens.admin "?memberId=$member3"
    $readd = Invoke-Api $BaseUrl 'POST' 'Baptism' 'SaveBaptism' $zack $tokens.admin
    Add-Case 'E5-11' 'DeleteBaptism of Zack; a second delete; the reader deletes; the prefill no longer finds a baptism; Zack can be entered again' '200 Deleted successfully.; 404; 403; no baptism; 201' "$($d.Status) $($d.Message); $($again.Status); $($rd.Status); baptism '$($gm.Data.baptismId)'; $($readd.Status)" ($d.Status -eq 200 -and $d.Message -eq 'Deleted successfully.' -and $again.Status -eq 404 -and $rd.Status -eq 403 -and $null -eq $gm.Data.baptismId -and $readd.Status -eq 201)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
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
     + (SELECT COUNT(*) FROM Parish.Baptism WHERE LastName LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.Member WHERE Code LIKE N'$tag%') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'E5-99' 'Cleanup: the test diocese, parishes, setting, counters, role, rights, families, members, baptisms and accounts are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
