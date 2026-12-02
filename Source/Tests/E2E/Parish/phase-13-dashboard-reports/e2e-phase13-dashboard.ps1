# End-to-end checks of Parish phase 13 step A (the dashboard) against a running Parish API and the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase13-dashboard.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with a vicariate, two parishes and a mission parish, a pastor, two administrators, three roles (Dashboard only; Dashboard
# with families, councils, announcements and connect cards; families only) with one user each, families, members, councils, an association, an institution,
# announcements, connect cards and a banner (e-mails ending @e2e.catholicconnect.local, random passwords generated here), and removes everything it created in
# the finally block. No existing row is changed.
param([string]$BaseUrl = 'http://localhost:5084')

$ErrorActionPreference = 'Stop'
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

function Invoke-Upload([string]$base, [string]$controller, [string]$action, [string]$field, [string]$fileName, [byte[]]$content, [string]$token)
{
    # Windows PowerShell 5.1 has no -Form: the multipart body is built by hand (one file part).
    $boundary = "----e2e$([guid]::NewGuid().ToString('N'))"
    $head = [Text.Encoding]::ASCII.GetBytes("--$boundary`r`nContent-Disposition: form-data; name=`"$field`"; filename=`"$fileName`"`r`nContent-Type: application/octet-stream`r`n`r`n")
    $tail = [Text.Encoding]::ASCII.GetBytes("`r`n--$boundary--`r`n")
    $body = New-Object byte[] ($head.Length + $content.Length + $tail.Length)
    [Array]::Copy($head, 0, $body, 0, $head.Length); [Array]::Copy($content, 0, $body, $head.Length, $content.Length); [Array]::Copy($tail, 0, $body, $head.Length + $content.Length, $tail.Length)
    try
    {
        $response = Invoke-WebRequest -Uri "$base/api/v1/$controller/$action" -Method Post -Headers @{ Authorization = "Bearer $token" } -Body $body -ContentType "multipart/form-data; boundary=$boundary" -UseBasicParsing
        return ConvertTo-Answer ([int]$response.StatusCode) $response.Content
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        return ConvertTo-Answer ([int]$failure.StatusCode) ((New-Object System.IO.StreamReader($failure.GetResponseStream())).ReadToEnd())
    }
}

function Invoke-Download([string]$base, [string]$controller, [string]$action, [string]$query, [string]$token)
{
    try
    {
        $response = Invoke-WebRequest -Uri "$base/api/v1/$controller/$action$query" -Method Get -Headers @{ Authorization = "Bearer $token" } -UseBasicParsing
        return [pscustomobject]@{ Status = [int]$response.StatusCode; ContentType = [string]$response.Headers['Content-Type']; Bytes = [byte[]]$response.Content }
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        return [pscustomobject]@{ Status = [int]$failure.StatusCode; ContentType = ''; Bytes = [byte[]]@() }
    }
}

function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}

function Get-Tiles($data) { return (@($data.tiles) | ForEach-Object { "$($_.featureId):$($_.total)" }) -join ' ' }
#endregion

$tag = "e13a$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passOther = New-Password
$mail = @{ admin = "$tag.admin$domain"; admin2 = "$tag.admin2$domain"; viewer = "$tag.viewer$domain"; member = "$tag.member$domain"; outsider = "$tag.outsider$domain"; pastor = "$tag.pastor$domain" }
[byte[]]$png = @(0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A) + (1..64 | ForEach-Object { [byte]($_ % 256) })
$bannerId = 0
$tokens = @{}

try
{
    #region Setup
    $setup = @"
DECLARE @StateId int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id);
DECLARE @Today date = CAST(SYSDATETIME() AS date);
DECLARE @pa varbinary(512), @po varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pa OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passOther', @PasswordEncrypted = @po OUTPUT;
INSERT INTO dbo.Diocese (Code, Name, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Email, Mobile)
VALUES (N'$tag', N'E2E Diocese $tag', '1900-01-01', '1900-01-01', N'1 Cathedral Way', N'Testopolis', @StateId, N'10000', 1, N'$tag.diocese$domain', N'5550000000');
DECLARE @DioceseId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Vicariate (DioceseId, Code, Name, StartedOn, EstablishedOn, Mobile, Email) VALUES (@DioceseId, N'$tag', N'E2E Vicariate $tag', '1950-01-01', '1950-01-01', N'5550000001', N'$tag.vic$domain');
DECLARE @VicariateId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, VicariateId, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag', N'E2E Parish $tag', N'Saint Test', @VicariateId, '1960-01-01', '1965-06-01', N'1 Test Street', N'Testville', @StateId, N'12345', 1, N'5551234567', N'$tag.parish$domain');
DECLARE @ParishId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag-2', N'E2E Parish Two $tag', N'Saint Other', '2000-01-01', '2000-01-01', N'9 Other Street', N'Otherville', @StateId, N'12346', 1, N'5559876543', N'$tag.parish2$domain');
DECLARE @Parish2Id int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, @ParishId, N'$tag-M', N'E2E Mission $tag', N'Saint Mission', '2001-01-01', '2001-01-01', N'5 Mission Road', N'Testville', @StateId, N'12345', 1, N'5551234500', N'$tag.mission$domain');
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E Viewer $tag', 2, 0, @ParishId);
DECLARE @ViewerRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E Member $tag', 2, 0, @ParishId);
DECLARE @MemberRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E Outsider $tag', 2, 0, @ParishId);
DECLARE @OutsiderRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId,  N'$($mail.admin)',    @pa, N'E2E', N'Admin', 1, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)',   @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.viewer)',   @po, N'E2E', N'Viewer', @ViewerRoleId, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.member)',   @po, N'E2E', N'Member', @MemberRoleId, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.outsider)', @po, N'E2E', N'Outsider', @OutsiderRoleId, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.pastor)',   @po, N'Peter', N'Pastor', 6, 1, 0, 0, 0);
DECLARE @AdminId int = (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.admin)');
UPDATE dbo.Parish SET PastorId = (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.pastor)') WHERE Id = @ParishId;
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES
 (@ParishId, @ViewerRoleId, 1, 2),
 (@ParishId, @MemberRoleId, 1, 2), (@ParishId, @MemberRoleId, 5, 2), (@ParishId, @MemberRoleId, 40, 2), (@ParishId, @MemberRoleId, 21, 2), (@ParishId, @MemberRoleId, 18, 2),
 (@ParishId, @OutsiderRoleId, 5, 2);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, RegisteredOn, IsDeleted) VALUES
 (@ParishId, N'$tag-F1', N'One', N'1', N'$tag.f1$domain', N'1 St', N'T', N'1', 1, '2023-03-01', 0),
 (@ParishId, N'$tag-F2', N'Two', N'1', N'$tag.f2$domain', N'1 St', N'T', N'1', 1, '2023-04-01', 0),
 (@ParishId, N'$tag-F3', N'Three', N'1', N'$tag.f3$domain', N'1 St', N'T', N'1', 1, '2024-01-01', 1),
 (@Parish2Id, N'$tag-F4', N'Four', N'1', N'$tag.f4$domain', N'1 St', N'T', N'1', 1, '2024-01-01', 0);
DECLARE @FamilyId int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F1');
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, IsArchived, IsDeleted) VALUES
 (@ParishId, @FamilyId, N'$tag-M1', N'Anna', N'One', '1990-01-01', 1, 1, 1, N'5550001111', 1, 0, 0),
 (@ParishId, @FamilyId, N'$tag-M2', N'Ben', N'One', '1991-01-01', 0, 1, 1, N'5550001112', 1, 0, 0),
 (@ParishId, @FamilyId, N'$tag-M3', N'Cara', N'One', '1992-01-01', 1, 1, 1, N'5550001113', 1, 1, 0),
 (@ParishId, @FamilyId, N'$tag-M4', N'Dan', N'One', '1993-01-01', 0, 1, 1, N'5550001114', 1, 0, 1);
