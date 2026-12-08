<#
End-to-end check of Job Portal phase JP1a (job posting and employer profile) against a running JobPortal API and the development database optionccom_parish.

What it proves (cases E1-01 to E1-30 of .claude/phases/JobPortal/phase-1a-job-post/TEST.md):
  anonymous and Job Seeker calls refused (poster filter); the job form options of a parish poster; validation (400); a hiring unit of another parish refused (422);
  save, read, list, edit, publish, schedule, close, reopen, duplicate and delete with their state rules (409); a job of another unit invisible (404); the cover
  photo and job-description file checked by their first bytes, served back and removed, the files on disk replaced and removed; the employer profile with rich text
  sanitised, a website that is not https refused, and the logo.
The accounts are created through JobPortal.usp_Account_Manage ActionId 1 exactly as the CFR launch does (JP-Q5), and the tokens are signed with the Development key
of the JobPortal settings, as in e2e-phase0.ps1.

Needs: the API running (dotnet run --project src/Services/JobPortal/CatholicConnect.JobPortal.API --launch-profile http) and, in this shell, the connection string
in $env:ConnectionStrings__ConnString (the same value the API uses; never written to a file). Test rows use e-mails at example.invalid and titles starting with
"E2E JP1a"; they and their files are removed at the end, also after a failure.
Usage: powershell -File e2e-phase1a.ps1 [-BaseUrl http://localhost:5090]   (through the gateway: -BaseUrl http://localhost:5080/job-portal)
#>
param([string]$BaseUrl = 'http://localhost:5090')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$settings = Get-Content (Join-Path $root 'Source\Backend\src\Services\JobPortal\CatholicConnect.JobPortal.API\appsettings.Development.json') -Raw | ConvertFrom-Json
$fileRoot = $settings.ApplicationFilePath.Doc_BasePath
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
# Sends one request; $content is a JSON string, a MultipartFormDataContent or nothing. Answers the status, the parsed JSON body (or null) and the content type.
function Invoke-Api([string]$method, [string]$path, [string]$token, $content) {
    $request = New-Object System.Net.Http.HttpRequestMessage((New-Object System.Net.Http.HttpMethod($method)), "$BaseUrl/api/v1/$path")
    if ($token) { $request.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
    if ($content -is [string]) { $request.Content = New-Object System.Net.Http.StringContent($content, [Text.Encoding]::UTF8, 'application/json') }
    elseif ($content) { $request.Content = $content }
    $response = $http.SendAsync($request).GetAwaiter().GetResult()
    $type = if ($response.Content.Headers.ContentType) { $response.Content.Headers.ContentType.MediaType } else { '' }
    $json = $null
    if ($type -eq 'application/json') { $text = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult(); if ($text) { $json = $text | ConvertFrom-Json } }
    return @{ Status = [int]$response.StatusCode; Body = $json; Type = $type }
}

# Builds a multipart form of the fields and one file.
function New-Form([hashtable]$fields, [byte[]]$bytes, [string]$name) {
    $form = New-Object System.Net.Http.MultipartFormDataContent
    foreach ($key in $fields.Keys) { $form.Add((New-Object System.Net.Http.StringContent([string]$fields[$key])), $key) }
    $form.Add((New-Object System.Net.Http.ByteArrayContent(, $bytes)), 'File', $name)
    return ,$form        # a multipart content is enumerable: the comma keeps PowerShell from unrolling it
}

# Copies a request body and applies the changes (an ordered dictionary cannot be added to another in Windows PowerShell 5.1).
function Copy-Body([System.Collections.IDictionary]$source, [hashtable]$changes) {
    $copy = [ordered]@{}
    foreach ($key in $changes.Keys) { if (-not $source.Contains($key)) { $copy[$key] = $changes[$key] } }
    # plain assignments: a $( ) subexpression would unroll a one-item list into a single value
    foreach ($key in $source.Keys) { if ($changes.ContainsKey($key)) { $copy[$key] = $changes[$key] } else { $copy[$key] = $source[$key] } }
    return $copy
}

$results = New-Object System.Collections.Generic.List[object]
function Check([string]$id, [string]$case, [bool]$pass, [string]$actual) {
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Status = $(if ($pass) { 'Pass' } else { 'Fail' }); Actual = $actual })
}

