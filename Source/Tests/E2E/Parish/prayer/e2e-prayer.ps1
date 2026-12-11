# End-to-end checks of the parish prayer wall (scripts 858 to 860; PrayerWallController, the member page, feature 131 "Prayer"; PrayerRequestController, the staff tabs, feature 130)
# against a running Parish API and the development database. It also checks what the prototype https://demo.optionc.com/parish/prayer.html#prayer shows: the wall with its category
# filter, "I prayed" (a toggle), the form with an anonymous flag and the Prayers of the Faithful flag, "My prayer requests", and "Shared with N prayer-chain members".
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-prayer.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with two parishes, an administrator (role 1) per parish, a reader role with Read Only on Prayer (131), and two parishioners of role 10
# with sign-in (e-mails ending @e2e.catholicconnect.local, random passwords generated here; one parishioner has a member row, the other has none), and removes everything it created
# in the finally block. The rights are the default rows of script 858 (131: Read/Write for the staff roles and role 10; 130: staff only). No existing row is changed.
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

function Find-Item($answer, [int]$id) { return @($answer.Data.items) | Where-Object { $_.id -eq $id } | Select-Object -First 1 }
#endregion

$tag = "ep$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passReader = New-Password; $passMember = New-Password
$mail = @{ admin = "$tag.admin$domain"; admin2 = "$tag.admin2$domain"; reader = "$tag.reader$domain"; zoe = "$tag.zoe$domain"; xena = "$tag.xena$domain" }
# Category codes: 1 Healing, 2 Repose of the soul, 3 Family, 4 Thanksgiving, 5 Guidance, 6 Other. Audience: 1 Prayer wall, 2 Prayer chain only, 3 Clergy only. Status: 1 Active, 2 Closed, 3 Hidden.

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
 (@DioceseId, @ParishId,  N'$($mail.admin)',  @pa, N'Paul', N'Pastor$tag', 1, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)', @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.reader)', @pr, N'E2E', N'Reader', @ReaderRoleId, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.zoe)',    @pm, N'Zoe', N'Zed$tag', 10, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.xena)',   @pm, N'Xena', N'Xan$tag', 10, 1, 0, 0, 1);
-- The reader role: Read Only on Prayer (131).
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @ReaderRoleId, 131, 2);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId) VALUES
 (@ParishId, N'$tag-F1', N'Zed$tag', N'5551110000', N'$tag.f1$domain', N'1 Family Road', N'Testville', N'12345', 1),
 (@Parish2Id, N'$tag-F2', N'Other$tag', N'5552220000', N'$tag.f2$domain', N'2 Family Road', N'Otherville', N'12346', 1);
