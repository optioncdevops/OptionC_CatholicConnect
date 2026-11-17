# End-to-end checks of Parish phase 13 step D (the sacramental reports: baptism, holy eucharist, confirmation, matrimony, bereavement and funeral) against a
# running Parish API and the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase13-sacraments.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with two parishes, two administrators, two roles (Read Only on the five reports; the Baptism Report and the Holy
# Eucharist register only) with one user each, a family with a member, entries of the five registers of 2024 and 2025 (a deleted one, one of the other parish)
# and 2,001 generated baptisms of 2023 (e-mails ending @e2e.catholicconnect.local, random passwords generated here), and removes everything it created in the
# finally block. No existing row is changed.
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

function Invoke-Download([string]$base, [string]$controller, [string]$action, [string]$query, [string]$token)
{
    try
    {
        $response = Invoke-WebRequest -Uri "$base/api/v1/$controller/$action$query" -Method Get -Headers @{ Authorization = "Bearer $token" } -UseBasicParsing
        return [pscustomobject]@{ Status = [int]$response.StatusCode; ContentType = [string]$response.Headers['Content-Type']; Bytes = [byte[]]$response.Content; Message = '' }
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        $raw = (New-Object System.IO.StreamReader($failure.GetResponseStream())).ReadToEnd()
        $message = ''
        try { $message = ($raw | ConvertFrom-Json).statusMessage } catch { $message = '' }
        return [pscustomobject]@{ Status = [int]$failure.StatusCode; ContentType = ''; Bytes = [byte[]]@(); Message = $message }
    }
}

function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}
#endregion

$tag = "e13d$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passOther = New-Password
$mail = @{ admin = "$tag.admin$domain"; admin2 = "$tag.admin2$domain"; viewer = "$tag.viewer$domain"; outsider = "$tag.outsider$domain" }
$tokens = @{}
$range = '?fromDate=2025-01-01&toDate=2025-12-31'

# The rows of a page as "code name" separated by " / ".
function Get-Rows($page, [string]$name = 'personName')
{
    return (@($page.items) | ForEach-Object { "$($_.code) $($_.$name)" }) -join ' / '
}

try
{
    #region Setup
    $setup = @"
DECLARE @StateId int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id);
DECLARE @pa varbinary(512), @po varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pa OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passOther', @PasswordEncrypted = @po OUTPUT;
INSERT INTO dbo.Diocese (Code, Name, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Email, Mobile)
VALUES (N'$tag', N'E2E Diocese $tag', '1900-01-01', '1900-01-01', N'1 Cathedral Way', N'Testopolis', @StateId, N'10000', 1, N'$tag.diocese$domain', N'5550000000');
DECLARE @DioceseId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag', N'E2E Parish $tag', N'Saint Test', '1960-01-01', '1965-06-01', N'1 Test Street', N'Testville', @StateId, N'12345', 1, N'5551234567', N'$tag.parish$domain');
DECLARE @ParishId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag-2', N'E2E Parish Two $tag', N'Saint Other', '2000-01-01', '2000-01-01', N'9 Other Street', N'Otherville', @StateId, N'12346', 1, N'5559876543', N'$tag.parish2$domain');
DECLARE @Parish2Id int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E Viewer $tag', 2, 0, @ParishId);
DECLARE @ViewerRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E Outsider $tag', 2, 0, @ParishId);
DECLARE @OutsiderRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId,  N'$($mail.admin)',    @pa, N'E2E', N'Admin', 1, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)',   @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.viewer)',   @po, N'E2E', N'Viewer', @ViewerRoleId, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.outsider)', @po, N'E2E', N'Outsider', @OutsiderRoleId, 1, 0, 0, 1);
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES
 (@ParishId, @ViewerRoleId, 79, 2), (@ParishId, @ViewerRoleId, 80, 2), (@ParishId, @ViewerRoleId, 81, 2), (@ParishId, @ViewerRoleId, 82, 2), (@ParishId, @ViewerRoleId, 83, 2),
 (@ParishId, @OutsiderRoleId, 79, 2), (@ParishId, @OutsiderRoleId, 10, 1);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, RegisteredOn)
