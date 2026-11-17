# End-to-end checks of Diocese phase 7 (Administration): 5.1 User Rights, 5.5 / 5.6 Data Acquisition (User Role + four read only global lists), 5.7 My Profile (contact, photo) and 0.8 forgot /
# reset password, against a running Diocese API and the database that scripts 001 to 097 were applied to. Usage (start the API first; direct: http://localhost:5083, through the gateway:
# http://localhost:5080/diocese; run it with its own scratch file folder so nothing is written to D:\CatholicConnectData):
#   $env:ASPNETCORE_ENVIRONMENT = 'Development'; $env:ApplicationFilePath__Doc_BasePath = '<scratch folder>'
#   dotnet run --project Source\Backend\src\Services\Diocese\CatholicConnect.Diocese.API --launch-profile http --no-build
#   powershell -File e2e-phase7.ps1 [-BaseUrl http://localhost:5083] [-UseUserSecrets] [-FileRoot '<the same scratch folder>'] [-SqlServer .\SQLEXPRESS] [-Database optionccom_parish_local]
# The database is reached with Windows authentication (-E) unless -UseUserSecrets is given, which reads ConnectionStrings:ConnString from the user-secrets of the Diocese API project (the shared
# development server). No password is written to a file or printed: every password of this script is random, lives in this process (and the environment of the sqlcmd it starts) and dies with it.
# Method (memory note "local-scratch-database"): the script creates TWO temporary fictional dioceses (name starting "E2E Phase7") and their accounts (e-mail ending @e2e.catholicconnect.local), the
# first diocese administrator with 1.GoLiveScript/001_dbo_FirstDioceseAdministrator.sql, runs every case through the real API, and removes everything it made in one guarded transaction (the
# `finally` block); the counts of dioceses, accounts, roles, rights, people and reset tokens are compared with the counts it started from. Reset tokens are never returned by the API (the mail is
# off), so the script plants a token row whose hash it computes itself, exactly as the mail link would carry the plain value.
param(
    [string]$BaseUrl = 'http://localhost:5083',
    [string]$SqlServer = '.\SQLEXPRESS',
    [string]$Database = 'optionccom_parish_local',
    [switch]$UseUserSecrets,
    [string]$FileRoot = ''
)

$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$domain = '@e2e.catholicconnect.local'
$dioceseA = 'E2E Phase7 Diocese A'
$dioceseB = 'E2E Phase7 Diocese B'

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

function With([hashtable]$base, [hashtable]$changes) { $copy = @{} + $base; foreach ($key in $changes.Keys) { $copy[$key] = $changes[$key] }; return $copy }
function Get-One([string]$query) { $first = Invoke-Sql $query | Select-Object -First 1; return "$first".Trim() }
#endregion

#region Helpers
$results = New-Object System.Collections.Generic.List[object]
function Add-Case([string]$id, [string]$case, [string]$expected, [string]$actual, [bool]$pass)
{
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Expected = $expected; Actual = $actual; Status = $(if ($pass) { 'Pass' } else { 'Fail' }) })
}

function New-Secret { return ('Aa1!' + [guid]::NewGuid().ToString('N').Substring(0, 16)) }

function ConvertTo-Answer([int]$status, [string]$raw)
{
    $parsed = $null
    if ($raw) { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = $status; Raw = $raw; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }); Errors = $(if ($parsed) { @($parsed.errors) } else { @() }) }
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

function Invoke-Form([string]$method, [string]$controller, [string]$action, [string]$token, [hashtable]$fields, [byte[]]$bytes, [string]$fileName)
{
    $boundary = [guid]::NewGuid().ToString('N')
    $stream = New-Object System.IO.MemoryStream
    $encoding = [Text.Encoding]::UTF8
    foreach ($name in $fields.Keys)
    {
        $head = "--$boundary`r`nContent-Disposition: form-data; name=`"$name`"`r`n`r`n$($fields[$name])`r`n"
        $stream.Write($encoding.GetBytes($head), 0, $encoding.GetByteCount($head))
    }
    if ($null -ne $bytes)
    {
        $part = "--$boundary`r`nContent-Disposition: form-data; name=`"image`"; filename=`"$fileName`"`r`nContent-Type: application/octet-stream`r`n`r`n"
        $stream.Write($encoding.GetBytes($part), 0, $encoding.GetByteCount($part))
        $stream.Write($bytes, 0, $bytes.Length)
        $stream.Write($encoding.GetBytes("`r`n"), 0, 2)
    }
    $tail = "--$boundary--`r`n"
    $stream.Write($encoding.GetBytes($tail), 0, $encoding.GetByteCount($tail))
    try
    {
        $response = Invoke-WebRequest -Uri "$BaseUrl/api/v1/$controller/$action" -Method $method -Headers @{ Authorization = "Bearer $token" } -ContentType "multipart/form-data; boundary=$boundary" -Body $stream.ToArray() -UseBasicParsing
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

function Invoke-Download([string]$controller, [string]$action, [string]$token, [string]$query = '')
{
    try
    {
        $headers = @{}
        if ($token) { $headers['Authorization'] = "Bearer $token" }
        $response = Invoke-WebRequest -Uri "$BaseUrl/api/v1/$controller/$action$query" -Method GET -Headers $headers -UseBasicParsing
        $buffer = New-Object System.IO.MemoryStream; $response.RawContentStream.CopyTo($buffer)
        return [pscustomobject]@{ Status = [int]$response.StatusCode; Bytes = $buffer.ToArray(); Type = [string]$response.Headers['Content-Type'] }
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        return [pscustomobject]@{ Status = [int]$failure.StatusCode; Bytes = @(); Type = '' }
    }
}

function Get-Token([string]$email, [string]$password)
{
    $answer = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $email; password = $password } $null
    if ($answer.Status -ne 200) { return $null }
    return [string]$answer.Data.token
}

function New-Account([int]$dioceseId, [string]$name, [int]$role, [string]$secret, [int]$portal = 1, [int]$active = 1, [int]$locked = 0)
{
    $env:E2E_SECRET = $secret
    $id = Get-One "DECLARE @p varbinary(512); EXEC dbo.usp_Password_Encrypt @Password = N'`$(E2E_SECRET)', @PasswordEncrypted = @p OUTPUT; INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess) VALUES ($dioceseId, N'$name$domain', @p, N'E2e$name', N'Phase7', $role, $active, $locked, $portal); SELECT SCOPE_IDENTITY();"
    Remove-Item Env:E2E_SECRET
    return [int]$id
}

function Set-Right([int]$dioceseId, [int]$role, [int]$feature, [int]$value)
{
    Invoke-Sql "IF EXISTS (SELECT 1 FROM Diocese.ModuleRight WHERE DioceseId = $dioceseId AND RoleId = $role AND FeatureId = $feature) UPDATE Diocese.ModuleRight SET AccessRight = $value WHERE DioceseId = $dioceseId AND RoleId = $role AND FeatureId = $feature ELSE INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight) VALUES ($dioceseId, $role, $feature, $value)" | Out-Null
}

function Get-Right([int]$dioceseId, [int]$role, [int]$feature)
{
    $value = Get-One "SELECT CAST(AccessRight AS varchar(3)) FROM Diocese.ModuleRight WHERE DioceseId = $dioceseId AND RoleId = $role AND FeatureId = $feature"
    if ($value -eq '') { return 'none' }
    return $value
}

function Get-Hash([string]$token)
{
    $sha = [Security.Cryptography.SHA256]::Create()
    return ([BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($token))) -replace '-', '').ToLower()
}

function New-ResetToken([int]$userId, [int]$expiresInMinutes = 30)
{
    $token = (([guid]::NewGuid().ToString('N')) + ([guid]::NewGuid().ToString('N')))
    Invoke-Sql "INSERT INTO Diocese.PasswordReset (UserId, TokenHash, ExpiresAt) VALUES ($userId, '$(Get-Hash $token)', DATEADD(MINUTE, $expiresInMinutes, SYSUTCDATETIME()))" | Out-Null
    return $token
}

function Get-Counts
{
    return Get-One "SELECT CONCAT((SELECT COUNT(*) FROM dbo.Diocese), '/', (SELECT COUNT(*) FROM dbo.UserDetails), '/', (SELECT COUNT(*) FROM dbo.Role), '/', (SELECT COUNT(*) FROM Diocese.ModuleRight), '/', (SELECT COUNT(*) FROM Diocese.Person), '/', (SELECT COUNT(*) FROM Diocese.PasswordReset), '/', (SELECT COUNT(*) FROM dbo.UserRole))"
}

function Remove-E2eData
{
    Invoke-Sql @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @d TABLE (Id int PRIMARY KEY);
INSERT INTO @d SELECT Id FROM dbo.Diocese WHERE Name LIKE N'E2E Phase7%';
DECLARE @u TABLE (Id int PRIMARY KEY);
INSERT INTO @u SELECT Id FROM dbo.UserDetails WHERE Email LIKE N'%$domain';
IF EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id IN (SELECT Id FROM @u) AND ISNULL(DioceseId, 0) NOT IN (SELECT Id FROM @d))
    THROW 50001, 'Guard: an e2e account belongs to a diocese that is not an e2e diocese; nothing was removed.', 1;
IF EXISTS (SELECT 1 FROM dbo.UserDetails WHERE ISNULL(DioceseId, 0) IN (SELECT Id FROM @d) AND Id NOT IN (SELECT Id FROM @u))
    THROW 50002, 'Guard: an e2e diocese has an account that is not an e2e account; nothing was removed.', 1;
UPDATE dbo.UserDetails SET CreatedBy = NULL, UpdatedBy = NULL WHERE Id IN (SELECT Id FROM @u);
UPDATE dbo.Diocese SET CreatedBy = NULL, UpdatedBy = NULL, BishopId = NULL, BishopSecretaryId = NULL, VicarGeneralId = NULL, AdministratorId = NULL WHERE Id IN (SELECT Id FROM @d);
UPDATE dbo.Role SET CreatedBy = NULL, UpdatedBy = NULL WHERE DioceseId IN (SELECT Id FROM @d);
DELETE FROM Diocese.PasswordReset WHERE UserId IN (SELECT Id FROM @u);
DELETE FROM Diocese.Person WHERE UserId IN (SELECT Id FROM @u) OR DioceseId IN (SELECT Id FROM @d);
DELETE FROM dbo.UserRole WHERE UserId IN (SELECT Id FROM @u);
DELETE FROM Diocese.ModuleRight WHERE DioceseId IN (SELECT Id FROM @d);
DELETE FROM dbo.UserDetails WHERE Id IN (SELECT Id FROM @u);
DELETE FROM dbo.Role WHERE DioceseId IN (SELECT Id FROM @d);
DELETE FROM dbo.Diocese WHERE Id IN (SELECT Id FROM @d);
COMMIT TRANSACTION;
"@ | Out-Null
}

