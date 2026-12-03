# End-to-end checks of Event phase 1 (support data: the 8 per-organisation lists, countries and states) against a running Event API on the
# legacy database optionccom_ed (script 105_Event_SupportData_LegacyED.sql; sign-in and rights of script 104). Usage (the API must be running):
#   powershell -File e2e-phase1-ed.ps1 [-BaseUrl https://localhost:5085]            direct (Visual Studio https profile)
#   powershell -File e2e-phase1-ed.ps1 -BaseUrl http://localhost:5080/event          through the gateway
# Database access: ConnectionStrings:ConnString from the environment or the Event API user-secrets (SQL login, Get-EventConnectionString.ps1; no longer in appsettings.Development.json); the password travels only in the
# SQLCMDPASSWORD environment variable and nothing secret is printed. The script runs no DDL: it INSERTs and DELETEs fictional fixture rows only
# (organisations "E2E Org P1 <tag> ...", accounts <tag>.*@e2e.catholicconnect.local with random passwords, one dbo.Event row to make a list row
# "in use") and deletes every one of them, by its own tag, in the finally block. dbo.UserDetails is never UPDATEd (SSO triggers): rows are only
# inserted and deleted. The only UPDATE is of the licence end date of the script's own fixture organisation (case E1-75, dbo.Organizations has no trigger).
# Tenant on optionccom_ed: the organisation (dbo.Organizations.OrganizationId) travels in the ParishId slot; the only role is 2 (Event Manager) with
# Read/Write on every active page (script 104). Read Only does not exist there (N/A rows E1-60, E1-61, E1-72); the Deny cases are real, with validly
# signed forged tokens (JWTSetting key read from appsettings.Development.json into a variable, never printed or written) of fixture accounts that have
# no right (EMSRoleId 3 / 1, IsEMSAccess 0): rows E1-59 to E1-79c. Fixture accounts are INSERTed and DELETEd only.
param([string]$BaseUrl = 'https://localhost:5085')

$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$settings = Get-Content (Join-Path $repo 'Source\Backend\src\Services\Event\CatholicConnect.Event.API\appsettings.Development.json') -Raw | ConvertFrom-Json
. (Join-Path $PSScriptRoot '..\Get-EventConnectionString.ps1')
$parts = @{}
foreach ($pair in (Get-EventConnectionString $repo).Split(';')) { if ($pair -match '^\s*([^=]+)=(.*)$') { $parts[$Matches[1].Trim().ToLower()] = $Matches[2].Trim() } }
$Server = $parts['server']; $Database = $parts['database']; $SqlUser = $parts['user id']; $env:SQLCMDPASSWORD = $parts['password']

function Invoke-Sql([string]$query)
{
    $output = & sqlcmd -S $Server -U $SqlUser -d $Database -C -I -b -W -h -1 -s '|' -Q "SET NOCOUNT ON; $query"
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $output" }
    return $output
}

$results = New-Object System.Collections.Generic.List[object]
function Add-Case([string]$id, [string]$case, [string]$expected, [string]$actual, [bool]$pass)
{
    $results.Add([pscustomobject]@{ Id = $id; Status = $(if ($pass) { 'Pass' } else { 'Fail' }); Case = $case; Expected = $expected; Actual = $actual })
}
function Add-Na([string]$id, [string]$case, [string]$reason)
{
    $results.Add([pscustomobject]@{ Id = $id; Status = 'N/A'; Case = $case; Expected = ''; Actual = $reason })
}

function Invoke-Api([string]$method, [string]$controller, [string]$action, [string]$query, $body, [string]$token)
{
    $uri ="$BaseUrl/api/v1/$controller/$action"
    if ($query) { $uri = "${uri}?$query" }
    # Transport: curl.exe. Windows PowerShell 5.1 (Invoke-WebRequest) stops connecting to the https dev server for the rest of the process after the
    # first 403 answer (SendFailure on every later request, with or without a token), which hid every case after a refusal.
    $out = [IO.Path]::GetTempFileName(); $in = $null
    $curlArgs = @('-sk', '--max-time', '60', '-X', $method, '-o', $out, '-w', '%{http_code}')
    if ($token) { $curlArgs += @('-H', "Authorization: Bearer $token") }
    if ($null -ne $body)
    {
        $in = [IO.Path]::GetTempFileName()
        [IO.File]::WriteAllText($in, ($body | ConvertTo-Json -Compress), (New-Object Text.UTF8Encoding($false)))
        $curlArgs += @('-H', 'Content-Type: application/json', '--data-binary', "@$in")
    }
    $curlArgs += $uri
    try
    {
        $code = & curl.exe @curlArgs
        if ($LASTEXITCODE -ne 0) { throw "curl failed with exit code $LASTEXITCODE for $method $action" }
        $status = [int]$code
        $raw = [IO.File]::ReadAllText($out)
    }
    finally
    {
        Remove-Item $out -ErrorAction SilentlyContinue
        if ($in) { Remove-Item $in -ErrorAction SilentlyContinue }
    }
    $parsed = $null
    if ($raw) { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = $status; Raw = $raw; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }) }
}

function Get-List([int]$node, [string]$token, [string]$extra = '') { return Invoke-Api 'GET' 'SupportData' 'GetSupportData' "nodeId=$node$extra" $null $token }
function Save-Row([int]$node, [string]$name, [string]$token) { return Invoke-Api 'POST' 'SupportData' 'SaveSupportData' '' @{ nodeId = $node; name = $name } $token }
function Get-Names($response) { return @($response.Data.items | ForEach-Object { $_.name }) }
function New-Password { return "E2e!$(-join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) }))$(Get-Random -Minimum 100 -Maximum 999)Aa" }
function Get-One([string]$query) { return (Invoke-Sql $query | Select-Object -Last 1).Trim() }

