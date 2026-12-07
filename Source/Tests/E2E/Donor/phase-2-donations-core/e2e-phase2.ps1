# End-to-end checks of Donor phase 2 (slice A: Event, Category; slice B: InHand, Donation; slice C: Commitment, Pledge) against a running Donor API and the development database optionccom_ed.
# Usage (the API must be running; direct: http://localhost:5086, through the gateway: http://localhost:5080/donor):
#   powershell -File e2e-phase2.ps1 [-BaseUrl http://localhost:5086]
# The connection string is read from the user-secrets of the Donor API project (ConnectionStrings:ConnString) and the file root from its
# appsettings.Development.json (ApplicationFilePath:Doc_BasePath); nothing secret is printed or written. The script creates fictional
# organisations and accounts (e-mails ending @e2e.catholicconnect.local, organisation names 'E2E Org ... <tag>', random passwords generated
# here and encrypted with dbo.usp_Password_Encrypt), events, items, images, categories, groups and in-hand donations (cash, gifts, cheques, a
# new donor without a password) of those organisations through the API, and removes
# everything it created, the uploaded event images included, in the finally block. Legacy rows (Event.*, EMS.*, dbo.Event, the legacy rows of
# Donor.Event / Donor.EventItem copied by script 013 and of Donor.OrgDonationPurposeCategory) are only read.
# One region per controller; later slices of phase 2 append their regions before the cleanup and extend the cleanup with their rows.
param([string]$BaseUrl = 'http://localhost:5086')

$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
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
    Add-Case 'D2-00' 'Setup: the Admins of organisations A and B and a donor of A sign in; the retired SuperAdmin account gets no token (script 070)' 'three tokens; no SuperAdmin token' "sa=$([bool]$saToken) admin=$([bool]$adminToken) adminB=$([bool]$adminBToken) donor=$([bool]$donorToken)" (-not [bool]$saToken -and [bool]$adminToken -and [bool]$adminBToken -and [bool]$donorToken)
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
    Add-Case 'D2-E02' 'Event list without a token; as a Donor; as the retired SuperAdmin (no token)' '401; 403; 401' "$($r.Status); $($d.Status); $($s.Status)" ($r.Status -eq 401 -and $d.Status -eq 403 -and $s.Status -eq 401)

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
    Add-Case 'D2-E04' 'Create the event as Admin A: 201 with a new id above the copied ids; organisation and creator from the token; 2 active items' "201 Saved successfully., $orgA|$adminA|1|2500.50|09:00:00|2" "$($r.Status) $($r.Message) id=$eventA, $row" ($r.Status -eq 201 -and $r.Message -eq 'Saved successfully.' -and $eventA -gt 72 -and $row -eq "$orgA|$adminA|1|2500.50|09:00:00|2")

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
    Add-Case 'D2-E08' 'Update as Admin A (past dates allowed on edit, Active): Chairs renamed and deactivated, Tables missing from the list is removed (soft), Candles added' "200 Updated successfully., Folding Chairs/50/0/0|1|1|2/$adminA" "$($r.Status) $($r.Message), $items" ($r.Status -eq 200 -and $r.Message -eq 'Updated successfully.' -and $items -eq "Folding Chairs/50/0/0|1|1|2/$adminA")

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
    Add-Case 'D2-E16' 'Delete an image as Admin B; as Admin A (row then file); again; GetImage of the deleted image' '404; 200 Deleted successfully., file gone; 404; 404' "$($db.Status); $($da.Status) $($da.Message) onDisk=$onDisk; $($again.Status); $($gone.Status)" ($db.Status -eq 404 -and $da.Status -eq 200 -and $da.Message -eq 'Deleted successfully.' -and -not $onDisk -and $again.Status -eq 404 -and $gone.Status -eq 404 -and (Get-EventFiles $eventA).Count -eq 4)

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
    Add-Case 'D2-E18' 'Delete event A (soft; items stay); GetById; delete again; picker without and with deleted events; an image of the deleted event' "200, 1|$adminA|2; 404; 404; absent, present deleted; 404" "$($r.Status) $($r.Message), $row; $($g.Status); $($again.Status); $(-not ($p0 -contains $eventA)), $($p1.Count) $($p1[0].isDeleted); $($f.Status)" ($r.Status -eq 200 -and $r.Message -eq 'Deleted successfully.' -and $row -eq "1|$adminA|2" -and $g.Status -eq 404 -and $again.Status -eq 404 -and -not ($p0 -contains $eventA) -and $p1.Count -eq 1 -and $p1[0].isDeleted -eq $true -and $f.Status -eq 404)
    #endregion

    #region Category
    $global = Get-SqlValue "SELECT CONCAT(CategoryId, '|', CategoryName, '|', CAST(ISNULL(IsDeleted, 0) AS int), '|', CONVERT(varchar(23), ISNULL(LastUpdatedOn, '19000101'), 121)) FROM Donor.OrgDonationPurposeCategory WHERE OrgId = -1"
    $globalId = [int]$global.Split('|')[0]

    $r = Invoke-Api 'GET' 'Category/GetList' $null ''
    $d = Invoke-Api 'GET' 'Category/GetList' $null $donorToken
    $s = Invoke-Api 'GET' 'Category/GetPicker' $null $saToken
    Add-Case 'D2-C01' 'Category list without a token; as a Donor; picker as the retired SuperAdmin (no token)' '401; 403; 401' "$($r.Status); $($d.Status); $($s.Status)" ($r.Status -eq 401 -and $d.Status -eq 403 -and $s.Status -eq 401)

    $r = Invoke-Api 'GET' 'Category/GetList?pageSize=100' $null $adminToken
    $rows = @($r.Data.items)
    Add-Case 'D2-C02' 'Category list of a new organisation: only the global "General", read-only' '200 1 General isGlobal' "$($r.Status) $($r.Data.totalCount) $($rows[0].categoryName) $($rows[0].isGlobal)" ($r.Status -eq 200 -and $r.Data.totalCount -eq 1 -and $rows[0].categoryId -eq $globalId -and $rows[0].isGlobal -eq $true)

    $c1 = Invoke-Api 'POST' 'Category/Create' @{ categoryName = "  E2E Books $tag  " } $adminToken
    $cat1 = [int]$c1.Data.categoryId
    $c2 = Invoke-Api 'POST' 'Category/Create' @{ categoryName = "E2E Fund #2 $tag & More" } $adminToken
    $cat2 = [int]$c2.Data.categoryId
    $stored = Get-SqlValue "SELECT CONCAT(CategoryName, '|', OrgId, '|', CAST(IsDeleted AS int)) FROM Donor.OrgDonationPurposeCategory WHERE CategoryId = $cat1"
    $e = Invoke-Api 'POST' 'Category/Create' @{ categoryName = '   ' } $adminToken
    Add-Case 'D2-C03' 'Create categories as Admin A (trimmed; spaces, digits and symbols allowed); an empty name' "201, 201, E2E Books $tag|$orgA|0; 400 Category Name Is Required." "$($c1.Status), $($c2.Status), $stored; $($e.Status) $(@($e.Body.errors)[0].message)" ($c1.Status -eq 201 -and $c1.Message -eq 'Saved successfully.' -and $c2.Status -eq 201 -and $stored -eq "E2E Books $tag|$orgA|0" -and $e.Status -eq 400 -and @($e.Body.errors)[0].message -eq 'Category Name Is Required.')

    $r = Invoke-Api 'POST' 'Category/Create' @{ categoryName = "e2e BOOKS $tag" } $adminToken
    $gn = Invoke-Api 'POST' 'Category/Create' @{ categoryName = 'general' } $adminToken
    $b = Invoke-Api 'POST' 'Category/Create' @{ categoryName = "E2E Books $tag" } $adminBToken
    $catB = [int]$b.Data.categoryId
    Add-Case 'D2-C04' 'Create the same name in another case; the name of the global category; the same name in organisation B' '409 Could Not Save, Category Already Exists.; 409; 201' "$($r.Status) $($r.Message); $($gn.Status); $($b.Status)" ($r.Status -eq 409 -and $r.Message -eq 'Could Not Save, Category Already Exists.' -and $gn.Status -eq 409 -and $b.Status -eq 201)

    $r = Invoke-Api 'PUT' 'Category/Update' @{ categoryId = $cat1; categoryName = "E2E Books And Bibles $tag" } $adminToken
    $same = Invoke-Api 'PUT' 'Category/Update' @{ categoryId = $cat1; categoryName = "e2e books and bibles $tag" } $adminToken
    $clash = Invoke-Api 'PUT' 'Category/Update' @{ categoryId = $cat1; categoryName = "E2E Fund #2 $tag & More" } $adminToken
    $stored = Get-SqlValue "SELECT CategoryName FROM Donor.OrgDonationPurposeCategory WHERE CategoryId = $cat1"
    Add-Case 'D2-C05' 'Rename as Admin A; its own name in another case; the name of another category of A' "200 Updated successfully.; 200; 409 Could Not Update, Category Already Exists.; e2e books and bibles $tag" "$($r.Status) $($r.Message); $($same.Status); $($clash.Status) $($clash.Message); $stored" ($r.Status -eq 200 -and $r.Message -eq 'Updated successfully.' -and $same.Status -eq 200 -and $clash.Status -eq 409 -and $clash.Message -eq 'Could Not Update, Category Already Exists.' -and $stored -eq "e2e books and bibles $tag")

    $gu = Invoke-Api 'PUT' 'Category/Update' @{ categoryId = $globalId; categoryName = "E2E General $tag" } $adminToken
    $gd = Invoke-Api 'PUT' 'Category/ChangeStatus' @{ categoryId = $globalId; isActive = $false } $adminToken
    $gx = Invoke-Api 'DELETE' "Category/Delete?categoryId=$globalId" $null $adminToken
    $gg = Invoke-Api 'GET' "Category/GetById?categoryId=$globalId" $null $adminToken
    $globalAfter = Get-SqlValue "SELECT CONCAT(CategoryId, '|', CategoryName, '|', CAST(ISNULL(IsDeleted, 0) AS int), '|', CONVERT(varchar(23), ISNULL(LastUpdatedOn, '19000101'), 121)) FROM Donor.OrgDonationPurposeCategory WHERE OrgId = -1"
    Add-Case 'D2-C06' 'The global category: update, deactivate and delete refused, read allowed, the row unchanged' '404; 404; 404; 200 isGlobal; unchanged' "$($gu.Status); $($gd.Status); $($gx.Status); $($gg.Status) $($gg.Data.isGlobal); $($globalAfter -eq $global)" ($gu.Status -eq 404 -and $gd.Status -eq 404 -and $gx.Status -eq 404 -and $gg.Status -eq 200 -and $gg.Data.isGlobal -eq $true -and $globalAfter -eq $global)

    $xu = Invoke-Api 'PUT' 'Category/Update' @{ categoryId = $cat1; categoryName = "E2E Taken $tag" } $adminBToken
    $xd = Invoke-Api 'PUT' 'Category/ChangeStatus' @{ categoryId = $cat1; isActive = $false } $adminBToken
    $xx = Invoke-Api 'DELETE' "Category/Delete?categoryId=$cat1" $null $adminBToken
    $xg = Invoke-Api 'GET' "Category/GetById?categoryId=$cat1" $null $adminBToken
    $xl = Invoke-Api 'GET' 'Category/GetList?pageSize=100' $null $adminBToken
    $legacy = Get-SqlValue 'SELECT TOP (1) CategoryId FROM Donor.OrgDonationPurposeCategory WHERE OrgId > 0 AND ISNULL(IsDeleted, 0) = 0 ORDER BY CategoryId'
    $lg = Invoke-Api 'PUT' 'Category/ChangeStatus' @{ categoryId = $legacy; isActive = $false } $adminToken
    Add-Case 'D2-C07' 'A category of A as Admin B (update, deactivate, delete, get, list); a legacy category of another organisation deactivated as Admin A' '404; 404; 404; 404; not listed (2 rows: B + General); 404' "$($xu.Status); $($xd.Status); $($xx.Status); $($xg.Status); $($xl.Data.totalCount); $($lg.Status)" ($xu.Status -eq 404 -and $xd.Status -eq 404 -and $xx.Status -eq 404 -and $xg.Status -eq 404 -and $xl.Data.totalCount -eq 2 -and -not (@($xl.Data.items | ForEach-Object { $_.categoryId }) -contains $cat1) -and $lg.Status -eq 404)

    $r = Invoke-Api 'PUT' 'Category/ChangeStatus' @{ categoryId = $cat2; isActive = $false } $adminToken
    $again = Invoke-Api 'PUT' 'Category/ChangeStatus' @{ categoryId = $cat2; isActive = $false } $adminToken
    $ed = Invoke-Api 'PUT' 'Category/Update' @{ categoryId = $cat2; categoryName = "E2E Revived $tag" } $adminToken
    $with = Invoke-Api 'GET' 'Category/GetList?pageSize=100' $null $adminToken
    $inactiveRow = @($with.Data.items | Where-Object { $_.categoryId -eq $cat2 })
    $flags = Get-SqlValue "SELECT CONCAT(CAST(IsActive AS int), '|', CAST(ISNULL(IsDeleted, 0) AS int), '|', CategoryName) FROM Donor.OrgDonationPurposeCategory WHERE CategoryId = $cat2"
    Add-Case 'D2-C08' 'Deactivate category 2 (status only, owner review 2026-12-02); again (no change); rename the Inactive one; the list shows every row with its status' "200 Deactivated Successfully.; 200; 200 Updated successfully.; 3 rows, the Inactive one isActive false; 0|0|E2E Revived $tag" "$($r.Status) $($r.Message); $($again.Status); $($ed.Status) $($ed.Message); $($with.Data.totalCount) $($inactiveRow[0].isActive); $flags" ($r.Status -eq 200 -and $r.Message -eq 'Deactivated Successfully.' -and $again.Status -eq 200 -and $ed.Status -eq 200 -and $ed.Message -eq 'Updated successfully.' -and $with.Data.totalCount -eq 3 -and $inactiveRow[0].isActive -eq $false -and $flags -eq "0|0|E2E Revived $tag")

    $dup = Invoke-Api 'POST' 'Category/Create' @{ categoryName = "e2e revived $tag" } $adminToken
    $on = Invoke-Api 'PUT' 'Category/ChangeStatus' @{ categoryId = $cat2; isActive = $true } $adminToken
    $off = Invoke-Api 'PUT' 'Category/ChangeStatus' @{ categoryId = $cat2; isActive = $false } $adminToken
    $r = Invoke-Api 'POST' 'Category/Create' @{ categoryName = "E2E Delete Me $tag" } $adminToken
    $cat3 = [int]$r.Data.categoryId
    $del = Invoke-Api 'DELETE' "Category/Delete?categoryId=$cat3" $null $adminToken
    $delAgain = Invoke-Api 'DELETE' "Category/Delete?categoryId=$cat3" $null $adminToken
    $delStatus = Invoke-Api 'PUT' 'Category/ChangeStatus' @{ categoryId = $cat3; isActive = $true } $adminToken
    $delGet = Invoke-Api 'GET' "Category/GetById?categoryId=$cat3" $null $adminToken
    $after = Invoke-Api 'GET' 'Category/GetList?pageSize=100' $null $adminToken
    $reuse = Invoke-Api 'POST' 'Category/Create' @{ categoryName = "E2E Delete Me $tag" } $adminToken
    $null = Invoke-Api 'DELETE' "Category/Delete?categoryId=$([int]$reuse.Data.categoryId)" $null $adminToken
    $bad = Invoke-Api 'PUT' 'Category/ChangeStatus' @{ categoryId = 0; isActive = $true } $adminToken
    Add-Case 'D2-C09' 'The name of an Inactive category is still taken; Activate and Deactivate it again; Delete a category (soft); again; status and get of the deleted one; the list leaves it out; its name is free again; no category' "409 Could Not Save, Category Already Exists.; 200 Activated Successfully.; 200; 201; 200 Deleted successfully.; 404; 404; 404; 3 rows; 201; 400" "$($dup.Status) $($dup.Message); $($on.Status) $($on.Message); $($off.Status); $($r.Status); $($del.Status) $($del.Message); $($delAgain.Status); $($delStatus.Status); $($delGet.Status); $($after.Data.totalCount); $($reuse.Status); $($bad.Status)" ($dup.Status -eq 409 -and $dup.Message -eq 'Could Not Save, Category Already Exists.' -and $on.Status -eq 200 -and $on.Message -eq 'Activated Successfully.' -and $off.Status -eq 200 -and $r.Status -eq 201 -and $del.Status -eq 200 -and $del.Message -eq 'Deleted successfully.' -and $delAgain.Status -eq 404 -and $delStatus.Status -eq 404 -and $delGet.Status -eq 404 -and $after.Data.totalCount -eq 3 -and -not (@($after.Data.items | ForEach-Object { $_.categoryId }) -contains $cat3) -and $reuse.Status -eq 201 -and $bad.Status -eq 400)

    $p = Invoke-Api 'GET' 'Category/GetPicker' $null $adminToken
    $picked = @($p.Data | ForEach-Object { $_.categoryId })
    Add-Case 'D2-C10' 'Category picker of Admin A: General and the Active categories of A, by name; not the Inactive one, not the deleted one, not the one of B' "200 2 rows, General first" "$($p.Status) $($picked.Count) [$((@($p.Data) | ForEach-Object { $_.categoryName }) -join ', ')]" ($p.Status -eq 200 -and $picked.Count -eq 2 -and $picked -contains $globalId -and $picked -contains $cat1 -and -not ($picked -contains $cat2) -and -not ($picked -contains $cat3) -and -not ($picked -contains $catB))
    #endregion

    #region InHand
    $donorId = [int](Get-SqlValue "SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.donor)'")
    $group = Get-SqlValue @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
