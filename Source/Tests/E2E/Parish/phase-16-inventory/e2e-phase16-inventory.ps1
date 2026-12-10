# End-to-end checks of the Virtual Store stock ledger of the Parish portal (Parish phase 16, scripts 578 and 579: feature 119 Store Inventory): the menu and the rights by role, the
# migration of an item that had a quantity, the opening stock, Stock In, Stock Out, Adjustment and Reversal with their refusals and exact messages, the repeated submission key, the
# parish-local day, the balance, the cards, the history and its filters, the movement report arithmetic, the low stock list and the store default level, the bulk adjustment (one
# movement per item), the quantity actions of the item (now adjustments), the immutability of the ledger, the concurrency of two stock outs on the last units, the isolation between
# two parishes, the print and the export, and the Title Case of every message, against a running Parish API and the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase16-inventory.ps1 [-BaseUrl http://localhost:5084]
# The database connection is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString) or, when there are none, from the environment variable
# ConnectionStrings__ConnString (the same name the API reads); nothing secret is printed or written. The script creates a fictional diocese (Hawaii time zone) with two parishes, a
# role of parish one without a right on the inventory, an administrator, a staff user, a member and a user without a right of parish one and an administrator of parish two
# (e-mails ending @e2e.catholicconnect.local, one random password generated here), and removes everything it created in the finally block, the ledger rows included (the clean-up
# session sets SESSION_CONTEXT 'StoreLedgerPurge', the one way a movement can be deleted). No existing row is changed. The default rights of script 578 apply (Admin, Pastor and Staff
# Read/Write on 119, nobody else).
param([string]$BaseUrl = 'http://localhost:5084')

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

function Join-Names($list, [string]$property = 'name') { return ((@($list) | ForEach-Object { $_.$property } | Sort-Object) -join ',') }

function Add-Category([string]$token, [string]$name) { return [int](Invoke-Api $BaseUrl 'POST' 'StoreCategory' 'SaveStoreCategory' @{ name = $name; isInUse = $true } $token).Data }

function Add-Item([string]$token, [int]$categoryId, [string]$name, [int]$quantity, $level = $null, [string]$code = '')
{
    $body = @{ categoryId = $categoryId; name = $name; quantity = $quantity }
    if ($null -ne $level) { $body['lowStockLevel'] = $level }
    if ($code) { $body['code'] = $code }
    return [int](Invoke-Api $BaseUrl 'POST' 'StoreItem' 'SaveStoreItem' $body $token).Data
}

function Get-Quantity([int]$itemId) { return [int](Get-Scalar "SELECT Quantity FROM Parish.StoreItem WHERE Id = $itemId") }

function Get-MovementCount([int]$itemId, [string]$extra = '') { return [int](Get-Scalar "SELECT COUNT(*) FROM Parish.StoreStockMovement WHERE ItemId = $itemId $extra") }

function Send-Stock([string]$token, [string]$action, $body) { return Invoke-Api $BaseUrl 'POST' 'StoreInventory' $action $body $token }
#endregion

$tag = "p16$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$pass = New-Password
$mail = @{ admin = "$tag.admin$domain"; staff = "$tag.staff$domain"; member = "$tag.member$domain"; none = "$tag.none$domain"; assoc = "$tag.assoc$domain"; admin2 = "$tag.admin2$domain" }
$today = [TimeZoneInfo]::ConvertTimeBySystemTimeZoneId([DateTime]::UtcNow, 'Hawaiian Standard Time').ToString('yyyy-MM-dd')
$tenDaysAgo = [DateTime]::ParseExact($today, 'yyyy-MM-dd', $null).AddDays(-10).ToString('yyyy-MM-dd')

try
{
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
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E No Inventory Right $tag', 2, 0, @ParishId);
DECLARE @NoneRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId,  N'$($mail.admin)',  @pa, N'E2E', N'Admin', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.staff)',  @pa, N'E2E', N'Staff', 7, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.member)', @pa, N'E2E', N'Member', 10, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.none)',   @pa, N'E2E', N'None', @NoneRoleId, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.assoc)',  @pa, N'E2E', N'Associate', 11, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)', @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1);
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @NoneRoleId, 21, 2);
SELECT CONCAT(@ParishId, '|', @Parish2Id, '|', @NoneRoleId);
"@
    $ids = (Get-Scalar $setup).Split('|')
    $parishId = [int]$ids[0]

    $tokens = @{}; $menus = @{}; $codes = @()
    foreach ($who in @('admin', 'staff', 'member', 'none', 'assoc', 'admin2'))
    {
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $pass } ''
        $tokens[$who] = $s.Data.token
        $menus[$who] = @($s.Data.menu | ForEach-Object { [int]$_.featureId })
        $codes += $s.Status
    }
    Add-Case 'P16-01' 'Setup: the administrator, the staff user, the member, the associate pastor, the user without a right and the administrator of parish two sign in' '200 x6' ($codes -join ', ') (@($codes | Where-Object { $_ -ne 200 }).Count -eq 0)
    $admin = $tokens.admin; $staff = $tokens.staff
    #endregion

    #region P16-02 menu
    $menuText = { param($who) "$(if ($menus[$who] -contains 119) { '119' } else { '-' })" }
    $menuActual = "admin $(& $menuText 'admin'); staff $(& $menuText 'staff'); member $(& $menuText 'member'); assoc $(& $menuText 'assoc'); none $(& $menuText 'none')"
    Add-Case 'P16-02' 'Menu of SignIn: Store Inventory 119 for the Admin and the Staff user, for no other role' 'admin 119; staff 119; member -; assoc -; none -' $menuActual ($menuActual -eq 'admin 119; staff 119; member -; assoc -; none -')
    #endregion

    #region P16-03 rights
    $r = [ordered]@{}
    $r.noToken = (Invoke-Api $BaseUrl 'GET' 'StoreInventory' 'GetStockBalance' $null '' '?pageNumber=1&pageSize=5').Status
    foreach ($who in @('member', 'assoc', 'none')) { $r["${who}Balance"] = (Invoke-Api $BaseUrl 'GET' 'StoreInventory' 'GetStockBalance' $null $tokens[$who] '?pageNumber=1&pageSize=5').Status }
    $r.memberStockIn = (Send-Stock $tokens.member 'SaveStockIn' @{ itemId = 1; quantity = 1; sourceType = 1 }).Status
    $r.assocSummary = (Invoke-Api $BaseUrl 'GET' 'StoreInventory' 'GetStockSummary' $null $tokens.assoc).Status
    $r.staffBalance = (Invoke-Api $BaseUrl 'GET' 'StoreInventory' 'GetStockBalance' $null $staff '?pageNumber=1&pageSize=5').Status
    $r.adminSummary = (Invoke-Api $BaseUrl 'GET' 'StoreInventory' 'GetStockSummary' $null $admin).Status
    $rightsActual = ($r.GetEnumerator() | ForEach-Object { "$($_.Key) $($_.Value)" }) -join '; '
    $rightsExpected = 'noToken 401; memberBalance 403; assocBalance 403; noneBalance 403; memberStockIn 403; assocSummary 403; staffBalance 200; adminSummary 200'
    Add-Case 'P16-03' 'Rights: no token (401); the Member, the Associate Pastor and a role without the right (403 on a read and on a posting); the Staff user and the Admin read (200)' $rightsExpected $rightsActual ($rightsActual -eq $rightsExpected)
    #endregion

    #region P16-04 migration
    $catBooks = Add-Category $admin "Books $tag"
    $catSeasonal = Add-Category $admin "Seasonal $tag"
    $legacy = [int](Get-Scalar "INSERT INTO Parish.StoreItem (ParishId, CategoryId, Name, Quantity, PublishStatus, WasPublished, QuantityUpdatedAt) VALUES ($parishId, $catBooks, N'Legacy Rosary $tag', 7, 1, 0, SYSUTCDATETIME()); SELECT CAST(SCOPE_IDENTITY() AS int);")
    $before = Get-MovementCount $legacy
    $migrationScript = Join-Path $repo 'Source\Database\2.Script\578_Parish_StoreInventory.sql'
    for ($i = 0; $i -lt 2; $i++) { & sqlcmd -S $server -U $user -d $database -C -I -b -i $migrationScript | Out-Null; if ($LASTEXITCODE -ne 0) { throw 'Script 578 failed.' } }
    # Script 578 creates usp_StoreStock_Post, usp_StoreInventory_Manage, usp_StoreStock_PostBulk and fn_StoreToday again in their first version; the later scripts replace them (581 and 589 the posting, 584 and 589 the
    # inventory procedure; 584 also replaces the sale procedure, which 586 then fixes, and 586 to 598, 600 (online only) and 670 (MattMoney) the order, shop and payment procedures), so they are applied again in order and the later phases (and the other e2e scripts) keep running against the current procedures.
    foreach ($later in @('581_Parish_StoreStock_SaleReturn.sql', '584_Parish_StoreStock_Available.sql', '586_Parish_StoreOrders_SecurityFixes.sql', '587_Parish_StoreShop_ReceiptNumber.sql', '589_Parish_StoreStock_Delivery.sql', '590_Parish_StoreDelivery_Procedures.sql', '591_Parish_StoreDelivery_Shop.sql', '592_Parish_StoreDelivery_Order.sql', '593_Parish_StoreDelivery_ReviewFixes.sql', '594_Parish_StorePayment.sql', '595_Parish_StorePayment_Procedures.sql', '596_Parish_StorePayment_Order.sql', '597_Parish_StorePayment_HandOver.sql', '598_Parish_StorePayment_ReviewFixes.sql', '600_Parish_StorePayment_OnlineOnly.sql', '670_Parish_StorePaymentMattMoney.sql'))
    {
        & sqlcmd -S $server -U $user -d $database -C -I -b -i (Join-Path $repo "Source\Database\2.Script\$later") | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "Script $later failed." }
    }
    $migrated = Invoke-Sql "SELECT CONCAT(COUNT(*), '|', MAX(MovementType), '|', MAX(QuantityBefore), '|', MAX(QuantityAfter)) FROM Parish.StoreStockMovement WHERE ItemId = $legacy" | Where-Object { $_ } | Select-Object -First 1
    Add-Case 'P16-04' 'Migration: an item that had a quantity and no movement (inserted as the rows before the ledger) gets exactly one Opening movement 0 to 7 when script 578 runs, and a second run adds nothing' '0 before; 1|1|0|7' "$before before; $migrated" ($before -eq 0 -and $migrated -eq '1|1|0|7')
    #endregion

    #region P16-05 opening stock
    $rosary = Add-Item $admin $catBooks "Wooden Rosary $tag" 20 $null "R-$tag"
    $empty = Add-Item $admin $catBooks "Plain Cross $tag" 0
    $openRows = Invoke-Sql "SELECT CONCAT(MovementType, '|', QuantityChange, '|', QuantityBefore, '|', QuantityAfter) FROM Parish.StoreStockMovement WHERE ItemId = $rosary" | Where-Object { $_ }
    Add-Case 'P16-05' 'Opening stock: the quantity of the add form is posted as ONE Opening movement (type 1, +20, 0 to 20); an item added with 0 has no movement; the item quantity is the cached stock' '1|20|0|20; 0 movements for the empty item; quantity 20' "$openRows; $(Get-MovementCount $empty) movements for the empty item; quantity $(Get-Quantity $rosary)" ($openRows -eq '1|20|0|20' -and (Get-MovementCount $empty) -eq 0 -and (Get-Quantity $rosary) -eq 20)
    #endregion

    #region P16-06 stock in
    $key1 = New-Key
    $in1 = Send-Stock $admin 'SaveStockIn' @{ itemId = $rosary; quantity = 10; sourceType = 1; reference = "PO-$tag"; notes = 'Delivery'; idempotencyKey = $key1 }
    $in1Actual = "$($in1.Status) $($in1.Message) $($in1.Data.quantityBefore)>$($in1.Data.quantityAfter) replayed $($in1.Data.replayed)"
    $replay = Send-Stock $admin 'SaveStockIn' @{ itemId = $rosary; quantity = 10; sourceType = 1; reference = "PO-$tag"; idempotencyKey = $key1 }
    $replayActual = "$($replay.Status) same movement $($replay.Data.movementId -eq $in1.Data.movementId) replayed $($replay.Data.replayed) quantity $(Get-Quantity $rosary) movements $(Get-MovementCount $rosary)"
    Add-Case 'P16-06' 'Stock In: 10 received (201, "Stock Added Successfully.", 20 to 30, not a replay); the same submission key again answers the first movement (replayed) and posts nothing: still 30 and 2 movements' '201 Stock Added Successfully. 20>30 replayed False; 201 same movement True replayed True quantity 30 movements 2' "$in1Actual; $replayActual" ("$in1Actual; $replayActual" -eq '201 Stock Added Successfully. 20>30 replayed False; 201 same movement True replayed True quantity 30 movements 2')
    $dated = Send-Stock $admin 'SaveStockIn' @{ itemId = $empty; quantity = 3; sourceType = 2; idempotencyKey = (New-Key) }
    $day = (Get-Scalar "SELECT CONVERT(varchar(10), MovementDate, 23) FROM Parish.StoreStockMovement WHERE Id = $($dated.Data.movementId)")
    Add-Case 'P16-07' 'Parish-local day: a Stock In without a date takes the day of the diocese time zone (Pacific/Honolulu), not the UTC day' $today $day ($day -eq $today)
    #endregion

    #region P16-08 stock in refusals
    $r = [ordered]@{}
    $r.zero = (Send-Stock $admin 'SaveStockIn' @{ itemId = $rosary; quantity = 0; sourceType = 1 }).Status
    $r.noSource = (Send-Stock $admin 'SaveStockIn' @{ itemId = $rosary; quantity = 1; sourceType = 3 }).Status
    $r.badKey = (Send-Stock $admin 'SaveStockIn' @{ itemId = $rosary; quantity = 1; sourceType = 1; idempotencyKey = 'has space' }).Status
    $future = Send-Stock $admin 'SaveStockIn' @{ itemId = $rosary; quantity = 1; sourceType = 1; movementDate = '2999-01-01'; idempotencyKey = (New-Key) }
    $r.future = "$($future.Status) $($future.Message)"
    $old = Send-Stock $admin 'SaveStockIn' @{ itemId = $rosary; quantity = 1; sourceType = 1; movementDate = '2000-01-01'; idempotencyKey = (New-Key) }
    $r.old = $old.Status
    $over = Send-Stock $admin 'SaveStockIn' @{ itemId = $rosary; quantity = 99999; sourceType = 1; idempotencyKey = (New-Key) }
    $r.over = $over.Status
    $r.noItem = (Send-Stock $admin 'SaveStockIn' @{ itemId = 99999999; quantity = 1; sourceType = 1; idempotencyKey = (New-Key) }).Status
    $archivedItem = Add-Item $admin $catSeasonal "Old Missal $tag" 2
    Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemStatus' @{ ids = @($archivedItem); operation = 3 } $admin | Out-Null
    $r.archived = (Send-Stock $admin 'SaveStockIn' @{ itemId = $archivedItem; quantity = 1; sourceType = 1; idempotencyKey = (New-Key) }).Status
    $refActual = ($r.GetEnumerator() | ForEach-Object { "$($_.Key) $($_.Value)" }) -join '; '
    $refExpected = 'zero 400; noSource 400; badKey 400; future 422 The Date Cannot Be In The Future Or More Than Five Years Ago.; old 422; over 422; noItem 404; archived 409'
    Add-Case 'P16-08' 'Stock In refusals: a quantity of 0, an unknown source, a bad submission key (400, the validator); a future day, a day over five years old, a result above 99,999 (422); an unknown item (404); an archived item (409)' $refExpected $refActual ($refActual -eq $refExpected)
    #endregion

    #region P16-09 stock out
    $out5 = Send-Stock $admin 'SaveStockOut' @{ itemId = $rosary; quantity = 5; reasonCode = 4; reference = 'Parish picnic'; idempotencyKey = (New-Key) }
    $out2 = Send-Stock $admin 'SaveStockOut' @{ itemId = $rosary; quantity = 2; reasonCode = 1; idempotencyKey = (New-Key) }
    Add-Case 'P16-09' 'Stock Out: 5 given away (free distribution) and 2 damaged, "Stock Removed Successfully.", 30 to 25 to 23: the example of the document, 20 + 10 - 5 - 2 = 23' '201 25 | 201 23 | quantity 23' "$($out5.Status) $($out5.Data.quantityAfter) | $($out2.Status) $($out2.Data.quantityAfter) | quantity $(Get-Quantity $rosary)" ($out5.Status -eq 201 -and $out5.Data.quantityAfter -eq 25 -and $out2.Status -eq 201 -and $out2.Data.quantityAfter -eq 23 -and $out5.Message -eq 'Stock Removed Successfully.' -and (Get-Quantity $rosary) -eq 23)
    $tooMuch = Send-Stock $admin 'SaveStockOut' @{ itemId = $rosary; quantity = 24; reasonCode = 1; idempotencyKey = (New-Key) }
    $badReason = (Send-Stock $admin 'SaveStockOut' @{ itemId = $rosary; quantity = 1; reasonCode = 9 }).Status
    Add-Case 'P16-10' 'Stock Out refusals: more than the physical stock (422 "Quantity Cannot Exceed Physical Stock.", the quantity stays 23); an unknown reason code (400)' '422 Quantity Cannot Exceed Physical Stock. quantity 23; 400' "$($tooMuch.Status) $($tooMuch.Message) quantity $(Get-Quantity $rosary); $badReason" ("$($tooMuch.Status) $($tooMuch.Message) quantity $(Get-Quantity $rosary); $badReason" -eq '422 Quantity Cannot Exceed Physical Stock. quantity 23; 400')
    #endregion

    #region P16-11 adjustment
    $adj = Send-Stock $admin 'SaveAdjustment' @{ itemId = $rosary; countedQuantity = 20; reason = 'Annual count'; idempotencyKey = (New-Key) }
    $adjRow = Invoke-Sql "SELECT CONCAT(MovementType, '|', QuantityChange, '|', QuantityBefore, '|', QuantityAfter) FROM Parish.StoreStockMovement WHERE Id = $($adj.Data.movementId)" | Where-Object { $_ }
    $noReason = Send-Stock $admin 'SaveAdjustment' @{ itemId = $rosary; countedQuantity = 19 }
    $same = Send-Stock $admin 'SaveAdjustment' @{ itemId = $rosary; countedQuantity = 20; reason = 'Again'; idempotencyKey = (New-Key) }
    $adjActual = "$($adj.Status) $($adj.Message) $adjRow; no reason $($noReason.Status) $($noReason.Body.errors[0].message); same $($same.Status) $($same.Message) movement $($null -eq $same.Data.movementId)"
    Add-Case 'P16-11' 'Adjustment: a count of 20 against 23 stores the DIFFERENCE (type 4, -3, 23 to 20), not an overwrite; no reason is refused (400 "A Reason Is Required."); the quantity the item already has posts nothing (200 "The Quantity Is Already Correct.")' '201 Stock Adjusted Successfully. 4|-3|23|20; no reason 400 A Reason Is Required.; same 200 The Quantity Is Already Correct. movement True' $adjActual ($adjActual -eq '201 Stock Adjusted Successfully. 4|-3|23|20; no reason 400 A Reason Is Required.; same 200 The Quantity Is Already Correct. movement True')
    #endregion

    #region P16-12 reversal
    $rev = Send-Stock $admin 'ReverseMovement' @{ movementId = $out5.Data.movementId; reason = 'Entered by mistake'; idempotencyKey = (New-Key) }
    $revRow = Invoke-Sql "SELECT CONCAT(MovementType, '|', QuantityChange, '|', LinkedMovementId) FROM Parish.StoreStockMovement WHERE Id = $($rev.Data.movementId)" | Where-Object { $_ }
    $revAgain = Send-Stock $admin 'ReverseMovement' @{ movementId = $out5.Data.movementId; reason = 'Again'; idempotencyKey = (New-Key) }
    $revRev = Send-Stock $admin 'ReverseMovement' @{ movementId = $rev.Data.movementId; reason = 'Undo the undo'; idempotencyKey = (New-Key) }
    $revNone = (Send-Stock $admin 'ReverseMovement' @{ movementId = 999999999; reason = 'Nothing'; idempotencyKey = (New-Key) }).Status
    $revNoReason = (Send-Stock $admin 'ReverseMovement' @{ movementId = $in1.Data.movementId }).Status
    $revActual = "$($rev.Status) $($rev.Message) $revRow qty $(Get-Quantity $rosary); again $($revAgain.Status) $($revAgain.Message); of a reversal $($revRev.Status); unknown $revNone; no reason $revNoReason"
    Add-Case 'P16-12' 'Reversal: the stock out of 5 is undone (201, a type 5 movement of +5 linked to it, 20 to 25); the same movement again and a reversal of a reversal are refused (409 "This Movement Cannot Be Reversed."); an unknown movement 404; no reason 400' "201 Movement Reversed Successfully. 5|5|$($out5.Data.movementId) qty 25; again 409 This Movement Cannot Be Reversed.; of a reversal 409; unknown 404; no reason 400" $revActual ($revActual -eq "201 Movement Reversed Successfully. 5|5|$($out5.Data.movementId) qty 25; again 409 This Movement Cannot Be Reversed.; of a reversal 409; unknown 404; no reason 400")
    $lowItem = Add-Item $admin $catSeasonal "Votive Candle $tag" 3
    $inLow = Send-Stock $admin 'SaveStockIn' @{ itemId = $lowItem; quantity = 10; sourceType = 1; idempotencyKey = (New-Key) }
    Send-Stock $admin 'SaveStockOut' @{ itemId = $lowItem; quantity = 12; reasonCode = 3; idempotencyKey = (New-Key) } | Out-Null
    $revLow = Send-Stock $admin 'ReverseMovement' @{ movementId = $inLow.Data.movementId; reason = 'Wrong delivery'; idempotencyKey = (New-Key) }
    Add-Case 'P16-13' 'Reversal that would leave less than 0: undoing a delivery of 10 when only 1 is left is refused (422 "Quantity Cannot Exceed Physical Stock."), the quantity stays 1' '422 Quantity Cannot Exceed Physical Stock. quantity 1' "$($revLow.Status) $($revLow.Message) quantity $(Get-Quantity $lowItem)" ("$($revLow.Status) $($revLow.Message) quantity $(Get-Quantity $lowItem)" -eq '422 Quantity Cannot Exceed Physical Stock. quantity 1')
    #endregion

    #region P16-14 history
    $h = Invoke-Api $BaseUrl 'GET' 'StoreInventory' 'GetStockMovements' $null $admin "?itemId=$rosary&pageNumber=1&pageSize=3"
    $newestFirst = ($h.Data.items[0].id -gt $h.Data.items[1].id)
    $hType = Invoke-Api $BaseUrl 'GET' 'StoreInventory' 'GetStockMovements' $null $admin "?itemId=$rosary&movementType=3&pageNumber=1&pageSize=20"
    $hRev = Invoke-Api $BaseUrl 'GET' 'StoreInventory' 'GetStockMovements' $null $admin "?itemId=$rosary&movementType=5&pageNumber=1&pageSize=20"
    $hDate = Invoke-Api $BaseUrl 'GET' 'StoreInventory' 'GetStockMovements' $null $admin "?dateFrom=2001-01-01&dateTo=2001-12-31&pageNumber=1&pageSize=20"
    $hCategory = Invoke-Api $BaseUrl 'GET' 'StoreInventory' 'GetStockMovements' $null $admin "?categoryId=$catSeasonal&pageNumber=1&pageSize=50"
    $hSearch = Invoke-Api $BaseUrl 'GET' 'StoreInventory' 'GetStockMovements' $null $admin "?search=PO-$tag&pageNumber=1&pageSize=50"
    $hSort = Invoke-Api $BaseUrl 'GET' 'StoreInventory' 'GetStockMovements' $null $admin "?itemId=$rosary&sortBy=quantity&sortDescending=false&pageNumber=1&pageSize=20"
    $out5Row = @($hType.Data.items | Where-Object { $_.id -eq $out5.Data.movementId })[0]
    $hActual = "page of 3 of $($h.Data.totalCount), newest first $newestFirst; stock outs $($hType.Data.totalCount) (the 5 is reversed: $($out5Row.isReversed), can reverse: $($out5Row.canReverse)); reversals $($hRev.Data.totalCount); an old range $($hDate.Data.totalCount); seasonal $($hCategory.Data.totalCount); search by reference $($hSearch.Data.totalCount); sorted by change ascending starts at $($hSort.Data.items[0].quantityChange)"
    $hExpected = 'page of 3 of 6, newest first True; stock outs 2 (the 5 is reversed: True, can reverse: False); reversals 1; an old range 0; seasonal 4; search by reference 1; sorted by change ascending starts at -5'
    Add-Case 'P16-14' 'History: newest first with a total count (6 movements of the rosary: opening, in, out, out, adjustment, reversal, paged by 3); filters by type, a day range, a category and a search on the reference; sorted by quantity; a reversed row is flagged and cannot be reversed again' $hExpected $hActual ($hActual -eq $hExpected)
    #endregion

    #region P16-15 balance, cards, low stock, default level
    $save = Invoke-Api $BaseUrl 'POST' 'StoreSetting' 'SaveStoreSetting' @{ isEnabled = $true; storeName = "Store $tag"; showQuantity = $true; showPrices = $false; staleAfterDays = 30; defaultLowStock = 5; hours = @() } $admin
    $setting = Invoke-Api $BaseUrl 'GET' 'StoreSetting' 'GetStoreSetting' $null $admin
    $cross = Add-Item $admin $catBooks "Large Crucifix $tag" 4
    $own = Add-Item $admin $catBooks "Holy Bible $tag" 8 10
    $plain = Add-Item $admin $catBooks "Holy Card $tag" 9
    $bal = Invoke-Api $BaseUrl 'GET' 'StoreInventory' 'GetStockBalance' $null $admin "?categoryId=$catBooks&sortBy=name&pageNumber=1&pageSize=50"
    $level = @{}; foreach ($row in $bal.Data.items) { $level[$row.name] = "$($row.quantity)/$($row.lowStockLevel)/$($row.availabilityId)" }
    $lowBooks = Invoke-Api $BaseUrl 'GET' 'StoreInventory' 'GetLowStock' $null $admin "?categoryId=$catBooks&pageNumber=1&pageSize=50"
    $balLow = Invoke-Api $BaseUrl 'GET' 'StoreInventory' 'GetStockBalance' $null $admin "?categoryId=$catBooks&availabilityId=2&pageNumber=1&pageSize=50"
    $balOut = Invoke-Api $BaseUrl 'GET' 'StoreInventory' 'GetStockBalance' $null $admin "?availabilityId=3&pageNumber=1&pageSize=50"
    $summary = Invoke-Api $BaseUrl 'GET' 'StoreInventory' 'GetStockSummary' $null $admin
    $settingActual = "save $($save.Status), default level read back $($setting.Data.defaultLowStock)"
    Add-Case 'P16-15' 'The store default low stock level: saved as 5 and read back; an item with no level of its own uses it (Large Crucifix 4 and Plain Cross 3 are Low Stock with level 5), an item with its own level uses that (Holy Bible 8 with level 10 is Low Stock), the others are Available' 'save 200, default level read back 5' $settingActual ($settingActual -eq 'save 200, default level read back 5')
    $lvlActual = "$($level["Holy Bible $tag"]) $($level["Holy Card $tag"]) $($level["Large Crucifix $tag"]) $($level["Legacy Rosary $tag"]) $($level["Plain Cross $tag"]) | low books $(Join-Names $lowBooks.Data.items) | availability 2: $(Join-Names $balLow.Data.items) | out of stock $($balOut.Data.totalCount) | cards $($summary.Data.totalItems)/$($summary.Data.lowStockItems)/$($summary.Data.outOfStockItems)"
    $lvlExpected = "8/10/2 9/5/1 4/5/2 7/5/1 3/5/2 | low books Holy Bible $tag,Large Crucifix $tag,Plain Cross $tag | availability 2: Holy Bible $tag,Large Crucifix $tag,Plain Cross $tag | out of stock 0 | cards 7/4/0"
    Add-Case 'P16-16' 'Balance, low stock and the cards: quantity/level/availability per item (the archived missal is not listed), the low stock list holds the items at or below their level, the availability filter, and the cards count the items that are not archived (7), the low ones (4) and the empty (0)' $lvlExpected $lvlActual ($lvlActual -eq $lvlExpected)
    #endregion

    #region P16-17 movement report
    $report = Add-Item $admin $catBooks "Report Item $tag" 20
    Send-Stock $admin 'SaveStockIn' @{ itemId = $report; quantity = 10; sourceType = 1; idempotencyKey = (New-Key) } | Out-Null
    Send-Stock $admin 'SaveStockOut' @{ itemId = $report; quantity = 5; reasonCode = 4; idempotencyKey = (New-Key) } | Out-Null
    Send-Stock $admin 'SaveStockOut' @{ itemId = $report; quantity = 2; reasonCode = 1; idempotencyKey = (New-Key) } | Out-Null
    $rep = Invoke-Api $BaseUrl 'GET' 'StoreInventory' 'GetMovementReport' $null $admin "?itemId=$report&dateFrom=$today&dateTo=$today&pageNumber=1&pageSize=20"
    $row = $rep.Data.page.items[0]
    $repActual = "opening $($row.openingBalance), receipts $($row.receipts), issues $($row.issues), adjustments $($row.adjustments), reversals $($row.reversals), closing $($row.closingBalance); totals closing $($rep.Data.totals.closingBalance); item quantity $(Get-Quantity $report)"
    Add-Case 'P16-17' 'Movement report arithmetic (the document example: opening 20 + delivery 10 - 5 - 2 = 23): opening 0 (before the period), receipts 30, issues 7, closing 23, equal to the item quantity; the totals row agrees' 'opening 0, receipts 30, issues 7, adjustments 0, reversals 0, closing 23; totals closing 23; item quantity 23' $repActual ($repActual -eq 'opening 0, receipts 30, issues 7, adjustments 0, reversals 0, closing 23; totals closing 23; item quantity 23')
    $oldIn = Send-Stock $admin 'SaveStockIn' @{ itemId = $report; quantity = 4; sourceType = 2; movementDate = $tenDaysAgo; idempotencyKey = (New-Key) }
    $rep2 = Invoke-Api $BaseUrl 'GET' 'StoreInventory' 'GetMovementReport' $null $admin "?itemId=$report&dateFrom=$today&dateTo=$today&pageNumber=1&pageSize=20"
    $row2 = $rep2.Data.page.items[0]
    $rep3 = Invoke-Api $BaseUrl 'GET' 'StoreInventory' 'GetMovementReport' $null $admin "?itemId=$report&dateFrom=2998-01-01&dateTo=2998-12-31&pageNumber=1&pageSize=20"
    Add-Case 'P16-18' 'Back-dated stock: a Stock In dated ten days ago is in the OPENING balance of today (opening 4, closing 27); a period in the far future shows opening = closing = 27 and no receipts' 'opening 4 closing 27; future opening 27 receipts 0 closing 27' "opening $($row2.openingBalance) closing $($row2.closingBalance); future opening $($rep3.Data.page.items[0].openingBalance) receipts $($rep3.Data.page.items[0].receipts) closing $($rep3.Data.page.items[0].closingBalance)" ($row2.openingBalance -eq 4 -and $row2.closingBalance -eq 27 -and $rep3.Data.page.items[0].openingBalance -eq 27 -and $rep3.Data.page.items[0].receipts -eq 0)
    #endregion

    #region P16-19 bulk adjustment
    $b1 = Add-Item $admin $catSeasonal "Bulk One $tag" 10
    $b2 = Add-Item $admin $catSeasonal "Bulk Two $tag" 10
    $b3 = Add-Item $admin $catSeasonal "Bulk Three $tag" 10
    $bulkKey = New-Key
    $bulk = Send-Stock $admin 'SaveBulkAdjustment' @{ rows = @(@{ itemId = $b1; countedQuantity = 8 }, @{ itemId = $b2; countedQuantity = 12; reason = 'Shelf count' }, @{ itemId = $b3; countedQuantity = 10 }); reason = 'Quarterly count'; idempotencyKey = $bulkKey }
    $bulkRows = Invoke-Sql "SELECT CONCAT(ItemId, ':', MovementType, ':', QuantityChange, ':', Reason) FROM Parish.StoreStockMovement WHERE ItemId IN ($b1, $b2, $b3) AND MovementType = 4 ORDER BY ItemId" | Where-Object { $_ }
    $bulkReplay = Send-Stock $admin 'SaveBulkAdjustment' @{ rows = @(@{ itemId = $b1; countedQuantity = 8 }, @{ itemId = $b2; countedQuantity = 12; reason = 'Shelf count' }); reason = 'Quarterly count'; idempotencyKey = $bulkKey }
    $bulkNoReason = Send-Stock $admin 'SaveBulkAdjustment' @{ rows = @(@{ itemId = $b1; countedQuantity = 1 }) }
    $bulkNegative = Send-Stock $admin 'SaveBulkAdjustment' @{ rows = @(@{ itemId = $b1; countedQuantity = -1 }); reason = 'x' }
    $bulkActual = "$($bulk.Status) $($bulk.Message); rows $(@($bulkRows).Count): $(@($bulkRows) -join ' | '); replay $($bulkReplay.Status) $($bulkReplay.Message) movements still $(@(Invoke-Sql "SELECT 1 FROM Parish.StoreStockMovement WHERE ItemId IN ($b1, $b2, $b3) AND MovementType = 4").Count); no reason $($bulkNoReason.Status); negative $($bulkNegative.Status)"
    $bulkExpected = "200 2 Items Adjusted Successfully.; rows 2: ${b1}:4:-2:Quarterly count | ${b2}:4:2:Shelf count; replay 200 2 Items Adjusted Successfully. movements still 2; no reason 400; negative 400"
    Add-Case 'P16-19' 'Bulk adjustment: one Adjustment movement for each CHANGED item (the third had the count already), the row reason first then the reason of the batch, "2 Items Adjusted Successfully."; the same submission key again posts nothing; no reason and a negative count are refused (400)' $bulkExpected $bulkActual ($bulkActual -eq $bulkExpected)
    #endregion

    #region P16-20 the item procedure
    $q1 = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemQuantity' @{ id = $own; quantity = 14; reason = 'Counted' } $admin
    $q2 = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemQuantity' @{ id = $own; quantity = 14 } $admin
    $q3 = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemQuantity' @{ id = $own; quantity = -3; isAdjustment = $true; reason = 'Broken' } $admin
    $grid = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemQuantities' @{ rows = @(@{ itemId = $own; quantity = 30 }, @{ itemId = $plain; quantity = 12 }); reason = 'Grid count' } $admin
    $gridNoReason = (Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemQuantities' @{ rows = @(@{ itemId = $own; quantity = 31 }) } $admin).Status
    $ownItem = Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItem' $null $admin "?id=$own"
    $edit = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItem' @{ id = $own; rowVersion = $ownItem.Data.rowVersion; categoryId = $catBooks; name = "Holy Bible Large $tag"; quantity = 999; lowStockLevel = 10 } $admin
    $qtyAdj = Get-MovementCount $own 'AND MovementType = 4'
    $itemActual = "set $($q1.Status); no reason $($q2.Status); change $($q3.Status); grid $($grid.Status) $($grid.Message); grid no reason $gridNoReason; adjustments of the bible $qtyAdj; edit $($edit.Status) quantity stays $(Get-Quantity $own)"
    $itemExpected = 'set 200; no reason 400; change 200; grid 200 2 Items Updated successfully.; grid no reason 400; adjustments of the bible 3; edit 200 quantity stays 30'
    Add-Case 'P16-20' 'The item actions are now adjustments: a counted quantity and a change both post an Adjustment movement (reason required, 400 without one), the grid posts one per changed item, and the item edit ignores a quantity (999 sent, 30 stays)' $itemExpected $itemActual ($itemActual -eq $itemExpected)
    #endregion

    #region P16-21 immutability
    $target = [int]$out2.Data.movementId
    $updateError = try { Invoke-Sql "UPDATE Parish.StoreStockMovement SET Reason = N'changed' WHERE Id = $target"; 'no error' } catch { $_.Exception.Message }
    $deleteError = try { Invoke-Sql "DELETE FROM Parish.StoreStockMovement WHERE Id = $target"; 'no error' } catch { $_.Exception.Message }
    $unchanged = Get-Scalar "SELECT CONCAT(COUNT(*), '|', ISNULL(MAX(Reason), 'NULL')) FROM Parish.StoreStockMovement WHERE Id = $target"
    $immActual = "update refused $($updateError -match 'Cannot Be Changed Or Deleted'); delete refused $($deleteError -match 'Cannot Be Changed Or Deleted'); the row is still there unchanged $unchanged"
    Add-Case 'P16-21' 'Immutability: a direct UPDATE and a direct DELETE of a posted movement are refused by the trigger ("A Stock Movement Cannot Be Changed Or Deleted."), and the row is unchanged' 'update refused True; delete refused True; the row is still there unchanged 1|NULL' $immActual ($immActual -eq 'update refused True; delete refused True; the row is still there unchanged 1|NULL')
    #endregion

    #region P16-22 concurrency
    $last = Add-Item $admin $catSeasonal "Last Units $tag" 5
    $clients = @(); $tasks = @()
    foreach ($n in 1..2)
    {
        $client = New-Object System.Net.Http.HttpClient
        $client.DefaultRequestHeaders.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $admin)
        $json = (@{ itemId = $last; quantity = 3; reasonCode = 3; idempotencyKey = (New-Key) } | ConvertTo-Json -Compress)
        $clients += $client
        $tasks += $client.PostAsync("$BaseUrl/api/v1/StoreInventory/SaveStockOut", (New-Object System.Net.Http.StringContent($json, [Text.Encoding]::UTF8, 'application/json')))
    }
    foreach ($task in $tasks) { $task.Wait() }
    $statuses = @($tasks | ForEach-Object { [int]$_.Result.StatusCode } | Sort-Object)
    $clients | ForEach-Object { $_.Dispose() }
    Add-Case 'P16-22' 'Concurrency: two stock outs of 3 submitted at the same moment on 5 units: exactly one succeeds (201) and the other is refused (422), the quantity ends at 2, never negative' '201,422; quantity 2' "$($statuses -join ','); quantity $(Get-Quantity $last)" (($statuses -join ',') -eq '201,422' -and (Get-Quantity $last) -eq 2)
    #endregion

    #region P16-23 isolation
    $a = $tokens.admin2
    $r = [ordered]@{}
    $r.stockIn = (Send-Stock $a 'SaveStockIn' @{ itemId = $rosary; quantity = 1; sourceType = 1; idempotencyKey = (New-Key) }).Status
    $r.stockOut = (Send-Stock $a 'SaveStockOut' @{ itemId = $rosary; quantity = 1; reasonCode = 1; idempotencyKey = (New-Key) }).Status
    $r.adjust = (Send-Stock $a 'SaveAdjustment' @{ itemId = $rosary; countedQuantity = 1; reason = 'x'; idempotencyKey = (New-Key) }).Status
    $r.reverse = (Send-Stock $a 'ReverseMovement' @{ movementId = $in1.Data.movementId; reason = 'x'; idempotencyKey = (New-Key) }).Status
    $bulkOther = Send-Stock $a 'SaveBulkAdjustment' @{ rows = @(@{ itemId = $rosary; countedQuantity = 1 }); reason = 'x'; idempotencyKey = (New-Key) }
    $r.bulk = "$($bulkOther.Status) $($bulkOther.Message)"
    $r.balance = (Invoke-Api $BaseUrl 'GET' 'StoreInventory' 'GetStockBalance' $null $a '?pageNumber=1&pageSize=20').Data.totalCount
    $r.history = (Invoke-Api $BaseUrl 'GET' 'StoreInventory' 'GetStockMovements' $null $a '?pageNumber=1&pageSize=20').Data.totalCount
    $r.options = @((Invoke-Api $BaseUrl 'GET' 'StoreInventory' 'GetStockItemOptions' $null $a "?itemId=$rosary").Data).Count
    $isoActual = ($r.GetEnumerator() | ForEach-Object { "$($_.Key) $($_.Value)" }) -join '; '
    $isoExpected = 'stockIn 404; stockOut 404; adjust 404; reverse 404; bulk 422 No Item Needed An Adjustment.; balance 0; history 0; options 0'
    Add-Case 'P16-23' "Isolation: parish two's administrator cannot post to, count or reverse a movement of parish one (404; a bulk row of another parish is left out), and sees an empty balance, history and options" $isoExpected $isoActual ($isoActual -eq $isoExpected -and (Get-Quantity $rosary) -eq 25)
    #endregion

    #region P16-24 options
    $o1 = Invoke-Api $BaseUrl 'GET' 'StoreInventory' 'GetStockItemOptions' $null $admin '?search=Bulk'
    $o2 = Invoke-Api $BaseUrl 'GET' 'StoreInventory' 'GetStockItemOptions' $null $admin "?search=zzzz-nothing&itemId=$rosary"
    $o3 = Invoke-Api $BaseUrl 'GET' 'StoreInventory' 'GetStockItemOptions' $null $admin ''
    Add-Case 'P16-24' 'Item options: a search finds the three Bulk items; an unmatched search still returns the item of the open form; with no search at most 50 are returned and the archived missal is not among them' '3; 1 (the item of the form); <=50 and no missal' "$(@($o1.Data).Count); $(@($o2.Data).Count) ($((@($o2.Data) | ForEach-Object { $_.id }) -join ',') = rosary $rosary); $(@($o3.Data).Count) and missal $(@($o3.Data | Where-Object { $_.id -eq $archivedItem }).Count)" ((@($o1.Data).Count -eq 3) -and (@($o2.Data).Count -eq 1) -and ($o2.Data[0].id -eq $rosary) -and (@($o3.Data).Count -le 50) -and (@($o3.Data | Where-Object { $_.id -eq $archivedItem }).Count -eq 0))
    #endregion

    #region P16-25 print and export
    $r = [ordered]@{}
    $p1 = Invoke-Api $BaseUrl 'GET' 'StoreInventory' 'PrintStockBalance' $null $admin "?categoryId=$catBooks"
    $r.printBalance = "$($p1.Status) rows $(@($p1.Data.rows).Count)"
    $p2 = Invoke-Api $BaseUrl 'GET' 'StoreInventory' 'PrintStockMovements' $null $admin "?itemId=$rosary"
    $r.printMovements = "$($p2.Status) rows $(@($p2.Data.rows).Count)"
    $p3 = Invoke-Api $BaseUrl 'GET' 'StoreInventory' 'PrintLowStock' $null $admin "?categoryId=$catBooks"
    $r.printLow = "$($p3.Status) rows $(@($p3.Data.rows).Count)"
    foreach ($action in @('ExportStockBalance', 'ExportStockMovements', 'ExportLowStock'))
    {
        $d = Invoke-Download $BaseUrl 'StoreInventory' $action '' $admin
        $r[$action] = "$($d.Status) $(if ($d.Bytes.Length -gt 1) { [Text.Encoding]::ASCII.GetString($d.Bytes[0..1]) }) $(if ($d.Type -like '*spreadsheetml*') { 'xlsx' } else { $d.Type })"
    }
    $r.memberExport = (Invoke-Download $BaseUrl 'StoreInventory' 'ExportStockBalance' '' $tokens.member).Status
    $r.memberPrint = (Invoke-Api $BaseUrl 'GET' 'StoreInventory' 'PrintStockBalance' $null $tokens.member).Status
    $printActual = ($r.GetEnumerator() | ForEach-Object { "$($_.Key) $($_.Value)" }) -join '; '
    $printOk = ($p1.Status -eq 200 -and @($p1.Data.rows).Count -ge 5 -and $p2.Status -eq 200 -and @($p2.Data.rows).Count -eq 6 -and $p3.Status -eq 200 -and @($p3.Data.rows).Count -eq 2 -and $r.ExportStockBalance -eq '200 PK xlsx' -and $r.ExportStockMovements -eq '200 PK xlsx' -and $r.ExportLowStock -eq '200 PK xlsx' -and $r.memberExport -eq 403 -and $r.memberPrint -eq 403)
    Add-Case 'P16-25' 'Print and export of the balance, the history and the low stock list: the print answers the rows (6 movements of the rosary, 2 low books after the Bible was counted up), each export is an .xlsx (PK); the Member gets 403 for both' 'printBalance 200 rows >=5; printMovements 200 rows 6; printLow 200 rows 2; three xlsx; member 403, 403' $printActual $printOk
    #endregion

    #region P16-26 messages
    $bad = @($messages | Where-Object { $_ -and ($_ -cnotmatch '^[A-Z0-9]' -or -not $_.EndsWith('.')) } | Select-Object -Unique)
    Add-Case 'P16-26' "Messages: every message the API wrote for a posting ($($messages.Count) seen) starts with a capital letter and ends with a period (the shared texts are sentence case, the Parish texts Title Case)" '0 messages that are not' "$($bad.Count) $($bad -join ' | ')" ($bad.Count -eq 0)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
EXEC sys.sp_set_session_context @key = N'StoreLedgerPurge', @value = 1;
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DECLARE @Parishes TABLE (Id int PRIMARY KEY); INSERT INTO @Parishes SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM Parish.StoreStockMovement WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreItemLog WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE i FROM Parish.StoreItemImage AS i INNER JOIN Parish.StoreItem AS s ON s.Id = i.ItemId WHERE s.ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreItem WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreCategory WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreHour WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.StoreSetting WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.ModuleRight WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM dbo.Role WHERE Name LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.StoreCategory WHERE Name LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.StoreItem WHERE Name LIKE N'%$tag')
     + (SELECT COUNT(*) FROM Parish.StoreStockMovement WHERE Reference LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.StoreSetting WHERE StoreName LIKE N'%$tag') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    $ledger = Get-Scalar 'SELECT COUNT(*) FROM Parish.StoreStockMovement'
    Add-Case 'P16-99' 'Cleanup: the test diocese, parishes, role, accounts, categories, items, movements, history and settings are removed; the ledger of the other parishes is untouched' '0 rows left; the ledger holds only rows that were there before' "$left rows left; $ledger movements in the ledger" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-List Id, Status, Case, Expected, Actual | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
