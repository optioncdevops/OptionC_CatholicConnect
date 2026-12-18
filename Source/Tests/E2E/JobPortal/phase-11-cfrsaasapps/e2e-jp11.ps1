<#
End-to-end check of Job Portal phase JP11 (the move to CFRSaaSApps, CFR sign-in only) against a running JobPortal API and the development CFRSaaSApps.

What it proves:
  E11-01  the password sign-in is gone: POST Authentication/SignIn and ForgotPassword answer 404 (or 405)
  E11-02  an anonymous call to a signed-in page answers 401
  E11-03  a launch with a code CFR does not accept (or with CFR out of reach, as on a developer machine) is refused with a message and no token
  E11-04  a student of a school (SMS role 3) is a Job Seeker (PortalRole 1) of that school (UnitKind 3)
  E11-05  the student reads the preferences, and the school places of the preference picker (kind 4)
  E11-06  the student finds jobs and reads the seeker dashboard
  E11-07  the student cannot use a poster page (Job/GetAudiencePlaces: 403)
  E11-08  a parish staff user (role 9) of a parish without a Job Portal licence stays a Job Seeker and cannot use a poster page (PM decision 2026-12-18)
  E11-09  the administrator (role 9) of a school with a licence is a School Poster (PortalRole 4); the place picker offers its own school only
  E11-10  the School Poster reads the poster dashboard
  E11-CL  the test rows (the licence and the synced accounts) are removed
The accounts are made by the sign-in sync (JobPortal.usp_Account_Manage 1) for CFR users taken from the data by product, role and place; no name or e-mail
is printed. Tokens are signed with the Development key of the JobPortal settings (as e2e-phase9.ps1), with the claims the API's JwtTokenGenerator writes.

