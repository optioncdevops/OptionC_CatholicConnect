# End-to-end checks of Parish phase 14 step P14-C (the Parish 360 View, owner decision O5) against a running Parish API and the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase14-parish-360.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with a parish and a mission parish, a pastor, an administrator (role 1), a member (role 10 Member with the default rights
# of script 148, linked to a member of family A), a user of a parish role with Read Only on the 360 View and the baptism register only, a user of a parish role
# with the Dashboard only, families, members, register entries, a council and activities (e-mails ending @e2e.catholicconnect.local, random passwords generated
# here), and removes everything it created in the finally block. No existing row is changed.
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

function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}

function Get-Counts($data) { $c = $data.counts; return "$($c.missionParishes) $($c.families) $($c.members) $($c.councils) $($c.associations) $($c.communities) $($c.baseCommunities) $($c.programs) $($c.institutions)" }
function Get-Access($data) { $a = $data.access; return "$($a.canReadClergy) $($a.canReadClusters) $($a.canReadActivities) $($a.canReadBaptisms) $($a.canReadEucharists) $($a.canReadConfirmations) $($a.canReadMatrimonies) $($a.canReadAnointings) $($a.canReadFunerals)" }
function Get-Sacraments($data) { return (@($data.recentSacraments) | ForEach-Object { "$($_.featureId):$($_.name)" }) -join ', ' }
#endregion

$tag = "e14c$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passOther = New-Password
$mail = @{ admin = "$tag.admin$domain"; member = "$tag.member$domain"; reader = "$tag.reader$domain"; outsider = "$tag.outsider$domain"; pastor = "$tag.pastor$domain" }
$tokens = @{}

try
{
    #region Setup
    $setup = @"
DECLARE @StateId int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id);
DECLARE @Now datetime2(0) = CAST(SYSDATETIME() AS datetime2(0));
DECLARE @pa varbinary(512), @po varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pa OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passOther', @PasswordEncrypted = @po OUTPUT;
INSERT INTO dbo.Diocese (Code, Name, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Email, Mobile)
VALUES (N'$tag', N'E2E Diocese $tag', '1900-01-01', '1900-01-01', N'1 Cathedral Way', N'Testopolis', @StateId, N'10000', 1, N'$tag.diocese$domain', N'5550000000');
DECLARE @DioceseId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag', N'E2E Parish $tag', N'Saint Test', '1960-01-01', '1965-06-01', N'1 Test Street', N'Testville', @StateId, N'12345', 1, N'5551234567', N'$tag.parish$domain');
DECLARE @ParishId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, @ParishId, N'$tag-M', N'E2E Mission $tag', N'Saint Mission', '2001-01-01', '2001-01-01', N'5 Mission Road', N'Testville', @StateId, N'12345', 1, N'5551234500', N'$tag.mission$domain');
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E Reader $tag', 2, 0, @ParishId);
DECLARE @ReaderRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E Outsider $tag', 2, 0, @ParishId);
DECLARE @OutsiderRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId, N'$($mail.admin)',    @pa, N'E2E', N'Admin', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId, N'$($mail.member)',   @po, N'Mia', N'Alpha', 10, 1, 0, 0, 1),
 (@DioceseId, @ParishId, N'$($mail.reader)',   @po, N'E2E', N'Reader', @ReaderRoleId, 1, 0, 0, 1),
 (@DioceseId, @ParishId, N'$($mail.outsider)', @po, N'E2E', N'Outsider', @OutsiderRoleId, 1, 0, 0, 1),
 (@DioceseId, @ParishId, N'$($mail.pastor)',   @po, N'Peter', N'Pastor', 6, 1, 0, 0, 0);
DECLARE @MemberUserId int = (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.member)');
UPDATE dbo.Parish SET PastorId = (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.pastor)') WHERE Id = @ParishId;
INSERT INTO Parish.UserProfile (UserId, Mobile) VALUES ((SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.pastor)'), N'5559990001');
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES
 (@ParishId, @ReaderRoleId, 111, 2), (@ParishId, @ReaderRoleId, 9, 2),
 (@ParishId, @OutsiderRoleId, 1, 2);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, RegisteredOn) VALUES
 (@ParishId, N'$tag-FA', N'Alpha', N'1', N'$tag.fa$domain', N'1 St', N'T', N'1', 1, '2023-03-01'),
 (@ParishId, N'$tag-FB', N'Beta', N'1', N'$tag.fb$domain', N'1 St', N'T', N'1', 1, '2023-04-01');
DECLARE @FamilyA int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-FA');
DECLARE @FamilyB int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-FB');
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, IsArchived, UserId) VALUES
 (@ParishId, @FamilyA, N'$tag-M1', N'Mia', N'Alpha', '1990-01-01', 1, 1, 1, N'5550001111', 1, 0, @MemberUserId),
 (@ParishId, @FamilyA, N'$tag-M2', N'Ann', N'Alpha', '2020-01-01', 1, 1, 1, N'5550001112', 1, 0, NULL),
 (@ParishId, @FamilyB, N'$tag-M3', N'Bob', N'Beta', '2019-01-01', 0, 1, 1, N'5550001113', 1, 0, NULL),
 (@ParishId, @FamilyB, N'$tag-M4', N'Old', N'Beta', '1930-01-01', 0, 1, 1, N'5550001114', 1, 1, NULL);
