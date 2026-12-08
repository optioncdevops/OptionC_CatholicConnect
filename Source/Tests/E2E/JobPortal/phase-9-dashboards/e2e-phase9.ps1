<#
End-to-end check of Job Portal phase JP9 (dashboards and reports) against a running JobPortal API and the development database optionccom_parish.

What it proves (cases E9-01 to E9-CL of .claude/phases/JobPortal/phase-9-dashboards/TEST.md, and through them the figures of D2 to D11 and R1 to R6):
  the poster dashboard of unit A after a hand-built set-up (jobs in every shown state, applications in every status, interviews in and out of the window, a
  minor, invitations Pending / Applied / on a closed job / withdrawn) with nothing of unit B, and the same figures for a colleague of the same unit; the seeker
  dashboard of an adult (applications by status, "I applied", viewed by employer, alert jobs, the waiting interview, the completeness equal to GetMyProfile), of
  a second adult with a Pending invitation and of a minor (isAdult false); Jobs for You as the dashboard calls it; the role checks (403 with the catalog text);
  each report with its filters, sorts, paging and the JSON names of the contract, page size 51 (400), unit B's job (404 "Job not found."); each export: a
  workbook whose rows equal the page in order, the title and filter lines, the minor and e-mail rules (an adult's e-mail, "An applicant" with Under 18 Yes and
  no e-mail for a minor and for a stale-adult minor, no e-mail of a withdrawn application), no cover letter, note, place or meeting link anywhere, a title
  starting with "=" written as text; an export over 10,000 rows answers 422 JSON; the eleventh export of one account in a minute answers 429; the interview
  range of 367 days and reversed dates answer 400. JP9 review fixes (script 794): a minor's name searched and exported is absent from the file (the filter
  line reads "Search By Name: Yes") and a name-sorted export puts the minors after the adults (S1); a date outside 2000-01-01 to 2100-12-31 answers 400 with
  the field named (S2); the report pages of one account are limited per minute (RateLimit:ReportPagePermitLimit, read from the environment variable
  RateLimit__ReportPagePermitLimit when the API was started with it, else from appsettings.Development.json) and the next page answers 429 while another
  account is still served (S3).
