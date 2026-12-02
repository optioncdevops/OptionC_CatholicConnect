# End-to-end checks of the Payment Settings tab of Edit Organization (OrganizationPaymentController of the ParishAcutis API, owner decision 2026-12-01: the MattMoney
# payment settings of the Donor and Event organisations moved from Donor's Admin Payment Settings page to the Acutis portal). The API reads and writes
# dbo.usp_OrganizationPayment_Manage of optionccom_ed (script Optionccom_ed/071) through ConnectionStrings:EdConnString and checks a new Organization Key with MattMoney.
# Case list: .claude/phases/ParishAcutis/phase-11-organizations/TEST.md (section "Payment Settings").
#
# Needs, besides what e2e-phase11.ps1 needs ($env:SQLCMDSERVER, $env:SQLCMDDBNAME = optionccom_parish, $env:SQLCMDUSER, $env:SQLCMDPASSWORD; the API built first, or
# $env:E2E_API_DLL):
#   * the MattMoney PaymentGateway reachable at the API's MattMoney:BaseUrl (Development: user-secrets of the ParishAcutis API, the local gateway on :5037), and the
#     API's MattMoney:OrgKeyEncryptionKey (user-secrets) - the script passes neither: the API reads its own settings.
#   * $env:E2E_MM_ORGKEY: an Organization Key the MattMoney gateway accepts (for example the dev test organisation 10283's key from dbo.Organization_BASE of optioncmm).
#     It is sent to the API only and never printed.
#   * $env:E2E_MM_PASSPHRASE: the same OrgKeyEncryptionKey, only to prove in SQL that the stored key decrypts to the key sent (never printed).
# The script creates temporary fictional Acutis accounts (as e2e-phase11.ps1) and ONE fictional organisation (e-mail e2e11pay-org-...@e2e.catholicconnect.local) through
# the API; its payment row, its dbo.MattMoneyDetails row, its Admin account and the organisation are removed in the finally block. Existing rows are only read.
# The script text is plain ASCII on purpose (Windows PowerShell 5.1 reads a file without a byte order mark as ANSI).
# Result: one line per case (PASS / FAIL) and a count; the exit code is the number of failures.

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$port = 5092
$base = "http://localhost:$port/api/v1"
$edDb = if ($env:E2E_ED_DBNAME) { $env:E2E_ED_DBNAME } else { 'optionccom_ed' }
$results = New-Object System.Collections.Generic.List[object]
$http = New-Object System.Net.Http.HttpClient
$http.Timeout = [TimeSpan]::FromSeconds(90)
if (-not $env:E2E_MM_ORGKEY -or -not $env:E2E_MM_PASSPHRASE) { throw 'Set $env:E2E_MM_ORGKEY and $env:E2E_MM_PASSPHRASE first (see the header).' }

function Call([string]$Method, [string]$Path, $Body = $null, [string]$Token = $null) {
    $req = New-Object System.Net.Http.HttpRequestMessage((New-Object System.Net.Http.HttpMethod($Method)), "$base/$Path")
    if ($Token) { $req.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $Token) }
    if ($null -ne $Body) { $req.Content = New-Object System.Net.Http.StringContent(($Body | ConvertTo-Json -Compress -Depth 8), [Text.Encoding]::UTF8, 'application/json') }
    $resp = $http.SendAsync($req).GetAwaiter().GetResult()
    $raw = $resp.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $parsed = $null
    try { $parsed = $raw | ConvertFrom-Json } catch { }
    return @{ Status = [int]$resp.StatusCode; Raw = $raw; Json = $parsed }
}

function Check([string]$Id, [string]$Case, [bool]$Ok, [string]$Detail = '') {
    $results.Add([pscustomobject]@{ Id = $Id; Case = $Case; Ok = $Ok; Detail = $Detail })
    $mark = if ($Ok) { 'PASS' } else { 'FAIL' }
    Write-Output ('{0}  {1}  {2}  {3}' -f $mark, $Id, $Case, $Detail)
}

function Sql([string]$Query) { & sqlcmd -C -I -b -h -1 -W -Q "SET NOCOUNT ON; $Query" }
function SqlValue([string]$Query) { return ((Sql $Query) | Select-Object -First 1) }
function EdValue([string]$Query) { return ((& sqlcmd -C -I -b -h -1 -W -d $edDb -Q "SET NOCOUNT ON; $Query") | Select-Object -First 1) }

$suffix = '@e2e.catholicconnect.local'
$tempPassword = 'E2e#Temp' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'a1'
$api = $null

function Cleanup() {
    & sqlcmd -C -I -b -h -1 -W -d $edDb -Q "SET NOCOUNT ON; SET XACT_ABORT ON; BEGIN TRAN;
         DECLARE @Org TABLE (Id int PRIMARY KEY); INSERT INTO @Org SELECT OrganizationId FROM dbo.Organizations WHERE SchoolEMail LIKE 'e2e11pay-org-%@e2e.catholicconnect.local';
         DELETE FROM dbo.OrganizationPayment WHERE OrganizationId IN (SELECT Id FROM @Org);
         DELETE FROM dbo.MattMoneyDetails WHERE OrganizationId IN (SELECT Id FROM @Org);
         DELETE FROM Donor.Ref_DonorDetails WHERE OrgId IN (SELECT Id FROM @Org) OR DonorId IN (SELECT UserId FROM dbo.UserDetails WHERE Email LIKE 'e2e11pay-org-%@e2e.catholicconnect.local');
         DELETE FROM dbo.Ref_EventManagerDetails WHERE OrgId IN (SELECT Id FROM @Org);
         DELETE FROM dbo.UserDetails WHERE Email LIKE 'e2e11pay-org-%@e2e.catholicconnect.local';
         DELETE FROM dbo.Organizations WHERE OrganizationId IN (SELECT Id FROM @Org); COMMIT;" | Out-Null
    Sql "DELETE FROM ParishAcutis.ModuleRight WHERE CreatedBy = -99998;
         DELETE FROM ParishAcutis.PasswordReset WHERE UserId IN (SELECT Id FROM ParishAcutis.UserDetails WHERE Email LIKE N'e2e11pay-%$suffix');
         DELETE FROM ParishAcutis.UserDetails WHERE Email LIKE N'e2e11pay-%$suffix';" | Out-Null
}

try {
    Cleanup
    Sql "DECLARE @pw varbinary(512); EXEC dbo.usp_Password_Encrypt @Password = N'$tempPassword', @PasswordEncrypted = @pw OUTPUT;
         INSERT INTO ParishAcutis.UserDetails (Email, PasswordEncrypted, FirstName, LastName, RoleId, IsActive, IsLocked) VALUES
         (N'e2e11pay-admin$suffix', @pw, N'Admin', N'A', 1, 1, 0), (N'e2e11pay-readonly$suffix', @pw, N'Read', N'Only', 4, 1, 0), (N'e2e11pay-noright$suffix', @pw, N'No', N'Right', 5, 1, 0);
         INSERT INTO ParishAcutis.ModuleRight (RoleId, FeatureId, AccessRight, CreatedBy)
         SELECT v.RoleId, v.FeatureId, 2, -99998 FROM (VALUES (4, 14)) AS v (RoleId, FeatureId)
         WHERE NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight AS m WHERE m.RoleId = v.RoleId AND m.FeatureId = v.FeatureId);" | Out-Null

    # The API, with both connection strings in the environment of the child process only (its MattMoney settings come from its own user-secrets).
    $login = "Server=$($env:SQLCMDSERVER);User Id=$($env:SQLCMDUSER);Password=$($env:SQLCMDPASSWORD);MultipleActiveResultSets=True;Encrypt=True;TrustServerCertificate=true;"
    $env:ConnectionStrings__ConnString = "$login;Database=$($env:SQLCMDDBNAME)"
    $env:ConnectionStrings__EdConnString = "$login;Database=$edDb"
    $env:ASPNETCORE_URLS = "http://localhost:$port"
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $root = Split-Path -Parent (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))))
    $csproj = Join-Path $root 'Source\Backend\src\Services\ParishAcutis\CatholicConnect.ParishAcutis.API\CatholicConnect.ParishAcutis.API.csproj'
    if ($env:E2E_API_DLL) {
        $api = Start-Process -FilePath 'dotnet' -ArgumentList @("`"$($env:E2E_API_DLL)`"") -WorkingDirectory (Split-Path -Parent $env:E2E_API_DLL) -PassThru -WindowStyle Hidden
    } else {
        $api = Start-Process -FilePath 'dotnet' -ArgumentList @('run', '--project', "`"$csproj`"", '--no-launch-profile', '--no-build') -PassThru -WindowStyle Hidden
    }
    foreach ($name in 'ConnectionStrings__ConnString', 'ConnectionStrings__EdConnString', 'ASPNETCORE_URLS', 'ASPNETCORE_ENVIRONMENT') { Remove-Item "Env:\$name" -ErrorAction SilentlyContinue }
    $up = $false
    for ($i = 0; $i -lt 90 -and -not $up; $i++) { Start-Sleep -Seconds 1; try { $up = (Test-NetConnection -ComputerName localhost -Port $port -WarningAction SilentlyContinue).TcpTestSucceeded } catch { } }
    if (-not $up) { throw "The ParishAcutis API did not start on port $port." }

    function SignIn([string]$Email) { return (Call 'POST' 'Authentication/SignIn' @{ email = $Email; password = $tempPassword }).Json.resultData.token }
    $tokAdmin = SignIn "e2e11pay-admin$suffix"
    $tokRO = SignIn "e2e11pay-readonly$suffix"
    $tokNo = SignIn "e2e11pay-noright$suffix"
    Check 'SETUP' 'The three temporary accounts sign in' ([bool]$tokAdmin -and [bool]$tokRO -and [bool]$tokNo)

    # One fictional organisation, added through the API.
    $today = (Get-Date).ToString('yyyy-MM-dd'); $nextYear = (Get-Date).AddYears(1).ToString('yyyy-MM-dd')
    $orgEmail = 'e2e11pay-org-' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + $suffix
    $form = @{ organizationName = 'E2E11 Payment Organization'; address = '1 Test Street'; city = 'Testville'; state = 'AL'; zipCode = '12345'; country = 'United States'; phoneNumber = '5550000000'; fax = '5550000001'; isDmsAccess = $true; isEventAccess = $false; dmsStartDate = $today; dmsEndDate = $nextYear; email = $orgEmail; adminPassword = ('E2e#Org' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'a1') }
    $created = Call 'POST' 'Organization/SaveOrganization' $form $tokAdmin
    $orgId = [int]$created.Json.resultData.organizationId
    if ($created.Status -ne 201 -or $orgId -le 0) { throw "The fictional organisation was not added (status $($created.Status))." }
    $providerId = 900000000 + (Get-Random -Maximum 99999999)
    $takenProviderId = EdValue 'SELECT TOP (1) ProviderOrganizationId FROM dbo.OrganizationPayment WHERE ProviderOrganizationId IS NOT NULL ORDER BY OrganizationId'
    $maxOrgId = [int](EdValue 'SELECT MAX(OrganizationId) FROM dbo.Organizations')

    $p1 = Call 'GET' "OrganizationPayment/GetOrganizationPayment?organizationId=$orgId"
    $p1b = Call 'POST' 'OrganizationPayment/SaveOrganizationPayment' @{ organizationId = $orgId; providerOrganizationId = $providerId }
    Check 'PAY-1' 'Without a token the read and the save answer 401' ($p1.Status -eq 401 -and $p1b.Status -eq 401) "get=$($p1.Status) save=$($p1b.Status)"

    $p2 = Call 'GET' "OrganizationPayment/GetOrganizationPayment?organizationId=$orgId" $null $tokAdmin
    $d = $p2.Json.resultData
    Check 'PAY-2' 'A new organisation: 200 "Data Retrieved Successfully." with no MattMoney id, no keys and both methods off' ($p2.Status -eq 200 -and $p2.Json.statusMessage -eq 'Data Retrieved Successfully.' -and $null -eq $d.providerOrganizationId -and -not $d.hasOrgKey -and -not $d.hasAppKey -and -not $d.isCardEnabled -and -not $d.isAchEnabled) "status=$($p2.Status)"

    $p3 = Call 'POST' 'OrganizationPayment/SaveOrganizationPayment' @{ organizationId = $orgId; providerOrganizationId = $providerId; isCardEnabled = $true } $tokAdmin
    $row3 = EdValue "SELECT CONCAT(p.ProviderOrganizationId, '|', CAST(p.IsActive AS int), '|', CAST(p.IsCardEnabled AS int), '|', IIF(p.OrgKeyEncrypted IS NULL, 0, 1), '|', ISNULL(p.SettingsUpdatedBy, 0), '|', (SELECT COUNT(*) FROM dbo.MattMoneyDetails AS mm WHERE mm.OrganizationId = p.OrganizationId AND mm.MMOrganizationId > 0)) FROM dbo.OrganizationPayment AS p WHERE p.OrganizationId = $orgId"
    $adminId = SqlValue "SELECT Id FROM ParishAcutis.UserDetails WHERE Email = N'e2e11pay-admin$suffix'"
    Check 'PAY-3' 'Save without keys: 201 "Saved Successfully.", CanPay false; the row holds the id, no key, not active, saved by the Acutis user; not payable in dbo.MattMoneyDetails' ($p3.Status -eq 201 -and $p3.Json.statusMessage -eq 'Saved Successfully.' -and $p3.Json.resultData.canPay -eq $false -and $row3 -eq "$providerId|0|1|0|$adminId|0") "status=$($p3.Status) row=$row3"

    $p4 = Call 'POST' 'OrganizationPayment/SaveOrganizationPayment' @{ organizationId = $orgId; providerOrganizationId = $providerId; orgKey = 'NOT-A-REAL-KEY-' + [Guid]::NewGuid().ToString('N'); isCardEnabled = $true } $tokAdmin
    $key4 = EdValue "SELECT IIF(OrgKeyEncrypted IS NULL, 0, 1) FROM dbo.OrganizationPayment WHERE OrganizationId = $orgId"
    Check 'PAY-4' 'A key MattMoney does not accept: 422 "The Organization Key Was Not Accepted By MattMoney.", nothing stored' ($p4.Status -eq 422 -and $p4.Json.statusMessage -eq 'The Organization Key Was Not Accepted By MattMoney.' -and $key4 -eq '0') "status=$($p4.Status) stored=$key4"

    $p5 = Call 'POST' 'OrganizationPayment/SaveOrganizationPayment' @{ organizationId = $orgId; providerOrganizationId = $providerId; orgKey = $env:E2E_MM_ORGKEY; appKey = 'E2E-APP-KEY'; isCardEnabled = $true; isAchEnabled = $true } $tokAdmin
    # sqlcmd fills these scripting variables from the environment, so the passphrase and the key never appear on the sqlcmd command line (MattMoney keys hold no quote).
    $phrase = '$(E2E_MM_PASSPHRASE)'
    $key = '$(E2E_MM_ORGKEY)'
    $row5 = EdValue "SELECT CONCAT(CAST(p.IsActive AS int), '|', IIF(CONVERT(nvarchar(200), DECRYPTBYPASSPHRASE(N'$phrase', p.OrgKeyEncrypted)) = N'$key', 1, 0), '|', IIF(CONVERT(nvarchar(200), DECRYPTBYPASSPHRASE(N'$phrase', p.AppKeyEncrypted)) = N'E2E-APP-KEY', 1, 0), '|', (SELECT CONCAT(mm.MMOrganizationId, '|', CAST(mm.IsAchEnable AS int)) FROM dbo.MattMoneyDetails AS mm WHERE mm.OrganizationId = p.OrganizationId)) FROM dbo.OrganizationPayment AS p WHERE p.OrganizationId = $orgId"
    Check 'PAY-5' 'A key MattMoney accepts: 201, CanPay true; both keys decrypt with the shared passphrase to what was sent; dbo.MattMoneyDetails has the MattMoney id and eCheck' ($p5.Status -eq 201 -and $p5.Json.resultData.canPay -eq $true -and $row5 -eq "1|1|1|$providerId|1") "status=$($p5.Status) row=$row5"

    $p6 = Call 'GET' "OrganizationPayment/GetOrganizationPayment?organizationId=$orgId" $null $tokAdmin
    Check 'PAY-6' 'The read says both keys are stored and never sends a key' ($p6.Status -eq 200 -and $p6.Json.resultData.hasOrgKey -and $p6.Json.resultData.hasAppKey -and $p6.Raw -notmatch [regex]::Escape($env:E2E_MM_ORGKEY) -and $p6.Raw -notmatch 'E2E-APP-KEY' -and $p6.Raw -notmatch '"orgKey"') "status=$($p6.Status)"

    $p7 = Call 'POST' 'OrganizationPayment/SaveOrganizationPayment' @{ organizationId = $orgId; providerOrganizationId = $providerId; isCardEnabled = $false; isAchEnabled = $true } $tokAdmin
    $row7 = EdValue "SELECT CONCAT(IIF(CONVERT(nvarchar(200), DECRYPTBYPASSPHRASE(N'$phrase', OrgKeyEncrypted)) = N'$key', 1, 0), '|', CAST(IsCardEnabled AS int)) FROM dbo.OrganizationPayment WHERE OrganizationId = $orgId"
    Check 'PAY-7' 'A save with empty keys keeps the stored keys and changes the methods' ($p7.Status -eq 201 -and $row7 -eq '1|0') "status=$($p7.Status) row=$row7"

    if ($takenProviderId) {
        $p8 = Call 'POST' 'OrganizationPayment/SaveOrganizationPayment' @{ organizationId = $orgId; providerOrganizationId = [int]$takenProviderId } $tokAdmin
        Check 'PAY-8' 'A MattMoney id of another organisation: 409 "The Payment Provider Id Belongs To Another Organization."' ($p8.Status -eq 409 -and $p8.Json.statusMessage -eq 'The Payment Provider Id Belongs To Another Organization.') "status=$($p8.Status)"
    } else {
        Check 'PAY-8' 'A MattMoney id of another organisation (no other organisation has one: not run)' $true 'N/A'
    }

    $p9a = Call 'POST' 'OrganizationPayment/SaveOrganizationPayment' @{ organizationId = $orgId; providerOrganizationId = 0 } $tokAdmin
    $p9b = Call 'POST' 'OrganizationPayment/SaveOrganizationPayment' @{ organizationId = $orgId; providerOrganizationId = $providerId; orgKey = ('k' * 201) } $tokAdmin
    $p9c = Call 'POST' 'OrganizationPayment/SaveOrganizationPayment' @{ organizationId = 0; providerOrganizationId = $providerId } $tokAdmin
    Check 'PAY-9' 'Validation answers 400 with the field text: id 0, a key of 201 characters, no organisation' ($p9a.Status -eq 400 -and $p9a.Raw -match 'MattMoney Organization Id Is Required.' -and $p9b.Status -eq 400 -and $p9b.Raw -match 'Organization Key Must Be At Most 200 Characters.' -and $p9c.Status -eq 400 -and $p9c.Raw -match 'Organization Is Required.') "id=$($p9a.Status) key=$($p9b.Status) org=$($p9c.Status)"

    $unknownId = $maxOrgId + 1000
    $p10a = Call 'GET' "OrganizationPayment/GetOrganizationPayment?organizationId=$unknownId" $null $tokAdmin
    $p10b = Call 'POST' 'OrganizationPayment/SaveOrganizationPayment' @{ organizationId = $unknownId; providerOrganizationId = $providerId + 1 } $tokAdmin
    $p10c = Call 'GET' 'OrganizationPayment/GetOrganizationPayment?organizationId=0' $null $tokAdmin
    Check 'PAY-10' 'Unknown organisation: 404 "No Record Found." on read and save; id 0 on read: 400' ($p10a.Status -eq 404 -and $p10a.Json.statusMessage -eq 'No Record Found.' -and $p10b.Status -eq 404 -and $p10c.Status -eq 400) "get=$($p10a.Status) save=$($p10b.Status) zero=$($p10c.Status)"

    $r1 = Call 'GET' "OrganizationPayment/GetOrganizationPayment?organizationId=$orgId" $null $tokRO
    $r2 = Call 'POST' 'OrganizationPayment/SaveOrganizationPayment' @{ organizationId = $orgId; providerOrganizationId = $providerId } $tokRO
    Check 'PAY-11' 'Read Only on feature 14 reads (200) but cannot save (403)' ($r1.Status -eq 200 -and $r2.Status -eq 403) "get=$($r1.Status) save=$($r2.Status)"

    $n1 = Call 'GET' "OrganizationPayment/GetOrganizationPayment?organizationId=$orgId" $null $tokNo
    $n2 = Call 'POST' 'OrganizationPayment/SaveOrganizationPayment' @{ organizationId = $orgId; providerOrganizationId = $providerId } $tokNo
    Check 'PAY-12' 'A role without the right gets 403 on both' ($n1.Status -eq 403 -and $n2.Status -eq 403) "get=$($n1.Status) save=$($n2.Status)"
}
finally {
    if ($api) { try { Stop-Process -Id $api.Id -Force -ErrorAction SilentlyContinue } catch { } }
    Cleanup
    $left = EdValue "SELECT COUNT(*) FROM dbo.Organizations WHERE SchoolEMail LIKE 'e2e11pay-org-%@e2e.catholicconnect.local'"
    Write-Output "Cleanup: fictional organisations left = $left"
}

$failed = @($results | Where-Object { -not $_.Ok }).Count
Write-Output ("{0} passed, {1} failed" -f ($results.Count - $failed), $failed)
exit $failed
