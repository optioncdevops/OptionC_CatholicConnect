# End-to-end checks of Parish phase 8 step A (the daily readings and the song library) against a running Parish API and the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase8-readings-songs.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with two parishes, a reader role with Read Only on Daily Reading (63) only, two administrators and a reader with sign-in
# (e-mails ending @e2e.catholicconnect.local, random passwords generated here), and removes everything it created in the finally block. No existing row is
# changed.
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

$tag = "e8a$(Get-Random -Minimum 100000 -Maximum 999999)"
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
 (@DioceseId, @ParishId,  N'$($mail.admin)',  @pa, N'E2E', N'Admin', 1, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)', @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.reader)', @pr, N'E2E', N'Reader', @ReaderRoleId, 1, 0, 0, 1);
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @ReaderRoleId, 63, 2);
INSERT INTO Parish.SongCategory (ParishId, Name) VALUES (@Parish2Id, N'Other $tag');
SELECT CAST(SCOPE_IDENTITY() AS int);
"@
    $otherCategory = [int](Get-Scalar $setup)

    $tokens = @{}
    $signIns = @()
    foreach ($who in @('admin', 'admin2', 'reader'))
    {
        $password = if ($who -eq 'reader') { $passReader } else { $passAdmin }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'E8A-01' 'Setup: the two administrators and the reader (Read Only on Daily Reading only) sign in' '200 x3' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region E8A-02 rights
    $r0 = Invoke-Api $BaseUrl 'GET' 'DailyReading' 'GetDailyReadings' $null ''
    $r1 = Invoke-Api $BaseUrl 'GET' 'DailyReading' 'GetDailyReadings' $null $tokens.reader
    $r2 = Invoke-Api $BaseUrl 'GET' 'Song' 'GetSongs' $null $tokens.reader
    $r3 = Invoke-Api $BaseUrl 'POST' 'DailyReading' 'SaveDailyReading' @{ title = 'Nope'; readingDate = '2024-12-01'; bookName = 'Isaiah'; bibleVerse = '2:1'; content = 'Text' } $tokens.reader
    Add-Case 'E8A-02' 'Rights: no token; the reader lists the readings (Read Only), the songs (no right), adds a reading (Read Only)' '401; 200; 403; 403' "$($r0.Status); $($r1.Status); $($r2.Status); $($r3.Status)" ($r0.Status -eq 401 -and $r1.Status -eq 200 -and $r2.Status -eq 403 -and $r3.Status -eq 403)
    #endregion

    #region E8A-03 readings
    $reading = @{ title = "Advent $tag"; readingDate = '2024-12-01'; bookName = 'Isaiah'; bibleVerse = '2:1-5'; reference = 'Lectionary'; content = 'Let us walk in the light.' }
    $a1 = Invoke-Api $BaseUrl 'POST' 'DailyReading' 'SaveDailyReading' $reading $tokens.admin
    $readingId = [int]$a1.Data
    $a2 = Invoke-Api $BaseUrl 'POST' 'DailyReading' 'SaveDailyReading' $reading $tokens.admin
    $a3 = Invoke-Api $BaseUrl 'POST' 'DailyReading' 'SaveDailyReading' $reading $tokens.admin2
    $a4 = Invoke-Api $BaseUrl 'POST' 'DailyReading' 'SaveDailyReading' @{ title = ''; readingDate = $null; bookName = ''; bibleVerse = '1234567890123456'; content = '' } $tokens.admin
    $a5 = Invoke-Api $BaseUrl 'PUT' 'DailyReading' 'UpdateDailyReading' @{ id = $readingId; title = "Advent $tag"; readingDate = '2024-12-02'; bookName = 'Baruch'; bibleVerse = '5:1-9'; content = 'Jerusalem, take off your robe.' } $tokens.admin
    $a6 = Invoke-Api $BaseUrl 'GET' 'DailyReading' 'GetDailyReading' $null $tokens.reader "?id=$readingId"
    $a7 = Invoke-Api $BaseUrl 'GET' 'DailyReading' 'GetDailyReadings' $null $tokens.admin '?search=Bar'
    $a8 = Invoke-Api $BaseUrl 'GET' 'DailyReading' 'GetDailyReading' $null $tokens.admin2 "?id=$readingId"
    Add-Case 'E8A-03' 'Readings: add; the same title; the same title in parish two; an invalid body; update; read by the reader; search by the book; read by parish two' "201; 409 A Reading With This Title Already Exists.; 201; 400; 200; Baruch 5:1-9, no reference; 1 row; 404" "$($a1.Status); $($a2.Status) $($a2.Message); $($a3.Status); $($a4.Status); $($a5.Status); $($a6.Data.bookName) $($a6.Data.bibleVerse), $(if ($a6.Data.reference) { 'reference' } else { 'no reference' }); $($a7.Data.totalCount) row; $($a8.Status)" ($a1.Status -eq 201 -and $a2.Status -eq 409 -and $a2.Message -eq 'A Reading With This Title Already Exists.' -and $a3.Status -eq 201 -and $a4.Status -eq 400 -and $a5.Status -eq 200 -and $a6.Data.bookName -eq 'Baruch' -and -not $a6.Data.reference -and $a7.Data.totalCount -eq 1 -and $a8.Status -eq 404)
    #endregion

    #region E8A-04 songs
    $s1 = Invoke-Api $BaseUrl 'POST' 'Song' 'SaveSongCategory' @{ name = "Hymns $tag" } $tokens.admin
    $category = [int]$s1.Data
    $s2 = Invoke-Api $BaseUrl 'POST' 'Song' 'SaveSongCategory' @{ name = "Hymns $tag" } $tokens.admin
    $song = @{ categoryId = $category; title = "Grace $tag"; link = 'https://example.org/grace'; lyrics = 'Amazing grace' }
    $s3 = Invoke-Api $BaseUrl 'POST' 'Song' 'SaveSong' $song $tokens.admin
    $songId = [int]$s3.Data
    $s4 = Invoke-Api $BaseUrl 'POST' 'Song' 'SaveSong' $song $tokens.admin
    $s5 = Invoke-Api $BaseUrl 'POST' 'Song' 'SaveSong' @{ categoryId = $category; title = "Bad $tag"; link = 'ftp://example.org/x' } $tokens.admin
    $s6 = Invoke-Api $BaseUrl 'POST' 'Song' 'SaveSong' @{ categoryId = $otherCategory; title = "Other $tag"; link = 'https://example.org/x' } $tokens.admin
    $s7 = Invoke-Api $BaseUrl 'PUT' 'Song' 'UpdateSong' @{ id = $songId; categoryId = $category; title = "Grace $tag"; link = 'http://example.org/grace2' } $tokens.admin
    $s8 = Invoke-Api $BaseUrl 'GET' 'Song' 'GetSongs' $null $tokens.admin "?categoryId=$category&search=Gra"
    $s9 = Invoke-Api $BaseUrl 'GET' 'Song' 'GetSongOptions' $null $tokens.admin
    $s10 = Invoke-Api $BaseUrl 'GET' 'Song' 'GetSong' $null $tokens.admin "?id=$songId"
    $s11 = Invoke-Api $BaseUrl 'GET' 'Song' 'GetSong' $null $tokens.admin2 "?id=$songId"
    Add-Case 'E8A-04' 'Songs: add a category; again; add a song; the same name; an ftp link; a category of parish two; update; the list by category and prefix; the categories; get; get by parish two' "201; 409 This Category Already Exists.; 201; 409 A Song With This Name Already Exists.; 400 Song Link Must Be A Valid Web Address.; 422 The Selected Category Is Not Valid.; 200; 1 row Hymns $tag; 1 category; http://example.org/grace2, no lyrics; 404" "$($s1.Status); $($s2.Status) $($s2.Message); $($s3.Status); $($s4.Status) $($s4.Message); $($s5.Status) $(if ($s5.Raw -like '*Song Link Must Be A Valid Web Address.*') { 'Song Link Must Be A Valid Web Address.' }); $($s6.Status) $($s6.Message); $($s7.Status); $($s8.Data.totalCount) row $(@($s8.Data.items)[0].categoryName); $(@($s9.Data).Count) category; $($s10.Data.link), $(if ($s10.Data.lyrics) { 'lyrics' } else { 'no lyrics' }); $($s11.Status)" ($s1.Status -eq 201 -and $s2.Status -eq 409 -and $s2.Message -eq 'This Category Already Exists.' -and $s3.Status -eq 201 -and $s4.Status -eq 409 -and $s4.Message -eq 'A Song With This Name Already Exists.' -and $s5.Status -eq 400 -and $s5.Raw -like '*Song Link Must Be A Valid Web Address.*' -and $s6.Status -eq 422 -and $s6.Message -eq 'The Selected Category Is Not Valid.' -and $s7.Status -eq 200 -and $s8.Data.totalCount -eq 1 -and @($s8.Data.items)[0].categoryName -eq "Hymns $tag" -and @($s9.Data).Count -eq 1 -and $s10.Data.link -eq 'http://example.org/grace2' -and -not $s10.Data.lyrics -and $s11.Status -eq 404)
    #endregion

    #region E8A-05 deletes
    $d1 = Invoke-Api $BaseUrl 'DELETE' 'DailyReading' 'DeleteDailyReading' $null $tokens.admin2 "?id=$readingId"
    $d2 = Invoke-Api $BaseUrl 'DELETE' 'DailyReading' 'DeleteDailyReading' $null $tokens.admin "?id=$readingId"
    $d3 = Invoke-Api $BaseUrl 'GET' 'DailyReading' 'GetDailyReading' $null $tokens.admin "?id=$readingId"
    $d4 = Invoke-Api $BaseUrl 'DELETE' 'Song' 'DeleteSong' $null $tokens.admin2 "?id=$songId"
    $d5 = Invoke-Api $BaseUrl 'DELETE' 'Song' 'DeleteSong' $null $tokens.admin "?id=$songId"
    $d6 = Invoke-Api $BaseUrl 'POST' 'DailyReading' 'SaveDailyReading' $reading $tokens.admin
    Add-Case 'E8A-05' 'Deletes: the reading by parish two; by the admin; read after; the song by parish two; by the admin; the deleted title used again' '404; 200 Deleted successfully.; 404; 404; 200; 201' "$($d1.Status); $($d2.Status) $($d2.Message); $($d3.Status); $($d4.Status); $($d5.Status); $($d6.Status)" ($d1.Status -eq 404 -and $d2.Status -eq 200 -and $d2.Message -eq 'Deleted successfully.' -and $d3.Status -eq 404 -and $d4.Status -eq 404 -and $d5.Status -eq 200 -and $d6.Status -eq 201)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DELETE s FROM Parish.Song AS s INNER JOIN dbo.Parish AS p ON p.Id = s.ParishId WHERE p.DioceseId = @DioceseId;
DELETE c FROM Parish.SongCategory AS c INNER JOIN dbo.Parish AS p ON p.Id = c.ParishId WHERE p.DioceseId = @DioceseId;
DELETE r FROM Parish.DailyReading AS r INNER JOIN dbo.Parish AS p ON p.Id = r.ParishId WHERE p.DioceseId = @DioceseId;
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @DioceseId;
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.DailyReading WHERE Title LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.Song WHERE Title LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.SongCategory WHERE Name LIKE N'%$tag') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'E8A-99' 'Cleanup: the test diocese, parishes, role, rights, readings, songs, categories and accounts are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }