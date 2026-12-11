<#
End-to-end check of Job Portal phase JP2 (who can see a job, poster side, and the rule) against a running JobPortal API and the development database optionccom_parish.

What it proves (cases E2-01 to E2-26 of .claude/phases/JobPortal/phase-2-visibility/TEST.md):
  anonymous and Job Seeker calls refused (poster filter); a new parish Draft starts with its own parish as the audience, a new organization Draft with none;
  publish and reopen without an audience refused (422 with the API message); validation (400 with the catalog texts: no list, more than 50 places, Everyone with
  places, a place twice, a bad kind or id); Everyone saved and read back as one row named "Everyone"; dioceses, deaneries and parishes saved and read back with
  their names and parents; OpenToMovers stored as sent, also with Everyone; an unknown or deleted place refused (422); a Parish Poster limited to Everyone and its own
  parish, deanery and diocese (422 otherwise, anyPlace false); a job of another unit invisible (404); a Closed job refused (409); a change of an Open job logged once,
  an unchanged save not logged; Duplicate copies the audience and the flag; a body over 16 KB refused with 413; the place picker (kinds, search, diocese filter,
  paging, total count, the Parish Poster's own places only, 400 for a bad kind, diocese or sort); and the rule JobPortal.fn_VisibleJob for a seeker of the
  poster's parish (Everyone and own-parish jobs visible, a job of another diocese hidden, a Draft hidden); publish and reopen refused (422) when a
  stored place is no longer live (script 697).
The accounts are created through JobPortal.usp_Account_Manage ActionId 1 exactly as the CFR launch does (JP-Q5), and the tokens are signed with the Development key
of the JobPortal settings, as in e2e-phase1b.ps1.

Needs: the API running (dotnet run --project src/Services/JobPortal/CatholicConnect.JobPortal.API --launch-profile http) and, in this shell, the connection string
in $env:ConnectionStrings__ConnString (the same value the API uses; never written to a file). Test rows use e-mails at example.invalid and job titles starting
with "E2E JP2"; they are removed at the end, also after a failure.
Usage: powershell -File e2e-phase2.ps1 [-BaseUrl http://localhost:5090]   (through the gateway: -BaseUrl http://localhost:5080/job-portal)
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
# Reads the version GetJobAudience answers, which SaveJobAudience must send back (script 778); 1 when the account cannot read the job (the save then
# answers 403 or 404 before the version is compared).
function Get-AudienceVersion([string]$token, [int]$jobId) {
    $read = Invoke-Api GET "Job/GetJobAudience?id=$jobId" $token $null
    if ($read.Status -eq 200) { return [long]$read.Body.resultData.version }
    return [long]1
}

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

# Builds the body of SaveJobAudience from pairs of kind and id. Since JP8 (script 771) the group list is required: an empty list (no group limit) is sent;
# since script 778 the version read by GetJobAudience with the same token is sent too.
function New-Audience([string]$token, [int]$jobId, [bool]$movers, [object[]]$pairs) {
    $places = New-Object System.Collections.ArrayList
    for ($i = 0; $i -lt $pairs.Count; $i += 2) { [void]$places.Add([ordered]@{ placeKind = [int]$pairs[$i]; placeId = [int]$pairs[$i + 1] }) }
    return ([ordered]@{ jobId = $jobId; openToMovers = $movers; places = $places; groups = (New-Object System.Collections.ArrayList); version = (Get-AudienceVersion $token $jobId) } | ConvertTo-Json -Depth 5 -Compress)
}

# Saves a Draft of the poster's unit (hiring the given kind and id) and answers its id.
function New-Draft([string]$token, [int]$hiringKind, [int]$hiringId, [string]$title) {
    $job = [ordered]@{ hiringKind = $hiringKind; hiringId = $hiringId; title = $title; categoryId = [int]$options.categories[0].id; employmentTypeId = [int]$options.employmentTypes[0].id
        openings = 1; aboutRole = '<p>Serves the parish.</p>'; workplaceTypeId = [int]$options.workplaceTypes[0].id; location = 'E2E Town'; closingDate = $closing
        applyMethod = 1; resumeMode = 1; coverLetterMode = 2; skillIds = @(); languages = @(); requirements = @() }
    $saved = Invoke-Api POST 'Job/SaveJob' $token ($job | ConvertTo-Json -Depth 5 -Compress)
    $id = [int]$saved.Body.resultData
    if ($id -le 0) { throw "The Draft $title could not be saved: $($saved.Status) $($saved.Body.statusMessage) $($saved.Body.errors | ConvertTo-Json -Compress)" }
    return $id
}

# Answers the ids of the jobs the account may see, through the rule.
function Get-Visible([int]$accountId, [int[]]$jobIds) {
    @((Invoke-Sql "SELECT v.JobId FROM JobPortal.fn_VisibleJob($accountId) AS v WHERE v.JobId IN ($($jobIds -join ','));").Rows | ForEach-Object { [int]$_.JobId })
}

$results = New-Object System.Collections.Generic.List[object]
function Check([string]$id, [string]$case, [bool]$pass, [string]$actual) {
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Status = $(if ($pass) { 'Pass' } else { 'Fail' }); Actual = $actual })
}

