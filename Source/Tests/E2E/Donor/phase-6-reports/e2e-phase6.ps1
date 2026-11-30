# End-to-end checks of Donor phase 6 (slice A: Donor List and Top Donor List; slice B: Event Based, Organization Based, Donation By Family and
# Donation By Individuals; slice C: the Admin Failed Donations report and Donor Groups; every report with its Excel export) against a running
# Donor API and the development database optionccom_ed.
# Usage (the API must be running in Development; direct: http://localhost:5086, through the gateway: http://localhost:5080/donor):
#   powershell -File e2e-phase6.ps1 [-BaseUrl http://localhost:5197]
# The connection string (ConnectionStrings:ConnString) is read from the user-secrets of the Donor API project and kept in memory only; nothing
# secret is printed or written. The script creates fictional organisations and accounts (e-mails ending @e2e.catholicconnect.local, organisation
# names 'E2E Org ... <tag>', random passwords encrypted with dbo.usp_Password_Encrypt), events, a category, groups, online donations (paid,
# failed by the legacy rule, excluded), in-hand cash, a gift and cheques (approved and rejected) of those organisations and accounts, and removes
# everything it created in the finally block. The reports only read: a checksum of the tables they read is compared before and after the report
# calls (no write), and the legacy rows of those tables are compared before the setup and after the cleanup. E6-17 (script 038) then adds an
# OptionC group of A and memberships of donor 1 in it and in the family group of B, and checks the Donor List counts only the groups of A.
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
Add-Type -AssemblyName System.IO.Compression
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

# Downloads an export and opens it as a workbook: the media type, the first two bytes (PK of a zip package), the sheet name and the number of
# rows written in the first sheet (rows of the title, the filters, the header, the data and the total; an empty row is not written).
function Get-Xlsx([string]$path, [string]$token)
{
    $request = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Get, "$BaseUrl/api/v1/$path")
    if ($token) { $request.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
    $response = $http.SendAsync($request).GetAwaiter().GetResult()
    $bytes = $response.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult()
    $type = if ($response.Content.Headers.ContentType) { $response.Content.Headers.ContentType.MediaType } else { '' }
    $name = if ($response.Content.Headers.ContentDisposition) { $response.Content.Headers.ContentDisposition.FileName.Trim('"') } else { '' }
    $rows = -1; $sheet = ''; $message = ''
    if ($bytes.Length -ge 2 -and [System.Text.Encoding]::ASCII.GetString($bytes, 0, 2) -eq 'PK')
    {
        $zip = New-Object System.IO.Compression.ZipArchive((New-Object System.IO.MemoryStream(, $bytes)), [System.IO.Compression.ZipArchiveMode]::Read)
        $entry = @($zip.Entries | Where-Object { $_.FullName -match '^xl/worksheets/sheet\d+\.xml$' } | Sort-Object FullName)[0]
        $xml = (New-Object System.IO.StreamReader($entry.Open())).ReadToEnd()
        $rows = ([regex]::Matches($xml, '<(\w+:)?row[ >]')).Count
        $book = (New-Object System.IO.StreamReader($zip.GetEntry('xl/workbook.xml').Open())).ReadToEnd()
        if ($book -match '<(\w+:)?sheet [^>]*name="([^"]+)"') { $sheet = $Matches[2] }
        $zip.Dispose()
    }
    elseif ($bytes.Length -gt 0)
    {
        try { $message = ([System.Text.Encoding]::UTF8.GetString($bytes) | ConvertFrom-Json).statusMessage } catch { $message = '' }
    }
    return [pscustomobject]@{ Status = [int]$response.StatusCode; Type = $type; Name = $name; Rows = $rows; Sheet = $sheet; Message = $message }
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

function Sum($items, [string]$name) { $total = [decimal]0; foreach ($item in @($items)) { $total += [decimal]$item.$name }; return $total }
function Ids($items, [string]$name) { return @($items | ForEach-Object { [int]$_.$name }) }
#endregion

$tag = "e2e$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$pass = @{ admin = New-Password; adminB = New-Password; donor = New-Password; donor2 = New-Password; donor3 = New-Password; sa = New-Password }
$mail = @{ admin = "$tag.admin$domain"; adminB = "$tag.adminb$domain"; donor = "$tag.donor$domain"; donor2 = "$tag.donor2$domain"; donor3 = "$tag.donor3$domain"; sa = "$tag.sa$domain" }
$today = (Get-Date).Date.ToString('yyyy-MM-dd')
$dates = "dateFrom=$today&dateTo=$today"
# The tables the reports read: their checksum before the setup and after the cleanup proves the legacy rows are unchanged; the same checksum taken
# after the setup and after the report calls proves the reports wrote nothing.
$tablesQuery = "SELECT CONCAT((SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(DonationId, EventId, DonorId, DonorTypeId, DonatedBy, PaymentMethod, Amount, TransactionOn, PaymentStatusId, DonateToOrgId, OrgDonationCategoryId, IsTransactionCompleted, FailedReason, IsDeleted))) FROM Donor.Donations), '|', (SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(InHandId, DonorTypeId, DonatedByGroup, DonatedDonorId, EventId, DonationType, OrganizationId, ReceivedOn, IsInkindEvent, IsOrgDonation, OrgDonationCategoryId))) FROM Donor.InKindOrCashInHand), '|', (SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(Ref_InHandCashId, Ref_InHandId, Amount))) FROM Donor.Ref_InHandCashDetails), '|', (SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(Ref_InKindId, Ref_InHandId, GiftType, GiftQuantity, InkindItemId, InkindQuantity, EstimatedAmount))) FROM Donor.Ref_InKindOrGiftDetails), '|', (SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(Ref_InHandChequeId, Ref_InHandId, ChequeAmount, ChequeNumber, ChequeDate, SubmittedOn, IsChequeStatus, Reason))) FROM Donor.Ref_InHandChequeDetails), '|', (SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(GroupId, GroupName, OrgId, IsDeleted, Purpose, IsFamilyGroup, IsOptionCGroup))) FROM Donor.GroupsDetails), '|', (SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(GMemberId, GroupId, DonorId, StatusId, IsGroupMemberExit, IsDeleted, RelationType))) FROM Donor.DonorGroupMembers), '|', (SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(CategoryId, CategoryName, OrgId, IsDeleted))) FROM Donor.OrgDonationPurposeCategory), '|', (SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(EventId, OrgId, EventName, StartDate, EndDate, StatusId, IsDeleted))) FROM Donor.Event))"
$legacyChecksum = Get-SqlValue $tablesQuery

# Every report endpoint of the phase (18), with a valid query, for the role checks.
$endpoints = @('DonorReport/GetFilters', 'DonorReport/GetList', 'DonorReport/Export', 'DonorReport/GetTopDonors', 'DonorReport/ExportTopDonors', 'DonationReport/GetEventBased', 'DonationReport/ExportEventBased', 'DonationReport/GetOrganizationBased', 'DonationReport/ExportOrganizationBased', 'DonationReport/GetFamily?groupId=1', 'DonationReport/ExportFamily?groupId=1', 'DonationReport/GetIndividual?donorId=1', 'DonationReport/ExportIndividual?donorId=1', 'FailedDonationReport/GetList', 'FailedDonationReport/Export', 'GroupReport/GetGroups', 'GroupReport/GetList', 'GroupReport/Export')

try
{
    #region Setup
    $stateId = [int](Get-SqlValue 'SELECT TOP (1) ID FROM dbo.States_Full ORDER BY ID')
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
INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, CreatedDate, CreatedBy, DMSRoleId, IsDMSAccess, IsDeleted, IsLastInsertedRow, JoinedDate, PhoneNumber, Gender, PhysicalState, PhysicalCity) VALUES
 (@A, 0, 'E2E', 'Admin',  '$($mail.admin)',  @p1, GETDATE(), 0, 2, 1, 0, 0, GETDATE(), '5550000002', 1, NULL, NULL),
 (@B, 0, 'E2E', 'AdminB', '$($mail.adminB)', @p2, GETDATE(), 0, 2, 1, 0, 0, GETDATE(), '5550000003', 1, NULL, NULL),
 (@A, 0, 'E2E', 'Donor',  '$($mail.donor)',  @p3, GETDATE(), 0, 3, 1, 0, 0, DATEADD(DAY, -1, DATEADD(YEAR, -3, GETDATE())), '5550000004', 2, $stateId, 'Testville'),
 (@A, 0, 'E2E', 'Donor2', '$($mail.donor2)', @p4, GETDATE(), 0, 3, 1, 0, 0, GETDATE(), '5550000005', 2, NULL, NULL),
 (@B, 0, 'E2E', 'Donor3', '$($mail.donor3)', @p5, GETDATE(), 0, 3, 1, 0, 0, GETDATE(), '5550000006', 2, NULL, NULL),
 (@A, 0, 'E2E', 'Super',  '$($mail.sa)',     @p6, GETDATE(), 0, 1, 1, 0, 0, GETDATE(), '5550000001', 1, NULL, NULL);
DECLARE @Admin int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.admin)');
DECLARE @Donor int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.donor)'), @Donor2 int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.donor2)');
DECLARE @Donor3 int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.donor3)');
INSERT INTO Donor.GroupsDetails (GroupName, CreatedBy, CreatedDate, OrgId, IsDeleted, IsFamilyGroup, IsOptionCGroup, Purpose) VALUES
 ('E2E Family $tag', @Donor, GETDATE(), @A, 0, 1, 0, 'Family Giving'),
 ('E2E Friends $tag', @Donor2, GETDATE(), @A, 0, 0, 0, NULL),
 ('E2E Family B $tag', @Donor3, GETDATE(), @B, 0, 1, 0, NULL);
DECLARE @GF int = (SELECT GroupId FROM Donor.GroupsDetails WHERE GroupName = 'E2E Family $tag'), @GR int = (SELECT GroupId FROM Donor.GroupsDetails WHERE GroupName = 'E2E Friends $tag');
DECLARE @GB int = (SELECT GroupId FROM Donor.GroupsDetails WHERE GroupName = 'E2E Family B $tag');
INSERT INTO Donor.DonorGroupMembers (GroupId, DonorId, IsGroupAdmin, StatusId, InvitedDate, AcceptedDate, IsDeleted, IsGroupMemberExit, Email, InvitedBy, IsSuperAdmin, Issubscribed, RelationType) VALUES
 (@GF, @Donor, 1, 2, GETDATE(), GETDATE(), 0, 0, '$($mail.donor)', @Donor, 1, 1, 102),
 (@GF, @Donor2, 0, 2, GETDATE(), GETDATE(), 0, 0, '$($mail.donor2)', @Donor, 0, 1, 101),
 (@GF, @Admin, 0, 1, GETDATE(), NULL, 0, 0, '$($mail.admin)', @Donor, 0, 1, NULL),
 (@GR, @Donor2, 1, 2, GETDATE(), GETDATE(), 0, 0, '$($mail.donor2)', @Donor2, 1, 1, NULL),
 (@GB, @Donor3, 1, 2, GETDATE(), GETDATE(), 0, 0, '$($mail.donor3)', @Donor3, 1, 1, NULL);
INSERT INTO Donor.OrgDonationPurposeCategory (CategoryName, OrgId, IsDeleted, CreatedOn) VALUES ('E2E Building $tag', @A, 0, GETDATE()), ('E2E Other $tag', @B, 0, GETDATE());
DECLARE @CatA int = (SELECT CategoryId FROM Donor.OrgDonationPurposeCategory WHERE CategoryName = 'E2E Building $tag');
DECLARE @CatB int = (SELECT CategoryId FROM Donor.OrgDonationPurposeCategory WHERE CategoryName = 'E2E Other $tag');
COMMIT TRANSACTION;
SELECT CONCAT(@A, '|', @B, '|', @Admin, '|', @Donor, '|', @Donor2, '|', @Donor3, '|', @GF, '|', @GR, '|', @GB, '|', @CatA, '|', @CatB);
"@
    $ids = (Get-SqlValue $setup).Split('|')
    $orgA = [int]$ids[0]; $orgB = [int]$ids[1]; $adminId = [int]$ids[2]; $donorId = [int]$ids[3]; $donor2Id = [int]$ids[4]; $donor3Id = [int]$ids[5]
    $familyA = [int]$ids[6]; $friendsA = [int]$ids[7]; $familyB = [int]$ids[8]; $catA = [int]$ids[9]; $catB = [int]$ids[10]

    $adminToken = Get-Token $mail.admin $pass.admin
    $adminBToken = Get-Token $mail.adminB $pass.adminB
    $donorToken = Get-Token $mail.donor $pass.donor
    $saToken = Get-Token $mail.sa $pass.sa

    function New-Event([string]$name, [int]$start, [int]$end, [int]$status, [string]$token)
    {
        $startDate = (Get-Date).Date.AddDays($start).ToString('yyyy-MM-dd'); $endDate = (Get-Date).Date.AddDays($end).ToString('yyyy-MM-dd')
        $form = [ordered]@{ eventName = "E2E $name $tag"; description = "Fictional $name"; startDate = $startDate; startTime = '10:00:00'; endDate = $endDate; endTime = '12:00:00'; location = 'Parish Hall'; isFundRaising = $true; targetAmount = 1000; statusId = $status; isGlobalShare = $true; items = @() }
        return [int](Invoke-Api 'POST' 'Event/Create' $form $token).Data.eventId
    }

    $e1 = New-Event 'Feast' 0 5 2 $adminToken
    $e2 = New-Event 'Retreat' 1 2 1 $adminToken
    $eB = New-Event 'OrgB' 0 5 2 $adminBToken

    # Donations of organisation A (amounts chosen so every total is checkable):
    #   donor:  online 100.00 (E1, Credit Card, Funded), online 25.00 (organisation, category A, eCheck, Funded), cash 50.00 (E1), gift 30.00 (E1,
    #           estimate, Rice x2), cheque 20.00 approved (E1), cheque 60.00 rejected (E1, "Signature Missing");
    #   donor2: online 40.00 as the family group (E1, Funded);
    #   failed online (legacy rule): 7.00 status 0 completed, 9.00 status 2 completed with a failed reason; left out: 11.00 Pending (7) completed,
    #           13.00 status 0 not completed;  donor3 (organisation B): online 500.00 to the event of B, Funded.
    $donations = @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
INSERT INTO Donor.Donations (DonationFequency, IsAutoPayment, IsAutowithdrawalComplete, EventId, DonorId, DonorTypeId, DonatedBy, PaymentMethod, Amount, TransactionOn, PaymentStatusId, DonateToOrgId, OrgDonationCategoryId, IsTransactionCompleted, FailedReason, IsDeleted) VALUES
 (1, 0, 0, $e1, $donorId, 1, $donorId, 'Credit Card', 100.00, GETDATE(), 3, 0, 0, 1, NULL, 0),
 (1, 0, 0, 0, $donorId, 1, $donorId, 'eCheck', 25.00, GETDATE(), 3, $orgA, $catA, 1, NULL, 0),
 (1, 0, 0, $e1, $donor2Id, 2, $familyA, 'Credit Card', 40.00, GETDATE(), 3, 0, 0, 1, NULL, 0),
 (1, 0, 0, $e1, $donorId, 1, $donorId, 'Credit Card', 7.00, GETDATE(), 0, 0, 0, 1, NULL, 0),
 (1, 0, 0, $e1, $donor2Id, 1, $donor2Id, 'Credit Card', 9.00, GETDATE(), 2, 0, 0, 1, N'Card Declined', 0),
 (1, 0, 0, $e1, $donorId, 1, $donorId, 'Credit Card', 11.00, GETDATE(), 7, 0, 0, 1, NULL, 0),
 (1, 0, 0, $e1, $donorId, 1, $donorId, 'Credit Card', 13.00, GETDATE(), 0, 0, 0, 0, NULL, 0),
 (1, 0, 0, $eB, $donor3Id, 1, $donor3Id, 'Credit Card', 500.00, GETDATE(), 3, 0, 0, 1, NULL, 0);
DECLARE @H TABLE (Kind int, InHandId int);
INSERT INTO Donor.InKindOrCashInHand (FromInHand, DonorTypeId, DonatedByGroup, DonatedDonorId, EventId, DonationType, OrganizationId, ReceivedBy, ReceivedOn, Description, IsInkindEvent, IsOrgDonation, OrgDonationCategoryId)
 OUTPUT inserted.DonationType * 10 + CASE WHEN inserted.Description LIKE '%rejected%' THEN 1 ELSE 0 END, inserted.InHandId INTO @H
 VALUES (1, 1, 0, $donorId, $e1, 1, $orgA, $adminId, GETDATE(), 'E2E cash', 0, 0, 0),
        (1, 1, 0, $donorId, $e1, 2, $orgA, $adminId, GETDATE(), 'E2E gift', 0, 0, 0),
        (1, 1, 0, $donorId, $e1, 3, $orgA, $adminId, GETDATE(), 'E2E cheque approved', 0, 0, 0),
        (1, 1, 0, $donorId, $e1, 3, $orgA, $adminId, GETDATE(), 'E2E cheque rejected', 0, 0, 0);
INSERT INTO Donor.Ref_InHandCashDetails (Ref_InHandId, Amount) SELECT InHandId, 50.00 FROM @H WHERE Kind = 10;
INSERT INTO Donor.Ref_InKindOrGiftDetails (Ref_InHandId, GiftType, GiftQuantity, InkindItemId, InkindQuantity, IsInkind, EstimatedAmount) SELECT InHandId, 'Rice', 2, 0, 0, 0, 30.00 FROM @H WHERE Kind = 20;
INSERT INTO Donor.Ref_InHandChequeDetails (Ref_InHandId, ChequeAmount, AccountNumber, ChequeNumber, ChequeDate, SubmittedOn, IsChequeStatus, Reason)
 SELECT InHandId, CASE WHEN Kind = 31 THEN 60.00 ELSE 20.00 END, '12345', CASE WHEN Kind = 31 THEN '9002' ELSE '9001' END, CAST(GETDATE() AS date), CAST(GETDATE() AS date), CASE WHEN Kind = 31 THEN 2 ELSE 1 END, CASE WHEN Kind = 31 THEN 'Signature Missing' ELSE '' END FROM @H WHERE Kind IN (30, 31);
