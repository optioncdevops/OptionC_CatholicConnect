# End-to-end checks of Donor phase 9 (MattMoney, contract v3 .claude/phases/Donor/phase-9-mattmoney/CONTRACT.md: MattMoney's partner token API)
# against running Donor APIs and the development database optionccom_ed.
# Usage (two instances of the same build, Development):
#   powershell -File e2e-phase9.ps1 [-BaseUrl http://localhost:5196] [-MattMoneyBaseUrl http://localhost:5195] [-MattMoneyHost http://localhost:5037]
# -BaseUrl is an instance with the stub gateway (started with MattMoney__Enabled=false). -MattMoneyBaseUrl is an instance started with
# MattMoney__Enabled=true and MattMoney__BaseUrl=http://localhost:5037/ (the local MattMoney PaymentGateway, Payroc UAT only: no real money);
# without it the live cases are reported Not Run. The Donor connection string and PaymentGateway:WebhookPathKey are read from the user-secrets
# of the Donor API project; the MattMoney OrgKey of the test organisation (MattMoney organisation -MattMoneyOrgId), the AppKey of its product
# (-MattMoneyAppId; an AppKey belongs to one MattMoney organisation, so Donor stores it per organisation) and the MattMoney database connection
# are read from MattMoney's PaymentGateway appsettings.Development.json; everything is kept in memory and never printed. The script creates
# fictional organisations and accounts (e-mails ending @e2e.catholicconnect.local, organisation names 'E2E Org ... <tag>'), an event, payment
# settings, saved methods, donations and reversals, points the MattMoney product's webhook URL at the live instance for the run, and removes
# or restores everything in the finally block. Legacy rows are only read (their checksum is compared before and after).
param([string]$BaseUrl = 'http://localhost:5196', [string]$MattMoneyBaseUrl = '', [string]$MattMoneyHost = 'http://localhost:5037', [int]$MattMoneyOrgId = 10283, [int]$MattMoneyAppId = 8, [string]$MattMoneySettings = 'D:\GitSource\OpionCMattMoney\backend\Microservices\MattMoney.PaymentGateway\appsettings.Development.json')

$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$project = Join-Path $repo 'Source\Backend\src\Services\Donor\CatholicConnect.Donor.API'

#region Database access and secrets
$secrets = dotnet user-secrets list --project $project
$line = $secrets | Where-Object { $_ -like 'ConnectionStrings:ConnString*' } | Select-Object -First 1
if (-not $line) { throw 'ConnectionStrings:ConnString is not in the user-secrets of the Donor API project.' }
$builder = New-Object System.Data.SqlClient.SqlConnectionStringBuilder ($line.Substring($line.IndexOf('=') + 1).Trim())
if ($builder.InitialCatalog -ne 'optionccom_ed') { throw "The Donor connection string points at $($builder.InitialCatalog), not optionccom_ed." }
$keyLine = $secrets | Where-Object { $_ -like 'PaymentGateway:WebhookPathKey*' } | Select-Object -First 1
if (-not $keyLine) { throw 'PaymentGateway:WebhookPathKey is not in the user-secrets of the Donor API project.' }
$pathKey = $keyLine.Substring($keyLine.IndexOf('=') + 1).Trim()
$phraseLine = $secrets | Where-Object { $_ -like 'MattMoney:OrgKeyEncryptionKey*' } | Select-Object -First 1
if (-not $phraseLine) { throw 'MattMoney:OrgKeyEncryptionKey is not in the user-secrets of the Donor API project.' }
$passphrase = $phraseLine.Substring($phraseLine.IndexOf('=') + 1).Trim()
$secrets = $null; $line = $null; $keyLine = $null; $phraseLine = $null

function Invoke-Db([string]$connection, [string]$query)
{
    $c = New-Object System.Data.SqlClient.SqlConnection $connection
    $c.Open()
    try
    {
        $cmd = $c.CreateCommand(); $cmd.CommandText = "SET NOCOUNT ON; $query"; $cmd.CommandTimeout = 120
        return "$($cmd.ExecuteScalar())".Trim()
    }
    finally { $c.Close() }
}

function Get-SqlValue([string]$query) { return Invoke-Db $builder.ConnectionString $query }

# The payment settings of an organisation are entered in the Acutis portal since 2026-12-01 (dbo.usp_OrganizationPayment_Manage ActionId 3, script 071; the CHMS API
# is tested by Source/Tests/E2E/ParishAcutis/phase-11-organizations/e2e-phase11-payment.ps1). This script saves them the same way, with Donor's passphrase, as set-up.
function Set-PaymentSettings([int]$organizationId, [int]$providerId, [string]$key, [string]$app, [bool]$card, [bool]$ach)
{
    $k = if ($key) { "N'" + $key.Replace("'", "''") + "'" } else { 'NULL' }
    $a = if ($app) { "N'" + $app.Replace("'", "''") + "'" } else { 'NULL' }
    $phrase = $passphrase.Replace("'", "''")
    return Get-SqlValue "DECLARE @r TABLE (Outcome int, OrganizationId int, CanPay bit); INSERT @r EXEC dbo.usp_OrganizationPayment_Manage @ActionId = 3, @OrganizationId = $organizationId, @ProviderOrganizationId = $providerId, @OrgKey = $k, @AppKey = $a, @EncryptionKey = N'$phrase', @IsCardEnabled = $([int]$card), @IsAchEnabled = $([int]$ach), @UserId = -1; SELECT CONCAT(Outcome, '|', CAST(CanPay AS int)) FROM @r;"
}

