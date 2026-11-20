# End-to-end checks of Donor phase 9 (MattMoney integration, contract v2 .claude/phases/Donor/phase-9-mattmoney/CONTRACT.md) against running Donor
# APIs and the development database optionccom_ed. No real MattMoney is called and no payment is made: this script starts a local fake MattMoney
# (an HttpListener on -FakePort that answers MMUpdateOrgDetails, MMAccessToken and MMAutoPayment like the contract, idempotent per PaymentId).
# Usage (both instances of the same build, Development):
#   powershell -File e2e-phase9.ps1 [-BaseUrl http://localhost:5196] [-MattMoneyBaseUrl http://localhost:5195] [-FakePort 5194]
# -BaseUrl is an instance with the stub gateway (MattMoney:Enabled false, the committed Development settings). -MattMoneyBaseUrl is an instance
# started with MattMoney__Enabled=true, MattMoney__BaseUrl=http://localhost:{FakePort}/, MattMoney__AppKey=e2e-app-key,
# MattMoney__PlatformKey=e2e-platform-key, MattMoney__ReturnUrl=http://localhost:5186/payment-return and a random MattMoney__OrgKeyEncryptionKey
# of 32 or more characters (test values, not secrets); without it the MattMoney cases are reported Not Run. The connection string and the
# callback secret are read from the user-secrets of the Donor API project and kept in memory only; nothing secret is printed or written. The
# script creates fictional organisations and accounts (e-mails ending @e2e.catholicconnect.local, organisation names 'E2E Org ... <tag>'), events,
# donations, schedules, wishlist rows, callbacks and MattMoney set-ups of those organisations and accounts, and removes everything in the finally
# block. Legacy rows are only read (their checksum is compared before and after).
param([string]$BaseUrl = 'http://localhost:5196', [string]$MattMoneyBaseUrl = '', [int]$FakePort = 5194, [string]$AppKey = 'e2e-app-key', [string]$PlatformKey = 'e2e-platform-key')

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
$secretLine = $secrets | Where-Object { $_ -like 'PaymentGateway:CallbackSecret*' } | Select-Object -First 1
if (-not $secretLine) { throw 'PaymentGateway:CallbackSecret is not in the user-secrets of the Donor API project.' }
$callbackSecret = $secretLine.Substring($secretLine.IndexOf('=') + 1).Trim()
$secrets = $null; $secretLine = $null; $line = $null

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
    return [pscustomobject]@{ Status = [int]$response.StatusCode; Raw = $raw; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }); Errors = @($(if ($parsed -and $parsed.errors) { $parsed.errors | ForEach-Object { $_.message } })) }
}

function Invoke-Api([string]$method, [string]$path, $body, [string]$token, [string]$base = $BaseUrl)
{
    $headers = @{}
    if ($token) { $headers['Authorization'] = "Bearer $token" }
    $json = $null
    if ($null -ne $body) { $json = $body | ConvertTo-Json -Compress -Depth 6 }
    return Send $method "$base/api/v1/$path" $json $headers
}

function Get-Hmac([string]$text)
{
    $hmac = New-Object System.Security.Cryptography.HMACSHA256 (, [System.Text.Encoding]::UTF8.GetBytes($callbackSecret))
    $value = -join ($hmac.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($text)) | ForEach-Object { $_.ToString('x2') })
    $hmac.Dispose()
    return $value
}

# A signed MattMoney -> Donor call (callback or settings push): the body as sent, X-Payment-Signature = HMAC of the raw body.
function Invoke-Signed([string]$base, [string]$path, $body, [bool]$sign = $true)
{
    $json = $body | ConvertTo-Json -Compress
    $headers = @{}
    if ($sign) { $headers['X-Payment-Signature'] = Get-Hmac $json }
    return Send 'POST' "$base/api/v1/$path" $json $headers
}

# The hosted-page return as the donor app posts it (contract v2): sig = HMAC("{t}.{PaymentId}.{PartnerUserId}.{MMUserId}.{ResultCode}.{RefId}.{TotalAmount}").
function New-Return([int]$paymentId, [int]$partnerUserId, [int]$mmUserId, [int]$resultCode, [string]$refId, [string]$total, [long]$t = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds())
{
    return [ordered]@{ paymentId = $paymentId; partnerUserId = $partnerUserId; mmUserId = $mmUserId; resultCode = $resultCode; refId = $refId; totalAmount = $total; accountType = 4; paymentStatus = 3; t = $t; sig = (Get-Hmac "$t.$paymentId.$partnerUserId.$mmUserId.$resultCode.$refId.$total") }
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
#endregion

#region Fake MattMoney (local HttpListener in its own runspace; the contract's answers, no payment)
$mm = [hashtable]::Synchronized(@{ AppKey = $AppKey; PlatformKey = $PlatformKey; Port = $FakePort; Keys = @{}; AutoPay = @{}; Requests = (New-Object System.Collections.ArrayList); Tag = '' })
$listener = New-Object System.Net.HttpListener
$listener.Prefixes.Add("http://localhost:$FakePort/")
$listener.Start()
$runspace = [runspacefactory]::CreateRunspace()
$runspace.Open()
$runspace.SessionStateProxy.SetVariable('mm', $mm)
$runspace.SessionStateProxy.SetVariable('listener', $listener)
$fake = [powershell]::Create()
$fake.Runspace = $runspace
[void]$fake.AddScript({
    while ($listener.IsListening)
    {
        try { $context = $listener.GetContext() } catch { break }
        $reader = New-Object System.IO.StreamReader($context.Request.InputStream, [System.Text.Encoding]::UTF8)
        $raw = $reader.ReadToEnd()
        $path = $context.Request.Url.AbsolutePath.TrimStart('/')
        [void]$mm.Requests.Add(@{ Path = $path; PlatformKey = $context.Request.Headers['X-MattMoney-Platform-Key']; Body = $raw })
        $in = $null; try { $in = $raw | ConvertFrom-Json } catch { $in = $null }
        $out = @{ ResultCode = 2; ResultDetail = 'unknown call' }
        if ($path -eq 'api/MMUpdateOrgDetails')
        {
            if ($context.Request.Headers['X-MattMoney-Platform-Key'] -ne $mm.PlatformKey -or $in.AppKey -ne $mm.AppKey) { $out = @{ ResultCode = 1; ResultDetail = 'not authorised' } }
            else
            {
                $orgId = 900000 + [int]$in.PartnerOrganizationId
                $key = 'e2e-orgkey-' + [guid]::NewGuid().ToString('N')
                $mm.Keys[$key] = $orgId
                $out = @{ ResultCode = 0; ResultDetail = 'pending approval'; MMOrganizationId = $orgId; OrgKey = $key }
            }
        }
        elseif ($path -eq 'api/MMPayment/MMAccessToken')
        {
            if (-not $mm.Keys.ContainsKey([string]$in.OrgKey) -or $in.AppKey -ne $mm.AppKey) { $out = @{ ResultCode = 1; ResultDetail = 'unknown OrgKey or AppKey' } }
            else { $token = [guid]::NewGuid().ToString('N'); $out = @{ ResultCode = 0; ResultDetail = 'ok'; AccessToken = $token; ProfileUrl = "http://localhost:$($mm.Port)/profile#$token"; ExpiresOn = [DateTime]::UtcNow.AddMinutes(30).ToString('o') } }
        }
        elseif ($path -eq 'api/MMAutoPayment')
        {
            if (-not $mm.Keys.ContainsKey([string]$in.OrgKey) -or $in.AppKey -ne $mm.AppKey) { $out = @{ ResultCode = 1; ResultDetail = 'unknown OrgKey or AppKey' } }
            elseif ($mm.AutoPay.ContainsKey([string]$in.PaymentId)) { $out = $mm.AutoPay[[string]$in.PaymentId] }
            else { $out = @{ ResultCode = 0; ResultDetail = 'approved'; PaymentId = [int]$in.PaymentId; RefId = "E2E-MM-$($in.PaymentId)-$($mm.Tag)"; FuzeId = 'F1'; AccountType = 4; PaymentStatus = 3; Amount = $in.PaymentAmount }; $mm.AutoPay[[string]$in.PaymentId] = $out }
        }
        $bytes = [System.Text.Encoding]::UTF8.GetBytes(($out | ConvertTo-Json -Compress))
        $context.Response.ContentType = 'application/json'
        $context.Response.StatusCode = 200
        $context.Response.OutputStream.Write($bytes, 0, $bytes.Length)
        $context.Response.Close()
    }
})
$fakeHandle = $fake.BeginInvoke()
#endregion

$tag = "e2e$(Get-Random -Minimum 100000 -Maximum 999999)"
$mm.Tag = $tag
$domain = '@e2e.catholicconnect.local'
$pass = @{ sa = New-Password; admin = New-Password; donor = New-Password; donor2 = New-Password }
$mail = @{ sa = "$tag.sa$domain"; admin = "$tag.admin$domain"; donor = "$tag.donor$domain"; donor2 = "$tag.donor2$domain" }
$today = (Get-Date).Date
$legacyChecksum = Get-SqlValue "SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(DonationId, PaymentStatusId, ProviderReference, FailedReason, IsDeleted, Amount, AutoChargeOn, IsAutowithdrawalComplete)), ':', (SELECT COUNT(*) FROM dbo.MattMoneyDetails), ':', (SELECT CHECKSUM_AGG(CHECKSUM(OrganizationId, MMOrganizationId, IsAchEnable)) FROM dbo.MattMoneyDetails), ':', (SELECT COUNT(*) FROM Donor.PaymentOrganization)) FROM Donor.Donations"

try
{
    #region Setup
    $setup = @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @Today date = CAST(GETDATE() AS date);
INSERT INTO dbo.Organizations (OrganizationName, IsDMSAccess, DMSStartDate, DMSEndDate, CreatedDate, SchoolEMail, OrgState, OrgCountry, OrgCity, OrgPostalCode, OrgMainPhone) VALUES
 ('E2E Org A $tag', 1, DATEADD(DAY, -1, @Today), DATEADD(YEAR, 1, @Today), @Today, 'orga$domain', 'NY', 'United States', 'Albany', '12207', '5550000100'),
 ('E2E Org B $tag', 1, DATEADD(DAY, -1, @Today), DATEADD(YEAR, 1, @Today), @Today, NULL, 'NY', 'United States', NULL, NULL, NULL);
DECLARE @A int = (SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName = 'E2E Org A $tag');
DECLARE @B int = (SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName = 'E2E Org B $tag');
DECLARE @p1 varbinary(512), @p2 varbinary(512), @p3 varbinary(512), @p4 varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.sa)', @PasswordEncrypted = @p1 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.admin)', @PasswordEncrypted = @p2 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.donor)', @PasswordEncrypted = @p3 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.donor2)', @PasswordEncrypted = @p4 OUTPUT;
INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, CreatedDate, CreatedBy, DMSRoleId, IsDMSAccess, IsDeleted, IsLastInsertedRow, JoinedDate, PhoneNumber, Gender) VALUES
 (@A, 0, 'E2E', 'Super',  '$($mail.sa)',     @p1, GETDATE(), 0, 1, 1, 0, 0, GETDATE(), '5550000001', 1),
 (@A, 0, 'E2E', 'Admin',  '$($mail.admin)',  @p2, GETDATE(), 0, 2, 1, 0, 0, GETDATE(), '5550000002', 1),
 (@A, 0, 'E2E', 'Donor',  '$($mail.donor)',  @p3, GETDATE(), 0, 3, 1, 0, 0, GETDATE(), '5550000004', 2),
 (@A, 0, 'E2E', 'Donor2', '$($mail.donor2)', @p4, GETDATE(), 0, 3, 1, 0, 0, GETDATE(), '5550000005', 2);
