# End-to-end checks of Event phase 10 (Dashboard and Calendar: Dashboard/GetCalendar of script 119 and the Dashboard/GetDashboard figures of script 116) against the Event API
# running on the legacy database optionccom_ed (scripts 116 and 119 over 104 to 113). The calendar is the new endpoint; the dashboard is read once to prove that the figures and the
# calendar agree on the same fixture events.
# Usage (the Event API must be running; direct: https://localhost:5085, through the gateway: http://localhost:5080/event):
#   powershell -File e2e-phase10-ed.ps1 [-BaseUrl https://localhost:5085] [-ShowActual]   (-ShowActual prints the actual value of passing cases too)
# Database access: ConnectionStrings:ConnString from the environment or the Event API user-secrets (SQL login, Get-EventConnectionString.ps1; no longer in appsettings.Development.json); the password travels only in the SQLCMDPASSWORD environment variable of
# this process. Nothing secret is printed or written. DDL is never run: only SELECT, INSERT and DELETE of fixture rows (dbo.UserDetails is only INSERTed into and DELETEd from).
# Fixtures: two fictional organisations "E2E Org P10 <tag> A/B", fictional staff accounts <tag>.*@e2e.catholicconnect.local, six events of organisation A (single day, multi day,
# a month later, deleted, typed, in the Eastern time zone) and one of B, all inserted by SQL as script 107 defines dbo.Event; everything is removed by this run's own tag.
# Not covered (documented): the Deny right and the licence of the organisation (the dashboard has no feature right of its own: its refusal rules are those of the sign-in, covered by
# the earlier phase scripts), Read Only (does not exist on optionccom_ed), the browser page.
# Transport: curl.exe (Windows PowerShell 5.1 stops connecting to the https dev server after the first 403).
param([string]$BaseUrl = 'https://localhost:5085', [switch]$ShowActual)

$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$settings = Get-Content (Join-Path $repo 'Source\Backend\src\Services\Event\CatholicConnect.Event.API\appsettings.Development.json') -Raw | ConvertFrom-Json
. (Join-Path $PSScriptRoot '..\Get-EventConnectionString.ps1')
$parts = @{}
foreach ($pair in (Get-EventConnectionString $repo).Split(';')) { if ($pair -match '^\s*([^=]+)=(.*)$') { $parts[$Matches[1].Trim().ToLower()] = $Matches[2].Trim() } }
$Server = $parts['server']; $Database = $parts['database']; $SqlUser = $parts['user id']; $env:SQLCMDPASSWORD = $parts['password']

#region Helpers
function Invoke-Sql([string]$query)
{
    $output = & sqlcmd -S $Server -U $SqlUser -d $Database -C -I -b -W -h -1 -s '|' -Q "SET NOCOUNT ON; $query"
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $output" }
    return $output
}
function Get-Scalar([string]$query) { $o = Invoke-Sql $query | Select-Object -Last 1; if ($null -eq $o) { return '' }; return "$o".Trim() }
function Cnt([string]$query) { return [int](Get-Scalar $query) }

# One HTTP call through curl.exe; returns the status, the parsed envelope, its message / data and the raw text.
function Invoke-Api([string]$method, [string]$controller, [string]$action, [string]$query, $body, [string]$token)
{
    $uri = "$BaseUrl/api/v1/$controller/$action"
    if ($query) { $uri = "${uri}?$query" }
    $out = [IO.Path]::GetTempFileName(); $temps = New-Object System.Collections.Generic.List[string]
    $curlArgs = @('-sk', '--max-time', '120', '-X', $method, '-o', $out, '-w', '%{http_code}|%{content_type}')
    if ($token) { $curlArgs += @('-H', "Authorization: Bearer $token") }
    $empty = [pscustomobject]@{ Status = 0; Raw = ''; Body = $null; Message = "transport error on $method $controller/${action}"; Data = $null }
    try
    {
        if ($null -ne $body)
        {
            $in = [IO.Path]::GetTempFileName(); $temps.Add($in)
            $json = if ($body -is [string]) { $body } else { $body | ConvertTo-Json -Compress -Depth 10 }
            [IO.File]::WriteAllText($in, $json, (New-Object Text.UTF8Encoding($false)))
            $curlArgs += @('-H', 'Content-Type: application/json', '--data-binary', "@$in")
        }
        $curlArgs += $uri
        $info = & curl.exe @curlArgs
        if ($LASTEXITCODE -ne 0) { $empty.Message = "$($empty.Message): curl exit $LASTEXITCODE"; return $empty }
        $status = [int]("$info".Split('|')[0])
        $bytes = [IO.File]::ReadAllBytes($out)
    }
    finally { Remove-Item $out -ErrorAction SilentlyContinue; foreach ($t in $temps) { Remove-Item $t -ErrorAction SilentlyContinue } }
    $raw = ''; $parsed = $null
    if ($bytes.Length -gt 0) { $raw = [Text.Encoding]::UTF8.GetString($bytes); try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = $status; Raw = $raw; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }) }
}
function Cal([string]$start, [string]$end, $type, [string]$token)
{
    $q = "startDate=$start&endDate=$end"
    if ($null -ne $type) { $q += "&eventTypeId=$type" }
    return Invoke-Api 'GET' 'Dashboard' 'GetCalendar' $q $null $token
}
function Names($r) { return @(@($r.Data) | Where-Object { $null -ne $_ } | ForEach-Object { $_.name }) }
function V($r, [string]$msg) { return ($r.Status -eq 400 -and (@($r.Body.errors | ForEach-Object { $_.message }) -ccontains $msg)) }
function VS($r) { return "$($r.Status) [$((@($r.Body.errors | ForEach-Object { $_.message })) -join '; ')]" }

