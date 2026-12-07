# Smoke test of EVERY page of the Event staff app (Source/Frontend/event) and of the participant portal pages (the app event-acutis was removed on 2026-12-07; the script still makes the Event API calls its pages made): it makes the load calls
# (list / get / options) each page makes, with the real client query shape, against the Event API running on the legacy database optionccom_ed, directly
# (https://localhost:5085) and through the gateway (http://localhost:5080/event), and writes one JSON line per call to -ResultFile.
# A staff or participant load call is OK when it answers 200 (a body) or 204 (no record); 401, 403, 404, 500 or a transport error is a FAILURE to analyse.
# Usage:  powershell -File smoke-all-pages-ed.ps1 [-BaseUrl https://localhost:5085] [-GatewayUrl http://localhost:5080/event] [-ResultFile path.json]
# Database: ConnectionStrings:ConnString from the environment or the Event API user-secrets (SQL login, Get-EventConnectionString.ps1; no longer in appsettings.Development.json); the password travels only in the SQLCMDPASSWORD environment
# variable of this process. Nothing secret is printed or written. No DDL, no UPDATE: SELECT, INSERT and DELETE of this run's own fictional rows only
# (one organisation "SMOKE Org <tag>", one organiser, two events, a participant); every delete is by the ids of this run. dbo.UserDetails is only INSERTed and DELETEd.
# Transport: curl.exe (Windows PowerShell 5.1 stops connecting to the https dev server after the first 403/500).
param([string]$BaseUrl = 'https://localhost:5085', [string]$GatewayUrl = 'http://localhost:5080/event', [string]$ResultFile = '')

$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..')
if (-not $ResultFile) { $ResultFile = Join-Path $env:TEMP 'smoke-all-pages-ed.results.json' }
$settings = Get-Content (Join-Path $repo 'Source\Backend\src\Services\Event\CatholicConnect.Event.API\appsettings.Development.json') -Raw | ConvertFrom-Json
. (Join-Path $PSScriptRoot 'Get-EventConnectionString.ps1')
$parts = @{}
foreach ($pair in (Get-EventConnectionString $repo).Split(';')) { if ($pair -match '^\s*([^=]+)=(.*)$') { $parts[$Matches[1].Trim().ToLower()] = $Matches[2].Trim() } }
$Server = $parts['server']; $Database = $parts['database']; $SqlUser = $parts['user id']; $env:SQLCMDPASSWORD = $parts['password']

function Invoke-Sql([string]$query)
{
    $output = & sqlcmd -S $Server -U $SqlUser -d $Database -C -I -b -W -h -1 -s '|' -Q "SET NOCOUNT ON; $query"
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $output" }
    return $output
}
function Get-Scalar([string]$query) { $o = Invoke-Sql $query | Select-Object -Last 1; if ($null -eq $o) { return '' }; return "$o".Trim() }

# One HTTP call through curl.exe against $base; a non-string body is converted to JSON
function Invoke-Api([string]$base, [string]$method, [string]$controller, [string]$action, [string]$query, $body, [string]$token)
{
    $uri = "$base/api/v1/$controller/$action"
    if ($query) { $uri = "${uri}?$query" }
    $out = [IO.Path]::GetTempFileName(); $in = $null
    $curlArgs = @('-sk', '--max-time', '120', '-X', $method, '-o', $out, '-w', '%{http_code}')
    if ($token) { $curlArgs += @('-H', "Authorization: Bearer $token") }
    try
    {
        if ($null -ne $body)
        {
            $in = [IO.Path]::GetTempFileName()
            $json = if ($body -is [string]) { $body } else { $body | ConvertTo-Json -Compress -Depth 8 }
            [IO.File]::WriteAllText($in, $json, (New-Object Text.UTF8Encoding($false)))
            $curlArgs += @('-H', 'Content-Type: application/json', '--data-binary', "@$in")
        }
        $curlArgs += $uri
        $code = & curl.exe @curlArgs
        if ($LASTEXITCODE -ne 0) { return [pscustomobject]@{ Status = 0; Raw = ''; Body = $null; Message = "curl exit $LASTEXITCODE"; Data = $null } }
        $status = [int]$code
        $raw = [IO.File]::ReadAllText($out)
    }
    finally { Remove-Item $out -ErrorAction SilentlyContinue; if ($in) { Remove-Item $in -ErrorAction SilentlyContinue } }
    $parsed = $null
    if ($raw -and $raw.TrimStart().StartsWith('{')) { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = $status; Raw = $raw; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }) }
}
function New-Password { return "Smk!$(-join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) }))$(Get-Random -Minimum 100 -Maximum 999)Aa" }
function Find-RoutePaths($node, $acc)
{
    if ($null -eq $node) { return }
    if ($node -is [System.Management.Automation.PSCustomObject])
    {
        if ($node.PSObject.Properties['routePath'] -and $node.routePath) { [void]$acc.Add("$($node.routePath)") }
        foreach ($p in $node.PSObject.Properties) { Find-RoutePaths $p.Value $acc }
    }
    elseif ($node -is [System.Collections.IEnumerable] -and $node -isnot [string]) { foreach ($i in $node) { Find-RoutePaths $i $acc } }
}

