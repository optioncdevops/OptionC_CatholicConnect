# End-to-end checks of Parish phase 9 step D (blogs and forums: rights by kind, the title, category, tag and image rules, the lists with the category and tag
# filters, the image through the API, comments and reactions with Read Only, the comment author rule, the category of Data Acquisition refused while in use)
# against a running Parish API and the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase9-posts.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written. The file
# folder is ApplicationFilePath:Doc_BasePath of the API's appsettings.Development.json (not a secret).
# The script creates a fictional diocese with two parishes, Read Only on Blogs (109) and Forums (110) for the Member role of the parish, an administrator, a
# staff user and a member of the parish and an administrator of parish two (e-mails ending @e2e.catholicconnect.local, random passwords generated here), a
# category and a tag in each parish; it removes every row and file it created in the finally block. No existing row is changed.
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
function Invoke-Multipart([string]$base, [string]$method, [string]$controller, [string]$action, [object[]]$fields, [byte[]]$bytes, [string]$fileName, [string]$token)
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
            $content.Add($file, 'Image', $fileName)
        }
        $uri = "$base/api/v1/$controller/$action"
        $response = if ($method -eq 'PUT') { $client.PutAsync($uri, $content).Result } else { $client.PostAsync($uri, $content).Result }
        return ConvertTo-Answer ([int]$response.StatusCode) ($response.Content.ReadAsStringAsync().Result)
    }
    finally { $client.Dispose() }
}

function Invoke-Download([string]$base, [string]$controller, [int]$id, [string]$token)
{
    $client = New-Object System.Net.Http.HttpClient
    try
    {
        if ($token) { $client.DefaultRequestHeaders.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
        $response = $client.GetAsync("$base/api/v1/$controller/GetPostImage?id=$id").Result
        $type = if ($response.Content.Headers.ContentType) { $response.Content.Headers.ContentType.MediaType } else { '' }
        return [pscustomobject]@{ Status = [int]$response.StatusCode; Type = $type }
    }
    finally { $client.Dispose() }
}
#endregion

$settings = Get-Content (Join-Path $project 'appsettings.Development.json') -Raw | ConvertFrom-Json
$folder = Join-Path $settings.ApplicationFilePath.Doc_BasePath 'Posts'
$tag = "e9d$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passMember = New-Password
$mail = @{ admin = "$tag.admin$domain"; staff = "$tag.staff$domain"; admin2 = "$tag.admin2$domain"; member = "$tag.member$domain" }
$png = New-Object byte[] 1200; [Array]::Copy([byte[]](0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A), $png, 8)
$fake = [Text.Encoding]::ASCII.GetBytes('this is not an image at all')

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
 (@DioceseId, @ParishId,  N'$($mail.member)', @pm, N'E2E', N'Member', 10, 1, 0, 0, 1);
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, 10, 109, 2), (@ParishId, 10, 110, 2);
INSERT INTO Parish.PostCategory (ParishId, Name) VALUES (@ParishId, N'News $tag'); DECLARE @Cat int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.PostCategory (ParishId, Name) VALUES (@Parish2Id, N'Other $tag'); DECLARE @OtherCat int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.PostTag (ParishId, Name) VALUES (@ParishId, N'Youth $tag'); DECLARE @Tag int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.PostTag (ParishId, Name) VALUES (@Parish2Id, N'Elsewhere $tag'); DECLARE @OtherTag int = CAST(SCOPE_IDENTITY() AS int);
SELECT CONCAT(@Cat, '|', @OtherCat, '|', @Tag, '|', @OtherTag);
"@
    $ids = (Get-Scalar $setup).Split('|')
    $cat = [int]$ids[0]; $otherCat = [int]$ids[1]; $tagId = [int]$ids[2]; $otherTag = [int]$ids[3]

    $tokens = @{}
    $signIns = @()
    foreach ($who in @('admin', 'staff', 'admin2', 'member'))
    {
        $password = if ($who -eq 'member') { $passMember } else { $passAdmin }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'E9D-01' 'Setup: the administrator, the staff user, the administrator of parish two and the member (Read Only on Blogs and Forums) sign in' '200 x4' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region E9D-02 rights
    $r0 = Invoke-Api $BaseUrl 'GET' 'Blog' 'GetPosts' $null '' '?pageNumber=1&pageSize=10'
    $r1 = Invoke-Api $BaseUrl 'GET' 'Blog' 'GetPosts' $null $tokens.member '?pageNumber=1&pageSize=10'
    $r2 = Invoke-Api $BaseUrl 'GET' 'Forum' 'GetPosts' $null $tokens.member '?pageNumber=1&pageSize=10'
    $r3 = Invoke-Multipart $BaseUrl 'POST' 'Blog' 'SavePost' @('Title', "Nope $tag", 'PostDate', '2099-01-01', 'Content', 'x', 'CategoryId', $cat, 'IsActive', 'true') $null '' $tokens.member
    Add-Case 'E9D-02' 'Rights: no token; the member lists the blogs and the forums (Read Only); the member adds a blog (Read Only)' '401; 200; 200; 403' "$($r0.Status); $($r1.Status); $($r2.Status); $($r3.Status)" ($r0.Status -eq 401 -and $r1.Status -eq 200 -and $r2.Status -eq 200 -and $r3.Status -eq 403)
    #endregion

    #region E9D-03 saves
    $s1 = Invoke-Multipart $BaseUrl 'POST' 'Blog' 'SavePost' @('Title', "Advent $tag", 'PostDate', '2099-12-01', 'Content', 'Prepare the way.', 'CategoryId', $cat, 'TagIds', $tagId, 'MediaLink', 'https://example.org/advent', 'IsActive', 'true') $png 'advent.png' $tokens.staff
    $blog = [int]$s1.Data
    $s2 = Invoke-Multipart $BaseUrl 'POST' 'Blog' 'SavePost' @('Title', "Advent $tag", 'PostDate', '2099-12-01', 'Content', 'x', 'CategoryId', $cat, 'IsActive', 'true') $null '' $tokens.staff
    $s3 = Invoke-Multipart $BaseUrl 'POST' 'Forum' 'SavePost' @('Title', "Advent $tag", 'PostDate', '2099-12-01', 'Content', 'Questions?', 'CategoryId', $cat, 'TagIds', $tagId, 'IsActive', 'true') $null '' $tokens.staff
    $forum = [int]$s3.Data
    $s4 = Invoke-Multipart $BaseUrl 'POST' 'Blog' 'SavePost' @('Title', "Other Category $tag", 'PostDate', '2099-12-01', 'Content', 'x', 'CategoryId', $otherCat, 'IsActive', 'true') $null '' $tokens.staff
    $s5 = Invoke-Multipart $BaseUrl 'POST' 'Blog' 'SavePost' @('Title', "Other Tag $tag", 'PostDate', '2099-12-01', 'Content', 'x', 'CategoryId', $cat, 'TagIds', $otherTag, 'IsActive', 'true') $null '' $tokens.staff
    $s6 = Invoke-Multipart $BaseUrl 'POST' 'Forum' 'SavePost' @('Title', "Forum Image $tag", 'PostDate', '2099-12-01', 'Content', 'x', 'CategoryId', $cat, 'IsActive', 'true') $png 'x.png' $tokens.staff
    $s7 = Invoke-Multipart $BaseUrl 'POST' 'Blog' 'SavePost' @('Title', "Bad Link $tag", 'PostDate', '2099-12-01', 'Content', 'x', 'CategoryId', $cat, 'MediaLink', 'not a link', 'IsActive', 'true') $null '' $tokens.staff
    $s8 = Invoke-Multipart $BaseUrl 'POST' 'Blog' 'SavePost' @('Title', "Fake Image $tag", 'PostDate', '2099-12-01', 'Content', 'x', 'CategoryId', $cat, 'IsActive', 'true') $fake 'fake.png' $tokens.staff
    Add-Case 'E9D-03' 'Saves: a blog with an image, a tag and a link; the same title; a forum with the same title; a category of parish two; a tag of parish two; a forum with an image; a bad link; a text file as the image' '201; 409 Post Title Already Exists.; 201; 422 The Selected Category Is Not Valid.; 422 A Selected Tag Is Not Valid.; 422 A Forum Post Cannot Have An Image.; 400 Media Link Must Be A Valid Web Address.; 422 Choose A JPEG Or PNG Image.' "$($s1.Status); $($s2.Status) $($s2.Message); $($s3.Status); $($s4.Status) $($s4.Message); $($s5.Status) $($s5.Message); $($s6.Status) $($s6.Message); $($s7.Status) $(if ($s7.Raw -like '*Media Link Must Be A Valid Web Address.*') { 'Media Link Must Be A Valid Web Address.' }); $($s8.Status) $($s8.Message)" ($s1.Status -eq 201 -and $s2.Status -eq 409 -and $s2.Message -eq 'Post Title Already Exists.' -and $s3.Status -eq 201 -and $s4.Status -eq 422 -and $s4.Message -eq 'The Selected Category Is Not Valid.' -and $s5.Status -eq 422 -and $s5.Message -eq 'A Selected Tag Is Not Valid.' -and $s6.Status -eq 422 -and $s6.Message -eq 'A Forum Post Cannot Have An Image.' -and $s7.Status -eq 400 -and $s7.Raw -like '*Media Link Must Be A Valid Web Address.*' -and $s8.Status -eq 422 -and $s8.Message -eq 'Choose A JPEG Or PNG Image.')
    #endregion

    #region E9D-04 reads
    $l1 = Invoke-Api $BaseUrl 'GET' 'Blog' 'GetPosts' $null $tokens.member "?pageNumber=1&pageSize=10&tagId=$tagId"
    $l2 = Invoke-Api $BaseUrl 'GET' 'Forum' 'GetPosts' $null $tokens.member "?pageNumber=1&pageSize=10&categoryId=$cat"
    $l3 = Invoke-Api $BaseUrl 'GET' 'Blog' 'GetPosts' $null $tokens.admin2 '?pageNumber=1&pageSize=10'
    $g1 = Invoke-Api $BaseUrl 'GET' 'Blog' 'GetPost' $null $tokens.member "?id=$blog"
    $g2 = Invoke-Api $BaseUrl 'GET' 'Forum' 'GetPost' $null $tokens.member "?id=$blog"
    $o1 = Invoke-Api $BaseUrl 'GET' 'Blog' 'GetPostOptions' $null $tokens.member
    $i1 = Invoke-Download $BaseUrl 'Blog' $blog $tokens.member
    $i2 = Invoke-Download $BaseUrl 'Blog' $blog $tokens.admin2
    $catCount = @($o1.Data.categories | Where-Object { $_.id -eq $cat })[0].postCount
    Add-Case 'E9D-04' 'Reads: the blogs of the tag; the forums of the category; parish two; the blog by the member; the blog through the forum controller; the options; the image by the member; by parish two' "1 blog; 1 forum; 0; Youth $tag, an image; 404; News $tag 1 post; 200 image/png; 404" "$($l1.Data.totalCount) blog; $($l2.Data.totalCount) forum; $($l3.Data.totalCount); $(@($g1.Data.tags)[0].name), $(if ($g1.Data.hasImage) { 'an image' } else { 'no image' }); $($g2.Status); News $tag $catCount post; $($i1.Status) $($i1.Type); $($i2.Status)" ($l1.Data.totalCount -eq 1 -and $l2.Data.totalCount -eq 1 -and $l3.Data.totalCount -eq 0 -and @($g1.Data.tags)[0].name -eq "Youth $tag" -and $g1.Data.hasImage -eq $true -and $g2.Status -eq 404 -and $catCount -eq 1 -and $i1.Status -eq 200 -and $i1.Type -eq 'image/png' -and $i2.Status -eq 404)
    #endregion

    #region E9D-05 comments and reactions
    $c1 = Invoke-Api $BaseUrl 'POST' 'BlogInteraction' 'SavePostComment' @{ postId = $blog; comment = 'Amen' } $tokens.member
    $comment = [int]$c1.Data
    $c2 = Invoke-Api $BaseUrl 'POST' 'BlogInteraction' 'SavePostReaction' @{ postId = $blog; isLike = $true } $tokens.member
    $c3 = Invoke-Api $BaseUrl 'POST' 'BlogInteraction' 'SavePostReaction' @{ postId = $blog; isLike = $false } $tokens.member
    $c4 = Invoke-Api $BaseUrl 'POST' 'BlogInteraction' 'SavePostReaction' @{ postId = $blog; isLike = $true } $tokens.staff
    $c5 = Invoke-Api $BaseUrl 'PUT' 'BlogInteraction' 'UpdatePostComment' @{ id = $comment; comment = 'Amen!' } $tokens.member
    $c6 = Invoke-Api $BaseUrl 'PUT' 'BlogInteraction' 'UpdatePostComment' @{ id = $comment; comment = 'Edited' } $tokens.staff
    $g3 = Invoke-Api $BaseUrl 'GET' 'Blog' 'GetPost' $null $tokens.member "?id=$blog"
    $c7 = Invoke-Api $BaseUrl 'DELETE' 'BlogInteraction' 'DeletePostComment' $null $tokens.staff "?id=$comment"
    $c8 = Invoke-Api $BaseUrl 'DELETE' 'ForumInteraction' 'DeletePostComment' $null $tokens.admin "?id=$comment"
    $c9 = Invoke-Api $BaseUrl 'DELETE' 'BlogInteraction' 'DeletePostComment' $null $tokens.admin "?id=$comment"
    $c10 = Invoke-Api $BaseUrl 'DELETE' 'BlogInteraction' 'DeletePostReaction' $null $tokens.member "?postId=$blog"
    $g4 = Invoke-Api $BaseUrl 'GET' 'Blog' 'GetPost' $null $tokens.member "?id=$blog"
    Add-Case 'E9D-05' 'Comments and reactions: the member (Read Only) comments, likes, then dislikes; the staff user likes; the member edits the comment; the staff user edits it; the post; the staff user deletes it; the administrator through the forum controller, then the blog controller; the member clears the reaction; the post' '201; 200; 200; 200; 200 Updated Successfully.; 403 Only The Author Can Change This Comment.; 1 like 1 dislike, mine 0, Amen!; 403 Only The Author, The Admin Or The Pastor Can Delete This Comment.; 404; 200 Deleted Successfully.; 200; 1 like 0 dislikes, mine none, 0 comments' "$($c1.Status); $($c2.Status); $($c3.Status); $($c4.Status); $($c5.Status) $($c5.Message); $($c6.Status) $($c6.Message); $($g3.Data.likeCount) like $($g3.Data.dislikeCount) dislike, mine $($g3.Data.myReaction), $(@($g3.Data.comments)[0].comment); $($c7.Status) $($c7.Message); $($c8.Status); $($c9.Status) $($c9.Message); $($c10.Status); $($g4.Data.likeCount) like $($g4.Data.dislikeCount) dislikes, mine $(if ($null -eq $g4.Data.myReaction) { 'none' } else { $g4.Data.myReaction }), $(@($g4.Data.comments).Count) comments" ($c1.Status -eq 201 -and $c2.Status -eq 200 -and $c3.Status -eq 200 -and $c4.Status -eq 200 -and $c5.Status -eq 200 -and $c5.Message -eq 'Updated Successfully.' -and $c6.Status -eq 403 -and $c6.Message -eq 'Only The Author Can Change This Comment.' -and $g3.Data.likeCount -eq 1 -and $g3.Data.dislikeCount -eq 1 -and $g3.Data.myReaction -eq 0 -and @($g3.Data.comments)[0].comment -eq 'Amen!' -and $c7.Status -eq 403 -and $c7.Message -eq 'Only The Author, The Admin Or The Pastor Can Delete This Comment.' -and $c8.Status -eq 404 -and $c9.Status -eq 200 -and $c9.Message -eq 'Deleted Successfully.' -and $c10.Status -eq 200 -and $g4.Data.likeCount -eq 1 -and $g4.Data.dislikeCount -eq 0 -and $null -eq $g4.Data.myReaction -and @($g4.Data.comments).Count -eq 0)
    #endregion

    #region E9D-06 updates and deletes
    $u1 = Invoke-Multipart $BaseUrl 'PUT' 'Blog' 'UpdatePost' @('Id', $blog, 'Title', "Advent Week $tag", 'PostDate', '2099-12-02', 'Content', 'Changed.', 'CategoryId', $cat, 'IsActive', 'false', 'RemoveImage', 'true') $null '' $tokens.admin
    $i3 = Invoke-Download $BaseUrl 'Blog' $blog $tokens.admin
    $u2 = Invoke-Api $BaseUrl 'DELETE' 'SupportData' 'DeleteSupportData' $null $tokens.admin "?supportDataId=6&id=$cat"
    $d1 = Invoke-Api $BaseUrl 'DELETE' 'Blog' 'DeletePost' $null $tokens.admin2 "?id=$blog"
    $d2 = Invoke-Api $BaseUrl 'DELETE' 'Blog' 'DeletePost' $null $tokens.admin "?id=$blog"
    $d3 = Invoke-Api $BaseUrl 'DELETE' 'Forum' 'DeletePost' $null $tokens.admin "?id=$forum"
    $g5 = Invoke-Api $BaseUrl 'GET' 'Blog' 'GetPost' $null $tokens.admin "?id=$blog"
    Add-Case 'E9D-06' 'Updates and deletes: rename, mark inactive, remove the image; the image; the category deleted in Data Acquisition while posts use it; the blog deleted by parish two; by the administrator; the forum; the deleted blog' '200 Updated Successfully.; 404; 409 This Record Is In Use And Cannot Be Deleted.; 404; 200 Deleted Successfully.; 200; 404' "$($u1.Status) $($u1.Message); $($i3.Status); $($u2.Status) $($u2.Message); $($d1.Status); $($d2.Status) $($d2.Message); $($d3.Status); $($g5.Status)" ($u1.Status -eq 200 -and $u1.Message -eq 'Updated Successfully.' -and $i3.Status -eq 404 -and $u2.Status -eq 409 -and $u2.Message -eq 'This Record Is In Use And Cannot Be Deleted.' -and $d1.Status -eq 404 -and $d2.Status -eq 200 -and $d2.Message -eq 'Deleted Successfully.' -and $d3.Status -eq 200 -and $g5.Status -eq 404)
    #endregion
}
finally
{
    #region Cleanup
    $stored = Get-Scalar "SELECT ISNULL((SELECT STRING_AGG(p.ImageStoredName, ',') FROM Parish.Post AS p INNER JOIN dbo.Parish AS pa ON pa.Id = p.ParishId INNER JOIN dbo.Diocese AS d ON d.Id = pa.DioceseId WHERE d.Code = N'$tag' AND p.ImageStoredName IS NOT NULL), '') + '|'"
    foreach ($name in ($stored.TrimEnd('|').Split(',') | Where-Object { $_ })) { Remove-Item (Join-Path $folder $name) -ErrorAction SilentlyContinue }
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DECLARE @Parishes TABLE (Id int PRIMARY KEY); INSERT INTO @Parishes SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId;
DECLARE @Posts TABLE (Id int PRIMARY KEY); INSERT INTO @Posts SELECT Id FROM Parish.Post WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.PostReaction WHERE PostId IN (SELECT Id FROM @Posts);
DELETE FROM Parish.PostComment WHERE PostId IN (SELECT Id FROM @Posts);
DELETE FROM Parish.PostTagLink WHERE PostId IN (SELECT Id FROM @Posts);
DELETE FROM Parish.Post WHERE Id IN (SELECT Id FROM @Posts);
DELETE FROM Parish.PostTag WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.PostCategory WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.ModuleRight WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.Post WHERE Title LIKE N'%$tag') + (SELECT COUNT(*) FROM Parish.PostCategory WHERE Name LIKE N'%$tag') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    $leftFiles = @($stored.TrimEnd('|').Split(',') | Where-Object { $_ -and (Test-Path (Join-Path $folder $_)) }).Count
    Add-Case 'E9D-99' 'Cleanup: the test diocese, parishes, rights, accounts, categories, tags, posts, comments, reactions and the image files are removed' '0 rows left, 0 files left' "$left rows left, $leftFiles files left" ($left -eq '0' -and $leftFiles -eq 0)
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-List Id, Status, Case, Expected, Actual | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