INSERT INTO Parish.MinistryKey (Kind) VALUES (2);
DECLARE @CouncilId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.MinistryKey (Kind) VALUES (2);
DECLARE @OldCouncilId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.MinistryKey (Kind) VALUES (1);
DECLARE @AssociationId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.Council (Id, ParishId, Name, EstablishedOn, IsActive, IsDeleted) VALUES (@CouncilId, @ParishId, N'$tag Council', '2020-01-01', 1, 0), (@OldCouncilId, @ParishId, N'$tag Old Council', '2010-01-01', 1, 1);
INSERT INTO Parish.MinistryMemberKey (Kind) VALUES (2);
DECLARE @Seat1 int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.MinistryMemberKey (Kind) VALUES (2);
DECLARE @Seat2 int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.CouncilMember (Id, CouncilId, PersonType, MemberId, ManagementRoleId, DateFrom, Status) VALUES
 (@Seat1, @CouncilId, 10, (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1'), 2, '2020-01-01', 1),
 (@Seat2, @CouncilId, 10, (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M2'), 8, '2020-01-01', 2);
INSERT INTO Parish.Association (Id, ParishId, Name, EstablishedOn, IsActive, IsDeleted) VALUES (@AssociationId, @ParishId, N'$tag Association', '2021-01-01', 1, 0);
INSERT INTO Parish.Institution (ParishId, Code, Name, IsManagedByParish, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email)
VALUES (@ParishId, N'$tag-I1', N'$tag School', 1, '1980-01-01', '1981-01-01', N'2 School Lane', N'Testville', N'12345', 1, N'5550002222', N'$tag.school$domain');
INSERT INTO dbo.Announcement (DioceseId, ParishId, Title, Content, DateFrom, DateTo, CreatedBy) VALUES (@DioceseId, @ParishId, N'$tag Feast', N'<p>Join us.</p>', DATEADD(DAY, -1, @Today), NULL, @AdminId);
INSERT INTO dbo.AnnouncementAudience (AnnouncementId, AudienceId) VALUES (CAST(SCOPE_IDENTITY() AS int), -1);
INSERT INTO Parish.ConnectCard (ParishId, TypeId, Name, DateFrom, DateTo, Content, CreatedBy) VALUES
 (@ParishId, 1, N'$tag Current For Members', DATEADD(DAY, -1, @Today), DATEADD(DAY, 5, @Today), N'Hello', @AdminId),
 (@ParishId, 1, N'$tag Expired For Members', DATEADD(DAY, -9, @Today), DATEADD(DAY, -1, @Today), N'Hello', @AdminId),
 (@ParishId, 1, N'$tag Current For Viewers', @Today, @Today, N'Hello', @AdminId);
INSERT INTO Parish.ConnectCardAudience (CardId, RoleId)
SELECT c.Id, CASE WHEN c.Name LIKE N'%For Viewers' THEN @ViewerRoleId ELSE @MemberRoleId END FROM Parish.ConnectCard AS c WHERE c.Name LIKE N'$tag %';
SELECT 1;
"@
    $null = Get-Scalar $setup

    $signIns = @()
    foreach ($who in @('admin', 'admin2', 'viewer', 'member', 'outsider'))
    {
        $password = if ($who -like 'admin*') { $passAdmin } else { $passOther }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'E13A-01' 'Setup: two administrators and three users of their own roles (Dashboard only; Dashboard with families, councils, announcements, connect cards; families only) sign in' '200 x5' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region E13A-02 rights
    $r0 = Invoke-Api $BaseUrl 'GET' 'Dashboard' 'GetDashboard' $null ''
    $r1 = Invoke-Api $BaseUrl 'GET' 'Dashboard' 'GetDashboard' $null $tokens.outsider
    $r2 = Invoke-Api $BaseUrl 'GET' 'Dashboard' 'GetDashboard' $null $tokens.viewer
    Add-Case 'E13A-02' 'Rights: no token; a role without the Dashboard right; Read Only on the Dashboard' '401; 403; 200 Data retrieved successfully.' "$($r0.Status); $($r1.Status); $($r2.Status) $($r2.Message)" ($r0.Status -eq 401 -and $r1.Status -eq 403 -and $r2.Status -eq 200 -and $r2.Message -eq 'Data retrieved successfully.')
    #endregion

    #region E13A-03 the administrator's dashboard
    $a = Invoke-Api $BaseUrl 'GET' 'Dashboard' 'GetDashboard' $null $tokens.admin
    $p = $a.Data.parish
    $header = "$($p.parishName) | $($p.patron) | $($p.vicariateName) | $($p.dioceseName) | $($p.pastorName) | $($p.pastorEmail) | $($p.establishedOn.Substring(0, 10))"
    $expectedHeader = "E2E Parish $tag | Saint Test | E2E Vicariate $tag | E2E Diocese $tag | Peter Pastor | $($mail.pastor) | 1965-06-01"
    Add-Case 'E13A-03' 'Administrator: the parish header with the vicariate, the diocese and the pastor; no file name sent' $expectedHeader "$header$(if ($a.Raw -like '*logoFileName*') { ' | logoFileName sent' })" ($a.Status -eq 200 -and $header -eq $expectedHeader -and $a.Raw -notlike '*logoFileName*')
    #endregion

    #region E13A-04 the figures
    $tiles = Get-Tiles $a.Data
    Add-Case 'E13A-04' 'Administrator: every figure, live rows of the parish only (a deleted family, an archived and a deleted member, a deleted council and parish two left out), in the page order' '34:1 5:2 6:2 40:1 42:1 43:0 100:1' $tiles ($tiles -eq '34:1 5:2 6:2 40:1 42:1 43:0 100:1')
    #endregion

    #region E13A-05 sections by role
    $acc = $a.Data.access
    $min = (@($a.Data.ministries) | ForEach-Object { "$($_.kind):$($_.name):$($_.memberCount)" }) -join ', '
    $ins = (@($a.Data.institutions) | ForEach-Object { $_.name }) -join ', '
    $adminText = "access $($acc.canReadAnnouncements) $($acc.canReadConnectCards) $($acc.canReadCouncils) $($acc.canReadAssociations) $($acc.canReadInstitutions); $min; $ins"
    $adminExpected = "access True True True True True; 1:$tag Council:1, 2:$tag Association:0; $tag School"
    $v = $r2.Data
    $viewerText = "access $($v.access.canReadAnnouncements) $($v.access.canReadConnectCards) $($v.access.canReadCouncils) $($v.access.canReadAssociations) $($v.access.canReadInstitutions); tiles $(@($v.tiles).Count); cards $(@($v.connectCards).Count); announcements $(@($v.announcements).Count); ministries $(@($v.ministries).Count); institutions $(@($v.institutions).Count); header $($v.parish.parishName)"
    $viewerExpected = "access False False False False False; tiles 0; cards 0; announcements 0; ministries 0; institutions 0; header E2E Parish $tag"
    $m = Invoke-Api $BaseUrl 'GET' 'Dashboard' 'GetDashboard' $null $tokens.member
    $memberText = "tiles $(Get-Tiles $m.Data); ministries $((@($m.Data.ministries) | ForEach-Object { "$($_.kind):$($_.memberCount)" }) -join ' '); institutions $(@($m.Data.institutions).Count)"
    Add-Case 'E13A-05' 'Sections by role: the administrator every section (the council counts its active member only); Dashboard only: the header and nothing else; the member role: the families and councils figures and the councils only' "$adminExpected || $viewerExpected || tiles 5:2 40:1; ministries 1:1; institutions 0" "$adminText || $viewerText || $memberText" ($adminText -eq $adminExpected -and $viewerText -eq $viewerExpected -and $memberText -eq 'tiles 5:2 40:1; ministries 1:1; institutions 0')
    #endregion

    #region E13A-06 connect cards and announcements
    $adminCards = (@($a.Data.connectCards) | ForEach-Object { $_.name.Replace("$tag ", '') } | Sort-Object) -join ', '
    $memberCards = (@($m.Data.connectCards) | ForEach-Object { $_.name.Replace("$tag ", '') }) -join ', '
    $memberNews = (@($m.Data.announcements) | ForEach-Object { $_.title.Replace("$tag ", '') }) -join ', '
    $text = "admin: $adminCards; member: $memberCards; member news: $memberNews"
    Add-Case 'E13A-06' 'Connect cards current today only (the administrator every card, the member role those addressed to it; the viewer role has no right) and the current announcements addressed to All' 'admin: Current For Members, Current For Viewers; member: Current For Members; member news: Feast' $text ($text -eq 'admin: Current For Members, Current For Viewers; member: Current For Members; member news: Feast')
    #endregion

    #region E13A-07 banners
    $up = Invoke-Upload $BaseUrl 'ParishSetting' 'SaveBanner' 'image' 'E2E Banner.png' $png $tokens.admin
    $bannerId = [int]$up.Data
    $vb = Invoke-Api $BaseUrl 'GET' 'Dashboard' 'GetDashboard' $null $tokens.viewer
    $listed = (@($vb.Data.banners) | ForEach-Object { "$($_.id)=$($_.originalFileName)" }) -join ', '
    $d1 = Invoke-Download $BaseUrl 'Dashboard' 'GetDashboardBanner' "?id=$bannerId" $tokens.viewer
    $d2 = Invoke-Download $BaseUrl 'Dashboard' 'GetDashboardBanner' "?id=$bannerId" $tokens.admin2
    $d3 = Invoke-Download $BaseUrl 'ParishSetting' 'GetBanner' "?id=$bannerId" $tokens.viewer
    $same = ($d1.Bytes.Length -eq $png.Length) -and (@(Compare-Object $d1.Bytes $png -SyncWindow 0).Count -eq 0)
    $text = "upload $($up.Status); listed $listed; viewer $($d1.Status) $($d1.ContentType) same=$same; parish two $($d2.Status); settings page right $($d3.Status)"
    Add-Case 'E13A-07' 'Banners: listed on the dashboard and read with the Dashboard right only (the image itself); not for another parish; the General Settings action still needs its own right' "upload 201; listed $bannerId=E2E Banner.png; viewer 200 image/png same=True; parish two 404; settings page right 403" $text ($text -eq "upload 201; listed $bannerId=E2E Banner.png; viewer 200 image/png same=True; parish two 404; settings page right 403")
    #endregion
}
finally
{
    #region Cleanup
    if ($bannerId -gt 0 -and $tokens.admin) { $null = Invoke-Api $BaseUrl 'DELETE' 'ParishSetting' 'DeleteBanner' $null $tokens.admin "?id=$bannerId" }
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DECLARE @Ministries TABLE (Id int PRIMARY KEY);
DECLARE @Seats TABLE (Id int PRIMARY KEY);
INSERT INTO @Ministries (Id) SELECT x.Id FROM Parish.Council AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId
UNION SELECT x.Id FROM Parish.Association AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
INSERT INTO @Seats (Id) SELECT cm.Id FROM Parish.CouncilMember AS cm WHERE cm.CouncilId IN (SELECT Id FROM @Ministries);
DELETE FROM Parish.CouncilMember WHERE Id IN (SELECT Id FROM @Seats);
DELETE FROM Parish.Council WHERE Id IN (SELECT Id FROM @Ministries);
DELETE FROM Parish.Association WHERE Id IN (SELECT Id FROM @Ministries);
DELETE FROM Parish.MinistryMemberKey WHERE Id IN (SELECT Id FROM @Seats);
DELETE FROM Parish.MinistryKey WHERE Id IN (SELECT Id FROM @Ministries);
DELETE x FROM Parish.Institution AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE a FROM Parish.ConnectCardAudience AS a INNER JOIN Parish.ConnectCard AS c ON c.Id = a.CardId INNER JOIN dbo.Parish AS p ON p.Id = c.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.ConnectCard AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE aa FROM dbo.AnnouncementAudience AS aa INNER JOIN dbo.Announcement AS a ON a.Id = aa.AnnouncementId WHERE a.DioceseId = @DioceseId;
DELETE FROM dbo.Announcement WHERE DioceseId = @DioceseId;
DELETE x FROM Parish.Member AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.Family AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.BannerImage AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @DioceseId;
UPDATE dbo.Parish SET PastorId = NULL WHERE DioceseId = @DioceseId;
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Vicariate WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.Family WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.Member WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.Council WHERE Name LIKE N'$tag%')
     + (SELECT COUNT(*) FROM Parish.ConnectCard WHERE Name LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.Announcement WHERE Title LIKE N'$tag%') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'E13A-99' 'Cleanup: the banner through the API, then the test diocese, vicariate, parishes, roles, rights, people, ministries, institution, announcement, cards and accounts' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$results | Where-Object { $_.Status -ne 'Pass' } | Format-List Id, Expected, Actual | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