COMMIT TRANSACTION;
SELECT CONCAT(@A, '|', @B, '|', (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.donor)'), '|', (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.donor2)'));
"@
    $ids = (Get-SqlValue $setup).Split('|')
    $orgA = [int]$ids[0]; $orgB = [int]$ids[1]; $donorId = [int]$ids[2]; $donor2Id = [int]$ids[3]
    $saToken = Get-Token $mail.sa $pass.sa
    $adminToken = Get-Token $mail.admin $pass.admin
    $donorToken = Get-Token $mail.donor $pass.donor
    $donor2Token = Get-Token $mail.donor2 $pass.donor2
    $eventForm = [ordered]@{ eventName = "E2E MattMoney $tag"; description = 'Fictional fund-raising event'; startDate = $today.AddDays(3).ToString('yyyy-MM-dd'); startTime = '10:00:00'; endDate = $today.AddDays(4).ToString('yyyy-MM-dd'); endTime = '12:00:00'; location = 'Parish Hall'; isFundRaising = $true; targetAmount = 1000; statusId = 2; isGlobalShare = $false; items = @() }
    $eventA = [int](Invoke-Api 'POST' 'Event/Create' $eventForm $adminToken).Data.eventId
    Add-Case 'P9-00' 'Setup: SuperAdmin, Admin and two Donor tokens of organisation A, organisation B, a fund-raising event of A' 'all ids' "tokens $([bool]$saToken)/$([bool]$adminToken)/$([bool]$donorToken)/$([bool]$donor2Token) event $eventA" ([bool]$saToken -and [bool]$adminToken -and [bool]$donorToken -and [bool]$donor2Token -and $eventA -gt 0)
    $oneTime = [ordered]@{ eventId = $eventA; amount = 25.50; donationFrequency = 1; donorTypeId = 1 }
    #endregion

    #region Stub instance: return, account set-up, registration, settings push, the later moves of the callback
    $d1 = Invoke-Api 'POST' 'Giving/SaveDonation' $oneTime $donorToken
    $donation1 = [int]$d1.Data.donationId
    $r = Invoke-Api 'POST' 'PaymentAccount/Return' (New-Return $donation1 $donorId 4242 0 '' '25.50') $donorToken
    $mmUser = Get-SqlValue "SELECT CONCAT(MM_UserId, '') FROM dbo.UserDetails WHERE UserId = $donorId"
    Add-Case 'P9-01' 'Stub: a signed return (no RefId) of the donor''s own funded donation stores the MattMoney id on the donor and never changes the status' "201 Funded; 200 Your Payment Has Been Processed Successfully. status 3; MM_UserId 4242" "$($d1.Status) $($d1.Data.paymentStatusId); $($r.Status) $($r.Message) status $($r.Data.paymentStatusId); MM_UserId $mmUser" ($d1.Status -eq 201 -and $r.Status -eq 200 -and $r.Message -eq 'Your Payment Has Been Processed Successfully.' -and [int]$r.Data.paymentStatusId -eq 3 -and $mmUser -eq '4242')

    $bad = New-Return $donation1 $donorId 4242 0 '' '25.50'; $bad.totalAmount = '99.00'
    $old = New-Return $donation1 $donorId 4242 0 '' '25.50' ([DateTimeOffset]::UtcNow.ToUnixTimeSeconds() - 400)
    $badFormat = New-Return $donation1 $donorId 4242 0 '' '25.50'; $badFormat.sig = 'xyz'
    $rb = Invoke-Api 'POST' 'PaymentAccount/Return' $bad $donorToken
    $ro = Invoke-Api 'POST' 'PaymentAccount/Return' $old $donorToken
    $rf = Invoke-Api 'POST' 'PaymentAccount/Return' $badFormat $donorToken
    $rn = Invoke-Api 'POST' 'PaymentAccount/Return' (New-Return $donation1 $donorId 4242 0 '' '25.50') ''
    $ra = Invoke-Api 'POST' 'PaymentAccount/Return' (New-Return $donation1 $donorId 4242 0 '' '25.50') $adminToken
    Add-Case 'P9-02' 'Return refused: a changed value, a signature older than 300 s, a malformed signature, no token, an Admin' '422 The Payment Page Answer Could Not Be Verified. x2; 400; 401; 403' "$($rb.Status) $($rb.Message); $($ro.Status); $($rf.Status) $($rf.Errors -join '/'); $($rn.Status); $($ra.Status)" ($rb.Status -eq 422 -and $rb.Message -eq 'The Payment Page Answer Could Not Be Verified.' -and $ro.Status -eq 422 -and $rf.Status -eq 400 -and $rn.Status -eq 401 -and $ra.Status -eq 403)

    $other = Invoke-Api 'POST' 'PaymentAccount/Return' (New-Return $donation1 $donor2Id 777 0 'E2E-STEAL' '25.50') $donor2Token
    $mm2 = Get-SqlValue "SELECT CONCAT(ISNULL(MM_UserId, 0), '|', (SELECT ISNULL(ProviderReference, '') FROM Donor.Donations WHERE DonationId = $donation1)) FROM dbo.UserDetails WHERE UserId = $donor2Id"
    $replay = Invoke-Api 'POST' 'PaymentAccount/Return' (New-Return 0 $donorId 888 0 '' '') $donor2Token
    $mmReplay = Get-SqlValue "SELECT CONCAT(ISNULL(MM_UserId, 0), '') FROM dbo.UserDetails WHERE UserId = $donor2Id"
    Add-Case 'P9-08' 'Contract v2: a fresh, validly signed set-up return of the donor replayed by another donor (PartnerUserId is not the caller) is refused and nothing is stored' '422 The Payment Page Answer Could Not Be Verified.; MM id 0' "$($replay.Status) $($replay.Message); MM id $mmReplay" ($replay.Status -eq 422 -and $replay.Message -eq 'The Payment Page Answer Could Not Be Verified.' -and $mmReplay -eq '0')
    Add-Case 'P9-03' 'A signed return naming another donor''s donation: 404, the donation keeps its reference and the MattMoney id is not stored on the caller (script 041)' "404; 0|$($d1.Data.providerReference)" "$($other.Status); $mm2" ($other.Status -eq 404 -and $mm2 -eq "0|$($d1.Data.providerReference)")

    $s = Invoke-Api 'POST' 'PaymentAccount/StartSetup' @{ organizationId = $orgA } $donorToken
    $sv = Invoke-Api 'POST' 'PaymentAccount/StartSetup' @{ organizationId = 0 } $donorToken
    $reg = Invoke-Api 'POST' 'PaymentAccount/RegisterOrganization' @{ organizationId = $orgA } $saToken
    $regDonor = Invoke-Api 'POST' 'PaymentAccount/RegisterOrganization' @{ organizationId = $orgA } $donorToken
    Add-Case 'P9-04' 'Stub: account set-up has no page; set-up without organisation; registration as SuperAdmin (the stub registers nothing) and as a Donor' '200 No Payment Account Set-Up Is Needed. no page; 400; 422 The Payment Provider Refused The Organization.; 403' "$($s.Status) $($s.Message) page $($s.Data.redirectUrl); $($sv.Status); $($reg.Status) $($reg.Message); $($regDonor.Status)" ($s.Status -eq 200 -and $s.Message -eq 'No Payment Account Set-Up Is Needed.' -and -not $s.Data.redirectUrl -and $sv.Status -eq 400 -and $reg.Status -eq 422 -and $reg.Message -eq 'The Payment Provider Refused The Organization.' -and $regDonor.Status -eq 403)

    $settings = [ordered]@{ partnerOrganizationId = $orgA; mmOrganizationId = 123; isActive = $true; isCardEnabled = $true; isAchEnabled = $false }
    $u = Invoke-Signed $BaseUrl 'Payment/OrganizationSettings' $settings $false
    $n = Invoke-Signed $BaseUrl 'Payment/OrganizationSettings' $settings
    $z = Invoke-Signed $BaseUrl 'Payment/OrganizationSettings' ([ordered]@{ partnerOrganizationId = 0; mmOrganizationId = 0; isActive = $true; isCardEnabled = $true; isAchEnabled = $false })
    Add-Case 'P9-05' 'Settings push: unsigned; signed for an organisation not registered with that MattMoney id (no cross-organisation write); signed with no ids' '401; 404 No Record Found.; 400' "$($u.Status); $($n.Status) $($n.Message); $($z.Status)" ($u.Status -eq 401 -and $n.Status -eq 404 -and $n.Message -eq 'No Record Found.' -and $z.Status -eq 400)

    $ref1 = [string]$d1.Data.providerReference
    $c1 = Invoke-Signed $BaseUrl 'Payment/Callback' ([ordered]@{ providerReference = $ref1; paymentStatusId = 6; failedReason = $null })
    $c2 = Invoke-Signed $BaseUrl 'Payment/Callback' ([ordered]@{ providerReference = $ref1; paymentStatusId = 6; failedReason = $null })
    $d2 = Invoke-Api 'POST' 'Giving/SaveDonation' $oneTime $donorToken
    $c3 = Invoke-Signed $BaseUrl 'Payment/Callback' ([ordered]@{ providerReference = [string]$d2.Data.providerReference; paymentStatusId = 2; failedReason = 'ACH return R01' })
    $c4 = Invoke-Signed $BaseUrl 'Payment/Callback' ([ordered]@{ providerReference = [string]$d2.Data.providerReference; paymentStatusId = 3; failedReason = $null })
    $d3 = Invoke-Api 'POST' 'Giving/SaveDonation' $oneTime $donorToken
    $c5 = Invoke-Signed $BaseUrl 'Payment/Callback' ([ordered]@{ providerReference = [string]$d3.Data.providerReference; paymentStatusId = 4; failedReason = $null })
    $d4 = Invoke-Api 'POST' 'Giving/SaveDonation' $oneTime $donorToken
    $c6 = Invoke-Signed $BaseUrl 'Payment/Callback' ([ordered]@{ providerReference = [string]$d4.Data.providerReference; paymentStatusId = 5; failedReason = $null })
    $states = Get-SqlValue "SELECT STRING_AGG(CONCAT(PaymentStatusId, ':', ISNULL(FailedReason, '-')), ',') WITHIN GROUP (ORDER BY DonationId) FROM Donor.Donations WHERE DonationId IN ($donation1, $($d2.Data.donationId), $($d3.Data.donationId), $($d4.Data.donationId))"
    Add-Case 'P9-06' 'Later moves of a Funded payment (contract 5): Disputed, the same again, an ACH return to Rejected with its reason, Funded again refused, a void, a reversal' '200 Payment Status Updated.; 200 Payment Status Already Received.; 200; 422; 200; 200; 6:-,2:ACH return R01,4:-,5:-' "$($c1.Status) $($c1.Message); $($c2.Status) $($c2.Message); $($c3.Status); $($c4.Status); $($c5.Status); $($c6.Status); $states" ($c1.Status -eq 200 -and $c1.Message -eq 'Payment Status Updated.' -and $c2.Status -eq 200 -and $c2.Message -eq 'Payment Status Already Received.' -and $c3.Status -eq 200 -and $c4.Status -eq 422 -and $c5.Status -eq 200 -and $c6.Status -eq 200 -and $states -eq '6:-,2:ACH return R01,4:-,5:-')

    $dayIndex = ((([int]$today.DayOfWeek) + 6) % 7)
    $mask = -join (0..6 | ForEach-Object { if ($_ -eq $dayIndex) { '1' } else { '0' } })
    $sched = Invoke-Api 'POST' 'Giving/SaveDonation' ([ordered]@{ eventId = $eventA; amount = 10; donationFrequency = 3; effectiveFrom = $today.ToString('yyyy-MM-dd'); authorizedUntil = $today.AddDays(6).ToString('yyyy-MM-dd'); recurringDays = $mask }) $donorToken
    $scheduleId = [int]$sched.Data.scheduleId
    $claim = @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
INSERT INTO dbo.MattMoneyDetails (OrganizationId, MMOrganizationId, FuzeId, MerchantId, LastUpdatedDate, IsAchEnable) SELECT $orgA, 990001, '', '', CAST(GETDATE() AS date), 0 WHERE NOT EXISTS (SELECT 1 FROM dbo.MattMoneyDetails WHERE OrganizationId = $orgA);
DECLARE @T date = CAST(GETDATE() AS date), @E date = DATEADD(DAY, -3, CAST(GETDATE() AS date));
DECLARE @First TABLE (DonationId int, Amount decimal(18, 2), OrganizationId int, ProviderOrganizationId int, ProviderUserId int);
DECLARE @Second TABLE (DonationId int, Amount decimal(18, 2), OrganizationId int, ProviderOrganizationId int, ProviderUserId int);
INSERT INTO @First EXEC Donor.usp_Payment_Manage @ActionId = 4, @Today = @T, @EarliestDate = @E, @BatchSize = 1000;
INSERT INTO @Second EXEC Donor.usp_Payment_Manage @ActionId = 4, @Today = @T, @EarliestDate = @E, @BatchSize = 1000;
SELECT CONCAT((SELECT COUNT(*) FROM @First AS f INNER JOIN Donor.Donations AS d ON d.DonationId = f.DonationId WHERE d.RecurringTransactionId = $scheduleId), '|',
              (SELECT COUNT(*) FROM @First AS f INNER JOIN Donor.Donations AS d ON d.DonationId = f.DonationId WHERE d.TransactionOn < CAST(@E AS datetime)), '|',
              (SELECT COUNT(*) FROM @Second), '|', (SELECT MAX(ProviderUserId) FROM @First AS f WHERE f.OrganizationId = $orgA), '|',
              (SELECT COUNT(*) FROM Donor.Donations WHERE RecurringTransactionId = $scheduleId AND AutoChargeOn IS NOT NULL AND IsAutowithdrawalComplete = 1));
