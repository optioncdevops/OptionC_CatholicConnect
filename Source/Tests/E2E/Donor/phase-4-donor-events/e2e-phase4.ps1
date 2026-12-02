# End-to-end checks of Donor phase 4 (slice A: donor event cards, event details, donor image read, Upcoming Events, Event Settings, the Admin
# event list extras; slice B: share links, e-mail and group shares, Resolve and Accept with the automatic join, the Group Details Shared Events,
# Invite Donors; slice C: Invited Tree and Giving Tree) against a running Donor API and the development database optionccom_ed.
# Usage (the API must be running in Development; direct: http://localhost:5086, through the gateway: http://localhost:5080/donor):
#   powershell -File e2e-phase4.ps1 [-BaseUrl http://localhost:5196]
# The instance runs the stub gateway (MattMoney__Enabled=false). Payment contract v3: each donor who gives first adds a stub card for the
# organisation (PaymentMethod/Add) and names it in Make Donation. The connection string (ConnectionStrings:ConnString) is read from the user-secrets of the Donor API project and kept in memory only; nothing
# secret is printed or written, and no share token or e-mail address of a share is printed. The script creates fictional organisations and
# accounts (e-mails ending @e2e.catholicconnect.local, organisation names 'E2E Org ... <tag>', random passwords encrypted with
# dbo.usp_Password_Encrypt), groups, events, images, settings rows, saved stub cards, donations, share links, referral rows and group shares of those
# organisations and accounts, and removes everything it created in the finally block. Legacy rows of the tables the phase writes
# (Donor.EventFundRaisingStatus, Donor.EventShareTreeView, Donor.EventsSharedViaGroup, Donor.Ref_DonorDetails, Donor.Donations) are only read:
# their checksum is compared before and after.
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
    if ($null -ne $body) { $json = $body | ConvertTo-Json -Compress -Depth 6 }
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
    return [pscustomobject]@{ Status = [int]$response.StatusCode; Data = $(if ($parsed) { $parsed.resultData } else { $null }) }
}

function Get-File([string]$path, [string]$token)
{
    $request = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Get, "$BaseUrl/api/v1/$path")
    if ($token) { $request.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
    $response = $http.SendAsync($request).GetAwaiter().GetResult()
    $bytes = $response.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult()
    $type = if ($response.Content.Headers.ContentType) { $response.Content.Headers.ContentType.MediaType } else { '' }
    return [pscustomobject]@{ Status = [int]$response.StatusCode; Length = $bytes.Length; Type = $type }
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

# Adds a stub card of the caller for the organisation (his first one there is Primary) and answers its id.
function Add-Card([int]$organizationId, [string]$token)
{
    $card = [ordered]@{ organizationId = $organizationId; methodType = 1; holderFirstName = 'Test'; holderLastName = 'Donor'; cardType = 4; cardNumber = '4111111111111111'; expirationMonth = 12; expirationYear = (Get-Date).Year + 3; cvv = '123' }
    return [int](Invoke-Api 'POST' 'PaymentMethod/Add' $card $token).Data.paymentMethodId
}
#endregion

$tag = "e2e$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$pass = @{ admin = New-Password; adminB = New-Password; donor = New-Password; donor2 = New-Password; donor3 = New-Password }
$mail = @{ admin = "$tag.admin$domain"; adminB = "$tag.adminb$domain"; donor = "$tag.donor$domain"; donor2 = "$tag.donor2$domain"; donor3 = "$tag.donor3$domain" }
$today = (Get-Date).Date
$day = { param([int]$offset) $today.AddDays($offset).ToString('yyyy-MM-dd') }
[byte[]]$png = 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52, 0x01, 0x02, 0x03
$legacyQuery = "SELECT CONCAT((SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(Id, OrgId, EventId, IsShow, IsEventSurvey))) FROM Donor.EventFundRaisingStatus), '|', (SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(SharedId, EventId, SharedBy, SharedTo, SharedThrough, SharedOn, HitOn, Level))) FROM Donor.EventShareTreeView), '|', (SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(SharedId, EventId, GroupId, SharedBy, SharedOn))) FROM Donor.EventsSharedViaGroup), '|', (SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(Ref_DonorId, DonorId, OrgId, Isaccepted, Issubscribed, IsDeleted, DMSRoleId, IsDMSAccess))) FROM Donor.Ref_DonorDetails), '|', (SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(DonationId, PaymentStatusId, Amount))) FROM Donor.Donations), '|', (SELECT COUNT(*) FROM Donor.PaymentMethod), '|', (SELECT COUNT(*) FROM Donor.PaymentOrganization), '|', (SELECT COUNT(*) FROM dbo.MattMoneyDetails))"
$legacyChecksum = Get-SqlValue $legacyQuery
$imageIds = New-Object System.Collections.Generic.List[object]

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
DECLARE @p1 varbinary(512), @p2 varbinary(512), @p3 varbinary(512), @p4 varbinary(512), @p5 varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.admin)', @PasswordEncrypted = @p1 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.adminB)', @PasswordEncrypted = @p2 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.donor)', @PasswordEncrypted = @p3 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.donor2)', @PasswordEncrypted = @p4 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.donor3)', @PasswordEncrypted = @p5 OUTPUT;
INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, CreatedDate, CreatedBy, DMSRoleId, IsDMSAccess, IsDeleted, IsLastInsertedRow, JoinedDate, PhoneNumber, Gender) VALUES
 (@A, 0, 'E2E', 'Admin',  '$($mail.admin)',  @p1, GETDATE(), 0, 2, 1, 0, 0, GETDATE(), '5550000002', 1),
 (@B, 0, 'E2E', 'AdminB', '$($mail.adminB)', @p2, GETDATE(), 0, 2, 1, 0, 0, GETDATE(), '5550000003', 1),
 (@A, 0, 'E2E', 'Donor',  '$($mail.donor)',  @p3, GETDATE(), 0, 3, 1, 0, 0, GETDATE(), '5550000004', 2),
 (@B, 0, 'E2E', 'Donor2', '$($mail.donor2)', @p4, GETDATE(), 0, 3, 1, 0, 0, GETDATE(), '5550000005', 2),
 (@B, 0, 'E2E', 'Donor3', '$($mail.donor3)', @p5, GETDATE(), 0, 3, 1, 0, 0, GETDATE(), '5550000006', 2);
DECLARE @Admin int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.admin)'), @Donor int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.donor)');
DECLARE @Donor2 int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.donor2)'), @Donor3 int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.donor3)');
INSERT INTO Donor.GroupsDetails (GroupName, CreatedBy, CreatedDate, OrgId, IsDeleted, IsFamilyGroup, IsOptionCGroup) VALUES ('E2E Family $tag', @Donor, GETDATE(), @A, 0, 1, 0), ('E2E Friends $tag', @Donor2, GETDATE(), @B, 0, 0, 0);
DECLARE @GA int = (SELECT GroupId FROM Donor.GroupsDetails WHERE GroupName = 'E2E Family $tag'), @GB int = (SELECT GroupId FROM Donor.GroupsDetails WHERE GroupName = 'E2E Friends $tag');
INSERT INTO Donor.DonorGroupMembers (GroupId, DonorId, IsGroupAdmin, StatusId, InvitedDate, AcceptedDate, IsDeleted, Email, InvitedBy, IsSuperAdmin, Issubscribed) VALUES
 (@GA, @Donor, 1, 2, GETDATE(), GETDATE(), 0, '$($mail.donor)', @Donor, 1, 1), (@GB, @Donor2, 1, 2, GETDATE(), GETDATE(), 0, '$($mail.donor2)', @Donor2, 1, 1);
