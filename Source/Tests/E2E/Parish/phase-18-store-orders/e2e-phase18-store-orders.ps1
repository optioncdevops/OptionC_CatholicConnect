# End-to-end checks of the member shopping of the Virtual Store of the Parish portal (Parish phase 18, scripts 583 to 585: feature 123 Store Orders, feature 124 Store Shopping, the order
# settings on 118): the rights by role, the order settings and their validation, ordering switched off (every write refused with the -31 message, the reads still answer), a user with no
# member row, the cart (save, change, remove, limits, clear, totals with tax), placing an order that reserves stock (the catalogue and the New Sale item search show the available quantity),
# over-reservation, the repeated submission key, an item that can no longer be ordered, the limit of open orders, cancellation by the member and by the office (stock released), the status
# steps and the refused backward moves, the completion at pickup (one receipt, stock deducted once, the Phase B sale and ledger, an underpayment refused, a replay), the extension of a hold,
# the expiry of an order whose hold has passed, My Orders, My Receipts and My Returns (the caller's own rows only, another member's order is 404), the isolation between two parishes and
# the Title Case of every message, against a Parish API this script starts itself and the development database.
# THE STORE IS ONLINE-ONLY: members pay by card online, nothing is paid at hand-over. An order is placed with payment mode 2 (the default) and starts Awaiting Payment (status 12, held for the
# payment minutes); the script pays it by playing the payment provider (Start Payment, then a signed callback, the Fake gateway) before the office can confirm, pack, ready or complete it. Complete
# Order of a paid order takes no payment form (a cash form is refused, -29) and posts one Card sale; an unpaid order cannot be completed (409). Changes of this rework: E18-25 and E18-26 to E18-29
# complete a paid order with no cash (the underpaid and no payment cases are replaced by the refused cash form), E18-34 no longer extends a hold (Extend Hold is refused, 409, for an order that is
# awaiting payment or paid), E18-35 expires an order that is awaiting payment, E18-38 (new) pays the first order, E18-39 (new) checks the online-only rules (pay at hand-over 400, pay at pickup
# setting 400, the default is Awaiting Payment).
# Usage (nothing has to be running; the script builds the Parish API into a temporary folder, starts it on a free port with the Fake payment provider and a random callback secret, and stops it again):
#   powershell -File e2e-phase18-store-orders.ps1 [-ApiOutput <folder of a built Parish API>] [-Port 0]
# The expiry worker of the API is switched off; the script moves the hold of one order into the past and runs the same procedure the worker runs (Parish.usp_StoreOrder_Manage action 10, for the
# test parish only). The API process gets its secrets (the callback secret and the merchant key pass phrase, random, 40 characters) only through its environment; they are never printed.
# The database connection is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString), from the environment variable
# ConnectionStrings__ConnString (the same name the API reads) or from the Development appsettings of the API; nothing secret is printed or written. The script creates a fictional diocese (Hawaii time zone) with two parishes, a role
# of parish one without a right on the store, an administrator, a pastor (no member row), a staff user, two members (one is an associate pastor), a user without a right of parish one and
# an administrator of parish two who is also a member there, e-mails ending @e2e.catholicconnect.local, one random password generated here, and removes everything it created in the
# finally block, the orders, sales, returns and ledger rows included (the clean-up session sets SESSION_CONTEXT 'StoreLedgerPurge'). No existing row is changed. The default rights of
# scripts 578, 580 and 585 apply (Admin, Pastor and Staff Read/Write on 123; Admin, Pastor, Staff, Associate Pastor and Member Read/Write on 124; Admin on 118).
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
if (-not $connection)
{
    $development = Join-Path $project 'appsettings.Development.json'
    if (Test-Path $development) { $connection = (Get-Content $development -Raw | ConvertFrom-Json).ConnectionStrings.ConnString }
}
if (-not $connection) { throw 'The connection string is neither in the user-secrets of the Parish API project, nor in ConnectionStrings__ConnString, nor in the Development appsettings.' }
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

function Add-Compare([string]$id, [string]$case, [string]$expected, [string]$actual) { Add-Case $id $case $expected $actual ($actual -eq $expected) }

function Join-Result($map) { return ($map.GetEnumerator() | ForEach-Object { "$($_.Key) $($_.Value)" }) -join '; ' }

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

function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}

function New-Key { return [guid]::NewGuid().ToString() }

function Format-Money($value) { return ([decimal]$value).ToString('0.00', [Globalization.CultureInfo]::InvariantCulture) }

function Add-Category([string]$token, [string]$name) { return [int](Invoke-Api $BaseUrl 'POST' 'StoreCategory' 'SaveStoreCategory' @{ name = $name; isInUse = $true } $token).Data }

# A published item (members can only order published items).
function Add-Item([string]$token, [int]$categoryId, [string]$name, [int]$quantity, $price = $null)
{
    $body = @{ categoryId = $categoryId; name = $name; quantity = $quantity; publishAfterSave = $true }
    if ($null -ne $price) { $body['price'] = $price }
    return [int](Invoke-Api $BaseUrl 'POST' 'StoreItem' 'SaveStoreItem' $body $token).Data
}

# "physical/reserved" of an item as the database holds it.
function Get-Stock([int]$itemId) { return Get-Scalar "SELECT CONCAT(Quantity, '/', ReservedQuantity) FROM Parish.StoreItem WHERE Id = $itemId" }

function Get-MovementCount([int]$itemId, [int]$type) { return [int](Get-Scalar "SELECT COUNT(*) FROM Parish.StoreStockMovement WHERE ItemId = $itemId AND MovementType = $type") }

function New-Line([int]$itemId, [int]$quantity) { return @{ itemId = $itemId; quantity = $quantity } }

function New-Pay([int]$method, $amount) { return @{ method = $method; amount = $amount } }

function Set-Cart([string]$token, [int]$itemId, [int]$quantity) { return Invoke-Api $BaseUrl 'POST' 'StoreShop' 'SaveCartLine' @{ itemId = $itemId; quantity = $quantity } $token }

# Place an order: no payment mode is sent (the default is 2, pay online, the only one the store accepts); the order starts Awaiting Payment (12).
function Send-Place([string]$token, [string]$key = '', [string]$notes = '', $mode = $null)
{
    if (-not $key) { $key = New-Key }
    $body = @{ idempotencyKey = $key }
    if ($notes) { $body['notes'] = $notes }
    if ($null -ne $mode) { $body['paymentMode'] = $mode }
    return Invoke-Api $BaseUrl 'POST' 'StoreShop' 'PlaceOrder' $body $token
}

function Get-Hmac([string]$text)
{
    $hmac = New-Object System.Security.Cryptography.HMACSHA256 (, [Text.Encoding]::UTF8.GetBytes($script:callbackSecret))
    $hash = $hmac.ComputeHash([Text.Encoding]::UTF8.GetBytes($text)); $hmac.Dispose()
    return (($hash | ForEach-Object { $_.ToString('x2') }) -join '')
}

# The signed callback, as the provider sends it: the body is JSON, the header is the hex HMAC-SHA256 of the exact body bytes.
function Send-Callback([int]$attemptId, [int]$status, [int]$partner)
{
    $body = ([ordered]@{ providerReference = "FAKE-$attemptId"; paymentId = $attemptId; partnerUserId = $partner; paymentStatusId = $status } | ConvertTo-Json -Compress)
    $arguments = @{ Uri = "$script:BaseUrl/api/v1/StorePaymentCallback/Callback"; Method = 'POST'; Headers = @{ 'X-Payment-Signature' = (Get-Hmac $body) }; UseBasicParsing = $true; Body = [Text.Encoding]::UTF8.GetBytes($body); ContentType = 'application/json' }
    try
    {
        $response = Invoke-WebRequest @arguments
        return ConvertTo-Answer ([int]$response.StatusCode) $response.Content 'POST'
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        return ConvertTo-Answer ([int]$failure.StatusCode) ((New-Object System.IO.StreamReader($failure.GetResponseStream())).ReadToEnd()) 'POST'
    }
}

# Pay an order awaiting payment the way the provider does: Start Payment (the member), then a signed Funded callback (status 3) for the stored total. Returns the callback answer.
function Use-Payment([string]$token, [long]$orderId, [int]$partner)
{
    $started = Invoke-Api $BaseUrl 'POST' 'StoreShop' 'StartPayment' @{ orderId = $orderId; idempotencyKey = (New-Key) } $token
    return Send-Callback ([int]$started.Data.attemptId) 3 $partner
}

# Place one order of the caller's cart and pay it online: returns the order id, its number and the callback answer.
function New-PaidOrder([string]$token, [int]$partner, [int]$itemId, [int]$quantity)
{
    Set-Cart $token $itemId $quantity | Out-Null
    $placed = Send-Place $token
    $orderId = [long]$placed.Data.orderId
    $callback = Use-Payment $token $orderId $partner
    return [pscustomobject]@{ OrderId = $orderId; Number = [string]$placed.Data.orderNumber; Callback = $callback }
}

function Get-OrderPay([long]$orderId) { return Get-Scalar "SELECT CONCAT(Status, '|', PaymentMode, '|', PaymentStatus, '|', PaidAmount) FROM Parish.StoreOrder WHERE Id = $orderId" }
function Get-HistoryNotes([long]$orderId) { return (Invoke-Sql "SELECT ISNULL(STRING_AGG(Note, '|') WITHIN GROUP (ORDER BY Id), '-') FROM Parish.StoreOrderStatusHistory WHERE OrderId = $orderId" | Where-Object { $_ -and $_.Trim() } | Select-Object -Last 1) }

function Send-PaySettings([string]$token, $enabled, $atPickup = $false, $hold = 30) { return Invoke-Api $BaseUrl 'POST' 'StorePaymentOffice' 'SavePaymentSettings' @{ onlinePaymentEnabled = $enabled; allowPayAtPickup = $atPickup; paymentHoldMinutes = $hold } $token }

# Merchant account (the key is write-only) and online payment on, no pay at pickup, a 30 minute hold.
function Enable-OnlinePayment([string]$token, [int]$orgId = 501, [string]$suffix = "")
{
    $account = Invoke-Api $BaseUrl 'POST' 'StorePaymentOffice' 'SavePaymentAccount' @{ providerOrganizationId = $orgId; orgKey = "$($script:merchantKey)$suffix"; appKey = "ak-$($script:merchantKey)$suffix"; isActive = $true; isCardEnabled = $true } $token
    $settings = Send-PaySettings $token $true $false 30
    return "$($account.Status) $($settings.Status)"
}

function Send-Status([string]$token, [long]$orderId, [int]$to) { return Invoke-Api $BaseUrl 'POST' 'StoreOrder' 'ChangeOrderStatus' @{ orderId = $orderId; toStatus = $to } $token }

function Send-Complete([string]$token, [long]$orderId, $payments, [string]$key = '')
{
    if (-not $key) { $key = New-Key }
    return Invoke-Api $BaseUrl 'POST' 'StoreOrder' 'CompleteOrder' @{ orderId = $orderId; payments = @($payments); idempotencyKey = $key } $token
}

function Send-OfficeCancel([string]$token, [long]$orderId, [string]$reason = 'Item Not Available Any More') { return Invoke-Api $BaseUrl 'POST' 'StoreOrder' 'CancelOrder' @{ orderId = $orderId; reason = $reason } $token }

function Send-MemberCancel([string]$token, [long]$orderId) { return Invoke-Api $BaseUrl 'POST' 'StoreShop' 'CancelMyOrder' @{ orderId = $orderId; reason = 'Changed My Mind' } $token }

function Get-MyOrder([string]$token, [long]$orderId) { return Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyOrder' $null $token "?orderId=$orderId" }

function Get-OfficeOrder([string]$token, [long]$orderId) { return Invoke-Api $BaseUrl 'GET' 'StoreOrder' 'GetOrder' $null $token "?orderId=$orderId" }

function Get-OrderState([long]$orderId) { return Get-Scalar "SELECT CONCAT(Status, '/', ISNULL(CancelSource, 0)) FROM Parish.StoreOrder WHERE Id = $orderId" }

function Save-OrderSettings([string]$token, [bool]$enabled, [int]$hours = 48, [int]$maxOpen = 5, [int]$maxLines = 3, $pickup = 'Collect At The Parish Office')
{
    $body = @{ orderingEnabled = $enabled; reservationHours = $hours; maxOpenOrdersPerMember = $maxOpen; maxLinesPerOrder = $maxLines }
    if ($null -ne $pickup) { $body['pickupInstructions'] = $pickup }
    return Invoke-Api $BaseUrl 'POST' 'StoreOrderSetting' 'SaveOrderSettings' $body $token
}

# Available quantity of the items of a category as the member catalogue (admin view) and the New Sale item search answer it.
function Get-Available([string]$token, [int]$categoryId, [int]$itemId)
{
    $catalog = Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogItems' $null $token "?categoryId=$categoryId&pageNumber=1&pageSize=50"
    $sale = Invoke-Api $BaseUrl 'GET' 'StoreSale' 'SearchSaleItems' $null $token "?categoryId=$categoryId"
    $c = @($catalog.Data.items | Where-Object { $_.id -eq $itemId })[0]
    $s = @($sale.Data | Where-Object { $_.itemId -eq $itemId })[0]
    return "catalogue $($c.quantity), new sale $($s.quantity)"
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
$tag = "p18$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$pass = New-Password
$callbackSecret = New-Secret; $passPhrase = New-Secret; $merchantKey = "mk-$tag-$(New-Secret)"; $BaseUrl = ''
$mail = @{ admin = "$tag.admin$domain"; pastor = "$tag.pastor$domain"; staff = "$tag.staff$domain"; member = "$tag.member$domain"; none = "$tag.none$domain"; assoc = "$tag.assoc$domain"; admin2 = "$tag.admin2$domain" }

try
{
    #region Build and start the API
    if ($ApiOutput) { $apiDir = (Resolve-Path $ApiOutput).Path }
    else
    {
        $apiDir = Join-Path $env:TEMP 'cc-e2e18-api'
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
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, IsDeleted) VALUES
 (@ParishId, @F1, (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.member)'), N'$tag-M1', N'Mary', N'Testmember', '1990-06-15', 1, 1, 1, N'5550001111', 1, 0),
 (@ParishId, @F1, (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.assoc)'), N'$tag-M3', N'Anna', N'Associate', '1985-03-20', 1, 1, 1, N'5550001222', 1, 0),
 (@Parish2Id, @F2, (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.admin2)'), N'$tag-M2', N'Oto', N'Othermember', '1980-01-01', 0, 1, 1, N'5550009111', 1, 0);
SELECT CONCAT(@ParishId, '|', @Parish2Id, '|', @NoneRoleId, '|', (SELECT UserId FROM Parish.Member WHERE Code = N'$tag-M1'), '|', (SELECT UserId FROM Parish.Member WHERE Code = N'$tag-M3'), '|', (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.admin)'), '|', (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.admin2)'));
"@
    $ids = (Get-Scalar $setup).Split('|')
    $parishId = [int]$ids[0]; $parish2Id = [int]$ids[1]; $adminUserId = [int]$ids[5]; $memberUserId = [int]$ids[3]; $assocUserId = [int]$ids[4]; $admin2UserId = [int]$ids[6]

    $tokens = @{}; $codes = @()
    foreach ($who in @('admin', 'pastor', 'staff', 'member', 'none', 'assoc', 'admin2'))
    {
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $pass } ''
        $tokens[$who] = $s.Data.token
        $codes += $s.Status
    }
    Add-Compare 'E18-01' 'Setup: the administrator, the pastor (no member row), the staff user, the member, the associate pastor (a member too), the user without a right and the administrator of parish two (a member there) sign in' '200 x7' ($codes -join ', ' -replace '(200(, )?){7}', '200 x7')
    $admin = $tokens.admin; $pastor = $tokens.pastor; $staff = $tokens.staff; $member = $tokens.member; $assoc = $tokens.assoc; $other = $tokens.admin2
    #endregion

    #region E18-02 rights
    $r = [ordered]@{}
    $r.noToken = (Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetShopOptions' $null '').Status
    foreach ($who in @('admin', 'pastor', 'staff', 'member', 'assoc', 'none')) { $r["${who}Shop"] = (Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetShopOptions' $null $tokens[$who]).Status }
    foreach ($who in @('admin', 'pastor', 'staff', 'member', 'assoc', 'none')) { $r["${who}Orders"] = (Invoke-Api $BaseUrl 'GET' 'StoreOrder' 'GetOrders' $null $tokens[$who] '?pageNumber=1&pageSize=5').Status }
    $r.memberSummary = (Invoke-Api $BaseUrl 'GET' 'StoreOrder' 'GetOrderSummary' $null $member).Status
    $r.memberStatus = (Send-Status $member 1 2).Status
    $r.assocCancel = (Send-OfficeCancel $assoc 1).Status
    $r.noneCart = (Set-Cart $tokens.none 1 1).Status
    foreach ($who in @('admin', 'pastor', 'staff', 'member', 'none')) { $r["${who}Settings"] = (Invoke-Api $BaseUrl 'GET' 'StoreOrderSetting' 'GetOrderSettings' $null $tokens[$who]).Status }
    $r.staffSave = (Save-OrderSettings $staff $true).Status
    $r.pastorSave = (Save-OrderSettings $pastor $true).Status
    $rightsExpected = 'noToken 401; adminShop 200; pastorShop 200; staffShop 200; memberShop 200; assocShop 200; noneShop 403; adminOrders 200; pastorOrders 200; staffOrders 200; memberOrders 403; assocOrders 403; noneOrders 403; memberSummary 403; memberStatus 403; assocCancel 403; noneCart 403; adminSettings 200; pastorSettings 403; staffSettings 403; memberSettings 403; noneSettings 403; staffSave 403; pastorSave 403'
    Add-Compare 'E18-02' 'Rights: no token (401); the shop (124) for the Admin, Pastor, Staff, Member and Associate Pastor (200) but not for a role without the right (403, a cart write included); the order queue (123) for the Admin, Pastor and Staff only (the Member, the Associate Pastor and the role without the right get 403 on a read and on a write); the order settings (118) for the Admin only' $rightsExpected (Join-Result $r)
    #endregion

    #region E18-03 and E18-04 order settings
    $d = Invoke-Api $BaseUrl 'GET' 'StoreOrderSetting' 'GetOrderSettings' $null $admin
    Add-Compare 'E18-03' 'Order settings of a parish that never saved them: the defaults (ordering off, hold 48 hours, 5 open orders per member, 30 lines per order, no pickup instructions)' '200 enabled False hours 48 open 5 lines 30 pickup ' "$($d.Status) enabled $($d.Data.orderingEnabled) hours $($d.Data.reservationHours) open $($d.Data.maxOpenOrdersPerMember) lines $($d.Data.maxLinesPerOrder) pickup $($d.Data.pickupInstructions)"
    $r = [ordered]@{}
    $r.hours0 = (Save-OrderSettings $admin $true 0).Status
    $r.hours721 = (Save-OrderSettings $admin $true 721).Status
    $r.open0 = (Save-OrderSettings $admin $true 48 0).Status
    $r.open51 = (Save-OrderSettings $admin $true 48 51).Status
    $r.lines0 = (Save-OrderSettings $admin $true 48 5 0).Status
    $r.lines101 = (Save-OrderSettings $admin $true 48 5 101).Status
    $r.pickupLong = (Save-OrderSettings $admin $true 48 5 3 ('x' * 501)).Status
    $stillOff = (Invoke-Api $BaseUrl 'GET' 'StoreOrderSetting' 'GetOrderSettings' $null $admin).Data.orderingEnabled
    $r.stillOff = $stillOff
    Add-Compare 'E18-04' 'Order settings validation: 0 and 721 hours, 0 and 51 open orders, 0 and 101 lines and 501 characters of pickup instructions are refused (400) and nothing is saved' 'hours0 400; hours721 400; open0 400; open51 400; lines0 400; lines101 400; pickupLong 400; stillOff False' (Join-Result $r)
    #endregion

    #region Store, items, sales settings
    Invoke-Api $BaseUrl 'POST' 'StoreSaleSetting' 'SaveSalesSettings' @{ taxRate = 10; receiptPrefix = 'ST'; returnPeriodDays = 30; staffMaxDiscountPercent = 10 } $admin | Out-Null
    Invoke-Api $BaseUrl 'POST' 'StoreSetting' 'SaveStoreSetting' @{ isEnabled = $true; storeName = "Store $tag"; showQuantity = $true; showPrices = $true; currency = 'USD'; staleAfterDays = 30; hours = @() } $admin | Out-Null
    $catGoods = Add-Category $admin "Goods $tag"
    $rosary = Add-Item $admin $catGoods "Wooden Rosary $tag" 20 5.00
    $bible = Add-Item $admin $catGoods "Holy Bible $tag" 10 12.50
    $candle = Add-Item $admin $catGoods "Votive Candle $tag" 100 3.00
    $scarce = Add-Item $admin $catGoods "Scarce Card $tag" 2 2.00
    $retired = Add-Item $admin $catGoods "Retired Card $tag" 5 1.00
    $payOn = Enable-OnlinePayment $admin
    #endregion

    #region E18-05 ordering off
    $r = [ordered]@{}
    $save = Set-Cart $member $rosary 1
    $r.saveLine = "$($save.Status) $($save.Message)"
    $clear = Invoke-Api $BaseUrl 'POST' 'StoreShop' 'ClearCart' $null $member
    $r.clearCart = "$($clear.Status) $($clear.Message)"
    $place = Send-Place $member
    $r.placeOrder = "$($place.Status) $($place.Message)"
    $o = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetShopOptions' $null $member
    $r.options = "$($o.Status) enabled $($o.Data.orderingEnabled) member $($o.Data.hasMemberProfile)"
    $r.cart = (Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetCart' $null $member).Status
    $r.myOrders = "$((Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyOrders' $null $member '?pageNumber=1&pageSize=5').Status)"
    $r.myReceipts = (Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyReceipts' $null $member '?pageNumber=1&pageSize=5').Status
    $r.myReturns = (Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyReturns' $null $member '?pageNumber=1&pageSize=5').Status
    $r.cancelUnknown = (Send-MemberCancel $member 999999999).Status
    $off = 'Ordering Is Not Available At The Moment.'
    Add-Compare 'E18-05' 'Ordering off (the default): Save Cart Line, Clear Cart and Place Order are refused (422, the exact message); the reads (options, cart, My Orders, My Receipts, My Returns) still answer 200; Cancel My Order is not blocked by the setting (an unknown order is 404, not 422)' "saveLine 422 $off; clearCart 422 $off; placeOrder 422 $off; options 200 enabled False member True; cart 200; myOrders 200; myReceipts 200; myReturns 200; cancelUnknown 404" (Join-Result $r)
    #endregion

    #region Switch ordering on
    $on = Save-OrderSettings $admin $true 48 5 3 'Collect At The Parish Office'
    $back = Invoke-Api $BaseUrl 'GET' 'StoreOrderSetting' 'GetOrderSettings' $null $admin
    Add-Compare 'E18-06' 'The Admin switches ordering on (hold 48 hours, 5 open orders, 3 lines, pickup instructions) and reads the settings back' '200 200 enabled True hours 48 open 5 lines 3 pickup Collect At The Parish Office' "$($on.Status) $($back.Status) enabled $($back.Data.orderingEnabled) hours $($back.Data.reservationHours) open $($back.Data.maxOpenOrdersPerMember) lines $($back.Data.maxLinesPerOrder) pickup $($back.Data.pickupInstructions)"
    #endregion

    #region E18-07 no member row
    $r = [ordered]@{}
    $o = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetShopOptions' $null $pastor
    $r.options = "$($o.Status) member $($o.Data.hasMemberProfile)"
    $nm = 'No Member Profile Was Found For Your Account In This Parish.'
    $s = Set-Cart $pastor $rosary 1; $r.saveLine = "$($s.Status) $($s.Message)"
    $s = Invoke-Api $BaseUrl 'POST' 'StoreShop' 'ClearCart' $null $pastor; $r.clearCart = "$($s.Status) $($s.Message)"
    $s = Send-Place $pastor; $r.placeOrder = "$($s.Status) $($s.Message)"
    $s = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyOrders' $null $pastor '?pageNumber=1&pageSize=5'; $r.myOrders = "$($s.Status) $($s.Data.totalCount)"
    Add-Compare 'E18-07' 'A signed-in user with no member row in the parish (the pastor): options say no member profile; Save Cart Line, Clear Cart and Place Order are refused (422, the exact message); My Orders answers empty' "options 200 member False; saveLine 422 $nm; clearCart 422 $nm; placeOrder 422 $nm; myOrders 200 0" (Join-Result $r)
    #endregion

    #region E18-08 cart
    $r = [ordered]@{}
    $r.add1 = "$((Set-Cart $member $rosary 2).Status)"
    $a2 = Set-Cart $member $bible 1
    $r.add2 = "$($a2.Status) $($a2.Message) lines $($a2.Data.lineCount)"
    $a3 = Set-Cart $member $rosary 3
    $r.change = "$($a3.Status) lines $($a3.Data.lineCount)"
    $g = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetCart' $null $member
    $ros = @($g.Data.lines | Where-Object { $_.itemId -eq $rosary })[0]
    $r.cart = "lines $(@($g.Data.lines).Count) rosary $($ros.quantity) x $(Format-Money $ros.unitPrice) = $(Format-Money $ros.lineSubtotal) available $($ros.available) problem $($ros.problem); subtotal $(Format-Money $g.Data.totals.subtotal) tax $(Format-Money $g.Data.totals.taxAmount) total $(Format-Money $g.Data.totals.total)"
    $r.remove = "$((Set-Cart $member $bible 0).Data.lineCount)"
    $r.addBack = "$((Set-Cart $member $bible 1).Data.lineCount)"
    $r.third = "$((Set-Cart $member $candle 1).Data.lineCount)"
    $fourth = Set-Cart $member $scarce 1
    $r.fourthLine = "$($fourth.Status) $($fourth.Message)"
    $r.changeExisting = (Set-Cart $member $candle 2).Status
    $r.qty100000 = (Set-Cart $member $rosary 100000).Status
    $r.qtyNegative = (Set-Cart $member $rosary -1).Status
    $r.itemZero = (Set-Cart $member 0 1).Status
    $r.unknownItem = (Set-Cart $member 999999999 1).Status
    $cartExpected = 'add1 200; add2 200 Cart Updated successfully. lines 2; change 200 lines 2; cart lines 2 rosary 3 x 5.00 = 15.00 available 20 problem 0; subtotal 27.50 tax 2.75 total 30.25; remove 1; addBack 2; third 3; fourthLine 422 Your Cart Is Empty Or Has Too Many Items.; changeExisting 200; qty100000 400; qtyNegative 400; itemZero 400; unknownItem 422'
    Add-Compare 'E18-08' 'The cart: add a rosary and a Bible, change the rosary to 3 (the line count stays 2), the totals with the 10 percent store tax (15.00 and 12.50 is 27.50, tax 2.75, total 30.25), remove a line (quantity 0) and add it back, a fourth line is refused at the 3 line limit (422) while changing an existing line is allowed, quantity 100000, -1 and item 0 are 400, an unknown item is 422 (it cannot be ordered)' $cartExpected (Join-Result $r)
    Set-Cart $member $candle 0 | Out-Null
    $clear = Invoke-Api $BaseUrl 'POST' 'StoreShop' 'ClearCart' $null $member
    $after = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetCart' $null $member
    $empty = Send-Place $member
    Add-Compare 'E18-09' 'Clear Cart empties the cart (200 and the message); placing an order from an empty cart is refused (422, the cart message)' '200 Cart Cleared Successfully. lines 0; 422 Your Cart Is Empty Or Has Too Many Items.' "$($clear.Status) $($clear.Message) lines $(@($after.Data.lines).Count); $($empty.Status) $($empty.Message)"
    #endregion

    #region E18-10 place order reserves
    Set-Cart $member $rosary 3 | Out-Null
    Set-Cart $member $bible 1 | Out-Null
    $placeNote = "Pickup Sunday $tag"
    $placeKey = New-Key
    $pa = Send-Place $member $placeKey $placeNote
    $orderA = [long]$pa.Data.orderId
    $numberA = [string]$pa.Data.orderNumber
    $hoursA = Get-Scalar "SELECT DATEDIFF(MINUTE, CreatedAt, ExpiresAt) FROM Parish.StoreOrder WHERE Id = $orderA"
    Add-Compare 'E18-10' 'Place Order from a cart of 3 rosaries and a Bible (no payment mode sent, so the online default): 201 with the order number (the first of the parish), the total with tax 30.25, replayed False, the 30 minute payment hold (not the 48 hours of the order settings), and the cart is empty afterwards' "201 Order Placed Successfully. O-000001 total 30.25 replayed False hold 30 minutes cart lines 0" "$($pa.Status) $($pa.Message) $numberA total $(Format-Money $pa.Data.total) replayed $($pa.Data.replayed) hold $hoursA minutes cart lines $(@((Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetCart' $null $member).Data.lines).Count)"
    Add-Compare 'E18-11' 'The reservation: physical stock unchanged (20 rosaries, 10 Bibles) and the reserved quantity raised (3 and 1); the catalogue and the New Sale item search show the available quantity (17 and 9)' "rosary 20/3 bible 10/1; rosary catalogue 17, new sale 17; bible catalogue 9, new sale 9" "rosary $(Get-Stock $rosary) bible $(Get-Stock $bible); rosary $(Get-Available $admin $catGoods $rosary); bible $(Get-Available $admin $catGoods $bible)"
    $mo = Get-MyOrder $member $orderA
    $hd = $mo.Data.header
    $lineText = (@($mo.Data.lines) | Sort-Object itemId | ForEach-Object { "$($_.quantity) x $(Format-Money $_.unitPrice)" }) -join ' + '
    Add-Compare 'E18-12' 'My Order: status Awaiting Payment (12), the figures saved at placing (subtotal 27.50, tax rate 10, tax 2.75, total 30.25), the note, the lines with the price at placing, one history row (Awaiting Payment), the pickup instructions and Can Cancel true' "200 $numberA status 12 Awaiting Payment subtotal 27.50 rate 10.00 tax 2.75 total 30.25 note $placeNote; lines 3 x 5.00 + 1 x 12.50; history 1 To 12; pickup Collect At The Parish Office; canCancel True" "$($mo.Status) $($hd.orderNumber) status $($hd.status) $($hd.statusName) subtotal $(Format-Money $hd.subtotal) rate $($hd.taxRate) tax $(Format-Money $hd.taxAmount) total $(Format-Money $hd.total) note $($hd.notes); lines $lineText; history $(@($mo.Data.history).Count) To $(@($mo.Data.history)[0].toStatus); pickup $($hd.pickupInstructions); canCancel $($hd.canCancel)"
    $awaitList = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyOrders' $null $member '?orderStatus=12&pageNumber=1&pageSize=10'
    $paidA = Use-Payment $member $orderA $memberUserId
    $paidList = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyOrders' $null $member '?orderStatus=12&pageNumber=1&pageSize=10'
    Add-Compare 'E18-38' 'Paying the first order online (Start Payment, then the signed Funded callback for 30.25): the status filter 12 lists it while it awaits payment, the callback is 200, the order becomes New (1) with payment mode 2, status Paid and 30.25 paid, its stock stays reserved (rosary 20/3, Bible 10/1: nothing is deducted at payment), the history says Order Placed then Paid Online, and the filter 12 lists nothing afterwards' "awaiting 1; callback 200; order 1|2|2|30.25; stock rosary 20/3 bible 10/1; history Order Placed|Paid Online; awaiting after 0" "awaiting $($awaitList.Data.totalCount); callback $($paidA.Status); order $(Get-OrderPay $orderA); stock rosary $(Get-Stock $rosary) bible $(Get-Stock $bible); history $(Get-HistoryNotes $orderA); awaiting after $($paidList.Data.totalCount)"
    $list = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyOrders' $null $member '?pageNumber=1&pageSize=10'
    $listSearch = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyOrders' $null $member "?search=$numberA&pageNumber=1&pageSize=10"
    $listBad = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyOrders' $null $member '?orderStatus=13&pageNumber=1&pageSize=10'
    Add-Compare 'E18-13' 'My Orders: the order is listed (1 of 1), found by its number, a status filter of Completed finds none, and a status of 13 (above the last status, 12 Awaiting Payment) is refused (400)' "200 1 $numberA; 200 1; 200 0; 400" "$($list.Status) $($list.Data.totalCount) $(@($list.Data.items)[0].orderNumber); $($listSearch.Status) $($listSearch.Data.totalCount); $((Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyOrders' $null $member '?orderStatus=5&pageNumber=1&pageSize=10').Status) $((Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyOrders' $null $member '?orderStatus=5&pageNumber=1&pageSize=10').Data.totalCount); $($listBad.Status)"
    #endregion

    #region E18-14 over-reservation
    $r = [ordered]@{}
    Set-Cart $member $scarce 3 | Out-Null
    $over = Send-Place $member
    $r.moreThanStock = "$($over.Status) $($over.Message) failed item $($over.Data.failedItemId -eq $scarce)"
    $cartAfter = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetCart' $null $member
    $r.cartKept = "lines $(@($cartAfter.Data.lines).Count) problem $(@($cartAfter.Data.lines)[0].problem)"
    Set-Cart $member $scarce 0 | Out-Null
    Set-Cart $assoc $scarce 2 | Out-Null
    $c = Send-Place $assoc
    $orderC = [long]$c.Data.orderId
    $r.otherMemberTakesAll = "$($c.Status) reserved $(Get-Stock $scarce) available $((Get-Available $admin $catGoods $scarce))"
    Set-Cart $member $scarce 1 | Out-Null
    $again = Send-Place $member
    $r.reservedByOther = "$($again.Status) $($again.Message)"
    Set-Cart $member $scarce 0 | Out-Null
    Add-Compare 'E18-14' 'Over-reservation: 3 of a card with 2 in stock is refused (422, the stock message, the failing item named), the cart is kept and flagged (problem 2); another member reserves both (201, available 0 in the catalogue and the New Sale); one more for the first member is refused because the stock is reserved' 'moreThanStock 422 There Is Not Enough Available Stock For One Of The Items. failed item True; cartKept lines 1 problem 2; otherMemberTakesAll 201 reserved 2/2 available catalogue 0, new sale 0; reservedByOther 422 There Is Not Enough Available Stock For One Of The Items.' (Join-Result $r)
    $cancelC = Send-MemberCancel $assoc $orderC
    Add-Compare 'E18-15' 'The other member cancels that order: 200, the reservation is released (2 available again) and the history ends Cancelled' "200 Order Cancelled Successfully. stock 2/0 available catalogue 2, new sale 2; state 6/1" "$($cancelC.Status) $($cancelC.Message) stock $(Get-Stock $scarce) available $(Get-Available $admin $catGoods $scarce); state $(Get-OrderState $orderC)"
    #endregion

    #region E18-16 idempotent placing
    Set-Cart $member $candle 2 | Out-Null
    $key = New-Key
    $p1 = Send-Place $member $key 'First Note'
    $orderB = [long]$p1.Data.orderId
    $p2 = Send-Place $member $key 'First Note'
    $p3 = Send-Place $member $key 'Other Note'
    Add-Compare 'E18-16' 'Idempotent placing: the same key and note again answers the first order (201, replayed True, the same order number) and reserves nothing more (2 candles reserved once); the same key with another note is refused (409)' '201 O-000003 replayed False; 201 same order True replayed True; candles 100/2; orders 2 of the member; 409 This Submission Key Was Already Used With Different Values.' "$($p1.Status) $($p1.Data.orderNumber) replayed $($p1.Data.replayed); $($p2.Status) same order $($p2.Data.orderId -eq $orderB) replayed $($p2.Data.replayed); candles $(Get-Stock $candle); orders $(Get-Scalar "SELECT COUNT(*) FROM Parish.StoreOrder WHERE ParishId = $parishId AND MemberId = (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1')") of the member; $($p3.Status) $($p3.Message)"
    $orderBCancel = Send-MemberCancel $member $orderB
    Add-Compare 'E18-17' 'The member cancels order 3 while it is Awaiting Payment: 200, the 2 candles are released (100/0), the order is Cancelled by the member (source 1); cancelling it again is refused (409)' "200 Order Cancelled Successfully. candles 100/0 state 6/1; 409" "$($orderBCancel.Status) $($orderBCancel.Message) candles $(Get-Stock $candle) state $(Get-OrderState $orderB); $((Send-MemberCancel $member $orderB).Status)"
    #endregion

    #region E18-18 item no longer orderable, open order limit
    Set-Cart $member $retired 1 | Out-Null
    Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemStatus' @{ ids = @($retired); operation = 3 } $admin | Out-Null
    $g = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetCart' $null $member
    $bad = Send-Place $member
    $r = [ordered]@{}
    $r.cart = "problems $($g.Data.totals.problemCount) line problem $(@($g.Data.lines)[0].problem) orderable $(@($g.Data.lines)[0].isOrderable)"
    $r.place = "$($bad.Status) $($bad.Message) failed item $($bad.Data.failedItemId -eq $retired)"
    $r.stock = Get-Stock $retired
    Set-Cart $member $retired 0 | Out-Null
    Add-Compare 'E18-18' 'An item archived after it was put in the cart: the cart flags the line (problem 1, not orderable); Place Order is refused (422, the item named) and reserves nothing' 'cart problems 1 line problem 1 orderable False; place 422 One Of The Items Cannot Be Ordered Right Now. failed item True; stock 5/0' (Join-Result $r)
    Save-OrderSettings $admin $true 48 1 3 | Out-Null
    Set-Cart $member $candle 1 | Out-Null
    $limit = Send-Place $member
    Save-OrderSettings $admin $true 48 5 3 | Out-Null
    Set-Cart $member $candle 0 | Out-Null
    Add-Compare 'E18-19' 'The limit of open orders: with 1 open order allowed and one already open, a second order is refused (422, the limit message); the Admin restores 5' '422 You Have Reached The Limit Of Open Orders.' "$($limit.Status) $($limit.Message)"
    #endregion

    #region E18-20 office views
    $sum = Invoke-Api $BaseUrl 'GET' 'StoreOrder' 'GetOrderSummary' $null $admin
    Add-Compare 'E18-20' 'Order cards of the parish: 1 New, 0 Confirmed, 0 Packed, 0 Ready, 0 Completed, 2 Cancelled, 1 open' '200 new 1 confirmed 0 packed 0 ready 0 completed 0 cancelled 2 open 1' "$($sum.Status) new $($sum.Data.newCount) confirmed $($sum.Data.confirmedCount) packed $($sum.Data.packedCount) ready $($sum.Data.readyCount) completed $($sum.Data.completedCount) cancelled $($sum.Data.cancelledCount) open $($sum.Data.openCount)"
    $q = Invoke-Api $BaseUrl 'GET' 'StoreOrder' 'GetOrders' $null $admin '?pageNumber=1&pageSize=10'
    $qNew = Invoke-Api $BaseUrl 'GET' 'StoreOrder' 'GetOrders' $null $admin '?orderStatus=1&pageNumber=1&pageSize=10'
    $qNumber = Invoke-Api $BaseUrl 'GET' 'StoreOrder' 'GetOrders' $null $admin "?search=$numberA&pageNumber=1&pageSize=10"
    $qName = Invoke-Api $BaseUrl 'GET' 'StoreOrder' 'GetOrders' $null $admin '?search=Mary&pageNumber=1&pageSize=10'
    $qBad = Invoke-Api $BaseUrl 'GET' 'StoreOrder' 'GetOrders' $null $admin '?orderStatus=13&pageNumber=1&pageSize=10'
    Add-Compare 'E18-21' 'The order queue: 3 orders newest first (the second order of the member, the one of the associate pastor, then the first of the member), the New filter finds order 1, a search by order number finds it, a search by the member first name finds the member two orders, a status of 13 is 400 (12 Awaiting Payment is valid)' "200 3 O-000003; 1; 1; 2; 400" "$($q.Status) $($q.Data.totalCount) $(@($q.Data.items)[0].orderNumber); $($qNew.Data.totalCount); $($qNumber.Data.totalCount); $($qName.Data.totalCount); $($qBad.Status)"
    $go = Get-OfficeOrder $admin $orderA
    $ghead = $go.Data.header
    Add-Compare 'E18-22' 'The office order: the member name, phone, the lines (2), two history rows (Awaiting Payment, then New by the payment), two Active reservations (status 1) of 3 and 1' "200 Mary Testmember 5550001111 lines 2 history 2 reservations 3 + 1 status Active" "$($go.Status) $($ghead.memberName) $($ghead.memberPhone) lines $(@($go.Data.lines).Count) history $(@($go.Data.history).Count) reservations $((@($go.Data.reservations) | Sort-Object quantity -Descending | ForEach-Object { $_.quantity }) -join ' + ') status $((@($go.Data.reservations) | ForEach-Object { $_.statusName } | Select-Object -Unique) -join '/')"
    #endregion

    #region E18-23 status steps
    $r = [ordered]@{}
    $r.completeNew = (Send-Complete $admin $orderA @()).Status
    $s = Send-Status $staff $orderA 2; $r.confirmByStaff = "$($s.Status) $($s.Message)"
    $r.confirmAgain = (Send-Status $admin $orderA 2).Status
    $r.packByPastor = (Send-Status $pastor $orderA 3).Status
    $r.backToConfirmed = (Send-Status $admin $orderA 2).Status
    $r.toCompleted = (Send-Status $admin $orderA 5).Status
    $r.toNew = (Send-Status $admin $orderA 1).Status
    $r.readyByAdmin = (Send-Status $admin $orderA 4).Status
    $r.backToPacked = (Send-Status $admin $orderA 3).Status
    $r.unknownOrder = (Send-Status $admin 999999999 2).Status
    $r.state = Get-OrderState $orderA
    $hist = (Get-OfficeOrder $admin $orderA).Data.history
    $r.history = (@($hist) | Sort-Object historyId | ForEach-Object { $_.toStatus }) -join '>'
    $steps = 'completeNew 409; confirmByStaff 200 Order Status Updated successfully.; confirmAgain 409; packByPastor 200; backToConfirmed 409; toCompleted 400; toNew 400; readyByAdmin 200; backToPacked 409; unknownOrder 404; state 4/0; history 12>1>2>3>4'
    Add-Compare 'E18-23' 'Status steps: a paid order that is only New cannot be completed (409); Confirmed (Staff), Packed (Pastor) and Ready For Pickup (Admin) each move forward (200); the same status again, a backward move, a move to Completed or New (the validator) and an unknown order are refused (409, 409, 400, 400, 404); the history holds 12>1>2>3>4 (Awaiting Payment, New by the payment, then the steps)' $steps (Join-Result $r)
    $mc = Get-MyOrder $member $orderA
    Add-Compare 'E18-24' 'The member sees the order Ready For Pickup (status 4) and can no longer cancel it (Can Cancel false, Cancel My Order 409); the payment, the office confirmation and the Ready step wrote notifications to the member' "status 4 canCancel False; 409; 3 notifications (when the API wrote them)" "status $($mc.Data.header.status) canCancel $($mc.Data.header.canCancel); $((Send-MemberCancel $member $orderA).Status); $(Get-Scalar "SELECT COUNT(*) FROM Parish.Notification WHERE ParishId = $parishId AND ToUserId = (SELECT UserId FROM Parish.Member WHERE Code = N'$tag-M1') AND Content LIKE N'%$numberA%'") notifications (when the API wrote them)"
    #endregion

    #region E18-25 completion
    $r = [ordered]@{}
    $short = Send-Complete $admin $orderA @((New-Pay 1 30.25))
    $r.cashForm = "$($short.Status) $($short.Message)"
    $r.noKey = (Invoke-Api $BaseUrl 'POST' 'StoreOrder' 'CompleteOrder' @{ orderId = $orderA; payments = @() } $admin).Status
    $r.cardForm = (Send-Complete $admin $orderA @((New-Pay 2 30.25))).Status
    $r.stillReady = "$(Get-OrderState $orderA) stock rosary $(Get-Stock $rosary) bible $(Get-Stock $bible) sales $(Get-Scalar "SELECT COUNT(*) FROM Parish.StoreSale WHERE ParishId = $parishId")"
    Add-Compare 'E18-25' 'Completion refused: a cash form (30.25) or a card form on an order that is already paid online is refused (409, -29, the key message: a paid order is never paid again), no submission key is 400; the order stays Ready For Pickup, the stock and the reservations are unchanged and no sale exists' 'cashForm 409 This Submission Key Was Already Used With Different Values.; noKey 400; cardForm 409; stillReady 4/0 stock rosary 20/3 bible 10/1 sales 0' (Join-Result $r)
    $ck = New-Key
    $done = Send-Complete $staff $orderA @() $ck
    $saleId = [long]$done.Data.saleId
    Add-Compare 'E18-26' 'Complete Order by the Staff user on the paid order, with no payment form: 201, the receipt number of the Phase B sale (ST-000001, the first of the parish), the order total 30.25 (saved prices and tax), no change, replayed False' '201 Order Completed Successfully. ST-000001 total 30.25 change 0.00 replayed False' "$($done.Status) $($done.Message) $($done.Data.receiptNumber) total $(Format-Money $done.Data.total) change $(Format-Money $done.Data.changeDue) replayed $($done.Data.replayed)"
    $gs = Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSale' $null $admin "?saleId=$saleId"
    $sh = $gs.Data.header
    Add-Compare 'E18-27' 'The completion posted the Phase B sale from the order: status Completed (5) with the sale linked, the sale linked back to the order, the figures 27.50 + 2.75 = 30.25, member Mary Testmember, 2 lines, one Card payment of 30.25 with no change' "state 5/0; sale order $orderA; 200 subtotal 27.50 tax 2.75 total 30.25 member Mary Testmember lines 2 payments 1 Card 30.25 change 0.00" "state $(Get-OrderState $orderA); sale order $(Get-Scalar "SELECT ISNULL(OrderId, 0) FROM Parish.StoreSale WHERE Id = $saleId"); $($gs.Status) subtotal $(Format-Money $sh.subtotal) tax $(Format-Money $sh.taxAmount) total $(Format-Money $sh.total) member $($sh.memberName) lines $(@($gs.Data.lines).Count) payments $(@($gs.Data.payments).Count) $($gs.Data.payments[0].methodName) $(Format-Money $gs.Data.payments[0].amount) change $(Format-Money $sh.changeDue)"
    Add-Compare 'E18-28' 'Stock is deducted once, at completion: the rosary 20 to 17 and the Bible 10 to 9, the reservations released from the cached count (0), one Sale movement (type 6) per item, the reservations Fulfilled (status 3) and exactly one sale for the order' 'rosary 17/0 bible 9/0; sale movements rosary 1 bible 1; reservations 2 fulfilled of 2; sales of the order 1' "rosary $(Get-Stock $rosary) bible $(Get-Stock $bible); sale movements rosary $(Get-MovementCount $rosary 6) bible $(Get-MovementCount $bible 6); reservations $(Get-Scalar "SELECT COUNT(*) FROM Parish.StoreReservation WHERE OrderId = $orderA AND Status = 3") fulfilled of $(Get-Scalar "SELECT COUNT(*) FROM Parish.StoreReservation WHERE OrderId = $orderA"); sales of the order $(Get-Scalar "SELECT COUNT(*) FROM Parish.StoreSale WHERE OrderId = $orderA")"
    $replay = Send-Complete $staff $orderA @() $ck
    $second = Send-Complete $admin $orderA @()
    $r = [ordered]@{}
    $r.replay = "$($replay.Status) same sale $($replay.Data.saleId -eq $saleId) replayed $($replay.Data.replayed)"
    $r.stock = "rosary $(Get-Stock $rosary) sales $(Get-Scalar "SELECT COUNT(*) FROM Parish.StoreSale WHERE ParishId = $parishId") movements $(Get-MovementCount $rosary 6)"
    $r.newKey = "$($second.Status)"
    $r.cancelDone = (Send-OfficeCancel $admin $orderA).Status
    $r.memberCancelDone = (Send-MemberCancel $member $orderA).Status
    $r.statusDone = (Send-Status $admin $orderA 4).Status
    $r.extendDone = (Invoke-Api $BaseUrl 'POST' 'StoreOrder' 'ExtendOrder' @{ orderId = $orderA; hours = 24 } $admin).Status
    Add-Compare 'E18-29' 'A completed order: the same key again answers the same sale (replayed True) with no second sale or deduction; a new key, Cancel Order, Cancel My Order, a status change and an extension are all refused (409)' 'replay 201 same sale True replayed True; stock rosary 17/0 sales 1 movements 1; newKey 409; cancelDone 409; memberCancelDone 409; statusDone 409; extendDone 409' (Join-Result $r)
    $go = Get-OfficeOrder $admin $orderA
    Add-Compare 'E18-30' 'The office order after completion shows the sale and the receipt number (ST-000001), and the cards count 1 Completed and 0 open' "sale $saleId ST-000001; completed 1 open 0" "sale $(if ($go.Data.header.saleId -eq $saleId) { $saleId } else { 'other' }) $($go.Data.header.receiptNumber); completed $((Invoke-Api $BaseUrl 'GET' 'StoreOrder' 'GetOrderSummary' $null $admin).Data.completedCount) open $((Invoke-Api $BaseUrl 'GET' 'StoreOrder' 'GetOrderSummary' $null $admin).Data.openCount)"
    #endregion

    #region E18-31 My Receipts and My Returns
    $mr = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyReceipts' $null $member '?pageNumber=1&pageSize=10'
    $row = @($mr.Data.items)[0]
    $mrOne = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyReceipt' $null $member "?saleId=$saleId"
    $mrNumber = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyReceipt' $null $member '?receiptNumber=ST-000001'
    $oMr = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyReceipts' $null $assoc '?pageNumber=1&pageSize=10'
    $oOne = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyReceipt' $null $assoc "?saleId=$saleId"
    $oNumber = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyReceipt' $null $assoc '?receiptNumber=ST-000001'
    $noLookup = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyReceipt' $null $member
    $r = [ordered]@{}
    $r.member = "$($mr.Status) $($mr.Data.totalCount) $($row.receiptNumber) total $(Format-Money $row.total) order $($row.orderNumber)"
    $r.byId = "$($mrOne.Status) $($mrOne.Data.header.receiptNumber)"
    $r.byNumber = "$($mrNumber.Status) $($mrNumber.Data.header.saleId -eq $saleId)"
    $r.otherMember = "$($oMr.Status) $($oMr.Data.totalCount); byId $($oOne.Status); byNumber $($oNumber.Status)"
    $r.noLookup = $noLookup.Status
    Add-Compare 'E18-31' 'My Receipts: the member sees the receipt of the completed order (with the order number) and opens it by sale id and by receipt number; another member sees none and gets 404 for the same receipt; a call with neither is 400' "member 200 1 ST-000001 total 30.25 order $numberA; byId 200 ST-000001; byNumber 200 True; otherMember 200 0; byId 404; byNumber 404; noLookup 400" (Join-Result $r)
    $lineId = Get-Scalar "SELECT TOP (1) Id FROM Parish.StoreSaleLine WHERE SaleId = $saleId AND ItemId = $rosary"
    $ret = Invoke-Api $BaseUrl 'POST' 'StoreReturn' 'SaveReturn' @{ saleId = $saleId; reason = 'Customer Changed Mind'; refundMethod = 2; lines = @(@{ saleLineId = [long]$lineId; quantity = 1; restock = $true }); idempotencyKey = (New-Key) } $admin
    $myRet = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyReturns' $null $member '?pageNumber=1&pageSize=10'
    $oRet = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyReturns' $null $assoc '?pageNumber=1&pageSize=10'
    Add-Compare 'E18-32' 'My Returns: after the office returns one rosary of the sale (201, refund 5.50), the member sees that return (receipt ST-000001) and another member sees none' '201 refund 5.50; member 200 1 ST-000001; other member 200 0' "$($ret.Status) refund $(Format-Money $ret.Data.refundAmount); member $($myRet.Status) $($myRet.Data.totalCount) $(@($myRet.Data.items)[0].receiptNumber); other member $($oRet.Status) $($oRet.Data.totalCount)"
    #endregion

    #region E18-33 another member's order, own rows only
    Set-Cart $assoc $candle 1 | Out-Null
    $e = Send-Place $assoc
    $orderE = [long]$e.Data.orderId
    $r = [ordered]@{}
    $r.memberReadsOthers = (Get-MyOrder $member $orderE).Status
    $r.memberCancelsOthers = (Send-MemberCancel $member $orderE).Status
    $r.pastorReadsMember = (Get-MyOrder $pastor $orderA).Status
    $r.ownerReads = (Get-MyOrder $assoc $orderE).Status
    $mine = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyOrders' $null $member '?pageNumber=1&pageSize=20'
    $theirs = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyOrders' $null $assoc '?pageNumber=1&pageSize=20'
    $r.counts = "member $($mine.Data.totalCount) associate $($theirs.Data.totalCount)"
    $r.stock = "candles $(Get-Stock $candle) state $(Get-OrderState $orderE)"
    $r.zero = (Get-MyOrder $member 0).Status
    Add-Compare 'E18-33' "Another member's order is never visible: a member reading or cancelling an order of another member gets 404 (and the order is untouched), a user with no member row reading one gets 404; My Orders lists only the caller's (member 2 orders, associate 2); order id 0 is 400" 'memberReadsOthers 404; memberCancelsOthers 404; pastorReadsMember 404; ownerReads 200; counts member 2 associate 2; stock candles 100/1 state 12/0; zero 400' (Join-Result $r)
    #endregion

    #region E18-34 cancel by the office and the extension
    $r = [ordered]@{}
    $r.noReason = (Invoke-Api $BaseUrl 'POST' 'StoreOrder' 'CancelOrder' @{ orderId = $orderE } $admin).Status
    $r.emptyReason = (Send-OfficeCancel $admin $orderE '').Status
    $r.longReason = (Send-OfficeCancel $admin $orderE ('x' * 251)).Status
    $r.hours0 = (Invoke-Api $BaseUrl 'POST' 'StoreOrder' 'ExtendOrder' @{ orderId = $orderE; hours = 0 } $admin).Status
    $r.hours721 = (Invoke-Api $BaseUrl 'POST' 'StoreOrder' 'ExtendOrder' @{ orderId = $orderE; hours = 721 } $admin).Status
    $ext = Invoke-Api $BaseUrl 'POST' 'StoreOrder' 'ExtendOrder' @{ orderId = $orderE; hours = 24 } $staff
    $r.extend = "$($ext.Status); history $(@((Get-OfficeOrder $admin $orderE).Data.history).Count) row"
    $r.unknownExtend = (Invoke-Api $BaseUrl 'POST' 'StoreOrder' 'ExtendOrder' @{ orderId = 999999999; hours = 24 } $admin).Status
    $oc = Send-OfficeCancel $pastor $orderE 'Out Of Stock After A Recount'
    $r.cancel = "$($oc.Status) $($oc.Message) candles $(Get-Stock $candle) state $(Get-OrderState $orderE)"
    $r.cancelAgain = (Send-OfficeCancel $admin $orderE).Status
    $r.extendCancelled = (Invoke-Api $BaseUrl 'POST' 'StoreOrder' 'ExtendOrder' @{ orderId = $orderE; hours = 24 } $admin).Status
    $r.statusCancelled = (Send-Status $admin $orderE 2).Status
    $r.completeCancelled = (Send-Complete $admin $orderE @()).Status
    $mc = Get-MyOrder $assoc $orderE
    $r.memberView = "reason $($mc.Data.header.cancelReason) source $($mc.Data.header.cancelSource)"
    Add-Compare 'E18-34' 'Office cancel on an order awaiting payment (Extend Hold is gone with the pay-at-hand-over hold: the order is held for the payment minutes only): a missing, empty or 251 character reason is 400 and 0 and 721 hours are 400; extending the hold of an order awaiting payment is refused (409) and writes no history row (1 row); an unknown order is 404; the Pastor cancels (200, the candle reservation released: 100/0, Cancelled by the office source 2); cancelling again, extending, changing the status and completing a cancelled order are refused (409); the member sees the source but never the reason of the office (script 593)' 'noReason 400; emptyReason 400; longReason 400; hours0 400; hours721 400; extend 409; history 1 row; unknownExtend 404; cancel 200 Order Cancelled Successfully. candles 100/0 state 6/2; cancelAgain 409; extendCancelled 409; statusCancelled 409; completeCancelled 409; memberView reason  source 2' (Join-Result $r)
    #endregion

    #region E18-35 expiry
    Set-Cart $member $candle 4 | Out-Null
    $f = Send-Place $member
    $orderF = [long]$f.Data.orderId
    $stockBefore = Get-Stock $candle
    Invoke-Sql "UPDATE Parish.StoreOrder SET ExpiresAt = DATEADD(HOUR, -1, SYSUTCDATETIME()) WHERE Id = $orderF; UPDATE Parish.StoreReservation SET ExpiresAt = DATEADD(HOUR, -1, SYSUTCDATETIME()) WHERE OrderId = $orderF;" | Out-Null
    $r = [ordered]@{}
    # An order that is still awaiting payment cannot be completed by the office, whatever its hold (409, -48); only the job closes it.
    $r.beforeJob = "complete $((Send-Complete $admin $orderF @()).Status) stock $(Get-Stock $candle)"
    Invoke-Sql "EXEC Parish.usp_StoreOrder_Manage @ActionId = 10, @ParishId = $parishId, @UserId = $adminUserId;" | Out-Null
    $how = 'procedure'
    $me = Get-MyOrder $member $orderF
    $r.afterJob = "state $(Get-OrderState $orderF) stock $(Get-Stock $candle) history ends $(@($me.Data.history | Sort-Object historyId | Select-Object -Last 1).toStatus)"
    $r.untouched = "order A $(Get-OrderState $orderA) order E $(Get-OrderState $orderE)"
    $r.again = "cancel $((Send-OfficeCancel $admin $orderF).Status)"
    Add-Compare 'E18-35' "Expiry ($how): an order awaiting payment whose hold has passed is refused by the office until the job runs (the completion is 409 and the stock is still reserved, 100/4); the job closes it (Cancelled, source 3 Expired), releases the candles (100/0), writes the history row, and leaves the completed and the cancelled orders alone" 'beforeJob complete 409 stock 100/4; afterJob state 6/3 stock 100/0 history ends 6; untouched order A 5/0 order E 6/2; again cancel 409' (Join-Result $r)
    #endregion

    #region E18-36 cross-parish isolation
    $cat2 = Add-Category $other "Other Goods $tag"
    $item2 = Add-Item $other $cat2 "Other Rosary $tag" 5 4.00
    Invoke-Api $BaseUrl 'POST' 'StoreSetting' 'SaveStoreSetting' @{ isEnabled = $true; storeName = "Other Store $tag"; showQuantity = $true; showPrices = $true; currency = 'USD'; staleAfterDays = 30; hours = @() } $other | Out-Null
    $r = [ordered]@{}
    $r.offByDefault = (Set-Cart $other $item2 1).Status
    Save-OrderSettings $other $true 24 5 30 | Out-Null
    $payOn2 = Enable-OnlinePayment $other 502 "-2"
    $r.foreignItem = (Set-Cart $other $rosary 1).Status
    $r.ownItem = (Set-Cart $other $item2 2).Status
    $po = Send-Place $other
    $orderP2 = [long]$po.Data.orderId
    $paidP2 = Use-Payment $other $orderP2 $admin2UserId
    $r.ownOrder = "$($po.Status) $($po.Data.orderNumber) stock $(Get-Stock $item2)"
    $r.readsParishOneOrder = (Get-OfficeOrder $other $orderA).Status
    $r.readsMyParishOneOrder = (Get-MyOrder $other $orderA).Status
    $r.statusParishOne = (Send-Status $other $orderF 2).Status
    $r.cancelParishOne = (Send-OfficeCancel $other $orderE).Status
    $r.completeParishOne = (Send-Complete $other $orderA @()).Status
    $r.extendParishOne = (Invoke-Api $BaseUrl 'POST' 'StoreOrder' 'ExtendOrder' @{ orderId = $orderF; hours = 24 } $other).Status
    $q2 = Invoke-Api $BaseUrl 'GET' 'StoreOrder' 'GetOrders' $null $other '?pageNumber=1&pageSize=20'
    $r.queue = "$($q2.Status) $($q2.Data.totalCount) $(@($q2.Data.items)[0].orderNumber)"
    $s2 = Invoke-Api $BaseUrl 'GET' 'StoreOrder' 'GetOrderSummary' $null $other
    $r.cards = "new $($s2.Data.newCount) completed $($s2.Data.completedCount) cancelled $($s2.Data.cancelledCount)"
    $r.receipt = (Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyReceipt' $null $other "?saleId=$saleId").Status
    $r.settings = "parish one orders $((Invoke-Api $BaseUrl 'GET' 'StoreOrderSetting' 'GetOrderSettings' $null $admin).Data.reservationHours) hours, parish two $((Invoke-Api $BaseUrl 'GET' 'StoreOrderSetting' 'GetOrderSettings' $null $other).Data.reservationHours) hours"
    $apiNew = (Invoke-Api $BaseUrl 'GET' 'StoreOrder' 'GetOrderSummary' $null $admin).Data.newCount; $dbNew = Get-Scalar "SELECT COUNT(*) FROM Parish.StoreOrder WHERE ParishId = $parishId AND Status = 1"; $r.parishOneCards = $(if ("$apiNew" -eq "$dbNew") { 'agrees with the database' } else { "api $apiNew database $dbNew" })
    Add-Compare 'E18-36' 'Isolation between two parishes: parish two has its own order settings (ordering off by default, 422, then on with 24 hours); a cart line with an item of parish one is 422 (it cannot be ordered there); its own order is number 1 of that parish (O-000001) and reserves its own item; the administrator of parish two gets 404 reading, moving, cancelling, completing or extending the orders of parish one and for a receipt of parish one; its queue and cards hold only its own order; parish one is unaffected' 'offByDefault 422; foreignItem 422; ownItem 200; ownOrder 201 O-000001 stock 5/2; readsParishOneOrder 404; readsMyParishOneOrder 404; statusParishOne 404; cancelParishOne 404; completeParishOne 404; extendParishOne 404; queue 200 1 O-000001; cards new 1 completed 0 cancelled 0; receipt 404; settings parish one orders 48 hours, parish two 24 hours; parishOneCards agrees with the database' (Join-Result $r)
    #endregion

    #region E18-39 the store is online-only
    $r = [ordered]@{}
    Set-Cart $member $candle 1 | Out-Null
    $handover = Send-Place $member '' '' 1
    $r.payAtHandover = $handover.Status
    $viaDefault = Send-Place $member
    $orderD = [long]$viaDefault.Data.orderId
    $r.defaultOrder = "$($viaDefault.Status) $(Get-OrderPay $orderD)"
    $r.cancelUnpaid = "$((Send-MemberCancel $member $orderD).Status) $(Get-OrderState $orderD)"
    $r.payAtPickupSetting = (Send-PaySettings $admin $true $true 30).Status
    $ps = Invoke-Api $BaseUrl 'GET' 'StorePaymentOffice' 'GetPaymentSettings' $null $admin
    $so = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetShopOptions' $null $member
    $r.settings = "pickup $($ps.Data.allowPayAtPickup) shop pickup $($so.Data.allowPayAtPickup) shop online $($so.Data.onlinePaymentAvailable)"
    Add-Compare 'E18-39' 'The store is online-only: placing an order with payment mode 1 (pay at hand-over) is refused (400); an order placed with no payment mode is Awaiting Payment (12, mode 2, payment status 1, nothing paid) and the member cancels it (200, Cancelled by the member 6/1); saving the payment settings with pay at pickup on is refused (400); the settings and the shop options never offer pay at pickup' 'payAtHandover 400; defaultOrder 201 12|2|1|0.00; cancelUnpaid 200 6/1; payAtPickupSetting 400; settings pickup False shop pickup False shop online True' (Join-Result $r)
    #endregion
    #region E18-37 messages
    $badMessages = @($messages | Where-Object { $_ -and ($_ -cnotmatch '^[A-Z0-9]' -or -not $_.EndsWith('.')) } | Select-Object -Unique)
    Add-Case 'E18-37' "Messages: every message the API wrote for a cart, an order, a completion or a setting ($($messages.Count) seen) starts with a capital letter and ends with a period (the shared texts are sentence case, the Parish texts Title Case)" '0 messages that are not' "$($badMessages.Count) $($badMessages -join ' | ')" ($badMessages.Count -eq 0)
    #endregion
}
catch
{
    Add-Case 'E18-STOP' 'The script ran to the end without an error' 'no error' "stopped: $($_.Exception.Message) (line $($_.InvocationInfo.ScriptLineNumber))" $false
}
finally
{
    #region Cleanup
    Stop-Api
    $cleanup = @"
EXEC sys.sp_set_session_context @key = N'StoreLedgerPurge', @value = 1;
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DECLARE @Parishes TABLE (Id int PRIMARY KEY); INSERT INTO @Parishes SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM Parish.Notification WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StorePaymentAccount WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StorePaymentSetting WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StorePaymentHistory WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StorePaymentEvent WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StorePaymentRefund WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreCartLine WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreReservation WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreOrderStatusHistory WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreReturnLine WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreReturn WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreSalePayment WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreSaleLine WHERE ParishId IN (SELECT Id FROM @Parishes);
UPDATE Parish.StoreOrder SET SaleId = NULL WHERE ParishId IN (SELECT Id FROM @Parishes) AND SaleId IS NOT NULL;
DELETE FROM Parish.StoreSale WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StorePaymentAttempt WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreOrderLine WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreOrder WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreDeliveryHistory WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreDelivery WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreDeliveryZone WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreDeliverySetting WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreOrderSetting WHERE ParishId IN (SELECT Id FROM @Parishes);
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
     + (SELECT COUNT(*) FROM Parish.StoreSetting WHERE StoreName LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.Member WHERE Code LIKE N'$tag-%') + (SELECT COUNT(*) FROM Parish.Family WHERE Code LIKE N'$tag-%')
     + (SELECT COUNT(*) FROM Parish.StorePaymentAttempt AS a WHERE NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = a.ParishId))
     + (SELECT COUNT(*) FROM Parish.StoreOrder AS o WHERE NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = o.ParishId)) AS varchar(12));
"@
    $left = ''
    foreach ($attempt in 1..6)
    {
        try { $left = Get-Scalar $cleanup; break } catch { $left = "cleanup failed: $($_.Exception.Message)"; Start-Sleep -Seconds (5 * $attempt) }
    }
    Add-Case 'E18-99' 'Cleanup: the test diocese, parishes, role, accounts, family, members, categories, items, carts, orders, lines, reservations, history, notifications, sales, payments, returns, sequences, movements and settings are removed; no order of a removed parish is left' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-List Id, Status, Case, Expected, Actual | Out-String -Width 4000
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
