# End-to-end checks of Parish phase 7 step D (the minutes of meeting of the councils, associations and communities, with their action items and PDF
# attachments; decisions P42 and P44) against a running Parish API and the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase7-meetings.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with two parishes, a reader role with Read Only on Council (40) only, two administrators and a reader with sign-in
# (e-mails ending @e2e.catholicconnect.local, random passwords generated here), a family with a member, a council with that member and a council of parish two;
# the attachments it uploads are small generated PDF files. The finally block removes the attachments through the API (so their files are deleted) and then
# every row it created. No existing row is changed.
param([string]$BaseUrl = 'http://localhost:5084')

$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$project = Join-Path $repo 'Source\Backend\src\Services\Parish\CatholicConnect.Parish.API'
Add-Type -AssemblyName System.Net.Http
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

function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}
#endregion

#region File calls
function Invoke-Upload([string]$base, [string]$controller, [int]$meetingId, [byte[]]$bytes, [string]$fileName, [string]$token)
{
    $client = New-Object System.Net.Http.HttpClient
    try
    {
        if ($token) { $client.DefaultRequestHeaders.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
        $content = New-Object System.Net.Http.MultipartFormDataContent
        $content.Add((New-Object System.Net.Http.StringContent([string]$meetingId)), 'MeetingId')
        $file = New-Object System.Net.Http.ByteArrayContent(, $bytes)
        $file.Headers.ContentType = [System.Net.Http.Headers.MediaTypeHeaderValue]::Parse('application/pdf')
        $content.Add($file, 'File', $fileName)
        $response = $client.PostAsync("$base/api/v1/$controller/SaveMeetingAttachment", $content).Result
        return ConvertTo-Answer ([int]$response.StatusCode) ($response.Content.ReadAsStringAsync().Result)
    }
    finally { $client.Dispose() }
}

function Invoke-Download([string]$base, [string]$controller, [int]$meetingId, [int]$id, [string]$token)
{
    $client = New-Object System.Net.Http.HttpClient
    try
    {
        if ($token) { $client.DefaultRequestHeaders.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
        $response = $client.GetAsync("$base/api/v1/$controller/GetMeetingAttachment?meetingId=$meetingId&id=$id").Result
        $type = if ($response.Content.Headers.ContentType) { $response.Content.Headers.ContentType.MediaType } else { '' }
        return [pscustomobject]@{ Status = [int]$response.StatusCode; Type = $type; Bytes = $response.Content.ReadAsByteArrayAsync().Result }
    }
    finally { $client.Dispose() }
}

function New-Pdf([int]$size)
{
    $bytes = New-Object byte[] $size
    $head = [Text.Encoding]::ASCII.GetBytes("%PDF-1.4`n% e2e`n")
    [Array]::Copy($head, $bytes, $head.Length)
    for ($k = $head.Length; $k -lt $size; $k++) { $bytes[$k] = 32 }
    return , $bytes
}
#endregion
$tag = "e7d$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passReader = New-Password
$mail = @{ admin = "$tag.admin$domain"; admin2 = "$tag.admin2$domain"; reader = "$tag.reader$domain" }
$tokens = @{}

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
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E Reader $tag', 2, 0, @ParishId);
DECLARE @ReaderRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId,  N'$($mail.admin)',  @pa, N'E2E', N'Admin', 1, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)', @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.reader)', @pr, N'E2E', N'Reader', @ReaderRoleId, 1, 0, 0, 1);
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @ReaderRoleId, 40, 2);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, StateId, ZipCode, CountryId) VALUES
 (@ParishId, N'$tag-F1', N'Mom$tag', N'5551110000', N'$tag.f1$domain', N'1 Family Road', N'Testville', @StateId, N'12345', 1);
DECLARE @FamilyId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId) VALUES
 (@ParishId, @FamilyId, N'$tag-M1', N'Anna', N'Mom$tag', '1980-01-01', 1, 1, 1, N'5551110001', 1),
 (@ParishId, @FamilyId, N'$tag-M2', N'Ben', N'Mom$tag', '1982-01-01', 0, 1, 2, N'5551110002', 1);
DECLARE @Anna int = (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1'), @Ben int = (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M2');
UPDATE Parish.Family SET HeadMemberId = @Anna WHERE Id = @FamilyId;
INSERT INTO Parish.MinistryKey (Kind) VALUES (2);
DECLARE @Council int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.Council (Id, ParishId, Name, EstablishedOn) VALUES (@Council, @ParishId, N'Council $tag', '2010-01-01');
INSERT INTO Parish.MinistryKey (Kind) VALUES (2); INSERT INTO Parish.Council (Id, ParishId, Name, EstablishedOn) VALUES (SCOPE_IDENTITY(), @Parish2Id, N'Other Council $tag', '2010-01-01');
INSERT INTO Parish.MinistryMemberKey (Kind) VALUES (2);
DECLARE @AnnaRow int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.CouncilMember (Id, CouncilId, PersonType, MemberId, ManagementRoleId, DateFrom, Status) VALUES (@AnnaRow, @Council, 10, @Anna, 1, '2011-01-01', 1);
INSERT INTO Parish.MinistryMemberKey (Kind) VALUES (2);
DECLARE @BenRow int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.CouncilMember (Id, CouncilId, PersonType, MemberId, ManagementRoleId, DateFrom, Status) VALUES (@BenRow, @Council, 10, @Ben, 1, '2011-01-01', 2);
SELECT CONCAT(@Council, '|', @AnnaRow, '|', @BenRow);
"@
    $ids = (Get-Scalar $setup).Split('|')
    $council = [int]$ids[0]; $annaRow = [int]$ids[1]; $benRow = [int]$ids[2]

    $signIns = @()
    foreach ($who in @('admin', 'admin2', 'reader'))
    {
        $password = if ($who -eq 'reader') { $passReader } else { $passAdmin }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'E7D-01' 'Setup: the two administrators and the reader (Read Only on Council only) sign in' '200 x3' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region E7D-02 rights
    $r0 = Invoke-Api $BaseUrl 'GET' 'CouncilMeeting' 'GetMeetings' $null '' "?ministryId=$council"
    $r1 = Invoke-Api $BaseUrl 'GET' 'CouncilMeeting' 'GetMeetings' $null $tokens.reader "?ministryId=$council"
    $r2 = Invoke-Api $BaseUrl 'GET' 'AssociationMeeting' 'GetMeetings' $null $tokens.reader "?ministryId=$council"
    $r3 = Invoke-Api $BaseUrl 'POST' 'CouncilMeeting' 'SaveMeeting' @{ ministryId = $council; name = 'Nope'; attendees = 1; startsAt = '2024-09-01T18:00:00'; endsAt = '2024-09-01T19:00:00' } $tokens.reader
    Add-Case 'E7D-02' 'Rights: no token; the reader lists a council''s meetings (Council Read Only), an association''s (no right), adds a council meeting (Read Only)' '401; 200; 403; 403' "$($r0.Status); $($r1.Status); $($r2.Status); $($r3.Status)" ($r0.Status -eq 401 -and $r1.Status -eq 200 -and $r2.Status -eq 403 -and $r3.Status -eq 403)
    #endregion

    #region E7D-03 add
    $o1 = Invoke-Api $BaseUrl 'GET' 'CouncilMeeting' 'GetMeetingOptions' $null $tokens.reader "?ministryId=$council"
    $item = @{ item = 'Book the hall'; responsibleMinistryMemberId = $annaRow; deadline = '2024-09-10' }
    $a1 = Invoke-Api $BaseUrl 'POST' 'CouncilMeeting' 'SaveMeeting' @{ ministryId = $council; name = "September $tag"; venue = 'Hall'; attendees = 15; startsAt = '2024-09-01T18:00:00'; endsAt = '2024-09-01T21:00:00'; agenda = 'Plans'; actionItems = @($item) } $tokens.admin
    $meeting = [int]$a1.Data
    $a2 = Invoke-Api $BaseUrl 'POST' 'CouncilMeeting' 'SaveMeeting' @{ ministryId = $council; name = "September $tag"; attendees = 3; startsAt = '2024-09-02T18:00:00'; endsAt = '2024-09-02T19:00:00' } $tokens.admin
    $a3 = Invoke-Api $BaseUrl 'POST' 'CouncilMeeting' 'SaveMeeting' @{ ministryId = $council; name = "Old $tag"; attendees = 3; startsAt = '2009-09-02T18:00:00'; endsAt = '2009-09-02T19:00:00' } $tokens.admin
    $a4 = Invoke-Api $BaseUrl 'POST' 'CouncilMeeting' 'SaveMeeting' @{ ministryId = $council; name = "Inactive member $tag"; attendees = 3; startsAt = '2024-09-03T18:00:00'; endsAt = '2024-09-03T19:00:00'; actionItems = @(@{ item = 'Call'; responsibleMinistryMemberId = $benRow; deadline = '2024-09-10' }) } $tokens.admin
    $a5 = Invoke-Api $BaseUrl 'POST' 'CouncilMeeting' 'SaveMeeting' @{ ministryId = $council; name = ''; attendees = 10000; startsAt = '2024-09-03T18:00:00'; endsAt = '2024-09-03T17:00:00'; actionItems = @(@{ item = ''; responsibleMinistryMemberId = 0 }) } $tokens.admin
    $a6 = Invoke-Api $BaseUrl 'POST' 'AssociationMeeting' 'SaveMeeting' @{ ministryId = $council; name = "Wrong kind $tag"; attendees = 3; startsAt = '2024-09-03T18:00:00'; endsAt = '2024-09-03T19:00:00' } $tokens.admin
    $responsible = @($o1.Data.responsible | ForEach-Object { $_.name }) -join ', '
    Add-Case 'E7D-03' 'Options read by the reader (only the active member); SaveMeeting with an action item; the same name; before the establishment; an inactive member responsible; an invalid body; through the association controller' "Council $tag, 1 choice; 201; 409 A Meeting With This Name Already Exists.; 422 The Meeting Cannot Start Before The Establishment Date.; 422 A Responsible Person Is Not An Active Member Of This Group.; 400; 404" "$($o1.Data.ministry.name), $(@($o1.Data.responsible).Count) choice ($responsible); $($a1.Status); $($a2.Status) $($a2.Message); $($a3.Status) $($a3.Message); $($a4.Status) $($a4.Message); $($a5.Status); $($a6.Status)" ($o1.Data.ministry.name -eq "Council $tag" -and @($o1.Data.responsible).Count -eq 1 -and $a1.Status -eq 201 -and $a2.Status -eq 409 -and $a2.Message -eq 'A Meeting With This Name Already Exists.' -and $a3.Status -eq 422 -and $a3.Message -eq 'The Meeting Cannot Start Before The Establishment Date.' -and $a4.Status -eq 422 -and $a4.Message -eq 'A Responsible Person Is Not An Active Member Of This Group.' -and $a5.Status -eq 400 -and $a6.Status -eq 404)
    #endregion

    #region E7D-04 update, read, list
    $items = @(@{ item = 'Book the hall'; responsibleMinistryMemberId = $annaRow; deadline = '2024-09-10' }, @{ item = 'Print the notice'; responsibleMinistryMemberId = $annaRow; deadline = '2024-09-12' })
    $u1 = Invoke-Api $BaseUrl 'PUT' 'CouncilMeeting' 'UpdateMeeting' @{ id = $meeting; name = "September $tag"; venue = 'Main Hall'; attendees = 18; startsAt = '2024-09-01T18:00:00'; endsAt = '2024-09-01T21:30:00'; proceedings = 'Agreed'; actionItems = $items } $tokens.admin
    $g1 = Invoke-Api $BaseUrl 'GET' 'CouncilMeeting' 'GetMeeting' $null $tokens.reader "?id=$meeting"
    $l1 = Invoke-Api $BaseUrl 'GET' 'CouncilMeeting' 'GetMeetings' $null $tokens.admin "?ministryId=$council&search=Sept"
    $l2 = Invoke-Api $BaseUrl 'GET' 'CouncilMeeting' 'GetMeetings' $null $tokens.admin2 "?ministryId=$council"
    $row = @($l1.Data.items)[0]
    $second = @($g1.Data.actionItems)[1]
    Add-Case 'E7D-04' 'UpdateMeeting with two action items; GetMeeting by the reader; the list searched by a prefix; the list read by parish two' "200; Council $tag, Main Hall, 18, 2 items, item 2 Print the notice by Mom$tag, Anna; 1 row with 2 items; 0 rows" "$($u1.Status); $($g1.Data.ministryName), $($g1.Data.venue), $($g1.Data.attendees), $(@($g1.Data.actionItems).Count) items, item 2 $($second.item) by $($second.responsibleName); $($l1.Data.totalCount) row with $($row.actionItemCount) items; $($l2.Data.totalCount) rows" ($u1.Status -eq 200 -and $g1.Data.ministryName -eq "Council $tag" -and $g1.Data.venue -eq 'Main Hall' -and $g1.Data.attendees -eq 18 -and @($g1.Data.actionItems).Count -eq 2 -and $second.item -eq 'Print the notice' -and $second.responsibleName -eq "Mom$tag, Anna" -and $l1.Data.totalCount -eq 1 -and $row.actionItemCount -eq 2 -and $l2.Data.totalCount -eq 0)
    #endregion

    #region E7D-05 attachments
    $pdf = New-Pdf 2048
    $f1 = Invoke-Upload $BaseUrl 'CouncilMeeting' $meeting $pdf 'minutes.pdf' $tokens.admin
    $attachment = [int]$f1.Data
    $png = New-Object byte[] 64; $png[0] = 0x89; $png[1] = 0x50; $png[2] = 0x4E; $png[3] = 0x47
    $f2 = Invoke-Upload $BaseUrl 'CouncilMeeting' $meeting $png 'fake.pdf' $tokens.admin
    $f3 = Invoke-Upload $BaseUrl 'CouncilMeeting' $meeting (New-Pdf 3145729) 'large.pdf' $tokens.admin
    $f4 = Invoke-Upload $BaseUrl 'CouncilMeeting' $meeting $pdf 'minutes.pdf' $tokens.reader
    $f5 = Invoke-Download $BaseUrl 'CouncilMeeting' $meeting $attachment $tokens.reader
    $f6 = Invoke-Download $BaseUrl 'CouncilMeeting' $meeting $attachment $tokens.admin2
    $more = @(); foreach ($n in 2..5) { $more += (Invoke-Upload $BaseUrl 'CouncilMeeting' $meeting $pdf "minutes$n.pdf" $tokens.admin).Status }
    $f7 = Invoke-Upload $BaseUrl 'CouncilMeeting' $meeting $pdf 'minutes6.pdf' $tokens.admin
    $g2 = Invoke-Api $BaseUrl 'GET' 'CouncilMeeting' 'GetMeeting' $null $tokens.admin "?id=$meeting"
    Add-Case 'E7D-05' 'Attachments: upload a PDF; a PNG named .pdf; a PDF over 3 MB; the reader uploads; the reader downloads; parish two downloads; four more; a sixth; the meeting lists them' "201; 400 Please Upload Only PDF Files.; 400 A PDF File Must Be 3 MB Or Smaller.; 403; 200 application/pdf 2048 bytes; 404; 201 x4; 409 A Meeting Can Have At Most 5 PDF Files.; 5 files, first minutes.pdf 2048" "$($f1.Status); $($f2.Status) $(if ($f2.Raw -like '*Please Upload Only PDF Files.*') { 'Please Upload Only PDF Files.' }); $($f3.Status) $(if ($f3.Raw -like '*A PDF File Must Be 3 MB Or Smaller.*') { 'A PDF File Must Be 3 MB Or Smaller.' }); $($f4.Status); $($f5.Status) $($f5.Type) $($f5.Bytes.Length) bytes; $($f6.Status); $($more -join ','); $($f7.Status) $($f7.Message); $(@($g2.Data.attachments).Count) files, first $(@($g2.Data.attachments)[0].originalFileName) $(@($g2.Data.attachments)[0].sizeBytes)" ($f1.Status -eq 201 -and $f2.Status -eq 400 -and $f2.Raw -like '*Please Upload Only PDF Files.*' -and $f3.Status -eq 400 -and $f3.Raw -like '*A PDF File Must Be 3 MB Or Smaller.*' -and $f4.Status -eq 403 -and $f5.Status -eq 200 -and $f5.Type -eq 'application/pdf' -and $f5.Bytes.Length -eq 2048 -and $f6.Status -eq 404 -and ($more -join ',') -eq '201,201,201,201' -and $f7.Status -eq 409 -and $f7.Message -eq 'A Meeting Can Have At Most 5 PDF Files.' -and @($g2.Data.attachments).Count -eq 5 -and @($g2.Data.attachments)[0].originalFileName -eq 'minutes.pdf' -and @($g2.Data.attachments)[0].sizeBytes -eq 2048)
    #endregion

    #region E7D-06 remove an attachment
    $x1 = Invoke-Api $BaseUrl 'DELETE' 'CouncilMeeting' 'DeleteMeetingAttachment' $null $tokens.admin2 "?meetingId=$meeting&id=$attachment"
    $x2 = Invoke-Api $BaseUrl 'DELETE' 'CouncilMeeting' 'DeleteMeetingAttachment' $null $tokens.admin "?meetingId=$meeting&id=$attachment"
    $x3 = Invoke-Download $BaseUrl 'CouncilMeeting' $meeting $attachment $tokens.admin
    $x4 = Invoke-Api $BaseUrl 'DELETE' 'CouncilMeeting' 'DeleteMeetingAttachment' $null $tokens.admin "?meetingId=$meeting&id=$attachment"
    Add-Case 'E7D-06' 'Remove an attachment: by parish two; by the admin; download it after; remove it again' '404; 200 Deleted successfully.; 404; 404' "$($x1.Status); $($x2.Status) $($x2.Message); $($x3.Status); $($x4.Status)" ($x1.Status -eq 404 -and $x2.Status -eq 200 -and $x2.Message -eq 'Deleted successfully.' -and $x3.Status -eq 404 -and $x4.Status -eq 404)
    #endregion

    #region E7D-07 an inactive council
    $kept = [int]@($g2.Data.attachments)[1].id
    Invoke-Sql "UPDATE Parish.Council SET IsActive = 0 WHERE Id = $council;" | Out-Null
    $i1 = Invoke-Api $BaseUrl 'PUT' 'CouncilMeeting' 'UpdateMeeting' @{ id = $meeting; name = "September $tag"; attendees = 18; startsAt = '2024-09-01T18:00:00'; endsAt = '2024-09-01T21:30:00'; actionItems = $items } $tokens.admin
    $i2 = Invoke-Upload $BaseUrl 'CouncilMeeting' $meeting $pdf 'late.pdf' $tokens.admin
    $i3 = Invoke-Api $BaseUrl 'DELETE' 'CouncilMeeting' 'DeleteMeetingAttachment' $null $tokens.admin "?meetingId=$meeting&id=$kept"
    $i4 = Invoke-Api $BaseUrl 'DELETE' 'CouncilMeeting' 'DeleteMeeting' $null $tokens.admin "?id=$meeting"
    $i5 = Invoke-Api $BaseUrl 'GET' 'CouncilMeeting' 'GetMeeting' $null $tokens.admin "?id=$meeting"
    Invoke-Sql "UPDATE Parish.Council SET IsActive = 1 WHERE Id = $council;" | Out-Null
    Add-Case 'E7D-07' 'The council made inactive: update the meeting; upload; remove an attachment; delete the meeting; read it' '409 This Group Is Inactive, So Its Meetings Cannot Be Changed.; 409; 409; 409; 200 ministry inactive' "$($i1.Status) $($i1.Message); $($i2.Status); $($i3.Status); $($i4.Status); $($i5.Status) ministry $(if ($i5.Data.ministryIsActive) { 'active' } else { 'inactive' })" ($i1.Status -eq 409 -and $i1.Message -eq 'This Group Is Inactive, So Its Meetings Cannot Be Changed.' -and $i2.Status -eq 409 -and $i3.Status -eq 409 -and $i4.Status -eq 409 -and $i5.Status -eq 200 -and -not $i5.Data.ministryIsActive)
    #endregion

    #region E7D-08 delete
    $d1 = Invoke-Api $BaseUrl 'DELETE' 'CouncilMeeting' 'DeleteMeeting' $null $tokens.admin2 "?id=$meeting"
    $d2 = Invoke-Api $BaseUrl 'DELETE' 'CommunityMeeting' 'DeleteMeeting' $null $tokens.admin "?id=$meeting"
    $d3 = Invoke-Api $BaseUrl 'DELETE' 'CouncilMeeting' 'DeleteMeeting' $null $tokens.admin "?id=$meeting"
    $d4 = Invoke-Api $BaseUrl 'GET' 'CouncilMeeting' 'GetMeeting' $null $tokens.admin "?id=$meeting"
    Add-Case 'E7D-08' 'DeleteMeeting: by parish two; through the community controller; by the admin; GetMeeting after' '404; 404; 200 Deleted successfully.; 404' "$($d1.Status); $($d2.Status); $($d3.Status) $($d3.Message); $($d4.Status)" ($d1.Status -eq 404 -and $d2.Status -eq 404 -and $d3.Status -eq 200 -and $d3.Message -eq 'Deleted successfully.' -and $d4.Status -eq 404)
    #endregion
}
finally
{
    #region Cleanup
    # The attachment files are removed through the API (the service deletes the file it recorded): the meetings are made live and the ministries active first.
    $files = @()
    if ($tokens.admin)
    {
        $pending = Invoke-Sql @"
UPDATE g SET IsActive = 1 FROM Parish.Council AS g INNER JOIN dbo.Parish AS p ON p.Id = g.ParishId INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId WHERE d.Code = N'$tag';
UPDATE m SET IsDeleted = 0 FROM Parish.Meeting AS m INNER JOIN Parish.vw_Ministry AS g ON g.Id = m.MinistryId INNER JOIN dbo.Parish AS p ON p.Id = g.ParishId INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId WHERE d.Code = N'$tag';
SELECT CONCAT(a.MeetingId, '|', a.Id, '|', g.Kind) FROM Parish.MeetingAttachment AS a INNER JOIN Parish.Meeting AS m ON m.Id = a.MeetingId INNER JOIN Parish.vw_Ministry AS g ON g.Id = m.MinistryId
INNER JOIN dbo.Parish AS p ON p.Id = g.ParishId INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId WHERE d.Code = N'$tag';
"@
        foreach ($entry in @($pending | Where-Object { $_ -and $_.Trim() }))
        {
            $f = $entry.Trim().Split('|')
            $controller = switch ($f[2]) { '1' { 'AssociationMeeting' } '2' { 'CouncilMeeting' } default { 'CommunityMeeting' } }
            $files += (Invoke-Api $BaseUrl 'DELETE' $controller 'DeleteMeetingAttachment' $null $tokens.admin "?meetingId=$($f[0])&id=$($f[1])").Status
        }
    }

    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DECLARE @Files int = (SELECT COUNT(*) FROM Parish.MeetingAttachment AS a INNER JOIN Parish.Meeting AS m ON m.Id = a.MeetingId INNER JOIN Parish.vw_Ministry AS g ON g.Id = m.MinistryId INNER JOIN dbo.Parish AS p ON p.Id = g.ParishId WHERE p.DioceseId = @DioceseId);
DELETE a FROM Parish.MeetingAttachment AS a INNER JOIN Parish.Meeting AS m ON m.Id = a.MeetingId INNER JOIN Parish.vw_Ministry AS g ON g.Id = m.MinistryId INNER JOIN dbo.Parish AS p ON p.Id = g.ParishId WHERE p.DioceseId = @DioceseId;
DELETE i FROM Parish.MeetingActionItem AS i INNER JOIN Parish.Meeting AS m ON m.Id = i.MeetingId INNER JOIN Parish.vw_Ministry AS g ON g.Id = m.MinistryId INNER JOIN dbo.Parish AS p ON p.Id = g.ParishId WHERE p.DioceseId = @DioceseId;
DELETE m FROM Parish.Meeting AS m INNER JOIN Parish.vw_Ministry AS g ON g.Id = m.MinistryId INNER JOIN dbo.Parish AS p ON p.Id = g.ParishId WHERE p.DioceseId = @DioceseId;
DECLARE @GoneMinistries TABLE (Id int PRIMARY KEY); INSERT INTO @GoneMinistries SELECT g.Id FROM Parish.vw_Ministry AS g INNER JOIN dbo.Parish AS p ON p.Id = g.ParishId WHERE p.DioceseId = @DioceseId;
DECLARE @GoneMembers TABLE (Id int PRIMARY KEY); INSERT INTO @GoneMembers SELECT mm.Id FROM Parish.vw_MinistryMember AS mm WHERE mm.MinistryId IN (SELECT Id FROM @GoneMinistries);
DELETE FROM Parish.AssociationMember WHERE Id IN (SELECT Id FROM @GoneMembers); DELETE FROM Parish.CouncilMember WHERE Id IN (SELECT Id FROM @GoneMembers); DELETE FROM Parish.CommunityMember WHERE Id IN (SELECT Id FROM @GoneMembers);
DELETE FROM Parish.MinistryMemberKey WHERE Id IN (SELECT Id FROM @GoneMembers);
DELETE FROM Parish.Association WHERE Id IN (SELECT Id FROM @GoneMinistries); DELETE FROM Parish.Council WHERE Id IN (SELECT Id FROM @GoneMinistries); DELETE FROM Parish.Community WHERE Id IN (SELECT Id FROM @GoneMinistries);
DELETE FROM Parish.MinistryKey WHERE Id IN (SELECT Id FROM @GoneMinistries);
UPDATE f SET HeadMemberId = NULL FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE m FROM Parish.Member AS m INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId WHERE p.DioceseId = @DioceseId;
DELETE f FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @DioceseId;
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CONCAT(@Files, '|', (SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.Meeting WHERE Name LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.vw_Ministry WHERE Name LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.Member WHERE Code LIKE N'$tag%'));
"@
    $left = (Get-Scalar $cleanup).Split('|')
    Add-Case 'E7D-99' 'Cleanup: the remaining attachments removed through the API (their files deleted), then the test diocese, parishes, role, rights, family, members, councils, meetings and accounts' "files removed by the API ($($files.Count)); 0 attachment rows left before the row cleanup; 0 rows left" "removed $(@($files | Where-Object { $_ -eq 200 }).Count) of $($files.Count); $($left[0]) attachment rows; $($left[1]) rows left" ($left[0] -eq '0' -and $left[1] -eq '0' -and @($files | Where-Object { $_ -ne 200 }).Count -eq 0)
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }