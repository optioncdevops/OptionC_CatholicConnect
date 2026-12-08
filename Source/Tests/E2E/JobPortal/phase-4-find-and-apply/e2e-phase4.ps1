<#
End-to-end check of Job Portal phase JP4 (find and apply) against a running JobPortal API and the development database optionccom_parish.

What it proves (cases E4-01 to E4-33 of .claude/phases/JobPortal/phase-4-find-and-apply/TEST.md):
  every JP4 controller refuses an anonymous call (401) and a poster (403); Find Jobs answers the cards of the visible jobs only, with the search, the filters
  (repeated id names), the sort and the page size cap of 50; a hidden job answers 404 "Job not found." on every job read (job page, cover, description file,
  save, apply form, apply, external link); the job page answers the job at the top level with the employer, Similar Jobs, how to apply and the seeker's marks,
  and records Recently Viewed; the employer page, its jobs and its logo; Save and Unsave are idempotent; the apply form (no screen-out flag); Apply with a library
  résumé and with an upload (not added to the library), the shape (400), size (413), type (415) and rule (422) refusals with no file left behind, the duplicate
  (409), the form locked for the poster after the first application, the résumé not stored when the job hides it; My Applications and the detail (404 for
  another seeker); Withdraw and 409 after; the external link (one person counted once) and "I applied" (409 before a click); the apply form of a job already
  applied to answers 409; an application of about 15 MB is accepted (through the gateway: its upload route raises the 10 MB body limit for Apply only) and a
  body over the cap is refused with 413 (Apply above 50 MB, UploadResume above its own limit).
The accounts are created through JobPortal.usp_Account_Manage ActionId 1 exactly as the CFR launch does, and the tokens are signed with the Development key of the
JobPortal settings, as in e2e-phase3.ps1. The jobs are created through the poster API of an organization poster (its own employer profile, no real unit touched).