$mmConnection = $null; $orgKey = $null; $appKey = $null; $originalWebhook = $null; $fuzeAccount = $null
if ($MattMoneyBaseUrl)
{
    $mmConnection = ((Get-Content $MattMoneySettings -Raw) | ConvertFrom-Json).ConnectionStrings.ConnString
    $orgKey = Invoke-Db $mmConnection "SELECT OrgKey FROM dbo.Organization_BASE WHERE OrganizationID = $MattMoneyOrgId"
    $appKey = Invoke-Db $mmConnection "SELECT AppKey FROM ACH.ServiceProduct WHERE AppID = $MattMoneyAppId"
    $originalWebhook = Invoke-Db $mmConnection "SELECT ISNULL(WebHookUrl, '') FROM ACH.ServiceProduct WHERE AppID = $MattMoneyAppId"
    $fuzeAccount = Invoke-Db $mmConnection "SELECT FuzeAccountId FROM dbo.Organization_BASE WHERE OrganizationID = $MattMoneyOrgId"
}
#endregion

#region Helpers
Add-Type -AssemblyName System.Net.Http
$http = New-Object System.Net.Http.HttpClient
$http.Timeout = [TimeSpan]::FromSeconds(120)
$results = New-Object System.Collections.Generic.List[object]
function Add-Case([string]$id, [string]$case, [string]$expected, [string]$actual, [bool]$pass)
{
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Expected = $expected; Actual = $actual; Status = $(if ($pass) { 'Pass' } else { 'Fail' }) })
}

function Add-NotRun([string]$id, [string]$case)
{
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Expected = 'needs -MattMoneyBaseUrl'; Actual = 'not run'; Status = 'Not Run' })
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
    return [pscustomobject]@{ Status = [int]$response.StatusCode; Raw = $raw; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }) }
}

function Invoke-Api([string]$method, [string]$path, $body, [string]$token, [string]$base = $BaseUrl)
{
    $headers = @{}
    if ($token) { $headers['Authorization'] = "Bearer $token" }
    $json = $null
    if ($null -ne $body) { $json = $body | ConvertTo-Json -Compress -Depth 6 }
    return Send $method "$base/api/v1/$path" $json $headers
}

function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}

function Get-Token([string]$email, [string]$password, [string]$base = $BaseUrl)
{
    return (Invoke-Api 'POST' 'Authentication/SignIn' @{ email = $email; password = $password } '' $base).Data.token
}

function New-Card([string]$number = '4111111111111111', [int]$type = 4)
{
    return [ordered]@{ organizationId = 0; methodType = 1; holderFirstName = 'Test'; holderLastName = 'Donor'; cardType = $type; cardNumber = $number; expirationMonth = 12; expirationYear = (Get-Date).Year + 3; cvv = '123' }
}

function New-Bank([string]$account)
{
    return [ordered]@{ organizationId = 0; methodType = 2; holderFirstName = 'Test'; holderLastName = 'Donor'; achHolderType = 0; routingNumber = '011000015'; accountNumber = $account }
}
#endregion

$tag = "e2e$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$pass = @{ admin = New-Password; donor = New-Password; other = New-Password }
$mail = @{ admin = "$tag.admin$domain"; donor = "$tag.donor$domain"; other = "$tag.other$domain" }
$today = (Get-Date).Date
$legacyChecksum = Get-SqlValue "SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(DonationId, PaymentStatusId, ProviderReference, FailedReason, IsDeleted, Amount)), ':', (SELECT COUNT(*) FROM dbo.MattMoneyDetails), ':', (SELECT CHECKSUM_AGG(CHECKSUM(OrganizationId, MMOrganizationId, IsAchEnable)) FROM dbo.MattMoneyDetails), ':', (SELECT COUNT(*) FROM dbo.OrganizationPayment), ':', (SELECT COUNT(*) FROM Donor.PaymentMethod)) FROM Donor.Donations"