Accounts are written in SQL as the sign-in would leave them (the sign-in itself is JP0's): organization Posters of units A (two accounts) and B, an extra unit C
for the export cap, organization seekers Ada and Bea (adults, Open to Work), Mia (IsAdult 0) and Wes; Sam is a parish-site seeker whose account says adult but
whose parish record (Parish.Member of a test family) says 10 years old. Jobs, applications, interviews, invitations and notices are written in SQL (the pages
that write them are JP1 to JP7's, under test there). Tokens are signed with the Development key of the JobPortal settings (as e2e-phase7.ps1).

Needs: the API running and, in this shell, the connection string in $env:ConnectionStrings__ConnString (never written to a file). Test rows use e-mails at
example.invalid and jobs titled "E2E JP9 ..."; they are removed at the end, also after a failure. Downloaded workbooks are read in memory and never saved.
Usage: powershell -File e2e-phase9.ps1 [-BaseUrl http://localhost:5090]   (through the gateway: -BaseUrl http://localhost:5080/job-portal)
#>
param([string]$BaseUrl = 'http://localhost:5090')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.Web
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$settings = Get-Content (Join-Path $root 'Source\Backend\src\Services\JobPortal\CatholicConnect.JobPortal.API\appsettings.Development.json') -Raw | ConvertFrom-Json
if (-not $env:ConnectionStrings__ConnString) { throw 'Set $env:ConnectionStrings__ConnString to the development connection string first.' }
$builder = New-Object System.Data.SqlClient.SqlConnectionStringBuilder($env:ConnectionStrings__ConnString)
if ($builder.InitialCatalog -ne 'optionccom_parish') { throw "The connection string points at $($builder.InitialCatalog), not optionccom_parish." }

function Invoke-Sql([string]$sql) {
    $connection = New-Object System.Data.SqlClient.SqlConnection($env:ConnectionStrings__ConnString)
    $connection.Open()
    try {
        $command = $connection.CreateCommand(); $command.CommandText = $sql; $command.CommandTimeout = 300
        $table = New-Object System.Data.DataTable; $table.Load($command.ExecuteReader()); return ,$table
    } catch { throw "$($_.Exception.Message) SQL: $($sql.Substring(0, [Math]::Min(400, $sql.Length)))" } finally { $connection.Close() }
}

function ConvertTo-Base64Url([byte[]]$bytes) { [Convert]::ToBase64String($bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_') }

function New-Token([int]$accountId) {
    $header = ConvertTo-Base64Url ([Text.Encoding]::UTF8.GetBytes('{"alg":"HS256","typ":"JWT"}'))
    $now = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
    $payload = @{ iss = $settings.JWTSetting.Issuer; aud = $settings.JWTSetting.Audience; exp = $now + 1800; nbf = $now; UserId = "$accountId"; Email = 'e2e@example.invalid'; FirstName = 'Ann'; LastName = 'Poster'; SignInMethod = '1' } | ConvertTo-Json -Compress
    $body = ConvertTo-Base64Url ([Text.Encoding]::UTF8.GetBytes($payload))
    $hmac = New-Object System.Security.Cryptography.HMACSHA256 (, [Text.Encoding]::ASCII.GetBytes($settings.JWTSetting.SecurityKey))
    "$header.$body." + (ConvertTo-Base64Url $hmac.ComputeHash([Text.Encoding]::ASCII.GetBytes("$header.$body")))
}

[System.Net.ServicePointManager]::DefaultConnectionLimit = 64        # E9-15 sends its pages at once; Windows PowerShell's HttpClient opens 2 connections per server by default
$http = New-Object System.Net.Http.HttpClient
$http.Timeout = [TimeSpan]::FromMinutes(3)
function Send-Get([string]$path, [string]$token) {
    $request = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Get, "$BaseUrl/api/v1/$path")
    if ($token) { $request.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
    return $http.SendAsync($request).GetAwaiter().GetResult()
}
function Invoke-Api([string]$path, [string]$token) {
    $response = Send-Get $path $token
    $text = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $body = $null; if ($text -and $text.TrimStart().StartsWith('{')) { $body = $text | ConvertFrom-Json }
    return @{ Status = [int]$response.StatusCode; Body = $body; Text = $text }
}
# Downloads an export: the status, the media type, the file name, the bytes, and the JSON body of a refusal.
function Get-Export([string]$path, [string]$token) {
    $response = Send-Get $path $token
    $bytes = $response.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult()
    $type = if ($response.Content.Headers.ContentType) { $response.Content.Headers.ContentType.MediaType } else { '' }
    $name = if ($response.Content.Headers.ContentDisposition) { $response.Content.Headers.ContentDisposition.FileName.Trim('"') } else { '' }
    $body = $null; if ($type -like '*json*') { $body = [Text.Encoding]::UTF8.GetString($bytes) | ConvertFrom-Json }
    return @{ Status = [int]$response.StatusCode; Type = $type; Name = $name; Bytes = $bytes; Body = $body }
}
# The rows of the first worksheet of a workbook, each an array of cell texts (inline strings and values), in sheet order; and the raw XML.
function Read-Sheet([byte[]]$bytes) {
    $zip = New-Object System.IO.Compression.ZipArchive((New-Object System.IO.MemoryStream(, $bytes)), [System.IO.Compression.ZipArchiveMode]::Read)
    try {
        $reader = New-Object System.IO.StreamReader($zip.GetEntry('xl/worksheets/sheet1.xml').Open()); $xml = $reader.ReadToEnd(); $reader.Close()
    } finally { $zip.Dispose() }
    $rows = @()
    foreach ($row in [regex]::Matches($xml, '<(?:x:)?row\b[^>]*>(.*?)</(?:x:)?row>')) {
        $cells = New-Object System.Collections.Generic.List[string]
        foreach ($cell in [regex]::Matches($row.Groups[1].Value, '<(?:x:)?c\b([^>]*?)(?:/>|>(.*?)</(?:x:)?c>)')) {
            # the column of the cell from its reference (r="C7"): an empty value may be left out, so the position is not the column
            $letters = [regex]::Match($cell.Groups[1].Value, 'r="([A-Z]+)\d+"').Groups[1].Value
            $column = 0; foreach ($ch in $letters.ToCharArray()) { $column = $column * 26 + ([int]$ch - 64) }
            while ($cells.Count -lt $column - 1) { $cells.Add('') }
            $m = [regex]::Match($cell.Groups[2].Value, '<(?:x:)?(?:t|v)\b[^>]*>(.*?)</(?:x:)?(?:t|v)>')
            $cells.Add([System.Web.HttpUtility]::HtmlDecode($(if ($m.Success) { $m.Groups[1].Value } else { '' })))
        }
        while ($cells.Count -lt 20) { $cells.Add('') }
        $rows += , $cells.ToArray()
    }
    return @{ Rows = $rows; Xml = $xml }
}
# The data rows of a sheet: the rows between the header row (its first cell is the given header) and the footer.
function Get-DataRows($sheet, [string]$firstHeader) {
    $start = -1
    for ($i = 0; $i -lt $sheet.Rows.Count; $i++) { if ($sheet.Rows[$i][0] -eq $firstHeader) { $start = $i; break } }
    if ($start -lt 0) { return @() }
    return , @($sheet.Rows | Select-Object -Skip ($start + 1) | Where-Object { -not ($_[0] -like 'Exported on*') })
}
function Get-Names($object) { if ($null -eq $object) { return '' }; (@($object.PSObject.Properties.Name) | Sort-Object) -join ',' }
function Test-Names($object, [string]$expected) { (Get-Names $object) -eq ((@($expected -split ',') | Sort-Object) -join ',') }

$results = New-Object System.Collections.Generic.List[object]
function Check([string]$id, [string]$case, [bool]$pass, [string]$actual) {
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Status = $(if ($pass) { 'Pass' } else { 'Fail' }); Actual = $actual })
}
function Get-Status($answers) { (@($answers | ForEach-Object { "$($_.Status)" })) -join ',' }

$emails = "N'jp9-e2e-pa@example.invalid', N'jp9-e2e-pa2@example.invalid', N'jp9-e2e-pb@example.invalid', N'jp9-e2e-pc@example.invalid', N'jp9-e2e-ada@example.invalid', N'jp9-e2e-bea@example.invalid', N'jp9-e2e-mia@example.invalid', N'jp9-e2e-wes@example.invalid', N'jp9-e2e-sam@example.invalid'"
$cleanup = @"
DECLARE @Accounts TABLE (Id int PRIMARY KEY); INSERT INTO @Accounts SELECT Id FROM JobPortal.Account WHERE Email IN ($emails);
DECLARE @Jobs TABLE (Id int PRIMARY KEY); INSERT INTO @Jobs SELECT j.Id FROM @Accounts AS a JOIN JobPortal.Job AS j ON j.CreatedBy = a.Id;
DELETE n FROM @Accounts AS a JOIN JobPortal.Notice AS n ON n.AccountId = a.Id;
DELETE n FROM @Jobs AS j JOIN JobPortal.Notice AS n ON n.JobId = j.Id;
DELETE i FROM @Jobs AS j JOIN JobPortal.Invitation AS i ON i.JobId = j.Id;
DELETE i FROM @Accounts AS a JOIN JobPortal.Invitation AS i ON i.SeekerAccountId = a.Id;
DELETE x FROM @Jobs AS j JOIN JobPortal.ExternalApply AS x ON x.JobId = j.Id;
DELETE x FROM @Accounts AS a JOIN JobPortal.ExternalApply AS x ON x.AccountId = a.Id;
DELETE p FROM @Jobs AS j JOIN JobPortal.Application AS p ON p.JobId = j.Id;
DELETE p FROM @Accounts AS a JOIN JobPortal.Application AS p ON p.AccountId = a.Id;
DELETE x FROM @Jobs AS j JOIN JobPortal.Job AS x ON x.Id = j.Id;
DELETE x FROM @Accounts AS a JOIN JobPortal.Profile AS x ON x.AccountId = a.Id;
DELETE x FROM @Accounts AS a JOIN JobPortal.Preference AS x ON x.AccountId = a.Id;
DELETE x FROM @Accounts AS a JOIN JobPortal.Account AS x ON x.Id = a.Id;
DELETE m FROM dbo.UserDetails AS u JOIN Parish.Member AS m ON m.UserId = u.Id WHERE u.Email = N'jp9-e2e-sam@example.invalid';
DELETE FROM Parish.Family WHERE Code = N'JP9E2E' AND Email = N'jp9-e2e-family@example.invalid';
DELETE FROM dbo.UserDetails WHERE Email IN ($emails);
"@

try {
    Invoke-Sql $cleanup | Out-Null
    $p1 = (Invoke-Sql 'SELECT TOP (1) p.Id, p.DioceseId FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0 WHERE p.IsDeleted = 0 ORDER BY p.Id').Rows[0]
    $ids = (Invoke-Sql @"
SET NOCOUNT ON;
DECLARE @Now datetime2(3) = SYSUTCDATETIME();
DECLARE @Today date = CAST(DATEADD(HOUR, -12, @Now) AS date);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
-- accounts: posters of units A (990971, two), B (990972), C (990973); organization seekers; Sam a parish-site seeker with a parish record of a 10-year-old
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp9-e2e-pa@example.invalid', 3, 990971, N'Ann', N'PosterA', 2, 4, NULL, 990971, N'E2E JP9 Unit A', 1, 1, @Now),
       (N'jp9-e2e-pa2@example.invalid', 3, 990974, N'Abe', N'PosterA', 2, 4, NULL, 990971, N'E2E JP9 Unit A', 1, 1, @Now),
       (N'jp9-e2e-pb@example.invalid', 3, 990972, N'Bob', N'PosterB', 2, 4, NULL, 990972, N'E2E JP9 Unit B', 1, 1, @Now),
       (N'jp9-e2e-pc@example.invalid', 3, 990973, N'Cal', N'PosterC', 2, 4, NULL, 990973, N'E2E JP9 Unit C', 1, 1, @Now),
       (N'jp9-e2e-ada@example.invalid', 3, 990975, N'Ada', N'Zqjpnine', 3, 1, $($p1.DioceseId), 990979, N'E2E JP9 Seekers', 1, 1, @Now),
       (N'jp9-e2e-bea@example.invalid', 3, 990976, N'Bea', N'Zqjpnine', 3, 1, $($p1.DioceseId), 990979, N'E2E JP9 Seekers', 1, 1, @Now),
       (N'jp9-e2e-mia@example.invalid', 3, 990977, N'Mia', N'Zqjpnine', 3, 1, $($p1.DioceseId), 990979, N'E2E JP9 Seekers', 0, 1, @Now),
       (N'jp9-e2e-wes@example.invalid', 3, 990978, N'Wes', N'Zqjpnine', 3, 1, $($p1.DioceseId), 990979, N'E2E JP9 Seekers', 1, 1, @Now);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted)
VALUES ($($p1.DioceseId), $($p1.Id), N'jp9-e2e-sam@example.invalid', 0x00, N'Sam', N'Zqjpnine', 7, 1, 0, 0);
DECLARE @SamUser int = (SELECT Id FROM dbo.UserDetails WHERE Email = N'jp9-e2e-sam@example.invalid');
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, ParishId, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp9-e2e-sam@example.invalid', 1, @SamUser, N'Sam', N'Zqjpnine', 7, 1, $($p1.DioceseId), $($p1.Id), 1, 1, @Now);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, IsActive, IsDeleted)
SELECT TOP (1) $($p1.Id), N'JP9E2E', N'JP9 E2E Family', N'0000000000', N'jp9-e2e-family@example.invalid', N'Test Street', N'Test City', N'00000', f.CountryId, 1, 0 FROM Parish.Family AS f;
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, IsActive, IsArchived, IsDeleted)
SELECT TOP (1) $($p1.Id), (SELECT Id FROM Parish.Family WHERE Code = N'JP9E2E' AND Email = N'jp9-e2e-family@example.invalid'), @SamUser, N'JP9E2E1', N'Sam', N'Zqjpnine',
       DATEADD(YEAR, -10, CAST(SYSUTCDATETIME() AS date)), m.Gender, m.EthnicityId, m.RelationshipTypeId, N'0000000000', m.BloodGroupId, 1, 0, 0 FROM Parish.Member AS m;
DECLARE @PA int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp9-e2e-pa@example.invalid'), @PB int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp9-e2e-pb@example.invalid'),
        @Ada int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp9-e2e-ada@example.invalid'), @Bea int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp9-e2e-bea@example.invalid'),
        @Mia int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp9-e2e-mia@example.invalid'), @Wes int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp9-e2e-wes@example.invalid'),
        @Sam int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp9-e2e-sam@example.invalid');