$png = [byte[]](0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3, 4, 5, 6, 7, 8)
$png2 = [byte[]](0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 9, 9, 9, 9, 9, 9, 9, 9, 9)
$jpeg = [byte[]](0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 4)
$text = [Text.Encoding]::ASCII.GetBytes('this is not an image at all')
$big = New-Object byte[] (1048576 + 10); [Array]::Copy($png, $big, $png.Length)

function Equal-Bytes($a, $b) { return (($a.Length -eq $b.Length) -and (-not (Compare-Object $a $b -SyncWindow 0))) }
function Count-Files([string]$sub) { if (-not $FileRoot) { return -1 }; $p = Join-Path $FileRoot $sub; if (-not (Test-Path $p)) { return 0 }; return @(Get-ChildItem -Path $p -File).Count }
#endregion

$baseline = $null
$dA = 0; $dB = 0
try
{
    $baseline = Get-Counts
    Remove-E2eData

    #region Fictional dioceses and accounts
    $secretAdmin = New-Secret; $secretAdminB = New-Secret
    $env:AdminPassword = $secretAdmin
    # The go-live script reads its sqlcmd variables from the environment (no -v: a value with a space does not survive the command line).
    $env:DioceseName = $dioceseA; $env:AdminEmail = "admin$domain"; $env:AdminFirstName = 'E2eAdmin'; $env:AdminLastName = 'Phase7'
    & sqlcmd @sqlArguments -i (Join-Path $repo 'Source\Database\1.GoLiveScript\001_dbo_FirstDioceseAdministrator.sql') | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'The go-live script failed for diocese A.' }
    $env:AdminPassword = $secretAdminB; $env:DioceseName = $dioceseB; $env:AdminEmail = "adminb$domain"; $env:AdminFirstName = 'E2eAdminB'
    & sqlcmd @sqlArguments -i (Join-Path $repo 'Source\Database\1.GoLiveScript\001_dbo_FirstDioceseAdministrator.sql') | Out-Null
    $goLiveExit = $LASTEXITCODE
    Remove-Item Env:AdminPassword, Env:DioceseName, Env:AdminEmail, Env:AdminFirstName, Env:AdminLastName
    if ($goLiveExit -ne 0) { throw 'The go-live script failed for diocese B.' }
    $dA = [int](Get-One "SELECT Id FROM dbo.Diocese WHERE Name = N'$dioceseA'")
    $dB = [int](Get-One "SELECT Id FROM dbo.Diocese WHERE Name = N'$dioceseB'")
    $adminId = [int](Get-One "SELECT Id FROM dbo.UserDetails WHERE Email = N'admin$domain'")
    $adminBId = [int](Get-One "SELECT Id FROM dbo.UserDetails WHERE Email = N'adminb$domain'")
    # Roles used: 4 Bishop (Read Only on User Rights and Data Acquisition), 5 Vicar General (no right), 6 Pastor (Read/Write on User Rights: the lock-out cases), 7 Staff (a role the tests hold or free).
    Set-Right $dA 4 3 2; Set-Right $dA 4 36 2
    Set-Right $dA 6 3 1; Set-Right $dA 6 36 1
    $secretReader = New-Secret; $secretDenied = New-Secret; $secretManager = New-Secret; $secretStaff = New-Secret; $secretPastor = New-Secret
    $readerId = New-Account $dA 'reader' 4 $secretReader
    $deniedId = New-Account $dA 'denied' 5 $secretDenied
    $managerId = New-Account $dA 'manager' 6 $secretManager
    $staffId = New-Account $dA 'staff' 7 $secretStaff
    $lockedId = New-Account $dA 'locked' 7 (New-Secret) 1 1 1
    $inactiveId = New-Account $dA 'inactive' 7 (New-Secret) 1 0 0
    $noPortalId = New-Account $dA 'noportal' 7 (New-Secret) 0 1 0
    $pastorId = New-Account $dA 'pastor' 6 $secretPastor
    Invoke-Sql "INSERT INTO Diocese.Person (UserId, DioceseId, MiddleName, BirthDate, ContactEmail, Consecrators, Notes, Mobile) VALUES ($pastorId, $dA, N'Keep', '1970-05-06', N'pastor-contact$domain', N'Keep Consecrators', N'Keep Notes', N'(111) 111-1111')" | Out-Null
    $features = [int](Get-One 'SELECT COUNT(*) FROM Diocese.ModuleFeature WHERE IsActive = 1')
    $grantable = [int](Get-One 'SELECT COUNT(*) FROM Diocese.ModuleFeature WHERE IsActive = 1 AND RoutePath IS NOT NULL')

    $admin = Get-Token "admin$domain" $secretAdmin
    $adminB = Get-Token "adminb$domain" $secretAdminB
    $reader = Get-Token "reader$domain" $secretReader
    $denied = Get-Token "denied$domain" $secretDenied
    $manager = Get-Token "manager$domain" $secretManager
    $pastor = Get-Token "pastor$domain" $secretPastor
    $staff = Get-Token "staff$domain" $secretStaff
    Add-Case 'SET-1' 'Fictional dioceses and accounts exist and the six accounts sign in' 'tokens for admin A, admin B, reader, denied, manager, pastor, staff' "tokens: $([int][bool]$admin + [int][bool]$adminB + [int][bool]$reader + [int][bool]$denied + [int][bool]$manager + [int][bool]$pastor + [int][bool]$staff) of 7" ($admin -and $adminB -and $reader -and $denied -and $manager -and $pastor -and $staff)
    if (-not ($admin -and $adminB -and $reader -and $denied -and $manager -and $pastor -and $staff)) { throw 'Cannot continue without the tokens.' }
    #endregion

    #region 5.1 User Rights
    $a1 = Invoke-Api 'GET' 'UserRight' 'GetRightRoles' $null $null
    $a2 = Invoke-Api 'GET' 'UserRight' 'GetRights' $null $null '?roleId=4'
    $a3 = Invoke-Api 'PUT' 'UserRight' 'SaveRights' @{ roleId = 7; rights = @(@{ featureId = 9; accessRight = 2 }) } $null
    Add-Case 'UR-01' 'User Rights: every endpoint refuses a request without a token' '401, 401, 401' "$($a1.Status), $($a2.Status), $($a3.Status)" ($a1.Status -eq 401 -and $a2.Status -eq 401 -and $a3.Status -eq 401)
    $d1 = Invoke-Api 'GET' 'UserRight' 'GetRightRoles' $null $denied
    $d2 = Invoke-Api 'GET' 'UserRight' 'GetRights' $null $denied '?roleId=4'
    $d3 = Invoke-Api 'PUT' 'UserRight' 'SaveRights' @{ roleId = 7; rights = @(@{ featureId = 9; accessRight = 2 }) } $denied
    Add-Case 'UR-02' 'User Rights: a role without the right (Deny, no row) gets 403 on read and write' '403, 403, 403' "$($d1.Status), $($d2.Status), $($d3.Status)" ($d1.Status -eq 403 -and $d2.Status -eq 403 -and $d3.Status -eq 403)
    $r1 = Invoke-Api 'GET' 'UserRight' 'GetRightRoles' $null $reader
    $r2 = Invoke-Api 'GET' 'UserRight' 'GetRights' $null $reader '?roleId=4'
    $r3 = Invoke-Api 'PUT' 'UserRight' 'SaveRights' @{ roleId = 7; rights = @(@{ featureId = 9; accessRight = 2 }) } $reader
    Add-Case 'UR-03' 'User Rights: Read Only can read the roles and the tree but not save' '200, 200, 403' "$($r1.Status), $($r2.Status), $($r3.Status)" ($r1.Status -eq 200 -and $r2.Status -eq 200 -and $r3.Status -eq 403 -and (Get-Right $dA 7 9) -eq 'none')

    $roles = Invoke-Api 'GET' 'UserRight' 'GetRightRoles' $null $admin
    $roleNames = @($roles.Data | ForEach-Object { $_.name })
    $globalCount = [int](Get-One 'SELECT COUNT(*) FROM dbo.Role WHERE RoleType IN (0, 1) AND IsDeleted = 0 AND DioceseId IS NULL AND ParishId IS NULL')
    Add-Case 'UR-04' 'Roles offered: the global roles of type 0 and 1 (Pastor and Member too), by name; no ministry position' "$globalCount roles including Pastor, Member, Admin, Bishop; not Treasurer" "$(@($roles.Data).Count): $($roleNames -join ', ')" ($roles.Status -eq 200 -and @($roles.Data).Count -eq $globalCount -and ($roleNames -contains 'Pastor') -and ($roleNames -contains 'Member') -and ($roleNames -contains 'Admin') -and -not ($roleNames -contains 'Treasurer') -and (($roleNames -join ',') -eq (($roleNames | Sort-Object) -join ',')))

    $tree = Invoke-Api 'GET' 'UserRight' 'GetRights' $null $admin '?roleId=4'
    $f3 = @($tree.Data.features | Where-Object { $_.featureId -eq 3 })[0]
    $f2 = @($tree.Data.features | Where-Object { $_.featureId -eq 2 })[0]
    Add-Case 'UR-05' 'Tree of role 4: the whole active menu in order; feature 3 is a page with Read Only, the header 2 cannot take a right' "$features features, $grantable grantable; feature 3 = 2; header canGrant false" "$(@($tree.Data.features).Count) features, $(@($tree.Data.features | Where-Object { $_.canGrant }).Count) grantable; f3 = $($f3.accessRight); header $($f2.canGrant); role $($tree.Data.roleName)" ($tree.Status -eq 200 -and @($tree.Data.features).Count -eq $features -and @($tree.Data.features | Where-Object { $_.canGrant }).Count -eq $grantable -and $f3.accessRight -eq 2 -and $f3.canGrant -eq $true -and $f2.canGrant -eq $false -and $tree.Data.roleName -eq 'Bishop')

    $s1 = Invoke-Api 'PUT' 'UserRight' 'SaveRights' @{ roleId = 7; rights = @(@{ featureId = 9; accessRight = 2 }, @{ featureId = 10; accessRight = 1 }, @{ featureId = 11; accessRight = 0 }) } $admin
    $row = Get-One "SELECT CONCAT(AccessRight, '|', CreatedBy, '|', ISNULL(CAST(UpdatedBy AS varchar(12)), 'null')) FROM Diocese.ModuleRight WHERE DioceseId = $dA AND RoleId = 7 AND FeatureId = 9"
    Add-Case 'UR-06' 'Save: two grants inserted, a Deny with no row writes nothing; the audit columns are the signed-in user' "200 Updated Successfully. changed 2; feature 11 has no row; feature 9 = 2|$adminId|null" "$($s1.Status) $($s1.Message) $($s1.Data); f11 $(Get-Right $dA 7 11); f9 $row" ($s1.Status -eq 200 -and $s1.Message -eq 'Updated Successfully.' -and $s1.Data -eq 2 -and (Get-Right $dA 7 11) -eq 'none' -and $row -eq "2|$adminId|null")
    $s2 = Invoke-Api 'PUT' 'UserRight' 'SaveRights' @{ roleId = 7; rights = @(@{ featureId = 9; accessRight = 2 }, @{ featureId = 10; accessRight = 1 }) } $admin
    Add-Case 'UR-07' 'Save the same rights again: nothing changes' '200 changed 0' "$($s2.Status) $($s2.Data)" ($s2.Status -eq 200 -and $s2.Data -eq 0)
    $s3 = Invoke-Api 'PUT' 'UserRight' 'SaveRights' @{ roleId = 7; rights = @(@{ featureId = 9; accessRight = 0 }, @{ featureId = 10; accessRight = 2 }) } $admin
    $row = Get-One "SELECT CONCAT(AccessRight, '|', UpdatedBy) FROM Diocese.ModuleRight WHERE DioceseId = $dA AND RoleId = 7 AND FeatureId = 9"
    $tree7 = Invoke-Api 'GET' 'UserRight' 'GetRights' $null $admin '?roleId=7'
    $f9 = @($tree7.Data.features | Where-Object { $_.featureId -eq 9 })[0]; $f10 = @($tree7.Data.features | Where-Object { $_.featureId -eq 10 })[0]
    Add-Case 'UR-08' 'Save: a Deny on an existing row updates it to 0 (UpdatedBy set), another value changes; the tree shows both' "200 changed 2; f9 row 0|$adminId; tree f9 0, f10 2" "$($s3.Status) $($s3.Data); $row; tree $($f9.accessRight), $($f10.accessRight)" ($s3.Status -eq 200 -and $s3.Data -eq 2 -and $row -eq "0|$adminId" -and $f9.accessRight -eq 0 -and $f10.accessRight -eq 2)

    $bad1 = Invoke-Api 'PUT' 'UserRight' 'SaveRights' @{ roleId = 7; rights = @(@{ featureId = 5; accessRight = 1 }, @{ featureId = 2; accessRight = 1 }) } $admin
    $bad2 = Invoke-Api 'PUT' 'UserRight' 'SaveRights' @{ roleId = 7; rights = @(@{ featureId = 5; accessRight = 1 }, @{ featureId = 99999; accessRight = 1 }) } $admin
    Add-Case 'UR-09' 'Save: a header or an unknown feature refuses the whole save (all or nothing)' '422 One Or More Features Are Not Valid For The Diocese Menu.; nothing saved' "$($bad1.Status) $($bad1.Message); $($bad2.Status); f5 $(Get-Right $dA 7 5)" ($bad1.Status -eq 422 -and $bad1.Message -eq 'One Or More Features Are Not Valid For The Diocese Menu.' -and $bad2.Status -eq 422 -and (Get-Right $dA 7 5) -eq 'none')
    $v1 = Invoke-Api 'PUT' 'UserRight' 'SaveRights' @{ roleId = 7; rights = @(@{ featureId = 5; accessRight = 3 }) } $admin
    $v2 = Invoke-Api 'PUT' 'UserRight' 'SaveRights' @{ roleId = 7; rights = @() } $admin
    $v3 = Invoke-Api 'PUT' 'UserRight' 'SaveRights' @{ roleId = 7; rights = @(@{ featureId = 5; accessRight = 1 }, @{ featureId = 5; accessRight = 2 }) } $admin
    $v4 = Invoke-Api 'PUT' 'UserRight' 'SaveRights' @{ roleId = 0; rights = @(@{ featureId = 5; accessRight = 1 }) } $admin
    $v5 = Invoke-Api 'PUT' 'UserRight' 'SaveRights' @{ roleId = 7; rights = @(@{ featureId = 0; accessRight = 1 }) } $admin
    Add-Case 'UR-10' 'Save validation: access 3, no rights, a feature twice, no role, no feature' '400 each with the field message' "$($v1.Status) $($v1.Errors[0].message); $($v2.Status); $($v3.Status); $($v4.Status); $($v5.Status)" ($v1.Status -eq 400 -and $v1.Errors[0].message -eq 'Access Right Must Be Deny, Read/Write Or Read Only.' -and $v2.Status -eq 400 -and $v3.Status -eq 400 -and $v4.Status -eq 400 -and $v5.Status -eq 400)

    $g1 = Invoke-Api 'GET' 'UserRight' 'GetRights' $null $admin '?roleId=99999'
    $g2 = Invoke-Api 'GET' 'UserRight' 'GetRights' $null $admin '?roleId=15'
    $g3 = Invoke-Api 'GET' 'UserRight' 'GetRights' $null $admin '?roleId=0'
    $g4 = Invoke-Api 'PUT' 'UserRight' 'SaveRights' @{ roleId = 15; rights = @(@{ featureId = 5; accessRight = 1 }) } $admin
    Add-Case 'UR-11' 'A role that is not one of the diocese: unknown, a ministry position, 0' '422 The Selected Role Is Not Available In This Diocese.; 422; 400; 422' "$($g1.Status) $($g1.Message); $($g2.Status); $($g3.Status); $($g4.Status)" ($g1.Status -eq 422 -and $g1.Message -eq 'The Selected Role Is Not Available In This Diocese.' -and $g2.Status -eq 422 -and $g3.Status -eq 400 -and $g4.Status -eq 422)

    $lo1 = Invoke-Api 'PUT' 'UserRight' 'SaveRights' @{ roleId = 1; rights = @(@{ featureId = 3; accessRight = 2 }) } $admin
    Add-Case 'UR-12' 'Lock-out: the administrator cannot lower User Rights of the role the administrator holds' "409 You Cannot Remove Your Own Access To User Rights.; unchanged 1" "$($lo1.Status) $($lo1.Message); right $(Get-Right $dA 1 3)" ($lo1.Status -eq 409 -and $lo1.Message -eq 'You Cannot Remove Your Own Access To User Rights.' -and (Get-Right $dA 1 3) -eq '1')
    $lo2 = Invoke-Api 'PUT' 'UserRight' 'SaveRights' @{ roleId = 1; rights = @(@{ featureId = 3; accessRight = 0 }) } $manager
    Add-Case 'UR-13' 'Lock-out: another user (role Pastor with Read/Write) cannot lower the Admin role below Read/Write on User Rights' '409 The Admin Role Must Keep Read/Write Access To User Rights.; unchanged 1' "$($lo2.Status) $($lo2.Message); right $(Get-Right $dA 1 3)" ($lo2.Status -eq 409 -and $lo2.Message -eq 'The Admin Role Must Keep Read/Write Access To User Rights.' -and (Get-Right $dA 1 3) -eq '1')
    $lo3 = Invoke-Api 'PUT' 'UserRight' 'SaveRights' @{ roleId = 6; rights = @(@{ featureId = 3; accessRight = 2 }, @{ featureId = 5; accessRight = 1 }) } $manager
    Add-Case 'UR-14' 'Lock-out: the manager cannot lower their own role (Pastor); the other rights of that save are not applied either' '409 own access; f5 none' "$($lo3.Status) $($lo3.Message); f5 $(Get-Right $dA 6 5)" ($lo3.Status -eq 409 -and (Get-Right $dA 6 5) -eq 'none')
    $lo4 = Invoke-Api 'PUT' 'UserRight' 'SaveRights' @{ roleId = 6; rights = @(@{ featureId = 3; accessRight = 1 }, @{ featureId = 5; accessRight = 2 }) } $manager
    Add-Case 'UR-15' 'Keeping User Rights at Read/Write for the own role is allowed' '200' "$($lo4.Status)" ($lo4.Status -eq 200)
    $lo5 = Invoke-Api 'PUT' 'UserRight' 'SaveRights' @{ roleId = 1; rights = @(@{ featureId = 3; accessRight = 1 }, @{ featureId = 5; accessRight = 1 }) } $manager
    Add-Case 'UR-16' 'The Admin role may be saved when its User Rights stays Read/Write' '200' "$($lo5.Status)" ($lo5.Status -eq 200)

    $newRoleB = Invoke-Api 'POST' 'SupportData' 'SaveSupportData' @{ supportDataId = 1; name = 'E2E Role Of B' } $adminB
    $roleOfB = [int]$newRoleB.Data
    $x1 = Invoke-Api 'GET' 'UserRight' 'GetRights' $null $admin "?roleId=$roleOfB"
    $x2 = Invoke-Api 'PUT' 'UserRight' 'SaveRights' @{ roleId = $roleOfB; rights = @(@{ featureId = 5; accessRight = 1 }) } $admin
    $x3 = Invoke-Api 'GET' 'UserRight' 'GetRightRoles' $null $admin
    Add-Case 'UR-17' "Another diocese's role: not offered, not readable, not writable by diocese A" '422; 422; list without it; no row' "$($x1.Status); $($x2.Status); in list $(@($x3.Data | Where-Object { $_.id -eq $roleOfB }).Count); rows $(Get-Right $dA $roleOfB 5)" ($x1.Status -eq 422 -and $x2.Status -eq 422 -and @($x3.Data | Where-Object { $_.id -eq $roleOfB }).Count -eq 0 -and (Get-Right $dA $roleOfB 5) -eq 'none')
    $xb = Invoke-Api 'GET' 'UserRight' 'GetRights' $null $adminB '?roleId=4'
    $xbf = @($xb.Data.features | Where-Object { $_.featureId -eq 3 })[0]
    Add-Case 'UR-18' "Another diocese's rights are its own: diocese B sees its own rights for role 4 (feature 3 = Deny, A's Read Only is not shared)" '200; f3 accessRight 0' "$($xb.Status); f3 $($xbf.accessRight)" ($xb.Status -eq 200 -and $xbf.accessRight -eq 0)
    $leak = ($tree.Raw -match 'createdBy|updatedBy|dioceseId')
    Add-Case 'UR-19' 'No audit column and no diocese in the answer of the tree' 'none' "$leak" (-not $leak)
    #endregion

    #region 5.5 / 5.6 Data Acquisition
    $a1 = Invoke-Api 'GET' 'SupportData' 'GetSupportData' $null $null '?supportDataId=1'
    $a2 = Invoke-Api 'POST' 'SupportData' 'SaveSupportData' @{ supportDataId = 1; name = 'E2E X' } $null
    Add-Case 'SD-01' 'Data Acquisition: anonymous calls are refused' '401, 401' "$($a1.Status), $($a2.Status)" ($a1.Status -eq 401 -and $a2.Status -eq 401)
    $d1 = Invoke-Api 'GET' 'SupportData' 'GetSupportData' $null $denied '?supportDataId=1'
    $d2 = Invoke-Api 'POST' 'SupportData' 'SaveSupportData' @{ supportDataId = 1; name = 'E2E Denied' } $denied
    Add-Case 'SD-02' 'Data Acquisition: a role without the right gets 403 on read and write' '403, 403' "$($d1.Status), $($d2.Status)" ($d1.Status -eq 403 -and $d2.Status -eq 403)
    $r1 = Invoke-Api 'GET' 'SupportData' 'GetSupportData' $null $reader '?supportDataId=1'
    $r2 = Invoke-Api 'POST' 'SupportData' 'SaveSupportData' @{ supportDataId = 1; name = 'E2E ReadOnly' } $reader
    $r3 = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' $null $reader '?supportDataId=1&id=1'
    Add-Case 'SD-03' 'Data Acquisition: Read Only reads the list but cannot add or delete' '200, 403, 403' "$($r1.Status), $($r2.Status), $($r3.Status)" ($r1.Status -eq 200 -and $r2.Status -eq 403 -and $r3.Status -eq 403)

    $l1 = Invoke-Api 'GET' 'SupportData' 'GetSupportData' $null $admin '?supportDataId=1&pageNumber=1&pageSize=50'
    $adminRow = @($l1.Data.items | Where-Object { $_.name -eq 'Admin' })[0]
    Add-Case 'SD-04' 'User Role list: the global roles are listed read only (isSystem), none of another diocese' "total $globalCount; Admin isSystem true; no E2E Role Of B" "$($l1.Status) total $($l1.Data.totalCount); Admin isSystem $($adminRow.isSystem)" ($l1.Status -eq 200 -and $l1.Data.totalCount -eq $globalCount -and $adminRow.isSystem -eq $true -and @($l1.Data.items | Where-Object { $_.name -like 'E2E*' }).Count -eq 0)

    $c1 = Invoke-Api 'POST' 'SupportData' 'SaveSupportData' @{ supportDataId = 1; name = 'E2E Chancellor' } $admin
    $roleId1 = [int]$c1.Data
    $row = Get-One "SELECT CONCAT(RoleType, '|', DioceseId, '|', IsSystem, '|', CreatedBy) FROM dbo.Role WHERE Id = $roleId1"
    $rights1 = [int](Get-One "SELECT COUNT(*) FROM Diocese.ModuleRight WHERE RoleId = $roleId1")
    Add-Case 'SD-05' 'Add a role: 201, RoleType 1, the diocese of the token, not a system role, no rights, creator = the signed-in user' "201 Saved Successfully. and an id; 1|$dA|0|$adminId; 0 rights" "$($c1.Status) $($c1.Message) id $roleId1; $row; $rights1 rights" ($c1.Status -eq 201 -and $c1.Message -eq 'Saved Successfully.' -and $roleId1 -gt 0 -and $row -eq "1|$dA|0|$adminId" -and $rights1 -eq 0)
    $c2 = Invoke-Api 'POST' 'SupportData' 'SaveSupportData' @{ supportDataId = 1; name = 'e2e chancellor' } $admin
    $c3 = Invoke-Api 'POST' 'SupportData' 'SaveSupportData' @{ supportDataId = 1; name = 'Bishop' } $admin
    $c4 = Invoke-Api 'POST' 'SupportData' 'SaveSupportData' @{ supportDataId = 1; name = '  E2E Chancellor  ' } $admin
    Add-Case 'SD-06' 'Duplicate role name: same name in another case, a global name, the same name with spaces' '409 A Role With This Name Already Exists. x3' "$($c2.Status) $($c2.Message); $($c3.Status); $($c4.Status)" ($c2.Status -eq 409 -and $c2.Message -eq 'A Role With This Name Already Exists.' -and $c3.Status -eq 409 -and $c4.Status -eq 409)
    $c5 = Invoke-Api 'POST' 'SupportData' 'SaveSupportData' @{ supportDataId = 1; name = 'E2E Chancellor' } $adminB
    Add-Case 'SD-07' 'The same role name in another diocese is allowed (unique per diocese)' '201' "$($c5.Status)" ($c5.Status -eq 201)
    $v1 = Invoke-Api 'POST' 'SupportData' 'SaveSupportData' @{ supportDataId = 1; name = '' } $admin
    $v2 = Invoke-Api 'POST' 'SupportData' 'SaveSupportData' @{ supportDataId = 1; name = ('x' * 51) } $admin
    $v3 = Invoke-Api 'POST' 'SupportData' 'SaveSupportData' @{ supportDataId = 6; name = 'E2E Bad Node' } $admin
    $v4 = Invoke-Api 'POST' 'SupportData' 'SaveSupportData' @{ supportDataId = 1; name = ('E2E ' + ('y' * 46)) } $admin
    $longId = [int]$v4.Data
    Add-Case 'SD-08' 'Add validation: empty name, 51 characters, list 6; exactly 50 characters is accepted' '400 Name Is Required.; 400 Name Is Too Long.; 400; 201' "$($v1.Status) $($v1.Errors[0].message); $($v2.Status) $($v2.Errors[0].message); $($v3.Status); $($v4.Status)" ($v1.Status -eq 400 -and $v1.Errors[0].message -eq 'Name Is Required.' -and $v2.Status -eq 400 -and $v2.Errors[0].message -eq 'Name Is Too Long.' -and $v3.Status -eq 400 -and $v4.Status -eq 201)
    $byId = Invoke-Api 'GET' 'SupportData' 'GetSupportDataById' $null $admin "?supportDataId=1&id=$roleId1"
    $byGlobal = Invoke-Api 'GET' 'SupportData' 'GetSupportDataById' $null $admin '?supportDataId=1&id=1'
    $byOther = Invoke-Api 'GET' 'SupportData' 'GetSupportDataById' $null $admin "?supportDataId=1&id=$roleOfB"
    $byNone = Invoke-Api 'GET' 'SupportData' 'GetSupportDataById' $null $admin '?supportDataId=1&id=99999'
    $byBad = Invoke-Api 'GET' 'SupportData' 'GetSupportDataById' $null $admin '?supportDataId=7&id=1'
    Add-Case 'SD-09' 'Get by id: an own role, a global role (isSystem), another diocese, unknown, a list 7' '200 E2E Chancellor isSystem false; 200 true; 404; 404; 400' "$($byId.Status) $($byId.Data.name) $($byId.Data.isSystem); $($byGlobal.Status) $($byGlobal.Data.isSystem); $($byOther.Status); $($byNone.Status); $($byBad.Status)" ($byId.Status -eq 200 -and $byId.Data.name -eq 'E2E Chancellor' -and $byId.Data.isSystem -eq $false -and $byGlobal.Status -eq 200 -and $byGlobal.Data.isSystem -eq $true -and $byOther.Status -eq 404 -and $byNone.Status -eq 404 -and $byBad.Status -eq 400)

    $u1 = Invoke-Api 'PUT' 'SupportData' 'UpdateSupportData' @{ supportDataId = 1; id = $roleId1; name = 'E2E Chancellor General' } $admin
    $row = Get-One "SELECT CONCAT(Name, '|', UpdatedBy) FROM dbo.Role WHERE Id = $roleId1"
    Add-Case 'SD-10' 'Rename an own role: 200, UpdatedBy = the signed-in user' "200 Updated Successfully.; E2E Chancellor General|$adminId" "$($u1.Status) $($u1.Message); $row" ($u1.Status -eq 200 -and $u1.Message -eq 'Updated Successfully.' -and $row -eq "E2E Chancellor General|$adminId")
    $u2 = Invoke-Api 'PUT' 'SupportData' 'UpdateSupportData' @{ supportDataId = 1; id = $roleId1; name = 'Pastor' } $admin
    $u3 = Invoke-Api 'PUT' 'SupportData' 'UpdateSupportData' @{ supportDataId = 1; id = $roleId1; name = 'E2E Chancellor General' } $admin
    Add-Case 'SD-11' 'Rename to a global name is refused; renaming to its own name is allowed' '409; 200' "$($u2.Status); $($u3.Status)" ($u2.Status -eq 409 -and $u3.Status -eq 200)
    $u4 = Invoke-Api 'PUT' 'SupportData' 'UpdateSupportData' @{ supportDataId = 1; id = 1; name = 'Admin Renamed' } $admin
    $u5 = Invoke-Api 'PUT' 'SupportData' 'UpdateSupportData' @{ supportDataId = 1; id = $roleOfB; name = 'E2E Hijack' } $admin
    $u6 = Invoke-Api 'PUT' 'SupportData' 'UpdateSupportData' @{ supportDataId = 1; id = 99999; name = 'E2E Nobody' } $admin
    $adminName = Get-One 'SELECT Name FROM dbo.Role WHERE Id = 1'
    Add-Case 'SD-12' "Rename: a global role is 403 A System Role Is Read Only...; another diocese's role and an unknown role are 404 (the legacy renamed any id)" '403; 404; 404; Admin unchanged' "$($u4.Status) $($u4.Message); $($u5.Status); $($u6.Status); role 1 = $adminName" ($u4.Status -eq 403 -and $u4.Message -eq 'A System Role Is Read Only And Cannot Be Renamed Or Deleted.' -and $u5.Status -eq 404 -and $u6.Status -eq 404 -and $adminName -eq 'Admin')
    $u7 = Invoke-Api 'PUT' 'SupportData' 'UpdateSupportData' @{ supportDataId = 1; id = 0; name = 'x' } $admin
    Add-Case 'SD-13' 'Rename validation: no id' '400' "$($u7.Status)" ($u7.Status -eq 400)

    $secretHolder = New-Secret
    $holderRoleUse = Invoke-Api 'POST' 'SupportData' 'SaveSupportData' @{ supportDataId = 1; name = 'E2E Held Role' } $admin
    $heldRole = [int]$holderRoleUse.Data
    $holderId = New-Account $dA 'holder' $heldRole $secretHolder
    $del1 = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' $null $admin "?supportDataId=1&id=$heldRole"
    $inUse = Invoke-Api 'GET' 'SupportData' 'GetSupportDataById' $null $admin "?supportDataId=1&id=$heldRole"
    Add-Case 'SD-14' 'Delete a role held by a live account (primary role): 409 and the role stays; its row says inUse' '409 This Role Is In Use And Cannot Be Deleted.; inUse true; not deleted' "$($del1.Status) $($del1.Message); inUse $($inUse.Data.inUse); IsDeleted $(Get-One "SELECT IsDeleted FROM dbo.Role WHERE Id = $heldRole")" ($del1.Status -eq 409 -and $del1.Message -eq 'This Role Is In Use And Cannot Be Deleted.' -and $inUse.Data.inUse -eq $true -and (Get-One "SELECT IsDeleted FROM dbo.Role WHERE Id = $heldRole") -eq '0')
    Invoke-Sql "UPDATE dbo.UserDetails SET PrimaryRoleId = 7 WHERE Id = $holderId; INSERT INTO dbo.UserRole (UserId, RoleId) VALUES ($holderId, $heldRole)" | Out-Null
    $del2 = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' $null $admin "?supportDataId=1&id=$heldRole"
    Add-Case 'SD-15' 'Delete a role held as an ADDED role (dbo.UserRole) is refused too' '409' "$($del2.Status)" ($del2.Status -eq 409)
    Invoke-Sql "UPDATE dbo.UserDetails SET IsDeleted = 1 WHERE Id = $holderId" | Out-Null
    $del2b = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' $null $admin "?supportDataId=1&id=$heldRole"
    Add-Case 'SD-16' 'Once the only holder account is deleted the role can be deleted' '200 Deleted Successfully.' "$($del2b.Status) $($del2b.Message)" ($del2b.Status -eq 200 -and $del2b.Message -eq 'Deleted Successfully.')

    $save = Invoke-Api 'PUT' 'UserRight' 'SaveRights' @{ roleId = $roleId1; rights = @(@{ featureId = 5; accessRight = 1 }, @{ featureId = 9; accessRight = 2 }) } $admin
    $before = [int](Get-One "SELECT COUNT(*) FROM Diocese.ModuleRight WHERE DioceseId = $dA AND RoleId = $roleId1")
    $del3 = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' $null $admin "?supportDataId=1&id=$roleId1"
    $after = [int](Get-One "SELECT COUNT(*) FROM Diocese.ModuleRight WHERE RoleId = $roleId1")
    $row = Get-One "SELECT CONCAT(IsDeleted, '|', UpdatedBy) FROM dbo.Role WHERE Id = $roleId1"
    Add-Case 'SD-17' "Delete an unused own role: 200 Deleted Successfully., soft delete, the diocese's rights of it are removed" "200; 2 rights before, 0 after; 1|$adminId" "$($del3.Status) $($del3.Message); $before before, $after after; $row" ($del3.Status -eq 200 -and $del3.Message -eq 'Deleted Successfully.' -and $before -eq 2 -and $after -eq 0 -and $row -eq "1|$adminId")
    $del4 = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' $null $admin "?supportDataId=1&id=$roleId1"
    $gone = Invoke-Api 'GET' 'SupportData' 'GetSupportDataById' $null $admin "?supportDataId=1&id=$roleId1"
    $tree = Invoke-Api 'GET' 'UserRight' 'GetRights' $null $admin "?roleId=$roleId1"
    $again = Invoke-Api 'POST' 'SupportData' 'SaveSupportData' @{ supportDataId = 1; name = 'E2E Chancellor General' } $admin
    Add-Case 'SD-18' 'After the delete: delete again 404, read 404, no longer a role for rights (422), the name can be used again (201)' '404; 404; 422; 201' "$($del4.Status); $($gone.Status); $($tree.Status); $($again.Status)" ($del4.Status -eq 404 -and $gone.Status -eq 404 -and $tree.Status -eq 422 -and $again.Status -eq 201)
    $d1 = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' $null $admin '?supportDataId=1&id=1'
    $d2 = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' $null $admin "?supportDataId=1&id=$roleOfB"
    $d3 = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' $null $admin '?supportDataId=1&id=99999'
    Add-Case 'SD-19' "Delete: a global role is 403 (the legacy let Admin be deleted), another diocese's role and an unknown id are 404 (the legacy deleted any id over GET)" '403; 404; 404; Admin and role of B intact' "$($d1.Status); $($d2.Status); $($d3.Status); Admin deleted $(Get-One 'SELECT IsDeleted FROM dbo.Role WHERE Id = 1'), B role deleted $(Get-One "SELECT IsDeleted FROM dbo.Role WHERE Id = $roleOfB")" ($d1.Status -eq 403 -and $d2.Status -eq 404 -and $d3.Status -eq 404 -and (Get-One 'SELECT IsDeleted FROM dbo.Role WHERE Id = 1') -eq '0' -and (Get-One "SELECT IsDeleted FROM dbo.Role WHERE Id = $roleOfB") -eq '0')
    $p1 = Invoke-Api 'GET' 'SupportData' 'GetSupportData' $null $admin '?supportDataId=1&pageNumber=1&pageSize=2'
    $p2 = Invoke-Api 'GET' 'SupportData' 'GetSupportData' $null $admin '?supportDataId=1&search=E2E'
    $p3 = Invoke-Api 'GET' 'SupportData' 'GetSupportData' $null $admin '?supportDataId=1&sortDescending=true&pageSize=3'
    $p4 = Invoke-Api 'GET' 'SupportData' 'GetSupportData' $null $admin '?supportDataId=1&sortBy=name%3BDROP&pageSize=3'
    $p5 = Invoke-Api 'GET' 'SupportData' 'GetSupportData' $null $admin '?supportDataId=1&pageSize=0'
    $firstNames = @($p3.Data.items | ForEach-Object { $_.name })
    Add-Case 'SD-20' 'List paging, search and sort on the server: 2 rows with the total, prefix search, descending order, SQL characters in the sort column refused, page size 0 refused' "2 rows total $($globalCount + 2); search finds E2E roles; descending; 400; 400" "$(@($p1.Data.items).Count) rows total $($p1.Data.totalCount); search $(@($p2.Data.items).Count); first $($firstNames[0]); $($p4.Status); $($p5.Status)" (@($p1.Data.items).Count -eq 2 -and $p1.Data.totalCount -eq ($globalCount + 2) -and @($p2.Data.items).Count -eq 2 -and (($firstNames -join ',') -eq (($firstNames | Sort-Object -Descending) -join ',')) -and $p4.Status -eq 400 -and $p5.Status -eq 400)

    # The four global lists: read only
    $lists = @(@(2, 'Designation', 'dbo.Designation'), @(3, 'Education Level', 'dbo.EducationLevel'), @(4, 'Program', 'dbo.EducationProgram'), @(5, 'Ministries Role', 'dbo.ManagementRole'))
    foreach ($list in $lists)
    {
        $n = $list[0]
        $expected = [int](Get-One "SELECT COUNT(*) FROM $($list[2]) WHERE IsActive = 1")
        $read = Invoke-Api 'GET' 'SupportData' 'GetSupportData' $null $admin "?supportDataId=$n&pageSize=50"
        $first = $read.Data.items | Select-Object -First 1
        $ok = ($read.Status -eq 200 -and $read.Data.totalCount -eq $expected -and $first.isSystem -eq $true -and $first.inUse -eq $false)
        $one = Invoke-Api 'GET' 'SupportData' 'GetSupportDataById' $null $admin "?supportDataId=$n&id=$($first.id)"
        $addN = Invoke-Api 'POST' 'SupportData' 'SaveSupportData' @{ supportDataId = $n; name = 'E2E Nope' } $admin
        $updN = Invoke-Api 'PUT' 'SupportData' 'UpdateSupportData' @{ supportDataId = $n; id = $first.id; name = 'E2E Nope' } $admin
        $delN = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' $null $admin "?supportDataId=$n&id=$($first.id)"
        $unchanged = [int](Get-One "SELECT COUNT(*) FROM $($list[2]) WHERE Name LIKE N'E2E%'")
        Add-Case "SD-L$n" "$($list[1]) (global list): read with the total $expected and isSystem; by id 200; add, rename and delete answer 403 This List Is Shared By Every Diocese And Is Read Only. and change nothing" "200 total $expected; 200; 403 x3; no E2E row" "$($read.Status) total $($read.Data.totalCount); $($one.Status); $($addN.Status) $($updN.Status) $($delN.Status) '$($addN.Message)'; E2E rows $unchanged" ($ok -and $one.Status -eq 200 -and $addN.Status -eq 403 -and $addN.Message -eq 'This List Is Shared By Every Diocese And Is Read Only.' -and $updN.Status -eq 403 -and $delN.Status -eq 403 -and $unchanged -eq 0)
    }
    $prog = Invoke-Api 'GET' 'SupportData' 'GetSupportData' $null $admin '?supportDataId=4&pageSize=50&sortBy=educationLevel'
    $progFirst = $prog.Data.items | Select-Object -First 1
    $prefix = $progFirst.name.Substring(0, 3)
    $progSearch = Invoke-Api 'GET' 'SupportData' 'GetSupportData' $null $admin "?supportDataId=4&search=$prefix"
    Add-Case 'SD-L4b' 'Program list: every row has its education level; sorted by education level; prefix search works' 'educationLevelName filled; at least one search row, all starting with the prefix' "first $($progFirst.name) / $($progFirst.educationLevelName); search $(@($progSearch.Data.items).Count)" ($prog.Status -eq 200 -and $progFirst.educationLevelName -and $progFirst.educationLevelId -gt 0 -and $progSearch.Status -eq 200 -and (@($progSearch.Data.items).Count -ge 1 -and @($progSearch.Data.items | Where-Object { $_.name -notlike "$prefix*" }).Count -eq 0))
    #endregion

    #region 5.7 My Profile
    $n1 = Invoke-Api 'GET' 'Profile' 'GetProfile' $null $null
    $n2 = Invoke-Api 'GET' 'Profile' 'GetProfileOptions' $null $null
    $n3 = Invoke-Api 'GET' 'Profile' 'GetPhoto' $null $null
    $n4 = Invoke-Api 'PUT' 'Profile' 'UpdateContact' @{ mobile = '(555) 123-4567' } $null
    $n5 = Invoke-Api 'DELETE' 'Profile' 'RemovePhoto' $null $null
    $n6 = Invoke-Form 'POST' 'Profile' 'UploadPhoto' '' @{} $png 'a.png'
    Add-Case 'PR-01' 'My Profile: every endpoint refuses a request without a token' '401 x6' "$($n1.Status) $($n2.Status) $($n3.Status) $($n4.Status) $($n5.Status) $($n6.Status)" ($n1.Status -eq 401 -and $n2.Status -eq 401 -and $n3.Status -eq 401 -and $n4.Status -eq 401 -and $n5.Status -eq 401 -and $n6.Status -eq 401)
    $dp = Invoke-Api 'GET' 'Profile' 'GetProfile' $null $denied
    Add-Case 'PR-02' 'A role with no right at all owns a profile (no feature right)' '200 with the name and role Vicar General' "$($dp.Status) $($dp.Data.firstName) $($dp.Data.roleName)" ($dp.Status -eq 200 -and $dp.Data.firstName -eq 'E2Edenied' -and $dp.Data.roleName -eq 'Vicar General')
    $p = Invoke-Api 'GET' 'Profile' 'GetProfile' $null $admin
    $leak = ($p.Raw -match 'photoFileName|password|createdBy|updatedBy')
    Add-Case 'PR-03' 'Profile of the administrator: account, role, diocese; no contact yet (mailing same as address); no stored file name, password or audit column in the answer' "$dioceseA; Admin; mobile null; mailingSameAsAddress true; hasPhoto false" "$($p.Status) $($p.Data.dioceseName); $($p.Data.roleName); mobile '$($p.Data.mobile)'; same $($p.Data.mailingSameAsAddress); photo $($p.Data.hasPhoto); leak $leak" ($p.Status -eq 200 -and $p.Data.dioceseName -eq $dioceseA -and $p.Data.roleName -eq 'Admin' -and -not $p.Data.mobile -and $p.Data.mailingSameAsAddress -eq $true -and $p.Data.hasPhoto -eq $false -and $p.Data.email -eq "admin$domain" -and -not $leak)
    $opt = Invoke-Api 'GET' 'Profile' 'GetProfileOptions' $null $admin
    $countryWithStates = @($opt.Data.countries | Where-Object { $_.hasStates })[0]
    $countryNoStates = @($opt.Data.countries | Where-Object { -not $_.hasStates })[0]
    $stateOfCountry = @($opt.Data.states | Where-Object { $_.countryId -eq $countryWithStates.countryId })[0]
    $stateOfOther = @($opt.Data.states | Where-Object { $_.countryId -ne $countryWithStates.countryId })[0]
    $expectedCountries = [int](Get-One 'SELECT COUNT(*) FROM dbo.Country WHERE IsActive = 1')
    $expectedStates = [int](Get-One 'SELECT COUNT(*) FROM dbo.State WHERE IsActive = 1')
    Add-Case 'PR-04' 'Contact options: the active countries (hasStates) and states with their country' "$expectedCountries countries, $expectedStates states" "$(@($opt.Data.countries).Count) countries, $(@($opt.Data.states).Count) states" ($opt.Status -eq 200 -and @($opt.Data.countries).Count -eq $expectedCountries -and @($opt.Data.states).Count -eq $expectedStates -and $countryWithStates -and $stateOfCountry)
    $us = [int]$countryWithStates.countryId; $st = [int]$stateOfCountry.stateId
    $contact = @{ mobile = '(555) 123-4567'; addressLine1 = '1 Main St'; addressLine2 = 'Suite 2'; city = 'Springfield'; stateId = $st; zipCode = '12345-6789'; countryId = $us; mailingSameAsAddress = $true }
    $s1 = Invoke-Api 'PUT' 'Profile' 'UpdateContact' $contact $admin
    $row = Get-One "SELECT CONCAT(DioceseId, '|', Mobile, '|', AddressLine1, '|', City, '|', StateId, '|', ZipCode, '|', CountryId, '|', MailingSameAsAddress, '|', ISNULL(MailingAddressLine1, 'null'), '|', ISNULL(CAST(CreatedBy AS varchar(12)), 'null')) FROM Diocese.Person WHERE UserId = $adminId"
    Add-Case 'PR-05' 'Save contact for an account with no Person row: a minimal row is inserted with the diocese of the token' "200 Updated Successfully.; $dA|(555) 123-4567|1 Main St|Springfield|$st|12345-6789|$us|1|null|$adminId" "$($s1.Status) $($s1.Message); $row" ($s1.Status -eq 200 -and $s1.Message -eq 'Updated Successfully.' -and $row -eq "$dA|(555) 123-4567|1 Main St|Springfield|$st|12345-6789|$us|1|null|$adminId")
    $p = Invoke-Api 'GET' 'Profile' 'GetProfile' $null $admin
    Add-Case 'PR-06' 'The saved contact is read back with the state and country names' 'values and names' "$($p.Data.mobile) $($p.Data.addressLine1) $($p.Data.city) $($p.Data.stateName) $($p.Data.countryName)" ($p.Data.mobile -eq '(555) 123-4567' -and $p.Data.addressLine2 -eq 'Suite 2' -and $p.Data.stateName -eq $stateOfCountry.stateName -and $p.Data.countryName -eq $countryWithStates.countryName -and $p.Data.mailingSameAsAddress -eq $true)
    $contact2 = @{ mobile = '(555) 765-4321'; addressLine1 = '1 Main St'; city = 'Springfield'; stateId = $st; zipCode = '12345'; countryId = $us; mailingSameAsAddress = $false; mailingAddressLine1 = 'PO Box 9'; mailingCity = 'Shelbyville'; mailingStateId = $st; mailingZipCode = '54321'; mailingCountryId = $us }
    $s2 = Invoke-Api 'PUT' 'Profile' 'UpdateContact' $contact2 $admin
    $row = Get-One "SELECT CONCAT(Mobile, '|', MailingSameAsAddress, '|', MailingAddressLine1, '|', MailingCity, '|', MailingZipCode, '|', UpdatedBy) FROM Diocese.Person WHERE UserId = $adminId"
    $rows = [int](Get-One "SELECT COUNT(*) FROM Diocese.Person WHERE UserId = $adminId")
    Add-Case 'PR-07' 'Save a different mailing address: the existing row is updated (one row), UpdatedBy = the signed-in user' "200; (555) 765-4321|0|PO Box 9|Shelbyville|54321|$adminId; 1 row" "$($s2.Status); $row; $rows row(s)" ($s2.Status -eq 200 -and $row -eq "(555) 765-4321|0|PO Box 9|Shelbyville|54321|$adminId" -and $rows -eq 1)
    $s3 = Invoke-Api 'PUT' 'Profile' 'UpdateContact' $contact $admin
    $row = Get-One "SELECT CONCAT(MailingSameAsAddress, '|', ISNULL(MailingAddressLine1, 'null'), '|', ISNULL(MailingCity, 'null'), '|', ISNULL(CAST(MailingStateId AS varchar(12)), 'null'), '|', ISNULL(MailingZipCode, 'null'), '|', ISNULL(CAST(MailingCountryId AS varchar(12)), 'null')) FROM Diocese.Person WHERE UserId = $adminId"
    Add-Case 'PR-08' 'Mailing same as address again: the mailing columns are cleared' '200; 1|null|null|null|null|null' "$($s3.Status); $row" ($s3.Status -eq 200 -and $row -eq '1|null|null|null|null|null')

    $ps = Invoke-Api 'PUT' 'Profile' 'UpdateContact' @{ mobile = '(222) 222-2222'; addressLine1 = '9 Pastor Way'; city = 'Austin'; stateId = $st; zipCode = '78701'; countryId = $us; mailingSameAsAddress = $true } $pastor
    $row = Get-One "SELECT CONCAT(MiddleName, '|', CONVERT(varchar(10), BirthDate, 23), '|', ContactEmail, '|', Consecrators, '|', Notes, '|', Mobile, '|', AddressLine1) FROM Diocese.Person WHERE UserId = $pastorId"
    Add-Case 'PR-09' 'A pastor with a Person row: only the contact columns change; middle name, birth date, contact e-mail, consecrators and notes stay' "200; Keep|1970-05-06|pastor-contact$domain|Keep Consecrators|Keep Notes|(222) 222-2222|9 Pastor Way" "$($ps.Status); $row" ($ps.Status -eq 200 -and $row -eq "Keep|1970-05-06|pastor-contact$domain|Keep Consecrators|Keep Notes|(222) 222-2222|9 Pastor Way")

    $e1 = Invoke-Api 'PUT' 'Profile' 'UpdateContact' (With $contact @{ countryId = 999999 }) $admin
    $e2 = Invoke-Api 'PUT' 'Profile' 'UpdateContact' (With $contact @{ stateId = [int]$stateOfOther.stateId }) $admin
    $e3 = Invoke-Api 'PUT' 'Profile' 'UpdateContact' (With $contact @{ stateId = $null }) $admin
    $e4 = Invoke-Api 'PUT' 'Profile' 'UpdateContact' (With $contact @{ mailingSameAsAddress = $false; mailingAddressLine1 = 'PO Box 9'; mailingCity = 'X'; mailingStateId = [int]$stateOfOther.stateId; mailingZipCode = '54321'; mailingCountryId = $us }) $admin
    $e5 = Invoke-Api 'PUT' 'Profile' 'UpdateContact' (With $contact @{ mailingSameAsAddress = $false; mailingAddressLine1 = 'PO Box 9'; mailingCity = 'X'; mailingStateId = $null; mailingZipCode = '54321'; mailingCountryId = $us }) $admin
    $e6 = Invoke-Api 'PUT' 'Profile' 'UpdateContact' (With $contact @{ mailingSameAsAddress = $false; mailingAddressLine1 = 'PO Box 9'; mailingCity = 'X'; mailingStateId = $st; mailingZipCode = '54321'; mailingCountryId = 999999 }) $admin
    $mobileNow = Get-One "SELECT Mobile FROM Diocese.Person WHERE UserId = $adminId"
    Add-Case 'PR-10' 'Wrong country, a state of another country, a state missing where the country has states, and the same for the mailing address' '422 x6 with the messages; nothing saved' "$($e1.Status) $($e1.Message); $($e2.Status) $($e2.Message); $($e3.Status) $($e3.Message); $($e4.Status); $($e5.Status); $($e6.Status)" ($e1.Status -eq 422 -and $e1.Message -eq 'The Selected Country Is Not Valid.' -and $e2.Status -eq 422 -and $e2.Message -eq 'The Selected State Does Not Belong To The Selected Country.' -and $e3.Status -eq 422 -and $e3.Message -eq 'State Is Required.' -and $e4.Status -eq 422 -and $e5.Status -eq 422 -and $e6.Status -eq 422 -and $mobileNow -eq '(555) 123-4567')
    if ($countryNoStates)
    {
        $ns = Invoke-Api 'PUT' 'Profile' 'UpdateContact' (With $contact @{ countryId = [int]$countryNoStates.countryId; stateId = $null }) $admin
        Add-Case 'PR-11' 'A country without states needs no state' '200' "$($ns.Status) $($countryNoStates.countryName)" ($ns.Status -eq 200)
        Invoke-Api 'PUT' 'Profile' 'UpdateContact' $contact $admin | Out-Null
    }
    $f1 = Invoke-Api 'PUT' 'Profile' 'UpdateContact' (With $contact @{ mobile = '5551234567' }) $admin
    $f2 = Invoke-Api 'PUT' 'Profile' 'UpdateContact' (With $contact @{ zipCode = 'ABCDE' }) $admin
    $f3 = Invoke-Api 'PUT' 'Profile' 'UpdateContact' (With $contact @{ addressLine1 = '' }) $admin
    $f4 = Invoke-Api 'PUT' 'Profile' 'UpdateContact' (With $contact @{ city = ('c' * 101) }) $admin
    $f5 = Invoke-Api 'PUT' 'Profile' 'UpdateContact' (With $contact @{ mailingSameAsAddress = $false }) $admin
    Add-Case 'PR-12' 'Contact validation: mobile not (999) 999-9999, zip not 5 or 5-4 digits, no address, city 101 characters, a different mailing address left empty' '400 each' "$($f1.Status) $($f1.Errors[0].message); $($f2.Status); $($f3.Status); $($f4.Status); $($f5.Status)" ($f1.Status -eq 400 -and $f1.Errors[0].message -eq 'Please Enter Minimum 10 Digits.' -and $f2.Status -eq 400 -and $f3.Status -eq 400 -and $f4.Status -eq 400 -and $f5.Status -eq 400)

    # Photo
    $staffBefore = Count-Files 'Staff\Photos'; $priestBefore = Count-Files 'Priests\Photos'
    $np = Invoke-Download 'Profile' 'GetPhoto' $admin
    $u1 = Invoke-Form 'POST' 'Profile' 'UploadPhoto' $admin @{} $png 'My Face.PNG'
    $stored = Get-One "SELECT PhotoFileName FROM Diocese.Person WHERE UserId = $adminId"
    $ph = Invoke-Download 'Profile' 'GetPhoto' $admin
    Add-Case 'PR-13' 'Photo: none yet 404; upload a PNG 200; the server chose the stored name (not the client name); GetPhoto returns the same bytes as image/png' "404; 200 Updated Successfully.; name is a 32-hex GUID .png; 200 image/png same bytes" "$($np.Status); $($u1.Status) $($u1.Message); '$stored'; $($ph.Status) $($ph.Type)" ($np.Status -eq 404 -and $u1.Status -eq 200 -and $u1.Message -eq 'Updated Successfully.' -and $stored -match '^[0-9a-f]{32}\.png$' -and $ph.Status -eq 200 -and $ph.Type -like 'image/png*' -and (Equal-Bytes $ph.Bytes $png))
    if ($FileRoot)
    {
        $inStaff = Test-Path (Join-Path $FileRoot "Staff\Photos\$stored")
        Add-Case 'PR-14' 'The administrator (not a pastor role) photo is stored in the folder of the Staff page, under the service file root' 'Staff\Photos\<name> exists' "$inStaff" $inStaff
    }
    $pr = Invoke-Api 'GET' 'Profile' 'GetProfile' $null $admin
    Add-Case 'PR-15' 'hasPhoto true after the upload' 'true' "$($pr.Data.hasPhoto)" ($pr.Data.hasPhoto -eq $true)
    $u2 = Invoke-Form 'POST' 'Profile' 'UploadPhoto' $admin @{} $jpeg 'b.jpg'
    $stored2 = Get-One "SELECT PhotoFileName FROM Diocese.Person WHERE UserId = $adminId"
    $ph2 = Invoke-Download 'Profile' 'GetPhoto' $admin
    $oldGone = $true
    if ($FileRoot) { $oldGone = -not (Test-Path (Join-Path $FileRoot "Staff\Photos\$stored")) }
    Add-Case 'PR-16' 'Replace the photo with a JPEG: a new name, the old file is removed, GetPhoto serves image/jpeg' '200; new name .jpg; old file gone; image/jpeg' "$($u2.Status); '$stored2'; old gone $oldGone; $($ph2.Type)" ($u2.Status -eq 200 -and $stored2 -match '^[0-9a-f]{32}\.jpg$' -and $stored2 -ne $stored -and $oldGone -and $ph2.Type -like 'image/jpeg*' -and (Equal-Bytes $ph2.Bytes $jpeg))
    $b1 = Invoke-Form 'POST' 'Profile' 'UploadPhoto' $admin @{} $text 'x.png'
    $b2 = Invoke-Form 'POST' 'Profile' 'UploadPhoto' $admin @{} $text 'x.txt'
    $b3 = Invoke-Form 'POST' 'Profile' 'UploadPhoto' $admin @{} $big 'big.png'
    $b4 = Invoke-Form 'POST' 'Profile' 'UploadPhoto' $admin @{} $null ''
    $b5 = Invoke-Form 'POST' 'Profile' 'UploadPhoto' $admin @{} $png 'x.gif'
    $still = Get-One "SELECT PhotoFileName FROM Diocese.Person WHERE UserId = $adminId"
    Add-Case 'PR-17' 'Bad uploads are refused and nothing changes: text named .png, text named .txt, over 1 MB, no file, a PNG named .gif' '400 An Image Must Be A PNG Or JPEG Image.; 400; 400 A Photo Must Be 1 MB Or Smaller.; 400 An Image Is Required.; 400' "$($b1.Status) $($b1.Errors[0].message); $($b2.Status); $($b3.Status) $($b3.Errors[0].message); $($b4.Status) $($b4.Errors[0].message); $($b5.Status)" ($b1.Status -eq 400 -and $b1.Errors[0].message -eq 'An Image Must Be A PNG Or JPEG Image.' -and $b2.Status -eq 400 -and $b3.Status -eq 400 -and $b3.Errors[0].message -eq 'A Photo Must Be 1 MB Or Smaller.' -and $b4.Status -eq 400 -and $b4.Errors[0].message -eq 'An Image Is Required.' -and $b5.Status -eq 400 -and $still -eq $stored2)

    $pu = Invoke-Form 'POST' 'Profile' 'UploadPhoto' $pastor @{} $png2 'pastor.png'
    $pStored = Get-One "SELECT PhotoFileName FROM Diocese.Person WHERE UserId = $pastorId"
    $pDown = Invoke-Download 'Priest' 'GetPriestPhoto' $admin "?id=$pastorId"
    $inPriest = $true
    if ($FileRoot) { $inPriest = Test-Path (Join-Path $FileRoot "Priests\Photos\$pStored") }
    Add-Case 'PR-18' "A pastor's profile photo lands in the Pastors folder and shows on the Pastors form (the same photo both ways)" '200; the Pastors page serves the same bytes; file in Priests\Photos' "$($pu.Status); pastor page $($pDown.Status); in folder $inPriest" ($pu.Status -eq 200 -and $pDown.Status -eq 200 -and (Equal-Bytes $pDown.Bytes $png2) -and $inPriest)
    $rev = Invoke-Form 'PUT' 'Priest' 'SavePriestPhoto' $admin @{ id = $pastorId } $png 'from-form.png'
    $pBack = Invoke-Download 'Profile' 'GetPhoto' $pastor
    Add-Case 'PR-19' "A photo saved on the Pastors form shows on the pastor's profile" '200; the profile serves the bytes of the form upload' "$($rev.Status); profile $($pBack.Status)" ($rev.Status -eq 200 -and $pBack.Status -eq 200 -and (Equal-Bytes $pBack.Bytes $png))

    $rm = Invoke-Api 'DELETE' 'Profile' 'RemovePhoto' $null $admin
    $gone = Invoke-Download 'Profile' 'GetPhoto' $admin
    $rm2 = Invoke-Api 'DELETE' 'Profile' 'RemovePhoto' $null $admin
    $fileGone = $true
    if ($FileRoot) { $fileGone = -not (Test-Path (Join-Path $FileRoot "Staff\Photos\$stored2")) }
    $pr = Invoke-Api 'GET' 'Profile' 'GetProfile' $null $admin
    Add-Case 'PR-20' 'Remove the photo: 200 Deleted Successfully., the file is removed, GetPhoto 404, hasPhoto false, a second remove 404' '200; 404; 404; file gone; false' "$($rm.Status) $($rm.Message); $($gone.Status); $($rm2.Status); gone $fileGone; $($pr.Data.hasPhoto)" ($rm.Status -eq 200 -and $rm.Message -eq 'Deleted Successfully.' -and $gone.Status -eq 404 -and $rm2.Status -eq 404 -and $fileGone -and $pr.Data.hasPhoto -eq $false)
    Invoke-Api 'DELETE' 'Profile' 'RemovePhoto' $null $pastor | Out-Null
    $own = Invoke-Api 'GET' 'Profile' 'GetProfile' $null $pastor
    Add-Case 'PR-21' 'The profile is the signed-in user only: the pastor reads their own data, not the administrator; Person rows of the other user stay' "E2Epastor; Pastor" "$($own.Data.firstName) $($own.Data.roleName) mobile $($own.Data.mobile)" ($own.Data.firstName -eq 'E2Epastor' -and $own.Data.roleName -eq 'Pastor' -and $own.Data.mobile -eq '(222) 222-2222')
    #endregion

    #region 0.8 Forgot / reset password
    $newSecret = New-Secret
    $k1 = Invoke-Api 'POST' 'Authentication' 'ForgotPassword' @{ email = "staff$domain" } $null
    $tokens1 = [int](Get-One "SELECT COUNT(*) FROM Diocese.PasswordReset WHERE UserId = $staffId")
    $hashLen = Get-One "SELECT TOP 1 LEN(TokenHash) FROM Diocese.PasswordReset WHERE UserId = $staffId ORDER BY Id DESC"
    $leak = ($k1.Raw -match 'token|hash|http')
    Add-Case 'FP-01' 'Forgot password for an account: 200 with the one neutral message, a token row (64-character hash) is stored, nothing about the token is in the answer, the request needs no token' "200 If The E-Mail Belongs To An Account, A Reset Link Has Been Sent.; 1 token row, hash length 64; no leak" "$($k1.Status) $($k1.Message); $tokens1 row(s), $hashLen; leak $leak" ($k1.Status -eq 200 -and $k1.Message -eq 'If The E-Mail Belongs To An Account, A Reset Link Has Been Sent.' -and $tokens1 -eq 1 -and $hashLen -eq '64' -and -not $leak)
    $k2 = Invoke-Api 'POST' 'Authentication' 'ForgotPassword' @{ email = "nobody$domain" } $null
    Add-Case 'FP-02' 'Forgot password for an unknown e-mail: the same status and message, the same body shape (no enumeration), no row' 'same as FP-01' "$($k2.Status) $($k2.Message)" ($k2.Status -eq $k1.Status -and $k2.Message -eq $k1.Message -and $null -eq $k2.Data -and $null -eq $k1.Data)
    $before = [int](Get-One 'SELECT COUNT(*) FROM Diocese.PasswordReset')
    $other = @()
    foreach ($mail in @("locked$domain", "inactive$domain", "noportal$domain", "adminb-unknown$domain"))
    {
        $other += (Invoke-Api 'POST' 'Authentication' 'ForgotPassword' @{ email = $mail } $null)
    }
    $after = [int](Get-One 'SELECT COUNT(*) FROM Diocese.PasswordReset')
    Add-Case 'FP-03' 'A locked account, a disabled account, an account without Diocese portal access and a stranger get the same neutral answer and no token' '200 same message x4; no new row' "$(($other | ForEach-Object { $_.Status }) -join ','); rows $before -> $after" (@($other | Where-Object { $_.Status -eq 200 -and $_.Message -eq $k1.Message }).Count -eq 4 -and $before -eq $after)
    $acutisUser = [int](Get-One "SELECT COUNT(*) FROM Diocese.PasswordReset WHERE UserId IN ($lockedId, $inactiveId, $noPortalId)")
    Add-Case 'FP-04' 'No token row for the locked, disabled and no-access accounts' '0' "$acutisUser" ($acutisUser -eq 0)
    $m1 = Invoke-Api 'POST' 'Authentication' 'ForgotPassword' @{ email = '' } $null
    $m2 = Invoke-Api 'POST' 'Authentication' 'ForgotPassword' @{ email = 'not-an-email' } $null
    $m3 = Invoke-Api 'POST' 'Authentication' 'ForgotPassword' @{ email = ('a' * 250 + '@e2e.local') } $null
    Add-Case 'FP-05' 'Forgot validation: empty, not an address, longer than 255' '400 Email Is Required.; 400 Enter A Valid Email Address.; 400 Email Is Too Long.' "$($m1.Status) $($m1.Errors[0].message); $($m2.Status) $($m2.Errors[0].message); $($m3.Status) $($m3.Errors[0].message)" ($m1.Status -eq 400 -and $m1.Errors[0].message -eq 'Email Is Required.' -and $m2.Status -eq 400 -and $m2.Errors[0].message -eq 'Enter A Valid Email Address.' -and $m3.Status -eq 400 -and $m3.Errors[0].message -eq 'Email Is Too Long.')
    $k3 = Invoke-Api 'POST' 'Authentication' 'ForgotPassword' @{ email = "staff$domain" } $null
    $k4 = Invoke-Api 'POST' 'Authentication' 'ForgotPassword' @{ email = "staff$domain" } $null
    $k5 = Invoke-Api 'POST' 'Authentication' 'ForgotPassword' @{ email = "staff$domain" } $null
    $rows = [int](Get-One "SELECT COUNT(*) FROM Diocese.PasswordReset WHERE UserId = $staffId")
    $unused = [int](Get-One "SELECT COUNT(*) FROM Diocese.PasswordReset WHERE UserId = $staffId AND UsedAt IS NULL")
    Add-Case 'FP-06' 'Rate limit: at most 3 tokens per account in 15 minutes (the 4th and 5th request answer 200 and create nothing); a new request retires the earlier tokens (one usable)' '200 x3; 3 rows; 1 unused' "$($k3.Status) $($k4.Status) $($k5.Status); $rows rows; $unused unused" ($k3.Status -eq 200 -and $k4.Status -eq 200 -and $k5.Status -eq 200 -and $rows -eq 3 -and $unused -eq 1)

    $token = New-ResetToken $staffId
    $z1 = Invoke-Api 'POST' 'Authentication' 'ResetPassword' @{ token = $token; newPassword = 'short'; confirmPassword = 'short' } $null
    $z2 = Invoke-Api 'POST' 'Authentication' 'ResetPassword' @{ token = $token; newPassword = $newSecret; confirmPassword = 'Different1!' } $null
    $z3 = Invoke-Api 'POST' 'Authentication' 'ResetPassword' @{ token = ''; newPassword = $newSecret; confirmPassword = $newSecret } $null
    $z4 = Invoke-Api 'POST' 'Authentication' 'ResetPassword' @{ token = ('a' * 257); newPassword = $newSecret; confirmPassword = $newSecret } $null
    $z5 = Invoke-Api 'POST' 'Authentication' 'ResetPassword' @{ token = $token; newPassword = 'alllowercase1!'; confirmPassword = 'alllowercase1!' } $null
    $stillUnused = [int](Get-One "SELECT COUNT(*) FROM Diocese.PasswordReset WHERE TokenHash = '$(Get-Hash $token)' AND UsedAt IS NULL")
    Add-Case 'RP-01' 'Reset validation: weak password, confirmation differs, no token, token over 256 characters, no upper-case; a 400 does not consume the token' '400 each; token still unused' "$($z1.Status) $($z1.Errors[0].message); $($z2.Status) $($z2.Errors[0].message); $($z3.Status) $($z3.Errors[0].message); $($z4.Status); $($z5.Status); unused $stillUnused" ($z1.Status -eq 400 -and $z2.Status -eq 400 -and $z2.Errors[0].message -eq 'New Password And Confirm Password Do Not Match.' -and $z3.Status -eq 400 -and $z3.Errors[0].message -eq 'Reset Token Is Required.' -and $z4.Status -eq 400 -and $z4.Errors[0].message -eq 'Reset Token Is Too Long.' -and $z5.Status -eq 400 -and $stillUnused -eq 1)
    $unknown = Invoke-Api 'POST' 'Authentication' 'ResetPassword' @{ token = ([guid]::NewGuid().ToString('N')); newPassword = $newSecret; confirmPassword = $newSecret } $null
    Add-Case 'RP-02' 'Reset with an unknown token: 422 The Reset Link Is Invalid Or Has Expired. and the old password still works' '422; sign-in with the old password 200' "$($unknown.Status) $($unknown.Message)" ($unknown.Status -eq 422 -and $unknown.Message -eq 'The Reset Link Is Invalid Or Has Expired.' -and (Get-Token "staff$domain" $secretStaff))
    $ok = Invoke-Api 'POST' 'Authentication' 'ResetPassword' @{ token = $token; newPassword = $newSecret; confirmPassword = $newSecret } $null
    $oldFails = -not (Get-Token "staff$domain" $secretStaff)
    $newWorks = [bool](Get-Token "staff$domain" $newSecret)
    $usedAll = [int](Get-One "SELECT COUNT(*) FROM Diocese.PasswordReset WHERE UserId = $staffId AND UsedAt IS NULL")
    Add-Case 'RP-03' 'Reset with a valid token: 200 Password Reset Successfully.; the old password stops working, the new one signs in; every token of the account is spent' '200; old 401; new 200; 0 unused' "$($ok.Status) $($ok.Message); old fails $oldFails; new works $newWorks; unused $usedAll" ($ok.Status -eq 200 -and $ok.Message -eq 'Password Reset Successfully.' -and $oldFails -and $newWorks -and $usedAll -eq 0 -and $null -eq $ok.Data)
    $reuse2 = Invoke-Api 'POST' 'Authentication' 'ResetPassword' @{ token = $token; newPassword = 'Zz9!reuse-attempt'; confirmPassword = 'Zz9!reuse-attempt' } $null
    $stillNew = [bool](Get-Token "staff$domain" $newSecret)
    Add-Case 'RP-04' 'Reuse of the spent token: 422 (single use) and the password is unchanged' '422; the new password still works' "$($reuse2.Status) $($reuse2.Message); still $stillNew" ($reuse2.Status -eq 422 -and $stillNew)
    $expired = New-ResetToken $staffId -5
    $ex = Invoke-Api 'POST' 'Authentication' 'ResetPassword' @{ token = $expired; newPassword = 'Zz9!expired-try'; confirmPassword = 'Zz9!expired-try' } $null
    Add-Case 'RP-05' 'An expired token (planted 5 minutes in the past): 422 with the same message' '422 The Reset Link Is Invalid Or Has Expired.' "$($ex.Status) $($ex.Message)" ($ex.Status -eq 422 -and $ex.Message -eq 'The Reset Link Is Invalid Or Has Expired.' -and [bool](Get-Token "staff$domain" $newSecret))
    $tLocked = New-ResetToken $lockedId
    $tInactive = New-ResetToken $inactiveId
    $tNoPortal = New-ResetToken $noPortalId
    $lk = @(
        (Invoke-Api 'POST' 'Authentication' 'ResetPassword' @{ token = $tLocked; newPassword = 'Zz9!locked-try'; confirmPassword = 'Zz9!locked-try' } $null),
        (Invoke-Api 'POST' 'Authentication' 'ResetPassword' @{ token = $tInactive; newPassword = 'Zz9!inactive-try'; confirmPassword = 'Zz9!inactive-try' } $null),
        (Invoke-Api 'POST' 'Authentication' 'ResetPassword' @{ token = $tNoPortal; newPassword = 'Zz9!noportal-try'; confirmPassword = 'Zz9!noportal-try' } $null))
    Add-Case 'RP-06' 'A token of a locked account, a disabled account and an account without Diocese portal access cannot reset' '422 x3' "$(($lk | ForEach-Object { $_.Status }) -join ',')" (@($lk | Where-Object { $_.Status -eq 422 }).Count -eq 3)
    $tDel = New-ResetToken $holderId
    $dl = Invoke-Api 'POST' 'Authentication' 'ResetPassword' @{ token = $tDel; newPassword = 'Zz9!deleted-try'; confirmPassword = 'Zz9!deleted-try' } $null
    Add-Case 'RP-07' 'A token of a deleted account cannot reset' '422' "$($dl.Status)" ($dl.Status -eq 422)
    $race = New-ResetToken $deniedId
    $jobs = 1..2 | ForEach-Object { Start-Job -ScriptBlock { param($u, $t, $pw) try { $r = Invoke-WebRequest -Uri "$u/api/v1/Authentication/ResetPassword" -Method POST -ContentType 'application/json' -Body (@{ token = $t; newPassword = $pw; confirmPassword = $pw } | ConvertTo-Json -Compress) -UseBasicParsing; [int]$r.StatusCode } catch { [int]$_.Exception.Response.StatusCode } } -ArgumentList $BaseUrl, $race, "Zz9!race-$_-password" }
    $codes = @($jobs | Wait-Job | Receive-Job); $jobs | Remove-Job
    Add-Case 'RP-08' 'Two simultaneous resets with one token: exactly one wins' 'one 200 and one 422' "$($codes -join ',')" (@($codes | Where-Object { $_ -eq 200 }).Count -eq 1 -and @($codes | Where-Object { $_ -eq 422 }).Count -eq 1)
    $anon = Invoke-Api 'GET' 'Authentication' 'GetSession' $null $null
    Add-Case 'RP-09' 'The two reset actions are anonymous but the session action still needs a token' '401' "$($anon.Status)" ($anon.Status -eq 401)
    #endregion

    #region Rights of the roles in practice, and the final state
    $roleAfter = Invoke-Api 'GET' 'UserRight' 'GetRights' $null $admin '?roleId=4'
    Add-Case 'FIN-01' 'The rights of role 4 are what the script set at the start (nothing of the cases changed them)' 'feature 3 = 2' "$((@($roleAfter.Data.features | Where-Object { $_.featureId -eq 3 })[0]).accessRight)" ((@($roleAfter.Data.features | Where-Object { $_.featureId -eq 3 })[0]).accessRight -eq 2)
    #endregion
}
finally
{
    Remove-Item Env:AdminPassword -ErrorAction SilentlyContinue
    Remove-Item Env:E2E_SECRET -ErrorAction SilentlyContinue
    #region Clean up and compare with the baseline
    try { Remove-E2eData } catch { Write-Host "CLEANUP FAILED: $_" }
    if ($FileRoot) { foreach ($sub in @('Staff\Photos', 'Priests\Photos')) { $p = Join-Path $FileRoot $sub; if (Test-Path $p) { Get-ChildItem -Path $p -File | Remove-Item -Force } } }
    $final = $null
    try { $final = Get-Counts } catch { }
    if ($baseline -and $final) { Add-Case 'CLN-1' 'After the guarded cleanup the counts (dioceses/accounts/roles/rights/people/reset tokens/added roles) are the ones the script started from' $baseline $final ($baseline -eq $final) }
    #endregion
}

$results | Select-Object Id, Status, Case, @{ n = 'Actual'; e = { $a = [string]$_.Actual; if ($a.Length -gt 100) { $a.Substring(0, 100) + '...' } else { $a } } } | Format-Table -AutoSize | Out-String -Width 300 | Write-Host
$failed = @($results | Where-Object { $_.Status -ne 'Pass' })
Write-Host "Cases: $($results.Count), passed: $($results.Count - $failed.Count), failed: $($failed.Count)"
foreach ($f in $failed) { Write-Host ("FAIL $($f.Id): expected [$($f.Expected)] actual [$($f.Actual)]") }
if ($failed.Count -gt 0) { exit 1 }
