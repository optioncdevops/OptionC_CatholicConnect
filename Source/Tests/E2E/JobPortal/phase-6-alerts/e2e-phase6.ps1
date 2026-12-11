<#
End-to-end check of Job Portal phase JP6 (job alerts and Jobs for You) against a running JobPortal API and the development database optionccom_parish.

What it proves (cases E6-01 to E6-17 of .claude/phases/JobPortal/phase-6-alerts/TEST.md):
  the JobAlert actions and Jobs for You refuse an anonymous call (401) and a Poster (403); alerts are added (201 { id }), listed (the field names of the
  contract, the summary, nextRunAt, unreadCount), read, updated, paused and resumed, deleted; every refusal: a name taken (409), a filter that does not exist
  (422), the 11th alert (422), a blank name, a bad frequency and 7 employment types (400), another seeker's alert (404 on every action), a body over 16 KB, a
  page over 50; the alert run (JobPortal.usp_AlertRun_Manage called directly, as the worker would: the worker stays off, BackgroundJob:Enabled false) sends a
  job visible to seeker 1 only to seeker 1's alerts and not to seeker 2's, writes one kind-9 notice per alert with its sentence and jobAlertId, and a second
  run sends nothing again; Alert Jobs shows the job with sentAt and marks the alert's notices read; once the job is closed Alert Jobs no longer shows it; Jobs
  for You: hasSignals false without skills and preferences, then the ranking and reasons of two jobs (own diocese + employment type before Everyone +
  employment type); deleting an alert removes its notices.
Accounts are created through JobPortal.usp_Account_Manage ActionId 1 as the CFR launch does (an organization poster; two seekers with a parish-site row in two
dioceses), tokens are signed with the Development key of the JobPortal settings (as e2e-phase5.ps1), the jobs through the poster API.

Needs: the API running and, in this shell, the connection string in $env:ConnectionStrings__ConnString (never written to a file). Test rows use e-mails at
example.invalid and jobs titled "E2E JP6 ..."; they are removed at the end, also after a failure (kind-9 notices and sent rows first: they do not cascade).
Usage: powershell -File e2e-phase6.ps1 [-BaseUrl http://localhost:5090]   (through the gateway: -BaseUrl http://localhost:5080/job-portal)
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
    $payload = @{ iss = $settings.JWTSetting.Issuer; aud = $settings.JWTSetting.Audience; exp = $now + 900; nbf = $now; UserId = "$accountId"; Email = 'e2e@example.invalid'; SignInMethod = '1' } | ConvertTo-Json -Compress
    $body = ConvertTo-Base64Url ([Text.Encoding]::UTF8.GetBytes($payload))
    $hmac = New-Object System.Security.Cryptography.HMACSHA256 (, [Text.Encoding]::ASCII.GetBytes($settings.JWTSetting.SecurityKey))
    "$header.$body." + (ConvertTo-Base64Url $hmac.ComputeHash([Text.Encoding]::ASCII.GetBytes("$header.$body")))
}

