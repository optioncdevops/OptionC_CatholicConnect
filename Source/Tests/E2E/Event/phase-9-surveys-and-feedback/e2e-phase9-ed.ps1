# End-to-end checks of Event phase 9 (Surveys and Feedback: the survey builder, cover image, results, share with attendees, the staff event evaluation and the participant
# surveys; 21 endpoints of SurveyController, EvaluationController and ParticipantSurveyController) against the Event API running on the legacy database optionccom_ed
# (scripts 114_dbo_Survey_LegacyED.sql and 115_Event_Survey_LegacyED.sql over 104 to 113). The cases are those of e2e-phase9.ps1 (the scratch-database script, E9-nn ids kept),
# adapted to the legacy tenant model (dbo.Organizations / dbo.UserDetails, OrgId instead of ParishId, no Event.ModuleRight) plus the checks the ED model adds: the Deny right on
# every staff endpoint, tokens, the licence of the organisation, a deleted account, and the files the run writes.
# Usage (the Event API must be running; direct: https://localhost:5085, through the gateway: http://localhost:5080/event):
#   powershell -File e2e-phase9-ed.ps1 [-BaseUrl https://localhost:5085] [-ShowActual]   (-ShowActual prints the actual value of passing cases too)
# Database access: ConnectionStrings:ConnString from the environment or the Event API user-secrets (SQL login, Get-EventConnectionString.ps1; no longer in appsettings.Development.json); the password travels only in the SQLCMDPASSWORD environment
# variable of this process. Nothing secret is printed or written (no connection string, password, JWT key or token). DDL is never run: only SELECT, INSERT, DELETE of
# fixture rows and one UPDATE (the licence end date DMSEndDate of the script's own fixture organisation A; dbo.Organizations has no trigger). dbo.UserDetails is only
# INSERTed into and DELETEd from (its SSO triggers never fire on that). Mail sending must be off: every shared recipient is expected Not Sent.
# Fixtures: two fictional organisations "E2E Org P9 <tag> A/B", fictional staff accounts <tag>.*@e2e.catholicconnect.local, three events inserted by SQL as script 107 defines
# dbo.Event, two participants, one ticket per event, four bookings and three attendees inserted by SQL (the booking flow is phase 5). Survey cover images are written through the
# API under Doc_BasePath\Events\Surveys and removed by their exact names in the finally block; everything is removed by this run's own ids / tag.
# Transport: curl.exe (Windows PowerShell 5.1 stops connecting to the https dev server after the first 403).
# Rights on optionccom_ed: Read/Write (an active organiser, EMSRoleId 2) or Deny only. Read Only (AccessRight 2) does not exist there: those rows are 'N/A by design'.
param([string]$BaseUrl = 'https://localhost:5085', [switch]$ShowActual)

$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$settings = Get-Content (Join-Path $repo 'Source\Backend\src\Services\Event\CatholicConnect.Event.API\appsettings.Development.json') -Raw | ConvertFrom-Json
. (Join-Path $PSScriptRoot '..\Get-EventConnectionString.ps1')
$DocBasePath = $settings.ApplicationFilePath.Doc_BasePath
$SurveyDir = Join-Path $DocBasePath 'Events\Surveys'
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
function Rows([string]$sql) { return @(Invoke-Sql $sql | Where-Object { $_ -and "$_".Trim() }) }

# One HTTP call through curl.exe. A string body is sent as it is (raw JSON), any other body is converted to JSON. A multipart body is a list of parts:
# @{ Part = 'file'; Name = 'a.png'; Bytes = [byte[]] } (a file part) or @{ Part = 'title'; Value = 'text' } (a text part). Returns the status, the raw text of a JSON or text answer, the
# parsed envelope, its message / data / code / errors, and the bytes and media type of the answer (a file or a document has no JSON envelope).
function Invoke-Api([string]$method, [string]$controller, [string]$action, [string]$query, $body, [string]$token, $multipart = $null)
{
    $uri = "$BaseUrl/api/v1/$controller/$action"
    if ($query) { $uri = "${uri}?$query" }
    $out = [IO.Path]::GetTempFileName(); $hdrFile = [IO.Path]::GetTempFileName(); $temps = New-Object System.Collections.Generic.List[string]; $temps.Add($hdrFile)
    $curlArgs = @('-sk', '--max-time', '180', '-X', $method, '-o', $out, '-D', $hdrFile, '-w', '%{http_code}|%{content_type}')
    if ($token) { $curlArgs += @('-H', "Authorization: Bearer $token") }
    $empty = [pscustomobject]@{ Status = 0; Raw = ''; Body = $null; Message = "transport error on $method $controller/${action}"; Data = $null; Code = $null; Bytes = [byte[]]@(); ContentType = ''; Headers = '' }
    try
    {
        if ($null -ne $multipart)
        {
            foreach ($part in $multipart)
            {
                if ($null -ne $part.Bytes)
                {
                    $tmp = [IO.Path]::GetTempFileName(); $temps.Add($tmp); [IO.File]::WriteAllBytes($tmp, [byte[]]$part.Bytes)
                    $curlArgs += @('-F', "$($part.Part)=@$tmp;filename=$($part.Name);type=application/octet-stream")
                }
                else { $curlArgs += @('--form-string', "$($part.Part)=$($part.Value)") }
            }
        }
        elseif ($null -ne $body)
        {
            $in = [IO.Path]::GetTempFileName(); $temps.Add($in)
            $json = if ($body -is [string]) { $body } else { $body | ConvertTo-Json -Compress -Depth 10 }
            [IO.File]::WriteAllText($in, $json, (New-Object Text.UTF8Encoding($false)))
            $curlArgs += @('-H', 'Content-Type: application/json', '--data-binary', "@$in")
        }
        $curlArgs += $uri
        $info = & curl.exe @curlArgs
        if ($LASTEXITCODE -ne 0) { $empty.Message = "$($empty.Message): curl exit $LASTEXITCODE"; return $empty }
        $p = "$info".Split('|')
        $status = [int]$p[0]; $contentType = ("$($p[1])".Split(';')[0]).Trim()
        $bytes = [IO.File]::ReadAllBytes($out)
        $disposition = (Get-Content $hdrFile -ErrorAction SilentlyContinue | Where-Object { $_ -match '^(?i)content-disposition:' } | Select-Object -Last 1)
    }
    finally
    {
        Remove-Item $out -ErrorAction SilentlyContinue
        foreach ($t in $temps) { Remove-Item $t -ErrorAction SilentlyContinue }
    }
    $raw = ''; $parsed = $null
    if ($bytes.Length -gt 0 -and ($contentType -like '*json*' -or $contentType -like 'text/*' -or $contentType -eq '')) { $raw = [Text.Encoding]::UTF8.GetString($bytes); if ($contentType -like '*json*' -or $contentType -eq '') { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } } }
    return [pscustomobject]@{ Status = $status; Raw = $raw; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }); Code = $(if ($parsed) { $parsed.statusCode } else { $null }); Bytes = $bytes; ContentType = $contentType; Headers = "$disposition" }
}
function Api([string]$method, [string]$path, [string]$query, $body, [string]$token, $multipart = $null)
{
    $p = $path.Split('/')
    return Invoke-Api $method $p[0] $p[1] $query $body $token $multipart
}
# A multipart body: parts is a list of @{ Part = 'file'; Name = 'a.png'; Bytes = [byte[]] } or @{ Part = 'title'; Value = 'text' }
function New-Multipart($parts) { return , @($parts) }

