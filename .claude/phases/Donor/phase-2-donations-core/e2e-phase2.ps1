# End-to-end checks of Donor phase 2 (slice A: Event, Category) against a running Donor API and the development database optionccom_ed.
# Usage (the API must be running; direct: http://localhost:5086, through the gateway: http://localhost:5080/donor):
#   powershell -File e2e-phase2.ps1 [-BaseUrl http://localhost:5086]
# The connection string is read from the user-secrets of the Donor API project (ConnectionStrings:ConnString) and the file root from its
# appsettings.Development.json (ApplicationFilePath:Doc_BasePath); nothing secret is printed or written. The script creates fictional
# organisations and accounts (e-mails ending @e2e.catholicconnect.local, organisation names 'E2E Org ... <tag>', random passwords generated
# here and encrypted with dbo.usp_Password_Encrypt), events, items, images and categories of those organisations through the API, and removes
# everything it created, the uploaded event images included, in the finally block. Legacy rows (Event.*, EMS.*, dbo.Event, the legacy rows of
# Donor.Event / Donor.EventItem copied by script 013 and of Donor.OrgDonationPurposeCategory) are only read.
# One region per controller; later slices of phase 2 append their regions before the cleanup and extend the cleanup with their rows.
param([string]$BaseUrl = 'http://localhost:5086')

$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..')
$project = Join-Path $repo 'Source\Backend\src\Services\Donor\CatholicConnect.Donor.API'

#region Database access
$line = (dotnet user-secrets list --project $project) | Where-Object { $_ -like 'ConnectionStrings:ConnString*' } | Select-Object -First 1
if (-not $line) { throw 'ConnectionStrings:ConnString is not in the user-secrets of the Donor API project.' }
$parts = @{}
foreach ($pair in $line.Substring($line.IndexOf('=') + 1).Trim().Split(';')) { if ($pair -match '^\s*([^=]+)=(.*)$') { $parts[$Matches[1].Trim().ToLower()] = $Matches[2].Trim() } }
$server = $parts['server']; if (-not $server) { $server = $parts['data source'] }
$database = $parts['database']; if (-not $database) { $database = $parts['initial catalog'] }
$user = $parts['user id']; if (-not $user) { $user = $parts['uid'] }
$env:SQLCMDPASSWORD = $parts['password']; if (-not $env:SQLCMDPASSWORD) { $env:SQLCMDPASSWORD = $parts['pwd'] }
if ($database -ne 'optionccom_ed') { throw "The Donor connection string points at $database, not optionccom_ed." }
$fileRoot = (Get-Content (Join-Path $project 'appsettings.Development.json') -Raw | ConvertFrom-Json).ApplicationFilePath.Doc_BasePath
$imageFolder = Join-Path $fileRoot 'EventImage'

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

function Invoke-Api([string]$method, [string]$path, $body, [string]$token)
{
    $headers = @{}
    if ($token) { $headers['Authorization'] = "Bearer $token" }
    $arguments = @{ Uri = "$BaseUrl/api/v1/$path"; Method = $method; Headers = $headers; UseBasicParsing = $true }
    if ($null -ne $body) { $arguments['Body'] = [System.Text.Encoding]::UTF8.GetBytes(($body | ConvertTo-Json -Compress -Depth 6)); $arguments['ContentType'] = 'application/json; charset=utf-8' }
    try
    {
        $response = Invoke-WebRequest @arguments
        $raw = $response.Content
        $status = [int]$response.StatusCode
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        $status = [int]$failure.StatusCode
        $reader = New-Object System.IO.StreamReader($failure.GetResponseStream())
        $raw = $reader.ReadToEnd()
    }
    $parsed = $null
    if ($raw) { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = $status; Raw = $raw; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }) }
}

function Invoke-Upload([string]$path, [hashtable]$fields, [string]$fileName, [byte[]]$content, [string]$token)
{
    $form = New-Object System.Net.Http.MultipartFormDataContent
    foreach ($key in $fields.Keys) { $form.Add((New-Object System.Net.Http.StringContent([string]$fields[$key])), $key) }
    $file = New-Object System.Net.Http.ByteArrayContent(, $content)
    $form.Add($file, 'file', $fileName)
    $request = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Post, "$BaseUrl/api/v1/$path")
    if ($token) { $request.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
    $request.Content = $form
    $response = $http.SendAsync($request).GetAwaiter().GetResult()
    $raw = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $parsed = $null
    if ($raw) { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = [int]$response.StatusCode; Raw = $raw; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }) }
}

