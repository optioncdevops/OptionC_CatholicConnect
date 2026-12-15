# End-to-end checks of Parish phase 1 (User Rights, Data Acquisition, General Settings, My Profile) against a running Parish API and the development database. Usage (the API must be running;
# direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase1.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed
# or written. The script creates a fictional parish, a parish role and fictional accounts (e-mail ending @e2e.catholicconnect.local, random
# passwords generated here) and removes everything it created in the finally block. The default rights (ParishId NULL) are only read.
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
#endregion

#region Helpers
$results = New-Object System.Collections.Generic.List[object]
function Add-Case([string]$id, [string]$case, [string]$expected, [string]$actual, [bool]$pass)
{
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Expected = $expected; Actual = $actual; Status = $(if ($pass) { 'Pass' } else { 'Fail' }) })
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
        $raw = $response.Content
        $status = [int]$response.StatusCode
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        $status = [int]$failure.StatusCode
        $reader = New-Object System.IO.StreamReader($failure.GetResponseStream())
        $raw = $reader.ReadToEnd()
    }
    $parsed = $null
    if ($raw) { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = $status; Raw = $raw; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }) }
}

function Invoke-Upload([string]$controller, [string]$action, [string]$field, [string]$fileName, [byte[]]$content, [string]$token)
{
    # Windows PowerShell 5.1 has no -Form: the multipart body is built by hand (one file part).
    $boundary = "----e2e$([guid]::NewGuid().ToString('N'))"
    $head = [Text.Encoding]::ASCII.GetBytes("--$boundary`r`nContent-Disposition: form-data; name=`"$field`"; filename=`"$fileName`"`r`nContent-Type: application/octet-stream`r`n`r`n")
    $tail = [Text.Encoding]::ASCII.GetBytes("`r`n--$boundary--`r`n")
    $body = New-Object byte[] ($head.Length + $content.Length + $tail.Length)
    [Array]::Copy($head, 0, $body, 0, $head.Length); [Array]::Copy($content, 0, $body, $head.Length, $content.Length); [Array]::Copy($tail, 0, $body, $head.Length + $content.Length, $tail.Length)
    try
    {
        $response = Invoke-WebRequest -Uri "$BaseUrl/api/v1/$controller/$action" -Method Post -Headers @{ Authorization = "Bearer $token" } -Body $body -ContentType "multipart/form-data; boundary=$boundary" -UseBasicParsing
        $raw = $response.Content; $status = [int]$response.StatusCode
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        $status = [int]$failure.StatusCode
        $raw = (New-Object System.IO.StreamReader($failure.GetResponseStream())).ReadToEnd()
    }
    $parsed = $null
    if ($raw) { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = $status; Raw = $raw; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }) }
}

function Invoke-Download([string]$controller, [string]$action, [string]$query, [string]$token)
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

function Get-Right($tree, [int]$featureId) { return ($tree.features | Where-Object { $_.featureId -eq $featureId } | Select-Object -First 1) }
#endregion

$tag = "e2f$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passStaff = New-Password
$mail = @{ admin = "$tag.admin$domain"; staff = "$tag.staff$domain"; member = "$tag.member$domain" }

try
{
    #region Setup
    $setup = @"
DECLARE @DioceseId int = (SELECT TOP (1) Id FROM dbo.Diocese WHERE IsDeleted = 0 ORDER BY Id);
DECLARE @CountryId int = (SELECT TOP (1) Id FROM dbo.Country ORDER BY Id);
IF @DioceseId IS NULL OR @CountryId IS NULL THROW 50000, 'A diocese and a country are needed.', 1;
DECLARE @pa varbinary(512), @ps varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pa OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passStaff', @PasswordEncrypted = @ps OUTPUT;
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag', N'E2E Parish $tag', N'Saint Test', '2000-01-01', '2000-01-01', N'1 Test Street', N'Testville', N'00000', @CountryId, N'0000000000', N'$tag.parish$domain');
DECLARE @ParishId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Role (Name, RoleType, ParishId) VALUES (N'E2E Parish Role $tag', 2, @ParishId);
DECLARE @ParishRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId, N'$($mail.admin)',  @pa, N'E2E', N'Admin',  1,  1, 0, 0, 1),
 (@DioceseId, @ParishId, N'$($mail.staff)',  @ps, N'E2E', N'Staff',  7,  1, 0, 0, 1),
 (@DioceseId, @ParishId, N'$($mail.member)', @ps, N'E2E', N'Member', 10, 1, 0, 0, 1);
SELECT CAST(@ParishId AS varchar(12)) + '|' + CAST(@ParishRoleId AS varchar(12));
"@
    $ids = (Invoke-Sql $setup | Select-Object -Last 1).Split('|')
    $parishId = [int]$ids[0]; $parishRoleId = [int]$ids[1]

    $admin = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $mail.admin; password = $passAdmin } ''
    $adminToken = $admin.Data.token
    $staff = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $mail.staff; password = $passStaff } ''
    $staffToken = $staff.Data.token
    $member = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $mail.member; password = $passStaff } ''
    $memberToken = $member.Data.token
    Add-Case 'E1-00' 'Setup: the three accounts sign in' '200, 200, 200' "$($admin.Status), $($staff.Status), $($member.Status)" ($admin.Status -eq 200 -and $staff.Status -eq 200 -and $member.Status -eq 200)
    #endregion

    #region Access
    $r = Invoke-Api 'GET' 'UserRight' 'GetRightRoles' $null ''
    Add-Case 'E1-01' 'GetRightRoles without a token' '401' "$($r.Status)" ($r.Status -eq 401)

    $r = Invoke-Api 'GET' 'UserRight' 'GetRightRoles' $null $memberToken
    Add-Case 'E1-02' 'GetRightRoles as a member (no right on User Rights)' '403 You do not have permission to perform this action.' "$($r.Status) $($r.Message)" ($r.Status -eq 403)

    $r = Invoke-Api 'GET' 'UserRight' 'GetRightRoles' $null $adminToken
    $roleIds = @($r.Data | ForEach-Object { $_.id })
    Add-Case 'E1-03' 'GetRightRoles as the parish administrator' '200, global roles and the parish role, no diocese role' "$($r.Status) roles=$($roleIds.Count) parishRole=$($roleIds -contains $parishRoleId) bishop=$($roleIds -contains 4)" ($r.Status -eq 200 -and ($roleIds -contains 1) -and ($roleIds -contains 7) -and ($roleIds -contains $parishRoleId) -and -not ($roleIds -contains 4))

    $r = Invoke-Api 'GET' 'UserRight' 'GetRights' $null $adminToken '?roleId=0'
    Add-Case 'E1-04' 'GetRights, invalid role id' '400' "$($r.Status)" ($r.Status -eq 400)

    $r = Invoke-Api 'GET' 'UserRight' 'GetRights' $null $adminToken '?roleId=4'
    Add-Case 'E1-05' 'GetRights, a role the parish cannot edit (Bishop)' '422 The Selected Role Is Not Available In This Parish.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The Selected Role Is Not Available In This Parish.')

    $r = Invoke-Api 'GET' 'UserRight' 'GetRights' $null $adminToken '?roleId=7'
    $families = Get-Right $r.Data 5
    $people = Get-Right $r.Data 4
    $headers = @($r.Data.features | Where-Object { $_.kind -eq 0 }).Count
    Add-Case 'E1-06' 'GetRights of Staff: the tree with the default rights' '200, Families Read/Write from the default, People not grantable, headers present' "$($r.Status) families=$($families.accessRight)/$($families.isParishRight) people=$($people.canGrant) headers=$headers" ($r.Status -eq 200 -and $families.accessRight -eq 1 -and $families.isParishRight -eq $false -and $people.canGrant -eq $false -and $headers -ge 5)

    $r = Invoke-Api 'GET' 'UserRight' 'GetRights' $null $adminToken "?roleId=$parishRoleId"
    $families = Get-Right $r.Data 5
    Add-Case 'E1-07' 'GetRights of the new parish role: no default, every page Deny' '200, Families 0' "$($r.Status) families=$($families.accessRight) name=$($r.Data.roleName)" ($r.Status -eq 200 -and $families.accessRight -eq 0 -and $r.Data.roleName -eq "E2E Parish Role $tag")
    #endregion

    #region Save
    $r = Invoke-Api 'PUT' 'UserRight' 'SaveRights' @{ roleId = 7; rights = @(@{ featureId = 5; accessRight = 2 }) } $memberToken
    Add-Case 'E1-08' 'SaveRights as a member' '403' "$($r.Status)" ($r.Status -eq 403)

    $r = Invoke-Api 'PUT' 'UserRight' 'SaveRights' @{ roleId = 7; rights = @() } $adminToken
    Add-Case 'E1-09' 'SaveRights with no right' '400' "$($r.Status)" ($r.Status -eq 400)

    $r = Invoke-Api 'PUT' 'UserRight' 'SaveRights' @{ roleId = 7; rights = @(@{ featureId = 5; accessRight = 2 }, @{ featureId = 5; accessRight = 1 }) } $adminToken
    Add-Case 'E1-10' 'SaveRights with a feature twice' '400' "$($r.Status)" ($r.Status -eq 400)

    $r = Invoke-Api 'PUT' 'UserRight' 'SaveRights' @{ roleId = 7; rights = @(@{ featureId = 4; accessRight = 2 }) } $adminToken
    Add-Case 'E1-11' 'SaveRights on a group (People)' '422 One Or More Features Are Not Valid For The Parish Menu.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'One Or More Features Are Not Valid For The Parish Menu.')

    $r = Invoke-Api 'PUT' 'UserRight' 'SaveRights' @{ roleId = 4; rights = @(@{ featureId = 5; accessRight = 2 }) } $adminToken
    Add-Case 'E1-12' 'SaveRights for a role the parish cannot edit' '422' "$($r.Status) $($r.Message)" ($r.Status -eq 422)

    $r = Invoke-Api 'PUT' 'UserRight' 'SaveRights' @{ roleId = 1; rights = @(@{ featureId = 16; accessRight = 2 }) } $adminToken
    Add-Case 'E1-13' 'SaveRights: the administrator lowers his own role on User Rights' '409 You Cannot Remove Your Own Access To User Rights.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'You Cannot Remove Your Own Access To User Rights.')

    Invoke-Sql "INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES ($parishId, 7, 16, 1);" | Out-Null
    $r = Invoke-Api 'PUT' 'UserRight' 'SaveRights' @{ roleId = 1; rights = @(@{ featureId = 16; accessRight = 0 }) } $staffToken
    Add-Case 'E1-14' 'SaveRights: staff with the right lowers the Admin role on User Rights' '409 The Admin Role Must Keep Read/Write Access To User Rights.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'The Admin Role Must Keep Read/Write Access To User Rights.')

    $r = Invoke-Api 'PUT' 'UserRight' 'SaveRights' @{ roleId = 7; rights = @(@{ featureId = 5; accessRight = 2 }, @{ featureId = 6; accessRight = 0 }, @{ featureId = 9; accessRight = 1 }) } $adminToken
    Add-Case 'E1-15' 'SaveRights for Staff: Families Read Only, Members Deny, Baptism unchanged' '200 Updated successfully., 2 changed' "$($r.Status) $($r.Message) changed=$($r.Data)" ($r.Status -eq 200 -and $r.Message -eq 'Updated successfully.' -and $r.Data -eq 2)

    $rows = (Invoke-Sql "SELECT CAST(COUNT(*) AS varchar(12)) FROM Parish.ModuleRight WHERE ParishId = $parishId AND RoleId = 7 AND FeatureId IN (5, 6, 9);" | Select-Object -Last 1).Trim()
    Add-Case 'E1-16' 'Only the rights that differ from the default got a parish row' '2 rows (5 and 6; 9 equals the default)' "$rows rows" ($rows -eq '2')

    $r = Invoke-Api 'GET' 'UserRight' 'GetRights' $null $adminToken '?roleId=7'
    $families = Get-Right $r.Data 5; $members = Get-Right $r.Data 6; $baptism = Get-Right $r.Data 9
    Add-Case 'E1-17' 'GetRights after the save: parish rows win over the default' 'Families 2 parish, Members 0 parish, Baptism 1 default' "$($families.accessRight)/$($families.isParishRight) $($members.accessRight)/$($members.isParishRight) $($baptism.accessRight)/$($baptism.isParishRight)" ($families.accessRight -eq 2 -and $families.isParishRight -eq $true -and $members.accessRight -eq 0 -and $members.isParishRight -eq $true -and $baptism.accessRight -eq 1 -and $baptism.isParishRight -eq $false)

    $s = Invoke-Api 'GET' 'Authentication' 'GetSession' $null $staffToken
    $routes = @($s.Data.menu | Where-Object { $_.routePath } | ForEach-Object { $_.routePath })
    $familiesEntry = $s.Data.menu | Where-Object { $_.routePath -eq '/families' }
    Add-Case 'E1-18' 'The staff menu follows the saved rights' 'Families Read Only in the menu, no /members' "families=$($familiesEntry.accessRight) members=$($routes -contains '/members')" ($familiesEntry.accessRight -eq 2 -and -not ($routes -contains '/members'))

    $r = Invoke-Api 'PUT' 'UserRight' 'SaveRights' @{ roleId = 7; rights = @(@{ featureId = 5; accessRight = 2 }) } $adminToken
    Add-Case 'E1-19' 'The same right saved again' '200, 0 changed' "$($r.Status) changed=$($r.Data)" ($r.Status -eq 200 -and $r.Data -eq 0)

    $r = Invoke-Api 'PUT' 'UserRight' 'SaveRights' @{ roleId = $parishRoleId; rights = @(@{ featureId = 5; accessRight = 1 }) } $adminToken
    $t = Invoke-Api 'GET' 'UserRight' 'GetRights' $null $adminToken "?roleId=$parishRoleId"
    $families = Get-Right $t.Data 5
    Add-Case 'E1-20' 'A parish role gets its first right' '200, 1 changed, Families Read/Write parish' "$($r.Status) changed=$($r.Data) families=$($families.accessRight)/$($families.isParishRight)" ($r.Status -eq 200 -and $r.Data -eq 1 -and $families.accessRight -eq 1 -and $families.isParishRight -eq $true)

    $other = (Invoke-Sql "SELECT CAST(COUNT(*) AS varchar(12)) FROM Parish.ModuleRight WHERE ParishId IS NULL AND RoleId = 7 AND FeatureId IN (5, 6) AND AccessRight <> 1;" | Select-Object -Last 1).Trim()
    Add-Case 'E1-21' 'The default rows were not changed by the parish saves' '0' $other ($other -eq '0')
    #endregion

    #region Data Acquisition: access
    $r = Invoke-Api 'GET' 'SupportData' 'GetSupportData' $null '' '?supportDataId=3'
    Add-Case 'E1-30' 'GetSupportData without a token' '401' "$($r.Status)" ($r.Status -eq 401)

    $r = Invoke-Api 'GET' 'SupportData' 'GetSupportData' $null $memberToken '?supportDataId=3'
    Add-Case 'E1-31' 'GetSupportData as a member (no right on Data Acquisition)' '403' "$($r.Status)" ($r.Status -eq 403)

    $r = Invoke-Api 'GET' 'SupportData' 'GetSupportData' $null $adminToken '?supportDataId=8'
    Add-Case 'E1-32' 'GetSupportData with an unknown node' '400' "$($r.Status)" ($r.Status -eq 400)

    Invoke-Sql "INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES ($parishId, 7, 66, 2);" | Out-Null
    $r = Invoke-Api 'GET' 'SupportData' 'GetSupportData' $null $staffToken '?supportDataId=2'
    $w = Invoke-Api 'POST' 'SupportData' 'SaveSupportData' @{ supportDataId = 5; name = 'Teacher' } $staffToken
    Add-Case 'E1-33' 'Staff with Read Only on Data Acquisition: may read, may not write' '200, 403' "$($r.Status), $($w.Status)" ($r.Status -eq 200 -and $w.Status -eq 403)
    #endregion

    #region Data Acquisition: lists
    $r = Invoke-Api 'GET' 'SupportData' 'GetSupportData' $null $adminToken '?supportDataId=2&pageSize=50'
    $adminRole = $r.Data.items | Where-Object { $_.id -eq 1 }
    $ownRole = $r.Data.items | Where-Object { $_.id -eq $parishRoleId }
    Add-Case 'E1-34' 'User Role list: the global roles are system rows and the parish role is not' 'Admin system + in use, parish role not system' "$($r.Status) admin=$($adminRole.isSystem)/$($adminRole.inUse) own=$($ownRole.isSystem)/$($ownRole.inUse) total=$($r.Data.totalCount)" ($r.Status -eq 200 -and $adminRole.isSystem -eq $true -and $adminRole.inUse -eq $true -and $ownRole.isSystem -eq $false -and $r.Data.totalCount -ge 10)

    $r = Invoke-Api 'GET' 'SupportData' 'GetStudyLevelOptions' $null $adminToken
    Add-Case 'E1-35' 'Study level options of a new parish' '200, none' "$($r.Status) count=$(@($r.Data).Count)" ($r.Status -eq 200 -and @($r.Data).Count -eq 0)
    #endregion

    #region Data Acquisition: add
    $r = Invoke-Api 'POST' 'SupportData' 'SaveSupportData' @{ supportDataId = 3; name = '' } $adminToken
    Add-Case 'E1-36' 'Add a study level without a name' '400' "$($r.Status)" ($r.Status -eq 400)

    $r = Invoke-Api 'POST' 'SupportData' 'SaveSupportData' @{ supportDataId = 2; name = ('r' * 51) } $adminToken
    Add-Case 'E1-37' 'Add a role with a 51-character name' '400' "$($r.Status)" ($r.Status -eq 400)

    $r = Invoke-Api 'POST' 'SupportData' 'SaveSupportData' @{ supportDataId = 3; name = "Primary $tag" } $adminToken
    $studyLevelId = [int]$r.Data
    Add-Case 'E1-38' 'Add a study level' '201 Saved successfully., new id' "$($r.Status) $($r.Message) id=$studyLevelId" ($r.Status -eq 201 -and $r.Message -eq 'Saved successfully.' -and $studyLevelId -gt 0)

    $r = Invoke-Api 'POST' 'SupportData' 'SaveSupportData' @{ supportDataId = 3; name = "primary $tag" } $adminToken
    Add-Case 'E1-39' 'Add the same study level again (case-insensitive)' '409 A Record With This Name Already Exists In This List.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'A Record With This Name Already Exists In This List.')

    $r = Invoke-Api 'POST' 'SupportData' 'SaveSupportData' @{ supportDataId = 4; name = 'Grade 1' } $adminToken
    Add-Case 'E1-40' 'Add a program without a study level' '400' "$($r.Status)" ($r.Status -eq 400)

    $r = Invoke-Api 'POST' 'SupportData' 'SaveSupportData' @{ supportDataId = 4; name = 'Grade 1'; studyLevelId = 999999999 } $adminToken
    Add-Case 'E1-41' 'Add a program with a study level that is not of the parish' '422 The Selected Study Level Is Not Valid.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The Selected Study Level Is Not Valid.')

    $r = Invoke-Api 'POST' 'SupportData' 'SaveSupportData' @{ supportDataId = 4; name = 'Grade 1'; studyLevelId = $studyLevelId } $adminToken
    $programId = [int]$r.Data
    Add-Case 'E1-42' 'Add a program' '201' "$($r.Status) id=$programId" ($r.Status -eq 201 -and $programId -gt 0)

    $r = Invoke-Api 'POST' 'SupportData' 'SaveSupportData' @{ supportDataId = 2; name = 'Admin' } $adminToken
    Add-Case 'E1-43' 'Add a parish role named like a global role' '409' "$($r.Status) $($r.Message)" ($r.Status -eq 409)

    $r = Invoke-Api 'POST' 'SupportData' 'SaveSupportData' @{ supportDataId = 2; name = "E2E Catechist $tag" } $adminToken
    $newRoleId = [int]$r.Data
    $roles = Invoke-Api 'GET' 'UserRight' 'GetRightRoles' $null $adminToken
    Add-Case 'E1-44' 'Add a parish role: it appears in User Rights' '201, role listed' "$($r.Status) id=$newRoleId listed=$(@($roles.Data | ForEach-Object { $_.id }) -contains $newRoleId)" ($r.Status -eq 201 -and $newRoleId -gt 0 -and (@($roles.Data | ForEach-Object { $_.id }) -contains $newRoleId))

    foreach ($pair in @(@(1, 'Hymns'), @(5, 'Teacher'), @(6, 'Parish Life'), @(7, 'Youth'))) {
        $x = Invoke-Api 'POST' 'SupportData' 'SaveSupportData' @{ supportDataId = $pair[0]; name = $pair[1] } $adminToken
        if ($x.Status -ne 201) { $otherNodesOk = $false } elseif ($null -eq $otherNodesOk) { $otherNodesOk = $true }
    }
    Add-Case 'E1-45' 'Add a song category, an occupation, a post category and a post tag' '201 each' "ok=$otherNodesOk" ($otherNodesOk -eq $true)
    #endregion

    #region Data Acquisition: read, update
    $r = Invoke-Api 'GET' 'SupportData' 'GetSupportDataById' $null $adminToken "?supportDataId=4&id=$programId"
    Add-Case 'E1-46' 'Get a program by id: name and study level' "Grade 1 / Primary $tag" "$($r.Status) $($r.Data.name) / $($r.Data.studyLevelName)" ($r.Status -eq 200 -and $r.Data.name -eq 'Grade 1' -and $r.Data.studyLevelId -eq $studyLevelId -and $r.Data.studyLevelName -eq "Primary $tag")

    $r = Invoke-Api 'GET' 'SupportData' 'GetSupportDataById' $null $adminToken '?supportDataId=3&id=999999999'
    Add-Case 'E1-47' 'Get a study level that is not of the parish' '404 No record found.' "$($r.Status) $($r.Message)" ($r.Status -eq 404 -and $r.Message -eq 'No record found.')

    $r = Invoke-Api 'GET' 'SupportData' 'GetSupportData' $null $adminToken "?supportDataId=4&studyLevelId=$studyLevelId&search=gra&sortBy=studyLevel"
    $first = @($r.Data.items) | Select-Object -First 1
    Add-Case 'E1-48' 'Program list filtered by study level, searched and sorted by study level' '200, 1 row Grade 1' "$($r.Status) total=$($r.Data.totalCount) first=$($first.name)" ($r.Status -eq 200 -and $r.Data.totalCount -eq 1 -and $first.name -eq 'Grade 1')

    $r = Invoke-Api 'GET' 'SupportData' 'GetSupportData' $null $adminToken '?supportDataId=3'
    $level = $r.Data.items | Where-Object { $_.id -eq $studyLevelId }
    Add-Case 'E1-49' 'Study level list: the level with a program is in use' 'inUse true' "$($r.Status) inUse=$($level.inUse)" ($r.Status -eq 200 -and $level.inUse -eq $true)

    $r = Invoke-Api 'PUT' 'SupportData' 'UpdateSupportData' @{ supportDataId = 2; id = 1; name = 'Administrator' } $adminToken
    Add-Case 'E1-50' 'Rename a global role' '403 A System Role Is Read Only And Cannot Be Renamed Or Deleted.' "$($r.Status) $($r.Message)" ($r.Status -eq 403 -and $r.Message -eq 'A System Role Is Read Only And Cannot Be Renamed Or Deleted.')

    $r = Invoke-Api 'PUT' 'SupportData' 'UpdateSupportData' @{ supportDataId = 3; id = 999999999; name = 'x' } $adminToken
    Add-Case 'E1-51' 'Rename a study level that is not of the parish' '404' "$($r.Status)" ($r.Status -eq 404)

    $r = Invoke-Api 'PUT' 'SupportData' 'UpdateSupportData' @{ supportDataId = 3; id = $studyLevelId; name = "Elementary $tag" } $adminToken
    $g = Invoke-Api 'GET' 'SupportData' 'GetSupportDataById' $null $adminToken "?supportDataId=3&id=$studyLevelId"
    Add-Case 'E1-52' 'Rename a study level' '200 Updated successfully., new name stored' "$($r.Status) $($r.Message) name=$($g.Data.name)" ($r.Status -eq 200 -and $r.Message -eq 'Updated successfully.' -and $g.Data.name -eq "Elementary $tag")

    $r = Invoke-Api 'PUT' 'SupportData' 'UpdateSupportData' @{ supportDataId = 4; id = $programId; name = 'Grade 1'; studyLevelId = 999999999 } $adminToken
    Add-Case 'E1-53' 'Move a program to a study level that is not of the parish' '422' "$($r.Status)" ($r.Status -eq 422)
    #endregion

    #region Data Acquisition: delete
    $r = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' $null $adminToken '?supportDataId=2&id=1'
    Add-Case 'E1-54' 'Delete a global role' '403' "$($r.Status)" ($r.Status -eq 403)

    $r = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' $null $adminToken "?supportDataId=2&id=$parishRoleId"
    Add-Case 'E1-55' 'Delete a parish role that has a right (E1-20)' '409 This Role Is In Use And Cannot Be Deleted.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'This Role Is In Use And Cannot Be Deleted.')

    $r = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' $null $adminToken "?supportDataId=3&id=$studyLevelId"
    Add-Case 'E1-56' 'Delete a study level that has a program' '409 This Record Is In Use And Cannot Be Deleted.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'This Record Is In Use And Cannot Be Deleted.')

    $r = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' $null $adminToken "?supportDataId=4&id=$programId"
    $s = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' $null $adminToken "?supportDataId=3&id=$studyLevelId"
    Add-Case 'E1-57' 'Delete the program, then the study level' '200 Deleted successfully., 200' "$($r.Status) $($r.Message), $($s.Status)" ($r.Status -eq 200 -and $r.Message -eq 'Deleted successfully.' -and $s.Status -eq 200)

    $r = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' $null $adminToken "?supportDataId=3&id=$studyLevelId"
    Add-Case 'E1-58' 'Delete the same study level again' '404' "$($r.Status)" ($r.Status -eq 404)

    $r = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' $null $adminToken "?supportDataId=2&id=$newRoleId"
    $left = (Invoke-Sql "SELECT CAST(IsDeleted AS varchar(1)) FROM dbo.Role WHERE Id = $newRoleId;" | Select-Object -Last 1).Trim()
    Add-Case 'E1-59' 'Delete the new parish role: soft deleted' '200, IsDeleted 1' "$($r.Status) isDeleted=$left" ($r.Status -eq 200 -and $left -eq '1')
    #endregion

    #region General Settings: access and read
    $r = Invoke-Api 'GET' 'ParishSetting' 'GetSetting' $null ''
    Add-Case 'E1-60' 'GetSetting without a token' '401' "$($r.Status)" ($r.Status -eq 401)

    $r = Invoke-Api 'GET' 'ParishSetting' 'GetSetting' $null $memberToken
    Add-Case 'E1-61' 'GetSetting as a member (no right on General Settings)' '403' "$($r.Status)" ($r.Status -eq 403)

    $r = Invoke-Api 'GET' 'ParishSetting' 'GetSetting' $null $adminToken
    Add-Case 'E1-62' 'GetSetting of a new parish: automatic ids, no prefix, no banner' '200, automatic, null prefixes, 0 banners, parish name' "$($r.Status) auto=$($r.Data.setting.isAutomaticCode) family=$($r.Data.setting.familyCodePrefix) banners=$(@($r.Data.banners).Count) name=$($r.Data.setting.parishName)" ($r.Status -eq 200 -and $r.Data.setting.isAutomaticCode -eq $true -and $null -eq $r.Data.setting.familyCodePrefix -and @($r.Data.banners).Count -eq 0 -and $r.Data.setting.parishName -eq "E2E Parish $tag")
    #endregion

    #region General Settings: save
    $prefixes = @{ familyCodePrefix = 'E2E/FC/'; memberCodePrefix = 'E2E/MC/'; staffCodePrefix = 'E2E/SC/'; baptismCodePrefix = 'BAP'; eucharistCodePrefix = 'EUC'; confirmationCodePrefix = 'CF'; matrimonyCodePrefix = 'MA'; anointingCodePrefix = 'AOS'; bereavementCodePrefix = 'BER' }

    # Since script 892 (2026-12-11) every prefix is optional and the registration switch is saved on New Registrations (Registration/SetRegistrationLink),
    # not by SaveSetting, which keeps it.
    $r = Invoke-Api 'PUT' 'ParishSetting' 'SaveSetting' @{ isAutomaticCode = $true } $adminToken
    $g = Invoke-Api 'GET' 'ParishSetting' 'GetSetting' $null $adminToken
    Add-Case 'E1-63' 'SaveSetting: automatic ids without the prefixes (every prefix optional, script 892)' '200, automatic, null prefixes' "$($r.Status) auto=$($g.Data.setting.isAutomaticCode) family=$($g.Data.setting.familyCodePrefix)" ($r.Status -eq 200 -and $g.Data.setting.isAutomaticCode -eq $true -and $null -eq $g.Data.setting.familyCodePrefix)

    $tooLong = $prefixes.Clone(); $tooLong['staffCodePrefix'] = 's' * 16
    $r = Invoke-Api 'PUT' 'ParishSetting' 'SaveSetting' ($tooLong + @{ isAutomaticCode = $true }) $adminToken
    Add-Case 'E1-64' 'SaveSetting: a 16-character id prefix' '400' "$($r.Status)" ($r.Status -eq 400)

    $r = Invoke-Api 'PUT' 'ParishSetting' 'SaveSetting' ($prefixes + @{ isAutomaticCode = $true }) $adminToken
    $l = Invoke-Api 'PUT' 'Registration' 'SetRegistrationLink' @{ isOpen = $true } $adminToken
    $g = Invoke-Api 'GET' 'ParishSetting' 'GetSetting' $null $adminToken
    $flag = (Invoke-Sql "SELECT CAST(IsMemberRegistrationEnabled AS varchar(1)) FROM dbo.Parish WHERE Id = $parishId;" | Select-Object -Last 1).Trim()
    Add-Case 'E1-65' 'SaveSetting with every prefix, then SetRegistrationLink on' '200 Updated successfully. twice, stored, dbo.Parish flag 1' "$($r.Status) $($r.Message), $($l.Status) $($l.Message) family=$($g.Data.setting.familyCodePrefix) ber=$($g.Data.setting.bereavementCodePrefix) flag=$flag" ($r.Status -eq 200 -and $r.Message -eq 'Updated successfully.' -and $l.Status -eq 200 -and $l.Message -eq 'Updated successfully.' -and $g.Data.setting.familyCodePrefix -eq 'E2E/FC/' -and $g.Data.setting.bereavementCodePrefix -eq 'BER' -and $flag -eq '1')

    $r = Invoke-Api 'PUT' 'ParishSetting' 'SaveSetting' @{ isAutomaticCode = $false } $adminToken
    $g = Invoke-Api 'GET' 'ParishSetting' 'GetSetting' $null $adminToken
    $kept = (Invoke-Sql "SELECT CAST(IsMemberRegistrationEnabled AS varchar(1)) FROM dbo.Parish WHERE Id = $parishId;" | Select-Object -Last 1).Trim()
    $l = Invoke-Api 'PUT' 'Registration' 'SetRegistrationLink' @{ isOpen = $false } $adminToken
    $flag = (Invoke-Sql "SELECT CAST(IsMemberRegistrationEnabled AS varchar(1)) FROM dbo.Parish WHERE Id = $parishId;" | Select-Object -Last 1).Trim()
    $missing = Invoke-Api 'PUT' 'Registration' 'SetRegistrationLink' @{ } $adminToken
    Add-Case 'E1-66' 'SaveSetting manual ids clear the prefixes and keep the link; SetRegistrationLink off; no value refused' '200 manual null prefixes kept 1, 200 flag 0, 400' "$($r.Status) auto=$($g.Data.setting.isAutomaticCode) family=$($g.Data.setting.familyCodePrefix) kept=$kept, $($l.Status) flag=$flag, $($missing.Status)" ($r.Status -eq 200 -and $g.Data.setting.isAutomaticCode -eq $false -and $null -eq $g.Data.setting.familyCodePrefix -and $kept -eq '1' -and $l.Status -eq 200 -and $flag -eq '0' -and $missing.Status -eq 400)

    Invoke-Sql "INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES ($parishId, 7, 65, 2);" | Out-Null
    $r = Invoke-Api 'GET' 'ParishSetting' 'GetSetting' $null $staffToken
    $w = Invoke-Api 'PUT' 'ParishSetting' 'SaveSetting' @{ isAutomaticCode = $false } $staffToken
    Add-Case 'E1-67' 'Staff with Read Only on General Settings: may read, may not save' '200, 403' "$($r.Status), $($w.Status)" ($r.Status -eq 200 -and $w.Status -eq 403)
    #endregion

    #region General Settings: banners
    $settings = Get-Content (Join-Path $project 'appsettings.Development.json') -Raw | ConvertFrom-Json
    $bannerFolder = Join-Path $settings.ApplicationFilePath.Doc_BasePath 'Parishes\Banners'
    $filesBefore = @(Get-ChildItem $bannerFolder -File -ErrorAction SilentlyContinue).Count
    [byte[]]$png = @(0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A) + (1..64 | ForEach-Object { [byte]($_ % 256) })

    $r = Invoke-Api 'POST' 'ParishSetting' 'SaveBanner' $null $adminToken
    Add-Case 'E1-68' 'SaveBanner without a file' '400' "$($r.Status)" ($r.Status -eq 400)

    $r = Invoke-Upload 'ParishSetting' 'SaveBanner' 'image' 'banner.png' ([Text.Encoding]::ASCII.GetBytes('<script>alert(1)</script>')) $adminToken
    Add-Case 'E1-69' 'SaveBanner with a text file named .png' '400' "$($r.Status)" ($r.Status -eq 400)

    $r = Invoke-Upload 'ParishSetting' 'SaveBanner' 'image' 'E2E Banner.png' $png $staffToken
    Add-Case 'E1-70' 'SaveBanner as staff with Read Only' '403' "$($r.Status)" ($r.Status -eq 403)

    $r = Invoke-Upload 'ParishSetting' 'SaveBanner' 'image' 'E2E Banner.png' $png $adminToken
    $bannerId = [int]$r.Data
    $g = Invoke-Api 'GET' 'ParishSetting' 'GetSetting' $null $adminToken
    $first = @($g.Data.banners) | Select-Object -First 1
    $filesAfter = @(Get-ChildItem $bannerFolder -File -ErrorAction SilentlyContinue).Count
    Add-Case 'E1-71' 'SaveBanner with a PNG: listed with its uploaded name, stored under the service folder' '201 Saved successfully., 1 banner, 1 more file' "$($r.Status) $($r.Message) id=$bannerId listed=$($first.originalFileName)/$($first.sortOrder) files=+$($filesAfter - $filesBefore)" ($r.Status -eq 201 -and $r.Message -eq 'Saved successfully.' -and $bannerId -gt 0 -and $first.id -eq $bannerId -and $first.originalFileName -eq 'E2E Banner.png' -and $first.sortOrder -eq 1 -and ($filesAfter - $filesBefore) -eq 1)

    $d = Invoke-Download 'ParishSetting' 'GetBanner' "?id=$bannerId" $adminToken
    Add-Case 'E1-72' 'GetBanner: the image itself with its media type' '200 image/png, same bytes' "$($d.Status) $($d.ContentType) bytes=$($d.Bytes.Length)" ($d.Status -eq 200 -and $d.ContentType -eq 'image/png' -and $d.Bytes.Length -eq $png.Length -and [Linq.Enumerable]::SequenceEqual([byte[]]$d.Bytes, $png))

    $d = Invoke-Download 'ParishSetting' 'GetBanner' '?id=999999999' $adminToken
    Add-Case 'E1-73' 'GetBanner of another parish' '404' "$($d.Status)" ($d.Status -eq 404)

    $created = @()
    foreach ($i in 2..10) { $x = Invoke-Upload 'ParishSetting' 'SaveBanner' 'image' "banner$i.jpg" (@(0xFF, 0xD8, 0xFF, 0xE0) + $png[8..40]) $adminToken; $created += $x.Status }
    $r = Invoke-Upload 'ParishSetting' 'SaveBanner' 'image' 'banner11.png' $png $adminToken
    $g = Invoke-Api 'GET' 'ParishSetting' 'GetSetting' $null $adminToken
    Add-Case 'E1-74' 'Nine more banners then an eleventh' '201 x 9, then 409 The Parish Already Has The Maximum Of 10 Banner Images.; 10 listed' "created=$($created -join ',') then $($r.Status) $($r.Message) listed=$(@($g.Data.banners).Count)" ((@($created | Where-Object { $_ -ne 201 }).Count -eq 0) -and $r.Status -eq 409 -and $r.Message -eq 'The Parish Already Has The Maximum Of 10 Banner Images.' -and @($g.Data.banners).Count -eq 10)

    $r = Invoke-Api 'DELETE' 'ParishSetting' 'DeleteBanner' $null $staffToken "?id=$bannerId"
    Add-Case 'E1-75' 'DeleteBanner as staff with Read Only' '403' "$($r.Status)" ($r.Status -eq 403)

    $before = @(Get-ChildItem $bannerFolder -File).Count
    $r = Invoke-Api 'DELETE' 'ParishSetting' 'DeleteBanner' $null $adminToken "?id=$bannerId"
    $d = Invoke-Download 'ParishSetting' 'GetBanner' "?id=$bannerId" $adminToken
    $after = @(Get-ChildItem $bannerFolder -File).Count
    Add-Case 'E1-76' 'DeleteBanner: the row and the file go' '200 Deleted successfully., then 404, 1 file fewer' "$($r.Status) $($r.Message) then $($d.Status) files=$($after - $before)" ($r.Status -eq 200 -and $r.Message -eq 'Deleted successfully.' -and $d.Status -eq 404 -and ($after - $before) -eq -1)

    $r = Invoke-Api 'DELETE' 'ParishSetting' 'DeleteBanner' $null $adminToken "?id=$bannerId"
    Add-Case 'E1-77' 'DeleteBanner of the same banner again' '404' "$($r.Status)" ($r.Status -eq 404)
    #endregion

    #region My Profile
    $photoFolder = Join-Path $settings.ApplicationFilePath.Doc_BasePath 'Users\Photos'
    $r = Invoke-Api 'GET' 'Profile' 'GetProfile' $null ''
    Add-Case 'E1-80' 'GetProfile without a token' '401' "$($r.Status)" ($r.Status -eq 401)

    $r = Invoke-Api 'GET' 'Profile' 'GetProfile' $null $memberToken
    Add-Case 'E1-81' 'GetProfile as a member (no menu right needed): the account with empty contact details' '200, name, e-mail, role Member, no photo' "$($r.Status) $($r.Data.firstName) $($r.Data.lastName) $($r.Data.email) role=$($r.Data.roleName) photo=$($r.Data.hasPhoto) mobile=$($r.Data.mobile)" ($r.Status -eq 200 -and $r.Data.firstName -eq 'E2E' -and $r.Data.email -eq $mail.member -and $r.Data.roleName -eq 'Member' -and $r.Data.hasPhoto -eq $false -and $null -eq $r.Data.mobile -and $r.Data.parishName -eq "E2E Parish $tag")

    $o = Invoke-Api 'GET' 'Profile' 'GetProfileOptions' $null $memberToken
    $us = $o.Data.countries | Where-Object { $_.countryId -eq 1 }
    $usState = $o.Data.states | Where-Object { $_.countryId -eq 1 } | Select-Object -First 1
    $otherState = $o.Data.states | Where-Object { $_.countryId -ne 1 } | Select-Object -First 1
    Add-Case 'E1-82' 'GetProfileOptions: the countries with HasStates and the states with their country' '200, 200+ countries, United States has states' "$($o.Status) countries=$(@($o.Data.countries).Count) usHasStates=$($us.hasStates) usState=$($usState.stateName) other=$($otherState.stateName)/$($otherState.countryId)" ($o.Status -eq 200 -and @($o.Data.countries).Count -ge 200 -and $us.hasStates -eq $true -and $null -ne $usState -and $null -ne $otherState)

    $contact = @{ mobile = '(555) 123-4567'; mailingAddressLine1 = '1 Main St'; mailingCity = 'Springfield'; mailingCountryId = 1; mailingStateId = $usState.stateId; mailingZipCode = '12345'; isPhysicalSameAsMailing = $true }

    $r = Invoke-Api 'PUT' 'Profile' 'UpdateContact' @{ mobile = ''; mailingAddressLine1 = ''; mailingCity = ''; mailingCountryId = 0; mailingZipCode = ''; isPhysicalSameAsMailing = $true } $memberToken
    Add-Case 'E1-83' 'UpdateContact with the required fields empty' '400' "$($r.Status)" ($r.Status -eq 400)

    $noState = $contact.Clone(); $noState.Remove('mailingStateId')
    $r = Invoke-Api 'PUT' 'Profile' 'UpdateContact' $noState $memberToken
    Add-Case 'E1-84' 'UpdateContact: United States without a state' '422 State Is Required For The Selected Country.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'State Is Required For The Selected Country.')

    $wrongState = $contact.Clone(); $wrongState['mailingStateId'] = $otherState.stateId
    $r = Invoke-Api 'PUT' 'Profile' 'UpdateContact' $wrongState $memberToken
    Add-Case 'E1-85' 'UpdateContact: a state of another country' '422 The Selected State Does Not Belong To The Country.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The Selected State Does Not Belong To The Country.')

    $r = Invoke-Api 'PUT' 'Profile' 'UpdateContact' $contact $memberToken
    $g = Invoke-Api 'GET' 'Profile' 'GetProfile' $null $memberToken
    Add-Case 'E1-86' 'UpdateContact: mailing address with the physical the same' '200 Updated successfully., stored, physical copied, state name' "$($r.Status) $($r.Message) mobile=$($g.Data.mobile) state=$($g.Data.mailingStateName) physical=$($g.Data.physicalCity)/$($g.Data.isPhysicalSameAsMailing)" ($r.Status -eq 200 -and $r.Message -eq 'Updated successfully.' -and $g.Data.mobile -eq '(555) 123-4567' -and $g.Data.mailingStateName -eq $usState.stateName -and $g.Data.physicalCity -eq 'Springfield' -and $g.Data.isPhysicalSameAsMailing -eq $true)

    $different = $contact.Clone(); $different['isPhysicalSameAsMailing'] = $false; $different['physicalAddressLine1'] = '2 Side St'; $different['physicalCity'] = 'Shelbyville'; $different['physicalCountryId'] = $otherState.countryId; $different['physicalStateId'] = $otherState.stateId; $different['physicalZipCode'] = 'A1B 2C3'
    $r = Invoke-Api 'PUT' 'Profile' 'UpdateContact' $different $memberToken
    $g = Invoke-Api 'GET' 'Profile' 'GetProfile' $null $memberToken
    Add-Case 'E1-87' 'UpdateContact: a different physical address in another country' '200, physical stored with its state name' "$($r.Status) physical=$($g.Data.physicalCity)/$($g.Data.physicalStateName)/$($g.Data.physicalCountryName) same=$($g.Data.isPhysicalSameAsMailing)" ($r.Status -eq 200 -and $g.Data.physicalCity -eq 'Shelbyville' -and $g.Data.physicalStateName -eq $otherState.stateName -and $g.Data.isPhysicalSameAsMailing -eq $false)

    $r = Invoke-Upload 'Profile' 'UploadPhoto' 'photo' 'me.png' ([Text.Encoding]::ASCII.GetBytes('<script>alert(1)</script>')) $memberToken
    Add-Case 'E1-88' 'UploadPhoto with a text file named .png' '400' "$($r.Status)" ($r.Status -eq 400)

    $photosBefore = @(Get-ChildItem $photoFolder -File -ErrorAction SilentlyContinue).Count
    $r = Invoke-Upload 'Profile' 'UploadPhoto' 'photo' 'Me.PNG' $png $memberToken
    $g = Invoke-Api 'GET' 'Profile' 'GetProfile' $null $memberToken
    $photosAfter = @(Get-ChildItem $photoFolder -File -ErrorAction SilentlyContinue).Count
    Add-Case 'E1-89' 'UploadPhoto with a PNG: stored under the service folder' '200 Updated successfully., hasPhoto, 1 more file' "$($r.Status) $($r.Message) hasPhoto=$($g.Data.hasPhoto) files=+$($photosAfter - $photosBefore)" ($r.Status -eq 200 -and $r.Message -eq 'Updated successfully.' -and $g.Data.hasPhoto -eq $true -and ($photosAfter - $photosBefore) -eq 1)

    $d = Invoke-Download 'Profile' 'GetPhoto' '' $memberToken
    Add-Case 'E1-90' 'GetPhoto: the image itself' '200 image/png, same bytes' "$($d.Status) $($d.ContentType) bytes=$($d.Bytes.Length)" ($d.Status -eq 200 -and $d.ContentType -eq 'image/png' -and [Linq.Enumerable]::SequenceEqual([byte[]]$d.Bytes, $png))

    $r = Invoke-Upload 'Profile' 'UploadPhoto' 'photo' 'me.jpg' (@(0xFF, 0xD8, 0xFF, 0xE0) + $png[8..40]) $memberToken
    $d = Invoke-Download 'Profile' 'GetPhoto' '' $memberToken
    $photosReplaced = @(Get-ChildItem $photoFolder -File -ErrorAction SilentlyContinue).Count
    Add-Case 'E1-91' 'UploadPhoto again: the previous file is replaced' '200, image/jpeg, same file count' "$($r.Status) $($d.ContentType) files=$($photosReplaced - $photosAfter)" ($r.Status -eq 200 -and $d.ContentType -eq 'image/jpeg' -and ($photosReplaced - $photosAfter) -eq 0)

    $r = Invoke-Api 'DELETE' 'Profile' 'RemovePhoto' $null $memberToken
    $d = Invoke-Download 'Profile' 'GetPhoto' '' $memberToken
    $g = Invoke-Api 'GET' 'Profile' 'GetProfile' $null $memberToken
    $photosRemoved = @(Get-ChildItem $photoFolder -File -ErrorAction SilentlyContinue).Count
    Add-Case 'E1-92' 'RemovePhoto: the row and the file go' '200 Deleted successfully., then 404, no photo, 1 file fewer' "$($r.Status) $($r.Message) then $($d.Status) hasPhoto=$($g.Data.hasPhoto) files=$($photosRemoved - $photosReplaced)" ($r.Status -eq 200 -and $r.Message -eq 'Deleted successfully.' -and $d.Status -eq 404 -and $g.Data.hasPhoto -eq $false -and ($photosRemoved - $photosReplaced) -eq -1)

    $r = Invoke-Api 'DELETE' 'Profile' 'RemovePhoto' $null $memberToken
    Add-Case 'E1-93' 'RemovePhoto without a photo' '404' "$($r.Status)" ($r.Status -eq 404)
    #endregion
}
finally
{
    #region Cleanup
    # The banner files of the test parish are removed from the service folder before their rows go.
    $settings = Get-Content (Join-Path $project 'appsettings.Development.json') -Raw | ConvertFrom-Json
    $bannerFolder = Join-Path $settings.ApplicationFilePath.Doc_BasePath 'Parishes\Banners'
    $stored = @(Invoke-Sql "SELECT b.StoredFileName FROM Parish.BannerImage AS b INNER JOIN dbo.Parish AS p ON p.Id = b.ParishId WHERE p.Code = N'$tag';" | Where-Object { $_ -and $_.Trim() })
    foreach ($name in $stored) { Remove-Item (Join-Path $bannerFolder $name.Trim()) -Force -ErrorAction SilentlyContinue }
    $photoFolder = Join-Path $settings.ApplicationFilePath.Doc_BasePath 'Users\Photos'
    $photos = @(Invoke-Sql "SELECT up.PhotoFileName FROM Parish.UserProfile AS up INNER JOIN dbo.UserDetails AS u ON u.Id = up.UserId WHERE u.Email LIKE N'$tag.%$domain' AND up.PhotoFileName IS NOT NULL;" | Where-Object { $_ -and $_.Trim() })
    foreach ($name in $photos) { Remove-Item (Join-Path $photoFolder $name.Trim()) -Force -ErrorAction SilentlyContinue }
    $cleanup = @"
DELETE up FROM Parish.UserProfile AS up INNER JOIN dbo.UserDetails AS u ON u.Id = up.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE b FROM Parish.BannerImage AS b INNER JOIN dbo.Parish AS p ON p.Id = b.ParishId WHERE p.Code = N'$tag';
DELETE s FROM Parish.ParishSetting AS s INNER JOIN dbo.Parish AS p ON p.Id = s.ParishId WHERE p.Code = N'$tag';
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.Code = N'$tag';
DELETE x FROM Parish.Program AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.Code = N'$tag';
DELETE x FROM Parish.StudyLevel AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.Code = N'$tag';
DELETE x FROM Parish.SongCategory AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.Code = N'$tag';
DELETE x FROM Parish.Occupation AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.Code = N'$tag';
DELETE x FROM Parish.PostCategory AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.Code = N'$tag';
DELETE x FROM Parish.PostTag AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.Code = N'$tag';
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE r FROM dbo.Role AS r INNER JOIN dbo.Parish AS p ON p.Id = r.ParishId WHERE p.Code = N'$tag';
DELETE FROM dbo.Parish WHERE Code = N'$tag';
SELECT CAST((SELECT COUNT(*) FROM dbo.Parish WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain') + (SELECT COUNT(*) FROM dbo.Role WHERE Name IN (N'E2E Parish Role $tag', N'E2E Catechist $tag')) AS varchar(12));
"@
    $left = (Invoke-Sql $cleanup | Select-Object -Last 1).Trim()
    Add-Case 'E1-99' 'Cleanup: the test parish, role, rights and accounts are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