$http = New-Object System.Net.Http.HttpClient
function Send-Request([System.Net.Http.HttpRequestMessage]$request, [string]$token) {
    if ($token) { $request.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
    return $http.SendAsync($request).GetAwaiter().GetResult()
}
function Read-Answer($response) {
    $text = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $body = $null; if ($text -and $text.TrimStart().StartsWith('{')) { $body = $text | ConvertFrom-Json }
    return @{ Status = [int]$response.StatusCode; Body = $body }
}
# Reads the version GetJobAudience answers, which SaveJobAudience must send back (script 778); 1 when the account cannot read the job (the save then
# answers 403 or 404 before the version is compared).
function Get-AudienceVersion([string]$token, [int]$jobId) {
    $read = Invoke-Api GET "Job/GetJobAudience?id=$jobId" $token $null
    if ($read.Status -eq 200) { return [long]$read.Body.resultData.version }
    return [long]1
}

function Invoke-Api([string]$method, [string]$path, [string]$token, [string]$json) {
    $request = New-Object System.Net.Http.HttpRequestMessage((New-Object System.Net.Http.HttpMethod($method)), "$BaseUrl/api/v1/$path")
    if ($json) { $request.Content = New-Object System.Net.Http.StringContent($json, [Text.Encoding]::UTF8, 'application/json') }
    return Read-Answer (Send-Request $request $token)
}
function ConvertTo-Body($value) { ConvertTo-Json -InputObject $value -Depth 8 -Compress }
function Get-Names($object) { if ($null -eq $object) { return '' }; (@($object.PSObject.Properties.Name) | Sort-Object) -join ',' }
# True when the object has exactly the given property names (in any order).
function Test-Names($object, [string]$expected) { (Get-Names $object) -eq ((@($expected -split ',') | Sort-Object) -join ',') }

$results = New-Object System.Collections.Generic.List[object]
function Check([string]$id, [string]$case, [bool]$pass, [string]$actual) {
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Status = $(if ($pass) { 'Pass' } else { 'Fail' }); Actual = $actual })
}
function Get-Status($answers) { (@($answers | ForEach-Object { "$($_.Status)" })) -join ',' }
# Creates (or refreshes) the organization Poster account of an e-mail, as the CFR launch does, and answers its id.
function New-OrgPoster([string]$email, [int]$sourceId, [int]$orgId, [string]$first) {
    $json = '[{"SourceId":' + $sourceId + ',"FirstName":"' + $first + '","LastName":"Poster","RoleId":2,"OrganizationId":' + $orgId + ',"OrganizationName":"E2E JP6 Org ' + $orgId + '","IsAdult":true}]'
    return [int]((Invoke-Sql "EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'$email', @OrganizationUsers = N'$json';").Rows | Where-Object { $_.PortalRole -eq 4 } | Select-Object -First 1).AccountId
}
# Saves a job of the poster with an audience (placeKind 0 Everyone or 1 a diocese) and publishes it now; answers its id.
function New-OpenJob([string]$title, [int]$employmentTypeId, [int]$placeKind, [int]$placeId) {
    $job = [ordered]@{ hiringKind = [int]$orgUnit.hiringKind; hiringId = [int]$orgUnit.hiringId; title = $title; categoryId = [int]$options.categories[0].id; employmentTypeId = $employmentTypeId
        openings = 1; aboutRole = '<p>Serves the parish.</p>'; workplaceTypeId = [int]$options.workplaceTypes[0].id; location = 'E2E Town'; closingDate = $closing
        applyMethod = 1; applyUrl = $null; resumeMode = 2; coverLetterMode = 2; skillIds = @([int]$options.skills[0].id); languages = @('English'); requirements = @('A clean record') }
    $saved = Invoke-Api POST 'Job/SaveJob' $org (ConvertTo-Body $job)
    $id = [int]$saved.Body.resultData
    if ($id -le 0) { throw "The job $title could not be saved: $($saved.Status) $($saved.Body.statusMessage) $(ConvertTo-Body $saved.Body.errors)" }
    $r = Invoke-Api PUT 'Job/SaveJobAudience' $org (ConvertTo-Body ([ordered]@{ jobId = $id; openToMovers = $false; places = @([ordered]@{ placeKind = $placeKind; placeId = $placeId }) ; groups = @(); version = (Get-AudienceVersion $org $id) }))
    if ($r.Status -ne 200) { throw "The audience of $title could not be saved: $($r.Status) $($r.Body.statusMessage)" }
    $r = Invoke-Api POST 'Job/PublishJob' $org "{`"id`":$id}"
    if ($r.Status -ne 200) { throw "$title could not be published: $($r.Status) $($r.Body.statusMessage)" }
    return $id
}
# Runs one alert batch as the worker would (the lease, one batch, the release) and answers the batch row; the worker itself stays off.
function Invoke-AlertRun {
    Invoke-Sql "UPDATE JobPortal.JobAlert SET NextRunAt = DATEADD(SECOND, -1, SYSUTCDATETIME()) WHERE AccountId IN ($seeker1Account, $seeker2Account) AND IsPaused = 0;" | Out-Null
    $lease = (Invoke-Sql "EXEC JobPortal.usp_AlertRun_Manage @ActionId = 1, @Name = 'JobPortalWorker', @Holder = 'E2E-JP6', @LeaseMinutes = 10;").Rows[0].Result
    if ($lease -ne 1) { throw 'The lease is held by another instance (a worker is running against this database).' }
    $batch = (Invoke-Sql "EXEC JobPortal.usp_AlertRun_Manage @ActionId = 3, @Name = 'JobPortalWorker', @Holder = 'E2E-JP6', @LeaseMinutes = 10, @BatchSize = 200, @JobsPerRunMax = 100, @FailMax = 5, @RetryMinutes = 60;").Rows[0]
    Invoke-Sql "EXEC JobPortal.usp_AlertRun_Manage @ActionId = 2, @Name = 'JobPortalWorker', @Holder = 'E2E-JP6';" | Out-Null
    return $batch
}
function Get-Notices9([string]$token) { @(@((Invoke-Api GET 'Notice/GetNotices?pageSize=50' $token $null).Body.resultData.items) | Where-Object { $_.kind -eq 9 }) }

$posterEmail = 'jp6-e2e-poster@example.invalid'; $seeker1Email = 'jp6-e2e-seeker1@example.invalid'; $seeker2Email = 'jp6-e2e-seeker2@example.invalid'
$emails = "N'$posterEmail', N'$seeker1Email', N'$seeker2Email'"
$accountsSql = "DECLARE @Accounts TABLE (Id int); INSERT INTO @Accounts SELECT Id FROM JobPortal.Account WHERE Email IN ($emails);"
$jobsSql = "DECLARE @Jobs TABLE (Id int); INSERT INTO @Jobs SELECT Id FROM JobPortal.Job WHERE Title LIKE N'E2E JP6%' OR CreatedBy IN (SELECT Id FROM @Accounts);"
# Notice.AccountId / JobId / JobAlertId and JobAlertSent.JobId do not cascade (718, 727): the notices and the sent rows go first; the alerts cascade from the account
$cleanup = @"
$accountsSql
$jobsSql
DELETE FROM JobPortal.Notice WHERE AccountId IN (SELECT Id FROM @Accounts) OR JobId IN (SELECT Id FROM @Jobs) OR JobAlertId IN (SELECT a.Id FROM JobPortal.JobAlert AS a WHERE a.AccountId IN (SELECT Id FROM @Accounts));
DELETE FROM JobPortal.JobAlertSent WHERE JobId IN (SELECT Id FROM @Jobs) OR JobAlertId IN (SELECT a.Id FROM JobPortal.JobAlert AS a WHERE a.AccountId IN (SELECT Id FROM @Accounts));
DELETE FROM JobPortal.JobAlert WHERE AccountId IN (SELECT Id FROM @Accounts);
DELETE FROM JobPortal.Application WHERE JobId IN (SELECT Id FROM @Jobs) OR AccountId IN (SELECT Id FROM @Accounts);
DELETE FROM JobPortal.SavedJob WHERE JobId IN (SELECT Id FROM @Jobs) OR AccountId IN (SELECT Id FROM @Accounts);
DELETE FROM JobPortal.JobView WHERE JobId IN (SELECT Id FROM @Jobs) OR AccountId IN (SELECT Id FROM @Accounts);
DELETE FROM JobPortal.JobAudienceHistory WHERE JobId IN (SELECT Id FROM @Jobs) OR ChangedBy IN (SELECT Id FROM @Accounts);
DELETE FROM JobPortal.JobAudience WHERE JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.JobSkill WHERE JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.JobLanguage WHERE JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.JobRequirement WHERE JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.Job WHERE Id IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.Preference WHERE AccountId IN (SELECT Id FROM @Accounts);
DELETE FROM JobPortal.Account WHERE Id IN (SELECT Id FROM @Accounts);
DELETE FROM dbo.UserDetails WHERE Email IN ($emails);
"@

try {
    Invoke-Sql $cleanup | Out-Null
    Invoke-Sql "UPDATE JobPortal.JobLease SET Holder = NULL, LeaseUntil = '2000-01-01' WHERE Name = 'JobPortalWorker' AND (Holder = 'E2E-JP6' OR Holder IS NULL);" | Out-Null
    $p1 = (Invoke-Sql 'SELECT TOP (1) p.Id, p.DioceseId FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0 WHERE p.IsDeleted = 0 AND p.VicariateId IS NOT NULL AND p.MainParishId IS NULL ORDER BY p.Id').Rows[0]
    $p2 = (Invoke-Sql "SELECT TOP (1) p.Id, p.DioceseId FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0 WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL AND p.DioceseId <> $($p1.DioceseId) ORDER BY p.Id").Rows[0]
    $d1 = [int]$p1.DioceseId
    Invoke-Sql "INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted) VALUES ($d1, $($p1.Id), N'$seeker1Email', 0x00, N'Dora', N'Seeker', 7, 1, 0, 0), ($($p2.DioceseId), $($p2.Id), N'$seeker2Email', 0x00, N'Eve', N'Far', 7, 1, 0, 0);" | Out-Null
    $posterAccount = New-OrgPoster $posterEmail -910601 990601 'Ann'
    $seeker1Account = [int](Invoke-Sql "EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'$seeker1Email';").Rows[0].AccountId
    $seeker2Account = [int](Invoke-Sql "EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'$seeker2Email';").Rows[0].AccountId
    Invoke-Sql "UPDATE JobPortal.Account SET IsAdult = 1 WHERE Id IN ($seeker1Account, $seeker2Account);" | Out-Null
    $org = New-Token $posterAccount; $seeker1 = New-Token $seeker1Account; $seeker2 = New-Token $seeker2Account
    $options = (Invoke-Api GET 'Job/GetJobOptions' $org $null).Body.resultData
    $orgUnit = @($options.hiringUnits)[0]
    $closing = (Get-Date).ToUniversalTime().AddDays(30).ToString('yyyy-MM-dd')
    $et1 = [int]$options.employmentTypes[0].id; $et2 = [int]$options.employmentTypes[1].id

    # E6-01 the role checks
    $c = @((Invoke-Api GET 'JobAlert/GetJobAlerts' $null $null), (Invoke-Api GET 'JobAlert/GetJobAlerts' $org $null), (Invoke-Api POST 'JobAlert/AddJobAlert' $org '{"name":"x","frequency":1}'),
           (Invoke-Api GET 'JobSearch/GetJobsForYou' $org $null), (Invoke-Api GET 'JobSearch/GetJobsForYou' $null $null))
    Check 'E6-01' 'Anonymous 401 and a Poster 403 on the alerts and Jobs for You' ((Get-Status $c) -eq '401,403,403,403,401') (Get-Status $c)

    # E6-02 add: no filter (nulls and empty lists), a search alert; the answer { id }
    $all = Invoke-Api POST 'JobAlert/AddJobAlert' $seeker1 (ConvertTo-Body ([ordered]@{ name = 'E2E JP6 All'; frequency = 1; search = $null; categoryId = $null; employmentTypeIds = @(); workplaceTypeIds = @(); hiringKind = $null; dioceseId = $null }))
    $organ = Invoke-Api POST 'JobAlert/AddJobAlert' $seeker1 (ConvertTo-Body ([ordered]@{ name = 'E2E JP6 Organ'; frequency = 2; search = 'Organist'; categoryId = $null; employmentTypeIds = @($et1); workplaceTypeIds = @(); hiringKind = 3; dioceseId = $null }))
    $far = Invoke-Api POST 'JobAlert/AddJobAlert' $seeker2 (ConvertTo-Body ([ordered]@{ name = 'E2E JP6 All'; frequency = 1; employmentTypeIds = @(); workplaceTypeIds = @() }))
    $allId = [int]$all.Body.resultData.id; $organId = [int]$organ.Body.resultData.id; $farId = [int]$far.Body.resultData.id
    Check 'E6-02' 'AddJobAlert 201 "Job alert saved." with data { id } (seeker 1 twice; seeker 2 the same name: names are per account)' ((Get-Status @($all, $organ, $far)) -eq '201,201,201' -and $all.Body.statusMessage -eq 'Job alert saved.' -and (Test-Names $all.Body.resultData 'id') -and $allId -gt 0 -and $organId -gt 0 -and $farId -gt 0) "$(Get-Status @($all, $organ, $far)) $($all.Body.statusMessage) [$(Get-Names $all.Body.resultData)]"

    # E6-03 refusals of the procedure and of the validator
    $r1 = Invoke-Api POST 'JobAlert/AddJobAlert' $seeker1 '{"name":"e2e jp6 ALL","frequency":1}'
    $r2 = Invoke-Api POST 'JobAlert/AddJobAlert' $seeker1 '{"name":"E2E JP6 Bad","frequency":1,"categoryId":999999}'
    $r3 = Invoke-Api POST 'JobAlert/AddJobAlert' $seeker1 '{"name":"   ","frequency":1}'
    $r4 = Invoke-Api POST 'JobAlert/AddJobAlert' $seeker1 '{"name":"E2E JP6 Freq","frequency":3}'
    $r5 = Invoke-Api POST 'JobAlert/AddJobAlert' $seeker1 '{"name":"E2E JP6 Types","frequency":1,"employmentTypeIds":[1,2,3,4,5,6,7]}'
    $pass = (Get-Status @($r1, $r2, $r3, $r4, $r5)) -eq '409,422,400,400,400' -and $r1.Body.statusMessage -eq 'You already have an alert with this name.' -and $r2.Body.statusMessage -eq 'Some filters are not valid. Check them and try again.' -and $r3.Body.errors[0].message -eq 'Alert name is required.' -and $r4.Body.errors[0].message -eq 'Frequency must be Daily or Weekly.' -and $r5.Body.errors[0].message -eq 'Choose at most 6 employment types.'
    Check 'E6-03' 'Name taken (case-insensitive) 409; a category that does not exist 422; a blank name, frequency 3 and 7 employment types 400 with their messages' $pass "$(Get-Status @($r1, $r2, $r3, $r4, $r5)) [$($r1.Body.statusMessage)] [$($r2.Body.statusMessage)] [$($r3.Body.errors[0].message)] [$($r4.Body.errors[0].message)] [$($r5.Body.errors[0].message)]"

    # E6-04 the 10-alert limit (eight more fit, the 11th is 422), then the extra ones are deleted
    $extra = @(); for ($i = 3; $i -le 10; $i++) { $extra += Invoke-Api POST 'JobAlert/AddJobAlert' $seeker1 "{`"name`":`"E2E JP6 Extra $i`",`"frequency`":1}" }
    $eleventh = Invoke-Api POST 'JobAlert/AddJobAlert' $seeker1 '{"name":"E2E JP6 Eleven","frequency":1}'
    $deleted = @($extra | ForEach-Object { Invoke-Api DELETE "JobAlert/DeleteJobAlert?id=$($_.Body.resultData.id)" $seeker1 $null })
    $pass = (@($extra | Where-Object { $_.Status -eq 201 }).Count -eq 8) -and $eleventh.Status -eq 422 -and $eleventh.Body.statusMessage -eq 'You can have at most 10 job alerts.' -and (@($deleted | Where-Object { $_.Status -eq 200 -and $_.Body.statusMessage -eq 'Job alert deleted.' }).Count -eq 8)
    Check 'E6-04' 'Eight more alerts 201, the 11th 422 "You can have at most 10 job alerts."; the eight deleted 200 "Job alert deleted."' $pass "$(Get-Status $extra) / $($eleventh.Status) $($eleventh.Body.statusMessage) / $(Get-Status $deleted)"

    # E6-05 the list and one alert: the names of the contract
    $list = Invoke-Api GET 'JobAlert/GetJobAlerts' $seeker1 $null
    $rows = @($list.Body.resultData); $rowOrgan = $rows | Where-Object { $_.id -eq $organId }
    $one = (Invoke-Api GET "JobAlert/GetJobAlert?id=$organId" $seeker1 $null).Body.resultData
    $pass = $list.Status -eq 200 -and $rows.Count -eq 2 -and $rows[0].id -eq $organId -and (Test-Names $rowOrgan 'id,name,frequency,isPaused,pausedBySystem,summary,lastRunAt,nextRunAt,unreadCount') -and (Test-Names $rowOrgan.summary 'search,categoryName,employmentTypeNames,workplaceTypeNames,hiringKind,dioceseName') -and $rowOrgan.summary.search -eq 'Organist' -and @($rowOrgan.summary.employmentTypeNames).Count -eq 1 -and $rowOrgan.summary.hiringKind -eq 3 -and $null -eq $rowOrgan.summary.dioceseName -and $null -eq $rowOrgan.lastRunAt -and $rowOrgan.nextRunAt -and $rowOrgan.unreadCount -eq 0 -and $rowOrgan.frequency -eq 2 -and (Test-Names $one 'id,name,frequency,isPaused,search,categoryId,employmentTypeIds,workplaceTypeIds,hiringKind,dioceseId') -and @($one.employmentTypeIds)[0] -eq $et1 -and @($one.workplaceTypeIds).Count -eq 0 -and $one.hiringKind -eq 3 -and $null -eq $one.dioceseId
    Check 'E6-05' 'GetJobAlerts: 2 rows newest first with the contract names and the summary; GetJobAlert: the filters as ids ([] for none)' $pass "$($list.Status) $($rows.Count) [$(Get-Names $rowOrgan)] [$(Get-Names $rowOrgan.summary)] [$(Get-Names $one)]"

    # E6-06 another seeker's alert: 404 "Job alert not found." on every action
    $o = @((Invoke-Api GET "JobAlert/GetJobAlert?id=$allId" $seeker2 $null), (Invoke-Api GET "JobAlert/GetJobAlertJobs?id=$allId" $seeker2 $null), (Invoke-Api PUT 'JobAlert/UpdateJobAlert' $seeker2 "{`"id`":$allId,`"name`":`"Mine`",`"frequency`":1}"),
           (Invoke-Api PUT 'JobAlert/SetJobAlertPaused' $seeker2 "{`"id`":$allId,`"isPaused`":true}"), (Invoke-Api DELETE "JobAlert/DeleteJobAlert?id=$allId" $seeker2 $null))
    Check 'E6-06' 'Another seeker''s alert: 404 "Job alert not found." on get, jobs, update, pause and delete' ((Get-Status $o) -eq '404,404,404,404,404' -and @($o | Where-Object { $_.Body.statusMessage -ne 'Job alert not found.' }).Count -eq 0) (Get-Status $o)

    # E6-07 update, pause and resume
    $u = Invoke-Api PUT 'JobAlert/UpdateJobAlert' $seeker1 (ConvertTo-Body ([ordered]@{ id = $organId; name = 'E2E JP6 Organ'; frequency = 1; search = 'Organist'; categoryId = $null; employmentTypeIds = @($et1); workplaceTypeIds = @(); hiringKind = 3; dioceseId = $null }))
    $pa = Invoke-Api PUT 'JobAlert/SetJobAlertPaused' $seeker1 "{`"id`":$organId,`"isPaused`":true}"
    $paused = @((Invoke-Api GET 'JobAlert/GetJobAlerts' $seeker1 $null).Body.resultData) | Where-Object { $_.id -eq $organId }
    $re = Invoke-Api PUT 'JobAlert/SetJobAlertPaused' $seeker1 "{`"id`":$organId,`"isPaused`":false}"
    $pass = $u.Status -eq 200 -and $u.Body.statusMessage -eq 'Job alert updated.' -and $pa.Body.statusMessage -eq 'Job alert paused.' -and $paused.isPaused -eq $true -and $null -eq $paused.nextRunAt -and $re.Status -eq 200 -and $re.Body.statusMessage -eq 'Job alert resumed.'
    Check 'E6-07' 'Update 200 "Job alert updated."; pause "Job alert paused." (isPaused, nextRunAt null); resume "Job alert resumed."' $pass "$($u.Status) $($u.Body.statusMessage) / $($pa.Body.statusMessage) $($paused.isPaused) $($paused.nextRunAt) / $($re.Body.statusMessage)"

    # E6-08 the run: a job of diocese 1 only (seeker 1 may see it, seeker 2 may not), published after the alerts (and after the resume)
    Start-Sleep -Milliseconds 300
    $job1 = New-OpenJob 'E2E JP6 Organist' $et1 1 $d1
    $batch = Invoke-AlertRun
    $n1 = @(Get-Notices9 $seeker1); $n2 = @(Get-Notices9 $seeker2)
    $nAll = $n1 | Where-Object { [int]$_.jobAlertId -eq $allId }; $nOrgan = $n1 | Where-Object { [int]$_.jobAlertId -eq $organId }
    $sent = (Invoke-Sql "SELECT COUNT(1) AS n FROM JobPortal.JobAlertSent WHERE JobId = $job1 AND JobAlertId = $farId").Rows[0].n
    $pass = [int]$batch.Result -eq 1 -and [int]$batch.JobsSent -eq 2 -and [int]$batch.AlertsFailed -eq 0 -and $n1.Count -eq 2 -and $nAll.text -eq '1 new job matches your alert "E2E JP6 All".' -and $nOrgan.text -eq '1 new job matches your alert "E2E JP6 Organ".' -and $nAll.isRead -eq $false -and $n2.Count -eq 0 -and $sent -eq 0
    Check 'E6-08' 'The run (usp_AlertRun_Manage, as the worker): the diocese-1 job sent to both alerts of seeker 1, not to seeker 2; one kind-9 notice per alert with its sentence and jobAlertId' $pass "batch $($batch.Result) sent $($batch.JobsSent) failed $($batch.AlertsFailed) / seeker1 $($n1.Count) [$(($n1 | ForEach-Object { $_.text }) -join ' | ')] / seeker2 $($n2.Count) / far sent $sent"

    # E6-09 Alert Jobs: the job with sentAt; the alert's notice read after it; seeker 2's alert finds nothing
    $aj = Invoke-Api GET "JobAlert/GetJobAlertJobs?id=$allId&pageNumber=1&pageSize=20" $seeker1 $null
    $card = @($aj.Body.resultData.page.items)[0]
    $readAfter = (Get-Notices9 $seeker1 | Where-Object { [int]$_.jobAlertId -eq $allId }).isRead
    $aj2 = Invoke-Api GET "JobAlert/GetJobAlertJobs?id=$farId" $seeker2 $null
    $pass = $aj.Status -eq 200 -and (Test-Names $aj.Body.resultData 'alert,page') -and (Test-Names $aj.Body.resultData.alert 'id,name') -and $aj.Body.resultData.alert.name -eq 'E2E JP6 All' -and [int]$aj.Body.resultData.page.totalCount -eq 1 -and [int]$card.id -eq $job1 -and $card.sentAt -and $card.title -eq 'E2E JP6 Organist' -and $readAfter -eq $true -and [int]$aj2.Body.resultData.page.totalCount -eq 0
    Check 'E6-09' 'GetJobAlertJobs { alert { id, name }, page }: the job with sentAt; the alert''s kind-9 notice read after it; seeker 2''s alert 0 jobs' $pass "$($aj.Status) [$(Get-Names $aj.Body.resultData)] total $($aj.Body.resultData.page.totalCount) card $($card.id) sentAt $($card.sentAt) read $readAfter / far $($aj2.Body.resultData.page.totalCount)"

    # E6-10 a second run sends nothing again and raises no notice
    $batch2 = Invoke-AlertRun
    $n1b = @(Get-Notices9 $seeker1)
    Check 'E6-10' 'A second run: 0 jobs sent, no notice written or raised' ([int]$batch2.JobsSent -eq 0 -and [int]$batch2.NoticesWritten -eq 0 -and [int]$batch2.NoticesRaised -eq 0 -and $n1b.Count -eq 2) "sent $($batch2.JobsSent) written $($batch2.NoticesWritten) raised $($batch2.NoticesRaised) notices $($n1b.Count)"

    # E6-11 the list after the run: lastRunAt and the new-jobs count of the Organ alert (its notice is unread)
    $after = @((Invoke-Api GET 'JobAlert/GetJobAlerts' $seeker1 $null).Body.resultData)
    $rowAll = $after | Where-Object { $_.id -eq $allId }; $rowOrgan = $after | Where-Object { $_.id -eq $organId }
    Check 'E6-11' 'GetJobAlerts after the run: lastRunAt set; unreadCount 1 for Organ (unread), 0 for All (read through Alert Jobs)' ($rowAll.lastRunAt -and $rowOrgan.unreadCount -eq 1 -and $rowAll.unreadCount -eq 0) "$($rowAll.lastRunAt) / $($rowOrgan.unreadCount) $($rowAll.unreadCount)"

    # E6-12 the job closed: Alert Jobs no longer shows it
    $close = Invoke-Api POST 'Job/CloseJob' $org "{`"id`":$job1}"
    $ajc = Invoke-Api GET "JobAlert/GetJobAlertJobs?id=$allId" $seeker1 $null
    Check 'E6-12' 'The job closed by the poster: Alert Jobs 200 with 0 jobs (the sent row stays, the job is not visible)' ($close.Status -eq 200 -and $ajc.Status -eq 200 -and [int]$ajc.Body.resultData.page.totalCount -eq 0) "$($close.Status) / $($ajc.Status) $($ajc.Body.resultData.page.totalCount)"

    # E6-13 Jobs for You: no skill and no preference -> hasSignals false, empty
    $fy0 = Invoke-Api GET 'JobSearch/GetJobsForYou?pageNumber=1&pageSize=20' $seeker1 $null
    Check 'E6-13' 'Jobs for You without skills or preferences: 200, hasSignals false, an empty page' ($fy0.Status -eq 200 -and (Test-Names $fy0.Body.resultData 'hasSignals,page') -and $fy0.Body.resultData.hasSignals -eq $false -and [int]$fy0.Body.resultData.page.totalCount -eq 0) "$($fy0.Status) [$(Get-Names $fy0.Body.resultData)] $($fy0.Body.resultData.hasSignals) $($fy0.Body.resultData.page.totalCount)"

    # E6-14 Jobs for You with a preferred employment type: own diocese + type (20 + 5 + 5 new) before Everyone + type (20 + 5 new); the reasons
    Invoke-Sql "INSERT INTO JobPortal.Preference (AccountId) VALUES ($seeker1Account); INSERT INTO JobPortal.PreferenceEmploymentType (AccountId, EmploymentTypeId) VALUES ($seeker1Account, $et2);" | Out-Null
    $jobD = New-OpenJob 'E2E JP6 Diocese Sexton' $et2 1 $d1
    $jobE = New-OpenJob 'E2E JP6 Everyone Sexton' $et2 0 0
    # the shared database can hold other jobs that rank above the test jobs: the pages are read in order until both test jobs are seen (at most 20 pages).
    # The read follows the publish at once and is not repeated: a job is visible from the first read after its publish (script 734 compares PublishAt with the
    # clock rounded to the millisecond, as usp_Job_Manage stores it; before 734 this read missed the job in about one run in four)
    $fy = Invoke-Api GET 'JobSearch/GetJobsForYou?pageNumber=1&pageSize=50' $seeker1 $null
    $mine = @(@($fy.Body.resultData.page.items) | Where-Object { $_.title -like 'E2E JP6*' })
    for ($page = 2; $mine.Count -lt 2 -and $page -le 20 -and ($page - 1) * 50 -lt [int]$fy.Body.resultData.page.totalCount; $page++) {
        $more = Invoke-Api GET "JobSearch/GetJobsForYou?pageNumber=$page&pageSize=50" $seeker1 $null
        $mine += @(@($more.Body.resultData.page.items) | Where-Object { $_.title -like 'E2E JP6*' })
    }
    $rD = $mine | Where-Object { [int]$_.id -eq $jobD }; $rE = $mine | Where-Object { [int]$_.id -eq $jobE }
    $pass = $fy.Status -eq 200 -and $fy.Body.resultData.hasSignals -eq $true -and $mine.Count -eq 2 -and [int]$mine[0].id -eq $jobD -and [int]$mine[1].id -eq $jobE -and (Test-Names $rD.reasons 'skillMatches,employmentType,workplaceType,place,isNew') -and $rD.reasons.employmentType -eq $true -and $rD.reasons.place -eq 3 -and $rD.reasons.isNew -eq $true -and $rD.reasons.skillMatches -eq 0 -and $rD.reasons.workplaceType -eq $false -and $rE.reasons.place -eq 0 -and $rE.reasons.employmentType -eq $true -and $rD.PSObject.Properties.Name -notcontains 'placeMatch'
    if (-not $pass) {
        $retry = @(@((Invoke-Api GET 'JobSearch/GetJobsForYou?pageNumber=1&pageSize=50' $seeker1 $null).Body.resultData.page.items) | Where-Object { $_.title -like 'E2E JP6*' })
        Write-Output "E6-14 diagnostic: a second read lists $(($retry | ForEach-Object { $_.title }) -join ', ')"
    }
    $why = if ($pass) { '' } else { (Invoke-Sql "SELECT CONCAT('total ', $([int]$fy.Body.resultData.page.totalCount), ' visibleE ', (SELECT COUNT(1) FROM JobPortal.fn_VisibleJob($seeker1Account) AS v WHERE v.JobId = $jobE), ' publishE-now ms ', (SELECT DATEDIFF(MILLISECOND, SYSUTCDATETIME(), PublishAt) FROM JobPortal.Job WHERE Id = $jobE), ' status ', (SELECT Status FROM JobPortal.Job WHERE Id = $jobE), ' audience ', (SELECT STRING_AGG(CONCAT(PlaceKind, ':', PlaceId), ',') FROM JobPortal.JobAudience WHERE JobId = $jobE)) AS w").Rows[0].w }
    Check 'E6-14' 'Jobs for You: hasSignals true; the own-diocese job before the Everyone job; reasons { skillMatches, employmentType, workplaceType, place, isNew } (place 3 own diocese, 0 for Everyone); the closed job not listed' $pass "$($fy.Status) $($fy.Body.resultData.hasSignals) [$(($mine | ForEach-Object { $_.title }) -join ', ')] [$(Get-Names $rD.reasons)] place $($rD.reasons.place)/$($rE.reasons.place) $why"

    # E6-15 the notice list: a kind-9 row carries jobAlertId; deleting the alert removes its notices
    $before9 = @(Get-Notices9 $seeker1)
    $del = Invoke-Api DELETE "JobAlert/DeleteJobAlert?id=$organId" $seeker1 $null
    $after9 = @(Get-Notices9 $seeker1)
    $again = Invoke-Api DELETE "JobAlert/DeleteJobAlert?id=$organId" $seeker1 $null
    $pass = @($before9 | Where-Object { [int]$_.jobAlertId -eq $organId }).Count -eq 1 -and $del.Status -eq 200 -and $del.Body.statusMessage -eq 'Job alert deleted.' -and @($after9 | Where-Object { [int]$_.jobAlertId -eq $organId }).Count -eq 0 -and $again.Status -eq 404
    Check 'E6-15' 'GetNotices rows of kind 9 carry jobAlertId; DeleteJobAlert 200 removes the alert''s notices; a second delete 404' $pass "$(@($before9).Count) -> $(@($after9).Count) / $($del.Status) $($del.Body.statusMessage) / $($again.Status)"

    # E6-16 page sizes over 50 and a body over 16 KB
    $q1 = Invoke-Api GET "JobAlert/GetJobAlertJobs?id=$allId&pageSize=51" $seeker1 $null; $q2 = Invoke-Api GET 'JobSearch/GetJobsForYou?pageSize=51' $seeker1 $null
    try { $big = Invoke-Api POST 'JobAlert/AddJobAlert' $seeker1 ("{`"name`":`"Big`",`"frequency`":1,`"search`":`"" + ('s' * 20000) + "`"}") } catch { $big = @{ Status = -1; Body = $null } }
    Check 'E6-16' 'Page size 51: 400 on Alert Jobs and Jobs for You; a body of 20 KB refused (413 / 400 / connection closed)' ($q1.Status -eq 400 -and $q2.Status -eq 400 -and @(400, 413, -1) -contains $big.Status) "$($q1.Status) $($q2.Status) $($big.Status)"

    # E6-17 the worker is off in the committed Development settings
    Check 'E6-17' 'BackgroundJob:Enabled and NoticeMail:Enabled are false in appsettings.Development.json (the run above was the procedure, not the worker)' ($settings.BackgroundJob.Enabled -eq $false -and $settings.NoticeMail.Enabled -eq $false) "$($settings.BackgroundJob.Enabled) $($settings.NoticeMail.Enabled)"
} finally {
    Invoke-Sql $cleanup | Out-Null
    Invoke-Sql "UPDATE JobPortal.JobLease SET Holder = NULL, LeaseUntil = '2000-01-01' WHERE Name = 'JobPortalWorker' AND Holder = 'E2E-JP6';" | Out-Null
    $rowsLeft = (Invoke-Sql "SELECT (SELECT COUNT(1) FROM JobPortal.Account WHERE Email IN ($emails)) + (SELECT COUNT(1) FROM JobPortal.Job WHERE Title LIKE N'E2E JP6%') + (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email IN ($emails)) + (SELECT COUNT(1) FROM JobPortal.JobAlert WHERE Name LIKE N'E2E JP6%') AS n;").Rows[0].n
    Check 'E6-CL' 'Test rows removed (accounts, jobs, alerts, notices, sent rows); the lease row freed' ($rowsLeft -eq 0) "$rowsLeft rows left"
}

$results | Format-Table -AutoSize | Out-String -Width 260 | Write-Output
$results | Where-Object Status -ne 'Pass' | ForEach-Object { "$($_.Id) actual: $($_.Actual)" }
$failed = @($results | Where-Object Status -ne 'Pass').Count
"$($results.Count - $failed) / $($results.Count) passed against $BaseUrl"
exit $failed
