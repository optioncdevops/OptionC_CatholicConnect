# End-to-end checks of Event phase 9 (surveys and feedback: the survey builder, cover image, results, share with attendees, the staff event evaluation and the
# participant surveys) against a running Event API and the database it uses. Usage (the API must be running; direct: http://localhost:5085, through the gateway:
# http://localhost:5080/event):
#   powershell -File e2e-phase9.ps1 [-BaseUrl http://localhost:5085]
# Database access: when E2E_SQL_SERVER and E2E_SQL_DATABASE are set the script uses them with Windows authentication (a local database); otherwise the
# connection string is read from the user-secrets of the Event API project. Nothing secret is printed or written. The script creates two fictional parishes,
# fictional accounts (e-mail ending @e2e.catholicconnect.local, random passwords generated here), events created through the API and bookings, attendees and
# participants inserted directly (the booking flow is phase 5), and removes everything it created in the finally block (the uploaded cover images stay in the
# Doc_BasePath folder of the running API: use a throw-away folder). Mail sending must be off: every shared recipient is expected Not Sent.
param([string]$BaseUrl = 'http://localhost:5085')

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

# One HTTP call with a JSON body or a multipart body; returns Status, Raw text, parsed Body, Message, Data, Bytes and ContentType (a file answer has no JSON)
function Invoke-Api([string]$method, [string]$controller, [string]$action, [string]$query, $body, [string]$token, $multipart = $null)
{
    $uri = "$BaseUrl/api/v1/$controller/$action"
    if ($query) { $uri = "${uri}?$query" }
    $request = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::new($method), $uri)
    if ($token) { $request.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
    if ($null -ne $multipart) { $request.Content = $multipart }
    elseif ($null -ne $body)
    {
        $json = if ($body -is [string]) { $body } else { $body | ConvertTo-Json -Compress -Depth 8 }
        $request.Content = New-Object System.Net.Http.StringContent($json, [Text.Encoding]::UTF8, 'application/json')
    }
    $response = $http.SendAsync($request).GetAwaiter().GetResult()
    $bytes = $response.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult()
    $contentType = if ($response.Content.Headers.ContentType) { $response.Content.Headers.ContentType.MediaType } else { '' }
    $raw = ''
    $parsed = $null
    if ($contentType -like '*json*' -and $bytes.Length -gt 0) { $raw = [Text.Encoding]::UTF8.GetString($bytes); try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = [int]$response.StatusCode; Raw = $raw; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }); Bytes = $bytes; ContentType = $contentType }
}

# A multipart body: parts is a list of @{ Part = 'file'; Name = 'a.png'; Bytes = [byte[]] }
function New-Multipart($parts)
{
    $form = New-Object System.Net.Http.MultipartFormDataContent
    foreach ($part in $parts)
    {
        $content = New-Object System.Net.Http.ByteArrayContent(, [byte[]]$part.Bytes)
        $content.Headers.ContentType = New-Object System.Net.Http.Headers.MediaTypeHeaderValue('application/octet-stream')
        $form.Add($content, $part.Part, $part.Name)
    }
    return , $form
}

# Bytes that start with the PNG or JPEG signature; the rest is a pattern (small files) or zeros (large files, fast to build)
function New-ImageBytes([string]$kind, [int]$size = 64)
{
    $head = if ($kind -eq 'png') { [byte[]](0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A) } else { [byte[]](0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10) }
    $bytes = New-Object byte[] $size
    [Array]::Copy($head, $bytes, [Math]::Min($head.Length, $size))
    if ($size -le 4096) { for ($i = $head.Length; $i -lt $size; $i++) { $bytes[$i] = [byte]($i % 251) } }
    return , $bytes
}