INSERT INTO Donor.GroupsDetails (GroupName, CreatedBy, CreatedDate, OrgId, IsDeleted, IsFamilyGroup, IsOptionCGroup) VALUES ('E2E Family $tag', $donorId, GETDATE(), $orgA, 0, 1, 0), ('E2E Friends $tag', $adminBId, GETDATE(), $orgB, 0, 0, 0);
DECLARE @GA int = (SELECT GroupId FROM Donor.GroupsDetails WHERE GroupName = 'E2E Family $tag'), @GB int = (SELECT GroupId FROM Donor.GroupsDetails WHERE GroupName = 'E2E Friends $tag');
INSERT INTO Donor.DonorGroupMembers (GroupId, DonorId, IsGroupAdmin, StatusId, InvitedDate, AcceptedDate, IsDeleted, Email, InvitedBy, IsSuperAdmin) VALUES
 (@GA, $donorId, 1, 2, GETDATE(), GETDATE(), 0, '$($mail.donor)', $donorId, 1), (@GB, $adminBId, 1, 2, GETDATE(), GETDATE(), 0, '$($mail.adminB)', $adminBId, 1);
COMMIT TRANSACTION;
SELECT CONCAT(@GA, '|', @GB);
"@
    $groupA = [int]$group.Split('|')[0]; $groupB = [int]$group.Split('|')[1]

    $giftForm = [ordered]@{ eventName = "E2E Gifts $tag"; description = 'Fictional in-kind event'; startDate = (& $day 3); startTime = '10:00:00'; endDate = (& $day 4); endTime = '12:00:00'; location = 'Parish Hall'; isFundRaising = $true; targetAmount = 1000; statusId = 2; isGlobalShare = $false
        items = @([ordered]@{ itemName = 'Blankets'; requiredQuantity = 50; isActive = $true }, [ordered]@{ itemName = 'Rice Bags'; requiredQuantity = 20; isActive = $true }, [ordered]@{ itemName = 'Retired Item'; requiredQuantity = 5; isActive = $false }) }
    $giftEvent = [int](Invoke-Api 'POST' 'Event/Create' $giftForm $adminToken).Data.eventId
    $plainForm = [ordered]@{}; foreach ($k in $giftForm.Keys) { $plainForm[$k] = $giftForm[$k] }; $plainForm.eventName = "E2E Plain $tag"; $plainForm.items = @()
    $plainEvent = [int](Invoke-Api 'POST' 'Event/Create' $plainForm $adminToken).Data.eventId
    $otherForm = [ordered]@{}; foreach ($k in $giftForm.Keys) { $otherForm[$k] = $giftForm[$k] }; $otherForm.eventName = "E2E Other $tag"; $otherForm.items = @([ordered]@{ itemName = 'Lamps'; requiredQuantity = 3; isActive = $true })
    $otherEvent = [int](Invoke-Api 'POST' 'Event/Create' $otherForm $adminToken).Data.eventId
    $nfForm = [ordered]@{}; foreach ($k in $giftForm.Keys) { $nfForm[$k] = $giftForm[$k] }; $nfForm.eventName = "E2E NoFund $tag"; $nfForm.isFundRaising = $false; $nfForm.targetAmount = 0; $nfForm.items = @()
    $nfEvent = [int](Invoke-Api 'POST' 'Event/Create' $nfForm $adminToken).Data.eventId
    $items = @((Invoke-Api 'GET' "Event/GetById?eventId=$giftEvent" $null $adminToken).Data.items)
    $blankets = [int]($items | Where-Object { $_.itemName -eq 'Blankets' }).itemId; $rice = [int]($items | Where-Object { $_.itemName -eq 'Rice Bags' }).itemId; $retired = [int]($items | Where-Object { $_.itemName -eq 'Retired Item' }).itemId
    $lamps = [int]@((Invoke-Api 'GET' "Event/GetById?eventId=$otherEvent" $null $adminToken).Data.items)[0].itemId
    Add-Case 'D2-H00' 'Setup of slice B: a family group of A with the donor joined, a group of B, events of A (with items, without items, another with items, not fund raising)' 'ids' "groups $groupA/$groupB events $giftEvent/$plainEvent/$otherEvent/$nfEvent items $blankets/$rice/$retired/$lamps" ($groupA -gt 0 -and $groupB -gt 0 -and $giftEvent -gt 0 -and $plainEvent -gt 0 -and $otherEvent -gt 0 -and $nfEvent -gt 0 -and $blankets -gt 0 -and $rice -gt 0 -and $retired -gt 0 -and $lamps -gt 0)

    $r = Invoke-Api 'GET' 'InHand/GetFormData' $null ''
    $d = Invoke-Api 'POST' 'InHand/Create' @{ donorId = $donorId; eventId = $plainEvent; donationTypeId = 1; amount = 5 } $donorToken
    $s = Invoke-Api 'GET' 'InHand/GetFormData' $null $saToken
    Add-Case 'D2-H01' 'In-hand form lists without a token; a save as a Donor; the form lists as the retired SuperAdmin (no token)' '401; 403; 401' "$($r.Status); $($d.Status); $($s.Status)" ($r.Status -eq 401 -and $d.Status -eq 403 -and $s.Status -eq 401)

    $f = Invoke-Api 'GET' 'InHand/GetFormData' $null $adminToken
    $fd = @($f.Data.donors | ForEach-Object { $_.userId }); $fg = @($f.Data.groups | ForEach-Object { $_.groupId }); $fe = @($f.Data.events | ForEach-Object { $_.eventId }); $fc = @($f.Data.categories | ForEach-Object { $_.categoryId })
    Add-Case 'D2-H02' 'Form lists of Admin A: the donor (not the Admin), the group of A (not of B), the fund-raising events of A (not the non-fund-raising one, not B''s), General and the category of A' '200 with those rows' "$($f.Status) donors=$($fd -join ',') groups=$($fg -join ',') events=$($fe -join ',') categories=$($fc -join ',')" ($f.Status -eq 200 -and $fd -contains $donorId -and -not ($fd -contains $adminA) -and $fg -contains $groupA -and -not ($fg -contains $groupB) -and $fe -contains $giftEvent -and -not ($fe -contains $nfEvent) -and -not ($fe -contains $eventB) -and $fc -contains $globalId -and $fc -contains $cat1 -and -not ($fc -contains $catB))

    $m = Invoke-Api 'GET' "InHand/GetGroupMembers?groupId=$groupA" $null $adminToken
    $mb = Invoke-Api 'GET' "InHand/GetGroupMembers?groupId=$groupB" $null $adminToken
    Add-Case 'D2-H03' 'Group members of the group of A; the group of B as Admin A' '200 the donor; 404' "$($m.Status) $((@($m.Data) | ForEach-Object { $_.userId }) -join ','); $($mb.Status)" ($m.Status -eq 200 -and @($m.Data).Count -eq 1 -and @($m.Data)[0].userId -eq $donorId -and $mb.Status -eq 404)

    $i = Invoke-Api 'GET' "InHand/GetEventItems?eventId=$giftEvent" $null $adminToken
    $ip = Invoke-Api 'GET' "InHand/GetEventItems?eventId=$plainEvent" $null $adminToken
    $ib = Invoke-Api 'GET' "InHand/GetEventItems?eventId=$eventB" $null $adminToken
    $inf = Invoke-Api 'GET' "InHand/GetEventItems?eventId=$nfEvent" $null $adminToken
    $offered = @($i.Data | ForEach-Object { $_.itemId })
    Add-Case 'D2-H04' 'Offered items: the event with items (the deactivated one left out); the event without items; an event of B; a non-fund-raising event' '200 2 items; 200 0 items; 404; 404' "$($i.Status) $($offered -join ','); $($ip.Status) $(@($ip.Data).Count); $($ib.Status); $($inf.Status)" ($i.Status -eq 200 -and $offered.Count -eq 2 -and $offered -contains $blankets -and $offered -contains $rice -and $ip.Status -eq 200 -and @($ip.Data).Count -eq 0 -and $ib.Status -eq 404 -and $inf.Status -eq 404)

    $r = Invoke-Api 'POST' 'InHand/Create' @{ isNewDonor = $false; donorTypeId = 1; donorId = $donorId; isOrgDonation = $false; eventId = $plainEvent; donationTypeId = 1; amount = 125.50; description = 'E2E cash' } $adminToken
    $cashId = [int]$r.Data.inHandId
    $row = Get-SqlValue "SELECT CONCAT(h.OrganizationId, '|', h.ReceivedBy, '|', h.DonatedDonorId, '|', h.DonorTypeId, '|', h.DonatedByGroup, '|', h.EventId, '|', h.DonationType, '|', CAST(h.FromInHand AS int), '|', CAST(h.IsOrgDonation AS int), '|', h.OrgDonationCategoryId, '|', c.Amount) FROM Donor.InKindOrCashInHand AS h INNER JOIN Donor.Ref_InHandCashDetails AS c ON c.Ref_InHandId = h.InHandId WHERE h.InHandId = $cashId"
    Add-Case 'D2-H05' 'Cash of the donor of A for an event: organisation and receiver from the token, the legacy row shape' "201 Saved successfully., $orgA|$adminA|$donorId|1|0|$plainEvent|1|1|0|0|125.50" "$($r.Status) $($r.Message), $row" ($r.Status -eq 201 -and $r.Message -eq 'Saved successfully.' -and $row -eq "$orgA|$adminA|$donorId|1|0|$plainEvent|1|1|0|0|125.50")

    $x1 = Invoke-Api 'POST' 'InHand/Create' @{ donorTypeId = 1; donorId = $adminBId; eventId = $plainEvent; donationTypeId = 1; amount = 5 } $adminToken
    $x2 = Invoke-Api 'POST' 'InHand/Create' @{ donorTypeId = 1; donorId = $donorId; eventId = $eventB; donationTypeId = 1; amount = 5 } $adminToken
    $x3 = Invoke-Api 'POST' 'InHand/Create' @{ donorTypeId = 1; donorId = $donorId; isOrgDonation = $true; categoryId = $catB; donationTypeId = 1; amount = 5 } $adminToken
    $x4 = Invoke-Api 'POST' 'InHand/Create' @{ donorTypeId = 2; groupId = $groupB; donorId = $adminBId; eventId = $plainEvent; donationTypeId = 1; amount = 5 } $adminToken
    $x5 = Invoke-Api 'POST' 'InHand/Create' @{ donorTypeId = 1; donorId = $adminA; eventId = $plainEvent; donationTypeId = 1; amount = 5 } $adminToken
    $x6 = Invoke-Api 'POST' 'InHand/Create' @{ donorTypeId = 1; donorId = $donorId; eventId = $nfEvent; donationTypeId = 1; amount = 5 } $adminToken
    $x7 = Invoke-Api 'POST' 'InHand/Create' @{ donorTypeId = 1; donorId = $donorId; isOrgDonation = $true; categoryId = $cat2; donationTypeId = 1; amount = 5 } $adminToken
    Add-Case 'D2-H06' 'Save as Admin A with a donor of B, an event of B, a category of B, a group of B, an Admin as donor, a non-fund-raising event, an Inactive category of A' '404 x7' "$($x1.Status); $($x2.Status); $($x3.Status); $($x4.Status); $($x5.Status); $($x6.Status); $($x7.Status)" ($x1.Status -eq 404 -and $x2.Status -eq 404 -and $x3.Status -eq 404 -and $x4.Status -eq 404 -and $x5.Status -eq 404 -and $x6.Status -eq 404 -and $x7.Status -eq 404)

    $a1 = Invoke-Api 'POST' 'InHand/Create' @{ donorId = $donorId; eventId = $plainEvent; donationTypeId = 1; amount = 0.99 } $adminToken
    $a2 = Invoke-Api 'POST' 'InHand/Create' @{ donorId = $donorId; eventId = $plainEvent; donationTypeId = 1; amount = 100000000 } $adminToken
    $a3 = Invoke-Api 'POST' 'InHand/Create' @{ donorId = $donorId; eventId = $plainEvent; donationTypeId = 1; amount = 10.555 } $adminToken
    $a4 = Invoke-Api 'POST' 'InHand/Create' @{ donorId = $donorId; eventId = $giftEvent; donationTypeId = 2; lines = @(@{ itemId = $blankets; quantity = 10000; estimatedAmount = 1 }) } $adminToken
    $a5 = Invoke-Api 'POST' 'InHand/Create' @{ donorId = $donorId; eventId = $plainEvent; donationTypeId = 2; giftType = 'Books'; giftQuantity = 0; amount = 1 } $adminToken
    $a6 = Invoke-Api 'POST' 'InHand/Create' @{ donorId = $donorId; eventId = $giftEvent; donationTypeId = 2; lines = @(@{ itemId = $blankets; quantity = 1; estimatedAmount = -1 }) } $adminToken
    $msgs = @($a1, $a2, $a3, $a4, $a5, $a6 | ForEach-Object { @($_.Body.errors | ForEach-Object { $_.message }) -join '/' })
    $count = Get-SqlValue "SELECT COUNT(*) FROM Donor.InKindOrCashInHand WHERE OrganizationId = $orgA"
    Add-Case 'D2-H07' 'Amounts and quantities outside the limits: cash 0.99, 100,000,000, three decimals; item quantity 10,000; gift quantity 0; negative estimate' '400 x6, nothing saved (1 header)' "$($a1.Status) $($a2.Status) $($a3.Status) $($a4.Status) $($a5.Status) $($a6.Status) [$($msgs -join '; ')] headers=$count" ($a1.Status -eq 400 -and $a2.Status -eq 400 -and $a3.Status -eq 400 -and $a4.Status -eq 400 -and $a5.Status -eq 400 -and $a6.Status -eq 400 -and $msgs[0] -eq 'Amount Must Be Between 1.00 And 99,999,999.99.' -and $msgs[2] -eq 'Amount Can Have At Most Two Decimals.' -and $msgs[3] -eq 'Quantity Must Be Between 1 And 9,999.' -and $msgs[5] -eq 'Estimate Must Be Between 0.00 And 99,999,999.99.' -and $count -eq '1')

    $r = Invoke-Api 'POST' 'InHand/Create' @{ donorId = $donorId; eventId = $giftEvent; donationTypeId = 2; lines = @(@{ itemId = $rice; quantity = 7; estimatedAmount = 70.25 }) } $adminToken
    $giftId = [int]$r.Data.inHandId
    $lines = Get-SqlValue "SELECT CONCAT(CAST(h.IsInkindEvent AS int), '|', COUNT(*), '|', MAX(g.InkindItemId), '|', MAX(g.InkindQuantity), '|', MAX(g.EstimatedAmount), '|', CAST(MAX(CAST(g.IsInkind AS int)) AS varchar(1)), '|', ISNULL(MAX(g.GiftType), '-')) FROM Donor.InKindOrCashInHand AS h INNER JOIN Donor.Ref_InKindOrGiftDetails AS g ON g.Ref_InHandId = h.InHandId WHERE h.InHandId = $giftId GROUP BY h.IsInkindEvent"
    Add-Case 'D2-H08' 'In-kind gift with only the second item given: the line keeps its own item id (legacy shifted it onto the first item, defect 4)' "201, 1|1|$rice|7|70.25|0|-" "$($r.Status), $lines" ($r.Status -eq 201 -and $lines -eq "1|1|$rice|7|70.25|0|-")

    $l1 = Invoke-Api 'POST' 'InHand/Create' @{ donorId = $donorId; eventId = $giftEvent; donationTypeId = 2; lines = @(@{ itemId = $lamps; quantity = 1; estimatedAmount = 5 }) } $adminToken
    $l2 = Invoke-Api 'POST' 'InHand/Create' @{ donorId = $donorId; eventId = $giftEvent; donationTypeId = 2; lines = @(@{ itemId = $retired; quantity = 1; estimatedAmount = 5 }) } $adminToken
    $l3 = Invoke-Api 'POST' 'InHand/Create' @{ donorId = $donorId; eventId = $giftEvent; donationTypeId = 2; giftType = 'Books'; giftQuantity = 2; amount = 3 } $adminToken
    $l4 = Invoke-Api 'POST' 'InHand/Create' @{ donorId = $donorId; eventId = $plainEvent; donationTypeId = 2; lines = @(@{ itemId = $blankets; quantity = 1; estimatedAmount = 5 }) } $adminToken
    $count = Get-SqlValue "SELECT COUNT(*) FROM Donor.InKindOrCashInHand WHERE OrganizationId = $orgA"
    Add-Case 'D2-H09' 'Gift lines refused: an item of another event, a deactivated item, a free-text gift on an event with items, lines on an event without items' '422 x4 "The In-Kind Items Are Not Valid For This Event.", nothing saved (2 headers)' "$($l1.Status) $($l2.Status) $($l3.Status) $($l4.Status) $($l1.Message) headers=$count" ($l1.Status -eq 422 -and $l2.Status -eq 422 -and $l3.Status -eq 422 -and $l4.Status -eq 422 -and $l1.Message -eq 'The In-Kind Items Are Not Valid For This Event.' -and $count -eq '2')

    $r = Invoke-Api 'POST' 'InHand/Create' @{ donorId = $donorId; isOrgDonation = $true; categoryId = $globalId; donationTypeId = 2; giftType = 'Books'; giftQuantity = 12; amount = 0 } $adminToken
    $freeId = [int]$r.Data.inHandId
    $row = Get-SqlValue "SELECT CONCAT(h.EventId, '|', CAST(h.IsOrgDonation AS int), '|', h.OrgDonationCategoryId, '|', CAST(h.IsInkindEvent AS int), '|', g.GiftType, '|', g.GiftQuantity, '|', g.EstimatedAmount) FROM Donor.InKindOrCashInHand AS h INNER JOIN Donor.Ref_InKindOrGiftDetails AS g ON g.Ref_InHandId = h.InHandId WHERE h.InHandId = $freeId"
    Add-Case 'D2-H10' 'Free-text gift for the organisation (the global category), estimate $0 (legacy)' "201, 0|1|$globalId|0|Books|12|0.00" "$($r.Status), $row" ($r.Status -eq 201 -and $row -eq "0|1|$globalId|0|Books|12|0.00")

    $newMail = "$tag.newdonor$domain"
    $r = Invoke-Api 'POST' 'InHand/Create' @{ isNewDonor = $true; firstName = 'Fiona'; lastName = 'Fictional'; email = $newMail; phoneNumber = '5559876543'; eventId = $plainEvent; donationTypeId = 1; amount = 40 } $adminToken
    $acct = Get-SqlValue "SELECT CONCAT(u.OrgId, '|', u.DMSRoleId, '|', CAST(u.IsDMSAccess AS int), '|', CASE WHEN u.PasswordEncrypted IS NULL THEN 'nopwd' ELSE 'pwd' END, '|', CASE WHEN u.JoinedDate IS NULL THEN 'nojoin' ELSE 'join' END, '|', u.PhoneNumber, '|', (SELECT COUNT(*) FROM Donor.InKindOrCashInHand AS h WHERE h.DonatedDonorId = u.UserId AND h.InHandId = $([int]$r.Data.inHandId))) FROM dbo.UserDetails AS u WHERE u.Email = '$newMail'"
    $login = Invoke-Api 'POST' 'Authentication/SignIn' @{ email = $newMail; password = 'Anything1!' } ''
    Add-Case 'D2-H11' 'New donor with a new e-mail: an account of A with role Donor and access, no usable password (owner decision 3), the donation on it; it cannot sign in' "201, $orgA|3|1|nopwd|nojoin|5559876543|1; sign-in 401" "$($r.Status) $($r.Message), $acct; sign-in $($login.Status)" ($r.Status -eq 201 -and $acct -eq "$orgA|3|1|nopwd|nojoin|5559876543|1" -and $login.Status -eq 401)

    $before = Get-SqlValue "SELECT CONVERT(varchar(64), HASHBYTES('SHA2_256', PasswordEncrypted), 2) FROM dbo.UserDetails WHERE UserId = $adminBId"
    $r = Invoke-Api 'POST' 'InHand/Create' @{ isNewDonor = $true; firstName = 'Other'; lastName = 'Name'; email = $mail.adminB; phoneNumber = '5550001111'; eventId = $plainEvent; donationTypeId = 1; amount = 15 } $adminToken
    $after = Get-SqlValue "SELECT CONCAT(CONVERT(varchar(64), HASHBYTES('SHA2_256', u.PasswordEncrypted), 2), '|', u.FirstName, '|', (SELECT COUNT(*) FROM Donor.Ref_DonorDetails AS r WHERE r.DonorId = u.UserId AND r.OrgId = $orgA AND r.IsDeleted = 0 AND r.DMSRoleId = 3), '|', (SELECT COUNT(*) FROM Donor.InKindOrCashInHand AS h WHERE h.DonatedDonorId = u.UserId AND h.InHandId = $([int]$r.Data.inHandId))) FROM dbo.UserDetails AS u WHERE u.UserId = $adminBId"
    $signIn = Get-Token $mail.adminB $pass.adminB
    Add-Case 'D2-H12' 'New donor with an e-mail that already has an account (the Admin of B): recorded on that account, membership of A added, the message says so, no password or profile change' "200 Saved successfully. This Email Already Has An Account, So The Donation Was Recorded On It.; $before|E2E|1|1; still signs in" "$($r.Status) $($r.Message); $after; signs in $([bool]$signIn)" ($r.Status -eq 200 -and $r.Message -eq 'Saved successfully. This Email Already Has An Account, So The Donation Was Recorded On It.' -and $r.Data.donorId -eq $adminBId -and $after -eq "$before|E2E|1|1" -and [bool]$signIn)

    $cq = @{ donorId = $donorId; eventId = $plainEvent; donationTypeId = 3; amount = 250; chequeNumber = '000123'; accountNumber = '12345678901234567'; chequeDate = (& $day 2) }
    $c1 = Invoke-Api 'POST' 'InHand/Create' $cq $adminToken
    $c2 = Invoke-Api 'POST' 'InHand/Create' $cq $adminToken
    $past = @{}; foreach ($k in $cq.Keys) { $past[$k] = $cq[$k] }; $past.chequeDate = (& $day -1); $past.chequeNumber = '12a'
    $cp = Invoke-Api 'POST' 'InHand/Create' $past $adminToken
    $cheques = @(Invoke-Sql "SELECT q.Ref_InHandChequeId FROM Donor.Ref_InHandChequeDetails AS q INNER JOIN Donor.InKindOrCashInHand AS h ON h.InHandId = q.Ref_InHandId WHERE h.OrganizationId = $orgA ORDER BY q.Ref_InHandChequeId" | Where-Object { $_ -and $_.Trim() } | ForEach-Object { [int]$_.Trim() })
    $crow = Get-SqlValue "SELECT CONCAT(q.IsChequeStatus, '|', q.ChequeNumber, '|', CONVERT(char(10), q.ChequeDate, 23), '|', CONVERT(char(10), h.ReceivedOn, 23), '|', CONVERT(char(10), q.SubmittedOn, 23)) FROM Donor.Ref_InHandChequeDetails AS q INNER JOIN Donor.InKindOrCashInHand AS h ON h.InHandId = q.Ref_InHandId WHERE q.Ref_InHandChequeId = $($cheques[0])"
    $cpm = @($cp.Body.errors | ForEach-Object { $_.message })
    Add-Case 'D2-H13' 'Two cheques of A (Submitted, received on the cheque date, submitted today); a cheque dated yesterday with a letter in the number' "201 201, 0|000123|$(& $day 2)|$(& $day 2)|$(& $day 0); 400 two messages" "$($c1.Status) $($c2.Status), $crow; $($cp.Status) [$($cpm -join '; ')]" ($c1.Status -eq 201 -and $c2.Status -eq 201 -and $cheques.Count -eq 2 -and $crow -eq "0|000123|$(& $day 2)|$(& $day 2)|$(& $day 0)" -and $cp.Status -eq 400 -and $cpm -contains 'Check Date Cannot Be Before Today.' -and $cpm -contains 'Check Number Must Be 1 To 20 Digits.')

    $r = Invoke-Api 'POST' 'InHand/Create' @{ donorTypeId = 2; groupId = $groupA; donorId = $donorId; eventId = $plainEvent; donationTypeId = 1; amount = 60 } $adminToken
    $g = Get-SqlValue "SELECT CONCAT(DonorTypeId, '|', DonatedByGroup, '|', DonatedDonorId) FROM Donor.InKindOrCashInHand WHERE InHandId = $([int]$r.Data.inHandId)"
    $gm = Invoke-Api 'POST' 'InHand/Create' @{ donorTypeId = 2; groupId = $groupA; donorId = $adminA; eventId = $plainEvent; donationTypeId = 1; amount = 60 } $adminToken
    Add-Case 'D2-H14' 'Group donation by a joined member of the group of A; a person who is not a joined member of the group' "201 2|$groupA|$donorId; 404" "$($r.Status) $g; $($gm.Status)" ($r.Status -eq 201 -and $g -eq "2|$groupA|$donorId" -and $gm.Status -eq 404)
    #endregion

    #region Donation
    $r = Invoke-Api 'GET' 'Donation/GetInHand' $null ''
    $d = Invoke-Api 'GET' 'Donation/GetCheques' $null $donorToken
    $s = Invoke-Api 'PUT' 'Donation/SetChequeStatus' @{ chequeId = $cheques[0]; approve = $true } $saToken
    Add-Case 'D2-D01' 'In-hand list without a token; cheque list as a Donor; cheque approve as the retired SuperAdmin (no token)' '401; 403; 401' "$($r.Status); $($d.Status); $($s.Status)" ($r.Status -eq 401 -and $d.Status -eq 403 -and $s.Status -eq 401)

    $ih = Invoke-Api 'GET' 'Donation/GetInHand?pageSize=100' $null $adminToken
    $names = @($ih.Data.items | ForEach-Object { $_.giftName })
    Add-Case 'D2-D02' 'In-hand list of A, individuals: the cash rows, the item line and the free-text gift; the Submitted cheques are not counted yet' '200 5 rows, total 250.75 (cash 125.50, item line 70.25, free-text gift 0, new donor 40, existing-account donor 15)' "$($ih.Status) $($ih.Data.totalCount) rows, total $($ih.Data.totalAmount) [$($names -join ', ')]" ($ih.Status -eq 200 -and $ih.Data.totalCount -eq 5 -and [decimal]$ih.Data.totalAmount -eq 250.75 -and $names -contains 'Rice Bags' -and $names -contains 'Books' -and $names -contains 'By Cash' -and -not ($names -contains 'By Check'))

    $cl = Invoke-Api 'GET' 'Donation/GetCheques' $null $adminToken
    $clB = Invoke-Api 'GET' 'Donation/GetCheques' $null $adminBToken
    Add-Case 'D2-D03' 'Cheque list of A (all statuses) and of B' '200 2 Submitted, total 500.00; 200 0' "$($cl.Status) $($cl.Data.totalCount) [$((@($cl.Data.items) | ForEach-Object { $_.statusId }) -join ',')] $($cl.Data.totalAmount); $($clB.Status) $($clB.Data.totalCount)" ($cl.Status -eq 200 -and $cl.Data.totalCount -eq 2 -and [decimal]$cl.Data.totalAmount -eq 500 -and @($cl.Data.items | Where-Object { $_.statusId -ne 0 }).Count -eq 0 -and $clB.Data.totalCount -eq 0)

    $xb = Invoke-Api 'PUT' 'Donation/SetChequeStatus' @{ chequeId = $cheques[0]; approve = $true } $adminBToken
    $legacyCheque = Get-SqlValue "SELECT TOP (1) Ref_InHandChequeId FROM Donor.Ref_InHandChequeDetails WHERE IsChequeStatus = 0 ORDER BY Ref_InHandChequeId"
    $xl = Invoke-Api 'PUT' 'Donation/SetChequeStatus' @{ chequeId = [int]$legacyCheque; approve = $true } $adminToken
    $nr = Invoke-Api 'PUT' 'Donation/SetChequeStatus' @{ chequeId = $cheques[0]; approve = $false; reason = '  ' } $adminToken
    $state = Get-SqlValue "SELECT CONCAT((SELECT IsChequeStatus FROM Donor.Ref_InHandChequeDetails WHERE Ref_InHandChequeId = $($cheques[0])), '|', (SELECT IsChequeStatus FROM Donor.Ref_InHandChequeDetails WHERE Ref_InHandChequeId = $legacyCheque))"
    Add-Case 'D2-D04' 'Approve the cheque of A as Admin B; approve a legacy cheque of another organisation as Admin A; reject without a reason' "404; 404; 400 Reason Is Required.; both still 0" "$($xb.Status); $($xl.Status); $($nr.Status) $(@($nr.Body.errors | ForEach-Object { $_.message }) -join '/'); $state" ($xb.Status -eq 404 -and $xl.Status -eq 404 -and $nr.Status -eq 400 -and (@($nr.Body.errors | ForEach-Object { $_.message }) -contains 'Reason Is Required.') -and $state -eq '0|0')

    $ap = Invoke-Api 'PUT' 'Donation/SetChequeStatus' @{ chequeId = $cheques[0]; approve = $true } $adminToken
    $again = Invoke-Api 'PUT' 'Donation/SetChequeStatus' @{ chequeId = $cheques[0]; approve = $false; reason = 'Too late' } $adminToken
    $rj = Invoke-Api 'PUT' 'Donation/SetChequeStatus' @{ chequeId = $cheques[1]; approve = $false; reason = 'Signature missing' } $adminToken
    $rj2 = Invoke-Api 'PUT' 'Donation/SetChequeStatus' @{ chequeId = $cheques[1]; approve = $true } $adminToken
    $state = Get-SqlValue "SELECT CONCAT((SELECT CONCAT(IsChequeStatus, ':', Reason) FROM Donor.Ref_InHandChequeDetails WHERE Ref_InHandChequeId = $($cheques[0])), '|', (SELECT CONCAT(IsChequeStatus, ':', Reason) FROM Donor.Ref_InHandChequeDetails WHERE Ref_InHandChequeId = $($cheques[1])))"
    Add-Case 'D2-D05' 'Approve cheque 1; reject the approved one; reject cheque 2 with a reason; approve the rejected one (only a Submitted cheque changes)' '200 Approved Successfully.; 422; 200 Rejected Successfully.; 422; 1:|2:Signature missing' "$($ap.Status) $($ap.Message); $($again.Status) $($again.Message); $($rj.Status) $($rj.Message); $($rj2.Status); $state" ($ap.Status -eq 200 -and $ap.Message -eq 'Approved Successfully.' -and $again.Status -eq 422 -and $again.Message -eq 'Only A Submitted Check Can Be Approved Or Rejected.' -and $rj.Status -eq 200 -and $rj.Message -eq 'Rejected Successfully.' -and $rj2.Status -eq 422 -and $state -eq '1:|2:Signature missing')

    $ih = Invoke-Api 'GET' "Donation/GetInHand?pageSize=100&sortBy=amount&sortDescending=true" $null $adminToken
    $first = @($ih.Data.items)[0]
    $org = Invoke-Api 'GET' 'Donation/GetInHand?eventId=0' $null $adminToken
    $evt = Invoke-Api 'GET' "Donation/GetInHand?eventId=$giftEvent" $null $adminToken
    $st = Invoke-Api 'GET' 'Donation/GetInHand?eventStatusId=1' $null $adminToken
    $grp = Invoke-Api 'GET' "Donation/GetInHand?donorTypeId=2&donatedBy=$groupA" $null $adminToken
    Add-Case 'D2-D06' 'In-hand list after the approval (the approved cheque counts, sorted by amount); filters organisation only, one event, status Planning (none), the group of A' '6 rows first By Check 250; 1; 1; 0; 1 group row' "$($ih.Data.totalCount) first $($first.giftName) $($first.amount); $($org.Data.totalCount); $($evt.Data.totalCount); $($st.Data.totalCount); $($grp.Data.totalCount) $(@($grp.Data.items)[0].groupName)" ($ih.Data.totalCount -eq 6 -and $first.giftName -eq 'By Check' -and [decimal]$first.amount -eq 250 -and $org.Data.totalCount -eq 1 -and $evt.Data.totalCount -eq 1 -and $st.Data.totalCount -eq 0 -and $grp.Data.totalCount -eq 1 -and @($grp.Data.items)[0].groupName -eq "E2E Family $tag")

    $on = Invoke-Api 'GET' 'Donation/GetOnline' $null $adminToken
    $bad = Invoke-Api 'GET' 'Donation/GetOnline?donorTypeId=3&eventStatusId=9' $null $adminToken
    $dates = Invoke-Api 'GET' "Donation/GetCheques?dateFrom=$(& $day 1)&dateTo=$(& $day 0)" $null $adminToken
    Add-Case 'D2-D07' 'Online list of A (no online donation); an invalid donor type and status; an end date before the start date' '200 0 rows total 0; 400 two messages; 400' "$($on.Status) $($on.Data.totalCount) $($on.Data.totalAmount); $($bad.Status) [$(@($bad.Body.errors | ForEach-Object { $_.message }) -join '; ')]; $($dates.Status)" ($on.Status -eq 200 -and $on.Data.totalCount -eq 0 -and [decimal]$on.Data.totalAmount -eq 0 -and $bad.Status -eq 400 -and (@($bad.Body.errors | ForEach-Object { $_.message }) -contains 'Select A Valid Donor Type.') -and (@($bad.Body.errors | ForEach-Object { $_.message }) -contains 'Select A Valid Status.') -and $dates.Status -eq 400)

    $lo = Get-SqlValue 'EXEC Donor.usp_Donation_Manage @ActionId = 2, @OrgId = 1030, @UserId = 0, @DonorTypeId = 1, @PageSize = 100'
    $li = Get-SqlValue 'EXEC Donor.usp_Donation_Manage @ActionId = 4, @OrgId = 1030, @UserId = 0, @DonorTypeId = 1, @PageSize = 100'
    $lc = Get-SqlValue 'EXEC Donor.usp_Donation_Manage @ActionId = 5, @OrgId = 1030, @UserId = 0, @DonorTypeId = 1, @PageSize = 100'
    $lg = Get-SqlValue 'EXEC Donor.usp_Donation_Manage @ActionId = 4, @OrgId = 1040, @UserId = 0, @DonorTypeId = 2, @PageSize = 100'
    $legacy = "$lo; $li; $lc; $lg"
    Add-Case 'D2-D08' 'Legacy organisation 1030 (not in dbo.Organizations, rows without foreign keys) read by the procedure: online and in-hand lists do not break, paid online only' 'online 8|29.83; in-hand, cheque and group in-hand totals listed' $legacy ($lo -eq '8|29.83' -and [int]$li.Split('|')[0] -gt 0 -and [int]$lc.Split('|')[0] -gt 0 -and [int]$lg.Split('|')[0] -gt 0)

    $dd = Invoke-Api 'GET' "Donation/GetDonorDonations?donorId=$donorId&pageSize=100" $null $adminToken
    $types = @($dd.Data.donations.items | ForEach-Object { $_.donationTypeName })
    $ddB = Invoke-Api 'GET' "Donation/GetDonorDonations?donorId=$donorId" $null $adminBToken
    $ddU = Invoke-Api 'GET' 'Donation/GetDonorDonations?donorId=1396' $null $adminToken
    Add-Case 'D2-D09' 'Single donor view of the donor of A: profile without a New York default, every counted donation (cash, gift line, free-text gift, approved cheque, group cash); as Admin B; a member of another organisation' '200 state "" country "" 5 rows total 505.75; 404; 404' "$($dd.Status) state '$($dd.Data.donor.physicalStateName)' country '$($dd.Data.donor.physicalCountryName)' $($dd.Data.donations.totalCount) rows $($dd.Data.donations.totalAmount) [$($types -join ',')]; $($ddB.Status); $($ddU.Status)" ($dd.Status -eq 200 -and $dd.Data.donor.physicalStateName -eq '' -and $dd.Data.donor.physicalCountryName -eq '' -and $dd.Data.donations.totalCount -eq 5 -and [decimal]$dd.Data.donations.totalAmount -eq 505.75 -and $types -contains 'By Check' -and $ddB.Status -eq 404 -and $ddU.Status -eq 404)

    $gd = Invoke-Api 'GET' "Donation/GetGroupDonations?groupId=$groupA" $null $adminToken
    $gdB = Invoke-Api 'GET' "Donation/GetGroupDonations?groupId=$groupA" $null $adminBToken
    Add-Case 'D2-D10' 'Group donations of the group of A; the same group as Admin B' '200 1 row 60.00 by the donor; 404' "$($gd.Status) $($gd.Data.totalCount) $($gd.Data.totalAmount) $(@($gd.Data.items)[0].donorId); $($gdB.Status)" ($gd.Status -eq 200 -and $gd.Data.totalCount -eq 1 -and [decimal]$gd.Data.totalAmount -eq 60 -and @($gd.Data.items)[0].donorId -eq $donorId -and $gdB.Status -eq 404)

    $hi = Invoke-Api 'GET' "Donation/GetOnlineHistory?donorTypeId=1&donorId=1273&eventId=0" $null $adminToken
    $hn = Invoke-Api 'GET' 'Donation/GetOnlineHistory?donorTypeId=2&donorId=1389&eventId=27' $null $adminToken
    Add-Case 'D2-D11' 'Online history as Admin A of a legacy donor of another organisation (nothing of A); a group row without the group' '200 0 rows total 0; 400 Group Is Required.' "$($hi.Status) $(@($hi.Data.items).Count) $($hi.Data.totalAmount); $($hn.Status) $(@($hn.Body.errors | ForEach-Object { $_.message }) -join '/')" ($hi.Status -eq 200 -and @($hi.Data.items).Count -eq 0 -and [decimal]$hi.Data.totalAmount -eq 0 -and $hn.Status -eq 400 -and (@($hn.Body.errors | ForEach-Object { $_.message }) -contains 'Group Is Required.'))
    #endregion

    #region Commitment
    $pass.donor2 = New-Password; $mail.donor2 = "$tag.donor2$domain"
    $setupC = @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @p varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.donor2)', @PasswordEncrypted = @p OUTPUT;
INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, CreatedDate, CreatedBy, DMSRoleId, IsDMSAccess, IsDeleted, IsLastInsertedRow, JoinedDate, PhoneNumber, Gender) VALUES
 ($orgA, 0, 'E2E', 'DonorTwo', '$($mail.donor2)', @p, GETDATE(), 0, 3, 1, 0, 0, GETDATE(), '5550000005', 1);
INSERT INTO Donor.Donations (EventId, DonorId, DonorTypeId, DonatedBy, DonationFequency, PaymentMethod, Amount, TransactionOn, PaymentStatusId, FuzeId, IsAutoPayment, IsAutowithdrawalComplete, IsDeleted) VALUES
 ($giftEvent, $donorId, 1, $donorId, 2, 'Credit Card', 25.00, DATEADD(DAY, 5, CAST(GETDATE() AS date)), 0, NULL, 0, 0, 0),
 ($giftEvent, $donorId, 1, $donorId, 2, 'Credit Card', 40.00, DATEADD(DAY, 6, CAST(GETDATE() AS date)), 7, NULL, 0, 0, 0),
 ($giftEvent, $donorId, 1, $donorId, 2, 'Credit Card', 15.00, DATEADD(DAY, 1, CAST(GETDATE() AS date)), 3, NULL, 0, 0, 0);
