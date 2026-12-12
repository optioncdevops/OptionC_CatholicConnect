<#
.SYNOPSIS
    Self-check of the token measurement tools (no Pester, no key, no real provider, no database): Measure-AITokens.ps1 (dry run, the parameter refusals, the secret never printed, a run against a FAKE
    local gateway) and scripts/ai-knowledge/Measure-AIPromptSize.ps1 (the offline estimator on the committed snapshots).

.DESCRIPTION
    The fake gateway is a small HttpListener on localhost that plays the chat and the usage list with invented numbers. It proves that the runner sends the right requests, reads the replies, matches the
    usage rows and prints the table; the numbers it prints here are NOT measurements of the real chat. Nothing is written inside the repository. Prints PASS or FAIL per check; exit code 1 when any
    check fails, 0 otherwise. Takes about one minute (the estimator runs the extractor twice).

.EXAMPLE
    powershell -NoProfile -File Source\Tests\E2E\AIAssistant\token-savings\Test-MeasureAITokens.ps1
#>
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2.0

$here = $PSScriptRoot
$repo = (Resolve-Path (Join-Path $here '..\..\..\..\..')).Path
$runner = Join-Path $here 'Measure-AITokens.ps1'
$estimator = Join-Path $repo 'scripts\ai-knowledge\Measure-AIPromptSize.ps1'
$extractor = Join-Path $repo 'scripts\ai-knowledge\Build-AIKnowledge.ps1'
$powershellExe = (Get-Process -Id $PID).Path
$fakeUserToken = 'FAKE-USER-' + [Guid]::NewGuid().ToString('N')
$fakeStaffToken = 'FAKE-STAFF-' + [Guid]::NewGuid().ToString('N')
$work = Join-Path ([System.IO.Path]::GetTempPath()) ('measure-ai-tokens-test-' + [Guid]::NewGuid().ToString('N').Substring(0, 8))
New-Item -ItemType Directory -Force -Path $work | Out-Null

$script:checks = 0
$script:failures = 0
function Test-Check([string]$Name, [bool]$Condition, [string]$Detail = '') {
    $script:checks++
    if ($Condition) { Write-Host ("PASS  {0}" -f $Name) }
    else { $script:failures++; Write-Host ("FAIL  {0}  {1}" -f $Name, $Detail) }
}

# Runs a script in a child PowerShell; returns the exit code and all its output (stdout and stderr) as one text.
function Invoke-Child([string]$Script, [string[]]$Arguments = @()) {
    $previous = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
    try { $lines = @(& $powershellExe -NoProfile -File $Script @Arguments 2>&1 | ForEach-Object { "$_" }) } finally { $ErrorActionPreference = $previous }
    return [pscustomobject]@{ Exit = $LASTEXITCODE; Text = ($lines -join "`n") }
}

function Get-Number([string]$Text, [string]$Pattern) {
    $m = [regex]::Match($Text, $Pattern)
    if (-not $m.Success) { return $null }
    return [long]($m.Groups[1].Value -replace '[,\.\s]', '')
}

