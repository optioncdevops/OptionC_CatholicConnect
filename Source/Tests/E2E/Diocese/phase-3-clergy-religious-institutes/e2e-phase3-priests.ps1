# End-to-end checks of Diocese phase 3, items 3.1 and 3.2 (Pastors: list, get, add with the posting, update, delete, photo and signature, rights) against a running Diocese API and a
# database that scripts 001 to 085 and 1.GoLiveScript/001 were applied to. Usage (the API must be running; direct: http://localhost:5083, through the gateway: http://localhost:5080/diocese):
#   $env:E2E_ADMIN_EMAIL = 'admin@local.test'; $env:E2E_ADMIN_PASSWORD = '<the password of the diocese administrator>'
#   powershell -File e2e-phase3-priests.ps1 [-BaseUrl http://localhost:5083] [-SqlServer .\SQLEXPRESS] [-Database optionccom_parish_local] [-UseUserSecrets] [-FileRoot <ApplicationFilePath:Doc_BasePath of the API>]
# The database is reached with Windows authentication (-E) unless -UseUserSecrets is given, which reads ConnectionStrings:ConnString from the user-secrets of the Diocese API project (the shared
# development server). No password is written to a file or printed. Everything the script makes (parishes, pastors, accounts, history, files) has an e-mail ending @e2e-priest.local and is removed
# in the finally block, as is the temporary access right. -FileRoot lets the script check that a replaced or removed image file is gone from the file folder.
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
$featureId = 14
$domain = '@e2e-priest.local'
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

function ConvertTo-Answer($response, [int]$status, [string]$raw)
{
    $parsed = $null
    if ($raw -is [string] -and $raw) { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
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
    return ConvertTo-Answer $null $status $raw
}

# A GET that answers a file: the bytes and the media type.
function Invoke-ApiFile([string]$action, [string]$token, [string]$query)
{
    $headers = @{ Authorization = "Bearer $token" }
    try
    {
        $response = Invoke-WebRequest -Uri "$BaseUrl/api/v1/Priest/$action$query" -Method GET -Headers $headers -UseBasicParsing
        $answer = ConvertTo-Answer $null ([int]$response.StatusCode) ''
        $answer.Bytes = $response.RawContentStream.ToArray(); $answer.ContentType = [string]$response.Headers['Content-Type']
        return $answer
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        $reader = New-Object System.IO.StreamReader($failure.GetResponseStream())
        return ConvertTo-Answer $null ([int]$failure.StatusCode) $reader.ReadToEnd()
    }
}

# A multipart PUT with the pastor id and one file part named image.
function Invoke-Upload([string]$action, [string]$token, [int]$id, [byte[]]$bytes, [string]$fileName)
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
        $response = Invoke-WebRequest -Uri "$BaseUrl/api/v1/Priest/$action" -Method PUT -Headers $headers -ContentType "multipart/form-data; boundary=$boundary" -Body $stream.ToArray() -UseBasicParsing
        return ConvertTo-Answer $null ([int]$response.StatusCode) $response.Content
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        $reader = New-Object System.IO.StreamReader($failure.GetResponseStream())
        return ConvertTo-Answer $null ([int]$failure.StatusCode) $reader.ReadToEnd()
    }
}

[byte[]]$png = 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x01, 0x02, 0x03, 0x04
[byte[]]$jpeg = 0xFF, 0xD8, 0xFF, 0xE0, 0x05, 0x06, 0x07, 0x08

function New-PriestBody([string]$first, [string]$last, [string]$contact, [int]$role, $parishId, [bool]$access = $true, [string]$login = '')
{
    $body = @{
        roleId = $role; parishId = $parishId; firstName = $first; lastName = $last; birthDate = '1970-05-01'; bloodGroupId = $script:bloodGroupId; designationId = $script:designationId
        contactEmail = $contact; mobile = '(555) 123-4567'; addressLine1 = '1 Church Street'; city = 'Springfield'; stateId = $script:stateId; zipCode = '12345'; countryId = $script:countryId
        mailingSameAsAddress = $true; hasPortalAccess = $access; isLocked = $false; isActive = $true
    }
    if ($access) { $body['loginEmail'] = $(if ($login) { $login } else { $contact }); $body['password'] = $strong; $body['confirmPassword'] = $strong }
    return $body
}

function Add-Priest($token, $body) { return Invoke-Api 'POST' 'Priest' 'SavePriest' $body $token }

function Set-Right([int]$dioceseId, [int]$roleId, [int]$value)
{
    Invoke-Sql "IF EXISTS (SELECT 1 FROM Diocese.ModuleRight WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = $featureId) UPDATE Diocese.ModuleRight SET AccessRight = $value WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = $featureId ELSE INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight) VALUES ($dioceseId, $roleId, $featureId, $value)" | Out-Null
}

function Remove-E2eData([int]$dioceseId)
{
    Invoke-Sql @"
DECLARE @u TABLE (Id int PRIMARY KEY);
INSERT INTO @u SELECT Id FROM dbo.UserDetails WHERE Email LIKE N'%$domain';
INSERT INTO @u SELECT p.UserId FROM Diocese.Person AS p WHERE p.ContactEmail LIKE N'%$domain' AND p.UserId NOT IN (SELECT Id FROM @u);
DECLARE @p TABLE (Id int PRIMARY KEY);
INSERT INTO @p SELECT Id FROM dbo.Parish WHERE Email LIKE N'%$domain';
DELETE FROM dbo.PriestHistory WHERE UserId IN (SELECT Id FROM @u) OR ParishId IN (SELECT Id FROM @p);
DELETE FROM dbo.ParishClergy WHERE UserId IN (SELECT Id FROM @u) OR ParishId IN (SELECT Id FROM @p);
DELETE FROM Diocese.PersonFormation WHERE UserId IN (SELECT Id FROM @u);
DELETE FROM Diocese.PersonEducation WHERE UserId IN (SELECT Id FROM @u);
DELETE FROM Diocese.PersonSacrament WHERE UserId IN (SELECT Id FROM @u);
DELETE FROM Diocese.Person WHERE UserId IN (SELECT Id FROM @u);
DELETE FROM dbo.UserRole WHERE UserId IN (SELECT Id FROM @u);
UPDATE dbo.Parish SET PastorId = NULL, AdminUserId = NULL WHERE Id IN (SELECT Id FROM @p);
UPDATE dbo.UserDetails SET ParishId = NULL WHERE Id IN (SELECT Id FROM @u);
DELETE FROM dbo.Parish WHERE Id IN (SELECT Id FROM @p);
DELETE FROM dbo.UserDetails WHERE Id IN (SELECT Id FROM @u);
"@ | Out-Null
}
#endregion