COMMIT TRANSACTION;
SELECT CONCAT((SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.donor2)'), '|', STRING_AGG(DonationId, '|') WITHIN GROUP (ORDER BY DonationId)) FROM Donor.Donations WHERE DonorId = $donorId AND DonationFequency = 2;
"@
    $c = (Get-SqlValue $setupC).Split('|')
    $donor2Id = [int]$c[0]; $moneyOpen = [int]$c[1]; $moneyKeep = [int]$c[2]; $moneyPaid = [int]$c[3]
    $donor2Token = Get-Token $mail.donor2 $pass.donor2
    Add-Case 'D2-P00' 'Setup of slice C: a second donor of A; three money pledges of the donor (frequency 2, no FuzeId): two unpaid, one paid' 'ids and a token' "donor2 $donor2Id money $moneyOpen/$moneyKeep/$moneyPaid token=$([bool]$donor2Token)" ($donor2Id -gt 0 -and $moneyOpen -gt 0 -and $moneyKeep -gt 0 -and $moneyPaid -gt 0 -and [bool]$donor2Token)

    $r = Invoke-Api 'GET' 'Commitment/GetMine' $null ''
    $a = Invoke-Api 'GET' 'Commitment/GetMine' $null $adminToken
    $s = Invoke-Api 'GET' 'Commitment/GetEventPicker' $null $saToken
    $p = Invoke-Api 'PUT' 'Commitment/SavePledges' @{ eventId = $giftEvent; donorTypeId = 1; lines = @(@{ itemId = $blankets; quantity = 1; committedOn = (& $day 3) }) } $adminToken
    Add-Case 'D2-P01' 'My Commitments without a token; as an Admin; event picker as the retired SuperAdmin (no token); a save as an Admin' '401; 403; 401; 403' "$($r.Status); $($a.Status); $($s.Status); $($p.Status)" ($r.Status -eq 401 -and $a.Status -eq 403 -and $s.Status -eq 401 -and $p.Status -eq 403)

    $p = Invoke-Api 'GET' 'Commitment/GetEventPicker' $null $donorToken
    $picked = @($p.Data | ForEach-Object { [int]$_.eventId })
    Add-Case 'D2-P02' 'Event picker of the donor: the fund-raising events of his organisation A; not the non-fund-raising one, not the deleted one, not an event of B' "200 contains $giftEvent and $otherEvent only of these" "$($p.Status) [$($picked -join ',')]" ($p.Status -eq 200 -and $picked -contains $giftEvent -and $picked -contains $otherEvent -and $picked -notcontains $nfEvent -and $picked -notcontains $eventA -and $picked -notcontains $eventB)

    $f = Invoke-Api 'GET' "Commitment/GetPledgeForm?eventId=$giftEvent" $null $donorToken
    $riceRaised = Get-SqlValue "SELECT CONCAT(ISNULL(SUM(g.InkindQuantity), 0), '') FROM Donor.Ref_InKindOrGiftDetails AS g INNER JOIN Donor.InKindOrCashInHand AS h ON h.InHandId = g.Ref_InHandId WHERE g.InkindItemId = $rice AND h.EventId = $giftEvent AND h.DonationType = 2 AND h.IsInkindEvent = 1"
    $formRice = @($f.Data.items | Where-Object { $_.itemId -eq $rice })[0]
    $xb = Invoke-Api 'GET' "Commitment/GetPledgeForm?eventId=$eventB" $null $donorToken
    $xn = Invoke-Api 'GET' "Commitment/GetPledgeForm?eventId=$nfEvent" $null $donorToken
    Add-Case 'D2-P03' 'Pledge form of the gift event: the 2 offered items (the deactivated one left out), raised quantity = every receipt of the item, the joined group; an event of B; a non-fund-raising event' "200 2 items rice raised $riceRaised group $groupA; 404; 404" "$($f.Status) $(@($f.Data.items).Count) items rice raised $($formRice.raisedQuantity) group $(@($f.Data.groups | ForEach-Object { $_.groupId }) -join ','); $($xb.Status); $($xn.Status)" ($f.Status -eq 200 -and @($f.Data.items).Count -eq 2 -and [string]$formRice.raisedQuantity -eq $riceRaised -and @($f.Data.groups | ForEach-Object { [int]$_.groupId }) -contains $groupA -and $xb.Status -eq 404 -and $xn.Status -eq 404)

    $r = Invoke-Api 'PUT' 'Commitment/SavePledges' @{ eventId = $giftEvent; donorTypeId = 1; lines = @(@{ itemId = $blankets; quantity = 5; committedOn = (& $day -1) }) } $donorToken
    $none = Get-SqlValue "SELECT CONCAT(COUNT(*), '') FROM Donor.Commitments WHERE EventId = $giftEvent"
    Add-Case 'D2-P04' 'A pledge dated yesterday' '400 Committed Date Cannot Be Before Today., nothing saved' "$($r.Status) [$((@($r.Body.errors) | ForEach-Object { $_.message }) -join '; ')], $none rows" ($r.Status -eq 400 -and @($r.Body.errors | ForEach-Object { $_.message }) -contains 'Committed Date Cannot Be Before Today.' -and $none -eq '0')

    $r = Invoke-Api 'PUT' 'Commitment/SavePledges' @{ eventId = $giftEvent; donorTypeId = 1; groupId = $groupB; lines = @(@{ itemId = $blankets; quantity = 5; committedOn = (& $day 3) }, @{ itemId = $rice; quantity = 2; committedOn = (& $day 4) }) } $donorToken
    $rows = Get-SqlValue "SELECT STRING_AGG(CONCAT(ItemId, ':', CommittedQuantity, ':', DonorTypeId, ':', DonatedByGroup, ':', DonatedDonorId, ':', IsItemReceived, ':', CONVERT(char(10), CommittedOn, 23)), ',') WITHIN GROUP (ORDER BY ItemId) FROM Donor.Commitments WHERE EventId = $giftEvent"
    $expected = "$($blankets):5:1:0:$($donorId):0:$(& $day 3),$($rice):2:1:0:$($donorId):0:$(& $day 4)"
    Add-Case 'D2-P05' 'Individual pledges of the donor (the group sent with an individual pledge is ignored): the donor from the token, open, the typed dates' "200 Saved successfully. saved 2, $expected" "$($r.Status) $($r.Message) saved $($r.Data.savedCount), $rows" ($r.Status -eq 200 -and $r.Message -eq 'Saved successfully.' -and [int]$r.Data.savedCount -eq 2 -and $rows -eq $expected)

    $blanketPledge = [int](Get-SqlValue "SELECT CONCAT(CommitmentId, '') FROM Donor.Commitments WHERE EventId = $giftEvent AND ItemId = $blankets")
    $r = Invoke-Api 'PUT' 'Commitment/SavePledges' @{ eventId = $giftEvent; donorTypeId = 1; lines = @(@{ itemId = $blankets; quantity = 8; committedOn = (& $day 5) }) } $donorToken
    $after = Get-SqlValue "SELECT CONCAT(COUNT(*), '|', MAX(CASE WHEN ItemId = $blankets THEN CONCAT(CommitmentId, ':', CommittedQuantity) END)) FROM Donor.Commitments WHERE EventId = $giftEvent"
    Add-Case 'D2-P06' 'The same item again is edited in place (one open pledge per donor, event and item); the item not sent is left as it is' "200, 2|$($blanketPledge):8" "$($r.Status), $after" ($r.Status -eq 200 -and $after -eq "2|$($blanketPledge):8")

    $x1 = Invoke-Api 'PUT' 'Commitment/SavePledges' @{ eventId = $giftEvent; donorTypeId = 1; lines = @(@{ itemId = $lamps; quantity = 1; committedOn = (& $day 3) }) } $donorToken
    $x2 = Invoke-Api 'PUT' 'Commitment/SavePledges' @{ eventId = $giftEvent; donorTypeId = 1; lines = @(@{ itemId = $retired; quantity = 1; committedOn = (& $day 3) }) } $donorToken
    $x3 = Invoke-Api 'PUT' 'Commitment/SavePledges' @{ eventId = $giftEvent; donorTypeId = 2; groupId = $groupB; lines = @(@{ itemId = $rice; quantity = 1; committedOn = (& $day 3) }) } $donorToken
    $x4 = Invoke-Api 'PUT' 'Commitment/SavePledges' @{ eventId = $eventB; donorTypeId = 1; lines = @(@{ itemId = $rice; quantity = 1; committedOn = (& $day 3) }) } $donorToken
    $same = Get-SqlValue "SELECT STRING_AGG(CONCAT(ItemId, ':', CommittedQuantity, ':', DonorTypeId), ',') WITHIN GROUP (ORDER BY ItemId) FROM Donor.Commitments WHERE EventId IN ($giftEvent, $eventB)"
    Add-Case 'D2-P07' 'Refused: an item of another event; a deactivated item; a group the donor has not joined (the group of B); an event of B' "422 The Items Are Not Valid For This Event.; 422; 404; 404; unchanged" "$($x1.Status) $($x1.Message); $($x2.Status); $($x3.Status); $($x4.Status); $same" ($x1.Status -eq 422 -and $x1.Message -eq 'The Items Are Not Valid For This Event.' -and $x2.Status -eq 422 -and $x3.Status -eq 404 -and $x4.Status -eq 404 -and $same -eq "$($blankets):8:1,$($rice):2:1")

    $r = Invoke-Api 'PUT' 'Commitment/SavePledges' @{ eventId = $giftEvent; donorTypeId = 2; groupId = $groupA; lines = @(@{ itemId = $rice; quantity = 3; committedOn = (& $day 4) }) } $donorToken
    $g = Get-SqlValue "SELECT CONCAT(COUNT(*), '|', MAX(CONCAT(CommittedQuantity, ':', DonorTypeId, ':', DonatedByGroup))) FROM Donor.Commitments WHERE EventId = $giftEvent AND ItemId = $rice"
    Add-Case 'D2-P08' 'A pledge for the joined group of A: the open pledge of the item turns into a group pledge in place' "200, 1|3:2:$groupA" "$($r.Status), $g" ($r.Status -eq 200 -and $g -eq "1|3:2:$groupA")

    $r = Invoke-Api 'PUT' 'Commitment/SavePledges' @{ eventId = $giftEvent; donorTypeId = 1; lines = @(@{ itemId = $rice; quantity = 0; committedOn = $null }) } $donorToken
    $g = Get-SqlValue "SELECT CONCAT(COUNT(*), '') FROM Donor.Commitments WHERE EventId = $giftEvent AND ItemId = $rice"
    Add-Case 'D2-P09' 'Quantity 0 removes the open pledge (the legacy kept a 0 pledge, defect 12)' '200 removed 1, 0 rows' "$($r.Status) removed $($r.Data.removedCount), $g rows" ($r.Status -eq 200 -and [int]$r.Data.removedCount -eq 1 -and $g -eq '0')

    $m = Invoke-Api 'GET' 'Commitment/GetMine?pageSize=50' $null $donorToken
    $kinds = @($m.Data.items | ForEach-Object { "$($_.kindId):$($_.commitmentId):$($_.donationId)" })
    $d2 = Invoke-Api 'GET' 'Commitment/GetMine' $null $donor2Token
    Add-Case 'D2-P10' 'My Commitments of the donor: the open item pledge and the two unpaid money pledges (not the paid one); of the second donor: nothing' "200 3 rows [1:$($blanketPledge):0, 2:0:$moneyOpen, 2:0:$moneyKeep]; 0" "$($m.Status) $($m.Data.totalCount) rows [$($kinds -join ', ')]; $($d2.Data.totalCount)" ($m.Status -eq 200 -and [int]$m.Data.totalCount -eq 3 -and $kinds -contains "1:$($blanketPledge):0" -and $kinds -contains "2:0:$moneyOpen" -and $kinds -contains "2:0:$moneyKeep" -and $kinds -notcontains "2:0:$moneyPaid" -and [int]$d2.Data.totalCount -eq 0)

    $x1 = Invoke-Api 'DELETE' "Commitment/DeleteMine?commitmentId=$blanketPledge" $null $donor2Token
    $x2 = Invoke-Api 'DELETE' "Commitment/DeleteMine?donationId=$moneyOpen" $null $donor2Token
    $x3 = Invoke-Api 'PUT' 'Commitment/SavePledges' @{ eventId = $giftEvent; donorTypeId = 1; lines = @(@{ itemId = $blankets; quantity = 0 }) } $donor2Token
    $x4 = Invoke-Api 'DELETE' "Commitment/DeleteMine?commitmentId=$blanketPledge&donationId=$moneyOpen" $null $donorToken
    $kept = Get-SqlValue "SELECT CONCAT((SELECT CONCAT(CommittedQuantity, '') FROM Donor.Commitments WHERE CommitmentId = $blanketPledge), '|', (SELECT CONCAT(ISNULL(IsDeleted, 0), '') FROM Donor.Donations WHERE DonationId = $moneyOpen))"
    Add-Case 'D2-P11' 'The second donor deletes the donor''s item pledge and money pledge, and saves 0 for the same item (only his own pledges are touched); a delete naming both' '404; 404; 200 removed 0; 400 Select One Pledge To Delete.; both unchanged' "$($x1.Status); $($x2.Status); $($x3.Status) removed $($x3.Data.removedCount); $($x4.Status) $(@($x4.Body.errors)[0].message); $kept" ($x1.Status -eq 404 -and $x2.Status -eq 404 -and $x3.Status -eq 200 -and [int]$x3.Data.removedCount -eq 0 -and $x4.Status -eq 400 -and @($x4.Body.errors)[0].message -eq 'Select One Pledge To Delete.' -and $kept -eq '8|0')

    $pp = Invoke-Api 'DELETE' "Commitment/DeleteMine?donationId=$moneyPaid" $null $donorToken
    $po = Invoke-Api 'DELETE' "Commitment/DeleteMine?donationId=$moneyOpen" $null $donorToken
    $again = Invoke-Api 'DELETE' "Commitment/DeleteMine?donationId=$moneyOpen" $null $donorToken
    $flags = Get-SqlValue "SELECT STRING_AGG(CONCAT(DonationId, ':', ISNULL(IsDeleted, 0)), ',') WITHIN GROUP (ORDER BY DonationId) FROM Donor.Donations WHERE DonationId IN ($moneyOpen, $moneyPaid)"
    Add-Case 'D2-P12' 'Delete the paid money pledge; the unpaid one (marked deleted, the row stays, defect 13); the same again' "422 A Paid Pledge Cannot Be Deleted.; 200 Deleted successfully.; 404; $($moneyOpen):1,$($moneyPaid):0" "$($pp.Status) $($pp.Message); $($po.Status) $($po.Message); $($again.Status); $flags" ($pp.Status -eq 422 -and $pp.Message -eq 'A Paid Pledge Cannot Be Deleted.' -and $po.Status -eq 200 -and $po.Message -eq 'Deleted successfully.' -and $again.Status -eq 404 -and $flags -eq "$($moneyOpen):1,$($moneyPaid):0")
    #endregion

    #region Pledge
    $r = Invoke-Api 'GET' 'Pledge/GetList' $null ''
    $d = Invoke-Api 'GET' 'Pledge/GetList' $null $donorToken
    $s = Invoke-Api 'GET' 'Pledge/GetStatus' $null $saToken
    $c = Invoke-Api 'POST' 'Pledge/Confirm' @{ eventId = $giftEvent; lines = @(@{ commitmentId = $blanketPledge; quantity = 1; estimatedAmount = 0; receivedBy = $adminA }) } $donorToken
    Add-Case 'D2-Q01' 'Pledges list without a token; as a Donor; status as the retired SuperAdmin (no token); a confirm as a Donor' '401; 403; 401; 403' "$($r.Status); $($d.Status); $($s.Status); $($c.Status)" ($r.Status -eq 401 -and $d.Status -eq 403 -and $s.Status -eq 401 -and $c.Status -eq 403)

    $l = Invoke-Api 'GET' "Pledge/GetList?eventId=$giftEvent&donorTypeId=1" $null $adminToken
    $rowsA = @($l.Data.items | ForEach-Object { "$($_.kindId):$($_.giftName):$($_.committedQuantity):$($_.amount)" })
    $lb = Invoke-Api 'GET' 'Pledge/GetList?donorTypeId=1' $null $adminBToken
    $lg = Invoke-Api 'GET' "Pledge/GetList?eventId=$giftEvent&donorTypeId=2" $null $adminToken
    Add-Case 'D2-Q02' 'Pledges of A for the gift event, individuals: the open item pledge and the unpaid money pledge (not the deleted or the paid one); the list of B; the group type' "200 2 [1:Blankets:8:, 2:Cash::40.00]; 0; 0" "$($l.Status) $($l.Data.totalCount) [$($rowsA -join ', ')]; $($lb.Data.totalCount); $($lg.Data.totalCount)" ($l.Status -eq 200 -and [int]$l.Data.totalCount -eq 2 -and $rowsA -contains '1:Blankets:8:' -and $rowsA -contains '2:Cash::40.00' -and [int]$lb.Data.totalCount -eq 0 -and [int]$lg.Data.totalCount -eq 0)

    $cf = Invoke-Api 'GET' "Pledge/GetConfirmation?donorId=$donorId&eventId=$giftEvent&donorTypeId=1" $null $adminToken
    $cb = Invoke-Api 'GET' "Pledge/GetConfirmation?donorId=$donorId&eventId=$giftEvent&donorTypeId=1" $null $adminBToken
    $receivers = @($cf.Data.receivers | ForEach-Object { [int]$_.userId })
    Add-Case 'D2-Q03' 'Confirm Donation page as Admin A: the donor, the event, the open pledge, the Admins of A as receivers (not the donor); as Admin B' "200 $($mail.donor) 1 pledge 8, receivers contain $adminA not $donorId; 404" "$($cf.Status) $($cf.Data.donor.email) $(@($cf.Data.pledges).Count) pledge $(@($cf.Data.pledges)[0].committedQuantity), receivers [$($receivers -join ',')]; $($cb.Status)" ($cf.Status -eq 200 -and $cf.Data.donor.email -eq $mail.donor -and @($cf.Data.pledges).Count -eq 1 -and [int]@($cf.Data.pledges)[0].committedQuantity -eq 8 -and $receivers -contains $adminA -and $receivers -notcontains $donorId -and $cb.Status -eq 404)

    $headersBefore = Get-SqlValue "SELECT CONCAT(COUNT(*), '') FROM Donor.InKindOrCashInHand WHERE OrganizationId IN ($orgA, $orgB) AND FromInHand = 0"
    $xb = Invoke-Api 'POST' 'Pledge/Confirm' @{ eventId = $giftEvent; lines = @(@{ commitmentId = $blanketPledge; quantity = 3; estimatedAmount = 30; receivedBy = $adminBId }) } $adminBToken
    $xr = Invoke-Api 'POST' 'Pledge/Confirm' @{ eventId = $giftEvent; lines = @(@{ commitmentId = $blanketPledge; quantity = 3; estimatedAmount = 30; receivedBy = $donorId }) } $adminToken
    $xe = Invoke-Api 'POST' 'Pledge/Confirm' @{ eventId = $otherEvent; lines = @(@{ commitmentId = $blanketPledge; quantity = 3; estimatedAmount = 30; receivedBy = $adminA }) } $adminToken
    $legacyOpen = Get-SqlValue "SELECT TOP (1) CONCAT(CommitmentId, '|', EventId) FROM Donor.Commitments WHERE ISNULL(IsItemReceived, 0) = 0 AND CommitmentId < 100 ORDER BY CommitmentId"
    $xl = Invoke-Api 'POST' 'Pledge/Confirm' @{ eventId = [int]$legacyOpen.Split('|')[1]; lines = @(@{ commitmentId = [int]$legacyOpen.Split('|')[0]; quantity = 1; estimatedAmount = 1; receivedBy = $adminA }) } $adminToken
    $headersAfter = Get-SqlValue "SELECT CONCAT(COUNT(*), '|', (SELECT CONCAT(CommittedQuantity, ':', ISNULL(IsItemReceived, 0)) FROM Donor.Commitments WHERE CommitmentId = $blanketPledge)) FROM Donor.InKindOrCashInHand WHERE OrganizationId IN ($orgA, $orgB) AND FromInHand = 0"
    Add-Case 'D2-Q04' 'Confirm refused: as Admin B (another organisation''s pledge); Received By the donor (not an Admin); the pledge under another event; a legacy pledge of another organisation; nothing written' "404; 422 Received By Must Be An Admin Of The Organization.; 404; 404; $headersBefore|8:0" "$($xb.Status); $($xr.Status) $($xr.Message); $($xe.Status); $($xl.Status); $headersAfter" ($xb.Status -eq 404 -and $xr.Status -eq 422 -and $xr.Message -eq 'Received By Must Be An Admin Of The Organization.' -and $xe.Status -eq 404 -and $xl.Status -eq 404 -and $headersAfter -eq "$headersBefore|8:0")

    $r = Invoke-Api 'POST' 'Pledge/Confirm' @{ eventId = $giftEvent; lines = @(@{ commitmentId = $blanketPledge; quantity = 3; estimatedAmount = 30.25; receivedBy = $adminA }) } $adminToken
    $state = Get-SqlValue "SELECT STRING_AGG(CONCAT(CommittedQuantity, ':', ISNULL(IsItemReceived, 0), ':', CASE WHEN ReceivedOn IS NULL THEN '-' ELSE 'd' END, ':', DonatedDonorId), ',') WITHIN GROUP (ORDER BY IsItemReceived, CommitmentId) FROM Donor.Commitments WHERE EventId = $giftEvent AND ItemId = $blankets"
    $receipt = Get-SqlValue "SELECT CONCAT(h.FromInHand, '|', h.DonorTypeId, '|', h.DonatedByGroup, '|', h.DonatedDonorId, '|', h.DonationType, '|', h.OrganizationId, '|', h.ReceivedBy, '|', h.IsInkindEvent, '|', h.IsOrgDonation, '|', g.InkindItemId, '|', g.InkindQuantity, '|', g.IsInkind, '|', g.EstimatedAmount) FROM Donor.InKindOrCashInHand AS h INNER JOIN Donor.Ref_InKindOrGiftDetails AS g ON g.Ref_InHandId = h.InHandId WHERE h.OrganizationId = $orgA AND h.FromInHand = 0"
    Add-Case 'D2-Q05' 'Partial receipt of 3 of 8: the rest (5) stays open and a received pledge of 3 is added (the legacy closed the pledge, defect 10); one header and one gift line as the legacy confirmed rows' "200 Saved successfully. receipts 1 closed 0; 5:0:-:$donorId,3:1:d:$donorId; 0|1|0|$donorId|2|$orgA|$adminA|1|0|$blankets|3|1|30.25" "$($r.Status) $($r.Message) receipts $($r.Data.receiptCount) closed $($r.Data.closedCount); $state; $receipt" ($r.Status -eq 200 -and $r.Message -eq 'Saved successfully.' -and [int]$r.Data.receiptCount -eq 1 -and [int]$r.Data.closedCount -eq 0 -and $state -eq "5:0:-:$donorId,3:1:d:$donorId" -and $receipt -eq "0|1|0|$donorId|2|$orgA|$adminA|1|0|$blankets|3|1|30.25")

    $st = Invoke-Api 'GET' "Pledge/GetStatus?eventId=$giftEvent" $null $adminToken
    $bl = @($st.Data.items | Where-Object { $_.itemId -eq $blankets })[0]
    $ri = @($st.Data.items | Where-Object { $_.itemId -eq $rice })[0]
    $blReceived = [int](Get-SqlValue "SELECT CONCAT(ISNULL(SUM(g.InkindQuantity), 0), '') FROM Donor.Ref_InKindOrGiftDetails AS g INNER JOIN Donor.InKindOrCashInHand AS h ON h.InHandId = g.Ref_InHandId WHERE g.InkindItemId = $blankets AND h.EventId = $giftEvent AND h.DonationType = 2 AND h.IsInkindEvent = 1")
    $blYet = [Math]::Max(8 - $blReceived, 0)
    $stb = Invoke-Api 'GET' 'Pledge/GetStatus' $null $adminBToken
    Add-Case 'D2-Q06' 'Pledge Status of the gift event: Blankets committed 8 (open 5 + received 3), received = every receipt, yet to receive never below 0; Rice (receipts, no pledge) listed with 0 yet to receive (defect 9); the status of B' "200 Blankets 50/8/$blReceived/$blYet; Rice 0/>0/0; 0" "$($st.Status) Blankets $($bl.requiredQuantity)/$($bl.committedQuantity)/$($bl.receivedQuantity)/$($bl.yetToReceive); Rice $($ri.committedQuantity)/$($ri.receivedQuantity)/$($ri.yetToReceive); $($stb.Data.totalCount)" ($st.Status -eq 200 -and [int]$bl.requiredQuantity -eq 50 -and [int]$bl.committedQuantity -eq 8 -and [int]$bl.receivedQuantity -eq $blReceived -and [int]$bl.yetToReceive -eq $blYet -and $null -ne $ri -and [int]$ri.committedQuantity -eq 0 -and [int]$ri.receivedQuantity -gt 0 -and [int]$ri.yetToReceive -eq 0 -and [int]$stb.Data.totalCount -eq 0)

    $r = Invoke-Api 'POST' 'Pledge/Confirm' @{ eventId = $giftEvent; lines = @(@{ commitmentId = $blanketPledge; quantity = 6; estimatedAmount = 0; receivedBy = $adminA }) } $adminToken
    $open = Get-SqlValue "SELECT CONCAT(COUNT(*), '') FROM Donor.Commitments WHERE EventId = $giftEvent AND ISNULL(IsItemReceived, 0) = 0"
    $cf = Invoke-Api 'GET' "Pledge/GetConfirmation?donorId=$donorId&eventId=$giftEvent&donorTypeId=1" $null $adminToken
    $dm = Invoke-Api 'DELETE' "Commitment/DeleteMine?commitmentId=$blanketPledge" $null $donorToken
    $mine = Invoke-Api 'GET' 'Commitment/GetMine' $null $donorToken
    Add-Case 'D2-Q07' 'A receipt above the rest (6 of 5) closes the pledge; nothing left to confirm; the received pledge cannot be deleted by the donor; My Commitments keeps only the unpaid money pledge' '200 closed 1; 0 open; 404; 404; 1 row' "$($r.Status) closed $($r.Data.closedCount); $open open; $($cf.Status); $($dm.Status); $($mine.Data.totalCount) row" ($r.Status -eq 200 -and [int]$r.Data.closedCount -eq 1 -and $open -eq '0' -and $cf.Status -eq 404 -and $dm.Status -eq 404 -and [int]$mine.Data.totalCount -eq 1)

    $ih = Invoke-Api 'GET' "Donation/GetInHand?eventId=$giftEvent&pageSize=100" $null $adminToken
    $confirmedRows = @($ih.Data.items | Where-Object { $_.giftName -eq 'Blankets' -and $_.isInKind -and ([int]$_.quantity -eq 3 -or [int]$_.quantity -eq 6) }).Count
    Add-Case 'D2-Q08' 'The confirmed receipts count as in-kind gifts in the In-Hand list of A (as the legacy views counted them)' '2 Blankets rows (3 and 6)' "$confirmedRows rows" ($confirmedRows -eq 2)
    #endregion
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
DECLARE @Headers TABLE (InHandId int PRIMARY KEY);
INSERT INTO @Headers SELECT InHandId FROM Donor.InKindOrCashInHand WHERE OrganizationId IN (SELECT OrganizationId FROM @Orgs);
DECLARE @Users TABLE (UserId int PRIMARY KEY);
INSERT INTO @Users SELECT UserId FROM dbo.UserDetails WHERE Email LIKE '$tag.%$domain';
DELETE FROM Donor.Commitments WHERE EventId IN (SELECT e.EventId FROM Donor.Event AS e WHERE e.OrgId IN (SELECT OrganizationId FROM @Orgs)) OR DonatedDonorId IN (SELECT UserId FROM @Users);
DELETE FROM Donor.Donations WHERE DonorId IN (SELECT UserId FROM @Users);
DELETE FROM Donor.Ref_InHandCashDetails WHERE Ref_InHandId IN (SELECT InHandId FROM @Headers);
DELETE FROM Donor.Ref_InHandChequeDetails WHERE Ref_InHandId IN (SELECT InHandId FROM @Headers);
DELETE FROM Donor.Ref_InKindOrGiftDetails WHERE Ref_InHandId IN (SELECT InHandId FROM @Headers);
DELETE FROM Donor.InKindOrCashInHand WHERE InHandId IN (SELECT InHandId FROM @Headers);
DELETE gm FROM Donor.DonorGroupMembers AS gm INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId WHERE g.OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM Donor.GroupsDetails WHERE OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE m FROM Donor.EventImage AS m INNER JOIN Donor.Event AS e ON e.EventId = m.EventId WHERE e.OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE t FROM Donor.EventItem AS t INNER JOIN Donor.Event AS e ON e.EventId = t.EventId WHERE e.OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM Donor.Event WHERE OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE FROM Donor.OrgDonationPurposeCategory WHERE OrgId IN (SELECT OrganizationId FROM @Orgs);
DELETE r FROM Donor.Ref_DonorDetails AS r INNER JOIN dbo.UserDetails AS u ON u.UserId = r.DonorId WHERE u.Email LIKE '$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE '$tag.%$domain';
DELETE FROM dbo.Organizations WHERE OrganizationId IN (SELECT OrganizationId FROM @Orgs);
COMMIT TRANSACTION;
SELECT CAST((SELECT COUNT(*) FROM Donor.Commitments WHERE DonatedDonorId IN (SELECT UserId FROM @Users) OR EventId IN ($(if ($testEvents.Count) { $testEvents -join ',' } else { '0' }))) + (SELECT COUNT(*) FROM Donor.Donations WHERE DonorId IN (SELECT UserId FROM @Users)) + (SELECT COUNT(*) FROM Donor.InKindOrCashInHand WHERE InHandId IN (SELECT InHandId FROM @Headers) OR OrganizationId IN (SELECT OrganizationId FROM @Orgs)) + (SELECT COUNT(*) FROM Donor.Ref_InHandCashDetails WHERE Ref_InHandId IN (SELECT InHandId FROM @Headers)) + (SELECT COUNT(*) FROM Donor.Ref_InHandChequeDetails WHERE Ref_InHandId IN (SELECT InHandId FROM @Headers)) + (SELECT COUNT(*) FROM Donor.Ref_InKindOrGiftDetails WHERE Ref_InHandId IN (SELECT InHandId FROM @Headers)) + (SELECT COUNT(*) FROM Donor.GroupsDetails WHERE GroupName LIKE 'E2E % $tag') + (SELECT COUNT(*) FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org % $tag') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE '$tag.%$domain') + (SELECT COUNT(*) FROM Donor.Event WHERE EventName LIKE 'E2E % $tag') + (SELECT COUNT(*) FROM Donor.OrgDonationPurposeCategory WHERE CategoryName LIKE '%$tag%') + (SELECT COUNT(*) FROM Donor.Event AS e WHERE e.EventId IN ($(if ($testEvents.Count) { $testEvents -join ',' } else { '0' }))) AS varchar(12));
"@
    $left = Get-SqlValue $cleanup
    $leftFiles = 0; foreach ($id in $testEvents) { $leftFiles += (Get-EventFiles $id).Count }
    Add-Case 'D2-99' 'Cleanup: the test organisations, accounts, groups, events (items, images), categories, pledges, money pledges, in-hand headers (confirmed receipts included) and their cash, cheque and gift rows, and the uploaded event images are removed' '0 rows, 0 files left' "$left rows, $leftFiles files left" ($left -eq '0' -and $leftFiles -eq 0)
    $env:SQLCMDPASSWORD = $null
    $http.Dispose()
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$results | Where-Object { $_.Status -ne 'Pass' } | Format-List Id, Case, Expected, Actual | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
