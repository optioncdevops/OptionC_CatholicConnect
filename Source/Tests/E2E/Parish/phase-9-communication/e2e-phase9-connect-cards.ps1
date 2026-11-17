# End-to-end checks of Parish phase 9 step C (the connect cards: rights, the type rules, the roles, the visibility by role, dates and authorship, the background
# and gallery images through the API, the author rule) against a running Parish API and the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase9-connect-cards.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written. The file
# folder is ApplicationFilePath:Doc_BasePath of the API's appsettings.Development.json (not a secret).
# The script creates a fictional diocese with two parishes, Read Only on Connect Cards (18) for the Member role of the parish, an administrator, a staff user and
# a member of the parish and an administrator of parish two (e-mails ending @e2e.catholicconnect.local, random passwords generated here); it removes every row
# and every file it created in the finally block. No existing row is changed.
param([string]$BaseUrl = 'http://localhost:5084')

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$project = Join-Path $repo 'Source\Backend\src\Services\Parish\CatholicConnect.Parish.API'
#region Database access
$line = (dotnet user-secrets list --project $project) | Where-Object { $_ -like 'ConnectionStrings:ConnString*' } | Select-Object -First 1
if (-not $line) { throw 'ConnectionStrings:ConnString is not in the user-secrets of the Parish API project.' }
$parts = @{}
foreach ($pair in $line.Substring($line.IndexOf('=') + 1).Trim().Split(';')) { if ($pair -match '^\s*([^=]+)=(.*)$') { $parts[$Matches[1].Trim().ToLower()] = $Matches[2].Trim() } }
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
function Add-Case([string]$id, [string]$case, [string]$expected, [string]$actual, [bool]$pass)
{
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Expected = $expected; Actual = $actual; Status = $(if ($pass) { 'Pass' } else { 'Fail' }) })
}

function ConvertTo-Answer([int]$status, [string]$raw)
{
    $parsed = $null
    if ($raw) { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = $status; Raw = $raw; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }) }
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
        return ConvertTo-Answer ([int]$response.StatusCode) $response.Content
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        return ConvertTo-Answer ([int]$failure.StatusCode) ((New-Object System.IO.StreamReader($failure.GetResponseStream())).ReadToEnd())
    }
}

function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}
#endregion


