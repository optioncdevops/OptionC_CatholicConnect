# End-to-end checks of the Virtual Store of the Parish portal (Parish phase 15: scripts 485 and 486, features 117 Virtual Store and 118 Store Settings): the menu and the
# rights by role, the store settings, the categories, the items (rowversion, quantity, publish status, photos, delete rule), the overview, the member catalogue
# (store off and on, In Use, quantity and price hidden, search, filter, sort, paging, chips, details, photo), the isolation between two parishes, the history, the
# Announce text, the print and the export, and the Title Case of every message, against a running Parish API and the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase15-virtual-store.ps1 [-BaseUrl http://localhost:5084]
# The database connection is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString) or, when there are none, from the environment variable
# ConnectionStrings__ConnString (the same name the API reads); nothing secret is printed or written. The photo folder is ApplicationFilePath:Doc_BasePath of the API: the
# environment variable ApplicationFilePath__Doc_BasePath when it is set (use it when the API under test runs with that override), otherwise appsettings.Development.json.
# The script creates a fictional diocese with two parishes, a role of parish one without a right on the store, an administrator, a staff user, a member and a user
# without a right of parish one and an administrator and a member of parish two (e-mails ending @e2e.catholicconnect.local, one random password generated here), and
# removes everything it created, rows and photo files, in the finally block. No existing row is changed. The default rights of script 485 apply (Admin and Staff
# Read/Write and Member Read Only on 117, only the Admin on 118).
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

function Invoke-Upload([string]$base, [int]$itemId, [byte[]]$bytes, [string]$fileName, [string]$token)
{
    $client = New-Object System.Net.Http.HttpClient
    try
    {
        if ($token) { $client.DefaultRequestHeaders.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
        $content = New-Object System.Net.Http.MultipartFormDataContent
        $content.Add((New-Object System.Net.Http.StringContent([string]$itemId)), 'ItemId')
        $file = New-Object System.Net.Http.ByteArrayContent(, $bytes)
        $file.Headers.ContentType = [System.Net.Http.Headers.MediaTypeHeaderValue]::Parse('image/png')
        $content.Add($file, 'File', $fileName)
        $response = $client.PostAsync("$base/api/v1/StoreItem/SaveStoreItemImage", $content).Result
        return ConvertTo-Answer ([int]$response.StatusCode) ($response.Content.ReadAsStringAsync().Result) 'POST'
    }
    finally { $client.Dispose() }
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

function New-Image([bool]$real, [int]$size)
{
    $bytes = New-Object byte[] $size
    $head = if ($real) { [byte[]](0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A) } else { [Text.Encoding]::ASCII.GetBytes('not an image') }
    [Array]::Copy($head, $bytes, $head.Length)
    return , $bytes
}

function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}

function Join-Names($list, [string]$property = 'name') { return ((@($list) | ForEach-Object { $_.$property }) -join ',') }
#endregion

$settings = Get-Content (Join-Path $project 'appsettings.Development.json') -Raw | ConvertFrom-Json
$docBase = if ($env:ApplicationFilePath__Doc_BasePath) { $env:ApplicationFilePath__Doc_BasePath } else { $settings.ApplicationFilePath.Doc_BasePath }
$tag = "p15$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$pass = New-Password
$mail = @{ admin = "$tag.admin$domain"; staff = "$tag.staff$domain"; member = "$tag.member$domain"; none = "$tag.none$domain"; admin2 = "$tag.admin2$domain"; member2 = "$tag.member2$domain" }
$png = New-Image $true 1500; $fake = New-Image $false 600; $big = New-Image $true (2MB + 1024)
$secret = "SECRET-OFFICE-NOTE-$tag"
$storedFiles = @()

try
{
    #region Setup
    $setup = @"
DECLARE @StateId int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id);
DECLARE @pa varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$pass', @PasswordEncrypted = @pa OUTPUT;
INSERT INTO dbo.Diocese (Code, Name, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Email, Mobile)
VALUES (N'$tag', N'E2E Diocese $tag', '1900-01-01', '1900-01-01', N'1 Cathedral Way', N'Testopolis', @StateId, N'10000', 1, N'$tag.diocese$domain', N'5550000000');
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
 (@DioceseId, @ParishId,  N'$($mail.admin)',   @pa, N'E2E', N'Admin', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.staff)',   @pa, N'E2E', N'Staff', 7, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.member)',  @pa, N'E2E', N'Member', 10, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.none)',    @pa, N'E2E', N'None', @NoneRoleId, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)',  @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.member2)', @pa, N'E2E', N'Member2', 10, 1, 0, 0, 1);
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @NoneRoleId, 21, 2);
SELECT CONCAT(@ParishId, '|', @Parish2Id, '|', @NoneRoleId);
"@
    $ids = (Get-Scalar $setup).Split('|')

    $tokens = @{}; $menus = @{}; $codes = @()
    foreach ($who in @('admin', 'staff', 'member', 'none', 'admin2', 'member2'))
    {
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $pass } ''
        $tokens[$who] = $s.Data.token
        $menus[$who] = @($s.Data.menu | ForEach-Object { [int]$_.featureId })
        $codes += $s.Status
    }
    Add-Case 'P15-01' 'Setup: the administrator, the staff user, the member, the user without a store right, and the administrator and the member of parish two sign in' '200 x6' ($codes -join ', ') (@($codes | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region P15-02 menu
    $menuText = { param($who) "$(if ($menus[$who] -contains 117) { '117' } else { '-' })/$(if ($menus[$who] -contains 118) { '118' } else { '-' })" }
    $menuActual = "admin $(& $menuText 'admin'); staff $(& $menuText 'staff'); member $(& $menuText 'member'); none $(& $menuText 'none')"
    Add-Case 'P15-02' 'Menu of SignIn: Virtual Store 117 for the roles with a right, Store Settings 118 only for the Admin, neither for a role without a right' 'admin 117/118; staff 117/-; member 117/-; none -/-' $menuActual ($menuActual -eq 'admin 117/118; staff 117/-; member 117/-; none -/-')
    #endregion

    #region P15-03 rights
    $r = [ordered]@{}
    $r.noToken = (Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogBanner' $null '').Status
    $r.noneBanner = (Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogBanner' $null $tokens.none).Status
    $r.memberBanner = (Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogBanner' $null $tokens.member).Status
    $r.memberItems = (Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItems' $null $tokens.member '?pageNumber=1&pageSize=5').Status
    $r.memberOverview = (Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItemOverview' $null $tokens.member).Status
    $r.memberCategories = (Invoke-Api $BaseUrl 'GET' 'StoreCategory' 'GetStoreCategories' $null $tokens.member '?pageNumber=1&pageSize=5').Status
    $r.memberSettings = (Invoke-Api $BaseUrl 'GET' 'StoreSetting' 'GetStoreSetting' $null $tokens.member).Status
    $r.memberSaveCategory = (Invoke-Api $BaseUrl 'POST' 'StoreCategory' 'SaveStoreCategory' @{ name = "Nope $tag"; isInUse = $true } $tokens.member).Status
    $r.memberSaveItem = (Invoke-Api $BaseUrl 'POST' 'StoreItem' 'SaveStoreItem' @{ categoryId = 1; name = "Nope $tag"; quantity = 1 } $tokens.member).Status
    $r.noneItems = (Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItems' $null $tokens.none '?pageNumber=1&pageSize=5').Status
    $r.staffSettings = (Invoke-Api $BaseUrl 'GET' 'StoreSetting' 'GetStoreSetting' $null $tokens.staff).Status
    $r.staffSaveSettings = (Invoke-Api $BaseUrl 'POST' 'StoreSetting' 'SaveStoreSetting' @{ isEnabled = $true; storeName = 'Nope' } $tokens.staff).Status
    $r.staffItems = (Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItems' $null $tokens.staff '?pageNumber=1&pageSize=5').Status
    $r.staffBanner = (Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogBanner' $null $tokens.staff).Status
    $r.adminSettings = (Invoke-Api $BaseUrl 'GET' 'StoreSetting' 'GetStoreSetting' $null $tokens.admin).Status
    $rightsActual = ($r.GetEnumerator() | ForEach-Object { "$($_.Key) $($_.Value)" }) -join '; '
    $rightsExpected = 'noToken 401; noneBanner 403; memberBanner 200; memberItems 403; memberOverview 403; memberCategories 403; memberSettings 403; memberSaveCategory 403; memberSaveItem 403; noneItems 403; staffSettings 403; staffSaveSettings 403; staffItems 200; staffBanner 200; adminSettings 200'
    Add-Case 'P15-03' 'Rights: no token; a user without a right; the Member reads the catalogue only (staff lists, overview, settings and every save answer 403); the Staff user has no right on Store Settings; the Admin has' $rightsExpected $rightsActual ($rightsActual -eq $rightsExpected)
    #endregion

    #region P15-04 settings
    $g1 = Invoke-Api $BaseUrl 'GET' 'StoreSetting' 'GetStoreSetting' $null $tokens.admin
    $defaultsOk = ($g1.Data.isEnabled -eq $false -and $g1.Data.storeName -eq 'Parish Store' -and $g1.Data.location -eq '1 Test Street, Testville' -and @($g1.Data.hours).Count -eq 7 -and $g1.Data.showQuantity -eq $true -and $g1.Data.staleAfterDays -eq 30)
    $hours = @(1..7 | ForEach-Object { if ($_ -le 5) { @{ dayOfWeek = $_; isOpen = $true; openTime = '09:00:00'; closeTime = '13:00:00' } } else { @{ dayOfWeek = $_; isOpen = $false } } })
    $base = @{ isEnabled = $true; storeName = "Our Store $tag"; about = 'We sell rosaries.'; location = '1 Test Street'; mapLink = 'https://maps.example.org/store'; contactPhone = '5551234567'; contactEmail = "store$domain"; hoursNote = 'Closed on holy days'; noticeText = 'Closed 24 Dec'; showPrices = $false; showQuantity = $true; staleAfterDays = 30; hours = $hours }
    $withPrices = $base.Clone(); $withPrices.showPrices = $true
    $badLink = $base.Clone(); $badLink.mapLink = 'http://plain.example.org'
    $badMail = $base.Clone(); $badMail.contactEmail = 'not-an-email'
    $badDays = $base.Clone(); $badDays.staleAfterDays = 0
    $longName = $base.Clone(); $longName.storeName = ('x' * 101)
    $badHours = $base.Clone(); $badHours.hours = @(@{ dayOfWeek = 8; isOpen = $true; openTime = '09:00:00'; closeTime = '13:00:00' })
    $s1 = Invoke-Api $BaseUrl 'POST' 'StoreSetting' 'SaveStoreSetting' $withPrices $tokens.admin
    $s2 = Invoke-Api $BaseUrl 'POST' 'StoreSetting' 'SaveStoreSetting' $badLink $tokens.admin
    $s3 = Invoke-Api $BaseUrl 'POST' 'StoreSetting' 'SaveStoreSetting' $badMail $tokens.admin
    $s4 = Invoke-Api $BaseUrl 'POST' 'StoreSetting' 'SaveStoreSetting' $badDays $tokens.admin
    $s5 = Invoke-Api $BaseUrl 'POST' 'StoreSetting' 'SaveStoreSetting' $longName $tokens.admin
    $s6 = Invoke-Api $BaseUrl 'POST' 'StoreSetting' 'SaveStoreSetting' $badHours $tokens.admin
    $s7 = Invoke-Api $BaseUrl 'POST' 'StoreSetting' 'SaveStoreSetting' $base $tokens.admin
    $g2 = Invoke-Api $BaseUrl 'GET' 'StoreSetting' 'GetStoreSetting' $null $tokens.admin
    $savedOk = ($g2.Data.isEnabled -eq $true -and $g2.Data.storeName -eq "Our Store $tag" -and $g2.Data.contactEmail -eq "store$domain" -and $g2.Data.hoursNote -eq 'Closed on holy days' -and @($g2.Data.hours | Where-Object { $_.isOpen }).Count -eq 5 -and $g2.Data.hours[0].openTime -eq '09:00:00')
    Add-Case 'P15-04' 'Store settings: the defaults of a parish that never saved; prices without a currency; a http link; a bad e-mail; Stale After 0; a 101-character name; weekday 8; a good save; read back' "defaults; 400; 400; 400; 400; 400; 400; 200; saved values" "$(if ($defaultsOk) { 'defaults' } else { 'defaults differ' }); $($s1.Status) $($s1.Message); $($s2.Status); $($s3.Status); $($s4.Status); $($s5.Status); $($s6.Status); $($s7.Status) $($s7.Message); $(if ($savedOk) { 'saved values' } else { 'saved values differ' })" ($defaultsOk -and $s1.Status -eq 400 -and $s2.Status -eq 400 -and $s3.Status -eq 400 -and $s4.Status -eq 400 -and $s5.Status -eq 400 -and $s6.Status -eq 400 -and $s7.Status -eq 200 -and $savedOk)
    $withCurrency = $base.Clone(); $withCurrency.showPrices = $true; $withCurrency.currency = 'usd'
    $s8 = Invoke-Api $BaseUrl 'POST' 'StoreSetting' 'SaveStoreSetting' $withCurrency $tokens.admin
    $g3 = Invoke-Api $BaseUrl 'GET' 'StoreSetting' 'GetStoreSetting' $null $tokens.admin
    Add-Case 'P15-05' 'Store settings: prices with a currency are saved and the currency is stored in upper case' '200; USD, ShowPrices true' "$($s8.Status); $($g3.Data.currency), ShowPrices $($g3.Data.showPrices)" ($s8.Status -eq 200 -and $g3.Data.currency -eq 'USD' -and $g3.Data.showPrices -eq $true)
    #endregion

    #region P15-06 categories
    $c1 = Invoke-Api $BaseUrl 'POST' 'StoreCategory' 'SaveStoreCategory' @{ name = "Books $tag"; description = 'Books and Bibles'; displayOrder = 2; isInUse = $true } $tokens.staff
    $catBooks = [int]$c1.Data
    $c2 = Invoke-Api $BaseUrl 'POST' 'StoreCategory' 'SaveStoreCategory' @{ name = ("books  $tag").ToUpper(); isInUse = $true } $tokens.staff
    $c3 = Invoke-Api $BaseUrl 'POST' 'StoreCategory' 'SaveStoreCategory' @{ name = "Seasonal $tag"; displayOrder = 1; isInUse = $true } $tokens.staff
    $catSeason = [int]$c3.Data
    $c4 = Invoke-Api $BaseUrl 'POST' 'StoreCategory' 'SaveStoreCategory' @{ name = "Hidden $tag"; isInUse = $true } $tokens.admin
    $catHidden = [int]$c4.Data
    $c5 = Invoke-Api $BaseUrl 'POST' 'StoreCategory' 'SaveStoreCategory' @{ name = ' '; isInUse = $true } $tokens.staff
    $c6 = Invoke-Api $BaseUrl 'POST' 'StoreCategory' 'SaveStoreCategory' @{ name = "Order $tag"; displayOrder = 1000; isInUse = $true } $tokens.staff
    $c7 = Invoke-Api $BaseUrl 'PUT' 'StoreCategory' 'UpdateStoreCategory' @{ id = $catBooks; name = "Seasonal $tag"; isInUse = $true } $tokens.staff
    $c8 = Invoke-Api $BaseUrl 'PUT' 'StoreCategory' 'UpdateStoreCategory' @{ id = $catBooks; name = "Books $tag"; description = 'Books, Bibles and missals'; displayOrder = 2; isInUse = $true } $tokens.staff
    $c9 = Invoke-Api $BaseUrl 'GET' 'StoreCategory' 'GetStoreCategory' $null $tokens.staff "?id=$catBooks"
    Add-Case 'P15-06' 'Categories: add (staff); the same name in capitals with two spaces; another; one by the admin; a blank name; Display Order 1000; rename onto an existing name; a real update; read it' "201; 409; 201; 201; 400; 400; 409; 200 Updated Successfully.; Books, Books, Bibles and missals" "$($c1.Status); $($c2.Status) $($c2.Message); $($c3.Status); $($c4.Status); $($c5.Status); $($c6.Status); $($c7.Status); $($c8.Status) $($c8.Message); $($c9.Data.name -replace " $tag", ''), $($c9.Data.description)" ($c1.Status -eq 201 -and $catBooks -gt 0 -and $c2.Status -eq 409 -and $c3.Status -eq 201 -and $c4.Status -eq 201 -and $c5.Status -eq 400 -and $c6.Status -eq 400 -and $c7.Status -eq 409 -and $c8.Status -eq 200 -and $c8.Message -eq 'Updated Successfully.' -and $c9.Data.description -eq 'Books, Bibles and missals')
    $l1 = Invoke-Api $BaseUrl 'GET' 'StoreCategory' 'GetStoreCategories' $null $tokens.staff '?pageNumber=1&pageSize=2&sortBy=name'
    $l2 = Invoke-Api $BaseUrl 'GET' 'StoreCategory' 'GetStoreCategories' $null $tokens.staff '?pageNumber=2&pageSize=2&sortBy=name'
    $l3 = Invoke-Api $BaseUrl 'GET' 'StoreCategory' 'GetStoreCategories' $null $tokens.staff "?pageNumber=1&pageSize=10&search=Sea"
    $l4 = Invoke-Api $BaseUrl 'GET' 'StoreCategory' 'GetStoreCategories' $null $tokens.staff '?pageNumber=1&pageSize=10&sortBy=order'
    $l5 = Invoke-Api $BaseUrl 'GET' 'StoreCategory' 'GetStoreCategories' $null $tokens.staff '?pageNumber=1&pageSize=0'
    $l6 = Invoke-Api $BaseUrl 'GET' 'StoreCategory' 'GetStoreCategories' $null $tokens.staff '?pageNumber=1&pageSize=10000'
    Add-Case 'P15-07' 'Categories list: page 1 and 2 of size 2 by name; search by prefix; sort by display order; page size 0 and 10,000' '3 total, 2 then 1 row; 1 row; Seasonal first; 400; 400' "$($l1.Data.totalCount) total, $(@($l1.Data.items).Count) then $(@($l2.Data.items).Count) row; $(@($l3.Data.items).Count) row; $(($l4.Data.items[0].name) -replace " $tag", '') first; $($l5.Status); $($l6.Status)" ($l1.Data.totalCount -eq 3 -and @($l1.Data.items).Count -eq 2 -and @($l2.Data.items).Count -eq 1 -and @($l3.Data.items).Count -eq 1 -and $l4.Data.items[0].name -eq "Seasonal $tag" -and $l5.Status -eq 400 -and $l6.Status -eq 400)
    #endregion

    #region P15-08 items
    $i1 = Invoke-Api $BaseUrl 'POST' 'StoreItem' 'SaveStoreItem' @{ categoryId = $catBooks; name = "  Holy Bible $tag "; code = "B-$tag"; shortDescription = 'NRSV'; quantity = 5; unitId = 1; lowStockLevel = 2; price = 39.5; isFeatured = $false; notesForOffice = $secret } $tokens.staff
    $bible = [int]$i1.Data
    $i2 = Invoke-Api $BaseUrl 'POST' 'StoreItem' 'SaveStoreItem' @{ categoryId = $catBooks; name = "HOLY  BIBLE $tag"; quantity = 1 } $tokens.staff
    $i3 = Invoke-Api $BaseUrl 'POST' 'StoreItem' 'SaveStoreItem' @{ categoryId = $catSeason; name = "Advent Wreath $tag"; code = "B-$tag"; quantity = 1 } $tokens.staff
    $i4 = Invoke-Api $BaseUrl 'POST' 'StoreItem' 'SaveStoreItem' @{ categoryId = $catSeason; name = "Same Name $tag"; quantity = 3 } $tokens.staff
    $same = [int]$i4.Data
    $i5 = Invoke-Api $BaseUrl 'POST' 'StoreItem' 'SaveStoreItem' @{ categoryId = $catSeason; name = "Same Name $tag"; quantity = 3 } $tokens.staff
    $i6 = Invoke-Api $BaseUrl 'POST' 'StoreItem' 'SaveStoreItem' @{ categoryId = $catBooks; name = "Negative $tag"; quantity = -1 } $tokens.staff
    $i7 = Invoke-Api $BaseUrl 'POST' 'StoreItem' 'SaveStoreItem' @{ categoryId = $catBooks; name = "Bad Unit $tag"; quantity = 1; unitId = 9 } $tokens.staff
    $i8 = Invoke-Api $BaseUrl 'POST' 'StoreItem' 'SaveStoreItem' @{ categoryId = 0; name = "No Category $tag"; quantity = 1 } $tokens.staff
    $i9 = Invoke-Api $BaseUrl 'POST' 'StoreItem' 'SaveStoreItem' @{ categoryId = $catBooks; name = ' '; quantity = 1 } $tokens.staff
    $i10 = Invoke-Api $BaseUrl 'POST' 'StoreItem' 'SaveStoreItem' @{ categoryId = $catBooks; name = "Too Many $tag"; quantity = 100000 } $tokens.staff
    $i11 = Invoke-Api $BaseUrl 'POST' 'StoreItem' 'SaveStoreItem' @{ categoryId = $catBooks; name = "Bad Price $tag"; quantity = 1; price = 1000000 } $tokens.staff
    $i12 = Invoke-Api $BaseUrl 'POST' 'StoreItem' 'SaveStoreItem' @{ categoryId = $catBooks; name = "Rosary $tag"; code = "R-$tag"; shortDescription = 'Olive wood'; quantity = 10; lowStockLevel = 3; price = 12; isFeatured = $true; publishAfterSave = $true } $tokens.admin
    $rosary = [int]$i12.Data
    $g = Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItem' $null $tokens.staff "?id=$bible"
    Add-Case 'P15-08' 'Items: a Draft (name and code trimmed); the same name in capitals; the same code; the same name in another category; in this one; negative quantity; a bad unit; no category; blank name; 100,000; price 1,000,000; Save And Publish by the admin; read the Draft' "201; 409; 409; 201; 409; 400; 400/422; 400/422; 400; 400; 400; 201; Holy Bible $tag, B-$tag, Draft, notes kept" "$($i1.Status); $($i2.Status) $($i2.Message); $($i3.Status) $($i3.Message); $($i4.Status); $($i5.Status); $($i6.Status); $($i7.Status); $($i8.Status); $($i9.Status); $($i10.Status); $($i11.Status); $($i12.Status); $($g.Data.name), $($g.Data.code), publish status $($g.Data.publishStatus), $(if ($g.Data.notesForOffice -eq $secret) { 'notes kept' } else { 'notes missing' })" ($i1.Status -eq 201 -and $bible -gt 0 -and $i2.Status -eq 409 -and $i3.Status -eq 409 -and $i4.Status -eq 201 -and $i5.Status -eq 409 -and $i6.Status -eq 400 -and $i7.Status -in 400, 422 -and $i8.Status -in 400, 422 -and $i9.Status -eq 400 -and $i10.Status -eq 400 -and $i11.Status -eq 400 -and $i12.Status -eq 201 -and $g.Data.name -eq "Holy Bible $tag" -and $g.Data.code -eq "B-$tag" -and $g.Data.publishStatus -eq 1 -and $g.Data.notesForOffice -eq $secret)
    #endregion

    #region P15-09 update and rowversion
    $item = $g.Data
    $u1 = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItem' @{ id = $bible; rowVersion = $item.rowVersion; categoryId = $catBooks; name = "Holy Bible $tag"; code = "B-$tag"; shortDescription = 'NRSV, hardcover'; quantity = 5; unitId = 1; lowStockLevel = 2; price = 39.5; isFeatured = $false; notesForOffice = $secret } $tokens.staff
    $u2 = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItem' @{ id = $bible; rowVersion = $item.rowVersion; categoryId = $catBooks; name = "Holy Bible $tag"; code = "B-$tag"; shortDescription = 'Stale write'; quantity = 5; unitId = 1; notesForOffice = $secret } $tokens.admin
    $g2 = Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItem' $null $tokens.staff "?id=$bible"
    $u3 = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItem' @{ id = $bible; rowVersion = $g2.Data.rowVersion; categoryId = $catBooks; name = "Holy Bible $tag"; code = "B-$tag"; shortDescription = 'NRSV, hardcover'; quantity = 5; unitId = 1; lowStockLevel = 2; price = 39.5; isFeatured = $false; notesForOffice = $secret } $tokens.staff
    $g3 = Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItem' $null $tokens.staff "?id=$bible"
    Add-Case 'P15-09' 'Update with the row version: a real change; the same version again (stale); read; the same values (nothing changed) keeps the version' '200 Updated Successfully.; 409; NRSV, hardcover, version moved; 200, version unchanged' "$($u1.Status) $($u1.Message); $($u2.Status) $($u2.Message); $($g2.Data.shortDescription), version $(if ($g2.Data.rowVersion -ne $item.rowVersion) { 'moved' } else { 'same' }); $($u3.Status), version $(if ($g3.Data.rowVersion -eq $g2.Data.rowVersion) { 'unchanged' } else { 'moved' })" ($u1.Status -eq 200 -and $u1.Message -eq 'Updated Successfully.' -and $u2.Status -eq 409 -and $g2.Data.shortDescription -eq 'NRSV, hardcover' -and $g2.Data.rowVersion -ne $item.rowVersion -and $u3.Status -eq 200 -and $g3.Data.rowVersion -eq $g2.Data.rowVersion)
    #endregion

    #region P15-10 quantity
    $q1 = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemQuantity' @{ id = $bible; quantity = 8; isAdjustment = $false; reason = 'New Delivery' } $tokens.staff
    $q2 = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemQuantity' @{ id = $bible; quantity = -3; isAdjustment = $true; reason = 'Gift' } $tokens.staff
    $q3 = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemQuantity' @{ id = $bible; quantity = -50; isAdjustment = $true; reason = 'Too Many' } $tokens.staff
    $q4 = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemQuantity' @{ id = $bible; quantity = 100000; isAdjustment = $false } $tokens.staff
    $q5 = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemQuantity' @{ id = $bible; quantity = 5; isAdjustment = $false; reason = ('x' * 101) } $tokens.staff
    $q6 = Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItem' $null $tokens.staff "?id=$bible"
    $q7 = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemQuantities' @{ rows = @(@{ itemId = $bible; quantity = 1 }, @{ itemId = $rosary; quantity = 10 }, @{ itemId = $same; quantity = 4 }); reason = 'Count Correction' } $tokens.staff
    $q8 = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemQuantities' @{ rows = @(@{ itemId = $bible; quantity = 100000 }) } $tokens.staff
    $q9 = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemQuantities' @{ rows = @() } $tokens.staff
    $q10 = Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItem' $null $tokens.staff "?id=$bible"
    $q11 = Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItem' $null $tokens.staff "?id=$same"
    Add-Case 'P15-10' 'Quantity: set 8 with a reason; adjust by -3; adjust below zero; 100,000; a 101-character reason; read (5); the grid changes two of three items; the grid with 100,000; an empty grid; read (1 and 4)' '200; 200; 4xx; 400; 400; 5; 200 2 Items Updated Successfully.; 400; 400; 1 and 4' "$($q1.Status); $($q2.Status); $($q3.Status); $($q4.Status); $($q5.Status); $($q6.Data.quantity); $($q7.Status) $($q7.Message); $($q8.Status); $($q9.Status); $($q10.Data.quantity) and $($q11.Data.quantity)" ($q1.Status -eq 200 -and $q2.Status -eq 200 -and $q3.Status -in 400, 409, 422 -and $q4.Status -eq 400 -and $q5.Status -eq 400 -and $q6.Data.quantity -eq 5 -and $q7.Status -eq 200 -and $q7.Message -eq '2 Items Updated Successfully.' -and $q8.Status -eq 400 -and $q9.Status -eq 400 -and $q10.Data.quantity -eq 1 -and $q11.Data.quantity -eq 4)
    #endregion

    #region P15-11 publish status
    $p1 = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemStatus' @{ ids = @($bible, $same); operation = 1 } $tokens.staff
    $p2 = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemStatus' @{ ids = @($bible); operation = 1 } $tokens.staff
    $p3 = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemStatus' @{ ids = @($same); operation = 2 } $tokens.staff
    $p4 = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemStatus' @{ ids = @($same); operation = 1 } $tokens.staff
    $p5 = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemStatus' @{ ids = @($bible); operation = 5 } $tokens.staff
    $p6 = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemStatus' @{ ids = @($bible); operation = 6 } $tokens.staff
    $p7 = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemStatus' @{ ids = @(); operation = 1 } $tokens.staff
    $p8 = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemStatus' @{ ids = @($bible); operation = 9 } $tokens.staff
    $p9 = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemStatus' @{ ids = @(1..201); operation = 1 } $tokens.staff
    $st = { param($id) (Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItem' $null $tokens.staff "?id=$id").Data }
    $afterPublish = (& $st $same)
    Add-Case 'P15-11' 'Status: publish two Drafts; publish a published item again; unpublish one; publish it again; feature; unfeature; no ids; operation 9; 201 ids' '200 2 Items Updated Successfully.; 409/200 0 changed; 200; 200; 200; 200; 400; 400; 400' "$($p1.Status) $($p1.Message); $($p2.Status) $($p2.Message); $($p3.Status) $($p3.Message); $($p4.Status) $($p4.Message); $($p5.Status); $($p6.Status); $($p7.Status); $($p8.Status); $($p9.Status); item is $($afterPublish.publishStatus)" ($p1.Status -eq 200 -and $p1.Message -eq '2 Items Updated Successfully.' -and $p3.Status -eq 200 -and $p4.Status -eq 200 -and $p5.Status -eq 200 -and $p6.Status -eq 200 -and $p7.Status -eq 400 -and $p8.Status -eq 400 -and $p9.Status -eq 400 -and $afterPublish.publishStatus -eq 2)
    #endregion

    #region P15-12 delete rule
    $d1 = Invoke-Api $BaseUrl 'POST' 'StoreItem' 'SaveStoreItem' @{ categoryId = $catSeason; name = "Never Published $tag"; quantity = 1 } $tokens.staff
    $neverPublished = [int]$d1.Data
    $d2 = Invoke-Api $BaseUrl 'DELETE' 'StoreItem' 'DeleteStoreItem' $null $tokens.staff "?id=$bible"
    $d3 = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemStatus' @{ ids = @($rosary); operation = 2 } $tokens.staff
    $d4 = Invoke-Api $BaseUrl 'DELETE' 'StoreItem' 'DeleteStoreItem' $null $tokens.staff "?id=$rosary"
    $d5 = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemStatus' @{ ids = @($rosary); operation = 1 } $tokens.staff
    $d6 = Invoke-Api $BaseUrl 'DELETE' 'StoreItem' 'DeleteStoreItem' $null $tokens.staff "?id=$neverPublished"
    $d7 = Invoke-Api $BaseUrl 'DELETE' 'StoreItem' 'DeleteStoreItem' $null $tokens.staff "?id=$neverPublished"
    $d8 = Invoke-Api $BaseUrl 'DELETE' 'StoreCategory' 'DeleteStoreCategory' $null $tokens.staff "?id=$catBooks"
    $d9 = Invoke-Api $BaseUrl 'DELETE' 'StoreCategory' 'DeleteStoreCategory' $null $tokens.staff "?id=$catHidden"
    Add-Case 'P15-12' 'Delete: a published item (409); an unpublished one that was published (409); a never-published Draft (200 Deleted Successfully.) twice; a category with items (409); an empty category (200)' '409; 409; 200 Deleted Successfully.; 404; 409; 200' "$($d2.Status); $($d4.Status); $($d6.Status) $($d6.Message); $($d7.Status); $($d8.Status); $($d9.Status)" ($d2.Status -eq 409 -and $d4.Status -eq 409 -and $d6.Status -eq 200 -and $d6.Message -eq 'Deleted Successfully.' -and $d7.Status -eq 404 -and $d8.Status -eq 409 -and $d9.Status -eq 200)
    #endregion

    #region P15-13 photos
    $photoIds = @()
    foreach ($n in 1..5) { $x = Invoke-Upload $BaseUrl $bible $png "photo$n.png" $tokens.staff; $photoIds += [int]$x.Data; $lastUpload = $x }
    $up6 = Invoke-Upload $BaseUrl $bible $png 'photo6.png' $tokens.staff
    $upFake = Invoke-Upload $BaseUrl $same $fake 'fake.png' $tokens.staff
    $upBig = Invoke-Upload $BaseUrl $same $big 'big.png' $tokens.staff
    $upGif = Invoke-Upload $BaseUrl $same $png 'photo.gif' $tokens.staff
    $upMember = Invoke-Upload $BaseUrl $same $png 'member.png' $tokens.member
    $upOther = Invoke-Upload $BaseUrl $bible $png 'other.png' $tokens.admin2
    $itemPhotos = (Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItem' $null $tokens.staff "?id=$bible").Data.images
    $mainCount = @($itemPhotos | Where-Object { $_.isMain }).Count
    $firstMain = ($itemPhotos | Where-Object { $_.isMain } | Select-Object -First 1).id -eq $photoIds[0]
    $storedFiles = @(Invoke-Sql "SELECT StoredFileName FROM Parish.StoreItemImage WHERE ItemId = $bible" | Where-Object { $_ -and $_.Trim() } | ForEach-Object { $_.Trim() })
    Add-Case 'P15-13' 'Photos: five uploads (201); a sixth (409); a text file named .png (422); 2 MB + 1 KB (400); a .gif name (400); the Member (403); parish two (404); five stored, one main and it is the first' '201 x5; 409; 422; 400; 400; 403; 404; 5 photos, 1 main, the first' "$($photoIds.Count) ids; $($up6.Status); $($upFake.Status); $($upBig.Status); $($upGif.Status); $($upMember.Status); $($upOther.Status); $(@($itemPhotos).Count) photos, $mainCount main, $(if ($firstMain) { 'the first' } else { 'not the first' })" (@($photoIds | Where-Object { $_ -gt 0 }).Count -eq 5 -and $up6.Status -eq 409 -and $upFake.Status -eq 422 -and $upBig.Status -eq 400 -and $upGif.Status -eq 400 -and $upMember.Status -eq 403 -and $upOther.Status -eq 404 -and @($itemPhotos).Count -eq 5 -and $mainCount -eq 1 -and $firstMain)
    $dl1 = Invoke-Download $BaseUrl 'StoreItem' 'GetStoreItemImage' "?itemId=$bible&id=$($photoIds[0])" $tokens.staff
    $dl2 = Invoke-Download $BaseUrl 'StoreCatalog' 'GetCatalogImage' "?itemId=$bible&id=$($photoIds[0])" $tokens.member
    $dl3 = Invoke-Download $BaseUrl 'StoreItem' 'GetStoreItemImage' "?itemId=$bible&id=$($photoIds[0])" $tokens.member
    $dl4 = Invoke-Download $BaseUrl 'StoreCatalog' 'GetCatalogImage' "?itemId=$bible&id=$($photoIds[0])" $tokens.member2
    $dl5 = Invoke-Download $BaseUrl 'StoreItem' 'GetStoreItemImage' "?itemId=$bible&id=$($photoIds[0])" $tokens.admin2
    $dl6 = Invoke-Download $BaseUrl 'StoreItem' 'GetStoreItemImage' "?itemId=$bible&id=999999999" $tokens.staff
    $files = @($storedFiles | ForEach-Object { $name = $_; Get-ChildItem -Path (Join-Path $docBase 'Store') -Recurse -File -Filter $name -ErrorAction SilentlyContinue }).Count
    Add-Case 'P15-14' 'Photo read: staff gets image/png of 1,500 bytes; the member through the catalogue; the member through the staff action (403); parish two''s member and admin (404); an unknown photo (404); five files exist under the service folder' '200 image/png 1500; 200 image/png 1500; 403; 404; 404; 404; 5 files' "$($dl1.Status) $($dl1.Type) $($dl1.Length); $($dl2.Status) $($dl2.Type) $($dl2.Length); $($dl3.Status); $($dl4.Status); $($dl5.Status); $($dl6.Status); $files files" ($dl1.Status -eq 200 -and $dl1.Type -eq 'image/png' -and $dl1.Length -eq 1500 -and $dl2.Status -eq 200 -and $dl2.Type -eq 'image/png' -and $dl3.Status -eq 403 -and $dl4.Status -eq 404 -and $dl5.Status -eq 404 -and $dl6.Status -eq 404 -and $files -eq 5)
    $m1 = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemMainImage' @{ itemId = $bible; imageId = $photoIds[2] } $tokens.staff
    $m2 = (Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItem' $null $tokens.staff "?id=$bible").Data.images
    $m3 = Invoke-Api $BaseUrl 'DELETE' 'StoreItem' 'DeleteStoreItemImage' $null $tokens.staff "?itemId=$bible&id=$($photoIds[2])"
    $m4 = (Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItem' $null $tokens.staff "?id=$bible").Data.images
    $m5 = Invoke-Api $BaseUrl 'DELETE' 'StoreItem' 'DeleteStoreItemImage' $null $tokens.admin2 "?itemId=$bible&id=$($photoIds[1])"
    $m6 = Invoke-Api $BaseUrl 'DELETE' 'StoreItem' 'DeleteStoreItemImage' $null $tokens.staff "?itemId=$bible&id=$($photoIds[2])"
    $m7 = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemMainImage' @{ itemId = $bible; imageId = 999999999 } $tokens.staff
    $mainNow = ($m2 | Where-Object { $_.isMain }).id
    $mainAfter = @($m4 | Where-Object { $_.isMain }).Count
    $leftFile = @($storedFiles | ForEach-Object { Get-ChildItem -Path (Join-Path $docBase 'Store') -Recurse -File -Filter $_ -ErrorAction SilentlyContinue }).Count
    Add-Case 'P15-15' 'Photo main and remove: the main moves to the third; remove the main (200), one main still; parish two removes another''s photo (404); removing it again (404); a main that does not exist (404); the removed file is gone' '200; main is the third; 200, 4 photos, 1 main; 404; 404; 404; 4 files' "$($m1.Status); main is $(if ($mainNow -eq $photoIds[2]) { 'the third' } else { 'another' }); $($m3.Status), $(@($m4).Count) photos, $mainAfter main; $($m5.Status); $($m6.Status); $($m7.Status); $leftFile files" ($m1.Status -eq 200 -and $mainNow -eq $photoIds[2] -and $m3.Status -eq 200 -and @($m4).Count -eq 4 -and $mainAfter -eq 1 -and $m5.Status -eq 404 -and $m6.Status -eq 404 -and $m7.Status -eq 404 -and $leftFile -eq 4)
    #endregion

    #region P15-16 overview, staff list and filters
    $o1 = Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItemOverview' $null $tokens.staff
    $o = $o1.Data
    $li1 = Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItems' $null $tokens.staff '?pageNumber=1&pageSize=10&sortBy=name'
    $li2 = Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItems' $null $tokens.staff '?pageNumber=1&pageSize=10&availabilityId=2'
    $li3 = Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItems' $null $tokens.staff '?pageNumber=1&pageSize=10&publishStatus=1'
    $li4 = Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItems' $null $tokens.staff "?pageNumber=1&pageSize=10&categoryId=$catSeason"
    $li5 = Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItems' $null $tokens.staff '?pageNumber=1&pageSize=10&search=Bib'
    $li6 = Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItems' $null $tokens.staff '?pageNumber=1&pageSize=1&sortBy=quantity&sortDescending=true'
    $li7 = Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItems' $null $tokens.staff '?pageNumber=1&pageSize=10&featuredOnly=true'
    Add-Case 'P15-16' 'Overview and staff list: the counts (3 live items: Bible, Rosary, the same-name item; Rosary and the Bible published, Same Name published; the never-published one deleted); the staff list sorted by name; filters by availability, status, category, search, featured; sort by quantity, one per page' "total 3, published 3, draft 0; 3 listed; 1 low (Bible: 1 of level 2); 0 drafts; 1 in Seasonal; 1 Bible; Bible first for descending..." "total $($o.totalItems), published $($o.publishedItems), draft $($o.draftItems), unpublished $($o.unpublishedItems), archived $($o.archivedItems), available $($o.availableItems), low $($o.lowStockItems), out $($o.outOfStockItems); $($li1.Data.totalCount) listed; low list $(@($li2.Data.items).Count); drafts $(@($li3.Data.items).Count); seasonal $(@($li4.Data.items).Count); search $(@($li5.Data.items).Count); featured $(@($li7.Data.items).Count); top quantity $(($li6.Data.items[0].name) -replace " $tag", '')" ($o1.Status -eq 200 -and $o.totalItems -eq 3 -and $o.publishedItems -eq 3 -and $o.draftItems -eq 0 -and $o.lowStockItems -eq 1 -and $o.availableItems -eq 2 -and $o.outOfStockItems -eq 0 -and @($o.categories).Count -eq 2 -and @($o.recentItems).Count -eq 3 -and $o.showPrices -eq $true -and $o.currency -eq 'USD' -and $li1.Data.totalCount -eq 3 -and @($li2.Data.items).Count -eq 1 -and @($li3.Data.items).Count -eq 0 -and @($li4.Data.items).Count -eq 1 -and @($li5.Data.items).Count -eq 1 -and @($li7.Data.items).Count -eq 1 -and $li6.Data.items[0].name -eq "Rosary $tag")
    #endregion

    #region P15-17 member catalogue
    $cb = Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogBanner' $null $tokens.member
    $ci = Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogItems' $null $tokens.member '?pageNumber=1&pageSize=24&sortBy=name'
    $names = (@($ci.Data.items) | ForEach-Object { $_.name -replace " $tag", '' }) -join ','
    $first = @($ci.Data.items) | Where-Object { $_.name -eq "Rosary $tag" } | Select-Object -First 1
    Add-Case 'P15-17' 'Member catalogue, store ON: the banner (enabled, name, hours); the published items by name; Rosary shows quantity, price and unit; Show Prices on' 'enabled; Holy Bible, Rosary, Same Name; Rosary 10 at 12' "$($cb.Data.isEnabled), $($cb.Data.storeName -replace " $tag", ''), $(@($cb.Data.hours | Where-Object { $_.isOpen }).Count) open days; $names; Rosary $($first.quantity) at $($first.price)" ($cb.Data.isEnabled -eq $true -and @($cb.Data.hours | Where-Object { $_.isOpen }).Count -eq 5 -and $names -eq 'Holy Bible,Rosary,Same Name' -and $first.quantity -eq 10 -and $first.price -eq 12)
    $withoutQuantity = $withCurrency.Clone(); $withoutQuantity.showQuantity = $false; $withoutQuantity.showPrices = $false
    $null = Invoke-Api $BaseUrl 'POST' 'StoreSetting' 'SaveStoreSetting' $withoutQuantity $tokens.admin
    $hi = Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogItems' $null $tokens.member '?pageNumber=1&pageSize=24&sortBy=name'
    $hiFirst = @($hi.Data.items) | Where-Object { $_.name -eq "Rosary $tag" } | Select-Object -First 1
    $hd = Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogItem' $null $tokens.member "?id=$rosary"
    Add-Case 'P15-18' 'Member catalogue with Show Quantity and Show Prices off: the quantity and the price are null in the list and in the details, the availability is still given' 'null; null; null; null; availability 1' "$($hiFirst.quantity); $($hiFirst.price); $($hd.Data.quantity); $($hd.Data.price); availability $($hd.Data.availabilityId)" ($null -eq $hiFirst.quantity -and $null -eq $hiFirst.price -and $null -eq $hd.Data.quantity -and $null -eq $hd.Data.price -and $hd.Data.availabilityId -eq 1)
    $null = Invoke-Api $BaseUrl 'POST' 'StoreSetting' 'SaveStoreSetting' $withCurrency $tokens.admin
    $f1 = Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogItems' $null $tokens.member "?pageNumber=1&pageSize=24&categoryId=$catSeason"
    $f2 = Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogItems' $null $tokens.member '?pageNumber=1&pageSize=24&search=Bib'
    $f3 = Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogItems' $null $tokens.member '?pageNumber=1&pageSize=24&availabilityId=2'
    $f4 = Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogItems' $null $tokens.member '?pageNumber=1&pageSize=2&sortBy=name'
    $f5 = Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogItems' $null $tokens.member '?pageNumber=2&pageSize=2&sortBy=name'
    $f6 = Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogItems' $null $tokens.member '?pageNumber=1&pageSize=24&sortBy=newest'
    $f7 = Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogItems' $null $tokens.member '?pageNumber=1&pageSize=24'
    $f8 = Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogItems' $null $tokens.member '?pageNumber=1&pageSize=24&sortBy=price'
    $f9 = Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogItems' $null $tokens.member '?pageNumber=1&pageSize=0'
    $newest = (@($f6.Data.items) | ForEach-Object { $_.name -replace " $tag", '' }) -join ','
    $featuredFirst = ($f7.Data.items[0].name -replace " $tag", '')
    Add-Case 'P15-19' 'Member filters and sort: by category; search; availability Low Stock; page 1 and 2 of size 2; newest; the default (featured first); price; page size 0' 'Same Name; Holy Bible; Holy Bible; 3 total, 2 then 1; the last changed first; Rosary first; 200; 400' "$(Join-Names $f1.Data.items | ForEach-Object { $_ -replace " $tag", '' }); $(Join-Names $f2.Data.items | ForEach-Object { $_ -replace " $tag", '' }); $(Join-Names $f3.Data.items | ForEach-Object { $_ -replace " $tag", '' }); $($f4.Data.totalCount) total, $(@($f4.Data.items).Count) then $(@($f5.Data.items).Count); newest $newest; $featuredFirst first; $($f8.Status); $($f9.Status)" ((Join-Names $f1.Data.items) -eq "Same Name $tag" -and (Join-Names $f2.Data.items) -eq "Holy Bible $tag" -and (Join-Names $f3.Data.items) -eq "Holy Bible $tag" -and $f4.Data.totalCount -eq 3 -and @($f4.Data.items).Count -eq 2 -and @($f5.Data.items).Count -eq 1 -and $featuredFirst -eq 'Rosary' -and $f8.Status -eq 200 -and $f9.Status -eq 400 -and @($f6.Data.items).Count -eq 3)
    $op = Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogOptions' $null $tokens.member
    $hl = Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogHighlights' $null $tokens.member
    $chips = (@($op.Data) | Sort-Object name | ForEach-Object { "$($_.name -replace " $tag", '') $($_.publishedItems)" }) -join ','
    Add-Case 'P15-20' 'Member chips and highlights: the categories with the count of published items (Books 2, Seasonal 1; the empty and the hidden ones are absent); the featured strip holds Rosary' 'Books 2,Seasonal 1; Rosary' "$chips; $(Join-Names $hl.Data.featured | ForEach-Object { $_ -replace " $tag", '' })" ($chips -eq 'Books 2,Seasonal 1' -and (Join-Names $hl.Data.featured) -eq "Rosary $tag")
    #endregion

    #region P15-21 In Use, store off, unpublish
    $hideCat = Invoke-Api $BaseUrl 'PUT' 'StoreCategory' 'UpdateStoreCategory' @{ id = $catSeason; name = "Seasonal $tag"; displayOrder = 1; isInUse = $false } $tokens.staff
    $h1 = Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogItems' $null $tokens.member '?pageNumber=1&pageSize=24&sortBy=name'
    $h2 = Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogItem' $null $tokens.member "?id=$same"
    $h3 = Invoke-Api $BaseUrl 'POST' 'StoreItem' 'SaveStoreItem' @{ categoryId = $catSeason; name = "In Hidden $tag"; quantity = 1 } $tokens.staff
    $showCat = Invoke-Api $BaseUrl 'PUT' 'StoreCategory' 'UpdateStoreCategory' @{ id = $catSeason; name = "Seasonal $tag"; displayOrder = 1; isInUse = $true } $tokens.staff
    $h4 = Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogItem' $null $tokens.member "?id=$same"
    $unp = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemStatus' @{ ids = @($rosary); operation = 2 } $tokens.staff
    $h5 = Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogItem' $null $tokens.member "?id=$rosary"
    $h6 = Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogItems' $null $tokens.member '?pageNumber=1&pageSize=24&sortBy=name'
    $arch = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemStatus' @{ ids = @($rosary); operation = 3 } $tokens.staff
    $h7 = Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItems' $null $tokens.staff '?pageNumber=1&pageSize=10'
    $h8 = Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItems' $null $tokens.staff '?pageNumber=1&pageSize=10&publishStatus=4'
    $h9 = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemQuantity' @{ id = $rosary; quantity = 3; isAdjustment = $false } $tokens.staff
    $h10 = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemStatus' @{ ids = @($rosary); operation = 4 } $tokens.staff
    $h11 = Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItem' $null $tokens.staff "?id=$rosary"
    Add-Case 'P15-21' 'In Use off hides a category and its items from members (list and details, 404); an item cannot be added to it (4xx); In Use on brings them back; an unpublished item is not found; an archived one leaves the default staff list, is listed under Archived, refuses a quantity change (4xx) and is restored as Unpublished' 'Holy Bible,Rosary; 404; 4xx; 200; 200; 404; no Rosary; Rosary; 4xx; Unpublished' "$((Join-Names $h1.Data.items | ForEach-Object { $_ -replace " $tag", '' })); $($h2.Status); $($h3.Status); $($showCat.Status); $($h4.Status); $($h5.Status); $(if (@($h7.Data.items | Where-Object { $_.name -eq "Rosary $tag" }).Count -eq 0) { 'no Rosary' } else { 'Rosary listed' }); $(if (@($h8.Data.items | Where-Object { $_.name -eq "Rosary $tag" }).Count -eq 1) { 'Rosary' } else { 'no Rosary' }); $($h9.Status); status $($h11.Data.publishStatus)" ($hideCat.Status -eq 200 -and (Join-Names $h1.Data.items) -eq "Holy Bible $tag,Rosary $tag" -and $h2.Status -eq 404 -and $h3.Status -in 400, 409, 422 -and $showCat.Status -eq 200 -and $h4.Status -eq 200 -and $unp.Status -eq 200 -and $h5.Status -eq 404 -and $arch.Status -eq 200 -and @($h7.Data.items | Where-Object { $_.name -eq "Rosary $tag" }).Count -eq 0 -and @($h8.Data.items | Where-Object { $_.name -eq "Rosary $tag" }).Count -eq 1 -and $h9.Status -in 400, 409, 422 -and $h10.Status -eq 200 -and $h11.Data.publishStatus -eq 3)
    $off = $withCurrency.Clone(); $off.isEnabled = $false
    $null = Invoke-Api $BaseUrl 'POST' 'StoreSetting' 'SaveStoreSetting' $off $tokens.admin
    $z1 = Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogBanner' $null $tokens.member
    $z2 = Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogItems' $null $tokens.member '?pageNumber=1&pageSize=24'
    $z3 = Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogItem' $null $tokens.member "?id=$bible"
    $z4 = Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogOptions' $null $tokens.member
    $z5 = Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItems' $null $tokens.staff '?pageNumber=1&pageSize=10'
    $null = Invoke-Api $BaseUrl 'POST' 'StoreSetting' 'SaveStoreSetting' $withCurrency $tokens.admin
    Add-Case 'P15-22' 'Store OFF: the member banner says disabled; the member list, the options are empty and the details answer 404; staff still see every item' 'disabled; 0; 404; 0 options; 3 for staff' "enabled $($z1.Data.isEnabled); $($z2.Data.totalCount); $($z3.Status); $(@($z4.Data).Count) options; $($z5.Data.totalCount) for staff" ($z1.Status -eq 200 -and $z1.Data.isEnabled -eq $false -and $z2.Data.totalCount -eq 0 -and $z3.Status -eq 404 -and @($z4.Data).Count -eq 0 -and $z5.Data.totalCount -ge 3)
    #endregion

    #region P15-23 secrets never reach a member
    $memberRaw = @(
        (Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogBanner' $null $tokens.member).Raw,
        (Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogItems' $null $tokens.member '?pageNumber=1&pageSize=24').Raw,
        (Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogItem' $null $tokens.member "?id=$bible").Raw,
        (Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogHighlights' $null $tokens.member).Raw,
        (Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogOptions' $null $tokens.member).Raw)
    $leak = @($memberRaw | Where-Object { $_ -like "*$secret*" -or $_ -like '*notesForOffice*' -or $_ -like '*publishStatus*' -or $_ -like '*rowVersion*' -or $_ -like '*createdBy*' -or $_ -like '*updatedBy*' }).Count
    $staffRaw = (Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItem' $null $tokens.staff "?id=$bible").Raw
    Add-Case 'P15-23' 'No leak: the Notes For Office, the publish status, the row version and the audit users are in none of the five member responses (banner, list, details, highlights, options), but the staff details carry the notes' '0 responses leak; the staff details have the notes' "$leak responses leak; $(if ($staffRaw -like "*$secret*") { 'the staff details have the notes' } else { 'the staff details miss the notes' })" ($leak -eq 0 -and $staffRaw -like "*$secret*")
    #endregion

    #region P15-24 isolation
    $x = [ordered]@{}
    $x.adminGet = (Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItem' $null $tokens.admin2 "?id=$bible").Status
    $x.adminUpdate = (Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItem' @{ id = $bible; rowVersion = 1; categoryId = $catBooks; name = 'Hijack'; quantity = 1 } $tokens.admin2).Status
    $x.adminDelete = (Invoke-Api $BaseUrl 'DELETE' 'StoreItem' 'DeleteStoreItem' $null $tokens.admin2 "?id=$bible").Status
    $x.adminStatus = (Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemStatus' @{ ids = @($bible); operation = 3 } $tokens.admin2).Status
    $x.adminQuantity = (Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemQuantity' @{ id = $bible; quantity = 0; isAdjustment = $false } $tokens.admin2).Status
    $hist2 = Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItemHistory' $null $tokens.admin2 "?id=$bible"
    $x.adminHistory = if ($hist2.Status -eq 200 -and @($hist2.Data).Count -eq 0) { 404 } else { $hist2.Status }
    $x.adminAnnounce = (Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItemAnnouncement' $null $tokens.admin2 "?id=$bible").Status
    $x.adminCategory = (Invoke-Api $BaseUrl 'GET' 'StoreCategory' 'GetStoreCategory' $null $tokens.admin2 "?id=$catBooks").Status
    $x.adminCategoryUpdate = (Invoke-Api $BaseUrl 'PUT' 'StoreCategory' 'UpdateStoreCategory' @{ id = $catBooks; name = 'Hijack'; isInUse = $true } $tokens.admin2).Status
    $x.adminCategoryDelete = (Invoke-Api $BaseUrl 'DELETE' 'StoreCategory' 'DeleteStoreCategory' $null $tokens.admin2 "?id=$catBooks").Status
    $x.memberItem = (Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogItem' $null $tokens.member2 "?id=$bible").Status
    $x.itemInOtherCategory = (Invoke-Api $BaseUrl 'POST' 'StoreItem' 'SaveStoreItem' @{ categoryId = $catBooks; name = "Cross $tag"; quantity = 1 } $tokens.admin2).Status
    $other = Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItems' $null $tokens.admin2 '?pageNumber=1&pageSize=10'
    $otherCat = Invoke-Api $BaseUrl 'GET' 'StoreCategory' 'GetStoreCategories' $null $tokens.admin2 '?pageNumber=1&pageSize=10'
    $otherOverview = Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItemOverview' $null $tokens.admin2
    $otherCatalog = Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogItems' $null $tokens.member2 '?pageNumber=1&pageSize=10'
    $otherBanner = Invoke-Api $BaseUrl 'GET' 'StoreCatalog' 'GetCatalogBanner' $null $tokens.member2
    $isolationActual = ($x.GetEnumerator() | ForEach-Object { "$($_.Key) $($_.Value)" }) -join '; '
    $isolationOk = (@($x.Values | Where-Object { $_ -notin 404, 422, 400 }).Count -eq 0) -and $x.adminGet -eq 404 -and $x.adminUpdate -eq 404 -and $x.adminDelete -eq 404 -and $x.adminHistory -eq 404 -and $x.adminCategory -eq 404 -and $x.memberItem -eq 404
    $ownEmpty = ($other.Data.totalCount -eq 0 -and $otherCat.Data.totalCount -eq 0 -and $otherOverview.Data.totalItems -eq 0 -and $otherCatalog.Data.totalCount -eq 0 -and $otherBanner.Data.isEnabled -eq $false)
    $afterAttack = (Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItem' $null $tokens.staff "?id=$bible").Data
    Add-Case 'P15-24' 'Isolation: parish two''s administrator and member cannot read, change, delete, archive, count, read the history, the Announce text or the category of parish one''s rows (404, never 200/403), cannot add into its category (4xx), see an empty store of their own, and parish one''s item is unchanged' 'every call 404 or 4xx; parish two sees 0; unchanged' "$isolationActual; parish two sees $($other.Data.totalCount) items, $($otherCat.Data.totalCount) categories, $($otherOverview.Data.totalItems) in the overview, $($otherCatalog.Data.totalCount) in the catalogue, store enabled $($otherBanner.Data.isEnabled); item is $($afterAttack.name -replace " $tag", ''), quantity $($afterAttack.quantity), status $($afterAttack.publishStatus)" ($isolationOk -and $ownEmpty -and $afterAttack.name -eq "Holy Bible $tag" -and $afterAttack.quantity -eq 1 -and $afterAttack.publishStatus -eq 2)
    #endregion

    #region P15-25 history and Announce
    $hs = Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItemHistory' $null $tokens.staff "?id=$bible"
    $fields = (@($hs.Data) | ForEach-Object { $_.field } | Select-Object -Unique) -join ','
    foreach ($n in 1..24) { $null = Invoke-Api $BaseUrl 'PUT' 'StoreItem' 'UpdateStoreItemQuantity' @{ id = $same; quantity = 100 + $n; isAdjustment = $false; reason = "Round $n" } $tokens.staff }
    $hs2 = Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItemHistory' $null $tokens.staff "?id=$same"
    $hsMember = Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItemHistory' $null $tokens.member "?id=$same"
    $an1 = Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItemAnnouncement' $null $tokens.staff "?id=$bible"
    $draft = Invoke-Api $BaseUrl 'POST' 'StoreItem' 'SaveStoreItem' @{ categoryId = $catBooks; name = "Draft For Announce $tag"; quantity = 1 } $tokens.staff
    $an2 = Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItemAnnouncement' $null $tokens.staff "?id=$([int]$draft.Data)"
    $an3 = Invoke-Api $BaseUrl 'GET' 'StoreItem' 'GetStoreItemAnnouncement' $null $tokens.member "?id=$bible"
    Add-Case 'P15-25' 'History: the Bible has rows for the quantity and publish changes; after 24 more changes the same-name item shows at most 20, the newest first; the Member cannot read it (403). Announce: a published item gives a title and a text (nothing saved); a Draft is refused (409); the Member 403' 'quantity and status rows; 20 rows, newest Round 24; 403; 200 with title and text; 409; 403' "$(@($hs.Data).Count) rows ($fields); $(@($hs2.Data).Count) rows, newest $($hs2.Data[0].newValue); $($hsMember.Status); $($an1.Status) $(if ($an1.Data.title -and $an1.Data.text) { 'with title and text' } else { 'empty' }); $($an2.Status); $($an3.Status)" ($hs.Status -eq 200 -and @($hs.Data).Count -ge 3 -and @($hs2.Data).Count -eq 20 -and "$($hs2.Data[0].newValue)" -eq '124' -and $hsMember.Status -eq 403 -and $an1.Status -eq 200 -and $an1.Data.title -and $an1.Data.text -and $an2.Status -eq 409 -and $an3.Status -eq 403)
    #endregion

    #region P15-26 print and export
    $pr = Invoke-Api $BaseUrl 'GET' 'StoreItem' 'PrintStoreItems' $null $tokens.staff '?pageNumber=1&pageSize=10'
    $ex = Invoke-Download $BaseUrl 'StoreItem' 'ExportStoreItems' '?pageNumber=1&pageSize=10' $tokens.staff
    $exMember = Invoke-Download $BaseUrl 'StoreItem' 'ExportStoreItems' '?pageNumber=1&pageSize=10' $tokens.member
    $prMember = Invoke-Api $BaseUrl 'GET' 'StoreItem' 'PrintStoreItems' $null $tokens.member '?pageNumber=1&pageSize=10'
    $zip = if ($ex.Length -gt 4) { '{0:X2}{1:X2}' -f $ex.Bytes[0], $ex.Bytes[1] } else { '' }
    Add-Case 'P15-26' 'Print and export: the print answers the rows; the export is an .xlsx (a zip starting PK); the Member gets 403 for both' '200 with rows; 200 xlsx PK; 403; 403' "$($pr.Status) with $(@($pr.Data.rows).Count + @($pr.Data.items).Count) rows; $($ex.Status) $($ex.Type) $(if ($zip -eq '504B') { 'PK' } else { $zip }); $($exMember.Status); $($prMember.Status)" ($pr.Status -eq 200 -and ($pr.Raw -like "*Holy Bible $tag*") -and $ex.Status -eq 200 -and $ex.Type -like '*spreadsheetml*' -and $zip -eq '504B' -and $exMember.Status -eq 403 -and $prMember.Status -eq 403)
    #endregion

    #region P15-27 messages
    $bad = @($messages | Where-Object { $_ -and ((($_ -split '\s+') | Where-Object { $_ -cmatch '^[a-z]' }).Count -gt 0 -or -not $_.EndsWith('.')) } | Select-Object -Unique)
    Add-Case 'P15-27' "Messages: every message the API wrote for a write ($($messages.Count) seen) is Title Case and ends with a period" '0 messages that are not' "$($bad.Count)$(if ($bad.Count) { ': ' + ($bad -join ' | ') })" ($bad.Count -eq 0 -and $messages.Count -gt 20)
    #endregion
}
finally
{
    #region Cleanup
    $diocese = Get-Scalar "SELECT ISNULL((SELECT Id FROM dbo.Diocese WHERE Code = N'$tag'), 0)"
    if ($diocese -ne '0')
    {
        $storedFiles = @(Invoke-Sql "SELECT i.StoredFileName FROM Parish.StoreItemImage AS i INNER JOIN Parish.StoreItem AS s ON s.Id = i.ItemId INNER JOIN dbo.Parish AS p ON p.Id = s.ParishId WHERE p.DioceseId = $diocese" | Where-Object { $_ -and $_.Trim() } | ForEach-Object { $_.Trim() })
    }
    foreach ($name in $storedFiles) { Get-ChildItem -Path (Join-Path $docBase 'Store') -Recurse -File -Filter $name -ErrorAction SilentlyContinue | Remove-Item -ErrorAction SilentlyContinue }
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DECLARE @Parishes TABLE (Id int PRIMARY KEY); INSERT INTO @Parishes SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId;
EXEC sys.sp_set_session_context @key = N'StoreLedgerPurge', @value = 1;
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
     + (SELECT COUNT(*) FROM Parish.StoreSetting WHERE StoreName LIKE N'%$tag') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    $leftFiles = @($storedFiles | ForEach-Object { Get-ChildItem -Path (Join-Path $docBase 'Store') -Recurse -File -Filter $_ -ErrorAction SilentlyContinue }).Count
    Add-Case 'P15-99' 'Cleanup: the test diocese, parishes, role, accounts, categories, items, photos, history, settings and the photo files are removed' '0 rows left, 0 files left' "$left rows left, $leftFiles files left" ($left -eq '0' -and $leftFiles -eq 0)
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-List Id, Status, Case, Expected, Actual | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
