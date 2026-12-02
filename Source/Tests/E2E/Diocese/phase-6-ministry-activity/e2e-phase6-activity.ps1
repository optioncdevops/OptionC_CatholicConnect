# End-to-end checks of Diocese phase 6, items 4.6 Activities, 4.7 Minutes of Meeting (with action items and attachments), 4.9 Programs and 4.10 Groups, against a running Diocese API and a
# database that scripts 001 to 093 and 1.GoLiveScript/001 were applied to. Usage (the API must be running; direct: http://localhost:5083, through the gateway: http://localhost:5080/diocese):
#   $env:E2E_ADMIN_EMAIL = 'admin@local.test'; $env:E2E_ADMIN_PASSWORD = '<the password of the diocese administrator>'
#   powershell -File e2e-phase6-activity.ps1 [-BaseUrl http://localhost:5083] [-SqlServer .\SQLEXPRESS] [-Database optionccom_parish_local] [-UseUserSecrets]
# The database is reached with Windows authentication (-E) unless -UseUserSecrets is given, which reads ConnectionStrings:ConnString from the user-secrets of the Diocese API project (the shared
# development server). No password is written to a file or printed. Everything the script makes (bodies, programs, activities, meetings, accounts) has an e-mail ending @e2e-act.local or a
# name or title starting E2E and is removed in the finally block; the access rights of the administrator's role are restored. The API must run with its own scratch ApplicationFilePath:Doc_BasePath.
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
$domain = '@e2e-act.local'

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

