# End-to-end checks of Events (Diocese phase 11 / Parish phase 15 step B; .claude/phases/Diocese/phase-11-communication-content/API-CONTRACT-EVENTS.md) against a running
# Diocese API and a running Parish API and the database that scripts 161 and 162 were applied to.
# Usage (start both APIs first; direct: http://localhost:5083 and http://localhost:5084, through the gateway: http://localhost:5080/diocese and http://localhost:5080/parish):
#   dotnet run --project Source\Backend\src\Services\Diocese\CatholicConnect.Diocese.API --launch-profile http
#   dotnet run --project Source\Backend\src\Services\Parish\CatholicConnect.Parish.API --launch-profile http
#   powershell -File e2e-events.ps1 [-DioceseUrl http://localhost:5083] [-ParishUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Diocese API project (ConnectionStrings:ConnString), or, when they hold none, from its appsettings.Development.json;
# nothing secret is printed or written. The script creates a fictional diocese with two parishes (A and B), accounts (e-mails ending @e2e.catholicconnect.local, random
# passwords generated here) and their rights on the Events features (Diocese 60, Parish 115), on Diocese Calendar (40) and on Data Acquisition (36), runs every case through
# the real APIs, and removes everything it created (rows and stored files) in the finally block. No existing row is changed.
# Proven here: the targeting (a weekly diocese event for parish A and role 7 is in the calendar of a parish-A user of role 7, not of a parish-B user of role 7 nor of a parish-A
# user of role 1); the occurrences of a weekly and a monthly event inside a calendar range; a Diocese Calendar user (feature 40 Read Only, no Events right) reads the calendar,
# the options, an event and its files but not the list, and cannot save, update or delete; a token of the other portal is refused (403).
param([string]$DioceseUrl = 'http://localhost:5083', [string]$ParishUrl = 'http://localhost:5084')

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$project = Join-Path $repo 'Source\Backend\src\Services\Diocese\CatholicConnect.Diocese.API'

#region Database access
$line = (dotnet user-secrets list --project $project 2>$null) | Where-Object { $_ -like 'ConnectionStrings:ConnString*' } | Select-Object -First 1
$settings = Get-Content (Join-Path $project 'appsettings.Development.json') -Raw | ConvertFrom-Json
$connection = if ($line) { $line.Substring($line.IndexOf('=') + 1).Trim() } else { $settings.ConnectionStrings.ConnString }
if (-not $connection) { throw 'No ConnectionStrings:ConnString in the user-secrets or the Development settings of the Diocese API project.' }
$builder = New-Object System.Data.Common.DbConnectionStringBuilder
$builder.set_ConnectionString($connection)
function Get-Part([string[]]$names) { foreach ($n in $names) { if ($builder.ContainsKey($n)) { return [string]$builder[$n] } }; return $null }
$server = Get-Part @('Data Source', 'Server', 'Address')
$database = Get-Part @('Initial Catalog', 'Database')
$user = Get-Part @('User ID', 'UID', 'User')
$env:SQLCMDPASSWORD = Get-Part @('Password', 'PWD')
$connection = $null; $builder = $null
$eventsFolder = Join-Path ([string]$settings.ApplicationFilePath.Doc_BasePath) 'Events'

function Invoke-Sql([string]$query)
{
    $output = & sqlcmd -S $server -U $user -d $database -C -I -b -W -h -1 -s '|' -Q "SET NOCOUNT ON; $query"
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $output" }
    return $output
}

function Get-Scalar([string]$query)
{
    $last = Invoke-Sql $query | Where-Object { $_ -and $_.Trim() } | Select-Object -Last 1
    if ($null -eq $last) { return '' }
    return $last.Trim()
}
#endregion

#region Helpers
$results = New-Object System.Collections.Generic.List[object]
function Add-Case([string]$id, [string]$case, [string]$expected, [string]$actual, [bool]$pass)
{
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Expected = $expected; Actual = $actual; Status = $(if ($pass) { 'Pass' } else { 'Fail' }) })
}

$http = New-Object System.Net.Http.HttpClient

function Send-Request([string]$method, [string]$url, $content, [string]$token)
{
    $request = New-Object System.Net.Http.HttpRequestMessage((New-Object System.Net.Http.HttpMethod($method)), $url)
    if ($token) { $request.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
    if ($null -ne $content) { $request.Content = $content }
    $response = $http.SendAsync($request).GetAwaiter().GetResult()
    $bytes = $response.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult()
    $type = if ($response.Content.Headers.ContentType) { $response.Content.Headers.ContentType.MediaType } else { '' }
    $parsed = $null
    if ($type -like '*json*' -and $bytes.Length -gt 0) { try { $parsed = [Text.Encoding]::UTF8.GetString($bytes) | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = [int]$response.StatusCode; Type = $type; Bytes = $bytes; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }); Errors = $(if ($parsed) { @($parsed.errors) } else { @() }) }
}

function Invoke-Api([string]$base, [string]$method, [string]$action, $body, [string]$token, [string]$query = '', [string]$controller = 'ChurchEvent')
{
    $content = $null
    if ($null -ne $body) { $content = New-Object System.Net.Http.StringContent(($body | ConvertTo-Json -Compress -Depth 8), [Text.Encoding]::UTF8, 'application/json') }
    return Send-Request $method "$base/api/v1/$controller/$action$query" $content $token
}

function Invoke-Upload([string]$base, [string]$action, [hashtable]$fields, [byte[]]$file, [string]$fileName, [string]$token)
{
    $form = New-Object System.Net.Http.MultipartFormDataContent
    foreach ($key in $fields.Keys) { $form.Add((New-Object System.Net.Http.StringContent([string]$fields[$key])), $key) }
    $part = New-Object System.Net.Http.ByteArrayContent(, $file)
    $part.Headers.ContentType = New-Object System.Net.Http.Headers.MediaTypeHeaderValue('application/octet-stream')
    $form.Add($part, 'file', $fileName)
    return Send-Request 'POST' "$base/api/v1/ChurchEvent/$action" $form $token
}

function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}

function Get-Titles($answer) { if ($answer.Status -ne 200) { return @("HTTP $($answer.Status)") }; return @($answer.Data.items | ForEach-Object { $_.title }) }

function Get-Days($answer, [int]$eventId) { if ($answer.Status -ne 200) { return "HTTP $($answer.Status)" }; return (@($answer.Data | Where-Object { $_.eventId -eq $eventId } | ForEach-Object { $_.occurrenceStart }) -join ',') }

function New-EventBody([string]$title, [string]$start, [string]$end, [int]$recurrence, [string]$until, [bool]$allParishes, [int[]]$parishes, [int[]]$roles, [int]$status, [int]$categoryId)
{
    return @{ categoryId = $categoryId; title = $title; startDate = $start; endDate = $end; isAllDay = $false; timeFrom = '18:00'; timeTo = '20:00'; scheduleNote = 'Doors 5:45';
              venueName = 'Cathedral Hall'; address = '1 Cathedral Way'; mapUrl = 'https://maps.example/1'; onlineMeetingUrl = $null; recurrence = $recurrence; recurrenceUntil = $until;
              shortDescription = 'Short text'; description = '<p>Body <b>bold</b></p><script>alert(1)</script>'; isRegistrationRequired = $true; registrationUrl = 'https://register.example';
              registrationDeadline = $start; costInfo = 'Free'; contactName = 'Fr E2E'; contactEmail = 'office@e2e.catholicconnect.local'; contactPhone = '555-0100'; status = $status;
              publishAt = (Get-Date).ToUniversalTime().AddHours(-1).ToString('yyyy-MM-ddTHH:mm:ssZ'); expiresAt = $null; isFeatured = $false; allParishes = $allParishes;
              parishIds = @($parishes); roleIds = @($roles) }
}

$png = [byte[]](0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A) + [byte[]](1..40)
$pdf = [Text.Encoding]::ASCII.GetBytes("%PDF-1.4`n% e2e`n")
#endregion

$tag = "e2ev$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$pass = New-Password
$who = @('dadmin', 'dreader', 'dcal', 'aadmin', 'astaff', 'bstaff', 'amember')
$mail = @{}; foreach ($w in $who) { $mail[$w] = "$tag.$w$domain" }
$tokens = @{}
$ids = @{}
$cat = @{}

try
{
    #region Setup
    $setup = @"
DECLARE @StateId int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id);
DECLARE @p varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$pass', @PasswordEncrypted = @p OUTPUT;
INSERT INTO dbo.Diocese (Code, Name, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Email, Mobile)
VALUES (N'$tag', N'E2E Events Diocese $tag', '1900-01-01', '1900-01-01', N'1 Cathedral Way', N'Testopolis', @StateId, N'10000', 1, N'$tag.diocese$domain', N'5550000000');
DECLARE @D int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@D, N'$tag-A', N'E2E Events Parish A $tag', N'Saint A', '1960-01-01', '1965-06-01', N'1 A Street', N'Testville', @StateId, N'12345', 1, N'5551234567', N'$tag.a$domain');
DECLARE @A int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@D, N'$tag-B', N'E2E Events Parish B $tag', N'Saint B', '1960-01-01', '1965-06-01', N'1 B Street', N'Testville', @StateId, N'12345', 1, N'5551234568', N'$tag.b$domain');
DECLARE @B int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@D, NULL, N'$($mail.dadmin)',  @p, N'E2E', N'DioceseAdmin', 1, 1, 0, 1, 0),
 (@D, NULL, N'$($mail.dreader)', @p, N'E2E', N'DioceseReader', 7, 1, 0, 1, 0),
 (@D, NULL, N'$($mail.dcal)',    @p, N'E2E', N'DioceseCalendar', 10, 1, 0, 1, 0),
 (@D, @A,   N'$($mail.aadmin)',  @p, N'E2E', N'ParishAAdmin', 1, 1, 0, 0, 1),
 (@D, @A,   N'$($mail.astaff)',  @p, N'E2E', N'ParishAStaff', 7, 1, 0, 0, 1),
 (@D, @B,   N'$($mail.bstaff)',  @p, N'E2E', N'ParishBStaff', 7, 1, 0, 0, 1),
 (@D, @A,   N'$($mail.amember)', @p, N'E2E', N'ParishAMember', 10, 1, 0, 0, 1);
INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight) VALUES (@D, 1, 60, 1), (@D, 7, 60, 2), (@D, 10, 40, 2), (@D, 1, 36, 1);
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@A, 1, 115, 1), (@A, 7, 115, 2), (@B, 7, 115, 2), (@A, 10, 115, 0);
SELECT CONCAT(@D, '|', @A, '|', @B, '|', (SELECT Id FROM dbo.ChurchEventCategory WHERE DioceseId IS NULL AND Name = N'Diocesan' AND IsDeleted = 0), '|',
              (SELECT Id FROM dbo.ChurchEventCategory WHERE DioceseId IS NULL AND Name = N'Youth' AND IsDeleted = 0));