# A 1x1 PNG, a PDF header and a text file named like an image.
$png = [Convert]::FromBase64String('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==')
$pdf = [Text.Encoding]::ASCII.GetBytes("%PDF-1.4`n1 0 obj << >> endobj`ntrailer << >>`n%%EOF")
$text = [Text.Encoding]::ASCII.GetBytes('not an image at all')

$email = 'jp1a-e2e@example.invalid'; $seekerEmail = 'jp1a-e2e-seeker@example.invalid'
$cleanup = @"
DECLARE @Accounts TABLE (Id int); INSERT INTO @Accounts SELECT Id FROM JobPortal.Account WHERE Email IN (N'$email', N'$seekerEmail');
DECLARE @Jobs TABLE (Id int); INSERT INTO @Jobs SELECT Id FROM JobPortal.Job WHERE Title LIKE N'E2E JP1a%' OR CreatedBy IN (SELECT Id FROM @Accounts);
DELETE FROM JobPortal.JobSkill WHERE JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.JobLanguage WHERE JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.JobRequirement WHERE JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.JobAudienceHistory WHERE JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.JobAudience WHERE JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.Job WHERE Id IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.Employer WHERE CreatedBy IN (SELECT Id FROM @Accounts) OR UpdatedBy IN (SELECT Id FROM @Accounts);
DELETE FROM JobPortal.Account WHERE Id IN (SELECT Id FROM @Accounts);
DELETE FROM dbo.UserDetails WHERE Email IN (N'$email', N'$seekerEmail');
"@
$fileQuery = "SELECT CoverFileName AS F, 'Jobs\Covers' AS D FROM JobPortal.Job WHERE Title LIKE N'E2E JP1a%' AND CoverFileName IS NOT NULL UNION ALL SELECT DescriptionFileName, 'Jobs\Descriptions' FROM JobPortal.Job WHERE Title LIKE N'E2E JP1a%' AND DescriptionFileName IS NOT NULL UNION ALL SELECT e.LogoFileName, 'Employers' FROM JobPortal.Employer AS e JOIN JobPortal.Account AS a ON a.Id = e.UpdatedBy WHERE a.Email = N'$email' AND e.LogoFileName IS NOT NULL;"
try {
    Invoke-Sql $cleanup | Out-Null
    # a parish with no employer profile yet, and a second parish of another unit for the hiring refusal
    $parish = (Invoke-Sql 'SELECT TOP (1) p.Id, p.DioceseId FROM dbo.Parish AS p WHERE p.IsDeleted = 0 AND p.VicariateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM JobPortal.Employer AS e WHERE e.UnitKind = 2 AND e.UnitId = p.Id) ORDER BY p.Id').Rows[0]
    $otherParish = [int](Invoke-Sql "SELECT TOP (1) Id FROM dbo.Parish WHERE IsDeleted = 0 AND Id <> $($parish.Id) ORDER BY Id").Rows[0].Id
    Invoke-Sql "INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted) VALUES ($($parish.DioceseId), $($parish.Id), N'$email', 0x00, N'E2E', N'Poster', 1, 1, 0, 0), ($($parish.DioceseId), $($parish.Id), N'$seekerEmail', 0x00, N'E2E', N'Seeker', 7, 1, 0, 0);" | Out-Null
    $orgJson = '[{"SourceId":-910101,"FirstName":"E2E","LastName":"Poster","RoleId":2,"OrganizationId":-1,"OrganizationName":"E2E Organization","IsAdult":true}]'
    $mine = Invoke-Sql "EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'$email', @OrganizationUsers = N'$orgJson';"
    $seekerRows = Invoke-Sql "EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'$seekerEmail';"
    $parishAccount = [int]($mine.Rows | Where-Object { $_.PortalRole -eq 3 } | Select-Object -First 1).AccountId
    $orgAccount = [int]($mine.Rows | Where-Object { $_.PortalRole -eq 4 } | Select-Object -First 1).AccountId
    $seeker = $seekerRows.Rows[0]
    $poster = New-Token $parishAccount; $org = New-Token $orgAccount

    $r = Invoke-Api GET 'Job/GetMyJobs' $null $null
    Check 'E1-01' 'GetMyJobs without a token is refused' ($r.Status -eq 401) "$($r.Status)"
    $r = Invoke-Api GET 'Job/GetMyJobs' (New-Token ([int]$seeker.AccountId)) $null
    Check 'E1-02' 'GetMyJobs with the token of a non-poster account (role 1) is refused by the poster filter' ([int]$seeker.PortalRole -eq 1 -and $r.Status -eq 403) "role $($seeker.PortalRole) -> $($r.Status) $($r.Body.statusMessage)"
    $r = Invoke-Api GET 'Job/GetJobOptions' $poster $null
    $own = @($r.Body.resultData.hiringUnits) | Where-Object { $_.hiringKind -eq 2 -and $_.hiringId -eq $parish.Id }
    $options = $r.Body.resultData
    Check 'E1-03' 'GetJobOptions lists the own parish as a hiring unit and every lookup' ($r.Status -eq 200 -and $own -and @($options.categories).Count -gt 0 -and @($options.employmentTypes).Count -eq 6 -and @($options.workplaceTypes).Count -eq 3) "$($r.Status) units $(@($options.hiringUnits).Count) categories $(@($options.categories).Count)"

    $closing = (Get-Date).ToUniversalTime().AddDays(30).ToString('yyyy-MM-dd')
    $job = [ordered]@{ hiringKind = 2; hiringId = [int]$parish.Id; title = 'E2E JP1a Parish Secretary'; categoryId = [int]$options.categories[0].id; employmentTypeId = [int]$options.employmentTypes[0].id
        openings = 1; aboutRole = '<p>Keeps the parish office.</p><script>alert(1)</script>'; responsibilities = '<p></p>'; workplaceTypeId = [int]$options.workplaceTypes[0].id; location = 'E2E Town'
        salaryFrom = 1000; salaryTo = 2000; currencyCode = 'USD'; salaryPer = 2; showSalary = $true; closingDate = $closing; contactEmail = 'office@example.invalid'
        applyMethod = 1; resumeMode = 1; coverLetterMode = 2; skillIds = @([int]$options.skills[0].id, [int]$options.skills[1].id); languages = @('English'); requirements = @('A clean record') }
    $bad = Copy-Body $job @{ title = '' }
    $r = Invoke-Api POST 'Job/SaveJob' $poster ($bad | ConvertTo-Json -Compress)
    Check 'E1-04' 'SaveJob without a title answers 400 with the field message' ($r.Status -eq 400 -and $r.Body.errors[0].message -like 'Job title is required*') "$($r.Status) $($r.Body.errors[0].message)"
    $foreign = Copy-Body $job @{ hiringId = $otherParish }
    $r = Invoke-Api POST 'Job/SaveJob' $poster ($foreign | ConvertTo-Json -Compress)
    Check 'E1-05' 'SaveJob for a parish that is not the poster''s and not sponsored answers 422' ($r.Status -eq 422) "$($r.Status) $($r.Body.statusMessage)"
    $r = Invoke-Api POST 'Job/SaveJob' $poster ($job | ConvertTo-Json -Compress)
    $jobId = [int]$r.Body.resultData
    Check 'E1-06' 'SaveJob saves a Draft and answers 201 with the new id' ($r.Status -eq 201 -and $jobId -gt 0 -and $r.Body.statusMessage -eq 'Saved successfully.') "$($r.Status) id $jobId $($r.Body.statusMessage)"
    $r = Invoke-Api GET "Job/GetJob?id=$jobId" $poster $null
    $d = $r.Body.resultData
    Check 'E1-07' 'GetJob returns the job with the script removed, the empty part nulled and its lists (skills by id, JP1c)' ($r.Status -eq 200 -and $d.aboutRole -notmatch 'script' -and $null -eq $d.responsibilities -and @($d.skills).Count -eq 2 -and $d.skills[0].id -eq $options.skills[0].id -and $d.skills[0].isActive -eq $true -and @($d.requirements).Count -eq 1 -and $d.state -eq 1) "$($r.Status) state $($d.state) skills $(@($d.skills).Count) about '$($d.aboutRole)'"
    $r = Invoke-Api GET 'Job/GetMyJobs?pageNumber=1&pageSize=10&search=E2E%20JP1a&sortBy=Title' $poster $null
    Check 'E1-08' 'GetMyJobs finds the job by its title prefix, Draft, with the total count' ($r.Status -eq 200 -and $r.Body.resultData.totalCount -eq 1 -and $r.Body.resultData.items[0].id -eq $jobId) "$($r.Status) total $($r.Body.resultData.totalCount)"
    $r = Invoke-Api GET 'Job/GetMyJobs?pageNumber=1&pageSize=10&sortBy=Password' $poster $null
    Check 'E1-09' 'GetMyJobs with a sort column outside the list answers 400' ($r.Status -eq 400) "$($r.Status)"
    $r = Invoke-Api GET "Job/GetJob?id=$jobId" $org $null
    Check 'E1-10' 'GetJob of a job of another unit (the organization account of the same person) answers 404' ($r.Status -eq 404) "$($r.Status) $($r.Body.statusMessage)"
    $update = Copy-Body $job @{ id = $jobId; title = 'E2E JP1a Parish Secretary (Part Time)' }
    $r = Invoke-Api PUT 'Job/UpdateJob' $poster ($update | ConvertTo-Json -Compress)
    Check 'E1-11' 'UpdateJob changes the Draft' ($r.Status -eq 200 -and $r.Body.statusMessage -eq 'Updated successfully.') "$($r.Status) $($r.Body.statusMessage)"

    $r = Invoke-Api POST 'Job/SaveJobCover' $poster (New-Form @{ JobId = $jobId } $text 'cover.png')
    Check 'E1-12' 'SaveJobCover with a text file named .png answers 400' ($r.Status -eq 400) "$($r.Status)"
    $r = Invoke-Api POST 'Job/SaveJobCover' $poster (New-Form @{ JobId = $jobId } $png 'cover.png')
    $cover1 = (Invoke-Sql "SELECT CoverFileName FROM JobPortal.Job WHERE Id = $jobId").Rows[0].CoverFileName
    Check 'E1-13' 'SaveJobCover stores the PNG under a server-chosen name' ($r.Status -eq 200 -and $cover1 -match '^[0-9a-f]{32}\.png$' -and (Test-Path (Join-Path $fileRoot "Jobs\Covers\$cover1"))) "$($r.Status) $cover1"
    $r = Invoke-Api POST 'Job/SaveJobCover' $poster (New-Form @{ JobId = $jobId } $png 'cover2.png')
    $cover2 = (Invoke-Sql "SELECT CoverFileName FROM JobPortal.Job WHERE Id = $jobId").Rows[0].CoverFileName
    Check 'E1-14' 'A second cover replaces the first and the old file is removed from disk' ($r.Status -eq 200 -and $cover2 -ne $cover1 -and -not (Test-Path (Join-Path $fileRoot "Jobs\Covers\$cover1"))) "$($r.Status) old exists: $(Test-Path (Join-Path $fileRoot "Jobs\Covers\$cover1"))"
    $r = Invoke-Api GET "Job/GetJobCover?id=$jobId" $poster $null
    Check 'E1-15' 'GetJobCover serves the image as image/png' ($r.Status -eq 200 -and $r.Type -eq 'image/png') "$($r.Status) $($r.Type)"
    $r = Invoke-Api POST 'Job/SaveJobFile' $poster (New-Form @{ JobId = $jobId } $pdf 'Job Description.pdf')
    $r2 = Invoke-Api GET "Job/GetJobFile?id=$jobId" $poster $null
    Check 'E1-16' 'SaveJobFile stores the PDF and GetJobFile serves it as application/pdf' ($r.Status -eq 200 -and $r2.Status -eq 200 -and $r2.Type -eq 'application/pdf') "$($r.Status) / $($r2.Status) $($r2.Type)"

    $r = Invoke-Api POST 'Job/PublishJob' $poster "{`"id`":$jobId}"
    $state = (Invoke-Api GET "Job/GetJob?id=$jobId" $poster $null).Body.resultData.state
    Check 'E1-17' 'PublishJob publishes now: Open' ($r.Status -eq 200 -and $r.Body.statusMessage -eq 'Published successfully.' -and $state -eq 3) "$($r.Status) $($r.Body.statusMessage) state $state"
    $r = Invoke-Api DELETE "Job/DeleteJob?id=$jobId" $poster $null
    Check 'E1-18' 'DeleteJob of an Open job answers 409' ($r.Status -eq 409) "$($r.Status) $($r.Body.statusMessage)"
    $r = Invoke-Api POST 'Job/PublishJob' $poster "{`"id`":$jobId}"
    Check 'E1-19' 'PublishJob of an Open job answers 409' ($r.Status -eq 409) "$($r.Status) $($r.Body.statusMessage)"
    $r = Invoke-Api POST 'Job/DuplicateJob' $poster "{`"id`":$jobId}"
    $copyId = [int]$r.Body.resultData
    $copy = (Invoke-Sql "SELECT CoverFileName, DescriptionFileName, Status FROM JobPortal.Job WHERE Id = $copyId").Rows[0]
    Check 'E1-20' 'DuplicateJob makes a new Draft with copies of both files (new names)' ($r.Status -eq 201 -and $copyId -gt $jobId -and [int]$copy.Status -eq 1 -and $copy.CoverFileName -and $copy.CoverFileName -ne $cover2 -and $copy.DescriptionFileName -and (Test-Path (Join-Path $fileRoot "Jobs\Covers\$($copy.CoverFileName)"))) "$($r.Status) id $copyId cover $($copy.CoverFileName)"

    $r = Invoke-Api POST 'Job/CloseJob' $poster "{`"id`":$jobId}"
    Check 'E1-21' 'CloseJob closes the Open job' ($r.Status -eq 200 -and $r.Body.statusMessage -eq 'Closed successfully.') "$($r.Status) $($r.Body.statusMessage)"
    $r = Invoke-Api PUT 'Job/UpdateJob' $poster ($update | ConvertTo-Json -Compress)
    Check 'E1-22' 'UpdateJob of a Closed job answers 409' ($r.Status -eq 409) "$($r.Status) $($r.Body.statusMessage)"
    $r = Invoke-Api POST 'Job/ReopenJob' $poster "{`"id`":$jobId,`"closingDate`":`"$closing`"}"
    $state = (Invoke-Api GET "Job/GetJob?id=$jobId" $poster $null).Body.resultData.state
    Check 'E1-23' 'ReopenJob opens the Closed job again' ($r.Status -eq 200 -and $state -eq 3) "$($r.Status) $($r.Body.statusMessage) state $state"
    $later = (Get-Date).ToUniversalTime().AddDays(3).ToString('yyyy-MM-ddTHH:mm:ssZ')
    $r = Invoke-Api POST 'Job/PublishJob' $poster "{`"id`":$copyId,`"publishAt`":`"$later`"}"
    $state = (Invoke-Api GET "Job/GetJob?id=$copyId" $poster $null).Body.resultData.state
    Check 'E1-24' 'PublishJob with a later moment schedules the copy' ($r.Status -eq 200 -and $r.Body.statusMessage -eq 'Scheduled successfully.' -and $state -eq 2) "$($r.Status) $($r.Body.statusMessage) state $state"
    $copyCover = Join-Path $fileRoot "Jobs\Covers\$($copy.CoverFileName)"
    $r = Invoke-Api DELETE "Job/DeleteJobCover?id=$copyId" $poster $null
    $r2 = Invoke-Api DELETE "Job/DeleteJobCover?id=$copyId" $poster $null
    Check 'E1-25' 'DeleteJobCover removes the copy''s cover and its file; a second call answers 404' ($r.Status -eq 200 -and -not (Test-Path $copyCover) -and $r2.Status -eq 404) "$($r.Status) / $($r2.Status)"
    $r = Invoke-Api POST 'Job/DuplicateJob' $poster "{`"id`":$jobId}"
    $draftId = [int]$r.Body.resultData
    $draft = (Invoke-Sql "SELECT CoverFileName, DescriptionFileName FROM JobPortal.Job WHERE Id = $draftId").Rows[0]
    $r = Invoke-Api DELETE "Job/DeleteJob?id=$draftId" $poster $null
    $gone = -not (Test-Path (Join-Path $fileRoot "Jobs\Covers\$($draft.CoverFileName)")) -and -not (Test-Path (Join-Path $fileRoot "Jobs\Descriptions\$($draft.DescriptionFileName)"))
    Check 'E1-26' 'DeleteJob deletes a Draft and both of its files' ($r.Status -eq 200 -and $gone) "$($r.Status) files gone: $gone"

    $r = Invoke-Api GET 'Employer/GetEmployer' $poster $null
    Check 'E1-27' 'GetEmployer returns the parish as the unit before the first save' ($r.Status -eq 200 -and $r.Body.resultData.unitKind -eq 2 -and $r.Body.resultData.unitId -eq $parish.Id) "$($r.Status) unit $($r.Body.resultData.unitKind)/$($r.Body.resultData.unitId)"
    $r = Invoke-Api POST 'Employer/SaveEmployer' $poster '{"about":"<p>About</p>","website":"http://example.invalid"}'
    Check 'E1-28' 'SaveEmployer with a website that is not https answers 400' ($r.Status -eq 400) "$($r.Status)"
    $r = Invoke-Api POST 'Employer/SaveEmployer' $poster '{"about":"<p>About us</p><img src=x onerror=alert(1)>","website":"https://example.invalid"}'
    $about = (Invoke-Api GET 'Employer/GetEmployer' $poster $null).Body.resultData.about
    Check 'E1-29' 'SaveEmployer saves the profile with the event handler removed' ($r.Status -eq 200 -and $about -notmatch 'onerror') "$($r.Status) '$about'"
    $r = Invoke-Api POST 'Employer/SaveEmployerLogo' $poster (New-Form @{} $png 'logo.png')
    $r2 = Invoke-Api GET 'Employer/GetEmployerLogo' $poster $null
    $logo = (Invoke-Sql "SELECT e.LogoFileName FROM JobPortal.Employer AS e WHERE e.UnitKind = 2 AND e.UnitId = $($parish.Id)").Rows[0].LogoFileName
    $r3 = Invoke-Api DELETE 'Employer/DeleteEmployerLogo' $poster $null
    Check 'E1-30' 'SaveEmployerLogo, GetEmployerLogo and DeleteEmployerLogo; the file is removed' ($r.Status -eq 200 -and $r2.Status -eq 200 -and $r2.Type -eq 'image/png' -and $r3.Status -eq 200 -and -not (Test-Path (Join-Path $fileRoot "Employers\$logo"))) "$($r.Status) / $($r2.Status) $($r2.Type) / $($r3.Status)"
} finally {
    $files = Invoke-Sql $fileQuery
    foreach ($row in $files.Rows) { Remove-Item (Join-Path $fileRoot "$($row.D)\$($row.F)") -ErrorAction SilentlyContinue }
    Invoke-Sql $cleanup | Out-Null
    $left = (Invoke-Sql "SELECT (SELECT COUNT(1) FROM JobPortal.Account WHERE Email IN (N'$email', N'$seekerEmail')) + (SELECT COUNT(1) FROM JobPortal.Job WHERE Title LIKE N'E2E JP1a%') AS n;").Rows[0].n
    Check 'E1-CL' 'Test rows and files removed' ($left -eq 0) "$left left"
}

$results | Format-Table -AutoSize | Out-String -Width 220 | Write-Output
$failed = @($results | Where-Object Status -ne 'Pass').Count
"$($results.Count - $failed) / $($results.Count) passed against $BaseUrl"
exit $failed