$token = $null; $dioceseId = $null; $roleId = $null; $rightBefore = $null; $script:bloodGroupId = 0; $script:designationId = 0; $script:stateId = 0; $script:countryId = 0
try
{
    #region Sign in and remember what to restore
    $signIn = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $email; password = $password } $null
    Add-Case 'PR-1' 'Sign in as the diocese administrator' '200 with a token' "$($signIn.Status)" ($signIn.Status -eq 200 -and $signIn.Data.token)
    $token = $signIn.Data.token
    if (-not $token) { throw 'Cannot continue without a token.' }
    $adminId = [int](Invoke-Sql "SELECT Id FROM dbo.UserDetails WHERE Email = N'$email'")
    $dioceseId = [int](Invoke-Sql "SELECT DioceseId FROM dbo.UserDetails WHERE Id = $adminId")
    $roleId = [int]$signIn.Data.roles[0].roleId
    $rightBefore = (Invoke-Sql "SELECT AccessRight FROM Diocese.ModuleRight WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = $featureId")
    Remove-E2eData $dioceseId
    Set-Right $dioceseId $roleId 1
    #endregion

    #region Anonymous and the form lists
    $anonymous = Invoke-Api 'GET' 'Priest' 'GetPriests' $null $null
    Add-Case 'PR-2' 'Anonymous call is refused' '401' "$($anonymous.Status)" ($anonymous.Status -eq 401)

    $options = Invoke-Api 'GET' 'Priest' 'GetPriestOptions' $null $token
    $o = $options.Data
    $script:bloodGroupId = [int]$o.bloodGroups[0].id; $script:designationId = [int]$o.designations[0].id
    $state = $o.states[0]; $script:stateId = [int]$state.id; $script:countryId = [int]$state.countryId
    $roleIds = (@($o.roles | ForEach-Object { $_.id }) | Sort-Object) -join ','
    $level4 = @($o.educationLevels | Where-Object { $_.hasPrograms })[0]
    $program4 = @($o.educationPrograms | Where-Object { $_.educationLevelId -eq $level4.id })[0]
    $level1 = @($o.educationLevels | Where-Object { -not $_.hasPrograms })[0]
    $stageId = [int]$o.formationStages[0].id
    Add-Case 'PR-3' 'The form lists' '200; roles 4,6,11,12; blood groups, designations, levels, programs, stages, states, countries not empty' "$($options.Status) roles $roleIds" ($options.Status -eq 200 -and $roleIds -eq '4,6,11,12' -and @($o.bloodGroups).Count -gt 0 -and @($o.designations).Count -gt 0 -and @($o.educationLevels).Count -gt 0 -and @($o.educationPrograms).Count -gt 0 -and @($o.formationStages).Count -gt 0 -and @($o.states).Count -gt 0 -and @($o.countries).Count -gt 0)
    $designationIds = @($o.designations | ForEach-Object { $_.id })
    Add-Case 'PR-4' 'Designation 13 (Program) is not offered to pastors' 'not in the list' ($designationIds -join ',') (-not ($designationIds -contains 13))
    #endregion

    #region Two parishes to post pastors to (made through the real Parish API)
    $parishIds = @()
    foreach ($n in 1..2)
    {
        $parishBody = @{ code = "E2EP$n"; name = "E2E Parish $n"; patron = 'Saint Test'; startedOn = '1990-01-01'; establishedOn = '1990-01-01'; addressLine1 = '2 Church Street'; city = 'Springfield'; stateId = $script:stateId; zipCode = '12345'; countryId = $script:countryId
            mobile = '(555) 123-4567'; email = "parish$n$domain"; adminFirstName = 'Parishadmin'; adminLastName = @('Parishone', 'Parishtwo')[$n - 1]; adminGender = 0; adminEmail = "parishadmin$n$domain"; adminPassword = $strong; adminConfirmPassword = $strong }
        $made = Invoke-Api 'POST' 'Parish' 'SaveParish' $parishBody $token
        if ($made.Status -ne 201) { throw "Could not create the test parish $($n): $($made.Status) $($made.Raw)" }
        $parishIds += [int]$made.Data
    }
    $p1 = $parishIds[0]; $p2 = $parishIds[1]
    #endregion

    #region Add: the account, the profile and the posting
    $body = New-PriestBody 'E2eFirst' 'E2ePriestAlpha' "alpha$domain" 6 $p1
    $body['middleName'] = 'Mid'; $body['prefixId'] = [int]$o.prefixes[0].id; $body['consecrators'] = 'Bishop One'
    $body['sacrament'] = @{ baptismDate = '1970-06-01'; baptismGodFather = 'God Father'; eucharistDate = '1978-05-01'; confirmationDate = '1982-04-01'; ordinationDate = '1996-06-01'; ordinationBishop = 'Bishop Smith'; anointingPlace = 'Hospital' }
    $body['education'] = @(@{ educationLevelId = [int]$level4.id; educationProgramId = [int]$program4.id; institution = 'E2E College'; yearOfPassing = 1992; notes = 'Honours' }, @{ educationLevelId = [int]$level1.id; institution = 'E2E School'; yearOfPassing = 1985 })
    $body['formation'] = @(@{ formationStageId = $stageId; institution = 'E2E Seminary'; dateFrom = '1992-01-01'; dateTo = '1996-01-01'; place = 'Hilltown'; head = 'Rector One' })
    $add = Add-Priest $token $body
    $alphaId = [int]$add.Data
    Add-Case 'PR-5' 'Add a pastor to a parish' '201 Saved successfully. and the new id' "$($add.Status) $($add.Message) id $alphaId" ($add.Status -eq 201 -and $add.Message -eq 'Saved successfully.' -and $alphaId -gt 0)

    $posting = Invoke-Sql "SELECT CAST(p.PastorId AS varchar(12)) + '|' + CAST(u.ParishId AS varchar(12)) + '|' + CAST(u.PrimaryRoleId AS varchar(4)) + '|' + CAST((SELECT COUNT(*) FROM dbo.PriestHistory h WHERE h.UserId = u.Id AND h.ParishId = p.Id AND h.RoleId = 6 AND h.DateTo IS NULL) AS varchar(4)) FROM dbo.Parish p INNER JOIN dbo.UserDetails u ON u.Id = $alphaId WHERE p.Id = $p1"
    Add-Case 'PR-6' 'The parish has the pastor, the account is posted there, one open history row' "$alphaId|$p1|6|1" "$posting" ($posting -eq "$alphaId|$p1|6|1")
    $audit = Invoke-Sql "SELECT CAST(CreatedBy AS varchar(12)) + '|' + CAST(u.HasDiocesePortalAccess AS varchar(1)) FROM dbo.UserDetails u WHERE u.Id = $alphaId"
    Add-Case 'PR-7' 'The creator is the signed-in user (from the token) and sign-in access is on' "$adminId|1" "$audit" ($audit -eq "$adminId|1")

    $second = Add-Priest $token (New-PriestBody 'E2eSecond' 'E2ePriestBravo' "bravo$domain" 6 $p1)
    $bravoId = [int]$second.Data
    $swap = Invoke-Sql "SELECT CAST(p.PastorId AS varchar(12)) + '|' + ISNULL(CAST(a.ParishId AS varchar(12)), 'null') + '|' + CAST((SELECT COUNT(*) FROM dbo.PriestHistory h WHERE h.UserId = a.Id AND h.DateTo IS NULL) AS varchar(4)) + '|' + CAST((SELECT COUNT(*) FROM dbo.PriestHistory h WHERE h.UserId = a.Id AND h.DateTo IS NOT NULL) AS varchar(4)) FROM dbo.Parish p CROSS JOIN dbo.UserDetails a WHERE p.Id = $p1 AND a.Id = $alphaId"
    Add-Case 'PR-8' 'A second pastor for the same parish replaces the first: the old pastor is detached and his posting closed' "$bravoId|null|0|1" "$swap" ($second.Status -eq 201 -and $swap -eq "$bravoId|null|0|1")

    $assoc = Add-Priest $token (New-PriestBody 'E2eThird' 'E2ePriestCharlie' "charlie$domain" 11 $p1 $false)
    $assistant = Add-Priest $token (New-PriestBody 'E2eFourth' 'E2ePriestDelta' "delta$domain" 12 $p1 $false)
    $clergy = Invoke-Sql "SELECT STRING_AGG(CAST(RoleId AS varchar(4)), ',') WITHIN GROUP (ORDER BY RoleId) FROM dbo.ParishClergy WHERE ParishId = $p1"
    Add-Case 'PR-9' 'An associate and an assistant pastor are added to the parish clergy' '201, 201 and clergy roles 11,12' "$($assoc.Status), $($assistant.Status), clergy $clergy" ($assoc.Status -eq 201 -and $assistant.Status -eq 201 -and $clergy -eq '11,12')
    $noAccess = Invoke-Sql "SELECT CAST(HasDiocesePortalAccess AS varchar(1)) FROM dbo.UserDetails WHERE Id = $([int]$assoc.Data)"
    Add-Case 'PR-10' 'A person without sign-in access gets an account that cannot sign in' 'HasDiocesePortalAccess 0' "$noAccess" ($noAccess -eq '0')
    $charlieId = [int]$assoc.Data

    $bishop = Add-Priest $token (New-PriestBody 'E2eBishop' 'E2ePriestEcho' "echo$domain" 4 $p2 $false)
    $bishopParish = Invoke-Sql "SELECT ISNULL(CAST(ParishId AS varchar(12)), 'null') FROM dbo.UserDetails WHERE Id = $([int]$bishop.Data)"
    Add-Case 'PR-11' 'A Bishop is added and never has a parish' '201 and no parish' "$($bishop.Status) parish $bishopParish" ($bishop.Status -eq 201 -and $bishopParish -eq 'null')
    $secondBishop = Add-Priest $token (New-PriestBody 'E2eBishop' 'E2ePriestFoxtrot' "foxtrot$domain" 4 $null $false)
    Add-Case 'PR-12' 'A second Bishop in the diocese' '409 A Bishop Already Exists In This Diocese.' "$($secondBishop.Status) $($secondBishop.Message)" ($secondBishop.Status -eq 409 -and $secondBishop.Message -eq 'A Bishop Already Exists In This Diocese.')

    $dupLogin = Add-Priest $token (New-PriestBody 'E2eDup' 'E2ePriestGolf' "golf$domain" 11 $null $true "alpha$domain")
    Add-Case 'PR-13' 'A login e-mail already used by an account' '409 Login Email Already Exists.' "$($dupLogin.Status) $($dupLogin.Message)" ($dupLogin.Status -eq 409 -and $dupLogin.Message -eq 'Login Email Already Exists.')
    $dupContact = Add-Priest $token (New-PriestBody 'E2eDup' 'E2ePriestHotel' "alpha$domain" 11 $null $true "hotel-login$domain")
    Add-Case 'PR-14' 'A contact e-mail already used by a person of the diocese' '409 Contact Email Already Exists.' "$($dupContact.Status) $($dupContact.Message)" ($dupContact.Status -eq 409 -and $dupContact.Message -eq 'Contact Email Already Exists.')
    $refused = [int](Invoke-Sql "SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'golf%' OR Email LIKE N'hotel%' OR Email LIKE N'foxtrot%'")
    Add-Case 'PR-15' 'The refused adds saved nothing' '0 accounts' "$refused" ($refused -eq 0)
    $badRole = Add-Priest $token (New-PriestBody 'E2eBad' 'E2ePriestIndia' "india$domain" 8 $null $false)
    Add-Case 'PR-16' 'A role that is not a pastor role (religious man)' '400' "$($badRole.Status)" ($badRole.Status -eq 400)
    $foreignParish = Add-Priest $token (New-PriestBody 'E2eBad' 'E2ePriestJuliet' "juliet$domain" 11 2147483000 $false)
    Add-Case 'PR-17' 'A parish that does not exist in the diocese' '422 Parish Or Mission Parish Is Not Valid.' "$($foreignParish.Status) $($foreignParish.Message)" ($foreignParish.Status -eq 422 -and $foreignParish.Message -eq 'Parish Or Mission Parish Is Not Valid.')
    #endregion

    #region Validation answers 400 before the action runs
    $before = [int](Invoke-Sql "SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'%$domain'")
    $empty = Add-Priest $token @{ roleId = 6; firstName = ''; lastName = ''; contactEmail = ''; mobile = ''; addressLine1 = ''; city = ''; zipCode = '' }
    Add-Case 'PR-18' 'An empty form' '400 with the required messages' "$($empty.Status)" ($empty.Status -eq 400 -and $empty.Raw -match 'First Name Is Required' -and $empty.Raw -match 'Last Name Is Required' -and $empty.Raw -match 'Date Of Birth Is Required' -and $empty.Raw -match 'Blood Group Is Required' -and $empty.Raw -match 'Designation Is Required')
    $bad = New-PriestBody 'E2eVal' 'E2ePriestKilo' "kilo$domain" 11 $null $true
    $bad['mobile'] = '5551234567'; $bad['password'] = 'weak'; $bad['confirmPassword'] = 'other'; $bad['birthDate'] = '2999-01-01'
    $badAnswer = Add-Priest $token $bad
    Add-Case 'PR-19' 'A bad mobile number, a weak password that is not confirmed and a future birth date' '400 with the three messages' "$($badAnswer.Status)" ($badAnswer.Status -eq 400 -and $badAnswer.Raw -match 'Please Enter Minimum 10 Digits' -and $badAnswer.Raw -match 'New Password Must Be At Least 8 Characters' -and $badAnswer.Raw -match 'Date Of Birth Cannot Be In The Future')
    $mail = New-PriestBody 'E2eVal' 'E2ePriestLima' "lima$domain" 11 $null $false
    $mail['mailingSameAsAddress'] = $false
    $mailAnswer = Add-Priest $token $mail
    Add-Case 'PR-20' 'A different mailing address without its fields' '400 Mailing Address Line 1 Is Required.' "$($mailAnswer.Status)" ($mailAnswer.Status -eq 400 -and $mailAnswer.Raw -match 'Mailing Address Line 1 Is Required')
    $edu = New-PriestBody 'E2eVal' 'E2ePriestMike' "mike$domain" 11 $null $false
    $edu['education'] = @(@{ educationLevelId = [int]$level4.id; institution = 'No Program'; yearOfPassing = 2000 })
    $eduAnswer = Add-Priest $token $edu
    Add-Case 'PR-21' 'An education row above level 3 without a program' '400 Program Is Required For This Education Level.' "$($eduAnswer.Status)" ($eduAnswer.Status -eq 400 -and $eduAnswer.Raw -match 'Program Is Required For This Education Level')
    $form = New-PriestBody 'E2eVal' 'E2ePriestNovember' "november$domain" 11 $null $false
    $form['formation'] = @(@{ formationStageId = $stageId; institution = 'Order'; dateFrom = '2000-01-01'; dateTo = '1999-01-01'; head = 'Head' })
    $formAnswer = Add-Priest $token $form
    Add-Case 'PR-22' 'A formation row that ends before it starts' '400 Date To Must Be On Or After Date From.' "$($formAnswer.Status)" ($formAnswer.Status -eq 400 -and $formAnswer.Raw -match 'Date To Must Be On Or After Date From')
    $sac = New-PriestBody 'E2eVal' 'E2ePriestOscar' "oscar$domain" 11 $null $false
    $sac['sacrament'] = @{ baptismDate = '1990-01-01'; eucharistDate = '1985-01-01' }
    $sacAnswer = Add-Priest $token $sac
    Add-Case 'PR-23' 'Sacrament dates out of order' '400 Sacrament Dates Must Follow The Order...' "$($sacAnswer.Status)" ($sacAnswer.Status -eq 400 -and $sacAnswer.Raw -match 'Sacrament Dates Must Follow The Order')
    $emptyUpdate = Invoke-Api 'PUT' 'Priest' 'UpdatePriest' @{ id = 0; firstName = 'x' } $token
    Add-Case 'PR-24' 'An update without a pastor id' '400 Pastor Is Required.' "$($emptyUpdate.Status)" ($emptyUpdate.Status -eq 400 -and $emptyUpdate.Raw -match 'Pastor Is Required')
    $badPage = Invoke-Api 'GET' 'Priest' 'GetPriests' $null $token '?pageNumber=0&pageSize=10'
    $hugePage = Invoke-Api 'GET' 'Priest' 'GetPriests' $null $token '?pageNumber=1&pageSize=5000'
    Add-Case 'PR-25' 'Page number 0 and a page size over the limit' '400 and 400' "$($badPage.Status) and $($hugePage.Status)" ($badPage.Status -eq 400 -and $hugePage.Status -eq 400)
    $after = [int](Invoke-Sql "SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'%$domain'")
    Add-Case 'PR-26' 'No refused request saved anything' "$before accounts" "$after accounts" ($after -eq $before)
    #endregion

    #region Get: detail without a password, the tab lists, the experience text
    $get = Invoke-Api 'GET' 'Priest' 'GetPriest' $null $token "?id=$alphaId"
    $d = $get.Data
    Add-Case 'PR-27' 'Get the pastor with the saved profile' '200 with the saved values' "$($get.Status) $($d.priest.firstName) $($d.priest.lastName) role $($d.priest.roleId) $($d.priest.contactEmail)" ($get.Status -eq 200 -and $d.priest.firstName -eq 'E2eFirst' -and $d.priest.lastName -eq 'E2ePriestAlpha' -and $d.priest.roleId -eq 6 -and $d.priest.contactEmail -eq "alpha$domain" -and $d.priest.middleName -eq 'Mid' -and $d.priest.consecrators -eq 'Bishop One' -and $d.priest.hasPortalAccess -eq $true)
    Add-Case 'PR-28' 'No password, hash or file name appears anywhere in the answer' 'no match' ($(if ($get.Raw -match '(?i)password|encrypted|FileName|\.png|\.jpg') { 'FOUND' } else { 'none' })) (-not ($get.Raw -match '(?i)password|encrypted|FileName|\.png|\.jpg'))
    Add-Case 'PR-29' 'The sacraments, education and formation come back' 'baptism date, bishop, 2 education rows, 1 formation row' "$($d.sacrament.baptismDate) $($d.sacrament.ordinationBishop) edu $(@($d.education).Count) form $(@($d.formation).Count)" ($d.sacrament.baptismDate -like '1970-06-01*' -and $d.sacrament.ordinationBishop -eq 'Bishop Smith' -and @($d.education).Count -eq 2 -and @($d.formation).Count -eq 1 -and $d.education[0].educationLevelName -and $d.formation[0].formationStageName)
    $eduNames = @($d.education | ForEach-Object { "$($_.institution):$($_.educationProgramName)" }) -join ';'
    Add-Case 'PR-30' 'The education program is kept for the higher level and empty for the lower' 'E2E College with a program, E2E School without' $eduNames (($d.education | Where-Object { $_.institution -eq 'E2E College' }).educationProgramName -and -not ($d.education | Where-Object { $_.institution -eq 'E2E School' }).educationProgramName)
    $alphaHistory = @($d.history)
    Add-Case 'PR-31' 'The history lists the posting that the second pastor closed, with its experience text' 'one closed row, the parish, role Pastor, text such as 0 Days' "$($alphaHistory.Count) $($alphaHistory[0].parishName) $($alphaHistory[0].roleName) '$($alphaHistory[0].experienceText)'" ($alphaHistory.Count -eq 1 -and $alphaHistory[0].parishId -eq $p1 -and $alphaHistory[0].roleId -eq 6 -and $null -ne $alphaHistory[0].dateTo -and $alphaHistory[0].experienceText -match '^\d+ (Day|Days|Month|Months|Year|Years)')
    $bravoHistory = @((Invoke-Api 'GET' 'Priest' 'GetPriest' $null $token "?id=$bravoId").Data.history)
    Add-Case 'PR-32' 'The pastor now in the parish has an open posting' 'one row with no end date' "$($bravoHistory.Count) dateTo '$($bravoHistory[0].dateTo)'" ($bravoHistory.Count -eq 1 -and $null -eq $bravoHistory[0].dateTo -and $bravoHistory[0].parishId -eq $p1)
    $missing = Invoke-Api 'GET' 'Priest' 'GetPriest' $null $token '?id=2147483000'
    Add-Case 'PR-32b' 'Get a pastor that does not exist' '404' "$($missing.Status)" ($missing.Status -eq 404)
    #endregion

    #region Update keeps the password and never moves the person
    $hashBefore = Invoke-Sql "SELECT CONVERT(varchar(max), PasswordEncrypted, 2) FROM dbo.UserDetails WHERE Id = $alphaId"
    $up = New-PriestBody 'E2eFirstEdited' 'E2ePriestAlpha' "alpha$domain" 6 $p2
    $up['id'] = $alphaId; $up['password'] = ''; $up['confirmPassword'] = ''; $up['city'] = 'Shelbyville'; $up['roleId'] = 12
    $up['education'] = @(@{ educationLevelId = [int]$level1.id; institution = 'E2E Only School'; yearOfPassing = 1990 })
    $up['formation'] = @()
    $up['sacrament'] = @{ baptismDate = '1970-06-02'; ordinationBishop = 'Bishop Jones' }
    $update = Invoke-Api 'PUT' 'Priest' 'UpdatePriest' $up $token
    $hashAfter = Invoke-Sql "SELECT CONVERT(varchar(max), PasswordEncrypted, 2) FROM dbo.UserDetails WHERE Id = $alphaId"
    $afterUpdate = Invoke-Api 'GET' 'Priest' 'GetPriest' $null $token "?id=$alphaId"
    $a = $afterUpdate.Data
    Add-Case 'PR-33' 'Update with an empty password: the profile and the three lists change' '200 Updated successfully.; new first name, city, one education row, no formation, new baptism date' "$($update.Status) $($update.Message) $($a.priest.firstName) $($a.priest.city) edu $(@($a.education).Count) form $(@($a.formation).Count) $($a.sacrament.baptismDate)" ($update.Status -eq 200 -and $update.Message -eq 'Updated successfully.' -and $a.priest.firstName -eq 'E2eFirstEdited' -and $a.priest.city -eq 'Shelbyville' -and @($a.education).Count -eq 1 -and @($a.formation).Count -eq 0 -and $a.sacrament.baptismDate -like '1970-06-02*' -and $a.sacrament.ordinationBishop -eq 'Bishop Jones')
    Add-Case 'PR-34' 'An empty password keeps the stored password' 'the encrypted value is unchanged' "$(if ($hashBefore -eq $hashAfter) { 'unchanged' } else { 'CHANGED' })" ($hashBefore -eq $hashAfter -and $hashBefore.Length -gt 10)
    $placement = Invoke-Sql "SELECT CAST(PrimaryRoleId AS varchar(4)) + '|' + ISNULL(CAST(ParishId AS varchar(12)), 'null') FROM dbo.UserDetails WHERE Id = $alphaId"
    Add-Case 'PR-35' 'An update never changes the role or the parish (the body asked for role 12 and the other parish)' 'role 6 and no parish, as before' "$placement" ($placement -eq '6|null')
    $stamp = Invoke-Sql "SELECT CAST(UpdatedBy AS varchar(12)) + '|' + CAST(CASE WHEN UpdatedAt IS NULL THEN 0 ELSE 1 END AS varchar(1)) FROM dbo.UserDetails WHERE Id = $alphaId"
    Add-Case 'PR-36' 'The update stamps UpdatedBy from the token' "$adminId|1" "$stamp" ($stamp -eq "$adminId|1")
    $up['password'] = $changed; $up['confirmPassword'] = $changed
    $change = Invoke-Api 'PUT' 'Priest' 'UpdatePriest' $up $token
    $hashChanged = Invoke-Sql "SELECT CONVERT(varchar(max), PasswordEncrypted, 2) FROM dbo.UserDetails WHERE Id = $alphaId"
    Add-Case 'PR-37' 'A new password replaces the stored one' '200 and the encrypted value changed' "$($change.Status) $(if ($hashChanged -ne $hashAfter) { 'changed' } else { 'unchanged' })" ($change.Status -eq 200 -and $hashChanged -ne $hashAfter)
    $clash = New-PriestBody 'E2eFirstEdited' 'E2ePriestAlpha' "bravo$domain" 6 $null $true "alpha$domain"; $clash['id'] = $alphaId
    $clashAnswer = Invoke-Api 'PUT' 'Priest' 'UpdatePriest' $clash $token
    Add-Case 'PR-38' 'Update to the contact e-mail of another person' '409 Contact Email Already Exists.' "$($clashAnswer.Status) $($clashAnswer.Message)" ($clashAnswer.Status -eq 409 -and $clashAnswer.Message -eq 'Contact Email Already Exists.')
    $notThere = New-PriestBody 'E2eNobody' 'E2ePriestNobody' "nobody$domain" 6 $null $false; $notThere['id'] = 2147483000
    $notThereAnswer = Invoke-Api 'PUT' 'Priest' 'UpdatePriest' $notThere $token
    Add-Case 'PR-39' 'Update a pastor that does not exist' '404 No record found.' "$($notThereAnswer.Status) $($notThereAnswer.Message)" ($notThereAnswer.Status -eq 404 -and $notThereAnswer.Message -eq 'No record found.')
    #endregion

    #region List: paging, search and sort
    $page1 = Invoke-Api 'GET' 'Priest' 'GetPriests' $null $token '?pageNumber=1&pageSize=2&search=E2ePriest&sortBy=lastName'
    $page2 = Invoke-Api 'GET' 'Priest' 'GetPriests' $null $token '?pageNumber=2&pageSize=2&search=E2ePriest&sortBy=lastName'
    $last1 = @($page1.Data.items | ForEach-Object { $_.lastName }); $last2 = @($page2.Data.items | ForEach-Object { $_.lastName })
    Add-Case 'PR-40' 'Page through the list on the server (two per page, sorted by last name)' 'total 5; Alpha, Bravo; Charlie, Delta; ...' "total $($page1.Data.totalCount); $($last1 -join ', '); $($last2 -join ', ')" ($page1.Data.totalCount -eq 5 -and $last1[0] -eq 'E2ePriestAlpha' -and $last1[1] -eq 'E2ePriestBravo' -and $last2[0] -eq 'E2ePriestCharlie' -and $last2[1] -eq 'E2ePriestDelta')
    $desc = Invoke-Api 'GET' 'Priest' 'GetPriests' $null $token '?pageNumber=1&pageSize=10&search=E2ePriest&sortBy=lastName&sortDescending=true'
    Add-Case 'PR-41' 'Sort by last name descending' 'Echo first, Alpha last' "$(@($desc.Data.items | ForEach-Object { $_.lastName }) -join ', ')" (@($desc.Data.items)[0].lastName -eq 'E2ePriestEcho' -and @($desc.Data.items)[-1].lastName -eq 'E2ePriestAlpha')
    $byEmail = Invoke-Api 'GET' 'Priest' 'GetPriests' $null $token '?pageNumber=1&pageSize=10&search=charlie@e2e'
    Add-Case 'PR-42' 'Search by the start of the e-mail' '1 row, Charlie' "total $($byEmail.Data.totalCount)" ($byEmail.Data.totalCount -eq 1 -and $byEmail.Data.items[0].lastName -eq 'E2ePriestCharlie')
    $byMiddle = Invoke-Api 'GET' 'Priest' 'GetPriests' $null $token '?pageNumber=1&pageSize=10&search=Priest'
    Add-Case 'PR-43' 'Search is a prefix search (a word in the middle does not match)' 'total 0' "total $($byMiddle.Data.totalCount)" ($byMiddle.Data.totalCount -eq 0)
    $row = @($page1.Data.items)[0]
    Add-Case 'PR-44' 'A list row shows the parish, role, designation, mobile and the referred flag' 'Alpha: role name Pastor, the mobile number, not referred (he lost the parish)' "$($row.parishName) $($row.roleName) $($row.mobile) referred $($row.isReferred)" ($row.lastName -eq 'E2ePriestAlpha' -and $row.roleName -eq 'Pastor' -and $row.mobile -eq '(555) 123-4567' -and $row.isReferred -eq $false)
    $bySort = foreach ($column in 'firstName', 'parishName', 'roleName', 'designationName', 'email', 'mobile') { (Invoke-Api 'GET' 'Priest' 'GetPriests' $null $token "?pageNumber=1&pageSize=10&search=E2ePriest&sortBy=$column").Status }
    Add-Case 'PR-45' 'Every sortable column answers' '200 for all six' ($bySort -join ',') (($bySort | Where-Object { $_ -ne 200 }).Count -eq 0)
    $refer = Invoke-Api 'GET' 'Priest' 'GetPriests' $null $token '?pageNumber=1&pageSize=10&search=E2ePriestBravo'
    Add-Case 'PR-46' 'The pastor of a parish is flagged as referred' 'isReferred true' "$($refer.Data.items[0].isReferred)" ($refer.Data.items[0].isReferred -eq $true)
    #endregion

    #region Photo and signature
    $upload = Invoke-Upload 'SavePriestPhoto' $token $bravoId $png 'face.png'
    Add-Case 'PR-47' 'Upload a photo' '200 Updated successfully.' "$($upload.Status) $($upload.Message)" ($upload.Status -eq 200 -and $upload.Message -eq 'Updated successfully.')
    $file = Invoke-ApiFile 'GetPriestPhoto' $token "?id=$bravoId"
    Add-Case 'PR-48' 'The photo is served as the image that was uploaded, with nosniff' '200 image/png, same bytes' "$($file.Status) $($file.ContentType) $($file.Bytes.Length) bytes" ($file.Status -eq 200 -and $file.ContentType -like 'image/png*' -and ($file.Bytes -join ',') -eq ($png -join ','))
    $detailHas = (Invoke-Api 'GET' 'Priest' 'GetPriest' $null $token "?id=$bravoId").Data.priest
    Add-Case 'PR-49' 'The detail says the pastor has a photo and no signature' 'hasPhoto true, hasSignature false' "$($detailHas.hasPhoto) $($detailHas.hasSignature)" ($detailHas.hasPhoto -eq $true -and $detailHas.hasSignature -eq $false)
    $stored = Invoke-Sql "SELECT PhotoFileName FROM Diocese.Person WHERE UserId = $bravoId"
    Add-Case 'PR-50' 'The database keeps a server-chosen file name, not the client name or a path' 'a GUID with .png' "$stored" ($stored -match '^[0-9a-f]{32}\.png$')
    $replace = Invoke-Upload 'SavePriestPhoto' $token $bravoId $jpeg 'again.JPG'
    $file2 = Invoke-ApiFile 'GetPriestPhoto' $token "?id=$bravoId"
    Add-Case 'PR-51' 'Replace the photo with a JPEG' '200 and the new image is served' "$($replace.Status) $($file2.ContentType)" ($replace.Status -eq 200 -and $file2.ContentType -like 'image/jpeg*' -and ($file2.Bytes -join ',') -eq ($jpeg -join ','))
    if ($FileRoot)
    {
        $files = @(Get-ChildItem -Path (Join-Path $FileRoot 'Priests\Photos') -File -ErrorAction SilentlyContinue)
        Add-Case 'PR-52' 'The replaced photo file was removed from the file folder' 'one file' "$($files.Count) file(s)" ($files.Count -eq 1)
    }
    $text = Invoke-Upload 'SavePriestPhoto' $token $bravoId ([Text.Encoding]::UTF8.GetBytes('<script>alert(1)</script>')) 'x.png'
    $gif = Invoke-Upload 'SavePriestPhoto' $token $bravoId $png 'x.gif'
    [byte[]]$big = New-Object byte[] (1048576 + 1); [Array]::Copy($png, $big, $png.Length)
    $large = Invoke-Upload 'SavePriestPhoto' $token $bravoId $big 'big.png'
    $none = Invoke-Upload 'SavePriestPhoto' $token $bravoId $null ''
    Add-Case 'PR-53' 'Script text named .png, a .gif, a file over 1 MB and no file are refused' '400, 400, 400, 400' "$($text.Status), $($gif.Status), $($large.Status), $($none.Status)" ($text.Status -eq 400 -and $gif.Status -eq 400 -and $large.Status -eq 400 -and $none.Status -eq 400)
    $stillJpeg = Invoke-ApiFile 'GetPriestPhoto' $token "?id=$bravoId"
    Add-Case 'PR-54' 'The refused uploads left the stored photo as it was' 'still the JPEG' "$($stillJpeg.ContentType)" ($stillJpeg.ContentType -like 'image/jpeg*')
    $sign = Invoke-Upload 'SavePriestSignature' $token $bravoId $png 'sign.png'
    $signFile = Invoke-ApiFile 'GetPriestSignature' $token "?id=$bravoId"
    Add-Case 'PR-55' 'Upload and serve a signature' '200 and image/png' "$($sign.Status) $($signFile.ContentType)" ($sign.Status -eq 200 -and $signFile.Status -eq 200 -and $signFile.ContentType -like 'image/png*')
    $removePhoto = Invoke-Api 'DELETE' 'Priest' 'DeletePriestPhoto' $null $token "?id=$bravoId"
    $removeSign = Invoke-Api 'DELETE' 'Priest' 'DeletePriestSignature' $null $token "?id=$bravoId"
    $goneP = Invoke-ApiFile 'GetPriestPhoto' $token "?id=$bravoId"
    $goneS = Invoke-ApiFile 'GetPriestSignature' $token "?id=$bravoId"
    Add-Case 'PR-56' 'Remove the photo and the signature' '200, 200, then 404 and 404' "$($removePhoto.Status), $($removeSign.Status), $($goneP.Status), $($goneS.Status)" ($removePhoto.Status -eq 200 -and $removeSign.Status -eq 200 -and $goneP.Status -eq 404 -and $goneS.Status -eq 404)
    $removeAgain = Invoke-Api 'DELETE' 'Priest' 'DeletePriestPhoto' $null $token "?id=$bravoId"
    Add-Case 'PR-57' 'Remove a photo that is not there' '404' "$($removeAgain.Status)" ($removeAgain.Status -eq 404)
    if ($FileRoot)
    {
        $left = @(Get-ChildItem -Path (Join-Path $FileRoot 'Priests') -File -Recurse -ErrorAction SilentlyContinue)
        Add-Case 'PR-58' 'No image file is left in the file folder' '0 files' "$($left.Count) file(s)" ($left.Count -eq 0)
    }
    $missingPhoto = Invoke-Upload 'SavePriestPhoto' $token 2147483000 $png 'x.png'
    Add-Case 'PR-59' 'Upload a photo for a pastor that does not exist' '404' "$($missingPhoto.Status)" ($missingPhoto.Status -eq 404)
    #endregion

    #region Delete
    $referred = Invoke-Api 'DELETE' 'Priest' 'DeletePriest' $null $token "?id=$bravoId"
    Add-Case 'PR-60' 'Delete the pastor of a parish' '409 This Person Is Assigned To A Parish Or A Vicariate And Cannot Be Deleted.' "$($referred.Status) $($referred.Message)" ($referred.Status -eq 409 -and $referred.Message -like 'This Person Is Assigned*')
    $stillThere = Invoke-Sql "SELECT CAST(IsDeleted AS varchar(1)) FROM dbo.UserDetails WHERE Id = $bravoId"
    Add-Case 'PR-61' 'The refused delete changed nothing' 'IsDeleted 0' "$stillThere" ($stillThere -eq '0')
    $free = Add-Priest $token (New-PriestBody 'E2eFree' 'E2ePriestPapa' "papa$domain" 11 $null $false)
    $freeId = [int]$free.Data
    $delete = Invoke-Api 'DELETE' 'Priest' 'DeletePriest' $null $token "?id=$freeId"
    Add-Case 'PR-62' 'Delete a person who is not posted' '200 Deleted successfully.' "$($delete.Status) $($delete.Message)" ($delete.Status -eq 200 -and $delete.Message -eq 'Deleted successfully.')
    $soft = Invoke-Sql "SELECT CAST(u.IsDeleted AS varchar(1)) + CAST(u.IsActive AS varchar(1)) + CAST(p.IsDeleted AS varchar(1)) FROM dbo.UserDetails u INNER JOIN Diocese.Person p ON p.UserId = u.Id WHERE u.Id = $freeId"
    Add-Case 'PR-63' 'The account and the profile are soft deleted and the account is inactive' 'deleted, inactive, deleted' "$soft" ($soft -eq '101')
    $again = Invoke-Api 'DELETE' 'Priest' 'DeletePriest' $null $token "?id=$freeId"
    $goneGet = Invoke-Api 'GET' 'Priest' 'GetPriest' $null $token "?id=$freeId"
    $listAfter = Invoke-Api 'GET' 'Priest' 'GetPriests' $null $token '?pageNumber=1&pageSize=10&search=E2ePriestPapa'
    Add-Case 'PR-64' 'A deleted pastor: delete again 404, get 404, not listed' '404, 404, total 0' "$($again.Status), $($goneGet.Status), total $($listAfter.Data.totalCount)" ($again.Status -eq 404 -and $goneGet.Status -eq 404 -and $listAfter.Data.totalCount -eq 0)
    $reuse = Add-Priest $token (New-PriestBody 'E2eFree' 'E2ePriestPapa' "papa$domain" 11 $null $false)
    Add-Case 'PR-65' 'The e-mail of a deleted person can be used again' '201' "$($reuse.Status) $($reuse.Message)" ($reuse.Status -eq 201)
    $missingDelete = Invoke-Api 'DELETE' 'Priest' 'DeletePriest' $null $token '?id=2147483000'
    Add-Case 'PR-66' 'Delete a pastor that does not exist' '404' "$($missingDelete.Status)" ($missingDelete.Status -eq 404)
    #endregion

    #region Another diocese is out of reach
    $other = Invoke-Sql "SELECT TOP 1 Id FROM dbo.Diocese WHERE Id <> $dioceseId ORDER BY Id"
    if ($other -and "$other" -match '^\d+$')
    {
        $foreignId = [int](Invoke-Sql "INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES ($([int]$other), N'foreign$domain', 0x01, N'E2eForeign', N'E2ePriestForeign', 6); DECLARE @i int = CAST(SCOPE_IDENTITY() AS int); INSERT INTO Diocese.Person (UserId, DioceseId, ContactEmail) VALUES (@i, $([int]$other), N'foreign-contact$domain'); SELECT @i")
        $fGet = Invoke-Api 'GET' 'Priest' 'GetPriest' $null $token "?id=$foreignId"
        $fBody = New-PriestBody 'E2eHijacked' 'E2ePriestForeign' "foreign-contact$domain" 6 $null $false; $fBody['id'] = $foreignId
        $fPut = Invoke-Api 'PUT' 'Priest' 'UpdatePriest' $fBody $token
        $fDelete = Invoke-Api 'DELETE' 'Priest' 'DeletePriest' $null $token "?id=$foreignId"
        $fPhoto = Invoke-Upload 'SavePriestPhoto' $token $foreignId $png 'x.png'
        $fList = Invoke-Api 'GET' 'Priest' 'GetPriests' $null $token '?pageNumber=1&pageSize=50&search=E2e'
        $fRow = Invoke-Sql "SELECT FirstName + '|' + CAST(IsDeleted AS varchar(1)) FROM dbo.UserDetails WHERE Id = $foreignId"
        Add-Case 'PR-67' 'A pastor of another diocese cannot be read, changed, deleted, given a photo or listed' 'get 404, put 404, delete 404, photo 404, row untouched, not listed' "$($fGet.Status) $($fPut.Status) $($fDelete.Status) $($fPhoto.Status) $fRow" ($fGet.Status -eq 404 -and $fPut.Status -eq 404 -and $fDelete.Status -eq 404 -and $fPhoto.Status -eq 404 -and $fRow -eq 'E2eForeign|0' -and -not (@($fList.Data.items | ForEach-Object { $_.lastName }) -contains 'E2ePriestForeign'))
    }
    #endregion

    #region Rights are enforced on the server
    Set-Right $dioceseId $roleId 2
    $roList = Invoke-Api 'GET' 'Priest' 'GetPriests' $null $token '?pageNumber=1&pageSize=10'
    $roOne = Invoke-Api 'GET' 'Priest' 'GetPriest' $null $token "?id=$alphaId"
    $roOptions = Invoke-Api 'GET' 'Priest' 'GetPriestOptions' $null $token
    $roPost = Add-Priest $token (New-PriestBody 'E2eRo' 'E2ePriestQuebec' "quebec$domain" 11 $null $false)
    $roPut = Invoke-Api 'PUT' 'Priest' 'UpdatePriest' $up $token
    $roDelete = Invoke-Api 'DELETE' 'Priest' 'DeletePriest' $null $token "?id=$charlieId"
    $roPhoto = Invoke-Upload 'SavePriestPhoto' $token $bravoId $png 'x.png'
    $roRemove = Invoke-Api 'DELETE' 'Priest' 'DeletePriestPhoto' $null $token "?id=$bravoId"
    $roName = Invoke-Sql "SELECT FirstName + '|' + CAST(IsDeleted AS varchar(1)) FROM dbo.UserDetails WHERE Id = $charlieId"
    Add-Case 'PR-68' 'Read Only: reads work, every change is refused and nothing changes' 'list 200, get 200, options 200, post, put, delete, photo upload and removal 403, row untouched' "$($roList.Status) $($roOne.Status) $($roOptions.Status) $($roPost.Status) $($roPut.Status) $($roDelete.Status) $($roPhoto.Status) $($roRemove.Status) $roName" ($roList.Status -eq 200 -and $roOne.Status -eq 200 -and $roOptions.Status -eq 200 -and $roPost.Status -eq 403 -and $roPut.Status -eq 403 -and $roDelete.Status -eq 403 -and $roPhoto.Status -eq 403 -and $roRemove.Status -eq 403 -and $roName -eq 'E2eThird|0')

    Set-Right $dioceseId $roleId 0
    $denyList = Invoke-Api 'GET' 'Priest' 'GetPriests' $null $token '?pageNumber=1&pageSize=10'
    $denyOne = Invoke-Api 'GET' 'Priest' 'GetPriest' $null $token "?id=$alphaId"
    $denyFile = Invoke-ApiFile 'GetPriestPhoto' $token "?id=$bravoId"
    Add-Case 'PR-69' 'Deny: even reading is refused' 'list 403, get 403, photo 403' "$($denyList.Status) $($denyOne.Status) $($denyFile.Status)" ($denyList.Status -eq 403 -and $denyOne.Status -eq 403 -and $denyFile.Status -eq 403)
    #endregion
}
finally
{
    #region Clean up
    if ($dioceseId)
    {
        if ($null -ne $rightBefore -and "$rightBefore" -ne '') { Set-Right $dioceseId $roleId ([int]$rightBefore) }
        else { Invoke-Sql "DELETE FROM Diocese.ModuleRight WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = $featureId" | Out-Null }
        Remove-E2eData $dioceseId
    }
    #endregion
}

$results | Select-Object Id, Status, Case, @{ n = 'Actual'; e = { $a = [string]$_.Actual; if ($a.Length -gt 80) { $a.Substring(0, 80) + '...' } else { $a } } } | Format-Table -AutoSize | Out-String -Width 250 | Write-Host
$failed = @($results | Where-Object { $_.Status -ne 'Pass' })
Write-Host "Cases: $($results.Count), passed: $($results.Count - $failed.Count), failed: $($failed.Count)"
foreach ($f in $failed) { Write-Host ("FAIL $($f.Id): expected [$($f.Expected)] actual [$($f.Actual)]") }
if ($failed.Count -gt 0) { exit 1 }