"@
    $parts = (Get-Scalar $setup).Split('|')
    $ids.D = [int]$parts[0]; $ids.A = [int]$parts[1]; $ids.B = [int]$parts[2]; $cat.Diocesan = [int]$parts[3]; $cat.Youth = [int]$parts[4]

    $signIns = @()
    foreach ($w in $who)
    {
        $base = if ($w -like 'd*') { $DioceseUrl } else { $ParishUrl }
        $s = Invoke-Api $base 'POST' 'SignIn' @{ email = $mail[$w]; password = $pass } '' '' 'Authentication'
        $tokens[$w] = [string]$s.Data.token
        $signIns += "$w $($s.Status)"
    }
    $allIn = @($tokens.Values | Where-Object { $_ }).Count -eq $who.Count
    Add-Case 'E-01' 'Setup: three Diocese accounts (Admin Events RW, Staff Events RO, role 10 with Diocese Calendar RO only) and four Parish accounts (A Admin RW, A Staff RO, B Staff RO, A Member no right) sign in' '7 tokens' ($signIns -join ', ') $allIn
    if (-not $allIn) { throw 'Cannot continue without the tokens.' }
    #endregion

    #region E-02 rights
    $r1 = Invoke-Api $DioceseUrl 'GET' 'GetEventList' $null ''
    $r2 = Invoke-Api $ParishUrl 'GET' 'GetEventCalendar' $null '' '?fromDate=2026-12-01&toDate=2026-12-31'
    $r3 = Invoke-Api $ParishUrl 'GET' 'GetEventList' $null $tokens.amember
    $r4 = Invoke-Api $DioceseUrl 'POST' 'SaveEvent' (New-EventBody "$tag RO" '2026-12-01' '2026-12-01' 0 $null $true @() @() 2 $cat.Diocesan) $tokens.dreader
    $r5 = Invoke-Api $ParishUrl 'DELETE' 'DeleteEvent' $null $tokens.astaff '?id=1'
    Add-Case 'E-02' 'Rights: no token (Diocese, Parish); a role without the Events right; a Read Only user saving or deleting' '401, 401, 403, 403, 403' "$($r1.Status), $($r2.Status), $($r3.Status), $($r4.Status), $($r5.Status)" ($r1.Status -eq 401 -and $r2.Status -eq 401 -and $r3.Status -eq 403 -and $r4.Status -eq 403 -and $r5.Status -eq 403)
    #endregion

    #region E-03 options
    $o1 = Invoke-Api $DioceseUrl 'GET' 'GetEventOptions' $null $tokens.dadmin
    $o2 = Invoke-Api $ParishUrl 'GET' 'GetEventOptions' $null $tokens.astaff
    $systemCats = @($o1.Data.categories | Where-Object { $_.isSystem } | ForEach-Object { $_.name })
    $dParishes = @($o1.Data.parishes | Where-Object { $_.id -in @($ids.A, $ids.B) }).Count
    Add-Case 'E-03' 'Options: the six system categories, parishes A and B in the Diocese portal, no parishes in the Parish portal' '200 200, 6 system (Diocesan ... Youth), 2 parishes, 0 parishes' "$($o1.Status) $($o2.Status), $($systemCats.Count) system ($($systemCats -join ', ')), $dParishes parishes, $(@($o2.Data.parishes).Count) parishes" ($o1.Status -eq 200 -and $o2.Status -eq 200 -and $systemCats.Count -ge 6 -and ($systemCats -contains 'Diocesan') -and ($systemCats -contains 'Youth') -and $dParishes -eq 2 -and @($o2.Data.parishes).Count -eq 0)
    #endregion

    #region E-04 validation
    $v1 = Invoke-Api $DioceseUrl 'POST' 'SaveEvent' (New-EventBody '' '2026-12-01' '2026-12-01' 0 $null $true @() @() 2 $cat.Diocesan) $tokens.dadmin
    $v2 = Invoke-Api $DioceseUrl 'POST' 'SaveEvent' (New-EventBody "$tag Back" '2026-12-05' '2026-12-04' 0 $null $true @() @() 2 $cat.Diocesan) $tokens.dadmin
    $v3 = Invoke-Api $DioceseUrl 'POST' 'SaveEvent' (New-EventBody "$tag NoUntil" '2026-12-05' '2026-12-05' 1 $null $true @() @() 2 $cat.Diocesan) $tokens.dadmin
    $v4 = Invoke-Api $DioceseUrl 'GET' 'GetEventCalendar' $null $tokens.dadmin '?fromDate=2026-11-01&toDate=2027-01-03'
    $m = @($v1, $v2, $v3, $v4) | ForEach-Object { @($_.Errors | ForEach-Object { $_.message }) -join ' ' }
    Add-Case 'E-04' 'Validation: no title; end before start; a weekly event without Repeat Until; a calendar range of 63 days' '400 Title Is Required.; 400 End Date Must Be On Or After Start Date.; 400 Repeat Until Is Required For A Repeating Event.; 400 The Calendar Range Can Be At Most 62 Days.' `
        "$($v1.Status) $($m[0]); $($v2.Status) $($m[1]); $($v3.Status) $($m[2]); $($v4.Status) $($m[3])" `
        ($v1.Status -eq 400 -and $m[0] -eq 'Title Is Required.' -and $v2.Status -eq 400 -and $m[1] -eq 'End Date Must Be On Or After Start Date.' -and $v3.Status -eq 400 -and $m[2] -eq 'Repeat Until Is Required For A Repeating Event.' -and $v4.Status -eq 400 -and $m[3] -eq 'The Calendar Range Can Be At Most 62 Days.')
    #endregion

    #region E-05 diocese events
    $weekly = "$tag Weekly Adoration"; $monthly = "$tag Month End Mass"; $draft = "$tag Draft"; $soon = "$tag Related Soon"
    $s1 = Invoke-Api $DioceseUrl 'POST' 'SaveEvent' (New-EventBody $weekly '2026-12-02' '2026-12-02' 1 '2027-01-27' $false @($ids.A) @(7) 2 $cat.Diocesan) $tokens.dadmin
    $s2 = Invoke-Api $DioceseUrl 'POST' 'SaveEvent' (New-EventBody $monthly '2026-10-31' '2026-10-31' 2 '2027-10-31' $true @() @() 2 $cat.Youth) $tokens.dadmin
    $s3 = Invoke-Api $DioceseUrl 'POST' 'SaveEvent' (New-EventBody $draft '2026-12-10' '2026-12-10' 0 $null $true @() @() 1 $cat.Diocesan) $tokens.dadmin
    $s4 = Invoke-Api $DioceseUrl 'POST' 'SaveEvent' (New-EventBody $soon '2026-12-20' '2026-12-21' 0 $null $true @() @() 2 $cat.Diocesan) $tokens.dadmin
    $ids.Weekly = [int]$s1.Data; $ids.Monthly = [int]$s2.Data; $ids.Draft = [int]$s3.Data; $ids.Soon = [int]$s4.Data
    Add-Case 'E-05' 'Diocese portal saves a weekly event for parish A and role 7, a monthly event on the 31st for all parishes, a draft and a two-day event' '201 Saved Successfully. x4 with ids' "$($s1.Status) $($s1.Message) $($ids.Weekly); $($s2.Status) $($ids.Monthly); $($s3.Status) $($ids.Draft); $($s4.Status) $($ids.Soon)" ($s1.Status -eq 201 -and $s1.Message -eq 'Saved Successfully.' -and $ids.Weekly -gt 0 -and $s2.Status -eq 201 -and $s3.Status -eq 201 -and $s4.Status -eq 201)
    #endregion

    #region E-06 calendar occurrences and targeting
    $dec = '?fromDate=2026-12-01&toDate=2026-12-31'
    $c1 = Invoke-Api $DioceseUrl 'GET' 'GetEventCalendar' $null $tokens.dadmin $dec
    $wk = Get-Days $c1 $ids.Weekly; $mo = Get-Days $c1 $ids.Monthly; $dr = Get-Days $c1 $ids.Draft
    $first = @($c1.Data | Where-Object { $_.eventId -eq $ids.Weekly })[0]
    Add-Case 'E-06' 'Calendar December (Diocese Admin): the weekly event once per Wednesday with its times, the monthly event on the 31st, no draft' '2026-12-02,2026-12-09,2026-12-16,2026-12-23,2026-12-30 18:00-20:00; 2026-12-31; none' `
        "$wk $($first.timeFrom)-$($first.timeTo); $mo; $(if ($dr) { $dr } else { 'none' })" ($wk -eq '2026-12-02,2026-12-09,2026-12-16,2026-12-23,2026-12-30' -and $first.timeFrom -eq '18:00' -and $first.timeTo -eq '20:00' -and $mo -eq '2026-12-31' -and -not $dr)
    $c2 = Invoke-Api $DioceseUrl 'GET' 'GetEventCalendar' $null $tokens.dadmin '?fromDate=2026-11-01&toDate=2027-01-01'
    $c3 = Invoke-Api $DioceseUrl 'GET' 'GetEventCalendar' $null $tokens.dadmin "$dec&categoryId=$($cat.Youth)"
    Add-Case 'E-07' 'Calendar 1 November to 1 January: the monthly event on the 31st skips November; the category filter keeps only the Youth event' '2026-12-31; only the monthly event' "$(Get-Days $c2 $ids.Monthly); $((@($c3.Data | ForEach-Object { $_.eventId } | Sort-Object -Unique)) -join ',')" ((Get-Days $c2 $ids.Monthly) -eq '2026-12-31' -and ((@($c3.Data | ForEach-Object { $_.eventId } | Sort-Object -Unique)) -join ',') -eq "$($ids.Monthly)")
    $pa = Invoke-Api $ParishUrl 'GET' 'GetEventCalendar' $null $tokens.astaff $dec
    $pb = Invoke-Api $ParishUrl 'GET' 'GetEventCalendar' $null $tokens.bstaff $dec
    $pad = Invoke-Api $ParishUrl 'GET' 'GetEventCalendar' $null $tokens.aadmin $dec
    $aRow = @($pa.Data | Where-Object { $_.eventId -eq $ids.Weekly })[0]
    Add-Case 'E-08' 'Targeting (calendar): the weekly event for parish A and role 7 is in the calendar of parish-A staff (5 rows, isDiocese), not of parish-B staff, not of a parish-A Admin; the all-parish event in all three' `
        'A staff 5 diocese, B staff 0, A admin 0; monthly 1 1 1' `
        "A staff $(@($pa.Data | Where-Object { $_.eventId -eq $ids.Weekly }).Count) $(if ($aRow.isDiocese) { 'diocese' } else { 'own' }), B staff $(@($pb.Data | Where-Object { $_.eventId -eq $ids.Weekly }).Count), A admin $(@($pad.Data | Where-Object { $_.eventId -eq $ids.Weekly }).Count); monthly $(@($pa.Data | Where-Object { $_.eventId -eq $ids.Monthly }).Count) $(@($pb.Data | Where-Object { $_.eventId -eq $ids.Monthly }).Count) $(@($pad.Data | Where-Object { $_.eventId -eq $ids.Monthly }).Count)" `
        ($pa.Status -eq 200 -and @($pa.Data | Where-Object { $_.eventId -eq $ids.Weekly }).Count -eq 5 -and $aRow.isDiocese -eq $true -and @($pb.Data | Where-Object { $_.eventId -eq $ids.Weekly }).Count -eq 0 -and @($pad.Data | Where-Object { $_.eventId -eq $ids.Weekly }).Count -eq 0 -and @($pa.Data | Where-Object { $_.eventId -eq $ids.Monthly }).Count -eq 1 -and @($pb.Data | Where-Object { $_.eventId -eq $ids.Monthly }).Count -eq 1)
    $g1 = Invoke-Api $ParishUrl 'GET' 'GetEventById' $null $tokens.astaff "?id=$($ids.Weekly)"
    $g2 = Invoke-Api $ParishUrl 'GET' 'GetEventById' $null $tokens.bstaff "?id=$($ids.Weekly)"
    Add-Case 'E-09' 'Targeting (by id): parish-A staff 200 read only, parish-B staff 404' '200 isDiocese True isEditable False; 404' "$($g1.Status) isDiocese $($g1.Data.item.isDiocese) isEditable $($g1.Data.item.isEditable); $($g2.Status)" ($g1.Status -eq 200 -and $g1.Data.item.isDiocese -eq $true -and $g1.Data.item.isEditable -eq $false -and $g2.Status -eq 404)
    #endregion

    #region E-10 detail, wire formats, related
    $gd = Invoke-Api $DioceseUrl 'GET' 'GetEventById' $null $tokens.dadmin "?id=$($ids.Weekly)"
    $it = $gd.Data.item
    $related = @($gd.Data.related | ForEach-Object { $_.title })
    Add-Case 'E-10' 'Detail and wire formats: dates yyyy-MM-dd, times HH:mm, recurrence 1 until 2027-01-27, publishAt UTC Z, sanitized text, target parish and role, related = the upcoming Diocesan event (not itself, not the draft)' `
        "2026-12-02 18:00-20:00 r1 2027-01-27 Z; no script; parish A; role 7; related $soon" `
        "$($it.startDate) $($it.timeFrom)-$($it.timeTo) r$($it.recurrence) $($it.recurrenceUntil) $(if ($it.publishAt -match 'Z$') { 'Z' } else { $it.publishAt }); $(if ($it.description -like '*script*') { 'script' } else { 'no script' }); parish $(@($gd.Data.parishes | ForEach-Object { $_.id }) -join ','); role $(@($gd.Data.roles | ForEach-Object { $_.id }) -join ','); related $($related -join ', ')" `
        ($gd.Status -eq 200 -and $it.startDate -eq '2026-12-02' -and $it.timeFrom -eq '18:00' -and $it.timeTo -eq '20:00' -and $it.recurrence -eq 1 -and $it.recurrenceUntil -eq '2027-01-27' -and $it.publishAt -match '^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\dZ$' -and $it.description -notlike '*script*' -and (@($gd.Data.parishes | ForEach-Object { $_.id }) -join ',') -eq "$($ids.A)" -and (@($gd.Data.roles | ForEach-Object { $_.id }) -join ',') -eq '7' -and ($related -contains $soon) -and -not ($related -contains $weekly) -and -not ($related -contains $draft))
    #endregion

    #region E-11 files
    $b1 = Invoke-Upload $DioceseUrl 'UploadBanner' @{ eventId = $ids.Weekly } $png 'banner.png' $tokens.dadmin
    $f1 = Invoke-Upload $DioceseUrl 'UploadFile' @{ eventId = $ids.Weekly; kind = 2 } $pdf 'Flyer.pdf' $tokens.dadmin
    $flyer1Path = Join-Path $eventsFolder (Get-Scalar "SELECT StoredName FROM dbo.ChurchEventFile WHERE Id = $([int]$f1.Data)")
    $f2 = Invoke-Upload $DioceseUrl 'UploadFile' @{ eventId = $ids.Weekly; kind = 2 } $png 'Flyer.png' $tokens.dadmin
    $ids.Flyer = [int]$f2.Data
    $f3 = Invoke-Upload $DioceseUrl 'UploadFile' @{ eventId = $ids.Weekly; kind = 1 } $pdf 'photo.png' $tokens.dadmin
    $f4 = Invoke-Upload $ParishUrl 'UploadFile' @{ eventId = $ids.Weekly; kind = 1 } $png 'photo.png' $tokens.aadmin
    $flyers = Get-Scalar "SELECT COUNT(*) FROM dbo.ChurchEventFile WHERE ChurchEventId = $($ids.Weekly) AND Kind = 2"
    $gf = Invoke-Api $ParishUrl 'GET' 'GetFile' $null $tokens.astaff "?eventId=$($ids.Weekly)&fileId=$($ids.Flyer)"
    Add-Case 'E-11' 'Files: banner 200; a PDF flyer 201; a PNG flyer replaces it (1 flyer row, the PDF file deleted); a PDF as gallery image 400; the Parish portal cannot add to a diocese event (404); parish-A staff gets the flyer' `
        '200; 201 File Uploaded Successfully.; 201; 1 flyer, old file gone; 400; 404; 200 image/png' `
        "$($b1.Status); $($f1.Status) $($f1.Message); $($f2.Status); $flyers flyer, old file $(if (Test-Path $flyer1Path) { 'kept' } else { 'gone' }); $($f3.Status); $($f4.Status); $($gf.Status) $($gf.Type)" `
        ($b1.Status -eq 200 -and $f1.Status -eq 201 -and $f1.Message -eq 'File Uploaded Successfully.' -and $f2.Status -eq 201 -and $flyers -eq '1' -and -not (Test-Path $flyer1Path) -and $f3.Status -eq 400 -and $f4.Status -eq 404 -and $gf.Status -eq 200 -and $gf.Type -eq 'image/png')
    #endregion

    #region E-12 the Diocese Calendar user (feature 40 Read Only, no Events right)
    $k1 = Invoke-Api $DioceseUrl 'GET' 'GetEventCalendar' $null $tokens.dcal $dec
    $k2 = Invoke-Api $DioceseUrl 'GET' 'GetEventOptions' $null $tokens.dcal
    $k3 = Invoke-Api $DioceseUrl 'GET' 'GetEventById' $null $tokens.dcal "?id=$($ids.Weekly)"
    $k4 = Invoke-Api $DioceseUrl 'GET' 'GetBanner' $null $tokens.dcal "?eventId=$($ids.Weekly)"
    $k5 = Invoke-Api $DioceseUrl 'GET' 'GetFile' $null $tokens.dcal "?eventId=$($ids.Weekly)&fileId=$($ids.Flyer)"
    $k6 = Invoke-Api $DioceseUrl 'GET' 'GetEventById' $null $tokens.dcal "?id=$($ids.Draft)"
    Add-Case 'E-12' 'Diocese Calendar user reads: the calendar (5 weekly rows, no draft), the options, the event (not editable), its banner and flyer; a draft is 404' '200 5 rows no draft; 200; 200 isEditable False; 200 image/png; 200 image/png; 404' `
        "$($k1.Status) $(@($k1.Data | Where-Object { $_.eventId -eq $ids.Weekly }).Count) rows $(if (@($k1.Data | Where-Object { $_.eventId -eq $ids.Draft }).Count) { 'draft' } else { 'no draft' }); $($k2.Status); $($k3.Status) isEditable $($k3.Data.item.isEditable); $($k4.Status) $($k4.Type); $($k5.Status) $($k5.Type); $($k6.Status)" `
        ($k1.Status -eq 200 -and @($k1.Data | Where-Object { $_.eventId -eq $ids.Weekly }).Count -eq 5 -and @($k1.Data | Where-Object { $_.eventId -eq $ids.Draft }).Count -eq 0 -and $k2.Status -eq 200 -and $k3.Status -eq 200 -and $k3.Data.item.isEditable -eq $false -and $k4.Status -eq 200 -and $k4.Type -eq 'image/png' -and $k5.Status -eq 200 -and $k6.Status -eq 404)
    $upd = New-EventBody $weekly '2026-12-02' '2026-12-02' 1 '2027-01-27' $false @($ids.A) @(7) 2 $cat.Diocesan; $upd.id = $ids.Weekly
    $w1 = Invoke-Api $DioceseUrl 'GET' 'GetEventList' $null $tokens.dcal
    $w2 = Invoke-Api $DioceseUrl 'POST' 'SaveEvent' (New-EventBody "$tag ByCalendarUser" '2026-12-01' '2026-12-01' 0 $null $true @() @() 2 $cat.Diocesan) $tokens.dcal
    $w3 = Invoke-Api $DioceseUrl 'PUT' 'UpdateEvent' $upd $tokens.dcal
    $w4 = Invoke-Api $DioceseUrl 'DELETE' 'DeleteEvent' $null $tokens.dcal "?id=$($ids.Weekly)"
    $w5 = Invoke-Upload $DioceseUrl 'UploadBanner' @{ eventId = $ids.Weekly } $png 'banner.png' $tokens.dcal
    $saved = Get-Scalar "SELECT COUNT(*) FROM dbo.ChurchEvent WHERE Title = N'$tag ByCalendarUser'"
    Add-Case 'E-13' 'Diocese Calendar user cannot list, save, update, delete or upload' '403 x5, nothing saved' "$($w1.Status), $($w2.Status), $($w3.Status), $($w4.Status), $($w5.Status), $saved saved" ($w1.Status -eq 403 -and $w2.Status -eq 403 -and $w3.Status -eq 403 -and $w4.Status -eq 403 -and $w5.Status -eq 403 -and $saved -eq '0')
    #endregion

    #region E-14 list, filters and the parish's own events
    $q = '?pageNumber=1&pageSize=100'
    $l1 = Get-Titles (Invoke-Api $DioceseUrl 'GET' 'GetEventList' $null $tokens.dreader "$q&when=1")
    $l2 = Get-Titles (Invoke-Api $DioceseUrl 'GET' 'GetEventList' $null $tokens.dadmin "$q&when=2")
    $own = "$tag Parish Own"
    $p1 = Invoke-Api $ParishUrl 'POST' 'SaveEvent' (New-EventBody $own '2026-12-15' '2026-12-15' 0 $null $true @($ids.B) @() 2 $cat.Youth) $tokens.aadmin
    $ids.Own = [int]$p1.Data
    $src1 = Get-Titles (Invoke-Api $ParishUrl 'GET' 'GetEventList' $null $tokens.astaff "$q&source=1")
    $src2 = Get-Titles (Invoke-Api $ParishUrl 'GET' 'GetEventList' $null $tokens.astaff "$q&source=2")
    $pAll = Get-Scalar "SELECT CONCAT(CAST(AllParishes AS int), '/', (SELECT COUNT(*) FROM dbo.ChurchEventParish WHERE ChurchEventId = $($ids.Own)), '/', ParishId) FROM dbo.ChurchEvent WHERE Id = $($ids.Own)"
    Add-Case 'E-14' 'Lists: Diocese reader upcoming has the weekly event and no draft; past is empty; the parish event saved in parish A (All Parishes and parish B ignored); source 1 own only, source 2 diocese only' `
        "weekly True draft False; past 0; 201 0/0/$($ids.A); own True weekly False; weekly True own False" `
        "weekly $($l1 -contains $weekly) draft $($l1 -contains $draft); past $(@($l2 | Where-Object { $_ -like "$tag*" }).Count); $($p1.Status) $pAll; own $($src1 -contains $own) weekly $($src1 -contains $weekly); weekly $($src2 -contains $weekly) own $($src2 -contains $own)" `
        (($l1 -contains $weekly) -and -not ($l1 -contains $draft) -and @($l2 | Where-Object { $_ -like "$tag*" }).Count -eq 0 -and $p1.Status -eq 201 -and $pAll -eq "0/0/$($ids.A)" -and ($src1 -contains $own) -and -not ($src1 -contains $weekly) -and ($src2 -contains $weekly) -and -not ($src2 -contains $own))
    #endregion

    #region E-15 update clears the switched-off values; the Parish portal cannot change a diocese event
    $upd2 = New-EventBody $weekly '2026-12-02' '2026-12-02' 0 '2027-01-27' $false @($ids.A) @(7) 2 $cat.Diocesan; $upd2.id = $ids.Weekly; $upd2.isAllDay = $true; $upd2.isRegistrationRequired = $false
    $u1 = Invoke-Api $DioceseUrl 'PUT' 'UpdateEvent' $upd2 $tokens.dadmin
    $stored = Get-Scalar "SELECT CONCAT(ISNULL(CONVERT(nvarchar(5), TimeFrom, 108), N'NULL'), '/', ISNULL(CONVERT(nvarchar(10), RecurrenceUntil, 23), N'NULL'), '/', ISNULL(RegistrationUrl, 'NULL'), '/', ISNULL(CostInfo, 'NULL')) FROM dbo.ChurchEvent WHERE Id = $($ids.Weekly)"
    $hij = New-EventBody 'Hijack' '2026-12-02' '2026-12-02' 0 $null $false @() @() 2 $cat.Diocesan; $hij.id = $ids.Weekly
    $u2 = Invoke-Api $ParishUrl 'PUT' 'UpdateEvent' $hij $tokens.aadmin
    Add-Case 'E-15' 'Update: all day, no repeat, no registration clears the times, the repeat end and the link (the cost stays); the Parish portal cannot change a diocese event' '200 Updated Successfully. NULL/NULL/NULL/Free; 404' "$($u1.Status) $($u1.Message) $stored; $($u2.Status)" ($u1.Status -eq 200 -and $u1.Message -eq 'Updated Successfully.' -and $stored -eq 'NULL/NULL/NULL/Free' -and $u2.Status -eq 404)
    #endregion

    #region E-16 Data Acquisition: Event Category (node 7)
    $c0 = Invoke-Api $DioceseUrl 'GET' 'GetSupportData' $null $tokens.dadmin '?supportDataId=7&pageNumber=1&pageSize=100' 'SupportData'
    $c1 = Invoke-Api $DioceseUrl 'POST' 'SaveSupportData' @{ supportDataId = 7; name = "$tag Category" } $tokens.dadmin '' 'SupportData'
    $catId = [int]$c1.Data
    $c2 = Invoke-Api $DioceseUrl 'POST' 'SaveSupportData' @{ supportDataId = 7; name = 'Youth' } $tokens.dadmin '' 'SupportData'
    $c3 = Invoke-Api $DioceseUrl 'POST' 'SaveEvent' (New-EventBody "$tag With Category" '2026-12-01' '2026-12-01' 0 $null $true @() @() 2 $catId) $tokens.dadmin
    $c4 = Invoke-Api $DioceseUrl 'DELETE' 'DeleteSupportData' $null $tokens.dadmin "?supportDataId=7&id=$catId" 'SupportData'
    $c5 = Invoke-Api $DioceseUrl 'DELETE' 'DeleteSupportData' $null $tokens.dadmin "?supportDataId=7&id=$($cat.Diocesan)" 'SupportData'
    Add-Case 'E-16' 'Data Acquisition Event Category (node 7): 6 system rows listed read only; add 201; a system name 409; an event uses the new category; delete in use 409; delete a system row 403' `
        '200 6 system; 201; 409 An Event Category With This Name Already Exists.; 201; 409 This Category Is Used By An Event And Cannot Be Deleted.; 403' `
        "$($c0.Status) $(@($c0.Data.items | Where-Object { $_.isSystem }).Count) system; $($c1.Status); $($c2.Status) $($c2.Message); $($c3.Status); $($c4.Status) $($c4.Message); $($c5.Status)" `
        ($c0.Status -eq 200 -and @($c0.Data.items | Where-Object { $_.isSystem }).Count -ge 6 -and $c1.Status -eq 201 -and $c2.Status -eq 409 -and $c2.Message -eq 'An Event Category With This Name Already Exists.' -and $c3.Status -eq 201 -and $c4.Status -eq 409 -and $c4.Message -eq 'This Category Is Used By An Event And Cannot Be Deleted.' -and $c5.Status -eq 403)
    #endregion

    #region E-17 a token of the other portal
    $x1 = Invoke-Api $DioceseUrl 'GET' 'GetEventList' $null $tokens.aadmin $q
    $x2 = Invoke-Api $DioceseUrl 'GET' 'GetEventCalendar' $null $tokens.aadmin $dec
    $x3 = Invoke-Api $DioceseUrl 'POST' 'SaveEvent' (New-EventBody "$tag Cross Portal" '2026-12-01' '2026-12-01' 0 $null $true @() @() 2 $cat.Diocesan) $tokens.aadmin
    $x4 = Invoke-Api $ParishUrl 'GET' 'GetEventList' $null $tokens.dadmin $q
    $x5 = Invoke-Api $ParishUrl 'GET' 'GetEventCalendar' $null $tokens.dadmin $dec
    $cross = Get-Scalar "SELECT COUNT(*) FROM dbo.ChurchEvent WHERE Title = N'$tag Cross Portal'"
    Add-Case 'E-17' 'A token of the other portal: a Parish token (role 1, which also holds Read/Write on Diocese Events 60 in this diocese, so the menu right passes) on the Diocese API, and a Diocese token on the Parish API, are refused by the service' `
        '403 x5, nothing saved' "$($x1.Status), $($x2.Status), $($x3.Status), $($x4.Status), $($x5.Status), $cross saved" ($x1.Status -eq 403 -and $x2.Status -eq 403 -and $x3.Status -eq 403 -and $x4.Status -eq 403 -and $x5.Status -eq 403 -and $cross -eq '0')
    #endregion

    #region E-18 removals and delete
    $flyerPath = Join-Path $eventsFolder (Get-Scalar "SELECT StoredName FROM dbo.ChurchEventFile WHERE Id = $($ids.Flyer)")
    $d1 = Invoke-Api $DioceseUrl 'DELETE' 'DeleteFile' $null $tokens.dadmin "?eventId=$($ids.Weekly)&fileId=$($ids.Flyer)"
    $d2 = Invoke-Api $DioceseUrl 'DELETE' 'RemoveBanner' $null $tokens.dadmin "?eventId=$($ids.Weekly)"
    $d3 = Invoke-Api $ParishUrl 'DELETE' 'DeleteEvent' $null $tokens.aadmin "?id=$($ids.Weekly)"
    $d4 = Invoke-Api $DioceseUrl 'DELETE' 'DeleteEvent' $null $tokens.dadmin "?id=$($ids.Weekly)"
    $d5 = Invoke-Api $ParishUrl 'GET' 'GetEventCalendar' $null $tokens.astaff $dec
    Add-Case 'E-18' 'Removals: the flyer (file deleted) and the banner 200; the Parish portal cannot delete a diocese event (404); the Diocese portal 200; the event leaves the parish calendar' `
        '200 file gone; 200 Banner Removed Successfully.; 404; 200 Deleted Successfully.; 0 rows' `
        "$($d1.Status) file $(if (Test-Path $flyerPath) { 'kept' } else { 'gone' }); $($d2.Status) $($d2.Message); $($d3.Status); $($d4.Status) $($d4.Message); $(@($d5.Data | Where-Object { $_.eventId -eq $ids.Weekly }).Count) rows" `
        ($d1.Status -eq 200 -and -not (Test-Path $flyerPath) -and $d2.Status -eq 200 -and $d2.Message -eq 'Banner Removed Successfully.' -and $d3.Status -eq 404 -and $d4.Status -eq 200 -and $d4.Message -eq 'Deleted Successfully.' -and @($d5.Data | Where-Object { $_.eventId -eq $ids.Weekly }).Count -eq 0)
    #endregion
}
finally
{
    #region Cleanup
    if ($ids.D)
    {
        $stored = @(Invoke-Sql "SELECT f.StoredName FROM dbo.ChurchEventFile AS f INNER JOIN dbo.ChurchEvent AS e ON e.Id = f.ChurchEventId WHERE e.DioceseId = $($ids.D) UNION ALL SELECT BannerStoredName FROM dbo.ChurchEvent WHERE DioceseId = $($ids.D) AND BannerStoredName IS NOT NULL" | Where-Object { $_ -and $_.Trim() } | ForEach-Object { $_.Trim() })
        foreach ($s in $stored) { $path = Join-Path $eventsFolder $s; if (Test-Path $path) { Remove-Item $path -Force } }
        $cleanup = @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @D int = $($ids.D);
IF EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = @D AND Code <> N'$tag') THROW 50001, 'Guard: the diocese is not the e2e diocese; nothing was removed.', 1;
DELETE f FROM dbo.ChurchEventFile AS f INNER JOIN dbo.ChurchEvent AS e ON e.Id = f.ChurchEventId WHERE e.DioceseId = @D;
DELETE r FROM dbo.ChurchEventRole AS r INNER JOIN dbo.ChurchEvent AS e ON e.Id = r.ChurchEventId WHERE e.DioceseId = @D;
DELETE p FROM dbo.ChurchEventParish AS p INNER JOIN dbo.ChurchEvent AS e ON e.Id = p.ChurchEventId WHERE e.DioceseId = @D;
DELETE FROM dbo.ChurchEvent WHERE DioceseId = @D;
DELETE FROM dbo.ChurchEventCategory WHERE DioceseId = @D;
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @D;
DELETE FROM Diocese.ModuleRight WHERE DioceseId = @D;
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
IF OBJECT_ID(N'Diocese.PasswordReset', N'U') IS NOT NULL DELETE pr FROM Diocese.PasswordReset AS pr INNER JOIN dbo.UserDetails AS u ON u.Id = pr.UserId WHERE u.Email LIKE N'$tag.%$domain';
UPDATE dbo.UserDetails SET CreatedBy = NULL, UpdatedBy = NULL WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Parish WHERE DioceseId = @D;
DELETE FROM dbo.Diocese WHERE Id = @D;
COMMIT TRANSACTION;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM dbo.ChurchEvent WHERE Title LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.ChurchEventCategory WHERE Name LIKE N'$tag%') AS varchar(12));
"@
        $left = Get-Scalar $cleanup
        $filesLeft = @($stored | Where-Object { Test-Path (Join-Path $eventsFolder $_) }).Count
        Add-Case 'E-99' 'Cleanup: the e2e diocese, parishes, accounts, rights, events, categories and stored files' '0 rows, 0 files left' "$left rows, $filesLeft files left" ($left -eq '0' -and $filesLeft -eq 0)
    }
    $env:SQLCMDPASSWORD = $null
    $http.Dispose()
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 300
$results | Where-Object { $_.Status -ne 'Pass' } | Format-List Id, Expected, Actual | Out-String -Width 300
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Diocese: $DioceseUrl    Parish: $ParishUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