ROLLBACK TRANSACTION;
"@
    $claimed = (Get-SqlValue $claim).Split('|')
    $after = Get-SqlValue "SELECT CONCAT(COUNT(*), '|', SUM(CASE WHEN AutoChargeOn IS NULL THEN 1 ELSE 0 END)) FROM Donor.Donations WHERE RecurringTransactionId = $scheduleId"
    Add-Case 'P9-07' 'Daily job selection (ActionId 4, rolled back): today''s instalment of a weekly schedule of a donor with a MattMoney account is claimed and stamped once; nothing older than 3 days; a second claim the same day takes nothing' "201; claimed 1, older 0, second 0, MM id 4242, stamped 1; after rollback 1 row unstamped" "$($sched.Status); claimed $($claimed[0]), older $($claimed[1]), second $($claimed[2]), MM id $($claimed[3]), stamped $($claimed[4]); after $after" ($sched.Status -eq 201 -and $claimed[0] -eq '1' -and $claimed[1] -eq '0' -and $claimed[2] -eq '0' -and $claimed[3] -eq '4242' -and $claimed[4] -eq '1' -and $after -eq '1|1')
    #endregion

    #region MattMoney instance (fake MattMoney): registration, settings push, hosted page, return, callback, automatic charge
    if ($MattMoneyBaseUrl)
    {
        $mmSa = Get-Token $mail.sa $pass.sa $MattMoneyBaseUrl
        $mmDonor = Get-Token $mail.donor $pass.donor $MattMoneyBaseUrl
        $mmDonor2 = Get-Token $mail.donor2 $pass.donor2 $MattMoneyBaseUrl
        $form0 = Invoke-Api 'GET' "Giving/GetDonationForm?eventId=$eventA" $null $mmDonor $MattMoneyBaseUrl
        $reg = Invoke-Api 'POST' 'PaymentAccount/RegisterOrganization' @{ organizationId = $orgA } $mmSa $MattMoneyBaseUrl
        $again = Invoke-Api 'POST' 'PaymentAccount/RegisterOrganization' @{ organizationId = $orgA } $mmSa $MattMoneyBaseUrl
        $call = $mm.Requests | Where-Object { $_.Path -eq 'api/MMUpdateOrgDetails' } | Select-Object -Last 1
        $sent = $call.Body | ConvertFrom-Json
        $issuedKey = ($mm.Keys.Keys | Select-Object -First 1)
        $stored = Get-SqlValue "SELECT CONCAT(ProviderOrganizationId, '|', IsActive, '|', CASE WHEN OrgKeyEncrypted IS NULL THEN 'null' WHEN CHARINDEX(CAST(N'$issuedKey' AS varbinary(400)), OrgKeyEncrypted) > 0 OR CHARINDEX(CAST('$issuedKey' AS varbinary(400)), OrgKeyEncrypted) > 0 THEN 'clear' ELSE 'encrypted' END) FROM Donor.PaymentOrganization WHERE OrganizationId = $orgA"
        $leak = $reg.Raw -match [regex]::Escape($issuedKey)
        Add-Case 'P9-10' 'MattMoney: before registration Pay is off; the SuperAdmin registers organisation A (MMUpdateOrgDetails with the platform key header and the AppKey); the key is stored encrypted, never answered; a second registration is refused' "canPay False; 201 Organization Registered For Online Payments. id $(900000 + $orgA); header ok; stored $(900000 + $orgA)|0|encrypted; leak False; 409" "canPay $($form0.Data.canPay); $($reg.Status) $($reg.Message) id $($reg.Data.providerOrganizationId); header $($call.PlatformKey -eq $PlatformKey -and $sent.AppKey -eq $AppKey -and [int]$sent.PartnerOrganizationId -eq $orgA -and $sent.OrganizationName -eq "E2E Org A $tag"); stored $stored; leak $leak; $($again.Status)" ($form0.Data.canPay -eq $false -and $reg.Status -eq 201 -and [int]$reg.Data.providerOrganizationId -eq (900000 + $orgA) -and $call.PlatformKey -eq $PlatformKey -and $sent.AppKey -eq $AppKey -and $stored -eq "$(900000 + $orgA)|0|encrypted" -and -not $leak -and $again.Status -eq 409)

        $push = Invoke-Signed $MattMoneyBaseUrl 'Payment/OrganizationSettings' ([ordered]@{ partnerOrganizationId = $orgA; mmOrganizationId = 900000 + $orgA; isActive = $true; isCardEnabled = $true; isAchEnabled = $true })
        $marker = Get-SqlValue "SELECT CONCAT(MMOrganizationId, '|', IsAchEnable) FROM dbo.MattMoneyDetails WHERE OrganizationId = $orgA"
        $form1 = Invoke-Api 'GET' "Giving/GetDonationForm?eventId=$eventA" $null $mmDonor $MattMoneyBaseUrl
        Add-Case 'P9-11' 'Signed settings push (active, card and ACH): the organisation can take payments; Make Donation enables Pay' "200 Organization Payment Settings Updated. canPay True; marker $(900000 + $orgA)|1; form canPay True" "$($push.Status) $($push.Message) canPay $($push.Data.canPay); marker $marker; form canPay $($form1.Data.canPay)" ($push.Status -eq 200 -and $push.Message -eq 'Organization Payment Settings Updated.' -and $push.Data.canPay -eq $true -and $marker -eq "$(900000 + $orgA)|1" -and $form1.Data.canPay -eq $true)

        $pay = Invoke-Api 'POST' 'Giving/SaveDonation' $oneTime $mmDonor $MattMoneyBaseUrl
        $pid1 = [int]$pay.Data.donationId
        $tokenCall = ($mm.Requests | Where-Object { $_.Path -eq 'api/MMPayment/MMAccessToken' } | Select-Object -Last 1).Body | ConvertFrom-Json
        $row = Get-SqlValue "SELECT CONCAT(PaymentStatusId, '|', ISNULL(ProviderReference, '-')) FROM Donor.Donations WHERE DonationId = $pid1"
        Add-Case 'P9-12' 'Make Donation (one time): MMAccessToken with the stored OrgKey, the AppKey, the donation, the amount, the donor and the return address; the answer is the hosted page (token in the fragment); the donation stays Pending without a reference' "201 Your Payment Is Being Processed. page #; request ok; 7|-" "$($pay.Status) $($pay.Message) page $($pay.Data.redirectUrl -like "http://localhost:$FakePort/profile#*"); request $($tokenCall.OrgKey -eq $issuedKey -and $tokenCall.AppKey -eq $AppKey -and [int]$tokenCall.PaymentId -eq $pid1 -and [decimal]$tokenCall.Amount -eq 25.50 -and [int]$tokenCall.PartnerUserId -eq $donorId -and [int]$tokenCall.MMUserId -eq 4242 -and $tokenCall.RedirectUrl -eq 'http://localhost:5186/payment-return' -and $tokenCall.Email -eq $mail.donor); $row" ($pay.Status -eq 201 -and $pay.Message -eq 'Your Payment Is Being Processed.' -and $pay.Data.redirectUrl -like "http://localhost:$FakePort/profile#*" -and $tokenCall.OrgKey -eq $issuedKey -and $tokenCall.AppKey -eq $AppKey -and [int]$tokenCall.PaymentId -eq $pid1 -and [int]$tokenCall.MMUserId -eq 4242 -and $tokenCall.RedirectUrl -eq 'http://localhost:5186/payment-return' -and $row -eq '7|-')

        $refA = "E2E-MM-HOSTED-$tag"
        $unknown = Invoke-Signed $MattMoneyBaseUrl 'Payment/Callback' ([ordered]@{ providerReference = "E2E-MM-UNKNOWN-$tag"; paymentId = 0; partnerUserId = 0; paymentStatusId = 3; failedReason = $null })
        $cb = Invoke-Signed $MattMoneyBaseUrl 'Payment/Callback' ([ordered]@{ providerReference = $refA; paymentId = $pid1; partnerUserId = $donorId; paymentStatusId = 3; failedReason = $null })
        $mid = Get-SqlValue "SELECT CONCAT(PaymentStatusId, '|', ProviderReference, '|', IsTransactionCompleted) FROM Donor.Donations WHERE DonationId = $pid1"
        $cbAgain = Invoke-Signed $MattMoneyBaseUrl 'Payment/Callback' ([ordered]@{ providerReference = $refA; paymentId = $pid1; partnerUserId = $donorId; paymentStatusId = 3; failedReason = $null })
        $ret = Invoke-Api 'POST' 'PaymentAccount/Return' (New-Return $pid1 $donorId 4343 0 $refA '25.50') $mmDonor $MattMoneyBaseUrl
        $final = Get-SqlValue "SELECT CONCAT(d.PaymentStatusId, '|', d.ProviderReference, '|', u.MM_UserId) FROM Donor.Donations AS d INNER JOIN dbo.UserDetails AS u ON u.UserId = d.DonorId WHERE d.DonationId = $pid1"
        Add-Case 'P9-13' 'Contract v2 callback: an unknown reference without paymentId is 404; the callback before any return is matched by paymentId (the donor never came back), stores the reference and makes the donation Funded once; the late return then only stores the MattMoney id' "404; 200 Payment Status Updated.; 3|$refA|1; 200 Payment Status Already Received.; 200 Your Payment Has Been Processed Successfully.; 3|$refA|4343" "$($unknown.Status); $($cb.Status) $($cb.Message); $mid; $($cbAgain.Status) $($cbAgain.Message); $($ret.Status) $($ret.Message); $final" ($unknown.Status -eq 404 -and $cb.Status -eq 200 -and $cb.Message -eq 'Payment Status Updated.' -and $mid -eq "3|$refA|1" -and $cbAgain.Message -eq 'Payment Status Already Received.' -and $ret.Status -eq 200 -and $ret.Message -eq 'Your Payment Has Been Processed Successfully.' -and $final -eq "3|$refA|4343")

        $pay2 = Invoke-Api 'POST' 'Giving/SaveDonation' $oneTime $mmDonor $MattMoneyBaseUrl
        $wrongPayer = Invoke-Signed $MattMoneyBaseUrl 'Payment/Callback' ([ordered]@{ providerReference = "E2E-MM-WRONG-$tag"; paymentId = [int]$pay2.Data.donationId; partnerUserId = $donor2Id; paymentStatusId = 3; failedReason = $null })
        $untouched = Get-SqlValue "SELECT CONCAT(PaymentStatusId, '|', ISNULL(ProviderReference, '-')) FROM Donor.Donations WHERE DonationId = $($pay2.Data.donationId)"
        $dec = Invoke-Api 'POST' 'PaymentAccount/Return' (New-Return ([int]$pay2.Data.donationId) $donorId 4343 1 '' '0.00') $mmDonor $MattMoneyBaseUrl
        $decRow = Get-SqlValue "SELECT CONCAT(PaymentStatusId, '|', FailedReason) FROM Donor.Donations WHERE DonationId = $($pay2.Data.donationId)"
        Add-Case 'P9-14' 'A callback naming the donation with another payer is not matched (404, nothing changed); a declined or cancelled hosted page (ResultCode 1, no RefId) makes the Pending donation Rejected' '404; 7|-; 422 Your Payment Was Not Completed.; 2|Your Payment Was Not Completed.' "$($wrongPayer.Status); $untouched; $($dec.Status) $($dec.Message); $decRow" ($wrongPayer.Status -eq 404 -and $untouched -eq '7|-' -and $dec.Status -eq 422 -and $dec.Message -eq 'Your Payment Was Not Completed.' -and $decRow -eq '2|Your Payment Was Not Completed.')

        [void](Invoke-Api 'POST' 'Wishlist/Add' @{ eventId = $eventA } $mmDonor $MattMoneyBaseUrl)
        $wp = Invoke-Api 'POST' 'Wishlist/Pay' @{ lines = @(@{ eventId = $eventA; amount = 12; donorTypeId = 1 }) } $mmDonor $MattMoneyBaseUrl
        $wid = [int]$wp.Data.rows[0].donationId
        $autoCall = ($mm.Requests | Where-Object { $_.Path -eq 'api/MMAutoPayment' } | Select-Object -Last 1).Body | ConvertFrom-Json
        $wRow = Get-SqlValue "SELECT CONCAT(PaymentStatusId, '|', ProviderReference) FROM Donor.Donations WHERE DonationId = $wid"
        [void](Invoke-Api 'POST' 'Wishlist/Add' @{ eventId = $eventA } $mmDonor2 $MattMoneyBaseUrl)
        $before2 = Get-SqlValue "SELECT CONCAT(COUNT(*), '') FROM Donor.Donations WHERE DonorId = $donor2Id"
        Invoke-Sql "UPDATE dbo.UserDetails SET MM_UserId = NULL WHERE UserId = $donor2Id" | Out-Null
        $wp2 = Invoke-Api 'POST' 'Wishlist/Pay' @{ lines = @(@{ eventId = $eventA; amount = 12; donorTypeId = 1 }) } $mmDonor2 $MattMoneyBaseUrl
        $after2 = Get-SqlValue "SELECT CONCAT(COUNT(*), '') FROM Donor.Donations WHERE DonorId = $donor2Id"
        Add-Case 'P9-15' 'Wishlist Pay: MMAutoPayment with the OrgKey, the AppKey, the donor''s MattMoney id, the donation and the amount; Funded with MattMoney''s reference. A donor without a MattMoney account is refused before anything is saved' "201 Your Payment Has Been Processed Successfully.; request ok; 3|E2E-MM-$wid-$tag; 422 Set Up Your Payment Account Before Paying.; $before2 rows" "$($wp.Status) $($wp.Message); request $($autoCall.OrgKey -eq $issuedKey -and $autoCall.AppKey -eq $AppKey -and [int]$autoCall.MMUserId -eq 4343 -and [int]$autoCall.PaymentId -eq $wid -and [decimal]$autoCall.PaymentAmount -eq 12); $wRow; $($wp2.Status) $($wp2.Message); $after2 rows" ($wp.Status -eq 201 -and $wp.Message -eq 'Your Payment Has Been Processed Successfully.' -and $autoCall.OrgKey -eq $issuedKey -and [int]$autoCall.MMUserId -eq 4343 -and [int]$autoCall.PaymentId -eq $wid -and $wRow -eq "3|E2E-MM-$wid-$tag" -and $wp2.Status -eq 422 -and $wp2.Message -eq 'Set Up Your Payment Account Before Paying.' -and $after2 -eq $before2)

        $st = Invoke-Api 'POST' 'PaymentAccount/StartSetup' @{ organizationId = $orgA } $mmDonor2 $MattMoneyBaseUrl
        $setupCall = ($mm.Requests | Where-Object { $_.Path -eq 'api/MMPayment/MMAccessToken' } | Select-Object -Last 1).Body | ConvertFrom-Json
        $stB = Invoke-Api 'POST' 'PaymentAccount/StartSetup' @{ organizationId = $orgB } $mmDonor2 $MattMoneyBaseUrl
        $schedMm = Invoke-Api 'POST' 'Giving/SaveDonation' ([ordered]@{ eventId = $eventA; amount = 10; donationFrequency = 3; effectiveFrom = $today.ToString('yyyy-MM-dd'); authorizedUntil = $today.AddDays(6).ToString('yyyy-MM-dd'); recurringDays = $mask }) $mmDonor2 $MattMoneyBaseUrl
        Add-Case 'P9-16' 'Account set-up: the page for organisation A (PaymentId 0, Amount 0, IsRecurring, the donor''s id); refused for an organisation the donor is not a member of; a schedule of a donor without an account is saved and answers the account page' "200 Opening The Payment Page. page; request 0/0/True/$donor2Id; 422 Online Payment Is Not Available For This Organization.; 201 Saved Successfully. page" "$($st.Status) $($st.Message) page $([bool]$st.Data.redirectUrl); request $($setupCall.PaymentId)/$($setupCall.Amount)/$($setupCall.IsRecurring)/$($setupCall.PartnerUserId); $($stB.Status) $($stB.Message); $($schedMm.Status) $($schedMm.Message) page $([bool]$schedMm.Data.redirectUrl)" ($st.Status -eq 200 -and $st.Message -eq 'Opening The Payment Page.' -and [bool]$st.Data.redirectUrl -and [int]$setupCall.PaymentId -eq 0 -and [decimal]$setupCall.Amount -eq 0 -and $setupCall.IsRecurring -eq $true -and [int]$setupCall.PartnerUserId -eq $donor2Id -and $stB.Status -eq 422 -and $schedMm.Status -eq 201 -and $schedMm.Message -eq 'Saved Successfully.' -and [bool]$schedMm.Data.redirectUrl)

        $off = Invoke-Signed $MattMoneyBaseUrl 'Payment/OrganizationSettings' ([ordered]@{ partnerOrganizationId = $orgA; mmOrganizationId = 900000 + $orgA; isActive = $false; isCardEnabled = $true; isAchEnabled = $false })
        $markerOff = Get-SqlValue "SELECT CONCAT(MMOrganizationId, '|', IsAchEnable) FROM dbo.MattMoneyDetails WHERE OrganizationId = $orgA"
        $formOff = Invoke-Api 'GET' "Giving/GetDonationForm?eventId=$eventA" $null $mmDonor $MattMoneyBaseUrl
        $leakForm = $formOff.Raw -match 'orgKey|providerOrganizationId|providerUserId'
        Add-Case 'P9-17' 'Settings push inactive: the organisation stops taking payments (marker 0, the row kept); no key or provider id ever reaches the browser' "200 canPay False; 0|0; form canPay False; leak False" "$($off.Status) canPay $($off.Data.canPay); $markerOff; form canPay $($formOff.Data.canPay); leak $leakForm" ($off.Status -eq 200 -and $off.Data.canPay -eq $false -and $markerOff -eq '0|0' -and $formOff.Data.canPay -eq $false -and -not $leakForm)
    }
    else
    {
        'P9-10', 'P9-11', 'P9-12', 'P9-13', 'P9-14', 'P9-15', 'P9-16', 'P9-17' | ForEach-Object { Add-NotRun $_ 'MattMoney instance case' }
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
DELETE FROM Donor.PaymentCallback WHERE ProviderReference IN (SELECT ProviderReference FROM Donor.Donations WHERE DonorId IN (SELECT UserId FROM @Users) AND ProviderReference IS NOT NULL) OR ProviderReference LIKE 'E2E-MM-%$tag';
DELETE FROM Donor.Prayers WHERE DonorId IN (SELECT UserId FROM @Users);
DELETE FROM Donor.MyWishlist WHERE DonorId IN (SELECT UserId FROM @Users);
DELETE FROM Donor.Donations WHERE DonorId IN (SELECT UserId FROM @Users);
DELETE FROM dbo.RecurringTransactions WHERE DonorId IN (SELECT UserId FROM @Users);
DELETE FROM Donor.PaymentOrganization WHERE OrganizationId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM dbo.MattMoneyDetails WHERE OrganizationId IN (SELECT OrganizationId FROM @Orgs);
DELETE t FROM Donor.EventItem AS t INNER JOIN Donor.Event AS e ON e.EventId = t.EventId WHERE e.OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM Donor.Event WHERE OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE r FROM Donor.Ref_DonorDetails AS r INNER JOIN dbo.UserDetails AS u ON u.UserId = r.DonorId WHERE u.Email LIKE '$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE '$tag.%$domain';
DELETE FROM dbo.Organizations WHERE OrganizationId IN (SELECT OrganizationId FROM @Orgs);
COMMIT TRANSACTION;
SELECT CAST((SELECT COUNT(*) FROM Donor.Donations WHERE DonorId IN (SELECT UserId FROM @Users)) + (SELECT COUNT(*) FROM Donor.PaymentCallback WHERE ProviderReference LIKE 'E2E-MM-%$tag') + (SELECT COUNT(*) FROM Donor.Event WHERE EventName LIKE 'E2E % $tag') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE '$tag.%$domain') + (SELECT COUNT(*) FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org % $tag') + (SELECT COUNT(*) FROM Donor.PaymentOrganization AS p WHERE p.OrganizationId IN (SELECT OrganizationId FROM @Orgs)) AS varchar(12));
"@
    $left = Get-SqlValue $cleanup
    $legacyAfter = Get-SqlValue "SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(DonationId, PaymentStatusId, ProviderReference, FailedReason, IsDeleted, Amount, AutoChargeOn, IsAutowithdrawalComplete)), ':', (SELECT COUNT(*) FROM dbo.MattMoneyDetails), ':', (SELECT CHECKSUM_AGG(CHECKSUM(OrganizationId, MMOrganizationId, IsAchEnable)) FROM dbo.MattMoneyDetails), ':', (SELECT COUNT(*) FROM Donor.PaymentOrganization)) FROM Donor.Donations"
    Add-Case 'P9-99' 'Cleanup: the test organisations, accounts, events, donations, schedules, wishlist rows, callbacks and MattMoney set-ups are removed; the legacy donations and MattMoney rows are unchanged' "0 rows left; legacy $legacyChecksum" "$left rows left; legacy $legacyAfter" ($left -eq '0' -and $legacyAfter -eq $legacyChecksum)
    $env:SQLCMDPASSWORD = $null
    $callbackSecret = $null
    $listener.Stop(); $listener.Close()
    $fake.Stop(); $fake.Dispose(); $runspace.Close()
    $http.Dispose()
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$results | Where-Object { $_.Status -eq 'Fail' } | Format-List Id, Case, Expected, Actual | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -eq 'Fail' }).Count
$notRun = @($results | Where-Object { $_.Status -eq 'Not Run' }).Count
"Base URL: $BaseUrl    MattMoney URL: $MattMoneyBaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed - $notRun)    Failed: $failed    Not Run: $notRun"
if ($failed -gt 0) { exit 1 }