function ConvertTo-Base64Url([byte[]]$bytes) { return [Convert]::ToBase64String($bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_') }
# A validly signed access token with the claim shape of the Event JwtTokenGenerator (HS256, ASCII key, issuer and audience of JWTSetting).
function New-ForgedToken([string]$key, [int]$userId, [string]$email, [int]$roleId, [int]$orgId)
{
    $utf8 = New-Object Text.UTF8Encoding($false)
    $now = [int][Math]::Floor(([DateTime]::UtcNow - [DateTime]'1970-01-01').TotalSeconds)
    $payload = [ordered]@{ UserId = "$userId"; UserName = $email; Email = $email; FirstName = 'E2E'; LastName = 'Forged'; RoleId = "$roleId"; DioceseId = '0'; ParishId = "$orgId"; nbf = $now; iat = $now; exp = $now + 600; iss = $jwtIssuer; aud = $jwtAudience }
    $head = ConvertTo-Base64Url ($utf8.GetBytes('{"alg":"HS256","typ":"JWT"}'))
    $body = ConvertTo-Base64Url ($utf8.GetBytes(($payload | ConvertTo-Json -Compress)))
    $hmac = New-Object Security.Cryptography.HMACSHA256 (, [Text.Encoding]::ASCII.GetBytes($key))
    $sig = ConvertTo-Base64Url ($hmac.ComputeHash($utf8.GetBytes("$head.$body")))
    return "$head.$body.$sig"
}
# Every action a token can reach, answered by status (the account has no right: all must be 403 and nothing written).
function Invoke-DenyMatrix([string]$token, [int]$rowId)
{
    $save = Save-Row 1 'Deny Hall' $token
    return [ordered]@{
        list = (Get-List 1 $token).Status
        get = (Invoke-Api 'GET' 'SupportData' 'GetSupportDataById' "nodeId=1&id=$rowId" $null $token).Status
        save = $save.Status
        update = (Invoke-Api 'PUT' 'SupportData' 'UpdateSupportData' "id=$rowId" @{ nodeId = 1; name = 'Deny Rename' } $token).Status
        delete = (Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' "nodeId=1&id=$rowId" $null $token).Status
        catList = (Get-List 2 $token).Status
        catSave = (Save-Row 2 'Deny Category' $token).Status
        countries = (Invoke-Api 'GET' 'SupportData' 'GetCountries' '' $null $token).Status
        states = (Invoke-Api 'GET' 'SupportData' 'GetStates' '' $null $token).Status
        saveMessage = $save.Message
    }
}
$jwtKey = $settings.JWTSetting.SecurityKey; $jwtIssuer = $settings.JWTSetting.Issuer; $jwtAudience = $settings.JWTSetting.Audience

$tag = "p1e$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$orgName = "E2E Org P1 $tag"
$passAdmin = New-Password; $passOther = New-Password
$mail = @{ admin = "$tag.admin$domain"; admin2 = "$tag.adminb$domain"; expired = "$tag.expired$domain"; d1 = "$tag.d1$domain"; d2 = "$tag.d2$domain"; role3 = "$tag.role3$domain"; role1 = "$tag.role1$domain"; noems = "$tag.noems$domain" }
$eventName = "E2E Ev $tag"

try
{
    #region Setup: org A and B (current licence), C (expired), D (current licence, for the mid-session cases); an organiser (role 2) in each
    $setup = @"
DECLARE @pa varbinary(512), @po varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pa OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passOther', @PasswordEncrypted = @po OUTPUT;
INSERT INTO dbo.Organizations (OrganizationName, IsEMSAccess, IsDMSAccess, DMSStartDate, DMSEndDate) VALUES ('$orgName A', 1, 0, DATEADD(day, -1, CAST(GETDATE() AS date)), DATEADD(day, 30, CAST(GETDATE() AS date)));
DECLARE @A int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Organizations (OrganizationName, IsEMSAccess, IsDMSAccess, DMSStartDate, DMSEndDate) VALUES ('$orgName B', 1, 0, DATEADD(day, -1, CAST(GETDATE() AS date)), DATEADD(day, 30, CAST(GETDATE() AS date)));
DECLARE @B int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Organizations (OrganizationName, IsEMSAccess, IsDMSAccess, DMSStartDate, DMSEndDate) VALUES ('$orgName C', 1, 0, DATEADD(day, -60, CAST(GETDATE() AS date)), DATEADD(day, -10, CAST(GETDATE() AS date)));
DECLARE @C int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Organizations (OrganizationName, IsEMSAccess, IsDMSAccess, DMSStartDate, DMSEndDate) VALUES ('$orgName D', 1, 0, DATEADD(day, -1, CAST(GETDATE() AS date)), DATEADD(day, 30, CAST(GETDATE() AS date)));
DECLARE @D int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, CreatedDate, CreatedBy, IsEMSAccess, EMSRoleId, IsDeleted) VALUES
 (@A, 0, 'E2E', 'Admin',   '$($mail.admin)',   @pa, GETDATE(), 0, 1, 2, 0),
 (@B, 0, 'E2E', 'AdminB',  '$($mail.admin2)',  @pa, GETDATE(), 0, 1, 2, 0),
 (@C, 0, 'E2E', 'Expired', '$($mail.expired)', @po, GETDATE(), 0, 1, 2, 0),
 (@D, 0, 'E2E', 'DOne',    '$($mail.d1)',      @po, GETDATE(), 0, 1, 2, 0),
 (@D, 0, 'E2E', 'DTwo',    '$($mail.d2)',      @po, GETDATE(), 0, 1, 2, 0);
SELECT CAST(@A AS varchar(12)) + '|' + CAST(@B AS varchar(12)) + '|' + CAST(@C AS varchar(12)) + '|' + CAST(@D AS varchar(12)) + '|' + CAST((SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.admin)') AS varchar(12));
"@
    $ids = (Invoke-Sql $setup | Select-Object -Last 1).Split('|')
    $orgA = [int]$ids[0]; $orgB = [int]$ids[1]; $orgC = [int]$ids[2]; $orgD = [int]$ids[3]; $adminId = [int]$ids[4]

    $adminToken = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin; password = $passAdmin } '').Data.token
    $admin2Token = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin2; password = $passAdmin } '').Data.token
    Add-Case 'E1-00' 'Setup: two organiser sign-ins give tokens' 'two tokens' "admin=$([bool]$adminToken) adminB=$([bool]$admin2Token)" ($adminToken -and $admin2Token)
    if (-not ($adminToken -and $admin2Token)) { throw 'No token: the Event API is not answering the sign-in as expected; the rest is skipped.' }
    #endregion

    #region Anonymous
    $r = Invoke-Api 'GET' 'SupportData' 'GetSupportData' 'nodeId=1' $null ''
    Add-Case 'E1-01' 'List without a token' '401' "$($r.Status)" ($r.Status -eq 401)
    $r = Invoke-Api 'POST' 'SupportData' 'SaveSupportData' '' @{ nodeId = 1; name = 'Anon' } ''
    Add-Case 'E1-02' 'Save without a token' '401' "$($r.Status)" ($r.Status -eq 401)
    $r = Invoke-Api 'GET' 'SupportData' 'GetCountries' '' $null ''
    Add-Case 'E1-03' 'Countries without a token' '401' "$($r.Status)" ($r.Status -eq 401)
    $r = Invoke-Api 'GET' 'SupportData' 'GetStates' '' $null ''
    Add-Case 'E1-04' 'States without a token' '401' "$($r.Status)" ($r.Status -eq 401)
    $r = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' 'nodeId=1&id=1' $null ''
    Add-Case 'E1-05' 'Delete without a token' '401' "$($r.Status)" ($r.Status -eq 401)
    #endregion

    #region Seed of the default sets
    $r = Get-List 1 $adminToken
    $names = Get-Names $r
    Add-Case 'E1-06' 'First list of Locations copies the default set' '200, Church / Online / Parish Hall, total 3' "$($r.Status) $($names -join ', ') total=$($r.Data.totalCount)" ($r.Status -eq 200 -and ($names -join ',') -eq 'Church,Online,Parish Hall' -and $r.Data.totalCount -eq 3 -and $r.Message -eq 'Data retrieved successfully.')
    $r = Get-List 1 $adminToken
    Add-Case 'E1-07' 'Second list does not copy the defaults again' 'total 3' "total=$($r.Data.totalCount)" ($r.Data.totalCount -eq 3)
    $expected = @{ 2 = 4; 3 = 5; 4 = 4; 5 = 2; 6 = 4; 7 = 4; 8 = 4 }
    $actual = @(); $ok = $true
    foreach ($n in 2..8) { $c = (Get-List $n $adminToken).Data.totalCount; $actual += "$n=$c"; if ($c -ne $expected[$n]) { $ok = $false } }
    Add-Case 'E1-08' 'Default set size of the other seven nodes' '2=4 3=5 4=4 5=2 6=4 7=4 8=4' ($actual -join ' ') $ok
    $dbSeed = Get-One "SELECT COUNT(*) FROM Event.SupportDataSeed WHERE OrgId = $orgA"
    Add-Case 'E1-09' 'One seed marker per node of the organisation' '8' $dbSeed ($dbSeed -eq '8')
    #endregion

    #region Save, get, duplicate, update, delete
    $r = Save-Row 1 'Chapel' $adminToken
    $chapelId = [int]$r.Data
    Add-Case 'E1-10' 'Save a row' '201 Saved successfully., new id' "$($r.Status) $($r.Message) id=$chapelId" ($r.Status -eq 201 -and $r.Message -eq 'Saved successfully.' -and $chapelId -gt 0)
    $createdBy = Get-One "SELECT CAST(CreatedBy AS varchar(12)) FROM Event.SupportData WHERE Id = $chapelId"
    Add-Case 'E1-11' 'CreatedBy is the signed-in user (never from the request)' "CreatedBy $adminId" "CreatedBy $createdBy" ($createdBy -eq "$adminId")
    $r = Save-Row 1 'chapel' $adminToken
    Add-Case 'E1-12' 'Save a duplicate name (other case)' '409 A record with this name already exists.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'A record with this name already exists.')
    $r = Save-Row 2 'Chapel' $adminToken
    Add-Case 'E1-13' 'The same name in another node is allowed' '201' "$($r.Status)" ($r.Status -eq 201)
    $r = Save-Row 1 '  Padded Name  ' $adminToken
    $paddedId = [int]$r.Data
    $g = Invoke-Api 'GET' 'SupportData' 'GetSupportDataById' "nodeId=1&id=$paddedId" $null $adminToken
    Add-Case 'E1-14' 'The name is trimmed' "'Padded Name'" "'$($g.Data.name)'" ($r.Status -eq 201 -and $g.Data.name -eq 'Padded Name')
    $r = Save-Row 1 "St. Mary's Hall - North & East" $adminToken
    Add-Case 'E1-15' 'A name with the allowed punctuation' '201' "$($r.Status)" ($r.Status -eq 201)

    $r = Invoke-Api 'GET' 'SupportData' 'GetSupportDataById' "nodeId=1&id=$chapelId" $null $adminToken
    Add-Case 'E1-16' 'Get by id' '200, Chapel, node 1' "$($r.Status) $($r.Data.name) node=$($r.Data.nodeId)" ($r.Status -eq 200 -and $r.Data.name -eq 'Chapel' -and $r.Data.nodeId -eq 1)
    $r = Invoke-Api 'GET' 'SupportData' 'GetSupportDataById' "nodeId=3&id=$chapelId" $null $adminToken
    Add-Case 'E1-17' 'Get by id with another node' '404 No record found.' "$($r.Status) $($r.Message)" ($r.Status -eq 404 -and $r.Message -eq 'No record found.')

    $r = Invoke-Api 'PUT' 'SupportData' 'UpdateSupportData' "id=$chapelId" @{ nodeId = 1; name = 'Side Chapel' } $adminToken
    Add-Case 'E1-18' 'Update (rename)' '200 Updated successfully.' "$($r.Status) $($r.Message)" ($r.Status -eq 200 -and $r.Message -eq 'Updated successfully.')
    $g = Invoke-Api 'GET' 'SupportData' 'GetSupportDataById' "nodeId=1&id=$chapelId" $null $adminToken
    $updatedBy = Get-One "SELECT CAST(UpdatedBy AS varchar(12)) FROM Event.SupportData WHERE Id = $chapelId"
    Add-Case 'E1-19' 'The new name is stored and UpdatedBy is the user' "Side Chapel, UpdatedBy $adminId" "$($g.Data.name), UpdatedBy $updatedBy" ($g.Data.name -eq 'Side Chapel' -and $updatedBy -eq "$adminId")
    $r = Invoke-Api 'PUT' 'SupportData' 'UpdateSupportData' "id=$chapelId" @{ nodeId = 1; name = 'church' } $adminToken
    Add-Case 'E1-20' 'Update to a name that exists' '409' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'A record with this name already exists.')
    $r = Invoke-Api 'PUT' 'SupportData' 'UpdateSupportData' "id=$chapelId" @{ nodeId = 1; name = 'Side Chapel' } $adminToken
    Add-Case 'E1-21' 'Update to its own name' '200' "$($r.Status)" ($r.Status -eq 200)
    $r = Invoke-Api 'PUT' 'SupportData' 'UpdateSupportData' 'id=99999999' @{ nodeId = 1; name = 'Nothing' } $adminToken
    Add-Case 'E1-22' 'Update a row that does not exist' '404 No record found.' "$($r.Status) $($r.Message)" ($r.Status -eq 404 -and $r.Message -eq 'No record found.')
    $r = Invoke-Api 'PUT' 'SupportData' 'UpdateSupportData' "id=$chapelId" @{ nodeId = 3; name = 'Wrong Node' } $adminToken
    Add-Case 'E1-23' 'Update with the wrong node' '404' "$($r.Status)" ($r.Status -eq 404)

    $r = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' "nodeId=1&id=$chapelId" $null $adminToken
    Add-Case 'E1-24' 'Delete' '200 Deleted successfully.' "$($r.Status) $($r.Message)" ($r.Status -eq 200 -and $r.Message -eq 'Deleted successfully.')
    $g = Invoke-Api 'GET' 'SupportData' 'GetSupportDataById' "nodeId=1&id=$chapelId" $null $adminToken
    Add-Case 'E1-25' 'The deleted row is gone' '404' "$($g.Status)" ($g.Status -eq 404)
    $r = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' "nodeId=1&id=$chapelId" $null $adminToken
    Add-Case 'E1-26' 'Delete again' '404 No record found.' "$($r.Status) $($r.Message)" ($r.Status -eq 404 -and $r.Message -eq 'No record found.')
    #endregion

    #region Delete in use: a fixture row of dbo.Event (legacy table with foreign keys to Event.SupportData; INSERT/DELETE only, no DDL)
    $usedId = [int](Save-Row 1 'Used Row' $adminToken).Data
    $categoryRow = [int](Get-One "SELECT MIN(Id) FROM Event.SupportData WHERE OrgId = $orgA AND NodeId = 2")
    $statusRow = [int](Get-One "SELECT MIN(Id) FROM Event.SupportData WHERE OrgId = $orgA AND NodeId = 4 AND SystemKey IS NULL")
    Invoke-Sql "INSERT INTO dbo.Event (OrgId, Name, Description, StartsAtUtc, EndsAtUtc, TimeZoneId, LocationId, CategoryId, StatusId, CoordinatorUserId) VALUES ($orgA, N'$eventName', N'e2e', DATEADD(day, 30, SYSUTCDATETIME()), DATEADD(day, 31, SYSUTCDATETIME()), N'UTC', $usedId, $categoryRow, $statusRow, $adminId);" | Out-Null
    $r = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' "nodeId=1&id=$usedId" $null $adminToken
    Add-Case 'E1-27' 'Delete a row a foreign key refers to (a dbo.Event row uses it as Location)' '409 This record is in use and cannot be deleted.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'This record is in use and cannot be deleted.')
    $g = Invoke-Api 'GET' 'SupportData' 'GetSupportDataById' "nodeId=1&id=$usedId" $null $adminToken
    Add-Case 'E1-28' 'The row in use is still there' '200' "$($g.Status)" ($g.Status -eq 200)
    $r = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' "nodeId=2&id=$categoryRow" $null $adminToken
    Add-Case 'E1-28b' 'A category and a status a dbo.Event row uses are in use as well' '409 (category), then 409 (status)' "$($r.Status) / $((Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' "nodeId=4&id=$statusRow" $null $adminToken).Status)" ($r.Status -eq 409 -and (Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' "nodeId=4&id=$statusRow" $null $adminToken).Status -eq 409)
    Invoke-Sql "DELETE FROM dbo.Event WHERE OrgId = $orgA AND Name = N'$eventName';" | Out-Null
    $r = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' "nodeId=1&id=$usedId" $null $adminToken
    Add-Case 'E1-29' 'Once nothing refers to it the row is deleted' '200' "$($r.Status)" ($r.Status -eq 200)
    #endregion

    #region Invalid requests
    $r = Get-List 0 $adminToken
    Add-Case 'E1-30' 'List with node 0 (a node that maps to no feature: the right is checked before the query is validated, so 403)' '403' "$($r.Status)" ($r.Status -eq 403)
    $r = Get-List 9 $adminToken
    Add-Case 'E1-31' 'List with node 9 (no feature: 403 before validation)' '403' "$($r.Status)" ($r.Status -eq 403)
    $r = Save-Row 9 'Nine' $adminToken
    Add-Case 'E1-32' 'Save with node 9 (no feature: 403 before validation)' '403' "$($r.Status)" ($r.Status -eq 403)
    $r = Save-Row 1 '' $adminToken
    Add-Case 'E1-33' 'Save with an empty name' '400' "$($r.Status)" ($r.Status -eq 400)
    $r = Save-Row 1 '   ' $adminToken
    Add-Case 'E1-34' 'Save with a blank name' '400' "$($r.Status)" ($r.Status -eq 400)
    $r = Save-Row 1 ('a' * 51) $adminToken
    Add-Case 'E1-35' 'Save with a 51 character name' '400' "$($r.Status)" ($r.Status -eq 400)
    $r = Save-Row 1 ('a' * 50) $adminToken
    Add-Case 'E1-36' 'Save with a 50 character name' '201' "$($r.Status)" ($r.Status -eq 201)
    $r = Save-Row 1 'Hall 2' $adminToken
    Add-Case 'E1-37' 'Save with a digit in the name' '400' "$($r.Status)" ($r.Status -eq 400)
    $r = Save-Row 1 "x'; DROP TABLE Event.SupportData; --" $adminToken
    Add-Case 'E1-38' 'Save with SQL text in the name' '400 (and the table still exists)' "$($r.Status)" ($r.Status -eq 400)
    $r = Invoke-Api 'GET' 'SupportData' 'GetSupportDataById' 'nodeId=1&id=0' $null $adminToken
    Add-Case 'E1-39' 'Get by id with id 0' '400' "$($r.Status)" ($r.Status -eq 400)
    $r = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' 'nodeId=0&id=1' $null $adminToken
    Add-Case 'E1-40' 'Delete with node 0 (no feature: 403 before validation)' '403' "$($r.Status)" ($r.Status -eq 403)
    $r = Get-List 1 $adminToken '&pageSize=0'
    Add-Case 'E1-41' 'List with page size 0' '400' "$($r.Status)" ($r.Status -eq 400)
    $r = Get-List 1 $adminToken '&pageNumber=0'
    Add-Case 'E1-42' 'List with page number 0' '400' "$($r.Status)" ($r.Status -eq 400)
    $r = Get-List 1 $adminToken '&sortBy=name;drop'
    Add-Case 'E1-43' 'List with a sort column that holds SQL characters' '400' "$($r.Status)" ($r.Status -eq 400)
    $t = Get-One "SELECT CASE WHEN OBJECT_ID(N'Event.SupportData') IS NOT NULL THEN 1 ELSE 0 END"
    Add-Case 'E1-44' 'The table still exists after the injection attempt' '1' $t ($t -eq '1')
    #endregion

    #region Paging, search and sort
    foreach ($n in 'Alpha', 'Bravo', 'Charlie', 'Delta', 'Echo') { Save-Row 7 "Zz $n" $adminToken | Out-Null }
    $r = Get-List 7 $adminToken '&search=Zz&pageSize=2&pageNumber=1'
    $p1 = Get-Names $r
    $r2 = Get-List 7 $adminToken '&search=Zz&pageSize=2&pageNumber=2'
    $p2 = Get-Names $r2
    Add-Case 'E1-45' 'Prefix search with paging, pages 1 and 2' 'Zz Alpha, Zz Bravo / Zz Charlie, Zz Delta, total 5' "$($p1 -join ', ') / $($p2 -join ', ') total=$($r.Data.totalCount) pages=$($r.Data.totalPages)" (($p1 -join ',') -eq 'Zz Alpha,Zz Bravo' -and ($p2 -join ',') -eq 'Zz Charlie,Zz Delta' -and $r.Data.totalCount -eq 5 -and $r.Data.totalPages -eq 3)
    $r = Get-List 7 $adminToken '&search=Zz&pageSize=2&pageNumber=1&sortDescending=true'
    Add-Case 'E1-46' 'Sort by name descending' 'Zz Echo, Zz Delta' "$((Get-Names $r) -join ', ')" (((Get-Names $r) -join ',') -eq 'Zz Echo,Zz Delta')
    $r = Get-List 7 $adminToken '&search=zz%20c'
    Add-Case 'E1-47' 'Search is by prefix and not case sensitive' 'Zz Charlie only' "$((Get-Names $r) -join ', ')" (((Get-Names $r) -join ',') -eq 'Zz Charlie')
    $r = Get-List 7 $adminToken '&search=Charlie'
    Add-Case 'E1-48' 'A word inside a name does not match (prefix only)' 'no row' "total=$($r.Data.totalCount)" ($r.Data.totalCount -eq 0)
    $r = Get-List 7 $adminToken '&pageNumber=99&pageSize=10'
    Add-Case 'E1-49' 'A page past the end' '200, no items, total unchanged' "$($r.Status) items=$(@($r.Data.items).Count) total=$($r.Data.totalCount)" ($r.Status -eq 200 -and @($r.Data.items).Count -eq 0 -and $r.Data.totalCount -ge 9)
    #endregion

    #region Isolation between two organisations
    $r = Get-List 1 $admin2Token
    $names2 = Get-Names $r
    Add-Case 'E1-50' 'Organisation B sees its own default set only' 'Church / Online / Parish Hall, total 3' "$($names2 -join ', ') total=$($r.Data.totalCount)" (($names2 -join ',') -eq 'Church,Online,Parish Hall' -and $r.Data.totalCount -eq 3)
    $p2Row = [int](($r.Data.items | Select-Object -First 1).id)
    $r = Invoke-Api 'GET' 'SupportData' 'GetSupportDataById' "nodeId=1&id=$p2Row" $null $adminToken
    Add-Case 'E1-51' 'Organisation A reads a row of organisation B' '404' "$($r.Status)" ($r.Status -eq 404)
    $r = Invoke-Api 'PUT' 'SupportData' 'UpdateSupportData' "id=$p2Row" @{ nodeId = 1; name = 'Hijacked' } $adminToken
    Add-Case 'E1-52' 'Organisation A renames a row of organisation B' '404' "$($r.Status)" ($r.Status -eq 404)
    $r = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' "nodeId=1&id=$p2Row" $null $adminToken
    Add-Case 'E1-53' 'Organisation A deletes a row of organisation B' '404' "$($r.Status)" ($r.Status -eq 404)
    $still = Get-One "SELECT Name FROM Event.SupportData WHERE Id = $p2Row"
    Add-Case 'E1-54' 'The row of organisation B is unchanged' 'its original name' "$still" ($still -ne 'Hijacked' -and $still)
    $r = Save-Row 1 'Church' $admin2Token
    Add-Case 'E1-55' 'Organisation B saves a name organisation A also has' '409 (its own list has Church)' "$($r.Status)" ($r.Status -eq 409)
    $r = Save-Row 7 'Zz Alpha' $admin2Token
    Add-Case 'E1-56' 'Organisation B saves a name only organisation A has' '201' "$($r.Status)" ($r.Status -eq 201)
    $r = Get-List 7 $admin2Token '&search=Zz'
    Add-Case 'E1-57' 'Organisation B does not see the rows of organisation A' 'only Zz Alpha' "$((Get-Names $r) -join ', ')" (((Get-Names $r) -join ',') -eq 'Zz Alpha')
    $r = Invoke-Api 'POST' 'SupportData' 'SaveSupportData' '' @{ nodeId = 1; name = 'Body Org'; parishId = $orgA; orgId = $orgA; organizationId = $orgA } $admin2Token
    $rowOrg = Get-One "SELECT CAST(OrgId AS varchar(12)) FROM Event.SupportData WHERE Id = $([int]$r.Data)"
    Add-Case 'E1-58' 'An organisation id in the request body is ignored' "saved in organisation $orgB" "saved in organisation $rowOrg" ($rowOrg -eq "$orgB")
    #endregion

    #region Rights per node
    # Read Only (AccessRight 2) does not exist in the legacy rights model (script 104 gives 1 or 0), so the Read Only cases are N/A by design; the
    # Deny cases are real: a validly SIGNED token (forged here with the Development JWT key, never printed) of a fixture account the database says has
    # no EMS right (EMSRoleId 3, EMSRoleId 1, IsEMSAccess 0) but whose claims say RoleId 2 or 3 must be refused on every action, proving the right is
    # re-read from the database on each request and the token claim is not trusted.
    $roUnit = 'covered by the unit tests SupportDataAccessTests.NodeReadAction_ReadOnlyRole_Runs / NodeWriteAction_ReadOnlyRole_Gets403AndTheActionDoesNotRun / GlobalAction_ReadOnlyRole_RunsAndChecksItsOwnFeature (Event.API.Tests/Security) and by the scratch-database run e2e-phase1.ps1 E1-60..E1-73'
    $naWhy = "N/A by design: Read Only (AccessRight 2) does not exist in the legacy rights model (script 104 gives only 1 Read/Write or 0 Deny; no Event.ModuleRight on optionccom_ed); $roUnit."
    $pwDeny = New-Password
    Invoke-Sql @"
DECLARE @pd varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$pwDeny', @PasswordEncrypted = @pd OUTPUT;
INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, CreatedDate, CreatedBy, IsEMSAccess, EMSRoleId, IsDeleted) VALUES
 ($orgA, 0, 'E2E', 'Role3',  '$($mail.role3)',  @pd, GETDATE(), 0, 1, 3, 0),
 ($orgA, 0, 'E2E', 'Role1',  '$($mail.role1)',  @pd, GETDATE(), 0, 1, 1, 0),
 ($orgA, 0, 'E2E', 'NoEms',  '$($mail.noems)',  @pd, GETDATE(), 0, 0, 2, 0);
"@ | Out-Null
    $role3Id = [int](Get-One "SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.role3)'")
    $role1Id = [int](Get-One "SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.role1)'")
    $noEmsId = [int](Get-One "SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.noems)'")
    $signIn3 = Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.role3; password = $pwDeny } ''
    Add-Case 'E1-59' 'Setup: accounts without the organiser right (EMSRoleId 3, EMSRoleId 1, IsEMSAccess 0) cannot sign in for a token' '4xx and no token' "$($signIn3.Status) token=$([bool]$signIn3.Data.token)" ($signIn3.Status -ge 400 -and -not $signIn3.Data.token)

    $tok3c2 = New-ForgedToken $jwtKey $role3Id $mail.role3 2 $orgA
    $tok3c3 = New-ForgedToken $jwtKey $role3Id $mail.role3 3 $orgA
    $tok1c2 = New-ForgedToken $jwtKey $role1Id $mail.role1 2 $orgA
    $tokNoEms = New-ForgedToken $jwtKey $noEmsId $mail.noems 2 $orgA
    $tokAdminC2 = New-ForgedToken $jwtKey $adminId $mail.admin 2 $orgA
    $tokAdminC3 = New-ForgedToken $jwtKey $adminId $mail.admin 3 $orgA
    $tokWrongKey = New-ForgedToken ("$(New-Password)$(New-Password)$(New-Password)") $adminId $mail.admin 2 $orgA

    $r2 = Get-List 1 $tokAdminC2; $r3 = Get-List 1 $tokAdminC3
    Add-Case 'E1-76' 'Control: a forged token with the real shape and key of the ACTIVE organiser is accepted when it claims the held role 2 (proves the forging is valid) and refused when it claims role 3, a role the account does not hold (the claim grants nothing)' '200 and 403' "$($r2.Status) and $($r3.Status)" ($r2.Status -eq 200 -and $r3.Status -eq 403)
    $r = Get-List 1 $tokWrongKey
    Add-Case 'E1-79b' 'A token signed with another key is refused' '401' "$($r.Status)" ($r.Status -eq 401)

    $m = Invoke-DenyMatrix $tok3c2 $paddedId
    Add-Na 'E1-60' 'Read Only on Locations: list' $naWhy
    Add-Na 'E1-61' 'Read Only on Locations: get by id' $naWhy
    Add-Case 'E1-60b' 'Deny on Locations (account EMSRoleId 3, token claims RoleId 2): list' '403' "$($m.list)" ($m.list -eq 403)
    Add-Case 'E1-61b' 'Deny on Locations: get by id' '403' "$($m.get)" ($m.get -eq 403)
    Add-Case 'E1-62' 'Deny on Locations (the Read Only write case, real as Deny): save' '403' "$($m.save) $($m.saveMessage)" ($m.save -eq 403)
    Add-Case 'E1-63' 'Deny on Locations: update' '403' "$($m.update)" ($m.update -eq 403)
    Add-Case 'E1-64' 'Deny on Locations: delete' '403' "$($m.delete)" ($m.delete -eq 403)
    $still = Get-One "SELECT Name FROM Event.SupportData WHERE Id = $paddedId"
    $denyRows = Get-One "SELECT COUNT(*) FROM Event.SupportData WHERE OrgId = $orgA AND Name LIKE N'Deny %'"
    Add-Case 'E1-65' 'The refused writes changed nothing' "Padded Name, 0 'Deny %' rows" "$still, $denyRows rows" ($still -eq 'Padded Name' -and $denyRows -eq '0')
    Add-Case 'E1-66' 'Deny on Categories: list' '403' "$($m.catList)" ($m.catList -eq 403)
    Add-Case 'E1-67' 'Deny on Categories: save' '403' "$($m.catSave)" ($m.catSave -eq 403)
    $r = Save-Row 3 'Role Type' $adminToken
    $typeId = [int]$r.Data
    Add-Case 'E1-68' 'Read/Write on Event Types (the active organiser, another node): save' '201' "$($r.Status)" ($r.Status -eq 201)
    $r = Invoke-Api 'PUT' 'SupportData' 'UpdateSupportData' "id=$typeId" @{ nodeId = 3; name = 'Role Type Two' } $adminToken
    Add-Case 'E1-69' 'Read/Write on Event Types: update' '200' "$($r.Status)" ($r.Status -eq 200)
    $r = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' "nodeId=3&id=$typeId" $null $adminToken
    Add-Case 'E1-70' 'Read/Write on Event Types: delete' '200' "$($r.Status)" ($r.Status -eq 200)
    $r = Invoke-Api 'PUT' 'SupportData' 'UpdateSupportData' "id=$paddedId" @{ nodeId = 3; name = 'Cross Node' } $adminToken
    $stillCross = Get-One "SELECT Name FROM Event.SupportData WHERE Id = $paddedId"
    Add-Case 'E1-71' 'The node named in the body decides: a row of node 1 cannot be renamed through node 3' '404, row unchanged' "$($r.Status), '$stillCross'" ($r.Status -eq 404 -and $stillCross -eq 'Padded Name')
    Add-Na 'E1-72' 'Read Only on Countries: list' $naWhy
    Add-Case 'E1-72b' 'Deny on Countries: list' '403' "$($m.countries)" ($m.countries -eq 403)
    Add-Case 'E1-73' 'Deny on States: list' '403' "$($m.states)" ($m.states -eq 403)

    $m3 = Invoke-DenyMatrix $tok3c3 $paddedId
    Add-Case 'E1-77' 'Token of the EMSRoleId 3 account claiming RoleId 3: every action refused (list, get, save, update, delete, categories, countries, states)' 'all 403' "$($m3.Values -join ' ')" (@($m3.GetEnumerator() | Where-Object { $_.Key -ne 'saveMessage' -and $_.Value -ne 403 }).Count -eq 0)
    $m1 = Invoke-DenyMatrix $tok1c2 $paddedId
    Add-Case 'E1-78' 'Token of the EMSRoleId 1 account claiming RoleId 2: every action refused' 'all 403' "$($m1.Values -join ' ')" (@($m1.GetEnumerator() | Where-Object { $_.Key -ne 'saveMessage' -and $_.Value -ne 403 }).Count -eq 0)
    $m0 = Invoke-DenyMatrix $tokNoEms $paddedId
    Add-Case 'E1-79' 'Token of the account with IsEMSAccess 0 claiming RoleId 2: every action refused' 'all 403' "$($m0.Values -join ' ')" (@($m0.GetEnumerator() | Where-Object { $_.Key -ne 'saveMessage' -and $_.Value -ne 403 }).Count -eq 0)
    $stillAll = Get-One "SELECT Name FROM Event.SupportData WHERE Id = $paddedId"
    $denyAll = Get-One "SELECT COUNT(*) FROM Event.SupportData WHERE OrgId = $orgA AND Name LIKE N'Deny %'"
    Add-Case 'E1-79c' 'None of the refused forged-token writes wrote or changed a row' "Padded Name, 0 'Deny %' rows" "$stillAll, $denyAll rows" ($stillAll -eq 'Padded Name' -and $denyAll -eq '0')
    $r = Get-List 9 $adminToken
    Add-Case 'E1-74' 'An invalid node is refused 403 by the right check, which runs BEFORE the validation (changed 2026-11-17: FeatureAccessFilter.FilterOrder, so a refused user never sees validation errors; it was 400 before)' '403' "$($r.Status)" ($r.Status -eq 403)
    #endregion

    #region Status "Completed" is a system row (SystemKey 1 of script 105)
    $completed = [int](Get-One "SELECT Id FROM Event.SupportData WHERE OrgId = $orgA AND NodeId = 4 AND SystemKey = 1")
    $r = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' "nodeId=4&id=$completed" $null $adminToken
    Add-Case 'E1-91' 'Delete the status Completed (system row, SystemKey 1)' '409 This status is required by the system and cannot be deleted.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'This status is required by the system and cannot be deleted.')
    $r = Invoke-Api 'PUT' 'SupportData' 'UpdateSupportData' "id=$completed" @{ nodeId = 4; name = 'Finished' } $adminToken
    Add-Case 'E1-92' 'Rename the status Completed' '200 Updated successfully.' "$($r.Status) $($r.Message)" ($r.Status -eq 200 -and $r.Message -eq 'Updated successfully.')
    $r = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' "nodeId=4&id=$completed" $null $adminToken
    $key = Get-One "SELECT CAST(SystemKey AS varchar(3)) FROM Event.SupportData WHERE Id = $completed"
    Add-Case 'E1-93' 'The renamed system row still cannot be deleted' '409, SystemKey 1 kept' "$($r.Status), SystemKey $key" ($r.Status -eq 409 -and $key -eq '1')
    #endregion

    #region Licence and account checks on the tenant (ED specific)
    $r = Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.expired; password = $passOther } ''
    Add-Case 'E1-94' 'An organiser whose licence expired cannot sign in (no token for the lists)' '403 Your account is disabled. Contact your administrator.' "$($r.Status) $($r.Message)" ($r.Status -eq 403 -and $r.Message -eq 'Your account is disabled. Contact your administrator.')
    $d1 = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.d1; password = $passOther } '').Data.token
    $d2 = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.d2; password = $passOther } '').Data.token
    $r = Get-List 1 $d1
    Add-Case 'E1-95' 'Organisation D (current licence): the list answers and seeds its own set' '200, total 3' "$($r.Status) total=$($r.Data.totalCount)" ($r.Status -eq 200 -and $r.Data.totalCount -eq 3)
    Invoke-Sql "DELETE FROM dbo.UserDetails WHERE Email = '$($mail.d2)';" | Out-Null
    $r = Get-List 1 $d2
    Add-Case 'E1-96' 'A valid token of an account deleted afterwards is refused (rights are read fresh)' '403' "$($r.Status) $($r.Message)" ($r.Status -eq 403)
    Invoke-Sql "UPDATE dbo.Organizations SET DMSEndDate = DATEADD(day, -1, CAST(GETDATE() AS date)) WHERE OrganizationId = $orgD;" | Out-Null
    $r = Get-List 1 $d1
    $w = Save-Row 1 'Late Row' $d1
    Add-Case 'E1-75' 'A valid token whose organisation licence expired afterwards is refused (list and save)' '403 and 403' "$($r.Status) and $($w.Status)" ($r.Status -eq 403 -and $w.Status -eq 403)
    $none = Get-One "SELECT COUNT(*) FROM Event.SupportData WHERE OrgId = $orgD AND Name = N'Late Row'"
    Add-Case 'E1-97' 'The refused save wrote nothing' '0 rows' "$none rows" ($none -eq '0')
    Invoke-Sql "UPDATE dbo.Organizations SET DMSEndDate = DATEADD(day, 30, CAST(GETDATE() AS date)) WHERE OrganizationId = $orgD;" | Out-Null
    $r = Get-List 1 $d1
    Add-Case 'E1-98' 'Licence renewed: the same token works again' '200' "$($r.Status)" ($r.Status -eq 200)
    #endregion

    #region Countries and states (global lists of dbo.Country / dbo.State)
    $r = Invoke-Api 'GET' 'SupportData' 'GetCountries' '' $null $adminToken
    $c = @($r.Data.items)
    Add-Case 'E1-80' 'Countries: first page' '200, 10 items, a large total, fields id, name, code, hasStates' "$($r.Status) items=$($c.Count) total=$($r.Data.totalCount)" ($r.Status -eq 200 -and $c.Count -eq 10 -and $r.Data.totalCount -gt 100 -and $null -ne $c[0].name -and $null -ne $c[0].hasStates)
    $r = Invoke-Api 'GET' 'SupportData' 'GetCountries' 'search=United' $null $adminToken
    $c = @($r.Data.items)
    $us = $c | Where-Object { $_.name -eq 'United States' } | Select-Object -First 1
    Add-Case 'E1-81' 'Countries: prefix search; the United States has states' 'all names start with United, United States hasStates true' "n=$($c.Count) us=$($us.hasStates)" ($c.Count -ge 1 -and @($c | Where-Object { $_.name -notlike 'United*' }).Count -eq 0 -and $us.hasStates -eq $true)
    $usId = [int]$us.id
    $a = Invoke-Api 'GET' 'SupportData' 'GetCountries' 'pageSize=5&pageNumber=1' $null $adminToken
    $b = Invoke-Api 'GET' 'SupportData' 'GetCountries' 'pageSize=5&pageNumber=2' $null $adminToken
    $same = @($a.Data.items | Where-Object { $b.Data.items.id -contains $_.id }).Count
    Add-Case 'E1-82' 'Countries: paging gives different pages' '5 and 5 items, no overlap' "$(@($a.Data.items).Count) and $(@($b.Data.items).Count), overlap $same" (@($a.Data.items).Count -eq 5 -and @($b.Data.items).Count -eq 5 -and $same -eq 0)
    $asc = (Invoke-Api 'GET' 'SupportData' 'GetCountries' 'pageSize=1' $null $adminToken).Data.items[0].name
    $desc = (Invoke-Api 'GET' 'SupportData' 'GetCountries' 'pageSize=1&sortDescending=true' $null $adminToken).Data.items[0].name
    Add-Case 'E1-83' 'Countries: sort ascending and descending' 'the first name differs and ascending is smaller' "$asc / $desc" ($asc -ne $desc -and [string]::Compare($asc, $desc, $true) -lt 0)
    $r = Invoke-Api 'GET' 'SupportData' 'GetCountries' 'pageSize=0' $null $adminToken
    Add-Case 'E1-84' 'Countries: page size 0' '400' "$($r.Status)" ($r.Status -eq 400)
    $r = Invoke-Api 'POST' 'SupportData' 'GetCountries' '' @{ name = 'X' } $adminToken
    Add-Case 'E1-85' 'Countries cannot be written (POST on the read action)' '404 or 405, never 2xx' "$($r.Status)" ($r.Status -ge 400 -and $r.Status -lt 500)
    $r = Invoke-Api 'GET' 'SupportData' 'GetStates' "countryId=$usId&pageSize=100" $null $adminToken
    $s = @($r.Data.items)
    Add-Case 'E1-86' 'States of the United States' "200, all countryId $usId, name and code, country name" "$($r.Status) n=$($s.Count) total=$($r.Data.totalCount) first=$($s[0].name)/$($s[0].countryName)" ($r.Status -eq 200 -and $s.Count -ge 50 -and @($s | Where-Object { $_.countryId -ne $usId }).Count -eq 0 -and $s[0].countryName -eq 'United States' -and $r.Data.totalCount -eq $s.Count)
    $all = Invoke-Api 'GET' 'SupportData' 'GetStates' 'pageSize=1' $null $adminToken
    Add-Case 'E1-87' 'States without a country filter' 'total larger than the US total' "all=$($all.Data.totalCount) us=$($r.Data.totalCount)" ($all.Data.totalCount -gt $r.Data.totalCount)
    $r = Invoke-Api 'GET' 'SupportData' 'GetStates' "countryId=$usId&search=New" $null $adminToken
    Add-Case 'E1-88' 'States: country filter with prefix search' 'New Hampshire, New Jersey, New Mexico, New York' "$((Get-Names $r) -join ', ')" (((Get-Names $r) -join ',') -eq 'New Hampshire,New Jersey,New Mexico,New York')
    $r = Invoke-Api 'GET' 'SupportData' 'GetStates' 'countryId=0' $null $adminToken
    Add-Case 'E1-89' 'States: country id 0' '400' "$($r.Status)" ($r.Status -eq 400)
    $r = Invoke-Api 'GET' 'SupportData' 'GetStates' 'countryId=99999999' $null $adminToken
    Add-Case 'E1-90' 'States: a country without states' '200, no items, total 0' "$($r.Status) total=$($r.Data.totalCount)" ($r.Status -eq 200 -and $r.Data.totalCount -eq 0)
    #endregion
}
catch
{
    Add-Case 'E1-ERR' 'The run stopped on an error' 'no error' "$($_.Exception.Message)" $false
}
finally
{
    #region Cleanup: only the rows of this run's own organisations, accounts and event
    $orgIds = "SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName LIKE '$orgName _'"
    $cleanup = @"
DELETE FROM dbo.Event WHERE Name = N'$eventName';
DELETE FROM Event.SupportData WHERE OrgId IN ($orgIds);
DELETE FROM Event.SupportDataSeed WHERE OrgId IN ($orgIds);
DELETE FROM dbo.UserDetails WHERE Email LIKE '$tag.%$domain';
DELETE FROM dbo.Organizations WHERE OrganizationName LIKE '$orgName _';
SELECT CAST((SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE '$tag.%$domain') + (SELECT COUNT(*) FROM dbo.Organizations WHERE OrganizationName LIKE '$orgName _') + (SELECT COUNT(*) FROM dbo.Event WHERE Name = N'$eventName') + (SELECT COUNT(*) FROM Event.SupportData AS sd WHERE sd.OrgId NOT IN (SELECT OrganizationId FROM dbo.Organizations)) + (SELECT COUNT(*) FROM Event.SupportDataSeed AS sd WHERE sd.OrgId NOT IN (SELECT OrganizationId FROM dbo.Organizations)) AS varchar(12));
"@
    try
    {
        $left = (Invoke-Sql $cleanup | Select-Object -Last 1).Trim()
        Add-Case 'E1-99' 'Cleanup: the test organisations, accounts, rows and event are removed' '0 rows left' "$left rows left" ($left -eq '0')
    }
    catch
    {
        Add-Case 'E1-99' 'Cleanup: the test organisations, accounts, rows and event are removed' '0 rows left' "cleanup failed: $($_.Exception.Message)" $false
    }
    $env:SQLCMDPASSWORD = $null; $jwtKey = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 280
$failed = @($results | Where-Object { $_.Status -eq 'Fail' }).Count
$na = @($results | Where-Object { $_.Status -eq 'N/A' }).Count
$passed = @($results | Where-Object { $_.Status -eq 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $passed    Failed: $failed    N/A: $na"
if ($failed -gt 0) { exit 1 }

