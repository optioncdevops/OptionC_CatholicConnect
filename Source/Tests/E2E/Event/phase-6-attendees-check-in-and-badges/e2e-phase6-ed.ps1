# End-to-end checks of Event phase 6 (Attendees, Check-In and Badges: the attendee list and form, staff add / update / delete, the Excel import and its template, check-in by code and
# by row, undo, badge people, badge templates with background images, printable badge documents and the preview; 19 endpoints of AttendeeController, CheckInController and
# BadgeController) against the Event API running on the legacy database optionccom_ed (script 112_Event_Attendees_LegacyED.sql over 104 to 111). There is no scratch-database
# e2e script for phase 6: the cases are written from PHASE.md (P6-1 to P6-12), API-CONTRACT.md, the header and procedures of script 112 (the ED text of 096 and 097), the
# controllers, services and validators of the Event API.
# Usage (the Event API must be running; direct: https://localhost:5085, through the gateway: http://localhost:5080/event):
#   powershell -File e2e-phase6-ed.ps1 [-BaseUrl https://localhost:5085] [-ShowActual]   (-ShowActual prints the actual value of passing cases too)
# Database access: ConnectionStrings:ConnString from the environment or the Event API user-secrets (SQL login, Get-EventConnectionString.ps1; no longer in appsettings.Development.json); the password travels only in the SQLCMDPASSWORD environment
# variable of this process. Nothing secret is printed or written (no connection string, password, JWT key or token). DDL is never run: only SELECT, INSERT, DELETE of
# fixture rows and one UPDATE (the licence end date DMSEndDate of the script's own fixture organisation A; dbo.Organizations has no trigger). dbo.UserDetails is only
# INSERTed into and DELETEd from (its SSO triggers never fire on that). The Completed status goes through the Event API (Event/UpdateEventStatus).
# Fixtures: two fictional organisations "E2E Org P6 <tag> A/B", fictional staff accounts <tag>.*@e2e.catholicconnect.local, nine events ("E2EP6<tag> A" ...) inserted by SQL as
# script 107 defines dbo.Event, tickets (one limited to 3), a registration form of three questions on two events, two participants with bookings, 23 sortable attendees, two
# speakers; attendees added through the API. Badge background images are written through the API under Doc_BasePath\Events\Badges and removed through the API (or by their
# exact name in the finally block); everything is removed by this run's own ids / tag.
# Transport: curl.exe (Windows PowerShell 5.1 stops connecting to the https dev server after the first 403). The Excel files are built here with System.IO.Compression.
# Rights on optionccom_ed: Read/Write (an active organiser, EMSRoleId 2) or Deny only. Read Only (AccessRight 2) does not exist there: those rows are 'N/A by design'.
param([string]$BaseUrl = 'https://localhost:5085', [switch]$ShowActual)

$ErrorActionPreference = 'Stop'
$runStart = Get-Date
Add-Type -AssemblyName System.IO.Compression
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$settings = Get-Content (Join-Path $repo 'Source\Backend\src\Services\Event\CatholicConnect.Event.API\appsettings.Development.json') -Raw | ConvertFrom-Json
. (Join-Path $PSScriptRoot '..\Get-EventConnectionString.ps1')
$DocBasePath = $settings.ApplicationFilePath.Doc_BasePath
$BadgeDir = Join-Path $DocBasePath 'Events\Badges'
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
$script:caseNo = 0
function Add-Case([string]$case, [string]$expected, [string]$actual, [bool]$pass)
{
    $script:caseNo++
    $results.Add([pscustomobject]@{ Id = ('E6-{0:00}' -f $script:caseNo); Status = $(if ($pass) { 'Pass' } else { 'Fail' }); Case = $case; Expected = $expected; Actual = $actual })
}
function Add-NA([string]$case, [string]$reason)
{
    $script:caseNo++
    $results.Add([pscustomobject]@{ Id = ('E6-{0:00}' -f $script:caseNo); Status = 'N/A'; Case = $case; Expected = '-'; Actual = $reason })
}

# Several calls started at the same moment (a start barrier 4 seconds ahead): each call is @{ Method; Path; Query; Body; Token }; returns the statuses and messages
function Invoke-Parallel($calls)
{
    $startTicks = [DateTime]::UtcNow.AddSeconds(4).Ticks
    $jobs = @(); $files = @()
    foreach ($c in $calls)
    {
        $in = [IO.Path]::GetTempFileName(); $files += $in
        [IO.File]::WriteAllText($in, ($(if ($null -eq $c.Body) { '' } else { $c.Body | ConvertTo-Json -Compress -Depth 10 })), (New-Object Text.UTF8Encoding($false)))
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

# An .xlsx workbook built here: rows is a list of rows, each a list of strings ($null = empty cell); one sheet "Attendees", shared strings
function New-Xlsx($rows)
{
    $strings = New-Object System.Collections.Generic.List[string]
    $sheet = New-Object System.Text.StringBuilder
    [void]$sheet.Append('<?xml version="1.0" encoding="UTF-8" standalone="yes"?><worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><sheetData>')
    $r = 0
    foreach ($rowItem in $rows)
    {
        $row = $rowItem; if ($row -is [array] -and @($row).Count -eq 1 -and $row[0] -is [array]) { $row = $row[0] }
        $r++
        [void]$sheet.Append("<row r=""$r"">")
        for ($c = 0; $c -lt @($row).Count; $c++)
        {
            $v = @($row)[$c]
            if ($null -eq $v) { continue }
            $idx = $strings.IndexOf([string]$v); if ($idx -lt 0) { $strings.Add([string]$v); $idx = $strings.Count - 1 }
            $col = [string][char](65 + $c)
            [void]$sheet.Append("<c r=""$col$r"" t=""s""><v>$idx</v></c>")
        }
        [void]$sheet.Append('</row>')
    }
    [void]$sheet.Append('</sheetData></worksheet>')
    $sst = New-Object System.Text.StringBuilder
    [void]$sst.Append('<?xml version="1.0" encoding="UTF-8" standalone="yes"?><sst xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" count="' + $strings.Count + '" uniqueCount="' + $strings.Count + '">')
    foreach ($s in $strings) { [void]$sst.Append('<si><t xml:space="preserve">' + [Security.SecurityElement]::Escape($s) + '</t></si>') }
    [void]$sst.Append('</sst>')
    $entries = [ordered]@{
        '[Content_Types].xml'        = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/><Override PartName="/xl/sharedStrings.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sharedStrings+xml"/></Types>'
        '_rels/.rels'                = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>'
        'xl/workbook.xml'            = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="Attendees" sheetId="1" r:id="rId1"/></sheets></workbook>'
        'xl/_rels/workbook.xml.rels' = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/><Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/sharedStrings" Target="sharedStrings.xml"/></Relationships>'
        'xl/worksheets/sheet1.xml'   = $sheet.ToString()
        'xl/sharedStrings.xml'       = $sst.ToString()
    }
    $ms = New-Object IO.MemoryStream
    $zip = New-Object IO.Compression.ZipArchive($ms, [IO.Compression.ZipArchiveMode]::Create, $true)
    foreach ($name in $entries.Keys)
    {
        $entry = $zip.CreateEntry($name); $w = New-Object IO.StreamWriter($entry.Open(), (New-Object Text.UTF8Encoding($false))); $w.Write($entries[$name]); $w.Dispose()
    }
    $zip.Dispose()
    return , $ms.ToArray()
}
# every text of an .xlsx (shared strings, inline strings and string cell values), in file order
function Read-XlsxTexts([byte[]]$bytes)
{
    $ms = New-Object IO.MemoryStream(, $bytes)
    $zip = New-Object IO.Compression.ZipArchive($ms, [IO.Compression.ZipArchiveMode]::Read)
    $texts = New-Object System.Collections.Generic.List[string]
    foreach ($entry in @($zip.Entries | Where-Object { $_.FullName -like 'xl/*.xml' -and $_.FullName -notlike '*workbook*' -and $_.FullName -notlike '*styles*' } | Sort-Object { if ($_.FullName -like '*sharedStrings*') { 0 } else { 1 } }, FullName))
    {
        $reader = New-Object IO.StreamReader($entry.Open()); $xml = $reader.ReadToEnd(); $reader.Dispose()
        foreach ($m in [regex]::Matches($xml, '<(?:\w+:)?[tv](?:\s[^>]*)?>([^<]*)</(?:\w+:)?[tv]>')) { $texts.Add([Net.WebUtility]::HtmlDecode($m.Groups[1].Value)) }
    }
    $zip.Dispose()
    return , @($texts)
}
function BadgeCount([string]$html) { return ([regex]::Matches($html, 'class="badge"')).Count }
function Esc([string]$s) { return [uri]::EscapeDataString($s) }
function Money($x) { return [Math]::Round([decimal]$x, 2) }
function Files-OnDisk { if (Test-Path $DocBasePath) { return @(Get-ChildItem $DocBasePath -Recurse -File).Count } else { return 0 } }
function Badge-Files { if (Test-Path $BadgeDir) { return @(Get-ChildItem $BadgeDir -File).Count } else { return 0 } }
function Ans([int]$q, [string]$a) { return @{ questionId = $q; answer = $a } }
function AttBody([int]$ticket, [string]$first, [string]$last, $email = $null, $answers = @()) { return @{ ticketId = $ticket; firstName = $first; lastName = $last; email = $email; answers = [object[]]$answers } }
function UpdBody([string]$first, [string]$last, $email = $null, $answers = @()) { return @{ firstName = $first; lastName = $last; email = $email; answers = [object[]]$answers } }
function Ids($page) { return @($page.Data.items | ForEach-Object { [int]$_.id }) }
function Tpl([int]$event, [string]$title, [string]$body, [string]$color, $size, $align, $image = $null, [string]$imageName = 'bg.png')
{
    $p = @(@{ Part = 'title'; Value = $title }, @{ Part = 'bodyText'; Value = $body }, @{ Part = 'textColor'; Value = $color }, @{ Part = 'fontSize'; Value = "$size" }, @{ Part = 'alignment'; Value = "$align" })
    if ($null -ne $image) { $p += @{ Part = 'image'; Name = $imageName; Bytes = $image } }
    return , $p
}
function SaveTpl([int]$event, $multipart, [string]$token) { return Invoke-Api 'POST' 'Badge' 'SaveBadgeTemplate' "eventId=$event" $null $token $multipart }
function Page([string]$path, [int]$event, [string]$extra, [string]$token) { return Api 'GET' $path "eventId=$event$(if ($extra) { '&' + $extra })" $null $token }
#endregion

$tag = "$(Get-Random -Minimum 100000 -Maximum 999999)"
$prefix = "E2EP6$tag"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passDeny = New-Password; $passP = New-Password
$mail = @{ admin = "$tag.admin$domain"; adminB = "$tag.adminb$domain"; deny3 = "$tag.denythree$domain"; deny1 = "$tag.denyone$domain"; gone = "$tag.gone$domain" }
$pmail = @{ p1 = "$tag.p1$domain"; p2 = "$tag.p2$domain" }
$orgSel = "SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org P6 $tag %'"
$evSel = "SELECT Id FROM dbo.Event WHERE OrgId IN ($orgSel)"
$partSel = "SELECT Id FROM Event.Participant WHERE Email LIKE N'$tag.%$domain'"
$utcNow = (Get-Date).ToUniversalTime()
$d2 = $utcNow.AddDays(2).ToString('yyyy-MM-dd'); $d4 = $utcNow.AddDays(4).ToString('yyyy-MM-dd')
$filesBefore = Files-OnDisk; $badgeFilesBefore = Badge-Files
$orgA = 0; $orgB = 0
$png = [Convert]::FromBase64String('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==')
$jpg = [byte[]](0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01, 0xFF, 0xD9)
function Sized-Png([int]$n) { $b = New-Object byte[] $n; [Array]::Copy($png, $b, [Math]::Min($png.Length, $n)); return , $b }

try
{
    #region Pre-flight (read only): every phase 6 object exists on optionccom_ed and is the ED version
    $missing = @(Invoke-Sql "SELECT n FROM (VALUES (N'Event.Attendee'), (N'Event.AttendeeAnswer'), (N'Event.Booking'), (N'Event.BookingItem'), (N'Event.Ticket'), (N'Event.RegistrationQuestion'), (N'Event.BadgeTemplate'), (N'Event.Speaker'), (N'Event.Participant'), (N'Event.usp_Attendee_Manage'), (N'Event.usp_Badge_Manage'), (N'dbo.Roles'), (N'dbo.UserDetails'), (N'dbo.Event'), (N'dbo.usp_Password_Encrypt')) AS v(n) WHERE OBJECT_ID(n) IS NULL" | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    if ($missing.Count -gt 0) { throw "STOP: objects missing on $Database (script 112 not applied): $($missing -join ', ')" }
    $edVersion = Get-Scalar "SELECT CASE WHEN COL_LENGTH(N'Event.Attendee', N'CheckedInAt') IS NOT NULL AND COL_LENGTH(N'Event.Booking', N'Source') IS NOT NULL AND OBJECT_DEFINITION(OBJECT_ID(N'Event.usp_Attendee_Manage')) LIKE N'%OrgId%' AND OBJECT_DEFINITION(OBJECT_ID(N'Event.usp_Badge_Manage')) LIKE N'%OrgId%' AND (SELECT COUNT(*) FROM Event.BadgeTemplate WHERE IsSystem = 1 AND EventId IS NULL) = 2 AND (SELECT compatibility_level FROM sys.databases WHERE database_id = DB_ID()) >= 130 THEN 1 ELSE 0 END"
    if ($edVersion -ne '1') { throw 'STOP: the phase 6 procedures are not the optionccom_ed version (script 112), the two system badge templates are missing or the compatibility level is below 130.' }
    $apiUp = @((Invoke-Api 'GET' 'Attendee' 'GetAttendees' '' $null '').Status, (Invoke-Api 'GET' 'CheckIn' 'GetCheckIns' '' $null '').Status, (Invoke-Api 'GET' 'Badge' 'GetBadgeTemplates' '' $null '').Status)
    if (@($apiUp | Where-Object { $_ -ne 401 }).Count -gt 0) { throw "STOP: the API at $BaseUrl does not answer 401 to an anonymous call of the phase 6 controllers (got $($apiUp -join ', '))" }
    $sysIds = @(Rows "SELECT Id FROM Event.BadgeTemplate WHERE IsSystem = 1 AND EventId IS NULL ORDER BY Id" | ForEach-Object { [int]$_ })
    #endregion

    #region Setup: two organisations, accounts, lookup rows, nine events, tickets, a registration form, participants with bookings, 23 sortable attendees, speakers (SQL, as scripts 107, 110, 111 and 112 define the tables)
    $setup = @"
DECLARE @pm varbinary(512), @pd varbinary(512), @pp varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pm OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passDeny', @PasswordEncrypted = @pd OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passP', @PasswordEncrypted = @pp OUTPUT;
INSERT INTO dbo.Organizations (OrganizationName, IsEMSAccess, IsDMSAccess, DMSStartDate, DMSEndDate) VALUES ('E2E Org P6 $tag A', 1, 0, DATEADD(day, -1, CAST(GETDATE() AS date)), DATEADD(day, 30, CAST(GETDATE() AS date)));
DECLARE @A int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Organizations (OrganizationName, IsEMSAccess, IsDMSAccess, DMSStartDate, DMSEndDate) VALUES ('E2E Org P6 $tag B', 1, 0, DATEADD(day, -1, CAST(GETDATE() AS date)), DATEADD(day, 30, CAST(GETDATE() AS date)));
DECLARE @B int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, CreatedDate, CreatedBy, IsEMSAccess, EMSRoleId, IsDeleted) VALUES
 (@A, 0, 'E2E', 'Manager',       '$($mail.admin)',  @pm, GETDATE(), 0, 1, 2, 0),
 (@B, 0, 'E2E', 'ManagerB',      '$($mail.adminB)', @pm, GETDATE(), 0, 1, 2, 0),
 (@A, 0, 'E2E', 'DenyRoleThree', '$($mail.deny3)',  @pd, GETDATE(), 0, 1, 3, 0),
 (@A, 0, 'E2E', 'DenyNoAccess',  '$($mail.deny1)',  @pd, GETDATE(), 0, 0, 1, 0),
 (@A, 0, 'E2E', 'Gone',          '$($mail.gone)',   @pm, GETDATE(), 0, 1, 2, 0);
INSERT INTO Event.SupportData (OrgId, NodeId, Name, CreatedAt, SystemKey) VALUES
 (@A, 1, N'E2E Location $tag', SYSUTCDATETIME(), NULL), (@A, 2, N'E2E Category $tag', SYSUTCDATETIME(), NULL), (@A, 4, N'E2E Planned $tag', SYSUTCDATETIME(), NULL), (@A, 4, N'E2E Completed $tag', SYSUTCDATETIME(), 1),
 (@B, 1, N'E2E Location $tag', SYSUTCDATETIME(), NULL), (@B, 2, N'E2E Category $tag', SYSUTCDATETIME(), NULL), (@B, 4, N'E2E Planned $tag', SYSUTCDATETIME(), NULL), (@B, 4, N'E2E Completed $tag', SYSUTCDATETIME(), 1);
INSERT INTO Event.SupportData (OrgId, NodeId, Name, CreatedAt, SystemKey) SELECT @A, 8, N'E2E TT ' + RIGHT('00' + CAST(n AS varchar(3)), 2) + N' $tag', SYSUTCDATETIME(), NULL FROM (SELECT TOP (12) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.all_objects) AS x;
INSERT INTO Event.SupportData (OrgId, NodeId, Name, CreatedAt, SystemKey) SELECT @B, 8, N'E2E TT ' + RIGHT('00' + CAST(n AS varchar(3)), 2) + N' $tag', SYSUTCDATETIME(), NULL FROM (SELECT TOP (3) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.all_objects) AS x;
DECLARE @MA int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.admin)'), @MB int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.adminB)');
DECLARE @LA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 1), @CA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 2), @PA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 4 AND SystemKey IS NULL);
DECLARE @LB int = (SELECT Id FROM Event.SupportData WHERE OrgId = @B AND NodeId = 1), @CB int = (SELECT Id FROM Event.SupportData WHERE OrgId = @B AND NodeId = 2), @PB int = (SELECT Id FROM Event.SupportData WHERE OrgId = @B AND NodeId = 4 AND SystemKey IS NULL);
DECLARE @S datetime2(0) = CONVERT(datetime2(0), '$d2 10:00:00', 120), @E datetime2(0) = CONVERT(datetime2(0), '$d4 18:00:00', 120);
INSERT INTO dbo.Event (OrgId, Name, Description, ModeOfEvent, StartsAtUtc, EndsAtUtc, TimeZoneId, LocationId, CategoryId, EventTypeId, StatusId, CoordinatorUserId, CreatedBy, IsDeleted) VALUES
 (@A, '$prefix A', 'An e2e event.', 1, @S, @E, 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@A, '$prefix B', 'An e2e event.', 1, @S, @E, 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@A, '$prefix C', 'An e2e event.', 1, DATEADD(hour, -2, CAST(SYSUTCDATETIME() AS datetime2(0))), @E, 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@B, '$prefix D', 'An e2e event.', 1, @S, @E, 'UTC', @LB, @CB, NULL, @PB, @MB, @MB, 0),
 (@A, '$prefix E', 'An e2e event.', 1, @S, @E, 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@A, '$prefix F', 'An e2e event.', 1, @S, @E, 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@A, '$prefix G', 'An e2e event.', 1, @S, @E, 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@A, '$prefix H', 'An e2e event.', 1, @S, @E, 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@A, '$prefix X', 'An e2e event.', 1, @S, @E, 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 1);
INSERT INTO Event.EventDetail (EventId, NumberOfParticipants, Tags, IsVolunteerRequired, MaxVolunteers, Greeting1, Greeting2, OrganizerLogoFileName, CreatedBy)
SELECT Id, CASE WHEN Name = '$prefix F' THEN 3 WHEN Name = '$prefix H' THEN 99999 WHEN Name IN ('$prefix G', '$prefix E') THEN 2000 ELSE 500 END, N'e2e,p6', 0, 0, N'Welcome E2E', N'Thanks E2E', NULL, CoordinatorUserId FROM dbo.Event WHERE OrgId IN (@A, @B);
INSERT INTO Event.EventSetting (EventId) SELECT Id FROM dbo.Event WHERE OrgId IN (@A, @B);
INSERT INTO Event.Participant (Email, PasswordEncrypted, FirstName, LastName, Phone, AddressLine1, City, ZipCode, IsEmailVerified, IsActive) VALUES
 (N'$($pmail.p1)', @pp, N'Paul',  N'PartOne', N'5551234567', N'1 Test Street', N'Testville', N'12345', 1, 1),
 (N'$($pmail.p2)', @pp, N'Peter', N'PartTwo', N'5551234567', N'1 Test Street', N'Testville', N'12345', 1, 1);
SELECT CAST(@A AS varchar(12)) + '|' + CAST(@B AS varchar(12));
"@
    $ids = (Invoke-Sql $setup | Select-Object -Last 1).Split('|')
    $orgA = [int]$ids[0]; $orgB = [int]$ids[1]
    $uid = @{}; foreach ($k in $mail.Keys) { $uid[$k] = Cnt "SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail[$k])'" }
    $ev = @{}; foreach ($k in 'A', 'B', 'C', 'D', 'E', 'F', 'G', 'H', 'X') { $ev[$k] = Cnt "SELECT Id FROM dbo.Event WHERE Name = '$prefix $k'" }
    $pid1 = Cnt "SELECT Id FROM Event.Participant WHERE Email = N'$($pmail.p1)'"; $pid2 = Cnt "SELECT Id FROM Event.Participant WHERE Email = N'$($pmail.p2)'"
    $completedStatusId = Cnt "SELECT Id FROM Event.SupportData WHERE OrgId = $orgA AND NodeId = 4 AND SystemKey = 1"; $plannedStatusId = Cnt "SELECT Id FROM Event.SupportData WHERE OrgId = $orgA AND NodeId = 4 AND SystemKey IS NULL"
    $locName = "E2E Location $tag"
    $tt = @{}; foreach ($n in 1..12) { $tt[$n] = Cnt "SELECT Id FROM Event.SupportData WHERE OrgId = $orgA AND NodeId = 8 AND Name = N'E2E TT $('{0:00}' -f $n) $tag'" }
    $ttB = @{}; foreach ($n in 1..3) { $ttB[$n] = Cnt "SELECT Id FROM Event.SupportData WHERE OrgId = $orgB AND NodeId = 8 AND Name = N'E2E TT $('{0:00}' -f $n) $tag'" }
    # tickets: A: paid (unlimited), free (unlimited), limited to 3, deleted; B, C, E, F, H, X: one free unlimited each; G: one paid, one free; D (organisation B): one free
    function Ticket-Sql([int]$event, [int]$type, [int]$paid, [string]$price, [int]$qty, [int]$max, [int]$deleted, [string]$code)
    {
        return "INSERT INTO Event.Ticket (EventId, TicketTypeId, IsPaid, Price, Quantity, Description, SalesStartUtc, SalesEndUtc, MinPerOrder, MaxPerOrder, Barcode, IsDeleted, CreatedBy) VALUES ($event, $type, $paid, $price, $qty, N'E2E ticket', DATEADD(day, -1, SYSUTCDATETIME()), DATEADD(day, 3, SYSUTCDATETIME()), 1, $max, 'P6$tag$code', $deleted, $($uid.admin));"
    }
    $tix = (Ticket-Sql $ev.A $tt[1] 1 '25' 0 10 0 'a1') + (Ticket-Sql $ev.A $tt[2] 0 '0' 0 10 0 'a2') + (Ticket-Sql $ev.A $tt[3] 0 '0' 3 1 0 'a3') + (Ticket-Sql $ev.A $tt[4] 0 '0' 0 10 1 'a4') +
           (Ticket-Sql $ev.B $tt[1] 0 '0' 0 10 0 'b1') + (Ticket-Sql $ev.C $tt[1] 0 '0' 0 10 0 'c1') + (Ticket-Sql $ev.E $tt[1] 0 '0' 0 10 0 'e1') + (Ticket-Sql $ev.E $tt[2] 1 '10' 0 10 0 'e2') +
           (Ticket-Sql $ev.F $tt[1] 0 '0' 0 10 0 'f1') + (Ticket-Sql $ev.G $tt[1] 1 '25' 0 10 0 'g1') + (Ticket-Sql $ev.G $tt[2] 0 '0' 0 10 0 'g2') + (Ticket-Sql $ev.H $tt[1] 0 '0' 0 10 0 'h1') + (Ticket-Sql $ev.X $tt[1] 0 '0' 0 10 0 'x1') +
           (Ticket-Sql $ev.D $ttB[1] 0 '0' 0 10 0 'd1')
    Invoke-Sql $tix | Out-Null
    function TicketId([int]$event, [string]$code) { return Cnt "SELECT Id FROM Event.Ticket WHERE Barcode = 'P6$tag$code'" }
    $t = @{}; foreach ($c in 'a1', 'a2', 'a3', 'a4', 'b1', 'c1', 'e1', 'e2', 'f1', 'g1', 'g2', 'h1', 'x1', 'd1') { $t[$c] = TicketId 0 $c }
    # the registration form of events A and E: Shirt Size (dropdown S,M,L, required), Notes (text), Birthday (date)
    Invoke-Sql @"
