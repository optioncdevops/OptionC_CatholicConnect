# End-to-end checks of Newsletter (Diocese phase 11 / Parish phase 15 step C; .claude/phases/Diocese/phase-11-communication-content/API-CONTRACT-NEWSLETTER.md) against a running
# Diocese API and a running Parish API and the database that scripts 163 and 164 were applied to.
# Usage (start both APIs first; direct: http://localhost:5083 and http://localhost:5084, through the gateway: http://localhost:5080/diocese and http://localhost:5080/parish):
#   dotnet run --project Source\Backend\src\Services\Diocese\CatholicConnect.Diocese.API --launch-profile http
#   dotnet run --project Source\Backend\src\Services\Parish\CatholicConnect.Parish.API --launch-profile http
#   powershell -File e2e-newsletter.ps1 [-DioceseUrl http://localhost:5083] [-ParishUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Diocese API project (ConnectionStrings:ConnString), or, when they hold none, from its appsettings.Development.json;
# nothing secret is printed or written. The script creates a fictional diocese with two parishes (A and B), accounts (e-mails ending @e2e.catholicconnect.local, random
# passwords generated here) and their rights on the Newsletter features (Diocese 61, Parish 20) and on Data Acquisition (36), one legacy Parish.Newsletter row of parish A that
# it migrates with dbo.usp_Newsletter_MigrateLegacy (a re-run of the script-163 migration: any other live legacy row not yet migrated would be migrated too, as script 163
# does), runs every case through the real APIs, and removes everything it created (rows and stored files) in the finally block. No existing row is changed.
# Proven here: the cross-portal 403; a diocese newsletter targeted to parish A and role 7 is read only for a parish-A user of role 7 and invisible to parish B and to a
# parish-A user of role 1; one current issue per publication and owner; publishing a File newsletter without its file refused; the issue file replaced (the old file
# deleted); an external link newsletter; the cover; a migrated row visible to its parish only; Data Acquisition node 8.
param([string]$DioceseUrl = 'http://localhost:5083', [string]$ParishUrl = 'http://localhost:5084')

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$project = Join-Path $repo 'Source\Backend\src\Services\Diocese\CatholicConnect.Diocese.API'

#region Database access
$line = (dotnet user-secrets list --project $project 2>$null) | Where-Object { $_ -like 'ConnectionStrings:ConnString*' } | Select-Object -First 1
$settings = Get-Content (Join-Path $project 'appsettings.Development.json') -Raw | ConvertFrom-Json
$connection = if ($line) { $line.Substring($line.IndexOf('=') + 1).Trim() } else { $settings.ConnectionStrings.ConnString }
if (-not $connection) { throw 'No ConnectionStrings:ConnString in the user-secrets or the Development settings of the Diocese API project.' }
$builder = New-Object System.Data.Common.DbConnectionStringBuilder
$builder.set_ConnectionString($connection)
function Get-Part([string[]]$names) { foreach ($n in $names) { if ($builder.ContainsKey($n)) { return [string]$builder[$n] } }; return $null }
$server = Get-Part @('Data Source', 'Server', 'Address')
$database = Get-Part @('Initial Catalog', 'Database')
$user = Get-Part @('User ID', 'UID', 'User')
$env:SQLCMDPASSWORD = Get-Part @('Password', 'PWD')
$connection = $null; $builder = $null
$newslettersFolder = Join-Path ([string]$settings.ApplicationFilePath.Doc_BasePath) 'Newsletters'

function Invoke-Sql([string]$query)
{
    $output = & sqlcmd -S $server -U $user -d $database -C -I -b -W -h -1 -s '|' -Q "SET NOCOUNT ON; $query"
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $output" }
    return $output
}

function Get-Scalar([string]$query)
{
    $last = Invoke-Sql $query | Where-Object { $_ -and $_.Trim() } | Select-Object -Last 1
    if ($null -eq $last) { return '' }
    return $last.Trim()
}
#endregion

#region Helpers
$results = New-Object System.Collections.Generic.List[object]
function Add-Case([string]$id, [string]$case, [string]$expected, [string]$actual, [bool]$pass)
{
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Expected = $expected; Actual = $actual; Status = $(if ($pass) { 'Pass' } else { 'Fail' }) })
}

$http = New-Object System.Net.Http.HttpClient

function Send-Request([string]$method, [string]$url, $content, [string]$token)
{
    $request = New-Object System.Net.Http.HttpRequestMessage((New-Object System.Net.Http.HttpMethod($method)), $url)
    if ($token) { $request.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
    if ($null -ne $content) { $request.Content = $content }
    $response = $http.SendAsync($request).GetAwaiter().GetResult()
    $bytes = $response.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult()
    $type = if ($response.Content.Headers.ContentType) { $response.Content.Headers.ContentType.MediaType } else { '' }
    $name = if ($response.Content.Headers.ContentDisposition) { $response.Content.Headers.ContentDisposition.FileNameStar + $response.Content.Headers.ContentDisposition.FileName } else { '' }
    $parsed = $null
    if ($type -like '*json*' -and $bytes.Length -gt 0) { try { $parsed = [Text.Encoding]::UTF8.GetString($bytes) | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = [int]$response.StatusCode; Type = $type; FileName = $name; Bytes = $bytes; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }); Errors = $(if ($parsed) { @($parsed.errors) } else { @() }) }
}

