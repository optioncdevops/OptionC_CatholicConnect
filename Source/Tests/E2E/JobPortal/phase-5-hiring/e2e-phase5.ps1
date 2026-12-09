<#
End-to-end check of Job Portal phase JP5 (hiring) against a running JobPortal API and the development database optionccom_parish.

What it proves (cases E5-01 to E5-22 of .claude/phases/JobPortal/phase-5-hiring/TEST.md):
  the Applicant actions refuse an anonymous call (401) and a seeker (403) and answer 404 to a poster of another unit on every applicant action and file; the
  seeker hiring actions refuse a poster (403); the poster notices of new applications are coalesced per job; the counts, the list (filters, search, sorts, the
  page and sort caps), the details (the snapshot as an object, the screen-out marks, the allowed statuses, the under-18 mark) and "viewed" set on the first open
  and seen by the seeker; the file download as an attachment with nosniff and 404 for another application's file; every refused and allowed transition and the
  stale expectedStatus 409; notes; messages both ways with "wait for a reply" (409) and the rate (429); propose, a second propose 409, accept, a second accept 409,
  another time, cancel; Selected cancels the coming interview; the notices of both roles with their sentences, mark one and mark all, another account's notice
  404; a withdrawn application (poster notice, the name and dates only, no interview, file 404, status and messages 409); another seeker 404; a body over 16 KB
  refused. Since the JP5 review (scripts 725, 726): the thread's isNew, an interview start with an offset compared and stored in UTC (E5-21), the seeker's
  status notices coalesced per application (E5-22).
Accounts are created through JobPortal.usp_Account_Manage ActionId 1 as the CFR launch does (two organization posters of one unit, one of another unit, two
seekers with a parish-site row), tokens are signed with the Development key of the JobPortal settings (as e2e-phase4.ps1), the job through the poster API.

Needs: the API running and, in this shell, the connection string in $env:ConnectionStrings__ConnString (never written to a file). Test rows use e-mails at
example.invalid and jobs titled "E2E JP5 ..."; they are removed at the end, also after a failure, with every file the test stored.
Usage: powershell -File e2e-phase5.ps1 [-BaseUrl http://localhost:5090]   (through the gateway: -BaseUrl http://localhost:5080/job-portal)
#>
param([string]$BaseUrl = 'http://localhost:5090')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$settings = Get-Content (Join-Path $root 'Source\Backend\src\Services\JobPortal\CatholicConnect.JobPortal.API\appsettings.Development.json') -Raw | ConvertFrom-Json
if (-not $env:ConnectionStrings__ConnString) { throw 'Set $env:ConnectionStrings__ConnString to the development connection string first.' }
$builder = New-Object System.Data.SqlClient.SqlConnectionStringBuilder($env:ConnectionStrings__ConnString)
if ($builder.InitialCatalog -ne 'optionccom_parish') { throw "The connection string points at $($builder.InitialCatalog), not optionccom_parish." }
$fileRoot = $settings.ApplicationFilePath.Doc_BasePath
$applicationFolder = Join-Path $fileRoot 'Applications'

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
# Reads a file answer: the status, the content type, the content disposition and the length.
function Get-File([string]$path, [string]$token) {
    $response = Send-Request (New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Get, "$BaseUrl/api/v1/$path")) $token
    $bytes = $response.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult()
    $type = if ($response.Content.Headers.ContentType) { $response.Content.Headers.ContentType.MediaType } else { '' }
    return @{ Status = [int]$response.StatusCode; Type = $type; Disposition = "$($response.Content.Headers.ContentDisposition)"; Length = $bytes.Length }
}
# Sends a multipart form: text fields (an array value is sent as repeated fields) and files as @{ Field; Name; Bytes }.
function Send-Form([string]$path, [string]$token, [System.Collections.IDictionary]$fields, [object[]]$files) {
    $form = New-Object System.Net.Http.MultipartFormDataContent
    foreach ($key in $fields.Keys) { foreach ($value in @($fields[$key])) { if ($null -ne $value) { $form.Add((New-Object System.Net.Http.StringContent([string]$value)), $key) } } }
    foreach ($file in @($files)) {
        if (-not $file) { continue }
        $content = New-Object System.Net.Http.ByteArrayContent(, [byte[]]$file.Bytes)
        $content.Headers.ContentType = New-Object System.Net.Http.Headers.MediaTypeHeaderValue('application/octet-stream')
        $form.Add($content, $file.Field, $file.Name)
    }
    $request = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Post, "$BaseUrl/api/v1/$path")
    $request.Content = $form
    return Read-Answer (Send-Request $request $token)
}
function ConvertTo-Body($value) { ConvertTo-Json -InputObject $value -Depth 8 -Compress }
function New-Bytes([byte[]]$head, [int]$length) { $bytes = New-Object byte[] $length; [Array]::Copy($head, $bytes, $head.Length); return ,$bytes }
function Get-Names($object) { if ($null -eq $object) { return '' }; (@($object.PSObject.Properties.Name) | Sort-Object) -join ',' }
# True when the object has exactly the given property names (in any order).
function Test-Names($object, [string]$expected) { (Get-Names $object) -eq ((@($expected -split ',') | Sort-Object) -join ',') }
function Get-NewApplicationFiles { @(if (Test-Path $applicationFolder) { Get-ChildItem $applicationFolder -File | Where-Object { $applicationFilesBefore -notcontains $_.Name } }) }