INSERT INTO Parish.Baptism (ParishId, Code, MemberId, FirstName, LastName, Gender, FatherName, MotherName, BaptismName, BaptismDate, Place, MinisterName, GodfatherName) VALUES
 (@ParishId, N'$tag-B1', (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M2'), N'Ann', N'Alpha', 1, N'F', N'M', N'Ann', '2020-02-01', N'Church', N'Fr Zed', N'G'),
 (@ParishId, N'$tag-B2', (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M3'), N'Bob', N'Beta', 0, N'F', N'M', N'Bob', '2019-02-01', N'Church', N'Fr Zed', N'G'),
 (@ParishId, N'$tag-B3', NULL, N'Cy', N'Gamma', 0, N'F', N'M', N'Cy', '2024-01-01', N'Church', N'Fr Zed', N'G');
INSERT INTO Parish.Matrimony (ParishId, Code, GroomFirstName, GroomLastName, BrideFirstName, BrideLastName, MarriageDate, FirstWitnessName, SecondWitnessName, Place, MinisterName)
VALUES (@ParishId, N'$tag-X1', N'Gus', N'Groom', N'Bea', N'Bride', '2015-06-01', N'W1', N'W2', N'Church', N'Fr Zed');
INSERT INTO Parish.Funeral (ParishId, Code, FirstName, LastName, DateOfDeath, PlaceOfDeath, Place, BurialDate, MinisterName)
VALUES (@ParishId, N'$tag-D1', N'Old', N'Beta', '2025-10-01', N'Home', N'Church', '2025-10-04', N'Fr Zed');
INSERT INTO Parish.MinistryKey (Kind) VALUES (2);
DECLARE @CouncilId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.Council (Id, ParishId, Name, EstablishedOn, IsActive, IsDeleted) VALUES (@CouncilId, @ParishId, N'$tag Council', '2020-01-01', 1, 0);
INSERT INTO Parish.Activity (ParishId, ParentKind, ParentId, Title, StartsAt, IsDeleted) VALUES
 (@ParishId, 0, NULL, N'$tag Past Picnic', DATEADD(DAY, -3, @Now), 0),
 (@ParishId, 0, NULL, N'$tag Feast Day', DATEADD(DAY, 10, @Now), 0),
 (@ParishId, 2, @CouncilId, N'$tag Council Retreat', DATEADD(DAY, 5, @Now), 0),
 (@ParishId, 0, NULL, N'$tag Deleted Fair', DATEADD(DAY, 2, @Now), 1);
SELECT 1;
"@
    $null = Get-Scalar $setup

    $signIns = @()
    foreach ($who in @('admin', 'member', 'reader', 'outsider'))
    {
        $password = if ($who -eq 'admin') { $passAdmin } else { $passOther }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'E14C-01' 'Setup: an administrator (role 1), a member (role 10 defaults), a reader (360 View and Baptism Read Only) and a user with the Dashboard only sign in' '200 x4' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region E14C-02 rights
    $r0 = Invoke-Api $BaseUrl 'GET' 'Parish360' 'GetParish360' $null ''
    $r1 = Invoke-Api $BaseUrl 'GET' 'Parish360' 'GetParish360' $null $tokens.outsider
    $m = Invoke-Api $BaseUrl 'GET' 'Parish360' 'GetParish360' $null $tokens.member
    Add-Case 'E14C-02' 'Rights: no token; a role without the 360 View right; role 10 Member (Read Only by default, script 148)' '401; 403; 200 Data retrieved successfully.' "$($r0.Status); $($r1.Status); $($m.Status) $($m.Message)" ($r0.Status -eq 401 -and $r1.Status -eq 403 -and $m.Status -eq 200 -and $m.Message -eq 'Data retrieved successfully.')
    #endregion

    #region E14C-03 the administrator: header and counts
    $a = Invoke-Api $BaseUrl 'GET' 'Parish360' 'GetParish360' $null $tokens.admin
    $p = $a.Data.parish
    $header = "$($p.parishName) | $($p.patron) | $($p.dioceseName) | $($p.pastorName) | $($p.establishedOn.Substring(0, 10))"
    $expectedHeader = "E2E Parish $tag | Saint Test | E2E Diocese $tag | Peter Pastor | 1965-06-01"
    $counts = Get-Counts $a.Data
    Add-Case 'E14C-03' 'Administrator: the parish header (no file name sent) and the counts of live rows (the archived member left out)' "$expectedHeader || 1 2 3 1 0 0 0 0 0" "$header$(if ($a.Raw -like '*logoFileName*') { ' | logoFileName sent' }) || $counts" ($a.Status -eq 200 -and $header -eq $expectedHeader -and $a.Raw -notlike '*logoFileName*' -and $counts -eq '1 2 3 1 0 0 0 0 0')
    #endregion

    #region E14C-04 the administrator: every section
    $clergy = (@($a.Data.clergy) | ForEach-Object { "$($_.name)/$($_.roleName)" }) -join ', '
    $clusters = (@($a.Data.clusters) | ForEach-Object { $_.name }) -join ', '
    $sacraments = Get-Sacraments $a.Data
    $activities = (@($a.Data.upcomingActivities) | ForEach-Object { "$($_.title.Replace("$tag ", ''))/$($_.parentName.Replace("$tag ", '').Replace("E2E Parish $tag", 'Parish'))" }) -join ', '
    $text = "access $(Get-Access $a.Data); clergy $clergy; clusters $clusters; sacraments $sacraments; activities $activities"
    $expected = "access True True True True True True True True True; clergy Peter Pastor/Pastor; clusters E2E Mission $tag; sacraments 9:Cy Gamma, 9:Ann Alpha, 9:Bob Beta, 12:Gus Groom & Bea Bride, 15:Old Beta; activities Council Retreat/Council, Feast Day/Parish"
    Add-Case 'E14C-04' 'Administrator: every section: the pastor, the mission parish, the latest entries of each register (latest first), the next activities (past and deleted left out)' $expected $text ($text -eq $expected)
    #endregion

    #region E14C-05 role 10 member: counts, no names of the registers
    $text = "counts $(Get-Counts $m.Data); access $(Get-Access $m.Data); sacraments [$(Get-Sacraments $m.Data)]; clergy $(@($m.Data.clergy).Count); clusters $(@($m.Data.clusters).Count); activities $(@($m.Data.upcomingActivities).Count); names in answer $(if ($m.Raw -match 'Gamma|Beta|Groom') { 'yes' } else { 'no' })"
    $expected = 'counts 1 2 3 1 0 0 0 0 0; access True True True False False False False False False; sacraments []; clergy 1; clusters 1; activities 2; names in answer no'
    Add-Case 'E14C-05' 'Role 10 Member (defaults: Our Pastors, Cluster, Activities Read Only, no register): the counts, the clergy, the cluster and the activities; no register entry and no register name anywhere in the answer' $expected $text ($text -eq $expected)
    #endregion

    #region E14C-06 a role with the baptism register only
    $rd = Invoke-Api $BaseUrl 'GET' 'Parish360' 'GetParish360' $null $tokens.reader
    $text = "$($rd.Status); counts $(Get-Counts $rd.Data); access $(Get-Access $rd.Data); sacraments $(Get-Sacraments $rd.Data); clergy $(@($rd.Data.clergy).Count); clusters $(@($rd.Data.clusters).Count); activities $(@($rd.Data.upcomingActivities).Count)"
    $expected = '200; counts 1 2 3 1 0 0 0 0 0; access False False False True False False False False False; sacraments 9:Cy Gamma, 9:Ann Alpha, 9:Bob Beta; clergy 0; clusters 0; activities 0'
    Add-Case 'E14C-06' 'A parish role with Read Only on the 360 View and Baptism only: the counts and the baptisms; no marriage, funeral, clergy, cluster or activity' $expected $text ($text -eq $expected)
    #endregion

    #region E14C-07 the pastor's mobile is not sent to a parishioner (security review 2026-11-19)
    $ad = Invoke-Api $BaseUrl 'GET' 'Dashboard' 'GetDashboard' $null $tokens.admin
    $md = Invoke-Api $BaseUrl 'GET' 'Dashboard' 'GetDashboard' $null $tokens.member
    $text = "360 admin $($a.Data.parish.pastorMobile) $($a.Data.parish.pastorEmail); 360 member [$($m.Data.parish.pastorMobile)] $($m.Data.parish.pastorEmail) $($m.Data.parish.mobile); dashboard admin $($ad.Status) $($ad.Data.parish.pastorMobile); dashboard member $($md.Status) [$($md.Data.parish.pastorMobile)] $($md.Data.parish.pastorEmail); mobile in member answers $(if ($m.Raw -like '*5559990001*' -or $md.Raw -like '*5559990001*') { 'yes' } else { 'no' })"
    $expected = "360 admin 5559990001 $($mail.pastor); 360 member [] $($mail.pastor) 5551234567; dashboard admin 200 5559990001; dashboard member 200 [] $($mail.pastor); mobile in member answers no"
    Add-Case 'E14C-07' "The pastor's mobile: sent to the administrator in the 360 View and the Dashboard; blanked for role 10 Member in both (the pastor's e-mail and the parish's own phone stay)" $expected $text ($text -eq $expected)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DECLARE @Ministries TABLE (Id int PRIMARY KEY);
INSERT INTO @Ministries (Id) SELECT x.Id FROM Parish.Council AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.Activity AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE FROM Parish.Council WHERE Id IN (SELECT Id FROM @Ministries);
DELETE FROM Parish.MinistryKey WHERE Id IN (SELECT Id FROM @Ministries);
DELETE x FROM Parish.Baptism AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.Matrimony AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.Funeral AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.Member AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.Family AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @DioceseId;
UPDATE dbo.Parish SET PastorId = NULL WHERE DioceseId = @DioceseId;
DELETE up FROM Parish.UserProfile AS up INNER JOIN dbo.UserDetails AS u ON u.Id = up.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId AND MainParishId IS NOT NULL;
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.Family WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.Member WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.Baptism WHERE Code LIKE N'$tag%')
     + (SELECT COUNT(*) FROM Parish.Matrimony WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.Funeral WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.Activity WHERE Title LIKE N'$tag%')
     + (SELECT COUNT(*) FROM Parish.Council WHERE Name LIKE N'$tag%') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'E14C-99' 'Cleanup: the test diocese, parishes, roles, rights, people, register entries, council, activities and accounts' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$results | Where-Object { $_.Status -ne 'Pass' } | Format-List Id, Expected, Actual | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