function Invoke-Upload([string]$controller, [string]$token, [int]$meetingId, [byte[]]$bytes, [string]$fileName)
{
    $boundary = [guid]::NewGuid().ToString('N')
    $stream = New-Object System.IO.MemoryStream
    $encoding = [Text.Encoding]::UTF8
    $head = "--$boundary`r`nContent-Disposition: form-data; name=`"meetingId`"`r`n`r`n$meetingId`r`n"
    $stream.Write($encoding.GetBytes($head), 0, $encoding.GetByteCount($head))
    if ($null -ne $bytes)
    {
        $part = "--$boundary`r`nContent-Disposition: form-data; name=`"file`"; filename=`"$fileName`"`r`nContent-Type: application/octet-stream`r`n`r`n"
        $stream.Write($encoding.GetBytes($part), 0, $encoding.GetByteCount($part))
        $stream.Write($bytes, 0, $bytes.Length)
        $stream.Write($encoding.GetBytes("`r`n"), 0, 2)
    }
    $tail = "--$boundary--`r`n"
    $stream.Write($encoding.GetBytes($tail), 0, $encoding.GetByteCount($tail))
    try
    {
        $response = Invoke-WebRequest -Uri "$BaseUrl/api/v1/$controller/SaveMeetingAttachment" -Method POST -Headers @{ Authorization = "Bearer $token" } -ContentType "multipart/form-data; boundary=$boundary" -Body $stream.ToArray() -UseBasicParsing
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

function Invoke-Download([string]$controller, [string]$token, [int]$meetingId, [int]$attachmentId)
{
    try
    {
        $response = Invoke-WebRequest -Uri "$BaseUrl/api/v1/$controller/GetMeetingAttachment?meetingId=$meetingId&attachmentId=$attachmentId" -Method GET -Headers @{ Authorization = "Bearer $token" } -UseBasicParsing
        $buffer = New-Object System.IO.MemoryStream; $response.RawContentStream.CopyTo($buffer)
        return [pscustomobject]@{ Status = [int]$response.StatusCode; Bytes = $buffer.ToArray(); Type = $response.Headers['Content-Type'] }
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        return [pscustomobject]@{ Status = [int]$failure.StatusCode; Bytes = @(); Type = '' }
    }
}

function Set-Right([int]$dioceseId, [int]$role, [int]$feature, [int]$value)
{
    Invoke-Sql "IF EXISTS (SELECT 1 FROM Diocese.ModuleRight WHERE DioceseId = $dioceseId AND RoleId = $role AND FeatureId = $feature) UPDATE Diocese.ModuleRight SET AccessRight = $value WHERE DioceseId = $dioceseId AND RoleId = $role AND FeatureId = $feature ELSE INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight) VALUES ($dioceseId, $role, $feature, $value)" | Out-Null
}

function New-Member([int]$user, [int]$role) { return @{ userId = $user; managementRoleId = $role; dateFrom = '2005-01-01'; status = 1 } }

function New-Activity([string]$title, [string]$start, $organizers, [int]$owner = 0)
{
    $body = @{ title = $title; startsAt = $start; status = 1; objective = 'Objective'; sponsoredBy = 'Sponsor'; participantsMen = 3; participantsWomen = 4; participantsChildren = 5; expenses = 1234.56; resultsAchieved = 'Results'; organizerIds = @($organizers) }
    if ($owner -gt 0) { $body['ownerId'] = $owner }
    return $body
}

function New-Meeting([string]$name, $items = $null, [int]$owner = 0, [string]$start = '2024-06-01T10:00:00', [string]$end = '2024-06-01T12:00:00')
{
    $body = @{ name = $name; venue = 'Hall'; attendees = 12; startsAt = $start; endsAt = $end; agenda = 'Agenda'; proceedings = 'Proceedings'; remarks = 'Remarks' }
    if ($null -ne $items) { $body['actionItems'] = @($items) }
    if ($owner -gt 0) { $body['ownerId'] = $owner }
    return $body
}

function New-Item([string]$text, [int]$person, [string]$deadline = '2024-07-01') { return @{ item = $text; responsibleUserId = $person; deadline = $deadline } }

function Remove-E2eData
{
    Invoke-Sql @"
DELETE FROM Diocese.MeetingAttachment WHERE MeetingId IN (SELECT Id FROM Diocese.MinutesOfMeeting WHERE Name LIKE N'E2E%');
DELETE FROM Diocese.MeetingActionItem WHERE MeetingId IN (SELECT Id FROM Diocese.MinutesOfMeeting WHERE Name LIKE N'E2E%');
DELETE FROM Diocese.MinutesOfMeeting WHERE Name LIKE N'E2E%';
DELETE FROM Diocese.ActivityOrganizer WHERE ActivityId IN (SELECT Id FROM Diocese.Activity WHERE Title LIKE N'E2E%');
DELETE FROM Diocese.Activity WHERE Title LIKE N'E2E%';
DELETE FROM Diocese.Program WHERE Name LIKE N'E2E%';
DELETE FROM Diocese.MinistryMember WHERE MinistryId IN (SELECT Id FROM Diocese.Ministry WHERE Name LIKE N'E2E%');
DELETE FROM Diocese.Ministry WHERE Name LIKE N'E2E%';
DELETE FROM Diocese.Staff WHERE UserId IN (SELECT Id FROM dbo.UserDetails WHERE Email LIKE N'%$domain');
DELETE FROM dbo.UserRole WHERE UserId IN (SELECT Id FROM dbo.UserDetails WHERE Email LIKE N'%$domain');
DELETE FROM dbo.UserDetails WHERE Email LIKE N'%$domain';
"@ | Out-Null
}

# Ministry kinds: the controller of the body, the controllers of its activities and minutes, the feature that guards all three.
$kinds = @(
    @{ Code = 'CN'; Body = 'Council'; Save = 'SaveCouncil'; Delete = 'DeleteCouncil'; Get = 'GetCouncil'; Activity = 'CouncilActivity'; Meeting = 'CouncilMeeting'; Label = 'Council'; Feature = 19; Kind = 2 },
    @{ Code = 'CM'; Body = 'Commission'; Save = 'SaveCommission'; Delete = 'DeleteCommission'; Get = 'GetCommission'; Activity = 'CommissionActivity'; Meeting = 'CommissionMeeting'; Label = 'Commission'; Feature = 20; Kind = 3 },
    @{ Code = 'AS'; Body = 'Association'; Save = 'SaveAssociation'; Delete = 'DeleteAssociation'; Get = 'GetAssociation'; Activity = 'AssociationActivity'; Meeting = 'AssociationMeeting'; Label = 'Association'; Feature = 21; Kind = 1 },
    @{ Code = 'CY'; Body = 'Community'; Save = 'SaveCommunity'; Delete = 'DeleteCommunity'; Get = 'GetCommunity'; Activity = 'CommunityActivity'; Meeting = 'CommunityMeeting'; Label = 'Community'; Feature = 22; Kind = 4 }
)
$features = @(19, 20, 21, 22, 39, 41)
$pdf = [Text.Encoding]::ASCII.GetBytes("%PDF-1.4`n1 0 obj<<>>endobj`ntrailer<<>>`n%%EOF`n")
#endregion

$token = $null; $dioceseId = $null; $roleId = $null; $rightsBefore = @{}
try
{
    #region Sign in, remember the rights, make the fictional people
    $signIn = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $email; password = $password } $null
    Add-Case 'AC-1' 'Sign in as the diocese administrator' '200 with a token' "$($signIn.Status)" ($signIn.Status -eq 200 -and $signIn.Data.token)
    $token = $signIn.Data.token
    if (-not $token) { throw 'Cannot continue without a token.' }
    $adminId = [int](Invoke-Sql "SELECT Id FROM dbo.UserDetails WHERE Email = N'$email'")
    $dioceseId = [int](Invoke-Sql "SELECT DioceseId FROM dbo.UserDetails WHERE Id = $adminId")
    $roleId = [int]$signIn.Data.roles[0].roleId
    foreach ($f in $features) { $rightsBefore[$f] = (Invoke-Sql "SELECT AccessRight FROM Diocese.ModuleRight WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = $f") }
    Remove-E2eData
    foreach ($f in $features) { Set-Right $dioceseId $roleId $f 1 }
    $pastorId = [int](Invoke-Sql "INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess) VALUES ($dioceseId, N'pastor$domain', 0x01, N'E2ePastor', N'Actone', 6, 1); SELECT SCOPE_IDENTITY()")
    $staffId = [int](Invoke-Sql "INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess) VALUES ($dioceseId, N'staff$domain', 0x01, N'E2eStaffer', N'Acttwo', 7, 1); SELECT SCOPE_IDENTITY()")
    Invoke-Sql "INSERT INTO Diocese.Staff (UserId, DioceseId, Code) VALUES ($staffId, $dioceseId, N'E2EA1')" | Out-Null
    $outsiderId = [int](Invoke-Sql "INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess) VALUES ($dioceseId, N'outsider$domain', 0x01, N'E2ePastor', N'Actoutsider', 6, 1); SELECT SCOPE_IDENTITY()")
    $otherDiocese = Invoke-Sql "SELECT TOP 1 Id FROM dbo.Diocese WHERE Id <> $dioceseId ORDER BY Id"
    $hasOther = ($otherDiocese -and "$otherDiocese" -match '^\d+$')
    #endregion

    #region The same battery for every ministry kind: its body, its activities, its minutes
    foreach ($k in $kinds)
    {
        $code = $k.Code; $label = $k.Label; $ac = $k.Activity; $mc = $k.Meeting
        $bodyAnswer = Invoke-Api 'POST' $k.Body $k.Save @{ name = "E2E $label Act"; establishedOn = '2000-01-01'; isActive = $true; members = @((New-Member $pastorId 1), (New-Member $staffId 8)) } $token
        $ownerId = [int]$bodyAnswer.Data
        Add-Case "$code-00" "$label body made with two members" '201 and an id' "$($bodyAnswer.Status) id $ownerId" ($bodyAnswer.Status -eq 201 -and $ownerId -gt 0)

        # ---- activities
        $anon = Invoke-Api 'GET' $ac 'GetActivities' $null $null "?ownerId=$ownerId"
        Add-Case "$code-A01" "$label activities: anonymous call is refused" '401' "$($anon.Status)" ($anon.Status -eq 401)
        $options = Invoke-Api 'GET' $ac 'GetActivityOptions' $null $token "?ownerId=$ownerId&pageSize=20"
        $optNames = @($options.Data.people | ForEach-Object { $_.name })
        Add-Case "$code-A02" "$label activity options: the owner and only the ACTIVE members as Headed By" '200; owner name, the two members; not the outsider' "$($options.Status) $($options.Data.owner.name)" ($options.Status -eq 200 -and $options.Data.owner.name -eq "E2E $label Act" -and ($optNames -contains 'E2ePastor Actone') -and ($optNames -contains 'E2eStaffer Acttwo') -and -not ($optNames -contains 'E2ePastor Actoutsider'))
        $badRows = Invoke-Api 'GET' $ac 'GetActivityOptions' $null $token "?ownerId=$ownerId&pageSize=51"
        Add-Case "$code-A03" "$label activity options: more rows than the limit" '400' "$($badRows.Status)" ($badRows.Status -eq 400)
        $add = Invoke-Api 'POST' $ac 'SaveActivity' (New-Activity 'E2E Walk' '2024-03-10T09:30:00' @($pastorId, $staffId) $ownerId) $token
        $aid = [int]$add.Data
        Add-Case "$code-A04" "$label activity add with two organizers" '201 Saved successfully. and an id' "$($add.Status) $($add.Message) id $aid" ($add.Status -eq 201 -and $add.Message -eq 'Saved successfully.' -and $aid -gt 0)
        $row = Invoke-Sql "SELECT Title + '|' + CONVERT(varchar(19), StartsAt, 126) + '|' + CAST(Expenses AS varchar(20)) + '|' + CAST(ParticipantsChildren AS varchar(5)) + '|' + CAST(CreatedBy AS varchar(12)) + '|' + CAST(MinistryId AS varchar(12)) + '|' + CAST((SELECT COUNT(*) FROM Diocese.ActivityOrganizer WHERE ActivityId = Diocese.Activity.Id) AS varchar(3)) FROM Diocese.Activity WHERE Id = $aid"
        Add-Case "$code-A05" "$label activity row: values, creator, owner, two organizers" "E2E Walk|2024-03-10T09:30:00|1234.56|5|$adminId|$ownerId|2" "$row" ($row -eq "E2E Walk|2024-03-10T09:30:00|1234.56|5|$adminId|$ownerId|2")
        $dup = Invoke-Api 'POST' $ac 'SaveActivity' (New-Activity 'E2E Walk' '2024-03-10T18:00:00' @($pastorId) $ownerId) $token
        $otherDay = Invoke-Api 'POST' $ac 'SaveActivity' (New-Activity 'E2E Walk' '2024-03-11T09:30:00' @($pastorId) $ownerId) $token
        Add-Case "$code-A06" "$label activity add: same title and day is refused, another day is allowed" '409 Activity Title Already Exists On That Day.; 201' "$($dup.Status) $($dup.Message); $($otherDay.Status)" ($dup.Status -eq 409 -and $dup.Message -eq 'Activity Title Already Exists On That Day.' -and $otherDay.Status -eq 201)
        $noTitle = Invoke-Api 'POST' $ac 'SaveActivity' (New-Activity '' '2024-03-12T09:30:00' @($pastorId) $ownerId) $token
        $noOrg = Invoke-Api 'POST' $ac 'SaveActivity' (New-Activity 'E2E No Organizer' '2024-03-12T09:30:00' @() $ownerId) $token
        $badStatus = New-Activity 'E2E Bad Status' '2024-03-12T09:30:00' @($pastorId) $ownerId; $badStatus['status'] = 9
        $badStatusAnswer = Invoke-Api 'POST' $ac 'SaveActivity' $badStatus $token
        $negative = New-Activity 'E2E Negative' '2024-03-12T09:30:00' @($pastorId) $ownerId; $negative['participantsMen'] = -1
        $negativeAnswer = Invoke-Api 'POST' $ac 'SaveActivity' $negative $token
        $money = New-Activity 'E2E Money' '2024-03-12T09:30:00' @($pastorId) $ownerId; $money['expenses'] = 99999999
        $moneyAnswer = Invoke-Api 'POST' $ac 'SaveActivity' $money $token
        $twice = Invoke-Api 'POST' $ac 'SaveActivity' (New-Activity 'E2E Twice' '2024-03-12T09:30:00' @($pastorId, $pastorId) $ownerId) $token
        Add-Case "$code-A07" "$label activity validation: empty title, no organizer, status 9, negative participants, huge expenses, organizer twice" '400 each' "$($noTitle.Status) $($noOrg.Status) $($badStatusAnswer.Status) $($negativeAnswer.Status) $($moneyAnswer.Status) $($twice.Status)" ($noTitle.Status -eq 400 -and $noOrg.Status -eq 400 -and $badStatusAnswer.Status -eq 400 -and $negativeAnswer.Status -eq 400 -and $moneyAnswer.Status -eq 400 -and $twice.Status -eq 400)
        $stranger = Invoke-Api 'POST' $ac 'SaveActivity' (New-Activity 'E2E Stranger' '2024-03-12T09:30:00' @($outsiderId) $ownerId) $token
        $early = Invoke-Api 'POST' $ac 'SaveActivity' (New-Activity 'E2E Early' '1999-01-01T09:30:00' @($pastorId) $ownerId) $token
        $noOwner = Invoke-Api 'POST' $ac 'SaveActivity' (New-Activity 'E2E No Owner' '2024-03-12T09:30:00' @($pastorId) 999999999) $token
        Add-Case "$code-A08" "$label activity add: a non-member organizer, before the establishment date, an unknown owner" '422; 422; 404' "$($stranger.Status); $($early.Status); $($noOwner.Status)" ($stranger.Status -eq 422 -and $early.Status -eq 422 -and $noOwner.Status -eq 404)
        $get = Invoke-Api 'GET' $ac 'GetActivity' $null $token "?id=$aid"
        $otherKind = $kinds | Where-Object { $_.Code -ne $code } | Select-Object -First 1
        $crossGet = Invoke-Api 'GET' $otherKind.Activity 'GetActivity' $null $token "?id=$aid"
        Add-Case "$code-A09" "$label activity get: values with both organizers and the owner; through another kind's controller" '200 with 2 organizers; 404' "$($get.Status) $(@($get.Data.organizers).Count) '$($get.Data.ownerName)'; $($crossGet.Status)" ($get.Status -eq 200 -and @($get.Data.organizers).Count -eq 2 -and $get.Data.ownerName -eq "E2E $label Act" -and [decimal]$get.Data.expenses -eq 1234.56 -and $crossGet.Status -eq 404)
        $listAll = Invoke-Api 'GET' $ac 'GetActivities' $null $token "?ownerId=$ownerId&pageNumber=1&pageSize=1"
        $listSearch = Invoke-Api 'GET' $ac 'GetActivities' $null $token "?ownerId=$ownerId&search=E2E%20Walk&sortBy=title&sortDescending=true"
        $listBadSort = Invoke-Api 'GET' $ac 'GetActivities' $null $token "?ownerId=$ownerId&sortBy=password"
        Add-Case "$code-A10" "$label activity list: paging with the total, search and sort, an unknown sort column is ignored (the SQL whitelists the columns)" '200 total 2 with 1 row; 200 2 rows; 200' "$($listAll.Status) total $($listAll.Data.totalCount) rows $(@($listAll.Data.items).Count); $($listSearch.Status) $(@($listSearch.Data.items).Count); $($listBadSort.Status)" ($listAll.Status -eq 200 -and $listAll.Data.totalCount -eq 2 -and @($listAll.Data.items).Count -eq 1 -and $listSearch.Status -eq 200 -and @($listSearch.Data.items).Count -eq 2 -and $listBadSort.Status -eq 200)
        $upd = New-Activity 'E2E Walk Renamed' '2024-03-12T10:00:00' @($staffId); $upd['id'] = $aid; $upd['status'] = 4; $upd['expenses'] = 0.5
        $updAnswer = Invoke-Api 'PUT' $ac 'UpdateActivity' $upd $token
        $after = Invoke-Sql "SELECT Title + '|' + CAST(Status AS varchar(2)) + '|' + CAST(Expenses AS varchar(20)) + '|' + CAST(UpdatedBy AS varchar(12)) + '|' + (SELECT STRING_AGG(CAST(UserId AS varchar(12)), ',') FROM Diocese.ActivityOrganizer WHERE ActivityId = Diocese.Activity.Id) FROM Diocese.Activity WHERE Id = $aid"
        Add-Case "$code-A11" "$label activity update: values, status, the organizers replaced, UpdatedBy" "200 Updated successfully.; E2E Walk Renamed|4|0.50|$adminId|$staffId" "$($updAnswer.Status) $($updAnswer.Message); $after" ($updAnswer.Status -eq 200 -and $updAnswer.Message -eq 'Updated successfully.' -and $after -eq "E2E Walk Renamed|4|0.50|$adminId|$staffId")
        $updMissing = New-Activity 'E2E Missing' '2024-03-12T10:00:00' @($staffId); $updMissing['id'] = 999999999
        $updMissingAnswer = Invoke-Api 'PUT' $ac 'UpdateActivity' $updMissing $token
        $updCross = New-Activity 'E2E Hijack' '2024-03-12T10:00:00' @($staffId); $updCross['id'] = $aid
        $updCrossAnswer = Invoke-Api 'PUT' $otherKind.Activity 'UpdateActivity' $updCross $token
        Add-Case "$code-A12" "$label activity update: unknown id; through another kind's controller" '404; 404' "$($updMissingAnswer.Status); $($updCrossAnswer.Status)" ($updMissingAnswer.Status -eq 404 -and $updCrossAnswer.Status -eq 404)
        $delCross = Invoke-Api 'DELETE' $otherKind.Activity 'DeleteActivity' $null $token "?id=$aid"
        $del = Invoke-Api 'DELETE' $ac 'DeleteActivity' $null $token "?id=$aid"
        $delAgain = Invoke-Api 'DELETE' $ac 'DeleteActivity' $null $token "?id=$aid"
        Add-Case "$code-A13" "$label activity delete: through another kind's controller; delete; delete again" '404; 200 Deleted successfully.; 404' "$($delCross.Status); $($del.Status) $($del.Message); $($delAgain.Status)" ($delCross.Status -eq 404 -and $del.Status -eq 200 -and $del.Message -eq 'Deleted successfully.' -and $delAgain.Status -eq 404)

        # ---- minutes of meeting
        $mAnon = Invoke-Api 'GET' $mc 'GetMeetings' $null $null "?ownerId=$ownerId"
        Add-Case "$code-M01" "$label minutes: anonymous call is refused" '401' "$($mAnon.Status)" ($mAnon.Status -eq 401)
        $mOptions = Invoke-Api 'GET' $mc 'GetMeetingOptions' $null $token "?ownerId=$ownerId&pageSize=20"
        $mNames = @($mOptions.Data.people | ForEach-Object { $_.name })
        Add-Case "$code-M02" "$label meeting options: the body and its active members as Responsible Person" '200; the two members; not the outsider' "$($mOptions.Status) $($mOptions.Data.ministry.name)" ($mOptions.Status -eq 200 -and ($mNames -contains 'E2ePastor Actone') -and ($mNames -contains 'E2eStaffer Acttwo') -and -not ($mNames -contains 'E2ePastor Actoutsider'))
        $items = @((New-Item 'Buy chairs. Quickly | now' $pastorId), (New-Item 'Book the hall' $staffId '2024-07-02'))
        $mAdd = Invoke-Api 'POST' $mc 'SaveMeeting' (New-Meeting 'E2E Board' $items $ownerId) $token
        $mid = [int]$mAdd.Data
        Add-Case "$code-M03" "$label meeting add with two action items" '201 Saved successfully. and an id' "$($mAdd.Status) $($mAdd.Message) id $mid" ($mAdd.Status -eq 201 -and $mAdd.Message -eq 'Saved successfully.' -and $mid -gt 0)
        $mRow = Invoke-Sql "SELECT Name + '|' + CAST(Attendees AS varchar(5)) + '|' + CAST(CreatedBy AS varchar(12)) + '|' + (SELECT STRING_AGG(Item, '#') WITHIN GROUP (ORDER BY RowNo) FROM Diocese.MeetingActionItem WHERE MeetingId = Diocese.MinutesOfMeeting.Id) FROM Diocese.MinutesOfMeeting WHERE Id = $mid"
        Add-Case "$code-M04" "$label meeting row: values, creator, the action items in order (a dot and a bar in the text kept)" "E2E Board|12|$adminId|Buy chairs. Quickly | now#Book the hall" "$mRow" ($mRow -eq "E2E Board|12|$adminId|Buy chairs. Quickly | now#Book the hall")
        $mDup = Invoke-Api 'POST' $mc 'SaveMeeting' (New-Meeting 'E2E Board' $null $ownerId '2024-06-02T10:00:00' '2024-06-02T11:00:00') $token
        Add-Case "$code-M05" "$label meeting add: the same name in the body" '409 Meeting Name Already Exists In This Body.' "$($mDup.Status) $($mDup.Message)" ($mDup.Status -eq 409 -and $mDup.Message -eq 'Meeting Name Already Exists In This Body.')
        $future = New-Meeting 'E2E Future' $null $ownerId (Get-Date).AddDays(5).ToString('yyyy-MM-ddTHH:mm:ss') (Get-Date).AddDays(6).ToString('yyyy-MM-ddTHH:mm:ss')
        $futureAnswer = Invoke-Api 'POST' $mc 'SaveMeeting' $future $token
        $backwards = Invoke-Api 'POST' $mc 'SaveMeeting' (New-Meeting 'E2E Backwards' $null $ownerId '2024-06-02T10:00:00' '2024-06-02T10:00:00') $token
        $noName = Invoke-Api 'POST' $mc 'SaveMeeting' (New-Meeting '' $null $ownerId) $token
        $emptyItem = Invoke-Api 'POST' $mc 'SaveMeeting' (New-Meeting 'E2E Empty Item' @((New-Item '' $pastorId)) $ownerId) $token
        $attendees = New-Meeting 'E2E Attendees' $null $ownerId; $attendees['attendees'] = 10000
        $attendeesAnswer = Invoke-Api 'POST' $mc 'SaveMeeting' $attendees $token
        Add-Case "$code-M06" "$label meeting validation: start in the future, end not after start, empty name, empty item text, 10,000 attendees" '400 each' "$($futureAnswer.Status) $($backwards.Status) $($noName.Status) $($emptyItem.Status) $($attendeesAnswer.Status)" ($futureAnswer.Status -eq 400 -and $backwards.Status -eq 400 -and $noName.Status -eq 400 -and $emptyItem.Status -eq 400 -and $attendeesAnswer.Status -eq 400)
        $strangerItem = Invoke-Api 'POST' $mc 'SaveMeeting' (New-Meeting 'E2E Stranger' @((New-Item 'x' $outsiderId)) $ownerId '2024-06-03T10:00:00' '2024-06-03T11:00:00') $token
        $lateItem = Invoke-Api 'POST' $mc 'SaveMeeting' (New-Meeting 'E2E Late Deadline' @((New-Item 'x' $pastorId '2024-05-31')) $ownerId '2024-06-03T10:00:00' '2024-06-03T11:00:00') $token
        $earlyMeeting = Invoke-Api 'POST' $mc 'SaveMeeting' (New-Meeting 'E2E Early' $null $ownerId '1999-06-03T10:00:00' '1999-06-03T11:00:00') $token
        Add-Case "$code-M07" "$label meeting add: a non-member responsible, a deadline before the meeting day, before the establishment date" '422; 422; 422' "$($strangerItem.Status); $($lateItem.Status); $($earlyMeeting.Status)" ($strangerItem.Status -eq 422 -and $lateItem.Status -eq 422 -and $earlyMeeting.Status -eq 422)
        $mGet = Invoke-Api 'GET' $mc 'GetMeeting' $null $token "?id=$mid"
        $mCross = Invoke-Api 'GET' $otherKind.Meeting 'GetMeeting' $null $token "?id=$mid"
        Add-Case "$code-M08" "$label meeting get: the items with names, the body; through another kind's controller" '200 with 2 items; 404' "$($mGet.Status) $(@($mGet.Data.actionItems).Count); $($mCross.Status)" ($mGet.Status -eq 200 -and @($mGet.Data.actionItems).Count -eq 2 -and $mGet.Data.actionItems[0].responsibleName -eq 'E2ePastor Actone' -and $mGet.Data.ministryName -eq "E2E $label Act" -and $mCross.Status -eq 404)
        $mUpd = New-Meeting 'E2E Board Two' $null; $mUpd['id'] = $mid; $mUpd['attendees'] = 20
        $mUpdAnswer = Invoke-Api 'PUT' $mc 'UpdateMeeting' $mUpd $token
        $kept = [int](Invoke-Sql "SELECT COUNT(*) FROM Diocese.MeetingActionItem WHERE MeetingId = $mid")
        $mUpd['actionItems'] = @()
        $mClear = Invoke-Api 'PUT' $mc 'UpdateMeeting' $mUpd $token
        $cleared = [int](Invoke-Sql "SELECT COUNT(*) FROM Diocese.MeetingActionItem WHERE MeetingId = $mid")
        Add-Case "$code-M09" "$label meeting update: items left out are kept, an empty list clears them" '200; 2 kept; 200; 0 left' "$($mUpdAnswer.Status); $kept kept; $($mClear.Status); $cleared left" ($mUpdAnswer.Status -eq 200 -and $kept -eq 2 -and $mClear.Status -eq 200 -and $cleared -eq 0)
        $mMissing = New-Meeting 'E2E Missing'; $mMissing['id'] = 999999999
        $mCrossUpd = New-Meeting 'E2E Hijack'; $mCrossUpd['id'] = $mid
        Add-Case "$code-M10" "$label meeting update: unknown id; through another kind's controller" '404; 404' "$((Invoke-Api 'PUT' $mc 'UpdateMeeting' $mMissing $token).Status); $((Invoke-Api 'PUT' $otherKind.Meeting 'UpdateMeeting' $mCrossUpd $token).Status)" ((Invoke-Api 'PUT' $mc 'UpdateMeeting' $mMissing $token).Status -eq 404 -and (Invoke-Api 'PUT' $otherKind.Meeting 'UpdateMeeting' $mCrossUpd $token).Status -eq 404)

        # ---- attachments
        $up = Invoke-Upload $mc $token $mid $pdf 'minutes one.pdf'
        $att1 = [int]$up.Data.id
        Add-Case "$code-M11" "$label attachment upload: a PDF" '201 with the client name and the size' "$($up.Status) id $att1 '$($up.Data.originalFileName)' $($up.Data.sizeBytes)" ($up.Status -eq 201 -and $att1 -gt 0 -and $up.Data.originalFileName -eq 'minutes one.pdf' -and [int]$up.Data.sizeBytes -eq $pdf.Length)
        $stored = Invoke-Sql "SELECT StoredFileName FROM Diocese.MeetingAttachment WHERE Id = $att1"
        Add-Case "$code-M12" "$label attachment: the stored name is generated by the server (a 32-hex name with .pdf), not the client's" 'matches ^[0-9a-f]{32}\.pdf$' "$stored" ($stored -match '^[0-9a-f]{32}\.pdf$')
        $notPdf = Invoke-Upload $mc $token $mid ([Text.Encoding]::ASCII.GetBytes('this is not a pdf')) 'fake.pdf'
        $txt = Invoke-Upload $mc $token $mid $pdf 'notes.txt'
        $big = New-Object byte[] 3100000; [Array]::Copy($pdf, $big, $pdf.Length)
        $bigAnswer = Invoke-Upload $mc $token $mid $big 'big.pdf'
        $noFile = Invoke-Upload $mc $token $mid $null ''
        $traversal = Invoke-Upload $mc $token $mid $pdf '..\..\evil.pdf'
        $traversalName = if ($traversal.Status -eq 201) { Invoke-Sql "SELECT OriginalFileName + '|' + StoredFileName FROM Diocese.MeetingAttachment WHERE Id = $([int]$traversal.Data.id)" } else { '' }
        Add-Case "$code-M13" "$label attachment upload: text named .pdf, a .txt, over 3 MB, no file; a path in the name is cut to the file name" '400; 400; 400; 400; 201 stored as evil.pdf with a generated name' "$($notPdf.Status); $($txt.Status); $($bigAnswer.Status); $($noFile.Status); $($traversal.Status) $traversalName" ($notPdf.Status -eq 400 -and $txt.Status -eq 400 -and $bigAnswer.Status -eq 400 -and $noFile.Status -eq 400 -and $traversal.Status -eq 201 -and $traversalName -match '^evil\.pdf\|[0-9a-f]{32}\.pdf$')
        $down = Invoke-Download $mc $token $mid $att1
        Add-Case "$code-M14" "$label attachment download: the same bytes as application/pdf" '200; identical bytes; application/pdf' "$($down.Status); $($down.Bytes.Length) bytes; $($down.Type)" ($down.Status -eq 200 -and $down.Bytes.Length -eq $pdf.Length -and "$($down.Type)" -like 'application/pdf*' -and ([Convert]::ToBase64String($down.Bytes) -eq [Convert]::ToBase64String($pdf)))
        # the attachment of ANOTHER meeting cannot be reached or removed through this one (the legacy delete was not limited to the meeting)
        $second = Invoke-Api 'POST' $mc 'SaveMeeting' (New-Meeting 'E2E Second Meeting' $null $ownerId '2024-08-01T10:00:00' '2024-08-01T11:00:00') $token
        $mid2 = [int]$second.Data
        $up2 = Invoke-Upload $mc $token $mid2 $pdf 'second.pdf'
        $att2 = [int]$up2.Data.id
        $crossDown = Invoke-Download $mc $token $mid $att2
        $crossRemove = Invoke-Api 'DELETE' $mc 'DeleteMeetingAttachment' $null $token "?meetingId=$mid&attachmentId=$att2"
        $stillThere = [int](Invoke-Sql "SELECT COUNT(*) FROM Diocese.MeetingAttachment WHERE Id = $att2")
        $crossKindDown = Invoke-Download $otherKind.Meeting $token $mid $att1
        Add-Case "$code-M15" "$label attachment of another meeting: download and removal through this meeting; download through another kind's controller" '404; 404; the row is still there; 404' "$($crossDown.Status); $($crossRemove.Status); rows $stillThere; $($crossKindDown.Status)" ($crossDown.Status -eq 404 -and $crossRemove.Status -eq 404 -and $stillThere -eq 1 -and $crossKindDown.Status -eq 404)
        $filled = 2; $sixth = $null
        for ($n = 3; $n -le 6; $n++) { $sixth = Invoke-Upload $mc $token $mid $pdf "minutes $n.pdf"; if ($sixth.Status -eq 201) { $filled++ } }
        Add-Case "$code-M16" "$label attachments: the meeting holds five, the next one is refused" '5 stored; 422 A Meeting Can Have At Most 5 Attachments.' "$filled stored; $($sixth.Status) $($sixth.Message)" ($filled -eq 5 -and $sixth.Status -eq 422 -and $sixth.Message -eq 'A Meeting Can Have At Most 5 Attachments.')
        $rem = Invoke-Api 'DELETE' $mc 'DeleteMeetingAttachment' $null $token "?meetingId=$mid&attachmentId=$att1"
        $remAgain = Invoke-Api 'DELETE' $mc 'DeleteMeetingAttachment' $null $token "?meetingId=$mid&attachmentId=$att1"
        $gone = Invoke-Download $mc $token $mid $att1
        Add-Case "$code-M17" "$label attachment removal: removed, removed again, downloaded after" '200 Deleted successfully.; 404; 404' "$($rem.Status) $($rem.Message); $($remAgain.Status); $($gone.Status)" ($rem.Status -eq 200 -and $rem.Message -eq 'Deleted successfully.' -and $remAgain.Status -eq 404 -and $gone.Status -eq 404)
        $mList = Invoke-Api 'GET' $mc 'GetMeetings' $null $token "?ownerId=$ownerId&search=E2E&sortBy=name"
        $listed = @($mList.Data.items | Where-Object { $_.name -eq 'E2E Board Two' })[0]
        Add-Case "$code-M18" "$label meeting list: search and sort, the attachment count (one of the five was removed)" '200; the board meeting with 4 attachments' "$($mList.Status) $(@($mList.Data.items).Count) rows; attachments $($listed.attachmentCount)" ($mList.Status -eq 200 -and @($mList.Data.items).Count -ge 2 -and $listed.attachmentCount -eq 4)

        # ---- the delete guard of the body, then the meeting delete, then the body delete
        $guard = Invoke-Api 'DELETE' $k.Body $k.Delete $null $token "?id=$ownerId"
        Add-Case "$code-G01" "$label body delete is refused while it has minutes" '409 This Body Has Activities Or Minutes Of Meeting And Cannot Be Deleted.' "$($guard.Status) $($guard.Message)" ($guard.Status -eq 409 -and $guard.Message -eq 'This Body Has Activities Or Minutes Of Meeting And Cannot Be Deleted.')
        $mDel = Invoke-Api 'DELETE' $mc 'DeleteMeeting' $null $token "?id=$mid"
        $mDelAgain = Invoke-Api 'DELETE' $mc 'DeleteMeeting' $null $token "?id=$mid"
        $mDelCross = Invoke-Api 'DELETE' $otherKind.Meeting 'DeleteMeeting' $null $token "?id=$mid2"
        Add-Case "$code-M19" "$label meeting delete: through another kind's controller; delete; delete again" '404; 200 Deleted successfully.; 404' "$($mDelCross.Status); $($mDel.Status) $($mDel.Message); $($mDelAgain.Status)" ($mDelCross.Status -eq 404 -and $mDel.Status -eq 200 -and $mDel.Message -eq 'Deleted successfully.' -and $mDelAgain.Status -eq 404)
        $stillGuarded = Invoke-Api 'DELETE' $k.Body $k.Delete $null $token "?id=$ownerId"
        Invoke-Api 'DELETE' $mc 'DeleteMeeting' $null $token "?id=$mid2" | Out-Null
        $leftActivity = [int](Invoke-Sql "SELECT COUNT(*) FROM Diocese.Activity WHERE MinistryId = $ownerId AND IsDeleted = 0")
        Add-Case "$code-G02" "$label body delete is still refused while an activity is live (the second walk)" '409' "$($stillGuarded.Status) (live activities $leftActivity)" ($stillGuarded.Status -eq 409 -and $leftActivity -eq 1)
        $walk = Invoke-Api 'GET' $ac 'GetActivities' $null $token "?ownerId=$ownerId"
        Invoke-Api 'DELETE' $ac 'DeleteActivity' $null $token "?id=$([int]$walk.Data.items[0].id)" | Out-Null
        $finalDelete = Invoke-Api 'DELETE' $k.Body $k.Delete $null $token "?id=$ownerId"
        Add-Case "$code-G03" "$label body delete succeeds once nothing live is under it" '200 Deleted successfully.' "$($finalDelete.Status) $($finalDelete.Message)" ($finalDelete.Status -eq 200 -and $finalDelete.Message -eq 'Deleted successfully.')
    }
    #endregion

    #region Programs and their activities
    $pAnon = Invoke-Api 'GET' 'Program' 'GetPrograms' $null $null
    Add-Case 'PR-01' 'Programs: anonymous call is refused' '401' "$($pAnon.Status)" ($pAnon.Status -eq 401)
    $pBody = @{ name = 'E2E Program One'; establishedOn = '2010-05-05'; status = 1; vision = 'V'; mission = 'M'; description = 'D' }
    $pAdd = Invoke-Api 'POST' 'Program' 'SaveProgram' $pBody $token
    $programId = [int]$pAdd.Data
    Add-Case 'PR-02' 'Program add' '201 Saved successfully. and an id' "$($pAdd.Status) $($pAdd.Message) id $programId" ($pAdd.Status -eq 201 -and $pAdd.Message -eq 'Saved successfully.' -and $programId -gt 0)
    $pDup = Invoke-Api 'POST' 'Program' 'SaveProgram' $pBody $token
    Add-Case 'PR-03' 'Program add: the same name' '409 Program Name Already Exists.' "$($pDup.Status) $($pDup.Message)" ($pDup.Status -eq 409 -and $pDup.Message -eq 'Program Name Already Exists.')
    $pBad1 = Invoke-Api 'POST' 'Program' 'SaveProgram' @{ name = ''; establishedOn = '2010-05-05'; status = 1 } $token
    $pBad2 = Invoke-Api 'POST' 'Program' 'SaveProgram' @{ name = 'E2E Future Program'; establishedOn = (Get-Date).AddDays(4).ToString('yyyy-MM-dd'); status = 1 } $token
    $pBad3 = Invoke-Api 'POST' 'Program' 'SaveProgram' @{ name = 'E2E Bad Status Program'; establishedOn = '2010-05-05'; status = 9 } $token
    $pBad4 = Invoke-Api 'POST' 'Program' 'SaveProgram' @{ name = 'E2E Long Program'; establishedOn = '2010-05-05'; status = 1; vision = ('x' * 501) } $token
    Add-Case 'PR-04' 'Program validation: empty name, future date, status 9, a 501-character vision' '400 each' "$($pBad1.Status) $($pBad2.Status) $($pBad3.Status) $($pBad4.Status)" ($pBad1.Status -eq 400 -and $pBad2.Status -eq 400 -and $pBad3.Status -eq 400 -and $pBad4.Status -eq 400)
    $pGet = Invoke-Api 'GET' 'Program' 'GetProgram' $null $token "?id=$programId"
    $pList = Invoke-Api 'GET' 'Program' 'GetPrograms' $null $token '?search=E2E&sortBy=status&sortDescending=true'
    $pListBad = Invoke-Api 'GET' 'Program' 'GetPrograms' $null $token '?sortBy=password'
    Add-Case 'PR-05' 'Program get and list (get after list in one process), search and sort, an unknown sort column is ignored' '200 with the values; 200 with the program; 200' "$($pGet.Status) '$($pGet.Data.name)' $($pGet.Data.vision); list $($pList.Status) $(@($pList.Data.items).Count); $($pListBad.Status)" ($pGet.Status -eq 200 -and $pGet.Data.name -eq 'E2E Program One' -and $pGet.Data.vision -eq 'V' -and $pList.Status -eq 200 -and @($pList.Data.items).Count -ge 1 -and $pListBad.Status -eq 200)
    $pUpd = Invoke-Api 'PUT' 'Program' 'UpdateProgram' @{ id = $programId; name = 'E2E Program Renamed'; establishedOn = '2010-06-06'; status = 3; vision = 'V2' } $token
    $pRow = Invoke-Sql "SELECT Name + '|' + CAST(Status AS varchar(2)) + '|' + CAST(UpdatedBy AS varchar(12)) FROM Diocese.Program WHERE Id = $programId"
    $pUpdMissing = Invoke-Api 'PUT' 'Program' 'UpdateProgram' @{ id = 999999999; name = 'E2E Nothing'; establishedOn = '2010-06-06'; status = 1 } $token
    Add-Case 'PR-06' 'Program update, and an unknown id' "200 Updated successfully.; E2E Program Renamed|3|$adminId; 404" "$($pUpd.Status) $($pUpd.Message); $pRow; $($pUpdMissing.Status)" ($pUpd.Status -eq 200 -and $pRow -eq "E2E Program Renamed|3|$adminId" -and $pUpdMissing.Status -eq 404)
    $pOptions = Invoke-Api 'GET' 'ProgramActivity' 'GetActivityOptions' $null $token "?ownerId=$programId&pageSize=50"
    $pNames = @($pOptions.Data.people | ForEach-Object { $_.name })
    Add-Case 'PR-07' 'Program activity options: the active people of the diocese (the non-member pastor too), not only members' '200; owner name; the three people' "$($pOptions.Status) $($pOptions.Data.owner.name)" ($pOptions.Status -eq 200 -and $pOptions.Data.owner.name -eq 'E2E Program Renamed' -and ($pNames -contains 'E2ePastor Actoutsider') -and ($pNames -contains 'E2ePastor Actone') -and ($pNames -contains 'E2eStaffer Acttwo'))
    $paAdd = Invoke-Api 'POST' 'ProgramActivity' 'SaveActivity' (New-Activity 'E2E Program Walk' '2024-04-01T09:00:00' @($outsiderId, $adminId) $programId) $token
    $paId = [int]$paAdd.Data
    $paRow = Invoke-Sql "SELECT CASE WHEN ProgramId = $programId AND MinistryId IS NULL THEN 'program' ELSE 'bad' END + '|' + CAST((SELECT COUNT(*) FROM Diocese.ActivityOrganizer WHERE ActivityId = Diocese.Activity.Id) AS varchar(3)) FROM Diocese.Activity WHERE Id = $paId"
    Add-Case 'PR-08' 'Program activity add: organizers need not be members (a pastor and the administrator)' '201; owned by the program; 2 organizers' "$($paAdd.Status) $paRow" ($paAdd.Status -eq 201 -and $paRow -eq 'program|2')
    $paEarly = Invoke-Api 'POST' 'ProgramActivity' 'SaveActivity' (New-Activity 'E2E Program Early' '2009-01-01T09:00:00' @($adminId) $programId) $token
    $paCross = Invoke-Api 'GET' 'CouncilActivity' 'GetActivity' $null $token "?id=$paId"
    $paList = Invoke-Api 'GET' 'ProgramActivity' 'GetActivities' $null $token "?ownerId=$programId"
    Add-Case 'PR-09' 'Program activity: before the program was established; read through the council activity controller; list' '422; 404; 200 with 1 row' "$($paEarly.Status); $($paCross.Status); $($paList.Status) $(@($paList.Data.items).Count)" ($paEarly.Status -eq 422 -and $paCross.Status -eq 404 -and $paList.Status -eq 200 -and @($paList.Data.items).Count -eq 1)
    $pGuard = Invoke-Api 'DELETE' 'Program' 'DeleteProgram' $null $token "?id=$programId"
    Add-Case 'PR-10' 'Program delete is refused while it has an activity' '409 This Program Has Activities And Cannot Be Deleted.' "$($pGuard.Status) $($pGuard.Message)" ($pGuard.Status -eq 409 -and $pGuard.Message -eq 'This Program Has Activities And Cannot Be Deleted.')
    Invoke-Api 'DELETE' 'ProgramActivity' 'DeleteActivity' $null $token "?id=$paId" | Out-Null
    $pDel = Invoke-Api 'DELETE' 'Program' 'DeleteProgram' $null $token "?id=$programId"
    $pDelAgain = Invoke-Api 'DELETE' 'Program' 'DeleteProgram' $null $token "?id=$programId"
    Add-Case 'PR-11' 'Program delete once its activity is gone, and again' '200 Deleted successfully.; 404' "$($pDel.Status) $($pDel.Message); $($pDelAgain.Status)" ($pDel.Status -eq 200 -and $pDel.Message -eq 'Deleted successfully.' -and $pDelAgain.Status -eq 404)
    #endregion

    #region Groups: the ministries of the signed-in user
    $g1 = Invoke-Api 'POST' 'Council' 'SaveCouncil' @{ name = 'E2E Group Council'; establishedOn = '2000-01-01'; isActive = $true; members = @((New-Member $adminId 1), (New-Member $pastorId 8)) } $token
    $g2 = Invoke-Api 'POST' 'Commission' 'SaveCommission' @{ name = 'E2E Group Commission'; establishedOn = '2000-01-01'; isActive = $true; members = @((New-Member $adminId 8)) } $token
    $g3 = Invoke-Api 'POST' 'Community' 'SaveCommunity' @{ name = 'E2E Not My Community'; establishedOn = '2000-01-01'; isActive = $true; members = @((New-Member $pastorId 1)) } $token
    $g4 = Invoke-Api 'POST' 'Association' 'SaveAssociation' @{ name = 'E2E Inactive Association'; establishedOn = '2000-01-01'; isActive = $false; members = @((New-Member $adminId 1)) } $token
    $gCouncil = [int]$g1.Data; $gCommission = [int]$g2.Data; $gCommunity = [int]$g3.Data; $gAssociation = [int]$g4.Data
    Invoke-Api 'POST' 'CouncilActivity' 'SaveActivity' (New-Activity 'E2E Group Activity' '2024-05-05T09:00:00' @($adminId) $gCouncil) $token | Out-Null
    Invoke-Api 'POST' 'CouncilMeeting' 'SaveMeeting' (New-Meeting 'E2E Group Meeting' $null $gCouncil) $token | Out-Null
    $gAnon = Invoke-Api 'GET' 'MinistryGroup' 'GetMyGroups' $null $null
    $gList = Invoke-Api 'GET' 'MinistryGroup' 'GetMyGroups' $null $token '?search=E2E'
    $gMine = @($gList.Data.items)
    $gCouncilRow = $gMine | Where-Object { $_.id -eq $gCouncil } | Select-Object -First 1
    $gCommissionRow = $gMine | Where-Object { $_.id -eq $gCommission } | Select-Object -First 1
    $gInactiveRow = $gMine | Where-Object { $_.id -eq $gAssociation } | Select-Object -First 1
    Add-Case 'GR-01' 'My groups: anonymous is refused; the three bodies the user belongs to, not the community of someone else' '401; 200; 3 bodies; the other community absent' "$($gAnon.Status); $($gList.Status) $($gMine.Count)" ($gAnon.Status -eq 401 -and $gList.Status -eq 200 -and $gMine.Count -eq 3 -and -not ($gMine | Where-Object { $_.id -eq $gCommunity }))
    Add-Case 'GR-02' 'My groups: the Director of an active body can edit; a plain Member cannot; nobody can edit an inactive body; counts' 'council edit 1 with 2 members and 1 activity; commission edit 0; inactive edit 0' "council edit $($gCouncilRow.canEdit) members $($gCouncilRow.activeMemberCount) activities $($gCouncilRow.activityCount); commission edit $($gCommissionRow.canEdit); inactive edit $($gInactiveRow.canEdit)" ($gCouncilRow.canEdit -eq $true -and $gCouncilRow.activeMemberCount -eq 2 -and $gCouncilRow.activityCount -eq 1 -and $gCommissionRow.canEdit -eq $false -and $gInactiveRow.canEdit -eq $false)
    $gHeader = Invoke-Api 'GET' 'MinistryGroup' 'GetGroup' $null $token "?id=$gCouncil"
    $gHeaderOther = Invoke-Api 'GET' 'MinistryGroup' 'GetGroup' $null $token "?id=$gCommunity"
    $gMembers = Invoke-Api 'GET' 'MinistryGroup' 'GetGroupMembers' $null $token "?ministryId=$gCouncil"
    $gActivities = Invoke-Api 'GET' 'MinistryGroup' 'GetGroupActivities' $null $token "?ministryId=$gCouncil"
    $gMeetings = Invoke-Api 'GET' 'MinistryGroup' 'GetGroupMeetings' $null $token "?ministryId=$gCouncil"
    Add-Case 'GR-03' 'Group details: header; members, activities and minutes pages' '200 Council; 200 with 2 members, 1 activity, 1 meeting' "$($gHeader.Status) kind $($gHeader.Data.kind); $(@($gMembers.Data.items).Count) members, $(@($gActivities.Data.items).Count) activities, $(@($gMeetings.Data.items).Count) meetings" ($gHeader.Status -eq 200 -and $gHeader.Data.kind -eq 2 -and $gHeader.Data.canEdit -eq $true -and @($gMembers.Data.items).Count -eq 2 -and @($gActivities.Data.items).Count -eq 1 -and @($gMeetings.Data.items).Count -eq 1)
    $gOtherMembers = Invoke-Api 'GET' 'MinistryGroup' 'GetGroupMembers' $null $token "?ministryId=$gCommunity"
    $gOtherActivities = Invoke-Api 'GET' 'MinistryGroup' 'GetGroupActivities' $null $token "?ministryId=$gCommunity"
    $gBadId = Invoke-Api 'GET' 'MinistryGroup' 'GetGroupMembers' $null $token '?ministryId=0'
    Add-Case 'GR-04' 'Group details of a body the user does not belong to: the header answers as if it did not exist, the pages are empty; a missing id' '404; empty; empty; 400' "$($gHeaderOther.Status); $(@($gOtherMembers.Data.items).Count); $(@($gOtherActivities.Data.items).Count); $($gBadId.Status)" ($gHeaderOther.Status -eq 404 -and @($gOtherMembers.Data.items).Count -eq 0 -and @($gOtherActivities.Data.items).Count -eq 0 -and $gBadId.Status -eq 400)
    #endregion

    #region Another diocese's data is out of reach
    if ($hasOther)
    {
        $od = [int]$otherDiocese
        $oUser = [int](Invoke-Sql "INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess) VALUES ($od, N'foreign$domain', 0x01, N'E2eForeign', N'Actforeign', 6, 1); SELECT SCOPE_IDENTITY()")
        $oMin = [int](Invoke-Sql "INSERT INTO Diocese.Ministry (DioceseId, Kind, Name, EstablishedOn) VALUES ($od, 2, N'E2E Foreign Council', '2000-01-01'); SELECT SCOPE_IDENTITY()")
        Invoke-Sql "INSERT INTO Diocese.MinistryMember (MinistryId, UserId, ManagementRoleId, DateFrom, Status) VALUES ($oMin, $oUser, 1, '2005-01-01', 1)" | Out-Null
        $oAct = [int](Invoke-Sql "INSERT INTO Diocese.Activity (DioceseId, MinistryId, Title, StartsAt, Status) VALUES ($od, $oMin, N'E2E Foreign Activity', '2024-01-01T09:00:00', 1); SELECT SCOPE_IDENTITY()")
        $oMeet = [int](Invoke-Sql "INSERT INTO Diocese.MinutesOfMeeting (DioceseId, MinistryId, Name, Attendees, StartsAt, EndsAt) VALUES ($od, $oMin, N'E2E Foreign Meeting', 1, '2024-01-01T09:00:00', '2024-01-01T10:00:00'); SELECT SCOPE_IDENTITY()")
        $oProg = [int](Invoke-Sql "INSERT INTO Diocese.Program (DioceseId, Name, EstablishedOn, Status) VALUES ($od, N'E2E Foreign Program', '2000-01-01', 1); SELECT SCOPE_IDENTITY()")
        $r1 = Invoke-Api 'GET' 'CouncilActivity' 'GetActivity' $null $token "?id=$oAct"
        $r2 = Invoke-Api 'GET' 'CouncilActivity' 'GetActivities' $null $token "?ownerId=$oMin"
        $r3 = Invoke-Api 'POST' 'CouncilActivity' 'SaveActivity' (New-Activity 'E2E Hijack' '2024-03-10T09:30:00' @($pastorId) $oMin) $token
        $r4 = Invoke-Api 'DELETE' 'CouncilActivity' 'DeleteActivity' $null $token "?id=$oAct"
        $r5 = Invoke-Api 'GET' 'CouncilMeeting' 'GetMeeting' $null $token "?id=$oMeet"
        $r6 = Invoke-Api 'DELETE' 'CouncilMeeting' 'DeleteMeeting' $null $token "?id=$oMeet"
        $r7 = Invoke-Api 'GET' 'Program' 'GetProgram' $null $token "?id=$oProg"
        $r8 = Invoke-Api 'DELETE' 'Program' 'DeleteProgram' $null $token "?id=$oProg"
        $r9 = Invoke-Api 'GET' 'MinistryGroup' 'GetGroup' $null $token "?id=$oMin"
        Add-Case 'XD-01' "Another diocese's activity, meeting, program and group: unreadable, unchangeable, undeletable" '404 on every id; the owner list empty; add 404' "$($r1.Status) $($r4.Status) $($r5.Status) $($r6.Status) $($r7.Status) $($r8.Status) $($r9.Status); list $(@($r2.Data.items).Count); add $($r3.Status)" ($r1.Status -eq 404 -and $r4.Status -eq 404 -and $r5.Status -eq 404 -and $r6.Status -eq 404 -and $r7.Status -eq 404 -and $r8.Status -eq 404 -and $r9.Status -eq 404 -and @($r2.Data.items).Count -eq 0 -and $r3.Status -eq 404)
    }
    #endregion

    #region Rights: the owner's own feature decides
    Set-Right $dioceseId $roleId 19 2
    $roList = Invoke-Api 'GET' 'CouncilActivity' 'GetActivities' $null $token "?ownerId=$gCouncil"
    $roAdd = Invoke-Api 'POST' 'CouncilActivity' 'SaveActivity' (New-Activity 'E2E Read Only' '2024-03-10T09:30:00' @($adminId) $gCouncil) $token
    $roMeetList = Invoke-Api 'GET' 'CouncilMeeting' 'GetMeetings' $null $token "?ownerId=$gCouncil"
    $roMeetAdd = Invoke-Api 'POST' 'CouncilMeeting' 'SaveMeeting' (New-Meeting 'E2E Read Only' $null $gCouncil) $token
    $roUpload = Invoke-Upload 'CouncilMeeting' $token 1 $pdf 'x.pdf'
    $roOther = Invoke-Api 'POST' 'CommissionActivity' 'SaveActivity' (New-Activity 'E2E Other Feature Works' '2024-03-10T09:30:00' @($adminId) $gCommission) $token
    Add-Case 'RT-01' 'Council Read Only: council activities and minutes can be read but not changed (an upload counts as a change); the commission activities are unaffected' '200; 403; 200; 403; 403; 201' "$($roList.Status); $($roAdd.Status); $($roMeetList.Status); $($roMeetAdd.Status); $($roUpload.Status); $($roOther.Status)" ($roList.Status -eq 200 -and $roAdd.Status -eq 403 -and $roMeetList.Status -eq 200 -and $roMeetAdd.Status -eq 403 -and $roUpload.Status -eq 403 -and $roOther.Status -eq 201)
    Set-Right $dioceseId $roleId 19 0
    $dnList = Invoke-Api 'GET' 'CouncilActivity' 'GetActivities' $null $token "?ownerId=$gCouncil"
    $dnMeet = Invoke-Api 'GET' 'CouncilMeeting' 'GetMeetings' $null $token "?ownerId=$gCouncil"
    $dnCommission = Invoke-Api 'GET' 'CommissionActivity' 'GetActivities' $null $token "?ownerId=$gCommission"
    Add-Case 'RT-02' 'Council Deny: council activities and minutes are refused even to read; the commission still works' '403; 403; 200' "$($dnList.Status); $($dnMeet.Status); $($dnCommission.Status)" ($dnList.Status -eq 403 -and $dnMeet.Status -eq 403 -and $dnCommission.Status -eq 200)
    Set-Right $dioceseId $roleId 19 1
    Set-Right $dioceseId $roleId 41 2
    $prList = Invoke-Api 'GET' 'Program' 'GetPrograms' $null $token ''
    $prAdd = Invoke-Api 'POST' 'Program' 'SaveProgram' $pBody $token
    $prAct = Invoke-Api 'POST' 'ProgramActivity' 'SaveActivity' (New-Activity 'E2E Read Only Program' '2024-04-01T09:00:00' @($adminId) 1) $token
    Set-Right $dioceseId $roleId 41 0
    $pdList = Invoke-Api 'GET' 'Program' 'GetPrograms' $null $token ''
    $pdAct = Invoke-Api 'GET' 'ProgramActivity' 'GetActivities' $null $token '?ownerId=1'
    Add-Case 'RT-03' 'Programs Read Only: read yes, change no (the program and its activities); Deny: refused' '200; 403; 403; 403; 403' "$($prList.Status); $($prAdd.Status); $($prAct.Status); $($pdList.Status); $($pdAct.Status)" ($prList.Status -eq 200 -and $prAdd.Status -eq 403 -and $prAct.Status -eq 403 -and $pdList.Status -eq 403 -and $pdAct.Status -eq 403)
    Set-Right $dioceseId $roleId 41 1
    Set-Right $dioceseId $roleId 39 0
    $gdList = Invoke-Api 'GET' 'MinistryGroup' 'GetMyGroups' $null $token ''
    $gdHeader = Invoke-Api 'GET' 'MinistryGroup' 'GetGroup' $null $token "?id=$gCouncil"
    Set-Right $dioceseId $roleId 39 2
    $grList = Invoke-Api 'GET' 'MinistryGroup' 'GetMyGroups' $null $token ''
    Set-Right $dioceseId $roleId 39 1
    Add-Case 'RT-04' 'Groups Deny: refused; Read Only: the pages are read only anyway' '403; 403; 200' "$($gdList.Status); $($gdHeader.Status); $($grList.Status)" ($gdList.Status -eq 403 -and $gdHeader.Status -eq 403 -and $grList.Status -eq 200)
    #endregion
}
finally
{
    #region Clean up
    if ($dioceseId)
    {
        foreach ($f in $features)
        {
            $before = $rightsBefore[$f]
            if ($null -ne $before -and "$before" -ne '') { Set-Right $dioceseId $roleId $f ([int]$before) }
            else { Invoke-Sql "DELETE FROM Diocese.ModuleRight WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = $f" | Out-Null }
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