function Get-File([string]$path, [string]$token)
{
    $request = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Get, "$BaseUrl/api/v1/$path")
    if ($token) { $request.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
    $response = $http.SendAsync($request).GetAwaiter().GetResult()
    $bytes = $response.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult()
    $type = if ($response.Content.Headers.ContentType) { $response.Content.Headers.ContentType.MediaType } else { '' }
    return [pscustomobject]@{ Status = [int]$response.StatusCode; ContentType = $type; Bytes = $bytes }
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

function Get-EventFiles([int]$eventId)
{
    if (-not (Test-Path $imageFolder)) { return @() }
    return @(Get-ChildItem -Path $imageFolder -Filter "$($eventId)_*" -File)
}

[byte[]]$png = 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52, 0x01, 0x02, 0x03
[byte[]]$jpeg = 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01
[byte[]]$gif = 0x47, 0x49, 0x46, 0x38, 0x39, 0x61, 0x01, 0x00, 0x01, 0x00, 0x00, 0x00, 0x00
[byte[]]$large = New-Object byte[] (1024 * 1024 + 10); $png.CopyTo($large, 0)
#endregion

$tag = "e2e$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$pass = @{ sa = New-Password; admin = New-Password; adminB = New-Password; donor = New-Password }
$mail = @{ sa = "$tag.sa$domain"; admin = "$tag.admin$domain"; adminB = "$tag.adminb$domain"; donor = "$tag.donor$domain" }
$day = { param([int]$offset) (Get-Date).AddDays($offset).ToString('yyyy-MM-dd') }

try
{
    #region Setup
    $setup = @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @Today date = CAST(GETDATE() AS date);
INSERT INTO dbo.Organizations (OrganizationName, IsDMSAccess, DMSStartDate, DMSEndDate, CreatedDate, SchoolEMail, OrgState, OrgCountry) VALUES
 ('E2E Org A $tag', 1, DATEADD(DAY, -1, @Today), DATEADD(YEAR, 1, @Today), @Today, NULL, 'NY', 'United States'),
 ('E2E Org B $tag', 1, DATEADD(DAY, -1, @Today), DATEADD(YEAR, 1, @Today), @Today, NULL, 'NY', 'United States');
DECLARE @A int = (SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName = 'E2E Org A $tag');
DECLARE @B int = (SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName = 'E2E Org B $tag');
DECLARE @p1 varbinary(512), @p2 varbinary(512), @p3 varbinary(512), @p4 varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.sa)', @PasswordEncrypted = @p1 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.admin)', @PasswordEncrypted = @p2 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.adminB)', @PasswordEncrypted = @p3 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.donor)', @PasswordEncrypted = @p4 OUTPUT;
INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, CreatedDate, CreatedBy, DMSRoleId, IsDMSAccess, IsDeleted, IsLastInsertedRow, JoinedDate, PhoneNumber, Gender) VALUES
 (@A, 0, 'E2E', 'Super',  '$($mail.sa)',     @p1, GETDATE(), 0, 1, 1, 0, 0, GETDATE(), '5550000001', 1),
 (@A, 0, 'E2E', 'Admin',  '$($mail.admin)',  @p2, GETDATE(), 0, 2, 1, 0, 0, GETDATE(), '5550000002', 1),
 (@B, 0, 'E2E', 'AdminB', '$($mail.adminB)', @p3, GETDATE(), 0, 2, 1, 0, 0, GETDATE(), '5550000003', 1),
 (@A, 0, 'E2E', 'Donor',  '$($mail.donor)',  @p4, GETDATE(), 0, 3, 1, 0, 0, GETDATE(), '5550000004', 2);
COMMIT TRANSACTION;
SELECT CONCAT(@A, '|', @B, '|', (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.admin)'), '|', (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.adminB)'));
"@
    $ids = (Get-SqlValue $setup).Split('|')
    $orgA = [int]$ids[0]; $orgB = [int]$ids[1]; $adminA = [int]$ids[2]; $adminBId = [int]$ids[3]

    $saToken = Get-Token $mail.sa $pass.sa
    $adminToken = Get-Token $mail.admin $pass.admin
    $adminBToken = Get-Token $mail.adminB $pass.adminB
    $donorToken = Get-Token $mail.donor $pass.donor
    Add-Case 'D2-00' 'Setup: the SuperAdmin, the Admins of organisations A and B and a donor of A sign in' 'four tokens' "sa=$([bool]$saToken) admin=$([bool]$adminToken) adminB=$([bool]$adminBToken) donor=$([bool]$donorToken)" ([bool]$saToken -and [bool]$adminToken -and [bool]$adminBToken -and [bool]$donorToken)
    #endregion

    #region Event
    $copy = Get-SqlValue @"
SELECT CONCAT(
 (SELECT COUNT(*) FROM Event.Events AS e WHERE NOT EXISTS (SELECT 1 FROM Donor.Event AS d WHERE d.EventId = e.EventID AND d.OrgId = e.OrganizationID AND d.EventName = e.EventName AND d.StatusId = e.Status AND d.IsDeleted = e.IsDeleted AND d.StartDate = e.StartDate AND d.EndDate = e.EndDate)), '|',
 (SELECT COUNT(*) FROM Event.InKindRequests AS i WHERE NOT EXISTS (SELECT 1 FROM Donor.EventItem AS d WHERE d.ItemId = i.ItemID AND d.EventId = i.EventID AND d.RequiredQuantity = i.Quantity AND d.IsActive = CASE WHEN ISNULL(i.IsActive, 0) = 0 THEN 1 ELSE 0 END)), '|',
 (SELECT COUNT(*) FROM Donor.EventImage AS m WHERE m.EventId <= (SELECT MAX(EventID) FROM Event.Events)), '|',
 CASE WHEN IDENT_CURRENT('Donor.Event') >= (SELECT MAX(EventID) FROM Event.Events) AND IDENT_CURRENT('Donor.EventItem') >= (SELECT MAX(ItemID) FROM Event.InKindRequests) THEN 1 ELSE 0 END, '|',
 (SELECT COUNT(*) FROM Event.Events), '|', (SELECT COUNT(*) FROM Event.InKindRequests))
"@
    Add-Case 'D2-E01' 'Script 013 copy: every Event.Events id is in Donor.Event (same organisation, name, status, deleted, dates), every Event.InKindRequests id in Donor.EventItem (same event, quantity, IsActive inverted), no legacy image, identities at or above the legacy ids' '0|0|0|1|72|43' $copy ($copy -eq '0|0|0|1|72|43')

    $r = Invoke-Api 'GET' 'Event/GetList' $null ''
    $d = Invoke-Api 'GET' 'Event/GetList' $null $donorToken
    $s = Invoke-Api 'GET' 'Event/GetList' $null $saToken
    Add-Case 'D2-E02' 'Event list without a token; as a Donor; as the SuperAdmin' '401; 403; 403' "$($r.Status); $($d.Status); $($s.Status)" ($r.Status -eq 401 -and $d.Status -eq 403 -and $s.Status -eq 403)

    $form = [ordered]@{ eventName = "E2E Feast $tag"; description = 'Fictional event of the end-to-end check'; startDate = (& $day 10); startTime = '09:00:00'; endDate = (& $day 12); endTime = '17:30:00'; location = 'Parish Hall'; isFundRaising = $true; targetAmount = 2500.50; statusId = 1; isGlobalShare = $false
        items = @([ordered]@{ itemName = 'Chairs'; requiredQuantity = 40; purpose = 'Seating'; dateFrom = (& $day 5); dateTo = (& $day 12); isActive = $true }, [ordered]@{ itemName = 'Tables'; requiredQuantity = 8; isActive = $true }) }

    $bad = [ordered]@{}; foreach ($k in $form.Keys) { $bad[$k] = $form[$k] }
    $bad.startDate = (& $day -1); $bad.endDate = (& $day -3); $bad.targetAmount = 0; $bad.items = @([ordered]@{ itemName = 'Chairs'; requiredQuantity = 1; isActive = $true }, [ordered]@{ itemName = 'CHAIRS '; requiredQuantity = 100000; isActive = $true })
    $r = Invoke-Api 'POST' 'Event/Create' $bad $adminToken
    $messages = @($r.Body.errors | ForEach-Object { $_.message })
    Add-Case 'D2-E03' 'Create an event with an invalid body (start in the past, end before start, no target for fund raising, the same item name twice, quantity above 99,999)' '400 with the five messages' "$($r.Status) [$($messages -join '; ')]" ($r.Status -eq 400 -and $messages -contains 'Start Date Cannot Be Before Today.' -and $messages -contains 'End Date Cannot Be Less Than Start Date.' -and $messages -contains 'Target Amount Is Required For A Fund Raising Event.' -and $messages -contains 'Each Item Name Can Be Used Only Once In An Event.' -and $messages -contains 'Required Quantity Must Be Between 1 And 99,999.')

    $r = Invoke-Api 'POST' 'Event/Create' $form $adminToken
    $eventA = [int]$r.Data.eventId
    $row = Get-SqlValue "SELECT CONCAT(e.OrgId, '|', e.CreatedBy, '|', e.StatusId, '|', e.TargetAmount, '|', CONVERT(char(8), e.StartTime, 108), '|', (SELECT COUNT(*) FROM Donor.EventItem AS t WHERE t.EventId = e.EventId AND t.IsDeleted = 0 AND t.IsActive = 1)) FROM Donor.Event AS e WHERE e.EventId = $eventA"
    Add-Case 'D2-E04' 'Create the event as Admin A: 201 with a new id above the copied ids; organisation and creator from the token; 2 active items' "201 Saved Successfully., $orgA|$adminA|1|2500.50|09:00:00|2" "$($r.Status) $($r.Message) id=$eventA, $row" ($r.Status -eq 201 -and $r.Message -eq 'Saved Successfully.' -and $eventA -gt 72 -and $row -eq "$orgA|$adminA|1|2500.50|09:00:00|2")

    $dup = [ordered]@{}; foreach ($k in $form.Keys) { $dup[$k] = $form[$k] }; $dup.eventName = "  e2e FEAST $tag  "; $dup.items = @()
    $r = Invoke-Api 'POST' 'Event/Create' $dup $adminToken
    $b = Invoke-Api 'POST' 'Event/Create' $dup $adminBToken
    $eventB = [int]$b.Data.eventId
    Add-Case 'D2-E05' 'The same name again in organisation A (other case, spaces); the same name in organisation B' '409 An Event With This Name Already Exists.; 201' "$($r.Status) $($r.Message); $($b.Status)" ($r.Status -eq 409 -and $r.Message -eq 'An Event With This Name Already Exists.' -and $b.Status -eq 201 -and $eventB -gt 0)

    $other = [ordered]@{}; foreach ($k in $form.Keys) { $other[$k] = $form[$k] }; $other.eventName = "E2E Concert $tag"; $other.isFundRaising = $false; $other.targetAmount = 900; $other.items = @()
    $r = Invoke-Api 'POST' 'Event/Create' $other $adminToken
    $eventPlain = [int]$r.Data.eventId
    $target = Get-SqlValue "SELECT CONCAT(TargetAmount, '') FROM Donor.Event WHERE EventId = $eventPlain"
    Add-Case 'D2-E06' 'An event that does not raise funds stores the target as 0' '201, 0.00' "$($r.Status), $target" ($r.Status -eq 201 -and $target -eq '0.00')

    $r = Invoke-Api 'GET' "Event/GetById?eventId=$eventA" $null $adminToken
    $x = Invoke-Api 'GET' "Event/GetById?eventId=$eventA" $null $adminBToken
    $legacyOther = Get-SqlValue 'SELECT TOP (1) EventId FROM Donor.Event WHERE IsDeleted = 0 ORDER BY EventId'
    $l = Invoke-Api 'GET' "Event/GetById?eventId=$legacyOther" $null $adminToken
    Add-Case 'D2-E07' 'GetById as Admin A (2 items, no image, times); as Admin B (another organisation); a copied legacy event of another organisation as Admin A' '200 2 0 09:00:00; 404; 404' "$($r.Status) $(@($r.Data.items).Count) $(@($r.Data.images).Count) $($r.Data.startTime); $($x.Status); $($l.Status)" ($r.Status -eq 200 -and @($r.Data.items).Count -eq 2 -and @($r.Data.images).Count -eq 0 -and $r.Data.startTime -eq '09:00:00' -and $x.Status -eq 404 -and $l.Status -eq 404)

    $chairs = @($r.Data.items | Where-Object { $_.itemName -eq 'Chairs' })[0].itemId
    $tables = @($r.Data.items | Where-Object { $_.itemName -eq 'Tables' })[0].itemId
    $itemB = Get-SqlValue "SELECT TOP (1) ItemId FROM Donor.EventItem WHERE EventId <> $eventA ORDER BY ItemId"
    $upd = [ordered]@{ eventId = $eventA }; foreach ($k in $form.Keys) { $upd[$k] = $form[$k] }
    $upd.startDate = (& $day -20); $upd.endDate = (& $day -10); $upd.statusId = 2; $upd.description = 'Changed'
    $upd.items = @([ordered]@{ itemId = $chairs; itemName = 'Folding Chairs'; requiredQuantity = 50; isActive = $false }, [ordered]@{ itemName = 'Candles'; requiredQuantity = 200; isActive = $true })
    $r = Invoke-Api 'PUT' 'Event/Update' $upd $adminToken
    $items = Get-SqlValue "SELECT CONCAT((SELECT CONCAT(ItemName, '/', RequiredQuantity, '/', CAST(IsActive AS int), '/', CAST(IsDeleted AS int)) FROM Donor.EventItem WHERE ItemId = $chairs), '|', (SELECT CAST(IsDeleted AS int) FROM Donor.EventItem WHERE ItemId = $tables), '|', (SELECT COUNT(*) FROM Donor.EventItem WHERE EventId = $eventA AND ItemName = 'Candles' AND IsDeleted = 0), '|', (SELECT CONCAT(StatusId, '/', UpdatedBy) FROM Donor.Event WHERE EventId = $eventA))"
    Add-Case 'D2-E08' 'Update as Admin A (past dates allowed on edit, Active): Chairs renamed and deactivated, Tables missing from the list is removed (soft), Candles added' "200 Updated Successfully., Folding Chairs/50/0/0|1|1|2/$adminA" "$($r.Status) $($r.Message), $items" ($r.Status -eq 200 -and $r.Message -eq 'Updated Successfully.' -and $items -eq "Folding Chairs/50/0/0|1|1|2/$adminA")

    $l = Invoke-Api 'GET' "Event/GetList?search=E2E%20Feast%20$tag&statusId=3" $null $adminToken
    $stored = Get-SqlValue "SELECT StatusId FROM Donor.Event WHERE EventId = $eventA"
    $g = Invoke-Api 'GET' "Event/GetById?eventId=$eventA" $null $adminToken
    Add-Case 'D2-E09' 'An Active event past its end date is shown as Completed (list filter 3, displayStatusId 3) and nothing is written (stored status stays 2)' '200 1 row status 3; stored 2; get 2/3' "$($l.Status) $($l.Data.totalCount) $(@($l.Data.items)[0].statusId); stored $stored; get $($g.Data.statusId)/$($g.Data.displayStatusId)" ($l.Status -eq 200 -and $l.Data.totalCount -eq 1 -and @($l.Data.items)[0].statusId -eq 3 -and $stored -eq '2' -and $g.Data.statusId -eq 2 -and $g.Data.displayStatusId -eq 3)

    $bad = [ordered]@{}; foreach ($k in $upd.Keys) { $bad[$k] = $upd[$k] }; $bad.items = @([ordered]@{ itemId = [int]$itemB; itemName = 'Not Mine'; requiredQuantity = 1; isActive = $true })
    $r = Invoke-Api 'PUT' 'Event/Update' $bad $adminToken
    $after = Get-SqlValue "SELECT ItemName FROM Donor.EventItem WHERE ItemId = $itemB"
    Add-Case 'D2-E10' 'Update with the item id of another event' '422 The Items Of The Event Are Not Valid., the other item unchanged' "$($r.Status) $($r.Message), $after" ($r.Status -eq 422 -and $r.Message -eq 'The Items Of The Event Are Not Valid.' -and $after -ne 'Not Mine')

    $r = Invoke-Api 'PUT' 'Event/Update' $upd $adminBToken
    $dl = Invoke-Api 'DELETE' "Event/Delete?eventId=$eventA" $null $adminBToken
    $ren = [ordered]@{}; foreach ($k in $upd.Keys) { $ren[$k] = $upd[$k] }; $ren.eventName = "E2E Concert $tag"
    $c = Invoke-Api 'PUT' 'Event/Update' $ren $adminToken
    Add-Case 'D2-E11' 'Update and delete of event A as Admin B; rename event A to the name of another event of A' '404; 404; 409' "$($r.Status); $($dl.Status); $($c.Status)" ($r.Status -eq 404 -and $dl.Status -eq 404 -and $c.Status -eq 409)

    $l = Invoke-Api 'GET' "Event/GetList?search=E2E%20&pageSize=100&sortBy=name" $null $adminToken
    $names = @($l.Data.items | ForEach-Object { $_.eventName })
    $range = Invoke-Api 'GET' "Event/GetList?search=E2E%20&dateFrom=$(& $day 1)&dateTo=$(& $day 30)" $null $adminToken
    $badRange = Invoke-Api 'GET' "Event/GetList?dateFrom=$(& $day 5)&dateTo=$(& $day 1)" $null $adminToken
    Add-Case 'D2-E12' 'Event list of Admin A: only organisation A, sorted by name; the start-date range; a range that ends before it starts' "200 [E2E Concert $tag, E2E Feast $tag]; 1 (Concert); 400" "$($l.Status) [$($names -join ', ')] items=$(@($l.Data.items)[0].itemCount); $($range.Data.totalCount); $($badRange.Status)" ($l.Status -eq 200 -and ($names -join ',') -eq "E2E Concert $tag,E2E Feast $tag" -and $range.Data.totalCount -eq 1 -and @($range.Data.items)[0].eventId -eq $eventPlain -and $badRange.Status -eq 400)

    $g1 = Invoke-Upload 'Event/UploadImage' @{ eventId = $eventA } 'cover.gif' $gif $adminToken
    $g2 = Invoke-Upload 'Event/UploadImage' @{ eventId = $eventA } 'cover.png' $large $adminToken
    $g3 = Invoke-Upload 'Event/UploadImage' @{ eventId = $eventA } 'cover.png' $jpeg $adminToken
    $g4 = Invoke-Upload 'Event/UploadImage' @{ eventId = $eventA } 'cover.png' $png $adminBToken
    $g5 = Invoke-Upload 'Event/UploadImage' @{ eventId = $eventA } 'cover.png' $png $donorToken
    Add-Case 'D2-E13' 'Image upload: a GIF; above 1 MB; a JPEG named .png; as Admin B (another organisation); as a Donor; no file left' '400 Upload A PNG Or JPG Image.; 400; 400; 404; 403; 0 files' "$($g1.Status) $(@(($g1.Raw | ConvertFrom-Json).errors)[0].message); $($g2.Status); $($g3.Status); $($g4.Status); $($g5.Status); $((Get-EventFiles $eventA).Count) files" ($g1.Status -eq 400 -and $g1.Raw -match 'Upload A PNG Or JPG Image\.' -and $g2.Status -eq 400 -and $g3.Status -eq 400 -and $g4.Status -eq 404 -and $g5.Status -eq 403 -and (Get-EventFiles $eventA).Count -eq 0)

    $u = Invoke-Upload 'Event/UploadImage' @{ eventId = $eventA } '../../evil name.PNG' $png $adminToken
    $imageId = [int]$u.Data.eventImageId
    $stored = Get-SqlValue "SELECT FileName FROM Donor.EventImage WHERE EventImageId = $imageId"
    $f = Get-File "Event/GetImage?eventId=$eventA&imageId=$imageId" $adminToken
    $fb = Get-File "Event/GetImage?eventId=$eventA&imageId=$imageId" $adminBToken
    Add-Case 'D2-E14' 'Upload a PNG as Admin A: 201, stored as {eventId}_{guid}.png (never the client name), the file on disk; GetImage as A answers the bytes, as B 404' "201; $($eventA)_<guid>.png; 1 file; 200 image/png same bytes; 404" "$($u.Status) id=$imageId; $stored; $((Get-EventFiles $eventA).Count) file; $($f.Status) $($f.ContentType) same=$(([Convert]::ToBase64String($f.Bytes) -eq [Convert]::ToBase64String($png))); $($fb.Status)" ($u.Status -eq 201 -and $imageId -gt 0 -and $stored -match "^$($eventA)_[0-9a-f]{32}\.png$" -and (Get-EventFiles $eventA).Count -eq 1 -and $f.Status -eq 200 -and $f.ContentType -eq 'image/png' -and ([Convert]::ToBase64String($f.Bytes) -eq [Convert]::ToBase64String($png)) -and $fb.Status -eq 404)

    $more = @(1..4 | ForEach-Object { (Invoke-Upload 'Event/UploadImage' @{ eventId = $eventA } "c$_.jpg" $jpeg $adminToken).Status })
    $sixth = Invoke-Upload 'Event/UploadImage' @{ eventId = $eventA } 'c6.jpeg' $jpeg $adminToken
    $g = Invoke-Api 'GET' "Event/GetById?eventId=$eventA" $null $adminToken
    $order = (@($g.Data.images) | ForEach-Object { $_.sortOrder }) -join ','
    Add-Case 'D2-E15' 'Four more images (JPEG) reach the limit of 5; the sixth is refused and its file removed again' '201 x4; 422 An Event Can Have At Most 5 Images.; 5 files; sort 1..5' "$($more -join ','); $($sixth.Status) $($sixth.Message); $((Get-EventFiles $eventA).Count) files; sort $order" (($more -join ',') -eq '201,201,201,201' -and $sixth.Status -eq 422 -and $sixth.Message -eq 'An Event Can Have At Most 5 Images.' -and (Get-EventFiles $eventA).Count -eq 5 -and $order -eq '1,2,3,4,5')

    $db = Invoke-Api 'DELETE' "Event/DeleteImage?eventId=$eventA&imageId=$imageId" $null $adminBToken
    $da = Invoke-Api 'DELETE' "Event/DeleteImage?eventId=$eventA&imageId=$imageId" $null $adminToken
    $again = Invoke-Api 'DELETE' "Event/DeleteImage?eventId=$eventA&imageId=$imageId" $null $adminToken
    $gone = Get-File "Event/GetImage?eventId=$eventA&imageId=$imageId" $adminToken
    $onDisk = Test-Path (Join-Path $imageFolder $stored)
    Add-Case 'D2-E16' 'Delete an image as Admin B; as Admin A (row then file); again; GetImage of the deleted image' '404; 200 Deleted Successfully., file gone; 404; 404' "$($db.Status); $($da.Status) $($da.Message) onDisk=$onDisk; $($again.Status); $($gone.Status)" ($db.Status -eq 404 -and $da.Status -eq 200 -and $da.Message -eq 'Deleted Successfully.' -and -not $onDisk -and $again.Status -eq 404 -and $gone.Status -eq 404 -and (Get-EventFiles $eventA).Count -eq 4)

    $p = Invoke-Api 'GET' 'Event/GetPicker' $null $adminToken
    $picked = @($p.Data | ForEach-Object { $_.eventId })
    Add-Case 'D2-E17' 'Event picker of Admin A: the fund-raising event of A, not the plain event, not the event of B' "200 contains $eventA only" "$($p.Status) [$($picked -join ',')]" ($p.Status -eq 200 -and $picked -contains $eventA -and -not ($picked -contains $eventPlain) -and -not ($picked -contains $eventB))

    $r = Invoke-Api 'DELETE' "Event/Delete?eventId=$eventA" $null $adminToken
    $row = Get-SqlValue "SELECT CONCAT(CAST(IsDeleted AS int), '|', DeletedBy, '|', (SELECT COUNT(*) FROM Donor.EventItem WHERE EventId = $eventA AND IsDeleted = 0)) FROM Donor.Event WHERE EventId = $eventA"
    $g = Invoke-Api 'GET' "Event/GetById?eventId=$eventA" $null $adminToken
    $again = Invoke-Api 'DELETE' "Event/Delete?eventId=$eventA" $null $adminToken
    $p0 = @((Invoke-Api 'GET' 'Event/GetPicker' $null $adminToken).Data | ForEach-Object { $_.eventId })
    $p1 = @((Invoke-Api 'GET' 'Event/GetPicker?includeDeleted=true' $null $adminToken).Data | Where-Object { $_.eventId -eq $eventA })
    $f = Get-File "Event/GetImage?eventId=$eventA&imageId=$([int](Get-SqlValue "SELECT MIN(EventImageId) FROM Donor.EventImage WHERE EventId = $eventA"))" $adminToken
    Add-Case 'D2-E18' 'Delete event A (soft; items stay); GetById; delete again; picker without and with deleted events; an image of the deleted event' "200, 1|$adminA|2; 404; 404; absent, present deleted; 404" "$($r.Status) $($r.Message), $row; $($g.Status); $($again.Status); $(-not ($p0 -contains $eventA)), $($p1.Count) $($p1[0].isDeleted); $($f.Status)" ($r.Status -eq 200 -and $r.Message -eq 'Deleted Successfully.' -and $row -eq "1|$adminA|2" -and $g.Status -eq 404 -and $again.Status -eq 404 -and -not ($p0 -contains $eventA) -and $p1.Count -eq 1 -and $p1[0].isDeleted -eq $true -and $f.Status -eq 404)
    #endregion

    #region Category
    $global = Get-SqlValue "SELECT CONCAT(CategoryId, '|', CategoryName, '|', CAST(ISNULL(IsDeleted, 0) AS int), '|', CONVERT(varchar(23), ISNULL(LastUpdatedOn, '19000101'), 121)) FROM Donor.OrgDonationPurposeCategory WHERE OrgId = -1"
    $globalId = [int]$global.Split('|')[0]

    $r = Invoke-Api 'GET' 'Category/GetList' $null ''
    $d = Invoke-Api 'GET' 'Category/GetList' $null $donorToken
    $s = Invoke-Api 'GET' 'Category/GetPicker' $null $saToken
    Add-Case 'D2-C01' 'Category list without a token; as a Donor; picker as the SuperAdmin' '401; 403; 403' "$($r.Status); $($d.Status); $($s.Status)" ($r.Status -eq 401 -and $d.Status -eq 403 -and $s.Status -eq 403)

    $r = Invoke-Api 'GET' 'Category/GetList?pageSize=100' $null $adminToken
    $rows = @($r.Data.items)
    Add-Case 'D2-C02' 'Category list of a new organisation: only the global "General", read-only' '200 1 General isGlobal' "$($r.Status) $($r.Data.totalCount) $($rows[0].categoryName) $($rows[0].isGlobal)" ($r.Status -eq 200 -and $r.Data.totalCount -eq 1 -and $rows[0].categoryId -eq $globalId -and $rows[0].isGlobal -eq $true)

    $c1 = Invoke-Api 'POST' 'Category/Create' @{ categoryName = "  E2E Books $tag  " } $adminToken
    $cat1 = [int]$c1.Data.categoryId
    $c2 = Invoke-Api 'POST' 'Category/Create' @{ categoryName = "E2E Fund #2 $tag & More" } $adminToken
    $cat2 = [int]$c2.Data.categoryId
    $stored = Get-SqlValue "SELECT CONCAT(CategoryName, '|', OrgId, '|', CAST(IsDeleted AS int)) FROM Donor.OrgDonationPurposeCategory WHERE CategoryId = $cat1"
    $e = Invoke-Api 'POST' 'Category/Create' @{ categoryName = '   ' } $adminToken
    Add-Case 'D2-C03' 'Create categories as Admin A (trimmed; spaces, digits and symbols allowed); an empty name' "201, 201, E2E Books $tag|$orgA|0; 400 Category Name Is Required." "$($c1.Status), $($c2.Status), $stored; $($e.Status) $(@($e.Body.errors)[0].message)" ($c1.Status -eq 201 -and $c1.Message -eq 'Saved Successfully.' -and $c2.Status -eq 201 -and $stored -eq "E2E Books $tag|$orgA|0" -and $e.Status -eq 400 -and @($e.Body.errors)[0].message -eq 'Category Name Is Required.')

    $r = Invoke-Api 'POST' 'Category/Create' @{ categoryName = "e2e BOOKS $tag" } $adminToken
    $gn = Invoke-Api 'POST' 'Category/Create' @{ categoryName = 'general' } $adminToken
    $b = Invoke-Api 'POST' 'Category/Create' @{ categoryName = "E2E Books $tag" } $adminBToken
    $catB = [int]$b.Data.categoryId
    Add-Case 'D2-C04' 'Create the same name in another case; the name of the global category; the same name in organisation B' '409 Could Not Save, Category Already Exists.; 409; 201' "$($r.Status) $($r.Message); $($gn.Status); $($b.Status)" ($r.Status -eq 409 -and $r.Message -eq 'Could Not Save, Category Already Exists.' -and $gn.Status -eq 409 -and $b.Status -eq 201)

    $r = Invoke-Api 'PUT' 'Category/Update' @{ categoryId = $cat1; categoryName = "E2E Books And Bibles $tag" } $adminToken
    $same = Invoke-Api 'PUT' 'Category/Update' @{ categoryId = $cat1; categoryName = "e2e books and bibles $tag" } $adminToken
    $clash = Invoke-Api 'PUT' 'Category/Update' @{ categoryId = $cat1; categoryName = "E2E Fund #2 $tag & More" } $adminToken
    $stored = Get-SqlValue "SELECT CategoryName FROM Donor.OrgDonationPurposeCategory WHERE CategoryId = $cat1"
    Add-Case 'D2-C05' 'Rename as Admin A; its own name in another case; the name of another category of A' "200 Updated Successfully.; 200; 409 Could Not Update, Category Already Exists.; e2e books and bibles $tag" "$($r.Status) $($r.Message); $($same.Status); $($clash.Status) $($clash.Message); $stored" ($r.Status -eq 200 -and $r.Message -eq 'Updated Successfully.' -and $same.Status -eq 200 -and $clash.Status -eq 409 -and $clash.Message -eq 'Could Not Update, Category Already Exists.' -and $stored -eq "e2e books and bibles $tag")

    $gu = Invoke-Api 'PUT' 'Category/Update' @{ categoryId = $globalId; categoryName = "E2E General $tag" } $adminToken
    $gd = Invoke-Api 'DELETE' "Category/Delete?categoryId=$globalId" $null $adminToken
    $gg = Invoke-Api 'GET' "Category/GetById?categoryId=$globalId" $null $adminToken
    $globalAfter = Get-SqlValue "SELECT CONCAT(CategoryId, '|', CategoryName, '|', CAST(ISNULL(IsDeleted, 0) AS int), '|', CONVERT(varchar(23), ISNULL(LastUpdatedOn, '19000101'), 121)) FROM Donor.OrgDonationPurposeCategory WHERE OrgId = -1"
    Add-Case 'D2-C06' 'The global category: update and delete refused, read allowed, the row unchanged' '404; 404; 200 isGlobal; unchanged' "$($gu.Status); $($gd.Status); $($gg.Status) $($gg.Data.isGlobal); $($globalAfter -eq $global)" ($gu.Status -eq 404 -and $gd.Status -eq 404 -and $gg.Status -eq 200 -and $gg.Data.isGlobal -eq $true -and $globalAfter -eq $global)

    $xu = Invoke-Api 'PUT' 'Category/Update' @{ categoryId = $cat1; categoryName = "E2E Taken $tag" } $adminBToken
    $xd = Invoke-Api 'DELETE' "Category/Delete?categoryId=$cat1" $null $adminBToken
    $xg = Invoke-Api 'GET' "Category/GetById?categoryId=$cat1" $null $adminBToken
    $xl = Invoke-Api 'GET' 'Category/GetList?pageSize=100&includeDeleted=true' $null $adminBToken
    $legacy = Get-SqlValue 'SELECT TOP (1) CategoryId FROM Donor.OrgDonationPurposeCategory WHERE OrgId > 0 AND ISNULL(IsDeleted, 0) = 0 ORDER BY CategoryId'
    $lg = Invoke-Api 'DELETE' "Category/Delete?categoryId=$legacy" $null $adminToken
    Add-Case 'D2-C07' 'A category of A as Admin B (update, delete, get, list); a legacy category of another organisation deleted as Admin A' '404; 404; 404; not listed (2 rows: B + General); 404' "$($xu.Status); $($xd.Status); $($xg.Status); $($xl.Data.totalCount); $($lg.Status)" ($xu.Status -eq 404 -and $xd.Status -eq 404 -and $xg.Status -eq 404 -and $xl.Data.totalCount -eq 2 -and -not (@($xl.Data.items | ForEach-Object { $_.categoryId }) -contains $cat1) -and $lg.Status -eq 404)

    $r = Invoke-Api 'DELETE' "Category/Delete?categoryId=$cat2" $null $adminToken
    $again = Invoke-Api 'DELETE' "Category/Delete?categoryId=$cat2" $null $adminToken
    $ed = Invoke-Api 'PUT' 'Category/Update' @{ categoryId = $cat2; categoryName = "E2E Revived $tag" } $adminToken
    $without = Invoke-Api 'GET' 'Category/GetList?pageSize=100' $null $adminToken
    $with = Invoke-Api 'GET' 'Category/GetList?pageSize=100&includeDeleted=true' $null $adminToken
    $deletedRow = @($with.Data.items | Where-Object { $_.categoryId -eq $cat2 })
    Add-Case 'D2-C08' 'Delete category 2 (soft); again; rename the deleted one; list without and with deleted rows' '200 Deleted Successfully.; 404; 404; 2 rows; 3 rows, the deleted one isDeleted' "$($r.Status) $($r.Message); $($again.Status); $($ed.Status); $($without.Data.totalCount); $($with.Data.totalCount) $($deletedRow[0].isDeleted)" ($r.Status -eq 200 -and $r.Message -eq 'Deleted Successfully.' -and $again.Status -eq 404 -and $ed.Status -eq 404 -and $without.Data.totalCount -eq 2 -and $with.Data.totalCount -eq 3 -and $deletedRow[0].isDeleted -eq $true)

    $r = Invoke-Api 'POST' 'Category/Create' @{ categoryName = "E2E Fund #2 $tag & More" } $adminToken
    $search = Invoke-Api 'GET' "Category/GetList?search=E2E%20Fund&includeDeleted=true&sortDescending=true" $null $adminToken
    Add-Case 'D2-C09' 'The name of a deleted category can be added again (legacy counted deleted rows, defect 20); search by prefix with deleted rows' '201; 2 rows' "$($r.Status); $($search.Data.totalCount)" ($r.Status -eq 201 -and $search.Data.totalCount -eq 2)

    $p = Invoke-Api 'GET' 'Category/GetPicker' $null $adminToken
    $picked = @($p.Data | ForEach-Object { $_.categoryId })
    Add-Case 'D2-C10' 'Category picker of Admin A: General and the not-deleted categories of A, by name; not the deleted one, not the one of B' "200 3 rows, General first" "$($p.Status) $($picked.Count) [$((@($p.Data) | ForEach-Object { $_.categoryName }) -join ', ')]" ($p.Status -eq 200 -and $picked.Count -eq 3 -and $picked -contains $globalId -and $picked -contains $cat1 -and -not ($picked -contains $cat2) -and -not ($picked -contains $catB))
    #endregion

    # Later slices of phase 2 append their regions here (InHand, Donation, Commitment, Pledge), before the cleanup.
}
finally
{
    #region Cleanup
    $files = Invoke-Sql "SELECT m.FileName FROM Donor.EventImage AS m INNER JOIN Donor.Event AS e ON e.EventId = m.EventId WHERE e.OrgId IN (SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org % $tag')"
    foreach ($file in @($files | Where-Object { $_ -and $_.Trim() })) { $full = Join-Path $imageFolder $file.Trim(); if (Test-Path $full) { Remove-Item $full -Force } }
    $testEvents = @(Invoke-Sql "SELECT e.EventId FROM Donor.Event AS e WHERE e.OrgId IN (SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org % $tag')" | Where-Object { $_ -and $_.Trim() } | ForEach-Object { [int]$_.Trim() })
    foreach ($id in $testEvents) { Get-EventFiles $id | Remove-Item -Force }
    $cleanup = @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @Orgs TABLE (OrganizationId int PRIMARY KEY);
INSERT INTO @Orgs SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org % $tag';
DELETE m FROM Donor.EventImage AS m INNER JOIN Donor.Event AS e ON e.EventId = m.EventId WHERE e.OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE t FROM Donor.EventItem AS t INNER JOIN Donor.Event AS e ON e.EventId = t.EventId WHERE e.OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM Donor.Event WHERE OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM Donor.OrgDonationPurposeCategory WHERE OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE r FROM Donor.Ref_DonorDetails AS r INNER JOIN dbo.UserDetails AS u ON u.UserId = r.DonorId WHERE u.Email LIKE '$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE '$tag.%$domain';
DELETE FROM dbo.Organizations WHERE OrganizationId IN (SELECT OrganizationId FROM @Orgs);
COMMIT TRANSACTION;
SELECT CAST((SELECT COUNT(*) FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org % $tag') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE '$tag.%$domain') + (SELECT COUNT(*) FROM Donor.Event WHERE EventName LIKE 'E2E % $tag') + (SELECT COUNT(*) FROM Donor.OrgDonationPurposeCategory WHERE CategoryName LIKE '%$tag%') + (SELECT COUNT(*) FROM Donor.Event AS e WHERE e.EventId IN ($(if ($testEvents.Count) { $testEvents -join ',' } else { '0' }))) AS varchar(12));
"@
    $left = Get-SqlValue $cleanup
    $leftFiles = 0; foreach ($id in $testEvents) { $leftFiles += (Get-EventFiles $id).Count }
    Add-Case 'D2-99' 'Cleanup: the test organisations, accounts, events (items, images) and categories, and the uploaded event images are removed' '0 rows, 0 files left' "$left rows, $leftFiles files left" ($left -eq '0' -and $leftFiles -eq 0)
    $env:SQLCMDPASSWORD = $null
    $http.Dispose()
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$results | Where-Object { $_.Status -ne 'Pass' } | Format-List Id, Case, Expected, Actual | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