try
{
    #region Setup
    $setup = @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @Today date = CAST(GETDATE() AS date);
INSERT INTO dbo.Organizations (OrganizationName, IsDMSAccess, DMSStartDate, DMSEndDate, CreatedDate, SchoolEMail, OrgState, OrgCountry, OrgCity, OrgPostalCode, OrgMainPhone) VALUES
 ('E2E Org A $tag', 1, DATEADD(DAY, -1, @Today), DATEADD(YEAR, 1, @Today), @Today, 'orga$domain', 'NY', 'United States', 'Albany', '12207', '5550000100'),
 ('E2E Org B $tag', 1, DATEADD(DAY, -1, @Today), DATEADD(YEAR, 1, @Today), @Today, 'orgb$domain', 'NY', 'United States', 'Albany', '12207', '5550000101');
DECLARE @A int = (SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName = 'E2E Org A $tag');
DECLARE @B int = (SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName = 'E2E Org B $tag');
DECLARE @p1 varbinary(512), @p2 varbinary(512), @p3 varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.admin)', @PasswordEncrypted = @p1 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.donor)', @PasswordEncrypted = @p2 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.other)', @PasswordEncrypted = @p3 OUTPUT;
INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, CreatedDate, CreatedBy, DMSRoleId, IsDMSAccess, IsDeleted, IsLastInsertedRow, JoinedDate, PhoneNumber, Gender) VALUES
 (@A, 0, 'E2E', 'Admin', '$($mail.admin)', @p1, GETDATE(), 0, 2, 1, 0, 0, GETDATE(), '5550000002', 1),
 (@A, 0, 'Test', 'Donor', '$($mail.donor)', @p2, GETDATE(), 0, 3, 1, 0, 0, GETDATE(), '5550000004', 2),
 (@B, 0, 'E2E', 'Other', '$($mail.other)', @p3, GETDATE(), 0, 3, 1, 0, 0, GETDATE(), '5550000005', 2);
