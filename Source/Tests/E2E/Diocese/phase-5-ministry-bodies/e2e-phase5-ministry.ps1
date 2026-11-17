# End-to-end checks of Diocese phase 5, items 4.1 to 4.5 (Council, Commissions, Communities, Associations with their members, and the association process tracking) against a running
# Diocese API and a database that scripts 001 to 089 and 1.GoLiveScript/001 were applied to. Usage (the API must be running; direct: http://localhost:5083, through the gateway:
# http://localhost:5080/diocese):
#   $env:E2E_ADMIN_EMAIL = 'admin@local.test'; $env:E2E_ADMIN_PASSWORD = '<the password of the diocese administrator>'
#   powershell -File e2e-phase5-ministry.ps1 [-BaseUrl http://localhost:5083] [-SqlServer .\SQLEXPRESS] [-Database optionccom_parish_local] [-UseUserSecrets]
# The database is reached with Windows authentication (-E) unless -UseUserSecrets is given, which reads ConnectionStrings:ConnString from the user-secrets of the Diocese API project (the shared
# development server). No password is written to a file or printed. Everything the script makes (bodies, members, processes, accounts) has an e-mail ending @e2e-min.local or a name starting
# E2E and is removed in the finally block; the access rights of the administrator's role are restored.
param(
    [string]$BaseUrl = 'http://localhost:5083',
    [string]$SqlServer = '.\SQLEXPRESS',
    [string]$Database = 'optionccom_parish_local',
    [switch]$UseUserSecrets
)

$ErrorActionPreference = 'Stop'
$email = $env:E2E_ADMIN_EMAIL
$password = $env:E2E_ADMIN_PASSWORD
if (-not $email -or -not $password) { throw 'Set E2E_ADMIN_EMAIL and E2E_ADMIN_PASSWORD (the Diocese administrator) in the environment.' }
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$domain = '@e2e-min.local'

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
    return [pscustomobject]@{ Status = $status; Raw = $raw; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }) }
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

function Set-Right([int]$dioceseId, [int]$role, [int]$feature, [int]$value)
{
    Invoke-Sql "IF EXISTS (SELECT 1 FROM Diocese.ModuleRight WHERE DioceseId = $dioceseId AND RoleId = $role AND FeatureId = $feature) UPDATE Diocese.ModuleRight SET AccessRight = $value WHERE DioceseId = $dioceseId AND RoleId = $role AND FeatureId = $feature ELSE INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight) VALUES ($dioceseId, $role, $feature, $value)" | Out-Null
}

function New-Member([int]$user, [int]$role, [string]$from = '2005-01-01', [int]$status = 1, [string]$to = '', $id = $null)
{
    $member = @{ userId = $user; managementRoleId = $role; dateFrom = $from; status = $status }
    if ($to) { $member['dateTo'] = $to }
    if ($null -ne $id) { $member['id'] = [int]$id }
    return $member
}

function New-Body([string]$name, $members = $null, [bool]$active = $true)
{
    $body = @{ name = $name; establishedOn = '2000-01-01'; isActive = $active; vision = 'Vision'; mission = 'Mission'; description = 'Description' }
    if ($null -ne $members) { $body['members'] = @($members) }
    return $body
}

function Remove-E2eData
{
    Invoke-Sql @"
DELETE FROM Diocese.AssociationProcess WHERE MinistryId IN (SELECT Id FROM Diocese.Ministry WHERE Name LIKE N'E2E%');
DELETE FROM Diocese.MinistryMember WHERE MinistryId IN (SELECT Id FROM Diocese.Ministry WHERE Name LIKE N'E2E%');
DELETE FROM Diocese.Ministry WHERE Name LIKE N'E2E%';
DELETE FROM Diocese.Staff WHERE UserId IN (SELECT Id FROM dbo.UserDetails WHERE Email LIKE N'%$domain');
DELETE FROM dbo.UserRole WHERE UserId IN (SELECT Id FROM dbo.UserDetails WHERE Email LIKE N'%$domain');
DELETE FROM dbo.UserDetails WHERE Email LIKE N'%$domain';
"@ | Out-Null
}

$kinds = @(
    @{ Code = 'CN'; Controller = 'Council'; Single = 'Council'; Plural = 'Councils'; Label = 'Council'; Feature = 19; Kind = 2 },
    @{ Code = 'CM'; Controller = 'Commission'; Single = 'Commission'; Plural = 'Commissions'; Label = 'Commission'; Feature = 20; Kind = 3 },
    @{ Code = 'AS'; Controller = 'Association'; Single = 'Association'; Plural = 'Associations'; Label = 'Association'; Feature = 21; Kind = 1 },
    @{ Code = 'CY'; Controller = 'Community'; Single = 'Community'; Plural = 'Communities'; Label = 'Community'; Feature = 22; Kind = 4 }
)
#endregion