INSERT INTO JobPortal.Preference (AccountId, OpenToWork) VALUES (@Ada, 1), (@Bea, 1), (@Mia, 1);
INSERT INTO JobPortal.Profile (AccountId, Headline, About) VALUES (@Ada, N'Organist', NULL);

-- jobs of unit A: J1 Open closing in 3 days, J2 Open with a title starting with "=", J3 Scheduled, J4 Draft, J5 closed 2 days ago, J6 closed 40 days ago; JB1 of B
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ClosedAt, ApplyMethod, ResumeMode, CoverLetterMode, Openings, CreatedBy)
VALUES (3, 990971, 3, 990971, N'E2E JP9 Unit A', N'E2E JP9 Organist', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 3, @Today), 2, DATEADD(DAY, -5, @Now), NULL, 1, 2, 2, 2, @PA),
       (3, 990971, 3, 990971, N'E2E JP9 Unit A', N'=E2E JP9 Formula', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(DAY, -4, @Now), NULL, 1, 2, 2, 1, @PA),
       (3, 990971, 3, 990971, N'E2E JP9 Unit A', N'E2E JP9 Cantor', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 40, @Today), 2, DATEADD(DAY, 2, @Now), NULL, 1, 2, 2, 1, @PA),
       (3, 990971, 3, 990971, N'E2E JP9 Unit A', N'E2E JP9 Draft Sexton', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 40, @Today), 1, NULL, NULL, 1, 2, 2, 1, @PA),
       (3, 990971, 3, 990971, N'E2E JP9 Unit A', N'E2E JP9 Closed Cook', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 20, @Today), 3, DATEADD(DAY, -20, @Now), DATEADD(DAY, -2, @Now), 1, 2, 2, 1, @PA),
       (3, 990971, 3, 990971, N'E2E JP9 Unit A', N'E2E JP9 Old Gardener', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 20, @Today), 3, DATEADD(DAY, -90, @Now), DATEADD(DAY, -40, @Now), 1, 2, 2, 1, @PA),
       (3, 990972, 3, 990972, N'E2E JP9 Unit B', N'E2E JP9 Far Sacristan', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 2, @Today), 2, DATEADD(DAY, -5, @Now), NULL, 1, 2, 2, 1, @PB);
DECLARE @J1 int = (SELECT Id FROM JobPortal.Job WHERE CreatedBy = @PA AND Title = N'E2E JP9 Organist'), @J2 int = (SELECT Id FROM JobPortal.Job WHERE CreatedBy = @PA AND Title = N'=E2E JP9 Formula'),
        @J3 int = (SELECT Id FROM JobPortal.Job WHERE CreatedBy = @PA AND Title = N'E2E JP9 Cantor'), @J5 int = (SELECT Id FROM JobPortal.Job WHERE CreatedBy = @PA AND Title = N'E2E JP9 Closed Cook'),
        @JB1 int = (SELECT Id FROM JobPortal.Job WHERE CreatedBy = @PB);

-- applications (the snapshot carries the e-mail the person sent); viewed: Mia J1, Sam J1, Ada J2, Ada J5; Mia J2 marked not qualified
INSERT INTO JobPortal.Application (JobId, AccountId, Status, CoverLetter, ProfileSnapshot, AppliedAt, FirstViewedAt, IsNotQualified)
SELECT v.JobId, v.AccountId, v.Status, N'SECRETCOVER letter', CONCAT(N'{"FirstName":"', a.FirstName, N'","LastName":"', a.LastName, N'","Email":"', a.Email, N'"}'), DATEADD(HOUR, -v.H, @Now),
       CASE WHEN v.Viewed = 1 THEN @Now END, v.NotQualified
FROM (VALUES (@J1, @Ada, 1, 10, 0, 0), (@J1, @Mia, 2, 9, 1, 0), (@J1, @Sam, 3, 8, 1, 0), (@J1, @Wes, 5, 7, 0, 0), (@J2, @Ada, 4, 6, 1, 0), (@J2, @Mia, 1, 5, 0, 1),
             (@J3, @Ada, 1, 4, 0, 0), (@J5, @Ada, 1, 3, 1, 0), (@JB1, @Ada, 1, 2, 0, 0)) AS v (JobId, AccountId, Status, H, Viewed, NotQualified)
JOIN JobPortal.Account AS a ON a.Id = v.AccountId;
INSERT INTO JobPortal.ExternalApply (AccountId, JobId, FirstClickAt, LastClickAt, ClickCount, AppliedAt) VALUES (@Ada, @J1, @Now, @Now, 1, @Now);
UPDATE JobPortal.Job SET ExternalClickCount = 1 WHERE Id = @J1;

-- interviews: I1 Ada J1 Accepted +1 day, I2 Mia J1 Proposed +2 days (online), I3 Sam J1 another time asked +3 days, I4 Ada J2 Accepted +8 days, I5 Mia J2
-- Cancelled +1 day, I6 Sam J1 Accepted yesterday, IB Ada JB1 Proposed +1 day (unit B)
INSERT INTO JobPortal.Interview (ApplicationId, Status, StartsAt, TimeZoneId, DurationMinutes, Mode, Location, MeetingLink, Note, ProposedBy, ProposedAt, AnsweredAt, CancelledBy, CancelledAt)
SELECT ap.Id, v.St, DATEADD(MINUTE, v.M, CAST(@Now AS datetime2(0))), 'Europe/London', 45, v.Md, CASE WHEN v.Md <> 2 THEN N'SECRETPLACE Street 1' END,
       CASE WHEN v.Md = 2 THEN N'https://secretlink.example.invalid/x' END, N'SECRETNOTE bring papers', v.Pr, @Now, CASE WHEN v.St IN (2, 3) THEN @Now END,
       CASE WHEN v.St = 4 THEN v.Pr END, CASE WHEN v.St = 4 THEN @Now END
FROM (VALUES (@J1, @Ada, 2, 1440, 1, @PA), (@J1, @Mia, 1, 2880, 2, @PA), (@J1, @Sam, 3, 4320, 1, @PA), (@J2, @Ada, 2, 11520, 3, @PA), (@J2, @Mia, 4, 1500, 1, @PA),
             (@J1, @Sam, 2, -1440, 1, @PA), (@JB1, @Ada, 1, 1500, 1, @PB)) AS v (JobId, AccountId, St, M, Md, Pr)
JOIN JobPortal.Application AS ap ON ap.JobId = v.JobId AND ap.AccountId = v.AccountId;

-- invitations of unit A: V1 J1 Bea Pending, V2 J2 Ada (applied), V3 J5 Bea (closed job), V4 J1 Mia (applied), V5 J2 Bea withdrawn
INSERT INTO JobPortal.Invitation (JobId, SeekerAccountId, UnitKind, UnitId, UnitName, InvitedBy, Message, Status, SentAt, WithdrawnAt, WithdrawnBy)
VALUES (@J1, @Bea, 3, 990971, N'E2E JP9 Unit A', @PA, NULL, 1, DATEADD(DAY, -1, @Now), NULL, NULL),
       (@J2, @Ada, 3, 990971, N'E2E JP9 Unit A', @PA, NULL, 1, DATEADD(DAY, -8, @Now), NULL, NULL),
       (@J5, @Bea, 3, 990971, N'E2E JP9 Unit A', @PA, NULL, 1, DATEADD(DAY, -9, @Now), NULL, NULL),
       (@J1, @Mia, 3, 990971, N'E2E JP9 Unit A', @PA, NULL, 1, DATEADD(DAY, -10, @Now), NULL, NULL),
       (@J2, @Bea, 3, 990971, N'E2E JP9 Unit A', @PA, NULL, 3, DATEADD(DAY, -11, @Now), @Now, @PA);

-- Ada's alert notices: unread with 3 and 4 jobs, a read one with 5
INSERT INTO JobPortal.Notice (AccountId, Kind, [Count], CreatedAt, ReadAt) VALUES (@Ada, 9, 3, @Now, NULL), (@Ada, 9, 4, @Now, NULL), (@Ada, 9, 5, @Now, @Now);

SELECT @PA AS PA, (SELECT Id FROM JobPortal.Account WHERE Email = N'jp9-e2e-pa2@example.invalid') AS PA2, @PB AS PB, (SELECT Id FROM JobPortal.Account WHERE Email = N'jp9-e2e-pc@example.invalid') AS PC,
       @Ada AS Ada, @Bea AS Bea, @Mia AS Mia, @Sam AS Sam, @Wes AS Wes, @J1 AS J1, @J2 AS J2, @J3 AS J3, @J5 AS J5, @JB1 AS JB1;
