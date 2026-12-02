# End-to-end checks of Diocese phase 2, item 2.2 and 2.3 (General Settings: id prefixes, Google Calendar fields, banners, logo, digital signature) against a
# running Diocese API and a database that scripts 001 to 077 and 1.GoLiveScript/001 were applied to. Usage (the API must be running; direct:
# http://localhost:5083, through the gateway: http://localhost:5080/diocese):
#   $env:E2E_ADMIN_EMAIL = 'admin@local.test'; $env:E2E_ADMIN_PASSWORD = '<the password of the diocese administrator>'
#   powershell -File e2e-phase2-settings.ps1 [-BaseUrl http://localhost:5083] [-SqlServer .\SQLEXPRESS] [-Database optionccom_parish_local] [-FileRoot <Doc_BasePath of the API>]
# The database is reached with Windows authentication (-E) unless -UseUserSecrets is given, which reads ConnectionStrings:ConnString from the user-secrets of the
# Diocese API project (the shared development server). No password is written to a file or printed. The script changes the settings, banners, logo and
# signature of the administrator's diocese and the access right of the administrator's role on the General Settings feature (35), and puts everything back
# in the finally block (settings row, banners and the rights row as found; the files it created are removed by the API when their rows go).
param(
    [string]$BaseUrl = 'http://localhost:5083',
    [string]$SqlServer = '.\SQLEXPRESS',
    [string]$Database = 'optionccom_parish_local',
    [string]$FileRoot = '',
    [switch]$UseUserSecrets
)

$ErrorActionPreference = 'Stop'
$email = $env:E2E_ADMIN_EMAIL
$password = $env:E2E_ADMIN_PASSWORD
if (-not $email -or -not $password) { throw 'Set E2E_ADMIN_EMAIL and E2E_ADMIN_PASSWORD (the Diocese administrator) in the environment.' }
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')

#region Database access
$sqlArguments = @('-S', $SqlServer, '-d', $Database, '-C', '-I', '-b', '-W', '-h', '-1', '-s', '|')
if ($UseUserSecrets)
{
    $project = Join-Path $repo 'Source\Backend\src\Services\Diocese\CatholicConnect.Diocese.API'
    $line = (dotnet user-secrets list --project $project) | Where-Object { $_ -like 'ConnectionStrings:ConnString*' } | Select-Object -First 1
    if (-not $line) { throw 'ConnectionStrings:ConnString is not in the user-secrets of the Diocese API project.' }
    $parts = @{}
    foreach ($pair in $line.Substring($line.IndexOf('=') + 1).Trim().Split(';')) { if ($pair -match '^\s*([^=]+)=(.*)$') { $parts[$Matches[1].Trim().ToLower()] = $Matches[2].Trim() } }
    $server = $parts['server']; if (-not $server) { $server = $parts['data source'] }
    $db = $parts['database']; if (-not $db) { $db = $parts['initial catalog'] }
    $user = $parts['user id']; if (-not $user) { $user = $parts['uid'] }
    $env:SQLCMDPASSWORD = $parts['password']; if (-not $env:SQLCMDPASSWORD) { $env:SQLCMDPASSWORD = $parts['pwd'] }
    $sqlArguments = @('-S', $server, '-U', $user, '-d', $db, '-C', '-I', '-b', '-W', '-h', '-1', '-s', '|')
}
else
{
    $sqlArguments += '-E'
}

function Invoke-Sql([string]$query)
{
    $output = & sqlcmd @sqlArguments -Q "SET NOCOUNT ON; $query"
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $output" }
    return $output
}
#endregion

#region Helpers
$results = New-Object System.Collections.Generic.List[object]
function Add-Case([string]$id, [string]$case, [string]$expected, [string]$actual, [bool]$pass)
{
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Expected = $expected; Actual = $actual; Status = $(if ($pass) { 'Pass' } else { 'Fail' }) })
}