function Invoke-Api([string]$base, [string]$method, [string]$action, $body, [string]$token, [string]$query = '', [string]$controller = 'Newsletter')
{
    $content = $null
    if ($null -ne $body) { $content = New-Object System.Net.Http.StringContent(($body | ConvertTo-Json -Compress -Depth 8), [Text.Encoding]::UTF8, 'application/json') }
    return Send-Request $method "$base/api/v1/$controller/$action$query" $content $token
}

function Invoke-Upload([string]$base, [string]$action, [int]$newsletterId, [byte[]]$file, [string]$fileName, [string]$token)
{
    $form = New-Object System.Net.Http.MultipartFormDataContent
    $form.Add((New-Object System.Net.Http.StringContent([string]$newsletterId)), 'newsletterId')
    $part = New-Object System.Net.Http.ByteArrayContent(, $file)
    $part.Headers.ContentType = New-Object System.Net.Http.Headers.MediaTypeHeaderValue('application/octet-stream')
    $form.Add($part, 'file', $fileName)
    return Send-Request 'POST' "$base/api/v1/Newsletter/$action" $form $token
}

function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}

function Get-Titles($answer) { if ($answer.Status -ne 200) { return @("HTTP $($answer.Status)") }; return @($answer.Data.items | ForEach-Object { $_.title }) }

function Get-Messages($answer) { return (@($answer.Errors | ForEach-Object { $_.message }) -join ' ') }

function New-NewsletterBody([string]$title, [int]$publicationId, [int]$sourceType, [string]$url, [bool]$isCurrent, [int]$status, [bool]$allParishes, [int[]]$parishes, [int[]]$roles)
{
    return @{ publicationId = $publicationId; title = $title; issuePeriod = 'Summer/Fall 2026'; issueDate = '2026-06-01'; shortDescription = 'Short text'; sourceType = $sourceType;
              externalUrl = $url; isCurrent = $isCurrent; status = $status; publishAt = (Get-Date).ToUniversalTime().AddHours(-1).ToString('yyyy-MM-ddTHH:mm:ssZ'); expiresAt = $null;
              isFeatured = $false; allParishes = $allParishes; parishIds = @($parishes); roleIds = @($roles) }
}

$png = [byte[]](0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A) + [byte[]](1..40)
$pdf = [Text.Encoding]::ASCII.GetBytes("%PDF-1.4`n% e2e`n")
#endregion

$tag = "e2en$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$pass = New-Password
$who = @('dadmin', 'dreader', 'aadmin', 'astaff', 'bstaff')
$mail = @{}; foreach ($w in $who) { $mail[$w] = "$tag.$w$domain" }
$tokens = @{}
$ids = @{}
$pub = @{}
$legacyFile = "$tag-legacy.pdf"

try
{
    #region Setup
    $setup = @"
DECLARE @StateId int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id);
DECLARE @p varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$pass', @PasswordEncrypted = @p OUTPUT;
INSERT INTO dbo.Diocese (Code, Name, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Email, Mobile)
VALUES (N'$tag', N'E2E Newsletter Diocese $tag', '1900-01-01', '1900-01-01', N'1 Cathedral Way', N'Testopolis', @StateId, N'10000', 1, N'$tag.diocese$domain', N'5550000000');
DECLARE @D int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@D, N'$tag-A', N'E2E Newsletter Parish A $tag', N'Saint A', '1960-01-01', '1965-06-01', N'1 A Street', N'Testville', @StateId, N'12345', 1, N'5551234567', N'$tag.a$domain');
DECLARE @A int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@D, N'$tag-B', N'E2E Newsletter Parish B $tag', N'Saint B', '1960-01-01', '1965-06-01', N'1 B Street', N'Testville', @StateId, N'12345', 1, N'5551234568', N'$tag.b$domain');
DECLARE @B int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@D, NULL, N'$($mail.dadmin)',  @p, N'E2E', N'DioceseAdmin', 1, 1, 0, 1, 0),
 (@D, NULL, N'$($mail.dreader)', @p, N'E2E', N'DioceseReader', 7, 1, 0, 1, 0),
 (@D, @A,   N'$($mail.aadmin)',  @p, N'E2E', N'ParishAAdmin', 1, 1, 0, 0, 1),
 (@D, @A,   N'$($mail.astaff)',  @p, N'E2E', N'ParishAStaff', 7, 1, 0, 0, 1),
 (@D, @B,   N'$($mail.bstaff)',  @p, N'E2E', N'ParishBStaff', 7, 1, 0, 0, 1);
INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight) VALUES (@D, 1, 61, 1), (@D, 7, 61, 2), (@D, 1, 36, 1);
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@A, 1, 20, 1), (@A, 7, 20, 2), (@B, 7, 20, 2);
SELECT CONCAT(@D, '|', @A, '|', @B, '|', (SELECT Id FROM dbo.NewsletterPublication WHERE DioceseId IS NULL AND Name = N'Magazine' AND IsDeleted = 0), '|',
              (SELECT Id FROM dbo.NewsletterPublication WHERE DioceseId IS NULL AND Name = N'Weekly Bulletin' AND IsDeleted = 0));
"@
    $parts = (Get-Scalar $setup).Split('|')
    $ids.D = [int]$parts[0]; $ids.A = [int]$parts[1]; $ids.B = [int]$parts[2]; $pub.Magazine = [int]$parts[3]; $pub.Bulletin = [int]$parts[4]

    $signIns = @()
    foreach ($w in $who)
    {
        $base = if ($w -like 'd*') { $DioceseUrl } else { $ParishUrl }
        $s = Invoke-Api $base 'POST' 'SignIn' @{ email = $mail[$w]; password = $pass } '' '' 'Authentication'
        $tokens[$w] = [string]$s.Data.token
        $signIns += "$w $($s.Status)"
    }
    $allIn = @($tokens.Values | Where-Object { $_ }).Count -eq $who.Count
    Add-Case 'N-01' 'Setup: two Diocese accounts (Admin Newsletter RW, Staff Newsletter RO) and three Parish accounts (A Admin RW, A Staff RO, B Staff RO) sign in' '5 tokens' ($signIns -join ', ') $allIn
    if (-not $allIn) { throw 'Cannot continue without the tokens.' }
    #endregion

    #region N-02 rights
    $r1 = Invoke-Api $DioceseUrl 'GET' 'GetNewsletterList' $null ''
    $r2 = Invoke-Api $ParishUrl 'GET' 'GetNewsletterList' $null ''
    $r3 = Invoke-Api $DioceseUrl 'POST' 'SaveNewsletter' (New-NewsletterBody "$tag RO" $pub.Magazine 2 'https://x.example' $false 1 $true @() @()) $tokens.dreader
    $r4 = Invoke-Api $ParishUrl 'DELETE' 'DeleteNewsletter' $null $tokens.astaff '?id=1'
    Add-Case 'N-02' 'Rights: no token (Diocese, Parish); a Read Only user saving or deleting' '401, 401, 403, 403' "$($r1.Status), $($r2.Status), $($r3.Status), $($r4.Status)" ($r1.Status -eq 401 -and $r2.Status -eq 401 -and $r3.Status -eq 403 -and $r4.Status -eq 403)
    #endregion

    #region N-03 options
    $o1 = Invoke-Api $DioceseUrl 'GET' 'GetNewsletterOptions' $null $tokens.dadmin
    $o2 = Invoke-Api $ParishUrl 'GET' 'GetNewsletterOptions' $null $tokens.astaff
    $system = @($o1.Data.publications | Where-Object { $_.isSystem } | ForEach-Object { $_.name })
    $dParishes = @($o1.Data.parishes | Where-Object { $_.id -in @($ids.A, $ids.B) }).Count
    Add-Case 'N-03' 'Options: the five system publications, parishes A and B in the Diocese portal, no parishes in the Parish portal' '200 200, 5 system, 2 parishes, 0 parishes' "$($o1.Status) $($o2.Status), $($system.Count) system ($($system -join ', ')), $dParishes parishes, $(@($o2.Data.parishes).Count) parishes" ($o1.Status -eq 200 -and $o2.Status -eq 200 -and $system.Count -ge 5 -and ($system -contains 'Parish Newsletter') -and $dParishes -eq 2 -and @($o2.Data.parishes).Count -eq 0)
    #endregion

    #region N-04 validation and publish without a file
    $v1 = Invoke-Api $DioceseUrl 'POST' 'SaveNewsletter' (New-NewsletterBody "$tag X" 0 2 'https://x.example' $false 1 $true @() @()) $tokens.dadmin
    $v2 = Invoke-Api $DioceseUrl 'POST' 'SaveNewsletter' (New-NewsletterBody "$tag X" $pub.Magazine 2 '' $false 1 $true @() @()) $tokens.dadmin
    $v3 = Invoke-Api $DioceseUrl 'POST' 'SaveNewsletter' (New-NewsletterBody "$tag X" $pub.Magazine 2 'ftp://x.example' $false 1 $true @() @()) $tokens.dadmin
    $v4 = Invoke-Api $DioceseUrl 'POST' 'SaveNewsletter' (New-NewsletterBody "$tag Published No File" $pub.Magazine 1 $null $false 2 $true @() @()) $tokens.dadmin
    $saved = Get-Scalar "SELECT COUNT(*) FROM dbo.Newsletter WHERE Title = N'$tag Published No File'"
    Add-Case 'N-04' 'Validation: no publication; a link newsletter without a link; an ftp link; a Published File newsletter without its file (refused by the server, nothing saved)' `
        '400 Publication Is Required.; 400 External Link Is Required For An External Link Newsletter.; 400 External Link Must Be A Valid Http Or Https Link Of At Most 500 Characters.; 422 Upload The Newsletter File Before Publishing. 0 saved' `
        "$($v1.Status) $(Get-Messages $v1); $($v2.Status) $(Get-Messages $v2); $($v3.Status) $(Get-Messages $v3); $($v4.Status) $($v4.Message) $saved saved" `
        ($v1.Status -eq 400 -and (Get-Messages $v1) -eq 'Publication Is Required.' -and $v2.Status -eq 400 -and (Get-Messages $v2) -eq 'External Link Is Required For An External Link Newsletter.' -and $v3.Status -eq 400 -and (Get-Messages $v3) -eq 'External Link Must Be A Valid Http Or Https Link Of At Most 500 Characters.' -and $v4.Status -eq 422 -and $v4.Message -eq 'Upload The Newsletter File Before Publishing.' -and $saved -eq '0')
    #endregion

    #region N-05 a File newsletter: draft, upload, publish, replace the file
    $summer = "$tag Summer Magazine"
    $s1 = Invoke-Api $DioceseUrl 'POST' 'SaveNewsletter' (New-NewsletterBody $summer $pub.Magazine 1 'https://ignored.example' $true 1 $false @($ids.A) @(7)) $tokens.dadmin
    $ids.Summer = [int]$s1.Data
    $f1 = Invoke-Upload $DioceseUrl 'UploadIssueFile' $ids.Summer $pdf 'Summer.pdf' $tokens.dadmin
    $file1Path = Join-Path $newslettersFolder (Get-Scalar "SELECT StoredName FROM dbo.NewsletterFile WHERE Id = $([int]$f1.Data)")
    $pubBody = New-NewsletterBody $summer $pub.Magazine 1 $null $true 2 $false @($ids.A) @(7); $pubBody.id = $ids.Summer
    $u1 = Invoke-Api $DioceseUrl 'PUT' 'UpdateNewsletter' $pubBody $tokens.dadmin
    $g1 = Invoke-Api $DioceseUrl 'GET' 'GetIssueFile' $null $tokens.dadmin "?newsletterId=$($ids.Summer)"
    $f2 = Invoke-Upload $DioceseUrl 'UploadIssueFile' $ids.Summer $png 'Summer.png' $tokens.dadmin
    $rows = Get-Scalar "SELECT COUNT(*) FROM dbo.NewsletterFile WHERE NewsletterId = $($ids.Summer)"
    $url = Get-Scalar "SELECT ISNULL(ExternalUrl, N'NULL') FROM dbo.Newsletter WHERE Id = $($ids.Summer)"
    $g2 = Invoke-Api $DioceseUrl 'GET' 'GetIssueFile' $null $tokens.dadmin "?newsletterId=$($ids.Summer)"
    $d1 = Invoke-Api $DioceseUrl 'DELETE' 'DeleteIssueFile' $null $tokens.dadmin "?newsletterId=$($ids.Summer)"
    Add-Case 'N-05' 'File newsletter: saved as Draft (the link sent is cleared), PDF uploaded, published, served with its name; a PNG replaces it (1 file row, the PDF deleted, served inline); the file of a Published File newsletter cannot be removed' `
        '201 NULL; 201 File Uploaded Successfully.; 200 Updated Successfully.; 200 application/pdf Summer.pdf; 201; 1 row, old file gone; 200 image/png; 422 The File Of A Published Newsletter Can Be Replaced But Not Removed.' `
        "$($s1.Status) $url; $($f1.Status) $($f1.Message); $($u1.Status) $($u1.Message); $($g1.Status) $($g1.Type) $($g1.FileName); $($f2.Status); $rows row, old file $(if (Test-Path $file1Path) { 'kept' } else { 'gone' }); $($g2.Status) $($g2.Type); $($d1.Status) $($d1.Message)" `
        ($s1.Status -eq 201 -and $url -eq 'NULL' -and $f1.Status -eq 201 -and $f1.Message -eq 'File Uploaded Successfully.' -and $u1.Status -eq 200 -and $u1.Message -eq 'Updated Successfully.' -and $g1.Status -eq 200 -and $g1.Type -eq 'application/pdf' -and $g1.FileName -like '*Summer.pdf*' -and $f2.Status -eq 201 -and $rows -eq '1' -and -not (Test-Path $file1Path) -and $g2.Status -eq 200 -and $g2.Type -eq 'image/png' -and $d1.Status -eq 422 -and $d1.Message -eq 'The File Of A Published Newsletter Can Be Replaced But Not Removed.')
    #endregion

    #region N-06 the read-only diocese item in the parish and the role targeting
    $pa = Invoke-Api $ParishUrl 'GET' 'GetNewsletterById' $null $tokens.astaff "?id=$($ids.Summer)"
    $pb = Invoke-Api $ParishUrl 'GET' 'GetNewsletterById' $null $tokens.bstaff "?id=$($ids.Summer)"
    $pr = Invoke-Api $ParishUrl 'GET' 'GetNewsletterById' $null $tokens.aadmin "?id=$($ids.Summer)"
    $pf = Invoke-Api $ParishUrl 'GET' 'GetIssueFile' $null $tokens.astaff "?newsletterId=$($ids.Summer)"
    $la = Get-Titles (Invoke-Api $ParishUrl 'GET' 'GetNewsletterList' $null $tokens.astaff '?pageNumber=1&pageSize=100&source=2')
    $hij = New-NewsletterBody 'Hijack' $pub.Magazine 2 'https://x.example' $false 1 $false @() @(); $hij.id = $ids.Summer
    $pu = Invoke-Api $ParishUrl 'PUT' 'UpdateNewsletter' $hij $tokens.aadmin
    $pup = Invoke-Upload $ParishUrl 'UploadCover' $ids.Summer $png 'c.png' $tokens.aadmin
    Add-Case 'N-06' 'Targeting: the diocese item for parish A and role 7 is read only for parish-A staff (by id, its file, the diocese source of the list), 404 for parish-B staff and for a parish-A user of role 1; the Parish portal cannot update it or upload to it' `
        '200 isDiocese True isEditable False; 200 file; listed; 404; 404; 404; 404' `
        "$($pa.Status) isDiocese $($pa.Data.item.isDiocese) isEditable $($pa.Data.item.isEditable); $($pf.Status) file; $(if ($la -contains $summer) { 'listed' } else { 'not listed' }); $($pb.Status); $($pr.Status); $($pu.Status); $($pup.Status)" `
        ($pa.Status -eq 200 -and $pa.Data.item.isDiocese -eq $true -and $pa.Data.item.isEditable -eq $false -and $pf.Status -eq 200 -and ($la -contains $summer) -and $pb.Status -eq 404 -and $pr.Status -eq 404 -and $pu.Status -eq 404 -and $pup.Status -eq 404)
    #endregion

    #region N-07 an external link newsletter and a single current issue
    $fall = "$tag Fall Magazine"
    $s2 = Invoke-Api $DioceseUrl 'POST' 'SaveNewsletter' (New-NewsletterBody $fall $pub.Magazine 2 'https://issuu.example/fall' $true 2 $true @() @()) $tokens.dadmin
    $ids.Fall = [int]$s2.Data
    $cur = Invoke-Api $DioceseUrl 'GET' 'GetNewsletterList' $null $tokens.dadmin '?pageNumber=1&pageSize=100&isCurrent=true&status=2&sortBy=issueDate&sortDescending=true'
    $curTitles = @($cur.Data.items | ForEach-Object { $_.title } | Where-Object { $_ -like "$tag*" })
    $fallRow = @($cur.Data.items | Where-Object { $_.id -eq $ids.Fall })[0]
    Add-Case 'N-07' 'External link newsletter, current: saved 201; the Current Issues query (isCurrent, status 2, pageSize 100) lists it alone for Magazine (the Summer issue was cleared), with its link and no file' `
        "201; $fall; sourceType 2 https://issuu.example/fall hasFile False" `
        "$($s2.Status); $($curTitles -join ', '); sourceType $($fallRow.sourceType) $($fallRow.externalUrl) hasFile $($fallRow.hasFile)" `
        ($s2.Status -eq 201 -and $cur.Status -eq 200 -and ($curTitles -join ', ') -eq $fall -and $fallRow.sourceType -eq 2 -and $fallRow.externalUrl -eq 'https://issuu.example/fall' -and $fallRow.hasFile -eq $false)
    $sc = Invoke-Api $DioceseUrl 'PUT' 'SetCurrentNewsletter' @{ id = $ids.Summer; isCurrent = $true } $tokens.dadmin
    $flags = Get-Scalar "SELECT CONCAT((SELECT CAST(IsCurrent AS int) FROM dbo.Newsletter WHERE Id = $($ids.Summer)), '/', (SELECT CAST(IsCurrent AS int) FROM dbo.Newsletter WHERE Id = $($ids.Fall)))"
    $sr = Invoke-Api $DioceseUrl 'PUT' 'SetCurrentNewsletter' @{ id = $ids.Summer; isCurrent = $false } $tokens.dreader
    $sp = Invoke-Api $ParishUrl 'PUT' 'SetCurrentNewsletter' @{ id = $ids.Fall; isCurrent = $true } $tokens.aadmin
    Add-Case 'N-08' 'SetCurrentNewsletter: Summer becomes current and Fall is cleared; a Read Only user 403; the Parish portal on a diocese item 404' '200 Updated Successfully. 1/0; 403; 404' "$($sc.Status) $($sc.Message) $flags; $($sr.Status); $($sp.Status)" ($sc.Status -eq 200 -and $sc.Message -eq 'Updated Successfully.' -and $flags -eq '1/0' -and $sr.Status -eq 403 -and $sp.Status -eq 404)
    #endregion

    #region N-09 cover
    $c1 = Invoke-Upload $DioceseUrl 'UploadCover' $ids.Fall $png 'cover.png' $tokens.dadmin
    $c2 = Invoke-Api $ParishUrl 'GET' 'GetCover' $null $tokens.bstaff "?newsletterId=$($ids.Fall)"
    $c3 = Invoke-Upload $DioceseUrl 'UploadCover' $ids.Fall $pdf 'cover.png' $tokens.dadmin
    $coverPath = Join-Path $newslettersFolder (Get-Scalar "SELECT CoverStoredName FROM dbo.Newsletter WHERE Id = $($ids.Fall)")
    $c4 = Invoke-Api $DioceseUrl 'DELETE' 'RemoveCover' $null $tokens.dadmin "?newsletterId=$($ids.Fall)"
    Add-Case 'N-09' 'Cover: uploaded; read by parish-B staff (the all-parish item); a PDF refused; removed (file deleted)' '200 Cover Uploaded Successfully.; 200 image/png; 400 Cover Must Be A PNG Or JPEG Image.; 200 Cover Removed Successfully. file gone' `
        "$($c1.Status) $($c1.Message); $($c2.Status) $($c2.Type); $($c3.Status) $(Get-Messages $c3); $($c4.Status) $($c4.Message) file $(if (Test-Path $coverPath) { 'kept' } else { 'gone' })" `
        ($c1.Status -eq 200 -and $c1.Message -eq 'Cover Uploaded Successfully.' -and $c2.Status -eq 200 -and $c2.Type -eq 'image/png' -and $c3.Status -eq 400 -and (Get-Messages $c3) -eq 'Cover Must Be A PNG Or JPEG Image.' -and $c4.Status -eq 200 -and $c4.Message -eq 'Cover Removed Successfully.' -and -not (Test-Path $coverPath))
    #endregion

    #region N-10 the parish's own newsletter and the source filter
    $own = "$tag Parish Bulletin"
    $p1 = Invoke-Api $ParishUrl 'POST' 'SaveNewsletter' (New-NewsletterBody $own $pub.Bulletin 2 'https://parish.example/b' $true 2 $true @($ids.B) @()) $tokens.aadmin
    $ids.Own = [int]$p1.Data
    $pAll = Get-Scalar "SELECT CONCAT(CAST(AllParishes AS int), '/', (SELECT COUNT(*) FROM dbo.NewsletterParish WHERE NewsletterId = $($ids.Own)), '/', ParishId, '/', CAST(IsCurrent AS int)) FROM dbo.Newsletter WHERE Id = $($ids.Own)"
    $src1 = Get-Titles (Invoke-Api $ParishUrl 'GET' 'GetNewsletterList' $null $tokens.astaff '?pageNumber=1&pageSize=100&source=1')
    $bl = Get-Titles (Invoke-Api $ParishUrl 'GET' 'GetNewsletterList' $null $tokens.bstaff '?pageNumber=1&pageSize=100')
    Add-Case 'N-10' 'Parish newsletter: saved in parish A (All Parishes and parish B ignored), current; source 1 own only; not seen by parish B (which sees the all-parish Fall issue)' `
        "201 0/0/$($ids.A)/1; own True summer False; own False fall True" `
        "$($p1.Status) $pAll; own $($src1 -contains $own) summer $($src1 -contains $summer); own $($bl -contains $own) fall $($bl -contains $fall)" `
        ($p1.Status -eq 201 -and $pAll -eq "0/0/$($ids.A)/1" -and ($src1 -contains $own) -and -not ($src1 -contains $summer) -and -not ($bl -contains $own) -and ($bl -contains $fall))
    #endregion

    #region N-11 a token of the other portal
    $x1 = Invoke-Api $DioceseUrl 'GET' 'GetNewsletterList' $null $tokens.aadmin '?pageNumber=1&pageSize=10'
    $x2 = Invoke-Api $DioceseUrl 'POST' 'SaveNewsletter' (New-NewsletterBody "$tag Cross Portal" $pub.Magazine 2 'https://x.example' $false 1 $true @() @()) $tokens.aadmin
    $x3 = Invoke-Api $ParishUrl 'GET' 'GetNewsletterList' $null $tokens.dadmin '?pageNumber=1&pageSize=10'
    $x4 = Invoke-Api $ParishUrl 'GET' 'GetNewsletterById' $null $tokens.dadmin "?id=$($ids.Own)"
    $cross = Get-Scalar "SELECT COUNT(*) FROM dbo.Newsletter WHERE Title = N'$tag Cross Portal'"
    Add-Case 'N-11' 'A token of the other portal: a Parish token (role 1, which also holds Read/Write on Diocese Newsletter 61 here, so the menu right passes) on the Diocese API, and a Diocese token on the Parish API, are refused by the service' `
        '403 x4, nothing saved' "$($x1.Status), $($x2.Status), $($x3.Status), $($x4.Status), $cross saved" ($x1.Status -eq 403 -and $x2.Status -eq 403 -and $x3.Status -eq 403 -and $x4.Status -eq 403 -and $cross -eq '0')
    #endregion

    #region N-12 a migrated Parish newsletter is visible to its parish only
    $legacyId = Get-Scalar "INSERT INTO Parish.Newsletter (ParishId, Name, DateFrom, DateTo, OriginalFileName, StoredFileName, ContentType, SizeBytes, CreatedBy, CreatedAt) VALUES ($($ids.A), N'$tag Legacy Bulletin', '2026-11-01', '2026-11-30', N'November.pdf', N'$legacyFile', N'application/pdf', $($pdf.Length), NULL, '2026-11-02T10:00:00'); SELECT CAST(SCOPE_IDENTITY() AS int);"
    $migration = Get-Scalar 'EXEC dbo.usp_Newsletter_MigrateLegacy;'
    $ids.Migrated = [int](Get-Scalar "SELECT Id FROM dbo.Newsletter WHERE LegacyNewsletterId = $legacyId")
    if (-not (Test-Path $newslettersFolder)) { New-Item -ItemType Directory -Path $newslettersFolder | Out-Null }
    [IO.File]::WriteAllBytes((Join-Path $newslettersFolder $legacyFile), $pdf)
    $m1 = Invoke-Api $ParishUrl 'GET' 'GetNewsletterById' $null $tokens.astaff "?id=$($ids.Migrated)"
    $m2 = Invoke-Api $ParishUrl 'GET' 'GetIssueFile' $null $tokens.astaff "?newsletterId=$($ids.Migrated)"
    $m3 = Invoke-Api $ParishUrl 'GET' 'GetNewsletterById' $null $tokens.bstaff "?id=$($ids.Migrated)"
    $m4 = Invoke-Api $DioceseUrl 'GET' 'GetNewsletterById' $null $tokens.dadmin "?id=$($ids.Migrated)"
    $ml = Get-Titles (Invoke-Api $ParishUrl 'GET' 'GetNewsletterList' $null $tokens.bstaff '?pageNumber=1&pageSize=100')
    $it = $m1.Data.item
    Add-Case 'N-12' 'Migration: a live Parish.Newsletter row of parish A is migrated (Parish Newsletter, period, Published, file kind 2) and visible to parish A with its file; not to parish B (by id or list) nor to the Diocese portal' `
        "migrated; 200 Parish Newsletter 2026-11-01 - 2026-11-30 2026-11-01 status 2 editable False files 1; 200 application/pdf November.pdf; 404; not listed; 404" `
        "$(if ($ids.Migrated -gt 0) { 'migrated' } else { "not migrated ($migration)" }); $($m1.Status) $($it.publicationName) $($it.issuePeriod) $($it.issueDate) status $($it.status) editable $($it.isEditable) files $(@($m1.Data.files).Count); $($m2.Status) $($m2.Type) $($m2.FileName); $($m3.Status); $(if ($ml -contains "$tag Legacy Bulletin") { 'listed' } else { 'not listed' }); $($m4.Status)" `
        ($ids.Migrated -gt 0 -and $m1.Status -eq 200 -and $it.publicationName -eq 'Parish Newsletter' -and $it.issuePeriod -eq '2026-11-01 - 2026-11-30' -and $it.issueDate -eq '2026-11-01' -and $it.status -eq 2 -and $it.isEditable -eq $false -and @($m1.Data.files).Count -eq 1 -and $m2.Status -eq 200 -and $m2.Type -eq 'application/pdf' -and $m2.FileName -like '*November.pdf*' -and $m3.Status -eq 404 -and -not ($ml -contains "$tag Legacy Bulletin") -and $m4.Status -eq 404)
    #endregion

    #region N-13 Data Acquisition: Newsletter Publication (node 8)
    $a0 = Invoke-Api $DioceseUrl 'GET' 'GetSupportData' $null $tokens.dadmin '?supportDataId=8&pageNumber=1&pageSize=100' 'SupportData'
    $a1 = Invoke-Api $DioceseUrl 'POST' 'SaveSupportData' @{ supportDataId = 8; name = "$tag Annual Report" } $tokens.dadmin '' 'SupportData'
    $pubId = [int]$a1.Data
    $a2 = Invoke-Api $DioceseUrl 'POST' 'SaveSupportData' @{ supportDataId = 8; name = 'Magazine' } $tokens.dadmin '' 'SupportData'
    $a3 = Invoke-Api $DioceseUrl 'POST' 'SaveNewsletter' (New-NewsletterBody "$tag Annual" $pubId 2 'https://x.example/annual' $false 1 $true @() @()) $tokens.dadmin
    $a4 = Invoke-Api $DioceseUrl 'DELETE' 'DeleteSupportData' $null $tokens.dadmin "?supportDataId=8&id=$pubId" 'SupportData'
    $a5 = Invoke-Api $DioceseUrl 'DELETE' 'DeleteSupportData' $null $tokens.dadmin "?supportDataId=8&id=$($pub.Magazine)" 'SupportData'
    Add-Case 'N-13' 'Data Acquisition Newsletter Publication (node 8): 5 system rows; add 201; a system name 409; a newsletter uses the new publication; delete in use 409; delete a system row 403' `
        '200 5 system; 201; 409 A Newsletter Publication With This Name Already Exists.; 201; 409 This Publication Is Used By A Newsletter And Cannot Be Deleted.; 403 A System Publication Is Read Only And Cannot Be Renamed Or Deleted.' `
        "$($a0.Status) $(@($a0.Data.items | Where-Object { $_.isSystem }).Count) system; $($a1.Status); $($a2.Status) $($a2.Message); $($a3.Status); $($a4.Status) $($a4.Message); $($a5.Status) $($a5.Message)" `
        ($a0.Status -eq 200 -and @($a0.Data.items | Where-Object { $_.isSystem }).Count -ge 5 -and $a1.Status -eq 201 -and $a2.Status -eq 409 -and $a2.Message -eq 'A Newsletter Publication With This Name Already Exists.' -and $a3.Status -eq 201 -and $a4.Status -eq 409 -and $a4.Message -eq 'This Publication Is Used By A Newsletter And Cannot Be Deleted.' -and $a5.Status -eq 403 -and $a5.Message -eq 'A System Publication Is Read Only And Cannot Be Renamed Or Deleted.')
    #endregion

    #region N-14 delete
    $e1 = Invoke-Api $ParishUrl 'DELETE' 'DeleteNewsletter' $null $tokens.aadmin "?id=$($ids.Fall)"
    $e2 = Invoke-Api $DioceseUrl 'DELETE' 'DeleteNewsletter' $null $tokens.dadmin "?id=$($ids.Fall)"
    $e3 = Invoke-Api $ParishUrl 'GET' 'GetNewsletterById' $null $tokens.bstaff "?id=$($ids.Fall)"
    Add-Case 'N-14' 'Delete: the Parish portal cannot delete a diocese newsletter (404); the Diocese portal 200; it leaves the parish' '404; 200 Deleted Successfully.; 404' "$($e1.Status); $($e2.Status) $($e2.Message); $($e3.Status)" ($e1.Status -eq 404 -and $e2.Status -eq 200 -and $e2.Message -eq 'Deleted Successfully.' -and $e3.Status -eq 404)
    #endregion
}
finally
{
    #region Cleanup
    if ($ids.D)
    {
        $stored = @(Invoke-Sql "SELECT f.StoredName FROM dbo.NewsletterFile AS f INNER JOIN dbo.Newsletter AS n ON n.Id = f.NewsletterId WHERE n.DioceseId = $($ids.D) UNION ALL SELECT CoverStoredName FROM dbo.Newsletter WHERE DioceseId = $($ids.D) AND CoverStoredName IS NOT NULL" | Where-Object { $_ -and $_.Trim() } | ForEach-Object { $_.Trim() })
        $stored += $legacyFile
        foreach ($s in $stored) { $path = Join-Path $newslettersFolder $s; if (Test-Path $path) { Remove-Item $path -Force } }
        $cleanup = @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @D int = $($ids.D);
IF EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = @D AND Code <> N'$tag') THROW 50001, 'Guard: the diocese is not the e2e diocese; nothing was removed.', 1;
DELETE f FROM dbo.NewsletterFile AS f INNER JOIN dbo.Newsletter AS n ON n.Id = f.NewsletterId WHERE n.DioceseId = @D;
DELETE r FROM dbo.NewsletterRole AS r INNER JOIN dbo.Newsletter AS n ON n.Id = r.NewsletterId WHERE n.DioceseId = @D;
DELETE p FROM dbo.NewsletterParish AS p INNER JOIN dbo.Newsletter AS n ON n.Id = p.NewsletterId WHERE n.DioceseId = @D;
DELETE FROM dbo.Newsletter WHERE DioceseId = @D;
DELETE FROM dbo.NewsletterPublication WHERE DioceseId = @D;
DELETE l FROM Parish.Newsletter AS l INNER JOIN dbo.Parish AS p ON p.Id = l.ParishId WHERE p.DioceseId = @D;
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @D;
DELETE FROM Diocese.ModuleRight WHERE DioceseId = @D;
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
IF OBJECT_ID(N'Diocese.PasswordReset', N'U') IS NOT NULL DELETE pr FROM Diocese.PasswordReset AS pr INNER JOIN dbo.UserDetails AS u ON u.Id = pr.UserId WHERE u.Email LIKE N'$tag.%$domain';
UPDATE dbo.UserDetails SET CreatedBy = NULL, UpdatedBy = NULL WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Parish WHERE DioceseId = @D;
DELETE FROM dbo.Diocese WHERE Id = @D;
COMMIT TRANSACTION;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM dbo.Newsletter WHERE Title LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.NewsletterPublication WHERE Name LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.Newsletter WHERE Name LIKE N'$tag%') AS varchar(12));
"@
        $left = Get-Scalar $cleanup
        $filesLeft = @($stored | Where-Object { Test-Path (Join-Path $newslettersFolder $_) }).Count
        Add-Case 'N-99' 'Cleanup: the e2e diocese, parishes, accounts, rights, newsletters, publications, the legacy row and the stored files' '0 rows, 0 files left' "$left rows, $filesLeft files left" ($left -eq '0' -and $filesLeft -eq 0)
    }
    $env:SQLCMDPASSWORD = $null
    $http.Dispose()
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 300
$results | Where-Object { $_.Status -ne 'Pass' } | Format-List Id, Expected, Actual | Out-String -Width 300
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Diocese: $DioceseUrl    Parish: $ParishUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
