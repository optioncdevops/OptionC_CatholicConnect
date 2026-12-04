# End-to-end checks of Donor phase 3 (slice A: Make Donation and the payment webhook; slice B: schedule edit and stop, My Giving, Failed Donations,
# money-pledge edit, Subscription Paid and Donate; slice C: My Wishlist add, remove, list, count and Pay) against a running Donor API and the
# development database optionccom_ed. Payment contract v3 (.claude/phases/Donor/phase-9-mattmoney/CONTRACT.md): every Make Donation names a saved
# payment method (or a new one), Wishlist Pay charges the Primary method, and status updates arrive on the anonymous webhook
# Payment/Webhook?key={PaymentGateway:WebhookPathKey} with the organisation's OrgKey in Custom1 (the signed Payment/Callback no longer exists).
# Usage (the API must be running in Development; direct: http://localhost:5086, through the gateway: http://localhost:5080/donor):
#   powershell -File e2e-phase3.ps1 [-BaseUrl http://localhost:5196] [-RejectedBaseUrl http://localhost:5197] [-NotReadyBaseUrl http://localhost:5198]
# -RejectedBaseUrl is a second instance of the same build started with the environment variable PaymentGateway__Stub__Outcome=Rejected (the stub
# then rejects every payment); without it cases G3-12, G3-27 and G3-45 are reported Not Run. -NotReadyBaseUrl is a third instance started with
# PaymentGateway__Stub__Ready=false (no organisation can take payments); without it case G3-47 is reported Not Run. All instances run with
# MattMoney__Enabled=false (the stub gateway). The connection string (ConnectionStrings:ConnString) and the webhook path key
# (PaymentGateway:WebhookPathKey) are read from the user-secrets of the Donor API project and kept in memory only; nothing secret is printed
# or written. The script creates fictional organisations and accounts (e-mails ending @e2e.catholicconnect.local, organisation names
# 'E2E Org ... <tag>', random passwords encrypted with dbo.usp_Password_Encrypt), groups, events, categories, payment settings (a stub OrgKey),
# saved stub cards, donations, schedules, prayers and webhook rows of those organisations and accounts, and removes everything it created in the
# finally block. Legacy rows are only read (their checksum is compared before and after).
param([string]$BaseUrl = 'http://localhost:5086', [string]$RejectedBaseUrl = '', [string]$NotReadyBaseUrl = '')

$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$project = Join-Path $repo 'Source\Backend\src\Services\Donor\CatholicConnect.Donor.API'

#region Database access and secret
$secrets = dotnet user-secrets list --project $project
$line = $secrets | Where-Object { $_ -like 'ConnectionStrings:ConnString*' } | Select-Object -First 1
if (-not $line) { throw 'ConnectionStrings:ConnString is not in the user-secrets of the Donor API project.' }
$parts = @{}
foreach ($pair in $line.Substring($line.IndexOf('=') + 1).Trim().Split(';')) { if ($pair -match '^\s*([^=]+)=(.*)$') { $parts[$Matches[1].Trim().ToLower()] = $Matches[2].Trim() } }
$server = $parts['server']; if (-not $server) { $server = $parts['data source'] }
$database = $parts['database']; if (-not $database) { $database = $parts['initial catalog'] }
$user = $parts['user id']; if (-not $user) { $user = $parts['uid'] }
$env:SQLCMDPASSWORD = $parts['password']; if (-not $env:SQLCMDPASSWORD) { $env:SQLCMDPASSWORD = $parts['pwd'] }
if ($database -ne 'optionccom_ed') { throw "The Donor connection string points at $database, not optionccom_ed." }
$keyLine = $secrets | Where-Object { $_ -like 'PaymentGateway:WebhookPathKey*' } | Select-Object -First 1
if (-not $keyLine) { throw 'PaymentGateway:WebhookPathKey is not in the user-secrets of the Donor API project.' }
$pathKey = $keyLine.Substring($keyLine.IndexOf('=') + 1).Trim()
$phraseLine = $secrets | Where-Object { $_ -like 'MattMoney:OrgKeyEncryptionKey*' } | Select-Object -First 1
if (-not $phraseLine) { throw 'MattMoney:OrgKeyEncryptionKey is not in the user-secrets of the Donor API project.' }
$passphrase = $phraseLine.Substring($phraseLine.IndexOf('=') + 1).Trim()
$secrets = $null; $keyLine = $null; $line = $null; $phraseLine = $null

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

function Send([string]$method, [string]$url, [string]$json, [hashtable]$headers)
{
    $request = New-Object System.Net.Http.HttpRequestMessage((New-Object System.Net.Http.HttpMethod($method)), $url)
    foreach ($key in $headers.Keys) { [void]$request.Headers.TryAddWithoutValidation($key, [string]$headers[$key]) }
    if ($json) { $request.Content = New-Object System.Net.Http.StringContent($json, [System.Text.Encoding]::UTF8, 'application/json') }
    $response = $http.SendAsync($request).GetAwaiter().GetResult()
    $raw = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $parsed = $null
    if ($raw) { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = [int]$response.StatusCode; Raw = $raw; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }); Errors = @($(if ($parsed -and $parsed.errors) { $parsed.errors | ForEach-Object { $_.message } })) }
}

function Invoke-Api([string]$method, [string]$path, $body, [string]$token, [string]$base = $BaseUrl)
{
    $headers = @{}
    if ($token) { $headers['Authorization'] = "Bearer $token" }
    $json = $null
    if ($null -ne $body) { $json = $body | ConvertTo-Json -Compress -Depth 6 }
    return Send $method "$base/api/v1/$path" $json $headers
}

# Posts a Payroc status update (field names as MattMoney forwards them) to the anonymous webhook; -key overrides the path key.
function Invoke-Webhook($body, [string]$key = $pathKey)
{
    return Send 'POST' "$BaseUrl/api/v1/Payment/Webhook?key=$key" ($body | ConvertTo-Json -Compress) @{}
}

function New-Card
{
    return [ordered]@{ organizationId = 0; methodType = 1; holderFirstName = 'Test'; holderLastName = 'Donor'; cardType = 4; cardNumber = '4111111111111111'; expirationMonth = 12; expirationYear = (Get-Date).Year + 3; cvv = '123' }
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

# The instalment dates the rules of PHASE.md 1.1 Q8 give (weekly: the Monday-first mask; monthly: the day of every month; annual: the day of the
# month of Effective From in every year; never before Effective From, never after Authorized Until).
function Get-ExpectedDates([int]$frequency, [datetime]$from, [datetime]$until, [string]$days, [int]$dayOfMonth)
{
    $list = New-Object System.Collections.Generic.List[string]
    if ($frequency -eq 3) { for ($d = $from.Date; $d -le $until.Date; $d = $d.AddDays(1)) { if ($days[((([int]$d.DayOfWeek) + 6) % 7)] -eq '1') { $list.Add($d.ToString('yyyy-MM-dd')) } } }
    if ($frequency -eq 4) { for ($m = [datetime]::new($from.Year, $from.Month, 1); $m -le $until.Date; $m = $m.AddMonths(1)) { $d = [datetime]::new($m.Year, $m.Month, $dayOfMonth); if ($d -ge $from.Date -and $d -le $until.Date) { $list.Add($d.ToString('yyyy-MM-dd')) } } }
    if ($frequency -eq 5) { for ($y = $from.Year; $y -le $until.Year; $y++) { $d = [datetime]::new($y, $from.Month, $dayOfMonth); if ($d -ge $from.Date -and $d -le $until.Date) { $list.Add($d.ToString('yyyy-MM-dd')) } } }
    return ($list -join ',')
}
#endregion

$tag = "e2e$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$pass = @{ sa = New-Password; admin = New-Password; adminB = New-Password; donor = New-Password; donor2 = New-Password }
$mail = @{ sa = "$tag.sa$domain"; admin = "$tag.admin$domain"; adminB = "$tag.adminb$domain"; donor = "$tag.donor$domain"; donor2 = "$tag.donor2$domain" }
$today = (Get-Date).Date
$day = { param([int]$offset) $today.AddDays($offset).ToString('yyyy-MM-dd') }
$legacyQuery = "SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(DonationId, PaymentStatusId, ProviderReference, FailedReason, IsDeleted, Amount)), ':', (SELECT COUNT(*) FROM dbo.RecurringTransactions), ':', (SELECT COUNT(*) FROM Donor.Prayers), ':', (SELECT COUNT(*) FROM dbo.MattMoneyDetails), ':', (SELECT CHECKSUM_AGG(CHECKSUM(OrganizationId, MMOrganizationId, IsAchEnable)) FROM dbo.MattMoneyDetails), ':', (SELECT COUNT(*) FROM dbo.OrganizationPayment), ':', (SELECT COUNT(*) FROM Donor.PaymentMethod), ':', (SELECT COUNT(*) FROM Donor.PaymentRefund)) FROM Donor.Donations"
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
DECLARE @p1 varbinary(512), @p2 varbinary(512), @p3 varbinary(512), @p4 varbinary(512), @p5 varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.sa)', @PasswordEncrypted = @p1 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.admin)', @PasswordEncrypted = @p2 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.adminB)', @PasswordEncrypted = @p3 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.donor)', @PasswordEncrypted = @p4 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.donor2)', @PasswordEncrypted = @p5 OUTPUT;
INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, CreatedDate, CreatedBy, DMSRoleId, IsDMSAccess, IsDeleted, IsLastInsertedRow, JoinedDate, PhoneNumber, Gender) VALUES
 (@A, 0, 'E2E', 'Super',  '$($mail.sa)',     @p1, GETDATE(), 0, 1, 1, 0, 0, GETDATE(), '5550000001', 1),
 (@A, 0, 'E2E', 'Admin',  '$($mail.admin)',  @p2, GETDATE(), 0, 2, 1, 0, 0, GETDATE(), '5550000002', 1),
 (@B, 0, 'E2E', 'AdminB', '$($mail.adminB)', @p3, GETDATE(), 0, 2, 1, 0, 0, GETDATE(), '5550000003', 1),
 (@A, 0, 'E2E', 'Donor',  '$($mail.donor)',  @p4, GETDATE(), 0, 3, 1, 0, 0, GETDATE(), '5550000004', 2),
 (@A, 0, 'E2E', 'Donor2', '$($mail.donor2)', @p5, GETDATE(), 0, 3, 1, 0, 0, GETDATE(), '5550000005', 2);
DECLARE @Donor int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.donor)'), @AdminB int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.adminB)');
INSERT INTO Donor.GroupsDetails (GroupName, CreatedBy, CreatedDate, OrgId, IsDeleted, IsFamilyGroup, IsOptionCGroup) VALUES ('E2E Family $tag', @Donor, GETDATE(), @A, 0, 1, 0), ('E2E Friends $tag', @AdminB, GETDATE(), @B, 0, 0, 0);
DECLARE @GA int = (SELECT GroupId FROM Donor.GroupsDetails WHERE GroupName = 'E2E Family $tag'), @GB int = (SELECT GroupId FROM Donor.GroupsDetails WHERE GroupName = 'E2E Friends $tag');
INSERT INTO Donor.DonorGroupMembers (GroupId, DonorId, IsGroupAdmin, StatusId, InvitedDate, AcceptedDate, IsDeleted, Email, InvitedBy, IsSuperAdmin) VALUES
 (@GA, @Donor, 1, 2, GETDATE(), GETDATE(), 0, '$($mail.donor)', @Donor, 1), (@GB, @AdminB, 1, 2, GETDATE(), GETDATE(), 0, '$($mail.adminB)', @AdminB, 1);