VALUES (@ParishId, N'$tag-F1', N'Alpha', N'5550001000', N'$tag.f1$domain', N'1 St', N'Testville', N'1', 1, '2020-01-10');
DECLARE @F1 int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, MiddleName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId)
VALUES (@ParishId, @F1, N'$tag-M1', N'Ann', N'Marie', N'Alpha', '2010-01-01', 1, 1, 1, N'5550001111', 1);
DECLARE @M1 int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.Baptism (ParishId, Code, MemberId, FirstName, MiddleName, LastName, Gender, DateOfBirth, FatherName, MotherName, BaptismName, BaptismDate, Place, MinisterName,
                            GodfatherName, GodmotherName, BookNumber, BookPage, EntryNumber, IsDeleted) VALUES
 (@ParishId, N'$tag-B1', @M1, N'Ann', N'Marie', N'Alpha', 1, '2010-01-01', N'Al Alpha', N'Amy Alpha', N'Anna', '2025-02-01', N'Saint Test Church', N'Fr Zed', N'Gus Godfather', NULL, N'1', N'2', N'3', 0),
 (@ParishId, N'$tag-B2', NULL, N'Ben', NULL, N'Beta', 0, NULL, N'Bo Beta', N'Bea Beta', N'Benedict', '2025-06-01', N'Saint Test Church', N'Fr Abel', NULL, N'Gina Godmother', NULL, NULL, NULL, 0),
 (@ParishId, N'$tag-B3', NULL, N'Del', NULL, N'Deleted', 0, NULL, N'X', N'Y', N'D', '2025-03-01', N'Saint Test Church', N'Fr Zed', N'G', NULL, NULL, NULL, NULL, 1),
 (@ParishId, N'$tag-B4', NULL, N'Old', NULL, N'Outside', 0, NULL, N'X', N'Y', N'O', '2024-12-31', N'Saint Test Church', N'Fr Zed', N'G', NULL, NULL, NULL, NULL, 0),
 (@Parish2Id, N'$tag-B5', NULL, N'Oth', NULL, N'Other', 0, NULL, N'X', N'Y', N'O', '2025-04-01', N'Other Church', N'Fr Other', N'G', NULL, NULL, NULL, NULL, 0);
INSERT INTO Parish.Baptism (ParishId, Code, FirstName, LastName, Gender, FatherName, MotherName, BaptismName, BaptismDate, Place, MinisterName, GodfatherName)
SELECT TOP (2001) @ParishId, N'$tag-V' + CAST(ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS nvarchar(10)), N'Bulk', N'Zulu', 0, N'F', N'M', N'B', '2023-05-05', N'P', N'Fr Bulk', N'G'
FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b;
INSERT INTO Parish.Eucharist (ParishId, Code, MemberId, FirstName, MiddleName, LastName, FatherName, MotherName, EucharistDate, ReconciliationDate, Place, MinisterName, BookNumber)
VALUES (@ParishId, N'$tag-E1', @M1, N'Ann', N'Marie', N'Alpha', N'Al Alpha', N'Amy Alpha', '2025-05-10', '2025-05-01', N'Saint Test Church', N'Fr Zed', N'5');
INSERT INTO Parish.Confirmation (ParishId, Code, FirstName, LastName, ConfirmationName, ConfirmationDate, SponsorName, Place, MinisterName)
VALUES (@ParishId, N'$tag-C1', N'Cal', N'Gamma', N'Paulus', '2025-08-15', N'Sam Sponsor', N'Cathedral', N'Bishop Brown'),
       (@Parish2Id, N'$tag-C2', N'Oth', N'Other', NULL, '2025-08-15', NULL, N'Other Church', N'Fr Other');
INSERT INTO Parish.Matrimony (ParishId, Code, GroomFirstName, GroomLastName, GroomFatherName, BrideFirstName, BrideMiddleName, BrideLastName, BrideMotherName,
                              MarriageDate, FirstWitnessName, SecondWitnessName, Place, MinisterName, BookNumber, BookPage) VALUES
 (@ParishId, N'$tag-X1', N'Gus', N'Groom', N'Gf', N'Bea', N'Lee', N'Bride', N'Bm', '2025-09-20', N'Wit One', N'Wit Two', N'Saint Test Church', N'Fr Zed', N'7', N'8'),
 (@ParishId, N'$tag-X2', N'Hal', N'Husband', NULL, N'Wanda', NULL, N'Wife', NULL, '2025-03-03', N'Wit Three', N'Wit Four', N'Saint Test Church', N'Fr Abel', NULL, NULL);
INSERT INTO Parish.Funeral (ParishId, Code, FirstName, LastName, DateOfDeath, PlaceOfDeath, CauseOfDeath, SpouseName, Place, BurialDate, BurialPlace, MinisterName) VALUES
 (@ParishId, N'$tag-D1', N'Dan', N'Delta', '2025-10-01', N'Home', N'Age', N'Dora Delta', N'Saint Test Church', '2025-10-04', N'Town Cemetery', N'Fr Zed'),
 (@ParishId, N'$tag-D2', N'Eve', N'Early', '2024-12-30', N'Hospital', NULL, NULL, N'Saint Test Church', '2025-01-02', NULL, N'Fr Zed');
SELECT 1;
"@
    $null = Get-Scalar $setup

    $signIns = @()
    foreach ($who in @('admin', 'admin2', 'viewer', 'outsider'))
    {
        $password = if ($who -like 'admin*') { $passAdmin } else { $passOther }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'E13D-01' 'Setup: two administrators, a Read Only role on the five reports and a role with the Baptism Report and the Holy Eucharist register only sign in' '200 x4' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region E13D-02 rights
    $r0 = Invoke-Api $BaseUrl 'GET' 'SacramentReport' 'GetBaptismReport' $null '' $range
    $r1 = Invoke-Api $BaseUrl 'GET' 'SacramentReport' 'GetBaptismReport' $null $tokens.outsider $range
    $r2 = Invoke-Api $BaseUrl 'GET' 'SacramentReport' 'GetEucharistReport' $null $tokens.outsider $range
    $r3 = Invoke-Api $BaseUrl 'GET' 'SacramentReport' 'PrintMatrimonyReport' $null $tokens.outsider $range
    $r4 = Invoke-Download $BaseUrl 'SacramentReport' 'ExportFuneralReport' $range $tokens.outsider
    $r5 = Invoke-Api $BaseUrl 'GET' 'SacramentReport' 'GetFuneralReport' $null $tokens.viewer $range
    $text = "$($r0.Status); $($r1.Status); $($r2.Status); $($r3.Status); $($r4.Status); $($r5.Status)"
    Add-Case 'E13D-02' 'Rights: no token; the Baptism Report role on the baptism, the holy eucharist (its register right is not the report right), the matrimony print and the funeral export; Read Only on the funeral report' '401; 200; 403; 403; 403; 200' $text ($text -eq '401; 200; 403; 403; 403; 200')
    #endregion

    #region E13D-03 baptism report
    $b1 = Invoke-Api $BaseUrl 'GET' 'SacramentReport' 'GetBaptismReport' $null $tokens.admin $range
    $first = @($b1.Data.items)[0]
    $second = @($b1.Data.items)[1]
    $text = "$($b1.Status) total $($b1.Data.totalCount): $(Get-Rows $b1.Data) | family $($first.familyName) / '$($second.familyName)' | $($first.baptismName) $($first.fatherName) $($first.motherName) | godparents $($first.godfatherName) / $($second.godmotherName) | born $($first.dateOfBirth) | $($first.baptismDate) $($first.place) $($first.ministerName) | book $($first.bookNumber)/$($first.bookPage)/$($first.entryNumber)"
    $expected = "200 total 2: $tag-B1 Alpha, Ann Marie / $tag-B2 Beta, Ben | family Alpha / '' | Anna Al Alpha Amy Alpha | godparents Gus Godfather / Gina Godmother | born 2010-01-01T00:00:00 | 2025-02-01T00:00:00 Saint Test Church Fr Zed | book 1/2/3"
    Add-Case 'E13D-03' 'Baptism report of 2025: the live entries of the parish in the range, oldest first (a deleted entry, one of 2024 and one of another parish left out), the family of a member, none for a non-member, the parents, godparents, date of birth, place, minister and book reference' $expected $text ($text -eq $expected)
    #endregion

    #region E13D-04 sort and search
    $s1 = Invoke-Api $BaseUrl 'GET' 'SacramentReport' 'GetBaptismReport' $null $tokens.admin "$range&sortBy=baptismDate&sortDescending=true"
    $s2 = Invoke-Api $BaseUrl 'GET' 'SacramentReport' 'GetBaptismReport' $null $tokens.admin "$range&sortBy=ministerName"
    $s3 = Invoke-Api $BaseUrl 'GET' 'SacramentReport' 'GetBaptismReport' $null $tokens.admin "$range&search=Bet"
    $s4 = Invoke-Api $BaseUrl 'GET' 'SacramentReport' 'GetBaptismReport' $null $tokens.admin "$range&search=$tag-B1"
    $s5 = Invoke-Api $BaseUrl 'GET' 'SacramentReport' 'GetBaptismReport' $null $tokens.admin "$range&pageSize=1&pageNumber=2"
    $text = "newest first: $(Get-Rows $s1.Data); by minister: $(Get-Rows $s2.Data 'ministerName'); search Bet: $(Get-Rows $s3.Data) ($($s3.Data.totalCount)); search code: $(Get-Rows $s4.Data); page 2 of 1: $(Get-Rows $s5.Data) ($($s5.Data.totalCount))"
    $expected = "newest first: $tag-B2 Beta, Ben / $tag-B1 Alpha, Ann Marie; by minister: $tag-B2 Fr Abel / $tag-B1 Fr Zed; search Bet: $tag-B2 Beta, Ben (1); search code: $tag-B1 Alpha, Ann Marie; page 2 of 1: $tag-B2 Beta, Ben (2)"
    Add-Case 'E13D-04' 'Sort (the date newest first, the minister), search (a name prefix, the code) and paging on the server' $expected $text ($text -eq $expected)
    #endregion

    #region E13D-05 holy eucharist and confirmation
    $e1 = Invoke-Api $BaseUrl 'GET' 'SacramentReport' 'GetEucharistReport' $null $tokens.admin $range
    $c1 = Invoke-Api $BaseUrl 'GET' 'SacramentReport' 'GetConfirmationReport' $null $tokens.admin $range
    $e = @($e1.Data.items)[0]; $c = @($c1.Data.items)[0]
    $text = "eucharist: $(Get-Rows $e1.Data) | $($e.familyName) | $($e.fatherName) | $($e.eucharistDate) / $($e.reconciliationDate) | book $($e.bookNumber); confirmation: $(Get-Rows $c1.Data) | '$($c.familyName)' | $($c.confirmationName) | $($c.sponsorName) | $($c.confirmationDate) $($c.place) $($c.ministerName)"
    $expected = "eucharist: $tag-E1 Alpha, Ann Marie | Alpha | Al Alpha | 2025-05-10T00:00:00 / 2025-05-01T00:00:00 | book 5; confirmation: $tag-C1 Gamma, Cal | '' | Paulus | Sam Sponsor | 2025-08-15T00:00:00 Cathedral Bishop Brown"
    Add-Case 'E13D-05' 'Holy eucharist report (the communion and reconciliation dates) and confirmation report (the confirmation name and the sponsor); another parish''s confirmation left out' $expected $text ($text -eq $expected)
    #endregion

    #region E13D-06 matrimony
    $x1 = Invoke-Api $BaseUrl 'GET' 'SacramentReport' 'GetMatrimonyReport' $null $tokens.admin $range
    $x2 = Invoke-Api $BaseUrl 'GET' 'SacramentReport' 'GetMatrimonyReport' $null $tokens.admin "$range&search=Bri"
    $x3 = Invoke-Api $BaseUrl 'GET' 'SacramentReport' 'GetMatrimonyReport' $null $tokens.admin "$range&sortBy=brideName&sortDescending=true"
    $m = @($x2.Data.items)[0]
    $text = "$(Get-Rows $x1.Data 'groomName') | bride search: $(Get-Rows $x2.Data 'brideName') | $($m.groomFatherName) $($m.brideMotherName) | $($m.firstWitnessName) + $($m.secondWitnessName) | book $($m.bookNumber)/$($m.bookPage) | brides Z-A: $((@($x3.Data.items) | ForEach-Object { $_.brideName }) -join ' / ')"
    $expected = "$tag-X2 Husband, Hal / $tag-X1 Groom, Gus | bride search: $tag-X1 Bride, Bea Lee | Gf Bm | Wit One + Wit Two | book 7/8 | brides Z-A: Wife, Wanda / Bride, Bea Lee"
    Add-Case 'E13D-06' 'Matrimony report: oldest first, the bride search, the parents, the witnesses and the book reference, the sort by the bride' $expected $text ($text -eq $expected)
    #endregion

    #region E13D-07 funeral
    $d1 = Invoke-Api $BaseUrl 'GET' 'SacramentReport' 'GetFuneralReport' $null $tokens.admin $range
    $d2 = Invoke-Api $BaseUrl 'GET' 'SacramentReport' 'GetFuneralReport' $null $tokens.admin '?fromDate=2024-12-01&toDate=2025-12-31&sortBy=burialDate&sortDescending=true'
    $d = @($d1.Data.items)[0]
    $text = "2025: $(Get-Rows $d1.Data) | $($d.dateOfDeath) $($d.placeOfDeath) $($d.causeOfDeath) | spouse $($d.spouseName) | buried $($d.burialDate) $($d.burialPlace) | from December 2024 by burial, latest first: $(Get-Rows $d2.Data)"
    $expected = "2025: $tag-D1 Delta, Dan | 2025-10-01T00:00:00 Home Age | spouse Dora Delta | buried 2025-10-04T00:00:00 Town Cemetery | from December 2024 by burial, latest first: $tag-D1 Delta, Dan / $tag-D2 Early, Eve"
    Add-Case 'E13D-07' 'Bereavement and funeral report: the range is on the date of death (a death of December 2024 buried in 2025 left out of 2025), the cause, the spouse and the burial; the sort by the burial date' $expected $text ($text -eq $expected)
    #endregion

    #region E13D-08 validation
    $v1 = Invoke-Api $BaseUrl 'GET' 'SacramentReport' 'GetBaptismReport' $null $tokens.admin '?toDate=2025-12-31'
    $v2 = Invoke-Api $BaseUrl 'GET' 'SacramentReport' 'PrintConfirmationReport' $null $tokens.admin '?fromDate=2025-12-31&toDate=2025-01-01'
    $v3 = Invoke-Api $BaseUrl 'GET' 'SacramentReport' 'GetFuneralReport' $null $tokens.admin "$range&pageSize=101"
    $text = "no from: $($v1.Status) $((@($v1.Body.errors) | ForEach-Object { $_.message }) -join ' '); reversed: $($v2.Status) $((@($v2.Body.errors) | ForEach-Object { $_.message }) -join ' '); page size 101: $($v3.Status)"
    $expected = 'no from: 400 Date From Is Required.; reversed: 400 Date To Cannot Be Before Date From.; page size 101: 400'
    Add-Case 'E13D-08' 'Validation: the range is required and in order, the page size within the limit' $expected $text ($text -eq $expected)
    #endregion

    #region E13D-09 print
    $p1 = Invoke-Api $BaseUrl 'GET' 'SacramentReport' 'PrintBaptismReport' $null $tokens.viewer $range
    $p2 = Invoke-Api $BaseUrl 'GET' 'SacramentReport' 'PrintMatrimonyReport' $null $tokens.viewer "$range&search=Bri"
    $p3 = Invoke-Api $BaseUrl 'GET' 'SacramentReport' 'PrintFuneralReport' $null $tokens.viewer $range
    $text = "$($p1.Status) $($p1.Data.title) | $($p1.Data.filterLines -join ' / ') | rows $(@($p1.Data.rows).Count) by $($p1.Data.header.printedBy) | $($p1.Data.header.parishName) || $($p2.Data.title) | $($p2.Data.filterLines -join ' / ') | rows $(@($p2.Data.rows).Count) || $($p3.Data.title) | $($p3.Data.filterLines -join ' / ')"
    $expected = "200 Baptism Report | Baptism Date From 01/01/2025 To 31/12/2025 | rows 2 by E2E Viewer | E2E Parish $tag || Matrimony Report | Marriage Date From 01/01/2025 To 31/12/2025 / Search: Bri | rows 1 || Bereavement And Funeral Report | Date Of Death From 01/01/2025 To 31/12/2025"
    Add-Case 'E13D-09' 'Print: the letterhead, the title, the range and search lines, the rows and the caller (Read Only is enough)' $expected $text ($text -eq $expected)
    #endregion

    #region E13D-10 export
    $zip = { param($bytes) $bytes.Length -gt 4 -and $bytes[0] -eq 0x50 -and $bytes[1] -eq 0x4B }
    $parts = @()
    foreach ($report in 'Baptism', 'Eucharist', 'Confirmation', 'Matrimony', 'Funeral')
    {
        $f = Invoke-Download $BaseUrl 'SacramentReport' "Export$($report)Report" $range $tokens.viewer
        $parts += "$report $($f.Status) zip=$(& $zip $f.Bytes)"
    }
    $text = $parts -join '; '
    $expected = 'Baptism 200 zip=True; Eucharist 200 zip=True; Confirmation 200 zip=True; Matrimony 200 zip=True; Funeral 200 zip=True'
    Add-Case 'E13D-10' 'Export: the .xlsx workbooks of the five reports (Read Only is enough)' $expected $text ($text -eq $expected)
    #endregion

    #region E13D-11 limits
    $l1 = Invoke-Api $BaseUrl 'GET' 'SacramentReport' 'PrintBaptismReport' $null $tokens.admin '?fromDate=2023-01-01&toDate=2023-12-31'
    $l2 = Invoke-Download $BaseUrl 'SacramentReport' 'ExportBaptismReport' '?fromDate=2023-01-01&toDate=2023-12-31' $tokens.admin
    $l3 = Invoke-Api $BaseUrl 'GET' 'SacramentReport' 'GetBaptismReport' $null $tokens.admin '?fromDate=2023-01-01&toDate=2023-12-31&pageSize=100&pageNumber=21'
    $text = "print 2,001: $($l1.Status) $($l1.Message); export 2,001: $($l2.Status) zip=$(& $zip $l2.Bytes); page 21: $(@($l3.Data.items).Count) of $($l3.Data.totalCount)"
    $expected = 'print 2,001: 422 Too Many Rows To Print. Narrow The Filters Or Export To Excel.; export 2,001: 200 zip=True; page 21: 1 of 2001'
    Add-Case 'E13D-11' 'Limits: a print above 2,000 rows refused with the API message while the export of the same rows works; the last page of the grid' $expected $text ($text -eq $expected)
    #endregion

    #region E13D-12 parish scope
    $z1 = Invoke-Api $BaseUrl 'GET' 'SacramentReport' 'GetBaptismReport' $null $tokens.admin2 $range
    $z2 = Invoke-Api $BaseUrl 'GET' 'SacramentReport' 'GetConfirmationReport' $null $tokens.admin2 $range
    $z3 = Invoke-Api $BaseUrl 'GET' 'SacramentReport' 'GetMatrimonyReport' $null $tokens.admin2 $range
    $text = "baptisms $(Get-Rows $z1.Data); confirmations $(Get-Rows $z2.Data); marriages $($z3.Data.totalCount)"
    $expected = "baptisms $tag-B5 Other, Oth; confirmations $tag-C2 Other, Oth; marriages 0"
    Add-Case 'E13D-12' 'Parish scope: the administrator of parish two sees only the own entries (the legacy Baptism report took the diocese and the parish from the browser)' $expected $text ($text -eq $expected)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DELETE x FROM Parish.Baptism AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.Eucharist AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.Confirmation AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.Matrimony AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.Funeral AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
UPDATE f SET HeadMemberId = NULL FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.Member AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.Family AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @DioceseId;
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.Family WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.Member WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.Baptism WHERE Code LIKE N'$tag%')
     + (SELECT COUNT(*) FROM Parish.Eucharist WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.Confirmation WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.Matrimony WHERE Code LIKE N'$tag%')
     + (SELECT COUNT(*) FROM Parish.Funeral WHERE Code LIKE N'$tag%') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'E13D-99' 'Cleanup: the test diocese, parishes, roles, rights, family, member, the entries of the five registers and the accounts' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$results | Where-Object { $_.Status -ne 'Pass' } | Format-List Id, Expected, Actual | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