COMMIT TRANSACTION;
SELECT CONCAT(@A, '|', @B, '|', @Admin, '|', @Donor, '|', @Donor2, '|', @Donor3, '|', @GA, '|', @GB);
"@
    $ids = (Get-SqlValue $setup).Split('|')
    $orgA = [int]$ids[0]; $orgB = [int]$ids[1]; $adminId = [int]$ids[2]; $donorId = [int]$ids[3]; $donor2Id = [int]$ids[4]; $donor3Id = [int]$ids[5]; $groupA = [int]$ids[6]; $groupB = [int]$ids[7]

    $adminToken = Get-Token $mail.admin $pass.admin
    $adminBToken = Get-Token $mail.adminB $pass.adminB
    $donorToken = Get-Token $mail.donor $pass.donor
    $donor2Token = Get-Token $mail.donor2 $pass.donor2
    $donor3Token = Get-Token $mail.donor3 $pass.donor3

    function New-Event([string]$name, [int]$start, [int]$end, [int]$status, [bool]$fundRaising, [bool]$global, [string]$token, [bool]$items = $false)
    {
        $form = [ordered]@{ eventName = "E2E $name $tag"; description = "Fictional $name"; startDate = (& $day $start); startTime = '10:00:00'; endDate = (& $day $end); endTime = '12:00:00'; location = 'Parish Hall'; isFundRaising = $fundRaising; targetAmount = $(if ($fundRaising) { 1000 } else { 0 }); statusId = $status; isGlobalShare = $global; items = @($(if ($items) { [ordered]@{ itemName = 'Blankets'; requiredQuantity = 50; isActive = $true } })) }
        return [int](Invoke-Api 'POST' 'Event/Create' $form $token).Data.eventId
    }

    $e1 = New-Event 'Active' 0 5 2 $true $true $adminToken $true
    $e2 = New-Event 'Upcoming' 10 12 1 $true $false $adminToken
    $e3 = New-Event 'Completed' 1 2 3 $true $true $adminToken
    $e4 = New-Event 'Suspended' 1 2 4 $true $true $adminToken
    $e5 = New-Event 'Plain' 1 2 2 $false $true $adminToken
    $eB = New-Event 'OrgB' 0 5 2 $true $true $adminBToken
    $upload = Invoke-Upload 'Event/UploadImage' @{ eventId = $e1 } 'cover.png' $png $adminToken
    $image1 = [int]$upload.Data.eventImageId
    if ($image1 -gt 0) { $imageIds.Add(@($e1, $image1)) }
    $cardId = Add-Card $orgA $donorToken
    $paid = Invoke-Api 'POST' 'Giving/SaveDonation' ([ordered]@{ eventId = $e1; amount = 100.00; donationFrequency = 1; donorTypeId = 1; payment = @{ paymentMethodId = $cardId } }) $donorToken
    Add-Case 'E4-00' 'Setup: organisations A and B, Admins A and B, the donor of A, donors 2 and 3 of B, groups of A and B, events of A (Active global with an item and an image, Planning upcoming, Completed, Suspended, not fund-raising) and of B, the donor''s stub card for A, a paid donation of 100.00 to the Active event' 'all ids; image; card; donation 201' "tokens $([bool]$adminToken)/$([bool]$adminBToken)/$([bool]$donorToken)/$([bool]$donor2Token)/$([bool]$donor3Token) events $e1/$e2/$e3/$e4/$e5/$eB image $image1 card $cardId donation $($paid.Status)" ([bool]$adminToken -and [bool]$adminBToken -and [bool]$donorToken -and [bool]$donor2Token -and [bool]$donor3Token -and $e1 -gt 0 -and $e2 -gt 0 -and $e3 -gt 0 -and $e4 -gt 0 -and $e5 -gt 0 -and $eB -gt 0 -and $image1 -gt 0 -and $cardId -gt 0 -and $paid.Status -eq 201)
    #endregion

    #region Slice A: refusals
    $a = Invoke-Api 'GET' 'EventDonor/GetEvents' $null ''
    $b = Invoke-Api 'GET' 'EventDonor/GetEvents' $null $adminToken
    $c = Invoke-Api 'GET' 'EventSetting/GetSettings' $null $donorToken
    $d = Invoke-Api 'GET' 'EventSetting/GetUpcoming' $null $donorToken
    $e = Invoke-Api 'PUT' 'EventSetting/SaveSettings' @{ settings = @(@{ eventId = $e1; isShowRaised = $false; isEventSurvey = $false }) } $donorToken
    $f = Invoke-Api 'GET' "EventDonor/GetEventDetails?eventId=$e1" $null ''
    $g = Get-File "EventDonor/GetImage?eventId=$e1&imageId=$image1" ''
    Add-Case 'E4-01' 'Refusals: cards without a token; cards as an Admin; settings, upcoming and save as a Donor; details and image without a token' '401; 403; 403; 403; 403; 401; 401' "$($a.Status); $($b.Status); $($c.Status); $($d.Status); $($e.Status); $($f.Status); $($g.Status)" ($a.Status -eq 401 -and $b.Status -eq 403 -and $c.Status -eq 403 -and $d.Status -eq 403 -and $e.Status -eq 403 -and $f.Status -eq 401 -and $g.Status -eq 401)
    #endregion

    #region Slice A: donor event cards
    $cards = Invoke-Api 'GET' 'EventDonor/GetEvents?pageSize=100' $null $donorToken
    $cardIds = Ids $cards.Data.items 'eventId'
    $card1 = @($cards.Data.items | Where-Object { [int]$_.eventId -eq $e1 })[0]
    $leak = $cards.Raw -match 'providerOrganizationId|providerUserId'
    Add-Case 'E4-02' 'Donor cards, default filter: the Planning and Active fund-raising events of the donor''s organisation only (not Completed, Suspended, not fund-raising, organisation B); organisation name, Goal 1000, Raised 100 shown, global share, first image, Donate offered, no provider id' "200 [$e1,$e2]; E2E Org A $tag 1000 100 True True image $image1 canPay True leak False" "$($cards.Status) [$($cardIds -join ',')]; $($card1.organizationName) $($card1.goalAmount) $($card1.raisedAmount) $($card1.isRaisedShown) $($card1.isGlobalShare) image $($card1.firstImageId) canPay $($card1.canPay) leak $leak" ($cards.Status -eq 200 -and $cardIds.Count -eq 2 -and $cardIds -contains $e1 -and $cardIds -contains $e2 -and $card1.organizationName -eq "E2E Org A $tag" -and [decimal]$card1.goalAmount -eq 1000 -and [decimal]$card1.raisedAmount -eq 100 -and $card1.isRaisedShown -eq $true -and $card1.isGlobalShare -eq $true -and [int]$card1.firstImageId -eq $image1 -and $card1.canPay -eq $true -and -not $leak)

    $done = Invoke-Api 'GET' 'EventDonor/GetEvents?statusId=3' $null $donorToken
    $s4 = Invoke-Api 'GET' 'EventDonor/GetEvents?statusId=4' $null $donorToken
    $s0 = Invoke-Api 'GET' 'EventDonor/GetEvents?statusId=0' $null $donorToken
    $search = Invoke-Api 'GET' "EventDonor/GetEvents?search=$([uri]::EscapeDataString("E2E Upcoming $tag"))" $null $donorToken
    $paged = Invoke-Api 'GET' 'EventDonor/GetEvents?pageSize=1&sortBy=name' $null $donorToken
    $other = Invoke-Api 'GET' 'EventDonor/GetEvents' $null $donor2Token
    Add-Case 'E4-03' 'Donor cards: the Completed filter; status 4 and 0 refused; search by event name prefix; paging (page size 1, total 2, sort by name); a donor of B sees no event of A' "200 [$e3]; 400 Select A Valid Status.; 400; 200 [$e2]; 1 row of 2 ($e1); B: none of A" "$($done.Status) [$((Ids $done.Data.items 'eventId') -join ',')]; $($s4.Status) $($s4.Errors -join '/'); $($s0.Status); $($search.Status) [$((Ids $search.Data.items 'eventId') -join ',')]; $(@($paged.Data.items).Count) row of $($paged.Data.totalCount) ($((Ids $paged.Data.items 'eventId') -join ',')); B: $(@((Ids $other.Data.items 'eventId') | Where-Object { $_ -in @($e1, $e2, $e3) }).Count) of A" ($done.Status -eq 200 -and (Ids $done.Data.items 'eventId').Count -eq 1 -and (Ids $done.Data.items 'eventId')[0] -eq $e3 -and $s4.Status -eq 400 -and $s4.Errors -contains 'Select A Valid Status.' -and $s0.Status -eq 400 -and (Ids $search.Data.items 'eventId').Count -eq 1 -and (Ids $search.Data.items 'eventId')[0] -eq $e2 -and @($paged.Data.items).Count -eq 1 -and [int]$paged.Data.totalCount -eq 2 -and (Ids $paged.Data.items 'eventId')[0] -eq $e1 -and @((Ids $other.Data.items 'eventId') | Where-Object { $_ -in @($e1, $e2, $e3) }).Count -eq 0)
    #endregion

    #region Slice A: event details and images
    $det = Invoke-Api 'GET' "EventDonor/GetEventDetails?eventId=$e1" $null $donorToken
    $detDone = Invoke-Api 'GET' "EventDonor/GetEventDetails?eventId=$e3" $null $donorToken
    $detSusp = Invoke-Api 'GET' "EventDonor/GetEventDetails?eventId=$e4" $null $donorToken
    $detPlain = Invoke-Api 'GET' "EventDonor/GetEventDetails?eventId=$e5" $null $donorToken
    $detB = Invoke-Api 'GET' "EventDonor/GetEventDetails?eventId=$eB" $null $donorToken
    $detZero = Invoke-Api 'GET' 'EventDonor/GetEventDetails?eventId=0' $null $donorToken
    Add-Case 'E4-04' 'Event details for the donor: the Active event (Posted By organisation A, status 2, Goal 1000, Raised 100, 1 donor, location, the image, Donate offered); the Completed event; the Suspended, the not fund-raising and the B event refused; event 0 refused' "200 E2E Org A $tag 2 1000 100 donors 1 Parish Hall images [$image1] canPay True; 200 3; 404; 404; 404; 400 Select An Event." "$($det.Status) $($det.Data.organizationName) $($det.Data.statusId) $($det.Data.goalAmount) $($det.Data.raisedAmount) donors $($det.Data.donorCount) $($det.Data.location) images [$((Ids $det.Data.images 'eventImageId') -join ',')] canPay $($det.Data.canPay); $($detDone.Status) $($detDone.Data.statusId); $($detSusp.Status); $($detPlain.Status); $($detB.Status); $($detZero.Status) $($detZero.Errors -join '/')" ($det.Status -eq 200 -and $det.Data.organizationName -eq "E2E Org A $tag" -and [int]$det.Data.statusId -eq 2 -and [decimal]$det.Data.goalAmount -eq 1000 -and [decimal]$det.Data.raisedAmount -eq 100 -and [int]$det.Data.donorCount -eq 1 -and $det.Data.location -eq 'Parish Hall' -and (Ids $det.Data.images 'eventImageId')[0] -eq $image1 -and $det.Data.canPay -eq $true -and $detDone.Status -eq 200 -and [int]$detDone.Data.statusId -eq 3 -and $detSusp.Status -eq 404 -and $detPlain.Status -eq 404 -and $detB.Status -eq 404 -and $detZero.Status -eq 400 -and $detZero.Errors -contains 'Select An Event.')

    $adm = Invoke-Api 'GET' "EventDonor/GetEventDetails?eventId=$e5" $null $adminToken
    $admSusp = Invoke-Api 'GET' "EventDonor/GetEventDetails?eventId=$e4" $null $adminToken
    $admB = Invoke-Api 'GET' "EventDonor/GetEventDetails?eventId=$e1" $null $adminBToken
    Add-Case 'E4-05' 'Event details for an Admin (read only): an event of his organisation, even not fund-raising or Suspended, without Donate; an event of another organisation refused' '200 canPay False; 200; 404' "$($adm.Status) canPay $($adm.Data.canPay); $($admSusp.Status); $($admB.Status)" ($adm.Status -eq 200 -and $adm.Data.canPay -eq $false -and $admSusp.Status -eq 200 -and $admB.Status -eq 404)

    $img = Get-File "EventDonor/GetImage?eventId=$e1&imageId=$image1" $donorToken
    $imgAdmin = Get-File "EventDonor/GetImage?eventId=$e1&imageId=$image1" $adminToken
    $imgOther = Get-File "EventDonor/GetImage?eventId=$e1&imageId=$image1" $donor2Token
    $imgWrong = Get-File "EventDonor/GetImage?eventId=$e2&imageId=$image1" $donorToken
    $imgAdminB = Get-File "EventDonor/GetImage?eventId=$e1&imageId=$image1" $adminBToken
    $imgOld = Get-File "Event/GetImage?eventId=$e1&imageId=$image1" $donorToken
    Add-Case 'E4-06' 'Donor image read: the donor of A gets the file; the Admin of A too; a donor of B, the image under another event, the Admin of B refused; the Admin image read stays Admin only' "200 image/png $($png.Length) bytes; 200; 404; 404; 404; 403" "$($img.Status) $($img.Type) $($img.Length) bytes; $($imgAdmin.Status); $($imgOther.Status); $($imgWrong.Status); $($imgAdminB.Status); $($imgOld.Status)" ($img.Status -eq 200 -and $img.Type -eq 'image/png' -and $img.Length -eq $png.Length -and $imgAdmin.Status -eq 200 -and $imgOther.Status -eq 404 -and $imgWrong.Status -eq 404 -and $imgAdminB.Status -eq 404 -and $imgOld.Status -eq 403)
    #endregion

    #region Slice A: Upcoming Events, Event Settings, the Admin event list
    $up = Invoke-Api 'GET' 'EventSetting/GetUpcoming?pageSize=100' $null $adminToken
    $upB = Invoke-Api 'GET' 'EventSetting/GetUpcoming?pageSize=100' $null $adminBToken
    Add-Case 'E4-07' 'Upcoming Events of A: the fund-raising Planning or Active events that start after today (not the one that starts today, not Completed, Suspended or not fund-raising); Goal; B sees none of A' "200 [$e2] goal 1000 raised 0; B 0 of A" "$($up.Status) [$((Ids $up.Data.items 'eventId') -join ',')] goal $(@($up.Data.items)[0].goalAmount) raised $(@($up.Data.items)[0].raisedAmount); B $(@((Ids $upB.Data.items 'eventId') | Where-Object { $_ -in @($e1, $e2) }).Count) of A" ($up.Status -eq 200 -and (Ids $up.Data.items 'eventId').Count -eq 1 -and (Ids $up.Data.items 'eventId')[0] -eq $e2 -and [decimal]@($up.Data.items)[0].goalAmount -eq 1000 -and [decimal]@($up.Data.items)[0].raisedAmount -eq 0 -and @((Ids $upB.Data.items 'eventId') | Where-Object { $_ -in @($e1, $e2) }).Count -eq 0)

    $set = Invoke-Api 'GET' 'EventSetting/GetSettings?pageSize=100' $null $adminToken
    $setIds = Ids $set.Data.items 'eventId'
    $row1 = @($set.Data.items | Where-Object { [int]$_.eventId -eq $e1 })[0]
    Add-Case 'E4-08' 'Event Settings of A: the fund-raising, not-deleted events of A (any status; not the plain event, not B); no settings row reads as Show and Default' "200 4 [$e1,$e2,$e3,$e4]; show True survey False" "$($set.Status) $($setIds.Count) [$(($setIds | Sort-Object) -join ',')]; show $($row1.isShowRaised) survey $($row1.isEventSurvey)" ($set.Status -eq 200 -and $setIds.Count -eq 4 -and $setIds -contains $e1 -and $setIds -contains $e2 -and $setIds -contains $e3 -and $setIds -contains $e4 -and $row1.isShowRaised -eq $true -and $row1.isEventSurvey -eq $false)

    $save = Invoke-Api 'PUT' 'EventSetting/SaveSettings' @{ settings = @(@{ eventId = $e1; isShowRaised = $false; isEventSurvey = $true }, @{ eventId = $e2; isShowRaised = $true; isEventSurvey = $false }) } $adminToken
    $stored = Get-SqlValue "SELECT STRING_AGG(CONCAT(EventId, ':', OrgId, ':', IsShow, ':', IsEventSurvey), ',') WITHIN GROUP (ORDER BY EventId) FROM Donor.EventFundRaisingStatus WHERE EventId IN ($e1, $e2)"
    $hidden = Invoke-Api 'GET' "EventDonor/GetEventDetails?eventId=$e1" $null $donorToken
    $hiddenCard = @((Invoke-Api 'GET' 'EventDonor/GetEvents' $null $donorToken).Data.items | Where-Object { [int]$_.eventId -eq $e1 })[0]
    $save2 = Invoke-Api 'PUT' 'EventSetting/SaveSettings' @{ settings = @(@{ eventId = $e1; isShowRaised = $true; isEventSurvey = $true }) } $adminToken
    $stored2 = Get-SqlValue "SELECT CONCAT(COUNT(*), ':', MAX(IsShow), ':', MAX(IsEventSurvey)) FROM Donor.EventFundRaisingStatus WHERE EventId = $e1"
    Add-Case 'E4-09' 'Save settings: two events inserted with both switches; the hidden event shows no Raised on the details and the card; a second save updates the row in place' "200 Updated successfully. saved 2; $($e1):$($orgA):0:1,$($e2):$($orgA):1:0; details raised null shown False; card raised null; 200; 1:1:1" "$($save.Status) $($save.Message) saved $($save.Data.savedCount); $stored; details raised $(if ($null -eq $hidden.Data.raisedAmount) { 'null' } else { $hidden.Data.raisedAmount }) shown $($hidden.Data.isRaisedShown); card raised $(if ($null -eq $hiddenCard.raisedAmount) { 'null' } else { $hiddenCard.raisedAmount }); $($save2.Status); $stored2" ($save.Status -eq 200 -and $save.Message -eq 'Updated successfully.' -and [int]$save.Data.savedCount -eq 2 -and $stored -eq "$($e1):$($orgA):0:1,$($e2):$($orgA):1:0" -and $null -eq $hidden.Data.raisedAmount -and $hidden.Data.isRaisedShown -eq $false -and $null -eq $hiddenCard.raisedAmount -and $save2.Status -eq 200 -and $stored2 -eq '1:1:1')

    $rowsBefore = Get-SqlValue "SELECT CONCAT(COUNT(*), '') FROM Donor.EventFundRaisingStatus WHERE EventId IN ($e1, $e2, $e3, $e4, $e5, $eB)"
    $xB = Invoke-Api 'PUT' 'EventSetting/SaveSettings' @{ settings = @(@{ eventId = $e3; isShowRaised = $false; isEventSurvey = $false }, @{ eventId = $eB; isShowRaised = $false; isEventSurvey = $false }) } $adminToken
    $xPlain = Invoke-Api 'PUT' 'EventSetting/SaveSettings' @{ settings = @(@{ eventId = $e5; isShowRaised = $false; isEventSurvey = $false }) } $adminToken
    $xNone = Invoke-Api 'PUT' 'EventSetting/SaveSettings' @{ settings = @() } $adminToken
    $xTwice = Invoke-Api 'PUT' 'EventSetting/SaveSettings' @{ settings = @(@{ eventId = $e3; isShowRaised = $false; isEventSurvey = $false }, @{ eventId = $e3; isShowRaised = $true; isEventSurvey = $false }) } $adminToken
    $rowsAfter = Get-SqlValue "SELECT CONCAT(COUNT(*), '') FROM Donor.EventFundRaisingStatus WHERE EventId IN ($e1, $e2, $e3, $e4, $e5, $eB)"
    Add-Case 'E4-10' 'Save settings refused, nothing saved: an event of B in the list (with a valid one); a not fund-raising event; no row; the same event twice' "404 No record found.; 404; 400 Select Between 1 And 100 Events To Save.; 400 An Event Can Be Saved Only Once.; rows $rowsBefore" "$($xB.Status) $($xB.Message); $($xPlain.Status); $($xNone.Status) $($xNone.Errors -join '/'); $($xTwice.Status) $($xTwice.Errors -join '/'); rows $rowsAfter" ($xB.Status -eq 404 -and $xB.Message -eq 'No record found.' -and $xPlain.Status -eq 404 -and $xNone.Status -eq 400 -and $xNone.Errors -contains 'Select Between 1 And 100 Events To Save.' -and $xTwice.Status -eq 400 -and $xTwice.Errors -contains 'An Event Can Be Saved Only Once.' -and $rowsAfter -eq $rowsBefore)

    $list = Invoke-Api 'GET' "Event/GetList?pageSize=100&search=$([uri]::EscapeDataString("E2E Active $tag"))" $null $adminToken
    $listRow = @($list.Data.items)[0]
    $list2 = @((Invoke-Api 'GET' "Event/GetList?pageSize=100&search=$([uri]::EscapeDataString("E2E Upcoming $tag"))" $null $adminToken).Data.items)[0]
    Add-Case 'E4-11' 'Admin event list extras (Q9): Overall Funds Raised and Donor Count by the one counting rule, In Kind Gifts (an active item), Posted On (today); an event without donations or items' "200 raised 100 donors 1 inKind True posted $(& $day 0); raised 0 donors 0 inKind False" "$($list.Status) raised $($listRow.raisedAmount) donors $($listRow.donorCount) inKind $($listRow.hasInKindItems) posted $(([datetime]$listRow.postedOn).ToString('yyyy-MM-dd')); raised $($list2.raisedAmount) donors $($list2.donorCount) inKind $($list2.hasInKindItems)" ($list.Status -eq 200 -and [decimal]$listRow.raisedAmount -eq 100 -and [int]$listRow.donorCount -eq 1 -and $listRow.hasInKindItems -eq $true -and ([datetime]$listRow.postedOn).ToString('yyyy-MM-dd') -eq (& $day 0) -and [decimal]$list2.raisedAmount -eq 0 -and [int]$list2.donorCount -eq 0 -and $list2.hasInKindItems -eq $false)
    #endregion

    #region Slice B: share links, Resolve and Accept
    function Get-Hash([string]$value) { $sha = [System.Security.Cryptography.SHA256]::Create(); $hex = -join ($sha.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($value)) | ForEach-Object { $_.ToString('x2') }); $sha.Dispose(); return $hex }

    $a = Invoke-Api 'POST' 'EventShare/CreateLink' @{ eventId = $e1; channel = 1 } ''
    $b = Invoke-Api 'POST' 'EventShare/CreateLink' @{ eventId = $e1; channel = 1 } $adminToken
    $c = Invoke-Api 'POST' 'EventShare/ShareToGroups' @{ eventId = $e1; groupIds = @($groupA) } $adminToken
    $d = Invoke-Api 'GET' "EventShare/GetGroups?eventId=$e1" $null $adminToken
    $e = Invoke-Api 'POST' 'EventShare/Accept' @{ token = 'x' } ''
    $f = Invoke-Api 'GET' 'EventShare/GetGroupSharedEvents' $null ''
    Add-Case 'E4-20' 'Share refusals: a link without a token; a link, a group share and the group picker as an Admin; Accept and Shared Events without a token' '401; 403; 403; 403; 401; 401' "$($a.Status); $($b.Status); $($c.Status); $($d.Status); $($e.Status); $($f.Status)" ($a.Status -eq 401 -and $b.Status -eq 403 -and $c.Status -eq 403 -and $d.Status -eq 403 -and $e.Status -eq 401 -and $f.Status -eq 401)

    $link = Invoke-Api 'POST' 'EventShare/CreateLink' @{ eventId = $e1; channel = 1 } $donorToken
    $token1 = [string]$link.Data.token
    $stored = Get-SqlValue "SELECT CONCAT(COUNT(*), ':', MAX(LOWER(CONVERT(char(64), TokenHash, 2))), ':', MAX(Channel), ':', MAX(SharedBy), ':', MAX(OrgId), ':', COUNT(RecipientEmail)) FROM Donor.EventShareLink WHERE EventId = $e1"
    $plain = Get-SqlValue "SELECT CONCAT(COUNT(*), '') FROM Donor.EventShareLink WHERE CONVERT(varchar(100), TokenHash) = '$token1'"
    $notGlobal = Invoke-Api 'POST' 'EventShare/CreateLink' @{ eventId = $e2; channel = 2 } $donorToken
    $other = Invoke-Api 'POST' 'EventShare/CreateLink' @{ eventId = $eB; channel = 1 } $donorToken
    $susp = Invoke-Api 'POST' 'EventShare/CreateLink' @{ eventId = $e4; channel = 1 } $donorToken
    $chan = Invoke-Api 'POST' 'EventShare/CreateLink' @{ eventId = $e1; channel = 3 } $donorToken
    Add-Case 'E4-21' 'Social link: 201 with a 43-character URL-safe token; only its SHA-256 hash stored (channel 1, the donor, organisation A, no recipient); an event without global share 422; an event of B and a Suspended event 404; channel 3 400' "201 Share Link Created Successfully. token 43 safe True; 1:hash:1:$($donorId):$($orgA):0 plain 0; 422 This Event Can Only Be Shared In Groups.; 404; 404; 400 Select A Valid Share Channel." "$($link.Status) $($link.Message) token $($token1.Length) safe $($token1 -match '^[A-Za-z0-9_-]{43}$'); $(if ($stored -eq "1:$(Get-Hash $token1):1:$($donorId):$($orgA):0") { "1:hash:1:$($donorId):$($orgA):0" } else { 'stored row differs' }) plain $plain; $($notGlobal.Status) $($notGlobal.Message); $($other.Status); $($susp.Status); $($chan.Status) $($chan.Errors -join '/')" ($link.Status -eq 201 -and $link.Message -eq 'Share Link Created Successfully.' -and $token1 -match '^[A-Za-z0-9_-]{43}$' -and $stored -eq "1:$(Get-Hash $token1):1:$($donorId):$($orgA):0" -and $plain -eq '0' -and $notGlobal.Status -eq 422 -and $notGlobal.Message -eq 'This Event Can Only Be Shared In Groups.' -and $other.Status -eq 404 -and $susp.Status -eq 404 -and $chan.Status -eq 400 -and $chan.Errors -contains 'Select A Valid Share Channel.')

    $res = Invoke-Api 'POST' 'EventShare/Resolve' @{ token = $token1 } ''
    $resKeys = @($res.Data.PSObject.Properties.Name) -join ','
    $resBad = Invoke-Api 'POST' 'EventShare/Resolve' @{ token = 'AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA' } ''
    $resOdd = Invoke-Api 'POST' 'EventShare/Resolve' @{ token = 'not a token at all' } ''
    $resEmpty = Invoke-Api 'POST' 'EventShare/Resolve' @{ token = '' } ''
    Add-Case 'E4-22' 'Resolve (anonymous): a valid link answers only the event name and the organisation name; an unknown and a malformed token get the same generic 404; an empty token 400 with the same text' "200 E2E Active $tag / E2E Org A $tag keys eventName,organizationName; 404 This Link Is Not Valid Or Has Expired. x2; 400" "$($res.Status) $($res.Data.eventName) / $($res.Data.organizationName) keys $resKeys; $($resBad.Status) $($resBad.Message) / $($resOdd.Status) $($resOdd.Message); $($resEmpty.Status) $($resEmpty.Errors -join '/')" ($res.Status -eq 200 -and $res.Data.eventName -eq "E2E Active $tag" -and $res.Data.organizationName -eq "E2E Org A $tag" -and $resKeys -eq 'eventName,organizationName' -and $resBad.Status -eq 404 -and $resBad.Message -eq 'This Link Is Not Valid Or Has Expired.' -and $resOdd.Status -eq 404 -and $resOdd.Message -eq $resBad.Message -and $resEmpty.Status -eq 400 -and $resEmpty.Errors -contains 'This Link Is Not Valid Or Has Expired.')

    $before3 = Invoke-Api 'GET' "EventDonor/GetEventDetails?eventId=$e1" $null $donor3Token
    $acc = Invoke-Api 'POST' 'EventShare/Accept' @{ token = $token1 } $donor3Token
    $member = Get-SqlValue "SELECT CONCAT(COUNT(*), ':', MAX(Isaccepted), ':', MAX(CAST(Issubscribed AS int)), ':', MAX(DMSRoleId), ':', MAX(CAST(IsDMSAccess AS int)), ':', MAX(InvitedBy), ':', MAX(CAST(IsDeleted AS int))) FROM Donor.Ref_DonorDetails WHERE DonorId = $donor3Id AND OrgId = $orgA"
    $referral = Get-SqlValue "SELECT CONCAT(COUNT(*), ':', MAX(SharedBy), ':', MAX(SharedThrough), ':', MAX(Level), ':', CASE WHEN MAX(HitOn) = CAST(GETDATE() AS date) THEN 'today' END) FROM Donor.EventShareTreeView WHERE EventId = $e1 AND SharedTo = $donor3Id"
    $after3 = Invoke-Api 'GET' "EventDonor/GetEventDetails?eventId=$e1" $null $donor3Token
    Add-Case 'E4-23' 'Accept by a donor of B who is not a member of A: 200 with the event; he joins A as an accepted, subscribed Donor invited by the sharer; the referral row (channel 1, level 2, today); before he could not see the event, now he sees it with Invited By' "404 then 200 Invitation Accepted Successfully. event $e1 joined True referred True; 1:1:1:3:1:$($donorId):0; 1:$($donorId):1:2:today; 200 invited by E2E Donor" "$($before3.Status) then $($acc.Status) $($acc.Message) event $($acc.Data.eventId) joined $($acc.Data.isJoined) referred $($acc.Data.isReferred); $member; $referral; $($after3.Status) invited by $($after3.Data.invitedByName)" ($before3.Status -eq 404 -and $acc.Status -eq 200 -and $acc.Message -eq 'Invitation Accepted Successfully.' -and [int]$acc.Data.eventId -eq $e1 -and $acc.Data.isJoined -eq $true -and $acc.Data.isReferred -eq $true -and $member -eq "1:1:1:3:1:$($donorId):0" -and $referral -eq "1:$($donorId):1:2:today" -and $after3.Status -eq 200 -and $after3.Data.invitedByName -eq 'E2E Donor')

    $again = Invoke-Api 'POST' 'EventShare/Accept' @{ token = $token1 } $donor3Token
    $counts = Get-SqlValue "SELECT CONCAT((SELECT COUNT(*) FROM Donor.Ref_DonorDetails WHERE DonorId = $donor3Id AND OrgId = $orgA), ':', (SELECT COUNT(*) FROM Donor.EventShareTreeView WHERE EventId = $e1 AND SharedTo = $donor3Id))"
    $own = Invoke-Api 'POST' 'EventShare/Accept' @{ token = $token1 } $donorToken
    $ownRows = Get-SqlValue "SELECT CONCAT(COUNT(*), '') FROM Donor.EventShareTreeView WHERE EventId = $e1 AND SharedTo = $donorId"
    Add-Case 'E4-24' 'Accept again: 200, nothing new (the first referral wins, one membership); the sharer accepting his own link: 200, no referral, no membership (home organisation)' '200 joined False referred False; 1:1; 200 joined False referred False; 0 rows' "$($again.Status) joined $($again.Data.isJoined) referred $($again.Data.isReferred); $counts; $($own.Status) joined $($own.Data.isJoined) referred $($own.Data.isReferred); $ownRows rows" ($again.Status -eq 200 -and $again.Data.isJoined -eq $false -and $again.Data.isReferred -eq $false -and $counts -eq '1:1' -and $own.Status -eq 200 -and $own.Data.isJoined -eq $false -and $own.Data.isReferred -eq $false -and $ownRows -eq '0')

    $link3 = Invoke-Api 'POST' 'EventShare/CreateLink' @{ eventId = $e1; channel = 2 } $donor3Token
    $token3 = [string]$link3.Data.token
    Invoke-Sql "INSERT INTO Donor.Ref_DonorDetails (DonorId, OrgId, InvitedBy, InvitedOn, IsDeleted, Createdby, IsLastInsertedRow, Isaccepted, Issubscribed, DMSRoleId, IsDMSAccess, IsOptionCUser, OptionCUserId) VALUES ($donor2Id, $orgA, $adminId, GETDATE(), 0, $adminId, 0, 0, 1, 3, 0, 0, 0);" | Out-Null
    $acc2 = Invoke-Api 'POST' 'EventShare/Accept' @{ token = $token3 } $donor2Token
    $level = Get-SqlValue "SELECT CONCAT(MAX(SharedBy), ':', MAX(SharedThrough), ':', MAX(Level)) FROM Donor.EventShareTreeView WHERE EventId = $e1 AND SharedTo = $donor2Id"
    $invite = Get-SqlValue "SELECT CONCAT(COUNT(*), ':', MAX(Isaccepted), ':', CASE WHEN MAX(JoinedOn) IS NULL THEN 'none' ELSE 'set' END) FROM Donor.Ref_DonorDetails WHERE DonorId = $donor2Id AND OrgId = $orgA"
    Add-Case 'E4-25' 'A referred donor shares on (Twitter): donor 2, who had a pending invitation to A, accepts: the invitation is accepted (no second membership row), the referral has level 3 under donor 3' "201; 200 joined True referred True; $($donor3Id):2:3; 1:1:set" "$($link3.Status); $($acc2.Status) joined $($acc2.Data.isJoined) referred $($acc2.Data.isReferred); $level; $invite" ($link3.Status -eq 201 -and $acc2.Status -eq 200 -and $acc2.Data.isJoined -eq $true -and $acc2.Data.isReferred -eq $true -and $level -eq "$($donor3Id):2:3" -and $invite -eq '1:1:set')

    Invoke-Sql "UPDATE Donor.Ref_DonorDetails SET IsDeleted = 1 WHERE DonorId = $donor2Id AND OrgId = $orgA;" | Out-Null
    $removed = Invoke-Api 'POST' 'EventShare/Accept' @{ token = $token1 } $donor2Token
    $still = Get-SqlValue "SELECT CONCAT(COUNT(*), ':', MAX(CAST(IsDeleted AS int))) FROM Donor.Ref_DonorDetails WHERE DonorId = $donor2Id AND OrgId = $orgA"
    Invoke-Sql "UPDATE Donor.Ref_DonorDetails SET IsDeleted = 1 WHERE DonorId = $donor3Id AND OrgId = $orgA;" | Out-Null
    $gone = Invoke-Api 'POST' 'EventShare/Resolve' @{ token = $token3 } ''
    $link3b = Invoke-Api 'POST' 'EventShare/CreateLink' @{ eventId = $e3; channel = 1 } $donorToken
    $token3b = [string]$link3b.Data.token
    $okDone = Invoke-Api 'POST' 'EventShare/Resolve' @{ token = $token3b } ''
    Invoke-Sql "UPDATE Donor.Event SET StatusId = 4 WHERE EventId = $e3;" | Out-Null
    $suspended = Invoke-Api 'POST' 'EventShare/Resolve' @{ token = $token3b } ''
    $acceptSusp = Invoke-Api 'POST' 'EventShare/Accept' @{ token = $token3b } $donor2Token
    Add-Case 'E4-26' 'Links that stop working: a donor whose membership the Admin removed is refused (403, nothing written); the link of a sharer who is no longer a member resolves 404; a link of a Completed event resolves, then 404 once the event is Suspended (Accept too)' "403 You Are No Longer A Member Of This Organization, Please Contact Administrator.; 1:1; 404; 200 then 404; 404" "$($removed.Status) $($removed.Message); $still; $($gone.Status); $($okDone.Status) then $($suspended.Status); $($acceptSusp.Status)" ($removed.Status -eq 403 -and $removed.Message -eq 'You Are No Longer A Member Of This Organization, Please Contact Administrator.' -and $still -eq '1:1' -and $gone.Status -eq 404 -and $okDone.Status -eq 200 -and $suspended.Status -eq 404 -and $acceptSusp.Status -eq 404)
    #endregion

    #region Slice B: e-mail share, Invite Donors, groups, Shared Events
    $emails = @("$tag.r1$domain", "$tag.r2$domain")
    $mailShare = Invoke-Api 'POST' 'EventShare/ShareByEmail' @{ eventId = $e1; emails = $emails; content = 'Join us at the parish event' } $donorToken
    $mailRows = Get-SqlValue "SELECT CONCAT(COUNT(*), ':', COUNT(DISTINCT TokenHash), ':', MIN(Channel), ':', MAX(SharedBy)) FROM Donor.EventShareLink WHERE EventId = $e1 AND RecipientEmail LIKE '$tag.r%'"
    $eleven = Invoke-Api 'POST' 'EventShare/ShareByEmail' @{ eventId = $e1; emails = @(1..11 | ForEach-Object { "$tag.x$_$domain" }); content = 'x' } $donorToken
    $dup = Invoke-Api 'POST' 'EventShare/ShareByEmail' @{ eventId = $e1; emails = @("$tag.r1$domain", "$($tag.ToUpper()).R1$domain"); content = 'x' } $donorToken
    $bad = Invoke-Api 'POST' 'EventShare/ShareByEmail' @{ eventId = $e1; emails = @('not-an-address'); content = 'x' } $donorToken
    $long = Invoke-Api 'POST' 'EventShare/ShareByEmail' @{ eventId = $e1; emails = @("$tag.r3$domain"); content = ('x' * 101) } $donorToken
    $ngMail = Invoke-Api 'POST' 'EventShare/ShareByEmail' @{ eventId = $e2; emails = @("$tag.r4$domain"); content = 'x' } $donorToken
    $leakMail = $mailShare.Raw -match [regex]::Escape($tag)
    Add-Case 'E4-27' 'E-mail share: two addresses give two links (channel 3, distinct hashes, the donor) and the mail-off message, no address or token in the answer; refused: 11 addresses, the same address twice (any case), an invalid address, content over 100, an event without global share' "201 Share Saved. Mail Is Off, So No Email Was Sent. links 2; 2:2:3:$donorId; leak False; 400 Enter Between 1 And 10 Email Addresses.; 400 Each Email Address Can Be Entered Only Once.; 400 Enter A Valid Email Address.; 400 Content Must Be At Most 100 Characters.; 422" "$($mailShare.Status) $($mailShare.Message) links $($mailShare.Data.linkCount); $mailRows; leak $leakMail; $($eleven.Status) $($eleven.Errors -join '/'); $($dup.Status) $($dup.Errors -join '/'); $($bad.Status) $($bad.Errors -join '/'); $($long.Status) $($long.Errors -join '/'); $($ngMail.Status)" ($mailShare.Status -eq 201 -and $mailShare.Message -eq 'Share Saved. Mail Is Off, So No Email Was Sent.' -and [int]$mailShare.Data.linkCount -eq 2 -and $mailRows -eq "2:2:3:$donorId" -and -not $leakMail -and $eleven.Status -eq 400 -and $eleven.Errors -contains 'Enter Between 1 And 10 Email Addresses.' -and $dup.Status -eq 400 -and $dup.Errors -contains 'Each Email Address Can Be Entered Only Once.' -and $bad.Status -eq 400 -and $bad.Errors -contains 'Enter A Valid Email Address.' -and $long.Status -eq 400 -and $long.Errors -contains 'Content Must Be At Most 100 Characters.' -and $ngMail.Status -eq 422)

    $invAdmin = Invoke-Api 'POST' 'EventShare/ShareByEmail' @{ eventId = $e2; emails = @("$tag.inv1$domain"); content = 'Please join our upcoming event' } $adminToken
    $invRow = Get-SqlValue "SELECT CONCAT(COUNT(*), ':', MAX(SharedBy), ':', MAX(Channel)) FROM Donor.EventShareLink WHERE EventId = $e2 AND RecipientEmail = '$tag.inv1$domain'"
    $invB = Invoke-Api 'POST' 'EventShare/ShareByEmail' @{ eventId = $e1; emails = @("$tag.inv2$domain"); content = 'x' } $adminBToken
    $invPlain = Invoke-Api 'POST' 'EventShare/ShareByEmail' @{ eventId = $e5; emails = @("$tag.inv3$domain"); content = 'x' } $adminToken
    Add-Case 'E4-28' 'Invite Donors (Admin, e-mail share): the Admin of A invites to his event even without global share (link by the Admin, channel 3); the Admin of B for an event of A and the Admin for a not fund-raising event 404' "201; 1:$($adminId):3; 404; 404" "$($invAdmin.Status); $invRow; $($invB.Status); $($invPlain.Status)" ($invAdmin.Status -eq 201 -and $invRow -eq "1:$($adminId):3" -and $invB.Status -eq 404 -and $invPlain.Status -eq 404)

    $pick = Invoke-Api 'GET' "EventShare/GetGroups?eventId=$e1" $null $donorToken
    $share = Invoke-Api 'POST' 'EventShare/ShareToGroups' @{ eventId = $e1; groupIds = @($groupA); description = 'For the family' } $donorToken
    $shareAgain = Invoke-Api 'POST' 'EventShare/ShareToGroups' @{ eventId = $e1; groupIds = @($groupA) } $donorToken
    $pickAfter = Invoke-Api 'GET' "EventShare/GetGroups?eventId=$e1" $null $donorToken
    $shareB = Invoke-Api 'POST' 'EventShare/ShareToGroups' @{ eventId = $e2; groupIds = @($groupA, $groupB) } $donorToken
    $shareNg = Invoke-Api 'POST' 'EventShare/ShareToGroups' @{ eventId = $e2; groupIds = @($groupA) } $donorToken
    $pickB = Invoke-Api 'GET' "EventShare/GetGroups?eventId=$eB" $null $donorToken
    $groupRows = Get-SqlValue "SELECT STRING_AGG(CONCAT(EventId, ':', GroupId, ':', SharedBy, ':', ISNULL(Description, '-')), ',') WITHIN GROUP (ORDER BY EventId) FROM Donor.EventsSharedViaGroup WHERE EventId IN ($e1, $e2)"
    Add-Case 'E4-29' 'Group share: the picker lists the donor''s joined group of A; shared (201, isShared); again 200 already shared; the picker is then empty; a group of B in the list 404 with nothing saved; an event without global share can be shared in a group (201); the picker of an event of B 404' "200 [$groupA]; 201 Event Shared Successfully. True; 200 This Event Is Already Shared In The Selected Groups. False; []; 404; 201; 404; $($e1):$($groupA):$($donorId):For the family,$($e2):$($groupA):$($donorId):-" "$($pick.Status) [$((Ids $pick.Data.groups 'groupId') -join ',')]; $($share.Status) $($share.Message) $(@($share.Data.rows)[0].isShared); $($shareAgain.Status) $($shareAgain.Message) $(@($shareAgain.Data.rows)[0].isShared); [$((Ids $pickAfter.Data.groups 'groupId') -join ',')]; $($shareB.Status); $($shareNg.Status); $($pickB.Status); $groupRows" ($pick.Status -eq 200 -and (Ids $pick.Data.groups 'groupId').Count -eq 1 -and (Ids $pick.Data.groups 'groupId')[0] -eq $groupA -and $share.Status -eq 201 -and $share.Message -eq 'Event Shared Successfully.' -and @($share.Data.rows)[0].isShared -eq $true -and $shareAgain.Status -eq 200 -and $shareAgain.Message -eq 'This Event Is Already Shared In The Selected Groups.' -and @($shareAgain.Data.rows)[0].isShared -eq $false -and (Ids $pickAfter.Data.groups 'groupId').Count -eq 0 -and $shareB.Status -eq 404 -and $shareNg.Status -eq 201 -and $pickB.Status -eq 404 -and $groupRows -eq "$($e1):$($groupA):$($donorId):For the family,$($e2):$($groupA):$($donorId):-")

    $sharedEv = Invoke-Api 'GET' "EventShare/GetGroupSharedEvents?groupId=$groupA&sortBy=event" $null $donorToken
    $sharedAll = Invoke-Api 'GET' 'EventShare/GetGroupSharedEvents?pageSize=100' $null $donorToken
    $sharedOther = Invoke-Api 'GET' "EventShare/GetGroupSharedEvents?groupId=$groupA" $null $donor2Token
    $firstShared = @($sharedEv.Data.items)[0]
    Add-Case 'E4-30' 'Shared Events: the group of A lists both events (by event name) with the group, the sharer''s name and the share description; all joined groups give the same; a donor who is not in the group sees none' "200 2 [$e1,$e2] E2E Family $tag / E2E Donor / For the family; all 2; other 0" "$($sharedEv.Status) $($sharedEv.Data.totalCount) [$((Ids $sharedEv.Data.items 'eventId') -join ',')] $($firstShared.groupName) / $($firstShared.sharedByName) / $($firstShared.shareDescription); all $(@((Ids $sharedAll.Data.items 'eventId') | Where-Object { $_ -in @($e1, $e2) }).Count); other $($sharedOther.Data.totalCount)" ($sharedEv.Status -eq 200 -and [int]$sharedEv.Data.totalCount -eq 2 -and (Ids $sharedEv.Data.items 'eventId')[0] -eq $e1 -and (Ids $sharedEv.Data.items 'eventId')[1] -eq $e2 -and $firstShared.groupName -eq "E2E Family $tag" -and $firstShared.sharedByName -eq 'E2E Donor' -and $firstShared.shareDescription -eq 'For the family' -and @((Ids $sharedAll.Data.items 'eventId') | Where-Object { $_ -in @($e1, $e2) }).Count -eq 2 -and [int]$sharedOther.Data.totalCount -eq 0)
    #endregion

    #region Slice C: Invited Tree and Giving Tree
    # State from slice B: on the Active event the donor referred donor 3 (level 2), donor 3 referred donor 2 (level 3); the donor gave 100.00.
    # Donor 2's membership of A is restored so he can give 20.00; donor 3's stays removed.
    Invoke-Sql "UPDATE Donor.Ref_DonorDetails SET IsDeleted = 0 WHERE DonorId = $donor2Id AND OrgId = $orgA;" | Out-Null
    $card2Id = Add-Card $orgA $donor2Token
    $gift2 = Invoke-Api 'POST' 'Giving/SaveDonation' ([ordered]@{ eventId = $e1; amount = 20.00; donationFrequency = 1; donorTypeId = 1; payment = @{ paymentMethodId = $card2Id } }) $donor2Token

    $t1 = Invoke-Api 'GET' "EventTree/GetInvitedTree?eventId=$e1" $null ''
    $t2 = Invoke-Api 'GET' "EventTree/GetInvitedTree?eventId=$e1" $null $adminToken
    $t3 = Invoke-Api 'GET' "EventTree/GetGivingTree?eventId=$e1" $null $donorToken
    $t4 = Invoke-Api 'GET' "EventTree/GetGivingTree?eventId=$e1" $null $adminBToken
    $t5 = Invoke-Api 'GET' "EventTree/GetInvitedTree?eventId=$eB" $null $donorToken
    $t6 = Invoke-Api 'GET' 'EventTree/GetInvitedTree?eventId=0' $null $donorToken
    $t7 = Invoke-Api 'GET' "EventTree/GetInvitedTree?eventId=$e1" $null $donor3Token
    $t8 = Invoke-Api 'GET' 'EventTree/GetGivingTreeEvents' $null $donorToken
    Add-Case 'E4-40' 'Tree refusals: the Invited Tree without a token and as an Admin; the Giving Tree as a Donor and as the Admin of B; an event of B; event 0; donor 3 whose membership of A was removed; the Giving Tree picker as a Donor' '401; 403; 403; 404; 404; 400 Select An Event.; 404; 403' "$($t1.Status); $($t2.Status); $($t3.Status); $($t4.Status); $($t5.Status); $($t6.Status) $($t6.Errors -join '/'); $($t7.Status); $($t8.Status)" ($t1.Status -eq 401 -and $t2.Status -eq 403 -and $t3.Status -eq 403 -and $t4.Status -eq 404 -and $t5.Status -eq 404 -and $t6.Status -eq 400 -and $t6.Errors -contains 'Select An Event.' -and $t7.Status -eq 404 -and $t8.Status -eq 403)

    $pickI = Invoke-Api 'GET' 'EventTree/GetInvitedEvents' $null $donorToken
    $pickG = Invoke-Api 'GET' 'EventTree/GetGivingTreeEvents' $null $adminToken
    $iIds = Ids $pickI.Data 'eventId'; $gIds = Ids $pickG.Data 'eventId'
    Add-Case 'E4-41' 'Tree pickers: the donor''s fund-raising, not-suspended events of his organisations (not the plain, the Suspended or the B event); the Admin''s fund-raising, not-deleted events of A (any status)' "200 $e1,$e2 only; 200 $e1,$e2,$e3,$e4 only" "$($pickI.Status) $((@($iIds | Where-Object { $_ -in @($e1, $e2, $e3, $e4, $e5, $eB) }) | Sort-Object) -join ','); $($pickG.Status) $((@($gIds | Where-Object { $_ -in @($e1, $e2, $e3, $e4, $e5, $eB) }) | Sort-Object) -join ',')" ($gift2.Status -eq 201 -and $pickI.Status -eq 200 -and ((@($iIds | Where-Object { $_ -in @($e1, $e2, $e3, $e4, $e5, $eB) }) | Sort-Object) -join ',') -eq "$e1,$e2" -and $pickG.Status -eq 200 -and ((@($gIds | Where-Object { $_ -in @($e1, $e2, $e3, $e4, $e5, $eB) }) | Sort-Object) -join ',') -eq "$e1,$e2,$e3,$e4")

    function Show-Nodes($tree) { return (@($tree.Data.nodes | ForEach-Object { "$($_.nodeId)<$($_.parentId)@$($_.depth)=$(([decimal]$_.amount).ToString('0.##', [Globalization.CultureInfo]::InvariantCulture))" }) -join ' ') }
    $expectNodes = "$($donorId)<0@0=100 $($donor3Id)<$($donorId)@1=0 $($donor2Id)<$($donor3Id)@2=20"
    $inv = Invoke-Api 'GET' "EventTree/GetInvitedTree?eventId=$e1" $null $donorToken
    Add-Case 'E4-42' 'Invited Tree of the donor: the event total 120 (the one counting rule) and the donor as the root with donor 3 below him and donor 2 below donor 3, each with his amount, parents before children; no JSON built by hand (flat rows)' "200 total 120; $expectNodes" "$($inv.Status) total $($inv.Data.raisedAmount); $(Show-Nodes $inv)" ($inv.Status -eq 200 -and [decimal]$inv.Data.raisedAmount -eq 120 -and (Show-Nodes $inv) -eq $expectNodes)

    $giv = Invoke-Api 'GET' "EventTree/GetGivingTree?eventId=$e1" $null $adminToken
    $givEmpty = Invoke-Api 'GET' "EventTree/GetGivingTree?eventId=$e2" $null $adminToken
    Invoke-Sql "UPDATE Donor.Donations SET PaymentStatusId = 2 WHERE DonorId = $donor2Id AND EventId = $e1;" | Out-Null
    $givPruned = Invoke-Api 'GET' "EventTree/GetGivingTree?eventId=$e1" $null $adminToken
    Add-Case 'E4-43' 'Giving Tree of the Admin: the forest of the event (donor 3 kept because donor 2 below him gave); an event without referrals or donations has no node; once donor 2''s donation is not paid, the branch of donor 3 and donor 2 is dropped and the total is 100' "200 total 120; $expectNodes; 200 total 0 nodes 0; total 100; $($donorId)<0@0=100" "$($giv.Status) total $($giv.Data.raisedAmount); $(Show-Nodes $giv); $($givEmpty.Status) total $($givEmpty.Data.raisedAmount) nodes $(@($givEmpty.Data.nodes).Count); total $($givPruned.Data.raisedAmount); $(Show-Nodes $givPruned)" ($giv.Status -eq 200 -and [decimal]$giv.Data.raisedAmount -eq 120 -and (Show-Nodes $giv) -eq $expectNodes -and $givEmpty.Status -eq 200 -and [decimal]$givEmpty.Data.raisedAmount -eq 0 -and @($givEmpty.Data.nodes).Count -eq 0 -and [decimal]$givPruned.Data.raisedAmount -eq 100 -and (Show-Nodes $givPruned) -eq "$($donorId)<0@0=100")
    #endregion
}
finally
{
    #region Cleanup
    foreach ($pair in $imageIds) { [void](Invoke-Api 'DELETE' "Event/DeleteImage?eventId=$($pair[0])&imageId=$($pair[1])" $null $adminToken) }
    $cleanup = @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @Orgs TABLE (OrganizationId int PRIMARY KEY);
INSERT INTO @Orgs SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org % $tag';
DECLARE @Users TABLE (UserId int PRIMARY KEY);
INSERT INTO @Users SELECT UserId FROM dbo.UserDetails WHERE Email LIKE '$tag.%$domain';
DECLARE @Events TABLE (EventId int PRIMARY KEY);
INSERT INTO @Events SELECT EventId FROM Donor.Event WHERE OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM Donor.EventShareLink WHERE EventId IN (SELECT EventId FROM @Events) OR SharedBy IN (SELECT UserId FROM @Users);
DELETE FROM Donor.EventShareTreeView WHERE EventId IN (SELECT EventId FROM @Events) OR SharedTo IN (SELECT UserId FROM @Users) OR SharedBy IN (SELECT UserId FROM @Users);
DELETE FROM Donor.EventsSharedViaGroup WHERE EventId IN (SELECT EventId FROM @Events);
DELETE FROM Donor.EventFundRaisingStatus WHERE EventId IN (SELECT EventId FROM @Events);
DELETE FROM Donor.PaymentCallback WHERE DonationId IN (SELECT DonationId FROM Donor.Donations WHERE DonorId IN (SELECT UserId FROM @Users)) OR ProviderReference IN (SELECT ProviderReference FROM Donor.Donations WHERE DonorId IN (SELECT UserId FROM @Users) AND ProviderReference IS NOT NULL);
DELETE FROM Donor.PaymentRefund WHERE DonationId IN (SELECT DonationId FROM Donor.Donations WHERE DonorId IN (SELECT UserId FROM @Users));
DELETE FROM Donor.Prayers WHERE DonorId IN (SELECT UserId FROM @Users);
DELETE FROM Donor.MyWishlist WHERE DonorId IN (SELECT UserId FROM @Users);
DELETE FROM Donor.Donations WHERE DonorId IN (SELECT UserId FROM @Users);
DELETE FROM Donor.PaymentMethod WHERE DonorId IN (SELECT UserId FROM @Users);
DELETE FROM Donor.PaymentOrganization WHERE OrganizationId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM dbo.MattMoneyDetails WHERE OrganizationId IN (SELECT OrganizationId FROM @Orgs);
DELETE gm FROM Donor.DonorGroupMembers AS gm INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId WHERE g.OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM Donor.GroupsDetails WHERE OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM Donor.EventImage WHERE EventId IN (SELECT EventId FROM @Events);
DELETE FROM Donor.EventItem WHERE EventId IN (SELECT EventId FROM @Events);
DELETE FROM Donor.Event WHERE EventId IN (SELECT EventId FROM @Events);
DELETE FROM Donor.Ref_DonorDetails WHERE DonorId IN (SELECT UserId FROM @Users) OR OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM dbo.UserDetails WHERE UserId IN (SELECT UserId FROM @Users);
DELETE FROM dbo.Organizations WHERE OrganizationId IN (SELECT OrganizationId FROM @Orgs);
COMMIT TRANSACTION;
SELECT CAST((SELECT COUNT(*) FROM Donor.Donations WHERE DonorId IN (SELECT UserId FROM @Users)) + (SELECT COUNT(*) FROM Donor.PaymentMethod WHERE DonorId IN (SELECT UserId FROM @Users)) + (SELECT COUNT(*) FROM Donor.EventShareTreeView WHERE SharedTo IN (SELECT UserId FROM @Users) OR SharedBy IN (SELECT UserId FROM @Users)) + (SELECT COUNT(*) FROM Donor.EventsSharedViaGroup WHERE EventId IN (SELECT EventId FROM @Events)) + (SELECT COUNT(*) FROM Donor.EventFundRaisingStatus WHERE EventId IN (SELECT EventId FROM @Events)) + (SELECT COUNT(*) FROM Donor.GroupsDetails WHERE GroupName LIKE 'E2E % $tag') + (SELECT COUNT(*) FROM Donor.Event WHERE EventName LIKE 'E2E % $tag') + (SELECT COUNT(*) FROM Donor.Ref_DonorDetails WHERE DonorId IN (SELECT UserId FROM @Users)) + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE '$tag.%$domain') + (SELECT COUNT(*) FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org % $tag') AS varchar(12));
"@
    $left = Get-SqlValue $cleanup
    $left = [string]([int]$left + [int](Get-SqlValue "SELECT CONCAT(COUNT(*), '') FROM Donor.EventShareLink WHERE RecipientEmail LIKE '$tag.%'"))
    $legacyAfter = Get-SqlValue $legacyQuery
    Add-Case 'E4-99' 'Cleanup: the test organisations, accounts, groups, events, images, settings rows, donations, share links, referral rows, group shares and memberships are removed; the legacy rows of the tables the phase writes are unchanged' "0 rows left; legacy unchanged" "$left rows left; legacy $(if ($legacyAfter -eq $legacyChecksum) { 'unchanged' } else { "changed ($legacyChecksum -> $legacyAfter)" })" ($left -eq '0' -and $legacyAfter -eq $legacyChecksum)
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
