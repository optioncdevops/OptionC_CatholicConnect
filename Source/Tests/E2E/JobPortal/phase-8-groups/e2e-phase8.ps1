<#
End-to-end check of Job Portal phase JP8 (groups, the "Who" of a job's audience) against a running JobPortal API and the development database optionccom_parish.

What it proves (cases E8-01 to E8-CL of .claude/phases/JobPortal/phase-8-groups/TEST.md):
  E8-01 SaveJobAudience with a role kind (Staff), a ministry body and a congregation; GetJobAudience answers groups { groupKind, groupId, name, parentName } and
        groupKinds { groupKind, name, hasChoices }; E8-02 the group picker GetAudienceGroups: { items, totalCount } of { groupKind, groupId, name, parentName },
        a Diocese and an Organization Poster any live diocese, a Parish Poster its own diocese only (whatever dioceseId it sends), a congregation found by its
        abbreviation, a role kind 422; E8-03 PublishJob 422 (-11) after the test ministry is made inactive, DuplicateJob copies every group (778), a stale save of the copy 409, publish 200 when live again;
        E8-04 a non-member gets 404 "Job not found." on the job page, cover, description file, save, apply form, apply and external link, does not find the job
        in Find Jobs and gets 404 on the employer page of a unit whose only job is group-limited; a member gets the job with limitedToGroups true (false on a
        job without groups) and the employer; E8-05 the invite form answers reason 4 (canInvite false) for a member and a non-member alike, InviteToApply 409;
        E8-06 groups missing 400 "Choose the groups, or none.", 21 groups, a repeated group, a kind 0 400, picker page size 51 400, a body over 16 KB 413.
Accounts are created through JobPortal.usp_Account_Manage ActionId 1 as the CFR launch does: a Diocese Poster (role 1 without a parish) of diocese D1, a Parish
Poster (role 1) of a parish P2 of another diocese D2, an Organization Poster; seekers with a parish-site row in P1 (D1): "member" (role 7 Staff, member of the
test ministry body) and "outsider" (role 35 Seminarian, in no group), both Open to Work. The test ministry bodies (one in D1, one in D2) and congregation
(present in D1) are fictional rows written in SQL. Tokens are signed with the Development key of the JobPortal settings (as e2e-phase7.ps1).

Needs: the API running and, in this shell, the connection string in $env:ConnectionStrings__ConnString (never written to a file). Test rows use e-mails at
example.invalid, jobs titled "E2E JP8 ...", ministries and a congregation named "E2E JP8 ..."; they are removed at the end, also after a failure (group rows,
notices, invitations and the audience before the jobs; memberships, presences and religious bodies before the users).
Usage: powershell -File e2e-phase8.ps1 [-BaseUrl http://localhost:5090]   (through the gateway: -BaseUrl http://localhost:5080/job-portal)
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
# Sends a multipart form of text fields (the apply).
function Send-Form([string]$path, [string]$token, [System.Collections.IDictionary]$fields) {
    $form = New-Object System.Net.Http.MultipartFormDataContent
    foreach ($key in $fields.Keys) { $form.Add((New-Object System.Net.Http.StringContent([string]$fields[$key])), $key) }
    $request = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Post, "$BaseUrl/api/v1/$path")
    $request.Content = $form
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
    $json = '[{"SourceId":' + $sourceId + ',"FirstName":"Olga","LastName":"Poster","RoleId":2,"OrganizationId":' + $orgId + ',"OrganizationName":"E2E JP8 Org ' + $orgId + '","IsAdult":true}]'
    return [int]((Invoke-Sql "EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'$email', @OrganizationUsers = N'$json';").Rows | Where-Object { $_.PortalRole -eq 4 } | Select-Object -First 1).AccountId
}
# The audience body: Everyone (or no place) and the groups given as pairs of kind and id.
function New-AudienceBody([string]$token, [int]$jobId, [bool]$everyone, [object[]]$pairs) {
    $groups = New-Object System.Collections.ArrayList
    for ($i = 0; $i -lt $pairs.Count; $i += 2) { [void]$groups.Add([ordered]@{ groupKind = [int]$pairs[$i]; groupId = [int]$pairs[$i + 1] }) }
    $places = New-Object System.Collections.ArrayList
    if ($everyone) { [void]$places.Add([ordered]@{ placeKind = 0; placeId = 0 }) }
    return ConvertTo-Body ([ordered]@{ jobId = $jobId; openToMovers = $false; places = $places; groups = $groups; version = (Get-AudienceVersion $token $jobId) })
}
# Saves a Draft of a poster (its first hiring unit) and answers its id.
function New-Draft([string]$token, [string]$title) {
    $opts = (Invoke-Api GET 'Job/GetJobOptions' $token $null).Body.resultData
    $unit = @($opts.hiringUnits)[0]
    $job = [ordered]@{ hiringKind = [int]$unit.hiringKind; hiringId = [int]$unit.hiringId; title = $title; categoryId = [int]$opts.categories[0].id; employmentTypeId = [int]$opts.employmentTypes[0].id
        openings = 1; aboutRole = '<p>Serves the diocese.</p>'; workplaceTypeId = [int]$opts.workplaceTypes[0].id; location = 'E2E Town'; closingDate = $closing
        applyMethod = 1; applyUrl = $null; resumeMode = 2; coverLetterMode = 2; skillIds = @(); languages = @(); requirements = @() }
    $saved = Invoke-Api POST 'Job/SaveJob' $token (ConvertTo-Body $job)
    $id = [int]$saved.Body.resultData
    if ($id -le 0) { throw "The job $title could not be saved: $($saved.Status) $($saved.Body.statusMessage) $(ConvertTo-Body $saved.Body.errors)" }
    return $id
}

$emails = "N'jp8-e2e-dp@example.invalid', N'jp8-e2e-pp@example.invalid', N'jp8-e2e-op@example.invalid', N'jp8-e2e-member@example.invalid', N'jp8-e2e-outsider@example.invalid'"
$accountsSql = "DECLARE @Accounts TABLE (Id int); INSERT INTO @Accounts SELECT Id FROM JobPortal.Account WHERE Email IN ($emails);"
$jobsSql = "DECLARE @Jobs TABLE (Id int); INSERT INTO @Jobs SELECT j.Id FROM @Accounts AS a JOIN JobPortal.Job AS j ON j.CreatedBy = a.Id;"
$cleanup = @"
$accountsSql
$jobsSql
DELETE n FROM @Accounts AS a JOIN JobPortal.Notice AS n ON n.AccountId = a.Id;
DELETE n FROM @Jobs AS j JOIN JobPortal.Notice AS n ON n.JobId = j.Id;
DELETE v FROM @Accounts AS a JOIN JobPortal.TalentView AS v ON v.PosterAccountId = a.Id;
DELETE v FROM @Accounts AS a JOIN JobPortal.TalentView AS v ON v.SeekerAccountId = a.Id;
DELETE i FROM @Accounts AS a JOIN JobPortal.Invitation AS i ON i.InvitedBy = a.Id;
DELETE i FROM @Accounts AS a JOIN JobPortal.Invitation AS i ON i.SeekerAccountId = a.Id;
DELETE x FROM @Accounts AS a JOIN JobPortal.ExternalApply AS x ON x.AccountId = a.Id;
DELETE p FROM @Accounts AS a JOIN JobPortal.Application AS p ON p.AccountId = a.Id;
DELETE s FROM @Jobs AS j JOIN JobPortal.SavedJob AS s ON s.JobId = j.Id;
DELETE v FROM @Jobs AS j JOIN JobPortal.JobView AS v ON v.JobId = j.Id;
DELETE g FROM @Jobs AS j JOIN JobPortal.JobAudienceGroup AS g ON g.JobId = j.Id;
DELETE h FROM @Jobs AS j JOIN JobPortal.JobAudienceHistory AS h ON h.JobId = j.Id;
DELETE x FROM @Jobs AS j JOIN JobPortal.JobAudience AS x ON x.JobId = j.Id;
DELETE x FROM @Jobs AS j JOIN JobPortal.JobSkill AS x ON x.JobId = j.Id;
DELETE x FROM @Jobs AS j JOIN JobPortal.JobLanguage AS x ON x.JobId = j.Id;
DELETE x FROM @Jobs AS j JOIN JobPortal.JobRequirement AS x ON x.JobId = j.Id;
DELETE x FROM @Jobs AS j JOIN JobPortal.Job AS x ON x.Id = j.Id;
DELETE x FROM @Accounts AS a JOIN JobPortal.PreferencePlace AS x ON x.AccountId = a.Id;
DELETE x FROM @Accounts AS a JOIN JobPortal.PreferenceEmploymentType AS x ON x.AccountId = a.Id;
DELETE x FROM @Accounts AS a JOIN JobPortal.Preference AS x ON x.AccountId = a.Id;
DELETE x FROM @Accounts AS a JOIN JobPortal.Account AS x ON x.Id = a.Id;
DELETE mm FROM Diocese.MinistryMember AS mm JOIN Diocese.Ministry AS mi ON mi.Id = mm.MinistryId WHERE mi.Name LIKE N'E2E JP8 %';
DELETE FROM Diocese.Ministry WHERE Name LIKE N'E2E JP8 %';
DELETE cm FROM dbo.CongregationMember AS cm JOIN dbo.CongregationPresence AS cp ON cp.Id = cm.PresenceId JOIN dbo.Congregation AS c ON c.Id = cp.CongregationId WHERE c.Name LIKE N'E2E JP8 %';
DELETE cp FROM dbo.CongregationPresence AS cp JOIN dbo.Congregation AS c ON c.Id = cp.CongregationId WHERE c.Name LIKE N'E2E JP8 %';
DELETE FROM dbo.Congregation WHERE Name LIKE N'E2E JP8 %';
DELETE FROM dbo.UserDetails WHERE Email IN ($emails);
"@

$jobs = @()
try {
    Invoke-Sql $cleanup | Out-Null
    $p1 = (Invoke-Sql 'SELECT TOP (1) p.Id, p.DioceseId, d.Name AS DioceseName FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0 WHERE p.IsDeleted = 0 AND p.VicariateId IS NOT NULL AND p.MainParishId IS NULL ORDER BY p.Id').Rows[0]
    $p2 = (Invoke-Sql "SELECT TOP (1) p.Id, p.DioceseId FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0 WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL AND p.DioceseId <> $($p1.DioceseId) ORDER BY p.Id").Rows[0]
    $d1 = [int]$p1.DioceseId; $d2 = [int]$p2.DioceseId
    Invoke-Sql @"
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted)
VALUES ($d1, NULL, N'jp8-e2e-dp@example.invalid', 0x00, N'Dan', N'Diocese', 1, 1, 0, 0),
       ($d2, $($p2.Id), N'jp8-e2e-pp@example.invalid', 0x00, N'Pam', N'Parish', 1, 1, 0, 0),
       ($d1, $($p1.Id), N'jp8-e2e-member@example.invalid', 0x00, N'Mo', N'Member', 7, 1, 0, 0),
       ($d1, $($p1.Id), N'jp8-e2e-outsider@example.invalid', 0x00, N'Oz', N'Outsider', 35, 1, 0, 0);
INSERT INTO Diocese.Ministry (DioceseId, Kind, Name, EstablishedOn, IsActive, IsDeleted)
VALUES ($d1, 2, N'E2E JP8 Youth Council', '2020-01-01', 1, 0), ($d2, 3, N'E2E JP8 Far Commission', '2020-01-01', 1, 0);
INSERT INTO dbo.Congregation (CongregationType, Name, Abbreviation, CanonicalRight, InstituteForm, IsActive, IsDeleted) VALUES (1, N'E2E JP8 Sisters', N'EJPS', 1, 1, 1, 0);
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, Status, IsDeleted) SELECT $d1, Id, 1, 0 FROM dbo.Congregation WHERE Name = N'E2E JP8 Sisters' AND IsDeleted = 0;
INSERT INTO Diocese.MinistryMember (MinistryId, UserId, ManagementRoleId, DateFrom, Status, IsDeleted)
SELECT mi.Id, u.Id, (SELECT TOP (1) Id FROM dbo.ManagementRole ORDER BY Id), '2024-01-01', 1, 0
FROM Diocese.Ministry AS mi JOIN dbo.UserDetails AS u ON u.Email = N'jp8-e2e-member@example.invalid' WHERE mi.Name = N'E2E JP8 Youth Council';
"@ | Out-Null
    $m1 = [int](Invoke-Sql "SELECT Id FROM Diocese.Ministry WHERE Name = N'E2E JP8 Youth Council'").Rows[0].Id
    $m2 = [int](Invoke-Sql "SELECT Id FROM Diocese.Ministry WHERE Name = N'E2E JP8 Far Commission'").Rows[0].Id
    $c1 = [int](Invoke-Sql "SELECT Id FROM dbo.Congregation WHERE Name = N'E2E JP8 Sisters' AND IsDeleted = 0").Rows[0].Id
    $dpAcc = New-Account 'jp8-e2e-dp@example.invalid'; $ppAcc = New-Account 'jp8-e2e-pp@example.invalid'
    $opId = New-OrgPoster 'jp8-e2e-op@example.invalid' -910801 990881
    $memberId = (New-Account 'jp8-e2e-member@example.invalid').Id; $outsiderId = (New-Account 'jp8-e2e-outsider@example.invalid').Id
    if ($dpAcc.Role -ne 2 -or $ppAcc.Role -ne 3) { throw "The posters have roles $($dpAcc.Role) and $($ppAcc.Role), not 2 (diocese) and 3 (parish)." }
    Invoke-Sql "INSERT INTO JobPortal.Preference (AccountId, OpenToWork) VALUES ($memberId, 1), ($outsiderId, 1);" | Out-Null
    $dp = New-Token $dpAcc.Id; $pp = New-Token $ppAcc.Id; $op = New-Token $opId
    $member = New-Token $memberId; $outsider = New-Token $outsiderId
    $closing = (Get-Date).ToUniversalTime().AddDays(30).ToString('yyyy-MM-dd')

    # E8-01 save the groups and read them back
    $jobG = New-Draft $dp 'E2E JP8 Limited Sacristan'; $jobs += $jobG
    $r = Invoke-Api PUT 'Job/SaveJobAudience' $dp (New-AudienceBody $dp $jobG $true @(3, 0, 4, $m1, 5, $c1))
    $a = (Invoke-Api GET "Job/GetJobAudience?id=$jobG" $dp $null).Body.resultData
    $g = @($a.groups); $k = @($a.groupKinds)
    $pass = $r.Status -eq 200 -and $r.Body.statusMessage -eq 'Updated successfully.' -and (Test-Names $a 'jobId,openToMovers,anyPlace,version,places,groups,groupKinds') -and $g.Count -eq 3 -and (Test-Names $g[0] 'groupKind,groupId,name,parentName') `
        -and $g[0].groupKind -eq 3 -and $g[0].groupId -eq 0 -and $g[0].name -eq 'Staff' -and $null -eq $g[0].parentName `
        -and $g[1].groupKind -eq 4 -and $g[1].groupId -eq $m1 -and $g[1].name -eq 'E2E JP8 Youth Council' -and $g[1].parentName -eq "Council, $($p1.DioceseName)" `
        -and $g[2].groupKind -eq 5 -and $g[2].groupId -eq $c1 -and $g[2].name -eq 'E2E JP8 Sisters' -and $g[2].parentName -eq 'EJPS' `
        -and $k.Count -eq 5 -and (Test-Names $k[0] 'groupKind,name,hasChoices') -and (@($k | ForEach-Object { "$($_.groupKind):$($_.name):$($_.hasChoices)" }) -join '|') -eq '1:Clergy:False|2:Religious:False|3:Staff:False|4:Ministry Body:True|5:Congregation:True'
    Check 'E8-01' 'SaveJobAudience with Staff, a ministry body and a congregation: 200 "Updated successfully."; GetJobAudience groups { groupKind, groupId, name, parentName } in the kinds'' order (role kind: the kind''s name, no parent; "Council, {diocese}"; the abbreviation) and the five groupKinds { groupKind, name, hasChoices }' $pass "$($r.Status) $($r.Body.statusMessage) [$(Get-Names $a)] $(@($g | ForEach-Object { "$($_.groupKind):$($_.groupId):$($_.name):$($_.parentName)" }) -join ' | ') / $(@($k | ForEach-Object { "$($_.groupKind):$($_.name):$($_.hasChoices)" }) -join '|')"

    # E8-02 the group picker
    $pd = Invoke-Api GET 'Job/GetAudienceGroups?groupKind=4&search=E2E%20JP8&pageNumber=1&pageSize=20&sortBy=Name' $dp $null
    $pdd = Invoke-Api GET "Job/GetAudienceGroups?groupKind=4&search=E2E%20JP8&dioceseId=$d2&pageSize=20" $dp $null
    $ppr = Invoke-Api GET 'Job/GetAudienceGroups?groupKind=4&search=E2E%20JP8&pageSize=20' $pp $null
    $ppx = Invoke-Api GET "Job/GetAudienceGroups?groupKind=4&search=E2E%20JP8&dioceseId=$d1&pageSize=20" $pp $null
    $oc = Invoke-Api GET 'Job/GetAudienceGroups?groupKind=5&search=EJP&pageSize=20' $op $null
    $role = Invoke-Api GET 'Job/GetAudienceGroups?groupKind=1&pageSize=20' $dp $null
    $first = @($pd.Body.resultData.items)[0]
    $pass = $pd.Status -eq 200 -and (Test-Names $pd.Body.resultData 'items,totalCount,pageNumber,pageSize,totalPages') -and [int]$pd.Body.resultData.totalCount -eq 2 -and (Test-Names $first 'groupKind,groupId,name,parentName') `
        -and (@($pd.Body.resultData.items | ForEach-Object { $_.name }) -join '|') -eq 'E2E JP8 Far Commission|E2E JP8 Youth Council' `
        -and (@($pdd.Body.resultData.items | ForEach-Object { $_.groupId }) -join ',') -eq "$m2" -and (@($ppr.Body.resultData.items | ForEach-Object { $_.groupId }) -join ',') -eq "$m2" `
        -and [int]$ppx.Body.resultData.totalCount -eq 0 -and (@($oc.Body.resultData.items | ForEach-Object { $_.groupId }) -join ',') -eq "$c1" -and @($oc.Body.resultData.items)[0].parentName -eq 'EJPS' `
        -and $role.Status -eq 422 -and $role.Body.statusMessage -eq 'Some groups cannot be chosen for this job.'
    Check 'E8-02' 'GetAudienceGroups: { items, totalCount } by name; a Diocese Poster any live diocese (2, the dioceseId filter 1); a Parish Poster of D2 its own diocese only (dioceseId D1 sent: none); an Organization Poster finds the congregation by its abbreviation; a role kind 422' $pass "$($pd.Status) total $($pd.Body.resultData.totalCount) [$(Get-Names $first)] [$(@($pd.Body.resultData.items | ForEach-Object { $_.name }) -join '|')] dio [$(@($pdd.Body.resultData.items | ForEach-Object { $_.groupId }) -join ',')] pp [$(@($ppr.Body.resultData.items | ForEach-Object { $_.groupId }) -join ',')] ppD1 $($ppx.Body.resultData.totalCount) op [$(@($oc.Body.resultData.items | ForEach-Object { $_.groupId }) -join ',')] role $($role.Status) $($role.Body.statusMessage)"

    # E8-03 publish -11 when the ministry is no longer live; Duplicate copies every group unchanged (script 778); a stale save of the copy 409; publish when live again
    Invoke-Sql "UPDATE Diocese.Ministry SET IsActive = 0 WHERE Id = $m1;" | Out-Null
    $pub = Invoke-Api POST 'Job/PublishJob' $dp "{`"id`":$jobG}"
    $dup = Invoke-Api POST 'Job/DuplicateJob' $dp "{`"id`":$jobG}"
    $copy = [int]$dup.Body.resultData; if ($copy -gt 0) { $jobs += $copy }
    $copyGroups = (@((Invoke-Api GET "Job/GetJobAudience?id=$copy" $dp $null).Body.resultData.groups | ForEach-Object { "$($_.groupKind):$($_.groupId)" }) -join ',')
    $stale = Invoke-Api PUT 'Job/SaveJobAudience' $dp (ConvertTo-Body ([ordered]@{ jobId = $copy; openToMovers = $false; places = @(); groups = @(); version = (Get-AudienceVersion $dp $copy) - 1 }))
    $copyAfter = (@((Invoke-Api GET "Job/GetJobAudience?id=$copy" $dp $null).Body.resultData.groups | ForEach-Object { "$($_.groupKind):$($_.groupId)" }) -join ',')
    Invoke-Sql "UPDATE Diocese.Ministry SET IsActive = 1 WHERE Id = $m1;" | Out-Null
    $pub2 = Invoke-Api POST 'Job/PublishJob' $dp "{`"id`":$jobG}"
    $pass = $pub.Status -eq 422 -and $pub.Body.statusMessage -eq 'Some groups this job is shown to can no longer be chosen. Change who can see it, then try again.' -and $copy -gt 0 -and $copyGroups -eq "3:0,4:$m1,5:$c1" -and $stale.Status -eq 409 -and $stale.Body.statusMessage -eq 'Who can see this job was changed by someone else. Reload, then try again.' -and $copyAfter -eq $copyGroups -and $pub2.Status -eq 200
    Check 'E8-03' 'PublishJob with an inactive stored ministry: 422 "Some groups this job is shown to can no longer be chosen. Change who can see it, then try again."; DuplicateJob copies every group (Staff, the ministry, the congregation); a save of the copy with a stale version 409 "Who can see this job was changed by someone else. Reload, then try again." and its groups unchanged; publish 200 when the ministry is live again' $pass "$($pub.Status) $($pub.Body.statusMessage) / copy $copy [$copyGroups] / stale $($stale.Status) $($stale.Body.statusMessage) [$copyAfter] / $($pub2.Status)"

    # E8-04 a non-member and a member (jobG: Everyone + Staff, ministry, congregation; the member is Staff and in the ministry); the organization's only job is limited
    $jobN = New-Draft $dp 'E2E JP8 Open Organist'; $jobs += $jobN
    Invoke-Api PUT 'Job/SaveJobAudience' $dp (New-AudienceBody $dp $jobN $true @()) | Out-Null
    Invoke-Api POST 'Job/PublishJob' $dp "{`"id`":$jobN}" | Out-Null
    $jobO = New-Draft $op 'E2E JP8 Org Limited Clerk'; $jobs += $jobO
    Invoke-Api PUT 'Job/SaveJobAudience' $op (New-AudienceBody $op $jobO $true @(3, 0)) | Out-Null
    $pubO = Invoke-Api POST 'Job/PublishJob' $op "{`"id`":$jobO}"
    $h = @(
        (Invoke-Api GET "JobSearch/GetJobDetail?id=$jobG" $outsider $null),
        (Invoke-Api GET "JobSearch/GetJobCover?id=$jobG" $outsider $null),
        (Invoke-Api GET "JobSearch/GetJobDescriptionFile?id=$jobG" $outsider $null),
        (Invoke-Api PUT "SavedJob/SaveJob?jobId=$jobG" $outsider $null),
        (Invoke-Api GET "Application/GetApplyForm?jobId=$jobG" $outsider $null),
        (Send-Form 'Application/Apply' $outsider ([ordered]@{ jobId = $jobG; coverLetter = 'Hello' })),
        (Invoke-Api POST "Application/OpenExternalLink?jobId=$jobG" $outsider $null))
    $find = Invoke-Api GET 'JobSearch/FindJobs?search=E2E%20JP8&pageSize=50' $outsider $null
    $emp = Invoke-Api GET "JobSearch/GetEmployer?unitKind=3&unitId=990881" $outsider $null
    $pass = $pubO.Status -eq 200 -and @($h | Where-Object { $_.Status -eq 404 -and $_.Body.statusMessage -eq 'Job not found.' }).Count -eq 7 `
        -and (@($find.Body.resultData.items | ForEach-Object { [int]$_.id }) -join ',') -eq "$jobN" -and [int]$find.Body.resultData.totalCount -eq 1 -and $emp.Status -eq 404
    Check 'E8-04a' 'A non-member: job page, cover, description file, save, apply form, apply, external link all 404 "Job not found."; Find Jobs lists only the job without groups (total 1); the employer whose only job is group-limited 404' $pass "$(@($h | ForEach-Object { "$($_.Status)" }) -join ',') find [$(@($find.Body.resultData.items | ForEach-Object { $_.id }) -join ',')] total $($find.Body.resultData.totalCount) employer $($emp.Status) / org publish $($pubO.Status)"
    $dm = Invoke-Api GET "JobSearch/GetJobDetail?id=$jobG" $member $null
    $dn = Invoke-Api GET "JobSearch/GetJobDetail?id=$jobN" $member $null
    $fm = Invoke-Api GET 'JobSearch/FindJobs?search=E2E%20JP8&pageSize=50' $member $null
    $em = Invoke-Api GET "JobSearch/GetEmployer?unitKind=3&unitId=990881" $member $null
    $sv = Invoke-Api PUT "SavedJob/SaveJob?jobId=$jobG" $member $null
    $pass = $dm.Status -eq 200 -and $dm.Body.resultData.limitedToGroups -eq $true -and $dn.Body.resultData.limitedToGroups -eq $false -and $dm.Text -notmatch '(?i)"groups"|Youth Council|EJPS' `
        -and [int]$fm.Body.resultData.totalCount -eq 3 -and $em.Status -eq 200 -and $sv.Status -eq 200
    Check 'E8-04b' 'A member: the job page 200 with limitedToGroups true (false on a job without groups; the groups never named); Find Jobs finds the three jobs; the employer 200; save 200' $pass "$($dm.Status) $($dm.Body.resultData.limitedToGroups) / $($dn.Body.resultData.limitedToGroups) / find $($fm.Body.resultData.totalCount) / employer $($em.Status) / save $($sv.Status)"

    # E8-05 the invite form and the invite of a group-limited job: the same answer for a member and a non-member
    $fmm = Invoke-Api GET "Talent/GetInviteJobs?seekerId=$memberId&pageSize=20" $dp $null
    $fmo = Invoke-Api GET "Talent/GetInviteJobs?seekerId=$outsiderId&pageSize=20" $dp $null
    $rowM = @($fmm.Body.resultData.page.items) | Where-Object { $_.jobId -eq $jobG }; $rowO = @($fmo.Body.resultData.page.items) | Where-Object { $_.jobId -eq $jobG }
    $rowN = @($fmo.Body.resultData.page.items) | Where-Object { $_.jobId -eq $jobN }
    $im = Invoke-Api POST 'Talent/InviteToApply' $dp "{`"seekerId`":$memberId,`"jobId`":$jobG}"
    $io = Invoke-Api POST 'Talent/InviteToApply' $dp "{`"seekerId`":$outsiderId,`"jobId`":$jobG}"
    $text = 'Jobs shown only to chosen groups cannot be used for invitations.'
    $pass = $fmm.Status -eq 200 -and $rowM.reason -eq 4 -and $rowM.canInvite -eq $false -and $rowO.reason -eq 4 -and $rowO.canInvite -eq $false -and $rowN.reason -eq 0 -and $rowN.canInvite -eq $true `
        -and $im.Status -eq 409 -and $im.Body.statusMessage -eq $text -and $io.Status -eq 409 -and $io.Body.statusMessage -eq $text
    Check 'E8-05' 'GetInviteJobs: the group-limited job reason 4, canInvite false, for a member and a non-member alike (a job without groups reason 0); InviteToApply 409 "Jobs shown only to chosen groups cannot be used for invitations." for both' $pass "$($fmm.Status) member $($rowM.reason)/$($rowM.canInvite) outsider $($rowO.reason)/$($rowO.canInvite) open $($rowN.reason)/$($rowN.canInvite) / $($im.Status) $($im.Body.statusMessage) / $($io.Status)"

    # E8-06 validation and limits
    $missing = Invoke-Api PUT 'Job/SaveJobAudience' $dp "{`"jobId`":$jobN,`"openToMovers`":false,`"places`":[{`"placeKind`":0,`"placeId`":0}],`"version`":1}"
    $many = @(); foreach ($i in 1..21) { $many += 4; $many += $i }
    $r21 = Invoke-Api PUT 'Job/SaveJobAudience' $dp (New-AudienceBody $dp $jobN $true $many)
    $rep = Invoke-Api PUT 'Job/SaveJobAudience' $dp (New-AudienceBody $dp $jobN $true @(1, 0, 1, 0))
    $k0 = Invoke-Api PUT 'Job/SaveJobAudience' $dp (New-AudienceBody $dp $jobN $true @(0, 0))
    $p51 = Invoke-Api GET 'Job/GetAudienceGroups?groupKind=4&pageSize=51' $dp $null
    $big = '{"jobId":' + $jobN + ',"openToMovers":false,"places":[],"groups":[' + ((1..600 | ForEach-Object { '{"groupKind":4,"groupId":' + $_ + '}' }) -join ',') + ']}'
    $rBig = Invoke-Api PUT 'Job/SaveJobAudience' $dp $big
    $notAllowed = Invoke-Api PUT 'Job/SaveJobAudience' $pp (New-AudienceBody $pp (New-Draft $pp 'E2E JP8 Parish Draft') $true @(4, $m1))
    $pass = $missing.Status -eq 400 -and $missing.Body.errors[0].message -eq 'Choose the groups, or none.' -and $r21.Status -eq 400 -and $r21.Body.errors[0].message -eq 'Choose at most 20 groups.' `
        -and $rep.Status -eq 400 -and $rep.Body.errors[0].message -eq 'Each group can be chosen only once.' -and $k0.Status -eq 400 -and $k0.Body.errors[0].message -eq 'Some groups cannot be chosen for this job.' `
        -and $p51.Status -eq 400 -and $rBig.Status -eq 413 -and $notAllowed.Status -eq 422 -and $notAllowed.Body.statusMessage -eq 'Some groups cannot be chosen for this job.'
    Check 'E8-06' 'groups missing 400 "Choose the groups, or none."; 21 groups 400 "Choose at most 20 groups."; a repeat 400 "Each group can be chosen only once."; kind 0 400 "Some groups cannot be chosen for this job."; picker page size 51 400; a body over 16 KB 413; a Parish Poster choosing a ministry of another diocese 422' $pass "$($missing.Status) $($missing.Body.errors[0].message) / $($r21.Status) $($r21.Body.errors[0].message) / $($rep.Status) $($rep.Body.errors[0].message) / $($k0.Status) $($k0.Body.errors[0].message) / $($p51.Status) / $($rBig.Status) ($($big.Length) bytes) / $($notAllowed.Status) $($notAllowed.Body.statusMessage)"
} finally {
    Invoke-Sql $cleanup | Out-Null
    $rowsLeft = (Invoke-Sql "SELECT (SELECT COUNT(1) FROM JobPortal.Account WHERE Email IN ($emails)) + (SELECT COUNT(1) FROM JobPortal.Job WHERE Title LIKE N'E2E JP8 %') + (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email IN ($emails)) + (SELECT COUNT(1) FROM Diocese.Ministry WHERE Name LIKE N'E2E JP8 %') + (SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'E2E JP8 %') AS n;").Rows[0].n
    Check 'E8-CL' 'Test rows removed (accounts, users, jobs, group rows, ministries, congregation)' ($rowsLeft -eq 0) "$rowsLeft rows left"
}

$results | Format-Table -AutoSize | Out-String -Width 260 | Write-Output
$results | Where-Object Status -ne 'Pass' | ForEach-Object { "$($_.Id) actual: $($_.Actual)" }
$failed = @($results | Where-Object Status -ne 'Pass').Count
"$($results.Count - $failed) / $($results.Count) passed against $BaseUrl"
exit $failed
