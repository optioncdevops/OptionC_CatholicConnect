<#
End-to-end check of Job Portal phase JP7 (Talent Search and invitations) against a running JobPortal API and the development database optionccom_parish.

What it proves (cases E7-01 to E7-CL of .claude/phases/JobPortal/phase-7-talent-search/TEST.md):
  the Talent actions refuse an anonymous call (401) and a Job Seeker (403), the Invitation actions a Poster (403); the filters of a Diocese and of a Parish
  Poster; the search lists only the Open to Work adults in reach (never a minor or Open to Work off), with each filter (keywords, a place, a skill, a wanted
  employment type), the reach tag (Lives Here / Would Work Here), the contract names, a place a Parish Poster may not choose (422) and page size 51 (400); the
  profile with the contract names and no "email" anywhere in the body, and one 404 "Profile not found." for every hidden person; the invite form (reasons 0 and
  3, then 1); the invite 201, again 409, a job the person cannot see 409, a hidden person 404, the 3-per-person-per-unit limit 422, a body over 16 KB; the
  kind-10 notice and its sentence; My Invitations (read marks); Not Interested with the block (the unit no longer finds or opens the person), Blocked
  Employers, Unblock; the withdraw (the unread notice gone, the person no longer sees it); Sent Invitations with the shown statuses (Pending, Applied, Not
  Interested, Withdrawn, Closed).
Accounts are created through JobPortal.usp_Account_Manage ActionId 1 as the CFR launch does: a Diocese Poster (parish-site role 1 without a parish) of diocese
D1, a Parish Poster of a parish P2 of another diocese D2, an Organization Poster; seekers with a parish-site row: "home" lives in P1 (D1), "would" lives in P2
and would work in P1, "minor" (IsAdult 0) and "off" (Open to Work off) live in P1, "stale" lives in P1 with IsAdult 1 but a parish record (Parish.Member of a test
family) that says 10 years old: the TalentPool of 757 lists it, the live check of every shown row (758) must hide it. Open to Work, the headline, a skill, a wanted type and the Places I Would
Work are written in SQL (the JP3 pages are not under test here). Tokens are signed with the Development key of the JobPortal settings (as e2e-phase6.ps1);
the jobs are posted through the Job API.

