# End-to-end checks of Parish phase 5 step D (the Anointing of the Sick and the Bereavement and Funerals registers; the funeral marks the member and the sign-in
# account inactive and a delete or a move restores them, P31) against a running Parish API and the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase5-anointing-funeral.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with two parishes (parish one with a pastor), a reader role with Read Only on Anointing Of The Sick and Bereavement And
# Funerals, Read Only on both for the parishioner role 10 of parish one, two administrators, a reader, a pastor and a parishioner with sign-in (e-mails ending
# @e2e.catholicconnect.local, random passwords generated here), two families with three members in parish one (Zoe the parishioner, Zack, Xena) and one member in
# parish two, and removes everything it created in the finally block. No existing row is changed.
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

function New-Anointing([hashtable]$changes = @{})
{
    $entry = @{ firstName = 'Visitor'; lastName = "Guest$tag"; anointingDate = '2024-02-03'; place = 'Testville'; ministerName = "Paul Pastor$tag" }
    foreach ($key in $changes.Keys) { $entry[$key] = $changes[$key] }
    return $entry
}

function New-Funeral([hashtable]$changes = @{})
{
    $entry = @{ firstName = 'Visitor'; lastName = "Guest$tag"; dateOfDeath = '2024-02-03'; placeOfDeath = 'Home'; place = "E2E Parish $tag"; burialDate = '2024-02-05'; ministerName = "Paul Pastor$tag" }
    foreach ($key in $changes.Keys) { $entry[$key] = $changes[$key] }
    return $entry
}

function Get-Active([string]$memberCode) { return Get-Scalar "SELECT CAST(m.IsActive AS varchar(1)) + '/' + ISNULL(CAST(u.IsActive AS varchar(1)), '-') FROM Parish.Member AS m LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId WHERE m.Code = N'$memberCode';" }
#endregion

$tag = "e5d$(Get-Random -Minimum 100000 -Maximum 999999)"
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
-- The reader role and the parishioner role 10: Read Only on Anointing Of The Sick (14) and Bereavement And Funerals (15) in parish one.
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @ReaderRoleId, 14, 2), (@ParishId, @ReaderRoleId, 15, 2), (@ParishId, 10, 14, 2), (@ParishId, 10, 15, 2);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId) VALUES
 (@ParishId,  N'$tag-F1', N'Zed$tag', N'5551110000', N'$tag.f1$domain', N'1 Family Road', N'Testville', N'12345', 1),
 (@ParishId,  N'$tag-F3', N'Xan$tag', N'5553330000', N'$tag.f3$domain', N'3 Family Road', N'Testville', N'12345', 1),
 (@Parish2Id, N'$tag-F2', N'Yod$tag', N'5552220000', N'$tag.f2$domain', N'2 Family Road', N'Otherville', N'12346', 1);
DECLARE @Family1 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F1'), @Family2 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F2'),
        @Family3 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F3');
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, HasPortalAccess) VALUES
 (@ParishId,  @Family1, (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.member)'), N'$tag-M1', N'Zoe', N'Zed$tag', '1950-01-01', 1, 1, 1, N'5551110001', 1, 1),
 (@ParishId,  @Family1, NULL, N'$tag-M3', N'Zack', N'Zed$tag', '1940-07-09', 0, 1, 1, N'5551110003', 1, 0),
 (@ParishId,  @Family3, NULL, N'$tag-M4', N'Xena', N'Xan$tag', '1945-02-03', 1, 1, 1, N'5553330001', 1, 0),
 (@Parish2Id, @Family2, NULL, N'$tag-M2', N'Yuri', N'Yod$tag', '1941-01-01', 0, 1, 1, N'5552220001', 1, 0);
-- Zoe, the parishioner with sign-in, is the head of family Zed: since script 849 (phase 16 step B, F4) only the head sees the family's entries.
UPDATE Parish.Family SET HeadMemberId = (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1') WHERE Id = @Family1;
SELECT CAST(@ParishId AS varchar(12)) + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1') AS varchar(12)) + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M2') AS varchar(12))
     + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M3') AS varchar(12)) + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M4') AS varchar(12));
