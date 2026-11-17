# End-to-end checks of Event phase 4 (ticketing and registration setup: tickets, discounts and the price preview, registration settings, registration form,
# share links and invitations) against a running Event API and the database it uses. Usage (the API must be running; direct: http://localhost:5085, through the
# gateway: http://localhost:5080/event):
#   powershell -File e2e-phase4.ps1 [-BaseUrl http://localhost:5085] [-PortalUrl http://localhost:5185/]
# -PortalUrl is the EventPortal:PublicBaseUrl the running API uses (the Development value by default); the share links are checked against it.
# Database access: when E2E_SQL_SERVER and E2E_SQL_DATABASE are set the script uses them with Windows authentication (a local database); otherwise the
# connection string is read from the user-secrets of the Event API project. Nothing secret is printed or written. The script creates two fictional parishes,
# fictional accounts (e-mail ending @e2e.catholicconnect.local, random passwords generated here) and events created through the API, and removes everything it
# created in the finally block. Mail sending must be off (SMTPMailConfig:SendMailFlag = 0): every invitation is expected Not Sent.
param([string]$BaseUrl = 'http://localhost:5085', [string]$PortalUrl = 'http://localhost:5185/')

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$project = Join-Path $repo 'Source\Backend\src\Services\Event\CatholicConnect.Event.API'

#region Database access
$integrated = [bool]($env:E2E_SQL_SERVER -and $env:E2E_SQL_DATABASE)
if ($integrated)
{
    $server = $env:E2E_SQL_SERVER; $database = $env:E2E_SQL_DATABASE
}
else
{
    $line = (dotnet user-secrets list --project $project) | Where-Object { $_ -like 'ConnectionStrings:ConnString*' } | Select-Object -First 1
    if (-not $line) { throw 'ConnectionStrings:ConnString is not in the user-secrets of the Event API project and E2E_SQL_SERVER / E2E_SQL_DATABASE are not set.' }
    $parts = @{}
    foreach ($pair in $line.Substring($line.IndexOf('=') + 1).Trim().Split(';')) { if ($pair -match '^\s*([^=]+)=(.*)$') { $parts[$Matches[1].Trim().ToLower()] = $Matches[2].Trim() } }
    $server = $parts['server']; if (-not $server) { $server = $parts['data source'] }
    $database = $parts['database']; if (-not $database) { $database = $parts['initial catalog'] }
    $user = $parts['user id']; if (-not $user) { $user = $parts['uid'] }
    $env:SQLCMDPASSWORD = $parts['password']; if (-not $env:SQLCMDPASSWORD) { $env:SQLCMDPASSWORD = $parts['pwd'] }
}

function Invoke-Sql([string]$query)
{
    if ($integrated) { $output = & sqlcmd -S $server -E -d $database -C -I -b -W -h -1 -s '|' -Q "SET NOCOUNT ON; $query" }
    else { $output = & sqlcmd -S $server -U $user -d $database -C -I -b -W -h -1 -s '|' -Q "SET NOCOUNT ON; $query" }
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $output" }
    return $output
}

function Get-Scalar([string]$query)
{
    return (Invoke-Sql $query | Select-Object -Last 1).Trim()
}
#endregion

#region Helpers
$results = New-Object System.Collections.Generic.List[object]
function Add-Case([string]$id, [string]$case, [string]$expected, [string]$actual, [bool]$pass)
{
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Expected = $expected; Actual = $actual; Status = $(if ($pass) { 'Pass' } else { 'Fail' }) })
}

$http = New-Object System.Net.Http.HttpClient
$http.Timeout = [TimeSpan]::FromSeconds(120)

# One HTTP call with a JSON body; returns Status, Raw text, parsed Body, Message, Data
function Invoke-Api([string]$method, [string]$controller, [string]$action, [string]$query, $body, [string]$token)
{
    $uri = "$BaseUrl/api/v1/$controller/$action"
    if ($query) { $uri = "${uri}?$query" }
    $request = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::new($method), $uri)
    if ($token) { $request.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
    if ($null -ne $body)
    {
        $json = if ($body -is [string]) { $body } else { $body | ConvertTo-Json -Compress -Depth 8 }
        $request.Content = New-Object System.Net.Http.StringContent($json, [Text.Encoding]::UTF8, 'application/json')
    }
    $response = $http.SendAsync($request).GetAwaiter().GetResult()
    $raw = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $parsed = $null
    if ($raw) { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = [int]$response.StatusCode; Raw = $raw; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }) }
}

function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}

function Event-Body($name, $locationId, $categoryId, $statusId, $coordinatorId, $startDate, $endDate)
{
    return @{ name = $name; description = 'An e2e event.'; modeOfEvent = 0; numberOfParticipants = 25; tags = 'e2e'; startDate = $startDate; startTime = '10:00'; endDate = $endDate; endTime = '12:00'
              timeZoneId = 'UTC'; isFundRaising = $false; targetAmount = $null; isVolunteerRequired = $false; maxVolunteers = 0; isGlobalShare = $false
              locationId = $locationId; categoryId = $categoryId; eventTypeId = $null; statusId = $statusId; coordinatorUserId = $coordinatorId }
}

function Ticket-Body([int]$typeId, [bool]$paid, $price, [int]$quantity, [int]$min = 1, [int]$max = 5, [string]$endDate = $d2, [string]$endTime = '09:00')
{
    return @{ ticketTypeId = $typeId; isPaid = $paid; price = $price; quantity = $quantity; description = 'An e2e ticket.'; salesStartDate = $d1; salesStartTime = '09:00'; salesEndDate = $endDate; salesEndTime = $endTime; minPerOrder = $min; maxPerOrder = $max }
}

function Percent-Body([int]$ticketId, [string]$code, $value, [int]$appliesTo = 1, $numbers = $null) { return @{ ticketId = $ticketId; code = $code; offerType = 3; value = $value; appliesTo = $appliesTo; ticketNumbers = $numbers; validFrom = $null; validTo = $null; usageLimit = $null } }
function Amount-Body([int]$ticketId, [string]$code, $value, [int]$appliesTo = 1, $numbers = $null) { return @{ ticketId = $ticketId; code = $code; offerType = 2; value = $value; appliesTo = $appliesTo; ticketNumbers = $numbers; validFrom = $null; validTo = $null; usageLimit = $null } }
function Settings-Body([bool]$registration, [bool]$discounts) { return @{ checklistEnabled = $true; budgetEnabled = $true; donationEnabled = $true; inKindGiftsEnabled = $true; registrationFormEnabled = $registration; discountsEnabled = $discounts; sponsorsEnabled = $true; speakersEnabled = $true; photoGalleryEnabled = $true } }
function Statuses($list) { return ($list | ForEach-Object { "$($_[0])=$($_[1].Status)" }) }
function All-Are($list, [string]$status) { return (@((Statuses $list) | Where-Object { $_ -notlike "*=$status" }).Count -eq 0) }
#endregion

$tag = "e2e$(Get-Random -Minimum 100000 -Maximum 999999)"
$prefix = "E2E$tag"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passStaff = New-Password
$mail = @{ admin = "$tag.admin$domain"; staff = "$tag.staff$domain"; admin2 = "$tag.adminb$domain" }
$utcNow = (Get-Date).ToUniversalTime()
$d0 = $utcNow.ToString('yyyy-MM-dd'); $d1 = $utcNow.AddDays(1).ToString('yyyy-MM-dd'); $d2 = $utcNow.AddDays(2).ToString('yyyy-MM-dd'); $d3 = $utcNow.AddDays(3).ToString('yyyy-MM-dd'); $d4 = $utcNow.AddDays(4).ToString('yyyy-MM-dd')
$yesterday = $utcNow.AddDays(-1).ToString('yyyy-MM-dd'); $lastWeek = $utcNow.AddDays(-7).ToString('yyyy-MM-dd')
$portal = $PortalUrl.TrimEnd('/')

try
{
    #region Setup: two parishes, an administrator in each, a staff user (role 7: Tickets Read Only, Discounts Deny, Registration Form Read Only, Events Read Only)
    $setup = @"
DECLARE @DioceseId int = (SELECT TOP (1) Id FROM dbo.Diocese WHERE IsDeleted = 0 ORDER BY Id);
IF @DioceseId IS NULL
BEGIN
    INSERT INTO dbo.Diocese (Name) VALUES (N'E2E Diocese $tag');
    SET @DioceseId = CAST(SCOPE_IDENTITY() AS int);
END
DECLARE @pa varbinary(512), @ps varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pa OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passStaff', @PasswordEncrypted = @ps OUTPUT;
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag', N'E2E Parish $tag', N'Saint Test', '2000-01-01', '2000-01-01', N'1 Test Street', N'Testville', N'00000', 1, N'0000000000', N'$tag.parish$domain');
DECLARE @ParishId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'${tag}b', N'E2E Parish B $tag', N'Saint Test', '2000-01-01', '2000-01-01', N'1 Test Street', N'Testville', N'00000', 1, N'0000000000', N'$tag.parishb$domain');
DECLARE @Parish2Id int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasEventPortalAccess) VALUES
 (@DioceseId, @ParishId,  N'$($mail.admin)',  @pa, N'E2E', N'Admin',  1, 1, 0, 0, 0),
 (@DioceseId, @ParishId,  N'$($mail.staff)',  @ps, N'E2E', N'Staff',  7, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)', @pa, N'E2E', N'AdminB', 1, 1, 0, 0, 0);
