# End-to-end checks of Event phase 1 (support data: the 8 per-parish lists, countries and states) against a running Event API and the
# database it uses. Usage (the API must be running; direct: http://localhost:5085, through the gateway: http://localhost:5080/event):
#   powershell -File e2e-phase1.ps1 [-BaseUrl http://localhost:5085]
# Database access: when the environment variables E2E_SQL_SERVER and E2E_SQL_DATABASE are set the script uses them with Windows
# authentication (a local database); otherwise the connection string is read from the user-secrets of the Event API project
# (ConnectionStrings:ConnString). Nothing secret is printed or written. The script creates two fictional parishes and fictional accounts
# (e-mail ending @e2e.catholicconnect.local, random passwords generated here), a temporary table that refers to Event.SupportData (to make a row
# "in use"), and removes everything it created in the finally block.
param([string]$BaseUrl = 'http://localhost:5085')

$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$project = Join-Path $repo 'Source\Backend\src\Services\Event\CatholicConnect.Event.API'

#region Database access
$integrated = [bool]($env:E2E_SQL_SERVER -and $env:E2E_SQL_DATABASE)
if ($integrated)
{
    $server = $env:E2E_SQL_SERVER; $database = $env:E2E_SQL_DATABASE
}
else
{
    $line = (dotnet user-secrets list --project $project) | Where-Object { $_ -like 'ConnectionStrings:ConnString*' } | Select-Object -First 1
    if (-not $line) { throw 'ConnectionStrings:ConnString is not in the user-secrets of the Event API project and E2E_SQL_SERVER / E2E_SQL_DATABASE are not set.' }
    $parts = @{}
    foreach ($pair in $line.Substring($line.IndexOf('=') + 1).Trim().Split(';')) { if ($pair -match '^\s*([^=]+)=(.*)$') { $parts[$Matches[1].Trim().ToLower()] = $Matches[2].Trim() } }
    $server = $parts['server']; if (-not $server) { $server = $parts['data source'] }
    $database = $parts['database']; if (-not $database) { $database = $parts['initial catalog'] }
    $user = $parts['user id']; if (-not $user) { $user = $parts['uid'] }
    $env:SQLCMDPASSWORD = $parts['password']; if (-not $env:SQLCMDPASSWORD) { $env:SQLCMDPASSWORD = $parts['pwd'] }
}

function Invoke-Sql([string]$query)
{
    if ($integrated) { $output = & sqlcmd -S $server -E -d $database -C -I -b -W -h -1 -s '|' -Q "SET NOCOUNT ON; $query" }
    else { $output = & sqlcmd -S $server -U $user -d $database -C -I -b -W -h -1 -s '|' -Q "SET NOCOUNT ON; $query" }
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

function Invoke-Api([string]$method, [string]$controller, [string]$action, [string]$query, $body, [string]$token)
{
    $headers = @{}
    if ($token) { $headers['Authorization'] = "Bearer $token" }
    $uri = "$BaseUrl/api/v1/$controller/$action"
    if ($query) { $uri = "${uri}?$query" }
    $arguments = @{ Uri = $uri; Method = $method; Headers = $headers; UseBasicParsing = $true }
    if ($null -ne $body) { $arguments['Body'] = ($body | ConvertTo-Json -Compress); $arguments['ContentType'] = 'application/json' }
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

function Get-List([int]$node, [string]$token, [string]$extra = '')
{
    return Invoke-Api 'GET' 'SupportData' 'GetSupportData' "nodeId=$node$extra" $null $token
}

function Save-Row([int]$node, [string]$name, [string]$token)
{
    return Invoke-Api 'POST' 'SupportData' 'SaveSupportData' '' @{ nodeId = $node; name = $name } $token
}

function Get-Names($response)
{
    return @($response.Data.items | ForEach-Object { $_.name })
}

function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}
#endregion

$tag = "e2e$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passStaff = New-Password
$mail = @{ admin = "$tag.admin$domain"; staff = "$tag.staff$domain"; admin2 = "$tag.adminb$domain" }
$refTable = "dbo.E2eRef_$tag"

try
{
    #region Setup: two parishes, an administrator in each, a staff user (role 7) in parish 1 with explicit rights
    $setup = @"
DECLARE @DioceseId int = (SELECT TOP (1) Id FROM dbo.Diocese WHERE IsDeleted = 0 ORDER BY Id);
IF @DioceseId IS NULL
BEGIN
    INSERT INTO dbo.Diocese (Name) VALUES (N'E2E Diocese $tag');
    SET @DioceseId = CAST(SCOPE_IDENTITY() AS int);
END
DECLARE @CountryId int = (SELECT TOP (1) Id FROM dbo.Country ORDER BY Id);
IF @CountryId IS NULL THROW 50000, 'A country is needed.', 1;
DECLARE @pa varbinary(512), @ps varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pa OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passStaff', @PasswordEncrypted = @ps OUTPUT;
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag', N'E2E Parish $tag', N'Saint Test', '2000-01-01', '2000-01-01', N'1 Test Street', N'Testville', N'00000', @CountryId, N'0000000000', N'$tag.parish$domain');
DECLARE @ParishId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'${tag}b', N'E2E Parish B $tag', N'Saint Test', '2000-01-01', '2000-01-01', N'1 Test Street', N'Testville', N'00000', @CountryId, N'0000000000', N'$tag.parishb$domain');
DECLARE @Parish2Id int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasEventPortalAccess) VALUES
 (@DioceseId, @ParishId,  N'$($mail.admin)',  @pa, N'E2E', N'Admin',  1, 1, 0, 0, 0),
 (@DioceseId, @ParishId,  N'$($mail.staff)',  @ps, N'E2E', N'Staff',  7, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)', @pa, N'E2E', N'AdminB', 1, 1, 0, 0, 0);
UPDATE dbo.Parish SET AdminUserId = (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.admin)') WHERE Id = @ParishId;
UPDATE dbo.Parish SET AdminUserId = (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.admin2)') WHERE Id = @Parish2Id;
-- Rights of role 7 in parish 1 (the parish row wins over the default): Locations Read Only, Categories Deny, Event Types / Statuses / Offer Types /
-- Payment Types / Task Categories / Ticket Types Read/Write, Countries Read Only, States Deny
INSERT INTO Event.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES
 (@ParishId, 7, 16, 2), (@ParishId, 7, 17, 0), (@ParishId, 7, 18, 1), (@ParishId, 7, 19, 1), (@ParishId, 7, 20, 1),
 (@ParishId, 7, 21, 1), (@ParishId, 7, 22, 1), (@ParishId, 7, 23, 1), (@ParishId, 7, 24, 2), (@ParishId, 7, 25, 0);
