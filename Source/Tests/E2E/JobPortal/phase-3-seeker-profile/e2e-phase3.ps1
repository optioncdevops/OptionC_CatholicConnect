<#
End-to-end check of Job Portal phase JP3 (seeker profile, résumés, job preferences) against a running JobPortal API and the development database optionccom_parish.

What it proves (cases E3-01 to E3-30 of .claude/phases/JobPortal/phase-3-seeker-profile/TEST.md):
  the seeker actions refuse an anonymous call (401) and a poster (403 "This page is for job seekers."); My Profile answers the account, the badges (hidden until
  shown) and the completeness with the missing codes; each section saves as a whole list with its validator (400) and procedure (422) refusals and reads back in
  the shape the frontend expects; résumés: PDF and DOCX by content, 413 over 5 MB, 415 for a wrong type or a forged extension (any zip or OLE file renamed), 409 at the sixth, rename, set
  default, download named "{name}.{ext}", delete (the newest remaining one becomes the default and the stored file is removed), 404 for another seeker's résumé;
  preferences: the options, the place picker (server-side search), the save, 400 for six places, 422 for a place that does not exist and for Open to Work of a
  minor (read back as off); the completeness reaches 100.
The accounts are created through JobPortal.usp_Account_Manage ActionId 1 exactly as the CFR launch does, and the tokens are signed with the Development key of the
JobPortal settings, as in e2e-phase2.ps1.

Needs: the API running and, in this shell, the connection string in $env:ConnectionStrings__ConnString (never written to a file). Test rows use e-mails at
example.invalid and a skill named "jp3-e2e ..."; they are removed at the end, also after a failure, with any résumé file the test stored.
Usage: powershell -File e2e-phase3.ps1 [-BaseUrl http://localhost:5090]   (through the gateway: -BaseUrl http://localhost:5080/job-portal)
#>
param([string]$BaseUrl = 'http://localhost:5090')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$settings = Get-Content (Join-Path $root 'Source\Backend\src\Services\JobPortal\CatholicConnect.JobPortal.API\appsettings.Development.json') -Raw | ConvertFrom-Json
if (-not $env:ConnectionStrings__ConnString) { throw 'Set $env:ConnectionStrings__ConnString to the development connection string first.' }
$builder = New-Object System.Data.SqlClient.SqlConnectionStringBuilder($env:ConnectionStrings__ConnString)
if ($builder.InitialCatalog -ne 'optionccom_parish') { throw "The connection string points at $($builder.InitialCatalog), not optionccom_parish." }
$resumeFolder = Join-Path $settings.ApplicationFilePath.Doc_BasePath 'Seekers\Resumes'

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
function Invoke-Api([string]$method, [string]$path, [string]$token, [string]$json) {
    $request = New-Object System.Net.Http.HttpRequestMessage((New-Object System.Net.Http.HttpMethod($method)), "$BaseUrl/api/v1/$path")
    if ($json) { $request.Content = New-Object System.Net.Http.StringContent($json, [Text.Encoding]::UTF8, 'application/json') }
    return Read-Answer (Send-Request $request $token)
}
function Send-Resume([string]$token, [string]$fileName, [byte[]]$bytes, [string]$name) {
    $request = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Post, "$BaseUrl/api/v1/Resume/UploadResume")
    $form = New-Object System.Net.Http.MultipartFormDataContent
    $file = New-Object System.Net.Http.ByteArrayContent(, $bytes)
    $file.Headers.ContentType = New-Object System.Net.Http.Headers.MediaTypeHeaderValue('application/octet-stream')
    $form.Add($file, 'file', $fileName)
    if ($name) { $form.Add((New-Object System.Net.Http.StringContent($name)), 'name') }
    $request.Content = $form
    return Read-Answer (Send-Request $request $token)
}
function New-Bytes([byte[]]$head, [int]$length) { $bytes = New-Object byte[] $length; [Array]::Copy($head, $bytes, $head.Length); return ,$bytes }
function New-Zip([string[]]$entries) {
    Add-Type -AssemblyName System.IO.Compression
    $memory = New-Object System.IO.MemoryStream
    $zip = New-Object System.IO.Compression.ZipArchive($memory, [System.IO.Compression.ZipArchiveMode]::Create, $true)
    foreach ($entry in $entries) { $writer = New-Object System.IO.StreamWriter($zip.CreateEntry($entry).Open()); $writer.Write('<x/>'); $writer.Dispose() }
    $zip.Dispose()
    return ,$memory.ToArray()
}