INSERT INTO Event.RegistrationQuestion (EventId, Label, InputType, Options, IsRequired, SortOrder, CreatedBy) VALUES
 ($($ev.A), N'Shirt Size', 3, N'S,M,L', 1, 1, $($uid.admin)), ($($ev.A), N'Notes', 1, NULL, 0, 2, $($uid.admin)), ($($ev.A), N'Birthday', 4, NULL, 0, 3, $($uid.admin)),
 ($($ev.E), N'Shirt Size', 3, N'S,M,L', 1, 1, $($uid.admin)), ($($ev.E), N'Notes', 1, NULL, 0, 2, $($uid.admin)), ($($ev.E), N'Birthday', 4, NULL, 0, 3, $($uid.admin));
"@ | Out-Null
    $qa = @(Rows "SELECT Id FROM Event.RegistrationQuestion WHERE EventId = $($ev.A) ORDER BY SortOrder" | ForEach-Object { [int]$_ }); $qShirt = $qa[0]; $qNotes = $qa[1]; $qBirth = $qa[2]
    $qe = @(Rows "SELECT Id FROM Event.RegistrationQuestion WHERE EventId = $($ev.E) ORDER BY SortOrder" | ForEach-Object { [int]$_ })
    # participant bookings on A: Confirmed with one attendee, Cancelled with one attendee; a speaker pair on A; 23 sortable attendees on G (12 on the paid ticket, 11 on the free one; 5 checked in)
    Invoke-Sql @"
DECLARE @b1 int, @b2 int, @i1 int, @i2 int, @bg int, @ig1 int, @ig2 int;
INSERT INTO Event.Booking (EventId, ParticipantId, BookingCode, Status, TicketAmount, DiscountAmount, TotalAmount) VALUES ($($ev.A), $pid1, 'P6${tag}pa', 2, 0, 0, 0); SET @b1 = SCOPE_IDENTITY();
INSERT INTO Event.Booking (EventId, ParticipantId, BookingCode, Status, TicketAmount, DiscountAmount, TotalAmount) VALUES ($($ev.A), $pid2, 'P6${tag}pc', 3, 0, 0, 0); SET @b2 = SCOPE_IDENTITY();
INSERT INTO Event.BookingItem (BookingId, TicketId, Quantity, UnitPrice, TicketAmount, DiscountAmount, TotalAmount) VALUES (@b1, $($t.a2), 1, 0, 0, 0, 0); SET @i1 = SCOPE_IDENTITY();
INSERT INTO Event.BookingItem (BookingId, TicketId, Quantity, UnitPrice, TicketAmount, DiscountAmount, TotalAmount) VALUES (@b2, $($t.a2), 1, 0, 0, 0, 0); SET @i2 = SCOPE_IDENTITY();
INSERT INTO Event.Attendee (BookingId, BookingItemId, EventId, TicketId, TicketNumber, AttendeeCode, FirstName, LastName, Email) VALUES (@b1, @i1, $($ev.A), $($t.a2), 1, 'P6${tag}p1', N'Paul', N'PartOne', N'$($pmail.p1)');
INSERT INTO Event.Attendee (BookingId, BookingItemId, EventId, TicketId, TicketNumber, AttendeeCode, FirstName, LastName, Email) VALUES (@b2, @i2, $($ev.A), $($t.a2), 2, 'P6${tag}p2', N'Cancelled', N'Person', N'$($pmail.p2)');
INSERT INTO Event.BookingItem (BookingId, TicketId, Quantity, UnitPrice, TicketAmount, DiscountAmount, TotalAmount) VALUES (@b2, $($t.a4), 1, 0, 0, 0, 0); DECLARE @i3 int = SCOPE_IDENTITY();
INSERT INTO Event.Attendee (BookingId, BookingItemId, EventId, TicketId, TicketNumber, AttendeeCode, FirstName, LastName, Email) VALUES (@b2, @i3, $($ev.A), $($t.a4), 1, 'P6${tag}p3', N'Cancelled', N'Second', NULL);
INSERT INTO Event.Speaker (EventId, FirstName, LastName, Email, JobTitle, Organization, Profile, LogoFileName, IsDeleted, CreatedBy) VALUES
 ($($ev.A), N'Sam', N'Speaker', N'speaker.$tag@e2e.catholicconnect.local', N'Teacher', N'E2E School', N'A profile.', NULL, 0, $($uid.admin)), ($($ev.A), N'Gone', N'Speaker', N'gonespeaker.$tag@e2e.catholicconnect.local', N'Teacher', N'E2E School', N'A profile.', NULL, 1, $($uid.admin)),
 ($($ev.B), N'Other', N'Speaker', N'otherspeaker.$tag@e2e.catholicconnect.local', N'Teacher', N'E2E School', N'A profile.', NULL, 0, $($uid.admin));
INSERT INTO Event.Booking (EventId, ParticipantId, BookingCode, Status, TicketAmount, DiscountAmount, TotalAmount, Source, CreatedBy) VALUES ($($ev.G), NULL, 'P6${tag}sg', 2, 0, 0, 0, 3, $($uid.admin)); SET @bg = SCOPE_IDENTITY();
INSERT INTO Event.BookingItem (BookingId, TicketId, Quantity, UnitPrice, TicketAmount, DiscountAmount, TotalAmount) VALUES (@bg, $($t.g1), 12, 0, 0, 0, 0); SET @ig1 = SCOPE_IDENTITY();
INSERT INTO Event.BookingItem (BookingId, TicketId, Quantity, UnitPrice, TicketAmount, DiscountAmount, TotalAmount) VALUES (@bg, $($t.g2), 11, 0, 0, 0, 0); SET @ig2 = SCOPE_IDENTITY();
;WITH N AS (SELECT TOP (23) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.all_objects)
INSERT INTO Event.Attendee (BookingId, BookingItemId, EventId, TicketId, TicketNumber, AttendeeCode, FirstName, LastName, Email, CheckedInAt, CheckedInBy)
SELECT @bg, CASE WHEN n % 2 = 1 THEN @ig1 ELSE @ig2 END, $($ev.G), CASE WHEN n % 2 = 1 THEN $($t.g1) ELSE $($t.g2) END, (n + 1) / 2, 'G$tag' + RIGHT('00' + CAST(n AS varchar(3)), 2),
       CASE WHEN n % 2 = 1 THEN N'Ann' ELSE N'Bob' END, N'Lastname' + RIGHT('00' + CAST(n AS nvarchar(3)), 2), CASE WHEN n <= 20 THEN N'g' + CAST(n AS nvarchar(3)) + N'.$tag$domain' END,
       CASE WHEN n <= 5 THEN SYSUTCDATETIME() END, CASE WHEN n <= 5 THEN $($uid.admin) END FROM N;