COMMIT TRANSACTION;
SELECT CONCAT(@A, '|', @B, '|', (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.donor)'));
"@
    $ids = (Get-SqlValue $setup).Split('|')
    $orgA = [int]$ids[0]; $orgB = [int]$ids[1]; $donorId = [int]$ids[2]
    $adminToken = Get-Token $mail.admin $pass.admin
    $donorToken = Get-Token $mail.donor $pass.donor
    $otherToken = Get-Token $mail.other $pass.other
    $eventForm = [ordered]@{ eventName = "E2E MattMoney $tag"; description = 'Fictional fund-raising event'; startDate = $today.AddDays(3).ToString('yyyy-MM-dd'); startTime = '10:00:00'; endDate = $today.AddDays(4).ToString('yyyy-MM-dd'); endTime = '12:00:00'; location = 'Parish Hall'; isFundRaising = $true; targetAmount = 1000; statusId = 2; isGlobalShare = $false; items = @() }
    $eventA = [int](Invoke-Api 'POST' 'Event/Create' $eventForm $adminToken).Data.eventId
    Add-Case 'P9-00' 'Setup: Admin and Donor of organisation A, a Donor of B, a fund-raising event of A' 'tokens and event' "tokens $([bool]$adminToken)/$([bool]$donorToken)/$([bool]$otherToken) event $eventA" ([bool]$adminToken -and [bool]$donorToken -and [bool]$otherToken -and $eventA -gt 0)
    #endregion

    #region Stub instance
    $gone = Invoke-Api 'GET' 'PaymentSettings/Get' $null $adminToken
    $goneSave = Invoke-Api 'POST' 'PaymentSettings/Save' @{ providerOrganizationId = 1; orgKey = $null; isCardEnabled = $true; isAchEnabled = $true } $adminToken
    Add-Case 'P9-01' 'Payment Settings left Donor (2026-12-01): its read and save no longer exist' '404 / 404' "$($gone.Status) / $($goneSave.Status)" ($gone.Status -eq 404 -and $goneSave.Status -eq 404)
    $menu = Get-SqlValue "SELECT COUNT(*) FROM Donor.Menu_List WHERE RoleId = 2 AND Routing = '/payment-settings' AND IsDeleted = 0"
    Add-Case 'P9-02' 'The Admin menu has no Payment Settings entry' '0' "$menu" ($menu -eq '0')
    $stubOrgId = 990000 + (Get-Random -Minimum 1 -Maximum 9999)
    $savedRow = Set-PaymentSettings $orgA $stubOrgId "stub-org-key-$tag" $null $true $true
    $mirror = Get-SqlValue "SELECT CONCAT(MMOrganizationId, '|', IsAchEnable) FROM dbo.MattMoneyDetails WHERE OrganizationId = $orgA"
    $phraseSql = $passphrase.Replace("'", "''")
    $readBack = Get-SqlValue "DECLARE @k TABLE (OrganizationId int, ProviderOrganizationId int, OrgKey nvarchar(200), AppKey nvarchar(200), IsActive bit, IsCardEnabled bit, IsAchEnabled bit); INSERT @k EXEC dbo.usp_OrganizationPayment_Manage @ActionId = 1, @OrganizationId = $orgA, @EncryptionKey = N'$phraseSql'; SELECT IIF(MAX(OrgKey) = N'stub-org-key-$tag', 1, 0) FROM @k;"
    Add-Case 'P9-03' 'Payment settings saved as the Acutis portal does: CanPay, dbo.MattMoneyDetails mirrored, and Donor decrypts the key with its passphrase' "1|1; $stubOrgId|1; 1" "$savedRow; $mirror; $readBack" ($savedRow -eq '1|1' -and $mirror -eq "$stubOrgId|1" -and $readBack -eq '1')
    $forbidden = Invoke-Api 'GET' "PaymentMethod/List?organizationId=$orgA" $null $adminToken
    Add-Case 'P9-04' 'An Admin cannot use the Donor-only saved methods' '403' "$($forbidden.Status)" ($forbidden.Status -eq 403)

    $luhn = New-Card '4111111111111112'; $luhn.organizationId = $orgA
    $refused = Invoke-Api 'POST' 'PaymentMethod/Add' $luhn $donorToken
    Add-Case 'P9-05' 'A card number failing the check digit is refused before MattMoney' '400' "$($refused.Status)" ($refused.Status -eq 400)
    $card = New-Card; $card.organizationId = $orgA
    $addedCard = Invoke-Api 'POST' 'PaymentMethod/Add' $card $donorToken
    $bank = New-Bank '000123456789'; $bank.organizationId = $orgA
    $addedBank = Invoke-Api 'POST' 'PaymentMethod/Add' $bank $donorToken
    $stored = Get-SqlValue "SELECT CONCAT(COUNT(*), '|', SUM(CASE WHEN Token LIKE 'STUB-%' THEN 1 ELSE 0 END), '|', MIN(Last4), '|', MAX(Last4)) FROM Donor.PaymentMethod WHERE DonorId = $donorId"
    Add-Case 'P9-06' 'A card then a bank account are added: the first is Primary; only the token and the last 4 digits are stored' '201 True / 201 False; 2|2|1111|6789' "$($addedCard.Status) $($addedCard.Data.isPrimary) / $($addedBank.Status) $($addedBank.Data.isPrimary); $stored" ($addedCard.Status -eq 201 -and $addedCard.Data.isPrimary -and $addedBank.Status -eq 201 -and -not $addedBank.Data.isPrimary -and $stored -eq '2|2|1111|6789')
    $cardId = [int]$addedCard.Data.paymentMethodId; $bankId = [int]$addedBank.Data.paymentMethodId
    $list = Invoke-Api 'GET' "PaymentMethod/List?organizationId=$orgA" $null $donorToken
    Add-Case 'P9-07' 'The list answers the Primary first and never a token' "2 rows, first $cardId, no token" "$(@($list.Data).Count) rows, first $(@($list.Data)[0].paymentMethodId), token in JSON $($list.Raw -like '*token*')" (@($list.Data).Count -eq 2 -and @($list.Data)[0].paymentMethodId -eq $cardId -and -not ($list.Raw -like '*token*'))
    $deletePrimary = Invoke-Api 'DELETE' "PaymentMethod/Delete?paymentMethodId=$cardId" $null $donorToken
    Add-Case 'P9-08' 'The Primary method cannot be deleted' '422' "$($deletePrimary.Status) $($deletePrimary.Message)" ($deletePrimary.Status -eq 422)
    $otherPrimary = Invoke-Api 'POST' 'PaymentMethod/SetPrimary' @{ paymentMethodId = $cardId } $otherToken
    Add-Case 'P9-09' "Another donor cannot touch the donor's method" '404' "$($otherPrimary.Status)" ($otherPrimary.Status -eq 404)

    $noPayment = Invoke-Api 'POST' 'Giving/SaveDonation' ([ordered]@{ eventId = $eventA; amount = 25.50; donationFrequency = 1; donorTypeId = 1 }) $donorToken
    Add-Case 'P9-10' 'Make Donation without a payment method is refused' '400' "$($noPayment.Status)" ($noPayment.Status -eq 400)
    $paid = Invoke-Api 'POST' 'Giving/SaveDonation' ([ordered]@{ eventId = $eventA; amount = 25.50; donationFrequency = 1; donorTypeId = 1; payment = @{ paymentMethodId = $cardId } }) $donorToken
    $paidId = [int]$paid.Data.donationId
    $paidRow = Get-SqlValue "SELECT CONCAT(PaymentStatusId, '|', PaymentMethodId, '|', CASE WHEN ProviderFuzeId IS NULL THEN 0 ELSE 1 END) FROM Donor.Donations WHERE DonationId = $paidId"
    Add-Case 'P9-11' 'Make Donation with a saved method is charged (stub: Funded) and keeps the method and fuze id' "201; 3|$cardId|1" "$($paid.Status); $paidRow" ($paid.Status -eq 201 -and $paidRow -eq "3|$cardId|1")
    $newCard = New-Card '5555555555554444' 3
    $paidNew = Invoke-Api 'POST' 'Giving/SaveDonation' ([ordered]@{ eventId = $eventA; amount = 10.25; donationFrequency = 1; donorTypeId = 1; payment = @{ newPaymentMethod = $newCard } }) $donorToken
    $paidNewId = [int]$paidNew.Data.donationId
    $methods = Get-SqlValue "SELECT COUNT(*) FROM Donor.PaymentMethod WHERE DonorId = $donorId AND IsDeleted = 0"
    Add-Case 'P9-12' 'Make Donation with a new card saves the card for the organisation given to and charges it' '201; 3 methods' "$($paidNew.Status); $methods methods" ($paidNew.Status -eq 201 -and $methods -eq '3')

    $reference = Get-SqlValue "SELECT ProviderReference FROM Donor.Donations WHERE DonationId = $paidNewId"
    $hook = [ordered]@{ TransRefID = $reference; FuzeID = 1; Transaction_Data_Type = 0; Transaction_Type = 3; Custom1 = "stub-org-key-$tag" }
    $wrongPath = Invoke-Api 'POST' 'Payment/Webhook?key=not-the-key' $hook ''
    $hook.Custom1 = 'forged-key'
    $wrongKey = Invoke-Api 'POST' "Payment/Webhook?key=$pathKey" $hook ''
    $hook.Custom1 = "stub-org-key-$tag"
    $voidHook = Invoke-Api 'POST' "Payment/Webhook?key=$pathKey" $hook ''
    $repeat = Invoke-Api 'POST' "Payment/Webhook?key=$pathKey" $hook ''
    $unknown = Invoke-Api 'POST' "Payment/Webhook?key=$pathKey" ([ordered]@{ TransRefID = "STUB-unknown-$tag"; Transaction_Type = 1; Custom1 = "stub-org-key-$tag" }) ''
    $voided = Get-SqlValue "SELECT PaymentStatusId FROM Donor.Donations WHERE DonationId = $paidNewId"
    Add-Case 'P9-13' 'Webhook: wrong path 404, forged OrgKey 403 (not applied), a void applied once, a repeat acknowledged, an unknown reference 503' '404 403 200 200 503; status 4' "$($wrongPath.Status) $($wrongKey.Status) $($voidHook.Status) $($repeat.Status) $($unknown.Status); status $voided" ($wrongPath.Status -eq 404 -and $wrongKey.Status -eq 403 -and $voidHook.Status -eq 200 -and $repeat.Status -eq 200 -and $repeat.Message -eq 'Payment Status Already Received.' -and $unknown.Status -eq 503 -and $voided -eq '4')

    $state = Invoke-Api 'GET' "Payment/GetReversal?donationId=$paidId" $null $adminToken
    $donorRefund = Invoke-Api 'POST' 'Payment/Refund' @{ donationId = $paidId } $donorToken
    $refund = Invoke-Api 'POST' 'Payment/Refund' @{ donationId = $paidId } $adminToken
    $again = Invoke-Api 'POST' 'Payment/Refund' @{ donationId = $paidId } $adminToken
    $refundRow = Get-SqlValue "SELECT CONCAT(d.PaymentStatusId, '|', (SELECT COUNT(*) FROM Donor.PaymentRefund AS r WHERE r.DonationId = d.DonationId AND r.IsSucceeded = 1)) FROM Donor.Donations AS d WHERE d.DonationId = $paidId"
    Add-Case 'P9-14' 'Admin refund: state CanRefund, a Donor refused, refund done (Reversal, recorded), a second refund 409' '200 True; 403; 200; 409; 5|1' "$($state.Status) $($state.Data.canRefund); $($donorRefund.Status); $($refund.Status); $($again.Status); $refundRow" ($state.Status -eq 200 -and $state.Data.canRefund -and $donorRefund.Status -eq 403 -and $refund.Status -eq 200 -and $again.Status -eq 409 -and $refundRow -eq '5|1')

    # A double click: several refunds of one donation sent at the same moment (script 068 claim); only one may reach the gateway.
    $race = Invoke-Api 'POST' 'Giving/SaveDonation' ([ordered]@{ eventId = $eventA; amount = 12.75; donationFrequency = 1; donorTypeId = 1; payment = @{ paymentMethodId = $cardId } }) $donorToken
    $raceId = [int]$race.Data.donationId
    $raceBody = (@{ donationId = $raceId } | ConvertTo-Json -Compress)
    $raceTasks = foreach ($n in 1..4)
    {
        $request = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Post, "$BaseUrl/api/v1/Payment/Refund")
        [void]$request.Headers.TryAddWithoutValidation('Authorization', "Bearer $adminToken")
        $request.Content = New-Object System.Net.Http.StringContent($raceBody, [System.Text.Encoding]::UTF8, 'application/json')
        $http.SendAsync($request)
    }
    [System.Threading.Tasks.Task]::WaitAll([System.Threading.Tasks.Task[]]$raceTasks)
    $raceCodes = ($raceTasks | ForEach-Object { [int]$_.Result.StatusCode } | Sort-Object) -join ' '
    $raceRow = Get-SqlValue "SELECT CONCAT(d.PaymentStatusId, '|', (SELECT COUNT(*) FROM Donor.PaymentRefund AS r WHERE r.DonationId = d.DonationId), '|', (SELECT COUNT(*) FROM Donor.PaymentRefund AS r WHERE r.DonationId = d.DonationId AND r.IsPending = 1)) FROM Donor.Donations AS d WHERE d.DonationId = $raceId"
    Add-Case 'P9-15' 'Double click: 4 refunds of one donation at the same moment; one is done, the others 409 without reaching the gateway (one attempt, no claim left)' "201; 200 409 409 409; 5|1|0" "$($race.Status); $raceCodes; $raceRow" ($race.Status -eq 201 -and $raceCodes -eq '200 409 409 409' -and $raceRow -eq '5|1|0')
    #endregion

    #region Live instance (local MattMoney, Payroc UAT)
    if (-not $MattMoneyBaseUrl)
    {
        foreach ($case in @('P9-20', 'P9-21', 'P9-22', 'P9-23', 'P9-24', 'P9-25', 'P9-26')) { Add-NotRun $case 'Live MattMoney case' }
    }
    else
    {
        Invoke-Db $mmConnection "UPDATE ACH.ServiceProduct SET WebHookUrl = '$MattMoneyBaseUrl/api/v1/Payment/Webhook?key=$pathKey' WHERE AppID = $MattMoneyAppId" | Out-Null
        $liveAdmin = Get-Token $mail.admin $pass.admin $MattMoneyBaseUrl
        $liveDonor = Get-Token $mail.donor $pass.donor $MattMoneyBaseUrl
        Get-SqlValue "UPDATE Donor.PaymentMethod SET IsDeleted = 1, IsPrimary = 0 WHERE DonorId = $donorId; SELECT 1" | Out-Null
        $right = Set-PaymentSettings $orgA $MattMoneyOrgId $orgKey $appKey $true $true
        Add-Case 'P9-20' 'Live: the real MattMoney keys of the test organisation are saved as the Acutis portal does (the health check of a key is CHMS e2e PAY-4 / PAY-5)' '1|1' "$right" ($right -eq '1|1')

        $liveCard = New-Card; $liveCard.organizationId = $orgA
        $liveCardAdd = Invoke-Api 'POST' 'PaymentMethod/Add' $liveCard $liveDonor $MattMoneyBaseUrl
        $liveBank = New-Bank ("{0:D10}" -f (Get-Random -Minimum 1000000 -Maximum 999999999)); $liveBank.organizationId = $orgA
        $liveBankAdd = Invoke-Api 'POST' 'PaymentMethod/Add' $liveBank $liveDonor $MattMoneyBaseUrl
        $realTokens = Get-SqlValue "SELECT COUNT(*) FROM Donor.PaymentMethod WHERE DonorId = $donorId AND IsDeleted = 0 AND Token NOT LIKE 'STUB-%'"
        Add-Case 'P9-21' 'Live: MattMoney stores a card and a bank account (CreateCCAccount, CreateACHAccount) and Donor keeps its tokens' '201 / 422 or 201; real tokens' "$($liveCardAdd.Status) $($liveCardAdd.Message) / $($liveBankAdd.Status) $($liveBankAdd.Message) $($liveBankAdd.Data.failedReason); $realTokens real tokens" ($liveCardAdd.Status -eq 201 -and [int]$realTokens -ge 1)
        $liveCardId = [int]$liveCardAdd.Data.paymentMethodId

        $cents = Get-Random -Minimum 10 -Maximum 99
        $liveCardPay = Invoke-Api 'POST' 'Giving/SaveDonation' ([ordered]@{ eventId = $eventA; amount = [decimal]"1.$cents"; donationFrequency = 1; donorTypeId = 1; payment = @{ paymentMethodId = $liveCardId } }) $liveDonor $MattMoneyBaseUrl
        $liveCardDonation = [int]$liveCardPay.Data.donationId
        $liveCardRow = Get-SqlValue "SELECT CONCAT(PaymentStatusId, '|', ProviderReference, '|', ProviderFuzeId) FROM Donor.Donations WHERE DonationId = $liveCardDonation"
        Add-Case 'P9-22' 'Live: a card donation is charged with CCSale and Funded with MattMoney references' '201; 3|<transRefID>|<fuzeID>' "$($liveCardPay.Status) $($liveCardPay.Message); $liveCardRow" ($liveCardPay.Status -eq 201 -and $liveCardRow -match '^3\|\d+\|\d+$')

        $liveBankId = [int]$liveBankAdd.Data.paymentMethodId
        if ($liveBankAdd.Status -eq 201)
        {
            $liveBankPay = Invoke-Api 'POST' 'Giving/SaveDonation' ([ordered]@{ eventId = $eventA; amount = [decimal]"2.$cents"; donationFrequency = 1; donorTypeId = 1; payment = @{ paymentMethodId = $liveBankId } }) $liveDonor $MattMoneyBaseUrl
            $liveBankDonation = [int]$liveBankPay.Data.donationId
            $liveBankRow = Get-SqlValue "SELECT CONCAT(PaymentStatusId, '|', ProviderReference, '|', ProviderFuzeId) FROM Donor.Donations WHERE DonationId = $liveBankDonation"
            Add-Case 'P9-23' 'Live: an eCheck donation is debited with ACHSale and stays Processing until the webhook' '201; 1|<transRefID>|<fuzeID>' "$($liveBankPay.Status) $($liveBankPay.Message); $liveBankRow" ($liveBankPay.Status -eq 201 -and $liveBankRow -match '^1\|\d+\|\d+$')

            $parts = $liveBankRow.Split('|')
            $payroc = [ordered]@{ TransRefID = [long]$parts[1]; FuzeID = [long]$parts[2]; Fuze_Account_ID = $fuzeAccount; Record_Type = 1; Transaction_Data_Type = 1; Transaction_Type = 1; Payment_Type = 5; Amount = [decimal]"2.$cents"; ACH_Transaction_Status = 3; ACH_Transaction_Status_Date = (Get-Date).ToString('s'); Custom1 = $orgKey; Custom2 = "DON-$liveBankDonation"; Publish_Time_Stamp = (Get-Date).ToUniversalTime().ToString('s') + 'Z'; WH_GUID = [guid]::NewGuid().ToString() }
            $forward = Send 'POST' "$MattMoneyHost/api/UpdateTransInfo" ($payroc | ConvertTo-Json -Compress) @{}
            Start-Sleep -Seconds 3
            $settled = Get-SqlValue "SELECT PaymentStatusId FROM Donor.Donations WHERE DonationId = $liveBankDonation"
            Add-Case 'P9-24' 'Live: a Payroc status update (ACH Funded) sent to MattMoney is forwarded to the Donor webhook and settles the donation' 'MattMoney 200; status 3' "MattMoney $($forward.Status); status $settled" ($forward.Status -eq 200 -and $settled -eq '3')
        }
        else
        {
            Add-Case 'P9-23' 'Live: an eCheck donation' 'a stored bank account' "MattMoney refused the account: $($liveBankAdd.Data.failedReason)" $false
            Add-NotRun 'P9-24' 'Live: webhook of the eCheck donation'
        }

        $cardParts = $liveCardRow.Split('|')
        $cardHook = [ordered]@{ TransRefID = [long]$cardParts[1]; FuzeID = [long]$cardParts[2]; Fuze_Account_ID = $fuzeAccount; Record_Type = 1; Transaction_Data_Type = 0; Transaction_Type = 1; Payment_Type = 4; Amount = [decimal]"1.$cents"; Approval_Code = 'E2E'; Custom1 = $orgKey; Custom2 = "DON-$liveCardDonation"; Publish_Time_Stamp = (Get-Date).ToUniversalTime().ToString('s') + 'Z'; WH_GUID = [guid]::NewGuid().ToString() }
        $cardForward = Send 'POST' "$MattMoneyHost/api/UpdateTransInfo" ($cardHook | ConvertTo-Json -Compress) @{}
        Start-Sleep -Seconds 2
        $liveState = Invoke-Api 'GET' "Payment/GetReversal?donationId=$liveCardDonation" $null $liveAdmin $MattMoneyBaseUrl
        $liveVoid = Invoke-Api 'POST' 'Payment/Void' @{ donationId = $liveCardDonation } $liveAdmin $MattMoneyBaseUrl
        $voidRow = Get-SqlValue "SELECT CONCAT(d.PaymentStatusId, '|', (SELECT COUNT(*) FROM Donor.PaymentRefund AS r WHERE r.DonationId = d.DonationId)) FROM Donor.Donations AS d WHERE d.DonationId = $liveCardDonation"
        Add-Case 'P9-25' 'Live: after its first status update a card sale is voided with CCVoid (or MattMoney says which reversal applies); the attempt is recorded' 'webhook 200; state 200; void 200 (4|1) or 422 with MattMoney message (3|1)' "webhook $($cardForward.Status); state $($liveState.Status) canVoid $($liveState.Data.canVoid); void $($liveVoid.Status) '$($liveVoid.Data.providerMessage)'; $voidRow" ($liveState.Status -eq 200 -and (($liveVoid.Status -eq 200 -and $voidRow -eq '4|1') -or ($liveVoid.Status -eq 422 -and $voidRow -eq '3|1' -and [bool]$liveVoid.Data.providerMessage)))

        if ($liveVoid.Status -eq 422)
        {
            $liveRefund = Invoke-Api 'POST' 'Payment/Refund' @{ donationId = $liveCardDonation } $liveAdmin $MattMoneyBaseUrl
            $refundRow = Get-SqlValue "SELECT CONCAT(d.PaymentStatusId, '|', (SELECT COUNT(*) FROM Donor.PaymentRefund AS r WHERE r.DonationId = d.DonationId AND r.IsSucceeded = 1), '|', (SELECT COUNT(*) FROM Donor.PaymentRefund AS r WHERE r.DonationId = d.DonationId)) FROM Donor.Donations AS d WHERE d.DonationId = $liveCardDonation"
            Add-Case 'P9-27' 'Live: the card sale MattMoney would not void is refunded in full with CCRefund (Reversal), or Payroc UAT declines it and the refusal is recorded with its message' '200 5|1|2, or 422 with a message 3|0|2' "$($liveRefund.Status) '$($liveRefund.Data.providerMessage)'; $refundRow" (($liveRefund.Status -eq 200 -and $refundRow -eq '5|1|2') -or ($liveRefund.Status -eq 422 -and $refundRow -eq '3|0|2' -and [bool]$liveRefund.Data.providerMessage))
        }
        else
        {
            Add-NotRun 'P9-27' 'Live: refund (the void was accepted)'
        }

        $declineCard = New-Card '4000000000000002'; $declineCard.organizationId = $orgA
        $rejected = Invoke-Api 'POST' 'PaymentMethod/Add' $declineCard $liveDonor $MattMoneyBaseUrl
        Add-Case 'P9-26' 'Live: a test card MattMoney or Payroc refuses is answered 422 with the reason, or stored; MattMoney rate-limiting (5 accounts a minute per IP) is answered 503' '422 with failedReason, 201, or 503' "$($rejected.Status) $($rejected.Message) $($rejected.Data.failedReason)" ($rejected.Status -in 201, 422 -or ($rejected.Status -eq 503 -and $rejected.Message -eq 'The Payment Provider Is Not Available. Please Try Again Later.'))
    }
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
DELETE FROM Donor.PaymentCallback WHERE DonationId IN (SELECT DonationId FROM Donor.Donations WHERE DonorId IN (SELECT UserId FROM @Users)) OR ProviderReference LIKE 'STUB-unknown-$tag';
DELETE FROM Donor.PaymentRefund WHERE DonationId IN (SELECT DonationId FROM Donor.Donations WHERE DonorId IN (SELECT UserId FROM @Users));
DELETE FROM Donor.Prayers WHERE DonorId IN (SELECT UserId FROM @Users);
DELETE FROM Donor.MyWishlist WHERE DonorId IN (SELECT UserId FROM @Users);
DELETE FROM Donor.Donations WHERE DonorId IN (SELECT UserId FROM @Users);
DELETE FROM dbo.RecurringTransactions WHERE DonorId IN (SELECT UserId FROM @Users);
DELETE FROM Donor.PaymentMethod WHERE DonorId IN (SELECT UserId FROM @Users);
DELETE FROM dbo.OrganizationPayment WHERE OrganizationId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM dbo.MattMoneyDetails WHERE OrganizationId IN (SELECT OrganizationId FROM @Orgs);
DELETE t FROM Donor.EventItem AS t INNER JOIN Donor.Event AS e ON e.EventId = t.EventId WHERE e.OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM Donor.Event WHERE OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE r FROM Donor.Ref_DonorDetails AS r INNER JOIN dbo.UserDetails AS u ON u.UserId = r.DonorId WHERE u.Email LIKE '$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE '$tag.%$domain';
DELETE FROM dbo.Organizations WHERE OrganizationId IN (SELECT OrganizationId FROM @Orgs);
COMMIT TRANSACTION;
SELECT CAST((SELECT COUNT(*) FROM Donor.Donations WHERE DonorId IN (SELECT UserId FROM @Users)) + (SELECT COUNT(*) FROM Donor.PaymentMethod WHERE DonorId IN (SELECT UserId FROM @Users)) + (SELECT COUNT(*) FROM Donor.Event WHERE EventName LIKE 'E2E % $tag') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE '$tag.%$domain') + (SELECT COUNT(*) FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org % $tag') + (SELECT COUNT(*) FROM dbo.OrganizationPayment AS p WHERE p.OrganizationId IN (SELECT OrganizationId FROM @Orgs)) AS varchar(12));
"@
    $left = Get-SqlValue $cleanup
    if ($mmConnection) { Invoke-Db $mmConnection "UPDATE ACH.ServiceProduct SET WebHookUrl = '$($originalWebhook.Replace("'", "''"))' WHERE AppID = $MattMoneyAppId" | Out-Null }
    $legacyAfter = Get-SqlValue "SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(DonationId, PaymentStatusId, ProviderReference, FailedReason, IsDeleted, Amount)), ':', (SELECT COUNT(*) FROM dbo.MattMoneyDetails), ':', (SELECT CHECKSUM_AGG(CHECKSUM(OrganizationId, MMOrganizationId, IsAchEnable)) FROM dbo.MattMoneyDetails), ':', (SELECT COUNT(*) FROM dbo.OrganizationPayment), ':', (SELECT COUNT(*) FROM Donor.PaymentMethod)) FROM Donor.Donations"
    Add-Case 'P9-99' 'Cleanup: the test organisations, accounts, event, settings, methods, donations and reversals are removed; the MattMoney webhook URL is restored; legacy rows unchanged' "0 rows left; legacy $legacyChecksum" "$left rows left; legacy $legacyAfter" ($left -eq '0' -and $legacyAfter -eq $legacyChecksum)
    $pathKey = $null; $orgKey = $null; $appKey = $null; $mmConnection = $null
    $http.Dispose()
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$results | Where-Object { $_.Status -eq 'Fail' } | Format-List Id, Case, Expected, Actual | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -eq 'Fail' }).Count
$notRun = @($results | Where-Object { $_.Status -eq 'Not Run' }).Count
"Base URL: $BaseUrl    MattMoney URL: $MattMoneyBaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed - $notRun)    Failed: $failed    Not Run: $notRun"
if ($failed -gt 0) { exit 1 }