"@).Rows[0]
    $pa = New-Token $ids.PA; $pa2 = New-Token $ids.PA2; $pb = New-Token $ids.PB; $pc = New-Token $ids.PC
    $ada = New-Token $ids.Ada; $bea = New-Token $ids.Bea; $mia = New-Token $ids.Mia
    $j1 = [int]$ids.J1; $j2 = [int]$ids.J2; $jb1 = [int]$ids.JB1

    # E9-01 the poster dashboard of unit A; a colleague sees the same; unit B sees only its own
    $d = Invoke-Api 'Dashboard/GetPosterDashboard' $pa
    $d2 = Invoke-Api 'Dashboard/GetPosterDashboard' $pa2
    $db = (Invoke-Api 'Dashboard/GetPosterDashboard' $pb).Body.resultData
    $r = $d.Body.resultData
    $names = (Test-Names $r 'unitName,jobs,applicants,closingSoon,interviews,invitations') -and (Test-Names $r.jobs 'draft,scheduled,open,closedLast30Days') -and
             (Test-Names $r.applicants 'applied,shortlisted,selected,notSelected,withdrawn,notViewed,total') -and (Test-Names $r.interviews 'count,needNewTimeCount,rows') -and
             (Test-Names $r.invitations 'pending,appliedLast30Days') -and (Test-Names @($r.closingSoon)[0] 'jobId,title,hiringName,closingDate,applicantCount,newCount') -and
             (Test-Names @($r.interviews.rows)[0] 'interviewId,applicationId,jobId,jobTitle,applicantName,isUnderAge,startsAt,timeZoneId,durationMinutes,mode,status')
    $jobs = "$($r.jobs.draft),$($r.jobs.scheduled),$($r.jobs.open),$($r.jobs.closedLast30Days)"
    $apps = "$($r.applicants.applied),$($r.applicants.shortlisted),$($r.applicants.selected),$($r.applicants.notSelected),$($r.applicants.withdrawn),$($r.applicants.notViewed),$($r.applicants.total)"
    $soon = (@($r.closingSoon) | ForEach-Object { "$($_.jobId):$($_.applicantCount):$($_.newCount)" }) -join ';'
    $rows = (@($r.interviews.rows) | ForEach-Object { "$($_.applicantName):$($_.isUnderAge):$($_.status)" }) -join ';'
    $inv = "$($r.invitations.pending),$($r.invitations.appliedLast30Days)"
    $pass = $d.Status -eq 200 -and $names -and $r.unitName -eq 'E2E JP9 Unit A' -and $jobs -eq '1,1,2,1' -and $apps -eq '3,1,1,1,1,3,7' -and $soon -eq "${j1}:3:1" -and
            $r.interviews.count -eq 2 -and $r.interviews.needNewTimeCount -eq 1 -and $rows -eq 'Ada Zqjpnine:False:2;Mia Zqjpnine:True:1' -and $inv -eq '1,2' -and
            (ConvertTo-Json $d2.Body.resultData -Depth 8 -Compress) -eq (ConvertTo-Json $r -Depth 8 -Compress) -and $db.jobs.open -eq 1 -and $db.applicants.total -eq 1 -and $db.interviews.count -eq 1 -and $db.invitations.pending -eq 0
    Check 'E9-01' 'Poster dashboard of unit A: jobs 1/1/2/1, applicants 3,1,1,1,1 not viewed 3 total 7, closing soon J1 (3, 1 new), interviews 2 (the minor tagged) and 1 to re-time, invitations 1 / 2; a colleague the same; unit B its own (1 open job, 1 applicant, 1 interview); contract names' $pass "$($d.Status) names $names [$jobs] [$apps] [$soon] $($r.interviews.count)/$($r.interviews.needNewTimeCount) [$rows] [$inv] same $((ConvertTo-Json $d2.Body.resultData -Depth 8 -Compress) -eq (ConvertTo-Json $r -Depth 8 -Compress)) B $($db.jobs.open)/$($db.applicants.total)/$($db.interviews.count)"

    # E9-02 the seeker dashboards: Ada (adult), Bea (a Pending invitation), Mia (minor); Ada's completeness equals GetMyProfile
    $s = Invoke-Api 'Dashboard/GetSeekerDashboard' $ada
    $sr = $s.Body.resultData
    $profile = (Invoke-Api 'Profile/GetMyProfile' $ada).Body.resultData
    $sb = (Invoke-Api 'Dashboard/GetSeekerDashboard' $bea).Body.resultData
    $sm = (Invoke-Api 'Dashboard/GetSeekerDashboard' $mia).Body.resultData
    $names = (Test-Names $sr 'firstName,openToWork,isAdult,newAlertJobs,invitationsPending,applications,interviews,completeness') -and
             (Test-Names $sr.applications 'applied,shortlisted,selected,notSelected,withdrawn,websiteApplied,viewedByEmployer,total') -and (Test-Names $sr.interviews 'awaitingAnswerCount,rows') -and
             (Test-Names $sr.completeness 'percent,missing') -and (Test-Names @($sr.interviews.rows)[0] 'interviewId,applicationId,jobTitle,hiringName,startsAt,timeZoneId,durationMinutes,mode,status')
    $sa = "$($sr.applications.applied),$($sr.applications.shortlisted),$($sr.applications.selected),$($sr.applications.notSelected),$($sr.applications.withdrawn),$($sr.applications.websiteApplied),$($sr.applications.viewedByEmployer),$($sr.applications.total)"
    $complete = $sr.completeness.percent -eq $profile.completeness.percent -and ((@($sr.completeness.missing)) -join ',') -eq ((@($profile.completeness.missing)) -join ',')
    $pass = $s.Status -eq 200 -and $names -and $sr.firstName -eq 'Ada' -and $sr.openToWork -eq $true -and $sr.isAdult -eq $true -and $sr.newAlertJobs -eq 7 -and $sr.invitationsPending -eq 0 -and
            $sa -eq '4,0,0,1,0,1,2,5' -and $sr.interviews.awaitingAnswerCount -eq 1 -and @($sr.interviews.rows).Count -eq 2 -and $complete -and
            $sb.invitationsPending -eq 1 -and $sm.isAdult -eq $false -and $sm.applications.total -eq 2
    Check 'E9-02' 'Seeker dashboards: Ada 4,0,0,1,0 website 1 viewed 2 total 5, alert jobs 7, 1 waiting, 2 rows, completeness equal to GetMyProfile; Bea 1 Pending invitation; Mia isAdult false; contract names' $pass "$($s.Status) names $names [$sa] alert $($sr.newAlertJobs) inv $($sr.invitationsPending) wait $($sr.interviews.awaitingAnswerCount) rows $(@($sr.interviews.rows).Count) complete $complete ($($sr.completeness.percent) vs $($profile.completeness.percent)) Bea $($sb.invitationsPending) Mia $($sm.isAdult)/$($sm.applications.total)"

    # E9-03 Jobs for You as the dashboard calls it
    $f = Invoke-Api 'JobSearch/GetJobsForYou?pageNumber=1&pageSize=5' $ada
    $pass = $f.Status -eq 200 -and @($f.Body.resultData.page.items).Count -le 5 -and $null -ne $f.Body.resultData.page.totalCount -and $null -ne $f.Body.resultData.hasSignals
    Check 'E9-03' 'JobSearch/GetJobsForYou page 1 size 5: 200, at most 5 cards, totalCount, hasSignals' $pass "$($f.Status) $(@($f.Body.resultData.page.items).Count) $($f.Body.resultData.page.totalCount)"

    # E9-04 the role checks
    $c = @((Invoke-Api 'Dashboard/GetPosterDashboard' $ada), (Invoke-Api 'Report/GetJobReport' $ada), (Invoke-Api 'Report/GetApplicantReport' $ada), (Invoke-Api 'Report/GetInterviewReport?startsFrom=2026-01-01&startsTo=2026-01-31' $ada),
           (Invoke-Api 'Report/ExportJobReport' $ada), (Invoke-Api 'Dashboard/GetSeekerDashboard' $pa), (Invoke-Api 'Dashboard/GetPosterDashboard' $null), (Invoke-Api 'Report/GetJobReport' $null))
    $texts = ($c[0].Body.statusMessage -eq 'Only a job poster of a diocese, parish or organization can do this.') -and ($c[5].Body.statusMessage -eq 'This page is for job seekers.')
    Check 'E9-04' 'A Job Seeker on the poster dashboard and every report 403; a Poster on the seeker dashboard 403 (catalog texts); anonymous 401' ((Get-Status $c) -eq '403,403,403,403,403,403,401,401' -and $texts) "$(Get-Status $c) $texts"

    # E9-05 the reports: names, filters, sorts, paging; page size 51 is 400
    $jr = Invoke-Api 'Report/GetJobReport?pageSize=50' $pa
    $jrows = @($jr.Body.resultData.items)
    $jt = ($jrows | ForEach-Object { $_.title }) -join '|'
    $r1 = $jrows | Where-Object { $_.jobId -eq $j1 }
    $jcounts = "$($r1.applied),$($r1.shortlisted),$($r1.selected),$($r1.notSelected),$($r1.withdrawn),$($r1.total),$($r1.notViewed),$($r1.interviewCount),$($r1.invitationCount),$($r1.websiteClicks),$($r1.websiteApplied)"
    $closed = Invoke-Api 'Report/GetJobReport?state=4' $pa
    $posted = Invoke-Api ("Report/GetJobReport?postedFrom={0}&postedTo={1}" -f (Get-Date).ToUniversalTime().AddDays(-30).ToString('yyyy-MM-dd'), (Get-Date).ToUniversalTime().AddDays(10).ToString('yyyy-MM-dd')) $pa
    $search = Invoke-Api 'Report/GetJobReport?search=organist' $pa
    $byTitle = (@((Invoke-Api 'Report/GetJobReport?sortBy=2' $pa).Body.resultData.items) | ForEach-Object { $_.title }) -join '|'
    $byApps = @((Invoke-Api 'Report/GetJobReport?sortBy=4' $pa).Body.resultData.items)[0].jobId
    $page2 = Invoke-Api 'Report/GetJobReport?pageSize=4&pageNumber=2' $pa
    $big = Invoke-Api 'Report/GetJobReport?pageSize=51' $pa
    $pass = $jr.Status -eq 200 -and (Test-Names $jrows[0] 'jobId,title,hiringName,state,publishAt,closingDate,openings,applied,shortlisted,selected,notSelected,withdrawn,total,notViewed,interviewCount,invitationCount,websiteClicks,websiteApplied') -and
            $jr.Body.resultData.totalCount -eq 6 -and $jrows[-1].title -eq 'E2E JP9 Draft Sexton' -and $jcounts -eq '1,1,1,0,1,4,1,4,2,1,1' -and
            $closed.Body.resultData.totalCount -eq 2 -and $posted.Body.resultData.totalCount -eq 4 -and $search.Body.resultData.totalCount -eq 1 -and
            $byTitle -eq '=E2E JP9 Formula|E2E JP9 Cantor|E2E JP9 Closed Cook|E2E JP9 Draft Sexton|E2E JP9 Old Gardener|E2E JP9 Organist' -and $byApps -eq $j1 -and
            @($page2.Body.resultData.items).Count -eq 2 -and $page2.Body.resultData.totalCount -eq 6 -and $big.Status -eq 400
    Check 'E9-05a' 'Job Report: names; 6 jobs, Drafts last; J1 counts 1,1,1,0,1 total 4 not viewed 1, interviews 4, invitations 2, website 1 / 1; state Closed 2; posted dates leave the Draft out (4); search 1; title and most-applications sorts; page 2 of 4; page size 51 400' $pass "$($jr.Status) $($jr.Body.resultData.totalCount) last '$($jrows[-1].title)' [$jcounts] $($closed.Body.resultData.totalCount) $($posted.Body.resultData.totalCount) $($search.Body.resultData.totalCount) [$byTitle] $byApps $(@($page2.Body.resultData.items).Count) $($big.Status)"

    $ar = Invoke-Api 'Report/GetApplicantReport?pageSize=50' $pa
    $arows = @($ar.Body.resultData.items)
    $sam = $arows | Where-Object { $_.applicantName -eq 'Sam Zqjpnine' } | Select-Object -First 1
    $adaJ2 = $arows | Where-Object { $_.applicantName -eq 'Ada Zqjpnine' -and $_.jobId -eq $j2 }
    $adaJ1 = $arows | Where-Object { $_.applicantName -eq 'Ada Zqjpnine' -and $_.jobId -eq $j1 }
    $withdrawn = Invoke-Api 'Report/GetApplicantReport?status=5' $pa
    $nameSearch = Invoke-Api 'Report/GetApplicantReport?search=sam' $pa
    $oneJob = Invoke-Api "Report/GetApplicantReport?jobId=$j1" $pa
    $nq = Invoke-Api 'Report/GetApplicantReport?notQualified=true' $pa
    $oldest = @((Invoke-Api 'Report/GetApplicantReport?sortBy=2' $pa).Body.resultData.items)[0]
    $byName = (@((Invoke-Api "Report/GetApplicantReport?sortBy=3&jobId=$j1" $pa).Body.resultData.items) | ForEach-Object { $_.applicantName }) -join ','
    $pass = $ar.Status -eq 200 -and (Test-Names $arows[0] 'applicationId,jobId,jobTitle,hiringName,applicantName,isUnderAge,appliedAt,status,statusChangedAt,firstViewedAt,isNotQualified,interviewCount,nextInterviewAt,fromInvitation') -and
            $ar.Body.resultData.totalCount -eq 8 -and $ar.Text -notmatch '(?i)email|SECRET' -and $sam.isUnderAge -eq $true -and $adaJ2.fromInvitation -eq $true -and $adaJ1.fromInvitation -eq $false -and
            $adaJ1.interviewCount -eq 1 -and $null -ne $adaJ1.nextInterviewAt -and $withdrawn.Body.resultData.totalCount -eq 1 -and $null -eq @($withdrawn.Body.resultData.items)[0].nextInterviewAt -and
            $nameSearch.Body.resultData.totalCount -eq 1 -and $oneJob.Body.resultData.totalCount -eq 4 -and $nq.Body.resultData.totalCount -eq 1 -and $oldest.jobId -eq $j1 -and
            $byName -eq 'Ada Zqjpnine,Mia Zqjpnine,Sam Zqjpnine,Wes Zqjpnine'
    Check 'E9-05b' 'Applicant Report: names, no e-mail or secret text; 8 rows; the stale-adult Sam under 18; fromInvitation; interviews and next interview; withdrawn 1 without next interview; name search, job, not qualified filters; oldest and name sorts' $pass "$($ar.Status) $($ar.Body.resultData.totalCount) Sam $($sam.isUnderAge) inv $($adaJ2.fromInvitation)/$($adaJ1.fromInvitation) $($adaJ1.interviewCount) $($withdrawn.Body.resultData.totalCount) $($nameSearch.Body.resultData.totalCount) $($oneJob.Body.resultData.totalCount) $($nq.Body.resultData.totalCount) [$byName]"

    $from = (Get-Date).ToUniversalTime().ToString('yyyy-MM-dd'); $to = (Get-Date).ToUniversalTime().AddDays(10).ToString('yyyy-MM-dd')
    $ir = Invoke-Api "Report/GetInterviewReport?startsFrom=$from&startsTo=$to" $pa
    $irows = @($ir.Body.resultData.items)
    $online = Invoke-Api "Report/GetInterviewReport?startsFrom=$from&startsTo=$to&mode=2" $pa
    $cancelled = Invoke-Api "Report/GetInterviewReport?startsFrom=$from&startsTo=$to&status=4" $pa
    $latest = @((Invoke-Api "Report/GetInterviewReport?startsFrom=$from&startsTo=$to&sortBy=2" $pa).Body.resultData.items)[0]
    $pass = $ir.Status -eq 200 -and (Test-Names $irows[0] 'interviewId,applicationId,jobId,jobTitle,applicantName,isUnderAge,startsAt,timeZoneId,durationMinutes,mode,status,proposedByName,proposedAt,answeredAt') -and
            $ir.Body.resultData.totalCount -eq 5 -and $ir.Text -notmatch '(?i)SECRET|location|meetingLink' -and $irows[0].applicantName -eq 'Ada Zqjpnine' -and $irows[0].proposedByName -eq 'Ann PosterA' -and
            $online.Body.resultData.totalCount -eq 1 -and @($online.Body.resultData.items)[0].isUnderAge -eq $true -and $cancelled.Body.resultData.totalCount -eq 1 -and $latest.jobId -eq $j2
    Check 'E9-05c' 'Interview Report: names, no place, link or note; 5 interviews of unit A in the range, soonest first; mode Online 1 (the minor tagged); status Cancelled 1; latest first' $pass "$($ir.Status) $($ir.Body.resultData.totalCount) first $($irows[0].applicantName) by $($irows[0].proposedByName) $($online.Body.resultData.totalCount) $($cancelled.Body.resultData.totalCount) $($latest.jobId)"

    # E9-06 another unit's job
    $c = @((Invoke-Api "Report/GetApplicantReport?jobId=$jb1" $pa), (Invoke-Api "Report/GetInterviewReport?startsFrom=$from&startsTo=$to&jobId=$jb1" $pa), (Get-Export "Report/ExportApplicantReport?jobId=$jb1" $pa))
    $pass = (Get-Status $c) -eq '404,404,404' -and $c[0].Body.statusMessage -eq 'Job not found.' -and $c[2].Body.statusMessage -eq 'Job not found.'
    Check 'E9-06' "Unit B's job on the Applicant and Interview Report and the export: 404 'Job not found.'" $pass "$(Get-Status $c) $($c[0].Body.statusMessage)"

    # E9-07 / E9-12 the exports equal the pages, in order, with the title and filter lines; a title starting with "=" stays text
    $je = Get-Export 'Report/ExportJobReport?sortBy=2' $pa
    $js = Read-Sheet $je.Bytes
    $jdata = Get-DataRows $js 'Job Title'
    $exportTitles = ($jdata | ForEach-Object { $_[0] }) -join '|'
    $ae = Get-Export 'Report/ExportApplicantReport' $pa
    $as = Read-Sheet $ae.Bytes
    $adata = Get-DataRows $as 'Applicant'
    $ie = Get-Export "Report/ExportInterviewReport?startsFrom=$from&startsTo=$to" $pa
    $is = Read-Sheet $ie.Bytes
    $idata = Get-DataRows $is 'Starts (UTC)'
    $pageJobs = (@($arows) | ForEach-Object { $_.jobTitle }) -join '|'
    $exportJobs = ($adata | ForEach-Object { $_[3] }) -join '|'
    $pass = $je.Status -eq 200 -and $je.Name -eq 'JobReport.xlsx' -and $je.Type -like '*spreadsheetml*' -and $js.Rows[0][0] -eq 'E2E JP9 Unit A' -and $js.Rows[1][0] -eq 'Job Report' -and $js.Rows[2][0] -eq 'Filters: none' -and
            $exportTitles -eq $byTitle -and $ae.Name -eq 'ApplicantReport.xlsx' -and $adata.Count -eq 8 -and $exportJobs -eq $pageJobs -and $ie.Name -eq 'InterviewReport.xlsx' -and $idata.Count -eq 5 -and
            ($idata | ForEach-Object { $_[1] }) -contains 'Europe/London' -and ($js.Rows[-1][0] -like 'Exported on * (UTC) by Ann Poster')
    Check 'E9-07' 'Exports: JobReport.xlsx / ApplicantReport.xlsx / InterviewReport.xlsx; unit, title and filter lines; the rows equal the pages in order (6 jobs by title, 8 applicants, 5 interviews with the time zone); the footer' $pass "$($je.Status) $($je.Name) [$($js.Rows[0][0])|$($js.Rows[1][0])|$($js.Rows[2][0])] titles ok $($exportTitles -eq $byTitle) apps $($adata.Count) jobs ok $($exportJobs -eq $pageJobs) ints $($idata.Count) footer '$($js.Rows[-1][0])'"
    $pass = $js.Xml.Contains('=E2E JP9 Formula') -and -not ($js.Xml -match '<(?:x:)?f[ >]')
    Check 'E9-12' 'A job title starting with "=" is written as text, never as a formula' $pass "contains $($js.Xml.Contains('=E2E JP9 Formula')) formula $($js.Xml -match '<(?:x:)?f[ >]')"

    # E9-08 the minor and e-mail rules of the files; no secret text in any file
    $adaRows = @($adata | Where-Object { $_[0] -eq 'Ada Zqjpnine' })
    $anon = @($adata | Where-Object { $_[0] -eq 'An applicant' })
    $wesRow = @($adata | Where-Object { $_[0] -eq 'Wes Zqjpnine' })[0]
    $allXml = $js.Xml + $as.Xml + $is.Xml
    $pass = ($adaRows | Where-Object { $_[2] -eq 'jp9-e2e-ada@example.invalid' }).Count -eq 4 -and $anon.Count -eq 3 -and (@($anon | Where-Object { $_[1] -eq 'Yes' -and $_[2] -eq '' })).Count -eq 3 -and
            $wesRow[2] -eq '' -and -not $allXml.Contains('jp9-e2e-mia@') -and -not $allXml.Contains('jp9-e2e-sam@') -and -not $allXml.Contains('jp9-e2e-wes@') -and -not $allXml.Contains('Mia Zqjpnine') -and
            -not $allXml.Contains('Sam Zqjpnine') -and -not $allXml.Contains('SECRET') -and -not $allXml.Contains('secretlink') -and (@($idata | Where-Object { $_[5] -eq 'An applicant' -and $_[6] -eq 'Yes' })).Count -eq 3
    Check 'E9-08' 'Applicant export: the adult with her e-mail; Mia and the stale-adult Sam "An applicant", Under 18 Yes, no e-mail; withdrawn Wes no e-mail; no cover letter, note, place or link in any file; interview export names no minor' $pass "ada $(($adaRows | Where-Object { $_[2] -eq 'jp9-e2e-ada@example.invalid' }).Count) anon $($anon.Count) wes '$($wesRow[2])' secret $($allXml.Contains('SECRET')) minors named $($allXml.Contains('Mia Zqjpnine') -or $allXml.Contains('Sam Zqjpnine'))"

    # E9-09 an export over 10,000 rows: unit C gets 10,001 jobs for the call (removed after)
    Invoke-Sql "INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate, Status, PublishAt, ApplyMethod, ResumeMode, CoverLetterMode, Openings, CreatedBy) SELECT TOP (10001) 3, 990973, 3, 990973, N'E2E JP9 Unit C', N'E2E JP9 Bulk', (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id), 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, CAST(SYSUTCDATETIME() AS date)), 2, DATEADD(DAY, -1, SYSUTCDATETIME()), 1, 2, 2, 1, $($ids.PC) FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b;" | Out-Null
    $over = Get-Export 'Report/ExportJobReport' $pc
    $pass = $over.Status -eq 422 -and $over.Type -like '*json*' -and $over.Body.statusMessage -eq 'Too many rows to export. Narrow the filters.'
    Check 'E9-09' 'Export over 10,000 rows: 422 JSON "Too many rows to export. Narrow the filters."' $pass "$($over.Status) $($over.Type) $($over.Body.statusMessage)"

    # E9-11 the interview range
    $c = @((Invoke-Api 'Report/GetInterviewReport?startsFrom=2026-01-01&startsTo=2027-01-03' $pa), (Invoke-Api 'Report/GetInterviewReport?startsFrom=2026-02-01&startsTo=2026-01-01' $pa), (Invoke-Api 'Report/GetInterviewReport' $pa), (Invoke-Api 'Report/GetInterviewReport?startsFrom=2026-01-01&startsTo=2027-01-02' $pa))
    $msgs = ((@($c[0].Body.errors) | ForEach-Object { $_.message }) -join ',') + ' / ' + ((@($c[1].Body.errors) | ForEach-Object { $_.message }) -join ',')
    $pass = (Get-Status $c) -eq '400,400,400,200' -and $msgs -eq 'Starts To must be at most 366 days after Starts From. / Starts To must be on or after Starts From.'
    Check 'E9-11' 'Interview Report: 367 days 400, reversed 400, missing 400 (the frontend texts), 366 days 200' $pass "$(Get-Status $c) $msgs"

    # E9-10 the eleventh export of one account within a minute (the colleague's own window)
    $c = @(1..11 | ForEach-Object { Get-Export 'Report/ExportJobReport?state=1' $pa2 })
    $last = $c[10]
    $pass = (((@($c | Select-Object -First 10) | ForEach-Object { $_.Status }) | Sort-Object -Unique) -join ',') -eq '200' -and $last.Status -eq 429 -and $last.Body.statusMessage -eq 'Too many requests. Try again in a minute.'
    Check 'E9-10' 'Eleven exports of one account in a minute: ten files, then 429 with the catalog text' $pass "$(Get-Status $c) $($last.Body.statusMessage)"

    # E9-13 (review fix S1) a minor's name searched and exported is absent from the file; a name-sorted export puts the minors after the adults
    $se = Get-Export 'Report/ExportApplicantReport?search=mia%20zqj' $pa
    $ss = Read-Sheet $se.Bytes
    $sdata = Get-DataRows $ss 'Applicant'
    $ne = Get-Export "Report/ExportApplicantReport?sortBy=3&jobId=$j1" $pa
    $ndata = Get-DataRows (Read-Sheet $ne.Bytes) 'Applicant'
    $nameOrder = ($ndata | ForEach-Object { $_[0] }) -join ','
    $ie3 = Get-Export "Report/ExportInterviewReport?startsFrom=$from&startsTo=$to&sortBy=3" $pa
    $iorder = ((Get-DataRows (Read-Sheet $ie3.Bytes) 'Starts (UTC)') | ForEach-Object { $_[5] }) -join ','
    $pass = $se.Status -eq 200 -and $sdata.Count -eq 2 -and (@($sdata | Where-Object { $_[0] -eq 'An applicant' })).Count -eq 2 -and $ss.Rows[2][0] -eq 'Filters: Search By Name: Yes' -and
            $ss.Xml -notmatch '(?i)mia' -and $nameOrder -eq 'Ada Zqjpnine,Wes Zqjpnine,An applicant,An applicant' -and $iorder -eq 'Ada Zqjpnine,Ada Zqjpnine,An applicant,An applicant,An applicant'
    Check 'E9-13' 'Applicant export searched by a minor''s name: 2 rows "An applicant", filter line "Search By Name: Yes", the searched text nowhere in the file; name-sorted exports: adults first (Ada, Wes), the minors last' $pass "$($se.Status) rows $($sdata.Count) '$($ss.Rows[2][0])' text $($ss.Xml -match '(?i)mia') [$nameOrder] [$iorder]"

    # E9-14 (review fix S2) a date outside 2000-01-01 to 2100-12-31 answers 400 with the field named (9999-12-31 overflowed into a 500 before)
    $c = @((Invoke-Api 'Report/GetJobReport?postedFrom=9999-12-31' $pa), (Invoke-Api 'Report/GetApplicantReport?appliedTo=9999-12-31' $pa), (Invoke-Api 'Report/GetInterviewReport?startsFrom=9999-12-31&startsTo=9999-12-31' $pa),
           (Get-Export 'Report/ExportApplicantReport?appliedFrom=1999-12-31' $pa), (Invoke-Api 'Report/GetJobReport?postedFrom=2000-01-01&postedTo=2100-12-31' $pa))
    $msgs = (@($c[0], $c[1], $c[2], $c[3]) | ForEach-Object { (@($_.Body.errors) | ForEach-Object { $_.message } | Sort-Object) -join '+' }) -join ' / '
    $pass = (Get-Status $c) -eq '400,400,400,400,200' -and $msgs -eq 'Posted From must be between 2000-01-01 and 2100-12-31. / Applied To must be between 2000-01-01 and 2100-12-31. / Starts From must be between 2000-01-01 and 2100-12-31.+Starts To must be between 2000-01-01 and 2100-12-31. / Applied From must be between 2000-01-01 and 2100-12-31.'
    Check 'E9-14' 'Dates 9999-12-31 / 1999-12-31 on the pages and an export: 400 naming the field; the bounds 2000-01-01 and 2100-12-31: 200' $pass "$(Get-Status $c) $msgs"

    # E9-15 (review fix S3) the report pages of one account are limited per minute: limit + 1 pages sent at once (so they fall in one window whatever the
    # latency) give at most the limit 200s and at least one 429 with the catalog text; another account is still served
    $pageLimit = if ($env:RateLimit__ReportPagePermitLimit) { [int]$env:RateLimit__ReportPagePermitLimit } else { [int]$settings.RateLimit.ReportPagePermitLimit }
    $sends = @(1..($pageLimit + 1) | ForEach-Object {
        $request = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Get, "$BaseUrl/api/v1/Report/GetJobReport?pageSize=1")
        $request.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $pb)
        $http.SendAsync($request)
    })
    [System.Threading.Tasks.Task]::WaitAll([System.Threading.Tasks.Task[]]$sends)
    $codes = @($sends | ForEach-Object { [int]$_.Result.StatusCode })
    $ok = @($codes | Where-Object { $_ -eq 200 }).Count; $refusedCount = @($codes | Where-Object { $_ -eq 429 }).Count
    $refusedText = ''; $first429 = $sends | Where-Object { [int]$_.Result.StatusCode -eq 429 } | Select-Object -First 1
    if ($first429) { $refusedText = ($first429.Result.Content.ReadAsStringAsync().GetAwaiter().GetResult() | ConvertFrom-Json).statusMessage }
    $other = Invoke-Api 'Report/GetJobReport?pageSize=1' $pa
    $pass = $ok -le $pageLimit -and $refusedCount -ge 1 -and ($ok + $refusedCount) -eq ($pageLimit + 1) -and $refusedText -eq 'Too many requests. Try again in a minute.' -and $other.Status -eq 200
    Check 'E9-15' "Report pages of one account beyond RateLimit:ReportPagePermitLimit ($pageLimit) sent at once: at most the limit answered, the rest 429 with the catalog text; another account still 200" $pass "limit $pageLimit 200s $ok 429s $refusedCount '$refusedText' other $($other.Status)"
} finally {
    Invoke-Sql $cleanup | Out-Null
    $rowsLeft = (Invoke-Sql "SELECT (SELECT COUNT(1) FROM JobPortal.Account WHERE Email IN ($emails)) + (SELECT COUNT(1) FROM JobPortal.Job WHERE OwnerKind = 3 AND OwnerId IN (990971, 990972, 990973)) + (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email IN ($emails)) + (SELECT COUNT(1) FROM Parish.Family WHERE Code = N'JP9E2E' AND Email = N'jp9-e2e-family@example.invalid') AS n;").Rows[0].n
    Check 'E9-CL' 'Test rows removed (accounts, jobs, applications, interviews, invitations, notices, parish rows)' ($rowsLeft -eq 0) "$rowsLeft rows left"
}

$results | Format-Table -AutoSize | Out-String -Width 260 | Write-Output
$results | Where-Object Status -ne 'Pass' | ForEach-Object { "$($_.Id) actual: $($_.Actual)" }
$failed = @($results | Where-Object Status -ne 'Pass').Count
"$($results.Count - $failed) / $($results.Count) passed against $BaseUrl"
exit $failed