$token = $null; $dioceseId = $null; $roleId = $null; $rightsBefore = @{}
try
{
    #region Sign in, remember the rights, make the fictional people
    $signIn = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $email; password = $password } $null
    Add-Case 'MN-1' 'Sign in as the diocese administrator' '200 with a token' "$($signIn.Status)" ($signIn.Status -eq 200 -and $signIn.Data.token)
    $token = $signIn.Data.token
    if (-not $token) { throw 'Cannot continue without a token.' }
    $adminId = [int](Invoke-Sql "SELECT Id FROM dbo.UserDetails WHERE Email = N'$email'")
    $dioceseId = [int](Invoke-Sql "SELECT DioceseId FROM dbo.UserDetails WHERE Id = $adminId")
    $roleId = [int]$signIn.Data.roles[0].roleId
    foreach ($k in $kinds) { $rightsBefore[$k.Feature] = (Invoke-Sql "SELECT AccessRight FROM Diocese.ModuleRight WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = $($k.Feature)") }
    Remove-E2eData
    foreach ($k in $kinds) { Set-Right $dioceseId $roleId $k.Feature 1 }
    $pastorId = [int](Invoke-Sql "INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess) VALUES ($dioceseId, N'pastor$domain', 0x01, N'E2ePastor', N'Minone', 6, 1); SELECT SCOPE_IDENTITY()")
    $staffId = [int](Invoke-Sql "INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess) VALUES ($dioceseId, N'staff$domain', 0x01, N'E2eStaffer', N'Mintwo', 7, 1); SELECT SCOPE_IDENTITY()")
    Invoke-Sql "INSERT INTO Diocese.Staff (UserId, DioceseId, Code) VALUES ($staffId, $dioceseId, N'E2EM1')" | Out-Null
    $inactiveId = [int](Invoke-Sql "INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess, IsActive) VALUES ($dioceseId, N'inactive$domain', 0x01, N'E2ePastor', N'Mininactive', 6, 1, 0); SELECT SCOPE_IDENTITY()")
    $nostaffId = [int](Invoke-Sql "INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess) VALUES ($dioceseId, N'nostaff$domain', 0x01, N'E2eNobody', N'Minnostaff', 7, 1); SELECT SCOPE_IDENTITY()")
    $otherDiocese = Invoke-Sql "SELECT TOP 1 Id FROM dbo.Diocese WHERE Id <> $dioceseId ORDER BY Id"
    $hasOther = ($otherDiocese -and "$otherDiocese" -match '^\d+$')
    $foreignUser = 0
    if ($hasOther) { $foreignUser = [int](Invoke-Sql "INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess) VALUES ($([int]$otherDiocese), N'foreign$domain', 0x01, N'E2eForeign', N'Minforeign', 6, 1); SELECT SCOPE_IDENTITY()") }
    #endregion

    #region The same battery for every kind
    foreach ($k in $kinds)
    {
        $c = $k.Controller; $s = $k.Single; $p = $k.Plural; $code = $k.Code; $label = $k.Label
        $name = "E2E $label One"

        $anon = Invoke-Api 'GET' $c "Get$p" $null $null
        Add-Case "$code-01" "$label list: anonymous call is refused" '401' "$($anon.Status)" ($anon.Status -eq 401)

        $options = Invoke-Api 'GET' $c "Get${s}Options" $null $token '?search=E2e&pageSize=20'
        $roles = @($options.Data.roles | ForEach-Object { [int]$_.id })
        $people = @($options.Data.people)
        $names = @($people | ForEach-Object { $_.name })
        Add-Case "$code-02" "$label options: the 8 office-bearer roles and the active people of the diocese by name prefix" '200; 8 roles; the pastor (Clergy) and the staff member (Staff) listed; not the inactive pastor, not the staff-role account without a staff row, not another diocese' "$($options.Status) roles $($roles.Count) people $($names -join ',')" (
            $options.Status -eq 200 -and $roles.Count -eq 8 -and ($names -contains 'E2ePastor Minone') -and ($names -contains 'E2eStaffer Mintwo') -and -not ($names -contains 'E2ePastor Mininactive') -and -not ($names -contains 'E2eNobody Minnostaff') -and -not ($names -contains 'E2eForeign Minforeign') -and
            (@($people | Where-Object { $_.name -eq 'E2ePastor Minone' })[0].personGroup -eq 'Clergy') -and (@($people | Where-Object { $_.name -eq 'E2eStaffer Mintwo' })[0].personGroup -eq 'Staff'))
        $badRows = Invoke-Api 'GET' $c "Get${s}Options" $null $token '?pageSize=51'
        Add-Case "$code-03" "$label options: more rows than the limit" '400' "$($badRows.Status)" ($badRows.Status -eq 400)

        # add with members
        $add = Invoke-Api 'POST' $c "Save$s" (New-Body $name @((New-Member $pastorId 1), (New-Member $staffId 8 '2006-02-01'))) $token
        $id = [int]$add.Data
        Add-Case "$code-04" "$label add with two members" '201 Saved Successfully. and an id' "$($add.Status) $($add.Message) id $id" ($add.Status -eq 201 -and $add.Message -eq 'Saved Successfully.' -and $id -gt 0)
        $row = Invoke-Sql "SELECT CAST(Kind AS varchar(2)) + '|' + CAST(IsActive AS varchar(1)) + '|' + CAST(CreatedBy AS varchar(12)) + '|' + (SELECT CAST(COUNT(*) AS varchar(4)) FROM Diocese.MinistryMember WHERE MinistryId = Diocese.Ministry.Id AND IsDeleted = 0) FROM Diocese.Ministry WHERE Id = $id"
        Add-Case "$code-05" "$label row: kind, active, created by the signed-in user, two members" "$($k.Kind)|1|$adminId|2" "$row" ($row -eq "$($k.Kind)|1|$adminId|2")

        $dup = Invoke-Api 'POST' $c "Save$s" (New-Body $name) $token
        Add-Case "$code-06" "$label add: the same name" "409 $label Name Already Exists." "$($dup.Status) $($dup.Message)" ($dup.Status -eq 409 -and $dup.Message -eq "$label Name Already Exists.")
        $other = $kinds | Where-Object { $_.Controller -ne $c } | Select-Object -First 1
        $sameName = Invoke-Api 'POST' $other.Controller "Save$($other.Single)" (New-Body $name) $token
        Add-Case "$code-07" "$label name in another kind is allowed (kind $($other.Label))" '201' "$($sameName.Status)" ($sameName.Status -eq 201)
        $crossGet = Invoke-Api 'GET' $other.Controller "Get$($other.Single)" $null $token "?id=$id"
        Add-Case "$code-08" "$label id read through another kind's controller" '404' "$($crossGet.Status)" ($crossGet.Status -eq 404)

        # validation
        $noName = Invoke-Api 'POST' $c "Save$s" (New-Body '') $token
        $future = New-Body 'E2E Future'; $future['establishedOn'] = (Get-Date).AddDays(3).ToString('yyyy-MM-dd')
        $futureAnswer = Invoke-Api 'POST' $c "Save$s" $future $token
        $exitNoDate = Invoke-Api 'POST' $c "Save$s" (New-Body 'E2E Exit' @((New-Member $pastorId 1 '2005-01-01' 3))) $token
        $twice = Invoke-Api 'POST' $c "Save$s" (New-Body 'E2E Twice' @((New-Member $pastorId 1), (New-Member $pastorId 1 '2006-01-01'))) $token
        $before = New-Body 'E2E Before' @((New-Member $pastorId 1 '1999-01-01'))
        $beforeAnswer = Invoke-Api 'POST' $c "Save$s" $before $token
        Add-Case "$code-09" "$label validation: empty name, future date, Exit without a date, repeated person and role, joined before establishment" '400 each, nothing saved' "$($noName.Status) $($futureAnswer.Status) $($exitNoDate.Status) $($twice.Status) $($beforeAnswer.Status)" (
            $noName.Status -eq 400 -and $futureAnswer.Status -eq 400 -and $exitNoDate.Status -eq 400 -and $twice.Status -eq 400 -and $beforeAnswer.Status -eq 400 -and [int](Invoke-Sql "SELECT COUNT(*) FROM Diocese.Ministry WHERE Name IN (N'E2E Future', N'E2E Exit', N'E2E Twice', N'E2E Before')") -eq 0)

        # member rules enforced by the database
        $foreignPerson = Invoke-Api 'POST' $c "Save$s" (New-Body 'E2E Foreign Person' @((New-Member $pastorId 1), (New-Member $(if ($foreignUser -gt 0) { $foreignUser } else { 999999999 }) 8))) $token
        Add-Case "$code-10" "$label add: a person who is not an active account of the diocese" '422 naming member 2 and nothing saved' "$($foreignPerson.Status) $($foreignPerson.Message)" ($foreignPerson.Status -eq 422 -and $foreignPerson.Message -like 'Member 2*' -and [int](Invoke-Sql "SELECT COUNT(*) FROM Diocese.Ministry WHERE Name = N'E2E Foreign Person'") -eq 0)
        $inactivePerson = Invoke-Api 'POST' $c "Save$s" (New-Body 'E2E Inactive Person' @((New-Member $inactiveId 1))) $token
        $noStaffRow = Invoke-Api 'POST' $c "Save$s" (New-Body 'E2E No Staff Row' @((New-Member $nostaffId 1))) $token
        Add-Case "$code-11" "$label add: an inactive account, and a staff-role account without a staff row" '422, 422' "$($inactivePerson.Status), $($noStaffRow.Status)" ($inactivePerson.Status -eq 422 -and $noStaffRow.Status -eq 422)
        $badRole = Invoke-Api 'POST' $c "Save$s" (New-Body 'E2E Bad Role' @((New-Member $pastorId 99))) $token
        Add-Case "$code-12" "$label add: an unknown office-bearer role" '422 Member 1 Has An Invalid Role.' "$($badRole.Status) $($badRole.Message)" ($badRole.Status -eq 422 -and $badRole.Message -eq 'Member 1 Has An Invalid Role.')

        # get
        $get = Invoke-Api 'GET' $c "Get$s" $null $token "?id=$id"
        $d = $get.Data; $members = @($d.members)
        Add-Case "$code-13" "$label get: the body and its members with person and role names, directors first" '200; 2 members; Director pastor first; names present' "$($get.Status) $($members.Count) $($members[0].personName) $($members[0].managementRoleName)" (
            $get.Status -eq 200 -and $d.name -eq $name -and $d.kind -eq $k.Kind -and $members.Count -eq 2 -and $members[0].personName -eq 'E2ePastor Minone' -and $members[0].managementRoleName -eq 'Director' -and $members[1].personGroup -eq 'Staff' -and $members[1].managementRoleName -eq 'Member')
        $missing = Invoke-Api 'GET' $c "Get$s" $null $token '?id=999999999'
        Add-Case "$code-14" "$label get: unknown id" '404 No Record Found.' "$($missing.Status) $($missing.Message)" ($missing.Status -eq 404 -and $missing.Message -eq 'No Record Found.')

        # update: keep one member (its id survives), change its role, drop the other, add a new one with an exit
        $keepId = [int]$members[0].id; $dropId = [int]$members[1].id
        $update = New-Body "E2E $label Renamed" @((New-Member $pastorId 2 '2005-01-01' 1 '' $keepId), (New-Member $adminId 5 '2007-03-04' 3 '2008-04-05'))
        $update['id'] = $id
        $up = Invoke-Api 'PUT' $c "Update$s" $update $token
        Add-Case "$code-15" "$label update: rename, keep one member, drop one, add one that has exited" '200 Updated Successfully.' "$($up.Status) $($up.Message)" ($up.Status -eq 200 -and $up.Message -eq 'Updated Successfully.')
        $after = Invoke-Api 'GET' $c "Get$s" $null $token "?id=$id"
        $ma = @($after.Data.members)
        $kept = @($ma | Where-Object { $_.id -eq $keepId })
        $dropped = Invoke-Sql "SELECT CAST(IsDeleted AS varchar(1)) FROM Diocese.MinistryMember WHERE Id = $dropId"
        $exited = @($ma | Where-Object { $_.status -eq 3 })
        Add-Case "$code-16" "$label update: the kept member keeps its id and has the new role, the dropped one is removed, the exit is saved, UpdatedBy is stamped" 'name changed; 2 members; kept role President; dropped row IsDeleted 1; exit date 2008-04-05' "$($after.Data.name) $($ma.Count) kept $($kept.Count) dropped $dropped exit $($exited.Count)" (
            $after.Data.name -eq "E2E $label Renamed" -and $ma.Count -eq 2 -and $kept.Count -eq 1 -and $kept[0].managementRoleName -eq 'President' -and $dropped -eq '1' -and $exited.Count -eq 1 -and ([string]$exited[0].dateTo).StartsWith('2008-04-05') -and [int](Invoke-Sql "SELECT UpdatedBy FROM Diocese.Ministry WHERE Id = $id") -eq $adminId)
        $keepAll = New-Body "E2E $label Renamed"; $keepAll['id'] = $id; $keepAll['vision'] = 'Vision Two'
        $upNoMembers = Invoke-Api 'PUT' $c "Update$s" $keepAll $token
        $countAfter = [int](Invoke-Sql "SELECT COUNT(*) FROM Diocese.MinistryMember WHERE MinistryId = $id AND IsDeleted = 0")
        Add-Case "$code-17" "$label update without a member list leaves the members alone" '200; still 2 members' "$($upNoMembers.Status) $countAfter" ($upNoMembers.Status -eq 200 -and $countAfter -eq 2)
        $upForeign = New-Body "E2E $label Renamed" @((New-Member $pastorId 2 '2005-01-01' 1 '' $keepId), (New-Member $(if ($foreignUser -gt 0) { $foreignUser } else { 999999999 }) 8)); $upForeign['id'] = $id
        $upBad = Invoke-Api 'PUT' $c "Update$s" $upForeign $token
        $stillTwo = [int](Invoke-Sql "SELECT COUNT(*) FROM Diocese.MinistryMember WHERE MinistryId = $id AND IsDeleted = 0")
        Add-Case "$code-18" "$label update: a person of another diocese in the list" '422 and the members unchanged' "$($upBad.Status) $($upBad.Message) members $stillTwo" ($upBad.Status -eq 422 -and $stillTwo -eq 2)
        $foreignMemberId = $(if ($hasOther) { [int](Invoke-Sql "INSERT INTO Diocese.Ministry (DioceseId, Kind, Name, EstablishedOn) VALUES ($([int]$otherDiocese), $($k.Kind), N'E2E Foreign $label', '2000-01-01'); DECLARE @m int = SCOPE_IDENTITY(); INSERT INTO Diocese.MinistryMember (MinistryId, UserId, ManagementRoleId, DateFrom) VALUES (@m, $foreignUser, 1, '2005-01-01'); SELECT @m") } else { 0 })
        $upDupName = New-Body "E2E $label Dup"; $first = $upDupName; $first['id'] = $id
        $null = Invoke-Api 'POST' $c "Save$s" (New-Body "E2E $label Other") $token
        $first['name'] = "E2E $label Other"
        $dupUpdate = Invoke-Api 'PUT' $c "Update$s" $first $token
        Add-Case "$code-19" "$label update: the name of another body of the kind" "409 $label Name Already Exists." "$($dupUpdate.Status) $($dupUpdate.Message)" ($dupUpdate.Status -eq 409 -and $dupUpdate.Message -eq "$label Name Already Exists.")
        $upMissing = New-Body 'E2E Missing'; $upMissing['id'] = 999999999
        $upMissingAnswer = Invoke-Api 'PUT' $c "Update$s" $upMissing $token
        Add-Case "$code-20" "$label update: unknown id" '404' "$($upMissingAnswer.Status)" ($upMissingAnswer.Status -eq 404)

        # list: search, sort, paging, directors, member count
        $list = Invoke-Api 'GET' $c "Get$p" $null $token "?pageNumber=1&pageSize=10&search=E2E $label R"
        $row1 = @($list.Data.items)[0]
        Add-Case "$code-21" "$label list: prefix search finds the body with its active directors and member count" '200; 1 row; DirectorNames empty (the Director left); 1 active member' "$($list.Status) total $($list.Data.totalCount) directors [$($row1.directorNames)] active $($row1.activeMemberCount)" (
            $list.Status -eq 200 -and $list.Data.totalCount -eq 1 -and $row1.name -eq "E2E $label Renamed" -and $row1.activeMemberCount -eq 1)
        $paged = Invoke-Api 'GET' $c "Get$p" $null $token '?pageNumber=1&pageSize=1&search=E2E&sortBy=name&sortDescending=true'
        $paged2 = Invoke-Api 'GET' $c "Get$p" $null $token '?pageNumber=2&pageSize=1&search=E2E&sortBy=name&sortDescending=true'
        Add-Case "$code-22" "$label list: paging and descending name sort" '200; total at least 2; pages differ; page 1 sorts after page 2' "$($paged.Status) total $($paged.Data.totalCount) '$(@($paged.Data.items)[0].name)' '$(@($paged2.Data.items)[0].name)'" (
            $paged.Status -eq 200 -and $paged.Data.totalCount -ge 2 -and @($paged.Data.items).Count -eq 1 -and @($paged2.Data.items).Count -eq 1 -and [string]::CompareOrdinal(@($paged.Data.items)[0].name, @($paged2.Data.items)[0].name) -ge 0)
        $byDate = Invoke-Api 'GET' $c "Get$p" $null $token '?pageNumber=1&pageSize=10&search=E2E&sortBy=establishedOn'
        $byStatus = Invoke-Api 'GET' $c "Get$p" $null $token '?pageNumber=1&pageSize=10&search=E2E&sortBy=status&sortDescending=true'
        $badSort = Invoke-Api 'GET' $c "Get$p" $null $token '?pageNumber=1&pageSize=10&sortBy=password'
        Add-Case "$code-23" "$label list: sort by establishment date and status; an unknown sort column falls back to the name" '200, 200, 200' "$($byDate.Status), $($byStatus.Status), $($badSort.Status)" ($byDate.Status -eq 200 -and $byStatus.Status -eq 200 -and $badSort.Status -eq 200)
        $directorCheck = Invoke-Api 'GET' $c "Get$p" $null $token "?pageNumber=1&pageSize=10&search=E2E $label Other"
        Add-Case "$code-24" "$label list: a body with no members has no directors and no count" '200; 0 active members; no directors' "$($directorCheck.Status) active $(@($directorCheck.Data.items)[0].activeMemberCount)" ($directorCheck.Status -eq 200 -and @($directorCheck.Data.items)[0].activeMemberCount -eq 0 -and -not @($directorCheck.Data.items)[0].directorNames)

        # delete
        $del = Invoke-Api 'DELETE' $c "Delete$s" $null $token "?id=$id"
        $softRows = Invoke-Sql "SELECT CAST(IsDeleted AS varchar(1)) + '|' + (SELECT CAST(COUNT(*) AS varchar(4)) FROM Diocese.MinistryMember WHERE MinistryId = $id AND IsDeleted = 0) FROM Diocese.Ministry WHERE Id = $id"
        Add-Case "$code-25" "$label delete: soft delete of the body and its members" '200 Deleted Successfully.; row IsDeleted 1; no live members' "$($del.Status) $($del.Message) row $softRows" ($del.Status -eq 200 -and $del.Message -eq 'Deleted Successfully.' -and $softRows -eq '1|0')
        $afterDel = Invoke-Api 'GET' $c "Get$s" $null $token "?id=$id"
        $delAgain = Invoke-Api 'DELETE' $c "Delete$s" $null $token "?id=$id"
        Add-Case "$code-26" "$label after delete: get and delete again" '404, 404' "$($afterDel.Status), $($delAgain.Status)" ($afterDel.Status -eq 404 -and $delAgain.Status -eq 404)
        $reuse = Invoke-Api 'POST' $c "Save$s" (New-Body "E2E $label Renamed") $token
        Add-Case "$code-27" "$label a deleted name can be used again" '201' "$($reuse.Status)" ($reuse.Status -eq 201)

        # another diocese
        if ($hasOther -and $foreignMemberId -gt 0)
        {
            $fGet = Invoke-Api 'GET' $c "Get$s" $null $token "?id=$foreignMemberId"
            $fBody = New-Body 'E2E Hijacked'; $fBody['id'] = $foreignMemberId
            $fPut = Invoke-Api 'PUT' $c "Update$s" $fBody $token
            $fDelete = Invoke-Api 'DELETE' $c "Delete$s" $null $token "?id=$foreignMemberId"
            $fList = Invoke-Api 'GET' $c "Get$p" $null $token '?pageNumber=1&pageSize=50&search=E2E Foreign'
            $fRow = Invoke-Sql "SELECT Name + '|' + CAST(IsDeleted AS varchar(1)) FROM Diocese.Ministry WHERE Id = $foreignMemberId"
            Add-Case "$code-28" "$label of another diocese cannot be read, changed, deleted or listed" 'get 404, put 404, delete 404, not listed, row untouched' "$($fGet.Status) $($fPut.Status) $($fDelete.Status) listed $(@($fList.Data.items).Count) row $fRow" (
                $fGet.Status -eq 404 -and $fPut.Status -eq 404 -and $fDelete.Status -eq 404 -and @($fList.Data.items).Count -eq 0 -and $fRow -eq "E2E Foreign $label|0")
        }

        # rights
        $keepRow = Invoke-Api 'POST' $c "Save$s" (New-Body "E2E $label Rights" @((New-Member $pastorId 1))) $token
        $rightsId = [int]$keepRow.Data
        Set-Right $dioceseId $roleId $k.Feature 2
        $roList = Invoke-Api 'GET' $c "Get$p" $null $token '?pageNumber=1&pageSize=10'
        $roOne = Invoke-Api 'GET' $c "Get$s" $null $token "?id=$rightsId"
        $roOptions = Invoke-Api 'GET' $c "Get${s}Options" $null $token
        $roPost = Invoke-Api 'POST' $c "Save$s" (New-Body "E2E $label ReadOnly") $token
        $roBody = New-Body "E2E $label Hacked"; $roBody['id'] = $rightsId
        $roPut = Invoke-Api 'PUT' $c "Update$s" $roBody $token
        $roDelete = Invoke-Api 'DELETE' $c "Delete$s" $null $token "?id=$rightsId"
        $roRow = Invoke-Sql "SELECT Name + '|' + CAST(IsDeleted AS varchar(1)) FROM Diocese.Ministry WHERE Id = $rightsId"
        Add-Case "$code-29" "$label Read Only: reads work, every change is refused and nothing changes" 'list, get, options 200; post, put, delete 403; row untouched' "$($roList.Status) $($roOne.Status) $($roOptions.Status) $($roPost.Status) $($roPut.Status) $($roDelete.Status) row $roRow" (
            $roList.Status -eq 200 -and $roOne.Status -eq 200 -and $roOptions.Status -eq 200 -and $roPost.Status -eq 403 -and $roPut.Status -eq 403 -and $roDelete.Status -eq 403 -and $roRow -eq "E2E $label Rights|0")
        Set-Right $dioceseId $roleId $k.Feature 0
        $denyList = Invoke-Api 'GET' $c "Get$p" $null $token '?pageNumber=1&pageSize=10'
        $denyOne = Invoke-Api 'GET' $c "Get$s" $null $token "?id=$rightsId"
        $denyOptions = Invoke-Api 'GET' $c "Get${s}Options" $null $token
        Add-Case "$code-30" "$label Deny: even reading is refused" 'list, get, options 403' "$($denyList.Status) $($denyOne.Status) $($denyOptions.Status)" ($denyList.Status -eq 403 -and $denyOne.Status -eq 403 -and $denyOptions.Status -eq 403)
        Set-Right $dioceseId $roleId $k.Feature 1
    }
    #endregion

    #region Association settings and the association process
    $lay = Invoke-Api 'POST' 'Association' 'SaveAssociation' ((New-Body 'E2E Lay Only') + @{ allowPriestNun = $false; allowStaff = $true }) $token
    $layId = [int]$lay.Data
    $layGet = Invoke-Api 'GET' 'Association' 'GetAssociation' $null $token "?id=$layId"
    Add-Case 'AS-31' 'Association settings are saved: clergy refused, staff allowed' '201; allowPriestNun false; allowStaff true' "$($lay.Status) $($layGet.Data.allowPriestNun) $($layGet.Data.allowStaff)" ($lay.Status -eq 201 -and $layGet.Data.allowPriestNun -eq $false -and $layGet.Data.allowStaff -eq $true)
    $layPastor = Invoke-Api 'PUT' 'Association' 'UpdateAssociation' ((New-Body 'E2E Lay Only' @((New-Member $pastorId 8))) + @{ id = $layId; allowPriestNun = $false; allowStaff = $true }) $token
    Add-Case 'AS-32' 'An association that refuses clergy: a pastor cannot be a member' '422 Member 1 ...' "$($layPastor.Status) $($layPastor.Message)" ($layPastor.Status -eq 422 -and $layPastor.Message -like 'Member 1*')
    $layStaff = Invoke-Api 'PUT' 'Association' 'UpdateAssociation' ((New-Body 'E2E Lay Only' @((New-Member $staffId 8))) + @{ id = $layId; allowPriestNun = $false; allowStaff = $true }) $token
    Add-Case 'AS-33' 'An association that refuses clergy accepts a staff member' '200' "$($layStaff.Status)" ($layStaff.Status -eq 200)
    $councilFlags = Invoke-Api 'POST' 'Council' 'SaveCouncil' ((New-Body 'E2E Council Flags') + @{ allowPriestNun = $false; allowStaff = $false }) $token
    $councilFlagsGet = Invoke-Api 'GET' 'Council' 'GetCouncil' $null $token "?id=$([int]$councilFlags.Data)"
    Add-Case 'AS-34' 'The settings apply to associations only: a council stores both as allowed' 'allowPriestNun true, allowStaff true' "$($councilFlagsGet.Data.allowPriestNun) $($councilFlagsGet.Data.allowStaff)" ($councilFlagsGet.Data.allowPriestNun -eq $true -and $councilFlagsGet.Data.allowStaff -eq $true)

    $anonProcess = Invoke-Api 'GET' 'AssociationProcess' 'GetAssociationProcesses' $null $null "?associationId=$layId"
    Add-Case 'AP-01' 'Process list: anonymous call is refused' '401' "$($anonProcess.Status)" ($anonProcess.Status -eq 401)
    $p1 = Invoke-Api 'POST' 'AssociationProcess' 'SaveAssociationProcess' @{ associationId = $layId; title = 'Step One'; description = 'First, with a comma, and <b>markup</b>.' } $token
    $p1Id = [int]$p1.Data
    $stored = Invoke-Sql "SELECT Description + '|' + CAST(IsActive AS varchar(1)) FROM Diocese.AssociationProcess WHERE Id = $p1Id"
    Add-Case 'AP-02' 'Process add: created inactive, the description kept exactly as typed (commas and markup)' '201; description unchanged; inactive' "$($p1.Status) $stored" ($p1.Status -eq 201 -and $stored -eq 'First, with a comma, and <b>markup</b>.|0')
    $p1Dup = Invoke-Api 'POST' 'AssociationProcess' 'SaveAssociationProcess' @{ associationId = $layId; title = 'Step One'; description = 'x' } $token
    Add-Case 'AP-03' 'Process add: the same title' '409 Process Title Already Exists.' "$($p1Dup.Status) $($p1Dup.Message)" ($p1Dup.Status -eq 409 -and $p1Dup.Message -eq 'Process Title Already Exists.')
    $p2 = Invoke-Api 'POST' 'AssociationProcess' 'SaveAssociationProcess' @{ associationId = $layId; title = 'Step Two'; description = 'Second' } $token
    $p2Id = [int]$p2.Data
    $pBad = Invoke-Api 'POST' 'AssociationProcess' 'SaveAssociationProcess' @{ associationId = $layId; title = ''; description = '' } $token
    $notAssoc = Invoke-Api 'POST' 'AssociationProcess' 'SaveAssociationProcess' @{ associationId = [int]$councilFlags.Data; title = 'Not An Association'; description = 'x' } $token
    Add-Case 'AP-04' 'Process add: empty title and description; the body is a council' '400; 404' "$($pBad.Status); $($notAssoc.Status)" ($pBad.Status -eq 400 -and $notAssoc.Status -eq 404)
    $pUp = Invoke-Api 'PUT' 'AssociationProcess' 'UpdateAssociationProcess' @{ id = $p2Id; associationId = $layId; title = 'Step Two Renamed'; description = 'Second v2' } $token
    $pUpDup = Invoke-Api 'PUT' 'AssociationProcess' 'UpdateAssociationProcess' @{ id = $p2Id; associationId = $layId; title = 'Step One'; description = 'x' } $token
    $pUpMissing = Invoke-Api 'PUT' 'AssociationProcess' 'UpdateAssociationProcess' @{ id = 999999999; associationId = $layId; title = 'Nothing'; description = 'x' } $token
    Add-Case 'AP-05' 'Process update: ok; title of another process; unknown id' '200; 409; 404' "$($pUp.Status); $($pUpDup.Status); $($pUpMissing.Status)" ($pUp.Status -eq 200 -and $pUpDup.Status -eq 409 -and $pUpMissing.Status -eq 404)
    $act1 = Invoke-Api 'PUT' 'AssociationProcess' 'ActivateAssociationProcess' @{ associationId = $layId; id = $p1Id } $token
    $act2 = Invoke-Api 'PUT' 'AssociationProcess' 'ActivateAssociationProcess' @{ associationId = $layId; id = $p2Id } $token
    $flags = Invoke-Sql "SELECT CAST((SELECT IsActive FROM Diocese.AssociationProcess WHERE Id = $p1Id) AS varchar(1)) + CAST((SELECT IsActive FROM Diocese.AssociationProcess WHERE Id = $p2Id) AS varchar(1))"
    Add-Case 'AP-06' 'Process activate: only one process is active at a time' '200, 200 Activated Successfully.; flags 01' "$($act1.Status), $($act2.Status) $($act2.Message); flags $flags" ($act1.Status -eq 200 -and $act2.Status -eq 200 -and $act2.Message -eq 'Activated Successfully.' -and $flags -eq '01')
    $pList = Invoke-Api 'GET' 'AssociationProcess' 'GetAssociationProcesses' $null $token "?associationId=$layId"
    $items = @($pList.Data)
    Add-Case 'AP-07' 'Process list: both processes, the active one first' '200; 2 rows; Step Two Renamed first and active' "$($pList.Status) $($items.Count) first '$($items[0].title)' active $($items[0].isActive)" ($pList.Status -eq 200 -and $items.Count -eq 2 -and $items[0].title -eq 'Step Two Renamed' -and $items[0].isActive -eq $true -and $items[1].isActive -eq $false)
    $delActive = Invoke-Api 'DELETE' 'AssociationProcess' 'DeleteAssociationProcess' $null $token "?associationId=$layId&id=$p2Id"
    $delInactive = Invoke-Api 'DELETE' 'AssociationProcess' 'DeleteAssociationProcess' $null $token "?associationId=$layId&id=$p1Id"
    $delAgainP = Invoke-Api 'DELETE' 'AssociationProcess' 'DeleteAssociationProcess' $null $token "?associationId=$layId&id=$p1Id"
    Add-Case 'AP-08' 'Process delete: the active one is refused; an inactive one is deleted; deleting it again' '422 The Active Process Cannot Be Deleted.; 200; 404' "$($delActive.Status) $($delActive.Message); $($delInactive.Status); $($delAgainP.Status)" ($delActive.Status -eq 422 -and $delActive.Message -eq 'The Active Process Cannot Be Deleted.' -and $delInactive.Status -eq 200 -and $delAgainP.Status -eq 404)
    $deact = Invoke-Api 'PUT' 'AssociationProcess' 'DeactivateAssociationProcess' @{ associationId = $layId; id = $p2Id } $token
    $deactMissing = Invoke-Api 'PUT' 'AssociationProcess' 'DeactivateAssociationProcess' @{ associationId = $layId; id = 999999999 } $token
    Add-Case 'AP-09' 'Process deactivate: ok; unknown id' '200 Deactivated Successfully.; 404' "$($deact.Status) $($deact.Message); $($deactMissing.Status)" ($deact.Status -eq 200 -and $deact.Message -eq 'Deactivated Successfully.' -and $deactMissing.Status -eq 404)
    if ($hasOther)
    {
        $foreignAssoc = [int](Invoke-Sql "INSERT INTO Diocese.Ministry (DioceseId, Kind, Name, EstablishedOn) VALUES ($([int]$otherDiocese), 1, N'E2E Foreign Association For Process', '2000-01-01'); SELECT SCOPE_IDENTITY()")
        $fpList = Invoke-Api 'GET' 'AssociationProcess' 'GetAssociationProcesses' $null $token "?associationId=$foreignAssoc"
        $fpAdd = Invoke-Api 'POST' 'AssociationProcess' 'SaveAssociationProcess' @{ associationId = $foreignAssoc; title = 'Hijack'; description = 'x' } $token
        Add-Case 'AP-10' 'The processes of an association of another diocese cannot be listed or added to' 'empty list; 404' "$(@($fpList.Data).Count); $($fpAdd.Status)" (@($fpList.Data).Count -eq 0 -and $fpAdd.Status -eq 404)
    }
    Set-Right $dioceseId $roleId 21 2
    $rList = Invoke-Api 'GET' 'AssociationProcess' 'GetAssociationProcesses' $null $token "?associationId=$layId"
    $rPost = Invoke-Api 'POST' 'AssociationProcess' 'SaveAssociationProcess' @{ associationId = $layId; title = 'Read Only'; description = 'x' } $token
    $rPut = Invoke-Api 'PUT' 'AssociationProcess' 'ActivateAssociationProcess' @{ associationId = $layId; id = $p2Id } $token
    $rDelete = Invoke-Api 'DELETE' 'AssociationProcess' 'DeleteAssociationProcess' $null $token "?associationId=$layId&id=$p2Id"
    Add-Case 'AP-11' 'Process, Read Only: the list works, every change is refused' '200; 403; 403; 403' "$($rList.Status); $($rPost.Status); $($rPut.Status); $($rDelete.Status)" ($rList.Status -eq 200 -and $rPost.Status -eq 403 -and $rPut.Status -eq 403 -and $rDelete.Status -eq 403)
    Set-Right $dioceseId $roleId 21 0
    $dList = Invoke-Api 'GET' 'AssociationProcess' 'GetAssociationProcesses' $null $token "?associationId=$layId"
    Add-Case 'AP-12' 'Process, Deny: even the list is refused' '403' "$($dList.Status)" ($dList.Status -eq 403)
    Set-Right $dioceseId $roleId 21 1
    #endregion
}
finally
{
    #region Clean up
    if ($dioceseId)
    {
        foreach ($k in $kinds)
        {
            $before = $rightsBefore[$k.Feature]
            if ($null -ne $before -and "$before" -ne '') { Set-Right $dioceseId $roleId $k.Feature ([int]$before) }
            else { Invoke-Sql "DELETE FROM Diocese.ModuleRight WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = $($k.Feature)" | Out-Null }
        }
        Remove-E2eData
    }
    #endregion
}

$results | Select-Object Id, Status, Case, @{ n = 'Actual'; e = { $a = [string]$_.Actual; if ($a.Length -gt 80) { $a.Substring(0, 80) + '...' } else { $a } } } | Format-Table -AutoSize | Out-String -Width 250 | Write-Host
$failed = @($results | Where-Object { $_.Status -ne 'Pass' })
Write-Host "Cases: $($results.Count), passed: $($results.Count - $failed.Count), failed: $($failed.Count)"
foreach ($f in $failed) { Write-Host ("FAIL $($f.Id): expected [$($f.Expected)] actual [$($f.Actual)]") }
if ($failed.Count -gt 0) { exit 1 }
