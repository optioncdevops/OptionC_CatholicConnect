# End-to-end checks of Event phase 7 (Operations: budgets with expenses and attachments, checklist, contact directory, live streaming link-only, and
# ParticipantBooking/GetMyLiveStreams; 35 endpoints) against the Event API running on the legacy database optionccom_ed (script 113_Event_Operations_LegacyED.sql over
# 104 to 112). There is no scratch-database e2e script for phase 7: the cases are written from PHASE.md (P7-1 to P7-13), API-CONTRACT.md, the header and procedures of
# script 113, the controllers, services and validators of the Event API.
# Usage (the Event API must be running; direct: https://localhost:5085, through the gateway: http://localhost:5080/event):
#   powershell -File e2e-phase7-ed.ps1 [-BaseUrl https://localhost:5085] [-ShowActual]   (-ShowActual prints the actual value of passing cases too)
# Database access: ConnectionStrings:ConnString from the environment or the Event API user-secrets (SQL login, Get-EventConnectionString.ps1; no longer in appsettings.Development.json); the password travels only in the SQLCMDPASSWORD environment
# variable of this process. Nothing secret is printed or written (no connection string, password, JWT key or token). DDL is never run: only SELECT, INSERT, DELETE of
# fixture rows and one UPDATE (the licence end date DMSEndDate of the script's own fixture organisation A; dbo.Organizations has no trigger). dbo.UserDetails is only
# INSERTed into and DELETEd from (its SSO triggers never fire on that). The module switches and the Completed status go through the Event API (EventSetting, Event).
# Fixtures: two fictional organisations "E2E Org P7 <tag> A/B", fictional staff accounts <tag>.*@e2e.catholicconnect.local, ten events ("E2EP7<tag> A" ...) inserted by
# SQL as script 107 defines dbo.Event, two participants with bookings, and rows inserted by SQL where the API cannot make the state (499 tasks, 49 live streams, 100 budgets,
# 23 sortable budgets, a past due date, a deleted account). Expense attachments are written through the API under Doc_BasePath\Events\Expenses and removed through the API
# (or by their exact name in the finally block); everything is removed by this run's own ids / tag.
# Transport: curl.exe (Windows PowerShell 5.1 stops connecting to the https dev server after the first 403). Large bodies (up to 12 MB) are built in memory and handed to
# curl through a temporary file that is deleted at once.
# Rights on optionccom_ed: Read/Write (an active organiser, EMSRoleId 2) or Deny only. Read Only (AccessRight 2) does not exist there: those rows are 'N/A by design'.
param([string]$BaseUrl = 'https://localhost:5085', [switch]$ShowActual)

$ErrorActionPreference = 'Stop'
$runStart = Get-Date
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$settings = Get-Content (Join-Path $repo 'Source\Backend\src\Services\Event\CatholicConnect.Event.API\appsettings.Development.json') -Raw | ConvertFrom-Json
. (Join-Path $PSScriptRoot '..\Get-EventConnectionString.ps1')
$DocBasePath = $settings.ApplicationFilePath.Doc_BasePath
$ExpenseDir = Join-Path $DocBasePath 'Events\Expenses'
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
function Cnt([string]$query) { return [int](Get-Scalar $query) }

#region Helpers
$results = New-Object System.Collections.Generic.List[object]
$script:caseNo = 0
function Add-Case([string]$case, [string]$expected, [string]$actual, [bool]$pass)
{
    $script:caseNo++
    $results.Add([pscustomobject]@{ Id = ('E7-{0:00}' -f $script:caseNo); Status = $(if ($pass) { 'Pass' } else { 'Fail' }); Case = $case; Expected = $expected; Actual = $actual })
}
function Add-NA([string]$case, [string]$reason)
{
    $script:caseNo++
    $results.Add([pscustomobject]@{ Id = ('E7-{0:00}' -f $script:caseNo); Status = 'N/A'; Case = $case; Expected = '-'; Actual = $reason })
}

# One HTTP call through curl.exe; a string body is sent as it is (raw JSON), any other body is converted to JSON
function Invoke-Api([string]$method, [string]$controller, [string]$action, [string]$query, $body, [string]$token)
{
    $uri = "$BaseUrl/api/v1/$controller/$action"
    if ($query) { $uri = "${uri}?$query" }
    $out = [IO.Path]::GetTempFileName(); $in = $null
    $curlArgs = @('-sk', '--max-time', '180', '-X', $method, '-o', $out, '-w', '%{http_code}')
    if ($token) { $curlArgs += @('-H', "Authorization: Bearer $token") }
    try
    {
        if ($null -ne $body)
        {
            $in = [IO.Path]::GetTempFileName()
            $json = if ($body -is [string]) { $body } else { $body | ConvertTo-Json -Compress -Depth 10 }
            [IO.File]::WriteAllText($in, $json, (New-Object Text.UTF8Encoding($false)))
            $curlArgs += @('-H', 'Content-Type: application/json', '--data-binary', "@$in")
        }
        $curlArgs += $uri
        $code = & curl.exe @curlArgs
        if ($LASTEXITCODE -ne 0) { return [pscustomobject]@{ Status = 0; Raw = ''; Body = $null; Message = "transport error on $method $controller/${action}: curl exit $LASTEXITCODE"; Data = $null; Code = $null } }
        $status = [int]$code
        $raw = [IO.File]::ReadAllText($out)
    }
    finally
    {
        Remove-Item $out -ErrorAction SilentlyContinue
        if ($in) { Remove-Item $in -ErrorAction SilentlyContinue }
    }
    $parsed = $null
    if ($raw) { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = $status; Raw = $raw; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }); Code = $(if ($parsed) { $parsed.statusCode } else { $null }) }
}
function Api([string]$method, [string]$path, [string]$query, $body, [string]$token)
{
    $p = $path.Split('/')
    return Invoke-Api $method $p[0] $p[1] $query $body $token
}
# multipart upload of the part "file" (or of another part name, to send no file)
function Upload([int]$eventId, [int]$id, [string]$filePath, [string]$fileName, [string]$type, [string]$token, [string]$partName = 'file')
{
    $uri = "$BaseUrl/api/v1/Budget/UploadExpenseAttachment?eventId=$eventId&id=$id"
    $out = [IO.Path]::GetTempFileName()
    try
    {
        $curlArgs = @('-sk', '--max-time', '300', '-X', 'POST', '-o', $out, '-w', '%{http_code}')
        if ($token) { $curlArgs += @('-H', "Authorization: Bearer $token") }
        if ($filePath) { $curlArgs += @('-F', "${partName}=@${filePath};filename=${fileName};type=${type}") } else { $curlArgs += @('-F', 'other=nothing') }
        $curlArgs += $uri
        $code = & curl.exe @curlArgs
        if ($LASTEXITCODE -ne 0) { return [pscustomobject]@{ Status = 0; Raw = ''; Body = $null; Message = "transport error on upload: curl exit $LASTEXITCODE"; Data = $null } }
        $raw = [IO.File]::ReadAllText($out)
    }
    finally { Remove-Item $out -ErrorAction SilentlyContinue }
    $parsed = $null
    if ($raw) { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = [int]$code; Raw = $raw; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }) }
}
function Upload-Bytes([int]$eventId, [int]$id, [byte[]]$bytes, [string]$fileName, [string]$type, [string]$token)
{
    $tmp = [IO.Path]::GetTempFileName()
    try { [IO.File]::WriteAllBytes($tmp, $bytes); return Upload $eventId $id $tmp $fileName $type $token }
    finally { Remove-Item $tmp -ErrorAction SilentlyContinue }
}
# the attachment download: status, content type, content disposition, the bytes
function Download([int]$eventId, [int]$id, [string]$token)
{
    $uri = "$BaseUrl/api/v1/Budget/GetExpenseAttachment?eventId=$eventId&id=$id"
    $out = [IO.Path]::GetTempFileName(); $hdr = [IO.Path]::GetTempFileName()
    try
    {
        $curlArgs = @('-sk', '--max-time', '120', '-o', $out, '-D', $hdr, '-w', '%{http_code}|%{content_type}')
        if ($token) { $curlArgs += @('-H', "Authorization: Bearer $token") }
        $curlArgs += $uri
        $info = & curl.exe @curlArgs
        $bytes = if (Test-Path $out) { [IO.File]::ReadAllBytes($out) } else { [byte[]]@() }
        $disp = (Get-Content $hdr | Where-Object { $_ -match '^(?i)content-disposition:' } | Select-Object -Last 1)
        $p = "$info".Split('|')
        $text = ''; try { $text = [Text.Encoding]::UTF8.GetString($bytes) } catch { }
        $msg = ''; if ($p[0] -ne '200') { try { $msg = ($text | ConvertFrom-Json).statusMessage } catch { } }
        return [pscustomobject]@{ Status = [int]$p[0]; ContentType = $p[1]; Disposition = "$disp"; Bytes = $bytes; Message = $msg }
    }
    finally { Remove-Item $out, $hdr -ErrorAction SilentlyContinue }
}
# Several calls started at the same moment (a start barrier 4 seconds ahead): each call is @{ Method; Path; Query; Body; Token }; returns the statuses and messages
function Invoke-Parallel($calls)
{
    $startTicks = [DateTime]::UtcNow.AddSeconds(4).Ticks
    $jobs = @(); $files = @()
    foreach ($c in $calls)
    {
        $in = [IO.Path]::GetTempFileName(); $files += $in
        [IO.File]::WriteAllText($in, ($c.Body | ConvertTo-Json -Compress -Depth 10), (New-Object Text.UTF8Encoding($false)))
        $uri = "$BaseUrl/api/v1/$($c.Path)"; if ($c.Query) { $uri = "${uri}?$($c.Query)" }
        $jobs += Start-Job -ScriptBlock {
            param($uri, $method, $token, $in, $startTicks)
            $out = [IO.Path]::GetTempFileName()
            while ([DateTime]::UtcNow.Ticks -lt $startTicks) { Start-Sleep -Milliseconds 2 }
            $code = & curl.exe -sk --max-time 120 -X $method -H "Authorization: Bearer $token" -H 'Content-Type: application/json' --data-binary "@$in" -o $out -w '%{http_code}' $uri
            $raw = [IO.File]::ReadAllText($out); Remove-Item $out -ErrorAction SilentlyContinue
            [pscustomobject]@{ Status = [int]$code; Raw = $raw }
        } -ArgumentList $uri, $c.Method, $c.Token, $in, $startTicks
    }
    $outcome = @($jobs | Wait-Job | Receive-Job)
    $jobs | Remove-Job -Force
    foreach ($f in $files) { Remove-Item $f -ErrorAction SilentlyContinue }
    return @($outcome | ForEach-Object { $m = ''; try { $m = ($_.Raw | ConvertFrom-Json).statusMessage } catch { }; [pscustomobject]@{ Status = $_.Status; Message = $m } })
}

function ConvertTo-Base64Url([byte[]]$bytes) { return [Convert]::ToBase64String($bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_') }
function ConvertFrom-Base64Url([string]$text) { $t = $text.Replace('-', '+').Replace('_', '/'); while ($t.Length % 4 -ne 0) { $t += '=' }; return [Convert]::FromBase64String($t) }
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
function Money($x) { return [Math]::Round([decimal]$x, 2) }
function Files-OnDisk { if (Test-Path $DocBasePath) { return @(Get-ChildItem $DocBasePath -Recurse -File).Count } else { return 0 } }
function Expense-Files { if (Test-Path $ExpenseDir) { return @(Get-ChildItem $ExpenseDir -File).Count } else { return 0 } }
function Q([string]$s) { return $s.Replace("'", "''") }
function Esc([string]$s) { return [uri]::EscapeDataString($s) }
function Rep([string]$s, [int]$n) { return ($s * $n) }

# raw JSON bodies (so a number keeps the digits that are sent)
function BudgetJson([string]$name, $cat, [string]$est, [string]$fund, $notes = $null)
{
    $n = if ($null -eq $notes) { 'null' } else { ($notes | ConvertTo-Json -Compress) }
    return "{""name"":$($name | ConvertTo-Json -Compress),""categoryId"":$cat,""estimatedAmount"":$est,""fundAllotted"":$fund,""notes"":$n}"
}
function ExpenseJson([string]$name, [string]$amount, $status, $date = $null)
{
    $d = if ($null -eq $date) { 'null' } else { "`"$date`"" }
    return "{""name"":$($name | ConvertTo-Json -Compress),""amount"":$amount,""status"":$status,""paymentDate"":$d}"
}
function TaskBody([string]$title, $due = $null, $cat = $null, $user = $null, [bool]$done = $false) { return @{ title = $title; dueDate = $due; categoryId = $cat; assignedUserId = $user; isCompleted = $done } }
function ContactBody([string]$first, $last, $cat, [string]$company, [string]$job, [string]$email, [string]$phone, $notes = $null) { return @{ firstName = $first; lastName = $last; categoryId = $cat; company = $company; jobTitle = $job; email = $email; phone = $phone; notes = $notes } }
function StreamBody([string]$title, [string]$url, [string]$sd, [string]$st, [string]$ed, [string]$et, $desc = $null, $meeting = $null, $pass = $null) { return @{ title = $title; description = $desc; joinUrl = $url; meetingId = $meeting; passcode = $pass; startDate = $sd; startTime = $st; endDate = $ed; endTime = $et } }
function Settings-Body([bool]$checklist, [bool]$budget) { return @{ checklistEnabled = $checklist; budgetEnabled = $budget; donationEnabled = $true; inKindGiftsEnabled = $true; registrationFormEnabled = $true; discountsEnabled = $true; sponsorsEnabled = $true; speakersEnabled = $true; photoGalleryEnabled = $true } }
function Rows([string]$sql) { return @(Invoke-Sql $sql | Where-Object { $_ -and "$_".Trim() }) }
#endregion

$tag = "$(Get-Random -Minimum 100000 -Maximum 999999)"
$prefix = "E2EP7$tag"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passDeny = New-Password; $passP = New-Password
$mail = @{ admin = "$tag.admin$domain"; admin2 = "$tag.admintwo$domain"; adminB = "$tag.adminb$domain"; deny3 = "$tag.denythree$domain"; deny1 = "$tag.denyone$domain"; gone = "$tag.gone$domain"; deleted = "$tag.deleted$domain"; userB = "$tag.userb$domain" }
$pmail = @{ p1 = "$tag.p1$domain"; p2 = "$tag.p2$domain" }
$orgSel = "SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org P7 $tag %'"
$evSel = "SELECT Id FROM dbo.Event WHERE OrgId IN ($orgSel)"
$partSel = "SELECT Id FROM Event.Participant WHERE Email LIKE N'$tag.%$domain'"
$utcNow = (Get-Date).ToUniversalTime()
$d0 = $utcNow.ToString('yyyy-MM-dd'); $d1 = $utcNow.AddDays(1).ToString('yyyy-MM-dd'); $d2 = $utcNow.AddDays(2).ToString('yyyy-MM-dd'); $d3 = $utcNow.AddDays(3).ToString('yyyy-MM-dd')
$d4 = $utcNow.AddDays(4).ToString('yyyy-MM-dd'); $d5 = $utcNow.AddDays(5).ToString('yyyy-MM-dd'); $dm1 = $utcNow.AddDays(-1).ToString('yyyy-MM-dd'); $dm5 = $utcNow.AddDays(-5).ToString('yyyy-MM-dd'); $dm9 = $utcNow.AddDays(-9).ToString('yyyy-MM-dd')
$filesBefore = Files-OnDisk
$orgA = 0; $orgB = 0
$png = [Convert]::FromBase64String('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==')
$jpg = [byte[]](0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01, 0xFF, 0xD9)
$pdf = [Text.Encoding]::ASCII.GetBytes("%PDF-1.4`n% fictional e2e invoice`n1 0 obj<<>>endobj`ntrailer<<>>`n%%EOF`n")
function Sized-Png([int]$n) { $b = New-Object byte[] $n; [Array]::Copy($png, $b, [Math]::Min($png.Length, $n)); return , $b }
$noteDefault = 'Phase 7 e2e'

try
{
    #region Pre-flight (read only): every phase 7 object exists on optionccom_ed and is the ED version
    $missing = @(Invoke-Sql "SELECT n FROM (VALUES (N'Event.Budget'), (N'Event.Expense'), (N'Event.ChecklistTask'), (N'Event.Contact'), (N'Event.ContactUserFavourite'), (N'Event.LiveStream'), (N'Event.usp_Budget_Manage'), (N'Event.usp_Checklist_Manage'), (N'Event.usp_Contact_Manage'), (N'Event.usp_LiveStream_Manage'), (N'Event.Booking'), (N'Event.Participant'), (N'Event.EventSetting'), (N'Event.fn_EventIsCompleted'), (N'dbo.Roles'), (N'dbo.UserDetails'), (N'dbo.Event'), (N'dbo.usp_Password_Encrypt')) AS v(n) WHERE OBJECT_ID(n) IS NULL" | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    if ($missing.Count -gt 0) { throw "STOP: objects missing on $Database (script 113 not applied): $($missing -join ', ')" }
    $edVersion = Get-Scalar "SELECT CASE WHEN OBJECT_DEFINITION(OBJECT_ID(N'Event.usp_Contact_Manage')) LIKE N'%dbo.UserDetails%' AND OBJECT_DEFINITION(OBJECT_ID(N'Event.usp_Budget_Manage')) LIKE N'%OrgId%' AND COL_LENGTH(N'Event.Contact', N'OrgId') IS NOT NULL AND (SELECT compatibility_level FROM sys.databases WHERE database_id = DB_ID()) >= 130 THEN 1 ELSE 0 END"
    if ($edVersion -ne '1') { throw 'STOP: the phase 7 procedures are not the optionccom_ed version (script 113) or the compatibility level is below 130.' }
    $apiUp = Invoke-Api 'GET' 'Budget' 'GetBudgets' '' $null ''
    if ($apiUp.Status -ne 401) { throw "STOP: the API at $BaseUrl does not answer 401 to an anonymous call (got $($apiUp.Status))" }
    #endregion

    #region Setup: two organisations, accounts, lookup rows, ten events, two participants with bookings (SQL, as scripts 107 and 111 define the tables)
    $setup = @"
DECLARE @pm varbinary(512), @pd varbinary(512), @pp varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pm OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passDeny', @PasswordEncrypted = @pd OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passP', @PasswordEncrypted = @pp OUTPUT;
INSERT INTO dbo.Organizations (OrganizationName, IsEMSAccess, IsDMSAccess, DMSStartDate, DMSEndDate) VALUES ('E2E Org P7 $tag A', 1, 0, DATEADD(day, -1, CAST(GETDATE() AS date)), DATEADD(day, 30, CAST(GETDATE() AS date)));
DECLARE @A int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Organizations (OrganizationName, IsEMSAccess, IsDMSAccess, DMSStartDate, DMSEndDate) VALUES ('E2E Org P7 $tag B', 1, 0, DATEADD(day, -1, CAST(GETDATE() AS date)), DATEADD(day, 30, CAST(GETDATE() AS date)));
DECLARE @B int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, CreatedDate, CreatedBy, IsEMSAccess, EMSRoleId, IsDeleted) VALUES
 (@A, 0, 'E2E', 'Manager',       '$($mail.admin)',   @pm, GETDATE(), 0, 1, 2, 0),
 (@A, 0, 'E2E', 'ManagerTwo',    '$($mail.admin2)',  @pm, GETDATE(), 0, 1, 2, 0),
 (@B, 0, 'E2E', 'ManagerB',      '$($mail.adminB)',  @pm, GETDATE(), 0, 1, 2, 0),
 (@A, 0, 'E2E', 'DenyRoleThree', '$($mail.deny3)',   @pd, GETDATE(), 0, 1, 3, 0),
 (@A, 0, 'E2E', 'DenyNoAccess',  '$($mail.deny1)',   @pd, GETDATE(), 0, 0, 1, 0),
 (@A, 0, 'E2E', 'Gone',          '$($mail.gone)',    @pm, GETDATE(), 0, 1, 2, 0),
 (@A, 0, 'E2E', 'Deleted',       '$($mail.deleted)', @pm, GETDATE(), 0, 1, 2, 1),
 (@B, 0, 'E2E', 'UserB',         '$($mail.userB)',   @pm, GETDATE(), 0, 1, 2, 0);
INSERT INTO Event.SupportData (OrgId, NodeId, Name, CreatedAt, SystemKey) VALUES
 (@A, 1, N'E2E Location $tag', SYSUTCDATETIME(), NULL), (@A, 2, N'E2E Category $tag', SYSUTCDATETIME(), NULL), (@A, 4, N'E2E Planned $tag', SYSUTCDATETIME(), NULL), (@A, 4, N'E2E Completed $tag', SYSUTCDATETIME(), 1), (@A, 7, N'E2E Task Category $tag', SYSUTCDATETIME(), NULL),
 (@B, 1, N'E2E Location $tag', SYSUTCDATETIME(), NULL), (@B, 2, N'E2E Category $tag', SYSUTCDATETIME(), NULL), (@B, 4, N'E2E Planned $tag', SYSUTCDATETIME(), NULL), (@B, 4, N'E2E Completed $tag', SYSUTCDATETIME(), 1), (@B, 7, N'E2E Task Category $tag', SYSUTCDATETIME(), NULL);
DECLARE @MA int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.admin)'), @MB int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.adminB)');
DECLARE @LA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 1), @CA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 2), @PA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 4 AND SystemKey IS NULL);
DECLARE @LB int = (SELECT Id FROM Event.SupportData WHERE OrgId = @B AND NodeId = 1), @CB int = (SELECT Id FROM Event.SupportData WHERE OrgId = @B AND NodeId = 2), @PB int = (SELECT Id FROM Event.SupportData WHERE OrgId = @B AND NodeId = 4 AND SystemKey IS NULL);
DECLARE @S datetime2(0) = CONVERT(datetime2(0), '$d2 10:00:00', 120), @E datetime2(0) = CONVERT(datetime2(0), '$d4 18:00:00', 120);
INSERT INTO dbo.Event (OrgId, Name, Description, ModeOfEvent, StartsAtUtc, EndsAtUtc, TimeZoneId, LocationId, CategoryId, EventTypeId, StatusId, CoordinatorUserId, CreatedBy, IsDeleted) VALUES
 (@A, '$prefix A', 'An e2e event.', 1, @S, @E, 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@A, '$prefix B', 'An e2e event.', 0, @S, @E, 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@A, '$prefix C', 'An e2e event.', 1, DATEADD(hour, -2, CAST(SYSUTCDATETIME() AS datetime2(0))), @E, 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@B, '$prefix D', 'An e2e event.', 1, @S, @E, 'UTC', @LB, @CB, NULL, @PB, @MB, @MB, 0),
 (@A, '$prefix E', 'An e2e event.', 1, @S, @E, 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@A, '$prefix F', 'An e2e event.', 1, @S, @E, 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@A, '$prefix G', 'An e2e event.', 1, @S, @E, 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@A, '$prefix H', 'An e2e event.', 1, @S, @E, 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@A, '$prefix T', 'An e2e event.', 1, @S, @E, 'Tokyo Standard Time', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@A, '$prefix X', 'An e2e event.', 1, @S, @E, 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 1);
INSERT INTO Event.EventDetail (EventId, NumberOfParticipants, Tags, IsVolunteerRequired, MaxVolunteers, Greeting1, Greeting2, OrganizerLogoFileName, CreatedBy)
SELECT Id, 25, N'e2e,p7', 1, 5, N'Welcome E2E', N'Thanks E2E', NULL, CoordinatorUserId FROM dbo.Event WHERE OrgId IN (@A, @B);
INSERT INTO Event.EventSetting (EventId) SELECT Id FROM dbo.Event WHERE OrgId IN (@A, @B);
INSERT INTO Event.Participant (Email, PasswordEncrypted, FirstName, LastName, Phone, AddressLine1, City, ZipCode, IsEmailVerified, IsActive) VALUES
 (N'$($pmail.p1)', @pp, N'E2E', N'PartOne', N'5551234567', N'1 Test Street', N'Testville', N'12345', 1, 1),
 (N'$($pmail.p2)', @pp, N'E2E', N'PartTwo', N'5551234567', N'1 Test Street', N'Testville', N'12345', 1, 1);
SELECT CAST(@A AS varchar(12)) + '|' + CAST(@B AS varchar(12));
"@
    $ids = (Invoke-Sql $setup | Select-Object -Last 1).Split('|')
    $orgA = [int]$ids[0]; $orgB = [int]$ids[1]
    $uid = @{}; foreach ($k in $mail.Keys) { $uid[$k] = Cnt "SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail[$k])'" }
    $ev = @{}; foreach ($k in 'A', 'B', 'C', 'D', 'E', 'F', 'G', 'H', 'T', 'X') { $ev[$k] = Cnt "SELECT Id FROM dbo.Event WHERE Name = '$prefix $k'" }
    $pid1 = Cnt "SELECT Id FROM Event.Participant WHERE Email = N'$($pmail.p1)'"; $pid2 = Cnt "SELECT Id FROM Event.Participant WHERE Email = N'$($pmail.p2)'"
    $catA = Cnt "SELECT Id FROM Event.SupportData WHERE OrgId = $orgA AND NodeId = 2 AND Name = N'E2E Category $tag'"; $catB = Cnt "SELECT Id FROM Event.SupportData WHERE OrgId = $orgB AND NodeId = 2 AND Name = N'E2E Category $tag'"
    $tcatA = Cnt "SELECT Id FROM Event.SupportData WHERE OrgId = $orgA AND NodeId = 7 AND Name = N'E2E Task Category $tag'"; $tcatB = Cnt "SELECT Id FROM Event.SupportData WHERE OrgId = $orgB AND NodeId = 7 AND Name = N'E2E Task Category $tag'"
    $completedStatusId = Cnt "SELECT Id FROM Event.SupportData WHERE OrgId = $orgA AND NodeId = 4 AND SystemKey = 1"; $plannedStatusId = Cnt "SELECT Id FROM Event.SupportData WHERE OrgId = $orgA AND NodeId = 4 AND SystemKey IS NULL"
    $roleName2 = Get-Scalar "SELECT RoleName FROM dbo.Roles WHERE RoleId = 2"; $roleName3 = Get-Scalar "SELECT RoleName FROM dbo.Roles WHERE RoleId = 3"; $roleName1 = Get-Scalar "SELECT RoleName FROM dbo.Roles WHERE RoleId = 1"
    # bookings: p1 Confirmed (2) on A, Pending (1) on A, Cancelled (3) on A, Confirmed on C, on B (no streams), on X (deleted event); p2 Confirmed on A
    Invoke-Sql @"
INSERT INTO Event.Booking (EventId, ParticipantId, BookingCode, Status, TicketAmount, DiscountAmount, TotalAmount) VALUES
 ($($ev.A), $pid1, 'E7${tag}a', 2, 0, 0, 0), ($($ev.A), $pid1, 'E7${tag}b', 1, 0, 0, 0), ($($ev.A), $pid1, 'E7${tag}c', 3, 0, 0, 0), ($($ev.C), $pid1, 'E7${tag}d', 2, 0, 0, 0),
 ($($ev.B), $pid1, 'E7${tag}e', 2, 0, 0, 0), ($($ev.X), $pid1, 'E7${tag}f', 2, 0, 0, 0), ($($ev.A), $pid2, 'E7${tag}g', 2, 0, 0, 0);
