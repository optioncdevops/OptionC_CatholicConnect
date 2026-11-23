# End-to-end checks of Donor phase 7 (the Donor dashboard, the Admin dashboard, the Super Admin counters and the donor's notification bell) against
# a running Donor API and the development database optionccom_ed.
# Usage (the API must be running in Development; direct: http://localhost:5086, through the gateway: http://localhost:5080/donor):
#   powershell -File e2e-phase7.ps1 [-BaseUrl http://localhost:5197]
# The connection string (ConnectionStrings:ConnString) is read from the user-secrets of the Donor API project and kept in memory only; nothing
# secret is printed or written. The script creates fictional organisations and accounts (e-mails ending @e2e.catholicconnect.local, organisation
# names 'E2E Org ... <tag>', random passwords encrypted with dbo.usp_Password_Encrypt), events, an item, groups, a share, an invitation, pledges and
# donations (online paid, failed, of last year; in-hand cash, a gift, cheques approved and rejected) of those organisations and accounts, and
# removes everything it created in the finally block. The dashboards only read: a checksum of the tables they read is compared before and after
# the dashboard calls (no write), and the legacy rows of those tables are compared before the setup and after the cleanup. The two writes of the
# phase's links (Group/MarkRead and Commitment/DeleteMine of phases 1 and 2) run after that check.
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
    return [pscustomobject]@{ Status = [int]$response.StatusCode; Raw = $raw; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }) }
}

function Invoke-Api([string]$method, [string]$path, $body, [string]$token)
{
    $json = $null
    if ($null -ne $body) { $json = $body | ConvertTo-Json -Compress -Depth 8 }
    return Send $method "$BaseUrl/api/v1/$path" $json $token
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
function Money($value) { return ([decimal]$value).ToString('0.00', [System.Globalization.CultureInfo]::InvariantCulture) }
#endregion

$tag = "e2e$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$pass = @{ admin = New-Password; adminB = New-Password; donor = New-Password; donor2 = New-Password; donor3 = New-Password; sa = New-Password }
$mail = @{ admin = "$tag.admin$domain"; adminB = "$tag.adminb$domain"; donor = "$tag.donor$domain"; donor2 = "$tag.donor2$domain"; donor3 = "$tag.donor3$domain"; donor4 = "$tag.donor4$domain"; sa = "$tag.sa$domain" }
$todayDate = (Get-Date).Date
$monthStart = New-Object DateTime($todayDate.Year, $todayDate.Month, 1)
$monthEnd = $monthStart.AddMonths(1).AddDays(-1)
# The tables the dashboards read: their checksum before the setup and after the cleanup proves the legacy rows are unchanged; the same checksum taken
# after the setup and after the dashboard calls proves the dashboards wrote nothing.
$tablesQuery = "SELECT CONCAT((SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(DonationId, EventId, DonorId, DonorTypeId, DonatedBy, PaymentMethod, Amount, TransactionOn, PaymentStatusId, DonateToOrgId, DonationFequency, FuzeId, IsDeleted))) FROM Donor.Donations), '|', (SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(InHandId, DonorTypeId, DonatedByGroup, DonatedDonorId, EventId, DonationType, OrganizationId, ReceivedOn, IsOrgDonation))) FROM Donor.InKindOrCashInHand), '|', (SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(Ref_InHandCashId, Ref_InHandId, Amount))) FROM Donor.Ref_InHandCashDetails), '|', (SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(Ref_InKindId, Ref_InHandId, GiftQuantity, InkindQuantity, EstimatedAmount))) FROM Donor.Ref_InKindOrGiftDetails), '|', (SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(Ref_InHandChequeId, Ref_InHandId, ChequeAmount, IsChequeStatus))) FROM Donor.Ref_InHandChequeDetails), '|', (SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(GroupId, GroupName, OrgId, IsDeleted))) FROM Donor.GroupsDetails), '|', (SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(GMemberId, GroupId, DonorId, StatusId, IsGroupMemberExit, IsDeleted, IsReaded, Issubscribed))) FROM Donor.DonorGroupMembers), '|', (SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(CommitmentId, EventId, ItemId, DonatedDonorId, CommittedQuantity, IsItemReceived))) FROM Donor.Commitments), '|', (SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(SharedId, EventId, GroupId, SharedBy))) FROM Donor.EventsSharedViaGroup), '|', (SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(EventId, OrgId, EventName, StartDate, EndDate, StatusId, IsDeleted, TargetAmount))) FROM Donor.Event), '|', (SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(OrganizationId, OrganizationName, CreatedDate, DMSEndDate, IsDMSAccess))) FROM dbo.Organizations))"
$legacyChecksum = Get-SqlValue $tablesQuery

$endpoints = @('Dashboard/GetDonorDashboard', 'Dashboard/GetAdminDashboard', 'Dashboard/GetSuperAdminDashboard', 'Dashboard/GetNotifications')

try
{
    #region Setup
    # Organisation A: the Admin, donors 1 and 2 (donor 1 joined 3 years ago), donor 4 (deleted, joined today), the SuperAdmin; organisation B: its
    # Admin and donor 3. Events of A (all fund-raising unless said): E1 Active today..+5 (goal 1,000), E2 Planning +1..+2, E3 Active +10..+11
    # (goal 50), EX Active today..+3 (goal 10), E5 Completed, started this year and already ended, a deleted event and a non-fund-raising event;
    # event EB of B. Groups of A: the family group (donors 1 and 2 joined) with E1 shared in it by donor 2; the friends group of donor 2 with an
    # open, unread invitation of donor 1.
    $past = if ($todayDate.DayOfYear -gt 12) { 10 } else { 0 }
    $setup = @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @Today date = CAST(GETDATE() AS date);
INSERT INTO dbo.Organizations (OrganizationName, IsDMSAccess, DMSStartDate, DMSEndDate, CreatedDate, SchoolEMail, OrgState, OrgCountry) VALUES
 ('E2E Org A $tag', 1, DATEADD(DAY, -1, @Today), DATEADD(DAY, 7, @Today), @Today, NULL, 'NY', 'United States'),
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
 (@A, 0, 'E2E', 'Donor',  '$($mail.donor)',  @p3, GETDATE(), 0, 3, 1, 0, 0, DATEADD(YEAR, -3, GETDATE()), '5550000004', 2),
 (@A, 0, 'E2E', 'Donor2', '$($mail.donor2)', @p4, GETDATE(), 0, 3, 1, 0, 0, GETDATE(), '5550000005', 2),
 (@B, 0, 'E2E', 'Donor3', '$($mail.donor3)', @p5, GETDATE(), 0, 3, 1, 0, 0, GETDATE(), '5550000006', 2),
 (@A, 0, 'E2E', 'Donor4', '$($mail.donor4)', NULL, GETDATE(), 0, 3, 1, 1, 0, GETDATE(), '5550000007', 2),
 (@A, 0, 'E2E', 'Super',  '$($mail.sa)',     @p6, GETDATE(), 0, 1, 1, 0, 0, GETDATE(), '5550000001', 1);
DECLARE @Admin int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.admin)');
DECLARE @Donor int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.donor)'), @Donor2 int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.donor2)');
DECLARE @Donor3 int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.donor3)');
INSERT INTO Donor.Event (OrgId, EventName, Description, StartDate, EndDate, Location, IsFundRaising, TargetAmount, StatusId, IsGlobalShare, IsDeleted, CreatedOn, CreatedBy) VALUES
 (@A, N'E2E Feast $tag',   N'Fictional', @Today, DATEADD(DAY, 5, @Today), N'Hall', 1, 1000, 2, 1, 0, SYSDATETIME(), @Admin),
 (@A, N'E2E Retreat $tag', N'Fictional', DATEADD(DAY, 1, @Today), DATEADD(DAY, 2, @Today), N'Hall', 1, 1000, 1, 1, 0, SYSDATETIME(), @Admin),
 (@A, N'E2E Gala $tag',    N'Fictional', DATEADD(DAY, 10, @Today), DATEADD(DAY, 11, @Today), N'Hall', 1, 50, 2, 1, 0, SYSDATETIME(), @Admin),
 (@A, N'E2E Drive $tag',   N'Fictional', @Today, DATEADD(DAY, 3, @Today), N'Hall', 1, 10, 2, 1, 0, SYSDATETIME(), @Admin),
 (@A, N'E2E Past $tag',    N'Fictional', DATEADD(DAY, -$past, @Today), DATEADD(DAY, -$past + 2, @Today), N'Hall', 1, 1000, 3, 1, 0, SYSDATETIME(), @Admin),
 (@A, N'E2E Deleted $tag', N'Fictional', DATEADD(DAY, 1, @Today), DATEADD(DAY, 2, @Today), N'Hall', 1, 1000, 2, 1, 1, SYSDATETIME(), @Admin),
 (@A, N'E2E Social $tag',  N'Fictional', DATEADD(DAY, 1, @Today), DATEADD(DAY, 2, @Today), N'Hall', 0, 0, 2, 1, 0, SYSDATETIME(), @Admin),
 (@B, N'E2E OrgB $tag',    N'Fictional', @Today, DATEADD(DAY, 5, @Today), N'Hall', 1, 1000, 2, 1, 0, SYSDATETIME(), @Admin);
DECLARE @E1 int = (SELECT EventId FROM Donor.Event WHERE EventName = N'E2E Feast $tag'), @E2 int = (SELECT EventId FROM Donor.Event WHERE EventName = N'E2E Retreat $tag');
DECLARE @E3 int = (SELECT EventId FROM Donor.Event WHERE EventName = N'E2E Gala $tag'), @EX int = (SELECT EventId FROM Donor.Event WHERE EventName = N'E2E Drive $tag');
DECLARE @E5 int = (SELECT EventId FROM Donor.Event WHERE EventName = N'E2E Past $tag'), @EB int = (SELECT EventId FROM Donor.Event WHERE EventName = N'E2E OrgB $tag');
INSERT INTO Donor.EventItem (EventId, ItemName, RequiredQuantity, IsActive, IsDeleted, CreatedOn, CreatedBy) VALUES (@E1, N'Blankets', 10, 1, 0, SYSDATETIME(), @Admin);
DECLARE @Item int = (SELECT ItemId FROM Donor.EventItem WHERE EventId = @E1);
INSERT INTO Donor.GroupsDetails (GroupName, CreatedBy, CreatedDate, OrgId, IsDeleted, IsFamilyGroup, IsOptionCGroup, Purpose) VALUES
 ('E2E Family $tag', @Donor, GETDATE(), @A, 0, 1, 0, NULL), ('E2E Friends $tag', @Donor2, GETDATE(), @A, 0, 0, 0, NULL);
DECLARE @GF int = (SELECT GroupId FROM Donor.GroupsDetails WHERE GroupName = 'E2E Family $tag'), @GR int = (SELECT GroupId FROM Donor.GroupsDetails WHERE GroupName = 'E2E Friends $tag');
INSERT INTO Donor.DonorGroupMembers (GroupId, DonorId, IsGroupAdmin, StatusId, InvitedDate, AcceptedDate, IsDeleted, IsGroupMemberExit, Email, InvitedBy, IsSuperAdmin, Issubscribed, IsReaded) VALUES
 (@GF, @Donor, 1, 2, GETDATE(), GETDATE(), 0, 0, '$($mail.donor)', @Donor, 1, 1, 1),
 (@GF, @Donor2, 0, 2, GETDATE(), GETDATE(), 0, 0, '$($mail.donor2)', @Donor, 0, 1, 1),
 (@GR, @Donor2, 1, 2, GETDATE(), GETDATE(), 0, 0, '$($mail.donor2)', @Donor2, 1, 1, 1),
 (@GR, @Donor, 0, 1, GETDATE(), NULL, 0, 0, '$($mail.donor)', @Donor2, 0, 1, 0);
INSERT INTO Donor.EventsSharedViaGroup (EventId, GroupId, SharedBy, Description, SharedOn) VALUES (@E1, @GF, @Donor2, NULL, GETDATE());
INSERT INTO Donor.Commitments (EventId, DonorTypeId, DonatedByGroup, DonatedDonorId, ItemId, CommittedQuantity, IsItemReceived, CommittedOn, ReceivedOn) VALUES (@E1, 1, 0, @Donor, @Item, 3, 0, @Today, NULL);
COMMIT TRANSACTION;
SELECT CONCAT(@A, '|', @B, '|', @Admin, '|', @Donor, '|', @Donor2, '|', @Donor3, '|', @E1, '|', @E2, '|', @E3, '|', @EX, '|', @E5, '|', @EB, '|', @GF, '|', @GR, '|', (SELECT CommitmentId FROM Donor.Commitments WHERE DonatedDonorId = @Donor), '|', (SELECT EventId FROM Donor.Event WHERE EventName = N'E2E Social $tag'));
"@
    $ids = (Get-SqlValue $setup).Split('|')
    $orgA = [int]$ids[0]; $orgB = [int]$ids[1]; $adminId = [int]$ids[2]; $donorId = [int]$ids[3]; $donor2Id = [int]$ids[4]; $donor3Id = [int]$ids[5]
    $e1 = [int]$ids[6]; $e2 = [int]$ids[7]; $e3 = [int]$ids[8]; $eX = [int]$ids[9]; $e5 = [int]$ids[10]; $eB = [int]$ids[11]; $familyA = [int]$ids[12]; $friendsA = [int]$ids[13]; $pledgeId = [int]$ids[14]; $eSocial = [int]$ids[15]

    # Donations (amounts chosen so every total is checkable):
    #   donor 1: online 100.00 (E1, Credit Card, Funded), 25.00 (organisation A, eCheck, Funded), 30.00 (EX, Credit Card, Funded), 5.00 (E1, Funded,
    #            one year ago), 7.00 (E1, status 0: not counted); a money pledge 15.00 (E1, frequency 2, unpaid); cash 50.00 (E1), gift 30.00 (E1,
    #            Rice x2), cheque 20.00 approved (E1), cheque 60.00 rejected (E1);
    #   donor 2: online 40.00 as the family group (E1, Funded);  donor 3 (organisation B): online 500.00 (EB, Funded).
    $donations = @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
INSERT INTO Donor.Donations (DonationFequency, IsAutoPayment, IsAutowithdrawalComplete, EventId, DonorId, DonorTypeId, DonatedBy, PaymentMethod, Amount, TransactionOn, PaymentStatusId, DonateToOrgId, OrgDonationCategoryId, IsTransactionCompleted, IsDeleted) VALUES
 (1, 0, 0, $e1, $donorId, 1, $donorId, 'Credit Card', 100.00, GETDATE(), 3, 0, 0, 1, 0),
 (1, 0, 0, 0, $donorId, 1, $donorId, 'eCheck', 25.00, GETDATE(), 3, $orgA, 0, 1, 0),
 (1, 0, 0, $eX, $donorId, 1, $donorId, 'Credit Card', 30.00, GETDATE(), 3, 0, 0, 1, 0),
 (1, 0, 0, $e1, $donorId, 1, $donorId, 'Credit Card', 5.00, DATEADD(YEAR, -1, GETDATE()), 3, 0, 0, 1, 0),
 (1, 0, 0, $e1, $donorId, 1, $donorId, 'Credit Card', 7.00, GETDATE(), 0, 0, 0, 0, 0),
 (2, 0, 0, $e1, $donorId, 1, $donorId, 'Credit Card', 15.00, GETDATE(), 0, 0, 0, 0, 0),
 (1, 0, 0, $e1, $donor2Id, 2, $familyA, 'Credit Card', 40.00, GETDATE(), 3, 0, 0, 1, 0),
 (1, 0, 0, $eB, $donor3Id, 1, $donor3Id, 'Credit Card', 500.00, GETDATE(), 3, 0, 0, 1, 0);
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
SELECT CONCAT((SELECT COUNT(*) FROM @H), '|', (SELECT DonationId FROM Donor.Donations WHERE DonorId = $donorId AND DonationFequency = 2));
"@
    $made = (Get-SqlValue $donations).Split('|')
    $moneyPledge = [int]$made[1]

    $adminToken = Get-Token $mail.admin $pass.admin
    $adminBToken = Get-Token $mail.adminB $pass.adminB
    $donorToken = Get-Token $mail.donor $pass.donor
    $donor3Token = Get-Token $mail.donor3 $pass.donor3
    $saToken = Get-Token $mail.sa $pass.sa
    Add-Case 'E7-00' 'Setup: organisations A (licence ends in 7 days) and B, their Admins, donors 1, 2 (A) and 3 (B), a deleted donor 4 (A), the SuperAdmin; 7 events of A and 1 of B; an item, a pledge and a money pledge; the family group with a share, the friends group with an open invitation; the donations' 'tokens; 4 in-hand headers' "tokens $([bool]$adminToken)/$([bool]$adminBToken)/$([bool]$donorToken)/$([bool]$donor3Token)/$([bool]$saToken); in-hand $($made[0])" ([bool]$adminToken -and [bool]$adminBToken -and [bool]$donorToken -and [bool]$donor3Token -and [bool]$saToken -and $made[0] -eq '4' -and $moneyPledge -gt 0)
    $afterSetup = Get-SqlValue $tablesQuery
    #endregion

    #region Refusals
    $roleOf = @{ 'Dashboard/GetDonorDashboard' = 'donor'; 'Dashboard/GetAdminDashboard' = 'admin'; 'Dashboard/GetSuperAdminDashboard' = 'sa'; 'Dashboard/GetNotifications' = 'donor' }
    $tokens = @{ donor = $donorToken; admin = $adminToken; sa = $saToken }
    $anonymous = @($endpoints | Where-Object { (Invoke-Api 'GET' $_ $null '').Status -ne 401 })
    $wrongRole = New-Object System.Collections.Generic.List[string]
    foreach ($endpoint in $endpoints) { foreach ($role in @('donor', 'admin', 'sa')) { if ($role -ne $roleOf[$endpoint]) { $status = (Invoke-Api 'GET' $endpoint $null $tokens[$role]).Status; if ($status -ne 403) { $wrongRole.Add("$endpoint as $role = $status") } } } }
    Add-Case 'E7-01' "Refusals on the $($endpoints.Count) dashboard endpoints: without a token; with every other role (Donor, Admin, SuperAdmin)" '401 everywhere; 403 for every other role' "not 401: [$($anonymous -join ', ')]; not 403: [$($wrongRole -join ', ')]" ($anonymous.Count -eq 0 -and $wrongRole.Count -eq 0)
    #endregion

    #region Donor dashboard
    $d = Invoke-Api 'GET' 'Dashboard/GetDonorDashboard' $null $donorToken
    $t = $d.Data.totals
    Add-Case 'E7-02' 'Donor 1 totals: Year to Date = 100 + 25 + 30 + cash 50 + approved cheque 20 = 225.00 (not the 5.00 of last year, the unpaid 7.00, the money pledge or the rejected cheque); Overall 230.00; gifts 2 / 30.00; Active Events of A = Feast, Retreat, Gala, Drive (fund-raising, Planning or Active, not deleted) = 4; commitments = the item pledge and the money pledge = 2' '200 225.00 / 230.00 / 2 / 30.00 / 4 / 2' "$($d.Status) $(Money $t.yearToDateAmount) / $(Money $t.overallAmount) / $($t.giftQuantity) / $(Money $t.giftAmount) / $($t.activeEventCount) / $($t.commitmentCount)" ($d.Status -eq 200 -and [decimal]$t.yearToDateAmount -eq 225 -and [decimal]$t.overallAmount -eq 230 -and [int]$t.giftQuantity -eq 2 -and [decimal]$t.giftAmount -eq 30 -and [int]$t.activeEventCount -eq 4 -and [int]$t.commitmentCount -eq 2)

    $recent = @($d.Data.recentDonations)
    $methods = (@($recent | ForEach-Object { $_.paymentMethod }) | Sort-Object) -join ','
    $expectedMethods = (@('By CC', 'By CC', 'By CC', 'By eCheck', 'By Cash', 'By Gift', 'By Cheque') | Sort-Object) -join ','
    $orgRow = @($recent | Where-Object { $_.isOrgDonation })[0]
    $newest = [datetime]$recent[0].donatedOn; $oldest = [datetime]$recent[-1].donatedOn
    Add-Case 'E7-03' 'Donor 1 recent donations: the 7 counted rows (online 100, 25, 30 and last year''s 5; cash; the gift; the approved cheque), newest first (last year''s row last); the organisation donation names organisation A; methods By CC / By eCheck / By Cash / By Gift / By Cheque' "7; $expectedMethods; org E2E Org A $tag 25.00; newest first" "$($recent.Count); $methods; org $($orgRow.organizationName) $(Money $orgRow.amount); $(if ($newest -ge $oldest -and [decimal]$recent[-1].amount -eq 5) { 'newest first' } else { 'not ordered' })" ($recent.Count -eq 7 -and $methods -eq $expectedMethods -and $orgRow.organizationName -eq "E2E Org A $tag" -and [decimal]$orgRow.amount -eq 25 -and $newest -ge $oldest -and [decimal]$recent[-1].amount -eq 5)

    $commit = @($d.Data.recentCommitments)
    $kinds = (@($commit | ForEach-Object { "$($_.kindId):$($_.giftName)" }) | Sort-Object) -join ','
    $inv = @($d.Data.eventInvitations)
    Add-Case 'E7-04' 'Donor 1 commitments (the rows of My Commitments): the Blankets pledge x3 and the money pledge 15.00 ("Cash"); event invitations: Feast shared in the family group by donor 2' "2 1:Blankets,2:Cash; 1 $e1 E2E Family $tag 'E2E Donor2'" "$($commit.Count) $kinds; $($inv.Count) $($inv[0].eventId) $($inv[0].groupName) '$($inv[0].invitedBy)'" ($commit.Count -eq 2 -and $kinds -eq '1:Blankets,2:Cash' -and $inv.Count -eq 1 -and [int]$inv[0].eventId -eq $e1 -and $inv[0].groupName -eq "E2E Family $tag" -and $inv[0].invitedBy -eq 'E2E Donor2')

    $d3 = Invoke-Api 'GET' 'Dashboard/GetDonorDashboard' $null $donor3Token
    Add-Case 'E7-05' 'Scope: donor 3 (organisation B) sees only his own giving (500.00, 1 active event of B), none of donor 1''s rows' '200 500.00 / 1 / 1 recent / 0 commitments / 0 invitations' "$($d3.Status) $(Money $d3.Data.totals.overallAmount) / $($d3.Data.totals.activeEventCount) / $(@($d3.Data.recentDonations).Count) recent / $(@($d3.Data.recentCommitments).Count) commitments / $(@($d3.Data.eventInvitations).Count) invitations" ($d3.Status -eq 200 -and [decimal]$d3.Data.totals.overallAmount -eq 500 -and [int]$d3.Data.totals.activeEventCount -eq 1 -and @($d3.Data.recentDonations).Count -eq 1 -and @($d3.Data.recentCommitments).Count -eq 0 -and @($d3.Data.eventInvitations).Count -eq 0)

    $n = Invoke-Api 'GET' 'Dashboard/GetNotifications' $null $donorToken
    $n3 = Invoke-Api 'GET' 'Dashboard/GetNotifications' $null $donor3Token
    Add-Case 'E7-06' 'Bell: donor 1 has one open, unread invitation (the friends group of A); donor 3 none' "200 1 [$friendsA]; 0" "$($n.Status) $($n.Data.totalCount) [$((Ids $n.Data.items 'groupId') -join ',')]; $($n3.Data.totalCount)" ($n.Status -eq 200 -and [int]$n.Data.totalCount -eq 1 -and ((Ids $n.Data.items 'groupId') -join ',') -eq "$friendsA" -and [int]$n3.Data.totalCount -eq 0)
    #endregion

    #region Admin dashboard
    $a = Invoke-Api 'GET' 'Dashboard/GetAdminDashboard' $null $adminToken
    $f = $a.Data.funds; $c = $a.Data.counts
    Add-Case 'E7-07' 'Admin A funds (Donor.fn_OrganizationDonation, as phases 4 and 6): Overall = online 100 + 25 + 30 + 5 + 40 + cash 50 + gift 30 + approved cheque 20 = 300.00; Year to Date 295.00 (not last year''s 5.00); gifts 2 / 30.00; not organisation B''s 500.00' '200 295.00 / 300.00 / 2 / 30.00' "$($a.Status) $(Money $f.yearToDateAmount) / $(Money $f.overallAmount) / $($f.giftQuantity) / $(Money $f.giftAmount)" ($a.Status -eq 200 -and [decimal]$f.yearToDateAmount -eq 295 -and [decimal]$f.overallAmount -eq 300 -and [int]$f.giftQuantity -eq 2 -and [decimal]$f.giftAmount -eq 30)

    $licence = [int](Get-SqlValue "SELECT DATEDIFF(DAY, CAST(GETDATE() AS date), DMSEndDate) FROM dbo.Organizations WHERE OrganizationId = $orgA")
    Add-Case 'E7-08' 'Admin A counts: donors = the Admin and donors 1, 2 (not the SuperAdmin, not the deleted donor 4) = 3, joined this year 2 (donor 1 joined 3 years ago); retention Overall 3 / 4 = 75.0, Year to Date 2 / 3 = 66.7 (one decimal); events Year to Date 1 (Past: started this year, ended), Overall 5 (not the deleted or non-fund-raising events); licence 7 days' "3 / 2 / 75.0 / 66.7 / 1 / 5 / $licence" "$($c.donorsOverall) / $($c.donorsYearToDate) / $($c.retentionOverall) / $($c.retentionYearToDate) / $($c.eventsYearToDate) / $($c.eventsOverall) / $($c.licenceDaysLeft)" ([int]$c.donorsOverall -eq 3 -and [int]$c.donorsYearToDate -eq 2 -and [decimal]$c.retentionOverall -eq 75.0 -and [decimal]$c.retentionYearToDate -eq 66.7 -and [int]$c.eventsYearToDate -eq $(if ($past -gt 0) { 1 } else { 0 }) -and [int]$c.eventsOverall -eq 5 -and [int]$c.licenceDaysLeft -eq $licence -and $licence -eq 7)

    $up = @($a.Data.upcomingEvents)
    Add-Case 'E7-09' 'Admin A next event = Social (Active, start tomorrow: the legacy rule has no fund-raising test, P7-22; Retreat is Planning, the deleted event is left out), goal 0.00; upcoming events = Retreat then Gala (fund-raising, Planning or Active, start after today, by date; not the deleted or non-fund-raising ones)' "$eSocial 0.00; [$e2,$e3]" "$($a.Data.nextEvent.eventId) $(Money $a.Data.nextEvent.targetAmount); [$((Ids $up 'eventId') -join ',')]" ([int]$a.Data.nextEvent.eventId -eq $eSocial -and [decimal]$a.Data.nextEvent.targetAmount -eq 0 -and ((Ids $up 'eventId') -join ',') -eq "$e2,$e3")

    $top = @($a.Data.topDonors)
    $exceeded = @($a.Data.targetExceeded)
    Add-Case 'E7-10' 'Admin A top donors: donor 1 first (funds 100 + 25 + 30 + 5 + 50 + 20 = 230.00, gifts 30.00), then donor 2 (40.00); target exceeded: Drive (raised 30.00 above its goal 10.00) only (Feast 245.00 is under 1,000)' "[$donorId,$donor2Id] 230.00/30.00; [$eX] 30.00" "[$((Ids $top 'donorId') -join ',')] $(Money $top[0].fundsRaised)/$(Money $top[0].estimatedGiftsValue); [$((Ids $exceeded 'eventId') -join ',')] $(if ($exceeded.Count) { Money $exceeded[0].raisedAmount })" (((Ids $top 'donorId') -join ',') -eq "$donorId,$donor2Id" -and [decimal]$top[0].fundsRaised -eq 230 -and [decimal]$top[0].estimatedGiftsValue -eq 30 -and ((Ids $exceeded 'eventId') -join ',') -eq "$eX" -and [decimal]$exceeded[0].raisedAmount -eq 30)

    # The chart: the fund-raising, not-deleted events of A whose dates touch the current month, each with the months 1 to the current month.
    $created = @(@{ id = $e1; s = $todayDate; e = $todayDate.AddDays(5) }, @{ id = $e2; s = $todayDate.AddDays(1); e = $todayDate.AddDays(2) }, @{ id = $e3; s = $todayDate.AddDays(10); e = $todayDate.AddDays(11) }, @{ id = $eX; s = $todayDate; e = $todayDate.AddDays(3) }, @{ id = $e5; s = $todayDate.AddDays(-$past); e = $todayDate.AddDays(-$past + 2) })
    $expectedChart = @($created | Where-Object { $_.s -le $monthEnd -and $_.e -ge $monthStart } | ForEach-Object { $_.id } | Sort-Object)
    $chart = @($a.Data.chart)
    $chartEvents = @($chart | ForEach-Object { [int]$_.eventId } | Sort-Object -Unique)
    $feastNow = @($chart | Where-Object { [int]$_.eventId -eq $e1 -and [int]$_.monthNumber -eq $todayDate.Month })[0]
    $feastRows = @($chart | Where-Object { [int]$_.eventId -eq $e1 }).Count
    Add-Case 'E7-11' "Admin A chart: the events touching this month [$($expectedChart -join ',')], $($todayDate.Month) month rows each; Feast this month = this year's raised 100 + 40 + 50 + 30 + 20 = 240.00 (last year's 5.00 left out, legacy defect)" "[$($expectedChart -join ',')] $($todayDate.Month) rows 240.00" "[$($chartEvents -join ',')] $feastRows rows $(if ($feastNow) { Money $feastNow.amount })" (($chartEvents -join ',') -eq ($expectedChart -join ',') -and $feastRows -eq $todayDate.Month -and [decimal]$feastNow.amount -eq 240)

    $b = Invoke-Api 'GET' 'Dashboard/GetAdminDashboard' $null $adminBToken
    Add-Case 'E7-12' 'Scope: Admin B sees organisation B only (500.00, top donor 3, no event of A)' "200 500.00 [$donor3Id]" "$($b.Status) $(Money $b.Data.funds.overallAmount) [$((Ids $b.Data.topDonors 'donorId') -join ',')]" ($b.Status -eq 200 -and [decimal]$b.Data.funds.overallAmount -eq 500 -and ((Ids $b.Data.topDonors 'donorId') -join ',') -eq "$donor3Id")
    #endregion

    #region Super Admin
    $s = Invoke-Api 'GET' 'Dashboard/GetSuperAdminDashboard' $null $saToken
    $orgCounts = (Get-SqlValue "SELECT CONCAT((SELECT COUNT(*) FROM dbo.Organizations), '/', (SELECT COUNT(*) FROM dbo.Organizations WHERE CreatedDate >= DATEFROMPARTS(YEAR(GETDATE()), 1, 1)))").Split('/')
    Add-Case 'E7-13' 'Super Admin counters: every organisation and those created this year (both test organisations among them)' "200 $($orgCounts[0]) / $($orgCounts[1]) (>= 2)" "$($s.Status) $($s.Data.overallCount) / $($s.Data.yearToDateCount)" ($s.Status -eq 200 -and [int]$s.Data.overallCount -eq [int]$orgCounts[0] -and [int]$s.Data.yearToDateCount -eq [int]$orgCounts[1] -and [int]$s.Data.yearToDateCount -ge 2)
    #endregion

    $afterDashboards = Get-SqlValue $tablesQuery
    Add-Case 'E7-14' 'The dashboards wrote nothing: the checksum of the tables they read is the same after the setup and after every dashboard call' 'unchanged' "$(if ($afterDashboards -eq $afterSetup) { 'unchanged' } else { "changed ($afterSetup -> $afterDashboards)" })" ($afterDashboards -eq $afterSetup)

    #region The links' writes (phases 1 and 2), after the read-only check
    $read = Invoke-Api 'PUT' 'Group/MarkRead' @{ groupId = $friendsA } $donorToken
    $nAfter = Invoke-Api 'GET' 'Dashboard/GetNotifications' $null $donorToken
    Add-Case 'E7-15' 'Opening the invitation on the Groups page marks it read (Group/MarkRead of phase 1): the bell is then empty' '200; 0' "$($read.Status); $($nAfter.Data.totalCount)" ($read.Status -eq 200 -and [int]$nAfter.Data.totalCount -eq 0)

    $del = Invoke-Api 'DELETE' "Commitment/DeleteMine?commitmentId=$pledgeId" $null $donorToken
    $dAfter = Invoke-Api 'GET' 'Dashboard/GetDonorDashboard' $null $donorToken
    Add-Case 'E7-16' 'Delete on the dashboard''s commitments (Commitment/DeleteMine of phase 2): the pledge goes, the count falls to 1 and the money pledge stays' '200 Deleted Successfully.; 1 [2]' "$($del.Status) $($del.Message); $($dAfter.Data.totals.commitmentCount) [$((@($dAfter.Data.recentCommitments) | ForEach-Object { $_.kindId }) -join ',')]" ($del.Status -eq 200 -and $del.Message -eq 'Deleted Successfully.' -and [int]$dAfter.Data.totals.commitmentCount -eq 1 -and ((@($dAfter.Data.recentCommitments) | ForEach-Object { $_.kindId }) -join ',') -eq '2')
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
DELETE FROM Donor.Commitments WHERE EventId IN (SELECT EventId FROM @Events);
DELETE FROM Donor.EventsSharedViaGroup WHERE EventId IN (SELECT EventId FROM @Events);
DELETE gm FROM Donor.DonorGroupMembers AS gm INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId WHERE g.OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM Donor.GroupsDetails WHERE OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM Donor.EventFundRaisingStatus WHERE EventId IN (SELECT EventId FROM @Events);
DELETE FROM Donor.EventImage WHERE EventId IN (SELECT EventId FROM @Events);
DELETE FROM Donor.EventItem WHERE EventId IN (SELECT EventId FROM @Events);
DELETE FROM Donor.Event WHERE EventId IN (SELECT EventId FROM @Events);
DELETE FROM Donor.Ref_DonorDetails WHERE DonorId IN (SELECT UserId FROM @Users) OR OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM dbo.UserDetails WHERE UserId IN (SELECT UserId FROM @Users);
DELETE FROM dbo.Organizations WHERE OrganizationId IN (SELECT OrganizationId FROM @Orgs);
COMMIT TRANSACTION;
SELECT CAST((SELECT COUNT(*) FROM Donor.Donations WHERE DonorId IN (SELECT UserId FROM @Users)) + (SELECT COUNT(*) FROM Donor.GroupsDetails WHERE GroupName LIKE 'E2E % $tag') + (SELECT COUNT(*) FROM Donor.Event WHERE EventName LIKE N'E2E % $tag') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE '$tag.%$domain') + (SELECT COUNT(*) FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org % $tag') AS varchar(12));
"@
    $left = Get-SqlValue $cleanup
    $legacyAfter = Get-SqlValue $tablesQuery
    Add-Case 'E7-99' 'Cleanup: the test organisations, accounts, events, groups, shares, pledges and donations are removed; the legacy rows of every table the dashboards read are unchanged' '0 rows left; legacy unchanged' "$left rows left; legacy $(if ($legacyAfter -eq $legacyChecksum) { 'unchanged' } else { "changed ($legacyChecksum -> $legacyAfter)" })" ($left -eq '0' -and $legacyAfter -eq $legacyChecksum)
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
