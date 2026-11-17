# End-to-end checks of Parish phase 3 (Families, bulk edit, family transfer, Members, member photo, archive and restore, member notes) against a running
# Parish API and the development database. Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase3.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with two parishes and their mission parishes, a code setting (FAM-/MEM- prefixes), support data, an administrator
# per parish and a staff account (e-mails ending @e2e.catholicconnect.local, random passwords generated here) and removes everything it created in the
# finally block, the member photo files included. No existing row is changed.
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

function Invoke-Api([string]$method, [string]$controller, [string]$action, $body, [string]$token, [string]$query = '')
{
    $headers = @{}
    if ($token) { $headers['Authorization'] = "Bearer $token" }
    $arguments = @{ Uri = "$BaseUrl/api/v1/$controller/$action$query"; Method = $method; Headers = $headers; UseBasicParsing = $true }
    if ($null -ne $body) { $arguments['Body'] = ($body | ConvertTo-Json -Compress -Depth 5); $arguments['ContentType'] = 'application/json' }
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

function Invoke-Form([string]$method, [string]$controller, [string]$action, [hashtable]$fields, [string]$token, [string]$fileField = '', [string]$fileName = '', [byte[]]$fileContent = $null)
{
    # Windows PowerShell 5.1 has no -Form: the multipart body is built by hand (text parts, a list as repeated parts, one optional file part).
    $boundary = "----e2e$([guid]::NewGuid().ToString('N'))"
    $stream = New-Object System.IO.MemoryStream
    $writer = New-Object System.IO.StreamWriter($stream, (New-Object System.Text.UTF8Encoding $false))
    $writer.NewLine = "`r`n"
    foreach ($name in $fields.Keys)
    {
        $value = $fields[$name]
        if ($null -eq $value) { continue }
        foreach ($item in @($value))
        {
            $writer.WriteLine("--$boundary")
            $writer.WriteLine("Content-Disposition: form-data; name=`"$name`"")
            $writer.WriteLine()
            $writer.WriteLine([string]$item)
        }
    }
    if ($fileField)
    {
        $writer.WriteLine("--$boundary")
        $writer.WriteLine("Content-Disposition: form-data; name=`"$fileField`"; filename=`"$fileName`"")
        $writer.WriteLine('Content-Type: application/octet-stream')
        $writer.WriteLine()
        $writer.Flush()
        $stream.Write($fileContent, 0, $fileContent.Length)
        $writer.WriteLine()
    }
    $writer.WriteLine("--$boundary--")
    $writer.Flush()
    $body = $stream.ToArray()
    try
    {
        $response = Invoke-WebRequest -Uri "$BaseUrl/api/v1/$controller/$action" -Method $method -Headers @{ Authorization = "Bearer $token" } -Body $body -ContentType "multipart/form-data; boundary=$boundary" -UseBasicParsing
        return ConvertTo-Answer ([int]$response.StatusCode) $response.Content
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        return ConvertTo-Answer ([int]$failure.StatusCode) ((New-Object System.IO.StreamReader($failure.GetResponseStream())).ReadToEnd())
    }
}

function Invoke-Download([string]$controller, [string]$action, [string]$token, [string]$query = '')
{
    try
    {
        $response = Invoke-WebRequest -Uri "$BaseUrl/api/v1/$controller/$action$query" -Method Get -Headers @{ Authorization = "Bearer $token" } -UseBasicParsing
        return [pscustomobject]@{ Status = [int]$response.StatusCode; ContentType = [string]$response.Headers['Content-Type']; Bytes = [byte[]]$response.Content }
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        return [pscustomobject]@{ Status = [int]$failure.StatusCode; ContentType = ''; Bytes = [byte[]]@() }
    }
}

function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}

function Get-PhotoFiles { return @(Get-ChildItem $photoFolder -File -ErrorAction SilentlyContinue).Count }
#endregion

$tag = "e3g$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passStaff = New-Password; $passHead = New-Password; $passNoah = New-Password; $passNoah2 = New-Password
$mail = @{ admin = "$tag.admin$domain"; admin2 = "$tag.admin2$domain"; staff = "$tag.staff$domain"; head = "$tag.head$domain"; noah = "$tag.noah$domain"; famA = "$tag.fama$domain"; famB = "$tag.famb$domain"; famC = "$tag.famc$domain"; famX = "$tag.famx$domain" }
$settings = Get-Content (Join-Path $project 'appsettings.Development.json') -Raw | ConvertFrom-Json
$photoFolder = Join-Path $settings.ApplicationFilePath.Doc_BasePath 'Members\Photos'
$png = [byte[]](0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0x0D, 0x49, 0x48, 0x44, 0x52, 1, 2, 3, 4, 5, 6, 7, 8)
$jpeg = [byte[]](0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, 0x4A, 0x46, 0x49, 0x46, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9)

function New-FamilyForm([hashtable]$changes = @{})
{
    $form = @{ name = "E2E Alpha $tag"; homePhone = '(555) 123-4567'; email = $mail.famA; addressLine1 = '1 Family Lane'; city = 'Testville'; stateId = $stateId; zipCode = '12345'; countryId = 1; isMailingSameAsPhysical = $true; isActive = $true }
    foreach ($key in $changes.Keys) { $form[$key] = $changes[$key] }
    return $form
}

function New-FamilyMember([hashtable]$changes = @{})
{
    $member = @{ firstName = 'Head'; lastName = "E2E$tag"; dateOfBirth = '1980-01-15'; gender = 0; ethnicityId = 1; relationshipTypeId = 1; mobile = '(555) 111-2222'; bloodGroupId = 1; isHead = $false; hasPortalAccess = $false }
    foreach ($key in $changes.Keys) { $member[$key] = $changes[$key] }
    return $member
}

function New-MemberFields([hashtable]$changes = @{})
{
    $fields = @{ familyId = "$familyA"; firstName = 'Noah'; lastName = "E2E$tag"; dateOfBirth = '1990-05-20'; gender = '0'; ethnicityId = '1'; relationshipTypeId = '2'; mobile = '(555) 222-3344'; bloodGroupId = '1'; isActive = 'true'; hasPortalAccess = 'false' }
    foreach ($key in $changes.Keys) { $fields[$key] = $changes[$key] }
    return $fields
}

try
{
    #region Setup
    $setup = @"
DECLARE @StateId int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id);
DECLARE @NoStateCountryId int = (SELECT TOP (1) c.Id FROM dbo.Country AS c WHERE c.IsActive = 1 AND NOT EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id AND s.IsActive = 1) ORDER BY c.Id);
IF @StateId IS NULL OR @NoStateCountryId IS NULL THROW 50000, 'A state of country 1 and a country without states are needed.', 1;
DECLARE @pa varbinary(512), @ps varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pa OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passStaff', @PasswordEncrypted = @ps OUTPUT;
INSERT INTO dbo.Diocese (Code, Name, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Email, Mobile)
VALUES (N'$tag', N'E2E Diocese $tag', '1900-01-01', '1900-01-01', N'1 Cathedral Way', N'Testopolis', @StateId, N'10000', 1, N'$tag.diocese$domain', N'5550000000');
DECLARE @DioceseId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag', N'E2E Parish $tag', N'Saint Test', '2000-01-01', '2000-01-01', N'1 Test Street', N'Testville', @StateId, N'12345', 1, N'5551234567', N'$tag.parish$domain');
DECLARE @ParishId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag-2', N'E2E Parish Two $tag', N'Saint Other', '2000-01-01', '2000-01-01', N'9 Other Street', N'Otherville', @StateId, N'12346', 1, N'5559876543', N'$tag.parish2$domain');
DECLARE @Parish2Id int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, @ParishId, N'$tag-M1', N'E2E Mission One $tag', N'Saint M1', '2005-01-01', '2005-01-01', N'2 Mission Road', N'Missionville', @StateId, N'54321', 1, N'5551112222', N'$tag.mission1$domain');
DECLARE @Mission1Id int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, @Parish2Id, N'$tag-M2', N'E2E Mission Two $tag', N'Saint M2', '2005-01-01', '2005-01-01', N'3 Mission Road', N'Missionville', @StateId, N'54322', 1, N'5551113333', N'$tag.mission2$domain');
DECLARE @Mission2Id int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.ParishSetting (ParishId, IsAutomaticCode, FamilyCodePrefix, MemberCodePrefix) VALUES (@ParishId, 1, N'FAM-', N'MEM-');
INSERT INTO Parish.StudyLevel (ParishId, Name) VALUES (@ParishId, N'E2E High School $tag');
DECLARE @StudyLevelId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.Program (ParishId, StudyLevelId, Name) VALUES (@ParishId, @StudyLevelId, N'E2E Grade 10 $tag');
DECLARE @ProgramId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.Occupation (ParishId, Name) VALUES (@ParishId, N'E2E Teacher $tag');
DECLARE @OccupationId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.StudyLevel (ParishId, Name) VALUES (@Parish2Id, N'E2E Foreign Level $tag');
DECLARE @ForeignStudyLevelId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId,  N'$($mail.admin)',  @pa, N'E2E', N'Admin',  1, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)', @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.staff)',  @ps, N'E2E', N'Staff',  7, 1, 0, 0, 1);
-- Staff: Read Only on Families (5) and Members (6), Deny on Archive Users (86). Member role: Read Only on Families and Members.
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES
 (@ParishId, 7, 5, 2), (@ParishId, 7, 6, 2), (@ParishId, 7, 86, 0),
 (@ParishId, 10, 5, 2), (@ParishId, 10, 6, 2);
DECLARE @ForeignParishId int = ISNULL((SELECT TOP (1) Id FROM dbo.Parish WHERE DioceseId <> @DioceseId AND MainParishId IS NULL AND IsDeleted = 0 ORDER BY Id), 2147483647);
SELECT CAST(@DioceseId AS varchar(12)) + '|' + CAST(@ParishId AS varchar(12)) + '|' + CAST(@Parish2Id AS varchar(12)) + '|' + CAST(@Mission1Id AS varchar(12)) + '|' + CAST(@Mission2Id AS varchar(12))
     + '|' + CAST(@StateId AS varchar(12)) + '|' + CAST(@NoStateCountryId AS varchar(12)) + '|' + CAST(@StudyLevelId AS varchar(12)) + '|' + CAST(@ProgramId AS varchar(12))
     + '|' + CAST(@OccupationId AS varchar(12)) + '|' + CAST(@ForeignStudyLevelId AS varchar(12)) + '|' + CAST(@ForeignParishId AS varchar(12));
"@
    $ids = (Get-Scalar $setup).Split('|')
    $dioceseId = [int]$ids[0]; $parishId = [int]$ids[1]; $parish2Id = [int]$ids[2]; $mission1 = [int]$ids[3]; $mission2 = [int]$ids[4]; $stateId = [int]$ids[5]
    $noStateCountryId = [int]$ids[6]; $studyLevelId = [int]$ids[7]; $programId = [int]$ids[8]; $occupationId = [int]$ids[9]; $foreignStudyLevelId = [int]$ids[10]; $foreignParishId = [int]$ids[11]

    $admin = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $mail.admin; password = $passAdmin } ''
    $adminToken = $admin.Data.token
    $admin2 = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $mail.admin2; password = $passAdmin } ''
    $admin2Token = $admin2.Data.token
    $staff = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $mail.staff; password = $passStaff } ''
    $staffToken = $staff.Data.token
    Add-Case 'E3-00' 'Setup: the two administrators and the staff account sign in' '200, 200, 200' "$($admin.Status), $($admin2.Status), $($staff.Status)" ($admin.Status -eq 200 -and $admin2.Status -eq 200 -and $staff.Status -eq 200)
    #endregion

    #region Families: options and access
    $r = Invoke-Api 'GET' 'Family' 'GetFamilies' $null ''
    Add-Case 'E3-01' 'GetFamilies without a token' '401' "$($r.Status)" ($r.Status -eq 401)

    $r = Invoke-Api 'GET' 'Family' 'GetFamilyOptions' $null $staffToken
    $s = $r.Data.setting
    $missionIds = @($r.Data.missionParishes | ForEach-Object { $_.id })
    Add-Case 'E3-02' 'GetFamilyOptions as staff (Read Only): the setting with the prefixes and the parish defaults, the own mission parishes, the lookups' "200 isAutoCode true, FAM-/MEM-, country 1, state $stateId; mission one listed, mission of the other parish not; 23 prefixes, 8 blood groups, 27 ethnicities, 10 relationships" "$($r.Status) isAutoCode $($s.isAutoCode), $($s.familyCodePrefix)/$($s.memberCodePrefix), country $($s.parishCountryId), state $($s.parishStateId); m1=$($missionIds -contains $mission1) m2=$($missionIds -contains $mission2); $(@($r.Data.prefixes).Count)/$(@($r.Data.bloodGroups).Count)/$(@($r.Data.ethnicities).Count)/$(@($r.Data.relationshipTypes).Count)" ($r.Status -eq 200 -and $s.isAutoCode -eq $true -and $s.familyCodePrefix -eq 'FAM-' -and $s.memberCodePrefix -eq 'MEM-' -and $s.parishCountryId -eq 1 -and $s.parishStateId -eq $stateId -and ($missionIds -contains $mission1) -and -not ($missionIds -contains $mission2) -and @($r.Data.prefixes).Count -eq 23 -and @($r.Data.bloodGroups).Count -eq 8 -and @($r.Data.ethnicities).Count -eq 27 -and @($r.Data.relationshipTypes).Count -eq 10)

    $r = Invoke-Api 'POST' 'Family' 'SaveFamily' @{ name = '' } $adminToken
    $w = Invoke-Api 'POST' 'Family' 'SaveFamily' (New-FamilyForm @{ members = @(New-FamilyMember) }) $staffToken
    Add-Case 'E3-03' 'SaveFamily with an empty form; as staff with Read Only' '400, 403' "$($r.Status), $($w.Status)" ($r.Status -eq 400 -and $w.Status -eq 403)
    #endregion

    #region Families: add with members
    $members = @(
        (New-FamilyMember @{ isHead = $true; hasPortalAccess = $true; loginEmail = $mail.head; password = $passHead; maritalStatus = 2 }),
        (New-FamilyMember @{ firstName = 'Child'; relationshipTypeId = 10; dateOfBirth = '2010-03-10'; gender = 1; mobile = '(555) 111-3333' })
    )
    $r = Invoke-Api 'POST' 'Family' 'SaveFamily' (New-FamilyForm @{ members = $members }) $adminToken
    $familyA = [int]$r.Data
    $g = Invoke-Api 'GET' 'Family' 'GetFamily' $null $adminToken "?id=$familyA"
    $fam = $g.Data.family; $rows = @($g.Data.members)
    $account = Get-Scalar "SELECT CAST(PrimaryRoleId AS varchar(12)) + '|' + CAST(ParishId AS varchar(12)) + '|' + CAST(HasParishPortalAccess AS varchar(1)) + '|' + CAST(IsActive AS varchar(1)) FROM dbo.UserDetails WHERE Email = N'$($mail.head)' AND IsDeleted = 0;"
    Add-Case 'E3-10' 'SaveFamily with two members, the head with sign-in access (auto codes)' "201 Saved Successfully.; code FAM-1, 2 members, head first with code MEM-1 and a role 10 account of the parish" "$($r.Status) $($r.Message); code $($fam.code), $($rows.Count) members, first $($rows[0].code) isHead $($rows[0].isHead), account $account" ($r.Status -eq 201 -and $r.Message -eq 'Saved Successfully.' -and $familyA -gt 0 -and $fam.code -eq 'FAM-1' -and $rows.Count -eq 2 -and $rows[0].isHead -eq $true -and $rows[0].code -eq 'MEM-1' -and $rows[1].code -eq 'MEM-2' -and $account -eq "10|$parishId|1|1")

    $r = Invoke-Api 'POST' 'Family' 'SaveFamily' (New-FamilyForm @{ name = "E2E Beta $tag"; email = $mail.famB; members = @(New-FamilyMember @{ firstName = 'Solo'; isHead = $true }) }) $adminToken
    $familyB = [int]$r.Data
    $g = Invoke-Api 'GET' 'Family' 'GetFamily' $null $adminToken "?id=$familyB"
    Add-Case 'E3-11' 'A second family takes the next codes' '201; FAM-2, its member MEM-3' "$($r.Status); $($g.Data.family.code), $(@($g.Data.members)[0].code)" ($r.Status -eq 201 -and $g.Data.family.code -eq 'FAM-2' -and @($g.Data.members)[0].code -eq 'MEM-3')

    $head = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $mail.head; password = $passHead } ''
    $headToken = $head.Data.token
    $l = Invoke-Api 'GET' 'Family' 'GetFamilies' $null $headToken
    $m = Invoke-Api 'GET' 'Member' 'GetMembers' $null $headToken
    Add-Case 'E3-12' 'The head signs in with the created account; a Member sees the own family only' '200; 1 family of 2; 2 members' "$($head.Status); $($l.Data.totalCount) family; $($m.Data.totalCount) members" ($head.Status -eq 200 -and $l.Status -eq 200 -and $l.Data.totalCount -eq 1 -and @($l.Data.items)[0].id -eq $familyA -and $m.Data.totalCount -eq 2)

    $r = Invoke-Api 'POST' 'Family' 'SaveFamily' (New-FamilyForm @{ name = "E2E Dup $tag"; members = @(New-FamilyMember) }) $adminToken
    $w = Invoke-Api 'POST' 'Family' 'SaveFamily' (New-FamilyForm @{ name = "E2E Dup $tag"; email = $mail.famX; members = @(New-FamilyMember @{ hasPortalAccess = $true; loginEmail = $mail.admin; password = $passHead }) }) $adminToken
    Add-Case 'E3-13' 'The e-mail of family one; the sign-in e-mail of the administrator' '409 A Family With This Email Already Exists., 409 An Account With This Sign-In Email Already Exists.' "$($r.Status) $($r.Message), $($w.Status) $($w.Message)" ($r.Status -eq 409 -and $r.Message -eq 'A Family With This Email Already Exists.' -and $w.Status -eq 409 -and $w.Message -eq 'An Account With This Sign-In Email Already Exists.')

    $r = Invoke-Api 'POST' 'Family' 'SaveFamily' (New-FamilyForm @{ email = $mail.famX; stateId = $null; members = @(New-FamilyMember) }) $adminToken
    $w = Invoke-Api 'POST' 'Family' 'SaveFamily' (New-FamilyForm @{ email = $mail.famX; countryId = $noStateCountryId; zipCode = 'AB1'; members = @(New-FamilyMember) }) $adminToken
    $x = Invoke-Api 'POST' 'Family' 'SaveFamily' (New-FamilyForm @{ email = $mail.famX; missionParishId = $mission2; members = @(New-FamilyMember) }) $adminToken
    Add-Case 'E3-14' 'No state for a country with states; a state of another country; a mission parish of another parish' '422 State Is Required For The Selected Country., 422 The Selected State Does Not Belong To The Country., 422 The Selected Mission Parish Is Not Valid For This Parish.' "$($r.Status) $($r.Message), $($w.Status) $($w.Message), $($x.Status) $($x.Message)" ($r.Status -eq 422 -and $r.Message -eq 'State Is Required For The Selected Country.' -and $w.Status -eq 422 -and $w.Message -eq 'The Selected State Does Not Belong To The Country.' -and $x.Status -eq 422 -and $x.Message -eq 'The Selected Mission Parish Is Not Valid For This Parish.')

    Invoke-Sql "UPDATE Parish.ParishSetting SET IsAutomaticCode = 0 WHERE ParishId = $parishId;" | Out-Null
    $r = Invoke-Api 'POST' 'Family' 'SaveFamily' (New-FamilyForm @{ email = $mail.famX; members = @(New-FamilyMember @{ code = "$tag-MX" }) }) $adminToken
    $w = Invoke-Api 'POST' 'Family' 'SaveFamily' (New-FamilyForm @{ email = $mail.famX; code = "$tag-FX"; members = @(New-FamilyMember) }) $adminToken
    $x = Invoke-Api 'POST' 'Family' 'SaveFamily' (New-FamilyForm @{ email = $mail.famX; code = 'FAM-1'; members = @(New-FamilyMember @{ code = "$tag-MX" }) }) $adminToken
    $y = Invoke-Api 'POST' 'Family' 'SaveFamily' (New-FamilyForm @{ email = $mail.famX; code = "$tag-FX"; members = @(New-FamilyMember @{ code = 'MEM-1' }) }) $adminToken
    $z = Invoke-Api 'POST' 'Family' 'SaveFamily' (New-FamilyForm @{ name = "E2E Gamma $tag"; email = $mail.famC; code = "$tag-F3"; members = @(New-FamilyMember @{ firstName = 'Gamma'; code = "$tag-M3"; isHead = $true }) }) $adminToken
    $familyC = [int]$z.Data
    Invoke-Sql "UPDATE Parish.ParishSetting SET IsAutomaticCode = 1 WHERE ParishId = $parishId;" | Out-Null
    Add-Case 'E3-15' 'Manual codes: no family id, no member id, the id of family one, the id of member one, then free ids' '422 Family Id Is Required., 422 Member Id Is Required., 409 A Family With This Id Already Exists., 409 A Member With This Id Already Exists., 201' "$($r.Status) $($r.Message), $($w.Status) $($w.Message), $($x.Status) $($x.Message), $($y.Status) $($y.Message), $($z.Status)" ($r.Status -eq 422 -and $r.Message -eq 'Family Id Is Required.' -and $w.Status -eq 422 -and $w.Message -eq 'Member Id Is Required.' -and $x.Status -eq 409 -and $x.Message -eq 'A Family With This Id Already Exists.' -and $y.Status -eq 409 -and $y.Message -eq 'A Member With This Id Already Exists.' -and $z.Status -eq 201 -and $familyC -gt 0)
    #endregion

    #region Families: list, update, bulk edit
    $r = Invoke-Api 'GET' 'Family' 'GetFamilies' $null $adminToken '?pageNumber=1&pageSize=2'
    $s = Invoke-Api 'GET' 'Family' 'GetFamilies' $null $adminToken '?search=FAM-'
    $d = Invoke-Api 'GET' 'Family' 'GetFamilies' $null $adminToken '?sortBy=name&sortDescending=true'
    $b = Invoke-Api 'GET' 'Family' 'GetFamilies' $null $adminToken '?pageSize=100000'
    Add-Case 'E3-16' 'GetFamilies: a page of 2 of 3, the search by code prefix, the sort by name descending, an oversized page' '2 of 3; 2 found; Gamma first with its member count; 400' "$(@($r.Data.items).Count) of $($r.Data.totalCount); $($s.Data.totalCount) found; $(@($d.Data.items)[0].name) first ($(@($d.Data.items)[0].memberCount) member); $($b.Status)" ($r.Status -eq 200 -and @($r.Data.items).Count -eq 2 -and $r.Data.totalCount -eq 3 -and $s.Data.totalCount -eq 2 -and @($d.Data.items)[0].name -eq "E2E Gamma $tag" -and @($d.Data.items)[0].memberCount -eq 1 -and $b.Status -eq 400)

    $g = Invoke-Api 'GET' 'Family' 'GetFamily' $null $adminToken "?id=$familyA"
    $member1 = @($g.Data.members)[0].id; $member2 = @($g.Data.members)[1].id
    $gb = Invoke-Api 'GET' 'Family' 'GetFamily' $null $adminToken "?id=$familyB"
    $soloId = @($gb.Data.members)[0].id
    $r = Invoke-Api 'PUT' 'Family' 'UpdateFamily' (New-FamilyForm @{ id = $familyA; name = "E2E Alpha $tag Renamed"; headMemberId = $member2 }) $adminToken
    $g = Invoke-Api 'GET' 'Family' 'GetFamily' $null $adminToken "?id=$familyA"
    Add-Case 'E3-17' 'UpdateFamily: a new name and the second member as the head (the code never changes)' '200 Updated Successfully.; renamed, head MEM-2, code FAM-1' "$($r.Status) $($r.Message); $($g.Data.family.name), head $(@($g.Data.members)[0].code), code $($g.Data.family.code)" ($r.Status -eq 200 -and $r.Message -eq 'Updated Successfully.' -and $g.Data.family.name -eq "E2E Alpha $tag Renamed" -and @($g.Data.members)[0].id -eq $member2 -and $g.Data.family.code -eq 'FAM-1')

    $r = Invoke-Api 'PUT' 'Family' 'UpdateFamily' (New-FamilyForm @{ id = $familyA; name = "E2E Alpha $tag Renamed"; headMemberId = $soloId }) $adminToken
    $w = Invoke-Api 'PUT' 'Family' 'UpdateFamily' (New-FamilyForm @{ id = $familyA; email = $mail.famB }) $adminToken
    $x = Invoke-Api 'PUT' 'Family' 'UpdateFamily' (New-FamilyForm @{ id = 2147483647 }) $adminToken
    Add-Case 'E3-18' 'UpdateFamily: a head of another family, the e-mail of family two, an unknown id' '422 The Head Must Be A Member Of The Family., 409, 404' "$($r.Status) $($r.Message), $($w.Status), $($x.Status)" ($r.Status -eq 422 -and $r.Message -eq 'The Head Must Be A Member Of The Family.' -and $w.Status -eq 409 -and $x.Status -eq 404)

    $r = Invoke-Api 'PUT' 'Family' 'UpdateFamily' (New-FamilyForm @{ id = $familyA; name = "E2E Alpha $tag Renamed"; isActive = $false }) $adminToken
    $cascade = Get-Scalar "SELECT CAST((SELECT COUNT(*) FROM Parish.Member WHERE FamilyId = $familyA AND IsActive = 1 AND IsDeleted = 0) AS varchar(12)) + '|' + (SELECT CAST(IsActive AS varchar(1)) FROM dbo.UserDetails WHERE Email = N'$($mail.head)' AND IsDeleted = 0);"
    $dead = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $mail.head; password = $passHead } ''
    $w = Invoke-Api 'PUT' 'Family' 'UpdateFamily' (New-FamilyForm @{ id = $familyA; name = "E2E Alpha $tag Renamed"; isActive = $true }) $adminToken
    $alive = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $mail.head; password = $passHead } ''
    Add-Case 'E3-19' 'Deactivating the family deactivates its members and their sign-in; reactivating restores them' '200; 0 active members, account off, sign-in refused; 200, sign-in works' "$($r.Status); $cascade, sign-in $($dead.Status); $($w.Status), sign-in $($alive.Status)" ($r.Status -eq 200 -and $cascade -eq '0|0' -and $dead.Status -ne 200 -and $w.Status -eq 200 -and $alive.Status -eq 200)

    $before = Get-Scalar "SELECT AddressLine1 + '|' + ISNULL(MailingAddressLine1, 'NULL') FROM Parish.Family WHERE Id = $familyA;"
    $r = Invoke-Api 'PUT' 'Family' 'BulkUpdateFamilies' @{ familyIds = @($familyA, $familyB); homePhone = '(555) 999-8888'; missionParishId = $mission1 } $adminToken
    $after = Get-Scalar "SELECT CAST((SELECT COUNT(*) FROM Parish.Family WHERE Id IN ($familyA, $familyB) AND HomePhone = N'(555) 999-8888' AND MissionParishId = $mission1) AS varchar(12)) + '|' + (SELECT AddressLine1 + '|' + ISNULL(MailingAddressLine1, 'NULL') FROM Parish.Family WHERE Id = $familyA);"
    $w = Invoke-Api 'PUT' 'Family' 'BulkUpdateFamilies' @{ familyIds = @($familyA); missionParishId = $mission2 } $adminToken
    $x = Invoke-Api 'PUT' 'Family' 'BulkUpdateFamilies' @{ familyIds = @($familyA) } $adminToken
    Add-Case 'E3-20' 'Bulk edit: the phone and the mission parish of two families (the addresses untouched); a foreign mission parish; no field' "200 with 2; both changed and the address as before; 422; 400" "$($r.Status) with $($r.Data); $after vs $before; $($w.Status); $($x.Status)" ($r.Status -eq 200 -and $r.Data -eq 2 -and $after -eq "2|$before" -and $w.Status -eq 422 -and $x.Status -eq 400)

    $r = Invoke-Api 'DELETE' 'Family' 'DeleteFamily' $null $adminToken "?id=$familyA"
    $w = Invoke-Api 'DELETE' 'Family' 'DeleteFamily' $null $staffToken "?id=$familyA"
    Add-Case 'E3-21' 'DeleteFamily while members live; as staff with Read Only' '409 This Family Has Members And Cannot Be Deleted., 403' "$($r.Status) $($r.Message), $($w.Status)" ($r.Status -eq 409 -and $r.Message -eq 'This Family Has Members And Cannot Be Deleted.' -and $w.Status -eq 403)

    $r = Invoke-Api 'DELETE' 'MissionParish' 'DeleteMissionParish' $null $adminToken "?id=$mission1"
    $kept = Get-Scalar "SELECT CAST(IsDeleted AS varchar(1)) FROM dbo.Parish WHERE Id = $mission1;"
    Add-Case 'E3-22' 'DeleteMissionParish while families point at it (script 067)' '409 This Mission Parish Has Families And Cannot Be Deleted.; the mission parish not deleted' "$($r.Status) $($r.Message); IsDeleted $kept" ($r.Status -eq 409 -and $r.Message -eq 'This Mission Parish Has Families And Cannot Be Deleted.' -and $kept -eq '0')
    #endregion

    #region Family transfer
    $r = Invoke-Api 'GET' 'FamilyTransfer' 'GetTransferOptions' $null $adminToken
    $targetIds = @($r.Data | ForEach-Object { $_.id })
    Add-Case 'E3-30' 'GetTransferOptions: the parishes of the diocese and the mission parishes of the others, never the own mission parishes' 'parish two and its mission listed, the own mission not' "$($r.Status) p2=$($targetIds -contains $parish2Id) m2=$($targetIds -contains $mission2) m1=$($targetIds -contains $mission1)" ($r.Status -eq 200 -and ($targetIds -contains $parish2Id) -and ($targetIds -contains $mission2) -and -not ($targetIds -contains $mission1))

    $r = Invoke-Api 'POST' 'FamilyTransfer' 'TransferFamily' @{ familyId = $familyC; toParishId = $parish2Id; toMissionParishId = $mission2; pastorFeedback = 'Good Standing.' } $adminToken
    $moved = Get-Scalar "SELECT CAST((SELECT ParishId FROM Parish.Family WHERE Id = $familyC) AS varchar(12)) + '|' + CAST(ISNULL((SELECT MissionParishId FROM Parish.Family WHERE Id = $familyC), 0) AS varchar(12)) + '|' + CAST((SELECT COUNT(*) FROM Parish.Member WHERE FamilyId = $familyC AND ParishId = $parish2Id AND IsDeleted = 0) AS varchar(12));"
    Add-Case 'E3-31' 'TransferFamily moves the family and its members to the other parish in one transaction' "200 Transferred Successfully.; parish $parish2Id, mission $mission2, 1 member moved" "$($r.Status) $($r.Message); $moved" ($r.Status -eq 200 -and $r.Message -eq 'Transferred Successfully.' -and $moved -eq "$parish2Id|$mission2|1")

    $r = Invoke-Api 'POST' 'FamilyTransfer' 'TransferFamily' @{ familyId = $familyC; toParishId = $parishId; pastorFeedback = 'Returning Home.' } $admin2Token
    $h = Invoke-Api 'GET' 'FamilyTransfer' 'GetFamilyHistory' $null $adminToken "?familyId=$familyC"
    $history = @($h.Data)
    Add-Case 'E3-32' 'The other parish transfers the family back; the history lists both transfers, latest first' '200; 2 rows, the latest from parish two' "$($r.Status); $($history.Count) rows, latest from $($history[0].fromParishName)" ($r.Status -eq 200 -and $h.Status -eq 200 -and $history.Count -eq 2 -and $history[0].fromParishName -eq "E2E Parish Two $tag" -and $history[1].fromParishName -eq "E2E Parish $tag")

    $r = Invoke-Api 'POST' 'FamilyTransfer' 'TransferFamily' @{ familyId = 2147483647; toParishId = $parish2Id; pastorFeedback = 'x' } $adminToken
    $w = Invoke-Api 'POST' 'FamilyTransfer' 'TransferFamily' @{ familyId = $familyC; toParishId = $foreignParishId; pastorFeedback = 'x' } $adminToken
    $x = Invoke-Api 'POST' 'FamilyTransfer' 'TransferFamily' @{ familyId = $familyC; toParishId = $parish2Id; toMissionParishId = $mission1; pastorFeedback = 'x' } $adminToken
    Add-Case 'E3-33' 'Transfer refusals: an unknown family, a parish of another diocese, a mission parish of the wrong parish' '404, 422 The Selected Parish Is Not Valid For This Diocese., 422 The Selected Mission Parish Is Not Valid For The Target Parish.' "$($r.Status), $($w.Status) $($w.Message), $($x.Status) $($x.Message)" ($r.Status -eq 404 -and $w.Status -eq 422 -and $w.Message -eq 'The Selected Parish Is Not Valid For This Diocese.' -and $x.Status -eq 422 -and $x.Message -eq 'The Selected Mission Parish Is Not Valid For The Target Parish.')

    $conflictFamilyId = [int](Get-Scalar "INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, StateId, ZipCode, CountryId) VALUES ($parish2Id, N'$tag-F3', N'E2E Conflict $tag', N'5550001111', N'$tag.conflict$domain', N'1 Conflict St', N'Testville', $stateId, N'12345', 1); SELECT CAST(SCOPE_IDENTITY() AS varchar(12));")
    $r = Invoke-Api 'POST' 'FamilyTransfer' 'TransferFamily' @{ familyId = $familyC; toParishId = $parish2Id; pastorFeedback = 'x' } $adminToken
    Invoke-Sql "UPDATE Parish.Family SET Code = N'$tag-FZ' WHERE Id = $conflictFamilyId; INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId) VALUES ($parish2Id, $conflictFamilyId, N'$tag-M3', N'Conflict', N'E2E$tag', '1990-01-01', 0, 1, 1, N'5550002222', 1);" | Out-Null
    $w = Invoke-Api 'POST' 'FamilyTransfer' 'TransferFamily' @{ familyId = $familyC; toParishId = $parish2Id; pastorFeedback = 'x' } $adminToken
    $conflictMemberId = [int](Get-Scalar "SELECT CAST(Id AS varchar(12)) FROM Parish.Member WHERE Code = N'$tag-M3' AND ParishId = $parish2Id;")
    Add-Case 'E3-34' 'Transfer refusals: the family id, then a member id, already used in the target parish' '409 The Family Id Already Exists In The Target Parish., 409 A Member Id Already Exists In The Target Parish.' "$($r.Status) $($r.Message), $($w.Status) $($w.Message)" ($r.Status -eq 409 -and $r.Message -eq 'The Family Id Already Exists In The Target Parish.' -and $w.Status -eq 409 -and $w.Message -eq 'A Member Id Already Exists In The Target Parish.')
    #endregion

    #region Members: options and add
    $r = Invoke-Api 'GET' 'Member' 'GetMemberOptions' $null $adminToken
    $familyIds = @($r.Data.families | ForEach-Object { $_.id })
    $levelIds = @($r.Data.studyLevels | ForEach-Object { $_.id })
    $program = @($r.Data.programs) | Where-Object { $_.id -eq $programId } | Select-Object -First 1
    Add-Case 'E3-40' 'GetMemberOptions: the families and the support data of the own parish, the code setting' "200; 3 families; the study level, the program with its level, the occupation; not the other parish's level; MEM- auto" "$($r.Status); $($familyIds.Count) families; level=$($levelIds -contains $studyLevelId) foreign=$($levelIds -contains $foreignStudyLevelId) program=$($program.studyLevelId) occupations=$(@($r.Data.occupations).Count); $($r.Data.setting.memberCodePrefix) $($r.Data.setting.isAutoCode)" ($r.Status -eq 200 -and $familyIds.Count -eq 3 -and ($familyIds -contains $familyA) -and ($levelIds -contains $studyLevelId) -and -not ($levelIds -contains $foreignStudyLevelId) -and $program.studyLevelId -eq $studyLevelId -and @($r.Data.occupations).Count -eq 1 -and $r.Data.setting.isAutoCode -eq $true -and $r.Data.setting.memberCodePrefix -eq 'MEM-')

    $filesBefore = Get-PhotoFiles
    $fields = New-MemberFields @{ hasPortalAccess = 'true'; loginEmail = $mail.noah; password = $passNoah; confirmPassword = $passNoah; studyLevelId = "$studyLevelId"; programId = "$programId"; occupationId = "$occupationId"; annualIncome = '45000.50'; baptismDate = '1990-08-01'; baptismGodfather = 'Peter Stone'; maritalStatus = '1' }
    $r = Invoke-Form 'POST' 'Member' 'SaveMember' $fields $adminToken 'photo' 'My Face.PNG' $png
    $noahId = [int]$r.Data
    $g = Invoke-Api 'GET' 'Member' 'GetMember' $null $adminToken "?id=$noahId"
    $f = Invoke-Download 'Member' 'GetMemberPhoto' $adminToken "?id=$noahId"
    $stored = Get-Scalar "SELECT Code + '|' + ISNULL(PhotoFileName, 'NULL') FROM Parish.Member WHERE Id = $noahId;"
    Add-Case 'E3-41' 'SaveMember with a photo, sign-in access and sacrament details (auto code)' "201 Saved Successfully.; code MEM-4, photo under a server name (+1 file), image/png with the same bytes; the detail has the sign-in e-mail, the godfather and never a password" "$($r.Status) $($r.Message); $stored (+$((Get-PhotoFiles) - $filesBefore)), $($f.ContentType) $($f.Bytes.Length)B; login $($g.Data.member.loginEmail), godfather $($g.Data.sacrament.baptismGodfather), password leak $($g.Raw -match '(?i)password')" ($r.Status -eq 201 -and $r.Message -eq 'Saved Successfully.' -and $noahId -gt 0 -and $stored -like 'MEM-4|*' -and -not ($stored -like '*My Face*') -and ((Get-PhotoFiles) - $filesBefore) -eq 1 -and $f.Status -eq 200 -and $f.ContentType -eq 'image/png' -and [Linq.Enumerable]::SequenceEqual($f.Bytes, $png) -and $g.Data.member.loginEmail -eq $mail.noah -and $g.Data.sacrament.baptismGodfather -eq 'Peter Stone' -and -not ($g.Raw -match '(?i)"password'))
    $noah = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $mail.noah; password = $passNoah } ''
    Add-Case 'E3-41b' 'The new member account signs in' '200' "$($noah.Status)" ($noah.Status -eq 200)

    $r = Invoke-Form 'POST' 'Member' 'SaveMember' (New-MemberFields @{ familyId = "$conflictFamilyId" }) $adminToken
    $w = Invoke-Form 'POST' 'Member' 'SaveMember' (New-MemberFields @{ studyLevelId = "$foreignStudyLevelId" }) $adminToken
    $x = Invoke-Form 'POST' 'Member' 'SaveMember' (New-MemberFields @{ hasPortalAccess = 'true'; loginEmail = $mail.head; password = $passNoah; confirmPassword = $passNoah }) $adminToken
    $y = Invoke-Form 'POST' 'Member' 'SaveMember' (New-MemberFields) $adminToken 'photo' 'photo.gif' $png
    Add-Case 'E3-42' 'SaveMember refusals: a family of another parish, a study level of another parish, a used sign-in e-mail, a photo with the wrong type' '422 The Selected Family Is Not Valid., 422 The Selected Study Level, Program Or Occupation Is Not Valid For This Parish., 409, 400' "$($r.Status) $($r.Message), $($w.Status) $($w.Message), $($x.Status), $($y.Status)" ($r.Status -eq 422 -and $r.Message -eq 'The Selected Family Is Not Valid.' -and $w.Status -eq 422 -and $w.Message -eq 'The Selected Study Level, Program Or Occupation Is Not Valid For This Parish.' -and $x.Status -eq 409 -and $y.Status -eq 400)

    $r = Invoke-Api 'PUT' 'Family' 'UpdateFamily' (New-FamilyForm @{ id = $familyB; name = "E2E Beta $tag"; email = $mail.famB; isActive = $false }) $adminToken
    $w = Invoke-Form 'POST' 'Member' 'SaveMember' (New-MemberFields @{ familyId = "$familyB" }) $adminToken
    $x = Invoke-Api 'PUT' 'Family' 'UpdateFamily' (New-FamilyForm @{ id = $familyB; name = "E2E Beta $tag"; email = $mail.famB; isActive = $true }) $adminToken
    Add-Case 'E3-43' 'SaveMember into a deactivated family' '200, 422 The Family Is Inactive., 200' "$($r.Status), $($w.Status) $($w.Message), $($x.Status)" ($r.Status -eq 200 -and $w.Status -eq 422 -and $w.Message -eq 'The Family Is Inactive.' -and $x.Status -eq 200)
    #endregion

    #region Members: update, photo life cycle, passwords
    $filesBefore = Get-PhotoFiles
    $update = New-MemberFields @{ id = "$noahId"; hasPortalAccess = 'true'; loginEmail = $mail.noah; firstName = 'Noah'; maritalStatus = '1' }
    $r = Invoke-Form 'PUT' 'Member' 'UpdateMember' $update $adminToken 'photo' 'face2.jpg' $jpeg
    $f = Invoke-Download 'Member' 'GetMemberPhoto' $adminToken "?id=$noahId"
    $old = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $mail.noah; password = $passNoah } ''
    Add-Case 'E3-44' 'UpdateMember with a new JPEG photo and an empty password: the old file is removed, the password stays' '200; image/jpeg, same file count; the old password still signs in' "$($r.Status); $($f.ContentType), +$((Get-PhotoFiles) - $filesBefore); sign-in $($old.Status)" ($r.Status -eq 200 -and $f.Status -eq 200 -and $f.ContentType -eq 'image/jpeg' -and ((Get-PhotoFiles) - $filesBefore) -eq 0 -and $old.Status -eq 200)

    $r = Invoke-Form 'PUT' 'Member' 'UpdateMember' (New-MemberFields @{ id = "$noahId"; hasPortalAccess = 'true'; loginEmail = $mail.noah; password = $passNoah2; confirmPassword = $passNoah2 }) $adminToken
    $new = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $mail.noah; password = $passNoah2 } ''
    $old = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $mail.noah; password = $passNoah } ''
    Add-Case 'E3-45' 'UpdateMember with a new password changes the account password' '200; the new password signs in, the old one is refused' "$($r.Status); new $($new.Status), old $($old.Status)" ($r.Status -eq 200 -and $new.Status -eq 200 -and $old.Status -ne 200)

    $filesBefore = Get-PhotoFiles
    $r = Invoke-Form 'PUT' 'Member' 'UpdateMember' (New-MemberFields @{ id = "$noahId"; hasPortalAccess = 'true'; loginEmail = $mail.noah; removePhoto = 'true' }) $adminToken
    $f = Invoke-Download 'Member' 'GetMemberPhoto' $adminToken "?id=$noahId"
    Add-Case 'E3-46' 'RemovePhoto deletes the stored file' '200; photo 404, 1 file fewer' "$($r.Status); photo $($f.Status), $((Get-PhotoFiles) - $filesBefore)" ($r.Status -eq 200 -and $f.Status -eq 404 -and ((Get-PhotoFiles) - $filesBefore) -eq -1)
    #endregion

    #region Members: lists, archive, restore, delete
    $r = Invoke-Api 'GET' 'Member' 'GetMembers' $null $adminToken "?search=Noah"
    $s = Invoke-Api 'GET' 'Member' 'GetMembers' $null $adminToken '?sortBy=code&sortDescending=true'
    $b = Invoke-Api 'GET' 'Member' 'GetMembers' $null $adminToken '?pageSize=100000'
    Add-Case 'E3-50' 'GetMembers: the search by first name, the sort by code descending, an oversized page' "1 found; MEM-4 first of 5; 400" "$($r.Data.totalCount) found; $(@($s.Data.items)[0].code) first of $($s.Data.totalCount); $($b.Status)" ($r.Status -eq 200 -and $r.Data.totalCount -eq 1 -and @($r.Data.items)[0].id -eq $noahId -and @($s.Data.items)[0].code -eq 'MEM-4' -and $s.Data.totalCount -eq 5 -and $b.Status -eq 400)

    $r = Invoke-Api 'GET' 'Member' 'GetArchivedMembers' $null $staffToken
    $w = Invoke-Api 'GET' 'Member' 'GetArchivedMembers' $null $adminToken
    Add-Case 'E3-51' 'GetArchivedMembers: staff with Deny on Archive Users; the administrator with an empty archive' '403, 200 with 0' "$($r.Status), $($w.Status) with $($w.Data.totalCount)" ($r.Status -eq 403 -and $w.Status -eq 200 -and $w.Data.totalCount -eq 0)

    $r = Invoke-Api 'PUT' 'Member' 'ArchiveMember' $null $adminToken "?id=$member2"
    $w = Invoke-Api 'PUT' 'Member' 'ArchiveMember' $null $adminToken "?id=$noahId"
    $live = Invoke-Api 'GET' 'Member' 'GetMembers' $null $adminToken
    $archived = Invoke-Api 'GET' 'Member' 'GetArchivedMembers' $null $adminToken
    $account = Get-Scalar "SELECT CAST(IsActive AS varchar(1)) FROM dbo.UserDetails WHERE Email = N'$($mail.noah)' AND IsDeleted = 0;"
    $dead = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $mail.noah; password = $passNoah2 } ''
    Add-Case 'E3-52' 'ArchiveMember: the head of the family is refused; another member is archived, leaves the grid and loses the sign-in' '409 The Head Of A Family Cannot Be Deleted Or Archived., 200 Archived Successfully.; 4 live, 1 archived with a date; account off, sign-in refused' "$($r.Status) $($r.Message), $($w.Status) $($w.Message); $($live.Data.totalCount) live, $($archived.Data.totalCount) archived (archivedAt $([bool]@($archived.Data.items)[0].archivedAt)); account $account, sign-in $($dead.Status)" ($r.Status -eq 409 -and $r.Message -eq 'The Head Of A Family Cannot Be Deleted Or Archived.' -and $w.Status -eq 200 -and $w.Message -eq 'Archived Successfully.' -and $live.Data.totalCount -eq 4 -and $archived.Data.totalCount -eq 1 -and @($archived.Data.items)[0].id -eq $noahId -and $account -eq '0' -and $dead.Status -ne 200)

    $r = Invoke-Api 'PUT' 'Member' 'RestoreMember' $null $adminToken "?id=$noahId"
    $w = Invoke-Api 'PUT' 'Member' 'RestoreMember' $null $adminToken "?id=$noahId"
    $alive = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $mail.noah; password = $passNoah2 } ''
    $archived = Invoke-Api 'GET' 'Member' 'GetArchivedMembers' $null $adminToken
    Add-Case 'E3-53' 'RestoreMember brings the member and the sign-in back; a second restore finds nothing' '200 Restored Successfully., 404; sign-in works, archive empty' "$($r.Status) $($r.Message), $($w.Status); sign-in $($alive.Status), $($archived.Data.totalCount) archived" ($r.Status -eq 200 -and $r.Message -eq 'Restored Successfully.' -and $w.Status -eq 404 -and $alive.Status -eq 200 -and $archived.Data.totalCount -eq 0)

    $r = Invoke-Api 'DELETE' 'Member' 'DeleteMember' $null $adminToken "?id=$member2"
    $w = Invoke-Api 'DELETE' 'Member' 'DeleteMember' $null $adminToken "?id=$noahId"
    $g = Invoke-Api 'GET' 'Member' 'GetMember' $null $adminToken "?id=$noahId"
    $account = Get-Scalar "SELECT CAST(IsDeleted AS varchar(1)) FROM dbo.UserDetails WHERE Email = N'$($mail.noah)';"
    Add-Case 'E3-54' 'DeleteMember: the head is refused; another member is soft deleted with the account' '409, 200 Deleted Successfully.; 404, account deleted' "$($r.Status), $($w.Status) $($w.Message); $($g.Status), account $account" ($r.Status -eq 409 -and $w.Status -eq 200 -and $w.Message -eq 'Deleted Successfully.' -and $g.Status -eq 404 -and $account -eq '1')

    $r = Invoke-Form 'PUT' 'Member' 'UpdateMember' (New-MemberFields @{ id = "$soloId"; familyId = "$familyA"; firstName = 'Solo'; relationshipTypeId = '3' }) $adminToken
    $heads = Get-Scalar "SELECT CAST(ISNULL((SELECT HeadMemberId FROM Parish.Family WHERE Id = $familyB), 0) AS varchar(12)) + '|' + CAST((SELECT COUNT(*) FROM Parish.Member WHERE FamilyId = $familyB AND IsDeleted = 0) AS varchar(12));"
    $w = Invoke-Api 'DELETE' 'Family' 'DeleteFamily' $null $adminToken "?id=$familyB"
    Add-Case 'E3-55' 'Moving the only member to another family clears the old head; the empty family can then be deleted' '200; head 0, 0 members; 200 Deleted Successfully.' "$($r.Status); $heads; $($w.Status) $($w.Message)" ($r.Status -eq 200 -and $heads -eq '0|0' -and $w.Status -eq 200 -and $w.Message -eq 'Deleted Successfully.')
    #endregion

    #region Member notes
    $r = Invoke-Api 'POST' 'MemberNote' 'SaveNote' @{ memberId = $member1; noteDate = '2026-01-10'; title = 'Visit'; notes = 'Visited The Family.' } $adminToken
    $noteId = [int]$r.Data
    $w = Invoke-Api 'POST' 'MemberNote' 'SaveNote' @{ memberId = $member1; noteDate = '2026-01-10'; notes = 'Visited The Family.' } $adminToken
    $x = Invoke-Api 'POST' 'MemberNote' 'SaveNote' @{ memberId = $conflictMemberId; noteDate = '2026-01-10'; notes = 'Wrong Parish.' } $adminToken
    $y = Invoke-Api 'POST' 'MemberNote' 'SaveNote' @{ memberId = $member1; noteDate = '2026-01-10'; notes = 'x' } $staffToken
    Add-Case 'E3-60' 'SaveNote; the same note on the same date; a member of another parish; staff with Read Only' '201, 409 The Same Note Already Exists On This Date., 422 The Selected Member Is Not Valid., 403' "$($r.Status), $($w.Status) $($w.Message), $($x.Status) $($x.Message), $($y.Status)" ($r.Status -eq 201 -and $noteId -gt 0 -and $w.Status -eq 409 -and $w.Message -eq 'The Same Note Already Exists On This Date.' -and $x.Status -eq 422 -and $x.Message -eq 'The Selected Member Is Not Valid.' -and $y.Status -eq 403)

    $r = Invoke-Api 'POST' 'MemberNote' 'SaveNote' @{ memberId = $member1; noteDate = '2026-02-15'; notes = 'Second Note.' } $adminToken
    $note2Id = [int]$r.Data
    $l = Invoke-Api 'GET' 'MemberNote' 'GetNotes' $null $adminToken "?memberId=$member1"
    $g = Invoke-Api 'GET' 'MemberNote' 'GetNote' $null $adminToken "?id=$noteId"
    Add-Case 'E3-61' 'GetNotes lists the notes latest first; GetNote fills the dialog' '2 rows, the February note first; the first note with its title' "$(@($l.Data).Count) rows, first $(@($l.Data)[0].id); $($g.Status) $($g.Data.title)" ($l.Status -eq 200 -and @($l.Data).Count -eq 2 -and @($l.Data)[0].id -eq $note2Id -and $g.Status -eq 200 -and $g.Data.title -eq 'Visit')

    $r = Invoke-Api 'PUT' 'MemberNote' 'UpdateNote' @{ id = $note2Id; memberId = $member1; noteDate = '2026-02-16'; title = 'Edited'; notes = 'Second Note Edited.' } $adminToken
    $w = Invoke-Api 'PUT' 'MemberNote' 'UpdateNote' @{ id = $note2Id; memberId = $member1; noteDate = '2026-01-10'; notes = 'Visited The Family.' } $adminToken
    $x = Invoke-Api 'PUT' 'MemberNote' 'UpdateNote' @{ id = 2147483647; memberId = $member1; noteDate = '2026-01-10'; notes = 'x' } $adminToken
    Add-Case 'E3-62' 'UpdateNote; an edit that duplicates another note; an unknown id' '200 Updated Successfully., 409, 404' "$($r.Status) $($r.Message), $($w.Status), $($x.Status)" ($r.Status -eq 200 -and $r.Message -eq 'Updated Successfully.' -and $w.Status -eq 409 -and $x.Status -eq 404)

    $r = Invoke-Api 'DELETE' 'MemberNote' 'DeleteNote' $null $adminToken "?id=$note2Id"
    $g = Invoke-Api 'GET' 'MemberNote' 'GetNote' $null $adminToken "?id=$note2Id"
    Add-Case 'E3-63' 'DeleteNote removes the note' '200 Deleted Successfully., then 404' "$($r.Status) $($r.Message), then $($g.Status)" ($r.Status -eq 200 -and $r.Message -eq 'Deleted Successfully.' -and $g.Status -eq 404)
    #endregion
}
finally
{
    #region Cleanup
    $stored = @(Invoke-Sql "SELECT m.PhotoFileName FROM Parish.Member AS m INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId WHERE p.DioceseId = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag') AND m.PhotoFileName IS NOT NULL;" | Where-Object { $_ -and $_.Trim() })
    foreach ($name in $stored) { Remove-Item (Join-Path $photoFolder $name.Trim()) -Force -ErrorAction SilentlyContinue }
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DELETE n FROM Parish.MemberNote AS n INNER JOIN Parish.Member AS m ON m.Id = n.MemberId INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId WHERE p.DioceseId = @DioceseId;
DELETE s FROM Parish.MemberSacrament AS s INNER JOIN Parish.Member AS m ON m.Id = s.MemberId INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId WHERE p.DioceseId = @DioceseId;
DELETE t FROM Parish.FamilyTransfer AS t INNER JOIN dbo.Parish AS p ON p.Id = t.FromParishId WHERE p.DioceseId = @DioceseId;
UPDATE f SET f.HeadMemberId = NULL FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE m FROM Parish.Member AS m INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId WHERE p.DioceseId = @DioceseId;
DELETE f FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE c FROM Parish.CodeCounter AS c INNER JOIN dbo.Parish AS p ON p.Id = c.ParishId WHERE p.DioceseId = @DioceseId;
DELETE s FROM Parish.ParishSetting AS s INNER JOIN dbo.Parish AS p ON p.Id = s.ParishId WHERE p.DioceseId = @DioceseId;
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @DioceseId;
DELETE pr FROM Parish.Program AS pr INNER JOIN dbo.Parish AS p ON p.Id = pr.ParishId WHERE p.DioceseId = @DioceseId;
DELETE sl FROM Parish.StudyLevel AS sl INNER JOIN dbo.Parish AS p ON p.Id = sl.ParishId WHERE p.DioceseId = @DioceseId;
DELETE oc FROM Parish.Occupation AS oc INNER JOIN dbo.Parish AS p ON p.Id = oc.ParishId WHERE p.DioceseId = @DioceseId;
DELETE up FROM Parish.UserProfile AS up INNER JOIN dbo.UserDetails AS u ON u.Id = up.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId AND MainParishId IS NOT NULL;
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'E3-99' 'Cleanup: the test diocese, parishes, families, members, accounts, notes, transfers, settings, rights, support data and photo files are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
