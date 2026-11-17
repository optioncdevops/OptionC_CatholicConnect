# End-to-end checks of Diocese phase 3, item 4.8 (Institutes: list, get, add, update, delete, rights) against a running Diocese API and a database that scripts
# 001 to 080 and 1.GoLiveScript/001 were applied to. Usage (the API must be running; direct: http://localhost:5083, through the gateway: http://localhost:5080/diocese):
#   $env:E2E_ADMIN_EMAIL = 'admin@local.test'; $env:E2E_ADMIN_PASSWORD = '<the password of the diocese administrator>'
#   powershell -File e2e-phase3-institute.ps1 [-BaseUrl http://localhost:5083] [-SqlServer .\SQLEXPRESS] [-Database optionccom_parish_local] [-UseUserSecrets]
# The database is reached with Windows authentication (-E) unless -UseUserSecrets is given, which reads ConnectionStrings:ConnString from the user-secrets of the
# Diocese API project (the shared development server). No password is written to a file or printed. The script adds institutes whose code starts with E2E- (and whose name starts with Etoe, because an institute name may not hold a digit) to the
# administrator's diocese, changes the access right of the administrator's role on the Institutes feature (12), and removes everything it made in the finally block
# (the institutes, the temporary row of another diocese, and the right as found).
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
$featureId = 12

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

function Invoke-Api([string]$method, [string]$controller, [string]$action, $body, [string]$token, [string]$query = '')
{
    $headers = @{}
    if ($token) { $headers['Authorization'] = "Bearer $token" }
    $arguments = @{ Uri = "$BaseUrl/api/v1/$controller/$action$query"; Method = $method; Headers = $headers; UseBasicParsing = $true }
    if ($null -ne $body) { $arguments['Body'] = ($body | ConvertTo-Json -Compress -Depth 5); $arguments['ContentType'] = 'application/json' }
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
    $parsed = $null
    if ($raw -is [string] -and $raw) { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = $status; Raw = $raw; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }) }
}

function Add-Institute($token, [string]$code, [string]$name, [int]$manageBy = 1, [bool]$isActive = $true)
{
    return Invoke-Api 'POST' 'Institute' 'SaveInstitute' @{ code = $code; name = $name; manageBy = $manageBy; isActive = $isActive } $token
}

function Set-Right([int]$dioceseId, [int]$roleId, [int]$value)
{
    Invoke-Sql "IF EXISTS (SELECT 1 FROM Diocese.ModuleRight WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = $featureId) UPDATE Diocese.ModuleRight SET AccessRight = $value WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = $featureId ELSE INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight) VALUES ($dioceseId, $roleId, $featureId, $value)" | Out-Null
}
#endregion

$token = $null; $dioceseId = $null; $roleId = $null; $rightBefore = $null; $otherInstituteId = $null
try
{
    #region Sign in and remember what to restore
    $signIn = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $email; password = $password } $null
    Add-Case 'IN-1' 'Sign in as the diocese administrator' '200 with a token' "$($signIn.Status)" ($signIn.Status -eq 200 -and $signIn.Data.token)
    $token = $signIn.Data.token
    if (-not $token) { throw 'Cannot continue without a token.' }
    $adminId = [int](Invoke-Sql "SELECT Id FROM dbo.UserDetails WHERE Email = N'$email'")
    $dioceseId = [int](Invoke-Sql "SELECT DioceseId FROM dbo.UserDetails WHERE Id = $adminId")
    $roleId = [int]$signIn.Data.roles[0].roleId
    $rightBefore = (Invoke-Sql "SELECT AccessRight FROM Diocese.ModuleRight WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = $featureId")
    Invoke-Sql "DELETE FROM Diocese.Institute WHERE DioceseId = $dioceseId AND Code LIKE N'E2E-%'" | Out-Null
    Set-Right $dioceseId $roleId 1
    #endregion

    #region Anonymous and empty list
    $anonymous = Invoke-Api 'GET' 'Institute' 'GetInstitutes' $null $null
    Add-Case 'IN-2' 'Anonymous call is refused' '401' "$($anonymous.Status)" ($anonymous.Status -eq 401)

    $empty = Invoke-Api 'GET' 'Institute' 'GetInstitutes' $null $token '?pageNumber=1&pageSize=10&search=E2E'
    Add-Case 'IN-3' 'The list is empty before the run' '200, no E2E institute, total 0' "$($empty.Status) total $($empty.Data.totalCount)" ($empty.Status -eq 200 -and $empty.Data.totalCount -eq 0 -and @($empty.Data.items).Count -eq 0)
    #endregion

    #region Add
    $add = Add-Institute $token 'E2E-01' 'Etoe Institute Alpha' 1 $true
    $alphaId = [int]$add.Data
    Add-Case 'IN-4' 'Add an institute' '201 Saved Successfully. and the new id' "$($add.Status) $($add.Message) id $alphaId" ($add.Status -eq 201 -and $add.Message -eq 'Saved Successfully.' -and $alphaId -gt 0)

    $dupCode = Add-Institute $token 'E2E-01' 'Etoe Institute Other'
    Add-Case 'IN-5' 'A second institute with the same id' '409 Institute Id Already Exists.' "$($dupCode.Status) $($dupCode.Message)" ($dupCode.Status -eq 409 -and $dupCode.Message -eq 'Institute Id Already Exists.')

    $dupName = Add-Institute $token 'E2E-02' 'Etoe Institute Alpha'
    Add-Case 'IN-6' 'A second institute with the same name' '409 Institute Name Already Exists.' "$($dupName.Status) $($dupName.Message)" ($dupName.Status -eq 409 -and $dupName.Message -eq 'Institute Name Already Exists.')
    $afterDup = [int](Invoke-Sql "SELECT COUNT(*) FROM Diocese.Institute WHERE DioceseId = $dioceseId AND Code LIKE N'E2E-%'")
    Add-Case 'IN-7' 'The refused adds saved nothing' '1 row' "$afterDup rows" ($afterDup -eq 1)

    $get = Invoke-Api 'GET' 'Institute' 'GetInstitute' $null $token "?id=$alphaId"
    Add-Case 'IN-8' 'Get the institute' '200 with the saved values' "$($get.Status) $($get.Data.code) $($get.Data.name) $($get.Data.manageBy) $($get.Data.isActive)" ($get.Status -eq 200 -and $get.Data.code -eq 'E2E-01' -and $get.Data.name -eq 'Etoe Institute Alpha' -and $get.Data.manageBy -eq 1 -and $get.Data.isActive -eq $true)
    $audit = Invoke-Sql "SELECT CreatedBy FROM Diocese.Institute WHERE Id = $alphaId"
    Add-Case 'IN-9' 'The creator is the signed-in user, taken from the token' "CreatedBy = $adminId" "CreatedBy = $audit" ([int]$audit -eq $adminId)
    #endregion

    #region Update
    $beta = Add-Institute $token 'E2E-03' 'Etoe Institute Beta' 2 $false
    $betaId = [int]$beta.Data
    $update = Invoke-Api 'PUT' 'Institute' 'UpdateInstitute' @{ id = $alphaId; code = 'E2E-01'; name = 'Etoe Institute Alpha Renamed'; manageBy = 2; isActive = $false } $token
    $afterUpdate = Invoke-Api 'GET' 'Institute' 'GetInstitute' $null $token "?id=$alphaId"
    Add-Case 'IN-10' 'Update an institute' '200 Updated Successfully. and the new values' "$($update.Status) $($update.Message) $($afterUpdate.Data.name) $($afterUpdate.Data.manageBy) $($afterUpdate.Data.isActive)" ($update.Status -eq 200 -and $update.Message -eq 'Updated Successfully.' -and $afterUpdate.Data.name -eq 'Etoe Institute Alpha Renamed' -and $afterUpdate.Data.manageBy -eq 2 -and $afterUpdate.Data.isActive -eq $false)
    $stamp = Invoke-Sql "SELECT CAST(UpdatedBy AS varchar(12)) + '|' + CAST(CASE WHEN UpdatedAt IS NULL THEN 0 ELSE 1 END AS varchar(1)) FROM Diocese.Institute WHERE Id = $alphaId"
    Add-Case 'IN-11' 'The update stamps UpdatedBy and UpdatedAt' "$adminId|1" "$stamp" ($stamp -eq "$adminId|1")

    $codeClash = Invoke-Api 'PUT' 'Institute' 'UpdateInstitute' @{ id = $alphaId; code = 'E2E-03'; name = 'Etoe Institute Alpha Renamed'; manageBy = 2; isActive = $false } $token
    $nameClash = Invoke-Api 'PUT' 'Institute' 'UpdateInstitute' @{ id = $alphaId; code = 'E2E-01'; name = 'Etoe Institute Beta'; manageBy = 2; isActive = $false } $token
    Add-Case 'IN-12' 'Update to the id or the name of another institute' '409 and 409 with the messages' "$($codeClash.Status) $($codeClash.Message) / $($nameClash.Status) $($nameClash.Message)" ($codeClash.Status -eq 409 -and $codeClash.Message -eq 'Institute Id Already Exists.' -and $nameClash.Status -eq 409 -and $nameClash.Message -eq 'Institute Name Already Exists.')

    $sameValues = Invoke-Api 'PUT' 'Institute' 'UpdateInstitute' @{ id = $alphaId; code = 'E2E-01'; name = 'Etoe Institute Alpha Renamed'; manageBy = 2; isActive = $true } $token
    Add-Case 'IN-13' 'Saving an institute with its own id and name is not a clash' '200' "$($sameValues.Status)" ($sameValues.Status -eq 200)

    $missingUpdate = Invoke-Api 'PUT' 'Institute' 'UpdateInstitute' @{ id = 2147483000; code = 'E2E-99'; name = 'Etoe Institute Nobody'; manageBy = 1; isActive = $true } $token
    Add-Case 'IN-14' 'Update an institute that does not exist' '404 No Record Found.' "$($missingUpdate.Status) $($missingUpdate.Message)" ($missingUpdate.Status -eq 404 -and $missingUpdate.Message -eq 'No Record Found.')
    $missingGet = Invoke-Api 'GET' 'Institute' 'GetInstitute' $null $token '?id=2147483000'
    Add-Case 'IN-15' 'Get an institute that does not exist' '404' "$($missingGet.Status)" ($missingGet.Status -eq 404)
    #endregion

    #region List: paging, search and sort
    Add-Institute $token 'E2E-04' 'Etoe Institute Gamma' 1 $true | Out-Null
    Add-Institute $token 'E2E-05' 'Etoe Institute Delta' 2 $true | Out-Null
    $page1 = Invoke-Api 'GET' 'Institute' 'GetInstitutes' $null $token '?pageNumber=1&pageSize=2&search=E2E&sortBy=name'
    $page2 = Invoke-Api 'GET' 'Institute' 'GetInstitutes' $null $token '?pageNumber=2&pageSize=2&search=E2E&sortBy=name'
    $names1 = @($page1.Data.items | ForEach-Object { $_.name }); $names2 = @($page2.Data.items | ForEach-Object { $_.name })
    Add-Case 'IN-16' 'Page through the list on the server (two per page, sorted by name)' 'total 4; page 1 Alpha Renamed and Beta; page 2 Delta and Gamma' "total $($page1.Data.totalCount); $($names1 -join ', '); $($names2 -join ', ')" ($page1.Data.totalCount -eq 4 -and $names1.Count -eq 2 -and $names1[0] -eq 'Etoe Institute Alpha Renamed' -and $names1[1] -eq 'Etoe Institute Beta' -and $names2.Count -eq 2 -and $names2[0] -eq 'Etoe Institute Delta' -and $names2[1] -eq 'Etoe Institute Gamma')

    $desc = Invoke-Api 'GET' 'Institute' 'GetInstitutes' $null $token '?pageNumber=1&pageSize=10&search=E2E&sortBy=code&sortDescending=true'
    $codes = @($desc.Data.items | ForEach-Object { $_.code })
    Add-Case 'IN-17' 'Sort by id descending' 'E2E-05, E2E-04, E2E-03, E2E-01' ($codes -join ', ') (($codes -join ', ') -eq 'E2E-05, E2E-04, E2E-03, E2E-01')

    $byManager = Invoke-Api 'GET' 'Institute' 'GetInstitutes' $null $token '?pageNumber=1&pageSize=10&search=E2E&sortBy=manageBy'
    $managers = @($byManager.Data.items | ForEach-Object { $_.manageBy })
    Add-Case 'IN-18' 'Sort by Manage By' 'the Religious Men rows (1) come before the Religious Women rows (2)' ($managers -join ',') (($managers -join ',') -eq '1,2,2,2' -or ($managers -join ',') -eq '1,1,2,2')

    $byStatus = Invoke-Api 'GET' 'Institute' 'GetInstitutes' $null $token '?pageNumber=1&pageSize=10&search=E2E&sortBy=isActive&sortDescending=true'
    Add-Case 'IN-19' 'Sort by Status descending' '200 and the Active rows first' "$($byStatus.Status) first active $($byStatus.Data.items[0].isActive)" ($byStatus.Status -eq 200 -and $byStatus.Data.items[0].isActive -eq $true)

    $byCode = Invoke-Api 'GET' 'Institute' 'GetInstitutes' $null $token '?pageNumber=1&pageSize=10&search=E2E-04'
    Add-Case 'IN-20' 'Search by the start of the id' '1 row, Gamma' "total $($byCode.Data.totalCount) $($byCode.Data.items[0].name)" ($byCode.Data.totalCount -eq 1 -and $byCode.Data.items[0].name -eq 'Etoe Institute Gamma')

    $bySuffix = Invoke-Api 'GET' 'Institute' 'GetInstitutes' $null $token '?pageNumber=1&pageSize=10&search=Gamma'
    Add-Case 'IN-21' 'Search is a prefix search (a word in the middle does not match)' 'total 0' "total $($bySuffix.Data.totalCount)" ($bySuffix.Data.totalCount -eq 0)
    #endregion

    #region Validation answers 400 before the action runs
    $before = [int](Invoke-Sql "SELECT COUNT(*) FROM Diocese.Institute WHERE DioceseId = $dioceseId AND Code LIKE N'E2E-%'")
    $emptyBody = Invoke-Api 'POST' 'Institute' 'SaveInstitute' @{ code = ''; name = ''; manageBy = 0; isActive = $true } $token
    Add-Case 'IN-22' 'An empty form' '400 with the three required messages' "$($emptyBody.Status) $($emptyBody.Raw)" ($emptyBody.Status -eq 400 -and $emptyBody.Raw -match 'Institute Id Is Required' -and $emptyBody.Raw -match 'Institute Name Is Required' -and $emptyBody.Raw -match 'Manage By Is Required')
    $digits = Add-Institute $token 'E2E-06' 'Etoe Institute 2'
    Add-Case 'IN-23' 'A name with a digit' '400 Institute Name Cannot Contain Digits.' "$($digits.Status) $($digits.Raw)" ($digits.Status -eq 400 -and $digits.Raw -match 'Institute Name Cannot Contain Digits')
    $longCode = Add-Institute $token 'E2E-0123456789ABC' 'Etoe Institute Long'
    Add-Case 'IN-24' 'An id of 16 characters' '400 Institute Id Is Too Long.' "$($longCode.Status) $($longCode.Raw)" ($longCode.Status -eq 400 -and $longCode.Raw -match 'Institute Id Is Too Long')
    $badManager = Add-Institute $token 'E2E-07' 'Etoe Institute Manager' 3
    Add-Case 'IN-25' 'Manage By outside Religious Men and Religious Women' '400 Manage By Is Required.' "$($badManager.Status) $($badManager.Raw)" ($badManager.Status -eq 400 -and $badManager.Raw -match 'Manage By Is Required')
    $updateNoId = Invoke-Api 'PUT' 'Institute' 'UpdateInstitute' @{ id = 0; code = 'E2E-01'; name = 'Etoe Institute Alpha Renamed'; manageBy = 1; isActive = $true } $token
    Add-Case 'IN-26' 'An update without an institute id' '400 Institute Is Required.' "$($updateNoId.Status) $($updateNoId.Raw)" ($updateNoId.Status -eq 400 -and $updateNoId.Raw -match 'Institute Is Required')
    $badPage = Invoke-Api 'GET' 'Institute' 'GetInstitutes' $null $token '?pageNumber=0&pageSize=10'
    $hugePage = Invoke-Api 'GET' 'Institute' 'GetInstitutes' $null $token '?pageNumber=1&pageSize=5000'
    Add-Case 'IN-27' 'Page number 0 and a page size over the limit' '400 and 400' "$($badPage.Status) and $($hugePage.Status)" ($badPage.Status -eq 400 -and $hugePage.Status -eq 400)
    $after = [int](Invoke-Sql "SELECT COUNT(*) FROM Diocese.Institute WHERE DioceseId = $dioceseId AND Code LIKE N'E2E-%'")
    Add-Case 'IN-28' 'No refused request saved anything' "$before rows" "$after rows" ($after -eq $before)
    #endregion

    #region Delete
    $delete = Invoke-Api 'DELETE' 'Institute' 'DeleteInstitute' $null $token "?id=$betaId"
    Add-Case 'IN-29' 'Delete an institute' '200 Deleted Successfully.' "$($delete.Status) $($delete.Message)" ($delete.Status -eq 200 -and $delete.Message -eq 'Deleted Successfully.')
    $soft = Invoke-Sql "SELECT CAST(IsDeleted AS varchar(1)) + '|' + CAST(UpdatedBy AS varchar(12)) FROM Diocese.Institute WHERE Id = $betaId"
    Add-Case 'IN-30' 'The row is soft deleted and stamped' "1|$adminId" "$soft" ($soft -eq "1|$adminId")
    $again = Invoke-Api 'DELETE' 'Institute' 'DeleteInstitute' $null $token "?id=$betaId"
    Add-Case 'IN-31' 'Delete it again' '404 No Record Found.' "$($again.Status) $($again.Message)" ($again.Status -eq 404 -and $again.Message -eq 'No Record Found.')
    $goneGet = Invoke-Api 'GET' 'Institute' 'GetInstitute' $null $token "?id=$betaId"
    $listAfter = Invoke-Api 'GET' 'Institute' 'GetInstitutes' $null $token '?pageNumber=1&pageSize=10&search=E2E'
    Add-Case 'IN-32' 'A deleted institute is neither served nor listed' 'get 404, total 3' "get $($goneGet.Status), total $($listAfter.Data.totalCount)" ($goneGet.Status -eq 404 -and $listAfter.Data.totalCount -eq 3)
    $reuse = Add-Institute $token 'E2E-03' 'Etoe Institute Beta' 2 $true
    Add-Case 'IN-33' 'The id and the name of a deleted institute can be used again' '201' "$($reuse.Status)" ($reuse.Status -eq 201)
    $missingDelete = Invoke-Api 'DELETE' 'Institute' 'DeleteInstitute' $null $token '?id=2147483000'
    Add-Case 'IN-34' 'Delete an institute that does not exist' '404' "$($missingDelete.Status)" ($missingDelete.Status -eq 404)
    #endregion

    #region Another diocese is out of reach
    $other = Invoke-Sql "SELECT TOP 1 Id FROM dbo.Diocese WHERE Id <> $dioceseId ORDER BY Id"
    if ($other -and "$other" -match '^\d+$')
    {
        $otherInstituteId = [int](Invoke-Sql "INSERT INTO Diocese.Institute (DioceseId, Code, Name, ManageBy, IsActive) VALUES ($([int]$other), N'E2E-X1', N'Etoe Institute Foreign', 1, 1); SELECT CAST(SCOPE_IDENTITY() AS int)")
        $foreignGet = Invoke-Api 'GET' 'Institute' 'GetInstitute' $null $token "?id=$otherInstituteId"
        $foreignUpdate = Invoke-Api 'PUT' 'Institute' 'UpdateInstitute' @{ id = $otherInstituteId; code = 'E2E-X1'; name = 'Etoe Institute Hijacked'; manageBy = 1; isActive = $true } $token
        $foreignDelete = Invoke-Api 'DELETE' 'Institute' 'DeleteInstitute' $null $token "?id=$otherInstituteId"
        $foreignRow = Invoke-Sql "SELECT Name + '|' + CAST(IsDeleted AS varchar(1)) FROM Diocese.Institute WHERE Id = $otherInstituteId"
        $foreignList = Invoke-Api 'GET' 'Institute' 'GetInstitutes' $null $token '?pageNumber=1&pageSize=50&search=E2E'
        Add-Case 'IN-35' 'An institute of another diocese cannot be read, changed, deleted or listed' 'get 404, put 404, delete 404, row untouched, not in the list' "$($foreignGet.Status) $($foreignUpdate.Status) $($foreignDelete.Status) $foreignRow" ($foreignGet.Status -eq 404 -and $foreignUpdate.Status -eq 404 -and $foreignDelete.Status -eq 404 -and $foreignRow -eq 'Etoe Institute Foreign|0' -and -not (@($foreignList.Data.items | ForEach-Object { $_.code }) -contains 'E2E-X1'))
    }
    #endregion

    #region Rights are enforced on the server
    Set-Right $dioceseId $roleId 2
    $roGet = Invoke-Api 'GET' 'Institute' 'GetInstitutes' $null $token '?pageNumber=1&pageSize=10'
    $roOne = Invoke-Api 'GET' 'Institute' 'GetInstitute' $null $token "?id=$alphaId"
    $roPost = Add-Institute $token 'E2E-08' 'Etoe Institute Readonly'
    $roPut = Invoke-Api 'PUT' 'Institute' 'UpdateInstitute' @{ id = $alphaId; code = 'E2E-01'; name = 'Etoe Institute Changed'; manageBy = 1; isActive = $true } $token
    $roDelete = Invoke-Api 'DELETE' 'Institute' 'DeleteInstitute' $null $token "?id=$alphaId"
    $roName = Invoke-Sql "SELECT Name + '|' + CAST(IsDeleted AS varchar(1)) FROM Diocese.Institute WHERE Id = $alphaId"
    Add-Case 'IN-36' 'Read Only: reads work, every change is refused and nothing changes' 'list 200, get 200, post 403, put 403, delete 403, row untouched' "$($roGet.Status) $($roOne.Status) $($roPost.Status) $($roPut.Status) $($roDelete.Status) $roName" ($roGet.Status -eq 200 -and $roOne.Status -eq 200 -and $roPost.Status -eq 403 -and $roPut.Status -eq 403 -and $roDelete.Status -eq 403 -and $roName -eq 'Etoe Institute Alpha Renamed|0')

    Set-Right $dioceseId $roleId 0
    $denyList = Invoke-Api 'GET' 'Institute' 'GetInstitutes' $null $token '?pageNumber=1&pageSize=10'
    $denyOne = Invoke-Api 'GET' 'Institute' 'GetInstitute' $null $token "?id=$alphaId"
    Add-Case 'IN-37' 'Deny: even reading is refused' 'list 403 and get 403' "$($denyList.Status) $($denyOne.Status)" ($denyList.Status -eq 403 -and $denyOne.Status -eq 403)
    #endregion
}
finally
{
    #region Clean up
    if ($dioceseId)
    {
        if ($otherInstituteId) { Invoke-Sql "DELETE FROM Diocese.Institute WHERE Id = $otherInstituteId" | Out-Null }
        if ($null -ne $rightBefore -and "$rightBefore" -ne '') { Set-Right $dioceseId $roleId ([int]$rightBefore) }
        else { Invoke-Sql "DELETE FROM Diocese.ModuleRight WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = $featureId" | Out-Null }
        Invoke-Sql "DELETE FROM Diocese.Institute WHERE DioceseId = $dioceseId AND Code LIKE N'E2E-%'" | Out-Null
    }
    #endregion
}

$results | Select-Object Id, Status, Case, @{ n = 'Actual'; e = { $a = [string]$_.Actual; if ($a.Length -gt 80) { $a.Substring(0, 80) + '...' } else { $a } } } | Format-Table -AutoSize | Out-String -Width 250 | Write-Host
$failed = @($results | Where-Object { $_.Status -ne 'Pass' })
Write-Host "Cases: $($results.Count), passed: $($results.Count - $failed.Count), failed: $($failed.Count)"
foreach ($f in $failed) { Write-Host ("FAIL $($f.Id): expected [$($f.Expected)] actual [$($f.Actual)]") }
if ($failed.Count -gt 0) { exit 1 }