function Invoke-Api([string]$method, [string]$controller, [string]$action, $body, [string]$token, [string]$query = '')
{
    $headers = @{}
    if ($token) { $headers['Authorization'] = "Bearer $token" }
    $arguments = @{ Uri = "$BaseUrl/api/v1/$controller/$action$query"; Method = $method; Headers = $headers; UseBasicParsing = $true }
    if ($null -ne $body) { $arguments['Body'] = ($body | ConvertTo-Json -Compress -Depth 5); $arguments['ContentType'] = 'application/json' }
    try
    {
        $response = Invoke-WebRequest @arguments
        $raw = $response.Content; $status = [int]$response.StatusCode; $type = $response.Headers['Content-Type']
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        $status = [int]$failure.StatusCode; $type = ''
        $reader = New-Object System.IO.StreamReader($failure.GetResponseStream())
        $raw = $reader.ReadToEnd()
    }
    $parsed = $null
    if ($raw -is [string] -and $raw) { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = $status; Raw = $raw; Type = [string]$type; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }) }
}

function Invoke-Upload([string]$method, [string]$action, [string]$fileName, [byte[]]$content, [string]$token)
{
    # Windows PowerShell 5.1 has no -Form: the multipart body is built by hand (one file part named Image).
    $boundary = "----e2e$([guid]::NewGuid().ToString('N'))"
    $head = [Text.Encoding]::ASCII.GetBytes("--$boundary`r`nContent-Disposition: form-data; name=`"Image`"; filename=`"$fileName`"`r`nContent-Type: application/octet-stream`r`n`r`n")
    $tail = [Text.Encoding]::ASCII.GetBytes("`r`n--$boundary--`r`n")
    $body = New-Object byte[] ($head.Length + $content.Length + $tail.Length)
    [Array]::Copy($head, 0, $body, 0, $head.Length); [Array]::Copy($content, 0, $body, $head.Length, $content.Length); [Array]::Copy($tail, 0, $body, $head.Length + $content.Length, $tail.Length)
    try
    {
        $response = Invoke-WebRequest -Uri "$BaseUrl/api/v1/DioceseSetting/$action" -Method $method -Headers @{ Authorization = "Bearer $token" } -Body $body -ContentType "multipart/form-data; boundary=$boundary" -UseBasicParsing
        $raw = $response.Content; $status = [int]$response.StatusCode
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
    return [pscustomobject]@{ Status = $status; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }) }
}

function Get-Image([string]$kind, [int]$size)
{
    # A PNG or JPEG signature followed by filler bytes: enough for the server's signature check.
    $signature = if ($kind -eq 'png') { [byte[]](0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A) } else { [byte[]](0xFF, 0xD8, 0xFF, 0xE0) }
    $bytes = New-Object byte[] ([Math]::Max($size, $signature.Length + 4))
    [Array]::Copy($signature, 0, $bytes, 0, $signature.Length)
    return , $bytes
}
#endregion

