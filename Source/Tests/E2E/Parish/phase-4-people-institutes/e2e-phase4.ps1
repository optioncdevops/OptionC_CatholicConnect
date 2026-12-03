# End-to-end checks of Parish phase 4 (step A: Staff, the staff part of Archive Users, staff notes) against a running Parish API and the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase4.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with two parishes and their mission parishes, a code setting (STF- prefix), three parish roles, two administrators
# and a reader account (e-mails ending @e2e.catholicconnect.local, random passwords generated here) and removes everything it created in the finally block,
# the staff photo files included. No existing row is changed.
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

$tag = "e4s$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passReader = New-Password; $passNoah = New-Password; $passNoah2 = New-Password; $passB = New-Password
$mail = @{ admin = "$tag.admin$domain"; admin2 = "$tag.admin2$domain"; reader = "$tag.reader$domain"; noah = "$tag.noah$domain"; b = "$tag.b$domain"; c = "$tag.c$domain"; d = "$tag.d$domain"; x = "$tag.x$domain"; m1 = "$tag.m1$domain" }
$settings = Get-Content (Join-Path $project 'appsettings.Development.json') -Raw | ConvertFrom-Json
$photoFolder = Join-Path $settings.ApplicationFilePath.Doc_BasePath 'Users\Photos'
$png = [byte[]](0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0x0D, 0x49, 0x48, 0x44, 0x52, 1, 2, 3, 4, 5, 6, 7, 8)
$jpeg = [byte[]](0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, 0x4A, 0x46, 0x49, 0x46, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9)

function New-StaffFields([hashtable]$changes = @{})
{
    $fields = @{ firstName = 'Noah'; lastName = "E2E$tag"; gender = '0'; dateOfBirth = '1980-02-03'; bloodGroupId = '1'; primaryRoleId = '7'; roleIds = @('7');
                 loginEmail = $mail.noah; password = $passNoah; confirmPassword = $passNoah; mobile = '(555) 222-3344'; mailingAddressLine1 = '1 Staff Road';
                 mailingCity = 'Testville'; mailingStateId = "$stateId"; mailingCountryId = '1'; mailingZipCode = '12345'; isPhysicalSameAsMailing = 'true'; isActive = 'true'; isLocked = 'false' }
    foreach ($key in $changes.Keys) { $fields[$key] = $changes[$key] }
    return $fields
}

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
INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, @ParishId, N'$tag-M1', N'E2E Mission One $tag', N'Saint M1', '2005-01-01', '2005-01-01', N'2 Mission Road', N'Missionville', @StateId, N'54321', 1, N'5551112222', N'$tag.mission1$domain');
DECLARE @Mission1Id int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, @Parish2Id, N'$tag-M2', N'E2E Mission Two $tag', N'Saint M2', '2005-01-01', '2005-01-01', N'3 Mission Road', N'Missionville', @StateId, N'54322', 1, N'5551113333', N'$tag.mission2$domain');
DECLARE @Mission2Id int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.ParishSetting (ParishId, IsAutomaticCode, FamilyCodePrefix, MemberCodePrefix, StaffCodePrefix) VALUES (@ParishId, 1, N'FAM-', N'MEM-', N'STF-');
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E Reader $tag', 2, 0, @ParishId);
DECLARE @ReaderRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E Clerk $tag', 2, 0, @ParishId);
DECLARE @ClerkRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E Foreign $tag', 2, 0, @Parish2Id);
DECLARE @ForeignRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId,  N'$($mail.admin)',  @pa, N'E2E', N'Admin',  1, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)', @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.reader)', @pr, N'E2E', N'Reader', @ReaderRoleId, 1, 0, 0, 1);
-- The reader role: Read Only on Staff (7), Deny on Archive Users (86).
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @ReaderRoleId, 7, 2), (@ParishId, @ReaderRoleId, 86, 0);
SELECT CAST(@DioceseId AS varchar(12)) + '|' + CAST(@ParishId AS varchar(12)) + '|' + CAST(@Parish2Id AS varchar(12)) + '|' + CAST(@Mission1Id AS varchar(12)) + '|' + CAST(@Mission2Id AS varchar(12))
     + '|' + CAST(@StateId AS varchar(12)) + '|' + CAST(@ReaderRoleId AS varchar(12)) + '|' + CAST(@ClerkRoleId AS varchar(12)) + '|' + CAST(@ForeignRoleId AS varchar(12));
"@
    $ids = (Get-Scalar $setup).Split('|')
    $dioceseId = [int]$ids[0]; $parishId = [int]$ids[1]; $parish2Id = [int]$ids[2]; $mission1 = [int]$ids[3]; $mission2 = [int]$ids[4]; $stateId = [int]$ids[5]
    $readerRoleId = [int]$ids[6]; $clerkRoleId = [int]$ids[7]; $foreignRoleId = [int]$ids[8]

    $admin = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $mail.admin; password = $passAdmin } ''
    $adminToken = $admin.Data.token
    $admin2 = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $mail.admin2; password = $passAdmin } ''
    $admin2Token = $admin2.Data.token
    $reader = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $mail.reader; password = $passReader } ''
    $readerToken = $reader.Data.token
    Add-Case 'E4-00' 'Setup: the two administrators and the reader sign in' '200, 200, 200' "$($admin.Status), $($admin2.Status), $($reader.Status)" ($admin.Status -eq 200 -and $admin2.Status -eq 200 -and $reader.Status -eq 200)
    #endregion

    #region Staff: access, options, add
    $r = Invoke-Api 'GET' 'Staff' 'GetStaffList' $null ''
    Add-Case 'E4-01' 'GetStaffList without a token' '401' "$($r.Status)" ($r.Status -eq 401)

    $r = Invoke-Api 'GET' 'Staff' 'GetStaffOptions' $null $adminToken
    $roleIds = @($r.Data.roles | ForEach-Object { $_.id })
    Add-Case 'E4-02' 'GetStaffOptions as Admin: Staff, Admin and the parish roles; never Pastor, Member or the role of another parish; the STF- setting' 'Admin, Staff, both parish roles; not 6, 10 or the foreign role; auto STF-; 1 mission parish' "$($r.Status) roles $($roleIds -join ','); $($r.Data.setting.isAutoCode) $($r.Data.setting.staffCodePrefix); missions $(@($r.Data.missionParishes).Count)" ($r.Status -eq 200 -and ($roleIds -contains 1) -and ($roleIds -contains 7) -and ($roleIds -contains $readerRoleId) -and ($roleIds -contains $clerkRoleId) -and -not ($roleIds -contains 6) -and -not ($roleIds -contains 10) -and -not ($roleIds -contains $foreignRoleId) -and $r.Data.setting.isAutoCode -eq $true -and $r.Data.setting.staffCodePrefix -eq 'STF-' -and @($r.Data.missionParishes).Count -eq 1)

    $r = Invoke-Form 'POST' 'Staff' 'SaveStaff' @{ firstName = '' } $adminToken
    $w = Invoke-Form 'POST' 'Staff' 'SaveStaff' (New-StaffFields @{ loginEmail = $mail.x }) $readerToken
    Add-Case 'E4-03' 'SaveStaff with an empty form; as the reader (Read Only)' '400, 403' "$($r.Status), $($w.Status)" ($r.Status -eq 400 -and $w.Status -eq 403)

    $filesBefore = Get-PhotoFiles
    $r = Invoke-Form 'POST' 'Staff' 'SaveStaff' (New-StaffFields @{ roleIds = @('7', "$clerkRoleId"); missionParishId = "$mission1"; email = $mail.m1; prefixId = '3'; middleName = 'Q' }) $adminToken 'photo' 'face.png' $png
    $noahId = [int]$r.Data
    $g = Invoke-Api 'GET' 'Staff' 'GetStaff' $null $adminToken "?id=$noahId"
    $f = Invoke-Download 'Staff' 'GetStaffPhoto' $adminToken "?id=$noahId"
    $account = Get-Scalar "SELECT CAST(PrimaryRoleId AS varchar(12)) + '|' + CAST(ParishId AS varchar(12)) + '|' + CAST(HasParishPortalAccess AS varchar(1)) + '|' + CAST((SELECT COUNT(*) FROM dbo.UserRole WHERE UserId = u.Id) AS varchar(12)) FROM dbo.UserDetails AS u WHERE Email = N'$($mail.noah)' AND IsDeleted = 0;"
    Add-Case 'E4-04' 'SaveStaff by the Admin with a PNG photo, two roles and a mission parish (generated code)' '201 Saved successfully.; STF-1, 2 roles, the mission parish, the photo (+1 file, same bytes); a role 7 account of the parish with 2 role rows; no password in the answer' "$($r.Status) $($r.Message); $($g.Data.staff.code), roles $(@($g.Data.roleIds) -join ','), mission $($g.Data.staff.missionParishName), photo $($f.Status) $($f.Bytes.Length)B (+$((Get-PhotoFiles) - $filesBefore)); account $account; password leak $($g.Raw -match '(?i)"password')" ($r.Status -eq 201 -and $r.Message -eq 'Saved successfully.' -and $g.Data.staff.code -eq 'STF-1' -and @($g.Data.roleIds).Count -eq 2 -and $g.Data.staff.missionParishId -eq $mission1 -and $g.Data.staff.hasPhoto -eq $true -and $f.Status -eq 200 -and [Linq.Enumerable]::SequenceEqual($f.Bytes, $png) -and ((Get-PhotoFiles) - $filesBefore) -eq 1 -and $account -eq "7|$parishId|1|2" -and -not ($g.Raw -match '(?i)"password'))

    $noah = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $mail.noah; password = $passNoah } ''
    $noahToken = $noah.Data.token
    $o = Invoke-Api 'GET' 'Staff' 'GetStaffOptions' $null $noahToken
    $noahRoles = @($o.Data.roles | ForEach-Object { $_.id })
    Add-Case 'E4-05' 'The new staff member signs in (Staff role); the roles offered to a non-Admin never include Admin' '200; Staff and the parish roles, not 1' "$($noah.Status); $($noahRoles -join ',')" ($noah.Status -eq 200 -and ($noahRoles -contains 7) -and -not ($noahRoles -contains 1))

    $r = Invoke-Form 'POST' 'Staff' 'SaveStaff' (New-StaffFields @{ loginEmail = $mail.x; primaryRoleId = '1'; roleIds = @('1') }) $noahToken
    $w = Invoke-Form 'POST' 'Staff' 'SaveStaff' (New-StaffFields @{ loginEmail = $mail.x; primaryRoleId = '6'; roleIds = @('6') }) $adminToken
    $x = Invoke-Form 'POST' 'Staff' 'SaveStaff' (New-StaffFields @{ loginEmail = $mail.x; roleIds = @('7', "$foreignRoleId") }) $adminToken
    Add-Case 'E4-06' 'Role rules (P24): a non-Admin giving Admin; anybody giving Pastor; a role of another parish' '422 One Or More Of The Selected Roles Cannot Be Given. (x3)' "$($r.Status) $($r.Message), $($w.Status), $($x.Status)" ($r.Status -eq 422 -and $r.Message -eq 'One Or More Of The Selected Roles Cannot Be Given.' -and $w.Status -eq 422 -and $x.Status -eq 422)

    $r = Invoke-Form 'POST' 'Staff' 'SaveStaff' (New-StaffFields @{ loginEmail = $mail.noah }) $adminToken
    $w = Invoke-Form 'POST' 'Staff' 'SaveStaff' (New-StaffFields @{ loginEmail = $mail.x; missionParishId = "$mission2" }) $adminToken
    $x = Invoke-Form 'POST' 'Staff' 'SaveStaff' (New-StaffFields @{ loginEmail = $mail.x; mailingStateId = $null }) $adminToken
    Add-Case 'E4-07' 'A used sign-in e-mail; a mission parish of another parish; no state for a country with states' '409 An Account With This Sign-In Email Already Exists., 422 The Selected Mission Parish Is Not Valid For This Parish., 422 State Is Required For The Selected Country.' "$($r.Status) $($r.Message), $($w.Status) $($w.Message), $($x.Status) $($x.Message)" ($r.Status -eq 409 -and $r.Message -eq 'An Account With This Sign-In Email Already Exists.' -and $w.Status -eq 422 -and $w.Message -eq 'The Selected Mission Parish Is Not Valid For This Parish.' -and $x.Status -eq 422 -and $x.Message -eq 'State Is Required For The Selected Country.')

    Invoke-Sql "UPDATE Parish.ParishSetting SET IsAutomaticCode = 0 WHERE ParishId = $parishId;" | Out-Null
    $r = Invoke-Form 'POST' 'Staff' 'SaveStaff' (New-StaffFields @{ loginEmail = $mail.x }) $adminToken
    $w = Invoke-Form 'POST' 'Staff' 'SaveStaff' (New-StaffFields @{ loginEmail = $mail.x; code = 'STF-1' }) $adminToken
    $x = Invoke-Form 'POST' 'Staff' 'SaveStaff' (New-StaffFields @{ loginEmail = $mail.d; code = "$tag-S9"; firstName = 'Dora' }) $adminToken
    $doraId = [int]$x.Data
    Invoke-Sql "UPDATE Parish.ParishSetting SET IsAutomaticCode = 1 WHERE ParishId = $parishId;" | Out-Null
    Add-Case 'E4-08' 'Typed codes: none, the code of staff one, then a free code' '422 Staff Id Is Required., 409 A Staff Member With This Id Already Exists., 201' "$($r.Status) $($r.Message), $($w.Status) $($w.Message), $($x.Status)" ($r.Status -eq 422 -and $r.Message -eq 'Staff Id Is Required.' -and $w.Status -eq 409 -and $w.Message -eq 'A Staff Member With This Id Already Exists.' -and $x.Status -eq 201 -and $doraId -gt 0)

    $r = Invoke-Form 'POST' 'Staff' 'SaveStaff' (New-StaffFields @{ loginEmail = $mail.b; password = $passB; confirmPassword = $passB; firstName = 'Bea' }) $noahToken
    $beaId = [int]$r.Data
    $beaCode = (Invoke-Api 'GET' 'Staff' 'GetStaff' $null $adminToken "?id=$beaId").Data.staff.code
    $c = Invoke-Form 'POST' 'Staff' 'SaveStaff' (New-StaffFields @{ loginEmail = $mail.c; firstName = 'Cyrus'; primaryRoleId = '1'; roleIds = @('1') }) $adminToken
    $cyrusId = [int]$c.Data
    Add-Case 'E4-09' 'A Staff user adds a staff member (the next code); the Admin adds an Admin staff member' '201 STF-2, 201' "$($r.Status) $beaCode, $($c.Status)" ($r.Status -eq 201 -and $beaCode -eq 'STF-2' -and $c.Status -eq 201)
    #endregion

    #region Staff: protection, update, photo, password
    $r = Invoke-Form 'PUT' 'Staff' 'UpdateStaff' (New-StaffFields @{ id = "$cyrusId"; loginEmail = $mail.c; firstName = 'Cyrus'; primaryRoleId = '1'; roleIds = @('1'); password = ''; confirmPassword = '' }) $noahToken
    $w = Invoke-Api 'DELETE' 'Staff' 'DeleteStaff' $null $noahToken "?id=$cyrusId"
    $x = Invoke-Api 'PUT' 'Staff' 'ArchiveStaff' $null $noahToken "?id=$cyrusId"
    Add-Case 'E4-10' 'A Staff user changes, deletes or archives an Admin account' '422 Only An Administrator Can Change An Administrator Account. (x3)' "$($r.Status) $($r.Message), $($w.Status), $($x.Status)" ($r.Status -eq 422 -and $r.Message -eq 'Only An Administrator Can Change An Administrator Account.' -and $w.Status -eq 422 -and $x.Status -eq 422)

    $r = Invoke-Form 'PUT' 'Staff' 'UpdateStaff' (New-StaffFields @{ id = "$noahId"; roleIds = @('7'); password = ''; confirmPassword = '' }) $noahToken
    $w = Invoke-Api 'DELETE' 'Staff' 'DeleteStaff' $null $noahToken "?id=$noahId"
    $x = Invoke-Api 'PUT' 'Staff' 'ArchiveStaff' $null $noahToken "?id=$noahId"
    $y = Invoke-Form 'PUT' 'Staff' 'UpdateStaff' (New-StaffFields @{ id = "$noahId"; roleIds = @('7', "$clerkRoleId"); missionParishId = "$mission1"; mobile = '(555) 777-8888'; password = ''; confirmPassword = '' }) $noahToken
    Add-Case 'E4-11' 'The own account: dropping an own role, deleting and archiving it are refused; editing the own contact details with the same roles works' '422 You Cannot Change The Roles Or Status Of Your Own Account, Or Delete Or Archive It. (x3), 200' "$($r.Status) $($r.Message), $($w.Status), $($x.Status), $($y.Status)" ($r.Status -eq 422 -and $r.Message -eq 'You Cannot Change The Roles Or Status Of Your Own Account, Or Delete Or Archive It.' -and $w.Status -eq 422 -and $x.Status -eq 422 -and $y.Status -eq 200)

    $filesBefore = Get-PhotoFiles
    $r = Invoke-Form 'PUT' 'Staff' 'UpdateStaff' (New-StaffFields @{ id = "$beaId"; loginEmail = $mail.b; firstName = 'Beatrice'; roleIds = @('7', "$readerRoleId"); password = ''; confirmPassword = '' }) $adminToken 'photo' 'bea.jpg' $jpeg
    $g = Invoke-Api 'GET' 'Staff' 'GetStaff' $null $adminToken "?id=$beaId"
    $f = Invoke-Download 'Staff' 'GetStaffPhoto' $adminToken "?id=$beaId"
    $old = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $mail.b; password = $passB } ''
    Add-Case 'E4-12' 'UpdateStaff: renamed, another role, a JPEG photo, an empty password (kept); the code never changes' '200 Updated successfully.; Beatrice, roles 7 and the reader role, code STF-2, image/jpeg (+1 file); the old password still signs in' "$($r.Status) $($r.Message); $($g.Data.staff.firstName), roles $(@($g.Data.roleIds) -join ','), $($g.Data.staff.code), $($f.ContentType) (+$((Get-PhotoFiles) - $filesBefore)); sign-in $($old.Status)" ($r.Status -eq 200 -and $r.Message -eq 'Updated successfully.' -and $g.Data.staff.firstName -eq 'Beatrice' -and @($g.Data.roleIds).Count -eq 2 -and (@($g.Data.roleIds) -contains $readerRoleId) -and $g.Data.staff.code -eq 'STF-2' -and $f.ContentType -eq 'image/jpeg' -and ((Get-PhotoFiles) - $filesBefore) -eq 1 -and $old.Status -eq 200)

    $filesBefore = Get-PhotoFiles
    $r = Invoke-Form 'PUT' 'Staff' 'UpdateStaff' (New-StaffFields @{ id = "$beaId"; loginEmail = $mail.b; firstName = 'Beatrice'; password = $passNoah2; confirmPassword = $passNoah2 }) $adminToken 'photo' 'bea2.png' $png
    $new = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $mail.b; password = $passNoah2 } ''
    $old = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $mail.b; password = $passB } ''
    $removed = Invoke-Form 'PUT' 'Staff' 'UpdateStaff' (New-StaffFields @{ id = "$beaId"; loginEmail = $mail.b; firstName = 'Beatrice'; password = ''; confirmPassword = ''; removePhoto = 'true' }) $adminToken
    $f = Invoke-Download 'Staff' 'GetStaffPhoto' $adminToken "?id=$beaId"
    Add-Case 'E4-13' 'A new photo replaces the old file; a new password replaces the old one; RemovePhoto deletes the file' '200; one file fewer after the replacement and the removal; new 200, old refused; 200, photo 404' "$($r.Status) ($((Get-PhotoFiles) - $filesBefore) files after both); new $($new.Status), old $($old.Status); $($removed.Status), photo $($f.Status)" ($r.Status -eq 200 -and $new.Status -eq 200 -and $old.Status -ne 200 -and $removed.Status -eq 200 -and $f.Status -eq 404 -and ((Get-PhotoFiles) - $filesBefore) -eq -1)
    #endregion

    #region Staff: lists, archive, restore, delete, scope
    $r = Invoke-Api 'GET' 'Staff' 'GetStaffList' $null $readerToken '?pageNumber=1&pageSize=2&sortBy=code'
    $s = Invoke-Api 'GET' 'Staff' 'GetStaffList' $null $adminToken '?search=Beat'
    $b = Invoke-Api 'GET' 'Staff' 'GetStaffList' $null $adminToken '?pageSize=100000'
    Add-Case 'E4-14' 'GetStaffList as the reader: a page of 2 of 4 by code; the search by first name; an oversized page' '2 of 4, the typed code first; 1 found; 400' "$(@($r.Data.items).Count) of $($r.Data.totalCount), $(@($r.Data.items)[0].code) first; $($s.Data.totalCount) found; $($b.Status)" ($r.Status -eq 200 -and @($r.Data.items).Count -eq 2 -and $r.Data.totalCount -eq 4 -and @($r.Data.items)[0].code -eq "$tag-S9" -and $s.Data.totalCount -eq 1 -and $b.Status -eq 400)

    $r = Invoke-Api 'PUT' 'Staff' 'ArchiveStaff' $null $readerToken "?id=$beaId"
    $w = Invoke-Api 'PUT' 'Staff' 'ArchiveStaff' $null $adminToken "?id=$beaId"
    $live = Invoke-Api 'GET' 'Staff' 'GetStaffList' $null $adminToken
    $arch = Invoke-Api 'GET' 'Staff' 'GetArchivedStaff' $null $adminToken
    $denied = Invoke-Api 'GET' 'Staff' 'GetArchivedStaff' $null $readerToken
    $dead = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $mail.b; password = $passNoah2 } ''
    Add-Case 'E4-15' 'ArchiveStaff as the reader (Read Only), then by the Admin: out of the list, in Archive Users, no sign-in; the reader has Deny on Archive Users' '403, 200 Archived Successfully.; 3 live, 1 archived; 403; sign-in refused' "$($r.Status), $($w.Status) $($w.Message); $($live.Data.totalCount) live, $($arch.Data.totalCount) archived; $($denied.Status); sign-in $($dead.Status)" ($r.Status -eq 403 -and $w.Status -eq 200 -and $w.Message -eq 'Archived Successfully.' -and $live.Data.totalCount -eq 3 -and $arch.Data.totalCount -eq 1 -and @($arch.Data.items)[0].id -eq $beaId -and $denied.Status -eq 403 -and $dead.Status -ne 200)

    $r = Invoke-Api 'PUT' 'Staff' 'RestoreStaff' $null $adminToken "?id=$beaId"
    $w = Invoke-Api 'PUT' 'Staff' 'RestoreStaff' $null $adminToken "?id=$beaId"
    $alive = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $mail.b; password = $passNoah2 } ''
    Add-Case 'E4-16' 'RestoreStaff brings the account back; a second restore finds nothing' '200 Restored Successfully., 404; sign-in works' "$($r.Status) $($r.Message), $($w.Status); sign-in $($alive.Status)" ($r.Status -eq 200 -and $r.Message -eq 'Restored Successfully.' -and $w.Status -eq 404 -and $alive.Status -eq 200)

    $x = Invoke-Form 'POST' 'Staff' 'SaveStaff' (New-StaffFields @{ loginEmail = $mail.x; firstName = 'Xena' }) $admin2Token
    $xenaId = [int]$x.Data
    $r = Invoke-Api 'DELETE' 'Staff' 'DeleteStaff' $null $adminToken "?id=$xenaId"
    $g = Invoke-Api 'GET' 'Staff' 'GetStaff' $null $adminToken "?id=$xenaId"
    Add-Case 'E4-17' 'A staff member of another parish cannot be read or deleted' '201 in parish two; 404, 404' "$($x.Status); $($r.Status), $($g.Status)" ($x.Status -eq 201 -and $r.Status -eq 404 -and $g.Status -eq 404)

    $filesBefore = Get-PhotoFiles
    $r = Invoke-Api 'DELETE' 'Staff' 'DeleteStaff' $null $adminToken "?id=$noahId"
    $g = Invoke-Api 'GET' 'Staff' 'GetStaff' $null $adminToken "?id=$noahId"
    $deleted = Get-Scalar "SELECT CAST(IsDeleted AS varchar(1)) FROM dbo.UserDetails WHERE Id = $noahId;"
    $again = Invoke-Api 'DELETE' 'Staff' 'DeleteStaff' $null $adminToken "?id=$noahId"
    Add-Case 'E4-18' 'DeleteStaff: the account is deleted with the staff row and the photo file is removed; a second delete finds nothing' '200 Deleted successfully.; 404; account deleted; one file fewer; 404' "$($r.Status) $($r.Message); $($g.Status); deleted $deleted; $((Get-PhotoFiles) - $filesBefore); $($again.Status)" ($r.Status -eq 200 -and $r.Message -eq 'Deleted successfully.' -and $g.Status -eq 404 -and $deleted -eq '1' -and ((Get-PhotoFiles) - $filesBefore) -eq -1 -and $again.Status -eq 404)
    #endregion

    #region Staff notes
    $r = Invoke-Api 'POST' 'StaffNote' 'SaveNote' @{ staffId = $beaId; noteDate = '2026-01-10'; title = 'Review'; notes = 'Annual Review.' } $adminToken
    $noteId = [int]$r.Data
    $w = Invoke-Api 'POST' 'StaffNote' 'SaveNote' @{ staffId = $beaId; noteDate = '2026-01-10'; notes = 'Annual Review.' } $adminToken
    $x = Invoke-Api 'POST' 'StaffNote' 'SaveNote' @{ staffId = $xenaId; noteDate = '2026-01-10'; notes = 'Wrong Parish.' } $adminToken
    $y = Invoke-Api 'POST' 'StaffNote' 'SaveNote' @{ staffId = $beaId; noteDate = '2026-01-10'; notes = 'x' } $readerToken
    Add-Case 'E4-20' 'SaveNote on a staff member; the same note on the same date; a staff member of another parish; the reader' '201, 409 The Same Note Already Exists On This Date., 422 The Selected Staff Member Is Not Valid., 403' "$($r.Status), $($w.Status) $($w.Message), $($x.Status) $($x.Message), $($y.Status)" ($r.Status -eq 201 -and $noteId -gt 0 -and $w.Status -eq 409 -and $w.Message -eq 'The Same Note Already Exists On This Date.' -and $x.Status -eq 422 -and $x.Message -eq 'The Selected Staff Member Is Not Valid.' -and $y.Status -eq 403)

    $r = Invoke-Api 'POST' 'StaffNote' 'SaveNote' @{ staffId = $beaId; noteDate = '2026-02-15'; notes = 'Second Note.' } $adminToken
    $note2Id = [int]$r.Data
    $l = Invoke-Api 'GET' 'StaffNote' 'GetNotes' $null $readerToken "?staffId=$beaId"
    $u = Invoke-Api 'PUT' 'StaffNote' 'UpdateNote' @{ id = $note2Id; staffId = $beaId; noteDate = '2026-02-16'; title = 'Edited'; notes = 'Second Note Edited.' } $adminToken
    $d = Invoke-Api 'DELETE' 'StaffNote' 'DeleteNote' $null $adminToken "?id=$note2Id"
    $g = Invoke-Api 'GET' 'StaffNote' 'GetNote' $null $adminToken "?id=$note2Id"
    Add-Case 'E4-21' 'GetNotes (the reader may read) latest first; UpdateNote; DeleteNote' '2 rows, the February note first; 200 Updated successfully.; 200 Deleted successfully., then 404' "$(@($l.Data).Count) rows, first $(@($l.Data)[0].id); $($u.Status) $($u.Message); $($d.Status) $($d.Message), $($g.Status)" ($l.Status -eq 200 -and @($l.Data).Count -eq 2 -and @($l.Data)[0].id -eq $note2Id -and $u.Status -eq 200 -and $u.Message -eq 'Updated successfully.' -and $d.Status -eq 200 -and $d.Message -eq 'Deleted successfully.' -and $g.Status -eq 404)
    #endregion
}
finally
{
    #region Cleanup
    $stored = @(Invoke-Sql "SELECT up.PhotoFileName FROM Parish.UserProfile AS up INNER JOIN dbo.UserDetails AS u ON u.Id = up.UserId WHERE u.Email LIKE N'$tag.%$domain' AND up.PhotoFileName IS NOT NULL;" | Where-Object { $_ -and $_.Trim() })
    foreach ($name in $stored) { Remove-Item (Join-Path $photoFolder $name.Trim()) -Force -ErrorAction SilentlyContinue }
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DELETE n FROM Parish.StaffNote AS n INNER JOIN Parish.Staff AS s ON s.UserId = n.StaffId INNER JOIN dbo.Parish AS p ON p.Id = s.ParishId WHERE p.DioceseId = @DioceseId;
DELETE s FROM Parish.Staff AS s INNER JOIN dbo.Parish AS p ON p.Id = s.ParishId WHERE p.DioceseId = @DioceseId;
DELETE c FROM Parish.CodeCounter AS c INNER JOIN dbo.Parish AS p ON p.Id = c.ParishId WHERE p.DioceseId = @DioceseId;
DELETE s FROM Parish.ParishSetting AS s INNER JOIN dbo.Parish AS p ON p.Id = s.ParishId WHERE p.DioceseId = @DioceseId;
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @DioceseId;
DELETE up FROM Parish.UserProfile AS up INNER JOIN dbo.UserDetails AS u ON u.Id = up.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE r FROM dbo.Role AS r INNER JOIN dbo.Parish AS p ON p.Id = r.ParishId WHERE p.DioceseId = @DioceseId;
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId AND MainParishId IS NOT NULL;
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'E4-99' 'Cleanup: the test diocese, parishes, roles, rights, staff, accounts, profiles, notes, settings, counters and photo files are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