"@ | Out-Null
    $pAtt = Cnt "SELECT Id FROM Event.Attendee WHERE AttendeeCode = 'P6${tag}p1'"; $cAtt = Cnt "SELECT Id FROM Event.Attendee WHERE AttendeeCode = 'P6${tag}p2'"; $cAtt2 = Cnt "SELECT Id FROM Event.Attendee WHERE AttendeeCode = 'P6${tag}p3'"
    $spk = Cnt "SELECT Id FROM Event.Speaker WHERE EventId = $($ev.A) AND IsDeleted = 0"; $spkGone = Cnt "SELECT Id FROM Event.Speaker WHERE EventId = $($ev.A) AND IsDeleted = 1"; $spkB = Cnt "SELECT Id FROM Event.Speaker WHERE EventId = $($ev.B)"

    $adminToken = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin; password = $passAdmin } '').Data.token
    $adminBToken = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.adminB; password = $passAdmin } '').Data.token
    $goneToken = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.gone; password = $passAdmin } '').Data.token
    $p1Sign = Invoke-Api 'POST' 'ParticipantAccount' 'SignIn' '' @{ email = $pmail.p1; password = $passP } ''
    $p1Token = $p1Sign.Data.token; if (-not $p1Token) { $p1Token = New-ForgedParticipantToken $pid1 $pmail.p1 }
    Add-Case 'Setup: staff sign-ins (organisers of A and B, the account to be deleted later), nine events (A main, B second event of the organisation, C Completed later, D of organisation B, E import, F capacity 3, G 23 sortable attendees, H 500-row import, X deleted), 14 tickets (one limited to 3, one deleted), a registration form of 3 questions on A and E, two participants with a Confirmed and a Cancelled booking on A, two speakers on A and one on B, 23 attendees on G (SQL)' 'three tokens, nine event ids, 14 tickets, 3 questions, 24+2 attendees' "admin=$([bool]$adminToken) adminB=$([bool]$adminBToken) gone=$([bool]$goneToken) org=$orgA,$orgB events=$(($ev.Values | Sort-Object) -join ',') tickets=$(@($t.Values | Where-Object { $_ -gt 0 }).Count) questions=$($qa.Count)/$($qe.Count) attendeesOnG=$(Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE EventId = $($ev.G)") systemTemplates=$($sysIds -join ',')" ($adminToken -and $adminBToken -and $goneToken -and $ev.X -gt 0 -and @($t.Values | Where-Object { $_ -gt 0 }).Count -eq 14 -and $qa.Count -eq 3 -and $qe.Count -eq 3 -and $pAtt -gt 0 -and $cAtt -gt 0 -and $spk -gt 0 -and $completedStatusId -gt 0 -and $sysIds.Count -eq 2 -and (Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE EventId = $($ev.G)") -eq 23)
    #endregion

    function Snap
    {
        $t = "SELECT CAST(COUNT(*) AS varchar(10)) + '/' + ISNULL(CAST(CHECKSUM_AGG(CHECKSUM(*)) AS varchar(20)), '0')"
        return (Get-Scalar "SELECT ($t FROM Event.Attendee WHERE EventId IN ($evSel)) + ' ' + ($t FROM Event.Booking WHERE EventId IN ($evSel)) + ' ' + ($t FROM Event.BookingItem WHERE BookingId IN (SELECT Id FROM Event.Booking WHERE EventId IN ($evSel))) + ' ' + ($t FROM Event.AttendeeAnswer WHERE AttendeeId IN (SELECT Id FROM Event.Attendee WHERE EventId IN ($evSel))) + ' ' + ($t FROM Event.BadgeTemplate WHERE EventId IN ($evSel))")
    }
    function Row([int]$id) { return Get-Scalar "SELECT CAST(b.Source AS varchar(3)) + '|' + ISNULL(CAST(b.ParticipantId AS varchar(12)), 'NULL') + '|' + CAST(b.Status AS varchar(3)) + '|' + CAST(b.TotalAmount AS varchar(20)) + '|' + ISNULL(CAST(b.CreatedBy AS varchar(12)), 'NULL') + '|' + CAST(LEN(a.AttendeeCode) AS varchar(3)) + '|' + LEFT(a.AttendeeCode, 2) + '|' + ISNULL(CONVERT(varchar(23), a.CheckedInAt, 121), 'NULL') + '|' + a.FirstName + '|' + a.LastName + '|' + ISNULL(a.Email, 'NULL') + '|' + CAST(a.TicketNumber AS varchar(12)) + '|' + CAST(a.TicketId AS varchar(12)) FROM Event.Attendee AS a INNER JOIN Event.Booking AS b ON b.Id = a.BookingId WHERE a.Id = $id" }
    $msgSel = 'Please answer every required question for each attendee.'

    #region ATTENDEES (event A): blank form, staff add, never trust the client, validation, ticket and answer rules, capacity
    try
    {
        # an attendee of another event of organisation A (event B) and one of organisation B (event D), added through the API, for the cross-event and cross-organisation cases
        $bAttR = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.B)" (AttBody $t.b1 'Bee' 'Attendee' 'bee@example.org') $adminToken; $g1Other = [int]$bAttR.Data
        $dAttR = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.D)" (AttBody $t.d1 'Dee' 'Attendee' 'dee@example.org') $adminBToken; $dAtt = [int]$dAttR.Data
        $blank = Api 'GET' 'Attendee/GetAttendeeById' "eventId=$($ev.A)&id=0" $null $adminToken
        $tNames = @($blank.Data.tickets | ForEach-Object { $_.name }); $qLabels = @($blank.Data.questions | ForEach-Object { $_.label })
        Add-Case 'GetAttendeeById id=0 is the blank add form: 200, attendee null, the event name, isCompleted false, the 3 live tickets of the event by name (the deleted ticket is absent) and the 3 questions in their order with type, options and required flag' '200; null; 3 tickets; 3 questions' "$($blank.Status); attendee=$($blank.Data.attendee); event=$($blank.Data.eventName) completed=$($blank.Data.isCompleted) tickets=$($tNames -join '/') questions=$($qLabels -join '/') shirt=$($blank.Data.questions[0].inputType),$($blank.Data.questions[0].options),$($blank.Data.questions[0].isRequired)" ($blank.Status -eq 200 -and $null -eq $blank.Data.attendee -and $blank.Data.eventName -eq "$prefix A" -and $blank.Data.isCompleted -eq $false -and $tNames.Count -eq 3 -and $tNames -notcontains "E2E TT 04 $tag" -and ($qLabels -join '/') -eq 'Shirt Size/Notes/Birthday' -and $blank.Data.questions[0].inputType -eq 3 -and $blank.Data.questions[0].options -eq 'S,M,L' -and $blank.Data.questions[0].isRequired -eq $true)
        $lim = $blank.Data.tickets | Where-Object { $_.id -eq $t.a3 }
        Add-Case 'The ticket choices carry id, name, isPaid, price and the quantity (0 = unlimited): the paid ticket 25.00, the free ticket, the ticket limited to 3' 'fields' "paid=$((@($blank.Data.tickets | Where-Object { $_.id -eq $t.a1 })[0] | ConvertTo-Json -Compress)) limited quantity=$($lim.quantity)" (@($blank.Data.tickets | Where-Object { $_.id -eq $t.a1 })[0].isPaid -eq $true -and (Money (@($blank.Data.tickets | Where-Object { $_.id -eq $t.a1 })[0].price)) -eq 25 -and $lim.quantity -eq 3 -and @($blank.Data.tickets | Where-Object { $_.id -eq $t.a2 })[0].isPaid -eq $false)

        $a1 = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a1 'Mary' 'Jones' 'mary@example.org' @((Ans $qShirt 'M'), (Ans $qNotes 'Vegetarian'), (Ans $qBirth '1990-05-17'))) $adminToken
        $a1Id = [int]$a1.Data; $row = Row $a1Id
        Add-Case 'SaveAttendee (staff add): 201 Saved successfully. with the new id; the attendee belongs to a STAFF booking (source 2, no participant, Confirmed, amounts 0, CreatedBy = the signed-in user from the token), has the next ticket number, a 12-character code that starts with AT and is not checked in' '201 Saved successfully.; row' "$(S $a1); $row" ($a1.Status -eq 201 -and $a1.Message -ceq 'Saved successfully.' -and $a1Id -gt 0 -and $row -like "2|NULL|2|0.00|$($uid.admin)|12|AT|NULL|Mary|Jones|mary@example.org|1|$($t.a1)")
        $g1 = Api 'GET' 'Attendee/GetAttendeeById' "eventId=$($ev.A)&id=$a1Id" $null $adminToken; $at = $g1.Data.attendee
        Add-Case 'GetAttendeeById returns the attendee row (ticket name, number, isPaid, names, e-mail, source 2, checkedInAt null) with its answers and the form (questions, tickets)' '200 row + 3 answers' "$($g1.Status) $($at.firstName) $($at.lastName) ticket=$($at.ticketName)#$($at.ticketNumber) paid=$($at.isPaid) source=$($at.source) code=$($at.attendeeCode) answers=$(@($at.answers).Count) questions=$(@($g1.Data.questions).Count)" ($g1.Status -eq 200 -and $at.id -eq $a1Id -and $at.firstName -ceq 'Mary' -and $at.ticketName -ceq "E2E TT 01 $tag" -and $at.ticketNumber -eq 1 -and $at.isPaid -eq $true -and $at.source -eq 2 -and $null -eq $at.checkedInAt -and $at.attendeeCode -match '^AT[A-Za-z0-9]{10}$' -and @($at.answers).Count -eq 3 -and @($g1.Data.questions).Count -eq 3 -and @($g1.Data.tickets).Count -eq 3)
        $a2 = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a1 'Mary' 'Jones' 'mary@example.org' @((Ans $qShirt 'L'))) $adminToken
        $a3 = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a2 'Noemail' 'Person' $null @((Ans $qShirt 'S'))) $adminToken
        $a2Id = [int]$a2.Data; $a3Id = [int]$a3.Data
        Add-Case 'The same e-mail address for several attendees is allowed (a family shares one: 201 twice, two rows); an attendee without an e-mail address is 201; ticket numbers count per ticket (paid ticket 1 and 2, free ticket 2 after the participant booking attendee)' '201 x3; numbers 1,2 / 2... ' "$($a2.Status) $($a3.Status); numbers=$((Row $a1Id).Split('|')[11]),$((Row $a2Id).Split('|')[11]),$((Row $a3Id).Split('|')[11]); email rows=$(Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE EventId = $($ev.A) AND Email = 'mary@example.org'")" ($a2.Status -eq 201 -and $a3.Status -eq 201 -and (Row $a2Id).Split('|')[11] -eq '2' -and (Row $a3Id).Split('|')[11] -eq '3' -and (Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE EventId = $($ev.A) AND Email = 'mary@example.org'") -eq 2)
        $nf = Api 'GET' 'Attendee/GetAttendeeById' "eventId=$($ev.A)&id=999999999" $null $adminToken
        $neg = Api 'GET' 'Attendee/GetAttendeeById' "eventId=$($ev.A)&id=-1" $null $adminToken
        $noEv = Api 'GET' 'Attendee/GetAttendeeById' "eventId=0&id=0" $null $adminToken
        $unkEv = Api 'GET' 'Attendee/GetAttendeeById' "eventId=999999999&id=0" $null $adminToken
        $delEv = Api 'GET' 'Attendee/GetAttendeeById' "eventId=$($ev.X)&id=0" $null $adminToken
        Add-Case 'GetAttendeeById: an unknown attendee, an unknown event and a deleted event are 404 No record found.' '404 x3' "$(S $nf) | $(S $unkEv) | $(S $delEv)" ((E $nf 404 'No record found.') -and (E $unkEv 404 'No record found.') -and (E $delEv 404 'No record found.'))
        Add-Case 'GetAttendeeById: a negative id and event 0 are 400 (API-CONTRACT "A negative id: 400"; the id and event are bare query integers, so only a binder or validator rule can refuse them)' '400; 400' "negative id: $($neg.Status) [$(@($neg.Body.errors | ForEach-Object { $_.message }) -join '; ')] $($neg.Message) | event 0: $($noEv.Status) $($noEv.Message)" ($neg.Status -eq 400 -and $noEv.Status -eq 400)

        $f50 = Rep 'f' 50; $f51 = Rep 'f' 51
        $n50 = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a2 $f50 $f50 $null @((Ans $qShirt 'M'))) $adminToken
        $n51 = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a2 $f51 'Ok' $null @((Ans $qShirt 'M'))) $adminToken
        $l51 = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a2 'Ok' $f51 $null @((Ans $qShirt 'M'))) $adminToken
        $blankN = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a2 '   ' '   ' $null @((Ans $qShirt 'M'))) $adminToken
        $fm = 'Attendee first name is required and must be at most 50 characters.'; $lm = 'Attendee last name is required and must be at most 50 characters.'
        Add-Case 'Name boundaries: 50 characters for first and last name is 201; 51 first, 51 last and blank names are 400 with the first / last name messages; nothing is written for the 400s' '201; 400 x3' "$($n50.Status); $(VS $n51); $(VS $l51); $(VS $blankN)" ($n50.Status -eq 201 -and (V $n51 $fm) -and (V $l51 $lm) -and (V $blankN $fm) -and (V $blankN $lm) -and (Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE EventId = $($ev.A) AND (FirstName = N'$f51' OR LastName = N'$f51')") -eq 0)
        $em = 'Attendee email must be a valid email address of at most 255 characters.'
        $e1 = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a2 'Bad' 'Email' 'not-an-email' @((Ans $qShirt 'M'))) $adminToken
        $e2 = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a2 'Bad' 'Email' ((Rep 'e' 250) + '@x.org') @((Ans $qShirt 'M'))) $adminToken
        $e3 = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a2 'Blank' 'Email' '   ' @((Ans $qShirt 'M'))) $adminToken
        Add-Case 'E-mail rules: an address without @ and an address over 255 characters are 400 Attendee email must be a valid email address of at most 255 characters.; a blank e-mail is the same as none (201)' '400; 400; 201' "$(VS $e1) | $(VS $e2) | $($e3.Status)" ((V $e1 $em) -and (V $e2 $em) -and $e3.Status -eq 201)
        $tk0 = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody 0 'No' 'Ticket' $null @((Ans $qShirt 'M'))) $adminToken
        $tkB = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.b1 'Other' 'EventTicket' $null @((Ans $qShirt 'M'))) $adminToken
        $tkO = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.d1 'Other' 'OrgTicket' $null @((Ans $qShirt 'M'))) $adminToken
        $tkD = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a4 'Deleted' 'Ticket' $null @((Ans $qShirt 'M'))) $adminToken
        $tkU = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody 999999999 'Unknown' 'Ticket' $null @((Ans $qShirt 'M'))) $adminToken
        $tm = 'The selected ticket is not valid.'
        Add-Case 'Ticket rules: ticketId 0 is 400 Each attendee must name its ticket or attendee.; a ticket of ANOTHER event of the organisation, a ticket of ANOTHER organisation, a deleted ticket and an unknown ticket are 422 The selected ticket is not valid. (-16)' '400; 422 x4' "$(VS $tk0) | $(S $tkB) | $(S $tkO) | $(S $tkD) | $(S $tkU)" ((V $tk0 'Each attendee must name its ticket or attendee.') -and (E $tkB 422 $tm) -and (E $tkO 422 $tm) -and (E $tkD 422 $tm) -and (E $tkU 422 $tm))
        $rq1 = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a2 'No' 'Answer' $null @()) $adminToken
        $rq2 = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a2 'Blank' 'Answer' $null @((Ans $qShirt '   '))) $adminToken
        $op1 = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a2 'Bad' 'Option' $null @((Ans $qShirt 'XL'))) $adminToken
        $dt1 = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a2 'Bad' 'Date' $null @((Ans $qShirt 'M'), (Ans $qBirth '17/05/1990'))) $adminToken
        $dt2 = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a2 'Bad' 'Date' $null @((Ans $qShirt 'M'), (Ans $qBirth '1990-02-30'))) $adminToken
        $fq = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a2 'Foreign' 'Question' $null @((Ans $qShirt 'M'), (Ans $qe[0] 'S'))) $adminToken
        Add-Case 'Answer rules: a missing or blank required answer is 422 Please answer every required question for each attendee. (-18); an answer that is not one of the dropdown values, a date that is not yyyy-MM-dd or does not exist, and an answer to a question of ANOTHER event are 422 (-19); nothing is written' '422 x6' "$(S $rq1) | $(S $rq2) | $(S $op1) | $(S $dt1) | $(S $dt2) | $(S $fq)" ((E $rq1 422 $msgSel) -and (E $rq2 422 $msgSel) -and $op1.Status -eq 422 -and $dt1.Status -eq 422 -and $dt2.Status -eq 422 -and $fq.Status -eq 422 -and (Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE EventId = $($ev.A) AND LastName IN (N'Answer', N'Option', N'Date', N'Question')") -eq 0)
        $many = @(1..31 | ForEach-Object { Ans ($qShirt + $_) 'x' })
        $dupQ = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a2 'Dup' 'Question' $null @((Ans $qShirt 'M'), (Ans $qShirt 'S'))) $adminToken
        $m31 = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a2 'Many' 'Answers' $null $many) $adminToken
        $long = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a2 'Long' 'Answer' $null @((Ans $qShirt 'M'), (Ans $qNotes (Rep 'n' 1001)))) $adminToken
        $ok1000 = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a2 'Long' 'Notes' $null @((Ans $qShirt 'M'), (Ans $qNotes (Rep 'n' 1000)))) $adminToken
        $empty = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" '{}' $adminToken
        Add-Case 'Answer shape: a question answered twice and 31 answers are 400 An attendee can answer at most 30 questions, each named once.; an answer of 1001 characters is 400 An answer must be at most 1000 characters. and 1000 characters is 201; an empty JSON body is 400 (ticket, names)' '400; 400; 400; 201; 400' "$(VS $dupQ) | $(VS $m31) | $(VS $long) | $($ok1000.Status) | $(VS $empty)" ((V $dupQ 'An attendee can answer at most 30 questions, each named once.') -and (V $m31 'An attendee can answer at most 30 questions, each named once.') -and (V $long 'An answer must be at most 1000 characters.') -and $ok1000.Status -eq 201 -and $empty.Status -eq 400)
        $trust = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" "{""ticketId"":$($t.a2),""firstName"":""Trust"",""lastName"":""Client"",""email"":null,""answers"":[{""questionId"":$qShirt,""answer"":""M""}],""source"":1,""createdBy"":999999,""checkedInBy"":999999,""checkedInAt"":""2020-01-01T00:00:00"",""attendeeCode"":""ATHACKEDCODE"",""ticketNumber"":777,""parishId"":$orgB,""eventId"":$($ev.B),""status"":3,""participantId"":$pid1}" $adminToken
        $trow = Row ([int]$trust.Data)
        Add-Case 'The client cannot set the source, the audit user, the check-in, the code, the ticket number, the organisation, the event, a status or a participant: a body with all of them is 201 and the row is a staff booking of the QUERY event with CreatedBy = the token user, a server code, the next ticket number and no check-in' '201; source 2, NULL participant, CreatedBy = admin, code not ATHACKEDCODE, number not 777' "$($trust.Status) $trow" ($trust.Status -eq 201 -and $trow -like "2|NULL|2|0.00|$($uid.admin)|12|AT|NULL|Trust|Client|NULL|*" -and (Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE AttendeeCode = 'ATHACKEDCODE' OR TicketNumber = 777") -eq 0 -and (Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE Id = $([int]$trust.Data) AND EventId = $($ev.A)") -eq 1)

        # the ticket limited to 3 (event A, ticket a3): three are sold, the fourth is refused (-17)
        $s1 = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a3 'Limit' 'One' $null @((Ans $qShirt 'M'))) $adminToken
        $s2 = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a3 'Limit' 'Two' $null @((Ans $qShirt 'M'))) $adminToken
        $s3 = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a3 'Limit' 'Three' $null @((Ans $qShirt 'M'))) $adminToken
        $s4 = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a3 'Limit' 'Four' $null @((Ans $qShirt 'M'))) $adminToken
        Add-Case 'Ticket quantity (a ticket limited to 3): three attendees are 201, the fourth is 422 Not enough tickets are left for this ticket or the event. (-17) and writes nothing; the sales period and the tickets-per-order limit are not applied to staff' '201 x3; 422; 3 rows' "$($s1.Status) $($s2.Status) $($s3.Status); $(S $s4); rows=$(Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE TicketId = $($t.a3)")" ($s1.Status -eq 201 -and $s2.Status -eq 201 -and $s3.Status -eq 201 -and (E $s4 422 'Not enough tickets are left for this ticket or the event.') -and (Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE TicketId = $($t.a3)") -eq 3)
        # the event's number of participants (event F: 3)
        $c1 = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.F)" (AttBody $t.f1 'Cap' 'One') $adminToken
        $c2 = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.F)" (AttBody $t.f1 'Cap' 'Two') $adminToken
        $c3 = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.F)" (AttBody $t.f1 'Cap' 'Three') $adminToken
        $c4 = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.F)" (AttBody $t.f1 'Cap' 'Four') $adminToken
        Add-Case 'Event capacity (event F, 3 participants): three attendees are 201, the fourth is 422 Not enough tickets are left for this ticket or the event. even though the ticket itself is unlimited' '201 x3; 422' "$($c1.Status) $($c2.Status) $($c3.Status); $(S $c4)" ($c1.Status -eq 201 -and $c2.Status -eq 201 -and $c3.Status -eq 201 -and (E $c4 422 'Not enough tickets are left for this ticket or the event.'))
        $x = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.X)" (AttBody $t.x1 'In' 'Deleted') $adminToken
        $u = Api 'POST' 'Attendee/SaveAttendee' "eventId=999999999" (AttBody $t.a2 'In' 'Unknown' $null @((Ans $qShirt 'M'))) $adminToken
        Add-Case 'SaveAttendee into a deleted event and an unknown event is 404 No record found.' '404 x2' "$(S $x) | $(S $u)" ((E $x 404 'No record found.') -and (E $u 404 'No record found.'))
    }
    catch { Add-Case 'Attendees: blank form, add and validation (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region ATTENDEES: update and delete
    try
    {
        $u1 = Api 'PUT' 'Attendee/UpdateAttendee' "eventId=$($ev.A)&id=$a1Id" (UpdBody 'Maria' 'Joneson' 'maria@example.org' @((Ans $qShirt 'S'), (Ans $qNotes 'Changed'))) $adminToken
        $row = Row $a1Id; $g = (Api 'GET' 'Attendee/GetAttendeeById' "eventId=$($ev.A)&id=$a1Id" $null $adminToken).Data.attendee
        Add-Case 'UpdateAttendee: 200 Updated successfully.; names, e-mail and answers change (the answer list is replaced: 2 answers now), the ticket, the ticket number, the source and the code stay' '200 Updated successfully.; same code and ticket' "$(S $u1); $row answers=$(@($g.answers).Count)" ($u1.Status -eq 200 -and $u1.Message -ceq 'Updated successfully.' -and $row -like "2|NULL|2|0.00|$($uid.admin)|12|AT|NULL|Maria|Joneson|maria@example.org|1|$($t.a1)" -and @($g.answers).Count -eq 2)
        $uTrust = Api 'PUT' 'Attendee/UpdateAttendee' "eventId=$($ev.A)&id=$a2Id" "{""firstName"":""Same"",""lastName"":""Ticket"",""email"":null,""answers"":[{""questionId"":$qShirt,""answer"":""M""}],""ticketId"":$($t.a2),""source"":1,""attendeeCode"":""ATHACKEDTWO"",""eventId"":$($ev.B)}" $adminToken
        Add-Case 'UpdateAttendee never changes the ticket, the source, the code or the event: a body with ticketId, source, attendeeCode and eventId is 200 and the row keeps its paid ticket, source 2, its code and event A' '200; ticket unchanged' "$($uTrust.Status) $(Row $a2Id) event=$(Get-Scalar "SELECT EventId FROM Event.Attendee WHERE Id = $a2Id")" ($uTrust.Status -eq 200 -and (Row $a2Id) -like "2|NULL|*|Same|Ticket|NULL|2|$($t.a1)" -and (Get-Scalar "SELECT EventId FROM Event.Attendee WHERE Id = $a2Id") -eq "$($ev.A)" -and (Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE AttendeeCode = 'ATHACKEDTWO'") -eq 0)
        $uPart = Api 'PUT' 'Attendee/UpdateAttendee' "eventId=$($ev.A)&id=$pAtt" (UpdBody 'Paula' 'PartOne' 'paula@example.org' @((Ans $qShirt 'L'))) $adminToken
        Add-Case 'UpdateAttendee works for an attendee of a PARTICIPANT booking too (source 1 stays): 200, the first name changes' '200; source 1' "$(S $uPart) $(Row $pAtt)" ($uPart.Status -eq 200 -and (Row $pAtt) -like "1|$pid1|2|0.00|NULL|*|Paula|PartOne|paula@example.org|*")
        $ub1 = Api 'PUT' 'Attendee/UpdateAttendee' "eventId=$($ev.A)&id=$a1Id" (UpdBody '' 'X' $null @((Ans $qShirt 'M'))) $adminToken
        $ub2 = Api 'PUT' 'Attendee/UpdateAttendee' "eventId=$($ev.A)&id=$a1Id" (UpdBody 'X' $f51 $null @((Ans $qShirt 'M'))) $adminToken
        $ub3 = Api 'PUT' 'Attendee/UpdateAttendee' "eventId=$($ev.A)&id=$a1Id" (UpdBody 'X' 'Y' 'bad-mail' @((Ans $qShirt 'M'))) $adminToken
        $ub4 = Api 'PUT' 'Attendee/UpdateAttendee' "eventId=$($ev.A)&id=$a1Id" (UpdBody 'X' 'Y' $null @()) $adminToken
        $ub5 = Api 'PUT' 'Attendee/UpdateAttendee' "eventId=$($ev.A)&id=$a1Id" (UpdBody 'X' 'Y' $null @((Ans $qShirt 'XXL'))) $adminToken
        $ub6 = Api 'PUT' 'Attendee/UpdateAttendee' "eventId=$($ev.A)&id=$a1Id" '{}' $adminToken
        Add-Case 'UpdateAttendee validation: a blank first name, a 51-character last name and a bad e-mail are 400; a missing required answer is 422 Please answer every required question for each attendee.; an answer outside the dropdown is 422; an empty body is 400; the row is unchanged' '400 x3; 422; 422; 400' "$(VS $ub1) | $(VS $ub2) | $(VS $ub3) | $(S $ub4) | $(S $ub5) | $($ub6.Status); row=$(Row $a1Id)" ((V $ub1 $fm) -and (V $ub2 $lm) -and (V $ub3 $em) -and (E $ub4 422 $msgSel) -and $ub5.Status -eq 422 -and $ub6.Status -eq 400 -and (Row $a1Id) -like '*|Maria|Joneson|maria@example.org|*')
        $un1 = Api 'PUT' 'Attendee/UpdateAttendee' "eventId=$($ev.A)&id=999999999" (UpdBody 'X' 'Y' $null @((Ans $qShirt 'M'))) $adminToken
        $un2 = Api 'PUT' 'Attendee/UpdateAttendee' "eventId=$($ev.A)&id=$g1Other" (UpdBody 'X' 'Y' $null @((Ans $qShirt 'M'))) $adminToken
        Add-Case 'UpdateAttendee of an unknown attendee and of an attendee of ANOTHER event (event B) is 404 No record found. and the other attendee is unchanged' '404 x2' "$(S $un1) | $(S $un2); other=$(Get-Scalar "SELECT FirstName FROM Event.Attendee WHERE Id = $g1Other")" ((E $un1 404 'No record found.') -and (E $un2 404 'No record found.') -and (Get-Scalar "SELECT FirstName FROM Event.Attendee WHERE Id = $g1Other") -eq 'Bee')

        # delete
        $dStaff = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a2 'Delete' 'Me' $null @((Ans $qShirt 'M'))) $adminToken; $dId = [int]$dStaff.Data
        $dBooking = Cnt "SELECT BookingId FROM Event.Attendee WHERE Id = $dId"
        $del = Api 'DELETE' 'Attendee/DeleteAttendee' "eventId=$($ev.A)&id=$dId" $null $adminToken
        $left = Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE Id = $dId"; $bLeft = Cnt "SELECT COUNT(*) FROM Event.Booking WHERE Id = $dBooking"; $iLeft = Cnt "SELECT COUNT(*) FROM Event.BookingItem WHERE BookingId = $dBooking"; $aLeft = Cnt "SELECT COUNT(*) FROM Event.AttendeeAnswer WHERE AttendeeId = $dId"
        $del2 = Api 'DELETE' 'Attendee/DeleteAttendee' "eventId=$($ev.A)&id=$dId" $null $adminToken
        Add-Case 'DeleteAttendee of a staff-added attendee: 200 Deleted successfully.; the attendee, its answers and its now EMPTY staff booking (with its item) are gone; a second delete is 404' '200 Deleted successfully.; 0 rows; 404' "$(S $del); attendee=$left booking=$bLeft item=$iLeft answers=$aLeft; again $(S $del2)" ($del.Status -eq 200 -and $del.Message -ceq 'Deleted successfully.' -and $left -eq 0 -and $bLeft -eq 0 -and $iLeft -eq 0 -and $aLeft -eq 0 -and (E $del2 404 'No record found.'))
        $dPart = Api 'DELETE' 'Attendee/DeleteAttendee' "eventId=$($ev.A)&id=$pAtt" $null $adminToken
        Add-Case 'DeleteAttendee of an attendee of a PARTICIPANT booking is 409 An attendee of a participant booking cannot be deleted. (-14) and the row stays' '409; row stays' "$(S $dPart); rows=$(Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE Id = $pAtt")" ((E $dPart 409 'An attendee of a participant booking cannot be deleted.') -and (Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE Id = $pAtt") -eq 1)
        $dChk = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a2 'Checked' 'In' $null @((Ans $qShirt 'M'))) $adminToken; $dChkId = [int]$dChk.Data
        $ci = Api 'PUT' 'CheckIn/CheckInAttendee' "eventId=$($ev.A)&id=$dChkId" $null $adminToken
        $dDel = Api 'DELETE' 'Attendee/DeleteAttendee' "eventId=$($ev.A)&id=$dChkId" $null $adminToken
        Add-Case 'DeleteAttendee of a CHECKED-IN attendee is 409 A checked-in attendee cannot be deleted. (-15) and the row stays; after Undo Check-In the delete works (200)' '409; stays; 200' "$(S $dDel); rows=$(Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE Id = $dChkId"); undo $((Api 'PUT' 'CheckIn/UndoCheckIn' "eventId=$($ev.A)&id=$dChkId" $null $adminToken).Status); after undo $((Api 'DELETE' 'Attendee/DeleteAttendee' "eventId=$($ev.A)&id=$dChkId" $null $adminToken).Status)" ($ci.Status -eq 200 -and (E $dDel 409 'A checked-in attendee cannot be deleted.') -and (Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE Id = $dChkId") -eq 0)
        $dn1 = Api 'DELETE' 'Attendee/DeleteAttendee' "eventId=$($ev.A)&id=999999999" $null $adminToken
        $dn2 = Api 'DELETE' 'Attendee/DeleteAttendee' "eventId=$($ev.A)&id=$g1Other" $null $adminToken
        $dn0 = Api 'DELETE' 'Attendee/DeleteAttendee' "eventId=$($ev.A)&id=0" $null $adminToken
        Add-Case 'DeleteAttendee of an unknown attendee and of an attendee of ANOTHER event (event B) is 404 No record found. and that attendee stays; id 0 is not a deletable id (400 or 404)' '404 x2; stays; 400/404' "$(S $dn1) | $(S $dn2); other rows=$(Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE Id = $g1Other"); id0 $($dn0.Status)" ((E $dn1 404 'No record found.') -and (E $dn2 404 'No record found.') -and (Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE Id = $g1Other") -eq 1 -and $dn0.Status -in 400, 404)
        # a staff booking holds one attendee per add; the sold count of the ticket goes down with a delete
        $before = Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE TicketId = $($t.a3)"
        $dLim = Api 'DELETE' 'Attendee/DeleteAttendee' "eventId=$($ev.A)&id=$([int]$s3.Data)" $null $adminToken
        $again = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a3 'Limit' 'Again' $null @((Ans $qShirt 'M'))) $adminToken
        Add-Case 'A delete frees the seat: after one of the 3 attendees of the limited ticket is deleted a new one is 201 again, and the next is 422' '200; 201; 422' "$(S $dLim); $($again.Status); $($(Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a3 'Limit' 'Over' $null @((Ans $qShirt 'M'))) $adminToken).Status)" ($dLim.Status -eq 200 -and $again.Status -eq 201 -and (Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a3 'Limit' 'Overb' $null @((Ans $qShirt 'M'))) $adminToken).Status -eq 422)
    }
    catch { Add-Case 'Attendees: update and delete (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region IMPORT: the template and the Excel import (event E with the form, event H for 500 rows, event F full)
    try
    {
        function Imp([int]$event, [byte[]]$bytes, [string]$name, [string]$token) { return Invoke-Api 'POST' 'Attendee' 'ImportAttendees' "eventId=$event" $null $token (New-Multipart @(@{ Part = 'file'; Name = $name; Bytes = $bytes })) }
        $hdrE = @('Ticket', 'First Name', 'Last Name', 'Email', 'Shirt Size', 'Notes', 'Birthday')
        $ttE1 = "E2E TT 01 $tag"; $ttE2 = "E2E TT 02 $tag"
        $tpl = Api 'GET' 'Attendee/GetImportTemplate' "eventId=$($ev.E)" $null $adminToken
        $texts = if ($tpl.Status -eq 200) { Read-XlsxTexts $tpl.Bytes } else { @() }
        $hdrIdx = @($hdrE | ForEach-Object { $texts.IndexOf($_) })
        Add-Case 'GetImportTemplate: 200 as an Excel file (the .xlsx content type, a zip package that starts with PK, Content-Disposition attachment AttendeeImportTemplate.xlsx); the sheet holds the header Ticket, First Name, Last Name, Email and one column per question of the event''s form in order (Shirt Size, Notes, Birthday); the instruction sheet names the event''s live tickets' '200 xlsx; header; tickets' "$($tpl.Status) $($tpl.ContentType) bytes=$($tpl.Bytes.Length) start=$(if ($tpl.Bytes.Length -gt 1) { '{0:X2}{1:X2}' -f $tpl.Bytes[0], $tpl.Bytes[1] }) disp=[$($tpl.Headers)]; header at $($hdrIdx -join ',') texts=$($texts.Count): $(($texts | Select-Object -First 8) -join '/')" ($tpl.Status -eq 200 -and $tpl.ContentType -eq 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet' -and $tpl.Bytes[0] -eq 0x50 -and $tpl.Bytes[1] -eq 0x4B -and $tpl.Headers -match 'filename="?AttendeeImportTemplate\.xlsx' -and @($hdrIdx | Where-Object { $_ -lt 0 }).Count -eq 0 -and (($hdrIdx | Select-Object -First 7) -join ',') -eq ((0..6) -join ',') -and ($texts -join '|') -like "*$ttE1*" -and ($texts -join '|') -like "*$ttE2*")
        $tplC = Api 'GET' 'Attendee/GetImportTemplate' "eventId=$($ev.H)" $null $adminToken
        $tplX = Api 'GET' 'Attendee/GetImportTemplate' "eventId=$($ev.X)" $null $adminToken
        $tplU = Api 'GET' 'Attendee/GetImportTemplate' "eventId=999999999" $null $adminToken
        $tplB = Api 'GET' 'Attendee/GetImportTemplate' "eventId=$($ev.D)" $null $adminToken
        Add-Case 'GetImportTemplate of an event without a form still gives the 4 fixed columns (200); a deleted event, an unknown event and an event of ANOTHER organisation are 404' '200; 404 x3' "$($tplC.Status) texts=$((Read-XlsxTexts $tplC.Bytes | Select-Object -First 5) -join '/'); $($tplX.Status) $($tplU.Status) $($tplB.Status)" ($tplC.Status -eq 200 -and ((Read-XlsxTexts $tplC.Bytes)[3] -eq 'Email') -and $tplX.Status -eq 404 -and $tplU.Status -eq 404 -and $tplB.Status -eq 404)

        $countE = { Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE EventId = $($ev.E)" }
        $ok = New-Xlsx @(, $hdrE + @(
            , @($ttE1, 'Imp', 'One', 'imp@example.org', 'M', 'First note', '2000-01-31'),
            , @($ttE1, 'Imp', 'Two', 'imp@example.org', 's', $null, $null),
            , @($ttE2.ToLower(), 'Imp', 'Three', $null, 'L', $null, $null)))
        $r = Imp $ev.E $ok 'attendees.xlsx' $adminToken
        $imported = @(Rows "SELECT CAST(b.Source AS varchar(3)) + '|' + ISNULL(CAST(b.ParticipantId AS varchar(12)), 'NULL') + '|' + CAST(b.Status AS varchar(3)) + '|' + CAST(b.CreatedBy AS varchar(12)) + '|' + a.LastName + '|' + ISNULL((SELECT TOP (1) x.Answer FROM Event.AttendeeAnswer AS x WHERE x.AttendeeId = a.Id AND x.QuestionId = $($qe[0])), '') + '|' + CAST(a.TicketId AS varchar(12)) FROM Event.Attendee AS a INNER JOIN Event.Booking AS b ON b.Id = a.BookingId WHERE a.EventId = $($ev.E) ORDER BY a.Id")
        Add-Case 'ImportAttendees (an .xlsx built here, 3 rows, ticket names matched in any letter case, a dropdown answer matched in any letter case and stored as the option): 201 Imported successfully. with importedCount 3 and a duplicate e-mail warning count; the rows are staff bookings of source 3 (no participant, Confirmed, CreatedBy = the token user)' '201 Imported successfully.; 3 rows source 3' "$(S $r) data=$($r.Data | ConvertTo-Json -Compress); rows: $($imported -join ' ; ')" ($r.Status -eq 201 -and $r.Message -ceq 'Imported successfully.' -and $r.Data.importedCount -eq 3 -and $r.Data.duplicateEmailCount -ge 1 -and $imported.Count -eq 3 -and $imported[0] -eq "3|NULL|2|$($uid.admin)|One|M|$($t.e1)" -and $imported[1] -eq "3|NULL|2|$($uid.admin)|Two|S|$($t.e1)" -and $imported[2] -eq "3|NULL|2|$($uid.admin)|Three|L|$($t.e2)")
        $l = Page 'Attendee/GetAttendees' $ev.E 'sortBy=name' $adminToken
        Add-Case 'The imported attendees are listed (source 3, a server code, ticket numbers per ticket: the first ticket 1 and 2, the second ticket 1)' '3 rows' "$(@($l.Data.items | ForEach-Object { "$($_.lastName)/$($_.source)/$($_.ticketNumber)/$($_.attendeeCode.Length)" }) -join ' ')" ($l.Status -eq 200 -and @($l.Data.items).Count -eq 3 -and @($l.Data.items | Where-Object { $_.source -ne 3 -or $_.attendeeCode.Length -ne 12 }).Count -eq 0 -and (@($l.Data.items | Where-Object { $_.ticketId -eq $t.e1 } | ForEach-Object { $_.ticketNumber } | Sort-Object) -join ',') -eq '1,2' -and (@($l.Data.items | Where-Object { $_.ticketId -eq $t.e2 } | ForEach-Object { $_.ticketNumber }) -join ',') -eq '1')

        # all rows or none: seven wrong rows around a valid one
        $before = & $countE; $snapI = Snap
        $bad = New-Xlsx @(, $hdrE + @(
            , @($ttE1, 'Valid', 'Row', $null, 'M', $null, $null),
            , @('No Such Ticket', 'Bad', 'Ticket', $null, 'M', $null, $null),
            , @($ttE1, (Rep 'n' 51), 'LongName', $null, 'M', $null, $null),
            , @($ttE1, 'Bad', 'Email', 'not-an-email', 'M', $null, $null),
            , @($ttE1, 'No', 'Shirt', $null, $null, $null, $null),
            , @($ttE1, 'Bad', 'Option', $null, 'XXL', $null, $null),
            , @($ttE1, 'Bad', 'Date', $null, 'M', $null, '31/01/2000'),
            , @('No Such Ticket', 'Two', 'Problems', 'broken', 'M', $null, $null)))
        $r = Imp $ev.E $bad 'bad.xlsx' $adminToken
        $rowsErr = @($r.Data); $byRow = @{}; foreach ($e in $rowsErr) { $byRow[[int]$e.row] = $e.message }
        Add-Case 'Import with errors is ALL OR NONE: 422 The file has errors. Nothing was imported. with the list of row + message (row = the worksheet row, the header is row 1): 3 unknown ticket, 4 name over 50, 5 bad e-mail, 6 missing required answer, 7 option outside the list, 8 date not yyyy-MM-dd, 9 two problems joined; the valid row 2 is not written either; nothing changes in the database' '422; 7 error rows; counts and snapshot same' "$(S $r); rows=$(($rowsErr | ForEach-Object { "$($_.row)=$($_.message)" }) -join ' || '); before=$before after=$(& $countE); snapshot same=$($snapI -eq (Snap))" ((E $r 422 'The file has errors. Nothing was imported.') -and $rowsErr.Count -eq 7 -and (@($byRow.Keys | Sort-Object) -join ',') -eq '3,4,5,6,7,8,9' -and $byRow[3] -ceq 'Ticket name is not a ticket of this event.' -and $byRow[4] -ceq 'First name and last name are required and must be at most 50 characters each.' -and $byRow[5] -ceq 'Email must be a valid email address of at most 255 characters.' -and $byRow[6] -like 'Shirt Size:*' -and $byRow[7] -like 'Shirt Size:*' -and $byRow[8] -like 'Birthday:*' -and $byRow[9] -like 'Ticket name is not a ticket of this event.*Email Must Be A Valid Email Address*' -and $before -eq (& $countE) -and $snapI -eq (Snap))
        $hdrBad1 = New-Xlsx @(, @('First Name', 'Ticket', 'Last Name', 'Email', 'Shirt Size', 'Notes', 'Birthday') + @(, @('x', 'y', 'z', $null, 'M', $null, $null)))
        $hdrBad2 = New-Xlsx @(, @('Ticket', 'First Name', 'Last Name', 'Email') + @(, @($ttE1, 'x', 'y', $null)))
        $hdrBad3 = New-Xlsx @(, @('Ticket', 'First Name', 'Last Name', 'Email', 'Shirt Size', 'Notes', 'Birthday', 'Extra Column') + @(, @($ttE1, 'x', 'y', $null, 'M', $null, $null, 'extra')))
        $hdrOk = New-Xlsx @(, @(' ticket ', 'FIRST NAME', 'last name', 'EMAIL', 'shirt size', 'NOTES', 'Birthday') + @(, @($ttE1, 'Header', 'Case', $null, 'M', $null, $null)))
        $h1 = Imp $ev.E $hdrBad1 'h1.xlsx' $adminToken; $h2 = Imp $ev.E $hdrBad2 'h2.xlsx' $adminToken; $h3 = Imp $ev.E $hdrBad3 'h3.xlsx' $adminToken; $h4 = Imp $ev.E $hdrOk 'h4.xlsx' $adminToken
        $cm = 'The columns of the file do not match the template.'
        Add-Case 'Header rules: columns in another order, a missing question column and an extra filled column are 422 The columns of the file do not match the template.; the same header trimmed and in other letter cases is accepted (201)' '422 x3; 201' "$(S $h1) | $(S $h2) | $(S $h3) | $(S $h4)" ((E $h1 422 $cm) -and (E $h2 422 $cm) -and (E $h3 422 $cm) -and $h4.Status -eq 201)
        $noRows = Imp $ev.E (New-Xlsx @(, $hdrE)) 'empty.xlsx' $adminToken
        $blankRows = Imp $ev.E (New-Xlsx @(, $hdrE + @(, @($null, $null, $null, $null, $null, $null, $null)))) 'blank.xlsx' $adminToken
        $junk = Imp $ev.E ([byte[]](0x50, 0x4B, 0x03, 0x04) + [Text.Encoding]::ASCII.GetBytes('this is not a zip package at all')) 'junk.xlsx' $adminToken
        Add-Case 'A workbook with only the header (or only blank rows) is 422 The file has no rows to import.; bytes that start with PK but are not a workbook are 422 The file is not a valid Excel workbook.' '422 x3' "$(S $noRows) | $(S $blankRows) | $(S $junk)" ((E $noRows 422 'The file has no rows to import.') -and (E $blankRows 422 'The file has no rows to import.') -and (E $junk 422 'The file is not a valid Excel workbook.'))
        $many = New-Xlsx @(, @('Ticket', 'First Name', 'Last Name', 'Email') + @(1..150 | ForEach-Object { , @('Nope', "N$_", "L$_", $null) }))
        $m = Imp $ev.H $many 'many-errors.xlsx' $adminToken
        Add-Case 'At most 100 error rows are listed: a file of 150 wrong rows is 422 The file has errors. Nothing was imported. with 100 entries (rows 2 to 101)' '422; 100 rows' "$(S $m); listed=$(@($m.Data).Count) first=$(@($m.Data)[0].row) last=$(@($m.Data)[-1].row)" ((E $m 422 'The file has errors. Nothing was imported.') -and @($m.Data).Count -eq 100 -and @($m.Data)[0].row -eq 2 -and @($m.Data)[-1].row -eq 101)
        $ttH = "E2E TT 01 $tag"
        $r501 = Imp $ev.H (New-Xlsx @(, @('Ticket', 'First Name', 'Last Name', 'Email') + @(1..501 | ForEach-Object { , @($ttH, "F$_", "L$_", $null) }))) 'r501.xlsx' $adminToken
        $afterH501 = Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE EventId = $($ev.H)"
        $r500 = Imp $ev.H (New-Xlsx @(, @('Ticket', 'First Name', 'Last Name', 'Email') + @(1..500 | ForEach-Object { , @($ttH, "F$_", "L$_", ('h' + $_ + '.' + $tag + '@e2e.catholicconnect.local')) }))) 'r500.xlsx' $adminToken
        Add-Case 'Row limit: 501 data rows are 422 The file can have at most 500 rows. and nothing is written; exactly 500 rows are 201 with importedCount 500 (one set-based call, ticket numbers 1 to 500)' '422; 0 rows; 201 500' "$(S $r501) rows=$afterH501; $(S $r500) data=$($r500.Data | ConvertTo-Json -Compress) rows=$(Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE EventId = $($ev.H)") numbers=$(Get-Scalar "SELECT CAST(MIN(TicketNumber) AS varchar(6)) + '-' + CAST(MAX(TicketNumber) AS varchar(6)) FROM Event.Attendee WHERE EventId = $($ev.H)")" ((E $r501 422 'The file can have at most 500 rows.') -and $afterH501 -eq 0 -and $r500.Status -eq 201 -and $r500.Data.importedCount -eq 500 -and (Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE EventId = $($ev.H)") -eq 500 -and (Get-Scalar "SELECT CAST(MIN(TicketNumber) AS varchar(6)) + '-' + CAST(MAX(TicketNumber) AS varchar(6)) FROM Event.Attendee WHERE EventId = $($ev.H)") -eq '1-500')
        $beforeF = Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE EventId = $($ev.F)"
        $full = Imp $ev.F (New-Xlsx @(, @('Ticket', 'First Name', 'Last Name', 'Email') + @(, @("E2E TT 01 $tag", 'Over', 'Capacity', $null)))) 'full.xlsx' $adminToken
        Add-Case 'Capacity on import: a row for the full event F (3 of 3 taken) is 422 Not enough tickets are left for this ticket or the event. and nothing is imported' '422; rows same' "$(S $full); before=$beforeF after=$(Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE EventId = $($ev.F)")" ((E $full 422 'Not enough tickets are left for this ticket or the event.') -and (Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE EventId = $($ev.F)") -eq $beforeF)
        # the 400s before the action
        $none = Invoke-Api 'POST' 'Attendee' 'ImportAttendees' "eventId=$($ev.E)" $null $adminToken (New-Multipart @(@{ Part = 'other'; Name = 'a.xlsx'; Bytes = $ok }))
        $zero = Imp $ev.E ([byte[]]@()) 'zero.xlsx' $adminToken
        $txt = Imp $ev.E ([Text.Encoding]::ASCII.GetBytes('this is not a workbook')) 'text.xlsx' $adminToken
        $csv = Imp $ev.E $ok 'attendees.csv' $adminToken
        $big = New-Object byte[] (2 * 1024 * 1024 + 1); $big[0] = 0x50; $big[1] = 0x4B; $big[2] = 3; $big[3] = 4
        $large = Imp $ev.E $big 'large.xlsx' $adminToken
        $longName = Imp $ev.E $ok ((Rep 'n' 96) + '.xlsx') $adminToken
        Add-Case 'Upload refusals (400 before the action, nothing written): no file part and an empty file An Excel file is required.; text named .xlsx and a real workbook named .csv The file must be an Excel workbook (.xlsx).; 2 MB + 1 byte The Excel file must be at most 2 MB.; a 101-character file name The file name must be at most 100 characters.' '400 x6' "$(VS $none) | $(VS $zero) | $(VS $txt) | $(VS $csv) | $(VS $large) | $(VS $longName)" ((V $none 'An Excel file is required.') -and (V $zero 'An Excel file is required.') -and (V $txt 'The file must be an Excel workbook (.xlsx).') -and (V $csv 'The file must be an Excel workbook (.xlsx).') -and (V $large 'The Excel file must be at most 2 MB.') -and (V $longName 'The file name must be at most 100 characters.'))
        $iX = Imp $ev.X $ok 'x.xlsx' $adminToken; $iU = Imp 999999999 $ok 'u.xlsx' $adminToken; $iB = Imp $ev.D $ok 'b.xlsx' $adminToken
        Add-Case 'Import into a deleted event, an unknown event and an event of ANOTHER organisation is 404 No record found.' '404 x3' "$(S $iX) | $(S $iU) | $(S $iB)" ((E $iX 404 'No record found.') -and (E $iU 404 'No record found.') -and (E $iB 404 'No record found.'))

        # concurrency: two staff adds for the last seat of the limited ticket (a3 holds 3 of 3): free one seat (2 of 3 taken), race two adds
        $a3Ids = @(Rows "SELECT Id FROM Event.Attendee WHERE TicketId = $($t.a3) ORDER BY Id" | ForEach-Object { [int]$_ })
        foreach ($id in $a3Ids[0..0]) { $null = Api 'DELETE' 'Attendee/DeleteAttendee' "eventId=$($ev.A)&id=$id" $null $adminToken }
        $race = Invoke-Parallel @(@{ Method = 'POST'; Path = 'Attendee/SaveAttendee'; Query = "eventId=$($ev.A)"; Body = (AttBody $t.a3 'Race' 'One' $null @((Ans $qShirt 'M'))); Token = $adminToken }, @{ Method = 'POST'; Path = 'Attendee/SaveAttendee'; Query = "eventId=$($ev.A)"; Body = (AttBody $t.a3 'Race' 'Two' $null @((Ans $qShirt 'M'))); Token = $adminToken })
        $sold = Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE TicketId = $($t.a3)"
        Add-Case 'Two simultaneous staff adds for the LAST seat of a limited ticket: exactly one is 201 and the other 422 Not enough tickets are left for this ticket or the event. (the event row is locked before the capacity check); the ticket is never oversold (3 of 3)' 'one 201, one 422; 3 attendees' "$(($race | ForEach-Object { "$($_.Status) $($_.Message)" }) -join ' | '); sold=$sold" (@($race | Where-Object { $_.Status -eq 201 }).Count -eq 1 -and @($race | Where-Object { $_.Status -eq 422 -and $_.Message -ceq 'Not enough tickets are left for this ticket or the event.' }).Count -eq 1 -and $sold -eq 3)
    }
    catch { Add-Case 'Import (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region CHECK-IN (event A): by code, by row, undo, duplicates, the scan box rules, the race
    try
    {
        $ciR = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a2 'Scan' 'Me' 'scan@example.org' @((Ans $qShirt 'M'))) $adminToken; $ciId = [int]$ciR.Data
        $ciCode = Get-Scalar "SELECT AttendeeCode FROM Event.Attendee WHERE Id = $ciId"
        $c1 = Api 'POST' 'CheckIn/CheckIn' "eventId=$($ev.A)" @{ attendeeCode = $ciCode } $adminToken
        $dbRow = Get-Scalar "SELECT CAST(CheckedInBy AS varchar(12)) + '|' + CAST(DATEDIFF(second, CheckedInAt, SYSUTCDATETIME()) AS varchar(12)) FROM Event.Attendee WHERE Id = $ciId"
        Add-Case 'CheckIn (the scan box): 200 Checked in successfully. with the AttendeeRow (id, names, ticket, source, checkedInAt now set); CheckedInBy = the signed-in user and CheckedInAt = the server clock (UTC, seconds ago), never a client value' '200; row with checkedInAt; CheckedInBy = admin' "$(S $c1) id=$($c1.Data.id) name=$($c1.Data.firstName) $($c1.Data.lastName) at=$($c1.Data.checkedInAt) code=$($c1.Data.attendeeCode); db=$dbRow" ($c1.Status -eq 200 -and $c1.Message -ceq 'Checked in successfully.' -and $c1.Data.id -eq $ciId -and $c1.Data.firstName -ceq 'Scan' -and $c1.Data.ticketName -ceq "E2E TT 02 $tag" -and $null -ne $c1.Data.checkedInAt -and $c1.Data.attendeeCode -ceq $ciCode -and $dbRow -match "^$($uid.admin)\|\d+$" -and [int]$dbRow.Split('|')[1] -le 120 -and [int]$dbRow.Split('|')[1] -ge -2)
        $c2 = Api 'POST' 'CheckIn/CheckIn' "eventId=$($ev.A)" @{ attendeeCode = $ciCode } $adminToken
        Add-Case 'Checking in twice is 409 This attendee is already checked in. (-15) and the answer carries the attendee (so the screen can say who and when) with the ORIGINAL checkedInAt; nothing changes' '409; same attendee and time' "$(S $c2) id=$($c2.Data.id) at=$($c2.Data.checkedInAt) first=$($c1.Data.checkedInAt)" ((E $c2 409 'This attendee is already checked in.') -and $c2.Data.id -eq $ciId -and $c2.Data.checkedInAt -eq $c1.Data.checkedInAt)
        $sc2 = [int](Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a2 'Lower' 'Case' $null @((Ans $qShirt 'M'))) $adminToken).Data; $code2 = Get-Scalar "SELECT AttendeeCode FROM Event.Attendee WHERE Id = $sc2"
        $sc3 = [int](Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a2 'Padded' 'Code' $null @((Ans $qShirt 'M'))) $adminToken).Data; $code3 = Get-Scalar "SELECT AttendeeCode FROM Event.Attendee WHERE Id = $sc3"
        $lc = Api 'POST' 'CheckIn/CheckIn' "eventId=$($ev.A)" @{ attendeeCode = $code2.ToLower() } $adminToken
        $pc = Api 'POST' 'CheckIn/CheckIn' "eventId=$($ev.A)" @{ attendeeCode = "  $code3  " } $adminToken
        Add-Case 'The scan box accepts the code in any letter case and with spaces around it (a scanner or a typist): lower case 200, padded 200, each checks in the right attendee' '200; 200' "$(S $lc) id=$($lc.Data.id) | $(S $pc) id=$($pc.Data.id)" ($lc.Status -eq 200 -and $lc.Data.id -eq $sc2 -and $pc.Status -eq 200 -and $pc.Data.id -eq $sc3)
        $v1 = Api 'POST' 'CheckIn/CheckIn' "eventId=$($ev.A)" @{ attendeeCode = '' } $adminToken
        $v2 = Api 'POST' 'CheckIn/CheckIn' "eventId=$($ev.A)" @{ attendeeCode = '   ' } $adminToken
        $v3 = Api 'POST' 'CheckIn/CheckIn' "eventId=$($ev.A)" @{ attendeeCode = (Rep 'A' 13) } $adminToken
        $v4 = Api 'POST' 'CheckIn/CheckIn' "eventId=$($ev.A)" @{ attendeeCode = 'AT-12345' } $adminToken
        $v5 = Api 'POST' 'CheckIn/CheckIn' "eventId=$($ev.A)" '{}' $adminToken
        $v6 = Api 'POST' 'CheckIn/CheckIn' "eventId=$($ev.A)" @{ attendeeCode = "A'; DROP TABLE Event.Attendee;--" } $adminToken
        Add-Case 'Scan box validation (the code is really checked, legacy defect): empty and blank are 400 Attendee code is required.; 13 characters, a hyphen and an SQL-looking text are 400 Attendee code must be 1 to 12 letters or digits.; an empty body is 400; the attendee table is intact' '400 x6' "$(VS $v1) | $(VS $v2) | $(VS $v3) | $(VS $v4) | $($v5.Status) | $(VS $v6)" ((V $v1 'Attendee code is required.') -and (V $v2 'Attendee code is required.') -and (V $v3 'Attendee code must be 1 to 12 letters or digits.') -and (V $v4 'Attendee code must be 1 to 12 letters or digits.') -and $v5.Status -eq 400 -and (V $v6 'Attendee code must be 1 to 12 letters or digits.') -and (Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE EventId = $($ev.A)") -gt 5)
        $bCode = Get-Scalar "SELECT AttendeeCode FROM Event.Attendee WHERE Id = $g1Other"; $dCode = Get-Scalar "SELECT AttendeeCode FROM Event.Attendee WHERE Id = $dAtt"; $cancelCode = Get-Scalar "SELECT AttendeeCode FROM Event.Attendee WHERE Id = $cAtt"
        $n1 = Api 'POST' 'CheckIn/CheckIn' "eventId=$($ev.A)" @{ attendeeCode = 'NOSUCHCODE1' } $adminToken
        $n2 = Api 'POST' 'CheckIn/CheckIn' "eventId=$($ev.A)" @{ attendeeCode = $bCode } $adminToken
        $n3 = Api 'POST' 'CheckIn/CheckIn' "eventId=$($ev.A)" @{ attendeeCode = $dCode } $adminToken
        $n4 = Api 'POST' 'CheckIn/CheckIn' "eventId=$($ev.D)" @{ attendeeCode = $dCode } $adminToken
        Add-Case 'The code must be one of THIS event of THIS organisation: an unknown code, the code of an attendee of ANOTHER event (B), the code of an attendee of ANOTHER organisation (event D) used on event A, and the same used by organisation A on event D are 404 No attendee found for this code.; none is checked in' '404 x4; none checked in' "$(S $n1) | $(S $n2) | $(S $n3) | $(S $n4); checkedIn=$(Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE Id IN ($g1Other, $dAtt) AND CheckedInAt IS NOT NULL")" ((E $n1 404 'No attendee found for this code.') -and (E $n2 404 'No attendee found for this code.') -and (E $n3 404 'No attendee found for this code.') -and (E $n4 404 'No attendee found for this code.') -and (Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE Id IN ($g1Other, $dAtt) AND CheckedInAt IS NOT NULL") -eq 0)
        $cg = Api 'GET' 'Attendee/GetAttendeeById' "eventId=$($ev.A)&id=$cAtt" $null $adminToken
        $cu = Api 'PUT' 'Attendee/UpdateAttendee' "eventId=$($ev.A)&id=$cAtt" (UpdBody 'Cancelled' 'Person' $null @((Ans $qShirt 'M'))) $adminToken
        $cr = Api 'PUT' 'CheckIn/CheckInAttendee' "eventId=$($ev.A)&id=$cAtt2" $null $adminToken
        $cc = Api 'POST' 'CheckIn/CheckIn' "eventId=$($ev.A)" @{ attendeeCode = $cancelCode } $adminToken
        Add-Case 'An attendee of a CANCELLED booking is not an attendee of the event any more (the list never shows it): by id (read, update), by the row action and by the scan-box code every call is 404 No record found. and the attendee is NOT checked in (a cancelled ticket must not get through the door)' '404 x4; not checked in' "read $($cg.Status) | update $($cu.Status) | row check-in $($cr.Status) | code check-in $(S $cc); checkedIn=$(Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE Id IN ($cAtt, $cAtt2) AND CheckedInAt IS NOT NULL")" ($cg.Status -eq 404 -and $cu.Status -eq 404 -and $cr.Status -eq 404 -and (E $cc 404 'No attendee found for this code.') -and (Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE Id IN ($cAtt, $cAtt2) AND CheckedInAt IS NOT NULL") -eq 0)
        $rowId = [int](Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a2 'Row' 'Action' $null @((Ans $qShirt 'M'))) $adminToken).Data
        $r1 = Api 'PUT' 'CheckIn/CheckInAttendee' "eventId=$($ev.A)&id=$rowId" $null $adminToken
        $r2 = Api 'PUT' 'CheckIn/CheckInAttendee' "eventId=$($ev.A)&id=$rowId" $null $adminToken
        Add-Case 'CheckInAttendee (the row action, no body): 200 Checked in successfully. with the AttendeeRow; a second call is 409 This attendee is already checked in. with the same attendee' '200; 409' "$(S $r1) at=$($r1.Data.checkedInAt) | $(S $r2) id=$($r2.Data.id)" ($r1.Status -eq 200 -and $r1.Message -ceq 'Checked in successfully.' -and $r1.Data.id -eq $rowId -and $null -ne $r1.Data.checkedInAt -and (E $r2 409 'This attendee is already checked in.') -and $r2.Data.id -eq $rowId)
        $r3 = Api 'PUT' 'CheckIn/CheckInAttendee' "eventId=$($ev.A)&id=999999999" $null $adminToken
        $r4 = Api 'PUT' 'CheckIn/CheckInAttendee' "eventId=$($ev.A)&id=$g1Other" $null $adminToken
        $r5 = Api 'PUT' 'CheckIn/CheckInAttendee' "eventId=$($ev.A)&id=$dAtt" $null $adminToken
        Add-Case 'CheckInAttendee of an unknown attendee, of an attendee of ANOTHER event and of ANOTHER organisation is 404 No record found.; nothing is checked in' '404 x3' "$(S $r3) | $(S $r4) | $(S $r5)" ((E $r3 404 'No record found.') -and (E $r4 404 'No record found.') -and (E $r5 404 'No record found.') -and (Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE Id IN ($g1Other, $dAtt) AND CheckedInAt IS NOT NULL") -eq 0)
        $r0 = Api 'PUT' 'CheckIn/CheckInAttendee' "eventId=$($ev.A)&id=0" $null $adminToken
        $rn = Api 'PUT' 'CheckIn/CheckInAttendee' "eventId=$($ev.A)&id=-5" $null $adminToken
        $ru0 = Api 'PUT' 'CheckIn/UndoCheckIn' "eventId=$($ev.A)&id=0" $null $adminToken
        Add-Case 'CheckInAttendee and UndoCheckIn with an id below 1 are 400 (API-CONTRACT: "400 (id below 1)"; the ids are bare query integers)' '400 x3' "$($r0.Status) $($r0.Message) | $($rn.Status) $($rn.Message) | $($ru0.Status) $($ru0.Message)" ($r0.Status -eq 400 -and $rn.Status -eq 400 -and $ru0.Status -eq 400)

        $u1 = Api 'PUT' 'CheckIn/UndoCheckIn' "eventId=$($ev.A)&id=$rowId" $null $adminToken
        $dbU = Get-Scalar "SELECT ISNULL(CAST(CheckedInBy AS varchar(12)), 'NULL') + '|' + ISNULL(CONVERT(varchar(23), CheckedInAt, 121), 'NULL') FROM Event.Attendee WHERE Id = $rowId"
        $u2 = Api 'PUT' 'CheckIn/UndoCheckIn' "eventId=$($ev.A)&id=$rowId" $null $adminToken
        $u3 = Api 'PUT' 'CheckIn/UndoCheckIn' "eventId=$($ev.A)&id=999999999" $null $adminToken
        $u4 = Api 'PUT' 'CheckIn/UndoCheckIn' "eventId=$($ev.A)&id=$g1Other" $null $adminToken
        Add-Case 'UndoCheckIn: 200 Check-in undone successfully. with the row (checkedInAt null; CheckedInAt and CheckedInBy cleared); a second undo is 409 This attendee is not checked in. (-21); an unknown attendee and an attendee of another event are 404' '200; NULL|NULL; 409; 404 x2' "$(S $u1) at=$($u1.Data.checkedInAt) db=$dbU | $(S $u2) | $(S $u3) | $(S $u4)" ($u1.Status -eq 200 -and $u1.Message -ceq 'Check-in undone successfully.' -and $null -eq $u1.Data.checkedInAt -and $dbU -eq 'NULL|NULL' -and (E $u2 409 'This attendee is not checked in.') -and (E $u3 404 'No record found.') -and (E $u4 404 'No record found.'))
        $again = Api 'PUT' 'CheckIn/CheckInAttendee' "eventId=$($ev.A)&id=$rowId" $null $adminToken
        Add-Case 'After an undo the attendee can be checked in again (200, a new time)' '200' (S $again) ($again.Status -eq 200 -and $null -ne $again.Data.checkedInAt)

        # the race: two scanners type the same code at the same moment
        $raceId = [int](Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a2 'Race' 'Scan' $null @((Ans $qShirt 'M'))) $adminToken).Data; $raceCode = Get-Scalar "SELECT AttendeeCode FROM Event.Attendee WHERE Id = $raceId"
        $race = Invoke-Parallel @(@{ Method = 'POST'; Path = 'CheckIn/CheckIn'; Query = "eventId=$($ev.A)"; Body = @{ attendeeCode = $raceCode }; Token = $adminToken }, @{ Method = 'POST'; Path = 'CheckIn/CheckIn'; Query = "eventId=$($ev.A)"; Body = @{ attendeeCode = $raceCode }; Token = $adminToken }, @{ Method = 'PUT'; Path = 'CheckIn/CheckInAttendee'; Query = "eventId=$($ev.A)&id=$raceId"; Body = $null; Token = $adminToken })
        Add-Case 'Three simultaneous check-ins of one attendee (two by code, one by row): exactly one is 200 and the others 409 This attendee is already checked in. (one indexed update)' 'one 200, two 409' "$(($race | ForEach-Object { "$($_.Status) $($_.Message)" }) -join ' | ')" (@($race | Where-Object { $_.Status -eq 200 }).Count -eq 1 -and @($race | Where-Object { $_.Status -eq 409 -and $_.Message -ceq 'This attendee is already checked in.' }).Count -eq 2)
    }
    catch { Add-Case 'Check-in (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region LISTS: paging, sort, search and filters of GetAttendees and GetCheckIns (event G: 23 attendees, 12 on the paid ticket, 11 on the free one, 5 checked in)
    try
    {
        $all = Page 'Attendee/GetAttendees' $ev.G '' $adminToken
        $row = $all.Data.items[0]; $names = @($row.PSObject.Properties | ForEach-Object { $_.Name })
        $want = 'id', 'attendeeCode', 'ticketId', 'ticketName', 'ticketNumber', 'isPaid', 'firstName', 'lastName', 'email', 'source', 'checkedInAt', 'createdAt'
        Add-Case 'GetAttendees: 200 with the AttendeePage (eventName, isCompleted, items, totalCount 23, pageNumber 1, pageSize 10, totalPages 3) and the AttendeeRow fields the frontend reads; the default order is last name then first name' '200; page of 10 of 23; row fields; Lastname01 first' "$($all.Status) event=$($all.Data.eventName) completed=$($all.Data.isCompleted) items=$(@($all.Data.items).Count) total=$($all.Data.totalCount) page=$($all.Data.pageNumber)/$($all.Data.pageSize)/$($all.Data.totalPages) first=$($row.lastName) missing=[$((@($want | Where-Object { $names -notcontains $_ })) -join ',')]" ($all.Status -eq 200 -and $all.Data.eventName -eq "$prefix G" -and $all.Data.isCompleted -eq $false -and @($all.Data.items).Count -eq 10 -and $all.Data.totalCount -eq 23 -and $all.Data.pageNumber -eq 1 -and $all.Data.pageSize -eq 10 -and $all.Data.totalPages -eq 3 -and @($want | Where-Object { $names -notcontains $_ }).Count -eq 0 -and $row.lastName -ceq 'Lastname01' -and $row.source -eq 3)
        $p2 = Page 'Attendee/GetAttendees' $ev.G 'pageNumber=2&pageSize=10' $adminToken; $p3 = Page 'Attendee/GetAttendees' $ev.G 'pageNumber=3&pageSize=10' $adminToken; $p4 = Page 'Attendee/GetAttendees' $ev.G 'pageNumber=4&pageSize=10' $adminToken; $p100 = Page 'Attendee/GetAttendees' $ev.G 'pageSize=100' $adminToken
        $seen = @((Ids $all) + (Ids $p2) + (Ids $p3))
        Add-Case 'Paging: pages 2 and 3 hold 10 and 3 rows, page 4 is 200 with no rows, the three pages together hold the 23 attendees once each in last-name order, pageSize 100 holds all 23, and the total count is 23 on every page' '10, 3, 0; 23 distinct; total 23' "$(@($p2.Data.items).Count),$(@($p3.Data.items).Count),$(@($p4.Data.items).Count); distinct=$(@($seen | Select-Object -Unique).Count); totals=$($p2.Data.totalCount),$($p3.Data.totalCount),$($p4.Data.totalCount),$($p100.Data.totalCount); last=$(@($p3.Data.items)[-1].lastName)" ($p2.Status -eq 200 -and @($p2.Data.items).Count -eq 10 -and @($p3.Data.items).Count -eq 3 -and $p4.Status -eq 200 -and @($p4.Data.items).Count -eq 0 -and @($seen | Select-Object -Unique).Count -eq 23 -and $p2.Data.totalCount -eq 23 -and $p3.Data.totalCount -eq 23 -and $p4.Data.totalCount -eq 23 -and @($p100.Data.items).Count -eq 23 -and @($p3.Data.items)[-1].lastName -ceq 'Lastname23')
        $badQ = [ordered]@{ 'page 0' = 'pageNumber=0'; 'page size 0' = 'pageSize=0'; 'page size 101' = 'pageSize=101'; 'search 101' = "search=$(Rep 's' 101)"; 'sort injection' = 'sortBy=name;DROP'; 'ticket 0' = 'ticketId=0'; 'ticket -3' = 'ticketId=-3' }
        $badRes = foreach ($k in $badQ.Keys) { "$k=$((Page 'Attendee/GetAttendees' $ev.G $badQ[$k] $adminToken).Status)/$((Page 'CheckIn/GetCheckIns' $ev.G $badQ[$k] $adminToken).Status)" }
        $noEvent = Api 'GET' 'Attendee/GetAttendees' '' $null $adminToken; $noEvent2 = Api 'GET' 'CheckIn/GetCheckIns' 'eventId=0' $null $adminToken
        Add-Case 'List validation on both lists: page 0, page size 0 and 101, a search over 100 characters, a sortBy with a semicolon and a ticketId of 0 or below are 400; a missing eventId and eventId 0 are 400 Event is required.' '400 x14; 400 Event is required. x2' "$($badRes -join ' '); $(VS $noEvent) | $(VS $noEvent2)" (@($badRes | Where-Object { $_ -notlike '*=400/400' }).Count -eq 0 -and (V $noEvent 'Event is required.') -and (V $noEvent2 'Event is required.'))
        $unk = Page 'Attendee/GetAttendees' $ev.G 'sortBy=nonsense' $adminToken
        $sTicket = Page 'Attendee/GetAttendees' $ev.G 'sortBy=ticket&pageSize=100' $adminToken; $sEmail = Page 'Attendee/GetAttendees' $ev.G 'sortBy=email&pageSize=100' $adminToken
        $sNameD = Page 'Attendee/GetAttendees' $ev.G 'sortBy=name&sortDescending=true&pageSize=100' $adminToken; $sNameA = Page 'Attendee/GetAttendees' $ev.G 'sortBy=name&sortDescending=false&pageSize=100' $adminToken
        $sChkA = Page 'Attendee/GetAttendees' $ev.G 'sortBy=checkedInAt&pageSize=100' $adminToken; $sChkD = Page 'Attendee/GetAttendees' $ev.G 'sortBy=checkedInAt&sortDescending=true&pageSize=100' $adminToken
        $tkNames = @($sTicket.Data.items | ForEach-Object { $_.ticketName })
        $emails = @($sEmail.Data.items | Where-Object { $_.email } | ForEach-Object { $_.email })
        Add-Case 'Sort: an unknown sortBy falls back to the default order (200); sortBy=ticket groups by ticket name (11 free-ticket rows... in name order of the tickets); sortBy=email is ascending (no e-mail rows together); name ascending and descending are mirror orders; checkedInAt ascending lists the not checked-in first and descending the 5 checked-in first' '200; ticket order; email order; mirror; checkedInAt order' "unknown=$($unk.Status) first=$(@($unk.Data.items)[0].lastName); tickets=$(($tkNames | Select-Object -Unique) -join '/'); emailSorted=$((($emails -join ',') -eq (($emails | Sort-Object { $_.ToLowerInvariant() }) -join ','))); mirror=$(((@($sNameA.Data.items | ForEach-Object { $_.lastName })) -join ',') -eq ((@($sNameD.Data.items | ForEach-Object { $_.lastName }))[-1..-23] -join ',')); chkAsc first=$(@($sChkA.Data.items)[0].checkedInAt) chkDesc first set=$($null -ne @($sChkD.Data.items)[0].checkedInAt)" ($unk.Status -eq 200 -and @($unk.Data.items)[0].lastName -ceq 'Lastname01' -and (($tkNames | Select-Object -Unique) -join '/') -eq "E2E TT 01 $tag/E2E TT 02 $tag" -and $tkNames[0] -eq "E2E TT 01 $tag" -and $tkNames[-1] -eq "E2E TT 02 $tag" -and ($emails -join ',') -eq (($emails | Sort-Object { $_.ToLowerInvariant() }) -join ',') -and ((@($sNameA.Data.items | ForEach-Object { $_.lastName })) -join ',') -eq ((@($sNameD.Data.items | ForEach-Object { $_.lastName }))[-1..-23] -join ',') -and $null -eq @($sChkA.Data.items)[0].checkedInAt -and $null -ne @($sChkD.Data.items)[0].checkedInAt -and @($sChkD.Data.items | Where-Object { $null -ne $_.checkedInAt }).Count -eq 5)
        function Cnt-Of([string]$path, [string]$q) { return (Page $path $ev.G $q $adminToken).Data.totalCount }
        $f = [ordered]@{ 'checkedIn=true' = 5; 'checkedIn=false' = 18; "ticketId=$($t.g1)" = 12; "ticketId=$($t.g2)" = 11; 'isPaid=true' = 12; 'isPaid=false' = 11; 'checkedIn=false&isPaid=true' = 9; "checkedIn=true&ticketId=$($t.g1)" = 3; 'search=Ann' = 12; 'search=bob' = 11; 'search=Lastname1' = 10; 'search=g1.' = 1; "search=G$tag" = 23; "search=G${tag}0" = 9; 'search=Lastname1&checkedIn=false' = 10; 'search=nobody' = 0 }
        $fa = foreach ($k in $f.Keys) { "$k=$(Cnt-Of 'Attendee/GetAttendees' $k)/$(Cnt-Of 'CheckIn/GetCheckIns' $k)" }
        $fbad = @($f.Keys | Where-Object { (Cnt-Of 'Attendee/GetAttendees' $_) -ne $f[$_] -or (Cnt-Of 'CheckIn/GetCheckIns' $_) -ne $f[$_] })
        Add-Case 'Filters and search, identical on GetAttendees and GetCheckIns: checkedIn true 5 / false 18; ticket filter 12 and 11; isPaid true 12 / false 11; combinations (not checked in + paid 9, checked in + paid ticket 3, search + status 10); search is a PREFIX of first name, last name, e-mail or code in any letter case (Ann 12, bob 11, Lastname1 10, g1. 1, the code prefix 23 and 9) and a non-match is 0' 'every count as listed on both lists' "$($fa -join ' ') mismatches=[$($fbad -join ', ')]" ($fbad.Count -eq 0)
        $contains = Page 'Attendee/GetAttendees' $ev.G 'search=ame' $adminToken
        Add-Case 'Search is a prefix, not a contains: "ame" (inside Lastname) finds nothing' '0 rows' "total=$($contains.Data.totalCount)" ($contains.Status -eq 200 -and $contains.Data.totalCount -eq 0)
        $other = Page 'Attendee/GetAttendees' $ev.G "ticketId=$($t.a1)" $adminToken
        Add-Case 'A ticket filter naming a ticket of ANOTHER event is not an error and shows nothing of it: 200 with 0 rows (or 404), never rows of the other event' '200 0 rows or 404' "$($other.Status) total=$($other.Data.totalCount)" (($other.Status -eq 200 -and $other.Data.totalCount -eq 0) -or $other.Status -eq 404)
        $a = Page 'Attendee/GetAttendees' $ev.A 'pageSize=100' $adminToken; $c = Page 'CheckIn/GetCheckIns' $ev.A 'pageSize=100' $adminToken
        $aIds = Ids $a
        Add-Case 'Event A lists its attendees only: the attendee of a CANCELLED booking is not listed, the participant booking attendee is (source 1), no attendee of event B or of organisation B appears, and GetCheckIns returns the same rows as GetAttendees' 'no cancelled; participant row; no foreign rows; lists equal' "total=$($a.Data.totalCount) cancelledListed=$($aIds -contains $cAtt) participantListed=$($aIds -contains $pAtt) foreign=$(@($aIds | Where-Object { $_ -in @($g1Other, $dAtt) }).Count) equal=$((@(Ids $a) -join ',') -eq (@(Ids $c) -join ','))" ($aIds -notcontains $cAtt -and $aIds -contains $pAtt -and @($aIds | Where-Object { $_ -in @($g1Other, $dAtt) }).Count -eq 0 -and (@(Ids $a) -join ',') -eq (@(Ids $c) -join ',') -and $a.Data.totalCount -eq @($aIds).Count -and @($a.Data.items | Where-Object { $_.id -eq $pAtt })[0].source -eq 1)
        $dl = Page 'Attendee/GetAttendees' $ev.X '' $adminToken; $ul = Api 'GET' 'Attendee/GetAttendees' 'eventId=999999999' $null $adminToken
        Add-Case 'Lists of a deleted event and an unknown event are 404 No record found.' '404 x2' "$(S $dl) | $(S $ul) | check-in $((Page 'CheckIn/GetCheckIns' $ev.X '' $adminToken).Status)" ((E $dl 404 'No record found.') -and (E $ul 404 'No record found.') -and (Page 'CheckIn/GetCheckIns' $ev.X '' $adminToken).Status -eq 404)
    }
    catch { Add-Case 'Lists: paging, sort, search, filters (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region BADGES: people, templates (system and own), background images, the printable document and the preview
    try
    {
        $attA = Cnt "SELECT COUNT(*) FROM Event.Attendee AS a INNER JOIN Event.Booking AS b ON b.Id = a.BookingId WHERE a.EventId = $($ev.A) AND b.Status <> 3"
        $pe = Page 'Badge/GetBadgePeople' $ev.A 'pageSize=100' $adminToken
        $keys = @($pe.Data.items | ForEach-Object { $_.key }); $sp1 = @($pe.Data.items | Where-Object { $_.role -eq 'Speaker' })
        Add-Case 'GetBadgePeople: 200 with the BadgePeoplePage (eventName, isCompleted, items, totalCount); the people are the attendees of the event (key A{id}, role Participant, with e-mail; the attendee of a CANCELLED booking is not one) plus its speakers (key S{id}, role Speaker, with the speaker own e-mail (defect D21, script 671 (former 641)); the deleted speaker is not one); nobody of event B or of another organisation' '200; attendees + 1 speaker; keys A / S' "$($pe.Status) event=$($pe.Data.eventName) total=$($pe.Data.totalCount) attendees=$attA speakers=$(@($sp1).Count) first=$((@($pe.Data.items)[0] | ConvertTo-Json -Compress)) speakerRow=$(($sp1[0] | ConvertTo-Json -Compress)) cancelled=$($keys -contains "A$cAtt") goneSpeaker=$($keys -contains "S$spkGone") foreign=$(@($keys | Where-Object { $_ -in @("A$g1Other", "A$dAtt", "S$spkB") }).Count)" ($pe.Status -eq 200 -and $pe.Data.eventName -eq "$prefix A" -and $pe.Data.isCompleted -eq $false -and $pe.Data.totalCount -eq ($attA + 1) -and @($sp1).Count -eq 1 -and $sp1[0].key -ceq "S$spk" -and $sp1[0].name -ceq 'Sam Speaker' -and $sp1[0].email -ceq "speaker.$tag@e2e.catholicconnect.local" -and $keys -contains "A$pAtt" -and @($pe.Data.items | Where-Object { $_.role -eq 'Participant' -and $_.key -notmatch '^A\d+$' }).Count -eq 0 -and $keys -notcontains "A$cAtt" -and $keys -notcontains "S$spkGone" -and @($keys | Where-Object { $_ -in @("A$g1Other", "A$dAtt", "S$spkB") }).Count -eq 0 -and (@($pe.Data.items | Where-Object { $_.key -eq "A$a1Id" })[0].email -eq 'maria@example.org'))
        $r1 = Page 'Badge/GetBadgePeople' $ev.A 'role=1&pageSize=100' $adminToken; $r2 = Page 'Badge/GetBadgePeople' $ev.A 'role=2&pageSize=100' $adminToken; $r0 = Page 'Badge/GetBadgePeople' $ev.A 'role=0&pageSize=100' $adminToken
        $r3 = Page 'Badge/GetBadgePeople' $ev.A 'role=3' $adminToken; $rn = Page 'Badge/GetBadgePeople' $ev.A 'role=-1' $adminToken
        Add-Case 'Role filter: 1 = participants only (attendees), 2 = speakers only (1), 0 = all; role 3 and -1 are 400 Role must be 0, 1 or 2.' "attendees $attA; 1; all $($attA + 1); 400 x2" "$($r1.Data.totalCount); $($r2.Data.totalCount); $($r0.Data.totalCount); $(VS $r3) | $(VS $rn)" ($r1.Data.totalCount -eq $attA -and $r2.Data.totalCount -eq 1 -and $r0.Data.totalCount -eq ($attA + 1) -and (V $r3 'Role must be 0, 1 or 2.') -and (V $rn 'Role must be 0, 1 or 2.'))
        $s1 = Page 'Badge/GetBadgePeople' $ev.A 'search=speak' $adminToken; $s2 = Page 'Badge/GetBadgePeople' $ev.A 'search=Mar&role=1' $adminToken; $s3 = Page 'Badge/GetBadgePeople' $ev.A 'search=ker' $adminToken; $so = Page 'Badge/GetBadgePeople' $ev.A 'sortBy=role&pageSize=100' $adminToken
        $pg1 = Page 'Badge/GetBadgePeople' $ev.A 'pageSize=5&pageNumber=1' $adminToken; $pg2 = Page 'Badge/GetBadgePeople' $ev.A 'pageSize=5&pageNumber=2' $adminToken
        $bp = Page 'Badge/GetBadgePeople' $ev.G 'pageSize=10&pageNumber=3' $adminToken
        Add-Case 'People search (prefix of first or last name, any letter case: "speak" finds the speaker (not the deleted speaker, not event B''s), "Mar" the attendee Maria, "ker" inside Speaker finds nothing), sort by role, paging (pages of 5 are 5 rows and the total is the same; event G: page 3 of 10 holds 3 of its 23)' 'search 1 / 1 / 0; role sort; paging' "$(@($s1.Data.items)[0].name) ($($s1.Data.totalCount)) / $(@($s2.Data.items)[0].name) ($($s2.Data.totalCount): $((@($s2.Data.items | ForEach-Object { $_.name })) -join ',')) / $($s3.Data.totalCount); sort=$(@($so.Data.items | ForEach-Object { $_.role } | Select-Object -Unique) -join ','); pages=$(@($pg1.Data.items).Count),$(@($pg2.Data.items).Count) totals=$($pg1.Data.totalCount),$($pg2.Data.totalCount); G page3=$(@($bp.Data.items).Count) of $($bp.Data.totalCount)" ($s1.Data.totalCount -eq 1 -and @($s1.Data.items)[0].name -ceq 'Sam Speaker' -and $s2.Data.totalCount -eq 1 -and @($s2.Data.items)[0].name -like 'Maria*' -and $s3.Data.totalCount -eq 0 -and (@($so.Data.items | ForEach-Object { $_.role } | Select-Object -Unique) -join ',') -eq 'Participant,Speaker' -and @($pg1.Data.items).Count -eq 5 -and @($pg2.Data.items).Count -eq 5 -and $pg1.Data.totalCount -eq $pg2.Data.totalCount -and @($bp.Data.items).Count -eq 3 -and $bp.Data.totalCount -eq 23)
        $pbad = foreach ($q in 'pageNumber=0', 'pageSize=0', 'pageSize=101', "search=$(Rep 's' 101)") { "$q=$((Page 'Badge/GetBadgePeople' $ev.A $q $adminToken).Status)" }
        $pn = Api 'GET' 'Badge/GetBadgePeople' '' $null $adminToken; $pd = Page 'Badge/GetBadgePeople' $ev.X '' $adminToken; $pb = Page 'Badge/GetBadgePeople' $ev.D '' $adminToken
        Add-Case 'People list validation: page 0, page size 0 and 101 and a search over 100 characters are 400; a missing eventId is 400 Event is required.; a deleted event and an event of ANOTHER organisation are 404' '400 x4; 400; 404 x2' "$(($pbad | ForEach-Object { $_.Substring($_.Length - 3) }) -join ' '); $(VS $pn) | $($pd.Status) | $($pb.Status)" (@($pbad | Where-Object { $_ -notlike '*=400' }).Count -eq 0 -and (V $pn 'Event is required.') -and (E $pd 404 'No record found.') -and (E $pb 404 'No record found.'))

        # templates: the system ones first
        $tl = Api 'GET' 'Badge/GetBadgeTemplates' "eventId=$($ev.A)" $null $adminToken
        $items = @($tl.Data.items)
        Add-Case 'GetBadgeTemplates: 200 with the event name, isCompleted false and the items: the two SYSTEM templates first (Classic, Simple; isSystem true, plain centred text with placeholders, colour, size, alignment 2, hasBackground false), then the event''s own by title' '200; system templates 1 and 2 first' "$($tl.Status) event=$($tl.Data.eventName) items=$(($items | ForEach-Object { "$($_.id):$($_.title):$($_.isSystem):$($_.fontSize):$($_.alignment)" }) -join ', ')" ($tl.Status -eq 200 -and $tl.Data.eventName -eq "$prefix A" -and $items.Count -ge 2 -and $items[0].id -eq $sysIds[0] -and $items[1].id -eq $sysIds[1] -and $items[0].title -ceq 'Classic' -and $items[1].title -ceq 'Simple' -and $items[0].isSystem -eq $true -and $items[0].alignment -eq 2 -and $items[0].hasBackground -eq $false -and $items[0].bodyText -like '*[[]NAME]*' -and $items[0].textColor -match '^#[0-9A-Fa-f]{6}$')

        $tp = Tpl $ev.A 'Welcome Badge' "[NAME]`n[EVENTNAME]" '#1A2B3C' 24 2
        $t1 = SaveTpl $ev.A $tp $adminToken; $t1Id = [int]$t1.Data
        $trow = Get-Scalar "SELECT CAST(EventId AS varchar(12)) + '|' + Title + '|' + REPLACE(BodyText, CHAR(10), '~') + '|' + TextColor + '|' + CAST(FontSize AS varchar(3)) + '|' + CAST(Alignment AS varchar(3)) + '|' + ISNULL(BackgroundFile, 'NULL') + '|' + CAST(IsSystem AS varchar(3)) + '|' + CAST(CreatedBy AS varchar(12)) FROM Event.BadgeTemplate WHERE Id = $t1Id"
        Add-Case 'SaveBadgeTemplate (multipart, no image): 201 Saved successfully. with the new id; the row belongs to the query event, is not a system template, keeps the text with its line break, colour, size and alignment, has no background, CreatedBy = the token user' '201 Saved successfully.; row' "$(S $t1); $trow" ($t1.Status -eq 201 -and $t1.Message -ceq 'Saved successfully.' -and $t1Id -gt 0 -and $trow -ceq "$($ev.A)|Welcome Badge|[NAME]~[EVENTNAME]|#1A2B3C|24|2|NULL|0|$($uid.admin)")
        $g = Api 'GET' 'Badge/GetBadgeTemplateById' "eventId=$($ev.A)&id=$t1Id" $null $adminToken
        Add-Case 'GetBadgeTemplateById returns the template fields (id, title, isSystem false, bodyText, textColor, fontSize, alignment, hasBackground false)' '200 fields' "$($g.Status) $($g.Data | ConvertTo-Json -Compress)" ($g.Status -eq 200 -and $g.Data.id -eq $t1Id -and $g.Data.title -ceq 'Welcome Badge' -and $g.Data.isSystem -eq $false -and $g.Data.textColor -ceq '#1A2B3C' -and $g.Data.fontSize -eq 24 -and $g.Data.alignment -eq 2 -and $g.Data.hasBackground -eq $false)
        $filesNow = Badge-Files
        $ti = SaveTpl $ev.A (Tpl $ev.A 'With Image' '[NAME]' '#000000' 20 1 $png 'back.png') $adminToken; $tiId = [int]$ti.Data
        $tj = SaveTpl $ev.A (Tpl $ev.A 'With Jpeg' '[NAME]' '#000000' 20 3 $jpg 'back.JPEG') $adminToken; $tjId = [int]$tj.Data
        $bgFile = Get-Scalar "SELECT BackgroundFile FROM Event.BadgeTemplate WHERE Id = $tiId"
        $img = Api 'GET' 'Badge/GetBadgeTemplateImage' "eventId=$($ev.A)&id=$tiId" $null $adminToken; $imgJ = Api 'GET' 'Badge/GetBadgeTemplateImage' "eventId=$($ev.A)&id=$tjId" $null $adminToken
        Add-Case 'A background image (PNG, and a JPEG named .JPEG): 201; stored under Doc_BasePath\Events\Badges with a server-chosen name (never the client name), hasBackground true; GetBadgeTemplateImage returns the same bytes as image/png and image/jpeg' '201 x2; 2 files; same bytes' "$($ti.Status) $($tj.Status) file=$bgFile files+$((Badge-Files) - $filesNow); $($img.Status) $($img.ContentType) $($img.Bytes.Length) | $($imgJ.Status) $($imgJ.ContentType) $($imgJ.Bytes.Length)" ($ti.Status -eq 201 -and $tj.Status -eq 201 -and $bgFile -and $bgFile -ne 'back.png' -and ((Badge-Files) - $filesNow) -eq 2 -and (Test-Path (Join-Path $BadgeDir $bgFile)) -and $img.Status -eq 200 -and $img.ContentType -eq 'image/png' -and [Convert]::ToBase64String($img.Bytes) -eq [Convert]::ToBase64String($png) -and $imgJ.Status -eq 200 -and $imgJ.ContentType -eq 'image/jpeg' -and [Convert]::ToBase64String($imgJ.Bytes) -eq [Convert]::ToBase64String($jpg) -and (Api 'GET' 'Badge/GetBadgeTemplateById' "eventId=$($ev.A)&id=$tiId" $null $adminToken).Data.hasBackground -eq $true)
        $noImg = Api 'GET' 'Badge/GetBadgeTemplateImage' "eventId=$($ev.A)&id=$t1Id" $null $adminToken; $sysImg = Api 'GET' 'Badge/GetBadgeTemplateImage' "eventId=$($ev.A)&id=$($sysIds[0])" $null $adminToken
        Add-Case 'The image of a template without a background and of a system template is 404 No record found.' '404 x2' "$(S $noImg) | $(S $sysImg)" ((E $noImg 404 'No record found.') -and (E $sysImg 404 'No record found.'))

        $dup1 = SaveTpl $ev.A (Tpl $ev.A 'Welcome Badge' 'x' '#000000' 20 2) $adminToken; $dup2 = SaveTpl $ev.A (Tpl $ev.A 'WELCOME BADGE' 'x' '#000000' 20 2) $adminToken; $dup3 = SaveTpl $ev.A (Tpl $ev.A '  Welcome Badge  ' 'x' '#000000' 20 2) $adminToken
        $dupS = SaveTpl $ev.A (Tpl $ev.A 'classic' 'x' '#000000' 20 2) $adminToken; $other = SaveTpl $ev.B (Tpl $ev.B 'Welcome Badge' 'x' '#000000' 20 2) $adminToken; $otherId = [int]$other.Data
        $dm = 'A badge template with this title already exists for this event.'
        Add-Case 'Duplicate title (exact, other letter case, padded, and the title of a SYSTEM template) is 409 A badge template with this title already exists for this event. and writes nothing; the same title in ANOTHER event is allowed (201)' '409 x4; rows 1; 201' "$(S $dup1) | $(S $dup2) | $(S $dup3) | $(S $dupS); rows=$(Cnt "SELECT COUNT(*) FROM Event.BadgeTemplate WHERE EventId = $($ev.A) AND Title LIKE '%elcome%adge%'"); other event $($other.Status)" ((E $dup1 409 $dm) -and (E $dup2 409 $dm) -and (E $dup3 409 $dm) -and (E $dupS 409 $dm) -and (Cnt "SELECT COUNT(*) FROM Event.BadgeTemplate WHERE EventId = $($ev.A) AND Title LIKE '%elcome%adge%'") -eq 1 -and $other.Status -eq 201)
        $tm1 = SaveTpl $ev.A (Tpl $ev.A '' 'x' '#000000' 20 2) $adminToken; $tm2 = SaveTpl $ev.A (Tpl $ev.A (Rep 't' 101) 'x' '#000000' 20 2) $adminToken; $tm3 = SaveTpl $ev.A (Tpl $ev.A (Rep 't' 100) 'x' '#000000' 20 2) $adminToken
        $bm1 = SaveTpl $ev.A (Tpl $ev.A 'Body Empty' '   ' '#000000' 20 2) $adminToken; $bm2 = SaveTpl $ev.A (Tpl $ev.A 'Body 501' (Rep 'b' 501) '#000000' 20 2) $adminToken; $bm3 = SaveTpl $ev.A (Tpl $ev.A 'Body 500' (Rep 'b' 500) '#000000' 20 2) $adminToken
        $tmsg = 'Template title is required and must be at most 100 characters.'; $bmsg = 'Badge text is required and must be at most 500 characters.'
        Add-Case 'Title and text boundaries: an empty title and 101 characters are 400 (101: Template title is required and must be at most 100 characters.); 100 characters is 201; a blank text and 501 characters are 400 (501: Badge text is required and must be at most 500 characters.); 500 characters is 201' '400 x2; 201; 400 x2; 201' "$(VS $tm1) | $(VS $tm2) | $($tm3.Status) | $(VS $bm1) | $(VS $bm2) | $($bm3.Status)" ($tm1.Status -eq 400 -and (V $tm2 $tmsg) -and $tm3.Status -eq 201 -and $bm1.Status -eq 400 -and (V $bm2 $bmsg) -and $bm3.Status -eq 201)
        Add-Case 'An EMPTY title and a BLANK text carry the catalog messages (API-CONTRACT: Template title is required and must be at most 100 characters. / Badge text is required and must be at most 500 characters.), not the framework text (the form parts are bound as required strings, so an empty or whitespace-only part never reaches the validator)' 'the two catalog messages' "title: $(VS $tm1) | text: $(VS $bm1)" ((V $tm1 $tmsg) -and (V $bm1 $bmsg))
        $cl = foreach ($c in 'red', '#12345', '#GGGGGG', '1A2B3C', '#1A2B3C4') { "$c=$((SaveTpl $ev.A (Tpl $ev.A "Color $c" 'x' $c 20 2) $adminToken).Status)" }
        $cok = SaveTpl $ev.A (Tpl $ev.A 'Color Lower' 'x' '#abcdef' 20 2) $adminToken
        $fs = foreach ($s in 11, 49, 0, -3) { "$s=$((SaveTpl $ev.A (Tpl $ev.A "Size $s" 'x' '#000000' $s 2) $adminToken).Status)" }
        $fsNaN = SaveTpl $ev.A (Tpl $ev.A 'Size Text' 'x' '#000000' 'big' 2) $adminToken
        $fs12 = SaveTpl $ev.A (Tpl $ev.A 'Size 12' 'x' '#000000' 12 2) $adminToken; $fs48 = SaveTpl $ev.A (Tpl $ev.A 'Size 48' 'x' '#000000' 48 2) $adminToken
        $al = foreach ($a in 0, 4, -1) { "$a=$((SaveTpl $ev.A (Tpl $ev.A "Align $a" 'x' '#000000' 20 $a) $adminToken).Status)" }
        $al1 = SaveTpl $ev.A (Tpl $ev.A 'Align 1' 'x' '#000000' 20 1) $adminToken; $al3 = SaveTpl $ev.A (Tpl $ev.A 'Align 3' 'x' '#000000' 20 3) $adminToken
        Add-Case 'Format rules: colours red, #12345, #GGGGGG, 1A2B3C and #1A2B3C4 are 400 (#abcdef is 201); font sizes 11, 49, 0, -3 and the text "big" are 400 (12 and 48 are 201); alignments 0, 4, -1 are 400 (1 and 3 are 201); a rejected template writes nothing' '400 x5 + 201; 400 x5 + 201 x2; 400 x3 + 201 x2' "$($cl -join ' ') lower=$($cok.Status); $($fs -join ' ') text=$($fsNaN.Status) 12=$($fs12.Status) 48=$($fs48.Status); $($al -join ' ') 1=$($al1.Status) 3=$($al3.Status)" (@($cl | Where-Object { $_ -notlike '*=400' }).Count -eq 0 -and $cok.Status -eq 201 -and @($fs | Where-Object { $_ -notlike '*=400' }).Count -eq 0 -and $fsNaN.Status -eq 400 -and $fs12.Status -eq 201 -and $fs48.Status -eq 201 -and @($al | Where-Object { $_ -notlike '*=400' }).Count -eq 0 -and $al1.Status -eq 201 -and $al3.Status -eq 201 -and (V (SaveTpl $ev.A (Tpl $ev.A 'Color Msg' 'x' 'red' 20 2) $adminToken) 'Text color must be a color like #1a2b3c.') -and (V (SaveTpl $ev.A (Tpl $ev.A 'Size Msg' 'x' '#000000' 11 2) $adminToken) 'Font size must be between 12 and 48.') -and (V (SaveTpl $ev.A (Tpl $ev.A 'Align Msg' 'x' '#000000' 20 4) $adminToken) 'Alignment must be left, center or right.') -and (Cnt "SELECT COUNT(*) FROM Event.BadgeTemplate WHERE EventId = $($ev.A) AND (Title LIKE 'Color red%' OR Title LIKE 'Size 11%' OR Title LIKE 'Align 4%')") -eq 0)
        $txt = [Text.Encoding]::ASCII.GetBytes('this is not an image')
        $im1 = SaveTpl $ev.A (Tpl $ev.A 'Img Fake' 'x' '#000000' 20 2 $txt 'fake.png') $adminToken; $im2 = SaveTpl $ev.A (Tpl $ev.A 'Img Gif' 'x' '#000000' 20 2 $png 'a.gif') $adminToken; $im3 = SaveTpl $ev.A (Tpl $ev.A 'Img Big' 'x' '#000000' 20 2 (Sized-Png 1048577) 'big.png') $adminToken
        $im4 = SaveTpl $ev.A (Tpl $ev.A 'Img Name' 'x' '#000000' 20 2 $png ((Rep 'n' 97) + '.png')) $adminToken; $im5 = SaveTpl $ev.A (Tpl $ev.A 'Img Mismatch' 'x' '#000000' 20 2 $jpg 'jpegbytes.png') $adminToken
        $im6 = SaveTpl $ev.A (Tpl $ev.A 'Img One MB' 'x' '#000000' 20 2 (Sized-Png 1048576) 'onemb.png') $adminToken
        Add-Case 'Background image refusals (400, nothing stored): text bytes named .png, a .gif name and JPEG bytes named .png are 400 The background image must be a PNG or JPEG image.; 1 MB + 1 byte is 400 The background image must be at most 1 MB.; a 101-character file name is 400 The file name must be at most 100 characters.; exactly 1 MB (1,048,576 bytes) is 201' '400 x5; 201' "$(VS $im1) | $(VS $im2) | $(VS $im5) | $(VS $im3) | $(VS $im4) | $($im6.Status); rows=$(Cnt "SELECT COUNT(*) FROM Event.BadgeTemplate WHERE EventId = $($ev.A) AND Title LIKE 'Img %' AND Title <> 'Img One MB'")" ((V $im1 'The background image must be a PNG or JPEG image.') -and (V $im2 'The background image must be a PNG or JPEG image.') -and (V $im5 'The background image must be a PNG or JPEG image.') -and (V $im3 'The background image must be at most 1 MB.') -and (V $im4 'The file name must be at most 100 characters.') -and $im6.Status -eq 201 -and (Cnt "SELECT COUNT(*) FROM Event.BadgeTemplate WHERE EventId = $($ev.A) AND Title LIKE 'Img %' AND Title <> 'Img One MB'") -eq 0)
        $none = SaveTpl $ev.A (New-Multipart @(@{ Part = 'noise'; Value = 'x' })) $adminToken
        Add-Case 'A multipart with none of the template parts is 400 (title, text, colour, size and alignment are all required)' '400' (VS $none) ($none.Status -eq 400)
        $trustT = SaveTpl $ev.A (New-Multipart @(@{ Part = 'title'; Value = 'Trust Template' }, @{ Part = 'bodyText'; Value = 'x' }, @{ Part = 'textColor'; Value = '#000000' }, @{ Part = 'fontSize'; Value = '20' }, @{ Part = 'alignment'; Value = '2' }, @{ Part = 'isSystem'; Value = 'true' }, @{ Part = 'createdBy'; Value = '999999' }, @{ Part = 'eventId'; Value = "$($ev.B)" }, @{ Part = 'backgroundFile'; Value = 'hack.png' })) $adminToken
        $trustRow = Get-Scalar "SELECT CAST(EventId AS varchar(12)) + '|' + CAST(IsSystem AS varchar(3)) + '|' + CAST(CreatedBy AS varchar(12)) + '|' + ISNULL(BackgroundFile, 'NULL') FROM Event.BadgeTemplate WHERE Id = $([int]$trustT.Data)"
        Add-Case 'The client cannot make a system template, set the audit user, the event or the background file name: extra parts isSystem, createdBy, eventId and backgroundFile are ignored (201; the row is the query event''s own template, CreatedBy = the token user, no background)' '201; A|0|admin|NULL' "$($trustT.Status) $trustRow" ($trustT.Status -eq 201 -and $trustRow -ceq "$($ev.A)|0|$($uid.admin)|NULL")

        $gs = Api 'GET' 'Badge/GetBadgeTemplateById' "eventId=$($ev.A)&id=$($sysIds[0])" $null $adminToken; $gsB = Api 'GET' 'Badge/GetBadgeTemplateById' "eventId=$($ev.B)&id=$($sysIds[1])" $null $adminToken
        $gx = Api 'GET' 'Badge/GetBadgeTemplateById' "eventId=$($ev.A)&id=$otherId" $null $adminToken; $gu = Api 'GET' 'Badge/GetBadgeTemplateById' "eventId=$($ev.A)&id=999999999" $null $adminToken
        $gd = Api 'GET' 'Badge/GetBadgeTemplateById' "eventId=$($ev.X)&id=$($sysIds[0])" $null $adminToken
        Add-Case 'GetBadgeTemplateById: a system template is readable from any event (200); a template of ANOTHER event of the organisation, an unknown template and a template read through a deleted event are 404 No record found.' '200 x2; 404 x3' "$($gs.Status) $($gsB.Status) | $(S $gx) | $(S $gu) | $(S $gd)" ($gs.Status -eq 200 -and $gs.Data.isSystem -eq $true -and $gsB.Status -eq 200 -and (E $gx 404 'No record found.') -and (E $gu 404 'No record found.') -and (E $gd 404 'No record found.'))
        $gi0 = Api 'GET' 'Badge/GetBadgeTemplateById' "eventId=$($ev.A)&id=0" $null $adminToken; $gin = Api 'GET' 'Badge/GetBadgeTemplateById' "eventId=$($ev.A)&id=-1" $null $adminToken
        Add-Case 'GetBadgeTemplateById with id 0 or a negative id is not a template: 400 or 404, never data' '400/404 x2' "$($gi0.Status) | $($gin.Status)" ($gi0.Status -in 400, 404 -and $gin.Status -in 400, 404)

        $filesBeforeDel = Badge-Files
        $dl = Api 'DELETE' 'Badge/DeleteBadgeTemplate' "eventId=$($ev.A)&id=$tiId" $null $adminToken
        $dl2 = Api 'DELETE' 'Badge/DeleteBadgeTemplate' "eventId=$($ev.A)&id=$tiId" $null $adminToken
        Add-Case 'DeleteBadgeTemplate of an own template with an image: 200 Deleted successfully.; the row and its image file are gone (one file less on disk); a second delete is 404' '200 Deleted successfully.; file gone; 404' "$(S $dl); rows=$(Cnt "SELECT COUNT(*) FROM Event.BadgeTemplate WHERE Id = $tiId") file=$(Test-Path (Join-Path $BadgeDir $bgFile)) files $filesBeforeDel->$(Badge-Files); again $(S $dl2)" ($dl.Status -eq 200 -and $dl.Message -ceq 'Deleted successfully.' -and (Cnt "SELECT COUNT(*) FROM Event.BadgeTemplate WHERE Id = $tiId") -eq 0 -and -not (Test-Path (Join-Path $BadgeDir $bgFile)) -and (Badge-Files) -eq ($filesBeforeDel - 1) -and (E $dl2 404 'No record found.'))
        $ds1 = Api 'DELETE' 'Badge/DeleteBadgeTemplate' "eventId=$($ev.A)&id=$($sysIds[0])" $null $adminToken; $ds2 = Api 'DELETE' 'Badge/DeleteBadgeTemplate' "eventId=$($ev.A)&id=$($sysIds[1])" $null $adminToken
        $dx = Api 'DELETE' 'Badge/DeleteBadgeTemplate' "eventId=$($ev.A)&id=$otherId" $null $adminToken; $du = Api 'DELETE' 'Badge/DeleteBadgeTemplate' "eventId=$($ev.A)&id=999999999" $null $adminToken
        Add-Case 'The two system templates cannot be deleted: 409 A system badge template cannot be deleted. (rows stay); a template of ANOTHER event and an unknown template are 404 and the other event''s template stays' '409 x2; 404 x2' "$(S $ds1) | $(S $ds2) | $(S $dx) | $(S $du); system=$(Cnt "SELECT COUNT(*) FROM Event.BadgeTemplate WHERE IsSystem = 1 AND EventId IS NULL") other=$(Cnt "SELECT COUNT(*) FROM Event.BadgeTemplate WHERE Id = $otherId")" ((E $ds1 409 'A system badge template cannot be deleted.') -and (E $ds2 409 'A system badge template cannot be deleted.') -and (E $dx 404 'No record found.') -and (E $du 404 'No record found.') -and (Cnt "SELECT COUNT(*) FROM Event.BadgeTemplate WHERE IsSystem = 1 AND EventId IS NULL") -eq 2 -and (Cnt "SELECT COUNT(*) FROM Event.BadgeTemplate WHERE Id = $otherId") -eq 1)

        # printing: a template with every placeholder and an image, three people (two attendees with names that need encoding, a speaker)
        # The name rule now refuses markup characters, so the attendee is made with plain names and the HTML-looking names are written by SQL (old data can hold them): the badge must still encode them.
        $evilId = [int](Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a2 'Evil' 'Person' $null @((Ans $qShirt 'M'))) $adminToken).Data
        Invoke-Sql "UPDATE Event.Attendee SET FirstName = N'$(Q '<b>X</b>')', LastName = N'Tom & ' + NCHAR(34) + N'Jerry' + NCHAR(34) WHERE Id = $evilId" | Out-Null
        $tPrint = SaveTpl $ev.A (Tpl $ev.A 'Print Me' "[NAME] ([USERROLE])`n[EVENTNAME] at [LOCATION] - [NAME]" '#112233' 30 3 $png 'print.png') $adminToken; $tPrintId = [int]$tPrint.Data
        $pr = Invoke-Api 'POST' 'Badge' 'PrintBadges' '' @{ eventId = $ev.A; templateId = $tPrintId; keys = @("A$evilId", "A$a1Id", "S$spk") } $adminToken
        $html = $pr.Raw
        $badges = (BadgeCount $html)
        Add-Case 'PrintBadges: 200 text/html, ONE badge per person (3), every value HTML-encoded (<b>X</b> and Tom & "Jerry" appear as &lt;b&gt;X&lt;/b&gt; and Tom &amp; &quot;Jerry&quot;, never as markup), every placeholder occurrence replaced (NAME twice, USERROLE, EVENTNAME, LOCATION: no [..] left), roles Participant and Speaker, the template colour #112233, size 30pt, right alignment, the background as a data:image/png, A6 page, no script, a content security policy that allows no script' '200 text/html; 3 badges; encoded; replaced; style' "$($pr.Status) $($pr.ContentType) badges=$badges encoded=$($html.Contains('&lt;b&gt;X&lt;/b&gt;')) rawTag=$($html.Contains('<b>X')) amp=$($html.Contains('Tom &amp; &quot;Jerry&quot;')) placeholders=$(([regex]::Matches($html, '\[(NAME|EVENTNAME|LOCATION|USERROLE)\]')).Count) roles=$($html.Contains('Participant')),$($html.Contains('Speaker')) event=$($html.Contains($prefix + ' A')) location=$($html.Contains($locName)) color=$($html.Contains('#112233')) size=$($html.Contains('30pt')) right=$($html.Contains('text-align:right')) bg=$($html.Contains('data:image/png;base64,')) a6=$($html.Contains('size:A6')) script=$($html -match '<script') csp=$($html.Contains('Content-Security-Policy'))" ($pr.Status -eq 200 -and $pr.ContentType -eq 'text/html' -and $badges -eq 3 -and $html.Contains('&lt;b&gt;X&lt;/b&gt;') -and -not $html.Contains('<b>X') -and $html.Contains('Tom &amp; &quot;Jerry&quot;') -and ([regex]::Matches($html, '\[(NAME|EVENTNAME|LOCATION|USERROLE)\]')).Count -eq 0 -and $html.Contains('Participant') -and $html.Contains('Speaker') -and $html.Contains("$prefix A") -and $html.Contains($locName) -and $html.Contains('#112233') -and $html.Contains('30pt') -and $html.Contains('text-align:right') -and $html.Contains('data:image/png;base64,') -and $html.Contains('size:A6') -and $html -notmatch '<script' -and $html.Contains("default-src 'none'"))
        $prSys = Invoke-Api 'POST' 'Badge' 'PrintBadges' '' @{ eventId = $ev.A; templateId = $sysIds[0]; keys = @("A$a1Id") } $adminToken
        $mixed = Invoke-Api 'POST' 'Badge' 'PrintBadges' '' @{ eventId = $ev.A; templateId = $tPrintId; keys = @("A$a1Id", "A$g1Other", "A$dAtt", "S$spkB", "A999999999") } $adminToken
        $allBad = Invoke-Api 'POST' 'Badge' 'PrintBadges' '' @{ eventId = $ev.A; templateId = $tPrintId; keys = @("A$g1Other", "A$dAtt", "S$spkB") } $adminToken
        Add-Case 'People that are not of the event are skipped, never printed: a system template prints (200, 1 badge); a request that mixes one real attendee with an attendee of event B, of organisation B, a speaker of event B and an unknown id prints exactly ONE badge (the real one, no foreign name in the document); a request with only foreign people is 404 No record found.' '200; 1 badge; 1 badge; 404' "$($prSys.Status) badges=$(BadgeCount $prSys.Raw); mixed $($mixed.Status) badges=$(BadgeCount $mixed.Raw) foreign=$($mixed.Raw.Contains('Bee') -or $mixed.Raw.Contains('Dee') -or $mixed.Raw.Contains('Other Speaker')); all foreign $(S $allBad)" ($prSys.Status -eq 200 -and (BadgeCount $prSys.Raw) -eq 1 -and $mixed.Status -eq 200 -and (BadgeCount $mixed.Raw) -eq 1 -and -not ($mixed.Raw.Contains('Bee') -or $mixed.Raw.Contains('Dee') -or $mixed.Raw.Contains('Other Speaker')) -and (E $allBad 404 'No record found.'))
        $pcan = Invoke-Api 'POST' 'Badge' 'PrintBadges' '' @{ eventId = $ev.A; templateId = $tPrintId; keys = @("A$cAtt") } $adminToken
        $pgone = Invoke-Api 'POST' 'Badge' 'PrintBadges' '' @{ eventId = $ev.A; templateId = $tPrintId; keys = @("S$spkGone") } $adminToken
        Add-Case 'People that are not on the badge people list are not printable either: the attendee of a CANCELLED booking and a DELETED speaker are 404 No record found. when asked for by key (the people list never offers them)' '404 x2' "cancelled attendee: $(S $pcan) badges=$(BadgeCount $pcan.Raw) | deleted speaker: $(S $pgone) badges=$(BadgeCount $pgone.Raw)" ((E $pcan 404 'No record found.') -and (E $pgone 404 'No record found.'))
        $pt1 = Invoke-Api 'POST' 'Badge' 'PrintBadges' '' @{ eventId = $ev.A; templateId = $otherId; keys = @("A$a1Id") } $adminToken
        $pt2 = Invoke-Api 'POST' 'Badge' 'PrintBadges' '' @{ eventId = $ev.A; templateId = 999999999; keys = @("A$a1Id") } $adminToken
        $pt3 = Invoke-Api 'POST' 'Badge' 'PrintBadges' '' @{ eventId = $ev.X; templateId = $sysIds[0]; keys = @("A$a1Id") } $adminToken
        $pt4 = Invoke-Api 'POST' 'Badge' 'PrintBadges' '' @{ eventId = $ev.D; templateId = $sysIds[0]; keys = @("A$dAtt") } $adminToken
        Add-Case 'PrintBadges with a template of ANOTHER event, an unknown template, a deleted event and an event of ANOTHER organisation is 404 No record found. (JSON envelope, not a document)' '404 x4' "$(S $pt1) | $(S $pt2) | $(S $pt3) | $(S $pt4)" ((E $pt1 404 'No record found.') -and (E $pt2 404 'No record found.') -and (E $pt3 404 'No record found.') -and (E $pt4 404 'No record found.'))
        $k0 = Invoke-Api 'POST' 'Badge' 'PrintBadges' '' @{ eventId = $ev.A; templateId = $sysIds[0]; keys = @() } $adminToken
        $k201 = Invoke-Api 'POST' 'Badge' 'PrintBadges' '' @{ eventId = $ev.A; templateId = $sysIds[0]; keys = @(1..201 | ForEach-Object { "A$_" }) } $adminToken
        $kBad = foreach ($k in 'X1', 'A', 'A-1', 'a1', 'S1x', 'AA1', ' A1') { "$k=$((Invoke-Api 'POST' 'Badge' 'PrintBadges' '' @{ eventId = $ev.A; templateId = $sysIds[0]; keys = @($k) } $adminToken).Status)" }
        $kDup = Invoke-Api 'POST' 'Badge' 'PrintBadges' '' @{ eventId = $ev.A; templateId = $sysIds[0]; keys = @("A$a1Id", "A$a1Id") } $adminToken
        $kT0 = Invoke-Api 'POST' 'Badge' 'PrintBadges' '' @{ eventId = $ev.A; templateId = 0; keys = @("A$a1Id") } $adminToken
        $kE0 = Invoke-Api 'POST' 'Badge' 'PrintBadges' '' @{ eventId = 0; templateId = $sysIds[0]; keys = @("A$a1Id") } $adminToken
        $kEmpty = Invoke-Api 'POST' 'Badge' 'PrintBadges' '' '{}' $adminToken
        $kBadMsg = Invoke-Api 'POST' 'Badge' 'PrintBadges' '' @{ eventId = $ev.A; templateId = $sysIds[0]; keys = @('X1') } $adminToken
        Add-Case 'Print validation (400): no key and 201 keys are Select between 1 and 200 people to print.; keys X1, A, A-1, a1, S1x, AA1 and " A1" are Each badge key must be a letter a or s followed by a number.; the same key twice is A person is selected more than once.; template 0 is Template is required.; event 0 is Event is required.; an empty body is 400' '400 x14 with the messages' "$(VS $k0) | $(VS $k201) | $($kBad -join ' ') | $(VS $kDup) | $(VS $kT0) | $(VS $kE0) | $($kEmpty.Status)" ((V $k0 'Select between 1 and 200 people to print.') -and (V $k201 'Select between 1 and 200 people to print.') -and @($kBad | Where-Object { $_ -notlike '*=400' }).Count -eq 0 -and (V $kBadMsg 'Each badge key must be a letter a or s followed by a number.') -and (V $kDup 'A person is selected more than once.') -and (V $kT0 'Template is required.') -and (V $kE0 'Event is required.') -and $kEmpty.Status -eq 400)
        $gAll = @((Page 'Badge/GetBadgePeople' $ev.G 'pageSize=100' $adminToken).Data.items | ForEach-Object { $_.key })
        $pg = Invoke-Api 'POST' 'Badge' 'PrintBadges' '' @{ eventId = $ev.G; templateId = $sysIds[1]; keys = [object[]]$gAll } $adminToken
        $hKeys = @((Page 'Badge/GetBadgePeople' $ev.H 'pageSize=100&pageNumber=1' $adminToken).Data.items | ForEach-Object { $_.key }) + @((Page 'Badge/GetBadgePeople' $ev.H 'pageSize=100&pageNumber=2' $adminToken).Data.items | ForEach-Object { $_.key })
        $p200 = Invoke-Api 'POST' 'Badge' 'PrintBadges' '' @{ eventId = $ev.H; templateId = $sysIds[0]; keys = [object[]]$hKeys } $adminToken
        Add-Case 'Print volume: all 23 people of event G print as 23 badges; exactly 200 keys (the limit; event H has 500 imported attendees) print as 200 badges (200, one document)' '200; 23 badges; 200; 200 badges' "$($pg.Status) badges=$((BadgeCount $pg.Raw)) keys=$($gAll.Count); $($p200.Status) badges=$((BadgeCount $p200.Raw)) keys=$($hKeys.Count) bytes=$($p200.Bytes.Length)" ($pg.Status -eq 200 -and (BadgeCount $pg.Raw) -eq 23 -and $hKeys.Count -eq 200 -and $p200.Status -eq 200 -and (BadgeCount $p200.Raw) -eq 200)

        $pv = Api 'GET' 'Badge/PreviewBadge' "eventId=$($ev.A)&templateId=$tPrintId" $null $adminToken
        $pvSys = Api 'GET' 'Badge/PreviewBadge' "eventId=$($ev.B)&templateId=$($sysIds[1])" $null $adminToken
        Add-Case 'PreviewBadge: 200 text/html with ONE sample badge (Sample Person, role Participant, the real event name and location, the template colour, size, alignment and image, no script); a system template previews in any event' '200 text/html; 1 badge; sample values' "$($pv.Status) $($pv.ContentType) badges=$((BadgeCount $pv.Raw)) sample=$($pv.Raw.Contains('Sample Person')) role=$($pv.Raw.Contains('Participant')) event=$($pv.Raw.Contains($prefix + ' A')) location=$($pv.Raw.Contains($locName)) bg=$($pv.Raw.Contains('data:image/png')); system in B $($pvSys.Status) $($pvSys.Raw.Contains($prefix + ' B'))" ($pv.Status -eq 200 -and $pv.ContentType -eq 'text/html' -and (BadgeCount $pv.Raw) -eq 1 -and $pv.Raw.Contains('Sample Person') -and $pv.Raw.Contains('Participant') -and $pv.Raw.Contains("$prefix A") -and $pv.Raw.Contains($locName) -and $pv.Raw.Contains('#112233') -and $pv.Raw.Contains('data:image/png') -and $pv.Raw -notmatch '<script' -and $pvSys.Status -eq 200 -and $pvSys.Raw.Contains("$prefix B"))
        $pv1 = Api 'GET' 'Badge/PreviewBadge' "eventId=$($ev.A)&templateId=$otherId" $null $adminToken; $pv2 = Api 'GET' 'Badge/PreviewBadge' "eventId=$($ev.A)&templateId=999999999" $null $adminToken
        $pv3 = Api 'GET' 'Badge/PreviewBadge' "eventId=$($ev.X)&templateId=$($sysIds[0])" $null $adminToken; $pv4 = Api 'GET' 'Badge/PreviewBadge' "eventId=$($ev.D)&templateId=$($sysIds[0])" $null $adminToken
        $pv5 = Api 'GET' 'Badge/PreviewBadge' "eventId=$($ev.A)&templateId=0" $null $adminToken; $pv6 = Api 'GET' 'Badge/PreviewBadge' "eventId=0&templateId=$($sysIds[0])" $null $adminToken
        Add-Case 'PreviewBadge with a template of ANOTHER event, an unknown template, a deleted event and an event of ANOTHER organisation is 404 No record found.; template 0 and event 0 are 400 or 404 (never a document)' '404 x4; 400/404 x2' "$(S $pv1) | $(S $pv2) | $(S $pv3) | $(S $pv4) | $($pv5.Status) | $($pv6.Status)" ((E $pv1 404 'No record found.') -and (E $pv2 404 'No record found.') -and (E $pv3 404 'No record found.') -and (E $pv4 404 'No record found.') -and $pv5.Status -in 400, 404 -and $pv6.Status -in 400, 404 -and $pv5.ContentType -ne 'text/html' -and $pv6.ContentType -ne 'text/html')
    }
    catch { Add-Case 'Badges (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region COMPLETED EVENT LOCK (event C: data made while Planned, then the Completed status through the Event API); badges are not locked
    try
    {
        $cAttId = [int](Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.C)" (AttBody $t.c1 'Locked' 'One') $adminToken).Data
        $cAtt2Id = [int](Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.C)" (AttBody $t.c1 'Locked' 'Two') $adminToken).Data
        $cCode = Get-Scalar "SELECT AttendeeCode FROM Event.Attendee WHERE Id = $cAtt2Id"
        $null = Api 'PUT' 'CheckIn/CheckInAttendee' "eventId=$($ev.C)&id=$cAtt2Id" $null $adminToken
        $cTpl = [int](SaveTpl $ev.C (Tpl $ev.C 'Locked Template' '[NAME]' '#000000' 20 2 $png 'locked.png') $adminToken).Data
        $comp = Api 'PUT' 'Event/UpdateEventStatus' "id=$($ev.C)" @{ statusId = $completedStatusId } $adminToken
        $impC = New-Xlsx @(, @('Ticket', 'First Name', 'Last Name', 'Email') + @(, @("E2E TT 01 $tag", 'Late', 'Import', $null)))
        $snapC = Snap; $fC = Badge-Files
        $emc = 'This event is completed and cannot be changed.'
        $lock = [ordered]@{
            'SaveAttendee'    = (Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.C)" (AttBody $t.c1 'New' 'InCompleted') $adminToken)
            'UpdateAttendee'  = (Api 'PUT' 'Attendee/UpdateAttendee' "eventId=$($ev.C)&id=$cAttId" (UpdBody 'Changed' 'Name') $adminToken)
            'DeleteAttendee'  = (Api 'DELETE' 'Attendee/DeleteAttendee' "eventId=$($ev.C)&id=$cAttId" $null $adminToken)
            'ImportAttendees' = (Imp $ev.C $impC 'late.xlsx' $adminToken)
            'CheckIn'         = (Api 'POST' 'CheckIn/CheckIn' "eventId=$($ev.C)" @{ attendeeCode = (Get-Scalar "SELECT AttendeeCode FROM Event.Attendee WHERE Id = $cAttId") } $adminToken)
            'CheckInAttendee' = (Api 'PUT' 'CheckIn/CheckInAttendee' "eventId=$($ev.C)&id=$cAttId" $null $adminToken)
            'UndoCheckIn'     = (Api 'PUT' 'CheckIn/UndoCheckIn' "eventId=$($ev.C)&id=$cAtt2Id" $null $adminToken)
        }
        Add-Case 'Completed event lock (status Completed through the Event API): the 7 write actions of attendees, import and check-in (add, update, delete, import, check in by code, check in by row, undo) are 409 This event is completed and cannot be changed. (-6); no row changed (snapshot of attendees, bookings, items, answers, templates)' '409 x7; snapshot same' "status $(S $comp); $(($lock.Keys | ForEach-Object { "$_=$($lock[$_].Status)" }) -join ' '); snapshot same=$($snapC -eq (Snap))" ($comp.Status -eq 200 -and @($lock.Keys | Where-Object { -not (E $lock[$_] 409 $emc) }).Count -eq 0 -and $snapC -eq (Snap))
        $q1 = Page 'Attendee/GetAttendees' $ev.C '' $adminToken; $q2 = Page 'CheckIn/GetCheckIns' $ev.C '' $adminToken; $q3 = Api 'GET' 'Attendee/GetAttendeeById' "eventId=$($ev.C)&id=$cAttId" $null $adminToken
        $q4 = Api 'GET' 'Attendee/GetImportTemplate' "eventId=$($ev.C)" $null $adminToken; $q5 = Page 'Badge/GetBadgePeople' $ev.C '' $adminToken; $q6 = Api 'GET' 'Badge/GetBadgeTemplates' "eventId=$($ev.C)" $null $adminToken
        Add-Case 'On the Completed event every READ still works and says so: both lists 200 (isCompleted true, 2 attendees, one checked in), the attendee detail 200 (isCompleted true), the import template 200, the badge people and templates 200 (isCompleted true)' '200 x6; isCompleted true' "$($q1.Status)/$($q1.Data.isCompleted)/$($q1.Data.totalCount) $($q2.Status)/$($q2.Data.isCompleted) $($q3.Status)/$($q3.Data.isCompleted) $($q4.Status) $($q5.Status) $($q6.Status)/$($q6.Data.isCompleted)" ($q1.Status -eq 200 -and $q1.Data.isCompleted -eq $true -and $q1.Data.totalCount -eq 2 -and $q2.Status -eq 200 -and $q2.Data.isCompleted -eq $true -and $q3.Status -eq 200 -and $q3.Data.isCompleted -eq $true -and $q4.Status -eq 200 -and $q5.Status -eq 200 -and $q6.Status -eq 200 -and $q6.Data.isCompleted -eq $true)
        $bs = SaveTpl $ev.C (Tpl $ev.C 'After The Event' '[NAME]' '#000000' 20 2) $adminToken
        $bp = Invoke-Api 'POST' 'Badge' 'PrintBadges' '' @{ eventId = $ev.C; templateId = $sysIds[0]; keys = @("A$cAttId") } $adminToken
        $bv = Api 'GET' 'Badge/PreviewBadge' "eventId=$($ev.C)&templateId=$cTpl" $null $adminToken
        $bd = Api 'DELETE' 'Badge/DeleteBadgeTemplate' "eventId=$($ev.C)&id=$cTpl" $null $adminToken
        Add-Case 'Badges are NOT locked by a Completed event (templates and printing work after the event): add a template 201, print 200, preview 200, delete a template 200' '201; 200; 200; 200' "$($bs.Status) | $($bp.Status) badges=$(BadgeCount $bp.Raw) | $($bv.Status) | $($bd.Status)" ($bs.Status -eq 201 -and $bp.Status -eq 200 -and (BadgeCount $bp.Raw) -eq 1 -and $bv.Status -eq 200 -and $bd.Status -eq 200)
        $othC = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.D)" (AttBody $t.d1 'Org B' 'Unlocked') $adminBToken
        $lockOther = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.C)" (AttBody $t.d1 'Intruder' 'Org B') $adminBToken
        Add-Case 'The lock is per event: the event D of organisation B takes an attendee (201); organisation B writing into the Completed event C of organisation A gets 404 (event not found), not 409 (the Completed state of A''s event is not disclosed)' '201; 404' "$(S $othC) | $(S $lockOther)" ($othC.Status -eq 201 -and (E $lockOther 404 'No record found.'))
        $reopen = Api 'PUT' 'Event/UpdateEventStatus' "id=$($ev.C)" @{ statusId = $plannedStatusId } $adminToken
        $again = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.C)" (AttBody $t.c1 'After' 'Reopen') $adminToken
        $againC = Api 'PUT' 'CheckIn/CheckInAttendee' "eventId=$($ev.C)&id=$cAttId" $null $adminToken
        Add-Case 'A reopened event (status Planned again) takes attendee and check-in writes again (200, 201, 200)' '200; 201; 200' "$($reopen.Status); $($again.Status); $($againC.Status)" ($reopen.Status -eq 200 -and $again.Status -eq 201 -and $againC.Status -eq 200)
    }
    catch { Add-Case 'Completed lock (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region TENANCY: organisation B against organisation A's data (every endpoint) and A against B's
    try
    {
        $snapT = Snap
        $impA = New-Xlsx @(, $hdrE + @(, @("E2E TT 01 $tag", 'Intruder', 'Import', $null, 'M', $null, $null)))
        $tplId = [int](Get-Scalar "SELECT TOP (1) Id FROM Event.BadgeTemplate WHERE EventId = $($ev.A) AND IsSystem = 0 ORDER BY Id")
        $a = [ordered]@{
            'GetAttendees'        = (Page 'Attendee/GetAttendees' $ev.A '' $adminBToken)
            'GetAttendeeById'     = (Api 'GET' 'Attendee/GetAttendeeById' "eventId=$($ev.A)&id=$a1Id" $null $adminBToken)
            'GetImportTemplate'   = (Api 'GET' 'Attendee/GetImportTemplate' "eventId=$($ev.A)" $null $adminBToken)
            'SaveAttendee'        = (Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.d1 'Intruder' 'Org B') $adminBToken)
            'ImportAttendees'     = (Imp $ev.A $impA 'intruder.xlsx' $adminBToken)
            'UpdateAttendee'      = (Api 'PUT' 'Attendee/UpdateAttendee' "eventId=$($ev.A)&id=$a1Id" (UpdBody 'Intruder' 'Org B' $null @((Ans $qShirt 'M'))) $adminBToken)
            'DeleteAttendee'      = (Api 'DELETE' 'Attendee/DeleteAttendee' "eventId=$($ev.A)&id=$a1Id" $null $adminBToken)
            'GetCheckIns'         = (Page 'CheckIn/GetCheckIns' $ev.A '' $adminBToken)
            'CheckIn'             = (Api 'POST' 'CheckIn/CheckIn' "eventId=$($ev.A)" @{ attendeeCode = $ciCode } $adminBToken)
            'CheckInAttendee'     = (Api 'PUT' 'CheckIn/CheckInAttendee' "eventId=$($ev.A)&id=$a1Id" $null $adminBToken)
            'UndoCheckIn'         = (Api 'PUT' 'CheckIn/UndoCheckIn' "eventId=$($ev.A)&id=$rowId" $null $adminBToken)
            'GetBadgePeople'      = (Page 'Badge/GetBadgePeople' $ev.A '' $adminBToken)
            'GetBadgeTemplates'   = (Api 'GET' 'Badge/GetBadgeTemplates' "eventId=$($ev.A)" $null $adminBToken)
            'GetBadgeTemplateById' = (Api 'GET' 'Badge/GetBadgeTemplateById' "eventId=$($ev.A)&id=$tplId" $null $adminBToken)
            'GetBadgeTemplateImage' = (Api 'GET' 'Badge/GetBadgeTemplateImage' "eventId=$($ev.A)&id=$tplId" $null $adminBToken)
            'SaveBadgeTemplate'   = (SaveTpl $ev.A (Tpl $ev.A 'Intruder' 'x' '#000000' 20 2) $adminBToken)
            'DeleteBadgeTemplate' = (Api 'DELETE' 'Badge/DeleteBadgeTemplate' "eventId=$($ev.A)&id=$tplId" $null $adminBToken)
            'PrintBadges'         = (Invoke-Api 'POST' 'Badge' 'PrintBadges' '' @{ eventId = $ev.A; templateId = $sysIds[0]; keys = @("A$a1Id") } $adminBToken)
            'PreviewBadge'        = (Api 'GET' 'Badge/PreviewBadge' "eventId=$($ev.A)&templateId=$($sysIds[0])" $null $adminBToken)
        }
        Add-Case 'Organisation B against A''s data: all 19 endpoints of the three controllers on A''s event / attendee / template (including the print of a system template for A''s event) are 404 No record found. (the event is not found for B); nothing of A changed' '404 x19; snapshot same' "$(($a.Keys | ForEach-Object { "$_=$($a[$_].Status)" }) -join ' '); snapshot same=$($snapT -eq (Snap))" (@($a.Keys | Where-Object { $a[$_].Status -ne 404 }).Count -eq 0 -and $snapT -eq (Snap))
        $tkx = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.D)" (AttBody $t.a2 'Intruder' 'TicketOfA' $null @((Ans $qShirt 'M'))) $adminBToken
        Add-Case 'Organisation B adding an attendee to its OWN event D with a ticket of organisation A is 422 The selected ticket is not valid. (the ticket must be a live ticket of the event) and writes nothing' '422' (S $tkx) ((E $tkx 422 'The selected ticket is not valid.') -and $snapT -eq (Snap))
        $claim = New-ForgedToken $uid.adminB $mail.adminB 2 $orgA
        $cl1 = Page 'Attendee/GetAttendees' $ev.A '' $claim; $cl2 = Page 'Badge/GetBadgePeople' $ev.A '' $claim; $cl3 = Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a2 'Claim' 'Intruder' $null @((Ans $qShirt 'M'))) $claim
        Add-Case 'A token of B''s account that CLAIMS organisation A in the ParishId slot reads and writes nothing of A (the tenant comes from the account, not from the claim): list, badge people and add are not 200 / 201 and nothing is written' 'not 200; not 201' "list $($cl1.Status); people $($cl2.Status); add $($cl3.Status); snapshot same=$($snapT -eq (Snap))" ($cl1.Status -ne 200 -and $cl2.Status -ne 200 -and $cl3.Status -ne 201 -and $snapT -eq (Snap))
        $rev = [ordered]@{
            'GetAttendees' = (Page 'Attendee/GetAttendees' $ev.D '' $adminToken); 'GetAttendeeById' = (Api 'GET' 'Attendee/GetAttendeeById' "eventId=$($ev.D)&id=$dAtt" $null $adminToken)
            'CheckIn' = (Api 'POST' 'CheckIn/CheckIn' "eventId=$($ev.D)" @{ attendeeCode = $dCode } $adminToken); 'DeleteAttendee' = (Api 'DELETE' 'Attendee/DeleteAttendee' "eventId=$($ev.D)&id=$dAtt" $null $adminToken)
            'GetBadgePeople' = (Page 'Badge/GetBadgePeople' $ev.D '' $adminToken); 'PrintBadges' = (Invoke-Api 'POST' 'Badge' 'PrintBadges' '' @{ eventId = $ev.D; templateId = $sysIds[0]; keys = @("A$dAtt") } $adminToken)
        }
        Add-Case 'The other direction: organisation A against B''s event D (list, detail, check-in by code, delete, badge people, print) is 404 No record found. on every call; B''s attendee is untouched (not checked in, still there)' '404 x6; untouched' "$(($rev.Keys | ForEach-Object { "$_=$($rev[$_].Status)" }) -join ' '); rows=$(Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE Id = $dAtt AND CheckedInAt IS NULL")" (@($rev.Keys | Where-Object { $rev[$_].Status -ne 404 }).Count -eq 0 -and (Cnt "SELECT COUNT(*) FROM Event.Attendee WHERE Id = $dAtt AND CheckedInAt IS NULL") -eq 1)
        $bList = Page 'Attendee/GetAttendees' $ev.D '' $adminBToken; $bPeople = Page 'Badge/GetBadgePeople' $ev.D '' $adminBToken
        Add-Case 'Organisation B sees its own event D: the list holds only B''s attendees (Dee Attendee, Org B Unlocked), the people list too; none of A''s attendees or speakers' 'B rows only' "list=$(@($bList.Data.items | ForEach-Object { $_.lastName }) -join ',') people=$($bPeople.Data.totalCount)" ($bList.Status -eq 200 -and @($bList.Data.items | ForEach-Object { $_.id }).Count -eq 2 -and $bList.Data.totalCount -eq 2 -and @($bList.Data.items | Where-Object { $_.id -in @($a1Id, $pAtt, $g1Other) }).Count -eq 0 -and $bPeople.Data.totalCount -eq 2)
    }
    catch { Add-Case 'Tenancy (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region RIGHTS (Deny) with forged tokens of the fixture accounts on EVERY endpoint; Read Only is N/A by design
    try
    {
        $upX = New-Xlsx @(, $hdrE + @(, @("E2E TT 01 $tag", 'Deny', 'Import', $null, 'M', $null, $null)))
        $calls = [ordered]@{
            'Attendee/GetAttendees'          = { param($k) Page 'Attendee/GetAttendees' $ev.A '' $k }
            'Attendee/GetAttendeeById'       = { param($k) Api 'GET' 'Attendee/GetAttendeeById' "eventId=$($ev.A)&id=$a1Id" $null $k }
            'Attendee/GetImportTemplate'     = { param($k) Api 'GET' 'Attendee/GetImportTemplate' "eventId=$($ev.A)" $null $k }
            'Attendee/SaveAttendee'          = { param($k) Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a2 'Deny' 'Add' $null @((Ans $qShirt 'M'))) $k }
            'Attendee/ImportAttendees'       = { param($k) Imp $ev.A $upX 'deny.xlsx' $k }
            'Attendee/UpdateAttendee'        = { param($k) Api 'PUT' 'Attendee/UpdateAttendee' "eventId=$($ev.A)&id=$a1Id" (UpdBody 'Deny' 'Update' $null @((Ans $qShirt 'M'))) $k }
            'Attendee/DeleteAttendee'        = { param($k) Api 'DELETE' 'Attendee/DeleteAttendee' "eventId=$($ev.A)&id=$a1Id" $null $k }
            'CheckIn/GetCheckIns'            = { param($k) Page 'CheckIn/GetCheckIns' $ev.A '' $k }
            'CheckIn/CheckIn'                = { param($k) Api 'POST' 'CheckIn/CheckIn' "eventId=$($ev.A)" @{ attendeeCode = $code2 } $k }
            'CheckIn/CheckInAttendee'        = { param($k) Api 'PUT' 'CheckIn/CheckInAttendee' "eventId=$($ev.A)&id=$a1Id" $null $k }
            'CheckIn/UndoCheckIn'            = { param($k) Api 'PUT' 'CheckIn/UndoCheckIn' "eventId=$($ev.A)&id=$ciId" $null $k }
            'Badge/GetBadgePeople'           = { param($k) Page 'Badge/GetBadgePeople' $ev.A '' $k }
            'Badge/GetBadgeTemplates'        = { param($k) Api 'GET' 'Badge/GetBadgeTemplates' "eventId=$($ev.A)" $null $k }
            'Badge/GetBadgeTemplateById'     = { param($k) Api 'GET' 'Badge/GetBadgeTemplateById' "eventId=$($ev.A)&id=$($sysIds[0])" $null $k }
            'Badge/GetBadgeTemplateImage'    = { param($k) Api 'GET' 'Badge/GetBadgeTemplateImage' "eventId=$($ev.A)&id=$tPrintId" $null $k }
            'Badge/PreviewBadge'             = { param($k) Api 'GET' 'Badge/PreviewBadge' "eventId=$($ev.A)&templateId=$($sysIds[0])" $null $k }
            'Badge/SaveBadgeTemplate'        = { param($k) SaveTpl $ev.A (Tpl $ev.A 'Deny Template' 'x' '#000000' 20 2 $png 'deny.png') $k }
            'Badge/PrintBadges'              = { param($k) Invoke-Api 'POST' 'Badge' 'PrintBadges' '' @{ eventId = $ev.A; templateId = $sysIds[0]; keys = @("A$a1Id") } $k }
            'Badge/DeleteBadgeTemplate'      = { param($k) Api 'DELETE' 'Badge/DeleteBadgeTemplate' "eventId=$($ev.A)&id=$tPrintId" $null $k }
        }
        $tokens = [ordered]@{
            'roleThree-claims-2' = (New-ForgedToken $uid.deny3 $mail.deny3 2 $orgA)
            'roleThree-claims-3' = (New-ForgedToken $uid.deny3 $mail.deny3 3 $orgA)
            'noAccess-claims-2'  = (New-ForgedToken $uid.deny1 $mail.deny1 2 $orgA)
        }
        $ctl2 = Page 'Attendee/GetAttendees' $ev.A '' (New-ForgedToken $uid.admin $mail.admin 2 $orgA); $ctl3 = Page 'Attendee/GetAttendees' $ev.A '' (New-ForgedToken $uid.admin $mail.admin 3 $orgA)
        Add-Case 'Control: a forged token with the real shape and key of the ACTIVE organiser is accepted on the attendee list when it claims role 2 and refused when it claims role 3 (the claim grants nothing; the right is read from the account)' '200 and 403' "$($ctl2.Status) and $($ctl3.Status)" ($ctl2.Status -eq 200 -and $ctl3.Status -eq 403)
        $snapR = Snap; $fR = Badge-Files
        $denyRes = @{}
        foreach ($tk in $tokens.Keys) { foreach ($ck in $calls.Keys) { $denyRes["$tk|$ck"] = (& ($calls[$ck]) $tokens[$tk]).Status } }
        $snapR2 = Snap
        foreach ($ctrl in 'Attendee', 'CheckIn', 'Badge')
        {
            $keys = @($calls.Keys | Where-Object { $_ -like "$ctrl/*" })
            $bad = @(foreach ($tk in $tokens.Keys) { foreach ($ck in $keys) { if ($denyRes["$tk|$ck"] -ne 403) { "$tk|$ck=$($denyRes["$tk|$ck"])" } } })
            $featureName = @{ Attendee = 'Attendees (28)'; CheckIn = 'Check-In (29)'; Badge = 'Badges (30)' }[$ctrl]
            Add-Case "Deny on $ctrl (real): all $($keys.Count) actions are refused 403 for the three fixture accounts (EMSRoleId 3 with claim 2, EMSRoleId 3 with claim 3, IsEMSAccess 0 with claim 2) - the feature $featureName is checked on every verb, reads, writes, the template image, the preview and the print" "all $($keys.Count * 3) calls 403" "$($keys.Count * 3 - $bad.Count)/$($keys.Count * 3) refused$(if ($bad.Count) { '; NOT refused: ' + ($bad -join ', ') })" ($bad.Count -eq 0)
        }
        Add-Case 'The refused (Deny) calls changed nothing: the count and checksum of every row of Event.Attendee, Booking, BookingItem, AttendeeAnswer and BadgeTemplate of the run are identical before and after the 57 refused calls, and no badge image file was written' 'identical; files same' "before=[$snapR] after=[$snapR2]; badge files $fR->$(Badge-Files)" ($snapR -eq $snapR2 -and (Badge-Files) -eq $fR)
        foreach ($c in @(@('Attendees', 'Attendee'), @('Check-In', 'CheckIn'), @('Badges', 'Badge')))
        {
            Add-NA "Read Only on $($c[0]) (AccessRight 2): every GET answers 200 (PreviewBadge too) and POST, PUT, DELETE answer 403 (PrintBadges is a POST) (original case, controller $($c[1]))" "N/A by design: the legacy rights model of optionccom_ed has Read/Write or Deny only (there is no Event.ModuleRight table, AccessRight 2 does not exist), so a Read Only account cannot be built. Covering unit tests under Source/Backend/tests/Services/Event/CatholicConnect.Event.API.Tests: Controllers/$($c[1])/$($c[1])ControllerTests.cs (the feature of the controller and the verb of every action) and Security/SecurityTests.cs (FeatureAccessFilter: the verb decides whether write is checked)."
        }
    }
    catch { Add-Case 'Rights (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region TOKENS: no token, another key, expired, alg none, garbage on a read and a write of every controller (and the print)
    try
    {
        $snapK = Snap
        $reads = [ordered]@{ 'Attendee' = @('Attendee/GetAttendees', "eventId=$($ev.A)"); 'CheckIn' = @('CheckIn/GetCheckIns', "eventId=$($ev.A)"); 'Badge' = @('Badge/GetBadgeTemplates', "eventId=$($ev.A)") }
        $writes = [ordered]@{ 'Attendee' = @('POST', 'Attendee/SaveAttendee', "eventId=$($ev.A)", (AttBody $t.a2 'Anon' 'Add' $null @((Ans $qShirt 'M')))); 'CheckIn' = @('POST', 'CheckIn/CheckIn', "eventId=$($ev.A)", @{ attendeeCode = $code2 }); 'Badge' = @('DELETE', 'Badge/DeleteBadgeTemplate', "eventId=$($ev.A)&id=$tPrintId", $null) }
        $variants = [ordered]@{
            'no token'  = ''
            'other key' = (New-ForgedToken $uid.admin $mail.admin 2 $orgA 'a-completely-different-signing-key-0123456789')
            'expired'   = (New-ForgedToken $uid.admin $mail.admin 2 $orgA $settings.JWTSetting.SecurityKey -3600)
            'alg none'  = (New-ForgedToken $uid.admin $mail.admin 2 $orgA $settings.JWTSetting.SecurityKey 1800 'none')
            'garbage'   = 'not.a.jwt'
        }
        $kres = foreach ($vk in $variants.Keys) { foreach ($ck in $reads.Keys) { $r = Api 'GET' $reads[$ck][0] $reads[$ck][1] $null $variants[$vk]; $w = Api $writes[$ck][0] $writes[$ck][1] $writes[$ck][2] $writes[$ck][3] $variants[$vk]; [pscustomobject]@{ k = "$vk/$ck"; r = $r.Status; w = $w.Status } } }
        Add-Case 'Tokens on all three controllers (a read and a write each): no token, a token signed with ANOTHER key, an expired token, an unsigned (alg none) token and garbage are all 401 and change nothing' '401 x30; snapshot same' "$(@($kres | Where-Object { $_.r -ne 401 -or $_.w -ne 401 } | ForEach-Object { "$($_.k) r=$($_.r) w=$($_.w)" }) -join '; ')ok=$(@($kres | Where-Object { $_.r -eq 401 -and $_.w -eq 401 }).Count)/15 pairs; snapshot same=$($snapK -eq (Snap))" (@($kres | Where-Object { $_.r -ne 401 -or $_.w -ne 401 }).Count -eq 0 -and $snapK -eq (Snap))
        $bad2 = foreach ($vk in $variants.Keys)
        {
            $x = Invoke-Api 'POST' 'Badge' 'PrintBadges' '' @{ eventId = $ev.A; templateId = $sysIds[0]; keys = @("A$a1Id") } $variants[$vk]
            $y = Api 'GET' 'Badge/PreviewBadge' "eventId=$($ev.A)&templateId=$($sysIds[0])" $null $variants[$vk]
            $z = Imp $ev.A $ok 'anon.xlsx' $variants[$vk]
            $w = SaveTpl $ev.A (Tpl $ev.A 'Anon Template' 'x' '#000000' 20 2) $variants[$vk]
            $d = Api 'GET' 'Attendee/GetImportTemplate' "eventId=$($ev.A)" $null $variants[$vk]
            "$vk=$($x.Status)/$($y.Status)/$($z.Status)/$($w.Status)/$($d.Status)"
        }
        Add-Case 'The same five token variants on the print, the preview, the import, the template upload and the template download are all 401 (a document or a file is never given to an anonymous caller)' '401 x25' ($bad2 -join ' ') (@($bad2 | Where-Object { $_ -notlike '*=401/401/401/401/401' }).Count -eq 0)
        $x1 = Page 'Attendee/GetAttendees' $ev.A '' (New-ForgedParticipantToken $pid1 $pmail.p1); $x2 = Page 'Badge/GetBadgeTemplates' $ev.A '' $p1Token
        Add-Case 'A participant token (a correctly signed one, and the real participant sign-in) on the staff attendee and badge endpoints is 401 (the audience separates participants from staff)' '401 x2' "$($x1.Status) $($x2.Status)" ($x1.Status -eq 401 -and $x2.Status -eq 401)
    }
    catch { Add-Case 'Tokens (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region LICENCE of the organisation, deleted account (the one allowed UPDATE: DMSEndDate of the script's own organisation A)
    try
    {
        $okBefore = Page 'Attendee/GetAttendees' $ev.A '' $adminToken
        $snapL = Snap
        Invoke-Sql "UPDATE dbo.Organizations SET DMSEndDate = DATEADD(day, -1, CAST(GETDATE() AS date)) WHERE OrganizationId = $orgA;" | Out-Null
        $lic = [ordered]@{
            'Attendee read'  = (Page 'Attendee/GetAttendees' $ev.A '' $adminToken)
            'Attendee write' = (Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a2 'Expired' 'Add' $null @((Ans $qShirt 'M'))) $adminToken)
            'Import'         = (Imp $ev.A $ok 'expired.xlsx' $adminToken)
            'CheckIn read'   = (Page 'CheckIn/GetCheckIns' $ev.A '' $adminToken)
            'CheckIn write'  = (Api 'POST' 'CheckIn/CheckIn' "eventId=$($ev.A)" @{ attendeeCode = $code2 } $adminToken)
            'Badge read'     = (Api 'GET' 'Badge/GetBadgeTemplates' "eventId=$($ev.A)" $null $adminToken)
            'Badge write'    = (SaveTpl $ev.A (Tpl $ev.A 'Expired' 'x' '#000000' 20 2) $adminToken)
            'Print'          = (Invoke-Api 'POST' 'Badge' 'PrintBadges' '' @{ eventId = $ev.A; templateId = $sysIds[0]; keys = @("A$a1Id") } $adminToken)
            'Preview'        = (Api 'GET' 'Badge/PreviewBadge' "eventId=$($ev.A)&templateId=$($sysIds[0])" $null $adminToken)
            'Image'          = (Api 'GET' 'Badge/GetBadgeTemplateImage' "eventId=$($ev.A)&id=$tPrintId" $null $adminToken)
        }
        $licSign = Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin; password = $passAdmin } ''
        $licB = Page 'Attendee/GetAttendees' $ev.D '' $adminBToken
        $snapL2 = Snap
        Invoke-Sql "UPDATE dbo.Organizations SET DMSEndDate = DATEADD(day, 30, CAST(GETDATE() AS date)) WHERE OrganizationId = $orgA;" | Out-Null
        $licBack = Page 'Attendee/GetAttendees' $ev.A '' $adminToken; $licBack2 = Api 'GET' 'Badge/GetBadgeTemplates' "eventId=$($ev.A)" $null $adminToken
        Add-Case 'Expired licence of the organisation (DMSEndDate of organisation A set to yesterday by SQL): the STAFF side is refused 403 on all three controllers (reads, writes, import, print, preview, the template image) with a token issued before; a new staff sign-in is 403 Your account is disabled. Contact your administrator.; organisation B is unaffected (200); nothing is written; after the licence is renewed the same token works again (200)' '403 x10; sign-in 403; B 200; renewed 200; unchanged' "before $($okBefore.Status); $(($lic.Keys | ForEach-Object { "$_=$($lic[$_].Status)" }) -join ' '); sign-in $(S $licSign); B $($licB.Status); renewed $($licBack.Status)/$($licBack2.Status); snapshot same=$($snapL -eq $snapL2)" ($okBefore.Status -eq 200 -and @($lic.Keys | Where-Object { $lic[$_].Status -ne 403 }).Count -eq 0 -and $licSign.Status -eq 403 -and $licSign.Message -ceq 'Your account is disabled. Contact your administrator.' -and $licB.Status -eq 200 -and $licBack.Status -eq 200 -and $licBack2.Status -eq 200 -and $snapL -eq $snapL2)

        $gb = Page 'Attendee/GetAttendees' $ev.A '' $goneToken; $gc = Api 'GET' 'Badge/GetBadgeTemplates' "eventId=$($ev.A)" $null $goneToken
        Invoke-Sql "DELETE FROM dbo.UserDetails WHERE Email = '$($mail.gone)';" | Out-Null
        $snapG = Snap
        $gone = [ordered]@{
            'Attendee read'  = (Page 'Attendee/GetAttendees' $ev.A '' $goneToken)
            'Attendee write' = (Api 'POST' 'Attendee/SaveAttendee' "eventId=$($ev.A)" (AttBody $t.a2 'Gone' 'Add' $null @((Ans $qShirt 'M'))) $goneToken)
            'CheckIn read'   = (Page 'CheckIn/GetCheckIns' $ev.A '' $goneToken)
            'CheckIn write'  = (Api 'POST' 'CheckIn/CheckIn' "eventId=$($ev.A)" @{ attendeeCode = $code2 } $goneToken)
            'Badge read'     = (Api 'GET' 'Badge/GetBadgeTemplates' "eventId=$($ev.A)" $null $goneToken)
            'Badge write'    = (SaveTpl $ev.A (Tpl $ev.A 'Gone' 'x' '#000000' 20 2) $goneToken)
            'Print'          = (Invoke-Api 'POST' 'Badge' 'PrintBadges' '' @{ eventId = $ev.A; templateId = $sysIds[0]; keys = @("A$a1Id") } $goneToken)
        }
        $goneSign = Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.gone; password = $passAdmin } ''
        Add-Case 'A staff account deleted afterwards (fixture row DELETEd): its still-valid token is refused 403 on all three controllers (reads, writes, print), nothing is written, no call is a 5xx, and a new sign-in fails; the same token worked before (200)' 'before 200; after 403 x7; sign-in not 200; unchanged' "before $($gb.Status)/$($gc.Status); $(($gone.Keys | ForEach-Object { "$_=$($gone[$_].Status)" }) -join ' '); sign-in $($goneSign.Status); snapshot same=$($snapG -eq (Snap))" ($gb.Status -eq 200 -and $gc.Status -eq 200 -and @($gone.Keys | Where-Object { $gone[$_].Status -ne 403 }).Count -eq 0 -and $goneSign.Status -ne 200 -and $snapG -eq (Snap))
    }
    catch { Add-Case 'Licence / deleted account (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region FILES: every badge background of this run is gone after the templates are deleted through the API
    try
    {
        $remaining = @((Rows "SELECT BackgroundFile FROM Event.BadgeTemplate WHERE EventId IN ($evSel) AND BackgroundFile IS NOT NULL"))
        Add-Case 'Files so far: the background images still referenced by rows of this run are exactly the files in the folder beyond the starting state (nothing is left behind by a deleted or refused template)' 'folder delta = referenced rows' "referenced=$($remaining.Count) folderDelta=$((Badge-Files) - $badgeFilesBefore)" (((Badge-Files) - $badgeFilesBefore) -eq $remaining.Count)
        $own = @((Rows "SELECT CAST(EventId AS varchar(12)) + '|' + CAST(Id AS varchar(12)) FROM Event.BadgeTemplate WHERE EventId IN ($evSel) AND IsSystem = 0"))
        $okDel = New-Object System.Collections.Generic.List[string]
        foreach ($o in $own) { $p = $o.Trim().Split('|'); $r = Api 'DELETE' 'Badge/DeleteBadgeTemplate' "eventId=$($p[0])&id=$($p[1])" $null $adminToken; $okDel.Add("$($r.Status)") }
        Add-Case 'Cleanup through the API: every own badge template of the run (with or without an image) is deleted with DeleteBadgeTemplate: every call 200' 'all 200' "$($okDel.Count) calls: $(($okDel | Group-Object | ForEach-Object { "$($_.Count)x$($_.Name)" }) -join ' ')" ($okDel.Count -gt 0 -and @($okDel | Where-Object { $_ -ne '200' }).Count -eq 0)
        Add-Case 'After the API deletions no badge image file of this run remains in Events/Badges (the folder holds as many files as before the run) and no template row with a background is left' '0 files left' "files now minus before = $((Badge-Files) - $badgeFilesBefore); rows with background = $(Cnt "SELECT COUNT(*) FROM Event.BadgeTemplate WHERE EventId IN ($evSel) AND BackgroundFile IS NOT NULL")" (((Badge-Files) - $badgeFilesBefore) -eq 0 -and (Cnt "SELECT COUNT(*) FROM Event.BadgeTemplate WHERE EventId IN ($evSel) AND BackgroundFile IS NOT NULL") -eq 0)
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
    #region Cleanup: rows by this run's own organisations / events / participant ids; badge image files by their exact names
    $left = '?'; $filesLeft = '?'
    try
    {
        # safety net: any badge background file still referenced by a row of this run is removed by its exact name
        try { foreach ($n in @(Rows "SELECT BackgroundFile FROM Event.BadgeTemplate WHERE EventId IN ($evSel) AND BackgroundFile IS NOT NULL")) { $f = Join-Path $BadgeDir $n.Trim(); if (Test-Path $f) { Remove-Item $f -Force } } } catch { }
        $cleanup = @"
DELETE FROM Event.AttendeeAnswer WHERE AttendeeId IN (SELECT Id FROM Event.Attendee WHERE EventId IN ($evSel));
DELETE FROM Event.Attendee WHERE EventId IN ($evSel);
DELETE FROM Event.BookingItem WHERE BookingId IN (SELECT Id FROM Event.Booking WHERE EventId IN ($evSel));
DELETE FROM Event.Booking WHERE EventId IN ($evSel) OR ParticipantId IN ($partSel);
DELETE FROM Event.BadgeTemplate WHERE EventId IN ($evSel);
DELETE FROM Event.Speaker WHERE EventId IN ($evSel);
DELETE FROM Event.Ticket WHERE EventId IN ($evSel);
DELETE FROM Event.RegistrationQuestion WHERE EventId IN ($evSel);
DELETE FROM Event.Participant WHERE Id IN ($partSel);
DELETE FROM Event.EventSetting WHERE EventId IN ($evSel);
DELETE FROM Event.EventDetail WHERE EventId IN ($evSel);
DELETE FROM dbo.Event WHERE OrgId IN ($orgSel);
DELETE FROM Event.SupportData WHERE OrgId IN ($orgSel);
DELETE FROM Event.SupportDataSeed WHERE OrgId IN ($orgSel);
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org P6 $tag %';
SELECT CAST((SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain') + (SELECT COUNT(*) FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org P6 $tag %') + (SELECT COUNT(*) FROM dbo.Event WHERE Name LIKE '$prefix %') + (SELECT COUNT(*) FROM Event.SupportData WHERE Name LIKE N'E2E % $tag') + (SELECT COUNT(*) FROM Event.Participant WHERE Email LIKE N'$tag.%$domain') + (SELECT COUNT(*) FROM Event.Booking WHERE BookingCode LIKE 'P6${tag}%') + (SELECT COUNT(*) FROM Event.Ticket WHERE Barcode LIKE 'P6${tag}%') + (SELECT COUNT(*) FROM Event.Attendee WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) + (SELECT COUNT(*) FROM Event.BookingItem WHERE BookingId NOT IN (SELECT Id FROM Event.Booking)) + (SELECT COUNT(*) FROM Event.AttendeeAnswer WHERE AttendeeId NOT IN (SELECT Id FROM Event.Attendee)) + (SELECT COUNT(*) FROM Event.BadgeTemplate WHERE EventId IS NOT NULL AND EventId NOT IN (SELECT Id FROM dbo.Event)) + (SELECT COUNT(*) FROM Event.Speaker WHERE Email LIKE N'%$tag@e2e.catholicconnect.local') + (SELECT COUNT(*) FROM Event.RegistrationQuestion WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) AS varchar(12));
"@
        $left = Get-Scalar $cleanup
        $filesLeft = (Files-OnDisk) - $filesBefore
    }
    catch { $left = "cleanup failed: $($_.Exception.Message)" }
    Add-Case 'Cleanup of files: no badge image file of this run remains under Doc_BasePath (the number of files in the folder is what it was before the run)' '0 files of this run remain' "files now minus before = $filesLeft" ($filesLeft -eq 0)
    Add-Case 'Cleanup: the test organisations, accounts, participants, bookings, events (settings, details), tickets, registration questions, attendees and their answers, speakers, badge templates and support data are removed and no row of this run (or orphan of the phase 6 tables) is left; the two system templates are untouched' '0 rows left; 2 system templates' "$left rows left; system templates $(Cnt "SELECT COUNT(*) FROM Event.BadgeTemplate WHERE IsSystem = 1 AND EventId IS NULL")" ($left -eq '0' -and (Cnt "SELECT COUNT(*) FROM Event.BadgeTemplate WHERE IsSystem = 1 AND EventId IS NULL") -eq 2)
    $env:SQLCMDPASSWORD = $null
    #endregion
}

foreach ($c in $results) { if ($c.Status -eq 'Pass') { "{0,-8} Pass  {1}" -f $c.Id, $c.Case; if ($ShowActual) { "           actual:   $($c.Actual)" } } else { "{0,-8} {1}  {2}`n           expected: {3}`n           actual:   {4}" -f $c.Id, $c.Status, $c.Case, $c.Expected, $c.Actual } }
$failed = @($results | Where-Object { $_.Status -eq 'Fail' }).Count
$na = @($results | Where-Object { $_.Status -eq 'N/A' }).Count
"Base URL: $BaseUrl    Tag: $tag    Cases: $($results.Count)    Passed: $($results.Count - $failed - $na)    Failed: $failed    N/A: $na"
if ($failed -gt 0) { exit 1 }
