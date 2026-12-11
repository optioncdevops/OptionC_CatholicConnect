<#
End-to-end check of Job Portal phase JP1b (application forms, poster side) against a running JobPortal API and the development database optionccom_parish.

What it proves (cases E1b-01 to E1b-29 of .claude/phases/JobPortal/phase-1b-application-forms/TEST.md):
  anonymous and Job Seeker calls refused (poster filter); the empty form of a new Draft; validation (400); save and read back a form (the Yes / No texts set by
  the server, ids given); an id that is not the job's refused (422); a job of another unit invisible (404); the lock rules once FormLockedAt is set (409 for a
  changed question or a new required one, 200 for a new optional one); Duplicate copies the form, unlocked; a Closed job refused (409); the form templates:
  validation, add (201), a name taken in another case (409), list with question counts and the sort whitelist, read, another unit (404), edit, rename onto a taken
  name (409), delete, and the name free again after a delete; the review fixes of script 695: a body over 512 KB refused with 413,
  a text over the limit only because of whitespace (400), a null question (400 "Each question is required."), tab / CR / LF trimmed around the texts and a template name.
The accounts are created through JobPortal.usp_Account_Manage ActionId 1 exactly as the CFR launch does (JP-Q5), and the tokens are signed with the Development key
of the JobPortal settings, as in e2e-phase1a.ps1.

Needs: the API running (dotnet run --project src/Services/JobPortal/CatholicConnect.JobPortal.API --launch-profile http) and, in this shell, the connection string
in $env:ConnectionStrings__ConnString (the same value the API uses; never written to a file). Test rows use e-mails at example.invalid, job titles starting with
"E2E JP1b" and template names starting with "E2E JP1b"; they are removed at the end, also after a failure.
Usage: powershell -File e2e-phase1b.ps1 [-BaseUrl http://localhost:5090]   (through the gateway: -BaseUrl http://localhost:5080/job-portal)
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
# Sends one request; $content is a JSON string or nothing. Answers the status and the parsed JSON body (or null).
function Invoke-Api([string]$method, [string]$path, [string]$token, $content) {
    $request = New-Object System.Net.Http.HttpRequestMessage((New-Object System.Net.Http.HttpMethod($method)), "$BaseUrl/api/v1/$path")
    if ($token) { $request.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
    if ($content) { $request.Content = New-Object System.Net.Http.StringContent($content, [Text.Encoding]::UTF8, 'application/json') }
    $response = $http.SendAsync($request).GetAwaiter().GetResult()
    $type = if ($response.Content.Headers.ContentType) { $response.Content.Headers.ContentType.MediaType } else { '' }
    $json = $null
    if ($type -eq 'application/json') { $text = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult(); if ($text) { $json = $text | ConvertFrom-Json } }
    return @{ Status = [int]$response.StatusCode; Body = $json }
}

# Serialises a request body deep enough for questions with options.
function ConvertTo-Body($value) { $value | ConvertTo-Json -Depth 8 -Compress }

# Turns the questions read by GetJobForm back into the questions of a save (ids kept), as the page does.
function ConvertTo-Questions($questions) {
    $list = New-Object System.Collections.ArrayList
    foreach ($q in @($questions)) {
        $options = New-Object System.Collections.ArrayList
        foreach ($o in @($q.options)) { if ($o) { [void]$options.Add([ordered]@{ id = $o.id; text = $o.text; isScreenOut = $o.isScreenOut }) } }
        [void]$list.Add([ordered]@{ id = $q.id; kind = $q.kind; text = $q.text; helpText = $q.helpText; isRequired = $q.isRequired; options = $options })
    }
    return ,$list
}

$results = New-Object System.Collections.Generic.List[object]
function Check([string]$id, [string]$case, [bool]$pass, [string]$actual) {
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Status = $(if ($pass) { 'Pass' } else { 'Fail' }); Actual = $actual })
}

