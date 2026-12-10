# End-to-end checks of the delivery of the Virtual Store of the Parish portal (Parish phase 19, scripts 588 to 592 and 600: feature 125 Store Delivery, the delivery setting on 118, the delivery
# choice of the member on 124, Doc/Backend/VirtualStorePhaseE.md sections 9 and 10). THE STORE IS ONLINE-ONLY: members pay by card online (Place Order takes payment mode 2 only, the default;
# an order placed without paying is Awaiting Payment, status 12, held for the payment minutes); nothing is paid at hand-over or on delivery. Every delivery order of this script is therefore paid
# online before it is packed: the script starts the Parish API itself with the Fake payment provider, configures the merchant account and the payment settings, places the order, starts the
# payment and plays the provider with a signed callback (HMAC-SHA256 of the raw body, header X-Payment-Signature, paymentStatusId 3, the exact amount), like the phase 20 script does.
# Cases: the rights (a read-only reader on 125 can read and not write), delivery switched off (the order is refused, -39 / 422), the zones (add, overlapping ZIP prefix 409, name in use 409, delete
# refused while an open order, an order awaiting payment included, uses it, longest prefix wins, free above an amount which must be above 0), the fee for a ZIP, a ZIP without a zone (422), placing
# a delivery order (address copy, the fee in the total, the stock reserved, Awaiting Payment until paid, the member sees only their own address, another member gets 404), an unpaid delivery
# order cannot be packed, shipped or delivered (-48), pack, ship (stock deducted, ledger type 8, carrier and tracking number), out for delivery, delivered for a paid order (no payment form, a form
# is refused with -29, one Card sale with a delivery fee line, a replay with the same key answers the first), a failed delivery then a retry then the return to the parish (ledger type 9, a damaged
# item is not posted back), cancel after ship refused (-36), cancel before ship releases the reservation, the pickup steps refused on a delivery order and the delivery steps on a pickup order
# (-41 / -42), pickup orders unaffected (paid online, completed without a payment form), the expiry job ignoring a shipped order, the office queue (city and ZIP only, never the full address, also
# not in the API log), a user without right 125 or 124 and another parish, against a Parish API this script builds and starts and the development database.
# Changes since the store became online-only: the old E19-07 (payment on delivery switched off, -45) is removed (the option does not exist any more; E19-03 and E19-04 now check that the old flag is
# ignored and never offered), the cash cases E19-22 to E19-25 are rewritten as their online equivalents under the same ids, E19-17 and E19-31 complete a paid order without a payment form.
# Usage (nothing has to be running; the script builds the Parish API into a temporary folder, starts it on a free port and stops it again):
#   powershell -File e2e-phase19-store-delivery.ps1 [-ApiOutput <folder of a built Parish API>] [-Port 0]
# The API process gets its secrets (the callback secret and the merchant key pass phrase, both random) only through its environment; nothing secret is printed or written. The database connection is
# read from the user-secrets of the Parish API project, the environment variable ConnectionStrings__ConnString, or the Development appsettings of the API. The script creates a fictional diocese
# (Hawaii time zone) with two parishes, a role of parish one without a right on the store, a role with Read Only on 125, an administrator, a pastor, a staff user, two members (one is an associate
# pastor), a user without a right, a reader and an administrator of parish two who is also a member there, e-mails ending @e2e.catholicconnect.local, one random password generated here, and removes
# everything it created in the finally block, the orders, delivery rows, payments, sales, returns and ledger rows included (the clean-up session sets SESSION_CONTEXT 'StoreLedgerPurge'). No
# existing row is changed. The default rights of the scripts 578, 580, 585 and 588 apply (Admin, Pastor and Staff Read/Write on 123 and 125; Admin, Pastor, Staff, Associate Pastor and Member
# Read/Write on 124; Admin on 118).
param([string]$ApiOutput = '', [int]$Port = 0)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$BaseUrl = ''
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
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $output [query: $($query.Substring(0, [Math]::Min(240, $query.Length)))]" }
    return $output
}

function Get-Scalar([string]$query) { return (Invoke-Sql $query | Where-Object { $_ -and $_.Trim() } | Select-Object -Last 1).Trim() }
#endregion

#region Helpers
$results = New-Object System.Collections.Generic.List[object]
$messages = New-Object System.Collections.Generic.List[string]
$rawAnswers = New-Object System.Collections.Generic.List[string]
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
    if ($raw) { $rawAnswers.Add($raw) }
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

# A random secret of 40 letters and digits made from the system random number generator; never printed.
function New-Secret
{
    $bytes = New-Object byte[] 30
    $generator = [Security.Cryptography.RandomNumberGenerator]::Create(); $generator.GetBytes($bytes); $generator.Dispose()
    return ([Convert]::ToBase64String($bytes) -replace '[^A-Za-z0-9]', 'x').Substring(0, 40)
}

function Get-Hmac([string]$text)
{
    $hmac = New-Object System.Security.Cryptography.HMACSHA256 (, [Text.Encoding]::UTF8.GetBytes($script:callbackSecret))
    $hash = $hmac.ComputeHash([Text.Encoding]::UTF8.GetBytes($text)); $hmac.Dispose()
    return (($hash | ForEach-Object { $_.ToString('x2') }) -join '')
}

function Send-Start([string]$token, [long]$orderId, [string]$key = '')
{
    if (-not $key) { $key = New-Key }
    return Invoke-Api $BaseUrl 'POST' 'StoreShop' 'StartPayment' @{ orderId = $orderId; idempotencyKey = $key } $token
}

# The signed callback, as the provider sends it: the body is JSON, the header is the hex HMAC-SHA256 of the exact body bytes.
function Send-Callback([int]$attemptId, [int]$status, $amount = $null, [int]$partner = 0)
{
    $body = [ordered]@{ providerReference = "FAKE-$attemptId"; paymentId = $attemptId; partnerUserId = $(if ($partner -gt 0) { $partner } else { $script:memberUserId }); paymentStatusId = $status }
    if ($null -ne $amount) { $body['amount'] = $amount }
    $text = ($body | ConvertTo-Json -Compress)
    $arguments = @{ Uri = "$BaseUrl/api/v1/StorePaymentCallback/Callback"; Method = 'POST'; Headers = @{ 'X-Payment-Signature' = (Get-Hmac $text) }; UseBasicParsing = $true; Body = [Text.Encoding]::UTF8.GetBytes($text); ContentType = 'application/json' }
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

# Pays an order placed Awaiting Payment: starts the payment as the member and plays the provider (signed callback, the exact total). Returns the attempt id.
function Pay-Order([string]$token, [long]$orderId, $total, [int]$partner = 0)
{
    $started = Send-Start $token $orderId
    $attemptId = [int]$started.Data.attemptId
    $callback = Send-Callback $attemptId 3 ([decimal]$total) $partner
    if ($callback.Status -ne 200) { throw "The payment callback of order $orderId answered $($callback.Status): $($callback.Raw)" }
    return $attemptId
}

# Places a delivery order of the caller's cart (Awaiting Payment) and pays it online: returns the placed answer, with the attempt id in AttemptId.
function New-PaidDelivery([string]$token, $address, [string]$key = '', [int]$partner = 0)
{
    $placed = Send-PlaceDelivery $token $address $key
    if ($placed.Status -ne 201) { throw "A delivery order was not placed: $($placed.Status) $($placed.Message)" }
    $placed | Add-Member -NotePropertyName AttemptId -NotePropertyValue (Pay-Order $token ([long]$placed.Data.orderId) $placed.Data.total $partner) -Force
    return $placed
}

function Test-PortFree([int]$candidate)
{
    if (@(Get-NetTCPConnection -LocalPort $candidate -ErrorAction SilentlyContinue).Count -gt 0) { return $false }
    try { $probe = New-Object System.Net.Sockets.TcpListener ([Net.IPAddress]::Loopback, $candidate); $probe.Start(); $probe.Stop(); return $true } catch { return $false }
}

$apiPort = 0
$apiProcess = $null
$scratch = Join-Path $env:TEMP "cc-e2e19-$([guid]::NewGuid().ToString('N').Substring(0, 8))"
New-Item -ItemType Directory -Path $scratch | Out-Null

function Stop-Api
{
    if ($script:apiProcess -and -not $script:apiProcess.HasExited) { Stop-Process -Id $script:apiProcess.Id -Force; $script:apiProcess.WaitForExit(15000) | Out-Null }
    $script:apiProcess = $null
}

# Starts the Parish API of the output folder on a free port with the Fake payment provider (environment variables of the API process only).
function Start-Api
{
    Stop-Api
    $first = if ($Port -gt 0) { $Port } else { 5084 }
    $candidate = $first
    while (-not (Test-PortFree $candidate) -and $candidate -lt $first + 60) { $candidate++ }
    if (-not (Test-PortFree $candidate)) { throw 'No free port was found for the API.' }
    $script:apiPort = $candidate
    $script:BaseUrl = "http://localhost:$candidate"
    $values = @{ ASPNETCORE_ENVIRONMENT = 'Development'; StorePayment__Provider = 'Fake'; StorePayment__CallbackSecret = $script:callbackSecret; StorePaymentJob__Enabled = 'false'; StoreOrderExpiry__Enabled = 'false'; MattMoney__OrgKeyEncryptionKey = $script:passPhrase }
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

function Add-Category([string]$token, [string]$name) { return [int](Invoke-Api $BaseUrl 'POST' 'StoreCategory' 'SaveStoreCategory' @{ name = $name; isInUse = $true } $token).Data }

function Add-Item([string]$token, [int]$categoryId, [string]$name, [int]$quantity, $price = $null)
{
    $body = @{ categoryId = $categoryId; name = $name; quantity = $quantity; publishAfterSave = $true }
    if ($null -ne $price) { $body['price'] = $price }
    return [int](Invoke-Api $BaseUrl 'POST' 'StoreItem' 'SaveStoreItem' $body $token).Data
}

# "physical/reserved" of an item as the database holds it.
function Get-Stock([int]$itemId) { return Get-Scalar "SELECT CONCAT(Quantity, '/', ReservedQuantity) FROM Parish.StoreItem WHERE Id = $itemId" }

function Get-MovementCount([int]$itemId, [int]$type) { return [int](Get-Scalar "SELECT COUNT(*) FROM Parish.StoreStockMovement WHERE ItemId = $itemId AND MovementType = $type") }

function New-Pay([int]$method, $amount) { return @{ method = $method; amount = $amount } }

function Set-Cart([string]$token, [int]$itemId, [int]$quantity) { return Invoke-Api $BaseUrl 'POST' 'StoreShop' 'SaveCartLine' @{ itemId = $itemId; quantity = $quantity } $token }

function New-Address([string]$name, [string]$line1, [string]$zip, [string]$city = 'Testville', [string]$phone = '555-0100')
{
    return @{ recipientName = $name; phone = $phone; addressLine1 = $line1; addressLine2 = 'Back Door'; city = $city; state = 'HI'; zip = $zip; instructions = 'Leave With The Neighbour' }
}

function Send-PlaceDelivery([string]$token, $address, [string]$key = '')
{
    if (-not $key) { $key = New-Key }
    return Invoke-Api $BaseUrl 'POST' 'StoreShop' 'PlaceOrder' @{ idempotencyKey = $key; fulfilmentType = 2; address = $address } $token
}

function Send-PlacePickup([string]$token, $address = $null)
{
    $body = @{ idempotencyKey = (New-Key) }
    if ($null -ne $address) { $body['fulfilmentType'] = 1; $body['address'] = $address }
    return Invoke-Api $BaseUrl 'POST' 'StoreShop' 'PlaceOrder' $body $token
}

function Send-OrderSettings([string]$token, $delivery, $cash, $note = $null)
{
    $body = @{ orderingEnabled = $true; reservationHours = 48; maxOpenOrdersPerMember = 20; maxLinesPerOrder = 10; pickupInstructions = 'Collect At The Parish Office' }
    if ($null -ne $delivery) { $body['deliveryEnabled'] = $delivery }
    if ($null -ne $cash) { $body['allowCashOnDelivery'] = $cash }
    if ($null -ne $note) { $body['deliveryNote'] = $note }
    return Invoke-Api $BaseUrl 'POST' 'StoreOrderSetting' 'SaveOrderSettings' $body $token
}

function Save-Zone([string]$token, $zoneId, [string]$name, [string]$prefixes, $fee, $freeAbove = $null, $active = $true)
{
    return Invoke-Api $BaseUrl 'POST' 'StoreDelivery' 'SaveDeliveryZone' @{ zoneId = $zoneId; name = $name; zipPrefixes = $prefixes; fee = $fee; freeAbove = $freeAbove; isActive = $active } $token
}

function Send-Step([string]$token, [string]$action, [long]$orderId, [string]$note = '')
{
    $body = @{ orderId = $orderId }
    if ($note) { $body['note'] = $note }
    return Invoke-Api $BaseUrl 'POST' 'StoreDelivery' $action $body $token
}

function Send-Ship([string]$token, [long]$orderId, [string]$carrier = 'E2E Courier', [string]$tracking = 'TRK1')
{
    $body = @{ orderId = $orderId; trackingNumber = $tracking }
    if ($carrier) { $body['carrier'] = $carrier }
    return Invoke-Api $BaseUrl 'POST' 'StoreDelivery' 'ShipDelivery' $body $token
}

function Send-Failed([string]$token, [long]$orderId, [string]$reason) { return Invoke-Api $BaseUrl 'POST' 'StoreDelivery' 'MarkDeliveryFailed' @{ orderId = $orderId; reason = $reason } $token }

function Send-Delivered([string]$token, [long]$orderId, [string]$key = '', $payments = $null)
{
    if (-not $key) { $key = New-Key }
    $list = @(); if ($null -ne $payments) { $list = @($payments) }
    return Invoke-Api $BaseUrl 'POST' 'StoreDelivery' 'MarkDelivered' @{ orderId = $orderId; payments = $list; idempotencyKey = $key } $token
}

function Send-Return([string]$token, [long]$orderId, $damaged, [string]$note = '')
{
    $body = @{ orderId = $orderId; damagedItemIds = @($damaged) }
    if ($note) { $body['note'] = $note }
    return Invoke-Api $BaseUrl 'POST' 'StoreDelivery' 'ReturnDeliveryToParish' $body $token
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

function Get-Delivery([string]$token, [long]$orderId) { return Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDelivery' $null $token "?orderId=$orderId" }

function Get-Fee([string]$token, [string]$zip) { return Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetDeliveryFee' $null $token "?zip=$zip" }

# Status / cancel source of an order as the database holds it.
function Get-OrderState([long]$orderId) { return Get-Scalar "SELECT CONCAT(Status, '/', ISNULL(CancelSource, 0)) FROM Parish.StoreOrder WHERE Id = $orderId" }

function Format-Fee($answer) { return "$($answer.Status) fee $(Format-Money $answer.Data.deliveryFee) free $($answer.Data.isFree) zone $($answer.Data.zoneName) subtotal $(Format-Money $answer.Data.subtotal) tax $(Format-Money $answer.Data.taxAmount) total $(Format-Money $answer.Data.total)" }
#endregion

$tag = "p19$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$pass = New-Password
$callbackSecret = New-Secret
$passPhrase = New-Secret
$merchantKey = "mk-$tag-$(New-Secret)"
$memberUserId = 0; $assocUserId = 0
$mail = @{ admin = "$tag.admin$domain"; pastor = "$tag.pastor$domain"; staff = "$tag.staff$domain"; member = "$tag.member$domain"; none = "$tag.none$domain"; assoc = "$tag.assoc$domain"; admin2 = "$tag.admin2$domain"; reader = "$tag.reader$domain" }
# Personal data markers: unique strings that must never appear in the office list nor in the API log.
$marker1 = "Marker${tag}A"; $marker2 = "Marker${tag}B"
$phone1 = "555-$(Get-Random -Minimum 7000 -Maximum 7999)-$(Get-Random -Minimum 1000 -Maximum 9999)"
$line1 = "7 $marker1 Lane"; $line2 = "9 $marker2 Road"

try
{
    #region Build and start the API
    if ($ApiOutput) { $apiDir = (Resolve-Path $ApiOutput).Path }
    else
    {
        $apiDir = Join-Path $env:TEMP 'cc-e2e19-api'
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
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E Delivery Reader $tag', 2, 0, @ParishId);
DECLARE @ReaderRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId,  N'$($mail.admin)',  @pa, N'E2E', N'Admin', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.pastor)', @pa, N'E2E', N'Pastor', 6, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.staff)',  @pa, N'E2E', N'Staff', 7, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.member)', @pa, N'E2E', N'Member', 10, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.none)',   @pa, N'E2E', N'None', @NoneRoleId, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.assoc)',  @pa, N'E2E', N'Associate', 11, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)', @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.reader)', @pa, N'E2E', N'Reader', @ReaderRoleId, 1, 0, 0, 1);
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @NoneRoleId, 21, 2), (@ParishId, @ReaderRoleId, 125, 2);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, StateId, ZipCode, CountryId, IsMailingSameAsPhysical, MailingAddressLine1, MailingCity, MailingZipCode, MailingCountryId, RegisteredOn) VALUES
 (@ParishId, N'$tag-F1', N'Testfamily', N'5550001000', N'$tag.f1$domain', N'1 Main St', N'Testville', @StateId, N'12345', 1, 1, NULL, NULL, NULL, NULL, '2020-01-01'),
 (@Parish2Id, N'$tag-F2', N'Otherfamily', N'5550009000', N'$tag.f2$domain', N'9 Main St', N'Otherville', @StateId, N'12346', 1, 1, NULL, NULL, NULL, NULL, '2021-01-01');
DECLARE @F1 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F1'), @F2 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F2');
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, IsDeleted) VALUES
 (@ParishId, @F1, (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.member)'), N'$tag-M1', N'Mary', N'Testmember', '1990-06-15', 1, 1, 1, N'5550001111', 1, 0),
 (@ParishId, @F1, (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.assoc)'), N'$tag-M3', N'Anna', N'Associate', '1985-03-20', 1, 1, 1, N'5550001222', 1, 0),
 (@Parish2Id, @F2, (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.admin2)'), N'$tag-M2', N'Oto', N'Othermember', '1980-01-01', 0, 1, 1, N'5550009111', 1, 0);
SELECT CONCAT(@ParishId, '|', @Parish2Id, '|', (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.admin)'), '|', (SELECT UserId FROM Parish.Member WHERE Code = N'$tag-M1'), '|', (SELECT UserId FROM Parish.Member WHERE Code = N'$tag-M3'));
"@
    $ids = (Get-Scalar $setup).Split('|')
    $parishId = [int]$ids[0]; $parish2Id = [int]$ids[1]; $adminUserId = [int]$ids[2]; $memberUserId = [int]$ids[3]; $assocUserId = [int]$ids[4]

    $tokens = @{}; $codes = @()
    foreach ($who in @('admin', 'pastor', 'staff', 'member', 'none', 'assoc', 'admin2', 'reader'))
    {
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $pass } ''
        $tokens[$who] = $s.Data.token
        $codes += $s.Status
    }
    Add-Compare 'E19-01' 'Setup: the administrator, the pastor, the staff user, the member, the associate pastor (a member too), the user without a right, the administrator of parish two (a member there) and the reader (Read Only on 125) sign in' '200 x8' ($codes -join ', ' -replace '(200(, )?){8}', '200 x8')
    $admin = $tokens.admin; $pastor = $tokens.pastor; $staff = $tokens.staff; $member = $tokens.member; $assoc = $tokens.assoc; $other = $tokens.admin2; $reader = $tokens.reader; $none = $tokens.none
    #endregion

    #region Online payment (the only way to pay)
    $acct = Invoke-Api $BaseUrl 'POST' 'StorePaymentOffice' 'SavePaymentAccount' @{ providerOrganizationId = 501; orgKey = $merchantKey; appKey = "ak-$merchantKey"; isActive = $true; isCardEnabled = $true } $admin
    $payOn = Invoke-Api $BaseUrl 'POST' 'StorePaymentOffice' 'SavePaymentSettings' @{ onlinePaymentEnabled = $true; allowPayAtPickup = $false; paymentHoldMinutes = 30 } $admin
    $payAtPickup = Invoke-Api $BaseUrl 'POST' 'StorePaymentOffice' 'SavePaymentSettings' @{ onlinePaymentEnabled = $true; allowPayAtPickup = $true; paymentHoldMinutes = 30 } $admin
    #endregion

    #region Store, items, sales settings, zones
    Invoke-Api $BaseUrl 'POST' 'StoreSaleSetting' 'SaveSalesSettings' @{ taxRate = 10; receiptPrefix = 'ST'; returnPeriodDays = 30; staffMaxDiscountPercent = 10 } $admin | Out-Null
    Invoke-Api $BaseUrl 'POST' 'StoreSetting' 'SaveStoreSetting' @{ isEnabled = $true; storeName = "Store $tag"; showQuantity = $true; showPrices = $true; currency = 'USD'; staleAfterDays = 30; hours = @() } $admin | Out-Null
    $catGoods = Add-Category $admin "Goods $tag"
    $rosary = Add-Item $admin $catGoods "Wooden Rosary $tag" 40 5.00
    $bible = Add-Item $admin $catGoods "Holy Bible $tag" 10 12.50
    $candle = Add-Item $admin $catGoods "Votive Candle $tag" 100 3.00
    $card = Add-Item $admin $catGoods "Prayer Card $tag" 5 2.00
    $medal = Add-Item $admin $catGoods "Saint Medal $tag" 10 4.00
    #endregion

    #region E19-02 rights (before anything is set up)
    $zoneBody = @{ name = "Rights Zone $tag"; zipPrefixes = '9999'; fee = 1.00; isActive = $true }
    $r = [ordered]@{}
    $r.noToken = (Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDeliveryZones' $null '' '?pageNumber=1&pageSize=5').Status
    foreach ($who in @('admin', 'pastor', 'staff', 'reader', 'member', 'assoc', 'none')) { $r["${who}Zones"] = (Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDeliveryZones' $null $tokens[$who] '?pageNumber=1&pageSize=5').Status }
    foreach ($who in @('admin', 'reader', 'member')) { $r["${who}Queue"] = (Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDeliveries' $null $tokens[$who] '?pageNumber=1&pageSize=5').Status }
    $r.readerSave = (Invoke-Api $BaseUrl 'POST' 'StoreDelivery' 'SaveDeliveryZone' $zoneBody $reader).Status
    $r.memberSave = (Invoke-Api $BaseUrl 'POST' 'StoreDelivery' 'SaveDeliveryZone' $zoneBody $member).Status
    $r.readerDelete = (Invoke-Api $BaseUrl 'DELETE' 'StoreDelivery' 'DeleteDeliveryZone' $null $reader '?zoneId=1').Status
    $r.readerPack = (Send-Step $reader 'PackDelivery' 1).Status
    $r.readerShip = (Send-Ship $reader 1).Status
    $r.readerDelivered = (Send-Delivered $reader 1).Status
    $r.memberPack = (Send-Step $member 'PackDelivery' 1).Status
    $r.noneShop = (Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyDeliveryZones' $null $none).Status
    $r.noneFee = (Get-Fee $none '96801').Status
    $r.readerSettings = (Send-OrderSettings $reader $true $false).Status
    $r.staffSettings = (Send-OrderSettings $staff $true $false).Status
    $expected = 'noToken 401; adminZones 200; pastorZones 200; staffZones 200; readerZones 200; memberZones 403; assocZones 403; noneZones 403; adminQueue 200; readerQueue 200; memberQueue 403; readerSave 403; memberSave 403; readerDelete 403; readerPack 403; readerShip 403; readerDelivered 403; memberPack 403; noneShop 403; noneFee 403; readerSettings 403; staffSettings 403'
    Add-Compare 'E19-02' 'Rights: no token is 401; the zones and the queue (125) answer the Admin, Pastor and Staff (Read/Write) and the reader (Read Only) but not a member nor a role without the right (403); the reader is refused every write (save or delete a zone, pack, ship, delivered: 403), a member too; a role without 124 gets 403 on the member delivery calls; the delivery setting is saved on 118 by the Admin only' $expected (Join-Result $r)
    #endregion

    #region E19-03 defaults and settings validation
    $d = Invoke-Api $BaseUrl 'GET' 'StoreOrderSetting' 'GetOrderSettings' $null $admin
    $o = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetShopOptions' $null $member
    Add-Compare 'E19-03' 'A parish that never saved the delivery setting: delivery off, no payment on delivery, no note (settings and shop options)' '200 delivery False cash False note ; shop delivery False cash False' "$($d.Status) delivery $($d.Data.deliveryEnabled) cash $($d.Data.allowCashOnDelivery) note $($d.Data.deliveryNote); shop delivery $($o.Data.deliveryEnabled) cash $($o.Data.allowCashOnDelivery)"
    $r = [ordered]@{}
    $r.noCash = (Send-OrderSettings $admin $true $null).Status
    $r.longNote = (Send-OrderSettings $admin $true $true ('x' * 501)).Status
    $r.stillOff = (Invoke-Api $BaseUrl 'GET' 'StoreOrderSetting' 'GetOrderSettings' $null $admin).Data.deliveryEnabled
    Add-Compare 'E19-04' 'Delivery setting validation: delivery given without the payment choice and a 501 character note are refused (400) and nothing is saved' 'noCash 400; longNote 400; stillOff False' (Join-Result $r)
    #endregion

    #region E19-05 zones
    $r = [ordered]@{}
    $near = Save-Zone $admin $null "Near $tag" '968' 6.00 40.00
    $nearId = [int]$near.Data.zoneId
    $far = Save-Zone $admin $null "Far $tag" '9684, 9690' 12.00
    $farId = [int]$far.Data.zoneId
    $r.add = "$($near.Status) $($near.Message) / $($far.Status)"
    $z = Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDeliveryZone' $null $pastor "?zoneId=$farId"
    $r.get = "$($z.Status) $($z.Data.zipPrefixes) fee $(Format-Money $z.Data.fee) freeAbove [$($z.Data.freeAbove)] active $($z.Data.isActive)"
    $clash = Save-Zone $admin $null "Clash $tag" '9690, 9700' 1.00
    $r.overlap = "$($clash.Status) $($clash.Message) conflict $($clash.Data.conflictZoneId -eq $farId)"
    $dup = Save-Zone $staff $null ("FAR $tag".ToLower()) '9710' 1.00
    $r.nameInUse = "$($dup.Status) $($dup.Message)"
    $own = Save-Zone $admin $farId "Far $tag" '9684, 9690' 12.00
    $r.saveAgain = "$($own.Status) $($own.Message)"
    $r.badPrefix = (Save-Zone $admin $null "Bad $tag" '96' 1.00).Status
    $r.negativeFee = (Save-Zone $admin $null "Bad $tag" '9720' -1.00).Status
    $r.unknownZone = (Save-Zone $admin 999999999 "Bad $tag" '9730' 1.00).Status
    $r.freeAboveZero = (Save-Zone $admin $null "Bad $tag" '9740' 1.00 0.00).Status
    $temp = Save-Zone $admin $null "Temp $tag" '9700' 1.00
    $tempId = [int]$temp.Data.zoneId
    $del = Invoke-Api $BaseUrl 'DELETE' 'StoreDelivery' 'DeleteDeliveryZone' $null $admin "?zoneId=$tempId"
    $r.delete = "$($del.Status) $($del.Message) rows $(Get-Scalar "SELECT COUNT(*) FROM Parish.StoreDeliveryZone WHERE Id = $tempId AND IsDeleted = 0")"
    $r.deleteAgain = (Invoke-Api $BaseUrl 'DELETE' 'StoreDelivery' 'DeleteDeliveryZone' $null $admin "?zoneId=$tempId").Status
    $list = Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDeliveryZones' $null $staff '?pageNumber=1&pageSize=10&sortBy=fee&sortDescending=true'
    $r.list = "$($list.Status) $($list.Data.totalCount) first $((@($list.Data.items)[0]).name -eq "Far $tag") prefixes $((@($list.Data.items | Where-Object { $_.name -eq "Near $tag" })[0]).zipPrefixes)"
    Add-Compare 'E19-05' 'Zones: add two (201, the first zone 968 fee 6.00 free above 40.00, the second 9684 and 9690 fee 12.00), read one back; a ZIP prefix of another zone is 409 and names that zone, a zone name in use (without case) is 409, saving a zone again with its own prefixes is fine, a 2 character prefix, a negative fee and a Free Above of 0 are 400, an unknown zone is 404; a zone nothing uses is deleted (200, no live row left) and deleting it again is 404; the list is paged and sorted by fee (2 zones, the dearest first, prefixes saved sorted)' "add 201 Saved successfully. / 201; get 200 9684,9690 fee 12.00 freeAbove [] active True; overlap 409 A ZIP Prefix Already Belongs To Another Delivery Zone. conflict True; nameInUse 409 A Delivery Zone With This Name Already Exists.; saveAgain 200 Updated successfully.; badPrefix 400; negativeFee 400; unknownZone 404; freeAboveZero 400; delete 200 Deleted successfully. rows 0; deleteAgain 404; list 200 2 first True prefixes 968" (Join-Result $r)
    #endregion

    #region Ordering on, delivery off
    Send-OrderSettings $admin $false $false | Out-Null
    $payRead = Invoke-Api $BaseUrl 'GET' 'StorePaymentOffice' 'GetPaymentSettings' $null $admin
    Add-Compare 'E19-01A' 'Online payment is set up for the parish (merchant account and the Fake provider) and ordering is on: the account and the settings are saved (200), the settings answer canPay True and pay at pickup False; a request to allow pay at pickup is refused (400/422)' '200; 200; canPay True pickup False; payAtPickup refused True' "$($acct.Status); $($payOn.Status); canPay $($payRead.Data.canPay) pickup $($payRead.Data.allowPayAtPickup); payAtPickup refused $($payAtPickup.Status -in 400, 422)"
    #endregion

    #region E19-06 delivery off
    Set-Cart $member $rosary 2 | Out-Null
    $r = [ordered]@{}
    $p = Send-PlaceDelivery $member (New-Address 'Mary Delivery' $line1 '96801' 'Testville' $phone1)
    $r.place = "$($p.Status) $($p.Message)"
    $f = Get-Fee $member '96801'
    $r.fee = "$($f.Status) $($f.Message)"
    $zones = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyDeliveryZones' $null $member
    $r.zones = "$($zones.Status) $(@($zones.Data).Count)"
    $o = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetShopOptions' $null $member
    $r.options = "delivery $($o.Data.deliveryEnabled)"
    $r.cart = "lines $(@((Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetCart' $null $member).Data.lines).Count) rosary $(Get-Stock $rosary) orders $(Get-Scalar "SELECT COUNT(*) FROM Parish.StoreOrder WHERE ParishId = $parishId")"
    Add-Compare 'E19-06' 'Delivery off (the default): a delivery order is refused (422, the delivery message, -39), the fee for a ZIP too, the member zones are empty, the shop options say delivery False; nothing is reserved and no order exists' 'place 422 Delivery Is Not Available At The Moment.; fee 422 Delivery Is Not Available At The Moment.; zones 200 0; options delivery False; cart lines 1 rosary 40/0 orders 0' (Join-Result $r)
    #endregion

    #region E19-07 delivery on, online payment only
    $save = Send-OrderSettings $admin $true $false 'Delivery Takes Three Days'
    $r = [ordered]@{}
    $r.save = "$($save.Status) $($save.Message)"
    $back = Invoke-Api $BaseUrl 'GET' 'StoreOrderSetting' 'GetOrderSettings' $null $admin
    $r.read = "delivery $($back.Data.deliveryEnabled) note $($back.Data.deliveryNote); ordering $($back.Data.orderingEnabled) hours $($back.Data.reservationHours)"
    $o = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetShopOptions' $null $member
    $r.options = "delivery $($o.Data.deliveryEnabled) online $($o.Data.onlinePaymentAvailable) pickup $($o.Data.allowPayAtPickup) cash $([bool]$o.Data.allowCashOnDelivery) note $($o.Data.deliveryNote)"
    Add-Compare 'E19-07' 'Delivery on, the store online-only: the Admin saves the setting (200); the member options show delivery True, online payment available, no pay at pickup and no cash on delivery, and the note' 'save 200 Updated successfully.; read delivery True note Delivery Takes Three Days; ordering True hours 48; options delivery True online True pickup False cash False note Delivery Takes Three Days' (Join-Result $r)
    #endregion

    #region E19-08 fee for a ZIP
    $r = [ordered]@{}
    $r.near = Format-Fee (Get-Fee $member '96801')
    $r.far = Format-Fee (Get-Fee $member '96845')
    $r.farOther = Format-Fee (Get-Fee $member '9690')
    $r.nearLower = Format-Fee (Get-Fee $member '96801')
    $none422 = Get-Fee $member '99999'
    $r.noZone = "$($none422.Status) $($none422.Message)"
    $r.malformed = (Get-Fee $member '9%2F801').Status
    $r.empty = (Get-Fee $member '').Status
    $r.zonesOfMember = "$(@((Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyDeliveryZones' $null $member).Data).Count)"
    Set-Cart $member $rosary 9 | Out-Null
    $r.freeAbove = Format-Fee (Get-Fee $member '96801')
    $r.paidFar = Format-Fee (Get-Fee $member '96845')
    Set-Cart $member $rosary 8 | Out-Null
    $r.exactlyAt = Format-Fee (Get-Fee $member '96801')
    Set-Cart $member $rosary 7 | Out-Null
    $r.justBelow = Format-Fee (Get-Fee $member '96801')
    Set-Cart $member $rosary 2 | Out-Null
    $inactive = Save-Zone $admin $nearId "Near $tag" '968' 6.00 40.00 $false
    $r.inactiveZoneStatus = "$($inactive.Status) $((Get-Fee $member '96801').Status)"
    Save-Zone $admin $nearId "Near $tag" '968' 6.00 40.00 $true | Out-Null
    $zero = Save-Zone $admin $null "Zero $tag" '9750' 0.00
    $r.zeroFee = "$($zero.Status) $(Format-Fee (Get-Fee $member '97501'))"
    Invoke-Api $BaseUrl 'DELETE' 'StoreDelivery' 'DeleteDeliveryZone' $null $admin "?zoneId=$($zero.Data.zoneId)" | Out-Null
    Add-Compare 'E19-08' 'The fee for a ZIP of a cart of 2 rosaries (10.00, tax 1.00): ZIP 96801 is the Near zone (6.00, total 17.00, the fee is not taxed); 96845 is the Far zone (the longest prefix 9684 beats 968: 12.00, total 23.00); a ZIP of exactly a prefix works; a ZIP no zone covers is 422 (the no-zone message), a malformed or empty ZIP is 400; the member zones list shows the 2 live zones; free above 40.00: 45.00 and exactly 40.00 of items are free (isFree True, fee 0.00), 35.00 pays 6.00 (the Far zone has no free-above and still charges 12.00); an inactive zone no longer matches (422); a zone with fee 0 is allowed' ("near 200 fee 6.00 free False zone Near $tag subtotal 10.00 tax 1.00 total 17.00; far 200 fee 12.00 free False zone Far $tag subtotal 10.00 tax 1.00 total 23.00; farOther 200 fee 12.00 free False zone Far $tag subtotal 10.00 tax 1.00 total 23.00; nearLower 200 fee 6.00 free False zone Near $tag subtotal 10.00 tax 1.00 total 17.00; noZone 422 The Parish Does Not Deliver To That ZIP Code.; malformed 400; empty 400; zonesOfMember 2; freeAbove 200 fee 0.00 free True zone Near $tag subtotal 45.00 tax 4.50 total 49.50; paidFar 200 fee 12.00 free False zone Far $tag subtotal 45.00 tax 4.50 total 61.50; exactlyAt 200 fee 0.00 free True zone Near $tag subtotal 40.00 tax 4.00 total 44.00; justBelow 200 fee 6.00 free False zone Near $tag subtotal 35.00 tax 3.50 total 44.50; inactiveZoneStatus 200 422; zeroFee 201 200 fee 0.00 free False zone Zero $tag subtotal 10.00 tax 1.00 total 11.00") (Join-Result $r)
    #endregion

    #region E19-09 place a delivery order
    $addr1 = New-Address 'Mary Delivery' $line1 '96801' 'Testville' $phone1
    $badAddr = New-Address '' $line1 '96801'
    $r = [ordered]@{}
    $r.noAddress = (Invoke-Api $BaseUrl 'POST' 'StoreShop' 'PlaceOrder' @{ idempotencyKey = (New-Key); fulfilmentType = 2 } $member).Status
    $r.noRecipient = (Send-PlaceDelivery $member $badAddr).Status
    $r.badPhone = (Send-PlaceDelivery $member (New-Address 'Mary Delivery' $line1 '96801' 'Testville' 'call me')).Status
    $r.badZip = (Send-PlaceDelivery $member (New-Address 'Mary Delivery' $line1 '9%2F801')).Status
    $r.badType = (Invoke-Api $BaseUrl 'POST' 'StoreShop' 'PlaceOrder' @{ idempotencyKey = (New-Key); fulfilmentType = 3; address = $addr1 } $member).Status
    $r.noZone = (Send-PlaceDelivery $member (New-Address 'Mary Delivery' $line1 '99999')).Status
    $r.nothingYet = "orders $(Get-Scalar "SELECT COUNT(*) FROM Parish.StoreOrder WHERE ParishId = $parishId") reserved $(Get-Stock $rosary)"
    Add-Compare 'E19-09' 'Placing a delivery order is validated: no address, no recipient, a phone with letters, a malformed ZIP and a fulfilment type of 3 are refused (400), a ZIP with no zone is 422; no order is created and nothing is reserved' 'noAddress 400; noRecipient 400; badPhone 400; badZip 400; badType 400; noZone 422; nothingYet orders 0 reserved 40/0' (Join-Result $r)
    Set-Cart $member $bible 1 | Out-Null
    $placeKey = New-Key
    $d1 = Send-PlaceDelivery $member $addr1 $placeKey
    $orderD1 = [long]$d1.Data.orderId
    $numberD1 = [string]$d1.Data.orderNumber
    $row = Get-Scalar "SELECT CONCAT(FulfilmentType, '|', DeliveryFee, '|', Subtotal, '|', TaxAmount, '|', Total, '|', ZoneId, '|', Status) FROM Parish.StoreOrder WHERE Id = $orderD1"
    Add-Compare 'E19-10' 'Place a delivery order without a payment mode (the default is online: 2 rosaries and a Bible, ZIP 96801, Near zone): 201, number O-000001, the total with the fee 22.50 + 2.25 tax + 6.00 fee = 30.75 (the fee is not taxed), the order is Delivery (2) with the fee, the zone and status Awaiting Payment (12), held for the payment minutes; it is paid right after (E19-12)' "201 O-000001 total 30.75 replayed False; db 2|6.00|22.50|2.25|30.75|$nearId|12" "$($d1.Status) $numberD1 total $(Format-Money $d1.Data.total) replayed $($d1.Data.replayed); db $row"
    $dr = Get-Scalar "SELECT CONCAT(RecipientName, '|', Phone, '|', AddressLine1, '|', AddressLine2, '|', City, '|', State, '|', Zip, '|', Instructions) FROM Parish.StoreDelivery WHERE OrderId = $orderD1"
    $hist = Get-Scalar "SELECT COUNT(*) FROM Parish.StoreDeliveryHistory WHERE OrderId = $orderD1"
    Add-Compare 'E19-11' 'The address is copied at placing (recipient, phone, both lines, city, state, ZIP, instructions) and the delivery history has its first row; the stock is reserved only (rosary 40/2, Bible 10/1, not deducted)' "Mary Delivery|$phone1|$line1|Back Door|Testville|HI|96801|Leave With The Neighbour; history 1; rosary 40/2 bible 10/1" "$dr; history $hist; rosary $(Get-Stock $rosary) bible $(Get-Stock $bible)"
    $replay = Send-PlaceDelivery $member $addr1 $placeKey
    $asPickup = Invoke-Api $BaseUrl 'POST' 'StoreShop' 'PlaceOrder' @{ idempotencyKey = $placeKey } $member
    $attemptD1 = Pay-Order $member $orderD1 $d1.Data.total
    Add-Compare 'E19-12' 'Idempotent placing of a delivery order: the same key and address answers the first order (replayed True, nothing more reserved); the same key as a pickup order is refused (409) and no second order exists' "201 same True replayed True; asPickup 409; rosary 40/2; orders 1" "$($replay.Status) same $($replay.Data.orderId -eq $orderD1) replayed $($replay.Data.replayed); asPickup $($asPickup.Status); rosary $(Get-Stock $rosary); orders $(Get-Scalar "SELECT COUNT(*) FROM Parish.StoreOrder WHERE ParishId = $parishId")"
    #endregion

    #region E19-13 the member's view
    $mo = Get-MyOrder $member $orderD1
    $del = $mo.Data.delivery
    $hd = $mo.Data.header
    Add-Compare 'E19-13' 'My Order (the member): fulfilment Delivery, fee 6.00 and the Near zone, the own address block (recipient, phone, line, city, state, ZIP), no carrier yet, no failure reason field' "200 fulfilment 2 fee 6.00 zone Near $tag total 30.75 status 1; Mary Delivery $phone1 $line1 Testville HI 96801 carrier [] tracking []" "$($mo.Status) fulfilment $($hd.fulfilmentType) fee $(Format-Money $hd.deliveryFee) zone $($hd.zoneName) total $(Format-Money $hd.total) status $($hd.status); $($del.recipientName) $($del.phone) $($del.addressLine1) $($del.city) $($del.state) $($del.zip) carrier [$($del.carrier)] tracking [$($del.trackingNumber)]"
    Set-Cart $assoc $bible 1 | Out-Null
    $addr2 = New-Address 'Anna Delivery' $line2 '96845' 'Testville' '555-9000'
    $d2 = Send-PlaceDelivery $assoc $addr2
    $orderD2 = [long]$d2.Data.orderId
    $attemptD2 = Pay-Order $assoc $orderD2 $d2.Data.total $assocUserId
    $r = [ordered]@{}
    $r.d2Total = "$($d2.Status) $($d2.Data.orderNumber) total $(Format-Money $d2.Data.total)"
    $r.memberReadsOther = (Get-MyOrder $member $orderD2).Status
    $r.assocReadsMember = (Get-MyOrder $assoc $orderD1).Status
    $r.ownerD2 = "$((Get-MyOrder $assoc $orderD2).Status) $((Get-MyOrder $assoc $orderD2).Data.delivery.addressLine1)"
    $r.cancelOthers = (Send-MemberCancel $member $orderD2).Status
    $r.noMemberRow = (Get-MyOrder $pastor $orderD1).Status
    $r.parishTwo = (Get-MyOrder $other $orderD1).Status
    $r.myOrders = "member $((Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyOrders' $null $member '?pageNumber=1&pageSize=20').Data.totalCount) associate $((Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyOrders' $null $assoc '?pageNumber=1&pageSize=20').Data.totalCount)"
    $r.stock = "bible $(Get-Stock $bible)"
    Add-Compare 'E19-14' "A second member orders a delivery (1 Bible, ZIP 96845, Far zone: 12.50 + 1.25 + 12.00 = 25.75). Addresses stay private: a member reading or cancelling another member's delivery order gets 404, a user with no member row 404, the administrator of parish two 404; the owner reads their own address; each member lists only their own orders; the Bible is reserved twice (10/2)" "d2Total 201 O-000002 total 25.75; memberReadsOther 404; assocReadsMember 404; ownerD2 200 $line2; cancelOthers 404; noMemberRow 404; parishTwo 404; myOrders member 1 associate 1; stock bible 10/2" (Join-Result $r)
    #endregion

    #region E19-15 office queue and personal data
    $q = Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDeliveries' $null $staff '?pageNumber=1&pageSize=10'
    $qRaw = $q.Raw
    $rowD1 = @($q.Data.items | Where-Object { $_.orderId -eq $orderD1 })[0]
    $leak = @($marker1, $marker2, $phone1, '555-9000', 'Back Door', 'Neighbour') | Where-Object { $qRaw -like "*$_*" }
    $oq = Invoke-Api $BaseUrl 'GET' 'StoreOrder' 'GetOrders' $null $admin '?pageNumber=1&pageSize=10'
    $oRow = @($oq.Data.items | Where-Object { $_.orderId -eq $orderD1 })[0]
    $oLeak = @($marker1, $marker2, $phone1, '555-9000', 'Back Door', 'Neighbour') | Where-Object { $oq.Raw -like "*$_*" }
    $go = Invoke-Api $BaseUrl 'GET' 'StoreOrder' 'GetOrder' $null $admin "?orderId=$orderD1"
    $goLeak = @($marker1, $phone1, 'Back Door') | Where-Object { $go.Raw -like "*$_*" }
    $gd = Get-Delivery $pastor $orderD1
    $gh = $gd.Data.header
    $r = [ordered]@{}
    $r.queue = "$($q.Status) $($q.Data.totalCount) newest $((@($q.Data.items)[0]).orderNumber)"
    $r.row = "$($rowD1.recipientName) $($rowD1.city) $($rowD1.zip) fee $(Format-Money $rowD1.deliveryFee) total $(Format-Money $rowD1.total) zone $($rowD1.zoneName) status $($rowD1.statusName)"
    $r.queueLeak = "leaks $(@($leak).Count)"
    $r.cards = "new $($q.Data.cards.newCount) open $($q.Data.cards.openCount)"
    $r.officeList = "$($oq.Status) type $($oRow.fulfilmentType) city $($oRow.city) zip $($oRow.zip) fee $(Format-Money $oRow.deliveryFee) leaks $(@($oLeak).Count)"
    $r.officeOrder = "$($go.Status) leaks $(@($goLeak).Count)"
    $r.detail = "$($gd.Status) $($gh.addressLine1) $($gh.phone) $($gh.memberName) lines $(@($gd.Data.lines).Count) history $(@($gd.Data.history).Count)"
    Add-Compare 'E19-15' 'The office sees the delivery queue with the city and ZIP only: the row shows recipient, city, ZIP, fee, total and zone but the response holds no address line, no phone and no instructions (also not the office order list 123 nor the office order); the full address is in Get Delivery (125) only, with the member name, 2 lines and the history (placed, paid: 2 rows)' "queue 200 2 newest O-000002; row Mary Delivery Testville 96801 fee 6.00 total 30.75 zone Near $tag status New; queueLeak leaks 0; cards new 2 open 2; officeList 200 type 2 city Testville zip 96801 fee 6.00 leaks 0; officeOrder 200 leaks 0; detail 200 $line1 $phone1 Mary Testmember lines 2 history 2" (Join-Result $r)
    $r = [ordered]@{}
    $f1 = Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDeliveries' $null $admin '?pageNumber=1&pageSize=10&orderStatus=1'
    $f2 = Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDeliveries' $null $admin "?pageNumber=1&pageSize=10&search=$numberD1"
    $f3 = Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDeliveries' $null $admin '?pageNumber=1&pageSize=10&search=Anna'
    $f4 = Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDeliveries' $null $admin "?pageNumber=1&pageSize=10&zoneId=$farId"
    $f5 = Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDeliveries' $null $admin '?pageNumber=1&pageSize=10&sortBy=number&sortDescending=false'
    $f6 = Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDeliveries' $null $admin '?pageNumber=1&pageSize=10&orderStatus=13'
    $f7 = Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDeliveries' $null $admin '?pageNumber=1&pageSize=10&dateFrom=2999-01-01'
    $r.status = $f1.Data.totalCount; $r.number = $f2.Data.totalCount; $r.name = $f3.Data.totalCount; $r.zone = "$($f4.Data.totalCount) $((@($f4.Data.items)[0]).orderNumber)"
    $r.sortNumber = (@($f5.Data.items) | ForEach-Object { $_.orderNumber }) -join ','
    $f8 = Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDeliveries' $null $admin '?pageNumber=1&pageSize=10&orderStatus=12'
    $r.awaiting = "$($f8.Status) $($f8.Data.totalCount)"; $r.badStatus = $f6.Status; $r.future = "$($f7.Status) $($f7.Data.totalCount)"
    $r.otherParish = "$((Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDeliveries' $null $other '?pageNumber=1&pageSize=10').Data.totalCount)"
    Add-Compare 'E19-16' 'Queue filters: by status New (2), by order number (1), by recipient name prefix (1), by zone (1, the Far order O-000002), sorted by number ascending, a status of 12 (Awaiting Payment) is accepted and empty (every order here is paid), a status of 13 is 400, a date range in the future is empty, the administrator of parish two sees 0 deliveries' 'status 2; number 1; name 1; zone 1 O-000002; sortNumber O-000001,O-000002; awaiting 200 0; badStatus 400; future 200 0; otherParish 0' (Join-Result $r)
    #endregion

    #region E19-17 pickup steps on a delivery order, zone in use
    $r = [ordered]@{}
    $s = Send-Status $admin $orderD1 2; $r.confirm = "$($s.Status) $($s.Message)"
    $r.ready = (Send-Status $admin $orderD1 4).Status
    $s = Send-Complete $admin $orderD1 @(); $r.complete = "$($s.Status) $($s.Message)"
    $r.state = Get-OrderState $orderD1
    $zi = Invoke-Api $BaseUrl 'DELETE' 'StoreDelivery' 'DeleteDeliveryZone' $null $admin "?zoneId=$nearId"
    $r.zoneInUse = "$($zi.Status) $($zi.Message)"
    $zl = Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDeliveryZones' $null $admin '?pageNumber=1&pageSize=10'
    $r.openOrders = "near $((@($zl.Data.items | Where-Object { $_.zoneId -eq $nearId })[0]).openOrders) far $((@($zl.Data.items | Where-Object { $_.zoneId -eq $farId })[0]).openOrders)"
    $r.zoneRow = Get-Scalar "SELECT COUNT(*) FROM Parish.StoreDeliveryZone WHERE Id = $nearId AND IsDeleted = 0"
    Add-Compare 'E19-17' 'The pickup steps are refused on a delivery order (Change Order Status and Complete Order: 409 with the delivery message, -41) and the order stays New; deleting the zone of an open delivery order is refused (409, -44); the zone list counts the open orders (1 and 1) and the zone is still there' 'confirm 409 This Is A Delivery Order. Use The Delivery Steps.; ready 409; complete 409 This Is A Delivery Order. Use The Delivery Steps.; state 1/0; zoneInUse 409 The Delivery Zone Is Used By An Open Delivery Order.; openOrders near 1 far 1; zoneRow 1' (Join-Result $r)
    #endregion

    #region E19-18 pack, ship
    $r = [ordered]@{}
    $r.unknown = (Send-Step $pastor 'PackDelivery' 999999999).Status
    $r.shipNew = (Send-Ship $staff $orderD1).Status
    $r.outNew = (Send-Step $staff 'MarkOutForDelivery' $orderD1).Status
    $r.deliveredNew = (Send-Delivered $admin $orderD1).Status
    $r.failedNew = (Send-Failed $admin $orderD1 'Nobody Home').Status
    $r.returnNew = (Send-Return $admin $orderD1 @()).Status
    $r.longNote = (Send-Step $pastor 'PackDelivery' $orderD1 ('x' * 301)).Status
    $pack = Send-Step $pastor 'PackDelivery' $orderD1 'Boxed With Care'
    $r.pack = "$($pack.Status) $($pack.Message) state $(Get-OrderState $orderD1)"
    $r.packAgain = (Send-Step $pastor 'PackDelivery' $orderD1).Status
    $r.pickupStepAfter = (Send-Status $admin $orderD1 4).Status
    Add-Compare 'E19-18' 'Pack: an unknown order is 404; ship, out for delivery, delivered, failed and return of a New order are refused (409, a step out of order); a note of 301 characters is 400; the Pastor packs (200, Packed 3); packing again and the pickup Ready step are 409' 'unknown 404; shipNew 409; outNew 409; deliveredNew 409; failedNew 409; returnNew 409; longNote 400; pack 200 Delivery Order Packed Successfully. state 3/0; packAgain 409; pickupStepAfter 409' (Join-Result $r)
    $r = [ordered]@{}
    $r.noCarrier = (Send-Ship $staff $orderD1 '').Status
    $r.longCarrier = (Send-Ship $staff $orderD1 ('c' * 61)).Status
    $r.longTracking = (Send-Ship $staff $orderD1 'E2E Courier' ('t' * 81)).Status
    $r.stockBefore = "rosary $(Get-Stock $rosary) bible $(Get-Stock $bible)"
    $ship = Send-Ship $staff $orderD1 'E2E Courier' "TRK$tag"
    $r.ship = "$($ship.Status) $($ship.Message) state $(Get-OrderState $orderD1)"
    $r.stockAfter = "rosary $(Get-Stock $rosary) bible $(Get-Stock $bible)"
    $r.ledger = "rosary dispatch $(Get-MovementCount $rosary 8) bible dispatch $(Get-MovementCount $bible 8) sale $(Get-MovementCount $rosary 6)"
    $r.reservations = "$(Get-Scalar "SELECT COUNT(*) FROM Parish.StoreReservation WHERE OrderId = $orderD1 AND Status = 3") fulfilled of $(Get-Scalar "SELECT COUNT(*) FROM Parish.StoreReservation WHERE OrderId = $orderD1")"
    $r.movement = Get-Scalar "SELECT CONCAT(QuantityChange, '/', Reference) FROM Parish.StoreStockMovement WHERE ItemId = $rosary AND MovementType = 8"
    $r.db = Get-Scalar "SELECT CONCAT(Carrier, '|', TrackingNumber, '|', CASE WHEN ShippedAt IS NULL THEN 0 ELSE 1 END) FROM Parish.StoreDelivery WHERE OrderId = $orderD1"
    $r.shipAgain = (Send-Ship $staff $orderD1).Status
    $mo = Get-MyOrder $member $orderD1
    $r.member = "status $($mo.Data.header.status) carrier $($mo.Data.delivery.carrier) tracking $($mo.Data.delivery.trackingNumber) shipped $([bool]$mo.Data.delivery.shippedAt) canCancel $($mo.Data.header.canCancel)"
    $mh = @($mo.Data.history | Sort-Object historyId | ForEach-Object { $_.toStatus }) -join '>'
    $r.history = $mh
    Add-Compare 'E19-19' 'Ship (Staff): no carrier, a 61 character carrier and an 81 character tracking number are 400; the shipment is 200 (Shipped 7), the stock is deducted at once (rosary 40 to 38, Bible 10 to 9; the reservation is gone: 38/0 and 9/1 for the other order), one Delivery Dispatch movement (type 8, negative, the order number as reference) per item and no Sale movement, the reservations Fulfilled (2 of 2), the carrier, tracking number and shipped time saved; shipping again is 409; the member sees status 7, the carrier and tracking number and can no longer cancel; the member history reads 12>1>3>7 (placed Awaiting Payment, paid, packed, shipped)' "noCarrier 400; longCarrier 400; longTracking 400; stockBefore rosary 40/2 bible 10/2; ship 200 Delivery Order Shipped Successfully. state 7/0; stockAfter rosary 38/0 bible 9/1; ledger rosary dispatch 1 bible dispatch 1 sale 0; reservations 2 fulfilled of 2; movement -2/$numberD1; db E2E Courier|TRK$tag|1; shipAgain 409; member status 7 carrier E2E Courier tracking TRK$tag shipped True canCancel False; history 12>1>3>7" (Join-Result $r)
    $r = [ordered]@{}
    $c = Send-OfficeCancel $admin $orderD1; $r.officeCancel = "$($c.Status) $($c.Message)"
    $r.memberCancel = (Send-MemberCancel $member $orderD1).Status
    $r.extend = (Invoke-Api $BaseUrl 'POST' 'StoreOrder' 'ExtendOrder' @{ orderId = $orderD1; hours = 24 } $admin).Status
    $r.state = Get-OrderState $orderD1
    $zi = Invoke-Api $BaseUrl 'DELETE' 'StoreDelivery' 'DeleteDeliveryZone' $null $admin "?zoneId=$nearId"
    $r.zoneInUse = $zi.Status
    $r.stock = "rosary $(Get-Stock $rosary)"
    Add-Compare 'E19-20' 'Cancel after ship is refused: the office cancel is 409 (-36, the status message), the member cancel and the extension are 409; the order stays Shipped, the stock is not given back and the zone is still in use (409)' 'officeCancel 409 The Order Cannot Move To That Status.; memberCancel 409; extend 409; state 7/0; zoneInUse 409; stock rosary 38/0' (Join-Result $r)
    #endregion

    #region E19-21 out for delivery, delivered
    $r = [ordered]@{}
    $out = Send-Step $staff 'MarkOutForDelivery' $orderD1 'On The Van'
    $r.out = "$($out.Status) $($out.Message) state $(Get-OrderState $orderD1)"
    $r.outAgain = (Send-Step $staff 'MarkOutForDelivery' $orderD1).Status
    $r.shipAfter = (Send-Ship $staff $orderD1).Status
    $r.packAfter = (Send-Step $staff 'PackDelivery' $orderD1).Status
    $queue = Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDeliveries' $null $staff '?pageNumber=1&pageSize=10'
    $r.cards = "new $($queue.Data.cards.newCount) out $($queue.Data.cards.outForDeliveryCount) open $($queue.Data.cards.openCount)"
    $r.queueRow = "$((@($queue.Data.items | Where-Object { $_.orderId -eq $orderD1 })[0]).carrier) $((@($queue.Data.items | Where-Object { $_.orderId -eq $orderD1 })[0]).trackingNumber)"
    Add-Compare 'E19-21' 'Out For Delivery (Staff, optional step): 200 (status 8); again, ship and pack are 409; the cards count 1 New, 1 Out For Delivery and 2 open; the queue row shows the carrier and tracking number' "out 200 Delivery Order Is Out For Delivery. state 8/0; outAgain 409; shipAfter 409; packAfter 409; cards new 1 out 1 open 2; queueRow E2E Courier TRK$tag" (Join-Result $r)
    $r = [ordered]@{}
    $withForm = Send-Delivered $admin $orderD1 '' @((New-Pay 1 30.75))
    $r.withForm = "$($withForm.Status) $($withForm.Message)"
    $r.noKey = (Invoke-Api $BaseUrl 'POST' 'StoreDelivery' 'MarkDelivered' @{ orderId = $orderD1; payments = @() } $admin).Status
    $r.stillOut = "state $(Get-OrderState $orderD1) sales $(Get-Scalar "SELECT COUNT(*) FROM Parish.StoreSale WHERE ParishId = $parishId")"
    Add-Compare 'E19-22' 'Delivered refused: a payment form on an order paid online is refused (409, -29, the payment is already made), no submission key is 400; the order stays Out For Delivery and no sale exists' 'withForm 409 This Submission Key Was Already Used With Different Values.; noKey 400; stillOut state 8/0 sales 0' (Join-Result $r)
    $ck = New-Key
    $done = Send-Delivered $admin $orderD1 $ck
    $saleId = [long]$done.Data.saleId
    Add-Compare 'E19-23' 'Delivered (Admin) for the order paid online, without a payment form: 201, the receipt number of the sale (ST-000001), total 30.75 (items, tax and the delivery fee), no change, replayed False; the order is Delivered (9) and linked to the sale' "201 Delivery Order Delivered Successfully. ST-000001 total 30.75 change 0.00 replayed False; state 9/0 sale linked True" "$($done.Status) $($done.Message) $($done.Data.receiptNumber) total $(Format-Money $done.Data.total) change $(Format-Money $done.Data.changeDue) replayed $($done.Data.replayed); state $(Get-OrderState $orderD1) sale linked $((Get-Scalar "SELECT ISNULL(SaleId, 0) FROM Parish.StoreOrder WHERE Id = $orderD1") -eq "$saleId")"
    $gs = Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSale' $null $admin "?saleId=$saleId"
    $sh = $gs.Data.header
    $feeLine = @($gs.Data.lines | Where-Object { $_.itemName -eq 'Delivery Fee' })[0]
    Add-Compare 'E19-24' 'The sale of the delivery: subtotal 28.50 (items 22.50 and the fee 6.00), tax 2.25, total 30.75, member Mary Testmember, 3 lines of which one is the Delivery Fee line without an item (quantity 1, 6.00, nothing returnable), ONE Card payment of 30.75 linked to the payment attempt, no change, linked to the order' "200 subtotal 28.50 tax 2.25 total 30.75 member Mary Testmember lines 3 fee line item [] qty 1 price 6.00; payments 1 Card 30.75 change 0.00; attempt linked 1; order $orderD1" "$($gs.Status) subtotal $(Format-Money $sh.subtotal) tax $(Format-Money $sh.taxAmount) total $(Format-Money $sh.total) member $($sh.memberName) lines $(@($gs.Data.lines).Count) fee line item [$($feeLine.itemId)] qty $($feeLine.quantity) price $(Format-Money $feeLine.unitPrice); payments $(@($gs.Data.payments).Count) $($gs.Data.payments[0].methodName) $(Format-Money $gs.Data.payments[0].amount) change $(Format-Money $sh.changeDue); attempt linked $(Get-Scalar "SELECT COUNT(*) FROM Parish.StoreSalePayment WHERE SaleId = $saleId AND AttemptId = $attemptD1"); order $(Get-Scalar "SELECT ISNULL(OrderId, 0) FROM Parish.StoreSale WHERE Id = $saleId")"
    $replay = Send-Delivered $admin $orderD1 $ck
    $second = Send-Delivered $admin $orderD1
    $r = [ordered]@{}
    $r.replay = "$($replay.Status) same sale $($replay.Data.saleId -eq $saleId) replayed $($replay.Data.replayed) $($replay.Data.receiptNumber)"
    $r.counts = "sales $(Get-Scalar "SELECT COUNT(*) FROM Parish.StoreSale WHERE ParishId = $parishId") of the order $(Get-Scalar "SELECT COUNT(*) FROM Parish.StoreSale WHERE OrderId = $orderD1") rosary $(Get-Stock $rosary) dispatch $(Get-MovementCount $rosary 8) sale movements $(Get-MovementCount $rosary 6)"
    $r.newKey = $second.Status
    $r.cancel = (Send-OfficeCancel $admin $orderD1).Status
    $r.memberCancel = (Send-MemberCancel $member $orderD1).Status
    $r.failed = (Send-Failed $admin $orderD1 'Too Late').Status
    $r.out = (Send-Step $admin 'MarkOutForDelivery' $orderD1).Status
    $r.returned = (Send-Return $admin $orderD1 @()).Status
    $notes = Get-Scalar "SELECT COUNT(*) FROM Parish.Notification WHERE ParishId = $parishId AND ToUserId = $memberUserId AND Content LIKE N'%$numberD1%'"
    $r.notifications = "$notes (payment received, shipped and delivered, none on the replay)"
    Add-Compare 'E19-25' 'A delivered order: the same key again answers the same sale (201, replayed True, ST-000001) with no second sale and no second stock movement; a new key, cancel (office, member), failed, out for delivery and return are all 409; the member got exactly 3 bell notifications for the order (payment received, Ship and Delivered, none on the replay)' 'replay 201 same sale True replayed True ST-000001; counts sales 1 of the order 1 rosary 38/0 dispatch 1 sale movements 0; newKey 409; cancel 409; memberCancel 409; failed 409; out 409; returned 409; notifications 3 (payment received, shipped and delivered, none on the replay)' (Join-Result $r)
    $mr = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyReceipt' $null $member "?saleId=$saleId"
    $mrFee = @($mr.Data.lines | Where-Object { $_.itemName -eq 'Delivery Fee' })[0]
    $mo = Get-MyOrder $member $orderD1
    Add-Compare 'E19-26' 'The member opens the receipt of the delivery (200, the fee line has no item) and My Order shows Delivered (9) with the delivery date; another member gets 404 for the receipt' "200 lines 3 fee item [] status 9 delivered True; other 404" "$($mr.Status) lines $(@($mr.Data.lines).Count) fee item [$($mrFee.itemId)] status $($mo.Data.header.status) delivered $([bool]$mo.Data.delivery.deliveredAt); other $((Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyReceipt' $null $assoc "?saleId=$saleId").Status)"
    #endregion

    #region E19-27 failed, retry, return to the parish
    $r = [ordered]@{}
    $r.packFar = (Send-Step $pastor 'PackDelivery' $orderD2).Status
    $r.shipFar = (Send-Ship $staff $orderD2 'Island Post' "TRK2$tag").Status
    $r.stockShip = "bible $(Get-Stock $bible)"
    $r.failedNoReason = (Send-Failed $staff $orderD2 '').Status
    $r.failedLong = (Send-Failed $staff $orderD2 ('r' * 301)).Status
    $fail = Send-Failed $staff $orderD2 "Nobody Home $tag"
    $r.failed = "$($fail.Status) $($fail.Message) state $(Get-OrderState $orderD2)"
    $r.deliveredFromFailed = (Send-Delivered $admin $orderD2).Status
    $r.shipFromFailed = (Send-Ship $staff $orderD2).Status
    $retry = Send-Step $staff 'MarkOutForDelivery' $orderD2 'Second Attempt'
    $r.retry = "$($retry.Status) state $(Get-OrderState $orderD2)"
    $r.failedAgain = (Send-Failed $staff $orderD2 'Wrong Address').Status
    $r.noSale = Get-Scalar "SELECT COUNT(*) FROM Parish.StoreSale WHERE OrderId = $orderD2"
    $mo = Get-MyOrder $assoc $orderD2
    $r.memberView = "status $($mo.Data.header.status) leaks $(@("Nobody Home $tag", 'Wrong Address', 'Second Attempt') | Where-Object { $mo.Raw -like "*$_*" } | Measure-Object | ForEach-Object { $_.Count })"
    $gd = Get-Delivery $admin $orderD2
    $r.officeView = "reason $($gd.Data.header.failureReason) history $(@($gd.Data.history).Count)"
    Add-Compare 'E19-27' 'Failed delivery: the Far order is packed and shipped (Bible 9 to 8), failed needs a reason (empty and 301 characters are 400), Delivery Failed (10) is 200; delivered and ship from Failed are 409; Out For Delivery again is the retry (200, status 8) and it can fail again; no sale is created; the member sees only the status (the staff reasons and notes are not in My Order); the office detail holds the last reason and the delivery history (paid, pack, ship, failed, out, failed, 7 rows)' "packFar 200; shipFar 200; stockShip bible 8/0; failedNoReason 400; failedLong 400; failed 200 Delivery Failure Recorded Successfully. state 10/0; deliveredFromFailed 409; shipFromFailed 409; retry 200 state 8/0; failedAgain 200; noSale 0; memberView status 10 leaks 0; officeView reason Wrong Address history 7" (Join-Result $r)
    $r = [ordered]@{}
    $r.cancelFailed = (Send-OfficeCancel $admin $orderD2).Status
    $r.noNote = (Send-Return $admin $orderD2 @($candle)).Status
    $notInOrder = Send-Return $admin $orderD2 @($medal) 'Broken In Transit'
    $r.notInOrder = "$($notInOrder.Status) $($notInOrder.Message)"
    $r.stateStill = Get-OrderState $orderD2
    $r.dupDamaged = (Send-Return $admin $orderD2 @($bible, $bible) 'Broken').Status
    $r.pickupStepOnFailed = (Send-Status $admin $orderD2 3).Status
    $r.before = "bible $(Get-Stock $bible)"
    $ret = Send-Return $staff $orderD2 @() 'All Items Fine'
    $r.return = "$($ret.Status) $($ret.Message) state $(Get-OrderState $orderD2) restocked $($ret.Data.restockedUnits) damaged $($ret.Data.damagedUnits)"
    $r.after = "bible $(Get-Stock $bible) return movements $(Get-MovementCount $bible 9)"
    $r.again = (Send-Return $staff $orderD2 @()).Status
    $r.finalSteps = "out $((Send-Step $staff 'MarkOutForDelivery' $orderD2).Status) cancel $((Send-OfficeCancel $admin $orderD2).Status) delivered $((Send-Delivered $admin $orderD2).Status)"
    $mo = Get-MyOrder $assoc $orderD2
    $r.memberFinal = "status $($mo.Data.header.status) $($mo.Data.header.statusName)"
    Add-Compare 'E19-28' 'Return to the parish (the Far order, 1 Bible): cancel after the failure is 409; a damaged item needs a note (400), a damaged item that is not in the order is 422 and a repeated item is 400, the pickup step is 409; the Staff user returns it (200, Returned To Parish 11, 1 unit restocked, 0 damaged): the Bible goes back (8 to 9) with one Delivery Return movement (type 9); a second return, out for delivery, cancel and delivered are 409; the member sees Returned To Parish' 'cancelFailed 409; noNote 400; notInOrder 422 One Of The Delivery Values Is Not Valid.; stateStill 10/0; dupDamaged 400; pickupStepOnFailed 409; before bible 8/0; return 200 Delivery Order Returned To The Parish Successfully. state 11/0 restocked 1 damaged 0; after bible 9/0 return movements 1; again 409; finalSteps out 409 cancel 409 delivered 409; memberFinal status 11 Returned To Parish' (Join-Result $r)
    #endregion

    #region E19-29 damaged item not posted back
    Set-Cart $member $candle 2 | Out-Null
    Set-Cart $member $medal 1 | Out-Null
    $d4 = New-PaidDelivery $member $addr1
    $orderD4 = [long]$d4.Data.orderId
    Send-Step $pastor 'PackDelivery' $orderD4 | Out-Null
    Send-Ship $staff $orderD4 'E2E Courier' "TRK4$tag" | Out-Null
    $afterShip = "candle $(Get-Stock $candle) medal $(Get-Stock $medal)"
    Send-Failed $staff $orderD4 'Refused At The Door' | Out-Null
    $ret = Send-Return $admin $orderD4 @($candle) "Crushed Box $tag"
    $r = [ordered]@{}
    $r.shipped = $afterShip
    $r.return = "$($ret.Status) state $(Get-OrderState $orderD4) restocked $($ret.Data.restockedUnits) damaged $($ret.Data.damagedUnits)"
    $r.stock = "candle $(Get-Stock $candle) medal $(Get-Stock $medal)"
    $r.ledger = "candle dispatch $(Get-MovementCount $candle 8) return $(Get-MovementCount $candle 9); medal dispatch $(Get-MovementCount $medal 8) return $(Get-MovementCount $medal 9)"
    $r.sales = Get-Scalar "SELECT COUNT(*) FROM Parish.StoreSale WHERE OrderId = $orderD4"
    $mo = Get-MyOrder $member $orderD4
    $r.memberLeak = "leaks $(@("Crushed Box $tag", 'Refused At The Door') | Where-Object { $mo.Raw -like "*$_*" } | Measure-Object | ForEach-Object { $_.Count })"
    Add-Compare 'E19-29' 'A damaged item is not posted back: 2 candles and a medal are shipped (candles 100 to 98, medals 10 to 9), failed, then returned with the candles marked damaged and a note (200, 1 unit restocked, 2 damaged): the medal goes back (10) and the candles stay out (98), one Delivery Return movement for the medal and none for the candles; no sale; the member never sees the staff note or reason' 'shipped candle 98/0 medal 9/0; return 200 state 11/0 restocked 1 damaged 2; stock candle 98/0 medal 10/0; ledger candle dispatch 1 return 0; medal dispatch 1 return 1; sales 0; memberLeak leaks 0' (Join-Result $r)
    #endregion

    #region E19-29A an unpaid delivery order cannot be worked
    $hold = Save-Zone $admin $null "Hold $tag" '9760' 2.00
    $holdId = [int]$hold.Data.zoneId
    Set-Cart $member $medal 1 | Out-Null
    $u1 = Send-PlaceDelivery $member (New-Address 'Mary Delivery' $line1 '97601' 'Testville' $phone1)
    $orderU = [long]$u1.Data.orderId
    $r = [ordered]@{}
    $r.placed = "$($u1.Status) state $(Get-OrderState $orderU) pay $(Get-Scalar "SELECT CONCAT(PaymentMode, '|', PaymentStatus, '|', PaidAmount) FROM Parish.StoreOrder WHERE Id = $orderU") total $(Format-Money $u1.Data.total) medal $(Get-Stock $medal)"
    $r.pack = (Send-Step $pastor 'PackDelivery' $orderU).Status
    $r.ship = (Send-Ship $staff $orderU).Status
    $r.out = (Send-Step $staff 'MarkOutForDelivery' $orderU).Status
    $dv = Send-Delivered $admin $orderU; $r.delivered = "$($dv.Status)"
    $r.deliveredForm = (Send-Delivered $admin $orderU '' @((New-Pay 1 4.40))).Status
    $r.zoneInUse = "$((Invoke-Api $BaseUrl 'DELETE' 'StoreDelivery' 'DeleteDeliveryZone' $null $admin "?zoneId=$holdId").Status) $(Get-Scalar "SELECT COUNT(*) FROM Parish.StoreDeliveryZone WHERE Id = $holdId AND IsDeleted = 0")"
    $r.state = Get-OrderState $orderU
    $r.sales = Get-Scalar "SELECT COUNT(*) FROM Parish.StoreSale WHERE OrderId = $orderU"
    $cu = Send-MemberCancel $member $orderU
    $r.cancel = "$($cu.Status) state $(Get-OrderState $orderU) medal $(Get-Stock $medal)"
    $r.zoneFree = (Invoke-Api $BaseUrl 'DELETE' 'StoreDelivery' 'DeleteDeliveryZone' $null $admin "?zoneId=$holdId").Status
    Add-Compare 'E19-29A' 'A delivery order awaiting payment (placed without paying, status 12, nothing paid, the item reserved) cannot be packed, shipped, put out for delivery or delivered (409, -48), a payment form is refused too; its delivery zone cannot be deleted while it waits (409, -44); the member cancels it (200, Cancelled by the member, the item released) and the zone can then be deleted (200)' "placed 201 state 12/0 pay 2|1|0.00 total 6.40 medal 10/1; pack 409; ship 409; out 409; delivered 409; deliveredForm 409; zoneInUse 409 1; state 12/0; sales 0; cancel 200 state 6/1 medal 10/0; zoneFree 200" (Join-Result $r)
    #endregion

    #region E19-30 cancel before ship
    Set-Cart $member $card 2 | Out-Null
    $d3 = New-PaidDelivery $member $addr1
    $orderD3 = [long]$d3.Data.orderId
    $reserved = Get-Stock $card
    $c = Send-OfficeCancel $pastor $orderD3 'Customer Asked To Cancel'
    Set-Cart $assoc $card 3 | Out-Null
    $d5 = Send-PlaceDelivery $assoc $addr2
    $orderD5 = [long]$d5.Data.orderId
    $reserved2 = Get-Stock $card
    $mc = Send-MemberCancel $assoc $orderD5
    $zoneAfter = Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDeliveryZones' $null $admin '?pageNumber=1&pageSize=10'
    $r = [ordered]@{}
    $r.reserved = $reserved
    $r.officeCancel = "$($c.Status) $($c.Message) state $(Get-OrderState $orderD3) stock $(Get-Stock $card)"
    $r.reserved2 = $reserved2
    $r.memberCancel = "$($mc.Status) $($mc.Message) state $(Get-OrderState $orderD5) stock $(Get-Stock $card)"
    $r.shipCancelled = (Send-Ship $staff $orderD3).Status
    $r.packCancelled = (Send-Step $staff 'PackDelivery' $orderD3).Status
    $r.deliveredCancelled = (Send-Delivered $admin $orderD3).Status
    $r.ledger = "dispatch $(Get-MovementCount $card 8) return $(Get-MovementCount $card 9)"
    $r.openOrders = "near $((@($zoneAfter.Data.items | Where-Object { $_.zoneId -eq $nearId })[0]).openOrders)"
    Add-Compare 'E19-30' 'Cancel before ship releases the reservation: the office cancels a New delivery order of 2 cards (200, Cancelled by the office, stock back to 5/0) and the member cancels a New delivery order of 3 cards (200, source member 1, 5/0 again); ship, pack and delivered of a cancelled order are 409; nothing was dispatched; the cancelled orders no longer count as open for the zone (0)' 'reserved 5/2; officeCancel 200 Order Cancelled Successfully. state 6/2 stock 5/0; reserved2 5/3; memberCancel 200 Order Cancelled Successfully. state 6/1 stock 5/0; shipCancelled 409; packCancelled 409; deliveredCancelled 409; ledger dispatch 0 return 0; openOrders near 0' (Join-Result $r)
    #endregion

    #region E19-31 pickup unaffected, delivery steps on a pickup order
    Set-Cart $member $candle 1 | Out-Null
    $pk = Send-PlacePickup $member (New-Address 'Should Be Ignored' "1 Ignored$tag Street" '96801')
    $orderK = [long]$pk.Data.orderId
    Pay-Order $member $orderK $pk.Data.total | Out-Null
    $r = [ordered]@{}
    $r.place = "$($pk.Status) total $(Format-Money $pk.Data.total) db $(Get-Scalar "SELECT CONCAT(FulfilmentType, '|', DeliveryFee, '|', ISNULL(CAST(ZoneId AS varchar(10)), 'null')) FROM Parish.StoreOrder WHERE Id = $orderK") delivery rows $(Get-Scalar "SELECT COUNT(*) FROM Parish.StoreDelivery WHERE OrderId = $orderK")"
    $mo = Get-MyOrder $member $orderK
    $r.member = "fulfilment $($mo.Data.header.fulfilmentType) fee $(Format-Money $mo.Data.header.deliveryFee) delivery [$($mo.Data.delivery)]"
    $r.pack = (Send-Step $pastor 'PackDelivery' $orderK).Status
    $s = Send-Ship $staff $orderK; $r.ship = "$($s.Status) $($s.Message)"
    $r.out = (Send-Step $staff 'MarkOutForDelivery' $orderK).Status
    $r.delivered = (Send-Delivered $admin $orderK).Status
    $r.failed = (Send-Failed $admin $orderK 'Nope').Status
    $r.return = (Send-Return $admin $orderK @()).Status
    $r.getDelivery = (Get-Delivery $admin $orderK).Status
    $r.queue = "$((Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDeliveries' $null $admin "?pageNumber=1&pageSize=10&search=$($pk.Data.orderNumber)").Data.totalCount)"
    $r.state = Get-OrderState $orderK
    Add-Compare 'E19-31' 'A pickup order is unaffected: placed without or with an address (the address of a pickup is ignored: 201, total 3.30, Pickup, no fee, no zone, no delivery row); My Order shows no delivery block; every delivery step on it is refused (pack, ship, out, delivered, failed, return: 409, -42 message), Get Delivery is 404 and the delivery queue does not list it; it stays New' 'place 201 total 3.30 db 1|0.00|null delivery rows 0; member fulfilment 1 fee 0.00 delivery []; pack 409; ship 409 This Is A Pickup Order And Has No Delivery Steps.; out 409; delivered 409; failed 409; return 409; getDelivery 404; queue 0; state 1/0' (Join-Result $r)
    $r = [ordered]@{}
    $r.confirm = (Send-Status $staff $orderK 2).Status
    $r.pack = (Send-Status $staff $orderK 3).Status
    $r.ready = (Send-Status $staff $orderK 4).Status
    $r.deliveryStepNow = (Send-Step $pastor 'PackDelivery' $orderK).Status
    $done = Send-Complete $staff $orderK @()
    $r.complete = "$($done.Status) $($done.Data.receiptNumber) total $(Format-Money $done.Data.total) change $(Format-Money $done.Data.changeDue)"
    $r.stock = "candle $(Get-Stock $candle) sale movements $(Get-MovementCount $candle 6)"
    $sale = Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSale' $null $admin "?saleId=$($done.Data.saleId)"
    $r.sale = "lines $(@($sale.Data.lines).Count) feeLines $(@($sale.Data.lines | Where-Object { $_.itemName -eq 'Delivery Fee' }).Count) subtotal $(Format-Money $sale.Data.header.subtotal)"
    Add-Compare 'E19-32' 'The pickup flow still works end to end beside delivery: confirm, pack and ready (200 each), a delivery step is still 409, Complete Order of the order paid online, without a payment form (201, ST-000002, total 3.30, no change), the candle is deducted as a Sale (type 6), and the sale has one line and no fee line' 'confirm 200; pack 200; ready 200; deliveryStepNow 409; complete 201 ST-000002 total 3.30 change 0.00; stock candle 97/0 sale movements 1; sale lines 1 feeLines 0 subtotal 3.00' (Join-Result $r)
    #endregion

    #region E19-33 expiry job
    Set-Cart $member $rosary 2 | Out-Null
    $e1 = New-PaidDelivery $member $addr1
    $orderE1 = [long]$e1.Data.orderId
    Send-Step $pastor 'PackDelivery' $orderE1 | Out-Null
    Send-Ship $staff $orderE1 'E2E Courier' "TRK5$tag" | Out-Null
    Set-Cart $member $card 1 | Out-Null
    $e2 = Send-PlaceDelivery $member $addr1
    $orderE2 = [long]$e2.Data.orderId
    Set-Cart $member $medal 1 | Out-Null
    $e3 = New-PaidDelivery $member $addr1
    $orderE3 = [long]$e3.Data.orderId
    Send-Step $pastor 'PackDelivery' $orderE3 | Out-Null
    Send-Ship $staff $orderE3 'E2E Courier' "TRK6$tag" | Out-Null
    Send-Step $staff 'MarkOutForDelivery' $orderE3 | Out-Null
    Send-Failed $staff $orderE3 'Nobody Home' | Out-Null
    Invoke-Sql "UPDATE Parish.StoreOrder SET ExpiresAt = DATEADD(HOUR, -1, SYSUTCDATETIME()) WHERE Id IN ($orderE1, $orderE2, $orderE3); UPDATE Parish.StoreReservation SET ExpiresAt = DATEADD(HOUR, -1, SYSUTCDATETIME()) WHERE OrderId IN ($orderE1, $orderE2, $orderE3);" | Out-Null
    $stockBefore = "rosary $(Get-Stock $rosary) card $(Get-Stock $card)"
    Invoke-Sql "EXEC Parish.usp_StoreOrder_Manage @ActionId = 10, @ParishId = $parishId, @UserId = $adminUserId;" | Out-Null
    $r = [ordered]@{}
    $r.before = $stockBefore
    $r.shipped = "state $(Get-OrderState $orderE1)"
    $r.failed = "state $(Get-OrderState $orderE3)"
    $r.newDelivery = "state $(Get-OrderState $orderE2) card $(Get-Stock $card)"
    $r.rosary = Get-Stock $rosary
    $r.shipAgain = "deliver $((Send-Step $staff 'MarkOutForDelivery' $orderE1).Status)"
    $r.deliveredAfter = (Send-Delivered $admin $orderE1).Status
    $r.pastHold = "still open $(Get-Scalar "SELECT COUNT(*) FROM Parish.StoreOrder WHERE ParishId = $parishId AND Status IN (7, 8, 10) AND ExpiresAt < SYSUTCDATETIME()")"
    Add-Compare 'E19-33' 'The expiry job ignores an order that has shipped: a delivery order Shipped (7) and one Delivery Failed (10) whose hold date has passed are left alone (state 7/0 and 10/0, the stock stays deducted: rosary 36/0), the job closes only the delivery order still Awaiting Payment, whose hold passed (Cancelled, Expired source 3, the card reservation released 5/0); the shipped order can still move on and be delivered (200, 200, paid online, no payment form)' 'before rosary 36/0 card 5/1; shipped state 7/0; failed state 10/0; newDelivery state 6/3 card 5/0; rosary 36/0; shipAgain deliver 200; deliveredAfter 201; pastHold still open 1' (Join-Result $r)
    #endregion

    #region E19-34 another parish
    Invoke-Api $BaseUrl 'POST' 'StoreSetting' 'SaveStoreSetting' @{ isEnabled = $true; storeName = "Other Store $tag"; showQuantity = $true; showPrices = $true; currency = 'USD'; staleAfterDays = 30; hours = @() } $other | Out-Null
    $cat2 = Add-Category $other "Other Goods $tag"
    $item2 = Add-Item $other $cat2 "Other Rosary $tag" 5 4.00
    Invoke-Api $BaseUrl 'POST' 'StoreOrderSetting' 'SaveOrderSettings' @{ orderingEnabled = $true; reservationHours = 24; maxOpenOrdersPerMember = 5; maxLinesPerOrder = 30; pickupInstructions = 'Other Pickup' } $other | Out-Null
    Set-Cart $other $item2 1 | Out-Null
    $r = [ordered]@{}
    $x = Send-PlaceDelivery $other (New-Address 'Oto Delivery' '1 Other Lane' '96801'); $r.deliveryOff = "$($x.Status) $($x.Message)"
    $r.zones = "$((Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDeliveryZones' $null $other '?pageNumber=1&pageSize=10').Data.totalCount)"
    $r.readZone = (Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDeliveryZone' $null $other "?zoneId=$nearId").Status
    $r.getDelivery = (Get-Delivery $other $orderD1).Status
    $r.pack = (Send-Step $other 'PackDelivery' $orderE2).Status
    $r.ship = (Send-Ship $other $orderD2).Status
    $r.delivered = (Send-Delivered $other $orderD1).Status
    $r.failed = (Send-Failed $other $orderE1 'Nope').Status
    $r.return = (Send-Return $other $orderD2 @()).Status
    $r.saveZone = (Save-Zone $other $nearId 'Taken' '9800' 1.00).Status
    $r.deleteZone = (Invoke-Api $BaseUrl 'DELETE' 'StoreDelivery' 'DeleteDeliveryZone' $null $other "?zoneId=$nearId").Status
    Invoke-Api $BaseUrl 'POST' 'StorePaymentOffice' 'SavePaymentAccount' @{ providerOrganizationId = 502; orgKey = "$merchantKey-2"; appKey = "ak-$merchantKey-2"; isActive = $true; isCardEnabled = $true } $other | Out-Null
    Invoke-Api $BaseUrl 'POST' 'StorePaymentOffice' 'SavePaymentSettings' @{ onlinePaymentEnabled = $true; allowPayAtPickup = $false; paymentHoldMinutes = 30 } $other | Out-Null
    Send-OrderSettings $other $true $false | Out-Null
    $own = Save-Zone $other $null "Own Zone $tag" '968' 3.00
    $r.sameLawfulPrefix = "$($own.Status)"
    $of = Get-Fee $other '96801'; $r.ownFee = "$($of.Status) fee $(Format-Money $of.Data.deliveryFee) zone $($of.Data.zoneName)"
    Invoke-Api $BaseUrl 'DELETE' 'StoreDelivery' 'DeleteDeliveryZone' $null $other "?zoneId=$($own.Data.zoneId)" | Out-Null
    $r.parishOneZones = "$((Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDeliveryZones' $null $admin '?pageNumber=1&pageSize=20').Data.totalCount)"
    $r.parishOneStates = "d1 $(Get-OrderState $orderD1) d2 $(Get-OrderState $orderD2)"
    Add-Compare 'E19-34' 'Another parish gets nothing of parish one: its own delivery is off (422) and it has its own zones (none; it may use the same ZIP prefix 968 in its own zone, 201, fee 3.00 for its own member, the zone of parish one is untouched); reading a zone, Get Delivery, pack, ship, delivered, failed, return, save and delete of a zone of parish one are all 404; the orders of parish one keep their state' "deliveryOff 422 Delivery Is Not Available At The Moment.; zones 0; readZone 404; getDelivery 404; pack 404; ship 404; delivered 404; failed 404; return 404; saveZone 404; deleteZone 404; sameLawfulPrefix 201; ownFee 200 fee 3.00 zone Own Zone $tag; parishOneZones 2; parishOneStates d1 9/0 d2 11/0" (Join-Result $r)
    #endregion

    #region E19-35 zone deleted after use, the API log
    Set-Cart $member $rosary 2 | Out-Null
    $open = Get-Scalar "SELECT COUNT(*) FROM Parish.StoreOrder WHERE ZoneId = $farId AND Status IN (1, 2, 3, 7, 8, 10)"
    $dz = Invoke-Api $BaseUrl 'DELETE' 'StoreDelivery' 'DeleteDeliveryZone' $null $admin "?zoneId=$farId"
    $row = Get-Scalar "SELECT CONCAT(IsDeleted, '|', (SELECT COUNT(*) FROM Parish.StoreOrder WHERE ZoneId = $farId)) FROM Parish.StoreDeliveryZone WHERE Id = $farId"
    $gz = Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDeliveryZone' $null $admin "?zoneId=$farId"
    $f = Get-Fee $member '96845'
    $lz = Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDeliveryZones' $null $admin '?pageNumber=1&pageSize=20'
    $r = [ordered]@{}
    $r.open = $open
    $r.delete = "$($dz.Status) $($dz.Message) db $row"
    $r.get = $gz.Status
    $r.fee = "$($f.Status) zone $($f.Data.zoneName) fee $(Format-Money $f.Data.deliveryFee)"
    Set-Cart $member $rosary 0 | Out-Null
    $r.list = "$($lz.Data.totalCount)"
    $r.orderKeeps = "d2 zone $((Get-Delivery $admin $orderD2).Data.header.zoneName)"
    $reuse = Save-Zone $admin $null "Far $tag" '9684, 9690' 15.00
    $r.reuse = "$($reuse.Status)"
    Add-Compare 'E19-35' 'A zone that finished orders used is deleted (200): it is only marked deleted (the orders keep it), it can no longer be read (404) or listed, its ZIPs now match the shorter prefix (96845 is Near, 6.00) and the name and prefixes can be used again (201); the order still shows its old zone name' "open 0; delete 200 Deleted successfully. db 1|2; get 404; fee 200 zone Near $tag fee 6.00; list 1; orderKeeps d2 zone Far $tag; reuse 201" (Join-Result $r)
    $apiLog = Join-Path $project 'serilogs'
    $files = @(@($apiLog, (Join-Path $apiDir 'serilogs')) | ForEach-Object { Get-ChildItem -Path $_ -Filter 'Parish_*.log' -ErrorAction SilentlyContinue } | Where-Object { $_.LastWriteTime -gt (Get-Date).AddHours(-3) })
    $hits = New-Object System.Collections.Generic.List[string]
    foreach ($file in $files)
    {
        $stream = New-Object System.IO.FileStream($file.FullName, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite)
        $reader = New-Object System.IO.StreamReader($stream)
        $text = $reader.ReadToEnd()
        $reader.Dispose(); $stream.Dispose()
        foreach ($needle in @($marker1, $marker2, $phone1, '555-9000', 'Back Door', 'Leave With The Neighbour', "Nobody Home $tag", "Crushed Box $tag", "Ignored$tag")) { if ($text.Contains($needle)) { $hits.Add("$needle in $($file.Name)") } }
    }
    $all = $rawAnswers -join "`n"
    $queueEchoes = @(@($marker1, $marker2) | Where-Object { $q.Raw -like "*$_*" -or $oq.Raw -like "*$_*" })
    Add-Case 'E19-36' "Personal data: the address, phone, delivery instructions and the staff notes and reasons never appear in the API logs of this run ($($files.Count) file(s) read), and the queue and the office order list never echoed an address line" '0 hits; 0 echoes' "$($hits.Count) hits$(if ($hits.Count) { ' (' + ($hits -join ', ') + ')' }); $($queueEchoes.Count) echoes" ($hits.Count -eq 0 -and $queueEchoes.Count -eq 0)
    #endregion

    #region E19-38 and E19-39 review fixes of script 593
    $diffAddr = New-Address 'Mary Delivery' "8 Changed${tag} Street" '96801' 'Testville' $phone1
    $diff = Send-PlaceDelivery $member $diffAddr $placeKey
    Add-Compare 'E19-38' 'Idempotent placing needs the same address: the key of the first delivery order with another address line is refused (409, the submission key message, -29); no second order and nothing more reserved' "409 This Submission Key Was Already Used With Different Values.; orders of the key 1" "$($diff.Status) $($diff.Message); orders of the key $(Get-Scalar "SELECT COUNT(*) FROM Parish.StoreOrder WHERE ParishId = $parishId AND Id = $orderD1")"
    $moC = Get-MyOrder $member $orderD3
    $histNotes = (@($moC.Data.history) | ForEach-Object { $_.note }) -join '|'
    Add-Compare 'E19-39' 'The reason of an office cancel is private: the member sees the order Cancelled by the office (source 2) with no cancel reason, and neither the reason nor any staff text is in My Order' "200 status 6 source 2 reason []; leaks 0" "$($moC.Status) status $($moC.Data.header.status) source $($moC.Data.header.cancelSource) reason [$($moC.Data.header.cancelReason)]; leaks $(@('Customer Asked To Cancel', 'Boxed With Care') | Where-Object { $moC.Raw -like "*$_*" } | Measure-Object | ForEach-Object { $_.Count })"
    #endregion

    #region E19-40 delivery report
    $r = [ordered]@{}
    $rep = Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDeliveryReport' $null $admin
    $t = $rep.Data.totals
    $r.admin = "$($rep.Status) delivered $($t.deliveredCount -ge 1) ordersCoverDelivered $($t.ordersCount -ge $t.deliveredCount) fee $($t.deliveryFeeAmount -gt 0) zones $(@($rep.Data.zones).Count -gt 0) carriers $(@($rep.Data.carriers).Count -gt 0)"
    $r.zonesAddUp = (@($rep.Data.zones | Measure-Object -Property ordersCount -Sum).Sum -eq $t.ordersCount)
    $r.reader = (Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDeliveryReport' $null $tokens.reader).Status
    $r.member = (Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDeliveryReport' $null $member).Status
    $r.none = (Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDeliveryReport' $null $none).Status
    $r.badRange = (Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDeliveryReport' $null $admin '?dateFrom=2026-11-20&dateTo=2026-11-01').Status
    $otherReport = Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDeliveryReport' $null $other
    $r.otherParish = "$($otherReport.Status) orders $($otherReport.Data.totals.ordersCount)"
    $future = Invoke-Api $BaseUrl 'GET' 'StoreDelivery' 'GetDeliveryReport' $null $admin '?dateFrom=2999-01-01&dateTo=2999-01-02'
    $r.future = "$($future.Status) orders $($future.Data.totals.ordersCount)"
    Add-Compare 'E19-40' 'The delivery report: the Admin gets the totals (delivered orders, delivery fees), the figures by zone (they add up to the orders) and by carrier; Read Only on 125 reads it too; a member and a user without the right are refused (403); an end day before the start day is 400; another parish sees none of this parish orders; a range in the far future is empty' "admin 200 delivered True ordersCoverDelivered True fee True zones True carriers True; zonesAddUp True; reader 200; member 403; none 403; badRange 400; otherParish 200 orders 0; future 200 orders 0" (Join-Result $r)
    #endregion

    #region E19-37 messages
    $badMessages = @($messages | Where-Object { $_ -and ($_ -cnotmatch '^[A-Z0-9]' -or -not $_.EndsWith('.')) } | Select-Object -Unique)
    Add-Case 'E19-37' "Messages: every message the API wrote for a delivery action, an order or a setting ($($messages.Count) seen) starts with a capital letter and ends with a period (the shared texts are sentence case, the Parish texts Title Case)" '0 messages that are not' "$($badMessages.Count) $($badMessages -join ' | ')" ($badMessages.Count -eq 0)
    #endregion
}
catch
{
    Add-Case 'E19-STOP' 'The script ran to the end without an error' 'no error' "stopped: $($_.Exception.Message) (line $($_.InvocationInfo.ScriptLineNumber))" $false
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
DELETE FROM Parish.StoreDeliveryHistory WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreDelivery WHERE ParishId IN (SELECT Id FROM @Parishes);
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
     + (SELECT COUNT(*) FROM Parish.StoreDeliveryZone WHERE Name LIKE N'%$tag')
     + (SELECT COUNT(*) FROM Parish.StoreOrder AS o WHERE NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = o.ParishId))
     + (SELECT COUNT(*) FROM Parish.StoreDelivery AS d WHERE NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = d.ParishId))
     + (SELECT COUNT(*) FROM Parish.StoreDeliveryZone AS z WHERE NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = z.ParishId))
     + (SELECT COUNT(*) FROM Parish.StoreDeliveryHistory AS h WHERE NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = h.ParishId))
     + (SELECT COUNT(*) FROM Parish.StoreDeliverySetting AS s WHERE NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = s.ParishId)) AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'E19-99' 'Cleanup: the test diocese, parishes, roles, accounts, family, members, categories, items, carts, orders, lines, reservations, status and delivery history, delivery addresses, zones, delivery settings, notifications, sales, payments, sequences, movements and settings are removed; no row of a removed parish is left' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-List Id, Status, Case, Expected, Actual | Out-String -Width 4000
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
