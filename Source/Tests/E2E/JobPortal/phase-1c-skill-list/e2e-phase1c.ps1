<#
End-to-end check of Job Portal phase JP1c (fixed skill list) against a running JobPortal API and the development database optionccom_parish.

What it proves (cases E1C-01 to E1C-10 of .claude/phases/JobPortal/phase-1c-skill-list/TEST.md):
  GetJobOptions lists the active skills only, sorted by name, as { id, name }; SaveJob takes skillIds and GetJob answers skills as { id, name, isActive } in the
  poster's order; an unknown id and an inactive id answer 422; a repeated id, 21 ids and an id of 0 answer 400 with the skills message; a skill of the job that
  is no longer listed is kept on UpdateJob and shown with isActive false, while adding another inactive skill answers 422; DuplicateJob copies only the active
  skills.
The poster account is created through JobPortal.usp_Account_Manage ActionId 1 exactly as the CFR launch does, and the token is signed with the Development key of the
JobPortal settings, as in e2e-phase1a.ps1. Two test skills ("jp1c-e2e ...") are inserted by SQL to have an inactive skill without touching the listed ones.

Needs: the API running and, in this shell, the connection string in $env:ConnectionStrings__ConnString (never written to a file). Test rows use an e-mail at
example.invalid, titles starting with "E2E JP1c" and skill names starting with "jp1c-e2e"; they are removed at the end, also after a failure.
Usage: powershell -File e2e-phase1c.ps1 [-BaseUrl http://localhost:5090]   (through the gateway: -BaseUrl http://localhost:5080/job-portal)
#>
param([string]$BaseUrl = 'http://localhost:5090')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$settings = Get-Content (Join-Path $root 'Source\Backend\src\Services\JobPortal\CatholicConnect.JobPortal.API\appsettings.Development.json') -Raw | ConvertFrom-Json
if (-not $env:ConnectionStrings__ConnString) { throw 'Set $env:ConnectionStrings__ConnString to the development connection string first.' }
$builder = New-Object System.Data.SqlClient.SqlConnectionStringBuilder($env:ConnectionStrings__ConnString)
if ($builder.InitialCatalog -ne 'optionccom_parish') { throw "The connection string points at $($builder.InitialCatalog), not optionccom_parish." }

function Invoke-Sql([string]$sql) {
    $connection = New-Object System.Data.SqlClient.SqlConnection($env:ConnectionStrings__ConnString)
    $connection.Open()
    try {
        $command = $connection.CreateCommand(); $command.CommandText = $sql
        $table = New-Object System.Data.DataTable; $table.Load($command.ExecuteReader()); return ,$table
    } finally { $connection.Close() }
}

function ConvertTo-Base64Url([byte[]]$bytes) { [Convert]::ToBase64String($bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_') }

function New-Token([int]$accountId) {
    $header = ConvertTo-Base64Url ([Text.Encoding]::UTF8.GetBytes('{"alg":"HS256","typ":"JWT"}'))
    $now = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
    $payload = @{ iss = $settings.JWTSetting.Issuer; aud = $settings.JWTSetting.Audience; exp = $now + 900; nbf = $now; UserId = "$accountId"; Email = 'e2e@example.invalid' } | ConvertTo-Json -Compress
    $body = ConvertTo-Base64Url ([Text.Encoding]::UTF8.GetBytes($payload))
    $hmac = New-Object System.Security.Cryptography.HMACSHA256 (, [Text.Encoding]::ASCII.GetBytes($settings.JWTSetting.SecurityKey))
    "$header.$body." + (ConvertTo-Base64Url $hmac.ComputeHash([Text.Encoding]::ASCII.GetBytes("$header.$body")))
}

$http = New-Object System.Net.Http.HttpClient
function Invoke-Api([string]$method, [string]$path, [string]$token, [string]$json) {
    $request = New-Object System.Net.Http.HttpRequestMessage((New-Object System.Net.Http.HttpMethod($method)), "$BaseUrl/api/v1/$path")
    if ($token) { $request.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
    if ($json) { $request.Content = New-Object System.Net.Http.StringContent($json, [Text.Encoding]::UTF8, 'application/json') }
    $response = $http.SendAsync($request).GetAwaiter().GetResult()
    $text = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $body = $null; if ($text -and $text.TrimStart().StartsWith('{')) { $body = $text | ConvertFrom-Json }
    return @{ Status = [int]$response.StatusCode; Body = $body }
}

# Copies a request body and applies the changes (an ordered dictionary cannot be added to another in Windows PowerShell 5.1).
function Copy-Body([System.Collections.IDictionary]$source, [hashtable]$changes) {
    $copy = [ordered]@{}
    foreach ($key in $changes.Keys) { if (-not $source.Contains($key)) { $copy[$key] = $changes[$key] } }
    foreach ($key in $source.Keys) { if ($changes.ContainsKey($key)) { $copy[$key] = $changes[$key] } else { $copy[$key] = $source[$key] } }
    return $copy
}

$results = New-Object System.Collections.Generic.List[object]
function Check([string]$id, [string]$case, [bool]$pass, [string]$actual) {
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Status = $(if ($pass) { 'Pass' } else { 'Fail' }); Actual = $actual })
}

$email = 'jp1c-e2e@example.invalid'
$cleanup = @"
DECLARE @Accounts TABLE (Id int); INSERT INTO @Accounts SELECT Id FROM JobPortal.Account WHERE Email = N'$email';
DECLARE @Jobs TABLE (Id int); INSERT INTO @Jobs SELECT Id FROM JobPortal.Job WHERE Title LIKE N'E2E JP1c%' OR CreatedBy IN (SELECT Id FROM @Accounts);
DELETE FROM JobPortal.JobSkill WHERE JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.JobLanguage WHERE JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.JobRequirement WHERE JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.JobAudienceHistory WHERE JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.JobAudience WHERE JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.Job WHERE Id IN (SELECT Id FROM @Jobs);
DELETE s FROM JobPortal.Skill AS s WHERE s.Name LIKE N'jp1c-e2e%' AND NOT EXISTS (SELECT 1 FROM JobPortal.JobSkill AS js WHERE js.SkillId = s.Id);
DELETE FROM JobPortal.Account WHERE Id IN (SELECT Id FROM @Accounts);
DELETE FROM dbo.UserDetails WHERE Email = N'$email';
"@
try {
    Invoke-Sql $cleanup | Out-Null
    $parish = (Invoke-Sql 'SELECT TOP (1) p.Id, p.DioceseId FROM dbo.Parish AS p WHERE p.IsDeleted = 0 AND p.VicariateId IS NOT NULL ORDER BY p.Id').Rows[0]
    Invoke-Sql "INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted) VALUES ($($parish.DioceseId), $($parish.Id), N'$email', 0x00, N'E2E', N'Poster', 1, 1, 0, 0);" | Out-Null
    $mine = Invoke-Sql "EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'$email';"
    $poster = New-Token ([int]($mine.Rows | Where-Object { $_.PortalRole -eq 3 } | Select-Object -First 1).AccountId)

    # E1C-01 the options list the active skills only, sorted by name, as { id, name }
    $activeCount = [int](Invoke-Sql 'SELECT COUNT(1) AS n FROM JobPortal.Skill WHERE IsActive = 1').Rows[0].n
    $r = Invoke-Api GET 'Job/GetJobOptions' $poster $null
    $options = $r.Body.resultData
    $skills = @($options.skills)
    $names = @($skills | ForEach-Object { $_.name })
    $sorted = @(Invoke-Sql 'SELECT Name FROM JobPortal.Skill WHERE IsActive = 1 ORDER BY Name, Id' | ForEach-Object { $_.Name })
    $sameOrder = ($names -join '|') -eq ($sorted -join '|')
    $shape = ($skills[0].PSObject.Properties.Name -join ',') -eq 'id,name'
    Check 'E1C-01' 'GetJobOptions lists the active skills only, sorted by name, as { id, name }' ($r.Status -eq 200 -and $skills.Count -eq $activeCount -and $activeCount -ge 100 -and $sameOrder -and $shape) "$($r.Status) $($skills.Count) of $activeCount active, sorted $sameOrder, fields $($skills[0].PSObject.Properties.Name -join ',')"

    # two test skills: one active (later made inactive while on a job), one inactive from the start
    Invoke-Sql "INSERT INTO JobPortal.Skill (Name, IsActive) VALUES (N'jp1c-e2e retiring skill', 1), (N'jp1c-e2e unlisted skill', 0);" | Out-Null
    $retiring = [int](Invoke-Sql "SELECT Id FROM JobPortal.Skill WHERE Name = N'jp1c-e2e retiring skill'").Rows[0].Id
    $unlisted = [int](Invoke-Sql "SELECT Id FROM JobPortal.Skill WHERE Name = N'jp1c-e2e unlisted skill'").Rows[0].Id
    $s1 = [int]$skills[0].id; $s2 = [int]$skills[1].id

    $closing = (Get-Date).ToUniversalTime().AddDays(30).ToString('yyyy-MM-dd')
    $job = [ordered]@{ hiringKind = 2; hiringId = [int]$parish.Id; title = 'E2E JP1c Parish Bookkeeper'; categoryId = [int]$options.categories[0].id; employmentTypeId = [int]$options.employmentTypes[0].id
        openings = 1; aboutRole = '<p>Keeps the books.</p>'; workplaceTypeId = [int]$options.workplaceTypes[0].id; location = 'E2E Town'; closingDate = $closing
        applyMethod = 1; resumeMode = 1; coverLetterMode = 2; skillIds = @($s2, $retiring, $s1); languages = @(); requirements = @() }

    # E1C-02 save with skill ids, read back in the poster's order with isActive
    $r = Invoke-Api POST 'Job/SaveJob' $poster ($job | ConvertTo-Json -Compress)
    $jobId = [int]$r.Body.resultData
    $d = (Invoke-Api GET "Job/GetJob?id=$jobId" $poster $null).Body.resultData
    $got = @($d.skills | ForEach-Object { "$($_.id):$($_.isActive)" }) -join ','
    Check 'E1C-02' 'SaveJob with skillIds answers 201; GetJob answers skills { id, name, isActive } in the poster''s order' ($r.Status -eq 201 -and $jobId -gt 0 -and $got -eq "${s2}:True,${retiring}:True,${s1}:True" -and $d.skills[0].name -eq $skills[1].name) "$($r.Status) id $jobId skills $got"

    # E1C-03 an unknown id and an inactive id answer 422 with the lookup message
    $r = Invoke-Api POST 'Job/SaveJob' $poster ((Copy-Body $job @{ skillIds = @($s1, 2147483000) }) | ConvertTo-Json -Compress)
    $r2 = Invoke-Api POST 'Job/SaveJob' $poster ((Copy-Body $job @{ skillIds = @($unlisted) }) | ConvertTo-Json -Compress)
    Check 'E1C-03' 'SaveJob with an unknown skill id, then an inactive one: 422 "A chosen option is no longer available..." each' ($r.Status -eq 422 -and $r2.Status -eq 422 -and $r.Body.statusMessage -eq 'A chosen option is no longer available. Reload the page and try again.' -and $r2.Body.statusMessage -eq $r.Body.statusMessage) "$($r.Status) / $($r2.Status) $($r.Body.statusMessage)"

    # E1C-04 to 06 the validator: a repeated id, 21 ids, an id of 0: 400 with the skills message
    $r = Invoke-Api POST 'Job/SaveJob' $poster ((Copy-Body $job @{ skillIds = @($s1, $s1) }) | ConvertTo-Json -Compress)
    Check 'E1C-04' 'SaveJob with a repeated skill id answers 400 with the skills message' ($r.Status -eq 400 -and $r.Body.errors[0].message -eq 'Choose at most 20 skills from the list, each once.') "$($r.Status) $($r.Body.errors[0].message)"
    $many = @($skills | Select-Object -First 21 | ForEach-Object { [int]$_.id })
    $r = Invoke-Api POST 'Job/SaveJob' $poster ((Copy-Body $job @{ skillIds = $many }) | ConvertTo-Json -Compress)
    Check 'E1C-05' 'SaveJob with 21 skill ids answers 400 with the skills message' ($r.Status -eq 400 -and $r.Body.errors[0].message -eq 'Choose at most 20 skills from the list, each once.') "$($r.Status) $($r.Body.errors[0].message)"
    $r = Invoke-Api POST 'Job/SaveJob' $poster ((Copy-Body $job @{ skillIds = @(0) }) | ConvertTo-Json -Compress)
    Check 'E1C-06' 'SaveJob with a skill id of 0 answers 400 with the skills message' ($r.Status -eq 400 -and $r.Body.errors[0].message -eq 'Choose at most 20 skills from the list, each once.') "$($r.Status) $($r.Body.errors[0].message)"

    # E1C-07 the retiring skill leaves the list (as a later script would do): the job keeps it, isActive false, the options no longer list it
    Invoke-Sql "UPDATE JobPortal.Skill SET IsActive = 0 WHERE Id = $retiring;" | Out-Null
    $d = (Invoke-Api GET "Job/GetJob?id=$jobId" $poster $null).Body.resultData
    $kept = @($d.skills | Where-Object { $_.id -eq $retiring })
    $listed = @((Invoke-Api GET 'Job/GetJobOptions' $poster $null).Body.resultData.skills | Where-Object { $_.id -eq $retiring }).Count
    Check 'E1C-07' 'A skill no longer listed stays on the job with isActive false and is not in the options' ($kept.Count -eq 1 -and $kept[0].isActive -eq $false -and $listed -eq 0) "kept $($kept.Count) isActive $($kept[0].isActive) listed $listed"

    # E1C-08 UpdateJob keeping the inactive skill (and dropping s1) saves
    $r = Invoke-Api PUT 'Job/UpdateJob' $poster ((Copy-Body $job @{ id = $jobId; skillIds = @($retiring, $s2) }) | ConvertTo-Json -Compress)
    $got = @((Invoke-Api GET "Job/GetJob?id=$jobId" $poster $null).Body.resultData.skills | ForEach-Object { "$($_.id):$($_.isActive)" }) -join ','
    Check 'E1C-08' 'UpdateJob keeping a skill the job already has that is no longer listed: 200, stored in the new order' ($r.Status -eq 200 -and $r.Body.statusMessage -eq 'Updated successfully.' -and $got -eq "${retiring}:False,${s2}:True") "$($r.Status) $($r.Body.statusMessage) skills $got"

    # E1C-09 UpdateJob adding another inactive skill (not on the job): 422, nothing changed
    $r = Invoke-Api PUT 'Job/UpdateJob' $poster ((Copy-Body $job @{ id = $jobId; title = 'E2E JP1c Changed'; skillIds = @($retiring, $unlisted) }) | ConvertTo-Json -Compress)
    $after = (Invoke-Api GET "Job/GetJob?id=$jobId" $poster $null).Body.resultData
    Check 'E1C-09' 'UpdateJob adding an inactive skill the job does not have: 422, title and skills unchanged' ($r.Status -eq 422 -and $after.title -eq $job.title -and @($after.skills).Count -eq 2) "$($r.Status) title '$($after.title)' skills $(@($after.skills).Count)"

    # E1C-10 DuplicateJob copies only the active skills
    $r = Invoke-Api POST 'Job/DuplicateJob' $poster "{`"id`":$jobId}"
    $copyId = [int]$r.Body.resultData
    $got = @((Invoke-Api GET "Job/GetJob?id=$copyId" $poster $null).Body.resultData.skills | ForEach-Object { [int]$_.id }) -join ','
    Check 'E1C-10' 'DuplicateJob: the copy has only the active skill (the inactive one is not copied)' ($r.Status -eq 201 -and $copyId -gt $jobId -and $got -eq "$s2") "$($r.Status) copy $copyId skills $got"
} finally {
    Invoke-Sql $cleanup | Out-Null
    $left = (Invoke-Sql "SELECT (SELECT COUNT(1) FROM JobPortal.Account WHERE Email = N'$email') + (SELECT COUNT(1) FROM JobPortal.Job WHERE Title LIKE N'E2E JP1c%') + (SELECT COUNT(1) FROM JobPortal.Skill WHERE Name LIKE N'jp1c-e2e%') AS n;").Rows[0].n
    Check 'E1C-CL' 'Test rows removed (account, jobs, test skills)' ($left -eq 0) "$left left"
}

$results | Format-Table -AutoSize | Out-String -Width 220 | Write-Output
$failed = @($results | Where-Object Status -ne 'Pass').Count
"$($results.Count - $failed) / $($results.Count) passed against $BaseUrl"
exit $failed