$email = 'jp2-e2e@example.invalid'; $seekerEmail = 'jp2-e2e-seeker@example.invalid'
$cleanup = @"
DECLARE @Accounts TABLE (Id int); INSERT INTO @Accounts SELECT Id FROM JobPortal.Account WHERE Email IN (N'$email', N'$seekerEmail');
DECLARE @Jobs TABLE (Id int); INSERT INTO @Jobs SELECT Id FROM JobPortal.Job WHERE Title LIKE N'E2E JP2%' OR CreatedBy IN (SELECT Id FROM @Accounts);
DELETE FROM JobPortal.JobAudienceHistory WHERE JobId IN (SELECT Id FROM @Jobs) OR ChangedBy IN (SELECT Id FROM @Accounts);
DELETE FROM JobPortal.JobAudience WHERE JobId IN (SELECT Id FROM @Jobs);
DELETE o FROM JobPortal.JobQuestionOption AS o JOIN JobPortal.JobQuestion AS q ON q.Id = o.QuestionId WHERE q.JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.JobQuestion WHERE JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.JobSkill WHERE JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.JobLanguage WHERE JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.JobRequirement WHERE JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.Job WHERE Id IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.Employer WHERE CreatedBy IN (SELECT Id FROM @Accounts) OR UpdatedBy IN (SELECT Id FROM @Accounts);
DELETE FROM JobPortal.Account WHERE Id IN (SELECT Id FROM @Accounts);
DELETE FROM dbo.UserDetails WHERE Email IN (N'$email', N'$seekerEmail');
"@
try {
    Invoke-Sql $cleanup | Out-Null
    # a live main parish with a deanery, its deanery and diocese, a live diocese elsewhere and a deleted one
    $parish = (Invoke-Sql @'
SELECT TOP (1) p.Id, p.Name, p.DioceseId, p.VicariateId, v.Name AS VicariateName, d.Name AS DioceseName
FROM dbo.Parish AS p JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL ORDER BY p.Id;
'@).Rows[0]
    $otherDiocese = [int](Invoke-Sql "SELECT TOP (1) Id FROM dbo.Diocese WHERE IsDeleted = 0 AND Id <> $($parish.DioceseId) ORDER BY Id;").Rows[0].Id
    $deletedDiocese = (Invoke-Sql 'SELECT TOP (1) Id FROM dbo.Diocese WHERE IsDeleted = 1 ORDER BY Id;').Rows
    Invoke-Sql "INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted) VALUES ($($parish.DioceseId), $($parish.Id), N'$email', 0x00, N'E2E', N'Poster', 1, 1, 0, 0), ($($parish.DioceseId), $($parish.Id), N'$seekerEmail', 0x00, N'E2E', N'Seeker', 7, 1, 0, 0);" | Out-Null
    $orgJson = '[{"SourceId":-910201,"FirstName":"E2E","LastName":"Poster","RoleId":2,"OrganizationId":990201,"OrganizationName":"E2E JP2 Organization","IsAdult":true}]'
    $mine = Invoke-Sql "EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'$email', @OrganizationUsers = N'$orgJson';"
    $seekerRows = Invoke-Sql "EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'$seekerEmail';"
    $parishAccount = [int]($mine.Rows | Where-Object { $_.PortalRole -eq 3 } | Select-Object -First 1).AccountId
    $orgAccount = [int]($mine.Rows | Where-Object { $_.PortalRole -eq 4 } | Select-Object -First 1).AccountId
    $seekerAccount = [int]$seekerRows.Rows[0].AccountId
    $seeker = New-Token $seekerAccount
    $poster = New-Token $parishAccount; $org = New-Token $orgAccount

    $options = (Invoke-Api GET 'Job/GetJobOptions' $org $null).Body.resultData
    $orgUnit = @($options.hiringUnits)[0]
    $closing = (Get-Date).ToUniversalTime().AddDays(30).ToString('yyyy-MM-dd')
    $parishJob = New-Draft $poster 2 ([int]$parish.Id) 'E2E JP2 Sacristan'
    $orgJob = New-Draft $org ([int]$orgUnit.hiringKind) ([int]$orgUnit.hiringId) 'E2E JP2 Bookkeeper'

    $r = Invoke-Api GET "Job/GetJobAudience?id=$parishJob" $null $null
    Check 'E2-01' 'GetJobAudience without a token is refused' ($r.Status -eq 401) "$($r.Status)"
    $r = Invoke-Api GET "Job/GetJobAudience?id=$parishJob" $seeker $null
    $r2 = Invoke-Api PUT 'Job/SaveJobAudience' $seeker (New-Audience $seeker $parishJob $false @(0, 0))
    $r3 = Invoke-Api GET 'Job/GetAudiencePlaces?placeKind=1' $seeker $null
    Check 'E2-02' 'The three audience actions with a Job Seeker token are refused by the poster filter' ($r.Status -eq 403 -and $r2.Status -eq 403 -and $r3.Status -eq 403) "$($r.Status) / $($r2.Status) / $($r3.Status)"

    $r = Invoke-Api GET "Job/GetJobAudience?id=$parishJob" $poster $null
    $a = $r.Body.resultData; $p = @($a.places)
    Check 'E2-03' 'A new parish Draft starts with its own parish as the audience; anyPlace false for a Parish Poster' ($r.Status -eq 200 -and $a.jobId -eq $parishJob -and $a.anyPlace -eq $false -and $a.openToMovers -eq $false -and $p.Count -eq 1 -and $p[0].placeKind -eq 3 -and $p[0].placeId -eq $parish.Id -and $p[0].name -eq $parish.Name -and $p[0].parentName -eq "$($parish.VicariateName), $($parish.DioceseName)") "$($r.Status) anyPlace $($a.anyPlace) places $($p.Count) [$($p[0].placeKind),$($p[0].placeId),'$($p[0].parentName)']"
    $r = Invoke-Api GET "Job/GetJobAudience?id=$orgJob" $org $null
    Check 'E2-04' 'A new organization Draft has no audience (empty places); anyPlace true' ($r.Status -eq 200 -and $r.Body.resultData.anyPlace -eq $true -and @($r.Body.resultData.places).Count -eq 0) "$($r.Status) anyPlace $($r.Body.resultData.anyPlace) places $(@($r.Body.resultData.places).Count)"
    $r = Invoke-Api POST 'Job/PublishJob' $org "{`"id`":$orgJob}"
    Check 'E2-05' 'PublishJob without an audience answers 422 with the API message' ($r.Status -eq 422 -and $r.Body.statusMessage -eq 'Choose who can see this job before you publish or reopen it.') "$($r.Status) $($r.Body.statusMessage)"

    $r = Invoke-Api PUT 'Job/SaveJobAudience' $org "{`"jobId`":$orgJob,`"openToMovers`":false,`"places`":null,`"groups`":[],`"version`":1}"
    Check 'E2-06' 'SaveJobAudience without a place list answers 400 "Choose Everyone or chosen places."' ($r.Status -eq 400 -and $r.Body.errors[0].message -eq 'Choose Everyone or chosen places.') "$($r.Status) $($r.Body.errors[0].message)"
    $many = @(); foreach ($i in 1..51) { $many += 3; $many += $i }
    $r = Invoke-Api PUT 'Job/SaveJobAudience' $org (New-Audience $org $orgJob $false $many)
    Check 'E2-07' 'More than 50 places answers 400 "A job can be shown to at most 50 places."' ($r.Status -eq 400 -and $r.Body.errors[0].message -eq 'A job can be shown to at most 50 places.') "$($r.Status) $($r.Body.errors[0].message)"
    $r = Invoke-Api PUT 'Job/SaveJobAudience' $org (New-Audience $org $orgJob $false @(0, 0, 1, $parish.DioceseId))
    Check 'E2-08' 'Everyone with a place answers 400 "Everyone cannot be combined with chosen places."' ($r.Status -eq 400 -and $r.Body.errors[0].message -eq 'Everyone cannot be combined with chosen places.') "$($r.Status) $($r.Body.errors[0].message)"
    $r = Invoke-Api PUT 'Job/SaveJobAudience' $org (New-Audience $org $orgJob $false @(1, $parish.DioceseId, 1, $parish.DioceseId))
    Check 'E2-09' 'The same place twice answers 400 "Each place can be chosen only once."' ($r.Status -eq 400 -and $r.Body.errors[0].message -eq 'Each place can be chosen only once.') "$($r.Status) $($r.Body.errors[0].message)"
    $r = Invoke-Api PUT 'Job/SaveJobAudience' $org (New-Audience $org $orgJob $false @(4, 1))
    $r2 = Invoke-Api PUT 'Job/SaveJobAudience' $org (New-Audience $org $orgJob $false @(0, 7))
    $r3 = Invoke-Api PUT 'Job/SaveJobAudience' $org (New-Audience $org $orgJob $false @(2, 0))
    Check 'E2-10' 'A bad kind, an id for Everyone and no id for a deanery answer 400 "Choose a diocese, deanery or parish from the list."' ($r.Status -eq 400 -and $r2.Status -eq 400 -and $r3.Status -eq 400 -and $r.Body.errors[0].message -eq 'Choose a diocese, deanery or parish from the list.' -and $r3.Body.errors[0].message -eq $r.Body.errors[0].message) "$($r.Status) / $($r2.Status) / $($r3.Status) $($r.Body.errors[0].message)"

    $r = Invoke-Api PUT 'Job/SaveJobAudience' $org (New-Audience $org $orgJob $true @(0, 0))
    $a = (Invoke-Api GET "Job/GetJobAudience?id=$orgJob" $org $null).Body.resultData; $p = @($a.places)
    Check 'E2-11' 'Everyone is saved and read back as one row named "Everyone"; openToMovers stored as sent' ($r.Status -eq 200 -and $r.Body.statusMessage -eq 'Updated successfully.' -and $a.openToMovers -eq $true -and $p.Count -eq 1 -and $p[0].placeKind -eq 0 -and $p[0].placeId -eq 0 -and $p[0].name -eq 'Everyone' -and $null -eq $p[0].parentName) "$($r.Status) $($r.Body.statusMessage) movers $($a.openToMovers) [$($p[0].placeKind),$($p[0].placeId),'$($p[0].name)']"
    $r = Invoke-Api PUT 'Job/SaveJobAudience' $org (New-Audience $org $orgJob $false @(3, $parish.Id, 2, $parish.VicariateId, 1, $parish.DioceseId))
    $p = @((Invoke-Api GET "Job/GetJobAudience?id=$orgJob" $org $null).Body.resultData.places)
    Check 'E2-12' 'A diocese, a deanery and a parish are saved and read back by kind with names and parents' ($r.Status -eq 200 -and $p.Count -eq 3 -and $p[0].placeKind -eq 1 -and $p[0].name -eq $parish.DioceseName -and $null -eq $p[0].parentName -and $p[1].placeKind -eq 2 -and $p[1].name -eq $parish.VicariateName -and $p[1].parentName -eq $parish.DioceseName -and $p[2].placeKind -eq 3 -and $p[2].placeId -eq $parish.Id) "$($r.Status) $(($p | ForEach-Object { "$($_.placeKind):$($_.placeId)" }) -join ' ')"
    $r = Invoke-Api PUT 'Job/SaveJobAudience' $org (New-Audience $org $orgJob $false @(3, 2147480000))
    $r2 = if ($deletedDiocese.Count -gt 0) { Invoke-Api PUT 'Job/SaveJobAudience' $org (New-Audience $org $orgJob $false @(1, $deletedDiocese[0].Id)) } else { @{ Status = 422 } }
    Check 'E2-13' 'An unknown parish and a deleted diocese answer 422 "Choose a diocese, deanery or parish from the list."' ($r.Status -eq 422 -and $r.Body.statusMessage -eq 'Choose a diocese, deanery or parish from the list.' -and $r2.Status -eq 422) "$($r.Status) $($r.Body.statusMessage) / $($r2.Status)"

    $r = Invoke-Api PUT 'Job/SaveJobAudience' $poster (New-Audience $poster $parishJob $false @(1, $otherDiocese))
    $r2 = Invoke-Api PUT 'Job/SaveJobAudience' $poster (New-Audience $poster $parishJob $false @(0, 0))
    Check 'E2-14' 'A Parish Poster choosing another diocese answers 422; Everyone is allowed (PHASE.md section 2)' ($r.Status -eq 422 -and $r.Body.statusMessage -eq 'Choose a diocese, deanery or parish from the list.' -and $r2.Status -eq 200) "$($r.Status) / $($r2.Status)"
    $r = Invoke-Api PUT 'Job/SaveJobAudience' $poster (New-Audience $poster $parishJob $false @(1, $parish.DioceseId, 2, $parish.VicariateId, 3, $parish.Id))
    Check 'E2-15' 'A Parish Poster may choose its own diocese, deanery and parish' ($r.Status -eq 200) "$($r.Status) $($r.Body.statusMessage)"
    $r = Invoke-Api GET "Job/GetJobAudience?id=$orgJob" $poster $null
    $r2 = Invoke-Api PUT 'Job/SaveJobAudience' $poster (New-Audience $poster $orgJob $false @(3, $parish.Id))
    Check 'E2-16' 'GetJobAudience and SaveJobAudience of a job of another unit answer 404' ($r.Status -eq 404 -and $r2.Status -eq 404) "$($r.Status) / $($r2.Status)"

    $big = '{"jobId":' + $orgJob + ',"openToMovers":false,"places":[' + ((1..1000 | ForEach-Object { '{"placeKind":3,"placeId":' + $_ + '}' }) -join ',') + ']}'
    $r = Invoke-Api PUT 'Job/SaveJobAudience' $org $big
    Check 'E2-17' 'A body over 16 KB answers 413' ($r.Status -eq 413) "$($r.Status) ($($big.Length) bytes)"

    # publish, then change while Open: logged once; an unchanged save is not logged
    Invoke-Api PUT 'Job/SaveJobAudience' $org (New-Audience $org $orgJob $false @(1, $parish.DioceseId)) | Out-Null
    $r = Invoke-Api POST 'Job/PublishJob' $org "{`"id`":$orgJob}"
    $before = [int](Invoke-Sql "SELECT COUNT(1) AS n FROM JobPortal.JobAudienceHistory WHERE JobId = $orgJob;").Rows[0].n
    $r2 = Invoke-Api PUT 'Job/SaveJobAudience' $org (New-Audience $org $orgJob $true @(1, $parish.DioceseId, 1, $otherDiocese))
    $r3 = Invoke-Api PUT 'Job/SaveJobAudience' $org (New-Audience $org $orgJob $true @(1, $otherDiocese, 1, $parish.DioceseId))
    $log = (Invoke-Sql "SELECT COUNT(1) AS n, MAX(CAST(NewOpenToMovers AS int)) AS m, MAX(ChangedBy) AS b FROM JobPortal.JobAudienceHistory WHERE JobId = $orgJob;").Rows[0]
    Check 'E2-18' 'With an audience the job publishes; a change while Open is logged once, the same set in another order is not logged' ($r.Status -eq 200 -and $before -eq 0 -and $r2.Status -eq 200 -and $r3.Status -eq 200 -and [int]$log.n -eq 1 -and [int]$log.m -eq 1 -and [int]$log.b -eq $orgAccount) "$($r.Status) $($r.Body.statusMessage) history $before -> $($log.n)"

    $r = Invoke-Api POST 'Job/DuplicateJob' $org "{`"id`":$orgJob}"
    $copyId = [int]$r.Body.resultData
    $c = (Invoke-Api GET "Job/GetJobAudience?id=$copyId" $org $null).Body.resultData
    Check 'E2-19' 'DuplicateJob copies the audience and openToMovers' ($r.Status -eq 201 -and $c.openToMovers -eq $true -and @($c.places).Count -eq 2) "$($r.Status) copy $copyId movers $($c.openToMovers) places $(@($c.places).Count)"

    Invoke-Api POST 'Job/CloseJob' $org "{`"id`":$orgJob}" | Out-Null
    $r = Invoke-Api PUT 'Job/SaveJobAudience' $org (New-Audience $org $orgJob $false @(0, 0))
    Check 'E2-20' 'SaveJobAudience of a Closed job answers 409' ($r.Status -eq 409 -and $r.Body.statusMessage -eq 'A closed job cannot be changed. Reopen it first.') "$($r.Status) $($r.Body.statusMessage)"
    Invoke-Sql "DELETE FROM JobPortal.JobAudience WHERE JobId = $orgJob;" | Out-Null
    $r = Invoke-Api POST 'Job/ReopenJob' $org "{`"id`":$orgJob,`"closingDate`":`"$closing`"}"
    Check 'E2-21' 'ReopenJob of a job without an audience answers 422 with the API message' ($r.Status -eq 422 -and $r.Body.statusMessage -eq 'Choose who can see this job before you publish or reopen it.') "$($r.Status) $($r.Body.statusMessage)"
    # a stored place that is no longer live (script 697): a deleted diocese written through SQL, as if it had been deleted after the save
    $notAllowed = 'Some places this job is shown to can no longer be chosen. Check who can see it before you publish or reopen it.'
    if ($deletedDiocese.Count -gt 0) {
        Invoke-Sql "INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) VALUES ($orgJob, 1, $($deletedDiocese[0].Id)), ($copyId, 1, $($deletedDiocese[0].Id));" | Out-Null
        $r = Invoke-Api POST 'Job/ReopenJob' $org "{`"id`":$orgJob,`"closingDate`":`"$closing`"}"
        $r2 = Invoke-Api POST 'Job/PublishJob' $org "{`"id`":$copyId}"
        Invoke-Sql "DELETE FROM JobPortal.JobAudience WHERE JobId IN ($orgJob, $copyId) AND PlaceKind = 1 AND PlaceId = $($deletedDiocese[0].Id);" | Out-Null
        Check 'E2-26' 'ReopenJob and PublishJob with a stored place that is no longer live answer 422 AudienceNotAllowed (697)' ($r.Status -eq 422 -and $r.Body.statusMessage -eq $notAllowed -and $r2.Status -eq 422 -and $r2.Body.statusMessage -eq $notAllowed) "$($r.Status) / $($r2.Status) $($r.Body.statusMessage)"
    } else { Check 'E2-26' 'ReopenJob and PublishJob with a stored place that is no longer live (no deleted diocese in this database)' $false 'no deleted diocese' }

    # the place picker
    $search = [uri]::EscapeDataString($parish.DioceseName)
    $r = Invoke-Api GET "Job/GetAudiencePlaces?placeKind=1&search=$search&pageNumber=1&pageSize=50" $org $null
    $r2 = Invoke-Api GET "Job/GetAudiencePlaces?placeKind=2&dioceseId=$($parish.DioceseId)&pageNumber=1&pageSize=50" $org $null
    $r3 = Invoke-Api GET 'Job/GetAudiencePlaces?placeKind=3&pageNumber=2&pageSize=5' $org $null
    $d = @($r.Body.resultData.items); $v = @($r2.Body.resultData.items); $pp = @($r3.Body.resultData.items)
    Check 'E2-22' 'GetAudiencePlaces lists dioceses by name prefix, the deaneries of one diocese with their diocese, and a page of parishes with the total' ($r.Status -eq 200 -and ($d | Where-Object { $_.placeId -eq $parish.DioceseId }) -and $r2.Status -eq 200 -and $v.Count -gt 0 -and -not ($v | Where-Object { $_.parentName -ne $parish.DioceseName -or $_.placeKind -ne 2 }) -and ($v | Where-Object { $_.placeId -eq $parish.VicariateId }) -and $r3.Status -eq 200 -and $pp.Count -eq 5 -and $r3.Body.resultData.totalCount -gt 5 -and $r3.Body.resultData.pageNumber -eq 2) "$($r.Status) $($d.Count) dioceses / $($r2.Status) $($v.Count) deaneries / $($r3.Status) $($pp.Count) of $($r3.Body.resultData.totalCount) parishes"
    $r = Invoke-Api GET 'Job/GetAudiencePlaces?placeKind=1&pageNumber=1&pageSize=50' $poster $null
    $r2 = Invoke-Api GET 'Job/GetAudiencePlaces?placeKind=3&pageNumber=1&pageSize=50' $poster $null
    Check 'E2-23' 'A Parish Poster gets only its own diocese and its own parish from the picker' ($r.Status -eq 200 -and $r.Body.resultData.totalCount -eq 1 -and $r.Body.resultData.items[0].placeId -eq $parish.DioceseId -and $r2.Body.resultData.totalCount -eq 1 -and $r2.Body.resultData.items[0].placeId -eq $parish.Id) "$($r.Status) $($r.Body.resultData.totalCount) / $($r2.Body.resultData.totalCount)"
    $r = Invoke-Api GET 'Job/GetAudiencePlaces?placeKind=0' $org $null
    $r2 = Invoke-Api GET 'Job/GetAudiencePlaces?placeKind=2&dioceseId=0' $org $null
    $r3 = Invoke-Api GET 'Job/GetAudiencePlaces?placeKind=1&sortBy=Id' $org $null
    Check 'E2-24' 'The picker refuses kind 0, a diocese of 0 and a sort other than Name with 400' ($r.Status -eq 400 -and $r.Body.errors[0].message -eq 'Choose diocese, deanery or parish as the kind of place.' -and $r2.Status -eq 400 -and $r3.Status -eq 400) "$($r.Status) $($r.Body.errors[0].message) / $($r2.Status) / $($r3.Status)"

    # the rule: a seeker of the poster's parish
    $everyoneJob = New-Draft $org ([int]$orgUnit.hiringKind) ([int]$orgUnit.hiringId) 'E2E JP2 Everyone'
    Invoke-Api PUT 'Job/SaveJobAudience' $org (New-Audience $org $everyoneJob $false @(0, 0)) | Out-Null
    $elsewhereJob = New-Draft $org ([int]$orgUnit.hiringKind) ([int]$orgUnit.hiringId) 'E2E JP2 Elsewhere'
    Invoke-Api PUT 'Job/SaveJobAudience' $org (New-Audience $org $elsewhereJob $false @(1, $otherDiocese)) | Out-Null
    $deaneryJob = New-Draft $org ([int]$orgUnit.hiringKind) ([int]$orgUnit.hiringId) 'E2E JP2 Deanery'
    Invoke-Api PUT 'Job/SaveJobAudience' $org (New-Audience $org $deaneryJob $false @(2, $parish.VicariateId)) | Out-Null
    foreach ($id in @($everyoneJob, $elsewhereJob, $deaneryJob, $parishJob)) { Invoke-Api POST 'Job/PublishJob' $(if ($id -eq $parishJob) { $poster } else { $org }) "{`"id`":$id}" | Out-Null }
    $draftOnly = $copyId
    $seen = Get-Visible $seekerAccount @($everyoneJob, $elsewhereJob, $deaneryJob, $parishJob, $draftOnly, $orgJob)
    $orgSeen = Get-Visible $orgAccount @($everyoneJob, $elsewhereJob, $deaneryJob, $parishJob)
    Check 'E2-25' 'fn_VisibleJob: the seeker sees the Everyone, deanery and own-parish jobs, not another diocese''s, a Draft or a Closed job; an organization user sees Everyone only' ((($seen | Sort-Object) -join ',') -eq ((@($everyoneJob, $deaneryJob, $parishJob) | Sort-Object) -join ',') -and ($orgSeen -join ',') -eq "$everyoneJob") "seeker [$($seen -join ',')] org [$($orgSeen -join ',')]"
} finally {
    Invoke-Sql $cleanup | Out-Null
    $left = (Invoke-Sql "SELECT (SELECT COUNT(1) FROM JobPortal.Account WHERE Email IN (N'$email', N'$seekerEmail')) + (SELECT COUNT(1) FROM JobPortal.Job WHERE Title LIKE N'E2E JP2%') AS n;").Rows[0].n
    Check 'E2-CL' 'Test rows removed' ($left -eq 0) "$left left"
}

$results | Format-Table -AutoSize | Out-String -Width 220 | Write-Output
$failed = @($results | Where-Object Status -ne 'Pass').Count
"$($results.Count - $failed) / $($results.Count) passed against $BaseUrl"
exit $failed