function ConvertTo-Base64Url([byte[]]$bytes) { return [Convert]::ToBase64String($bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_') }
# A bearer token signed like the Event token generators sign it (HS256, ASCII key); the key is read from the Development settings into a variable and is never printed or written.
function New-Jwt($payload, [string]$key = $settings.JWTSetting.SecurityKey, [string]$alg = 'HS256')
{
    $header = [ordered]@{ alg = $alg; typ = 'JWT' }
    $signingInput = (ConvertTo-Base64Url ([Text.Encoding]::UTF8.GetBytes(($header | ConvertTo-Json -Compress)))) + '.' + (ConvertTo-Base64Url ([Text.Encoding]::UTF8.GetBytes(($payload | ConvertTo-Json -Compress))))
    if ($alg -eq 'none') { return $signingInput + '.' }
    $hmac = New-Object System.Security.Cryptography.HMACSHA256(, [Text.Encoding]::ASCII.GetBytes($key))
    return $signingInput + '.' + (ConvertTo-Base64Url ($hmac.ComputeHash([Text.Encoding]::ASCII.GetBytes($signingInput))))
}
function New-ForgedToken([int]$userId, [string]$email, [int]$roleId, [int]$orgId, [string]$key = $settings.JWTSetting.SecurityKey, [int]$expireIn = 1800, [string]$alg = 'HS256')
{
    $now = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
    return New-Jwt ([ordered]@{ UserId = "$userId"; UserName = $email; Email = $email; FirstName = 'E2E'; LastName = 'Forged'; RoleId = "$roleId"; DioceseId = '0'; ParishId = "$orgId"; nbf = $now - 60; iat = $now - 60; exp = $now + $expireIn; iss = $settings.JWTSetting.Issuer; aud = $settings.JWTSetting.Audience }) $key $alg
}
function New-ForgedParticipantToken([int]$participantId, [string]$email, [string]$key = $settings.JWTSetting.SecurityKey, [int]$expireIn = 1800, [string]$audience = ($settings.JWTSetting.Audience + '.Participant'), [string]$alg = 'HS256')
{
    $now = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
    return New-Jwt ([ordered]@{ UserId = "$participantId"; UserName = $email; Email = $email; FirstName = 'E2E'; LastName = 'Forged'; nbf = $now - 60; iat = $now - 60; exp = $now + $expireIn; iss = $settings.JWTSetting.Issuer; aud = $audience }) $key $alg
}
function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}

function S($r) { return "$($r.Status) $($r.Message)" }
# status and the exact message
function E($r, [int]$status, [string]$msg) { return ($r.Status -eq $status -and $r.Message -ceq $msg) }
# a 400 whose errors list holds the message
function V($r, [string]$msg) { return ($r.Status -eq 400 -and (@($r.Body.errors | ForEach-Object { $_.message }) -ccontains $msg)) }
function VS($r) { return "$($r.Status) [$((@($r.Body.errors | ForEach-Object { $_.message })) -join '; ')]" }
function Q([string]$s) { return $s.Replace("'", "''") }
function Rep([string]$s, [int]$n) { return ($s * $n) }

$results = New-Object System.Collections.Generic.List[object]
function Add-Case([string]$id, [string]$case, [string]$expected, [string]$actual, [bool]$pass)
{
    $results.Add([pscustomobject]@{ Id = $id; Status = $(if ($pass) { 'Pass' } else { 'Fail' }); Case = $case; Expected = $expected; Actual = $actual })
}
function Add-NA([string]$id, [string]$case, [string]$reason)
{
    $results.Add([pscustomobject]@{ Id = $id; Status = 'N/A'; Case = $case; Expected = '-'; Actual = $reason })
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
$passAdmin = New-Password; $passDeny = New-Password; $passPart = New-Password
$mail = @{ admin = "$tag.admin$domain"; admin2 = "$tag.adminb$domain"; deny3 = "$tag.denythree$domain"; deny1 = "$tag.denyone$domain"; gone = "$tag.gone$domain"; p1 = "$tag.p1$domain"; p2 = "$tag.p2$domain" }
$orgSel = "SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org P9 $tag %'"
$evSel = "SELECT Id FROM dbo.Event WHERE OrgId IN ($orgSel)"
$svSel = "SELECT Id FROM dbo.Survey WHERE OrgId IN ($orgSel)"
$utcNow = (Get-Date).ToUniversalTime()
$d3 = $utcNow.AddDays(3).ToString('yyyy-MM-dd'); $d4 = $utcNow.AddDays(4).ToString('yyyy-MM-dd')
function Files-OnDisk { if (Test-Path $DocBasePath) { return @(Get-ChildItem $DocBasePath -Recurse -File).Count } else { return 0 } }
$filesBefore = Files-OnDisk
$orgA = 0; $orgB = 0

try
{
    #region Pre-flight (read only): every phase 9 object exists on optionccom_ed and is the ED version
    $missing = @(Invoke-Sql "SELECT n FROM (VALUES (N'dbo.Survey'), (N'dbo.SurveyQuestion'), (N'dbo.SurveyOption'), (N'dbo.SurveyResponse'), (N'dbo.SurveyAnswer'), (N'dbo.usp_Survey_Manage'), (N'Event.SurveyInvitation'), (N'Event.usp_EventSurvey_Manage'), (N'Event.Booking'), (N'Event.Attendee'), (N'Event.Participant'), (N'Event.Ticket'), (N'dbo.UserDetails'), (N'dbo.Event'), (N'dbo.Organizations'), (N'dbo.usp_Password_Encrypt')) AS v(n) WHERE OBJECT_ID(n) IS NULL" | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    if ($missing.Count -gt 0) { throw "STOP: objects missing on $Database (scripts 114 / 115 not applied): $($missing -join ', ')" }
    $edVersion = Get-Scalar "SELECT CASE WHEN COL_LENGTH(N'dbo.Survey', N'OrgId') IS NOT NULL AND COL_LENGTH(N'dbo.Survey', N'ParishId') IS NULL AND OBJECT_DEFINITION(OBJECT_ID(N'dbo.usp_Survey_Manage')) LIKE N'%dbo.UserDetails%' AND (SELECT compatibility_level FROM sys.databases WHERE database_id = DB_ID()) >= 130 THEN 1 ELSE 0 END"
    if ($edVersion -ne '1') { throw 'STOP: the phase 9 objects are not the optionccom_ed version (scripts 114 / 115) or the compatibility level is below 130.' }
    $apiUp = Invoke-Api 'GET' 'Survey' 'GetSurveys' '' $null ''
    if ($apiUp.Status -ne 401) { throw "STOP: the API at $BaseUrl does not answer 401 to an anonymous call (got $($apiUp.Status))" }
    #endregion

    #region Setup: two organisations, accounts, lookup rows, three events, two participants, tickets, bookings, attendees (SQL, as scripts 107, 110, 111 and 112 define the tables)
    $setup = @"
DECLARE @pm varbinary(512), @pd varbinary(512), @pp varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pm OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passDeny', @PasswordEncrypted = @pd OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passPart', @PasswordEncrypted = @pp OUTPUT;
INSERT INTO dbo.Organizations (OrganizationName, IsEMSAccess, IsDMSAccess, DMSStartDate, DMSEndDate) VALUES ('E2E Org P9 $tag A', 1, 0, DATEADD(day, -1, CAST(GETDATE() AS date)), DATEADD(day, 30, CAST(GETDATE() AS date)));
DECLARE @A int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Organizations (OrganizationName, IsEMSAccess, IsDMSAccess, DMSStartDate, DMSEndDate) VALUES ('E2E Org P9 $tag B', 1, 0, DATEADD(day, -1, CAST(GETDATE() AS date)), DATEADD(day, 30, CAST(GETDATE() AS date)));
DECLARE @B int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, CreatedDate, CreatedBy, IsEMSAccess, EMSRoleId, IsDeleted) VALUES
 (@A, 0, 'E2E', 'Admin',         '$($mail.admin)',  @pm, GETDATE(), 0, 1, 2, 0),
 (@B, 0, 'E2E', 'AdminB',        '$($mail.admin2)', @pm, GETDATE(), 0, 1, 2, 0),
 (@A, 0, 'E2E', 'DenyRoleThree', '$($mail.deny3)',  @pd, GETDATE(), 0, 1, 3, 0),
 (@A, 0, 'E2E', 'DenyNoAccess',  '$($mail.deny1)',  @pd, GETDATE(), 0, 0, 1, 0),
 (@A, 0, 'E2E', 'Gone',          '$($mail.gone)',   @pm, GETDATE(), 0, 1, 2, 0);
INSERT INTO Event.SupportData (OrgId, NodeId, Name, CreatedAt, SystemKey) VALUES
 (@A, 1, N'E2E Location $tag', SYSUTCDATETIME(), NULL), (@A, 2, N'E2E Category $tag', SYSUTCDATETIME(), NULL), (@A, 4, N'E2E Planned $tag', SYSUTCDATETIME(), NULL), (@A, 8, N'E2E Ticket Type $tag', SYSUTCDATETIME(), NULL),
 (@B, 1, N'E2E Location $tag', SYSUTCDATETIME(), NULL), (@B, 2, N'E2E Category $tag', SYSUTCDATETIME(), NULL), (@B, 4, N'E2E Planned $tag', SYSUTCDATETIME(), NULL);
DECLARE @MA int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.admin)'), @MB int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.admin2)');
DECLARE @LA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 1), @CA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 2), @PA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 4);
DECLARE @LB int = (SELECT Id FROM Event.SupportData WHERE OrgId = @B AND NodeId = 1), @CB int = (SELECT Id FROM Event.SupportData WHERE OrgId = @B AND NodeId = 2), @PB int = (SELECT Id FROM Event.SupportData WHERE OrgId = @B AND NodeId = 4);
DECLARE @S datetime2(0) = CONVERT(datetime2(0), '$d3 10:00:00', 120), @E datetime2(0) = CONVERT(datetime2(0), '$d4 12:00:00', 120);
INSERT INTO dbo.Event (OrgId, Name, Description, ModeOfEvent, StartsAtUtc, EndsAtUtc, TimeZoneId, LocationId, CategoryId, EventTypeId, StatusId, CoordinatorUserId, CreatedBy, IsDeleted) VALUES
 (@A, '$prefix A', 'An e2e event.', 0, @S, @E, 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@A, '$prefix B', 'An e2e event.', 0, @S, @E, 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@B, '$prefix D', 'An e2e event.', 0, @S, @E, 'UTC', @LB, @CB, NULL, @PB, @MB, @MB, 0);
INSERT INTO Event.EventDetail (EventId, NumberOfParticipants, Tags, IsVolunteerRequired, MaxVolunteers, Greeting1, Greeting2, OrganizerLogoFileName, CreatedBy)
SELECT Id, 25, N'e2e,p9', 0, 0, N'Welcome E2E', N'Thanks E2E', NULL, CoordinatorUserId FROM dbo.Event WHERE OrgId IN (@A, @B);
INSERT INTO Event.EventSetting (EventId) SELECT Id FROM dbo.Event WHERE OrgId IN (@A, @B);
INSERT INTO Event.Participant (Email, PasswordEncrypted, FirstName, LastName, Phone, AddressLine1, City, ZipCode, IsEmailVerified, IsActive) VALUES
 (N'$($mail.p1)', @pp, N'Paul',  N'One', N'5551234567', N'1 Test Street', N'Testville', N'12345', 1, 1),
 (N'$($mail.p2)', @pp, N'Peter', N'Two', N'5551234567', N'1 Test Street', N'Testville', N'12345', 1, 1);
SELECT CAST(@A AS varchar(12)) + '|' + CAST(@B AS varchar(12)) + '|' + CAST((SELECT Id FROM Event.Participant WHERE Email = N'$($mail.p1)') AS varchar(12)) + '|' + CAST((SELECT Id FROM Event.Participant WHERE Email = N'$($mail.p2)') AS varchar(12))
 + '|' + CAST((SELECT Id FROM dbo.Event WHERE Name = '$prefix A') AS varchar(12)) + '|' + CAST((SELECT Id FROM dbo.Event WHERE Name = '$prefix B') AS varchar(12)) + '|' + CAST((SELECT Id FROM dbo.Event WHERE Name = '$prefix D') AS varchar(12));
"@
    $ids = (Invoke-Sql $setup | Select-Object -Last 1).Split('|')
    $orgA = [int]$ids[0]; $orgB = [int]$ids[1]; $p1 = [int]$ids[2]; $p2 = [int]$ids[3]; $evA = [int]$ids[4]; $evB = [int]$ids[5]; $evD = [int]$ids[6]
    $parishId = $orgA; $parish2Id = $orgB
    $uid = @{}; foreach ($k in 'admin', 'admin2', 'deny3', 'deny1', 'gone') { $uid[$k] = Cnt "SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail[$k])'" }
    $adminId = $uid.admin; $admin2Id = $uid.admin2

    # A ticket, then: B1 Confirmed (P1, event A, attendees A1 with e-mail and A2 without), B2 Pending (P2, event A), B3 Confirmed (P2, event A), B4 Confirmed (P1, event B, attendee A3)
    $fixture = @"