"@
    $ids = (Get-Scalar $setup).Split('|')
    $parishId = [int]$ids[0]; $zoeMember = [int]$ids[1]; $member2 = [int]$ids[2]; $zackMember = [int]$ids[3]; $xenaMember = [int]$ids[4]

    $tokens = @{}
    $signIns = @()
    foreach ($who in @('admin', 'admin2', 'reader', 'member'))
    {
        $password = switch ($who) { 'reader' { $passReader } 'member' { $passMember } default { $passAdmin } }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'E5D-01' 'Setup: the two administrators, the reader and the parishioner (role 10) sign in' '200 x4' "$($signIns -join ', ')" (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region Access and defaults
    $r = Invoke-Api $BaseUrl 'GET' 'Anointing' 'GetAnointings' $null ''
    $c = Invoke-Api $BaseUrl 'GET' 'Funeral' 'GetFuneralCertificate' $null '' '?id=1'
    $nc = Invoke-Api $BaseUrl 'GET' 'Anointing' 'GetAnointingCertificate' $null $tokens.admin '?id=1'
    $oa = Invoke-Api $BaseUrl 'GET' 'Anointing' 'GetAnointingOptions' $null $tokens.admin
    $of = Invoke-Api $BaseUrl 'GET' 'Funeral' 'GetFuneralOptions' $null $tokens.admin
    $g = Invoke-Api $BaseUrl 'GET' 'Anointing' 'GetAnointingMember' $null $tokens.admin "?memberId=$zackMember"
    $ps = Invoke-Api $BaseUrl 'GET' 'Funeral' 'SearchFuneralMembers' $null $tokens.member "?search=Zed$tag"
    Add-Case 'E5D-02' 'No token on GetAnointings and GetFuneralCertificate; the anointing register has no certificate action; the defaults of both forms; the prefill of Zack; the parishioner searches' "401, 401; 404; automatic, Paul Pastor$tag (x2); Zack Zed$tag; 403" "$($r.Status), $($c.Status); $($nc.Status); $($oa.Data.isAutomaticCode) $($oa.Data.pastorName) / $($of.Data.isAutomaticCode) $($of.Data.pastorName); $($g.Data.firstName) $($g.Data.lastName); $($ps.Status)" ($r.Status -eq 401 -and $c.Status -eq 401 -and $nc.Status -eq 404 -and $oa.Data.isAutomaticCode -eq $true -and $oa.Data.pastorName -eq "Paul Pastor$tag" -and $of.Data.isAutomaticCode -eq $true -and $of.Data.pastorName -eq "Paul Pastor$tag" -and $g.Data.firstName -eq 'Zack' -and $ps.Status -eq 403)
    #endregion

    #region Anointing
    $zackAnointing = New-Anointing @{ memberId = $zackMember; firstName = 'Zack'; lastName = "Zed$tag"; anointingDate = '2025-03-01'; location = 'City Hospital'; massDate = '2025-03-02' }
    $a1 = Invoke-Api $BaseUrl 'POST' 'Anointing' 'SaveAnointing' $zackAnointing $tokens.admin
    $a1Id = [int]$a1.Data
    $a2 = Invoke-Api $BaseUrl 'POST' 'Anointing' 'SaveAnointing' $zackAnointing $tokens.admin
    $a3 = Invoke-Api $BaseUrl 'POST' 'Anointing' 'SaveAnointing' (New-Anointing @{ memberId = $zackMember; firstName = 'Zack'; lastName = "Zed$tag"; anointingDate = '2025-09-01' }) $tokens.admin
    $a3Id = [int]$a3.Data
    $a4 = Invoke-Api $BaseUrl 'POST' 'Anointing' 'SaveAnointing' (New-Anointing) $tokens.admin
    $a5 = Invoke-Api $BaseUrl 'POST' 'Anointing' 'SaveAnointing' (New-Anointing) $tokens.reader
    $a6 = Invoke-Api $BaseUrl 'POST' 'Anointing' 'SaveAnointing' (New-Anointing @{ memberId = $member2 }) $tokens.admin
    $a7 = Invoke-Api $BaseUrl 'POST' 'Anointing' 'SaveAnointing' (New-Anointing @{ massDate = (Get-Date).AddDays(5).ToString('yyyy-MM-dd') }) $tokens.admin
    $codes = Get-Scalar "SELECT STRING_AGG(Code, ',') WITHIN GROUP (ORDER BY Id) FROM Parish.AnointingOfTheSick WHERE ParishId = $parishId;"
    Add-Case 'E5D-03' 'SaveAnointing: Zack; Zack on the same date; Zack on another date; a non-member; the reader saves; a member of parish two; a Mass date in the future' '201 Saved successfully.; 409 This Member Already Has An Anointing Of The Sick Entry On This Date.; 201; 201; 403; 422; 400 Date Of The Mass Cannot Be In The Future.; codes 1,2,3' "$($a1.Status) $($a1.Message); $($a2.Status) $($a2.Message); $($a3.Status); $($a4.Status); $($a5.Status); $($a6.Status); $($a7.Status); codes $codes" ($a1.Status -eq 201 -and $a1.Message -eq 'Saved successfully.' -and $a2.Status -eq 409 -and $a2.Message -eq 'This Member Already Has An Anointing Of The Sick Entry On This Date.' -and $a3.Status -eq 201 -and $a4.Status -eq 201 -and $a5.Status -eq 403 -and $a6.Status -eq 422 -and $a7.Status -eq 400 -and $a7.Raw -like '*Date Of The Mass Cannot Be In The Future.*' -and $codes -eq '1,2,3')

    $ga = Invoke-Api $BaseUrl 'GET' 'Anointing' 'GetAnointing' $null $tokens.admin "?id=$a1Id"
    $ua = Invoke-Api $BaseUrl 'PUT' 'Anointing' 'UpdateAnointing' ($zackAnointing + @{ id = $a1Id; code = 'CHANGED'; remarks = 'Viaticum given.' }) $tokens.admin
    $ga2 = Invoke-Api $BaseUrl 'GET' 'Anointing' 'GetAnointing' $null $tokens.admin "?id=$a1Id"
    $ud = Invoke-Api $BaseUrl 'PUT' 'Anointing' 'UpdateAnointing' ((New-Anointing @{ memberId = $zackMember; firstName = 'Zack'; lastName = "Zed$tag"; anointingDate = '2025-03-01' }) + @{ id = $a3Id }) $tokens.admin
    $l = Invoke-Api $BaseUrl 'GET' 'Anointing' 'GetAnointings' $null $tokens.reader '?pageNumber=1&pageSize=2'
    $s = Invoke-Api $BaseUrl 'GET' 'Anointing' 'GetAnointings' $null $tokens.admin "?search=Zed$tag&sortBy=anointingDate"
    $bad = Invoke-Api $BaseUrl 'GET' 'Anointing' 'GetAnointings' $null $tokens.admin '?fromDate=2019-01-01&toDate=2018-01-01'
    $first = @($l.Data.items)[0]
    Add-Case 'E5D-04' 'GetAnointing (member code, location, Mass date); UpdateAnointing adds remarks (the code stays); the second entry moved onto the first date; the reader reads page 1 of size 2 of 3; the search by last name sorted by date; a reversed range' "200 $tag-M3 City Hospital 2025-03-02; 200 Updated successfully.; code 1, Viaticum given.; 409; 2 of 3, first Zack 2025-09-01; 2 (2025-03-01 first); 400" "$($ga.Status) $($ga.Data.memberCode) $($ga.Data.location) $($ga.Data.massDate); $($ua.Status) $($ua.Message); code $($ga2.Data.code), $($ga2.Data.remarks); $($ud.Status); $(@($l.Data.items).Count) of $($l.Data.totalCount), first $($first.firstName) $($first.anointingDate); $($s.Data.totalCount) ($(@($s.Data.items)[0].anointingDate) first); $($bad.Status)" ($ga.Status -eq 200 -and $ga.Data.memberCode -eq "$tag-M3" -and $ga.Data.location -eq 'City Hospital' -and ([string]$ga.Data.massDate).StartsWith('2025-03-02') -and $ua.Status -eq 200 -and $ua.Message -eq 'Updated successfully.' -and $ga2.Data.code -eq '1' -and $ga2.Data.remarks -eq 'Viaticum given.' -and $ud.Status -eq 409 -and @($l.Data.items).Count -eq 2 -and $l.Data.totalCount -eq 3 -and $first.firstName -eq 'Zack' -and ([string]$first.anointingDate).StartsWith('2025-09-01') -and $s.Data.totalCount -eq 2 -and ([string]@($s.Data.items)[0].anointingDate).StartsWith('2025-03-01') -and $bad.Status -eq 400)
    #endregion

    #region Funeral saves, codes and the deactivation
    $zackFuneral = New-Funeral @{ memberId = $zackMember; firstName = 'Zack'; lastName = "Zed$tag"; dateOfDeath = '2026-01-05'; placeOfDeath = 'City Hospital'; causeOfDeath = 'Age'; spouseName = "Zoe Zed$tag"; burialDate = '2026-01-07'; burialPlace = 'Town Cemetery' }
    $before = Get-Active "$tag-M3"
    $f1 = Invoke-Api $BaseUrl 'POST' 'Funeral' 'SaveFuneral' $zackFuneral $tokens.admin
    $zackFuneralId = [int]$f1.Data
    $after = Get-Active "$tag-M3"
    $f2 = Invoke-Api $BaseUrl 'POST' 'Funeral' 'SaveFuneral' $zackFuneral $tokens.admin
    $f3 = Invoke-Api $BaseUrl 'POST' 'Funeral' 'SaveFuneral' (New-Funeral @{ burialDate = '2024-02-01' }) $tokens.admin
    $f4 = Invoke-Api $BaseUrl 'POST' 'Funeral' 'SaveFuneral' (New-Funeral) $tokens.reader
    Invoke-Sql "INSERT INTO Parish.ParishSetting (ParishId, IsAutomaticCode, BereavementCodePrefix) VALUES ($parishId, 1, N'BF');" | Out-Null
    $v = Invoke-Api $BaseUrl 'POST' 'Funeral' 'SaveFuneral' (New-Funeral @{ code = 'IGNORED' }) $tokens.admin
    Invoke-Sql "UPDATE Parish.ParishSetting SET IsAutomaticCode = 0 WHERE ParishId = $parishId;" | Out-Null
    $n1 = Invoke-Api $BaseUrl 'POST' 'Funeral' 'SaveFuneral' (New-Funeral @{ firstName = 'Manual' }) $tokens.admin
    $n2 = Invoke-Api $BaseUrl 'POST' 'Funeral' 'SaveFuneral' (New-Funeral @{ firstName = 'Manual'; code = 'BF2' }) $tokens.admin
    $n3 = Invoke-Api $BaseUrl 'POST' 'Funeral' 'SaveFuneral' (New-Funeral @{ firstName = 'Manual'; dateOfDeath = '2022-05-07'; burialDate = '2022-05-09'; code = "MAN-$tag".Substring(0, 12) }) $tokens.admin
    Invoke-Sql "UPDATE Parish.ParishSetting SET IsAutomaticCode = 1 WHERE ParishId = $parishId;" | Out-Null
    $codes = Get-Scalar "SELECT STRING_AGG(Code, ',') WITHIN GROUP (ORDER BY Id) FROM Parish.Funeral WHERE ParishId = $parishId;"
    Add-Case 'E5D-05' 'SaveFuneral: Zack (member active before, inactive after); Zack again; a burial before the death; the reader saves; prefix BF; the parish types its codes: none, BF2 again, a new code' '201 Saved successfully.; 1/- then 0/-; 409 This Member Already Has A Funeral Entry.; 400 Date Of Burial Cannot Be Before The Date Of Death.; 403; 201; 422 Funeral Id Is Required.; 409 A Funeral Entry With This Id Already Exists.; 201; codes 1,BF2,MAN-...' "$($f1.Status) $($f1.Message); $before then $after; $($f2.Status) $($f2.Message); $($f3.Status); $($f4.Status); $($v.Status); $($n1.Status) $($n1.Message); $($n2.Status) $($n2.Message); $($n3.Status); codes $codes" ($f1.Status -eq 201 -and $f1.Message -eq 'Saved successfully.' -and $before -eq '1/-' -and $after -eq '0/-' -and $f2.Status -eq 409 -and $f2.Message -eq 'This Member Already Has A Funeral Entry.' -and $f3.Status -eq 400 -and $f3.Raw -like '*Date Of Burial Cannot Be Before The Date Of Death.*' -and $f4.Status -eq 403 -and $v.Status -eq 201 -and $n1.Status -eq 422 -and $n1.Message -eq 'Funeral Id Is Required.' -and $n2.Status -eq 409 -and $n2.Message -eq 'A Funeral Entry With This Id Already Exists.' -and $n3.Status -eq 201 -and $codes -like '1,BF2,MAN-*')
    #endregion

    #region Parishioner and scope
    $pa = Invoke-Api $BaseUrl 'GET' 'Anointing' 'GetAnointings' $null $tokens.member
    $pf = Invoke-Api $BaseUrl 'GET' 'Funeral' 'GetFunerals' $null $tokens.member
    $pg = Invoke-Api $BaseUrl 'GET' 'Funeral' 'GetFuneral' $null $tokens.member "?id=$([int]$v.Data)"
    $pk = Invoke-Api $BaseUrl 'GET' 'Funeral' 'GetFuneralCertificate' $null $tokens.member "?id=$zackFuneralId"
    $pw = Invoke-Api $BaseUrl 'POST' 'Anointing' 'SaveAnointing' (New-Anointing) $tokens.member
    Add-Case 'E5D-06' 'Parishioner (role 10, Read Only): the anointing list holds the own family only (Zack x2); the funeral list (Zack); a non-member funeral; the certificate of Zack; a save' '2, 1; 404; 200; 403' "$($pa.Data.totalCount), $($pf.Data.totalCount); $($pg.Status); $($pk.Status); $($pw.Status)" ($pa.Status -eq 200 -and $pa.Data.totalCount -eq 2 -and $pf.Data.totalCount -eq 1 -and @($pf.Data.items)[0].id -eq $zackFuneralId -and $pg.Status -eq 404 -and $pk.Status -eq 200 -and $pw.Status -eq 403)

    $x1 = Invoke-Api $BaseUrl 'GET' 'Anointing' 'GetAnointing' $null $tokens.admin2 "?id=$a1Id"
    $x2 = Invoke-Api $BaseUrl 'PUT' 'Funeral' 'UpdateFuneral' ((New-Funeral) + @{ id = $zackFuneralId }) $tokens.admin2
    $x3 = Invoke-Api $BaseUrl 'DELETE' 'Funeral' 'DeleteFuneral' $null $tokens.admin2 "?id=$zackFuneralId"
    $x4 = Invoke-Api $BaseUrl 'GET' 'Funeral' 'GetFuneralCertificate' $null $tokens.admin2 "?id=$zackFuneralId"
    $x5 = Invoke-Api $BaseUrl 'DELETE' 'Anointing' 'DeleteAnointing' $null $tokens.admin2 "?id=$a1Id"
    $x6 = Invoke-Api $BaseUrl 'GET' 'Funeral' 'GetFunerals' $null $tokens.admin2
    $stillInactive = Get-Active "$tag-M3"
    Add-Case 'E5D-07' 'Scope: parish two cannot read, update, delete or print the entries of parish one, its lists are empty, and Zack stays inactive' '404, 404, 404, 404, 404, 0; 0/-' "$($x1.Status), $($x2.Status), $($x3.Status), $($x4.Status), $($x5.Status), $($x6.Data.totalCount); $stillInactive" ($x1.Status -eq 404 -and $x2.Status -eq 404 -and $x3.Status -eq 404 -and $x4.Status -eq 404 -and $x5.Status -eq 404 -and $x6.Data.totalCount -eq 0 -and $stillInactive -eq '0/-')
    #endregion

    #region Certificate
    $today = (Get-Date).ToUniversalTime().ToString('yyyy-MM-dd')
    $cf = Invoke-Api $BaseUrl 'GET' 'Funeral' 'GetFuneralCertificate' $null $tokens.reader "?id=$zackFuneralId"
    Add-Case 'E5D-08' 'Death and burial certificate (the reader may print): Zack with the dates, places, cause and spouse, the parish header; no logo file name sent' "200 Zack, 2026-01-05 City Hospital, Age, Zoe Zed$tag, 2026-01-07 Town Cemetery, E2E Parish $tag, Paul Pastor$tag, issued $today; no logoFileName" "$($cf.Status) $($cf.Data.entry.firstName), $($cf.Data.entry.dateOfDeath) $($cf.Data.entry.placeOfDeath), $($cf.Data.entry.causeOfDeath), $($cf.Data.entry.spouseName), $($cf.Data.entry.burialDate) $($cf.Data.entry.burialPlace), $($cf.Data.parish.parishName), $($cf.Data.parish.pastorName), issued $($cf.Data.issuedOn); file name in body $($cf.Raw -like '*logoFileName*')" ($cf.Status -eq 200 -and $cf.Data.entry.firstName -eq 'Zack' -and ([string]$cf.Data.entry.dateOfDeath).StartsWith('2026-01-05') -and $cf.Data.entry.placeOfDeath -eq 'City Hospital' -and $cf.Data.entry.spouseName -eq "Zoe Zed$tag" -and ([string]$cf.Data.entry.burialDate).StartsWith('2026-01-07') -and $cf.Data.entry.burialPlace -eq 'Town Cemetery' -and $cf.Data.parish.parishName -eq "E2E Parish $tag" -and $cf.Data.parish.pastorName -eq "Paul Pastor$tag" -and ([string]$cf.Data.issuedOn).StartsWith($today) -and -not ($cf.Raw -like '*logoFileName*'))
    #endregion

    #region The sign-in account of a deceased member
    $zoeFuneral = New-Funeral @{ memberId = $zoeMember; firstName = 'Zoe'; lastName = "Zed$tag"; dateOfDeath = '2026-02-01'; burialDate = '2026-02-03' }
    $z1 = Invoke-Api $BaseUrl 'POST' 'Funeral' 'SaveFuneral' $zoeFuneral $tokens.admin
    $zoeFuneralId = [int]$z1.Data
    $zoeAfter = Get-Active "$tag-M1"
    $si1 = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail.member; password = $passMember } ''
    $mv = Invoke-Api $BaseUrl 'PUT' 'Funeral' 'UpdateFuneral' ((New-Funeral @{ memberId = $xenaMember; firstName = 'Xena'; lastName = "Xan$tag"; dateOfDeath = '2026-02-01'; burialDate = '2026-02-03' }) + @{ id = $zoeFuneralId }) $tokens.admin
    $zoeBack = Get-Active "$tag-M1"; $xenaAfter = Get-Active "$tag-M4"
    $si2 = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail.member; password = $passMember } ''
    $dx = Invoke-Api $BaseUrl 'DELETE' 'Funeral' 'DeleteFuneral' $null $tokens.admin "?id=$zoeFuneralId"
    $xenaBack = Get-Active "$tag-M4"
    Add-Case 'E5D-09' 'The funeral of Zoe (a parishioner with sign-in): member and account inactive, her sign-in refused; the funeral moved to Xena: Zoe and her account active again and she signs in, Xena inactive; the delete makes Xena active again' '201; 0/0; not 200; 200; 1/1, 0/-; 200; 200; 1/-' "$($z1.Status); $zoeAfter; $($si1.Status); $($mv.Status); $zoeBack, $xenaAfter; $($si2.Status); $($dx.Status); $xenaBack" ($z1.Status -eq 201 -and $zoeAfter -eq '0/0' -and $si1.Status -ne 200 -and $mv.Status -eq 200 -and $zoeBack -eq '1/1' -and $xenaAfter -eq '0/-' -and $si2.Status -eq 200 -and $dx.Status -eq 200 -and $xenaBack -eq '1/-')
    #endregion

    #region Deletes
    $rd = Invoke-Api $BaseUrl 'DELETE' 'Funeral' 'DeleteFuneral' $null $tokens.reader "?id=$zackFuneralId"
    $d1 = Invoke-Api $BaseUrl 'DELETE' 'Funeral' 'DeleteFuneral' $null $tokens.admin "?id=$zackFuneralId"
    $zackBack = Get-Active "$tag-M3"
    $again = Invoke-Api $BaseUrl 'DELETE' 'Funeral' 'DeleteFuneral' $null $tokens.admin "?id=$zackFuneralId"
    $d2 = Invoke-Api $BaseUrl 'DELETE' 'Anointing' 'DeleteAnointing' $null $tokens.admin "?id=$a1Id"
    $readd = Invoke-Api $BaseUrl 'POST' 'Anointing' 'SaveAnointing' $zackAnointing $tokens.admin
    Add-Case 'E5D-10' 'Deletes: the reader deletes; the funeral of Zack (active again); a second delete; the first anointing of Zack; the same date can be entered again' '403; 200 Deleted successfully., 1/-; 404; 200 Deleted successfully.; 201' "$($rd.Status); $($d1.Status) $($d1.Message), $zackBack; $($again.Status); $($d2.Status) $($d2.Message); $($readd.Status)" ($rd.Status -eq 403 -and $d1.Status -eq 200 -and $d1.Message -eq 'Deleted successfully.' -and $zackBack -eq '1/-' -and $again.Status -eq 404 -and $d2.Status -eq 200 -and $d2.Message -eq 'Deleted successfully.' -and $readd.Status -eq 201)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DELETE x FROM Parish.Funeral AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE a FROM Parish.AnointingOfTheSick AS a INNER JOIN dbo.Parish AS p ON p.Id = a.ParishId WHERE p.DioceseId = @DioceseId;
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
     + (SELECT COUNT(*) FROM Parish.AnointingOfTheSick WHERE LastName LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.Funeral WHERE LastName LIKE N'%$tag')
     + (SELECT COUNT(*) FROM Parish.Member WHERE Code LIKE N'$tag%') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'E5D-99' 'Cleanup: the test diocese, parishes, setting, counters, role, rights, families, members, registers and accounts are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