#region File calls
function Invoke-Multipart([string]$base, [string]$method, [string]$action, [object[]]$fields, [byte[]]$bytes, [string]$fileField, [string]$fileName, [string]$token)
{
    $client = New-Object System.Net.Http.HttpClient
    try
    {
        if ($token) { $client.DefaultRequestHeaders.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
        $content = New-Object System.Net.Http.MultipartFormDataContent
        for ($k = 0; $k -lt $fields.Count; $k += 2) { if ($null -ne $fields[$k + 1] -and "$($fields[$k + 1])" -ne '') { $content.Add((New-Object System.Net.Http.StringContent([string]$fields[$k + 1])), [string]$fields[$k]) } }
        if ($null -ne $bytes)
        {
            $file = New-Object System.Net.Http.ByteArrayContent(, $bytes)
            $file.Headers.ContentType = [System.Net.Http.Headers.MediaTypeHeaderValue]::Parse('image/png')
            $content.Add($file, $fileField, $fileName)
        }
        $uri = "$base/api/v1/ConnectCard/$action"
        $response = if ($method -eq 'PUT') { $client.PutAsync($uri, $content).Result } else { $client.PostAsync($uri, $content).Result }
        return ConvertTo-Answer ([int]$response.StatusCode) ($response.Content.ReadAsStringAsync().Result)
    }
    finally { $client.Dispose() }
}

function Invoke-Download([string]$base, [string]$action, [string]$query, [string]$token)
{
    $client = New-Object System.Net.Http.HttpClient
    try
    {
        if ($token) { $client.DefaultRequestHeaders.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
        $response = $client.GetAsync("$base/api/v1/ConnectCard/$action$query").Result
        $type = if ($response.Content.Headers.ContentType) { $response.Content.Headers.ContentType.MediaType } else { '' }
        return [pscustomobject]@{ Status = [int]$response.StatusCode; Type = $type; Length = $response.Content.ReadAsByteArrayAsync().Result.Length }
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
#endregion

$settings = Get-Content (Join-Path $project 'appsettings.Development.json') -Raw | ConvertFrom-Json
$folder = Join-Path $settings.ApplicationFilePath.Doc_BasePath 'ConnectCards'
$tag = "e9c$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passMember = New-Password
$mail = @{ admin = "$tag.admin$domain"; staff = "$tag.staff$domain"; admin2 = "$tag.admin2$domain"; member = "$tag.member$domain"; pastor = "$tag.pastor$domain" }
$png = New-Image $true 1500; $fake = New-Image $false 600
$today = (Get-Date).ToString('yyyy-MM-dd'); $later = (Get-Date).AddDays(30).ToString('yyyy-MM-dd')

try
{
    #region Setup
    $setup = @"
DECLARE @StateId int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id);
DECLARE @pa varbinary(512), @pm varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pa OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passMember', @PasswordEncrypted = @pm OUTPUT;
INSERT INTO dbo.Diocese (Code, Name, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Email, Mobile)
VALUES (N'$tag', N'E2E Diocese $tag', '1900-01-01', '1900-01-01', N'1 Cathedral Way', N'Testopolis', @StateId, N'10000', 1, N'$tag.diocese$domain', N'5550000000');
DECLARE @DioceseId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag', N'E2E Parish $tag', N'Saint Test', '2000-01-01', '2000-01-01', N'1 Test Street', N'Testville', @StateId, N'12345', 1, N'5551234567', N'$tag.parish$domain');
DECLARE @ParishId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag-2', N'E2E Parish Two $tag', N'Saint Other', '2000-01-01', '2000-01-01', N'9 Other Street', N'Otherville', @StateId, N'12346', 1, N'5559876543', N'$tag.parish2$domain');
DECLARE @Parish2Id int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId,  N'$($mail.admin)',  @pa, N'E2E', N'Admin', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.staff)',  @pa, N'E2E', N'Staff', 7, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)', @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.member)', @pm, N'E2E', N'Member', 10, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.pastor)', @pa, N'E2E', N'Pastor', 6, 1, 0, 0, 1);
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, 10, 18, 2);
SELECT CONCAT(@ParishId, '|', @Parish2Id);
"@
    $null = Get-Scalar $setup

    $tokens = @{}
    $signIns = @()
    foreach ($who in @('admin', 'staff', 'admin2', 'member', 'pastor'))
    {
        $password = if ($who -eq 'member') { $passMember } else { $passAdmin }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'E9C-01' 'Setup: the administrator, the staff user, the administrator of parish two, the member (Read Only on Connect Cards) and the Pastor sign in' '200 x5' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region E9C-02 rights
    $r0 = Invoke-Api $BaseUrl 'GET' 'ConnectCard' 'GetConnectCards' $null '' '?pageNumber=1&pageSize=10'
    $r1 = Invoke-Api $BaseUrl 'GET' 'ConnectCard' 'GetConnectCards' $null $tokens.member '?pageNumber=1&pageSize=10'
    $r2 = Invoke-Multipart $BaseUrl 'POST' 'SaveConnectCard' @('TypeId', 6, 'Name', "Nope $tag", 'DateFrom', $today, 'DateTo', $later, 'Content', 'x', 'RoleIds', 10) $null '' '' $tokens.member
    Add-Case 'E9C-02' 'Rights: no token; the member lists the cards (Read Only); the member adds one (Read Only)' '401; 200; 403' "$($r0.Status); $($r1.Status); $($r2.Status)" ($r0.Status -eq 401 -and $r1.Status -eq 200 -and $r2.Status -eq 403)
    #endregion

    #region E9C-03 saves
    $o1 = Invoke-Api $BaseUrl 'GET' 'ConnectCard' 'GetConnectCardOptions' $null $tokens.staff
    $roleIds = @($o1.Data.roles | ForEach-Object { [int]$_.id })
    $s1 = Invoke-Multipart $BaseUrl 'POST' 'SaveConnectCard' @('TypeId', 1, 'Name', "Welcome $tag", 'DateFrom', $today, 'DateTo', $later, 'Content', 'Welcome to the parish.', 'RoleIds', 10) $png 'Background' 'welcome.png' $tokens.staff
    $welcome = [int]$s1.Data
    $s2 = Invoke-Multipart $BaseUrl 'POST' 'SaveConnectCard' @('TypeId', 2, 'Name', "Website $tag", 'DateFrom', $today, 'DateTo', $later, 'Link', 'https://example.org/parish', 'RoleIds', 10, 'RoleIds', 7) $png 'Background' 'site.png' $tokens.staff
    $s3 = Invoke-Multipart $BaseUrl 'POST' 'SaveConnectCard' @('TypeId', 6, 'Name', "Quote $tag", 'DateFrom', $today, 'DateTo', $later, 'Content', 'Be still.', 'Footer', 'Ps 46', 'RoleIds', 7) $null '' '' $tokens.staff
    $quote = [int]$s3.Data
    $s4 = Invoke-Multipart $BaseUrl 'POST' 'SaveConnectCard' @('TypeId', 1, 'Name', "Bare $tag", 'DateFrom', $today, 'DateTo', $later, 'Content', 'x', 'RoleIds', 10) $null '' '' $tokens.staff
    $s5 = Invoke-Multipart $BaseUrl 'POST' 'SaveConnectCard' @('TypeId', 2, 'Name', "Bad Link $tag", 'DateFrom', $today, 'DateTo', $later, 'Link', 'not a link', 'RoleIds', 10) $png 'Background' 'x.png' $tokens.staff
    $s6 = Invoke-Multipart $BaseUrl 'POST' 'SaveConnectCard' @('TypeId', 6, 'Name', "For Pastors $tag", 'DateFrom', $today, 'DateTo', $later, 'Content', 'x', 'RoleIds', 6) $null '' '' $tokens.staff
    $s7 = Invoke-Multipart $BaseUrl 'POST' 'SaveConnectCard' @('TypeId', 6, 'Name', "Welcome $tag", 'DateFrom', $today, 'DateTo', $later, 'Content', 'x', 'RoleIds', 10) $null '' '' $tokens.staff
    $s8 = Invoke-Multipart $BaseUrl 'POST' 'SaveConnectCard' @('TypeId', 1, 'Name', "Fake $tag", 'DateFrom', $today, 'DateTo', $later, 'Content', 'x', 'RoleIds', 10) $fake 'Background' 'fake.png' $tokens.staff
    $s9 = Invoke-Multipart $BaseUrl 'POST' 'SaveConnectCard' @('TypeId', 8, 'Name', "Gallery $tag", 'DateFrom', $today, 'DateTo', $later, 'RoleIds', 10) $png 'Background' 'gallery.png' $tokens.staff
    $gallery = [int]$s9.Data
    $optionsOk = (@($o1.Data.types).Count -eq 4) -and ($roleIds -contains 10) -and ($roleIds -contains 7) -and -not ($roleIds -contains 6)
    Add-Case 'E9C-03' 'Saves: the options; a Page Card with a background; a Link Card for two roles; a Quote Card without a background; a Page Card without one; a bad link; the Pastor role; the same name; a text file as the background; a Gallery Card' '4 types, Member and Staff, no Pastor; 201; 201; 201; 400 Background Image Is Required.; 400 a link message; 422 A Selected Role Is Not Valid.; 409 Card Name Already Exists.; 422 Choose A JPEG Or PNG Image.; 201' "$(if ($optionsOk) { '4 types, Member and Staff, no Pastor' } else { 'options ' + ($roleIds -join ',') }); $($s1.Status); $($s2.Status); $($s3.Status); $($s4.Status) $(if ($s4.Raw -like '*Background Image Is Required.*') { 'Background Image Is Required.' }); $($s5.Status) $(if ($s5.Raw -like '*URL*') { 'a link message' }); $($s6.Status) $($s6.Message); $($s7.Status) $($s7.Message); $($s8.Status) $($s8.Message); $($s9.Status)" ($optionsOk -and $s1.Status -eq 201 -and $s2.Status -eq 201 -and $s3.Status -eq 201 -and $s4.Status -eq 400 -and $s4.Raw -like '*Background Image Is Required.*' -and $s5.Status -eq 400 -and $s5.Raw -like '*URL*' -and $s6.Status -eq 422 -and $s6.Message -eq 'A Selected Role Is Not Valid.' -and $s7.Status -eq 409 -and $s7.Message -eq 'Card Name Already Exists.' -and $s8.Status -eq 422 -and $s8.Message -eq 'Choose A JPEG Or PNG Image.' -and $s9.Status -eq 201)
    #endregion

    #region E9C-04 visibility
    $mine = { param($answer) ((@($answer.Data.items | Where-Object { $_.name -like "*$tag" }) | ForEach-Object { $_.name.Replace(" $tag", '') } | Sort-Object) -join ',') }
    $l1 = Invoke-Api $BaseUrl 'GET' 'ConnectCard' 'GetConnectCards' $null $tokens.member '?pageNumber=1&pageSize=50'
    $l2 = Invoke-Api $BaseUrl 'GET' 'ConnectCard' 'GetConnectCards' $null $tokens.admin '?pageNumber=1&pageSize=50'
    $l3 = Invoke-Api $BaseUrl 'GET' 'ConnectCard' 'GetConnectCards' $null $tokens.admin2 '?pageNumber=1&pageSize=50'
    $l4 = Invoke-Api $BaseUrl 'GET' 'ConnectCard' 'GetConnectCards' $null $tokens.admin '?pageNumber=1&pageSize=50&typeId=6'
    $g1 = Invoke-Api $BaseUrl 'GET' 'ConnectCard' 'GetConnectCard' $null $tokens.member "?id=$quote"
    $g2 = Invoke-Api $BaseUrl 'GET' 'ConnectCard' 'GetConnectCard' $null $tokens.member "?id=$welcome"
    $b1 = Invoke-Download $BaseUrl 'GetConnectCardBackground' "?id=$welcome" $tokens.member
    $b2 = Invoke-Download $BaseUrl 'GetConnectCardBackground' "?id=$welcome" $tokens.admin2
    Add-Case 'E9C-04' 'Visibility: the member; the administrator; parish two; the Quote Cards; the member opens the Staff quote, then Welcome; the background read by the member, by parish two' "Gallery,Website,Welcome; Gallery,Quote,Website,Welcome; ; Quote; 404; 200 CanEdit False; 200 image/png 1500 bytes; 404" "$(& $mine $l1); $(& $mine $l2); $(& $mine $l3); $(& $mine $l4); $($g1.Status); $($g2.Status) CanEdit $($g2.Data.canEdit); $($b1.Status) $($b1.Type) $($b1.Length) bytes; $($b2.Status)" ((& $mine $l1) -eq 'Gallery,Website,Welcome' -and (& $mine $l2) -eq 'Gallery,Quote,Website,Welcome' -and (& $mine $l3) -eq '' -and (& $mine $l4) -eq 'Quote' -and $g1.Status -eq 404 -and $g2.Status -eq 200 -and $g2.Data.canEdit -eq $false -and $b1.Status -eq 200 -and $b1.Type -eq 'image/png' -and $b1.Length -eq 1500 -and $b2.Status -eq 404)
    #endregion

    #region E9C-05 gallery
    $i1 = Invoke-Multipart $BaseUrl 'POST' 'SaveConnectCardImage' @('CardId', $gallery) $png 'File' 'one.png' $tokens.staff
    $i2 = Invoke-Multipart $BaseUrl 'POST' 'SaveConnectCardImage' @('CardId', $gallery) $png 'File' 'two.png' $tokens.staff
    $i3 = Invoke-Multipart $BaseUrl 'POST' 'SaveConnectCardImage' @('CardId', $gallery) $png 'File' 'admin.png' $tokens.admin
    $i4 = Invoke-Multipart $BaseUrl 'POST' 'SaveConnectCardImage' @('CardId', $welcome) $png 'File' 'page.png' $tokens.staff
    $i5 = Invoke-Download $BaseUrl 'GetConnectCardImage' "?cardId=$gallery&id=$([int]$i1.Data)" $tokens.member
    $i6 = Invoke-Api $BaseUrl 'DELETE' 'ConnectCard' 'DeleteConnectCardImage' $null $tokens.staff "?cardId=$gallery&id=$([int]$i2.Data)"
    $i7 = Invoke-Api $BaseUrl 'GET' 'ConnectCard' 'GetConnectCard' $null $tokens.staff "?id=$gallery"
    Add-Case 'E9C-05' 'Gallery: two images by the author; one by the administrator; one on a Page Card; the first read by the member; delete the second; the card' '201; 201; 404; 404; 200 image/png; 200 Deleted Successfully.; 1 image one.png' "$($i1.Status); $($i2.Status); $($i3.Status); $($i4.Status); $($i5.Status) $($i5.Type); $($i6.Status) $($i6.Message); $(@($i7.Data.images).Count) image $(@($i7.Data.images)[0].originalFileName)" ($i1.Status -eq 201 -and $i2.Status -eq 201 -and $i3.Status -eq 404 -and $i4.Status -eq 404 -and $i5.Status -eq 200 -and $i5.Type -eq 'image/png' -and $i6.Status -eq 200 -and $i6.Message -eq 'Deleted Successfully.' -and @($i7.Data.images).Count -eq 1 -and @($i7.Data.images)[0].originalFileName -eq 'one.png')
    #endregion

    #region E9C-06 author rule
    $u1 = Invoke-Multipart $BaseUrl 'PUT' 'UpdateConnectCard' @('Id', $welcome, 'Name', "Welcome $tag", 'DateFrom', $today, 'DateTo', $later, 'Content', 'Changed.', 'RoleIds', 10) $null '' '' $tokens.admin
    $u2 = Invoke-Multipart $BaseUrl 'PUT' 'UpdateConnectCard' @('Id', $welcome, 'Name', "Welcome $tag", 'DateFrom', $today, 'DateTo', $later, 'Content', 'Changed.', 'RoleIds', 10, 'RoleIds', 7) $png 'Background' 'new.png' $tokens.staff
    $u3 = Invoke-Api $BaseUrl 'GET' 'ConnectCard' 'GetConnectCard' $null $tokens.staff "?id=$welcome"
    $d1 = Invoke-Api $BaseUrl 'DELETE' 'ConnectCard' 'DeleteConnectCard' $null $tokens.admin "?id=$quote"
    $d2 = Invoke-Api $BaseUrl 'DELETE' 'ConnectCard' 'DeleteConnectCard' $null $tokens.admin2 "?id=$quote"
    $d3 = Invoke-Api $BaseUrl 'DELETE' 'ConnectCard' 'DeleteConnectCard' $null $tokens.staff "?id=$quote"
    Add-Case 'E9C-06' 'Author rule: the administrator updates the staff card; the author updates it with a new background; reads it; the administrator, parish two and the author delete the quote' '403 Only The Author Or The Pastor Can Change Or Delete This Card.; 200 Updated Successfully.; Changed. for Member, Staff, background new.png; 403; 404; 200 Deleted Successfully.' "$($u1.Status) $($u1.Message); $($u2.Status) $($u2.Message); $($u3.Data.content) for $((@($u3.Data.audiences) | ForEach-Object { $_.name }) -join ', '), background $($u3.Data.backgroundOriginalName); $($d1.Status); $($d2.Status); $($d3.Status) $($d3.Message)" ($u1.Status -eq 403 -and $u1.Message -eq 'Only The Author Or The Pastor Can Change Or Delete This Card.' -and $u2.Status -eq 200 -and $u2.Message -eq 'Updated Successfully.' -and $u3.Data.content -eq 'Changed.' -and ((@($u3.Data.audiences) | ForEach-Object { $_.name }) -join ', ') -eq 'Member, Staff' -and $u3.Data.backgroundOriginalName -eq 'new.png' -and $d1.Status -eq 403 -and $d2.Status -eq 404 -and $d3.Status -eq 200 -and $d3.Message -eq 'Deleted Successfully.')
    #endregion

    #region E9C-07 the Pastor (P68)
    $p1 = Invoke-Api $BaseUrl 'GET' 'ConnectCard' 'GetConnectCard' $null $tokens.pastor "?id=$gallery"
    $p2 = Invoke-Multipart $BaseUrl 'POST' 'SaveConnectCardImage' @('CardId', $gallery) $png 'File' 'pastor.png' $tokens.pastor
    $p3 = Invoke-Multipart $BaseUrl 'PUT' 'UpdateConnectCard' @('Id', $welcome, 'Name', "Welcome $tag", 'DateFrom', $today, 'DateTo', $later, 'Content', 'Edited by the Pastor.', 'RoleIds', 10) $null '' '' $tokens.pastor
    $p4 = Invoke-Api $BaseUrl 'GET' 'ConnectCard' 'GetConnectCard' $null $tokens.staff "?id=$welcome"
    $p5 = Invoke-Api $BaseUrl 'DELETE' 'ConnectCard' 'DeleteConnectCardImage' $null $tokens.pastor "?cardId=$gallery&id=$([int]$p2.Data)"
    $p6 = Invoke-Api $BaseUrl 'DELETE' 'ConnectCard' 'DeleteConnectCard' $null $tokens.pastor "?id=$gallery"
    Add-Case 'E9C-07' 'The Pastor (P68): opens the staff Gallery Card (CanEdit); adds an image to it; updates the staff Page Card; the author reads it, background kept; removes the image; deletes the Gallery Card' '200 CanEdit True; 201; 200 Updated Successfully.; Edited by the Pastor. for Member, background new.png; 200 Deleted Successfully.; 200 Deleted Successfully.' "$($p1.Status) CanEdit $($p1.Data.canEdit); $($p2.Status); $($p3.Status) $($p3.Message); $($p4.Data.content) for $((@($p4.Data.audiences) | ForEach-Object { $_.name }) -join ', '), background $($p4.Data.backgroundOriginalName); $($p5.Status) $($p5.Message); $($p6.Status) $($p6.Message)" ($p1.Status -eq 200 -and $p1.Data.canEdit -eq $true -and $p2.Status -eq 201 -and $p3.Status -eq 200 -and $p3.Message -eq 'Updated Successfully.' -and $p4.Data.content -eq 'Edited by the Pastor.' -and ((@($p4.Data.audiences) | ForEach-Object { $_.name }) -join ', ') -eq 'Member' -and $p4.Data.backgroundOriginalName -eq 'new.png' -and $p5.Status -eq 200 -and $p5.Message -eq 'Deleted Successfully.' -and $p6.Status -eq 200 -and $p6.Message -eq 'Deleted Successfully.')
    #endregion
}
finally
{
    #region Cleanup
    $stored = Get-Scalar "SELECT ISNULL((SELECT STRING_AGG(f.Name, ',') FROM (SELECT c.BackgroundStoredName AS Name FROM Parish.ConnectCard AS c INNER JOIN dbo.Parish AS p ON p.Id = c.ParishId INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId WHERE d.Code = N'$tag' AND c.BackgroundStoredName IS NOT NULL UNION ALL SELECT i.StoredFileName FROM Parish.ConnectCardImage AS i INNER JOIN Parish.ConnectCard AS c ON c.Id = i.CardId INNER JOIN dbo.Parish AS p ON p.Id = c.ParishId INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId WHERE d.Code = N'$tag') AS f), '')"
    foreach ($name in ($stored.Split(',') | Where-Object { $_ })) { Remove-Item (Join-Path $folder $name) -ErrorAction SilentlyContinue }
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DECLARE @Parishes TABLE (Id int PRIMARY KEY); INSERT INTO @Parishes SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE i FROM Parish.ConnectCardImage AS i INNER JOIN Parish.ConnectCard AS c ON c.Id = i.CardId WHERE c.ParishId IN (SELECT Id FROM @Parishes);
DELETE a FROM Parish.ConnectCardAudience AS a INNER JOIN Parish.ConnectCard AS c ON c.Id = a.CardId WHERE c.ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.ConnectCard WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.ModuleRight WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.ConnectCard WHERE Name LIKE N'%$tag') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    $leftFiles = @($stored.Split(',') | Where-Object { $_ -and (Test-Path (Join-Path $folder $_)) }).Count
    Add-Case 'E9C-99' 'Cleanup: the test diocese, parishes, rights, accounts, cards, audiences, images and their files are removed' '0 rows left, 0 files left' "$left rows left, $leftFiles files left" ($left -eq '0' -and $leftFiles -eq 0)
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-List Id, Status, Case, Expected, Actual | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }