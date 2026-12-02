# End-to-end checks of Parish phase 2 (Diocese, Vicariate, Parish profile and edit, Mission Parishes, Our Pastors) against a running Parish API and the
# development database. Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase2.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese (with its code setting and a vicariate), two parishes, priest accounts and three portal accounts (e-mail ending
# @e2e.catholicconnect.local, random passwords generated here) and removes everything it created in the finally block. No existing row is changed.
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

function Invoke-Download([string]$controller, [string]$action, [string]$token)
{
    try
    {
        $response = Invoke-WebRequest -Uri "$BaseUrl/api/v1/$controller/$action" -Method Get -Headers @{ Authorization = "Bearer $token" } -UseBasicParsing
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

function Get-LogoFiles { return @(Get-ChildItem $logoFolder -File -ErrorAction SilentlyContinue).Count }
#endregion

$tag = "e2g$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passStaff = New-Password
$mail = @{ admin = "$tag.admin$domain"; staff = "$tag.staff$domain"; member = "$tag.member$domain"; parish = "$tag.parish$domain"; parish2 = "$tag.parish2$domain" }
$settings = Get-Content (Join-Path $project 'appsettings.Development.json') -Raw | ConvertFrom-Json
$logoFolder = Join-Path $settings.ApplicationFilePath.Doc_BasePath 'Parishes\Logos'
$png = [byte[]](0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0x0D, 0x49, 0x48, 0x44, 0x52, 1, 2, 3, 4, 5, 6, 7, 8)
$jpeg = [byte[]](0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, 0x4A, 0x46, 0x49, 0x46, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9)
$bigPng = New-Object byte[] (1048577); [Array]::Copy($png, 0, $bigPng, 0, $png.Length)

function New-ParishForm([hashtable]$changes = @{})
{
    $form = @{ name = "E2E Parish $tag"; patron = 'Saint Test'; startedOn = '2000-01-01'; establishedOn = '2001-06-15'; addressLine1 = '1 Test Street'; city = 'Testville'; stateId = $stateId; zipCode = '12345'; countryId = 1; mobile = '(555) 123-4567'; email = $mail.parish; website = 'https://parish.example.org'; vicariateId = $vicariateId; pastorId = $pastorA; associatePastorIds = @($assoc); assistantPastorIds = @($assist); landmark = 'Near the square' }
    foreach ($key in $changes.Keys) { $form[$key] = $changes[$key] }
    return $form
}

function New-MissionForm([hashtable]$changes = @{})
{
    $form = @{ name = "E2E Mission $tag"; patron = 'Saint Mission'; startedOn = '2005-01-01'; establishedOn = '2005-01-01'; addressLine1 = '2 Mission Road'; city = 'Missionville'; stateId = $stateId; zipCode = '54321'; countryId = 1; mobile = '5551234567'; email = "$tag.m$(Get-Random -Minimum 1000 -Maximum 9999)$domain" }
    foreach ($key in $changes.Keys) { $form[$key] = $changes[$key] }
    return $form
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
INSERT INTO dbo.Diocese (Code, Name, Motto, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Email, Mobile, Website)
VALUES (N'$tag', N'E2E Diocese $tag', N'Test motto', '1900-01-01', '1900-01-01', N'1 Cathedral Way', N'Testopolis', @StateId, N'10000', 1, N'$tag.diocese$domain', N'5550000000', N'https://diocese.example.org');
DECLARE @DioceseId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Diocese.DioceseSetting (DioceseId, IsAutoCode, MissionParishPrefix) VALUES (@DioceseId, 1, N'MP-');
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, NULL, N'$tag.bishop$domain',   @ps, N'E2E', N'Bishop',   4,  1, 0, 0, 0),
 (@DioceseId, NULL, N'$tag.vicar$domain',    @ps, N'E2E', N'Vicar',    6,  1, 0, 0, 0),
 (@DioceseId, NULL, N'$tag.pastora$domain',  @ps, N'E2E', N'PastorA',  6,  1, 0, 0, 0),
 (@DioceseId, NULL, N'$tag.pastorb$domain',  @ps, N'E2E', N'PastorB',  6,  1, 0, 0, 0),
 (@DioceseId, NULL, N'$tag.pastorc$domain',  @ps, N'E2E', N'PastorC',  6,  1, 0, 0, 0),
 (@DioceseId, NULL, N'$tag.inactive$domain', @ps, N'E2E', N'Inactive', 6,  0, 0, 0, 0),
 (@DioceseId, NULL, N'$tag.assoc$domain',    @ps, N'E2E', N'Assoc',    11, 1, 0, 0, 0),
 (@DioceseId, NULL, N'$tag.assist$domain',   @ps, N'E2E', N'Assist',   12, 1, 0, 0, 0);
DECLARE @BishopId int = (SELECT Id FROM dbo.UserDetails WHERE Email = N'$tag.bishop$domain');
DECLARE @VicarId int = (SELECT Id FROM dbo.UserDetails WHERE Email = N'$tag.vicar$domain');
DECLARE @PastorC int = (SELECT Id FROM dbo.UserDetails WHERE Email = N'$tag.pastorc$domain');
UPDATE dbo.Diocese SET BishopId = @BishopId WHERE Id = @DioceseId;
INSERT INTO dbo.Vicariate (DioceseId, Code, Name, VicarId, StartedOn, EstablishedOn, Mobile, Email, Notes)
VALUES (@DioceseId, N'$tag', N'E2E Vicariate $tag', @VicarId, '1950-01-01', '1950-01-01', N'5551112222', N'$tag.vic$domain', N'Test notes');
DECLARE @VicariateId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, VicariateId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, @VicariateId, N'$tag', N'E2E Parish $tag', N'Saint Test', '2000-01-01', '2001-06-15', N'1 Test Street', N'Testville', @StateId, N'12345', 1, N'5551234567', N'$($mail.parish)');
DECLARE @ParishId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, PastorId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, @PastorC, N'$tag-2', N'E2E Parish Two $tag', N'Saint Other', '2000-01-01', '2000-01-01', N'9 Other Street', N'Otherville', @StateId, N'12346', 1, N'5559876543', N'$($mail.parish2)');
DECLARE @Parish2Id int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId, N'$($mail.admin)',  @pa, N'E2E', N'Admin',  1,  1, 0, 0, 1),
 (@DioceseId, @ParishId, N'$($mail.staff)',  @ps, N'E2E', N'Staff',  7,  1, 0, 0, 1),
 (@DioceseId, @ParishId, N'$($mail.member)', @ps, N'E2E', N'Member', 10, 1, 0, 0, 1);
