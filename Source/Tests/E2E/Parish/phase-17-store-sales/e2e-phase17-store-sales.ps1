# End-to-end checks of the physical sales of the Virtual Store of the Parish portal (Parish phase 17, scripts 580 to 582: features 120 Store Sales, 121 Store Returns And Refunds and 122 Store
# Financial Reports, the sales settings on 118): the menu and the rights by role, the sales settings and their validation, the New Sale with its exact figures (tax, a percent and an amount
# discount, the staff limit, cash with change, card, check, other, mixed payments), every refusal with its exact message, the Sale movements of the stock ledger, the receipt numbers, the
# repeated submission key, the receipt, the sales history with its filters, search, sort, paging and cards, the returns and refunds (partial, full, the rounding remainder of the last unit,
# restock or damaged, the sale status, the return period, more than returnable, who may approve), the sales reports (daily, item-wise, payment summary) checked against the sales that were
# made, the exports, the immutability of sales, returns and payments, the concurrency of two sales on the last units, the isolation between two parishes and the Title Case of every message,
# against a running Parish API and the development database.
# THE STORE IS ONLINE-ONLY: members pay by card online, nothing is paid at hand-over. The counter sale (New Sale, methods Cash, Card, Check, Other) stays a valid office function, but every return\n# (refund) must be a refund by Card (method 2; Cash, Check and Other are refused with 400). The returns of this script therefore all use method 2; the refusal of methods 1, 3 and 4 is case P17-29.\n# Usage (nothing has to be running; the script builds the Parish API into a temporary folder, starts it on a free port and stops it again; it never touches a running API):
#   powershell -File e2e-phase17-store-sales.ps1 [-ApiOutput <folder of a built Parish API>] [-Port 0]
# The database connection is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString) or, when there are none, from the environment variable
# ConnectionStrings__ConnString (the same name the API reads); nothing secret is printed or written. The script creates a fictional diocese (Hawaii time zone) with two parishes, a role
# of parish one without a right on the store, an administrator, a pastor, a staff user, a member, an associate pastor and a user without a right of parish one and an administrator of
# parish two, one family with one member in each parish (e-mails ending @e2e.catholicconnect.local, one random password generated here), and removes everything it created in the finally
# block, the sales, returns and ledger rows included (the clean-up session sets SESSION_CONTEXT 'StoreLedgerPurge', the one way these immutable rows can be deleted). No existing row is
# changed. The default rights of scripts 578 and 580 apply (Admin, Pastor and Staff Read/Write on 120; Admin and Pastor on 121 and 122; Admin on 118).
param([string]$ApiOutput = '', [int]$Port = 0)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$project = Join-Path $repo 'Source\Backend\src\Services\Parish\CatholicConnect.Parish.API'
#region Database access
$connection = $env:ConnectionStrings__ConnString
if (-not $connection)
{
    $line = (dotnet user-secrets list --project $project) | Where-Object { $_ -like 'ConnectionStrings:ConnString*' } | Select-Object -First 1
    if ($line) { $connection = $line.Substring($line.IndexOf('=') + 1).Trim() }
}
if (-not $connection) { throw 'The connection string is neither in the user-secrets of the Parish API project nor in ConnectionStrings__ConnString.' }
$parts = @{}
foreach ($pair in $connection.Split(';')) { if ($pair -match '^\s*([^=]+)=(.*)$') { $parts[$Matches[1].Trim().ToLower()] = $Matches[2].Trim() } }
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
$messages = New-Object System.Collections.Generic.List[string]
function Add-Case([string]$id, [string]$case, [string]$expected, [string]$actual, [bool]$pass)
{
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Expected = $expected; Actual = $actual; Status = $(if ($pass) { 'Pass' } else { 'Fail' }) })
}

function ConvertTo-Answer([int]$status, [string]$raw, [string]$method)
{
    $parsed = $null
    if ($raw) { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    $answer = [pscustomobject]@{ Status = $status; Raw = $raw; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }) }
    if ($parsed -and $method -ne 'GET')
    {
        if ($parsed.statusMessage) { $messages.Add([string]$parsed.statusMessage) }
        foreach ($e in @($parsed.errors)) { if ($e -and $e.message) { $messages.Add([string]$e.message) } }
    }
    return $answer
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
        return ConvertTo-Answer ([int]$response.StatusCode) $response.Content $method
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        return ConvertTo-Answer ([int]$failure.StatusCode) ((New-Object System.IO.StreamReader($failure.GetResponseStream())).ReadToEnd()) $method
    }
}

function Invoke-Download([string]$base, [string]$controller, [string]$action, [string]$query, [string]$token)
{
    $client = New-Object System.Net.Http.HttpClient
    try
    {
        if ($token) { $client.DefaultRequestHeaders.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
        $response = $client.GetAsync("$base/api/v1/$controller/$action$query").Result
        $type = if ($response.Content.Headers.ContentType) { $response.Content.Headers.ContentType.MediaType } else { '' }
        $bytes = $response.Content.ReadAsByteArrayAsync().Result
        return [pscustomobject]@{ Status = [int]$response.StatusCode; Type = $type; Length = $bytes.Length; Bytes = $bytes }
    }
    finally { $client.Dispose() }
}

function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}

function New-Key { return [guid]::NewGuid().ToString() }

function Format-Money($value) { return ([decimal]$value).ToString('0.00', [Globalization.CultureInfo]::InvariantCulture) }

function Add-Category([string]$token, [string]$name) { return [int](Invoke-Api $BaseUrl 'POST' 'StoreCategory' 'SaveStoreCategory' @{ name = $name; isInUse = $true } $token).Data }

function Add-Item([string]$token, [int]$categoryId, [string]$name, [int]$quantity, $price = $null, [string]$code = '')
{
    $body = @{ categoryId = $categoryId; name = $name; quantity = $quantity }
    if ($null -ne $price) { $body['price'] = $price }
    if ($code) { $body['code'] = $code }
    return [int](Invoke-Api $BaseUrl 'POST' 'StoreItem' 'SaveStoreItem' $body $token).Data
}

function Get-Quantity([int]$itemId) { return [int](Get-Scalar "SELECT Quantity FROM Parish.StoreItem WHERE Id = $itemId") }

function Get-MovementCount([int]$itemId, [int]$type) { return [int](Get-Scalar "SELECT COUNT(*) FROM Parish.StoreStockMovement WHERE ItemId = $itemId AND MovementType = $type") }

function Send-Sale([string]$token, $lines, $payments, $extra = @{}, [string]$key = '')
{
    if (-not $key) { $key = New-Key }
    $body = @{ lines = @($lines); payments = @($payments); idempotencyKey = $key }
    foreach ($name in $extra.Keys) { $body[$name] = $extra[$name] }
    return Invoke-Api $BaseUrl 'POST' 'StoreSale' 'SaveSale' $body $token
}

function Send-Return([string]$token, [long]$saleId, $lines, [int]$method = 2, [string]$reason = 'Customer Changed Mind')
{
    return Invoke-Api $BaseUrl 'POST' 'StoreReturn' 'SaveReturn' @{ saleId = $saleId; reason = $reason; refundMethod = $method; lines = @($lines); idempotencyKey = (New-Key) } $token
}

function New-Line([int]$itemId, [int]$quantity) { return @{ itemId = $itemId; quantity = $quantity } }

function New-Pay([int]$method, $amount, [string]$reference = '')
{
    $payment = @{ method = $method; amount = $amount }
    if ($reference) { $payment['reference'] = $reference }
    return $payment
}
#endregion

#region The API process
$apiPort = 0
$apiProcess = $null
$scratch = Join-Path $env:TEMP "cc-e2e-$([guid]::NewGuid().ToString('N').Substring(0, 8))"
New-Item -ItemType Directory -Path $scratch | Out-Null

# A random secret of 40 letters and digits made from the system random number generator; never printed.
function New-Secret
{
    $bytes = New-Object byte[] 30
    $generator = [Security.Cryptography.RandomNumberGenerator]::Create(); $generator.GetBytes($bytes); $generator.Dispose()
    return ([Convert]::ToBase64String($bytes) -replace '[^A-Za-z0-9]', 'x').Substring(0, 40)
}

function Test-PortFree([int]$candidate)
{
    if (@(Get-NetTCPConnection -LocalPort $candidate -ErrorAction SilentlyContinue).Count -gt 0) { return $false }
    try { $probe = New-Object System.Net.Sockets.TcpListener ([Net.IPAddress]::Loopback, $candidate); $probe.Start(); $probe.Stop(); return $true } catch { return $false }
}

# Stops only the API process this script started.
function Stop-Api
{
    if ($script:apiProcess -and -not $script:apiProcess.HasExited) { Stop-Process -Id $script:apiProcess.Id -Force; $script:apiProcess.WaitForExit(15000) | Out-Null }
    $script:apiProcess = $null
}

# Starts the Parish API of the output folder on a free port with the settings it needs (environment variables of the API process only; the payment secrets are random and never printed).
function Start-Api
{
    Stop-Api
    $first = if ($Port -gt 0) { $Port } else { 5084 }
    $candidate = $first
    while (-not (Test-PortFree $candidate) -and $candidate -lt $first + 60) { $candidate++ }
    if (-not (Test-PortFree $candidate)) { throw 'No free port was found for the API.' }
    $script:apiPort = $candidate
    $script:BaseUrl = "http://localhost:$candidate"
    $values = @{ ASPNETCORE_ENVIRONMENT = 'Development'; StorePayment__Provider = 'Fake'; StorePayment__CallbackSecret = $script:callbackSecret; MattMoney__OrgKeyEncryptionKey = $script:passPhrase; StorePaymentJob__Enabled = 'false'; StoreOrderExpiry__Enabled = 'false' }
    foreach ($name in $values.Keys) { Set-Item -Path "Env:$name" -Value ([string]$values[$name]) }
    $out = Join-Path $scratch 'api.out.txt'; $err = Join-Path $scratch 'api.err.txt'
    try
    {
        $script:apiProcess = Start-Process -FilePath 'dotnet' -ArgumentList @("`"$script:apiDll`"", '--urls', $script:BaseUrl) -WorkingDirectory $script:apiDir -RedirectStandardOutput $out -RedirectStandardError $err -WindowStyle Hidden -PassThru
    }
    finally
    {
        foreach ($name in $values.Keys) { Remove-Item -Path "Env:$name" -ErrorAction SilentlyContinue }
    }

    $deadline = (Get-Date).AddSeconds(120)
    while ((Get-Date) -lt $deadline)
    {
        if ($script:apiProcess.HasExited) { throw "The API stopped at start (exit code $($script:apiProcess.ExitCode)); see the first lines of $err" }
        if (@(Get-NetTCPConnection -LocalPort $script:apiPort -State Listen -ErrorAction SilentlyContinue).Count -gt 0) { return }
        Start-Sleep -Milliseconds 500
    }

    throw 'The API did not start within 120 seconds.'
}
#endregion

$tag = "p17$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$pass = New-Password
$callbackSecret = New-Secret; $passPhrase = New-Secret; $BaseUrl = ''
$mail = @{ admin = "$tag.admin$domain"; pastor = "$tag.pastor$domain"; staff = "$tag.staff$domain"; member = "$tag.member$domain"; none = "$tag.none$domain"; assoc = "$tag.assoc$domain"; admin2 = "$tag.admin2$domain" }
$today = [TimeZoneInfo]::ConvertTimeBySystemTimeZoneId([DateTime]::UtcNow, 'Hawaiian Standard Time').ToString('yyyy-MM-dd')

try
{
    #region Build and start the API
    if ($ApiOutput) { $apiDir = (Resolve-Path $ApiOutput).Path }
    else
    {
        $apiDir = Join-Path $env:TEMP 'cc-e2e17-api'
        & dotnet build (Join-Path $project 'CatholicConnect.Parish.API.csproj') "-p:OutDir=$apiDir\" --nologo -v q | Out-Null
        if ($LASTEXITCODE -ne 0) { throw 'The Parish API did not build.' }
    }
    $apiDll = Join-Path $apiDir 'CatholicConnect.Parish.API.dll'
    if (-not (Test-Path $apiDll)) { throw "CatholicConnect.Parish.API.dll is not in $apiDir." }
    Start-Api
    #endregion

    #region Setup
    $setup = @"
DECLARE @StateId int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id);
DECLARE @pa varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$pass', @PasswordEncrypted = @pa OUTPUT;
INSERT INTO dbo.Diocese (Code, Name, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Email, Mobile, TimeZoneId)
VALUES (N'$tag', N'E2E Diocese $tag', '1900-01-01', '1900-01-01', N'1 Cathedral Way', N'Testopolis', @StateId, N'10000', 1, N'$tag.diocese$domain', N'5550000000', N'Pacific/Honolulu');
DECLARE @DioceseId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag', N'E2E Parish $tag', N'Saint Test', '2000-01-01', '2000-01-01', N'1 Test Street', N'Testville', @StateId, N'12345', 1, N'5551234567', N'$tag.parish$domain');
DECLARE @ParishId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag-2', N'E2E Parish Two $tag', N'Saint Other', '2000-01-01', '2000-01-01', N'9 Other Street', N'Otherville', @StateId, N'12346', 1, N'5559876543', N'$tag.parish2$domain');
DECLARE @Parish2Id int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E No Store Right $tag', 2, 0, @ParishId);
DECLARE @NoneRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId,  N'$($mail.admin)',  @pa, N'E2E', N'Admin', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.pastor)', @pa, N'E2E', N'Pastor', 6, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.staff)',  @pa, N'E2E', N'Staff', 7, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.member)', @pa, N'E2E', N'Member', 10, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.none)',   @pa, N'E2E', N'None', @NoneRoleId, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.assoc)',  @pa, N'E2E', N'Associate', 11, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)', @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1);
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @NoneRoleId, 21, 2);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, StateId, ZipCode, CountryId, IsMailingSameAsPhysical, MailingAddressLine1, MailingCity, MailingZipCode, MailingCountryId, RegisteredOn) VALUES
 (@ParishId, N'$tag-F1', N'Testfamily', N'5550001000', N'$tag.f1$domain', N'1 Main St', N'Testville', @StateId, N'12345', 1, 1, NULL, NULL, NULL, NULL, '2020-01-01'),
 (@Parish2Id, N'$tag-F2', N'Otherfamily', N'5550009000', N'$tag.f2$domain', N'9 Main St', N'Otherville', @StateId, N'12346', 1, 1, NULL, NULL, NULL, NULL, '2021-01-01');
DECLARE @F1 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F1'), @F2 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F2');
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, IsDeleted) VALUES
 (@ParishId, @F1, N'$tag-M1', N'Mary', N'Testmember', '1990-06-15', 1, 1, 1, N'5550001111', 1, 0),
 (@Parish2Id, @F2, N'$tag-M2', N'Oto', N'Othermember', '1980-01-01', 0, 1, 1, N'5550009111', 1, 0);
SELECT CONCAT(@ParishId, '|', @Parish2Id, '|', @NoneRoleId, '|', (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1'), '|', (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M2'));
"@
    $ids = (Get-Scalar $setup).Split('|')
    $parishId = [int]$ids[0]; $memberId = [int]$ids[3]; $otherMemberId = [int]$ids[4]

    $tokens = @{}; $menus = @{}; $codes = @()
    foreach ($who in @('admin', 'pastor', 'staff', 'member', 'none', 'assoc', 'admin2'))
    {
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $pass } ''
        $tokens[$who] = $s.Data.token
        $menus[$who] = @($s.Data.menu | ForEach-Object { [int]$_.featureId })
        $codes += $s.Status
    }
    Add-Case 'P17-01' 'Setup: the administrator, the pastor, the staff user, the member, the associate pastor, the user without a right and the administrator of parish two sign in' '200 x7' ($codes -join ', ') (@($codes | Where-Object { $_ -ne 200 }).Count -eq 0)
    $admin = $tokens.admin; $pastor = $tokens.pastor; $staff = $tokens.staff; $other = $tokens.admin2
    #endregion

    #region P17-02 menu
    $menuText = { param($who) (@(120, 121, 122) | ForEach-Object { if ($menus[$who] -contains $_) { "$_" } else { '-' } }) -join '/' }
    $menuActual = "admin $(& $menuText 'admin'); pastor $(& $menuText 'pastor'); staff $(& $menuText 'staff'); member $(& $menuText 'member'); assoc $(& $menuText 'assoc'); none $(& $menuText 'none')"
    $menuExpected = 'admin 120/121/122; pastor 120/121/122; staff 120/-/-; member -/-/-; assoc -/-/-; none -/-/-'
    Add-Case 'P17-02' 'Menu of SignIn: Store Sales 120 for the Admin, the Pastor and the Staff user; Store Returns And Refunds 121 and Store Financial Reports 122 for the Admin and the Pastor only; nothing for the other roles' $menuExpected $menuActual ($menuActual -eq $menuExpected)
    #endregion

    #region P17-03 rights
    $r = [ordered]@{}
    $r.noToken = (Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSales' $null '' '?pageNumber=1&pageSize=5').Status
    foreach ($who in @('member', 'assoc', 'none')) { $r["${who}Sales"] = (Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSales' $null $tokens[$who] '?pageNumber=1&pageSize=5').Status }
    $r.memberSale = (Send-Sale $tokens.member @(New-Line 1 1) @(New-Pay 1 1)).Status
    $r.staffSales = (Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSales' $null $staff '?pageNumber=1&pageSize=5').Status
    $r.staffOptions = (Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSaleOptions' $null $staff).Status
    $r.staffReturns = (Invoke-Api $BaseUrl 'GET' 'StoreReturn' 'GetReturns' $null $staff '?pageNumber=1&pageSize=5').Status
    $r.staffDaily = (Invoke-Api $BaseUrl 'GET' 'StoreSalesReport' 'GetDailySales' $null $staff '?pageNumber=1&pageSize=5').Status
    $r.staffPayments = (Invoke-Api $BaseUrl 'GET' 'StoreSalesReport' 'GetPaymentSummary' $null $staff).Status
    $r.staffSettings = (Invoke-Api $BaseUrl 'GET' 'StoreSaleSetting' 'GetSalesSettings' $null $staff).Status
    $r.pastorReturns = (Invoke-Api $BaseUrl 'GET' 'StoreReturn' 'GetReturns' $null $pastor '?pageNumber=1&pageSize=5').Status
    $r.pastorDaily = (Invoke-Api $BaseUrl 'GET' 'StoreSalesReport' 'GetDailySales' $null $pastor '?pageNumber=1&pageSize=5').Status
    $r.pastorSettings = (Invoke-Api $BaseUrl 'GET' 'StoreSaleSetting' 'GetSalesSettings' $null $pastor).Status
    $r.adminSettings = (Invoke-Api $BaseUrl 'GET' 'StoreSaleSetting' 'GetSalesSettings' $null $admin).Status
    $rightsActual = ($r.GetEnumerator() | ForEach-Object { "$($_.Key) $($_.Value)" }) -join '; '
    $rightsExpected = 'noToken 401; memberSales 403; assocSales 403; noneSales 403; memberSale 403; staffSales 200; staffOptions 200; staffReturns 403; staffDaily 403; staffPayments 403; staffSettings 403; pastorReturns 200; pastorDaily 200; pastorSettings 403; adminSettings 200'
    Add-Case 'P17-03' 'Rights: no token (401); the Member, the Associate Pastor and a role without the right (403, a sale included); the Staff user reads sales and options (200) but not returns, reports or settings (403); the Pastor reads returns and reports (200) but not the settings (403); the Admin reads the settings' $rightsExpected $rightsActual ($rightsActual -eq $rightsExpected)
    #endregion

    #region P17-04 sales settings
    $d = Invoke-Api $BaseUrl 'GET' 'StoreSaleSetting' 'GetSalesSettings' $null $admin
    $defaultActual = "$($d.Status) tax $($d.Data.taxRate) prefix $($d.Data.receiptPrefix) period $($d.Data.returnPeriodDays) staff limit $($d.Data.staffMaxDiscountPercent)"
    Add-Case 'P17-04' 'Sales settings of a parish that never saved them: the defaults (tax 0, receipt prefix R, return period 30 days, staff discount limit 10 percent)' '200 tax 0.00 prefix R period 30 staff limit 10.00' $defaultActual ($defaultActual -eq '200 tax 0.00 prefix R period 30 staff limit 10.00')
    $r = [ordered]@{}
    $r.tax101 = (Invoke-Api $BaseUrl 'POST' 'StoreSaleSetting' 'SaveSalesSettings' @{ taxRate = 101; receiptPrefix = 'ST'; returnPeriodDays = 30; staffMaxDiscountPercent = 10 } $admin).Status
    $r.prefixBad = (Invoke-Api $BaseUrl 'POST' 'StoreSaleSetting' 'SaveSalesSettings' @{ taxRate = 10; receiptPrefix = 'bad prefix'; returnPeriodDays = 30; staffMaxDiscountPercent = 10 } $admin).Status
    $r.periodBad = (Invoke-Api $BaseUrl 'POST' 'StoreSaleSetting' 'SaveSalesSettings' @{ taxRate = 10; receiptPrefix = 'ST'; returnPeriodDays = 4000; staffMaxDiscountPercent = 10 } $admin).Status
    $r.staffLimitBad = (Invoke-Api $BaseUrl 'POST' 'StoreSaleSetting' 'SaveSalesSettings' @{ taxRate = 10; receiptPrefix = 'ST'; returnPeriodDays = 30; staffMaxDiscountPercent = -1 } $admin).Status
    $r.staffSave = (Invoke-Api $BaseUrl 'POST' 'StoreSaleSetting' 'SaveSalesSettings' @{ taxRate = 10; receiptPrefix = 'ST'; returnPeriodDays = 30; staffMaxDiscountPercent = 10 } $staff).Status
    $r.pastorSave = (Invoke-Api $BaseUrl 'POST' 'StoreSaleSetting' 'SaveSalesSettings' @{ taxRate = 10; receiptPrefix = 'ST'; returnPeriodDays = 30; staffMaxDiscountPercent = 10 } $pastor).Status
    $save = Invoke-Api $BaseUrl 'POST' 'StoreSaleSetting' 'SaveSalesSettings' @{ taxRate = 10; receiptPrefix = 'ST'; receiptFooter = 'Thank You For Your Support'; returnPeriodDays = 30; staffMaxDiscountPercent = 10 } $admin
    $r.save = $save.Status
    $back = Invoke-Api $BaseUrl 'GET' 'StoreSaleSetting' 'GetSalesSettings' $null $admin
    $r.readBack = "tax $($back.Data.taxRate) prefix $($back.Data.receiptPrefix) footer $($back.Data.receiptFooter) period $($back.Data.returnPeriodDays) staff $($back.Data.staffMaxDiscountPercent)"
    $setActual = ($r.GetEnumerator() | ForEach-Object { "$($_.Key) $($_.Value)" }) -join '; '
    $setExpected = 'tax101 400; prefixBad 400; periodBad 400; staffLimitBad 400; staffSave 403; pastorSave 403; save 200; readBack tax 10.00 prefix ST footer Thank You For Your Support period 30 staff 10.00'
    Add-Case 'P17-05' 'Save the sales settings: a tax rate above 100, a receipt prefix with a space, a return period of 4000 days and a negative staff limit are refused (400); the Staff user and the Pastor cannot save (403, only the Admin holds 118); the Admin saves tax 10, prefix ST and a footer, and reads them back' $setExpected $setActual ($setActual -eq $setExpected)
    Invoke-Api $BaseUrl 'POST' 'StoreSetting' 'SaveStoreSetting' @{ isEnabled = $true; storeName = "Store $tag"; showQuantity = $true; showPrices = $true; currency = 'USD'; staleAfterDays = 30; hours = @() } $admin | Out-Null
    #endregion

    #region P17-06 options
    $oAdmin = Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSaleOptions' $null $admin
    $oPastor = Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSaleOptions' $null $pastor
    $oStaff = Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSaleOptions' $null $staff
    $optActual = "admin $($oAdmin.Data.canDiscountAny) tax $($oAdmin.Data.taxRate) $($oAdmin.Data.currency) $($oAdmin.Data.receiptPrefix); pastor $($oPastor.Data.canDiscountAny); staff $($oStaff.Data.canDiscountAny) limit $($oStaff.Data.maxDiscountPercent) period $($oStaff.Data.returnPeriodDays)"
    Add-Case 'P17-06' 'Sale options by role: the Admin and the Pastor may give any discount, the Staff user is held to the staff limit of 10 percent; every role gets the store tax rate (10), the currency (USD), the receipt prefix and the return period' 'admin True tax 10.00 USD ST; pastor True; staff False limit 10.00 period 30' $optActual ($optActual -eq 'admin True tax 10.00 USD ST; pastor True; staff False limit 10.00 period 30')
    #endregion

    #region Items
    $catGoods = Add-Category $admin "Goods $tag"
    $rosary = Add-Item $admin $catGoods "Wooden Rosary $tag" 20 5.00 "R-$tag"
    $bible = Add-Item $admin $catGoods "Holy Bible $tag" 10 12.50
    $candle = Add-Item $admin $catGoods "Votive Candle $tag" 100 3.00
    $medal = Add-Item $admin $catGoods "Saint Medal $tag" 50 3.33
    $scarce = Add-Item $admin $catGoods "Scarce Card $tag" 2 2.00
    $noPrice = Add-Item $admin $catGoods "Free Leaflet $tag" 5
    $archived = Add-Item $admin $catGoods "Old Missal $tag" 3 4.00
    Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemStatus' @{ ids = @($archived); operation = 3 } $admin | Out-Null
    $itemSearch = Invoke-Api $BaseUrl 'GET' 'StoreSale' 'SearchSaleItems' $null $staff "?categoryId=$catGoods"
    $sellable = (@($itemSearch.Data | ForEach-Object { $_.itemId }) | Sort-Object) -join ','
    $sellableExpected = (@($rosary, $bible, $candle, $medal, $scarce) | Sort-Object) -join ','
    $codeSearch = Invoke-Api $BaseUrl 'GET' 'StoreSale' 'SearchSaleItems' $null $admin "?search=R-$tag"
    Add-Case 'P17-07' 'Items for the New Sale: the five items with a price that are not archived are offered (the leaflet without a price and the archived missal are not), a search by item code finds the rosary with its price' "$sellableExpected; rosary 5" "$sellable; $(@($codeSearch.Data).Count) found, price $(@($codeSearch.Data)[0].price)" ($sellable -eq $sellableExpected -and @($codeSearch.Data).Count -eq 1 -and @($codeSearch.Data)[0].itemId -eq $rosary -and [decimal]@($codeSearch.Data)[0].price -eq 5)
    #endregion

    #region P17-08 sale 1: cash with tax and change
    $s1Key = New-Key
    $s1Lines = @((New-Line $rosary 2), (New-Line $bible 1))
    $s1Pay = @((New-Pay 1 30.00))
    $s1 = Send-Sale $admin $s1Lines $s1Pay @{ notes = 'Sunday Sale' } $s1Key
    $s1Id = [long]$s1.Data.saleId
    $s1Actual = "$($s1.Status) $($s1.Message) $($s1.Data.receiptNumber) total $(Format-Money $s1.Data.total) change $(Format-Money $s1.Data.changeDue) replayed $($s1.Data.replayed)"
    Add-Case 'P17-08' 'Sale 1, cash with tax and change: 2 rosaries (5.00) and a Bible (12.50) is 22.50 plus 10 percent tax per line (1.00 and 1.25) is 24.75; 30.00 paid, 5.25 change; the first receipt of the parish' '201 Sale Completed Successfully. ST-000001 total 24.75 change 5.25 replayed False' $s1Actual ($s1Actual -eq '201 Sale Completed Successfully. ST-000001 total 24.75 change 5.25 replayed False')
    $g1 = Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSale' $null $admin "?saleId=$s1Id"
    $h = $g1.Data.header
    $rosLine = @($g1.Data.lines | Where-Object { $_.itemId -eq $rosary })[0]
    $bibLine = @($g1.Data.lines | Where-Object { $_.itemId -eq $bible })[0]
    $g1Actual = "$($g1.Status) $($h.receiptNumber) $($h.saleDate.Substring(0, 10)) subtotal $(Format-Money $h.subtotal) discount $(Format-Money $h.discountAmount) tax $(Format-Money $h.taxAmount) rate $($h.taxRate) total $(Format-Money $h.total) paid $(Format-Money $h.amountPaid) change $(Format-Money $h.changeDue) $($h.currency) status $($h.status) by $($h.createdByName) footer $($h.receiptFooter) canReturn $($h.canReturn); lines $(@($g1.Data.lines).Count): rosary $($rosLine.quantity) x $(Format-Money $rosLine.unitPrice) = $(Format-Money $rosLine.lineTotal), bible $(Format-Money $bibLine.lineTotal); payments $(@($g1.Data.payments).Count): $($g1.Data.payments[0].methodName) $(Format-Money $g1.Data.payments[0].amount); returns $(@($g1.Data.returns).Count)"
    $g1Expected = "200 ST-000001 $today subtotal 22.50 discount 0.00 tax 2.25 rate 10.00 total 24.75 paid 30.00 change 5.25 USD status 1 by E2E Admin footer Thank You For Your Support canReturn True; lines 2: rosary 2 x 5.00 = 11.00, bible 13.75; payments 1: Cash 30.00; returns 0"
    Add-Case 'P17-09' 'The receipt of sale 1 (GetSale): the header (today, the figures, the paid amount and the change, the currency, the status, who sold, the footer, can return), the two lines with the price and the line total saved at sale time, the cash payment, no returns' $g1Expected $g1Actual ($g1Actual -eq $g1Expected)
    $byReceipt = Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSale' $null $admin '?receiptNumber=ST-000001'
    $noLookup = (Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSale' $null $admin).Status
    $unknown = (Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSale' $null $admin '?receiptNumber=ST-999999').Status
    Add-Case 'P17-10' 'The receipt can be found by its receipt number; a call with neither a sale nor a receipt number is refused (400); an unknown receipt number is 404' "200 same sale True; 400; 404" "$($byReceipt.Status) same sale $($byReceipt.Data.header.saleId -eq $s1Id); $noLookup; $unknown" ($byReceipt.Status -eq 200 -and $byReceipt.Data.header.saleId -eq $s1Id -and $noLookup -eq 400 -and $unknown -eq 404)
    $stockActual = "rosary $(Get-Quantity $rosary) bible $(Get-Quantity $bible); sale movements of the rosary $(Get-MovementCount $rosary 6), of the bible $(Get-MovementCount $bible 6); reference $(Get-Scalar "SELECT TOP (1) Reference FROM Parish.StoreStockMovement WHERE ItemId = $rosary AND MovementType = 6")"
    Add-Case 'P17-11' 'Stock after sale 1: the rosary 20 to 18 and the Bible 10 to 9, one Sale movement (type 6) per item, with the receipt number as the reference' 'rosary 18 bible 9; sale movements of the rosary 1, of the bible 1; reference ST-000001' $stockActual ($stockActual -eq 'rosary 18 bible 9; sale movements of the rosary 1, of the bible 1; reference ST-000001')
    #endregion

    #region P17-12 repeated key
    $again = Send-Sale $admin $s1Lines $s1Pay @{ notes = 'Sunday Sale' } $s1Key
    $differs = Send-Sale $admin @((New-Line $rosary 3)) @((New-Pay 1 30.00)) @{} $s1Key
    $repeatActual = "$($again.Status) same sale $($again.Data.saleId -eq $s1Id) replayed $($again.Data.replayed) receipt $($again.Data.receiptNumber); stock rosary $(Get-Quantity $rosary) bible $(Get-Quantity $bible); sales $(Get-Scalar "SELECT COUNT(*) FROM Parish.StoreSale WHERE ParishId = $parishId"); other values $($differs.Status) $($differs.Message)"
    $repeatExpected = '201 same sale True replayed True receipt ST-000001; stock rosary 18 bible 9; sales 1; other values 409 This Submission Key Was Already Used With Different Values.'
    Add-Case 'P17-12' 'The repeated submission key: the same sale sent again answers the first sale (replayed) and posts nothing (one sale, stock unchanged); the same key with other lines is refused (409)' $repeatExpected $repeatActual ($repeatActual -eq $repeatExpected)
    #endregion

    #region P17-13 card with a percent discount, mixed payments, check, other
    $s2 = Send-Sale $admin @((New-Line $candle 4)) @((New-Pay 2 11.88 'AUTH123')) @{ discountType = 1; discountValue = 10 }
    $s2h = (Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSale' $null $admin "?saleId=$($s2.Data.saleId)").Data.header
    $s2Actual = "$($s2.Status) $($s2.Data.receiptNumber) total $(Format-Money $s2.Data.total) change $(Format-Money $s2.Data.changeDue); subtotal $(Format-Money $s2h.subtotal) discount $(Format-Money $s2h.discountAmount) type $($s2h.discountType) tax $(Format-Money $s2h.taxAmount)"
    Add-Case 'P17-13' 'Sale 2, card with a 10 percent discount: 4 candles 12.00, discount 1.20, tax on 10.80 is 1.08, total 11.88 paid by card with an approval code, no change' '201 ST-000002 total 11.88 change 0.00; subtotal 12.00 discount 1.20 type 1 tax 1.08' $s2Actual ($s2Actual -eq '201 ST-000002 total 11.88 change 0.00; subtotal 12.00 discount 1.20 type 1 tax 1.08')
    $s3 = Send-Sale $admin @((New-Line $bible 2)) @((New-Pay 1 5.00), (New-Pay 2 17.00)) @{ discountType = 2; discountValue = 5.00 }
    $s3g = Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSale' $null $admin "?saleId=$($s3.Data.saleId)"
    $s3Actual = "$($s3.Status) $($s3.Data.receiptNumber) total $(Format-Money $s3.Data.total) change $(Format-Money $s3.Data.changeDue); discount $(Format-Money $s3g.Data.header.discountAmount) type $($s3g.Data.header.discountType); payments $((@($s3g.Data.payments) | ForEach-Object { "$($_.methodName) $(Format-Money $_.amount)" }) -join ' + ')"
    Add-Case 'P17-14' 'Sale 3, mixed payments and an amount discount: 2 Bibles 25.00 less 5.00 is 20.00, tax 2.00, total 22.00 paid 5.00 in cash and 17.00 by card' '201 ST-000003 total 22.00 change 0.00; discount 5.00 type 2; payments Cash 5.00 + Card 17.00' $s3Actual ($s3Actual -eq '201 ST-000003 total 22.00 change 0.00; discount 5.00 type 2; payments Cash 5.00 + Card 17.00')
    #endregion

    #region P17-15 staff limit, pastor, refusals
    $staffOk = Send-Sale $staff @((New-Line $rosary 1)) @((New-Pay 1 5.00)) @{ discountType = 1; discountValue = 10 }
    $staffOver = Send-Sale $staff @((New-Line $rosary 1)) @((New-Pay 1 5.00)) @{ discountType = 1; discountValue = 15 }
    $staffAmount = Send-Sale $staff @((New-Line $rosary 1)) @((New-Pay 1 5.00)) @{ discountType = 2; discountValue = 1.00 }
    $pastorBig = Send-Sale $pastor @((New-Line $rosary 1)) @((New-Pay 1 2.75)) @{ discountType = 1; discountValue = 50 }
    $discActual = "staff 10% $($staffOk.Status) $($staffOk.Data.receiptNumber) total $(Format-Money $staffOk.Data.total) change $(Format-Money $staffOk.Data.changeDue); staff 15% $($staffOver.Status) $($staffOver.Message); staff 1.00 of 5.00 (20%) $($staffAmount.Status); pastor 50% $($pastorBig.Status) $($pastorBig.Data.receiptNumber) total $(Format-Money $pastorBig.Data.total)"
    $discExpected = 'staff 10% 201 ST-000004 total 4.95 change 0.05; staff 15% 422 This Discount Is Above The Limit For Your Role.; staff 1.00 of 5.00 (20%) 422; pastor 50% 201 ST-000005 total 2.75'
    Add-Case 'P17-15' 'Discount authorisation: the Staff user may give 10 percent (4.95 total, 0.05 change) but not 15 percent nor an amount that is 20 percent of the sale (422, the exact message); the Pastor gives 50 percent (2.75); a refused sale uses no receipt number (the pastor sale is 5)' $discExpected $discActual ($discActual -eq $discExpected)
    #endregion

    #region P17-16 payment refusals
    $short = Send-Sale $admin @((New-Line $rosary 1)) @((New-Pay 1 5.00))
    $cardOver = Send-Sale $admin @((New-Line $rosary 1)) @((New-Pay 2 6.00))
    $r = [ordered]@{}
    $r.short = "$($short.Status) $($short.Message)"
    $r.cardOver = "$($cardOver.Status) $($cardOver.Message)"
    $r.noPayment = (Send-Sale $admin @((New-Line $rosary 1)) @()).Status
    $r.zeroAmount = (Send-Sale $admin @((New-Line $rosary 1)) @((New-Pay 1 0))).Status
    $dup = Send-Sale $admin @((New-Line $rosary 1)) @((New-Pay 1 3.00), (New-Pay 1 3.00))
    $r.sameMethodTwice = "$($dup.Status) $($dup.Body.errors[0].message)"
    $r.badMethod = (Send-Sale $admin @((New-Line $rosary 1)) @((New-Pay 5 6.00))).Status
    $card = Send-Sale $admin @((New-Line $rosary 1)) @((New-Pay 3 5.50 '4111111111111111'))
    $r.cardNumberReference = "$($card.Status) $($card.Message)"
    $r.noLines = (Send-Sale $admin @() @((New-Pay 1 5.00))).Status
    $r.noKey = (Invoke-Api $BaseUrl 'POST' 'StoreSale' 'SaveSale' @{ lines = @((New-Line $rosary 1)); payments = @((New-Pay 1 6.00)) } $admin).Status
    $r.zeroQuantity = (Send-Sale $admin @((New-Line $rosary 0)) @((New-Pay 1 6.00))).Status
    $r.unknownMember = (Send-Sale $admin @((New-Line $rosary 1)) @((New-Pay 1 6.00)) @{ memberId = $otherMemberId }).Status
    $r.badDiscountType = (Send-Sale $admin @((New-Line $rosary 1)) @((New-Pay 1 6.00)) @{ discountType = 3; discountValue = 1 }).Status
    $payActual = ($r.GetEnumerator() | ForEach-Object { "$($_.Key) $($_.Value)" }) -join '; '
    $payExpected = 'short 422 The Payments Do Not Cover The Total, Or The Change Is Not Covered By Cash.; cardOver 422 The Payments Do Not Cover The Total, Or The Change Is Not Covered By Cash.; noPayment 422; zeroAmount 400; sameMethodTwice 400 Use Each Payment Method At Most Once.; badMethod 400; cardNumberReference 422 A Payment Reference Cannot Look Like A Card Number.; noLines 400; noKey 400; zeroQuantity 400; unknownMember 404; badDiscountType 400'
    Add-Case 'P17-16' 'Payment and input refusals: 5.00 paid for 5.50, 6.00 paid by card for 5.50 (change only from cash), no payment, a zero amount, the same method twice, a method 5, a card-number-like reference, no lines, no submission key, a zero quantity, a member of another parish, a discount type 3' $payExpected $payActual ($payActual -eq $payExpected)
    #endregion

    #region P17-17 item refusals
    $scarceShort = Send-Sale $admin @((New-Line $scarce 3)) @((New-Pay 1 9.00))
    $freeSale = Send-Sale $admin @((New-Line $noPrice 1)) @((New-Pay 1 1.00))
    $archSale = Send-Sale $admin @((New-Line $archived 1)) @((New-Pay 1 5.00))
    $otherItem = Send-Sale $other @((New-Line $rosary 1)) @((New-Pay 1 6.00))
    $itemActual = "stock $($scarceShort.Status) $($scarceShort.Message) failed item is the card $($scarceShort.Data.failedItemId -eq $scarce) (quantity $(Get-Quantity $scarce)); no price $($freeSale.Status) $($freeSale.Message) failed $($freeSale.Data.failedItemId -eq $noPrice); archived $($archSale.Status) failed $($archSale.Data.failedItemId -eq $archived); item of another parish $($otherItem.Status)"
    $itemExpected = 'stock 422 There Is Not Enough Stock For One Of The Items. failed item is the card True (quantity 2); no price 422 One Of The Items Cannot Be Sold. failed True; archived 422 failed True; item of another parish 422'
    Add-Case 'P17-17' 'Item refusals name the failed item: 3 cards against a stock of 2, an item without a price, an archived item and an item of another parish are all refused (422) and the stock stays' $itemExpected $itemActual ($itemActual -eq $itemExpected)
    #endregion

    #region P17-18 member sale, sequence
    $s6 = Send-Sale $admin @((New-Line $candle 1)) @((New-Pay 1 3.30)) @{ memberId = $memberId }
    $s6g = Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSale' $null $admin "?saleId=$($s6.Data.saleId)"
    $s7 = Send-Sale $admin @((New-Line $medal 3)) @((New-Pay 1 11.00))
    $s8 = Send-Sale $admin @((New-Line $candle 1)) @((New-Pay 3 3.30 'CHK1001'))
    $s9 = Send-Sale $admin @((New-Line $candle 1)) @((New-Pay 4 3.30 'Gift Voucher'))
    $seqActual = "member sale $($s6.Status) $($s6.Data.receiptNumber) customer $($s6g.Data.header.customerName) member $($s6g.Data.header.memberName); medals $($s7.Data.receiptNumber) total $(Format-Money $s7.Data.total) change $(Format-Money $s7.Data.changeDue); check $($s8.Data.receiptNumber) $(Format-Money $s8.Data.total); other $($s9.Data.receiptNumber) $(Format-Money $s9.Data.total)"
    $seqExpected = 'member sale 201 ST-000006 customer Mary Testmember member Mary Testmember; medals ST-000007 total 10.99 change 0.01; check ST-000008 3.30; other ST-000009 3.30'
    Add-Case 'P17-18' 'A sale to a member copies the name to the receipt; 3 medals (9.99 plus 1.00 tax) pay 11.00 with 0.01 change; a check and an Other payment; the receipt numbers run 6, 7, 8, 9 with no gap after the refused sales' $seqExpected $seqActual ($seqActual -eq $seqExpected)
    $receipts = Get-Scalar "SELECT CONCAT(COUNT(*), '|', COUNT(DISTINCT ReceiptNumber), '|', (SELECT LastNumber FROM Parish.StoreNumberSequence WHERE ParishId = $parishId AND SequenceType = 1))  FROM Parish.StoreSale WHERE ParishId = $parishId"
    $dupReceipt = try { Invoke-Sql "INSERT INTO Parish.StoreSale (ParishId, ReceiptNumber, SaleDate, Subtotal, TaxRate, TaxAmount, Total, AmountPaid, ChangeDue) VALUES ($parishId, N'ST-000001', '$today', 1, 0, 0, 1, 1, 0)"; 'no error' } catch { $_.Exception.Message }
    Add-Case 'P17-19' 'Receipt numbers: nine sales, nine distinct receipt numbers, the sequence of the parish stands at 9, and a second sale with an existing receipt number is refused by the unique index' '9|9|9; duplicate refused True' "$receipts; duplicate refused $($dupReceipt -match 'UX_StoreSale|duplicate')" ($receipts -eq '9|9|9' -and $dupReceipt -match 'UX_StoreSale|duplicate')
    #endregion

    #region P17-20 stock after the sales
    $stock2 = "rosary $(Get-Quantity $rosary) bible $(Get-Quantity $bible) candle $(Get-Quantity $candle) medal $(Get-Quantity $medal) card $(Get-Quantity $scarce) leaflet $(Get-Quantity $noPrice) missal $(Get-Quantity $archived); sale movements rosary $(Get-MovementCount $rosary 6) bible $(Get-MovementCount $bible 6) candle $(Get-MovementCount $candle 6) medal $(Get-MovementCount $medal 6)"
    Add-Case 'P17-20' 'Stock after nine sales and the refused ones: each Sale movement lowered its item (rosary 20 less 4 is 16, Bible 10 less 3 is 7, candle 100 less 7 is 93, medal 50 less 3 is 47); refused sales changed nothing' 'rosary 16 bible 7 candle 93 medal 47 card 2 leaflet 5 missal 3; sale movements rosary 3 bible 2 candle 4 medal 1' $stock2 ($stock2 -eq 'rosary 16 bible 7 candle 93 medal 47 card 2 leaflet 5 missal 3; sale movements rosary 3 bible 2 candle 4 medal 1')
    $saleMovement = Get-Scalar "SELECT TOP (1) Id FROM Parish.StoreStockMovement WHERE ItemId = $rosary AND MovementType = 6 ORDER BY Id"
    $revSale = Invoke-Api $BaseUrl 'POST' 'StoreInventory' 'ReverseMovement' @{ movementId = [long]$saleMovement; reason = 'Undo a sale'; idempotencyKey = (New-Key) } $admin
    Add-Case 'P17-21' 'A Sale movement cannot be reversed from the ledger (a mistake is corrected by a return): 409, the quantity stays' '409 This Movement Cannot Be Reversed. quantity 16' "$($revSale.Status) $($revSale.Message) quantity $(Get-Quantity $rosary)" ("$($revSale.Status) $($revSale.Message) quantity $(Get-Quantity $rosary)" -eq '409 This Movement Cannot Be Reversed. quantity 16')
    #endregion

    #region P17-22 history
    $hAll = Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSales' $null $admin '?pageNumber=1&pageSize=20'
    $hCard = Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSales' $null $admin '?paymentMethod=2&pageNumber=1&pageSize=20'
    $hCheck = Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSales' $null $admin '?paymentMethod=3&pageNumber=1&pageSize=20'
    $hReceipt = Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSales' $null $admin '?search=ST-000003&pageNumber=1&pageSize=20'
    $hCustomer = Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSales' $null $admin '?search=Mary&pageNumber=1&pageSize=20'
    $hMember = Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSales' $null $admin "?memberId=$memberId&pageNumber=1&pageSize=20"
    $hAsc = Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSales' $null $admin '?sortBy=total&sortDescending=false&pageNumber=1&pageSize=20'
    $hDesc = Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSales' $null $admin '?sortBy=total&sortDescending=true&pageNumber=1&pageSize=20'
    $hPage = Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSales' $null $admin '?sortBy=receipt&sortDescending=false&pageNumber=2&pageSize=4'
    $hOld = Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSales' $null $admin '?dateFrom=2001-01-01&dateTo=2001-12-31&pageNumber=1&pageSize=20'
    $hToday = Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSales' $null $admin "?dateFrom=$today&dateTo=$today&pageNumber=1&pageSize=20"
    $hBadRange = (Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSales' $null $admin '?dateFrom=2026-02-01&dateTo=2026-01-01&pageNumber=1&pageSize=20').Status
    $hBadSize = (Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSales' $null $admin '?pageNumber=1&pageSize=100000').Status
    $row3 = @($hReceipt.Data.items)[0]
    $histActual = "all $($hAll.Data.totalCount), newest first $(@($hAll.Data.items)[0].receiptNumber); card $($hCard.Data.totalCount); check $($hCheck.Data.totalCount); receipt search $($hReceipt.Data.totalCount) items $($row3.itemCount) methods $($row3.paymentMethods); customer search $($hCustomer.Data.totalCount); member $($hMember.Data.totalCount); total ascending starts at $(@($hAsc.Data.items)[0].receiptNumber), descending at $(@($hDesc.Data.items)[0].receiptNumber); page 2 of 4 holds $(@($hPage.Data.items).Count) from $(@($hPage.Data.items)[0].receiptNumber) of $($hPage.Data.totalCount); an old range $($hOld.Data.totalCount); today $($hToday.Data.totalCount); a reversed range $hBadRange; a page size of 100000 $hBadSize"
    $histExpected = 'all 9, newest first ST-000009; card 2; check 1; receipt search 1 items 2 methods Cash, Card; customer search 1; member 1; total ascending starts at ST-000005, descending at ST-000001; page 2 of 4 holds 4 from ST-000005 of 9; an old range 0; today 9; a reversed range 400; a page size of 100000 400'
    Add-Case 'P17-22' 'Sales history: paged on the server with the total count (9 sales, newest first); filters by payment method (card 2, check 1), receipt number, customer name prefix, member and day range; sorted by total (2.75 first, 24.75 last) and by receipt; page 2 of 4; a reversed date range and an oversized page are refused (400)' $histExpected $histActual ($histActual -eq $histExpected)
    $sum = Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSalesSummary' $null $admin "?dateFrom=$today&dateTo=$today"
    $sumActual = "$($sum.Status) sales $($sum.Data.salesCount) gross $(Format-Money $sum.Data.grossSales) discounts $(Format-Money $sum.Data.discounts) tax $(Format-Money $sum.Data.tax) total $(Format-Money $sum.Data.totalSales) returns $(Format-Money $sum.Data.returnsTotal) net $(Format-Money $sum.Data.netSales)"
    Add-Case 'P17-23' 'Sales summary of today before any return: 9 sales, gross 88.49, discounts 9.20, tax 7.93, total 87.22, no returns, net 87.22' '200 sales 9 gross 88.49 discounts 9.20 tax 7.93 total 87.22 returns 0.00 net 87.22' $sumActual ($sumActual -eq '200 sales 9 gross 88.49 discounts 9.20 tax 7.93 total 87.22 returns 0.00 net 87.22')
    #endregion

    #region P17-24 returns
    $rosLine1 = [long]$rosLine.lineId; $bibLine1 = [long]$bibLine.lineId
    $r1 = Send-Return $admin $s1Id @(@{ saleLineId = $rosLine1; quantity = 1; restock = $true })
    $s1AfterR1 = (Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSale' $null $admin "?saleId=$s1Id").Data
    $r1Actual = "$($r1.Status) $($r1.Message) $($r1.Data.returnNumber) refund $(Format-Money $r1.Data.refundAmount); rosary $(Get-Quantity $rosary) (return movements $(Get-MovementCount $rosary 7)); sale status $($s1AfterR1.header.status), returned $(@($s1AfterR1.lines | Where-Object { $_.itemId -eq $rosary })[0].returnedQuantity) of 2, returnable $(@($s1AfterR1.lines | Where-Object { $_.itemId -eq $rosary })[0].returnableQuantity)"
    Add-Case 'P17-24' 'Return 1 (Admin), a partial return restocked: 1 of the 2 rosaries comes back for half of the line total (11.00 / 2 = 5.50) by card (the only refund method; the sale itself was paid in cash); the return number RT-000001; a Return movement (type 7) puts the rosary back to 17; the sale becomes Partially Returned (2)' '201 Return Recorded Successfully. RT-000001 refund 5.50; rosary 17 (return movements 1); sale status 2, returned 1 of 2, returnable 1' $r1Actual ($r1Actual -eq '201 Return Recorded Successfully. RT-000001 refund 5.50; rosary 17 (return movements 1); sale status 2, returned 1 of 2, returnable 1')
    $r2 = Send-Return $pastor $s1Id @(@{ saleLineId = $bibLine1; quantity = 1; restock = $false }) 2 'Damaged In Transit'
    $r2Actual = "$($r2.Status) $($r2.Data.returnNumber) refund $(Format-Money $r2.Data.refundAmount) (the whole Bible line with tax, 13.75) by card; Bible $(Get-Quantity $bible) (not restocked, return movements $(Get-MovementCount $bible 7)); sale status $((Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSale' $null $admin "?saleId=$s1Id").Data.header.status)"
    Add-Case 'P17-25' 'Return 2 (the Pastor approves), a damaged item: the Bible comes back for its whole line (13.75) by card but is NOT restocked (7, no Return movement); the sale is still Partially Returned because a rosary is left' '201 RT-000002 refund 13.75 (the whole Bible line with tax, 13.75) by card; Bible 7 (not restocked, return movements 0); sale status 2' $r2Actual ($r2Actual -eq '201 RT-000002 refund 13.75 (the whole Bible line with tax, 13.75) by card; Bible 7 (not restocked, return movements 0); sale status 2')
    $tooMany = Send-Return $admin $s1Id @(@{ saleLineId = $rosLine1; quantity = 5; restock = $true })
    $r3 = Send-Return $admin $s1Id @(@{ saleLineId = $rosLine1; quantity = 1; restock = $true })
    $s1Final = (Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSale' $null $admin "?saleId=$s1Id").Data
    $r3Actual = "too many $($tooMany.Status) $($tooMany.Message) failed line is the rosary line $($tooMany.Data.failedLineId -eq $rosLine1); last unit $($r3.Status) $($r3.Data.returnNumber) refund $(Format-Money $r3.Data.refundAmount); rosary $(Get-Quantity $rosary); sale status $($s1Final.header.status), refunded $(Format-Money $s1Final.header.refundedTotal) of $(Format-Money $s1Final.header.total), canReturn $($s1Final.header.canReturn); returns on the receipt $(@($s1Final.returns).Count)"
    Add-Case 'P17-26' 'More than can be returned (5 rosaries, 1 left) is refused (422, the failed line named); the last rosary returns the rest of the line (5.50); the rosary is back to 18; the sale is Fully Returned (3), refunded 24.75 in all, three returns on its receipt, nothing left to return' 'too many 422 A Return Quantity Is More Than What Can Still Be Returned. failed line is the rosary line True; last unit 201 RT-000003 refund 5.50; rosary 18; sale status 3, refunded 24.75 of 24.75, canReturn False; returns on the receipt 3' $r3Actual ($r3Actual -eq 'too many 422 A Return Quantity Is More Than What Can Still Be Returned. failed line is the rosary line True; last unit 201 RT-000003 refund 5.50; rosary 18; sale status 3, refunded 24.75 of 24.75, canReturn False; returns on the receipt 3')
    $s7Line = [long](@((Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSale' $null $admin "?saleId=$($s7.Data.saleId)").Data.lines)[0].lineId)
    $m1 = Send-Return $admin $s7.Data.saleId @(@{ saleLineId = $s7Line; quantity = 1; restock = $true })
    $m2 = Send-Return $admin $s7.Data.saleId @(@{ saleLineId = $s7Line; quantity = 1; restock = $true })
    $m3 = Send-Return $admin $s7.Data.saleId @(@{ saleLineId = $s7Line; quantity = 1; restock = $true })
    $medalSum = [decimal]$m1.Data.refundAmount + [decimal]$m2.Data.refundAmount + [decimal]$m3.Data.refundAmount
    Add-Case 'P17-27' 'Rounding: 3 medals cost 10.99 with tax; returned one at a time they refund 3.66, 3.66 and 3.67 (the last unit takes the remainder), 10.99 in all, never more than the line; the medals are back to 50' "3.66, 3.66, 3.67 = 10.99; medal 50; sale status 3" "$(Format-Money $m1.Data.refundAmount), $(Format-Money $m2.Data.refundAmount), $(Format-Money $m3.Data.refundAmount) = $(Format-Money $medalSum); medal $(Get-Quantity $medal); sale status $((Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSale' $null $admin "?saleId=$($s7.Data.saleId)").Data.header.status)" ("$(Format-Money $m1.Data.refundAmount), $(Format-Money $m2.Data.refundAmount), $(Format-Money $m3.Data.refundAmount) = $(Format-Money $medalSum)" -eq '3.66, 3.66, 3.67 = 10.99' -and (Get-Quantity $medal) -eq 50)
    $s2Line = [long](@((Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSale' $null $admin "?saleId=$($s2.Data.saleId)").Data.lines)[0].lineId)
    $c1 = Send-Return $admin $s2.Data.saleId @(@{ saleLineId = $s2Line; quantity = 1; restock = $false }) 2 'Wax Cracked'
    Add-Case 'P17-28' 'A return from a discounted sale refunds the discounted price: 1 of 4 candles from a line of 11.88 refunds 2.97 by card, not restocked (candle 93); the sale is Partially Returned' '201 RT-000007 refund 2.97 candle 93; sale status 2' "$($c1.Status) $($c1.Data.returnNumber) refund $(Format-Money $c1.Data.refundAmount) candle $(Get-Quantity $candle); sale status $((Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSale' $null $admin "?saleId=$($s2.Data.saleId)").Data.header.status)" ("$($c1.Status) $($c1.Data.returnNumber) refund $(Format-Money $c1.Data.refundAmount) candle $(Get-Quantity $candle); sale status $((Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSale' $null $admin "?saleId=$($s2.Data.saleId)").Data.header.status)" -eq '201 RT-000007 refund 2.97 candle 93; sale status 2')
    #endregion

    #region P17-29 return refusals and who approves
    $r = [ordered]@{}
    $r.staffSave = (Send-Return $staff $s2.Data.saleId @(@{ saleLineId = $s2Line; quantity = 1; restock = $true })).Status
    $r.memberSave = (Send-Return $tokens.member $s2.Data.saleId @(@{ saleLineId = $s2Line; quantity = 1; restock = $true })).Status
    $r.noReason = (Invoke-Api $BaseUrl 'POST' 'StoreReturn' 'SaveReturn' @{ saleId = $s2.Data.saleId; refundMethod = 2; lines = @(@{ saleLineId = $s2Line; quantity = 1; restock = $true }); idempotencyKey = (New-Key) } $admin).Status
    $r.noLines = (Send-Return $admin $s2.Data.saleId @()).Status
    $r.zeroQuantity = (Send-Return $admin $s2.Data.saleId @(@{ saleLineId = $s2Line; quantity = 0; restock = $true })).Status
    $r.noKey = (Invoke-Api $BaseUrl 'POST' 'StoreReturn' 'SaveReturn' @{ saleId = $s2.Data.saleId; reason = 'x'; refundMethod = 2; lines = @(@{ saleLineId = $s2Line; quantity = 1; restock = $true }) } $admin).Status
    $r.badMethod = (Send-Return $admin $s2.Data.saleId @(@{ saleLineId = $s2Line; quantity = 1; restock = $true }) 5).Status
    $r.cashRefund = (Send-Return $admin $s2.Data.saleId @(@{ saleLineId = $s2Line; quantity = 1; restock = $true }) 1).Status
    $r.checkRefund = (Send-Return $admin $s2.Data.saleId @(@{ saleLineId = $s2Line; quantity = 1; restock = $true }) 3).Status
    $r.otherRefund = (Send-Return $admin $s2.Data.saleId @(@{ saleLineId = $s2Line; quantity = 1; restock = $true }) 4).Status
    $r.unknownSale = (Send-Return $admin 999999999 @(@{ saleLineId = $s2Line; quantity = 1; restock = $true })).Status
    $r.foreignLine = (Send-Return $admin $s2.Data.saleId @(@{ saleLineId = $rosLine1; quantity = 1; restock = $true })).Status
    $returnKey = New-Key
    $rk1 = Invoke-Api $BaseUrl 'POST' 'StoreReturn' 'SaveReturn' @{ saleId = $s2.Data.saleId; reason = 'Wax Cracked Again'; refundMethod = 2; lines = @(@{ saleLineId = $s2Line; quantity = 1; restock = $false }); idempotencyKey = $returnKey } $admin
    $rk2 = Invoke-Api $BaseUrl 'POST' 'StoreReturn' 'SaveReturn' @{ saleId = $s2.Data.saleId; reason = 'Wax Cracked Again'; refundMethod = 2; lines = @(@{ saleLineId = $s2Line; quantity = 1; restock = $false }); idempotencyKey = $returnKey } $admin
    $rk3 = Invoke-Api $BaseUrl 'POST' 'StoreReturn' 'SaveReturn' @{ saleId = $s2.Data.saleId; reason = 'Wax Cracked Again'; refundMethod = 2; lines = @(@{ saleLineId = $s2Line; quantity = 2; restock = $false }); idempotencyKey = $returnKey } $admin
    $r.replay = "$($rk1.Status) then $($rk2.Status) same return $($rk1.Data.returnId -eq $rk2.Data.returnId) replayed $($rk2.Data.replayed); other values $($rk3.Status)"
    $r.returnsOfTheSale = [int](Get-Scalar "SELECT COUNT(*) FROM Parish.StoreReturn WHERE SaleId = $($s2.Data.saleId)")
    $retActual = ($r.GetEnumerator() | ForEach-Object { "$($_.Key) $($_.Value)" }) -join '; '
    $retExpected = 'staffSave 403; memberSave 403; noReason 400; noLines 400; zeroQuantity 400; noKey 400; badMethod 400; cashRefund 400; checkRefund 400; otherRefund 400; unknownSale 404; foreignLine 404; replay 201 then 201 same return True replayed True; other values 409; returnsOfTheSale 2'
    Add-Case 'P17-29' 'Return refusals and approval: the Staff user and the Member cannot record a refund (403); no reason, no lines, a zero quantity, no key and a method 5 are refused (400), and so are the refund methods Cash (1), Check (3) and Other (4), because the store is online-only and a refund is by Card (2) only; an unknown sale and a line of another sale are 404; the same key repeated answers the first return and records one (2 returns on the sale), other values with the key are 409' $retExpected $retActual ($retActual -eq $retExpected)
    #endregion

    #region P17-30 returns list
    $lAll = Invoke-Api $BaseUrl 'GET' 'StoreReturn' 'GetReturns' $null $admin '?pageNumber=1&pageSize=20'
    $lSale = Invoke-Api $BaseUrl 'GET' 'StoreReturn' 'GetReturns' $null $admin "?saleId=$s1Id&pageNumber=1&pageSize=20"
    $lSearch = Invoke-Api $BaseUrl 'GET' 'StoreReturn' 'GetReturns' $null $pastor '?search=ST-000007&pageNumber=1&pageSize=20'
    $lAsc = Invoke-Api $BaseUrl 'GET' 'StoreReturn' 'GetReturns' $null $admin '?sortBy=amount&sortDescending=false&pageNumber=1&pageSize=20'
    $lPage = Invoke-Api $BaseUrl 'GET' 'StoreReturn' 'GetReturns' $null $admin '?sortBy=number&sortDescending=false&pageNumber=2&pageSize=3'
    $lOld = Invoke-Api $BaseUrl 'GET' 'StoreReturn' 'GetReturns' $null $admin '?dateFrom=2001-01-01&dateTo=2001-12-31&pageNumber=1&pageSize=20'
    $one = Invoke-Api $BaseUrl 'GET' 'StoreReturn' 'GetReturn' $null $admin "?returnId=$($r1.Data.returnId)"
    $oneUnknown = (Invoke-Api $BaseUrl 'GET' 'StoreReturn' 'GetReturn' $null $admin '?returnId=999999999').Status
    $forReturn = Invoke-Api $BaseUrl 'GET' 'StoreReturn' 'GetSaleForReturn' $null $admin '?receiptNumber=ST-000002'
    $forReturnStaff = (Invoke-Api $BaseUrl 'GET' 'StoreReturn' 'GetSaleForReturn' $null $staff '?receiptNumber=ST-000002').Status
    $listActual = "all $($lAll.Data.page.totalCount) refunded $(Format-Money $lAll.Data.totals.refundTotal), newest first $(@($lAll.Data.page.items)[0].returnNumber); sale 1 $($lSale.Data.page.totalCount) refunded $(Format-Money $lSale.Data.totals.refundTotal); pastor search by receipt $($lSearch.Data.page.totalCount); ascending by amount starts at $(Format-Money @($lAsc.Data.page.items)[0].refundAmount); page 2 of 3 holds $(@($lPage.Data.page.items).Count) from $(@($lPage.Data.page.items)[0].returnNumber); an old range $($lOld.Data.page.totalCount); one return $($one.Status) $($one.Data.header.returnNumber) $($one.Data.header.receiptNumber) $($one.Data.header.refundMethodName) $(Format-Money $one.Data.header.refundAmount) by $($one.Data.header.approvedByName) lines $(@($one.Data.lines).Count) restock $($one.Data.lines[0].restock); unknown $oneUnknown; sale for a return $($forReturn.Status) $($forReturn.Data.header.receiptNumber) returnable $($forReturn.Data.lines[0].returnableQuantity) canReturn $($forReturn.Data.header.canReturn); staff $forReturnStaff"
    $listExpected = 'all 8 refunded 41.68, newest first RT-000008; sale 1 3 refunded 24.75; pastor search by receipt 3; ascending by amount starts at 2.97; page 2 of 3 holds 3 from RT-000004; an old range 0; one return 200 RT-000001 ST-000001 Card 5.50 by E2E Admin lines 1 restock True; unknown 404; sale for a return 200 ST-000002 returnable 2 canReturn True; staff 403'
    Add-Case 'P17-30' 'Returns list and detail: paged with the total count and the refund total (8 returns, 41.68), newest first; filters by sale, search by receipt number (the medal sale has 3), sorted by amount and by number, page 2 of 3, a day range; one return with its approver and lines; the sale for a return by receipt number; the Staff user cannot read it' $listExpected $listActual ($listActual -eq $listExpected)
    $sumR = Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSalesSummary' $null $admin "?dateFrom=$today&dateTo=$today"
    $sumRActual = "returns $($sumR.Data.returnsCount) $(Format-Money $sumR.Data.returnsTotal) net $(Format-Money $sumR.Data.netSales)"
    Add-Case 'P17-31' 'Sales summary after the returns: 8 returns of 41.68, net sales 87.22 less 41.68 is 45.54' 'returns 8 41.68 net 45.54' $sumRActual ($sumRActual -eq 'returns 8 41.68 net 45.54')
    $hStatus3 = Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSales' $null $admin '?saleStatus=3&pageNumber=1&pageSize=20'
    $hStatus2 = Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSales' $null $admin '?saleStatus=2&pageNumber=1&pageSize=20'
    $hStatus1 = Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSales' $null $admin '?saleStatus=1&pageNumber=1&pageSize=20'
    Add-Case 'P17-32' 'The history filter by sale status after the returns: Fully Returned 2 (sales 1 and 7), Partially Returned 1 (sale 2), Completed 6' 'fully 2; partly 1; completed 6' "fully $($hStatus3.Data.totalCount); partly $($hStatus2.Data.totalCount); completed $($hStatus1.Data.totalCount)" ("fully $($hStatus3.Data.totalCount); partly $($hStatus2.Data.totalCount); completed $($hStatus1.Data.totalCount)" -eq 'fully 2; partly 1; completed 6')
    #endregion

    #region P17-33 reports
    $daily = Invoke-Api $BaseUrl 'GET' 'StoreSalesReport' 'GetDailySales' $null $admin "?dateFrom=$today&dateTo=$today&pageNumber=1&pageSize=20"
    $day = @($daily.Data.page.items)[0]; $dt = $daily.Data.totals
    $dailyActual = "$($daily.Status) days $($daily.Data.page.totalCount) $($day.reportDate.Substring(0, 10)): sales $($day.salesCount) subtotal $(Format-Money $day.subtotal) discount $(Format-Money $day.discount) tax $(Format-Money $day.tax) total $(Format-Money $day.total) returns $($day.returnsCount) $(Format-Money $day.returnsAmount) net $(Format-Money $day.netSales); totals sales $($dt.salesCount) net $(Format-Money $dt.netSales)"
    $dailyExpected = "200 days 1 ${today}: sales 9 subtotal 88.49 discount 9.20 tax 7.93 total 87.22 returns 8 41.68 net 45.54; totals sales 9 net 45.54"
    Add-Case 'P17-33' 'Daily sales report: one day with 9 sales, subtotal 88.49, discount 9.20, tax 7.93, total 87.22, 8 returns of 41.68 and net sales 45.54; the totals row agrees' $dailyExpected $dailyActual ($dailyActual -eq $dailyExpected)
    $dailyLong = (Invoke-Api $BaseUrl 'GET' 'StoreSalesReport' 'GetDailySales' $null $admin '?dateFrom=2024-01-01&dateTo=2026-01-01&pageNumber=1&pageSize=20').Status
    $dailyNone = Invoke-Api $BaseUrl 'GET' 'StoreSalesReport' 'GetDailySales' $null $admin '?dateFrom=2001-01-01&dateTo=2001-01-31&pageNumber=1&pageSize=20'
    Add-Case 'P17-34' 'Daily report limits: a period longer than 366 days is refused (400); a period with no sale has no days and totals of 0' '400; 0 days, 0 sales' "$dailyLong; $($dailyNone.Data.page.totalCount) days, $($dailyNone.Data.totals.salesCount) sales" ($dailyLong -eq 400 -and $dailyNone.Data.page.totalCount -eq 0 -and $dailyNone.Data.totals.salesCount -eq 0)
    $items = Invoke-Api $BaseUrl 'GET' 'StoreSalesReport' 'GetItemSales' $null $admin "?dateFrom=$today&dateTo=$today&pageNumber=1&pageSize=20"
    $byName = @{}; foreach ($i in @($items.Data.page.items)) { $byName[$i.itemId] = $i }
    $ros = $byName[$rosary]; $med = $byName[$medal]; $can = $byName[$candle]
    $itemsActual = "$($items.Status) items $($items.Data.page.totalCount): rosary sold $($ros.quantitySold) returned $($ros.quantityReturned) net $($ros.netQuantity) amount $(Format-Money $ros.grossAmount) refunded $(Format-Money $ros.refundedAmount) net $(Format-Money $ros.netAmount); medal sold $($med.quantitySold) returned $($med.quantityReturned) net $($med.netQuantity) net amount $(Format-Money $med.netAmount); candle sold $($can.quantitySold) returned $($can.quantityReturned); totals sold $($items.Data.totals.quantitySold) returned $($items.Data.totals.quantityReturned) net $(Format-Money $items.Data.totals.netAmount)"
    $itemsExpected = '200 items 4: rosary sold 4 returned 2 net 2 amount 18.70 refunded 11.00 net 7.70; medal sold 3 returned 3 net 0 net amount 0.00; candle sold 7 returned 2; totals sold 17 returned 8 net 45.54'
    Add-Case 'P17-35' 'Item sales report: per item the quantity sold, returned and net and the amounts (rosary 4 sold for 18.70 with tax, 2 returned for 11.00; medals 3 sold and 3 returned; candles 7 sold and 2 returned); the totals agree with the net sales' $itemsExpected $itemsActual ($itemsActual -eq $itemsExpected)
    $itemsSearch = Invoke-Api $BaseUrl 'GET' 'StoreSalesReport' 'GetItemSales' $null $admin "?dateFrom=$today&dateTo=$today&search=Saint&pageNumber=1&pageSize=20"
    $itemsCat = Invoke-Api $BaseUrl 'GET' 'StoreSalesReport' 'GetItemSales' $null $admin "?dateFrom=$today&dateTo=$today&categoryId=$catGoods&sortBy=sold&sortDescending=true&pageNumber=1&pageSize=2"
    Add-Case 'P17-36' 'Item report filters: a search by name prefix (Saint Medal), the category filter, sorted by quantity sold (candles first) and paged by 2 of 4' 'search 1 Saint Medal; category 4 items, page of 2, first sold 7' "search $($itemsSearch.Data.page.totalCount) $(@($itemsSearch.Data.page.items)[0].itemName.Replace(" $tag", '')); category $($itemsCat.Data.page.totalCount) items, page of $(@($itemsCat.Data.page.items).Count), first sold $(@($itemsCat.Data.page.items)[0].quantitySold)" ("search $($itemsSearch.Data.page.totalCount) $(@($itemsSearch.Data.page.items)[0].itemName.Replace(" $tag", '')); category $($itemsCat.Data.page.totalCount) items, page of $(@($itemsCat.Data.page.items).Count), first sold $(@($itemsCat.Data.page.items)[0].quantitySold)" -eq 'search 1 Saint Medal; category 4 items, page of 2, first sold 7')
    $pay = Invoke-Api $BaseUrl 'GET' 'StoreSalesReport' 'GetPaymentSummary' $null $pastor "?dateFrom=$today&dateTo=$today"
    $payRows = ((@($pay.Data.rows) | ForEach-Object { "$($_.methodName) $($_.paymentsCount)/$(Format-Money $_.received)/$($_.refundsCount)/$(Format-Money $_.refunds)/$(Format-Money $_.net)" }) -join ' | ')
    $payActual = "$($pay.Status) $payRows | totals $($pay.Data.totals.paymentsCount)/$(Format-Money $pay.Data.totals.received)/$($pay.Data.totals.refundsCount)/$(Format-Money $pay.Data.totals.refunds)/$(Format-Money $pay.Data.totals.net)"
    $payExpected = '200 Cash 6/51.74/0/0.00/51.74 | Card 2/28.88/8/41.68/-12.80 | Check 1/3.30/0/0.00/3.30 | Other 1/3.30/0/0.00/3.30 | totals 10/87.22/8/41.68/45.54'
    Add-Case 'P17-37' 'Payment summary by method (always four rows): cash received 51.74 (the payments of 57.05 less 5.31 of change) and nothing refunded, card 28.88 received and all 8 refunds (41.68) refunded because every refund is by Card (so the card net is negative, -12.80, as cash sales were refunded to the card), one check and one Other payment; the totals are 87.22 received, 41.68 refunded and 45.54 net, the same as the sales summary' $payExpected $payActual ($payActual -eq $payExpected)
    #endregion

    #region P17-38 exports
    $r = [ordered]@{}
    $exports = @(@('StoreSale', 'ExportSales', ''), @('StoreReturn', 'ExportReturns', ''), @('StoreSalesReport', 'ExportDailySales', "?dateFrom=$today&dateTo=$today"), @('StoreSalesReport', 'ExportItemSales', "?dateFrom=$today&dateTo=$today"), @('StoreSalesReport', 'ExportPaymentSummary', "?dateFrom=$today&dateTo=$today"))
    foreach ($e in $exports)
    {
        $x = Invoke-Download $BaseUrl $e[0] $e[1] $e[2] $admin
        $r[$e[1]] = "$($x.Status) $(if ($x.Bytes.Length -gt 1) { [Text.Encoding]::ASCII.GetString($x.Bytes[0..1]) }) $(if ($x.Type -like '*spreadsheetml*') { 'xlsx' } else { $x.Type })"
    }
    $r.memberExport = (Invoke-Download $BaseUrl 'StoreSale' 'ExportSales' '' $tokens.member).Status
    $r.staffSalesExport = (Invoke-Download $BaseUrl 'StoreSale' 'ExportSales' '' $staff).Status
    $r.staffReturnsExport = (Invoke-Download $BaseUrl 'StoreReturn' 'ExportReturns' '' $staff).Status
    $r.staffReportExport = (Invoke-Download $BaseUrl 'StoreSalesReport' 'ExportDailySales' '' $staff).Status
    $exportActual = ($r.GetEnumerator() | ForEach-Object { "$($_.Key) $($_.Value)" }) -join '; '
    $exportExpected = 'ExportSales 200 PK xlsx; ExportReturns 200 PK xlsx; ExportDailySales 200 PK xlsx; ExportItemSales 200 PK xlsx; ExportPaymentSummary 200 PK xlsx; memberExport 403; staffSalesExport 200; staffReturnsExport 403; staffReportExport 403'
    Add-Case 'P17-38' 'Exports of the sales, the returns and the three reports are .xlsx files (PK); the Member gets 403, the Staff user may export sales (120) but not returns or reports (403)' $exportExpected $exportActual ($exportActual -eq $exportExpected)
    #endregion

    #region P17-39 isolation
    $r = [ordered]@{}
    $r.getSale = (Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSale' $null $other "?saleId=$s1Id").Status
    $r.getReceipt = (Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSale' $null $other '?receiptNumber=ST-000001').Status
    $r.history = (Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSales' $null $other '?pageNumber=1&pageSize=20').Data.totalCount
    $r.returns = (Invoke-Api $BaseUrl 'GET' 'StoreReturn' 'GetReturns' $null $other '?pageNumber=1&pageSize=20').Data.page.totalCount
    $r.oneReturn = (Invoke-Api $BaseUrl 'GET' 'StoreReturn' 'GetReturn' $null $other "?returnId=$($r1.Data.returnId)").Status
    $r.returnOfOther = (Send-Return $other $s2.Data.saleId @(@{ saleLineId = $s2Line; quantity = 1; restock = $true })).Status
    $r.summary = (Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSalesSummary' $null $other "?dateFrom=$today&dateTo=$today").Data.salesCount
    $r.daily = (Invoke-Api $BaseUrl 'GET' 'StoreSalesReport' 'GetDailySales' $null $other "?dateFrom=$today&dateTo=$today&pageNumber=1&pageSize=20").Data.page.totalCount
    $r.itemOptions = @((Invoke-Api $BaseUrl 'GET' 'StoreSale' 'SearchSaleItems' $null $other '').Data).Count
    $r.members = @((Invoke-Api $BaseUrl 'GET' 'StoreSale' 'SearchSaleMembers' $null $other '?search=Mary').Data).Count
    $r.ownMembers = @((Invoke-Api $BaseUrl 'GET' 'StoreSale' 'SearchSaleMembers' $null $admin '?search=Mary').Data).Count
    $r.otherSettings = (Invoke-Api $BaseUrl 'GET' 'StoreSaleSetting' 'GetSalesSettings' $null $other).Data.receiptPrefix
    $isoActual = ($r.GetEnumerator() | ForEach-Object { "$($_.Key) $($_.Value)" }) -join '; '
    $isoExpected = 'getSale 404; getReceipt 404; history 0; returns 0; oneReturn 404; returnOfOther 404; summary 0; daily 0; itemOptions 0; members 0; ownMembers 1; otherSettings R'
    Add-Case 'P17-39' "Isolation: parish two's administrator cannot read a sale or a return of parish one (404 by id and by receipt number), cannot return against it (404), sees an empty history, returns list, summary, daily report, item and member search, and has its own default settings (prefix R); the member search of parish one finds Mary" $isoExpected $isoActual ($isoActual -eq $isoExpected)
    #endregion

    #region P17-40 immutability
    $r = [ordered]@{}
    $immCases = [ordered]@{
        updateTotal = "UPDATE Parish.StoreSale SET Notes = N'changed' WHERE Id = $s1Id"; deleteSale = "DELETE FROM Parish.StoreSale WHERE Id = $s1Id"
        updateLine = "UPDATE Parish.StoreSaleLine SET UnitPrice = 1 WHERE SaleId = $s1Id"; deleteLine = "DELETE FROM Parish.StoreSaleLine WHERE SaleId = $s1Id"
        updatePayment = "UPDATE Parish.StoreSalePayment SET Amount = 1 WHERE SaleId = $s1Id"; deletePayment = "DELETE FROM Parish.StoreSalePayment WHERE SaleId = $s1Id"
        updateReturn = "UPDATE Parish.StoreReturn SET RefundAmount = 1 WHERE Id = $($r1.Data.returnId)"; deleteReturn = "DELETE FROM Parish.StoreReturn WHERE Id = $($r1.Data.returnId)"
        updateReturnLine = "UPDATE Parish.StoreReturnLine SET Quantity = 9 WHERE ReturnId = $($r1.Data.returnId)"; deleteReturnLine = "DELETE FROM Parish.StoreReturnLine WHERE ReturnId = $($r1.Data.returnId)"
    }
    foreach ($name in $immCases.Keys)
    {
        $err = try { Invoke-Sql $immCases[$name]; 'no error' } catch { $_.Exception.Message }
        $r[$name] = [bool]($err -match 'Cannot Be Changed|Cannot Be Deleted')
    }
    $after = Get-Scalar "SELECT CONCAT((SELECT Total FROM Parish.StoreSale WHERE Id = $s1Id), '|', (SELECT COUNT(*) FROM Parish.StoreSaleLine WHERE SaleId = $s1Id), '|', (SELECT COUNT(*) FROM Parish.StoreSalePayment WHERE SaleId = $s1Id), '|', (SELECT RefundAmount FROM Parish.StoreReturn WHERE Id = $($r1.Data.returnId)))"
    $immActual = (($r.GetEnumerator() | ForEach-Object { "$($_.Key) $($_.Value)" }) -join '; ') + "; unchanged $after"
    $immExpected = ((@('updateTotal', 'deleteSale', 'updateLine', 'deleteLine', 'updatePayment', 'deletePayment', 'updateReturn', 'deleteReturn', 'updateReturnLine', 'deleteReturnLine') | ForEach-Object { "$_ True" }) -join '; ') + '; unchanged 24.75|2|1|5.50'
    Add-Case 'P17-40' 'Immutability: a direct UPDATE or DELETE of a posted sale, a sale line, a payment, a return or a return line is refused by its trigger, and the rows are unchanged' $immExpected $immActual ($immActual -eq $immExpected)
    #endregion

    #region P17-41 return period
    $oldId = [long](Get-Scalar "INSERT INTO Parish.StoreSale (ParishId, ReceiptNumber, SaleDate, Subtotal, TaxRate, TaxAmount, Total, AmountPaid, ChangeDue, Currency) VALUES ($parishId, N'OLD-$tag', DATEADD(DAY, -60, '$today'), 5, 10, 0.5, 5.5, 5.5, 0, N'USD'); SELECT CAST(SCOPE_IDENTITY() AS bigint);")
    $oldLine = [long](Get-Scalar "INSERT INTO Parish.StoreSaleLine (SaleId, ParishId, ItemId, ItemName, Quantity, UnitPrice, LineSubtotal, TaxAmount, LineTotal) VALUES ($oldId, $parishId, $rosary, N'Wooden Rosary', 1, 5, 5, 0.5, 5.5); SELECT CAST(SCOPE_IDENTITY() AS bigint);")
    $oldGet = Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSale' $null $admin "?saleId=$oldId"
    $oldReturn = Send-Return $admin $oldId @(@{ saleLineId = $oldLine; quantity = 1; restock = $true })
    $rosaryAfterRefusal = Get-Quantity $rosary
    $noLimit = Invoke-Api $BaseUrl 'POST' 'StoreSaleSetting' 'SaveSalesSettings' @{ taxRate = 10; receiptPrefix = 'ST'; receiptFooter = 'Thank You For Your Support'; staffMaxDiscountPercent = 10 } $admin
    $noLimitGet = Invoke-Api $BaseUrl 'GET' 'StoreSaleSetting' 'GetSalesSettings' $null $admin
    $oldReturn2 = Send-Return $admin $oldId @(@{ saleLineId = $oldLine; quantity = 1; restock = $true })
    $periodActual = "sale is 60 days old: canReturn $($oldGet.Data.header.canReturn), allowed until $($oldGet.Data.header.returnAllowedUntil.Substring(0, 10)); return $($oldReturn.Status) $($oldReturn.Message) (rosary $rosaryAfterRefusal); with no limit saved $($noLimit.Status), period read back '$($noLimitGet.Data.returnPeriodDays)', return $($oldReturn2.Status) $($oldReturn2.Data.returnNumber) refund $(Format-Money $oldReturn2.Data.refundAmount)"
    $allowed = [DateTime]::ParseExact($today, 'yyyy-MM-dd', $null).AddDays(-30).ToString('yyyy-MM-dd')
    $periodExpected = "sale is 60 days old: canReturn False, allowed until $allowed; return 422 The Return Period For This Sale Has Passed. (rosary 18); with no limit saved 200, period read back '', return 201 RT-000009 refund 5.50"
    Add-Case 'P17-41' 'Return period: a sale 60 days old (a row inserted directly, since a posted sale cannot be back-dated) is past the 30 day period: the receipt says it cannot be returned and the return is refused (422); after the Admin saves the period as no limit the same return is accepted (5.50)' $periodExpected $periodActual ($periodActual -eq $periodExpected)
    #endregion

    #region P17-42 concurrency
    $last = Add-Item $admin $catGoods "Last Units $tag" 3 2.00
    $clients = @(); $tasks = @()
    foreach ($n in 1..2)
    {
        $client = New-Object System.Net.Http.HttpClient
        $client.DefaultRequestHeaders.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $admin)
        $json = (@{ lines = @((New-Line $last 2)); payments = @((New-Pay 1 4.40)); idempotencyKey = (New-Key) } | ConvertTo-Json -Compress -Depth 6)
        $clients += $client
        $tasks += $client.PostAsync("$BaseUrl/api/v1/StoreSale/SaveSale", (New-Object System.Net.Http.StringContent($json, [Text.Encoding]::UTF8, 'application/json')))
    }
    foreach ($task in $tasks) { $task.Wait() }
    $statuses = @($tasks | ForEach-Object { [int]$_.Result.StatusCode } | Sort-Object)
    $clients | ForEach-Object { $_.Dispose() }
    Add-Case 'P17-42' 'Concurrency: two sales of 2 units submitted at the same moment on 3 units: exactly one succeeds (201) and the other is refused (422), the quantity ends at 1, never negative, and one Sale movement was posted' '201,422; quantity 1; 1 sale movement' "$($statuses -join ','); quantity $(Get-Quantity $last); $(Get-MovementCount $last 6) sale movement" (($statuses -join ',') -eq '201,422' -and (Get-Quantity $last) -eq 1 -and (Get-MovementCount $last 6) -eq 1)
    #endregion

    #region P17-43 messages
    $bad = @($messages | Where-Object { $_ -and ($_ -cnotmatch '^[A-Z0-9]' -or -not $_.EndsWith('.')) } | Select-Object -Unique)
    Add-Case 'P17-43' "Messages: every message the API wrote for a sale, a return or a setting ($($messages.Count) seen) starts with a capital letter and ends with a period (the shared texts are sentence case, the Parish texts Title Case)" '0 messages that are not' "$($bad.Count) $($bad -join ' | ')" ($bad.Count -eq 0)
    #endregion
}
catch
{
    Add-Case 'P17-STOP' 'The script ran to the end without an error' 'no error' "stopped: $($_.Exception.Message) (line $($_.InvocationInfo.ScriptLineNumber))" $false
}
finally
{
    #region Cleanup
    Stop-Api
    $cleanup = @"
EXEC sys.sp_set_session_context @key = N'StoreLedgerPurge', @value = 1;
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DECLARE @Parishes TABLE (Id int PRIMARY KEY); INSERT INTO @Parishes SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM Parish.StoreReturnLine WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreReturn WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreSalePayment WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreSaleLine WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreSale WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreNumberSequence WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreSalesSetting WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreStockMovement WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreItemLog WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE i FROM Parish.StoreItemImage AS i INNER JOIN Parish.StoreItem AS s ON s.Id = i.ItemId WHERE s.ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreItem WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreCategory WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreHour WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreSetting WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.ModuleRight WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.Member WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.Family WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM dbo.Role WHERE Name LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.StoreCategory WHERE Name LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.StoreItem WHERE Name LIKE N'%$tag')
     + (SELECT COUNT(*) FROM Parish.StoreSetting WHERE StoreName LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.StoreSale WHERE ReceiptNumber LIKE N'OLD-$tag')
     + (SELECT COUNT(*) FROM Parish.Member WHERE Code LIKE N'$tag-%') + (SELECT COUNT(*) FROM Parish.Family WHERE Code LIKE N'$tag-%') AS varchar(12));
"@
    $left = ''
    foreach ($attempt in 1..6)
    {
        try { $left = Get-Scalar $cleanup; break } catch { $left = "cleanup failed: $($_.Exception.Message)"; Start-Sleep -Seconds (5 * $attempt) }
    }
    $rowsLeft = Get-Scalar 'SELECT CONCAT((SELECT COUNT(*) FROM Parish.StoreSale), (SELECT COUNT(*) FROM Parish.StoreReturn), (SELECT COUNT(*) FROM Parish.StoreSalePayment), (SELECT COUNT(*) FROM Parish.StoreSaleLine))'
    Add-Case 'P17-99' 'Cleanup: the test diocese, parishes, role, accounts, family, members, categories, items, sales, lines, payments, returns, sequences, movements, history and settings are removed; the sales tables of the other parishes are untouched' '0 rows left' "$left rows left; $rowsLeft (sales, returns, payments and lines of other parishes, concatenated)" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-List Id, Status, Case, Expected, Actual | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
