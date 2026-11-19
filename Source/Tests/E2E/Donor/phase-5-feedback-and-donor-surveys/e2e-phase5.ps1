# End-to-end checks of Donor phase 5 (slice A: donor feedback and the Admin's replies; slice B: the survey builder, the default survey, the
# survey image, Survey Settings, the post-donation survey and the donor's answered surveys; slice C: answered details, the survey reports with the
# Excel export, and survey sharing with the anonymous resolve) against a running Donor API and the development database optionccom_ed.
# Usage (the API must be running in Development; direct: http://localhost:5086, through the gateway: http://localhost:5080/donor):
#   powershell -File e2e-phase5.ps1 [-BaseUrl http://localhost:5196]
# The connection string (ConnectionStrings:ConnString) is read from the user-secrets of the Donor API project and kept in memory only; nothing
# secret is printed or written, and no share token or e-mail address of a share is printed. The script creates fictional organisations and
# accounts (e-mails ending @e2e.catholicconnect.local, organisation names 'E2E Org ... <tag>', random passwords encrypted with
# dbo.usp_Password_Encrypt), events, feedback, surveys, answers, settings and shares of those organisations and accounts, and removes everything it
# created in the finally block. The legacy rows of the tables the phase reads or writes (Donor.Feedback, the Survey tables, the converted option
# rows) and the EMS rows of the Survey tables are only read: their checksum is compared before and after.
param([string]$BaseUrl = 'http://localhost:5086')

$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$project = Join-Path $repo 'Source\Backend\src\Services\Donor\CatholicConnect.Donor.API'

#region Database access
$secrets = dotnet user-secrets list --project $project
$line = [string]($secrets | Where-Object { $_ -like 'ConnectionStrings:ConnString*' } | Select-Object -First 1)
if (-not $line) { throw 'ConnectionStrings:ConnString is not in the user-secrets of the Donor API project.' }
$parts = @{}
foreach ($pair in $line.Substring($line.IndexOf('=') + 1).Trim().Split(';')) { if ($pair -match '^\s*([^=]+)=(.*)$') { $parts[$Matches[1].Trim().ToLower()] = $Matches[2].Trim() } }
$server = $parts['server']; if (-not $server) { $server = $parts['data source'] }
$database = $parts['database']; if (-not $database) { $database = $parts['initial catalog'] }
$user = $parts['user id']; if (-not $user) { $user = $parts['uid'] }
$env:SQLCMDPASSWORD = $parts['password']; if (-not $env:SQLCMDPASSWORD) { $env:SQLCMDPASSWORD = $parts['pwd'] }
if ($database -ne 'optionccom_ed') { throw "The Donor connection string points at $database, not optionccom_ed." }
$secrets = $null; $line = $null; $parts = $null

function Invoke-Sql([string]$query)
{
    $output = & sqlcmd -S $server -U $user -d $database -C -I -b -W -h -1 -s '|' -Q "SET NOCOUNT ON; $query"
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $output" }
    return $output
}

function Get-SqlValue([string]$query)
{
    return "$(Invoke-Sql $query | Where-Object { $_ -ne '' } | Select-Object -Last 1)".Trim()
}
#endregion

#region Helpers
Add-Type -AssemblyName System.Net.Http
$http = New-Object System.Net.Http.HttpClient
$results = New-Object System.Collections.Generic.List[object]
function Add-Case([string]$id, [string]$case, [string]$expected, [string]$actual, [bool]$pass)
{
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Expected = $expected; Actual = $actual; Status = $(if ($pass) { 'Pass' } else { 'Fail' }) })
}

function Send([string]$method, [string]$url, [string]$json, [string]$token)
{
    $request = New-Object System.Net.Http.HttpRequestMessage((New-Object System.Net.Http.HttpMethod($method)), $url)
    if ($token) { $request.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
    if ($json) { $request.Content = New-Object System.Net.Http.StringContent($json, [System.Text.Encoding]::UTF8, 'application/json') }
    $response = $http.SendAsync($request).GetAwaiter().GetResult()
    $raw = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $parsed = $null
    if ($raw) { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = [int]$response.StatusCode; Raw = $raw; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }); Errors = @($(if ($parsed -and $parsed.errors) { $parsed.errors | ForEach-Object { $_.message } })) }
}

function Invoke-Api([string]$method, [string]$path, $body, [string]$token)
{
    $json = $null
    if ($null -ne $body) { $json = $body | ConvertTo-Json -Compress -Depth 8 }
    return Send $method "$BaseUrl/api/v1/$path" $json $token
}

function Invoke-Upload([string]$path, [hashtable]$fields, [string]$fileName, [byte[]]$content, [string]$token)
{
    $form = New-Object System.Net.Http.MultipartFormDataContent
    foreach ($key in $fields.Keys) { $form.Add((New-Object System.Net.Http.StringContent([string]$fields[$key])), $key) }
    $form.Add((New-Object System.Net.Http.ByteArrayContent(, $content)), 'file', $fileName)
    $request = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Post, "$BaseUrl/api/v1/$path")
    $request.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token)
    $request.Content = $form
    $response = $http.SendAsync($request).GetAwaiter().GetResult()
    $raw = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $parsed = $null
    if ($raw) { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = [int]$response.StatusCode; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Errors = @($(if ($parsed -and $parsed.errors) { $parsed.errors | ForEach-Object { $_.message } })) }
}

function Get-File([string]$path, [string]$token)
{
    $request = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Get, "$BaseUrl/api/v1/$path")
    if ($token) { $request.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
    $response = $http.SendAsync($request).GetAwaiter().GetResult()
    $bytes = $response.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult()
    $type = if ($response.Content.Headers.ContentType) { $response.Content.Headers.ContentType.MediaType } else { '' }
    return [pscustomobject]@{ Status = [int]$response.StatusCode; Length = $bytes.Length; Type = $type; Head = $(if ($bytes.Length -ge 2) { [System.Text.Encoding]::ASCII.GetString($bytes, 0, 2) } else { '' }) }
}

function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}

function Get-Token([string]$email, [string]$password)
{
    return (Invoke-Api 'POST' 'Authentication/SignIn' @{ email = $email; password = $password } '').Data.token
}

function Ids($items, [string]$name) { return @($items | ForEach-Object { [int]$_.$name }) }
#endregion

$tag = "e2e$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$pass = @{ admin = New-Password; adminB = New-Password; donor = New-Password; donor2 = New-Password; donor3 = New-Password; sa = New-Password }
$mail = @{ admin = "$tag.admin$domain"; adminB = "$tag.adminb$domain"; donor = "$tag.donor$domain"; donor2 = "$tag.donor2$domain"; donor3 = "$tag.donor3$domain"; sa = "$tag.sa$domain" }
# The survey image folder of the Donor API (ApplicationFilePath:Doc_BasePath of appsettings.Development.json): images the run uploads are removed.
$docBase = (Get-Content (Join-Path $project 'appsettings.Development.json') -Raw | ConvertFrom-Json).ApplicationFilePath.Doc_BasePath
$today = (Get-Date).Date
$day = { param([int]$offset) $today.AddDays($offset).ToString('yyyy-MM-dd') }
[byte[]]$png = 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52, 0x01, 0x02, 0x03
# The legacy rows the phase reads or writes, and the EMS rows of the Survey tables: compared before and after (every test row is removed).
$legacyQuery = "SELECT CONCAT((SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(FeedbackId, DonorId, FeedbackTypeId, PostedOn, FeedBack, RespondedOn, RespondedBy, Response, OrgId, EventId))) FROM Donor.Feedback), '|', (SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(SurveyId, OrgId, SurveyTitle, ImageName, StatusId, IsDeleted, EventId, IsDefault, EMSEventId))) FROM Survey.SurveyDetails), '|', (SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(QuestionId, SurveyId, Question, QuestionType, QuestionOptions, IsDeleted, SortOrder))) FROM Survey.QuestionDetails), '|', (SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(AnswerId, QuestionId, DonorId, Answer, IsDeleted, EventId, EMSEventId, ParticipantId))) FROM Survey.DonorAnsweredDetails), '|', (SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(Id, OrgId, Isdefault, Isevent, Isdeleted))) FROM Survey.SurveySetting), '|', (SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(DonorSId, SurveyId, DonorId, IsRead, IsDeleted))) FROM Survey.DonorSurveySharedDetails), '|', (SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(GroupSId, SurveyId, GroupId, IsDeleted))) FROM Survey.GroupSurveySharedDetails), '|', (SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(OptionId, QuestionId, SortOrder, OptionText))) FROM Donor.SurveyOption), '|', (SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(AnswerId, OptionId))) FROM Donor.SurveyAnswerOption))"
$legacyChecksum = Get-SqlValue $legacyQuery

try
{
    #region Setup
    $setup = @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @Today date = CAST(GETDATE() AS date);
INSERT INTO dbo.Organizations (OrganizationName, IsDMSAccess, DMSStartDate, DMSEndDate, CreatedDate, SchoolEMail, OrgState, OrgCountry) VALUES
 ('E2E Org A $tag', 1, DATEADD(DAY, -1, @Today), DATEADD(YEAR, 1, @Today), @Today, NULL, 'NY', 'United States'),
 ('E2E Org B $tag', 1, DATEADD(DAY, -1, @Today), DATEADD(YEAR, 1, @Today), @Today, NULL, 'NY', 'United States');
DECLARE @A int = (SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName = 'E2E Org A $tag');
DECLARE @B int = (SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName = 'E2E Org B $tag');
DECLARE @p1 varbinary(512), @p2 varbinary(512), @p3 varbinary(512), @p4 varbinary(512), @p5 varbinary(512), @p6 varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.sa)', @PasswordEncrypted = @p6 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.admin)', @PasswordEncrypted = @p1 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.adminB)', @PasswordEncrypted = @p2 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.donor)', @PasswordEncrypted = @p3 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.donor2)', @PasswordEncrypted = @p4 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.donor3)', @PasswordEncrypted = @p5 OUTPUT;
INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, CreatedDate, CreatedBy, DMSRoleId, IsDMSAccess, IsDeleted, IsLastInsertedRow, JoinedDate, PhoneNumber, Gender) VALUES
 (@A, 0, 'E2E', 'Admin',  '$($mail.admin)',  @p1, GETDATE(), 0, 2, 1, 0, 0, GETDATE(), '5550000002', 1),
 (@B, 0, 'E2E', 'AdminB', '$($mail.adminB)', @p2, GETDATE(), 0, 2, 1, 0, 0, GETDATE(), '5550000003', 1),
 (@A, 0, 'E2E', 'Donor',  '$($mail.donor)',  @p3, GETDATE(), 0, 3, 1, 0, 0, GETDATE(), '5550000004', 2),
 (@A, 0, 'E2E', 'Donor2', '$($mail.donor2)', @p4, GETDATE(), 0, 3, 1, 0, 0, GETDATE(), '5550000005', 2),
 (@B, 0, 'E2E', 'Donor3', '$($mail.donor3)', @p5, GETDATE(), 0, 3, 1, 0, 0, GETDATE(), '5550000006', 2),
 (@A, 0, 'E2E', 'Super',  '$($mail.sa)',     @p6, GETDATE(), 0, 1, 1, 0, 0, GETDATE(), '5550000001', 1);