# Saves a job of the organization poster, its form, its audience (one diocese) and publishes it; answers its id.
function New-OpenJob([string]$title, [int]$applyMethod, [int]$resumeMode, [int]$coverLetterMode, [int]$dioceseId, [object[]]$questions) {
    $job = [ordered]@{ hiringKind = [int]$orgUnit.hiringKind; hiringId = [int]$orgUnit.hiringId; title = $title; categoryId = [int]$options.categories[0].id; employmentTypeId = [int]$options.employmentTypes[0].id
        openings = 2; aboutRole = '<p>Serves the parish.</p>'; workplaceTypeId = [int]$options.workplaceTypes[0].id; location = 'E2E Town'; closingDate = $closing
        applyMethod = $applyMethod; applyUrl = $(if ($applyMethod -eq 2) { 'https://example.org/jp5-apply' } else { $null }); resumeMode = $resumeMode; coverLetterMode = $coverLetterMode
        skillIds = @([int]$options.skills[0].id); languages = @('English'); requirements = @('A clean record') }
    $saved = Invoke-Api POST 'Job/SaveJob' $org (ConvertTo-Body $job)
    $id = [int]$saved.Body.resultData
    if ($id -le 0) { throw "The job $title could not be saved: $($saved.Status) $($saved.Body.statusMessage) $(ConvertTo-Body $saved.Body.errors)" }
    if ($questions) {
        $r = Invoke-Api PUT 'Job/SaveJobForm' $org (ConvertTo-Body ([ordered]@{ jobId = $id; questions = $questions }))
        if ($r.Status -ne 200) { throw "The form of $title could not be saved: $($r.Status) $($r.Body.statusMessage) $(ConvertTo-Body $r.Body.errors)" }
    }
    $r = Invoke-Api PUT 'Job/SaveJobAudience' $org (ConvertTo-Body ([ordered]@{ jobId = $id; openToMovers = $false; places = @([ordered]@{ placeKind = 1; placeId = $dioceseId }) ; groups = @(); version = (Get-AudienceVersion $org $id) }))
    if ($r.Status -ne 200) { throw "The audience of $title could not be saved: $($r.Status) $($r.Body.statusMessage)" }
    $r = Invoke-Api POST 'Job/PublishJob' $org "{`"id`":$id}"
    if ($r.Status -ne 200) { throw "$title could not be published: $($r.Status) $($r.Body.statusMessage)" }
    return $id
}

$results = New-Object System.Collections.Generic.List[object]
function Check([string]$id, [string]$case, [bool]$pass, [string]$actual) {
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Status = $(if ($pass) { 'Pass' } else { 'Fail' }); Actual = $actual })
}
function Get-Status($answers) { (@($answers | ForEach-Object { "$($_.Status)" })) -join ',' }

$posterEmail = 'jp5-e2e-poster@example.invalid'; $colleagueEmail = 'jp5-e2e-colleague@example.invalid'; $otherPosterEmail = 'jp5-e2e-otherunit@example.invalid'
$seekerEmail = 'jp5-e2e-seeker@example.invalid'; $minorEmail = 'jp5-e2e-minor@example.invalid'
$emails = "N'$posterEmail', N'$colleagueEmail', N'$otherPosterEmail', N'$seekerEmail', N'$minorEmail'"
$accountsSql = "DECLARE @Accounts TABLE (Id int); INSERT INTO @Accounts SELECT Id FROM JobPortal.Account WHERE Email IN ($emails);"
$jobsSql = "DECLARE @Jobs TABLE (Id int); INSERT INTO @Jobs SELECT Id FROM JobPortal.Job WHERE Title LIKE N'E2E JP5%' OR CreatedBy IN (SELECT Id FROM @Accounts);"
# Notice.AccountId and Notice.JobId do not cascade (script 718): the notices go first; deleting the applications removes their notes, messages and interviews
$cleanup = @"
$accountsSql
$jobsSql
DELETE FROM JobPortal.Notice WHERE AccountId IN (SELECT Id FROM @Accounts) OR JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.Application WHERE JobId IN (SELECT Id FROM @Jobs) OR AccountId IN (SELECT Id FROM @Accounts);
DELETE FROM JobPortal.SavedJob WHERE JobId IN (SELECT Id FROM @Jobs) OR AccountId IN (SELECT Id FROM @Accounts);
DELETE FROM JobPortal.JobView WHERE JobId IN (SELECT Id FROM @Jobs) OR AccountId IN (SELECT Id FROM @Accounts);
DELETE FROM JobPortal.JobAudienceHistory WHERE JobId IN (SELECT Id FROM @Jobs) OR ChangedBy IN (SELECT Id FROM @Accounts);
DELETE FROM JobPortal.JobAudience WHERE JobId IN (SELECT Id FROM @Jobs);
DELETE o FROM JobPortal.JobQuestionOption AS o JOIN JobPortal.JobQuestion AS q ON q.Id = o.QuestionId WHERE q.JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.JobQuestion WHERE JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.JobSkill WHERE JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.JobLanguage WHERE JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.JobRequirement WHERE JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.Job WHERE Id IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.Resume WHERE AccountId IN (SELECT Id FROM @Accounts);
DELETE FROM JobPortal.Account WHERE Id IN (SELECT Id FROM @Accounts);
DELETE FROM dbo.UserDetails WHERE Email IN ($emails);
"@
$fileQuery = @"
$accountsSql
$jobsSql
SELECT 'Applications' AS D, f.FileName AS F FROM JobPortal.ApplicationFile AS f JOIN JobPortal.Application AS a ON a.Id = f.ApplicationId WHERE a.JobId IN (SELECT Id FROM @Jobs) OR a.AccountId IN (SELECT Id FROM @Accounts)
UNION ALL SELECT 'Seekers\Resumes', FileName FROM JobPortal.Resume WHERE AccountId IN (SELECT Id FROM @Accounts);
"@
function Remove-TestFiles {
    $paths = @((Invoke-Sql $fileQuery).Rows | ForEach-Object { Join-Path (Join-Path $fileRoot $_.D) $_.F })
    foreach ($path in $paths) { Remove-Item $path -ErrorAction SilentlyContinue }
    return ,$paths
}
# Creates (or refreshes) the organization Poster account of an e-mail, as the CFR launch does, and answers its id.
function New-OrgPoster([string]$email, [int]$sourceId, [int]$orgId, [string]$first) {
    $json = '[{"SourceId":' + $sourceId + ',"FirstName":"' + $first + '","LastName":"Poster","RoleId":2,"OrganizationId":' + $orgId + ',"OrganizationName":"E2E JP5 Org ' + $orgId + '","IsAdult":true}]'
    return [int]((Invoke-Sql "EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'$email', @OrganizationUsers = N'$json';").Rows | Where-Object { $_.PortalRole -eq 4 } | Select-Object -First 1).AccountId
}
function Json-Text($value) { if ($null -eq $value) { 'null' } else { $value } }

$pdf = [byte[]][Text.Encoding]::ASCII.GetBytes('%PDF-1.4 jp5 e2e test file')
$storedPaths = @()
$applicationFilesBefore = @()
try {
    Remove-TestFiles | Out-Null
    Invoke-Sql $cleanup | Out-Null
    if (Test-Path $applicationFolder) { $applicationFilesBefore = @(Get-ChildItem $applicationFolder -File | ForEach-Object { $_.Name }) }
    $parish = (Invoke-Sql 'SELECT TOP (1) p.Id, p.DioceseId FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0 WHERE p.IsDeleted = 0 AND p.VicariateId IS NOT NULL AND p.MainParishId IS NULL ORDER BY p.Id').Rows[0]
    $seekerDiocese = [int]$parish.DioceseId
    Invoke-Sql "INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted) VALUES ($seekerDiocese, $($parish.Id), N'$seekerEmail', 0x00, N'Dora', N'Seeker', 7, 1, 0, 0), ($seekerDiocese, $($parish.Id), N'$minorEmail', 0x00, N'Eve', N'Minor', 7, 1, 0, 0);" | Out-Null
    $posterAccount = New-OrgPoster $posterEmail -910501 990501 'Ann'
    $colleagueAccount = New-OrgPoster $colleagueEmail -910502 990501 'Ben'
    $otherAccount = New-OrgPoster $otherPosterEmail -910503 990502 'Cid'
    $seekerAccount = [int](Invoke-Sql "EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'$seekerEmail';").Rows[0].AccountId
    $minorAccount = [int](Invoke-Sql "EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'$minorEmail';").Rows[0].AccountId
    Invoke-Sql "UPDATE JobPortal.Account SET IsAdult = 1 WHERE Id = $seekerAccount; UPDATE JobPortal.Account SET IsAdult = 0 WHERE Id = $minorAccount;" | Out-Null
    $org = New-Token $posterAccount; $colleague = New-Token $colleagueAccount; $otherUnit = New-Token $otherAccount; $seeker = New-Token $seekerAccount; $minor = New-Token $minorAccount

    $options = (Invoke-Api GET 'Job/GetJobOptions' $org $null).Body.resultData
    $orgUnit = @($options.hiringUnits)[0]
    $closing = (Get-Date).ToUniversalTime().AddDays(30).ToString('yyyy-MM-dd')
    $questions = @(
        [ordered]@{ kind = 3; text = 'Can you play on Sundays?'; isRequired = $true; options = @([ordered]@{ text = 'Yes'; isScreenOut = $false }, [ordered]@{ text = 'No'; isScreenOut = $true }) },
        [ordered]@{ kind = 8; text = 'Your licence'; isRequired = $false; options = @() }
    )
    $jobA = New-OpenJob 'E2E JP5 Organist' 1 2 2 $seekerDiocese $questions
    $form = (Invoke-Api GET "Application/GetApplyForm?jobId=$jobA" $seeker $null).Body.resultData
    $qYes = @($form.questions) | Where-Object { $_.kind -eq 3 } | Select-Object -First 1; $qFile = @($form.questions) | Where-Object { $_.kind -eq 8 } | Select-Object -First 1
    $yes = [int]($qYes.options | Where-Object { $_.text -eq 'Yes' }).id; $no = [int]($qYes.options | Where-Object { $_.text -eq 'No' }).id
    $a1 = Send-Form 'Application/Apply' $seeker ([ordered]@{ jobId = $jobA; coverLetter = 'Dear team'; answers = (ConvertTo-Body @([ordered]@{ questionId = [int]$qYes.id; value = $null; optionIds = @($yes) })); answerFileQuestionIds = $qFile.id }) @(@{ Field = 'resumeFile'; Name = 'dora-cv.pdf'; Bytes = $pdf }, @{ Field = 'answerFiles'; Name = 'licence.pdf'; Bytes = $pdf })
    $a2 = Send-Form 'Application/Apply' $minor ([ordered]@{ jobId = $jobA; answers = (ConvertTo-Body @([ordered]@{ questionId = [int]$qYes.id; value = $null; optionIds = @($no) })) }) @(@{ Field = 'resumeFile'; Name = 'eve-cv.pdf'; Bytes = $pdf })
    if ($a1.Status -ne 201 -or $a2.Status -ne 201) { throw "Setup applications failed: $($a1.Status) $($a1.Body.statusMessage) / $($a2.Status) $($a2.Body.statusMessage)" }
    $app1 = [int]$a1.Body.resultData.id; $app2 = [int]$a2.Body.resultData.id
    $files1 = Invoke-Sql "SELECT Id, Kind FROM JobPortal.ApplicationFile WHERE ApplicationId = $app1 ORDER BY Kind"
    $resume1 = [int]($files1.Rows | Where-Object { $_.Kind -eq 1 }).Id; $answerFile1 = [int]($files1.Rows | Where-Object { $_.Kind -eq 2 }).Id
    $resume2 = [int](Invoke-Sql "SELECT Id FROM JobPortal.ApplicationFile WHERE ApplicationId = $app2 AND Kind = 1").Rows[0].Id

    # E5-01 / 02 refusals by role
    $n1 = Invoke-Api GET "Applicant/GetApplicants?jobId=$jobA" $null $null; $n2 = Invoke-Api GET 'Notice/GetUnreadNoticeCount' $null $null
    Check 'E5-01' 'Applicant and Notice without a token: 401' ($n1.Status -eq 401 -and $n2.Status -eq 401) "$($n1.Status) / $($n2.Status)"
    $r = @((Invoke-Api GET "Applicant/GetApplicants?jobId=$jobA" $seeker $null), (Invoke-Api PUT 'Applicant/ChangeApplicantStatus' $seeker "{`"applicationId`":$app1,`"expectedStatus`":1,`"newStatus`":2}"),
           (Invoke-Api GET "Application/GetApplicationMessages?applicationId=$app1" $org $null), (Invoke-Api PUT 'Application/AcceptInterview?id=1' $org $null))
    Check 'E5-02' 'A seeker token on the Applicant actions and a poster token on the seeker hiring actions: 403' (@($r | Where-Object { $_.Status -eq 403 }).Count -eq 4) (Get-Status $r)

    # E5-03 another unit's poster: 404 on every applicant action and file
    $r = @((Invoke-Api GET "Applicant/GetApplicantCounts?jobId=$jobA" $otherUnit $null), (Invoke-Api GET "Applicant/GetApplicants?jobId=$jobA" $otherUnit $null),
           (Invoke-Api GET "Applicant/GetApplicant?id=$app1" $otherUnit $null), (Get-File "Applicant/GetApplicantFile?applicationId=$app1&fileId=$resume1" $otherUnit),
           (Invoke-Api PUT 'Applicant/ChangeApplicantStatus' $otherUnit "{`"applicationId`":$app1,`"expectedStatus`":1,`"newStatus`":2}"),
           (Invoke-Api POST 'Applicant/AddApplicantNote' $otherUnit "{`"applicationId`":$app1,`"note`":`"x`"}"),
           (Invoke-Api GET "Applicant/GetApplicantMessages?applicationId=$app1" $otherUnit $null), (Invoke-Api POST 'Applicant/SendApplicantMessage' $otherUnit "{`"applicationId`":$app1,`"body`":`"x`"}"),
           (Invoke-Api POST 'Applicant/ProposeInterview' $otherUnit "{`"applicationId`":$app1,`"startsAt`":`"$((Get-Date).ToUniversalTime().AddDays(3).ToString('yyyy-MM-ddTHH:mm:ssZ'))`",`"timeZoneId`":`"UTC`",`"durationMinutes`":30,`"mode`":3,`"location`":`"Call`"}"))
    $texts = @($r | ForEach-Object { if ($_.Body) { $_.Body.statusMessage } else { '' } })
    $viewed = (Invoke-Sql "SELECT FirstViewedAt FROM JobPortal.Application WHERE Id = $app1").Rows[0].FirstViewedAt
    Check 'E5-03' 'A poster of another unit: 404 on counts and list ("Job not found."), detail, status, note, messages, proposal ("Applicant not found.") and the file; nothing marked viewed' (@($r | Where-Object { $_.Status -eq 404 }).Count -eq 9 -and $texts[0] -eq 'Job not found.' -and $texts[1] -eq 'Job not found.' -and $texts[2] -eq 'Applicant not found.' -and $texts[8] -eq 'Applicant not found.' -and $viewed -is [DBNull]) "$(Get-Status $r) | $($texts -join ' / ')"

    # E5-04 the coalesced kind-1 notices of the unit
    $nA = (Invoke-Api GET 'Notice/GetNotices?pageSize=20' $org $null).Body.resultData; $nB = (Invoke-Api GET 'Notice/GetNotices' $colleague $null).Body.resultData; $nO = (Invoke-Api GET 'Notice/GetNotices' $otherUnit $null).Body.resultData
    $first = @($nA.items)[0]
    Check 'E5-04' 'Both posters of the unit have one notice "2 new applications for E2E JP5 Organist." (target the job), the other unit none; the notice fields' ([int]$nA.totalCount -eq 1 -and [int]$nB.totalCount -eq 1 -and [int]$nO.totalCount -eq 0 -and $first.text -eq '2 new applications for E2E JP5 Organist.' -and [int]$first.jobId -eq $jobA -and $first.isRead -eq $false -and (Test-Names $first 'applicationId,createdAt,id,isRead,jobAlertId,jobId,kind,text')) "$($nA.totalCount)/$($nB.totalCount)/$($nO.totalCount) [$($first.text)] $(Get-Names $first)"

    # E5-05 counts
    $c = Invoke-Api GET "Applicant/GetApplicantCounts?jobId=$jobA" $colleague $null
    $counts = (@($c.Body.resultData.counts | ForEach-Object { "$($_.status):$($_.count)" })) -join ','
    Check 'E5-05' 'GetApplicantCounts: job title, state 3 (Open), openings 2, the count of each status 1 to 5' ($c.Status -eq 200 -and $c.Body.resultData.jobTitle -eq 'E2E JP5 Organist' -and [int]$c.Body.resultData.state -eq 3 -and [int]$c.Body.resultData.openings -eq 2 -and $counts -eq '1:2,2:0,3:0,4:0,5:0' -and (Test-Names $c.Body.resultData 'counts,jobId,jobTitle,openings,state')) "$($c.Status) $($c.Body.resultData.jobTitle) $($c.Body.resultData.state) $counts"

    # E5-06 the list, filters, search, sorts and caps
    $l = Invoke-Api GET "Applicant/GetApplicants?jobId=$jobA&sortBy=3" $org $null
    $rows = @($l.Body.resultData.items); $eve = $rows | Where-Object { $_.applicationId -eq $app2 }
    $rowNames = 'appliedAt,applicantName,applicationId,headline,isNotQualified,isUnderAge,isViewed,nextInterviewAt,status,statusChangedAt,unreadMessages'
    $f1 = Invoke-Api GET "Applicant/GetApplicants?jobId=$jobA&notQualified=true" $org $null; $f2 = Invoke-Api GET "Applicant/GetApplicants?jobId=$jobA&search=minor" $org $null
    $f3 = Invoke-Api GET "Applicant/GetApplicants?jobId=$jobA&status=2" $org $null; $b1 = Invoke-Api GET "Applicant/GetApplicants?jobId=$jobA&sortBy=9" $org $null; $b2 = Invoke-Api GET "Applicant/GetApplicants?jobId=$jobA&pageSize=51" $org $null
    $pass = $l.Status -eq 200 -and [int]$l.Body.resultData.totalCount -eq 2 -and $rows[0].applicantName -eq 'Dora Seeker' -and $rows[1].applicantName -eq 'Eve Minor' -and (Test-Names $eve $rowNames) -and $eve.isNotQualified -eq $true -and $eve.isUnderAge -eq $true -and $rows[0].isUnderAge -eq $false -and [int]$f1.Body.resultData.totalCount -eq 1 -and [int]@($f1.Body.resultData.items)[0].applicationId -eq $app2 -and [int]$f2.Body.resultData.totalCount -eq 1 -and [int]$f3.Body.resultData.totalCount -eq 0 -and $b1.Status -eq 400 -and $b2.Status -eq 400
    Check 'E5-06' 'GetApplicants: sort 3 by name, the row fields, the minor not qualified and under 18; the not-qualified, search "minor" and status filters; sort 9 and page size 51: 400' $pass "$($l.Status) $($l.Body.resultData.totalCount) [$(($rows | ForEach-Object { $_.applicantName }) -join '|')] $(Get-Names $eve) / $($f1.Body.resultData.totalCount) $($f2.Body.resultData.totalCount) $($f3.Body.resultData.totalCount) $($b1.Status) $($b2.Status)"

    # E5-07 the details and "viewed"
    $d = Invoke-Api GET "Applicant/GetApplicant?id=$app1" $colleague $null; $dd = $d.Body.resultData
    $seen = (Invoke-Api GET "Application/GetMyApplication?id=$app1" $seeker $null).Body.resultData.viewedByEmployer
    $nv = Invoke-Api GET "Applicant/GetApplicants?jobId=$jobA&notViewed=true" $org $null
    $answer = @($dd.answers) | Where-Object { $_.kind -eq 3 } | Select-Object -First 1; $fileAnswer = @($dd.answers) | Where-Object { $_.kind -eq 8 } | Select-Object -First 1
    $pass = $d.Status -eq 200 -and $dd.applicantName -eq 'Dora Seeker' -and $dd.profile.firstName -eq 'Dora' -and $dd.profile.email -eq $seekerEmail -and $dd.coverLetter -eq 'Dear team' -and [int]$dd.resume.fileId -eq $resume1 -and $dd.resume.displayName -eq 'dora-cv.pdf' -and $answer.options[0].text -eq 'Yes' -and $answer.options[0].isScreenOut -eq $false -and [int]$fileAnswer.file.fileId -eq $answerFile1 -and (@($dd.allowedStatuses) -join ',') -eq '2,4' -and $dd.canMessage -eq $true -and $dd.firstViewedAt -and $seen -eq $true -and [int]$nv.Body.resultData.totalCount -eq 1 -and -not ($dd.PSObject.Properties.Name -contains 'profileSnapshot')
    Check 'E5-07' 'GetApplicant: the snapshot as the profile object (with the e-mail), cover letter, resume, answers with the screen-out marks and the file answer, allowedStatuses 2,4; the first open sets viewed (the seeker sees it, the not-viewed filter drops it)' $pass "$($d.Status) [$($dd.applicantName)] profile $($dd.profile.firstName) $($dd.profile.email) resume $($dd.resume.fileId) allowed $(@($dd.allowedStatuses) -join ',') seen $seen notViewed $($nv.Body.resultData.totalCount) fields $(Get-Names $dd)"

    # E5-08 / 09 the files
    $g1 = Get-File "Applicant/GetApplicantFile?applicationId=$app1&fileId=$resume1" $org; $g2 = Get-File "Applicant/GetApplicantFile?applicationId=$app1&fileId=$answerFile1" $org; $g3 = Get-File "Applicant/GetApplicantFile?applicationId=$app1&fileId=$resume2" $org
    Check 'E5-08' 'GetApplicantFile: the resume and the file answer as PDF attachments with their names; a file of another application with this application: 404' ($g1.Status -eq 200 -and $g1.Type -eq 'application/pdf' -and $g1.Disposition -match 'attachment' -and $g1.Disposition -match 'dora-cv.pdf' -and $g1.Length -eq $pdf.Length -and $g2.Status -eq 200 -and $g2.Disposition -match 'licence.pdf' -and $g3.Status -eq 404) "$($g1.Status) $($g1.Type) [$($g1.Disposition)] / $($g2.Status) [$($g2.Disposition)] / $($g3.Status)"
    $fileAnswerHeaders = (Send-Request (New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Get, "$BaseUrl/api/v1/Applicant/GetApplicantFile?applicationId=$app1&fileId=$resume1")) $org).Headers
    $nosniff = if ($fileAnswerHeaders.Contains('X-Content-Type-Options')) { $fileAnswerHeaders.GetValues('X-Content-Type-Options') -join ',' } else { '' }
    Check 'E5-09' 'The file answer carries X-Content-Type-Options: nosniff' ($nosniff -eq 'nosniff') $nosniff

    # E5-10 the transitions
    $t1 = Invoke-Api PUT 'Applicant/ChangeApplicantStatus' $org "{`"applicationId`":$app1,`"expectedStatus`":1,`"newStatus`":3}"
    $t2 = Invoke-Api PUT 'Applicant/ChangeApplicantStatus' $org "{`"applicationId`":$app1,`"expectedStatus`":2,`"newStatus`":3}"
    $t3 = Invoke-Api PUT 'Applicant/ChangeApplicantStatus' $org "{`"applicationId`":$app1,`"expectedStatus`":1,`"newStatus`":5}"
    $t4 = Invoke-Api PUT 'Applicant/ChangeApplicantStatus' $org "{`"applicationId`":$app1,`"expectedStatus`":1,`"newStatus`":2,`"note`":`"Strong candidate`"}"
    $t5 = Invoke-Api PUT 'Applicant/ChangeApplicantStatus' $colleague "{`"applicationId`":$app1,`"expectedStatus`":1,`"newStatus`":4}"
    $pass = $t1.Status -eq 409 -and $t1.Body.statusMessage -eq 'This status change is not allowed.' -and $t2.Status -eq 409 -and $t2.Body.statusMessage -eq 'This application has changed. Reload it and try again.' -and $t3.Status -eq 400 -and $t4.Status -eq 200 -and $t4.Body.statusMessage -eq 'Status updated.' -and $t5.Status -eq 409 -and $t5.Body.statusMessage -eq 'This application has changed. Reload it and try again.'
    Check 'E5-10' 'Applied -> Selected 409 not allowed; a stale expected status 409 changed; new status 5: 400; Applied -> Shortlisted with a note 200 "Status updated."; the colleague with the stale status 409' $pass "$($t1.Status) $($t1.Body.statusMessage) / $($t2.Status) / $($t3.Status) / $($t4.Status) $($t4.Body.statusMessage) / $($t5.Status) $($t5.Body.statusMessage)"

    # E5-11 notes and the history
    $o1 = Invoke-Api POST 'Applicant/AddApplicantNote' $colleague "{`"applicationId`":$app1,`"note`":`"Called the referee.`"}"; $o2 = Invoke-Api POST 'Applicant/AddApplicantNote' $org "{`"applicationId`":$app1,`"note`":`"   `"}"
    $dd = (Invoke-Api GET "Applicant/GetApplicant?id=$app1" $org $null).Body.resultData
    $h2 = @($dd.history) | Where-Object { $_.status -eq 2 } | Select-Object -First 1
    $myHistory = @((Invoke-Api GET "Application/GetMyApplication?id=$app1" $seeker $null).Body.resultData.history)
    $pass = $o1.Status -eq 201 -and $o1.Body.statusMessage -eq 'Note added.' -and [int]$o1.Body.resultData.id -gt 0 -and $o2.Status -eq 400 -and @($dd.notes).Count -eq 2 -and @($dd.notes)[0].note -eq 'Called the referee.' -and @($dd.notes)[0].byName -eq 'Ben Poster' -and $h2.note -eq 'Strong candidate' -and $h2.byName -eq 'Ann Poster' -and $myHistory.Count -eq 2 -and -not ($myHistory[1].PSObject.Properties.Name -contains 'note')
    Check 'E5-11' 'AddApplicantNote 201 "Note added." with { id }; a blank note 400; the notes (newest first, with the author) and the history with the status note and the poster; the seeker''s history carries no note' $pass "$($o1.Status) $($o1.Body.statusMessage) / $($o2.Status) / notes $(@($dd.notes).Count) [$(@($dd.notes)[0].byName)] history [$($h2.note) $($h2.byName)] seeker history $($myHistory.Count)"

    # E5-12 to 14 messages both ways, wait for a reply, the rate
    $m1 = Invoke-Api POST 'Applicant/SendApplicantMessage' $org "{`"applicationId`":$app1,`"body`":`"  Hello Dora  `"}"
    $sm = Invoke-Api GET 'Application/GetMyApplications' $seeker $null; $unread = [int](@($sm.Body.resultData.items) | Where-Object { $_.applicationId -eq $app1 }).unreadMessages
    $th = Invoke-Api GET "Application/GetApplicationMessages?applicationId=$app1" $seeker $null; $msg = @($th.Body.resultData.items)[0]
    $s = @(1..4 | ForEach-Object { Invoke-Api POST 'Application/SendApplicationMessage' $seeker "{`"applicationId`":$app1,`"body`":`"Message $_`"}" })
    $pass = $m1.Status -eq 201 -and $m1.Body.statusMessage -eq 'Message sent.' -and $unread -eq 1 -and $th.Status -eq 200 -and $msg.body -eq 'Hello Dora' -and $msg.senderName -eq 'E2E JP5 Org 990501' -and [int]$msg.side -eq 1 -and $msg.isNew -eq $true -and (Test-Names $msg 'body,id,isNew,isRead,senderName,sentAt,side') -and (Get-Status $s[0..2]) -eq '201,201,201' -and $s[3].Status -eq 409 -and $s[3].Body.statusMessage -eq 'Wait for a reply before you send more messages.'
    Check 'E5-12' 'Messages: the poster''s 201 (trimmed), My Applications unreadMessages 1, the seeker''s thread shows the employer by its hiring name and the unread message isNew (726); three seeker messages 201, the fourth 409 "Wait for a reply ..."' $pass "$($m1.Status) unread $unread thread [$($msg.senderName)] [$($msg.body)] $(Get-Names $msg) / $(Get-Status $s) $($s[3].Body.statusMessage)"
    $cn = @((Invoke-Api GET 'Notice/GetNotices?unreadOnly=true' $colleague $null).Body.resultData.items) | Where-Object { $_.kind -eq 4 } | Select-Object -First 1
    $pt = Invoke-Api GET "Applicant/GetApplicantMessages?applicationId=$app1&pageSize=2" $colleague $null
    $mine = @((Invoke-Api GET "Application/GetApplicationMessages?applicationId=$app1" $seeker $null).Body.resultData.items) | Where-Object { $_.side -eq 2 } | Select-Object -First 1
    $cn2 = @((Invoke-Api GET 'Notice/GetNotices?unreadOnly=true' $colleague $null).Body.resultData.items) | Where-Object { $_.kind -eq 4 } | Select-Object -First 1
    Check 'E5-13' 'The colleague''s notice "3 new messages from Dora Seeker about E2E JP5 Organist." (application target); its thread (page of 2, total 4, the applicant by name) marks the seeker''s messages (isNew on that first read) and that notice read; the seeker''s own message then isRead and not isNew' ($cn.text -eq '3 new messages from Dora Seeker about E2E JP5 Organist.' -and [int]$cn.applicationId -eq $app1 -and $pt.Status -eq 200 -and [int]$pt.Body.resultData.totalCount -eq 4 -and @($pt.Body.resultData.items).Count -eq 2 -and @($pt.Body.resultData.items)[0].senderName -eq 'Dora Seeker' -and @($pt.Body.resultData.items)[0].isNew -eq $true -and $mine.isRead -eq $true -and $mine.isNew -eq $false -and $null -eq $cn2) "[$($cn.text)] $($pt.Status) total $($pt.Body.resultData.totalCount) [$(@($pt.Body.resultData.items)[0].senderName)] read $($mine.isRead) new $(@($pt.Body.resultData.items)[0].isNew)/$($mine.isNew) after [$($cn2.text)]"
    $rate = @(1..10 | ForEach-Object { Invoke-Api POST 'Applicant/SendApplicantMessage' $org "{`"applicationId`":$app1,`"body`":`"Update $_`"}" })
    Check 'E5-14' 'The poster''s 10 messages in the hour on one application pass; the 11th: 429 "You are sending messages too quickly. Try again later."' (@($rate[0..8] | Where-Object { $_.Status -eq 201 }).Count -eq 9 -and $rate[9].Status -eq 429 -and $rate[9].Body.statusMessage -eq 'You are sending messages too quickly. Try again later.') (Get-Status $rate)

    # E5-15 to 17 interviews
    $startsAt = (Get-Date).ToUniversalTime().AddDays(3).ToString('yyyy-MM-ddTHH:mm:ssZ')
    $iv = "{`"applicationId`":$app1,`"startsAt`":`"$startsAt`",`"timeZoneId`":`"Europe/Rome`",`"durationMinutes`":45,`"mode`":2,`"meetingLink`":`"https://meet.example.org/jp5`",`"note`":`"Bring your licence`"}"
    $i0 = Invoke-Api POST 'Applicant/ProposeInterview' $org ($iv.Replace("`"applicationId`":$app1", "`"applicationId`":$app2"))
    $i1 = Invoke-Api POST 'Applicant/ProposeInterview' $org $iv; $i2 = Invoke-Api POST 'Applicant/ProposeInterview' $colleague $iv
    $i3 = Invoke-Api POST 'Applicant/ProposeInterview' $org ($iv.Replace('Europe/Rome', 'Mars/Olympus'))
    $ma = (Invoke-Api GET "Application/GetMyApplication?id=$app1" $seeker $null).Body.resultData; $iw = @($ma.interviews)[0]
    $interviewId = [int]$i1.Body.resultData.id
    $pass = $i0.Status -eq 409 -and $i0.Body.statusMessage -eq 'Shortlist the applicant before you propose an interview.' -and $i1.Status -eq 201 -and $i1.Body.statusMessage -eq 'Interview proposed.' -and $interviewId -gt 0 -and $i2.Status -eq 409 -and $i2.Body.statusMessage -eq 'An interview proposal is already waiting for an answer.' -and $i3.Status -eq 400 -and [int]$iw.id -eq $interviewId -and $iw.canAnswer -eq $true -and $iw.timeZoneId -eq 'Europe/Rome' -and $iw.meetingLink -eq 'https://meet.example.org/jp5' -and $ma.canMessage -eq $true -and (Test-Names $iw 'answerNote,canAnswer,cancelNote,durationMinutes,id,location,meetingLink,mode,note,startsAt,status,timeZoneId')
    Check 'E5-15' 'ProposeInterview: an Applied application 409 "Shortlist ..."; Shortlisted 201 { id }; a second 409 one waiting; an unknown time zone 400; the seeker sees it with canAnswer' $pass "$($i0.Status) $($i0.Body.statusMessage) / $($i1.Status) / $($i2.Status) $($i2.Body.statusMessage) / $($i3.Status) / $(Get-Names $iw)"
    $x1 = Invoke-Api PUT "Application/AcceptInterview?id=$interviewId" $minor $null; $x2 = Invoke-Api PUT "Application/AcceptInterview?id=$interviewId" $seeker $null; $x3 = Invoke-Api PUT "Application/AcceptInterview?id=$interviewId" $seeker $null
    $pk = @((Invoke-Api GET 'Notice/GetNotices' $org $null).Body.resultData.items) | Where-Object { $_.kind -eq 6 } | Select-Object -First 1
    Check 'E5-16' 'AcceptInterview: another seeker 404 "Interview not found."; 200 "Interview accepted."; again 409 "This interview can no longer be answered."; the poster''s notice "Dora Seeker accepted the interview for E2E JP5 Organist."' ($x1.Status -eq 404 -and $x1.Body.statusMessage -eq 'Interview not found.' -and $x2.Status -eq 200 -and $x2.Body.statusMessage -eq 'Interview accepted.' -and $x3.Status -eq 409 -and $x3.Body.statusMessage -eq 'This interview can no longer be answered.' -and $pk.text -eq 'Dora Seeker accepted the interview for E2E JP5 Organist.' -and [int]$pk.applicationId -eq $app1) "$($x1.Status) / $($x2.Status) / $($x3.Status) $($x3.Body.statusMessage) / [$($pk.text)]"
    # (S3) the phone proposal is sent with a +05:30 offset: the API stores the same UTC moment; 30 minutes ahead written with +14:00 is still refused
    $phoneUtc = (Get-Date).ToUniversalTime().AddDays(4); $phoneUtc = $phoneUtc.AddTicks(-($phoneUtc.Ticks % [TimeSpan]::TicksPerSecond))
    $phoneOffset = $phoneUtc.AddMinutes(330).ToString('yyyy-MM-ddTHH:mm:ss', [Globalization.CultureInfo]::InvariantCulture) + '+05:30'
    $soonOffset = (Get-Date).ToUniversalTime().AddMinutes(30).AddHours(14).ToString('yyyy-MM-ddTHH:mm:ss', [Globalization.CultureInfo]::InvariantCulture) + '+14:00'
    $phone = $iv.Replace('"mode":2', '"mode":3').Replace('"meetingLink":"https://meet.example.org/jp5"', '"location":"We call you"').Replace($startsAt, $phoneOffset)
    $soon = Invoke-Api POST 'Applicant/ProposeInterview' $org ($phone.Replace($phoneOffset, $soonOffset))
    $j1 = Invoke-Api POST 'Applicant/ProposeInterview' $org $phone
    $jStart = (@((Invoke-Api GET "Application/GetMyApplication?id=$app1" $seeker $null).Body.resultData.interviews) | Where-Object { [int]$_.id -eq [int]$j1.Body.resultData.id }).startsAt
    $jStartText = if ($jStart -is [DateTime]) { $jStart.ToString('yyyy-MM-ddTHH:mm:ss', [Globalization.CultureInfo]::InvariantCulture) } else { "$jStart".Substring(0, 19) }
    Check 'E5-21' 'ProposeInterview with an offset start (+05:30): 201 and the seeker sees the same UTC moment; a start 30 minutes ahead written with +14:00: 400 (compared in UTC)' ($soon.Status -eq 400 -and $j1.Status -eq 201 -and $jStartText -eq $phoneUtc.ToString('yyyy-MM-ddTHH:mm:ss', [Globalization.CultureInfo]::InvariantCulture)) "$($soon.Status) / $($j1.Status) [$phoneOffset] -> [$jStartText]"
    $j2 = Invoke-Api PUT 'Application/AskAnotherTime' $seeker "{`"interviewId`":$([int]$j1.Body.resultData.id),`"note`":`"Mornings suit me`"}"
    $j3 = Invoke-Api PUT 'Application/AskAnotherTime' $seeker "{`"interviewId`":$([int]$j1.Body.resultData.id),`"note`":`"`"}"
    $j4 = Invoke-Api POST 'Applicant/ProposeInterview' $org $iv
    $j5 = Invoke-Api PUT 'Applicant/CancelInterview' $colleague "{`"interviewId`":$([int]$j4.Body.resultData.id),`"note`":`"The room is taken`"}"; $j6 = Invoke-Api PUT 'Applicant/CancelInterview' $org "{`"interviewId`":$([int]$j4.Body.resultData.id)}"
    $sn = @((Invoke-Api GET 'Notice/GetNotices?pageSize=50' $seeker $null).Body.resultData.items | ForEach-Object { $_.text })
    $pn = @((Invoke-Api GET 'Notice/GetNotices?pageSize=50' $org $null).Body.resultData.items | ForEach-Object { $_.text })
    $pass = $j1.Status -eq 201 -and $j2.Status -eq 200 -and $j2.Body.statusMessage -eq 'Your request for another time has been sent.' -and $j3.Status -eq 400 -and $j4.Status -eq 201 -and $j5.Status -eq 200 -and $j5.Body.statusMessage -eq 'Interview cancelled.' -and $j6.Status -eq 409 -and $j6.Body.statusMessage -eq 'This interview can no longer be cancelled.' -and $sn -contains 'E2E JP5 Org 990501 cancelled the interview for E2E JP5 Organist.' -and $sn -contains 'E2E JP5 Org 990501 proposed an interview for E2E JP5 Organist.' -and $sn -contains 'Your application for E2E JP5 Organist is now Shortlisted.' -and $pn -contains 'Dora Seeker asked for another interview time for E2E JP5 Organist.'
    Check 'E5-17' 'A phone proposal, Ask For Another Time 200 (a blank note 400), a new proposal cancelled by the colleague 200, again 409; the seeker''s notices name the status, the proposals and the cancellation, the poster''s the request for another time' $pass "$($j1.Status) / $($j2.Status) / $($j3.Status) / $($j4.Status) / $($j5.Status) / $($j6.Status) $($j6.Body.statusMessage) / seeker [$($sn -join ' | ')]"

    # E5-18 Selected cancels the accepted coming interview; the notices of the seeker: mark one, another account's id, mark all
    $sel = Invoke-Api PUT 'Applicant/ChangeApplicantStatus' $org "{`"applicationId`":$app1,`"expectedStatus`":2,`"newStatus`":3}"
    $statuses = (@((Invoke-Api GET "Application/GetMyApplication?id=$app1" $seeker $null).Body.resultData.interviews | ForEach-Object { $_.status })) -join ','
    $sc = [int](Invoke-Api GET 'Notice/GetUnreadNoticeCount' $seeker $null).Body.resultData.count
    $k3n = @(@((Invoke-Api GET 'Notice/GetNotices?pageSize=50' $seeker $null).Body.resultData.items) | Where-Object { $_.kind -eq 3 -and [int]$_.applicationId -eq $app1 })
    Check 'E5-22' 'Shortlisted then Selected while the seeker had not read the first status notice: one kind-3 notice "... is now Selected." (725, coalesced per application)' ($k3n.Count -eq 1 -and $k3n[0].text -eq 'Your application for E2E JP5 Organist is now Selected.' -and $k3n[0].isRead -eq $false) "$($k3n.Count) [$(($k3n | ForEach-Object { $_.text }) -join ' | ')]"
    $one = @((Invoke-Api GET 'Notice/GetNotices?unreadOnly=true' $seeker $null).Body.resultData.items)[0]
    $k1 = Invoke-Api PUT "Notice/MarkNoticeRead?id=$($one.id)" $seeker $null; $k2 = Invoke-Api PUT "Notice/MarkNoticeRead?id=$($one.id)" $org $null
    $sc2 = [int](Invoke-Api GET 'Notice/GetUnreadNoticeCount' $seeker $null).Body.resultData.count
    $k3 = Invoke-Api PUT 'Notice/MarkAllNoticesRead' $seeker $null; $sc3 = [int](Invoke-Api GET 'Notice/GetUnreadNoticeCount' $seeker $null).Body.resultData.count
    $pass = $sel.Status -eq 200 -and $statuses -eq '4,3,4' -and $sc -ge 2 -and $k1.Status -eq 200 -and $k1.Body.statusMessage -eq 'Marked as read.' -and $k2.Status -eq 404 -and $k2.Body.statusMessage -eq 'Notice not found.' -and $sc2 -eq ($sc - 1) -and $k3.Status -eq 200 -and $k3.Body.statusMessage -eq 'All notices marked as read.' -and $sc3 -eq 0
    Check 'E5-18' 'Selected cancels the accepted coming interview (statuses 4,3,4); the seeker''s unread count, mark one 200 (another account 404 "Notice not found."), the count down by one, mark all 200 and 0' $pass "$($sel.Status) interviews $statuses count $sc -> $sc2 -> $sc3 / $($k1.Status) $($k2.Status) $($k2.Body.statusMessage) $($k3.Status)"

    # E5-19 the minor withdraws: the posters are told; the poster sees the name and dates only; file, status and messages refused
    # (S4) an open interview of App2 (written directly: App2 is not Shortlisted); the withdraw cancels it, and the withdrawn details must not show it
    Invoke-Sql "INSERT INTO JobPortal.Interview (ApplicationId, Status, StartsAt, TimeZoneId, DurationMinutes, Mode, Location, ProposedBy, ProposedAt) VALUES ($app2, 1, DATEADD(DAY, 5, SYSUTCDATETIME()), 'UTC', 30, 3, N'We call you', $posterAccount, SYSUTCDATETIME());" | Out-Null
    $w = Invoke-Api PUT "Application/WithdrawApplication?id=$app2" $minor $null
    $wn = @((Invoke-Api GET 'Notice/GetNotices' $colleague $null).Body.resultData.items) | Where-Object { $_.kind -eq 2 } | Select-Object -First 1
    $wd = (Invoke-Api GET "Applicant/GetApplicant?id=$app2" $org $null).Body.resultData
    $wf = Get-File "Applicant/GetApplicantFile?applicationId=$app2&fileId=$resume2" $org
    $ws = Invoke-Api PUT 'Applicant/ChangeApplicantStatus' $org "{`"applicationId`":$app2,`"expectedStatus`":5,`"newStatus`":2}"
    $wm = Invoke-Api POST 'Applicant/SendApplicantMessage' $org "{`"applicationId`":$app2,`"body`":`"Hello`"}"
    $wl = Invoke-Api GET "Applicant/GetApplicants?jobId=$jobA" $org $null; $wl5 = Invoke-Api GET "Applicant/GetApplicants?jobId=$jobA&status=5" $org $null; $wr = @($wl5.Body.resultData.items)[0]
    $pass = $w.Status -eq 200 -and $wn.text -eq 'Eve Minor withdrew the application for E2E JP5 Organist.' -and $wd.applicantName -eq 'Eve Minor' -and $null -eq $wd.profile -and $null -eq $wd.coverLetter -and $null -eq $wd.resume -and @($wd.answers).Count -eq 0 -and @($wd.history).Count -eq 2 -and $wd.withdrawnAt -and @($wd.allowedStatuses).Count -eq 0 -and $wd.canMessage -eq $false -and $wd.canProposeInterview -eq $false -and @($wd.interviews).Count -eq 0 -and $wf.Status -eq 404 -and $ws.Status -eq 409 -and $ws.Body.statusMessage -eq 'This application was withdrawn.' -and $wm.Status -eq 409 -and $wm.Body.statusMessage -eq 'Messages are closed for this application.' -and [int]$wl.Body.resultData.totalCount -eq 1 -and [int]$wl5.Body.resultData.totalCount -eq 1 -and $wr.statusChangedAt -and $null -eq $wr.headline
    Check 'E5-19' 'Withdraw: the colleague''s notice "Eve Minor withdrew ..."; the details with the name, the dates (withdrawnAt) and the history only, no interview (725); file 404; status 409 "This application was withdrawn."; messages 409 "Messages are closed ..."; the default list drops it, the Withdrawn filter shows statusChangedAt' $pass "$($w.Status) [$($wn.text)] profile-null $($null -eq $wd.profile) answers $(@($wd.answers).Count) history $(@($wd.history).Count) interviews $(@($wd.interviews).Count) / $($wf.Status) / $($ws.Status) $($ws.Body.statusMessage) / $($wm.Status) / $($wl.Body.resultData.totalCount) $($wl5.Body.resultData.totalCount) [$($wr.statusChangedAt)]"

    # E5-20 another seeker on the seeker hiring actions, and a body over 16 KB
    $e1 = Invoke-Api GET "Application/GetApplicationMessages?applicationId=$app1" $minor $null; $e2 = Invoke-Api POST 'Application/SendApplicationMessage' $minor "{`"applicationId`":$app1,`"body`":`"x`"}"
    try { $big = Invoke-Api POST 'Applicant/AddApplicantNote' $org ("{`"applicationId`":$app1,`"note`":`"" + ('n' * 20000) + "`"}") } catch { $big = @{ Status = -1; Body = $null } }
    $notes = [int](Invoke-Sql "SELECT COUNT(1) AS n FROM JobPortal.ApplicationNote WHERE ApplicationId = $app1").Rows[0].n
    Check 'E5-20' 'Another seeker: messages 404 "Application not found."; a note body of 20 KB refused (413 / 400 / connection closed) and not stored' ($e1.Status -eq 404 -and $e1.Body.statusMessage -eq 'Application not found.' -and $e2.Status -eq 404 -and @(400, 413, -1) -contains $big.Status -and $notes -eq 2) "$($e1.Status) $($e1.Body.statusMessage) / $($e2.Status) / $($big.Status) notes $notes"
} finally {
    $storedPaths = Remove-TestFiles
    Invoke-Sql $cleanup | Out-Null
    $rowsLeft = (Invoke-Sql "SELECT (SELECT COUNT(1) FROM JobPortal.Account WHERE Email IN ($emails)) + (SELECT COUNT(1) FROM JobPortal.Job WHERE Title LIKE N'E2E JP5%') + (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email IN ($emails)) AS n;").Rows[0].n
    $filesLeft = @($storedPaths | Where-Object { Test-Path $_ }).Count
    $orphans = (Get-NewApplicationFiles).Count
    Check 'E5-CL' 'Test rows and every stored file removed (no new file left under Applications)' ($rowsLeft -eq 0 -and $filesLeft -eq 0 -and $orphans -eq 0) "$rowsLeft rows, $filesLeft files, $orphans new application files left"
}

$results | Format-Table -AutoSize | Out-String -Width 260 | Write-Output
$results | Where-Object Status -ne 'Pass' | ForEach-Object { "$($_.Id) actual: $($_.Actual)" }
$failed = @($results | Where-Object Status -ne 'Pass').Count
"$($results.Count - $failed) / $($results.Count) passed against $BaseUrl"
exit $failed
