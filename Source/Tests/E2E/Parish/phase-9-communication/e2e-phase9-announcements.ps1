# End-to-end checks of Parish phase 9 step A (the pastor message and the announcements: rights, the one message of a parish, the audiences, the visibility rule
# by role and authorship, the current and previous announcements, the author-only edit and delete) against a running Parish API and the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase9-announcements.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with two parishes, a reader role of the parish with Read Only on Announcements (21) only, an administrator, a staff
# user and a reader of the parish and an administrator of parish two (e-mails ending @e2e.catholicconnect.local, random passwords generated here), and removes
# everything it created in the finally block. No existing row is changed.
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


$tag = "e9a$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passReader = New-Password
$mail = @{ admin = "$tag.admin$domain"; staff = "$tag.staff$domain"; admin2 = "$tag.admin2$domain"; reader = "$tag.reader$domain"; pastor = "$tag.pastor$domain" }
$today = (Get-Date).ToString('yyyy-MM-dd'); $next = (Get-Date).AddDays(10).ToString('yyyy-MM-dd'); $later = (Get-Date).AddDays(30).ToString('yyyy-MM-dd')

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
 (@DioceseId, @ParishId,  N'$($mail.staff)',  @pa, N'E2E', N'Staff', 7, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)', @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.reader)', @pr, N'E2E', N'Reader', @ReaderRoleId, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.pastor)', @pa, N'E2E', N'Pastor', 6, 1, 0, 0, 1);
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @ReaderRoleId, 21, 2);
SELECT CONCAT(@ParishId, '|', @Parish2Id, '|', @ReaderRoleId);
"@
    $ids = (Get-Scalar $setup).Split('|')
    $readerRole = [int]$ids[2]

    $tokens = @{}
    $signIns = @()
    foreach ($who in @('admin', 'staff', 'admin2', 'reader', 'pastor'))
    {
        $password = if ($who -eq 'reader') { $passReader } else { $passAdmin }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'E9A-01' 'Setup: the administrator, the staff user, the administrator of parish two, the reader (Read Only on Announcements only) and the Pastor sign in' '200 x5' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region E9A-02 rights
    $r0 = Invoke-Api $BaseUrl 'GET' 'Announcement' 'GetAnnouncements' $null '' '?pageNumber=1&pageSize=10'
    $r1 = Invoke-Api $BaseUrl 'GET' 'Announcement' 'GetAnnouncements' $null $tokens.reader '?pageNumber=1&pageSize=10'
    $r2 = Invoke-Api $BaseUrl 'GET' 'PastorMessage' 'GetPastorMessage' $null $tokens.reader
    $r3 = Invoke-Api $BaseUrl 'POST' 'Announcement' 'SaveAnnouncement' @{ title = 'Nope'; content = 'x'; dateFrom = $today; audienceIds = @(-1) } $tokens.reader
    Add-Case 'E9A-02' 'Rights: no token; the reader lists the announcements (Read Only), reads the pastor message (no right), adds an announcement (Read Only)' '401; 200; 403; 403' "$($r0.Status); $($r1.Status); $($r2.Status); $($r3.Status)" ($r0.Status -eq 401 -and $r1.Status -eq 200 -and $r2.Status -eq 403 -and $r3.Status -eq 403)
    #endregion

    #region E9A-03 pastor message
    $m1 = Invoke-Api $BaseUrl 'GET' 'PastorMessage' 'GetPastorMessage' $null $tokens.admin
    $m2 = Invoke-Api $BaseUrl 'POST' 'PastorMessage' 'SavePastorMessage' @{ message = "Welcome $tag" } $tokens.admin
    $m3 = Invoke-Api $BaseUrl 'POST' 'PastorMessage' 'SavePastorMessage' @{ message = "Welcome back $tag" } $tokens.staff
    $m4 = Invoke-Api $BaseUrl 'GET' 'PastorMessage' 'GetPastorMessage' $null $tokens.admin
    $m5 = Invoke-Api $BaseUrl 'POST' 'PastorMessage' 'SavePastorMessage' @{ message = '  ' } $tokens.admin
    $m6 = Invoke-Api $BaseUrl 'GET' 'PastorMessage' 'GetPastorMessage' $null $tokens.admin2
    Add-Case 'E9A-03' 'Pastor message: read before any save; save; save again by the staff user; read; a blank message; read by parish two' "200 empty, no date; 200 Saved Successfully.; 200; Welcome back $tag with a date; 400 Message Is Required.; 200 empty" "$($m1.Status) $(if ($m1.Data.message -eq '') { 'empty' } else { $m1.Data.message }), $(if ($null -eq $m1.Data.changedAt) { 'no date' } else { 'a date' }); $($m2.Status) $($m2.Message); $($m3.Status); $($m4.Data.message) $(if ($m4.Data.changedAt) { 'with a date' }); $($m5.Status) $(if ($m5.Raw -like '*Message Is Required.*') { 'Message Is Required.' }); $($m6.Status) $(if ($m6.Data.message -eq '') { 'empty' } else { $m6.Data.message })" ($m1.Status -eq 200 -and $m1.Data.message -eq '' -and $null -eq $m1.Data.changedAt -and $m2.Status -eq 200 -and $m2.Message -eq 'Saved Successfully.' -and $m3.Status -eq 200 -and $m4.Data.message -eq "Welcome back $tag" -and $m4.Data.changedAt -and $m5.Status -eq 400 -and $m5.Raw -like '*Message Is Required.*' -and $m6.Status -eq 200 -and $m6.Data.message -eq '')
    #endregion

    #region E9A-04 saves
    $o1 = Invoke-Api $BaseUrl 'GET' 'Announcement' 'GetAnnouncementOptions' $null $tokens.admin
    $optionIds = @($o1.Data | ForEach-Object { [int]$_.id })
    $a1 = Invoke-Api $BaseUrl 'POST' 'Announcement' 'SaveAnnouncement' @{ title = "For All $tag"; content = 'Mass at nine.'; dateFrom = $today; audienceIds = @(-1) } $tokens.staff
    $forAll = [int]$a1.Data
    $a2 = Invoke-Api $BaseUrl 'POST' 'Announcement' 'SaveAnnouncement' @{ title = "For All $tag"; content = 'Again.'; dateFrom = $today; audienceIds = @(-1) } $tokens.staff
    $a3 = Invoke-Api $BaseUrl 'POST' 'Announcement' 'SaveAnnouncement' @{ title = "For Pastors $tag"; content = 'x'; dateFrom = $today; audienceIds = @(6) } $tokens.staff
    $a4 = Invoke-Api $BaseUrl 'POST' 'Announcement' 'SaveAnnouncement' @{ title = "Nobody $tag"; content = 'x'; dateFrom = $today; audienceIds = @() } $tokens.staff
    $a5 = Invoke-Api $BaseUrl 'POST' 'Announcement' 'SaveAnnouncement' @{ title = "Backwards $tag"; content = 'x'; dateFrom = $next; dateTo = $today; audienceIds = @(-1) } $tokens.staff
    $a6 = Invoke-Api $BaseUrl 'POST' 'Announcement' 'SaveAnnouncement' @{ title = "For Staff $tag"; content = 'Staff meeting.'; dateFrom = $today; dateTo = $later; audienceIds = @(7) } $tokens.admin
    $forStaff = [int]$a6.Data
    $a7 = Invoke-Api $BaseUrl 'POST' 'Announcement' 'SaveAnnouncement' @{ title = "For Readers $tag"; content = 'Readers.'; dateFrom = $today; audienceIds = @($readerRole) } $tokens.staff
    $a8 = Invoke-Api $BaseUrl 'POST' 'Announcement' 'SaveAnnouncement' @{ title = "Future $tag"; content = 'Soon.'; dateFrom = $next; audienceIds = @(-1) } $tokens.staff
    Add-Case 'E9A-04' 'Saves: the options; for All; the same title; to the Pastor role; no audience; Date To before Date From; for Staff by the admin; for the reader role; a future one' "All, Family Head, Ministries Head, Staff, the reader role, no Pastor; 201; 409 Announcement Title Already Exists.; 422 A Selected Audience Is Not Valid.; 400 Post To Is Required.; 400 Date To Must Be On Or After Date From.; 201; 201; 201" "$(if ($optionIds -contains -1 -and $optionIds -contains -4 -and $optionIds -contains -6 -and $optionIds -contains 7 -and $optionIds -contains $readerRole -and -not ($optionIds -contains 6)) { 'All, Family Head, Ministries Head, Staff, the reader role, no Pastor' } else { $optionIds -join ',' }); $($a1.Status); $($a2.Status) $($a2.Message); $($a3.Status) $($a3.Message); $($a4.Status) $(if ($a4.Raw -like '*Post To Is Required.*') { 'Post To Is Required.' }); $($a5.Status) $(if ($a5.Raw -like '*Date To Must Be On Or After Date From.*') { 'Date To Must Be On Or After Date From.' }); $($a6.Status); $($a7.Status); $($a8.Status)" ($optionIds -contains -1 -and $optionIds -contains -4 -and $optionIds -contains -6 -and $optionIds -contains 7 -and $optionIds -contains $readerRole -and -not ($optionIds -contains 6) -and $a1.Status -eq 201 -and $a2.Status -eq 409 -and $a2.Message -eq 'Announcement Title Already Exists.' -and $a3.Status -eq 422 -and $a3.Message -eq 'A Selected Audience Is Not Valid.' -and $a4.Status -eq 400 -and $a4.Raw -like '*Post To Is Required.*' -and $a5.Status -eq 400 -and $a5.Raw -like '*Date To Must Be On Or After Date From.*' -and $a6.Status -eq 201 -and $a7.Status -eq 201 -and $a8.Status -eq 201)
    #endregion

    #region E9A-05 visibility
    $mine = { param($answer) @($answer.Data.items | Where-Object { $_.title -like "*$tag" }) }
    $l1 = Invoke-Api $BaseUrl 'GET' 'Announcement' 'GetAnnouncements' $null $tokens.reader '?pageNumber=1&pageSize=50'
    $l2 = Invoke-Api $BaseUrl 'GET' 'Announcement' 'GetAnnouncements' $null $tokens.staff '?pageNumber=1&pageSize=50'
    $l3 = Invoke-Api $BaseUrl 'GET' 'Announcement' 'GetAnnouncements' $null $tokens.admin '?pageNumber=1&pageSize=50&sortBy=title'
    $l4 = Invoke-Api $BaseUrl 'GET' 'Announcement' 'GetAnnouncements' $null $tokens.admin2 '?pageNumber=1&pageSize=50'
    $l5 = Invoke-Api $BaseUrl 'GET' 'Announcement' 'GetAnnouncements' $null $tokens.admin "?pageNumber=1&pageSize=50&fromDate=$today&toDate=$later"
    $g1 = Invoke-Api $BaseUrl 'GET' 'Announcement' 'GetAnnouncement' $null $tokens.reader "?id=$forStaff"
    $g2 = Invoke-Api $BaseUrl 'GET' 'Announcement' 'GetAnnouncement' $null $tokens.reader "?id=$forAll"
    $readerTitles = ((& $mine $l1) | ForEach-Object { $_.title.Replace(" $tag", '') } | Sort-Object) -join ','
    $staffTitles = ((& $mine $l2) | ForEach-Object { $_.title.Replace(" $tag", '') } | Sort-Object) -join ','
    $adminTitles = ((& $mine $l3) | ForEach-Object { $_.title.Replace(" $tag", '') }) -join ','
    $rangeCount = @(& $mine $l5).Count
    Add-Case 'E9A-05' 'Visibility: the reader; the staff user (author of three); the administrator by title; parish two; the administrator over a range with the future one; the reader opens the staff announcement, then For All' "For All,For Readers; For All,For Readers,For Staff; For All,For Readers,For Staff; 0; 4; 404; 200 by E2E Staff, CanEdit false" "$readerTitles; $staffTitles; $adminTitles; $(@(& $mine $l4).Count); $rangeCount; $($g1.Status); $($g2.Status) by $($g2.Data.authorName), CanEdit $($g2.Data.canEdit)" ($readerTitles -eq 'For All,For Readers' -and $staffTitles -eq 'For All,For Readers,For Staff' -and $adminTitles -eq 'For All,For Readers,For Staff' -and @(& $mine $l4).Count -eq 0 -and $rangeCount -eq 4 -and $g1.Status -eq 404 -and $g2.Status -eq 200 -and $g2.Data.authorName -eq 'E2E Staff' -and $g2.Data.canEdit -eq $false)
    #endregion

    #region E9A-06 author rule
    $u1 = Invoke-Api $BaseUrl 'PUT' 'Announcement' 'UpdateAnnouncement' @{ id = $forAll; title = "For All $tag"; content = 'Changed.'; dateFrom = $today; audienceIds = @(-1) } $tokens.admin
    $u2 = Invoke-Api $BaseUrl 'PUT' 'Announcement' 'UpdateAnnouncement' @{ id = $forAll; title = "For All $tag"; content = 'Changed.'; dateFrom = $today; audienceIds = @(-1, -4) } $tokens.staff
    $u3 = Invoke-Api $BaseUrl 'GET' 'Announcement' 'GetAnnouncement' $null $tokens.staff "?id=$forAll"
    $d1 = Invoke-Api $BaseUrl 'DELETE' 'Announcement' 'DeleteAnnouncement' $null $tokens.admin "?id=$forAll"
    $d2 = Invoke-Api $BaseUrl 'DELETE' 'Announcement' 'DeleteAnnouncement' $null $tokens.admin2 "?id=$forAll"
    $d3 = Invoke-Api $BaseUrl 'DELETE' 'Announcement' 'DeleteAnnouncement' $null $tokens.staff "?id=$forAll"
    $d4 = Invoke-Api $BaseUrl 'DELETE' 'Announcement' 'DeleteAnnouncement' $null $tokens.staff "?id=$forAll"
    Add-Case 'E9A-06' 'Author rule: the administrator updates the staff announcement; the author updates it (two audiences); reads it; the administrator deletes it; parish two deletes it; the author deletes it twice' '403 Only The Author Or The Pastor Can Change Or Delete This Announcement.; 200 Updated Successfully.; Changed. to All, Family Head; 403; 404; 200 Deleted Successfully.; 404' "$($u1.Status) $($u1.Message); $($u2.Status) $($u2.Message); $($u3.Data.content) to $((@($u3.Data.audiences) | ForEach-Object { $_.name }) -join ', '); $($d1.Status); $($d2.Status); $($d3.Status) $($d3.Message); $($d4.Status)" ($u1.Status -eq 403 -and $u1.Message -eq 'Only The Author Or The Pastor Can Change Or Delete This Announcement.' -and $u2.Status -eq 200 -and $u2.Message -eq 'Updated Successfully.' -and $u3.Data.content -eq 'Changed.' -and ((@($u3.Data.audiences) | ForEach-Object { $_.name }) -join ', ') -eq 'All, Family Head' -and $d1.Status -eq 403 -and $d2.Status -eq 404 -and $d3.Status -eq 200 -and $d3.Message -eq 'Deleted Successfully.' -and $d4.Status -eq 404)
    #endregion

    #region E9A-07 the Pastor (P66)
    $p1 = Invoke-Api $BaseUrl 'GET' 'Announcement' 'GetAnnouncement' $null $tokens.pastor "?id=$forStaff"
    $p2 = Invoke-Api $BaseUrl 'PUT' 'Announcement' 'UpdateAnnouncement' @{ id = $forStaff; title = "For Staff $tag"; content = 'Moved to ten.'; dateFrom = $today; dateTo = $later; audienceIds = @(7) } $tokens.pastor
    $p3 = Invoke-Api $BaseUrl 'GET' 'Announcement' 'GetAnnouncement' $null $tokens.admin "?id=$forStaff"
    $p4 = Invoke-Api $BaseUrl 'DELETE' 'Announcement' 'DeleteAnnouncement' $null $tokens.pastor "?id=$forStaff"
    $p5 = Invoke-Api $BaseUrl 'GET' 'Announcement' 'GetAnnouncement' $null $tokens.admin "?id=$forStaff"
    Add-Case 'E9A-07' 'The Pastor (P66): opens the administrator''s announcement (CanEdit); updates it; the author reads the change, still the author; the Pastor deletes it; it is gone' '200 CanEdit True; 200 Updated Successfully.; Moved to ten. by E2E Admin; 200 Deleted Successfully.; 404' "$($p1.Status) CanEdit $($p1.Data.canEdit); $($p2.Status) $($p2.Message); $($p3.Data.content) by $($p3.Data.authorName); $($p4.Status) $($p4.Message); $($p5.Status)" ($p1.Status -eq 200 -and $p1.Data.canEdit -eq $true -and $p2.Status -eq 200 -and $p2.Message -eq 'Updated Successfully.' -and $p3.Data.content -eq 'Moved to ten.' -and $p3.Data.authorName -eq 'E2E Admin' -and $p4.Status -eq 200 -and $p4.Message -eq 'Deleted Successfully.' -and $p5.Status -eq 404)
    #endregion

    #region E9A-08 rich text (P67)
    $dirty = '<h2>Feast</h2><p onclick="steal()" style="color:red">Mass at <strong>nine</strong><script>alert(1)</script></p><p><a href="javascript:alert(2)">bad</a> <a href="https://example.org">good</a></p>'
    $clean = '<h2>Feast</h2><p>Mass at <strong>nine</strong></p><p><a>bad</a> <a href="https://example.org">good</a></p>'
    $x1 = Invoke-Api $BaseUrl 'POST' 'Announcement' 'SaveAnnouncement' @{ title = "Rich $tag"; content = $dirty; dateFrom = $today; audienceIds = @(-1) } $tokens.staff
    $x2 = Invoke-Api $BaseUrl 'GET' 'Announcement' 'GetAnnouncement' $null $tokens.staff "?id=$([int]$x1.Data)"
    $x3 = Invoke-Api $BaseUrl 'POST' 'Announcement' 'SaveAnnouncement' @{ title = "Empty $tag"; content = '<p><br></p>'; dateFrom = $today; audienceIds = @(-1) } $tokens.staff
    $x4 = Invoke-Api $BaseUrl 'POST' 'PastorMessage' 'SavePastorMessage' @{ message = "<p>Dear all,<script>x()</script></p><p><em>Peace</em> $tag</p>" } $tokens.admin
    $x5 = Invoke-Api $BaseUrl 'GET' 'PastorMessage' 'GetPastorMessage' $null $tokens.admin
    $x6 = Invoke-Api $BaseUrl 'POST' 'PastorMessage' 'SavePastorMessage' @{ message = '<script>x()</script>' } $tokens.admin
    Add-Case 'E9A-08' 'Rich text (P67): an announcement with a script, event and style attributes and a javascript: link is stored reduced to the allow-list; an emptied editor; the pastor message likewise; a script only' "201, stored sanitised; 400 Announcement Is Required.; 200, <p>Dear all,</p><p><em>Peace</em> $tag</p>; 400 Message Is Required." "$($x1.Status), $(if ($x2.Data.content -eq $clean) { 'stored sanitised' } else { $x2.Data.content }); $($x3.Status) $(if ($x3.Raw -like '*Announcement Is Required.*') { 'Announcement Is Required.' }); $($x4.Status), $($x5.Data.message); $($x6.Status) $(if ($x6.Raw -like '*Message Is Required.*') { 'Message Is Required.' })" ($x1.Status -eq 201 -and $x2.Data.content -eq $clean -and $x3.Status -eq 400 -and $x3.Raw -like '*Announcement Is Required.*' -and $x4.Status -eq 200 -and $x5.Data.message -eq "<p>Dear all,</p><p><em>Peace</em> $tag</p>" -and $x6.Status -eq 400 -and $x6.Raw -like '*Message Is Required.*')
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DECLARE @Parishes TABLE (Id int PRIMARY KEY); INSERT INTO @Parishes SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE aa FROM dbo.AnnouncementAudience AS aa INNER JOIN dbo.Announcement AS a ON a.Id = aa.AnnouncementId WHERE a.DioceseId = @DioceseId;
DELETE FROM dbo.Announcement WHERE DioceseId = @DioceseId;
DELETE FROM Parish.PastorMessage WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.ModuleRight WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM dbo.Announcement WHERE Title LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.PastorMessage WHERE Message LIKE N'%$tag') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'E9A-99' 'Cleanup: the test diocese, parishes, role, rights, accounts, pastor messages and announcements are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-List Id, Status, Case, Expected, Actual | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }