# End-to-end checks of Diocese phase 4, items 3.7 and 3.8 (Staff: list, get, add with roles and codes, update, delete, photo, own-account rules, rights) against a running Diocese API and a
# database that scripts 001 to 086 and 1.GoLiveScript/001 were applied to. Usage (the API must be running; direct: http://localhost:5083, through the gateway: http://localhost:5080/diocese):
#   $env:E2E_ADMIN_EMAIL = 'admin@local.test'; $env:E2E_ADMIN_PASSWORD = '<the password of the diocese administrator>'
#   powershell -File e2e-phase4-staff.ps1 [-BaseUrl http://localhost:5083] [-SqlServer .\SQLEXPRESS] [-Database optionccom_parish_local] [-UseUserSecrets] [-FileRoot <ApplicationFilePath:Doc_BasePath of the API>]
# The database is reached with Windows authentication (-E) unless -UseUserSecrets is given, which reads ConnectionStrings:ConnString from the user-secrets of the Diocese API project (the shared
# development server). No password is written to a file or printed. Everything the script makes (staff, accounts, roles, parishes, files, access rights) has an e-mail ending @e2e-staff.local or a
# name starting E2E and is removed in the finally block; the staff code setting and the access rights are restored. -FileRoot lets the script check that a replaced or removed photo file is gone.
param(
    [string]$BaseUrl = 'http://localhost:5083',
    [string]$SqlServer = '.\SQLEXPRESS',
    [string]$Database = 'optionccom_parish_local',
    [string]$FileRoot = '',
    [switch]$UseUserSecrets
)

$ErrorActionPreference = 'Stop'
$email = $env:E2E_ADMIN_EMAIL
$password = $env:E2E_ADMIN_PASSWORD
if (-not $email -or -not $password) { throw 'Set E2E_ADMIN_EMAIL and E2E_ADMIN_PASSWORD (the Diocese administrator) in the environment.' }
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$featureId = 17
$domain = '@e2e-staff.local'
$strong = 'Tmp#' + ([guid]::NewGuid().ToString('N').Substring(0, 12)) + 'Aa9'
$changed = 'Chg#' + ([guid]::NewGuid().ToString('N').Substring(0, 12)) + 'Bb8'

#region Database access
$sqlArguments = @('-S', $SqlServer, '-d', $Database, '-C', '-I', '-b', '-W', '-h', '-1', '-s', '|')
if ($UseUserSecrets)
{
    $project = Join-Path $repo 'Source\Backend\src\Services\Diocese\CatholicConnect.Diocese.API'
    $line = (dotnet user-secrets list --project $project) | Where-Object { $_ -like 'ConnectionStrings:ConnString*' } | Select-Object -First 1
    if (-not $line) { throw 'ConnectionStrings:ConnString is not in the user-secrets of the Diocese API project.' }
    $parts = @{}
    foreach ($pair in $line.Substring($line.IndexOf('=') + 1).Trim().Split(';')) { if ($pair -match '^\s*([^=]+)=(.*)$') { $parts[$Matches[1].Trim().ToLower()] = $Matches[2].Trim() } }
    $server = $parts['server']; if (-not $server) { $server = $parts['data source'] }
    $db = $parts['database']; if (-not $db) { $db = $parts['initial catalog'] }
    $user = $parts['user id']; if (-not $user) { $user = $parts['uid'] }
    $env:SQLCMDPASSWORD = $parts['password']; if (-not $env:SQLCMDPASSWORD) { $env:SQLCMDPASSWORD = $parts['pwd'] }
    $sqlArguments = @('-S', $server, '-U', $user, '-d', $db, '-C', '-I', '-b', '-W', '-h', '-1', '-s', '|')
}
else
{
    $sqlArguments += '-E'
}

function Invoke-Sql([string]$query)
{
    $output = & sqlcmd @sqlArguments -Q "SET NOCOUNT ON; $query"
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $output" }
    return $output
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
    return [pscustomobject]@{ Status = $status; Raw = $raw; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }); Bytes = $null; ContentType = '' }
}

function Invoke-Api([string]$method, [string]$controller, [string]$action, $body, [string]$token, [string]$query = '')
{
    $headers = @{}
    if ($token) { $headers['Authorization'] = "Bearer $token" }
    $arguments = @{ Uri = "$BaseUrl/api/v1/$controller/$action$query"; Method = $method; Headers = $headers; UseBasicParsing = $true }
    if ($null -ne $body) { $arguments['Body'] = ($body | ConvertTo-Json -Compress -Depth 8); $arguments['ContentType'] = 'application/json' }
    try
    {
        $response = Invoke-WebRequest @arguments
        $raw = $response.Content; $status = [int]$response.StatusCode
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        $status = [int]$failure.StatusCode
        $reader = New-Object System.IO.StreamReader($failure.GetResponseStream())
        $raw = $reader.ReadToEnd()
    }
    return ConvertTo-Answer $status $raw
}

# A GET that answers a file: the bytes and the media type.
function Invoke-ApiFile([string]$action, [string]$token, [string]$query)
{
    $headers = @{ Authorization = "Bearer $token" }
    try
    {
        $response = Invoke-WebRequest -Uri "$BaseUrl/api/v1/Staff/$action$query" -Method GET -Headers $headers -UseBasicParsing
        $answer = ConvertTo-Answer ([int]$response.StatusCode) ''
        $answer.Bytes = $response.RawContentStream.ToArray(); $answer.ContentType = [string]$response.Headers['Content-Type']
        return $answer
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        $reader = New-Object System.IO.StreamReader($failure.GetResponseStream())
        return ConvertTo-Answer ([int]$failure.StatusCode) $reader.ReadToEnd()
    }
}

# A multipart PUT with the staff id and one file part named image.
function Invoke-Upload([string]$token, [int]$id, [byte[]]$bytes, [string]$fileName)
{
    $boundary = [guid]::NewGuid().ToString('N')
    $stream = New-Object System.IO.MemoryStream
    $encoding = [Text.Encoding]::UTF8
    $head = "--$boundary`r`nContent-Disposition: form-data; name=`"id`"`r`n`r`n$id`r`n"
    $stream.Write($encoding.GetBytes($head), 0, $encoding.GetByteCount($head))
    if ($null -ne $bytes)
    {
        $part = "--$boundary`r`nContent-Disposition: form-data; name=`"image`"; filename=`"$fileName`"`r`nContent-Type: application/octet-stream`r`n`r`n"
        $stream.Write($encoding.GetBytes($part), 0, $encoding.GetByteCount($part))
        $stream.Write($bytes, 0, $bytes.Length)
        $stream.Write($encoding.GetBytes("`r`n"), 0, 2)
    }
    $tail = "--$boundary--`r`n"
    $stream.Write($encoding.GetBytes($tail), 0, $encoding.GetByteCount($tail))
    $headers = @{ Authorization = "Bearer $token" }
    try
    {
        $response = Invoke-WebRequest -Uri "$BaseUrl/api/v1/Staff/SaveStaffPhoto" -Method PUT -Headers $headers -ContentType "multipart/form-data; boundary=$boundary" -Body $stream.ToArray() -UseBasicParsing
        return ConvertTo-Answer ([int]$response.StatusCode) $response.Content
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        $reader = New-Object System.IO.StreamReader($failure.GetResponseStream())
        return ConvertTo-Answer ([int]$failure.StatusCode) $reader.ReadToEnd()
    }
}

[byte[]]$png = 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x01, 0x02, 0x03, 0x04
[byte[]]$jpeg = 0xFF, 0xD8, 0xFF, 0xE0, 0x05, 0x06, 0x07, 0x08

function New-StaffBody([string]$first, [string]$last, [string]$login, [string]$code = '', [int[]]$roles = @(7), [int]$primary = 7)
{
    $body = @{
        firstName = $first; lastName = $last; gender = 1; bloodGroupId = $script:bloodGroupId; mobile = '(555) 123-4567'; addressLine1 = '1 Church Street'; city = 'Springfield'
        stateId = $script:stateId; zipCode = '12345'; countryId = $script:countryId; mailingSameAsAddress = $true; loginEmail = $login; password = $strong; confirmPassword = $strong
        isLocked = $false; isActive = $true; primaryRoleId = $primary; roleIds = $roles
    }
    if ($code) { $body['code'] = $code }
    return $body
}

function Add-Staff($token, $body) { return Invoke-Api 'POST' 'Staff' 'SaveStaff' $body $token }

function Set-Right([int]$dioceseId, [int]$role, [int]$value)
{
    Invoke-Sql "IF EXISTS (SELECT 1 FROM Diocese.ModuleRight WHERE DioceseId = $dioceseId AND RoleId = $role AND FeatureId = $featureId) UPDATE Diocese.ModuleRight SET AccessRight = $value WHERE DioceseId = $dioceseId AND RoleId = $role AND FeatureId = $featureId ELSE INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight) VALUES ($dioceseId, $role, $featureId, $value)" | Out-Null
}

function Remove-E2eData
{
    Invoke-Sql @"
DECLARE @u TABLE (Id int PRIMARY KEY);
INSERT INTO @u SELECT Id FROM dbo.UserDetails WHERE Email LIKE N'%$domain';
DECLARE @p TABLE (Id int PRIMARY KEY);
INSERT INTO @p SELECT Id FROM dbo.Parish WHERE Email LIKE N'%$domain';
UPDATE dbo.Parish SET PastorId = NULL, AdminUserId = NULL WHERE Id IN (SELECT Id FROM @p);
UPDATE dbo.UserDetails SET ParishId = NULL WHERE Id IN (SELECT Id FROM @u);
DELETE FROM Diocese.Staff WHERE UserId IN (SELECT Id FROM @u);
DELETE FROM Diocese.Person WHERE UserId IN (SELECT Id FROM @u);
DELETE FROM dbo.UserRole WHERE UserId IN (SELECT Id FROM @u);
DELETE FROM dbo.UserDetails WHERE Id IN (SELECT Id FROM @u);
DELETE FROM dbo.Parish WHERE Id IN (SELECT Id FROM @p) AND MainParishId IS NOT NULL;
DELETE FROM dbo.Parish WHERE Id IN (SELECT Id FROM @p);
DELETE FROM Diocese.ModuleRight WHERE RoleId IN (SELECT Id FROM dbo.Role WHERE Name LIKE N'E2E Staff%');
DELETE FROM dbo.Role WHERE Name LIKE N'E2E Staff%';
"@ | Out-Null
}
#endregion