Needs: the API running and, in this shell, the connection string in $env:ConnectionStrings__ConnString (never written to a file). Test rows use e-mails at
example.invalid and jobs titled "E2E JP7 ..."; they are removed at the end, also after a failure (notices, views, blocks and invitations first: they do not
cascade from the posters and the jobs).
Usage: powershell -File e2e-phase7.ps1 [-BaseUrl http://localhost:5090]   (through the gateway: -BaseUrl http://localhost:5080/job-portal)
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
    } catch { throw "$($_.Exception.Message) SQL: $($sql.Substring(0, [Math]::Min(400, $sql.Length)))" } finally { $connection.Close() }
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
    return @{ Status = [int]$response.StatusCode; Body = $body; Text = $text }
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
# Creates (or refreshes) the Job Portal account of a parish-site user, as the CFR launch does, and answers its id and role.
function New-Account([string]$email) {
    $row = (Invoke-Sql "EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'$email';").Rows | Select-Object -First 1
    return @{ Id = [int]$row.AccountId; Role = [int]$row.PortalRole }
}
# Creates (or refreshes) the organization Poster account of an e-mail, as the CFR launch does, and answers its id.
function New-OrgPoster([string]$email, [int]$sourceId, [int]$orgId) {
    $json = '[{"SourceId":' + $sourceId + ',"FirstName":"Olga","LastName":"Poster","RoleId":2,"OrganizationId":' + $orgId + ',"OrganizationName":"E2E JP7 Org ' + $orgId + '","IsAdult":true}]'
    return [int]((Invoke-Sql "EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'$email', @OrganizationUsers = N'$json';").Rows | Where-Object { $_.PortalRole -eq 4 } | Select-Object -First 1).AccountId
}
# Saves a job of the Diocese Poster with one audience place (0 Everyone, 1 a diocese) and publishes it now; answers its id.
function New-OpenJob([string]$title, [int]$placeKind, [int]$placeId) {
    $job = [ordered]@{ hiringKind = [int]$dpUnit.hiringKind; hiringId = [int]$dpUnit.hiringId; title = $title; categoryId = [int]$options.categories[0].id; employmentTypeId = [int]$options.employmentTypes[0].id
        openings = 1; aboutRole = '<p>Serves the diocese.</p>'; workplaceTypeId = [int]$options.workplaceTypes[0].id; location = 'E2E Town'; closingDate = $closing
        applyMethod = 1; applyUrl = $null; resumeMode = 2; coverLetterMode = 2; skillIds = @([int]$options.skills[0].id); languages = @('English'); requirements = @('A clean record') }
    $saved = Invoke-Api POST 'Job/SaveJob' $dp (ConvertTo-Body $job)
    $id = [int]$saved.Body.resultData
    if ($id -le 0) { throw "The job $title could not be saved: $($saved.Status) $($saved.Body.statusMessage) $(ConvertTo-Body $saved.Body.errors)" }
    $r = Invoke-Api PUT 'Job/SaveJobAudience' $dp (ConvertTo-Body ([ordered]@{ jobId = $id; openToMovers = $false; places = @([ordered]@{ placeKind = $placeKind; placeId = $placeId }) ; groups = @(); version = (Get-AudienceVersion $dp $id) }))
    if ($r.Status -ne 200) { throw "The audience of $title could not be saved: $($r.Status) $($r.Body.statusMessage)" }
    $r = Invoke-Api POST 'Job/PublishJob' $dp "{`"id`":$id}"
    if ($r.Status -ne 200) { throw "$title could not be published: $($r.Status) $($r.Body.statusMessage)" }
    return $id
}
# The ids of a Talent Search page of the test people (the keyword Zqjpseven isolates them from other rows of the shared database).
function Get-Found($answer) { (@(@($answer.Body.resultData.items) | ForEach-Object { [int]$_.id }) | Sort-Object) -join ',' }
function Get-Notices10([string]$token) { @(@((Invoke-Api GET 'Notice/GetNotices?pageSize=50' $token $null).Body.resultData.items) | Where-Object { $_.kind -eq 10 }) }

$emails = "N'jp7-e2e-dp@example.invalid', N'jp7-e2e-pp@example.invalid', N'jp7-e2e-op@example.invalid', N'jp7-e2e-home@example.invalid', N'jp7-e2e-would@example.invalid', N'jp7-e2e-minor@example.invalid', N'jp7-e2e-off@example.invalid', N'jp7-e2e-stale@example.invalid'"
$accountsSql = "DECLARE @Accounts TABLE (Id int); INSERT INTO @Accounts SELECT Id FROM JobPortal.Account WHERE Email IN ($emails);"
$jobsSql = "DECLARE @Jobs TABLE (Id int); INSERT INTO @Jobs SELECT j.Id FROM @Accounts AS a JOIN JobPortal.Job AS j ON j.CreatedBy = a.Id;"
# Notice.AccountId / JobId, Invitation.InvitedBy / JobId and TalentView.PosterAccountId do not cascade (718, 750): they go first
$cleanup = @"
$accountsSql
$jobsSql
-- every statement seeks by the test ids (the shared database can hold another session's uncommitted rows; a scan would wait on them)
DELETE n FROM @Accounts AS a JOIN JobPortal.Notice AS n ON n.AccountId = a.Id;
DELETE n FROM @Jobs AS j JOIN JobPortal.Notice AS n ON n.JobId = j.Id;
DELETE v FROM @Accounts AS a JOIN JobPortal.TalentView AS v ON v.PosterAccountId = a.Id;
DELETE v FROM @Accounts AS a JOIN JobPortal.TalentView AS v ON v.SeekerAccountId = a.Id;
DELETE b FROM @Accounts AS a JOIN JobPortal.InvitationBlock AS b ON b.SeekerAccountId = a.Id;
DELETE i FROM @Accounts AS a JOIN JobPortal.Invitation AS i ON i.InvitedBy = a.Id;
DELETE i FROM @Accounts AS a JOIN JobPortal.Invitation AS i ON i.SeekerAccountId = a.Id;
DELETE x FROM @Accounts AS a JOIN JobPortal.ExternalApply AS x ON x.AccountId = a.Id;
DELETE x FROM @Jobs AS j JOIN JobPortal.ExternalApply AS x ON x.JobId = j.Id;
DELETE p FROM @Accounts AS a JOIN JobPortal.Application AS p ON p.AccountId = a.Id;
DELETE p FROM @Jobs AS j JOIN JobPortal.Application AS p ON p.JobId = j.Id;
DELETE s FROM @Jobs AS j JOIN JobPortal.SavedJob AS s ON s.JobId = j.Id;
DELETE v FROM @Jobs AS j JOIN JobPortal.JobView AS v ON v.JobId = j.Id;
DELETE h FROM @Jobs AS j JOIN JobPortal.JobAudienceHistory AS h ON h.JobId = j.Id;
DELETE x FROM @Jobs AS j JOIN JobPortal.JobAudience AS x ON x.JobId = j.Id;
DELETE x FROM @Jobs AS j JOIN JobPortal.JobSkill AS x ON x.JobId = j.Id;
DELETE x FROM @Jobs AS j JOIN JobPortal.JobLanguage AS x ON x.JobId = j.Id;
DELETE x FROM @Jobs AS j JOIN JobPortal.JobRequirement AS x ON x.JobId = j.Id;
DELETE x FROM @Jobs AS j JOIN JobPortal.Job AS x ON x.Id = j.Id;
DELETE x FROM @Accounts AS a JOIN JobPortal.ProfileSkill AS x ON x.AccountId = a.Id;
DELETE x FROM @Accounts AS a JOIN JobPortal.Profile AS x ON x.AccountId = a.Id;
DELETE x FROM @Accounts AS a JOIN JobPortal.PreferencePlace AS x ON x.AccountId = a.Id;
DELETE x FROM @Accounts AS a JOIN JobPortal.PreferenceEmploymentType AS x ON x.AccountId = a.Id;
DELETE x FROM @Accounts AS a JOIN JobPortal.Preference AS x ON x.AccountId = a.Id;
DELETE x FROM @Accounts AS a JOIN JobPortal.Account AS x ON x.Id = a.Id;
DELETE m FROM dbo.UserDetails AS u JOIN Parish.Member AS m ON m.UserId = u.Id WHERE u.Email = N'jp7-e2e-stale@example.invalid';
DELETE FROM Parish.Family WHERE Code = N'JP7E2E' AND Email = N'jp7-e2e-family@example.invalid';
DELETE FROM dbo.UserDetails WHERE Email IN ($emails);
"@

try {
    Invoke-Sql $cleanup | Out-Null
    $p1 = (Invoke-Sql 'SELECT TOP (1) p.Id, p.DioceseId FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0 WHERE p.IsDeleted = 0 AND p.VicariateId IS NOT NULL AND p.MainParishId IS NULL ORDER BY p.Id').Rows[0]
    $p2 = (Invoke-Sql "SELECT TOP (1) p.Id, p.DioceseId, p.VicariateId FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0 WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL AND p.DioceseId <> $($p1.DioceseId) ORDER BY CASE WHEN p.VicariateId IS NULL THEN 1 ELSE 0 END, p.Id").Rows[0]
    $ownKinds = if ($p2.VicariateId -is [DBNull]) { '1,3' } else { '1,2,3' }
    $d1 = [int]$p1.DioceseId; $d2 = [int]$p2.DioceseId
    Invoke-Sql @"
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted)
VALUES ($d1, NULL, N'jp7-e2e-dp@example.invalid', 0x00, N'Dan', N'Diocese', 1, 1, 0, 0),
       ($d2, $($p2.Id), N'jp7-e2e-pp@example.invalid', 0x00, N'Pam', N'Parish', 1, 1, 0, 0),
       ($d1, $($p1.Id), N'jp7-e2e-home@example.invalid', 0x00, N'Hana', N'Zqjpseven Home', 7, 1, 0, 0),
       ($d2, $($p2.Id), N'jp7-e2e-would@example.invalid', 0x00, N'Wes', N'Zqjpseven Would', 7, 1, 0, 0),
       ($d1, $($p1.Id), N'jp7-e2e-minor@example.invalid', 0x00, N'Mia', N'Zqjpseven Minor', 7, 1, 0, 0),
       ($d1, $($p1.Id), N'jp7-e2e-off@example.invalid', 0x00, N'Otto', N'Zqjpseven Off', 7, 1, 0, 0),
       ($d1, $($p1.Id), N'jp7-e2e-stale@example.invalid', 0x00, N'Sven', N'Zqjpseven Stale', 7, 1, 0, 0);
"@ | Out-Null
    $dpAcc = New-Account 'jp7-e2e-dp@example.invalid'; $ppAcc = New-Account 'jp7-e2e-pp@example.invalid'
    $opId = New-OrgPoster 'jp7-e2e-op@example.invalid' -910701 990781
    $hId = (New-Account 'jp7-e2e-home@example.invalid').Id; $wId = (New-Account 'jp7-e2e-would@example.invalid').Id
    $mId = (New-Account 'jp7-e2e-minor@example.invalid').Id; $fId = (New-Account 'jp7-e2e-off@example.invalid').Id; $sId = (New-Account 'jp7-e2e-stale@example.invalid').Id
    if ($dpAcc.Role -ne 2 -or $ppAcc.Role -ne 3) { throw "The posters have roles $($dpAcc.Role) and $($ppAcc.Role), not 2 (diocese) and 3 (parish)." }
    $skillA = [int](Invoke-Sql 'SELECT TOP (1) Id FROM JobPortal.Skill WHERE IsActive = 1 ORDER BY Id').Rows[0].Id
    Invoke-Sql @"
UPDATE JobPortal.Account SET IsAdult = CASE WHEN Id = $mId THEN 0 ELSE 1 END WHERE Id IN ($hId, $wId, $mId, $fId, $sId);
INSERT INTO JobPortal.Preference (AccountId, OpenToWork) VALUES ($hId, 1), ($wId, 1), ($mId, 1), ($fId, 0), ($sId, 1);
-- "stale": the account says adult (as at its last sign-in) but the parish record now says 10 years old; the pool lists it, the live check must drop it
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, IsActive, IsDeleted)
SELECT TOP (1) $($p1.Id), N'JP7E2E', N'JP7 E2E Family', N'0000000000', N'jp7-e2e-family@example.invalid', N'Test Street', N'Test City', N'00000', f.CountryId, 1, 0 FROM Parish.Family AS f;
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, IsActive, IsArchived, IsDeleted)
SELECT TOP (1) $($p1.Id), (SELECT Id FROM Parish.Family WHERE Code = N'JP7E2E' AND Email = N'jp7-e2e-family@example.invalid'), (SELECT Id FROM dbo.UserDetails WHERE Email = N'jp7-e2e-stale@example.invalid'),
       N'JP7E2E1', N'Sven', N'Stale', DATEADD(YEAR, -10, CAST(SYSUTCDATETIME() AS date)), m.Gender, m.EthnicityId, m.RelationshipTypeId, N'0000000000', m.BloodGroupId, 1, 0, 0 FROM Parish.Member AS m;
INSERT INTO JobPortal.Profile (AccountId, Headline, About) VALUES ($hId, N'Zqjpseven organist and choir lead', N'About Hana.'), ($wId, N'Zqjpseven sacristan', N'About Wes.');
INSERT INTO JobPortal.ProfileSkill (AccountId, SkillId, SortOrder) VALUES ($hId, $skillA, 1);
INSERT INTO JobPortal.PreferenceEmploymentType (AccountId, EmploymentTypeId) VALUES ($hId, 1);
INSERT INTO JobPortal.PreferencePlace (AccountId, PlaceKind, PlaceId) VALUES ($wId, 3, $($p1.Id));
"@ | Out-Null
    $dp = New-Token $dpAcc.Id; $pp = New-Token $ppAcc.Id; $op = New-Token $opId
    $sHome = New-Token $hId; $sWould = New-Token $wId
    $options = (Invoke-Api GET 'Job/GetJobOptions' $dp $null).Body.resultData
    $dpUnit = @($options.hiringUnits)[0]
    $closing = (Get-Date).ToUniversalTime().AddDays(30).ToString('yyyy-MM-dd')
    $j1 = New-OpenJob 'E2E JP7 Organist' 0 0
    $j2 = New-OpenJob 'E2E JP7 Far Sexton' 1 $d2
    $j3 = New-OpenJob 'E2E JP7 Cantor' 0 0
    $j4 = New-OpenJob 'E2E JP7 Bookkeeper' 0 0
    $j5 = New-OpenJob 'E2E JP7 Gardener' 0 0
    $hiringName = [string](Invoke-Sql "SELECT HiringName FROM JobPortal.Job WHERE Id = $j1").Rows[0].HiringName

    # E7-01 the role checks
    $c = @((Invoke-Api GET 'Talent/SearchTalent' $null $null), (Invoke-Api GET 'Talent/SearchTalent' $sHome $null), (Invoke-Api GET "Talent/GetTalentProfile?id=$wId" $sHome $null),
           (Invoke-Api POST 'Talent/InviteToApply' $sHome "{`"seekerId`":$wId,`"jobId`":$j1}"), (Invoke-Api GET 'Invitation/GetMyInvitations' $dp $null), (Invoke-Api PUT 'Invitation/DeclineInvitation' $dp '{"id":1}'),
           (Invoke-Api GET 'Invitation/GetMyInvitations' $null $null))
    Check 'E7-01' 'Anonymous 401; a Job Seeker 403 on Talent; a Poster 403 on Invitation' ((Get-Status $c) -eq '401,403,403,403,403,403,401') (Get-Status $c)

    # E7-02 the filters and the search
    $fd = (Invoke-Api GET 'Talent/GetTalentFilters' $dp $null).Body.resultData; $fp = (Invoke-Api GET 'Talent/GetTalentFilters' $pp $null).Body.resultData
    $pass = (Test-Names $fd 'anyPlace,ownPlaces,skills,employmentTypes,workplaceTypes') -and $fd.anyPlace -eq $true -and @($fd.ownPlaces).Count -eq 0 -and @($fd.skills).Count -gt 0 -and $fp.anyPlace -eq $false -and (Test-Names @($fp.ownPlaces)[0] 'kind,id,name') -and (@($fp.ownPlaces | ForEach-Object { $_.kind }) -join ',') -eq $ownKinds
    Check 'E7-02a' 'GetTalentFilters: a Diocese Poster anyPlace true, no own places; a Parish Poster anyPlace false and its diocese, deanery (when it has one), parish { kind, id, name }' $pass "[$(Get-Names $fd)] $($fd.anyPlace) $(@($fd.ownPlaces).Count) / $($fp.anyPlace) $((@($fp.ownPlaces | ForEach-Object { $_.kind })) -join ',')"

    $all = Invoke-Api GET 'Talent/SearchTalent?search=Zqjpseven&pageSize=50' $dp $null
    $rowHome = @($all.Body.resultData.items) | Where-Object { $_.id -eq $hId }
    $expected = (@($hId, $wId) | Sort-Object) -join ','
    $pass = $all.Status -eq 200 -and (Get-Found $all) -eq $expected -and [int]$all.Body.resultData.totalCount -eq 2 -and (Test-Names $rowHome 'id,firstName,lastName,headline,placeName,reach,matchedSkills,skills,employmentTypeNames,workplaceTypeNames,verifiedCount,profileUpdatedAt,invitedCount') -and $rowHome.reach -eq 1 -and @($rowHome.skills).Count -eq 1 -and @($rowHome.employmentTypeNames).Count -eq 1 -and @($rowHome.workplaceTypeNames).Count -eq 0 -and $rowHome.invitedCount -eq 0 -and $all.Text -notmatch '(?i)email'
    $inPool = [int](Invoke-Sql "SELECT COUNT(1) AS n FROM JobPortal.TalentPool WHERE AccountId = $sId AND IsSeekerOk = 1 AND OpenToWork = 1").Rows[0].n
    $pass = $pass -and $inPool -eq 1
    Check 'E7-02b' 'SearchTalent (Diocese Poster, keywords): only the two Open to Work adults (no minor, no Open to Work off, and not the stale-adult minor the pool still lists: the live check of the page drops it and the total); the row names of the contract; no e-mail' $pass "$($all.Status) [$(Get-Found $all)] total $($all.Body.resultData.totalCount) [$(Get-Names $rowHome)]"

    $byPlace = Invoke-Api GET "Talent/SearchTalent?search=Zqjpseven&placeKind=1&placeId=$d1" $dp $null
    $rWould = @($byPlace.Body.resultData.items) | Where-Object { $_.id -eq $wId }; $rHome = @($byPlace.Body.resultData.items) | Where-Object { $_.id -eq $hId }
    $bySkill = Invoke-Api GET "Talent/SearchTalent?search=Zqjpseven&skillIds=$skillA" $dp $null
    $byType = Invoke-Api GET 'Talent/SearchTalent?search=Zqjpseven&employmentTypeIds=2&employmentTypeIds=3' $dp $null
    $byName = Invoke-Api GET 'Talent/SearchTalent?search=sacristan&sortBy=3' $dp $null
    $ppAll = Invoke-Api GET 'Talent/SearchTalent?search=Zqjpseven' $pp $null
    $ppBad = Invoke-Api GET "Talent/SearchTalent?placeKind=1&placeId=$d1" $pp $null
    $big = Invoke-Api GET 'Talent/SearchTalent?pageSize=51' $dp $null
    $pass = (Get-Found $byPlace) -eq $expected -and $rHome.reach -eq 1 -and $rWould.reach -eq 2 -and (Get-Found $bySkill) -eq "$hId" -and @($bySkill.Body.resultData.items)[0].matchedSkills -eq 1 -and (Get-Found $byType) -eq "$wId" -and (Get-Found $byName) -eq "$wId" -and (Get-Found $ppAll) -eq "$wId" -and $ppBad.Status -eq 422 -and $ppBad.Body.statusMessage -eq 'Some filters are not valid. Check them and try again.' -and $big.Status -eq 400
    Check 'E7-02c' 'Filters: diocese D1 (Lives Here 1 / Would Work Here 2); a skill (matchedSkills 1); a wanted type (no preference matches any); the headline; the Parish Poster of D2 reaches only "would"; its D1 filter 422; page size 51 400' $pass "[$(Get-Found $byPlace)] $($rHome.reach)/$($rWould.reach) [$(Get-Found $bySkill)] [$(Get-Found $byType)] [$(Get-Found $byName)] [$(Get-Found $ppAll)] $($ppBad.Status) $($big.Status)"

    # E7-03 the profile and the hidden people
    $prof = Invoke-Api GET "Talent/GetTalentProfile?id=$hId" $dp $null
    $pr = $prof.Body.resultData
    $pass = $prof.Status -eq 200 -and (Test-Names $pr 'id,reach,profileUpdatedAt,profile,preferences,invitations') -and (Test-Names $pr.profile 'firstName,lastName,dioceseName,vicariateName,parishName,organizationName,headline,about,experiences,education,certifications,skills,languages,badges') -and $pr.profile.headline -like 'Zqjpseven organist*' -and (Test-Names $pr.preferences 'employmentTypes,workplaceTypes,places') -and @($pr.preferences.employmentTypes)[0] -is [string] -and $prof.Text -notmatch '(?i)email' -and $prof.Text -notmatch '(?i)resume|dateOfBirth|sourceId'
    Check 'E7-03a' 'GetTalentProfile: the contract names; the profile keys of the snapshot without e-mail; preferences as names; no e-mail, résumé, birth date or source id in the body' $pass "$($prof.Status) [$(Get-Names $pr)] [$(Get-Names $pr.profile)]"
    $hidden = @((Invoke-Api GET "Talent/GetTalentProfile?id=$hId" $pp $null), (Invoke-Api GET "Talent/GetTalentProfile?id=$mId" $dp $null), (Invoke-Api GET "Talent/GetTalentProfile?id=$fId" $dp $null), (Invoke-Api GET "Talent/GetTalentProfile?id=$sId" $dp $null),
                (Invoke-Api GET "Talent/GetTalentProfile?id=$($dpAcc.Id)" $dp $null), (Invoke-Api GET 'Talent/GetTalentProfile?id=2147483000' $dp $null), (Invoke-Api GET "Talent/GetInviteJobs?seekerId=$mId" $dp $null),
                (Invoke-Api POST 'Talent/InviteToApply' $dp "{`"seekerId`":$fId,`"jobId`":$j1}"))
    Check 'E7-03b' 'Every hidden person (out of reach, a minor, a stale-adult minor, Open to Work off, a Poster, no such id) answers 404 "Profile not found." on the profile, the invite form and the invite' ((Get-Status $hidden) -eq '404,404,404,404,404,404,404,404' -and @($hidden | Where-Object { $_.Body.statusMessage -ne 'Profile not found.' }).Count -eq 0) (Get-Status $hidden)

    # E7-04 the invite form and the invite
    $form = Invoke-Api GET "Talent/GetInviteJobs?seekerId=$hId&search=E2E%20JP7&pageSize=50" $dp $null
    $fj1 = @($form.Body.resultData.page.items) | Where-Object { $_.jobId -eq $j1 }; $fj2 = @($form.Body.resultData.page.items) | Where-Object { $_.jobId -eq $j2 }
    $pass = $form.Status -eq 200 -and (Test-Names $form.Body.resultData 'seekerName,page') -and $form.Body.resultData.seekerName -like 'Hana*' -and (Test-Names $fj1 'jobId,title,hiringName,closingDate,canInvite,reason') -and $fj1.canInvite -eq $true -and $fj1.reason -eq 0 -and $fj2.canInvite -eq $false -and $fj2.reason -eq 3 -and [int]$form.Body.resultData.page.totalCount -eq 5
    Check 'E7-04a' 'GetInviteJobs { seekerName, page }: the 5 Open jobs; the Everyone job can be chosen (0), the D2-only job cannot (3 cannot see this job)' $pass "$($form.Status) [$(Get-Names $form.Body.resultData)] [$(Get-Names $fj1)] $($fj1.reason)/$($fj2.reason) total $($form.Body.resultData.page.totalCount)"

    $inv = Invoke-Api POST 'Talent/InviteToApply' $dp (ConvertTo-Body ([ordered]@{ seekerId = $hId; jobId = $j1; message = "We would love you at the organ.`nPlease apply." }))
    $inv1 = [int]$inv.Body.resultData.id
    $again = Invoke-Api POST 'Talent/InviteToApply' $op "{`"seekerId`":$hId,`"jobId`":$j1}"
    $twice = Invoke-Api POST 'Talent/InviteToApply' $dp "{`"seekerId`":$hId,`"jobId`":$j1,`"message`":null}"
    $cannot = Invoke-Api POST 'Talent/InviteToApply' $dp "{`"seekerId`":$hId,`"jobId`":$j2}"
    $notJob = Invoke-Api POST 'Talent/InviteToApply' $op "{`"seekerId`":$hId,`"jobId`":$j3}"
    $form2 = @((Invoke-Api GET "Talent/GetInviteJobs?seekerId=$hId&search=Organist" $dp $null).Body.resultData.page.items)[0]
    $pass = $inv.Status -eq 201 -and $inv.Body.statusMessage -eq 'Invitation sent.' -and (Test-Names $inv.Body.resultData 'id') -and $inv1 -gt 0 -and $twice.Status -eq 409 -and $twice.Body.statusMessage -eq 'This person has already been invited to this job.' -and $cannot.Status -eq 409 -and $cannot.Body.statusMessage -eq 'This person cannot see this job. Change who can see it, then invite them.' -and $notJob.Status -eq 404 -and $notJob.Body.statusMessage -eq 'Job not found.' -and $form2.reason -eq 1
    Check 'E7-04b' 'InviteToApply 201 "Invitation sent." { id }; again 409; a job the person cannot see 409; another unit''s job 404 "Job not found."; the form then says 1 already invited' $pass "$($inv.Status) $($inv.Body.statusMessage) / $($twice.Status) / $($cannot.Status) / $($notJob.Status) $($notJob.Body.statusMessage) / $($form2.reason) (OP $($again.Status))"

    $w = @(); foreach ($j in @($j1, $j3, $j4, $j5)) { $w += Invoke-Api POST 'Talent/InviteToApply' $dp "{`"seekerId`":$wId,`"jobId`":$j}" }
    $note = Invoke-Api POST 'Talent/InviteToApply' $dp ("{`"seekerId`":$wId,`"jobId`":$j5,`"message`":`"" + ('m' * 501) + "`"}")
    $fmt = Invoke-Api POST 'Talent/InviteToApply' $dp "{`"seekerId`":$wId,`"jobId`":$j5,`"message`":`"Hi \u202Ethere`"}"
    try { $huge = Invoke-Api POST 'Talent/InviteToApply' $dp ("{`"seekerId`":$wId,`"jobId`":$j5,`"message`":`"" + ('m' * 20000) + "`"}") } catch { $huge = @{ Status = -1; Body = $null } }
    $pass = (Get-Status $w) -eq '201,201,201,422' -and $w[3].Body.statusMessage -eq 'You can invite this person to at most 3 jobs in 30 days.' -and $note.Status -eq 400 -and $fmt.Status -eq 400 -and @(400, 413, -1) -contains $huge.Status
    Check 'E7-04c' 'Three invitations of one person from one unit 201, the fourth 422 (3 in 30 days); a note of 501 characters 400; a note with a right-to-left override (U+202E) 400; a body of 20 KB refused (413 / 400 / closed)' $pass "$(Get-Status $w) [$($w[3].Body.statusMessage)] $($note.Status) $($fmt.Status) $($huge.Status)"
    $wouldInv = @{}; foreach ($row in (Invoke-Sql "SELECT Id, JobId FROM JobPortal.Invitation WHERE SeekerAccountId = $wId").Rows) { $wouldInv[[int]$row.JobId] = [int]$row.Id }

    # E7-05 the notice of kind 10 and My Invitations
    $n10 = @(Get-Notices10 $sHome)
    $mine = Invoke-Api GET 'Invitation/GetMyInvitations?pendingOnly=true' $sHome $null
    $mrow = @($mine.Body.resultData.items)[0]
    $read10 = @(Get-Notices10 $sHome)
    $pass = $n10.Count -eq 1 -and $n10[0].text -eq "$hiringName invited you to apply for E2E JP7 Organist." -and $n10[0].isRead -eq $false -and [int]$n10[0].jobId -eq $j1 -and $mine.Status -eq 200 -and [int]$mine.Body.resultData.totalCount -eq 1 -and (Test-Names $mrow 'id,jobId,jobTitle,hiringName,employerKind,employerId,employerName,message,sentAt,status,canViewJob,canAnswer') -and $mrow.status -eq 1 -and $mrow.canViewJob -eq $true -and $mrow.canAnswer -eq $true -and $mrow.message -like 'We would love*' -and $mrow.employerKind -eq 1 -and $read10[0].isRead -eq $true
    Check 'E7-05' 'Notice kind 10 "{hiring} invited you to apply for {job}." with jobId; GetMyInvitations: the contract names, Pending, View Job and Answer allowed; the notice read after it' $pass "$($n10.Count) [$($n10[0].text)] / $($mine.Status) [$(Get-Names $mrow)] $($mrow.status) $($mrow.canViewJob) $($mrow.canAnswer) / read $($read10[0].isRead)"

    # E7-06 Not Interested with the block, Blocked Employers, Unblock
    $dec = Invoke-Api PUT 'Invitation/DeclineInvitation' $sHome "{`"id`":$inv1,`"blockEmployer`":true}"
    $dec2 = Invoke-Api PUT 'Invitation/DeclineInvitation' $sHome "{`"id`":$inv1,`"blockEmployer`":false}"
    $other = Invoke-Api PUT 'Invitation/DeclineInvitation' $sWould "{`"id`":$inv1,`"blockEmployer`":false}"
    $gone = Invoke-Api GET 'Talent/SearchTalent?search=Zqjpseven' $dp $null
    $gone404 = Invoke-Api GET "Talent/GetTalentProfile?id=$hId" $dp $null
    $blocks = Invoke-Api GET 'Invitation/GetBlockedEmployers' $sHome $null
    $brow = @($blocks.Body.resultData.items)[0]
    $unb = Invoke-Api PUT 'Invitation/UnblockEmployer' $sHome (ConvertTo-Body ([ordered]@{ employerKind = [int]$brow.employerKind; employerId = [int]$brow.employerId }))
    $unb2 = Invoke-Api PUT 'Invitation/UnblockEmployer' $sHome (ConvertTo-Body ([ordered]@{ employerKind = [int]$brow.employerKind; employerId = [int]$brow.employerId }))
    $back = Invoke-Api GET 'Talent/SearchTalent?search=Zqjpseven' $dp $null
    $pass = $dec.Status -eq 200 -and $dec.Body.statusMessage -eq 'Invitation declined. This employer cannot invite you again.' -and $dec2.Status -eq 409 -and $dec2.Body.statusMessage -eq 'This invitation can no longer be changed.' -and $other.Status -eq 404 -and $other.Body.statusMessage -eq 'Invitation not found.' -and (Get-Found $gone) -eq "$wId" -and $gone404.Status -eq 404 -and $gone404.Body.statusMessage -eq 'Profile not found.' -and (Test-Names $brow 'employerKind,employerId,employerName,blockedAt') -and $brow.employerKind -eq 1 -and [int]$brow.employerId -eq $d1 -and $unb.Status -eq 200 -and $unb.Body.statusMessage -eq 'This employer can invite you again.' -and $unb2.Status -eq 404 -and $unb2.Body.statusMessage -eq 'Employer not found.' -and (Get-Found $back) -eq $expected
    Check 'E7-06' 'Not Interested with the block 200; again 409; another person 404; the unit no longer finds or opens the person (404); Blocked Employers { employerKind, employerId, employerName, blockedAt }; Unblock 200, again 404; found again' $pass "$($dec.Status) $($dec.Body.statusMessage) / $($dec2.Status) / $($other.Status) / [$(Get-Found $gone)] $($gone404.Status) / [$(Get-Names $brow)] / $($unb.Status) $($unb2.Status) / [$(Get-Found $back)]"

    # E7-07 the withdraw: the unread notice gone, the person no longer sees it; again 409; another unit 404
    $n3before = @(Get-Notices10 $sWould | Where-Object { [int]$_.jobId -eq $j3 }).Count
    $wd = Invoke-Api PUT "Talent/WithdrawInvitation?id=$($wouldInv[$j3])" $dp $null
    $wd2 = Invoke-Api PUT "Talent/WithdrawInvitation?id=$($wouldInv[$j3])" $dp $null
    $wdOther = Invoke-Api PUT "Talent/WithdrawInvitation?id=$($wouldInv[$j4])" $pp $null
    $n3after = @(Get-Notices10 $sWould | Where-Object { [int]$_.jobId -eq $j3 }).Count
    $wl = Invoke-Api GET 'Invitation/GetMyInvitations?pendingOnly=false' $sWould $null
    $pass = $n3before -eq 1 -and $wd.Status -eq 200 -and $wd.Body.statusMessage -eq 'Invitation withdrawn.' -and $wd2.Status -eq 409 -and $wdOther.Status -eq 404 -and $wdOther.Body.statusMessage -eq 'Invitation not found.' -and $n3after -eq 0 -and [int]$wl.Body.resultData.totalCount -eq 2 -and @(@($wl.Body.resultData.items) | Where-Object { $_.jobId -eq $j3 }).Count -eq 0
    Check 'E7-07' 'WithdrawInvitation 200 "Invitation withdrawn."; the unread notice deleted; My Invitations (all) no longer lists it; again 409; another unit 404 "Invitation not found."' $pass "$n3before->$n3after $($wd.Status) $($wd.Body.statusMessage) $($wd2.Status) $($wdOther.Status) total $($wl.Body.resultData.totalCount)"

    # E7-08 Sent Invitations and the shown statuses: Applied ("I applied" on J4), Closed (J1 closed), Withdrawn (J3), Not Interested (home J1)
    Invoke-Sql "INSERT INTO JobPortal.ExternalApply (AccountId, JobId, FirstClickAt, LastClickAt, ClickCount, AppliedAt) VALUES ($wId, $j4, SYSUTCDATETIME(), SYSUTCDATETIME(), 1, SYSUTCDATETIME());" | Out-Null
    $close = Invoke-Api POST 'Job/CloseJob' $dp "{`"id`":$j1}"
    $sent = Invoke-Api GET 'Talent/GetSentInvitations?pageSize=50&sortBy=2' $dp $null
    $rows = @(@($sent.Body.resultData.items) | Where-Object { $_.jobTitle -like 'E2E JP7*' })
    $st = @{}; foreach ($r in $rows) { $st["$($r.seekerId):$($r.jobId)"] = $r }
    $onlyApplied = Invoke-Api GET 'Talent/GetSentInvitations?status=2' $dp $null
    $byJob = Invoke-Api GET "Talent/GetSentInvitations?jobId=$j3" $dp $null
    $byName = Invoke-Api GET 'Talent/GetSentInvitations?search=would&sortBy=3' $dp $null
    $pass = $sent.Status -eq 200 -and $rows.Count -eq 4 -and (Test-Names $rows[0] 'id,jobId,jobTitle,seekerId,seekerName,sentAt,sentByName,status,answeredAt,canWithdraw') -and $st["$($hId):$j1"].status -eq 3 -and $st["$($hId):$j1"].answeredAt -and $st["$($wId):$j1"].status -eq 5 -and $st["$($wId):$j1"].canWithdraw -eq $true -and $st["$($wId):$j3"].status -eq 4 -and $st["$($wId):$j4"].status -eq 2 -and $st["$($wId):$j4"].canWithdraw -eq $false -and (Get-Found $onlyApplied) -eq "$($wouldInv[$j4])" -and [int]$byJob.Body.resultData.totalCount -eq 1 -and [int]$byName.Body.resultData.totalCount -eq 3 -and $close.Status -eq 200
    Check 'E7-08' 'GetSentInvitations: the contract names; Not Interested 3 (answeredAt), Closed 5 (can withdraw), Withdrawn 4, Applied 2 (cannot withdraw); the status, job and name filters' $pass "$($sent.Status) $($rows.Count) [$(Get-Names $rows[0])] $($st["$($hId):$j1"].status) $($st["$($wId):$j1"].status) $($st["$($wId):$j3"].status) $($st["$($wId):$j4"].status) / [$(Get-Found $onlyApplied)] $($byJob.Body.resultData.totalCount) $($byName.Body.resultData.totalCount)"

    # E7-09 the profile shows the unit's invitations with the shown statuses; the seeker's list after the close: the J1 invitation Closed, no View Job, no answer
    $pw = (Invoke-Api GET "Talent/GetTalentProfile?id=$wId" $dp $null).Body.resultData
    $mw = @((Invoke-Api GET 'Invitation/GetMyInvitations?pendingOnly=false' $sWould $null).Body.resultData.items)
    $mj1 = $mw | Where-Object { $_.jobId -eq $j1 }
    $pass = @($pw.invitations).Count -eq 3 -and (Test-Names @($pw.invitations)[0] 'id,jobId,jobTitle,status,sentAt') -and (@($pw.invitations | ForEach-Object { $_.status } | Sort-Object) -join ',') -eq '2,4,5' -and $mj1.status -eq 5 -and $mj1.canViewJob -eq $false -and $mj1.canAnswer -eq $false
    Check 'E7-09' 'GetTalentProfile invitations { id, jobId, jobTitle, status, sentAt } with the shown statuses (Applied, Withdrawn, Closed); My Invitations: the closed job without View Job or Answer' $pass "$(@($pw.invitations).Count) [$((@($pw.invitations | ForEach-Object { $_.status })) -join ',')] $($mj1.status) $($mj1.canViewJob) $($mj1.canAnswer)"

    # E7-10 (scripts 759 to 761) a Pending invitation of a person who stops being listed shows Closed with no answer, and its notice stays out of the mail digest;
    # a search page past the first 1,000 rows is refused
    $i5 = Invoke-Api POST 'Talent/InviteToApply' $dp "{`"seekerId`":$hId,`"jobId`":$j5}"
    Invoke-Sql "UPDATE JobPortal.Preference SET OpenToWork = 0, UpdatedAt = SYSUTCDATETIME() WHERE AccountId = $hId;" | Out-Null
    $hm = @(@((Invoke-Api GET 'Invitation/GetMyInvitations?pendingOnly=false' $sHome $null).Body.resultData.items) | Where-Object { $_.jobId -eq $j5 })[0]
    $hs = @(@((Invoke-Api GET "Talent/GetSentInvitations?jobId=$j5" $dp $null).Body.resultData.items) | Where-Object { $_.seekerId -eq $hId })[0]
    $stamped = [int](Invoke-Sql "SELECT COUNT(1) AS n FROM JobPortal.Notice WHERE AccountId = $hId AND Kind = 10 AND JobId = $j5 AND MailedAt IS NOT NULL").Rows[0].n
    $deep = Invoke-Api GET 'Talent/SearchTalent?pageNumber=51&pageSize=20' $dp $null
    $pass = $i5.Status -eq 201 -and $hm.status -eq 5 -and $hm.canAnswer -eq $false -and $hs.status -eq 5 -and $hs.canWithdraw -eq $true -and $stamped -eq 1 -and $deep.Status -eq 422 -and $deep.Body.statusMessage -eq 'Only the first 1,000 results can be shown. Add a filter or keywords to narrow the search.'
    Check 'E7-10' 'Open to Work off after an invite: My Invitations and Sent Invitations show it Closed (5), no answer, still withdrawable; its notice stamped out of the digest; page 51 of 20 refused 422' $pass "$($i5.Status) $($hm.status) $($hm.canAnswer) $($hs.status) $($hs.canWithdraw) stamped $stamped / $($deep.Status) $($deep.Body.statusMessage)"
} finally {
    Invoke-Sql $cleanup | Out-Null
    $rowsLeft = (Invoke-Sql "SELECT (SELECT COUNT(1) FROM JobPortal.Account WHERE Email IN ($emails)) + (SELECT COUNT(1) FROM JobPortal.Job AS j WHERE j.Id IN ($((@(0) + @(@($j1, $j2, $j3, $j4, $j5) | Where-Object { $_ })) -join ', '))) + (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email IN ($emails)) + (SELECT COUNT(1) FROM Parish.Family WHERE Code = N'JP7E2E' AND Email = N'jp7-e2e-family@example.invalid') AS n;").Rows[0].n
    Check 'E7-CL' 'Test rows removed (accounts, jobs, invitations, blocks, views, notices)' ($rowsLeft -eq 0) "$rowsLeft rows left"
}

$results | Format-Table -AutoSize | Out-String -Width 260 | Write-Output
$results | Where-Object Status -ne 'Pass' | ForEach-Object { "$($_.Id) actual: $($_.Actual)" }
$failed = @($results | Where-Object Status -ne 'Pass').Count
"$($results.Count - $failed) / $($results.Count) passed against $BaseUrl"
exit $failed