DECLARE @ForeignVicariateId int = ISNULL((SELECT TOP (1) Id FROM dbo.Vicariate WHERE DioceseId <> @DioceseId AND IsDeleted = 0 ORDER BY Id), 2147483647);
SELECT CAST(@DioceseId AS varchar(12)) + '|' + CAST(@VicariateId AS varchar(12)) + '|' + CAST(@ParishId AS varchar(12)) + '|' + CAST(@Parish2Id AS varchar(12)) + '|' + CAST(@StateId AS varchar(12)) + '|' + CAST(@NoStateCountryId AS varchar(12)) + '|' + CAST(@ForeignVicariateId AS varchar(12))
     + '|' + (SELECT CAST(Id AS varchar(12)) FROM dbo.UserDetails WHERE Email = N'$tag.pastora$domain')
     + '|' + (SELECT CAST(Id AS varchar(12)) FROM dbo.UserDetails WHERE Email = N'$tag.pastorb$domain')
     + '|' + CAST(@PastorC AS varchar(12))
     + '|' + (SELECT CAST(Id AS varchar(12)) FROM dbo.UserDetails WHERE Email = N'$tag.inactive$domain')
     + '|' + (SELECT CAST(Id AS varchar(12)) FROM dbo.UserDetails WHERE Email = N'$tag.assoc$domain')
     + '|' + (SELECT CAST(Id AS varchar(12)) FROM dbo.UserDetails WHERE Email = N'$tag.assist$domain')
     + '|' + (SELECT CAST(Id AS varchar(12)) FROM dbo.UserDetails WHERE Email = N'$($mail.member)');
"@
    $ids = (Get-Scalar $setup).Split('|')
    $dioceseId = [int]$ids[0]; $vicariateId = [int]$ids[1]; $parishId = [int]$ids[2]; $parish2Id = [int]$ids[3]; $stateId = [int]$ids[4]; $noStateCountryId = [int]$ids[5]; $foreignVicariateId = [int]$ids[6]
    $pastorA = [int]$ids[7]; $pastorB = [int]$ids[8]; $pastorC = [int]$ids[9]; $inactive = [int]$ids[10]; $assoc = [int]$ids[11]; $assist = [int]$ids[12]; $memberId = [int]$ids[13]

    $admin = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $mail.admin; password = $passAdmin } ''
    $adminToken = $admin.Data.token
    $staff = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $mail.staff; password = $passStaff } ''
    $staffToken = $staff.Data.token
    $member = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $mail.member; password = $passStaff } ''
    $memberToken = $member.Data.token
    Add-Case 'E2-00' 'Setup: the three accounts sign in' '200, 200, 200' "$($admin.Status), $($staff.Status), $($member.Status)" ($admin.Status -eq 200 -and $staff.Status -eq 200 -and $member.Status -eq 200)
    # Staff: Read Only on Diocese, Parish and Mission Parishes; Deny on Vicariate and Our Pastors (parish rows over the Read/Write defaults).
    Invoke-Sql "INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES ($parishId, 7, 31, 2), ($parishId, 7, 32, 0), ($parishId, 7, 33, 2), ($parishId, 7, 34, 2), ($parishId, 7, 101, 0);" | Out-Null
    #endregion

    #region Diocese and Vicariate
    $r = Invoke-Api 'GET' 'ChurchProfile' 'GetDiocese' $null ''
    Add-Case 'E2-01' 'GetDiocese without a token' '401' "$($r.Status)" ($r.Status -eq 401)

    $r = Invoke-Api 'GET' 'ChurchProfile' 'GetDiocese' $null $memberToken
    Add-Case 'E2-02' 'GetDiocese as a member (no right on Diocese)' '403 You do not have permission to perform this action.' "$($r.Status) $($r.Message)" ($r.Status -eq 403 -and $r.Message -eq 'You do not have permission to perform this action.')

    $r = Invoke-Api 'GET' 'ChurchProfile' 'GetDiocese' $null $adminToken
    $d = $r.Data
    Add-Case 'E2-03' 'GetDiocese as the administrator: the parish''s diocese with the bishop and the counts' "200 E2E Diocese $tag, bishop E2E Bishop, 2 parishes, 0 missions, 1 vicariate" "$($r.Status) $($d.name), bishop $($d.bishopName), $($d.parishCount) parishes, $($d.missionParishCount) missions, $($d.vicariateCount) vicariate; state $($d.stateName), country $($d.countryName)" ($r.Status -eq 200 -and $d.name -eq "E2E Diocese $tag" -and $d.bishopName -eq 'E2E Bishop' -and $d.bishopEmail -eq "$tag.bishop$domain" -and $d.parishCount -eq 2 -and $d.missionParishCount -eq 0 -and $d.vicariateCount -eq 1 -and $d.motto -eq 'Test motto' -and $d.stateName -and $d.countryName)

    $r = Invoke-Api 'GET' 'ChurchProfile' 'GetDiocese' $null $staffToken
    $v = Invoke-Api 'GET' 'ChurchProfile' 'GetVicariate' $null $staffToken
    Add-Case 'E2-04' 'Staff: Read Only on Diocese reads, Deny on Vicariate is refused' '200, 403' "$($r.Status), $($v.Status)" ($r.Status -eq 200 -and $v.Status -eq 403)

    $r = Invoke-Api 'GET' 'ChurchProfile' 'GetVicariate' $null $adminToken
    $v = $r.Data
    Add-Case 'E2-05' 'GetVicariate as the administrator: the parish''s vicariate with the vicar and the counts' "200 E2E Vicariate $tag, vicar E2E Vicar, 1 parish, 0 missions" "$($r.Status) $($v.name), vicar $($v.vicarName), $($v.parishCount) parish, $($v.missionParishCount) missions, diocese $($v.dioceseName)" ($r.Status -eq 200 -and $v.name -eq "E2E Vicariate $tag" -and $v.code -eq $tag -and $v.vicarName -eq 'E2E Vicar' -and $v.vicarEmail -eq "$tag.vicar$domain" -and $v.parishCount -eq 1 -and $v.missionParishCount -eq 0 -and $v.dioceseName -eq "E2E Diocese $tag" -and $v.notes -eq 'Test notes')

    Invoke-Sql "UPDATE dbo.Parish SET VicariateId = NULL WHERE Id = $parishId;" | Out-Null
    $r = Invoke-Api 'GET' 'ChurchProfile' 'GetVicariate' $null $adminToken
    Invoke-Sql "UPDATE dbo.Parish SET VicariateId = $vicariateId WHERE Id = $parishId;" | Out-Null
    Add-Case 'E2-06' 'GetVicariate when the parish has no vicariate (the legacy threw)' '404 The Parish Has No Vicariate.' "$($r.Status) $($r.Message)" ($r.Status -eq 404 -and $r.Message -eq 'The Parish Has No Vicariate.')
    #endregion

    #region Parish profile: read
    $r = Invoke-Api 'GET' 'ParishProfile' 'GetParishProfile' $null ''
    $m = Invoke-Api 'GET' 'ParishProfile' 'GetParishProfile' $null $memberToken
    Add-Case 'E2-10' 'GetParishProfile without a token, then as a member' '401, 403' "$($r.Status), $($m.Status)" ($r.Status -eq 401 -and $m.Status -eq 403)

    $r = Invoke-Api 'GET' 'ParishProfile' 'GetParishProfile' $null $adminToken
    $p = $r.Data.parish
    Add-Case 'E2-11' 'GetParishProfile: the parish with its names, no pastor, no clergy, no logo, no mission parish' "200 code $tag, diocese and vicariate names, pastor empty, 0 clergy, hasLogo false, 0 missions" "$($r.Status) code $($p.code), diocese $($p.dioceseName), vicariate $($p.vicariateName), pastor '$($p.pastorName)', $(@($r.Data.clergy).Count) clergy, hasLogo $($p.hasLogo), $(@($r.Data.missionParishes).Count) missions, state $($p.stateName)" ($r.Status -eq 200 -and $p.code -eq $tag -and $p.dioceseName -eq "E2E Diocese $tag" -and $p.vicariateName -eq "E2E Vicariate $tag" -and -not $p.pastorName -and @($r.Data.clergy).Count -eq 0 -and $p.hasLogo -eq $false -and @($r.Data.missionParishes).Count -eq 0 -and $p.missionParishCount -eq 0 -and $p.stateName)

    $r = Invoke-Api 'GET' 'ParishProfile' 'GetParishOptions' $null $adminToken
    $o = $r.Data
    $pastorIds = @($o.pastors | ForEach-Object { $_.id }); $clergyIds = @($o.clergy | ForEach-Object { $_.id }); $vicIds = @($o.vicariates | ForEach-Object { $_.id })
    $us = $o.countries | Where-Object { $_.countryId -eq 1 } | Select-Object -First 1
    Add-Case 'E2-12' 'GetParishOptions: the diocese''s vicariates, the free active pastors, the clergy candidates, the countries with HasStates' 'vicariate listed; pastors A and B, not C (another parish), not the inactive one; clergy A, assoc, assist; country 1 has states' "$($r.Status) vicariate=$($vicIds -contains $vicariateId) A=$($pastorIds -contains $pastorA) B=$($pastorIds -contains $pastorB) C=$($pastorIds -contains $pastorC) inactive=$($pastorIds -contains $inactive) clergy=$($clergyIds -contains $pastorA)/$($clergyIds -contains $assoc)/$($clergyIds -contains $assist) member=$($clergyIds -contains $memberId) us=$($us.hasStates) states=$(@($o.states).Count)" ($r.Status -eq 200 -and ($vicIds -contains $vicariateId) -and ($pastorIds -contains $pastorA) -and ($pastorIds -contains $pastorB) -and -not ($pastorIds -contains $pastorC) -and -not ($pastorIds -contains $inactive) -and ($clergyIds -contains $pastorA) -and ($clergyIds -contains $assoc) -and ($clergyIds -contains $assist) -and -not ($clergyIds -contains $memberId) -and $us.hasStates -eq $true -and @($o.states).Count -gt 0)

    $f = Invoke-Download 'ParishProfile' 'GetParishLogo' $adminToken
    Add-Case 'E2-13' 'GetParishLogo when the parish has no logo' '404' "$($f.Status)" ($f.Status -eq 404)
    #endregion

    #region Parish profile: update
    $r = Invoke-Form 'PUT' 'ParishProfile' 'UpdateParishProfile' @{ name = '' } $adminToken
    Add-Case 'E2-14' 'UpdateParishProfile with an empty form' '400' "$($r.Status)" ($r.Status -eq 400)

    $r = Invoke-Form 'PUT' 'ParishProfile' 'UpdateParishProfile' (New-ParishForm) $staffToken
    Add-Case 'E2-15' 'UpdateParishProfile as staff with Read Only on Parish' '403' "$($r.Status)" ($r.Status -eq 403)

    $filesBefore = Get-LogoFiles
    $r = Invoke-Form 'PUT' 'ParishProfile' 'UpdateParishProfile' (New-ParishForm @{ name = "E2E Parish $tag Renamed"; history = 'A long history' }) $adminToken 'logo' 'Our Logo.PNG' $png
    $g = Invoke-Api 'GET' 'ParishProfile' 'GetParishProfile' $null $adminToken
    $p = $g.Data.parish; $clergy = @($g.Data.clergy)
    $dbRow = Get-Scalar "SELECT CAST(ISNULL((SELECT ParishId FROM dbo.UserDetails WHERE Id = $pastorA), 0) AS varchar(12)) + '|' + CAST((SELECT COUNT(*) FROM dbo.ParishClergy WHERE ParishId = $parishId) AS varchar(12)) + '|' + (SELECT Code + '|' + CAST(DioceseId AS varchar(12)) + '|' + ISNULL(LogoFileName, '') FROM dbo.Parish WHERE Id = $parishId);"
    Add-Case 'E2-16' 'UpdateParishProfile with the pastor, an associate, an assistant and a PNG logo' "200 Updated successfully.; name renamed, pastor E2E PastorA, 3 clergy (pastor first), hasLogo true; pastor's user moved to the parish, 2 clergy rows, code and diocese unchanged, logo under a server name, 1 file more" "$($r.Status) $($r.Message); name $($p.name), pastor $($p.pastorName), $($clergy.Count) clergy (first $($clergy[0].roleName)), hasLogo $($p.hasLogo); db $dbRow, files +$((Get-LogoFiles) - $filesBefore)" ($r.Status -eq 200 -and $r.Message -eq 'Updated successfully.' -and $p.name -eq "E2E Parish $tag Renamed" -and $p.pastorName -eq 'E2E PastorA' -and $clergy.Count -eq 3 -and $clergy[0].roleName -eq 'Pastor' -and $clergy[0].userId -eq $pastorA -and $p.hasLogo -eq $true -and $p.history -eq 'A long history' -and $dbRow -like "$parishId|2|$tag|$dioceseId|*" -and -not ($dbRow -like '*Our Logo*') -and $dbRow -like '*.png' -and ((Get-LogoFiles) - $filesBefore) -eq 1)

    $f = Invoke-Download 'ParishProfile' 'GetParishLogo' $adminToken
    Add-Case 'E2-17' 'GetParishLogo returns the stored PNG' '200 image/png, same bytes' "$($f.Status) $($f.ContentType), $($f.Bytes.Length) bytes" ($f.Status -eq 200 -and $f.ContentType -eq 'image/png' -and $f.Bytes.Length -eq $png.Length -and [Linq.Enumerable]::SequenceEqual($f.Bytes, $png))

    $filesBefore = Get-LogoFiles
    $r = Invoke-Form 'PUT' 'ParishProfile' 'UpdateParishProfile' (New-ParishForm) $adminToken 'logo' 'logo.jpg' $jpeg
    $f = Invoke-Download 'ParishProfile' 'GetParishLogo' $adminToken
    Add-Case 'E2-18' 'A new JPEG logo replaces the PNG: the previous file is removed' '200; image/jpeg; same file count' "$($r.Status); $($f.ContentType); files +$((Get-LogoFiles) - $filesBefore)" ($r.Status -eq 200 -and $f.Status -eq 200 -and $f.ContentType -eq 'image/jpeg' -and ((Get-LogoFiles) - $filesBefore) -eq 0)

    $r = Invoke-Form 'PUT' 'ParishProfile' 'UpdateParishProfile' (New-ParishForm) $adminToken 'logo' 'logo.png' $bigPng
    $w = Invoke-Form 'PUT' 'ParishProfile' 'UpdateParishProfile' (New-ParishForm) $adminToken 'logo' 'logo.gif' $png
    Add-Case 'E2-19' 'A logo over 1 MB, then a PNG with a .gif name' '400, 400' "$($r.Status), $($w.Status)" ($r.Status -eq 400 -and $w.Status -eq 400)

    $r = Invoke-Form 'PUT' 'ParishProfile' 'UpdateParishProfile' (New-ParishForm @{ associatePastorIds = @($assoc, $pastorA) }) $adminToken
    Add-Case 'E2-20' 'The pastor chosen again as an associate (validator)' '400' "$($r.Status)" ($r.Status -eq 400)

    $filesBefore = Get-LogoFiles
    $r = Invoke-Form 'PUT' 'ParishProfile' 'UpdateParishProfile' (New-ParishForm @{ pastorId = $pastorC }) $adminToken 'logo' 'logo.png' $png
    Add-Case 'E2-21' 'The pastor of another parish; the new logo file is discarded' '422 The Selected Pastor, Associate Pastors Or Assistant Pastors Are Not Valid For This Parish.; same file count' "$($r.Status) $($r.Message); files +$((Get-LogoFiles) - $filesBefore)" ($r.Status -eq 422 -and $r.Message -eq 'The Selected Pastor, Associate Pastors Or Assistant Pastors Are Not Valid For This Parish.' -and ((Get-LogoFiles) - $filesBefore) -eq 0)

    $r = Invoke-Form 'PUT' 'ParishProfile' 'UpdateParishProfile' (New-ParishForm @{ pastorId = $inactive }) $adminToken
    $w = Invoke-Form 'PUT' 'ParishProfile' 'UpdateParishProfile' (New-ParishForm @{ assistantPastorIds = @($memberId) }) $adminToken
    Add-Case 'E2-22' 'An inactive pastor; a member as assistant pastor' '422, 422' "$($r.Status), $($w.Status)" ($r.Status -eq 422 -and $w.Status -eq 422)

    $r = Invoke-Form 'PUT' 'ParishProfile' 'UpdateParishProfile' (New-ParishForm @{ vicariateId = $foreignVicariateId }) $adminToken
    Add-Case 'E2-23' 'A vicariate of another diocese' '422 The Selected Vicariate Is Not Valid For This Diocese.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The Selected Vicariate Is Not Valid For This Diocese.')

    $r = Invoke-Form 'PUT' 'ParishProfile' 'UpdateParishProfile' (New-ParishForm @{ countryId = $noStateCountryId; zipCode = 'AB1' }) $adminToken
    $w = Invoke-Form 'PUT' 'ParishProfile' 'UpdateParishProfile' (New-ParishForm @{ stateId = $null }) $adminToken
    Add-Case 'E2-24' 'A state of another country; no state for a country with states' '422 The Selected State Does Not Belong To The Country., 422 State Is Required For The Selected Country.' "$($r.Status) $($r.Message), $($w.Status) $($w.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The Selected State Does Not Belong To The Country.' -and $w.Status -eq 422 -and $w.Message -eq 'State Is Required For The Selected Country.')

    $r = Invoke-Form 'PUT' 'ParishProfile' 'UpdateParishProfile' (New-ParishForm @{ email = $mail.parish2 }) $adminToken
    Add-Case 'E2-25' 'The e-mail of another parish' '409 A Parish Or Mission Parish With This Email Already Exists.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'A Parish Or Mission Parish With This Email Already Exists.')

    $r = Invoke-Form 'PUT' 'ParishProfile' 'UpdateParishProfile' (New-ParishForm @{ zipCode = '1234' }) $adminToken
    $w = Invoke-Form 'PUT' 'ParishProfile' 'UpdateParishProfile' (New-ParishForm @{ website = 'www.example.org' }) $adminToken
    $x = Invoke-Form 'PUT' 'ParishProfile' 'UpdateParishProfile' (New-ParishForm @{ establishedOn = '1999-01-01' }) $adminToken
    Add-Case 'E2-26' 'A 4-digit United States zip, a website without http, an establishment before the start (validator)' '400, 400, 400' "$($r.Status), $($w.Status), $($x.Status)" ($r.Status -eq 400 -and $w.Status -eq 400 -and $x.Status -eq 400)

    $r = Invoke-Api 'GET' 'ParishProfile' 'GetPastors' $null $memberToken
    $s = Invoke-Api 'GET' 'ParishProfile' 'GetPastors' $null $staffToken
    $a = Invoke-Api 'GET' 'ParishProfile' 'GetPastors' $null $adminToken
    $list = @($a.Data)
    Add-Case 'E2-27' 'GetPastors: member and staff (Deny on Our Pastors) refused; the administrator gets the pastor first, then the clergy with their role names' '403, 403, 200 with 3 rows: Pastor, Associate Pastor, Assistant Pastor' "$($r.Status), $($s.Status), $($a.Status) with $($list.Count) rows: $(($list | ForEach-Object { $_.roleName }) -join ', ')" ($r.Status -eq 403 -and $s.Status -eq 403 -and $a.Status -eq 200 -and $list.Count -eq 3 -and $list[0].roleName -eq 'Pastor' -and $list[0].email -eq "$tag.pastora$domain" -and $list[1].roleName -eq 'Associate Pastor' -and $list[2].roleName -eq 'Assistant Pastor')

    $filesBefore = Get-LogoFiles
    $r = Invoke-Form 'PUT' 'ParishProfile' 'UpdateParishProfile' (New-ParishForm @{ removeLogo = 'true'; pastorId = $null; associatePastorIds = @(); assistantPastorIds = @(); vicariateId = $null; landline = '(555) 765-4321' }) $adminToken
    $g = Invoke-Api 'GET' 'ParishProfile' 'GetParishProfile' $null $adminToken
    $f = Invoke-Download 'ParishProfile' 'GetParishLogo' $adminToken
    $rows = Get-Scalar "SELECT CAST((SELECT COUNT(*) FROM dbo.ParishClergy WHERE ParishId = $parishId) AS varchar(12)) + '|' + ISNULL((SELECT LogoFileName FROM dbo.Parish WHERE Id = $parishId), 'NULL');"
    Add-Case 'E2-28' 'RemoveLogo with no pastor, no clergy and no vicariate' '200; hasLogo false, 0 clergy, no vicariate; logo 404; 0 clergy rows, LogoFileName NULL, 1 file fewer' "$($r.Status); hasLogo $($g.Data.parish.hasLogo), $(@($g.Data.clergy).Count) clergy, vicariate '$($g.Data.parish.vicariateName)'; logo $($f.Status); db $rows, files $((Get-LogoFiles) - $filesBefore)" ($r.Status -eq 200 -and $g.Data.parish.hasLogo -eq $false -and @($g.Data.clergy).Count -eq 0 -and -not $g.Data.parish.vicariateName -and -not $g.Data.parish.pastorName -and $g.Data.parish.landline -eq '(555) 765-4321' -and $f.Status -eq 404 -and $rows -eq '0|NULL' -and ((Get-LogoFiles) - $filesBefore) -eq -1)
    #endregion

    #region Mission parishes: access and options
    $r = Invoke-Api 'GET' 'MissionParish' 'GetMissionParishes' $null ''
    $m = Invoke-Api 'GET' 'MissionParish' 'GetMissionParishes' $null $memberToken
    Add-Case 'E2-40' 'GetMissionParishes without a token, then as a member' '401, 403' "$($r.Status), $($m.Status)" ($r.Status -eq 401 -and $m.Status -eq 403)

    $r = Invoke-Api 'GET' 'MissionParish' 'GetMissionParishOptions' $null $staffToken
    $s = $r.Data.setting
    Add-Case 'E2-41' 'GetMissionParishOptions as staff (Read Only): the countries, the states and the diocese''s code setting with the main parish''s country and state' "200 isAutoCode true, prefix MP-, country 1, state $stateId" "$($r.Status) isAutoCode $($s.isAutoCode), prefix $($s.prefix), country $($s.mainParishCountryId), state $($s.mainParishStateId), countries $(@($r.Data.countries).Count)" ($r.Status -eq 200 -and $s.isAutoCode -eq $true -and $s.prefix -eq 'MP-' -and $s.mainParishCountryId -eq 1 -and $s.mainParishStateId -eq $stateId -and @($r.Data.countries).Count -gt 0 -and @($r.Data.states).Count -gt 0)

    $r = Invoke-Api 'POST' 'MissionParish' 'SaveMissionParish' @{ name = '' } $adminToken
    $w = Invoke-Api 'POST' 'MissionParish' 'SaveMissionParish' (New-MissionForm) $staffToken
    Add-Case 'E2-42' 'SaveMissionParish with an empty form; as staff with Read Only' '400, 403' "$($r.Status), $($w.Status)" ($r.Status -eq 400 -and $w.Status -eq 403)
    #endregion

    #region Mission parishes: add
    $r = Invoke-Api 'POST' 'MissionParish' 'SaveMissionParish' (New-MissionForm @{ name = "E2E Mission One $tag"; code = 'IGNORED' }) $adminToken
    $mission1 = [int]$r.Data
    $g = Invoke-Api 'GET' 'MissionParish' 'GetMissionParish' $null $adminToken "?id=$mission1"
    Add-Case 'E2-43' 'SaveMissionParish with the diocese generating the codes (the typed code is ignored)' '201 Saved successfully., the new id; code MP-1' "$($r.Status) $($r.Message), id $mission1; code $($g.Data.code), name $($g.Data.name), state $($g.Data.stateName)" ($r.Status -eq 201 -and $r.Message -eq 'Saved successfully.' -and $mission1 -gt 0 -and $g.Status -eq 200 -and $g.Data.code -eq 'MP-1' -and $g.Data.name -eq "E2E Mission One $tag" -and $g.Data.stateName)

    $r = Invoke-Api 'POST' 'MissionParish' 'SaveMissionParish' (New-MissionForm @{ name = "E2E Mission Two $tag"; city = 'Alphaville' }) $adminToken
    $mission2 = [int]$r.Data
    $g = Invoke-Api 'GET' 'MissionParish' 'GetMissionParish' $null $adminToken "?id=$mission2"
    Add-Case 'E2-44' 'A second mission parish takes the next number' '201; code MP-2' "$($r.Status); code $($g.Data.code)" ($r.Status -eq 201 -and $g.Data.code -eq 'MP-2')

    $r = Invoke-Api 'POST' 'MissionParish' 'SaveMissionParish' (New-MissionForm @{ email = $mail.parish2 }) $adminToken
    Add-Case 'E2-45' 'A mission parish with the e-mail of a parish' '409 A Parish Or Mission Parish With This Email Already Exists.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'A Parish Or Mission Parish With This Email Already Exists.')

    $r = Invoke-Api 'POST' 'MissionParish' 'SaveMissionParish' (New-MissionForm @{ countryId = $noStateCountryId; zipCode = 'AB1' }) $adminToken
    $w = Invoke-Api 'POST' 'MissionParish' 'SaveMissionParish' (New-MissionForm @{ stateId = $null }) $adminToken
    Add-Case 'E2-46' 'A state of another country; no state for a country with states' '422 The Selected State Does Not Belong To The Country., 422 State Is Required For The Selected Country.' "$($r.Status) $($r.Message), $($w.Status) $($w.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The Selected State Does Not Belong To The Country.' -and $w.Status -eq 422 -and $w.Message -eq 'State Is Required For The Selected Country.')

    Invoke-Sql "UPDATE Diocese.DioceseSetting SET IsAutoCode = 0 WHERE DioceseId = $dioceseId;" | Out-Null
    $r = Invoke-Api 'POST' 'MissionParish' 'SaveMissionParish' (New-MissionForm) $adminToken
    $w = Invoke-Api 'POST' 'MissionParish' 'SaveMissionParish' (New-MissionForm @{ code = $tag }) $adminToken
    $x = Invoke-Api 'POST' 'MissionParish' 'SaveMissionParish' (New-MissionForm @{ code = "$tag-M3"; name = "E2E Mission Three $tag" }) $adminToken
    $mission3 = [int]$x.Data
    Invoke-Sql "UPDATE Diocese.DioceseSetting SET IsAutoCode = 1 WHERE DioceseId = $dioceseId;" | Out-Null
    Add-Case 'E2-47' 'Manual codes: none typed, the main parish''s code, then a free code' '422 Id Is Required., 409 A Parish Or Mission Parish With This Id Already Exists., 201' "$($r.Status) $($r.Message), $($w.Status) $($w.Message), $($x.Status)" ($r.Status -eq 422 -and $r.Message -eq 'Id Is Required.' -and $w.Status -eq 409 -and $w.Message -eq 'A Parish Or Mission Parish With This Id Already Exists.' -and $x.Status -eq 201 -and $mission3 -gt 0)
    #endregion

    #region Mission parishes: list and read
    $r = Invoke-Api 'GET' 'MissionParish' 'GetMissionParishes' $null $adminToken '?pageNumber=1&pageSize=2'
    $s = Invoke-Api 'GET' 'MissionParish' 'GetMissionParishes' $null $adminToken '?search=MP-'
    $d = Invoke-Api 'GET' 'MissionParish' 'GetMissionParishes' $null $adminToken '?sortBy=city&sortDescending=false'
    $b = Invoke-Api 'GET' 'MissionParish' 'GetMissionParishes' $null $adminToken '?pageSize=100000'
    Add-Case 'E2-48' 'GetMissionParishes: a page of 2 of 3, the search by code prefix, the sort by city, an oversized page' '2 of 3; 2 found; Alphaville first; 400' "$(@($r.Data.items).Count) of $($r.Data.totalCount); $($s.Data.totalCount) found; $(@($d.Data.items)[0].city) first; $($b.Status)" ($r.Status -eq 200 -and @($r.Data.items).Count -eq 2 -and $r.Data.totalCount -eq 3 -and $s.Data.totalCount -eq 2 -and @($d.Data.items)[0].city -eq 'Alphaville' -and $b.Status -eq 400)

    $r = Invoke-Api 'GET' 'MissionParish' 'GetMissionParish' $null $adminToken '?id=2147483647'
    $w = Invoke-Api 'GET' 'MissionParish' 'GetMissionParish' $null $adminToken "?id=$parish2Id"
    Add-Case 'E2-49' 'GetMissionParish with an unknown id, then with the id of a main parish' '404, 404' "$($r.Status), $($w.Status)" ($r.Status -eq 404 -and $w.Status -eq 404)

    $g = Invoke-Api 'GET' 'ParishProfile' 'GetParishProfile' $null $adminToken
    $dd = Invoke-Api 'GET' 'ChurchProfile' 'GetDiocese' $null $adminToken
    Add-Case 'E2-50' 'The profile and the diocese count the new mission parishes' 'profile 3 (count 3), diocese 3' "profile $(@($g.Data.missionParishes).Count) (count $($g.Data.parish.missionParishCount)), diocese $($dd.Data.missionParishCount)" (@($g.Data.missionParishes).Count -eq 3 -and $g.Data.parish.missionParishCount -eq 3 -and $dd.Data.missionParishCount -eq 3)
    #endregion

    #region Mission parishes: update and delete
    $form = New-MissionForm @{ id = $mission1; name = "E2E Mission One $tag Renamed"; code = 'CHANGED' }
    $r = Invoke-Api 'PUT' 'MissionParish' 'UpdateMissionParish' $form $staffToken
    $w = Invoke-Api 'PUT' 'MissionParish' 'UpdateMissionParish' (New-MissionForm @{ id = 0 }) $adminToken
    $x = Invoke-Api 'PUT' 'MissionParish' 'UpdateMissionParish' $form $adminToken
    $g = Invoke-Api 'GET' 'MissionParish' 'GetMissionParish' $null $adminToken "?id=$mission1"
    Add-Case 'E2-51' 'UpdateMissionParish as staff (Read Only), with id 0, then a valid update (the code never changes)' '403, 400, 200 Updated successfully.; renamed, code MP-1' "$($r.Status), $($w.Status), $($x.Status) $($x.Message); $($g.Data.name), code $($g.Data.code)" ($r.Status -eq 403 -and $w.Status -eq 400 -and $x.Status -eq 200 -and $x.Message -eq 'Updated successfully.' -and $g.Data.name -eq "E2E Mission One $tag Renamed" -and $g.Data.code -eq 'MP-1')

    $r = Invoke-Api 'PUT' 'MissionParish' 'UpdateMissionParish' (New-MissionForm @{ id = 2147483647 }) $adminToken
    $w = Invoke-Api 'PUT' 'MissionParish' 'UpdateMissionParish' (New-MissionForm @{ id = $mission1; email = $mail.parish2 }) $adminToken
    $x = Invoke-Api 'PUT' 'MissionParish' 'UpdateMissionParish' (New-MissionForm @{ id = $parish2Id }) $adminToken
    Add-Case 'E2-52' 'UpdateMissionParish with an unknown id, a used e-mail, the id of a main parish' '404, 409, 404' "$($r.Status), $($w.Status), $($x.Status)" ($r.Status -eq 404 -and $w.Status -eq 409 -and $x.Status -eq 404)

    Invoke-Sql "UPDATE dbo.UserDetails SET ParishId = $mission1 WHERE Id = $memberId;" | Out-Null
    $r = Invoke-Api 'DELETE' 'MissionParish' 'DeleteMissionParish' $null $adminToken "?id=$mission1"
    Invoke-Sql "UPDATE dbo.UserDetails SET ParishId = $parishId WHERE Id = $memberId;" | Out-Null
    Add-Case 'E2-53' 'DeleteMissionParish while a user is attached' '409 This Mission Parish Has Users And Cannot Be Deleted.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'This Mission Parish Has Users And Cannot Be Deleted.')

    $s = Invoke-Api 'DELETE' 'MissionParish' 'DeleteMissionParish' $null $staffToken "?id=$mission1"
    $r = Invoke-Api 'DELETE' 'MissionParish' 'DeleteMissionParish' $null $adminToken "?id=$mission1"
    $w = Invoke-Api 'DELETE' 'MissionParish' 'DeleteMissionParish' $null $adminToken "?id=$mission1"
    $l = Invoke-Api 'GET' 'MissionParish' 'GetMissionParishes' $null $adminToken
    $deleted = Get-Scalar "SELECT CAST(IsDeleted AS varchar(1)) FROM dbo.Parish WHERE Id = $mission1;"
    Add-Case 'E2-54' 'DeleteMissionParish as staff, then by the administrator, then again' '403, 200 Deleted successfully., 404; 2 left, soft deleted' "$($s.Status), $($r.Status) $($r.Message), $($w.Status); $($l.Data.totalCount) left, IsDeleted $deleted" ($s.Status -eq 403 -and $r.Status -eq 200 -and $r.Message -eq 'Deleted successfully.' -and $w.Status -eq 404 -and $l.Data.totalCount -eq 2 -and $deleted -eq '1')

    $r = Invoke-Api 'DELETE' 'MissionParish' 'DeleteMissionParish' $null $adminToken "?id=$parish2Id"
    $check = Get-Scalar "SELECT CAST(IsDeleted AS varchar(1)) FROM dbo.Parish WHERE Id = $parish2Id;"
    Add-Case 'E2-55' 'DeleteMissionParish with the id of another parish' '404, the parish untouched' "$($r.Status), IsDeleted $check" ($r.Status -eq 404 -and $check -eq '0')
    #endregion
}
finally
{
    #region Cleanup
    $stored = @(Invoke-Sql "SELECT LogoFileName FROM dbo.Parish WHERE DioceseId = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag') AND LogoFileName IS NOT NULL;" | Where-Object { $_ -and $_.Trim() })
    foreach ($name in $stored) { Remove-Item (Join-Path $logoFolder $name.Trim()) -Force -ErrorAction SilentlyContinue }
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
UPDATE dbo.Parish SET PastorId = NULL WHERE DioceseId = @DioceseId;
UPDATE dbo.Diocese SET BishopId = NULL WHERE Id = @DioceseId;
UPDATE dbo.Vicariate SET VicarId = NULL WHERE DioceseId = @DioceseId;
DELETE pc FROM dbo.ParishClergy AS pc INNER JOIN dbo.Parish AS p ON p.Id = pc.ParishId WHERE p.DioceseId = @DioceseId;
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @DioceseId;
DELETE up FROM Parish.UserProfile AS up INNER JOIN dbo.UserDetails AS u ON u.Id = up.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId AND MainParishId IS NOT NULL;
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Vicariate WHERE DioceseId = @DioceseId;
DELETE FROM Diocese.CodeCounter WHERE DioceseId = @DioceseId;
DELETE FROM Diocese.DioceseSetting WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain') + (SELECT COUNT(*) FROM dbo.Vicariate WHERE Code = N'$tag') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'E2-99' 'Cleanup: the test diocese, vicariate, parishes, mission parishes, accounts, rights and logo files are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