$results = New-Object System.Collections.Generic.List[object]
function Check([string]$id, [string]$case, [bool]$pass, [string]$actual) {
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Status = $(if ($pass) { 'Pass' } else { 'Fail' }); Actual = $actual })
}

$seekerEmail = 'jp3-e2e-seeker@example.invalid'; $otherEmail = 'jp3-e2e-other@example.invalid'; $posterEmail = 'jp3-e2e-poster@example.invalid'
$emails = "N'$seekerEmail', N'$otherEmail', N'$posterEmail'"
$cleanup = @"
DELETE FROM JobPortal.Account WHERE Email IN ($emails);
DELETE s FROM JobPortal.Skill AS s WHERE s.Name LIKE N'jp3-e2e%' AND NOT EXISTS (SELECT 1 FROM JobPortal.JobSkill AS js WHERE js.SkillId = s.Id) AND NOT EXISTS (SELECT 1 FROM JobPortal.ProfileSkill AS ps WHERE ps.SkillId = s.Id);
DELETE FROM dbo.UserDetails WHERE Email IN ($emails);
"@
$pdf = [byte[]][Text.Encoding]::ASCII.GetBytes('%PDF-1.4 jp3 e2e test file')
$docx = New-Zip @('[Content_Types].xml', 'word/document.xml')
$otherZip = New-Zip @('[Content_Types].xml', 'xl/workbook.xml')
$storedFiles = @()
try {
    $old = Invoke-Sql "SELECT r.FileName FROM JobPortal.Resume AS r JOIN JobPortal.Account AS a ON a.Id = r.AccountId WHERE a.Email IN ($emails);"
    foreach ($row in $old.Rows) { Remove-Item (Join-Path $resumeFolder $row.FileName) -ErrorAction SilentlyContinue }
    Invoke-Sql $cleanup | Out-Null
    $parish = (Invoke-Sql 'SELECT TOP (1) p.Id, p.Name, p.DioceseId, p.VicariateId FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0 WHERE p.IsDeleted = 0 AND p.VicariateId IS NOT NULL AND p.MainParishId IS NULL ORDER BY p.Id').Rows[0]
    Invoke-Sql "INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted) VALUES ($($parish.DioceseId), $($parish.Id), N'$seekerEmail', 0x00, N'E2E', N'Seeker', 7, 1, 0, 0), ($($parish.DioceseId), $($parish.Id), N'$otherEmail', 0x00, N'E2E', N'Other', 7, 1, 0, 0), ($($parish.DioceseId), $($parish.Id), N'$posterEmail', 0x00, N'E2E', N'Poster', 1, 1, 0, 0);" | Out-Null
    $seekerAccount = [int](Invoke-Sql "EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'$seekerEmail';").Rows[0].AccountId
    $otherAccount = [int](Invoke-Sql "EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'$otherEmail';").Rows[0].AccountId
    $posterAccount = [int]((Invoke-Sql "EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'$posterEmail';").Rows | Where-Object { $_.PortalRole -eq 3 } | Select-Object -First 1).AccountId
    Invoke-Sql "UPDATE JobPortal.Account SET IsAdult = 1 WHERE Id IN ($seekerAccount, $otherAccount);" | Out-Null
    $seeker = New-Token $seekerAccount; $other = New-Token $otherAccount; $poster = New-Token $posterAccount

    # E3-01 / 02 refusals: anonymous 401, a poster 403 on each controller
    $r = Invoke-Api GET 'Profile/GetMyProfile' $null $null
    Check 'E3-01' 'GetMyProfile without a token is refused' ($r.Status -eq 401) "$($r.Status)"
    $p1 = Invoke-Api GET 'Profile/GetMyProfile' $poster $null; $p2 = Invoke-Api GET 'Resume/GetResumes' $poster $null; $p3 = Invoke-Api PUT 'Preference/SavePreferences' $poster '{"employmentTypeIds":[],"workplaceTypeIds":[],"places":[],"openToWork":false}'
    Check 'E3-02' 'A poster token is refused on Profile, Resume and Preference: 403 "This page is for job seekers."' ($p1.Status -eq 403 -and $p2.Status -eq 403 -and $p3.Status -eq 403 -and $p1.Body.statusMessage -eq 'This page is for job seekers.') "$($p1.Status) / $($p2.Status) / $($p3.Status) $($p1.Body.statusMessage)"

    # E3-03 the empty profile: account, a hidden role badge, completeness 0 with the eight codes
    $r = Invoke-Api GET 'Profile/GetMyProfile' $seeker $null
    $profile = $r.Body.resultData
    $roleBadge = @($profile.badges | Where-Object { $_.kind -eq 3 }) | Select-Object -First 1
    $missing = @($profile.completeness.missing) -join ','
    Check 'E3-03' 'GetMyProfile of a new seeker: the account, a role badge hidden until shown, completeness 0 with the eight missing codes' ($r.Status -eq 200 -and $profile.account.email -eq $seekerEmail -and $profile.account.isAdult -eq $true -and $null -ne $roleBadge -and $roleBadge.isShown -eq $false -and $profile.completeness.percent -eq 0 -and $missing -eq 'headline,about,experience,education,skills,languages,resume,preferences') "$($r.Status) $($profile.account.email) badge [$($roleBadge.label) shown $($roleBadge.isShown)] $($profile.completeness.percent)% [$missing]"

    # E3-04 the options
    $r = Invoke-Api GET 'Profile/GetProfileOptions' $seeker $null
    $opt = $r.Body.resultData
    $activeCount = [int](Invoke-Sql 'SELECT COUNT(1) AS n FROM JobPortal.Skill WHERE IsActive = 1').Rows[0].n
    Check 'E3-04' 'GetProfileOptions: the active skills, the education levels and the four language levels as { id, name }' ($r.Status -eq 200 -and @($opt.skills).Count -eq $activeCount -and @($opt.educationLevels).Count -gt 0 -and @($opt.languageLevels).Count -eq 4 -and (($opt.languageLevels[0].PSObject.Properties.Name -join ',') -eq 'id,name')) "$($r.Status) skills $(@($opt.skills).Count)/$activeCount levels $(@($opt.educationLevels).Count) languages $(@($opt.languageLevels).Count)"

    # E3-05 / 06 summary
    $r = Invoke-Api PUT 'Profile/SaveProfileSummary' $seeker (@{ headline = 'Parish music teacher'; about = "Line one.`nLine two." } | ConvertTo-Json -Compress)
    $read = (Invoke-Api GET 'Profile/GetMyProfile' $seeker $null).Body.resultData
    Check 'E3-05' 'SaveProfileSummary: 200 "Saved successfully."; the headline and the about text (line break kept) read back' ($r.Status -eq 200 -and $r.Body.statusMessage -eq 'Saved successfully.' -and $read.headline -eq 'Parish music teacher' -and $read.about -eq "Line one.`nLine two.") "$($r.Status) $($r.Body.statusMessage) [$($read.headline)]"
    $r = Invoke-Api PUT 'Profile/SaveProfileSummary' $seeker (@{ headline = ('h' * 151) } | ConvertTo-Json -Compress)
    Check 'E3-06' 'SaveProfileSummary with a 151-character headline: 400 with the headline message' ($r.Status -eq 400 -and $r.Body.errors[0].message -eq 'Headline must be at most 150 characters.') "$($r.Status) $($r.Body.errors[0].message)"

    # E3-07 / 08 experience
    $experiences = '{"items":[{"title":"Choir Director","organization":"St. Example Parish","location":"Springfield","startMonth":"2020-01-01","endMonth":"2020-01-01","description":"Led the choir."},{"title":"Organist","organization":"E2E Cathedral","startMonth":"2021-06-01","endMonth":null}]}'
    $r = Invoke-Api PUT 'Profile/SaveExperiences' $seeker $experiences
    $read = (Invoke-Api GET 'Profile/GetMyProfile' $seeker $null).Body.resultData
    $months = @($read.experiences | ForEach-Object { "$($_.startMonth)>$($_.endMonth)" }) -join ' '
    Check 'E3-07' 'SaveExperiences with an end month equal to the start and a current one: 200; both read back with months "yyyy-MM-01"' ($r.Status -eq 200 -and @($read.experiences).Count -eq 2 -and $months -match '2020-01-01' -and $months -match '2021-06-01') "$($r.Status) $(@($read.experiences).Count) [$months]"
    $r = Invoke-Api PUT 'Profile/SaveExperiences' $seeker '{"items":[{"title":"X","organization":"Y","startMonth":"2021-06-01","endMonth":"2021-05-01"}]}'
    $r2 = Invoke-Api PUT 'Profile/SaveExperiences' $seeker '{"items":[{"title":"X","organization":"Y","startMonth":"2021-06-15"}]}'
    Check 'E3-08' 'SaveExperiences with an end before the start, then a mid-month start: 400 each with its message' ($r.Status -eq 400 -and $r.Body.errors[0].message -eq 'End month cannot be before the start month.' -and $r2.Status -eq 400 -and $r2.Body.errors[0].message -eq 'Choose a month (the first day of the month).') "$($r.Status) $($r.Body.errors[0].message) / $($r2.Status) $($r2.Body.errors[0].message)"

    # E3-09 education
    $level = $opt.educationLevels[0]
    $r = Invoke-Api PUT 'Profile/SaveEducation' $seeker "{`"items`":[{`"school`":`"E2E College`",`"qualification`":`"BA`",`"field`":`"Music`",`"educationLevelId`":$($level.id),`"startYear`":2010,`"endYear`":2013}]}"
    $read = (Invoke-Api GET 'Profile/GetMyProfile' $seeker $null).Body.resultData
    $r2 = Invoke-Api PUT 'Profile/SaveEducation' $seeker '{"items":[{"school":"E2E College","educationLevelId":250}]}'
    Check 'E3-09' 'SaveEducation: 200 and the level name read back; an education level that does not exist: 422' ($r.Status -eq 200 -and $read.education[0].educationLevelName -eq $level.name -and $r2.Status -eq 422) "$($r.Status) [$($read.education[0].educationLevelName)] / $($r2.Status) $($r2.Body.statusMessage)"

    # E3-10 certifications
    $r = Invoke-Api PUT 'Profile/SaveCertifications' $seeker '{"items":[{"name":"First Aid","link":"http://example.org/cert"}]}'
    $r2 = Invoke-Api PUT 'Profile/SaveCertifications' $seeker '{"items":[{"name":"First Aid","issuer":"E2E Red Cross","issuedMonth":"2021-03-01","expiresMonth":"2021-03-01","link":"https://example.org/cert"}]}'
    Check 'E3-10' 'SaveCertifications with an http link: 400; with an https link and expiry equal to issue: 200' ($r.Status -eq 400 -and $r.Body.errors[0].message -eq 'Link must be an https address of at most 500 characters.' -and $r2.Status -eq 200) "$($r.Status) $($r.Body.errors[0].message) / $($r2.Status)"

    # E3-11 skills
    Invoke-Sql "INSERT INTO JobPortal.Skill (Name, IsActive) VALUES (N'jp3-e2e unlisted skill', 0);" | Out-Null
    $unlisted = [int](Invoke-Sql "SELECT Id FROM JobPortal.Skill WHERE Name = N'jp3-e2e unlisted skill'").Rows[0].Id
    $skillIds = @($opt.skills | Select-Object -First 3 | ForEach-Object { [int]$_.id })
    $r = Invoke-Api PUT 'Profile/SaveSkills' $seeker (@{ skillIds = $skillIds } | ConvertTo-Json -Compress)
    $r2 = Invoke-Api PUT 'Profile/SaveSkills' $seeker (@{ skillIds = @($skillIds[0], $unlisted) } | ConvertTo-Json -Compress)
    $r3 = Invoke-Api PUT 'Profile/SaveSkills' $seeker (@{ skillIds = @($skillIds[0], $skillIds[0]) } | ConvertTo-Json -Compress)
    $read = (Invoke-Api GET 'Profile/GetMyProfile' $seeker $null).Body.resultData
    Check 'E3-11' 'SaveSkills: three active ids 200 (read back with isActive); an unlisted skill 422; a repeated id 400' ($r.Status -eq 200 -and @($read.skills).Count -eq 3 -and $read.skills[0].isActive -eq $true -and $r2.Status -eq 422 -and $r2.Body.statusMessage -eq 'Some choices are no longer available. Reload the page and try again.' -and $r3.Status -eq 400) "$($r.Status) $(@($read.skills).Count) / $($r2.Status) $($r2.Body.statusMessage) / $($r3.Status)"

    # E3-12 languages
    $r = Invoke-Api PUT 'Profile/SaveLanguages' $seeker '{"items":[{"name":"English","levelId":4},{"name":" english ","levelId":2}]}'
    $r2 = Invoke-Api PUT 'Profile/SaveLanguages' $seeker '{"items":[{"name":"English","levelId":4},{"name":"Tamil","levelId":2}]}'
    $read = (Invoke-Api GET 'Profile/GetMyProfile' $seeker $null).Body.resultData
    Check 'E3-12' 'SaveLanguages with the same language twice: 400; two languages: 200 with the level names' ($r.Status -eq 400 -and $r.Body.errors[0].message -eq 'Each language can be added only once.' -and $r2.Status -eq 200 -and @($read.languages).Count -eq 2 -and $read.languages[0].levelName) "$($r.Status) / $($r2.Status) [$(@($read.languages | ForEach-Object { "$($_.name) $($_.levelName)" }) -join ', ')]"

    # E3-13 badges
    $r = Invoke-Api PUT 'Profile/SaveBadges' $seeker "{`"items`":[{`"kind`":3,`"sourceId`":$($roleBadge.sourceId),`"isShown`":true}]}"
    $read = (Invoke-Api GET 'Profile/GetMyProfile' $seeker $null).Body.resultData
    $shown = @($read.badges | Where-Object { $_.kind -eq 3 -and $_.sourceId -eq $roleBadge.sourceId })[0].isShown
    $r2 = Invoke-Api PUT 'Profile/SaveBadges' $seeker '{"items":[{"kind":1,"sourceId":2147483000,"isShown":true}]}'
    Check 'E3-13' 'SaveBadges shows the role badge (read back shown); a badge the account does not have: 422' ($r.Status -eq 200 -and $shown -eq $true -and $r2.Status -eq 422) "$($r.Status) shown $shown / $($r2.Status) $($r2.Body.statusMessage)"

    # E3-14 to 16 uploads
    $r = Send-Resume $seeker 'My CV.pdf' $pdf $null
    $first = [int]$r.Body.resultData.id
    Check 'E3-14' 'UploadResume of a PDF: 201 { id }; the first résumé is the default' ($r.Status -eq 201 -and $first -gt 0 -and $r.Body.statusMessage -eq 'Saved successfully.') "$($r.Status) id $first $($r.Body.statusMessage)"
    $r = Send-Resume $seeker 'notes.txt' ([byte[]][Text.Encoding]::ASCII.GetBytes('plain text')) $null
    $r2 = Send-Resume $seeker 'forged.docx' $pdf $null
    $r3 = Send-Resume $seeker 'big.pdf' (New-Bytes $pdf (5 * 1024 * 1024 + 1)) $null
    $r4 = Send-Resume $seeker 'sheet.docx' $otherZip $null
    Check 'E3-15' 'UploadResume of a .txt, a PDF named .docx and a workbook zip named .docx: 415; over 5 MB: 413' ($r.Status -eq 415 -and $r2.Status -eq 415 -and $r4.Status -eq 415 -and $r.Body.statusMessage -eq 'A résumé must be a PDF, DOC or DOCX file.' -and $r3.Status -eq 413 -and $r3.Body.statusMessage -eq 'A résumé can be at most 5 MB.') "$($r.Status) / $($r2.Status) / $($r4.Status) / $($r3.Status) $($r3.Body.statusMessage)"
    $r = Send-Resume $seeker 'teaching.docx' $docx 'Teaching CV'
    $second = [int]$r.Body.resultData.id
    $list = @((Invoke-Api GET 'Resume/GetResumes' $seeker $null).Body.resultData)
    $mine = $list | Where-Object { $_.id -eq $first }
    Check 'E3-16' 'A DOCX with a name: 201; GetResumes rows { id, name, fileType, sizeBytes, isDefault, uploadedAt } with the first one default' ($r.Status -eq 201 -and $list.Count -eq 2 -and ((($mine.PSObject.Properties.Name | Sort-Object) -join ',') -eq 'fileType,id,isDefault,name,sizeBytes,uploadedAt') -and $mine.name -eq 'My CV' -and $mine.fileType -eq 'pdf' -and $mine.isDefault -eq $true -and [int]$mine.sizeBytes -eq $pdf.Length -and @($list | Where-Object { $_.id -eq $second })[0].fileType -eq 'docx') "$($r.Status) rows $($list.Count) fields $($mine.PSObject.Properties.Name -join ',')"
    $storedFiles = @(Invoke-Sql "SELECT FileName FROM JobPortal.Resume WHERE AccountId = $seekerAccount" | ForEach-Object { $_.FileName })
    Check 'E3-17' 'The stored files are under Doc_BasePath\Seekers\Resumes with server-chosen names' (@($storedFiles | Where-Object { (Test-Path (Join-Path $resumeFolder $_)) -and $_ -notmatch 'CV' }).Count -eq 2) "$($storedFiles -join ', ')"

    # E3-18 / 19 rename and download
    $r = Invoke-Api PUT 'Resume/RenameResume' $seeker "{`"id`":$first,`"name`":`"Music CV`"}"
    $r2 = Invoke-Api PUT 'Resume/RenameResume' $seeker "{`"id`":$first,`"name`":`"a/b`"}"
    $r3 = Invoke-Api PUT 'Resume/RenameResume' $seeker "{`"id`":$first,`"name`":`"cv\u202Excod.exe`"}"
    Check 'E3-18' 'RenameResume: 200 "Updated successfully."; a name with "/" or a right-to-left override: 400' ($r.Status -eq 200 -and $r.Body.statusMessage -eq 'Updated successfully.' -and $r2.Status -eq 400 -and $r3.Status -eq 400) "$($r.Status) $($r.Body.statusMessage) / $($r2.Status) / $($r3.Status)"
    $request = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Get, "$BaseUrl/api/v1/Resume/GetResumeFile?id=$first")
    $response = Send-Request $request $seeker
    $bytes = $response.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult()
    $disposition = "$($response.Content.Headers.ContentDisposition)"
    Check 'E3-19' 'GetResumeFile: 200, application/pdf, the stored bytes, named "Music CV.pdf"' ([int]$response.StatusCode -eq 200 -and "$($response.Content.Headers.ContentType)" -eq 'application/pdf' -and [Convert]::ToBase64String($bytes) -eq [Convert]::ToBase64String($pdf) -and $disposition -match 'Music CV\.pdf') "$([int]$response.StatusCode) $($response.Content.Headers.ContentType) $($bytes.Length) bytes [$disposition]"

    # E3-20 another seeker cannot read, change or delete the résumé
    $o1 = Invoke-Api GET "Resume/GetResumeFile?id=$first" $other $null; $o2 = Invoke-Api PUT "Resume/SetDefaultResume?id=$second" $other $null; $o3 = Invoke-Api DELETE "Resume/DeleteResume?id=$first" $other $null; $o4 = Invoke-Api PUT 'Resume/RenameResume' $other "{`"id`":$first,`"name`":`"Taken`"}"
    Check 'E3-20' 'Another seeker on the résumé: download, set default, delete and rename answer 404 "Résumé not found."' ($o1.Status -eq 404 -and $o2.Status -eq 404 -and $o3.Status -eq 404 -and $o4.Status -eq 404 -and $o3.Body.statusMessage -eq 'Résumé not found.') "$($o1.Status) / $($o2.Status) / $($o3.Status) / $($o4.Status)"

    # E3-21 the sixth upload
    foreach ($n in 3..5) { Send-Resume $seeker "cv$n.pdf" $pdf $null | Out-Null }
    $r = Send-Resume $seeker 'cv6.pdf' $pdf $null
    $count = [int](Invoke-Sql "SELECT COUNT(1) AS n FROM JobPortal.Resume WHERE AccountId = $seekerAccount").Rows[0].n
    $storedFiles = @(Invoke-Sql "SELECT FileName FROM JobPortal.Resume WHERE AccountId = $seekerAccount" | ForEach-Object { $_.FileName })
    $folderCount = @(Get-ChildItem $resumeFolder | Where-Object { $storedFiles -contains $_.Name }).Count
    Check 'E3-21' 'The sixth upload: 409 with the limit message; five rows and five files kept' ($r.Status -eq 409 -and $r.Body.statusMessage -eq 'You can keep at most 5 résumés. Delete one before you upload another.' -and $count -eq 5 -and $folderCount -eq 5) "$($r.Status) rows $count files $folderCount"

    # E3-22 / 23 set default, delete the default
    $r = Invoke-Api PUT "Resume/SetDefaultResume?id=$second" $seeker $null
    $defaults = @((Invoke-Api GET 'Resume/GetResumes' $seeker $null).Body.resultData | Where-Object { $_.isDefault } | ForEach-Object { $_.id })
    Check 'E3-22' 'SetDefaultResume: 200 "Default résumé updated successfully."; only that résumé is the default' ($r.Status -eq 200 -and $r.Body.statusMessage -eq 'Default résumé updated successfully.' -and ($defaults -join ',') -eq "$second") "$($r.Status) $($r.Body.statusMessage) defaults [$($defaults -join ',')]"
    $secondFile = [string](Invoke-Sql "SELECT FileName FROM JobPortal.Resume WHERE Id = $second").Rows[0].FileName
    $newest = [int](Invoke-Sql "SELECT TOP (1) Id FROM JobPortal.Resume WHERE AccountId = $seekerAccount AND Id <> $second ORDER BY UploadedAt DESC, Id DESC").Rows[0].Id
    $r = Invoke-Api DELETE "Resume/DeleteResume?id=$second" $seeker $null
    $defaults = @((Invoke-Api GET 'Resume/GetResumes' $seeker $null).Body.resultData | Where-Object { $_.isDefault } | ForEach-Object { $_.id })
    Check 'E3-23' 'DeleteResume of the default: 200 "Deleted successfully."; the newest remaining one becomes the default; the stored file is removed' ($r.Status -eq 200 -and $r.Body.statusMessage -eq 'Deleted successfully.' -and ($defaults -join ',') -eq "$newest" -and -not (Test-Path (Join-Path $resumeFolder $secondFile))) "$($r.Status) $($r.Body.statusMessage) default [$($defaults -join ',')] expected $newest"

    # E3-24 to 28 preferences
    $r = Invoke-Api GET 'Preference/GetPreferences' $seeker $null
    $pref = $r.Body.resultData
    Check 'E3-24' 'GetPreferences of a new seeker: empty lists, Open to Work off, adult, the employment and workplace type options' ($r.Status -eq 200 -and @($pref.places).Count -eq 0 -and $pref.openToWork -eq $false -and $pref.isAdult -eq $true -and @($pref.options.employmentTypes).Count -gt 0 -and @($pref.options.workplaceTypes).Count -gt 0) "$($r.Status) places $(@($pref.places).Count) adult $($pref.isAdult) types $(@($pref.options.employmentTypes).Count)/$(@($pref.options.workplaceTypes).Count)"
    $prefix = ([string]$parish.Name).Substring(0, [Math]::Min(4, ([string]$parish.Name).Length))
    $r = Invoke-Api GET "Preference/GetPreferencePlaces?placeKind=3&dioceseId=$($parish.DioceseId)&search=$([Uri]::EscapeDataString($prefix))&pageNumber=1&pageSize=20" $seeker $null
    $rows = @($r.Body.resultData.items)
    $r2 = Invoke-Api GET 'Preference/GetPreferencePlaces?placeKind=0&pageNumber=1&pageSize=20' $seeker $null
    Check 'E3-25' 'GetPreferencePlaces searches parishes of a diocese by name prefix on the server, rows { kind, id, name, parentName }; kind 0: 400' ($r.Status -eq 200 -and [int]$r.Body.resultData.totalCount -ge 1 -and @($rows | Where-Object { $_.id -eq $parish.Id }).Count -eq 1 -and (($rows[0].PSObject.Properties.Name -join ',') -eq 'kind,id,name,parentName') -and $r2.Status -eq 400) "$($r.Status) total $($r.Body.resultData.totalCount) fields $($rows[0].PSObject.Properties.Name -join ',') / $($r2.Status)"
    $body = @{ employmentTypeIds = @([int]$pref.options.employmentTypes[0].id); workplaceTypeIds = @([int]$pref.options.workplaceTypes[0].id); places = @(@{ kind = 1; id = [int]$parish.DioceseId }, @{ kind = 3; id = [int]$parish.Id }); openToWork = $true }
    $r = Invoke-Api PUT 'Preference/SavePreferences' $seeker ($body | ConvertTo-Json -Compress -Depth 4)
    $pref = (Invoke-Api GET 'Preference/GetPreferences' $seeker $null).Body.resultData
    Check 'E3-26' 'SavePreferences: 200 "Saved successfully."; types, two places with names and Open to Work read back' ($r.Status -eq 200 -and $r.Body.statusMessage -eq 'Saved successfully.' -and @($pref.places).Count -eq 2 -and $pref.openToWork -eq $true -and @($pref.places | Where-Object { $_.kind -eq 3 })[0].name -eq $parish.Name -and @($pref.employmentTypeIds).Count -eq 1) "$($r.Status) $($r.Body.statusMessage) places [$(@($pref.places | ForEach-Object { "$($_.kind):$($_.name)" }) -join ', ')] open $($pref.openToWork)"
    $six = @{ employmentTypeIds = @(); workplaceTypeIds = @(); places = @(1..6 | ForEach-Object { @{ kind = 3; id = $_ } }); openToWork = $false }
    $r = Invoke-Api PUT 'Preference/SavePreferences' $seeker ($six | ConvertTo-Json -Compress -Depth 4)
    $r2 = Invoke-Api PUT 'Preference/SavePreferences' $seeker '{"employmentTypeIds":[],"workplaceTypeIds":[],"places":[{"kind":1,"id":2147483000}],"openToWork":false}'
    Check 'E3-27' 'Six places: 400 "You can choose at most 5 places."; a diocese that does not exist: 422' ($r.Status -eq 400 -and $r.Body.errors[0].message -eq 'You can choose at most 5 places.' -and $r2.Status -eq 422 -and $r2.Body.statusMessage -eq 'Choose each diocese, deanery, parish and type from the list once.') "$($r.Status) $($r.Body.errors[0].message) / $($r2.Status) $($r2.Body.statusMessage)"
    Invoke-Sql "UPDATE JobPortal.Account SET IsAdult = 0 WHERE Id = $seekerAccount;" | Out-Null
    $r = Invoke-Api PUT 'Preference/SavePreferences' $seeker ($body | ConvertTo-Json -Compress -Depth 4)
    $pref = (Invoke-Api GET 'Preference/GetPreferences' $seeker $null).Body.resultData
    Check 'E3-28' 'A minor: Open to Work 422 "Open to Work is for people aged 18 or over."; the stored choice reads back as off' ($r.Status -eq 422 -and $r.Body.statusMessage -eq 'Open to Work is for people aged 18 or over.' -and $pref.openToWork -eq $false -and $pref.isAdult -eq $false) "$($r.Status) $($r.Body.statusMessage) open $($pref.openToWork) adult $($pref.isAdult)"
    Invoke-Sql "UPDATE JobPortal.Account SET IsAdult = 1 WHERE Id = $seekerAccount;" | Out-Null

    # E3-29 completeness after every section
    $read = (Invoke-Api GET 'Profile/GetMyProfile' $seeker $null).Body.resultData
    Check 'E3-29' 'GetMyProfile after every section: completeness 100, nothing missing' ($read.completeness.percent -eq 100 -and @($read.completeness.missing).Count -eq 0) "$($read.completeness.percent)% [$(@($read.completeness.missing) -join ',')]"

    # E3-30 emptying a section clears it
    $r = Invoke-Api PUT 'Profile/SaveExperiences' $seeker '{"items":[]}'
    $read = (Invoke-Api GET 'Profile/GetMyProfile' $seeker $null).Body.resultData
    Check 'E3-30' 'SaveExperiences with an empty list clears the section; experience is missing again' ($r.Status -eq 200 -and @($read.experiences).Count -eq 0 -and (@($read.completeness.missing) -join ',') -eq 'experience') "$($r.Status) $(@($read.experiences).Count) [$(@($read.completeness.missing) -join ',')]"

    # delete the remaining résumés through the API (removes the stored files)
    foreach ($row in (Invoke-Sql "SELECT Id FROM JobPortal.Resume WHERE AccountId = $seekerAccount").Rows) { Invoke-Api DELETE "Resume/DeleteResume?id=$($row.Id)" $seeker $null | Out-Null }
} finally {
    $left = Invoke-Sql "SELECT r.FileName FROM JobPortal.Resume AS r JOIN JobPortal.Account AS a ON a.Id = r.AccountId WHERE a.Email IN ($emails);"
    foreach ($row in $left.Rows) { Remove-Item (Join-Path $resumeFolder $row.FileName) -ErrorAction SilentlyContinue }
    Invoke-Sql $cleanup | Out-Null
    $rowsLeft = (Invoke-Sql "SELECT (SELECT COUNT(1) FROM JobPortal.Account WHERE Email IN ($emails)) + (SELECT COUNT(1) FROM JobPortal.Skill WHERE Name LIKE N'jp3-e2e%') AS n;").Rows[0].n
    $filesLeft = @($storedFiles | Where-Object { Test-Path (Join-Path $resumeFolder $_) }).Count
    Check 'E3-CL' 'Test rows and stored résumé files removed' ($rowsLeft -eq 0 -and $filesLeft -eq 0) "$rowsLeft rows, $filesLeft files left"
}

$results | Format-Table -AutoSize | Out-String -Width 260 | Write-Output
$failed = @($results | Where-Object Status -ne 'Pass').Count
"$($results.Count - $failed) / $($results.Count) passed against $BaseUrl"
exit $failed