$results = New-Object System.Collections.Generic.List[object]
# One page load call, made directly and through the gateway; token '' = anonymous
function Call([string]$app, [string]$page, [string]$route, [string]$ctrl, [string]$action, [string]$query, [string]$token, [string]$note = '')
{
    foreach ($via in 'direct', 'gateway')
    {
        $base = if ($via -eq 'direct') { $BaseUrl } else { $GatewayUrl }
        $r = Invoke-Api $base 'GET' $ctrl $action $query $null $token
        $sc = ''; $hasData = $false
        if ($r.Body) { $sc = "$($r.Body.statusCode)"; $hasData = ($null -ne $r.Body.resultData) }
        $ok = ($r.Status -eq 200 -or $r.Status -eq 204)
        $results.Add([pscustomobject]@{ App = $app; Page = $page; Route = $route; Call = "$ctrl/$action"; Query = $query; Via = $via; Http = $r.Status; StatusCode = $sc; Message = $(if ($r.Message) { "$($r.Message)" } elseif (-not $r.Body -and $r.Raw -and $r.Status -ge 400) { $r.Raw.Substring(0, [Math]::Min(120, $r.Raw.Length)) } else { '' }); HasData = $hasData; Ok = $ok; Time = (Get-Date).ToString('HH:mm:ss'); Note = $note })
    }
}

$tag = "$(Get-Random -Minimum 100000 -Maximum 999999)"
$prefix = "SMOKE$tag"
$domain = '@smoke.catholicconnect.local'
$passAdmin = New-Password; $passPart = New-Password
$mailAdmin = "$tag.admin$domain"; $mailPart = "$tag.part$domain"; $mailGuest = "$tag.guest$domain"
$utcNow = (Get-Date).ToUniversalTime()
$d1 = $utcNow.AddDays(1).ToString('yyyy-MM-dd'); $d2 = $utcNow.AddDays(2).ToString('yyyy-MM-dd'); $d3 = $utcNow.AddDays(3).ToString('yyyy-MM-dd'); $lastWeek = $utcNow.AddDays(-7).ToString('yyyy-MM-dd')
$orgA = 0; $adminId = 0; $partId = 0; $evA = 0; $evO = 0
$runStart = Get-Date
$setupLog = New-Object System.Collections.Generic.List[string]

try
{
    # Setup (SQL INSERT, as the phase 2-6 ED scripts do): organisation with a current licence, organiser (EMSRoleId 2), lookup rows, two events (A in person, O online), speaker, sponsor
    $setup = @"
DECLARE @pm varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pm OUTPUT;
INSERT INTO dbo.Organizations (OrganizationName, IsEMSAccess, IsDMSAccess, DMSStartDate, DMSEndDate) VALUES ('SMOKE Org $tag', 1, 0, DATEADD(day, -1, CAST(GETDATE() AS date)), DATEADD(day, 30, CAST(GETDATE() AS date)));
DECLARE @A int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, CreatedDate, CreatedBy, IsEMSAccess, EMSRoleId, IsDeleted) VALUES (@A, 0, 'Smoke', 'Organiser', '$mailAdmin', @pm, GETDATE(), 0, 1, 2, 0);
INSERT INTO Event.SupportData (OrgId, NodeId, Name, CreatedAt, SystemKey) VALUES (@A, 1, N'SMOKE Location $tag', SYSUTCDATETIME(), NULL), (@A, 2, N'SMOKE Category $tag', SYSUTCDATETIME(), NULL), (@A, 4, N'SMOKE Planned $tag', SYSUTCDATETIME(), NULL), (@A, 4, N'SMOKE Completed $tag', SYSUTCDATETIME(), 1);
DECLARE @MA int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$mailAdmin');
DECLARE @LA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 1), @CA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 2), @PA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 4 AND SystemKey IS NULL);
DECLARE @D3 datetime2(0) = CONVERT(datetime2(0), '$d3 10:00:00', 120);
INSERT INTO dbo.Event (OrgId, Name, Description, ModeOfEvent, StartsAtUtc, EndsAtUtc, TimeZoneId, LocationId, CategoryId, EventTypeId, StatusId, CoordinatorUserId, CreatedBy, IsDeleted) VALUES
 (@A, '$prefix A', 'A smoke event.', 0, @D3, DATEADD(hour, 2, @D3), 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@A, '$prefix O', 'A smoke online event.', 1, @D3, DATEADD(hour, 2, @D3), 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0);