Needs: the API running and, in this shell, the connection string in $env:ConnectionStrings__ConnString (never written to a file). Test rows use e-mails at
example.invalid and jobs titled "E2E JP4 ..."; they are removed at the end, also after a failure, with every file the test stored (covers, description files,
logo, résumés, application files).
Usage: powershell -File e2e-phase4.ps1 [-BaseUrl http://localhost:5090]   (through the gateway: -BaseUrl http://localhost:5080/job-portal)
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
        applyMethod = $applyMethod; applyUrl = $(if ($applyMethod -eq 2) { 'https://example.org/jp4-apply' } else { $null }); resumeMode = $resumeMode; coverLetterMode = $coverLetterMode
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

$posterEmail = 'jp4-e2e-poster@example.invalid'; $seekerEmail = 'jp4-e2e-seeker@example.invalid'; $otherEmail = 'jp4-e2e-other@example.invalid'
$emails = "N'$posterEmail', N'$seekerEmail', N'$otherEmail'"
$accountsSql = "DECLARE @Accounts TABLE (Id int); INSERT INTO @Accounts SELECT Id FROM JobPortal.Account WHERE Email IN ($emails);"
$jobsSql = "DECLARE @Jobs TABLE (Id int); INSERT INTO @Jobs SELECT Id FROM JobPortal.Job WHERE Title LIKE N'E2E JP4%' OR CreatedBy IN (SELECT Id FROM @Accounts);"
$cleanup = @"
$accountsSql
$jobsSql
DELETE FROM JobPortal.Notice WHERE AccountId IN (SELECT Id FROM @Accounts) OR JobId IN (SELECT Id FROM @Jobs);
DECLARE @Apps TABLE (Id int); INSERT INTO @Apps SELECT Id FROM JobPortal.Application WHERE JobId IN (SELECT Id FROM @Jobs) OR AccountId IN (SELECT Id FROM @Accounts);
DELETE FROM JobPortal.ApplicationAnswerOption WHERE ApplicationId IN (SELECT Id FROM @Apps);
DELETE FROM JobPortal.ApplicationAnswer WHERE ApplicationId IN (SELECT Id FROM @Apps);
DELETE FROM JobPortal.ApplicationFile WHERE ApplicationId IN (SELECT Id FROM @Apps);
DELETE FROM JobPortal.ApplicationHistory WHERE ApplicationId IN (SELECT Id FROM @Apps);
DELETE FROM JobPortal.Application WHERE Id IN (SELECT Id FROM @Apps);
DELETE FROM JobPortal.SavedJob WHERE JobId IN (SELECT Id FROM @Jobs) OR AccountId IN (SELECT Id FROM @Accounts);
DELETE FROM JobPortal.JobView WHERE JobId IN (SELECT Id FROM @Jobs) OR AccountId IN (SELECT Id FROM @Accounts);
DELETE FROM JobPortal.ExternalApply WHERE JobId IN (SELECT Id FROM @Jobs) OR AccountId IN (SELECT Id FROM @Accounts);
DELETE FROM JobPortal.JobAudienceHistory WHERE JobId IN (SELECT Id FROM @Jobs) OR ChangedBy IN (SELECT Id FROM @Accounts);
DELETE FROM JobPortal.JobAudience WHERE JobId IN (SELECT Id FROM @Jobs);
DELETE o FROM JobPortal.JobQuestionOption AS o JOIN JobPortal.JobQuestion AS q ON q.Id = o.QuestionId WHERE q.JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.JobQuestion WHERE JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.JobSkill WHERE JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.JobLanguage WHERE JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.JobRequirement WHERE JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.Job WHERE Id IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.Employer WHERE CreatedBy IN (SELECT Id FROM @Accounts) OR UpdatedBy IN (SELECT Id FROM @Accounts);
DELETE FROM JobPortal.Resume WHERE AccountId IN (SELECT Id FROM @Accounts);
DELETE FROM JobPortal.Account WHERE Id IN (SELECT Id FROM @Accounts);
DELETE FROM dbo.UserDetails WHERE Email IN ($emails);
"@
# every stored file of the test rows (folder under Doc_BasePath, stored name)
$fileQuery = @"
$accountsSql
$jobsSql
SELECT 'Jobs\Covers' AS D, CoverFileName AS F FROM JobPortal.Job WHERE Id IN (SELECT Id FROM @Jobs) AND CoverFileName IS NOT NULL
UNION ALL SELECT 'Jobs\Descriptions', DescriptionFileName FROM JobPortal.Job WHERE Id IN (SELECT Id FROM @Jobs) AND DescriptionFileName IS NOT NULL
UNION ALL SELECT 'Employers', LogoFileName FROM JobPortal.Employer WHERE (CreatedBy IN (SELECT Id FROM @Accounts) OR UpdatedBy IN (SELECT Id FROM @Accounts)) AND LogoFileName IS NOT NULL
UNION ALL SELECT 'Seekers\Resumes', FileName FROM JobPortal.Resume WHERE AccountId IN (SELECT Id FROM @Accounts)
UNION ALL SELECT 'Applications', f.FileName FROM JobPortal.ApplicationFile AS f JOIN JobPortal.Application AS a ON a.Id = f.ApplicationId WHERE a.JobId IN (SELECT Id FROM @Jobs) OR a.AccountId IN (SELECT Id FROM @Accounts);
"@
function Remove-TestFiles {
    $paths = @((Invoke-Sql $fileQuery).Rows | ForEach-Object { Join-Path (Join-Path $fileRoot $_.D) $_.F })
    foreach ($path in $paths) { Remove-Item $path -ErrorAction SilentlyContinue }
    return ,$paths
}

$pdf = [byte[]][Text.Encoding]::ASCII.GetBytes('%PDF-1.4 jp4 e2e test file')
$png = [Convert]::FromBase64String('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==')
$storedPaths = @()
$applicationFilesBefore = @()
try {
    Remove-TestFiles | Out-Null
    Invoke-Sql $cleanup | Out-Null
    if (Test-Path $applicationFolder) { $applicationFilesBefore = @(Get-ChildItem $applicationFolder -File | ForEach-Object { $_.Name }) }
    $parish = (Invoke-Sql 'SELECT TOP (1) p.Id, p.DioceseId FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0 WHERE p.IsDeleted = 0 AND p.VicariateId IS NOT NULL AND p.MainParishId IS NULL ORDER BY p.Id').Rows[0]
    $seekerDiocese = [int]$parish.DioceseId
    $otherDiocese = [int](Invoke-Sql "SELECT TOP (1) Id FROM dbo.Diocese WHERE IsDeleted = 0 AND Id <> $seekerDiocese ORDER BY Id;").Rows[0].Id
    Invoke-Sql "INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted) VALUES ($seekerDiocese, $($parish.Id), N'$posterEmail', 0x00, N'E2E', N'Poster', 1, 1, 0, 0), ($seekerDiocese, $($parish.Id), N'$seekerEmail', 0x00, N'E2E', N'Seeker', 7, 1, 0, 0), ($seekerDiocese, $($parish.Id), N'$otherEmail', 0x00, N'E2E', N'Other', 7, 1, 0, 0);" | Out-Null
    $orgJson = '[{"SourceId":-910401,"FirstName":"E2E","LastName":"Poster","RoleId":2,"OrganizationId":990401,"OrganizationName":"E2E JP4 Organization","IsAdult":true}]'
    $posterRows = Invoke-Sql "EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'$posterEmail', @OrganizationUsers = N'$orgJson';"
    $orgAccount = [int]($posterRows.Rows | Where-Object { $_.PortalRole -eq 4 } | Select-Object -First 1).AccountId
    $parishAccount = [int]($posterRows.Rows | Where-Object { $_.PortalRole -eq 3 } | Select-Object -First 1).AccountId
    $seekerAccount = [int](Invoke-Sql "EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'$seekerEmail';").Rows[0].AccountId
    $otherAccount = [int](Invoke-Sql "EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'$otherEmail';").Rows[0].AccountId
    Invoke-Sql "UPDATE JobPortal.Account SET IsAdult = 1 WHERE Id IN ($seekerAccount, $otherAccount);" | Out-Null
    $org = New-Token $orgAccount; $poster = New-Token $parishAccount; $seeker = New-Token $seekerAccount; $other = New-Token $otherAccount

    # the jobs of the organization poster: A (Job Portal, a form of five questions), B (the employer's website), C (résumé hidden, cover letter required), H (hidden)
    $options = (Invoke-Api GET 'Job/GetJobOptions' $org $null).Body.resultData
    $orgUnit = @($options.hiringUnits)[0]
    $closing = (Get-Date).ToUniversalTime().AddDays(30).ToString('yyyy-MM-dd')
    $questions = @(
        [ordered]@{ kind = 1; text = 'Why this parish?'; helpText = 'A few lines.'; isRequired = $true; options = @() },
        [ordered]@{ kind = 3; text = 'Can you play on Sundays?'; isRequired = $true; options = @([ordered]@{ text = 'Yes'; isScreenOut = $false }, [ordered]@{ text = 'No'; isScreenOut = $true }) },
        [ordered]@{ kind = 5; text = 'Which instruments?'; isRequired = $false; options = @([ordered]@{ text = 'Organ'; isScreenOut = $false }, [ordered]@{ text = 'Piano'; isScreenOut = $false }, [ordered]@{ text = 'Guitar'; isScreenOut = $false }) },
        [ordered]@{ kind = 8; text = 'Your licence'; isRequired = $true; options = @() },
        [ordered]@{ kind = 6; text = 'Years of experience'; isRequired = $false; options = @() }
    )
    $jobA = New-OpenJob 'E2E JP4 Organist' 1 1 2 $seekerDiocese $questions
    $jobB = New-OpenJob 'E2E JP4 Bookkeeper' 2 3 3 $seekerDiocese $null
    $jobC = New-OpenJob 'E2E JP4 Cantor' 1 3 1 $seekerDiocese $null
    $jobH = New-OpenJob 'E2E JP4 Hidden' 1 2 2 $otherDiocese $null
    $r1 = Send-Form 'Job/SaveJobCover' $org ([ordered]@{ JobId = $jobA }) @(@{ Field = 'File'; Name = 'cover.png'; Bytes = $png })
    $r2 = Send-Form 'Job/SaveJobFile' $org ([ordered]@{ JobId = $jobA }) @(@{ Field = 'File'; Name = 'Job Description.pdf'; Bytes = $pdf })
    $r5 = Send-Form 'Job/SaveJobCover' $org ([ordered]@{ JobId = $jobH }) @(@{ Field = 'File'; Name = 'cover.png'; Bytes = $png })
    $r6 = Send-Form 'Job/SaveJobFile' $org ([ordered]@{ JobId = $jobH }) @(@{ Field = 'File'; Name = 'Hidden.pdf'; Bytes = $pdf })
    $r3 = Invoke-Api POST 'Employer/SaveEmployer' $org '{"about":"<p>About the E2E organization</p>","website":"https://example.org"}'
    $r4 = Send-Form 'Employer/SaveEmployerLogo' $org ([ordered]@{}) @(@{ Field = 'File'; Name = 'logo.png'; Bytes = $png })
    if (@($r1, $r2, $r3, $r4, $r5, $r6 | Where-Object { $_.Status -ne 200 }).Count -gt 0) { throw "Setup files failed: $($r1.Status) / $($r2.Status) / $($r3.Status) / $($r4.Status) / $($r5.Status) / $($r6.Status)" }
    $search = [Uri]::EscapeDataString('E2E JP4')

    # E4-01 / 02 refusals
    $a1 = Invoke-Api GET "JobSearch/FindJobs?search=$search" $null $null; $a2 = Invoke-Api GET 'SavedJob/GetSavedJobs' $null $null; $a3 = Invoke-Api GET 'Application/GetMyApplications' $null $null
    Check 'E4-01' 'JobSearch, SavedJob and Application without a token: 401' ($a1.Status -eq 401 -and $a2.Status -eq 401 -and $a3.Status -eq 401) "$($a1.Status) / $($a2.Status) / $($a3.Status)"
    $p1 = Invoke-Api GET "JobSearch/GetJobDetail?id=$jobA" $poster $null; $p2 = Invoke-Api PUT "SavedJob/SaveJob?jobId=$jobA" $org $null; $p3 = Send-Form 'Application/Apply' $poster ([ordered]@{ jobId = $jobA }) $null
    Check 'E4-02' 'A poster token on JobSearch, SavedJob and Application: 403 "This page is for job seekers."' ($p1.Status -eq 403 -and $p2.Status -eq 403 -and $p3.Status -eq 403 -and $p1.Body.statusMessage -eq 'This page is for job seekers.') "$($p1.Status) / $($p2.Status) / $($p3.Status) $($p1.Body.statusMessage)"

    # E4-03 filters
    $r = Invoke-Api GET 'JobSearch/GetJobFilters' $seeker $null
    $f = $r.Body.resultData
    # the dioceses are the hiring dioceses of the visible jobs; the test jobs belong to an organization, which has none, so only the shape is checked
    $badDioceses = @($f.dioceses | Where-Object { $_ -and -not (Test-Names $_ 'id,name') }).Count
    Check 'E4-03' 'GetJobFilters: categories, employment types, workplace types and the hiring dioceses of the visible jobs, each { id, name }' ($r.Status -eq 200 -and (Test-Names $f 'categories,dioceses,employmentTypes,workplaceTypes') -and @($f.categories).Count -gt 0 -and @($f.employmentTypes).Count -gt 0 -and @($f.workplaceTypes).Count -gt 0 -and (Test-Names $f.categories[0] 'id,name') -and $badDioceses -eq 0) "$($r.Status) $(Get-Names $f) dioceses $(@($f.dioceses).Count) bad $badDioceses"

    # E4-04 Find Jobs: the visible jobs only, the card shape
    $r = Invoke-Api GET "JobSearch/FindJobs?search=$search&pageNumber=1&pageSize=50" $seeker $null
    $cards = @($r.Body.resultData.items); $ids = @($cards | ForEach-Object { [int]$_.id })
    $cardA = $cards | Where-Object { $_.id -eq $jobA } | Select-Object -First 1
    $cardNames = 'id,title,hiringName,hiringKind,categoryName,employmentTypeName,workplaceTypeName,location,salaryFrom,salaryTo,currencyCode,salaryPer,postedAt,closingDate,hasCover,isSaved,hasApplied'
    Check 'E4-04' 'FindJobs with a search: the three visible jobs, not the hidden one; the card is the 17 fields of the contract' ($r.Status -eq 200 -and [int]$r.Body.resultData.totalCount -eq 3 -and $ids -notcontains $jobH -and $ids -contains $jobA -and (Test-Names $cardA $cardNames) -and $cardA.hasCover -eq $true -and $cardA.isSaved -eq $false -and $cardA.hasApplied -eq $false -and $null -eq $cardA.salaryFrom) "$($r.Status) total $($r.Body.resultData.totalCount) ids $($ids -join ',') fields $(Get-Names $cardA)"

    # E4-05 sort, filters, page cap
    $r = Invoke-Api GET "JobSearch/FindJobs?search=$search&sortBy=3&pageNumber=1&pageSize=50" $seeker $null
    $titles = (@($r.Body.resultData.items | ForEach-Object { $_.title })) -join '|'
    $et = [int]$options.employmentTypes[0].id; $et2 = [int]$options.employmentTypes[1].id
    $f1 = Invoke-Api GET "JobSearch/FindJobs?search=$search&employmentTypeIds=$et2&employmentTypeIds=$et&workplaceTypeIds=$($options.workplaceTypes[0].id)&hiringKind=3&postedWithinDays=1&categoryId=$($options.categories[0].id)" $seeker $null
    $f2 = Invoke-Api GET "JobSearch/FindJobs?search=$search&employmentTypeIds=$et2" $seeker $null
    $f3 = Invoke-Api GET "JobSearch/FindJobs?search=$search&closingWithinDays=7" $seeker $null
    $b1 = Invoke-Api GET "JobSearch/FindJobs?search=$search&pageSize=51" $seeker $null
    $b2 = Invoke-Api GET "JobSearch/FindJobs?search=$search&sortBy=9" $seeker $null
    $pass = $titles -eq 'E2E JP4 Bookkeeper|E2E JP4 Cantor|E2E JP4 Organist' -and [int]$f1.Body.resultData.totalCount -eq 3 -and [int]$f2.Body.resultData.totalCount -eq 0 -and [int]$f3.Body.resultData.totalCount -eq 0 -and $b1.Status -eq 400 -and $b1.Body.errors[0].message -eq 'Page size must be between 1 and 50.' -and $b2.Status -eq 400
    Check 'E4-05' 'FindJobs sort 3 is title A to Z; repeated employmentTypeIds with the other filters match the three; another type or closing within 7 days match none; page size 51 and sort 9: 400' $pass "[$titles] $($f1.Status) $($f1.Body.resultData.totalCount) / $($f2.Body.resultData.totalCount) / $($f3.Body.resultData.totalCount) / $($b1.Status) $($b1.Body.errors[0].message) / $($b2.Status)"

    # E4-06 the job page
    $r = Invoke-Api GET "JobSearch/GetJobDetail?id=$jobA" $seeker $null
    $d = $r.Body.resultData
    $viewed = [int](Invoke-Sql "SELECT COUNT(1) AS n FROM JobPortal.JobView WHERE AccountId = $seekerAccount AND JobId = $jobA").Rows[0].n
    $detailNames = Get-Names $d
    $pass = $r.Status -eq 200 -and $d.id -eq $jobA -and $d.title -eq 'E2E JP4 Organist' -and $d.employer.name -and $d.employer.hasLogo -eq $true -and $d.employer.unitKind -eq 3 -and $d.apply.method -eq 1 -and $d.apply.resumeMode -eq 1 -and $d.apply.questionCount -eq 5 -and $d.mine.isSaved -eq $false -and $null -eq $d.mine.applicationId -and $d.applicantCount -eq 0 -and $d.descriptionFileTitle -eq 'Job Description.pdf' -and @($d.skills).Count -eq 1 -and $d.languages[0] -eq 'English' -and $d.requirements[0] -eq 'A clean record' -and @($d.similarJobs | Where-Object { $_.id -eq $jobA -or $_.id -eq $jobH }).Count -eq 0 -and @($d.similarJobs).Count -le 4 -and $detailNames -notmatch 'openToMovers|externalClickCount|places|audience' -and $viewed -eq 1
    Check 'E4-06' 'GetJobDetail: the job fields at the top level with employer, applicantCount, similarJobs (not itself, not hidden), apply and mine; no audience or click count; Recently Viewed recorded' $pass "$($r.Status) employer [$($d.employer.name)] apply $($d.apply.method)/$($d.apply.questionCount) similar $(@($d.similarJobs).Count) viewed $viewed fields $detailNames"

    # E4-07 the hidden job on every job read
    $h = @(
        (Invoke-Api GET "JobSearch/GetJobDetail?id=$jobH" $seeker $null),
        (Invoke-Api GET "JobSearch/GetJobCover?id=$jobH" $seeker $null),
        (Invoke-Api GET "JobSearch/GetJobDescriptionFile?id=$jobH" $seeker $null),
        (Invoke-Api PUT "SavedJob/SaveJob?jobId=$jobH" $seeker $null),
        (Invoke-Api GET "Application/GetApplyForm?jobId=$jobH" $seeker $null),
        (Send-Form 'Application/Apply' $seeker ([ordered]@{ jobId = $jobH; coverLetter = 'Hello' }) $null),
        (Invoke-Api POST "Application/OpenExternalLink?jobId=$jobH" $seeker $null))
    Check 'E4-07' 'A job out of the seeker''s audience: job page, cover, description file, save, apply form, apply and external link all 404 "Job not found."' (@($h | Where-Object { $_.Status -eq 404 -and $_.Body.statusMessage -eq 'Job not found.' }).Count -eq 7) "$(@($h | ForEach-Object { "$($_.Status) $($_.Body.statusMessage)" }) -join ' / ')"

    # E4-08 the files of a visible job
    $c = Get-File "JobSearch/GetJobCover?id=$jobA" $seeker
    $p = Get-File "JobSearch/GetJobDescriptionFile?id=$jobA" $seeker
    $n = Invoke-Api GET "JobSearch/GetJobCover?id=$jobB" $seeker $null
    Check 'E4-08' 'GetJobCover: image/png named cover.png; GetJobDescriptionFile: application/pdf under its title; a job without a cover: 404 "File not found."' ($c.Status -eq 200 -and $c.Type -eq 'image/png' -and $c.Disposition -match 'cover\.png' -and $p.Status -eq 200 -and $p.Type -eq 'application/pdf' -and $p.Disposition -match 'Job Description\.pdf' -and $n.Status -eq 404 -and $n.Body.statusMessage -eq 'File not found.') "$($c.Status) $($c.Type) [$($c.Disposition)] / $($p.Status) $($p.Type) [$($p.Disposition)] / $($n.Status) $($n.Body.statusMessage)"

    # E4-09 the employer page
    $unitKind = [int]$d.employer.unitKind; $unitId = [int]$d.employer.unitId
    $e = Invoke-Api GET "JobSearch/GetEmployer?unitKind=$unitKind&unitId=$unitId" $seeker $null
    $ej = Invoke-Api GET "JobSearch/GetEmployerJobs?unitKind=$unitKind&unitId=$unitId&pageNumber=1&pageSize=50" $seeker $null
    $l = Get-File "JobSearch/GetEmployerLogo?unitKind=$unitKind&unitId=$unitId" $seeker
    $u = Invoke-Api GET 'JobSearch/GetEmployer?unitKind=3&unitId=2147480000' $seeker $null
    $k = Invoke-Api GET "JobSearch/GetEmployer?unitKind=4&unitId=$unitId" $seeker $null
    Check 'E4-09' 'GetEmployer { unitKind, unitId, name, about, website, hasLogo }; its jobs (3, not the hidden one); its logo; a unit with no visible job: 404 "Employer not found."; unit kind 4: 400' ($e.Status -eq 200 -and (Test-Names $e.Body.resultData 'unitKind,unitId,name,about,website,hasLogo') -and $e.Body.resultData.website -eq 'https://example.org' -and [int]$ej.Body.resultData.totalCount -eq 3 -and $l.Status -eq 200 -and $l.Type -eq 'image/png' -and $u.Status -eq 404 -and $u.Body.statusMessage -eq 'Employer not found.' -and $k.Status -eq 400) "$($e.Status) [$($e.Body.resultData.name)] jobs $($ej.Body.resultData.totalCount) logo $($l.Status) $($l.Type) / $($u.Status) $($u.Body.statusMessage) / $($k.Status)"

    # E4-10 / 11 saved jobs and recently viewed
    $s1 = Invoke-Api PUT "SavedJob/SaveJob?jobId=$jobA" $seeker $null
    $s2 = Invoke-Api PUT "SavedJob/SaveJob?jobId=$jobA" $seeker $null
    $rows = [int](Invoke-Sql "SELECT COUNT(1) AS n FROM JobPortal.SavedJob WHERE AccountId = $seekerAccount").Rows[0].n
    $list = Invoke-Api GET 'SavedJob/GetSavedJobs?pageNumber=1&pageSize=20' $seeker $null
    $saved = @($list.Body.resultData.items)
    $un = Invoke-Api DELETE "SavedJob/UnsaveJob?jobId=$jobB" $seeker $null
    Check 'E4-10' 'SaveJob twice: 200 "Job saved successfully." and one row; GetSavedJobs: the card with savedAt and isSaved; UnsaveJob of a job not saved: 200 "Job removed from your saved jobs."' ($s1.Status -eq 200 -and $s1.Body.statusMessage -eq 'Job saved successfully.' -and $s2.Status -eq 200 -and $rows -eq 1 -and $saved.Count -eq 1 -and $saved[0].id -eq $jobA -and $saved[0].savedAt -and $saved[0].isSaved -eq $true -and $un.Status -eq 200 -and $un.Body.statusMessage -eq 'Job removed from your saved jobs.') "$($s1.Status) $($s1.Body.statusMessage) / rows $rows / list $($saved.Count) / $($un.Status) $($un.Body.statusMessage)"
    $rv = Invoke-Api GET 'SavedJob/GetRecentlyViewed?pageNumber=1&pageSize=20' $seeker $null
    $views = @($rv.Body.resultData.items)
    $big = Invoke-Api GET 'SavedJob/GetRecentlyViewed?pageNumber=1&pageSize=51' $seeker $null
    Check 'E4-11' 'GetRecentlyViewed: the viewed job with viewedAt (the hidden job was never recorded); page size 51: 400' ($rv.Status -eq 200 -and $views.Count -eq 1 -and $views[0].id -eq $jobA -and $views[0].viewedAt -and $big.Status -eq 400) "$($rv.Status) $($views.Count) [$(@($views | ForEach-Object { $_.id }) -join ',')] / $($big.Status)"

    # E4-12 the apply form
    $r = Invoke-Api GET "Application/GetApplyForm?jobId=$jobA" $seeker $null
    $form = $r.Body.resultData; $q = @($form.questions)
    $qText = $q | Where-Object { $_.kind -eq 1 }; $qYes = $q | Where-Object { $_.kind -eq 3 }; $qMulti = $q | Where-Object { $_.kind -eq 5 }; $qFile = $q | Where-Object { $_.kind -eq 8 }; $qNumber = $q | Where-Object { $_.kind -eq 6 }
    $rB = Invoke-Api GET "Application/GetApplyForm?jobId=$jobB" $seeker $null
    Check 'E4-12' 'GetApplyForm: jobId, jobTitle, hiringName, the modes, five questions with options { id, text } (no screen-out flag), resumes, completeness (no hasApplied: a job applied to answers 409, E4-31); a job applied to on the website: 404' ($r.Status -eq 200 -and (Test-Names $form 'jobId,jobTitle,hiringName,resumeMode,coverLetterMode,questions,resumes,completeness') -and $form.jobTitle -eq 'E2E JP4 Organist' -and $q.Count -eq 5 -and (Test-Names $qYes 'id,kind,text,helpText,isRequired,options') -and (Test-Names $qYes.options[0] 'id,text') -and (Test-Names $form.completeness 'percent,missing') -and $rB.Status -eq 404) "$($r.Status) $(Get-Names $form) q $($q.Count) option $(Get-Names $qYes.options[0]) completeness $(Get-Names $form.completeness) / $($rB.Status)"

    # the seeker's library résumé and the answers of job A
    $up = Send-Form 'Resume/UploadResume' $seeker ([ordered]@{ name = 'Music CV' }) @(@{ Field = 'file'; Name = 'cv.pdf'; Bytes = $pdf })
    $resumeId = [int]$up.Body.resultData.id
    if ($resumeId -le 0) { throw "The résumé could not be uploaded: $($up.Status) $($up.Body.statusMessage)" }
    $yes = [int]($qYes.options | Where-Object { $_.text -eq 'Yes' }).id
    $organ = [int]($qMulti.options | Where-Object { $_.text -eq 'Organ' }).id; $piano = [int]($qMulti.options | Where-Object { $_.text -eq 'Piano' }).id
    $goodAnswers = ConvertTo-Body @([ordered]@{ questionId = [int]$qText.id; value = 'I love the organ.'; optionIds = @() }, [ordered]@{ questionId = [int]$qYes.id; value = $null; optionIds = @($yes) }, [ordered]@{ questionId = [int]$qMulti.id; value = $null; optionIds = @($organ, $piano) }, [ordered]@{ questionId = [int]$qNumber.id; value = '12'; optionIds = @() })
    $licence = @{ Field = 'answerFiles'; Name = 'licence.pdf'; Bytes = $pdf }

    # E4-13 to 16 refusals, no file left behind
    $x1 = Send-Form 'Application/Apply' $seeker ([ordered]@{ jobId = $jobA; resumeId = $resumeId; answers = 'not json' }) $null
    $x2 = Send-Form 'Application/Apply' $seeker ([ordered]@{ jobId = $jobA; resumeId = $resumeId; answers = $goodAnswers }) @($licence)
    Check 'E4-13' 'Apply with answers that are not JSON, or a file answer without its question id: 400 with the answers message' ($x1.Status -eq 400 -and $x1.Body.errors[0].message -eq 'Some answers are missing or not valid. Check the form and try again.' -and $x2.Status -eq 400) "$($x1.Status) $($x1.Body.errors[0].message) / $($x2.Status)"
    $noFile = Send-Form 'Application/Apply' $seeker ([ordered]@{ jobId = $jobA; resumeId = $resumeId; answers = $goodAnswers }) $null
    $wrongOption = ConvertTo-Body @([ordered]@{ questionId = [int]$qText.id; value = 'x'; optionIds = @() }, [ordered]@{ questionId = [int]$qYes.id; value = $null; optionIds = @($organ) })
    $x3 = Send-Form 'Application/Apply' $seeker ([ordered]@{ jobId = $jobA; resumeId = $resumeId; answers = $wrongOption; answerFileQuestionIds = $qFile.id }) @($licence)
    $longText = ConvertTo-Body @([ordered]@{ questionId = [int]$qText.id; value = ('a' * 301); optionIds = @() }, [ordered]@{ questionId = [int]$qYes.id; value = $null; optionIds = @($yes) })
    $x4 = Send-Form 'Application/Apply' $seeker ([ordered]@{ jobId = $jobA; resumeId = $resumeId; answers = $longText; answerFileQuestionIds = $qFile.id }) @($licence)
    Check 'E4-14' 'Apply: the required File question unanswered, an option of another question, a short text of 301 characters: 422 "Some answers are missing or not valid. ..."' ($noFile.Status -eq 422 -and $noFile.Body.statusMessage -eq 'Some answers are missing or not valid. Check the form and try again.' -and $x3.Status -eq 422 -and $x4.Status -eq 422) "$($noFile.Status) $($noFile.Body.statusMessage) / $($x3.Status) / $($x4.Status)"
    $x5 = Send-Form 'Application/Apply' $seeker ([ordered]@{ jobId = $jobA; answers = $goodAnswers; answerFileQuestionIds = $qFile.id }) @($licence)
    Check 'E4-15' 'Apply without a résumé to a job that requires one: 422 "This job needs a résumé. Choose one or upload one."' ($x5.Status -eq 422 -and $x5.Body.statusMessage -eq 'This job needs a résumé. Choose one or upload one.') "$($x5.Status) $($x5.Body.statusMessage)"
    $x6 = Send-Form 'Application/Apply' $seeker ([ordered]@{ jobId = $jobA; resumeId = $resumeId; answers = $goodAnswers; answerFileQuestionIds = $qFile.id }) @(@{ Field = 'answerFiles'; Name = 'big.pdf'; Bytes = (New-Bytes $pdf (5 * 1024 * 1024 + 1)) })
    $x7 = Send-Form 'Application/Apply' $seeker ([ordered]@{ jobId = $jobA; resumeId = $resumeId; answers = $goodAnswers; answerFileQuestionIds = $qFile.id }) @(@{ Field = 'answerFiles'; Name = 'licence.docx'; Bytes = $pdf })
    $x8 = Send-Form 'Application/Apply' $seeker ([ordered]@{ jobId = $jobA; resumeId = 2147480000; answers = $goodAnswers; answerFileQuestionIds = $qFile.id }) @($licence)
    $newFiles = Get-NewApplicationFiles
    $apps = [int](Invoke-Sql "SELECT COUNT(1) AS n FROM JobPortal.Application WHERE AccountId = $seekerAccount").Rows[0].n
    $locked = (Invoke-Sql "SELECT FormLockedAt FROM JobPortal.Job WHERE Id = $jobA").Rows[0].FormLockedAt
    Check 'E4-16' 'A file answer over 5 MB: 413; a PDF named .docx: 415; a résumé id of no library: 404 "Résumé not found."; after every refusal no application, no stored file and the form still unlocked' ($x6.Status -eq 413 -and $x6.Body.statusMessage -eq 'Each file can be at most 5 MB.' -and $x7.Status -eq 415 -and $x7.Body.statusMessage -eq 'Each file must be a PDF, DOC or DOCX file.' -and $x8.Status -eq 404 -and $x8.Body.statusMessage -eq 'Résumé not found.' -and $newFiles.Count -eq 0 -and $apps -eq 0 -and $locked -is [DBNull]) "$($x6.Status) $($x6.Body.statusMessage) / $($x7.Status) / $($x8.Status) $($x8.Body.statusMessage) / new files $($newFiles.Count) apps $apps locked [$locked]"

    # E4-17 apply with the library résumé
    $ok = Send-Form 'Application/Apply' $seeker ([ordered]@{ jobId = $jobA; resumeId = $resumeId; coverLetter = 'Dear team'; answers = $goodAnswers; answerFileQuestionIds = $qFile.id }) @($licence)
    $applicationId = [int]$ok.Body.resultData.id
    $files = Invoke-Sql "SELECT Kind, QuestionId, FileName, DisplayName, FileType FROM JobPortal.ApplicationFile WHERE ApplicationId = $applicationId ORDER BY Kind"
    $copy = $files.Rows | Where-Object { $_.Kind -eq 1 } | Select-Object -First 1; $answerFile = $files.Rows | Where-Object { $_.Kind -eq 2 } | Select-Object -First 1
    $resumeStored = [string](Invoke-Sql "SELECT FileName FROM JobPortal.Resume WHERE Id = $resumeId").Rows[0].FileName
    $pass = $ok.Status -eq 201 -and $ok.Body.statusMessage -eq 'Your application has been sent.' -and $applicationId -gt 0 -and $files.Rows.Count -eq 2 -and $copy.DisplayName -eq 'Music CV.pdf' -and $copy.FileName -ne $resumeStored -and [int]$answerFile.QuestionId -eq [int]$qFile.id -and $answerFile.DisplayName -eq 'licence.pdf' -and (Test-Path (Join-Path $applicationFolder $copy.FileName)) -and (Test-Path (Join-Path $applicationFolder $answerFile.FileName)) -and (Get-NewApplicationFiles).Count -eq 2
    Check 'E4-17' 'Apply with a library résumé, the answers and a file answer: 201 "Your application has been sent." { id }; the résumé copied under a new name and the file answer stored under Applications' $pass "$($ok.Status) $($ok.Body.statusMessage) id $applicationId files $($files.Rows.Count) [$($copy.DisplayName) / $($answerFile.DisplayName)] new $((Get-NewApplicationFiles).Count)"

    # E4-18 / 19 duplicate, form locked
    $dup = Send-Form 'Application/Apply' $seeker ([ordered]@{ jobId = $jobA; resumeId = $resumeId; answers = $goodAnswers; answerFileQuestionIds = $qFile.id }) @($licence)
    Check 'E4-18' 'A second Apply to the same job: 409 "You have already applied to this job." from the pre-check, before any file is stored' ($dup.Status -eq 409 -and $dup.Body.statusMessage -eq 'You have already applied to this job.' -and (Get-NewApplicationFiles).Count -eq 2) "$($dup.Status) $($dup.Body.statusMessage) new $((Get-NewApplicationFiles).Count)"
    $jf = Invoke-Api GET "Job/GetJobForm?id=$jobA" $org $null
    $af = Invoke-Api GET "Application/GetApplyForm?jobId=$jobA" $seeker $null
    Check 'E4-31' 'GetApplyForm of a job already applied to: 409 "You have already applied to this job." without the form' ($af.Status -eq 409 -and $af.Body.statusMessage -eq 'You have already applied to this job.' -and $null -eq $af.Body.resultData) "$($af.Status) $($af.Body.statusMessage) data [$($af.Body.resultData)]"
    Check 'E4-19' 'After the first application the poster''s form is locked (GetJobForm isLocked true)' ($jf.Status -eq 200 -and $jf.Body.resultData.isLocked -eq $true) "$($jf.Status) locked $($jf.Body.resultData.isLocked)"

    # E4-20 another seeker with an uploaded résumé (not added to the library)
    $up2 = Send-Form 'Application/Apply' $other ([ordered]@{ jobId = $jobA; answers = $goodAnswers; answerFileQuestionIds = $qFile.id }) @(@{ Field = 'resumeFile'; Name = 'Other CV.pdf'; Bytes = $pdf }, $licence)
    $otherResumes = @((Invoke-Api GET 'Resume/GetResumes' $other $null).Body.resultData | Where-Object { $_ })
    Check 'E4-20' 'Another seeker applies with an uploaded résumé: 201; the upload is not added to the library' ($up2.Status -eq 201 -and $otherResumes.Count -eq 0 -and (Get-NewApplicationFiles).Count -eq 4) "$($up2.Status) $($up2.Body.statusMessage) library $($otherResumes.Count) new $((Get-NewApplicationFiles).Count)"

    # E4-21 the job that hides the résumé and requires a cover letter
    $c1 = Send-Form 'Application/Apply' $seeker ([ordered]@{ jobId = $jobC; resumeId = $resumeId }) $null
    $c2 = Send-Form 'Application/Apply' $seeker ([ordered]@{ jobId = $jobC; resumeId = $resumeId; coverLetter = 'Dear choir' }) $null
    $cFiles = [int](Invoke-Sql "SELECT COUNT(1) AS n FROM JobPortal.ApplicationFile AS f JOIN JobPortal.Application AS a ON a.Id = f.ApplicationId WHERE a.JobId = $jobC").Rows[0].n
    $folderNew = (Get-NewApplicationFiles).Count
    Check 'E4-21' 'A job that hides the résumé and requires a cover letter: without one 422 "This job needs a cover letter."; with one 201, the résumé not recorded and its copy removed' ($c1.Status -eq 422 -and $c1.Body.statusMessage -eq 'This job needs a cover letter.' -and $c2.Status -eq 201 -and $cFiles -eq 0 -and $folderNew -eq 4) "$($c1.Status) $($c1.Body.statusMessage) / $($c2.Status) files $cFiles new in folder $folderNew"

    # E4-22 My Applications
    $m = Invoke-Api GET 'Application/GetMyApplications?pageNumber=1&pageSize=20' $seeker $null
    $mrows = @($m.Body.resultData.items); $mA = $mrows | Where-Object { $_.jobId -eq $jobA } | Select-Object -First 1
    $ms = Invoke-Api GET 'Application/GetMyApplications?status=2&pageNumber=1&pageSize=20' $seeker $null
    $mb = Invoke-Api GET 'Application/GetMyApplications?status=9' $seeker $null
    Check 'E4-22' 'GetMyApplications: both applications newest first { kind, applicationId, jobId, jobTitle, hiringName, status, appliedAt, viewedByEmployer, and since JP5 unreadMessages, hasProposedInterview }; status 2: none; status 9: 400' ($m.Status -eq 200 -and $mrows.Count -eq 2 -and $mrows[0].jobId -eq $jobC -and (Test-Names $mA 'kind,applicationId,jobId,jobTitle,hiringName,status,appliedAt,viewedByEmployer,unreadMessages,hasProposedInterview') -and $mA.kind -eq 1 -and $mA.status -eq 1 -and $mA.applicationId -eq $applicationId -and $mA.viewedByEmployer -eq $false -and [int]$ms.Body.resultData.totalCount -eq 0 -and $mb.Status -eq 400) "$($m.Status) rows $($mrows.Count) fields $(Get-Names $mA) / status2 $($ms.Body.resultData.totalCount) / $($mb.Status)"

    # E4-23 the application detail
    $g = Invoke-Api GET "Application/GetMyApplication?id=$applicationId" $seeker $null
    $ga = $g.Body.resultData
    $multiAnswer = $ga.answers | Where-Object { $_.kind -eq 5 } | Select-Object -First 1; $fileAnswer = $ga.answers | Where-Object { $_.kind -eq 8 } | Select-Object -First 1
    $go = Invoke-Api GET "Application/GetMyApplication?id=$applicationId" $other $null
    $pass = $g.Status -eq 200 -and (Test-Names $ga 'id,jobId,jobTitle,hiringName,status,viewedByEmployer,appliedAt,history,coverLetter,resumeName,answers,canWithdraw,unreadMessages,canMessage,interviews') -and $ga.coverLetter -eq 'Dear team' -and $ga.resumeName -eq 'Music CV.pdf' -and @($ga.history).Count -eq 1 -and $ga.history[0].status -eq 1 -and (Test-Names $multiAnswer 'questionText,kind,value,options,fileName') -and (@($multiAnswer.options) -join ',') -eq 'Organ,Piano' -and $fileAnswer.fileName -eq 'licence.pdf' -and $ga.canWithdraw -eq $true -and $go.Status -eq 404 -and $go.Body.statusMessage -eq 'Application not found.'
    Check 'E4-23' 'GetMyApplication: the contract fields (no not-qualified mark), the history, the cover letter, the résumé name, the answers with option texts and the file name; another seeker: 404 "Application not found."' $pass "$($g.Status) $(Get-Names $ga) options [$(@($multiAnswer.options) -join ',')] file [$($fileAnswer.fileName)] / $($go.Status) $($go.Body.statusMessage)"

    # E4-24 the job page and the card after applying
    $d = (Invoke-Api GET "JobSearch/GetJobDetail?id=$jobA" $seeker $null).Body.resultData
    $card = @((Invoke-Api GET "JobSearch/FindJobs?search=$search" $seeker $null).Body.resultData.items | Where-Object { $_.id -eq $jobA })[0]
    Check 'E4-24' 'After applying: the job page answers mine.applicationId, status 1 and applicantCount 2; the card hasApplied true' ($d.mine.applicationId -eq $applicationId -and $d.mine.applicationStatus -eq 1 -and $d.applicantCount -eq 2 -and $card.hasApplied -eq $true) "mine $($d.mine.applicationId)/$($d.mine.applicationStatus) applicants $($d.applicantCount) card $($card.hasApplied)"

    # E4-25 withdraw
    $w1 = Invoke-Api PUT "Application/WithdrawApplication?id=$applicationId" $seeker $null
    $w2 = Invoke-Api PUT "Application/WithdrawApplication?id=$applicationId" $seeker $null
    $wo = Invoke-Api PUT "Application/WithdrawApplication?id=$applicationId" $other $null
    $again = Send-Form 'Application/Apply' $seeker ([ordered]@{ jobId = $jobA; resumeId = $resumeId; answers = $goodAnswers; answerFileQuestionIds = $qFile.id }) @($licence)
    $hist = @((Invoke-Api GET "Application/GetMyApplication?id=$applicationId" $seeker $null).Body.resultData.history | ForEach-Object { $_.status }) -join ','
    Check 'E4-25' 'WithdrawApplication: 200 "Your application has been withdrawn." (history 1,5); again: 409 "This application can no longer be withdrawn."; another seeker: 404; Apply after the withdrawal: 409' ($w1.Status -eq 200 -and $w1.Body.statusMessage -eq 'Your application has been withdrawn.' -and $hist -eq '1,5' -and $w2.Status -eq 409 -and $w2.Body.statusMessage -eq 'This application can no longer be withdrawn.' -and $wo.Status -eq 404 -and $again.Status -eq 409) "$($w1.Status) $($w1.Body.statusMessage) history [$hist] / $($w2.Status) / $($wo.Status) / $($again.Status)"

    # E4-26 to 28 the employer's website
    $mk0 = Invoke-Api PUT 'Application/MarkExternalApplied' $seeker "{`"jobId`":$jobB,`"applied`":true}"
    $o1 = Invoke-Api POST "Application/OpenExternalLink?jobId=$jobB" $seeker $null
    $o2 = Invoke-Api POST "Application/OpenExternalLink?jobId=$jobB" $seeker $null
    $o3 = Invoke-Api POST "Application/OpenExternalLink?jobId=$jobA" $seeker $null
    $clicks = Invoke-Sql "SELECT j.ExternalClickCount AS People, x.ClickCount AS Clicks FROM JobPortal.Job AS j JOIN JobPortal.ExternalApply AS x ON x.JobId = j.Id AND x.AccountId = $seekerAccount WHERE j.Id = $jobB"
    $pass = $mk0.Status -eq 409 -and $mk0.Body.statusMessage -eq 'Open the employer''s website before you mark this job as applied.' -and $o1.Status -eq 200 -and $o1.Body.resultData.url -eq 'https://example.org/jp4-apply' -and (Test-Names $o1.Body.resultData 'url') -and $o2.Status -eq 200 -and $clicks.Rows.Count -eq 1 -and [int]$clicks.Rows[0].People -eq 1 -and [int]$clicks.Rows[0].Clicks -eq 2 -and $o3.Status -eq 404
    Check 'E4-26' '"I applied" before a click: 409; OpenExternalLink: 200 { url } twice, the click count 2 but the people count 1; a job applied to in Job Portal: 404' $pass "$($mk0.Status) $($mk0.Body.statusMessage) / $($o1.Status) [$($o1.Body.resultData.url)] / people $($clicks.Rows[0].People) clicks $($clicks.Rows[0].Clicks) / $($o3.Status)"
    $mk1 = Invoke-Api PUT 'Application/MarkExternalApplied' $seeker "{`"jobId`":$jobB,`"applied`":true}"
    $ext = @((Invoke-Api GET 'Application/GetMyApplications?pageNumber=1&pageSize=20' $seeker $null).Body.resultData.items | Where-Object { $_.kind -eq 2 })
    $dB = (Invoke-Api GET "JobSearch/GetJobDetail?id=$jobB" $seeker $null).Body.resultData
    Check 'E4-27' 'MarkExternalApplied true: 200 "Marked as applied."; My Applications shows the external job (kind 2, no application id); the job page mine.externalClicked and externalApplied' ($mk1.Status -eq 200 -and $mk1.Body.statusMessage -eq 'Marked as applied.' -and $ext.Count -eq 1 -and $ext[0].jobId -eq $jobB -and $null -eq $ext[0].applicationId -and $dB.apply.method -eq 2 -and $dB.mine.externalClicked -eq $true -and $dB.mine.externalApplied -eq $true) "$($mk1.Status) $($mk1.Body.statusMessage) external rows $($ext.Count) clicked $($dB.mine.externalClicked) applied $($dB.mine.externalApplied)"
    $mk2 = Invoke-Api PUT 'Application/MarkExternalApplied' $seeker "{`"jobId`":$jobB,`"applied`":false}"
    $ext = @((Invoke-Api GET 'Application/GetMyApplications?pageNumber=1&pageSize=20' $seeker $null).Body.resultData.items | Where-Object { $_.kind -eq 2 })
    $mk3 = Invoke-Api PUT 'Application/MarkExternalApplied' $seeker '{"jobId":0,"applied":true}'
    Check 'E4-28' 'MarkExternalApplied false: 200 "Applied mark removed." and the external row is gone; job id 0: 400' ($mk2.Status -eq 200 -and $mk2.Body.statusMessage -eq 'Applied mark removed.' -and $ext.Count -eq 0 -and $mk3.Status -eq 400) "$($mk2.Status) $($mk2.Body.statusMessage) rows $($ext.Count) / $($mk3.Status)"

    # E4-29 a saved job that leaves the audience is not listed and its page answers 404; it comes back with the audience
    Invoke-Sql "UPDATE JobPortal.JobAudience SET PlaceId = $otherDiocese WHERE JobId = $jobA;" | Out-Null
    $hidden = [int](Invoke-Api GET 'SavedJob/GetSavedJobs' $seeker $null).Body.resultData.totalCount
    $detailHidden = Invoke-Api GET "JobSearch/GetJobDetail?id=$jobA" $seeker $null
    $mineStill = Invoke-Api GET "Application/GetMyApplication?id=$applicationId" $seeker $null
    Invoke-Sql "UPDATE JobPortal.JobAudience SET PlaceId = $seekerDiocese WHERE JobId = $jobA;" | Out-Null
    $back = [int](Invoke-Api GET 'SavedJob/GetSavedJobs' $seeker $null).Body.resultData.totalCount
    Check 'E4-29' 'A saved job that leaves the audience: not listed and its page 404, the seeker''s own application still readable; back in the audience: listed again' ($hidden -eq 0 -and $detailHidden.Status -eq 404 -and $mineStill.Status -eq 200 -and $back -eq 1) "hidden $hidden page $($detailHidden.Status) application $($mineStill.Status) back $back"

    # E4-30 the poster's form after applications: a changed question is refused
    $lockedForm = (Invoke-Api GET "Job/GetJobForm?id=$jobA" $org $null).Body.resultData
    $changed = New-Object System.Collections.ArrayList
    foreach ($lq in @($lockedForm.questions)) {
        $lo = New-Object System.Collections.ArrayList
        foreach ($o in @($lq.options)) { if ($o) { [void]$lo.Add([ordered]@{ id = $o.id; text = $o.text; isScreenOut = $o.isScreenOut }) } }
        [void]$changed.Add([ordered]@{ id = $lq.id; kind = $lq.kind; text = $lq.text; helpText = $lq.helpText; isRequired = $lq.isRequired; options = $lo })
    }
    $changed[0].text = 'Why this parish, really?'
    $r = Invoke-Api PUT 'Job/SaveJobForm' $org (ConvertTo-Body ([ordered]@{ jobId = $jobA; questions = $changed }))
    Check 'E4-30' 'The poster changes a question of the form locked by the applications: 409 "This form is locked because people have applied. ..."' ($r.Status -eq 409 -and $r.Body.statusMessage -like 'This form is locked because people have applied.*') "$($r.Status) $($r.Body.statusMessage)"

    # E4-32 / 33 the request size: an Apply of about 15 MB passes (through the gateway its upload route lifts the 10 MB default); bodies over the caps: 413
    $largeQuestions = @(
        [ordered]@{ kind = 8; text = 'Your licence'; isRequired = $true; options = @() },
        [ordered]@{ kind = 8; text = 'Your reference letter'; isRequired = $false; options = @() }
    )
    $jobL = New-OpenJob 'E2E JP4 Large Upload' 1 2 2 $seekerDiocese $largeQuestions
    $lq = @((Invoke-Api GET "Application/GetApplyForm?jobId=$jobL" $seeker $null).Body.resultData.questions)
    $fiveMb = 5 * 1024 * 1024
    $largeFiles = @(@{ Field = 'resumeFile'; Name = 'big-cv.pdf'; Bytes = (New-Bytes $pdf $fiveMb) }, @{ Field = 'answerFiles'; Name = 'big-licence.pdf'; Bytes = (New-Bytes $pdf $fiveMb) }, @{ Field = 'answerFiles'; Name = 'big-letter.pdf'; Bytes = (New-Bytes $pdf $fiveMb) })
    $large = Send-Form 'Application/Apply' $seeker ([ordered]@{ jobId = $jobL; answerFileQuestionIds = @([int]$lq[0].id, [int]$lq[1].id) }) $largeFiles
    $largeRows = Invoke-Sql "SELECT COUNT(1) AS n, SUM(CAST(SizeBytes AS bigint)) AS bytes FROM JobPortal.ApplicationFile WHERE ApplicationId = $([int]$large.Body.resultData.id)"
    Check 'E4-32' 'Apply with a 5 MB résumé upload and two 5 MB file answers (about 15 MB, above the gateway default of 10 MB): 201 and three files of 5 MB recorded' ($large.Status -eq 201 -and [int]$largeRows.Rows[0].n -eq 3 -and [long]$largeRows.Rows[0].bytes -eq (3 * $fiveMb)) "$($large.Status) $($large.Body.statusMessage) files $($largeRows.Rows[0].n) bytes $($largeRows.Rows[0].bytes)"
    $tooBig = @(1..11 | ForEach-Object { @{ Field = 'answerFiles'; Name = "part$_.pdf"; Bytes = (New-Bytes $pdf $fiveMb) } })
    try { $over = Send-Form 'Application/Apply' $other ([ordered]@{ jobId = $jobL; answerFileQuestionIds = @(1..11) }) $tooBig } catch { $over = @{ Status = -1; Body = $null; Error = $_.Exception.GetBaseException().Message } }
    try { $overResume = Send-Form 'Resume/UploadResume' $other ([ordered]@{ name = 'Too big' }) @(@{ Field = 'file'; Name = 'huge.pdf'; Bytes = (New-Bytes $pdf (12 * 1024 * 1024)) }) } catch { $overResume = @{ Status = -1; Body = $null; Error = $_.Exception.GetBaseException().Message } }
    $otherApps = [int](Invoke-Sql "SELECT COUNT(1) AS n FROM JobPortal.Application WHERE JobId = $jobL AND AccountId = $otherAccount").Rows[0].n
    # Refused means: 413, or 400 "Failed to read the request form. Request body too large." (the API's model binding, directly), or -1 when the server closes
    # the connection before the body is sent (the gateway; this Windows PowerShell HttpClient cannot read an answer sent before the upload ends).
    $refused = @(400, 413, -1)
    Check 'E4-33' 'A body over the caps is refused (400 / 413, or the connection closed before the body was sent) and stores nothing: Apply of about 55 MB (over 50 MB); UploadResume of 12 MB (over its own 6 MB and the gateway default of 10 MB)' ($refused -contains $over.Status -and $refused -contains $overResume.Status -and $otherApps -eq 0 -and $over.Status -ne 201 -and $overResume.Status -ne 200) "$($over.Status) $($over.Error) $($over.Body.statusMessage) $(ConvertTo-Body $over.Body.errors) / $($overResume.Status) $($overResume.Error) $($overResume.Body.statusMessage) $(ConvertTo-Body $overResume.Body.errors) / applications $otherApps"

    # the library résumé is removed through the API (with its stored file)
    Invoke-Api DELETE "Resume/DeleteResume?id=$resumeId" $seeker $null | Out-Null
} finally {
    $storedPaths = Remove-TestFiles
    Invoke-Sql $cleanup | Out-Null
    $rowsLeft = (Invoke-Sql "SELECT (SELECT COUNT(1) FROM JobPortal.Account WHERE Email IN ($emails)) + (SELECT COUNT(1) FROM JobPortal.Job WHERE Title LIKE N'E2E JP4%') + (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email IN ($emails)) AS n;").Rows[0].n
    $filesLeft = @($storedPaths | Where-Object { Test-Path $_ }).Count
    $orphans = (Get-NewApplicationFiles).Count
    Check 'E4-CL' 'Test rows and every stored file removed (no new file left under Applications)' ($rowsLeft -eq 0 -and $filesLeft -eq 0 -and $orphans -eq 0) "$rowsLeft rows, $filesLeft files, $orphans new application files left"
}

$results | Format-Table -AutoSize | Out-String -Width 260 | Write-Output
$results | Where-Object Status -ne 'Pass' | ForEach-Object { "$($_.Id) actual: $($_.Actual)" }
$failed = @($results | Where-Object Status -ne 'Pass').Count
"$($results.Count - $failed) / $($results.Count) passed against $BaseUrl"
exit $failed