function ConvertTo-Base64Url([byte[]]$bytes) { return [Convert]::ToBase64String($bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_') }
# A bearer token signed like the Event token generator signs it (HS256, ASCII key); the key is read from the Development settings into a variable and is never printed or written.
function New-ForgedToken([int]$userId, [string]$email, [int]$roleId, [int]$orgId, [string]$key = $settings.JWTSetting.SecurityKey, [int]$expireIn = 1800, [string]$alg = 'HS256')
{
    $now = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
    $payload = [ordered]@{ UserId = "$userId"; UserName = $email; Email = $email; FirstName = 'E2E'; LastName = 'Forged'; RoleId = "$roleId"; DioceseId = '0'; ParishId = "$orgId"; nbf = $now - 60; iat = $now - 60; exp = $now + $expireIn; iss = $settings.JWTSetting.Issuer; aud = $settings.JWTSetting.Audience }
    $signingInput = (ConvertTo-Base64Url ([Text.Encoding]::UTF8.GetBytes((([ordered]@{ alg = $alg; typ = 'JWT' }) | ConvertTo-Json -Compress)))) + '.' + (ConvertTo-Base64Url ([Text.Encoding]::UTF8.GetBytes(($payload | ConvertTo-Json -Compress))))
    if ($alg -eq 'none') { return $signingInput + '.' }
    $hmac = New-Object System.Security.Cryptography.HMACSHA256(, [Text.Encoding]::ASCII.GetBytes($key))
    return $signingInput + '.' + (ConvertTo-Base64Url ($hmac.ComputeHash([Text.Encoding]::ASCII.GetBytes($signingInput))))
}
function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}

$results = New-Object System.Collections.Generic.List[object]
function Add-Case([string]$id, [string]$case, [string]$expected, [string]$actual, [bool]$pass)
{
    $results.Add([pscustomobject]@{ Id = $id; Status = $(if ($pass) { 'Pass' } else { 'Fail' }); Case = $case; Expected = $expected; Actual = $actual })
}
#endregion

$tag = "e2e$(Get-Random -Minimum 100000 -Maximum 999999)"
$prefix = "E2E$tag"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password
$mail = @{ admin = "$tag.admin$domain"; admin2 = "$tag.adminb$domain" }
$orgSel = "SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org P10 $tag %'"
$evSel = "SELECT Id FROM dbo.Event WHERE OrgId IN ($orgSel)"
$today = (Get-Date).ToUniversalTime().Date
$base = $today.AddDays(10)
function D([int]$offset) { return $base.AddDays($offset).ToString('yyyy-MM-dd') }
$orgA = 0; $orgB = 0

try
{
    #region Pre-flight (read only)
    $missing = @(Invoke-Sql "SELECT n FROM (VALUES (N'Event.usp_Calendar_Get'), (N'Event.usp_Dashboard_Get'), (N'dbo.Event'), (N'Event.SupportData'), (N'dbo.UserDetails'), (N'dbo.Organizations'), (N'dbo.usp_Password_Encrypt')) AS v(n) WHERE OBJECT_ID(n) IS NULL" | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    if ($missing.Count -gt 0) { throw "STOP: objects missing on $Database (script 119 not applied?): $($missing -join ', ')" }
    $apiUp = Invoke-Api 'GET' 'Dashboard' 'GetCalendar' "startDate=$(D 0)&endDate=$(D 1)" $null ''
    if ($apiUp.Status -ne 401) { throw "STOP: the API at $BaseUrl does not answer 401 to an anonymous GetCalendar (got $($apiUp.Status)): is it a build with the calendar endpoint?" }
    #endregion

    #region Setup: two organisations, two organisers, lookup rows, events (SQL, as script 107 defines the tables)
    $setup = @"
DECLARE @pm varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pm OUTPUT;
INSERT INTO dbo.Organizations (OrganizationName, IsEMSAccess, IsDMSAccess, DMSStartDate, DMSEndDate) VALUES ('E2E Org P10 $tag A', 1, 0, DATEADD(day, -1, CAST(GETDATE() AS date)), DATEADD(day, 30, CAST(GETDATE() AS date)));
DECLARE @A int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Organizations (OrganizationName, IsEMSAccess, IsDMSAccess, DMSStartDate, DMSEndDate) VALUES ('E2E Org P10 $tag B', 1, 0, DATEADD(day, -1, CAST(GETDATE() AS date)), DATEADD(day, 30, CAST(GETDATE() AS date)));
DECLARE @B int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, CreatedDate, CreatedBy, IsEMSAccess, EMSRoleId, IsDeleted) VALUES
 (@A, 0, 'E2E', 'Admin',  '$($mail.admin)',  @pm, GETDATE(), 0, 1, 2, 0),
 (@B, 0, 'E2E', 'AdminB', '$($mail.admin2)', @pm, GETDATE(), 0, 1, 2, 0);
INSERT INTO Event.SupportData (OrgId, NodeId, Name, CreatedAt, SystemKey) VALUES
 (@A, 1, N'E2E Location $tag', SYSUTCDATETIME(), NULL), (@A, 2, N'E2E Category $tag', SYSUTCDATETIME(), NULL), (@A, 3, N'E2E Type $tag', SYSUTCDATETIME(), NULL), (@A, 4, N'E2E Planned $tag', SYSUTCDATETIME(), NULL), (@A, 6, N'E2E Cash $tag', SYSUTCDATETIME(), NULL),
 (@B, 1, N'E2E Location $tag', SYSUTCDATETIME(), NULL), (@B, 2, N'E2E Category $tag', SYSUTCDATETIME(), NULL), (@B, 3, N'E2E Type $tag', SYSUTCDATETIME(), NULL), (@B, 4, N'E2E Planned $tag', SYSUTCDATETIME(), NULL);
DECLARE @MA int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.admin)'), @MB int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.admin2)');
DECLARE @LA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 1), @CA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 2), @TA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 3), @PA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 4);
DECLARE @LB int = (SELECT Id FROM Event.SupportData WHERE OrgId = @B AND NodeId = 1), @CB int = (SELECT Id FROM Event.SupportData WHERE OrgId = @B AND NodeId = 2), @TB int = (SELECT Id FROM Event.SupportData WHERE OrgId = @B AND NodeId = 3), @PB int = (SELECT Id FROM Event.SupportData WHERE OrgId = @B AND NodeId = 4);
INSERT INTO dbo.Event (OrgId, Name, Description, ModeOfEvent, StartsAtUtc, EndsAtUtc, TimeZoneId, LocationId, CategoryId, EventTypeId, StatusId, CoordinatorUserId, CreatedBy, IsDeleted) VALUES
 (@A, '$prefix Single',  'An e2e event.', 0, CONVERT(datetime2(0), '$(D 0) 10:00:00', 120),  CONVERT(datetime2(0), '$(D 0) 12:00:00', 120),  'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@A, '$prefix Multi',   'An e2e event.', 0, CONVERT(datetime2(0), '$(D -2) 09:00:00', 120), CONVERT(datetime2(0), '$(D 1) 17:00:00', 120),  'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@A, '$prefix Later',   'An e2e event.', 0, CONVERT(datetime2(0), '$(D 40) 10:00:00', 120), CONVERT(datetime2(0), '$(D 40) 12:00:00', 120), 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@A, '$prefix Deleted', 'An e2e event.', 0, CONVERT(datetime2(0), '$(D 0) 10:00:00', 120),  CONVERT(datetime2(0), '$(D 0) 12:00:00', 120),  'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 1),
 (@A, '$prefix Typed',   'An e2e event.', 0, CONVERT(datetime2(0), '$(D 3) 10:00:00', 120),  CONVERT(datetime2(0), '$(D 3) 12:00:00', 120),  'UTC', @LA, @CA, @TA,  @PA, @MA, @MA, 0),
 (@A, '$prefix Eastern', 'An e2e event.', 0, CONVERT(datetime2(0), '$(D 5) 15:00:00', 120),  CONVERT(datetime2(0), '$(D 5) 17:00:00', 120),  'Eastern Standard Time', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@B, '$prefix Other',   'An e2e event.', 0, CONVERT(datetime2(0), '$(D 0) 10:00:00', 120),  CONVERT(datetime2(0), '$(D 0) 12:00:00', 120),  'UTC', @LB, @CB, @TB,  @PB, @MB, @MB, 0);
INSERT INTO Event.EventDetail (EventId, NumberOfParticipants, Tags, IsVolunteerRequired, MaxVolunteers, Greeting1, Greeting2, OrganizerLogoFileName, CreatedBy)
SELECT Id, 25, N'e2e,p10', 0, 0, N'Welcome E2E', N'Thanks E2E', NULL, CoordinatorUserId FROM dbo.Event WHERE OrgId IN (@A, @B);
INSERT INTO Event.EventSetting (EventId) SELECT Id FROM dbo.Event WHERE OrgId IN (@A, @B);
DECLARE @EvS int = (SELECT Id FROM dbo.Event WHERE Name = '$prefix Single'), @EvD int = (SELECT Id FROM dbo.Event WHERE Name = '$prefix Deleted'), @EvO int = (SELECT Id FROM dbo.Event WHERE Name = '$prefix Other'), @PayA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 6);
INSERT INTO Event.Speaker (EventId, FirstName, LastName, Email) VALUES (@EvS, N'Sam', N'Speaker', N'$tag.speaker@e2e.catholicconnect.local'), (@EvD, N'Gone', N'Speaker', N'$tag.gonespeaker@e2e.catholicconnect.local'), (@EvO, N'Other', N'Speaker', N'$tag.otherspeaker@e2e.catholicconnect.local');
INSERT INTO Event.Sponsor (EventId, Name, SponsorshipType, DonationType, Amount, ItemName, ItemCount) VALUES (@EvS, N'E2E Cash Sponsor', 1, 1, 100.00, NULL, NULL), (@EvS, N'E2E Item Sponsor', 1, 2, NULL, N'Chairs', 10), (@EvO, N'E2E Other Sponsor', 1, 1, 999.00, NULL, NULL);
INSERT INTO Event.Donation (EventId, Name, PaymentTypeId, Amount, DonationDate) VALUES (@EvS, N'E2E Donor', @PayA, 25.50, CAST(GETDATE() AS date));
INSERT INTO Event.ChecklistTask (EventId, Title, DueDate, IsCompleted, IsImportant, SortOrder) VALUES
 (@EvS, N'E2E Overdue Task', DATEADD(day, -3, CAST(GETDATE() AS date)), 0, 0, 1), (@EvS, N'E2E Future Important', DATEADD(day, 20, CAST(GETDATE() AS date)), 0, 1, 2), (@EvS, N'E2E Undated Task', NULL, 0, 0, 3),
 (@EvS, N'E2E Done Task', DATEADD(day, -5, CAST(GETDATE() AS date)), 1, 0, 4), (@EvO, N'E2E Other Task', DATEADD(day, -9, CAST(GETDATE() AS date)), 0, 0, 1);
