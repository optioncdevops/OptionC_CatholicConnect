# End-to-end checks of Parish phase 12 step C (the audit report) against a running Parish API and the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase12-audit-report.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with two parishes, an auditor role with Read Only on Audit Report (88) only, two administrators, an auditor with sign-in,
# families and sacraments of 2022 to 2024 (e-mails ending @e2e.catholicconnect.local, random passwords generated here), and removes everything it created in the finally block. No existing row is
# changed.
param([string]$BaseUrl = 'http://localhost:5084')

$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$project = Join-Path $repo 'Source\Backend\src\Services\Parish\CatholicConnect.Parish.API'
#region Database access
$line = (dotnet user-secrets list --project $project) | Where-Object { $_ -like 'ConnectionStrings:ConnString*' } | Select-Object -First 1
if (-not $line) { throw 'ConnectionStrings:ConnString is not in the user-secrets of the Parish API project.' }
$parts = @{}
foreach ($pair in $line.Substring($line.IndexOf('=') + 1).Trim().Split(';')) { if ($pair -match '^\s*([^=]+)=(.*)$') { $parts[$Matches[1].Trim().ToLower()] = $Matches[2].Trim() } }
$server = $parts['server']; if (-not $server) { $server = $parts['data source'] }
$database = $parts['database']; if (-not $database) { $database = $parts['initial catalog'] }
$user = $parts['user id']; if (-not $user) { $user = $parts['uid'] }
$env:SQLCMDPASSWORD = $parts['password']; if (-not $env:SQLCMDPASSWORD) { $env:SQLCMDPASSWORD = $parts['pwd'] }

function Invoke-Sql([string]$query)
{
    $output = & sqlcmd -S $server -U $user -d $database -C -I -b -W -h -1 -s '|' -Q "SET NOCOUNT ON; $query"
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $output" }
    return $output
}

function Get-Scalar([string]$query)
{
    $last = Invoke-Sql $query | Where-Object { $_ -and $_.Trim() } | Select-Object -Last 1
    if ($null -eq $last) { return '' }
    return $last.Trim()
}
#endregion

#region Helpers
$results = New-Object System.Collections.Generic.List[object]
function Add-Case([string]$id, [string]$case, [string]$expected, [string]$actual, [bool]$pass)
{
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Expected = $expected; Actual = $actual; Status = $(if ($pass) { 'Pass' } else { 'Fail' }) })
}

function ConvertTo-Answer([int]$status, [string]$raw)
{
    $parsed = $null
    if ($raw) { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = $status; Raw = $raw; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }) }
}

function Invoke-Api([string]$base, [string]$method, [string]$controller, [string]$action, $body, [string]$token, [string]$query = '')
{
    $headers = @{}
    if ($token) { $headers['Authorization'] = "Bearer $token" }
    $arguments = @{ Uri = "$base/api/v1/$controller/$action$query"; Method = $method; Headers = $headers; UseBasicParsing = $true }
    if ($null -ne $body) { $arguments['Body'] = [Text.Encoding]::UTF8.GetBytes(($body | ConvertTo-Json -Compress -Depth 8)); $arguments['ContentType'] = 'application/json; charset=utf-8' }
    try
    {
        $response = Invoke-WebRequest @arguments
        return ConvertTo-Answer ([int]$response.StatusCode) $response.Content
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        return ConvertTo-Answer ([int]$failure.StatusCode) ((New-Object System.IO.StreamReader($failure.GetResponseStream())).ReadToEnd())
    }
}

function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}
#endregion

$tag = "e12c$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passReader = New-Password
$mail = @{ admin = "$tag.admin$domain"; admin2 = "$tag.admin2$domain"; reader = "$tag.reader$domain" }

try
{
    #region Setup
    $setup = @"
DECLARE @StateId int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id);
DECLARE @pa varbinary(512), @pr varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pa OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passReader', @PasswordEncrypted = @pr OUTPUT;
INSERT INTO dbo.Diocese (Code, Name, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Email, Mobile)
VALUES (N'$tag', N'E2E Diocese $tag', '1900-01-01', '1900-01-01', N'1 Cathedral Way', N'Testopolis', @StateId, N'10000', 1, N'$tag.diocese$domain', N'5550000000');
DECLARE @DioceseId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag', N'E2E Parish $tag', N'Saint Test', '2000-01-01', '2000-01-01', N'1 Test Street', N'Testville', @StateId, N'12345', 1, N'5551234567', N'$tag.parish$domain');
DECLARE @ParishId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag-2', N'E2E Parish Two $tag', N'Saint Other', '2000-01-01', '2000-01-01', N'9 Other Street', N'Otherville', @StateId, N'12346', 1, N'5559876543', N'$tag.parish2$domain');
DECLARE @Parish2Id int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E Auditor $tag', 2, 0, @ParishId);
DECLARE @ReaderRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId,  N'$($mail.admin)',  @pa, N'E2E', N'Admin', 1, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)', @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.reader)', @pr, N'E2E', N'Auditor', @ReaderRoleId, 1, 0, 0, 1);
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @ReaderRoleId, 88, 2);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, RegisteredOn, IsDeleted) VALUES
 (@ParishId, N'$tag-F1', N'One', N'1', N'$tag.f1$domain', N'1 St', N'T', N'1', 1, '2023-03-01', 0),
 (@ParishId, N'$tag-F2', N'Two', N'1', N'$tag.f2$domain', N'1 St', N'T', N'1', 1, '2023-12-31', 1),
 (@ParishId, N'$tag-F3', N'Three', N'1', N'$tag.f3$domain', N'1 St', N'T', N'1', 1, '2024-01-01', 0);