try {
    # ---- syntax -------------------------------------------------------------------------------------------------------------------------------------------------------------------
    foreach ($f in @($runner, $estimator, $extractor, $PSCommandPath)) {
        $errors = $null; $tokens = $null
        [void][System.Management.Automation.Language.Parser]::ParseFile($f, [ref]$tokens, [ref]$errors)
        Test-Check ("parses without errors: " + (Split-Path -Leaf $f)) ($errors.Count -eq 0) (($errors | ForEach-Object { $_.ToString() }) -join '; ')
        $bytes = [System.IO.File]::ReadAllBytes($f)
        $ascii = -not ($bytes | Where-Object { $_ -gt 127 } | Select-Object -First 1)
        Test-Check ("ASCII text, no BOM: " + (Split-Path -Leaf $f)) $ascii
    }
    $casesDoc = [System.IO.File]::ReadAllText((Join-Path $here 'cases.json'), [System.Text.Encoding]::UTF8) | ConvertFrom-Json
    $diocese = @($casesDoc.cases | Where-Object { -not $_.PSObject.Properties['portals'] -or @($_.portals) -contains 'Diocese' }).Count
    Test-Check 'cases.json: 12 to 20 cases per portal, a repeat, a variant, a paraphrase, 2 follow-ups, Spanish' ($diocese -ge 12 -and $diocese -le 20 -and @($casesDoc.cases | Where-Object { $_.kind -eq 'exact' }).Count -ge 1 -and @($casesDoc.cases | Where-Object { $_.kind -eq 'variant' }).Count -ge 1 -and @($casesDoc.cases | Where-Object { $_.kind -eq 'paraphrase' }).Count -ge 1 -and @($casesDoc.cases | Where-Object { $_.kind -eq 'followup' }).Count -eq 2 -and @($casesDoc.cases | Where-Object { $_.lang -eq 'es' }).Count -ge 3) "diocese cases $diocese"

    # ---- dry run and refusals (no network) ----------------------------------------------------------------------------------------------------------------------------------------
    $env:CC_AI_USER_TOKEN = $fakeUserToken
    $env:CC_AI_STAFF_TOKEN = $fakeStaffToken
    $dry = Invoke-Child $runner @('-Portal', 'Diocese')
    Test-Check 'dry run is the default: exit 0, says DRY RUN, 30 calls planned, no call was made' ($dry.Exit -eq 0 -and $dry.Text -match 'DRY RUN' -and $dry.Text -match 'calls in total 30' -and $dry.Text -notmatch 'REAL RUN') ("exit $($dry.Exit)")
    Test-Check 'dry run never prints a token' (-not $dry.Text.Contains($fakeUserToken) -and -not $dry.Text.Contains($fakeStaffToken))
    Test-Check 'dry run reports that the tokens are set, without their value' ($dry.Text -match 'portal user token: set' -and $dry.Text -match 'staff token is set')
    $dryParish = Invoke-Child $runner @('-Portal', 'Parish', '-Rounds', '3')
    Test-Check 'dry run Parish, 3 rounds: 45 calls, the Parish-only case is listed, the Diocese-only case is not' ($dryParish.Exit -eq 0 -and $dryParish.Text -match 'calls in total 45' -and $dryParish.Text -match '\bp01\b' -and $dryParish.Text -notmatch '\bd01\b')

    $refuse = Invoke-Child $runner @('-GatewayUrl', 'https://example.com', '-Run')
    Test-Check 'non-local gateway without -AllowNonLocal: exit 2 and a clear refusal' ($refuse.Exit -eq 2 -and $refuse.Text -match 'refusing the gateway host') ("exit $($refuse.Exit)")
    Test-Check 'the refusal does not print a token' (-not $refuse.Text.Contains($fakeUserToken))
    $refuseDry = Invoke-Child $runner @('-GatewayUrl', 'http://10.1.2.3:5080')
    Test-Check 'non-local gateway is refused in a dry run too' ($refuseDry.Exit -eq 2)
    $allow = Invoke-Child $runner @('-GatewayUrl', 'https://example.com', '-AllowNonLocal')
    Test-Check '-AllowNonLocal lets a non-local dry run pass (nothing is sent)' ($allow.Exit -eq 0 -and $allow.Text -match 'DRY RUN')
    Test-Check 'localhost, 127.0.0.1 and ::1 are local' ((Invoke-Child $runner @('-GatewayUrl', 'http://127.0.0.1:5080')).Exit -eq 0 -and (Invoke-Child $runner @('-GatewayUrl', 'http://localhost:5080')).Exit -eq 0 -and (Invoke-Child $runner @('-GatewayUrl', 'http://[::1]:5080')).Exit -eq 0)

    $env:CC_AI_USER_TOKEN = ''
    $noToken = Invoke-Child $runner @('-Run')
    Test-Check 'missing user token with -Run: exit 2, message names CC_AI_USER_TOKEN, nothing sent' ($noToken.Exit -eq 2 -and $noToken.Text -match 'CC_AI_USER_TOKEN' -and $noToken.Text -notmatch 'REAL RUN') ("exit $($noToken.Exit)")
    Test-Check 'missing-token message prints no token' (-not $noToken.Text.Contains($fakeStaffToken))
    $env:CC_AI_USER_TOKEN = $fakeUserToken

    foreach ($bad in @(@('-Rounds', '0'), @('-Rounds', '21'), @('-Rounds', 'abc'), @('-DelayMs', '-1'), @('-MaxPerMinute', '21'), @('-Portal', 'Event'), @('-Run', '-DryRun'), @('-AccountId', 'x'))) {
        $r = Invoke-Child $runner $bad
        Test-Check ("bad parameter ({0}): exit 2" -f ($bad -join ' ')) ($r.Exit -eq 2) ("exit $($r.Exit)")
    }
    Test-Check 'an -OutFile inside the repository is refused (exit 2)' ((Invoke-Child $runner @('-OutFile', (Join-Path $repo 'run.json'))).Exit -eq 2)
    Test-Check 'an -OutFile with another extension is refused (exit 2)' ((Invoke-Child $runner @('-OutFile', (Join-Path $work 'run.txt'))).Exit -eq 2)

    # ---- a run against a FAKE gateway ---------------------------------------------------------------------------------------------------------------------------------------------
    $fakeServer = {
        param([int]$Port, [string]$Mode, [string]$UserToken, [string]$StaffToken)
        $listener = New-Object System.Net.HttpListener
        $listener.Prefixes.Add("http://localhost:$Port/")
        $listener.Start()
        $seen = @{}; $calls = 0; $rows = New-Object System.Collections.Generic.List[object]; $stats = @{ ChatWithoutAuth = 0; WrongPath = 0 }
        $send = {
            param($context, [int]$Status, $Payload)
            $json = $Payload | ConvertTo-Json -Depth 6 -Compress
            $bytes = [System.Text.Encoding]::UTF8.GetBytes($json)
            $context.Response.StatusCode = $Status; $context.Response.ContentType = 'application/json'
            $context.Response.OutputStream.Write($bytes, 0, $bytes.Length); $context.Response.Close()
        }
        while ($listener.IsListening) {
            $context = $listener.GetContext()
            $path = $context.Request.Url.AbsolutePath
            $auth = $context.Request.Headers['Authorization']
            if ($path -eq '/stop') { & $send $context 200 @{ ok = $true }; break }
            if ($path -eq '/health') { & $send $context 200 @{ ok = $true }; continue }
            if ($path -eq '/ai-assistant/api/v1/AIChat/SendAIChatMessage' -and $context.Request.HttpMethod -eq 'POST') {
                if ($auth -ne "Bearer $UserToken") { $stats.ChatWithoutAuth++; & $send $context 401 @{ statusCode = 401; statusMessage = 'Unauthorized.' }; continue }
                if ($Mode -eq 'fail') { & $send $context 503 @{ statusCode = 503; statusMessage = 'The assistant cannot answer now.' }; continue }
                $reader = New-Object System.IO.StreamReader($context.Request.InputStream, [System.Text.Encoding]::UTF8)
                $body = $reader.ReadToEnd() | ConvertFrom-Json
                $key = (([string]$body.message).ToLowerInvariant().Normalize([System.Text.NormalizationForm]::FormD) -replace '\p{Mn}', '' -replace '[^\p{L}\p{N}]+', ' ').Trim() + '|' + $body.routePath
                $calls++
                $faq = $seen.ContainsKey($key)
                $seen[$key] = $true
                $conversation = if ($body.PSObject.Properties['conversationId'] -and $body.conversationId) { [long]$body.conversationId } else { [long](1000 + $calls) }
                $created = [DateTime]::UtcNow.ToString('yyyy-MM-ddTHH:mm:ss.fff')
                if ($faq) { $rows.Add(@{ createdAt = $created; source = 2; outcome = 1; inputTokens = 0; outputTokens = 0; cacheReadTokens = 0; cacheWriteTokens = 0; weightedTokens = 0; savedTokens = 600; cost = $null; isEstimated = $false }) }
                else { $first = ($calls -le 15); $rows.Add(@{ createdAt = $created; source = 1; outcome = 1; inputTokens = 500; outputTokens = 100; cacheReadTokens = $(if ($first) { 0 } else { 300 }); cacheWriteTokens = $(if ($first) { 300 } else { 0 }); weightedTokens = 800; savedTokens = 0; cost = 0.002; isEstimated = $false }) }
                & $send $context 200 @{ statusCode = 200; statusMessage = 'Ok.'; resultData = @{ conversationId = $conversation; reply = 'Fake reply of 24 chars.'; isBlocked = $false; isRefused = $false; warningText = ''; language = 'en'; isFromFaq = $faq } }
                continue
            }
            if ($path -eq '/ai-assistant/api/v1/AIUsage/GetAIUsageList') {
                if ($auth -ne "Bearer $StaffToken") { & $send $context 403 @{ statusCode = 403; statusMessage = 'Staff only.' }; continue }
                $ordered = @($rows.ToArray() | Sort-Object { $_.createdAt } -Descending)
                & $send $context 200 @{ statusCode = 200; statusMessage = 'Ok.'; resultData = @{ items = $ordered; totalCount = $ordered.Count } }
                continue
            }
            if ($path -eq '/ai-assistant/api/v1/AIUsage/GetAIUsageSummary') {
                & $send $context 200 @{ statusCode = 200; statusMessage = 'Ok.'; resultData = @{ items = @(); totalCount = 0; totals = @{ requests = $rows.Count; faqAnswerCount = @($rows | Where-Object { $_.source -eq 2 }).Count; weightedTokens = 0; savedTokens = 0; cacheHitRatio = $null } } }
                continue
            }
            $stats.WrongPath++
            & $send $context 404 @{ statusCode = 404; statusMessage = 'No such path.' }
        }
        $listener.Stop()
    }
    function Start-FakeGateway([string]$Mode) {
        $port = Get-Random -Minimum 21000 -Maximum 39000
        $job = Start-Job -ScriptBlock $fakeServer -ArgumentList $port, $Mode, $fakeUserToken, $fakeStaffToken
        $ready = $false
        for ($i = 0; $i -lt 40 -and -not $ready; $i++) {
            Start-Sleep -Milliseconds 250
            try { [void](Invoke-WebRequest -Uri "http://localhost:$port/health" -UseBasicParsing -TimeoutSec 3); $ready = $true } catch { if ($job.State -eq 'Failed' -or $job.State -eq 'Completed') { break } }
        }
        return [pscustomobject]@{ Job = $job; Port = $port; Ready = $ready }
    }
    function Stop-FakeGateway($Fake) {
        try { [void](Invoke-WebRequest -Uri "http://localhost:$($Fake.Port)/stop" -UseBasicParsing -TimeoutSec 3) } catch { }
        Wait-Job -Job $Fake.Job -Timeout 5 | Out-Null
        Remove-Job -Job $Fake.Job -Force -ErrorAction SilentlyContinue
    }

    $csvFile = Join-Path $work 'result\run.csv'
    $fake = Start-FakeGateway 'ok'
    Test-Check 'fake gateway started on localhost' $fake.Ready
    if ($fake.Ready) {
        $resultFile = Join-Path $work 'result\run.json'
        $real = Invoke-Child $runner @('-GatewayUrl', "http://localhost:$($fake.Port)", '-Portal', 'Diocese', '-Rounds', '2', '-DelayMs', '0', '-MaxPerMinute', '20', '-Run', '-OutFile', $resultFile)
        Stop-FakeGateway $fake
        Test-Check 'run against the fake gateway: exit 0' ($real.Exit -eq 0) ("exit $($real.Exit): " + ($real.Text -split "`n" | Select-Object -Last 4) -join ' | ')
        Test-Check 'the run never prints a token' (-not $real.Text.Contains($fakeUserToken) -and -not $real.Text.Contains($fakeStaffToken))
        Test-Check 'the run says REAL RUN and sends 30 calls (15 cases x 2 rounds), all answered' ($real.Text -match 'REAL RUN' -and $real.Text -match 'calls answered \(HTTP 200\)\s*:\s*30\s+failed: 0')
        # round 1: 15 first-time questions, 0 FAQ. round 2: the same 15 questions in the same wording are repeats; the fake treats an identical normalized text on the same route as a FAQ hit.
        # The fake normalizes case and punctuation, so c02 (variant of c01) is a hit already in round 1 and c06 (exact repeat of c05) too, c08 (variant of c07): 3 FAQ answers in round 1, 15 in round 2.
        $faqAnswers = Get-Number $real.Text 'FAQ answers\s*:\s*(\d+)'
        Test-Check 'FAQ answers counted from the replies (fake rules: 3 in round 1 + 15 in round 2 = 18)' ($faqAnswers -eq 18) "got $faqAnswers"
        Test-Check 'FAQ share printed (18 of 30 = 60 %)' ($real.Text -match 'FAQ share\s*:\s*60 %')
        Test-Check 'usage rows matched to the run window (30 rows, 12 model, 18 FAQ)' ($real.Text -match 'usage rows\s*:\s*30\s+model rows 12 \(ok 12\), FAQ rows 18')
        Test-Check 'tokens saved by the FAQ = 18 x 600 = 10,800' ((Get-Number $real.Text 'tokens saved by the FAQ\s*:\s*([\d,\.]+)') -eq 10800)
        Test-Check 'average input / output tokens of the model rows (500 / 100)' ($real.Text -match 'average input tokens\s*:\s*500\.0' -and $real.Text -match 'average output tokens\s*:\s*100\.0')
        Test-Check 'cache write 300 x 12 model rows in round 1... (fake: first 15 calls write, later calls read): totals printed' ($real.Text -match 'cache read tokens\s*:\s*\d' -and $real.Text -match 'cache hit ratio\s*:\s*\d')
        Test-Check 'total weighted tokens = 12 x 800 = 9,600' ((Get-Number $real.Text 'total weighted tokens\s*:\s*([\d,\.]+)') -eq 9600)
        Test-Check 'estimated cost printed (12 x 0.002 = 0.024)' ($real.Text -match 'estimated cost\s*:\s*0[\.,]024')
        Test-Check 'per-round table has the rounds 1 and 2 and the how-to-read notes' ($real.Text -match '(?m)^\s+1\s+15\s+3\s+12' -and $real.Text -match '(?m)^\s+2\s+15\s+15\s+0' -and $real.Text -match 'FAQ effect' -and $real.Text -match 'Cache effect')
        Test-Check 'result file written outside the repository, folder created' (Test-Path -LiteralPath $resultFile)
        if (Test-Path -LiteralPath $resultFile) {
            $json = [System.IO.File]::ReadAllText($resultFile, [System.Text.Encoding]::UTF8)
            Test-Check 'the result file holds no token' (-not $json.Contains($fakeUserToken) -and -not $json.Contains($fakeStaffToken))
            $doc = $json | ConvertFrom-Json
            Test-Check 'the result file has 30 calls and 30 usage rows' (@($doc.calls).Count -eq 30 -and @($doc.usageRows).Count -eq 30) ("calls $(@($doc.calls).Count)")
        }
    }

    $fake = Start-FakeGateway 'ok'
    if ($fake.Ready) {
        $csvRun = Invoke-Child $runner @('-GatewayUrl', "http://localhost:$($fake.Port)", '-Portal', 'Parish', '-Rounds', '1', '-DelayMs', '0', '-Run', '-OutFile', $csvFile)
        Test-Check 'Parish run, 1 round, CSV result written (15 calls plus the header)' ($csvRun.Exit -eq 0 -and $csvRun.Text -match 'REAL RUN' -and (Test-Path -LiteralPath $csvFile) -and @(Get-Content -LiteralPath $csvFile).Count -eq 16) ("exit $($csvRun.Exit)")
        $env:CC_AI_STAFF_TOKEN = ''
        $noStaff = Invoke-Child $runner @('-GatewayUrl', "http://localhost:$($fake.Port)", '-Portal', 'Parish', '-Rounds', '1', '-DelayMs', '0', '-Run')
        $env:CC_AI_STAFF_TOKEN = $fakeStaffToken
        Test-Check 'without CC_AI_STAFF_TOKEN: exit 0 and "No staff token" note, client figures only' ($noStaff.Exit -eq 0 -and $noStaff.Text -match 'No staff token' -and $noStaff.Text -match 'calls answered')
        Stop-FakeGateway $fake
    }
    else { Test-Check 'second fake gateway started' $false }

    $fake = Start-FakeGateway 'fail'
    if ($fake.Ready) {
        $failRun = Invoke-Child $runner @('-GatewayUrl', "http://localhost:$($fake.Port)", '-Rounds', '1', '-DelayMs', '0', '-Run')
        Stop-FakeGateway $fake
        Test-Check 'a provider failure (HTTP 503) makes the run stop early and exit 1' ($failRun.Exit -eq 1 -and $failRun.Text -match 'FAILED' -and $failRun.Text -match '503') ("exit $($failRun.Exit)")
    }
    else { Test-Check 'third fake gateway started' $false }
    $unreachable = Invoke-Child $runner @('-GatewayUrl', 'http://localhost:9', '-Rounds', '1', '-DelayMs', '0', '-Run')
    Test-Check 'an unreachable gateway is a failed call: exit 1, no token printed' ($unreachable.Exit -eq 1 -and -not $unreachable.Text.Contains($fakeUserToken)) ("exit $($unreachable.Exit)")

    # ---- the offline estimator ----------------------------------------------------------------------------------------------------------------------------------------------------
    $env:CC_AI_USER_TOKEN = ''; $env:CC_AI_STAFF_TOKEN = ''
    Test-Check 'estimator: -Portal X is a bad parameter (exit 2)' ((Invoke-Child $estimator @('-Portal', 'X')).Exit -eq 2)
    Test-Check 'estimator: -CacheMinPrefixTokens 0 is a bad parameter (exit 2)' ((Invoke-Child $estimator @('-CacheMinPrefixTokens', '0')).Exit -eq 2)
    $est = Invoke-Child $estimator
    Test-Check 'estimator on the committed snapshots: exit 0' ($est.Exit -eq 0) ("exit $($est.Exit): " + ($est.Text -split "`n" | Select-Object -Last 3) -join ' | ')
    $instr = Get-Number $est.Text 'instructions \(block 1\)\s*:\s*(\d+) tokens'
    $rules = Get-Number $est.Text 'rules pack\s+\(block 2\)\s*:\s*(\d+) tokens'
    Test-Check 'estimator: the instruction text was read from AIChatPrompt.cs (sane size 150 to 600 tokens)' ($null -ne $instr -and $instr -ge 150 -and $instr -le 600) "got $instr"
    Test-Check 'estimator: the 9 seeded locked rules were read from script 018 (sane size 150 to 800 tokens)' ($null -ne $rules -and $rules -ge 150 -and $rules -le 800 -and $est.Text -match 'the 9 seeded locked rules') "got $rules"
    foreach ($p in @(@('Diocese', 52), @('Parish', 84))) {
        $section = [regex]::Match($est.Text, "==== $($p[0]) portal ====(.*?)(?====|Summary)", 'Singleline').Value
        $pages = Get-Number $section 'pages with a route\s*:\s*(\d+)'
        $below = Get-Number $section 'BELOW the minimum \(1024\)\s*:\s*(\d+) of'
        $m = [regex]::Match($section, 'page pack tokens\s*:\s*min (\d+), median (\d+), p90 (\d+), max (\d+)')
        $ordered = $m.Success -and ([int]$m.Groups[1].Value -le [int]$m.Groups[2].Value) -and ([int]$m.Groups[2].Value -le [int]$m.Groups[3].Value) -and ([int]$m.Groups[3].Value -le [int]$m.Groups[4].Value) -and [int]$m.Groups[4].Value -gt 100
        Test-Check ("estimator {0}: {1} pages, equal to the committed snapshot" -f $p[0], $p[1]) ($pages -eq $p[1] -and $section -match 'equals the committed snapshot') "pages $pages"
        Test-Check ("estimator {0}: pack tokens min <= median <= p90 <= max, max above 100" -f $p[0]) $ordered
        Test-Check ("estimator {0}: pages below the minimum is a count between 1 and the page count" -f $p[0]) ($null -ne $below -and $below -ge 1 -and $below -le $p[1]) "below $below"
        Test-Check ("estimator {0}: lists 10 largest and 10 smallest pages" -f $p[0]) (([regex]::Matches($section, '(?m)^\s{6}/\S+\s+\d+\s+\d+\s+(yes|no)$')).Count -eq 20)
    }
    $one = Invoke-Child $estimator @('-Portal', 'Diocese', '-CacheMinPrefixTokens', '1')
    Test-Check 'estimator with a minimum of 1 token: 0 pages below' ($one.Exit -eq 0 -and $one.Text -match 'BELOW the minimum \(1\)\s*:\s*0 of 52')
    $big = Invoke-Child $estimator @('-Portal', 'Parish', '-CacheMinPrefixTokens', '100000')
    Test-Check 'estimator with a huge minimum: every page below' ($big.Exit -eq 0 -and $big.Text -match 'BELOW the minimum \(100000\)\s*:\s*84 of 84')
}
finally {
    Remove-Item Env:CC_AI_USER_TOKEN -ErrorAction SilentlyContinue
    Remove-Item Env:CC_AI_STAFF_TOKEN -ErrorAction SilentlyContinue
    Get-Job | Where-Object { $_.State -eq 'Running' } | Stop-Job -ErrorAction SilentlyContinue
    Get-Job | Remove-Job -Force -ErrorAction SilentlyContinue
    if (Test-Path -LiteralPath $work) { Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue }
}

Write-Host ''
Write-Host ("{0} checks, {1} failed" -f $script:checks, $script:failures)
if ($script:failures -gt 0) { exit 1 }
exit 0