$token = $null; $dioceseId = $null; $roleId = $null; $rightBefore = $null; $staffRightBefore = $null; $settingBefore = $null; $counterBefore = $null
$script:bloodGroupId = 0; $script:stateId = 0; $script:countryId = 0
try
{
    #region Sign in and remember what to restore
    $signIn = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $email; password = $password } $null
    Add-Case 'SF-1' 'Sign in as the diocese administrator' '200 with a token' "$($signIn.Status)" ($signIn.Status -eq 200 -and $signIn.Data.token)
    $token = $signIn.Data.token
    if (-not $token) { throw 'Cannot continue without a token.' }
    $adminId = [int](Invoke-Sql "SELECT Id FROM dbo.UserDetails WHERE Email = N'$email'")
    $dioceseId = [int](Invoke-Sql "SELECT DioceseId FROM dbo.UserDetails WHERE Id = $adminId")
    $roleId = [int]$signIn.Data.roles[0].roleId
    $rightBefore = (Invoke-Sql "SELECT AccessRight FROM Diocese.ModuleRight WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = $featureId")
    $staffRightBefore = (Invoke-Sql "SELECT AccessRight FROM Diocese.ModuleRight WHERE DioceseId = $dioceseId AND RoleId = 7 AND FeatureId = $featureId")
    $settingBefore = (Invoke-Sql "SELECT CAST(IsAutoCode AS varchar(1)) + '|' + ISNULL(StaffPrefix, N'') FROM Diocese.DioceseSetting WHERE DioceseId = $dioceseId")
    $counterBefore = (Invoke-Sql "SELECT CAST(LastNumber AS varchar(12)) FROM Diocese.CodeCounter WHERE DioceseId = $dioceseId AND CodeKind = 4")
    Remove-E2eData
    Set-Right $dioceseId $roleId 1
    # Typed codes first; the roles of this diocese and of another one (a role id of another diocese must be refused).
    Invoke-Sql "IF EXISTS (SELECT 1 FROM Diocese.DioceseSetting WHERE DioceseId = $dioceseId) UPDATE Diocese.DioceseSetting SET IsAutoCode = 0, StaffPrefix = N'E2S' WHERE DioceseId = $dioceseId ELSE INSERT INTO Diocese.DioceseSetting (DioceseId, IsAutoCode, StaffPrefix) VALUES ($dioceseId, 0, N'E2S')" | Out-Null
    $ownRole = [int](Invoke-Sql "INSERT INTO dbo.Role (Name, RoleType, DioceseId) VALUES (N'E2E Staff Own Role', 1, $dioceseId); SELECT SCOPE_IDENTITY()")
    $secondRole = [int](Invoke-Sql "INSERT INTO dbo.Role (Name, RoleType, DioceseId) VALUES (N'E2E Staff Second Role', 1, $dioceseId); SELECT SCOPE_IDENTITY()")
    $otherDiocese = Invoke-Sql "SELECT TOP 1 Id FROM dbo.Diocese WHERE Id <> $dioceseId ORDER BY Id"
    $foreignRole = 0
    if ($otherDiocese -and "$otherDiocese" -match '^\d+$') { $foreignRole = [int](Invoke-Sql "INSERT INTO dbo.Role (Name, RoleType, DioceseId) VALUES (N'E2E Staff Foreign Role', 1, $([int]$otherDiocese)); SELECT SCOPE_IDENTITY()") }
    #endregion

    #region Anonymous and the form lists
    $anonymous = Invoke-Api 'GET' 'Staff' 'GetStaffMembers' $null $null
    Add-Case 'SF-2' 'Anonymous call is refused' '401' "$($anonymous.Status)" ($anonymous.Status -eq 401)

    $options = Invoke-Api 'GET' 'Staff' 'GetStaffOptions' $null $token
    $o = $options.Data
    $script:bloodGroupId = [int]$o.bloodGroups[0].id
    $state = $o.states[0]; $script:stateId = [int]$state.id; $script:countryId = [int]$state.countryId
    $offered = @($o.roles | ForEach-Object { [int]$_.id })
    Add-Case 'SF-3' 'The form lists' '200; roles 7 and this diocese roles only (no Admin 1, no foreign role); prefixes, blood groups, countries, states not empty; code setting typed with prefix E2S' "$($options.Status) roles $($offered -join ',') codes $($o.codeSetting.isAutoCode)/$($o.codeSetting.prefix)" (
        $options.Status -eq 200 -and ($offered -contains 7) -and ($offered -contains $ownRole) -and ($offered -contains $secondRole) -and -not ($offered -contains 1) -and ($foreignRole -eq 0 -or -not ($offered -contains $foreignRole)) -and
        @($o.prefixes).Count -gt 0 -and @($o.bloodGroups).Count -gt 0 -and @($o.countries).Count -gt 0 -and @($o.states).Count -gt 0 -and $o.codeSetting.isAutoCode -eq $false -and $o.codeSetting.prefix -eq 'E2S')
    #endregion

    #region Add with typed codes
    $parishBody = @{ code = 'E2ESP1'; name = 'E2E Staff Parish'; patron = 'Saint Test'; startedOn = '1990-01-01'; establishedOn = '1990-01-01'; addressLine1 = '2 Church Street'; city = 'Springfield'; stateId = $script:stateId; zipCode = '12345'; countryId = $script:countryId
        mobile = '(555) 123-4567'; email = "parish$domain"; adminFirstName = 'Parishadmin'; adminLastName = 'Staffone'; adminGender = 0; adminEmail = "parishadmin$domain"; adminPassword = $strong; adminConfirmPassword = $strong }
    $madeParish = Invoke-Api 'POST' 'Parish' 'SaveParish' $parishBody $token
    if ($madeParish.Status -ne 201) { throw "Could not create the test parish: $($madeParish.Status) $($madeParish.Raw)" }
    $parishId = [int]$madeParish.Data
    $missionBody = @{ code = 'E2ESM1'; name = 'E2E Staff Mission'; patron = 'Saint Test'; mainParishId = $parishId; startedOn = '1995-01-01'; establishedOn = '1995-01-01'; addressLine1 = '3 Church Street'; city = 'Springfield'; stateId = $script:stateId; zipCode = '12345'; countryId = $script:countryId
        mobile = '(555) 123-4567'; email = "mission$domain" }
    $madeMission = Invoke-Api 'POST' 'MissionParish' 'SaveMissionParish' $missionBody $token
    $missionId = $(if ($madeMission.Status -eq 201) { [int]$madeMission.Data } else { 0 })

    $alpha = New-StaffBody 'E2eFirst' 'E2eStaffAlpha' "alpha$domain" 'E2E001' @(7, $ownRole) 7
    $alpha['middleName'] = 'Mid'; $alpha['prefixId'] = [int]$o.prefixes[0].id; $alpha['birthDate'] = '1985-03-02'; $alpha['contactEmail'] = "alpha-contact$domain"; $alpha['parishId'] = $parishId; $alpha['notes'] = '<p>note</p>'
    if ($missionId -gt 0) { $alpha['missionParishId'] = $missionId }
    $add = Add-Staff $token $alpha
    $alphaId = [int]$add.Data
    Add-Case 'SF-4' 'Add a staff member with a typed code, two roles and a profile' '201 Saved Successfully. and the new id' "$($add.Status) $($add.Message) id $alphaId" ($add.Status -eq 201 -and $add.Message -eq 'Saved Successfully.' -and $alphaId -gt 0)

    $account = Invoke-Sql "SELECT CAST(u.PrimaryRoleId AS varchar(6)) + '|' + CAST(u.Gender AS varchar(2)) + '|' + CAST(u.HasDiocesePortalAccess AS varchar(1)) + '|' + ISNULL(CAST(u.ParishId AS varchar(12)), 'null') + '|' + CAST(u.IsActive AS varchar(1)) + '|' + CAST(u.IsLocked AS varchar(1)) + '|' + CAST(u.CreatedBy AS varchar(12)) FROM dbo.UserDetails u WHERE u.Id = $alphaId"
    Add-Case 'SF-5' 'The account: primary role, gender, diocese access, no parish scope, active, unlocked, created by the signed-in user' "7|1|1|null|1|0|$adminId" "$account" ($account -eq "7|1|1|null|1|0|$adminId")
    $roles = Invoke-Sql "SELECT STRING_AGG(CAST(RoleId AS varchar(8)), ',') WITHIN GROUP (ORDER BY RoleId) FROM dbo.UserRole WHERE UserId = $alphaId"
    $staffRow = Invoke-Sql "SELECT Code + '|' + CAST(ParishId AS varchar(12)) FROM Diocese.Staff WHERE UserId = $alphaId"
    Add-Case 'SF-6' 'Two role rows and the staff row with the typed code and the parish' "7,$ownRole|E2E001|$parishId" "$roles|$staffRow" ("$roles|$staffRow" -eq "7,$ownRole|E2E001|$parishId")
    $matches = Invoke-Sql "SELECT CAST(dbo.fn_PasswordMatches(PasswordEncrypted, N'$strong') AS varchar(1)) FROM dbo.UserDetails WHERE Id = $alphaId"
    Add-Case 'SF-7' 'The password is stored encrypted and matches' '1' "$matches" ($matches -eq '1')
    $person = Invoke-Sql "SELECT ISNULL(ContactEmail, '') + '|' + Mobile + '|' + CAST(StateId AS varchar(12)) + '|' + CAST(CountryId AS varchar(12)) + '|' + CAST(MailingSameAsAddress AS varchar(1)) FROM Diocese.Person WHERE UserId = $alphaId"
    Add-Case 'SF-8' 'The profile: contact e-mail, mobile, state and country in their own columns (not swapped), mailing same as physical' "alpha-contact$domain|(555) 123-4567|$($script:stateId)|$($script:countryId)|1" "$person" ($person -eq "alpha-contact$domain|(555) 123-4567|$($script:stateId)|$($script:countryId)|1")

    $dupCode = Add-Staff $token (New-StaffBody 'E2eDup' 'E2eStaffBeta' "beta$domain" 'E2E001')
    Add-Case 'SF-9' 'A code already used in the diocese' '409 Staff Id Already Exists.' "$($dupCode.Status) $($dupCode.Message)" ($dupCode.Status -eq 409 -and $dupCode.Message -eq 'Staff Id Already Exists.')
    $dupLogin = Add-Staff $token (New-StaffBody 'E2eDup' 'E2eStaffGamma' "alpha$domain" 'E2E002')
    Add-Case 'SF-10' 'A login e-mail already used by an account' '409 Login Email Already Exists.' "$($dupLogin.Status) $($dupLogin.Message)" ($dupLogin.Status -eq 409 -and $dupLogin.Message -eq 'Login Email Already Exists.')
    $dupContactBody = New-StaffBody 'E2eDup' 'E2eStaffDelta' "delta$domain" 'E2E003'; $dupContactBody['contactEmail'] = "alpha-contact$domain"
    $dupContact = Add-Staff $token $dupContactBody
    Add-Case 'SF-11' 'A contact e-mail already used by a person of the diocese' '409 Contact Email Already Exists.' "$($dupContact.Status) $($dupContact.Message)" ($dupContact.Status -eq 409 -and $dupContact.Message -eq 'Contact Email Already Exists.')
    $noCode = Add-Staff $token (New-StaffBody 'E2eNo' 'E2eStaffEcho' "echo$domain")
    Add-Case 'SF-12' 'A typed-code diocese and no code' '422 Id Is Required.' "$($noCode.Status) $($noCode.Message)" ($noCode.Status -eq 422 -and $noCode.Message -eq 'Id Is Required.')
    $refused = [int](Invoke-Sql "SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'beta%$domain' OR Email LIKE N'gamma%$domain' OR Email LIKE N'delta%$domain' OR Email LIKE N'echo%$domain'")
    Add-Case 'SF-13' 'The refused adds saved nothing' '0 accounts' "$refused" ($refused -eq 0)
    $adminRole = Add-Staff $token (New-StaffBody 'E2eBad' 'E2eStaffFoxtrot' "foxtrot$domain" 'E2E004' @(1) 1)
    Add-Case 'SF-14' 'The Admin role is never given from this page' '400' "$($adminRole.Status)" ($adminRole.Status -eq 400)
    if ($foreignRole -gt 0)
    {
        $foreign = Add-Staff $token (New-StaffBody 'E2eBad' 'E2eStaffGolf' "golf$domain" 'E2E005' @(7, $foreignRole) 7)
        Add-Case 'SF-15' 'A role that belongs to another diocese' '422 A Selected Role Cannot Be Given To Staff.' "$($foreign.Status) $($foreign.Message)" ($foreign.Status -eq 422 -and $foreign.Message -eq 'A Selected Role Cannot Be Given To Staff.')
    }
    $pastorRole = Add-Staff $token (New-StaffBody 'E2eBad' 'E2eStaffHotel' "hotel$domain" 'E2E006' @(6) 6)
    Add-Case 'SF-16' 'A global role that is not the Staff role (Pastor)' '422 A Selected Role Cannot Be Given To Staff.' "$($pastorRole.Status) $($pastorRole.Message)" ($pastorRole.Status -eq 422 -and $pastorRole.Message -eq 'A Selected Role Cannot Be Given To Staff.')
    $badParish = New-StaffBody 'E2eBad' 'E2eStaffIndia' "india$domain" 'E2E007'; $badParish['parishId'] = 2147483000
    $badParishAnswer = Add-Staff $token $badParish
    Add-Case 'SF-17' 'A parish that does not exist in the diocese' '422 Parish Or Mission Parish Is Not Valid.' "$($badParishAnswer.Status) $($badParishAnswer.Message)" ($badParishAnswer.Status -eq 422 -and $badParishAnswer.Message -eq 'Parish Or Mission Parish Is Not Valid.')
    $badState = New-StaffBody 'E2eBad' 'E2eStaffJuliet' "juliet$domain" 'E2E008'; $badState['stateId'] = [int]$state.id; $badState['countryId'] = 2147483000
    $badStateAnswer = Add-Staff $token $badState
    Add-Case 'SF-18' 'A state that does not belong to the country' '422 State Does Not Belong To The Selected Country.' "$($badStateAnswer.Status) $($badStateAnswer.Message)" ($badStateAnswer.Status -eq 422 -and $badStateAnswer.Message -eq 'State Does Not Belong To The Selected Country.')
    #endregion

    #region Validation answers 400 before the action runs
    $empty = Add-Staff $token @{ firstName = ''; lastName = ''; mobile = ''; addressLine1 = ''; city = ''; zipCode = ''; loginEmail = ''; roleIds = @() }
    Add-Case 'SF-19' 'An empty form' '400 with the required messages' "$($empty.Status)" ($empty.Status -eq 400 -and $empty.Raw -match 'First Name Is Required' -and $empty.Raw -match 'Last Name Is Required' -and $empty.Raw -match 'Mobile' -and $empty.Raw -match 'At Least One Role Is Required' -and $empty.Raw -match 'Password Is Required')
    $weak = New-StaffBody 'E2eVal' 'E2eStaffKilo' "kilo$domain" 'E2E009'; $weak['mobile'] = '5551234567'; $weak['password'] = 'weak'; $weak['confirmPassword'] = 'other'; $weak['birthDate'] = '2999-01-01'
    $weakAnswer = Add-Staff $token $weak
    Add-Case 'SF-20' 'A bad mobile number, a weak unconfirmed password and a future birth date' '400 with the messages' "$($weakAnswer.Status)" ($weakAnswer.Status -eq 400 -and $weakAnswer.Raw -match 'Please Enter Minimum 10 Digits' -and $weakAnswer.Raw -match 'Date Of Birth Cannot Be In The Future')
    $primary = New-StaffBody 'E2eVal' 'E2eStaffLima' "lima$domain" 'E2E010' @(7) $ownRole
    $primaryAnswer = Add-Staff $token $primary
    Add-Case 'SF-21' 'A primary role that is not one of the selected roles' '400 The Primary Role Must Be One Of The Selected Roles.' "$($primaryAnswer.Status)" ($primaryAnswer.Status -eq 400 -and $primaryAnswer.Raw -match 'The Primary Role Must Be One Of The Selected Roles')
    $mailing = New-StaffBody 'E2eVal' 'E2eStaffMike' "mike$domain" 'E2E011'; $mailing['mailingSameAsAddress'] = $false
    $mailingAnswer = Add-Staff $token $mailing
    Add-Case 'SF-22' 'A different mailing address without its fields' '400 Mailing Address Line 1 Is Required.' "$($mailingAnswer.Status)" ($mailingAnswer.Status -eq 400 -and $mailingAnswer.Raw -match 'Mailing Address Line 1 Is Required')
    $noGender = New-StaffBody 'E2eVal' 'E2eStaffNovember' "november$domain" 'E2E012'; $noGender.Remove('gender')
    $noGenderAnswer = Add-Staff $token $noGender
    Add-Case 'SF-23' 'No gender' '400 Gender Is Required.' "$($noGenderAnswer.Status)" ($noGenderAnswer.Status -eq 400 -and $noGenderAnswer.Raw -match 'Gender Is Required')
    #endregion

    #region Automatic codes
    Invoke-Sql "UPDATE Diocese.DioceseSetting SET IsAutoCode = 1 WHERE DioceseId = $dioceseId" | Out-Null
    $auto1 = Add-Staff $token (New-StaffBody 'E2eAuto' 'E2eStaffOne' "auto1$domain" 'IGNORED' @(7, $ownRole) $ownRole)
    $auto2 = Add-Staff $token (New-StaffBody 'E2eAuto' 'E2eStaffTwo' "auto2$domain")
    $auto1Id = [int]$auto1.Data; $auto2Id = [int]$auto2.Data
    $code1 = Invoke-Sql "SELECT Code FROM Diocese.Staff WHERE UserId = $auto1Id"; $code2 = Invoke-Sql "SELECT Code FROM Diocese.Staff WHERE UserId = $auto2Id"
    $n1 = $(if ($code1 -match '^E2S(\d+)$') { [int]$Matches[1] } else { -1 }); $n2 = $(if ($code2 -match '^E2S(\d+)$') { [int]$Matches[1] } else { -1 })
    Add-Case 'SF-24' 'Automatic codes: the prefix and the next number, a typed code is ignored, never reused' 'E2S<n> then E2S<n+1>' "$code1 then $code2" ($auto1.Status -eq 201 -and $auto2.Status -eq 201 -and $n1 -gt 0 -and $n2 -eq $n1 + 1)
    $optionsAuto = Invoke-Api 'GET' 'Staff' 'GetStaffOptions' $null $token
    Add-Case 'SF-25' 'The code setting is reported as automatic' 'isAutoCode true, prefix E2S' "$($optionsAuto.Data.codeSetting.isAutoCode)/$($optionsAuto.Data.codeSetting.prefix)" ($optionsAuto.Data.codeSetting.isAutoCode -eq $true -and $optionsAuto.Data.codeSetting.prefix -eq 'E2S')
    #endregion

    #region Get
    $get = Invoke-Api 'GET' 'Staff' 'GetStaff' $null $token "?id=$alphaId"
    $s = $get.Data.staff
    Add-Case 'SF-26' 'Get one staff member' '200; code E2E001; both role ids; contact e-mail; the parish; hasPhoto false' "$($get.Status) $($s.code) roles $(@($get.Data.roleIds) -join ',') $($s.contactEmail) parish $($s.parishId) photo $($s.hasPhoto)" (
        $get.Status -eq 200 -and $s.code -eq 'E2E001' -and (@($get.Data.roleIds) -contains 7) -and (@($get.Data.roleIds) -contains $ownRole) -and $s.contactEmail -eq "alpha-contact$domain" -and $s.parishId -eq $parishId -and $s.hasPhoto -eq $false)
    Add-Case 'SF-27' 'The answer never carries a password or a stored file name' 'no password, no PhotoFileName' 'checked' ($get.Raw -notmatch '(?i)password' -and $get.Raw -notmatch '(?i)photoFileName')
    $getMissing = Invoke-Api 'GET' 'Staff' 'GetStaff' $null $token '?id=2147483000'
    Add-Case 'SF-28' 'Get a staff member that does not exist' '404' "$($getMissing.Status)" ($getMissing.Status -eq 404)
    #endregion

    #region List
    $list = Invoke-Api 'GET' 'Staff' 'GetStaffMembers' $null $token '?pageNumber=1&pageSize=50&search=E2e'
    $names = @($list.Data.items | ForEach-Object { $_.lastName })
    Add-Case 'SF-29' 'The list holds this diocese staff only, with code, names, mobile, login e-mail and status' '200; 3 staff (alpha, auto1, auto2); total 3' "$($list.Status) total $($list.Data.totalCount) $($names -join ',')" ($list.Status -eq 200 -and $list.Data.totalCount -eq 3 -and ($names -contains 'E2eStaffAlpha'))
    $row = @($list.Data.items | Where-Object { $_.id -eq $alphaId })[0]
    Add-Case 'SF-30' 'A list row carries the list columns' 'E2E001, E2eFirst, mobile, login, active' "$($row.code), $($row.firstName), $($row.mobile), $($row.email), $($row.isActive)" ($row.code -eq 'E2E001' -and $row.firstName -eq 'E2eFirst' -and $row.mobile -eq '(555) 123-4567' -and $row.email -eq "alpha$domain" -and $row.isActive -eq $true)
    $detailAgain = Invoke-Api 'GET' 'Staff' 'GetStaff' $null $token "?id=$alphaId"
    Add-Case 'SF-31' 'Get by id after the list was read in the same API process (the cached-reader defect)' '200' "$($detailAgain.Status)" ($detailAgain.Status -eq 200)
    $paged = Invoke-Api 'GET' 'Staff' 'GetStaffMembers' $null $token '?pageNumber=2&pageSize=2&search=E2e&sortBy=lastName&sortDescending=false'
    Add-Case 'SF-32' 'Paging and sorting on the server' 'page 2 of size 2 holds 1 row, total 3' "$(@($paged.Data.items).Count) rows, total $($paged.Data.totalCount)" ($paged.Status -eq 200 -and @($paged.Data.items).Count -eq 1 -and $paged.Data.totalCount -eq 3)
    $byCode = Invoke-Api 'GET' 'Staff' 'GetStaffMembers' $null $token '?pageNumber=1&pageSize=10&search=E2E001'
    Add-Case 'SF-33' 'Search by code' 'one row' "$($byCode.Data.totalCount)" ($byCode.Data.totalCount -eq 1)
    $pastorSql = [int](Invoke-Sql "INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES ($dioceseId, N'pastor$domain', 0x01, N'E2ePastor', N'E2eStaffPastor', 6); SELECT SCOPE_IDENTITY()")
    $listAgain = Invoke-Api 'GET' 'Staff' 'GetStaffMembers' $null $token '?pageNumber=1&pageSize=50&search=E2ePastor'
    Add-Case 'SF-34' 'A pastor account is not listed as staff' 'total 0' "$($listAgain.Data.totalCount)" ($listAgain.Data.totalCount -eq 0)
    #endregion

    #region Update
    $up = New-StaffBody 'E2eFirst' 'E2eStaffAlphaChanged' "alpha$domain" '' @($ownRole, $secondRole) $secondRole
    $up['id'] = $alphaId; $up['contactEmail'] = "alpha-contact$domain"; $up['mobile'] = '(555) 999-8888'; $up['parishId'] = $parishId; $up.Remove('password'); $up.Remove('confirmPassword'); $up['code'] = 'E2E999'
    $update = Invoke-Api 'PUT' 'Staff' 'UpdateStaff' $up $token
    Add-Case 'SF-35' 'Update a staff member without a password' '200 Updated Successfully.' "$($update.Status) $($update.Message)" ($update.Status -eq 200 -and $update.Message -eq 'Updated Successfully.')
    $after = Invoke-Sql "SELECT u.LastName + '|' + CAST(u.PrimaryRoleId AS varchar(8)) + '|' + s.Code + '|' + p.Mobile + '|' + CAST(dbo.fn_PasswordMatches(u.PasswordEncrypted, N'$strong') AS varchar(1)) FROM dbo.UserDetails u INNER JOIN Diocese.Staff s ON s.UserId = u.Id INNER JOIN Diocese.Person p ON p.UserId = u.Id WHERE u.Id = $alphaId"
    Add-Case 'SF-36' 'The update changed the profile and the primary role, kept the code (a code in the body is ignored) and kept the password' "E2eStaffAlphaChanged|$secondRole|E2E001|(555) 999-8888|1" "$after" ($after -eq "E2eStaffAlphaChanged|$secondRole|E2E001|(555) 999-8888|1")
    $rolesAfter = Invoke-Sql "SELECT STRING_AGG(CAST(RoleId AS varchar(8)), ',') WITHIN GROUP (ORDER BY RoleId) FROM dbo.UserRole WHERE UserId = $alphaId"
    Add-Case 'SF-37' 'The roles were replaced' "$ownRole,$secondRole" "$rolesAfter" ($rolesAfter -eq "$ownRole,$secondRole")
    $up['password'] = $changed; $up['confirmPassword'] = $changed
    $changePassword = Invoke-Api 'PUT' 'Staff' 'UpdateStaff' $up $token
    $newMatches = Invoke-Sql "SELECT CAST(dbo.fn_PasswordMatches(PasswordEncrypted, N'$changed') AS varchar(1)) FROM dbo.UserDetails WHERE Id = $alphaId"
    Add-Case 'SF-38' 'Update with a new password changes it' '200 and the new password matches' "$($changePassword.Status) $newMatches" ($changePassword.Status -eq 200 -and $newMatches -eq '1')
    $upDupLogin = $up.Clone(); $upDupLogin['loginEmail'] = "auto1$domain"
    $dupUpdate = Invoke-Api 'PUT' 'Staff' 'UpdateStaff' $upDupLogin $token
    Add-Case 'SF-39' 'Update to a login e-mail of another account' '409 Login Email Already Exists.' "$($dupUpdate.Status) $($dupUpdate.Message)" ($dupUpdate.Status -eq 409 -and $dupUpdate.Message -eq 'Login Email Already Exists.')
    $missingUp = $up.Clone(); $missingUp['id'] = 2147483000
    $missingUpdate = Invoke-Api 'PUT' 'Staff' 'UpdateStaff' $missingUp $token
    Add-Case 'SF-40' 'Update a staff member that does not exist' '404' "$($missingUpdate.Status)" ($missingUpdate.Status -eq 404)
    $notStaff = $up.Clone(); $notStaff['id'] = $pastorSql
    $notStaffUpdate = Invoke-Api 'PUT' 'Staff' 'UpdateStaff' $notStaff $token
    Add-Case 'SF-41' 'Update an account that is not staff (a pastor)' '404' "$($notStaffUpdate.Status)" ($notStaffUpdate.Status -eq 404)
    #endregion

    #region Photo
    $first = Invoke-Upload $token $alphaId $png 'photo.png'
    $served = Invoke-ApiFile 'GetStaffPhoto' $token "?id=$alphaId"
    Add-Case 'SF-42' 'Upload and serve a photo' '200 and image/png with the same bytes' "$($first.Status) $($served.Status) $($served.ContentType)" ($first.Status -eq 200 -and $served.Status -eq 200 -and $served.ContentType -like 'image/png*' -and (($served.Bytes -join ',') -eq ($png -join ',')))
    $hasPhoto = Invoke-Api 'GET' 'Staff' 'GetStaff' $null $token "?id=$alphaId"
    Add-Case 'SF-43' 'The staff member now reports a photo' 'hasPhoto true' "$($hasPhoto.Data.staff.hasPhoto)" ($hasPhoto.Data.staff.hasPhoto -eq $true)
    $storedName = Invoke-Sql "SELECT PhotoFileName FROM Diocese.Person WHERE UserId = $alphaId"
    Add-Case 'SF-44' 'The stored name is chosen by the server (a GUID), not the client file name' 'no photo.png in the name' "$storedName" ($storedName -match '^[0-9a-f]{32}\.png$')
    $replace = Invoke-Upload $token $alphaId $jpeg 'second.jpg'
    $servedJpeg = Invoke-ApiFile 'GetStaffPhoto' $token "?id=$alphaId"
    Add-Case 'SF-45' 'Replace the photo with a JPEG' '200 and image/jpeg' "$($replace.Status) $($servedJpeg.ContentType)" ($replace.Status -eq 200 -and $servedJpeg.ContentType -like 'image/jpeg*')
    $keptAfterUpdate = Invoke-Api 'PUT' 'Staff' 'UpdateStaff' $up $token
    $stillThere = Invoke-ApiFile 'GetStaffPhoto' $token "?id=$alphaId"
    Add-Case 'SF-46' 'An update keeps the photo (the legacy erased it)' '200 then still served' "$($keptAfterUpdate.Status) $($stillThere.Status)" ($keptAfterUpdate.Status -eq 200 -and $stillThere.Status -eq 200)
    $text = Invoke-Upload $token $alphaId ([Text.Encoding]::UTF8.GetBytes('<script>alert(1)</script>')) 'evil.png'
    $noFile = Invoke-Upload $token $alphaId $null ''
    $big = New-Object byte[] (1048577); $png.CopyTo($big, 0)
    $tooBig = Invoke-Upload $token $alphaId $big 'big.png'
    $gif = Invoke-Upload $token $alphaId ([Text.Encoding]::ASCII.GetBytes('GIF89a')) 'a.gif'
    Add-Case 'SF-47' 'Refused uploads: text named .png, no file, larger than 1 MB, a GIF' '400, 400, 400, 400' "$($text.Status), $($noFile.Status), $($tooBig.Status), $($gif.Status)" ($text.Status -eq 400 -and $noFile.Status -eq 400 -and $tooBig.Status -eq 400 -and $gif.Status -eq 400)
    $stillJpeg = Invoke-ApiFile 'GetStaffPhoto' $token "?id=$alphaId"
    Add-Case 'SF-48' 'The refused uploads left the photo as it was' 'still the JPEG' "$($stillJpeg.ContentType)" ($stillJpeg.ContentType -like 'image/jpeg*')
    $removePhoto = Invoke-Api 'DELETE' 'Staff' 'DeleteStaffPhoto' $null $token "?id=$alphaId"
    $gone = Invoke-ApiFile 'GetStaffPhoto' $token "?id=$alphaId"
    Add-Case 'SF-49' 'Remove the photo' '200 then 404' "$($removePhoto.Status) $($gone.Status)" ($removePhoto.Status -eq 200 -and $gone.Status -eq 404)
    $removeAgain = Invoke-Api 'DELETE' 'Staff' 'DeleteStaffPhoto' $null $token "?id=$alphaId"
    Add-Case 'SF-50' 'Remove a photo that is not there' '404' "$($removeAgain.Status)" ($removeAgain.Status -eq 404)
    if ($FileRoot)
    {
        $left = @(Get-ChildItem -Path (Join-Path $FileRoot 'Staff') -File -Recurse -ErrorAction SilentlyContinue)
        Add-Case 'SF-51' 'No photo file is left in the file folder' '0 files' "$($left.Count) file(s)" ($left.Count -eq 0)
    }
    $missingPhoto = Invoke-Upload $token 2147483000 $png 'x.png'
    Add-Case 'SF-52' 'Upload a photo for a staff member that does not exist' '404' "$($missingPhoto.Status)" ($missingPhoto.Status -eq 404)
    $pastorPhoto = Invoke-Upload $token $pastorSql $png 'x.png'
    Add-Case 'SF-53' 'Upload a photo for an account that is not staff' '404' "$($pastorPhoto.Status)" ($pastorPhoto.Status -eq 404)
    #endregion

    #region Own account: the caller is a staff member
    Set-Right $dioceseId 7 1
    $staffSignIn = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = "auto2$domain"; password = $strong } $null
    Add-Case 'SF-54' 'A staff member can sign in to the diocese portal' '200 with a token' "$($staffSignIn.Status)" ($staffSignIn.Status -eq 200 -and $staffSignIn.Data.token)
    $staffToken = $staffSignIn.Data.token
    if ($staffToken)
    {
        $selfDelete = Invoke-Api 'DELETE' 'Staff' 'DeleteStaff' $null $staffToken "?id=$auto2Id"
        Add-Case 'SF-55' 'A staff member cannot delete their own account' '409 You Cannot Lock, Disable Or Delete Your Own Account.' "$($selfDelete.Status) $($selfDelete.Message)" ($selfDelete.Status -eq 409 -and $selfDelete.Message -eq 'You Cannot Lock, Disable Or Delete Your Own Account.')
        $self = New-StaffBody 'E2eAuto' 'E2eStaffTwo' "auto2$domain" '' @(7) 7; $self['id'] = $auto2Id; $self['isActive'] = $false; $self.Remove('password'); $self.Remove('confirmPassword')
        $selfDisable = Invoke-Api 'PUT' 'Staff' 'UpdateStaff' $self $staffToken
        $self['isActive'] = $true; $self['isLocked'] = $true
        $selfLock = Invoke-Api 'PUT' 'Staff' 'UpdateStaff' $self $staffToken
        Add-Case 'SF-56' 'A staff member cannot disable or lock their own account' '409 and 409' "$($selfDisable.Status) and $($selfLock.Status)" ($selfDisable.Status -eq 409 -and $selfLock.Status -eq 409)
        $self['isLocked'] = $false; $self['mobile'] = '(555) 000-1111'
        $selfEdit = Invoke-Api 'PUT' 'Staff' 'UpdateStaff' $self $staffToken
        Add-Case 'SF-57' 'A staff member can edit their own profile' '200' "$($selfEdit.Status)" ($selfEdit.Status -eq 200)
        $stateAfter = Invoke-Sql "SELECT CAST(IsActive AS varchar(1)) + CAST(IsLocked AS varchar(1)) + CAST(IsDeleted AS varchar(1)) FROM dbo.UserDetails WHERE Id = $auto2Id"
        Add-Case 'SF-58' 'The refused calls changed nothing' 'active, unlocked, not deleted (100)' "$stateAfter" ($stateAfter -eq '100')
    }
    #endregion

    #region Delete
    $delete = Invoke-Api 'DELETE' 'Staff' 'DeleteStaff' $null $token "?id=$auto2Id"
    Add-Case 'SF-59' 'Delete another staff member' '200 Deleted Successfully.' "$($delete.Status) $($delete.Message)" ($delete.Status -eq 200 -and $delete.Message -eq 'Deleted Successfully.')
    $soft = Invoke-Sql "SELECT CAST(u.IsDeleted AS varchar(1)) + CAST(u.IsActive AS varchar(1)) + CAST(p.IsDeleted AS varchar(1)) + CAST(s.IsDeleted AS varchar(1)) + '|' + CAST(u.UpdatedBy AS varchar(12)) FROM dbo.UserDetails u INNER JOIN Diocese.Person p ON p.UserId = u.Id INNER JOIN Diocese.Staff s ON s.UserId = u.Id WHERE u.Id = $auto2Id"
    Add-Case 'SF-60' 'The account, the person and the staff row are soft deleted, the account is inactive, the audit user is the signed-in user' "1011|$adminId" "$soft" ($soft -eq "1011|$adminId")
    $again = Invoke-Api 'DELETE' 'Staff' 'DeleteStaff' $null $token "?id=$auto2Id"
    $goneGet = Invoke-Api 'GET' 'Staff' 'GetStaff' $null $token "?id=$auto2Id"
    $listAfter = Invoke-Api 'GET' 'Staff' 'GetStaffMembers' $null $token '?pageNumber=1&pageSize=10&search=E2eStaffTwo'
    Add-Case 'SF-61' 'A deleted staff member: delete again 404, get 404, not listed' '404, 404, total 0' "$($again.Status), $($goneGet.Status), total $($listAfter.Data.totalCount)" ($again.Status -eq 404 -and $goneGet.Status -eq 404 -and $listAfter.Data.totalCount -eq 0)
    $deletedSignIn = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = "auto2$domain"; password = $strong } $null
    Add-Case 'SF-62' 'The deleted account can no longer sign in' 'not 200' "$($deletedSignIn.Status)" ($deletedSignIn.Status -ne 200 -and -not $deletedSignIn.Data.token)
    $reuse = Add-Staff $token (New-StaffBody 'E2eAuto' 'E2eStaffTwoAgain' "auto2$domain" $code2)
    Add-Case 'SF-63' 'The login e-mail and the code of a deleted staff member can be used again' '201' "$($reuse.Status) $($reuse.Message)" ($reuse.Status -eq 201)
    $missingDelete = Invoke-Api 'DELETE' 'Staff' 'DeleteStaff' $null $token '?id=2147483000'
    Add-Case 'SF-64' 'Delete a staff member that does not exist' '404' "$($missingDelete.Status)" ($missingDelete.Status -eq 404)
    $deletePastor = Invoke-Api 'DELETE' 'Staff' 'DeleteStaff' $null $token "?id=$pastorSql"
    Add-Case 'SF-65' 'Delete an account that is not staff (a pastor) through this page' '404 and the account is untouched' "$($deletePastor.Status)" ($deletePastor.Status -eq 404 -and (Invoke-Sql "SELECT CAST(IsDeleted AS varchar(1)) FROM dbo.UserDetails WHERE Id = $pastorSql") -eq '0')
    #endregion

    #region Another diocese is out of reach
    if ($otherDiocese -and "$otherDiocese" -match '^\d+$')
    {
        $foreignId = [int](Invoke-Sql "INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess) VALUES ($([int]$otherDiocese), N'foreign$domain', 0x01, N'E2eForeign', N'E2eStaffForeign', 7, 1); DECLARE @i int = CAST(SCOPE_IDENTITY() AS int); INSERT INTO Diocese.Person (UserId, DioceseId) VALUES (@i, $([int]$otherDiocese)); INSERT INTO Diocese.Staff (UserId, DioceseId, Code) VALUES (@i, $([int]$otherDiocese), N'E2EFOR'); SELECT @i")
        $fGet = Invoke-Api 'GET' 'Staff' 'GetStaff' $null $token "?id=$foreignId"
        $fBody = New-StaffBody 'E2eHijacked' 'E2eStaffForeign' "foreign$domain" '' @(7) 7; $fBody['id'] = $foreignId; $fBody.Remove('password'); $fBody.Remove('confirmPassword')
        $fPut = Invoke-Api 'PUT' 'Staff' 'UpdateStaff' $fBody $token
        $fDelete = Invoke-Api 'DELETE' 'Staff' 'DeleteStaff' $null $token "?id=$foreignId"
        $fPhoto = Invoke-Upload $token $foreignId $png 'x.png'
        $fList = Invoke-Api 'GET' 'Staff' 'GetStaffMembers' $null $token '?pageNumber=1&pageSize=50&search=E2e'
        $fRow = Invoke-Sql "SELECT FirstName + '|' + CAST(IsDeleted AS varchar(1)) FROM dbo.UserDetails WHERE Id = $foreignId"
        Add-Case 'SF-66' 'A staff member of another diocese cannot be read, changed, deleted, given a photo or listed' 'get 404, put 404, delete 404, photo 404, row untouched, not listed' "$($fGet.Status) $($fPut.Status) $($fDelete.Status) $($fPhoto.Status) $fRow listed $(@($fList.Data.items | Where-Object { $_.id -eq $foreignId }).Count)" (
            $fGet.Status -eq 404 -and $fPut.Status -eq 404 -and $fDelete.Status -eq 404 -and $fPhoto.Status -eq 404 -and $fRow -eq 'E2eForeign|0' -and @($fList.Data.items | Where-Object { $_.id -eq $foreignId }).Count -eq 0)
    }
    #endregion

    #region Rights are enforced on the server
    Set-Right $dioceseId $roleId 2
    $roList = Invoke-Api 'GET' 'Staff' 'GetStaffMembers' $null $token '?pageNumber=1&pageSize=10'
    $roOne = Invoke-Api 'GET' 'Staff' 'GetStaff' $null $token "?id=$alphaId"
    $roOptions = Invoke-Api 'GET' 'Staff' 'GetStaffOptions' $null $token
    $roPost = Add-Staff $token (New-StaffBody 'E2eRo' 'E2eStaffQuebec' "quebec$domain" 'E2ERO1')
    $roPut = Invoke-Api 'PUT' 'Staff' 'UpdateStaff' $up $token
    $roDelete = Invoke-Api 'DELETE' 'Staff' 'DeleteStaff' $null $token "?id=$alphaId"
    $roPhoto = Invoke-Upload $token $alphaId $png 'x.png'
    $roRemove = Invoke-Api 'DELETE' 'Staff' 'DeleteStaffPhoto' $null $token "?id=$alphaId"
    $roRow = Invoke-Sql "SELECT LastName + '|' + CAST(IsDeleted AS varchar(1)) FROM dbo.UserDetails WHERE Id = $alphaId"
    Add-Case 'SF-67' 'Read Only: reads work, every change is refused and nothing changes' 'list 200, get 200, options 200, post, put, delete, photo upload and removal 403, row untouched' "$($roList.Status) $($roOne.Status) $($roOptions.Status) $($roPost.Status) $($roPut.Status) $($roDelete.Status) $($roPhoto.Status) $($roRemove.Status) $roRow" (
        $roList.Status -eq 200 -and $roOne.Status -eq 200 -and $roOptions.Status -eq 200 -and $roPost.Status -eq 403 -and $roPut.Status -eq 403 -and $roDelete.Status -eq 403 -and $roPhoto.Status -eq 403 -and $roRemove.Status -eq 403 -and $roRow -eq 'E2eStaffAlphaChanged|0')

    Set-Right $dioceseId $roleId 0
    $denyList = Invoke-Api 'GET' 'Staff' 'GetStaffMembers' $null $token '?pageNumber=1&pageSize=10'
    $denyOne = Invoke-Api 'GET' 'Staff' 'GetStaff' $null $token "?id=$alphaId"
    $denyFile = Invoke-ApiFile 'GetStaffPhoto' $token "?id=$alphaId"
    Add-Case 'SF-68' 'Deny: even reading is refused' 'list 403, get 403, photo 403' "$($denyList.Status) $($denyOne.Status) $($denyFile.Status)" ($denyList.Status -eq 403 -and $denyOne.Status -eq 403 -and $denyFile.Status -eq 403)
    #endregion
}
finally
{
    #region Clean up
    if ($dioceseId)
    {
        if ($null -ne $rightBefore -and "$rightBefore" -ne '') { Set-Right $dioceseId $roleId ([int]$rightBefore) }
        else { Invoke-Sql "DELETE FROM Diocese.ModuleRight WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = $featureId" | Out-Null }
        if ($null -ne $staffRightBefore -and "$staffRightBefore" -ne '') { Set-Right $dioceseId 7 ([int]$staffRightBefore) }
        else { Invoke-Sql "DELETE FROM Diocese.ModuleRight WHERE DioceseId = $dioceseId AND RoleId = 7 AND FeatureId = $featureId" | Out-Null }
        Remove-E2eData
        if ($settingBefore -match '^([01])\|(.*)$')
        {
            $prefixBefore = $Matches[2].Replace("'", "''")
            Invoke-Sql "UPDATE Diocese.DioceseSetting SET IsAutoCode = $($Matches[1]), StaffPrefix = $(if ($prefixBefore) { "N'$prefixBefore'" } else { 'NULL' }) WHERE DioceseId = $dioceseId" | Out-Null
        }
        else { Invoke-Sql "DELETE FROM Diocese.DioceseSetting WHERE DioceseId = $dioceseId AND StaffPrefix = N'E2S'" | Out-Null }
        if ($null -ne $counterBefore -and "$counterBefore" -match '^\d+$') { Invoke-Sql "UPDATE Diocese.CodeCounter SET LastNumber = $counterBefore WHERE DioceseId = $dioceseId AND CodeKind = 4" | Out-Null }
        else { Invoke-Sql "DELETE FROM Diocese.CodeCounter WHERE DioceseId = $dioceseId AND CodeKind = 4" | Out-Null }
    }
    #endregion
}

$results | Select-Object Id, Status, Case, @{ n = 'Actual'; e = { $a = [string]$_.Actual; if ($a.Length -gt 80) { $a.Substring(0, 80) + '...' } else { $a } } } | Format-Table -AutoSize | Out-String -Width 250 | Write-Host
$failed = @($results | Where-Object { $_.Status -ne 'Pass' })
Write-Host "Cases: $($results.Count), passed: $($results.Count - $failed.Count), failed: $($failed.Count)"
foreach ($f in $failed) { Write-Host ("FAIL $($f.Id): expected [$($f.Expected)] actual [$($f.Actual)]") }
if ($failed.Count -gt 0) { exit 1 }