UPDATE dbo.Parish SET AdminUserId = (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.admin)') WHERE Id = @ParishId;
UPDATE dbo.Parish SET AdminUserId = (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.admin2)') WHERE Id = @Parish2Id;
INSERT INTO Event.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, 7, 3, 2), (@ParishId, 7, 5, 2), (@ParishId, 7, 6, 2), (@ParishId, 7, 7, 0);
SELECT CAST(@ParishId AS varchar(12)) + '|' + CAST(@Parish2Id AS varchar(12));
"@
    $ids = (Invoke-Sql $setup | Select-Object -Last 1).Split('|')
    $parishId = [int]$ids[0]; $parish2Id = [int]$ids[1]

    $adminToken = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin; password = $passAdmin } '').Data.token
    $staffToken = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.staff; password = $passStaff } '').Data.token
    $admin2Token = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin2; password = $passAdmin } '').Data.token
    $adminId = [int](Get-Scalar "SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.admin)'")
    $admin2Id = [int](Get-Scalar "SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.admin2)'")

    # Events through the API: A (open), B (to be Completed), C (to be deleted with tickets), D (parish 2)
    $o = (Invoke-Api 'GET' 'Event' 'GetEventOptions' '' $null $adminToken).Data
    $locId = [int]$o.locations[0].id; $catId = [int]$o.categories[0].id
    $plannedId = [int](@($o.statuses | Where-Object { $_.name -eq 'Planned' })[0].id); $completedId = [int](@($o.statuses | Where-Object { $_.isCompleted -eq $true })[0].id)
    $evA = [int](Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix A" $locId $catId $plannedId $adminId $d3 $d3) $adminToken).Data
    $evB = [int](Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix B" $locId $catId $plannedId $adminId $d3 $d3) $adminToken).Data
    $evC = [int](Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix C" $locId $catId $plannedId $adminId $d4 $d4) $adminToken).Data
    $o2 = (Invoke-Api 'GET' 'Event' 'GetEventOptions' '' $null $admin2Token).Data
    $evD = [int](Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix D" ([int]$o2.locations[0].id) ([int]$o2.categories[0].id) ([int](@($o2.statuses | Where-Object { $_.name -eq 'Planned' })[0].id)) $admin2Id $d3 $d3) $admin2Token).Data
    Add-Case 'E4-00' 'Setup: three sign-ins and four events through the API' 'three tokens, four event ids' "admin=$([bool]$adminToken) staff=$([bool]$staffToken) admin2=$([bool]$admin2Token) events=$evA,$evB,$evC,$evD" ($adminToken -and $staffToken -and $admin2Token -and $evA -gt 0 -and $evB -gt 0 -and $evC -gt 0 -and $evD -gt 0)
    #endregion

    #region Anonymous: every endpoint refuses a request without a token
    $anon = @(
        @('GET', 'Ticket', 'GetTickets', 'eventId=1'), @('GET', 'Ticket', 'GetTicketById', 'eventId=1&id=1'), @('GET', 'Ticket', 'GetTicketTypes', ''), @('POST', 'Ticket', 'SaveTicket', 'eventId=1'),
        @('PUT', 'Ticket', 'UpdateTicket', 'eventId=1&id=1'), @('DELETE', 'Ticket', 'DeleteTicket', 'eventId=1&id=1'),
        @('GET', 'Discount', 'GetDiscounts', 'eventId=1'), @('GET', 'Discount', 'GetDiscountById', 'eventId=1&id=1'), @('GET', 'Discount', 'GetDiscountTickets', 'eventId=1'),
        @('GET', 'Discount', 'GetPricePreview', 'eventId=1&ticketId=1&quantity=1'), @('POST', 'Discount', 'SaveDiscount', 'eventId=1'), @('PUT', 'Discount', 'UpdateDiscount', 'eventId=1&id=1'),
        @('DELETE', 'Discount', 'DeleteDiscount', 'eventId=1&id=1'),
        @('GET', 'Registration', 'GetRegistrationSettings', 'eventId=1'), @('GET', 'Registration', 'GetRegistrationForm', 'eventId=1'), @('PUT', 'Registration', 'SaveRegistrationSettings', 'eventId=1'),
        @('PUT', 'Registration', 'SaveRegistrationForm', 'eventId=1'), @('DELETE', 'Registration', 'DeleteRegistrationQuestion', 'eventId=1&id=1'),
        @('GET', 'Invitation', 'GetInvitations', 'eventId=1'), @('GET', 'Invitation', 'GetShareLinks', 'eventId=1'), @('POST', 'Invitation', 'SendInvitation', 'eventId=1')
    )
    $anonStatus = @()
    foreach ($a in $anon)
    {
        $body = if ($a[0] -in 'POST', 'PUT') { @{ x = 1 } } else { $null }
        $anonStatus += "$($a[2])=$((Invoke-Api $a[0] $a[1] $a[2] $a[3] $body '').Status)"
    }
    Add-Case 'E4-01' 'All 21 endpoints without a token' 'all 401' ($anonStatus -join ' ') (@($anonStatus | Where-Object { $_ -notlike '*=401' }).Count -eq 0 -and $anonStatus.Count -eq 21)
    #endregion

    #region Tickets
    $r = Invoke-Api 'GET' 'Ticket' 'GetTicketTypes' '' $null $adminToken
    $types = @{}; foreach ($t in @($r.Data)) { $types[$t.name] = [int]$t.id }
    Add-Case 'E4-10' 'Ticket types: the default set of the parish is seeded on the first call' '200; Early Bird, General Admission, Student, VIP' "$($r.Status) $(@($r.Data | ForEach-Object { $_.name }) -join ', ')" ($r.Status -eq 200 -and $types.ContainsKey('General Admission') -and $types.ContainsKey('VIP') -and $types.ContainsKey('Early Bird') -and $types.ContainsKey('Student'))
    $typeGa = $types['General Admission']; $typeVip = $types['VIP']; $typeEb = $types['Early Bird']; $typeStu = $types['Student']
    $type2 = [int](@((Invoke-Api 'GET' 'Ticket' 'GetTicketTypes' '' $null $admin2Token).Data)[0].id)
    $r = Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evA" $null $adminToken
    Add-Case 'E4-11' 'Tickets of a new event: empty page with the event header' "200; $prefix A, not completed, module on, 25 participants, ends $d3 12:00 UTC, total 0" "$($r.Status) $($r.Data.eventName) completed=$($r.Data.isCompleted) module=$($r.Data.isModuleEnabled) participants=$($r.Data.numberOfParticipants) end=$($r.Data.eventEndDate) $($r.Data.eventEndTime) $($r.Data.timeZoneId) total=$($r.Data.totalCount)" ($r.Status -eq 200 -and $r.Data.eventName -eq "$prefix A" -and $r.Data.isCompleted -eq $false -and $r.Data.isModuleEnabled -eq $true -and $r.Data.numberOfParticipants -eq 25 -and $r.Data.eventEndDate -eq $d3 -and $r.Data.eventEndTime -eq '12:00' -and $r.Data.timeZoneId -eq 'UTC' -and $r.Data.totalCount -eq 0)
    $r = Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (Ticket-Body $typeGa $true 25 10 1 10) $adminToken
    $tGa = [int]$r.Data
    $row = Get-Scalar "SELECT CAST(Price AS varchar(20)) + '|' + Barcode + '|' + CAST(CreatedBy AS varchar(12)) + '|' + CONVERT(char(16), SalesEndUtc, 120) FROM Event.Ticket WHERE Id = $tGa"
    $barcodeGa = $row.Split('|')[1]
    Add-Case 'E4-12' 'Add a paid ticket: a server code TK + 10 characters, CreatedBy the signed-in user, the sales end stored UTC' "201 Saved Successfully.; 25.00|TK..........|$adminId|$d2 09:00" "$($r.Status) $($r.Message) $row" ($r.Status -eq 201 -and $r.Message -eq 'Saved Successfully.' -and $row -match "^25\.00\|TK[0-9A-HJKMNP-TV-Z]{10}\|$adminId\|$d2 09:00$")
    $r = Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (Ticket-Body $typeVip $false 99 10 1 4) $adminToken
    $tVip = [int]$r.Data
    $row = Get-Scalar "SELECT CAST(Price AS varchar(20)) + '|' + CAST(IsPaid AS varchar(1)) FROM Event.Ticket WHERE Id = $tVip"
    Add-Case 'E4-13' 'Add a free ticket: a price sent for it is not stored' '201; 0.00|0' "$($r.Status) $row" ($r.Status -eq 201 -and $row -match '^0?\.00\|0$')
    $r = Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (Ticket-Body $typeGa $true 5 1 1 1) $adminToken
    Add-Case 'E4-14' 'A second ticket of the same type (-1)' '409 This Event Already Has A Ticket Of This Ticket Type.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'This Event Already Has A Ticket Of This Ticket Type.')
    $r = Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (Ticket-Body $typeEb $true 10 6) $adminToken
    Add-Case 'E4-15' 'Quantities above the 25 participants: 10 + 10 + 6 (-10)' '422 The Ticket Quantities Cannot Exceed The Number Of Participants Of The Event.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The Ticket Quantities Cannot Exceed The Number Of Participants Of The Event.')
    $r = Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (Ticket-Body $typeEb $true 10 0 2 20) $adminToken
    $tEb = [int]$r.Data
    Add-Case 'E4-16' 'An unlimited ticket (quantity 0) is not counted in the capacity' '201' "$($r.Status)" ($r.Status -eq 201)
    $r = Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (Ticket-Body $type2 $false $null 1 1 1) $adminToken
    Add-Case 'E4-17' 'A ticket type of another parish (-2)' '422 The Selected Ticket Type Is Not Valid.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The Selected Ticket Type Is Not Valid.')
    $late = Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (Ticket-Body $typeStu $true 20 5 1 5 $d3 '12:01') $adminToken
    $pastBody = Ticket-Body $typeStu $true 20 5; $pastBody.salesStartDate = $lastWeek; $pastBody.salesEndDate = $yesterday
    $past = Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" $pastBody $adminToken
    Add-Case 'E4-18' 'Sales ending after the event, or in the past (-5)' '422 and 422 The Sales Period Must End In The Future And No Later Than The End Of The Event.' "$($late.Status) $($past.Status) $($late.Message)" ($late.Status -eq 422 -and $past.Status -eq 422 -and $late.Message -eq 'The Sales Period Must End In The Future And No Later Than The End Of The Event.')
    $badEnd = Ticket-Body $typeStu $true 20 5; $badEnd.salesEndDate = $d1; $badEnd.salesEndTime = '08:00'
    $badDate = Ticket-Body $typeStu $true 20 5; $badDate.salesStartDate = '01/02/2030'
    $bad = @(@('no type', (Ticket-Body 0 $false $null 1 1 1)), @('paid without price', (Ticket-Body $typeStu $true $null 5)), @('quantity 100000', (Ticket-Body $typeStu $false $null 100000 1 1)),
             @('end before start', $badEnd), @('min above max', (Ticket-Body $typeStu $false $null 5 4 3)), @('max above quantity', (Ticket-Body $typeStu $false $null 5 1 6)), @('bad date', $badDate),
             @('per order 101', (Ticket-Body $typeStu $false $null 0 1 101)))
    $badStatus = @($bad | ForEach-Object { "$($_[0])=$((Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" $_[1] $adminToken).Status)" })
    Add-Case 'E4-19' 'Invalid ticket forms' 'all 400' ($badStatus -join ' ') (@($badStatus | Where-Object { $_ -notlike '*=400' }).Count -eq 0)
    $r = Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evD" (Ticket-Body $typeGa $false $null 1 1 1) $adminToken
    Add-Case 'E4-20' 'Add a ticket to an event of another parish' '404 No Record Found.' "$($r.Status) $($r.Message)" ($r.Status -eq 404 -and $r.Message -eq 'No Record Found.')
    $r = Invoke-Api 'GET' 'Ticket' 'GetTicketById' "eventId=$evA&id=$tGa" $null $adminToken
    $names = @($r.Data.PSObject.Properties | ForEach-Object { $_.Name })
    $want = 'id', 'name', 'isPaid', 'price', 'quantity', 'ticketTypeId', 'description', 'salesStartDate', 'salesStartTime', 'salesEndDate', 'salesEndTime', 'minPerOrder', 'maxPerOrder', 'barcode'
    $r2 = Invoke-Api 'GET' 'Ticket' 'GetTicketById' "eventId=$evA&id=$tGa" $null $admin2Token
    Add-Case 'E4-21' 'View a ticket: the fields the frontend reads; another parish 404' "200 $($want -join ', '); 404" "$($r.Status) $($names -join ', ') $($r.Data.salesEndDate) $($r.Data.salesEndTime); $($r2.Status)" ($r.Status -eq 200 -and @($want | Where-Object { $names -notcontains $_ }).Count -eq 0 -and $r.Data.name -eq 'General Admission' -and $r.Data.salesEndDate -eq $d2 -and $r.Data.salesEndTime -eq '09:00' -and $r2.Status -eq 404)
    $r = Invoke-Api 'PUT' 'Ticket' 'UpdateTicket' "eventId=$evA&id=$tGa" (Ticket-Body $typeGa $true 30 10 1 10) $adminToken
    $row = Get-Scalar "SELECT CAST(Price AS varchar(20)) + '|' + Barcode + '|' + CAST(UpdatedBy AS varchar(12)) FROM Event.Ticket WHERE Id = $tGa"
    Add-Case 'E4-22' 'Update a ticket: the code does not change' "200 Updated Successfully.; 30.00|$barcodeGa|$adminId" "$($r.Status) $($r.Message) $row" ($r.Status -eq 200 -and $r.Message -eq 'Updated Successfully.' -and $row -eq "30.00|$barcodeGa|$adminId")
    $u1 = Invoke-Api 'PUT' 'Ticket' 'UpdateTicket' "eventId=$evA&id=$tGa" (Ticket-Body $typeVip $true 30 10 1 10) $adminToken
    $u2 = Invoke-Api 'PUT' 'Ticket' 'UpdateTicket' "eventId=$evA&id=999999" (Ticket-Body $typeGa $true 30 10 1 10) $adminToken
    $u3 = Invoke-Api 'PUT' 'Ticket' 'UpdateTicket' "eventId=$evA&id=$tGa" (Ticket-Body $typeGa $true 1 10 1 10) $admin2Token
    Add-Case 'E4-23' 'Update to a used type (409), an unknown ticket (404), from another parish (404)' '409 404 404' "$($u1.Status) $($u2.Status) $($u3.Status)" ($u1.Status -eq 409 -and $u2.Status -eq 404 -and $u3.Status -eq 404)
    $l1 = Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evA" $null $adminToken
    $l2 = Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evA&sortBy=price&sortDescending=true" $null $adminToken
    $l3 = Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evA&search=Ge" $null $adminToken
    $l4 = Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evA&pageSize=1&pageNumber=2" $null $adminToken
    $o1 = @($l1.Data.items | ForEach-Object { $_.name }) -join ','; $o2s = @($l2.Data.items | ForEach-Object { $_.name }) -join ','
    Add-Case 'E4-24' 'Ticket list: name order, price descending, prefix search, page 2 of size 1' 'Early Bird,General Admission,VIP / General Admission,Early Bird,VIP / General Admission / General Admission, 3 pages' "$o1 / $o2s / $(@($l3.Data.items | ForEach-Object { $_.name }) -join ',') / $($l4.Data.items[0].name), $($l4.Data.totalPages) pages" ($o1 -eq 'Early Bird,General Admission,VIP' -and $o2s -eq 'General Admission,Early Bird,VIP' -and $l3.Data.totalCount -eq 1 -and $l4.Data.items[0].name -eq 'General Admission' -and $l4.Data.totalPages -eq 3)
    $badStatus = @(@('eventId 0', 'eventId=0'), @('page size 101', "eventId=$evA&pageSize=101"), @('sort with symbols', "eventId=$evA&sortBy=name;drop")) | ForEach-Object { "$($_[0])=$((Invoke-Api 'GET' 'Ticket' 'GetTickets' $_[1] $null $adminToken).Status)" }
    $r = Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evA" $null $admin2Token
    Add-Case 'E4-25' 'Invalid list queries (400) and the list of another parish (404)' 'all 400; 404' "$($badStatus -join ' '); $($r.Status)" (@($badStatus | Where-Object { $_ -notlike '*=400' }).Count -eq 0 -and $r.Status -eq 404)
    $r = Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (Ticket-Body $typeStu $true 20 5 1 5) $adminToken
    $tStu = [int]$r.Data
    #endregion

    #region Discounts and the price preview
    $r = Invoke-Api 'GET' 'Discount' 'GetDiscountTickets' "eventId=$evA" $null $adminToken
    $r2 = Invoke-Api 'GET' 'Discount' 'GetDiscountTickets' "eventId=$evA" $null $admin2Token
    Add-Case 'E4-30' 'Tickets of the discount form; another parish gets an empty list' '200 Early Bird,General Admission,Student,VIP; 200 empty' "$($r.Status) $(@($r.Data | ForEach-Object { $_.name }) -join ','); $($r2.Status) $(@($r2.Data).Count)" ($r.Status -eq 200 -and (@($r.Data | ForEach-Object { $_.name }) -join ',') -eq 'Early Bird,General Admission,Student,VIP' -and $r2.Status -eq 200 -and @($r2.Data).Count -eq 0)
    $r = Invoke-Api 'GET' 'Discount' 'GetDiscounts' "eventId=$evA" $null $adminToken
    Add-Case 'E4-31' 'Discounts of the event: empty page with the header' "200; $prefix A; module on; total 0" "$($r.Status) $($r.Data.eventName) $($r.Data.isModuleEnabled) $($r.Data.totalCount)" ($r.Status -eq 200 -and $r.Data.eventName -eq "$prefix A" -and $r.Data.isModuleEnabled -eq $true -and $r.Data.totalCount -eq 0)
    $r = Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evA" (Percent-Body $tGa 'EARLY' 10) $adminToken
    $dEarly = [int]$r.Data
    $row = Get-Scalar "SELECT d.Code + '|' + (SELECT STRING_AGG(CAST(x.FromNumber AS varchar(12)) + '-' + CAST(x.ToNumber AS varchar(12)), ',') FROM Event.DiscountRange AS x WHERE x.DiscountId = d.Id) + '|' + CAST(d.CreatedBy AS varchar(12)) FROM Event.Discount AS d WHERE d.Id = $dEarly"
    Add-Case 'E4-32' 'Add a percentage discount for all the tickets of a ticket' "201 Saved Successfully.; EARLY|1-2147483647|$adminId" "$($r.Status) $($r.Message) $row" ($r.Status -eq 201 -and $r.Message -eq 'Saved Successfully.' -and $row -eq "EARLY|1-2147483647|$adminId")
    $r = Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evA" (Percent-Body $tEb 'early' 10) $adminToken
    Add-Case 'E4-33' 'The same code in another case (-1)' '409 A Discount With This Code Already Exists For This Event.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'A Discount With This Code Already Exists For This Event.')
    $r = Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evA" (Amount-Body $tGa 'TWO' 5 2 '1,2') $adminToken
    Add-Case 'E4-34' 'Ticket numbers that already have a discount (-11)' '409 Some Of These Tickets Already Have Another Discount.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'Some Of These Tickets Already Have Another Discount.')
    $f1 = Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evA" (Percent-Body $tVip 'FREE' 10) $adminToken
    $f2 = Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evA" (Amount-Body $tStu 'BIG' 20) $adminToken
    Add-Case 'E4-35' 'A discount on a free ticket, or a reduction not below the price (-12)' '422 and 422 The Discount Must Be Less Than The Ticket Price.' "$($f1.Status) $($f2.Status) $($f2.Message)" ($f1.Status -eq 422 -and $f2.Status -eq 422 -and $f2.Message -eq 'The Discount Must Be Less Than The Ticket Price.')
    $r = Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evA" (Amount-Body $tStu 'RANGE' 5 3 '4-6') $adminToken
    Add-Case 'E4-36' 'Ticket numbers above the ticket quantity of 5 (-13)' '422 The Ticket Numbers Cannot Exceed The Ticket Quantity.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The Ticket Numbers Cannot Exceed The Ticket Quantity.')
    $r = Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evA" (Percent-Body 999999 'NONE' 10) $adminToken
    Add-Case 'E4-37' 'A ticket that is not of the event (-2)' '422 The Selected Ticket Is Not Valid.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The Selected Ticket Is Not Valid.')
    $r = Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evA" (Amount-Body $tStu 'STU' 5 3 '1-2') $adminToken
    $dStu = [int]$r.Data
    $r2 = Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evA" @{ ticketId = $tEb; code = 'B2G1'; offerType = 1; buyQuantity = 2; getQuantity = 1; value = 99; appliesTo = 1; ticketNumbers = '1' } $adminToken
    $dB2g1 = [int]$r2.Data
    $row = Get-Scalar "SELECT ISNULL(CAST(Value AS varchar(20)), 'null') + '|' + ISNULL(CAST(AppliesTo AS varchar(4)), 'null') + '|' + ISNULL(TicketNumbers, 'null') FROM Event.Discount WHERE Id = $dB2g1"
    Add-Case 'E4-38' 'A reduction on ticket numbers 1-2, and a buy 2 get 1 free offer (its other fields are not stored)' '201 and 201; null|null|null' "$($r.Status) $($r2.Status) $row" ($r.Status -eq 201 -and $r2.Status -eq 201 -and $row -eq 'null|null|null')
    $bad = @(@('no code', (Percent-Body $tGa '' 10)), @('code with space', (Percent-Body $tGa 'A B' 10)), @('offer 4', @{ ticketId = $tGa; code = 'X'; offerType = 4 }), @('percent 101', (Percent-Body $tGa 'X' 101)),
             @('no applies to', @{ ticketId = $tGa; code = 'X'; offerType = 2; value = 1 }), @('numbers 0,1', (Amount-Body $tGa 'X' 1 2 '0,1')), @('range 5-1', (Amount-Body $tGa 'X' 1 3 '5-1')),
             @('buy 0', @{ ticketId = $tGa; code = 'X'; offerType = 1; buyQuantity = 0; getQuantity = 1 }), @('valid to before from', @{ ticketId = $tGa; code = 'X'; offerType = 3; value = 5; appliesTo = 1; validFrom = $d2; validTo = $d1 }),
             @('usage 0', @{ ticketId = $tGa; code = 'X'; offerType = 3; value = 5; appliesTo = 1; usageLimit = 0 }))
    $badStatus = @($bad | ForEach-Object { "$($_[0])=$((Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evA" $_[1] $adminToken).Status)" })
    Add-Case 'E4-39' 'Invalid discount forms' 'all 400' ($badStatus -join ' ') (@($badStatus | Where-Object { $_ -notlike '*=400' }).Count -eq 0)
    $r = Invoke-Api 'GET' 'Discount' 'GetDiscountById' "eventId=$evA&id=$dStu" $null $adminToken
    $names = @($r.Data.PSObject.Properties | ForEach-Object { $_.Name })
    $want = 'id', 'code', 'ticketId', 'ticketName', 'offerType', 'buyQuantity', 'getQuantity', 'value', 'appliesTo', 'ticketNumbers', 'validFrom', 'validTo', 'usageLimit'
    $r2 = Invoke-Api 'GET' 'Discount' 'GetDiscountById' "eventId=$evA&id=$dStu" $null $admin2Token
    Add-Case 'E4-40' 'View a discount: the fields the frontend reads; another parish 404' "200 $($want -join ', '); 404" "$($r.Status) $($names -join ', ') $($r.Data.ticketName) $($r.Data.ticketNumbers); $($r2.Status)" ($r.Status -eq 200 -and @($want | Where-Object { $names -notcontains $_ }).Count -eq 0 -and $r.Data.ticketName -eq 'Student' -and $r.Data.ticketNumbers -eq '1-2' -and $r2.Status -eq 404)
    $r = Invoke-Api 'PUT' 'Discount' 'UpdateDiscount' "eventId=$evA&id=$dEarly" (Percent-Body $tGa 'EARLY' 50) $adminToken
    $r2 = Invoke-Api 'PUT' 'Discount' 'UpdateDiscount' "eventId=$evA&id=$dEarly" (Percent-Body $tGa 'HACK' 1) $admin2Token
    $row = Get-Scalar "SELECT Code + '|' + CAST(Value AS varchar(20)) + '|' + CAST(UpdatedBy AS varchar(12)) FROM Event.Discount WHERE Id = $dEarly"
    Add-Case 'E4-41' 'Update a discount; another parish 404 and nothing changed' "200 Updated Successfully.; 404; EARLY|50.00|$adminId" "$($r.Status) $($r.Message); $($r2.Status); $row" ($r.Status -eq 200 -and $r.Message -eq 'Updated Successfully.' -and $r2.Status -eq 404 -and $row -eq "EARLY|50.00|$adminId")
    $l1 = Invoke-Api 'GET' 'Discount' 'GetDiscounts' "eventId=$evA" $null $adminToken
    $l2 = Invoke-Api 'GET' 'Discount' 'GetDiscounts' "eventId=$evA&sortDescending=true" $null $adminToken
    $l3 = Invoke-Api 'GET' 'Discount' 'GetDiscounts' "eventId=$evA&search=ST" $null $adminToken
    $o1 = @($l1.Data.items | ForEach-Object { $_.code }) -join ','; $o2s = @($l2.Data.items | ForEach-Object { $_.code }) -join ','
    Add-Case 'E4-42' 'Discount list: code order, descending, prefix search' 'B2G1,EARLY,STU / STU,EARLY,B2G1 / STU' "$o1 / $o2s / $(@($l3.Data.items | ForEach-Object { $_.code }) -join ',')" ($o1 -eq 'B2G1,EARLY,STU' -and $o2s -eq 'STU,EARLY,B2G1' -and (@($l3.Data.items | ForEach-Object { $_.code }) -join ',') -eq 'STU')
    $p1 = Invoke-Api 'GET' 'Discount' 'GetPricePreview' "eventId=$evA&ticketId=$tGa&quantity=3" $null $adminToken
    $p2 = Invoke-Api 'GET' 'Discount' 'GetPricePreview' "eventId=$evA&ticketId=$tEb&quantity=7" $null $adminToken
    $p3 = Invoke-Api 'GET' 'Discount' 'GetPricePreview' "eventId=$evA&ticketId=$tStu&quantity=3" $null $adminToken
    $p4 = Invoke-Api 'GET' 'Discount' 'GetPricePreview' "eventId=$evA&ticketId=$tVip&quantity=2" $null $adminToken
    $pv = "$($p1.Data.ticketAmount)/$($p1.Data.discountAmount)/$($p1.Data.totalAmount)/$($p1.Data.discountCodes) $($p2.Data.ticketAmount)/$($p2.Data.discountAmount)/$($p2.Data.totalAmount)/$($p2.Data.discountCodes) $($p3.Data.ticketAmount)/$($p3.Data.discountAmount)/$($p3.Data.totalAmount)/$($p3.Data.discountCodes) $($p4.Data.totalAmount)"
    Add-Case 'E4-43' 'Price preview: 50% x3 of 30; buy 2 get 1 free x7 of 10; reduction 5 on numbers 1-2 x3 of 20; free x2' '90.00/45.00/45.00/EARLY 70.00/20.00/50.00/B2G1 60.00/10.00/50.00/STU 0.00' $pv ("$($p1.Status)$($p2.Status)$($p3.Status)$($p4.Status)" -eq '200200200200' -and $pv -eq '90.00/45.00/45.00/EARLY 70.00/20.00/50.00/B2G1 60.00/10.00/50.00/STU 0.00')
    $q1 = Invoke-Api 'GET' 'Discount' 'GetPricePreview' "eventId=$evA&ticketId=$tGa&quantity=11" $null $adminToken
    $q2 = Invoke-Api 'GET' 'Discount' 'GetPricePreview' "eventId=$evA&ticketId=$tGa&quantity=2" $null $admin2Token
    $q3 = Invoke-Api 'GET' 'Discount' 'GetPricePreview' "eventId=$evA&ticketId=$tGa&quantity=101" $null $adminToken
    Add-Case 'E4-44' 'Preview above the tickets per order (-14), from another parish, quantity 101' '422 The Quantity Must Be Between The Minimum And Maximum Tickets Per Order Of The Ticket.; 404; 400' "$($q1.Status) $($q1.Message); $($q2.Status); $($q3.Status)" ($q1.Status -eq 422 -and $q1.Message -eq 'The Quantity Must Be Between The Minimum And Maximum Tickets Per Order Of The Ticket.' -and $q2.Status -eq 404 -and $q3.Status -eq 400)
    $stuBody = Amount-Body $tStu 'STU' 5 3 '1-2'; $stuBody.validFrom = $lastWeek; $stuBody.validTo = $yesterday
    $r = Invoke-Api 'PUT' 'Discount' 'UpdateDiscount' "eventId=$evA&id=$dStu" $stuBody $adminToken
    $p3 = Invoke-Api 'GET' 'Discount' 'GetPricePreview' "eventId=$evA&ticketId=$tStu&quantity=3" $null $adminToken
    Add-Case 'E4-45' 'A discount whose validity ended yesterday does not apply' '200; total 60, no code' "$($r.Status); $($p3.Data.totalAmount) $($p3.Data.discountCodes)" ($r.Status -eq 200 -and $p3.Data.totalAmount -eq 60 -and $null -eq $p3.Data.discountCodes)
    $r = Invoke-Api 'DELETE' 'Discount' 'DeleteDiscount' "eventId=$evA&id=$dB2g1" $null $adminToken
    $flag = Get-Scalar "SELECT CAST(IsDeleted AS varchar(1)) FROM Event.Discount WHERE Id = $dB2g1"
    $r2 = Invoke-Api 'DELETE' 'Discount' 'DeleteDiscount' "eventId=$evA&id=$dB2g1" $null $adminToken
    Add-Case 'E4-46' 'Delete a discount (soft), a second delete is not found' '200 Deleted Successfully.; 1; 404' "$($r.Status) $($r.Message); $flag; $($r2.Status)" ($r.Status -eq 200 -and $r.Message -eq 'Deleted Successfully.' -and $flag -eq '1' -and $r2.Status -eq 404)
    $r = Invoke-Api 'DELETE' 'Ticket' 'DeleteTicket' "eventId=$evA&id=$tStu" $null $adminToken
    $flags = Get-Scalar "SELECT CAST(t.IsDeleted AS varchar(1)) + '|' + CAST(d.IsDeleted AS varchar(1)) FROM Event.Ticket AS t INNER JOIN Event.Discount AS d ON d.TicketId = t.Id WHERE t.Id = $tStu"
    $r2 = Invoke-Api 'GET' 'Discount' 'GetDiscounts' "eventId=$evA" $null $adminToken
    Add-Case 'E4-47' 'Delete a ticket: its discounts go with it' '200 Deleted Successfully.; 1|1; the list has EARLY only' "$($r.Status) $($r.Message); $flags; $(@($r2.Data.items | ForEach-Object { $_.code }) -join ',')" ($r.Status -eq 200 -and $flags -eq '1|1' -and (@($r2.Data.items | ForEach-Object { $_.code }) -join ',') -eq 'EARLY')
    #endregion

    #region Registration settings
    $r = Invoke-Api 'GET' 'Registration' 'GetRegistrationSettings' "eventId=$evA" $null $adminToken
    Add-Case 'E4-50' 'Registration settings of a new event: off, no period, no limit, the event dates' "200; false null null 0; $d3 $d3" "$($r.Status); $($r.Data.isRegistrationEnabled) $($r.Data.startDate) $($r.Data.endDate) $($r.Data.maxRegistrations); $($r.Data.eventStartDate) $($r.Data.eventEndDate)" ($r.Status -eq 200 -and $r.Data.isRegistrationEnabled -eq $false -and $null -eq $r.Data.startDate -and $r.Data.maxRegistrations -eq 0 -and $r.Data.eventEndDate -eq $d3 -and $r.Data.eventName -eq "$prefix A")
    $r = Invoke-Api 'PUT' 'Registration' 'SaveRegistrationSettings' "eventId=$evA" @{ isRegistrationEnabled = $true; startDate = $d0; endDate = $d3; maxRegistrations = 20 } $adminToken
    $r2 = Invoke-Api 'GET' 'Registration' 'GetRegistrationSettings' "eventId=$evA" $null $adminToken
    Add-Case 'E4-51' 'Open registration from today to the event day, at most 20' "200 Saved Successfully.; true $d0 $d3 20" "$($r.Status) $($r.Message); $($r2.Data.isRegistrationEnabled) $($r2.Data.startDate) $($r2.Data.endDate) $($r2.Data.maxRegistrations)" ($r.Status -eq 200 -and $r.Message -eq 'Saved Successfully.' -and $r2.Data.isRegistrationEnabled -eq $true -and $r2.Data.startDate -eq $d0 -and $r2.Data.endDate -eq $d3 -and $r2.Data.maxRegistrations -eq 20)
    $r = Invoke-Api 'PUT' 'Registration' 'SaveRegistrationSettings' "eventId=$evA" @{ isRegistrationEnabled = $true; startDate = $d0; endDate = $d4; maxRegistrations = 20 } $adminToken
    Add-Case 'E4-52' 'A registration period ending after the event (-5)' '422 The Registration Period Must End No Later Than The End Date Of The Event.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The Registration Period Must End No Later Than The End Date Of The Event.')
    $r = Invoke-Api 'PUT' 'Registration' 'SaveRegistrationSettings' "eventId=$evA" @{ isRegistrationEnabled = $false; startDate = $d0; endDate = $d4; maxRegistrations = 0 } $adminToken
    $row = Get-Scalar "SELECT CAST(IsRegistrationEnabled AS varchar(1)) + '|' + ISNULL(CONVERT(varchar(10), StartDate, 23), 'null') + '|' + ISNULL(CONVERT(varchar(10), EndDate, 23), 'null') + '|' + CAST(UpdatedBy AS varchar(12)) FROM Event.RegistrationSetting WHERE EventId = $evA"
    Add-Case 'E4-53' 'Closing registration clears the period' "200; 0|null|null|$adminId" "$($r.Status); $row" ($r.Status -eq 200 -and $row -eq "0|null|null|$adminId")
    $bad = @(@('open without dates', @{ isRegistrationEnabled = $true; maxRegistrations = 0 }), @('end before start', @{ isRegistrationEnabled = $true; startDate = $d2; endDate = $d1; maxRegistrations = 0 }), @('max -1', @{ isRegistrationEnabled = $false; maxRegistrations = -1 }), @('bad date', @{ isRegistrationEnabled = $true; startDate = '2030-13-01'; endDate = $d1; maxRegistrations = 0 }))
    $badStatus = @($bad | ForEach-Object { "$($_[0])=$((Invoke-Api 'PUT' 'Registration' 'SaveRegistrationSettings' "eventId=$evA" $_[1] $adminToken).Status)" })
    Add-Case 'E4-54' 'Invalid registration settings' 'all 400' ($badStatus -join ' ') (@($badStatus | Where-Object { $_ -notlike '*=400' }).Count -eq 0)
    $r = Invoke-Api 'GET' 'Registration' 'GetRegistrationSettings' "eventId=$evA" $null $admin2Token
    $r2 = Invoke-Api 'PUT' 'Registration' 'SaveRegistrationSettings' "eventId=$evA" @{ isRegistrationEnabled = $false; maxRegistrations = 0 } $admin2Token
    Add-Case 'E4-55' 'Another parish reads or saves the settings' '404 and 404' "$($r.Status) $($r2.Status)" ($r.Status -eq 404 -and $r2.Status -eq 404)
    #endregion

    #region Registration form
    $r = Invoke-Api 'GET' 'Registration' 'GetRegistrationForm' "eventId=$evA" $null $adminToken
    Add-Case 'E4-60' 'The form of a new event: no title, no question, module on' "200; null; 0; true; $prefix A" "$($r.Status); $($r.Data.title); $(@($r.Data.questions).Count); $($r.Data.isModuleEnabled); $($r.Data.eventName)" ($r.Status -eq 200 -and $null -eq $r.Data.title -and @($r.Data.questions).Count -eq 0 -and $r.Data.isModuleEnabled -eq $true)
    $form = @{ title = ' Sign Up '; description = 'Tell us more.'; questions = @(@{ id = 0; label = 'Shirt Size'; inputType = 3; options = 'S,M,L'; isRequired = $true }, @{ id = 0; label = 'Notes'; inputType = 1; options = 'ignored'; isRequired = $false }, @{ id = 0; label = 'Birthday'; inputType = 4; options = $null; isRequired = $false }) }
    $r = Invoke-Api 'PUT' 'Registration' 'SaveRegistrationForm' "eventId=$evA" $form $adminToken
    $r2 = Invoke-Api 'GET' 'Registration' 'GetRegistrationForm' "eventId=$evA" $null $adminToken
    $qs = @($r2.Data.questions)
    Add-Case 'E4-61' 'Save a form of three questions: title trimmed, order kept, the values of a text field not stored' '200 Saved Successfully.; Sign Up; Shirt Size(3,S,M,L),Notes(1,),Birthday(4,)' "$($r.Status) $($r.Message); $($r2.Data.title); $(@($qs | ForEach-Object { "$($_.label)($($_.inputType),$($_.options))" }) -join ',')" ($r.Status -eq 200 -and $r.Message -eq 'Saved Successfully.' -and $r2.Data.title -eq 'Sign Up' -and (@($qs | ForEach-Object { "$($_.label)($($_.inputType),$($_.options))" }) -join ',') -eq 'Shirt Size(3,S,M,L),Notes(1,),Birthday(4,)')
    $qShirt = [int]$qs[0].id; $qNotes = [int]$qs[1].id; $qBirth = [int]$qs[2].id
    $form2 = @{ title = 'Sign Up'; description = $null; questions = @(@{ id = $qBirth; label = 'Birth Date'; inputType = 4; isRequired = $true }, @{ id = $qShirt; label = 'Shirt Size'; inputType = 2; options = 'S,M'; isRequired = $true }, @{ id = 0; label = 'Diet'; inputType = 1; isRequired = $false }) }
    $r = Invoke-Api 'PUT' 'Registration' 'SaveRegistrationForm' "eventId=$evA" $form2 $adminToken
    $qs = @((Invoke-Api 'GET' 'Registration' 'GetRegistrationForm' "eventId=$evA" $null $adminToken).Data.questions)
    $notes = Get-Scalar "SELECT COUNT(*) FROM Event.RegistrationQuestion WHERE Id = $qNotes"
    Add-Case 'E4-62' 'Save again: reordered, renamed, one removed, one added; the kept questions keep their ids' "200; Birth Date($qBirth),Shirt Size($qShirt),Diet(new); Notes gone" "$($r.Status); $(@($qs | ForEach-Object { "$($_.label)($($_.id))" }) -join ','); notes rows=$notes" ($r.Status -eq 200 -and $qs[0].id -eq $qBirth -and $qs[0].label -eq 'Birth Date' -and $qs[1].id -eq $qShirt -and $qs[1].options -eq 'S,M' -and $qs[2].label -eq 'Diet' -and $notes -eq '0')
    $qDiet = [int]$qs[2].id
    $r = Invoke-Api 'PUT' 'Registration' 'SaveRegistrationForm' "eventId=$evA" @{ questions = @(@{ id = 999999; label = 'X'; inputType = 1; isRequired = $false }) } $adminToken
    Add-Case 'E4-63' 'A question id that is not of the event (-2)' '422 A Question Of The Form Does Not Belong To This Event.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'A Question Of The Form Does Not Belong To This Event.')
    $bad = @(@('same label twice', @{ questions = @(@{ label = 'A'; inputType = 1 }, @{ label = 'a'; inputType = 1 }) }), @('31 questions', @{ questions = @(1..31 | ForEach-Object { @{ label = "Q$_"; inputType = 1 } }) }),
             @('dropdown one value', @{ questions = @(@{ label = 'A'; inputType = 3; options = 'Only' }) }), @('input type 5', @{ questions = @(@{ label = 'A'; inputType = 5 }) }), @('title 101', @{ title = ('t' * 101); questions = @() }))
    $badStatus = @($bad | ForEach-Object { "$($_[0])=$((Invoke-Api 'PUT' 'Registration' 'SaveRegistrationForm' "eventId=$evA" $_[1] $adminToken).Status)" })
    Add-Case 'E4-64' 'Invalid forms' 'all 400' ($badStatus -join ' ') (@($badStatus | Where-Object { $_ -notlike '*=400' }).Count -eq 0)
    $r0 = Invoke-Api 'DELETE' 'Registration' 'DeleteRegistrationQuestion' "eventId=$evA&id=$qDiet" $null $admin2Token
    $r = Invoke-Api 'DELETE' 'Registration' 'DeleteRegistrationQuestion' "eventId=$evA&id=$qDiet" $null $adminToken
    $r2 = Invoke-Api 'DELETE' 'Registration' 'DeleteRegistrationQuestion' "eventId=$evA&id=$qDiet" $null $adminToken
    Add-Case 'E4-65' 'Delete a question: another parish 404, then 200, then 404' '404; 200 Deleted Successfully.; 404' "$($r0.Status); $($r.Status) $($r.Message); $($r2.Status)" ($r0.Status -eq 404 -and $r.Status -eq 200 -and $r.Message -eq 'Deleted Successfully.' -and $r2.Status -eq 404)
    #endregion

    #region Marketing and invitations (mail off)
    $r = Invoke-Api 'GET' 'Invitation' 'GetShareLinks' "eventId=$evA" $null $adminToken
    $reg = "$portal/registration?eventId=$evA"
    Add-Case 'E4-70' 'Share links built from EventPortal:PublicBaseUrl' "200; $reg; sharing; facebook and twitter of the escaped link" "$($r.Status); $($r.Data.registrationUrl); $($r.Data.invitationUrl); $($r.Data.facebookUrl)" ($r.Status -eq 200 -and $r.Data.registrationUrl -eq $reg -and $r.Data.invitationUrl -eq "$portal/sharing?eventId=$evA" -and $r.Data.facebookUrl -eq "https://www.facebook.com/sharer/sharer.php?u=$([Uri]::EscapeDataString($reg))" -and $r.Data.twitterUrl -like "https://twitter.com/intent/tweet?url=$([Uri]::EscapeDataString($reg))&text=*" -and $r.Data.eventName -eq "$prefix A")
    $r = Invoke-Api 'POST' 'Invitation' 'SendInvitation' "eventId=$evA" @{ subject = ' Parish Feast '; message = "Hello <b>all</b>`nSee you."; recipients = @("one.$tag@example.org", "two.$tag@example.org") } $adminToken
    $rows = Get-Scalar "SELECT CAST(COUNT(*) AS varchar(5)) + '|' + CAST(SUM(CASE WHEN r.Status = 1 AND r.SentAt IS NULL THEN 1 ELSE 0 END) AS varchar(5)) + '|' + MAX(i.Subject) + '|' + CAST(MAX(i.CreatedBy) AS varchar(12)) FROM Event.InvitationRecipient AS r INNER JOIN Event.Invitation AS i ON i.Id = r.InvitationId WHERE r.EventId = $evA"
    Add-Case 'E4-71' 'Send an invitation with mail off: saved, both recipients Not Sent' "201 The Invitation Is Saved But The Mails Were Not Sent.; 2 recipients, 0 sent; 2|2|Parish Feast|$adminId" "$($r.Status) $($r.Message); $($r.Data.recipientCount) $($r.Data.sentCount); $rows" ($r.Status -eq 201 -and $r.Message -eq 'The Invitation Is Saved But The Mails Were Not Sent.' -and $r.Data.recipientCount -eq 2 -and $r.Data.sentCount -eq 0 -and $r.Data.invitationId -gt 0 -and $rows -eq "2|2|Parish Feast|$adminId")
    $r = Invoke-Api 'POST' 'Invitation' 'SendInvitation' "eventId=$evA" @{ subject = 'Again'; recipients = @("three.$tag@example.org", "ONE.$tag@EXAMPLE.ORG") } $adminToken
    $count = Get-Scalar "SELECT COUNT(*) FROM Event.InvitationRecipient WHERE EventId = $evA"
    Add-Case 'E4-72' 'A recipient already invited, in another case (-1): nothing saved' '409 Some Recipients Have Already Been Invited To This Event.; 2 rows' "$($r.Status) $($r.Message); $count rows" ($r.Status -eq 409 -and $r.Message -eq 'Some Recipients Have Already Been Invited To This Event.' -and $count -eq '2')
    $bad = @(@('no subject', @{ subject = ''; recipients = @('a@example.org') }), @('no recipient', @{ subject = 'S'; recipients = @() }), @('bad address', @{ subject = 'S'; recipients = @('a,b@example.org') }),
             @('duplicate', @{ subject = 'S'; recipients = @('a@example.org', 'A@example.org') }), @('51 recipients', @{ subject = 'S'; recipients = @(1..51 | ForEach-Object { "r$_@example.org" }) }), @('message 2001', @{ subject = 'S'; message = ('m' * 2001); recipients = @('a@example.org') }))
    $badStatus = @($bad | ForEach-Object { "$($_[0])=$((Invoke-Api 'POST' 'Invitation' 'SendInvitation' "eventId=$evA" $_[1] $adminToken).Status)" })
    Add-Case 'E4-73' 'Invalid invitations' 'all 400' ($badStatus -join ' ') (@($badStatus | Where-Object { $_ -notlike '*=400' }).Count -eq 0)
    Invoke-Api 'POST' 'Invitation' 'SendInvitation' "eventId=$evA" @{ subject = 'Later'; recipients = @("zed.$tag@example.org") } $adminToken | Out-Null
    $l1 = Invoke-Api 'GET' 'Invitation' 'GetInvitations' "eventId=$evA" $null $adminToken
    $l2 = Invoke-Api 'GET' 'Invitation' 'GetInvitations' "eventId=$evA&sortBy=email" $null $adminToken
    $l3 = Invoke-Api 'GET' 'Invitation' 'GetInvitations' "eventId=$evA&search=two" $null $adminToken
    $first = $l1.Data.items[0]
    Add-Case 'E4-74' 'Invitation history: newest first with the subject and status, e-mail order, prefix search' "200; zed first (Later, status 1); one,two,zed; two" "$($l1.Status); $($first.email) $($first.subject) $($first.status) total=$($l1.Data.totalCount); $(@($l2.Data.items | ForEach-Object { $_.email.Split('.')[0] }) -join ','); $(@($l3.Data.items).Count)" ($l1.Status -eq 200 -and $first.email -eq "zed.$tag@example.org" -and $first.subject -eq 'Later' -and $first.status -eq 1 -and $l1.Data.totalCount -eq 3 -and (@($l2.Data.items | ForEach-Object { $_.email.Split('.')[0] }) -join ',') -eq 'one,two,zed' -and @($l3.Data.items).Count -eq 1)
    $x1 = Invoke-Api 'GET' 'Invitation' 'GetShareLinks' "eventId=$evA" $null $admin2Token
    $x2 = Invoke-Api 'POST' 'Invitation' 'SendInvitation' "eventId=$evA" @{ subject = 'X'; recipients = @("x.$tag@example.org") } $admin2Token
    $x3 = Invoke-Api 'GET' 'Invitation' 'GetInvitations' "eventId=$evA" $null $admin2Token
    Add-Case 'E4-75' 'Another parish: share links, send, history' '404 404 404' "$($x1.Status) $($x2.Status) $($x3.Status)" ($x1.Status -eq 404 -and $x2.Status -eq 404 -and $x3.Status -eq 404)
    #endregion

    #region Module switches (Event Settings): Registration Form and Discounts
    $s = Invoke-Api 'PUT' 'EventSetting' 'UpdateEventSetting' "eventId=$evA" (Settings-Body $false $false) $adminToken
    $writes = @(
        @('ticket add', (Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (Ticket-Body $typeStu $false $null 1 1 1) $adminToken)),
        @('ticket update', (Invoke-Api 'PUT' 'Ticket' 'UpdateTicket' "eventId=$evA&id=$tGa" (Ticket-Body $typeGa $true 30 10 1 10) $adminToken)),
        @('ticket delete', (Invoke-Api 'DELETE' 'Ticket' 'DeleteTicket' "eventId=$evA&id=$tVip" $null $adminToken)),
        @('form save', (Invoke-Api 'PUT' 'Registration' 'SaveRegistrationForm' "eventId=$evA" @{ questions = @() } $adminToken)),
        @('question delete', (Invoke-Api 'DELETE' 'Registration' 'DeleteRegistrationQuestion' "eventId=$evA&id=$qShirt" $null $adminToken)),
        @('discount add', (Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evA" (Percent-Body $tEb 'OFF' 5) $adminToken)),
        @('discount delete', (Invoke-Api 'DELETE' 'Discount' 'DeleteDiscount' "eventId=$evA&id=$dEarly" $null $adminToken))
    )
    $msgs = @($writes | ForEach-Object { $_[1].Message } | Select-Object -Unique)
    Add-Case 'E4-80' 'Registration Form and Discounts switched off: their writes are refused (-9)' 'settings 200; all 409 with the two module messages' "settings=$($s.Status) $((Statuses $writes) -join ' ') | $($msgs -join ' | ')" ($s.Status -eq 200 -and (All-Are $writes '409') -and $msgs.Count -eq 2 -and $msgs -contains 'The Registration Form Module Is Switched Off For This Event.' -and $msgs -contains 'The Discounts Module Is Switched Off For This Event.')
    $l1 = Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evA" $null $adminToken
    $l2 = Invoke-Api 'GET' 'Discount' 'GetDiscounts' "eventId=$evA" $null $adminToken
    $l3 = Invoke-Api 'GET' 'Registration' 'GetRegistrationForm' "eventId=$evA" $null $adminToken
    $p1 = Invoke-Api 'GET' 'Discount' 'GetPricePreview' "eventId=$evA&ticketId=$tGa&quantity=3" $null $adminToken
    $rs = Invoke-Api 'PUT' 'Registration' 'SaveRegistrationSettings' "eventId=$evA" @{ isRegistrationEnabled = $false; maxRegistrations = 5 } $adminToken
    Add-Case 'E4-81' 'Modules off: lists still read and say so, the preview applies no discount, the registration settings still save' '200 x3 module false x3; preview total 90; settings 200' "$($l1.Status) $($l1.Data.isModuleEnabled) $($l2.Status) $($l2.Data.isModuleEnabled) $($l3.Status) $($l3.Data.isModuleEnabled); $($p1.Data.totalAmount); $($rs.Status)" ($l1.Data.isModuleEnabled -eq $false -and $l2.Data.isModuleEnabled -eq $false -and $l3.Data.isModuleEnabled -eq $false -and $l1.Status -eq 200 -and $p1.Data.totalAmount -eq 90 -and $rs.Status -eq 200)
    $s = Invoke-Api 'PUT' 'EventSetting' 'UpdateEventSetting' "eventId=$evA" (Settings-Body $true $true) $adminToken
    $r = Invoke-Api 'PUT' 'Ticket' 'UpdateTicket' "eventId=$evA&id=$tGa" (Ticket-Body $typeGa $true 30 10 1 10) $adminToken
    Add-Case 'E4-82' 'Modules on again: writes work' '200 and 200' "$($s.Status) $($r.Status)" ($s.Status -eq 200 -and $r.Status -eq 200)
    #endregion

    #region Completed event locks every write; reads stay allowed; reopen
    $tB = [int](Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evB" (Ticket-Body $typeGa $true 10 5) $adminToken).Data
    $dB = [int](Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evB" (Percent-Body $tB 'BEFORE' 10) $adminToken).Data
    Invoke-Api 'PUT' 'Registration' 'SaveRegistrationForm' "eventId=$evB" @{ questions = @(@{ label = 'Diet'; inputType = 1 }) } $adminToken | Out-Null
    $qB = [int](Get-Scalar "SELECT Id FROM Event.RegistrationQuestion WHERE EventId = $evB")
    Invoke-Sql "UPDATE dbo.Event SET StartsAtUtc = DATEADD(HOUR, -2, SYSUTCDATETIME()), EndsAtUtc = DATEADD(HOUR, 2, SYSUTCDATETIME()) WHERE Id = $evB;" | Out-Null
    $r = Invoke-Api 'PUT' 'Event' 'UpdateEventStatus' "id=$evB" @{ statusId = $completedId } $adminToken
    Add-Case 'E4-90' 'Fixture: event B (with a ticket, a discount and a question) is Completed' '200' "$($r.Status) ticket=$tB discount=$dB question=$qB" ($r.Status -eq 200 -and $tB -gt 0 -and $dB -gt 0 -and $qB -gt 0)
    $writes = @(
        @('ticket add', (Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evB" (Ticket-Body $typeVip $false $null 1 1 1) $adminToken)),
        @('ticket update', (Invoke-Api 'PUT' 'Ticket' 'UpdateTicket' "eventId=$evB&id=$tB" (Ticket-Body $typeGa $true 11 5) $adminToken)),
        @('ticket delete', (Invoke-Api 'DELETE' 'Ticket' 'DeleteTicket' "eventId=$evB&id=$tB" $null $adminToken)),
        @('discount add', (Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evB" (Percent-Body $tB 'LATE' 5) $adminToken)),
        @('discount delete', (Invoke-Api 'DELETE' 'Discount' 'DeleteDiscount' "eventId=$evB&id=$dB" $null $adminToken)),
        @('settings save', (Invoke-Api 'PUT' 'Registration' 'SaveRegistrationSettings' "eventId=$evB" @{ isRegistrationEnabled = $false; maxRegistrations = 0 } $adminToken)),
        @('form save', (Invoke-Api 'PUT' 'Registration' 'SaveRegistrationForm' "eventId=$evB" @{ questions = @() } $adminToken)),
        @('question delete', (Invoke-Api 'DELETE' 'Registration' 'DeleteRegistrationQuestion' "eventId=$evB&id=$qB" $null $adminToken)),
        @('invitation send', (Invoke-Api 'POST' 'Invitation' 'SendInvitation' "eventId=$evB" @{ subject = 'Late'; recipients = @("late.$tag@example.org") } $adminToken))
    )
    $msgs = @($writes | ForEach-Object { $_[1].Message } | Select-Object -Unique)
    Add-Case 'E4-91' 'Completed event: every write of phase 4 is refused (-6)' 'all 409 This Event Is Completed And Cannot Be Changed.' "$((Statuses $writes) -join ' ') | $($msgs -join ' | ')" ((All-Are $writes '409') -and $msgs.Count -eq 1 -and $msgs[0] -eq 'This Event Is Completed And Cannot Be Changed.')
    $reads = @(@('tickets', (Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evB" $null $adminToken)), @('discounts', (Invoke-Api 'GET' 'Discount' 'GetDiscounts' "eventId=$evB" $null $adminToken)),
               @('settings', (Invoke-Api 'GET' 'Registration' 'GetRegistrationSettings' "eventId=$evB" $null $adminToken)), @('form', (Invoke-Api 'GET' 'Registration' 'GetRegistrationForm' "eventId=$evB" $null $adminToken)),
               @('share', (Invoke-Api 'GET' 'Invitation' 'GetShareLinks' "eventId=$evB" $null $adminToken)))
    $completedFlags = @($reads | ForEach-Object { $_[1].Data.isCompleted }) -join ','
    Add-Case 'E4-92' 'Completed event: reads still work and say Completed' 'all 200; True x5' "$((Statuses $reads) -join ' ') | $completedFlags" ((All-Are $reads '200') -and $completedFlags -eq 'True,True,True,True,True')
    $r = Invoke-Api 'PUT' 'Event' 'UpdateEventStatus' "id=$evB" @{ statusId = $plannedId } $adminToken
    $r2 = Invoke-Api 'PUT' 'Registration' 'SaveRegistrationSettings' "eventId=$evB" @{ isRegistrationEnabled = $false; maxRegistrations = 3 } $adminToken
    Add-Case 'E4-93' 'Reopened event: writes work again' '200 and 200' "$($r.Status) $($r2.Status)" ($r.Status -eq 200 -and $r2.Status -eq 200)
    #endregion

    #region Rights: staff has Tickets Read Only, Discounts Deny, Registration Form Read Only, Events Read Only
    $ticketsBefore = Get-Scalar "SELECT COUNT(*) FROM Event.Ticket WHERE EventId = $evA AND IsDeleted = 0"
    $reads = @(@('list', (Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evA" $null $staffToken)), @('view', (Invoke-Api 'GET' 'Ticket' 'GetTicketById' "eventId=$evA&id=$tGa" $null $staffToken)), @('types', (Invoke-Api 'GET' 'Ticket' 'GetTicketTypes' '' $null $staffToken)))
    $writes = @(@('save', (Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (Ticket-Body $typeStu $false $null 1 1 1) $staffToken)), @('update', (Invoke-Api 'PUT' 'Ticket' 'UpdateTicket' "eventId=$evA&id=$tGa" (Ticket-Body $typeGa $true 1 10 1 10) $staffToken)), @('delete', (Invoke-Api 'DELETE' 'Ticket' 'DeleteTicket' "eventId=$evA&id=$tGa" $null $staffToken)))
    Add-Case 'E4-100' 'Read Only on Tickets: reads 200, writes 403' 'reads all 200; writes all 403' "$((Statuses $reads) -join ' ') | $((Statuses $writes) -join ' ')" ((All-Are $reads '200') -and (All-Are $writes '403'))
    $calls = @(@('list', (Invoke-Api 'GET' 'Discount' 'GetDiscounts' "eventId=$evA" $null $staffToken)), @('preview', (Invoke-Api 'GET' 'Discount' 'GetPricePreview' "eventId=$evA&ticketId=$tGa&quantity=1" $null $staffToken)), @('save', (Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evA" (Percent-Body $tEb 'DENY' 5) $staffToken)))
    Add-Case 'E4-101' 'Deny on Discounts: reads and writes refused' 'all 403' ((Statuses $calls) -join ' ') (All-Are $calls '403')
    $reads = @(@('settings', (Invoke-Api 'GET' 'Registration' 'GetRegistrationSettings' "eventId=$evA" $null $staffToken)), @('form', (Invoke-Api 'GET' 'Registration' 'GetRegistrationForm' "eventId=$evA" $null $staffToken)))
    $writes = @(@('settings', (Invoke-Api 'PUT' 'Registration' 'SaveRegistrationSettings' "eventId=$evA" @{ isRegistrationEnabled = $false; maxRegistrations = 0 } $staffToken)), @('form', (Invoke-Api 'PUT' 'Registration' 'SaveRegistrationForm' "eventId=$evA" @{ questions = @() } $staffToken)), @('question', (Invoke-Api 'DELETE' 'Registration' 'DeleteRegistrationQuestion' "eventId=$evA&id=$qShirt" $null $staffToken)))
    Add-Case 'E4-102' 'Read Only on Registration Form: reads 200, writes 403' 'reads all 200; writes all 403' "$((Statuses $reads) -join ' ') | $((Statuses $writes) -join ' ')" ((All-Are $reads '200') -and (All-Are $writes '403'))
    $reads = @(@('share', (Invoke-Api 'GET' 'Invitation' 'GetShareLinks' "eventId=$evA" $null $staffToken)), @('history', (Invoke-Api 'GET' 'Invitation' 'GetInvitations' "eventId=$evA" $null $staffToken)))
    $writes = @(,@('send', (Invoke-Api 'POST' 'Invitation' 'SendInvitation' "eventId=$evA" @{ subject = 'RO'; recipients = @("ro.$tag@example.org") } $staffToken)))
    Add-Case 'E4-103' 'Read Only on Events: share links and history 200, send 403' 'reads all 200; send 403' "$((Statuses $reads) -join ' ') | $((Statuses $writes) -join ' ')" ((All-Are $reads '200') -and (All-Are $writes '403'))
    $state = Get-Scalar "SELECT CAST((SELECT COUNT(*) FROM Event.Ticket WHERE EventId = $evA AND IsDeleted = 0) AS varchar(5)) + '|' + CAST((SELECT COUNT(*) FROM Event.InvitationRecipient WHERE EventId = $evA) AS varchar(5)) + '|' + CAST((SELECT COUNT(*) FROM Event.RegistrationQuestion WHERE EventId = $evA) AS varchar(5))"
    Add-Case 'E4-104' 'The refused writes changed nothing' "$ticketsBefore tickets, 3 recipients, 2 questions" $state ($state -eq "$ticketsBefore|3|2")
    $r = Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (@{ ticketTypeId = $typeStu; isPaid = $false; quantity = 1; salesStartDate = $d1; salesStartTime = '09:00'; salesEndDate = $d2; salesEndTime = '09:00'; minPerOrder = 1; maxPerOrder = 1; parishId = $parish2Id; eventId = $evD; createdBy = $admin2Id; barcode = 'TK0000000000' }) $adminToken
    $row = Get-Scalar "SELECT CAST(EventId AS varchar(12)) + '|' + CAST(CreatedBy AS varchar(12)) + '|' + CASE WHEN Barcode = 'TK0000000000' THEN 'client' ELSE 'server' END FROM Event.Ticket WHERE Id = $([int]$r.Data)"
    Add-Case 'E4-105' 'A parish, an event, a creator or a code in the body is ignored' "201; $evA|$adminId|server" "$($r.Status) $row" ($r.Status -eq 201 -and $row -eq "$evA|$adminId|server")
    #endregion

    #region An event with tickets can still be deleted
    $tC = [int](Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evC" (Ticket-Body $typeGa $true 10 5 1 5 $d4 '09:00') $adminToken).Data
    $r = Invoke-Api 'DELETE' 'Event' 'DeleteEvent' "id=$evC" $null $adminToken
    $r2 = Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evC" $null $adminToken
    Add-Case 'E4-106' 'Delete an event that has a ticket; its ticket list is then not found' '200 and 404' "$($r.Status) $($r2.Status) ticket=$tC" ($tC -gt 0 -and $r.Status -eq 200 -and $r2.Status -eq 404)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @p TABLE (Id int); INSERT @p SELECT Id FROM dbo.Parish WHERE Code IN (N'$tag', N'${tag}b');
DECLARE @e TABLE (Id int); INSERT @e SELECT Id FROM dbo.Event WHERE ParishId IN (SELECT Id FROM @p);
DELETE FROM Event.InvitationRecipient WHERE EventId IN (SELECT Id FROM @e);
DELETE FROM Event.Invitation WHERE EventId IN (SELECT Id FROM @e);
DELETE FROM Event.RegistrationQuestion WHERE EventId IN (SELECT Id FROM @e);
DELETE FROM Event.RegistrationForm WHERE EventId IN (SELECT Id FROM @e);
DELETE FROM Event.RegistrationSetting WHERE EventId IN (SELECT Id FROM @e);
DELETE r FROM Event.DiscountRange AS r INNER JOIN Event.Discount AS d ON d.Id = r.DiscountId WHERE d.EventId IN (SELECT Id FROM @e);
DELETE FROM Event.Discount WHERE EventId IN (SELECT Id FROM @e);
DELETE FROM Event.Ticket WHERE EventId IN (SELECT Id FROM @e);
DELETE FROM Event.EventImage WHERE EventId IN (SELECT Id FROM @e);
DELETE FROM Event.EventSetting WHERE EventId IN (SELECT Id FROM @e);
DELETE FROM Event.EventDetail WHERE EventId IN (SELECT Id FROM @e);
DELETE FROM dbo.Event WHERE Id IN (SELECT Id FROM @e);
DELETE FROM Event.SupportData WHERE ParishId IN (SELECT Id FROM @p);
DELETE FROM Event.SupportDataSeed WHERE ParishId IN (SELECT Id FROM @p);
DELETE FROM Event.ModuleRight WHERE ParishId IN (SELECT Id FROM @p);
UPDATE dbo.Parish SET AdminUserId = NULL WHERE Code IN (N'$tag', N'${tag}b');
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Parish WHERE Code IN (N'$tag', N'${tag}b');
DELETE FROM dbo.Diocese WHERE Name = N'E2E Diocese $tag';
SELECT CAST((SELECT COUNT(*) FROM dbo.Parish WHERE Code IN (N'$tag', N'${tag}b')) + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain') + (SELECT COUNT(*) FROM dbo.Event WHERE ParishId NOT IN (SELECT Id FROM dbo.Parish)) + (SELECT COUNT(*) FROM Event.Ticket WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) + (SELECT COUNT(*) FROM Event.Discount WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) + (SELECT COUNT(*) FROM Event.InvitationRecipient WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) + (SELECT COUNT(*) FROM Event.RegistrationQuestion WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) AS varchar(12));
"@
    $left = (Invoke-Sql $cleanup | Select-Object -Last 1).Trim()
    Add-Case 'E4-199' 'Cleanup: the test parishes, accounts, events, tickets, discounts, settings, questions and invitations are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    $http.Dispose()
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 280
$results | Where-Object { $_.Status -ne 'Pass' } | Format-List Id, Case, Expected, Actual | Out-String -Width 280
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
