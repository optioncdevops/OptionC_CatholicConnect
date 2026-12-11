# End-to-end checks of Parish phase 7 step B (the programs) against a running Parish API and the development database, and of the removal of Base Community
# (owner request 2026-12-08, script 851: the Base Community endpoints are gone, the family form has no Base Community, a family update keeps the stored value).
# Replaces e2e-phase7-basecommunity-programs.ps1.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase7-programs.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with two parishes, a reader role with Read Only on Programs (106) only, two administrators and a reader with sign-in
# (e-mails ending @e2e.catholicconnect.local, random passwords generated here), one family with two members that belongs to a base community written directly
# in the database (the data script 851 keeps), and removes everything it created in the finally block. No existing row is changed.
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

function Get-Scalar([string]$query) { return (Invoke-Sql $query | Where-Object { $_ -and $_.Trim() } | Select-Object -Last 1).Trim() }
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

$tag = "e7b$(Get-Random -Minimum 100000 -Maximum 999999)"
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
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E Reader $tag', 2, 0, @ParishId);
DECLARE @ReaderRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId,  N'$($mail.admin)',  @pa, N'E2E', N'Admin', 1, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)', @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.reader)', @pr, N'E2E', N'Reader', @ReaderRoleId, 1, 0, 0, 1);
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @ReaderRoleId, 106, 2);
INSERT INTO Parish.BaseCommunity (ParishId, Name, AreaCovered, EstablishedOn) VALUES (@ParishId, N'Ward $tag', N'North', '2005-01-01');
DECLARE @CommunityId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, StateId, ZipCode, CountryId, BaseCommunityId) VALUES
 (@ParishId, N'$tag-F1', N'Ward$tag', N'5551110000', N'$tag.f1$domain', N'1 Family Road', N'Testville', @StateId, N'12345', 1, @CommunityId);
DECLARE @FamilyId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId) VALUES
 (@ParishId, @FamilyId, N'$tag-M1', N'Anna', N'Ward$tag', '1980-01-01', 1, 1, 1, N'5551110001', 1),
 (@ParishId, @FamilyId, N'$tag-M2', N'Ben', N'Ward$tag', '1982-01-01', 0, 1, 1, N'5551110002', 1);