$email = 'jp1b-e2e@example.invalid'; $seekerEmail = 'jp1b-e2e-seeker@example.invalid'
$cleanup = @"
DECLARE @Accounts TABLE (Id int); INSERT INTO @Accounts SELECT Id FROM JobPortal.Account WHERE Email IN (N'$email', N'$seekerEmail');
DECLARE @Jobs TABLE (Id int); INSERT INTO @Jobs SELECT Id FROM JobPortal.Job WHERE Title LIKE N'E2E JP1b%' OR CreatedBy IN (SELECT Id FROM @Accounts);
DECLARE @Templates TABLE (Id int); INSERT INTO @Templates SELECT Id FROM JobPortal.FormTemplate WHERE Name LIKE N'E2E JP1b%' OR CreatedBy IN (SELECT Id FROM @Accounts) OR UpdatedBy IN (SELECT Id FROM @Accounts);
DELETE o FROM JobPortal.JobQuestionOption AS o JOIN JobPortal.JobQuestion AS q ON q.Id = o.QuestionId WHERE q.JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.JobQuestion WHERE JobId IN (SELECT Id FROM @Jobs);
DELETE o FROM JobPortal.FormTemplateOption AS o JOIN JobPortal.FormTemplateQuestion AS q ON q.Id = o.QuestionId WHERE q.TemplateId IN (SELECT Id FROM @Templates);
DELETE FROM JobPortal.FormTemplateQuestion WHERE TemplateId IN (SELECT Id FROM @Templates);
DELETE FROM JobPortal.FormTemplate WHERE Id IN (SELECT Id FROM @Templates);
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
try {
    Invoke-Sql $cleanup | Out-Null
    $parish = (Invoke-Sql 'SELECT TOP (1) p.Id, p.DioceseId FROM dbo.Parish AS p WHERE p.IsDeleted = 0 AND p.VicariateId IS NOT NULL ORDER BY p.Id').Rows[0]
    Invoke-Sql "INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted) VALUES ($($parish.DioceseId), $($parish.Id), N'$email', 0x00, N'E2E', N'Poster', 1, 1, 0, 0), ($($parish.DioceseId), $($parish.Id), N'$seekerEmail', 0x00, N'E2E', N'Seeker', 7, 1, 0, 0);" | Out-Null
    $orgJson = '[{"SourceId":-910102,"FirstName":"E2E","LastName":"Poster","RoleId":2,"OrganizationId":-1,"OrganizationName":"E2E Organization","IsAdult":true}]'
    $mine = Invoke-Sql "EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'$email', @OrganizationUsers = N'$orgJson';"
    $seekerRows = Invoke-Sql "EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'$seekerEmail';"
    $parishAccount = [int]($mine.Rows | Where-Object { $_.PortalRole -eq 3 } | Select-Object -First 1).AccountId
    $orgAccount = [int]($mine.Rows | Where-Object { $_.PortalRole -eq 4 } | Select-Object -First 1).AccountId
    $seeker = New-Token ([int]$seekerRows.Rows[0].AccountId)
    $poster = New-Token $parishAccount; $org = New-Token $orgAccount

    # a Draft of the parish to put the form on
    $options = (Invoke-Api GET 'Job/GetJobOptions' $poster $null).Body.resultData
    $closing = (Get-Date).ToUniversalTime().AddDays(30).ToString('yyyy-MM-dd')
    $job = [ordered]@{ hiringKind = 2; hiringId = [int]$parish.Id; title = 'E2E JP1b Organist'; categoryId = [int]$options.categories[0].id; employmentTypeId = [int]$options.employmentTypes[0].id
        openings = 1; aboutRole = '<p>Plays the organ.</p>'; workplaceTypeId = [int]$options.workplaceTypes[0].id; location = 'E2E Town'; closingDate = $closing
        applyMethod = 1; resumeMode = 1; coverLetterMode = 2; skillIds = @(); languages = @(); requirements = @() }
    $jobId = [int](Invoke-Api POST 'Job/SaveJob' $poster (ConvertTo-Body $job)).Body.resultData
    if ($jobId -le 0) { throw 'The Draft for the form could not be saved.' }

    $r = Invoke-Api GET "Job/GetJobForm?id=$jobId" $null $null
    Check 'E1b-01' 'GetJobForm without a token is refused' ($r.Status -eq 401) "$($r.Status)"
    $r = Invoke-Api GET "Job/GetJobForm?id=$jobId" $seeker $null
    $r2 = Invoke-Api GET 'FormTemplate/GetFormTemplates' $seeker $null
    Check 'E1b-02' 'GetJobForm and GetFormTemplates with a Job Seeker token are refused by the poster filter' ($r.Status -eq 403 -and $r2.Status -eq 403) "$($r.Status) / $($r2.Status)"
    $r = Invoke-Api GET "Job/GetJobForm?id=$jobId" $poster $null
    Check 'E1b-03' 'GetJobForm of a new Draft: not locked, no questions' ($r.Status -eq 200 -and $r.Body.resultData.jobId -eq $jobId -and $r.Body.resultData.isLocked -eq $false -and @($r.Body.resultData.questions).Count -eq 0) "$($r.Status) locked $($r.Body.resultData.isLocked) questions $(@($r.Body.resultData.questions).Count)"

    $questions = @(
        [ordered]@{ kind = 1; text = 'Why this parish?'; helpText = 'A few lines.'; isRequired = $true; options = @() },
        [ordered]@{ kind = 3; text = 'Can you play on Sundays?'; isRequired = $true; options = @([ordered]@{ text = 'anything'; isScreenOut = $false }, [ordered]@{ text = 'else'; isScreenOut = $true }) },
        [ordered]@{ kind = 4; text = 'Which instrument?'; isRequired = $false; options = @([ordered]@{ text = 'Organ'; isScreenOut = $false }, [ordered]@{ text = 'Piano'; isScreenOut = $false }) }
    )
    $bad = [ordered]@{ jobId = $jobId; questions = @([ordered]@{ kind = 4; text = 'One option only'; options = @([ordered]@{ text = 'Only' }) }) }
    $r = Invoke-Api PUT 'Job/SaveJobForm' $poster (ConvertTo-Body $bad)
    Check 'E1b-04' 'SaveJobForm with a choice question of one option answers 400 with the field message' ($r.Status -eq 400 -and $r.Body.errors[0].message -eq 'A choice question needs 2 to 20 options.') "$($r.Status) $($r.Body.errors[0].message)"
    $r = Invoke-Api PUT 'Job/SaveJobForm' $poster (ConvertTo-Body ([ordered]@{ jobId = $jobId; questions = $questions }))
    Check 'E1b-05' 'SaveJobForm saves three questions' ($r.Status -eq 200 -and $r.Body.statusMessage -eq 'Updated successfully.') "$($r.Status) $($r.Body.statusMessage)"
    $r = Invoke-Api GET "Job/GetJobForm?id=$jobId" $poster $null
    $form = $r.Body.resultData; $q = @($form.questions)
    Check 'E1b-06' 'GetJobForm returns the questions in order with ids; the Yes / No texts are set by the server' ($r.Status -eq 200 -and $q.Count -eq 3 -and $q[0].id -gt 0 -and $q[0].helpText -eq 'A few lines.' -and $q[1].options[0].text -eq 'Yes' -and $q[1].options[1].text -eq 'No' -and $q[1].options[1].isScreenOut -eq $true -and @($q[2].options).Count -eq 2) "$($r.Status) $($q.Count) questions, yes/no '$($q[1].options[0].text)'/'$($q[1].options[1].text)'"

    $foreign = ConvertTo-Questions $form.questions; $foreign[0].id = 2147480000
    $r = Invoke-Api PUT 'Job/SaveJobForm' $poster (ConvertTo-Body ([ordered]@{ jobId = $jobId; questions = $foreign }))
    Check 'E1b-07' 'SaveJobForm naming a question id that is not the job''s answers 422' ($r.Status -eq 422 -and $r.Body.statusMessage -like 'The application form is not valid*') "$($r.Status) $($r.Body.statusMessage)"
    $r = Invoke-Api GET "Job/GetJobForm?id=$jobId" $org $null
    $r2 = Invoke-Api PUT 'Job/SaveJobForm' $org (ConvertTo-Body ([ordered]@{ jobId = $jobId; questions = @() }))
    Check 'E1b-08' 'GetJobForm and SaveJobForm of a job of another unit answer 404' ($r.Status -eq 404 -and $r2.Status -eq 404) "$($r.Status) / $($r2.Status)"

    $kept = ConvertTo-Questions $form.questions; $kept[2].options.Reverse(); $kept.Reverse()
    $r = Invoke-Api PUT 'Job/SaveJobForm' $poster (ConvertTo-Body ([ordered]@{ jobId = $jobId; questions = $kept }))
    $order = @((Invoke-Api GET "Job/GetJobForm?id=$jobId" $poster $null).Body.resultData.questions | ForEach-Object { $_.id })
    Check 'E1b-09' 'SaveJobForm keeps the ids and stores the new order' ($r.Status -eq 200 -and ($order -join ',') -eq ((@($q[2].id, $q[1].id, $q[0].id)) -join ',')) "$($r.Status) order $($order -join ',')"

    Invoke-Sql "UPDATE JobPortal.Job SET FormLockedAt = SYSUTCDATETIME() WHERE Id = $jobId;" | Out-Null
    $r = Invoke-Api GET "Job/GetJobForm?id=$jobId" $poster $null
    $locked = $r.Body.resultData
    Check 'E1b-10' 'GetJobForm of a job with FormLockedAt answers isLocked true' ($r.Status -eq 200 -and $locked.isLocked -eq $true) "$($r.Status) locked $($locked.isLocked)"
    $changed = ConvertTo-Questions $locked.questions; $changed[0].text = 'Which instrument do you play?'
    $r = Invoke-Api PUT 'Job/SaveJobForm' $poster (ConvertTo-Body ([ordered]@{ jobId = $jobId; questions = $changed }))
    Check 'E1b-11' 'A locked form refuses a changed question with 409' ($r.Status -eq 409 -and $r.Body.statusMessage -like 'This form is locked*') "$($r.Status) $($r.Body.statusMessage)"
    $removed = ConvertTo-Questions $locked.questions; $removed.RemoveAt(0)
    $r = Invoke-Api PUT 'Job/SaveJobForm' $poster (ConvertTo-Body ([ordered]@{ jobId = $jobId; questions = $removed }))
    Check 'E1b-12' 'A locked form refuses a removed question with 409' ($r.Status -eq 409) "$($r.Status) $($r.Body.statusMessage)"
    $required = ConvertTo-Questions $locked.questions; [void]$required.Add([ordered]@{ kind = 6; text = 'Years of experience'; isRequired = $true; options = @() })
    $r = Invoke-Api PUT 'Job/SaveJobForm' $poster (ConvertTo-Body ([ordered]@{ jobId = $jobId; questions = $required }))
    Check 'E1b-13' 'A locked form refuses a new required question with 409' ($r.Status -eq 409) "$($r.Status) $($r.Body.statusMessage)"
    $optional = ConvertTo-Questions $locked.questions; [void]$optional.Add([ordered]@{ kind = 9; text = 'A recording of your playing'; isRequired = $false; options = @() })
    $r = Invoke-Api PUT 'Job/SaveJobForm' $poster (ConvertTo-Body ([ordered]@{ jobId = $jobId; questions = $optional }))
    $count = @((Invoke-Api GET "Job/GetJobForm?id=$jobId" $poster $null).Body.resultData.questions).Count
    Check 'E1b-14' 'A locked form takes the unchanged questions and a new optional one' ($r.Status -eq 200 -and $count -eq 4) "$($r.Status) $count questions"

    $r = Invoke-Api POST 'Job/DuplicateJob' $poster "{`"id`":$jobId}"
    $copyId = [int]$r.Body.resultData
    $copy = (Invoke-Api GET "Job/GetJobForm?id=$copyId" $poster $null).Body.resultData
    $sourceIds = @((Invoke-Api GET "Job/GetJobForm?id=$jobId" $poster $null).Body.resultData.questions | ForEach-Object { $_.id })
    $copyQuestions = @($copy.questions)
    Check 'E1b-15' 'DuplicateJob copies the form with new ids, unlocked' ($r.Status -eq 201 -and $copyQuestions.Count -eq 4 -and $copy.isLocked -eq $false -and -not ($copyQuestions | Where-Object { $sourceIds -contains $_.id }) -and @($copyQuestions | Where-Object { $_.kind -eq 3 })[0].options[1].isScreenOut -eq $true) "$($r.Status) copy $copyId questions $($copyQuestions.Count) locked $($copy.isLocked)"

    Invoke-Api POST 'Job/PublishJob' $poster "{`"id`":$jobId}" | Out-Null
    Invoke-Api POST 'Job/CloseJob' $poster "{`"id`":$jobId}" | Out-Null
    $r = Invoke-Api PUT 'Job/SaveJobForm' $poster (ConvertTo-Body ([ordered]@{ jobId = $jobId; questions = $optional }))
    Check 'E1b-16' 'SaveJobForm of a Closed job answers 409' ($r.Status -eq 409 -and $r.Body.statusMessage -eq 'A closed job cannot be changed. Reopen it first.') "$($r.Status) $($r.Body.statusMessage)"

    $template = [ordered]@{ name = ''; resumeMode = 1; coverLetterMode = 3; questions = $questions }
    $r = Invoke-Api POST 'FormTemplate/SaveFormTemplate' $poster (ConvertTo-Body $template)
    Check 'E1b-17' 'SaveFormTemplate without a name answers 400' ($r.Status -eq 400 -and $r.Body.errors[0].message -like 'Template name is required*') "$($r.Status) $($r.Body.errors[0].message)"
    $template.name = 'E2E JP1b Music Roles'
    $r = Invoke-Api POST 'FormTemplate/SaveFormTemplate' $poster (ConvertTo-Body $template)
    $templateId = [int]$r.Body.resultData
    Check 'E1b-18' 'SaveFormTemplate saves a template and answers 201 with the new id' ($r.Status -eq 201 -and $templateId -gt 0 -and $r.Body.statusMessage -eq 'Saved successfully.') "$($r.Status) id $templateId $($r.Body.statusMessage)"
    $twin = [ordered]@{ name = 'e2e jp1b music roles'; resumeMode = 1; coverLetterMode = 2; questions = @() }
    $r = Invoke-Api POST 'FormTemplate/SaveFormTemplate' $poster (ConvertTo-Body $twin)
    Check 'E1b-19' 'SaveFormTemplate with a name taken in another case answers 409' ($r.Status -eq 409 -and $r.Body.statusMessage -eq 'A form template with this name already exists.') "$($r.Status) $($r.Body.statusMessage)"
    $r = Invoke-Api GET 'FormTemplate/GetFormTemplates?pageNumber=1&pageSize=10&search=E2E%20JP1b&sortBy=UpdatedAt&sortDescending=true' $poster $null
    $r2 = Invoke-Api GET 'FormTemplate/GetFormTemplates?pageNumber=1&pageSize=10&sortBy=Password' $poster $null
    Check 'E1b-20' 'GetFormTemplates finds the template with its question count; an unknown sort column answers 400' ($r.Status -eq 200 -and $r.Body.resultData.totalCount -eq 1 -and $r.Body.resultData.items[0].id -eq $templateId -and $r.Body.resultData.items[0].questionCount -eq 3 -and $r2.Status -eq 400) "$($r.Status) total $($r.Body.resultData.totalCount) count $($r.Body.resultData.items[0].questionCount) / $($r2.Status)"
    $r = Invoke-Api GET "FormTemplate/GetFormTemplate?id=$templateId" $poster $null
    $r2 = Invoke-Api GET "FormTemplate/GetFormTemplate?id=$templateId" $org $null
    $t = $r.Body.resultData
    Check 'E1b-21' 'GetFormTemplate returns the modes and questions; another unit answers 404' ($r.Status -eq 200 -and $t.coverLetterMode -eq 3 -and @($t.questions).Count -eq 3 -and $t.questions[1].options[0].text -eq 'Yes' -and $r2.Status -eq 404) "$($r.Status) questions $(@($t.questions).Count) / $($r2.Status)"
    $other = [ordered]@{ name = 'E2E JP1b Office Roles'; resumeMode = 2; coverLetterMode = 2; questions = @() }
    $otherId = [int](Invoke-Api POST 'FormTemplate/SaveFormTemplate' $poster (ConvertTo-Body $other)).Body.resultData
    $edit = [ordered]@{ id = $templateId; name = 'E2E JP1b Music Roles 2026'; resumeMode = 2; coverLetterMode = 2; questions = @($questions[0]) }
    $r = Invoke-Api PUT 'FormTemplate/UpdateFormTemplate' $poster (ConvertTo-Body $edit)
    $count = @((Invoke-Api GET "FormTemplate/GetFormTemplate?id=$templateId" $poster $null).Body.resultData.questions).Count
    $rename = [ordered]@{ id = $otherId; name = 'E2E JP1B MUSIC ROLES 2026'; resumeMode = 2; coverLetterMode = 2; questions = @() }
    $r2 = Invoke-Api PUT 'FormTemplate/UpdateFormTemplate' $poster (ConvertTo-Body $rename)
    Check 'E1b-22' 'UpdateFormTemplate renames and replaces the questions; renaming another onto that name answers 409' ($r.Status -eq 200 -and $r.Body.statusMessage -eq 'Updated successfully.' -and $count -eq 1 -and $r2.Status -eq 409) "$($r.Status) $count question / $($r2.Status)"
    $r = Invoke-Api DELETE "FormTemplate/DeleteFormTemplate?id=$templateId" $poster $null
    $r2 = Invoke-Api DELETE "FormTemplate/DeleteFormTemplate?id=$templateId" $poster $null
    Check 'E1b-23' 'DeleteFormTemplate deletes; a second call answers 404' ($r.Status -eq 200 -and $r.Body.statusMessage -eq 'Deleted successfully.' -and $r2.Status -eq 404) "$($r.Status) $($r.Body.statusMessage) / $($r2.Status)"
    $r = Invoke-Api PUT 'FormTemplate/UpdateFormTemplate' $poster (ConvertTo-Body $rename)
    Check 'E1b-24' 'The name of a deleted template is free again' ($r.Status -eq 200) "$($r.Status) $($r.Body.statusMessage)"

    # review fixes (script 695, FormLimits.RequestMaxBytes): body size, raw lengths, a null question, the whitespace trim; on the Draft copy
    $huge = [ordered]@{ jobId = $copyId; questions = @([ordered]@{ kind = 1; text = ('a' * 600000); isRequired = $false; options = @() }) }
    $r = Invoke-Api PUT 'Job/SaveJobForm' $poster (ConvertTo-Body $huge)
    $hugeTemplate = [ordered]@{ name = 'E2E JP1b Huge'; resumeMode = 1; coverLetterMode = 2; questions = @([ordered]@{ kind = 1; text = ('a' * 600000); isRequired = $false; options = @() }) }
    $r2 = Invoke-Api POST 'FormTemplate/SaveFormTemplate' $poster (ConvertTo-Body $hugeTemplate)
    $hugeTemplate['id'] = $otherId
    $r3 = Invoke-Api PUT 'FormTemplate/UpdateFormTemplate' $poster (ConvertTo-Body $hugeTemplate)
    Check 'E1b-25' 'A body over 512 KB is refused with 413 by SaveJobForm, SaveFormTemplate and UpdateFormTemplate' ($r.Status -eq 413 -and $r2.Status -eq 413 -and $r3.Status -eq 413) "$($r.Status) / $($r2.Status) / $($r3.Status)"
    $padded = [ordered]@{ jobId = $copyId; questions = @([ordered]@{ kind = 1; text = ('a' * 300) + (' ' * 1000); isRequired = $false; options = @() }) }
    $r = Invoke-Api PUT 'Job/SaveJobForm' $poster (ConvertTo-Body $padded)
    Check 'E1b-26' 'A question text over 300 characters only because of trailing spaces answers 400' ($r.Status -eq 400 -and $r.Body.errors[0].message -like 'Question text is required*') "$($r.Status) $($r.Body.errors[0].message)"
    $r = Invoke-Api PUT 'Job/SaveJobForm' $poster ('{"jobId":' + $copyId + ',"questions":[null]}')
    Check 'E1b-27' 'A null question answers 400 "Each question is required."' ($r.Status -eq 400 -and $r.Body.errors[0].message -eq 'Each question is required.') "$($r.Status) $($r.Body.errors[0].message)"
    $tabbed = [ordered]@{ jobId = $copyId; questions = @([ordered]@{ kind = 4; text = "`t Shift `r`n"; helpText = "`n"; isRequired = $false; options = @([ordered]@{ text = "`tDay`r`n"; isScreenOut = $false }, [ordered]@{ text = 'Night'; isScreenOut = $false }) }) }
    $r = Invoke-Api PUT 'Job/SaveJobForm' $poster (ConvertTo-Body $tabbed)
    $q = @((Invoke-Api GET "Job/GetJobForm?id=$copyId" $poster $null).Body.resultData.questions)
    Check 'E1b-28' 'Tab, CR and LF around the texts are trimmed; a help text of a line break is stored as none' ($r.Status -eq 200 -and $q.Count -eq 1 -and $q[0].text -eq 'Shift' -and $null -eq $q[0].helpText -and $q[0].options[0].text -eq 'Day') "$($r.Status) '$($q[0].text)' help '$($q[0].helpText)' option '$($q[0].options[0].text)'"
    $r = Invoke-Api POST 'FormTemplate/SaveFormTemplate' $poster (ConvertTo-Body ([ordered]@{ name = "`tE2E JP1b Tabbed`r`n"; resumeMode = 1; coverLetterMode = 2; questions = @() }))
    $name = (Invoke-Api GET "FormTemplate/GetFormTemplate?id=$([int]$r.Body.resultData)" $poster $null).Body.resultData.name
    Check 'E1b-29' 'A template name with a tab and a line break around it is stored trimmed' ($r.Status -eq 201 -and $name -eq 'E2E JP1b Tabbed') "$($r.Status) '$name'"
} finally {
    Invoke-Sql $cleanup | Out-Null
    $left = (Invoke-Sql "SELECT (SELECT COUNT(1) FROM JobPortal.Account WHERE Email IN (N'$email', N'$seekerEmail')) + (SELECT COUNT(1) FROM JobPortal.Job WHERE Title LIKE N'E2E JP1b%') + (SELECT COUNT(1) FROM JobPortal.FormTemplate WHERE Name LIKE N'E2E JP1b%') AS n;").Rows[0].n
    Check 'E1b-CL' 'Test rows removed' ($left -eq 0) "$left left"
}

$results | Format-Table -AutoSize | Out-String -Width 220 | Write-Output
$failed = @($results | Where-Object Status -ne 'Pass').Count
"$($results.Count - $failed) / $($results.Count) passed against $BaseUrl"
exit $failed
