# THE STORE IS ONLINE-ONLY (owner decision): members pay by card online, nothing is paid at hand-over. Place Order accepts payment mode 2 only (mode 1 is 400), a return refunds to the card only
# (method 2; 1, 3 and 4 are 400), the payment settings refuse allowPayAtPickup true (400) and the shop options always say pay at pickup False (script 600). The former cases of pay at pickup,
# pay on delivery, a cash payment at hand-over and a cash refund were rewritten as refusals (E20-06, E20-09, E20-41, E20-42, E20-45); none was removed.
# End-to-end checks of the online card payment of the Virtual Store of the Parish portal (Parish phase 20, scripts 594 to 598 and the Phase D backend, Doc/Backend/VirtualStorePhaseD.md sections 16
# and 17): the payment settings and the merchant account (the key is write-only), the rights (126, 121, 124), online payment off (-47), placing a pickup and a delivery order with online payment
# (Awaiting Payment, the 30 minute hold, no hold once paid), Start Payment, the signed callback (Processing, Funded, a bad or missing signature, a tampered body, a wrong amount, a replay, an
# unknown payment, a body that is not JSON, an oversized body, Rejected, Cancelled, a late payment after expiry or after a cancel, a double payment), the return endpoint and the status poll, the
# hand-over of a paid order (Complete Order and Delivered: one sale, method Card, no second charge, the receipt reference and the card number rule), pay at pickup and pay on delivery, the
# refunds (cancel of a paid order, a return, one refund per return, the cap, the refund method rule, Manual Pending closed by hand, a provider that is down), the expiry job, the scope of a member
# and of a parish, and that the API answers and the API log never hold a secret, a signature, the merchant key or a raw body. The payment provider is the Fake gateway of the API; this script
# plays the provider itself and signs the callbacks and the return with a secret it makes up at run time.
# Usage (nothing has to be running; the script builds the Parish API into a temporary folder, starts it on a free port and stops it again):
#   powershell -File e2e-phase20-store-payment.ps1 [-ApiOutput <folder of a built Parish API>] [-Port 0]
# The API process gets its secrets (the callback secret and the merchant key pass phrase, both random, 40 characters) only through its environment; they are never printed, written to a file or put on
# a command line. The database connection is read like the earlier phase scripts do (user-secrets of the Parish API project, the environment variable ConnectionStrings__ConnString, or the
# Development appsettings of the API, which is what the API itself uses); nothing secret is printed or written. The script creates a fictional diocese with two parishes, roles, users (e-mail
# ending @e2e.catholicconnect.local, one random password), two members and a second parish, and removes everything it created in the finally block, the payments, refunds, events, orders, sales,
# returns and ledger rows included (the clean-up session sets SESSION_CONTEXT 'StoreLedgerPurge'). No existing row is changed. The stale-payment and order expiry procedures are run by hand for the
# test parish only (the same procedures the workers run), after the timestamps are moved into the past.
param([string]$ApiOutput = '', [int]$Port = 0)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$runStart = Get-Date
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

function Get-Scalar([string]$query)
{
    $line = Invoke-Sql $query | Where-Object { $_ -and $_.Trim() } | Select-Object -Last 1
    if ($null -eq $line) { throw "No row came back [query: $($query.Substring(0, [Math]::Min(240, $query.Length)))]" }
    return $line.Trim()
}
#endregion

#region Helpers
$results = New-Object System.Collections.Generic.List[object]
$messages = New-Object System.Collections.Generic.List[string]
$rawAnswers = New-Object System.Collections.Generic.List[string]
$signatures = New-Object System.Collections.Generic.List[string]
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
    $answer = [pscustomobject]@{ Status = $status; Raw = $raw; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Why = $(if ($parsed -and @($parsed.errors).Count -gt 0 -and @($parsed.errors)[0].message) { [string]@($parsed.errors)[0].message } elseif ($parsed) { [string]$parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }) }
    if ($raw) { $rawAnswers.Add($raw) }
    if ($parsed -and $method -ne 'GET')
    {
        if ($parsed.statusMessage) { $messages.Add([string]$parsed.statusMessage) }
        foreach ($e in @($parsed.errors)) { if ($e -and $e.message) { $messages.Add([string]$e.message) } }
    }
    return $answer
}

function Invoke-Web([hashtable]$arguments, [string]$method)
{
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

function Invoke-Api([string]$base, [string]$method, [string]$controller, [string]$action, $body, [string]$token, [string]$query = '')
{
    $headers = @{}
    if ($token) { $headers['Authorization'] = "Bearer $token" }
    $arguments = @{ Uri = "$base/api/v1/$controller/$action$query"; Method = $method; Headers = $headers; UseBasicParsing = $true }
    if ($null -ne $body) { $arguments['Body'] = [Text.Encoding]::UTF8.GetBytes(($body | ConvertTo-Json -Compress -Depth 8)); $arguments['ContentType'] = 'application/json; charset=utf-8' }
    return Invoke-Web $arguments $method
}

function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}

# A random secret of 40 letters and digits made from the system random number generator; never printed.
function New-Secret
{
    $bytes = New-Object byte[] 30
    $generator = [Security.Cryptography.RandomNumberGenerator]::Create(); $generator.GetBytes($bytes); $generator.Dispose()
    return ([Convert]::ToBase64String($bytes) -replace '[^A-Za-z0-9]', 'x').Substring(0, 40)
}

function New-Key { return [guid]::NewGuid().ToString() }

function Format-Money($value) { return ([decimal]$value).ToString('0.00', [Globalization.CultureInfo]::InvariantCulture) }

function Get-Hmac([string]$text)
{
    $hmac = New-Object System.Security.Cryptography.HMACSHA256 (, [Text.Encoding]::UTF8.GetBytes($script:callbackSecret))
    $hash = $hmac.ComputeHash([Text.Encoding]::UTF8.GetBytes($text)); $hmac.Dispose()
    return (($hash | ForEach-Object { $_.ToString('x2') }) -join '')
}

function Add-Category([string]$token, [string]$name) { return [int](Invoke-Api $script:BaseUrl 'POST' 'StoreCategory' 'SaveStoreCategory' @{ name = $name; isInUse = $true } $token).Data }

function Add-Item([string]$token, [int]$categoryId, [string]$name, [int]$quantity, $price = $null)
{
    $body = @{ categoryId = $categoryId; name = $name; quantity = $quantity; publishAfterSave = $true }
    if ($null -ne $price) { $body['price'] = $price }
    return [int](Invoke-Api $script:BaseUrl 'POST' 'StoreItem' 'SaveStoreItem' $body $token).Data
}

# "physical/reserved" of an item as the database holds it.
function Get-Stock([int]$itemId) { return Get-Scalar "SELECT CONCAT(Quantity, '/', ReservedQuantity) FROM Parish.StoreItem WHERE Id = $itemId" }
function Get-MovementCount([int]$itemId, [int]$type) { return [int](Get-Scalar "SELECT COUNT(*) FROM Parish.StoreStockMovement WHERE ItemId = $itemId AND MovementType = $type") }
function New-Pay([int]$method, $amount) { return @{ method = $method; amount = $amount } }
function Set-Cart([string]$token, [int]$itemId, [int]$quantity) { return Invoke-Api $script:BaseUrl 'POST' 'StoreShop' 'SaveCartLine' @{ itemId = $itemId; quantity = $quantity } $token }

function New-Address([string]$name, [string]$zip = '96801')
{
    return @{ recipientName = $name; phone = '555-0100'; addressLine1 = '5 Payment Lane'; addressLine2 = 'Back Door'; city = 'Testville'; state = 'HI'; zip = $zip; instructions = 'Leave With The Neighbour' }
}

# Place an order: mode 2 pay online (the default and the only one accepted; 1 is refused); fulfilment 1 pickup, 2 delivery.
function Send-Place([string]$token, [int]$mode = 2, [int]$fulfilment = 1, [string]$key = '', $address = $null)
{
    if (-not $key) { $key = New-Key }
    $body = @{ idempotencyKey = $key; paymentMode = $mode }
    if ($fulfilment -eq 2) { $body['fulfilmentType'] = 2; $body['address'] = $(if ($null -ne $address) { $address } else { New-Address 'Mary Delivery' }) }
    return Invoke-Api $script:BaseUrl 'POST' 'StoreShop' 'PlaceOrder' $body $token
}

function Send-Start([string]$token, [long]$orderId, [string]$key = '')
{
    if (-not $key) { $key = New-Key }
    return Invoke-Api $script:BaseUrl 'POST' 'StoreShop' 'StartPayment' @{ orderId = $orderId; idempotencyKey = $key } $token
}

function Get-PayStatus([string]$token, [long]$orderId) { return Invoke-Api $script:BaseUrl 'GET' 'StoreShop' 'GetPaymentStatus' $null $token "?orderId=$orderId" }
function Get-MyOrder([string]$token, [long]$orderId) { return Invoke-Api $script:BaseUrl 'GET' 'StoreShop' 'GetMyOrder' $null $token "?orderId=$orderId" }
function Get-OfficeOrder([string]$token, [long]$orderId) { return Invoke-Api $script:BaseUrl 'GET' 'StoreOrder' 'GetOrder' $null $token "?orderId=$orderId" }
function Send-Status([string]$token, [long]$orderId, [int]$to) { return Invoke-Api $script:BaseUrl 'POST' 'StoreOrder' 'ChangeOrderStatus' @{ orderId = $orderId; toStatus = $to } $token }

function Send-Complete([string]$token, [long]$orderId, $payments, [string]$key = '')
{
    if (-not $key) { $key = New-Key }
    return Invoke-Api $script:BaseUrl 'POST' 'StoreOrder' 'CompleteOrder' @{ orderId = $orderId; payments = @($payments); idempotencyKey = $key } $token
}

function Send-OfficeCancel([string]$token, [long]$orderId, [string]$reason = 'Item Not Available Any More') { return Invoke-Api $script:BaseUrl 'POST' 'StoreOrder' 'CancelOrder' @{ orderId = $orderId; reason = $reason } $token }
function Send-MemberCancel([string]$token, [long]$orderId) { return Invoke-Api $script:BaseUrl 'POST' 'StoreShop' 'CancelMyOrder' @{ orderId = $orderId; reason = 'Changed My Mind' } $token }

function Send-OrderSettings([string]$token, $delivery, $cash)
{
    $body = @{ orderingEnabled = $true; reservationHours = 48; maxOpenOrdersPerMember = 20; maxLinesPerOrder = 10; pickupInstructions = 'Collect At The Parish Office'; deliveryEnabled = $delivery; allowCashOnDelivery = $cash }
    return Invoke-Api $script:BaseUrl 'POST' 'StoreOrderSetting' 'SaveOrderSettings' $body $token
}

function Send-PaySettings([string]$token, $enabled, $atPickup = $false, $hold = 30) { return Invoke-Api $script:BaseUrl 'POST' 'StorePaymentOffice' 'SavePaymentSettings' @{ onlinePaymentEnabled = $enabled; allowPayAtPickup = $atPickup; paymentHoldMinutes = $hold } $token }
function Send-RefundRequest([string]$token, $orderId, $returnId, $amount, [string]$key = '') { if (-not $key) { $key = New-Key }; $body = @{ reason = 'Customer Asked For A Refund'; idempotencyKey = $key }; if ($null -ne $orderId) { $body['orderId'] = $orderId }; if ($null -ne $returnId) { $body['returnId'] = $returnId }; if ($null -ne $amount) { $body['amount'] = $amount }; return Invoke-Api $script:BaseUrl 'POST' 'StorePaymentOffice' 'RequestRefund' $body $token }
function Send-RefundDone([string]$token, [long]$refundId, [string]$reference) { return Invoke-Api $script:BaseUrl 'POST' 'StorePaymentOffice' 'MarkRefundDone' @{ refundId = $refundId; gatewayRefundReference = $reference } $token }
function Get-Payment([string]$token, [int]$attemptId) { return Invoke-Api $script:BaseUrl 'GET' 'StorePaymentOffice' 'GetPayment' $null $token "?attemptId=$attemptId" }

# The signed callback, as the provider sends it: the body is JSON, the header is the hex HMAC-SHA256 of the exact body bytes.
function Send-Raw([string]$body, [string]$signature, [string]$contentType = 'application/json')
{
    $headers = @{}
    if ($signature) { $headers['X-Payment-Signature'] = $signature }
    $arguments = @{ Uri = "$script:BaseUrl/api/v1/StorePaymentCallback/Callback"; Method = 'POST'; Headers = $headers; UseBasicParsing = $true; Body = [Text.Encoding]::UTF8.GetBytes($body); ContentType = $contentType }
    return Invoke-Web $arguments 'POST'
}

function New-CallbackBody([int]$attemptId, [int]$status, [string]$reference = '', $amount = $null, [string]$eventKey = '', [string]$failedReason = '')
{
    if (-not $reference) { $reference = "FAKE-$attemptId" }
    $body = [ordered]@{ providerReference = $reference; paymentId = $attemptId; partnerUserId = $script:memberUserId; paymentStatusId = $status }
    if ($null -ne $amount) { $body['amount'] = $amount }
    if ($eventKey) { $body['eventKey'] = $eventKey }
    if ($failedReason) { $body['failedReason'] = $failedReason }
    return ($body | ConvertTo-Json -Compress)
}

function Send-Callback([int]$attemptId, [int]$status, [string]$reference = '', $amount = $null, [string]$eventKey = '', [string]$failedReason = '')
{
    $body = New-CallbackBody $attemptId $status $reference $amount $eventKey $failedReason
    $signature = Get-Hmac $body
    $signatures.Add($signature)
    return Send-Raw $body $signature
}

# The signed query the provider adds to the return address; the signature covers "{t}.{PaymentId}.{PartnerUserId}.{MMUserId}.{ResultCode}.{RefId}.{TotalAmount}".
function Send-Return([string]$token, $orderId, [int]$paymentId, [int]$partner, [string]$total = '', [int]$ageSeconds = 0, [string]$signWith = '', [switch]$omitOrder)
{
    $t = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds() - $ageSeconds
    $signed = if ($signWith) { $signWith } else { "$t.$paymentId.$partner.4242.0.RF1.$total" }
    $signature = Get-Hmac $signed
    $signatures.Add($signature)
    $body = @{ paymentId = $paymentId; partnerUserId = $partner; mmUserId = 4242; resultCode = 0; refId = 'RF1'; totalAmount = $total; t = $t; sig = $signature }
    if (-not $omitOrder) { $body['orderId'] = $orderId }
    return Invoke-Api $script:BaseUrl 'POST' 'StoreShop' 'ConfirmReturn' $body $token
}

function Get-Attempt([int]$id) { return Get-Scalar "SELECT CONCAT(Status, '/', IsExtra, '/', HasMismatch) FROM Parish.StorePaymentAttempt WHERE Id = $id" }
function Get-OrderPay([long]$orderId) { return Get-Scalar "SELECT CONCAT(Status, '|', PaymentMode, '|', PaymentStatus, '|', PaidAmount) FROM Parish.StoreOrder WHERE Id = $orderId" }
function Get-Attempts([long]$orderId) { return (Invoke-Sql "SELECT STRING_AGG(CONCAT(Status, '/', IsExtra), ',') WITHIN GROUP (ORDER BY Id) FROM Parish.StorePaymentAttempt WHERE OrderId = $orderId" | Where-Object { $_ -and $_.Trim() } | Select-Object -Last 1) }
function Get-Refunds([long]$orderId) { return (Invoke-Sql "SELECT ISNULL(STRING_AGG(CONCAT(Kind, '/', Status, '/', Amount), ',') WITHIN GROUP (ORDER BY Id), '-') FROM Parish.StorePaymentRefund WHERE OrderId = $orderId" | Where-Object { $_ -and $_.Trim() } | Select-Object -Last 1) }
function Get-EventCount([int]$attemptId) { return Get-Scalar "SELECT COUNT(*) FROM Parish.StorePaymentEvent WHERE AttemptId = $attemptId" }
function Get-SaleCount([long]$orderId) { return Get-Scalar "SELECT COUNT(*) FROM Parish.StoreSale WHERE OrderId = $orderId" }
function Get-Reserved([long]$orderId) { return Get-Scalar "SELECT CONCAT(SUM(CASE WHEN Status = 1 THEN 1 ELSE 0 END), '/', SUM(CASE WHEN Status = 2 THEN 1 ELSE 0 END), '/', SUM(CASE WHEN Status = 3 THEN 1 ELSE 0 END)) FROM Parish.StoreReservation WHERE OrderId = $orderId" }

# Place one online order of the caller's cart, start the payment and make the provider confirm it: returns the order id and the attempt id.
function New-PaidOrder([string]$token, [int]$itemId, [int]$quantity, $amount = $null)
{
    Set-Cart $token $itemId $quantity | Out-Null
    $placed = Send-Place $token
    $orderId = [long]$placed.Data.orderId
    $started = Send-Start $token $orderId
    $attemptId = [int]$started.Data.attemptId
    $callback = Send-Callback $attemptId 3 '' $amount
    return [pscustomobject]@{ OrderId = $orderId; AttemptId = $attemptId; Number = [string]$placed.Data.orderNumber; Total = [decimal]$placed.Data.total; Callback = $callback }
}

function New-OpenOrder([string]$token, [int]$itemId, [int]$quantity)
{
    Set-Cart $token $itemId $quantity | Out-Null
    $placed = Send-Place $token
    $orderId = [long]$placed.Data.orderId
    $started = Send-Start $token $orderId
    return [pscustomobject]@{ OrderId = $orderId; AttemptId = [int]$started.Data.attemptId; Number = [string]$placed.Data.orderNumber; Total = [decimal]$placed.Data.total }
}

function Age-Order([long]$orderId)
{
    Invoke-Sql "UPDATE Parish.StoreOrder SET ExpiresAt = DATEADD(HOUR, -1, SYSUTCDATETIME()) WHERE Id = $orderId; UPDATE Parish.StoreReservation SET ExpiresAt = DATEADD(HOUR, -1, SYSUTCDATETIME()) WHERE OrderId = $orderId AND Status = 1;" | Out-Null
}

function Invoke-OrderJob { Invoke-Sql "EXEC Parish.usp_StoreOrder_Manage @ActionId = 10, @ParishId = $script:parishId, @UserId = $script:adminUserId;" | Out-Null }
function Invoke-PaymentJob { return (Invoke-Sql "EXEC Parish.usp_StorePayment_Manage @ActionId = 10, @ParishId = $script:parishId, @UserId = $script:adminUserId, @Batch = 200;" | Where-Object { $_ -and $_.Trim() } | Select-Object -First 1).Trim() }
function Get-OrderState([long]$orderId) { return Get-Scalar "SELECT CONCAT(Status, '/', ISNULL(CancelSource, 0)) FROM Parish.StoreOrder WHERE Id = $orderId" }
function Get-HistoryNotes([long]$orderId) { return (Invoke-Sql "SELECT ISNULL(STRING_AGG(Note, '|') WITHIN GROUP (ORDER BY Id), '-') FROM Parish.StoreOrderStatusHistory WHERE OrderId = $orderId" | Where-Object { $_ -and $_.Trim() } | Select-Object -Last 1) }
function Get-PayingMessages([string]$token, [long]$orderId) { return $null }
#endregion

#region The API process
$apiPort = 0
$apiProcess = $null
$apiFiles = New-Object System.Collections.Generic.List[string]
$scratch = Join-Path $env:TEMP "cc-e2e20-$([guid]::NewGuid().ToString('N').Substring(0, 8))"
New-Item -ItemType Directory -Path $scratch | Out-Null

function Test-PortFree([int]$candidate)
{
    if (@(Get-NetTCPConnection -LocalPort $candidate -ErrorAction SilentlyContinue).Count -gt 0) { return $false }
    try { $probe = New-Object System.Net.Sockets.TcpListener ([Net.IPAddress]::Loopback, $candidate); $probe.Start(); $probe.Stop(); return $true } catch { return $false }
}

function Stop-Api
{
    if ($script:apiProcess -and -not $script:apiProcess.HasExited) { Stop-Process -Id $script:apiProcess.Id -Force; $script:apiProcess.WaitForExit(15000) | Out-Null }
    $script:apiProcess = $null
    if ($script:apiPort -gt 0)
    {
        $deadline = (Get-Date).AddSeconds(20)
        while (@(Get-NetTCPConnection -LocalPort $script:apiPort -State Listen -ErrorAction SilentlyContinue).Count -gt 0 -and (Get-Date) -lt $deadline) { Start-Sleep -Milliseconds 300 }
    }
}

# Starts the Parish API of the output folder on the free port with the given extra settings (environment variables of the API process only).
function Start-Api([hashtable]$settings = @{}, [bool]$withPassPhrase = $true)
{
    Stop-Api
    if ($script:apiPort -eq 0)
    {
        $first = if ($Port -gt 0) { $Port } else { 5084 }
        $candidate = $first
        while (-not (Test-PortFree $candidate) -and $candidate -lt $first + 60) { $candidate++ }
        if (-not (Test-PortFree $candidate)) { throw 'No free port was found for the API.' }
        $script:apiPort = $candidate
        $script:BaseUrl = "http://localhost:$candidate"
    }

    $values = @{ ASPNETCORE_ENVIRONMENT = 'Development'; StorePayment__Provider = 'Fake'; StorePayment__CallbackSecret = $script:callbackSecret; StorePaymentJob__Enabled = 'false'; StoreOrderExpiry__Enabled = 'false' }
    if ($withPassPhrase) { $values['MattMoney__OrgKeyEncryptionKey'] = $script:passPhrase }
    foreach ($name in $settings.Keys) { $values[$name] = $settings[$name] }
    foreach ($name in $values.Keys) { Set-Item -Path "Env:$name" -Value ([string]$values[$name]) }
    $index = $script:apiFiles.Count
    $out = Join-Path $scratch "api$index.out.txt"; $err = Join-Path $scratch "api$index.err.txt"
    $script:apiFiles.Add($out); $script:apiFiles.Add($err)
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

# Reads a file another process may still have open for writing.
function Read-SharedText([string]$path)
{
    $stream = New-Object System.IO.FileStream($path, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite)
    $reader = New-Object System.IO.StreamReader($stream)
    $text = $reader.ReadToEnd()
    $reader.Dispose(); $stream.Dispose()
    return $text
}
#endregion

$tag = "p20$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$pass = New-Password
$callbackSecret = New-Secret
$passPhrase = New-Secret
$merchantKey = "mk-$tag-$(New-Secret)"
$webhookKey = New-Secret
$marker = "Processor${tag}Text"
$mail = @{ admin = "$tag.admin$domain"; pastor = "$tag.pastor$domain"; staff = "$tag.staff$domain"; member = "$tag.member$domain"; none = "$tag.none$domain"; assoc = "$tag.assoc$domain"; admin2 = "$tag.admin2$domain"; payonly = "$tag.payonly$domain"; ret121 = "$tag.ret121$domain" }
$BaseUrl = ''
$memberUserId = 0; $parishId = 0; $adminUserId = 0

try
{
    #region Build and start the API
    if ($ApiOutput) { $apiDir = (Resolve-Path $ApiOutput).Path }
    else
    {
        $apiDir = Join-Path $env:TEMP 'cc-e2e20-api'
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
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E Payments Only $tag', 2, 0, @ParishId);
DECLARE @PayOnlyRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E Returns Only $tag', 2, 0, @ParishId);
DECLARE @RetRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId,  N'$($mail.admin)',   @pa, N'E2E', N'Admin', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.pastor)',  @pa, N'E2E', N'Pastor', 6, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.staff)',   @pa, N'E2E', N'Staff', 7, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.member)',  @pa, N'E2E', N'Member', 10, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.none)',    @pa, N'E2E', N'None', @NoneRoleId, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.assoc)',   @pa, N'E2E', N'Associate', 11, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)',  @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.payonly)', @pa, N'E2E', N'PayOnly', @PayOnlyRoleId, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.ret121)',  @pa, N'E2E', N'Returns', @RetRoleId, 1, 0, 0, 1);
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @NoneRoleId, 21, 2), (@ParishId, @PayOnlyRoleId, 126, 1), (@ParishId, @RetRoleId, 121, 1), (@ParishId, @RetRoleId, 126, 2);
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
    foreach ($who in @('admin', 'pastor', 'staff', 'member', 'none', 'assoc', 'admin2', 'payonly', 'ret121'))
    {
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $pass } ''
        $tokens[$who] = $s.Data.token
        $codes += $s.Status
    }
    Add-Compare 'E20-01' 'Setup: the administrator, the pastor, the staff user, the member, the associate pastor (a member too), a user without a right, the administrator of parish two (a member there), a user with Read/Write on 126 only and a user with Read/Write on 121 and Read Only on 126 sign in' '200 x9' ($codes -join ', ' -replace '(200(, )?){9}', '200 x9')
    $admin = $tokens.admin; $pastor = $tokens.pastor; $staff = $tokens.staff; $member = $tokens.member; $assoc = $tokens.assoc; $other = $tokens.admin2; $none = $tokens.none; $payonly = $tokens.payonly; $ret121 = $tokens.ret121
    #endregion

    #region Store, items, sales settings, ordering on, delivery off
    Invoke-Api $BaseUrl 'POST' 'StoreSaleSetting' 'SaveSalesSettings' @{ taxRate = 10; receiptPrefix = 'ST'; returnPeriodDays = 30; staffMaxDiscountPercent = 10 } $admin | Out-Null
    Invoke-Api $BaseUrl 'POST' 'StoreSetting' 'SaveStoreSetting' @{ isEnabled = $true; storeName = "Store $tag"; showQuantity = $true; showPrices = $true; currency = 'USD'; staleAfterDays = 30; hours = @() } $admin | Out-Null
    $catGoods = Add-Category $admin "Goods $tag"
    $rosary = Add-Item $admin $catGoods "Wooden Rosary $tag" 100 5.00
    $bible = Add-Item $admin $catGoods "Holy Bible $tag" 20 12.50
    $candle = Add-Item $admin $catGoods "Votive Candle $tag" 200 3.00
    $medal = Add-Item $admin $catGoods "Saint Medal $tag" 1 4.00
    $card = Add-Item $admin $catGoods "Prayer Card $tag" 50 2.00
    Send-OrderSettings $admin $false $false | Out-Null
    #endregion

    #region E20-02 rights
    $r = [ordered]@{}
    $r.noToken = (Invoke-Api $BaseUrl 'GET' 'StorePaymentOffice' 'GetPaymentSettings' $null '').Status
    foreach ($who in @('admin', 'pastor', 'staff', 'payonly', 'ret121', 'member', 'assoc', 'none')) { $r["${who}Settings"] = (Invoke-Api $BaseUrl 'GET' 'StorePaymentOffice' 'GetPaymentSettings' $null $tokens[$who]).Status }
    foreach ($who in @('admin', 'staff', 'member', 'none')) { $r["${who}Queue"] = (Invoke-Api $BaseUrl 'GET' 'StorePaymentOffice' 'GetPayments' $null $tokens[$who] '?pageNumber=1&pageSize=5').Status }
    foreach ($who in @('admin', 'pastor', 'payonly')) { $r["${who}Save"] = (Send-PaySettings $tokens[$who] $false).Status }
    foreach ($who in @('staff', 'ret121', 'member', 'none')) { $r["${who}Save"] = (Send-PaySettings $tokens[$who] $false).Status }
    $r.staffAccount = (Invoke-Api $BaseUrl 'POST' 'StorePaymentOffice' 'SavePaymentAccount' @{ providerOrganizationId = 1; isCardEnabled = $true; isAchEnabled = $false } $staff).Status
    $r.memberAccount = (Invoke-Api $BaseUrl 'POST' 'StorePaymentOffice' 'SavePaymentAccount' @{ providerOrganizationId = 1; isCardEnabled = $true; isAchEnabled = $false } $member).Status
    $r.memberPayment = (Get-Payment $member 1).Status
    $r.memberReport = (Invoke-Api $BaseUrl 'GET' 'StorePaymentOffice' 'GetPaymentReport' $null $member).Status
    $r.nonePay = (Send-Start $none 1).Status
    $r.noneStatus = (Get-PayStatus $none 1).Status
    $r.staffStart = (Send-Start $staff 1).Status
    $expected = 'noToken 401; adminSettings 200; pastorSettings 200; staffSettings 200; payonlySettings 200; ret121Settings 200; memberSettings 403; assocSettings 403; noneSettings 403; adminQueue 200; staffQueue 200; memberQueue 403; noneQueue 403; adminSave 200; pastorSave 200; payonlySave 200; staffSave 403; ret121Save 403; memberSave 403; noneSave 403; staffAccount 403; memberAccount 403; memberPayment 403; memberReport 403; nonePay 403; noneStatus 403; staffStart 422'
    Add-Compare 'E20-02' 'Rights on 126: no token is 401; settings, queue and report are read by Admin, Pastor, Staff, Read/Write and Read Only roles (200) and refused to a member, the associate pastor and a role without the right (403); saving the settings or the account needs Read/Write (Admin, Pastor and the 126 role 200; Staff, the Read Only role, a member, a user without the right 403); a user without 124 cannot start or read a payment (403); a staff user that is not a member gets 404 on Start Payment' $expected (Join-Result $r)
    #endregion

    #region E20-03 defaults and validation
    $d = Invoke-Api $BaseUrl 'GET' 'StorePaymentOffice' 'GetPaymentSettings' $null $admin
    $o = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetShopOptions' $null $member
    Add-Compare 'E20-03' 'A parish that never set up online payment: switched off, pay at pickup off (the store is online-only), hold 30 minutes, no account, no key, cannot pay (settings and shop options)' '200 enabled False pickup False hold 30 account False key False canPay False; shop available False pickup False hold 30' "$($d.Status) enabled $($d.Data.onlinePaymentEnabled) pickup $($d.Data.allowPayAtPickup) hold $($d.Data.paymentHoldMinutes) account $($d.Data.hasAccount) key $($d.Data.hasKey) canPay $($d.Data.canPay); shop available $($o.Data.onlinePaymentAvailable) pickup $($o.Data.allowPayAtPickup) hold $($o.Data.paymentHoldMinutes)"
    $r = [ordered]@{}
    $r.hold4 = (Send-PaySettings $admin $false $false 4).Status
    $r.hold241 = (Send-PaySettings $admin $false $false 241).Status
    $on = Send-PaySettings $admin $true
    $r.noAccount = "$($on.Status) $($on.Message)"
    $r.stillOff = (Invoke-Api $BaseUrl 'GET' 'StorePaymentOffice' 'GetPaymentSettings' $null $admin).Data.onlinePaymentEnabled
    Add-Compare 'E20-04' 'Settings validation: a hold of 4 or 241 minutes is 400; turning online payment on without a merchant account is refused (422, -47, the not available message) and nothing is saved' 'hold4 400; hold241 400; noAccount 422 Online Payment Is Not Available At The Moment.; stillOff False' (Join-Result $r)
    #endregion

    #region E20-05 MattMoney settings of the parish (a copy of Donor's Payment Settings, script 670)
    $r = [ordered]@{}
    $appKey = "ak-$tag-$(New-Secret)"
    $s1 = Invoke-Api $BaseUrl 'POST' 'StorePaymentOffice' 'SavePaymentAccount' @{ providerOrganizationId = 501; orgKey = $merchantKey; isCardEnabled = $true; isAchEnabled = $false } $admin
    $r.saveOrgKeyOnly = "$($s1.Status) $($s1.Message) org $($s1.Data.hasOrgKey) app $($s1.Data.hasAppKey) canPay $($s1.Data.canPay)"
    $on = Send-PaySettings $admin $true
    $r.onWithoutAppKey = "$($on.Status)"
    $bad = Invoke-Api $BaseUrl 'POST' 'StorePaymentOffice' 'SavePaymentAccount' @{ providerOrganizationId = 501; orgKey = "INVALID-$tag"; isCardEnabled = $true; isAchEnabled = $false } $admin
    $r.keyRefused = "$($bad.Status) $($bad.Message)"
    $s2 = Invoke-Api $BaseUrl 'POST' 'StorePaymentOffice' 'SavePaymentAccount' @{ providerOrganizationId = 501; appKey = $appKey; isCardEnabled = $true; isAchEnabled = $true } $pastor
    $r.appKeyKeepsOrgKey = "$($s2.Status) org $($s2.Data.hasOrgKey) app $($s2.Data.hasAppKey) canPay $($s2.Data.canPay)"
    $g = Invoke-Api $BaseUrl 'GET' 'StorePaymentOffice' 'GetPaymentAccount' $null $staff
    $r.read = "$($g.Status) org $($g.Data.providerOrganizationId) hasOrgKey $($g.Data.hasOrgKey) hasAppKey $($g.Data.hasAppKey) card $($g.Data.isCardEnabled) ach $($g.Data.isAchEnabled)"
    $r.longKey = (Invoke-Api $BaseUrl 'POST' 'StorePaymentOffice' 'SavePaymentAccount' @{ providerOrganizationId = 501; appKey = ('k' * 65); isCardEnabled = $true; isAchEnabled = $false } $admin).Status
    $r.noOrganization = (Invoke-Api $BaseUrl 'POST' 'StorePaymentOffice' 'SavePaymentAccount' @{ providerOrganizationId = 0; isCardEnabled = $true; isAchEnabled = $false } $admin).Status
    $r.keysNeverAnswered = "echoed $(@($rawAnswers | Where-Object { $_ -like "*$merchantKey*" -or $_ -like "*$appKey*" }).Count)"
    $r.keysEncrypted = Get-Scalar "SELECT CONCAT(CASE WHEN DATALENGTH(OrgKeyEncrypted) > 0 AND DATALENGTH(AppKeyEncrypted) > 0 THEN '1' ELSE '0' END, '/', CASE WHEN CHARINDEX(CAST(N'$merchantKey' AS varbinary(max)), CAST(OrgKeyEncrypted AS varbinary(max))) > 0 OR CHARINDEX(CAST('$merchantKey' AS varbinary(max)), CAST(OrgKeyEncrypted AS varbinary(max))) > 0 OR CHARINDEX(CAST('$appKey' AS varbinary(max)), CAST(AppKeyEncrypted AS varbinary(max))) > 0 THEN 'plain' ELSE 'encrypted' END) FROM Parish.StorePaymentAccount WHERE ParishId = $parishId"
    $r.noOtherAccount = Get-Scalar "SELECT COUNT(*) FROM Parish.StorePaymentAccount WHERE ParishId <> $parishId AND CreatedBy IN (SELECT Id FROM dbo.UserDetails WHERE Email LIKE N'$tag.%')"
    Add-Compare 'E20-05' 'The MattMoney settings (a copy of Donor): the Admin saves the id and the Organization Key (checked with MattMoney, the Fake accepts it): 200, org key saved, no application key, cannot pay; switching online payment on is refused (422, no application key); a key the Fake refuses (INVALID...) is 422 and saves nothing; the pastor saves the Application Key and both methods without sending the Organization Key and it is kept (can pay); the settings read back only flags; an application key of 65 characters and an id of 0 are 400; the answers never hold a key, the database holds both keys encrypted, no other parish got an account' "saveOrgKeyOnly 200 Updated successfully. org True app False canPay False; onWithoutAppKey 422; keyRefused 422 The Organization Key Was Not Accepted By MattMoney.; appKeyKeepsOrgKey 200 org True app True canPay True; read 200 org 501 hasOrgKey True hasAppKey True card True ach True; longKey 400; noOrganization 400; keysNeverAnswered echoed 0; keysEncrypted 1/encrypted; noOtherAccount 0" (Join-Result $r)
    #endregion

    #region E20-06 online payment off
    Set-Cart $member $rosary 2 | Out-Null
    $r = [ordered]@{}
    $p = Send-Place $member 2
    $r.place = "$($p.Status) $($p.Message)"
    $r.badMode = (Send-Place $member 3).Status
    $r.orders = Get-Scalar "SELECT COUNT(*) FROM Parish.StoreOrder WHERE ParishId = $parishId"
    $r.stock = Get-Stock $rosary
    $pickup = Send-Place $member 1
    $r.handoverRefused = "$($pickup.Status) $($pickup.Why)"
    $r.ordersAfter = Get-Scalar "SELECT COUNT(*) FROM Parish.StoreOrder WHERE ParishId = $parishId"
    Add-Compare 'E20-06' 'Online payment off (account ready, switch off): an online order is refused (422, -47, the message), payment mode 3 is 400, payment mode 1 (pay at hand-over, no longer offered) is 400 The Payment Option Is Not Valid., no order is created and nothing is reserved' "place 422 Online Payment Is Not Available At The Moment.; badMode 400; orders 0; stock 100/0; handoverRefused 400 The Payment Option Is Not Valid.; ordersAfter 0" (Join-Result $r)
    #endregion

    #region E20-07 switch on, shop options
    $on = Send-PaySettings $admin $true $false 30
    $o = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetShopOptions' $null $member
    $g = Invoke-Api $BaseUrl 'GET' 'StorePaymentOffice' 'GetPaymentSettings' $null $admin
    Add-Compare 'E20-07' 'Online payment on: the Admin saves it (200); the settings answer canPay True; the member options show onlinePaymentAvailable True, pay at pickup False (online-only), hold 30' '200 Updated successfully.; canPay True; shop available True pickup False hold 30' "$($on.Status) $($on.Message); canPay $($g.Data.canPay); shop available $($o.Data.onlinePaymentAvailable) pickup $($o.Data.allowPayAtPickup) hold $($o.Data.paymentHoldMinutes)"
    #endregion

    #region E20-08 place a pickup order with online payment
    $placeKey = New-Key
    Set-Cart $member $rosary 2 | Out-Null
    $pa = Send-Place $member 2 1 $placeKey
    $orderA = [long]$pa.Data.orderId
    $numberA = [string]$pa.Data.orderNumber
    $row = Get-Scalar "SELECT CONCAT(Status, '|', PaymentMode, '|', PaymentStatus, '|', Total, '|', PaidAmount, '|', CASE WHEN DATEDIFF(SECOND, CreatedAt, ExpiresAt) BETWEEN 1780 AND 1820 THEN 'hold30' ELSE CONCAT('hold', DATEDIFF(SECOND, CreatedAt, ExpiresAt)) END) FROM Parish.StoreOrder WHERE Id = $orderA"
    $res = Get-Scalar "SELECT CONCAT(COUNT(*), '/', SUM(CASE WHEN DATEDIFF(SECOND, o.CreatedAt, r.ExpiresAt) BETWEEN 1780 AND 1820 THEN 1 ELSE 0 END)) FROM Parish.StoreReservation AS r INNER JOIN Parish.StoreOrder AS o ON o.Id = r.OrderId WHERE r.OrderId = $orderA AND r.Status = 1"
    Add-Compare 'E20-08' 'Place a pickup order with online payment (2 rosaries, 10.00 + 1.00 tax): 201, status 12 Awaiting Payment, mode Pay Online (2), payment status Awaiting (1), total 11.00, nothing paid, the order and its reservation hold 30 minutes; the stock is reserved (100/2) and not deducted' "201 total 11.00 replayed False; db 12|2|1|11.00|0.00|hold30; reservations 1/1; stock 100/2" "$($pa.Status) total $(Format-Money $pa.Data.total) replayed $($pa.Data.replayed); db $row; reservations $res; stock $(Get-Stock $rosary)"
    $replay = Send-Place $member 2 1 $placeKey
    $asHandover = Invoke-Api $BaseUrl 'POST' 'StoreShop' 'PlaceOrder' @{ idempotencyKey = $placeKey; paymentMode = 1 } $member
    Add-Compare 'E20-09' 'Idempotent placing: the same key and mode answers the first order (replayed True, nothing more reserved); the same key with payment mode 1 is refused (400, the mode is not valid any more); one order exists' "201 same True replayed True; asHandover 400; stock 100/2; orders 1" "$($replay.Status) same $($replay.Data.orderId -eq $orderA) replayed $($replay.Data.replayed); asHandover $($asHandover.Status); stock $(Get-Stock $rosary); orders $(Get-Scalar "SELECT COUNT(*) FROM Parish.StoreOrder WHERE ParishId = $parishId AND PaymentMode = 2")"
    $mo = Get-MyOrder $member $orderA
    $oo = Get-OfficeOrder $admin $orderA
    $hd = $mo.Data.header
    Add-Compare 'E20-10' 'My Order and the office order of an order awaiting payment: status 12 (Awaiting Payment), mode 2, payment status 1, hold end shown, Cancel allowed, no attempt yet, no gateway data; the office order lists Awaiting Payment' "200 status 12 mode 2 pay 1 holdEnds True canCancel True attempts 0 retry True; office 200 12 Awaiting Payment; ref leak 0" "$($mo.Status) status $($hd.status) mode $($hd.paymentMode) pay $($hd.paymentStatus) holdEnds $($null -ne $hd.holdEndsAt) canCancel $($hd.canCancel) attempts $($hd.attemptCount) retry $($hd.canRetry); office $($oo.Status) $($oo.Data.header.status) $($oo.Data.header.statusName); ref leak $(@($mo.Raw) | Where-Object { $_ -like '*FAKE-*' } | Measure-Object | ForEach-Object { $_.Count })"
    $r = [ordered]@{}
    $r.confirm = (Send-Status $admin $orderA 2).Status
    $r.complete = "$((Send-Complete $admin $orderA @((New-Pay 1 11.00))).Status)"
    $r.noPayment = (Send-Complete $admin $orderA @()).Status
    $r.extend = (Invoke-Api $BaseUrl 'POST' 'StoreOrder' 'ExtendOrder' @{ orderId = $orderA; hours = 24 } $admin).Status
    $r.state = Get-OrderState $orderA
    Add-Compare 'E20-11' 'An order awaiting payment cannot be worked by the office: confirm (status change) and Complete Order (with cash or without a payment) are refused (409, -48), extending the hold is 409; the order is unchanged' 'confirm 409; complete 409; noPayment 409; extend 409; state 12/0' (Join-Result $r)
    #endregion

    #region E20-12 start payment
    $startKey = New-Key
    $st = Invoke-Api $BaseUrl 'POST' 'StoreShop' 'StartPayment' @{ orderId = $orderA; idempotencyKey = $startKey; amount = 0.01 } $member
    $attemptA1 = [int]$st.Data.attemptId
    $row = Get-Scalar "SELECT CONCAT(Status, '|', Amount, '|', ISNULL(GatewayReference, 'none'), '|', PaymentNumber, '|', IsExtra) FROM Parish.StorePaymentAttempt WHERE Id = $attemptA1"
    $urlOk = [string]$st.Data.redirectUrl -like "*paymentId=$attemptA1"
    Add-Compare 'E20-12' 'Start Payment (the member, an amount of 0.01 sent in the body is ignored): 200 Payment Started Successfully., a hosted page address for this payment id and the attempt id, the attempt is Redirected (2) for the stored total 11.00 (not the 0.01), its payment number is PA-nnnnnn, the gateway reference is not known yet (it arrives with the first provider event), no card data in the answer' "200 Payment Started Successfully. url True PA-True; db 2|11.00|none|True|0" "$($st.Status) $($st.Message) url $urlOk PA-$($row.Split('|')[3] -match '^PA-\d{6}$'); db $($row.Split('|')[0..2] -join '|')|$($row.Split('|')[3] -match '^PA-\d{6}$')|$($row.Split('|')[4])"
    $again = Send-Start $member $orderA $startKey
    $newKey = Send-Start $member $orderA
    $attemptA2 = [int]$newKey.Data.attemptId
    Add-Compare 'E20-13' 'Start Payment again: the same key answers the same attempt (200, the same id, no new attempt); another key closes the open attempt (Cancelled, 6) and opens a new one (Redirected, 2); two attempts exist' "200 same True; new 200 different True; attempts 6/0,2/0; paid attempts 0" "$($again.Status) same $($again.Data.attemptId -eq $attemptA1); new $($newKey.Status) different $($attemptA2 -ne $attemptA1); attempts $(Get-Attempts $orderA); paid attempts $(Get-Scalar "SELECT COUNT(*) FROM Parish.StorePaymentAttempt WHERE OrderId = $orderA AND Status = 4")"
    $r = [ordered]@{}
    $r.assocStarts = (Send-Start $assoc $orderA).Status
    $r.assocReadsStatus = (Get-PayStatus $assoc $orderA).Status
    $r.assocReadsOrder = (Get-MyOrder $assoc $orderA).Status
    $r.otherParish = (Send-Start $other $orderA).Status
    $r.adminNotMember = (Send-Start $admin $orderA).Status
    $r.unknownOrder = (Send-Start $member 999999999).Status
    $r.zero = (Send-Start $member 0).Status
    $r.noKey = (Invoke-Api $BaseUrl 'POST' 'StoreShop' 'StartPayment' @{ orderId = $orderA } $member).Status
    $r.longKey = (Send-Start $member $orderA ('k' * 65)).Status
    $r.attempts = Get-Attempts $orderA
    Add-Compare 'E20-14' "A member cannot start or read another member's payment: the associate pastor and the administrator of parish two get 404 on Start Payment and on the status, a user that is no member 404, an unknown order 404; order id 0, no key, and a 65 character key are 400; no attempt was added" 'assocStarts 404; assocReadsStatus 404; assocReadsOrder 404; otherParish 404; adminNotMember 422; unknownOrder 404; zero 400; noKey 400; longKey 400; attempts 6/0,2/0' (Join-Result $r)
    $ps = Get-PayStatus $member $orderA
    Add-Compare 'E20-15' 'The payment status poll of the member: order 12, mode 2, payment Awaiting, can still be paid (hold end shown), 2 attempts, the latest Redirected, not being confirmed, no refund pending, and no gateway reference or key in the answer' "200 12 2 1 holdEnds True attempts 2 latest 2 confirming False refund False leak 0" "$($ps.Status) $($ps.Data.orderStatus) $($ps.Data.paymentMode) $($ps.Data.paymentStatus) holdEnds $($null -ne $ps.Data.holdEndsAt) attempts $($ps.Data.attemptCount) latest $($ps.Data.latestAttemptStatus) confirming $($ps.Data.isBeingConfirmed) refund $($ps.Data.refundPending) leak $(@($ps.Raw | Where-Object { $_ -like '*FAKE-*' -or $_ -like "*$merchantKey*" }).Count)"
    #endregion

    #region E20-16 Processing and the callback checks
    $cb = Send-Callback $attemptA2 1
    $att = Get-Attempt $attemptA2
    $ps = Get-PayStatus $member $orderA
    Add-Compare 'E20-16' 'A signed Processing callback (status 1) for the open attempt: 200 Callback Applied Successfully., the attempt is Processing (3) with the provider reference FAKE-id stored, the order stays Awaiting Payment (12), the poll shows the payment is being confirmed and nothing can be retried' "200 Callback Applied Successfully.; attempt 3/0/0; ref FAKE-$attemptA2; order 12|2|1|0.00; confirming True" "$($cb.Status) $($cb.Message); attempt $att; ref $(Get-Scalar "SELECT GatewayReference FROM Parish.StorePaymentAttempt WHERE Id = $attemptA2"); order $(Get-OrderPay $orderA); confirming $($ps.Data.isBeingConfirmed)"
    $events0 = Get-EventCount $attemptA2
    $good = New-CallbackBody $attemptA2 3
    $goodSig = Get-Hmac $good
    $tamperedBody = $good -replace '"paymentStatusId":3', '"paymentStatusId":3,"amount":1.00'
    $otherSecretHmac = New-Object System.Security.Cryptography.HMACSHA256 (, [Text.Encoding]::UTF8.GetBytes((New-Secret)))
    $wrongSecretSig = (($otherSecretHmac.ComputeHash([Text.Encoding]::UTF8.GetBytes($good)) | ForEach-Object { $_.ToString('x2') }) -join ''); $otherSecretHmac.Dispose()
    $big = $good.TrimEnd('}') + ',"failedReason":"' + ('x' * 9000) + '"}'
    $r = [ordered]@{}
    $r.noSignature = (Send-Raw $good '').Status
    $r.wrongSecret = (Send-Raw $good $wrongSecretSig).Status
    $r.tampered = (Send-Raw $tamperedBody $goodSig).Status
    $r.garbage = (Send-Raw $good 'not-a-signature').Status
    $r.shortHex = (Send-Raw $good $goodSig.Substring(0, 62)).Status
    $r.oversized = (Send-Raw $big (Get-Hmac $big)).Status
    $r.notJson = (Send-Raw $good $goodSig 'text/plain').Status
    $r.noContentType = (Send-Raw $good $goodSig 'application/x-www-form-urlencoded').Status
    $badJson = '{"providerReference": '; $r.malformed = (Send-Raw $badJson (Get-Hmac $badJson)).Status
    $r.state = "events $((Get-EventCount $attemptA2) - $events0) attempt $(Get-Attempt $attemptA2) order $(Get-OrderPay $orderA)"
    Add-Compare 'E20-17' 'Callback authenticity: no signature, a signature made with another secret, a body changed after signing, a signature that is not hex, a short signature and an oversized body (9,000 characters of padding, even correctly signed) are all 401 and change nothing; a body that is not JSON (text or form content type) is 415; JSON that is cut off (signed) is 400; no event was stored, the attempt and the order are unchanged' 'noSignature 401; wrongSecret 401; tampered 401; garbage 401; shortHex 401; oversized 401; notJson 415; noContentType 415; malformed 400; state events 0 attempt 3/0/0 order 12|2|1|0.00' (Join-Result $r)
    $r = [ordered]@{}
    $unknownId = 2100000000 + (Get-Random -Minimum 1 -Maximum 999999)
    $u = Send-Callback $unknownId 3
    $r.unknown = "$($u.Status) $($u.Message) stored $(Get-Scalar "SELECT COUNT(*) FROM Parish.StorePaymentEvent WHERE GatewayReference = N'FAKE-$unknownId'")"
    $mismatch = Send-Callback $attemptA2 1 "FAKE-OTHER-$attemptA2"
    $r.otherReference = "$($mismatch.Status) $($mismatch.Message) attempt $(Get-Attempt $attemptA2) order $(Get-OrderPay $orderA)"
    $r.noReference = (Send-Raw (($good | ConvertFrom-Json | Select-Object paymentId, partnerUserId, paymentStatusId) | ConvertTo-Json -Compress) 'x').Status
    $noRef = (@{ paymentId = $attemptA2; partnerUserId = $memberUserId; paymentStatusId = 3 } | ConvertTo-Json -Compress)
    $noRefAnswer = Send-Raw $noRef (Get-Hmac $noRef)
    $r.noReferenceSigned = "$($noRefAnswer.Status) $($noRefAnswer.Message)"
    $badStatus = New-CallbackBody $attemptA2 9
    $r.statusNine = (Send-Raw $badStatus (Get-Hmac $badStatus)).Status
    $zeroId = New-CallbackBody 0 3
    $r.paymentZero = (Send-Raw $zeroId (Get-Hmac $zeroId)).Status
    Add-Compare 'E20-18' 'Callback values: a signed callback for an unknown payment id is 404 and stores nothing; another provider reference than the one the attempt has is refused (409, the not accepted message) and the order is unchanged; a missing reference (unsigned 401, signed 400), a status of 9 and payment id 0 are 400' 'unknown 404 Payment Not Found. stored 0; otherReference 409 The Callback Is Not Accepted. attempt 3/0/0 order 12|2|1|0.00; noReference 401; noReferenceSigned 400 Invalid request.; statusNine 400; paymentZero 400' (Join-Result $r)
    #endregion

    #region E20-19 wrong amount
    $wrong = Send-Callback $attemptA2 3 '' 1.00 "amt-$tag"
    $row = Get-Scalar "SELECT CONCAT(a.Status, '/', a.IsExtra, '/', a.HasMismatch, '|', o.Status, '|', o.PaymentStatus, '|', o.PaidAmount) FROM Parish.StorePaymentAttempt AS a INNER JOIN Parish.StoreOrder AS o ON o.Id = a.OrderId WHERE a.Id = $attemptA2"
    $queue = Invoke-Api $BaseUrl 'GET' 'StorePaymentOffice' 'GetPayments' $null $admin "?pageNumber=1&pageSize=20&search=$numberA"
    $qrow = @($queue.Data.page.items | Where-Object { $_.attemptId -eq $attemptA2 })[0]
    Add-Compare 'E20-19' 'A Funded callback that names another amount (1.00 for an order of 11.00): 422 The Payment Amount Does Not Match The Order., the order is NOT paid (still 12, awaiting), the attempt is flagged (HasMismatch) and stays Processing, the event is stored Refused (4), the payments queue shows the flag, nothing is paid' "422 The Payment Amount Does Not Match The Order.; db 3/0/1|12|1|0.00; refused events 2; queue mismatch True" "$($wrong.Status) $($wrong.Message); db $row; refused events $(Get-Scalar "SELECT COUNT(*) FROM Parish.StorePaymentEvent WHERE AttemptId = $attemptA2 AND Outcome = 4"); queue mismatch $($qrow.hasMismatch)"
    #endregion

    #region E20-20 Funded
    $fund = Send-Callback $attemptA2 3
    $row = Get-OrderPay $orderA
    $paidRow = Get-Scalar "SELECT CONCAT(CASE WHEN PaidAt IS NOT NULL THEN 'paidAt' ELSE 'noPaidAt' END, '|', CASE WHEN ExpiresAt > '2900-01-01' THEN 'noHold' ELSE 'hold' END) FROM Parish.StoreOrder WHERE Id = $orderA"
    $notice = Get-Scalar "SELECT COUNT(*) FROM Parish.Notification WHERE ParishId = $parishId AND ToUserId = $memberUserId AND Title = N'Payment Received' AND Content LIKE N'%$numberA%'"
    Add-Compare 'E20-20' 'The signed Funded callback with the right amount: 200 Callback Applied Successfully.; the attempt is Paid (4), the order moves 12 to New (1) with payment status Paid (2) and 11.00 paid, the order has no hold any more, the stock stays reserved (100/2: nothing is deducted at payment), the history says Paid Online, the member is told (1 Payment Received notice)' "200 Callback Applied Successfully.; attempt 4/0/1; order 1|2|2|11.00; paidAt|noHold; stock 100/2; history Order Placed|Paid Online; notices 1" "$($fund.Status) $($fund.Message); attempt $(Get-Attempt $attemptA2); order $row; $paidRow; stock $(Get-Stock $rosary); history $(Get-HistoryNotes $orderA); notices $notice"
    $events1 = Get-EventCount $attemptA2
    $paidRows = Get-Scalar "SELECT COUNT(*) FROM Parish.StorePaymentAttempt WHERE OrderId = $orderA AND Status = 4"
    $dup = Send-Callback $attemptA2 3
    $lower = Send-Callback $attemptA2 1 '' $null "low-$tag"
    $diffBody = Send-Callback $attemptA2 3 '' $null "evt-$tag"
    $applied = Get-Scalar "SELECT CONCAT(MAX(ReceivedCount), '/', SUM(CASE WHEN Outcome = 1 THEN 1 ELSE 0 END)) FROM Parish.StorePaymentEvent WHERE AttemptId = $attemptA2 AND GatewayStatus = 3 AND Outcome IN (1, 2)"
    Add-Compare 'E20-21' 'Replay and order: the same Funded body again is 200 Callback Already Received. (counted, nothing applied); a lower status (Processing) after Funded and another Funded body (a different event key) are 200 Callback Received. (ignored); exactly one attempt is Paid, the order is paid once (11.00, not 22.00) and the stock is unchanged' "dup 200 Callback Already Received.; lower 200 Callback Received.; other 200 Callback Received.; paid attempts 1; order 1|2|2|11.00; stock 100/2; applied events 2/1" "dup $($dup.Status) $($dup.Message); lower $($lower.Status) $($lower.Message); other $($diffBody.Status) $($diffBody.Message); paid attempts $(Get-Scalar "SELECT COUNT(*) FROM Parish.StorePaymentAttempt WHERE OrderId = $orderA AND Status = 4"); order $(Get-OrderPay $orderA); stock $(Get-Stock $rosary); applied events $applied"
    $ps = Get-PayStatus $member $orderA
    $st2 = Send-Start $member $orderA
    $mo = Get-MyOrder $member $orderA
    Add-Compare 'E20-22' 'After payment: the poll says Paid (2), nothing to retry, not confirming, a paid date; My Order shows no hold (hold end and expiry empty); Start Payment on the paid order is refused (409, -49); the member can still cancel it only through the normal cancel (CanCancel True)' "200 pay 2 Paid retry False confirming False paidAt True; myOrder holdEnds False expires empty; start 409 This Order Is Not Waiting For A Payment Right Now.; canCancel True" "$($ps.Status) pay $($ps.Data.paymentStatus) $($ps.Data.paymentStatusName) retry $($ps.Data.canRetry) confirming $($ps.Data.isBeingConfirmed) paidAt $($null -ne $ps.Data.paidAt); myOrder holdEnds $($null -ne $mo.Data.header.holdEndsAt) expires $(if ($null -eq $mo.Data.header.expiresAt) { 'empty' } else { $mo.Data.header.expiresAt }); start $($st2.Status) $($st2.Message); canCancel $($mo.Data.header.canCancel)"
    #endregion

    #region E20-23 queue, detail, report
    $q = Invoke-Api $BaseUrl 'GET' 'StorePaymentOffice' 'GetPayments' $null $staff "?pageNumber=1&pageSize=20&search=$numberA"
    $qrows = @($q.Data.page.items)
    $paidFilter = Invoke-Api $BaseUrl 'GET' 'StorePaymentOffice' 'GetPayments' $null $admin '?pageNumber=1&pageSize=20&attemptStatus=4'
    $pn = Get-Scalar "SELECT PaymentNumber FROM Parish.StorePaymentAttempt WHERE Id = $attemptA2"
    $byNumber = Invoke-Api $BaseUrl 'GET' 'StorePaymentOffice' 'GetPayments' $null $admin "?pageNumber=1&pageSize=20&search=$pn"
    $byName = Invoke-Api $BaseUrl 'GET' 'StorePaymentOffice' 'GetPayments' $null $admin '?pageNumber=1&pageSize=20&search=Mary'
    $detail = Get-Payment $staff $attemptA2
    $today = (Get-Date).ToUniversalTime().ToString('yyyy-MM-dd')
    $rep = Invoke-Api $BaseUrl 'GET' 'StorePaymentOffice' 'GetPaymentReport' $null $staff "?dateFrom=$today&dateTo=$today"
    $badRange = (Invoke-Api $BaseUrl 'GET' 'StorePaymentOffice' 'GetPayments' $null $admin '?pageNumber=1&pageSize=20&attemptStatus=12').Status
    Add-Compare 'E20-24' 'The payments queue (Staff reads): the order number finds its 2 attempts (Cancelled and Paid) newest first, the Paid filter lists only paid, the PA- number finds one, the member name prefix finds the member, the cards count awaiting, paid and refund figures; the detail has the header (Paid, 11.00, refundable 11.00), the events (without any body) and the history; the report of today counts the paid payment; an attempt status of 12 is 400' "queue 200 rows 2 first 4 Paid; paid filter ok True; number 1; name True; detail 200 Paid 11.00 refundable 11.00 events with body False; history True; report 200 paid 1 amount 11.00; badFilter 400" "queue $($q.Status) rows $($qrows.Count) first $($qrows[0].status) $($qrows[0].statusName); paid filter ok $(@($paidFilter.Data.page.items | Where-Object { $_.status -ne 4 }).Count -eq 0 -and $paidFilter.Data.page.totalCount -ge 1); number $($byNumber.Data.page.totalCount); name $($byName.Data.page.totalCount -ge 1); detail $($detail.Status) $($detail.Data.header.statusName) $(Format-Money $detail.Data.header.amount) refundable $(Format-Money $detail.Data.header.refundableAmount) events with body $($detail.Raw -like '*providerReference*'); history $(@($detail.Data.history).Count -ge 1); report $($rep.Status) paid $($rep.Data.totals.paidCount) amount $(Format-Money $rep.Data.totals.paidAmount); badFilter $badRange"
    #endregion

    #region E20-25 ConfirmReturn and the poll
    $openR = New-OpenOrder $member $candle 1
    $total = Format-Money $openR.Total
    $r = [ordered]@{}
    $ok = Send-Return $member $openR.OrderId $openR.AttemptId $memberUserId $total
    $r.signed = "$($ok.Status) $($ok.Message) pay $($ok.Data.paymentStatus) order $($ok.Data.orderStatus)"
    $r.nothingStored = "order $(Get-OrderPay $openR.OrderId) attempt $(Get-Attempt $openR.AttemptId) events $(Get-EventCount $openR.AttemptId)"
    $tamper = Send-Return $member $openR.OrderId $openR.AttemptId $memberUserId $total 0 "$([DateTimeOffset]::UtcNow.ToUnixTimeSeconds()).$($openR.AttemptId).$memberUserId.4242.0.RF1.99.00"
    $r.tampered = $tamper.Status
    $r.old = (Send-Return $member $openR.OrderId $openR.AttemptId $memberUserId $total 400).Status
    $r.otherPartner = (Send-Return $member $openR.OrderId $openR.AttemptId $assocUserId $total).Status
    $r.callerIsOther = (Send-Return $assoc $openR.OrderId $openR.AttemptId $memberUserId $total).Status
    $r.assocOwnReturnOnForeignAttempt = (Send-Return $assoc $openR.OrderId $openR.AttemptId $assocUserId $total).Status
    $r.wrongAmount = (Send-Return $member $openR.OrderId $openR.AttemptId $memberUserId '1.00').Status
    $r.noAmount = (Send-Return $member $openR.OrderId $openR.AttemptId $memberUserId '').Status
    $r.attemptOfOtherOrder = (Send-Return $member $orderA $openR.AttemptId $memberUserId $total).Status
    $r.noSignature = (Invoke-Api $BaseUrl 'POST' 'StoreShop' 'ConfirmReturn' @{ orderId = $openR.OrderId; paymentId = $openR.AttemptId; partnerUserId = $memberUserId; mmUserId = 1; resultCode = 0; refId = 'RF1'; totalAmount = $total; t = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds(); sig = ('a' * 64) } $member).Status
    $r.noToken = (Invoke-Api $BaseUrl 'POST' 'StoreShop' 'ConfirmReturn' @{ orderId = 1 } '').Status
    Add-Compare 'E20-26' 'The return endpoint: a correctly signed return for the own attempt answers the status from the server (200 Payment Status Retrieved Successfully., payment Awaiting 1, order 12) and stores or pays nothing; a changed signed value, a return older than 300 seconds, a return of another partner user, a return of another caller, a return for an attempt that is not of that order, a wrong amount (the signed total must be the stored one) and a bad signature are refused (400, amount 422, attempt of another order 404); no token is 401' "signed 200 Payment Status Retrieved Successfully. pay 1 order 12; nothingStored order 12|2|1|0.00 attempt 2/0/0 events 0; tampered 400; old 400; otherPartner 400; callerIsOther 400; assocOwnReturnOnForeignAttempt 404; wrongAmount 422; noAmount 200; attemptOfOtherOrder 404; noSignature 400; noToken 401" (Join-Result $r)
    Send-MemberCancel $member ([long]$openR.OrderId) | Out-Null
    #endregion

    #region E20-27 complete a paid pickup order
    $r = [ordered]@{}
    $r.confirm = (Send-Status $staff $orderA 2).Status
    $r.pack = (Send-Status $staff $orderA 3).Status
    $r.ready = (Send-Status $staff $orderA 4).Status
    $withForm = Send-Complete $admin $orderA @((New-Pay 1 11.00))
    $r.paymentFormRefused = "$($withForm.Status) $($withForm.Message)"
    $r.stillReady = "$(Get-OrderState $orderA) sales $(Get-SaleCount $orderA) stock $(Get-Stock $rosary)"
    Add-Compare 'E20-27' 'A paid pickup order is worked as usual (confirm, pack, ready for pickup by the Staff user: 200); Complete Order with a cash payment form on a paid order is refused (409, -29, the key message); the order stays Ready For Pickup (4), no sale, the stock is unchanged' 'confirm 200; pack 200; ready 200; paymentFormRefused 409 This Submission Key Was Already Used With Different Values.; stillReady 4/0 sales 0 stock 100/2' (Join-Result $r)
    $completeKey = New-Key
    $done = Send-Complete $staff $orderA @() $completeKey
    $saleA = [long]$done.Data.saleId
    $pay = Get-Scalar "SELECT CONCAT(COUNT(*), '|', MIN(Method), '|', MIN(Amount), '|', MIN(ISNULL(Reference, 'none')), '|', MIN(CASE WHEN AttemptId = $attemptA2 THEN 'attempt' ELSE 'other' END)) FROM Parish.StoreSalePayment WHERE SaleId = $saleA"
    $sale = Get-Scalar "SELECT CONCAT(Total, '|', TaxAmount, '|', AmountPaid, '|', ChangeDue, '|', Status, '|', ReceiptNumber) FROM Parish.StoreSale WHERE Id = $saleA"
    Add-Compare 'E20-28' 'Complete Order on a paid pickup order without a payment form: 201, ONE sale from the order (total 11.00, tax 1.00, paid 11.00, no change, receipt ST-000001) with ONE payment of method Card (2) for 11.00 linked to the paid attempt, whose reference is the gateway reference FAKE-id; the order is Completed (5); the stock is deducted once now (rosary 98/0, one Sale movement, the reservations Fulfilled)' "201 sale 1; payment 1|2|11.00|FAKE-$attemptA2|attempt; sale 11.00|1.00|11.00|0.00|1|ST-000001; order 5/0; stock 98/0; sale movements 1; reservations 0/0/1" "$($done.Status) sale $(Get-SaleCount $orderA); payment $pay; sale $sale; order $(Get-OrderState $orderA); stock $(Get-Stock $rosary); sale movements $(Get-MovementCount $rosary 6); reservations $(Get-Reserved $orderA)"
    $replay = Send-Complete $staff $orderA @() $completeKey
    $second = Send-Complete $admin $orderA @()
    Add-Compare 'E20-29' 'No second charge and no second sale: the same key again answers the same sale (replayed True), a new key on the completed order is 409; one sale, one payment row, one paid attempt, the paid amount is still 11.00, the stock was deducted once (98/0, one movement)' "replay 201 same True replayed True; second 409; sales 1 payments 1 paid attempts 1 paid 11.00; stock 98/0 movements 1" "replay $($replay.Status) same $($replay.Data.saleId -eq $saleA) replayed $($replay.Data.replayed); second $($second.Status); sales $(Get-SaleCount $orderA) payments $(Get-Scalar "SELECT COUNT(*) FROM Parish.StoreSalePayment WHERE SaleId = $saleA") paid attempts $(Get-Scalar "SELECT COUNT(*) FROM Parish.StorePaymentAttempt WHERE OrderId = $orderA AND Status = 4") paid $(Get-Scalar "SELECT PaidAmount FROM Parish.StoreOrder WHERE Id = $orderA"); stock $(Get-Stock $rosary) movements $(Get-MovementCount $rosary 6)"
    $receipt = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetMyReceipt' $null $member "?saleId=$saleA"
    $hasLongDigits = [bool]($receipt.Raw -match '\d{12,}')
    Add-Compare 'E20-30' "The member's receipt of the paid order opens (200), shows the method Card and never a gateway reference, an attempt, a card-like digit string or a key" "200 card True; gateway ref False; long digits False; attempt ids False" "$($receipt.Status) card $($receipt.Raw -match '(?i)card'); gateway ref $($receipt.Raw -like '*FAKE-*'); long digits $hasLongDigits; attempt ids $($receipt.Raw -like '*attemptId*')"
    #endregion

    #region E20-31 a long numeric provider reference
    $longRef = '8' + ((1..15 | ForEach-Object { Get-Random -Minimum 0 -Maximum 10 }) -join '')
    Set-Cart $member $card 3 | Out-Null
    $pl = Send-Place $member 2; $orderL = [long]$pl.Data.orderId
    $sl = Send-Start $member $orderL; $attemptL = [int]$sl.Data.attemptId
    $fl = Send-Callback $attemptL 3 $longRef
    Send-Status $admin $orderL 2 | Out-Null; Send-Status $admin $orderL 3 | Out-Null; Send-Status $admin $orderL 4 | Out-Null
    $dl = Send-Complete $admin $orderL @()
    $payL = Get-Scalar "SELECT CONCAT(MIN(Method), '|', MIN(Amount), '|', MIN(Reference), '|', CASE WHEN MIN(Reference) = (SELECT PaymentNumber FROM Parish.StorePaymentAttempt WHERE Id = $attemptL) THEN 'paymentNumber' ELSE 'other' END, '|', CASE WHEN MIN(Reference) LIKE N'%[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]%' THEN 'cardlike' ELSE 'safe' END) FROM Parish.StoreSalePayment WHERE SaleId = $($dl.Data.saleId)"
    $keepsRef = Get-Scalar "SELECT CASE WHEN GatewayReference = N'$longRef' THEN 'kept' ELSE 'lost' END FROM Parish.StorePaymentAttempt WHERE Id = $attemptL"
    $pnL = Get-Scalar "SELECT PaymentNumber FROM Parish.StorePaymentAttempt WHERE Id = $attemptL"
    Add-Compare 'E20-31' 'A provider reference of 16 digits (it could be a card number): the order is paid and completed (201), the receipt payment reference is the payment number PA-nnnnnn instead (never a digit string of 12 or more), the full reference stays on the attempt (kept), the method is Card for 18.00 hmm' 'x' 'y'
    $results.RemoveAt($results.Count - 1)
    $expectedTotalL = 6.60
    Add-Compare 'E20-31' 'A provider reference of 16 digits (it could be a card number): the order is paid and completed (201); the receipt payment reference is the payment number PA-nnnnnn instead (never a digit string of 12 or more) and the method is Card for the order total 6.60; the full provider reference stays on the attempt (kept)' "callback 200; complete 201; payment 2|6.60|$pnL|paymentNumber|safe; attempt reference kept" "callback $($fl.Status); complete $($dl.Status); payment $payL; attempt reference $keepsRef"
    #endregion

    #region E20-32 failed, retry, cancelled
    Set-Cart $member $bible 1 | Out-Null
    $pb = Send-Place $member 2; $orderB = [long]$pb.Data.orderId
    $b1 = Send-Start $member $orderB; $attemptB1 = [int]$b1.Data.attemptId
    $rej = Send-Callback $attemptB1 2 '' $null '' "$marker Declined By Issuer"
    $psB = Get-PayStatus $member $orderB
    $failRow = Get-Scalar "SELECT CONCAT(Status, '/', ISNULL(FailureCode, 0)) FROM Parish.StorePaymentAttempt WHERE Id = $attemptB1"
    Add-Compare 'E20-32' 'A Rejected (declined) callback with a text from the processor: 200 applied; the attempt is Failed (5) with the fixed code 1 Card Declined, the processor text is stored nowhere, the order stays Awaiting Payment (12) with its stock held (bible 20/1), the poll says it can be retried (latest attempt Failed, code 1, not confirming)' "200 Callback Applied Successfully.; attempt 5/1; order 12|2|1|0.00; stock 20/1; poll retry True latest 5 code 1 confirming False; text stored 0" "$($rej.Status) $($rej.Message); attempt $failRow; order $(Get-OrderPay $orderB); stock $(Get-Stock $bible); poll retry $($psB.Data.canRetry) latest $($psB.Data.latestAttemptStatus) code $($psB.Data.latestFailureCode) confirming $($psB.Data.isBeingConfirmed); text stored $(Get-Scalar "SELECT COUNT(*) FROM Parish.StorePaymentHistory WHERE ParishId = $parishId AND Note LIKE N'%$marker%'")"
    $b2 = Send-Start $member $orderB; $attemptB2 = [int]$b2.Data.attemptId
    $pay2 = Send-Callback $attemptB2 3
    Add-Compare 'E20-33' 'Pay Now again after a failure: a new Start Payment opens a second attempt (200, another id, Redirected); Funded pays the order (order New, Paid, 13.75, a delivery-free pickup); the attempts are Failed then Paid; the earlier failed attempt did not stop it' "start 200 different True; callback 200; order 1|2|2|13.75; attempts 5/0,4/0; stock 20/1" "start $($b2.Status) different $($attemptB2 -ne $attemptB1); callback $($pay2.Status); order $(Get-OrderPay $orderB); attempts $(Get-Attempts $orderB); stock $(Get-Stock $bible)"
    Set-Cart $member $candle 2 | Out-Null
    $pc = Send-Place $member 2; $orderC = [long]$pc.Data.orderId
    $c1 = Send-Start $member $orderC; $attemptC1 = [int]$c1.Data.attemptId
    $can = Send-Callback $attemptC1 4
    $psC = Get-PayStatus $member $orderC
    $cancelC = Send-MemberCancel $member $orderC
    Add-Compare 'E20-34' 'A Cancelled callback (the member left the page): 200 applied; the attempt is Cancelled (6), the order stays Awaiting Payment and can be retried; the member then cancels the unpaid order (200): the reservation is released (candle back to 200/0), the order is Cancelled by the member (6/1), no money moved and no refund exists' "200 Callback Applied Successfully.; attempt 6/0/0; retry True; cancel 200; state 6/1; stock 200/0; refunds -" "$($can.Status) $($can.Message); attempt $(Get-Attempt $attemptC1); retry $($psC.Data.canRetry); cancel $($cancelC.Status); state $(Get-OrderState $orderC); stock $(Get-Stock $candle); refunds $(Get-Refunds $orderC)"
    $lateOnCancelled = Send-Callback $attemptC1 3
    Add-Compare 'E20-35' 'A Funded callback for an attempt the member Cancelled on an order the member cancelled: the money arrived, so it is recorded as an extra payment (attempt Paid and extra) and a full refund of kind 4 Late Payment is created and sent at once (Done through the Fake gateway); the order stays cancelled and the stock is not reserved again' "200; attempt 8/1/0; order 6/1; refunds 4/3/6.60 done ref FAKE-RF; stock 200/0" "$($lateOnCancelled.Status); attempt $(Get-Attempt $attemptC1); order $(Get-OrderState $orderC); refunds $(Get-Refunds $orderC) done ref $(Get-Scalar "SELECT CASE WHEN GatewayRefundReference LIKE N'FAKE-RF-%' THEN 'FAKE-RF' ELSE ISNULL(GatewayRefundReference, 'none') END FROM Parish.StorePaymentRefund WHERE OrderId = $orderC"); stock $(Get-Stock $candle)"
    #endregion

    #region E20-36 expiry
    Set-Cart $member $candle 2 | Out-Null
    $pd = Send-Place $member 2; $orderD = [long]$pd.Data.orderId
    $d1 = Send-Start $member $orderD; $attemptD = [int]$d1.Data.attemptId
    Send-Callback $attemptD 1 | Out-Null
    Age-Order $orderD
    Invoke-OrderJob
    $skipped = "state $(Get-OrderState $orderD) attempt $(Get-Attempt $attemptD) stock $(Get-Stock $candle)"
    Invoke-Sql "UPDATE Parish.StorePaymentAttempt SET UpdatedAt = DATEADD(MINUTE, -61, SYSUTCDATETIME()) WHERE Id = $attemptD;" | Out-Null
    $jobAnswer = Invoke-PaymentJob
    Invoke-OrderJob
    Add-Compare 'E20-36' 'Expiry with a payment being confirmed: an unpaid online order past its hold is NOT expired while its attempt is Processing and changed within the hour (still 12, candle 200/2); after the attempt is quiet for 61 minutes the payment job expires the attempt (7) and the order job expires the order (Cancelled by expiry 6/3), the stock is released (200/0)' "skipped state 12/0 attempt 3/0/0 stock 200/2; after expired 1; attempt 7/0/0; state 6/3; stock 200/0" "skipped $skipped; after expired $jobAnswer; attempt $(Get-Attempt $attemptD); state $(Get-OrderState $orderD); stock $(Get-Stock $candle)"
    Set-Cart $member $candle 1 | Out-Null
    $pe = Send-Place $member 2; $orderE = [long]$pe.Data.orderId
    $e1 = Send-Start $member $orderE; $attemptE = [int]$e1.Data.attemptId
    Age-Order $orderE
    Invoke-Sql "UPDATE Parish.StorePaymentAttempt SET PageExpiresAt = DATEADD(MINUTE, -5, SYSUTCDATETIME()) WHERE Id = $attemptE;" | Out-Null
    $jobAnswer = Invoke-PaymentJob
    Invoke-OrderJob
    $paidStays = "order $(Get-OrderPay $orderB) attempt $(Get-Attempt $attemptB2)"
    Add-Compare 'E20-37' 'Expiry of an abandoned order: the page of its attempt passed, the payment job expires the attempt (7) and the order job closes the order (6/3) and releases the candle (200/0); a PAID order (the Bible order) is never expired: its hold is gone and it is still New and paid' "expired 1; attempt 7/0/0; state 6/3; stock 200/0; paid order stays order 1|2|2|13.75 attempt 4/0/0" "expired $jobAnswer; attempt $(Get-Attempt $attemptE); state $(Get-OrderState $orderE); stock $(Get-Stock $candle); paid order stays $paidStays"
    #endregion

    #region E20-38 late payment after expiry
    $lateE = Send-Callback $attemptE 3
    $histE = Get-HistoryNotes $orderE
    Add-Compare 'E20-38' 'A late Funded callback for an order that EXPIRED (stock still there): the order is revived, 200 applied; status New (1), paid (11 style: 3.30 with tax), the stock is reserved again (candle 200/1), the history says Paid After Expiry, the attempt is Paid and not extra, no refund' "200; order 1|2|2|3.30; stock 200/1; history ends Paid After Expiry; attempt 4/0/0; refunds -" "$($lateE.Status); order $(Get-OrderPay $orderE); stock $(Get-Stock $candle); history ends $($histE.Split('|')[-1]); attempt $(Get-Attempt $attemptE); refunds $(Get-Refunds $orderE)"
    Set-Cart $member $medal 1 | Out-Null
    $pm = Send-Place $member 2; $orderM = [long]$pm.Data.orderId
    $m1 = Send-Start $member $orderM; $attemptM = [int]$m1.Data.attemptId
    Age-Order $orderM
    Invoke-PaymentJob | Out-Null; Invoke-OrderJob
    Set-Cart $assoc $medal 1 | Out-Null
    $taken = Send-Place $assoc 2; $orderTaken = [long]$taken.Data.orderId
    $lateM = Send-Callback $attemptM 3
    Add-Compare 'E20-39' 'A late Funded callback for an expired order whose last medal is now reserved by someone else: it cannot be revived, so the attempt is recorded Paid but extra and a full refund of kind 4 Late Payment is created and sent (Done); the order stays cancelled (6/3), the other member keeps the medal (1/1)' "200; attempt 8/1/0; order 6/3; refunds 4/3/4.40; medal 1/1 (other order $orderTaken kept)" "$($lateM.Status); attempt $(Get-Attempt $attemptM); order $(Get-OrderState $orderM); refunds $(Get-Refunds $orderM); medal $(Get-Stock $medal) (other order $orderTaken kept)"
    Send-MemberCancel $assoc $orderTaken | Out-Null
    #endregion

    #region E20-40 double payment
    Set-Cart $member $card 2 | Out-Null
    $ph = Send-Place $member 2; $orderH = [long]$ph.Data.orderId
    $h1 = Send-Start $member $orderH; $attemptH1 = [int]$h1.Data.attemptId
    $h2 = Send-Start $member $orderH; $attemptH2 = [int]$h2.Data.attemptId
    $first = Send-Callback $attemptH2 3
    $secondPay = Send-Callback $attemptH1 3
    $extra = Get-Scalar "SELECT CONCAT(SUM(CASE WHEN IsExtra = 1 THEN 1 ELSE 0 END), '/', SUM(CASE WHEN IsExtra = 0 AND Status = 4 THEN 1 ELSE 0 END)) FROM Parish.StorePaymentAttempt WHERE OrderId = $orderH"
    $noticeD = Get-Scalar "SELECT COUNT(*) FROM Parish.Notification WHERE ParishId = $parishId AND ToUserId = $memberUserId AND Title = N'Duplicate Payment'"
    Add-Compare 'E20-40' "A second payment for an order that is already paid (two open pages, both paid): the first Funded pays the order; the second is recorded as an extra payment (Paid, extra) and becomes an automatic refund of kind 3 Double Payment for its full amount (4.40, sent, Done); the order is paid once (4.40, not 8.80), the member is told (1 Duplicate Payment notice)" "first 200; second 200; extra/paid 1/1; refunds 3/3/4.40; order 1|2|2|4.40; stock 47/2; notices 1" "first $($first.Status); second $($secondPay.Status); extra/paid $extra; refunds $(Get-Refunds $orderH); order $(Get-OrderPay $orderH); stock $(Get-Stock $card); notices $noticeD"
    #endregion

    #region E20-41 pay at pickup and pay on delivery
    $r = [ordered]@{}
    $o = Invoke-Api $BaseUrl 'GET' 'StoreShop' 'GetShopOptions' $null $member
    $r.optionsPickup = "options pickup $($o.Data.allowPayAtPickup)"
    $atPickup = Send-PaySettings $admin $true $true 30
    $r.settingsAtPickupTrue = "$($atPickup.Status) $($atPickup.Why)"
    $back = Invoke-Api $BaseUrl 'GET' 'StorePaymentOffice' 'GetPaymentSettings' $null $admin
    $r.settingsAfter = "pickup $($back.Data.allowPayAtPickup) enabled $($back.Data.onlinePaymentEnabled)"
    $r.dbPickup = Get-Scalar "SELECT CAST(AllowPayAtPickup AS varchar(1)) FROM Parish.StorePaymentSetting WHERE ParishId = $parishId"
    Set-Cart $member $card 1 | Out-Null
    $noPickup = Send-Place $member 1
    $r.handover = "$($noPickup.Status) $($noPickup.Why)"
    $onl = Send-Place $member 2; $orderP = [long]$onl.Data.orderId
    $r.onlineStillOk = "$($onl.Status) $(if ($orderP -gt 0) { Get-OrderPay $orderP } else { $onl.Message })"
    Send-MemberCancel $member $orderP | Out-Null
    Add-Compare 'E20-41' 'The store is online-only (replaces the pay-at-pickup cases): the shop options say pay at pickup False; saving the payment settings with allowPayAtPickup true is refused (400, Payment At Hand-Over Is Not Available. Members Pay Online Only.) and nothing changes (still False, online payment still on); a pay-at-handover order (mode 1) is refused (400) while an online order still works (201, awaiting payment)' "optionsPickup options pickup False; settingsAtPickupTrue 400 Payment At Hand-Over Is Not Available. Members Pay Online Only.; settingsAfter pickup False enabled True; dbPickup 0; handover 400 The Payment Option Is Not Valid.; onlineStillOk 201 12|2|1|0.00" (Join-Result $r)
    #endregion

    #region E20-42 delivery: zones, paid delivery
    Invoke-Api $BaseUrl 'POST' 'StoreDelivery' 'SaveDeliveryZone' @{ name = "Near $tag"; zipPrefixes = '968'; fee = 6.00; isActive = $true } $admin | Out-Null
    Send-OrderSettings $admin $true $false | Out-Null
    $r = [ordered]@{}
    Set-Cart $member $rosary 2 | Out-Null
    $cashDelivery = Send-Place $member 1 2
    $r.codRefused = "$($cashDelivery.Status) $($cashDelivery.Why)"
    $pDel = Send-Place $member 2 2; $orderDel = [long]$pDel.Data.orderId
    $r.onlineDelivery = "$($pDel.Status) total $(Format-Money $pDel.Data.total) db $(Get-OrderPay $orderDel)"
    $r.packBeforePay = (Invoke-Api $BaseUrl 'POST' 'StoreDelivery' 'PackDelivery' @{ orderId = $orderDel } $admin).Status
    $r.shipBeforePay = (Invoke-Api $BaseUrl 'POST' 'StoreDelivery' 'ShipDelivery' @{ orderId = $orderDel; carrier = 'E2E Courier'; trackingNumber = 'TRK1' } $admin).Status
    $r.deliveredBeforePay = (Invoke-Api $BaseUrl 'POST' 'StoreDelivery' 'MarkDelivered' @{ orderId = $orderDel; payments = @((New-Pay 1 17.00)); idempotencyKey = (New-Key) } $admin).Status
    Add-Compare 'E20-42' 'Delivery with online payment: a pay-on-delivery order (mode 1) is refused (400, the option is not valid); an online delivery order (2 rosaries, fee 6.00, tax 1.00) is placed Awaiting Payment with the total 17.00; Pack, Ship and Delivered before it is paid are all refused (409, -48)' 'codRefused 400 The Payment Option Is Not Valid.; onlineDelivery 201 total 17.00 db 12|2|1|0.00; packBeforePay 409; shipBeforePay 409; deliveredBeforePay 409' (Join-Result $r)
    $sDel = Send-Start $member $orderDel; $attemptDel = [int]$sDel.Data.attemptId
    $fDel = Send-Callback $attemptDel 3 '' 17.00
    $r = [ordered]@{}
    $r.paid = "$($fDel.Status) $(Get-OrderPay $orderDel) stock $(Get-Stock $rosary)"
    $r.pack = (Invoke-Api $BaseUrl 'POST' 'StoreDelivery' 'PackDelivery' @{ orderId = $orderDel } $admin).Status
    $r.ship = (Invoke-Api $BaseUrl 'POST' 'StoreDelivery' 'ShipDelivery' @{ orderId = $orderDel; carrier = 'E2E Courier'; trackingNumber = 'TRK1' } $admin).Status
    $r.shipped = "stock $(Get-Stock $rosary) ledger8 $(Get-MovementCount $rosary 8)"
    $r.outFor = (Invoke-Api $BaseUrl 'POST' 'StoreDelivery' 'MarkOutForDelivery' @{ orderId = $orderDel } $admin).Status
    $delKey = New-Key
    $withForm = Invoke-Api $BaseUrl 'POST' 'StoreDelivery' 'MarkDelivered' @{ orderId = $orderDel; payments = @((New-Pay 1 17.00)); idempotencyKey = $delKey } $admin
    $r.formRefused = "$($withForm.Status)"
    $delivered = Invoke-Api $BaseUrl 'POST' 'StoreDelivery' 'MarkDelivered' @{ orderId = $orderDel; payments = @(); idempotencyKey = $delKey } $admin
    $saleDel = [long]$delivered.Data.saleId
    $r.delivered = "$($delivered.Status) sale $(Get-SaleCount $orderDel) state $(Get-OrderState $orderDel)"
    $r.sale = Get-Scalar "SELECT CONCAT(Total, '|', ISNULL(AmountPaid, 0), '|', ChangeDue, '|', (SELECT COUNT(*) FROM Parish.StoreSalePayment WHERE SaleId = $saleDel), '|', (SELECT MIN(Method) FROM Parish.StoreSalePayment WHERE SaleId = $saleDel), '|', (SELECT MIN(Amount) FROM Parish.StoreSalePayment WHERE SaleId = $saleDel), '|', (SELECT COUNT(*) FROM Parish.StoreSalePayment WHERE SaleId = $saleDel AND AttemptId = $attemptDel)) FROM Parish.StoreSale WHERE Id = $saleDel"
    $replay = Invoke-Api $BaseUrl 'POST' 'StoreDelivery' 'MarkDelivered' @{ orderId = $orderDel; payments = @(); idempotencyKey = $delKey } $admin
    $r.replay = "$($replay.Status) same $($replay.Data.saleId -eq $saleDel); sales $(Get-SaleCount $orderDel); stock $(Get-Stock $rosary)"
    Add-Compare 'E20-43' 'A paid delivery order (callback with the amount 17.00): 200 paid, stock reserved (not deducted); Pack and Ship (200) deduct at ship (rosary 96/0, one ledger type 8 movement); Out For Delivery 200; Delivered with a cash payment form on a paid order is refused (409, -29); Delivered without a payment makes ONE sale (total 17.00 with the fee, paid 17.00, no change, ONE Card payment of 17.00 linked to the attempt, no second payment); the same key again answers the same sale' "paid 200 1|2|2|17.00 stock 96/2 hmm" 'x'
    $results.RemoveAt($results.Count - 1)
    Add-Compare 'E20-43' 'A paid delivery order (callback with the amount 17.00): 200 paid, the stock reserved and not deducted; Pack and Ship (200) deduct at ship (rosary 94/0 after the earlier 98, one ledger type 8 movement); Out For Delivery 200; Delivered with a cash payment form on a paid order is refused (409, -29); Delivered without a payment makes ONE sale (total 17.00 with the fee, paid 17.00, no change, ONE Card payment of 17.00 linked to the attempt, no second payment); the same key again answers the same sale' "paid 200 1|2|2|17.00 stock 98/2; pack 200; ship 200; shipped stock 96/0 ledger8 1; outFor 200; formRefused 409; delivered 201 sale 1 state 9/0; sale 17.00|17.00|0.00|1|2|17.00|1; replay 201 same True; sales 1; stock 96/0" (Join-Result $r)
    #endregion

    #region E20-44 cancel of a paid order (Done provider) and the refund rules
    $paidX = New-PaidOrder $member $card 2
    $orderX = $paidX.OrderId; $attemptX = $paidX.AttemptId
    $cancelX = Send-OfficeCancel $admin $orderX 'Customer Asked To Cancel'
    Add-Compare 'E20-44' 'Cancel of a paid order that was not handed over: the office Cancel Order (Admin) answers 200; the stock is released (card back to 46/0 style: reserved 0), a full refund of kind 1 Cancelled Order (4.40) is created and sent (Done by the Fake gateway), the order shows payment status Refunded (4) and nothing is refund-pending' 'x' 'y'
    $results.RemoveAt($results.Count - 1)
    $rowX = Get-Scalar "SELECT CONCAT(Status, '/', CancelSource, '|', PaymentMode, '|', PaymentStatus, '|', PaidAmount) FROM Parish.StoreOrder WHERE Id = $orderX"
    $psX = Get-PayStatus $member $orderX
    Add-Compare 'E20-44' 'Cancel of a paid order not yet handed over: the Staff user cancels it too (Cancel Order is a 123 right: 200 for Staff would be allowed) hmm' 'x' 'y'
    $results.RemoveAt($results.Count - 1)
    Add-Compare 'E20-44' 'Cancel of a paid order that was not handed over (office, Admin): 200; the order is Cancelled by the office (6/2), the stock of the order is released (the card keeps 2 reserved for the paid order of E20-40), a full refund of kind 1 Cancelled Order for 4.40 is created and sent in the same step (Done through the Fake gateway), the order payment status is Refunded (4), the attempt becomes Fully Refunded (8), and the poll shows no refund pending' "200 order 6/2|2|4|4.40; refunds 1/3/4.40; reserved 2; attempt 8/0/0; refundPending False" "$($cancelX.Status) order $rowX; refunds $(Get-Refunds $orderX); reserved $(Get-Scalar "SELECT ReservedQuantity FROM Parish.StoreItem WHERE Id = $card"); attempt $(Get-Attempt $attemptX); refundPending $($psX.Data.refundPending)"
    #endregion

    #region E20-45 return of a sale paid online
    $lines = (Invoke-Api $BaseUrl 'GET' 'StoreSale' 'GetSale' $null $admin "?saleId=$saleA").Data.lines
    $lineA = [long]@($lines)[0].lineId
    $wrongMethod = Invoke-Api $BaseUrl 'POST' 'StoreReturn' 'SaveReturn' @{ saleId = $saleA; reason = 'Customer Changed Mind'; refundMethod = 1; lines = @(@{ saleLineId = $lineA; quantity = 1; restock = $true }); idempotencyKey = (New-Key) } $admin
    $r = [ordered]@{}
    $otherMethods = @(3, 4) | ForEach-Object { (Invoke-Api $BaseUrl 'POST' 'StoreReturn' 'SaveReturn' @{ saleId = $saleA; reason = 'Customer Changed Mind'; refundMethod = $_; lines = @(@{ saleLineId = $lineA; quantity = 1; restock = $true }); idempotencyKey = (New-Key) } $admin).Status }
    $r.cashRefund = "$($wrongMethod.Status) $($wrongMethod.Why) check/other $($otherMethods -join '/') returns $(Get-Scalar "SELECT COUNT(*) FROM Parish.StoreReturn WHERE SaleId = $saleA") refunds $(Get-Refunds $orderA)"
    $retStaff = Invoke-Api $BaseUrl 'POST' 'StoreReturn' 'SaveReturn' @{ saleId = $saleA; reason = 'Customer Changed Mind'; refundMethod = 2; lines = @(@{ saleLineId = $lineA; quantity = 1; restock = $true }); idempotencyKey = (New-Key) } $staff
    $r.staffReturn = $retStaff.Status
    $ret1 = Invoke-Api $BaseUrl 'POST' 'StoreReturn' 'SaveReturn' @{ saleId = $saleA; reason = 'Customer Changed Mind'; refundMethod = 2; lines = @(@{ saleLineId = $lineA; quantity = 1; restock = $true }); idempotencyKey = (New-Key) } $admin
    $returnId1 = [long](Get-Scalar "SELECT TOP (1) Id FROM Parish.StoreReturn WHERE SaleId = $saleA ORDER BY Id")
    $r.firstReturn = "$($ret1.Status) refund $(Format-Money $ret1.Data.refundAmount) refunds $(Get-Refunds $orderA) order pay $(Get-Scalar "SELECT PaymentStatus FROM Parish.StoreOrder WHERE Id = $orderA")"
    $again = Send-RefundRequest $admin $null $returnId1 $null
    $r.onePerReturn = "$($again.Status) refunds $(Get-Scalar "SELECT COUNT(*) FROM Parish.StorePaymentRefund WHERE ReturnId = $returnId1")"
    Add-Compare 'E20-45' 'A return of a sale paid online (11.00, 2 rosaries): refunding it in cash is refused (422, -52, only to the card) and records nothing; the first return of one rosary by the Admin to the card (method 2) is 201 with the refund 5.50 and creates ONE gateway refund of kind 2 Return for 5.50 (sent, Done), the order payment status becomes Partially Refunded (3); a second refund request for the same return is refused (409, one refund per return) and no second refund row exists' "cashRefund 422 This Sale Was Paid Online, So It Can Only Be Refunded To The Card. returns 0 refunds -; staffReturn 201 hmm" 'x'
    $results.RemoveAt($results.Count - 1)
    Add-Compare 'E20-45' 'A return of a sale paid online (11.00, 2 rosaries): refund methods Cash (1), Check (3) and Other (4) are refused (400, the method is not valid: the card is the only refund method) and record nothing; the first return of one rosary to the card by the Admin is 201 with the refund 5.50 and creates ONE gateway refund of kind 2 Return for 5.50 (sent, Done) and the order payment status becomes Partially Refunded (3); a second refund request for the same return is refused (409, one refund per return) and no second refund row exists' "cashRefund 400 The Payment Or Refund Method Is Not Valid. check/other 400/400 returns 0 refunds -; staffReturn $($retStaff.Status); firstReturn 201 refund 5.50 refunds 2/3/5.50 order pay 3; onePerReturn 409 refunds 1" (Join-Result $r)
    #endregion

    #region E20-46 refund cap and refund rules
    $r = [ordered]@{}
    $over = Send-RefundRequest $admin $orderX $null 1.00
    $r.overCap = "$($over.Status) $($over.Message)"
    $r.both = (Send-RefundRequest $admin $orderX 1 $null).Status
    $r.neither = (Send-RefundRequest $admin $null $null $null).Status
    $r.staff = (Send-RefundRequest $staff $orderX $null $null).Status
    $r.member = (Send-RefundRequest $member $orderX $null $null).Status
    $r.refunds = Get-Refunds $orderX
    Add-Compare 'E20-46' 'Refund rules on the cancelled and fully refunded order of E20-44: a further refund of 1.00 on an order that is already fully refunded is refused (409, -48, not paid any more; the cap -51 on a partly refunded payment is covered by the database test); a request with both an order and a return, or with neither, is 400; Staff and a member are refused (403); still one refund exists' "overCap 409 This Order Has Not Been Paid Yet.; both 400; neither 400; staff 403; member 403; refunds 1/3/4.40" (Join-Result $r)
    #endregion

    #region E20-47 a provider that declines the refund: Manual Pending, closed by hand
    Start-Api @{ StorePayment__Fake__RefundOutcome = 'Declined' }
    $paidM = New-PaidOrder $member $card 1
    $r = [ordered]@{}
    $cancelM = Send-OfficeCancel $admin $paidM.OrderId 'Customer Asked To Cancel'
    $r.cancel = $cancelM.Status
    $r.refunds = Get-Refunds $paidM.OrderId
    $refundM = [long](Get-Scalar "SELECT TOP (1) Id FROM Parish.StorePaymentRefund WHERE OrderId = $($paidM.OrderId) ORDER BY Id")
    $r.cardNumber = (Send-RefundDone $admin $refundM '4111111111111111').Status
    $r.staffDone = (Send-RefundDone $staff $refundM 'BANK-REF-1').Status
    $done = Send-RefundDone $admin $refundM 'BANK-REF-1'
    $r.done = "$($done.Status) $($done.Message)"
    $r.after = Get-Refunds $paidM.OrderId
    $r.again = (Send-RefundDone $admin $refundM 'BANK-REF-2').Status
    Add-Compare 'E20-47' 'The provider declines a refund: the office cancel of a paid order is still 200 and the refund ends Manual Pending (kind 1, status 5, 2.20); a reference that looks like a card number is refused (422), Staff cannot close it (403); the Admin closes it with a bank reference (200 Refund Marked As Done Successfully., status 3); closing it again is 409' "cancel 200; refunds 1/5/2.20; cardNumber 422; staffDone 403; done 200 Refund Marked As Done Successfully.; after 1/3/2.20; again 409" (Join-Result $r)
    #endregion

    #region E20-48 a provider that is down: refund stays Sent, Start Payment answers 503
    Start-Api @{ StorePayment__Fake__RefundOutcome = 'Unavailable' }
    $paidU = New-PaidOrder $member $card 1
    $r = [ordered]@{}
    $r.cancel = (Send-OfficeCancel $admin $paidU.OrderId 'Customer Asked To Cancel').Status
    $r.refunds = Get-Refunds $paidU.OrderId
    Start-Api @{ StorePayment__Fake__StartOutcome = 'Unavailable' }
    Set-Cart $member $card 1 | Out-Null
    $placedU = Send-Place $member 2; $orderU = [long]$placedU.Data.orderId
    $startU = Send-Start $member $orderU
    $r.start = "$($startU.Status) $($startU.Message)"
    $r.attempt = Get-Scalar "SELECT CONCAT(Status, '/', ISNULL(FailureCode, 0)) FROM Parish.StorePaymentAttempt WHERE OrderId = $orderU"
    $r.order = Get-OrderState $orderU
    Send-MemberCancel $member $orderU | Out-Null
    Add-Compare 'E20-48' 'A provider that is down: the cancel of a paid order is 200 and its refund stays Sent (2) for the job to send again; Start Payment answers 503 The Payment Provider Is Not Available. Please Try Again Later., the attempt is Failed with code 2 (Provider Start Failed) and the order stays Awaiting Payment (12)' "cancel 200; refunds 1/2/2.20; start 503 The Payment Provider Is Not Available. Please Try Again Later.; attempt 5/2; order 12/0" (Join-Result $r)
    #endregion

    #region E20-51 to E20-55 Pay Order (the card or bank account typed on the checkout, MattMoney partner token API, Fake gateway) and the MattMoney webhook (2026-12-01, scripts 638 to 640)
    Start-Api @{ StorePayment__WebhookPathKey = $webhookKey }
    $cardGood = '4111111111111111'; $cardDeclined = '4000000000040099'; $routing = '021000021'; $account = '123456789'
    function New-PayBody([long]$orderId, [string]$key, [int]$method = 1, [string]$number = '4111111111111111')
    {
        $body = @{ orderId = $orderId; idempotencyKey = $key; methodType = $method; holderFirstName = 'Mary'; holderLastName = "O'Smith-Jones"; amount = 0.01 }
        if ($method -eq 1) { $body['cardType'] = 4; $body['cardNumber'] = $number; $body['expirationMonth'] = 12; $body['expirationYear'] = 2030; $body['cvv'] = '123' }
        else { $body['achHolderType'] = 0; $body['routingNumber'] = '021000021'; $body['accountNumber'] = '123456789' }
        return $body
    }
    function Send-Pay([string]$token, $body) { return Invoke-Api $BaseUrl 'POST' 'StoreShop' 'PayOrder' $body $token }
    function New-PlacedOrder { Set-Cart $member $card 1 | Out-Null; return [long](Send-Place $member 2).Data.orderId }
    function Send-Webhook([string]$key, $fields)
    {
        $uri = "$BaseUrl/api/v1/StorePaymentWebhook/Webhook" + $(if ($key) { "?key=$key" } else { '' })
        return Invoke-Web @{ Uri = $uri; Method = 'POST'; UseBasicParsing = $true; Body = [Text.Encoding]::UTF8.GetBytes(($fields | ConvertTo-Json -Compress)); ContentType = 'application/json' } 'POST'
    }
    function Get-PayRow([long]$orderId) { return Get-Scalar "SELECT TOP 1 CONCAT(Status, '|', ISNULL(MethodType, 0), '|', ISNULL(Last4, '-'), '|', ISNULL(Token, '-'), '|', CASE WHEN ProviderFuzeId IS NULL THEN 'nofuze' ELSE 'fuze' END, '|', ISNULL(GatewayReference, '-')) FROM Parish.StorePaymentAttempt WHERE OrderId = $orderId ORDER BY Id DESC" }
    function Get-OrderPaid([long]$orderId) { return Get-Scalar "SELECT CONCAT(Status, '|', PaymentStatus) FROM Parish.StoreOrder WHERE Id = $orderId" }

    #region E20-51 a card is charged and the order is paid
    $order1 = New-PlacedOrder
    $pay1 = Send-Pay $member (New-PayBody $order1 (New-Key))
    $attempt1 = [int](Get-Scalar "SELECT TOP 1 Id FROM Parish.StorePaymentAttempt WHERE OrderId = $order1 ORDER BY Id DESC")
    $r = [ordered]@{}
    $r.pay = "$($pay1.Status) $($pay1.Message)"
    $r.row = Get-PayRow $order1
    $r.order = Get-OrderPaid $order1
    $r.amount = Get-Scalar "SELECT CASE WHEN a.Amount = o.Total THEN 'stored total' ELSE 'other amount' END FROM Parish.StorePaymentAttempt AS a INNER JOIN Parish.StoreOrder AS o ON o.Id = a.OrderId WHERE a.Id = $attempt1"
    $paid1 = Send-Pay $member (New-PayBody $order1 (New-Key))
    $r.again = "$($paid1.Status) $($paid1.Message)"
    Add-Compare 'E20-51' 'Pay Order with a valid Visa: 200 Payment Completed Successfully.; the attempt is Paid (4) with method 1, the last 4 digits only, the Fake token and a fuze id and the reference FAKE-id; the order is New with payment Paid; the amount is the stored order total, not the 0.01 of the request; a second Pay Order of the paid order is 409 This Order Is Not Waiting For A Payment Right Now.' "pay 200 Payment Completed Successfully.; row 4|1|1111|FAKE-OK|fuze|FAKE-$attempt1; order 1|2; amount stored total; again 409 This Order Is Not Waiting For A Payment Right Now." (Join-Result $r)
    #endregion

    #region E20-52 a declined card closes the attempt and the member can try again
    $order2 = New-PlacedOrder
    $bad = Send-Pay $member (New-PayBody $order2 (New-Key) 1 $cardDeclined)
    $r = [ordered]@{}
    $r.declined = "$($bad.Status) $($bad.Message)"
    $r.row = (Invoke-Sql "SELECT TOP 1 CONCAT(Status, '/', ISNULL(FailureCode, 0)) FROM Parish.StorePaymentAttempt WHERE OrderId = $order2 ORDER BY Id DESC" | Where-Object { $_ } | Select-Object -First 1)
    $r.order = Get-OrderPaid $order2
    $retry = Send-Pay $member (New-PayBody $order2 (New-Key))
    $r.retry = "$($retry.Status) $($retry.Message)"
    $r.after = Get-OrderPaid $order2
    Add-Compare 'E20-52' 'A declined card (the Fake declines a number ending 0099): 422 Declined By The Payment Provider.; the attempt is Failed (5) with code 1 and the order stays Awaiting Payment (12|1); a new try with a good card is 200 and the order is paid' "declined 422 Declined By The Payment Provider.; row 5/1; order 12|1; retry 200 Payment Completed Successfully.; after 1|2" (Join-Result $r)
    #endregion

    #region E20-53 an eCheck is Processing until the MattMoney webhook settles it
    $order3 = New-PlacedOrder
    $ach = Send-Pay $member (New-PayBody $order3 (New-Key) 2)
    $attempt3 = [int](Get-Scalar "SELECT TOP 1 Id FROM Parish.StorePaymentAttempt WHERE OrderId = $order3 ORDER BY Id DESC")
    $ref3 = "FAKE-$attempt3"
    $hook = @{ TransRefID = $ref3; Custom1 = $merchantKey; Transaction_Type = 1; Transaction_Data_Type = 1; ACH_Transaction_Status = 3 }
    $r = [ordered]@{}
    $r.pay = "$($ach.Status) $($ach.Message)"
    $r.row = Get-PayRow $order3
    $r.order = Get-OrderPaid $order3
    $r.wrongKey = (Send-Webhook ('x' * 40) $hook).Status
    $r.noKey = (Send-Webhook '' $hook).Status
    $otherOrgHook = @{ TransRefID = $ref3; Custom1 = 'another-organization-key'; Transaction_Type = 1; Transaction_Data_Type = 1; ACH_Transaction_Status = 3 }
    $r.otherOrg = (Send-Webhook $webhookKey $otherOrgHook).Status
    $r.unknown = (Send-Webhook $webhookKey @{ TransRefID = 'NO-SUCH-REF'; Custom1 = $merchantKey; Transaction_Type = 1; ACH_Transaction_Status = 3 }).Status
    $r.noRef = (Send-Webhook $webhookKey @{ Custom1 = $merchantKey }).Status
    $r.stillOrder = Get-OrderPaid $order3
    $funded = Send-Webhook $webhookKey $hook
    $r.funded = "$($funded.Status) $($funded.Message)"
    $r.paidRow = Get-PayRow $order3
    $r.paidOrder = Get-OrderPaid $order3
    $replay = Send-Webhook $webhookKey $hook
    $r.replay = "$($replay.Status) $($replay.Message)"
    Add-Compare 'E20-53' 'Pay Order with a bank account: 200 Payment Is Being Processed., the attempt is Processing (3) with method 2 and the last 4 digits of the account, the order still waits (12|1); the webhook is refused with a wrong key (404), no key (404), another organization key (403), no reference (422) and answers 503 for an unknown reference; the Funded webhook (ACH status 3 with the organization key) is 200 Callback Applied Successfully., the attempt is Paid and the order paid (1|2); the same webhook again is 200 Callback Already Received.' "pay 200 Payment Is Being Processed.; row 3|2|6789|FAKE-OK|fuze|$ref3; order 12|1; wrongKey 404; noKey 404; otherOrg 403; unknown 503; noRef 422; stillOrder 12|1; funded 200 Callback Applied Successfully.; paidRow 4|2|6789|FAKE-OK|fuze|$ref3; paidOrder 1|2; replay 200 Callback Already Received." (Join-Result $r)
    #endregion

    #region E20-54 Pay Order validation and access
    $order4 = New-PlacedOrder
    $r = [ordered]@{}
    $badNumber = Send-Pay $member (New-PayBody $order4 (New-Key) 1 '4111111111111112')
    $r.luhn = $badNumber.Status
    $noKey = New-PayBody $order4 ''; $r.noKey = (Send-Pay $member $noKey).Status
    $badMethod = New-PayBody $order4 (New-Key) 1; $badMethod['methodType'] = 9; $r.method = (Send-Pay $member $badMethod).Status
    $expired = New-PayBody $order4 (New-Key); $expired['expirationYear'] = 2020; $r.expired = (Send-Pay $member $expired).Status
    $r.noToken = (Send-Pay '' (New-PayBody $order4 (New-Key))).Status
    $r.noRoute = (Send-Pay $none (New-PayBody $order4 (New-Key))).Status
    $r.attempts = Get-Scalar "SELECT COUNT(*) FROM Parish.StorePaymentAttempt WHERE OrderId = $order4"
    Send-MemberCancel $member $order4 | Out-Null
    Add-Compare 'E20-54' 'Pay Order refuses a card number that fails the Luhn check, a missing submission key, a method that is not 1 or 2 and an expired card (400); no token is 401, a user without the shopping right 403; none of them opens a payment attempt (0)' 'luhn 400; noKey 400; method 400; expired 400; noToken 401; noRoute 403; attempts 0' (Join-Result $r)
    #endregion

    #region E20-55 no card or bank number is stored or logged
    $logText = ''
    foreach ($file in $apiFiles) { if (Test-Path $file) { $logText += Read-SharedText $file } }
    $answersText = ($rawAnswers -join "`n")
    $r = [ordered]@{}
    $numbers = @($cardGood, $cardDeclined, $routing, $account, $webhookKey)
    $r.inLog = @($numbers | Where-Object { $logText.Contains($_) }).Count
    $r.inAnswers = @(@($cardGood, $cardDeclined, $routing, $account, $webhookKey) | Where-Object { $answersText.Contains($_) }).Count
    $r.inDatabase = Get-Scalar "SELECT COUNT(*) FROM Parish.StorePaymentAttempt WHERE ParishId = $parishId AND (Token LIKE N'%$cardGood%' OR Token LIKE N'%$account%' OR Last4 NOT LIKE N'[0-9][0-9][0-9][0-9]')"
    Add-Compare 'E20-55' 'The card numbers, the routing and account numbers and the webhook key are never in the API log or in an answer, and the attempts hold only the token and the last 4 digits' 'inLog 0; inAnswers 0; inDatabase 0' (Join-Result $r)
    #endregion
    #endregion

    #region E20-49 parish scope and secrets
    $r = [ordered]@{}
    $otherQueue = Invoke-Api $BaseUrl 'GET' 'StorePaymentOffice' 'GetPayments' $null $other '?pageNumber=1&pageSize=50'
    $r.otherQueue = "$($otherQueue.Status) rows $(@($otherQueue.Data.page.items).Count)"
    $r.otherDetail = (Get-Payment $other $attemptX).Status
    $r.otherRefund = (Send-RefundRequest $other $orderX $null $null).Status
    $logText = ''
    foreach ($file in $apiFiles) { if (Test-Path $file) { $logText += Read-SharedText $file } }
    $answersText = ($rawAnswers -join "`n")
    $secretsInLog = @($callbackSecret, $passPhrase, $merchantKey, $webhookKey, $pass) | Where-Object { $logText.Contains($_) }
    $secretsInAnswers = @($callbackSecret, $passPhrase, $merchantKey, $webhookKey, $pass) | Where-Object { $answersText.Contains($_) }
    $signaturesInLog = @($signatures | Where-Object { $logText.Contains($_) }).Count
    $r.secretsInLog = @($secretsInLog).Count
    $r.secretsInAnswers = @($secretsInAnswers).Count
    $r.signaturesInLog = $signaturesInLog
    Add-Compare 'E20-49' 'Parish scope and secrets: the administrator of parish two sees none of this parish payments (queue empty), gets 404 on a payment detail and on a refund of its order; the API log and every answer hold none of the callback secret, the pass phrase, the merchant key or a password, and the log holds no callback signature' "otherQueue 200 rows 0; otherDetail 404; otherRefund 404; secretsInLog 0; secretsInAnswers 0; signaturesInLog 0" (Join-Result $r)
    #endregion

    #region E20-50 export of the payments
    $r = [ordered]@{}
    $r.admin = (Invoke-Api $BaseUrl 'GET' 'StorePaymentOffice' 'ExportPayments' $null $admin '?pageNumber=1&pageSize=20').Status
    $r.staff = (Invoke-Api $BaseUrl 'GET' 'StorePaymentOffice' 'ExportPayments' $null $staff '?pageNumber=1&pageSize=20').Status
    $r.filtered = (Invoke-Api $BaseUrl 'GET' 'StorePaymentOffice' 'ExportPayments' $null $admin '?attemptStatus=4&search=PA-').Status
    $r.member = (Invoke-Api $BaseUrl 'GET' 'StorePaymentOffice' 'ExportPayments' $null $member '?pageNumber=1&pageSize=20').Status
    $r.none = (Invoke-Api $BaseUrl 'GET' 'StorePaymentOffice' 'ExportPayments' $null $none '?pageNumber=1&pageSize=20').Status
    $r.noToken = (Invoke-Api $BaseUrl 'GET' 'StorePaymentOffice' 'ExportPayments' $null '').Status
    $r.badStatus = (Invoke-Api $BaseUrl 'GET' 'StorePaymentOffice' 'ExportPayments' $null $admin '?attemptStatus=12').Status
    Add-Compare 'E20-50' 'Export of the payments: the Admin and Staff (Read on 126) get the Excel file (200), also with a status and a search filter; a member and a user without the right are refused (403), no token is 401; an attempt status of 12 is 400' "admin 200; staff 200; filtered 200; member 403; none 403; noToken 401; badStatus 400" (Join-Result $r)
    #endregion
}
catch
{
    Add-Case 'E20-STOP' 'The script ran to the end without an error' 'no error' "stopped: $($_.Exception.Message) (line $($_.InvocationInfo.ScriptLineNumber))" $false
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
     + (SELECT COUNT(*) FROM dbo.Role WHERE Name LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.Member WHERE Code LIKE N'$tag-%') + (SELECT COUNT(*) FROM Parish.Family WHERE Code LIKE N'$tag-%')
     + (SELECT COUNT(*) FROM Parish.StorePaymentAttempt AS a WHERE NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = a.ParishId))
     + (SELECT COUNT(*) FROM Parish.StoreOrder AS o WHERE NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = o.ParishId)) AS varchar(12));
"@
    try { $left = Get-Scalar $cleanup } catch { $left = "cleanup failed: $($_.Exception.Message)" }
    Add-Case 'E20-99' 'Cleanup: the test diocese, parishes, roles, accounts, family, members, orders, payments, refunds, sales and settings are removed; no row of a removed parish is left' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-List Id, Status, Case, Expected, Actual | Out-String -Width 4000
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
