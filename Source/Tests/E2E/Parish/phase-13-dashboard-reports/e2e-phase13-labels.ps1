# End-to-end checks of Parish phase 13 step E (the mailing labels) against a running Parish API and the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase13-labels.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with two parishes, two administrators, two roles (Read Only on the Mailing Labels; the Member Directories only) with one
# user each, a pastor with a profile address, a staff user, four families (a mailing address abroad, an inactive and a deleted one), members, religious men and
# women and 3,001 generated families of the second parish (e-mails ending @e2e.catholicconnect.local, random passwords generated here), and removes everything it
# created in the finally block. No existing row is changed.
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

$tag = "e13e$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passOther = New-Password
$mail = @{ admin = "$tag.admin$domain"; admin2 = "$tag.admin2$domain"; viewer = "$tag.viewer$domain"; outsider = "$tag.outsider$domain" }
$tokens = @{}

# The labels of an answer as "addressTo | line1 | line2 | cityLine | country" (empty parts left out) separated by " / ".
function Get-Labels($answer)
{
    return (@($answer.Data) | ForEach-Object { (@($_.addressTo, $_.addressLine1, $_.addressLine2, $_.cityLine, $_.countryName) | Where-Object { $_ }) -join ' | ' }) -join ' / '
}

try
{
    #region Setup
    $setup = @"
DECLARE @StateId int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id);
DECLARE @OtherCountry int = (SELECT TOP (1) Id FROM dbo.Country WHERE Id <> 1 ORDER BY Id);
DECLARE @Designation int = (SELECT TOP (1) Id FROM dbo.Designation ORDER BY Id);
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
 (@DioceseId, @ParishId,  N'$($mail.outsider)', @po, N'E2E', N'Outsider', @OutsiderRoleId, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$tag.pastor$domain', @po, N'Paul', N'Pastor', 6, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$tag.staff$domain',  @po, N'Sue', N'Staffer', 7, 1, 0, 0, 1);
DECLARE @PastorId int = (SELECT Id FROM dbo.UserDetails WHERE Email = N'$tag.pastor$domain');
DECLARE @StaffUserId int = (SELECT Id FROM dbo.UserDetails WHERE Email = N'$tag.staff$domain');
UPDATE dbo.Parish SET PastorId = @PastorId WHERE Id = @ParishId;
INSERT INTO Parish.UserProfile (UserId, MailingAddressLine1, MailingCity, MailingStateId, MailingCountryId, MailingZipCode, IsPhysicalSameAsMailing)
VALUES (@PastorId, N'1 Rectory Lane', N'Testville', @StateId, 1, N'12345', 1);
INSERT INTO Parish.Staff (UserId, ParishId, Code, DateOfBirth, BloodGroupId) VALUES (@StaffUserId, @ParishId, N'$tag-S1', '1980-01-01', 1);
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @ViewerRoleId, 71, 2), (@ParishId, @OutsiderRoleId, 76, 2);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId, IsMailingSameAsPhysical,
                           MailingAddressLine1, MailingCity, MailingCountryId, MailingZipCode, RegisteredOn, IsActive, IsDeleted) VALUES
 (@ParishId, N'$tag-F1', N'Alpha', N'5550001000', N'$tag.f1$domain', N'1 Main St', N'Apt 2', N'Testville', @StateId, N'12345', 1, 1, NULL, NULL, NULL, NULL, '2020-01-01', 1, 0),
 (@ParishId, N'$tag-F2', N'Beta', N'5550002000', N'$tag.f2$domain', N'2 Main St', NULL, N'Testville', @StateId, N'12345', 1, 0, N'9 Abroad Rd', N'Faraway', @OtherCountry, N'999', '2020-01-01', 1, 0),
 (@ParishId, N'$tag-F3', N'Gamma', N'5550003000', N'$tag.f3$domain', N'3 Main St', NULL, N'Testville', @StateId, N'12345', 1, 1, NULL, NULL, NULL, NULL, '2020-01-01', 0, 0),
 (@ParishId, N'$tag-F4', N'Delta', N'5550004000', N'$tag.f4$domain', N'4 Main St', NULL, N'Testville', @StateId, N'12345', 1, 1, NULL, NULL, NULL, NULL, '2020-01-01', 1, 1);
DECLARE @F1 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F1'), @F2 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F2');
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, IsActive) VALUES
 (@ParishId, @F1, N'$tag-M1', N'Ann', N'Alpha', '1980-01-01', 1, 1, 1, N'5550001111', 1, 1),
 (@ParishId, @F1, N'$tag-M2', N'Al', N'Alpha', '1981-01-01', 0, 1, 1, N'5550001112', 1, 1),
 (@ParishId, @F2, N'$tag-M3', N'Old', N'Beta', '1940-01-01', 0, 1, 1, N'5550002111', 1, 0);
UPDATE Parish.Family SET HeadMemberId = (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1') WHERE Id = @F1;
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, ParishId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, StateId, ZipCode, CountryId, IsMailingSameAsPhysical, HasPortalAccess) VALUES
 (8, @DioceseId, @ParishId, N'Ben', N'Brother', '1970-01-01', @Designation, N'555', N'$tag.r1$domain', N'7 Friary Rd', N'Testville', NULL, N'12345', 1, 1, 0),
 (9, @DioceseId, @ParishId, N'Sara', N'Sister', '1971-01-01', @Designation, N'555', N'$tag.r2$domain', N'8 Convent Rd', N'Testville', NULL, N'12345', 1, 1, 0),
 (8, @DioceseId, @Parish2Id, N'Oto', N'Other', '1972-01-01', @Designation, N'555', N'$tag.r3$domain', N'9 Other Rd', N'Otherville', NULL, N'12346', 1, 1, 0);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, StateId, ZipCode, CountryId, IsMailingSameAsPhysical, RegisteredOn)
SELECT TOP (3001) @Parish2Id, N'$tag-X' + CAST(ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS nvarchar(10)), N'Bulk', N'5550009999',
       N'$tag.x' + CAST(ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS nvarchar(10)) + N'$domain', N'1 Bulk St', N'Otherville', @StateId, N'12346', 1, 1, '2020-01-01'
FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b;
SELECT 1;
"@
    $null = Get-Scalar $setup
    $state = Get-Scalar "SELECT TOP (1) Name FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id"
    $country = Get-Scalar "SELECT TOP (1) Name FROM dbo.Country WHERE Id <> 1 ORDER BY Id"

    $signIns = @()
    foreach ($who in @('admin', 'admin2', 'viewer', 'outsider'))
    {
        $password = if ($who -like 'admin*') { $passAdmin } else { $passOther }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'E13E-01' 'Setup: two administrators, a Read Only role on the Mailing Labels and a role with the Member Directories only sign in' '200 x4' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region E13E-02 rights
    $r0 = Invoke-Api $BaseUrl 'GET' 'MailingLabel' 'GetMailingLabels' $null '' '?target=1&format=1'
    $r1 = Invoke-Api $BaseUrl 'GET' 'MailingLabel' 'GetMailingLabels' $null $tokens.outsider '?target=1&format=1'
    $r2 = Invoke-Api $BaseUrl 'GET' 'MailingLabel' 'GetMailingLabels' $null $tokens.viewer '?target=1&format=1'
    $text = "$($r0.Status); $($r1.Status); $($r2.Status)"
    Add-Case 'E13E-02' 'Rights: no token; a right on a report only; Read Only on the Mailing Labels' '401; 403; 200' $text ($text -eq '401; 403; 200')
    #endregion

    #region E13E-03 families with the address
    $f1 = Invoke-Api $BaseUrl 'GET' 'MailingLabel' 'GetMailingLabels' $null $tokens.admin '?target=1&format=1'
    $text = Get-Labels $f1
    $expected = "To the Alpha Family | 1 Main St | Apt 2 | Testville, $state 12345 / To the Beta Family | 9 Abroad Rd | Faraway, 999 | $country"
    Add-Case 'E13E-03' 'Families, format 1: one label per live active family by name (an inactive and a deleted family left out), the physical address with the state name, a mailing address abroad with its country' $expected $text ($text -eq $expected)
    #endregion

    #region E13E-04 families in the other formats
    $f2 = Invoke-Api $BaseUrl 'GET' 'MailingLabel' 'GetMailingLabels' $null $tokens.admin '?target=1&format=2'
    $f4 = Invoke-Api $BaseUrl 'GET' 'MailingLabel' 'GetMailingLabels' $null $tokens.admin '?target=1&format=4'
    $f5 = Invoke-Api $BaseUrl 'GET' 'MailingLabel' 'GetMailingLabels' $null $tokens.admin '?target=1&format=5'
    $text = "format 2: $(Get-Labels $f2) || format 4: $(Get-Labels $f4) || format 5: $(Get-Labels $f5)"
    $expected = "format 2: Ann Alpha | 1 Main St | Apt 2 | Testville, $state 12345 / To the Beta Family | 9 Abroad Rd | Faraway, 999 | $country || format 4: To the Alpha Family / To the Beta Family || format 5: Alpha / Beta"
    Add-Case 'E13E-04' 'Families, formats 2, 4 and 5: the head of the family (the family without a head), the family line without the address, the family name only' $expected $text ($text -eq $expected)
    #endregion

    #region E13E-05 members
    $m2 = Invoke-Api $BaseUrl 'GET' 'MailingLabel' 'GetMailingLabels' $null $tokens.admin '?target=2&format=2'
    $m3 = Invoke-Api $BaseUrl 'GET' 'MailingLabel' 'GetMailingLabels' $null $tokens.admin '?target=2&format=3'
    $m1 = Invoke-Api $BaseUrl 'GET' 'MailingLabel' 'GetMailingLabels' $null $tokens.admin '?target=2&format=1'
    $text = "format 2: $(Get-Labels $m2) || format 3: $(Get-Labels $m3) || format 1: $(Get-Labels $m1)"
    $expected = "format 2: Al Alpha | 1 Main St | Apt 2 | Testville, $state 12345 / Ann Alpha | 1 Main St | Apt 2 | Testville, $state 12345 || format 3: Al Alpha / Ann Alpha || format 1: To the Alpha Family | 1 Main St | Apt 2 | Testville, $state 12345"
    Add-Case 'E13E-05' 'Members: one label per active member with the family address (an inactive member left out), the name only, and a family format gives one label per family with an active member (the legacy printed one per member)' $expected $text ($text -eq $expected)
    #endregion

    #region E13E-06 staff, clergy, religious
    $s3 = Invoke-Api $BaseUrl 'GET' 'MailingLabel' 'GetMailingLabels' $null $tokens.admin '?target=3&format=3'
    $c2 = Invoke-Api $BaseUrl 'GET' 'MailingLabel' 'GetMailingLabels' $null $tokens.admin '?target=4&format=2'
    $b2 = Invoke-Api $BaseUrl 'GET' 'MailingLabel' 'GetMailingLabels' $null $tokens.admin '?target=5&format=2'
    $w2 = Invoke-Api $BaseUrl 'GET' 'MailingLabel' 'GetMailingLabels' $null $tokens.admin '?target=6&format=2'
    $text = "staff: $(Get-Labels $s3) || clergy: $(Get-Labels $c2) || men: $(Get-Labels $b2) || women: $(Get-Labels $w2)"
    $expected = "staff: Sue Staffer || clergy: Paul Pastor | 1 Rectory Lane | Testville, $state 12345 || men: Ben Brother | 7 Friary Rd | Testville, 12345 || women: Sara Sister | 8 Convent Rd | Testville, 12345"
    Add-Case 'E13E-06' 'Staff (name only), clergy (the pastor with the mailing address of the user profile), religious men and women of the parish (another parish''s brother left out)' $expected $text ($text -eq $expected)
    #endregion

    #region E13E-07 validation
    $v1 = Invoke-Api $BaseUrl 'GET' 'MailingLabel' 'GetMailingLabels' $null $tokens.admin '?target=3&format=1'
    $v2 = Invoke-Api $BaseUrl 'GET' 'MailingLabel' 'GetMailingLabels' $null $tokens.admin '?target=6&format=5'
    $v3 = Invoke-Api $BaseUrl 'GET' 'MailingLabel' 'GetMailingLabels' $null $tokens.admin '?target=7&format=1'
    $v4 = Invoke-Api $BaseUrl 'GET' 'MailingLabel' 'GetMailingLabels' $null $tokens.admin '?target=1&format=0'
    $text = "staff family format: $($v1.Status) $((@($v1.Body.errors) | ForEach-Object { $_.message }) -join ' '); women family name: $($v2.Status); target 7: $($v3.Status); format 0: $($v4.Status)"
    $expected = 'staff family format: 400 The Selected Label Format Is Only Available For Families And Members.; women family name: 400; target 7: 400; format 0: 400'
    Add-Case 'E13E-07' 'Validation: a family format for a target without families refused with its message; an unknown target or format refused' $expected $text ($text -eq $expected)
    #endregion

    #region E13E-08 limit and parish scope
    $l1 = Invoke-Api $BaseUrl 'GET' 'MailingLabel' 'GetMailingLabels' $null $tokens.admin2 '?target=1&format=5'
    $l2 = Invoke-Api $BaseUrl 'GET' 'MailingLabel' 'GetMailingLabels' $null $tokens.admin2 '?target=5&format=2'
    $l3 = Invoke-Api $BaseUrl 'GET' 'MailingLabel' 'GetMailingLabels' $null $tokens.admin2 '?target=2&format=2'
    $text = "3,001 families: $($l1.Status) $($l1.Message); men: $(Get-Labels $l2); members: $($l3.Status) $(@($l3.Data).Count)"
    $expected = "3,001 families: 422 Too Many Labels To Print At Once (More Than 3,000). Choose A Smaller Group.; men: Oto Other | 9 Other Rd | Otherville, 12346; members: 200 0"
    Add-Case 'E13E-08' 'Limit and parish scope: more than 3,000 labels refused with the API message; the administrator of parish two sees only the own religious men; no member is an empty success' $expected $text ($text -eq $expected)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DELETE FROM dbo.ReligiousPerson WHERE DioceseId = @DioceseId;
DELETE s FROM Parish.Staff AS s INNER JOIN dbo.Parish AS p ON p.Id = s.ParishId WHERE p.DioceseId = @DioceseId;
DELETE up FROM Parish.UserProfile AS up INNER JOIN dbo.UserDetails AS u ON u.Id = up.UserId WHERE u.Email LIKE N'$tag.%$domain';
UPDATE f SET HeadMemberId = NULL FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.Member AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.Family AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @DioceseId;
UPDATE dbo.Parish SET PastorId = NULL WHERE DioceseId = @DioceseId;
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.Family WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.Member WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.Staff WHERE Code LIKE N'$tag%')
     + (SELECT COUNT(*) FROM dbo.ReligiousPerson WHERE Email LIKE N'$tag.%$domain') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'E13E-99' 'Cleanup: the test diocese, parishes, roles, rights, families, members, staff, profile, religious people and accounts' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$results | Where-Object { $_.Status -ne 'Pass' } | Format-List Id, Expected, Actual | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