COMMIT TRANSACTION;
SELECT CONCAT(@A, '|', @B, '|', @Donor, '|', @GA, '|', @GB, '|', (SELECT TOP (1) CategoryId FROM Donor.OrgDonationPurposeCategory WHERE OrgId = -1 ORDER BY CategoryId));
"@
    $ids = (Get-SqlValue $setup).Split('|')
    $orgA = [int]$ids[0]; $orgB = [int]$ids[1]; $donorId = [int]$ids[2]; $groupA = [int]$ids[3]; $groupB = [int]$ids[4]; $globalCategory = [int]$ids[5]

    $saToken = Get-Token $mail.sa $pass.sa
    $adminToken = Get-Token $mail.admin $pass.admin
    $adminBToken = Get-Token $mail.adminB $pass.adminB
    $donorToken = Get-Token $mail.donor $pass.donor
    $donor2Token = Get-Token $mail.donor2 $pass.donor2

    $giftForm = [ordered]@{ eventName = "E2E Giving $tag"; description = 'Fictional fund-raising event'; startDate = (& $day 3); startTime = '10:00:00'; endDate = (& $day 4); endTime = '12:00:00'; location = 'Parish Hall'; isFundRaising = $true; targetAmount = 1000; statusId = 2; isGlobalShare = $false; items = @([ordered]@{ itemName = 'Blankets'; requiredQuantity = 50; isActive = $true }) }
    $giftEvent = [int](Invoke-Api 'POST' 'Event/Create' $giftForm $adminToken).Data.eventId
    $plainForm = [ordered]@{}; foreach ($k in $giftForm.Keys) { $plainForm[$k] = $giftForm[$k] }; $plainForm.eventName = "E2E Plain $tag"; $plainForm.isFundRaising = $false; $plainForm.targetAmount = 0; $plainForm.items = @()
    $plainEvent = [int](Invoke-Api 'POST' 'Event/Create' $plainForm $adminToken).Data.eventId
    $otherForm = [ordered]@{}; foreach ($k in $giftForm.Keys) { $otherForm[$k] = $giftForm[$k] }; $otherForm.eventName = "E2E Other $tag"; $otherForm.items = @()
    $eventB = [int](Invoke-Api 'POST' 'Event/Create' $otherForm $adminBToken).Data.eventId
    $categoryA = [int](Invoke-Api 'POST' 'Category/Create' @{ categoryName = "E2E Fund $tag" } $adminToken).Data.categoryId
    $categoryB = [int](Invoke-Api 'POST' 'Category/Create' @{ categoryName = "E2E Other Fund $tag" } $adminBToken).Data.categoryId
    # Payment settings of A (a stub OrgKey, sent back as Custom1 by the webhook cases), saved as the Acutis portal saves them since 2026-12-01
    # (dbo.usp_OrganizationPayment_Manage ActionId 3, script 071, with Donor's passphrase), and the donor's stub card for A (his first: Primary)
    $orgKey = "stub-org-key-$tag"
    $settings = (Invoke-Sql "DECLARE @r TABLE (Outcome int, OrganizationId int, CanPay bit); INSERT @r EXEC dbo.usp_OrganizationPayment_Manage @ActionId = 3, @OrganizationId = $orgA, @ProviderOrganizationId = $(990000 + (Get-Random -Minimum 1 -Maximum 9999)), @OrgKey = N'$orgKey', @EncryptionKey = N'$($passphrase.Replace("'", "''"))', @IsCardEnabled = 1, @IsAchEnabled = 1, @UserId = -1; SELECT CONCAT(Outcome, '|', CAST(CanPay AS int)) FROM @r;" | Select-Object -First 1)
    $card = New-Card; $card.organizationId = $orgA
    $added = Invoke-Api 'POST' 'PaymentMethod/Add' $card $donorToken
    $cardId = [int]$added.Data.paymentMethodId
    $pay = @{ paymentMethodId = $cardId }
    Add-Case 'G3-00' 'Setup: three tokens (the SuperAdmin is refused at sign-in: role retired, script 070), organisations A and B, the donor''s joined group of A, a group of B, a fund-raising and a plain event of A, an event of B, a category of A and of B, payment settings of A, the donor''s stub card for A (Primary)' 'all ids; settings 201; card 201 Primary' "tokens $([bool]$saToken)/$([bool]$adminToken)/$([bool]$adminBToken)/$([bool]$donorToken) events $giftEvent/$plainEvent/$eventB categories $categoryA/$categoryB/$globalCategory groups $groupA/$groupB; settings $settings; card $($added.Status) $cardId Primary $($added.Data.isPrimary)" (-not [bool]$saToken -and [bool]$adminToken -and [bool]$adminBToken -and [bool]$donorToken -and $giftEvent -gt 0 -and $plainEvent -gt 0 -and $eventB -gt 0 -and $categoryA -gt 0 -and $categoryB -gt 0 -and $globalCategory -gt 0 -and $settings -eq '1|1' -and $added.Status -eq 201 -and $cardId -gt 0 -and $added.Data.isPrimary -eq $true)
    #endregion

    #region Giving
    $oneTime = [ordered]@{ eventId = $giftEvent; amount = 100.00; donationFrequency = 1; donorTypeId = 1; prayerIntention = 'E2E prayer for the parish'; payment = $pay }
    $r = Invoke-Api 'GET' "Giving/GetDonationForm?eventId=$giftEvent" $null ''
    $a = Invoke-Api 'POST' 'Giving/SaveDonation' $oneTime $adminToken
    $s = Invoke-Api 'POST' 'Giving/SaveDonation' $oneTime $saToken
    $f = Invoke-Api 'GET' "Giving/GetDonationForm?eventId=$giftEvent" $null $adminToken
    Add-Case 'G3-01' 'Make Donation without a token; a save as an Admin; as the retired SuperAdmin (no token); the form as an Admin (Donor only)' '401; 403; 401; 403' "$($r.Status); $($a.Status); $($s.Status); $($f.Status)" ($r.Status -eq 401 -and $a.Status -eq 403 -and $s.Status -eq 401 -and $f.Status -eq 403)

    $accessBefore = Get-SqlValue "SELECT CONCAT(IsDMSAccess, '') FROM dbo.UserDetails WHERE UserId = $donorId"
    $f = Invoke-Api 'GET' "Giving/GetDonationForm?eventId=$giftEvent" $null $donorToken
    $groups = @($f.Data.groups | ForEach-Object { [int]$_.groupId })
    $leak = $f.Raw -match 'providerOrganizationId|providerUserId|setup|fuzeId|merchantId'
    $accessAfter = Get-SqlValue "SELECT CONCAT(IsDMSAccess, '') FROM dbo.UserDetails WHERE UserId = $donorId"
    Add-Case 'G3-02' 'Form of the fund-raising event of A: header, organisation A, in-kind items, Pay enabled, the joined group only, no category, no provider id in the answer, nothing written by the read' "200 E2E Giving $tag org $orgA items True canPay True groups [$groupA] 0 categories leak False; access $accessBefore" "$($f.Status) $($f.Data.header.eventName) org $($f.Data.header.organizationId) items $($f.Data.header.hasItems) canPay $($f.Data.canPay) groups [$($groups -join ',')] $(@($f.Data.categories).Count) categories leak $leak; access $accessAfter" ($f.Status -eq 200 -and $f.Data.header.eventName -eq "E2E Giving $tag" -and [int]$f.Data.header.organizationId -eq $orgA -and $f.Data.header.hasItems -eq $true -and $f.Data.canPay -eq $true -and $groups.Count -eq 1 -and $groups[0] -eq $groupA -and @($f.Data.categories).Count -eq 0 -and -not $leak -and $accessBefore -eq $accessAfter)

    $o = Invoke-Api 'GET' "Giving/GetDonationForm?organizationId=$orgA" $null $donorToken
    $cats = @($o.Data.categories | ForEach-Object { [int]$_.categoryId })
    $xb = Invoke-Api 'GET' "Giving/GetDonationForm?eventId=$eventB" $null $donorToken
    $xp = Invoke-Api 'GET' "Giving/GetDonationForm?eventId=$plainEvent" $null $donorToken
    $xo = Invoke-Api 'GET' "Giving/GetDonationForm?organizationId=$orgB" $null $donorToken
    $x2 = Invoke-Api 'GET' "Giving/GetDonationForm?eventId=$giftEvent&organizationId=$orgA" $null $donorToken
    Add-Case 'G3-03' 'Organisation form of A: categories of A and the global one, not of B; an event of B; a plain event; organisation B; both ids' "200 org True [$categoryA,$globalCategory not $categoryB]; 404; 404; 404; 400" "$($o.Status) org $($o.Data.header.isOrganizationDonation) [$($cats -join ',')]; $($xb.Status); $($xp.Status); $($xo.Status); $($x2.Status)" ($o.Status -eq 200 -and $o.Data.header.isOrganizationDonation -eq $true -and $cats -contains $categoryA -and $cats -contains $globalCategory -and $cats -notcontains $categoryB -and $xb.Status -eq 404 -and $xp.Status -eq 404 -and $xo.Status -eq 404 -and $x2.Status -eq 400)

    $r = Invoke-Api 'POST' 'Giving/SaveDonation' $oneTime $donorToken
    $fundedId = [int]$r.Data.donationId; $fundedRef = [string]$r.Data.providerReference
    $row = Get-SqlValue "SELECT CONCAT(d.PaymentStatusId, '|', d.DonorId, '|', d.DonorTypeId, '|', d.DonatedBy, '|', d.DonationFequency, '|', d.Amount, '|', d.DonateToOrgId, '|', d.IsAutoPayment, '|', d.IsTransactionCompleted, '|', LEFT(d.ProviderReference, 5), '|', ISNULL(d.RecurringTransactionId, 0), '|', (SELECT COUNT(*) FROM Donor.Prayers AS p WHERE p.DonationId = d.DonationId AND p.ScheduleId IS NULL AND p.DonorId = $donorId AND p.EventId = $giftEvent)) FROM Donor.Donations AS d WHERE d.DonationId = $fundedId"
    Add-Case 'G3-04' 'One-time event donation of 100.00 with a prayer: saved Pending, charged by the stub and Funded; the donor from the token; the prayer keyed by DonationId' "201 Your Payment Has Been Processed Successfully. status 3; 3|$donorId|1|$donorId|1|100.00|$orgA|0|1|STUB-|0|1" "$($r.Status) $($r.Message) status $($r.Data.paymentStatusId); $row" ($r.Status -eq 201 -and $r.Message -eq 'Your Payment Has Been Processed Successfully.' -and [int]$r.Data.paymentStatusId -eq 3 -and $fundedRef -like 'STUB-*' -and $row -eq "3|$donorId|1|$donorId|1|100.00|$orgA|0|1|STUB-|0|1")

    $r = Invoke-Api 'POST' 'Giving/SaveDonation' ([ordered]@{ organizationId = $orgA; categoryId = $categoryA; amount = 12.34; donationFrequency = 1; donorTypeId = 2; groupId = $groupA; payment = $pay }) $donorToken
    $orgDonationId = [int]$r.Data.donationId; $orgRef = [string]$r.Data.providerReference
    $row = Get-SqlValue "SELECT CONCAT(EventId, '|', DonateToOrgId, '|', OrgDonationCategoryId, '|', DonorTypeId, '|', DonatedBy, '|', PaymentStatusId) FROM Donor.Donations WHERE DonationId = $orgDonationId"
    $g = Invoke-Api 'POST' 'Giving/SaveDonation' ([ordered]@{ organizationId = $orgA; categoryId = $globalCategory; amount = 5; donationFrequency = 1; donorTypeId = 1; payment = $pay }) $donorToken
    Add-Case 'G3-05' 'Organisation donation of A with its category as the joined group; another with the global category' "201; 0|$orgA|$categoryA|2|$groupA|3; 201" "$($r.Status); $row; $($g.Status)" ($r.Status -eq 201 -and $row -eq "0|$orgA|$categoryA|2|$groupA|3" -and $g.Status -eq 201)

    $r = Invoke-Api 'POST' 'Giving/SaveDonation' ([ordered]@{ eventId = $giftEvent; amount = 40; donationFrequency = 2; transactionOn = (& $day 10); prayerIntention = 'E2E scheduled prayer'; payment = $pay }) $donorToken
    $sid = [int]$r.Data.scheduleId; $pledgeSchedule = $sid; $pledgeId = [int]$r.Data.donationId
    $row = Get-SqlValue "SELECT CONCAT(t.DonationFrequency, '|', t.DonorId, '|', CONVERT(char(10), t.EffectiveFrom, 23), '|', (SELECT STRING_AGG(CONCAT(CONVERT(char(10), d.TransactionOn, 23), ':', d.PaymentStatusId, ':', d.IsAutoPayment, ':', d.DonationFequency), ',') FROM Donor.Donations AS d WHERE d.RecurringTransactionId = t.RecurringTransactionId), '|', (SELECT COUNT(*) FROM Donor.Prayers AS p WHERE p.ScheduleId = t.RecurringTransactionId AND p.DonationId IS NULL)) FROM dbo.RecurringTransactions AS t WHERE t.RecurringTransactionId = $sid"
    Add-Case 'G3-06' 'One time (schedule) on today + 10: a schedule and one Pending auto-pay instalment, nothing charged; the prayer keyed by ScheduleId' "201 Saved successfully. 1; 2|$donorId|$(& $day 10)|$(& $day 10):7:1:2|1" "$($r.Status) $($r.Message) $($r.Data.instalmentCount); $row" ($r.Status -eq 201 -and $r.Message -eq 'Saved successfully.' -and [int]$r.Data.instalmentCount -eq 1 -and $row -eq "2|$donorId|$(& $day 10)|$(& $day 10):7:1:2|1")

    $plans = @(
        @{ Id = 'G3-07'; Name = 'Weekly, Monday and Sunday, today to today + 13'; Body = [ordered]@{ eventId = $giftEvent; amount = 10; donationFrequency = 3; effectiveFrom = (& $day 0); authorizedUntil = (& $day 13); recurringDays = '1000001' }; Expected = (Get-ExpectedDates 3 $today $today.AddDays(13) '1000001' 0) },
        @{ Id = 'G3-08'; Name = 'Monthly on day 15, today to today + 2 months'; Body = [ordered]@{ eventId = $giftEvent; amount = 20; donationFrequency = 4; effectiveFrom = (& $day 0); authorizedUntil = $today.AddMonths(2).ToString('yyyy-MM-dd'); recurringDate = 15 }; Expected = (Get-ExpectedDates 4 $today $today.AddMonths(2) '' 15) },
        @{ Id = 'G3-09'; Name = 'Annually on day 1 of the month of Effective From, today to today + 2 years (never before Effective From, defect 7)'; Body = [ordered]@{ eventId = $giftEvent; amount = 30; donationFrequency = 5; effectiveFrom = (& $day 0); authorizedUntil = $today.AddYears(2).ToString('yyyy-MM-dd'); recurringDate = 1 }; Expected = (Get-ExpectedDates 5 $today $today.AddYears(2) '' 1) })
    $planIds = @{}
    foreach ($plan in $plans)
    {
        $plan.Body['payment'] = $pay
        $r = Invoke-Api 'POST' 'Giving/SaveDonation' $plan.Body $donorToken
        $sid = [int]$r.Data.scheduleId
        $planIds[$plan.Id] = $sid
        $dates = Get-SqlValue "SELECT CONCAT(STRING_AGG(CONVERT(char(10), TransactionOn, 23), ',') WITHIN GROUP (ORDER BY TransactionOn), '|', MIN(PaymentStatusId), MAX(PaymentStatusId), '|', MIN(CAST(IsAutoPayment AS int)), '|', (SELECT CONCAT(DonationFrequency, ':', ISNULL(RTRIM(RecurringDays), '-'), ':', ISNULL(RecurringDate, 0), ':', ISNULL(RecurringMonth, 0)) FROM dbo.RecurringTransactions WHERE RecurringTransactionId = $sid)) FROM Donor.Donations WHERE RecurringTransactionId = $sid"
        $count = @($plan.Expected.Split(',') | Where-Object { $_ }).Count
        $meta = switch ($plan.Body.donationFrequency) { 3 { '3:1000001:0:0' } 4 { '4:-:15:0' } 5 { "5:-:1:$($today.Month)" } }
        Add-Case $plan.Id "$($plan.Name): one Pending auto-pay instalment per date" "201 $count; $($plan.Expected)|77|1|$meta" "$($r.Status) $($r.Data.instalmentCount); $dates" ($r.Status -eq 201 -and [int]$r.Data.instalmentCount -eq $count -and $count -gt 0 -and $dates -eq "$($plan.Expected)|77|1|$meta")
    }

    $before = Get-SqlValue "SELECT CONCAT(COUNT(*), '') FROM Donor.Donations WHERE DonorId = $donorId"
    $bad = @(
        @([ordered]@{ eventId = $giftEvent; amount = 0.50; donationFrequency = 1 }, 'Amount Must Be Between 1.00 And 999,999.99.'),
        @([ordered]@{ eventId = $giftEvent; amount = 1000000; donationFrequency = 1 }, 'Amount Must Be Between 1.00 And 999,999.99.'),
        @([ordered]@{ eventId = $giftEvent; amount = 10.505; donationFrequency = 1 }, 'Amount Can Have At Most Two Decimals.'),
        @([ordered]@{ eventId = $giftEvent; amount = 10; donationFrequency = 6 }, 'Select A Valid Donation Frequency.'),
        @([ordered]@{ eventId = $giftEvent; amount = 10; donationFrequency = 3; effectiveFrom = (& $day 0); authorizedUntil = (& $day 13); recurringDays = '0000000' }, 'Please Select At Least One Day From The Week Days.'),
        @([ordered]@{ eventId = $giftEvent; amount = 10; donationFrequency = 4; effectiveFrom = (& $day 0); authorizedUntil = $today.AddMonths(2).ToString('yyyy-MM-dd'); recurringDate = 29 }, 'Choose Date Must Be Between 1 And 28.'),
        @([ordered]@{ eventId = $giftEvent; amount = 10; donationFrequency = 4; effectiveFrom = (& $day -1); authorizedUntil = $today.AddMonths(2).ToString('yyyy-MM-dd'); recurringDate = 5 }, 'Effective From Cannot Be Before Today.'),
        @([ordered]@{ eventId = $giftEvent; amount = 10; donationFrequency = 3; effectiveFrom = (& $day 0); authorizedUntil = (& $day 5); recurringDays = '1111111' }, 'Enter A Valid Date Range.'),
        @([ordered]@{ eventId = $giftEvent; amount = 10; donationFrequency = 5; effectiveFrom = (& $day 0); authorizedUntil = $today.AddYears(5).AddDays(1).ToString('yyyy-MM-dd'); recurringDate = 5 }, 'Authorized Until Date Must Be Within 5 Years Of Effective From.'),
        @([ordered]@{ eventId = $giftEvent; amount = 10; donationFrequency = 2; transactionOn = (& $day -1) }, 'Date Cannot Be Before Today.'),
        @([ordered]@{ eventId = $giftEvent; amount = 10; donationFrequency = 1; prayerIntention = ('p' * 201) }, 'Prayer Intention Must Be At Most 200 Characters.'),
        @([ordered]@{ organizationId = $orgA; amount = 10; donationFrequency = 1 }, 'Category Is Required.'),
        @([ordered]@{ organizationId = $orgA; categoryId = $categoryA; amount = 10; donationFrequency = 2; transactionOn = (& $day 3) }, 'An Organization Donation Can Only Be One Time.'),
        @([ordered]@{ eventId = $giftEvent; organizationId = $orgA; amount = 10; donationFrequency = 1 }, 'Select An Event Or An Organization.'),
        @([ordered]@{ eventId = $giftEvent; amount = 10; donationFrequency = 1; donorTypeId = 2 }, 'Group Is Required.'),
        @([ordered]@{ eventId = $giftEvent; amount = 10; donationFrequency = 1; payment = $null }, 'Select A Payment Method Or Add A New One.'),
        @([ordered]@{ eventId = $giftEvent; amount = 10; donationFrequency = 3; effectiveFrom = (& $day 0); authorizedUntil = (& $day 13); recurringDays = '1000001'; payment = $null }, 'Select A Payment Method Or Add A New One.'),
        @([ordered]@{ eventId = $giftEvent; amount = 10; donationFrequency = 1; payment = [ordered]@{ paymentMethodId = $cardId; newPaymentMethod = (New-Card) } }, 'Select A Payment Method Or Add A New One.'))
    $answers = @(); $allOk = $true
    foreach ($case in $bad)
    {
        # every case names the donor's card except those that set payment = $null: there the field is left out of the body
        if (-not $case[0].Contains('payment')) { $case[0]['payment'] = $pay } elseif ($null -eq $case[0]['payment']) { $case[0].Remove('payment') }
        $r = Invoke-Api 'POST' 'Giving/SaveDonation' $case[0] $donorToken
        $ok = $r.Status -eq 400 -and $r.Errors -contains $case[1]
        if (-not $ok) { $allOk = $false }
        $answers += "$($r.Status) $($r.Errors -join '/')"
    }
    $after = Get-SqlValue "SELECT CONCAT(COUNT(*), '') FROM Donor.Donations WHERE DonorId = $donorId"
    Add-Case 'G3-10' 'Validation refusals (amount range and decimals, frequency, weekdays, day of month, Effective From in the past, range too short and above 5 years, scheduled date in the past, prayer above 200, category, organisation one-time, both targets, group missing; no payment method for a one-time and for a weekly donation, both a saved and a new method); nothing written' "18 x 400 with the message; $before rows" "$($answers -join '; '); $after rows" ($allOk -and $before -eq $after)

    $gb = Invoke-Api 'POST' 'Giving/SaveDonation' ([ordered]@{ eventId = $giftEvent; amount = 10; donationFrequency = 1; donorTypeId = 2; groupId = $groupB; payment = $pay }) $donorToken
    $cb = Invoke-Api 'POST' 'Giving/SaveDonation' ([ordered]@{ organizationId = $orgA; categoryId = $categoryB; amount = 10; donationFrequency = 1; payment = $pay }) $donorToken
    $ob = Invoke-Api 'POST' 'Giving/SaveDonation' ([ordered]@{ organizationId = $orgB; categoryId = $categoryB; amount = 10; donationFrequency = 1; payment = $pay }) $donorToken
    $eb = Invoke-Api 'POST' 'Giving/SaveDonation' ([ordered]@{ eventId = $eventB; amount = 10; donationFrequency = 1; payment = $pay }) $donorToken
    $pe = Invoke-Api 'POST' 'Giving/SaveDonation' ([ordered]@{ eventId = $plainEvent; amount = 10; donationFrequency = 1; payment = $pay }) $donorToken
    $card2 = New-Card; $card2.organizationId = $orgA
    $card2Id = [int](Invoke-Api 'POST' 'PaymentMethod/Add' $card2 $donor2Token).Data.paymentMethodId
    $fm = Invoke-Api 'POST' 'Giving/SaveDonation' ([ordered]@{ eventId = $giftEvent; amount = 10; donationFrequency = 1; payment = @{ paymentMethodId = $card2Id } }) $donorToken
    $after2 = Get-SqlValue "SELECT CONCAT(COUNT(*), '') FROM Donor.Donations WHERE DonorId = $donorId"
    Add-Case 'G3-11' 'Refused by the server: a group the donor has not joined; a category of B on a donation to A; organisation B; an event of B; a plain event; the saved method of another donor; nothing written' "404; 422 The Donation Details Are Not Valid.; 404; 404; 404; 404 (method $card2Id); $after rows" "$($gb.Status); $($cb.Status) $($cb.Message); $($ob.Status); $($eb.Status); $($pe.Status); $($fm.Status) (method $card2Id); $after2 rows" ($gb.Status -eq 404 -and $cb.Status -eq 422 -and $cb.Message -eq 'The Donation Details Are Not Valid.' -and $ob.Status -eq 404 -and $eb.Status -eq 404 -and $pe.Status -eq 404 -and $card2Id -gt 0 -and $fm.Status -eq 404 -and $after2 -eq $after)

    if ($RejectedBaseUrl)
    {
        $r = Invoke-Api 'POST' 'Giving/SaveDonation' ([ordered]@{ eventId = $giftEvent; amount = 15; donationFrequency = 1; payment = $pay }) $donorToken $RejectedBaseUrl
        $rejectedId = [int]$r.Data.donationId
        $row = Get-SqlValue "SELECT CONCAT(PaymentStatusId, '|', FailedReason, '|', CASE WHEN FailedOn IS NULL THEN 0 ELSE 1 END, '|', IsTransactionCompleted) FROM Donor.Donations WHERE DonationId = $([int]$r.Data.donationId)"
        Add-Case 'G3-12' 'One-time donation on the instance whose stub rejects: the donation keeps status 2 with the reason and the date' '422 Your Payment Was Rejected.; 2|Declined By The Payment Provider.|1|1' "$($r.Status) $($r.Message); $row" ($r.Status -eq 422 -and $r.Message -eq 'Your Payment Was Rejected.' -and $row -eq '2|Declined By The Payment Provider.|1|1')
    }
    else
    {
        $results.Add([pscustomobject]@{ Id = 'G3-12'; Case = 'One-time donation rejected by the stub'; Expected = 'needs -RejectedBaseUrl'; Actual = 'not run'; Status = 'Not Run' })
    }
    #endregion

    #region Payment
    # Payroc status updates on the webhook (contract v3): an ACH dispute code on a sale maps to Disputed (6), allowed from Funded (3)
    $dispute = [ordered]@{ TransRefID = $fundedRef; Transaction_Type = 1; Transaction_Data_Type = 1; ACH_Dispute_Code = 'R10'; Custom1 = $orgKey }
    $wp = Invoke-Webhook $dispute "not-the-key-$tag"
    $dispute.Custom1 = 'forged-org-key'
    $fk = Invoke-Webhook $dispute
    $dispute.Custom1 = $orgKey
    $nr = Invoke-Webhook ([ordered]@{ Transaction_Type = 1; Transaction_Data_Type = 0; Custom1 = $orgKey })
    $status = Get-SqlValue "SELECT CONCAT(PaymentStatusId, '|', (SELECT COUNT(*) FROM Donor.PaymentCallback WHERE ProviderReference = '$fundedRef')) FROM Donor.Donations WHERE DonationId = $fundedId"
    Add-Case 'G3-13' 'Webhook refusals (replace the signature cases of the removed signed callback): a wrong path key; a Custom1 that is not the OrgKey of A; no TransRefID; nothing applied or logged' "404; 403; 422; 3|0" "$($wp.Status); $($fk.Status); $($nr.Status); $status" ($wp.Status -eq 404 -and $fk.Status -eq 403 -and $nr.Status -eq 422 -and $status -eq '3|0')

    $r = Invoke-Webhook $dispute
    $state = Get-SqlValue "SELECT CONCAT(d.PaymentStatusId, '|', c.IsApplied, '|', c.ReceivedCount, '|', c.DonationId) FROM Donor.Donations AS d INNER JOIN Donor.PaymentCallback AS c ON c.ProviderReference = d.ProviderReference AND c.PaymentStatusId = 6 WHERE d.DonationId = $fundedId"
    Add-Case 'G3-14' 'Webhook (was the signed callback) Disputed (an ACH dispute code on the sale, 6) of the funded donation: applied once and logged' "200 Payment Status Updated.; 6|1|1|$fundedId" "$($r.Status) $($r.Message); $state" ($r.Status -eq 200 -and $r.Message -eq 'Payment Status Updated.' -and $state -eq "6|1|1|$fundedId")

    $r = Invoke-Webhook $dispute
    $state = Get-SqlValue "SELECT CONCAT(d.PaymentStatusId, '|', c.IsApplied, '|', c.ReceivedCount) FROM Donor.Donations AS d INNER JOIN Donor.PaymentCallback AS c ON c.ProviderReference = d.ProviderReference AND c.PaymentStatusId = 6 WHERE d.DonationId = $fundedId"
    Add-Case 'G3-15' 'The same webhook again: accepted, no second change, counted' '200 Payment Status Already Received.; 6|1|2' "$($r.Status) $($r.Message); $state" ($r.Status -eq 200 -and $r.Message -eq 'Payment Status Already Received.' -and $state -eq '6|1|2')

    $b = Invoke-Webhook ([ordered]@{ TransRefID = $orgRef; Transaction_Type = 1; Transaction_Data_Type = 1; ACH_Transaction_Status = 0; Custom1 = $orgKey })
    $u = Invoke-Webhook ([ordered]@{ TransRefID = "STUB-UNKNOWN-$tag"; Transaction_Type = 1; Transaction_Data_Type = 0; Custom1 = $orgKey })
    $i = Invoke-Webhook ([ordered]@{ TransRefID = $orgRef; Transaction_Type = 9; Transaction_Data_Type = 0; Custom1 = $orgKey })
    $state = Get-SqlValue "SELECT CONCAT(PaymentStatusId, '') FROM Donor.Donations WHERE DonationId = $orgDonationId"
    Add-Case 'G3-16' 'Webhooks not applied (were the refused signed callbacks): Funded back to New (an ACH status 0, backward) ignored; an unknown reference; a transaction type that maps to no status ignored; the donation stays Funded' '200 Payment Status Ignored.; 503 The Payment Is Not Known Yet.; 200 Payment Status Ignored.; 3' "$($b.Status) $($b.Message); $($u.Status) $($u.Message); $($i.Status) $($i.Message); $state" ($b.Status -eq 200 -and $b.Message -eq 'Payment Status Ignored.' -and $u.Status -eq 503 -and $u.Message -eq 'The Payment Is Not Known Yet.' -and $i.Status -eq 200 -and $i.Message -eq 'Payment Status Ignored.' -and $state -eq '3')
    #endregion

    #region Slice B: schedule edit and stop, My Giving, Failed Donations, money-pledge edit, Subscription Paid
    $weeklyId = [int]$planIds['G3-07']; $monthlyId = [int]$planIds['G3-08']; $annualId = [int]$planIds['G3-09']
    $r = Invoke-Api 'GET' "Giving/GetSchedule?scheduleId=$weeklyId" $null ''
    $a = Invoke-Api 'GET' 'Giving/GetSingleGiving' $null $adminToken
    $s = Invoke-Api 'PUT' 'Giving/StopSchedule' @{ scheduleId = $weeklyId; stopOn = (& $day 0) } $saToken
    $u = Invoke-Api 'GET' 'Giving/GetFailedDonations' $null ''
    $k = Invoke-Api 'GET' 'Giving/GetSchedule' $null $donorToken
    Add-Case 'G3-20' 'Slice B refusals: GetSchedule without a token; My Giving as an Admin; Stop as the retired SuperAdmin (no token); Failed Donations without a token; GetSchedule without a key' '401; 403; 401; 401; 400 Select A Recurring Donation Or A Money Pledge.' "$($r.Status); $($a.Status); $($s.Status); $($u.Status); $($k.Status) $($k.Errors -join '/')" ($r.Status -eq 401 -and $a.Status -eq 403 -and $s.Status -eq 401 -and $u.Status -eq 401 -and $k.Status -eq 400 -and $k.Errors -contains 'Select A Recurring Donation Or A Money Pledge.')

    $g = Invoke-Api 'GET' "Giving/GetSchedule?scheduleId=$weeklyId" $null $donorToken
    $p = Invoke-Api 'GET' "Giving/GetSchedule?donationId=$pledgeId" $null $donorToken
    $o = Invoke-Api 'GET' "Giving/GetSchedule?scheduleId=$weeklyId" $null $donor2Token
    $leak = $g.Raw -match 'providerOrganizationId|providerUserId|setup'
    Add-Case 'G3-21' 'Edit form of the weekly schedule and of the money pledge (by its donation); the weekly schedule as another donor' "200 3 1000001 editable True pledge False; 200 pledge True schedule $pledgeSchedule freq 2 40 $(& $day 10) 'E2E scheduled prayer'; 404; leak False" "$($g.Status) $($g.Data.schedule.donationFrequency) $($g.Data.schedule.recurringDays) editable $($g.Data.isEditable) pledge $($g.Data.schedule.isMoneyPledge); $($p.Status) pledge $($p.Data.schedule.isMoneyPledge) schedule $($p.Data.schedule.scheduleId) freq $($p.Data.schedule.donationFrequency) $($p.Data.schedule.amount) $("$($p.Data.schedule.transactionOn)".Substring(0, [Math]::Min(10, "$($p.Data.schedule.transactionOn)".Length))) '$($p.Data.schedule.prayerIntention)'; $($o.Status); leak $leak" ($g.Status -eq 200 -and [int]$g.Data.schedule.donationFrequency -eq 3 -and $g.Data.schedule.recurringDays -eq '1000001' -and $g.Data.isEditable -eq $true -and $g.Data.schedule.isMoneyPledge -eq $false -and $p.Status -eq 200 -and $p.Data.schedule.isMoneyPledge -eq $true -and [int]$p.Data.schedule.scheduleId -eq $pledgeSchedule -and [int]$p.Data.schedule.donationFrequency -eq 2 -and [decimal]$p.Data.schedule.amount -eq 40 -and "$($p.Data.schedule.transactionOn)".StartsWith((& $day 10)) -and $p.Data.schedule.prayerIntention -eq 'E2E scheduled prayer' -and $o.Status -eq 404 -and -not $leak)

    # one instalment of the weekly schedule is funded and one moved to yesterday (test data): both must survive the edit
    $marks = Get-SqlValue "DECLARE @f int = (SELECT TOP (1) DonationId FROM Donor.Donations WHERE RecurringTransactionId = $weeklyId ORDER BY TransactionOn); DECLARE @p int = (SELECT TOP (1) DonationId FROM Donor.Donations WHERE RecurringTransactionId = $weeklyId AND DonationId <> @f ORDER BY TransactionOn); UPDATE Donor.Donations SET PaymentStatusId = 3, ProviderReference = 'STUB-E2E-$tag' WHERE DonationId = @f; UPDATE Donor.Donations SET TransactionOn = DATEADD(DAY, -1, CAST(CAST(GETDATE() AS date) AS datetime)) WHERE DonationId = @p; SELECT CONCAT(@f, '|', @p);"
    $fundedInstalment = [int]$marks.Split('|')[0]; $pastInstalment = [int]$marks.Split('|')[1]
    $edit = [ordered]@{ amount = 11; donationFrequency = 3; effectiveFrom = (& $day 0); authorizedUntil = (& $day 20); recurringDays = '0010000'; prayerIntention = 'E2E updated prayer' }
    $before = Get-SqlValue "SELECT CONCAT(COUNT(*), '') FROM Donor.Donations WHERE RecurringTransactionId = $weeklyId"
    $x = Invoke-Api 'PUT' "Giving/UpdateSchedule?scheduleId=$weeklyId" $edit $donor2Token
    $after = Get-SqlValue "SELECT CONCAT(COUNT(*), '') FROM Donor.Donations WHERE RecurringTransactionId = $weeklyId"
    Add-Case 'G3-22' 'Update of the weekly schedule by another donor: refused, nothing changed' "404; $before rows" "$($x.Status); $after rows" ($x.Status -eq 404 -and $after -eq $before)

    $r = Invoke-Api 'PUT' "Giving/UpdateSchedule?scheduleId=$weeklyId" $edit $donorToken
    $expected = Get-ExpectedDates 3 $today $today.AddDays(20) '0010000' 0
    $state = Get-SqlValue "SELECT CONCAT((SELECT CONCAT(PaymentStatusId, ':', Amount) FROM Donor.Donations WHERE DonationId = $fundedInstalment AND RecurringTransactionId = $weeklyId), '|', (SELECT CONCAT(PaymentStatusId, ':', Amount) FROM Donor.Donations WHERE DonationId = $pastInstalment AND RecurringTransactionId = $weeklyId), '|', (SELECT STRING_AGG(CONVERT(char(10), TransactionOn, 23), ',') WITHIN GROUP (ORDER BY TransactionOn) FROM Donor.Donations WHERE RecurringTransactionId = $weeklyId AND DonationId NOT IN ($fundedInstalment, $pastInstalment)), '|', (SELECT CONCAT(RTRIM(RecurringDays), ':', Amount, ':', IsDeleted) FROM dbo.RecurringTransactions WHERE RecurringTransactionId = $weeklyId), '|', (SELECT STRING_AGG(PrayerIntention, ',') FROM Donor.Prayers WHERE ScheduleId = $weeklyId))"
    Add-Case 'G3-23' 'Update the weekly schedule in place (Wednesdays, today to today + 20, 11.00): same schedule id; the funded and the past instalments kept; only the open future ones replaced; prayer replaced' "200 Updated successfully. schedule $weeklyId; 3:10.00|7:10.00|$expected|0010000:11.00:0|E2E updated prayer" "$($r.Status) $($r.Message) schedule $($r.Data.scheduleId); $state" ($r.Status -eq 200 -and $r.Message -eq 'Updated successfully.' -and [int]$r.Data.scheduleId -eq $weeklyId -and $state -eq "3:10.00|7:10.00|$expected|0010000:11.00:0|E2E updated prayer")

    $dates = @(Invoke-Sql "SELECT CONVERT(char(10), TransactionOn, 23) FROM Donor.Donations WHERE RecurringTransactionId = $monthlyId ORDER BY TransactionOn" | Where-Object { $_ -and $_.Trim() } | ForEach-Object { $_.Trim() })
    $stopOn = $dates[1]
    $x = Invoke-Api 'PUT' 'Giving/StopSchedule' @{ scheduleId = $monthlyId; stopOn = $stopOn; comments = 'E2E stop' } $donor2Token
    $pastStop = Invoke-Api 'PUT' 'Giving/StopSchedule' @{ scheduleId = $monthlyId; stopOn = (& $day -1) } $donorToken
    $r = Invoke-Api 'PUT' 'Giving/StopSchedule' @{ scheduleId = $monthlyId; stopOn = $stopOn; comments = 'E2E stop' } $donorToken
    $expectedStatuses = ($dates | ForEach-Object { if ($_ -lt $stopOn) { '7:0' } else { '4:1' } }) -join ','
    $state = Get-SqlValue "SELECT CONCAT((SELECT STRING_AGG(CONCAT(PaymentStatusId, ':', CAST(IsRecurringstopped AS int)), ',') WITHIN GROUP (ORDER BY TransactionOn) FROM Donor.Donations WHERE RecurringTransactionId = $monthlyId), '|', (SELECT CONCAT(CAST(IsRecurringstopped AS int), ':', CONVERT(char(10), RecurringStoppedOn, 23), ':', RecurringStopedPurpose) FROM dbo.RecurringTransactions WHERE RecurringTransactionId = $monthlyId))"
    $again = Invoke-Api 'PUT' 'Giving/StopSchedule' @{ scheduleId = $monthlyId; stopOn = $stopOn } $donorToken
    $editStopped = Invoke-Api 'PUT' "Giving/UpdateSchedule?scheduleId=$monthlyId" ([ordered]@{ amount = 20; donationFrequency = 4; effectiveFrom = (& $day 0); authorizedUntil = $today.AddMonths(2).ToString('yyyy-MM-dd'); recurringDate = 15 }) $donorToken
    Add-Case 'G3-24' 'Stop the monthly schedule on its second instalment: as another donor 404; Stop On in the past 400; only the open instalments on or after Stop On cancelled, the date and comment recorded; a second stop 422; an edit of the stopped schedule 422' "404; 400 Stop On Cannot Be Before Today.; 200 Recurring Stopped Successfully.; $expectedStatuses|1:$($stopOn):E2E stop; 422 This Recurring Donation Is Already Stopped.; 422 This Donation Can No Longer Be Changed." "$($x.Status); $($pastStop.Status) $($pastStop.Errors -join '/'); $($r.Status) $($r.Message); $state; $($again.Status) $($again.Message); $($editStopped.Status) $($editStopped.Message)" ($x.Status -eq 404 -and $pastStop.Status -eq 400 -and $pastStop.Errors -contains 'Stop On Cannot Be Before Today.' -and $r.Status -eq 200 -and $r.Message -eq 'Recurring Stopped Successfully.' -and $state -eq "$expectedStatuses|1:$($stopOn):E2E stop" -and $again.Status -eq 422 -and $again.Message -eq 'This Recurring Donation Is Already Stopped.' -and $editStopped.Status -eq 422 -and $editStopped.Message -eq 'This Donation Can No Longer Be Changed.')

    # in-hand rows of the donor: cash 7.50 and a cheque of 250.00 rejected by the Admin
    $c1 = (Invoke-Api 'POST' 'InHand/Create' @{ isNewDonor = $false; donorTypeId = 1; donorId = $donorId; isOrgDonation = $false; eventId = $giftEvent; donationTypeId = 1; amount = 7.50; description = 'E2E cash' } $adminToken)
    $c2 = (Invoke-Api 'POST' 'InHand/Create' @{ isNewDonor = $false; donorTypeId = 1; donorId = $donorId; isOrgDonation = $false; eventId = $giftEvent; donationTypeId = 3; amount = 250; chequeNumber = '000777'; accountNumber = '12345678901234567'; chequeDate = (& $day 1) } $adminToken)
    $chequeId = [int](Get-SqlValue "SELECT TOP (1) q.Ref_InHandChequeId FROM Donor.Ref_InHandChequeDetails AS q INNER JOIN Donor.InKindOrCashInHand AS h ON h.InHandId = q.Ref_InHandId WHERE h.DonatedDonorId = $donorId ORDER BY q.Ref_InHandChequeId DESC")
    $rj = Invoke-Api 'PUT' 'Donation/SetChequeStatus' @{ chequeId = $chequeId; approve = $false; reason = 'E2E bounced' } $adminToken
    $online = Get-SqlValue "SELECT CONCAT(COUNT(*), '|', ISNULL(SUM(Amount), 0)) FROM Donor.Donations WHERE DonorId = $donorId AND DonorTypeId = 1 AND DonationFequency <= 1 AND IsDeleted = 0"
    $expectedCount = [int]$online.Split('|')[0] + 2; $expectedAmount = [decimal]$online.Split('|')[1] + 257.50
    $all = Invoke-Api 'GET' 'Giving/GetSingleGiving?pageSize=100' $null $donorToken
    $page = Invoke-Api 'GET' 'Giving/GetSingleGiving?pageSize=1&pageNumber=2' $null $donorToken
    $hand = Invoke-Api 'GET' 'Giving/GetSingleGiving?isOnline=false' $null $donorToken
    $chq = Invoke-Api 'GET' 'Giving/GetSingleGiving?donationTypeId=3' $null $donorToken
    $funded = Invoke-Api 'GET' 'Giving/GetSingleGiving?statusGroupId=2&isOnline=false' $null $donorToken
    $grp = Invoke-Api 'GET' 'Giving/GetSingleGiving?donorTypeId=2' $null $donorToken
    $other = Invoke-Api 'GET' 'Giving/GetSingleGiving' $null $donor2Token
    $chqRow = @($chq.Data.items)[0]
    Add-Case 'G3-25' 'My Giving single: all rows of the donor (online one-time + cash + cheque) with the total; page 2 of size 1; in hand only; cheques only (Rejected, Cancelled group); in-hand Funded; group donations (the 12.34 of the joined group); another donor sees none' "200 $expectedCount $expectedAmount; 1 item of $expectedCount; 2 257.50; 1 Rejected 3 000777; 1 7.50; 1 12.34 E2E Family $tag; 0" "in hand $($c1.Status) $($c1.Message) $($c1.Errors -join '/') / $($c2.Status) $($c2.Message) $($c2.Errors -join '/') / reject $($rj.Status); $($all.Status) $($all.Data.totalCount) $($all.Data.totalAmount); $(@($page.Data.items).Count) item of $($page.Data.totalCount); $($hand.Data.totalCount) $($hand.Data.totalAmount); $($chq.Data.totalCount) $($chqRow.statusName) $($chqRow.statusGroupId) $($chqRow.chequeNumber); $($funded.Data.totalCount) $($funded.Data.totalAmount); $($grp.Data.totalCount) $($grp.Data.totalAmount) $(@($grp.Data.items)[0].groupName); $($other.Data.totalCount)" ($rj.Status -eq 200 -and $all.Status -eq 200 -and [int]$all.Data.totalCount -eq $expectedCount -and [decimal]$all.Data.totalAmount -eq $expectedAmount -and @($page.Data.items).Count -eq 1 -and [int]$page.Data.totalCount -eq $expectedCount -and [int]$hand.Data.totalCount -eq 2 -and [decimal]$hand.Data.totalAmount -eq 257.50 -and [int]$chq.Data.totalCount -eq 1 -and $chqRow.statusName -eq 'Rejected' -and [int]$chqRow.statusGroupId -eq 3 -and $chqRow.chequeNumber -eq '000777' -and [int]$funded.Data.totalCount -eq 1 -and [decimal]$funded.Data.totalAmount -eq 7.50 -and [int]$grp.Data.totalCount -eq 1 -and [decimal]$grp.Data.totalAmount -eq 12.34 -and @($grp.Data.items)[0].groupName -eq "E2E Family $tag" -and [int]$other.Data.totalCount -eq 0)

    $act = Invoke-Api 'GET' 'Giving/GetRecurringGiving?pageSize=50' $null $donorToken
    $ina = Invoke-Api 'GET' 'Giving/GetRecurringGiving?isActive=false&pageSize=50' $null $donorToken
    $activeIds = @($act.Data.items | ForEach-Object { [int]$_.scheduleId })
    $inactiveIds = @($ina.Data.items | ForEach-Object { [int]$_.scheduleId })
    $weeklyRow = @($act.Data.items | Where-Object { [int]$_.scheduleId -eq $weeklyId })[0]
    $pledgeRow = @($act.Data.items | Where-Object { [int]$_.scheduleId -eq $pledgeSchedule })[0]
    $weeklyStatuses = @($weeklyRow.instalments | ForEach-Object { [int]$_.paymentStatusId } | Sort-Object -Unique) -join ','
    Add-Case 'G3-26' 'My Giving recurring: active = the weekly, annual and pledge schedules (the pledge with frequency 2, not "Weekly"); the weekly one shows its funded instalment (defect 13); inactive = the stopped monthly schedule' "active [$weeklyId,$annualId,$pledgeSchedule] not $monthlyId; weekly statuses 3,7 paid 1; pledge frequency 2; inactive has $monthlyId" "active [$($activeIds -join ',')]; weekly statuses $weeklyStatuses paid $($weeklyRow.paidCount); pledge frequency $($pledgeRow.donationFrequency); inactive [$($inactiveIds -join ',')]" ($act.Status -eq 200 -and $activeIds -contains $weeklyId -and $activeIds -contains $annualId -and $activeIds -contains $pledgeSchedule -and $activeIds -notcontains $monthlyId -and $weeklyStatuses -eq '3,7' -and [int]$weeklyRow.paidCount -eq 1 -and [int]$pledgeRow.donationFrequency -eq 2 -and $inactiveIds -contains $monthlyId -and $inactiveIds -notcontains $weeklyId)

    $fo = Invoke-Api 'GET' 'Giving/GetFailedDonations?listKind=1' $null $donorToken
    $fc = Invoke-Api 'GET' 'Giving/GetFailedDonations?listKind=2' $null $donorToken
    $fx = Invoke-Api 'GET' 'Giving/GetFailedDonations?listKind=1' $null $donor2Token
    $onlineFailed = @($fo.Data.items | Where-Object { [int]$_.recordId -eq $rejectedId })
    $chequeFailed = @($fc.Data.items)[0]
    if ($RejectedBaseUrl)
    {
        Add-Case 'G3-27' 'Failed Donations: the donation rejected by the stub (5197) with its reason and date; the rejected cheque with its reason; nothing for another donor' "1 Declined By The Payment Provider. 15.00 dated; 1 000777 E2E bounced 250.00; 0" "$($fo.Data.totalCount) $($onlineFailed[0].failedReason) $($onlineFailed[0].amount) $([bool]$onlineFailed[0].failedOn); $($fc.Data.totalCount) $($chequeFailed.chequeNumber) $($chequeFailed.failedReason) $($chequeFailed.amount); $($fx.Data.totalCount)" ($fo.Status -eq 200 -and [int]$fo.Data.totalCount -eq 1 -and $onlineFailed.Count -eq 1 -and $onlineFailed[0].failedReason -eq 'Declined By The Payment Provider.' -and [decimal]$onlineFailed[0].amount -eq 15 -and [bool]$onlineFailed[0].failedOn -and [int]$fc.Data.totalCount -eq 1 -and $chequeFailed.chequeNumber -eq '000777' -and $chequeFailed.failedReason -eq 'E2E bounced' -and [decimal]$chequeFailed.amount -eq 250 -and [int]$fx.Data.totalCount -eq 0)
    }
    else
    {
        $results.Add([pscustomobject]@{ Id = 'G3-27'; Case = 'Failed Donations (needs the rejected donation of G3-12)'; Expected = 'needs -RejectedBaseUrl'; Actual = 'not run'; Status = 'Not Run' })
    }

    $mine = Invoke-Api 'GET' 'Commitment/GetMine?pageSize=50' $null $donorToken
    $listed = @($mine.Data.items | Where-Object { [int]$_.donationId -eq $pledgeId }).Count
    $x = Invoke-Api 'PUT' "Giving/UpdateSchedule?donationId=$pledgeId" ([ordered]@{ amount = 45; donationFrequency = 1; payment = $pay }) $donor2Token
    $np = Invoke-Api 'PUT' "Giving/UpdateSchedule?donationId=$pledgeId" ([ordered]@{ amount = 45; donationFrequency = 1 }) $donorToken
    $r = Invoke-Api 'PUT' "Giving/UpdateSchedule?donationId=$pledgeId" ([ordered]@{ amount = 45; donationFrequency = 2; transactionOn = (& $day 12); prayerIntention = 'E2E pledge prayer' }) $donorToken
    $moved =Get-SqlValue "SELECT CONCAT(d.DonationFequency, '|', d.Amount, '|', CONVERT(char(10), d.TransactionOn, 23), '|', d.RecurringTransactionId, '|', d.PaymentStatusId, '|', CONVERT(char(10), t.EffectiveFrom, 23), '|', (SELECT COUNT(*) FROM Donor.Donations AS x WHERE x.RecurringTransactionId = t.RecurringTransactionId)) FROM Donor.Donations AS d INNER JOIN dbo.RecurringTransactions AS t ON t.RecurringTransactionId = d.RecurringTransactionId WHERE d.DonationId = $pledgeId"
    Add-Case 'G3-28' 'Money pledge listed on My Commitments; edited by another donor 404; paid now without a payment method 400; moved in place to today + 12 with 45.00 (same donation, its schedule follows)' "1; 404; 400 Select A Payment Method Or Add A New One.; 200 Updated successfully.; 2|45.00|$(& $day 12)|$pledgeSchedule|7|$(& $day 12)|1" "$listed; $($x.Status); $($np.Status) $($np.Errors -join '/'); $($r.Status) $($r.Message); $moved" ($listed -eq 1 -and $x.Status -eq 404 -and $np.Status -eq 400 -and $np.Errors -contains 'Select A Payment Method Or Add A New One.' -and $r.Status -eq 200 -and $r.Message -eq 'Updated successfully.' -and $moved -eq "2|45.00|$(& $day 12)|$pledgeSchedule|7|$(& $day 12)|1")

    $r = Invoke-Api 'PUT' "Giving/UpdateSchedule?donationId=$pledgeId" ([ordered]@{ amount = 45; donationFrequency = 1; prayerIntention = 'E2E pledge prayer'; payment = $pay }) $donorToken
    $paid = Get-SqlValue "SELECT CONCAT(d.DonationFequency, '|', d.PaymentStatusId, '|', ISNULL(d.RecurringTransactionId, 0), '|', LEFT(d.ProviderReference, 5), '|', (SELECT CAST(IsDeleted AS int) FROM dbo.RecurringTransactions WHERE RecurringTransactionId = $pledgeSchedule), '|', (SELECT COUNT(*) FROM Donor.Prayers AS p WHERE p.DonationId = d.DonationId AND p.ScheduleId IS NULL)) FROM Donor.Donations AS d WHERE d.DonationId = $pledgeId"
    $mine = Invoke-Api 'GET' 'Commitment/GetMine?pageSize=50' $null $donorToken
    $listed = @($mine.Data.items | Where-Object { [int]$_.donationId -eq $pledgeId }).Count
    $again = Invoke-Api 'GET' "Giving/GetSchedule?donationId=$pledgeId" $null $donorToken
    Add-Case 'G3-29' 'Money pledge changed to One Time (Immediate): paid now through the gateway (Funded), the same donation becomes one-time, its emptied schedule is marked deleted, the prayer keyed by the donation; gone from My Commitments; no longer editable as a pledge' "200 Your Payment Has Been Processed Successfully. status 3; 1|3|0|STUB-|1|1; 0; 404" "$($r.Status) $($r.Message) status $($r.Data.paymentStatusId); $paid; $listed; $($again.Status)" ($r.Status -eq 200 -and $r.Message -eq 'Your Payment Has Been Processed Successfully.' -and [int]$r.Data.paymentStatusId -eq 3 -and $paid -eq '1|3|0|STUB-|1|1' -and $listed -eq 0 -and $again.Status -eq 404)

    $sub = Invoke-Api 'GET' 'Subscription/GetList' $null $donorToken
    $card = @($sub.Data.organizations | Where-Object { [int]$_.organizationId -eq $orgA })[0]
    $paidSql = Get-SqlValue "SELECT CONCAT(ISNULL(SUM(x.Amount), 0), '') FROM Donor.fn_OrganizationDonation($orgA) AS x WHERE x.DonorId = $donorId AND x.IsOrgDonation = 1"
    $leak = $sub.Raw -match 'providerOrganizationId|providerUserId|hasDmsAccess'
    Add-Case 'G3-30' 'Subscription card of organisation A: Paid equals Donor.fn_OrganizationDonation (the donor''s counted organisation donations: 12.34 + 5.00), Donate shown (DMS access, stub ready), no provider id in the answer' "200 paid $paidSql canDonate True leak False" "$($sub.Status) paid $($card.paidAmount) canDonate $($card.canDonate) leak $leak" ($sub.Status -eq 200 -and [decimal]$card.paidAmount -eq [decimal]$paidSql -and [decimal]$paidSql -eq 17.34 -and $card.canDonate -eq $true -and -not $leak)
    #endregion

    #region Slice C: My Wishlist
    $wishForm = [ordered]@{}; foreach ($k in $giftForm.Keys) { $wishForm[$k] = $giftForm[$k] }; $wishForm.eventName = "E2E Wish $tag"; $wishForm.items = @()
    $wishEvent = [int](Invoke-Api 'POST' 'Event/Create' $wishForm $adminToken).Data.eventId

    $r = Invoke-Api 'GET' 'Wishlist/GetList' $null ''
    $a = Invoke-Api 'GET' 'Wishlist/GetList' $null $adminToken
    $s = Invoke-Api 'POST' 'Wishlist/Add' @{ eventId = $giftEvent } $saToken
    $p = Invoke-Api 'POST' 'Wishlist/Pay' @{ lines = @(@{ eventId = $giftEvent; amount = 5; donorTypeId = 1 }) } $adminToken
    Add-Case 'G3-40' 'Wishlist refusals by role: the list without a token; the list as an Admin; an add as the retired SuperAdmin (no token); a payment as an Admin (Donor only)' '401; 403; 401; 403' "$($r.Status); $($a.Status); $($s.Status); $($p.Status)" ($r.Status -eq 401 -and $a.Status -eq 403 -and $s.Status -eq 401 -and $p.Status -eq 403)

    $add = Invoke-Api 'POST' 'Wishlist/Add' @{ eventId = $giftEvent } $donorToken
    $again = Invoke-Api 'POST' 'Wishlist/Add' @{ eventId = $giftEvent } $donorToken
    $plain = Invoke-Api 'POST' 'Wishlist/Add' @{ eventId = $plainEvent } $donorToken
    $other = Invoke-Api 'POST' 'Wishlist/Add' @{ eventId = $eventB } $donorToken
    $zero = Invoke-Api 'POST' 'Wishlist/Add' @{ eventId = 0 } $donorToken
    $giftRow = [int]$add.Data.wishlistId
    $pairs = Get-SqlValue "SELECT CONCAT(COUNT(*), '|', SUM(CASE WHEN IsDeleted = 0 THEN 1 ELSE 0 END)) FROM Donor.MyWishlist WHERE DonorId = $donorId AND EventId = $giftEvent"
    Add-Case 'G3-41' 'Wishlist add: the fund-raising event of A; the same event again (idempotent, AlreadyAdded); a plain event; an event of B; no event' "201 Added To Wishlist Successfully.; 200 Already Added To Wishlist. same row; 404; 404; 400; rows 1|1" "$($add.Status) $($add.Message); $($again.Status) $($again.Message) same row $([int]$again.Data.wishlistId -eq $giftRow); $($plain.Status); $($other.Status); $($zero.Status); rows $pairs" ($add.Status -eq 201 -and $add.Message -eq 'Added To Wishlist Successfully.' -and $again.Status -eq 200 -and $again.Message -eq 'Already Added To Wishlist.' -and [int]$again.Data.wishlistId -eq $giftRow -and $plain.Status -eq 404 -and $other.Status -eq 404 -and $zero.Status -eq 400 -and $pairs -eq '1|1')

    $foreign = Invoke-Api 'DELETE' "Wishlist/Remove?wishlistId=$giftRow" $null $donor2Token
    $stillListed = Get-SqlValue "SELECT CONCAT(IsDeleted, '') FROM Donor.MyWishlist WHERE WishlistId = $giftRow"
    $removed = Invoke-Api 'DELETE' "Wishlist/Remove?wishlistId=$giftRow" $null $donorToken
    $removedAgain = Invoke-Api 'DELETE' "Wishlist/Remove?wishlistId=$giftRow" $null $donorToken
    $restored = Invoke-Api 'POST' 'Wishlist/Add' @{ eventId = $giftEvent } $donorToken
    $pairs = Get-SqlValue "SELECT CONCAT(COUNT(*), '|', SUM(CASE WHEN IsDeleted = 0 THEN 1 ELSE 0 END)) FROM Donor.MyWishlist WHERE DonorId = $donorId AND EventId = $giftEvent"
    Add-Case 'G3-42' 'Wishlist remove: of another donor''s row refused (the row stays); own row removed; removed again 404; the add restores the same row (no second row)' "404 listed 0; 200 Removed Successfully.; 404; 201 same row; rows 1|1" "$($foreign.Status) listed $stillListed; $($removed.Status) $($removed.Message); $($removedAgain.Status); $($restored.Status) same row $([int]$restored.Data.wishlistId -eq $giftRow); rows $pairs" ($foreign.Status -eq 404 -and $stillListed -eq '0' -and $removed.Status -eq 200 -and $removed.Message -eq 'Removed Successfully.' -and $removedAgain.Status -eq 404 -and $restored.Status -eq 201 -and [int]$restored.Data.wishlistId -eq $giftRow -and $pairs -eq '1|1')

    [void](Invoke-Api 'POST' 'Wishlist/Add' @{ eventId = $wishEvent } $donorToken)
    $list = Invoke-Api 'GET' 'Wishlist/GetList?pageNumber=1&pageSize=10&sortBy=event' $null $donorToken
    $count = Invoke-Api 'GET' 'Wishlist/GetCount' $null $donorToken
    $giftItem = @($list.Data.items | Where-Object { [int]$_.eventId -eq $giftEvent })[0]
    $raisedSql = Get-SqlValue "SELECT CONCAT(ISNULL(SUM(x.Amount), 0), '') FROM Donor.fn_OrganizationDonation($orgA) AS x WHERE x.EventId = $giftEvent AND x.IsOrgDonation = 0"
    $leak = $list.Raw -match 'providerOrganizationId|providerUserId|isAvailable'
    $listGroups = @($list.Data.groups | ForEach-Object { [int]$_.groupId })
    $otherCount = Invoke-Api 'GET' 'Wishlist/GetCount' $null $donor2Token
    Add-Case 'G3-43' 'Wishlist list and count: both events, sorted by name, Goal 1000, Raised = Donor.fn_OrganizationDonation of the event, Pay possible, the joined group, no provider id; the count; another donor has none' "200 2 [E2E Gift.., E2E Wish..] goal 1000 raised $raisedSql canPay True groups [$groupA] leak False; count 2; other 0" "$($list.Status) $($list.Data.totalCount) [$(@($list.Data.items | ForEach-Object { $_.eventName }) -join ', ')] goal $($giftItem.goalAmount) raised $($giftItem.raisedAmount) canPay $($giftItem.canPay) groups [$($listGroups -join ',')] leak $leak; count $($count.Data.wishlistCount); other $($otherCount.Data.wishlistCount)" ($list.Status -eq 200 -and [int]$list.Data.totalCount -eq 2 -and @($list.Data.items)[0].eventName -eq "E2E Giving $tag" -and [decimal]$giftItem.goalAmount -eq 1000 -and [decimal]$giftItem.raisedAmount -eq [decimal]$raisedSql -and $giftItem.canPay -eq $true -and $listGroups.Count -eq 1 -and $listGroups[0] -eq $groupA -and -not $leak -and [int]$count.Data.wishlistCount -eq 2 -and [int]$otherCount.Data.wishlistCount -eq 0)

    $before = Get-SqlValue "SELECT CONCAT(COUNT(*), '') FROM Donor.Donations WHERE DonorId = $donorId"
    $pay = Invoke-Api 'POST' 'Wishlist/Pay' @{ lines = @(@{ eventId = $giftEvent; amount = 25.5; donorTypeId = 1 }, @{ eventId = $wishEvent; amount = 30; donorTypeId = 2; groupId = $groupA }) } $donorToken
    $rows = @($pay.Data.rows)
    $saved = Get-SqlValue "SELECT STRING_AGG(CONCAT(d.EventId, ':', d.DonationFequency, ':', d.PaymentStatusId, ':', d.Amount, ':', d.DonorTypeId, ':', d.DonatedBy, ':', d.DonateToOrgId, ':', LEFT(d.ProviderReference, 5)), ',') WITHIN GROUP (ORDER BY d.DonationId) FROM Donor.Donations AS d WHERE d.DonationId IN ($([int]$rows[0].donationId), $([int]$rows[1].donationId)) AND d.DonorId = $donorId"
    Add-Case 'G3-44' 'Wishlist Pay of two rows (25.50 as the donor, 30.00 as the joined group): each saved as a one-time donation of the event''s organisation and charged to the donor''s Primary method of that organisation, Funded; the summary per row (event, amount, status, details); the total' "201 Your Payment Has Been Processed Successfully.; E2E Giving $tag 25.5 3 Your Payment Has Been Processed Successfully. | E2E Wish $tag 30 3; total 55.5; $giftEvent:1:3:25.50:1:$($donorId):$($orgA):STUB-,$($wishEvent):1:3:30.00:2:$($groupA):$($orgA):STUB-" "$($pay.Status) $($pay.Message); $($rows[0].eventName) $($rows[0].amount) $($rows[0].paymentStatusId) $($rows[0].paymentDetails) | $($rows[1].eventName) $($rows[1].amount) $($rows[1].paymentStatusId); total $($pay.Data.totalAmount); $saved" ($pay.Status -eq 201 -and $pay.Message -eq 'Your Payment Has Been Processed Successfully.' -and $rows.Count -eq 2 -and $rows[0].eventName -eq "E2E Giving $tag" -and [decimal]$rows[0].amount -eq 25.5 -and [int]$rows[0].paymentStatusId -eq 3 -and $rows[0].paymentDetails -eq 'Your Payment Has Been Processed Successfully.' -and $rows[1].eventName -eq "E2E Wish $tag" -and [int]$rows[1].paymentStatusId -eq 3 -and [decimal]$pay.Data.totalAmount -eq 55.5 -and $saved -eq "$($giftEvent):1:3:25.50:1:$($donorId):$($orgA):STUB-,$($wishEvent):1:3:30.00:2:$($groupA):$($orgA):STUB-")

    if ($RejectedBaseUrl)
    {
        $rej = Invoke-Api 'POST' 'Wishlist/Pay' @{ lines = @(@{ eventId = $giftEvent; amount = 12.25; donorTypeId = 1 }, @{ eventId = $wishEvent; amount = 7; donorTypeId = 1 }) } $donorToken $RejectedBaseUrl
        $rejRows = @($rej.Data.rows)
        $stored = Get-SqlValue "SELECT STRING_AGG(CONCAT(d.PaymentStatusId, ':', d.FailedReason, ':', CASE WHEN d.FailedOn IS NULL THEN 0 ELSE 1 END), ',') WITHIN GROUP (ORDER BY d.DonationId) FROM Donor.Donations AS d WHERE d.DonationId IN ($([int]$rejRows[0].donationId), $([int]$rejRows[1].donationId)) AND d.DonorId = $donorId"
        Add-Case 'G3-45' 'Wishlist Pay of two rows on the instance whose stub rejects: 422 with the summary, each row Rejected with the provider''s reason; stored with status 2, FailedReason and FailedOn' '422 Your Payment Was Rejected.; 2 Declined By The Payment Provider. x2; 2:Declined By The Payment Provider.:1,2:Declined By The Payment Provider.:1' "$($rej.Status) $($rej.Message); $(@($rejRows | ForEach-Object { "$($_.paymentStatusId) $($_.paymentDetails)" }) -join ' / '); $stored" ($rej.Status -eq 422 -and $rej.Message -eq 'Your Payment Was Rejected.' -and $rejRows.Count -eq 2 -and @($rejRows | Where-Object { [int]$_.paymentStatusId -eq 2 -and $_.paymentDetails -eq 'Declined By The Payment Provider.' }).Count -eq 2 -and $stored -eq '2:Declined By The Payment Provider.:1,2:Declined By The Payment Provider.:1')
    }
    else
    {
        $results.Add([pscustomobject]@{ Id = 'G3-45'; Case = 'Wishlist Pay rejected by the stub'; Expected = 'needs -RejectedBaseUrl'; Actual = 'not run'; Status = 'Not Run' })
    }

    $before = Get-SqlValue "SELECT CONCAT(COUNT(*), '') FROM Donor.Donations WHERE DonorId = $donorId"
    $low = Invoke-Api 'POST' 'Wishlist/Pay' @{ lines = @(@{ eventId = $giftEvent; amount = 0.99; donorTypeId = 1 }) } $donorToken
    $dec = Invoke-Api 'POST' 'Wishlist/Pay' @{ lines = @(@{ eventId = $giftEvent; amount = 10.555; donorTypeId = 1 }) } $donorToken
    $twice = Invoke-Api 'POST' 'Wishlist/Pay' @{ lines = @(@{ eventId = $giftEvent; amount = 10; donorTypeId = 1 }, @{ eventId = $giftEvent; amount = 11; donorTypeId = 1 }) } $donorToken
    $none = Invoke-Api 'POST' 'Wishlist/Pay' @{ lines = @() } $donorToken
    $groupNotOwned = Invoke-Api 'POST' 'Wishlist/Pay' @{ lines = @(@{ eventId = $giftEvent; amount = 10; donorTypeId = 1 }, @{ eventId = $wishEvent; amount = 10; donorTypeId = 2; groupId = $groupB }) } $donorToken
    $notCaller = Invoke-Api 'POST' 'Wishlist/Pay' @{ lines = @(@{ eventId = $eventB; amount = 10; donorTypeId = 1 }) } $donorToken
    $after = Get-SqlValue "SELECT CONCAT(COUNT(*), '') FROM Donor.Donations WHERE DonorId = $donorId"
    Add-Case 'G3-46' 'Wishlist Pay refused before anything is charged: 0.99; three decimals; the same event twice; no row; a group the donor has not joined (with a valid first row); an event of B; nothing written' "400 Amount Must Be Between 1.00 And 999,999.99.; 400 Amount Can Have At Most Two Decimals.; 400 An Event Can Be Paid Only Once.; 400 Select Between 1 And 50 Events To Pay.; 404; 404; $before rows" "$($low.Status) $($low.Errors -join '/'); $($dec.Status) $($dec.Errors -join '/'); $($twice.Status) $($twice.Errors -join '/'); $($none.Status) $($none.Errors -join '/'); $($groupNotOwned.Status); $($notCaller.Status); $after rows" ($low.Status -eq 400 -and $low.Errors -contains 'Amount Must Be Between 1.00 And 999,999.99.' -and $dec.Status -eq 400 -and $dec.Errors -contains 'Amount Can Have At Most Two Decimals.' -and $twice.Status -eq 400 -and $twice.Errors -contains 'An Event Can Be Paid Only Once.' -and $none.Status -eq 400 -and $none.Errors -contains 'Select Between 1 And 50 Events To Pay.' -and $groupNotOwned.Status -eq 404 -and $notCaller.Status -eq 404 -and $after -eq $before)

    if ($NotReadyBaseUrl)
    {
        $nrList = Invoke-Api 'GET' 'Wishlist/GetList' $null $donorToken $NotReadyBaseUrl
        $nrPay = Invoke-Api 'POST' 'Wishlist/Pay' @{ lines = @(@{ eventId = $giftEvent; amount = 10; donorTypeId = 1 }) } $donorToken $NotReadyBaseUrl
        $after2 = Get-SqlValue "SELECT CONCAT(COUNT(*), '') FROM Donor.Donations WHERE DonorId = $donorId"
        Add-Case 'G3-47' 'Wishlist on the instance whose organisations cannot take payments: every row shows Pay not possible; Pay refused, nothing written' "200 canPay False; 422 Online Payment Is Not Available For This Organization.; $after rows" "$($nrList.Status) canPay $(@($nrList.Data.items | ForEach-Object { $_.canPay }) -join ','); $($nrPay.Status) $($nrPay.Message); $after2 rows" ($nrList.Status -eq 200 -and @($nrList.Data.items | Where-Object { $_.canPay -eq $true }).Count -eq 0 -and $nrPay.Status -eq 422 -and $nrPay.Message -eq 'Online Payment Is Not Available For This Organization.' -and $after2 -eq $after)
    }
    else
    {
        $results.Add([pscustomobject]@{ Id = 'G3-47'; Case = 'Wishlist Pay to an organisation that cannot take payments'; Expected = 'needs -NotReadyBaseUrl'; Actual = 'not run'; Status = 'Not Run' })
    }

    # donor 2's only card of A (G3-11) loses its Primary flag (test data): Pay has no method to charge
    $noPrimary = Get-SqlValue "UPDATE m SET IsPrimary = 0 FROM Donor.PaymentMethod AS m INNER JOIN dbo.UserDetails AS u ON u.UserId = m.DonorId WHERE u.Email = '$($mail.donor2)'; SELECT CONCAT(@@ROWCOUNT, '')"
    $before = Get-SqlValue "SELECT CONCAT(COUNT(*), '') FROM Donor.Donations AS d INNER JOIN dbo.UserDetails AS u ON u.UserId = d.DonorId WHERE u.Email = '$($mail.donor2)'"
    $np = Invoke-Api 'POST' 'Wishlist/Pay' @{ lines = @(@{ eventId = $giftEvent; amount = 10; donorTypeId = 1 }) } $donor2Token
    $after = Get-SqlValue "SELECT CONCAT(COUNT(*), '') FROM Donor.Donations AS d INNER JOIN dbo.UserDetails AS u ON u.UserId = d.DonorId WHERE u.Email = '$($mail.donor2)'"
    Add-Case 'G3-48' 'Wishlist Pay of a donor without a Primary method of the event''s organisation: refused, nothing written' "1 card; 422 Add A Payment Method Before Paying.; $before rows" "$noPrimary card; $($np.Status) $($np.Message); $after rows" ($noPrimary -eq '1' -and $np.Status -eq 422 -and $np.Message -eq 'Add A Payment Method Before Paying.' -and $after -eq $before)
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
DELETE FROM Donor.PaymentCallback WHERE DonationId IN (SELECT DonationId FROM Donor.Donations WHERE DonorId IN (SELECT UserId FROM @Users)) OR ProviderReference IN (SELECT ProviderReference FROM Donor.Donations WHERE DonorId IN (SELECT UserId FROM @Users) AND ProviderReference IS NOT NULL) OR ProviderReference = 'STUB-UNKNOWN-$tag';
DELETE FROM Donor.PaymentRefund WHERE DonationId IN (SELECT DonationId FROM Donor.Donations WHERE DonorId IN (SELECT UserId FROM @Users));
DELETE FROM Donor.Prayers WHERE DonorId IN (SELECT UserId FROM @Users);
DELETE FROM Donor.MyWishlist WHERE DonorId IN (SELECT UserId FROM @Users);
DELETE FROM Donor.Donations WHERE DonorId IN (SELECT UserId FROM @Users);
DELETE FROM dbo.RecurringTransactions WHERE DonorId IN (SELECT UserId FROM @Users);
DELETE FROM Donor.PaymentMethod WHERE DonorId IN (SELECT UserId FROM @Users);
DELETE FROM dbo.OrganizationPayment WHERE OrganizationId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM dbo.MattMoneyDetails WHERE OrganizationId IN (SELECT OrganizationId FROM @Orgs);
DELETE c FROM Donor.Ref_InHandCashDetails AS c INNER JOIN Donor.InKindOrCashInHand AS h ON h.InHandId = c.Ref_InHandId WHERE h.OrganizationId IN (SELECT OrganizationId FROM @Orgs);
DELETE q FROM Donor.Ref_InHandChequeDetails AS q INNER JOIN Donor.InKindOrCashInHand AS h ON h.InHandId = q.Ref_InHandId WHERE h.OrganizationId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM Donor.InKindOrCashInHand WHERE OrganizationId IN (SELECT OrganizationId FROM @Orgs);
DELETE gm FROM Donor.DonorGroupMembers AS gm INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId WHERE g.OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM Donor.GroupsDetails WHERE OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE t FROM Donor.EventItem AS t INNER JOIN Donor.Event AS e ON e.EventId = t.EventId WHERE e.OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM Donor.Event WHERE OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM Donor.OrgDonationPurposeCategory WHERE OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE r FROM Donor.Ref_DonorDetails AS r INNER JOIN dbo.UserDetails AS u ON u.UserId = r.DonorId WHERE u.Email LIKE '$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE '$tag.%$domain';
DELETE FROM dbo.Organizations WHERE OrganizationId IN (SELECT OrganizationId FROM @Orgs);
COMMIT TRANSACTION;
SELECT CAST((SELECT COUNT(*) FROM Donor.Donations WHERE DonorId IN (SELECT UserId FROM @Users)) + (SELECT COUNT(*) FROM Donor.Prayers WHERE DonorId IN (SELECT UserId FROM @Users)) + (SELECT COUNT(*) FROM Donor.MyWishlist WHERE DonorId IN (SELECT UserId FROM @Users)) + (SELECT COUNT(*) FROM dbo.RecurringTransactions WHERE DonorId IN (SELECT UserId FROM @Users)) + (SELECT COUNT(*) FROM Donor.PaymentCallback WHERE ProviderReference = 'STUB-UNKNOWN-$tag') + (SELECT COUNT(*) FROM Donor.PaymentMethod WHERE DonorId IN (SELECT UserId FROM @Users)) + (SELECT COUNT(*) FROM dbo.OrganizationPayment WHERE OrganizationId IN (SELECT OrganizationId FROM @Orgs)) + (SELECT COUNT(*) FROM dbo.MattMoneyDetails WHERE OrganizationId IN (SELECT OrganizationId FROM @Orgs)) + (SELECT COUNT(*) FROM Donor.GroupsDetails WHERE GroupName LIKE 'E2E % $tag') + (SELECT COUNT(*) FROM Donor.Event WHERE EventName LIKE 'E2E % $tag') + (SELECT COUNT(*) FROM Donor.OrgDonationPurposeCategory WHERE CategoryName LIKE '%$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE '$tag.%$domain') + (SELECT COUNT(*) FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org % $tag') AS varchar(12));
"@
    $left = Get-SqlValue $cleanup
    $legacyAfter = Get-SqlValue $legacyQuery
    Add-Case 'G3-99' 'Cleanup: the test organisations, accounts, groups, events, categories, payment settings (and their dbo.MattMoneyDetails rows), saved methods, donations, schedules, prayers, wishlist rows, reversals and webhook rows are removed; the legacy donations, schedules, prayers and payment rows are unchanged' "0 rows left; legacy $legacyChecksum" "$left rows left; legacy $legacyAfter" ($left -eq '0' -and $legacyAfter -eq $legacyChecksum)
    $env:SQLCMDPASSWORD = $null
    $pathKey = $null
    $http.Dispose()
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$results | Where-Object { $_.Status -eq 'Fail' } | Format-List Id, Case, Expected, Actual | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -eq 'Fail' }).Count
$notRun = @($results | Where-Object { $_.Status -eq 'Not Run' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed - $notRun)    Failed: $failed    Not Run: $notRun"
if ($failed -gt 0) { exit 1 }
