# End-to-end checks of Parish phase 7 step A (the councils, associations and communities and their members, P39 to P42) against a running Parish API and the
# development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase7-ministries.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with two parishes, a pastor of the diocese, a reader role with Read Only on Council (40) only, two administrators and a
# reader with sign-in (e-mails ending @e2e.catholicconnect.local, random passwords generated here) and one family with a member, and removes everything it created
# in the finally block. No existing row is changed.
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

$tag = "e7a$(Get-Random -Minimum 100000 -Maximum 999999)"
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
 (@DioceseId, @ParishId,  N'$($mail.admin)',  @pa, N'E2E', N'Admin$tag', 1, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)', @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.reader)', @pr, N'E2E', N'Reader', @ReaderRoleId, 1, 0, 0, 1),
 (@DioceseId, NULL,       N'$tag.pastor$domain', @pa, N'Paul', N'Pastor$tag', 6, 1, 0, 1, 0);
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @ReaderRoleId, 40, 2);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, StateId, ZipCode, CountryId) VALUES
 (@ParishId, N'$tag-F1', N'Mini$tag', N'5551110000', N'$tag.f1$domain', N'1 Family Road', N'Testville', @StateId, N'12345', 1);
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId) VALUES
 (@ParishId, (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F1'), N'$tag-M1', N'Anna', N'Mini$tag', '1980-01-01', 1, 1, 1, N'5551110001', 1);
SELECT CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1') AS varchar(12)) + '|' + CAST((SELECT Id FROM dbo.UserDetails WHERE Email = N'$tag.pastor$domain') AS varchar(12));
"@
    $ids = (Get-Scalar $setup).Split('|')
    $anna = [int]$ids[0]; $pastor = [int]$ids[1]

    $tokens = @{}
    $signIns = @()
    foreach ($who in @('admin', 'admin2', 'reader'))
    {
        $password = if ($who -eq 'reader') { $passReader } else { $passAdmin }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'E7A-01' 'Setup: the two administrators and the reader (Read Only on Council only) sign in' '200 x3' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region E7A-02 rights
    $r0 = Invoke-Api $BaseUrl 'GET' 'Council' 'GetMinistries' $null ''
    $r1 = Invoke-Api $BaseUrl 'GET' 'Council' 'GetMinistries' $null $tokens.reader
    $r2 = Invoke-Api $BaseUrl 'GET' 'Association' 'GetMinistries' $null $tokens.reader
    $r3 = Invoke-Api $BaseUrl 'POST' 'Council' 'SaveMinistry' @{ name = "Council$tag"; establishedOn = '2010-01-01'; isActive = $true } $tokens.reader
    Add-Case 'E7A-02' 'Rights: no token; the reader lists councils (Read Only), lists associations (no right), adds a council (Read Only)' '401; 200; 403; 403' "$($r0.Status); $($r1.Status); $($r2.Status); $($r3.Status)" ($r0.Status -eq 401 -and $r1.Status -eq 200 -and $r2.Status -eq 403 -and $r3.Status -eq 403)
    #endregion

    #region E7A-03 ministries
    $c1 = Invoke-Api $BaseUrl 'POST' 'Council' 'SaveMinistry' @{ name = "Pastoral$tag"; establishedOn = '2010-01-01'; isActive = $true; vision = 'One flock' } $tokens.admin
    $council = [int]$c1.Data
    $c2 = Invoke-Api $BaseUrl 'POST' 'Council' 'SaveMinistry' @{ name = "Pastoral$tag"; establishedOn = '2010-01-01'; isActive = $true } $tokens.admin
    $c3 = Invoke-Api $BaseUrl 'POST' 'Association' 'SaveMinistry' @{ name = "Pastoral$tag"; establishedOn = '2011-01-01'; isActive = $true } $tokens.admin
    $association = [int]$c3.Data
    $c4 = Invoke-Api $BaseUrl 'PUT' 'Council' 'UpdateMinistry' @{ id = $council; name = "Pastoral$tag"; establishedOn = '2010-02-01'; isActive = $true; mission = 'Serve' } $tokens.admin
    $c5 = Invoke-Api $BaseUrl 'GET' 'Council' 'GetMinistry' $null $tokens.reader "?id=$council"
    $c6 = Invoke-Api $BaseUrl 'GET' 'Council' 'GetMinistry' $null $tokens.admin2 "?id=$council"
    $c7 = Invoke-Api $BaseUrl 'POST' 'Council' 'SaveMinistry' @{ name = ''; establishedOn = '2999-01-01' } $tokens.admin
    Add-Case 'E7A-03' 'SaveMinistry a council; the same name again; the same name as an association; UpdateMinistry; GetMinistry by the reader and by parish two; an empty name and a future date' "201; 409 Council Name Already Exists.; 201; 200 Updated successfully.; 200 2010-02-01 One flock / Serve; 404; 400" "$($c1.Status); $($c2.Status) $($c2.Message); $($c3.Status); $($c4.Status) $($c4.Message); $($c5.Status) $($c5.Data.establishedOn) $($c5.Data.vision) / $($c5.Data.mission); $($c6.Status); $($c7.Status)" ($c1.Status -eq 201 -and $council -gt 0 -and $c2.Status -eq 409 -and $c2.Message -eq 'Council Name Already Exists.' -and $c3.Status -eq 201 -and $c4.Status -eq 200 -and $c4.Message -eq 'Updated successfully.' -and $c5.Status -eq 200 -and "$($c5.Data.establishedOn)".StartsWith('2010-02-01') -and $c5.Data.mission -eq 'Serve' -and $c6.Status -eq 404 -and $c7.Status -eq 400)
    #endregion

    #region E7A-04 options and the person search
    $o1 = Invoke-Api $BaseUrl 'GET' 'Council' 'GetMinistryOptions' $null $tokens.reader
    $p1 = Invoke-Api $BaseUrl 'GET' 'Council' 'SearchMinistryPeople' $null $tokens.reader "?personType=10&search=Mini$tag"
    $p2 = Invoke-Api $BaseUrl 'GET' 'Council' 'SearchMinistryPeople' $null $tokens.reader "?personType=6&search=Pastor$tag"
    $p3 = Invoke-Api $BaseUrl 'GET' 'Council' 'SearchMinistryPeople' $null $tokens.reader '?personType=7'
    Add-Case 'E7A-04' 'GetMinistryOptions (roles, member types); SearchMinistryPeople a member, a pastor of the diocese, a type 7' '200 8 roles, 4 types; 1 Anna; 1 Paul; 400' "$($o1.Status) $(@($o1.Data.managementRoles).Count) roles, $(@($o1.Data.personTypes).Count) types; $($p1.Data.totalCount) $(@($p1.Data.items)[0].name); $($p2.Data.totalCount) $(@($p2.Data.items)[0].name); $($p3.Status)" ($o1.Status -eq 200 -and @($o1.Data.managementRoles).Count -eq 8 -and @($o1.Data.personTypes).Count -eq 4 -and $p1.Data.totalCount -eq 1 -and @($p1.Data.items)[0].id -eq $anna -and $p2.Data.totalCount -eq 1 -and @($p2.Data.items)[0].id -eq $pastor -and $p3.Status -eq 400)
    #endregion

    #region E7A-05 members
    $m1 = Invoke-Api $BaseUrl 'POST' 'Council' 'SaveMinistryMember' @{ ministryId = $council; personType = 10; personId = $anna; managementRoleId = 1; dateFrom = '2011-01-01'; status = 1 } $tokens.admin
    $annaRow = [int]$m1.Data
    $m2 = Invoke-Api $BaseUrl 'POST' 'Council' 'SaveMinistryMember' @{ ministryId = $council; personType = 10; personId = $anna; managementRoleId = 1; dateFrom = '2012-01-01'; status = 1 } $tokens.admin
    $m3 = Invoke-Api $BaseUrl 'POST' 'Council' 'SaveMinistryMember' @{ ministryId = $council; personType = 6; personId = $pastor; managementRoleId = 2; dateFrom = '2011-01-01'; status = 1 } $tokens.admin
    $pastorRow = [int]$m3.Data
    $m4 = Invoke-Api $BaseUrl 'POST' 'Council' 'SaveMinistryMember' @{ ministryId = $council; personType = 10; personId = $anna; managementRoleId = 5; dateFrom = '2009-01-01'; status = 1 } $tokens.admin
    $m5 = Invoke-Api $BaseUrl 'POST' 'Council' 'SaveMinistryMember' @{ ministryId = $council; personType = 10; personId = $anna; managementRoleId = 5; dateFrom = '2011-01-01'; status = 3 } $tokens.admin
    $m6 = Invoke-Api $BaseUrl 'PUT' 'Council' 'UpdateMinistryMember' @{ id = $pastorRow; personType = 6; personId = $pastor; managementRoleId = 2; dateFrom = '2011-01-01'; dateTo = '2015-06-30'; status = 3 } $tokens.admin
    $m7 = Invoke-Api $BaseUrl 'POST' 'Council' 'SaveMinistryMember' @{ ministryId = $council; personType = 10; personId = $anna; managementRoleId = 5; dateFrom = '2011-01-01'; status = 1 } $tokens.reader
    $m8 = Invoke-Api $BaseUrl 'POST' 'Association' 'SaveMinistryMember' @{ ministryId = $council; personType = 10; personId = $anna; managementRoleId = 5; dateFrom = '2011-01-01'; status = 1 } $tokens.admin
    Add-Case 'E7A-05' 'SaveMinistryMember Anna as director; again; the pastor as president; joining before the establishment; Exit without a date; UpdateMinistryMember the pastor to Exit with a date; the reader adds; the council id through the association controller' '201; 409 Member Already Assigned To This Role.; 201; 422 Date Of Joining Cannot Be Before The Establishment Date.; 400; 200; 403; 404' "$($m1.Status); $($m2.Status) $($m2.Message); $($m3.Status); $($m4.Status) $($m4.Message); $($m5.Status); $($m6.Status); $($m7.Status); $($m8.Status)" ($m1.Status -eq 201 -and $m2.Status -eq 409 -and $m2.Message -eq 'Member Already Assigned To This Role.' -and $m3.Status -eq 201 -and $m4.Status -eq 422 -and $m4.Message -eq 'Date Of Joining Cannot Be Before The Establishment Date.' -and $m5.Status -eq 400 -and $m6.Status -eq 200 -and $m7.Status -eq 403 -and $m8.Status -eq 404)
    #endregion

    #region E7A-06 the lists
    $l1 = Invoke-Api $BaseUrl 'GET' 'Council' 'GetMinistries' $null $tokens.reader "?search=Pastoral$tag"
    $l2 = Invoke-Api $BaseUrl 'GET' 'Council' 'GetMinistryMembers' $null $tokens.reader "?ministryId=$council"
    $l3 = Invoke-Api $BaseUrl 'GET' 'Association' 'GetMinistries' $null $tokens.admin "?search=Pastoral$tag"
    $l4 = Invoke-Api $BaseUrl 'GET' 'Council' 'GetMinistries' $null $tokens.admin2 "?search=Pastoral$tag"
    $row = @($l1.Data.items)[0]; $rows = @($l2.Data)
    Add-Case 'E7A-06' 'GetMinistries councils (the director, the active count); GetMinistryMembers (active first, the Exit pastor last); the associations; parish two' "1 row, director Mini$tag, Anna, 1 active; Anna Director Active, Pastor President Exit; 1 association, 0 active; 0" "$($l1.Data.totalCount) row, director $($row.directorNames), $($row.activeMemberCount) active; $(($rows | ForEach-Object { "$($_.personName) $($_.managementRoleName) $($_.status)" }) -join ' / '); $($l3.Data.totalCount), $(@($l3.Data.items)[0].activeMemberCount); $($l4.Data.totalCount)" ($l1.Data.totalCount -eq 1 -and $row.directorNames -eq "Mini$tag, Anna" -and $row.activeMemberCount -eq 1 -and $rows.Count -eq 2 -and $rows[0].personId -eq $anna -and $rows[1].status -eq 3 -and $l3.Data.totalCount -eq 1 -and $l4.Data.totalCount -eq 0)
    #endregion

    #region E7A-07 an inactive ministry
    $i1 = Invoke-Api $BaseUrl 'PUT' 'Council' 'UpdateMinistry' @{ id = $council; name = "Pastoral$tag"; establishedOn = '2010-02-01'; isActive = $false } $tokens.admin
    $i2 = Invoke-Api $BaseUrl 'POST' 'Council' 'SaveMinistryMember' @{ ministryId = $council; personType = 10; personId = $anna; managementRoleId = 8; dateFrom = '2011-01-01'; status = 1 } $tokens.admin
    $i3 = Invoke-Api $BaseUrl 'DELETE' 'Council' 'DeleteMinistryMember' $null $tokens.admin "?id=$annaRow"
    $i4 = Invoke-Api $BaseUrl 'PUT' 'Council' 'UpdateMinistry' @{ id = $council; name = "Pastoral$tag"; establishedOn = '2010-02-01'; isActive = $true } $tokens.admin
    $i5 = Invoke-Api $BaseUrl 'DELETE' 'Council' 'DeleteMinistryMember' $null $tokens.admin "?id=$annaRow"
    Add-Case 'E7A-07' 'The council made inactive: add a member, remove Anna; made active again: remove Anna' '200; 409 This Ministry Is Inactive, So Its Members Cannot Be Changed.; 409; 200; 200 Deleted successfully.' "$($i1.Status); $($i2.Status) $($i2.Message); $($i3.Status); $($i4.Status); $($i5.Status) $($i5.Message)" ($i1.Status -eq 200 -and $i2.Status -eq 409 -and $i2.Message -eq 'This Ministry Is Inactive, So Its Members Cannot Be Changed.' -and $i3.Status -eq 409 -and $i4.Status -eq 200 -and $i5.Status -eq 200 -and $i5.Message -eq 'Deleted successfully.')
    #endregion

    #region E7A-08 delete
    $d1 = Invoke-Api $BaseUrl 'DELETE' 'Council' 'DeleteMinistry' $null $tokens.reader "?id=$council"
    $d2 = Invoke-Api $BaseUrl 'DELETE' 'Association' 'DeleteMinistry' $null $tokens.admin "?id=$council"
    $d3 = Invoke-Api $BaseUrl 'DELETE' 'Council' 'DeleteMinistry' $null $tokens.admin "?id=$council"
    $d4 = Invoke-Api $BaseUrl 'GET' 'Council' 'GetMinistry' $null $tokens.admin "?id=$council"
    $d5 = Get-Scalar "SELECT COUNT(*) FROM Parish.vw_MinistryMember WHERE MinistryId = $council AND IsDeleted = 0;"
    $d6 = Invoke-Api $BaseUrl 'DELETE' 'Community' 'DeleteMinistry' $null $tokens.admin "?id=$association"
    Add-Case 'E7A-08' 'DeleteMinistry: the reader; the council through the association controller; the admin; GetMinistry after; its live members; the association through the community controller' '403; 404; 200 Deleted successfully.; 404; 0; 404' "$($d1.Status); $($d2.Status); $($d3.Status) $($d3.Message); $($d4.Status); $d5; $($d6.Status)" ($d1.Status -eq 403 -and $d2.Status -eq 404 -and $d3.Status -eq 200 -and $d3.Message -eq 'Deleted successfully.' -and $d4.Status -eq 404 -and $d5 -eq '0' -and $d6.Status -eq 404)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DECLARE @GoneMinistries TABLE (Id int PRIMARY KEY); INSERT INTO @GoneMinistries SELECT g.Id FROM Parish.vw_Ministry AS g INNER JOIN dbo.Parish AS p ON p.Id = g.ParishId WHERE p.DioceseId = @DioceseId;
DECLARE @GoneMembers TABLE (Id int PRIMARY KEY); INSERT INTO @GoneMembers SELECT mm.Id FROM Parish.vw_MinistryMember AS mm WHERE mm.MinistryId IN (SELECT Id FROM @GoneMinistries);
DELETE FROM Parish.AssociationMember WHERE Id IN (SELECT Id FROM @GoneMembers); DELETE FROM Parish.CouncilMember WHERE Id IN (SELECT Id FROM @GoneMembers); DELETE FROM Parish.CommunityMember WHERE Id IN (SELECT Id FROM @GoneMembers);
DELETE FROM Parish.MinistryMemberKey WHERE Id IN (SELECT Id FROM @GoneMembers);
DELETE FROM Parish.Association WHERE Id IN (SELECT Id FROM @GoneMinistries); DELETE FROM Parish.Council WHERE Id IN (SELECT Id FROM @GoneMinistries); DELETE FROM Parish.Community WHERE Id IN (SELECT Id FROM @GoneMinistries);
DELETE FROM Parish.MinistryKey WHERE Id IN (SELECT Id FROM @GoneMinistries);
DELETE m FROM Parish.Member AS m INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId WHERE p.DioceseId = @DioceseId;
DELETE f FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @DioceseId;
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.vw_Ministry WHERE Name LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.Member WHERE Code LIKE N'$tag%') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'E7A-99' 'Cleanup: the test diocese, parishes, role, rights, family, member, ministries, members and accounts are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
