# End-to-end checks of Parish phase 4 step B (the religious men, religious women and seminarians shared by the Parish and Diocese portals through DPCommon)
# against a running Parish API, a running Diocese API and the development database.
# Usage (both APIs must be running; direct: Parish http://localhost:5084 and Diocese http://localhost:5083; through the gateway: http://localhost:5080/parish and
# http://localhost:5080/diocese):
#   powershell -File e2e-phase4-religious.ps1 [-ParishUrl http://localhost:5084] [-DioceseUrl http://localhost:5083]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with two parishes and their mission parishes, a parish reader role, a diocese reader role, their rights, two parish
# administrators, a parish reader, a diocese administrator and a diocese reader (e-mails ending @e2e.catholicconnect.local, random passwords generated here) and
# removes everything it created in the finally block, the people, their accounts and their photo files included. No existing row is changed. When no other
# diocese has a parish, a parish id that does not exist stands for "a parish of another diocese".
param([string]$ParishUrl = 'http://localhost:5084', [string]$DioceseUrl = 'http://localhost:5083')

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

function Invoke-Api([string]$base, [string]$method, [string]$controller, [string]$action, $body, [string]$token, [string]$query = '')
{
    $headers = @{}
    if ($token) { $headers['Authorization'] = "Bearer $token" }
    $arguments = @{ Uri = "$base/api/v1/$controller/$action$query"; Method = $method; Headers = $headers; UseBasicParsing = $true }
    if ($null -ne $body) { $arguments['Body'] = [Text.Encoding]::UTF8.GetBytes(($body | ConvertTo-Json -Compress -Depth 8)); $arguments['ContentType'] = 'application/json; charset=utf-8' }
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

function Invoke-Photo([string]$base, [string]$controller, [string]$token, [int]$id, [string]$fileName, [byte[]]$fileContent)
{
    # Windows PowerShell 5.1 has no -Form: the multipart body (the id and one file part) is built by hand.
    $boundary = "----e2e$([guid]::NewGuid().ToString('N'))"
    $stream = New-Object System.IO.MemoryStream
    $writer = New-Object System.IO.StreamWriter($stream, (New-Object System.Text.UTF8Encoding $false))
    $writer.NewLine = "`r`n"
    $writer.WriteLine("--$boundary")
    $writer.WriteLine('Content-Disposition: form-data; name="id"')
    $writer.WriteLine()
    $writer.WriteLine("$id")
    $writer.WriteLine("--$boundary")
    $writer.WriteLine("Content-Disposition: form-data; name=`"photo`"; filename=`"$fileName`"")
    $writer.WriteLine('Content-Type: application/octet-stream')
    $writer.WriteLine()
    $writer.Flush()
    $stream.Write($fileContent, 0, $fileContent.Length)
    $writer.WriteLine()
    $writer.WriteLine("--$boundary--")
    $writer.Flush()
    try
    {
        $response = Invoke-WebRequest -Uri "$base/api/v1/$controller/UploadPhoto" -Method Post -Headers @{ Authorization = "Bearer $token" } -Body $stream.ToArray() -ContentType "multipart/form-data; boundary=$boundary" -UseBasicParsing
        return ConvertTo-Answer ([int]$response.StatusCode) $response.Content
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        return ConvertTo-Answer ([int]$failure.StatusCode) ((New-Object System.IO.StreamReader($failure.GetResponseStream())).ReadToEnd())
    }
}

function Invoke-Download([string]$base, [string]$controller, [string]$token, [int]$id)
{
    try
    {
        $response = Invoke-WebRequest -Uri "$base/api/v1/$controller/GetPhoto?id=$id" -Method Get -Headers @{ Authorization = "Bearer $token" } -UseBasicParsing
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

function New-Person([hashtable]$changes = @{})
{
    $person = @{ firstName = 'Clare'; lastName = "E2E$tag"; dateOfBirth = '1975-04-05'; bloodGroupId = 1; designationId = 3; mobile = '(555) 444-5566';
                 email = $mail.c1; addressLine1 = '5 Convent Lane'; city = 'Testville'; stateId = $stateId; countryId = 1; zipCode = '12345'; isMailingSameAsPhysical = $true;
                 hasPortalAccess = $false; isActive = $true; isLocked = $false; educations = @(); formations = @() }
    foreach ($key in $changes.Keys) { $person[$key] = $changes[$key] }
    return $person
}
#endregion

$tag = "e4r$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passReader = New-Password; $passClare = New-Password; $passClare2 = New-Password
$mail = @{ admin = "$tag.admin$domain"; admin2 = "$tag.admin2$domain"; reader = "$tag.reader$domain"; dadmin = "$tag.dadmin$domain"; dreader = "$tag.dreader$domain";
           c1 = "$tag.c1$domain"; c2 = "$tag.c2$domain"; c3 = "$tag.c3$domain"; c4 = "$tag.c4$domain"; clare = "$tag.clare$domain"; x = "$tag.x$domain" }
$settings = Get-Content (Join-Path $project 'appsettings.Development.json') -Raw | ConvertFrom-Json
$photoFolder = Join-Path $settings.ApplicationFilePath.Doc_BasePath 'People\Photos'
$png = [byte[]](0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0x0D, 0x49, 0x48, 0x44, 0x52, 1, 2, 3, 4, 5, 6, 7, 8)
$jpeg = [byte[]](0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, 0x4A, 0x46, 0x49, 0x46, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9)
$gif = [byte[]](0x47, 0x49, 0x46, 0x38, 0x39, 0x61, 1, 2, 3, 4)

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
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E Reader $tag', 2, 0, @ParishId);
DECLARE @ReaderRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Role (Name, RoleType, IsSystem, DioceseId) VALUES (N'E2E Diocese Reader $tag', 1, 0, @DioceseId);
DECLARE @DReaderRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId,  N'$($mail.admin)',   @pa, N'E2E', N'Admin',   1, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)',  @pa, N'E2E', N'Admin2',  1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.reader)',  @pr, N'E2E', N'Reader',  @ReaderRoleId, 1, 0, 0, 1),
 (@DioceseId, NULL,       N'$($mail.dadmin)',  @pa, N'E2E', N'DAdmin',  1, 1, 0, 1, 0),
 (@DioceseId, NULL,       N'$($mail.dreader)', @pr, N'E2E', N'DReader', @DReaderRoleId, 1, 0, 1, 0);
-- The parish reader: Read Only on Religious Men (36), Deny on Religious Women (37). The diocese: Admin Read/Write on 15, 16 and 43; the diocese reader Read Only on 15.
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @ReaderRoleId, 36, 2), (@ParishId, @ReaderRoleId, 37, 0);
INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight) VALUES (@DioceseId, 1, 15, 1), (@DioceseId, 1, 16, 1), (@DioceseId, 1, 43, 1), (@DioceseId, @DReaderRoleId, 15, 2);
SELECT CAST(@DioceseId AS varchar(12)) + '|' + CAST(@ParishId AS varchar(12)) + '|' + CAST(@Parish2Id AS varchar(12)) + '|' + CAST(@Mission1Id AS varchar(12)) + '|' + CAST(@Mission2Id AS varchar(12))
     + '|' + CAST(@StateId AS varchar(12)) + '|' + CAST(ISNULL((SELECT TOP (1) Id FROM dbo.Parish WHERE DioceseId <> @DioceseId AND MainParishId IS NULL AND IsDeleted = 0 ORDER BY Id), 2147483646) AS varchar(12));