DECLARE @tt int, @t int, @tb int, @b1 int, @b2 int, @b3 int, @b4 int, @bi1 int, @bi4 int;
SELECT @tt = Id FROM Event.SupportData WHERE OrgId = $orgA AND NodeId = 8 AND Name = N'E2E Ticket Type $tag';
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

    $adminToken = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin; password = $passAdmin } '').Data.token
    $admin2Token = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin2; password = $passAdmin } '').Data.token
    $goneToken = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.gone; password = $passAdmin } '').Data.token
    $p1Sign = Invoke-Api 'POST' 'ParticipantAccount' 'SignIn' '' @{ email = $mail.p1; password = $passPart } ''
    $p2Sign = Invoke-Api 'POST' 'ParticipantAccount' 'SignIn' '' @{ email = $mail.p2; password = $passPart } ''
    $p1Token = $p1Sign.Data.token; $p2Token = $p2Sign.Data.token
    Add-Case 'E9-00' 'Setup: staff sign-ins (organisers of A and B, the account to be deleted later), two participant sign-ins, three events, one ticket per event, four bookings and three attendees (SQL)' 'five tokens, ids > 0' "tokens=$([bool]$adminToken)/$([bool]$admin2Token)/$([bool]$goneToken)/$([bool]$p1Token)/$([bool]$p2Token) org=$orgA,$orgB events=$evA,$evB,$evD bookings=$b1,$b2,$b3,$b4 attendees=$att1,$att2,$att3" ($adminToken -and $admin2Token -and $goneToken -and $p1Token -and $p2Token -and $evA -gt 0 -and $evB -gt 0 -and $evD -gt 0 -and $b1 -gt 0 -and $b4 -gt 0 -and $att3 -gt 0)
    #endregion

    function Snap
    {
        $t = "SELECT CAST(COUNT(*) AS varchar(10)) + '/' + ISNULL(CAST(CHECKSUM_AGG(CHECKSUM(*)) AS varchar(20)), '0')"
        return (Get-Scalar "SELECT ($t FROM dbo.Survey WHERE OrgId IN ($orgSel)) + ' ' + ($t FROM dbo.SurveyQuestion WHERE SurveyId IN ($svSel)) + ' ' + ($t FROM dbo.SurveyResponse WHERE SurveyId IN ($svSel)) + ' ' + ($t FROM Event.SurveyInvitation WHERE SurveyId IN ($svSel))")
    }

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
    $row = Get-Scalar "SELECT CAST(OrgId AS varchar(12)) + '|' + CAST(CreatedBy AS varchar(12)) + '|' + CAST(EventId AS varchar(12)) + '|' + CAST(Audience AS varchar(3)) + '|' + CAST(Status AS varchar(3)) FROM dbo.Survey WHERE Id = $sA"
    Add-Case 'E9-11' 'Add an event survey with 3 questions: ParishId and CreatedBy from the token' "201 Saved Successfully.; $parishId|$adminId|$evA|1|1" "$($r.Status) $($r.Message) $row" ($r.Status -eq 201 -and $r.Message -eq 'Saved Successfully.' -and $row -eq "$parishId|$adminId|$evA|1|1")

    $r = Invoke-Api 'POST' 'Survey' 'SaveSurvey' '' (Survey-Body $titleA.ToUpper() $evA 1 1 (Std-Questions)) $adminToken
    Add-Case 'E9-12' 'The same title in another letter case (same audience)' '409 A Survey With This Title Already Exists.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'A Survey With This Title Already Exists.')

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
    Add-Case 'E9-17' 'The same option twice in a question (any letter case)' '400, 409 or 422 This Option Already Exists.' "$($r.Status) $($r.Message)" ($r.Status -in 400, 409, 422 -and ($r.Status -eq 400 -or $r.Message -eq 'This Option Already Exists.'))
    $r = Invoke-Api 'POST' 'Survey' 'SaveSurvey' '' (Survey-Body "$prefix Other Event" $evD 1 1 (Std-Questions)) $adminToken
    Add-Case 'E9-18' 'An event of another organisation' '422 The Selected Event Is Not Valid.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The Selected Event Is Not Valid.')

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
    Add-Case 'E9-24' 'Update before any answer: retext, drop an option, add a question; UpdatedBy the signed-in user' "200 Updated Successfully.; 4 questions; 2 options on Q2; $adminId" "$($r.Status) $($r.Message) q=$(@($after.questions).Count) q2opts=$(@($after.questions[1].options).Count) text=$($after.questions[0].text) by=$by" ($r.Status -eq 200 -and $r.Message -eq 'Updated Successfully.' -and @($after.questions).Count -eq 4 -and @($after.questions[1].options).Count -eq 2 -and $after.questions[0].text -eq 'How Was The Event Overall?' -and $by -eq $adminId)
    $r = Invoke-Api 'PUT' 'Survey' 'UpdateSurvey' "id=$sA" (Survey-Body $titleDef $evA 1 1 $updQuestions) $adminToken
    $r2 = Invoke-Api 'PUT' 'Survey' 'UpdateSurvey' "id=$sA" (Survey-Body $titleA $evD 1 1 $updQuestions) $adminToken
    $r3 = Invoke-Api 'PUT' 'Survey' 'UpdateSurvey' "id=$sA" (Survey-Body $titleA $evA 1 1 $updQuestions) $admin2Token
    $r4 = Invoke-Api 'PUT' 'Survey' 'UpdateSurvey' 'id=999999999' (Survey-Body $titleA $evA 1 1 $updQuestions) $adminToken
    Add-Case 'E9-25' 'Update to a title in use (409), to an event of another parish (422), by another parish (404), an unknown id (404)' '409, 422, 404, 404' "$($r.Status) $($r.Message) | $($r2.Status) | $($r3.Status) | $($r4.Status)" ($r.Status -eq 409 -and $r.Message -eq 'A Survey With This Title Already Exists.' -and $r2.Status -eq 422 -and $r3.Status -eq 404 -and $r4.Status -eq 404)
    $badUpdate = Invoke-Api 'PUT' 'Survey' 'UpdateSurvey' "id=$sA" (Survey-Body '' $evA 1 1 $updQuestions) $adminToken
    Add-Case 'E9-26' 'Update with an invalid form' '400' "$($badUpdate.Status)" ($badUpdate.Status -eq 400)

    $r = Invoke-Api 'PUT' 'Survey' 'SetSurveyStatus' "id=$sA&status=2" $null $adminToken
    $stat = Get-Scalar "SELECT CAST(Status AS varchar(3)) FROM dbo.Survey WHERE Id = $sA"
    $r2 = Invoke-Api 'PUT' 'Survey' 'SetSurveyStatus' "id=$sA&status=9" $null $adminToken
    $r3 = Invoke-Api 'PUT' 'Survey' 'SetSurveyStatus' "id=$sA&status=2" $null $admin2Token
    $r4 = Invoke-Api 'PUT' 'Survey' 'SetSurveyStatus' 'id=999999999&status=2' $null $adminToken
    Add-Case 'E9-27' 'Set the status: Published; status 9 is invalid; another parish and an unknown survey 404' '200 Updated Successfully. stored 2; 400; 404; 404' "$($r.Status) $($r.Message) stored=$stat | $($r2.Status) | $($r3.Status) | $($r4.Status)" ($r.Status -eq 200 -and $r.Message -eq 'Updated Successfully.' -and $stat -eq '2' -and $r2.Status -eq 400 -and $r3.Status -eq 404 -and $r4.Status -eq 404)
    #endregion

    #region Cover image
    $png = New-ImageBytes 'png' 200; $jpg = New-ImageBytes 'jpg' 300
    $r = Upload-Image $sA 'cover.png' $png $adminToken
    $file1 = Get-Scalar "SELECT ImageFile FROM dbo.Survey WHERE Id = $sA"
    $g = Invoke-Api 'GET' 'Survey' 'GetSurveyImage' "id=$sA" $null $adminToken
    Add-Case 'E9-30' 'Upload a PNG: stored under a server-chosen name; the download returns the same bytes as image/png' '200 Saved Successfully.; file stored; 200 image/png same bytes' "$($r.Status) $($r.Message) file=$file1; $($g.Status) $($g.ContentType) $($g.Bytes.Length) bytes" ($r.Status -eq 200 -and $r.Message -eq 'Saved Successfully.' -and $file1 -ne '' -and $file1 -ne 'cover.png' -and $g.Status -eq 200 -and $g.ContentType -eq 'image/png' -and $g.Bytes.Length -eq 200 -and [Convert]::ToBase64String($g.Bytes) -eq [Convert]::ToBase64String($png))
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
    Add-Case 'E9-34' 'Remove the image: 200 Deleted Successfully., then the download 404; another parish 404' '200 Deleted Successfully.; 404; 404' "$($r.Status) $($r.Message); $($g.Status); $($r2.Status)" ($r.Status -eq 200 -and $r.Message -eq 'Deleted Successfully.' -and $g.Status -eq 404 -and $r2.Status -eq 404)
    $null = Upload-Image $sA 'cover.png' $png $adminToken
    #endregion

    #region Read Only staff user
    Add-NA 'E9-40' 'Read Only staff user: the reads (GetSurveys, GetSurveyById, GetEvaluations) answer 200' 'N/A by design: optionccom_ed has Read/Write or Deny only (no Event.ModuleRight table, no AccessRight 2); the Deny rows E9-121 to E9-123 replace them'
    Add-NA 'E9-41' 'Read Only staff user: the 8 writes (SaveSurvey, UpdateSurvey, SetSurveyStatus, DeleteSurvey, UploadSurveyImage, DeleteSurveyImage, ShareSurvey, SaveEvaluation) are 403 and change nothing' 'N/A by design: see E9-40; the writes are 403 for a Deny account (E9-121S, E9-121E) and change nothing (E9-123)'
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
    Add-Case 'E9-55' 'Refused answers: a required question missing, two options on a single choice, an option of another question, a text over 1000' '422 Answer Every Required Question.; 422 An Answer Is Not One Of The Allowed Options. (twice); 400; nothing stored' "$($r1.Status) $($r1.Message) | $($r2.Status) $($r2.Message) | $($r3.Status) | $($r4.Status) stored=$none" ($r1.Status -eq 422 -and $r1.Message -eq 'Answer Every Required Question.' -and $r2.Status -eq 422 -and $r2.Message -eq 'An Answer Is Not One Of The Allowed Options.' -and $r3.Status -eq 422 -and $r4.Status -eq 400 -and $none -eq '0')
    $r = Invoke-Api 'POST' 'ParticipantSurvey' 'SaveMySurvey' "bookingId=$b1&surveyId=$sA" @{ answers = @((Answer-Body $q1 @($q1Options[0])), (Answer-Body $q2 @($q2Options[0], $q2Options[1])), (Answer-Body $q3 @() 'A very good event.')) } $p1Token
    $row = Get-Scalar "SELECT CAST(r.RespondentType AS varchar(3)) + '|' + CAST(r.RespondentId AS varchar(12)) + '|' + r.RespondentName + '|' + CAST(r.EventId AS varchar(12)) + '|' + CAST((SELECT COUNT(*) FROM dbo.SurveyAnswer WHERE ResponseId = r.Id) AS varchar(12)) FROM dbo.SurveyResponse AS r WHERE r.SurveyId = $sA"
    Add-Case 'E9-56' 'Answer the survey: the respondent is the participant of the token (type 1), 4 answer rows (one per chosen option, one text)' "201 Saved Successfully.; 1|$p1|Paul One|$evA|4" "$($r.Status) $($r.Message) $row" ($r.Status -eq 201 -and $r.Message -eq 'Saved Successfully.' -and $row -eq "1|$p1|Paul One|$evA|4")
    $r = Invoke-Api 'POST' 'ParticipantSurvey' 'SaveMySurvey' "bookingId=$b1&surveyId=$sA" @{ answers = @((Answer-Body $q1 @($q1Options[1])), (Answer-Body $q3 @() 'Again')) } $p1Token
    Add-Case 'E9-57' 'A second answer to the same survey' '409 You Have Already Answered This Survey.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'You Have Already Answered This Survey.')
    $r = Invoke-Api 'GET' 'ParticipantSurvey' 'GetMySurvey' "bookingId=$b1&surveyId=$sA" $null $p1Token
    $list = Invoke-Api 'GET' 'ParticipantSurvey' 'GetMySurveys' "bookingId=$b1" $null $p1Token
    $itemA = @($list.Data.items | Where-Object { $_.surveyId -eq $sA })[0]
    Add-Case 'E9-58' 'After answering: the form shows the answers (read only) and the list marks it answered' '200; 4 answer rows of 3 questions; isAnswered true' "$($r.Status) answers=$(@($r.Data.answers).Count) answered=$($itemA.isAnswered) at=$($itemA.answeredAt)" ($r.Status -eq 200 -and @($r.Data.answers).Count -eq 3 -and $itemA.isAnswered -eq $true -and $null -ne $itemA.answeredAt)
    $r = Invoke-Api 'POST' 'ParticipantSurvey' 'SaveMySurvey' "bookingId=$b1&surveyId=$sClosed" @{ answers = @((Answer-Body ([int](Get-Scalar "SELECT TOP (1) Id FROM dbo.SurveyQuestion WHERE SurveyId = $sClosed")) @() 'Late')) } $p1Token
    $r2 = Invoke-Api 'POST' 'ParticipantSurvey' 'SaveMySurvey' "bookingId=$b1&surveyId=$sDraft" @{ answers = @((Answer-Body ([int](Get-Scalar "SELECT TOP (1) Id FROM dbo.SurveyQuestion WHERE SurveyId = $sDraft")) @() 'Early')) } $p1Token
    Add-Case 'E9-59' 'Answer a Closed survey and a Draft survey' '409 This Survey Is Not Open For Answers. for both' "closed=$($r.Status) $($r.Message) | draft=$($r2.Status) $($r2.Message)" ($r.Status -eq 409 -and $r.Message -eq 'This Survey Is Not Open For Answers.' -and $r2.Status -eq 409 -and $r2.Message -eq 'This Survey Is Not Open For Answers.')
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
    Add-Case 'E9-80' 'After a response: removing a question, adding one or moving the event is refused; only the title and status change' '409 This Survey Already Has Answers. Only The Title, The Image And The Status Can Change. (x3); 200; isLocked; Closed; new title' "$($r1.Status) | $($r2.Status) | $($r3.Status) | $($r4.Status) locked=$($g.Data.survey.isLocked) status=$($g.Data.survey.status) title=$($g.Data.survey.title) $($r1.Message)" ($r1.Status -eq 409 -and $r1.Message -eq 'This Survey Already Has Answers. Only The Title, The Image And The Status Can Change.' -and $r2.Status -eq 409 -and $r3.Status -eq 409 -and $r4.Status -eq 200 -and $g.Data.survey.isLocked -eq $true -and $g.Data.survey.status -eq 3 -and $g.Data.survey.title -eq "$titleA Renamed")
    $r = Invoke-Api 'POST' 'ParticipantSurvey' 'SaveMySurvey' "bookingId=$b4&surveyId=$sA" @{ answers = @((Answer-Body $q3 @() 'x')) } $p1Token
    $img = Upload-Image $sA 'again.png' $png $adminToken
    Add-Case 'E9-81' 'A Closed survey takes no answer (404 for another event); the image can still be changed after a response' 'event B booking 404; image upload 200' "$($r.Status) image=$($img.Status)" ($r.Status -eq 404 -and $img.Status -eq 200)
    $null = Invoke-Api 'PUT' 'Survey' 'SetSurveyStatus' "id=$sA&status=2" $null $adminToken
    #endregion

    #region Share with attendees
    $shareBody = @{ attendeeIds = @($att1, $att2); subject = 'Please Tell Us How It Went'; message = 'We would value your feedback.' }
    $r = Invoke-Api 'POST' 'Survey' 'ShareSurvey' "id=$sA&eventId=$evA" $shareBody $adminToken
    $row = Get-Scalar "SELECT CAST(COUNT(*) AS varchar(12)) + '|' + MIN(Email) + '|' + CAST(MIN(Status) AS varchar(3)) + '|' + MIN(Subject) FROM Event.SurveyInvitation WHERE SurveyId = $sA AND EventId = $evA"
    Add-Case 'E9-90' 'Share with 2 attendees, one without an e-mail address: 1 recorded Not Sent, the address read from the attendee row' "200 Saved Successfully. recorded 1 Not Sent; 1|$($mail.p1)|1|Please Tell Us How It Went" "$($r.Status) $($r.Message) recorded=$($r.Data.recorded) $($r.Data.status); $row" ($r.Status -eq 200 -and $r.Message -eq 'Saved Successfully.' -and $r.Data.recorded -eq 1 -and $r.Data.status -eq 'Not Sent' -and $row -eq "1|$($mail.p1)|1|Please Tell Us How It Went")
    $r = Invoke-Api 'POST' 'Survey' 'ShareSurvey' "id=$sA&eventId=$evA" @{ attendeeIds = @($att2); subject = 'Subject'; message = 'Message' } $adminToken
    Add-Case 'E9-91' 'Share with only an attendee that has no e-mail address (the -3 path)' '422 None Of The Selected Attendees Has An Email Address.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'None Of The Selected Attendees Has An Email Address.')
    $r = Invoke-Api 'POST' 'Survey' 'ShareSurvey' "id=$sA&eventId=$evA" @{ attendeeIds = @($att1, $att3); subject = 'Subject'; message = 'Message' } $adminToken
    $count = Get-Scalar "SELECT CAST(COUNT(*) AS varchar(12)) FROM Event.SurveyInvitation WHERE SurveyId = $sA"
    Add-Case 'E9-92' 'Share with an attendee of another event: nothing recorded' '422 The Selected Attendees Must Belong To This Event.; 1 row' "$($r.Status) $($r.Message) rows=$count" ($r.Status -eq 422 -and $r.Message -eq 'The Selected Attendees Must Belong To This Event.' -and $count -eq '1')
    $r = Invoke-Api 'POST' 'Survey' 'ShareSurvey' "id=$sDraft&eventId=$evA" $shareBody $adminToken
    $r2 = Invoke-Api 'POST' 'Survey' 'ShareSurvey' "id=$sEval&eventId=$evA" $shareBody $adminToken
    Add-Case 'E9-93' 'A Draft survey cannot be shared; a staff survey cannot be shared' '409 Only A Published Survey Can Be Shared.; 404 or 409' "$($r.Status) $($r.Message) | $($r2.Status)" ($r.Status -eq 409 -and $r.Message -eq 'Only A Published Survey Can Be Shared.' -and $r2.Status -in 404, 409)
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
    Add-Case 'E9-100' 'No Published staff survey: the form and the results are 404' '404 No Evaluation Form Is Published For This Organization.; 404' "$($r.Status) $($r.Message) | $($r2.Status)" ($r.Status -eq 404 -and $r.Message -eq 'No Evaluation Form Is Published For This Organization.' -and $r2.Status -eq 404)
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
    Add-Case 'E9-102' 'Evaluation refused: a required question missing, two options on a single choice, text over 1000, an event of another parish, a participant survey' '422; 422; 400; 404; 404 or 409 or 422' "$($e1.Status) $($e1.Message) | $($e2.Status) | $($e3.Status) | $($e4.Status) | $($e5.Status)" ($e1.Status -eq 422 -and $e1.Message -eq 'Answer Every Required Question.' -and $e2.Status -eq 422 -and $e3.Status -eq 400 -and $e4.Status -eq 404 -and $e5.Status -in 404, 409, 422)
    $r = Invoke-Api 'POST' 'Evaluation' 'SaveEvaluation' "eventId=$evA" @{ surveyId = $sEval; answers = @((Answer-Body $eqChoice @($eqOptions[0])), (Answer-Body $eqText @() 'More signage please.')) } $adminToken
    $row = Get-Scalar "SELECT CAST(RespondentType AS varchar(3)) + '|' + CAST(RespondentId AS varchar(12)) + '|' + CAST(EventId AS varchar(12)) FROM dbo.SurveyResponse WHERE SurveyId = $sEval"
    Add-Case 'E9-103' 'Save the evaluation: the respondent is the signed-in staff user (type 3)' "200 Saved Successfully.; 3|$adminId|$evA" "$($r.Status) $($r.Message) $row" ($r.Status -eq 200 -and $r.Message -eq 'Saved Successfully.' -and $row -eq "3|$adminId|$evA")
    $r = Invoke-Api 'POST' 'Evaluation' 'SaveEvaluation' "eventId=$evA" @{ surveyId = $sEval; answers = @((Answer-Body $eqChoice @($eqOptions[1])), (Answer-Body $eqText @() 'Better signage and food.')) } $adminToken
    $form = (Invoke-Api 'GET' 'Evaluation' 'GetEvaluationForm' "eventId=$evA" $null $adminToken).Data
    $rows = Get-Scalar "SELECT CAST(COUNT(*) AS varchar(12)) FROM dbo.SurveyResponse WHERE SurveyId = $sEval"
    $mine = @($form.answers | Where-Object { $_.questionId -eq $eqText })[0]
    Add-Case 'E9-104' 'Save again: the same row is updated (not a second response) and the form shows the user''s own answers' '200 Updated Successfully.; 1 response; own text' "$($r.Status) $($r.Message) responses=$rows text=$($mine.answerText) answers=$(@($form.answers).Count)" ($r.Status -eq 200 -and $r.Message -eq 'Updated Successfully.' -and $rows -eq '1' -and $mine.answerText -eq 'Better signage and food.' -and @($form.answers).Count -eq 2)
    # Only Completed events are listed for evaluation (script 136, the legacy rule): the three fixture events are made Completed for these checks and put back to Planned after them.
    Invoke-Sql "INSERT INTO Event.SupportData (OrgId, NodeId, Name, CreatedAt, SystemKey) SELECT x.OrgId, 4, N'E2E Completed $tag', SYSUTCDATETIME(), 1 FROM (SELECT DISTINCT OrgId FROM dbo.Event WHERE Name LIKE '$prefix %') AS x; UPDATE e SET StatusId = s.Id FROM dbo.Event AS e INNER JOIN Event.SupportData AS s ON s.OrgId = e.OrgId AND s.SystemKey = 1 AND s.Name = N'E2E Completed $tag' WHERE e.Name LIKE '$prefix %'" | Out-Null
    $r = Invoke-Api 'GET' 'Evaluation' 'GetEvaluations' 'pageNumber=1&pageSize=20' $null $adminToken
    $rowA = @($r.Data.items | Where-Object { $_.eventId -eq $evA })[0]; $rowB = @($r.Data.items | Where-Object { $_.eventId -eq $evB })[0]
    $evIds = @($r.Data.items | ForEach-Object { [int]$_.eventId })
    $rb = Invoke-Api 'GET' 'Evaluation' 'GetEvaluations' 'pageNumber=1&pageSize=20' $null $admin2Token
    $rs = Invoke-Api 'GET' 'Evaluation' 'GetEvaluations' "pageNumber=1&pageSize=20&search=$prefix%20B" $null $adminToken
    $rn = Invoke-Api 'GET' 'Evaluation' 'GetEvaluations' 'pageNumber=1&pageSize=20&sortBy=name' $null $adminToken
    $bad = Invoke-Api 'GET' 'Evaluation' 'GetEvaluations' 'pageNumber=1&pageSize=101' $null $adminToken
    Invoke-Sql "UPDATE e SET StatusId = p.Id FROM dbo.Event AS e INNER JOIN Event.SupportData AS p ON p.OrgId = e.OrgId AND p.NodeId = 4 AND p.Name = N'E2E Planned $tag' WHERE e.Name LIKE '$prefix %'; DELETE FROM Event.SupportData WHERE Name = N'E2E Completed $tag'" | Out-Null
    Add-Case 'E9-105' 'The evaluations list: the events of the parish with the count and my last save; search by event name; sort by name; another parish sees its own events; page size 101 is 400' "200; A count 1 mine set; B count 0 mine empty; D not listed; search finds B; 200; parish B lists D only; 400" "$($r.Status) A=$($rowA.evaluationCount)/$($rowA.myEvaluationAt) B=$($rowB.evaluationCount)/$($rowB.myEvaluationAt) ids=$($evIds -join ',') search=$(@($rs.Data.items | ForEach-Object { $_.eventId }) -join ',') sort=$($rn.Status) b=$(@($rb.Data.items | ForEach-Object { $_.eventId }) -join ',') bad=$($bad.Status)" ($r.Status -eq 200 -and $rowA.evaluationCount -eq 1 -and $null -ne $rowA.myEvaluationAt -and $rowB.evaluationCount -eq 0 -and $null -eq $rowB.myEvaluationAt -and $evIds -notcontains $evD -and @($rs.Data.items).Count -eq 1 -and $rs.Data.items[0].eventId -eq $evB -and $rn.Status -eq 200 -and @($rb.Data.items | ForEach-Object { [int]$_.eventId }) -contains $evD -and @($rb.Data.items | Where-Object { $_.eventId -eq $evA }).Count -eq 0 -and $bad.Status -eq 400)
    $r = Invoke-Api 'GET' 'Evaluation' 'GetEventEvaluation' "eventId=$evA" $null $adminToken
    $r2 = Invoke-Api 'GET' 'Evaluation' 'GetEventEvaluation' "eventId=$evA" $null $admin2Token
    Add-Case 'E9-106' 'The evaluation results of event A: 1 response, the choice counts, the respondent names; another organisation 404' '200; responseCount 1; Badly 1; respondent E2E Admin; 404' "$($r.Status) responses=$($r.Data.responseCount) counts=$(@($r.Data.questions[0].options | ForEach-Object { $_.count }) -join ',') who=$(@($r.Data.respondents | ForEach-Object { $_.name }) -join ',') | $($r2.Status)" ($r.Status -eq 200 -and $r.Data.responseCount -eq 1 -and (@($r.Data.questions[0].options | ForEach-Object { [int]$_.count }) -join ',') -eq '0,1' -and @($r.Data.respondents).Count -eq 1 -and $r.Data.respondents[0].name -eq 'E2E Admin' -and $r2.Status -eq 404)
    #endregion

    #region Delete
    $r = Invoke-Api 'DELETE' 'Survey' 'DeleteSurvey' "id=$sDraft" $null $admin2Token
    $r2 = Invoke-Api 'DELETE' 'Survey' 'DeleteSurvey' "id=$sDraft" $null $adminToken
    $g = Invoke-Api 'GET' 'Survey' 'GetSurveyById' "id=$sDraft" $null $adminToken
    $r3 = Invoke-Api 'DELETE' 'Survey' 'DeleteSurvey' "id=$sDraft" $null $adminToken
    $row = Get-Scalar "SELECT CAST(IsDeleted AS varchar(3)) FROM dbo.Survey WHERE Id = $sDraft"
    $list = Invoke-Api 'GET' 'Survey' 'GetSurveys' 'eventScope=1&audience=1&pageNumber=1&pageSize=20' $null $adminToken
    Add-Case 'E9-110' 'Delete a survey: another parish 404; 200 Deleted Successfully.; soft delete (row kept, IsDeleted 1); then 404 by id and not in the list; a second delete 404' '404; 200; 1; 404; not listed; 404' "$($r.Status) | $($r2.Status) $($r2.Message) | isDeleted=$row | $($g.Status) | listed=$(@($list.Data.items | Where-Object { $_.id -eq $sDraft }).Count) | $($r3.Status)" ($r.Status -eq 404 -and $r2.Status -eq 200 -and $r2.Message -eq 'Deleted Successfully.' -and $row -eq '1' -and $g.Status -eq 404 -and @($list.Data.items | Where-Object { $_.id -eq $sDraft }).Count -eq 0 -and $r3.Status -eq 404)
    $before = Get-Scalar "SELECT CAST(COUNT(*) AS varchar(12)) FROM dbo.SurveyResponse WHERE SurveyId = $sA"
    $r = Invoke-Api 'DELETE' 'Survey' 'DeleteSurvey' "id=$sA" $null $adminToken
    $after = Get-Scalar "SELECT CAST(COUNT(*) AS varchar(12)) FROM dbo.SurveyResponse WHERE SurveyId = $sA"
    $mine = Invoke-Api 'GET' 'ParticipantSurvey' 'GetMySurveys' "bookingId=$b1" $null $p1Token
    Add-Case 'E9-111' 'Delete an answered survey: the responses stay; the participant no longer sees it; the share of a deleted survey is 404' '200; responses 1 and 1; survey gone from my surveys' "$($r.Status) responses=$before/$after mine=$(@($mine.Data.items | ForEach-Object { $_.surveyId }) -join ',')" ($r.Status -eq 200 -and $before -eq '1' -and $after -eq '1' -and @($mine.Data.items | Where-Object { $_.surveyId -eq $sA }).Count -eq 0 -and (Invoke-Api 'POST' 'Survey' 'ShareSurvey' "id=$sA&eventId=$evA" $shareBody $adminToken).Status -eq 404)
    #endregion

    #region RIGHTS (Deny) with forged tokens of the fixture accounts on EVERY endpoint; Read Only is N/A by design
    try
    {
        $upPng = New-ImageBytes 'png' 64
        $shareDeny = @{ attendeeIds = @($att1); subject = 'Deny'; message = 'Deny' }
        $calls = [ordered]@{
            'Survey/GetSurveys'                = { param($t) Invoke-Api 'GET' 'Survey' 'GetSurveys' 'eventScope=1&audience=1&pageNumber=1&pageSize=5' $null $t }
            'Survey/GetSurveyById'             = { param($t) Invoke-Api 'GET' 'Survey' 'GetSurveyById' "id=$sDef" $null $t }
            'Survey/GetSurveyImage'            = { param($t) Invoke-Api 'GET' 'Survey' 'GetSurveyImage' "id=$sDef" $null $t }
            'Survey/GetSurveyResults'          = { param($t) Invoke-Api 'GET' 'Survey' 'GetSurveyResults' "id=$sDef" $null $t }
            'Survey/GetSurveyTextAnswers'      = { param($t) Invoke-Api 'GET' 'Survey' 'GetSurveyTextAnswers' "id=$sDef&questionId=$q3&pageNumber=1&pageSize=5" $null $t }
            'Survey/GetSurveyRespondents'      = { param($t) Invoke-Api 'GET' 'Survey' 'GetSurveyRespondents' "id=$sDef&pageNumber=1&pageSize=5" $null $t }
            'Survey/SaveSurvey'                = { param($t) Invoke-Api 'POST' 'Survey' 'SaveSurvey' '' (Survey-Body "$prefix Deny" $evA 1 1 (Std-Questions)) $t }
            'Survey/UploadSurveyImage'         = { param($t) Upload-Image $sDef 'deny.png' $upPng $t }
            'Survey/ShareSurvey'               = { param($t) Invoke-Api 'POST' 'Survey' 'ShareSurvey' "id=$sDef&eventId=$evA" $shareDeny $t }
            'Survey/UpdateSurvey'              = { param($t) Invoke-Api 'PUT' 'Survey' 'UpdateSurvey' "id=$sDef" (Survey-Body "$prefix Deny" $null 1 2 (Std-Questions)) $t }
            'Survey/SetSurveyStatus'           = { param($t) Invoke-Api 'PUT' 'Survey' 'SetSurveyStatus' "id=$sDef&status=3" $null $t }
            'Survey/DeleteSurvey'              = { param($t) Invoke-Api 'DELETE' 'Survey' 'DeleteSurvey' "id=$sDef" $null $t }
            'Survey/DeleteSurveyImage'         = { param($t) Invoke-Api 'DELETE' 'Survey' 'DeleteSurveyImage' "id=$sDef" $null $t }
            'Evaluation/GetEvaluations'        = { param($t) Invoke-Api 'GET' 'Evaluation' 'GetEvaluations' 'pageNumber=1&pageSize=5' $null $t }
            'Evaluation/GetEventEvaluation'    = { param($t) Invoke-Api 'GET' 'Evaluation' 'GetEventEvaluation' "eventId=$evA" $null $t }
            'Evaluation/GetEvaluationForm'     = { param($t) Invoke-Api 'GET' 'Evaluation' 'GetEvaluationForm' "eventId=$evA" $null $t }
            'Evaluation/SaveEvaluation'        = { param($t) Invoke-Api 'POST' 'Evaluation' 'SaveEvaluation' "eventId=$evA" @{ surveyId = $sEval; answers = @() } $t }
        }
        $participantCalls = [ordered]@{
            'ParticipantSurvey/GetMySurveys'     = { param($t) Invoke-Api 'GET' 'ParticipantSurvey' 'GetMySurveys' "bookingId=$b1" $null $t }
            'ParticipantSurvey/GetMySurvey'      = { param($t) Invoke-Api 'GET' 'ParticipantSurvey' 'GetMySurvey' "bookingId=$b1&surveyId=$sDef" $null $t }
            'ParticipantSurvey/GetMySurveyImage' = { param($t) Invoke-Api 'GET' 'ParticipantSurvey' 'GetMySurveyImage' "bookingId=$b1&surveyId=$sDef" $null $t }
            'ParticipantSurvey/SaveMySurvey'     = { param($t) Invoke-Api 'POST' 'ParticipantSurvey' 'SaveMySurvey' "bookingId=$b1&surveyId=$sDef" @{ answers = @() } $t }
        }
        $tokens = [ordered]@{
            'roleThree-claims-2' = (New-ForgedToken $uid.deny3 $mail.deny3 2 $orgA)
            'roleThree-claims-3' = (New-ForgedToken $uid.deny3 $mail.deny3 3 $orgA)
            'noAccess-claims-2'  = (New-ForgedToken $uid.deny1 $mail.deny1 2 $orgA)
        }
        $ctl2 = Invoke-Api 'GET' 'Survey' 'GetSurveys' 'eventScope=1&audience=1' $null (New-ForgedToken $uid.admin $mail.admin 2 $orgA)
        $ctl3 = Invoke-Api 'GET' 'Survey' 'GetSurveys' 'eventScope=1&audience=1' $null (New-ForgedToken $uid.admin $mail.admin 3 $orgA)
        Add-Case 'E9-120' 'Control: a forged token with the real shape and key of the ACTIVE organiser is accepted on the survey list when it claims role 2 and refused when it claims role 3 (the claim grants nothing; the right is read from the account)' '200 and 403' "$($ctl2.Status) and $($ctl3.Status)" ($ctl2.Status -eq 200 -and $ctl3.Status -eq 403)
        $snapR = Snap
        $denyRes = @{}
        foreach ($tk in $tokens.Keys) { foreach ($ck in $calls.Keys) { $denyRes["$tk|$ck"] = (& ($calls[$ck]) $tokens[$tk]).Status } }
        $partRes = @{}
        foreach ($tk in $tokens.Keys) { foreach ($ck in $participantCalls.Keys) { $partRes["$tk|$ck"] = (& ($participantCalls[$ck]) $tokens[$tk]).Status } }
        $snapR2 = Snap
        foreach ($ctrl in 'Survey', 'Evaluation')
        {
            $keys = @($calls.Keys | Where-Object { $_ -like "$ctrl/*" })
            $bad = @(foreach ($tk in $tokens.Keys) { foreach ($ck in $keys) { if ($denyRes["$tk|$ck"] -ne 403) { "$tk|$ck=$($denyRes["$tk|$ck"])" } } })
            $featureName = @{ Survey = 'Surveys (40)'; Evaluation = 'Event Evaluations (27)' }[$ctrl]
            Add-Case "E9-121$($ctrl.Substring(0, 1))" "Deny on $ctrl (real): all $($keys.Count) actions are refused 403 for the three fixture accounts (EMSRoleId 3 with claim 2, EMSRoleId 3 with claim 3, IsEMSAccess 0 with claim 2) - the feature $featureName is checked on every verb, reads and writes" "all $($keys.Count * 3) calls 403" "$($keys.Count * 3 - $bad.Count)/$($keys.Count * 3) refused$(if ($bad.Count) { '; NOT refused: ' + ($bad -join ', ') })" ($bad.Count -eq 0)
        }
        $badP = @(foreach ($tk in $tokens.Keys) { foreach ($ck in $participantCalls.Keys) { if ($partRes["$tk|$ck"] -ne 401 -and $partRes["$tk|$ck"] -ne 403) { "$tk|$ck=$($partRes["$tk|$ck"])" } } })
        Add-Case 'E9-121P' 'The participant endpoints with the staff (Deny) tokens of the fixture accounts: a staff token is not a participant token, 401 or 403 and never data' 'all 12 calls 401 or 403' "$(12 - $badP.Count)/12 refused$(if ($badP.Count) { '; data given: ' + ($badP -join ', ') })" ($badP.Count -eq 0)
        $dInv = foreach ($tk in $tokens.Keys) { "$tk=$((Invoke-Api 'POST' 'Survey' 'SaveSurvey' '' '{}' $tokens[$tk]).Status)/$((Invoke-Api 'POST' 'Evaluation' 'SaveEvaluation' "eventId=$evA" '{}' $tokens[$tk]).Status)" }
        $dDiag = Invoke-Api 'POST' 'Survey' 'SaveSurvey' '' '{}' $tokens['roleThree-claims-2']
        $dCtl = Invoke-Api 'POST' 'Budget' 'SaveBudget' "eventId=$evA" '{}' $tokens['roleThree-claims-2']
        Add-Case 'E9-122' 'Deny with an INVALID (empty) body: the right is checked before the body is validated, so a Deny account gets 403 and not 400 (survey save / evaluation save)' '403/403 x3' (($dInv -join ' ') + " | diag: $(VS $dDiag) | control Budget/SaveBudget $($dCtl.Status)") (@($dInv | Where-Object { $_ -notlike '*=403/403' }).Count -eq 0)
        Add-Case 'E9-123' 'The refused (Deny) calls changed nothing: the count and checksum of every row of dbo.Survey, SurveyQuestion, SurveyResponse and Event.SurveyInvitation of the run are identical before and after the 63 refused calls' 'identical' "before=[$snapR] after=[$snapR2]" ($snapR -eq $snapR2)
        foreach ($c in @(@('E9-124', 'Surveys', 'Survey'), @('E9-125', 'Event Evaluations', 'Evaluation')))
        {
            Add-NA $c[0] "Read Only on $($c[1]) (AccessRight 2): every GET answers 200 and POST, PUT, DELETE answer 403 (original cases E9-40, E9-41, controller $($c[2]))" "N/A by design: the legacy rights model of optionccom_ed has Read/Write or Deny only (there is no Event.ModuleRight table, AccessRight 2 does not exist), so a Read Only account cannot be built. Covered by unit tests under Source/Backend/tests/Services/Event/CatholicConnect.Event.API.Tests: Controllers/$($c[2])/$($c[2])ControllerTests.cs (the feature of the controller and the verb of every action) and Security/SecurityTests.cs (FeatureAccessFilter: the verb decides whether write is checked)."
        }
    }
    catch { Add-Case 'E9-12x' 'Rights (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region TENANCY: organisation B against organisation A's data on every id-taking endpoint (the reads and writes of the cases above, in one sweep) and the claim of another organisation
    try
    {
        $snapT = Snap
        $a = [ordered]@{
            'GetSurveyById'        = (Invoke-Api 'GET' 'Survey' 'GetSurveyById' "id=$sDef" $null $admin2Token)
            'GetSurveyImage'       = (Invoke-Api 'GET' 'Survey' 'GetSurveyImage' "id=$sDef" $null $admin2Token)
            'GetSurveyResults'     = (Invoke-Api 'GET' 'Survey' 'GetSurveyResults' "id=$sDef" $null $admin2Token)
            'UpdateSurvey'         = (Invoke-Api 'PUT' 'Survey' 'UpdateSurvey' "id=$sDef" (Survey-Body "$prefix Intruder" $null 1 2 (Std-Questions)) $admin2Token)
            'SetSurveyStatus'      = (Invoke-Api 'PUT' 'Survey' 'SetSurveyStatus' "id=$sDef&status=3" $null $admin2Token)
            'DeleteSurvey'         = (Invoke-Api 'DELETE' 'Survey' 'DeleteSurvey' "id=$sDef" $null $admin2Token)
            'DeleteSurveyImage'    = (Invoke-Api 'DELETE' 'Survey' 'DeleteSurveyImage' "id=$sDef" $null $admin2Token)
            'UploadSurveyImage'    = (Upload-Image $sDef 'intruder.png' $png $admin2Token)
            'ShareSurvey'          = (Invoke-Api 'POST' 'Survey' 'ShareSurvey' "id=$sDef&eventId=$evA" $shareBody $admin2Token)
            'GetEvaluationForm'    = (Invoke-Api 'GET' 'Evaluation' 'GetEvaluationForm' "eventId=$evA" $null $admin2Token)
            'GetEventEvaluation'   = (Invoke-Api 'GET' 'Evaluation' 'GetEventEvaluation' "eventId=$evA" $null $admin2Token)
            'SaveEvaluation'       = (Invoke-Api 'POST' 'Evaluation' 'SaveEvaluation' "eventId=$evA" @{ surveyId = $sEval; answers = @((Answer-Body $eqChoice @($eqOptions[0])), (Answer-Body $eqText @() 'Intruder')) } $admin2Token)
        }
        $bad = @($a.Keys | Where-Object { $a[$_].Status -ne 404 })
        Add-Case 'E9-130' 'Organisation B against A''s data: the 12 reads and writes by survey / event id (view, image, results, update, status, delete, delete image, upload, share, evaluation form, results and save) are all 404 No Record Found. (not 403, not data); nothing of A changed' '404 x12; snapshot same' "$(($a.Keys | ForEach-Object { "$_=$($a[$_].Status)" }) -join ' '); snapshot same=$($snapT -eq (Snap))" ($bad.Count -eq 0 -and $snapT -eq (Snap))
        $claim = New-ForgedToken $uid.admin2 $mail.admin2 2 $orgA
        $cl1 = Invoke-Api 'GET' 'Survey' 'GetSurveys' 'eventScope=2&audience=1&pageNumber=1&pageSize=50' $null $claim
        $cl2 = Invoke-Api 'GET' 'Survey' 'GetSurveyResults' "id=$sDef" $null $claim
        Add-Case 'E9-131' 'A token of B''s account that CLAIMS organisation A in the ParishId slot reads nothing of A (the tenant comes from the account, not from the claim): the default surveys list holds none of A''s surveys and A''s results are not 200' 'no A survey; not 200' "list $($cl1.Status) A-surveys=$(@($cl1.Data.items | Where-Object { $_.id -in @($sDef, $sEval) }).Count); results $($cl2.Status)" (@($cl1.Data.items | Where-Object { $_.id -in @($sDef, $sEval) }).Count -eq 0 -and $cl2.Status -ne 200)
    }
    catch { Add-Case 'E9-13x' 'Tenancy (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region TOKENS: no token, another key, expired, alg none, garbage on a read and a write of every controller; a staff token on the participant controller and the reverse
    try
    {
        $snapK = Snap
        $variants = [ordered]@{
            'no token'  = { param($kind) '' }
            'other key' = { param($kind) if ($kind -eq 'staff') { New-ForgedToken $uid.admin $mail.admin 2 $orgA 'a-completely-different-signing-key-0123456789' } else { New-ForgedParticipantToken $p1 $mail.p1 'a-completely-different-signing-key-0123456789' } }
            'expired'   = { param($kind) if ($kind -eq 'staff') { New-ForgedToken $uid.admin $mail.admin 2 $orgA $settings.JWTSetting.SecurityKey -3600 } else { New-ForgedParticipantToken $p1 $mail.p1 $settings.JWTSetting.SecurityKey -3600 } }
            'alg none'  = { param($kind) if ($kind -eq 'staff') { New-ForgedToken $uid.admin $mail.admin 2 $orgA $settings.JWTSetting.SecurityKey 1800 'none' } else { New-ForgedParticipantToken $p1 $mail.p1 $settings.JWTSetting.SecurityKey 1800 ($settings.JWTSetting.Audience + '.Participant') 'none' } }
            'garbage'   = { param($kind) 'not.a.jwt' }
        }
        $kres = foreach ($vk in $variants.Keys)
        {
            $st = & $variants[$vk] 'staff'; $pt = & $variants[$vk] 'participant'
            [pscustomobject]@{ k = "$vk/Survey"; r = (Invoke-Api 'GET' 'Survey' 'GetSurveys' 'eventScope=1' $null $st).Status; w = (Invoke-Api 'POST' 'Survey' 'SaveSurvey' '' (Survey-Body "$prefix Anon" $evA 1 1 (Std-Questions)) $st).Status }
            [pscustomobject]@{ k = "$vk/Evaluation"; r = (Invoke-Api 'GET' 'Evaluation' 'GetEvaluations' '' $null $st).Status; w = (Invoke-Api 'POST' 'Evaluation' 'SaveEvaluation' "eventId=$evA" @{ surveyId = $sEval; answers = @() } $st).Status }
            [pscustomobject]@{ k = "$vk/ParticipantSurvey"; r = (Invoke-Api 'GET' 'ParticipantSurvey' 'GetMySurveys' "bookingId=$b1" $null $pt).Status; w = (Invoke-Api 'POST' 'ParticipantSurvey' 'SaveMySurvey' "bookingId=$b1&surveyId=$sDef" @{ answers = @() } $pt).Status }
        }
        Add-Case 'E9-140' 'Tokens on all three controllers (a read and a write each): no token, a token signed with ANOTHER key, an expired token, an unsigned (alg none) token and garbage are all 401 and change nothing' '401 x30; snapshot same' "$(@($kres | Where-Object { $_.r -ne 401 -or $_.w -ne 401 } | ForEach-Object { "$($_.k) r=$($_.r) w=$($_.w)" }) -join '; ')ok=$(@($kres | Where-Object { $_.r -eq 401 -and $_.w -eq 401 }).Count)/15 pairs; snapshot same=$($snapK -eq (Snap))" (@($kres | Where-Object { $_.r -ne 401 -or $_.w -ne 401 }).Count -eq 0 -and $snapK -eq (Snap))
        $realStaff = New-ForgedToken $uid.admin $mail.admin 2 $orgA
        $x1 = Invoke-Api 'GET' 'ParticipantSurvey' 'GetMySurveys' "bookingId=$b1" $null $realStaff
        $x2 = Invoke-Api 'GET' 'Survey' 'GetSurveys' 'eventScope=1' $null (New-ForgedParticipantToken $p1 $mail.p1)
        $x3 = Invoke-Api 'GET' 'Evaluation' 'GetEvaluations' '' $null (New-ForgedParticipantToken $p1 $mail.p1)
        Add-Case 'E9-141' 'A correctly signed STAFF token on the participant controller, and a correctly signed PARTICIPANT token on the staff controllers, are 401 (the audience separates them)' '401 x3' "$($x1.Status) $($x2.Status) $($x3.Status)" ($x1.Status -eq 401 -and $x2.Status -eq 401 -and $x3.Status -eq 401)
    }
    catch { Add-Case 'E9-14x' 'Tokens (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region LICENCE of the organisation, deleted account (the one allowed UPDATE: DMSEndDate of the script's own organisation A)
    try
    {
        $okBefore = Invoke-Api 'GET' 'Survey' 'GetSurveys' 'eventScope=1&audience=1' $null $adminToken
        $snapL = Snap
        Invoke-Sql "UPDATE dbo.Organizations SET DMSEndDate = DATEADD(day, -1, CAST(GETDATE() AS date)) WHERE OrganizationId = $orgA;" | Out-Null
        $lic = [ordered]@{
            'Survey read'       = (Invoke-Api 'GET' 'Survey' 'GetSurveys' 'eventScope=1&audience=1' $null $adminToken)
            'Survey write'      = (Invoke-Api 'POST' 'Survey' 'SaveSurvey' '' (Survey-Body "$prefix Expired" $evA 1 1 (Std-Questions)) $adminToken)
            'Survey image'      = (Invoke-Api 'GET' 'Survey' 'GetSurveyImage' "id=$sDef" $null $adminToken)
            'Evaluation read'   = (Invoke-Api 'GET' 'Evaluation' 'GetEvaluations' '' $null $adminToken)
            'Evaluation write'  = (Invoke-Api 'POST' 'Evaluation' 'SaveEvaluation' "eventId=$evA" @{ surveyId = $sEval; answers = @() } $adminToken)
        }
        $licSign = Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin; password = $passAdmin } ''
        $licB = Invoke-Api 'GET' 'Survey' 'GetSurveys' 'eventScope=1&audience=1' $null $admin2Token
        $licP = Invoke-Api 'GET' 'ParticipantSurvey' 'GetMySurveys' "bookingId=$b1" $null $p1Token
        $snapL2 = Snap
        Invoke-Sql "UPDATE dbo.Organizations SET DMSEndDate = DATEADD(day, 30, CAST(GETDATE() AS date)) WHERE OrganizationId = $orgA;" | Out-Null
        $licBack = Invoke-Api 'GET' 'Survey' 'GetSurveys' 'eventScope=1&audience=1' $null $adminToken
        Add-Case 'E9-150' 'Expired licence of the organisation (DMSEndDate of organisation A set to yesterday by SQL): the STAFF side is refused 403 on both staff controllers (reads, writes, the survey image) with a token issued before; a new staff sign-in is 403 Your Account Is Disabled. Contact Your Administrator.; organisation B is unaffected (200); nothing is written; the participant side does not check the licence (200); after the licence is renewed the same token works again (200)' '403 x5; sign-in 403; B 200; participant 200; renewed 200; unchanged' "before $($okBefore.Status); $(($lic.Keys | ForEach-Object { "$_=$($lic[$_].Status)" }) -join ' '); sign-in $(S $licSign); B $($licB.Status); participant $($licP.Status); renewed $($licBack.Status); snapshot same=$($snapL -eq $snapL2)" ($okBefore.Status -eq 200 -and @($lic.Keys | Where-Object { $lic[$_].Status -ne 403 }).Count -eq 0 -and $licSign.Status -eq 403 -and $licSign.Message -ceq 'Your Account Is Disabled. Contact Your Administrator.' -and $licB.Status -eq 200 -and $licP.Status -eq 200 -and $licBack.Status -eq 200 -and $snapL -eq $snapL2)

        $gb = Invoke-Api 'GET' 'Survey' 'GetSurveys' 'eventScope=1&audience=1' $null $goneToken
        $gc = Invoke-Api 'GET' 'Evaluation' 'GetEvaluations' '' $null $goneToken
        Invoke-Sql "DELETE FROM dbo.UserDetails WHERE Email = '$($mail.gone)';" | Out-Null
        $snapG = Snap
        $gone = [ordered]@{
            'Survey read'       = (Invoke-Api 'GET' 'Survey' 'GetSurveys' 'eventScope=1&audience=1' $null $goneToken)
            'Survey write'      = (Invoke-Api 'POST' 'Survey' 'SaveSurvey' '' (Survey-Body "$prefix Gone" $evA 1 1 (Std-Questions)) $goneToken)
            'Evaluation read'   = (Invoke-Api 'GET' 'Evaluation' 'GetEvaluations' '' $null $goneToken)
            'Evaluation write'  = (Invoke-Api 'POST' 'Evaluation' 'SaveEvaluation' "eventId=$evA" @{ surveyId = $sEval; answers = @() } $goneToken)
        }
        $goneSign = Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.gone; password = $passAdmin } ''
        Add-Case 'E9-151' 'A staff account deleted afterwards (fixture row DELETEd): its still-valid token is refused 403 on both staff controllers (reads and writes), nothing is written, no call is a 5xx, and a new sign-in fails; the same token worked before (200)' 'before 200; after 403 x4; sign-in not 200; unchanged' "before $($gb.Status)/$($gc.Status); $(($gone.Keys | ForEach-Object { "$_=$($gone[$_].Status)" }) -join ' '); sign-in $($goneSign.Status); snapshot same=$($snapG -eq (Snap))" ($gb.Status -eq 200 -and $gc.Status -eq 200 -and @($gone.Keys | Where-Object { $gone[$_].Status -ne 403 }).Count -eq 0 -and $goneSign.Status -ne 200 -and $snapG -eq (Snap))
    }
    catch { Add-Case 'E9-15x' 'Licence / deleted account (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region PAGING of the volume lists (event A survey list, 23 surveys inserted through the API is slow: the paging of 3 surveys is E9-22; here the page count and the sort whitelist)
    try
    {
        $p1r = Invoke-Api 'GET' 'Survey' 'GetSurveys' 'eventScope=2&audience=1&pageNumber=1&pageSize=1&sortBy=title' $null $adminToken
        $p2r = Invoke-Api 'GET' 'Survey' 'GetSurveys' 'eventScope=2&audience=1&pageNumber=2&pageSize=1&sortBy=title' $null $adminToken
        $p9r = Invoke-Api 'GET' 'Survey' 'GetSurveys' 'eventScope=2&audience=1&pageNumber=9&pageSize=1&sortBy=title' $null $adminToken
        $unk = Invoke-Api 'GET' 'Survey' 'GetSurveys' 'eventScope=1&audience=1&pageNumber=1&pageSize=20&sortBy=nonsense' $null $adminToken
        $desc = Invoke-Api 'GET' 'Survey' 'GetSurveys' 'eventScope=1&audience=1&pageNumber=1&pageSize=20&sortBy=title&sortDescending=true' $null $adminToken
        $asc = Invoke-Api 'GET' 'Survey' 'GetSurveys' 'eventScope=1&audience=1&pageNumber=1&pageSize=20&sortBy=title&sortDescending=false' $null $adminToken
        Add-Case 'E9-160' 'Paging and sort of the survey list: pages of 1 are one row each and the total count is the same on every page; a page past the end is 200 with no rows; an unknown sortBy falls back to the default (200); title ascending and descending are mirror orders' '200 each; totals equal; page 9 empty; mirror' "$($p1r.Status)/$($p2r.Status)/$($p9r.Status) rows $(@($p1r.Data.items).Count)/$(@($p2r.Data.items).Count)/$(@($p9r.Data.items).Count) totals $($p1r.Data.totalCount)/$($p2r.Data.totalCount); unknown sort $($unk.Status); asc=$(@($asc.Data.items | ForEach-Object { $_.id }) -join ',') desc=$(@($desc.Data.items | ForEach-Object { $_.id }) -join ',')" ($p1r.Status -eq 200 -and $p2r.Status -eq 200 -and $p9r.Status -eq 200 -and @($p1r.Data.items).Count -eq 1 -and @($p2r.Data.items).Count -le 1 -and @($p9r.Data.items).Count -eq 0 -and $p1r.Data.totalCount -eq $p2r.Data.totalCount -and $unk.Status -eq 200 -and (@($asc.Data.items | ForEach-Object { $_.id }) -join ',') -eq ((@($desc.Data.items | ForEach-Object { $_.id }))[-1..-(@($desc.Data.items).Count)] -join ','))
    }
    catch { Add-Case 'E9-16x' 'Paging (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion
}
catch
{
    Add-Case 'E9-ERR' 'The script stopped on an error' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false
}
finally
{
    #region Cleanup: rows by this run's own organisations / events / participants; survey image files by their exact names
    $left = '?'; $filesLeft = '?'
    try
    {
        # survey cover images still referenced by a row of this run (a deleted survey keeps its file name) are removed by their exact names
        try { foreach ($n in @(Rows "SELECT ImageFile FROM dbo.Survey WHERE OrgId IN ($orgSel) AND ImageFile IS NOT NULL")) { $f = Join-Path $SurveyDir $n.Trim(); if (Test-Path $f) { Remove-Item $f -Force } } } catch { }
        $cleanup = @"
DELETE FROM Event.SurveyInvitation WHERE SurveyId IN ($svSel);
DELETE a FROM dbo.SurveyAnswer AS a INNER JOIN dbo.SurveyResponse AS r ON r.Id = a.ResponseId WHERE r.SurveyId IN ($svSel);
DELETE FROM dbo.SurveyResponse WHERE SurveyId IN ($svSel);
DELETE o FROM dbo.SurveyOption AS o INNER JOIN dbo.SurveyQuestion AS q ON q.Id = o.QuestionId WHERE q.SurveyId IN ($svSel);
DELETE FROM dbo.SurveyQuestion WHERE SurveyId IN ($svSel);
DELETE FROM dbo.Survey WHERE OrgId IN ($orgSel);
DELETE FROM Event.Attendee WHERE EventId IN ($evSel);
DELETE bi FROM Event.BookingItem AS bi INNER JOIN Event.Booking AS b ON b.Id = bi.BookingId WHERE b.EventId IN ($evSel);
DELETE FROM Event.Booking WHERE EventId IN ($evSel);
DELETE FROM Event.Participant WHERE Email LIKE N'$tag.%$domain';
DELETE FROM Event.Ticket WHERE EventId IN ($evSel);
DELETE FROM Event.EventSetting WHERE EventId IN ($evSel);
DELETE FROM Event.EventDetail WHERE EventId IN ($evSel);
DELETE FROM dbo.Event WHERE OrgId IN ($orgSel);
DELETE FROM Event.SupportData WHERE OrgId IN ($orgSel);
DELETE FROM Event.SupportDataSeed WHERE OrgId IN ($orgSel);
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org P9 $tag %';
SELECT CAST((SELECT COUNT(*) FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org P9 $tag %') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain') + (SELECT COUNT(*) FROM Event.Participant WHERE Email LIKE N'$tag.%$domain') + (SELECT COUNT(*) FROM dbo.Event WHERE Name LIKE '$prefix %') + (SELECT COUNT(*) FROM Event.SupportData WHERE Name LIKE N'E2E % $tag') + (SELECT COUNT(*) FROM dbo.Survey WHERE OrgId NOT IN (SELECT OrganizationId FROM dbo.Organizations)) + (SELECT COUNT(*) FROM dbo.SurveyResponse WHERE SurveyId NOT IN (SELECT Id FROM dbo.Survey)) + (SELECT COUNT(*) FROM Event.SurveyInvitation WHERE SurveyId NOT IN (SELECT Id FROM dbo.Survey)) + (SELECT COUNT(*) FROM Event.Booking WHERE BookingCode LIKE 'B${digits}%') + (SELECT COUNT(*) FROM Event.Ticket WHERE Barcode LIKE 'T${digits}%') AS varchar(12));
"@
        $left = Get-Scalar $cleanup
        $filesLeft = (Files-OnDisk) - $filesBefore
    }
    catch { $left = "cleanup failed: $($_.Exception.Message)" }
    Add-Case 'E9-198' 'Cleanup of files: no survey image file of this run remains under Doc_BasePath (the number of files in the folder is what it was before the run)' '0 files of this run remain' "files now minus before = $filesLeft" ($filesLeft -eq 0)
    Add-Case 'E9-199' 'Cleanup: the test organisations, accounts, participants, events (settings, details), tickets, bookings, attendees, surveys, responses, invitations and support data are removed and no row of this run is left' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

foreach ($c in $results) { if ($c.Status -eq 'Pass') { "{0,-8} Pass  {1}" -f $c.Id, $c.Case; if ($ShowActual) { "           actual:   $($c.Actual)" } } else { "{0,-8} {1}  {2}`n           expected: {3}`n           actual:   {4}" -f $c.Id, $c.Status, $c.Case, $c.Expected, $c.Actual } }
$failed = @($results | Where-Object { $_.Status -eq 'Fail' }).Count
$na = @($results | Where-Object { $_.Status -eq 'N/A' }).Count
"Base URL: $BaseUrl    Tag: $tag    Cases: $($results.Count)    Passed: $($results.Count - $failed - $na)    Failed: $failed    N/A: $na"
if ($failed -gt 0) { exit 1 }