SELECT CAST(@A AS varchar(12)) + '|' + CAST(@B AS varchar(12)) + '|' + CAST(@TA AS varchar(12)) + '|' + CAST(@TB AS varchar(12)) + '|' + CAST(@MA AS varchar(12));
"@
    $ids = (Invoke-Sql $setup | Select-Object -Last 1).Split('|')
    $orgA = [int]$ids[0]; $orgB = [int]$ids[1]; $typeA = [int]$ids[2]; $typeB = [int]$ids[3]; $adminId = [int]$ids[4]
    $adminToken = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin; password = $passAdmin } '').Data.token
    $admin2Token = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin2; password = $passAdmin } '').Data.token
    $evCount = Cnt "SELECT COUNT(*) FROM dbo.Event WHERE OrgId IN ($orgSel)"
    Add-Case 'E10-00' 'Setup: two organisations, two organisers who sign in, support rows and 7 events (6 of A, one of them deleted, and 1 of B) inserted by SQL' 'two tokens, 7 events' "tokens=$([bool]$adminToken)/$([bool]$admin2Token) org=$orgA,$orgB events=$evCount" ($adminToken -and $admin2Token -and $orgA -gt 0 -and $orgB -gt 0 -and $evCount -eq 7)

    function Snap { return (Get-Scalar "SELECT CAST(COUNT(*) AS varchar(10)) + '/' + ISNULL(CAST(CHECKSUM_AGG(CHECKSUM(*)) AS varchar(20)), '0') FROM dbo.Event WHERE OrgId IN ($orgSel)") }
    $snap0 = Snap
    #endregion

    #region Anonymous and forged tokens
    $anon = @((Invoke-Api 'GET' 'Dashboard' 'GetCalendar' "startDate=$(D 0)&endDate=$(D 1)" $null ''), (Invoke-Api 'GET' 'Dashboard' 'GetDashboard' '' $null ''))
    Add-Case 'E10-01' 'GetCalendar and GetDashboard without a token' '401 x2' "$($anon[0].Status) $($anon[1].Status)" ($anon[0].Status -eq 401 -and $anon[1].Status -eq 401)
    $forged = [ordered]@{
        'other key' = (New-ForgedToken $adminId $mail.admin 2 $orgA 'a-completely-different-signing-key-0123456789')
        'expired'   = (New-ForgedToken $adminId $mail.admin 2 $orgA $settings.JWTSetting.SecurityKey -3600)
        'alg none'  = (New-ForgedToken $adminId $mail.admin 2 $orgA $settings.JWTSetting.SecurityKey 1800 'none')
        'garbage'   = 'not.a.jwt'
    }
    $fs = foreach ($k in $forged.Keys) { "$k=$((Cal (D 0) (D 1) $null $forged[$k]).Status)" }
    Add-Case 'E10-02' 'GetCalendar with a token signed with another key, an expired token, an unsigned token and garbage' '401 x4' ($fs -join ' ') (@($fs | Where-Object { $_ -notlike '*=401' }).Count -eq 0)
    #endregion

    #region The window
    $w = Cal (D -5) (D 10) $null $adminToken
    $n = Names $w
    Add-Case 'E10-10' 'A window around the fixtures: the events of the organisation only, ordered by start; not the deleted event, not the event of the other organisation, not the event a month later' "200 Data retrieved successfully.; Multi, Single, Typed, Eastern in that order" "$($w.Status) $($w.Message); $($n -join ', ')" ($w.Status -eq 200 -and $w.Message -ceq 'Data retrieved successfully.' -and ($n -join '|') -ceq "$prefix Multi|$prefix Single|$prefix Typed|$prefix Eastern")
    $one = @($w.Data | Where-Object { $_.name -ceq "$prefix Single" })[0]
    $keys = if ($one) { @($one.PSObject.Properties | ForEach-Object { $_.Name }) } else { @() }
    Add-Case 'E10-11' 'The fields of an entry: id, name, local start and end, location, type (null without one), status, category; nothing else' 'id,name,startsAt,endsAt,locationName,eventTypeName,statusName,categoryName; values of the fixture' "$($keys -join ','); $($one.startsAt) $($one.endsAt) $($one.locationName) type=$($one.eventTypeName) $($one.statusName) $($one.categoryName)" ((($keys | Sort-Object) -join ',') -ceq (('id,name,startsAt,endsAt,locationName,eventTypeName,statusName,categoryName'.Split(',') | Sort-Object) -join ',') -and $one.startsAt -like "$(D 0)T10:00:00*" -and $one.endsAt -like "$(D 0)T12:00:00*" -and $one.locationName -ceq "E2E Location $tag" -and $null -eq $one.eventTypeName -and $one.statusName -ceq "E2E Planned $tag" -and $one.categoryName -ceq "E2E Category $tag")
    $empty = Cal (D 20) (D 30) $null $adminToken
    Add-Case 'E10-12' 'A window with no event answers 200 and an empty list, not an error' '200; 0 entries' "$($empty.Status) $($empty.Message); $(@(Names $empty).Count)" ($empty.Status -eq 200 -and @(Names $empty).Count -eq 0)
    $later = Cal (D 38) (D 42) $null $adminToken
    Add-Case 'E10-13' 'The event a month later shows in its own window (and only there)' '200; Later only' "$($later.Status); $((Names $later) -join ', ')" ($later.Status -eq 200 -and ((Names $later) -join '|') -ceq "$prefix Later")
    #endregion

    #region Overlap rules (inclusive dates)
    $oStart = Cal (D 1) (D 1) $null $adminToken        # the last day of Multi
    $oBefore = Cal (D -4) (D -3) $null $adminToken     # the two days before Multi starts
    $oFirst = Cal (D -2) (D -2) $null $adminToken      # the first day of Multi
    $oAfter = Cal (D 2) (D 2) $null $adminToken        # the day after Multi ends
    Add-Case 'E10-20' 'Overlap: a one-day window on the last day of a multi-day event includes it; on its first day includes it; the day after its end and the days before its start do not; a one-day window is allowed' 'Multi: last day yes, first day yes, day after no, before no' "last=$((Names $oStart) -join ',') first=$((Names $oFirst) -join ',') after=$((Names $oAfter) -join ',') before=$((Names $oBefore) -join ',')" ((Names $oStart) -ccontains "$prefix Multi" -and (Names $oFirst) -ccontains "$prefix Multi" -and (Names $oAfter) -cnotcontains "$prefix Multi" -and (Names $oBefore) -cnotcontains "$prefix Multi" -and $oStart.Status -eq 200)
    #endregion

    #region Event type filter
    $t1 = Cal (D -5) (D 10) $typeA $adminToken
    $t2 = Cal (D -5) (D 10) $typeB $adminToken
    $t3 = Cal (D -5) (D 10) 2147483647 $adminToken
    $typed = @($t1.Data)[0]
    Add-Case 'E10-30' 'Event type filter: the type of organisation A returns the typed event with its type name; the type of organisation B and an unknown type return nothing (a foreign id leaks nothing)' 'Typed only with the type name; none; none' "$((Names $t1) -join ',') type=$($typed.eventTypeName); B-type=$(@(Names $t2).Count); unknown=$(@(Names $t3).Count)" (((Names $t1) -join '|') -ceq "$prefix Typed" -and $typed.eventTypeName -ceq "E2E Type $tag" -and @(Names $t2).Count -eq 0 -and @(Names $t3).Count -eq 0 -and $t2.Status -eq 200)
    #endregion

    #region Time zone
    $east = @(@($w.Data) | Where-Object { $_.name -ceq "$prefix Eastern" })[0]
    $utcStart = [datetime]::ParseExact("$(D 5) 15:00:00", 'yyyy-MM-dd HH:mm:ss', [Globalization.CultureInfo]::InvariantCulture)
    $localStart = [datetime]::Parse($east.startsAt, [Globalization.CultureInfo]::InvariantCulture)
    $diff = ($utcStart - $localStart).TotalHours
    Add-Case 'E10-40' 'The times are those of the event time zone (Eastern: 4 or 5 hours behind UTC), decided by the server, not the client clock' 'start is 4 or 5 hours before the UTC start' "utc 15:00 local $($east.startsAt) diff=$diff h" ($diff -eq 4 -or $diff -eq 5)
    #endregion

    #region Validation
    $v = [ordered]@{
        'no dates'          = (Invoke-Api 'GET' 'Dashboard' 'GetCalendar' '' $null $adminToken)
        'no end'            = (Invoke-Api 'GET' 'Dashboard' 'GetCalendar' "startDate=$(D 0)" $null $adminToken)
        'end before start'  = (Cal (D 5) (D 4) $null $adminToken)
        '63 days'           = (Cal (D 0) (D 62) $null $adminToken)
        'type 0'            = (Cal (D 0) (D 1) 0 $adminToken)
        'type -3'           = (Cal (D 0) (D 1) -3 $adminToken)
        'not a date'        = (Invoke-Api 'GET' 'Dashboard' 'GetCalendar' 'startDate=abc&endDate=def' $null $adminToken)
    }
    $vs = foreach ($k in $v.Keys) { "$k=$($v[$k].Status)" }
    $r62 = Cal (D 0) (D 61) $null $adminToken
    Add-Case 'E10-50' 'Invalid windows: both dates missing, the end missing, the end before the start, 63 days, an event type of 0 or less, text for a date' '400 x7' ($vs -join ' ') (@($vs | Where-Object { $_ -notlike '*=400' }).Count -eq 0)
    Add-Case 'E10-51' 'The messages: Start date is required., End date cannot be before start date., The calendar window must be at most 62 days., Event type is invalid.; and exactly 62 days is allowed' 'messages; 62 days 200' "$(VS $v['no dates']) | $(VS $v['end before start']) | $(VS $v['63 days']) | $(VS $v['type 0']) | 62 days=$($r62.Status)" ((V $v['no dates'] 'Start date is required.') -and (V $v['end before start'] 'End date cannot be before start date.') -and (V $v['63 days'] 'The calendar window must be at most 62 days.') -and (V $v['type 0'] 'Event type is invalid.') -and $r62.Status -eq 200)
    #endregion

    #region Tenancy
    $b = Cal (D -5) (D 10) $null $admin2Token
    $leak = @(Names $w) | Where-Object { $_ -ceq "$prefix Other" }
    Add-Case 'E10-60' 'Tenancy: organisation B sees only its own event and organisation A never sees it; a client-sent parish value is ignored' 'B: Other only; A: no Other' "B=$((Names $b) -join ','); A leaks=$(@($leak).Count)" (((Names $b) -join '|') -ceq "$prefix Other" -and @($leak).Count -eq 0)
    $spoof = Invoke-Api 'GET' 'Dashboard' 'GetCalendar' "startDate=$(D -5)&endDate=$(D 10)&parishId=$orgB&orgId=$orgB" $null $adminToken
    Add-Case 'E10-61' 'A parishId / orgId in the query string does not change the organisation (always the token''s)' 'still A''s four events, no Other' "$((Names $spoof) -join ',')" (((Names $spoof) -join '|') -ceq "$prefix Multi|$prefix Single|$prefix Typed|$prefix Eastern")
    #endregion

    #region Dashboard agrees with the calendar
    $d = Invoke-Api 'GET' 'Dashboard' 'GetDashboard' '' $null $adminToken
    $dn = @(@($d.Data.nextEvents) | ForEach-Object { $_.name })
    Add-Case 'E10-70' 'The dashboard of organisation A counts the 5 live events (not the deleted one, not B''s) and lists the not-ended ones as next events, the same events the calendar shows' 'totalEvents 5; Multi, Single, Typed, Eastern, Later next' "$($d.Status) total=$($d.Data.totalEvents) upcoming=$($d.Data.upcomingEvents) next=$($dn -join ',')" ($d.Status -eq 200 -and $d.Data.totalEvents -eq 5 -and $d.Data.upcomingEvents -ge 4 -and $dn -ccontains "$prefix Single" -and $dn -ccontains "$prefix Later" -and $dn -cnotcontains "$prefix Deleted" -and $dn -cnotcontains "$prefix Other")
    #endregion

    $dt = @(@($d.Data.tasks) | ForEach-Object { $_.title })
    Add-Case 'E10-71' 'Dashboard speakers and sponsors: counts of the live events of the organisation only (1 speaker: not the one of the deleted event nor of B; 2 sponsors: the cash and the in-kind one, not B''s)' 'totalSpeakers 1; totalSponsors 2' "speakers=$($d.Data.totalSpeakers) sponsors=$($d.Data.totalSponsors)" ($d.Data.totalSpeakers -eq 1 -and $d.Data.totalSponsors -eq 2)
    $inc = @(@($d.Data.income) | Where-Object { $_.currencyCode -ceq 'USD' })[0]
    Add-Case 'E10-72' 'Dashboard income per currency: the donation (25.50) and the CASH sponsorship (100.00) are summed per currency; the in-kind sponsor and the other organisation add nothing' 'one USD row: donationAmount 25.50, sponsorAmount 100.00' "rows=$(@($d.Data.income).Count) donation=$($inc.donationAmount) sponsor=$($inc.sponsorAmount)" (@($d.Data.income).Count -eq 1 -and $inc.donationAmount -eq 25.5 -and $inc.sponsorAmount -eq 100)
    Add-Case 'E10-73' 'Dashboard task widget: pending tasks only (not the completed one, not B''s), overdue first, then by due date, the undated last' 'Overdue, Future Important, Undated in that order' "$($dt -join ' | ')" (($dt -join '|') -ceq 'E2E Overdue Task|E2E Future Important|E2E Undated Task')
    $t0 = @($d.Data.tasks)[0]
    Add-Case 'E10-74' 'Dashboard task fields: the overdue task carries its event name and event id, isOverdue true; the future one is important and not overdue; pendingTasks and overdueTasks agree' 'overdue true; important true; pending 3; overdue 1' "t0 overdue=$($t0.isOverdue) event=$($t0.eventName); t1 important=$(@($d.Data.tasks)[1].isImportant) overdue=$(@($d.Data.tasks)[1].isOverdue); pending=$($d.Data.pendingTasks) overdue=$($d.Data.overdueTasks)" ($t0.isOverdue -eq $true -and $t0.eventName -ceq "$prefix Single" -and $t0.eventId -gt 0 -and @($d.Data.tasks)[1].isImportant -eq $true -and @($d.Data.tasks)[1].isOverdue -eq $false -and $d.Data.pendingTasks -eq 3 -and $d.Data.overdueTasks -eq 1)
    $cid = [int](Get-Scalar "SELECT Id FROM Event.ChecklistTask WHERE Title = N'E2E Overdue Task' AND EventId IN ($evSel)")
    $comp = Invoke-Api 'PUT' 'Checklist' 'SetTaskCompleted' "eventId=$($t0.eventId)&id=$cid&isCompleted=true" $null $adminToken
    $d2 = Invoke-Api 'GET' 'Dashboard' 'GetDashboard' '' $null $adminToken
    $dt2 = @(@($d2.Data.tasks) | ForEach-Object { $_.title })
    Add-Case 'E10-75' 'Completing a task through the existing Checklist endpoint (what the widget button calls) removes it from the widget and lowers the counts' 'complete 200; widget: Future Important, Undated; pending 2; overdue 0' "complete=$($comp.Status) $($comp.Message); widget=$($dt2 -join ' | '); pending=$($d2.Data.pendingTasks) overdue=$($d2.Data.overdueTasks)" ($comp.Status -eq 200 -and ($dt2 -join '|') -ceq 'E2E Future Important|E2E Undated Task' -and $d2.Data.pendingTasks -eq 2 -and $d2.Data.overdueTasks -eq 0)
    $db = Invoke-Api 'GET' 'Dashboard' 'GetDashboard' '' $null $admin2Token
    Add-Case 'E10-76' 'Organisation B sees only its own figures on the dashboard (1 speaker, 1 sponsor, income 999.00 USD, its one overdue task)' 'speakers 1; sponsors 1; sponsor income 999; 1 task' "speakers=$($db.Data.totalSpeakers) sponsors=$($db.Data.totalSponsors) income=$(@($db.Data.income)[0].sponsorAmount) tasks=$(@($db.Data.tasks).Count)" ($db.Data.totalSpeakers -eq 1 -and $db.Data.totalSponsors -eq 1 -and @($db.Data.income)[0].sponsorAmount -eq 999 -and @($db.Data.tasks).Count -eq 1)

    Add-Case 'E10-80' 'Read only: no call of this script changed any event row (count and checksum of the fixture events before and after)' 'same snapshot' "$snap0 vs $(Snap)" ($snap0 -eq (Snap))
}
catch
{
    Add-Case 'E10-ERR' 'The script stopped on an error' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false
}
finally
{
    #region Cleanup: rows by this run's own organisations / events
    $left = '?'
    try
    {
        $cleanup = @"
DELETE FROM Event.ChecklistTask WHERE EventId IN ($evSel);
DELETE FROM Event.Donation WHERE EventId IN ($evSel);
DELETE FROM Event.Sponsor WHERE EventId IN ($evSel);
DELETE FROM Event.Speaker WHERE EventId IN ($evSel);
DELETE FROM Event.EventSetting WHERE EventId IN ($evSel);
DELETE FROM Event.EventDetail WHERE EventId IN ($evSel);
DELETE FROM dbo.Event WHERE OrgId IN ($orgSel);
DELETE FROM Event.SupportData WHERE OrgId IN ($orgSel);
DELETE FROM Event.SupportDataSeed WHERE OrgId IN ($orgSel);
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org P10 $tag %';
SELECT CAST((SELECT COUNT(*) FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org P10 $tag %') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain') + (SELECT COUNT(*) FROM dbo.Event WHERE Name LIKE '$prefix %') + (SELECT COUNT(*) FROM Event.SupportData WHERE Name LIKE N'E2E % $tag') AS varchar(12));
"@
        $left = Get-Scalar $cleanup
    }
    catch { $left = "cleanup failed: $($_.Exception.Message)" }
    Add-Case 'E10-199' 'Cleanup: the test organisations, accounts, events (settings, details) and support data are removed and no row of this run is left' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

foreach ($c in $results) { if ($c.Status -eq 'Pass') { "{0,-8} Pass  {1}" -f $c.Id, $c.Case; if ($ShowActual) { "           actual:   $($c.Actual)" } } else { "{0,-8} {1}  {2}`n           expected: {3}`n           actual:   {4}" -f $c.Id, $c.Status, $c.Case, $c.Expected, $c.Actual } }
$failed = @($results | Where-Object { $_.Status -eq 'Fail' }).Count
"Base URL: $BaseUrl    Tag: $tag    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