"@
    $ids = (Get-Scalar $setup).Split('|')
    $dioceseId = [int]$ids[0]; $parishId = [int]$ids[1]; $parish2Id = [int]$ids[2]; $mission1 = [int]$ids[3]; $mission2 = [int]$ids[4]; $stateId = [int]$ids[5]; $foreignParish = [int]$ids[6]

    $tokens = @{}
    $signIns = @()
    foreach ($entry in @(@('admin', $ParishUrl, $passAdmin), @('admin2', $ParishUrl, $passAdmin), @('reader', $ParishUrl, $passReader), @('dadmin', $DioceseUrl, $passAdmin), @('dreader', $DioceseUrl, $passReader)))
    {
        $s = Invoke-Api $entry[1] 'POST' 'Authentication' 'SignIn' @{ email = $mail[$entry[0]]; password = $entry[2] } ''
        $tokens[$entry[0]] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'E4-30' 'Setup: two parish administrators, the parish reader, the diocese administrator and the diocese reader sign in' '200 x5' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region Access and options
    $r = Invoke-Api $ParishUrl 'GET' 'ReligiousMen' 'GetPeople' $null ''
    $w = Invoke-Api $DioceseUrl 'GET' 'Seminarians' 'GetPeople' $null ''
    Add-Case 'E4-31' 'GetPeople without a token on both portals' '401, 401' "$($r.Status), $($w.Status)" ($r.Status -eq 401 -and $w.Status -eq 401)

    $o = Invoke-Api $ParishUrl 'GET' 'ReligiousWomen' 'GetPersonOptions' $null $tokens.admin
    $designations = @($o.Data.designations | ForEach-Object { $_.id })
    $stages = @($o.Data.formationStages | ForEach-Object { $_.id })
    $prefixes = @($o.Data.prefixes | ForEach-Object { $_.id })
    $levelFourProgram = @($o.Data.programs | Where-Object { $_.educationLevelId -eq 4 })[0].id
    $m = Invoke-Api $ParishUrl 'GET' 'ReligiousMen' 'GetPersonOptions' $null $tokens.admin
    $menStages = @($m.Data.formationStages | ForEach-Object { $_.id })
    Add-Case 'E4-32' 'GetPersonOptions in the Parish portal: designations offered to religious people only, the stages and prefixes of the type, the own parish and its mission parish' 'designations 3-6 (not 1, 2, 13); women stages 8-14, men stages 1-7; women prefixes 5, 19, 22, 23; 1 parish (own), 1 mission parish' "$($o.Status) designations $($designations -join ','); women $($stages -join ','), men $($menStages -join ','); prefixes $($prefixes -join ','); parishes $(@($o.Data.parishes | ForEach-Object { $_.id }) -join ','), missions $(@($o.Data.missionParishes).Count)" ($o.Status -eq 200 -and -not ($designations -contains 1) -and -not ($designations -contains 2) -and -not ($designations -contains 13) -and ($designations -contains 3) -and ($stages -contains 8) -and -not ($stages -contains 1) -and ($menStages -contains 1) -and -not ($menStages -contains 8) -and (@($prefixes | Sort-Object) -join ',') -eq '5,19,22,23' -and @($o.Data.parishes).Count -eq 1 -and @($o.Data.parishes)[0].id -eq $parishId -and @($o.Data.missionParishes).Count -eq 1 -and $levelFourProgram -gt 0)

    $d = Invoke-Api $DioceseUrl 'GET' 'ReligiousWomen' 'GetPersonOptions' $null $tokens.dadmin
    Add-Case 'E4-33' 'GetPersonOptions in the Diocese portal: every main parish and mission parish of the diocese' '2 parishes, 2 mission parishes' "$($d.Status) parishes $(@($d.Data.parishes).Count), missions $(@($d.Data.missionParishes).Count)" ($d.Status -eq 200 -and @($d.Data.parishes).Count -eq 2 -and @($d.Data.missionParishes).Count -eq 2)

    $r = Invoke-Api $ParishUrl 'POST' 'ReligiousWomen' 'SavePerson' @{ firstName = '' } $tokens.admin
    $w = Invoke-Api $ParishUrl 'POST' 'ReligiousMen' 'SavePerson' (New-Person @{ email = $mail.x }) $tokens.reader
    $x = Invoke-Api $ParishUrl 'GET' 'ReligiousWomen' 'GetPeople' $null $tokens.reader
    $y = Invoke-Api $ParishUrl 'GET' 'ReligiousMen' 'GetPeople' $null $tokens.reader
    $z = Invoke-Api $DioceseUrl 'POST' 'ReligiousMen' 'SavePerson' (New-Person @{ email = $mail.x; parishId = $parishId }) $tokens.dreader
    $v = Invoke-Api $DioceseUrl 'GET' 'Seminarians' 'GetPeople' $null $tokens.dreader
    Add-Case 'E4-34' 'An empty form; the parish reader (Read Only on Religious Men, Deny on Religious Women); the diocese reader (Read Only on Religious Men, nothing on Seminarians)' '400; 403 save, 403 women, 200 men; 403 save, 403 seminarians' "$($r.Status); $($w.Status), $($x.Status), $($y.Status); $($z.Status), $($v.Status)" ($r.Status -eq 400 -and $w.Status -eq 403 -and $x.Status -eq 403 -and $y.Status -eq 200 -and $z.Status -eq 403 -and $v.Status -eq 403)
    #endregion

    #region Add, read, sign-in
    $clare = New-Person @{ parishId = $parish2Id; missionParishId = $mission1; prefixId = 19; middleName = 'Q'; designationId = 4; consecrators = 'Bishop Test'; fax = '555 000 1111'; notes = 'Teaches Music.';
                           baptismDate = '1975-05-01'; baptismParish = 'Saint Test'; reconciliationDate = '1983-04-01'; ordinationWitness1 = 'Witness One'; burialRites = 'None';
                           isMailingSameAsPhysical = $false; mailingAddressLine1 = 'PO Box 9'; mailingCity = 'Testville'; mailingStateId = $stateId; mailingCountryId = 1; mailingZipCode = '12345-6789';
                           hasPortalAccess = $true; loginEmail = $mail.clare; password = $passClare; confirmPassword = $passClare;
                           educations = @(@{ educationLevelId = 4; educationProgramId = $levelFourProgram; institution = 'State University'; yearOfPassing = 1997; notes = 'Honours.' });
                           formations = @(@{ formationStageId = 8; institution = 'Novitiate House'; headOfInstitution = 'Mother Superior'; dateFrom = '1998-01-01'; dateTo = '1999-12-31'; place = 'Testville' }) }
    $r = Invoke-Api $ParishUrl 'POST' 'ReligiousWomen' 'SavePerson' $clare $tokens.admin
    $clareId = [int]$r.Data
    $g = Invoke-Api $ParishUrl 'GET' 'ReligiousWomen' 'GetPerson' $null $tokens.admin "?id=$clareId"
    $p = $g.Data.person
    $account = Get-Scalar "SELECT CAST(PrimaryRoleId AS varchar(12)) + '|' + CAST(ISNULL(ParishId, 0) AS varchar(12)) + '|' + CAST(HasParishPortalAccess AS varchar(1)) + '|' + CAST(HasDiocesePortalAccess AS varchar(1)) FROM dbo.UserDetails WHERE Email = N'$($mail.clare)' AND IsDeleted = 0;"
    $signIn = Invoke-Api $ParishUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail.clare; password = $passClare } ''
    Add-Case 'E4-35' 'SavePerson (Religious Women) by the parish Admin with sacraments, a mailing address, grids and sign-in access; a parish id sent by the browser is ignored' '201 Saved Successfully.; own parish, the mission parish, 1 education, 1 formation, the sacraments, the login e-mail; no password in the answer; a role 9 account of the parish; the person signs in' "$($r.Status) $($r.Message); parish $($p.parishId), mission $($p.missionParishId), edu $(@($g.Data.educations).Count), form $(@($g.Data.formations).Count), reconciliation $($g.Data.sacrament.reconciliationDate), login $($p.loginEmail); password leak $($g.Raw -match '(?i)"password'); account $account; sign-in $($signIn.Status)" ($r.Status -eq 201 -and $r.Message -eq 'Saved Successfully.' -and $p.parishId -eq $parishId -and $p.missionParishId -eq $mission1 -and @($g.Data.educations).Count -eq 1 -and @($g.Data.formations).Count -eq 1 -and ([string]$g.Data.sacrament.reconciliationDate).StartsWith('1983-04-01') -and $g.Data.sacrament.ordinationWitness1 -eq 'Witness One' -and $p.mailingZipCode -eq '12345-6789' -and $p.loginEmail -eq $mail.clare -and $p.prefixId -eq 19 -and -not ($g.Raw -match '(?i)"password') -and $account -eq "9|$parishId|1|0" -and $signIn.Status -eq 200)
    #endregion

    #region Business rules
    $r = Invoke-Api $ParishUrl 'POST' 'ReligiousMen' 'SavePerson' (New-Person @{ email = $mail.x; bloodGroupId = $null }) $tokens.admin
    $w = Invoke-Api $ParishUrl 'POST' 'ReligiousMen' 'SavePerson' (New-Person @{ email = $mail.x; designationId = 1 }) $tokens.admin
    $x = Invoke-Api $ParishUrl 'POST' 'ReligiousMen' 'SavePerson' (New-Person @{ email = $mail.x; missionParishId = $mission2 }) $tokens.admin
    $y = Invoke-Api $ParishUrl 'POST' 'ReligiousMen' 'SavePerson' (New-Person @{ email = $mail.x; formations = @(@{ formationStageId = 8; institution = 'House'; headOfInstitution = 'Head'; dateFrom = '1998-01-01'; dateTo = '1999-01-01' }) }) $tokens.admin
    $z = Invoke-Api $ParishUrl 'POST' 'ReligiousMen' 'SavePerson' (New-Person @{ email = $mail.x; stateId = $null }) $tokens.admin
    Add-Case 'E4-36' 'Rules of the procedure: no blood group for a religious man; the Bishop designation; a mission parish of another parish; a women formation stage on a man; no state for a country with states' '422 Blood Group Is Required., 422 The Selected Designation Is Not Valid., 422 The Selected Mission Parish Is Not Valid For The Parish., 422 An Education Or Formation Row Is Not Valid., 422 State Is Required For The Selected Country.' "$($r.Status) $($r.Message), $($w.Status) $($w.Message), $($x.Status) $($x.Message), $($y.Status) $($y.Message), $($z.Status) $($z.Message)" ($r.Status -eq 422 -and $r.Message -eq 'Blood Group Is Required.' -and $w.Status -eq 422 -and $w.Message -eq 'The Selected Designation Is Not Valid.' -and $x.Status -eq 422 -and $x.Message -eq 'The Selected Mission Parish Is Not Valid For The Parish.' -and $y.Status -eq 422 -and $y.Message -eq 'An Education Or Formation Row Is Not Valid.' -and $z.Status -eq 422 -and $z.Message -eq 'State Is Required For The Selected Country.')

    $r = Invoke-Api $ParishUrl 'POST' 'ReligiousMen' 'SavePerson' (New-Person @{ email = $mail.c1 }) $tokens.admin
    $w = Invoke-Api $ParishUrl 'POST' 'ReligiousMen' 'SavePerson' (New-Person @{ email = $mail.x; hasPortalAccess = $true; loginEmail = $mail.admin; password = $passClare; confirmPassword = $passClare }) $tokens.admin
    $x = Invoke-Api $ParishUrl 'POST' 'ReligiousMen' 'SavePerson' (New-Person @{ email = $mail.x; hasPortalAccess = $true; loginEmail = $mail.x }) $tokens.admin
    Add-Case 'E4-37' 'A contact e-mail used by another religious person; a sign-in e-mail used by another account; sign-in access without a password' '409 A Religious Person With This Email Already Exists., 409 An Account With This Sign-In Email Already Exists., 400' "$($r.Status) $($r.Message), $($w.Status) $($w.Message), $($x.Status)" ($r.Status -eq 409 -and $r.Message -eq 'A Religious Person With This Email Already Exists.' -and $w.Status -eq 409 -and $w.Message -eq 'An Account With This Sign-In Email Already Exists.' -and $x.Status -eq 400)

    $r = Invoke-Api $DioceseUrl 'POST' 'ReligiousMen' 'SavePerson' (New-Person @{ email = $mail.x }) $tokens.dadmin
    $w = Invoke-Api $DioceseUrl 'POST' 'ReligiousMen' 'SavePerson' (New-Person @{ email = $mail.x; parishId = $foreignParish }) $tokens.dadmin
    $x = Invoke-Api $DioceseUrl 'POST' 'ReligiousMen' 'SavePerson' (New-Person @{ email = $mail.x; parishId = $mission1 }) $tokens.dadmin
    $y = Invoke-Api $DioceseUrl 'POST' 'ReligiousMen' 'SavePerson' (New-Person @{ email = $mail.c2; firstName = 'Mark'; parishId = $parish2Id; missionParishId = $mission2; designationId = 5 }) $tokens.dadmin
    $markId = [int]$y.Data
    $z = Invoke-Api $DioceseUrl 'POST' 'Seminarians' 'SavePerson' (New-Person @{ email = $mail.c3; firstName = 'Sam'; bloodGroupId = $null; designationId = 6 }) $tokens.dadmin
    $samId = [int]$z.Data
    $samParish = Get-Scalar "SELECT ISNULL(CAST(ParishId AS varchar(12)), 'none') FROM dbo.ReligiousPerson WHERE Id = $samId;"
    Add-Case 'E4-38' 'Diocese portal: a religious man needs a parish of the diocese (none, another diocese, a mission parish); a man of parish two; a seminarian without a parish or blood group' '422 Parish Is Required., 422 The Selected Parish Is Not Valid For This Diocese. (x2), 201, 201 (no parish)' "$($r.Status) $($r.Message), $($w.Status) $($w.Message), $($x.Status), $($y.Status), $($z.Status) parish $samParish" ($r.Status -eq 422 -and $r.Message -eq 'Parish Is Required.' -and $w.Status -eq 422 -and $w.Message -eq 'The Selected Parish Is Not Valid For This Diocese.' -and $x.Status -eq 422 -and $y.Status -eq 201 -and $markId -gt 0 -and $z.Status -eq 201 -and $samParish -eq 'none')
    #endregion

    #region Scope and type
    $a = Invoke-Api $ParishUrl 'GET' 'ReligiousWomen' 'GetPerson' $null $tokens.admin2 "?id=$clareId"
    $b = Invoke-Api $ParishUrl 'GET' 'ReligiousMen' 'GetPerson' $null $tokens.admin "?id=$clareId"
    $c = Invoke-Api $ParishUrl 'GET' 'ReligiousMen' 'GetPerson' $null $tokens.admin "?id=$markId"
    $e = Invoke-Api $ParishUrl 'GET' 'ReligiousMen' 'GetPerson' $null $tokens.admin2 "?id=$markId"
    $f = Invoke-Api $DioceseUrl 'GET' 'ReligiousWomen' 'GetPerson' $null $tokens.dadmin "?id=$clareId"
    $h = Invoke-Api $ParishUrl 'DELETE' 'ReligiousWomen' 'DeletePerson' $null $tokens.admin2 "?id=$clareId"
    Add-Case 'E4-39' 'Scope: the other parish cannot read or delete the woman; another page type cannot read her; parish one cannot read the man of parish two, parish two can; the diocese reads everyone' '404, 404, 404, 200, 200, 404' "$($a.Status), $($b.Status), $($c.Status), $($e.Status), $($f.Status), $($h.Status)" ($a.Status -eq 404 -and $b.Status -eq 404 -and $c.Status -eq 404 -and $e.Status -eq 200 -and $f.Status -eq 200 -and $f.Data.person.parishName -like 'E2E Parish *' -and $h.Status -eq 404)
    #endregion

    #region Update
    $changed = $clare.Clone()
    $changed['id'] = $clareId; $changed['parishId'] = $parishId; $changed['firstName'] = 'Clara'; $changed['password'] = ''; $changed['confirmPassword'] = ''
    $changed['educations'] = @(@{ educationLevelId = 2; institution = 'High School'; yearOfPassing = 1993 }, @{ educationLevelId = 4; educationProgramId = $levelFourProgram; institution = 'State University'; yearOfPassing = 1997 })
    $changed['formations'] = @()
    $r = Invoke-Api $ParishUrl 'PUT' 'ReligiousWomen' 'UpdatePerson' $changed $tokens.admin
    $g = Invoke-Api $ParishUrl 'GET' 'ReligiousWomen' 'GetPerson' $null $tokens.admin "?id=$clareId"
    $old = Invoke-Api $ParishUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail.clare; password = $passClare } ''
    $changed['password'] = $passClare2; $changed['confirmPassword'] = $passClare2
    $u = Invoke-Api $DioceseUrl 'PUT' 'ReligiousWomen' 'UpdatePerson' $changed $tokens.dadmin
    $new = Invoke-Api $ParishUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail.clare; password = $passClare2 } ''
    $stale = Invoke-Api $ParishUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail.clare; password = $passClare } ''
    Add-Case 'E4-40' 'UpdatePerson in the Parish portal: renamed, the grids replaced, an empty password keeps the old one; then in the Diocese portal with a new password' '200 Updated Successfully.; Clara, 2 educations, 0 formations; old password signs in; 200; new signs in, old refused' "$($r.Status) $($r.Message); $($g.Data.person.firstName), edu $(@($g.Data.educations).Count), form $(@($g.Data.formations).Count); old $($old.Status); $($u.Status); new $($new.Status), old $($stale.Status)" ($r.Status -eq 200 -and $r.Message -eq 'Updated Successfully.' -and $g.Data.person.firstName -eq 'Clara' -and @($g.Data.educations).Count -eq 2 -and @($g.Data.formations).Count -eq 0 -and $old.Status -eq 200 -and $u.Status -eq 200 -and $new.Status -eq 200 -and $stale.Status -ne 200)
    #endregion

    #region Photo
    $filesBefore = Get-PhotoFiles
    $r = Invoke-Photo $ParishUrl 'ReligiousWomen' $tokens.admin $clareId 'face.png' $png
    $f = Invoke-Download $DioceseUrl 'ReligiousWomen' $tokens.dadmin $clareId
    $afterFirst = (Get-PhotoFiles) - $filesBefore
    $w = Invoke-Photo $DioceseUrl 'ReligiousWomen' $tokens.dadmin $clareId 'face.jpg' $jpeg
    $j = Invoke-Download $ParishUrl 'ReligiousWomen' $tokens.admin $clareId
    $afterSecond = (Get-PhotoFiles) - $filesBefore
    $x = Invoke-Photo $ParishUrl 'ReligiousWomen' $tokens.admin $clareId 'face.gif' $gif
    $y = Invoke-Photo $ParishUrl 'ReligiousWomen' $tokens.admin2 $clareId 'face.png' $png
    $afterRefusals = (Get-PhotoFiles) - $filesBefore
    Add-Case 'E4-41' 'UploadPhoto in one portal, GetPhoto in the other (one shared folder, P28); a JPEG replaces the PNG; a GIF; a person of another parish' '200 Photo Uploaded Successfully., the same PNG bytes (+1 file); 200, image/jpeg (still +1); 400; 404 (no file left behind)' "$($r.Status) $($r.Message), $($f.Status) $($f.Bytes.Length)B (+$afterFirst); $($w.Status), $($j.ContentType) (+$afterSecond); $($x.Status); $($y.Status) (+$afterRefusals)" ($r.Status -eq 200 -and $r.Message -eq 'Photo Uploaded Successfully.' -and $f.Status -eq 200 -and [Linq.Enumerable]::SequenceEqual($f.Bytes, $png) -and $afterFirst -eq 1 -and $w.Status -eq 200 -and $j.ContentType -eq 'image/jpeg' -and $afterSecond -eq 1 -and $x.Status -eq 400 -and $y.Status -eq 404 -and $afterRefusals -eq 1)

    $r = Invoke-Api $ParishUrl 'DELETE' 'ReligiousWomen' 'RemovePhoto' $null $tokens.admin "?id=$clareId"
    $f = Invoke-Download $ParishUrl 'ReligiousWomen' $tokens.admin $clareId
    $w = Invoke-Api $ParishUrl 'DELETE' 'ReligiousWomen' 'RemovePhoto' $null $tokens.admin "?id=$clareId"
    $hasPhoto = (Invoke-Api $ParishUrl 'GET' 'ReligiousWomen' 'GetPerson' $null $tokens.admin "?id=$clareId").Data.person.hasPhoto
    Add-Case 'E4-42' 'RemovePhoto removes the file; the photo is gone; a second removal finds nothing' '200 Photo Removed Successfully. (0 files left); 404; 404; hasPhoto false' "$($r.Status) $($r.Message) (+$((Get-PhotoFiles) - $filesBefore)); $($f.Status); $($w.Status); hasPhoto $hasPhoto" ($r.Status -eq 200 -and $r.Message -eq 'Photo Removed Successfully.' -and ((Get-PhotoFiles) - $filesBefore) -eq 0 -and $f.Status -eq 404 -and $w.Status -eq 404 -and $hasPhoto -eq $false)
    #endregion

    #region Lists
    $null = Invoke-Api $ParishUrl 'POST' 'ReligiousMen' 'SavePerson' (New-Person @{ email = $mail.c4; firstName = 'Adam'; lastName = "A$tag" }) $tokens.admin
    $r = Invoke-Api $ParishUrl 'GET' 'ReligiousMen' 'GetPeople' $null $tokens.reader '?pageNumber=1&pageSize=10&sortBy=name'
    $d = Invoke-Api $DioceseUrl 'GET' 'ReligiousMen' 'GetPeople' $null $tokens.dreader "?search=E2E$tag&sortBy=parishName&sortDescending=true"
    $s = Invoke-Api $DioceseUrl 'GET' 'ReligiousWomen' 'GetPeople' $null $tokens.dadmin "?search=$tag.c1"
    $b = Invoke-Api $ParishUrl 'GET' 'ReligiousMen' 'GetPeople' $null $tokens.admin '?pageSize=100000'
    Add-Case 'E4-43' 'GetPeople: the parish reader sees only the men of parish one; the diocese reader sees the men of every parish (search by last name, sort by parish descending); search by e-mail; an oversized page' '1 man (Adam) in the parish; 1 man (Mark) in the diocese search; 1 woman by e-mail; 400' "$($r.Data.totalCount) ($(@($r.Data.items)[0].firstName)); $($d.Data.totalCount) ($(@($d.Data.items)[0].firstName), $(@($d.Data.items)[0].parishName)); $($s.Data.totalCount); $($b.Status)" ($r.Status -eq 200 -and $r.Data.totalCount -eq 1 -and @($r.Data.items)[0].firstName -eq 'Adam' -and $d.Status -eq 200 -and $d.Data.totalCount -eq 1 -and @($d.Data.items)[0].firstName -eq 'Mark' -and $s.Data.totalCount -eq 1 -and $b.Status -eq 400)
    #endregion

    #region Delete
    $null = Invoke-Photo $ParishUrl 'ReligiousWomen' $tokens.admin $clareId 'face.png' $png
    $filesBefore = Get-PhotoFiles
    $r = Invoke-Api $DioceseUrl 'DELETE' 'ReligiousWomen' 'DeletePerson' $null $tokens.dreader "?id=$clareId"
    $w = Invoke-Api $DioceseUrl 'DELETE' 'ReligiousWomen' 'DeletePerson' $null $tokens.dadmin "?id=$clareId"
    $g = Invoke-Api $ParishUrl 'GET' 'ReligiousWomen' 'GetPerson' $null $tokens.admin "?id=$clareId"
    $deleted = Get-Scalar "SELECT CAST(IsDeleted AS varchar(1)) FROM dbo.UserDetails WHERE Email = N'$($mail.clare)';"
    $dead = Invoke-Api $ParishUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail.clare; password = $passClare2 } ''
    $again = Invoke-Api $DioceseUrl 'DELETE' 'ReligiousWomen' 'DeletePerson' $null $tokens.dadmin "?id=$clareId"
    Add-Case 'E4-44' 'DeletePerson: refused to the diocese reader; the diocese Admin deletes the woman with her account and photo; a second delete finds nothing' '403; 200 Deleted Successfully.; 404; account deleted; sign-in refused; one file fewer; 404' "$($r.Status); $($w.Status) $($w.Message); $($g.Status); deleted $deleted; sign-in $($dead.Status); $((Get-PhotoFiles) - $filesBefore); $($again.Status)" ($r.Status -eq 403 -and $w.Status -eq 200 -and $w.Message -eq 'Deleted Successfully.' -and $g.Status -eq 404 -and $deleted -eq '1' -and $dead.Status -ne 200 -and ((Get-PhotoFiles) - $filesBefore) -eq -1 -and $again.Status -eq 404)
    #endregion
}
finally
{
    #region Cleanup
    $stored = @(Invoke-Sql "SELECT rp.PhotoFileName FROM dbo.ReligiousPerson AS rp INNER JOIN dbo.Diocese AS d ON d.Id = rp.DioceseId WHERE d.Code = N'$tag' AND rp.PhotoFileName IS NOT NULL;" | Where-Object { $_ -and $_.Trim() })
    foreach ($name in $stored) { Remove-Item (Join-Path $photoFolder $name.Trim()) -Force -ErrorAction SilentlyContinue }
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DELETE e FROM dbo.ReligiousPersonEducation AS e INNER JOIN dbo.ReligiousPerson AS rp ON rp.Id = e.PersonId WHERE rp.DioceseId = @DioceseId;
DELETE f FROM dbo.ReligiousPersonFormation AS f INNER JOIN dbo.ReligiousPerson AS rp ON rp.Id = f.PersonId WHERE rp.DioceseId = @DioceseId;
DELETE s FROM dbo.ReligiousPersonSacrament AS s INNER JOIN dbo.ReligiousPerson AS rp ON rp.Id = s.PersonId WHERE rp.DioceseId = @DioceseId;
DELETE FROM dbo.ReligiousPerson WHERE DioceseId = @DioceseId;
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @DioceseId;
DELETE FROM Diocese.ModuleRight WHERE DioceseId = @DioceseId;
DELETE up FROM Parish.UserProfile AS up INNER JOIN dbo.UserDetails AS u ON u.Id = up.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE DioceseId = @DioceseId OR ParishId IN (SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId AND MainParishId IS NOT NULL;
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM dbo.ReligiousPerson WHERE Email LIKE N'$tag.%$domain') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'E4-99' 'Cleanup: the test diocese, parishes, roles, rights, religious people, grids, sacraments, accounts and photo files are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Parish URL: $ParishUrl    Diocese URL: $DioceseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
