<#
.SYNOPSIS
    Measurement runner of the AI Integration token savings (FAQ answers, history compaction, concise answers, prompt cache): sends a fixed question set to the portal chat through the gateway
    and, with a staff token, reads the usage report for the run to print the real token effect. It spends REAL provider tokens and writes real chat rows, so it is a dry run unless -Run is given.

.DESCRIPTION
    What it calls (through the gateway, /ai-assistant/api/v1/{Controller}/{Action}):
      POST AIChat/SendAIChatMessage   body { conversationId?, message, routePath } as a Diocese or Parish portal user (-Token). Reply: resultData { conversationId, reply, isBlocked, isRefused,
                                      warningText, language, isFromFaq }. A blocked chat and a refusal are HTTP 200; 429 is the per-user rate limit (20 sends a minute, 1 in flight).
      GET  AIUsage/GetAIUsageList     as an Acutis staff user (-StaffToken, optional): the usage rows of the run window (source, input, output, cache read, cache write, weighted tokens, cost,
                                      saved tokens). Rows are matched to the run by their UTC time, so run it when nobody else uses the same account, or pass -AccountId.
      GET  AIUsage/GetAIUsageSummary  once, only as a cross-check line (the totals of the whole UTC day for every account).
    It never creates FAQ entries: promote the top questions on the Top Questions page between two runs to measure the FAQ effect (Doc/Backend/AIAssistantTokenMeasurement.md).
    Case file: cases.json beside this script (see its "description"). Each round sends every case of the portal in file order; a follow-up reuses the conversation of the case it names (new
    conversations in every round). The reply text is never printed or stored, only its length. No token is printed, logged or written to a result file.

.PARAMETER GatewayUrl
    Gateway base URL, default http://localhost:5080. Any host other than localhost, 127.0.0.1 or ::1 is refused unless -AllowNonLocal is given (exit 2), also in a dry run.
.PARAMETER Token
    Portal user token. Default: the environment variable CC_AI_USER_TOKEN. Needed only with -Run.
.PARAMETER StaffToken
    Acutis staff token with a right on the AI Usage page. Default: the environment variable CC_AI_STAFF_TOKEN. Optional: without it only the client-side figures are printed.
.PARAMETER Portal
    Diocese (default) or Parish: selects the cases (a case may list portals) and must match the portal of the user token.
.PARAMETER Rounds
    How many times the whole case list is sent (default 2, 1 to 20).
.PARAMETER DelayMs
    Pause after every call in milliseconds (default 1200, 0 to 60000). The chat allows 20 sends a minute per user and a FAQ answer returns in milliseconds, so the runner also keeps at most
    -MaxPerMinute sends in any 60 seconds and waits 20 seconds and retries (3 times) on a 429.
.PARAMETER MaxPerMinute
    Highest number of sends in a sliding 60 seconds (default 18, 1 to 20).
.PARAMETER OutFile
    Optional result file (.json or .csv) outside the repository; its folder is created when missing. JSON holds the run, the calls, the rounds and the usage rows; CSV holds the calls.
.PARAMETER AccountId
    Optional: read only the usage rows of this AI account id.
.PARAMETER CasesFile
    Optional other case file (default cases.json beside the script).
.PARAMETER AllowNonLocal
    Allows a gateway that is not on this machine (real tokens and chat rows on a shared system: be sure).
.PARAMETER Run
    Really sends the calls. Without it (or with -DryRun) nothing is sent and no network is used.
.PARAMETER DryRun
    The default: prints what would be sent.

.EXAMPLE
    powershell -NoProfile -File Measure-AITokens.ps1 -Portal Diocese
.EXAMPLE
    $env:CC_AI_USER_TOKEN = '<portal user token>'; $env:CC_AI_STAFF_TOKEN = '<staff token>'
    powershell -NoProfile -File Measure-AITokens.ps1 -Portal Diocese -Run -Rounds 2 -OutFile D:\ai-runs\round-check.json

    Exit code: 0 success, 1 a call failed unexpectedly (or the run could not be completed), 2 bad parameters.