DECLARE @Family1 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F1'), @Family2 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F2');
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, HasPortalAccess, Email) VALUES
 (@ParishId, @Family1, (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.zoe)'), N'$tag-M1', N'Zoe', N'Zed$tag', '1980-01-01', 1, 1, 1, N'5551110001', 1, 1, NULL),
 (@ParishId, @Family1, NULL, N'$tag-M2', N'Zack', N'Zed$tag', '2010-03-02', 0, 1, 1, N'5551110003', 1, 0, N'$tag.zack$domain'),
 (@Parish2Id, @Family2, NULL, N'$tag-M3', N'Olga', N'Other$tag', '1985-02-03', 1, 1, 1, N'5552220001', 1, 0, NULL);
SELECT CONCAT(@ParishId, '|', @Parish2Id, '|', (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1'), '|', (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M2'), '|', (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M3'));
"@
    $ids = (Get-Scalar $setup).Split('|')
    $parishId = [int]$ids[0]; $parish2Id = [int]$ids[1]; $zoeMember = [int]$ids[2]; $zackMember = [int]$ids[3]; $olgaMember = [int]$ids[4]

    $tokens = @{}
    $signIns = @()
    foreach ($who in @('admin', 'admin2', 'reader', 'zoe', 'xena'))
    {
        $password = switch ($who) { 'reader' { $passReader } { $_ -in @('zoe', 'xena') } { $passMember } default { $passAdmin } }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'EPR-01' 'Setup: the two administrators, the reader and the two parishioners (role 10) sign in' '200 x5' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region Access
    $a0 = Invoke-Api $BaseUrl 'GET' 'PrayerWall' 'GetPrayerWall' $null ''
    $a1 = Invoke-Api $BaseUrl 'GET' 'PrayerWall' 'GetPrayerWall' $null $tokens.zoe
    $a2 = Invoke-Api $BaseUrl 'GET' 'PrayerRequest' 'GetPrayerRequests' $null $tokens.zoe
    $a3 = Invoke-Api $BaseUrl 'GET' 'PrayerRequest' 'GetPrayerChainMembers' $null $tokens.zoe
    $a4 = Invoke-Api $BaseUrl 'POST' 'PrayerWall' 'SavePrayerRequest' @{ prayFor = 'Read only'; category = 1; intention = 'x'; audience = 1 } $tokens.reader
    $a5 = Invoke-Api $BaseUrl 'GET' 'PrayerWall' 'GetPrayerWall' $null $tokens.reader
    $a6 = Invoke-Api $BaseUrl 'GET' 'PrayerRequest' 'GetPrayerRequests' $null $tokens.admin
    Add-Case 'EPR-02' 'Access: no token; a parishioner (role 10, Read/Write on 131) reads the wall but not the staff list or the chain (no right on 130); the reader (Read Only on 131) reads the wall but cannot send a request; the administrator reads the staff list' '401; 200; 403; 403; 403; 200; 200' "$($a0.Status); $($a1.Status); $($a2.Status); $($a3.Status); $($a4.Status); $($a5.Status); $($a6.Status)" ($a0.Status -eq 401 -and $a1.Status -eq 200 -and $a2.Status -eq 403 -and $a3.Status -eq 403 -and $a4.Status -eq 403 -and $a5.Status -eq 200 -and $a6.Status -eq 200)
    #endregion

    #region Validation (the form of the prototype: only Pray for is required)
    $v1 = Invoke-Api $BaseUrl 'POST' 'PrayerWall' 'SavePrayerRequest' @{ prayFor = ''; category = 1; intention = ''; postedAs = ''; audience = 1 } $tokens.zoe
    $v2 = Invoke-Api $BaseUrl 'POST' 'PrayerWall' 'SavePrayerRequest' @{ prayFor = ('a' * 151); category = 1; intention = ('b' * 401); postedAs = ('c' * 101); audience = 1 } $tokens.zoe
    $v3 = Invoke-Api $BaseUrl 'POST' 'PrayerWall' 'SavePrayerRequest' @{ prayFor = 'Robert'; category = 9; intention = 'x'; audience = 7 } $tokens.zoe
    $v4 = Invoke-Api $BaseUrl 'POST' 'PrayerWall' 'SavePrayerRequest' @{ prayFor = ('a' * 150); category = 6; intention = ('b' * 400); postedAs = ('c' * 100); audience = 3 } $tokens.xena
    $clergyLimit = [int]$v4.Data
    Add-Case 'EPR-03' 'Validation: an empty Pray for (the empty intention and Posted as are fine); 151, 401 and 101 characters; category 9 and audience 7; the limits themselves (150, 400 and 100) are accepted' '400 with the required message and no intention message; 400 with the three length messages; 400 with both invalid messages; 201' "$($v1.Status); $($v2.Status); $($v3.Status); $($v4.Status)" ($v1.Status -eq 400 -and $v1.Raw -like '*Pray for is required.*' -and $v1.Raw -notlike '*intention*' -and $v2.Status -eq 400 -and $v2.Raw -like '*Pray for must be 150 characters or fewer.*' -and $v2.Raw -like '*Your intention must be 400 characters or fewer.*' -and $v2.Raw -like '*Posted as must be 100 characters or fewer.*' -and $v3.Status -eq 400 -and $v3.Raw -like '*The selected category is not valid.*' -and $v3.Raw -like '*The selected audience is not valid.*' -and $v4.Status -eq 201 -and $clergyLimit -gt 0)
    #endregion

    #region Saves
    $s1 = Invoke-Api $BaseUrl 'POST' 'PrayerWall' 'SavePrayerRequest' @{ prayFor = 'My sister Lisa'; category = 1; intention = 'Strength and peace as she begins chemotherapy.'; postedAs = 'Tom & Jenny'; audience = 1; isAnonymous = $false; includeInPrayersOfFaithful = $true } $tokens.zoe
    $lisa = [int]$s1.Data
    $s2 = Invoke-Api $BaseUrl 'POST' 'PrayerWall' 'SavePrayerRequest' @{ prayFor = 'Our daughter Rose'; category = 4; intention = 'In thanksgiving for her safe arrival.'; audience = 1; isAnonymous = $true } $tokens.xena
    $rose = [int]$s2.Data
    $s3 = Invoke-Api $BaseUrl 'POST' 'PrayerWall' 'SavePrayerRequest' @{ prayFor = 'The chain'; category = 3; intention = ''; audience = 2 } $tokens.zoe
    $chainRequest = [int]$s3.Data
    $s4 = Invoke-Api $BaseUrl 'POST' 'PrayerWall' 'SavePrayerRequest' @{ prayFor = 'A vocation'; category = 5; intention = 'For a young man discerning the priesthood.'; audience = 1 } $tokens.admin2
    $otherParish = [int]$s4.Data
    $row = (Get-Scalar "SELECT CONCAT(ParishId, '|', UserId, '|', ISNULL(CAST(MemberId AS varchar(12)), 'NULL'), '|', Status, '|', PrayedCount, '|', IncludeInPrayersOfFaithful, '|', CASE WHEN ExpiresAt > DATEADD(DAY, 29, SYSUTCDATETIME()) AND ExpiresAt < DATEADD(DAY, 31, SYSUTCDATETIME()) THEN 'wall30' ELSE 'other' END) FROM Parish.PrayerRequest WHERE Id = $lisa;").Split('|')
    $roseRow = (Get-Scalar "SELECT CONCAT(ISNULL(CAST(MemberId AS varchar(12)), 'NULL'), '|', IsAnonymous) FROM Parish.PrayerRequest WHERE Id = $rose;").Split('|')
    $chainExpiry = Get-Scalar "SELECT ISNULL(CAST(ExpiresAt AS varchar(30)), 'NULL') FROM Parish.PrayerRequest WHERE Id = $chainRequest;"
    Add-Case 'EPR-04' "Saves: Zoe's wall request (Prayers of the Faithful), Xena's anonymous request (no member row), Zoe's prayer chain request, a request in parish two; the stored row belongs to the token's parish and user, holds Zoe's member, is Active with 0 prayers and expires in 30 days; the chain request has no expiry" "201 Saved successfully. x4; Zoe's parish and member, 3, 1, 0, 1, wall30; Xena: NULL 1; chain NULL" "$($s1.Status) $($s1.Message), $($s2.Status), $($s3.Status), $($s4.Status); parish $(if ([int]$row[0] -eq $parishId) { 'ok' } else { $row[0] }) member $(if ([int]$row[2] -eq $zoeMember) { 'ok' } else { $row[2] }) status $($row[3]) prayers $($row[4]) pof $($row[5]) $($row[6]); Xena: $($roseRow -join ' '); chain $chainExpiry" ($s1.Status -eq 201 -and $s1.Message -eq 'Saved successfully.' -and $s2.Status -eq 201 -and $s3.Status -eq 201 -and $s4.Status -eq 201 -and $lisa -gt 0 -and $rose -gt 0 -and [int]$row[0] -eq $parishId -and [int]$row[2] -eq $zoeMember -and $row[3] -eq '1' -and $row[4] -eq '0' -and $row[5] -eq '1' -and $row[6] -eq 'wall30' -and $roseRow[0] -eq 'NULL' -and $roseRow[1] -eq '1' -and $chainExpiry -eq 'NULL')
    #endregion

    #region The wall
    $w1 = Invoke-Api $BaseUrl 'GET' 'PrayerWall' 'GetPrayerWall' $null $tokens.xena '?pageNumber=1&pageSize=10'
    $lisaItem = Find-Item $w1 $lisa; $roseItem = Find-Item $w1 $rose
    $w2 = Invoke-Api $BaseUrl 'GET' 'PrayerWall' 'GetPrayerWall' $null $tokens.xena '?category=4&pageNumber=1&pageSize=10'
    $w3 = Invoke-Api $BaseUrl 'GET' 'PrayerWall' 'GetPrayerWall' $null $tokens.xena '?category=2&pageNumber=1&pageSize=10'
    $w4 = Invoke-Api $BaseUrl 'GET' 'PrayerWall' 'GetPrayerWall' $null $tokens.admin2 '?pageNumber=1&pageSize=10'
    $w5 = Invoke-Api $BaseUrl 'GET' 'PrayerWall' 'GetPrayerWall' $null $tokens.xena '?category=9'
    $newest = @($w1.Data.items)[0]
    Add-Case 'EPR-05' 'The wall (as Xena): only the two wall requests of parish one (not the chain, the clergy or the other parish), newest first; the typed Posted as name ("Tom & Jenny"; without it "First L."), "Anonymous" for the anonymous one; IsMine only on Xena''s; the category filter (Thanksgiving: 1, Repose: 0); parish two sees only its own; category 9 is refused' "2 newest Rose; Tom & Jenny HasPrayed False IsMine False; Anonymous IsMine True; 1; 0; 1; 400" "$($w1.Data.totalCount) newest $(if ($newest.id -eq $rose) { 'Rose' } else { $newest.id }); $($lisaItem.postedBy) HasPrayed $($lisaItem.hasPrayed) IsMine $($lisaItem.isMine); $($roseItem.postedBy) IsMine $($roseItem.isMine); $($w2.Data.totalCount); $($w3.Data.totalCount); $($w4.Data.totalCount); $($w5.Status)" ($w1.Data.totalCount -eq 2 -and $newest.id -eq $rose -and $lisaItem.postedBy -eq 'Tom & Jenny' -and $lisaItem.hasPrayed -eq $false -and $lisaItem.isMine -eq $false -and $roseItem.postedBy -eq 'Anonymous' -and $roseItem.isMine -eq $true -and $w2.Data.totalCount -eq 1 -and $w3.Data.totalCount -eq 0 -and $w4.Data.totalCount -eq 1 -and $w5.Status -eq 400)
    #endregion

    #region I prayed (a toggle)
    $p1 = Invoke-Api $BaseUrl 'POST' 'PrayerWall' 'PrayForRequest' $null $tokens.xena "?id=$lisa"
    $after1 = Invoke-Api $BaseUrl 'GET' 'PrayerWall' 'GetPrayerWall' $null $tokens.xena '?pageNumber=1&pageSize=10'
    $p2 = Invoke-Api $BaseUrl 'POST' 'PrayerWall' 'PrayForRequest' $null $tokens.xena "?id=$lisa"
    $after2 = Invoke-Api $BaseUrl 'GET' 'PrayerWall' 'GetPrayerWall' $null $tokens.xena '?pageNumber=1&pageSize=10'
    $p3 = Invoke-Api $BaseUrl 'POST' 'PrayerWall' 'PrayForRequest' $null $tokens.xena "?id=$lisa"
    $p4 = Invoke-Api $BaseUrl 'POST' 'PrayerWall' 'PrayForRequest' $null $tokens.zoe "?id=$lisa"
    $summary = Invoke-Api $BaseUrl 'GET' 'PrayerWall' 'GetPrayerWallSummary' $null $tokens.xena
    $i1 = Find-Item $after1 $lisa; $i2 = Find-Item $after2 $lisa
    Add-Case 'EPR-06' '"I prayed": Xena prays (recorded, 1 praying, HasPrayed), presses again (withdrawn, 0, not HasPrayed), prays once more; Zoe prays too; the summary counts 2 intentions and 2 prayers' "200 Thank you for praying.; 1 True; 200 Your prayer was withdrawn.; 0 False; 200 Thank you for praying.; 200; summary 2 2" "$($p1.Status) $($p1.Message); $($i1.prayedCount) $($i1.hasPrayed); $($p2.Status) $($p2.Message); $($i2.prayedCount) $($i2.hasPrayed); $($p3.Status) $($p3.Message); $($p4.Status); summary $($summary.Data.intentionCount) $($summary.Data.prayerCount)" ($p1.Status -eq 200 -and $p1.Message -eq 'Thank you for praying.' -and $i1.prayedCount -eq 1 -and $i1.hasPrayed -eq $true -and $p2.Status -eq 200 -and $p2.Message -eq 'Your prayer was withdrawn.' -and $i2.prayedCount -eq 0 -and $i2.hasPrayed -eq $false -and $p3.Status -eq 200 -and $p3.Message -eq 'Thank you for praying.' -and $p4.Status -eq 200 -and $summary.Data.intentionCount -eq 2 -and $summary.Data.prayerCount -eq 2)

    $n1 = Invoke-Api $BaseUrl 'POST' 'PrayerWall' 'PrayForRequest' $null $tokens.xena "?id=$chainRequest"
    $n2 = Invoke-Api $BaseUrl 'POST' 'PrayerWall' 'PrayForRequest' $null $tokens.xena "?id=$otherParish"
    $n3 = Invoke-Api $BaseUrl 'POST' 'PrayerWall' 'PrayForRequest' $null $tokens.xena '?id=0'
    $n4 = Invoke-Api $BaseUrl 'POST' 'PrayerWall' 'PrayForRequest' $null $tokens.reader "?id=$lisa"
    Add-Case 'EPR-07' 'Not on the wall: a prayer chain request; a request of parish two; id 0; the reader (Read Only) tries to pray' '404 This intention is not on the prayer wall.; 404; 400 or 404; 403' "$($n1.Status) $($n1.Message); $($n2.Status); $($n3.Status); $($n4.Status)" ($n1.Status -eq 404 -and $n1.Message -eq 'This intention is not on the prayer wall.' -and $n2.Status -eq 404 -and $n3.Status -in @(400, 404) -and $n4.Status -eq 403)
    #endregion

    #region My prayer requests
    $m1 = Invoke-Api $BaseUrl 'GET' 'PrayerWall' 'GetMyPrayerRequests' $null $tokens.zoe '?pageNumber=1&pageSize=10'
    $m2 = Invoke-Api $BaseUrl 'GET' 'PrayerWall' 'GetMyPrayerRequests' $null $tokens.xena '?pageNumber=1&pageSize=10'
    $myLisa = Find-Item $m1 $lisa; $myChain = Find-Item $m1 $chainRequest
    $mineFirst = @($m1.Data.items)[0]
    Add-Case 'EPR-08' 'My prayer requests: Zoe sees her two (any audience, newest first: the chain request, then Lisa with Active, "Prayer wall", 2 praying); Xena sees her own two (Rose and the clergy request)' "2 newest chain; Lisa Active Prayer wall 2; chain Prayer chain only; Xena 2" "$($m1.Data.totalCount) newest $(if ($mineFirst.id -eq $chainRequest) { 'chain' } else { $mineFirst.id }); Lisa $($myLisa.statusName) $($myLisa.audienceName) $($myLisa.prayedCount); chain $($myChain.audienceName); Xena $($m2.Data.totalCount)" ($m1.Data.totalCount -eq 2 -and $mineFirst.id -eq $chainRequest -and $myLisa.statusName -eq 'Active' -and $myLisa.audienceName -eq 'Prayer wall' -and $myLisa.prayedCount -eq 2 -and $myChain.audienceName -eq 'Prayer chain only' -and $m2.Data.totalCount -eq 2)
    #endregion

    #region Close my request
    $c1 = Invoke-Api $BaseUrl 'PUT' 'PrayerWall' 'CloseMyPrayerRequest' $null $tokens.xena "?id=$lisa"
    $c2 = Invoke-Api $BaseUrl 'PUT' 'PrayerWall' 'CloseMyPrayerRequest' $null $tokens.admin2 "?id=$lisa"
    $c3 = Invoke-Api $BaseUrl 'PUT' 'PrayerWall' 'CloseMyPrayerRequest' $null $tokens.zoe "?id=$lisa"
    $c4 = Invoke-Api $BaseUrl 'PUT' 'PrayerWall' 'CloseMyPrayerRequest' $null $tokens.zoe "?id=$lisa"
    $wallAfterClose = Invoke-Api $BaseUrl 'GET' 'PrayerWall' 'GetPrayerWall' $null $tokens.xena '?pageNumber=1&pageSize=10'
    $closedStatus = Get-Scalar "SELECT StatusName = CASE Status WHEN 2 THEN 'Closed' ELSE CAST(Status AS varchar(3)) END FROM Parish.PrayerRequest WHERE Id = $lisa;"
    Add-Case 'EPR-09' "Close: Xena closes Zoe's request (refused); parish two's administrator closes it (refused); Zoe closes her own; again (nothing active); the closed request leaves the wall" '404; 404; 200 Prayer request closed successfully.; 404; Closed; wall 1' "$($c1.Status); $($c2.Status); $($c3.Status) $($c3.Message); $($c4.Status); $closedStatus; wall $($wallAfterClose.Data.totalCount)" ($c1.Status -eq 404 -and $c2.Status -eq 404 -and $c3.Status -eq 200 -and $c3.Message -eq 'Prayer request closed successfully.' -and $c4.Status -eq 404 -and $closedStatus -eq 'Closed' -and $wallAfterClose.Data.totalCount -eq 1)
    #endregion

    #region Staff: the list, the detail, status, Mass intention flag, delete
    $l1 = Invoke-Api $BaseUrl 'GET' 'PrayerRequest' 'GetPrayerRequests' $null $tokens.admin '?pageNumber=1&pageSize=10'
    $l2 = Invoke-Api $BaseUrl 'GET' 'PrayerRequest' 'GetPrayerRequests' $null $tokens.admin '?audience=3'
    $l3 = Invoke-Api $BaseUrl 'GET' 'PrayerRequest' 'GetPrayerRequests' $null $tokens.admin "?search=Zed$tag"
    $l4 = Invoke-Api $BaseUrl 'GET' 'PrayerRequest' 'GetPrayerRequests' $null $tokens.admin '?status=2'
    $l5 = Invoke-Api $BaseUrl 'GET' 'PrayerRequest' 'GetPrayerRequests' $null $tokens.admin2
    $l6 = Invoke-Api $BaseUrl 'GET' 'PrayerRequest' 'GetPrayerRequests' $null $tokens.admin '?audience=9'
    $d1 = Invoke-Api $BaseUrl 'GET' 'PrayerRequest' 'GetPrayerRequest' $null $tokens.admin "?id=$rose"
    $d2 = Invoke-Api $BaseUrl 'GET' 'PrayerRequest' 'GetPrayerRequest' $null $tokens.admin2 "?id=$rose"
    Add-Case 'EPR-10' 'Staff list: all four requests of parish one (Lisa closed, Rose, the chain and the clergy request); clergy only 1; search by the requester name 2; closed 1; parish two sees only its own 1; audience 9 refused; the detail of the anonymous request shows its requester to staff; another parish gets 404' "4; 1; 2; 1; 1; 400; Xena Xan$tag $($mail.xena) anonymous; 404" "$($l1.Data.totalCount); $($l2.Data.totalCount); $($l3.Data.totalCount); $($l4.Data.totalCount); $($l5.Data.totalCount); $($l6.Status); $($d1.Data.requesterName) $($d1.Data.requesterEmail) $(if ($d1.Data.isAnonymous) { 'anonymous' } else { 'named' }); $($d2.Status)" ($l1.Data.totalCount -eq 4 -and $l2.Data.totalCount -eq 1 -and $l3.Data.totalCount -eq 2 -and $l4.Data.totalCount -eq 1 -and $l5.Data.totalCount -eq 1 -and $l6.Status -eq 400 -and $d1.Data.requesterName -eq "Xena Xan$tag" -and $d1.Data.requesterEmail -eq $mail.xena -and $d1.Data.isAnonymous -eq $true -and $d2.Status -eq 404)

    $h1 = Invoke-Api $BaseUrl 'PUT' 'PrayerRequest' 'UpdatePrayerRequestStatus' @{ id = $rose; status = 3 } $tokens.admin
    $wallHidden = Invoke-Api $BaseUrl 'GET' 'PrayerWall' 'GetPrayerWall' $null $tokens.zoe '?pageNumber=1&pageSize=10'
    $h2 = Invoke-Api $BaseUrl 'POST' 'PrayerWall' 'PrayForRequest' $null $tokens.zoe "?id=$rose"
    $h3 = Invoke-Api $BaseUrl 'PUT' 'PrayerRequest' 'UpdatePrayerRequestStatus' @{ id = $rose; status = 1 } $tokens.admin
    $wallBack = Invoke-Api $BaseUrl 'GET' 'PrayerWall' 'GetPrayerWall' $null $tokens.zoe '?pageNumber=1&pageSize=10'
    $h4 = Invoke-Api $BaseUrl 'PUT' 'PrayerRequest' 'UpdatePrayerRequestStatus' @{ id = $rose; status = 3 } $tokens.admin2
    $h5 = Invoke-Api $BaseUrl 'PUT' 'PrayerRequest' 'UpdatePrayerRequestStatus' @{ id = $rose; status = 3 } $tokens.zoe
    $h6 = Invoke-Api $BaseUrl 'PUT' 'PrayerRequest' 'UpdatePrayerRequestStatus' @{ id = $rose; status = 9 } $tokens.admin
    Add-Case 'EPR-11' 'Status: staff hide Rose (she leaves the wall, nobody can pray for her), make her Active again (back on the wall); parish two''s administrator is refused; a parishioner is refused; status 9 is invalid' "200 Updated successfully.; wall 0; 404; 200; wall 1; 404; 403; 400" "$($h1.Status) $($h1.Message); wall $($wallHidden.Data.totalCount); $($h2.Status); $($h3.Status); wall $($wallBack.Data.totalCount); $($h4.Status); $($h5.Status); $($h6.Status)" ($h1.Status -eq 200 -and $h1.Message -eq 'Updated successfully.' -and $wallHidden.Data.totalCount -eq 0 -and $h2.Status -eq 404 -and $h3.Status -eq 200 -and $wallBack.Data.totalCount -eq 1 -and $h4.Status -eq 404 -and $h5.Status -eq 403 -and $h6.Status -eq 400)

    $f1 = Invoke-Api $BaseUrl 'PUT' 'PrayerRequest' 'SetPrayerRequestMassIntention' @{ id = $clergyLimit; includedInMassIntentions = $true } $tokens.admin
    $mine = Invoke-Api $BaseUrl 'GET' 'PrayerWall' 'GetMyPrayerRequests' $null $tokens.xena '?pageNumber=1&pageSize=10'
    $myClergy = Find-Item $mine $clergyLimit
    $f2 = Invoke-Api $BaseUrl 'PUT' 'PrayerRequest' 'SetPrayerRequestMassIntention' @{ id = $clergyLimit; includedInMassIntentions = $true } $tokens.admin2
    $f3 = Invoke-Api $BaseUrl 'PUT' 'PrayerRequest' 'SetPrayerRequestMassIntention' @{ id = $clergyLimit; includedInMassIntentions = $false } $tokens.admin
    Add-Case 'EPR-12' 'Mass intention flag: staff include the clergy request (the member page shows "Included in Mass intentions"), parish two is refused, staff take it out again' "200; True; 404; 200" "$($f1.Status); $($myClergy.includedInMassIntentions); $($f2.Status); $($f3.Status)" ($f1.Status -eq 200 -and $myClergy.includedInMassIntentions -eq $true -and $f2.Status -eq 404 -and $f3.Status -eq 200)

    $x1 = Invoke-Api $BaseUrl 'DELETE' 'PrayerRequest' 'DeletePrayerRequest' $null $tokens.admin2 "?id=$clergyLimit"
    $x2 = Invoke-Api $BaseUrl 'DELETE' 'PrayerRequest' 'DeletePrayerRequest' $null $tokens.zoe "?id=$clergyLimit"
    $x3 = Invoke-Api $BaseUrl 'DELETE' 'PrayerRequest' 'DeletePrayerRequest' $null $tokens.admin "?id=$clergyLimit"
    $x4 = Invoke-Api $BaseUrl 'DELETE' 'PrayerRequest' 'DeletePrayerRequest' $null $tokens.admin "?id=$clergyLimit"
    $x5 = Invoke-Api $BaseUrl 'GET' 'PrayerRequest' 'GetPrayerRequest' $null $tokens.admin "?id=$clergyLimit"
    $stillThere = Get-Scalar "SELECT CAST(IsDeleted AS varchar(1)) FROM Parish.PrayerRequest WHERE Id = $clergyLimit;"
    Add-Case 'EPR-13' 'Delete: parish two and a parishioner are refused; staff delete the clergy request (a soft delete: the row stays with IsDeleted 1); again 404; the detail 404' '404; 403; 200; 404; 404; 1' "$($x1.Status); $($x2.Status); $($x3.Status); $($x4.Status); $($x5.Status); $stillThere" ($x1.Status -eq 404 -and $x2.Status -eq 403 -and $x3.Status -eq 200 -and $x4.Status -eq 404 -and $x5.Status -eq 404 -and $stillThere -eq '1')
    #endregion

    #region Prayer chain
    $sum0 = Invoke-Api $BaseUrl 'GET' 'PrayerWall' 'GetPrayerWallSummary' $null $tokens.zoe
    $k1 = Invoke-Api $BaseUrl 'POST' 'PrayerRequest' 'SavePrayerChainMember' @{ memberId = $zoeMember } $tokens.admin
    $chainRow = [int]$k1.Data
    $k2 = Invoke-Api $BaseUrl 'POST' 'PrayerRequest' 'SavePrayerChainMember' @{ memberId = $zackMember } $tokens.admin
    $k3 = Invoke-Api $BaseUrl 'POST' 'PrayerRequest' 'SavePrayerChainMember' @{ memberId = $zoeMember } $tokens.admin
    $k4 = Invoke-Api $BaseUrl 'POST' 'PrayerRequest' 'SavePrayerChainMember' @{ memberId = $olgaMember } $tokens.admin
    $k5 = Invoke-Api $BaseUrl 'POST' 'PrayerRequest' 'SavePrayerChainMember' @{ memberId = 0 } $tokens.admin
    $k6 = Invoke-Api $BaseUrl 'POST' 'PrayerRequest' 'SavePrayerChainMember' @{ memberId = $zackMember } $tokens.zoe
    $sum2 = Invoke-Api $BaseUrl 'GET' 'PrayerWall' 'GetPrayerWallSummary' $null $tokens.zoe
    $cl = Invoke-Api $BaseUrl 'GET' 'PrayerRequest' 'GetPrayerChainMembers' $null $tokens.admin '?pageNumber=1&pageSize=10'
    $cl2 = Invoke-Api $BaseUrl 'GET' 'PrayerRequest' 'GetPrayerChainMembers' $null $tokens.admin "?search=Zack"
    $cl3 = Invoke-Api $BaseUrl 'GET' 'PrayerRequest' 'GetPrayerChainMembers' $null $tokens.admin2
    Add-Case 'EPR-14' 'Prayer chain: the summary starts at 0 (the form line "Shared with 0 prayer-chain members"); staff add Zoe and Zack (201); Zoe again 409 This member is already in the prayer chain.; a member of parish two and member 0 are refused; a parishioner is refused; the summary says 2; the list holds 2, the search "Zack" 1, parish two sees none' "0; 201; 201; 409; 422 This person is not a member of the parish.; 400; 403; 2; 2; 1; 0" "$($sum0.Data.chainMemberCount); $($k1.Status); $($k2.Status); $($k3.Status) $($k3.Message); $($k4.Status) $($k4.Message); $($k5.Status); $($k6.Status); $($sum2.Data.chainMemberCount); $($cl.Data.totalCount); $($cl2.Data.totalCount); $($cl3.Data.totalCount)" ($sum0.Data.chainMemberCount -eq 0 -and $k1.Status -eq 201 -and $chainRow -gt 0 -and $k2.Status -eq 201 -and $k3.Status -eq 409 -and $k3.Message -eq 'This member is already in the prayer chain.' -and $k4.Status -eq 422 -and $k4.Message -eq 'This person is not a member of the parish.' -and $k5.Status -eq 400 -and $k6.Status -eq 403 -and $sum2.Data.chainMemberCount -eq 2 -and $cl.Data.totalCount -eq 2 -and $cl2.Data.totalCount -eq 1 -and $cl3.Data.totalCount -eq 0)

    $r1 = Invoke-Api $BaseUrl 'DELETE' 'PrayerRequest' 'DeletePrayerChainMember' $null $tokens.admin2 "?id=$chainRow"
    $r2 = Invoke-Api $BaseUrl 'DELETE' 'PrayerRequest' 'DeletePrayerChainMember' $null $tokens.zoe "?id=$chainRow"
    $r3 = Invoke-Api $BaseUrl 'DELETE' 'PrayerRequest' 'DeletePrayerChainMember' $null $tokens.admin "?id=$chainRow"
    $r4 = Invoke-Api $BaseUrl 'DELETE' 'PrayerRequest' 'DeletePrayerChainMember' $null $tokens.admin "?id=$chainRow"
    $sum3 = Invoke-Api $BaseUrl 'GET' 'PrayerWall' 'GetPrayerWallSummary' $null $tokens.zoe
    Add-Case 'EPR-15' 'Remove a chain member: parish two and a parishioner are refused; staff remove Zoe; again 404; the summary says 1' '404; 403; 200; 404; 1' "$($r1.Status); $($r2.Status); $($r3.Status); $($r4.Status); $($sum3.Data.chainMemberCount)" ($r1.Status -eq 404 -and $r2.Status -eq 403 -and $r3.Status -eq 200 -and $r4.Status -eq 404 -and $sum3.Data.chainMemberCount -eq 1)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DELETE x FROM Parish.PrayerRequestPrayed AS x INNER JOIN Parish.PrayerRequest AS r ON r.Id = x.RequestId INNER JOIN dbo.Parish AS p ON p.Id = r.ParishId WHERE p.DioceseId = @DioceseId;
DELETE r FROM Parish.PrayerRequest AS r INNER JOIN dbo.Parish AS p ON p.Id = r.ParishId WHERE p.DioceseId = @DioceseId;
DELETE c FROM Parish.PrayerChainMember AS c INNER JOIN dbo.Parish AS p ON p.Id = c.ParishId WHERE p.DioceseId = @DioceseId;
DELETE c FROM Parish.CodeCounter AS c INNER JOIN dbo.Parish AS p ON p.Id = c.ParishId WHERE p.DioceseId = @DioceseId;
DELETE s FROM Parish.ParishSetting AS s INNER JOIN dbo.Parish AS p ON p.Id = s.ParishId WHERE p.DioceseId = @DioceseId;
DELETE m FROM Parish.Member AS m INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId WHERE p.DioceseId = @DioceseId;
DELETE f FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @DioceseId;
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.Member WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.Family WHERE Code LIKE N'$tag%') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'EPR-99' 'Cleanup: the test diocese, parishes, role, rights, families, members, prayer requests, prayers, chain rows and accounts are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$results | Where-Object { $_.Status -ne 'Pass' } | Format-List Id, Expected, Actual | Out-String -Width 400
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