COMMIT TRANSACTION;
SELECT COUNT(*) FROM @H;
"@
    $inHand = Get-SqlValue $donations
    Add-Case 'E6-00' 'Setup: organisations A and B, Admins A and B, donors 1 and 2 of A (donor 1 joined 3 years ago, with a state), donor 3 of B, a retired SuperAdmin account of A (refused at sign-in, script 070); family and friends groups of A, a family group of B; categories of A and B; events of A (Active, Planning) and B; the online, in-hand and failed donations' 'tokens; 3 events; 4 in-hand headers' "tokens $([bool]$adminToken)/$([bool]$adminBToken)/$([bool]$donorToken)/$([bool]$saToken); events $e1/$e2/$eB; in-hand $inHand" ([bool]$adminToken -and [bool]$adminBToken -and [bool]$donorToken -and -not [bool]$saToken -and $e1 -gt 0 -and $e2 -gt 0 -and $eB -gt 0 -and $inHand -eq '4')
    $afterSetup = Get-SqlValue $tablesQuery
    #endregion

    #region Refusals
    $anonymous = @($endpoints | Where-Object { (Invoke-Api 'GET' $_ $null '').Status -ne 401 })
    $donorRole = @($endpoints | Where-Object { (Invoke-Api 'GET' $_ $null $donorToken).Status -ne 403 })
    $superAdmin = @($endpoints | Where-Object { (Invoke-Api 'GET' $_ $null $saToken).Status -ne 401 })
    Add-Case 'E6-01' "Refusals on all $($endpoints.Count) report endpoints: without a token; as a Donor; as the retired SuperAdmin (no token)" '401 everywhere; 403 everywhere; 401 everywhere' "not 401: [$($anonymous -join ', ')]; not 403 (Donor): [$($donorRole -join ', ')]; not 401 (SuperAdmin): [$($superAdmin -join ', ')]" ($anonymous.Count -eq 0 -and $donorRole.Count -eq 0 -and $superAdmin.Count -eq 0)

    $v1 = Invoke-Api 'GET' "DonationReport/GetEventBased?dateFrom=$today&dateTo=$((Get-Date).Date.AddDays(-1).ToString('yyyy-MM-dd'))" $null $adminToken
    $v2 = Invoke-Api 'GET' 'DonationReport/GetEventBased?kind=3' $null $adminToken
    $v3 = Invoke-Api 'GET' 'DonorReport/GetList?sortBy=gender' $null $adminToken
    $v4 = Invoke-Api 'GET' 'DonorReport/GetList?amountFrom=500&amountTo=100' $null $adminToken
    $v5 = Invoke-Api 'GET' 'DonationReport/GetFamily' $null $adminToken
    $v6 = Invoke-Api 'GET' 'FailedDonationReport/GetList?listKind=3' $null $adminToken
    $v7 = Invoke-Api 'GET' "DonorReport/Export?dateFrom=$today&dateTo=2000-01-01" $null $adminToken
    Add-Case 'E6-02' 'Validation (400 before the action): end before start; kind 3; an unknown sort; amount from above to; Donation By Family without a group; listKind 3; an export with end before start' '400 End Date Cannot Be Less Than Start Date.; 400 Select A Valid Donation Type.; 400 Select A Valid Sort.; 400 Select A Valid Range.; 400 Select A Family Group.; 400 Select A Valid List.; 400' "$($v1.Status) $($v1.Errors -join '/'); $($v2.Status) $($v2.Errors -join '/'); $($v3.Status) $($v3.Errors -join '/'); $($v4.Status) $($v4.Errors -join '/'); $($v5.Status) $($v5.Errors -join '/'); $($v6.Status) $($v6.Errors -join '/'); $($v7.Status)" ($v1.Status -eq 400 -and $v1.Errors -contains 'End Date Cannot Be Less Than Start Date.' -and $v2.Status -eq 400 -and $v2.Errors -contains 'Select A Valid Donation Type.' -and $v3.Status -eq 400 -and $v3.Errors -contains 'Select A Valid Sort.' -and $v4.Status -eq 400 -and $v4.Errors -contains 'Select A Valid Range.' -and $v5.Status -eq 400 -and $v5.Errors -contains 'Select A Family Group.' -and $v6.Status -eq 400 -and $v6.Errors -contains 'Select A Valid List.' -and $v7.Status -eq 400)
    #endregion

    #region Slice A: Donor List and Top Donor List
    $f = Invoke-Api 'GET' 'DonorReport/GetFilters' $null $adminToken
    $fB = Invoke-Api 'GET' 'DonorReport/GetFilters' $null $adminBToken
    Add-Case 'E6-03' 'Filter bounds of A: 2 events; the largest member money total is donor 1 (100 + 25 + 50 + 20 = 195.00, no gift, no rejected cheque); the longest membership 3 years; organisation B: 1 event, 500.00' '200 2 / 195.00 / 3; 1 / 500.00 / 0' "$($f.Status) $($f.Data.eventsCount) / $($f.Data.maxAmountDonated) / $($f.Data.yearCount); $($fB.Data.eventsCount) / $($fB.Data.maxAmountDonated) / $($fB.Data.yearCount)" ($f.Status -eq 200 -and [int]$f.Data.eventsCount -eq 2 -and [decimal]$f.Data.maxAmountDonated -eq 195 -and [int]$f.Data.yearCount -eq 3 -and [int]$fB.Data.eventsCount -eq 1 -and [decimal]$fB.Data.maxAmountDonated -eq 500 -and [int]$fB.Data.yearCount -eq 0)

    $all = Invoke-Api 'GET' 'DonorReport/GetList?pageSize=100' $null $adminToken
    $donorRow = @($all.Data.items | Where-Object { [int]$_.donorId -eq $donorId })[0]
    $donor2Row = @($all.Data.items | Where-Object { [int]$_.donorId -eq $donor2Id })[0]
    Add-Case 'E6-04' 'Donor List of A (no filter): the Admin and donors 1 and 2 (not the SuperAdmin, not donor 3 of B); donor 1: Female, 1 donated event, 3 years, 195.00, 1 group (the invited Admin is not counted); donor 2: 40.00, 2 groups; totalAmount = the sum of Funds Donated = 235.00' "200 3 rows; Female/1/3/195.00/1; 40.00/2; 235.00 = sum" "$($all.Status) $($all.Data.totalCount) rows; $($donorRow.genderName)/$($donorRow.donatedEventCount)/$($donorRow.associationYears)/$($donorRow.fundsDonated)/$($donorRow.groupCount); $($donor2Row.fundsDonated)/$($donor2Row.groupCount); $($all.Data.totalAmount) = $(Sum $all.Data.items 'fundsDonated')" ($all.Status -eq 200 -and [int]$all.Data.totalCount -eq 3 -and $donorRow.genderName -eq 'Female' -and [int]$donorRow.donatedEventCount -eq 1 -and [int]$donorRow.associationYears -eq 3 -and [decimal]$donorRow.fundsDonated -eq 195 -and [int]$donorRow.groupCount -eq 1 -and [decimal]$donor2Row.fundsDonated -eq 40 -and [int]$donor2Row.groupCount -eq 2 -and [decimal]$all.Data.totalAmount -eq 235 -and (Sum $all.Data.items 'fundsDonated') -eq [decimal]$all.Data.totalAmount)

    $byState = Invoke-Api 'GET' "DonorReport/GetList?stateId=$stateId" $null $adminToken
    $byAmount = Invoke-Api 'GET' 'DonorReport/GetList?amountFrom=100&amountTo=1000' $null $adminToken
    $byEvents = Invoke-Api 'GET' 'DonorReport/GetList?eventsFrom=1&eventsTo=5' $null $adminToken
    $byYears = Invoke-Api 'GET' 'DonorReport/GetList?associationYears=3' $null $adminToken
    $below = Invoke-Api 'GET' 'DonorReport/GetList?associationYears=0' $null $adminToken
    $inactive = Invoke-Api 'GET' 'DonorReport/GetList?donorStatus=1' $null $adminToken
    $joined = Invoke-Api 'GET' "DonorReport/GetList?$dates" $null $adminToken
    $search = Invoke-Api 'GET' "DonorReport/GetList?search=$tag.donor2" $null $adminToken
    $sorted = Invoke-Api 'GET' 'DonorReport/GetList?sortBy=amount&sortDescending=true&pageSize=1&pageNumber=2' $null $adminToken
    Add-Case 'E6-05' 'Donor List filters, search, sort and paging: state; funds 100 to 1,000; 1 to 5 donated events; 3 years; Below 1 Year; Inactive; joined today; e-mail prefix; funds descending, page 2 of size 1 (donor 2)' "1 [$donorId]; 1; 2; 1; 2; 0; 2; 1 [$donor2Id]; [$donor2Id] of 3" "$($byState.Data.totalCount) [$((Ids $byState.Data.items 'donorId') -join ',')]; $($byAmount.Data.totalCount); $($byEvents.Data.totalCount); $($byYears.Data.totalCount); $($below.Data.totalCount); $($inactive.Data.totalCount); $($joined.Data.totalCount); $($search.Data.totalCount) [$((Ids $search.Data.items 'donorId') -join ',')]; [$((Ids $sorted.Data.items 'donorId') -join ',')] of $($sorted.Data.totalCount)" ([int]$byState.Data.totalCount -eq 1 -and ((Ids $byState.Data.items 'donorId') -join ',') -eq "$donorId" -and [int]$byAmount.Data.totalCount -eq 1 -and [int]$byEvents.Data.totalCount -eq 2 -and [int]$byYears.Data.totalCount -eq 1 -and [int]$below.Data.totalCount -eq 2 -and [int]$inactive.Data.totalCount -eq 0 -and [int]$joined.Data.totalCount -eq 2 -and [int]$search.Data.totalCount -eq 1 -and ((Ids $search.Data.items 'donorId') -join ',') -eq "$donor2Id" -and ((Ids $sorted.Data.items 'donorId') -join ',') -eq "$donor2Id" -and [int]$sorted.Data.totalCount -eq 3)

    $x = Get-Xlsx 'DonorReport/Export?sortBy=amount&sortDescending=true' $adminToken
    $x0 = Get-Xlsx 'DonorReport/Export?search=zzzz-no-such-donor' $adminToken
    Add-Case 'E6-06' 'Donor List export: a real .xlsx named DonorList.xlsx; its data rows (the rows of the export minus those of an export with no match) equal totalCount' "200 xlsx DonorList.xlsx; 3 data rows" "$($x.Status) $($x.Type) $($x.Name); $($x.Rows - $x0.Rows) data rows" ($x.Status -eq 200 -and $x.Type -eq 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet' -and $x.Name -eq 'DonorList.xlsx' -and ($x.Rows - $x0.Rows) -eq [int]$all.Data.totalCount)

    $top = Invoke-Api 'GET' 'DonorReport/GetTopDonors?sortBy=funds&sortDescending=true' $null $adminToken
    $topName = Invoke-Api 'GET' 'DonorReport/GetTopDonors' $null $adminToken
    $first = @($top.Data.items)[0]
    $tx = Get-Xlsx 'DonorReport/ExportTopDonors?sortBy=gifts' $adminToken
    $tx0 = Get-Xlsx 'DonorReport/ExportTopDonors?search=zzzz' $adminToken
    Add-Case 'E6-07' 'Top Donor List of A: donors 1 and 2 (the Admin gave nothing); funds descending: donor 1 first (195.00 funds, 30.00 gifts); totalFunds 235.00 and totalGifts 30.00 = the sums; by name by default; the export (TopDonorList.xlsx) has totalCount data rows' "200 2; $donorId 195.00/30.00; 235.00/30.00; name order; 200 TopDonorList.xlsx 2" "$($top.Status) $($top.Data.totalCount); $($first.donorId) $($first.fundsRaised)/$($first.estimatedGiftsValue); $($top.Data.totalFunds)/$($top.Data.totalGifts); names $((@($topName.Data.items) | ForEach-Object { $_.donorName }) -join ' | '); $($tx.Status) $($tx.Name) $($tx.Rows - $tx0.Rows)" ($top.Status -eq 200 -and [int]$top.Data.totalCount -eq 2 -and [int]$first.donorId -eq $donorId -and [decimal]$first.fundsRaised -eq 195 -and [decimal]$first.estimatedGiftsValue -eq 30 -and [decimal]$top.Data.totalFunds -eq 235 -and [decimal]$top.Data.totalGifts -eq 30 -and (Sum $top.Data.items 'fundsRaised') -eq [decimal]$top.Data.totalFunds -and @($topName.Data.items)[0].donorName -eq 'Donor, E2E' -and $tx.Status -eq 200 -and $tx.Name -eq 'TopDonorList.xlsx' -and ($tx.Rows - $tx0.Rows) -eq 2)
    #endregion

    #region Slice B: donation reports
    $ev = Invoke-Api 'GET' "DonationReport/GetEventBased?$dates&pageSize=100" $null $adminToken
    $evAs = (@($ev.Data.items) | ForEach-Object { $_.donatedAs } | Sort-Object) -join ','
    $evAsExpected = (@('By Cash', 'By CC', 'By Check') | Sort-Object) -join ','
    $evGift = Invoke-Api 'GET' "DonationReport/GetEventBased?$dates&kind=2" $null $adminToken
    $evGroup = Invoke-Api 'GET' "DonationReport/GetEventBased?$dates&donorTypeId=2" $null $adminToken
    $evActive = Invoke-Api 'GET' "DonationReport/GetEventBased?$dates&eventStatusId=2&eventId=$e1" $null $adminToken
    $evDone = Invoke-Api 'GET' "DonationReport/GetEventBased?$dates&eventStatusId=3" $null $adminToken
    $evOther = Invoke-Api 'GET' "DonationReport/GetEventBased?eventId=$eB" $null $adminToken
    $evPage = Invoke-Api 'GET' "DonationReport/GetEventBased?$dates&pageSize=2&pageNumber=2&sortBy=amount" $null $adminToken
    Add-Case 'E6-08' 'Event Based of A, today: cash/online individual rows (online 100, cash 50, approved cheque 20; no failed, pending or rejected row) with Donated As and eventTotal 170.00 = Grand Total = the sum; gifts: the Rice line 30.00 (Estimated Grand Total); group mode: the family group 40.00 with groupTotal; Active status with the event: 3; Completed: 0; an event of B: 404; page 2 of size 2 (sortBy ignored): 1 row' "200 3 $evAsExpected 170.00 = 170.00 (eventTotal 170.00); 1 Rice x2 30.00; 1 E2E Family $tag 40.00/40.00; 3; 0; 404 No Record Found.; 1" "$($ev.Status) $($ev.Data.totalCount) $evAs $($ev.Data.totalAmount) = $(Sum $ev.Data.items 'amount') (eventTotal $(@($ev.Data.items)[0].eventTotal)); $($evGift.Data.totalCount) $(@($evGift.Data.items)[0].giftType) x$(@($evGift.Data.items)[0].quantity) $($evGift.Data.totalAmount); $($evGroup.Data.totalCount) $(@($evGroup.Data.items)[0].groupName) $($evGroup.Data.totalAmount)/$(@($evGroup.Data.items)[0].groupTotal); $($evActive.Data.totalCount); $($evDone.Data.totalCount); $($evOther.Status) $($evOther.Message); $(@($evPage.Data.items).Count)" ($ev.Status -eq 200 -and [int]$ev.Data.totalCount -eq 3 -and $evAs -eq $evAsExpected -and [decimal]$ev.Data.totalAmount -eq 170 -and (Sum $ev.Data.items 'amount') -eq 170 -and [decimal]@($ev.Data.items)[0].eventTotal -eq 170 -and [int]$evGift.Data.totalCount -eq 1 -and @($evGift.Data.items)[0].giftType -eq 'Rice' -and [int]@($evGift.Data.items)[0].quantity -eq 2 -and [decimal]$evGift.Data.totalAmount -eq 30 -and [int]$evGroup.Data.totalCount -eq 1 -and @($evGroup.Data.items)[0].groupName -eq "E2E Family $tag" -and [decimal]$evGroup.Data.totalAmount -eq 40 -and [decimal]@($evGroup.Data.items)[0].groupTotal -eq 40 -and [int]$evActive.Data.totalCount -eq 3 -and [int]$evDone.Data.totalCount -eq 0 -and $evOther.Status -eq 404 -and $evOther.Message -eq 'No Record Found.' -and @($evPage.Data.items).Count -eq 1)

    $evx = Get-Xlsx "DonationReport/ExportEventBased?$dates" $adminToken
    $evx0 = Get-Xlsx "DonationReport/ExportEventBased?$dates&search=zzzz" $adminToken
    $evxOther = Get-Xlsx "DonationReport/ExportEventBased?eventId=$eB" $adminToken
    Add-Case 'E6-09' 'Event Based export: EventDonations.xlsx with totalCount data rows; an event of B: 404' '200 EventDonations.xlsx 3; 404' "$($evx.Status) $($evx.Name) $($evx.Rows - $evx0.Rows); $($evxOther.Status)" ($evx.Status -eq 200 -and $evx.Name -eq 'EventDonations.xlsx' -and ($evx.Rows - $evx0.Rows) -eq 3 -and $evxOther.Status -eq 404)

    $org = Invoke-Api 'GET' "DonationReport/GetOrganizationBased?$dates" $null $adminToken
    $orgCat = Invoke-Api 'GET' "DonationReport/GetOrganizationBased?$dates&categoryId=$catA" $null $adminToken
    $orgOther = Invoke-Api 'GET' "DonationReport/GetOrganizationBased?categoryId=$catB" $null $adminToken
    $orgRow = @($org.Data.items)[0]
    $orgx = Get-Xlsx "DonationReport/ExportOrganizationBased?$dates" $adminToken
    $orgx0 = Get-Xlsx "DonationReport/ExportOrganizationBased?$dates&search=zzzz" $adminToken
    Add-Case 'E6-10' 'Organization Based of A, today: the online organisation donation 25.00 (By eCheck, its category, categoryTotal 25.00 = Grand Total); filtered by the category of A: 1; a category of B: 404; the export OrganizationDonation.xlsx with totalCount data rows' "200 1 By eCheck E2E Building $tag 25.00/25.00 org True; 1; 404; 200 OrganizationDonation.xlsx 1" "$($org.Status) $($org.Data.totalCount) $($orgRow.donatedAs) $($orgRow.categoryName) $($orgRow.categoryTotal)/$($org.Data.totalAmount) org $($orgRow.isOrgDonation); $($orgCat.Data.totalCount); $($orgOther.Status); $($orgx.Status) $($orgx.Name) $($orgx.Rows - $orgx0.Rows)" ($org.Status -eq 200 -and [int]$org.Data.totalCount -eq 1 -and $orgRow.donatedAs -eq 'By eCheck' -and $orgRow.categoryName -eq "E2E Building $tag" -and [decimal]$orgRow.categoryTotal -eq 25 -and [decimal]$org.Data.totalAmount -eq 25 -and $orgRow.isOrgDonation -eq $true -and [int]$orgCat.Data.totalCount -eq 1 -and $orgOther.Status -eq 404 -and $orgx.Status -eq 200 -and $orgx.Name -eq 'OrganizationDonation.xlsx' -and ($orgx.Rows - $orgx0.Rows) -eq 1)

    $fam = Invoke-Api 'GET' "DonationReport/GetFamily?groupId=$familyA&$dates" $null $adminToken
    $famFriends = Invoke-Api 'GET' "DonationReport/GetFamily?groupId=$friendsA" $null $adminToken
    $famB = Invoke-Api 'GET' "DonationReport/GetFamily?groupId=$familyB" $null $adminToken
    $famRow = @($fam.Data.items)[0]
    $famx = Get-Xlsx "DonationReport/ExportFamily?groupId=$familyA&$dates" $adminToken
    $famx0 = Get-Xlsx "DonationReport/ExportFamily?groupId=$familyA&$dates&search=zzzz" $adminToken
    $famxB = Get-Xlsx "DonationReport/ExportFamily?groupId=$familyB" $adminToken
    Add-Case 'E6-11' 'Donation By Family: the family group of A answers donor 2''s group donation 40.00 with his relation (Mother); a friends group: 404; the family group of B: 404; the export FamilyDonation.xlsx with totalCount data rows, and 404 for B' "200 1 $donor2Id Mother 40.00; 404; 404; 200 FamilyDonation.xlsx 1; 404" "$($fam.Status) $($fam.Data.totalCount) $($famRow.donorId) $($famRow.relationName) $($fam.Data.totalAmount); $($famFriends.Status); $($famB.Status); $($famx.Status) $($famx.Name) $($famx.Rows - $famx0.Rows); $($famxB.Status)" ($fam.Status -eq 200 -and [int]$fam.Data.totalCount -eq 1 -and [int]$famRow.donorId -eq $donor2Id -and $famRow.relationName -eq 'Mother' -and [decimal]$fam.Data.totalAmount -eq 40 -and $famFriends.Status -eq 404 -and $famB.Status -eq 404 -and $famx.Status -eq 200 -and $famx.Name -eq 'FamilyDonation.xlsx' -and ($famx.Rows - $famx0.Rows) -eq 1 -and $famxB.Status -eq 404)

    $ind = Invoke-Api 'GET' "DonationReport/GetIndividual?donorId=$donorId&$dates&pageSize=100" $null $adminToken
    $indGift = Invoke-Api 'GET' "DonationReport/GetIndividual?donorId=$donorId&$dates&kind=2" $null $adminToken
    $indB = Invoke-Api 'GET' "DonationReport/GetIndividual?donorId=$donor3Id" $null $adminToken
    $indSorted = Invoke-Api 'GET' "DonationReport/GetIndividual?donorId=$donorId&$dates&sortBy=amount&sortDescending=true" $null $adminToken
    $indOrg = @($ind.Data.items | Where-Object { $_.isOrgDonation }).Count
    $indx = Get-Xlsx "DonationReport/ExportIndividual?donorId=$donorId&$dates" $adminToken
    $indx0 = Get-Xlsx "DonationReport/ExportIndividual?donorId=$donorId&$dates&search=zzzz" $adminToken
    Add-Case 'E6-12' 'Donation By Individuals of donor 1, today: online 100, organisation 25, cash 50, cheque 20 = 195.00 = the sum (1 organisation row); gifts 30.00; donor 3 of B: 404; amount descending starts with 100.00; the export IndividualDonation.xlsx with totalCount data rows' "200 4 195.00 = 195.00 org 1; 30.00; 404; 100.00; 200 IndividualDonation.xlsx 4" "$($ind.Status) $($ind.Data.totalCount) $($ind.Data.totalAmount) = $(Sum $ind.Data.items 'amount') org $indOrg; $($indGift.Data.totalAmount); $($indB.Status); $(@($indSorted.Data.items)[0].amount); $($indx.Status) $($indx.Name) $($indx.Rows - $indx0.Rows)" ($ind.Status -eq 200 -and [int]$ind.Data.totalCount -eq 4 -and [decimal]$ind.Data.totalAmount -eq 195 -and (Sum $ind.Data.items 'amount') -eq 195 -and $indOrg -eq 1 -and [decimal]$indGift.Data.totalAmount -eq 30 -and $indB.Status -eq 404 -and [decimal]@($indSorted.Data.items)[0].amount -eq 100 -and $indx.Status -eq 200 -and $indx.Name -eq 'IndividualDonation.xlsx' -and ($indx.Rows - $indx0.Rows) -eq 4)
    #endregion

    #region Slice C: Failed Donations and Donor Groups
    $fo = Invoke-Api 'GET' "FailedDonationReport/GetList?$dates&pageSize=100" $null $adminToken
    $foStatus = (@($fo.Data.items) | Sort-Object { [decimal]$_.amount } | ForEach-Object { "$(([decimal]$_.amount).ToString('0.00', [System.Globalization.CultureInfo]::InvariantCulture)):$($_.paymentStatusName):$($_.failedReason)" }) -join ','
    $foB = Invoke-Api 'GET' "FailedDonationReport/GetList?$dates" $null $adminBToken
    $fc = Invoke-Api 'GET' "FailedDonationReport/GetList?listKind=2&$dates" $null $adminToken
    $fcRow = @($fc.Data.items)[0]
    $foSorted = Invoke-Api 'GET' "FailedDonationReport/GetList?$dates&sortBy=amount" $null $adminToken
    $fox = Get-Xlsx "FailedDonationReport/Export?$dates" $adminToken
    $fox0 = Get-Xlsx "FailedDonationReport/Export?$dates&search=zzzz" $adminToken
    $fcx = Get-Xlsx "FailedDonationReport/Export?listKind=2&$dates" $adminToken
    $fcx0 = Get-Xlsx "FailedDonationReport/Export?listKind=2&$dates&search=zzzz" $adminToken
    Add-Case 'E6-13' 'Failed Donations (owner Q2, the legacy rule): online = the completed donations of A that are neither Funded nor Pending (7.00 New, 9.00 Rejected with its failed reason; not 11.00 Pending, not 13.00 not completed) with Grand Total 16.00; organisation B sees none of them; checks = the rejected cheque 60.00 with its reason and number; amount ascending starts with 7.00; the exports (FailedDonations.xlsx, sheets Online Donations / Check Donations) with totalCount data rows' "200 2 7.00:New:,9.00:Rejected:Card Declined 16.00; 0; 1 60.00 Signature Missing 9002; 7.00; FailedDonations.xlsx Online Donations 2; Check Donations 1" "$($fo.Status) $($fo.Data.totalCount) $foStatus $($fo.Data.totalAmount); $($foB.Data.totalCount); $($fc.Data.totalCount) $($fcRow.amount) $($fcRow.failedReason) $($fcRow.chequeNumber); $(@($foSorted.Data.items)[0].amount); $($fox.Name) $($fox.Sheet) $($fox.Rows - $fox0.Rows); $($fcx.Sheet) $($fcx.Rows - $fcx0.Rows)" ($fo.Status -eq 200 -and [int]$fo.Data.totalCount -eq 2 -and $foStatus -eq '7.00:New:,9.00:Rejected:Card Declined' -and [decimal]$fo.Data.totalAmount -eq 16 -and [int]$foB.Data.totalCount -eq 0 -and [int]$fc.Data.totalCount -eq 1 -and [decimal]$fcRow.amount -eq 60 -and $fcRow.failedReason -eq 'Signature Missing' -and $fcRow.chequeNumber -eq '9002' -and [decimal]@($foSorted.Data.items)[0].amount -eq 7 -and $fox.Name -eq 'FailedDonations.xlsx' -and $fox.Sheet -eq 'Online Donations' -and ($fox.Rows - $fox0.Rows) -eq 2 -and $fcx.Sheet -eq 'Check Donations' -and ($fcx.Rows - $fcx0.Rows) -eq 1)

    $gp = Invoke-Api 'GET' 'GroupReport/GetGroups' $null $adminToken
    $gl = Invoke-Api 'GET' 'GroupReport/GetList?pageSize=100' $null $adminToken
    $glRows = (@($gl.Data.items) | ForEach-Object { "$($_.groupId):$([int][bool]$_.isFamilyGroup):$($_.activeCount)/$($_.inactiveCount)" }) -join ','
    $glOne = Invoke-Api 'GET' "GroupReport/GetList?groupId=$friendsA" $null $adminToken
    $glB = Invoke-Api 'GET' "GroupReport/GetList?groupId=$familyB" $null $adminToken
    $glSorted = Invoke-Api 'GET' 'GroupReport/GetList?sortBy=active&sortDescending=true' $null $adminToken
    $gx = Get-Xlsx 'GroupReport/Export' $adminToken
    $gx0 = Get-Xlsx 'GroupReport/Export?search=zzzz' $adminToken
    $gxB = Get-Xlsx "GroupReport/Export?groupId=$familyB" $adminToken
    # The export writes a Family Groups and a Friends Groups row before the blocks: 2 groups + 2 sub-header rows.
    Add-Case 'E6-14' 'Donor Groups of A: the picker lists the family and friends groups (not B''s); the list puts the family group first: 2 active (donors 1 and 2), 1 inactive (the invited Admin); the friends group 1/0; one group by id; a group of B: 404; the export DonorGroups.xlsx (2 groups + 2 sub-header rows), 404 for B' "200 2 [$familyA,$friendsA]; $($familyA):1:2/1,$($friendsA):0:1/0; 1; 404; family first; 200 DonorGroups.xlsx 4; 404" "$($gp.Status) $(@($gp.Data).Count) [$(((Ids $gp.Data 'groupId') | Sort-Object) -join ',')]; $glRows; $($glOne.Data.totalCount); $($glB.Status); first $(@($glSorted.Data.items)[0].groupId); $($gx.Status) $($gx.Name) $($gx.Rows - $gx0.Rows); $($gxB.Status)" ($gp.Status -eq 200 -and @($gp.Data).Count -eq 2 -and (((Ids $gp.Data 'groupId') | Sort-Object) -join ',') -eq ((@($familyA, $friendsA) | Sort-Object) -join ',') -and $glRows -eq "$($familyA):1:2/1,$($friendsA):0:1/0" -and [int]$glOne.Data.totalCount -eq 1 -and $glB.Status -eq 404 -and [int]@($glSorted.Data.items)[0].groupId -eq $familyA -and $gx.Status -eq 200 -and $gx.Name -eq 'DonorGroups.xlsx' -and ($gx.Rows - $gx0.Rows) -eq 4 -and $gxB.Status -eq 404)

    $results.Add([pscustomobject]@{ Id = 'E6-15'; Case = 'An export of more than 10,000 rows answers 422 "Too Many Rows To Export. Narrow The Filters."'; Expected = '422'; Actual = 'not testable on the development data (no organisation has 10,000 report rows; the 100,000-row seed is waived by the owner); covered by the service tests'; Status = 'Not Run' })

    $afterReports = Get-SqlValue $tablesQuery
    Add-Case 'E6-16' 'The reports wrote nothing: the checksum of the tables they read is the same after the setup and after every report and export call' 'unchanged' "$(if ($afterReports -eq $afterSetup) { 'unchanged' } else { "changed ($afterSetup -> $afterReports)" })" ($afterReports -eq $afterSetup)

    # Group scope of the Donor List (script 038): donor 1 of A also becomes a joined member of the family group of B and of an OptionC group;
    # the Donor List of A still counts only the family group of A. Run after E6-16, since it writes memberships (removed in the finally block).
    $crossOrg = @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
INSERT INTO Donor.GroupsDetails (GroupName, CreatedBy, CreatedDate, OrgId, IsDeleted, IsFamilyGroup, IsOptionCGroup, Purpose) VALUES ('E2E OptionC $tag', $donorId, GETDATE(), $orgA, 0, 0, 1, NULL);
DECLARE @GO int = (SELECT GroupId FROM Donor.GroupsDetails WHERE GroupName = 'E2E OptionC $tag');
INSERT INTO Donor.DonorGroupMembers (GroupId, DonorId, IsGroupAdmin, StatusId, InvitedDate, AcceptedDate, IsDeleted, IsGroupMemberExit, Email, InvitedBy, IsSuperAdmin, Issubscribed, RelationType) VALUES
 ($familyB, $donorId, 0, 2, GETDATE(), GETDATE(), 0, 0, '$($mail.donor)', $donor3Id, 0, 1, NULL),
 (@GO, $donorId, 1, 2, GETDATE(), GETDATE(), 0, 0, '$($mail.donor)', $donorId, 1, 1, NULL);
COMMIT TRANSACTION;
SELECT COUNT(*) FROM Donor.DonorGroupMembers AS gm INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId WHERE gm.DonorId = $donorId AND gm.StatusId = 2 AND ISNULL(gm.IsDeleted, 0) = 0 AND ISNULL(g.IsDeleted, 0) = 0;
"@
    $joinedAll = Get-SqlValue $crossOrg
    $scoped = Invoke-Api 'GET' "DonorReport/GetList?search=$tag.donor&pageSize=100" $null $adminToken
    $scopedRow = @($scoped.Data.items | Where-Object { [int]$_.donorId -eq $donorId })[0]
    Add-Case 'E6-17' 'Group scope of the Donor List (038): donor 1 of A, also a joined member of the family group of B and of an OptionC group, shows only the groups of A (1), though he has 3 joined groups in all' "3 joined in all; 200 groupCount 1" "$joinedAll joined in all; $($scoped.Status) groupCount $($scopedRow.groupCount)" ($joinedAll -eq '3' -and $scoped.Status -eq 200 -and $null -ne $scopedRow -and [int]$scopedRow.groupCount -eq 1)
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
DECLARE @InHand TABLE (InHandId int PRIMARY KEY);
INSERT INTO @InHand SELECT InHandId FROM Donor.InKindOrCashInHand WHERE OrganizationId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM Donor.Ref_InHandCashDetails WHERE Ref_InHandId IN (SELECT InHandId FROM @InHand);
DELETE FROM Donor.Ref_InKindOrGiftDetails WHERE Ref_InHandId IN (SELECT InHandId FROM @InHand);
DELETE FROM Donor.Ref_InHandChequeDetails WHERE Ref_InHandId IN (SELECT InHandId FROM @InHand);
DELETE FROM Donor.InKindOrCashInHand WHERE InHandId IN (SELECT InHandId FROM @InHand);
DELETE FROM Donor.Donations WHERE DonorId IN (SELECT UserId FROM @Users);
DELETE gm FROM Donor.DonorGroupMembers AS gm INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId WHERE g.OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM Donor.GroupsDetails WHERE OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM Donor.OrgDonationPurposeCategory WHERE OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM Donor.EventFundRaisingStatus WHERE EventId IN (SELECT EventId FROM @Events);
DELETE FROM Donor.EventImage WHERE EventId IN (SELECT EventId FROM @Events);
DELETE FROM Donor.EventItem WHERE EventId IN (SELECT EventId FROM @Events);
DELETE FROM Donor.Event WHERE EventId IN (SELECT EventId FROM @Events);
DELETE FROM Donor.Ref_DonorDetails WHERE DonorId IN (SELECT UserId FROM @Users) OR OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM dbo.UserDetails WHERE UserId IN (SELECT UserId FROM @Users);
DELETE FROM dbo.Organizations WHERE OrganizationId IN (SELECT OrganizationId FROM @Orgs);
COMMIT TRANSACTION;
SELECT CAST((SELECT COUNT(*) FROM Donor.Donations WHERE DonorId IN (SELECT UserId FROM @Users)) + (SELECT COUNT(*) FROM Donor.InKindOrCashInHand WHERE Description LIKE 'E2E %' AND OrganizationId IN (SELECT OrganizationId FROM @Orgs)) + (SELECT COUNT(*) FROM Donor.GroupsDetails WHERE GroupName LIKE 'E2E % $tag') + (SELECT COUNT(*) FROM Donor.OrgDonationPurposeCategory WHERE CategoryName LIKE 'E2E % $tag') + (SELECT COUNT(*) FROM Donor.Event WHERE EventName LIKE 'E2E % $tag') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE '$tag.%$domain') + (SELECT COUNT(*) FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org % $tag') AS varchar(12));
"@
    $left = Get-SqlValue $cleanup
    $legacyAfter = Get-SqlValue $tablesQuery
    Add-Case 'E6-99' 'Cleanup: the test organisations, accounts, groups, categories, events and donations are removed; the legacy rows of every table the reports read are unchanged' '0 rows left; legacy unchanged' "$left rows left; legacy $(if ($legacyAfter -eq $legacyChecksum) { 'unchanged' } else { "changed ($legacyChecksum -> $legacyAfter)" })" ($left -eq '0' -and $legacyAfter -eq $legacyChecksum)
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
