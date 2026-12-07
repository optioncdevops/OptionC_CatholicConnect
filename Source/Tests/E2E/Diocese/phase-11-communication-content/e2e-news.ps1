# End-to-end checks of News (Diocese phase 11 / Parish phase 15 step A; .claude/phases/Diocese/phase-11-communication-content/API-CONTRACT.md) against a running Diocese API
# and a running Parish API and the database that scripts 158 and 159 were applied to.
# Usage (start both APIs first; direct: http://localhost:5083 and http://localhost:5084, through the gateway: http://localhost:5080/diocese and http://localhost:5080/parish):
#   dotnet run --project Source\Backend\src\Services\Diocese\CatholicConnect.Diocese.API --launch-profile http
#   dotnet run --project Source\Backend\src\Services\Parish\CatholicConnect.Parish.API --launch-profile http
#   powershell -File e2e-news.ps1 [-DioceseUrl http://localhost:5083] [-ParishUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Diocese API project (ConnectionStrings:ConnString), or, when they hold none, from its appsettings.Development.json;
# nothing secret is printed or written. The script creates a fictional diocese with two parishes (A and B), accounts (e-mails ending @e2e.catholicconnect.local, random
# passwords generated here) and their rights on the News features (Diocese 59, Parish 114) and on Data Acquisition (36), runs every case through the real APIs, and removes
# everything it created (rows and stored files) in the finally block. No existing row is changed.
# The targeting case: a diocese item aimed at parish A and role 7 (Staff) is seen by a parish-A user of role 7, and not by a parish-B user of role 7 nor by a parish-A user of
# role 1 (Admin) who holds Read/Write on News.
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
$newsFolder = Join-Path ([string]$settings.ApplicationFilePath.Doc_BasePath) 'News'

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
    $parsed = $null
    if ($type -like '*json*' -and $bytes.Length -gt 0) { try { $parsed = [Text.Encoding]::UTF8.GetString($bytes) | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = [int]$response.StatusCode; Type = $type; Bytes = $bytes; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }); Errors = $(if ($parsed) { @($parsed.errors) } else { @() }) }
}

function Invoke-Api([string]$base, [string]$method, [string]$action, $body, [string]$token, [string]$query = '', [string]$controller = 'News')
{
    $content = $null
    if ($null -ne $body) { $content = New-Object System.Net.Http.StringContent(($body | ConvertTo-Json -Compress -Depth 8), [Text.Encoding]::UTF8, 'application/json') }
    return Send-Request $method "$base/api/v1/$controller/$action$query" $content $token
}

function Invoke-Upload([string]$base, [string]$action, [hashtable]$fields, [byte[]]$file, [string]$fileName, [string]$token)
{
    $form = New-Object System.Net.Http.MultipartFormDataContent
    foreach ($key in $fields.Keys) { $form.Add((New-Object System.Net.Http.StringContent([string]$fields[$key])), $key) }
    $part = New-Object System.Net.Http.ByteArrayContent(, $file)
    $part.Headers.ContentType = New-Object System.Net.Http.Headers.MediaTypeHeaderValue('application/octet-stream')
    $form.Add($part, 'file', $fileName)
    return Send-Request 'POST' "$base/api/v1/News/$action" $form $token
}

function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}

function Get-Titles($answer) { if ($answer.Status -ne 200) { return @("HTTP $($answer.Status)") }; return @($answer.Data.items | ForEach-Object { $_.title }) }

function New-NewsBody([string]$title, [int]$type, [bool]$allParishes, [int[]]$parishes, [int[]]$roles, [int]$status, [int]$categoryId = 1)
{
    return @{ categoryId = $categoryId; newsType = $type; title = $title; newsDate = '2026-11-23'; newsTime = '09:30'; author = 'E2E Author'; shortDescription = 'Short text';
              description = '<p>Body <b>bold</b></p><script>alert(1)</script>'; videoUrl = 'https://video.example/1'; sourceUrl = $null; status = $status;
              publishAt = (Get-Date).ToUniversalTime().AddHours(-1).ToString('yyyy-MM-ddTHH:mm:ssZ'); expiresAt = $null; isFeatured = $false; allParishes = $allParishes;
              parishIds = @($parishes); roleIds = @($roles); tags = @('E2E', 'News') }
}

$png = [byte[]](0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A) + [byte[]](1..40)
$pdf = [Text.Encoding]::ASCII.GetBytes("%PDF-1.4`n% e2e`n")
#endregion

$tag = "e2en$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$pass = New-Password
$who = @('dadmin', 'dreader', 'aadmin', 'astaff', 'bstaff', 'amember')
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
VALUES (N'$tag', N'E2E News Diocese $tag', '1900-01-01', '1900-01-01', N'1 Cathedral Way', N'Testopolis', @StateId, N'10000', 1, N'$tag.diocese$domain', N'5550000000');
DECLARE @D int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@D, N'$tag-A', N'E2E News Parish A $tag', N'Saint A', '1960-01-01', '1965-06-01', N'1 A Street', N'Testville', @StateId, N'12345', 1, N'5551234567', N'$tag.a$domain');
DECLARE @A int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@D, N'$tag-B', N'E2E News Parish B $tag', N'Saint B', '1960-01-01', '1965-06-01', N'1 B Street', N'Testville', @StateId, N'12345', 1, N'5551234568', N'$tag.b$domain');
DECLARE @B int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@D, NULL, N'$($mail.dadmin)',  @p, N'E2E', N'DioceseAdmin', 1, 1, 0, 1, 0),
 (@D, NULL, N'$($mail.dreader)', @p, N'E2E', N'DioceseReader', 7, 1, 0, 1, 0),
 (@D, @A,   N'$($mail.aadmin)',  @p, N'E2E', N'ParishAAdmin', 1, 1, 0, 0, 1),
 (@D, @A,   N'$($mail.astaff)',  @p, N'E2E', N'ParishAStaff', 7, 1, 0, 0, 1),
 (@D, @B,   N'$($mail.bstaff)',  @p, N'E2E', N'ParishBStaff', 7, 1, 0, 0, 1),
 (@D, @A,   N'$($mail.amember)', @p, N'E2E', N'ParishAMember', 10, 1, 0, 0, 1);
INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight) VALUES (@D, 1, 59, 1), (@D, 7, 59, 2), (@D, 1, 36, 1);
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@A, 1, 114, 1), (@A, 7, 114, 2), (@B, 7, 114, 2), (@A, 10, 114, 0);
SELECT CONCAT(@D, '|', @A, '|', @B);
"@
    $parts = (Get-Scalar $setup).Split('|')
    $ids.D = [int]$parts[0]; $ids.A = [int]$parts[1]; $ids.B = [int]$parts[2]

    $signIns = @()
    foreach ($w in $who)
    {
        $base = if ($w -like 'd*') { $DioceseUrl } else { $ParishUrl }
        $s = Invoke-Api $base 'POST' 'SignIn' @{ email = $mail[$w]; password = $pass } '' '' 'Authentication'
        $tokens[$w] = [string]$s.Data.token
        $signIns += "$w $($s.Status)"
    }
    $allIn = @($tokens.Values | Where-Object { $_ }).Count -eq $who.Count
    Add-Case 'N-01' 'Setup: two Diocese portal accounts (Admin RW, Staff RO) and four Parish portal accounts (A Admin RW, A Staff RO, B Staff RO, A Member no right) sign in' '6 tokens' ($signIns -join ', ') $allIn
    if (-not $allIn) { throw 'Cannot continue without the tokens.' }
    #endregion

    #region N-02 rights
    $r1 = Invoke-Api $DioceseUrl 'GET' 'GetNewsList' $null ''
    $r2 = Invoke-Api $ParishUrl 'GET' 'GetNewsList' $null ''
    $r3 = Invoke-Api $ParishUrl 'GET' 'GetNewsList' $null $tokens.amember
    $r4 = Invoke-Api $DioceseUrl 'POST' 'SaveNews' (New-NewsBody "$tag RO" 2 $true @() @() 2) $tokens.dreader
    $r5 = Invoke-Api $ParishUrl 'DELETE' 'DeleteNews' $null $tokens.astaff '?id=1'
    Add-Case 'N-02' 'Rights: no token (Diocese, Parish); a role without the News right; a Read Only user saving or deleting' '401, 401, 403, 403, 403' "$($r1.Status), $($r2.Status), $($r3.Status), $($r4.Status), $($r5.Status)" ($r1.Status -eq 401 -and $r2.Status -eq 401 -and $r3.Status -eq 403 -and $r4.Status -eq 403 -and $r5.Status -eq 403)
    #endregion

    #region N-03 options
    $o1 = Invoke-Api $DioceseUrl 'GET' 'GetNewsOptions' $null $tokens.dadmin
    $o2 = Invoke-Api $ParishUrl 'GET' 'GetNewsOptions' $null $tokens.astaff
    $systemCats = @($o1.Data.categories | Where-Object { $_.isSystem }).Count
    $dParishes = @($o1.Data.parishes | Where-Object { $_.id -in @($ids.A, $ids.B) }).Count
    $pParishes = @($o2.Data.parishes).Count
    $role7 = @($o1.Data.roles | Where-Object { $_.id -eq 7 }).Count
    Add-Case 'N-03' 'Options: 7 system categories, role 7 offered, parishes A and B in the Diocese portal, no parishes in the Parish portal' '200 200, 7 system, role 7, 2 parishes, 0 parishes' "$($o1.Status) $($o2.Status), $systemCats system, role 7 x$role7, $dParishes parishes, $pParishes parishes" ($o1.Status -eq 200 -and $o2.Status -eq 200 -and $systemCats -ge 7 -and $role7 -eq 1 -and $dParishes -eq 2 -and $pParishes -eq 0)
    #endregion

    #region N-04 validation
    $bad = New-NewsBody '' 2 $true @() @() 2
    $v1 = Invoke-Api $DioceseUrl 'POST' 'SaveNews' $bad $tokens.dadmin
    $v2 = Invoke-Api $DioceseUrl 'POST' 'SaveNews' (New-NewsBody "$tag NoParish" 2 $false @() @() 2) $tokens.dadmin
    $bad3 = New-NewsBody "$tag BadUrl" 2 $true @() @() 2; $bad3.videoUrl = 'javascript:alert(1)'
    $v3 = Invoke-Api $DioceseUrl 'POST' 'SaveNews' $bad3 $tokens.dadmin
    $v4 = Invoke-Api $ParishUrl 'POST' 'SaveNews' (New-NewsBody "$tag ParishNoParish" 3 $false @() @() 2) $tokens.aadmin
    $v5 = Invoke-Api $ParishUrl 'POST' 'SaveNews' (New-NewsBody "$tag WrongType" 2 $false @() @() 2) $tokens.aadmin
    $v6 = Invoke-Api $DioceseUrl 'POST' 'SaveNews' (New-NewsBody "$tag OtherParish" 2 $false @(1) @() 2) $tokens.dadmin
    $m1 = @($v1.Errors | ForEach-Object { $_.message }) -join ' '; $m2 = @($v2.Errors | ForEach-Object { $_.message }) -join ' '; $m3 = @($v3.Errors | ForEach-Object { $_.message }) -join ' '
    $parishNoParishId = if ($v4.Status -eq 201) { [int]$v4.Data } else { 0 }
    Add-Case 'N-04' 'Validation: no title; Diocese item without parishes; a javascript: link; the Parish portal needs no parishes; a Diocese type in the Parish portal; a parish of another diocese' `
        '400 Title Is Required.; 400 Select All Parishes Or At Least One Parish.; 400 Video URL...; 201; 422 The Selected Type Is Not Allowed In This Portal.; 422 Select All Parishes Or At Least One Valid Parish.' `
        "$($v1.Status) $m1; $($v2.Status) $m2; $($v3.Status) $m3; $($v4.Status); $($v5.Status) $($v5.Message); $($v6.Status) $($v6.Message)" `
        ($v1.Status -eq 400 -and $m1 -like '*Title Is Required.*' -and $v2.Status -eq 400 -and $m2 -like '*Select All Parishes Or At Least One Parish.*' -and $v3.Status -eq 400 -and $m3 -like '*Video URL*' -and $v4.Status -eq 201 -and $v5.Status -eq 422 -and $v5.Message -eq 'The Selected Type Is Not Allowed In This Portal.' -and $v6.Status -eq 422 -and $v6.Message -eq 'Select All Parishes Or At Least One Valid Parish.')
    #endregion

    #region N-05 diocese items
    $targeted = "$tag Targeted A Staff"; $everyone = "$tag All Parishes"; $draft = "$tag Diocese Draft"
    $s1 = Invoke-Api $DioceseUrl 'POST' 'SaveNews' (New-NewsBody $targeted 2 $false @($ids.A) @(7) 2) $tokens.dadmin
    $s2 = Invoke-Api $DioceseUrl 'POST' 'SaveNews' (New-NewsBody $everyone 1 $true @() @() 2) $tokens.dadmin
    $s3 = Invoke-Api $DioceseUrl 'POST' 'SaveNews' (New-NewsBody $draft 2 $true @() @() 1) $tokens.dadmin
    $ids.Targeted = [int]$s1.Data; $ids.Everyone = [int]$s2.Data; $ids.Draft = [int]$s3.Data
    Add-Case 'N-05' 'Diocese portal saves a targeted item (parish A, role 7), an item for all parishes and a draft' '201 Saved successfully. x3 with ids' "$($s1.Status) $($s1.Message) $($ids.Targeted); $($s2.Status) $($ids.Everyone); $($s3.Status) $($ids.Draft)" ($s1.Status -eq 201 -and $s1.Message -eq 'Saved successfully.' -and $ids.Targeted -gt 0 -and $s2.Status -eq 201 -and $s3.Status -eq 201)
    #endregion

    #region N-06 targeting
    $q = '?pageNumber=1&pageSize=100'
    $la = Get-Titles (Invoke-Api $ParishUrl 'GET' 'GetNewsList' $null $tokens.astaff $q)
    $lb = Get-Titles (Invoke-Api $ParishUrl 'GET' 'GetNewsList' $null $tokens.bstaff $q)
    $lad = Get-Titles (Invoke-Api $ParishUrl 'GET' 'GetNewsList' $null $tokens.aadmin $q)
    $aSees = $la -contains $targeted; $bSees = $lb -contains $targeted; $adminSees = $lad -contains $targeted
    Add-Case 'N-06' 'Targeting (list): the item for parish A and role 7 is seen by a parish-A user of role 7, not by a parish-B user of role 7, not by a parish-A Admin with Read/Write' 'A staff yes, B staff no, A admin no' "A staff $aSees, B staff $bSees, A admin $adminSees" ($aSees -and -not $bSees -and -not $adminSees)
    $everyoneSeen = ($la -contains $everyone) -and ($lb -contains $everyone) -and ($lad -contains $everyone)
    $draftSeen = ($la -contains $draft) -or ($lb -contains $draft) -or ($lad -contains $draft)
    Add-Case 'N-07' 'The live item for all parishes without roles is seen in both parishes; the diocese draft in neither' 'all three see it; no one sees the draft' "all $everyoneSeen, draft $draftSeen" ($everyoneSeen -and -not $draftSeen)
    $g1 = Invoke-Api $ParishUrl 'GET' 'GetNewsById' $null $tokens.astaff "?id=$($ids.Targeted)"
    $g2 = Invoke-Api $ParishUrl 'GET' 'GetNewsById' $null $tokens.bstaff "?id=$($ids.Targeted)"
    $g3 = Invoke-Api $ParishUrl 'GET' 'GetNewsById' $null $tokens.aadmin "?id=$($ids.Targeted)"
    $item = $g1.Data.item
    Add-Case 'N-08' 'Targeting (by id): parish-A staff 200 read only (isDiocese, not editable, no parish list, tags as strings, sanitized text); parish-B staff and parish-A admin 404' `
        '200 isDiocese True isEditable False parishes 0 tags E2E,News no script; 404; 404' `
        "$($g1.Status) isDiocese $($item.isDiocese) isEditable $($item.isEditable) parishes $(@($g1.Data.parishes).Count) tags $((@($g1.Data.tags)) -join ',') $(if ($item.description -like '*script*') { 'script' } else { 'no script' }); $($g2.Status); $($g3.Status)" `
        ($g1.Status -eq 200 -and $item.isDiocese -eq $true -and $item.isEditable -eq $false -and @($g1.Data.parishes).Count -eq 0 -and ((@($g1.Data.tags)) -join ',') -eq 'E2E,News' -and $item.description -notlike '*script*' -and $g2.Status -eq 404 -and $g3.Status -eq 404)
    $src1 = Get-Titles (Invoke-Api $ParishUrl 'GET' 'GetNewsList' $null $tokens.astaff "$q&source=1")
    $src2 = Get-Titles (Invoke-Api $ParishUrl 'GET' 'GetNewsList' $null $tokens.astaff "$q&source=2")
    Add-Case 'N-09' 'Parish source filter: own parish only hides the diocese items; diocese only shows them' 'source 1 no targeted; source 2 targeted' "source 1 has targeted $($src1 -contains $targeted); source 2 has targeted $($src2 -contains $targeted)" (-not ($src1 -contains $targeted) -and ($src2 -contains $targeted))
    #endregion

    #region N-10 diocese portal views
    $dl = Invoke-Api $DioceseUrl 'GET' 'GetNewsList' $null $tokens.dadmin $q
    $dr = Get-Titles (Invoke-Api $DioceseUrl 'GET' 'GetNewsList' $null $tokens.dreader $q)
    $adminRow = @($dl.Data.items | Where-Object { $_.title -eq $draft })[0]
    Add-Case 'N-10' 'Diocese portal: Read/Write sees the draft (editable); Read Only sees the live items only; no parish item in the Diocese list' 'draft editable True; reader draft False, targeted True; no parish item' `
        "draft editable $($adminRow.isEditable); reader draft $($dr -contains $draft), targeted $($dr -contains $targeted); parish item $(@($dl.Data.items | Where-Object { $_.title -eq "$tag ParishNoParish" }).Count)" `
        ($adminRow.isEditable -eq $true -and -not ($dr -contains $draft) -and ($dr -contains $targeted) -and @($dl.Data.items | Where-Object { $_.title -eq "$tag ParishNoParish" }).Count -eq 0)
    $gd = Invoke-Api $DioceseUrl 'GET' 'GetNewsById' $null $tokens.dadmin "?id=$($ids.Targeted)"
    $di = $gd.Data.item
    Add-Case 'N-11' 'Wire formats and the Diocese view: newsDate yyyy-MM-dd, newsTime HH:mm, publishAt UTC ending in Z, the target parish and role listed, categoryName' '2026-11-23 09:30 ...Z; parish A; role 7; Press Releases' `
        "$($di.newsDate) $($di.newsTime) $($di.publishAt); parishes $(@($gd.Data.parishes | ForEach-Object { $_.id }) -join ','); roles $(@($gd.Data.roles | ForEach-Object { $_.id }) -join ','); $($di.categoryName)" `
        ($di.newsDate -eq '2026-11-23' -and $di.newsTime -eq '09:30' -and $di.publishAt -match '^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\dZ$' -and (@($gd.Data.parishes | ForEach-Object { $_.id }) -join ',') -eq "$($ids.A)" -and (@($gd.Data.roles | ForEach-Object { $_.id }) -join ',') -eq '7' -and $di.categoryName -eq 'Press Releases')
    #endregion

    #region N-12 parish items
    $parishTitle = "$tag Parish Own"
    $p1 = Invoke-Api $ParishUrl 'POST' 'SaveNews' (New-NewsBody $parishTitle 3 $true @($ids.B) @() 2) $tokens.aadmin
    $ids.ParishItem = [int]$p1.Data
    $pa = Get-Titles (Invoke-Api $ParishUrl 'GET' 'GetNewsList' $null $tokens.astaff $q)
    $pb = Invoke-Api $ParishUrl 'GET' 'GetNewsById' $null $tokens.bstaff "?id=$($ids.ParishItem)"
    $pAll = Get-Scalar "SELECT CONCAT(CAST(AllParishes AS int), '/', (SELECT COUNT(*) FROM dbo.NewsParish WHERE NewsId = $($ids.ParishItem)), '/', ParishId) FROM dbo.News WHERE Id = $($ids.ParishItem)"
    Add-Case 'N-12' 'Parish item: saved in parish A (All Parishes and parish B of the request ignored), seen by parish-A staff, 404 for parish B' "201; 0/0/$($ids.A); seen True; 404" "$($p1.Status); $pAll; seen $($pa -contains $parishTitle); $($pb.Status)" ($p1.Status -eq 201 -and $pAll -eq "0/0/$($ids.A)" -and ($pa -contains $parishTitle) -and $pb.Status -eq 404)
    #endregion

    #region N-13 update
    $upd = New-NewsBody "$targeted" 2 $false @($ids.A) @(7) 2; $upd.id = $ids.Targeted; $upd.shortDescription = 'Updated short'
    $u1 = Invoke-Api $DioceseUrl 'PUT' 'UpdateNews' $upd $tokens.dadmin
    $hij = New-NewsBody 'Hijack' 3 $false @() @() 2; $hij.id = $ids.Targeted
    $u2 = Invoke-Api $ParishUrl 'PUT' 'UpdateNews' $hij $tokens.aadmin
    $u3 = Invoke-Api $DioceseUrl 'PUT' 'UpdateNews' $upd $tokens.dreader
    $short = Get-Scalar "SELECT ShortDescription FROM dbo.News WHERE Id = $($ids.Targeted)"
    Add-Case 'N-13' 'Update: Diocese Read/Write 200; the Parish portal cannot change a diocese item (404); Read Only 403' '200 Updated successfully.; 404; 403; Updated short' "$($u1.Status) $($u1.Message); $($u2.Status); $($u3.Status); $short" ($u1.Status -eq 200 -and $u1.Message -eq 'Updated successfully.' -and $u2.Status -eq 404 -and $u3.Status -eq 403 -and $short -eq 'Updated short')
    #endregion

    #region N-14 files
    $b1 = Invoke-Upload $DioceseUrl 'UploadBanner' @{ newsId = $ids.Targeted } $png 'banner.png' $tokens.dadmin
    $stored = Get-Scalar "SELECT BannerStoredName FROM dbo.News WHERE Id = $($ids.Targeted)"
    $bannerPath = Join-Path $newsFolder $stored
    $b2 = Invoke-Upload $DioceseUrl 'UploadBanner' @{ newsId = $ids.Targeted } $pdf 'banner.png' $tokens.dadmin
    $gb1 = Invoke-Api $ParishUrl 'GET' 'GetBanner' $null $tokens.astaff "?newsId=$($ids.Targeted)"
    $gb2 = Invoke-Api $ParishUrl 'GET' 'GetBanner' $null $tokens.bstaff "?newsId=$($ids.Targeted)"
    $same = $gb1.Bytes.Length -eq $png.Length
    Add-Case 'N-14' 'Banner: PNG stored under News/ with a server name; a PDF as banner 400; parish-A staff gets the image; parish-B staff 404' "200 Banner Uploaded Successfully., file on disk; 400; 200 image/png same bytes; 404" `
        "$($b1.Status) $($b1.Message), file $(Test-Path $bannerPath) ($stored); $($b2.Status); $($gb1.Status) $($gb1.Type) same $same; $($gb2.Status)" `
        ($b1.Status -eq 200 -and $b1.Message -eq 'Banner Uploaded Successfully.' -and (Test-Path $bannerPath) -and $stored -like '*.png' -and $b2.Status -eq 400 -and $gb1.Status -eq 200 -and $gb1.Type -eq 'image/png' -and $same -and $gb2.Status -eq 404)
    $f1 = Invoke-Upload $DioceseUrl 'UploadFile' @{ newsId = $ids.Targeted; kind = 2 } $pdf 'Bulletin.pdf' $tokens.dadmin
    $fileId = [int]$f1.Data
    $f2 = Invoke-Upload $DioceseUrl 'UploadFile' @{ newsId = $ids.Targeted; kind = 1 } $pdf 'photo.png' $tokens.dadmin
    $f3 = Invoke-Upload $DioceseUrl 'UploadFile' @{ newsId = $ids.Targeted; kind = 1 } $png 'photo.png' $tokens.dadmin
    $f4 = Invoke-Upload $ParishUrl 'UploadFile' @{ newsId = $ids.Targeted; kind = 1 } $png 'photo.png' $tokens.aadmin
    $gf1 = Invoke-Api $ParishUrl 'GET' 'GetFile' $null $tokens.astaff "?newsId=$($ids.Targeted)&fileId=$fileId"
    $gf2 = Invoke-Api $ParishUrl 'GET' 'GetFile' $null $tokens.bstaff "?newsId=$($ids.Targeted)&fileId=$fileId"
    $files = Invoke-Api $ParishUrl 'GET' 'GetNewsById' $null $tokens.astaff "?id=$($ids.Targeted)"
    Add-Case 'N-15' 'Files: a PDF attachment 201; a PDF as gallery image 400; a PNG gallery image 201; the Parish portal cannot add to a diocese item (404); parish-A staff downloads the PDF, parish B 404; the item lists 2 files' `
        '201 File Uploaded Successfully.; 400; 201; 404; 200 application/pdf; 404; 2 files' `
        "$($f1.Status) $($f1.Message); $($f2.Status); $($f3.Status); $($f4.Status); $($gf1.Status) $($gf1.Type); $($gf2.Status); $(@($files.Data.files).Count) files" `
        ($f1.Status -eq 201 -and $f1.Message -eq 'File Uploaded Successfully.' -and $fileId -gt 0 -and $f2.Status -eq 400 -and $f3.Status -eq 201 -and $f4.Status -eq 404 -and $gf1.Status -eq 200 -and $gf1.Type -eq 'application/pdf' -and $gf2.Status -eq 404 -and @($files.Data.files).Count -eq 2)
    $attachmentPath = Join-Path $newsFolder (Get-Scalar "SELECT StoredName FROM dbo.NewsFile WHERE Id = $fileId")
    $d1 = Invoke-Api $DioceseUrl 'DELETE' 'DeleteFile' $null $tokens.dadmin "?newsId=$($ids.Targeted)&fileId=$fileId"
    $d2 = Invoke-Api $DioceseUrl 'DELETE' 'DeleteFile' $null $tokens.dadmin "?newsId=$($ids.Targeted)&fileId=$fileId"
    $rb1 = Invoke-Api $DioceseUrl 'DELETE' 'RemoveBanner' $null $tokens.dadmin "?newsId=$($ids.Targeted)"
    $rb2 = Invoke-Api $DioceseUrl 'DELETE' 'RemoveBanner' $null $tokens.dadmin "?newsId=$($ids.Targeted)"
    Add-Case 'N-16' 'Removals: the attachment 200 and its file deleted, again 404; the banner 200 and its file deleted, again 404' '200 Deleted successfully. file gone; 404; 200 Banner Removed Successfully. file gone; 404' `
        "$($d1.Status) $($d1.Message) file $(Test-Path $attachmentPath); $($d2.Status); $($rb1.Status) $($rb1.Message) file $(Test-Path $bannerPath); $($rb2.Status)" `
        ($d1.Status -eq 200 -and $d1.Message -eq 'Deleted successfully.' -and -not (Test-Path $attachmentPath) -and $d2.Status -eq 404 -and $rb1.Status -eq 200 -and $rb1.Message -eq 'Banner Removed Successfully.' -and -not (Test-Path $bannerPath) -and $rb2.Status -eq 404)
    #endregion

    #region N-17 Data Acquisition: News Category (node 6)
    $c0 = Invoke-Api $DioceseUrl 'GET' 'GetSupportData' $null $tokens.dadmin '?supportDataId=6&pageNumber=1&pageSize=100' 'SupportData'
    $c1 = Invoke-Api $DioceseUrl 'POST' 'SaveSupportData' @{ supportDataId = 6; name = "$tag Category" } $tokens.dadmin '' 'SupportData'
    $catId = [int]$c1.Data
    $c2 = Invoke-Api $DioceseUrl 'POST' 'SaveSupportData' @{ supportDataId = 6; name = 'Conferences' } $tokens.dadmin '' 'SupportData'
    $c3 = Invoke-Api $DioceseUrl 'POST' 'SaveNews' (New-NewsBody "$tag With Category" 2 $true @() @() 2 $catId) $tokens.dadmin
    $c4 = Invoke-Api $DioceseUrl 'DELETE' 'DeleteSupportData' $null $tokens.dadmin "?supportDataId=6&id=$catId" 'SupportData'
    $c5 = Invoke-Api $DioceseUrl 'DELETE' 'DeleteSupportData' $null $tokens.dadmin "?supportDataId=6&id=1" 'SupportData'
    $sys = @($c0.Data.items | Where-Object { $_.isSystem }).Count
    Add-Case 'N-17' 'Data Acquisition News Category: 7 system rows listed read only; add 201; a system name 409; a news item uses the new category; delete in use 409; delete a system row 403' `
        '200 7 system; 201; 409 A News Category With This Name Already Exists.; 201; 409 This Category Is Used By A News Item And Cannot Be Deleted.; 403' `
        "$($c0.Status) $sys system; $($c1.Status); $($c2.Status) $($c2.Message); $($c3.Status); $($c4.Status) $($c4.Message); $($c5.Status)" `
        ($c0.Status -eq 200 -and $sys -ge 7 -and $c1.Status -eq 201 -and $c2.Status -eq 409 -and $c2.Message -eq 'A News Category With This Name Already Exists.' -and $c3.Status -eq 201 -and $c4.Status -eq 409 -and $c4.Message -eq 'This Category Is Used By A News Item And Cannot Be Deleted.' -and $c5.Status -eq 403)
    #endregion

    #region N-19 a token of the other portal
    $w1 = Invoke-Api $DioceseUrl 'GET' 'GetNewsList' $null $tokens.aadmin $q
    $w2 = Invoke-Api $DioceseUrl 'POST' 'SaveNews' (New-NewsBody "$tag Cross Portal" 2 $true @() @() 2) $tokens.aadmin
    $w3 = Invoke-Api $ParishUrl 'GET' 'GetNewsList' $null $tokens.dadmin $q
    $w4 = Invoke-Api $ParishUrl 'GET' 'GetNewsById' $null $tokens.dadmin "?id=$($ids.Everyone)"
    $cross = Get-Scalar "SELECT COUNT(*) FROM dbo.News WHERE Title = N'$tag Cross Portal'"
    Add-Case 'N-19' 'A token of the other portal: a Parish token (role 1, which also holds Read/Write on Diocese News 59 in this diocese) on the Diocese News API, and a Diocese token on the Parish News API, are refused' '403 x4, nothing saved' "$($w1.Status), $($w2.Status), $($w3.Status), $($w4.Status), $cross saved" ($w1.Status -eq 403 -and $w2.Status -eq 403 -and $w3.Status -eq 403 -and $w4.Status -eq 403 -and $cross -eq '0')
    #endregion

    #region N-18 delete
    $x1 = Invoke-Api $ParishUrl 'DELETE' 'DeleteNews' $null $tokens.aadmin "?id=$($ids.Targeted)"
    $x2 = Invoke-Api $DioceseUrl 'DELETE' 'DeleteNews' $null $tokens.dadmin "?id=$($ids.Targeted)"
    $x3 = Invoke-Api $ParishUrl 'GET' 'GetNewsById' $null $tokens.astaff "?id=$($ids.Targeted)"
    $x4 = Invoke-Api $DioceseUrl 'DELETE' 'DeleteNews' $null $tokens.dadmin "?id=$($ids.Targeted)"
    Add-Case 'N-18' 'Delete: the Parish portal cannot delete a diocese item (404); the Diocese portal 200; the item is gone for parish A; deleting again 404' '404; 200 Deleted successfully.; 404; 404' "$($x1.Status); $($x2.Status) $($x2.Message); $($x3.Status); $($x4.Status)" ($x1.Status -eq 404 -and $x2.Status -eq 200 -and $x2.Message -eq 'Deleted successfully.' -and $x3.Status -eq 404 -and $x4.Status -eq 404)
    #endregion
}
finally
{
    #region Cleanup
    if ($ids.D)
    {
        $stored = @(Invoke-Sql "SELECT f.StoredName FROM dbo.NewsFile AS f INNER JOIN dbo.News AS n ON n.Id = f.NewsId WHERE n.DioceseId = $($ids.D) UNION ALL SELECT BannerStoredName FROM dbo.News WHERE DioceseId = $($ids.D) AND BannerStoredName IS NOT NULL" | Where-Object { $_ -and $_.Trim() } | ForEach-Object { $_.Trim() })
        foreach ($s in $stored) { $path = Join-Path $newsFolder $s; if (Test-Path $path) { Remove-Item $path -Force } }
        $cleanup = @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @D int = $($ids.D);
IF EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = @D AND Code <> N'$tag') THROW 50001, 'Guard: the diocese is not the e2e diocese; nothing was removed.', 1;
DELETE f FROM dbo.NewsFile AS f INNER JOIN dbo.News AS n ON n.Id = f.NewsId WHERE n.DioceseId = @D;
DELETE t FROM dbo.NewsTag AS t INNER JOIN dbo.News AS n ON n.Id = t.NewsId WHERE n.DioceseId = @D;
DELETE r FROM dbo.NewsRole AS r INNER JOIN dbo.News AS n ON n.Id = r.NewsId WHERE n.DioceseId = @D;
DELETE p FROM dbo.NewsParish AS p INNER JOIN dbo.News AS n ON n.Id = p.NewsId WHERE n.DioceseId = @D;
DELETE FROM dbo.News WHERE DioceseId = @D;
DELETE FROM dbo.NewsCategory WHERE DioceseId = @D;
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
     + (SELECT COUNT(*) FROM dbo.News WHERE Title LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.NewsCategory WHERE Name LIKE N'$tag%') AS varchar(12));
"@
        $left = Get-Scalar $cleanup
        $filesLeft = @($stored | Where-Object { Test-Path (Join-Path $newsFolder $_) }).Count
        Add-Case 'N-99' 'Cleanup: the e2e diocese, parishes, accounts, rights, news rows, categories and stored files' '0 rows, 0 files left' "$left rows, $filesLeft files left" ($left -eq '0' -and $filesLeft -eq 0)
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
