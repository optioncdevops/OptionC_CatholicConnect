# End-to-end checks of Circulars (Diocese phase 11 / Parish phase 15 step D; .claude/phases/Diocese/phase-11-communication-content/API-CONTRACT-CIRCULARS.md) against a running
# Diocese API and a running Parish API and the database that scripts 165 and 166 were applied to.
# Usage (start both APIs first; direct: http://localhost:5083 and http://localhost:5084, through the gateway: http://localhost:5080/diocese and http://localhost:5080/parish):
#   dotnet run --project Source\Backend\src\Services\Diocese\CatholicConnect.Diocese.API --launch-profile http
#   dotnet run --project Source\Backend\src\Services\Parish\CatholicConnect.Parish.API --launch-profile http
#   powershell -File e2e-circulars.ps1 [-DioceseUrl http://localhost:5083] [-ParishUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Diocese API project (ConnectionStrings:ConnString), or, when they hold none, from its appsettings.Development.json;
# nothing secret is printed or written. The script creates a fictional diocese with two parishes (A and B), accounts (e-mails ending @e2e.catholicconnect.local, random
# passwords generated here) and their rights on the Circulars features (Diocese 62, Parish 116) and on Data Acquisition (36), runs every case through the real APIs, and removes
# everything it created (rows and stored files) in the finally block. No existing row is changed.
# Proven here: the cross-portal 403; a diocese circular targeted to parish A and role 7 is read only for a parish-A user of role 7 and invisible to parish B and to a parish-A
# user of role 1; the number assigned per owner and year and the duplicate number refused; publish without the circular file refused; the circular file PDF only (replaced, not
# removable once published) and the attachments; withdraw and republish; supersede and the cycle refused; acknowledge once (409 the second time), refused for a parish
# circular and for a Read Only user; the acknowledgment status of the parish list rows (Acknowledged, Pending, Overdue) and the Pending Acknowledgment filter; the report
# counts (overdue among them) and the late flag; the Content message; Data Acquisition nodes 9 and 10. Script 167 (C-15, C-16): a superseding circular a parish cannot open
# is not shown to it (by id and in the list); a sub-parish (of parish A) sees the all-parish notice but cannot acknowledge it (422, status 0, not pending, not in the report).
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
$circularsFolder = Join-Path ([string]$settings.ApplicationFilePath.Doc_BasePath) 'Circulars'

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

function Invoke-Api([string]$base, [string]$method, [string]$action, $body, [string]$token, [string]$query = '', [string]$controller = 'Circular')
{
    $content = $null
    if ($null -ne $body) { $content = New-Object System.Net.Http.StringContent(($body | ConvertTo-Json -Compress -Depth 8), [Text.Encoding]::UTF8, 'application/json') }
    return Send-Request $method "$base/api/v1/$controller/$action$query" $content $token
}

function Invoke-Upload([string]$base, [string]$action, [int]$circularId, [byte[]]$file, [string]$fileName, [string]$token)
{
    $form = New-Object System.Net.Http.MultipartFormDataContent
    $form.Add((New-Object System.Net.Http.StringContent([string]$circularId)), 'circularId')
    $part = New-Object System.Net.Http.ByteArrayContent(, $file)
    $part.Headers.ContentType = New-Object System.Net.Http.Headers.MediaTypeHeaderValue('application/octet-stream')
    $form.Add($part, 'file', $fileName)
    return Send-Request 'POST' "$base/api/v1/Circular/$action" $form $token
}

function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}

function Get-Rows($answer) { if ($answer.Status -ne 200) { return @() }; return @($answer.Data.items) }

function Get-Titles($answer) { if ($answer.Status -ne 200) { return @("HTTP $($answer.Status)") }; return @($answer.Data.items | ForEach-Object { $_.title }) }

function Get-Messages($answer) { return (@($answer.Errors | ForEach-Object { $_.message }) -join ' ') }

function New-CircularBody([string]$title, [string]$number, [string]$issueDate, [int]$status, [bool]$allParishes, [int[]]$parishes, [int[]]$roles, [bool]$ack, [string]$due)
{
    return @{ circularNumber = $number; title = $title; issueDate = $issueDate; issuedById = $script:issuer; categoryId = $script:category; languageId = $script:language;
              shortDescription = 'Short text'; content = '<p>Body</p>'; effectiveDate = $null; readOutInstruction = 'Read at all Masses on 6 December 2026';
              isAcknowledgmentRequired = $ack; acknowledgmentDueDate = $due; supersedesId = $null; status = $status;
              publishAt = (Get-Date).ToUniversalTime().AddHours(-1).ToString('yyyy-MM-ddTHH:mm:ssZ'); expiresAt = $null; isFeatured = $false;
              allParishes = $allParishes; parishIds = @($parishes); roleIds = @($roles) }
}

$png = [byte[]](0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A) + [byte[]](1..40)
$pdf = [Text.Encoding]::ASCII.GetBytes("%PDF-1.4`n% e2e`n")
$zip = [byte[]](0x50, 0x4B, 0x03, 0x04) + [byte[]](1..20)
#endregion

$tag = "e2ec$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$pass = New-Password
$who = @('dadmin', 'dreader', 'aadmin', 'astaff', 'badmin', 'bstaff', 'sadmin')
$mail = @{}; foreach ($w in $who) { $mail[$w] = "$tag.$w$domain" }
$tokens = @{}
$ids = @{}

try
{
    #region Setup
    $setup = @"
DECLARE @StateId int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id);
DECLARE @p varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$pass', @PasswordEncrypted = @p OUTPUT;
INSERT INTO dbo.Diocese (Code, Name, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Email, Mobile)
VALUES (N'$tag', N'E2E Circular Diocese $tag', '1900-01-01', '1900-01-01', N'1 Cathedral Way', N'Testopolis', @StateId, N'10000', 1, N'$tag.diocese$domain', N'5550000000');
DECLARE @D int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@D, N'$tag-A', N'E2E Circular Parish A $tag', N'Saint A', '1960-01-01', '1965-06-01', N'1 A Street', N'Testville', @StateId, N'12345', 1, N'5551234567', N'$tag.a$domain');
DECLARE @A int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@D, N'$tag-B', N'E2E Circular Parish B $tag', N'Saint B', '1960-01-01', '1965-06-01', N'1 B Street', N'Testville', @StateId, N'12345', 1, N'5551234568', N'$tag.b$domain');
DECLARE @B int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@D, @A, N'$tag-S', N'E2E Circular Sub-Parish S $tag', N'Saint S', '1960-01-01', '1965-06-01', N'1 S Street', N'Testville', @StateId, N'12345', 1, N'5551234569', N'$tag.s$domain');
DECLARE @S int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@D, NULL, N'$($mail.dadmin)',  @p, N'E2E', N'DioceseAdmin', 1, 1, 0, 1, 0),
 (@D, NULL, N'$($mail.dreader)', @p, N'E2E', N'DioceseReader', 7, 1, 0, 1, 0),
 (@D, @A,   N'$($mail.aadmin)',  @p, N'E2E', N'ParishAAdmin', 1, 1, 0, 0, 1),
 (@D, @A,   N'$($mail.astaff)',  @p, N'E2E', N'ParishAStaff', 7, 1, 0, 0, 1),
 (@D, @B,   N'$($mail.badmin)',  @p, N'E2E', N'ParishBAdmin', 1, 1, 0, 0, 1),
 (@D, @B,   N'$($mail.bstaff)',  @p, N'E2E', N'ParishBStaff', 7, 1, 0, 0, 1),
 (@D, @S,   N'$($mail.sadmin)',  @p, N'E2E', N'SubParishAdmin', 1, 1, 0, 0, 1);
INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight) VALUES (@D, 1, 62, 1), (@D, 7, 62, 2), (@D, 1, 36, 1);
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@A, 1, 116, 1), (@A, 7, 116, 2), (@B, 1, 116, 1), (@B, 7, 116, 2), (@S, 1, 116, 1);
SELECT CONCAT(@D, '|', @A, '|', @B, '|', (SELECT Id FROM dbo.CircularIssuer WHERE DioceseId IS NULL AND Name = N'Bishop' AND IsDeleted = 0), '|',
              (SELECT Id FROM dbo.CircularCategory WHERE DioceseId IS NULL AND Name = N'Decree' AND IsDeleted = 0), '|', (SELECT TOP (1) Id FROM dbo.Language WHERE IsActive = 1 ORDER BY Id), '|', @S);
"@
    $parts = (Get-Scalar $setup).Split('|')
    $ids.D = [int]$parts[0]; $ids.A = [int]$parts[1]; $ids.B = [int]$parts[2]; $script:issuer = [int]$parts[3]; $script:category = [int]$parts[4]; $script:language = [int]$parts[5]; $ids.S = [int]$parts[6]

    $signIns = @()
    foreach ($w in $who)
    {
        $base = if ($w -like 'd*') { $DioceseUrl } else { $ParishUrl }
        $s = Invoke-Api $base 'POST' 'SignIn' @{ email = $mail[$w]; password = $pass } '' '' 'Authentication'
        $tokens[$w] = [string]$s.Data.token
        $signIns += "$w $($s.Status)"
    }
    $allIn = @($tokens.Values | Where-Object { $_ }).Count -eq $who.Count
    Add-Case 'C-01' 'Setup: two Diocese accounts (Admin Circulars RW, Staff RO) and five Parish accounts (A and B Admin RW, A and B Staff RO, role 7; sub-parish S of A Admin RW) sign in' '7 tokens' ($signIns -join ', ') $allIn
    if (-not $allIn) { throw 'Cannot continue without the tokens.' }
    #endregion

    #region C-02 rights
    $r1 = Invoke-Api $DioceseUrl 'GET' 'GetCircularList' $null ''
    $r2 = Invoke-Api $ParishUrl 'GET' 'GetCircularList' $null ''
    $r3 = Invoke-Api $DioceseUrl 'POST' 'SaveCircular' (New-CircularBody "$tag RO" $null '2026-03-01' 1 $true @() @() $false $null) $tokens.dreader
    $r4 = Invoke-Api $ParishUrl 'DELETE' 'DeleteCircular' $null $tokens.astaff '?id=1'
    Add-Case 'C-02' 'Rights: no token (Diocese, Parish); a Read Only user saving or deleting' '401, 401, 403, 403' "$($r1.Status), $($r2.Status), $($r3.Status), $($r4.Status)" ($r1.Status -eq 401 -and $r2.Status -eq 401 -and $r3.Status -eq 403 -and $r4.Status -eq 403)
    #endregion

    #region C-03 options
    $o1 = Invoke-Api $DioceseUrl 'GET' 'GetCircularOptions' $null $tokens.dadmin
    $o2 = Invoke-Api $ParishUrl 'GET' 'GetCircularOptions' $null $tokens.astaff
    $issuers = @($o1.Data.issuers | Where-Object { $_.isSystem }).Count
    $categories = @($o1.Data.categories | Where-Object { $_.isSystem }).Count
    $dParishes = @($o1.Data.parishes | Where-Object { $_.id -in @($ids.A, $ids.B) }).Count
    Add-Case 'C-03' 'Options: 5 system issuers, 7 system categories, the languages, parishes A and B in the Diocese portal, none in the Parish portal' '200 200, 5 issuers, 7 categories, languages, 2 parishes, 0 parishes' `
        "$($o1.Status) $($o2.Status), $issuers issuers, $categories categories, $(@($o1.Data.languages).Count) languages, $dParishes parishes, $(@($o2.Data.parishes).Count) parishes" `
        ($o1.Status -eq 200 -and $o2.Status -eq 200 -and $issuers -ge 5 -and $categories -ge 7 -and @($o1.Data.languages).Count -ge 1 -and $dParishes -eq 2 -and @($o2.Data.parishes).Count -eq 0)
    #endregion

    #region C-04 validation and publish without the file
    $b1 = New-CircularBody "$tag X" $null '2026-03-01' 1 $true @() @() $false $null; $b1.issuedById = 0
    $b2 = New-CircularBody "$tag X" $null '2026-03-01' 1 $true @() @() $true $null
    $b3 = New-CircularBody "$tag X" $null '2026-03-01' 1 $true @() @() $false $null; $b3.effectiveDate = '2026-02-28'
    $b4 = New-CircularBody "$tag X" $null '2026-03-01' 1 $true @() @() $false $null; $b4.content = 'x' * 100001
    $v1 = Invoke-Api $DioceseUrl 'POST' 'SaveCircular' $b1 $tokens.dadmin
    $v2 = Invoke-Api $DioceseUrl 'POST' 'SaveCircular' $b2 $tokens.dadmin
    $v3 = Invoke-Api $DioceseUrl 'POST' 'SaveCircular' $b3 $tokens.dadmin
    $v4 = Invoke-Api $DioceseUrl 'POST' 'SaveCircular' $b4 $tokens.dadmin
    $v5 = Invoke-Api $DioceseUrl 'POST' 'SaveCircular' (New-CircularBody "$tag Published No File" $null '2026-03-01' 2 $true @() @() $false $null) $tokens.dadmin
    $saved = Get-Scalar "SELECT COUNT(*) FROM dbo.Circular WHERE DioceseId = $($ids.D)"
    Add-Case 'C-04' 'Validation: no issuer; acknowledgment without a due date; effective date before the issue date; content over 100,000; Published without the circular file (refused by the server, nothing saved)' `
        '400 Issued By Is Required.; 400 Acknowledgment Due Date Is Required When Acknowledgment Is Required.; 400 Effective Date Must Be On Or After Issue Date.; 400 Content Must Be 100,000 Characters Or Fewer.; 422 Upload The Circular File Before Publishing. 0 saved' `
        "$($v1.Status) $(Get-Messages $v1); $($v2.Status) $(Get-Messages $v2); $($v3.Status) $(Get-Messages $v3); $($v4.Status) $(Get-Messages $v4); $($v5.Status) $($v5.Message) $saved saved" `
        ($v1.Status -eq 400 -and (Get-Messages $v1) -eq 'Issued By Is Required.' -and $v2.Status -eq 400 -and (Get-Messages $v2) -eq 'Acknowledgment Due Date Is Required When Acknowledgment Is Required.' -and $v3.Status -eq 400 -and (Get-Messages $v3) -eq 'Effective Date Must Be On Or After Issue Date.' -and $v4.Status -eq 400 -and (Get-Messages $v4) -eq 'Content Must Be 100,000 Characters Or Fewer.' -and $v5.Status -eq 422 -and $v5.Message -eq 'Upload The Circular File Before Publishing.' -and $saved -eq '0')
    #endregion

    #region C-05 the number assigned per owner and year, a duplicate refused, kept on update
    $n1 = Invoke-Api $DioceseUrl 'POST' 'SaveCircular' (New-CircularBody "$tag Lenten Decree" $null '2026-02-01' 1 $false @($ids.A) @(7) $false $null) $tokens.dadmin
    $ids.Lent = [int]$n1.Data
    $n2 = Invoke-Api $DioceseUrl 'POST' 'SaveCircular' (New-CircularBody "$tag Second" '' '2026-03-01' 1 $true @() @() $false $null) $tokens.dadmin
    $ids.Second = [int]$n2.Data
    $n3 = Invoke-Api $DioceseUrl 'POST' 'SaveCircular' (New-CircularBody "$tag Duplicate" '2026/002' '2026-03-02' 1 $true @() @() $false $null) $tokens.dadmin
    $n4 = Invoke-Api $ParishUrl 'POST' 'SaveCircular' (New-CircularBody "$tag Parish Letter" $null '2026-04-01' 1 $true @($ids.B) @() $true '2026-05-01') $tokens.aadmin
    $ids.ParishLetter = [int]$n4.Data
    $u0 = New-CircularBody "$tag Second Edited" $null '2026-03-01' 1 $true @() @() $false $null; $u0.id = $ids.Second
    $n5 = Invoke-Api $DioceseUrl 'PUT' 'UpdateCircular' $u0 $tokens.dadmin
    $numbers = Get-Scalar "SELECT CONCAT((SELECT CircularNumber FROM dbo.Circular WHERE Id = $($ids.Lent)), ' ', (SELECT CircularNumber FROM dbo.Circular WHERE Id = $($ids.Second)), ' ', (SELECT CONCAT(CircularNumber, ' ack ', CAST(IsAcknowledgmentRequired AS int), ' all ', CAST(AllParishes AS int), ' parishes ', (SELECT COUNT(*) FROM dbo.CircularParish WHERE CircularId = $($ids.ParishLetter))) FROM dbo.Circular WHERE Id = $($ids.ParishLetter)))"
    Add-Case 'C-05' 'Number: two diocese circulars get 2026/001 and 2026/002; a typed used number 409; the parish numbers its own (acknowledgment and parishes ignored); an update with an empty number keeps it' `
        '201 201 409 This Circular Number Is Already Used. 201 200; 2026/001 2026/002 2026/001 ack 0 all 0 parishes 0' `
        "$($n1.Status) $($n2.Status) $($n3.Status) $($n3.Message) $($n4.Status) $($n5.Status); $numbers" `
        ($n1.Status -eq 201 -and $n2.Status -eq 201 -and $n3.Status -eq 409 -and $n3.Message -eq 'This Circular Number Is Already Used.' -and $n4.Status -eq 201 -and $n5.Status -eq 200 -and $numbers -eq '2026/001 2026/002 2026/001 ack 0 all 0 parishes 0')
    #endregion

    #region C-06 the circular file (PDF only) and the attachments
    $f0 = Invoke-Upload $DioceseUrl 'UploadCircularFile' $ids.Lent $png 'scan.png' $tokens.dadmin
    $f1 = Invoke-Upload $DioceseUrl 'UploadCircularFile' $ids.Lent $pdf 'Lent.pdf' $tokens.dadmin
    $file1Path = Join-Path $circularsFolder (Get-Scalar "SELECT StoredName FROM dbo.CircularFile WHERE Id = $([int]$f1.Data)")
    $pub = New-CircularBody "$tag Lenten Decree" $null '2026-02-01' 2 $false @($ids.A) @(7) $false $null; $pub.id = $ids.Lent
    $u1 = Invoke-Api $DioceseUrl 'PUT' 'UpdateCircular' $pub $tokens.dadmin
    $f2 = Invoke-Upload $DioceseUrl 'UploadCircularFile' $ids.Lent $pdf 'Lent v2.pdf' $tokens.dadmin
    $rows = Get-Scalar "SELECT COUNT(*) FROM dbo.CircularFile WHERE CircularId = $($ids.Lent) AND Kind = 2"
    $g1 = Invoke-Api $DioceseUrl 'GET' 'GetCircularFile' $null $tokens.dadmin "?circularId=$($ids.Lent)"
    $d1 = Invoke-Api $DioceseUrl 'DELETE' 'DeleteCircularFile' $null $tokens.dadmin "?circularId=$($ids.Lent)"
    $a1 = Invoke-Upload $DioceseUrl 'UploadAttachment' $ids.Lent $png 'map.png' $tokens.dadmin
    $a2 = Invoke-Upload $DioceseUrl 'UploadAttachment' $ids.Lent $pdf 'form.pdf' $tokens.dadmin
    $a3 = Invoke-Upload $DioceseUrl 'UploadAttachment' $ids.Lent $zip 'form.docx' $tokens.dadmin
    $ga = Invoke-Api $DioceseUrl 'GET' 'GetAttachment' $null $tokens.dadmin "?circularId=$($ids.Lent)&fileId=$([int]$a1.Data)"
    $gb = Invoke-Api $DioceseUrl 'GET' 'GetAttachment' $null $tokens.dadmin "?circularId=$($ids.Lent)&fileId=$([int]$a2.Data)"
    $da = Invoke-Api $DioceseUrl 'DELETE' 'DeleteAttachment' $null $tokens.dadmin "?circularId=$($ids.Lent)&fileId=$([int]$a2.Data)"
    $byId = Invoke-Api $DioceseUrl 'GET' 'GetCircularById' $null $tokens.dadmin "?id=$($ids.Lent)"
    $kinds = (@($byId.Data.files | ForEach-Object { $_.kind }) -join ',')
    Add-Case 'C-06' 'Circular file: a PNG refused, a PDF uploaded, published, replaced by a PDF (1 row, the old file deleted), served with its name, not removable once published; attachments: PNG and PDF 201, an Office file 400, served (image inline, PDF named), removed' `
        '400 Circular File Must Be A PDF File.; 201; 200; 201; 1 row, old file gone; 200 application/pdf Lent v2.pdf; 422 The File Of A Published Circular Can Be Replaced But Not Removed.; 201 201 400 Attachment Must Be A PDF, PNG Or JPEG File.; 200 image/png; 200 form.pdf; 200; files 2,1 hasFile True' `
        "$($f0.Status) $(Get-Messages $f0); $($f1.Status); $($u1.Status); $($f2.Status); $rows row, old file $(if (Test-Path $file1Path) { 'kept' } else { 'gone' }); $($g1.Status) $($g1.Type) $($g1.FileName); $($d1.Status) $($d1.Message); $($a1.Status) $($a2.Status) $($a3.Status) $(Get-Messages $a3); $($ga.Status) $($ga.Type); $($gb.Status) $($gb.FileName); $($da.Status); files $kinds hasFile $($byId.Data.item.hasFile)" `
        ($f0.Status -eq 400 -and (Get-Messages $f0) -eq 'Circular File Must Be A PDF File.' -and $f1.Status -eq 201 -and $u1.Status -eq 200 -and $f2.Status -eq 201 -and $rows -eq '1' -and -not (Test-Path $file1Path) -and $g1.Status -eq 200 -and $g1.Type -eq 'application/pdf' -and $g1.FileName -like '*Lent v2.pdf*' -and $d1.Status -eq 422 -and $d1.Message -eq 'The File Of A Published Circular Can Be Replaced But Not Removed.' -and $a1.Status -eq 201 -and $a2.Status -eq 201 -and $a3.Status -eq 400 -and (Get-Messages $a3) -eq 'Attachment Must Be A PDF, PNG Or JPEG File.' -and $ga.Status -eq 200 -and $ga.Type -eq 'image/png' -and $gb.Status -eq 200 -and $gb.FileName -like '*form.pdf*' -and $da.Status -eq 200 -and $kinds -eq '2,1' -and $byId.Data.item.hasFile -eq $true)
    #endregion

    #region C-07 the read-only diocese circular in the parish and the role targeting
    $pa = Invoke-Api $ParishUrl 'GET' 'GetCircularById' $null $tokens.astaff "?id=$($ids.Lent)"
    $pb = Invoke-Api $ParishUrl 'GET' 'GetCircularById' $null $tokens.bstaff "?id=$($ids.Lent)"
    $pr = Invoke-Api $ParishUrl 'GET' 'GetCircularById' $null $tokens.aadmin "?id=$($ids.Lent)"
    $pf = Invoke-Api $ParishUrl 'GET' 'GetCircularFile' $null $tokens.astaff "?circularId=$($ids.Lent)"
    $la = Get-Titles (Invoke-Api $ParishUrl 'GET' 'GetCircularList' $null $tokens.astaff '?pageNumber=1&pageSize=100&source=2')
    $hij = New-CircularBody 'Hijack' $null '2026-02-01' 1 $false @() @() $false $null; $hij.id = $ids.Lent
    $pu = Invoke-Api $ParishUrl 'PUT' 'UpdateCircular' $hij $tokens.aadmin
    $pup = Invoke-Upload $ParishUrl 'UploadAttachment' $ids.Lent $png 'c.png' $tokens.aadmin
    Add-Case 'C-07' 'Targeting: the diocese circular for parish A and role 7 is read only for parish-A staff (by id, its file, the diocese source of the list), 404 for parish-B staff and for a parish-A user of role 1; the Parish portal cannot update it or upload to it' `
        '200 isDiocese True isEditable False; 200 file; listed; 404; 404; 404; 404' `
        "$($pa.Status) isDiocese $($pa.Data.item.isDiocese) isEditable $($pa.Data.item.isEditable); $($pf.Status) file; $(if ($la -contains "$tag Lenten Decree") { 'listed' } else { 'not listed' }); $($pb.Status); $($pr.Status); $($pu.Status); $($pup.Status)" `
        ($pa.Status -eq 200 -and $pa.Data.item.isDiocese -eq $true -and $pa.Data.item.isEditable -eq $false -and $pf.Status -eq 200 -and ($la -contains "$tag Lenten Decree") -and $pb.Status -eq 404 -and $pr.Status -eq 404 -and $pu.Status -eq 404 -and $pup.Status -eq 404)
    #endregion

    #region C-08 withdraw and republish
    $w1 = Invoke-Api $DioceseUrl 'PUT' 'SetCircularStatus' @{ id = $ids.Lent; status = 3 } $tokens.dadmin
    $wv = Invoke-Api $ParishUrl 'GET' 'GetCircularById' $null $tokens.astaff "?id=$($ids.Lent)"
    $w2 = Invoke-Api $DioceseUrl 'PUT' 'SetCircularStatus' @{ id = $ids.Lent; status = 3 } $tokens.dadmin
    $w3 = Invoke-Api $DioceseUrl 'PUT' 'SetCircularStatus' @{ id = $ids.Lent; status = 2 } $tokens.dreader
    $w4 = Invoke-Api $DioceseUrl 'PUT' 'SetCircularStatus' @{ id = $ids.Lent; status = 2 } $tokens.dadmin
    $w5 = Invoke-Api $DioceseUrl 'PUT' 'SetCircularStatus' @{ id = $ids.Second; status = 3 } $tokens.dadmin
    Add-Case 'C-08' 'Withdraw: 200, still visible to parish-A staff with status 3; withdraw again 422; a Read Only user 403; republish 200; a Draft cannot be withdrawn 422' `
        '200 Updated Successfully.; 200 status 3; 422 Only A Published Circular Can Be Withdrawn And Only A Withdrawn Circular Can Be Republished.; 403; 200; 422' `
        "$($w1.Status) $($w1.Message); $($wv.Status) status $($wv.Data.item.status); $($w2.Status) $($w2.Message); $($w3.Status); $($w4.Status); $($w5.Status)" `
        ($w1.Status -eq 200 -and $w1.Message -eq 'Updated Successfully.' -and $wv.Status -eq 200 -and $wv.Data.item.status -eq 3 -and $w2.Status -eq 422 -and $w2.Message -eq 'Only A Published Circular Can Be Withdrawn And Only A Withdrawn Circular Can Be Republished.' -and $w3.Status -eq 403 -and $w4.Status -eq 200 -and $w5.Status -eq 422)
    #endregion

    #region C-09 supersede and the cycle
    $s1 = Invoke-Upload $DioceseUrl 'UploadCircularFile' $ids.Second $pdf 'Second.pdf' $tokens.dadmin
    $sup = New-CircularBody "$tag Second Edited" $null '2026-03-01' 2 $true @() @() $false $null; $sup.id = $ids.Second; $sup.supersedesId = $ids.Lent
    $s2 = Invoke-Api $DioceseUrl 'PUT' 'UpdateCircular' $sup $tokens.dadmin
    $old = Invoke-Api $DioceseUrl 'GET' 'GetCircularById' $null $tokens.dadmin "?id=$($ids.Lent)"
    $new = Invoke-Api $DioceseUrl 'GET' 'GetCircularById' $null $tokens.dadmin "?id=$($ids.Second)"
    $cyc = New-CircularBody "$tag Lenten Decree" $null '2026-02-01' 2 $false @($ids.A) @(7) $false $null; $cyc.id = $ids.Lent; $cyc.supersedesId = $ids.Second
    $s3 = Invoke-Api $DioceseUrl 'PUT' 'UpdateCircular' $cyc $tokens.dadmin
    $opts = Invoke-Api $DioceseUrl 'GET' 'GetSupersedeOptions' $null $tokens.dadmin '?search=2026'
    $optNumbers = (@($opts.Data | ForEach-Object { $_.circularNumber }) | Sort-Object) -join ','
    $listRow = @(Get-Rows (Invoke-Api $DioceseUrl 'GET' 'GetCircularList' $null $tokens.dadmin '?pageNumber=1&pageSize=100&sortBy=number&sortDescending=false') | Where-Object { $_.id -eq $ids.Lent })[0]
    Add-Case 'C-09' 'Supersede: 2026/002 supersedes 2026/001 (Superseded, linked both ways); 2026/001 superseding 2026/002 is a cycle 422; the options for a new circular hold 2026/002 only' `
        '201 200; isSuperseded True by 2026/002; supersedes 2026/001; 422 The Selected Circular Cannot Be Superseded By This Circular.; options 2026/002; list superseded True' `
        "$($s1.Status) $($s2.Status); isSuperseded $($old.Data.item.isSuperseded) by $($old.Data.item.supersededByNumber); supersedes $($new.Data.item.supersedesNumber); $($s3.Status) $($s3.Message); options $optNumbers; list superseded $($listRow.isSuperseded)" `
        ($s1.Status -eq 201 -and $s2.Status -eq 200 -and $old.Data.item.isSuperseded -eq $true -and $old.Data.item.supersededByNumber -eq '2026/002' -and $old.Data.item.supersededById -eq $ids.Second -and $new.Data.item.supersedesNumber -eq '2026/001' -and $s3.Status -eq 422 -and $s3.Message -eq 'The Selected Circular Cannot Be Superseded By This Circular.' -and $optNumbers -eq '2026/002' -and $listRow.isSuperseded -eq $true)
    #endregion

    #region C-10 a token of the other portal
    $x1 = Invoke-Api $DioceseUrl 'GET' 'GetCircularList' $null $tokens.aadmin '?pageNumber=1&pageSize=10'
    $x2 = Invoke-Api $DioceseUrl 'POST' 'SaveCircular' (New-CircularBody "$tag Cross Portal" $null '2026-03-01' 1 $true @() @() $false $null) $tokens.aadmin
    $x3 = Invoke-Api $ParishUrl 'GET' 'GetCircularList' $null $tokens.dadmin '?pageNumber=1&pageSize=10'
    $x4 = Invoke-Api $ParishUrl 'POST' 'AcknowledgeCircular' @{ id = $ids.Lent } $tokens.dadmin
    $cross = Get-Scalar "SELECT COUNT(*) FROM dbo.Circular WHERE Title = N'$tag Cross Portal'"
    Add-Case 'C-10' 'A token of the other portal: a Parish token (role 1, which also holds Read/Write on Diocese Circulars 62 here) on the Diocese API, and a Diocese token on the Parish API (list, acknowledge), are refused' `
        '403 x4, nothing saved' "$($x1.Status), $($x2.Status), $($x3.Status), $($x4.Status), $cross saved" ($x1.Status -eq 403 -and $x2.Status -eq 403 -and $x3.Status -eq 403 -and $x4.Status -eq 403 -and $cross -eq '0')
    #endregion

    #region C-11 acknowledge once, refusals, and the acknowledgment status of the parish list
    $k0 = Invoke-Api $DioceseUrl 'POST' 'SaveCircular' (New-CircularBody "$tag Collection Notice" $null '2026-11-01' 1 $true @() @() $true '2099-12-31') $tokens.dadmin
    $ids.Notice = [int]$k0.Data
    $null = Invoke-Upload $DioceseUrl 'UploadCircularFile' $ids.Notice $pdf 'Notice.pdf' $tokens.dadmin
    $kp = New-CircularBody "$tag Collection Notice" $null '2026-11-01' 2 $true @() @() $true '2099-12-31'; $kp.id = $ids.Notice
    $null = Invoke-Api $DioceseUrl 'PUT' 'UpdateCircular' $kp $tokens.dadmin
    $pendingB = Get-Titles (Invoke-Api $ParishUrl 'GET' 'GetCircularList' $null $tokens.bstaff '?pageNumber=1&pageSize=100&pendingAcknowledgment=true')
    $k1 = Invoke-Api $ParishUrl 'POST' 'AcknowledgeCircular' @{ id = $ids.Notice } $tokens.aadmin
    $k2 = Invoke-Api $ParishUrl 'POST' 'AcknowledgeCircular' @{ id = $ids.Notice } $tokens.aadmin
    $k3 = Invoke-Api $ParishUrl 'POST' 'AcknowledgeCircular' @{ id = $ids.Notice } $tokens.bstaff
    $k4 = Invoke-Api $ParishUrl 'POST' 'AcknowledgeCircular' @{ id = $ids.ParishLetter } $tokens.aadmin
    $k5 = Invoke-Api $ParishUrl 'POST' 'AcknowledgeCircular' @{ id = $ids.Second } $tokens.aadmin
    $viewA = Invoke-Api $ParishUrl 'GET' 'GetCircularById' $null $tokens.astaff "?id=$($ids.Notice)"
    $rowA = @(Get-Rows (Invoke-Api $ParishUrl 'GET' 'GetCircularList' $null $tokens.astaff '?pageNumber=1&pageSize=100') | Where-Object { $_.id -eq $ids.Notice })[0]
    $rowB = @(Get-Rows (Invoke-Api $ParishUrl 'GET' 'GetCircularList' $null $tokens.bstaff '?pageNumber=1&pageSize=100') | Where-Object { $_.id -eq $ids.Notice })[0]
    $rowS = @(Get-Rows (Invoke-Api $ParishUrl 'GET' 'GetCircularList' $null $tokens.bstaff '?pageNumber=1&pageSize=100') | Where-Object { $_.id -eq $ids.Second })[0]
    $pendingA = Get-Titles (Invoke-Api $ParishUrl 'GET' 'GetCircularList' $null $tokens.astaff '?pageNumber=1&pageSize=100&pendingAcknowledgment=true')
    Add-Case 'C-11' 'Acknowledge: parish B lists the notice as pending; parish A Admin 200, again 409; a Read Only user 403; a parish circular and a circular without acknowledgment 422; the view shows when and who; the list rows: A Acknowledged (1) with the instant, B Pending (2), not required 0; A no longer pending' `
        "pending in B; 200 Acknowledged Successfully.; 409 This Circular Is Already Acknowledged.; 403; 422 This Circular Cannot Be Acknowledged.; 422; by E2E ParishAAdmin; A 1 at set; B 2; not required 0; A pending none" `
        "$(if ($pendingB -contains "$tag Collection Notice") { 'pending in B' } else { 'not pending in B' }); $($k1.Status) $($k1.Message); $($k2.Status) $($k2.Message); $($k3.Status); $($k4.Status) $($k4.Message); $($k5.Status); by $($viewA.Data.acknowledgment.acknowledgedByName); A $($rowA.acknowledgmentStatus) at $(if ($rowA.acknowledgedAt) { 'set' } else { 'empty' }); B $($rowB.acknowledgmentStatus); not required $($rowS.acknowledgmentStatus); A pending $(if ($pendingA -contains "$tag Collection Notice") { 'listed' } else { 'none' })" `
        (($pendingB -contains "$tag Collection Notice") -and $k1.Status -eq 200 -and $k1.Message -eq 'Acknowledged Successfully.' -and $k2.Status -eq 409 -and $k2.Message -eq 'This Circular Is Already Acknowledged.' -and $k3.Status -eq 403 -and $k4.Status -eq 422 -and $k4.Message -eq 'This Circular Cannot Be Acknowledged.' -and $k5.Status -eq 422 -and $viewA.Data.acknowledgment.acknowledgedByName -eq 'E2E ParishAAdmin' -and $rowA.acknowledgmentStatus -eq 1 -and $rowA.acknowledgedAt -and $rowB.acknowledgmentStatus -eq 2 -and $rowS.acknowledgmentStatus -eq 0 -and -not ($pendingA -contains "$tag Collection Notice"))
    #endregion

    #region C-12 the report: counts, overdue, late
    $q0 = Invoke-Api $DioceseUrl 'POST' 'SaveCircular' (New-CircularBody "$tag Overdue Decree" $null '2026-01-01' 1 $false @($ids.A, $ids.B) @() $true '2026-01-10') $tokens.dadmin
    $ids.Overdue = [int]$q0.Data
    $null = Invoke-Upload $DioceseUrl 'UploadCircularFile' $ids.Overdue $pdf 'Overdue.pdf' $tokens.dadmin
    $qp = New-CircularBody "$tag Overdue Decree" $null '2026-01-01' 2 $false @($ids.A, $ids.B) @() $true '2026-01-10'; $qp.id = $ids.Overdue
    $null = Invoke-Api $DioceseUrl 'PUT' 'UpdateCircular' $qp $tokens.dadmin
    $rowBo = @(Get-Rows (Invoke-Api $ParishUrl 'GET' 'GetCircularList' $null $tokens.bstaff '?pageNumber=1&pageSize=100') | Where-Object { $_.id -eq $ids.Overdue })[0]
    $q1 = Invoke-Api $ParishUrl 'POST' 'AcknowledgeCircular' @{ id = $ids.Overdue } $tokens.aadmin
    $rep = Invoke-Api $DioceseUrl 'GET' 'GetAcknowledgmentReport' $null $tokens.dadmin "?circularId=$($ids.Overdue)&pageNumber=1&pageSize=10"
    $sum = $rep.Data.summary
    $rowRA = @($rep.Data.page.items | Where-Object { $_.parishId -eq $ids.A })[0]
    $over = Invoke-Api $DioceseUrl 'GET' 'GetAcknowledgmentReport' $null $tokens.dadmin "?circularId=$($ids.Overdue)&status=3&pageNumber=1&pageSize=10&sortBy=acknowledgedAt"
    $rep2 = Invoke-Api $DioceseUrl 'GET' 'GetAcknowledgmentReport' $null $tokens.dadmin "?circularId=$($ids.Notice)&pageNumber=1&pageSize=10&search=E2E%20Circular%20Parish"
    $rep3 = Invoke-Api $DioceseUrl 'GET' 'GetAcknowledgmentReport' $null $tokens.dreader "?circularId=$($ids.Overdue)&pageNumber=1&pageSize=10"
    $rep4 = Invoke-Api $DioceseUrl 'GET' 'GetAcknowledgmentReport' $null $tokens.dadmin "?circularId=$($ids.Second)&pageNumber=1&pageSize=10"
    $det = Invoke-Api $DioceseUrl 'GET' 'GetCircularById' $null $tokens.dadmin "?id=$($ids.Overdue)"
    $dl = @(Get-Rows (Invoke-Api $DioceseUrl 'GET' 'GetCircularList' $null $tokens.dadmin '?pageNumber=1&pageSize=100') | Where-Object { $_.id -eq $ids.Overdue })[0]
    $s2 = $rep2.Data.summary
    Add-Case 'C-12' 'Report: B Overdue (3) in its list before; A acknowledges after the due date; the report of parishes A and B: total 2, 1 acknowledged, 0 pending, 1 overdue, A late; the overdue filter lists B; the notice for all parishes: 2, 1, 1, 0; a Read Only user 403; a circular without acknowledgment 404; the detail summary and the list counts 1 / 2' `
        "B 3; 200; 200 2 1 0 1; A late True by E2E ParishAAdmin; overdue B; 2 1 1 0; 403; 404; detail 2 1 0 1; list 1 / 2" `
        "B $($rowBo.acknowledgmentStatus); $($q1.Status); $($rep.Status) $($sum.total) $($sum.acknowledged) $($sum.pending) $($sum.overdue); A late $($rowRA.isLate) by $($rowRA.acknowledgedByName); overdue $(if (@($over.Data.page.items).Count -eq 1 -and $over.Data.page.items[0].parishId -eq $ids.B) { 'B' } else { "$(@($over.Data.page.items).Count) rows" }); $($s2.total) $($s2.acknowledged) $($s2.pending) $($s2.overdue); $($rep3.Status); $($rep4.Status); detail $($det.Data.acknowledgment.total) $($det.Data.acknowledgment.acknowledged) $($det.Data.acknowledgment.pending) $($det.Data.acknowledgment.overdue); list $($dl.acknowledgedCount) / $($dl.targetCount)" `
        ($rowBo.acknowledgmentStatus -eq 3 -and $q1.Status -eq 200 -and $rep.Status -eq 200 -and $sum.total -eq 2 -and $sum.acknowledged -eq 1 -and $sum.pending -eq 0 -and $sum.overdue -eq 1 -and $rowRA.isLate -eq $true -and $rowRA.acknowledgedByName -eq 'E2E ParishAAdmin' -and @($over.Data.page.items).Count -eq 1 -and $over.Data.page.items[0].parishId -eq $ids.B -and $over.Data.page.totalCount -eq 1 -and $s2.total -eq 2 -and $s2.acknowledged -eq 1 -and $s2.pending -eq 1 -and $s2.overdue -eq 0 -and $rep3.Status -eq 403 -and $rep4.Status -eq 404 -and $det.Data.acknowledgment.total -eq 2 -and $det.Data.acknowledgment.overdue -eq 1 -and $dl.acknowledgedCount -eq 1 -and $dl.targetCount -eq 2)
    #endregion

    #region C-15 the superseding circular only for a caller who may open it (script 167)
    $h0 = Invoke-Api $DioceseUrl 'POST' 'SaveCircular' (New-CircularBody "$tag Old For All" $null '2026-05-01' 1 $true @() @() $false $null) $tokens.dadmin
    $ids.OldAll = [int]$h0.Data
    $null = Invoke-Upload $DioceseUrl 'UploadCircularFile' $ids.OldAll $pdf 'Old.pdf' $tokens.dadmin
    $hp = New-CircularBody "$tag Old For All" $null '2026-05-01' 2 $true @() @() $false $null; $hp.id = $ids.OldAll
    $h1 = Invoke-Api $DioceseUrl 'PUT' 'UpdateCircular' $hp $tokens.dadmin
    $hn = New-CircularBody "$tag New For B" $null '2026-05-02' 1 $false @($ids.B) @() $false $null; $hn.supersedesId = $ids.OldAll
    $h2 = Invoke-Api $DioceseUrl 'POST' 'SaveCircular' $hn $tokens.dadmin
    $ids.NewB = [int]$h2.Data
    $null = Invoke-Upload $DioceseUrl 'UploadCircularFile' $ids.NewB $pdf 'New.pdf' $tokens.dadmin
    $hn.status = 2; $hn.id = $ids.NewB
    $h3 = Invoke-Api $DioceseUrl 'PUT' 'UpdateCircular' $hn $tokens.dadmin
    $va = Invoke-Api $ParishUrl 'GET' 'GetCircularById' $null $tokens.astaff "?id=$($ids.OldAll)"
    $vb = Invoke-Api $ParishUrl 'GET' 'GetCircularById' $null $tokens.bstaff "?id=$($ids.OldAll)"
    $vd = Invoke-Api $DioceseUrl 'GET' 'GetCircularById' $null $tokens.dadmin "?id=$($ids.OldAll)"
    $vna = Invoke-Api $ParishUrl 'GET' 'GetCircularById' $null $tokens.astaff "?id=$($ids.NewB)"
    $hla = @(Get-Rows (Invoke-Api $ParishUrl 'GET' 'GetCircularList' $null $tokens.aadmin '?pageNumber=1&pageSize=100&source=2') | Where-Object { $_.id -eq $ids.OldAll })[0]
    $hlb = @(Get-Rows (Invoke-Api $ParishUrl 'GET' 'GetCircularList' $null $tokens.bstaff '?pageNumber=1&pageSize=100&source=2') | Where-Object { $_.id -eq $ids.OldAll })[0]
    Add-Case 'C-15' 'Superseded-by: a circular for parish B supersedes one for all parishes; parish A (staff by id, Admin in the list) is not told of it (it cannot open it, 404); parish B and the Diocese manager are' `
        '200 201 200; A isSuperseded False by none; B isSuperseded True by New; Diocese True; A opens New 404; list A False, B True' `
        "$($h1.Status) $($h2.Status) $($h3.Status); A isSuperseded $($va.Data.item.isSuperseded) by $(if ($va.Data.item.supersededById) { $va.Data.item.supersededById } else { 'none' }); B isSuperseded $($vb.Data.item.isSuperseded) by $(if ($vb.Data.item.supersededById -eq $ids.NewB) { 'New' } else { $vb.Data.item.supersededById }); Diocese $($vd.Data.item.isSuperseded); A opens New $($vna.Status); list A $($hla.isSuperseded), B $($hlb.isSuperseded)" `
        ($h1.Status -eq 200 -and $h2.Status -eq 201 -and $h3.Status -eq 200 -and $va.Status -eq 200 -and $va.Data.item.isSuperseded -eq $false -and $null -eq $va.Data.item.supersededById -and $null -eq $va.Data.item.supersededByNumber -and $vb.Data.item.isSuperseded -eq $true -and $vb.Data.item.supersededById -eq $ids.NewB -and $vd.Data.item.isSuperseded -eq $true -and $vna.Status -eq 404 -and $hla.isSuperseded -eq $false -and $hlb.isSuperseded -eq $true)
    #endregion

    #region C-16 a sub-parish sees an all-parish circular but does not acknowledge it (script 167)
    $sv = Invoke-Api $ParishUrl 'GET' 'GetCircularById' $null $tokens.sadmin "?id=$($ids.Notice)"
    $sk = Invoke-Api $ParishUrl 'POST' 'AcknowledgeCircular' @{ id = $ids.Notice } $tokens.sadmin
    $srow = @(Get-Rows (Invoke-Api $ParishUrl 'GET' 'GetCircularList' $null $tokens.sadmin '?pageNumber=1&pageSize=100') | Where-Object { $_.id -eq $ids.Notice })[0]
    $spending = Invoke-Api $ParishUrl 'GET' 'GetCircularList' $null $tokens.sadmin '?pageNumber=1&pageSize=100&pendingAcknowledgment=true'
    $srows = Get-Scalar "SELECT COUNT(*) FROM dbo.CircularAcknowledgment WHERE ParishId = $($ids.S)"
    $srep = Invoke-Api $DioceseUrl 'GET' 'GetAcknowledgmentReport' $null $tokens.dadmin "?circularId=$($ids.Notice)&pageNumber=1&pageSize=10"
    Add-Case 'C-16' 'Sub-parish: the all-parish notice is visible (200) without an acknowledgment to give (not required, none); Acknowledge 422; its list row status 0; Pending Acknowledgment empty; nothing stored; the report still counts the 2 main parishes' `
        '200 required False ack none; 422 This Circular Cannot Be Acknowledged.; row 0 at empty; pending 0; 0 rows; report total 2' `
        "$($sv.Status) required $($sv.Data.item.isAcknowledgmentRequired) ack $(if ($sv.Data.acknowledgment) { 'set' } else { 'none' }); $($sk.Status) $($sk.Message); row $($srow.acknowledgmentStatus) at $(if ($srow.acknowledgedAt) { 'set' } else { 'empty' }); pending $($spending.Data.totalCount); $srows rows; report total $($srep.Data.summary.total)" `
        ($sv.Status -eq 200 -and $sv.Data.item.isAcknowledgmentRequired -eq $false -and $null -eq $sv.Data.acknowledgment -and $sk.Status -eq 422 -and $sk.Message -eq 'This Circular Cannot Be Acknowledged.' -and $srow -and $srow.acknowledgmentStatus -eq 0 -and -not $srow.acknowledgedAt -and $spending.Status -eq 200 -and $spending.Data.totalCount -eq 0 -and $srows -eq '0' -and $srep.Data.summary.total -eq 2)
    #endregion

    #region C-13 Data Acquisition: Circular Issuer (node 9) and Circular Category (node 10)
    $i0 = Invoke-Api $DioceseUrl 'GET' 'GetSupportData' $null $tokens.dadmin '?supportDataId=9&pageNumber=1&pageSize=100' 'SupportData'
    $i1 = Invoke-Api $DioceseUrl 'POST' 'SaveSupportData' @{ supportDataId = 9; name = "$tag Chancery" } $tokens.dadmin '' 'SupportData'
    $i2 = Invoke-Api $DioceseUrl 'POST' 'SaveSupportData' @{ supportDataId = 9; name = 'Bishop' } $tokens.dadmin '' 'SupportData'
    $c0 = Invoke-Api $DioceseUrl 'GET' 'GetSupportData' $null $tokens.dadmin '?supportDataId=10&pageNumber=1&pageSize=100' 'SupportData'
    $c1 = Invoke-Api $DioceseUrl 'POST' 'SaveSupportData' @{ supportDataId = 10; name = "$tag Youth" } $tokens.dadmin '' 'SupportData'
    $own = New-CircularBody "$tag Own Lists" $null '2026-06-01' 1 $true @() @() $false $null; $own.issuedById = [int]$i1.Data; $own.categoryId = [int]$c1.Data
    $c2 = Invoke-Api $DioceseUrl 'POST' 'SaveCircular' $own $tokens.dadmin
    $c3 = Invoke-Api $DioceseUrl 'DELETE' 'DeleteSupportData' $null $tokens.dadmin "?supportDataId=9&id=$([int]$i1.Data)" 'SupportData'
    $c4 = Invoke-Api $DioceseUrl 'DELETE' 'DeleteSupportData' $null $tokens.dadmin "?supportDataId=10&id=$([int]$c1.Data)" 'SupportData'
    $c5 = Invoke-Api $DioceseUrl 'DELETE' 'DeleteSupportData' $null $tokens.dadmin "?supportDataId=10&id=$($script:category)" 'SupportData'
    Add-Case 'C-13' 'Data Acquisition: issuers 5 system and categories 7 system; add 201 each; a system name 409; a circular uses both; delete in use 409 each; delete a system category 403' `
        '200 5; 201; 409 A Circular Issuer With This Name Already Exists.; 200 7; 201; 201; 409 This Issuer Is Used By A Circular And Cannot Be Deleted.; 409 This Category Is Used By A Circular And Cannot Be Deleted.; 403 A System Category Is Read Only And Cannot Be Renamed Or Deleted.' `
        "$($i0.Status) $(@($i0.Data.items | Where-Object { $_.isSystem }).Count); $($i1.Status); $($i2.Status) $($i2.Message); $($c0.Status) $(@($c0.Data.items | Where-Object { $_.isSystem }).Count); $($c1.Status); $($c2.Status); $($c3.Status) $($c3.Message); $($c4.Status) $($c4.Message); $($c5.Status) $($c5.Message)" `
        ($i0.Status -eq 200 -and @($i0.Data.items | Where-Object { $_.isSystem }).Count -ge 5 -and $i1.Status -eq 201 -and $i2.Status -eq 409 -and $i2.Message -eq 'A Circular Issuer With This Name Already Exists.' -and $c0.Status -eq 200 -and @($c0.Data.items | Where-Object { $_.isSystem }).Count -ge 7 -and $c1.Status -eq 201 -and $c2.Status -eq 201 -and $c3.Status -eq 409 -and $c3.Message -eq 'This Issuer Is Used By A Circular And Cannot Be Deleted.' -and $c4.Status -eq 409 -and $c4.Message -eq 'This Category Is Used By A Circular And Cannot Be Deleted.' -and $c5.Status -eq 403 -and $c5.Message -eq 'A System Category Is Read Only And Cannot Be Renamed Or Deleted.')
    #endregion

    #region C-14 delete
    $e1 = Invoke-Api $ParishUrl 'DELETE' 'DeleteCircular' $null $tokens.aadmin "?id=$($ids.Notice)"
    $e2 = Invoke-Api $DioceseUrl 'DELETE' 'DeleteCircular' $null $tokens.dadmin "?id=$($ids.Notice)"
    $e3 = Invoke-Api $ParishUrl 'GET' 'GetCircularById' $null $tokens.bstaff "?id=$($ids.Notice)"
    Add-Case 'C-14' 'Delete: the Parish portal cannot delete a diocese circular (404); the Diocese portal 200; it leaves the parish' '404; 200 Deleted Successfully.; 404' "$($e1.Status); $($e2.Status) $($e2.Message); $($e3.Status)" ($e1.Status -eq 404 -and $e2.Status -eq 200 -and $e2.Message -eq 'Deleted Successfully.' -and $e3.Status -eq 404)
    #endregion
}
finally
{
    #region Cleanup
    if ($ids.D)
    {
        $stored = @(Invoke-Sql "SELECT f.StoredName FROM dbo.CircularFile AS f INNER JOIN dbo.Circular AS c ON c.Id = f.CircularId WHERE c.DioceseId = $($ids.D)" | Where-Object { $_ -and $_.Trim() } | ForEach-Object { $_.Trim() })
        foreach ($s in $stored) { $path = Join-Path $circularsFolder $s; if (Test-Path $path) { Remove-Item $path -Force } }
        $cleanup = @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @D int = $($ids.D);
IF EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = @D AND Code <> N'$tag') THROW 50001, 'Guard: the diocese is not the e2e diocese; nothing was removed.', 1;
DELETE a FROM dbo.CircularAcknowledgment AS a INNER JOIN dbo.Circular AS c ON c.Id = a.CircularId WHERE c.DioceseId = @D;
DELETE f FROM dbo.CircularFile AS f INNER JOIN dbo.Circular AS c ON c.Id = f.CircularId WHERE c.DioceseId = @D;
DELETE r FROM dbo.CircularRole AS r INNER JOIN dbo.Circular AS c ON c.Id = r.CircularId WHERE c.DioceseId = @D;
DELETE p FROM dbo.CircularParish AS p INNER JOIN dbo.Circular AS c ON c.Id = p.CircularId WHERE c.DioceseId = @D;
UPDATE dbo.Circular SET SupersedesId = NULL WHERE DioceseId = @D;
DELETE FROM dbo.Circular WHERE DioceseId = @D;
DELETE FROM dbo.CircularIssuer WHERE DioceseId = @D;
DELETE FROM dbo.CircularCategory WHERE DioceseId = @D;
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
     + (SELECT COUNT(*) FROM dbo.Circular WHERE Title LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.CircularIssuer WHERE Name LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.CircularCategory WHERE Name LIKE N'$tag%') AS varchar(12));
"@
        $left = Get-Scalar $cleanup
        $filesLeft = @($stored | Where-Object { Test-Path (Join-Path $circularsFolder $_) }).Count
        Add-Case 'C-99' 'Cleanup: the e2e diocese, parishes, accounts, rights, circulars, acknowledgments, issuers, categories and the stored files' '0 rows, 0 files left' "$left rows, $filesLeft files left" ($left -eq '0' -and $filesLeft -eq 0)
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