$token = $null; $adminId = $null; $dioceseId = $null; $roleId = $null; $rightBefore = $null; $hadSettings = $false
try
{
    #region Sign in and remember what to restore
    $signIn = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $email; password = $password } $null
    Add-Case 'ST-1' 'Sign in as the diocese administrator' '200 with a token' "$($signIn.Status)" ($signIn.Status -eq 200 -and $signIn.Data.token)
    $token = $signIn.Data.token
    if (-not $token) { throw 'Cannot continue without a token.' }
    $adminId = [int](Invoke-Sql "SELECT Id FROM dbo.UserDetails WHERE Email = N'$email'")
    $dioceseId = [int](Invoke-Sql "SELECT DioceseId FROM dbo.UserDetails WHERE Id = $adminId")
    $roleId = [int]$signIn.Data.roles[0].roleId
    $rightBefore = (Invoke-Sql "SELECT AccessRight FROM Diocese.ModuleRight WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = 35")
    $hadSettings = [int](Invoke-Sql "SELECT COUNT(*) FROM Diocese.DioceseSetting WHERE DioceseId = $dioceseId") -gt 0
    #endregion

    #region Anonymous and read
    $anonymous = Invoke-Api 'GET' 'DioceseSetting' 'GetSetting' $null $null
    Add-Case 'ST-2' 'Anonymous call is refused' '401' "$($anonymous.Status)" ($anonymous.Status -eq 401)

    $get = Invoke-Api 'GET' 'DioceseSetting' 'GetSetting' $null $token
    Add-Case 'ST-3' 'Get the settings' '200 and the diocese of the token' "$($get.Status) diocese $($get.Data.setting.dioceseId)" ($get.Status -eq 200 -and $get.Data.setting.dioceseId -eq $dioceseId)
    #endregion

    #region Save settings
    $save = Invoke-Api 'PUT' 'DioceseSetting' 'SaveSetting' @{ isAutoCode = $true; vicariatePrefix = 'VIC'; parishPrefix = 'PAR'; missionParishPrefix = 'MIS'; staffPrefix = 'STF'; googleCalendarId = 'cal-id'; googleCalendarUrl = 'https://example.test/cal' } $token
    Add-Case 'ST-4' 'Save automatic ids with the four prefixes and the Google fields' '200 Updated successfully.' "$($save.Status) $($save.Message)" ($save.Status -eq 200 -and $save.Message -eq 'Updated successfully.')

    $get = Invoke-Api 'GET' 'DioceseSetting' 'GetSetting' $null $token
    $s = $get.Data.setting
    Add-Case 'ST-5' 'The saved values are read back' 'automatic, VIC PAR MIS STF, cal-id' "$($s.isAutoCode) $($s.vicariatePrefix) $($s.parishPrefix) $($s.missionParishPrefix) $($s.staffPrefix) $($s.googleCalendarId)" ($s.isAutoCode -eq $true -and $s.vicariatePrefix -eq 'VIC' -and $s.parishPrefix -eq 'PAR' -and $s.missionParishPrefix -eq 'MIS' -and $s.staffPrefix -eq 'STF' -and $s.googleCalendarId -eq 'cal-id')

    $missing = Invoke-Api 'PUT' 'DioceseSetting' 'SaveSetting' @{ isAutoCode = $true; vicariatePrefix = 'VIC'; parishPrefix = ''; missionParishPrefix = 'MIS'; staffPrefix = 'STF' } $token
    Add-Case 'ST-6' 'Automatic ids with a missing prefix' '400 Every Id Prefix Is Required For Automatic Ids.' "$($missing.Status) $($missing.Raw)" ($missing.Status -eq 400 -and $missing.Raw -like '*Every Id Prefix Is Required For Automatic Ids.*')

    $long = Invoke-Api 'PUT' 'DioceseSetting' 'SaveSetting' @{ isAutoCode = $true; vicariatePrefix = ('a' * 16); parishPrefix = 'PAR'; missionParishPrefix = 'MIS'; staffPrefix = 'STF' } $token
    Add-Case 'ST-7' 'A prefix of 16 characters' '400 An Id Prefix Must Be 15 Characters Or Fewer.' "$($long.Status) $($long.Raw)" ($long.Status -eq 400 -and $long.Raw -like '*An Id Prefix Must Be 15 Characters Or Fewer.*')

    $google = Invoke-Api 'PUT' 'DioceseSetting' 'SaveSetting' @{ isAutoCode = $false; googleCalendarUrl = ('u' * 501) } $token
    Add-Case 'ST-8' 'A Google Calendar url of 501 characters' '400 The Google Calendar Url Must Be 500 Characters Or Fewer.' "$($google.Status) $($google.Raw)" ($google.Status -eq 400 -and $google.Raw -like '*The Google Calendar Url Must Be 500 Characters Or Fewer.*')

    $manual = Invoke-Api 'PUT' 'DioceseSetting' 'SaveSetting' @{ isAutoCode = $false; vicariatePrefix = 'VIC'; parishPrefix = 'PAR' } $token
    $get = Invoke-Api 'GET' 'DioceseSetting' 'GetSetting' $null $token
    $s = $get.Data.setting
    Add-Case 'ST-9' 'Typed ids keep no prefix' '200 and every prefix empty' "$($manual.Status) isAuto=$($s.isAutoCode) vic=$($s.vicariatePrefix) par=$($s.parishPrefix)" ($manual.Status -eq 200 -and $s.isAutoCode -eq $false -and -not $s.vicariatePrefix -and -not $s.parishPrefix)
    #endregion

    #region Banners
    $bad = Invoke-Upload 'POST' 'SaveBanner' 'evil.png' ([Text.Encoding]::ASCII.GetBytes('<script>alert(1)</script>')) $token
    Add-Case 'ST-10' 'A script named .png is refused' '400 An Image Must Be A PNG Or JPEG Image.' "$($bad.Status) $(($bad.Body.errors | ForEach-Object { $_.message }) -join ' ')" ($bad.Status -eq 400 -and (($bad.Body.errors | ForEach-Object { $_.message }) -join ' ') -like '*An Image Must Be A PNG Or JPEG Image.*')

    $big = Invoke-Upload 'POST' 'SaveBanner' 'big.png' (Get-Image 'png' (2MB + 10)) $token
    Add-Case 'ST-11' 'A banner over 2 MB' '400 A Banner Image Must Be 2 MB Or Smaller.' "$($big.Status) $(($big.Body.errors | ForEach-Object { $_.message }) -join ' ')" ($big.Status -eq 400 -and (($big.Body.errors | ForEach-Object { $_.message }) -join ' ') -like '*A Banner Image Must Be 2 MB Or Smaller.*')

    $first = Invoke-Upload 'POST' 'SaveBanner' 'one.png' (Get-Image 'png' 2048) $token
    Add-Case 'ST-12' 'Upload a PNG banner' '201 Saved successfully. and an id' "$($first.Status) $($first.Message) id=$($first.Data)" ($first.Status -eq 201 -and $first.Message -eq 'Saved successfully.' -and [int]$first.Data -gt 0)
    $bannerId = [int]$first.Data

    $image = Invoke-WebRequest -Uri "$BaseUrl/api/v1/DioceseSetting/GetBanner?id=$bannerId" -Headers @{ Authorization = "Bearer $token" } -UseBasicParsing
    Add-Case 'ST-13' 'The banner is served as an image' '200 image/png, 2048 bytes, nosniff' "$($image.StatusCode) $($image.Headers['Content-Type']) $($image.Content.Length) $($image.Headers['X-Content-Type-Options'])" ($image.StatusCode -eq 200 -and $image.Headers['Content-Type'] -eq 'image/png' -and $image.Content.Length -eq 2048 -and $image.Headers['X-Content-Type-Options'] -eq 'nosniff')

    $get = Invoke-Api 'GET' 'DioceseSetting' 'GetSetting' $null $token
    Add-Case 'ST-14' 'The banner is listed without a stored file name' '1 banner, original name one.png, no storedFileName' "count=$(@($get.Data.banners).Count) name=$($get.Data.banners[0].originalFileName)" (@($get.Data.banners).Count -eq 1 -and $get.Data.banners[0].originalFileName -eq 'one.png' -and -not ($get.Raw -like '*storedFileName*'))

    $ids = @($bannerId)
    for ($i = 2; $i -le 10; $i++) { $more = Invoke-Upload 'POST' 'SaveBanner' "b$i.jpg" (Get-Image 'jpeg' 1024) $token; $ids += [int]$more.Data }
    $eleventh = Invoke-Upload 'POST' 'SaveBanner' 'b11.png' (Get-Image 'png' 1024) $token
    Add-Case 'ST-15' 'The eleventh banner is refused' '409 The Diocese Already Has The Maximum Of 10 Banner Images.' "$($eleventh.Status) $($eleventh.Message)" ($eleventh.Status -eq 409 -and $eleventh.Message -eq 'The Diocese Already Has The Maximum Of 10 Banner Images.')

    if ($FileRoot)
    {
        $onDisk = @(Get-ChildItem (Join-Path $FileRoot 'Dioceses\Banners') -File -ErrorAction SilentlyContinue).Count
        Add-Case 'ST-16' 'Ten banner files on disk, none for the refused upload' '10 files' "$onDisk files" ($onDisk -eq 10)
    }

    $delete = Invoke-Api 'DELETE' 'DioceseSetting' 'DeleteBanner' $null $token "?id=$bannerId"
    Add-Case 'ST-17' 'Delete a banner' '200 Deleted successfully.' "$($delete.Status) $($delete.Message)" ($delete.Status -eq 200 -and $delete.Message -eq 'Deleted successfully.')
    $again = Invoke-Api 'DELETE' 'DioceseSetting' 'DeleteBanner' $null $token "?id=$bannerId"
    Add-Case 'ST-18' 'Delete it again' '404 No record found.' "$($again.Status) $($again.Message)" ($again.Status -eq 404)
    $gone = Invoke-Api 'GET' 'DioceseSetting' 'GetBanner' $null $token "?id=$bannerId"
    Add-Case 'ST-19' 'The deleted banner is not served' '404' "$($gone.Status)" ($gone.Status -eq 404)
    if ($FileRoot)
    {
        $onDisk = @(Get-ChildItem (Join-Path $FileRoot 'Dioceses\Banners') -File -ErrorAction SilentlyContinue).Count
        Add-Case 'ST-20' 'The deleted banner file was removed' '9 files' "$onDisk files" ($onDisk -eq 9)
    }

    $other = Invoke-Api 'GET' 'DioceseSetting' 'GetBanner' $null $token '?id=2147483000'
    Add-Case 'ST-21' 'A banner id of nobody' '404' "$($other.Status)" ($other.Status -eq 404)
    #endregion

    #region Logo and signature
    $noLogo = Invoke-Api 'GET' 'DioceseSetting' 'GetLogo' $null $token
    Add-Case 'ST-22' 'No logo yet' '404' "$($noLogo.Status)" ($noLogo.Status -eq 404)

    $logo = Invoke-Upload 'PUT' 'SaveLogo' 'logo.png' (Get-Image 'png' 4096) $token
    Add-Case 'ST-23' 'Upload the logo' '200 Updated successfully.' "$($logo.Status) $($logo.Message)" ($logo.Status -eq 200 -and $logo.Message -eq 'Updated successfully.')
    $logoImage = Invoke-WebRequest -Uri "$BaseUrl/api/v1/DioceseSetting/GetLogo" -Headers @{ Authorization = "Bearer $token" } -UseBasicParsing
    Add-Case 'ST-24' 'The logo is served as an image' '200 image/png 4096 bytes' "$($logoImage.StatusCode) $($logoImage.Headers['Content-Type']) $($logoImage.Content.Length)" ($logoImage.StatusCode -eq 200 -and $logoImage.Headers['Content-Type'] -eq 'image/png' -and $logoImage.Content.Length -eq 4096)

    $logo2 = Invoke-Upload 'PUT' 'SaveLogo' 'logo2.jpg' (Get-Image 'jpeg' 3000) $token
    $logoImage2 = Invoke-WebRequest -Uri "$BaseUrl/api/v1/DioceseSetting/GetLogo" -Headers @{ Authorization = "Bearer $token" } -UseBasicParsing
    Add-Case 'ST-25' 'Replace the logo' '200 and the new image (image/jpeg 3000 bytes)' "$($logo2.Status) $($logoImage2.Headers['Content-Type']) $($logoImage2.Content.Length)" ($logo2.Status -eq 200 -and $logoImage2.Headers['Content-Type'] -eq 'image/jpeg' -and $logoImage2.Content.Length -eq 3000)
    if ($FileRoot)
    {
        $onDisk = @(Get-ChildItem (Join-Path $FileRoot 'Dioceses\Logos') -File -ErrorAction SilentlyContinue).Count
        Add-Case 'ST-26' 'The replaced logo file was removed' '1 file' "$onDisk files" ($onDisk -eq 1)
    }

    $bigLogo = Invoke-Upload 'PUT' 'SaveLogo' 'big.png' (Get-Image 'png' (1MB + 10)) $token
    Add-Case 'ST-27' 'A logo over 1 MB' '400' "$($bigLogo.Status)" ($bigLogo.Status -eq 400)

    $sign = Invoke-Upload 'PUT' 'SaveSignature' 'sign.png' (Get-Image 'png' 1500) $token
    $signImage = Invoke-WebRequest -Uri "$BaseUrl/api/v1/DioceseSetting/GetSignature" -Headers @{ Authorization = "Bearer $token" } -UseBasicParsing
    Add-Case 'ST-28' 'Upload and read the digital signature' '200 Updated successfully. and image/png 1500 bytes' "$($sign.Status) $($sign.Message) $($signImage.Content.Length)" ($sign.Status -eq 200 -and $sign.Message -eq 'Updated successfully.' -and $signImage.Content.Length -eq 1500)
    $logoStill = Invoke-WebRequest -Uri "$BaseUrl/api/v1/DioceseSetting/GetLogo" -Headers @{ Authorization = "Bearer $token" } -UseBasicParsing
    Add-Case 'ST-29' 'The signature did not replace the logo' 'the logo is still 3000 bytes' "$($logoStill.Content.Length)" ($logoStill.Content.Length -eq 3000)

    $get = Invoke-Api 'GET' 'DioceseSetting' 'GetSetting' $null $token
    Add-Case 'ST-30' 'The settings say a logo and a signature exist' 'hasLogo and hasSignature true' "$($get.Data.setting.hasLogo) $($get.Data.setting.hasSignature)" ($get.Data.setting.hasLogo -eq $true -and $get.Data.setting.hasSignature -eq $true -and -not ($get.Raw -match 'storedFileName|logoFileName|signatureFileName'))
    #endregion

    #region Rights are enforced on the server
    Invoke-Sql "UPDATE Diocese.ModuleRight SET AccessRight = 2 WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = 35" | Out-Null
    $readOnlyGet = Invoke-Api 'GET' 'DioceseSetting' 'GetSetting' $null $token
    $readOnlyPut = Invoke-Api 'PUT' 'DioceseSetting' 'SaveSetting' @{ isAutoCode = $false } $token
    $readOnlyUpload = Invoke-Upload 'POST' 'SaveBanner' 'ro.png' (Get-Image 'png' 1024) $token
    $readOnlyDelete = Invoke-Api 'DELETE' 'DioceseSetting' 'DeleteBanner' $null $token "?id=$($ids[1])"
    Add-Case 'ST-31' 'Read Only: read works, every change is refused' 'GET 200, PUT 403, upload 403, delete 403' "$($readOnlyGet.Status) $($readOnlyPut.Status) $($readOnlyUpload.Status) $($readOnlyDelete.Status)" ($readOnlyGet.Status -eq 200 -and $readOnlyPut.Status -eq 403 -and $readOnlyUpload.Status -eq 403 -and $readOnlyDelete.Status -eq 403)

    Invoke-Sql "UPDATE Diocese.ModuleRight SET AccessRight = 0 WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = 35" | Out-Null
    $denyGet = Invoke-Api 'GET' 'DioceseSetting' 'GetSetting' $null $token
    $denyLogo = Invoke-Api 'GET' 'DioceseSetting' 'GetLogo' $null $token
    Add-Case 'ST-32' 'Deny: even reading is refused' 'GET 403 and GetLogo 403' "$($denyGet.Status) $($denyLogo.Status)" ($denyGet.Status -eq 403 -and $denyLogo.Status -eq 403)
    #endregion
}
finally
{
    #region Clean up
    if ($dioceseId)
    {
        if ($null -ne $rightBefore -and "$rightBefore" -ne '') { Invoke-Sql "UPDATE Diocese.ModuleRight SET AccessRight = $rightBefore WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = 35" | Out-Null }
        if ($token)
        {
            $left = Invoke-Api 'GET' 'DioceseSetting' 'GetSetting' $null $token
            foreach ($banner in @($left.Data.banners)) { Invoke-Api 'DELETE' 'DioceseSetting' 'DeleteBanner' $null $token "?id=$($banner.id)" | Out-Null }
        }
        if (-not $hadSettings) { Invoke-Sql "DELETE FROM Diocese.BannerImage WHERE DioceseId = $dioceseId; DELETE FROM Diocese.DioceseSetting WHERE DioceseId = $dioceseId" | Out-Null }
    }
    #endregion
}

$results | Select-Object Id, Status, Case, @{ n = 'Actual'; e = { $a = [string]$_.Actual; if ($a.Length -gt 80) { $a.Substring(0, 80) + '...' } else { $a } } } | Format-Table -AutoSize | Out-String -Width 250 | Write-Host
$failed = @($results | Where-Object { $_.Status -ne 'Pass' })
Write-Host "Cases: $($results.Count), passed: $($results.Count - $failed.Count), failed: $($failed.Count)"
foreach ($f in $failed) { Write-Host ("FAIL $($f.Id): expected [$($f.Expected)] actual [$($f.Actual)]") }
if ($failed.Count -gt 0) { exit 1 }