UPDATE Parish.Family SET HeadMemberId = (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1') WHERE Id = @FamilyId;
SELECT CAST(@FamilyId AS varchar(12)) + '|' + CAST(@CommunityId AS varchar(12)) + '|' + CAST(@StateId AS varchar(12));
"@
    $ids = (Get-Scalar $setup).Split('|')
    $family = [int]$ids[0]; $community = [int]$ids[1]; $stateId = [int]$ids[2]

    $tokens = @{}
    $signIns = @()
    foreach ($who in @('admin', 'admin2', 'reader'))
    {
        $password = if ($who -eq 'reader') { $passReader } else { $passAdmin }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'E7B-01' 'Setup: the two administrators and the reader (Read Only on Programs only) sign in' '200 x3' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region E7B-02 rights
    $r0 = Invoke-Api $BaseUrl 'GET' 'ParishProgram' 'GetPrograms' $null ''
    $r1 = Invoke-Api $BaseUrl 'GET' 'ParishProgram' 'GetPrograms' $null $tokens.reader
    $r2 = Invoke-Api $BaseUrl 'POST' 'ParishProgram' 'SaveProgram' @{ name = "Reader $tag"; establishedOn = '2020-01-01'; status = 1 } $tokens.reader
    Add-Case 'E7B-02' 'Rights: no token; the reader lists programs (Read Only); the reader adds a program (Read Only)' '401; 200; 403' "$($r0.Status); $($r1.Status); $($r2.Status)" ($r0.Status -eq 401 -and $r1.Status -eq 200 -and $r2.Status -eq 403)
    #endregion

    #region E7B-03 Base Community removed (script 851)
    $b1 = Invoke-Api $BaseUrl 'GET' 'BaseCommunity' 'GetBaseCommunities' $null $tokens.admin
    $b2 = Invoke-Api $BaseUrl 'GET' 'BaseCommunityActivity' 'GetActivities' $null $tokens.admin "?parentId=$community"
    $b3 = Invoke-Api $BaseUrl 'GET' 'Family' 'GetFamilyOptions' $null $tokens.admin
    $b4 = Invoke-Api $BaseUrl 'GET' 'Family' 'GetFamily' $null $tokens.admin "?id=$family"
    $b5 = Invoke-Api $BaseUrl 'PUT' 'Family' 'UpdateFamily' @{ id = $family; name = "Ward$tag"; homePhone = '5551110000'; email = "$tag.f1$domain"; addressLine1 = '2 Family Road'; city = 'Testville'; stateId = $stateId; zipCode = '12345'; countryId = 1; isMailingSameAsPhysical = $true; isActive = $true } $tokens.admin
    $kept = Get-Scalar "SELECT CAST(ISNULL(BaseCommunityId, 0) AS varchar(12)) FROM Parish.Family WHERE Id = $family;"
    $menu = Get-Scalar "SELECT CAST(IsActive AS varchar(1)) FROM Parish.ModuleFeature WHERE Id = 44;"
    $optionsHasField = $null -ne $b3.Data -and @($b3.Data.PSObject.Properties.Name) -contains 'baseCommunities'
    $familyHasField = $null -ne $b4.Data -and @($b4.Data.family.PSObject.Properties.Name) -contains 'baseCommunityId'
    Add-Case 'E7B-03' 'Base Community removed: its endpoints; the family options and the family row have no base community; UpdateFamily keeps the stored base community; menu 44 inactive' "404; 404; 200 no field; 200 no field; 200, kept $community; 0" "$($b1.Status); $($b2.Status); $($b3.Status) $(if ($optionsHasField) { 'field' } else { 'no field' }); $($b4.Status) $(if ($familyHasField) { 'field' } else { 'no field' }); $($b5.Status), kept $kept; $menu" ($b1.Status -eq 404 -and $b2.Status -eq 404 -and $b3.Status -eq 200 -and -not $optionsHasField -and $b4.Status -eq 200 -and -not $familyHasField -and $b5.Status -eq 200 -and $kept -eq "$community" -and $menu -eq '0')
    #endregion

    #region E7B-04 programs
    $g1 = Invoke-Api $BaseUrl 'POST' 'ParishProgram' 'SaveProgram' @{ name = "Youth $tag"; establishedOn = '2030-01-01'; status = 1; vision = 'Grow' } $tokens.admin
    $program = [int]$g1.Data
    $g2 = Invoke-Api $BaseUrl 'POST' 'ParishProgram' 'SaveProgram' @{ name = "Youth $tag"; establishedOn = '2020-01-01'; status = 1 } $tokens.admin
    $g3 = Invoke-Api $BaseUrl 'POST' 'ParishProgram' 'SaveProgram' @{ name = "Other $tag"; establishedOn = '2020-01-01'; status = 4 } $tokens.admin
    $g4 = Invoke-Api $BaseUrl 'PUT' 'ParishProgram' 'UpdateProgram' @{ id = $program; name = "Youth $tag"; establishedOn = '2020-01-01'; status = 2; mission = 'Serve' } $tokens.admin
    $g5 = Invoke-Api $BaseUrl 'GET' 'ParishProgram' 'GetPrograms' $null $tokens.admin "?search=Youth%20$tag&sortBy=status"
    $g6 = Invoke-Api $BaseUrl 'GET' 'ParishProgram' 'GetProgram' $null $tokens.admin2 "?id=$program"
    $g7 = Invoke-Api $BaseUrl 'DELETE' 'ParishProgram' 'DeleteProgram' $null $tokens.admin2 "?id=$program"
    $g8 = Invoke-Api $BaseUrl 'DELETE' 'ParishProgram' 'DeleteProgram' $null $tokens.admin "?id=$program"
    $g9 = Invoke-Api $BaseUrl 'GET' 'ParishProgram' 'GetProgram' $null $tokens.admin "?id=$program"
    $prow = @($g5.Data.items)[0]
    Add-Case 'E7B-04' 'SaveProgram (a future date); the same name; status 4; UpdateProgram; GetPrograms; parish two reads and deletes it; the admin deletes it; GetProgram after' '201; 409 Program Name Already Exists.; 400; 200; 1 row status 2 Grow / Serve; 404; 404; 200 Deleted successfully.; 404' "$($g1.Status); $($g2.Status) $($g2.Message); $($g3.Status); $($g4.Status); $($g5.Data.totalCount) row status $($prow.status) $($prow.vision) / $($prow.mission); $($g6.Status); $($g7.Status); $($g8.Status) $($g8.Message); $($g9.Status)" ($g1.Status -eq 201 -and $g2.Status -eq 409 -and $g2.Message -eq 'Program Name Already Exists.' -and $g3.Status -eq 400 -and $g4.Status -eq 200 -and $g5.Data.totalCount -eq 1 -and $prow.status -eq 2 -and $prow.mission -eq 'Serve' -and $g6.Status -eq 404 -and $g7.Status -eq 404 -and $g8.Status -eq 200 -and $g8.Message -eq 'Deleted successfully.' -and $g9.Status -eq 404)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
UPDATE f SET BaseCommunityId = NULL, HeadMemberId = NULL FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE b FROM Parish.BaseCommunity AS b INNER JOIN dbo.Parish AS p ON p.Id = b.ParishId WHERE p.DioceseId = @DioceseId;
DELETE g FROM Parish.ParishProgram AS g INNER JOIN dbo.Parish AS p ON p.Id = g.ParishId WHERE p.DioceseId = @DioceseId;
DELETE m FROM Parish.Member AS m INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId WHERE p.DioceseId = @DioceseId;
DELETE f FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @DioceseId;
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.BaseCommunity WHERE Name LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.ParishProgram WHERE Name LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.Member WHERE Code LIKE N'$tag%') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'E7B-99' 'Cleanup: the test diocese, parishes, role, rights, family, members, base community, programs and accounts are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