INSERT INTO Parish.Baptism (ParishId, Code, FirstName, LastName, Gender, FatherName, MotherName, BaptismName, BaptismDate, Place, MinisterName, GodfatherName, IsDeleted) VALUES
 (@ParishId, N'$tag-B1', N'A', N'B', 1, N'F', N'M', N'A', '2023-06-01', N'P', N'Fr', N'G', 0),
 (@ParishId, N'$tag-B2', N'A', N'B', 1, N'F', N'M', N'A', '2024-06-01', N'P', N'Fr', N'G', 0),
 (@ParishId, N'$tag-B3', N'A', N'B', 1, N'F', N'M', N'A', '2024-07-01', N'P', N'Fr', N'G', 1),
 (@Parish2Id, N'$tag-B4', N'A', N'B', 1, N'F', N'M', N'A', '2024-06-01', N'P', N'Fr', N'G', 0);
INSERT INTO Parish.Confirmation (ParishId, Code, FirstName, LastName, ConfirmationDate, Place, MinisterName) VALUES (@ParishId, N'$tag-C1', N'A', N'B', '2024-05-05', N'P', N'Bp');
INSERT INTO Parish.Matrimony (ParishId, Code, GroomFirstName, GroomLastName, BrideFirstName, BrideLastName, MarriageDate, FirstWitnessName, SecondWitnessName, Place, MinisterName)
VALUES (@ParishId, N'$tag-M1', N'G', N'L', N'B', N'L', '2022-09-09', N'W1', N'W2', N'P', N'Fr');
SELECT 1;
"@
    $null = Get-Scalar $setup

    $tokens = @{}
    $signIns = @()
    foreach ($who in @('admin', 'admin2', 'reader'))
    {
        $password = if ($who -eq 'reader') { $passReader } else { $passAdmin }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'E12C-01' 'Setup: two administrators and an auditor (Read Only on Audit Report only) sign in; families and sacraments of 2022 to 2024 (some deleted, one of parish two)' '200 x3' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region E12C-02 rights
    $r0 = Invoke-Api $BaseUrl 'GET' 'AuditReport' 'GetAuditReport' $null '' '?fromYear=2023&toYear=2024'
    $r1 = Invoke-Api $BaseUrl 'GET' 'AuditReport' 'GetAuditReport' $null $tokens.reader '?fromYear=2023&toYear=2024'
    $r2 = Invoke-Api $BaseUrl 'GET' 'Survey' 'GetSurveys' $null $tokens.reader
    Add-Case 'E12C-02' 'Rights: no token; the auditor reads the report (Read Only); the auditor lists the surveys (no right)' '401; 200; 403' "$($r0.Status); $($r1.Status); $($r2.Status)" ($r0.Status -eq 401 -and $r1.Status -eq 200 -and $r2.Status -eq 403)
    #endregion

    #region E12C-03 all categories
    $all = @($r1.Data)
    $y23 = $all | Where-Object { $_.year -eq 2023 }
    $y24 = $all | Where-Object { $_.year -eq 2024 }
    $text = "$($all.Count) years; 2023: $($y23.families) $($y23.baptisms) $($y23.confirmations) $($y23.matrimonies); 2024: $($y24.families) $($y24.baptisms) $($y24.confirmations) $($y24.matrimonies)"
    Add-Case 'E12C-03' 'All categories 2023 to 2024: live rows of the parish only, by the registration and sacrament dates (families, baptisms, confirmations, matrimonies)' '2 years; 2023: 1 1 0 0; 2024: 1 1 1 0' $text ($text -eq '2 years; 2023: 1 1 0 0; 2024: 1 1 1 0')
    #endregion

    #region E12C-04 one category
    $c1 = Invoke-Api $BaseUrl 'GET' 'AuditReport' 'GetAuditReport' $null $tokens.admin '?fromYear=2022&toYear=2024&category=2'
    $c2 = Invoke-Api $BaseUrl 'GET' 'AuditReport' 'GetAuditReport' $null $tokens.admin '?fromYear=2022&toYear=2024&category=4'
    $bRows = @($c1.Data); $mRows = @($c2.Data)
    $others = @($bRows | Where-Object { $null -ne $_.families -or $null -ne $_.confirmations -or $null -ne $_.matrimonies }).Count
    $bSum = ($bRows | Measure-Object -Property baptisms -Sum).Sum
    $m22 = ($mRows | Where-Object { $_.year -eq 2022 }).matrimonies
    Add-Case 'E12C-04' 'One category 2022 to 2024: baptisms (the other counts null, the deleted one not counted); matrimonies (2022 counted)' '3 years, others null, 2 baptisms; 1 matrimony in 2022' "$($bRows.Count) years, $(if ($others -eq 0) { 'others null' } else { 'others filled' }), $bSum baptisms; $m22 matrimony in 2022" ($bRows.Count -eq 3 -and $others -eq 0 -and $bSum -eq 2 -and $m22 -eq 1)
    #endregion

    #region E12C-05 refused filters
    $v1 = Invoke-Api $BaseUrl 'GET' 'AuditReport' 'GetAuditReport' $null $tokens.admin '?fromYear=2024&toYear=2023'
    $v2 = Invoke-Api $BaseUrl 'GET' 'AuditReport' 'GetAuditReport' $null $tokens.admin '?fromYear=1974&toYear=2024'
    $v3 = Invoke-Api $BaseUrl 'GET' 'AuditReport' 'GetAuditReport' $null $tokens.admin '?fromYear=1799&toYear=1800'
    $v4 = Invoke-Api $BaseUrl 'GET' 'AuditReport' 'GetAuditReport' $null $tokens.admin '?fromYear=2020&toYear=2024&category=5'
    $v5 = Invoke-Api $BaseUrl 'GET' 'AuditReport' 'GetAuditReport' $null $tokens.admin '?fromYear=1975&toYear=2024'
    Add-Case 'E12C-05' 'Filters: a reversed range; 51 years; a year before 1800; an unknown category; 50 years' '400 To Year Cannot Be Before From Year.; 400 The Report Can Cover At Most 50 Years.; 400; 400; 200, 50 years' "$($v1.Status) $(if ($v1.Raw -like '*To Year Cannot Be Before From Year.*') { 'To Year Cannot Be Before From Year.' }); $($v2.Status) $(if ($v2.Raw -like '*The Report Can Cover At Most 50 Years.*') { 'The Report Can Cover At Most 50 Years.' }); $($v3.Status); $($v4.Status); $($v5.Status), $(@($v5.Data).Count) years" ($v1.Status -eq 400 -and $v1.Raw -like '*To Year Cannot Be Before From Year.*' -and $v2.Status -eq 400 -and $v2.Raw -like '*The Report Can Cover At Most 50 Years.*' -and $v3.Status -eq 400 -and $v4.Status -eq 400 -and $v5.Status -eq 200 -and @($v5.Data).Count -eq 50)
    #endregion

    #region E12C-06 another parish
    $p2 = Invoke-Api $BaseUrl 'GET' 'AuditReport' 'GetAuditReport' $null $tokens.admin2 '?fromYear=2023&toYear=2024'
    $p2y24 = @($p2.Data) | Where-Object { $_.year -eq 2024 }
    $p2y23 = @($p2.Data) | Where-Object { $_.year -eq 2023 }
    Add-Case 'E12C-06' 'Parish two sees its own rows only: 2024 one baptism, 2023 nothing' '2024: 0 1 0 0; 2023: 0 0 0 0' "2024: $($p2y24.families) $($p2y24.baptisms) $($p2y24.confirmations) $($p2y24.matrimonies); 2023: $($p2y23.families) $($p2y23.baptisms) $($p2y23.confirmations) $($p2y23.matrimonies)" ("$($p2y24.families) $($p2y24.baptisms) $($p2y24.confirmations) $($p2y24.matrimonies)" -eq '0 1 0 0' -and "$($p2y23.families) $($p2y23.baptisms) $($p2y23.confirmations) $($p2y23.matrimonies)" -eq '0 0 0 0')
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DELETE x FROM Parish.Family AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.Baptism AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.Confirmation AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.Matrimony AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @DioceseId;
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.Family WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.Baptism WHERE Code LIKE N'$tag%') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'E12C-99' 'Cleanup: the test diocese, parishes, role, rights, families, sacraments and accounts are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$results | Where-Object { $_.Status -ne 'Pass' } | Format-List Id, Expected, Actual | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