DECLARE @Admin int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.admin)'), @AdminB int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.adminB)');
DECLARE @Donor int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.donor)'), @Donor2 int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.donor2)');
DECLARE @Donor3 int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.donor3)');
INSERT INTO Donor.GroupsDetails (GroupName, CreatedBy, CreatedDate, OrgId, IsDeleted, IsFamilyGroup, IsOptionCGroup) VALUES ('E2E Friends $tag', @Donor2, GETDATE(), @A, 0, 0, 0);
DECLARE @GA int = (SELECT GroupId FROM Donor.GroupsDetails WHERE GroupName = 'E2E Friends $tag');
INSERT INTO Donor.DonorGroupMembers (GroupId, DonorId, IsGroupAdmin, StatusId, InvitedDate, AcceptedDate, IsDeleted, Email, InvitedBy, IsSuperAdmin, Issubscribed) VALUES
 (@GA, @Donor2, 1, 2, GETDATE(), GETDATE(), 0, '$($mail.donor2)', @Donor2, 1, 1);
COMMIT TRANSACTION;
SELECT CONCAT(@A, '|', @B, '|', @Admin, '|', @AdminB, '|', @Donor, '|', @Donor2, '|', @Donor3, '|', @GA);
"@
    $ids = (Get-SqlValue $setup).Split('|')
    $orgA = [int]$ids[0]; $orgB = [int]$ids[1]; $adminId = [int]$ids[2]; $adminBId = [int]$ids[3]; $donorId = [int]$ids[4]; $donor2Id = [int]$ids[5]; $donor3Id = [int]$ids[6]; $groupA = [int]$ids[7]

    $adminToken = Get-Token $mail.admin $pass.admin
    $adminBToken = Get-Token $mail.adminB $pass.adminB
    $donorToken = Get-Token $mail.donor $pass.donor
    $donor2Token = Get-Token $mail.donor2 $pass.donor2
    $donor3Token = Get-Token $mail.donor3 $pass.donor3
    $saToken = Get-Token $mail.sa $pass.sa

    function New-Event([string]$name, [int]$start, [int]$end, [int]$status, [bool]$fundRaising, [string]$token)
    {
        $form = [ordered]@{ eventName = "E2E $name $tag"; description = "Fictional $name"; startDate = (& $day $start); startTime = '10:00:00'; endDate = (& $day $end); endTime = '12:00:00'; location = 'Parish Hall'; isFundRaising = $fundRaising; targetAmount = $(if ($fundRaising) { 1000 } else { 0 }); statusId = $status; isGlobalShare = $true; items = @() }
        return [int](Invoke-Api 'POST' 'Event/Create' $form $token).Data.eventId
    }

    $e1 = New-Event 'Active' 0 5 2 $true $adminToken
    $e2 = New-Event 'Completed' 1 2 3 $true $adminToken
    $e3 = New-Event 'Planning' 10 12 1 $true $adminToken
    $ePlain = New-Event 'Plain' 1 2 2 $false $adminToken
    $eDel = New-Event 'Deleted' 1 2 2 $true $adminToken
    $eB = New-Event 'OrgB' 0 5 2 $true $adminBToken
    $deleted = Invoke-Api 'DELETE' "Event/Delete?eventId=$eDel" $null $adminToken
    Add-Case 'E5-00' 'Setup: organisations A and B, Admins A and B, donors 1 and 2 of A (donor 2 in a group of A), donor 3 of B, events of A (Active, Completed, Planning, not fund-raising, deleted) and of B' 'all ids; tokens; delete 200' "tokens $([bool]$adminToken)/$([bool]$adminBToken)/$([bool]$donorToken)/$([bool]$donor2Token)/$([bool]$donor3Token) events $e1/$e2/$e3/$ePlain/$eDel/$eB delete $($deleted.Status)" ([bool]$adminToken -and [bool]$adminBToken -and [bool]$donorToken -and [bool]$donor2Token -and [bool]$donor3Token -and $e1 -gt 0 -and $e2 -gt 0 -and $e3 -gt 0 -and $ePlain -gt 0 -and $eDel -gt 0 -and $eB -gt 0 -and $deleted.Status -eq 200)
    #endregion

    #region Slice A: feedback
    $a = Invoke-Api 'GET' 'Feedback/GetMine' $null ''
    $b = Invoke-Api 'POST' 'Feedback/Save' @{ organizationId = $orgA; feedbackTypeId = 1; feedback = 'x' } $adminToken
    $c = Invoke-Api 'POST' 'Feedback/Reply' @{ feedbackId = 1; response = 'x' } $donorToken
    $d = Invoke-Api 'GET' 'Feedback/GetList' $null $donorToken
    $e = Invoke-Api 'GET' 'Feedback/GetDonors' $null $donorToken
    $f = Invoke-Api 'GET' 'Feedback/GetMyOrganizations' $null $adminToken
    Add-Case 'E5-01' 'Feedback refusals: my list without a token; a save as an Admin; a reply, the Admin list and the donor picker as a Donor; my organisations as an Admin' '401; 403; 403; 403; 403; 403' "$($a.Status); $($b.Status); $($c.Status); $($d.Status); $($e.Status); $($f.Status)" ($a.Status -eq 401 -and $b.Status -eq 403 -and $c.Status -eq 403 -and $d.Status -eq 403 -and $e.Status -eq 403 -and $f.Status -eq 403)

    $orgs = Invoke-Api 'GET' 'Feedback/GetMyOrganizations' $null $donorToken
    $orgRow = @($orgs.Data | Where-Object { [int]$_.organizationId -eq $orgA })[0]
    $evA = Invoke-Api 'GET' "Feedback/GetEvents?organizationId=$orgA" $null $donorToken
    $evB = Invoke-Api 'GET' "Feedback/GetEvents?organizationId=$orgB" $null $donorToken
    $evAdmin = Invoke-Api 'GET' "Feedback/GetEvents?organizationId=$orgB" $null $adminToken
    $evIds = Ids $evA.Data 'eventId'
    Add-Case 'E5-02' 'Add Feedback lists: the donor''s organisation with 0/0 (the legacy dropped it); the events of his organisation (fund-raising, not deleted: Active, Completed, Planning; not the plain or the deleted event); organisation B refused; an Admin gets his own organisation whatever he sends' "200 1 org 0/0; 200 [$e1,$e2,$e3]; 404; 200 same as A" "$($orgs.Status) $(@($orgs.Data).Count) org $($orgRow.respondedCount)/$($orgRow.totalCount); $($evA.Status) [$($evIds -join ',')]; $($evB.Status); $($evAdmin.Status) [$((Ids $evAdmin.Data 'eventId') -join ',')]" ($orgs.Status -eq 200 -and @($orgs.Data).Count -eq 1 -and [int]$orgRow.totalCount -eq 0 -and [int]$orgRow.respondedCount -eq 0 -and $evA.Status -eq 200 -and $evIds.Count -eq 3 -and $evIds -contains $e1 -and $evIds -contains $e2 -and $evIds -contains $e3 -and $evB.Status -eq 404 -and $evAdmin.Status -eq 200 -and ((Ids $evAdmin.Data 'eventId') -join ',') -eq ($evIds -join ','))

    $s1 = Invoke-Api 'POST' 'Feedback/Save' @{ organizationId = $orgA; eventId = $e1; feedbackTypeId = 1; feedback = 'Lovely event, thank you.' } $donorToken
    Start-Sleep -Milliseconds 1100
    $s2 = Invoke-Api 'POST' 'Feedback/Save' @{ organizationId = $orgA; feedbackTypeId = 2; feedback = '  More parking please.  ' } $donorToken
    $s3 = Invoke-Api 'POST' 'Feedback/Save' @{ organizationId = $orgA; feedbackTypeId = 3; feedback = 'Great choir.' } $donor2Token
    $fb1 = [int]$s1.Data.feedbackId; $fb2 = [int]$s2.Data.feedbackId; $fb3 = [int]$s3.Data.feedbackId
    $stored = Get-SqlValue "SELECT CONCAT(ISNULL(CAST(EventId AS varchar(12)), 'NULL'), ':', FeedBack, ':', CASE WHEN PostedOn = CAST(GETDATE() AS date) THEN 'today' ELSE 'other' END, ':', CASE WHEN PostedTime IS NULL THEN 'no time' ELSE 'time' END) FROM Donor.Feedback WHERE FeedbackId = $fb2"
    Add-Case 'E5-03' 'Save: with an event, without an event (stored as NULL, not -1; trimmed; posted today with a time), and a second donor of A' "201 Saved Successfully. x3; NULL:More parking please.:today:time" "$($s1.Status) $($s1.Message) / $($s2.Status) / $($s3.Status); $stored" ($s1.Status -eq 201 -and $s1.Message -eq 'Saved Successfully.' -and $s2.Status -eq 201 -and $s3.Status -eq 201 -and $fb1 -gt 0 -and $fb2 -gt 0 -and $fb3 -gt 0 -and $stored -eq 'NULL:More parking please.:today:time')

    $r1 = Invoke-Api 'POST' 'Feedback/Save' @{ organizationId = $orgB; feedbackTypeId = 1; feedback = 'x' } $donorToken
    $r2 = Invoke-Api 'POST' 'Feedback/Save' @{ organizationId = $orgA; eventId = $eB; feedbackTypeId = 1; feedback = 'x' } $donorToken
    $r3 = Invoke-Api 'POST' 'Feedback/Save' @{ organizationId = $orgA; eventId = $ePlain; feedbackTypeId = 1; feedback = 'x' } $donorToken
    $r4 = Invoke-Api 'POST' 'Feedback/Save' @{ organizationId = $orgA; eventId = $eDel; feedbackTypeId = 1; feedback = 'x' } $donorToken
    $r5 = Invoke-Api 'POST' 'Feedback/Save' @{ organizationId = $orgA; feedbackTypeId = 4; feedback = 'x' } $donorToken
    $r6 = Invoke-Api 'POST' 'Feedback/Save' @{ organizationId = $orgA; feedbackTypeId = 1; feedback = ('a' * 501) } $donorToken
    $r7 = Invoke-Api 'POST' 'Feedback/Save' @{ organizationId = 0; feedbackTypeId = 1; feedback = ' ' } $donorToken
    Add-Case 'E5-04' 'Save refusals: another organisation; an event of another organisation; a not fund-raising event; a deleted event; type 4; 501 characters; no organisation and a blank text' '404 x4; 400 Select A Valid Feedback Type.; 400 Feedback Must Be At Most 500 Characters.; 400 Select An Organization./Feedback Is Required.' "$($r1.Status) $($r2.Status) $($r3.Status) $($r4.Status); $($r5.Status) $($r5.Errors -join '/'); $($r6.Status) $($r6.Errors -join '/'); $($r7.Status) $($r7.Errors -join '/')" ($r1.Status -eq 404 -and $r2.Status -eq 404 -and $r3.Status -eq 404 -and $r4.Status -eq 404 -and $r5.Status -eq 400 -and $r5.Errors -contains 'Select A Valid Feedback Type.' -and $r6.Status -eq 400 -and $r6.Errors -contains 'Feedback Must Be At Most 500 Characters.' -and $r7.Status -eq 400 -and $r7.Errors -contains 'Select An Organization.' -and $r7.Errors -contains 'Feedback Is Required.')

    $mine = Invoke-Api 'GET' "Feedback/GetMine?organizationId=$orgA&pageSize=10" $null $donorToken
    $minePage = Invoke-Api 'GET' 'Feedback/GetMine?pageSize=1' $null $donorToken
    $mineOther = Invoke-Api 'GET' "Feedback/GetMine?organizationId=$orgB" $null $donorToken
    $first = @($mine.Data.items)[0]; $second = @($mine.Data.items)[1]
    Add-Case 'E5-05' 'My feedback: the donor''s two rows newest first with the organisation, the event name (none for the second), the type names; page size 1 gives 1 of 2; organisation B gives none; the other donor''s row is not listed' "200 [$fb2,$fb1] Improvement/Appreciation E2E Active $tag; 1 of 2; 0" "$($mine.Status) [$((Ids $mine.Data.items 'feedbackId') -join ',')] $($first.feedbackTypeName)/$($second.feedbackTypeName) $($second.eventName) first event '$($first.eventName)' org $($first.organizationName); $(@($minePage.Data.items).Count) of $($minePage.Data.totalCount); $($mineOther.Data.totalCount)" ($mine.Status -eq 200 -and ((Ids $mine.Data.items 'feedbackId') -join ',') -eq "$fb2,$fb1" -and $first.feedbackTypeName -eq 'Improvement' -and $second.feedbackTypeName -eq 'Appreciation' -and $second.eventName -eq "E2E Active $tag" -and -not $first.eventName -and $first.organizationName -eq "E2E Org A $tag" -and @($minePage.Data.items).Count -eq 1 -and [int]$minePage.Data.totalCount -eq 2 -and [int]$mineOther.Data.totalCount -eq 0)

    $todayText = & $day 0
    $donors = Invoke-Api 'GET' 'Feedback/GetDonors' $null $adminToken
    $summary = Invoke-Api 'GET' "Feedback/GetDonorSummary?startDate=$todayText&endDate=$todayText" $null $adminToken
    $sumRow = @($summary.Data.items | Where-Object { [int]$_.donorId -eq $donorId })[0]
    $past = Invoke-Api 'GET' "Feedback/GetDonorSummary?startDate=$(& $day -10)&endDate=$(& $day -1)" $null $adminToken
    $summaryB = Invoke-Api 'GET' 'Feedback/GetDonorSummary' $null $adminBToken
    $list = Invoke-Api 'GET' "Feedback/GetList?donorId=$donorId&startDate=$todayText&endDate=$todayText" $null $adminToken
    $typeList = Invoke-Api 'GET' "Feedback/GetList?feedbackTypeId=3" $null $adminToken
    $eventList = Invoke-Api 'GET' "Feedback/GetList?eventId=$e1" $null $adminToken
    $badDates = Invoke-Api 'GET' "Feedback/GetList?startDate=$todayText&endDate=$(& $day -1)" $null $adminToken
    Add-Case 'E5-06' 'Admin lists: the donor picker (the two donors who posted); the donor summary of today (donor 1: 0/2; the dates apply to the counts); an earlier range is empty; Admin B sees none of A; the rows of donor 1 with the poster''s name and Reply offered; the type filter (donor 2''s row); the event filter; an end date before the start date refused' "200 2 donors; 200 2 cards, donor 0/2; 0; 0; 200 [$fb2,$fb1] E2E Donor canReply True; [$fb3]; [$fb1]; 400 End Date Cannot Be Before Start Date." "$($donors.Status) $(@($donors.Data).Count) donors; $($summary.Status) $($summary.Data.totalCount) cards, donor $($sumRow.respondedCount)/$($sumRow.totalCount); $($past.Data.totalCount); $($summaryB.Data.totalCount); $($list.Status) [$((Ids $list.Data.items 'feedbackId') -join ',')] $(@($list.Data.items)[0].postedByName) canReply $(@($list.Data.items)[0].canReply); [$((Ids $typeList.Data.items 'feedbackId') -join ',')]; [$((Ids $eventList.Data.items 'feedbackId') -join ',')]; $($badDates.Status) $($badDates.Errors -join '/')" ($donors.Status -eq 200 -and @($donors.Data).Count -eq 2 -and $summary.Status -eq 200 -and [int]$summary.Data.totalCount -eq 2 -and [int]$sumRow.totalCount -eq 2 -and [int]$sumRow.respondedCount -eq 0 -and [int]$past.Data.totalCount -eq 0 -and [int]$summaryB.Data.totalCount -eq 0 -and $list.Status -eq 200 -and ((Ids $list.Data.items 'feedbackId') -join ',') -eq "$fb2,$fb1" -and @($list.Data.items)[0].postedByName -eq 'E2E Donor' -and @($list.Data.items)[0].canReply -eq $true -and ((Ids $typeList.Data.items 'feedbackId') -join ',') -eq "$fb3" -and ((Ids $eventList.Data.items 'feedbackId') -join ',') -eq "$fb1" -and $badDates.Status -eq 400 -and $badDates.Errors -contains 'End Date Cannot Be Before Start Date.')

    $replyB = Invoke-Api 'POST' 'Feedback/Reply' @{ feedbackId = $fb1; response = 'From B' } $adminBToken
    $reply = Invoke-Api 'POST' 'Feedback/Reply' @{ feedbackId = $fb1; response = ' Thank you for coming. ' } $adminToken
    $again = Invoke-Api 'POST' 'Feedback/Reply' @{ feedbackId = $fb1; response = 'Second reply' } $adminToken
    $replyLong = Invoke-Api 'POST' 'Feedback/Reply' @{ feedbackId = $fb2; response = ('r' * 501) } $adminToken
    $mineAfter = Invoke-Api 'GET' "Feedback/GetMine?organizationId=$orgA" $null $donorToken
    $repliedRow = @($mineAfter.Data.items | Where-Object { [int]$_.feedbackId -eq $fb1 })[0]
    $orgsAfter = Invoke-Api 'GET' 'Feedback/GetMyOrganizations' $null $donorToken
    $orgAfter = @($orgsAfter.Data | Where-Object { [int]$_.organizationId -eq $orgA })[0]
    $storedReply = Get-SqlValue "SELECT CONCAT(Response, ':', RespondedBy) FROM Donor.Feedback WHERE FeedbackId = $fb1"
    Add-Case 'E5-07' 'Reply: Admin B refused (another organisation); Admin A replies (trimmed, RespondedBy = the token user); a second reply refused (one per feedback); 501 characters refused; the donor sees the reply and the Admin''s name; the section header becomes 1/2' "404; 200 Replied Successfully.; 409 This Feedback Is Already Replied.; 400; Thank you for coming.:$adminId; reply by E2E Admin; 1/2" "$($replyB.Status); $($reply.Status) $($reply.Message); $($again.Status) $($again.Message); $($replyLong.Status); $storedReply; reply by $($repliedRow.respondedByName); $($orgAfter.respondedCount)/$($orgAfter.totalCount)" ($replyB.Status -eq 404 -and $reply.Status -eq 200 -and $reply.Message -eq 'Replied Successfully.' -and $again.Status -eq 409 -and $again.Message -eq 'This Feedback Is Already Replied.' -and $replyLong.Status -eq 400 -and $storedReply -eq "Thank you for coming.:$adminId" -and $repliedRow.response -eq 'Thank you for coming.' -and $repliedRow.respondedByName -eq 'E2E Admin' -and [int]$orgAfter.respondedCount -eq 1 -and [int]$orgAfter.totalCount -eq 2)
    #endregion

    #region Slice B: survey builder
    function Opt([string[]]$texts) { return @($texts | ForEach-Object { @{ optionText = $_ } }) }
    function Questions { return @([ordered]@{ questionId = 0; questionText = 'What did you enjoy?'; questionType = 1; options = @() }, [ordered]@{ questionId = 0; questionText = 'How was the venue?'; questionType = 2; options = (Opt 'Good', 'Average', 'Poor') }, [ordered]@{ questionId = 0; questionText = 'Which days suit you?'; questionType = 3; options = (Opt 'Mon', 'Wed', 'Fri') }) }

    $a = Invoke-Api 'GET' 'Survey/GetList' $null ''
    $b = Invoke-Api 'GET' 'Survey/GetList' $null $donorToken
    $c = Invoke-Api 'GET' 'Survey/GetDefault' $null $adminToken
    $d = Invoke-Api 'GET' 'SurveySetting/Get' $null $donorToken
    $e = Invoke-Api 'GET' 'SurveyAnswer/GetMine' $null $adminToken
    $f = Invoke-Api 'POST' 'Survey/Create' ([ordered]@{ eventId = $e1; surveyTitle = 'x'; questions = @([ordered]@{ questionId = 0; questionText = 'Q'; questionType = 1; options = @() }) }) $donorToken
    Add-Case 'E5-10' 'Survey refusals: the list without a token and as a Donor; the default survey as an Admin; Survey Settings as a Donor; my answered surveys as an Admin; a create as a Donor' '401; 403; 403; 403; 403; 403' "$($a.Status); $($b.Status); $($c.Status); $($d.Status); $($e.Status); $($f.Status) (sa token $([bool]$saToken))" ($a.Status -eq 401 -and $b.Status -eq 403 -and $c.Status -eq 403 -and $d.Status -eq 403 -and $e.Status -eq 403 -and $f.Status -eq 403 -and [bool]$saToken)

    $picker = Invoke-Api 'GET' 'Survey/GetEventPicker' $null $adminToken
    $pickIds = Ids $picker.Data 'eventId'
    $create = Invoke-Api 'POST' 'Survey/Create' ([ordered]@{ eventId = $e1; surveyTitle = "E2E Survey $tag"; questions = (Questions) }) $adminToken
    $s1 = [int]$create.Data.surveyId
    $pickerAfter = Invoke-Api 'GET' 'Survey/GetEventPicker' $null $adminToken
    Add-Case 'E5-11' 'Create Survey: the picker offers the Active and Completed fund-raising events (not Planning, plain, deleted or of B); a survey of 3 questions for the Active event is created; the event leaves the picker' "200 [$e1,$e2]; 201 Saved Successfully.; picker [$e2]" "$($picker.Status) [$($pickIds -join ',')]; $($create.Status) $($create.Message) id $s1; picker [$((Ids $pickerAfter.Data 'eventId') -join ',')]" ($picker.Status -eq 200 -and $pickIds.Count -eq 2 -and $pickIds -contains $e1 -and $pickIds -contains $e2 -and $create.Status -eq 201 -and $create.Message -eq 'Saved Successfully.' -and $s1 -gt 0 -and ((Ids $pickerAfter.Data 'eventId') -join ',') -eq "$e2")

    $c1 = Invoke-Api 'POST' 'Survey/Create' ([ordered]@{ eventId = $e1; surveyTitle = "E2E Other $tag"; questions = (Questions) }) $adminToken
    $c2 = Invoke-Api 'POST' 'Survey/Create' ([ordered]@{ eventId = $e2; surveyTitle = "E2E Survey $tag"; questions = (Questions) }) $adminToken
    $c3 = Invoke-Api 'POST' 'Survey/Create' ([ordered]@{ eventId = $e3; surveyTitle = "E2E P $tag"; questions = (Questions) }) $adminToken
    $c4 = Invoke-Api 'POST' 'Survey/Create' ([ordered]@{ eventId = $eB; surveyTitle = "E2E B $tag"; questions = (Questions) }) $adminToken
    $c5 = Invoke-Api 'POST' 'Survey/Create' ([ordered]@{ surveyTitle = "E2E N $tag"; questions = (Questions) }) $adminToken
    $c6 = Invoke-Api 'POST' 'Survey/Create' ([ordered]@{ eventId = $e2; surveyTitle = "E2E O $tag"; questions = @([ordered]@{ questionId = 0; questionText = 'Q'; questionType = 2; options = @(@{ optionText = 'Only' }) }) }) $adminToken
    $c7 = Invoke-Api 'POST' 'Survey/Create' ([ordered]@{ surveyTitle = "E2E Default $tag"; questions = (Questions) }) $saToken
    Add-Case 'E5-12' 'Create refusals: the event has a survey; the title is used in the organisation; a Planning event; an event of B; an Admin without an event; one option; the SuperAdmin while the default survey exists' '409 This Event Already Has A Survey.; 409 Survey Title Already Exists.; 404; 404; 400 Select An Event.; 400 Enter Between 2 And 4 Options.; 409 The Default Survey Already Exists.' "$($c1.Status) $($c1.Message); $($c2.Status) $($c2.Message); $($c3.Status); $($c4.Status); $($c5.Status) $($c5.Message); $($c6.Status) $($c6.Errors -join '/'); $($c7.Status) $($c7.Message)" ($c1.Status -eq 409 -and $c1.Message -eq 'This Event Already Has A Survey.' -and $c2.Status -eq 409 -and $c2.Message -eq 'Survey Title Already Exists.' -and $c3.Status -eq 404 -and $c4.Status -eq 404 -and $c5.Status -eq 400 -and $c5.Message -eq 'Select An Event.' -and $c6.Status -eq 400 -and $c6.Errors -contains 'Enter Between 2 And 4 Options.' -and $c7.Status -eq 409 -and $c7.Message -eq 'The Default Survey Already Exists.')

    $byId = Invoke-Api 'GET' "Survey/GetById?surveyId=$s1" $null $adminToken
    $byIdB = Invoke-Api 'GET' "Survey/GetById?surveyId=$s1" $null $adminBToken
    $default = Invoke-Api 'GET' 'Survey/GetDefault' $null $saToken
    $defaultId = [int]$default.Data.surveyId
    $saDefault = Invoke-Api 'GET' "Survey/GetById?surveyId=$defaultId" $null $saToken
    $saOther = Invoke-Api 'GET' "Survey/GetById?surveyId=$s1" $null $saToken
    $adminDefault = Invoke-Api 'GET' "Survey/GetById?surveyId=$defaultId" $null $adminToken
    $qs = @($byId.Data.questions)
    Add-Case 'E5-13' 'Editor reads: the Admin''s survey (3 questions in order, 0 / 3 / 3 options, no answers, the event name); Admin B refused; the SuperAdmin gets the default survey id and opens it, not an event survey; the Admin cannot open the default survey' "200 3 questions 0/3/3 E2E Active $tag; 404; 200 id > 0; 200; 404; 404" "$($byId.Status) $($qs.Count) questions $(@($qs[0].options).Count)/$(@($qs[1].options).Count)/$(@($qs[2].options).Count) $($byId.Data.eventName); $($byIdB.Status); $($default.Status) id $defaultId; $($saDefault.Status); $($saOther.Status); $($adminDefault.Status)" ($byId.Status -eq 200 -and $qs.Count -eq 3 -and @($qs[0].options).Count -eq 0 -and @($qs[1].options).Count -eq 3 -and @($qs[2].options).Count -eq 3 -and $qs[1].hasAnswers -eq $false -and $byId.Data.eventName -eq "E2E Active $tag" -and $byIdB.Status -eq 404 -and $default.Status -eq 200 -and $defaultId -gt 0 -and $saDefault.Status -eq 200 -and $saOther.Status -eq 404 -and $adminDefault.Status -eq 404)

    $qText = [int]$qs[0].questionId; $qSingle = [int]$qs[1].questionId; $qMulti = [int]$qs[2].questionId
    $update = Invoke-Api 'PUT' 'Survey/Update' ([ordered]@{ surveyId = $s1; surveyTitle = "E2E Survey Renamed $tag"; questions = @([ordered]@{ questionId = $qSingle; questionText = 'How was the venue?'; questionType = 2; options = (Opt 'Good', 'Fair', 'Poor') }, [ordered]@{ questionId = $qMulti; questionText = 'Which days suit you?'; questionType = 3; options = (Opt 'Mon', 'Wed', 'Fri') }, [ordered]@{ questionId = 0; questionText = 'Any comments?'; questionType = 1; options = @() }) }) $adminToken
    $after = Invoke-Api 'GET' "Survey/GetById?surveyId=$s1" $null $adminToken
    $aqs = @($after.Data.questions)
    $textGone = Get-SqlValue "SELECT CONCAT(COUNT(*), '') FROM Survey.QuestionDetails WHERE QuestionId = $qText"
    $badQuestion = Invoke-Api 'PUT' 'Survey/Update' ([ordered]@{ surveyId = $s1; surveyTitle = "E2E Survey Renamed $tag"; questions = @([ordered]@{ questionId = 999999999; questionText = 'Q'; questionType = 1; options = @() }) }) $adminToken
    $updateB = Invoke-Api 'PUT' 'Survey/Update' ([ordered]@{ surveyId = $s1; surveyTitle = 'x'; questions = @([ordered]@{ questionId = 0; questionText = 'Q'; questionType = 1; options = @() }) }) $adminBToken
    Add-Case 'E5-14' 'Update without answers: the title, the Single Choice options changed in place (same question id), the Textbox removed (deleted, not kept), a new Textbox added at the end; a question id that is not of the survey refused; Admin B refused' "200 Updated Successfully.; [$qSingle,$qMulti,new] Fair; removed row 0; 404; 404" "$($update.Status) $($update.Message); [$((Ids $aqs 'questionId') -join ',')] $(@($aqs[0].options)[1].optionText); removed row $textGone; $($badQuestion.Status); $($updateB.Status)" ($update.Status -eq 200 -and $update.Message -eq 'Updated Successfully.' -and $aqs.Count -eq 3 -and [int]$aqs[0].questionId -eq $qSingle -and [int]$aqs[1].questionId -eq $qMulti -and [int]$aqs[2].questionId -gt $qMulti -and @($aqs[0].options)[1].optionText -eq 'Fair' -and $after.Data.surveyTitle -eq "E2E Survey Renamed $tag" -and $textGone -eq '0' -and $badQuestion.Status -eq 404 -and $updateB.Status -eq 404)

    $list = Invoke-Api 'GET' "Survey/GetList?search=$([uri]::EscapeDataString("E2E Survey Renamed $tag"))" $null $adminToken
    $row = @($list.Data.items)[0]
    $listB = Invoke-Api 'GET' 'Survey/GetList' $null $adminBToken
    Add-Case 'E5-15' 'Survey Details list: the survey by title prefix with its event, 3 questions, 0 respondents and Delete offered; Admin B sees none' "200 1 E2E Active $tag 3 0 canDelete True; 0" "$($list.Status) $($list.Data.totalCount) $($row.eventName) $($row.questionCount) $($row.answeredCount) canDelete $($row.canDelete); $($listB.Data.totalCount)" ($list.Status -eq 200 -and [int]$list.Data.totalCount -eq 1 -and $row.eventName -eq "E2E Active $tag" -and [int]$row.questionCount -eq 3 -and [int]$row.answeredCount -eq 0 -and $row.canDelete -eq $true -and [int]$listB.Data.totalCount -eq 0)

    $up = Invoke-Upload 'Survey/UploadImage' @{ surveyId = $s1 } 'cover.png' $png $adminToken
    $upBad = Invoke-Upload 'Survey/UploadImage' @{ surveyId = $s1 } 'cover.gif' $png $adminToken
    $upB = Invoke-Upload 'Survey/UploadImage' @{ surveyId = $s1 } 'cover.png' $png $adminBToken
    $img = Get-File "Survey/GetImage?surveyId=$s1" $adminToken
    $imgDonor = Get-File "Survey/GetImage?surveyId=$s1" $donorToken
    $imgB = Get-File "Survey/GetImage?surveyId=$s1" $adminBToken
    $imgDonor3 = Get-File "Survey/GetImage?surveyId=$s1" $donor3Token
    $imgAnon = Get-File "Survey/GetImage?surveyId=$s1" ''
    $storedImage = Get-SqlValue "SELECT ImageName FROM Survey.SurveyDetails WHERE SurveyId = $s1"
    Add-Case 'E5-16' 'Survey image: a PNG upload (server-generated name {surveyId}_{guid}.png); a PNG renamed .gif refused; Admin B refused; the image read by the Admin and by a donor who can see the event; Admin B, a donor of B and an anonymous call refused' "200; 400 Upload A PNG, JPG Or GIF Image.; 404; 200 image/png x2; 404; 404; 401" "$($up.Status); $($upBad.Status) $($upBad.Errors -join '/'); $($upB.Status); $($img.Status) $($img.Type) / $($imgDonor.Status) $($imgDonor.Type); $($imgB.Status); $($imgDonor3.Status); $($imgAnon.Status); name ok $($storedImage -match "^$($s1)_[0-9a-f]{32}\.png$")" ($up.Status -eq 200 -and $upBad.Status -eq 400 -and $upBad.Errors -contains 'Upload A PNG, JPG Or GIF Image.' -and $upB.Status -eq 404 -and $img.Status -eq 200 -and $img.Type -eq 'image/png' -and $imgDonor.Status -eq 200 -and $imgB.Status -eq 404 -and $imgDonor3.Status -eq 404 -and $imgAnon.Status -eq 401 -and $storedImage -match "^$($s1)_[0-9a-f]{32}\.png$")
    #endregion

    #region Slice B: Survey Settings
    $set0 = Invoke-Api 'GET' 'SurveySetting/Get' $null $adminToken
    $rows0 = Get-SqlValue "SELECT CONCAT(COUNT(*), '') FROM Survey.SurveySetting WHERE OrgId = $orgA"
    $setBoth = Invoke-Api 'PUT' 'SurveySetting/Save' @{ isDefaultEnabled = $true; isEventEnabled = $true } $adminToken
    $setNone = Invoke-Api 'PUT' 'SurveySetting/Save' @{ isDefaultEnabled = $false; isEventEnabled = $false } $adminToken
    $setEvent = Invoke-Api 'PUT' 'SurveySetting/Save' @{ isDefaultEnabled = $false; isEventEnabled = $true } $adminToken
    $set1 = Invoke-Api 'GET' 'SurveySetting/Get' $null $adminToken
    $rows1 = Get-SqlValue "SELECT CONCAT(COUNT(*), ':', MAX(Isdefault), ':', MAX(Isevent)) FROM Survey.SurveySetting WHERE OrgId = $orgA"
    Add-Case 'E5-17' 'Survey Settings: without a row both kinds are enabled and nothing is written by the read; both or none refused; event surveys only saved (one row, 0 / 1)' '200 True/True rows 0; 400 Enable Exactly One Survey Type. x2; 200 Updated Successfully.; False/True; 1:0:1' "$($set0.Status) $($set0.Data.isDefaultEnabled)/$($set0.Data.isEventEnabled) rows $rows0; $($setBoth.Status) $($setBoth.Errors -join '/') $($setNone.Status); $($setEvent.Status) $($setEvent.Message); $($set1.Data.isDefaultEnabled)/$($set1.Data.isEventEnabled); $rows1" ($set0.Status -eq 200 -and $set0.Data.isDefaultEnabled -eq $true -and $set0.Data.isEventEnabled -eq $true -and $rows0 -eq '0' -and $setBoth.Status -eq 400 -and $setBoth.Errors -contains 'Enable Exactly One Survey Type.' -and $setNone.Status -eq 400 -and $setEvent.Status -eq 200 -and $setEvent.Message -eq 'Updated Successfully.' -and $set1.Data.isDefaultEnabled -eq $false -and $set1.Data.isEventEnabled -eq $true -and $rows1 -eq '1:0:1')
    #endregion

    #region Slice B: answering
    $switch = Invoke-Api 'PUT' 'EventSetting/SaveSettings' @{ settings = @(@{ eventId = $e1; isShowRaised = $true; isEventSurvey = $true }, @{ eventId = $e2; isShowRaised = $true; isEventSurvey = $false }) } $adminToken
    $offer = Invoke-Api 'GET' "SurveyAnswer/GetForEvent?eventId=$e1" $null $donorToken
    $offerDefault = Invoke-Api 'GET' "SurveyAnswer/GetForEvent?eventId=$e2" $null $donorToken
    $offerB = Invoke-Api 'GET' "SurveyAnswer/GetForEvent?eventId=$e1" $null $donor3Token
    $offerDel = Invoke-Api 'GET' "SurveyAnswer/GetForEvent?eventId=$eDel" $null $donorToken
    $oqs = @($offer.Data.questions)
    Add-Case 'E5-18' 'Survey of an event: the Event Survey switch of the Active event offers its survey (3 questions with options); the Completed event (Default switch) offers nothing while the default survey is disabled for the organisation; a donor of B and a deleted event refused' "200 survey $s1 3 questions; 200 null; 404; 404" "switch $($switch.Status); $($offer.Status) survey $($offer.Data.surveyId) $($oqs.Count) questions; $($offerDefault.Status) $(if ($null -eq $offerDefault.Data) { 'null' } else { 'survey' }); $($offerB.Status); $($offerDel.Status)" ($switch.Status -eq 200 -and $offer.Status -eq 200 -and [int]$offer.Data.surveyId -eq $s1 -and $oqs.Count -eq 3 -and $null -eq $offerDefault.Data -and $offerDefault.Status -eq 200 -and $offerB.Status -eq 404 -and $offerDel.Status -eq 404)

    $optFair = [int](@($oqs[0].options | Where-Object { $_.optionText -eq 'Fair' })[0].optionId)
    $optGood = [int](@($oqs[0].options | Where-Object { $_.optionText -eq 'Good' })[0].optionId)
    $optMon = [int](@($oqs[1].options | Where-Object { $_.optionText -eq 'Mon' })[0].optionId)
    $optFri = [int](@($oqs[1].options | Where-Object { $_.optionText -eq 'Fri' })[0].optionId)
    $qNew = [int]$oqs[2].questionId
    $two = Invoke-Api 'POST' 'SurveyAnswer/Save' ([ordered]@{ surveyId = $s1; eventId = $e1; answers = @(@{ questionId = $qSingle; optionIds = @($optFair, $optGood) }) }) $donor2Token
    $foreign = Invoke-Api 'POST' 'SurveyAnswer/Save' ([ordered]@{ surveyId = $s1; eventId = $e1; answers = @(@{ questionId = $qSingle; optionIds = @($optMon) }) }) $donor2Token
    $textOpt = Invoke-Api 'POST' 'SurveyAnswer/Save' ([ordered]@{ surveyId = $s1; eventId = $e1; answers = @(@{ questionId = $qSingle; answerText = 'Fair' }) }) $donor2Token
    $wrongSurvey = Invoke-Api 'POST' 'SurveyAnswer/Save' ([ordered]@{ surveyId = $defaultId; eventId = $e1; answers = @(@{ questionId = $qSingle; optionIds = @($optFair) }) }) $donor2Token
    $none = Invoke-Api 'POST' 'SurveyAnswer/Save' ([ordered]@{ surveyId = $s1; eventId = $e1; answers = @() }) $donor2Token
    $longText = Invoke-Api 'POST' 'SurveyAnswer/Save' ([ordered]@{ surveyId = $s1; eventId = $e1; answers = @(@{ questionId = $qNew; answerText = ('a' * 101) }) }) $donor2Token
    Add-Case 'E5-19' 'Answer refusals: two options on a Single Choice; an option of another question; a text on a Single Choice; a survey not offered for the event; no answer; a text of 101 characters (nothing saved)' '422 Select One Option.; 404; 422 The Answers Do Not Match The Questions.; 404; 400 Answer At Least One Question.; 400 Answer Must Be At Most 100 Characters.' "$($two.Status) $($two.Message); $($foreign.Status); $($textOpt.Status) $($textOpt.Message); $($wrongSurvey.Status); $($none.Status) $($none.Errors -join '/'); $($longText.Status) $($longText.Errors -join '/')" ($two.Status -eq 422 -and $two.Message -eq 'Select One Option.' -and $foreign.Status -eq 404 -and $textOpt.Status -eq 422 -and $textOpt.Message -eq 'The Answers Do Not Match The Questions.' -and $wrongSurvey.Status -eq 404 -and $none.Status -eq 400 -and $none.Errors -contains 'Answer At Least One Question.' -and $longText.Status -eq 400 -and $longText.Errors -contains 'Answer Must Be At Most 100 Characters.')

    $save = Invoke-Api 'POST' 'SurveyAnswer/Save' ([ordered]@{ surveyId = $s1; eventId = $e1; answers = @(@{ questionId = $qSingle; optionIds = @($optFair) }, @{ questionId = $qMulti; optionIds = @($optMon, $optFri) }, @{ questionId = $qNew; answerText = ' Lovely day ' }) }) $donorToken
    $again = Invoke-Api 'POST' 'SurveyAnswer/Save' ([ordered]@{ surveyId = $s1; eventId = $e1; answers = @(@{ questionId = $qNew; answerText = 'Again' }) }) $donorToken
    $stored = Get-SqlValue "SELECT CONCAT(COUNT(DISTINCT a.AnswerId), ':', COUNT(x.OptionId), ':', MAX(CASE WHEN a.QuestionId = $qNew THEN a.Answer END), ':', COUNT(DISTINCT CASE WHEN a.QuestionId <> $qNew AND a.Answer = '' THEN a.AnswerId END)) FROM Survey.DonorAnsweredDetails AS a LEFT JOIN Donor.SurveyAnswerOption AS x ON x.AnswerId = a.AnswerId WHERE a.DonorId = $donorId AND a.EventId = $e1"
    $offerAfter = Invoke-Api 'GET' "SurveyAnswer/GetForEvent?eventId=$e1" $null $donorToken
    Add-Case 'E5-20' 'Answer: a donor answers the three questions (one row per question; choice answers by option id with '''' in the legacy text column; the text trimmed); a second save refused (one response per donor, survey and event); the survey is no longer offered to him' "201 Saved Successfully.; 409 You Have Already Answered This Survey.; 3:3:Lovely day:2; 200 null" "$($save.Status) $($save.Message); $($again.Status) $($again.Message); $stored; $($offerAfter.Status) $(if ($null -eq $offerAfter.Data) { 'null' } else { 'survey' })" ($save.Status -eq 201 -and $save.Message -eq 'Saved Successfully.' -and $again.Status -eq 409 -and $again.Message -eq 'You Have Already Answered This Survey.' -and $stored -eq '3:3:Lovely day:2' -and $offerAfter.Status -eq 200 -and $null -eq $offerAfter.Data)

    $mineS = Invoke-Api 'GET' 'SurveyAnswer/GetMine' $null $donorToken
    $mineRow = @($mineS.Data.items | Where-Object { [int]$_.surveyId -eq $s1 })[0]
    $answers = Invoke-Api 'GET' "SurveyAnswer/GetMyAnswers?surveyId=$s1&eventId=$e1" $null $donorToken
    $multiAnswer = @($answers.Data.answers | Where-Object { [int]$_.questionId -eq $qMulti })[0]
    $textAnswer = @($answers.Data.answers | Where-Object { [int]$_.questionId -eq $qNew })[0]
    $answers2 = Invoke-Api 'GET' "SurveyAnswer/GetMyAnswers?surveyId=$s1&eventId=$e1" $null $donor2Token
    Add-Case 'E5-21' 'Donor Survey page: the answered survey with its event and image flag; the read-only answers by option id and the text; another donor without answers refused' "200 E2E Active $tag image True; 200 [$optMon,$optFri] Lovely day; 404" "$($mineS.Status) $($mineRow.eventName) image $($mineRow.hasImage); $($answers.Status) [$((@($multiAnswer.optionIds) | Sort-Object) -join ',')] $($textAnswer.answerText); $($answers2.Status)" ($mineS.Status -eq 200 -and $mineRow.eventName -eq "E2E Active $tag" -and $mineRow.hasImage -eq $true -and $answers.Status -eq 200 -and ((@($multiAnswer.optionIds) | Sort-Object) -join ',') -eq ((@($optMon, $optFri) | Sort-Object) -join ',') -and $textAnswer.answerText -eq 'Lovely day' -and $answers2.Status -eq 404)

    $version = Invoke-Api 'PUT' 'Survey/Update' ([ordered]@{ surveyId = $s1; surveyTitle = "E2E Survey Renamed $tag"; questions = @([ordered]@{ questionId = $qSingle; questionText = 'How was the hall?'; questionType = 2; options = (Opt 'Good', 'Fair', 'Poor') }, [ordered]@{ questionId = $qMulti; questionText = 'Which days suit you?'; questionType = 3; options = (Opt 'Mon', 'Wed', 'Fri') }) }) $adminToken
    $vById = Invoke-Api 'GET' "Survey/GetById?surveyId=$s1" $null $adminToken
    $vqs = @($vById.Data.questions)
    $oldState = Get-SqlValue "SELECT CONCAT(ISNULL(CAST(IsDeleted AS int), 0), ':', (SELECT CONCAT(ISNULL(CAST(IsDeleted AS int), 0), '') FROM Survey.QuestionDetails WHERE QuestionId = $qNew)) FROM Survey.QuestionDetails WHERE QuestionId = $qSingle"
    $vAnswers = Invoke-Api 'GET' "SurveyAnswer/GetMyAnswers?surveyId=$s1&eventId=$e1" $null $donorToken
    $removed = @($vAnswers.Data.questions | Where-Object { $_.isRemoved -eq $true } | ForEach-Object { [int]$_.questionId } | Sort-Object)
    $delAnswered = Invoke-Api 'DELETE' "Survey/Delete?surveyId=$s1" $null $adminToken
    $listAnswered = Invoke-Api 'GET' "Survey/GetList?search=$([uri]::EscapeDataString("E2E Survey Renamed $tag"))" $null $adminToken
    Add-Case 'E5-22' 'Editing an answered survey: the changed answered Single Choice becomes a new question (the old one kept, soft-deleted) and the removed answered Textbox is soft-deleted; the donor''s answers show both as removed; Delete refused (Surveys Once Responded Cannot Be Deleted.); the list shows 1 respondent and no Delete' "200; 2 questions, new id; 1:1; removed [$qSingle,$qNew]; 409 Surveys Once Responded Cannot Be Deleted.; 1 canDelete False" "$($version.Status); $($vqs.Count) questions, new id $([int]$vqs[0].questionId -ne $qSingle); $oldState; removed [$($removed -join ',')]; $($delAnswered.Status) $($delAnswered.Message); $(@($listAnswered.Data.items)[0].answeredCount) canDelete $(@($listAnswered.Data.items)[0].canDelete)" ($version.Status -eq 200 -and $vqs.Count -eq 2 -and [int]$vqs[0].questionId -ne $qSingle -and [int]$vqs[1].questionId -eq $qMulti -and $oldState -eq '1:1' -and ($removed -join ',') -eq ((@($qSingle, $qNew) | Sort-Object) -join ',') -and $delAnswered.Status -eq 409 -and $delAnswered.Message -eq 'Surveys Once Responded Cannot Be Deleted.' -and [int]@($listAnswered.Data.items)[0].answeredCount -eq 1 -and @($listAnswered.Data.items)[0].canDelete -eq $false)

    $setDefault = Invoke-Api 'PUT' 'SurveySetting/Save' @{ isDefaultEnabled = $true; isEventEnabled = $false } $adminToken
    $offerD = Invoke-Api 'GET' "SurveyAnswer/GetForEvent?eventId=$e2" $null $donorToken
    $offerE = Invoke-Api 'GET' "SurveyAnswer/GetForEvent?eventId=$e1" $null $donor2Token
    $dq = @($offerD.Data.questions)
    $dqText = @($dq | Where-Object { [int]$_.questionType -eq 1 })[0]
    $saveD = Invoke-Api 'POST' 'SurveyAnswer/Save' ([ordered]@{ surveyId = $defaultId; eventId = $e2; answers = @(@{ questionId = [int]$dqText.questionId; answerText = 'Fine' }) }) $donorToken
    $defaultTab = Invoke-Api 'GET' 'Survey/GetDefaultSurveyEvents' $null $adminToken
    $tabRow = @($defaultTab.Data.items | Where-Object { [int]$_.eventId -eq $e2 })[0]
    $defaultTabB = Invoke-Api 'GET' 'Survey/GetDefaultSurveyEvents' $null $adminBToken
    Add-Case 'E5-23' 'Default survey: with the default survey enabled (event surveys disabled) the Completed event (Default switch) offers the default survey and the Active event (Event switch) offers nothing; the donor answers it; the Admin''s Default Survey tab lists the event with 1 respondent; Admin B sees none of it' "200 Updated Successfully.; 200 survey $defaultId; 200 null; 201; 200 E2E Completed $tag 1; 0" "$($setDefault.Status) $($setDefault.Message); $($offerD.Status) survey $($offerD.Data.surveyId); $($offerE.Status) $(if ($null -eq $offerE.Data) { 'null' } else { 'survey' }); $($saveD.Status); $($defaultTab.Status) $($tabRow.eventName) $($tabRow.respondentCount); $(@($defaultTabB.Data.items | Where-Object { [int]$_.eventId -eq $e2 }).Count)" ($setDefault.Status -eq 200 -and $offerD.Status -eq 200 -and [int]$offerD.Data.surveyId -eq $defaultId -and $offerE.Status -eq 200 -and $null -eq $offerE.Data -and $saveD.Status -eq 201 -and $defaultTab.Status -eq 200 -and $tabRow.eventName -eq "E2E Completed $tag" -and [int]$tabRow.respondentCount -eq 1 -and @($defaultTabB.Data.items | Where-Object { [int]$_.eventId -eq $e2 }).Count -eq 0)

    $s2 = [int](Invoke-Api 'POST' 'Survey/Create' ([ordered]@{ eventId = $e2; surveyTitle = "E2E Second $tag"; questions = @([ordered]@{ questionId = 0; questionText = 'Q'; questionType = 1; options = @() }) }) $adminToken).Data.surveyId
    $delB = Invoke-Api 'DELETE' "Survey/Delete?surveyId=$s2" $null $adminBToken
    $del = Invoke-Api 'DELETE' "Survey/Delete?surveyId=$s2" $null $adminToken
    $delAgain = Invoke-Api 'DELETE' "Survey/Delete?surveyId=$s2" $null $adminToken
    $softDeleted = Get-SqlValue "SELECT CONCAT(CAST(IsDeleted AS int), '') FROM Survey.SurveyDetails WHERE SurveyId = $s2"
    $pickerBack = Invoke-Api 'GET' 'Survey/GetEventPicker' $null $adminToken
    Add-Case 'E5-24' 'Delete a survey without answers: Admin B refused; the Admin deletes it (soft: IsDeleted 1); a second delete refused; the event is back in the picker' "404; 200 Deleted Successfully.; 404; 1; picker has $e2" "$($delB.Status); $($del.Status) $($del.Message); $($delAgain.Status); $softDeleted; picker [$((Ids $pickerBack.Data 'eventId') -join ',')]" ($s2 -gt 0 -and $delB.Status -eq 404 -and $del.Status -eq 200 -and $del.Message -eq 'Deleted Successfully.' -and $delAgain.Status -eq 404 -and $softDeleted -eq '1' -and (Ids $pickerBack.Data 'eventId') -contains $e2)
    #endregion

    #region Slice C: reports
    $a = Invoke-Api 'GET' 'SurveyReport/GetSurveys' $null ''
    $b = Invoke-Api 'GET' 'SurveyReport/GetSurveys' $null $donorToken
    $c = Invoke-Api 'POST' 'SurveyShare/Share' @{ surveyId = $s1; donorIds = @($donor2Id) } $donorToken
    $d = Invoke-Api 'POST' 'SurveyShare/Open' @{ token = 'abc' } $adminToken
    $e = Invoke-Api 'POST' 'SurveyShare/Resolve' @{ token = '' } ''
    $f = Get-File "SurveyReport/Export?surveyId=$s1" $donorToken
    Add-Case 'E5-30' 'Report and share refusals: the picker without a token and as a Donor; a share as a Donor; an open as an Admin; an empty token (the generic text); the export as a Donor' '401; 403; 403; 403; 400 This Link Is Not Valid Or Has Expired.; 403' "$($a.Status); $($b.Status); $($c.Status); $($d.Status); $($e.Status) $($e.Errors -join '/'); $($f.Status)" ($a.Status -eq 401 -and $b.Status -eq 403 -and $c.Status -eq 403 -and $d.Status -eq 403 -and $e.Status -eq 400 -and $e.Errors -contains 'This Link Is Not Valid Or Has Expired.' -and $f.Status -eq 403)

    $pickA = Invoke-Api 'GET' 'SurveyReport/GetSurveys' $null $adminToken
    $pickSa = Invoke-Api 'GET' 'SurveyReport/GetSurveys' $null $saToken
    $pickB = Invoke-Api 'GET' 'SurveyReport/GetSurveys' $null $adminBToken
    $pickAIds = Ids $pickA.Data 'surveyId'
    Add-Case 'E5-31' 'Report picker: the Admin gets his event survey and the default survey (it has answers for his events); the SuperAdmin the default survey only; Admin B neither' "200 has $s1 and $defaultId; [$defaultId]; none" "$($pickA.Status) [$($pickAIds -join ',')]; [$((Ids $pickSa.Data 'surveyId') -join ',')]; B has $s1 $((Ids $pickB.Data 'surveyId') -contains $s1) default $((Ids $pickB.Data 'surveyId') -contains $defaultId)" ($pickA.Status -eq 200 -and $pickAIds -contains $s1 -and $pickAIds -contains $defaultId -and ((Ids $pickSa.Data 'surveyId') -join ',') -eq "$defaultId" -and -not ((Ids $pickB.Data 'surveyId') -contains $s1) -and -not ((Ids $pickB.Data 'surveyId') -contains $defaultId))

    $sum = Invoke-Api 'GET' "SurveyReport/GetSummary?surveyId=$s1" $null $adminToken
    $multi = @($sum.Data.questions | Where-Object { [int]$_.questionId -eq $qMulti })[0]
    $mon = @($multi.options | Where-Object { [int]$_.optionId -eq $optMon })[0]
    $wed = @($multi.options | Where-Object { $_.optionText -eq 'Wed' })[0]
    $oldSingle = @($sum.Data.questions | Where-Object { [int]$_.questionId -eq $qSingle })[0]
    $sumB = Invoke-Api 'GET' "SurveyReport/GetSummary?surveyId=$s1" $null $adminBToken
    $sumSa = Invoke-Api 'GET' "SurveyReport/GetSummary?surveyId=$s1" $null $saToken
    $sumQ = Invoke-Api 'GET' "SurveyReport/GetSummary?surveyId=$s1&questionId=$qMulti" $null $adminToken
    Add-Case 'E5-32' 'Summary: 4 questions (2 live, 2 removed with answers, marked); the Multiple Choice answered by 1 with Mon 1 (100.00 %) and Wed 0; the removed Single Choice kept with its answer; the event filter list; the question filter; Admin B and the SuperAdmin refused (404)' "200 4 questions; multi 1 Mon 1 100 Wed 0; removed single 1 isRemoved True; events [$e1]; 1 question; 404; 404" "$($sum.Status) $(@($sum.Data.questions).Count) questions; multi $($multi.answeredCount) Mon $($mon.answeredCount) $($mon.percentage) Wed $($wed.answeredCount); removed single $($oldSingle.answeredCount) isRemoved $($oldSingle.isRemoved); events [$((Ids $sum.Data.events 'eventId') -join ',')]; $(@($sumQ.Data.questions).Count) question; $($sumB.Status); $($sumSa.Status)" ($sum.Status -eq 200 -and @($sum.Data.questions).Count -eq 4 -and [int]$multi.answeredCount -eq 1 -and [int]$mon.answeredCount -eq 1 -and [decimal]$mon.percentage -eq 100 -and [int]$wed.answeredCount -eq 0 -and [int]$oldSingle.answeredCount -eq 1 -and $oldSingle.isRemoved -eq $true -and ((Ids $sum.Data.events 'eventId') -join ',') -eq "$e1" -and @($sumQ.Data.questions).Count -eq 1 -and $sumB.Status -eq 404 -and $sumSa.Status -eq 404)

    $rMon = Invoke-Api 'GET' "SurveyReport/GetRespondents?surveyId=$s1&questionId=$qMulti&optionId=$optMon" $null $adminToken
    $rWed = Invoke-Api 'GET' "SurveyReport/GetRespondents?surveyId=$s1&questionId=$qMulti&optionId=$([int]$wed.optionId)" $null $adminToken
    $rBad = Invoke-Api 'GET' "SurveyReport/GetRespondents?surveyId=$s1&optionId=$optMon" $null $adminToken
    $rB = Invoke-Api 'GET' "SurveyReport/GetRespondents?surveyId=$s1" $null $adminBToken
    $resp = @($rMon.Data.items)[0]
    $respMulti = @($resp.answers | Where-Object { [int]$_.questionId -eq $qMulti })[0]
    Add-Case 'E5-33' 'Respondents: the donor who chose Mon (with his answers by option id); nobody chose Wed; an option without its question refused; Admin B refused' "200 1 E2E Donor E2E Active $tag [$optMon,$optFri]; 0; 400 Select A Question Before An Option.; 404" "$($rMon.Status) $($rMon.Data.totalCount) $($resp.donorName) $($resp.eventName) [$((@($respMulti.optionIds) | Sort-Object) -join ',')]; $($rWed.Data.totalCount); $($rBad.Status) $($rBad.Errors -join '/'); $($rB.Status)" ($rMon.Status -eq 200 -and [int]$rMon.Data.totalCount -eq 1 -and $resp.donorName -eq 'E2E Donor' -and $resp.eventName -eq "E2E Active $tag" -and ((@($respMulti.optionIds) | Sort-Object) -join ',') -eq ((@($optMon, $optFri) | Sort-Object) -join ',') -and [int]$rWed.Data.totalCount -eq 0 -and $rBad.Status -eq 400 -and $rBad.Errors -contains 'Select A Question Before An Option.' -and $rB.Status -eq 404)

    $dA = Invoke-Api 'GET' "SurveyReport/GetRespondents?surveyId=$defaultId" $null $adminToken
    $dSa = Invoke-Api 'GET' "SurveyReport/GetRespondents?surveyId=$defaultId&pageSize=100" $null $saToken
    $dSaE2 = @($dSa.Data.items | Where-Object { [int]$_.eventId -eq $e2 }).Count
    Add-Case 'E5-34' 'Default survey report: the Admin sees only the answers for his own events (1 respondent: the donor at the Completed event); the SuperAdmin sees every event (the legacy answers too)' "200 1 (event $e2); SuperAdmin total > 1 with the test row" "$($dA.Status) $($dA.Data.totalCount) (event $(@($dA.Data.items)[0].eventId)); SuperAdmin total $($dSa.Data.totalCount) test row $dSaE2" ($dA.Status -eq 200 -and [int]$dA.Data.totalCount -eq 1 -and [int]@($dA.Data.items)[0].eventId -eq $e2 -and [int]$dSa.Data.totalCount -gt 1 -and $dSaE2 -eq 1)

    $x = Get-File "SurveyReport/Export?surveyId=$s1" $adminToken
    $xB = Get-File "SurveyReport/Export?surveyId=$s1" $adminBToken
    $xSa = Get-File "SurveyReport/Export?surveyId=$defaultId" $saToken
    Add-Case 'E5-35' 'Excel export: the Admin''s survey as an .xlsx workbook (a zip package); Admin B refused; the SuperAdmin''s default survey' '200 xlsx PK; 404; 200 PK' "$($x.Status) $($x.Type) $($x.Head); $($xB.Status); $($xSa.Status) $($xSa.Head)" ($x.Status -eq 200 -and $x.Type -eq 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet' -and $x.Head -eq 'PK' -and $x.Length -gt 100 -and $xB.Status -eq 404 -and $xSa.Status -eq 200 -and $xSa.Head -eq 'PK')
    #endregion

    #region Slice C: sharing
    $pd = Invoke-Api 'GET' "SurveyShare/GetDonors?surveyId=$s1&pageSize=100" $null $adminToken
    $pg = Invoke-Api 'GET' "SurveyShare/GetGroups?surveyId=$s1&pageSize=100" $null $adminToken
    $pdB = Invoke-Api 'GET' "SurveyShare/GetDonors?surveyId=$s1" $null $adminBToken
    $pdIds = Ids $pd.Data.items 'donorId'
    Add-Case 'E5-36' 'Send Survey pickers: the Donor members of the organisation (donors 1 and 2, not the Admin, the SuperAdmin or donor 3 of B); the group of A; Admin B gets nothing for a survey of A' "200 [$donorId,$donor2Id]; [$groupA]; 0" "$($pd.Status) [$(($pdIds | Sort-Object) -join ',')]; [$((Ids $pg.Data.items 'groupId') -join ',')]; $($pdB.Data.totalCount)" ($pd.Status -eq 200 -and (($pdIds | Sort-Object) -join ',') -eq ((@($donorId, $donor2Id) | Sort-Object) -join ',') -and ((Ids $pg.Data.items 'groupId') -join ',') -eq "$groupA" -and [int]$pdB.Data.totalCount -eq 0)

    $shB = Invoke-Api 'POST' 'SurveyShare/Share' @{ surveyId = $s1; donorIds = @($donor2Id) } $adminBToken
    $sh3 = Invoke-Api 'POST' 'SurveyShare/Share' @{ surveyId = $s1; donorIds = @($donor3Id) } $adminToken
    $shNone = Invoke-Api 'POST' 'SurveyShare/Share' @{ surveyId = $s1; donorIds = @(); groupIds = @() } $adminToken
    $sh = Invoke-Api 'POST' 'SurveyShare/Share' @{ surveyId = $s1; donorIds = @($donor2Id); groupIds = @($groupA) } $adminToken
    $rows = Get-SqlValue "SELECT CONCAT((SELECT COUNT(*) FROM Survey.DonorSurveySharedDetails WHERE SurveyId = $s1), ':', (SELECT COUNT(*) FROM Survey.GroupSurveySharedDetails WHERE SurveyId = $s1), ':', (SELECT COUNT(*) FROM Donor.SurveyShareLink WHERE SurveyId = $s1 AND DonorId = $donor2Id AND DATALENGTH(TokenHash) = 32))"
    $again = Invoke-Api 'POST' 'SurveyShare/Share' @{ surveyId = $s1; groupIds = @($groupA) } $adminToken
    $pd2 = Invoke-Api 'GET' "SurveyShare/GetDonors?surveyId=$s1&pageSize=100" $null $adminToken
    $pg2 = Invoke-Api 'GET' "SurveyShare/GetGroups?surveyId=$s1&pageSize=100" $null $adminToken
    Add-Case 'E5-37' 'Send Survey: Admin B refused; a donor of B refused (nothing saved); no recipient refused; donor 2 and the group of A (donor 2 is its only member, so one link) shared with mail off; the same group again: already shared; the pickers no longer offer donor 2 or the group' "404; 404; 400 Select At Least One Donor Or Group.; 201 Survey Shared. Mail Is Off, So No Email Was Sent. 1; 1:1:1; 200 This Survey Is Already Shared With The Selected Donors.; donor 2 gone; 0 groups" "$($shB.Status); $($sh3.Status); $($shNone.Status) $($shNone.Errors -join '/'); $($sh.Status) $($sh.Message) $($sh.Data.recipientCount); $rows; $($again.Status) $($again.Message); donor 2 gone $(-not ((Ids $pd2.Data.items 'donorId') -contains $donor2Id)); $($pg2.Data.totalCount) groups" ($shB.Status -eq 404 -and $sh3.Status -eq 404 -and $shNone.Status -eq 400 -and $shNone.Errors -contains 'Select At Least One Donor Or Group.' -and $sh.Status -eq 201 -and $sh.Message -eq 'Survey Shared. Mail Is Off, So No Email Was Sent.' -and [int]$sh.Data.recipientCount -eq 1 -and $rows -eq '1:1:1' -and $again.Status -eq 200 -and $again.Message -eq 'This Survey Is Already Shared With The Selected Donors.' -and -not ((Ids $pd2.Data.items 'donorId') -contains $donor2Id) -and [int]$pg2.Data.totalCount -eq 0)

    # The token of donor 2's link is not known to anyone (mail is off): give the stored link a known token by storing that token's hash.
    $bytes = New-Object byte[] 32; [System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
    $token = [Convert]::ToBase64String($bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_')
    $sha = [System.Security.Cryptography.SHA256]::Create()
    $hash = -join ($sha.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($token)) | ForEach-Object { $_.ToString('x2') })
    [void](Invoke-Sql "UPDATE Donor.SurveyShareLink SET TokenHash = CONVERT(binary(32), '$hash', 2) WHERE SurveyId = $s1 AND DonorId = $donor2Id")
    $res = Invoke-Api 'POST' 'SurveyShare/Resolve' @{ token = $token } ''
    $resBad = Invoke-Api 'POST' 'SurveyShare/Resolve' @{ token = ($token.Substring(1) + 'A') } ''
    $openOther = Invoke-Api 'POST' 'SurveyShare/Open' @{ token = $token } $donorToken
    $open = Invoke-Api 'POST' 'SurveyShare/Open' @{ token = $token } $donor2Token
    $isRead = Get-SqlValue "SELECT CONCAT(CAST(IsRead AS int), '') FROM Survey.DonorSurveySharedDetails WHERE SurveyId = $s1 AND DonorId = $donor2Id"
    $leak = ($res.Raw -match 'surveyId|eventId|donorId') -or ($resBad.Raw -match [regex]::Escape($token))
    Add-Case 'E5-38' 'Survey link: the anonymous resolve answers only the survey title and the organisation name; an unknown token answers the generic text; another donor cannot open it; the recipient opens it (survey and event, the share marked read)' "200 E2E Survey Renamed $tag / E2E Org A $tag leak False; 404 This Link Is Not Valid Or Has Expired.; 404; 200 $s1/$e1; read 1" "$($res.Status) $($res.Data.surveyTitle) / $($res.Data.organizationName) leak $leak; $($resBad.Status) $($resBad.Message); $($openOther.Status); $($open.Status) $($open.Data.surveyId)/$($open.Data.eventId); read $isRead" ($res.Status -eq 200 -and $res.Data.surveyTitle -eq "E2E Survey Renamed $tag" -and $res.Data.organizationName -eq "E2E Org A $tag" -and -not $leak -and $resBad.Status -eq 404 -and $resBad.Message -eq 'This Link Is Not Valid Or Has Expired.' -and $openOther.Status -eq 404 -and $open.Status -eq 200 -and [int]$open.Data.surveyId -eq $s1 -and [int]$open.Data.eventId -eq $e1 -and $isRead -eq '1')

    $live = Invoke-Api 'GET' "Survey/GetById?surveyId=$s1" $null $adminToken
    $liveSingle = @($live.Data.questions)[0]
    $notOffered = Invoke-Api 'GET' "SurveyAnswer/GetForEvent?eventId=$e1" $null $donor2Token
    $shared = Invoke-Api 'POST' 'SurveyAnswer/Save' ([ordered]@{ surveyId = $s1; eventId = $e1; answers = @(@{ questionId = [int]$liveSingle.questionId; optionIds = @([int]@($liveSingle.options)[0].optionId) }) }) $donor2Token
    $notShared = Invoke-Api 'POST' 'SurveyAnswer/Save' ([ordered]@{ surveyId = $s1; eventId = $e1; answers = @(@{ questionId = [int]$liveSingle.questionId; optionIds = @([int]@($liveSingle.options)[0].optionId) }) }) $donor3Token
    Add-Case 'E5-39' 'Answering a shared survey: with event surveys disabled the event offers nothing to donor 2, but the survey shared with him can be answered for its event; a donor it was not shared with is refused' "200 null; 201 Saved Successfully.; 404" "$($notOffered.Status) $(if ($null -eq $notOffered.Data) { 'null' } else { 'survey' }); $($shared.Status) $($shared.Message); $($notShared.Status)" ($notOffered.Status -eq 200 -and $null -eq $notOffered.Data -and $shared.Status -eq 201 -and $shared.Message -eq 'Saved Successfully.' -and $notShared.Status -eq 404)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @Orgs TABLE (OrganizationId int PRIMARY KEY);
INSERT INTO @Orgs SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org % $tag';
DECLARE @Users TABLE (UserId int PRIMARY KEY);
INSERT INTO @Users SELECT UserId FROM dbo.UserDetails WHERE Email LIKE '$tag.%$domain';
DECLARE @Events TABLE (EventId int PRIMARY KEY);
INSERT INTO @Events SELECT EventId FROM Donor.Event WHERE OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM Donor.Feedback WHERE DonorId IN (SELECT UserId FROM @Users) OR OrgId IN (SELECT OrganizationId FROM @Orgs);
DECLARE @Surveys TABLE (SurveyId int PRIMARY KEY);
INSERT INTO @Surveys SELECT SurveyId FROM Survey.SurveyDetails WHERE OrgId IN (SELECT OrganizationId FROM @Orgs) AND EMSEventId IS NULL;
DECLARE @Answers TABLE (AnswerId int PRIMARY KEY);
INSERT INTO @Answers SELECT a.AnswerId FROM Survey.DonorAnsweredDetails AS a WHERE a.DonorId IN (SELECT UserId FROM @Users) AND a.EMSEventId IS NULL AND a.ParticipantId IS NULL
 UNION SELECT a.AnswerId FROM Survey.DonorAnsweredDetails AS a INNER JOIN Survey.QuestionDetails AS q ON q.QuestionId = a.QuestionId WHERE q.SurveyId IN (SELECT SurveyId FROM @Surveys);
DELETE FROM Donor.SurveyAnswerOption WHERE AnswerId IN (SELECT AnswerId FROM @Answers);
DELETE FROM Survey.DonorAnsweredDetails WHERE AnswerId IN (SELECT AnswerId FROM @Answers);
DELETE FROM Donor.SurveyShareLink WHERE SurveyId IN (SELECT SurveyId FROM @Surveys) OR DonorId IN (SELECT UserId FROM @Users);
DELETE FROM Survey.DonorSurveySharedDetails WHERE SurveyId IN (SELECT SurveyId FROM @Surveys) OR DonorId IN (SELECT UserId FROM @Users);
DELETE FROM Survey.GroupSurveySharedDetails WHERE SurveyId IN (SELECT SurveyId FROM @Surveys) OR GroupId IN (SELECT GroupId FROM Donor.GroupsDetails WHERE OrgId IN (SELECT OrganizationId FROM @Orgs));
DELETE o FROM Donor.SurveyOption AS o INNER JOIN Survey.QuestionDetails AS q ON q.QuestionId = o.QuestionId WHERE q.SurveyId IN (SELECT SurveyId FROM @Surveys);
DELETE FROM Survey.QuestionDetails WHERE SurveyId IN (SELECT SurveyId FROM @Surveys);
DELETE FROM Survey.SurveyDetails WHERE SurveyId IN (SELECT SurveyId FROM @Surveys);
DELETE FROM Survey.SurveySetting WHERE OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM Donor.EventFundRaisingStatus WHERE EventId IN (SELECT EventId FROM @Events);
DELETE FROM Donor.PaymentCallback WHERE ProviderReference IN (SELECT ProviderReference FROM Donor.Donations WHERE DonorId IN (SELECT UserId FROM @Users) AND ProviderReference IS NOT NULL);
DELETE FROM Donor.Prayers WHERE DonorId IN (SELECT UserId FROM @Users);
DELETE FROM Donor.Donations WHERE DonorId IN (SELECT UserId FROM @Users);
DELETE gm FROM Donor.DonorGroupMembers AS gm INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId WHERE g.OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM Donor.GroupsDetails WHERE OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM Donor.EventImage WHERE EventId IN (SELECT EventId FROM @Events);
DELETE FROM Donor.EventItem WHERE EventId IN (SELECT EventId FROM @Events);
DELETE FROM Donor.Event WHERE EventId IN (SELECT EventId FROM @Events);
DELETE FROM Donor.Ref_DonorDetails WHERE DonorId IN (SELECT UserId FROM @Users) OR OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM dbo.UserDetails WHERE UserId IN (SELECT UserId FROM @Users);
DELETE FROM dbo.Organizations WHERE OrganizationId IN (SELECT OrganizationId FROM @Orgs);
COMMIT TRANSACTION;
SELECT CAST((SELECT COUNT(*) FROM Donor.Feedback WHERE DonorId IN (SELECT UserId FROM @Users)) + (SELECT COUNT(*) FROM Survey.SurveyDetails WHERE SurveyTitle LIKE 'E2E % $tag') + (SELECT COUNT(*) FROM Survey.DonorAnsweredDetails WHERE DonorId IN (SELECT UserId FROM @Users) AND EMSEventId IS NULL AND ParticipantId IS NULL) + (SELECT COUNT(*) FROM Survey.SurveySetting WHERE OrgId IN (SELECT OrganizationId FROM @Orgs)) +(SELECT COUNT(*) FROM Donor.Donations WHERE DonorId IN (SELECT UserId FROM @Users)) + (SELECT COUNT(*) FROM Donor.GroupsDetails WHERE GroupName LIKE 'E2E % $tag') + (SELECT COUNT(*) FROM Donor.Event WHERE EventName LIKE 'E2E % $tag') + (SELECT COUNT(*) FROM Donor.Ref_DonorDetails WHERE DonorId IN (SELECT UserId FROM @Users)) + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE '$tag.%$domain') + (SELECT COUNT(*) FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org % $tag') AS varchar(12));
"@
    $surveyIds = @(Invoke-Sql "SELECT SurveyId FROM Survey.SurveyDetails WHERE SurveyTitle LIKE 'E2E % $tag'" | Where-Object { $_ -match '^\s*\d+\s*$' } | ForEach-Object { [int]$_ })
    $left = Get-SqlValue $cleanup
    $imageFolder = Join-Path $docBase 'SurveyImage'
    foreach ($id in $surveyIds) { if (Test-Path $imageFolder) { Get-ChildItem $imageFolder -Filter "$($id)_*" | Remove-Item -Force } }
    $imagesLeft = if (Test-Path $imageFolder) { @($surveyIds | ForEach-Object { Get-ChildItem $imageFolder -Filter "$($_)_*" }).Count } else { 0 }
    $left = [string]([int]$left + $imagesLeft)
    $legacyAfter = Get-SqlValue $legacyQuery
    Add-Case 'E5-99' 'Cleanup: the test organisations, accounts, groups, events, feedback, surveys, answers, settings and shares are removed; the legacy rows (feedback, the Survey tables with their EMS rows) are unchanged' "0 rows left; legacy unchanged" "$left rows left; legacy $(if ($legacyAfter -eq $legacyChecksum) { 'unchanged' } else { "changed ($legacyChecksum -> $legacyAfter)" })" ($left -eq '0' -and $legacyAfter -eq $legacyChecksum)
    $env:SQLCMDPASSWORD = $null
    $http.Dispose()
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$results | Where-Object { $_.Status -eq 'Fail' } | Format-List Id, Case, Expected, Actual | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -eq 'Fail' }).Count
$notRun = @($results | Where-Object { $_.Status -eq 'Not Run' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed - $notRun)    Failed: $failed    Not Run: $notRun"
if ($failed -gt 0) { exit 1 }