#>
[CmdletBinding()]
param(
    [string]$GatewayUrl = 'http://localhost:5080',
    [string]$Token,
    [string]$StaffToken,
    [string]$Portal = 'Diocese',
    [string]$Rounds = '2',
    [string]$DelayMs = '1200',
    [string]$MaxPerMinute = '18',
    [string]$OutFile,
    [string]$AccountId,
    [string]$CasesFile,
    [switch]$AllowNonLocal,
    [switch]$Run,
    [switch]$DryRun
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2.0

$ChatPath = '/ai-assistant/api/v1/AIChat/SendAIChatMessage'
$UsageListPath = '/ai-assistant/api/v1/AIUsage/GetAIUsageList'
$UsageSummaryPath = '/ai-assistant/api/v1/AIUsage/GetAIUsageSummary'
$RateLimitWaitMs = 20000
$RateLimitRetries = 3
$UsagePageSize = 100
$UsageMaxPages = 50
$ClockToleranceSeconds = 5

function Stop-WithUsage([string]$Message) {
    [Console]::Error.WriteLine("Bad parameters: $Message")
    exit 2
}

function ConvertTo-BoundedInt([string]$Text, [string]$Name, [int]$Min, [int]$Max) {
    $n = 0
    if (-not [int]::TryParse($Text, [ref]$n) -or $n -lt $Min -or $n -gt $Max) { Stop-WithUsage "$Name must be a whole number from $Min to $Max (got '$Text')." }
    return $n
}

# ---- parameters -------------------------------------------------------------------------------------------------------------------------------------------------------------------
if ($Run -and $DryRun) { Stop-WithUsage 'use either -Run or -DryRun, not both.' }
if ($Portal -ne 'Diocese' -and $Portal -ne 'Parish') { Stop-WithUsage "-Portal must be Diocese or Parish (got '$Portal')." }
$roundCount = ConvertTo-BoundedInt $Rounds '-Rounds' 1 20
$delayValue = ConvertTo-BoundedInt $DelayMs '-DelayMs' 0 60000
$perMinute = ConvertTo-BoundedInt $MaxPerMinute '-MaxPerMinute' 1 20
$accountFilter = 0
if ($AccountId) { $accountFilter = ConvertTo-BoundedInt $AccountId '-AccountId' 1 2147483647 }

$uri = $null
if (-not [Uri]::TryCreate($GatewayUrl, [UriKind]::Absolute, [ref]$uri) -or ($uri.Scheme -ne 'http' -and $uri.Scheme -ne 'https')) { Stop-WithUsage "-GatewayUrl must be an http or https URL (got '$GatewayUrl')." }
# local = the name localhost or any loopback address (127.x.x.x, ::1); the host of an IPv6 URL is read through DnsSafeHost
$loopback = $null
$isLocal = ($uri.DnsSafeHost.ToLowerInvariant() -eq 'localhost') -or ([System.Net.IPAddress]::TryParse($uri.DnsSafeHost, [ref]$loopback) -and [System.Net.IPAddress]::IsLoopback($loopback))
if (-not $isLocal -and -not $AllowNonLocal) {
    Stop-WithUsage "refusing the gateway host '$($uri.Host)': this script spends real provider tokens and writes chat rows, so only localhost is allowed unless -AllowNonLocal is given."
}
$base = $uri.GetLeftPart([UriPartial]::Authority)

$repoRoot = $null
try { $repoRoot = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..\..\..\..\..')).Path.TrimEnd('\') } catch { $repoRoot = $null }
$outFull = $null
if ($OutFile) {
    $outFull = [System.IO.Path]::GetFullPath($OutFile)
    $ext = [System.IO.Path]::GetExtension($outFull).ToLowerInvariant()
    if ($ext -ne '.json' -and $ext -ne '.csv') { Stop-WithUsage '-OutFile must end in .json or .csv.' }
    if ($repoRoot -and $outFull.StartsWith($repoRoot + '\', [System.StringComparison]::OrdinalIgnoreCase)) { Stop-WithUsage '-OutFile must be outside the repository (run results are not committed).' }
}

$casesPath = if ($CasesFile) { $CasesFile } else { Join-Path $PSScriptRoot 'cases.json' }
if (-not (Test-Path -LiteralPath $casesPath)) { Stop-WithUsage "case file not found: $casesPath" }
$caseDoc = $null
try { $caseDoc = [System.IO.File]::ReadAllText((Resolve-Path -LiteralPath $casesPath).Path, [System.Text.Encoding]::UTF8) | ConvertFrom-Json } catch { Stop-WithUsage "the case file is not valid JSON: $($_.Exception.Message)" }
$cases = New-Object System.Collections.Generic.List[object]
foreach ($c in @($caseDoc.cases)) {
    $portals = @()
    if ($c.PSObject.Properties['portals']) { $portals = @($c.portals) }
    if ($portals.Count -eq 0 -or $portals -contains $Portal) {
        $follow = if ($c.PSObject.Properties['followUpOf']) { [string]$c.followUpOf } else { '' }
        $cases.Add([pscustomobject]@{ Id = [string]$c.id; Route = [string]$c.route; Lang = [string]$c.lang; Kind = [string]$c.kind; FollowUpOf = $follow; Message = [string]$c.message })
    }
}
if ($cases.Count -eq 0) { Stop-WithUsage "the case file has no case for portal $Portal." }
$known = @{}
foreach ($c in $cases) {
    if ($c.FollowUpOf -and -not $known.ContainsKey($c.FollowUpOf)) { Stop-WithUsage "case $($c.Id) continues $($c.FollowUpOf), which does not come before it." }
    $known[$c.Id] = $true
}

$userToken = if ($Token) { $Token } else { $env:CC_AI_USER_TOKEN }
$staffBearer = if ($StaffToken) { $StaffToken } else { $env:CC_AI_STAFF_TOKEN }
$callsPlanned = $cases.Count * $roundCount
$routes = @($cases | ForEach-Object { $_.Route } | Select-Object -Unique)

# ---- dry run ----------------------------------------------------------------------------------------------------------------------------------------------------------------------
if (-not $Run) {
    Write-Host 'DRY RUN: nothing is sent, no network is used. Add -Run to send the calls.'
    Write-Host ("  gateway        : {0}  (local: {1})" -f $base, $isLocal)
    Write-Host ("  chat endpoint  : POST {0}{1}" -f $base, $ChatPath)
    Write-Host ("  usage endpoint : GET  {0}{1}  ({2})" -f $base, $UsageListPath, $(if ($staffBearer) { 'staff token is set' } else { 'no staff token: usage figures will be skipped' }))
    Write-Host ("  portal user token: {0}" -f $(if ($userToken) { 'set' } else { 'NOT set (CC_AI_USER_TOKEN); -Run needs it' }))
    Write-Host ("  portal         : {0}; rounds {1}; cases per round {2}; calls in total {3}; routes {4}" -f $Portal, $roundCount, $cases.Count, $callsPlanned, $routes.Count)
    Write-Host ("  pace           : delay {0} ms after each call, at most {1} sends in 60 s; about {2} minutes at the least" -f $delayValue, $perMinute, [math]::Ceiling($callsPlanned / [double]$perMinute))
    if ($outFull) { Write-Host ("  result file    : {0}" -f $outFull) }
    Write-Host ''
    Write-Host ('{0,-5} {1,-16} {2,-4} {3,-10} {4,-9} {5}' -f 'Case', 'Route', 'Lang', 'Kind', 'Follows', 'Message length')
    foreach ($c in $cases) { Write-Host ('{0,-5} {1,-16} {2,-4} {3,-10} {4,-9} {5}' -f $c.Id, $c.Route, $c.Lang, $c.Kind, $c.FollowUpOf, $c.Message.Length) }
    exit 0
}

if (-not $userToken) {
    [Console]::Error.WriteLine('Bad parameters: no portal user token. Set the environment variable CC_AI_USER_TOKEN (or pass -Token) to a Diocese or Parish portal user token.')
    exit 2
}

# ---- http -------------------------------------------------------------------------------------------------------------------------------------------------------------------------
# One call to the gateway. Returns Status (0 = no answer), Body (parsed JSON or null) and Error (a short text, never the token).
function Invoke-Gateway([string]$Method, [string]$Path, [string]$BearerToken, $Body = $null) {
    $arguments = @{ Uri = "$base$Path"; Method = $Method; Headers = @{ Authorization = "Bearer $BearerToken" }; UseBasicParsing = $true; TimeoutSec = 180 }
    if ($null -ne $Body) { $arguments['Body'] = [System.Text.Encoding]::UTF8.GetBytes(($Body | ConvertTo-Json -Compress -Depth 4)); $arguments['ContentType'] = 'application/json; charset=utf-8' }
    $status = 0; $raw = $null; $err = $null
    try {
        $response = Invoke-WebRequest @arguments
        $status = [int]$response.StatusCode; $raw = $response.Content
    }
    catch {
        $failure = $_.Exception
        if ($failure.PSObject.Properties['Response'] -and $null -ne $failure.Response) {
            $status = [int]$failure.Response.StatusCode
            if ($_.ErrorDetails -and $_.ErrorDetails.Message) { $raw = $_.ErrorDetails.Message }
            else { try { $raw = (New-Object System.IO.StreamReader($failure.Response.GetResponseStream())).ReadToEnd() } catch { $raw = $null } }
        }
        else { $err = $failure.Message }
    }
    $parsed = $null
    if ($raw) { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    if (-not $err -and $status -ne 200 -and $parsed -and $parsed.PSObject.Properties['statusMessage']) { $err = [string]$parsed.statusMessage }
    return [pscustomobject]@{ Status = $status; Body = $parsed; Error = $err }
}

function Get-Property($Object, [string]$Name, $Default = $null) {
    if ($null -ne $Object -and $Object.PSObject.Properties[$Name]) { return $Object.$Name }
    return $Default
}

# ---- the run ----------------------------------------------------------------------------------------------------------------------------------------------------------------------
Write-Host 'REAL RUN: this sends real chat messages; the model calls spend real provider tokens and every call writes chat and usage rows.'
Write-Host ("  gateway {0}, portal {1}, {2} rounds x {3} cases = {4} calls, delay {5} ms, at most {6} sends in 60 s" -f $base, $Portal, $roundCount, $cases.Count, $callsPlanned, $delayValue, $perMinute)
Write-Host ''

$calls = New-Object System.Collections.Generic.List[object]
$sendTimes = New-Object System.Collections.Generic.Queue[long]
$clock = [System.Diagnostics.Stopwatch]::StartNew()
$runStartUtc = [DateTime]::UtcNow
$roundWindows = @{}
$failures = 0
$aborted = $false

for ($round = 1; $round -le $roundCount -and -not $aborted; $round++) {
    $conversations = @{}
    $roundStart = [DateTime]::UtcNow
    foreach ($c in $cases) {
        # keep at most $perMinute sends in any 60 seconds
        while ($true) {
            while ($sendTimes.Count -gt 0 -and ($clock.ElapsedMilliseconds - $sendTimes.Peek()) -ge 60000) { [void]$sendTimes.Dequeue() }
            if ($sendTimes.Count -lt $perMinute) { break }
            Start-Sleep -Milliseconds ([int][math]::Max(200, 60000 - ($clock.ElapsedMilliseconds - $sendTimes.Peek()) + 50))
        }
        $body = [ordered]@{ message = $c.Message; routePath = $c.Route }
        if ($c.FollowUpOf -and $conversations.ContainsKey($c.FollowUpOf)) { $body['conversationId'] = $conversations[$c.FollowUpOf] }
        $attempt = 0; $answer = $null
        $startedUtc = [DateTime]::UtcNow
        $watch = [System.Diagnostics.Stopwatch]::StartNew()
        while ($true) {
            $attempt++
            $sendTimes.Enqueue($clock.ElapsedMilliseconds)
            $answer = Invoke-Gateway 'POST' $ChatPath $userToken $body
            if ($answer.Status -eq 429 -and $attempt -le $RateLimitRetries) { Start-Sleep -Milliseconds $RateLimitWaitMs; continue }
            break
        }
        $watch.Stop()
        $data = if ($answer.Body) { Get-Property $answer.Body 'resultData' } else { $null }
        $ok = ($answer.Status -eq 200 -and $null -ne $data)
        $record = [pscustomobject]@{
            Round = $round; Case = $c.Id; Kind = $c.Kind; Route = $c.Route; Lang = $c.Lang; Status = $answer.Status; Ok = $ok; Ms = [int]$watch.ElapsedMilliseconds; Attempts = $attempt
            IsFromFaq = [bool](Get-Property $data 'isFromFaq' $false); IsBlocked = [bool](Get-Property $data 'isBlocked' $false); IsRefused = [bool](Get-Property $data 'isRefused' $false)
            ReplyLength = ([string](Get-Property $data 'reply' '')).Length; ConversationId = [long](Get-Property $data 'conversationId' 0)
            StartedUtc = $startedUtc.ToString('o'); Error = $(if ($ok) { $null } else { $answer.Error })
        }
        $calls.Add($record)
        if ($ok -and $record.ConversationId -gt 0) { $conversations[$c.Id] = $record.ConversationId }
        $source = if (-not $ok) { 'FAILED' } elseif ($record.IsBlocked) { 'blocked' } elseif ($record.IsRefused) { 'refused' } elseif ($record.IsFromFaq) { 'faq' } else { 'model' }
        Write-Host ('  round {0} {1,-4} {2,-14} http {3} {4,-8} {5,6} ms  reply {6} chars{7}' -f $round, $c.Id, $c.Route, $answer.Status, $source, $record.Ms, $record.ReplyLength, $(if (-not $ok -and $answer.Error) { '  (' + $answer.Error + ')' } else { '' }))
        if (-not $ok) {
            $failures++
            if ($calls.Count -eq 1 -or $answer.Status -eq 401 -or $answer.Status -eq 403) { Write-Host '  The first call failed or the token is refused: stopping, every other call would fail the same way.'; $aborted = $true; break }
        }
        if ($delayValue -gt 0) { Start-Sleep -Milliseconds $delayValue }
    }
    $roundWindows[$round] = @{ Start = $roundStart; End = [DateTime]::UtcNow }
}
$runEndUtc = [DateTime]::UtcNow

# ---- client-side figures ----------------------------------------------------------------------------------------------------------------------------------------------------------
function Get-ClientFigures($Rows) {
    $rows = @($Rows)
    $okRows = @($rows | Where-Object { $_.Ok })
    $faq = @($okRows | Where-Object { $_.IsFromFaq }).Count
    $modelLike = @($okRows | Where-Object { -not $_.IsFromFaq -and -not $_.IsBlocked -and -not $_.IsRefused })
    $avg = { param($set) if (@($set).Count -eq 0) { return $null } else { return [math]::Round((@($set) | Measure-Object -Property Ms -Average).Average, 0) } }
    return [pscustomobject]@{
        Calls = $okRows.Count; Failed = $rows.Count - $okRows.Count; Faq = $faq; Blocked = @($okRows | Where-Object { $_.IsBlocked }).Count; Refused = @($okRows | Where-Object { $_.IsRefused }).Count
        Model = $modelLike.Count; FaqShare = $(if ($okRows.Count -gt 0) { [math]::Round(100.0 * $faq / $okRows.Count, 1) } else { 0 })
        AvgMsModel = (& $avg $modelLike); AvgMsFaq = (& $avg @($okRows | Where-Object { $_.IsFromFaq }))
    }
}

# ---- usage rows -------------------------------------------------------------------------------------------------------------------------------------------------------------------
$usageRows = New-Object System.Collections.Generic.List[object]
$usageNote = $null
$daySummary = $null
if (-not $staffBearer) { $usageNote = 'No staff token (CC_AI_STAFF_TOKEN): the token figures are skipped; only the client-side figures are shown.' }
elseif ($calls.Count -eq 0) { $usageNote = 'No call was made: nothing to read.' }
else {
    $windowStart = $runStartUtc.AddSeconds(-$ClockToleranceSeconds)
    $windowEnd = $runEndUtc.AddSeconds($ClockToleranceSeconds)
    $dateFrom = $windowStart.ToString('yyyy-MM-dd'); $dateTo = $windowEnd.ToString('yyyy-MM-dd')
    $done = $false
    for ($page = 1; $page -le $UsageMaxPages -and -not $done; $page++) {
        $query = "?DateFrom=$dateFrom&DateTo=$dateTo&PageNumber=$page&PageSize=$UsagePageSize&SortBy=CreatedAt&SortDescending=true"
        if ($accountFilter -gt 0) { $query += "&AccountId=$accountFilter" }
        $answer = Invoke-Gateway 'GET' "$UsageListPath$query" $staffBearer
        $data = if ($answer.Body) { Get-Property $answer.Body 'resultData' } else { $null }
        if ($answer.Status -ne 200 -or $null -eq $data) { $usageNote = "The usage list could not be read (HTTP $($answer.Status)$(if ($answer.Error) { ': ' + $answer.Error })): the token figures are skipped."; $usageRows.Clear(); break }
        $items = @(Get-Property $data 'items' @())
        foreach ($row in $items) {
            $created = [DateTime]$row.createdAt
            if ($created.Kind -eq [DateTimeKind]::Local) { $created = $created.ToUniversalTime() } else { $created = [DateTime]::SpecifyKind($created, [DateTimeKind]::Utc) }
            if ($created -lt $windowStart) { $done = $true; continue }
            if ($created -le $windowEnd) { $usageRows.Add([pscustomobject]@{ CreatedUtc = $created; Source = [int]$row.source; Outcome = [int]$row.outcome; Input = [long]$row.inputTokens; Output = [long]$row.outputTokens; CacheRead = [long]$row.cacheReadTokens; CacheWrite = [long]$row.cacheWriteTokens; Weighted = [long]$row.weightedTokens; Saved = [long]$row.savedTokens; Cost = $(if ($null -ne $row.cost) { [decimal]$row.cost } else { $null }); IsEstimated = [bool]$row.isEstimated }) }
        }
        if ($items.Count -lt $UsagePageSize) { $done = $true }
    }
    if (-not $usageNote) {
        $summaryQuery = "?DateFrom=$dateFrom&DateTo=$dateTo&PageNumber=1&PageSize=1"
        $s = Invoke-Gateway 'GET' "$UsageSummaryPath$summaryQuery" $staffBearer
        if ($s.Status -eq 200 -and $s.Body) { $sd = Get-Property $s.Body 'resultData'; if ($sd) { $daySummary = Get-Property $sd 'totals' } }
    }
}

function Get-UsageFigures($Rows) {
    $rows = @($Rows)
    $model = @($rows | Where-Object { $_.Source -eq 1 })
    $modelOk = @($model | Where-Object { $_.Outcome -eq 1 })
    $faq = @($rows | Where-Object { $_.Source -eq 2 })
    $sum = { param($set, $name) $t = 0L; foreach ($i in @($set)) { $t += [long]$i.$name }; return $t }
    $in = & $sum $modelOk 'Input'; $out = & $sum $modelOk 'Output'; $read = & $sum $modelOk 'CacheRead'; $write = & $sum $modelOk 'CacheWrite'
    $priced = @($model | Where-Object { $null -ne $_.Cost })
    $cost = [decimal]0; foreach ($p in $priced) { $cost += $p.Cost }
    return [pscustomobject]@{
        Rows = $rows.Count; ModelRows = $model.Count; ModelOk = $modelOk.Count; FaqRows = $faq.Count
        AvgInput = $(if ($modelOk.Count -gt 0) { [math]::Round($in / [double]$modelOk.Count, 1) } else { $null }); AvgOutput = $(if ($modelOk.Count -gt 0) { [math]::Round($out / [double]$modelOk.Count, 1) } else { $null })
        Input = $in; Output = $out; CacheRead = $read; CacheWrite = $write
        HitRatio = $(if (($in + $read + $write) -gt 0) { [math]::Round($read / [double]($in + $read + $write), 4) } else { $null })
        Weighted = (& $sum $rows 'Weighted'); Saved = (& $sum $rows 'Saved'); Cost = $cost; PricedRows = $priced.Count; UnpricedRows = $model.Count - $priced.Count
        Estimated = @($rows | Where-Object { $_.IsEstimated }).Count
    }
}

# ---- report -----------------------------------------------------------------------------------------------------------------------------------------------------------------------
function Format-Value($Value, [string]$Format = '{0:N0}') { if ($null -eq $Value) { return 'n/a' }; return ($Format -f $Value) }

$overall = Get-ClientFigures $calls.ToArray()
Write-Host ''
Write-Host ('================ Token measurement: portal {0}, {1} round(s), {2} calls ================' -f $Portal, $roundCount, $calls.Count)
Write-Host ('Run window (UTC): {0} to {1}' -f $runStartUtc.ToString('yyyy-MM-dd HH:mm:ss'), $runEndUtc.ToString('yyyy-MM-dd HH:mm:ss'))
Write-Host ''
Write-Host 'Client side (what the chat answered)'
Write-Host ('  calls answered (HTTP 200)   : {0}   failed: {1}' -f $overall.Calls, $overall.Failed)
Write-Host ('  model answers               : {0}   (average {1} ms)' -f $overall.Model, (Format-Value $overall.AvgMsModel))
Write-Host ('  FAQ answers                 : {0}   (average {1} ms)' -f $overall.Faq, (Format-Value $overall.AvgMsFaq))
Write-Host ('  blocked / refused           : {0} / {1}' -f $overall.Blocked, $overall.Refused)
Write-Host ('  FAQ share                   : {0} %' -f $overall.FaqShare)

$usageOverall = $null
$usageByRound = @{}
if ($usageNote) { Write-Host ''; Write-Host $usageNote }
else {
    $usageOverall = Get-UsageFigures $usageRows.ToArray()
    Write-Host ''
    Write-Host 'Usage report (the rows of the run window)'
    Write-Host ('  usage rows                  : {0}   model rows {1} (ok {2}), FAQ rows {3}   (calls answered: {4})' -f $usageOverall.Rows, $usageOverall.ModelRows, $usageOverall.ModelOk, $usageOverall.FaqRows, $overall.Calls)
    if ($usageOverall.Rows -ne $overall.Calls) { Write-Host '  NOTE: the number of rows differs from the calls answered (other traffic in the window, a refused message writes no row, or a row was written after the read). Pass -AccountId to narrow the rows.' }
    Write-Host ('  average input tokens        : {0}   (uncached input per model call)' -f (Format-Value $usageOverall.AvgInput '{0:N1}'))
    Write-Host ('  average output tokens       : {0}' -f (Format-Value $usageOverall.AvgOutput '{0:N1}'))
    Write-Host ('  cache read tokens           : {0}   cache write tokens: {1}' -f (Format-Value $usageOverall.CacheRead), (Format-Value $usageOverall.CacheWrite))
    Write-Host ('  cache hit ratio             : {0}   (read / (input + read + write))' -f $(if ($null -ne $usageOverall.HitRatio) { '{0:P1}' -f $usageOverall.HitRatio } else { 'n/a (no model tokens)' }))
    Write-Host ('  total weighted tokens       : {0}' -f (Format-Value $usageOverall.Weighted))
    Write-Host ('  tokens saved by the FAQ     : {0}   (SavedTokens as reported: an estimate per FAQ answer)' -f (Format-Value $usageOverall.Saved))
    Write-Host ('  estimated cost              : {0}{1}' -f $(if ($usageOverall.PricedRows -gt 0) { '{0:N6}' -f $usageOverall.Cost } else { 'n/a (the model has no price row)' }), $(if ($usageOverall.UnpricedRows -gt 0 -and $usageOverall.PricedRows -gt 0) { "   ($($usageOverall.UnpricedRows) model rows have no price)" } else { '' }))
    if ($usageOverall.Estimated -gt 0) { Write-Host ("  NOTE: {0} row(s) are estimated by the service (the provider sent no token counts)." -f $usageOverall.Estimated) }
    if ($daySummary) { Write-Host ('  cross-check, whole UTC day, every account: requests {0}, FAQ answers {1}, weighted {2}, saved {3}, cache hit ratio {4}' -f (Get-Property $daySummary 'requests' 0), (Get-Property $daySummary 'faqAnswerCount' 0), (Get-Property $daySummary 'weightedTokens' 0), (Get-Property $daySummary 'savedTokens' 0), (Get-Property $daySummary 'cacheHitRatio' 'n/a')) }
}

Write-Host ''
Write-Host 'Per round'
Write-Host ('  {0,-6} {1,6} {2,5} {3,6} {4,9} {5,10} {6,10} {7,9} {8,7} {9,10} {10,9}' -f 'Round', 'Calls', 'FAQ', 'Model', 'AvgInput', 'AvgOutput', 'CacheRead', 'CacheWr', 'Hit %', 'Weighted', 'Saved')
$roundSummaries = New-Object System.Collections.Generic.List[object]
foreach ($r in 1..$roundCount) {
    $rc = Get-ClientFigures @($calls.ToArray() | Where-Object { $_.Round -eq $r })
    $u = $null
    if (-not $usageNote -and $roundWindows.ContainsKey($r)) {
        $from = $roundWindows[$r].Start.AddSeconds(-$ClockToleranceSeconds); $to = $roundWindows[$r].End.AddSeconds($ClockToleranceSeconds)
        $u = Get-UsageFigures @($usageRows | Where-Object { $_.CreatedUtc -ge $from -and $_.CreatedUtc -le $to })
    }
    $roundSummaries.Add([pscustomobject]@{ Round = $r; Client = $rc; Usage = $u })
    if ($null -ne $u) { Write-Host ('  {0,-6} {1,6} {2,5} {3,6} {4,9} {5,10} {6,10} {7,9} {8,7} {9,10} {10,9}' -f $r, $rc.Calls, $rc.Faq, $rc.Model, (Format-Value $u.AvgInput '{0:N0}'), (Format-Value $u.AvgOutput '{0:N0}'), (Format-Value $u.CacheRead), (Format-Value $u.CacheWrite), $(if ($null -ne $u.HitRatio) { '{0:P0}' -f $u.HitRatio } else { 'n/a' }), (Format-Value $u.Weighted), (Format-Value $u.Saved)) }
    else { Write-Host ('  {0,-6} {1,6} {2,5} {3,6} {4,9} {5,10} {6,10} {7,9} {8,7} {9,10} {10,9}' -f $r, $rc.Calls, $rc.Faq, $rc.Model, 'n/a', 'n/a', 'n/a', 'n/a', 'n/a', 'n/a', 'n/a') }
}

Write-Host ''
Write-Host 'How to read this'
Write-Host '  FAQ effect : the FAQ answers only questions that staff PROMOTED. Run round 1, promote the top questions on the Top Questions page of the Acutis portal (this script never creates FAQ entries),'
Write-Host '               then run again: the FAQ share rises and the weighted tokens of the second run fall by about the Saved figure. Round 2 of the same run shows a FAQ effect only for entries that already existed.'
Write-Host '  Cache effect: the provider cache lives about 5 minutes. Run two rounds within 5 minutes (the default): round 1 writes the stable prefix (cache write), round 2 reads it (cache read, higher hit ratio,'
Write-Host '               lower weighted tokens per model call). A zero cache read means the prefix was below the minimum size (see scripts/ai-knowledge/Measure-AIPromptSize.ps1) or the model has no cache.'
Write-Host '  Concise answers and history compaction show in the average output and input tokens: compare two runs with the setting on and off, never the rounds of one run.'

# ---- result file ------------------------------------------------------------------------------------------------------------------------------------------------------------------
if ($outFull) {
    $folder = Split-Path -Parent $outFull
    if ($folder -and -not (Test-Path -LiteralPath $folder)) { New-Item -ItemType Directory -Force -Path $folder | Out-Null }
    $utf8 = New-Object System.Text.UTF8Encoding($false)
    if ([System.IO.Path]::GetExtension($outFull).ToLowerInvariant() -eq '.csv') {
        $csv = ($calls | Select-Object Round, Case, Kind, Route, Lang, Status, Ok, Ms, Attempts, IsFromFaq, IsBlocked, IsRefused, ReplyLength, ConversationId, StartedUtc, Error | ConvertTo-Csv -NoTypeInformation) -join "`r`n"
        [System.IO.File]::WriteAllText($outFull, $csv + "`r`n", $utf8)
    }
    else {
        $doc = [ordered]@{
            run = [ordered]@{ portal = $Portal; rounds = $roundCount; casesPerRound = $cases.Count; delayMs = $delayValue; maxPerMinute = $perMinute; gateway = $base; startedUtc = $runStartUtc.ToString('o'); endedUtc = $runEndUtc.ToString('o'); usageRead = ($null -ne $usageOverall); usageNote = $usageNote }
            client = $overall; usage = $usageOverall; rounds = $roundSummaries.ToArray(); calls = $calls.ToArray(); usageRows = $usageRows.ToArray()
        }
        [System.IO.File]::WriteAllText($outFull, ($doc | ConvertTo-Json -Depth 8), $utf8)
    }
    Write-Host ''
    Write-Host "Result file written: $outFull"
}

if ($failures -gt 0) { [Console]::Error.WriteLine("$failures call(s) failed unexpectedly."); exit 1 }
exit 0