function Upload-Image([int]$id, [string]$name, [byte[]]$bytes, [string]$token)
{
    return Invoke-Api 'POST' 'Survey' 'UploadSurveyImage' "id=$id" $null $token (New-Multipart @(@{ Part = 'file'; Name = $name; Bytes = $bytes }))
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

function Option-Body([string]$text, [int]$id = 0) { return @{ id = $id; text = $text } }
function Question-Body([string]$text, [int]$type, [bool]$required, $options = @(), [int]$id = 0) { return @{ id = $id; text = $text; questionType = $type; isRequired = $required; options = [object[]]$options } }
function Survey-Body([string]$title, $eventId, [int]$audience, [int]$status, $questions) { return @{ title = $title; eventId = $eventId; audience = $audience; status = $status; questions = [object[]]$questions } }
function Std-Questions { return @((Question-Body 'How Was The Event?' 2 $true @((Option-Body 'Excellent'), (Option-Body 'Good'), (Option-Body 'Poor'))), (Question-Body 'Which Parts Did You Join?' 3 $false @((Option-Body 'Talks'), (Option-Body 'Workshops'), (Option-Body 'Music'))), (Question-Body 'Any Comments?' 1 $true)) }
function Answer-Body([int]$questionId, $optionIds = @(), $text = $null) { return @{ questionId = $questionId; optionIds = [object[]]$optionIds; answerText = $text } }
function Statuses($list) { return ($list | ForEach-Object { "$($_[0])=$($_[1].Status)" }) }
function All-Are($list, [string]$status) { return (@((Statuses $list) | Where-Object { $_ -notlike "*=$status" }).Count -eq 0) }
function Names-Of($row) { return @($row.PSObject.Properties | ForEach-Object { $_.Name }) }
#endregion

$tag = "e2e$(Get-Random -Minimum 100000 -Maximum 999999)"
$digits = $tag.Substring(3)
$prefix = "E2E$tag"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passStaff = New-Password; $passPart = New-Password
$mail = @{ admin = "$tag.admin$domain"; staff = "$tag.staff$domain"; admin2 = "$tag.adminb$domain"; p1 = "$tag.p1$domain"; p2 = "$tag.p2$domain" }
$utcNow = (Get-Date).ToUniversalTime()
$d3 = $utcNow.AddDays(3).ToString('yyyy-MM-dd'); $d4 = $utcNow.AddDays(4).ToString('yyyy-MM-dd')

try
{
    #region Setup: two parishes, an administrator in each, a Read Only staff user (role 7 with Read Only on Surveys and Event Evaluations), two participants, events, bookings, attendees
    $setup = @"
DECLARE @DioceseId int = (SELECT TOP (1) Id FROM dbo.Diocese WHERE IsDeleted = 0 ORDER BY Id);
IF @DioceseId IS NULL
BEGIN
    INSERT INTO dbo.Diocese (Name) VALUES (N'E2E Diocese $tag');
    SET @DioceseId = CAST(SCOPE_IDENTITY() AS int);
END
DECLARE @pa varbinary(512), @ps varbinary(512), @pp varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pa OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passStaff', @PasswordEncrypted = @ps OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passPart', @PasswordEncrypted = @pp OUTPUT;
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
INSERT INTO Event.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, 7, 40, 2), (@ParishId, 7, 27, 2);
INSERT INTO Event.Participant (Email, PasswordEncrypted, FirstName, LastName, Phone, AddressLine1, City, ZipCode, IsEmailVerified) VALUES
 (N'$($mail.p1)', @pp, N'Paul', N'One', N'9000000011', N'1', N'Town', N'600001', 1),
 (N'$($mail.p2)', @pp, N'Peter', N'Two', N'9000000012', N'2', N'Town', N'600002', 1);
SELECT CAST(@ParishId AS varchar(12)) + '|' + CAST(@Parish2Id AS varchar(12)) + '|' + CAST((SELECT Id FROM Event.Participant WHERE Email = N'$($mail.p1)') AS varchar(12)) + '|' + CAST((SELECT Id FROM Event.Participant WHERE Email = N'$($mail.p2)') AS varchar(12));
"@
    $ids = (Invoke-Sql $setup | Select-Object -Last 1).Split('|')
    $parishId = [int]$ids[0]; $parish2Id = [int]$ids[1]; $p1 = [int]$ids[2]; $p2 = [int]$ids[3]

    $adminToken = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin; password = $passAdmin } '').Data.token
    $staffToken = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.staff; password = $passStaff } '').Data.token
    $admin2Token = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin2; password = $passAdmin } '').Data.token
    $p1Token = (Invoke-Api 'POST' 'ParticipantAccount' 'SignIn' '' @{ email = $mail.p1; password = $passPart } '').Data.token
    $p2Token = (Invoke-Api 'POST' 'ParticipantAccount' 'SignIn' '' @{ email = $mail.p2; password = $passPart } '').Data.token
    $adminId = [int](Get-Scalar "SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.admin)'")
    $admin2Id = [int](Get-Scalar "SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.admin2)'")

    $o = (Invoke-Api 'GET' 'Event' 'GetEventOptions' '' $null $adminToken).Data
    $locId = [int]$o.locations[0].id; $catId = [int]$o.categories[0].id
    $plannedId = [int](@($o.statuses | Where-Object { $_.name -eq 'Planned' })[0].id)
    $evA = [int](Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix A" $locId $catId $plannedId $adminId $d3 $d3) $adminToken).Data
    $evB = [int](Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix B" $locId $catId $plannedId $adminId $d4 $d4) $adminToken).Data
    $o2 = (Invoke-Api 'GET' 'Event' 'GetEventOptions' '' $null $admin2Token).Data
    $evD = [int](Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix D" ([int]$o2.locations[0].id) ([int]$o2.categories[0].id) ([int](@($o2.statuses | Where-Object { $_.name -eq 'Planned' })[0].id)) $admin2Id $d3 $d3) $admin2Token).Data

    # A ticket, then: B1 Confirmed (P1, event A, attendees A1 with e-mail and A2 without), B2 Pending (P2, event A), B3 Confirmed (P2, event A), B4 Confirmed (P1, event B, attendee A3)
    $fixture = @"
DECLARE @tt int, @t int, @tb int, @b1 int, @b2 int, @b3 int, @b4 int, @bi1 int, @bi4 int;
INSERT INTO Event.SupportData (ParishId, NodeId, Name) VALUES ($parishId, 8, N'E2E Ticket Type $tag'); SET @tt = SCOPE_IDENTITY();
INSERT INTO Event.Ticket (EventId, TicketTypeId, IsPaid, Price, Quantity, SalesStartUtc, SalesEndUtc, MinPerOrder, MaxPerOrder, Barcode) VALUES ($evA, @tt, 0, 0, 0, SYSUTCDATETIME(), DATEADD(DAY, 2, SYSUTCDATETIME()), 1, 10, 'T${digits}A'); SET @t = SCOPE_IDENTITY();
INSERT INTO Event.Ticket (EventId, TicketTypeId, IsPaid, Price, Quantity, SalesStartUtc, SalesEndUtc, MinPerOrder, MaxPerOrder, Barcode) VALUES ($evB, @tt, 0, 0, 0, SYSUTCDATETIME(), DATEADD(DAY, 2, SYSUTCDATETIME()), 1, 10, 'T${digits}B'); SET @tb = SCOPE_IDENTITY();
INSERT INTO Event.Booking (EventId, ParticipantId, BookingCode, Status, TicketAmount, DiscountAmount, TotalAmount) VALUES ($evA, $p1, 'B${digits}1', 2, 0, 0, 0); SET @b1 = SCOPE_IDENTITY();
INSERT INTO Event.Booking (EventId, ParticipantId, BookingCode, Status, TicketAmount, DiscountAmount, TotalAmount) VALUES ($evA, $p2, 'B${digits}2', 1, 0, 0, 0); SET @b2 = SCOPE_IDENTITY();
INSERT INTO Event.Booking (EventId, ParticipantId, BookingCode, Status, TicketAmount, DiscountAmount, TotalAmount) VALUES ($evA, $p2, 'B${digits}3', 2, 0, 0, 0); SET @b3 = SCOPE_IDENTITY();
INSERT INTO Event.Booking (EventId, ParticipantId, BookingCode, Status, TicketAmount, DiscountAmount, TotalAmount) VALUES ($evB, $p1, 'B${digits}4', 2, 0, 0, 0); SET @b4 = SCOPE_IDENTITY();
INSERT INTO Event.BookingItem (BookingId, TicketId, Quantity, UnitPrice, TicketAmount, DiscountAmount, TotalAmount) VALUES (@b1, @t, 2, 0, 0, 0, 0); SET @bi1 = SCOPE_IDENTITY();
INSERT INTO Event.BookingItem (BookingId, TicketId, Quantity, UnitPrice, TicketAmount, DiscountAmount, TotalAmount) VALUES (@b4, @tb, 1, 0, 0, 0, 0); SET @bi4 = SCOPE_IDENTITY();
INSERT INTO Event.Attendee (BookingId, BookingItemId, EventId, TicketId, TicketNumber, AttendeeCode, FirstName, LastName, Email) VALUES (@b1, @bi1, $evA, @t, 1, 'A${digits}1', N'Paul', N'One', N'$($mail.p1)');
INSERT INTO Event.Attendee (BookingId, BookingItemId, EventId, TicketId, TicketNumber, AttendeeCode, FirstName, LastName, Email) VALUES (@b1, @bi1, $evA, @t, 2, 'A${digits}2', N'Mary', N'Guest', NULL);
INSERT INTO Event.Attendee (BookingId, BookingItemId, EventId, TicketId, TicketNumber, AttendeeCode, FirstName, LastName, Email) VALUES (@b4, @bi4, $evB, @tb, 1, 'A${digits}3', N'Paul', N'Other', N'$($mail.p1)');
SELECT CAST(@b1 AS varchar(12)) + '|' + CAST(@b2 AS varchar(12)) + '|' + CAST(@b3 AS varchar(12)) + '|' + CAST(@b4 AS varchar(12)) + '|' + CAST((SELECT Id FROM Event.Attendee WHERE AttendeeCode = 'A${digits}1') AS varchar(12)) + '|' + CAST((SELECT Id FROM Event.Attendee WHERE AttendeeCode = 'A${digits}2') AS varchar(12)) + '|' + CAST((SELECT Id FROM Event.Attendee WHERE AttendeeCode = 'A${digits}3') AS varchar(12));
"@
    $f = (Invoke-Sql $fixture | Select-Object -Last 1).Split('|')
    $b1 = [int]$f[0]; $b2 = [int]$f[1]; $b3 = [int]$f[2]; $b4 = [int]$f[3]; $att1 = [int]$f[4]; $att2 = [int]$f[5]; $att3 = [int]$f[6]
    Add-Case 'E9-00' 'Setup: three staff sign-ins, two participant sign-ins, three events through the API, four bookings and three attendees' 'five tokens, ids > 0' "tokens=$([bool]$adminToken)/$([bool]$staffToken)/$([bool]$admin2Token)/$([bool]$p1Token)/$([bool]$p2Token) events=$evA,$evB,$evD bookings=$b1,$b2,$b3,$b4 attendees=$att1,$att2,$att3" ($adminToken -and $staffToken -and $admin2Token -and $p1Token -and $p2Token -and $evA -gt 0 -and $evB -gt 0 -and $evD -gt 0 -and $b1 -gt 0 -and $b4 -gt 0 -and $att3 -gt 0)
    #endregion

    #region Anonymous and wrong token kind
    $anon = @(
        @('GET', 'Survey', 'GetSurveys', 'eventScope=1'), @('GET', 'Survey', 'GetSurveyById', 'id=1'), @('GET', 'Survey', 'GetSurveyImage', 'id=1'), @('GET', 'Survey', 'GetSurveyResults', 'id=1'),
        @('GET', 'Survey', 'GetSurveyTextAnswers', 'id=1&questionId=1'), @('GET', 'Survey', 'GetSurveyRespondents', 'id=1'), @('POST', 'Survey', 'SaveSurvey', ''),
        @('POST', 'Survey', 'UploadSurveyImage', 'id=1'), @('POST', 'Survey', 'ShareSurvey', 'id=1&eventId=1'), @('PUT', 'Survey', 'UpdateSurvey', 'id=1'), @('PUT', 'Survey', 'SetSurveyStatus', 'id=1&status=2'),
        @('DELETE', 'Survey', 'DeleteSurvey', 'id=1'), @('DELETE', 'Survey', 'DeleteSurveyImage', 'id=1'),
        @('GET', 'Evaluation', 'GetEvaluations', ''), @('GET', 'Evaluation', 'GetEventEvaluation', 'eventId=1'), @('GET', 'Evaluation', 'GetEvaluationForm', 'eventId=1'), @('POST', 'Evaluation', 'SaveEvaluation', 'eventId=1'),
        @('GET', 'ParticipantSurvey', 'GetMySurveys', 'bookingId=1'), @('GET', 'ParticipantSurvey', 'GetMySurvey', 'bookingId=1&surveyId=1'), @('GET', 'ParticipantSurvey', 'GetMySurveyImage', 'bookingId=1&surveyId=1'),
        @('POST', 'ParticipantSurvey', 'SaveMySurvey', 'bookingId=1&surveyId=1')
    )
    $anonStatus = @()
    foreach ($a in $anon)
    {
        $body = if ($a[0] -in 'POST', 'PUT') { @{ x = 1 } } else { $null }
        $anonStatus += "$($a[2])=$((Invoke-Api $a[0] $a[1] $a[2] $a[3] $body '').Status)"
    }
    Add-Case 'E9-01' 'All 21 endpoints without a token' 'all 401' ($anonStatus -join ' ') (@($anonStatus | Where-Object { $_ -notlike '*=401' }).Count -eq 0 -and $anonStatus.Count -eq 21)
    $wrong = @("staffOnParticipant=$((Invoke-Api 'GET' 'ParticipantSurvey' 'GetMySurveys' "bookingId=$b1" $null $adminToken).Status)", "participantOnSurvey=$((Invoke-Api 'GET' 'Survey' 'GetSurveys' 'eventScope=1' $null $p1Token).Status)", "participantOnEvaluation=$((Invoke-Api 'GET' 'Evaluation' 'GetEvaluations' '' $null $p1Token).Status)")
    Add-Case 'E9-02' 'A staff token on a participant endpoint and a participant token on staff endpoints' 'all 401 or 403' ($wrong -join ' ') (@($wrong | Where-Object { $_ -notlike '*=401' -and $_ -notlike '*=403' }).Count -eq 0)
    #endregion

    #region Survey builder
    $r = Invoke-Api 'GET' 'Survey' 'GetSurveyById' 'id=0' $null $adminToken
    $evNames = @($r.Data.events | ForEach-Object { $_.name })
    Add-Case 'E9-10' 'Blank form (id 0): no survey, the events of the parish only' "200; survey null; $prefix A and $prefix B, not $prefix D" "$($r.Status) survey=$($null -eq $r.Data.survey) events=$($evNames -join ', ')" ($r.Status -eq 200 -and $null -eq $r.Data.survey -and $evNames -contains "$prefix A" -and $evNames -contains "$prefix B" -and $evNames -notcontains "$prefix D")

    $titleA = "$prefix Feedback"
    $r = Invoke-Api 'POST' 'Survey' 'SaveSurvey' '' (Survey-Body $titleA $evA 1 1 (Std-Questions)) $adminToken
    $sA = [int]$r.Data
    $row = Get-Scalar "SELECT CAST(ParishId AS varchar(12)) + '|' + CAST(CreatedBy AS varchar(12)) + '|' + CAST(EventId AS varchar(12)) + '|' + CAST(Audience AS varchar(3)) + '|' + CAST(Status AS varchar(3)) FROM dbo.Survey WHERE Id = $sA"
    Add-Case 'E9-11' 'Add an event survey with 3 questions: ParishId and CreatedBy from the token' "201 Saved successfully.; $parishId|$adminId|$evA|1|1" "$($r.Status) $($r.Message) $row" ($r.Status -eq 201 -and $r.Message -eq 'Saved successfully.' -and $row -eq "$parishId|$adminId|$evA|1|1")

    $r = Invoke-Api 'POST' 'Survey' 'SaveSurvey' '' (Survey-Body $titleA.ToUpper() $evA 1 1 (Std-Questions)) $adminToken
    Add-Case 'E9-12' 'The same title in another letter case (same audience)' '409 A survey with this title already exists.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'A survey with this title already exists.')

    $evalQuestions = @((Question-Body 'How Did The Event Go?' 2 $true @((Option-Body 'Well'), (Option-Body 'Badly'))), (Question-Body 'What Should We Change?' 1 $true))
    $r = Invoke-Api 'POST' 'Survey' 'SaveSurvey' '' (Survey-Body $titleA $null 3 1 $evalQuestions) $adminToken
    $sEval = [int]$r.Data
    Add-Case 'E9-13' 'The same title for the Staff audience is allowed (a default staff survey, no event)' '201' "$($r.Status) $($r.Message)" ($r.Status -eq 201 -and $sEval -gt 0 -and $sEval -ne $sA)

    $titleDef = "$prefix Default Survey"
    $r = Invoke-Api 'POST' 'Survey' 'SaveSurvey' '' (Survey-Body $titleDef $null 1 2 @((Question-Body 'Would You Come Again?' 2 $true @((Option-Body 'Yes'), (Option-Body 'No'))), (Question-Body 'Tell Us More' 1 $false))) $adminToken
    $sDef = [int]$r.Data
    Add-Case 'E9-14' 'Add a default survey of the parish (no event), Published' '201' "$($r.Status) $($r.Message)" ($r.Status -eq 201 -and $sDef -gt 0)

    $r = Invoke-Api 'POST' 'Survey' 'SaveSurvey' '' (Survey-Body "$prefix Draft One" $evA 1 1 @((Question-Body 'Draft Question' 1 $true))) $adminToken
    $sDraft = [int]$r.Data
    $r = Invoke-Api 'POST' 'Survey' 'SaveSurvey' '' (Survey-Body "$prefix Closing" $evA 1 2 @((Question-Body 'Closing Question' 1 $true))) $adminToken
    $sClosed = [int]$r.Data
    $r = Invoke-Api 'PUT' 'Survey' 'SetSurveyStatus' "id=$sClosed&status=3" $null $adminToken
    Add-Case 'E9-15' 'A draft survey and a survey that is Published then Closed (fixtures for the participant cases)' 'ids > 0; the status call answers 200' "draft=$sDraft closed=$sClosed status=$($r.Status)" ($sDraft -gt 0 -and $sClosed -gt 0 -and $r.Status -eq 200)

    $manyQuestions = @(1..51 | ForEach-Object { Question-Body "Question $_" 1 $true })
    $dupOptions = @((Question-Body 'Duplicate Options' 2 $true @((Option-Body 'Same'), (Option-Body 'SAME'))))
    $bad = @(
        @('no title', (Survey-Body '' $evA 1 1 (Std-Questions))), @('title 101', (Survey-Body ('t' * 101) $evA 1 1 (Std-Questions))), @('no questions', (Survey-Body "$prefix Bad" $evA 1 1 @())),
        @('51 questions', (Survey-Body "$prefix Bad" $evA 1 1 $manyQuestions)), @('choice with one option', (Survey-Body "$prefix Bad" $evA 1 1 @((Question-Body 'One' 2 $true @((Option-Body 'Only')))))),
        @('choice with 21 options', (Survey-Body "$prefix Bad" $evA 1 1 @((Question-Body 'Many' 2 $true @(1..21 | ForEach-Object { Option-Body "Option $_" }))))),
        @('question type 9', (Survey-Body "$prefix Bad" $evA 1 1 @((Question-Body 'Odd' 9 $true)))), @('question text 201', (Survey-Body "$prefix Bad" $evA 1 1 @((Question-Body ('q' * 201) 1 $true)))),
        @('no question text', (Survey-Body "$prefix Bad" $evA 1 1 @((Question-Body '' 1 $true)))), @('audience 2 (Donors)', (Survey-Body "$prefix Bad" $evA 2 1 (Std-Questions))), @('status 9', (Survey-Body "$prefix Bad" $evA 1 9 (Std-Questions))),
        @('option text 101', (Survey-Body "$prefix Bad" $evA 1 1 @((Question-Body 'Long Option' 2 $true @((Option-Body ('o' * 101)), (Option-Body 'Fine'))))))
    )
    $badStatus = @($bad | ForEach-Object { "$($_[0])=$((Invoke-Api 'POST' 'Survey' 'SaveSurvey' '' $_[1] $adminToken).Status)" })
    Add-Case 'E9-16' 'Invalid survey forms' 'all 400' ($badStatus -join ' ') (@($badStatus | Where-Object { $_ -notlike '*=400' }).Count -eq 0)
    $r = Invoke-Api 'POST' 'Survey' 'SaveSurvey' '' (Survey-Body "$prefix Dup Option" $evA 1 1 $dupOptions) $adminToken
    Add-Case 'E9-17' 'The same option twice in a question (any letter case)' '400, 409 or 422 This option already exists.' "$($r.Status) $($r.Message)" ($r.Status -in 400, 409, 422 -and ($r.Status -eq 400 -or $r.Message -eq 'This option already exists.'))
    $r = Invoke-Api 'POST' 'Survey' 'SaveSurvey' '' (Survey-Body "$prefix Other Event" $evD 1 1 (Std-Questions)) $adminToken
    Add-Case 'E9-18' 'An event of another parish' '422 The selected event is not valid.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The selected event is not valid.')

    $r = Invoke-Api 'GET' 'Survey' 'GetSurveyById' "id=$sA" $null $adminToken
    $detail = $r.Data.survey
    $q = @($detail.questions)
    $rowNames = Names-Of $detail
    $want = 'id', 'title', 'eventId', 'eventName', 'audience', 'status', 'hasImage', 'questionCount', 'responseCount', 'createdAt', 'isLocked', 'questions'
    $r2 = Invoke-Api 'GET' 'Survey' 'GetSurveyById' "id=$sA" $null $admin2Token
    Add-Case 'E9-19' 'View a survey: the fields the frontend reads, the questions in order with their options; another parish 404' "200; $($want -join ', '); 3 questions; 404" "$($r.Status) q=$($q.Count) options=$(@($q[0].options).Count),$(@($q[1].options).Count),$(@($q[2].options).Count) locked=$($detail.isLocked) event=$($detail.eventName); $($r2.Status)" ($r.Status -eq 200 -and @($want | Where-Object { $rowNames -notcontains $_ }).Count -eq 0 -and $q.Count -eq 3 -and $q[0].text -eq 'How Was The Event?' -and @($q[0].options).Count -eq 3 -and @($q[1].options).Count -eq 3 -and $q[2].questionType -eq 1 -and $detail.isLocked -eq $false -and $detail.eventName -eq "$prefix A" -and $r2.Status -eq 404)
    $q1 = [int]$q[0].id; $q2 = [int]$q[1].id; $q3 = [int]$q[2].id
    $q1Options = @($q[0].options | ForEach-Object { [int]$_.id }); $q2Options = @($q[1].options | ForEach-Object { [int]$_.id })

    $r = Invoke-Api 'GET' 'Survey' 'GetSurveys' 'eventScope=1&audience=1&pageNumber=1&pageSize=20' $null $adminToken
    $ids1 = @($r.Data.items | ForEach-Object { [int]$_.id })
    $rowA = @($r.Data.items | Where-Object { $_.id -eq $sA })[0]
    $listNames = Names-Of $rowA
    $wantRow = 'id', 'title', 'eventId', 'eventName', 'audience', 'status', 'hasImage', 'questionCount', 'responseCount', 'createdAt'
    Add-Case 'E9-20' 'Event Surveys tab: the event surveys of the parish only (not the default, not the staff survey)' "200; has survey A, draft and closing; not default or staff; row has the fields; questionCount 3, responseCount 0" "$($r.Status) total=$($r.Data.totalCount) ids=$($ids1 -join ',') q=$($rowA.questionCount) r=$($rowA.responseCount)" ($r.Status -eq 200 -and $ids1 -contains $sA -and $ids1 -contains $sDraft -and $ids1 -contains $sClosed -and $ids1 -notcontains $sDef -and $ids1 -notcontains $sEval -and @($wantRow | Where-Object { $listNames -notcontains $_ }).Count -eq 0 -and $rowA.questionCount -eq 3 -and $rowA.responseCount -eq 0 -and $r.Data.totalCount -eq 3)
    $r = Invoke-Api 'GET' 'Survey' 'GetSurveys' 'eventScope=2&audience=1&pageNumber=1&pageSize=20' $null $adminToken
    $r2 = Invoke-Api 'GET' 'Survey' 'GetSurveys' 'eventScope=2&audience=3&pageNumber=1&pageSize=20' $null $adminToken
    $r3 = Invoke-Api 'GET' 'Survey' 'GetSurveys' 'eventScope=1&audience=1&pageNumber=1&pageSize=20' $null $admin2Token
    Add-Case 'E9-21' 'Default Surveys tab (participants and staff audiences); another parish sees none of them' '200; default survey in the first, staff survey in the second; 0 rows for parish B' "$($r.Status) $(@($r.Data.items | ForEach-Object { $_.id }) -join ',') / $(@($r2.Data.items | ForEach-Object { $_.id }) -join ',') / b=$($r3.Data.totalCount)" ($r.Status -eq 200 -and @($r.Data.items | Where-Object { $_.id -eq $sDef }).Count -eq 1 -and @($r.Data.items | Where-Object { $_.id -eq $sA }).Count -eq 0 -and @($r2.Data.items | Where-Object { $_.id -eq $sEval }).Count -eq 1 -and $r3.Data.totalCount -eq 0)
    $r = Invoke-Api 'GET' 'Survey' 'GetSurveys' "eventScope=1&audience=1&eventId=$evA&pageNumber=1&pageSize=2&search=$($prefix.Substring(0, 8))" $null $adminToken
    $r2 = Invoke-Api 'GET' 'Survey' 'GetSurveys' "eventScope=1&audience=1&eventId=$evB&pageNumber=1&pageSize=20" $null $adminToken
    $r3 = Invoke-Api 'GET' 'Survey' 'GetSurveys' "eventScope=1&audience=1&pageNumber=1&pageSize=20&search=$prefix%20Feed" $null $adminToken
    Add-Case 'E9-22' 'Paging, search by title prefix and the event filter' '200; page of 2 with total 3; event B none; search finds survey A only' "$($r.Status) items=$(@($r.Data.items).Count) total=$($r.Data.totalCount); b=$($r2.Data.totalCount); search=$(@($r3.Data.items | ForEach-Object { $_.id }) -join ',')" ($r.Status -eq 200 -and @($r.Data.items).Count -eq 2 -and $r.Data.totalCount -eq 3 -and $r2.Data.totalCount -eq 0 -and @($r3.Data.items).Count -eq 1 -and $r3.Data.items[0].id -eq $sA)
    $badList = @(@('page size 101', 'eventScope=1&pageNumber=1&pageSize=101'), @('page 0', 'eventScope=1&pageNumber=0&pageSize=10'), @('scope 3', 'eventScope=3&pageNumber=1&pageSize=10'), @('audience 2', 'eventScope=1&audience=2&pageNumber=1&pageSize=10'), @('search 101', "eventScope=1&pageNumber=1&pageSize=10&search=$('s' * 101)"))
    $badListStatus = @($badList | ForEach-Object { "$($_[0])=$((Invoke-Api 'GET' 'Survey' 'GetSurveys' $_[1] $null $adminToken).Status)" })
    Add-Case 'E9-23' 'Invalid list queries' 'all 400' ($badListStatus -join ' ') (@($badListStatus | Where-Object { $_ -notlike '*=400' }).Count -eq 0)

    $updQuestions = @((Question-Body 'How Was The Event Overall?' 2 $true @((Option-Body 'Excellent' $q1Options[0]), (Option-Body 'Good' $q1Options[1]), (Option-Body 'Poor' $q1Options[2])) $q1), (Question-Body 'Which Parts Did You Join?' 3 $false @((Option-Body 'Talks' $q2Options[0]), (Option-Body 'Workshops' $q2Options[1])) $q2), (Question-Body 'Any Comments?' 1 $true @() $q3), (Question-Body 'Would You Recommend Us?' 1 $false))
    $r = Invoke-Api 'PUT' 'Survey' 'UpdateSurvey' "id=$sA" (Survey-Body $titleA $evA 1 1 $updQuestions) $adminToken
    $after = (Invoke-Api 'GET' 'Survey' 'GetSurveyById' "id=$sA" $null $adminToken).Data.survey
    $by = Get-Scalar "SELECT CAST(UpdatedBy AS varchar(12)) FROM dbo.Survey WHERE Id = $sA"
    Add-Case 'E9-24' 'Update before any answer: retext, drop an option, add a question; UpdatedBy the signed-in user' "200 Updated successfully.; 4 questions; 2 options on Q2; $adminId" "$($r.Status) $($r.Message) q=$(@($after.questions).Count) q2opts=$(@($after.questions[1].options).Count) text=$($after.questions[0].text) by=$by" ($r.Status -eq 200 -and $r.Message -eq 'Updated successfully.' -and @($after.questions).Count -eq 4 -and @($after.questions[1].options).Count -eq 2 -and $after.questions[0].text -eq 'How Was The Event Overall?' -and $by -eq $adminId)
    $r = Invoke-Api 'PUT' 'Survey' 'UpdateSurvey' "id=$sA" (Survey-Body $titleDef $evA 1 1 $updQuestions) $adminToken
    $r2 = Invoke-Api 'PUT' 'Survey' 'UpdateSurvey' "id=$sA" (Survey-Body $titleA $evD 1 1 $updQuestions) $adminToken
    $r3 = Invoke-Api 'PUT' 'Survey' 'UpdateSurvey' "id=$sA" (Survey-Body $titleA $evA 1 1 $updQuestions) $admin2Token
    $r4 = Invoke-Api 'PUT' 'Survey' 'UpdateSurvey' 'id=999999999' (Survey-Body $titleA $evA 1 1 $updQuestions) $adminToken
    Add-Case 'E9-25' 'Update to a title in use (409), to an event of another parish (422), by another parish (404), an unknown id (404)' '409, 422, 404, 404' "$($r.Status) $($r.Message) | $($r2.Status) | $($r3.Status) | $($r4.Status)" ($r.Status -eq 409 -and $r.Message -eq 'A survey with this title already exists.' -and $r2.Status -eq 422 -and $r3.Status -eq 404 -and $r4.Status -eq 404)
    $badUpdate = Invoke-Api 'PUT' 'Survey' 'UpdateSurvey' "id=$sA" (Survey-Body '' $evA 1 1 $updQuestions) $adminToken
    Add-Case 'E9-26' 'Update with an invalid form' '400' "$($badUpdate.Status)" ($badUpdate.Status -eq 400)

    $r = Invoke-Api 'PUT' 'Survey' 'SetSurveyStatus' "id=$sA&status=2" $null $adminToken
    $stat = Get-Scalar "SELECT CAST(Status AS varchar(3)) FROM dbo.Survey WHERE Id = $sA"
    $r2 = Invoke-Api 'PUT' 'Survey' 'SetSurveyStatus' "id=$sA&status=9" $null $adminToken
    $r3 = Invoke-Api 'PUT' 'Survey' 'SetSurveyStatus' "id=$sA&status=2" $null $admin2Token
    $r4 = Invoke-Api 'PUT' 'Survey' 'SetSurveyStatus' 'id=999999999&status=2' $null $adminToken
    Add-Case 'E9-27' 'Set the status: Published; status 9 is invalid; another parish and an unknown survey 404' '200 Updated successfully. stored 2; 400; 404; 404' "$($r.Status) $($r.Message) stored=$stat | $($r2.Status) | $($r3.Status) | $($r4.Status)" ($r.Status -eq 200 -and $r.Message -eq 'Updated successfully.' -and $stat -eq '2' -and $r2.Status -eq 400 -and $r3.Status -eq 404 -and $r4.Status -eq 404)
    #endregion

    #region Cover image
    $png = New-ImageBytes 'png' 200; $jpg = New-ImageBytes 'jpg' 300
    $r = Upload-Image $sA 'cover.png' $png $adminToken
    $file1 = Get-Scalar "SELECT ImageFile FROM dbo.Survey WHERE Id = $sA"
    $g = Invoke-Api 'GET' 'Survey' 'GetSurveyImage' "id=$sA" $null $adminToken
    Add-Case 'E9-30' 'Upload a PNG: stored under a server-chosen name; the download returns the same bytes as image/png' '200 Saved successfully.; file stored; 200 image/png same bytes' "$($r.Status) $($r.Message) file=$file1; $($g.Status) $($g.ContentType) $($g.Bytes.Length) bytes" ($r.Status -eq 200 -and $r.Message -eq 'Saved successfully.' -and $file1 -ne '' -and $file1 -ne 'cover.png' -and $g.Status -eq 200 -and $g.ContentType -eq 'image/png' -and $g.Bytes.Length -eq 200 -and [Convert]::ToBase64String($g.Bytes) -eq [Convert]::ToBase64String($png))
    $r = Upload-Image $sA 'cover.jpg' $jpg $adminToken
    $file2 = Get-Scalar "SELECT ImageFile FROM dbo.Survey WHERE Id = $sA"
    $g = Invoke-Api 'GET' 'Survey' 'GetSurveyImage' "id=$sA" $null $adminToken
    $row = (Invoke-Api 'GET' 'Survey' 'GetSurveyById' "id=$sA" $null $adminToken).Data.survey
    Add-Case 'E9-31' 'Replace with a JPEG: another file name, the download is image/jpeg, hasImage true' '200; new file name; 200 image/jpeg; hasImage' "$($r.Status) file=$file2; $($g.Status) $($g.ContentType) hasImage=$($row.hasImage)" ($r.Status -eq 200 -and $file2 -ne $file1 -and $g.Status -eq 200 -and $g.ContentType -eq 'image/jpeg' -and $g.Bytes.Length -eq 300 -and $row.hasImage -eq $true)
    $txt = [Text.Encoding]::UTF8.GetBytes('this is not an image')
    $badImg = @(@('text bytes named .png', (Upload-Image $sA 'fake.png' $txt $adminToken)), @('GIF name', (Upload-Image $sA 'a.gif' $png $adminToken)), @('1 MB + 1', (Upload-Image $sA 'big.png' (New-ImageBytes 'png' 1048577) $adminToken)),
                @('name 101 characters', (Upload-Image $sA (('n' * 97) + '.png') $png $adminToken)), @('no file', (Invoke-Api 'POST' 'Survey' 'UploadSurveyImage' "id=$sA" $null $adminToken (New-Multipart @(@{ Part = 'other'; Name = 'a.png'; Bytes = $png })))))
    Add-Case 'E9-32' 'Refused images: wrong content, wrong type, over 1 MB, name over 100, no file part' 'all 400' (($badImg | ForEach-Object { "$($_[0])=$($_[1].Status)" }) -join ' ') (@($badImg | Where-Object { $_[1].Status -ne 400 }).Count -eq 0)
    $same = Get-Scalar "SELECT ImageFile FROM dbo.Survey WHERE Id = $sA"
    $r2 = Upload-Image $sA 'a.png' $png $admin2Token
    $r3 = Invoke-Api 'GET' 'Survey' 'GetSurveyImage' "id=$sA" $null $admin2Token
    $r4 = Invoke-Api 'GET' 'Survey' 'GetSurveyImage' "id=$sDef" $null $adminToken
    $r5 = Upload-Image 999999999 'a.png' $png $adminToken
    Add-Case 'E9-33' 'After the refusals the image is unchanged; another parish: upload 404, download 404; a survey without an image 404; an unknown survey 404' 'unchanged; 404, 404, 404, 404' "same=$($same -eq $file2) $($r2.Status) $($r3.Status) $($r4.Status) $($r5.Status)" ($same -eq $file2 -and $r2.Status -eq 404 -and $r3.Status -eq 404 -and $r4.Status -eq 404 -and $r5.Status -eq 404)
    $r = Invoke-Api 'DELETE' 'Survey' 'DeleteSurveyImage' "id=$sA" $null $adminToken
    $g = Invoke-Api 'GET' 'Survey' 'GetSurveyImage' "id=$sA" $null $adminToken
    $r2 = Invoke-Api 'DELETE' 'Survey' 'DeleteSurveyImage' "id=$sA" $null $admin2Token
    Add-Case 'E9-34' 'Remove the image: 200 Deleted successfully., then the download 404; another parish 404' '200 Deleted successfully.; 404; 404' "$($r.Status) $($r.Message); $($g.Status); $($r2.Status)" ($r.Status -eq 200 -and $r.Message -eq 'Deleted successfully.' -and $g.Status -eq 404 -and $r2.Status -eq 404)
    $null = Upload-Image $sA 'cover.png' $png $adminToken
    #endregion

    #region Read Only staff user
    $roStatus = @(
        @('GetSurveys', (Invoke-Api 'GET' 'Survey' 'GetSurveys' 'eventScope=1&audience=1&pageNumber=1&pageSize=5' $null $staffToken)), @('GetSurveyById', (Invoke-Api 'GET' 'Survey' 'GetSurveyById' "id=$sA" $null $staffToken)),
        @('GetEvaluations', (Invoke-Api 'GET' 'Evaluation' 'GetEvaluations' '' $null $staffToken))
    )
    Add-Case 'E9-40' 'Read Only staff user: the reads' 'all 200' ((Statuses $roStatus) -join ' ') (All-Are $roStatus '200')
    $roWrites = @(
        @('SaveSurvey', (Invoke-Api 'POST' 'Survey' 'SaveSurvey' '' (Survey-Body "$prefix RO" $evA 1 1 (Std-Questions)) $staffToken)), @('UpdateSurvey', (Invoke-Api 'PUT' 'Survey' 'UpdateSurvey' "id=$sA" (Survey-Body $titleA $evA 1 1 $updQuestions) $staffToken)),
        @('SetSurveyStatus', (Invoke-Api 'PUT' 'Survey' 'SetSurveyStatus' "id=$sA&status=3" $null $staffToken)), @('DeleteSurvey', (Invoke-Api 'DELETE' 'Survey' 'DeleteSurvey' "id=$sDraft" $null $staffToken)),
        @('UploadSurveyImage', (Upload-Image $sA 'a.png' $png $staffToken)), @('DeleteSurveyImage', (Invoke-Api 'DELETE' 'Survey' 'DeleteSurveyImage' "id=$sA" $null $staffToken)),
        @('ShareSurvey', (Invoke-Api 'POST' 'Survey' 'ShareSurvey' "id=$sA&eventId=$evA" @{ attendeeIds = @($att1); subject = 'Subject'; message = 'Message' } $staffToken)),
        @('SaveEvaluation', (Invoke-Api 'POST' 'Evaluation' 'SaveEvaluation' "eventId=$evA" @{ surveyId = $sEval; answers = @() } $staffToken))
    )
    $stillThere = Get-Scalar "SELECT CAST(COUNT(*) AS varchar(12)) FROM dbo.Survey WHERE Id IN ($sA, $sDraft) AND IsDeleted = 0 AND Status = 2"
    Add-Case 'E9-41' 'Read Only staff user: the 8 writes are refused and change nothing' 'all 403; both surveys untouched' ((Statuses $roWrites) -join ' ') ((All-Are $roWrites '403') -and $stillThere -eq '1')
    #endregion

    #region Participant surveys (P1 has Confirmed booking B1 on event A and B4 on event B; P2 has Pending B2 and Confirmed B3 on event A)
    $r = Invoke-Api 'GET' 'ParticipantSurvey' 'GetMySurveys' "bookingId=$b1" $null $p1Token
    $items = @($r.Data.items); $itemIds = @($items | ForEach-Object { [int]$_.surveyId })
    $itemA = @($items | Where-Object { $_.surveyId -eq $sA })[0]
    Add-Case 'E9-50' 'My surveys of a Confirmed booking: the Published event survey and the default survey; not the draft, the closed, the staff survey' "200 $prefix A; has $sA and $sDef only" "$($r.Status) $($r.Data.eventName) ids=$($itemIds -join ',') answered=$($itemA.isAnswered) q=$($itemA.questionCount) image=$($itemA.hasImage)" ($r.Status -eq 200 -and $r.Data.eventName -eq "$prefix A" -and $itemIds -contains $sA -and $itemIds -contains $sDef -and $itemIds -notcontains $sDraft -and $itemIds -notcontains $sClosed -and $itemIds -notcontains $sEval -and $itemA.isAnswered -eq $false -and $itemA.questionCount -eq 4 -and $itemA.hasImage -eq $true)
    $r = Invoke-Api 'GET' 'ParticipantSurvey' 'GetMySurveys' "bookingId=$b2" $null $p2Token
    $r2 = Invoke-Api 'GET' 'ParticipantSurvey' 'GetMySurveys' "bookingId=$b1" $null $p2Token
    $r3 = Invoke-Api 'GET' 'ParticipantSurvey' 'GetMySurveys' 'bookingId=999999999' $null $p1Token
    Add-Case 'E9-51' 'A Pending booking, a booking of another participant and an unknown booking' 'all 404' "pending=$($r.Status) other=$($r2.Status) unknown=$($r3.Status)" ($r.Status -eq 404 -and $r2.Status -eq 404 -and $r3.Status -eq 404)

    $r = Invoke-Api 'GET' 'ParticipantSurvey' 'GetMySurvey' "bookingId=$b1&surveyId=$sA" $null $p1Token
    $form = $r.Data
    Add-Case 'E9-52' 'Open a survey: the questions with their options, no answers yet' '200; 4 questions; answers empty' "$($r.Status) q=$(@($form.survey.questions).Count) answers=$(@($form.answers).Count)" ($r.Status -eq 200 -and @($form.survey.questions).Count -eq 4 -and @($form.answers).Count -eq 0 -and @($form.survey.questions[0].options).Count -eq 3)
    $r2 = Invoke-Api 'GET' 'ParticipantSurvey' 'GetMySurvey' "bookingId=$b1&surveyId=$sDraft" $null $p1Token
    $r3 = Invoke-Api 'GET' 'ParticipantSurvey' 'GetMySurvey' "bookingId=$b1&surveyId=$sEval" $null $p1Token
    $r4 = Invoke-Api 'GET' 'ParticipantSurvey' 'GetMySurvey' "bookingId=$b2&surveyId=$sA" $null $p2Token
    $r5 = Invoke-Api 'GET' 'ParticipantSurvey' 'GetMySurvey' "bookingId=$b4&surveyId=$sA" $null $p1Token
    Add-Case 'E9-53' 'A Draft survey, a staff survey, a Pending booking and a survey of another event are not offered' 'draft 404 or 409; staff 404; pending 404; event B 404' "draft=$($r2.Status) staff=$($r3.Status) pending=$($r4.Status) otherEvent=$($r5.Status)" ($r2.Status -in 404, 409 -and $r3.Status -eq 404 -and $r4.Status -eq 404 -and $r5.Status -eq 404)

    $g = Invoke-Api 'GET' 'ParticipantSurvey' 'GetMySurveyImage' "bookingId=$b1&surveyId=$sA" $null $p1Token
    $g2 = Invoke-Api 'GET' 'ParticipantSurvey' 'GetMySurveyImage' "bookingId=$b1&surveyId=$sDef" $null $p1Token
    $g3 = Invoke-Api 'GET' 'ParticipantSurvey' 'GetMySurveyImage' "bookingId=$b1&surveyId=$sA" $null $p2Token
    $g4 = Invoke-Api 'GET' 'ParticipantSurvey' 'GetMySurveyImage' "bookingId=$b2&surveyId=$sA" $null $p2Token
    Add-Case 'E9-54' 'The survey image through the participant: the file; a survey without image 404; another participant''s booking 404; a Pending booking 404' '200 image/png 200 bytes; 404; 404; 404' "$($g.Status) $($g.ContentType) $($g.Bytes.Length); $($g2.Status); $($g3.Status); $($g4.Status)" ($g.Status -eq 200 -and $g.ContentType -eq 'image/png' -and $g.Bytes.Length -eq 200 -and $g2.Status -eq 404 -and $g3.Status -eq 404 -and $g4.Status -eq 404)

    $r1 = Invoke-Api 'POST' 'ParticipantSurvey' 'SaveMySurvey' "bookingId=$b1&surveyId=$sA" @{ answers = @((Answer-Body $q2 @($q2Options[0]))) } $p1Token
    $r2 = Invoke-Api 'POST' 'ParticipantSurvey' 'SaveMySurvey' "bookingId=$b1&surveyId=$sA" @{ answers = @((Answer-Body $q1 @($q1Options[0], $q1Options[1])), (Answer-Body $q3 @() 'Fine')) } $p1Token
    $r3 = Invoke-Api 'POST' 'ParticipantSurvey' 'SaveMySurvey' "bookingId=$b1&surveyId=$sA" @{ answers = @((Answer-Body $q1 @($q2Options[0])), (Answer-Body $q3 @() 'Fine')) } $p1Token
    $r4 = Invoke-Api 'POST' 'ParticipantSurvey' 'SaveMySurvey' "bookingId=$b1&surveyId=$sA" @{ answers = @((Answer-Body $q1 @($q1Options[0])), (Answer-Body $q3 @() ('x' * 1001))) } $p1Token
    $none = Get-Scalar "SELECT CAST(COUNT(*) AS varchar(12)) FROM dbo.SurveyResponse WHERE SurveyId = $sA"
    Add-Case 'E9-55' 'Refused answers: a required question missing, two options on a single choice, an option of another question, a text over 1000' '422 Answer every required question.; 422 An answer is not one of the allowed options. (twice); 400; nothing stored' "$($r1.Status) $($r1.Message) | $($r2.Status) $($r2.Message) | $($r3.Status) | $($r4.Status) stored=$none" ($r1.Status -eq 422 -and $r1.Message -eq 'Answer every required question.' -and $r2.Status -eq 422 -and $r2.Message -eq 'An answer is not one of the allowed options.' -and $r3.Status -eq 422 -and $r4.Status -eq 400 -and $none -eq '0')
    $r = Invoke-Api 'POST' 'ParticipantSurvey' 'SaveMySurvey' "bookingId=$b1&surveyId=$sA" @{ answers = @((Answer-Body $q1 @($q1Options[0])), (Answer-Body $q2 @($q2Options[0], $q2Options[1])), (Answer-Body $q3 @() 'A very good event.')) } $p1Token
    $row = Get-Scalar "SELECT CAST(r.RespondentType AS varchar(3)) + '|' + CAST(r.RespondentId AS varchar(12)) + '|' + r.RespondentName + '|' + CAST(r.EventId AS varchar(12)) + '|' + CAST((SELECT COUNT(*) FROM dbo.SurveyAnswer WHERE ResponseId = r.Id) AS varchar(12)) FROM dbo.SurveyResponse AS r WHERE r.SurveyId = $sA"
    Add-Case 'E9-56' 'Answer the survey: the respondent is the participant of the token (type 1), 4 answer rows (one per chosen option, one text)' "201 Saved successfully.; 1|$p1|Paul One|$evA|4" "$($r.Status) $($r.Message) $row" ($r.Status -eq 201 -and $r.Message -eq 'Saved successfully.' -and $row -eq "1|$p1|Paul One|$evA|4")
    $r = Invoke-Api 'POST' 'ParticipantSurvey' 'SaveMySurvey' "bookingId=$b1&surveyId=$sA" @{ answers = @((Answer-Body $q1 @($q1Options[1])), (Answer-Body $q3 @() 'Again')) } $p1Token
    Add-Case 'E9-57' 'A second answer to the same survey' '409 You have already answered this survey.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'You have already answered this survey.')
    $r = Invoke-Api 'GET' 'ParticipantSurvey' 'GetMySurvey' "bookingId=$b1&surveyId=$sA" $null $p1Token
    $list = Invoke-Api 'GET' 'ParticipantSurvey' 'GetMySurveys' "bookingId=$b1" $null $p1Token
    $itemA = @($list.Data.items | Where-Object { $_.surveyId -eq $sA })[0]
    Add-Case 'E9-58' 'After answering: the form shows the answers (read only) and the list marks it answered' '200; 4 answer rows of 3 questions; isAnswered true' "$($r.Status) answers=$(@($r.Data.answers).Count) answered=$($itemA.isAnswered) at=$($itemA.answeredAt)" ($r.Status -eq 200 -and @($r.Data.answers).Count -eq 3 -and $itemA.isAnswered -eq $true -and $null -ne $itemA.answeredAt)
    $r = Invoke-Api 'POST' 'ParticipantSurvey' 'SaveMySurvey' "bookingId=$b1&surveyId=$sClosed" @{ answers = @((Answer-Body ([int](Get-Scalar "SELECT TOP (1) Id FROM dbo.SurveyQuestion WHERE SurveyId = $sClosed")) @() 'Late')) } $p1Token
    $r2 = Invoke-Api 'POST' 'ParticipantSurvey' 'SaveMySurvey' "bookingId=$b1&surveyId=$sDraft" @{ answers = @((Answer-Body ([int](Get-Scalar "SELECT TOP (1) Id FROM dbo.SurveyQuestion WHERE SurveyId = $sDraft")) @() 'Early')) } $p1Token
    Add-Case 'E9-59' 'Answer a Closed survey and a Draft survey' '409 This survey is not open for answers. for both' "closed=$($r.Status) $($r.Message) | draft=$($r2.Status) $($r2.Message)" ($r.Status -eq 409 -and $r.Message -eq 'This survey is not open for answers.' -and $r2.Status -eq 409 -and $r2.Message -eq 'This survey is not open for answers.')
    $r = Invoke-Api 'POST' 'ParticipantSurvey' 'SaveMySurvey' "bookingId=$b2&surveyId=$sA" @{ answers = @((Answer-Body $q3 @() 'Pending')) } $p2Token
    $r2 = Invoke-Api 'POST' 'ParticipantSurvey' 'SaveMySurvey' "bookingId=$b1&surveyId=$sA" @{ answers = @((Answer-Body $q3 @() 'Not mine')) } $p2Token
    $r3 = Invoke-Api 'POST' 'ParticipantSurvey' 'SaveMySurvey' "bookingId=$b1&surveyId=$sEval" @{ answers = @() } $p1Token
    Add-Case 'E9-60' 'Answer with a Pending booking, with another participant''s booking, and a staff survey' 'all 404' "pending=$($r.Status) other=$($r2.Status) staff=$($r3.Status)" ($r.Status -eq 404 -and $r2.Status -eq 404 -and $r3.Status -eq 404)
    $dq1 = [int](Get-Scalar "SELECT TOP (1) Id FROM dbo.SurveyQuestion WHERE SurveyId = $sDef AND QuestionType = 2")
    $dOpts = @((Get-Scalar "SELECT TOP (1) Id FROM dbo.SurveyOption WHERE QuestionId = $dq1 ORDER BY SortOrder") | ForEach-Object { [int]$_ })
    $ra = Invoke-Api 'POST' 'ParticipantSurvey' 'SaveMySurvey' "bookingId=$b1&surveyId=$sDef" @{ answers = @((Answer-Body $dq1 $dOpts)) } $p1Token
    $rb = Invoke-Api 'POST' 'ParticipantSurvey' 'SaveMySurvey' "bookingId=$b4&surveyId=$sDef" @{ answers = @((Answer-Body $dq1 $dOpts)) } $p1Token
    $rc = Invoke-Api 'POST' 'ParticipantSurvey' 'SaveMySurvey' "bookingId=$b3&surveyId=$sDef" @{ answers = @((Answer-Body $dq1 $dOpts)) } $p2Token
    $rd = Invoke-Api 'POST' 'ParticipantSurvey' 'SaveMySurvey' "bookingId=$b1&surveyId=$sDef" @{ answers = @((Answer-Body $dq1 $dOpts)) } $p1Token
    Add-Case 'E9-61' 'A default survey is answered once per event: P1 for event A and for event B, P2 for event A; P1 again for event A is refused' '201, 201, 201, 409' "$($ra.Status) $($rb.Status) $($rc.Status) $($rd.Status)" ($ra.Status -eq 201 -and $rb.Status -eq 201 -and $rc.Status -eq 201 -and $rd.Status -eq 409)
    #endregion

    #region Results
    $r = Invoke-Api 'GET' 'Survey' 'GetSurveyResults' "id=$sA" $null $adminToken
    $rq = @($r.Data.questions)
    $counts1 = @($rq[0].options | ForEach-Object { [int]$_.count }) -join ','
    $counts2 = @($rq[1].options | ForEach-Object { [int]$_.count }) -join ','
    Add-Case 'E9-70' 'Results of the event survey: 1 response; counts per option; 4 questions' '200; responseCount 1; Q1 1,0,0; Q2 1,1; Q4 answerCount 0' "$($r.Status) responses=$($r.Data.responseCount) q=$($rq.Count) q1=$counts1 q2=$counts2 q1answers=$($rq[0].answerCount) q4=$($rq[3].answerCount)" ($r.Status -eq 200 -and $r.Data.responseCount -eq 1 -and $rq.Count -eq 4 -and $counts1 -eq '1,0,0' -and $counts2 -eq '1,1' -and $rq[3].answerCount -eq 0)
    $r = Invoke-Api 'GET' 'Survey' 'GetSurveyResults' "id=$sDef" $null $adminToken
    $r2 = Invoke-Api 'GET' 'Survey' 'GetSurveyResults' "id=$sDef&eventId=$evA" $null $adminToken
    $r3 = Invoke-Api 'GET' 'Survey' 'GetSurveyResults' "id=$sDef&eventId=$evB" $null $adminToken
    $r4 = Invoke-Api 'GET' 'Survey' 'GetSurveyResults' "id=$sA" $null $admin2Token
    $r5 = Invoke-Api 'GET' 'Survey' 'GetSurveyResults' 'id=999999999' $null $adminToken
    Add-Case 'E9-71' 'A default survey: all events 3 responses, event A 2, event B 1; another parish and an unknown survey 404' '200 3; 200 2; 200 1; 404; 404' "$($r.Status) $($r.Data.responseCount); $($r2.Status) $($r2.Data.responseCount); $($r3.Status) $($r3.Data.responseCount); $($r4.Status); $($r5.Status)" ($r.Status -eq 200 -and $r.Data.responseCount -eq 3 -and $r2.Data.responseCount -eq 2 -and $r3.Data.responseCount -eq 1 -and $r4.Status -eq 404 -and $r5.Status -eq 404)
    $r = Invoke-Api 'GET' 'Survey' 'GetSurveyTextAnswers' "id=$sA&questionId=$q3&pageNumber=1&pageSize=10" $null $adminToken
    $r2 = Invoke-Api 'GET' 'Survey' 'GetSurveyTextAnswers' "id=$sA&questionId=$q3&pageNumber=1&pageSize=0" $null $adminToken
    $r3 = Invoke-Api 'GET' 'Survey' 'GetSurveyTextAnswers' "id=$sA&questionId=$q3&pageNumber=1&pageSize=10" $null $admin2Token
    Add-Case 'E9-72' 'Text answers of a question, paged: the answer text; page size 0 is 400; another parish 404 or an empty page' '200 total 1 "A very good event."; 400; 404 or total 0' "$($r.Status) total=$($r.Data.totalCount) text=$($r.Data.items[0].answerText); $($r2.Status); $($r3.Status) total=$($r3.Data.totalCount)" ($r.Status -eq 200 -and $r.Data.totalCount -eq 1 -and $r.Data.items[0].answerText -eq 'A very good event.' -and $r2.Status -eq 400 -and ($r3.Status -eq 404 -or $r3.Data.totalCount -eq 0))
    $r = Invoke-Api 'GET' 'Survey' 'GetSurveyRespondents' "id=$sDef&pageNumber=1&pageSize=10&sortBy=name" $null $adminToken
    $r2 = Invoke-Api 'GET' 'Survey' 'GetSurveyRespondents' "id=$sDef&eventId=$evB&pageNumber=1&pageSize=10" $null $adminToken
    $names = @($r.Data.items | ForEach-Object { $_.name })
    $r3 = Invoke-Api 'GET' 'Survey' 'GetSurveyRespondents' "id=$sA&pageNumber=1&pageSize=10" $null $admin2Token
    Add-Case 'E9-73' 'Respondents of a default survey sorted by name, filtered by event; another parish' "200 Paul One, Paul One, Peter Two with e-mail and event name; event B 1 row; 404 or empty" "$($r.Status) $($names -join ', ') email=$($r.Data.items[0].email) event=$($r.Data.items[0].eventName); b=$($r2.Data.totalCount); other=$($r3.Status)" ($r.Status -eq 200 -and $r.Data.totalCount -eq 3 -and $names[0] -eq 'Paul One' -and $names[2] -eq 'Peter Two' -and $r.Data.items[0].email -eq $mail.p1 -and $r.Data.items[0].eventName -like "$prefix*" -and $r2.Data.totalCount -eq 1 -and ($r3.Status -eq 404 -or $r3.Data.totalCount -eq 0))
    #endregion

    #region Locked survey (it has a response)
    $locked = (Invoke-Api 'GET' 'Survey' 'GetSurveyById' "id=$sA" $null $adminToken).Data.survey
    $lockedQuestions = @($locked.questions | ForEach-Object { Question-Body $_.text $_.questionType $_.isRequired @($_.options | ForEach-Object { Option-Body $_.text ([int]$_.id) }) ([int]$_.id) })
    $r1 = Invoke-Api 'PUT' 'Survey' 'UpdateSurvey' "id=$sA" (Survey-Body $titleA $evA 1 1 ($lockedQuestions | Select-Object -First 3)) $adminToken
    $r2 = Invoke-Api 'PUT' 'Survey' 'UpdateSurvey' "id=$sA" (Survey-Body $titleA $evA 1 1 (@($lockedQuestions) + (Question-Body 'One More?' 1 $false))) $adminToken
    $r3 = Invoke-Api 'PUT' 'Survey' 'UpdateSurvey' "id=$sA" (Survey-Body $titleA $evB 1 1 $lockedQuestions) $adminToken
    $r4 = Invoke-Api 'PUT' 'Survey' 'UpdateSurvey' "id=$sA" (Survey-Body "$titleA Renamed" $evA 1 3 $lockedQuestions) $adminToken
    $g = Invoke-Api 'GET' 'Survey' 'GetSurveyById' "id=$sA" $null $adminToken
    Add-Case 'E9-80' 'After a response: removing a question, adding one or moving the event is refused; only the title and status change' '409 This survey already has answers. Only the title, the image and the status can change. (x3); 200; isLocked; Closed; new title' "$($r1.Status) | $($r2.Status) | $($r3.Status) | $($r4.Status) locked=$($g.Data.survey.isLocked) status=$($g.Data.survey.status) title=$($g.Data.survey.title) $($r1.Message)" ($r1.Status -eq 409 -and $r1.Message -eq 'This survey already has answers. Only the title, the image and the status can change.' -and $r2.Status -eq 409 -and $r3.Status -eq 409 -and $r4.Status -eq 200 -and $g.Data.survey.isLocked -eq $true -and $g.Data.survey.status -eq 3 -and $g.Data.survey.title -eq "$titleA Renamed")
    $r = Invoke-Api 'POST' 'ParticipantSurvey' 'SaveMySurvey' "bookingId=$b4&surveyId=$sA" @{ answers = @((Answer-Body $q3 @() 'x')) } $p1Token
    $img = Upload-Image $sA 'again.png' $png $adminToken
    Add-Case 'E9-81' 'A Closed survey takes no answer (404 for another event); the image can still be changed after a response' 'event B booking 404; image upload 200' "$($r.Status) image=$($img.Status)" ($r.Status -eq 404 -and $img.Status -eq 200)
    $null = Invoke-Api 'PUT' 'Survey' 'SetSurveyStatus' "id=$sA&status=2" $null $adminToken
    #endregion

    #region Share with attendees
    $shareBody = @{ attendeeIds = @($att1, $att2); subject = 'Please Tell Us How It Went'; message = 'We would value your feedback.' }
    $r = Invoke-Api 'POST' 'Survey' 'ShareSurvey' "id=$sA&eventId=$evA" $shareBody $adminToken
    $row = Get-Scalar "SELECT CAST(COUNT(*) AS varchar(12)) + '|' + MIN(Email) + '|' + CAST(MIN(Status) AS varchar(3)) + '|' + MIN(Subject) FROM Event.SurveyInvitation WHERE SurveyId = $sA AND EventId = $evA"
    Add-Case 'E9-90' 'Share with 2 attendees, one without an e-mail address: 1 recorded Not Sent, the address read from the attendee row' "200 Saved successfully. recorded 1 Not Sent; 1|$($mail.p1)|1|Please Tell Us How It Went" "$($r.Status) $($r.Message) recorded=$($r.Data.recorded) $($r.Data.status); $row" ($r.Status -eq 200 -and $r.Message -eq 'Saved successfully.' -and $r.Data.recorded -eq 1 -and $r.Data.status -eq 'Not Sent' -and $row -eq "1|$($mail.p1)|1|Please Tell Us How It Went")
    $r = Invoke-Api 'POST' 'Survey' 'ShareSurvey' "id=$sA&eventId=$evA" @{ attendeeIds = @($att2); subject = 'Subject'; message = 'Message' } $adminToken
    Add-Case 'E9-91' 'Share with only an attendee that has no e-mail address (the -3 path)' '422 None of the selected attendees has an email address.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'None of the selected attendees has an email address.')
    $r = Invoke-Api 'POST' 'Survey' 'ShareSurvey' "id=$sA&eventId=$evA" @{ attendeeIds = @($att1, $att3); subject = 'Subject'; message = 'Message' } $adminToken
    $count = Get-Scalar "SELECT CAST(COUNT(*) AS varchar(12)) FROM Event.SurveyInvitation WHERE SurveyId = $sA"
    Add-Case 'E9-92' 'Share with an attendee of another event: nothing recorded' '422 The selected attendees must belong to this event.; 1 row' "$($r.Status) $($r.Message) rows=$count" ($r.Status -eq 422 -and $r.Message -eq 'The selected attendees must belong to this event.' -and $count -eq '1')
    $r = Invoke-Api 'POST' 'Survey' 'ShareSurvey' "id=$sDraft&eventId=$evA" $shareBody $adminToken
    $r2 = Invoke-Api 'POST' 'Survey' 'ShareSurvey' "id=$sEval&eventId=$evA" $shareBody $adminToken
    Add-Case 'E9-93' 'A Draft survey cannot be shared; a staff survey cannot be shared' '409 Only a published survey can be shared.; 404 or 409' "$($r.Status) $($r.Message) | $($r2.Status)" ($r.Status -eq 409 -and $r.Message -eq 'Only a published survey can be shared.' -and $r2.Status -in 404, 409)
    $badShare = @(
        @('no attendees', @{ attendeeIds = @(); subject = 'S'; message = 'M' }), @('same attendee twice', @{ attendeeIds = @($att1, $att1); subject = 'S'; message = 'M' }), @('201 attendees', @{ attendeeIds = @(1..201); subject = 'S'; message = 'M' }),
        @('no subject', @{ attendeeIds = @($att1); subject = ''; message = 'M' }), @('subject 151', @{ attendeeIds = @($att1); subject = ('s' * 151); message = 'M' }),
        @('no message', @{ attendeeIds = @($att1); subject = 'S'; message = '' }), @('message 2001', @{ attendeeIds = @($att1); subject = 'S'; message = ('m' * 2001) })
    )
    $badShareStatus = @($badShare | ForEach-Object { "$($_[0])=$((Invoke-Api 'POST' 'Survey' 'ShareSurvey' "id=$sA&eventId=$evA" $_[1] $adminToken).Status)" })
    Add-Case 'E9-94' 'Invalid share forms' 'all 400' ($badShareStatus -join ' ') (@($badShareStatus | Where-Object { $_ -notlike '*=400' }).Count -eq 0)
    $r = Invoke-Api 'POST' 'Survey' 'ShareSurvey' "id=$sA&eventId=$evA" $shareBody $admin2Token
    $r2 = Invoke-Api 'POST' 'Survey' 'ShareSurvey' "id=$sA&eventId=$evD" $shareBody $adminToken
    $r3 = Invoke-Api 'POST' 'Survey' 'ShareSurvey' 'id=999999999&eventId=1' $shareBody $adminToken
    Add-Case 'E9-95' 'Share by another parish, for an event of another parish, an unknown survey' 'all 404 (the event of another parish may be 404 or 422)' "$($r.Status) $($r2.Status) $($r3.Status)" ($r.Status -eq 404 -and $r2.Status -in 404, 422 -and $r3.Status -eq 404)
    #endregion

    #region Event evaluation (the staff survey sEval is Draft until published)
    $r = Invoke-Api 'GET' 'Evaluation' 'GetEvaluationForm' "eventId=$evA" $null $adminToken
    $r2 = Invoke-Api 'GET' 'Evaluation' 'GetEventEvaluation' "eventId=$evA" $null $adminToken
    Add-Case 'E9-100' 'No Published staff survey: the form and the results are 404' '404 No evaluation form is published for this organization.; 404' "$($r.Status) $($r.Message) | $($r2.Status)" ($r.Status -eq 404 -and $r.Message -eq 'No evaluation form is published for this organization.' -and $r2.Status -eq 404)
    $null = Invoke-Api 'PUT' 'Survey' 'SetSurveyStatus' "id=$sEval&status=2" $null $adminToken
    $r = Invoke-Api 'GET' 'Evaluation' 'GetEvaluationForm' "eventId=$evA" $null $adminToken
    $r2 = Invoke-Api 'GET' 'Evaluation' 'GetEvaluationForm' "eventId=$evD" $null $adminToken
    $r3 = Invoke-Api 'GET' 'Evaluation' 'GetEvaluationForm' "eventId=$evA" $null $admin2Token
    $eq = @($r.Data.survey.questions); $eqText = [int]$eq[1].id; $eqChoice = [int]$eq[0].id; $eqOptions = @($eq[0].options | ForEach-Object { [int]$_.id })
    Add-Case 'E9-101' 'The evaluation form: the newest Published staff survey of the parish with the event name and no answers; an event or a form of another parish 404' "200 $prefix A; survey $sEval; 2 questions; answers empty; 404; 404" "$($r.Status) $($r.Data.eventName) survey=$($r.Data.survey.id) q=$($eq.Count) answers=$(@($r.Data.answers).Count); $($r2.Status); $($r3.Status)" ($r.Status -eq 200 -and $r.Data.eventName -eq "$prefix A" -and $r.Data.survey.id -eq $sEval -and $eq.Count -eq 2 -and @($r.Data.answers).Count -eq 0 -and $r2.Status -eq 404 -and $r3.Status -eq 404)
    $e1 = Invoke-Api 'POST' 'Evaluation' 'SaveEvaluation' "eventId=$evA" @{ surveyId = $sEval; answers = @((Answer-Body $eqChoice @($eqOptions[0]))) } $adminToken
    $e2 = Invoke-Api 'POST' 'Evaluation' 'SaveEvaluation' "eventId=$evA" @{ surveyId = $sEval; answers = @((Answer-Body $eqChoice @($eqOptions[0], $eqOptions[1])), (Answer-Body $eqText @() 'x')) } $adminToken
    $e3 = Invoke-Api 'POST' 'Evaluation' 'SaveEvaluation' "eventId=$evA" @{ surveyId = $sEval; answers = @((Answer-Body $eqChoice @($eqOptions[0])), (Answer-Body $eqText @() ('x' * 1001))) } $adminToken
    $e4 = Invoke-Api 'POST' 'Evaluation' 'SaveEvaluation' "eventId=$evD" @{ surveyId = $sEval; answers = @((Answer-Body $eqChoice @($eqOptions[0])), (Answer-Body $eqText @() 'x')) } $adminToken
    $e5 = Invoke-Api 'POST' 'Evaluation' 'SaveEvaluation' "eventId=$evA" @{ surveyId = $sDef; answers = @((Answer-Body $dq1 $dOpts)) } $adminToken
    Add-Case 'E9-102' 'Evaluation refused: a required question missing, two options on a single choice, text over 1000, an event of another parish, a participant survey' '422; 422; 400; 404; 404 or 409 or 422' "$($e1.Status) $($e1.Message) | $($e2.Status) | $($e3.Status) | $($e4.Status) | $($e5.Status)" ($e1.Status -eq 422 -and $e1.Message -eq 'Answer every required question.' -and $e2.Status -eq 422 -and $e3.Status -eq 400 -and $e4.Status -eq 404 -and $e5.Status -in 404, 409, 422)
    $r = Invoke-Api 'POST' 'Evaluation' 'SaveEvaluation' "eventId=$evA" @{ surveyId = $sEval; answers = @((Answer-Body $eqChoice @($eqOptions[0])), (Answer-Body $eqText @() 'More signage please.')) } $adminToken
    $row = Get-Scalar "SELECT CAST(RespondentType AS varchar(3)) + '|' + CAST(RespondentId AS varchar(12)) + '|' + CAST(EventId AS varchar(12)) FROM dbo.SurveyResponse WHERE SurveyId = $sEval"
    Add-Case 'E9-103' 'Save the evaluation: the respondent is the signed-in staff user (type 3)' "200 Saved successfully.; 3|$adminId|$evA" "$($r.Status) $($r.Message) $row" ($r.Status -eq 200 -and $r.Message -eq 'Saved successfully.' -and $row -eq "3|$adminId|$evA")
    $r = Invoke-Api 'POST' 'Evaluation' 'SaveEvaluation' "eventId=$evA" @{ surveyId = $sEval; answers = @((Answer-Body $eqChoice @($eqOptions[1])), (Answer-Body $eqText @() 'Better signage and food.')) } $adminToken
    $form = (Invoke-Api 'GET' 'Evaluation' 'GetEvaluationForm' "eventId=$evA" $null $adminToken).Data
    $rows = Get-Scalar "SELECT CAST(COUNT(*) AS varchar(12)) FROM dbo.SurveyResponse WHERE SurveyId = $sEval"
    $mine = @($form.answers | Where-Object { $_.questionId -eq $eqText })[0]
    Add-Case 'E9-104' 'Save again: the same row is updated (not a second response) and the form shows the user''s own answers' '200 Updated successfully.; 1 response; own text' "$($r.Status) $($r.Message) responses=$rows text=$($mine.answerText) answers=$(@($form.answers).Count)" ($r.Status -eq 200 -and $r.Message -eq 'Updated successfully.' -and $rows -eq '1' -and $mine.answerText -eq 'Better signage and food.' -and @($form.answers).Count -eq 2)
    $r = Invoke-Api 'GET' 'Evaluation' 'GetEvaluations' 'pageNumber=1&pageSize=20' $null $adminToken
    $rowA = @($r.Data.items | Where-Object { $_.eventId -eq $evA })[0]; $rowB = @($r.Data.items | Where-Object { $_.eventId -eq $evB })[0]
    $evIds = @($r.Data.items | ForEach-Object { [int]$_.eventId })
    $rb = Invoke-Api 'GET' 'Evaluation' 'GetEvaluations' 'pageNumber=1&pageSize=20' $null $admin2Token
    $rs = Invoke-Api 'GET' 'Evaluation' 'GetEvaluations' "pageNumber=1&pageSize=20&search=$prefix%20B" $null $adminToken
    $rn = Invoke-Api 'GET' 'Evaluation' 'GetEvaluations' 'pageNumber=1&pageSize=20&sortBy=name' $null $adminToken
    $bad = Invoke-Api 'GET' 'Evaluation' 'GetEvaluations' 'pageNumber=1&pageSize=101' $null $adminToken
    Add-Case 'E9-105' 'The evaluations list: the events of the parish with the count and my last save; search by event name; sort by name; another parish sees its own events; page size 101 is 400' "200; A count 1 mine set; B count 0 mine empty; D not listed; search finds B; 200; parish B lists D only; 400" "$($r.Status) A=$($rowA.evaluationCount)/$($rowA.myEvaluationAt) B=$($rowB.evaluationCount)/$($rowB.myEvaluationAt) ids=$($evIds -join ',') search=$(@($rs.Data.items | ForEach-Object { $_.eventId }) -join ',') sort=$($rn.Status) b=$(@($rb.Data.items | ForEach-Object { $_.eventId }) -join ',') bad=$($bad.Status)" ($r.Status -eq 200 -and $rowA.evaluationCount -eq 1 -and $null -ne $rowA.myEvaluationAt -and $rowB.evaluationCount -eq 0 -and $null -eq $rowB.myEvaluationAt -and $evIds -notcontains $evD -and @($rs.Data.items).Count -eq 1 -and $rs.Data.items[0].eventId -eq $evB -and $rn.Status -eq 200 -and @($rb.Data.items | ForEach-Object { [int]$_.eventId }) -contains $evD -and @($rb.Data.items | Where-Object { $_.eventId -eq $evA }).Count -eq 0 -and $bad.Status -eq 400)
    $r = Invoke-Api 'GET' 'Evaluation' 'GetEventEvaluation' "eventId=$evA" $null $adminToken
    $r2 = Invoke-Api 'GET' 'Evaluation' 'GetEventEvaluation' "eventId=$evA" $null $admin2Token
    $r3 = Invoke-Api 'GET' 'Evaluation' 'GetEventEvaluation' "eventId=$evA" $null $staffToken
    Add-Case 'E9-106' 'The evaluation results of event A: 1 response, the choice counts, the respondent names; another parish 404; Read Only staff may read' '200; responseCount 1; Badly 1; respondent E2E Admin; 404; 200' "$($r.Status) responses=$($r.Data.responseCount) counts=$(@($r.Data.questions[0].options | ForEach-Object { $_.count }) -join ',') who=$(@($r.Data.respondents | ForEach-Object { $_.name }) -join ',') | $($r2.Status) | $($r3.Status)" ($r.Status -eq 200 -and $r.Data.responseCount -eq 1 -and (@($r.Data.questions[0].options | ForEach-Object { [int]$_.count }) -join ',') -eq '0,1' -and @($r.Data.respondents).Count -eq 1 -and $r.Data.respondents[0].name -eq 'E2E Admin' -and $r2.Status -eq 404 -and $r3.Status -eq 200)
    #endregion

    #region Delete
    $r = Invoke-Api 'DELETE' 'Survey' 'DeleteSurvey' "id=$sDraft" $null $admin2Token
    $r2 = Invoke-Api 'DELETE' 'Survey' 'DeleteSurvey' "id=$sDraft" $null $adminToken
    $g = Invoke-Api 'GET' 'Survey' 'GetSurveyById' "id=$sDraft" $null $adminToken
    $r3 = Invoke-Api 'DELETE' 'Survey' 'DeleteSurvey' "id=$sDraft" $null $adminToken
    $row = Get-Scalar "SELECT CAST(IsDeleted AS varchar(3)) FROM dbo.Survey WHERE Id = $sDraft"
    $list = Invoke-Api 'GET' 'Survey' 'GetSurveys' 'eventScope=1&audience=1&pageNumber=1&pageSize=20' $null $adminToken
    Add-Case 'E9-110' 'Delete a survey: another parish 404; 200 Deleted successfully.; soft delete (row kept, IsDeleted 1); then 404 by id and not in the list; a second delete 404' '404; 200; 1; 404; not listed; 404' "$($r.Status) | $($r2.Status) $($r2.Message) | isDeleted=$row | $($g.Status) | listed=$(@($list.Data.items | Where-Object { $_.id -eq $sDraft }).Count) | $($r3.Status)" ($r.Status -eq 404 -and $r2.Status -eq 200 -and $r2.Message -eq 'Deleted successfully.' -and $row -eq '1' -and $g.Status -eq 404 -and @($list.Data.items | Where-Object { $_.id -eq $sDraft }).Count -eq 0 -and $r3.Status -eq 404)
    $before = Get-Scalar "SELECT CAST(COUNT(*) AS varchar(12)) FROM dbo.SurveyResponse WHERE SurveyId = $sA"
    $r = Invoke-Api 'DELETE' 'Survey' 'DeleteSurvey' "id=$sA" $null $adminToken
    $after = Get-Scalar "SELECT CAST(COUNT(*) AS varchar(12)) FROM dbo.SurveyResponse WHERE SurveyId = $sA"
    $mine = Invoke-Api 'GET' 'ParticipantSurvey' 'GetMySurveys' "bookingId=$b1" $null $p1Token
    Add-Case 'E9-111' 'Delete an answered survey: the responses stay; the participant no longer sees it; the share of a deleted survey is 404' '200; responses 1 and 1; survey gone from my surveys' "$($r.Status) responses=$before/$after mine=$(@($mine.Data.items | ForEach-Object { $_.surveyId }) -join ',')" ($r.Status -eq 200 -and $before -eq '1' -and $after -eq '1' -and @($mine.Data.items | Where-Object { $_.surveyId -eq $sA }).Count -eq 0 -and (Invoke-Api 'POST' 'Survey' 'ShareSurvey' "id=$sA&eventId=$evA" $shareBody $adminToken).Status -eq 404)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @p TABLE (Id int); INSERT @p SELECT Id FROM dbo.Parish WHERE Code IN (N'$tag', N'${tag}b');
DECLARE @e TABLE (Id int); INSERT @e SELECT Id FROM dbo.Event WHERE ParishId IN (SELECT Id FROM @p);
DECLARE @s TABLE (Id int); INSERT @s SELECT Id FROM dbo.Survey WHERE ParishId IN (SELECT Id FROM @p);
DELETE FROM Event.SurveyInvitation WHERE SurveyId IN (SELECT Id FROM @s);
DELETE a FROM dbo.SurveyAnswer AS a INNER JOIN dbo.SurveyResponse AS r ON r.Id = a.ResponseId WHERE r.SurveyId IN (SELECT Id FROM @s);
DELETE FROM dbo.SurveyResponse WHERE SurveyId IN (SELECT Id FROM @s);
DELETE o FROM dbo.SurveyOption AS o INNER JOIN dbo.SurveyQuestion AS q ON q.Id = o.QuestionId WHERE q.SurveyId IN (SELECT Id FROM @s);
DELETE FROM dbo.SurveyQuestion WHERE SurveyId IN (SELECT Id FROM @s);
DELETE FROM dbo.Survey WHERE Id IN (SELECT Id FROM @s);
DELETE FROM Event.Attendee WHERE EventId IN (SELECT Id FROM @e);
DELETE bi FROM Event.BookingItem AS bi INNER JOIN Event.Booking AS b ON b.Id = bi.BookingId WHERE b.EventId IN (SELECT Id FROM @e);
DELETE FROM Event.Booking WHERE EventId IN (SELECT Id FROM @e);
DELETE FROM Event.Participant WHERE Email LIKE N'$tag.%$domain';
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
SELECT CAST((SELECT COUNT(*) FROM dbo.Parish WHERE Code IN (N'$tag', N'${tag}b')) + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain') + (SELECT COUNT(*) FROM Event.Participant WHERE Email LIKE N'$tag.%$domain') + (SELECT COUNT(*) FROM dbo.Event WHERE ParishId NOT IN (SELECT Id FROM dbo.Parish)) + (SELECT COUNT(*) FROM dbo.Survey WHERE ParishId NOT IN (SELECT Id FROM dbo.Parish)) + (SELECT COUNT(*) FROM dbo.SurveyResponse WHERE SurveyId NOT IN (SELECT Id FROM dbo.Survey)) + (SELECT COUNT(*) FROM Event.SurveyInvitation WHERE SurveyId NOT IN (SELECT Id FROM dbo.Survey)) + (SELECT COUNT(*) FROM Event.Booking WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) AS varchar(12));
"@
    $left = (Invoke-Sql $cleanup | Select-Object -Last 1).Trim()
    Add-Case 'E9-199' 'Cleanup: the test parishes, accounts, participants, events, bookings, surveys, responses and invitations are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    $http.Dispose()
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 280
$results | Where-Object { $_.Status -ne 'Pass' } | Format-List Id, Case, Expected, Actual | Out-String -Width 280
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