INSERT INTO Event.EventDetail (EventId, NumberOfParticipants, Tags, IsVolunteerRequired, MaxVolunteers, Greeting1, Greeting2, CreatedBy) SELECT Id, 500, N'smoke', 1, 5, N'Welcome', N'Thanks', CoordinatorUserId FROM dbo.Event WHERE OrgId = @A;
INSERT INTO Event.EventSetting (EventId) SELECT Id FROM dbo.Event WHERE OrgId = @A;
DECLARE @EA int = (SELECT Id FROM dbo.Event WHERE OrgId = @A AND Name = '$prefix A'), @EO int = (SELECT Id FROM dbo.Event WHERE OrgId = @A AND Name = '$prefix O');
INSERT INTO Event.RegistrationSetting (EventId, IsRegistrationEnabled, StartDate, EndDate, MaxRegistrations, CreatedBy) VALUES (@EA, 1, '$lastWeek', '$d3', 0, @MA);
INSERT INTO Event.Speaker (EventId, FirstName, LastName, Email, JobTitle, Organization, Profile, IsDeleted, CreatedBy) VALUES (@EA, N'Sam', N'Speaker $tag', N'speaker.$tag@smoke.local', N'Teacher', N'Smoke School', N'A profile.', 0, @MA);
INSERT INTO Event.Sponsor (EventId, Name, SponsorshipType, DonationType, Amount, IsDeleted, CreatedBy) VALUES (@EA, N'Sponsor $tag', 1, 1, 1234.50, 0, @MA);
SELECT CAST(@A AS varchar(12)) + '|' + CAST(@MA AS varchar(12)) + '|' + CAST(@EA AS varchar(12)) + '|' + CAST(@EO AS varchar(12)) + '|' + CAST((SELECT Id FROM Event.Speaker WHERE EventId = @EA) AS varchar(12)) + '|' + CAST((SELECT Id FROM Event.Sponsor WHERE EventId = @EA) AS varchar(12)) + '|' + CAST((SELECT MIN(Id) FROM Event.SupportData WHERE OrgId = @A AND NodeId = 1) AS varchar(12));
"@
    $ids = (Invoke-Sql $setup | Select-Object -Last 1).Split('|')
    $orgA = [int]$ids[0]; $adminId = [int]$ids[1]; $evA = [int]$ids[2]; $evO = [int]$ids[3]; $speakerId = [int]$ids[4]; $sponsorId = [int]$ids[5]; $locationId = [int]$ids[6]
    $setupLog.Add("org=$orgA organiser=$adminId events=$evA,$evO speaker=$speakerId sponsor=$sponsorId")

    $si = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' '' @{ email = $mailAdmin; password = $passAdmin } ''
    $tok = $si.Data.token
    $menu = New-Object System.Collections.ArrayList
    Find-RoutePaths $si.Data $menu
    $setupLog.Add("staff sign-in http=$($si.Status) token=$([bool]$tok) menu paths in the sign-in answer=$($menu.Count): $((@($menu | Sort-Object -Unique)) -join ' ')")
    $siGw = Invoke-Api $GatewayUrl 'POST' 'Authentication' 'SignIn' '' @{ email = $mailAdmin; password = $passAdmin } ''
    $setupLog.Add("staff sign-in through the gateway http=$($siGw.Status) token=$([bool]$siGw.Data.token)")
    if (-not $tok) { throw "staff sign-in failed: http=$($si.Status) $($si.Message)" }

    # tickets and a discount through the API (the staff pages need rows)
    $types = @{}; foreach ($t in @((Invoke-Api $BaseUrl 'GET' 'Ticket' 'GetTicketTypes' '' $null $tok).Data)) { $types[$t.name] = [int]$t.id }
    $ticketBody = { param($typeId, $paid, $price) @{ ticketTypeId = $typeId; isPaid = $paid; price = $price; quantity = 50; description = 'A smoke ticket.'; salesStartDate = $lastWeek; salesStartTime = '09:00'; salesEndDate = $d2; salesEndTime = '09:00'; minPerOrder = 1; maxPerOrder = 5 } }
    $rt1 = Invoke-Api $BaseUrl 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (& $ticketBody $types['General Admission'] $true 25) $tok
    $rt2 = Invoke-Api $BaseUrl 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (& $ticketBody $types['Student'] $false $null) $tok
    $tkPaid = [int]$rt1.Data; $tkFree = [int]$rt2.Data
    $setupLog.Add("tickets: paid=$tkPaid (http $($rt1.Status)) free=$tkFree (http $($rt2.Status))")
    $rd = Invoke-Api $BaseUrl 'POST' 'Discount' 'SaveDiscount' "eventId=$evA" @{ ticketId = $tkPaid; code = "SMK$tag"; offerType = 3; value = 10; appliesTo = 1; ticketNumbers = $null; validFrom = $null; validTo = $null; usageLimit = $null } $tok
    $discId = [int]$rd.Data
    $setupLog.Add("discount id=$discId (http $($rd.Status))")

    # participant through the API: sign-up, one free booking (creates an attendee and an order)
    $su = Invoke-Api $BaseUrl 'POST' 'ParticipantAccount' 'SignUp' '' @{ email = $mailPart; password = $passPart; confirmPassword = $passPart; firstName = 'Smoke'; lastName = 'Participant'; phone = '5551234567'; addressLine1 = '1 Test Street'; city = 'Testville'; zipCode = '12345' } ''
    $sin = Invoke-Api $BaseUrl 'POST' 'ParticipantAccount' 'SignIn' '' @{ email = $mailPart; password = $passPart } ''   # sign-up answers no token since the security review M3
    $ptok = $sin.Data.token; $partId = [int]$sin.Data.participant.id
    $setupLog.Add("participant sign-up http=$($su.Status) id=$partId token=$([bool]$ptok)")
    $psi = Invoke-Api $GatewayUrl 'POST' 'ParticipantAccount' 'SignIn' '' @{ email = $mailPart; password = $passPart } ''
    $setupLog.Add("participant sign-in through the gateway http=$($psi.Status) token=$([bool]$psi.Data.token)")
    $bk = Invoke-Api $BaseUrl 'POST' 'ParticipantBooking' 'SaveBooking' "eventId=$evA" @{ items = @(@{ ticketId = $tkFree; quantity = 1 }); attendees = @(@{ ticketId = $tkFree; firstName = 'Smoke'; lastName = 'Guest'; email = $mailGuest; answers = @() }) } $ptok
    $bookingId = 0; if ($bk.Data) { if ($bk.Data.PSObject.Properties['id']) { $bookingId = [int]$bk.Data.id } elseif ($bk.Data.PSObject.Properties['bookingId']) { $bookingId = [int]$bk.Data.bookingId } }
    $setupLog.Add("booking http=$($bk.Status) id=$bookingId $($bk.Message)")
    if ($bookingId -eq 0) { $bookingId = [int](Get-Scalar "SELECT ISNULL(MAX(Id), 0) FROM Event.Booking WHERE EventId = $evA AND ParticipantId = $partId") }

    # fixtures of the modules whose procedures were missing earlier: one task, budget (with an expense), contact, live stream through the API (the id 1 probes stay as the "no record" check)
    $catId = [int](Get-Scalar "SELECT MIN(Id) FROM Event.SupportData WHERE OrgId = $orgA AND NodeId = 2")
    $taskCat = [int]@((Invoke-Api $BaseUrl 'GET' 'SupportData' 'GetSupportData' 'nodeId=7&pageNumber=1&pageSize=10' $null $tok).Data.items)[0].id
    $fx = @{ task = 1; budget = 1; contact = 1; stream = 1 }
    $rf = Invoke-Api $BaseUrl 'POST' 'Checklist' 'SaveTask' "eventId=$evA" @{ title = 'Smoke task'; dueDate = $d2; categoryId = $(if ($taskCat -gt 0) { $taskCat } else { $null }); assignedUserId = $null; isCompleted = $false } $tok
    if ($rf.Status -eq 201 -or $rf.Status -eq 200) { $fx.task = [int]$rf.Data }; $setupLog.Add("fixture task http=$($rf.Status) id=$($rf.Data) $($rf.Message)")
    $rf = Invoke-Api $BaseUrl 'POST' 'Budget' 'SaveBudget' "eventId=$evA" @{ name = 'Smoke budget'; categoryId = $catId; estimatedAmount = 100; fundAllotted = 50; notes = $null } $tok
    if ($rf.Status -eq 201 -or $rf.Status -eq 200) { $fx.budget = [int]$rf.Data }; $setupLog.Add("fixture budget http=$($rf.Status) id=$($rf.Data) $($rf.Message)")
    $rf = Invoke-Api $BaseUrl 'POST' 'Contact' 'SaveContact' '' @{ firstName = 'Smoke'; lastName = 'Contact'; categoryId = $catId; company = 'Smoke Co'; jobTitle = 'Tester'; email = "$tag.contact$domain"; phone = '5551234567'; notes = $null } $tok
    if ($rf.Status -eq 201 -or $rf.Status -eq 200) { $fx.contact = [int]$rf.Data }; $setupLog.Add("fixture contact http=$($rf.Status) id=$($rf.Data) $($rf.Message)")
    $rf = Invoke-Api $BaseUrl 'POST' 'LiveStream' 'SaveLiveStream' "eventId=$evO" @{ title = 'Smoke stream'; description = $null; joinUrl = 'https://example.com/smoke'; meetingId = $null; passcode = $null; startDate = $d3; startTime = '10:00'; endDate = $d3; endTime = '11:00' } $tok
    if ($rf.Status -eq 201 -or $rf.Status -eq 200) { $fx.stream = [int]$rf.Data }; $setupLog.Add("fixture live stream http=$($rf.Status) id=$($rf.Data) $($rf.Message)")
    $pg = 'pageNumber=1&pageSize=10'
    $attId = 0; $r = Invoke-Api $BaseUrl 'GET' 'Attendee' 'GetAttendees' "eventId=$evA&$pg" $null $tok
    if ($r.Data -and $r.Data.items) { $attId = [int]@($r.Data.items)[0].id } elseif ($r.Data -and $r.Data.rows) { $attId = [int]@($r.Data.rows)[0].id }
    if ($attId -eq 0) { $attId = [int](Get-Scalar "SELECT ISNULL(MIN(Id), 0) FROM Event.Attendee WHERE EventId = $evA") }
    $tplId = 0; $r = Invoke-Api $BaseUrl 'GET' 'Badge' 'GetBadgeTemplates' "eventId=$evA" $null $tok
    if ($r.Data) { foreach ($p in $r.Data.PSObject.Properties) { if ($p.Value -is [System.Array] -and $p.Value.Count -gt 0 -and $p.Value[0].id) { $tplId = [int]$p.Value[0].id; break } } }
    $setupLog.Add("attendee id=$attId badge template id=$tplId booking id=$bookingId")

    #region STAFF APP
    $A = 'Staff'
    Call $A 'Dashboard' '/' 'Event' 'GetEventOptions' '' $tok 'The dashboard page makes no API call (static page); this is the options call the layout-free pages share'
    Call $A 'Events Calendar' '/events-calendar' 'Event' 'GetEvents' "tab=0&$pg" $tok 'Coming Soon page: no API call of its own (shown for the menu entry)'
    foreach ($tab in 0, 1, 2, 3) { Call $A 'Events (list)' '/events' 'Event' 'GetEvents' "tab=$tab&$pg" $tok }
    Call $A 'Events (add/edit form)' '/events/new, /events/:id/edit' 'Event' 'GetEventOptions' '' $tok
    Call $A 'Events (add/edit form)' '/events/new, /events/:id/edit' 'Event' 'GetCoordinators' $pg $tok
    Call $A 'Events (view/edit)' '/events/:id' 'Event' 'GetEventById' "id=$evA" $tok
    Call $A 'Events (view/edit)' '/events/:id' 'EventSetting' 'GetEventSetting' "eventId=$evA" $tok
    Call $A 'Event Settings' '/event-settings' 'Event' 'GetEvents' "tab=0&$pg" $tok
    Call $A 'Event Settings' '/event-settings' 'EventSetting' 'GetEventSetting' "eventId=$evA" $tok
    Call $A 'Registration Form' '/registration-form' 'Event' 'GetEvents' "tab=0&$pg" $tok
    Call $A 'Registration Form' '/registration-form' 'Registration' 'GetRegistrationSettings' "eventId=$evA" $tok
    Call $A 'Registration Form' '/registration-form' 'Registration' 'GetRegistrationForm' "eventId=$evA" $tok
    Call $A 'Tickets' '/tickets' 'Event' 'GetEvents' "tab=0&$pg" $tok
    Call $A 'Tickets' '/tickets' 'Ticket' 'GetTickets' "eventId=$evA&$pg" $tok
    Call $A 'Tickets (form)' '/add-ticket, /edit-ticket' 'Ticket' 'GetTicketTypes' '' $tok
    Call $A 'Tickets (form)' '/add-ticket, /edit-ticket' 'Ticket' 'GetTicketById' "eventId=$evA&id=$tkPaid" $tok
    Call $A 'Discounts' '/discounts' 'Event' 'GetEvents' "tab=0&$pg" $tok
    Call $A 'Discounts' '/discounts' 'Discount' 'GetDiscounts' "eventId=$evA&$pg" $tok
    Call $A 'Discounts (form)' '/add-discount, /edit-discount' 'Discount' 'GetDiscountTickets' "eventId=$evA" $tok
    Call $A 'Discounts (form)' '/add-discount, /edit-discount' 'Discount' 'GetDiscountById' "eventId=$evA&id=$discId" $tok
    Call $A 'Discounts (form)' '/add-discount, /edit-discount' 'Discount' 'GetPricePreview' "eventId=$evA&ticketId=$tkPaid&quantity=2" $tok
    Call $A 'Speakers' '/speakers' 'Event' 'GetEvents' "tab=0&$pg" $tok
    Call $A 'Speakers' '/speakers' 'Speaker' 'GetSpeakers' "eventId=$evA&$pg" $tok
    Call $A 'Speakers (form)' '/add-speaker, /edit-speaker' 'Speaker' 'GetSpeakerById' "eventId=$evA&id=$speakerId" $tok
    Call $A 'Speakers (form)' '/add-speaker, /edit-speaker' 'Speaker' 'GetExistingUsers' "eventId=$evA&$pg" $tok
    Call $A 'Sponsors' '/sponsors' 'Event' 'GetEvents' "tab=0&$pg" $tok
    Call $A 'Sponsors' '/sponsors' 'Sponsor' 'GetSponsors' "eventId=$evA&$pg" $tok
    Call $A 'Sponsors (form)' '/add-sponsor, /edit-sponsor' 'Sponsor' 'GetSponsorById' "eventId=$evA&id=$sponsorId" $tok
    Call $A 'Photo Gallery' '/photo-gallery' 'Event' 'GetEvents' "tab=0&$pg" $tok
    Call $A 'Photo Gallery' '/photo-gallery' 'PhotoGallery' 'GetPhotos' "eventId=$evA&$pg" $tok
    Call $A 'Checklist' '/checklist' 'Event' 'GetEvents' "tab=0&$pg" $tok
    Call $A 'Checklist' '/checklist' 'Checklist' 'GetTasks' "eventId=$evA" $tok
    Call $A 'Checklist (form)' '(task dialog)' 'Checklist' 'GetTaskById' "eventId=$evA&id=$($fx.task)" $tok
    Call $A 'Budgets' '/budgets' 'Event' 'GetEvents' "tab=0&$pg" $tok
    Call $A 'Budgets' '/budgets' 'Budget' 'GetBudgets' "eventId=$evA&$pg" $tok
    Call $A 'Budgets (form)' '/add-budget, /edit-budget' 'Budget' 'GetBudgetById' "eventId=$evA&id=$($fx.budget)" $tok
    Call $A 'Budgets (form)' '/add-budget, /edit-budget' 'Budget' 'GetExpenses' "eventId=$evA&budgetId=$($fx.budget)&$pg" $tok
    Call $A 'Donations' '/donations' 'Event' 'GetEvents' "tab=0&$pg" $tok 'Coming Soon page: no API call of its own'
    Call $A 'In-Kind Gifts' '/in-kind-gifts' 'Event' 'GetEvents' "tab=0&$pg" $tok 'Coming Soon page: no API call of its own'
    Call $A 'Contact Directory' '/contact-directory' 'Contact' 'GetContacts' $pg $tok
    Call $A 'Contact Directory' '/contact-directory' 'Contact' 'GetParishUsers' $pg $tok
    Call $A 'Contact Directory (form)' '/add-contact, /edit-contact' 'Contact' 'GetContactById' "id=$($fx.contact)" $tok
    Call $A 'Live Streaming' '/live-streaming' 'Event' 'GetEvents' "tab=0&$pg" $tok
    Call $A 'Live Streaming' '/live-streaming' 'LiveStream' 'GetLiveStreams' "eventId=$evO" $tok
    Call $A 'Live Streaming (form)' '/add-live-stream, /edit-live-stream' 'LiveStream' 'GetLiveStreamById' "eventId=$evO&id=$($fx.stream)" $tok
    foreach ($node in 1..8)
    {
        $names = @{ 1 = 'Locations'; 2 = 'Categories'; 3 = 'Event Types'; 4 = 'Statuses'; 5 = 'Offer Types'; 6 = 'Payment Types'; 7 = 'Task Categories'; 8 = 'Ticket Types' }
        $routes = @{ 1 = '/locations'; 2 = '/categories'; 3 = '/event-types'; 4 = '/statuses'; 5 = '/offer-types'; 6 = '/payment-types'; 7 = '/task-categories'; 8 = '/ticket-types' }
        Call $A $names[$node] $routes[$node] 'SupportData' 'GetSupportData' "nodeId=$node&$pg" $tok
    }
    Call $A 'Locations (form)' '(dialog)' 'SupportData' 'GetSupportDataById' "nodeId=1&id=$locationId" $tok
    Call $A 'Countries' '/countries' 'SupportData' 'GetCountries' $pg $tok
    Call $A 'States' '/states' 'SupportData' 'GetStates' $pg $tok
    Call $A 'Organization Profile' '/organization-profile' 'OrganizationProfile' 'GetOrganizationProfile' '' $tok
    Call $A 'Organization Profile' '/organization-profile' 'OrganizationProfile' 'GetOrganizationProfileOptions' 'countryId=1' $tok
    Call $A 'Event Evaluations' '/event-evaluations' 'Evaluation' 'GetEvaluations' $pg $tok
    Call $A 'Event Evaluations (form)' '/evaluate-event' 'Evaluation' 'GetEvaluationForm' "eventId=$evA" $tok
    Call $A 'Event Evaluations (results)' '/event-evaluation-results' 'Evaluation' 'GetEventEvaluation' "eventId=$evA" $tok
    Call $A 'Attendees' '/attendees' 'Event' 'GetEvents' "tab=0&$pg" $tok
    Call $A 'Attendees' '/attendees' 'Attendee' 'GetAttendees' "eventId=$evA&$pg" $tok
    Call $A 'Attendees (form)' '/add-attendee, /edit-attendee' 'Attendee' 'GetAttendeeById' "eventId=$evA&id=$attId" $tok
    Call $A 'Attendees (import)' '/import-attendees' 'Attendee' 'GetImportTemplate' "eventId=$evA" $tok
    Call $A 'Check-In' '/check-in' 'Event' 'GetEvents' "tab=0&$pg" $tok
    Call $A 'Check-In' '/check-in' 'CheckIn' 'GetCheckIns' "eventId=$evA&$pg" $tok
    Call $A 'Badges' '/badges' 'Event' 'GetEvents' "tab=0&$pg" $tok
    Call $A 'Badges' '/badges' 'Badge' 'GetBadgePeople' "eventId=$evA&role=0&$pg" $tok
    Call $A 'Badges' '/badges' 'Badge' 'GetBadgeTemplates' "eventId=$evA" $tok
    Call $A 'Badges (templates)' '/badge-templates, /add-badge-template' 'Badge' 'GetBadgeTemplates' "eventId=$evA" $tok
    if ($tplId -gt 0) { Call $A 'Badges (preview)' '/badges (dialog)' 'Badge' 'PreviewBadge' "eventId=$evA&templateId=$tplId" $tok }
    Call $A 'Orders' '/orders' 'Event' 'GetEvents' "tab=0&$pg" $tok
    Call $A 'Orders' '/orders' 'Order' 'GetOrders' "eventId=$evA&$pg" $tok
    Call $A 'Marketing (no menu entry)' '/marketing' 'Event' 'GetEvents' "tab=0&$pg" $tok
    Call $A 'Marketing (no menu entry)' '/marketing' 'Invitation' 'GetShareLinks' "eventId=$evA" $tok
    Call $A 'Marketing (no menu entry)' '/marketing' 'Invitation' 'GetInvitations' "eventId=$evA&$pg" $tok
    Call $A 'Send Invitations (no menu entry)' '/send-invitations' 'Invitation' 'GetShareLinks' "eventId=$evA" $tok
    Call $A 'Surveys' '/surveys' 'Event' 'GetEvents' "tab=0&$pg" $tok
    foreach ($scope in 1, 2) { foreach ($aud in 1, 3) { Call $A 'Surveys' '/surveys' 'Survey' 'GetSurveys' "eventScope=$scope&audience=$aud&$pg" $tok } }
    Call $A 'Surveys (form)' '/add-survey, /edit-survey' 'Survey' 'GetSurveyById' 'id=1' $tok 'id 1 is a probe'
    Call $A 'Surveys (results)' '/survey-results' 'Survey' 'GetSurveyResults' "id=1&eventId=$evA" $tok 'id 1 is a probe'
    Call $A 'Surveys (results)' '/survey-results' 'Survey' 'GetSurveyRespondents' "id=1&eventId=$evA&$pg" $tok 'id 1 is a probe'
    Call $A 'Surveys (share dialog)' '/surveys (dialog)' 'Attendee' 'GetAttendees' "eventId=$evA&$pg" $tok
    #endregion

    #region PARTICIPANT PORTAL
    $P = 'Portal'
    Call $P 'Find Events' '/' 'PublicEvent' 'GetEvents' $pg ''
    Call $P 'Event Landing' '/registration?eventId, /sharing?eventId' 'PublicEvent' 'GetEvent' "eventId=$evA" ''
    Call $P 'Event Landing' '/registration?eventId, /sharing?eventId' 'PublicEvent' 'GetTickets' "eventId=$evA" ''
    Call $P 'Event Landing' '/registration?eventId, /sharing?eventId' 'PublicEvent' 'GetPricePreview' "eventId=$evA&ticketId=$tkPaid&quantity=2" ''
    Call $P 'Sign Up' '/sign-up' 'PublicEvent' 'GetCountries' $pg ''
    Call $P 'Sign Up' '/sign-up' 'PublicEvent' 'GetStates' $pg ''
    Call $P 'Sign In' '/sign-in' 'PublicEvent' 'GetEvents' $pg '' 'the sign-in page makes only the POST; this is the public list'
    Call $P 'Checkout' '/checkout' 'PublicEvent' 'GetTickets' "eventId=$evA" $ptok
    Call $P 'Checkout' '/checkout' 'PublicEvent' 'GetRegistrationForm' "eventId=$evA" $ptok
    Call $P 'Checkout' '/checkout' 'PublicEvent' 'GetPricePreview' "eventId=$evA&ticketId=$tkPaid&quantity=1" $ptok
    Call $P 'Checkout' '/checkout' 'ParticipantAccount' 'GetProfile' '' $ptok
    Call $P 'Booking Confirmation' '/booking-confirmation' 'ParticipantBooking' 'GetMyBookingById' "id=$bookingId" $ptok
    Call $P 'My Events' '/my-events' 'ParticipantBooking' 'GetMyBookings' $pg $ptok
    Call $P 'Edit My Details' '/edit-my-details' 'ParticipantBooking' 'GetMyBookingById' "id=$bookingId" $ptok
    Call $P 'Verify Email' '/verify-email' 'ParticipantAccount' 'GetProfile' '' $ptok
    Call $P 'Change Password' '/change-password' 'ParticipantAccount' 'GetProfile' '' $ptok
    Call $P 'Notifications' '/notifications' 'ParticipantNotification' 'GetNotifications' $pg $ptok
    Call $P 'Notifications (header bell)' 'every page when signed in' 'ParticipantNotification' 'GetNotificationSummary' '' $ptok
    Call $P 'My Live Streams' '/my-live-streams' 'ParticipantBooking' 'GetMyLiveStreams' "id=$bookingId" $ptok
    Call $P 'My Surveys' '/my-surveys' 'ParticipantSurvey' 'GetMySurveys' "bookingId=$bookingId" $ptok
    Call $P 'Answer Survey' '/answer-survey' 'ParticipantSurvey' 'GetMySurvey' "bookingId=$bookingId&surveyId=1" $ptok 'surveyId 1 is a probe'
    #endregion
}
finally
{
    # Cleanup: this run's own ids only (organisation, organiser, events, participant); no LIKE on shared names
    $left = '?'; $leftDetail = ''
    try
    {
        $pid2 = if ($partId -gt 0) { "$partId" } else { '0' }
        $oid = if ($orgA -gt 0) { "$orgA" } else { '0' }
        $uid = if ($adminId -gt 0) { "$adminId" } else { '0' }
        $evSel = "SELECT Id FROM dbo.Event WHERE OrgId = $oid"
        $del = New-Object System.Collections.Generic.List[string]
        $del.Add("DELETE x FROM Event.AttendeeAnswer AS x INNER JOIN Event.Attendee AS a ON a.Id = x.AttendeeId WHERE a.EventId IN ($evSel)")
        $del.Add("DELETE FROM Event.Attendee WHERE EventId IN ($evSel)")
        $del.Add("DELETE d FROM Event.BookingDiscount AS d INNER JOIN Event.BookingItem AS i ON i.Id = d.BookingItemId INNER JOIN Event.Booking AS b ON b.Id = i.BookingId WHERE b.EventId IN ($evSel) OR b.ParticipantId = $pid2")
        $del.Add("DELETE i FROM Event.BookingItem AS i INNER JOIN Event.Booking AS b ON b.Id = i.BookingId WHERE b.EventId IN ($evSel) OR b.ParticipantId = $pid2")
        $del.Add("DELETE FROM Event.Booking WHERE EventId IN ($evSel) OR ParticipantId = $pid2")
        $del.Add("DELETE FROM Event.ParticipantNotification WHERE ParticipantId = $pid2 OR EventId IN ($evSel)")
        $del.Add("DELETE FROM Event.ParticipantCode WHERE ParticipantId = $pid2")
        $del.Add("DELETE FROM Event.Participant WHERE Id = $pid2")
        $del.Add("DELETE FROM Event.Speaker WHERE EventId IN ($evSel)")
        $del.Add("DELETE FROM Event.Sponsor WHERE EventId IN ($evSel)")
        $del.Add("DELETE FROM Event.EventPhoto WHERE EventId IN ($evSel)")
        $del.Add("DELETE FROM Event.EventImage WHERE EventId IN ($evSel)")
        $del.Add("DELETE FROM Event.InvitationRecipient WHERE EventId IN ($evSel)")
        $del.Add("DELETE FROM Event.Invitation WHERE EventId IN ($evSel)")
        $del.Add("DELETE FROM Event.RegistrationQuestion WHERE EventId IN ($evSel)")
        $del.Add("DELETE FROM Event.RegistrationForm WHERE EventId IN ($evSel)")
        $del.Add("DELETE FROM Event.RegistrationSetting WHERE EventId IN ($evSel)")
        $del.Add("DELETE r FROM Event.DiscountRange AS r INNER JOIN Event.Discount AS d ON d.Id = r.DiscountId WHERE d.EventId IN ($evSel)")
        $del.Add("DELETE FROM Event.Discount WHERE EventId IN ($evSel)")
        $del.Add("DELETE FROM Event.Ticket WHERE EventId IN ($evSel)")
        $del.Add("DELETE FROM Event.EventSetting WHERE EventId IN ($evSel)")
        $del.Add("DELETE FROM Event.EventDetail WHERE EventId IN ($evSel)")
        $del.Add("DELETE FROM Event.Expense WHERE EventId IN ($evSel)")
        $del.Add("DELETE FROM Event.Budget WHERE EventId IN ($evSel)")
        $del.Add("DELETE FROM Event.ChecklistTask WHERE EventId IN ($evSel)")
        $del.Add("DELETE FROM Event.LiveStream WHERE EventId IN ($evSel)")
        $del.Add("DELETE FROM Event.ContactUserFavourite WHERE OrgId = $oid")
        $del.Add("DELETE FROM Event.Contact WHERE OrgId = $oid")
        $del.Add("DELETE FROM Event.OrganizationProfile WHERE OrgId = $oid")
        $del.Add("DELETE FROM dbo.Event WHERE OrgId = $oid")
        $del.Add("DELETE FROM Event.SupportData WHERE OrgId = $oid")
        $del.Add("DELETE FROM Event.SupportDataSeed WHERE OrgId = $oid")
        $del.Add("DELETE FROM dbo.UserDetails WHERE UserId = $uid")
        $del.Add("DELETE FROM dbo.Organizations WHERE OrganizationId = $oid")
        if ($orgA -gt 0 -or $partId -gt 0) { foreach ($d in $del) { try { Invoke-Sql $d | Out-Null } catch { $setupLog.Add("cleanup step failed: $($d.Substring(0, [Math]::Min(80, $d.Length))) -> $($_.Exception.Message)") } } }
        # Verification (SELECT only): every table of the Event schema that has OrgId / EventId / ParticipantId, counted by this run's ids; plus dbo.Event, UserDetails, Organizations
        $verify = @"
DECLARE @sql nvarchar(max) = N'', @o int = $oid, @p int = $pid2, @u int = $uid;
SELECT @sql += N' UNION ALL SELECT N''' + s.name + N'.' + t.name + N''', COUNT(*) FROM ' + QUOTENAME(s.name) + N'.' + QUOTENAME(t.name) + N' WHERE '
  + CASE WHEN EXISTS (SELECT 1 FROM sys.columns c WHERE c.object_id = t.object_id AND c.name = 'OrgId') THEN N'OrgId = @o'
         WHEN EXISTS (SELECT 1 FROM sys.columns c WHERE c.object_id = t.object_id AND c.name = 'ParticipantId') THEN N'ParticipantId = @p'
         ELSE N'1 = 0' END
FROM sys.tables t INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
WHERE s.name = 'Event' AND EXISTS (SELECT 1 FROM sys.columns c WHERE c.object_id = t.object_id AND c.name IN ('OrgId', 'ParticipantId'));
SET @sql = N'SELECT N''x'' AS n, 0 AS c WHERE 1 = 0' + @sql + N' UNION ALL SELECT N''dbo.Event'', COUNT(*) FROM dbo.Event WHERE OrgId = @o UNION ALL SELECT N''dbo.UserDetails'', COUNT(*) FROM dbo.UserDetails WHERE UserId = @u UNION ALL SELECT N''dbo.Organizations'', COUNT(*) FROM dbo.Organizations WHERE OrganizationId = @o UNION ALL SELECT N''Event.Participant'', COUNT(*) FROM Event.Participant WHERE Id = @p';
EXEC sp_executesql @sql, N'@o int, @p int, @u int', @o, @p, @u;
"@
        $rows = @(Invoke-Sql $verify | Where-Object { $_ -match '\|' })
        $nonZero = @($rows | Where-Object { ($_.Split('|')[1]).Trim() -ne '0' })
        $left = ($rows | ForEach-Object { [int]($_.Split('|')[1]) } | Measure-Object -Sum).Sum
        $evLeft = [int](Get-Scalar "SELECT COUNT(*) FROM Event.Ticket WHERE EventId IN ($($evA), $($evO)) OR 0=1") + [int](Get-Scalar "SELECT COUNT(*) FROM Event.Booking WHERE EventId IN ($($evA), $($evO))")
        $left = [int]$left + $evLeft
        $leftDetail = "$($rows.Count) tables checked; non-zero: $($nonZero -join ', ')"
    }
    catch { $left = "cleanup failed: $($_.Exception.Message)" }
    $env:SQLCMDPASSWORD = $null
    $setupLog.Add("CLEANUP rows left: $left ($leftDetail)")
}

$results | ConvertTo-Json -Depth 4 | Set-Content -Path $ResultFile -Encoding utf8
$setupLog | ForEach-Object { "SETUP  $_" }
$fail = @($results | Where-Object { -not $_.Ok })
foreach ($r in $results) { "{0,-6} {1,-8} {2,-34} {3,-42} {4,-24} http={5} sc={6} data={7} {8}" -f $(if ($r.Ok) { 'OK' } else { 'FAIL' }), $r.App, $r.Page, $r.Call, $r.Via, $r.Http, $r.StatusCode, $r.HasData, $r.Message }
"Calls: $($results.Count)   Failed: $($fail.Count)   Started: $($runStart.ToString('HH:mm:ss'))   Finished: $((Get-Date).ToString('HH:mm:ss'))   Tag: $tag   Results: $ResultFile"
if ($fail.Count -gt 0) { exit 1 }



