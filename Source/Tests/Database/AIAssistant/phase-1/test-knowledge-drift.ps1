# Offline drift check of the knowledge catalog (scripts/ai-knowledge/Test-AIKnowledgeDrift.ps1 and the -WriteSnapshot of Build-AIKnowledge.ps1): NO database is needed and nothing is written inside the repository
# (the snapshots under test are temporary copies). It proves that a snapshot is deterministic (two extractor runs give byte-identical files, in the stable layout, with no timestamp, machine path or secret),
# that the committed snapshots equal what the code gives now (exit 0), that a NEW, REMOVED or CHANGED page, a NEW, REMOVED or CHANGED endpoint, a changed glossary and changed totals are each reported (exit 1)
# with the next steps, that -Update rewrites a snapshot byte for byte, that a missing snapshot is a difference, and that an extractor that cannot run ends with exit 2.
# Run:  powershell -NoProfile -File test-knowledge-drift.ps1 [-Portal Diocese]   (about 2 minutes: eleven extractor runs)
param([ValidateSet('Diocese', 'Parish')][string]$Portal = 'Diocese')
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')).Path
$extractor = Join-Path $repo 'scripts\ai-knowledge\Build-AIKnowledge.ps1'
$drift = Join-Path $repo 'scripts\ai-knowledge\Test-AIKnowledgeDrift.ps1'
$committedDir = Join-Path $repo 'scripts\ai-knowledge\snapshots'
$name = $Portal.ToLowerInvariant()
$hostExe = (Get-Process -Id $PID).Path
$utf8 = New-Object System.Text.UTF8Encoding($false)
$work = Join-Path ([System.IO.Path]::GetTempPath()) ('ai-drift-test-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force -Path $work | Out-Null
$script:failures = 0
$script:checks = 0
function Test-Check([string]$Name, $Actual, $Expected) {
    $script:checks++
    if ("$Actual" -ne "$Expected") { $script:failures++; Write-Host "FAIL  $Name  expected [$Expected] got [$Actual]" -ForegroundColor Red } else { Write-Host "ok    $Name" }
}
function Test-True([string]$Name, [bool]$Condition) { Test-Check $Name $Condition $true }
# Runs a script in a child process; returns the exit code and all output as one text.
function Invoke-Child([string]$Script, [string[]]$Arguments) {
    $previous = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
    try { $text = (& $hostExe -NoProfile -File $Script @Arguments 2>&1 | ForEach-Object { "$_" }) -join "`n"; $code = $LASTEXITCODE } finally { $ErrorActionPreference = $previous }
    return [pscustomobject]@{ Code = $code; Text = $text }
}
function Read-Snapshot([string]$Path) { return [System.IO.File]::ReadAllText($Path, $utf8) | ConvertFrom-Json }
function Write-Snapshot([string]$Path, $Object) { [System.IO.File]::WriteAllText($Path, (ConvertTo-Json -InputObject $Object -Depth 12), $utf8) }

try {
    Write-Host "== $Portal" -ForegroundColor Cyan
    # ---- 1. the snapshot is deterministic and clean -------------------------------------------------------------------------------------------------------------------------
    $a = Join-Path $work 'a'; $b = Join-Path $work 'b'
    $r1 = Invoke-Child $extractor @('-Portal', $Portal, '-DryRun', '-WriteSnapshot', '-SnapshotDir', $a, '-OutDir', (Join-Path $work 'out1'))
    $r2 = Invoke-Child $extractor @('-Portal', $Portal, '-DryRun', '-WriteSnapshot', '-SnapshotDir', $b, '-OutDir', (Join-Path $work 'out2'))
    Test-Check 'the extractor with -WriteSnapshot exits 0 (twice)' "$($r1.Code)/$($r2.Code)" '0/0'
    $fa = Join-Path $a "$name.json"; $fb = Join-Path $b "$name.json"
    Test-True 'the snapshot file is written under the name of the portal' ((Test-Path -LiteralPath $fa) -and (Test-Path -LiteralPath $fb))
    $bytesA = [System.IO.File]::ReadAllBytes($fa); $bytesB = [System.IO.File]::ReadAllBytes($fb)
    Test-Check 'determinism: two runs produce byte-identical snapshots' ([System.Linq.Enumerable]::SequenceEqual([byte[]]$bytesA, [byte[]]$bytesB)) $true
    $text = [System.IO.File]::ReadAllText($fa, $utf8)
    Test-True 'layout: UTF-8 without a byte order mark, LF line ends, one final line feed' (($bytesA[0] -ne 0xEF) -and ($text -notmatch "`r") -and $text.EndsWith("}`n"))
    Test-True 'content: no timestamp, no drive path, no user name, no machine name' (($text -notmatch '\d{4}-\d{2}-\d{2}[T ]\d{2}:\d{2}') -and ($text -notmatch '(?i)\b[a-z]:\\\\') -and ($text -notmatch [regex]::Escape($env:USERNAME)) -and ($text -notmatch [regex]::Escape($env:COMPUTERNAME)))
    Test-True 'content: no password, secret, key or connection-string value' ($text -notmatch '(?i)(password|secret|api[-_ ]?key|bearer|connectionstring)\s*"?\s*[:=]\s*"[^"]{6,}"' -and $text -notmatch 'eyJ[A-Za-z0-9_\-]{10,}\.' -and $text -notmatch '\bsk-[A-Za-z0-9_\-]{16,}')
    $snap = Read-Snapshot $fa
    $kinds = @($snap.pages | ForEach-Object { $_.code })
    $ordered = [string[]]@($kinds); [System.Array]::Sort($ordered, [System.StringComparer]::Ordinal)
    Test-Check 'content: pages are listed in ordinal code order' (($kinds -join ',') -eq ($ordered -join ',')) $true
    Test-Check 'content: every page has a 64 hex hash and five part hashes' (@($snap.pages | Where-Object { $_.hash -notmatch '^[0-9a-f]{64}$' -or @($_.parts.PSObject.Properties).Count -ne 5 }).Count) 0
    Test-True 'content: the totals agree with the pages and the endpoint list' (([int]$snap.totals.pages + [int]$snap.totals.modules -eq @($snap.pages).Count) -and ([int]$snap.totals.endpoints -eq @($snap.endpoints).Count) -and ([int]$snap.totals.pages -gt 0))
    $committed = Join-Path $committedDir "$name.json"
    Test-True "the committed snapshot of $Portal exists" (Test-Path -LiteralPath $committed)
    Test-Check 'the committed snapshot equals what the code gives now (byte for byte)' ([System.Linq.Enumerable]::SequenceEqual([byte[]][System.IO.File]::ReadAllBytes($committed), [byte[]]$bytesA)) $true

    # ---- 2. the check: equal -> exit 0 ----------------------------------------------------------------------------------------------------------------------------------------
    $snapDir = Join-Path $work 'committed'; New-Item -ItemType Directory -Force -Path $snapDir | Out-Null
    Copy-Item -LiteralPath $committed -Destination (Join-Path $snapDir "$name.json")
    $equal = Invoke-Child $drift @('-Portal', $Portal, '-SnapshotDir', $snapDir)
    Test-Check 'equal snapshots: exit code 0' $equal.Code 0
    Test-True 'equal snapshots: says there is no drift and prints no NEW, REMOVED or CHANGED line' (($equal.Text -match 'No drift') -and ($equal.Text -notmatch '\b(NEW|REMOVED|CHANGED)\b'))

    # ---- 3. the check: every kind of difference -> exit 1 --------------------------------------------------------------------------------------------------------------------
    $m = Read-Snapshot $committed
    $pages = @($m.pages | Where-Object { [int]$_.kind -eq 1 })
    $withFields = @($pages | Where-Object { [int]$_.counts.fields -gt 1 -and $_.code -notin @($pages[0].code, $pages[1].code, $pages[3].code, $pages[4].code, $pages[5].code) })
    $newCode = $pages[0].code                                                    # removed from the snapshot  -> the code has a NEW page
    $routeCode = $pages[1].code; $routeOld = [string]$pages[1].route             # a changed route
    $fieldsCode = $withFields[0].code; $fieldsCount = [int]$withFields[0].counts.fields
    $actionsCode = $pages[3].code
    $titleCode = $pages[4].code
    foreach ($p in $m.pages) {
        if ($p.code -eq $routeCode) { $p.route = '/zz-old-route'; $p.hash = 'mutated' }
        if ($p.code -eq $fieldsCode) { $p.counts.fields = $fieldsCount + 2; $p.hash = 'mutated' }
        if ($p.code -eq $actionsCode) { $p.parts.actions = 'mutated0000'; $p.hash = 'mutated' }
        if ($p.code -eq $titleCode) { $p.title = 'Zz Old Title'; $p.hash = 'mutated' }
    }
    $fake = [pscustomobject]@{ code = 'zz-removed-page'; kind = 1; route = '/zz-removed'; title = 'Zz Removed'; parent = $null; sourceFeatureId = 9999; counts = [pscustomobject]@{ fields = 0; actions = 0; endpoints = 0; files = 0 }; parts = [pscustomobject]@{ meta = 'a'; fields = 'b'; actions = 'c'; endpoints = 'd'; files = 'e' }; hash = 'f' }
    $m.pages = @(@($m.pages | Where-Object { $_.code -ne $newCode }) + $fake)
    $epNew = $m.endpoints[0].code; $epChanged = $m.endpoints[1].code
    $m.endpoints[1].hash = 'mutated0000'
    $m.endpoints = @(@($m.endpoints | Select-Object -Skip 1) + [pscustomobject]@{ code = 'Zz.RemovedEndpoint'; hash = 'x' })
    $m.terms.hash = 'mutated0000'
    $m.totals.pages = [int]$m.totals.pages + 5
    $mutDir = Join-Path $work 'mutated'; New-Item -ItemType Directory -Force -Path $mutDir | Out-Null
    Write-Snapshot (Join-Path $mutDir "$name.json") $m
    $diff = Invoke-Child $drift @('-Portal', $Portal, '-SnapshotDir', $mutDir)
    Test-Check 'a drifted snapshot: exit code 1' $diff.Code 1
    Test-True "NEW page is reported with its code ($newCode)" ($diff.Text -match "NEW page \(page\): $([regex]::Escape($newCode))\b")
    Test-True "REMOVED page is reported with its code (zz-removed-page)" ($diff.Text -match 'REMOVED page: zz-removed-page\b')
    Test-True "CHANGED page names a changed route ($routeCode)" ($diff.Text -match "CHANGED page \(page\): $([regex]::Escape($routeCode)) .*route '/zz-old-route' -> '$([regex]::Escape($routeOld))'")
    Test-True "CHANGED page names the field count (${fieldsCode}: $($fieldsCount + 2) -> $fieldsCount)" ($diff.Text -match "CHANGED page \(page\): $([regex]::Escape($fieldsCode)) .*fields $($fieldsCount + 2) -> $fieldsCount")
    Test-True "CHANGED page names changed actions with the same count ($actionsCode)" ($diff.Text -match "CHANGED page \(page\): $([regex]::Escape($actionsCode)) .*actions changed")
    Test-True "CHANGED page names a changed title ($titleCode)" ($diff.Text -match "CHANGED page \(page\): $([regex]::Escape($titleCode)) .*title 'Zz Old Title' ->")
    Test-True "NEW endpoint is reported ($epNew)" ($diff.Text -match "NEW endpoint: $([regex]::Escape($epNew))\b")
    Test-True "CHANGED endpoint is reported ($epChanged)" ($diff.Text -match "CHANGED endpoint: $([regex]::Escape($epChanged))\b")
    Test-True 'REMOVED endpoint is reported (Zz.RemovedEndpoint)' ($diff.Text -match 'REMOVED endpoint: Zz\.RemovedEndpoint')
    Test-True 'CHANGED glossary is reported' ($diff.Text -match 'CHANGED glossary')
    Test-True 'a changed total is reported' ($diff.Text -match 'TOTAL pages changed')
    Test-True 'the next steps name the extractor load, the review on /ai-knowledge, the FAQ review and -Update' (($diff.Text -match "Build-AIKnowledge\.ps1 -Portal $Portal -Load") -and ($diff.Text -match '/ai-knowledge') -and ($diff.Text -match 'Needs Review') -and ($diff.Text -match "Test-AIKnowledgeDrift\.ps1 -Portal $Portal -Update"))
    Test-True 'an unchanged page is not reported' ($diff.Text -notmatch "CHANGED page \(page\): $([regex]::Escape($pages[5].code))\b")

    # ---- 4. -Update rewrites the snapshot byte for byte; a missing snapshot is a difference; a failing extractor is exit 2 ---------------------------------------------------------
    $upd = Invoke-Child $drift @('-Portal', $Portal, '-SnapshotDir', $mutDir, '-Update')
    Test-Check '-Update: exit code 0' $upd.Code 0
    Test-Check '-Update: the snapshot is byte-identical to the committed one again' ([System.Linq.Enumerable]::SequenceEqual([byte[]][System.IO.File]::ReadAllBytes((Join-Path $mutDir "$name.json")), [byte[]][System.IO.File]::ReadAllBytes($committed))) $true
    $none = Invoke-Child $drift @('-Portal', $Portal, '-SnapshotDir', (Join-Path $work 'nothing-here'))
    Test-True 'a missing snapshot: exit code 1 and the instruction to run -Update' (($none.Code -eq 1) -and ($none.Text -match 'No committed snapshot') -and ($none.Text -match '-Update'))
    $empty = Join-Path $work 'empty-repo'; New-Item -ItemType Directory -Force -Path $empty | Out-Null
    $broken = Invoke-Child $drift @('-Portal', $Portal, '-SnapshotDir', $snapDir, '-RepoRoot', $empty)
    Test-True 'an extractor that cannot run: exit code 2 and its output is shown' (($broken.Code -eq 2) -and ($broken.Text -match 'The extractor failed'))
    Test-True 'the repository was not written to (no snapshot or output folder was created under scripts/ai-knowledge by the temporary runs)' (@(Get-ChildItem -LiteralPath (Join-Path $repo 'scripts\ai-knowledge') -Force | Where-Object { $_.Name -notin 'Build-AIKnowledge.ps1', 'Test-AIKnowledgeDrift.ps1', 'snapshots' }).Count -eq 0)
}
finally {
    Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue
}
Write-Host ''
Write-Host "$($script:checks) checks, $($script:failures) failed" -ForegroundColor $(if ($script:failures -eq 0) { 'Green' } else { 'Red' })
if ($script:failures -gt 0) { exit 1 }