SELECT CAST(@ParishId AS varchar(12)) + '|' + CAST(@Parish2Id AS varchar(12));
"@
    $ids = (Invoke-Sql $setup | Select-Object -Last 1).Split('|')
    $parishId = [int]$ids[0]; $parish2Id = [int]$ids[1]

    $adminToken = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin; password = $passAdmin } '').Data.token
    $staffToken = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.staff; password = $passStaff } '').Data.token
    $admin2Token = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin2; password = $passAdmin } '').Data.token
    Add-Case 'E1-00' 'Setup: three sign-ins give tokens' 'three tokens' "admin=$([bool]$adminToken) staff=$([bool]$staffToken) admin2=$([bool]$admin2Token)" ($adminToken -and $staffToken -and $admin2Token)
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
    $dbSeed = (Invoke-Sql "SELECT COUNT(*) FROM Event.SupportDataSeed WHERE ParishId = $parishId" | Select-Object -Last 1).Trim()
    Add-Case 'E1-09' 'One seed marker per node of the parish' '8' $dbSeed ($dbSeed -eq '8')
    #endregion

    #region Save, get, duplicate, update, delete
    $r = Save-Row 1 'Chapel' $adminToken
    $chapelId = [int]$r.Data
    Add-Case 'E1-10' 'Save a row' '201 Saved successfully., new id' "$($r.Status) $($r.Message) id=$chapelId" ($r.Status -eq 201 -and $r.Message -eq 'Saved successfully.' -and $chapelId -gt 0)
    $createdBy = (Invoke-Sql "SELECT CAST(CreatedBy AS varchar(12)) FROM Event.SupportData WHERE Id = $chapelId" | Select-Object -Last 1).Trim()
    $adminId = (Invoke-Sql "SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.admin)'" | Select-Object -Last 1).Trim()
    Add-Case 'E1-11' 'CreatedBy is the signed-in user (never from the request)' "CreatedBy $adminId" "CreatedBy $createdBy" ($createdBy -eq $adminId)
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
    $updatedBy = (Invoke-Sql "SELECT CAST(UpdatedBy AS varchar(12)) FROM Event.SupportData WHERE Id = $chapelId" | Select-Object -Last 1).Trim()
    Add-Case 'E1-19' 'The new name is stored and UpdatedBy is the user' "Side Chapel, UpdatedBy $adminId" "$($g.Data.name), UpdatedBy $updatedBy" ($g.Data.name -eq 'Side Chapel' -and $updatedBy -eq $adminId)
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

    #region Delete in use (a temporary table with a foreign key to Event.SupportData)
    $usedId = [int](Save-Row 1 'Used Row' $adminToken).Data
    Invoke-Sql "CREATE TABLE $refTable (Id int IDENTITY (1, 1) PRIMARY KEY, SupportDataId int NOT NULL CONSTRAINT FK_E2eRef_$tag FOREIGN KEY REFERENCES Event.SupportData (Id)); INSERT INTO $refTable (SupportDataId) VALUES ($usedId);" | Out-Null
    $r = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' "nodeId=1&id=$usedId" $null $adminToken
    Add-Case 'E1-27' 'Delete a row a foreign key refers to' '409 This record is in use and cannot be deleted.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'This record is in use and cannot be deleted.')
    $g = Invoke-Api 'GET' 'SupportData' 'GetSupportDataById' "nodeId=1&id=$usedId" $null $adminToken
    Add-Case 'E1-28' 'The row in use is still there' '200' "$($g.Status)" ($g.Status -eq 200)
    Invoke-Sql "DROP TABLE $refTable;" | Out-Null
    $r = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' "nodeId=1&id=$usedId" $null $adminToken
    Add-Case 'E1-29' 'Once nothing refers to it the row is deleted' '200' "$($r.Status)" ($r.Status -eq 200)
    #endregion

    #region Invalid requests
    $r = Get-List 0 $adminToken
    Add-Case 'E1-30' 'List with node 0' '400 with field errors' "$($r.Status) errors=$(@($r.Body.errors).Count)" ($r.Status -eq 400 -and @($r.Body.errors).Count -ge 1)
    $r = Get-List 9 $adminToken
    Add-Case 'E1-31' 'List with node 9' '400' "$($r.Status)" ($r.Status -eq 400)
    $r = Save-Row 9 'Nine' $adminToken
    Add-Case 'E1-32' 'Save with node 9' '400' "$($r.Status)" ($r.Status -eq 400)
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
    Add-Case 'E1-40' 'Delete with node 0' '400' "$($r.Status)" ($r.Status -eq 400)
    $r = Get-List 1 $adminToken '&pageSize=0'
    Add-Case 'E1-41' 'List with page size 0' '400' "$($r.Status)" ($r.Status -eq 400)
    $r = Get-List 1 $adminToken '&pageNumber=0'
    Add-Case 'E1-42' 'List with page number 0' '400' "$($r.Status)" ($r.Status -eq 400)
    $r = Get-List 1 $adminToken '&sortBy=name;drop'
    Add-Case 'E1-43' 'List with a sort column that holds SQL characters' '400' "$($r.Status)" ($r.Status -eq 400)
    $t = (Invoke-Sql "SELECT CASE WHEN OBJECT_ID(N'Event.SupportData') IS NOT NULL THEN 1 ELSE 0 END" | Select-Object -Last 1).Trim()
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

    #region Isolation between two parishes
    $r = Get-List 1 $admin2Token
    $names2 = Get-Names $r
    Add-Case 'E1-50' 'Parish 2 sees its own default set only' 'Church / Online / Parish Hall, total 3' "$($names2 -join ', ') total=$($r.Data.totalCount)" (($names2 -join ',') -eq 'Church,Online,Parish Hall' -and $r.Data.totalCount -eq 3)
    $p2Row = [int](($r.Data.items | Select-Object -First 1).id)
    $r = Invoke-Api 'GET' 'SupportData' 'GetSupportDataById' "nodeId=1&id=$p2Row" $null $adminToken
    Add-Case 'E1-51' 'Parish 1 reads a row of parish 2' '404' "$($r.Status)" ($r.Status -eq 404)
    $r = Invoke-Api 'PUT' 'SupportData' 'UpdateSupportData' "id=$p2Row" @{ nodeId = 1; name = 'Hijacked' } $adminToken
    Add-Case 'E1-52' 'Parish 1 renames a row of parish 2' '404' "$($r.Status)" ($r.Status -eq 404)
    $r = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' "nodeId=1&id=$p2Row" $null $adminToken
    Add-Case 'E1-53' 'Parish 1 deletes a row of parish 2' '404' "$($r.Status)" ($r.Status -eq 404)
    $still = (Invoke-Sql "SELECT Name FROM Event.SupportData WHERE Id = $p2Row" | Select-Object -Last 1).Trim()
    Add-Case 'E1-54' 'The row of parish 2 is unchanged' 'its original name' "$still" ($still -ne 'Hijacked' -and $still)
    $r = Save-Row 1 'Church' $admin2Token
    Add-Case 'E1-55' 'Parish 2 saves a name parish 1 also has' '409 (its own list has Church)' "$($r.Status)" ($r.Status -eq 409)
    $r = Save-Row 7 'Zz Alpha' $admin2Token
    Add-Case 'E1-56' 'Parish 2 saves a name only parish 1 has' '201' "$($r.Status)" ($r.Status -eq 201)
    $r = Get-List 7 $admin2Token '&search=Zz'
    Add-Case 'E1-57' 'Parish 2 does not see the rows of parish 1' 'only Zz Alpha' "$((Get-Names $r) -join ', ')" (((Get-Names $r) -join ',') -eq 'Zz Alpha')
    $r = Invoke-Api 'POST' 'SupportData' 'SaveSupportData' '' @{ nodeId = 1; name = 'Body Parish'; parishId = $parishId } $admin2Token
    $rowParish = (Invoke-Sql "SELECT CAST(ParishId AS varchar(12)) FROM Event.SupportData WHERE Id = $([int]$r.Data)" | Select-Object -Last 1).Trim()
    Add-Case 'E1-58' 'A parish id in the request body is ignored' "saved in parish $parish2Id" "saved in parish $rowParish" ($rowParish -eq "$parish2Id")
    #endregion

    #region Rights per node (staff, role 7, rights set in Event.ModuleRight for the parish)
    $r = Get-List 1 $staffToken
    Add-Case 'E1-60' 'Read Only on Locations: list' '200' "$($r.Status)" ($r.Status -eq 200)
    $r = Invoke-Api 'GET' 'SupportData' 'GetSupportDataById' "nodeId=1&id=$paddedId" $null $staffToken
    Add-Case 'E1-61' 'Read Only on Locations: get by id' '200' "$($r.Status)" ($r.Status -eq 200)
    $r = Save-Row 1 'Staff Hall' $staffToken
    Add-Case 'E1-62' 'Read Only on Locations: save' '403 You do not have permission to perform this action.' "$($r.Status) $($r.Message)" ($r.Status -eq 403)
    $r = Invoke-Api 'PUT' 'SupportData' 'UpdateSupportData' "id=$paddedId" @{ nodeId = 1; name = 'Staff Rename' } $staffToken
    Add-Case 'E1-63' 'Read Only on Locations: update' '403' "$($r.Status)" ($r.Status -eq 403)
    $r = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' "nodeId=1&id=$paddedId" $null $staffToken
    Add-Case 'E1-64' 'Read Only on Locations: delete' '403' "$($r.Status)" ($r.Status -eq 403)
    $still = (Invoke-Sql "SELECT Name FROM Event.SupportData WHERE Id = $paddedId" | Select-Object -Last 1).Trim()
    Add-Case 'E1-65' 'The refused writes changed nothing' 'Padded Name' "$still" ($still -eq 'Padded Name')
    $r = Get-List 2 $staffToken
    Add-Case 'E1-66' 'Deny on Categories: list' '403' "$($r.Status)" ($r.Status -eq 403)
    $r = Save-Row 2 'Staff Category' $staffToken
    Add-Case 'E1-67' 'Deny on Categories: save' '403' "$($r.Status)" ($r.Status -eq 403)
    $r = Save-Row 3 'Staff Type' $staffToken
    $staffTypeId = [int]$r.Data
    Add-Case 'E1-68' 'Read/Write on Event Types (another node of the same user): save' '201' "$($r.Status)" ($r.Status -eq 201)
    $r = Invoke-Api 'PUT' 'SupportData' 'UpdateSupportData' "id=$staffTypeId" @{ nodeId = 3; name = 'Staff Type Two' } $staffToken
    Add-Case 'E1-69' 'Read/Write on Event Types: update' '200' "$($r.Status)" ($r.Status -eq 200)
    $r = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' "nodeId=3&id=$staffTypeId" $null $staffToken
    Add-Case 'E1-70' 'Read/Write on Event Types: delete' '200' "$($r.Status)" ($r.Status -eq 200)
    $r = Invoke-Api 'PUT' 'SupportData' 'UpdateSupportData' "id=$paddedId" @{ nodeId = 3; name = 'Cross Node' } $staffToken
    Add-Case 'E1-71' 'The right is the one of the node named in the body (a Read/Write node cannot reach a Read Only row)' '404 (row is in node 1)' "$($r.Status)" ($r.Status -eq 404)
    $r = Invoke-Api 'GET' 'SupportData' 'GetCountries' '' $null $staffToken
    Add-Case 'E1-72' 'Read Only on Countries: list' '200' "$($r.Status)" ($r.Status -eq 200)
    $r = Invoke-Api 'GET' 'SupportData' 'GetStates' '' $null $staffToken
    Add-Case 'E1-73' 'Deny on States: list' '403' "$($r.Status)" ($r.Status -eq 403)
    $r = Get-List 9 $staffToken
    Add-Case 'E1-74' 'An invalid node is answered 400 before the right is checked' '400' "$($r.Status)" ($r.Status -eq 400)
    #endregion

    #region Countries and states
    $r = Invoke-Api 'GET' 'SupportData' 'GetCountries' '' $null $adminToken
    $c = @($r.Data.items)
    Add-Case 'E1-80' 'Countries: first page' '200, 10 items, a large total, fields id, name, code, hasStates' "$($r.Status) items=$($c.Count) total=$($r.Data.totalCount)" ($r.Status -eq 200 -and $c.Count -eq 10 -and $r.Data.totalCount -gt 100 -and $null -ne $c[0].name -and $null -ne $c[0].hasStates)
    $r = Invoke-Api 'GET' 'SupportData' 'GetCountries' 'search=United' $null $adminToken
    $c = @($r.Data.items)
    $us = $c | Where-Object { $_.name -eq 'United States' } | Select-Object -First 1
    Add-Case 'E1-81' 'Countries: prefix search; the United States has states' 'all names start with United, United States hasStates true' "n=$($c.Count) us=$($us.hasStates)" ($c.Count -ge 1 -and @($c | Where-Object { $_.name -notlike 'United*' }).Count -eq 0 -and $us.hasStates -eq $true)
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
    $r = Invoke-Api 'GET' 'SupportData' 'GetStates' 'countryId=1&pageSize=100' $null $adminToken
    $s = @($r.Data.items)
    Add-Case 'E1-86' 'States of the United States' '200, all countryId 1, name and code, country name' "$($r.Status) n=$($s.Count) total=$($r.Data.totalCount) first=$($s[0].name)/$($s[0].countryName)" ($r.Status -eq 200 -and $s.Count -ge 50 -and @($s | Where-Object { $_.countryId -ne 1 }).Count -eq 0 -and $s[0].countryName -eq 'United States' -and $r.Data.totalCount -eq $s.Count)
    $all = Invoke-Api 'GET' 'SupportData' 'GetStates' 'pageSize=1' $null $adminToken
    Add-Case 'E1-87' 'States without a country filter' 'total larger than the US total' "all=$($all.Data.totalCount) us=$($r.Data.totalCount)" ($all.Data.totalCount -gt $r.Data.totalCount)
    $r = Invoke-Api 'GET' 'SupportData' 'GetStates' 'countryId=1&search=New' $null $adminToken
    Add-Case 'E1-88' 'States: country filter with prefix search' 'New Hampshire, New Jersey, New Mexico, New York' "$((Get-Names $r) -join ', ')" (((Get-Names $r) -join ',') -eq 'New Hampshire,New Jersey,New Mexico,New York')
    $r = Invoke-Api 'GET' 'SupportData' 'GetStates' 'countryId=0' $null $adminToken
    Add-Case 'E1-89' 'States: country id 0' '400' "$($r.Status)" ($r.Status -eq 400)
    $r = Invoke-Api 'GET' 'SupportData' 'GetStates' 'countryId=99999999' $null $adminToken
    Add-Case 'E1-90' 'States: a country without states' '200, no items, total 0' "$($r.Status) total=$($r.Data.totalCount)" ($r.Status -eq 200 -and $r.Data.totalCount -eq 0)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
IF OBJECT_ID(N'$refTable', N'U') IS NOT NULL DROP TABLE $refTable;
DELETE sd FROM Event.SupportData AS sd INNER JOIN dbo.Parish AS p ON p.Id = sd.ParishId WHERE p.Code IN (N'$tag', N'${tag}b');
DELETE s FROM Event.SupportDataSeed AS s INNER JOIN dbo.Parish AS p ON p.Id = s.ParishId WHERE p.Code IN (N'$tag', N'${tag}b');
DELETE mr FROM Event.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.Code IN (N'$tag', N'${tag}b');
UPDATE dbo.Parish SET AdminUserId = NULL WHERE Code IN (N'$tag', N'${tag}b');
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Parish WHERE Code IN (N'$tag', N'${tag}b');
DELETE FROM dbo.Diocese WHERE Name = N'E2E Diocese $tag';
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Name = N'E2E Diocese $tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code IN (N'$tag', N'${tag}b')) + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain') + (SELECT COUNT(*) FROM Event.SupportData AS sd WHERE sd.ParishId NOT IN (SELECT Id FROM dbo.Parish)) + CASE WHEN OBJECT_ID(N'$refTable', N'U') IS NULL THEN 0 ELSE 1 END AS varchar(12));
"@
    $left = (Invoke-Sql $cleanup | Select-Object -Last 1).Trim()
    Add-Case 'E1-99' 'Cleanup: the test parishes, accounts, rows and temporary table are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
