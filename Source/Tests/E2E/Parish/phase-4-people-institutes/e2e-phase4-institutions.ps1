# End-to-end checks of Parish phase 4 step C (Institutions and their office bearers) against a running Parish API and the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase4-institutions.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with two parishes, a reader role with Read Only on Institutions, two administrators, a reader and a pastor of the diocese
# (e-mails ending @e2e.catholicconnect.local, random passwords generated here), a family and a member in each parish and a religious woman of parish one, and
# removes everything it created in the finally block. No existing row is changed.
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

function New-Institution([hashtable]$changes = @{})
{
    $institution = @{ code = "$tag-S1"; name = "E2E School $tag"; isManagedByParish = $true; startedOn = '1990-01-01'; establishedOn = '1991-06-01'; motto = 'Learn And Serve';
                      addressLine1 = '1 School Road'; city = 'Testville'; stateId = $stateId; countryId = 1; zipCode = '12345'; mobile = '(555) 123-4567'; email = $mail.s1 }
    foreach ($key in $changes.Keys) { $institution[$key] = $changes[$key] }
    return $institution
}

function Edit-Copy([hashtable]$source, [hashtable]$changes)
{
    $copy = $source.Clone()
    foreach ($key in $changes.Keys) { $copy[$key] = $changes[$key] }
    return $copy
}
#endregion

$tag = "e4i$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passReader = New-Password
$mail = @{ admin = "$tag.admin$domain"; admin2 = "$tag.admin2$domain"; reader = "$tag.reader$domain"; pastor = "$tag.pastor$domain"; s1 = "$tag.s1$domain"; s2 = "$tag.s2$domain"; s3 = "$tag.s3$domain"; clare = "$tag.clare$domain" }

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
 (@DioceseId, @ParishId,  N'$($mail.admin)',  @pa, N'E2E', N'Admin',  1, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)', @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.reader)', @pr, N'E2E', N'Reader', @ReaderRoleId, 1, 0, 0, 1),
 (@DioceseId, NULL,       N'$($mail.pastor)', @pa, N'Paul', N'Pastor$tag', 6, 1, 0, 0, 0);
DECLARE @PastorId int = (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.pastor)');
-- The reader role: Read Only on Institutions (100).
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @ReaderRoleId, 100, 2);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId) VALUES
 (@ParishId,  N'$tag-F1', N'Zed$tag', N'5551110000', N'$tag.f1$domain', N'1 Family Road', N'Testville', N'12345', 1),
 (@Parish2Id, N'$tag-F2', N'Yod$tag', N'5552220000', N'$tag.f2$domain', N'2 Family Road', N'Otherville', N'12346', 1);
DECLARE @Family1 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F1'), @Family2 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F2');
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId) VALUES
 (@ParishId,  @Family1, N'$tag-M1', N'Zoe',  N'Zed$tag', '1980-01-01', 1, 1, 1, N'5551110001', 1),
 (@Parish2Id, @Family2, N'$tag-M2', N'Yuri', N'Yod$tag', '1981-01-01', 0, 1, 1, N'5552220001', 1);
SELECT CAST(@DioceseId AS varchar(12)) + '|' + CAST(@ParishId AS varchar(12)) + '|' + CAST(@Parish2Id AS varchar(12)) + '|' + CAST(@StateId AS varchar(12))
     + '|' + CAST(@PastorId AS varchar(12)) + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1') AS varchar(12)) + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M2') AS varchar(12));
"@
    $ids = (Get-Scalar $setup).Split('|')
    $dioceseId = [int]$ids[0]; $parishId = [int]$ids[1]; $parish2Id = [int]$ids[2]; $stateId = [int]$ids[3]; $pastorId = [int]$ids[4]; $member1 = [int]$ids[5]; $member2 = [int]$ids[6]

    $tokens = @{}
    $signIns = @()
    foreach ($who in @('admin', 'admin2', 'reader'))
    {
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $(if ($who -eq 'reader') { $passReader } else { $passAdmin }) } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    $sister = @{ firstName = 'Clare'; lastName = "Sister$tag"; dateOfBirth = '1975-04-05'; bloodGroupId = 1; designationId = 3; mobile = '(555) 444-5566'; email = $mail.clare; addressLine1 = '5 Convent Lane';
                 city = 'Testville'; stateId = $stateId; countryId = 1; zipCode = '12345'; isMailingSameAsPhysical = $true; hasPortalAccess = $false; isActive = $true; isLocked = $false; educations = @(); formations = @() }
    $c = Invoke-Api $BaseUrl 'POST' 'ReligiousWomen' 'SavePerson' $sister $tokens.admin
    $sisterId = [int]$c.Data
    Add-Case 'E4-50' 'Setup: the two administrators and the reader sign in; a religious woman of parish one is added' '200 x3, 201' "$($signIns -join ', '), $($c.Status)" (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0 -and $c.Status -eq 201)
    #endregion

    #region Access and options
    $r = Invoke-Api $BaseUrl 'GET' 'Institution' 'GetInstitutions' $null ''
    $o = Invoke-Api $BaseUrl 'GET' 'Institution' 'GetInstitutionOptions' $null $tokens.admin
    $roles = @($o.Data.managementRoles | ForEach-Object { $_.name })
    $types = @($o.Data.personTypes | ForEach-Object { $_.id })
    Add-Case 'E4-51' 'GetInstitutions without a token; GetInstitutionOptions: the 8 management roles in order, the member types 10, 6, 8, 9, the parish country' "401; 8 roles Director first, Member last; types 10,6,8,9; country 1" "$($r.Status); $($roles.Count) roles $($roles[0]) .. $($roles[-1]); types $($types -join ','); country $($o.Data.defaults.parishCountryId)" ($r.Status -eq 401 -and $o.Status -eq 200 -and $roles.Count -eq 8 -and $roles[0] -eq 'Director' -and $roles[-1] -eq 'Member' -and $roles -contains 'Treasurer' -and ($types -join ',') -eq '10,6,8,9' -and $o.Data.defaults.parishCountryId -eq 1)

    $r = Invoke-Api $BaseUrl 'POST' 'Institution' 'SaveInstitution' @{ code = '' } $tokens.admin
    $w = Invoke-Api $BaseUrl 'POST' 'Institution' 'SaveInstitution' (New-Institution @{ code = "$tag-X"; email = $mail.s3 }) $tokens.reader
    $x = Invoke-Api $BaseUrl 'GET' 'Institution' 'GetInstitutions' $null $tokens.reader
    Add-Case 'E4-52' 'An empty form; the reader (Read Only on Institutions) saves, then lists' '400; 403; 200' "$($r.Status); $($w.Status); $($x.Status)" ($r.Status -eq 400 -and $w.Status -eq 403 -and $x.Status -eq 200)
    #endregion

    #region Institutions
    $r = Invoke-Api $BaseUrl 'POST' 'Institution' 'SaveInstitution' (New-Institution @{ vision = 'A vision.'; website = 'https://school.example.org'; landline = '555 765 4321' }) $tokens.admin
    $schoolId = [int]$r.Data
    $g = Invoke-Api $BaseUrl 'GET' 'Institution' 'GetInstitution' $null $tokens.admin "?id=$schoolId"
    Add-Case 'E4-53' 'SaveInstitution by the Admin; GetInstitution reads it back with the state and country names' '201 Saved successfully.; the code, managed by the parish, the dates, the vision, the website, a state name' "$($r.Status) $($r.Message); $($g.Data.code), managed $($g.Data.isManagedByParish), $($g.Data.startedOn) / $($g.Data.establishedOn), $($g.Data.vision), $($g.Data.website), state $($g.Data.stateName)" ($r.Status -eq 201 -and $r.Message -eq 'Saved successfully.' -and $g.Data.code -eq "$tag-S1" -and $g.Data.isManagedByParish -eq $true -and ([string]$g.Data.startedOn).StartsWith('1990-01-01') -and $g.Data.vision -eq 'A vision.' -and $g.Data.website -eq 'https://school.example.org' -and $g.Data.stateName)

    $r = Invoke-Api $BaseUrl 'POST' 'Institution' 'SaveInstitution' (New-Institution @{ email = $mail.s2 }) $tokens.admin
    $w = Invoke-Api $BaseUrl 'POST' 'Institution' 'SaveInstitution' (New-Institution @{ code = "$tag-S2" }) $tokens.admin
    $x = Invoke-Api $BaseUrl 'POST' 'Institution' 'SaveInstitution' (New-Institution @{ code = "$tag-S2"; email = $mail.s2; stateId = $null }) $tokens.admin
    $y = Invoke-Api $BaseUrl 'POST' 'Institution' 'SaveInstitution' (New-Institution @{ code = "$tag-S2"; email = $mail.s2; establishedOn = '1989-01-01' }) $tokens.admin
    Add-Case 'E4-54' 'Rules: the same code; the same e-mail; no state for a country with states; established before the start' '409 An Institution With This Id Already Exists., 409 An Institution With This Email Already Exists., 422 State Is Required For The Selected Country., 400' "$($r.Status) $($r.Message), $($w.Status) $($w.Message), $($x.Status) $($x.Message), $($y.Status)" ($r.Status -eq 409 -and $r.Message -eq 'An Institution With This Id Already Exists.' -and $w.Status -eq 409 -and $w.Message -eq 'An Institution With This Email Already Exists.' -and $x.Status -eq 422 -and $x.Message -eq 'State Is Required For The Selected Country.' -and $y.Status -eq 400)

    $a = Invoke-Api $BaseUrl 'GET' 'Institution' 'GetInstitution' $null $tokens.admin2 "?id=$schoolId"
    $b = Invoke-Api $BaseUrl 'PUT' 'Institution' 'UpdateInstitution' ((New-Institution) + @{ id = $schoolId }) $tokens.admin2
    $d = Invoke-Api $BaseUrl 'DELETE' 'Institution' 'DeleteInstitution' $null $tokens.admin2 "?id=$schoolId"
    $e = Invoke-Api $BaseUrl 'POST' 'Institution' 'SaveInstitution' (New-Institution) $tokens.admin2
    $otherId = [int]$e.Data
    Add-Case 'E4-55' 'Scope: parish two cannot read, update or delete the school of parish one; the same code and e-mail are free in parish two' '404, 404, 404, 201' "$($a.Status), $($b.Status), $($d.Status), $($e.Status)" ($a.Status -eq 404 -and $b.Status -eq 404 -and $d.Status -eq 404 -and $e.Status -eq 201)

    $s2 = Invoke-Api $BaseUrl 'POST' 'Institution' 'SaveInstitution' (New-Institution @{ code = "$tag-S2"; email = $mail.s2; name = "A Clinic $tag"; isManagedByParish = $false; city = 'Bayside' }) $tokens.admin
    $clinicId = [int]$s2.Data
    $u = Invoke-Api $BaseUrl 'PUT' 'Institution' 'UpdateInstitution' ((New-Institution @{ name = "E2E High School $tag"; mission = 'A mission.' }) + @{ id = $schoolId }) $tokens.admin
    $v = Invoke-Api $BaseUrl 'PUT' 'Institution' 'UpdateInstitution' ((New-Institution @{ code = "$tag-S2" }) + @{ id = $schoolId }) $tokens.admin
    $g = Invoke-Api $BaseUrl 'GET' 'Institution' 'GetInstitution' $null $tokens.admin "?id=$schoolId"
    Add-Case 'E4-56' 'UpdateInstitution: renamed with a mission; taking the code of the clinic' '201 clinic; 200 Updated successfully.; 409; the new name and mission' "$($s2.Status); $($u.Status) $($u.Message); $($v.Status); $($g.Data.name), $($g.Data.mission)" ($s2.Status -eq 201 -and $u.Status -eq 200 -and $u.Message -eq 'Updated successfully.' -and $v.Status -eq 409 -and $g.Data.name -eq "E2E High School $tag" -and $g.Data.mission -eq 'A mission.')

    $l = Invoke-Api $BaseUrl 'GET' 'Institution' 'GetInstitutions' $null $tokens.admin '?pageNumber=1&pageSize=1&sortBy=code'
    $s = Invoke-Api $BaseUrl 'GET' 'Institution' 'GetInstitutions' $null $tokens.admin "?search=A%20Clinic"
    $m = Invoke-Api $BaseUrl 'GET' 'Institution' 'GetInstitutions' $null $tokens.admin '?sortBy=managedBy'
    $big = Invoke-Api $BaseUrl 'GET' 'Institution' 'GetInstitutions' $null $tokens.admin '?pageSize=100000'
    Add-Case 'E4-57' 'GetInstitutions: a page of 1 of 2 by code; the search by name; the sort by managed-by; an oversized page' '1 of 2, the school first; 1 found (the clinic); the clinic (not managed by the parish) first; 400' "$(@($l.Data.items).Count) of $($l.Data.totalCount), $(@($l.Data.items)[0].code); $($s.Data.totalCount) $(@($s.Data.items)[0].name); $(@($m.Data.items)[0].isManagedByParish); $($big.Status)" ($l.Status -eq 200 -and @($l.Data.items).Count -eq 1 -and $l.Data.totalCount -eq 2 -and @($l.Data.items)[0].code -eq "$tag-S1" -and $s.Data.totalCount -eq 1 -and @($m.Data.items)[0].isManagedByParish -eq $false -and $big.Status -eq 400)
    #endregion

    #region Person search
    $p1 = Invoke-Api $BaseUrl 'GET' 'InstitutionMember' 'SearchPeople' $null $tokens.admin "?personType=10&search=Zed$tag"
    $p2 = Invoke-Api $BaseUrl 'GET' 'InstitutionMember' 'SearchPeople' $null $tokens.admin "?personType=10&search=Yod$tag"
    $p3 = Invoke-Api $BaseUrl 'GET' 'InstitutionMember' 'SearchPeople' $null $tokens.admin "?personType=6&search=Pastor$tag"
    $p4 = Invoke-Api $BaseUrl 'GET' 'InstitutionMember' 'SearchPeople' $null $tokens.admin "?personType=9&search=Sister$tag"
    $p5 = Invoke-Api $BaseUrl 'GET' 'InstitutionMember' 'SearchPeople' $null $tokens.admin '?personType=7'
    Add-Case 'E4-58' 'SearchPeople: a member of the parish; a member of parish two; a pastor of the diocese; a religious woman of the parish; a type not of the list' '1 (Zed, code), 0, 1, 1, 400' "$($p1.Data.totalCount) ($(@($p1.Data.items)[0].name), $(@($p1.Data.items)[0].detail)), $($p2.Data.totalCount), $($p3.Data.totalCount), $($p4.Data.totalCount), $($p5.Status)" ($p1.Status -eq 200 -and $p1.Data.totalCount -eq 1 -and @($p1.Data.items)[0].id -eq $member1 -and @($p1.Data.items)[0].detail -eq "$tag-M1" -and $p2.Data.totalCount -eq 0 -and $p3.Data.totalCount -eq 1 -and @($p3.Data.items)[0].id -eq $pastorId -and $p4.Data.totalCount -eq 1 -and @($p4.Data.items)[0].id -eq $sisterId -and $p5.Status -eq 400)
    #endregion

    #region Office bearers
    $base = @{ institutionId = $schoolId; personType = 10; personId = $member1; managementRoleId = 2; dateFrom = '2010-01-01'; isActive = $true }
    $r = Invoke-Api $BaseUrl 'POST' 'InstitutionMember' 'SaveInstitutionMember' $base $tokens.admin
    $presidentId = [int]$r.Data
    $w = Invoke-Api $BaseUrl 'POST' 'InstitutionMember' 'SaveInstitutionMember' $base $tokens.admin
    $x = Invoke-Api $BaseUrl 'POST' 'InstitutionMember' 'SaveInstitutionMember' $base $tokens.reader
    $y = Invoke-Api $BaseUrl 'POST' 'InstitutionMember' 'SaveInstitutionMember' (Edit-Copy $base @{ managementRoleId = 5 }) $tokens.admin
    $z = Invoke-Api $BaseUrl 'POST' 'InstitutionMember' 'SaveInstitutionMember' @{ institutionId = $schoolId; personType = 6; personId = $pastorId; managementRoleId = 1; dateFrom = '2012-03-01'; isActive = $true } $tokens.admin
    $q = Invoke-Api $BaseUrl 'POST' 'InstitutionMember' 'SaveInstitutionMember' @{ institutionId = $schoolId; personType = 9; personId = $sisterId; managementRoleId = 7; dateFrom = '2015-05-01'; dateTo = '2018-05-01'; isActive = $false } $tokens.admin
    Add-Case 'E4-59' 'SaveInstitutionMember: a member as President; the same again; the reader; the same member as Secretary; the pastor as Director; the religious woman as Treasurer (closed, inactive)' '201 Saved successfully., 409 Member Already Assigned To This Role., 403, 201, 201, 201' "$($r.Status) $($r.Message), $($w.Status) $($w.Message), $($x.Status), $($y.Status), $($z.Status), $($q.Status)" ($r.Status -eq 201 -and $r.Message -eq 'Saved successfully.' -and $w.Status -eq 409 -and $w.Message -eq 'Member Already Assigned To This Role.' -and $x.Status -eq 403 -and $y.Status -eq 201 -and $z.Status -eq 201 -and $q.Status -eq 201)

    $a = Invoke-Api $BaseUrl 'POST' 'InstitutionMember' 'SaveInstitutionMember' (Edit-Copy $base @{ dateFrom = '1990-01-01' }) $tokens.admin
    $b = Invoke-Api $BaseUrl 'POST' 'InstitutionMember' 'SaveInstitutionMember' @{ institutionId = $schoolId; personType = 10; personId = $member2; managementRoleId = 8; dateFrom = '2010-01-01'; isActive = $true } $tokens.admin
    $c = Invoke-Api $BaseUrl 'POST' 'InstitutionMember' 'SaveInstitutionMember' @{ institutionId = $schoolId; personType = 6; personId = 2147483000; managementRoleId = 8; dateFrom = '2010-01-01'; isActive = $true } $tokens.admin
    $d = Invoke-Api $BaseUrl 'POST' 'InstitutionMember' 'SaveInstitutionMember' @{ institutionId = $schoolId; personType = 10; personId = $member1; managementRoleId = 99; dateFrom = '2010-01-01'; isActive = $true } $tokens.admin
    $e = Invoke-Api $BaseUrl 'POST' 'InstitutionMember' 'SaveInstitutionMember' @{ institutionId = $otherId; personType = 10; personId = $member1; managementRoleId = 8; dateFrom = '2010-01-01'; isActive = $true } $tokens.admin
    $f = Invoke-Api $BaseUrl 'POST' 'InstitutionMember' 'SaveInstitutionMember' @{ institutionId = $schoolId; personType = 10; personId = $member1; managementRoleId = 8; dateFrom = '2012-01-01'; dateTo = '2011-01-01'; isActive = $true } $tokens.admin
    Add-Case 'E4-60' 'Office bearer rules: Date From before the establishment date; a member of parish two; a pastor id that does not exist; an unknown role; an institution of parish two; Date To before Date From' '422 Date From Cannot Be Before The Establishment Date Of The Institution., 422 The Selected Member Is Not Valid For The Member Type., 422, 422 The Selected Role Is Not Valid., 404, 400' "$($a.Status) $($a.Message), $($b.Status) $($b.Message), $($c.Status), $($d.Status) $($d.Message), $($e.Status), $($f.Status)" ($a.Status -eq 422 -and $a.Message -eq 'Date From Cannot Be Before The Establishment Date Of The Institution.' -and $b.Status -eq 422 -and $b.Message -eq 'The Selected Member Is Not Valid For The Member Type.' -and $c.Status -eq 422 -and $d.Status -eq 422 -and $d.Message -eq 'The Selected Role Is Not Valid.' -and $e.Status -eq 404 -and $f.Status -eq 400)

    $l = Invoke-Api $BaseUrl 'GET' 'InstitutionMember' 'GetInstitutionMembers' $null $tokens.reader "?institutionId=$schoolId"
    $rows = @($l.Data)
    $u = Invoke-Api $BaseUrl 'PUT' 'InstitutionMember' 'UpdateInstitutionMember' @{ id = $presidentId; personType = 10; personId = $member1; managementRoleId = 2; dateFrom = '2011-02-01'; dateTo = '2020-12-31'; isActive = $false } $tokens.admin
    $g = Invoke-Api $BaseUrl 'GET' 'InstitutionMember' 'GetInstitutionMember' $null $tokens.admin "?id=$presidentId"
    $o2 = Invoke-Api $BaseUrl 'GET' 'InstitutionMember' 'GetInstitutionMember' $null $tokens.admin2 "?id=$presidentId"
    $o3 = Invoke-Api $BaseUrl 'GET' 'InstitutionMember' 'GetInstitutionMembers' $null $tokens.admin2 "?institutionId=$schoolId"
    Add-Case 'E4-61' 'GetInstitutionMembers (the reader may read): 4 rows, the active first with the names; the dates and status of the same row change (the legacy refused it); parish two cannot read the rows' '4 rows, active first, Director (the pastor) before President; 200 Updated successfully.; inactive, 2020-12-31; 404, 0 rows' "$($rows.Count) rows, first $($rows[0].managementRoleName) $($rows[0].personName), last active $($rows[-1].isActive); $($u.Status) $($u.Message); active $($g.Data.isActive), to $($g.Data.dateTo); $($o2.Status), $(@($o3.Data).Count)" ($l.Status -eq 200 -and $rows.Count -eq 4 -and $rows[0].managementRoleName -eq 'Director' -and $rows[0].personName -eq "Pastor$tag, Paul" -and $rows[-1].isActive -eq $false -and $u.Status -eq 200 -and $u.Message -eq 'Updated successfully.' -and $g.Data.isActive -eq $false -and ([string]$g.Data.dateTo).StartsWith('2020-12-31') -and $o2.Status -eq 404 -and @($o3.Data).Count -eq 0)

    $d = Invoke-Api $BaseUrl 'DELETE' 'InstitutionMember' 'DeleteInstitutionMember' $null $tokens.admin "?id=$presidentId"
    $again = Invoke-Api $BaseUrl 'DELETE' 'InstitutionMember' 'DeleteInstitutionMember' $null $tokens.admin "?id=$presidentId"
    $readd = Invoke-Api $BaseUrl 'POST' 'InstitutionMember' 'SaveInstitutionMember' $base $tokens.admin
    Add-Case 'E4-62' 'DeleteInstitutionMember; a second delete; the removed member added again in the same role (the legacy refused it)' '200 Deleted successfully., 404, 201' "$($d.Status) $($d.Message), $($again.Status), $($readd.Status)" ($d.Status -eq 200 -and $d.Message -eq 'Deleted successfully.' -and $again.Status -eq 404 -and $readd.Status -eq 201)

    $d = Invoke-Api $BaseUrl 'DELETE' 'Institution' 'DeleteInstitution' $null $tokens.admin "?id=$schoolId"
    $g = Invoke-Api $BaseUrl 'GET' 'Institution' 'GetInstitution' $null $tokens.admin "?id=$schoolId"
    $live = Get-Scalar "SELECT CAST(COUNT(*) AS varchar(12)) FROM Parish.InstitutionMember WHERE InstitutionId = $schoolId AND IsDeleted = 0;"
    $again = Invoke-Api $BaseUrl 'DELETE' 'Institution' 'DeleteInstitution' $null $tokens.admin "?id=$schoolId"
    $l = Invoke-Api $BaseUrl 'GET' 'Institution' 'GetInstitutions' $null $tokens.admin
    Add-Case 'E4-63' 'DeleteInstitution: the institution and its office bearers go together; a second delete finds nothing' '200 Deleted successfully.; 404; 0 live office bearers; 404; 1 institution left' "$($d.Status) $($d.Message); $($g.Status); $live; $($again.Status); $($l.Data.totalCount)" ($d.Status -eq 200 -and $d.Message -eq 'Deleted successfully.' -and $g.Status -eq 404 -and $live -eq '0' -and $again.Status -eq 404 -and $l.Data.totalCount -eq 1)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DELETE im FROM Parish.InstitutionMember AS im INNER JOIN Parish.Institution AS i ON i.Id = im.InstitutionId INNER JOIN dbo.Parish AS p ON p.Id = i.ParishId WHERE p.DioceseId = @DioceseId;
DELETE i FROM Parish.Institution AS i INNER JOIN dbo.Parish AS p ON p.Id = i.ParishId WHERE p.DioceseId = @DioceseId;
DELETE e FROM dbo.ReligiousPersonEducation AS e INNER JOIN dbo.ReligiousPerson AS rp ON rp.Id = e.PersonId WHERE rp.DioceseId = @DioceseId;
DELETE f FROM dbo.ReligiousPersonFormation AS f INNER JOIN dbo.ReligiousPerson AS rp ON rp.Id = f.PersonId WHERE rp.DioceseId = @DioceseId;
DELETE s FROM dbo.ReligiousPersonSacrament AS s INNER JOIN dbo.ReligiousPerson AS rp ON rp.Id = s.PersonId WHERE rp.DioceseId = @DioceseId;
DELETE FROM dbo.ReligiousPerson WHERE DioceseId = @DioceseId;
DELETE m FROM Parish.Member AS m INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId WHERE p.DioceseId = @DioceseId;
DELETE f FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @DioceseId;
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.Institution WHERE Email LIKE N'$tag.%$domain') + (SELECT COUNT(*) FROM Parish.Member WHERE Code LIKE N'$tag%') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'E4-99' 'Cleanup: the test diocese, parishes, role, right, families, members, religious woman, institutions, office bearers and accounts are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