Needs: the API running against CFRSaaSApps. The connection string is read from $env:ConnectionStrings__ConnString, else from appsettings.Development.json
(never printed). Usage: powershell -File e2e-jp11.ps1 [-BaseUrl http://localhost:5090]
#>
param([string]$BaseUrl = 'http://localhost:5090')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$settings = Get-Content (Join-Path $root 'Source\Backend\src\Services\JobPortal\CatholicConnect.JobPortal.API\appsettings.Development.json') -Raw | ConvertFrom-Json
$connString = if ($env:ConnectionStrings__ConnString) { $env:ConnectionStrings__ConnString } else { $settings.ConnectionStrings.ConnString }
$builder = New-Object System.Data.SqlClient.SqlConnectionStringBuilder($connString)
if ($builder.InitialCatalog -ne 'CFRSaaSApps') { throw "The connection string points at $($builder.InitialCatalog), not CFRSaaSApps." }

function Invoke-Sql([string]$sql) {
    $connection = New-Object System.Data.SqlClient.SqlConnection($connString)
    $connection.Open()
    try {
        $command = $connection.CreateCommand(); $command.CommandText = $sql; $command.CommandTimeout = 300
        $table = New-Object System.Data.DataTable; $table.Load($command.ExecuteReader()); return ,$table
    } catch { throw "$($_.Exception.Message) SQL: $($sql.Substring(0, [Math]::Min(400, $sql.Length)))" } finally { $connection.Close() }
}

function ConvertTo-Base64Url([byte[]]$bytes) { [Convert]::ToBase64String($bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_') }

function New-Token([int]$accountId, [int]$portalRole) {
    $header = ConvertTo-Base64Url ([Text.Encoding]::UTF8.GetBytes('{"alg":"HS256","typ":"JWT"}'))
    $now = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
    $payload = @{ iss = $settings.JWTSetting.Issuer; aud = $settings.JWTSetting.Audience; exp = $now + 1800; nbf = $now; iat = $now; UserId = "$accountId"; UserName = 'e2e@example.invalid'; Email = 'e2e@example.invalid'; FirstName = 'E2E'; LastName = 'Jp11'; PortalRole = "$portalRole"; SignInMethod = '1' } | ConvertTo-Json -Compress
    $body = ConvertTo-Base64Url ([Text.Encoding]::UTF8.GetBytes($payload))
    $hmac = New-Object System.Security.Cryptography.HMACSHA256 (, [Text.Encoding]::ASCII.GetBytes($settings.JWTSetting.SecurityKey))
    "$header.$body." + (ConvertTo-Base64Url $hmac.ComputeHash([Text.Encoding]::ASCII.GetBytes("$header.$body")))
}

$http = New-Object System.Net.Http.HttpClient
$http.Timeout = [TimeSpan]::FromMinutes(2)
function Invoke-Api([string]$method, [string]$path, [string]$token, [string]$json) {
    $request = New-Object System.Net.Http.HttpRequestMessage((New-Object System.Net.Http.HttpMethod($method)), "$BaseUrl/api/v1/$path")
    if ($token) { $request.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
    if ($json) { $request.Content = New-Object System.Net.Http.StringContent($json, [Text.Encoding]::UTF8, 'application/json') }
    $response = $http.SendAsync($request).GetAwaiter().GetResult()
    $text = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $body = $null; if ($text -and $text.TrimStart().StartsWith('{')) { $body = $text | ConvertFrom-Json }
    return @{ Status = [int]$response.StatusCode; Body = $body; Text = $text }
}

$results = New-Object System.Collections.Generic.List[object]
function Check([string]$id, [string]$case, [bool]$pass, [string]$actual) {
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Status = $(if ($pass) { 'Pass' } else { 'Fail' }); Actual = $actual })
}

# The set-up: a parish without a licence that has a staff user, a school with an administrator and a student; the school gets a licence. Only ids come back.
$setup = @"
SET NOCOUNT ON; SET XACT_ABORT ON;
DECLARE @JP uniqueidentifier = 'D81C34C8-17A8-4D77-A5FD-4A69C60D6FD8', @PPar uniqueidentifier = '3AD13BD7-B241-4D78-A49E-5FE7E87854CF', @PSms uniqueidentifier = '76A16B35-64BF-46A4-B019-6722319611BA';
DECLARE @MaxAccount int = (SELECT ISNULL(MAX(Id), 0) FROM JobPortal.Account);
DECLARE @ParishId int, @SchoolId int;
SELECT TOP (1) @ParishId = p.Id FROM JobPortal.PlaceParish AS p
WHERE p.IsDeleted = 0
  AND EXISTS (SELECT 1 FROM auth.UserProduct AS u WHERE u.ProductId = @PPar AND u.OrgEntityType = 3 AND u.OrgId = p.Id AND u.RoleId = 9 AND u.IsDeleted = 0 AND u.IsActive = 1 AND ISNULL(u.IsLoginDisabled, 0) = 0)
  AND NOT EXISTS (SELECT 1 FROM lic.OrganizationProduct AS l WHERE l.ProductId = @JP AND l.IsDeleted = 0 AND (l.CFRParishId = p.Id OR l.CFRDioceseId = p.DioceseId))
ORDER BY p.Id;
SELECT TOP (1) @SchoolId = s.Id FROM JobPortal.PlaceSchool AS s
WHERE s.IsDeleted = 0
  AND (SELECT COUNT(DISTINCT u.RoleId) FROM auth.UserProduct AS u
       WHERE u.ProductId = @PSms AND u.OrgEntityType = 1 AND u.OrgId = s.Id AND u.RoleId IN (3, 9) AND u.IsDeleted = 0 AND u.IsActive = 1 AND ISNULL(u.IsLoginDisabled, 0) = 0) = 2
ORDER BY s.Id;
IF @ParishId IS NULL OR @SchoolId IS NULL THROW 50001, N'No unlicensed parish with a staff user, or no school with an administrator and a student, in this database.', 1;

DECLARE @UPar uniqueidentifier, @UAdm uniqueidentifier, @UStu uniqueidentifier;
SELECT TOP (1) @UPar = u.CFRUserId FROM auth.UserProduct AS u WHERE u.ProductId = @PPar AND u.OrgEntityType = 3 AND u.OrgId = @ParishId AND u.RoleId = 9 AND u.IsDeleted = 0 AND u.IsActive = 1 AND ISNULL(u.IsLoginDisabled, 0) = 0 ORDER BY u.CFRUserDetailId;
SELECT TOP (1) @UAdm = u.CFRUserId FROM auth.UserProduct AS u WHERE u.ProductId = @PSms AND u.OrgEntityType = 1 AND u.OrgId = @SchoolId AND u.RoleId = 9 AND u.IsDeleted = 0 AND u.IsActive = 1 AND ISNULL(u.IsLoginDisabled, 0) = 0 ORDER BY u.CFRUserDetailId;
SELECT TOP (1) @UStu = u.CFRUserId FROM auth.UserProduct AS u WHERE u.ProductId = @PSms AND u.OrgEntityType = 1 AND u.OrgId = @SchoolId AND u.RoleId = 3 AND u.IsDeleted = 0 AND u.IsActive = 1 AND ISNULL(u.IsLoginDisabled, 0) = 0
    AND NOT EXISTS (SELECT 1 FROM auth.UserProduct AS x WHERE x.CFRUserId = u.CFRUserId AND x.RoleId <> 3 AND x.IsDeleted = 0) ORDER BY u.CFRUserDetailId;

DECLARE @LicId int = (SELECT ISNULL(MAX(OrganizationProductId), 0) + 1 FROM lic.OrganizationProduct);
INSERT INTO lic.OrganizationProduct (OrganizationProductId, ProductOrgId, ProductId, AssignStatus, ActiveStartDate, ActiveEndDate, CreatedDate, IsDeleted, OrgEntityType, CFRDioceseId, CFROrgId)
VALUES (@LicId, 0, @JP, 1, DATEADD(DAY, -1, GETUTCDATE()), DATEADD(DAY, 30, GETUTCDATE()), GETUTCDATE(), 0, 1, NULL, @SchoolId);

CREATE TABLE #Acc (AccountId int, CFRUserId uniqueidentifier, Email nvarchar(512), FirstName nvarchar(200), LastName nvarchar(200), ProductId uniqueidentifier,
                   SourceRoleId int, UnitKind tinyint, UnitId int, PortalRole tinyint, DioceseId int, DioceseName nvarchar(500), ParishId int,
                   ParishName nvarchar(500), OrganizationId int, OrganizationName nvarchar(500), IsAdult bit, SessionStartedAt datetime2);
INSERT INTO #Acc EXEC JobPortal.usp_Account_Manage @ActionId = 1, @CfrUserId = @UPar;
INSERT INTO #Acc EXEC JobPortal.usp_Account_Manage @ActionId = 1, @CfrUserId = @UAdm;
INSERT INTO #Acc EXEC JobPortal.usp_Account_Manage @ActionId = 1, @CfrUserId = @UStu;

SELECT @MaxAccount AS MaxAccount, @LicId AS LicId, @SchoolId AS SchoolId,
       (SELECT TOP (1) AccountId FROM #Acc WHERE CFRUserId = @UPar AND UnitKind = 2 AND UnitId = @ParishId) AS PAR,
       (SELECT TOP (1) PortalRole FROM #Acc WHERE CFRUserId = @UPar AND UnitKind = 2 AND UnitId = @ParishId) AS PARRole,
       (SELECT TOP (1) AccountId FROM #Acc WHERE CFRUserId = @UAdm AND UnitKind = 3 AND UnitId = @SchoolId) AS ADM,
       (SELECT TOP (1) PortalRole FROM #Acc WHERE CFRUserId = @UAdm AND UnitKind = 3 AND UnitId = @SchoolId) AS ADMRole,
       (SELECT TOP (1) AccountId FROM #Acc WHERE CFRUserId = @UStu AND UnitKind = 3 AND UnitId = @SchoolId) AS STU,
       (SELECT TOP (1) PortalRole FROM #Acc WHERE CFRUserId = @UStu AND UnitKind = 3 AND UnitId = @SchoolId) AS STURole;
"@

$ids = $null
try {
    $ids = (Invoke-Sql $setup).Rows[0]

    # E11-01 the password sign-in is gone
    $a = Invoke-Api 'POST' 'Authentication/SignIn' $null '{"email":"e2e@example.invalid","password":"x"}'
    $b = Invoke-Api 'POST' 'Authentication/ForgotPassword' $null '{"email":"e2e@example.invalid"}'
    Check 'E11-01' 'POST Authentication/SignIn and ForgotPassword: 404 or 405' (@(404, 405) -contains $a.Status -and @(404, 405) -contains $b.Status) "$($a.Status),$($b.Status)"

    # E11-02 anonymous
    $c = Invoke-Api 'GET' 'Dashboard/GetSeekerDashboard' $null $null
    Check 'E11-02' 'Anonymous GET Dashboard/GetSeekerDashboard: 401' ($c.Status -eq 401) "$($c.Status)"

    # E11-03 a launch code CFR does not know
    $d = Invoke-Api 'POST' 'Authentication/AuthenticateLaunch' $null '{"code":"e2e-unknown-code"}'
    $noToken = -not ($d.Text -match '"token"\s*:\s*"[^"]+')
    Check 'E11-03' 'AuthenticateLaunch with an unknown code: refused (4xx/5xx) with a message, no token' ($d.Status -ge 400 -and $noToken -and $d.Body -and $d.Body.statusMessage) "$($d.Status) '$($d.Body.statusMessage)'"

    $stu = New-Token ([int]$ids.STU) ([int]$ids.STURole)
    $par = New-Token ([int]$ids.PAR) ([int]$ids.PARRole)
    $adm = New-Token ([int]$ids.ADM) ([int]$ids.ADMRole)

    # E11-04 the student is a seeker of the school
    $s = Invoke-Api 'GET' 'Authentication/GetSession' $stu $null
    Check 'E11-04' 'Student (SMS role 3) synced as Job Seeker of the school; GetSession 200' ([int]$ids.STURole -eq 1 -and $s.Status -eq 200 -and $s.Text -match '"unitKind"\s*:\s*3') "role $($ids.STURole) session $($s.Status)"

    # E11-05 preferences and the school places
    $p1 = Invoke-Api 'GET' 'Preference/GetPreferences' $stu $null
    $p2 = Invoke-Api 'GET' 'Preference/GetPreferencePlaces?placeKind=4&pageNumber=1&pageSize=5' $stu $null
    $schoolCount = if ($p2.Body -and $p2.Body.resultData) { [int]$p2.Body.resultData.totalCount } else { -1 }
    Check 'E11-05' 'Student: GetPreferences 200; GetPreferencePlaces kind 4 (School) 200 with schools' ($p1.Status -eq 200 -and $p2.Status -eq 200 -and $schoolCount -gt 0) "$($p1.Status),$($p2.Status) schools $schoolCount"

    # E11-06 find jobs and the seeker dashboard
    $f = Invoke-Api 'GET' 'JobSearch/FindJobs?pageNumber=1&pageSize=10' $stu $null
    $g = Invoke-Api 'GET' 'Dashboard/GetSeekerDashboard' $stu $null
    Check 'E11-06' 'Student: FindJobs 200, GetSeekerDashboard 200' ($f.Status -eq 200 -and $g.Status -eq 200) "$($f.Status),$($g.Status)"

    # E11-07 a seeker cannot use a poster page
    $h = Invoke-Api 'GET' 'Job/GetAudiencePlaces?placeKind=4&pageNumber=1&pageSize=5' $stu $null
    Check 'E11-07' 'Student: Job/GetAudiencePlaces 403' ($h.Status -eq 403) "$($h.Status) '$($h.Body.statusMessage)'"

    # E11-08 parish staff of a parish without a licence
    $i = Invoke-Api 'GET' 'Job/GetMyJobs?pageNumber=1&pageSize=10' $par $null
    Check 'E11-08' 'Parish staff (role 9) of an unlicensed parish: Job Seeker; Job/GetMyJobs 403' ([int]$ids.PARRole -eq 1 -and $i.Status -eq 403) "role $($ids.PARRole) $($i.Status)"

    # E11-09 the school administrator of a licensed school
    $j = Invoke-Api 'GET' 'Job/GetAudiencePlaces?placeKind=4&pageNumber=1&pageSize=5' $adm $null
    $items = @(); if ($j.Body -and $j.Body.resultData) { $items = @($j.Body.resultData.items) }
    $own = $items.Count -eq 1 -and [int]$items[0].placeId -eq [int]$ids.SchoolId -and [int]$items[0].placeKind -eq 4
    Check 'E11-09' 'School administrator of a licensed school: School Poster (4); GetAudiencePlaces kind 4 = its own school only' ([int]$ids.ADMRole -eq 4 -and $j.Status -eq 200 -and $own) "role $($ids.ADMRole) $($j.Status) items $($items.Count)"

    # E11-10 the poster dashboard
    $k = Invoke-Api 'GET' 'Dashboard/GetPosterDashboard' $adm $null
    Check 'E11-10' 'School Poster: GetPosterDashboard 200' ($k.Status -eq 200) "$($k.Status)"
} finally {
    if ($ids) {
        $max = [int]$ids.MaxAccount; $lic = [int]$ids.LicId
        $cleanup = @"
SET NOCOUNT ON;
DECLARE @sql nvarchar(max) = N'';
SELECT @sql += N'DELETE FROM JobPortal.' + QUOTENAME(OBJECT_NAME(fk.parent_object_id)) + N' WHERE ' + QUOTENAME(COL_NAME(fkc.parent_object_id, fkc.parent_column_id)) + N' > $max;' + CHAR(10)
FROM sys.foreign_keys AS fk JOIN sys.foreign_key_columns AS fkc ON fkc.constraint_object_id = fk.object_id
WHERE fk.referenced_object_id = OBJECT_ID(N'JobPortal.Account');
EXEC sys.sp_executesql @sql;
DELETE FROM JobPortal.Account WHERE Id > $max;
DELETE FROM lic.OrganizationProduct WHERE OrganizationProductId = $lic;
SELECT (SELECT COUNT(1) FROM JobPortal.Account WHERE Id > $max) + (SELECT COUNT(1) FROM lic.OrganizationProduct WHERE OrganizationProductId = $lic) AS n;
"@
        $rowsLeft = (Invoke-Sql $cleanup).Rows[0].n
        Check 'E11-CL' 'Test rows removed (synced accounts, licence)' ($rowsLeft -eq 0) "$rowsLeft rows left"
    }
}

$results | Format-Table -AutoSize | Out-String -Width 220 | Write-Output
$failed = @($results | Where-Object Status -ne 'Pass').Count
"$($results.Count - $failed) / $($results.Count) passed against $BaseUrl"
exit $failed