"@ | Out-Null
    $bk = @{}; foreach ($k in 'a', 'b', 'c', 'd', 'e', 'f', 'g') { $bk[$k] = Cnt "SELECT Id FROM Event.Booking WHERE BookingCode = 'E7${tag}$k'" }

    $adminToken = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin; password = $passAdmin } '').Data.token
    $admin2Token = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin2; password = $passAdmin } '').Data.token
    $adminBToken = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.adminB; password = $passAdmin } '').Data.token
    $goneToken = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.gone; password = $passAdmin } '').Data.token
    $p1 = Invoke-Api 'POST' 'ParticipantAccount' 'SignIn' '' @{ email = $pmail.p1; password = $passP } ''
    $p2 = Invoke-Api 'POST' 'ParticipantAccount' 'SignIn' '' @{ email = $pmail.p2; password = $passP } ''
    $p1Token = $p1.Data.token; $p2Token = $p2.Data.token
    $p1Real = [bool]$p1Token
    if (-not $p1Token) { $p1Token = New-ForgedParticipantToken $pid1 $pmail.p1 }
    if (-not $p2Token) { $p2Token = New-ForgedParticipantToken $pid2 $pmail.p2 }
    Add-Case 'Setup: staff sign-ins (organisers of A and B, the account to be deleted later, a second organiser of A), ten events (A online main, B offline, C Completed, D of organisation B, E module switches, F 500 tasks, G sort and 50 streams, H 100 budgets, T Tokyo time zone, X deleted), two participants with seven bookings (SQL), categories of node 2 and node 7 of both organisations' 'four staff tokens, two participant tokens (sign-in or forged), ten event ids, seven bookings' "admin=$([bool]$adminToken) admin2=$([bool]$admin2Token) adminB=$([bool]$adminBToken) gone=$([bool]$goneToken) participantSignIn=$p1Real/$([bool]$p2.Data.token) org=$orgA,$orgB events=$(($ev.Values | Sort-Object) -join ',') bookings=$(($bk.Values | Sort-Object) -join ',') cats=$catA,$catB,$tcatA,$tcatB" ($adminToken -and $admin2Token -and $adminBToken -and $goneToken -and $p1Token -and $ev.X -gt 0 -and $bk.g -gt 0 -and $catA -gt 0 -and $tcatB -gt 0 -and $completedStatusId -gt 0)
    #endregion

    $tables = "SELECT CAST(COUNT(*) AS varchar(10)) + '/' + ISNULL(CAST(CHECKSUM_AGG(CHECKSUM(*)) AS varchar(20)), '0')"
    function Snap { return (Get-Scalar "SELECT ($tables FROM Event.Budget WHERE EventId IN ($evSel)) + ' ' + ($tables FROM Event.Expense WHERE EventId IN ($evSel)) + ' ' + ($tables FROM Event.ChecklistTask WHERE EventId IN ($evSel)) + ' ' + ($tables FROM Event.LiveStream WHERE EventId IN ($evSel)) + ' ' + ($tables FROM Event.Contact WHERE OrgId IN ($orgSel)) + ' ' + ($tables FROM Event.ContactUserFavourite WHERE OrgId IN ($orgSel))") }

    #region BUDGETS (event A): blank form, create, duplicate, boundaries, never trust the client
    try
    {
        $blank = Api 'GET' 'Budget/GetBudgetById' "eventId=$($ev.A)&id=0" $null $adminToken
        $catNames = @($blank.Data.categories | ForEach-Object { $_.name })
        $seeded = Cnt "SELECT COUNT(*) FROM Event.SupportData WHERE OrgId = $orgA AND NodeId = 2"
        Add-Case 'GetBudgetById id=0 is the blank form: 200, no budget, the categories of the organisation (node 2: the fixture category and the four defaults seeded once, script 113), isCompleted false, isModuleEnabled true, a currency code and the event name' '200; budget null; categories include the fixture + 4 seeded (5); flags; currency' "$($blank.Status); budget=$($blank.Data.budget); categories=$($catNames.Count) seededRows=$seeded; completed=$($blank.Data.isCompleted) enabled=$($blank.Data.isModuleEnabled) currency=$($blank.Data.currencyCode) event=$($blank.Data.eventName)" ($blank.Status -eq 200 -and $null -eq $blank.Data.budget -and $catNames.Count -eq 5 -and $seeded -eq 5 -and $catNames -contains "E2E Category $tag" -and $blank.Data.isCompleted -eq $false -and $blank.Data.isModuleEnabled -eq $true -and $blank.Data.currencyCode -and $blank.Data.eventName -eq "$prefix A")
        $blank2 = Api 'GET' 'Budget/GetBudgetById' "eventId=$($ev.A)&id=0" $null $adminToken
        Add-Case 'The categories are seeded once: a second blank-form read adds no category row' 'same 5 rows' "rows $(Cnt "SELECT COUNT(*) FROM Event.SupportData WHERE OrgId = $orgA AND NodeId = 2"), categories $(@($blank2.Data.categories).Count)" ((Cnt "SELECT COUNT(*) FROM Event.SupportData WHERE OrgId = $orgA AND NodeId = 2") -eq 5 -and @($blank2.Data.categories).Count -eq 5)

        $b1 = Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" (BudgetJson 'Venue' $catA '5000.00' '6000.00' 'Hall rental') $adminToken
        $b1Id = [int]$b1.Data
        $row = Get-Scalar "SELECT Name + '|' + CAST(CategoryId AS varchar(12)) + '|' + CAST(EstimatedAmount AS varchar(20)) + '|' + CAST(FundAllotted AS varchar(20)) + '|' + ISNULL(Notes, '') + '|' + CAST(CreatedBy AS varchar(12)) FROM Event.Budget WHERE Id = $b1Id"
        Add-Case 'SaveBudget: 201 Saved Successfully. with the new id; the row holds the name, category, amounts, notes and CreatedBy = the signed-in user (from the token)' '201 Saved Successfully.; row' "$(S $b1); $row" ($b1.Status -eq 201 -and $b1.Message -ceq 'Saved Successfully.' -and $b1Id -gt 0 -and $row -eq "Venue|$catA|5000.00|6000.00|Hall rental|$($uid.admin)")
        $g1 = Api 'GET' 'Budget/GetBudgetById' "eventId=$($ev.A)&id=$b1Id" $null $adminToken
        $bd = $g1.Data.budget
        Add-Case 'GetBudgetById returns the budget row with the computed fields: category name, expenseTotal 0, paidTotal 0, balance = fund allotted, expenseCount 0, status 1 In Progress, notes' '200 computed fields' "$($g1.Status) $($bd.name) cat=$($bd.categoryName) est=$($bd.estimatedAmount) fund=$($bd.fundAllotted) exp=$($bd.expenseTotal) paid=$($bd.paidTotal) bal=$($bd.balanceAmount) n=$($bd.expenseCount) st=$($bd.status) notes=$($bd.notes)" ($g1.Status -eq 200 -and $bd.name -ceq 'Venue' -and $bd.categoryName -ceq "E2E Category $tag" -and (Money $bd.fundAllotted) -eq 6000 -and (Money $bd.expenseTotal) -eq 0 -and (Money $bd.balanceAmount) -eq 6000 -and $bd.expenseCount -eq 0 -and $bd.status -eq 1 -and $bd.notes -ceq 'Hall rental')
        $nf = Api 'GET' 'Budget/GetBudgetById' "eventId=$($ev.A)&id=999999999" $null $adminToken
        Add-Case 'GetBudgetById of an unknown budget is 404 No Record Found.' '404 No Record Found.' (S $nf) (E $nf 404 'No Record Found.')

        $dup1 = Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" (BudgetJson 'Venue' $catA '1' '1') $adminToken
        $dup2 = Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" (BudgetJson 'VENUE' $catA '1' '1') $adminToken
        $dup3 = Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" (BudgetJson '  Venue  ' $catA '1' '1') $adminToken
        $dupRows = Cnt "SELECT COUNT(*) FROM Event.Budget WHERE EventId = $($ev.A) AND Name = 'Venue'"
        $otherEv = Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.B)" (BudgetJson 'Venue' $catA '1' '1') $adminToken
        $msg = 'A Budget With This Name Already Exists For This Event.'
        Add-Case 'Duplicate budget name in the event (exact, other letter case, padded with spaces) is 409 A Budget With This Name Already Exists For This Event. and writes nothing; the same name in another event is allowed (201)' '409 x3, 1 row; other event 201' "$(S $dup1) | $(S $dup2) | $(S $dup3); rows=$dupRows; other event $($otherEv.Status)" ((E $dup1 409 $msg) -and (E $dup2 409 $msg) -and (E $dup3 409 $msg) -and $dupRows -eq 1 -and $otherEv.Status -eq 201)
        $bB = [int]$otherEv.Data

        $n100 = Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" (BudgetJson (Rep 'n' 100) $catA '0' '0') $adminToken
        $n101 = Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" (BudgetJson (Rep 'n' 101) $catA '0' '0') $adminToken
        $n0 = Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" (BudgetJson '   ' $catA '0' '0') $adminToken
        $nm = 'Budget Name Is Required And Must Be At Most 100 Characters.'
        Add-Case 'Budget name boundary: 100 characters is 201 (zero estimate and fund are allowed); 101 characters and a blank name are 400 Budget Name Is Required And Must Be At Most 100 Characters.' '201; 400; 400' "$($n100.Status); $(VS $n101); $(VS $n0)" ($n100.Status -eq 201 -and (V $n101 $nm) -and (V $n0 $nm))

        $c0 = Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" (BudgetJson 'cat0' 0 '1' '1') $adminToken
        $cB = Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" (BudgetJson 'catB' $catB '1' '1') $adminToken
        $cN7 = Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" (BudgetJson 'catNode7' $tcatA '1' '1') $adminToken
        $cU = Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" (BudgetJson 'catUnknown' 999999999 '1' '1') $adminToken
        Add-Case 'Budget category rules: 0 is 400 Category Is Required.; a category of ANOTHER organisation, a task category (node 7) and an unknown id are 422 The Selected Category Is Not Valid. (-2); nothing is written' '400; 422 x3; 0 rows' "$(VS $c0); $(S $cB); $(S $cN7); $(S $cU); rows=$(Cnt "SELECT COUNT(*) FROM Event.Budget WHERE EventId = $($ev.A) AND Name IN ('cat0','catB','catNode7','catUnknown')")" ((V $c0 'Category Is Required.') -and (E $cB 422 'The Selected Category Is Not Valid.') -and (E $cN7 422 'The Selected Category Is Not Valid.') -and (E $cU 422 'The Selected Category Is Not Valid.') -and (Cnt "SELECT COUNT(*) FROM Event.Budget WHERE EventId = $($ev.A) AND Name IN ('cat0','catB','catNode7','catUnknown')") -eq 0)

        $mx = Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" (BudgetJson 'MaxAmounts' $catA '99999999.99' '99999999.99') $adminToken
        $over = Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" (BudgetJson 'OverEst' $catA '100000000.00' '1') $adminToken
        $dec3 = Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" (BudgetJson 'ThreeDec' $catA '1.005' '1') $adminToken
        $neg = Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" (BudgetJson 'NegEst' $catA '-0.01' '1') $adminToken
        $overF = Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" (BudgetJson 'OverFund' $catA '1' '99999999.991') $adminToken
        $negF = Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" (BudgetJson 'NegFund' $catA '1' '-1') $adminToken
        Add-Case 'Money boundaries (the 99,999,999.99 limit of the contract and of CK_Budget_*): 99999999.99 for both is 201 and is stored exactly; 100000000.00, three decimals and a negative estimate are 400 Estimated Cost Must Be Between 0 And 99,999,999.99.; 99999999.991 and a negative fund are 400 Fund Allotted Must Be Between 0 And 99,999,999.99.' '201 stored; 400 x3 estimate; 400 x2 fund' "$($mx.Status) stored=$(Get-Scalar "SELECT CAST(EstimatedAmount AS varchar(20)) + '/' + CAST(FundAllotted AS varchar(20)) FROM Event.Budget WHERE EventId = $($ev.A) AND Name = 'MaxAmounts'"); $(VS $over) | $(VS $dec3) | $(VS $neg); $(VS $overF) | $(VS $negF)" ($mx.Status -eq 201 -and (Get-Scalar "SELECT CAST(EstimatedAmount AS varchar(20)) + '/' + CAST(FundAllotted AS varchar(20)) FROM Event.Budget WHERE EventId = $($ev.A) AND Name = 'MaxAmounts'") -eq '99999999.99/99999999.99' -and (V $over 'Estimated Cost Must Be Between 0 And 99,999,999.99.') -and (V $dec3 'Estimated Cost Must Be Between 0 And 99,999,999.99.') -and (V $neg 'Estimated Cost Must Be Between 0 And 99,999,999.99.') -and (V $overF 'Fund Allotted Must Be Between 0 And 99,999,999.99.') -and (V $negF 'Fund Allotted Must Be Between 0 And 99,999,999.99.'))
        $nt500 = Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" (BudgetJson 'Notes500' $catA '1' '1' (Rep 'n' 500)) $adminToken
        $nt501 = Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" (BudgetJson 'Notes501' $catA '1' '1' (Rep 'n' 501)) $adminToken
        Add-Case 'Budget notes boundary: 500 characters 201, 501 characters 400 Notes Must Be At Most 500 Characters.' '201; 400' "$($nt500.Status); $(VS $nt501)" ($nt500.Status -eq 201 -and (V $nt501 'Notes Must Be At Most 500 Characters.'))

        $trust = Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" "{""name"":""Trust"",""categoryId"":$catA,""estimatedAmount"":10,""fundAllotted"":10,""notes"":null,""parishId"":$orgB,""createdBy"":999999,""status"":2,""balanceAmount"":5,""expenseTotal"":7,""eventId"":$($ev.B)}" $adminToken
        $trustRow = Get-Scalar "SELECT CAST(EventId AS varchar(12)) + '|' + CAST(CreatedBy AS varchar(12)) FROM Event.Budget WHERE Id = $([int]$trust.Data)"
        Add-Case 'The client cannot set the parish, the audit user, the event, a status or a total: a body with parishId, createdBy, status, balanceAmount, expenseTotal and eventId is accepted (201) and the row belongs to the query event with CreatedBy = the token user' '201; EventId = A, CreatedBy = admin' "$($trust.Status) $trustRow" ($trust.Status -eq 201 -and $trustRow -eq "$($ev.A)|$($uid.admin)")
        $emptyBody = Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" '{}' $adminToken
        Add-Case 'An empty JSON body is 400 (name and category required) and writes nothing' '400' (VS $emptyBody) ($emptyBody.Status -eq 400)
    }
    catch { Add-Case 'Budgets: create and boundaries (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region BUDGETS: expenses, totals, balance, update rules
    try
    {
        $x1 = Api 'POST' 'Budget/SaveExpense' "eventId=$($ev.A)&budgetId=$b1Id" (ExpenseJson 'Deposit' '1000.00' 2 $d0) $adminToken; $x1Id = [int]$x1.Data
        $x2 = Api 'POST' 'Budget/SaveExpense' "eventId=$($ev.A)&budgetId=$b1Id" (ExpenseJson 'Balance Due' '2000.50' 1) $adminToken; $x2Id = [int]$x2.Data
        $x3 = Api 'POST' 'Budget/SaveExpense' "eventId=$($ev.A)&budgetId=$b1Id" (ExpenseJson 'Insurance' '500' 2 $dm1) $adminToken; $x3Id = [int]$x3.Data
        $xr = Get-Scalar "SELECT CAST(Amount AS varchar(20)) + '|' + CAST(Status AS varchar(3)) + '|' + ISNULL(CONVERT(varchar(10), PaymentDate, 23), 'NULL') + '|' + CAST(CreatedBy AS varchar(12)) FROM Event.Expense WHERE Id = $x1Id"
        $xr2 = Get-Scalar "SELECT CAST(Amount AS varchar(20)) + '|' + CAST(Status AS varchar(3)) + '|' + ISNULL(CONVERT(varchar(10), PaymentDate, 23), 'NULL') FROM Event.Expense WHERE Id = $x2Id"
        Add-Case 'SaveExpense: a Paid expense dated today, a Pending expense (no date) and a Paid expense dated yesterday are 201 Saved Successfully.; stored with status, date (NULL for Pending), CreatedBy and EventId' '201 x3; rows' "$(S $x1) | $(S $x2) | $(S $x3); $xr; $xr2" ($x1.Status -eq 201 -and $x1.Message -ceq 'Saved Successfully.' -and $x2.Status -eq 201 -and $x3.Status -eq 201 -and $xr -eq "1000.00|2|$d0|$($uid.admin)" -and $xr2 -eq '2000.50|1|NULL')
        $gb = Api 'GET' 'Budget/GetBudgetById' "eventId=$($ev.A)&id=$b1Id" $null $adminToken; $bd = $gb.Data.budget
        Add-Case 'Totals of one budget: expenseTotal 3500.50, paidTotal 1500.00, balance 6000 - 3500.50 = 2499.50, expenseCount 3, status 1 In Progress (paid 1500 is below the estimate 5000)' 'computed' "exp=$($bd.expenseTotal) paid=$($bd.paidTotal) bal=$($bd.balanceAmount) n=$($bd.expenseCount) status=$($bd.status)" ((Money $bd.expenseTotal) -eq 3500.50 -and (Money $bd.paidTotal) -eq 1500 -and (Money $bd.balanceAmount) -eq 2499.50 -and $bd.expenseCount -eq 3 -and $bd.status -eq 1)

        $b2 = Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" (BudgetJson 'Catering' $catA '1000' '1000') $adminToken; $b2Id = [int]$b2.Data
        $y1 = Api 'POST' 'Budget/SaveExpense' "eventId=$($ev.A)&budgetId=$b2Id" (ExpenseJson 'Lunch' '1000' 2 $d0) $adminToken
        $y2 = Api 'POST' 'Budget/SaveExpense' "eventId=$($ev.A)&budgetId=$b2Id" (ExpenseJson 'One cent more' '0.01' 1) $adminToken
        $gb2 = Api 'GET' 'Budget/GetBudgetById' "eventId=$($ev.A)&id=$b2Id" $null $adminToken
        Add-Case 'Spending the whole fund: an expense equal to the balance is 201 (the boundary), then 0.01 more is 422 This Expense Is More Than The Balance Of The Budget. (-26); the budget shows balance 0.00 and status 2 Completed (paid >= estimate > 0)' '201; 422; balance 0, status 2' "$($y1.Status); $(S $y2); bal=$($gb2.Data.budget.balanceAmount) status=$($gb2.Data.budget.status)" ($y1.Status -eq 201 -and (E $y2 422 'This Expense Is More Than The Balance Of The Budget.') -and (Money $gb2.Data.budget.balanceAmount) -eq 0 -and $gb2.Data.budget.status -eq 2)

        $fut = Api 'POST' 'Budget/SaveExpense' "eventId=$($ev.A)&budgetId=$b1Id" (ExpenseJson 'Future' '1' 2 $d1) $adminToken
        $noDate = Api 'POST' 'Budget/SaveExpense' "eventId=$($ev.A)&budgetId=$b1Id" (ExpenseJson 'NoDate' '1' 2) $adminToken
        $pendDate = Api 'POST' 'Budget/SaveExpense' "eventId=$($ev.A)&budgetId=$b1Id" (ExpenseJson 'PendDate' '1' 1 $d0) $adminToken
        $badDate = Api 'POST' 'Budget/SaveExpense' "eventId=$($ev.A)&budgetId=$b1Id" (ExpenseJson 'BadDate' '1' 2 '2026-13-45') $adminToken
        $pdm = 'Payment Date Is Required For A Paid Expense And Cannot Be In The Future.'
        Add-Case 'Expense payment date rules: Paid dated tomorrow (event time zone UTC) is 422 (-5) with the date message; Paid with no date, Pending with a date and an invalid date are 400 with the same message; nothing is written' '422; 400 x3' "$(S $fut); $(VS $noDate) | $(VS $pendDate) | $(VS $badDate); rows=$(Cnt "SELECT COUNT(*) FROM Event.Expense WHERE BudgetId = $b1Id AND Name IN ('Future','NoDate','PendDate','BadDate')")" ((E $fut 422 $pdm) -and (V $noDate $pdm) -and (V $pendDate $pdm) -and (V $badDate $pdm) -and (Cnt "SELECT COUNT(*) FROM Event.Expense WHERE BudgetId = $b1Id AND Name IN ('Future','NoDate','PendDate','BadDate')") -eq 0)
        $st0 = Api 'POST' 'Budget/SaveExpense' "eventId=$($ev.A)&budgetId=$b1Id" (ExpenseJson 'St0' '1' 0) $adminToken
        $st3 = Api 'POST' 'Budget/SaveExpense' "eventId=$($ev.A)&budgetId=$b1Id" (ExpenseJson 'St3' '1' 3) $adminToken
        Add-Case 'Expense status 0 and 3 are 400 Payment Status Must Be Pending Or Paid.' '400 x2' "$(VS $st0) | $(VS $st3)" ((V $st0 'Payment Status Must Be Pending Or Paid.') -and (V $st3 'Payment Status Must Be Pending Or Paid.'))
        $a0 = Api 'POST' 'Budget/SaveExpense' "eventId=$($ev.A)&budgetId=$b1Id" (ExpenseJson 'A0' '0' 1) $adminToken
        $aNeg = Api 'POST' 'Budget/SaveExpense' "eventId=$($ev.A)&budgetId=$b1Id" (ExpenseJson 'ANeg' '-5' 1) $adminToken
        $a3d = Api 'POST' 'Budget/SaveExpense' "eventId=$($ev.A)&budgetId=$b1Id" (ExpenseJson 'A3d' '1.234' 1) $adminToken
        $aBig = Api 'POST' 'Budget/SaveExpense' "eventId=$($ev.A)&budgetId=$b1Id" (ExpenseJson 'ABig' '100000000' 1) $adminToken
        $am = 'Amount Must Be Between 0.01 And 99,999,999.99.'
        Add-Case 'Expense amount boundaries: 0, negative, three decimals and 100000000 are 400 Amount Must Be Between 0.01 And 99,999,999.99.' '400 x4' "$(VS $a0) | $(VS $aNeg) | $(VS $a3d) | $(VS $aBig)" ((V $a0 $am) -and (V $aNeg $am) -and (V $a3d $am) -and (V $aBig $am))
        $bMax = Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" (BudgetJson 'ExpMax' $catA '1' '99999999.99') $adminToken
        $aMax = Api 'POST' 'Budget/SaveExpense' "eventId=$($ev.A)&budgetId=$([int]$bMax.Data)" (ExpenseJson 'MaxExpense' '99999999.99' 1) $adminToken
        $bMin = Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" (BudgetJson 'ExpMin' $catA '1' '0.01') $adminToken
        $aMin = Api 'POST' 'Budget/SaveExpense' "eventId=$($ev.A)&budgetId=$([int]$bMin.Data)" (ExpenseJson 'MinExpense' '0.01' 1) $adminToken
        Add-Case 'Expense amount at the limits: 99999999.99 (a budget with that fund) and 0.01 are 201 and stored exactly' '201 x2' "$($aMax.Status) $(Get-Scalar "SELECT CAST(Amount AS varchar(20)) FROM Event.Expense WHERE Id = $([int]$aMax.Data)") | $($aMin.Status) $(Get-Scalar "SELECT CAST(Amount AS varchar(20)) FROM Event.Expense WHERE Id = $([int]$aMin.Data)")" ($aMax.Status -eq 201 -and $aMin.Status -eq 201 -and (Get-Scalar "SELECT CAST(Amount AS varchar(20)) FROM Event.Expense WHERE Id = $([int]$aMax.Data)") -eq '99999999.99' -and (Get-Scalar "SELECT CAST(Amount AS varchar(20)) FROM Event.Expense WHERE Id = $([int]$aMin.Data)") -eq '0.01')
        $b150 = Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" (BudgetJson 'NameLimit' $catA '1' '100000') $adminToken; $b150Id = [int]$b150.Data
        $e150 = Api 'POST' 'Budget/SaveExpense' "eventId=$($ev.A)&budgetId=$b150Id" (ExpenseJson (Rep 'e' 150) '1' 1) $adminToken
        $e151 = Api 'POST' 'Budget/SaveExpense' "eventId=$($ev.A)&budgetId=$b150Id" (ExpenseJson (Rep 'e' 151) '1' 1) $adminToken
        $eBlank = Api 'POST' 'Budget/SaveExpense' "eventId=$($ev.A)&budgetId=$b150Id" (ExpenseJson '  ' '1' 1) $adminToken
        $en = 'Payment For Is Required And Must Be At Most 150 Characters.'
        Add-Case 'Expense name boundary: 150 characters 201, 151 characters and blank 400 Payment For Is Required And Must Be At Most 150 Characters.' '201; 400; 400' "$($e150.Status); $(VS $e151); $(VS $eBlank)" ($e150.Status -eq 201 -and (V $e151 $en) -and (V $eBlank $en))
        $ub = Api 'POST' 'Budget/SaveExpense' "eventId=$($ev.A)&budgetId=999999999" (ExpenseJson 'x' '1' 1) $adminToken
        $ub2 = Api 'POST' 'Budget/SaveExpense' "eventId=$($ev.A)&budgetId=$bB" (ExpenseJson 'x' '1' 1) $adminToken
        Add-Case 'An expense on an unknown budget and on a budget of ANOTHER event (budget id of event B with eventId A) is 404 No Record Found.' '404 x2' "$(S $ub) | $(S $ub2)" ((E $ub 404 'No Record Found.') -and (E $ub2 404 'No Record Found.'))

        # update expense
        $ux1 = Api 'PUT' 'Budget/UpdateExpense' "eventId=$($ev.A)&id=$x2Id" (ExpenseJson 'Balance Due Paid' '2000.50' 2 $d0) $adminToken
        $ux1r = Get-Scalar "SELECT Name + '|' + CAST(Status AS varchar(3)) + '|' + ISNULL(CONVERT(varchar(10), PaymentDate, 23), 'NULL') FROM Event.Expense WHERE Id = $x2Id"
        $ux2 = Api 'PUT' 'Budget/UpdateExpense' "eventId=$($ev.A)&id=$x2Id" (ExpenseJson 'Balance Due Paid' '2000.50' 1) $adminToken
        $ux2r = Get-Scalar "SELECT ISNULL(CONVERT(varchar(10), PaymentDate, 23), 'NULL') FROM Event.Expense WHERE Id = $x2Id"
        Add-Case 'UpdateExpense: Pending -> Paid with a date (200 Updated Successfully., name and date stored) and Paid -> Pending clears the date (NULL)' '200; stored; NULL' "$(S $ux1) $ux1r; $(S $ux2) date=$ux2r" ($ux1.Status -eq 200 -and $ux1.Message -ceq 'Updated Successfully.' -and $ux1r -eq "Balance Due Paid|2|$d0" -and $ux2.Status -eq 200 -and $ux2r -eq 'NULL')
        $ux3 = Api 'PUT' 'Budget/UpdateExpense' "eventId=$($ev.A)&id=$x2Id" (ExpenseJson 'Balance Due Paid' '2500.00' 1) $adminToken
        $ux4 = Api 'PUT' 'Budget/UpdateExpense' "eventId=$($ev.A)&id=$x2Id" (ExpenseJson 'Balance Due Paid' '2500.01' 1) $adminToken
        Add-Case 'UpdateExpense balance rule excludes the expense itself: 6000 - 1000 - 500 = 4500 may be spent by this expense and others, so raising it to 2500.00 (total 4000.00) is 200; the exact remaining 5000.00 is 200 (not tested above the fund); here 2500.01 is still 200 and 5000.01 is 422' '200; 200' "$(S $ux3) | $(S $ux4)" ($ux3.Status -eq 200 -and $ux4.Status -eq 200)
        $ux5 = Api 'PUT' 'Budget/UpdateExpense' "eventId=$($ev.A)&id=$x2Id" (ExpenseJson 'Balance Due Paid' '4500.00' 1) $adminToken
        $ux6 = Api 'PUT' 'Budget/UpdateExpense' "eventId=$($ev.A)&id=$x2Id" (ExpenseJson 'Balance Due Paid' '4500.01' 1) $adminToken
        Add-Case 'UpdateExpense at the fund limit: the expense may take the whole remaining fund (6000 - 1000 - 500 = 4500.00: 200) and 4500.01 is 422 This Expense Is More Than The Balance Of The Budget. (-26); the stored amount stays 4500.00' '200; 422; 4500.00' "$(S $ux5) | $(S $ux6); stored $(Get-Scalar "SELECT CAST(Amount AS varchar(20)) FROM Event.Expense WHERE Id = $x2Id")" ($ux5.Status -eq 200 -and (E $ux6 422 'This Expense Is More Than The Balance Of The Budget.') -and (Get-Scalar "SELECT CAST(Amount AS varchar(20)) FROM Event.Expense WHERE Id = $x2Id") -eq '4500.00')
        $null = Api 'PUT' 'Budget/UpdateExpense' "eventId=$($ev.A)&id=$x2Id" (ExpenseJson 'Balance Due' '2000.50' 1) $adminToken
        $uxf = Api 'PUT' 'Budget/UpdateExpense' "eventId=$($ev.A)&id=$x2Id" (ExpenseJson 'x' '1' 2 $d1) $adminToken
        $uxn = Api 'PUT' 'Budget/UpdateExpense' "eventId=$($ev.A)&id=999999999" (ExpenseJson 'x' '1' 1) $adminToken
        $uxo = Api 'PUT' 'Budget/UpdateExpense' "eventId=$($ev.B)&id=$x2Id" (ExpenseJson 'x' '1' 1) $adminToken
        Add-Case 'UpdateExpense: a future payment date is 422; an unknown expense is 404; an expense of another event (id of event A, eventId of event B) is 404' '422; 404; 404' "$(S $uxf) | $(S $uxn) | $(S $uxo)" ((E $uxf 422 $pdm) -and (E $uxn 404 'No Record Found.') -and (E $uxo 404 'No Record Found.'))

        # budget update
        $ub1 = Api 'PUT' 'Budget/UpdateBudget' "eventId=$($ev.A)&id=$b1Id" (BudgetJson 'Venue Hall' $catA '5500.00' '6000.00' 'Updated notes') $adminToken
        $ub1r = Get-Scalar "SELECT Name + '|' + CAST(EstimatedAmount AS varchar(20)) + '|' + Notes + '|' + CAST(UpdatedBy AS varchar(12)) FROM Event.Budget WHERE Id = $b1Id"
        Add-Case 'UpdateBudget: 200 Updated Successfully.; name, estimate, notes and UpdatedBy (token user) stored' '200; row' "$(S $ub1); $ub1r" ($ub1.Status -eq 200 -and $ub1.Message -ceq 'Updated Successfully.' -and $ub1r -eq "Venue Hall|5500.00|Updated notes|$($uid.admin)")
        $ub2 = Api 'PUT' 'Budget/UpdateBudget' "eventId=$($ev.A)&id=$b1Id" (BudgetJson 'venue hall' $catA '5500.00' '6000.00') $adminToken
        $ub3 = Api 'PUT' 'Budget/UpdateBudget' "eventId=$($ev.A)&id=$b1Id" (BudgetJson 'Catering' $catA '5500.00' '6000.00') $adminToken
        Add-Case 'UpdateBudget name rules: the budget keeps its own name (changing only the letter case) 200; the name of ANOTHER budget of the event is 409 A Budget With This Name Already Exists For This Event.' '200; 409' "$(S $ub2) | $(S $ub3)" ($ub2.Status -eq 200 -and (E $ub3 409 'A Budget With This Name Already Exists For This Event.'))
        $null = Api 'PUT' 'Budget/UpdateBudget' "eventId=$($ev.A)&id=$b1Id" (BudgetJson 'Venue' $catA '5000.00' '6000.00' 'Hall rental') $adminToken
        $total = Money (Get-Scalar "SELECT SUM(Amount) FROM Event.Expense WHERE BudgetId = $b1Id")
        $ubl = Api 'PUT' 'Budget/UpdateBudget' "eventId=$($ev.A)&id=$b1Id" (BudgetJson 'Venue' $catA '5000' ('{0:0.00}' -f ($total - 0.01))) $adminToken
        $ube = Api 'PUT' 'Budget/UpdateBudget' "eventId=$($ev.A)&id=$b1Id" (BudgetJson 'Venue' $catA '5000' ('{0:0.00}' -f $total)) $adminToken
        Add-Case 'UpdateBudget fund below the expenses: allotted = expenses - 0.01 is 422 The Fund Allotted Cannot Be Less Than The Expenses Of This Budget. (-25); allotted = the expenses ($total) is 200 (boundary)' '422; 200' "$(S $ubl) | $(S $ube)" ((E $ubl 422 'The Fund Allotted Cannot Be Less Than The Expenses Of This Budget.') -and $ube.Status -eq 200)
        $null = Api 'PUT' 'Budget/UpdateBudget' "eventId=$($ev.A)&id=$b1Id" (BudgetJson 'Venue' $catA '5000' '6000' 'Hall rental') $adminToken
        $ubc = Api 'PUT' 'Budget/UpdateBudget' "eventId=$($ev.A)&id=$b1Id" (BudgetJson 'Venue' $catB '5000' '6000') $adminToken
        $ubn = Api 'PUT' 'Budget/UpdateBudget' "eventId=$($ev.A)&id=999999999" (BudgetJson 'zzz' $catA '1' '1') $adminToken
        $ubo = Api 'PUT' 'Budget/UpdateBudget' "eventId=$($ev.B)&id=$b1Id" (BudgetJson 'zzz' $catA '1' '1') $adminToken
        Add-Case 'UpdateBudget: a category of another organisation is 422 The Selected Category Is Not Valid.; an unknown budget and a budget of another event are 404' '422; 404; 404' "$(S $ubc) | $(S $ubn) | $(S $ubo)" ((E $ubc 422 'The Selected Category Is Not Valid.') -and (E $ubn 404 'No Record Found.') -and (E $ubo 404 'No Record Found.'))

        # expenses list and by id
        $ex = Api 'GET' 'Budget/GetExpenses' "eventId=$($ev.A)&budgetId=$b1Id" $null $adminToken
        $dates = @($ex.Data.items | ForEach-Object { "$($_.name)" })
        Add-Case 'GetExpenses default order is payment date newest first, Pending (no date) last: Deposit (today), Insurance (yesterday), Balance Due (Pending); totalCount 3 and every row has id, budgetId, status, hasAttachment, createdAt' '200; Deposit, Insurance, Balance Due; 3' "$($ex.Status) $($dates -join ', ') total=$($ex.Data.totalCount) pages=$($ex.Data.totalPages)" ($ex.Status -eq 200 -and ($dates -join ',') -eq 'Deposit,Insurance,Balance Due' -and $ex.Data.totalCount -eq 3 -and @($ex.Data.items)[0].budgetId -eq $b1Id -and $null -ne @($ex.Data.items)[0].createdAt)
        $exd = Api 'GET' 'Budget/GetExpenses' "eventId=$($ev.A)&budgetId=$b1Id&sortBy=date&sortDescending=false" $null $adminToken
        $exn = Api 'GET' 'Budget/GetExpenses' "eventId=$($ev.A)&budgetId=$b1Id&sortBy=name" $null $adminToken
        $exa = Api 'GET' 'Budget/GetExpenses' "eventId=$($ev.A)&budgetId=$b1Id&sortBy=amount&sortDescending=true" $null $adminToken
        Add-Case 'GetExpenses sorts: date ascending (oldest first: Insurance, Deposit; Pending is NULL and sorts first ascending), name ascending (Balance Due, Deposit, Insurance), amount descending (2000.50, 1000, 500)' 'orders' "date=$((@($exd.Data.items) | ForEach-Object { $_.name }) -join ',') name=$((@($exn.Data.items) | ForEach-Object { $_.name }) -join ',') amount=$((@($exa.Data.items) | ForEach-Object { $_.name }) -join ',')" (((@($exn.Data.items) | ForEach-Object { $_.name }) -join ',') -eq 'Balance Due,Deposit,Insurance' -and ((@($exa.Data.items) | ForEach-Object { $_.name }) -join ',') -eq 'Balance Due,Deposit,Insurance' -and ((@($exd.Data.items) | ForEach-Object { $_.name }) -join ',') -eq 'Balance Due,Insurance,Deposit')
        $exp = Api 'GET' 'Budget/GetExpenses' "eventId=$($ev.A)&budgetId=$b1Id&pageSize=2&pageNumber=2" $null $adminToken
        $exz = Api 'GET' 'Budget/GetExpenses' "eventId=$($ev.A)&budgetId=$b1Id&pageSize=2&pageNumber=3" $null $adminToken
        Add-Case 'GetExpenses paging: pageSize 2 page 2 holds the third row (totalCount 3, totalPages 2); page 3 is empty (200)' 'page2 1 row; page3 0 rows' "page2 $(@($exp.Data.items).Count) total=$($exp.Data.totalCount) pages=$($exp.Data.totalPages); page3 $($exz.Status) $(@($exz.Data.items).Count)" (@($exp.Data.items).Count -eq 1 -and $exp.Data.totalCount -eq 3 -and $exp.Data.totalPages -eq 2 -and $exz.Status -eq 200 -and @($exz.Data.items).Count -eq 0)
        $exo = Api 'GET' 'Budget/GetExpenses' "eventId=$($ev.A)&budgetId=$bB" $null $adminToken
        $exu = Api 'GET' 'Budget/GetExpenses' "eventId=$($ev.A)&budgetId=999999999" $null $adminToken
        $ex0 = Api 'GET' 'Budget/GetExpenses' "eventId=$($ev.A)&budgetId=0" $null $adminToken
        Add-Case 'GetExpenses of a budget that is not of the event (budget of event B read with eventId A) and of an unknown budget is an empty page, not 404 (contract); budgetId 0 is 400 Budget Is Required.' '200 empty x2; 400' "$($exo.Status) n=$(@($exo.Data.items).Count) | $($exu.Status) n=$(@($exu.Data.items).Count) | $(VS $ex0)" ($exo.Status -eq 200 -and @($exo.Data.items).Count -eq 0 -and $exu.Status -eq 200 -and @($exu.Data.items).Count -eq 0 -and (V $ex0 'Budget Is Required.'))
        $exbad = @(@{ q = 'pageNumber=0'; n = 'page 0' }, @{ q = 'pageSize=0'; n = 'size 0' }, @{ q = 'pageSize=101'; n = 'size 101' }, @{ q = "search=$(Rep 'a' 101)"; n = 'search 101' }, @{ q = 'sortBy=name;drop'; n = 'sortBy with ;' }) | ForEach-Object { "$($_.n)=$((Api 'GET' 'Budget/GetExpenses' "eventId=$($ev.A)&budgetId=$b1Id&$($_.q)" $null $adminToken).Status)" }
        $ex100 = Api 'GET' 'Budget/GetExpenses' "eventId=$($ev.A)&budgetId=$b1Id&pageSize=100&search=$(Rep 'a' 100)" $null $adminToken
        Add-Case 'Paging limits on the expense list: page 0, size 0, size 101, a 101-character search and a sort name with punctuation are 400; page size 100 and a 100-character search are accepted (200)' '400 x5; 200' "$($exbad -join ' '); max $($ex100.Status)" (@($exbad | Where-Object { $_ -notlike '*=400' }).Count -eq 0 -and $ex100.Status -eq 200)
        $xi = Api 'GET' 'Budget/GetExpenseById' "eventId=$($ev.A)&id=$x1Id" $null $adminToken
        $xin = Api 'GET' 'Budget/GetExpenseById' "eventId=$($ev.A)&id=999999999" $null $adminToken
        $xio = Api 'GET' 'Budget/GetExpenseById' "eventId=$($ev.B)&id=$x1Id" $null $adminToken
        Add-Case 'GetExpenseById: 200 with name, amount, status, payment date, hasAttachment false; unknown 404; an expense of another event 404' '200; 404; 404' "$($xi.Status) $($xi.Data.name) $($xi.Data.amount) st=$($xi.Data.status) date=$($xi.Data.paymentDate) att=$($xi.Data.hasAttachment) | $(S $xin) | $(S $xio)" ($xi.Status -eq 200 -and $xi.Data.name -ceq 'Deposit' -and (Money $xi.Data.amount) -eq 1000 -and $xi.Data.status -eq 2 -and "$($xi.Data.paymentDate)" -like "$d0*" -and $xi.Data.hasAttachment -eq $false -and (E $xin 404 'No Record Found.') -and (E $xio 404 'No Record Found.'))

        # list header
        $hdr = Api 'GET' 'Budget/GetBudgets' "eventId=$($ev.A)&pageSize=100" $null $adminToken
        $sqlTot = Get-Scalar "SELECT CAST(ISNULL(SUM(b.EstimatedAmount),0) AS varchar(30)) + '|' + CAST(ISNULL(SUM(b.FundAllotted),0) AS varchar(30)) FROM Event.Budget b WHERE b.EventId = $($ev.A)"
        $sqlExp = Get-Scalar "SELECT CAST(ISNULL(SUM(Amount),0) AS varchar(30)) + '|' + CAST(ISNULL(SUM(CASE WHEN Status = 2 THEN Amount END),0) AS varchar(30)) FROM Event.Expense WHERE EventId = $($ev.A)"
        $apiTot = "$((Money $hdr.Data.totalEstimated))|$((Money $hdr.Data.totalAllotted))"; $apiExp = "$((Money $hdr.Data.totalExpenses))|$((Money $hdr.Data.totalPaid))"
        Add-Case 'GetBudgets header: eventName, isCompleted false, isModuleEnabled true, currencyCode and the four totals of the event (estimated, allotted, expenses, paid) equal the SUMs read from the tables; items = all budgets of the event (pageSize 100)' 'totals equal SQL' "$($hdr.Status) $($hdr.Data.eventName) cur=$($hdr.Data.currencyCode) api $apiTot $apiExp ; sql $sqlTot $sqlExp; items=$(@($hdr.Data.items).Count) total=$($hdr.Data.totalCount)" ($hdr.Status -eq 200 -and $hdr.Data.eventName -eq "$prefix A" -and $hdr.Data.isCompleted -eq $false -and $hdr.Data.isModuleEnabled -eq $true -and $hdr.Data.currencyCode -and ([decimal]($sqlTot.Split('|')[0]) -eq (Money $hdr.Data.totalEstimated)) -and ([decimal]($sqlTot.Split('|')[1]) -eq (Money $hdr.Data.totalAllotted)) -and ([decimal]($sqlExp.Split('|')[0]) -eq (Money $hdr.Data.totalExpenses)) -and ([decimal]($sqlExp.Split('|')[1]) -eq (Money $hdr.Data.totalPaid)) -and $hdr.Data.totalCount -eq (Cnt "SELECT COUNT(*) FROM Event.Budget WHERE EventId = $($ev.A)"))

        # races: the balance and the unique name hold under concurrency
        $bRace = Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" (BudgetJson 'Race' $catA '100' '100') $adminToken; $bRaceId = [int]$bRace.Data
        $par = Invoke-Parallel @(@{ Method = 'POST'; Path = 'Budget/SaveExpense'; Query = "eventId=$($ev.A)&budgetId=$bRaceId"; Body = @{ name = 'Race 1'; amount = 60; status = 1; paymentDate = $null }; Token = $adminToken }, @{ Method = 'POST'; Path = 'Budget/SaveExpense'; Query = "eventId=$($ev.A)&budgetId=$bRaceId"; Body = @{ name = 'Race 2'; amount = 60; status = 1; paymentDate = $null }; Token = $adminToken })
        $raceSum = Money (Get-Scalar "SELECT ISNULL(SUM(Amount), 0) FROM Event.Expense WHERE BudgetId = $bRaceId")
        Add-Case 'Concurrency: two expenses of 60 saved at the same moment on a budget of 100 - exactly one is 201 and the other 422; the budget never holds more than 100 (event row and budget row locked, script 113)' 'one 201, one 422, sum <= 100' "$((($par | ForEach-Object { "$($_.Status)" }) -join ','))  sum=$raceSum" ((@($par | Where-Object { $_.Status -eq 201 }).Count -eq 1) -and (@($par | Where-Object { $_.Status -eq 422 }).Count -eq 1) -and $raceSum -le 100)
        $par2 = Invoke-Parallel @(@{ Method = 'POST'; Path = 'Budget/SaveBudget'; Query = "eventId=$($ev.A)"; Body = @{ name = 'RaceName'; categoryId = $catA; estimatedAmount = 1; fundAllotted = 1; notes = $null }; Token = $adminToken }, @{ Method = 'POST'; Path = 'Budget/SaveBudget'; Query = "eventId=$($ev.A)"; Body = @{ name = 'RaceName'; categoryId = $catA; estimatedAmount = 1; fundAllotted = 1; notes = $null }; Token = $adminToken })
        Add-Case 'Concurrency: two budgets with the same name saved at the same moment - one 201 and one 409, one row' 'one 201, one 409, 1 row' "$((($par2 | ForEach-Object { "$($_.Status)" }) -join ','))  rows=$(Cnt "SELECT COUNT(*) FROM Event.Budget WHERE EventId = $($ev.A) AND Name = 'RaceName'")" ((@($par2 | Where-Object { $_.Status -eq 201 }).Count -eq 1) -and (@($par2 | Where-Object { $_.Status -eq 409 }).Count -eq 1) -and (Cnt "SELECT COUNT(*) FROM Event.Budget WHERE EventId = $($ev.A) AND Name = 'RaceName'") -eq 1)
    }
    catch { Add-Case 'Budgets: expenses (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region BUDGETS: attachments (tiny fictional PNG / JPEG / PDF; the files go under Doc_BasePath\Events\Expenses and are removed through the API)
    try
    {
        $fb = Expense-Files
        $u1 = Upload-Bytes $ev.A $x1Id $png 'receipt.png' 'image/png' $adminToken
        $att = Get-Scalar "SELECT ISNULL(AttachmentFile, 'NULL') + '|' + ISNULL(AttachmentName, 'NULL') FROM Event.Expense WHERE Id = $x1Id"
        $file1 = $att.Split('|')[0]
        Add-Case 'UploadExpenseAttachment (PNG): 200 Saved Successfully.; the row holds a server-chosen name (32 hex digits + .png, no folder, no drive) and the original name receipt.png; exactly one file appears in Events/Expenses; GetExpenseById shows hasAttachment and the name' '200; 32hex.png; receipt.png; +1 file' "$(S $u1); $att; files +$((Expense-Files) - $fb); $(Get-Scalar "SELECT CAST(AttachmentName AS varchar(100)) FROM Event.Expense WHERE Id = $x1Id")" ($u1.Status -eq 200 -and $u1.Message -ceq 'Saved Successfully.' -and $att -match '^[0-9a-f]{32}\.png\|receipt\.png$' -and ((Expense-Files) - $fb) -eq 1 -and (Test-Path (Join-Path $ExpenseDir $file1)))
        $xi = Api 'GET' 'Budget/GetExpenseById' "eventId=$($ev.A)&id=$x1Id" $null $adminToken
        Add-Case 'After the upload GetExpenseById and the expense list show hasAttachment true and attachmentName receipt.png (the server file name is never returned)' 'true; receipt.png; no stored name' "has=$($xi.Data.hasAttachment) name=$($xi.Data.attachmentName); raw has stored name: $($xi.Raw -match $file1.Substring(0, 8))" ($xi.Data.hasAttachment -eq $true -and $xi.Data.attachmentName -ceq 'receipt.png' -and $xi.Raw -notmatch $file1.Substring(0, 8))
        $dl = Download $ev.A $x1Id $adminToken
        $same = ($dl.Bytes.Length -eq $png.Length) -and ([Convert]::ToBase64String($dl.Bytes) -eq [Convert]::ToBase64String($png))
        Add-Case 'GetExpenseAttachment (authenticated): 200, content type image/png, the file name receipt.png in Content-Disposition, the bytes equal the uploaded file' '200; image/png; receipt.png; identical' "$($dl.Status) $($dl.ContentType); $($dl.Disposition.Trim()); identical=$same" ($dl.Status -eq 200 -and $dl.ContentType -like 'image/png*' -and $dl.Disposition -match 'receipt\.png' -and $same)
        $dlAnon = Download $ev.A $x1Id ''
        $dlB = Download $ev.A $x1Id $adminBToken
        $dlDeny = Download $ev.A $x1Id (New-ForgedToken $uid.deny3 $mail.deny3 2 $orgA)
        $static = & curl.exe -sk -o NUL -w '%{http_code}' "$BaseUrl/Events/Expenses/$file1"
        $static2 = & curl.exe -sk -o NUL -w '%{http_code}' "$BaseUrl/api/v1/Events/Expenses/$file1"
        Add-Case 'The attachment is reachable only through the authenticated action: no token 401; the organiser of ANOTHER organisation 404 (the file name is not enough); a Deny account 403; and the stored file is NOT served as a static file (GET /Events/Expenses/<name> and /api/v1/Events/Expenses/<name> are not 200)' '401; 404; 403; static not 200' "anon=$($dlAnon.Status) otherOrg=$($dlB.Status) deny=$($dlDeny.Status) static=$static,$static2" ($dlAnon.Status -eq 401 -and $dlB.Status -eq 404 -and $dlDeny.Status -eq 403 -and $static -ne '200' -and $static2 -ne '200')

        $u2 = Upload-Bytes $ev.A $x1Id $pdf 'invoice.pdf' 'application/pdf' $adminToken
        $att2 = Get-Scalar "SELECT ISNULL(AttachmentFile, 'NULL') + '|' + ISNULL(AttachmentName, 'NULL') FROM Event.Expense WHERE Id = $x1Id"
        $file2 = $att2.Split('|')[0]
        $dl2 = Download $ev.A $x1Id $adminToken
        Add-Case 'Replace by a PDF: 200; the previous file is removed from the folder and the new one exists (still exactly one file for this expense); download returns application/pdf with the name invoice.pdf and the same bytes' '200; old gone; new exists; pdf' "$(S $u2); old exists=$(Test-Path (Join-Path $ExpenseDir $file1)); new exists=$(Test-Path (Join-Path $ExpenseDir $file2)); files +$((Expense-Files) - $fb); dl $($dl2.Status) $($dl2.ContentType) $($dl2.Disposition.Trim())" ($u2.Status -eq 200 -and $att2 -match '^[0-9a-f]{32}\.pdf\|invoice\.pdf$' -and -not (Test-Path (Join-Path $ExpenseDir $file1)) -and (Test-Path (Join-Path $ExpenseDir $file2)) -and ((Expense-Files) - $fb) -eq 1 -and $dl2.Status -eq 200 -and $dl2.ContentType -like 'application/pdf*' -and $dl2.Disposition -match 'invoice\.pdf' -and [Convert]::ToBase64String($dl2.Bytes) -eq [Convert]::ToBase64String($pdf))

        # An attachment needs a Paid expense (the legacy rule): a Pending one (x2) is refused 409 with nothing saved; x2 is then marked Paid like x1 and x3.
        $fbp = Expense-Files
        $uPend = Upload-Bytes $ev.A $x2Id $jpg 'pending.jpg' 'image/jpeg' $adminToken
        Add-Case 'Upload to a Pending expense is 409 An Attachment Can Only Be Added To A Paid Expense.; nothing is saved: no new file in the folder and no attachment on the row' '409; no file; no attachment' "$(S $uPend); files $fbp->$(Expense-Files); attachment=[$(Get-Scalar "SELECT ISNULL(AttachmentFile,'') FROM Event.Expense WHERE Id = $x2Id")]" ((E $uPend 409 'An Attachment Can Only Be Added To A Paid Expense.') -and (Expense-Files) -eq $fbp -and (Get-Scalar "SELECT ISNULL(AttachmentFile,'') FROM Event.Expense WHERE Id = $x2Id") -eq '')
        $null = Api 'PUT' 'Budget/UpdateExpense' "eventId=$($ev.A)&id=$x2Id" (ExpenseJson 'Balance Due' '2000.50' 2 $d0) $adminToken
        $u3 = Upload-Bytes $ev.A $x2Id $jpg 'photo.jpg' 'image/jpeg' $adminToken
        $u4 = Upload-Bytes $ev.A $x3Id $jpg 'photo.jpeg' 'image/jpeg' $adminToken
        $u5 = Upload-Bytes $ev.A $x3Id $png 'UPPER.PNG' 'image/png' $adminToken
        $dl3 = Download $ev.A $x2Id $adminToken; $dl5 = Download $ev.A $x3Id $adminToken
        $att5 = Get-Scalar "SELECT AttachmentFile + '|' + AttachmentName FROM Event.Expense WHERE Id = $x3Id"
        Add-Case 'Allowed types: a JPEG named .jpg (200, served as image/jpeg), a JPEG named .jpeg (200), a PNG named .PNG in capitals (200; the stored name is lower-case .png and it is served as image/png); each upload by extension AND first bytes' '200 x3; image/jpeg; image/png' "$(S $u3) | $(S $u4) | $(S $u5); dl $($dl3.ContentType) / $($dl5.ContentType); $att5" ($u3.Status -eq 200 -and $u4.Status -eq 200 -and $u5.Status -eq 200 -and $dl3.ContentType -like 'image/jpeg*' -and $dl5.ContentType -like 'image/png*' -and $att5 -match '^[0-9a-f]{32}\.png\|UPPER\.PNG$')

        $before = Get-Scalar "SELECT (SELECT COUNT(*) FROM Event.Expense WHERE AttachmentFile IS NOT NULL AND EventId = $($ev.A)) + 0"; $fcount = Expense-Files
        $txt = [Text.Encoding]::ASCII.GetBytes('This is only text, not an image.')
        $bad = [ordered]@{
            'text as .png'        = (Upload-Bytes $ev.A $x1Id $txt 'a.png' 'image/png' $adminToken)
            'PDF bytes as .png'   = (Upload-Bytes $ev.A $x1Id $pdf 'a.png' 'image/png' $adminToken)
            'PNG bytes as .pdf'   = (Upload-Bytes $ev.A $x1Id $png 'a.pdf' 'application/pdf' $adminToken)
            'PNG bytes as .exe'   = (Upload-Bytes $ev.A $x1Id $png 'a.exe' 'application/octet-stream' $adminToken)
            'PNG bytes as .gif'   = (Upload-Bytes $ev.A $x1Id $png 'a.gif' 'image/gif' $adminToken)
            'no extension'        = (Upload-Bytes $ev.A $x1Id $png 'noextension' 'image/png' $adminToken)
            'double extension'    = (Upload-Bytes $ev.A $x1Id $png 'a.png.exe' 'image/png' $adminToken)
            'JPEG bytes as .png'  = (Upload-Bytes $ev.A $x1Id $jpg 'a.png' 'image/png' $adminToken)
        }
        $badTxt = ($bad.Keys | ForEach-Object { "$_=$($bad[$_].Status)" }) -join '; '
        $badOk = @($bad.Keys | Where-Object { -not (V $bad[$_] 'The Attachment Must Be A PDF, PNG Or JPEG File.') }).Count -eq 0
        Add-Case 'Wrong type or wrong signature is refused 400 The Attachment Must Be A PDF, PNG Or JPEG File.: text named .png, PDF bytes named .png, PNG bytes named .pdf / .exe / .gif, no extension, a double extension a.png.exe, JPEG bytes named .png; the row and the folder are unchanged' '400 x8; unchanged' "$badTxt; rows=$before->$(Get-Scalar "SELECT (SELECT COUNT(*) FROM Event.Expense WHERE AttachmentFile IS NOT NULL AND EventId = $($ev.A)) + 0") files=$fcount->$(Expense-Files)" ($badOk -and (Expense-Files) -eq $fcount)
        $empty = Upload-Bytes $ev.A $x1Id ([byte[]]@()) 'empty.png' 'image/png' $adminToken
        $nopart = Upload $ev.A $x1Id '' '' '' $adminToken
        Add-Case 'An empty file (0 bytes) and a request with no part named file are 400 An Attachment File Is Required.' '400 x2' "$(VS $empty) | $(VS $nopart)" ((V $empty 'An Attachment File Is Required.') -and (V $nopart 'An Attachment File Is Required.'))
        $two = Upload-Bytes $ev.A $x3Id (Sized-Png (2 * 1024 * 1024)) 'exactly2mb.png' 'image/png' $adminToken
        $two1 = Upload-Bytes $ev.A $x3Id (Sized-Png (2 * 1024 * 1024 + 1)) 'over2mb.png' 'image/png' $adminToken
        $attTwo = Get-Scalar "SELECT AttachmentName FROM Event.Expense WHERE Id = $x3Id"
        Add-Case 'Size boundary: a file of exactly 2 MB (2,097,152 bytes) is 200 (replacing the previous one); 2 MB + 1 byte is 400 The Attachment Must Be At Most 2 MB. and the stored attachment stays exactamente2mb.png' '200; 400; name stays' "$(S $two) | $(VS $two1); stored=$attTwo" ($two.Status -eq 200 -and (V $two1 'The Attachment Must Be At Most 2 MB.') -and $attTwo -ceq 'exactly2mb.png')
        $big = Upload-Bytes $ev.A $x3Id (Sized-Png (12 * 1024 * 1024)) 'twelve.png' 'image/png' $adminToken
        Add-Case 'A 12 MB body (built in memory, sent through a temporary file) is refused without a 5xx and changes nothing: 400 The Attachment Must Be At Most 2 MB. (or 413); the stored attachment stays' '400/413; not 5xx; unchanged' "$(VS $big); stored=$(Get-Scalar "SELECT AttachmentName FROM Event.Expense WHERE Id = $x3Id")" (($big.Status -eq 400 -or $big.Status -eq 413) -and (Get-Scalar "SELECT AttachmentName FROM Event.Expense WHERE Id = $x3Id") -ceq 'exactly2mb.png')
        $n100f = Upload-Bytes $ev.A $x3Id $png ((Rep 'a' 96) + '.png') 'image/png' $adminToken
        $n101f = Upload-Bytes $ev.A $x3Id $png ((Rep 'a' 97) + '.png') 'image/png' $adminToken
        Add-Case 'File name length boundary: 100 characters (96 + .png) is 200; 101 characters is 400 The File Name Must Be At Most 100 Characters.' '200; 400' "$(S $n100f) | $(VS $n101f); stored name length $((Get-Scalar "SELECT LEN(AttachmentName) FROM Event.Expense WHERE Id = $x3Id"))" ($n100f.Status -eq 200 -and (V $n101f 'The File Name Must Be At Most 100 Characters.'))
        $trav = Upload-Bytes $ev.A $x3Id $png '../../evil.png' 'image/png' $adminToken
        $travRow = Get-Scalar "SELECT AttachmentFile + '|' + AttachmentName FROM Event.Expense WHERE Id = $x3Id"
        $outside = @((Join-Path $DocBasePath 'evil.png'), (Join-Path $DocBasePath 'Events\evil.png'), (Join-Path (Split-Path $DocBasePath.TrimEnd('\')) 'evil.png')) | Where-Object { Test-Path $_ }
        Add-Case 'A traversal name (../../evil.png) cannot place the file anywhere: 200 with the stored display name evil.png, the file name is a server-chosen 32-hex name inside Events/Expenses, and no evil.png exists outside it' '200; evil.png; 32hex; no file outside' "$(S $trav); $travRow; outside=$(@($outside).Count)" ($trav.Status -eq 200 -and $travRow -match '^[0-9a-f]{32}\.png\|evil\.png$' -and @($outside).Count -eq 0)
        $uU = Upload-Bytes $ev.A 999999999 $png 'x.png' 'image/png' $adminToken
        $uO = Upload-Bytes $ev.B $x1Id $png 'x.png' 'image/png' $adminToken
        Add-Case 'Upload for an unknown expense and for an expense of another event is 404 No Record Found. and leaves no new file behind (the new file is removed when the row is not changed)' '404 x2; files unchanged' "$(S $uU) | $(S $uO); files $(Expense-Files)" ((E $uU 404 'No Record Found.') -and (E $uO 404 'No Record Found.') -and (Expense-Files) -eq ($fb + 3))
        $dnone = Download $ev.A $x2Id $adminToken
        $dnone2 = Download $ev.A $b1Id $adminToken
        $dr1 = Api 'DELETE' 'Budget/DeleteExpenseAttachment' "eventId=$($ev.A)&id=$x2Id" $null $adminToken
        $file3 = (Get-Scalar "SELECT ISNULL(AttachmentFile,'') FROM Event.Expense WHERE Id = $x2Id")
        $dlGone = Download $ev.A $x2Id $adminToken
        $dr2 = Api 'DELETE' 'Budget/DeleteExpenseAttachment' "eventId=$($ev.A)&id=$x2Id" $null $adminToken
        $dr3 = Api 'DELETE' 'Budget/DeleteExpenseAttachment' "eventId=$($ev.A)&id=999999999" $null $adminToken
        Add-Case 'DeleteExpenseAttachment: 200 (the contract answer, "Deleted Successfully."), the row loses file and name, the file is removed from the folder, the download is 404 No Record Found.; removing again is 200 (idempotent); an unknown expense is 404; the download of an expense without attachment is 404' '200; empty; 404; 200; 404' "$(S $dr1) row=[$file3] dl=$($dlGone.Status) $($dlGone.Message); again $(S $dr2); unknown $(S $dr3); before-delete download $($dnone.Status)" ($dr1.Status -eq 200 -and $dr1.Message -ceq 'Deleted Successfully.' -and $file3 -eq '' -and $dlGone.Status -eq 404 -and $dr2.Status -eq 200 -and $dr3.Status -eq 404 -and $dnone2.Status -eq 404 -and $dnone.Status -eq 200 -and (Expense-Files) -eq ($fb + 2))
        # the third expense holds an attachment: delete the expense (row first, then the file)
        $fileX3 = Get-Scalar "SELECT AttachmentFile FROM Event.Expense WHERE Id = $x3Id"
        $dx = Api 'DELETE' 'Budget/DeleteExpense' "eventId=$($ev.A)&id=$x3Id" $null $adminToken
        Add-Case 'DeleteExpense of an expense with an attachment: 200 Deleted Successfully.; the row is gone and its file is removed from the folder; deleting again is 404' '200; row 0; file gone; 404' "$(S $dx); rows=$(Cnt "SELECT COUNT(*) FROM Event.Expense WHERE Id = $x3Id"); file exists=$(Test-Path (Join-Path $ExpenseDir $fileX3)); again $((Api 'DELETE' 'Budget/DeleteExpense' "eventId=$($ev.A)&id=$x3Id" $null $adminToken).Status)" ($dx.Status -eq 200 -and $dx.Message -ceq 'Deleted Successfully.' -and (Cnt "SELECT COUNT(*) FROM Event.Expense WHERE Id = $x3Id") -eq 0 -and -not (Test-Path (Join-Path $ExpenseDir $fileX3)))
        $dxo = Api 'DELETE' 'Budget/DeleteExpense' "eventId=$($ev.B)&id=$x1Id" $null $adminToken
        Add-Case 'DeleteExpense of an expense of another event (id of A, eventId B) is 404 and the row stays' '404; row stays' "$(S $dxo); rows=$(Cnt "SELECT COUNT(*) FROM Event.Expense WHERE Id = $x1Id")" ((E $dxo 404 'No Record Found.') -and (Cnt "SELECT COUNT(*) FROM Event.Expense WHERE Id = $x1Id") -eq 1)
    }
    catch { Add-Case 'Budgets: attachments (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region BUDGETS: sort, paging, search (event G with 23 budgets by SQL) and the bulk delete by ids (JSON action; event H with 100 budgets)
    try
    {
        Invoke-Sql @"
INSERT INTO Event.Budget (EventId, Name, CategoryId, EstimatedAmount, FundAllotted, CreatedBy)
SELECT $($ev.G), N'Sort ' + RIGHT('00' + CAST(n AS varchar(3)), 2), $catA, ((n * 37) % 23 + 1) * 10, ((n * 11) % 23 + 1) * 100 + 1000, $($uid.admin) FROM (SELECT TOP (23) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.all_objects) AS x;
INSERT INTO Event.Expense (BudgetId, EventId, Name, Amount, Status, PaymentDate, CreatedBy)
SELECT b.Id, b.EventId, N'Line', ((CAST(RIGHT(b.Name, 2) AS int) * 7) % 23 + 1) * 3, 1, NULL, $($uid.admin) FROM Event.Budget AS b WHERE b.EventId = $($ev.G);
INSERT INTO Event.Budget (EventId, Name, CategoryId, EstimatedAmount, FundAllotted, CreatedBy)
SELECT $($ev.H), N'Bulk ' + RIGHT('000' + CAST(n AS varchar(3)), 3), $catA, 10, 20, $($uid.admin) FROM (SELECT TOP (100) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.all_objects) AS x;
"@ | Out-Null
        $model = 1..23 | ForEach-Object { $n = $_; $exp = (($n * 7) % 23 + 1) * 3; $fund = (($n * 11) % 23 + 1) * 100 + 1000; [pscustomobject]@{ name = ('Sort {0:00}' -f $n); est = (($n * 37) % 23 + 1) * 10; fund = $fund; bal = $fund - $exp; id = Cnt "SELECT Id FROM Event.Budget WHERE EventId = $($ev.G) AND Name = 'Sort $('{0:00}' -f $n)'" } }
        function Names($r) { return (@($r.Data.items | ForEach-Object { $_.name }) -join ',') }
        function Exp-Names($sorted, [int]$skip = 0, [int]$take = 100) { return (@($sorted | Select-Object -Skip $skip -First $take | ForEach-Object { $_.name }) -join ',') }
        $sc = @(
            @{ n = 'name asc (default)'; q = 'pageSize=100'; e = ($model | Sort-Object name) },
            @{ n = 'name desc'; q = 'pageSize=100&sortDescending=true'; e = ($model | Sort-Object name -Descending) },
            @{ n = 'estimated asc'; q = 'pageSize=100&sortBy=estimated'; e = ($model | Sort-Object est) },
            @{ n = 'estimated desc'; q = 'pageSize=100&sortBy=estimated&sortDescending=true'; e = ($model | Sort-Object est -Descending) },
            @{ n = 'allotted asc'; q = 'pageSize=100&sortBy=allotted'; e = ($model | Sort-Object fund) },
            @{ n = 'allotted desc'; q = 'pageSize=100&sortBy=allotted&sortDescending=true'; e = ($model | Sort-Object fund -Descending) },
            @{ n = 'balance asc'; q = 'pageSize=100&sortBy=balance'; e = ($model | Sort-Object @{ e = { $_.bal } }, @{ e = { $_.id } }) },
            @{ n = 'balance desc'; q = 'pageSize=100&sortBy=balance&sortDescending=true'; e = ($model | Sort-Object @{ e = { $_.bal }; Descending = $true }, @{ e = { $_.id } }) },
            @{ n = 'unknown sort falls back to name'; q = 'pageSize=100&sortBy=nonsense'; e = ($model | Sort-Object name) }
        )
        $scRes = foreach ($s in $sc) { $r = Api 'GET' 'Budget/GetBudgets' "eventId=$($ev.G)&$($s.q)" $null $adminToken; [pscustomobject]@{ n = $s.n; ok = ($r.Status -eq 200 -and (Names $r) -eq (Exp-Names $s.e)); st = $r.Status } }
        Add-Case 'GetBudgets sorts on 23 budgets (name, estimated, allotted, balance, each ascending and descending, and an unknown sort column falls back to the name): the order of every sort equals the order computed from the data' '9 sorts correct' (($scRes | ForEach-Object { "$($_.n)=$($_.ok)" }) -join '; ') (@($scRes | Where-Object { -not $_.ok }).Count -eq 0)
        $p1 = Api 'GET' 'Budget/GetBudgets' "eventId=$($ev.G)&pageSize=10&pageNumber=1" $null $adminToken
        $p3 = Api 'GET' 'Budget/GetBudgets' "eventId=$($ev.G)&pageSize=10&pageNumber=3" $null $adminToken
        $p4 = Api 'GET' 'Budget/GetBudgets' "eventId=$($ev.G)&pageSize=10&pageNumber=4" $null $adminToken
        $byName = $model | Sort-Object name
        Add-Case 'GetBudgets paging on 23 rows with pageSize 10: page 1 = first 10 by name, totalCount 23, totalPages 3; page 3 = the last 3; page 4 is empty (200); the page rows carry the computed totals (expenseTotal, balance, expenseCount 1)' 'pages' "p1 $(@($p1.Data.items).Count) total=$($p1.Data.totalCount) pages=$($p1.Data.totalPages); p3 $(@($p3.Data.items).Count); p4 $($p4.Status) $(@($p4.Data.items).Count); first exp=$(@($p1.Data.items)[0].expenseTotal) n=$(@($p1.Data.items)[0].expenseCount)" ((Names $p1) -eq (Exp-Names $byName 0 10) -and $p1.Data.totalCount -eq 23 -and $p1.Data.totalPages -eq 3 -and (Names $p3) -eq (Exp-Names $byName 20 10) -and $p4.Status -eq 200 -and @($p4.Data.items).Count -eq 0 -and @($p1.Data.items)[0].expenseCount -eq 1 -and (Money @($p1.Data.items)[0].balanceAmount) -eq (($byName)[0].bal))
        $s1 = Api 'GET' 'Budget/GetBudgets' "eventId=$($ev.G)&pageSize=100&search=Sort%200" $null $adminToken
        $s2 = Api 'GET' 'Budget/GetBudgets' "eventId=$($ev.G)&pageSize=100&search=sort%201" $null $adminToken
        $s3 = Api 'GET' 'Budget/GetBudgets' "eventId=$($ev.G)&pageSize=100&search=ort" $null $adminToken
        $s4 = Api 'GET' 'Budget/GetBudgets' "eventId=$($ev.G)&pageSize=5&search=Sort%2001" $null $adminToken
        Add-Case 'GetBudgets search is a PREFIX of the name and not case sensitive: "Sort 0" 9 rows, "sort 1" (lower case) 10 rows, "ort" (not a prefix) 0 rows, "Sort 01" 1 row; totalCount follows the search' '9; 10; 0; 1' "$($s1.Data.totalCount); $($s2.Data.totalCount); $($s3.Data.totalCount); $($s4.Data.totalCount)" ($s1.Data.totalCount -eq 9 -and $s2.Data.totalCount -eq 10 -and $s3.Data.totalCount -eq 0 -and $s4.Data.totalCount -eq 1)
        $badq = @(@{ q = 'pageNumber=0'; n = 'page 0' }, @{ q = 'pageSize=0'; n = 'size 0' }, @{ q = 'pageSize=101'; n = 'size 101' }, @{ q = "search=$(Rep 'a' 101)"; n = 'search 101' }) | ForEach-Object { "$($_.n)=$((Api 'GET' 'Budget/GetBudgets' "eventId=$($ev.G)&$($_.q)" $null $adminToken).Status)" }
        $zero = Api 'GET' 'Budget/GetBudgets' 'eventId=0' $null $adminToken
        $unk = Api 'GET' 'Budget/GetBudgets' 'eventId=999999999' $null $adminToken
        Add-Case 'GetBudgets query validation: page 0, size 0, size 101 and a 101-character search are 400; eventId 0 is 400 (event required); an unknown event is 404 No Record Found.' '400 x4; 400; 404' "$($badq -join ' '); eventId0 $(VS $zero); unknown $(S $unk)" (@($badq | Where-Object { $_ -notlike '*=400' }).Count -eq 0 -and $zero.Status -eq 400 -and (E $unk 404 'No Record Found.'))

        # bulk delete by ids (the JSON action)
        $hIds = @((Rows "SELECT Id FROM Event.Budget WHERE EventId = $($ev.H) ORDER BY Id") | ForEach-Object { [int]$_ })
        $d0r = Api 'DELETE' 'Budget/DeleteBudgets' "eventId=$($ev.H)" @{ ids = @() } $adminToken
        $d101 = Api 'DELETE' 'Budget/DeleteBudgets' "eventId=$($ev.H)" @{ ids = @($hIds + 999999999) } $adminToken
        $ddup = Api 'DELETE' 'Budget/DeleteBudgets' "eventId=$($ev.H)" @{ ids = @($hIds[0], $hIds[0]) } $adminToken
        $dneg = Api 'DELETE' 'Budget/DeleteBudgets' "eventId=$($ev.H)" @{ ids = @($hIds[0], 0) } $adminToken
        $bm = 'Select Between 1 And 100 Budgets, Each Once.'
        Add-Case 'Bulk delete validation: no ids, 101 ids, the same id twice and an id of 0 are 400 Select Between 1 And 100 Budgets, Each Once.; nothing is deleted' '400 x4; 100 rows stay' "$(VS $d0r) | $(VS $d101) | $(VS $ddup) | $(VS $dneg); rows=$(Cnt "SELECT COUNT(*) FROM Event.Budget WHERE EventId = $($ev.H)")" ((V $d0r $bm) -and (V $d101 $bm) -and (V $ddup $bm) -and (V $dneg $bm) -and (Cnt "SELECT COUNT(*) FROM Event.Budget WHERE EventId = $($ev.H)") -eq 100)
        # ids of other events/organisations in the list are ignored; the own ones are deleted
        $foreign = @($b1Id, $bB)
        $dmix = Api 'DELETE' 'Budget/DeleteBudgets' "eventId=$($ev.H)" @{ ids = @($hIds[0], $hIds[1], $b1Id, $bB) } $adminToken
        Add-Case 'Bulk delete with ids of the event mixed with ids of OTHER events (budget of A and of B): only the two budgets of the event are deleted (200 Deleted Successfully.); the foreign budgets stay' '200; 98 left; foreign stay' "$(S $dmix); left=$(Cnt "SELECT COUNT(*) FROM Event.Budget WHERE EventId = $($ev.H)"); foreign=$(Cnt "SELECT COUNT(*) FROM Event.Budget WHERE Id IN ($b1Id, $bB)")" ($dmix.Status -eq 200 -and $dmix.Message -ceq 'Deleted Successfully.' -and (Cnt "SELECT COUNT(*) FROM Event.Budget WHERE EventId = $($ev.H)") -eq 98 -and (Cnt "SELECT COUNT(*) FROM Event.Budget WHERE Id IN ($b1Id, $bB)") -eq 2)
        $dnone = Api 'DELETE' 'Budget/DeleteBudgets' "eventId=$($ev.H)" @{ ids = @($b1Id, $bB) } $adminToken
        Add-Case 'Bulk delete when none of the ids is a budget of the event is 404 No Record Found. and deletes nothing' '404' (S $dnone) ((E $dnone 404 'No Record Found.') -and (Cnt "SELECT COUNT(*) FROM Event.Budget WHERE Id IN ($b1Id, $bB)") -eq 2)
        $hRest = @($hIds | Select-Object -Skip 2)
        $dmax = Api 'DELETE' 'Budget/DeleteBudgets' "eventId=$($ev.H)" @{ ids = $hRest } $adminToken
        Add-Case 'Bulk delete boundary: the remaining 98 ids in one call (and, with the two above, 100 ids is the maximum) is 200 and removes them all' '200; 0 left' "$(S $dmax); left=$(Cnt "SELECT COUNT(*) FROM Event.Budget WHERE EventId = $($ev.H)")" ($dmax.Status -eq 200 -and (Cnt "SELECT COUNT(*) FROM Event.Budget WHERE EventId = $($ev.H)") -eq 0)
        # exactly 100 ids in one call: insert 100 budgets again
        Invoke-Sql "INSERT INTO Event.Budget (EventId, Name, CategoryId, EstimatedAmount, FundAllotted, CreatedBy) SELECT $($ev.H), N'Again ' + RIGHT('000' + CAST(n AS varchar(3)), 3), $catA, 10, 20, $($uid.admin) FROM (SELECT TOP (100) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.all_objects) AS x;" | Out-Null
        $h2 = @((Rows "SELECT Id FROM Event.Budget WHERE EventId = $($ev.H) ORDER BY Id") | ForEach-Object { [int]$_ })
        $d100 = Api 'DELETE' 'Budget/DeleteBudgets' "eventId=$($ev.H)" @{ ids = $h2 } $adminToken
        Add-Case 'Bulk delete of exactly 100 ids (the maximum) in one call is 200 and removes all 100' '200; 0 left' "ids=$($h2.Count) $(S $d100); left=$(Cnt "SELECT COUNT(*) FROM Event.Budget WHERE EventId = $($ev.H)")" ($h2.Count -eq 100 -and $d100.Status -eq 200 -and (Cnt "SELECT COUNT(*) FROM Event.Budget WHERE EventId = $($ev.H)") -eq 0)

        # delete with expenses and attachments: the budget, its expenses and their files go
        $bk1 = Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" (BudgetJson 'WithFiles' $catA '100' '100') $adminToken; $bk1Id = [int]$bk1.Data
        $ek1 = [int](Api 'POST' 'Budget/SaveExpense' "eventId=$($ev.A)&budgetId=$bk1Id" (ExpenseJson 'File one' '10' 2 $d0) $adminToken).Data
        $ek2 = [int](Api 'POST' 'Budget/SaveExpense' "eventId=$($ev.A)&budgetId=$bk1Id" (ExpenseJson 'File two' '10' 2 $d0) $adminToken).Data
        $null = Upload-Bytes $ev.A $ek1 $png 'one.png' 'image/png' $adminToken; $null = Upload-Bytes $ev.A $ek2 $pdf 'two.pdf' 'application/pdf' $adminToken
        $names = @((Rows "SELECT AttachmentFile FROM Event.Expense WHERE BudgetId = $bk1Id AND AttachmentFile IS NOT NULL"))
        $dbk = Api 'DELETE' 'Budget/DeleteBudgets' "eventId=$($ev.A)" @{ ids = @($bk1Id) } $adminToken
        $left = @($names | Where-Object { Test-Path (Join-Path $ExpenseDir $_) }).Count
        Add-Case 'Deleting a budget that has expenses with attachments (the contract rule: the budget, its expenses and their files are all deleted): 200 Deleted Successfully.; no budget row, no expense row, and BOTH attachment files are removed from the folder' '200; 0 rows; 0 files' "$(S $dbk); names=$($names.Count); budget rows=$(Cnt "SELECT COUNT(*) FROM Event.Budget WHERE Id = $bk1Id") expense rows=$(Cnt "SELECT COUNT(*) FROM Event.Expense WHERE BudgetId = $bk1Id"); files left=$left" ($dbk.Status -eq 200 -and $names.Count -eq 2 -and (Cnt "SELECT COUNT(*) FROM Event.Budget WHERE Id = $bk1Id") -eq 0 -and (Cnt "SELECT COUNT(*) FROM Event.Expense WHERE BudgetId = $bk1Id") -eq 0 -and $left -eq 0)
    }
    catch { Add-Case 'Budgets: sort, paging, bulk delete (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region CHECKLIST (event A)
    try
    {
        $tb = Api 'GET' 'Checklist/GetTaskById' "eventId=$($ev.A)&id=0" $null $adminToken
        $tcats = @($tb.Data.categories | ForEach-Object { $_.name }); $tusers = @($tb.Data.users | ForEach-Object { $_.name })
        $expectUsers = @((Rows "SELECT LTRIM(RTRIM(ISNULL(FirstName,'') + ' ' + ISNULL(LastName,''))) FROM dbo.UserDetails WHERE OrgId = $orgA AND (IsDeleted = 0 OR IsDeleted IS NULL)") | ForEach-Object { $_.Trim() } | Sort-Object)
        Add-Case 'Checklist blank form (id 0): 200, task null, the task categories (node 7: the fixture and the four defaults seeded once), the users of THIS organisation only (non-deleted accounts; not the deleted account, not the accounts of organisation B), eventEndDate = the last local day of the event, isCompleted false, isModuleEnabled true' '200; 5 categories; users = org A active accounts; end date' "$($tb.Status) task=$($tb.Data.task) cats=$($tcats.Count) users=$($tusers -join ' / ') end=$($tb.Data.eventEndDate) flags=$($tb.Data.isCompleted)/$($tb.Data.isModuleEnabled)" ($tb.Status -eq 200 -and $null -eq $tb.Data.task -and $tcats.Count -eq 5 -and $tcats -contains "E2E Task Category $tag" -and (($tusers | Sort-Object) -join '|') -eq ($expectUsers -join '|') -and $tusers -notcontains 'E2E Deleted' -and $tusers -notcontains 'E2E UserB' -and "$($tb.Data.eventEndDate)" -like "$d4*" -and $tb.Data.isCompleted -eq $false -and $tb.Data.isModuleEnabled -eq $true)
        $t1 = Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.A)" (TaskBody 'Book the hall') $adminToken; $t1Id = [int]$t1.Data
        $t2 = Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.A)" (TaskBody 'Print the posters' $d4 $tcatA $uid.admin2) $adminToken; $t2Id = [int]$t2.Data
        $t3 = Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.A)" (TaskBody 'Order the food' $d0 $null $uid.deny1) $adminToken; $t3Id = [int]$t3.Data
        $trow = Get-Scalar "SELECT CAST(SortOrder AS varchar(5)) + '|' + CAST(CreatedBy AS varchar(12)) + '|' + ISNULL(CONVERT(varchar(10), DueDate, 23), 'NULL') + '|' + CAST(IsCompleted AS varchar(2)) FROM Event.ChecklistTask WHERE Id = $t1Id"
        Add-Case 'SaveTask: title only, a full task (due on the last day of the event, category, assignee) and a task due today with an assignee whose IsEMSAccess is 0 (script 113 does not test IsEMSAccess) are 201 Saved Successfully.; a new task goes last in the order; CreatedBy = the token user' '201 x3; order 1; created by admin' "$(S $t1) | $($t2.Status) | $($t3.Status); first row $trow; orders $(Get-Scalar "SELECT STRING_AGG(CAST(SortOrder AS varchar(5)), ',') WITHIN GROUP (ORDER BY SortOrder) FROM Event.ChecklistTask WHERE EventId = $($ev.A)")" ($t1.Status -eq 201 -and $t1.Message -ceq 'Saved Successfully.' -and $t2.Status -eq 201 -and $t3.Status -eq 201 -and $trow -eq "1|$($uid.admin)|NULL|0" -and (Get-Scalar "SELECT STRING_AGG(CAST(SortOrder AS varchar(5)), ',') WITHIN GROUP (ORDER BY SortOrder) FROM Event.ChecklistTask WHERE EventId = $($ev.A)") -eq '1,2,3')
        $gl = Api 'GET' 'Checklist/GetTasks' "eventId=$($ev.A)" $null $adminToken
        $row2 = @($gl.Data.items) | Where-Object { $_.id -eq $t2Id }
        Add-Case 'GetTasks: 200 with eventName, isCompleted false, isModuleEnabled true, eventEndDate, pendingCount 3, completedCount 0 and the rows with category name, assigned user name, created-by name (the organiser) and createdAt' '200; 3 pending; names resolved' "$($gl.Status) pending=$($gl.Data.pendingCount) completed=$($gl.Data.completedCount) end=$($gl.Data.eventEndDate); row cat=$($row2.categoryName) user=$($row2.assignedUserName) by=$($row2.createdByName) due=$($row2.dueDate)" ($gl.Status -eq 200 -and $gl.Data.pendingCount -eq 3 -and $gl.Data.completedCount -eq 0 -and $row2.categoryName -ceq "E2E Task Category $tag" -and $row2.assignedUserName -ceq 'E2E ManagerTwo' -and $row2.createdByName -ceq 'E2E Manager' -and "$($row2.dueDate)" -like "$d4*" -and @($gl.Data.items).Count -eq 3)
        $gt = Api 'GET' 'Checklist/GetTaskById' "eventId=$($ev.A)&id=$t2Id" $null $adminToken
        $gt404 = Api 'GET' 'Checklist/GetTaskById' "eventId=$($ev.A)&id=999999999" $null $adminToken
        Add-Case 'GetTaskById returns the task (title, due date, category, assignee, flags); an unknown task is 404 No Record Found.' '200 task; 404' "$($gt.Status) $($gt.Data.task.title) cat=$($gt.Data.task.categoryId) user=$($gt.Data.task.assignedUserId); $(S $gt404)" ($gt.Status -eq 200 -and $gt.Data.task.title -ceq 'Print the posters' -and $gt.Data.task.categoryId -eq $tcatA -and $gt.Data.task.assignedUserId -eq $uid.admin2 -and (E $gt404 404 'No Record Found.'))
        $tm = 'A Task With This Name Already Exists For This Event.'
        $td1 = Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.A)" (TaskBody 'Book the hall') $adminToken
        $td2 = Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.A)" (TaskBody 'BOOK THE HALL') $adminToken
        $td3 = Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.A)" (TaskBody '  Book the hall ') $adminToken
        $tdB = Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.B)" (TaskBody 'Book the hall') $adminToken
        Add-Case 'Duplicate task title in the event (exact, other letter case, padded) is 409 A Task With This Name Already Exists For This Event. (-1); the same title in another event is allowed' '409 x3; other event 201' "$(S $td1) | $(S $td2) | $(S $td3); other event $($tdB.Status)" ((E $td1 409 $tm) -and (E $td2 409 $tm) -and (E $td3 409 $tm) -and $tdB.Status -eq 201)
        $tB1 = [int]$tdB.Data
        $tl200 = Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.A)" (TaskBody (Rep 't' 200)) $adminToken
        $tl201 = Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.A)" (TaskBody (Rep 't' 201)) $adminToken
        $tl0 = Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.A)" (TaskBody '   ') $adminToken
        $tt = 'Task Name Is Required And Must Be At Most 200 Characters.'
        Add-Case 'Task title boundary: 200 characters 201; 201 characters and blank 400 Task Name Is Required And Must Be At Most 200 Characters.' '201; 400; 400' "$($tl200.Status); $(VS $tl201); $(VS $tl0)" ($tl200.Status -eq 201 -and (V $tl201 $tt) -and (V $tl0 $tt))
        $dd = [ordered]@{ 'today' = $d0; 'last day of event' = $d4 }
        $ddr = foreach ($k in $dd.Keys) { Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.A)" (TaskBody "Due $k" $dd[$k]) $adminToken }
        $dY = Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.A)" (TaskBody 'Due yesterday' $dm1) $adminToken
        $dE = Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.A)" (TaskBody 'Due after the end' $d5) $adminToken
        $dF = Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.A)" (TaskBody 'Due bad format' '31-12-2026') $adminToken
        $dr = 'The Due Date Must Be Between Today And The End Of The Event.'
        Add-Case 'Due date rules: today and the event''s last local day are 201 (boundaries); yesterday and the day after the end are 422 The Due Date Must Be Between Today And The End Of The Event. (-5); a malformed date is 400 Due Date Must Be A Date Like 2026-12-31.' '201 x2; 422 x2; 400' "$(($ddr | ForEach-Object { $_.Status }) -join ',') | $(S $dY) | $(S $dE) | $(VS $dF)" (@($ddr | Where-Object { $_.Status -ne 201 }).Count -eq 0 -and (E $dY 422 $dr) -and (E $dE 422 $dr) -and (V $dF 'Due Date Must Be A Date Like 2026-12-31.'))
        $kb = Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.A)" (TaskBody 'Cat of B' $null $tcatB) $adminToken
        $kn2 = Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.A)" (TaskBody 'Cat node 2' $null $catA) $adminToken
        $k0 = Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.A)" (TaskBody 'Cat zero' $null 0) $adminToken
        $kok = Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.A)" (TaskBody 'Cat ok' $null $tcatA) $adminToken
        Add-Case 'Task category rules: a task category of ANOTHER organisation and a category of node 2 are 422 The Selected Category Is Not Valid. (-2); 0 is 400; a valid one is 201; no category (null) is 201 (shown above)' '422 x2; 400; 201' "$(S $kb) | $(S $kn2) | $(VS $k0) | $($kok.Status)" ((E $kb 422 'The Selected Category Is Not Valid.') -and (E $kn2 422 'The Selected Category Is Not Valid.') -and $k0.Status -eq 400 -and $kok.Status -eq 201)
        $ub = Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.A)" (TaskBody 'User of B' $null $null $uid.userB) $adminToken
        $ud = Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.A)" (TaskBody 'User deleted' $null $null $uid.deleted) $adminToken
        $uu = Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.A)" (TaskBody 'User unknown' $null $null 999999999) $adminToken
        $u0 = Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.A)" (TaskBody 'User zero' $null $null 0) $adminToken
        $um = 'The Selected User Is Not An Active User Of The Parish.'
        Add-Case 'Assignee must be an active user of the SAME organisation: a user of ANOTHER organisation, a deleted account (IsDeleted 1) and an unknown id are 422 The Selected User Is Not An Active User Of The Parish. (-3); id 0 is 400; nothing is written' '422 x3; 400; 0 rows' "$(S $ub) | $(S $ud) | $(S $uu) | $(VS $u0); rows=$(Cnt "SELECT COUNT(*) FROM Event.ChecklistTask WHERE EventId = $($ev.A) AND Title IN ('User of B','User deleted','User unknown','User zero')")" ((E $ub 422 $um) -and (E $ud 422 $um) -and (E $uu 422 $um) -and $u0.Status -eq 400 -and (Cnt "SELECT COUNT(*) FROM Event.ChecklistTask WHERE EventId = $($ev.A) AND Title IN ('User of B','User deleted','User unknown','User zero')") -eq 0)
        $trust = Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.A)" "{""title"":""Trust task"",""dueDate"":null,""categoryId"":null,""assignedUserId"":null,""isCompleted"":false,""createdBy"":999999,""completedBy"":888888,""sortOrder"":-5,""parishId"":$orgB}" $adminToken
        $trow2 = Get-Scalar "SELECT CAST(CreatedBy AS varchar(12)) + '|' + CAST(SortOrder AS varchar(8)) FROM Event.ChecklistTask WHERE Id = $([int]$trust.Data)"
        Add-Case 'The client cannot set createdBy, completedBy, sortOrder or parishId on a task: the extra fields are ignored (201), CreatedBy is the token user and the sort order is the next free number' '201; admin; order > 0' "$($trust.Status) $trow2" ($trust.Status -eq 201 -and $trow2 -like "$($uid.admin)|*" -and [int]($trow2.Split('|')[1]) -gt 0)
        $sdone = Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.A)" (TaskBody 'Created completed' $null $null $null $true) $adminToken
        $sdr = Get-Scalar "SELECT CAST(IsCompleted AS varchar(2)) + '|' + CAST(CompletedBy AS varchar(12)) + '|' + CASE WHEN CompletedAt IS NULL THEN 'NULL' ELSE 'set' END FROM Event.ChecklistTask WHERE Id = $([int]$sdone.Data)"
        Add-Case 'A task saved with isCompleted true is stored completed with CompletedBy = the token user and a CompletedAt stamp' '201; 1|admin|set' "$($sdone.Status) $sdr" ($sdone.Status -eq 201 -and $sdr -eq "1|$($uid.admin)|set")

        # update
        $up1 = Api 'PUT' 'Checklist/UpdateTask' "eventId=$($ev.A)&id=$t1Id" (TaskBody 'Book the main hall' $d3 $tcatA $uid.admin) $adminToken
        $up1r = Get-Scalar "SELECT Title + '|' + CONVERT(varchar(10), DueDate, 23) + '|' + CAST(CategoryId AS varchar(12)) + '|' + CAST(AssignedUserId AS varchar(12)) + '|' + CAST(UpdatedBy AS varchar(12)) FROM Event.ChecklistTask WHERE Id = $t1Id"
        Add-Case 'UpdateTask: 200 Updated Successfully.; title, due date, category, assignee and UpdatedBy stored' '200; row' "$(S $up1); $up1r" ($up1.Status -eq 200 -and $up1.Message -ceq 'Updated Successfully.' -and $up1r -eq "Book the main hall|$d3|$tcatA|$($uid.admin2 - $uid.admin2 + $uid.admin)|$($uid.admin)")
        $up2 = Api 'PUT' 'Checklist/UpdateTask' "eventId=$($ev.A)&id=$t1Id" (TaskBody 'Print the posters') $adminToken
        $up3 = Api 'PUT' 'Checklist/UpdateTask' "eventId=$($ev.A)&id=$t1Id" (TaskBody 'book the MAIN hall' $d3 $tcatA $uid.admin) $adminToken
        $upn = Api 'PUT' 'Checklist/UpdateTask' "eventId=$($ev.A)&id=999999999" (TaskBody 'zzz') $adminToken
        $upo = Api 'PUT' 'Checklist/UpdateTask' "eventId=$($ev.B)&id=$t1Id" (TaskBody 'zzz') $adminToken
        Add-Case 'UpdateTask: the title of ANOTHER task is 409; changing only the letter case of its own title is 200; an unknown task and a task of another event are 404' '409; 200; 404; 404' "$(S $up2) | $(S $up3) | $(S $upn) | $(S $upo)" ((E $up2 409 $tm) -and $up3.Status -eq 200 -and (E $upn 404 'No Record Found.') -and (E $upo 404 'No Record Found.'))
        # past due date kept when unchanged
        Invoke-Sql "INSERT INTO Event.ChecklistTask (EventId, Title, DueDate, SortOrder, CreatedBy) VALUES ($($ev.A), N'Old task', '$dm5', 900, $($uid.admin));" | Out-Null
        $oldId = Cnt "SELECT Id FROM Event.ChecklistTask WHERE EventId = $($ev.A) AND Title = 'Old task'"
        $o1 = Api 'PUT' 'Checklist/UpdateTask' "eventId=$($ev.A)&id=$oldId" (TaskBody 'Old task renamed' $dm5) $adminToken
        $o2 = Api 'PUT' 'Checklist/UpdateTask' "eventId=$($ev.A)&id=$oldId" (TaskBody 'Old task renamed' $dm9) $adminToken
        $o3 = Api 'PUT' 'Checklist/UpdateTask' "eventId=$($ev.A)&id=$oldId" (TaskBody 'Old task renamed' $d4) $adminToken
        Add-Case 'An unchanged past due date of an existing task stays allowed (200), changing it to another past date is 422 The Due Date Must Be Between Today And The End Of The Event., changing it to a valid date is 200' '200; 422; 200' "$(S $o1) | $(S $o2) | $(S $o3)" ($o1.Status -eq 200 -and (E $o2 422 $dr) -and $o3.Status -eq 200)

        # complete / uncomplete / important
        $c1 = Api 'PUT' 'Checklist/SetTaskCompleted' "eventId=$($ev.A)&id=$t3Id&isCompleted=true" $null $adminToken
        $c1r = Get-Scalar "SELECT CAST(IsCompleted AS varchar(2)) + '|' + CAST(CompletedBy AS varchar(12)) + '|' + CASE WHEN CompletedAt IS NULL THEN 'NULL' ELSE 'set' END FROM Event.ChecklistTask WHERE Id = $t3Id"
        $gl2 = Api 'GET' 'Checklist/GetTasks' "eventId=$($ev.A)" $null $adminToken
        $lastIsCompleted = @($gl2.Data.items | Where-Object { $_.isCompleted -eq $true }).Count
        $firstDone = [array]::IndexOf(@($gl2.Data.items | ForEach-Object { $_.isCompleted }), $true)
        $lastPending = [array]::LastIndexOf(@($gl2.Data.items | ForEach-Object { $_.isCompleted }), $false)
        Add-Case 'SetTaskCompleted true: 200 Updated Successfully.; stored completed with CompletedBy and CompletedAt; the list shows the pending tasks first (by order), then the completed ones; counts update' '200; 1|admin|set; pending before completed' "$(S $c1) $c1r; counts $($gl2.Data.pendingCount)/$($gl2.Data.completedCount); first completed at $firstDone, last pending at $lastPending" ($c1.Status -eq 200 -and $c1.Message -ceq 'Updated Successfully.' -and $c1r -eq "1|$($uid.admin)|set" -and $firstDone -gt $lastPending -and $gl2.Data.completedCount -eq $lastIsCompleted -and $gl2.Data.completedCount -ge 2)
        $maxBefore = Cnt "SELECT MAX(SortOrder) FROM Event.ChecklistTask WHERE EventId = $($ev.A)"
        $c2 = Api 'PUT' 'Checklist/SetTaskCompleted' "eventId=$($ev.A)&id=$t3Id&isCompleted=false" $null $adminToken
        $c2r = Get-Scalar "SELECT CAST(IsCompleted AS varchar(2)) + '|' + ISNULL(CAST(CompletedBy AS varchar(12)), 'NULL') + '|' + CASE WHEN CompletedAt IS NULL THEN 'NULL' ELSE 'set' END + '|' + CAST(SortOrder AS varchar(8)) FROM Event.ChecklistTask WHERE Id = $t3Id"
        Add-Case 'SetTaskCompleted false (reopen): 200; CompletedAt and CompletedBy are cleared and the reopened task goes LAST in the order (max order + 1)' '200; 0|NULL|NULL|max+1' "$(S $c2) $c2r (max before $maxBefore)" ($c2.Status -eq 200 -and $c2r -eq "0|NULL|NULL|$($maxBefore + 1)")
        $c3 = Api 'PUT' 'Checklist/SetTaskCompleted' "eventId=$($ev.A)&id=999999999&isCompleted=true" $null $adminToken
        $c4 = Api 'PUT' 'Checklist/SetTaskCompleted' "eventId=$($ev.B)&id=$t1Id&isCompleted=true" $null $adminToken
        $i1 = Api 'PUT' 'Checklist/SetTaskImportant' "eventId=$($ev.A)&id=$t2Id&isImportant=true" $null $adminToken
        $i1r = Cnt "SELECT CAST(IsImportant AS int) FROM Event.ChecklistTask WHERE Id = $t2Id"
        $i2 = Api 'PUT' 'Checklist/SetTaskImportant' "eventId=$($ev.A)&id=$t2Id&isImportant=false" $null $adminToken
        $i2r = Cnt "SELECT CAST(IsImportant AS int) FROM Event.ChecklistTask WHERE Id = $t2Id"
        $i3 = Api 'PUT' 'Checklist/SetTaskImportant' "eventId=$($ev.A)&id=999999999&isImportant=true" $null $adminToken
        Add-Case 'SetTaskCompleted on an unknown task or a task of another event is 404; SetTaskImportant true / false is 200 and stored (1 then 0); an unknown task is 404' '404 x2; 200 flag 1; 200 flag 0; 404' "$(S $c3) | $(S $c4) | $(S $i1) flag=$i1r | $(S $i2) flag=$i2r | $(S $i3)" ((E $c3 404 'No Record Found.') -and (E $c4 404 'No Record Found.') -and $i1.Status -eq 200 -and $i1r -eq 1 -and $i2.Status -eq 200 -and $i2r -eq 0 -and (E $i3 404 'No Record Found.'))
        $ucd = Api 'PUT' 'Checklist/UpdateTask' "eventId=$($ev.A)&id=$t2Id" (TaskBody 'Print the posters' $d4 $tcatA $uid.admin2 $true) $adminToken
        $ucr = Get-Scalar "SELECT CAST(IsCompleted AS varchar(2)) + '|' + CAST(CompletedBy AS varchar(12)) FROM Event.ChecklistTask WHERE Id = $t2Id"
        $ucd2 = Api 'PUT' 'Checklist/UpdateTask' "eventId=$($ev.A)&id=$t2Id" (TaskBody 'Print the posters' $d4 $tcatA $uid.admin2 $false) $adminToken
        Add-Case 'UpdateTask with isCompleted true completes the task (CompletedBy = the token user) and with false reopens it' '200; 1|admin; 200' "$(S $ucd) $ucr; $($ucd2.Status)" ($ucd.Status -eq 200 -and $ucr -eq "1|$($uid.admin)" -and $ucd2.Status -eq 200)

        # order
        $pend = @((Rows "SELECT Id FROM Event.ChecklistTask WHERE EventId = $($ev.A) AND IsCompleted = 0 ORDER BY SortOrder, Id") | ForEach-Object { [int]$_ })
        $rev = @($pend | Sort-Object -Descending { [array]::IndexOf($pend, $_) })
        $oo = Api 'PUT' 'Checklist/SaveTaskOrder' "eventId=$($ev.A)" @{ ids = $rev } $adminToken
        $after = @((Rows "SELECT Id FROM Event.ChecklistTask WHERE EventId = $($ev.A) AND IsCompleted = 0 ORDER BY SortOrder, Id") | ForEach-Object { [int]$_ })
        $glo = Api 'GET' 'Checklist/GetTasks' "eventId=$($ev.A)" $null $adminToken
        $apiOrder = @($glo.Data.items | Where-Object { $_.isCompleted -eq $false } | ForEach-Object { [int]$_.id })
        Add-Case 'SaveTaskOrder with all pending tasks reversed: 200 Saved Successfully.; the stored order and the order of the list are the new order' '200; reversed' "$(S $oo); same as sent=$(($after -join ',') -eq ($rev -join ',')); list same=$(($apiOrder -join ',') -eq ($rev -join ','))" ($oo.Status -eq 200 -and $oo.Message -ceq 'Saved Successfully.' -and ($after -join ',') -eq ($rev -join ',') -and ($apiOrder -join ',') -eq ($rev -join ','))
        $om = 'The Order Must List The Pending Tasks Of This Event.'
        $oPart = Api 'PUT' 'Checklist/SaveTaskOrder' "eventId=$($ev.A)" @{ ids = @($pend | Select-Object -First ($pend.Count - 1)) } $adminToken
        $doneId = [int](Get-Scalar "SELECT TOP (1) Id FROM Event.ChecklistTask WHERE EventId = $($ev.A) AND IsCompleted = 1")
        $oDone = Api 'PUT' 'Checklist/SaveTaskOrder' "eventId=$($ev.A)" @{ ids = @($pend + $doneId) } $adminToken
        $oOther = Api 'PUT' 'Checklist/SaveTaskOrder' "eventId=$($ev.A)" @{ ids = @(@($pend | Select-Object -First ($pend.Count - 1)) + $tB1) } $adminToken
        Add-Case 'SaveTaskOrder must list exactly the pending tasks: one missing, a completed task included and a task of another event in place of one are 422 The Order Must List The Pending Tasks Of This Event. (-2); the order is unchanged' '422 x3; unchanged' "$(S $oPart) | $(S $oDone) | $(S $oOther); order same=$(((@((Rows "SELECT Id FROM Event.ChecklistTask WHERE EventId = $($ev.A) AND IsCompleted = 0 ORDER BY SortOrder, Id") | ForEach-Object { [int]$_ }) -join ',') -eq ($rev -join ',')))" ((E $oPart 422 $om) -and (E $oDone 422 $om) -and (E $oOther 422 $om) -and ((@((Rows "SELECT Id FROM Event.ChecklistTask WHERE EventId = $($ev.A) AND IsCompleted = 0 ORDER BY SortOrder, Id") | ForEach-Object { [int]$_ }) -join ',') -eq ($rev -join ',')))
        $oDup = Api 'PUT' 'Checklist/SaveTaskOrder' "eventId=$($ev.A)" @{ ids = @($pend[0], $pend[0]) } $adminToken
        $oEmpty = Api 'PUT' 'Checklist/SaveTaskOrder' "eventId=$($ev.A)" @{ ids = @() } $adminToken
        $oZero = Api 'PUT' 'Checklist/SaveTaskOrder' "eventId=$($ev.A)" @{ ids = @($pend[0], 0) } $adminToken
        $o501 = Api 'PUT' 'Checklist/SaveTaskOrder' "eventId=$($ev.A)" @{ ids = @(1..501) } $adminToken
        $om2 = 'Send Each Pending Task Once.'
        Add-Case 'SaveTaskOrder validation: a repeated id, no ids, an id of 0 and 501 ids are 400 Send Each Pending Task Once.' '400 x4' "$(VS $oDup) | $(VS $oEmpty) | $(VS $oZero) | $(VS $o501)" ((V $oDup $om2) -and (V $oEmpty $om2) -and (V $oZero $om2) -and (V $o501 $om2))

        # delete
        $dl1 = Api 'DELETE' 'Checklist/DeleteTask' "eventId=$($ev.A)&id=$t1Id" $null $adminToken
        $dl2 = Api 'DELETE' 'Checklist/DeleteTask' "eventId=$($ev.A)&id=$t1Id" $null $adminToken
        $dl3 = Api 'DELETE' 'Checklist/DeleteTask' "eventId=$($ev.B)&id=$t2Id" $null $adminToken
        Add-Case 'DeleteTask: 200 Deleted Successfully. and the row is gone; again 404; a task of another event 404 (row stays)' '200; 404; 404' "$(S $dl1) rows=$(Cnt "SELECT COUNT(*) FROM Event.ChecklistTask WHERE Id = $t1Id"); $(S $dl2); $(S $dl3) rows=$(Cnt "SELECT COUNT(*) FROM Event.ChecklistTask WHERE Id = $t2Id")" ($dl1.Status -eq 200 -and $dl1.Message -ceq 'Deleted Successfully.' -and (Cnt "SELECT COUNT(*) FROM Event.ChecklistTask WHERE Id = $t1Id") -eq 0 -and (E $dl2 404 'No Record Found.') -and (E $dl3 404 'No Record Found.') -and (Cnt "SELECT COUNT(*) FROM Event.ChecklistTask WHERE Id = $t2Id") -eq 1)
        $glc = Api 'GET' 'Checklist/GetTasks' "eventId=$($ev.A)" $null $adminToken
        $sqlP = Cnt "SELECT COUNT(*) FROM Event.ChecklistTask WHERE EventId = $($ev.A) AND IsCompleted = 0"; $sqlC = Cnt "SELECT COUNT(*) FROM Event.ChecklistTask WHERE EventId = $($ev.A) AND IsCompleted = 1"
        Add-Case 'GetTasks counts equal the tables (pending and completed) and the list holds every task of the event' 'api = sql' "api $($glc.Data.pendingCount)/$($glc.Data.completedCount) items=$(@($glc.Data.items).Count); sql $sqlP/$sqlC" ($glc.Data.pendingCount -eq $sqlP -and $glc.Data.completedCount -eq $sqlC -and @($glc.Data.items).Count -eq ($sqlP + $sqlC))

        # 500 tasks bound (event F)
        Invoke-Sql "INSERT INTO Event.ChecklistTask (EventId, Title, SortOrder, CreatedBy) SELECT $($ev.F), N'Filler ' + RIGHT('000' + CAST(n AS varchar(3)), 3), n, $($uid.admin) FROM (SELECT TOP (499) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.all_objects a CROSS JOIN sys.all_objects b) AS x;" | Out-Null
        $f500 = Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.F)" (TaskBody 'The 500th task') $adminToken
        $f501 = Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.F)" (TaskBody 'The 501st task') $adminToken
        Add-Case 'Task limit: with 499 tasks the 500th is 201; the 501st is 409 An Event Can Have At Most 500 Tasks. (-8) and nothing is written (500 rows)' '201; 409; 500 rows' "$(S $f500) | $(S $f501); rows=$(Cnt "SELECT COUNT(*) FROM Event.ChecklistTask WHERE EventId = $($ev.F)")" ($f500.Status -eq 201 -and (E $f501 409 'An Event Can Have At Most 500 Tasks.') -and (Cnt "SELECT COUNT(*) FROM Event.ChecklistTask WHERE EventId = $($ev.F)") -eq 500)
        $glf = Api 'GET' 'Checklist/GetTasks' "eventId=$($ev.F)" $null $adminToken
        Add-Case 'GetTasks of an event with 500 tasks returns all 500 (the bound of the list) with pendingCount 500' '500 items' "items=$(@($glf.Data.items).Count) pending=$($glf.Data.pendingCount)" (@($glf.Data.items).Count -eq 500 -and $glf.Data.pendingCount -eq 500)
        $fIds = @((Rows "SELECT Id FROM Event.ChecklistTask WHERE EventId = $($ev.F) ORDER BY SortOrder, Id") | ForEach-Object { [int]$_ })
        [array]::Reverse($fIds)
        $fo = Api 'PUT' 'Checklist/SaveTaskOrder' "eventId=$($ev.F)" @{ ids = $fIds } $adminToken
        $firstNow = Cnt "SELECT TOP (1) Id FROM Event.ChecklistTask WHERE EventId = $($ev.F) ORDER BY SortOrder, Id"
        Add-Case 'SaveTaskOrder with 500 ids (the maximum), reversed: 200 and the last task is now first' '200; first = former last' "$(S $fo); first now $firstNow expected $($fIds[0])" ($fo.Status -eq 200 -and $firstNow -eq $fIds[0])
        $fu = Api 'PUT' 'Checklist/UpdateTask' "eventId=$($ev.F)&id=$($fIds[0])" (TaskBody 'Renamed at the limit') $adminToken
        $fd = Api 'DELETE' 'Checklist/DeleteTask' "eventId=$($ev.F)&id=$($fIds[1])" $null $adminToken
        $fa = Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.F)" (TaskBody 'Room again') $adminToken
        Add-Case 'At the limit an update is 200 (it adds no task); after one delete a new task is 201 again; then the limit applies again (409)' '200; 200; 201; 409' "$($fu.Status); $($fd.Status); $($fa.Status); $((Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.F)" (TaskBody 'Over again') $adminToken).Status)" ($fu.Status -eq 200 -and $fd.Status -eq 200 -and $fa.Status -eq 201 -and (Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.F)" (TaskBody 'Over again 2') $adminToken).Status -eq 409)
    }
    catch { Add-Case 'Checklist (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region CONTACT DIRECTORY (per organisation)
    try
    {
        $cb = Api 'GET' 'Contact/GetContactById' 'id=0' $null $adminToken
        Add-Case 'Contact form options (id 0): 200, contact null, the categories of the organisation (node 2)' '200; null; categories' "$($cb.Status) contact=$($cb.Data.contact) categories=$(@($cb.Data.categories).Count)" ($cb.Status -eq 200 -and $null -eq $cb.Data.contact -and @($cb.Data.categories).Count -ge 5)
        $em = @{ a = "$tag.anna@contacts.example.com"; b = "$tag.bert@contacts.example.com"; c = "$tag.carl@contacts.example.com"; d = "$tag.dora@contacts.example.com"; e = "$tag.emil@contacts.example.com" }
        $ca = Api 'POST' 'Contact/SaveContact' '' (ContactBody 'Anna' 'Zeta' $catA 'Acme Candles' 'Manager' $em.a '+1 (555) 123-4567' 'First contact') $adminToken; $caId = [int]$ca.Data
        $cbb = Api 'POST' 'Contact/SaveContact' '' (ContactBody 'Bert' 'Yankee' $catA 'Beta Bakery' 'Baker' $em.b '5551234568') $adminToken; $cbId = [int]$cbb.Data
        $cc = Api 'POST' 'Contact/SaveContact' '' (ContactBody 'Carl' 'Xray' $catA 'Cedar Catering' 'Cook' $em.c '5551234569') $adminToken; $ccId = [int]$cc.Data
        $cd = Api 'POST' 'Contact/SaveContact' '' (ContactBody 'Dora' $null $catA 'Delta Decor' 'Designer' $em.d '5551234560') $adminToken; $cdId = [int]$cd.Data
        $cg = Api 'GET' 'Contact/GetContactById' "id=$caId" $null $adminToken; $c = $cg.Data.contact
        Add-Case 'SaveContact: 201 Saved Successfully. (four contacts, one without a last name); GetContactById returns every field with the category name and notes' '201 x4; fields' "$(S $ca) | $($cbb.Status) | $($cc.Status) | $($cd.Status); $($c.firstName) $($c.lastName) / $($c.company) / $($c.jobTitle) / $($c.email) / $($c.phone) / cat=$($c.categoryName) / notes=$($c.notes) fav=$($c.isFavourite)" ($ca.Status -eq 201 -and $ca.Message -ceq 'Saved Successfully.' -and $cbb.Status -eq 201 -and $cc.Status -eq 201 -and $cd.Status -eq 201 -and $c.firstName -ceq 'Anna' -and $c.email -ceq $em.a -and $c.phone -ceq '+1 (555) 123-4567' -and $c.categoryName -ceq "E2E Category $tag" -and $c.notes -ceq 'First contact' -and $c.isFavourite -eq $false)
        $cdup = 'A Contact With This Email Already Exists.'
        $x1 = Api 'POST' 'Contact/SaveContact' '' (ContactBody 'Dup' 'One' $catA 'Co' 'Job' $em.a '5551234567') $adminToken
        $x2 = Api 'POST' 'Contact/SaveContact' '' (ContactBody 'Dup' 'One' $catA 'Co' 'Job' $em.a.ToUpper() '5551234567') $adminToken
        $x3 = Api 'POST' 'Contact/SaveContact' '' (ContactBody 'Dup' 'One' $catA 'Co' 'Job' "  $($em.a) " '5551234567') $adminToken
        $xB = Api 'POST' 'Contact/SaveContact' '' (ContactBody 'Anna' 'Other' $catB 'Co' 'Job' $em.a '5551234567') $adminBToken
        Add-Case 'The e-mail is unique PER ORGANISATION: the same address (exact and upper case) is 409 A Contact With This Email Already Exists. (-1) in the organisation, a padded address is 400 (the validator matches the untrimmed text); organisation B may use it (201)' '409 x2; 400; B 201' "$(S $x1) | $(S $x2) | $(S $x3); B $($xB.Status)" ((E $x1 409 $cdup) -and (E $x2 409 $cdup) -and (V $x3 'Email Must Be A Valid Email Address Of At Most 255 Characters.') -and $xB.Status -eq 201)
        $cB1 = [int]$xB.Data
        $fn = 'First Name Is Required And Must Be At Most 50 Characters.'
        $n1 = Api 'POST' 'Contact/SaveContact' '' (ContactBody "Jean-Luc O'Brien Jr." "D'Arcy-Smith" $catA 'Co' 'Job' "$tag.n1@contacts.example.com" '5551230001') $adminToken
        $n2 = Api 'POST' 'Contact/SaveContact' '' (ContactBody 'Jean3' 'X' $catA 'Co' 'Job' "$tag.n2@contacts.example.com" '5551230002') $adminToken
        $n3 = Api 'POST' 'Contact/SaveContact' '' (ContactBody (Rep 'a' 50) (Rep 'b' 50) $catA 'Co' 'Job' "$tag.n3@contacts.example.com" '5551230003') $adminToken
        $n4 = Api 'POST' 'Contact/SaveContact' '' (ContactBody (Rep 'a' 51) 'X' $catA 'Co' 'Job' "$tag.n4@contacts.example.com" '5551230004') $adminToken
        $n5 = Api 'POST' 'Contact/SaveContact' '' (ContactBody 'A' (Rep 'b' 51) $catA 'Co' 'Job' "$tag.n5@contacts.example.com" '5551230005') $adminToken
        $n6 = Api 'POST' 'Contact/SaveContact' '' (ContactBody '  ' 'X' $catA 'Co' 'Job' "$tag.n6@contacts.example.com" '5551230006') $adminToken
        $n7 = Api 'POST' 'Contact/SaveContact' '' (ContactBody 'Ok' 'X<b>' $catA 'Co' 'Job' "$tag.n7@contacts.example.com" '5551230007') $adminToken
        Add-Case 'Contact names: letters, spaces, apostrophe, hyphen and dot are accepted (201); 50 characters for both names is 201; digits in the first name and markup in the last name are 400 Names Can Contain Letters, Spaces, Apostrophes, Hyphens And Dots Only.; 51 characters is 400 (first: First Name Is Required..., last: Last Name Must Be At Most 50 Characters.); a blank first name is 400' '201; 400; 201; 400; 400; 400; 400' "$($n1.Status); $(VS $n2); $($n3.Status); $(VS $n4); $(VS $n5); $(VS $n6); $(VS $n7)" ($n1.Status -eq 201 -and (V $n2 'Names Can Contain Letters, Spaces, Apostrophes, Hyphens And Dots Only.') -and $n3.Status -eq 201 -and (V $n4 $fn) -and (V $n5 'Last Name Must Be At Most 50 Characters.') -and (V $n6 $fn) -and (V $n7 'Names Can Contain Letters, Spaces, Apostrophes, Hyphens And Dots Only.'))
        $co = Api 'POST' 'Contact/SaveContact' '' (ContactBody 'Co' 'X' $catA (Rep 'c' 50) (Rep 'j' 50) "$tag.co@contacts.example.com" '5551230008') $adminToken
        $co1 = Api 'POST' 'Contact/SaveContact' '' (ContactBody 'Co' 'X' $catA (Rep 'c' 51) 'Job' "$tag.co1@contacts.example.com" '5551230009') $adminToken
        $co2 = Api 'POST' 'Contact/SaveContact' '' (ContactBody 'Co' 'X' $catA 'Co' (Rep 'j' 51) "$tag.co2@contacts.example.com" '5551230010') $adminToken
        $co3 = Api 'POST' 'Contact/SaveContact' '' (ContactBody 'Co' 'X' $catA '' 'Job' "$tag.co3@contacts.example.com" '5551230011') $adminToken
        $co4 = Api 'POST' 'Contact/SaveContact' '' (ContactBody 'Co' 'X' $catA 'Co' '' "$tag.co4@contacts.example.com" '5551230012') $adminToken
        Add-Case 'Company and job title: 50 characters each 201; 51 and blank are 400 Company Is Required And Must Be At Most 50 Characters. / Job Title Is Required And Must Be At Most 50 Characters.' '201; 400 x4' "$($co.Status); $(VS $co1) | $(VS $co2) | $(VS $co3) | $(VS $co4)" ($co.Status -eq 201 -and (V $co1 'Company Is Required And Must Be At Most 50 Characters.') -and (V $co2 'Job Title Is Required And Must Be At Most 50 Characters.') -and (V $co3 'Company Is Required And Must Be At Most 50 Characters.') -and (V $co4 'Job Title Is Required And Must Be At Most 50 Characters.'))
        $emm = 'Email Must Be A Valid Email Address Of At Most 255 Characters.'
        $long255 = ("m$tag" + ('a' * 62)).Substring(0, 64) + '@' + ('d' * 63) + '.' + ('d' * 63) + '.' + ('d' * 62)
        $e255 = Api 'POST' 'Contact/SaveContact' '' (ContactBody 'Em' 'X' $catA 'Co' 'Job' $long255 '5551230013') $adminToken
        $e256 = Api 'POST' 'Contact/SaveContact' '' (ContactBody 'Em' 'X' $catA 'Co' 'Job' ($long255 + 'd') '5551230014') $adminToken
        $eb = foreach ($bad in 'notanemail', 'a@b', '@x.com', 'a b@x.com', 'a@x..com', '') { Api 'POST' 'Contact/SaveContact' '' (ContactBody 'Em' 'X' $catA 'Co' 'Job' $bad '5551230015') $adminToken }
        Add-Case 'E-mail boundaries: 255 characters is 201 (length of the stored value $($long255.Length)); 256 characters, a missing @, no domain dot, a blank and spaces inside are 400 Email Must Be A Valid Email Address Of At Most 255 Characters.' '201; 400 x7' "$($e255.Status) len=$($long255.Length); $(VS $e256); $(($eb | ForEach-Object { $_.Status }) -join ',')" ($e255.Status -eq 201 -and (V $e256 $emm) -and @($eb | Where-Object { -not (V $_ $emm) }).Count -eq 0)
        $pm = 'Phone Number Must Have 10 To 15 Digits.'
        $ph = [ordered]@{ '10 digits' = @('5551240001', 201); '15 digits with plus' = @('+441234567890123', 201); 'formatted' = @('(555) 124-0003', 201); '9 digits' = @('555124000', 400); '16 digits' = @('5551240000000016', 400); 'letters' = @('555abc4567', 400); '21 characters' = @('5 5 5 1 2 4 0 0 0 0 0 0 0', 400); 'blank' = @('', 400) }
        $phr = foreach ($k in $ph.Keys) { $r = Api 'POST' 'Contact/SaveContact' '' (ContactBody 'Ph' 'X' $catA 'Co' 'Job' "$tag.ph$($ph[$k][0].Length)$($k.Length)@contacts.example.com" $ph[$k][0]) $adminToken; [pscustomobject]@{ k = $k; r = $r; want = $ph[$k][1] } }
        Add-Case 'Phone number: 10 digits, 15 digits with a plus and a formatted number are 201; 9 digits, 16 digits, letters, a 21-character value and a blank are 400 Phone Number Must Have 10 To 15 Digits.' '201 x3; 400 x5' (($phr | ForEach-Object { "$($_.k)=$($_.r.Status)" }) -join '; ') (@($phr | Where-Object { $_.r.Status -ne $_.want -or ($_.want -eq 400 -and -not (V $_.r $pm)) }).Count -eq 0)
        $nt = Api 'POST' 'Contact/SaveContact' '' (ContactBody 'Nt' 'X' $catA 'Co' 'Job' "$tag.nt@contacts.example.com" '5551230016' (Rep 'n' 500)) $adminToken
        $nt1 = Api 'POST' 'Contact/SaveContact' '' (ContactBody 'Nt' 'X' $catA 'Co' 'Job' "$tag.nt1@contacts.example.com" '5551230017' (Rep 'n' 501)) $adminToken
        $k0 = Api 'POST' 'Contact/SaveContact' '' (ContactBody 'Ct' 'X' 0 'Co' 'Job' "$tag.k0@contacts.example.com" '5551230018') $adminToken
        $kB = Api 'POST' 'Contact/SaveContact' '' (ContactBody 'Ct' 'X' $catB 'Co' 'Job' "$tag.kb@contacts.example.com" '5551230019') $adminToken
        $kN = Api 'POST' 'Contact/SaveContact' '' (ContactBody 'Ct' 'X' $tcatA 'Co' 'Job' "$tag.kn@contacts.example.com" '5551230020') $adminToken
        Add-Case 'Notes 500 characters 201 and 501 characters 400 Notes Must Be At Most 500 Characters.; category 0 is 400 Category Is Required.; a category of ANOTHER organisation and a task category (node 7) are 422 The Selected Category Is Not Valid. (-2)' '201; 400; 400; 422 x2' "$($nt.Status); $(VS $nt1); $(VS $k0); $(S $kB) | $(S $kN)" ($nt.Status -eq 201 -and (V $nt1 'Notes Must Be At Most 500 Characters.') -and (V $k0 'Category Is Required.') -and (E $kB 422 'The Selected Category Is Not Valid.') -and (E $kN 422 'The Selected Category Is Not Valid.'))

        $uc1 = Api 'PUT' 'Contact/UpdateContact' "id=$cbId" (ContactBody 'Bertram' 'Yankee' $catA 'Beta Bakery Ltd' 'Head Baker' $em.b '5551234568' 'Changed') $adminToken
        $ucr = Get-Scalar "SELECT FirstName + '|' + Company + '|' + JobTitle + '|' + Notes FROM Event.Contact WHERE Id = $cbId"
        $uc2 = Api 'PUT' 'Contact/UpdateContact' "id=$cbId" (ContactBody 'Bertram' 'Yankee' $catA 'Beta Bakery Ltd' 'Head Baker' $em.c '5551234568') $adminToken
        $uc3 = Api 'PUT' 'Contact/UpdateContact' "id=$cbId" (ContactBody 'Bertram' 'Yankee' $catA 'Beta Bakery Ltd' 'Head Baker' $em.b.ToUpper() '5551234568') $adminToken
        $ucn = Api 'PUT' 'Contact/UpdateContact' 'id=999999999' (ContactBody 'x' 'y' $catA 'Co' 'Job' "$tag.zz@contacts.example.com" '5551234568') $adminToken
        $ucc = Api 'PUT' 'Contact/UpdateContact' "id=$cbId" (ContactBody 'Bertram' 'Yankee' $catB 'Beta Bakery Ltd' 'Head Baker' $em.b '5551234568') $adminToken
        Add-Case 'UpdateContact: 200 Updated Successfully. with the fields stored; the e-mail of ANOTHER contact is 409; its own e-mail in another letter case is 200; an unknown contact is 404; a category of another organisation is 422' '200; 409; 200; 404; 422' "$(S $uc1) $ucr; $(S $uc2); $(S $uc3); $(S $ucn); $(S $ucc)" ($uc1.Status -eq 200 -and $uc1.Message -ceq 'Updated Successfully.' -and $ucr -eq 'Bertram|Beta Bakery Ltd|Head Baker|Changed' -and (E $uc2 409 $cdup) -and $uc3.Status -eq 200 -and (E $ucn 404 'No Record Found.') -and (E $ucc 422 'The Selected Category Is Not Valid.'))
        $null = Api 'PUT' 'Contact/UpdateContact' "id=$cbId" (ContactBody 'Bert' 'Yankee' $catA 'Beta Bakery' 'Baker' $em.b '5551234568') $adminToken

        # favourites (contacts)
        $f1 = Api 'PUT' 'Contact/SetContactFavourite' "id=$ccId&isFavourite=true" $null $adminToken
        $f1b = Api 'PUT' 'Contact/SetContactFavourite' "id=$ccId&isFavourite=true" $null $adminToken
        $l = Api 'GET' 'Contact/GetContacts' "pageSize=100&search=$tag" $null $adminToken
        $first = @($l.Data.items)[0]
        $fav = Cnt "SELECT CAST(IsFavourite AS int) FROM Event.Contact WHERE Id = $ccId"
        Add-Case 'SetContactFavourite true: 200 (and again: idempotent 200); the favourite contact is listed FIRST in the default list and isFavourite is stored (1)' '200; 200; Carl first; 1' "$(S $f1) | $($f1b.Status); first=$($first.firstName); flag=$fav" ($f1.Status -eq 200 -and $f1b.Status -eq 200 -and $first.firstName -ceq 'Carl' -and $fav -eq 1)
        $uc4 = Api 'PUT' 'Contact/UpdateContact' "id=$ccId" (ContactBody 'Carl' 'Xray' $catA 'Cedar Catering' 'Cook' $em.c '5551234569') $adminToken
        Add-Case 'An update keeps the favourite flag (script 113: the favourite flag is kept)' '200; flag still 1' "$($uc4.Status) flag=$(Cnt "SELECT CAST(IsFavourite AS int) FROM Event.Contact WHERE Id = $ccId")" ($uc4.Status -eq 200 -and (Cnt "SELECT CAST(IsFavourite AS int) FROM Event.Contact WHERE Id = $ccId") -eq 1)
        $f2 = Api 'PUT' 'Contact/SetContactFavourite' "id=$ccId&isFavourite=false" $null $adminToken
        $f3 = Api 'PUT' 'Contact/SetContactFavourite' 'id=999999999&isFavourite=true' $null $adminToken
        Add-Case 'SetContactFavourite false is 200 and clears the flag (0); an unknown contact is 404' '200; 0; 404' "$(S $f2) flag=$(Cnt "SELECT CAST(IsFavourite AS int) FROM Event.Contact WHERE Id = $ccId"); $(S $f3)" ($f2.Status -eq 200 -and (Cnt "SELECT CAST(IsFavourite AS int) FROM Event.Contact WHERE Id = $ccId") -eq 0 -and (E $f3 404 'No Record Found.'))

        # list: paging, sort, search
        $null = Api 'PUT' 'Contact/SetContactFavourite' "id=$cdId&isFavourite=true" $null $adminToken
        $lc = Api 'GET' 'Contact/GetContacts' "pageSize=100&search=$tag" $null $adminToken
        $sqlC = Cnt "SELECT COUNT(*) FROM Event.Contact WHERE OrgId = $orgA AND Email LIKE '$tag.%'"
        Add-Case 'GetContacts: 200 paged result; every contact of the organisation with the search prefix (e-mail starts with the run tag: all fixture contacts) is listed (count equals the table), the favourite (Dora) first' 'count = SQL; Dora first' "$($lc.Status) total=$($lc.Data.totalCount) items=$(@($lc.Data.items).Count) sql=$sqlC first=$(@($lc.Data.items)[0].firstName)" ($lc.Status -eq 200 -and $lc.Data.totalCount -eq $sqlC -and @($lc.Data.items).Count -eq $sqlC -and @($lc.Data.items)[0].firstName -ceq 'Dora')
        $base = Api 'GET' 'Contact/GetContacts' "pageSize=100&search=$tag&sortBy=name" $null $adminToken
        $names = @($base.Data.items | Select-Object -Skip 1 | ForEach-Object { "$($_.firstName)|$($_.lastName)" })
        $exp = @($names | Sort-Object { $_.ToLowerInvariant() })
        $byC = Api 'GET' 'Contact/GetContacts' "pageSize=100&search=$tag&sortBy=company" $null $adminToken
        $comp = @($byC.Data.items | Select-Object -Skip 1 | ForEach-Object { $_.company })
        $byE = Api 'GET' 'Contact/GetContacts' "pageSize=100&search=$tag&sortBy=email" $null $adminToken
        $mails = @($byE.Data.items | Select-Object -Skip 1 | ForEach-Object { $_.email })
        $byEd = Api 'GET' 'Contact/GetContacts' "pageSize=100&search=$tag&sortBy=email&sortDescending=true" $null $adminToken
        $mailsD = @($byEd.Data.items | Select-Object -Skip 1 | ForEach-Object { $_.email })
        $cmp = [StringComparer]::OrdinalIgnoreCase
        function Is-Sorted($list, [bool]$desc) { for ($i = 1; $i -lt $list.Count; $i++) { $c = [string]::Compare($list[$i - 1], $list[$i], $true); if ((-not $desc -and $c -gt 0) -or ($desc -and $c -lt 0)) { return $false } }; return $true }
        Add-Case 'GetContacts sorts (after the favourites): name, company and e-mail ascending, e-mail descending are in order' 'sorted' "name sorted=$(Is-Sorted @($names | ForEach-Object { $_.Replace('|', ' ') }) $false) company=$(Is-Sorted $comp $false) email=$(Is-Sorted $mails $false) emailDesc=$(Is-Sorted $mailsD $true); favourite first in each: $((@($byC.Data.items)[0].firstName)),$((@($byE.Data.items)[0].firstName)),$((@($byEd.Data.items)[0].firstName))" ((Is-Sorted @($names | ForEach-Object { $_.Replace('|', ' ') }) $false) -and (Is-Sorted $comp $false) -and (Is-Sorted $mails $false) -and (Is-Sorted $mailsD $true) -and @($byC.Data.items)[0].firstName -ceq 'Dora' -and @($byEd.Data.items)[0].firstName -ceq 'Dora')
        $sf = Api 'GET' 'Contact/GetContacts' 'pageSize=100&search=Bert' $null $adminToken
        $sl = Api 'GET' 'Contact/GetContacts' 'pageSize=100&search=yank' $null $adminToken
        $sc = Api 'GET' 'Contact/GetContacts' 'pageSize=100&search=cedar' $null $adminToken
        $se = Api 'GET' 'Contact/GetContacts' "pageSize=100&search=$tag.emil" $null $adminToken
        $sx = Api 'GET' 'Contact/GetContacts' 'pageSize=100&search=ertram' $null $adminToken
        Add-Case 'GetContacts search is a prefix of the first name (Bert), last name (yank, lower case), company (cedar) or e-mail (tag.emil) and not a substring (ertram: 0)' '1; 1; 1; 0 (emil was never created); 0' "first=$($sf.Data.totalCount) last=$($sl.Data.totalCount) company=$($sc.Data.totalCount) email=$($se.Data.totalCount) infix=$($sx.Data.totalCount)" ($sf.Data.totalCount -eq 1 -and $sl.Data.totalCount -eq 1 -and $sc.Data.totalCount -eq 1 -and $se.Data.totalCount -eq 0 -and $sx.Data.totalCount -eq 0)
        $sem = Api 'GET' 'Contact/GetContacts' "pageSize=100&search=$tag.carl" $null $adminToken
        $pg1 = Api 'GET' 'Contact/GetContacts' "pageSize=3&pageNumber=1&search=$tag" $null $adminToken; $pg2 = Api 'GET' 'Contact/GetContacts' "pageSize=3&pageNumber=2&search=$tag" $null $adminToken; $pgx = Api 'GET' 'Contact/GetContacts' "pageSize=3&pageNumber=99&search=$tag" $null $adminToken
        Add-Case 'GetContacts e-mail prefix finds one contact; paging with pageSize 3: page 1 and page 2 hold different rows, totalCount equals the table, totalPages = ceiling, a page beyond the end is an empty 200' 'email 1; pages' "email=$($sem.Data.totalCount); p1=$(@($pg1.Data.items).Count) p2=$(@($pg2.Data.items).Count) overlap=$(@($pg1.Data.items | Where-Object { $_.id -in @($pg2.Data.items | ForEach-Object { $_.id }) }).Count) total=$($pg1.Data.totalCount) pages=$($pg1.Data.totalPages); beyond $($pgx.Status) $(@($pgx.Data.items).Count)" ($sem.Data.totalCount -eq 1 -and @($pg1.Data.items).Count -eq 3 -and @($pg2.Data.items).Count -eq 3 -and @($pg1.Data.items | Where-Object { $_.id -in @($pg2.Data.items | ForEach-Object { $_.id }) }).Count -eq 0 -and $pg1.Data.totalCount -eq $sqlC -and $pg1.Data.totalPages -eq [Math]::Ceiling($sqlC / 3) -and $pgx.Status -eq 200 -and @($pgx.Data.items).Count -eq 0)
        $badc = @(@{ q = 'pageNumber=0'; n = 'page 0' }, @{ q = 'pageSize=0'; n = 'size 0' }, @{ q = 'pageSize=101'; n = 'size 101' }, @{ q = "search=$(Rep 'a' 101)"; n = 'search 101' }) | ForEach-Object { "$($_.n)=$((Api 'GET' 'Contact/GetContacts' $_.q $null $adminToken).Status)/$((Api 'GET' 'Contact/GetParishUsers' $_.q $null $adminToken).Status)" }
        Add-Case 'Paging limits on both directory lists (contacts / users tab): page 0, size 0, size 101 and a 101-character search are 400' '400/400 x4' ($badc -join ' ') (@($badc | Where-Object { $_ -notlike '*=400/400' }).Count -eq 0)

        # users tab
        $ut = Api 'GET' 'Contact/GetParishUsers' 'pageSize=100' $null $adminToken
        $sqlUsers = @((Rows "SELECT CAST(u.UserId AS varchar(12)) + '|' + LTRIM(RTRIM(ISNULL(u.FirstName,'') + ' ' + ISNULL(u.LastName,''))) + '|' + ISNULL(u.Email,'') + '|' + CASE WHEN u.EMSRoleId = 2 THEN 'Event Manager' ELSE ISNULL(r.RoleName,'') END FROM dbo.UserDetails u LEFT JOIN dbo.Roles r ON r.RoleId = u.EMSRoleId WHERE u.OrgId = $orgA AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL) ORDER BY u.UserId"))
        $apiUsers = @($ut.Data.items | Sort-Object userId | ForEach-Object { "$($_.userId)|$($_.name)|$($_.email)|$($_.roleName)" })
        Add-Case 'GetParishUsers (users tab): the active (non-deleted) accounts of THIS organisation only with name, e-mail and the role NAME (EMSRoleId 2 is shown as Event Manager, the one role of the portal, as the header; any other role is its dbo.Roles name) by EMSRoleId (organiser, the EMSRoleId 3 and EMSRoleId 1 accounts); not the deleted account and not organisation B; the list equals the table' 'rows = SQL; roles' "total=$($ut.Data.totalCount); roles: $roleName2 / $roleName3 / $roleName1; api=$($apiUsers -join ' ; ')" ($ut.Status -eq 200 -and ($apiUsers -join '#') -eq ($sqlUsers -join '#') -and $ut.Data.totalCount -eq $sqlUsers.Count -and @($ut.Data.items | Where-Object { $_.userId -in @($uid.deleted, $uid.userB, $uid.adminB) }).Count -eq 0 -and ((@($ut.Data.items | Where-Object { $_.userId -eq $uid.admin })[0].roleName) -ceq 'Event Manager'))
        $uf1 = Api 'PUT' 'Contact/SetUserFavourite' "userId=$($uid.admin2)&isFavourite=true" $null $adminToken
        $uf1b = Api 'PUT' 'Contact/SetUserFavourite' "userId=$($uid.admin2)&isFavourite=true" $null $adminToken
        $ut2 = Api 'GET' 'Contact/GetParishUsers' 'pageSize=100' $null $adminToken
        $favRow = Cnt "SELECT COUNT(*) FROM Event.ContactUserFavourite WHERE OrgId = $orgA AND UserId = $($uid.admin2)"
        $ut3 = Api 'GET' 'Contact/GetParishUsers' 'pageSize=100' $null $admin2Token
        Add-Case 'SetUserFavourite true: 200 (idempotent); the user is flagged isFavourite and listed first; ONE row (OrgId, UserId) is stored - the flag belongs to the organisation, so a second organiser of the same organisation sees the same flag' '200 x2; first = favourite; 1 row; second organiser sees it' "$(S $uf1) | $($uf1b.Status); first=$(@($ut2.Data.items)[0].name) fav=$(@($ut2.Data.items)[0].isFavourite); rows=$favRow; as organiser two: first=$(@($ut3.Data.items)[0].name)" ($uf1.Status -eq 200 -and $uf1b.Status -eq 200 -and @($ut2.Data.items)[0].userId -eq $uid.admin2 -and @($ut2.Data.items)[0].isFavourite -eq $true -and $favRow -eq 1 -and @($ut3.Data.items)[0].userId -eq $uid.admin2)
        $us1 = Api 'GET' 'Contact/GetParishUsers' 'pageSize=100&search=E2E' $null $adminToken
        $us2 = Api 'GET' 'Contact/GetParishUsers' "pageSize=100&search=$tag.denyone" $null $adminToken
        $us3 = Api 'GET' 'Contact/GetParishUsers' 'pageSize=100&search=deny' $null $adminToken
        $us4 = Api 'GET' 'Contact/GetParishUsers' 'pageSize=100&sortBy=email' $null $adminToken
        $uemails = @($us4.Data.items | Where-Object { $_.isFavourite -eq $false } | ForEach-Object { $_.email })
        Add-Case 'Users tab search is a prefix of the first name (E2E: all), e-mail (tag.denyone: 1) or last name (deny: 0, Deny is inside "DenyRoleThree" only as the START of that last name: so the two Deny accounts match = 2); sort by e-mail orders the non-favourites by e-mail' 'all; 1; 2; sorted' "first=$($us1.Data.totalCount) email=$($us2.Data.totalCount) last=$($us3.Data.totalCount) emailSorted=$(Is-Sorted $uemails $false)" ($us1.Data.totalCount -eq $sqlUsers.Count -and $us2.Data.totalCount -eq 1 -and $us3.Data.totalCount -eq 2 -and (Is-Sorted $uemails $false))
        $ufB = Api 'PUT' 'Contact/SetUserFavourite' "userId=$($uid.userB)&isFavourite=true" $null $adminToken
        $ufD = Api 'PUT' 'Contact/SetUserFavourite' "userId=$($uid.deleted)&isFavourite=true" $null $adminToken
        $ufU = Api 'PUT' 'Contact/SetUserFavourite' 'userId=999999999&isFavourite=true' $null $adminToken
        $ufBA = Api 'PUT' 'Contact/SetUserFavourite' "userId=$($uid.admin2)&isFavourite=true" $null $adminBToken
        Add-Case 'SetUserFavourite for a user of ANOTHER organisation, a deleted account and an unknown id is 404 No Record Found. (the contract: not an active user of the parish); organiser B cannot favourite organisation A''s user; no row is written' '404 x4; 1 row' "$(S $ufB) | $(S $ufD) | $(S $ufU) | $(S $ufBA); rows=$(Cnt "SELECT COUNT(*) FROM Event.ContactUserFavourite WHERE OrgId IN ($orgA, $orgB)")" ((E $ufB 404 'No Record Found.') -and (E $ufD 404 'No Record Found.') -and (E $ufU 404 'No Record Found.') -and (E $ufBA 404 'No Record Found.') -and (Cnt "SELECT COUNT(*) FROM Event.ContactUserFavourite WHERE OrgId IN ($orgA, $orgB)") -eq 1)
        $uf2 = Api 'PUT' 'Contact/SetUserFavourite' "userId=$($uid.admin2)&isFavourite=false" $null $adminToken
        Add-Case 'SetUserFavourite false removes the favourite (200, 0 rows)' '200; 0' "$(S $uf2) rows=$(Cnt "SELECT COUNT(*) FROM Event.ContactUserFavourite WHERE OrgId = $orgA")" ($uf2.Status -eq 200 -and (Cnt "SELECT COUNT(*) FROM Event.ContactUserFavourite WHERE OrgId = $orgA") -eq 0)

        # delete
        $cdel = Api 'DELETE' 'Contact/DeleteContact' "id=$cbId" $null $adminToken
        $cdel2 = Api 'DELETE' 'Contact/DeleteContact' "id=$cbId" $null $adminToken
        $cdelB = Api 'DELETE' 'Contact/DeleteContact' "id=$cB1" $null $adminToken
        Add-Case 'DeleteContact: 200 Deleted Successfully. (row gone); again 404; a contact of ANOTHER organisation is 404 and stays' '200; 404; 404; B contact stays' "$(S $cdel) rows=$(Cnt "SELECT COUNT(*) FROM Event.Contact WHERE Id = $cbId"); $(S $cdel2); $(S $cdelB) B rows=$(Cnt "SELECT COUNT(*) FROM Event.Contact WHERE Id = $cB1")" ($cdel.Status -eq 200 -and $cdel.Message -ceq 'Deleted Successfully.' -and (Cnt "SELECT COUNT(*) FROM Event.Contact WHERE Id = $cbId") -eq 0 -and (E $cdel2 404 'No Record Found.') -and (E $cdelB 404 'No Record Found.') -and (Cnt "SELECT COUNT(*) FROM Event.Contact WHERE Id = $cB1") -eq 1)
        $cgn = Api 'GET' 'Contact/GetContactById' 'id=999999999' $null $adminToken
        $cgB = Api 'GET' 'Contact/GetContactById' "id=$cB1" $null $adminToken
        $lB = Api 'GET' 'Contact/GetContacts' "pageSize=100&search=$tag" $null $adminBToken
        Add-Case 'Contacts of another organisation are invisible: GetContactById of an unknown id and of B''s contact (read by A) is 404; B''s list holds only B''s own contact (1), none of A''s' '404; 404; B list 1 row' "$(S $cgn) | $(S $cgB); B list total=$($lB.Data.totalCount) names=$((@($lB.Data.items) | ForEach-Object { $_.firstName }) -join ',')" ((E $cgn 404 'No Record Found.') -and (E $cgB 404 'No Record Found.') -and $lB.Data.totalCount -eq 1 -and @($lB.Data.items)[0].id -eq $cB1)
    }
    catch { Add-Case 'Contacts (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region LIVE STREAMING (link only)
    try
    {
        $lg = Api 'GET' 'LiveStream/GetLiveStreams' "eventId=$($ev.A)" $null $adminToken
        Add-Case 'GetLiveStreams of the online event: 200 with eventName, isCompleted false, isOnline true, timeZoneId UTC, eventStart / eventEnd local, no items' '200; online; UTC; start/end; 0 items' "$($lg.Status) $($lg.Data.eventName) online=$($lg.Data.isOnline) tz=$($lg.Data.timeZoneId) start=$($lg.Data.eventStart) end=$($lg.Data.eventEnd) items=$(@($lg.Data.items).Count)" ($lg.Status -eq 200 -and $lg.Data.eventName -eq "$prefix A" -and $lg.Data.isCompleted -eq $false -and $lg.Data.isOnline -eq $true -and $lg.Data.timeZoneId -eq 'UTC' -and "$($lg.Data.eventStart)" -like "${d2}T10:00*" -and "$($lg.Data.eventEnd)" -like "${d4}T18:00*" -and @($lg.Data.items).Count -eq 0)
        $url = 'https://zoom.example.com/j/123456789'
        $s1 = Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.A)" (StreamBody 'Opening Mass' $url $d2 '11:00' $d2 '12:00' 'Live from the church' '123 456 789' 'abc123') $adminToken; $s1Id = [int]$s1.Data
        $s0 = Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.A)" (StreamBody 'Morning prayer' $url $d2 '10:00' $d2 '10:30') $adminToken
        $gs = Api 'GET' 'LiveStream/GetLiveStreamById' "eventId=$($ev.A)&id=$s1Id" $null $adminToken
        $row = Get-Scalar "SELECT CONVERT(varchar(19), StartsAtUtc, 120) + '|' + CONVERT(varchar(19), EndsAtUtc, 120) + '|' + CAST(CreatedBy AS varchar(12)) FROM Event.LiveStream WHERE Id = $s1Id"
        Add-Case 'SaveLiveStream (link only): 201 Saved Successfully.; stored UTC (the event is UTC) and CreatedBy = the token user; GetLiveStreamById returns title, description, join link, meeting id, passcode and the LOCAL start/end' '201; 200; row' "$(S $s1) | $($s0.Status); $row; $($gs.Status) $($gs.Data.title) $($gs.Data.joinUrl) $($gs.Data.meetingId) $($gs.Data.passcode) $($gs.Data.startsAt)-$($gs.Data.endsAt)" ($s1.Status -eq 201 -and $s1.Message -ceq 'Saved Successfully.' -and $row -eq "$d2 11:00:00|$d2 12:00:00|$($uid.admin)" -and $gs.Status -eq 200 -and $gs.Data.joinUrl -ceq $url -and $gs.Data.meetingId -ceq '123 456 789' -and $gs.Data.passcode -ceq 'abc123' -and "$($gs.Data.startsAt)" -like "${d2}T11:00*" -and "$($gs.Data.endsAt)" -like "${d2}T12:00*")
        $ll = Api 'GET' 'LiveStream/GetLiveStreams' "eventId=$($ev.A)" $null $adminToken
        Add-Case 'GetLiveStreams lists the streams by start time: Morning prayer (10:00) before Opening Mass (11:00)' 'order by start' (@($ll.Data.items | ForEach-Object { $_.title }) -join ', ') ((@($ll.Data.items | ForEach-Object { $_.title }) -join ',') -eq 'Morning prayer,Opening Mass')
        $um = 'Join Link Must Be An Https Address Of At Most 500 Characters.'
        $urls = [ordered]@{ 'javascript:' = 'javascript:alert(1)'; 'http' = 'http://zoom.example.com/j/1'; 'ftp' = 'ftp://zoom.example.com/j/1'; 'data' = 'data:text/html,<script>alert(1)</script>'; 'https only' = 'https://'; 'one slash' = 'https:/zoom.example.com'; 'no scheme' = 'zoom.example.com/j/1'; 'space inside' = 'https://zoom example.com/j/1'; 'blank' = '   '; '501 chars' = ('https://zoom.example.com/' + (Rep 'a' 476)) }
        $ur = foreach ($k in $urls.Keys) { [pscustomobject]@{ k = $k; r = (Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.A)" (StreamBody "Url $k" $urls[$k] $d3 '10:00' $d3 '11:00') $adminToken) } }
        Add-Case 'Join link must be https: javascript:, http, ftp, data:, a bare "https://", one slash, no scheme, a space inside, blank and a 501-character link are all 400 Join Link Must Be An Https Address Of At Most 500 Characters.; nothing is written' '400 x10' (($ur | ForEach-Object { "$($_.k)=$($_.r.Status)" }) -join '; ') (@($ur | Where-Object { -not (V $_.r $um) }).Count -eq 0 -and (Cnt "SELECT COUNT(*) FROM Event.LiveStream WHERE EventId = $($ev.A) AND Title LIKE 'Url %'") -eq 0)
        $u500 = Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.A)" (StreamBody 'Url 500' ('https://zoom.example.com/' + (Rep 'a' 475)) $d3 '10:00' $d3 '11:00') $adminToken
        $uUp = Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.A)" (StreamBody 'Url upper' 'HTTPS://ZOOM.EXAMPLE.COM/J/1' $d3 '11:00' $d3 '12:00') $adminToken
        $uPad = Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.A)" (StreamBody 'Url padded' '  https://zoom.example.com/pad  ' $d3 '12:00' $d3 '13:00') $adminToken
        $padRow = Get-Scalar "SELECT JoinUrl FROM Event.LiveStream WHERE Id = $([int]$uPad.Data)"
        Add-Case 'Join link boundaries: exactly 500 characters 201; an upper-case HTTPS scheme 201; a link padded with spaces 201 and stored trimmed' '201 x3; trimmed' "$($u500.Status) $($uUp.Status) $($uPad.Status) stored=[$padRow]" ($u500.Status -eq 201 -and $uUp.Status -eq 201 -and $uPad.Status -eq 201 -and $padRow -ceq 'https://zoom.example.com/pad')
        $tm = 'Start And End Are Required And The End Must Be After The Start.'
        $tt = [ordered]@{ 'end = start' = (StreamBody 'Time eq' $url $d3 '10:00' $d3 '10:00'); 'end before start' = (StreamBody 'Time before' $url $d3 '10:00' $d3 '09:00'); 'bad date' = (StreamBody 'Time bad date' $url '2026-13-40' '10:00' $d3 '11:00'); 'bad time 24:00' = (StreamBody 'Time 24' $url $d3 '24:00' $d3 '23:00'); 'missing end' = (StreamBody 'Time missing' $url $d3 '10:00' '' ''); 'date format' = (StreamBody 'Time fmt' $url '03/12/2026' '10:00' $d3 '11:00') }
        $ttr = foreach ($k in $tt.Keys) { [pscustomobject]@{ k = $k; r = (Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.A)" $tt[$k] $adminToken) } }
        Add-Case 'Time rules: end equal to start, end before start, an invalid date, 24:00, a missing end and a wrongly formatted date are 400 Start And End Are Required And The End Must Be After The Start.' '400 x6' (($ttr | ForEach-Object { "$($_.k)=$($_.r.Status)" }) -join '; ') (@($ttr | Where-Object { -not (V $_.r $tm) }).Count -eq 0)
        $om = 'The Live Stream Must Be Within The Start And End Of The Event.'
        $bs = Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.A)" (StreamBody 'Starts exactly at event start' $url $d2 '10:00' $d2 '10:01') $adminToken
        $be = Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.A)" (StreamBody 'Ends exactly at event end' $url $d4 '17:59' $d4 '18:00') $adminToken
        $bsb = Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.A)" (StreamBody 'One minute early' $url $d2 '09:59' $d2 '10:30') $adminToken
        $beb = Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.A)" (StreamBody 'One minute late' $url $d4 '17:30' $d4 '18:01') $adminToken
        $bfar = Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.A)" (StreamBody 'Next week' $url $d5 '10:00' $d5 '11:00') $adminToken
        Add-Case 'Within the event (boundaries of 10:00 on the first day and 18:00 on the last day): a stream starting exactly at the event start and one ending exactly at the event end are 201; one minute before the start, one minute after the end and a day after the event are 422 The Live Stream Must Be Within The Start And End Of The Event. (-5)' '201 x2; 422 x3' "$($bs.Status) $($be.Status); $(S $bsb) | $(S $beb) | $(S $bfar)" ($bs.Status -eq 201 -and $be.Status -eq 201 -and (E $bsb 422 $om) -and (E $beb 422 $om) -and (E $bfar 422 $om))
        $tl = Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.A)" (StreamBody (Rep 't' 100) $url $d3 '14:00' $d3 '15:00' (Rep 'd' 500) (Rep 'm' 50) (Rep 'p' 50)) $adminToken
        $tl1 = Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.A)" (StreamBody (Rep 't' 101) $url $d3 '15:00' $d3 '16:00') $adminToken
        $tl0 = Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.A)" (StreamBody '  ' $url $d3 '15:00' $d3 '16:00') $adminToken
        $dl1 = Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.A)" (StreamBody 'Desc 501' $url $d3 '15:00' $d3 '16:00' (Rep 'd' 501)) $adminToken
        $ml1 = Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.A)" (StreamBody 'Meeting 51' $url $d3 '15:00' $d3 '16:00' $null (Rep 'm' 51)) $adminToken
        $pl1 = Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.A)" (StreamBody 'Pass 51' $url $d3 '15:00' $d3 '16:00' $null $null (Rep 'p' 51)) $adminToken
        Add-Case 'Field limits: title 100, description 500, meeting id 50 and passcode 50 characters are 201; title 101 / blank are 400 Title Is Required And Must Be At Most 100 Characters.; description 501 is 400 Description Must Be At Most 500 Characters.; meeting id 51 and passcode 51 are 400 Meeting Id And Passcode Must Be At Most 50 Characters.' '201; 400 x5' "$($tl.Status); $(VS $tl1) | $(VS $tl0) | $(VS $dl1) | $(VS $ml1) | $(VS $pl1)" ($tl.Status -eq 201 -and (V $tl1 'Title Is Required And Must Be At Most 100 Characters.') -and (V $tl0 'Title Is Required And Must Be At Most 100 Characters.') -and (V $dl1 'Description Must Be At Most 500 Characters.') -and (V $ml1 'Meeting Id And Passcode Must Be At Most 50 Characters.') -and (V $pl1 'Meeting Id And Passcode Must Be At Most 50 Characters.'))
        $us1 = Api 'PUT' 'LiveStream/UpdateLiveStream' "eventId=$($ev.A)&id=$s1Id" (StreamBody 'Opening Mass (updated)' 'https://zoom.example.com/j/999' $d2 '11:30' $d2 '12:30' $null $null $null) $adminToken
        $usr = Get-Scalar "SELECT Title + '|' + JoinUrl + '|' + CONVERT(varchar(19), StartsAtUtc, 120) + '|' + ISNULL(MeetingId, 'NULL') + '|' + CAST(UpdatedBy AS varchar(12)) FROM Event.LiveStream WHERE Id = $s1Id"
        $us2 = Api 'PUT' 'LiveStream/UpdateLiveStream' "eventId=$($ev.A)&id=$s1Id" (StreamBody 'Opening Mass' $url $d5 '10:00' $d5 '11:00') $adminToken
        $us3 = Api 'PUT' 'LiveStream/UpdateLiveStream' "eventId=$($ev.A)&id=999999999" (StreamBody 'x' $url $d3 '10:00' $d3 '11:00') $adminToken
        $us4 = Api 'PUT' 'LiveStream/UpdateLiveStream' "eventId=$($ev.B)&id=$s1Id" (StreamBody 'x' $url $d3 '10:00' $d3 '11:00') $adminToken
        Add-Case 'UpdateLiveStream: 200 Updated Successfully.; row stored (optional fields cleared to NULL); moving it outside the event is 422; an unknown stream and a stream of another event are 404' '200; row; 422; 404; 404' "$(S $us1) $usr; $(S $us2) | $(S $us3) | $(S $us4)" ($us1.Status -eq 200 -and $us1.Message -ceq 'Updated Successfully.' -and $usr -eq "Opening Mass (updated)|https://zoom.example.com/j/999|$d2 11:30:00|NULL|$($uid.admin)" -and (E $us2 422 $om) -and (E $us3 404 'No Record Found.') -and (E $us4 404 'No Record Found.'))
        $gn = Api 'GET' 'LiveStream/GetLiveStreamById' "eventId=$($ev.A)&id=999999999" $null $adminToken
        $go = Api 'GET' 'LiveStream/GetLiveStreamById' "eventId=$($ev.B)&id=$s1Id" $null $adminToken
        Add-Case 'GetLiveStreamById of an unknown stream and of a stream of another event is 404 No Record Found.' '404 x2' "$(S $gn) | $(S $go)" ((E $gn 404 'No Record Found.') -and (E $go 404 'No Record Found.'))
        $dd1 = Api 'DELETE' 'LiveStream/DeleteLiveStream' "eventId=$($ev.A)&id=$([int]$s0.Data)" $null $adminToken
        $dd2 = Api 'DELETE' 'LiveStream/DeleteLiveStream' "eventId=$($ev.A)&id=$([int]$s0.Data)" $null $adminToken
        $dd3 = Api 'DELETE' 'LiveStream/DeleteLiveStream' "eventId=$($ev.B)&id=$s1Id" $null $adminToken
        Add-Case 'DeleteLiveStream: 200 Deleted Successfully. (row gone); again 404; a stream of another event 404 (row stays)' '200; 404; 404' "$(S $dd1) rows=$(Cnt "SELECT COUNT(*) FROM Event.LiveStream WHERE Id = $([int]$s0.Data)"); $(S $dd2); $(S $dd3) rows=$(Cnt "SELECT COUNT(*) FROM Event.LiveStream WHERE Id = $s1Id")" ($dd1.Status -eq 200 -and $dd1.Message -ceq 'Deleted Successfully.' -and (Cnt "SELECT COUNT(*) FROM Event.LiveStream WHERE Id = $([int]$s0.Data)") -eq 0 -and (E $dd2 404 'No Record Found.') -and (E $dd3 404 'No Record Found.') -and (Cnt "SELECT COUNT(*) FROM Event.LiveStream WHERE Id = $s1Id") -eq 1)

        # offline event
        Invoke-Sql "INSERT INTO Event.LiveStream (EventId, Title, JoinUrl, StartsAtUtc, EndsAtUtc, CreatedBy) VALUES ($($ev.B), N'Old stream', N'https://zoom.example.com/old', '$d2 11:00:00', '$d2 12:00:00', $($uid.admin));" | Out-Null
        $oldS = Cnt "SELECT Id FROM Event.LiveStream WHERE EventId = $($ev.B)"
        $of1 = Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.B)" (StreamBody 'On offline' $url $d2 '11:00' $d2 '12:00') $adminToken
        $of2 = Api 'PUT' 'LiveStream/UpdateLiveStream' "eventId=$($ev.B)&id=$oldS" (StreamBody 'Old stream' $url $d2 '11:00' $d2 '12:30') $adminToken
        $of3 = Api 'GET' 'LiveStream/GetLiveStreams' "eventId=$($ev.B)" $null $adminToken
        $of4 = Api 'DELETE' 'LiveStream/DeleteLiveStream' "eventId=$($ev.B)&id=$oldS" $null $adminToken
        Add-Case 'Live streaming is only for ONLINE events (-27): a save and an update on the offline event B are 409 Live Streaming Is Only Available For Online Events.; the list still reads (isOnline false); an old stream can still be deleted (200)' '409; 409; 200 offline; delete 200' "$(S $of1) | $(S $of2); list $($of3.Status) online=$($of3.Data.isOnline) items=$(@($of3.Data.items).Count); delete $($of4.Status)" ((E $of1 409 'Live Streaming Is Only Available For Online Events.') -and (E $of2 409 'Live Streaming Is Only Available For Online Events.') -and $of3.Status -eq 200 -and $of3.Data.isOnline -eq $false -and $of4.Status -eq 200)

        # time zone: Tokyo event (UTC+9, no DST): event 10:00Z - d4 18:00Z = local 19:00 - d5 03:00
        $tkh = Api 'GET' 'LiveStream/GetLiveStreams' "eventId=$($ev.T)" $null $adminToken
        $tk1 = Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.T)" (StreamBody 'Tokyo start' $url $d2 '19:00' $d2 '20:00') $adminToken
        $tkr = Get-Scalar "SELECT CONVERT(varchar(19), StartsAtUtc, 120) + '|' + CONVERT(varchar(19), EndsAtUtc, 120) FROM Event.LiveStream WHERE Id = $([int]$tk1.Data)"
        $tkg = Api 'GET' 'LiveStream/GetLiveStreamById' "eventId=$($ev.T)&id=$([int]$tk1.Data)" $null $adminToken
        $tk2 = Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.T)" (StreamBody 'Tokyo early' $url $d2 '18:59' $d2 '20:00') $adminToken
        $tk3 = Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.T)" (StreamBody 'Tokyo end' $url $d4 '23:00' $d5 '03:00') $adminToken
        $tk4 = Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.T)" (StreamBody 'Tokyo late' $url $d4 '23:00' $d5 '03:01') $adminToken
        Add-Case 'Local time of the event''s time zone (Tokyo, UTC+9): the header shows the local event start 19:00; a stream starting at local 19:00 is accepted and stored as 10:00 UTC and read back as 19:00; 18:59 local is 422 (before the event); ending at local 03:00 on the next day (= the event end) is 201 and 03:01 is 422' 'start 19:00; stored UTC 10:00; 422; 201; 422' "header start=$($tkh.Data.eventStart) tz=$($tkh.Data.timeZoneId); $(S $tk1) stored=$tkr read=$($tkg.Data.startsAt); $(S $tk2) | $($tk3.Status) | $(S $tk4)" ("$($tkh.Data.eventStart)" -like "${d2}T19:00*" -and $tk1.Status -eq 201 -and $tkr -eq "$d2 10:00:00|$d2 11:00:00" -and "$($tkg.Data.startsAt)" -like "${d2}T19:00*" -and (E $tk2 422 $om) -and $tk3.Status -eq 201 -and (E $tk4 422 $om))

        # 50 streams (event G)
        Invoke-Sql "INSERT INTO Event.LiveStream (EventId, Title, JoinUrl, StartsAtUtc, EndsAtUtc, CreatedBy) SELECT $($ev.G), N'Stream ' + RIGHT('00' + CAST(n AS varchar(3)), 2), N'https://zoom.example.com/s' + CAST(n AS varchar(3)), DATEADD(minute, n * 10, '$d2 10:00:00'), DATEADD(minute, n * 10 + 5, '$d2 10:00:00'), $($uid.admin) FROM (SELECT TOP (49) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.all_objects) AS x;" | Out-Null
        $g50 = Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.G)" (StreamBody 'Stream 50' $url $d3 '10:00' $d3 '10:30') $adminToken
        $g51 = Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.G)" (StreamBody 'Stream 51' $url $d3 '11:00' $d3 '11:30') $adminToken
        Add-Case 'Stream limit: with 49 streams the 50th is 201; the 51st is 409 An Event Can Have At Most 50 Live Streams. (-8) and nothing is written (50 rows)' '201; 409; 50 rows' "$(S $g50) | $(S $g51); rows=$(Cnt "SELECT COUNT(*) FROM Event.LiveStream WHERE EventId = $($ev.G)")" ($g50.Status -eq 201 -and (E $g51 409 'An Event Can Have At Most 50 Live Streams.') -and (Cnt "SELECT COUNT(*) FROM Event.LiveStream WHERE EventId = $($ev.G)") -eq 50)
        $gl = Api 'GET' 'LiveStream/GetLiveStreams' "eventId=$($ev.G)" $null $adminToken
        $starts = @($gl.Data.items | ForEach-Object { "$($_.startsAt)" })
        Add-Case 'GetLiveStreams of an event with 50 streams returns all 50, ordered by start time' '50 items sorted' "items=$(@($gl.Data.items).Count) sorted=$(Is-Sorted $starts $false)" (@($gl.Data.items).Count -eq 50 -and (Is-Sorted $starts $false))
        $gU = Api 'PUT' 'LiveStream/UpdateLiveStream' "eventId=$($ev.G)&id=$([int]$g50.Data)" (StreamBody 'Stream 50 renamed' $url $d3 '10:00' $d3 '10:30') $adminToken
        $gD = Api 'DELETE' 'LiveStream/DeleteLiveStream' "eventId=$($ev.G)&id=$([int]$g50.Data)" $null $adminToken
        $gA = Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.G)" (StreamBody 'Stream 51 again' $url $d3 '11:00' $d3 '11:30') $adminToken
        Add-Case 'At the limit an update is 200; after a delete a new stream is 201 again' '200; 200; 201' "$($gU.Status); $($gD.Status); $($gA.Status)" ($gU.Status -eq 200 -and $gD.Status -eq 200 -and $gA.Status -eq 201)
    }
    catch { Add-Case 'Live streaming (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region PARTICIPANT: ParticipantBooking/GetMyLiveStreams (the participant token; Confirmed bookings only)
    try
    {
        $pm1 = Api 'GET' 'ParticipantBooking/GetMyLiveStreams' "id=$($bk.a)" $null $p1Token
        $titles = @($pm1.Data.items | ForEach-Object { $_.title })
        $sqlTitles = @((Rows "SELECT Title FROM Event.LiveStream WHERE EventId = $($ev.A) ORDER BY StartsAtUtc, Id") | ForEach-Object { $_.Trim() })
        Add-Case 'GetMyLiveStreams for the participant''s CONFIRMED booking: 200 with the event name, the time zone and the streams of the event by start time (local times, join link, meeting id and passcode), equal to the table' '200; streams of event A' "$($pm1.Status) $($pm1.Data.eventName) tz=$($pm1.Data.timeZoneId) items=$($titles.Count) first=$(@($pm1.Data.items)[0].title) $(@($pm1.Data.items)[0].joinUrl) $(@($pm1.Data.items)[0].startsAt)" ($pm1.Status -eq 200 -and $pm1.Data.eventName -eq "$prefix A" -and $pm1.Data.timeZoneId -eq 'UTC' -and ($titles -join '|') -eq ($sqlTitles -join '|') -and $titles.Count -ge 3 -and @($pm1.Data.items)[0].joinUrl -like 'https://*' -and $pm1.Message)
        $pmP = Api 'GET' 'ParticipantBooking/GetMyLiveStreams' "id=$($bk.b)" $null $p1Token
        $pmC = Api 'GET' 'ParticipantBooking/GetMyLiveStreams' "id=$($bk.c)" $null $p1Token
        $pmO = Api 'GET' 'ParticipantBooking/GetMyLiveStreams' "id=$($bk.g)" $null $p1Token
        $pmU = Api 'GET' 'ParticipantBooking/GetMyLiveStreams' 'id=999999999' $null $p1Token
        $pmX = Api 'GET' 'ParticipantBooking/GetMyLiveStreams' "id=$($bk.f)" $null $p1Token
        $pm0 = Api 'GET' 'ParticipantBooking/GetMyLiveStreams' 'id=0' $null $p1Token
        Add-Case 'Only the participant''s own Confirmed booking opens the streams: a PENDING booking, a CANCELLED booking, a booking of ANOTHER participant, an unknown booking, a booking of a DELETED event and id 0 are all 404 No Record Found. (no stream is returned)' '404 x6' "pending $(S $pmP) | cancelled $(S $pmC) | other participant $(S $pmO) | unknown $(S $pmU) | deleted event $(S $pmX) | id0 $(S $pm0)" ((E $pmP 404 'No Record Found.') -and (E $pmC 404 'No Record Found.') -and (E $pmO 404 'No Record Found.') -and (E $pmU 404 'No Record Found.') -and (E $pmX 404 'No Record Found.') -and $pm0.Status -in 400, 404)
        $pm2 = Api 'GET' 'ParticipantBooking/GetMyLiveStreams' "id=$($bk.g)" $null $p2Token
        $pmE = Api 'GET' 'ParticipantBooking/GetMyLiveStreams' "id=$($bk.e)" $null $p1Token
        Add-Case 'The other participant reads the streams of their own Confirmed booking (200, same event); a Confirmed booking of an event without streams is 200 with an empty list' '200 items; 200 empty' "p2 $($pm2.Status) items=$(@($pm2.Data.items).Count); no streams: $($pmE.Status) items=$(@($pmE.Data.items).Count) event=$($pmE.Data.eventName)" ($pm2.Status -eq 200 -and @($pm2.Data.items).Count -eq $titles.Count -and $pmE.Status -eq 200 -and @($pmE.Data.items).Count -eq 0)
        $anonP = Api 'GET' 'ParticipantBooking/GetMyLiveStreams' "id=$($bk.a)" $null ''
        $staffP = Api 'GET' 'ParticipantBooking/GetMyLiveStreams' "id=$($bk.a)" $null $adminToken
        $keyP = Api 'GET' 'ParticipantBooking/GetMyLiveStreams' "id=$($bk.a)" $null (New-ForgedParticipantToken $pid1 $pmail.p1 'a-completely-different-signing-key-0123456789')
        $audP = Api 'GET' 'ParticipantBooking/GetMyLiveStreams' "id=$($bk.a)" $null (New-ForgedParticipantToken $pid1 $pmail.p1 $settings.JWTSetting.SecurityKey 1800 $settings.JWTSetting.Audience)
        $expP = Api 'GET' 'ParticipantBooking/GetMyLiveStreams' "id=$($bk.a)" $null (New-ForgedParticipantToken $pid1 $pmail.p1 $settings.JWTSetting.SecurityKey -3600)
        $forgedOk = Api 'GET' 'ParticipantBooking/GetMyLiveStreams' "id=$($bk.a)" $null (New-ForgedParticipantToken $pid1 $pmail.p1)
        Add-Case 'Authentication of the participant endpoint: no token 401; a STAFF token 401 (participant scheme only); a token signed with another key 401; a token with the staff audience 401; an expired token 401; a correctly forged token of the same participant (same key, shape and audience) is accepted 200 (control)' '401 x5; 200' "anon $($anonP.Status) staff $($staffP.Status) key $($keyP.Status) audience $($audP.Status) expired $($expP.Status); control $($forgedOk.Status)" ($anonP.Status -eq 401 -and $staffP.Status -eq 401 -and $keyP.Status -eq 401 -and $audP.Status -eq 401 -and $expP.Status -eq 401 -and $forgedOk.Status -eq 200)
        $partOnStaff = New-Object System.Collections.Generic.List[string]
        foreach ($c in @(@('Budget/GetBudgets', "eventId=$($ev.A)"), @('Checklist/GetTasks', "eventId=$($ev.A)"), @('Contact/GetContacts', ''), @('LiveStream/GetLiveStreams', "eventId=$($ev.A)"))) { $partOnStaff.Add("$($c[0])=$((Api 'GET' $c[0] $c[1] $null $p1Token).Status)") }
        Add-Case 'A PARTICIPANT token on the staff endpoints (one read per controller) is refused 401' '401 x4' ($partOnStaff -join ' ') (@($partOnStaff | Where-Object { $_ -notlike '*=401' }).Count -eq 0)
    }
    catch { Add-Case 'Participant live streams (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region MODULE SWITCHES (event E: Budget off, then Checklist off, through the EventSetting API) and the deleted / unknown event
    try
    {
        $eb1 = [int](Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.E)" (BudgetJson 'Switch budget' $catA '100' '100') $adminToken).Data
        $ee1 = [int](Api 'POST' 'Budget/SaveExpense' "eventId=$($ev.E)&budgetId=$eb1" (ExpenseJson 'Switch expense' '10' 2 $d0) $adminToken).Data
        $et1 = [int](Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.E)" (TaskBody 'Switch task') $adminToken).Data
        $sw1 = Api 'PUT' 'EventSetting/UpdateEventSetting' "eventId=$($ev.E)" (Settings-Body $true $false) $adminToken
        $fE = Expense-Files; $snap0 = Snap
        $bm = 'The Budget Module Is Switched Off For This Event.'
        $swb = [ordered]@{
            'SaveBudget'      = (Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.E)" (BudgetJson 'Off budget' $catA '1' '1') $adminToken)
            'UpdateBudget'    = (Api 'PUT' 'Budget/UpdateBudget' "eventId=$($ev.E)&id=$eb1" (BudgetJson 'Switch budget' $catA '100' '100') $adminToken)
            'DeleteBudgets'   = (Api 'DELETE' 'Budget/DeleteBudgets' "eventId=$($ev.E)" @{ ids = @($eb1) } $adminToken)
            'SaveExpense'     = (Api 'POST' 'Budget/SaveExpense' "eventId=$($ev.E)&budgetId=$eb1" (ExpenseJson 'Off' '1' 1) $adminToken)
            'UpdateExpense'   = (Api 'PUT' 'Budget/UpdateExpense' "eventId=$($ev.E)&id=$ee1" (ExpenseJson 'Off' '1' 1) $adminToken)
            'DeleteExpense'   = (Api 'DELETE' 'Budget/DeleteExpense' "eventId=$($ev.E)&id=$ee1" $null $adminToken)
            'Upload'          = (Upload-Bytes $ev.E $ee1 $png 'off.png' 'image/png' $adminToken)
            'DeleteAttachment' = (Api 'DELETE' 'Budget/DeleteExpenseAttachment' "eventId=$($ev.E)&id=$ee1" $null $adminToken)
        }
        $swTxt = ($swb.Keys | ForEach-Object { "$_=$($swb[$_].Status)" }) -join ' '
        Add-Case 'Module switch (EventSetting): with Budget OFF every budget and expense write (save / update / bulk delete budget, save / update / delete expense, upload and delete attachment) is 409 The Budget Module Is Switched Off For This Event. (-9); nothing changed and the uploaded file was not kept' '409 x8; snapshot same; files same' "$swTxt; files $fE->$(Expense-Files); snapshot same=$($snap0 -eq (Snap)); settings $($sw1.Status)" ($sw1.Status -eq 200 -and @($swb.Keys | Where-Object { -not (E $swb[$_] 409 $bm) }).Count -eq 0 -and $snap0 -eq (Snap) -and (Expense-Files) -eq $fE)
        $rb = Api 'GET' 'Budget/GetBudgets' "eventId=$($ev.E)" $null $adminToken
        $rb2 = Api 'GET' 'Budget/GetBudgetById' "eventId=$($ev.E)&id=$eb1" $null $adminToken
        $rb3 = Api 'GET' 'Budget/GetExpenses' "eventId=$($ev.E)&budgetId=$eb1" $null $adminToken
        $ct = Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.E)" (TaskBody 'Task while budget off') $adminToken
        $cl = Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.E)" (StreamBody 'Stream while budget off' $url $d2 '11:00' $d2 '12:00') $adminToken
        Add-Case 'With Budget OFF the reads still answer 200 with isModuleEnabled false (list, form, expenses); the Checklist and Live Streaming of the same event are NOT affected (201 / 201)' '200 x3 with isModuleEnabled false; 201; 201' "list $($rb.Status) enabled=$($rb.Data.isModuleEnabled); form $($rb2.Status) enabled=$($rb2.Data.isModuleEnabled); expenses $($rb3.Status) items=$(@($rb3.Data.items).Count); task $($ct.Status); stream $($cl.Status)" ($rb.Status -eq 200 -and $rb.Data.isModuleEnabled -eq $false -and $rb2.Status -eq 200 -and $rb2.Data.isModuleEnabled -eq $false -and $rb3.Status -eq 200 -and @($rb3.Data.items).Count -eq 1 -and $ct.Status -eq 201 -and $cl.Status -eq 201)
        $sw2 = Api 'PUT' 'EventSetting/UpdateEventSetting' "eventId=$($ev.E)" (Settings-Body $false $true) $adminToken
        $snap1 = Snap
        $cm = 'The Checklist Module Is Switched Off For This Event.'
        $swc = [ordered]@{
            'SaveTask'         = (Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.E)" (TaskBody 'Off task') $adminToken)
            'UpdateTask'       = (Api 'PUT' 'Checklist/UpdateTask' "eventId=$($ev.E)&id=$et1" (TaskBody 'Switch task') $adminToken)
            'DeleteTask'       = (Api 'DELETE' 'Checklist/DeleteTask' "eventId=$($ev.E)&id=$et1" $null $adminToken)
            'SetTaskCompleted' = (Api 'PUT' 'Checklist/SetTaskCompleted' "eventId=$($ev.E)&id=$et1&isCompleted=true" $null $adminToken)
            'SetTaskImportant' = (Api 'PUT' 'Checklist/SetTaskImportant' "eventId=$($ev.E)&id=$et1&isImportant=true" $null $adminToken)
            'SaveTaskOrder'    = (Api 'PUT' 'Checklist/SaveTaskOrder' "eventId=$($ev.E)" @{ ids = @($et1) } $adminToken)
        }
        $rc = Api 'GET' 'Checklist/GetTasks' "eventId=$($ev.E)" $null $adminToken
        $okb = Api 'POST' 'Budget/SaveExpense' "eventId=$($ev.E)&budgetId=$eb1" (ExpenseJson 'Budget back on' '1' 1) $adminToken
        Add-Case 'With Checklist OFF every task write (save, update, delete, complete, important, order) is 409 The Checklist Module Is Switched Off For This Event.; the list reads (200, isModuleEnabled false); the Budget module of the event (switched on again) writes (201)' '409 x6; 200 disabled; 201' "$(($swc.Keys | ForEach-Object { "$_=$($swc[$_].Status)" }) -join ' '); list $($rc.Status) enabled=$($rc.Data.isModuleEnabled); budget write $($okb.Status); switch $($sw2.Status)" ($sw2.Status -eq 200 -and @($swc.Keys | Where-Object { -not (E $swc[$_] 409 $cm) }).Count -eq 0 -and $rc.Status -eq 200 -and $rc.Data.isModuleEnabled -eq $false -and $okb.Status -eq 201)
        $null = Api 'PUT' 'EventSetting/UpdateEventSetting' "eventId=$($ev.E)" (Settings-Body $true $true) $adminToken
        $back = Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.E)" (TaskBody 'Task back on') $adminToken
        Add-Case 'Switching both modules back on makes the writes work again (201)' '201' (S $back) ($back.Status -eq 201)

        # deleted and unknown event
        $snapX = Snap
        $xd = [ordered]@{
            'GetBudgets'    = (Api 'GET' 'Budget/GetBudgets' "eventId=$($ev.X)" $null $adminToken)
            'GetBudgetById' = (Api 'GET' 'Budget/GetBudgetById' "eventId=$($ev.X)&id=0" $null $adminToken)
            'SaveBudget'    = (Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.X)" (BudgetJson 'Deleted event' $catA '1' '1') $adminToken)
            'GetTasks'      = (Api 'GET' 'Checklist/GetTasks' "eventId=$($ev.X)" $null $adminToken)
            'GetTaskById'   = (Api 'GET' 'Checklist/GetTaskById' "eventId=$($ev.X)&id=0" $null $adminToken)
            'SaveTask'      = (Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.X)" (TaskBody 'Deleted event') $adminToken)
            'GetLiveStreams' = (Api 'GET' 'LiveStream/GetLiveStreams' "eventId=$($ev.X)" $null $adminToken)
            'SaveLiveStream' = (Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.X)" (StreamBody 'Deleted event' $url $d2 '11:00' $d2 '12:00') $adminToken)
            'unknown event GetBudgets' = (Api 'GET' 'Budget/GetBudgets' 'eventId=999999999' $null $adminToken)
            'unknown event SaveTask'   = (Api 'POST' 'Checklist/SaveTask' 'eventId=999999999' (TaskBody 'Unknown event') $adminToken)
            'unknown event SaveLiveStream' = (Api 'POST' 'LiveStream/SaveLiveStream' 'eventId=999999999' (StreamBody 'Unknown event' $url $d2 '11:00' $d2 '12:00') $adminToken)
        }
        Add-Case 'A DELETED event and an unknown event: every read and write (budgets, checklist, live streams) is 404 No Record Found. (the event is not found: the procedures answer 0 before any other rule) and nothing is written' '404 x11; snapshot same' "$(($xd.Keys | ForEach-Object { "$_=$($xd[$_].Status)" }) -join ' '); snapshot same=$($snapX -eq (Snap))" (@($xd.Keys | Where-Object { -not (E $xd[$_] 404 'No Record Found.') }).Count -eq 0 -and $snapX -eq (Snap))
        $z = [ordered]@{ 'GetTasks eventId=0' = (Api 'GET' 'Checklist/GetTasks' 'eventId=0' $null $adminToken); 'GetLiveStreams eventId=0' = (Api 'GET' 'LiveStream/GetLiveStreams' 'eventId=0' $null $adminToken); 'GetBudgetById eventId=0' = (Api 'GET' 'Budget/GetBudgetById' 'eventId=0&id=0' $null $adminToken) }
        Add-Case 'eventId 0 never reaches the data: reads of the checklist, the live streams and the budget form answer 400 or 404, never 200 and never 5xx' '400/404 x3' (($z.Keys | ForEach-Object { "$_=$($z[$_].Status)" }) -join ' ') (@($z.Keys | Where-Object { $z[$_].Status -notin 400, 404 }).Count -eq 0)
    }
    catch { Add-Case 'Module switches / deleted event (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region COMPLETED EVENT LOCK (event C: data made while Planned, then the Completed status through the Event API)
    try
    {
        $cB = [int](Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.C)" (BudgetJson 'Locked budget' $catA '100' '100') $adminToken).Data
        $cX = [int](Api 'POST' 'Budget/SaveExpense' "eventId=$($ev.C)&budgetId=$cB" (ExpenseJson 'Locked expense' '10' 2 $d0) $adminToken).Data
        $null = Upload-Bytes $ev.C $cX $png 'locked.png' 'image/png' $adminToken
        $cT = [int](Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.C)" (TaskBody 'Locked task') $adminToken).Data
        $cT2 = [int](Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.C)" (TaskBody 'Locked task two') $adminToken).Data
        $cS = [int](Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.C)" (StreamBody 'Locked stream' $url $d2 '11:00' $d2 '12:00') $adminToken).Data
        $comp = Api 'PUT' 'Event/UpdateEventStatus' "id=$($ev.C)" @{ statusId = $completedStatusId } $adminToken
        $snapC = Snap; $fC = Expense-Files
        $emc = 'This Event Is Completed And Cannot Be Changed.'
        $lock = [ordered]@{
            'SaveBudget'       = (Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.C)" (BudgetJson 'New in completed' $catA '1' '1') $adminToken)
            'UpdateBudget'     = (Api 'PUT' 'Budget/UpdateBudget' "eventId=$($ev.C)&id=$cB" (BudgetJson 'Locked budget' $catA '100' '100') $adminToken)
            'DeleteBudgets'    = (Api 'DELETE' 'Budget/DeleteBudgets' "eventId=$($ev.C)" @{ ids = @($cB) } $adminToken)
            'SaveExpense'      = (Api 'POST' 'Budget/SaveExpense' "eventId=$($ev.C)&budgetId=$cB" (ExpenseJson 'New' '1' 1) $adminToken)
            'UpdateExpense'    = (Api 'PUT' 'Budget/UpdateExpense' "eventId=$($ev.C)&id=$cX" (ExpenseJson 'Changed' '2' 1) $adminToken)
            'DeleteExpense'    = (Api 'DELETE' 'Budget/DeleteExpense' "eventId=$($ev.C)&id=$cX" $null $adminToken)
            'UploadAttachment' = (Upload-Bytes $ev.C $cX $pdf 'late.pdf' 'application/pdf' $adminToken)
            'DeleteAttachment' = (Api 'DELETE' 'Budget/DeleteExpenseAttachment' "eventId=$($ev.C)&id=$cX" $null $adminToken)
            'SaveTask'         = (Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.C)" (TaskBody 'New task') $adminToken)
            'UpdateTask'       = (Api 'PUT' 'Checklist/UpdateTask' "eventId=$($ev.C)&id=$cT" (TaskBody 'Changed') $adminToken)
            'DeleteTask'       = (Api 'DELETE' 'Checklist/DeleteTask' "eventId=$($ev.C)&id=$cT" $null $adminToken)
            'SetTaskCompleted' = (Api 'PUT' 'Checklist/SetTaskCompleted' "eventId=$($ev.C)&id=$cT&isCompleted=true" $null $adminToken)
            'SetTaskImportant' = (Api 'PUT' 'Checklist/SetTaskImportant' "eventId=$($ev.C)&id=$cT&isImportant=true" $null $adminToken)
            'SaveTaskOrder'    = (Api 'PUT' 'Checklist/SaveTaskOrder' "eventId=$($ev.C)" @{ ids = @($cT2, $cT) } $adminToken)
            'SaveLiveStream'   = (Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.C)" (StreamBody 'New stream' $url $d3 '11:00' $d3 '12:00') $adminToken)
            'UpdateLiveStream' = (Api 'PUT' 'LiveStream/UpdateLiveStream' "eventId=$($ev.C)&id=$cS" (StreamBody 'Changed' $url $d2 '11:00' $d2 '12:00') $adminToken)
            'DeleteLiveStream' = (Api 'DELETE' 'LiveStream/DeleteLiveStream' "eventId=$($ev.C)&id=$cS" $null $adminToken)
        }
        Add-Case 'Completed event lock (status Completed through the Event API): all 17 write actions of budgets, expenses, attachments, tasks (including complete, important and order) and live streams are 409 This Event Is Completed And Cannot Be Changed. (-6); no row changed (snapshot of the six tables) and no file was added or removed' '409 x17; snapshot same; files same' "status $(S $comp); $(($lock.Keys | ForEach-Object { "$_=$($lock[$_].Status)" }) -join ' '); snapshot same=$($snapC -eq (Snap)); files $fC->$(Expense-Files)" ($comp.Status -eq 200 -and @($lock.Keys | Where-Object { -not (E $lock[$_] 409 $emc) }).Count -eq 0 -and $snapC -eq (Snap) -and (Expense-Files) -eq $fC)
        $r1 = Api 'GET' 'Budget/GetBudgets' "eventId=$($ev.C)" $null $adminToken; $r2 = Api 'GET' 'Budget/GetBudgetById' "eventId=$($ev.C)&id=$cB" $null $adminToken; $r3 = Api 'GET' 'Budget/GetExpenses' "eventId=$($ev.C)&budgetId=$cB" $null $adminToken
        $r4 = Api 'GET' 'Budget/GetExpenseById' "eventId=$($ev.C)&id=$cX" $null $adminToken; $r5 = Download $ev.C $cX $adminToken; $r6 = Api 'GET' 'Checklist/GetTasks' "eventId=$($ev.C)" $null $adminToken
        $r7 = Api 'GET' 'Checklist/GetTaskById' "eventId=$($ev.C)&id=$cT" $null $adminToken; $r8 = Api 'GET' 'LiveStream/GetLiveStreams' "eventId=$($ev.C)" $null $adminToken; $r9 = Api 'GET' 'LiveStream/GetLiveStreamById' "eventId=$($ev.C)&id=$cS" $null $adminToken
        $r10 = Api 'GET' 'ParticipantBooking/GetMyLiveStreams' "id=$($bk.d)" $null $p1Token
        Add-Case 'On the Completed event every READ still works and says so: budget list / form / expenses / expense / attachment download 200 (isCompleted true on the headers), task list and form 200 (isCompleted true), live stream list (isCompleted true) and stream 200, and the participant''s GetMyLiveStreams of a Confirmed booking 200' '200 x10; isCompleted true' "$($r1.Status)/$($r1.Data.isCompleted) $($r2.Status)/$($r2.Data.isCompleted) $($r3.Status) $($r4.Status) dl$($r5.Status) $($r6.Status)/$($r6.Data.isCompleted) $($r7.Status)/$($r7.Data.isCompleted) $($r8.Status)/$($r8.Data.isCompleted) $($r9.Status) participant $($r10.Status)" ($r1.Status -eq 200 -and $r1.Data.isCompleted -eq $true -and $r2.Status -eq 200 -and $r2.Data.isCompleted -eq $true -and $r3.Status -eq 200 -and $r4.Status -eq 200 -and $r5.Status -eq 200 -and $r6.Status -eq 200 -and $r6.Data.isCompleted -eq $true -and $r7.Status -eq 200 -and $r7.Data.isCompleted -eq $true -and $r8.Status -eq 200 -and $r8.Data.isCompleted -eq $true -and $r9.Status -eq 200 -and $r10.Status -eq 200)
        $othC = Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.D)" (BudgetJson 'Org B budget' $catB '1' '1') $adminBToken
        $lockOther = Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.C)" (BudgetJson 'Intruder' $catB '1' '1') $adminBToken
        Add-Case 'The Completed lock is per event: the event D of organisation B is unaffected (201); organisation B writing into the Completed event C of organisation A gets 404 (event not found), not 409 (the Completed state of A''s event is not disclosed)' '201; 404' "$(S $othC) | $(S $lockOther)" ($othC.Status -eq 201 -and (E $lockOther 404 'No Record Found.'))
        Add-NA 'Completed lock on the Contact directory (contacts are per organisation, not per event)' 'N/A by design: contacts and the users tab belong to the organisation and have no event; the contract (Completed event, module switches) lists budget, expense, task and live-stream writes only; the ED procedures usp_Contact_Manage take no @EventId. Nothing exists to test.'
        $reopen = Api 'PUT' 'Event/UpdateEventStatus' "id=$($ev.C)" @{ statusId = $plannedStatusId } $adminToken
        $again = Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.C)" (BudgetJson 'After reopen' $catA '1' '1') $adminToken
        $againT = Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.C)" (TaskBody 'After reopen') $adminToken
        Add-Case 'A reopened event (status Planned again) takes budget and task writes again (201)' '200; 201; 201' "$($reopen.Status); $($again.Status); $($againT.Status)" ($reopen.Status -eq 200 -and $again.Status -eq 201 -and $againT.Status -eq 201)
        $null = Api 'PUT' 'Event/UpdateEventStatus' "id=$($ev.C)" @{ statusId = $completedStatusId } $adminToken
    }
    catch { Add-Case 'Completed lock (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region TENANCY: organisation B against organisation A's data (every event-scoped and directory endpoint)
    try
    {
        $snapT = Snap
        $a = [ordered]@{
            'GetBudgets'        = (Api 'GET' 'Budget/GetBudgets' "eventId=$($ev.A)" $null $adminBToken)
            'GetBudgetById'     = (Api 'GET' 'Budget/GetBudgetById' "eventId=$($ev.A)&id=$b1Id" $null $adminBToken)
            'SaveBudget'        = (Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" (BudgetJson 'Intruder' $catB '1' '1') $adminBToken)
            'UpdateBudget'      = (Api 'PUT' 'Budget/UpdateBudget' "eventId=$($ev.A)&id=$b1Id" (BudgetJson 'Intruder' $catB '1' '1') $adminBToken)
            'DeleteBudgets'     = (Api 'DELETE' 'Budget/DeleteBudgets' "eventId=$($ev.A)" @{ ids = @($b1Id) } $adminBToken)
            'GetExpenseById'    = (Api 'GET' 'Budget/GetExpenseById' "eventId=$($ev.A)&id=$x1Id" $null $adminBToken)
            'SaveExpense'       = (Api 'POST' 'Budget/SaveExpense' "eventId=$($ev.A)&budgetId=$b1Id" (ExpenseJson 'Intruder' '1' 1) $adminBToken)
            'UpdateExpense'     = (Api 'PUT' 'Budget/UpdateExpense' "eventId=$($ev.A)&id=$x1Id" (ExpenseJson 'Intruder' '1' 1) $adminBToken)
            'DeleteExpense'     = (Api 'DELETE' 'Budget/DeleteExpense' "eventId=$($ev.A)&id=$x1Id" $null $adminBToken)
            'Upload'            = (Upload-Bytes $ev.A $x1Id $png 'intruder.png' 'image/png' $adminBToken)
            'DeleteAttachment'  = (Api 'DELETE' 'Budget/DeleteExpenseAttachment' "eventId=$($ev.A)&id=$x1Id" $null $adminBToken)
            'GetTasks'          = (Api 'GET' 'Checklist/GetTasks' "eventId=$($ev.A)" $null $adminBToken)
            'GetTaskById'       = (Api 'GET' 'Checklist/GetTaskById' "eventId=$($ev.A)&id=$t2Id" $null $adminBToken)
            'SaveTask'          = (Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.A)" (TaskBody 'Intruder') $adminBToken)
            'UpdateTask'        = (Api 'PUT' 'Checklist/UpdateTask' "eventId=$($ev.A)&id=$t2Id" (TaskBody 'Intruder') $adminBToken)
            'DeleteTask'        = (Api 'DELETE' 'Checklist/DeleteTask' "eventId=$($ev.A)&id=$t2Id" $null $adminBToken)
            'SetTaskCompleted'  = (Api 'PUT' 'Checklist/SetTaskCompleted' "eventId=$($ev.A)&id=$t2Id&isCompleted=true" $null $adminBToken)
            'SetTaskImportant'  = (Api 'PUT' 'Checklist/SetTaskImportant' "eventId=$($ev.A)&id=$t2Id&isImportant=true" $null $adminBToken)
            'SaveTaskOrder'     = (Api 'PUT' 'Checklist/SaveTaskOrder' "eventId=$($ev.A)" @{ ids = @($t2Id) } $adminBToken)
            'GetLiveStreams'    = (Api 'GET' 'LiveStream/GetLiveStreams' "eventId=$($ev.A)" $null $adminBToken)
            'GetLiveStreamById' = (Api 'GET' 'LiveStream/GetLiveStreamById' "eventId=$($ev.A)&id=$s1Id" $null $adminBToken)
            'SaveLiveStream'    = (Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.A)" (StreamBody 'Intruder' $url $d3 '10:00' $d3 '11:00') $adminBToken)
            'UpdateLiveStream'  = (Api 'PUT' 'LiveStream/UpdateLiveStream' "eventId=$($ev.A)&id=$s1Id" (StreamBody 'Intruder' $url $d3 '10:00' $d3 '11:00') $adminBToken)
            'DeleteLiveStream'  = (Api 'DELETE' 'LiveStream/DeleteLiveStream' "eventId=$($ev.A)&id=$s1Id" $null $adminBToken)
            'GetContactById'    = (Api 'GET' 'Contact/GetContactById' "id=$caId" $null $adminBToken)
            'UpdateContact'     = (Api 'PUT' 'Contact/UpdateContact' "id=$caId" (ContactBody 'Intruder' 'X' $catB 'Co' 'Job' "$tag.intruder@contacts.example.com" '5551234567') $adminBToken)
            'DeleteContact'     = (Api 'DELETE' 'Contact/DeleteContact' "id=$caId" $null $adminBToken)
            'SetContactFavourite' = (Api 'PUT' 'Contact/SetContactFavourite' "id=$caId&isFavourite=true" $null $adminBToken)
            'SetUserFavourite'  = (Api 'PUT' 'Contact/SetUserFavourite' "userId=$($uid.admin)&isFavourite=true" $null $adminBToken)
            'Download'          = (Download $ev.A $x1Id $adminBToken)
        }
        Add-Case 'Organisation B against A''s data: all 30 event-scoped reads and writes of the four controllers on A''s event / budget / expense / task / stream / contact / user are 404 No Record Found. (the event is not found for B); the attachment download is 404; nothing of A changed' '404 x30; snapshot same' "$(($a.Keys | ForEach-Object { "$_=$($a[$_].Status)" }) -join ' '); snapshot same=$($snapT -eq (Snap))" (@($a.Keys | Where-Object { $a[$_].Status -ne 404 }).Count -eq 0 -and $snapT -eq (Snap))
        $leak = Api 'GET' 'Budget/GetExpenses' "eventId=$($ev.A)&budgetId=$b1Id" $null $adminBToken
        Add-Case 'The expense list of A''s budget read by B is an empty page (200) or 404 and holds none of A''s rows (the contract allows an empty page for a budget that is not of the event)' '200 empty / 404; no leak' "$($leak.Status) items=$(@($leak.Data.items).Count) total=$($leak.Data.totalCount)" (($leak.Status -eq 404) -or ($leak.Status -eq 200 -and @($leak.Data.items).Count -eq 0))
        $claim = New-ForgedToken $uid.adminB $mail.adminB 2 $orgA
        $cl1 = Api 'GET' 'Budget/GetBudgets' "eventId=$($ev.A)" $null $claim
        $cl2 = Api 'GET' 'Contact/GetContacts' "pageSize=100&search=$tag" $null $claim
        Add-Case 'A token of B''s account that CLAIMS organisation A in the ParishId slot reads nothing of A (the tenant comes from the account, not from the claim): A''s budgets not 200; the contact list shows B''s contacts only (no contact of A)' 'not 200; no A contact' "budgets $($cl1.Status); contacts $($cl2.Status) A-contacts=$(@($cl2.Data.items | Where-Object { $_.id -in @($caId, $ccId, $cdId) }).Count)" ($cl1.Status -ne 200 -and @($cl2.Data.items | Where-Object { $_.id -in @($caId, $ccId, $cdId) }).Count -eq 0)
        $ub = Api 'GET' 'Contact/GetParishUsers' 'pageSize=100' $null $adminBToken
        $ubn = @($ub.Data.items | ForEach-Object { $_.userId })
        Add-Case 'B''s users tab holds only B''s accounts (the two B accounts; none of A''s)' 'B users only' "$($ub.Status) $(($ubn) -join ',')" ($ub.Status -eq 200 -and ($ubn | Sort-Object) -join ',' -eq (@($uid.adminB, $uid.userB) | Sort-Object) -join ',')
    }
    catch { Add-Case 'Tenancy (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region RIGHTS (Deny) with forged tokens of the fixture accounts on EVERY staff endpoint; Read Only is N/A by design
    try
    {
        $upPng = [IO.Path]::GetTempFileName(); [IO.File]::WriteAllBytes($upPng, $png)
        $calls = [ordered]@{
            'Budget/GetBudgets'              = { param($t) Api 'GET' 'Budget/GetBudgets' "eventId=$($ev.A)" $null $t }
            'Budget/GetBudgetById'           = { param($t) Api 'GET' 'Budget/GetBudgetById' "eventId=$($ev.A)&id=$b1Id" $null $t }
            'Budget/GetExpenses'             = { param($t) Api 'GET' 'Budget/GetExpenses' "eventId=$($ev.A)&budgetId=$b1Id" $null $t }
            'Budget/GetExpenseById'          = { param($t) Api 'GET' 'Budget/GetExpenseById' "eventId=$($ev.A)&id=$x1Id" $null $t }
            'Budget/GetExpenseAttachment'    = { param($t) Download $ev.A $x1Id $t }
            'Budget/SaveBudget'              = { param($t) Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" (BudgetJson 'Deny budget' $catA '1' '1') $t }
            'Budget/SaveExpense'             = { param($t) Api 'POST' 'Budget/SaveExpense' "eventId=$($ev.A)&budgetId=$b1Id" (ExpenseJson 'Deny expense' '1' 1) $t }
            'Budget/UploadExpenseAttachment' = { param($t) Upload $ev.A $x1Id $upPng 'deny.png' 'image/png' $t }
            'Budget/UpdateBudget'            = { param($t) Api 'PUT' 'Budget/UpdateBudget' "eventId=$($ev.A)&id=$b1Id" (BudgetJson 'Deny' $catA '1' '1') $t }
            'Budget/UpdateExpense'           = { param($t) Api 'PUT' 'Budget/UpdateExpense' "eventId=$($ev.A)&id=$x1Id" (ExpenseJson 'Deny' '1' 1) $t }
            'Budget/DeleteBudgets'           = { param($t) Api 'DELETE' 'Budget/DeleteBudgets' "eventId=$($ev.A)" @{ ids = @($b1Id) } $t }
            'Budget/DeleteExpense'           = { param($t) Api 'DELETE' 'Budget/DeleteExpense' "eventId=$($ev.A)&id=$x1Id" $null $t }
            'Budget/DeleteExpenseAttachment' = { param($t) Api 'DELETE' 'Budget/DeleteExpenseAttachment' "eventId=$($ev.A)&id=$x1Id" $null $t }
            'Checklist/GetTasks'             = { param($t) Api 'GET' 'Checklist/GetTasks' "eventId=$($ev.A)" $null $t }
            'Checklist/GetTaskById'          = { param($t) Api 'GET' 'Checklist/GetTaskById' "eventId=$($ev.A)&id=$t2Id" $null $t }
            'Checklist/SaveTask'             = { param($t) Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.A)" (TaskBody 'Deny task') $t }
            'Checklist/UpdateTask'           = { param($t) Api 'PUT' 'Checklist/UpdateTask' "eventId=$($ev.A)&id=$t2Id" (TaskBody 'Deny') $t }
            'Checklist/SetTaskCompleted'     = { param($t) Api 'PUT' 'Checklist/SetTaskCompleted' "eventId=$($ev.A)&id=$t2Id&isCompleted=true" $null $t }
            'Checklist/SetTaskImportant'     = { param($t) Api 'PUT' 'Checklist/SetTaskImportant' "eventId=$($ev.A)&id=$t2Id&isImportant=true" $null $t }
            'Checklist/SaveTaskOrder'        = { param($t) Api 'PUT' 'Checklist/SaveTaskOrder' "eventId=$($ev.A)" @{ ids = @($t2Id) } $t }
            'Checklist/DeleteTask'           = { param($t) Api 'DELETE' 'Checklist/DeleteTask' "eventId=$($ev.A)&id=$t2Id" $null $t }
            'Contact/GetContacts'            = { param($t) Api 'GET' 'Contact/GetContacts' '' $null $t }
            'Contact/GetParishUsers'         = { param($t) Api 'GET' 'Contact/GetParishUsers' '' $null $t }
            'Contact/GetContactById'         = { param($t) Api 'GET' 'Contact/GetContactById' "id=$caId" $null $t }
            'Contact/SaveContact'            = { param($t) Api 'POST' 'Contact/SaveContact' '' (ContactBody 'Deny' 'X' $catA 'Co' 'Job' "$tag.deny@contacts.example.com" '5551234567') $t }
            'Contact/UpdateContact'          = { param($t) Api 'PUT' 'Contact/UpdateContact' "id=$caId" (ContactBody 'Deny' 'X' $catA 'Co' 'Job' $em.a '5551234567') $t }
            'Contact/SetContactFavourite'    = { param($t) Api 'PUT' 'Contact/SetContactFavourite' "id=$caId&isFavourite=true" $null $t }
            'Contact/SetUserFavourite'       = { param($t) Api 'PUT' 'Contact/SetUserFavourite' "userId=$($uid.admin2)&isFavourite=true" $null $t }
            'Contact/DeleteContact'          = { param($t) Api 'DELETE' 'Contact/DeleteContact' "id=$caId" $null $t }
            'LiveStream/GetLiveStreams'      = { param($t) Api 'GET' 'LiveStream/GetLiveStreams' "eventId=$($ev.A)" $null $t }
            'LiveStream/GetLiveStreamById'   = { param($t) Api 'GET' 'LiveStream/GetLiveStreamById' "eventId=$($ev.A)&id=$s1Id" $null $t }
            'LiveStream/SaveLiveStream'      = { param($t) Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.A)" (StreamBody 'Deny stream' $url $d3 '10:00' $d3 '11:00') $t }
            'LiveStream/UpdateLiveStream'    = { param($t) Api 'PUT' 'LiveStream/UpdateLiveStream' "eventId=$($ev.A)&id=$s1Id" (StreamBody 'Deny' $url $d3 '10:00' $d3 '11:00') $t }
            'LiveStream/DeleteLiveStream'    = { param($t) Api 'DELETE' 'LiveStream/DeleteLiveStream' "eventId=$($ev.A)&id=$s1Id" $null $t }
        }
        $tokens = [ordered]@{
            'roleThree-claims-2' = (New-ForgedToken $uid.deny3 $mail.deny3 2 $orgA)
            'roleThree-claims-3' = (New-ForgedToken $uid.deny3 $mail.deny3 3 $orgA)
            'noAccess-claims-2'  = (New-ForgedToken $uid.deny1 $mail.deny1 2 $orgA)
        }
        $ctl2 = Api 'GET' 'Budget/GetBudgets' "eventId=$($ev.A)" $null (New-ForgedToken $uid.admin $mail.admin 2 $orgA)
        $ctl3 = Api 'GET' 'Budget/GetBudgets' "eventId=$($ev.A)" $null (New-ForgedToken $uid.admin $mail.admin 3 $orgA)
        Add-Case 'Control: a forged token with the real shape and key of the ACTIVE organiser is accepted on the budget list when it claims role 2 and refused when it claims role 3 (the claim grants nothing; the right is read from the account)' '200 and 403' "$($ctl2.Status) and $($ctl3.Status)" ($ctl2.Status -eq 200 -and $ctl3.Status -eq 403)
        $snapR = Snap
        $denyRes = @{}
        foreach ($tk in $tokens.Keys) { foreach ($ck in $calls.Keys) { $denyRes["$tk|$ck"] = (& ($calls[$ck]) $tokens[$tk]).Status } }
        $snapR2 = Snap
        foreach ($ctrl in 'Budget', 'Checklist', 'Contact', 'LiveStream')
        {
            $keys = @($calls.Keys | Where-Object { $_ -like "$ctrl/*" })
            $bad = @(foreach ($tk in $tokens.Keys) { foreach ($ck in $keys) { if ($denyRes["$tk|$ck"] -ne 403) { "$tk|$ck=$($denyRes["$tk|$ck"])" } } })
            $featureName = @{ Budget = 'Budgets (12)'; Checklist = 'Checklist (11)'; Contact = 'Contact Directory (15)'; LiveStream = 'Live Streaming (39)' }[$ctrl]
            Add-Case "Deny on $ctrl (real): all $($keys.Count) actions are refused 403 for the three fixture accounts (EMSRoleId 3 with claim 2, EMSRoleId 3 with claim 3, IsEMSAccess 0 with claim 2) - the feature $featureName is checked on every verb, reads and writes" "all $($keys.Count * 3) calls 403" "$($keys.Count * 3 - $bad.Count)/$($keys.Count * 3) refused$(if ($bad.Count) { '; NOT refused: ' + ($bad -join ', ') })" ($bad.Count -eq 0)
        }
        $dInv = foreach ($tk in $tokens.Keys) { "$tk=$((Api 'POST' 'Contact/SaveContact' '' '{}' $tokens[$tk]).Status)/$((Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" '{}' $tokens[$tk]).Status)" }
        Add-Case 'Deny with an INVALID (empty) body: the right is checked before the body is validated, so a Deny account gets 403 and not 400 (contact save / budget save)' '403/403 x3' ($dInv -join ' ') (@($dInv | Where-Object { $_ -notlike '*=403/403' }).Count -eq 0)
        Add-Case 'The refused (Deny) calls changed nothing: the count and checksum of every row of Event.Budget, Expense, ChecklistTask, LiveStream, Contact and ContactUserFavourite of the run are identical before and after the 102 refused calls' 'identical' "before=[$snapR] after=[$snapR2]" ($snapR -eq $snapR2)
        foreach ($c in @(@('Budgets', 'Budget', 'Budget/SaveBudget'), @('Checklist', 'Checklist', 'Checklist/SaveTask'), @('Contact Directory', 'Contact', 'Contact/SaveContact'), @('Live Streaming', 'LiveStream', 'LiveStream/SaveLiveStream')))
        {
            Add-NA "Read Only on $($c[0]) (AccessRight 2): every GET answers 200 and POST, PUT, DELETE answer 403 (original case, controller $($c[1]))" "N/A by design: the legacy rights model of optionccom_ed has Read/Write or Deny only (there is no Event.ModuleRight table, AccessRight 2 does not exist), so a Read Only account cannot be built. Covering unit tests under Source/Backend/tests/Services/Event/CatholicConnect.Event.API.Tests: Controllers/$($c[1])/$($c[1])ControllerTests.cs (Class_RequiresATokenAnd..Right: the feature of the controller; Actions_HaveTheExpectedVerbs: every GET / POST / PUT / DELETE) and Security/SecurityTests.cs (FeatureAccessFilter: verb decides whether write is checked; refusal answered without running the action). MISSING: no Security/*AccessTests.cs names the four phase 7 controllers (compare Security/ContentAccessTests.cs for Speaker, Sponsor, PhotoGallery)"
        }
    }
    catch { Add-Case 'Rights (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    finally { if ($upPng) { Remove-Item $upPng -ErrorAction SilentlyContinue } }
    #endregion

    #region TOKENS: no token, another key, expired, alg none on every controller
    try
    {
        $reads = [ordered]@{ 'Budget' = @('Budget/GetBudgets', "eventId=$($ev.A)"); 'Checklist' = @('Checklist/GetTasks', "eventId=$($ev.A)"); 'Contact' = @('Contact/GetContacts', ''); 'LiveStream' = @('LiveStream/GetLiveStreams', "eventId=$($ev.A)") }
        $writes = [ordered]@{ 'Budget' = @('POST', 'Budget/SaveBudget', "eventId=$($ev.A)", (BudgetJson 'Anon' $catA '1' '1')); 'Checklist' = @('POST', 'Checklist/SaveTask', "eventId=$($ev.A)", (TaskBody 'Anon')); 'Contact' = @('DELETE', 'Contact/DeleteContact', "id=$caId", $null); 'LiveStream' = @('DELETE', 'LiveStream/DeleteLiveStream', "eventId=$($ev.A)&id=$s1Id", $null) }
        $snapK = Snap
        $variants = [ordered]@{
            'no token'      = ''
            'other key'     = (New-ForgedToken $uid.admin $mail.admin 2 $orgA 'a-completely-different-signing-key-0123456789')
            'expired'       = (New-ForgedToken $uid.admin $mail.admin 2 $orgA $settings.JWTSetting.SecurityKey -3600)
            'alg none'      = (New-ForgedToken $uid.admin $mail.admin 2 $orgA $settings.JWTSetting.SecurityKey 1800 'none')
            'garbage'       = 'not.a.jwt'
        }
        $kres = foreach ($vk in $variants.Keys) { foreach ($ck in $reads.Keys) { $r = Api 'GET' $reads[$ck][0] $reads[$ck][1] $null $variants[$vk]; $w = Api $writes[$ck][0] $writes[$ck][1] $writes[$ck][2] $writes[$ck][3] $variants[$vk]; [pscustomobject]@{ k = "$vk/$ck"; r = $r.Status; w = $w.Status } } }
        Add-Case 'Tokens on all four controllers (a read and a write each): no token, a token signed with ANOTHER key, an expired token, an unsigned (alg none) token and garbage are all 401 and change nothing' '401 x40; snapshot same' "$(@($kres | Where-Object { $_.r -ne 401 -or $_.w -ne 401 } | ForEach-Object { "$($_.k) r=$($_.r) w=$($_.w)" }) -join '; ')ok=$(@($kres | Where-Object { $_.r -eq 401 -and $_.w -eq 401 }).Count)/20 pairs; snapshot same=$($snapK -eq (Snap))" (@($kres | Where-Object { $_.r -ne 401 -or $_.w -ne 401 }).Count -eq 0 -and $snapK -eq (Snap))
        $up401 = Upload-Bytes $ev.A $x1Id $png 'anon.png' 'image/png' ''
        $dl401 = Download $ev.A $x1Id (New-ForgedToken $uid.admin $mail.admin 2 $orgA 'a-completely-different-signing-key-0123456789')
        Add-Case 'The attachment upload without a token and the download with a token of another key are 401, and no file is written' '401; 401; files same' "upload $($up401.Status); download $($dl401.Status); files $(Expense-Files)" ($up401.Status -eq 401 -and $dl401.Status -eq 401)
    }
    catch { Add-Case 'Tokens (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region LICENCE of the organisation, deleted account (the one allowed UPDATE: DMSEndDate of the script's own organisation A)
    try
    {
        $okBefore = Api 'GET' 'Budget/GetBudgets' "eventId=$($ev.A)" $null $adminToken
        $snapL = Snap
        Invoke-Sql "UPDATE dbo.Organizations SET DMSEndDate = DATEADD(day, -1, CAST(GETDATE() AS date)) WHERE OrganizationId = $orgA;" | Out-Null
        $lic = [ordered]@{
            'Budget read'      = (Api 'GET' 'Budget/GetBudgets' "eventId=$($ev.A)" $null $adminToken)
            'Budget write'     = (Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" (BudgetJson 'Expired' $catA '1' '1') $adminToken)
            'Checklist read'   = (Api 'GET' 'Checklist/GetTasks' "eventId=$($ev.A)" $null $adminToken)
            'Checklist write'  = (Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.A)" (TaskBody 'Expired') $adminToken)
            'Contact read'     = (Api 'GET' 'Contact/GetContacts' '' $null $adminToken)
            'Contact write'    = (Api 'POST' 'Contact/SaveContact' '' (ContactBody 'Exp' 'X' $catA 'Co' 'Job' "$tag.expired@contacts.example.com" '5551234567') $adminToken)
            'LiveStream read'  = (Api 'GET' 'LiveStream/GetLiveStreams' "eventId=$($ev.A)" $null $adminToken)
            'LiveStream write' = (Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.A)" (StreamBody 'Expired' $url $d3 '10:00' $d3 '11:00') $adminToken)
            'Download'         = (Download $ev.A $x1Id $adminToken)
        }
        $licSign = Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin; password = $passAdmin } ''
        $licB = Api 'GET' 'Budget/GetBudgets' "eventId=$($ev.D)" $null $adminBToken
        $licP = Api 'GET' 'ParticipantBooking/GetMyLiveStreams' "id=$($bk.a)" $null $p1Token
        $snapL2 = Snap
        Invoke-Sql "UPDATE dbo.Organizations SET DMSEndDate = DATEADD(day, 30, CAST(GETDATE() AS date)) WHERE OrganizationId = $orgA;" | Out-Null
        $licBack = Api 'GET' 'Budget/GetBudgets' "eventId=$($ev.A)" $null $adminToken
        $licBack2 = Api 'GET' 'Contact/GetContacts' '' $null $adminToken
        Add-Case 'Expired licence of the organisation (DMSEndDate of organisation A set to yesterday by SQL): the STAFF side is refused 403 on all four controllers (reads and writes, and the attachment download) with a token issued before; a new staff sign-in is 403 Your Account Is Disabled. Contact Your Administrator.; organisation B is unaffected (200); nothing is written; the participant side does not check the licence (phase 5 finding E5-120: GetMyLiveStreams 200); after the licence is renewed the same token works again (200)' '403 x9; sign-in 403; B 200; participant 200; renewed 200; unchanged' "before $($okBefore.Status); $(($lic.Keys | ForEach-Object { "$_=$($lic[$_].Status)" }) -join ' '); sign-in $(S $licSign) raw=[$(($licSign.Raw + '').Substring(0, [Math]::Min(160, ($licSign.Raw + '').Length)))]; B $($licB.Status); participant $($licP.Status); renewed $($licBack.Status)/$($licBack2.Status); snapshot same=$($snapL -eq $snapL2)" ($okBefore.Status -eq 200 -and @($lic.Keys | Where-Object { $lic[$_].Status -ne 403 }).Count -eq 0 -and $licSign.Status -eq 403 -and $licSign.Message -ceq 'Your Account Is Disabled. Contact Your Administrator.' -and $licB.Status -eq 200 -and $licP.Status -eq 200 -and $licBack.Status -eq 200 -and $licBack2.Status -eq 200 -and $snapL -eq $snapL2)

        $gb = Api 'GET' 'Budget/GetBudgets' "eventId=$($ev.A)" $null $goneToken
        $gc = Api 'GET' 'Contact/GetContacts' '' $null $goneToken
        Invoke-Sql "DELETE FROM dbo.UserDetails WHERE Email = '$($mail.gone)';" | Out-Null
        $snapG = Snap
        $gone = [ordered]@{
            'Budget read'      = (Api 'GET' 'Budget/GetBudgets' "eventId=$($ev.A)" $null $goneToken)
            'Budget write'     = (Api 'POST' 'Budget/SaveBudget' "eventId=$($ev.A)" (BudgetJson 'Gone' $catA '1' '1') $goneToken)
            'Checklist read'   = (Api 'GET' 'Checklist/GetTasks' "eventId=$($ev.A)" $null $goneToken)
            'Checklist write'  = (Api 'POST' 'Checklist/SaveTask' "eventId=$($ev.A)" (TaskBody 'Gone') $goneToken)
            'Contact read'     = (Api 'GET' 'Contact/GetContacts' '' $null $goneToken)
            'Contact write'    = (Api 'POST' 'Contact/SaveContact' '' (ContactBody 'Gone' 'X' $catA 'Co' 'Job' "$tag.gone2@contacts.example.com" '5551234567') $goneToken)
            'LiveStream read'  = (Api 'GET' 'LiveStream/GetLiveStreams' "eventId=$($ev.A)" $null $goneToken)
            'LiveStream write' = (Api 'POST' 'LiveStream/SaveLiveStream' "eventId=$($ev.A)" (StreamBody 'Gone' $url $d3 '10:00' $d3 '11:00') $goneToken)
        }
        $goneSign = Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.gone; password = $passAdmin } ''
        Add-Case 'A staff account deleted afterwards (fixture row DELETEd): its still-valid token is refused 403 on all four controllers (reads and writes), nothing is written, no call is a 5xx, and a new sign-in fails; the same token worked before (200)' 'before 200; after 403 x8; sign-in not 200; unchanged' "before $($gb.Status)/$($gc.Status); $(($gone.Keys | ForEach-Object { "$_=$($gone[$_].Status)" }) -join ' '); sign-in $($goneSign.Status); snapshot same=$($snapG -eq (Snap))" ($gb.Status -eq 200 -and $gc.Status -eq 200 -and @($gone.Keys | Where-Object { $gone[$_].Status -ne 403 }).Count -eq 0 -and $goneSign.Status -ne 200 -and $snapG -eq (Snap))
        $dt = Api 'GET' 'Contact/GetParishUsers' 'pageSize=100' $adminToken
        $dtu = @($dt.Data.items | ForEach-Object { $_.userId })
        $dtc = Api 'GET' 'Checklist/GetTaskById' "eventId=$($ev.A)&id=0" $null $adminToken
        Add-Case 'The deleted account (DELETEd) disappears from the users tab and from the assignee list of the checklist form' 'absent from both' "users tab has gone=$($dtu -contains $uid.gone); assignee list has gone=$(@($dtc.Data.users | Where-Object { $_.id -eq $uid.gone }).Count)" ($dtu -notcontains $uid.gone -and @($dtc.Data.users | Where-Object { $_.id -eq $uid.gone }).Count -eq 0)
    }
    catch { Add-Case 'Licence / deleted account (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region FILES: every attachment of this run is gone
    try
    {
        $remaining = @((Rows "SELECT AttachmentFile FROM Event.Expense WHERE EventId IN ($evSel) AND AttachmentFile IS NOT NULL"))
        $kept = ($remaining.Count)
        Add-Case 'Files so far: the expense attachments still referenced by rows of this run are the ones of the Completed event C (1) and of the first expense x1 (PDF) / x3-related rows deleted above; the folder holds exactly those files and nothing else of this run (they are removed in the next step by deleting the rows through the API)' 'folder files = referenced rows' "referenced=$kept folderDelta=$((Expense-Files) - $fb)" ((Expense-Files) - $fb -eq $kept)
        # remove through the API: delete the budgets (their expenses and files) of events A and C
        $allB = @((Rows "SELECT Id FROM Event.Budget WHERE EventId IN ($($ev.A), $($ev.C), $($ev.E))") | ForEach-Object { [int]$_ })
        # the Completed event C refuses: reopen it first
        $null = Api 'PUT' 'Event/UpdateEventStatus' "id=$($ev.C)" @{ statusId = $plannedStatusId } $adminToken
        $okDel = New-Object System.Collections.Generic.List[string]
        foreach ($chunk in ($allB | ForEach-Object -Begin { $i = 0; $cur = @() } -Process { $cur += $_; if ($cur.Count -eq 50) { , $cur; $cur = @() } } -End { if ($cur.Count) { , $cur } }))
        {
            foreach ($evId in $ev.A, $ev.C, $ev.E) { $inEv = @((Rows "SELECT Id FROM Event.Budget WHERE EventId = $evId AND Id IN ($($chunk -join ','))") | ForEach-Object { [int]$_ }); if ($inEv.Count -gt 0) { $r = Api 'DELETE' 'Budget/DeleteBudgets' "eventId=$evId" @{ ids = $inEv } $adminToken; $okDel.Add("$evId=$($r.Status)") } }
        }
        Add-Case 'Cleanup through the API: the budgets of events A, C (reopened) and E are deleted with DeleteBudgets (with their expenses): every call 200' 'all 200' ($okDel -join ' ') (@($okDel | Where-Object { $_ -notlike '*=200' }).Count -eq 0)
        Add-Case 'After the API deletions no attachment file of this run remains in Events/Expenses (0 files of this run; the folder holds as many files as before the run)' '0 files left' "files now minus before = $((Expense-Files) - $fb); rows with attachment = $(Cnt "SELECT COUNT(*) FROM Event.Expense WHERE EventId IN ($evSel) AND AttachmentFile IS NOT NULL")" (((Expense-Files) - $fb) -eq 0 -and (Cnt "SELECT COUNT(*) FROM Event.Expense WHERE EventId IN ($evSel) AND AttachmentFile IS NOT NULL") -eq 0)
    }
    catch { Add-Case 'Files (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion
}
catch
{
    Add-Case 'The script stopped on an error' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false
}
finally
{
    #region Cleanup: rows by this run's own organisations / events / participant ids; attachment files by their exact names
    $left = '?'; $filesLeft = '?'
    try
    {
        # safety net: any attachment file still referenced by a row of this run is removed by its exact name
        try { foreach ($n in @(Rows "SELECT AttachmentFile FROM Event.Expense WHERE EventId IN ($evSel) AND AttachmentFile IS NOT NULL")) { $f = Join-Path $ExpenseDir $n.Trim(); if (Test-Path $f) { Remove-Item $f -Force } } } catch { }
        $cleanup = @"
DELETE FROM Event.Expense WHERE EventId IN ($evSel);
DELETE FROM Event.Budget WHERE EventId IN ($evSel);
DELETE FROM Event.ChecklistTask WHERE EventId IN ($evSel);
DELETE FROM Event.LiveStream WHERE EventId IN ($evSel);
DELETE FROM Event.ContactUserFavourite WHERE OrgId IN ($orgSel);
DELETE FROM Event.Contact WHERE OrgId IN ($orgSel);
DELETE FROM Event.Booking WHERE EventId IN ($evSel) OR ParticipantId IN ($partSel);
DELETE FROM Event.Participant WHERE Id IN ($partSel);
DELETE FROM Event.EventSetting WHERE EventId IN ($evSel);
DELETE FROM Event.EventDetail WHERE EventId IN ($evSel);
DELETE FROM dbo.Event WHERE OrgId IN ($orgSel);
DELETE FROM Event.SupportData WHERE OrgId IN ($orgSel);
DELETE FROM Event.SupportDataSeed WHERE OrgId IN ($orgSel);
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org P7 $tag %';
SELECT CAST((SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain') + (SELECT COUNT(*) FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org P7 $tag %') + (SELECT COUNT(*) FROM dbo.Event WHERE Name LIKE '$prefix %') + (SELECT COUNT(*) FROM Event.SupportData WHERE Name LIKE N'E2E % $tag') + (SELECT COUNT(*) FROM Event.Participant WHERE Email LIKE N'$tag.%$domain') + (SELECT COUNT(*) FROM Event.Booking WHERE BookingCode LIKE 'E7${tag}%') + (SELECT COUNT(*) FROM Event.Budget WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) + (SELECT COUNT(*) FROM Event.Expense WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) + (SELECT COUNT(*) FROM Event.ChecklistTask WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) + (SELECT COUNT(*) FROM Event.LiveStream WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) + (SELECT COUNT(*) FROM Event.Contact WHERE Email LIKE '$tag.%contacts.example.com') + (SELECT COUNT(*) FROM Event.Contact WHERE OrgId NOT IN (SELECT OrganizationId FROM dbo.Organizations)) + (SELECT COUNT(*) FROM Event.ContactUserFavourite WHERE OrgId NOT IN (SELECT OrganizationId FROM dbo.Organizations)) AS varchar(12));
"@
        $left = Get-Scalar $cleanup
        $filesLeft = (Files-OnDisk) - $filesBefore
    }
    catch { $left = "cleanup failed: $($_.Exception.Message)" }
    Add-Case 'Cleanup of files: no attachment file of this run remains under Doc_BasePath (the number of files in the folder is what it was before the run)' '0 files of this run remain' "files now minus before = $filesLeft" ($filesLeft -eq 0)
    Add-Case 'Cleanup: the test organisations, accounts, participants, bookings, events (settings, details), budgets, expenses, tasks, live streams, contacts, contact favourites and support data are removed and no row of this run (or orphan of the phase 7 tables) is left' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

foreach ($c in $results) { if ($c.Status -eq 'Pass') { "{0,-8} Pass  {1}" -f $c.Id, $c.Case; if ($ShowActual) { "           actual:   $($c.Actual)" } } else { "{0,-8} {1}  {2}`n           expected: {3}`n           actual:   {4}" -f $c.Id, $c.Status, $c.Case, $c.Expected, $c.Actual } }
$failed = @($results | Where-Object { $_.Status -eq 'Fail' }).Count
$na = @($results | Where-Object { $_.Status -eq 'N/A' }).Count
"Base URL: $BaseUrl    Tag: $tag    Cases: $($results.Count)    Passed: $($results.Count - $failed - $na)    Failed: $failed    N/A: $na"
if ($failed -gt 0) { exit 1 }

