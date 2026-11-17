# End-to-end checks of Parish phase 9 step B (the newsletters: rights, the name rule, the file rules (type by the bytes, size, required on an add), the list with
# a date range, the authenticated download, the edit with and without a new file, the delete) against a running Parish API and the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase9-newsletters.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written. The file
# folder is ApplicationFilePath:Doc_BasePath of the API's appsettings.Development.json (not a secret).
# The script creates a fictional diocese with two parishes, a reader role with Read Only on Newsletters (20) only, an administrator and a reader of the parish and
# an administrator of parish two (e-mails ending @e2e.catholicconnect.local, random passwords generated here); it removes every row and every file it created in
# the finally block. No existing row is changed.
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
function Invoke-Multipart([string]$base, [string]$method, [string]$action, [hashtable]$fields, [byte[]]$bytes, [string]$fileName, [string]$fileType, [string]$token)
{
    $client = New-Object System.Net.Http.HttpClient
    try
    {
        if ($token) { $client.DefaultRequestHeaders.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
        $content = New-Object System.Net.Http.MultipartFormDataContent
        foreach ($key in $fields.Keys) { if ($null -ne $fields[$key] -and "$($fields[$key])" -ne '') { $content.Add((New-Object System.Net.Http.StringContent([string]$fields[$key])), $key) } }
        if ($null -ne $bytes)
        {
            $file = New-Object System.Net.Http.ByteArrayContent(, $bytes)
            $file.Headers.ContentType = [System.Net.Http.Headers.MediaTypeHeaderValue]::Parse($fileType)
            $content.Add($file, 'File', $fileName)
        }
        $uri = "$base/api/v1/Newsletter/$action"
        $response = if ($method -eq 'PUT') { $client.PutAsync($uri, $content).Result } else { $client.PostAsync($uri, $content).Result }
        return ConvertTo-Answer ([int]$response.StatusCode) ($response.Content.ReadAsStringAsync().Result)
    }
    finally { $client.Dispose() }
}

function Invoke-Download([string]$base, [int]$id, [string]$token)
{
    $client = New-Object System.Net.Http.HttpClient
    try
    {
        if ($token) { $client.DefaultRequestHeaders.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
        $response = $client.GetAsync("$base/api/v1/Newsletter/GetNewsletterFile?id=$id").Result
        $type = if ($response.Content.Headers.ContentType) { $response.Content.Headers.ContentType.MediaType } else { '' }
        return [pscustomobject]@{ Status = [int]$response.StatusCode; Type = $type; Bytes = $response.Content.ReadAsByteArrayAsync().Result }
    }
    finally { $client.Dispose() }
}

function New-File([string]$kind, [int]$size)
{
    $bytes = New-Object byte[] $size
    $head = switch ($kind) {
        'pdf' { [Text.Encoding]::ASCII.GetBytes("%PDF-1.4`n% e2e`n") }
        'png' { [byte[]](0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A) }
        default { [Text.Encoding]::ASCII.GetBytes('plain text, not a document') }
    }
    [Array]::Copy($head, $bytes, $head.Length)
    for ($k = $head.Length; $k -lt $size; $k++) { $bytes[$k] = 32 }
    return , $bytes
}
#endregion

$settings = Get-Content (Join-Path $project 'appsettings.Development.json') -Raw | ConvertFrom-Json
$folder = Join-Path $settings.ApplicationFilePath.Doc_BasePath 'Newsletters'
$tag = "e9b$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passReader = New-Password
$mail = @{ admin = "$tag.admin$domain"; admin2 = "$tag.admin2$domain"; reader = "$tag.reader$domain" }
$pdf = New-File 'pdf' 2048; $png = New-File 'png' 1024; $fake = New-File 'txt' 512; $big = New-File 'pdf' (5 * 1024 * 1024 + 10)
$storedFiles = @()

try
{
    #region Setup
    $setup = @"
DECLARE @StateId int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id);
DECLARE @pa varbinary(512), @pr varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pa OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passReader', @PasswordEncrypted = @pr OUTPUT;
INSERT INTO dbo.Diocese (Code, Name, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Email, Mobile)
VALUES (N'$tag', N'E2E Diocese $tag', '1900-01-01', '1900-01-01', N'1 Cathedral Way', N'Testopolis', @StateId, N'10000', 1, N'$tag.diocese$domain', N'5550000000');
DECLARE @DioceseId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag', N'E2E Parish $tag', N'Saint Test', '2000-01-01', '2000-01-01', N'1 Test Street', N'Testville', @StateId, N'12345', 1, N'5551234567', N'$tag.parish$domain');
DECLARE @ParishId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag-2', N'E2E Parish Two $tag', N'Saint Other', '2000-01-01', '2000-01-01', N'9 Other Street', N'Otherville', @StateId, N'12346', 1, N'5559876543', N'$tag.parish2$domain');
DECLARE @Parish2Id int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E Reader $tag', 2, 0, @ParishId);
DECLARE @ReaderRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId,  N'$($mail.admin)',  @pa, N'E2E', N'Admin', 1, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)', @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.reader)', @pr, N'E2E', N'Reader', @ReaderRoleId, 1, 0, 0, 1);
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @ReaderRoleId, 20, 2);
SELECT CONCAT(@ParishId, '|', @Parish2Id);
"@
    $null = Get-Scalar $setup

    $tokens = @{}
    $signIns = @()
    foreach ($who in @('admin', 'admin2', 'reader'))
    {
        $password = if ($who -eq 'reader') { $passReader } else { $passAdmin }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'E9B-01' 'Setup: the two administrators and the reader (Read Only on Newsletters only) sign in' '200 x3' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region E9B-02 rights
    $r0 = Invoke-Api $BaseUrl 'GET' 'Newsletter' 'GetNewsletters' $null '' '?pageNumber=1&pageSize=10'
    $r1 = Invoke-Api $BaseUrl 'GET' 'Newsletter' 'GetNewsletters' $null $tokens.reader '?pageNumber=1&pageSize=10'
    $r2 = Invoke-Multipart $BaseUrl 'POST' 'SaveNewsletter' @{ Name = "Nope $tag"; DateFrom = '2099-01-01' } $pdf 'nope.pdf' 'application/pdf' $tokens.reader
    Add-Case 'E9B-02' 'Rights: no token; the reader lists the newsletters (Read Only); the reader adds one (Read Only)' '401; 200; 403' "$($r0.Status); $($r1.Status); $($r2.Status)" ($r0.Status -eq 401 -and $r1.Status -eq 200 -and $r2.Status -eq 403)
    #endregion

    #region E9B-03 saves
    $s1 = Invoke-Multipart $BaseUrl 'POST' 'SaveNewsletter' @{ Name = "Easter $tag"; DateFrom = '2099-04-01'; DateTo = '2099-04-30' } $pdf 'easter.pdf' 'application/pdf' $tokens.admin
    $easter = [int]$s1.Data
    $s2 = Invoke-Multipart $BaseUrl 'POST' 'SaveNewsletter' @{ Name = "Easter $tag"; DateFrom = '2099-04-01' } $pdf 'again.pdf' 'application/pdf' $tokens.admin
    $s3 = Invoke-Multipart $BaseUrl 'POST' 'SaveNewsletter' @{ Name = "Fake $tag"; DateFrom = '2099-04-01' } $fake 'fake.pdf' 'application/pdf' $tokens.admin
    $s4 = Invoke-Multipart $BaseUrl 'POST' 'SaveNewsletter' @{ Name = "No File $tag"; DateFrom = '2099-04-01' } $null '' '' $tokens.admin
    $s5 = Invoke-Multipart $BaseUrl 'POST' 'SaveNewsletter' @{ Name = "Big $tag"; DateFrom = '2099-04-01' } $big 'big.pdf' 'application/pdf' $tokens.admin
    $s6 = Invoke-Multipart $BaseUrl 'POST' 'SaveNewsletter' @{ Name = "May $tag"; DateFrom = '2099-05-01' } $png 'may.png' 'image/png' $tokens.admin
    $may = [int]$s6.Data
    Add-Case 'E9B-03' 'Saves: a PDF; the same name; a text file named .pdf; no file; a file over 5 MB; a PNG' '201; 409 Newsletter Name Already Exists.; 422 Choose A PDF, JPEG Or PNG File.; 400 File Is Required.; 400 The File Must Be 5 MB Or Smaller.; 201' "$($s1.Status); $($s2.Status) $($s2.Message); $($s3.Status) $($s3.Message); $($s4.Status) $(if ($s4.Raw -like '*File Is Required.*') { 'File Is Required.' }); $($s5.Status) $(if ($s5.Raw -like '*The File Must Be 5 MB Or Smaller.*') { 'The File Must Be 5 MB Or Smaller.' }); $($s6.Status)" ($s1.Status -eq 201 -and $s2.Status -eq 409 -and $s2.Message -eq 'Newsletter Name Already Exists.' -and $s3.Status -eq 422 -and $s3.Message -eq 'Choose A PDF, JPEG Or PNG File.' -and $s4.Status -eq 400 -and $s4.Raw -like '*File Is Required.*' -and $s5.Status -eq 400 -and $s5.Raw -like '*The File Must Be 5 MB Or Smaller.*' -and $s6.Status -eq 201)
    #endregion

    #region E9B-04 reads
    $l1 = Invoke-Api $BaseUrl 'GET' 'Newsletter' 'GetNewsletters' $null $tokens.reader '?pageNumber=1&pageSize=10'
    $l2 = Invoke-Api $BaseUrl 'GET' 'Newsletter' 'GetNewsletters' $null $tokens.reader '?pageNumber=1&pageSize=10&fromDate=2099-05-01&toDate=2099-05-31'
    $l3 = Invoke-Api $BaseUrl 'GET' 'Newsletter' 'GetNewsletters' $null $tokens.admin2 '?pageNumber=1&pageSize=10'
    $f1 = Invoke-Download $BaseUrl $easter $tokens.reader
    $f2 = Invoke-Download $BaseUrl $easter $tokens.admin2
    $same = ($f1.Bytes.Length -eq $pdf.Length) -and ([Convert]::ToBase64String($f1.Bytes) -eq [Convert]::ToBase64String($pdf))
    Add-Case 'E9B-04' 'Reads: the list by the reader (latest first); the May range; parish two; the PDF downloaded by the reader; by parish two' "2 rows, May $tag first, the file name may.png; 1 row May $tag; 0 rows; 200 application/pdf, the same bytes; 404" "$($l1.Data.totalCount) rows, $(@($l1.Data.items)[0].name) first, the file name $(@($l1.Data.items)[0].originalFileName); $($l2.Data.totalCount) row $(@($l2.Data.items)[0].name); $($l3.Data.totalCount) rows; $($f1.Status) $($f1.Type), $(if ($same) { 'the same bytes' } else { 'other bytes' }); $($f2.Status)" ($l1.Data.totalCount -eq 2 -and @($l1.Data.items)[0].name -eq "May $tag" -and @($l1.Data.items)[0].originalFileName -eq 'may.png' -and $l2.Data.totalCount -eq 1 -and @($l2.Data.items)[0].name -eq "May $tag" -and $l3.Data.totalCount -eq 0 -and $f1.Status -eq 200 -and $f1.Type -eq 'application/pdf' -and $same -and $f2.Status -eq 404)
    #endregion

    #region E9B-05 updates
    $u1 = Invoke-Multipart $BaseUrl 'PUT' 'UpdateNewsletter' @{ Id = $easter; Name = "Easter Issue $tag"; DateFrom = '2099-04-02'; DateTo = '2099-04-30' } $null '' '' $tokens.admin
    $f3 = Invoke-Download $BaseUrl $easter $tokens.admin
    $u2 = Invoke-Multipart $BaseUrl 'PUT' 'UpdateNewsletter' @{ Id = $easter; Name = "Easter Issue $tag"; DateFrom = '2099-04-02' } $png 'easter.png' 'image/png' $tokens.admin
    $f4 = Invoke-Download $BaseUrl $easter $tokens.admin
    $u3 = Invoke-Multipart $BaseUrl 'PUT' 'UpdateNewsletter' @{ Id = $easter; Name = "May $tag"; DateFrom = '2099-04-02' } $null '' '' $tokens.admin
    $u4 = Invoke-Multipart $BaseUrl 'PUT' 'UpdateNewsletter' @{ Id = $easter; Name = "Taken $tag"; DateFrom = '2099-04-02' } $null '' '' $tokens.admin2
    $files = @(Get-ChildItem $folder -File -ErrorAction SilentlyContinue | Where-Object { $_.Name -in (Get-Scalar "SELECT STRING_AGG(StoredFileName, ',') FROM Parish.Newsletter WHERE Name LIKE N'%$tag'").Split(',') })
    Add-Case 'E9B-05' 'Updates: rename without a file (the PDF kept); replace the file with a PNG; the name of another newsletter; an update by parish two; the files on disk' '200 Updated Successfully.; application/pdf; 200; image/png; 409; 404; 2 files' "$($u1.Status) $($u1.Message); $($f3.Type); $($u2.Status); $($f4.Type); $($u3.Status); $($u4.Status); $($files.Count) files" ($u1.Status -eq 200 -and $u1.Message -eq 'Updated Successfully.' -and $f3.Type -eq 'application/pdf' -and $u2.Status -eq 200 -and $f4.Type -eq 'image/png' -and $u3.Status -eq 409 -and $u4.Status -eq 404 -and $files.Count -eq 2)
    #endregion

    #region E9B-06 deletes
    $d1 = Invoke-Api $BaseUrl 'DELETE' 'Newsletter' 'DeleteNewsletter' $null $tokens.admin2 "?id=$may"
    $d2 = Invoke-Api $BaseUrl 'DELETE' 'Newsletter' 'DeleteNewsletter' $null $tokens.admin "?id=$may"
    $d3 = Invoke-Api $BaseUrl 'DELETE' 'Newsletter' 'DeleteNewsletter' $null $tokens.admin "?id=$may"
    $f5 = Invoke-Download $BaseUrl $may $tokens.admin
    Add-Case 'E9B-06' 'Deletes: by parish two; by the administrator; again; the file of the deleted newsletter' '404; 200 Deleted Successfully.; 404; 404' "$($d1.Status); $($d2.Status) $($d2.Message); $($d3.Status); $($f5.Status)" ($d1.Status -eq 404 -and $d2.Status -eq 200 -and $d2.Message -eq 'Deleted Successfully.' -and $d3.Status -eq 404 -and $f5.Status -eq 404)
    #endregion
}
finally
{
    #region Cleanup
    $stored = Get-Scalar "SELECT ISNULL(STRING_AGG(n.StoredFileName, ','), '') FROM Parish.Newsletter AS n INNER JOIN dbo.Parish AS p ON p.Id = n.ParishId INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId WHERE d.Code = N'$tag'"
    foreach ($name in ($stored.Split(',') | Where-Object { $_ })) { Remove-Item (Join-Path $folder $name) -ErrorAction SilentlyContinue }
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DECLARE @Parishes TABLE (Id int PRIMARY KEY); INSERT INTO @Parishes SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM Parish.Newsletter WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.ModuleRight WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.Newsletter WHERE Name LIKE N'%$tag') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    $leftFiles = @($stored.Split(',') | Where-Object { $_ -and (Test-Path (Join-Path $folder $_)) }).Count
    Add-Case 'E9B-99' 'Cleanup: the test diocese, parishes, role, rights, accounts, newsletters and their files are removed' '0 rows left, 0 files left' "$left rows left, $leftFiles files left" ($left -eq '0' -and $leftFiles -eq 0)
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-List Id, Status, Case, Expected, Actual | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }