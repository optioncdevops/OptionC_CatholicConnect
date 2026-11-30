# End-to-end checks of Donor phase 8 (close-out security): the Donor API accepts only its own tokens (audience `CatholicConnect.Donor`), so a
# token another Catholic Connect service could sign (the shared issuer and audience) is refused, whatever user id it names.
# Usage (the API must be running in Development; direct: http://localhost:5086, through the gateway: http://localhost:5080/donor):
#   powershell -File e2e-phase8.ps1 [-BaseUrl http://localhost:5197] [-LimitedBaseUrl http://localhost:5198]
# -LimitedBaseUrl is a second instance started with RateLimit__CredentialPermitLimit=3 (the anonymous credential calls are rate limited, phase 8
# security review): S8-04 then checks that the fourth sign-in within the minute answers 429; without it S8-04 is reported Not Run.
# The connection string is read from the user-secrets of the Donor API project; the development signing keys of the Donor and Parish APIs are the
# committed Development defaults (CLAUDE.md) and are read from their appsettings.Development.json into memory only. Nothing secret is printed or
# written. The script creates a fictional organisation, a Donor account and a SuperAdmin account (e-mails ending @e2e.catholicconnect.local,
# random passwords) and removes them in the finally block; the legacy rows of the tables it touches are compared before and after.
param([string]$BaseUrl = 'http://localhost:5086', [string]$LimitedBaseUrl = '')

$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$project = Join-Path $repo 'Source\Backend\src\Services\Donor\CatholicConnect.Donor.API'
$parishSettings = Join-Path $repo 'Source\Backend\src\Services\Parish\CatholicConnect.Parish.API\appsettings.Development.json'
$donorSettings = Join-Path $project 'appsettings.Development.json'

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

function Invoke-Api([string]$method, [string]$path, $body, [string]$token, [string]$base = $BaseUrl)
{
    $request = New-Object System.Net.Http.HttpRequestMessage((New-Object System.Net.Http.HttpMethod($method)), "$base/api/v1/$path")
    if ($token) { $request.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
    if ($null -ne $body) { $request.Content = New-Object System.Net.Http.StringContent(($body | ConvertTo-Json -Compress -Depth 6), [System.Text.Encoding]::UTF8, 'application/json') }
    $response = $http.SendAsync($request).GetAwaiter().GetResult()
    $raw = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $parsed = $null
    if ($raw) { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = [int]$response.StatusCode; Data = $(if ($parsed) { $parsed.resultData } else { $null }) }
}

function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}

function ConvertTo-Base64Url([byte[]]$bytes) { return [Convert]::ToBase64String($bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_') }

# Signs a token the way a Catholic Connect service does (HS256, the given key, issuer and audience) with the Donor session claims.
function New-ForeignToken([string]$settingsFile, [string]$audience, [int]$userId, [int]$roleId, [int]$orgId)
{
    $jwt = (Get-Content $settingsFile -Raw | ConvertFrom-Json).JWTSetting
    $now = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
    $header = ConvertTo-Base64Url ([System.Text.Encoding]::UTF8.GetBytes('{"alg":"HS256","typ":"JWT"}'))
    $claims = [ordered]@{ UserId = "$userId"; UserName = 'e2e'; Email = 'e2e'; RoleId = "$roleId"; OrganizationId = "$orgId"; iss = $jwt.Issuer; aud = $audience; nbf = $now; iat = $now; exp = $now + 600 }
    $payload = ConvertTo-Base64Url ([System.Text.Encoding]::UTF8.GetBytes(($claims | ConvertTo-Json -Compress)))
    $hmac = New-Object System.Security.Cryptography.HMACSHA256 (, [System.Text.Encoding]::ASCII.GetBytes($jwt.SecurityKey))
    $signature = ConvertTo-Base64Url ($hmac.ComputeHash([System.Text.Encoding]::ASCII.GetBytes("$header.$payload")))
    $hmac.Dispose(); $jwt = $null
    return "$header.$payload.$signature"
}

function Get-Audience([string]$token)
{
    $payload = $token.Split('.')[1].Replace('-', '+').Replace('_', '/')
    $payload += '=' * ((4 - $payload.Length % 4) % 4)
    return ([System.Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($payload)) | ConvertFrom-Json).aud
}
#endregion

$tag = "e2e$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$pass = @{ donor = New-Password; sa = New-Password }
$mail = @{ donor = "$tag.donor$domain"; sa = "$tag.sa$domain" }
$tablesQuery = "SELECT CONCAT((SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(UserId, OrgId, Email, DMSRoleId, IsDMSAccess, IsDeleted))) FROM dbo.UserDetails), '|', (SELECT CONCAT(COUNT(*), ':', CHECKSUM_AGG(CHECKSUM(OrganizationId, OrganizationName, IsDMSAccess, DMSEndDate))) FROM dbo.Organizations))"
$legacyChecksum = Get-SqlValue $tablesQuery

try
{
    #region Setup
    $setup = @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @Today date = CAST(GETDATE() AS date);
INSERT INTO dbo.Organizations (OrganizationName, IsDMSAccess, DMSStartDate, DMSEndDate, CreatedDate, SchoolEMail, OrgState, OrgCountry) VALUES ('E2E Org A $tag', 1, DATEADD(DAY, -1, @Today), DATEADD(YEAR, 1, @Today), @Today, NULL, 'NY', 'United States');
DECLARE @A int = (SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName = 'E2E Org A $tag');
DECLARE @p1 varbinary(512), @p2 varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.donor)', @PasswordEncrypted = @p1 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.sa)', @PasswordEncrypted = @p2 OUTPUT;
INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, CreatedDate, CreatedBy, DMSRoleId, IsDMSAccess, IsDeleted, IsLastInsertedRow, JoinedDate, PhoneNumber, Gender) VALUES
 (@A, 0, 'E2E', 'Donor', '$($mail.donor)', @p1, GETDATE(), 0, 3, 1, 0, 0, GETDATE(), '5550000004', 2),
 (@A, 0, 'E2E', 'Super', '$($mail.sa)',    @p2, GETDATE(), 0, 1, 1, 0, 0, GETDATE(), '5550000001', 1);
COMMIT TRANSACTION;
SELECT CONCAT(@A, '|', (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.donor)'), '|', (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.sa)'));
"@
    $ids = (Get-SqlValue $setup).Split('|')
    $orgA = [int]$ids[0]; $donorId = [int]$ids[1]; $saId = [int]$ids[2]
    $signIn = Invoke-Api 'POST' 'Authentication/SignIn' @{ email = $mail.donor; password = $pass.donor } ''
    $donorToken = $signIn.Data.token
    Add-Case 'S8-00' 'Setup: a fictional organisation, a Donor and a SuperAdmin; the Donor signs in' '200 token' "$($signIn.Status) token $([bool]$donorToken)" ($signIn.Status -eq 200 -and [bool]$donorToken)
    #endregion

    #region The Donor token
    $own = Invoke-Api 'GET' 'Authentication/GetSession' $null $donorToken
    $aud = Get-Audience $donorToken
    Add-Case 'S8-01' 'A token the Donor API signed carries the Donor audience and opens the session' '200; aud CatholicConnect.Donor' "$($own.Status); aud $aud" ($own.Status -eq 200 -and $aud -eq 'CatholicConnect.Donor')
    #endregion

    #region Tokens another service could sign
    $parishDonor = New-ForeignToken $parishSettings 'CatholicConnect.Clients' $donorId 3 $orgA
    $parishSuper = New-ForeignToken $parishSettings 'CatholicConnect.Clients' $saId 1 0
    $checks = @(
        @{ name = 'GetSession'; method = 'GET'; path = 'Authentication/GetSession'; body = $null; token = $parishDonor },
        @{ name = 'SwitchRole'; method = 'POST'; path = 'Authentication/SwitchRole'; body = @{ roleId = 3 }; token = $parishDonor },
        @{ name = 'Donor dashboard'; method = 'GET'; path = 'Dashboard/GetDonorDashboard'; body = $null; token = $parishDonor },
        @{ name = 'SwitchRole to SuperAdmin'; method = 'POST'; path = 'Authentication/SwitchRole'; body = @{ roleId = 1 }; token = $parishSuper },
        @{ name = 'Admin dashboard'; method = 'GET'; path = 'Dashboard/GetAdminDashboard'; body = $null; token = $parishSuper }
    )
    $answers = @($checks | ForEach-Object { "$($_.name) $((Invoke-Api $_.method $_.path $_.body $_.token).Status)" })
    $notRefused = @($answers | Where-Object { $_ -notmatch ' 401$' })
    Add-Case 'S8-02' 'Tokens signed with the Parish API''s key, the shared issuer and the shared audience, naming the Donor and the SuperAdmin of this organisation, are refused: GetSession, SwitchRole (Donor, SuperAdmin), the Donor and Admin dashboards (the Super Admin dashboard was removed by script 070)' '401 everywhere' ($answers -join '; ') ($notRefused.Count -eq 0)

    $donorKeyShared = New-ForeignToken $donorSettings 'CatholicConnect.Clients' $donorId 3 $orgA
    $sharedAud = Invoke-Api 'GET' 'Authentication/GetSession' $null $donorKeyShared
    $donorKeyDonorAud = New-ForeignToken $donorSettings 'CatholicConnect.Donor' $donorId 3 $orgA
    $rightAud = Invoke-Api 'GET' 'Authentication/GetSession' $null $donorKeyDonorAud
    Add-Case 'S8-03' 'The audience alone decides: the Donor key with the shared audience is refused; the Donor key with the Donor audience is accepted (the control case)' '401; 200' "$($sharedAud.Status); $($rightAud.Status)" ($sharedAud.Status -eq 401 -and $rightAud.Status -eq 200)
    $parishDonor = $null; $parishSuper = $null; $donorKeyShared = $null; $donorKeyDonorAud = $null
    #endregion

    #region Rate limit of the anonymous credential calls
    if ($LimitedBaseUrl)
    {
        $statuses = @(1..4 | ForEach-Object { (Invoke-Api 'POST' 'Authentication/SignIn' @{ email = "$tag.nobody$domain"; password = 'Wrong!Password1' } '' $LimitedBaseUrl).Status })
        $limited = Invoke-Api 'POST' 'Registration/CheckEmail' @{ email = "$tag.nobody$domain" } '' $LimitedBaseUrl
        Add-Case 'S8-04' 'Rate limit (instance with 3 credential calls per minute): three wrong sign-ins are answered, the fourth and a following e-mail check (same policy) answer 429' '401/401/401/429; 429' "$($statuses -join '/'); $($limited.Status)" ($statuses[3] -eq 429 -and @($statuses[0..2] | Where-Object { $_ -eq 429 }).Count -eq 0 -and $limited.Status -eq 429)
    }
    else
    {
        $results.Add([pscustomobject]@{ Id = 'S8-04'; Case = 'Rate limit of the anonymous credential calls'; Expected = 'needs -LimitedBaseUrl'; Actual = 'not run'; Status = 'Not Run' })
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
INSERT INTO @Orgs SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName = 'E2E Org A $tag';
DELETE FROM Donor.Ref_DonorDetails WHERE OrgId IN (SELECT OrganizationId FROM @Orgs) OR DonorId IN (SELECT UserId FROM dbo.UserDetails WHERE Email LIKE '$tag.%$domain');
DELETE FROM dbo.UserDetails WHERE Email LIKE '$tag.%$domain';
DELETE FROM dbo.Organizations WHERE OrganizationId IN (SELECT OrganizationId FROM @Orgs);
COMMIT TRANSACTION;
SELECT CAST((SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE '$tag.%$domain') + (SELECT COUNT(*) FROM dbo.Organizations WHERE OrganizationName = 'E2E Org A $tag') AS varchar(12));
"@
    $left = Get-SqlValue $cleanup
    $legacyAfter = Get-SqlValue $tablesQuery
    Add-Case 'S8-99' 'Cleanup: the test organisation and accounts are removed; the legacy rows of the tables touched are unchanged' '0 rows left; legacy unchanged' "$left rows left; legacy $(if ($legacyAfter -eq $legacyChecksum) { 'unchanged' } else { 'changed' })" ($left -eq '0' -and $legacyAfter -eq $legacyChecksum)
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
