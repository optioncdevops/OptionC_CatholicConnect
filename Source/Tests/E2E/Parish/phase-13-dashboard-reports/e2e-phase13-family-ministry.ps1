# End-to-end checks of Parish phase 13 step C (the family statistics, the ministry members report and the parish ministries report) against a running Parish
# API and the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase13-family-ministry.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with a parish, its mission parish and a second parish, two administrators, two roles (Read Only on the three reports;
# Family Statistics only) with one user each, four families of 2023 to 2025 (new, made inactive, deleted, transferred out), members (three named ones and
# 2,001 generated ones), two associations and a council of the parish (one association with the 2,001 members) and an association of the second parish (e-mails
# ending @e2e.catholicconnect.local, random passwords generated here), and removes everything it created in the finally block. No existing row is changed.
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

function Invoke-Download([string]$base, [string]$controller, [string]$action, [string]$query, [string]$token)
{
    try
    {
        $response = Invoke-WebRequest -Uri "$base/api/v1/$controller/$action$query" -Method Get -Headers @{ Authorization = "Bearer $token" } -UseBasicParsing
        return [pscustomobject]@{ Status = [int]$response.StatusCode; ContentType = [string]$response.Headers['Content-Type']; Bytes = [byte[]]$response.Content; Message = '' }
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        $raw = (New-Object System.IO.StreamReader($failure.GetResponseStream())).ReadToEnd()
        $message = ''
        try { $message = ($raw | ConvertFrom-Json).statusMessage } catch { $message = '' }
        return [pscustomobject]@{ Status = [int]$failure.StatusCode; ContentType = ''; Bytes = [byte[]]@(); Message = $message }
    }
}

function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}

# The months 1, 2, 3, 5 and 7 as "month=new/active/inactive/deleted/transferred".
function Get-Months($statistics)
{
    return (@($statistics.months) | Where-Object { $_.monthNumber -in 1, 2, 3, 5, 7 } | ForEach-Object { "$($_.monthNumber)=$($_.newFamilies)/$($_.activeFamilies)/$($_.inactiveFamilies)/$($_.deletedFamilies)/$($_.transferredFamilies)" }) -join ' '
}
#endregion

$tag = "e13c$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passOther = New-Password
$mail = @{ admin = "$tag.admin$domain"; admin2 = "$tag.admin2$domain"; viewer = "$tag.viewer$domain"; outsider = "$tag.outsider$domain" }
$tokens = @{}

try
{
    #region Setup
    $setup = @"
DECLARE @StateId int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id);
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
VALUES (@DioceseId, @ParishId, N'$tag-m', N'E2E Mission $tag', N'Saint Mission', '1990-01-01', '1990-01-01', N'5 Mission Road', N'Testville', @StateId, N'12345', 1, N'5551234568', N'$tag.mission$domain');
DECLARE @MissionId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag-2', N'E2E Parish Two $tag', N'Saint Other', '2000-01-01', '2000-01-01', N'9 Other Street', N'Otherville', @StateId, N'12346', 1, N'5559876543', N'$tag.parish2$domain');
DECLARE @Parish2Id int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E Viewer $tag', 2, 0, @ParishId);
DECLARE @ViewerRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E Outsider $tag', 2, 0, @ParishId);
DECLARE @OutsiderRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId,  N'$($mail.admin)',    @pa, N'E2E', N'Admin', 1, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)',   @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.viewer)',   @po, N'E2E', N'Viewer', @ViewerRoleId, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.outsider)', @po, N'E2E', N'Outsider', @OutsiderRoleId, 1, 0, 0, 1);
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES
 (@ParishId, @ViewerRoleId, 73, 2), (@ParishId, @ViewerRoleId, 95, 2), (@ParishId, @ViewerRoleId, 97, 2),
 (@ParishId, @OutsiderRoleId, 73, 2);
INSERT INTO Parish.Family (ParishId, MissionParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, RegisteredOn, IsActive, InactiveOn, IsDeleted, DeletedAt) VALUES
 (@ParishId, NULL, N'$tag-F1', N'Alpha', N'5550001000', N'$tag.f1$domain', N'1 St', N'Testville', N'1', 1, '2025-01-10', 1, NULL, 0, NULL),
 (@ParishId, @MissionId, N'$tag-F2', N'Beta', N'5550002000', N'$tag.f2$domain', N'2 St', N'Testville', N'1', 1, '2024-06-01', 0, '2025-03-15', 0, NULL),
 (@ParishId, NULL, N'$tag-F3', N'Gamma', N'5550003000', N'$tag.f3$domain', N'3 St', N'Testville', N'1', 1, '2025-02-20', 1, NULL, 1, '2025-05-05T10:00:00'),
 (@Parish2Id, NULL, N'$tag-F4', N'Delta', N'5550004000', N'$tag.f4$domain', N'4 St', N'Otherville', N'1', 1, '2023-04-01', 1, NULL, 0, NULL);
DECLARE @F1 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F1');
DECLARE @F4 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F4');
INSERT INTO Parish.FamilyTransfer (FamilyId, FromParishId, FromMissionParishId, ToParishId, ToMissionParishId, PastorFeedback, TransferredAt)
VALUES (@F4, @ParishId, NULL, @Parish2Id, NULL, N'Moved away.', '2025-07-07T09:00:00');
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId) VALUES
 (@ParishId, @F1, N'$tag-M1', N'Ann', N'Alpha', '1980-01-01', 1, 1, 1, N'5550001111', 1),
 (@ParishId, @F1, N'$tag-M2', N'Bob', N'Beta', '1981-01-01', 0, 1, 1, N'5550001112', 1),
 (@ParishId, @F1, N'$tag-M3', N'Gia', N'Gamma', '1982-01-01', 1, 1, 1, N'5550001113', 1),
 (@Parish2Id, @F4, N'$tag-O1', N'Oto', N'Other', '1983-01-01', 0, 1, 1, N'5550004111', 1);
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId)
SELECT TOP (2001) @ParishId, @F1, N'$tag-X' + CAST(ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS nvarchar(10)), N'Bulk', N'Zulu', '2000-03-03', 0, 1, 1, N'5550002222', 1
FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b;
DECLARE @M1 int = (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1'), @M2 int = (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M2'),
        @M3 int = (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M3'), @O1 int = (SELECT Id FROM Parish.Member WHERE Code = N'$tag-O1');
INSERT INTO Parish.MinistryKey (Kind) VALUES (1); DECLARE @A1 int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.MinistryKey (Kind) VALUES (1); DECLARE @A2 int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.MinistryKey (Kind) VALUES (2); DECLARE @C1 int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.MinistryKey (Kind) VALUES (1); DECLARE @AO int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.Association (Id, ParishId, Name, EstablishedOn) VALUES (@A1, @ParishId, N'Youth Group', '2020-01-01'), (@A2, @ParishId, N'Bulk Group', '2021-01-01'), (@AO, @Parish2Id, N'Outside Group', '2020-01-01');
INSERT INTO Parish.Council (Id, ParishId, Name, EstablishedOn, IsActive) VALUES (@C1, @ParishId, N'Finance Council', '2019-05-01', 0);
DECLARE @K TABLE (Id int NOT NULL);
INSERT INTO Parish.MinistryMemberKey (Kind) OUTPUT inserted.Id INTO @K (Id) VALUES (1), (1), (1);
INSERT INTO Parish.AssociationMember (Id, AssociationId, PersonType, MemberId, ManagementRoleId, DateFrom, DateTo, Status)
SELECT k.Id, CASE k.n WHEN 3 THEN @AO ELSE @A1 END, 10, CASE k.n WHEN 1 THEN @M1 WHEN 2 THEN @M2 ELSE @O1 END, CASE k.n WHEN 2 THEN 2 ELSE 1 END, '2021-02-01',
       CASE k.n WHEN 2 THEN CAST('2022-02-01' AS date) END, CASE k.n WHEN 2 THEN 3 ELSE 1 END
FROM (SELECT Id, ROW_NUMBER() OVER (ORDER BY Id) AS n FROM @K) AS k;
DELETE FROM @K;
INSERT INTO Parish.MinistryMemberKey (Kind) OUTPUT inserted.Id INTO @K (Id) VALUES (2);
INSERT INTO Parish.CouncilMember (Id, CouncilId, PersonType, MemberId, ManagementRoleId, DateFrom, Status) SELECT Id, @C1, 10, @M3, 1, '2020-01-01', 1 FROM @K;
DELETE FROM @K;
INSERT INTO Parish.MinistryMemberKey (Kind) OUTPUT inserted.Id INTO @K (Id) SELECT TOP (2001) 1 FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b;
INSERT INTO Parish.AssociationMember (Id, AssociationId, PersonType, MemberId, ManagementRoleId, DateFrom, Status)
SELECT k.Id, @A2, 10, x.Id, 2, '2021-02-01', 1
FROM (SELECT Id, ROW_NUMBER() OVER (ORDER BY Id) AS n FROM @K) AS k
     INNER JOIN (SELECT Id, ROW_NUMBER() OVER (ORDER BY Id) AS n FROM Parish.Member WHERE Code LIKE N'$tag-X%') AS x ON x.n = k.n;
SELECT 1;
"@
    $null = Get-Scalar $setup
    $ids = Invoke-Sql "SELECT CONCAT((SELECT Id FROM dbo.Parish WHERE Code = N'$tag'), '|', (SELECT Id FROM dbo.Parish WHERE Code = N'$tag-m'), '|', (SELECT Id FROM dbo.Parish WHERE Code = N'$tag-2'), '|', (SELECT a.Id FROM Parish.Association AS a INNER JOIN dbo.Parish AS p ON p.Id = a.ParishId WHERE p.Code = N'$tag' AND a.Name = N'Youth Group'), '|', (SELECT a.Id FROM Parish.Association AS a INNER JOIN dbo.Parish AS p ON p.Id = a.ParishId WHERE p.Code = N'$tag' AND a.Name = N'Bulk Group'), '|', (SELECT a.Id FROM Parish.Association AS a INNER JOIN dbo.Parish AS p ON p.Id = a.ParishId WHERE p.Code = N'$tag-2'))" | Where-Object { $_ -and $_.Trim() } | Select-Object -Last 1
    $parishId, $missionId, $parish2Id, $youthId, $bulkId, $outsideId = $ids.Trim().Split('|')

    $signIns = @()
    foreach ($who in @('admin', 'admin2', 'viewer', 'outsider'))
    {
        $password = if ($who -like 'admin*') { $passAdmin } else { $passOther }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'E13C-01' 'Setup: two administrators, a Read Only role on the three reports and a Family Statistics only role sign in' '200 x4' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region E13C-02 rights
    $r0 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'GetFamilyStatisticsOptions' $null ''
    $r1 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'GetFamilyStatistics' $null $tokens.outsider '?year=2025'
    $r2 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'GetMinistryMembers' $null $tokens.outsider '?kind=1'
    $r3 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'GetMinistries' $null $tokens.outsider ''
    $r4 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'GetMinistryMembers' $null $tokens.viewer '?kind=1'
    $r5 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'GetMinistries' $null $tokens.viewer ''
    $text = "$($r0.Status); $($r1.Status); $($r2.Status); $($r3.Status); $($r4.Status); $($r5.Status)"
    Add-Case 'E13C-02' 'Rights: no token; the Family Statistics only role on the statistics, the ministry members and the ministries; Read Only on the two ministry reports' '401; 200; 403; 403; 200; 200' $text ($text -eq '401; 200; 403; 403; 200; 200')
    #endregion

    #region E13C-03 options
    $o = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'GetFamilyStatisticsOptions' $null $tokens.admin
    $years = @($o.Data.years)
    $thisYear = (Get-Date).ToUniversalTime().Year
    $text = "years $($years[0]) to $($years[-1]) ($($years.Count)); churches $((@($o.Data.churches) | ForEach-Object { $_.name }) -join ' / ')"
    $expected = "years $thisYear to 1960 ($($thisYear - 1960 + 1)); churches E2E Parish $tag / E2E Mission $tag"
    Add-Case 'E13C-03' 'Options: the years from the parish start date to this year, latest first; the parish before its mission parish' $expected $text ($text -eq $expected)
    #endregion

    #region E13C-04 statistics of every family
    $s1 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'GetFamilyStatistics' $null $tokens.admin '?year=2025'
    $text = "$($s1.Status) months $(@($s1.Data.months).Count) church '$($s1.Data.churchName)': $(Get-Months $s1.Data)"
    $expected = "200 months 12 church '': 1=1/2/0/0/0 2=1/3/0/0/0 3=0/2/1/0/0 5=0/1/0/1/0 7=0/1/0/0/1"
    Add-Case 'E13C-04' 'Family statistics of 2025 for every family: new, active at the month end, made inactive, deleted and transferred out per month (the transfer counted in its own year)' $expected $text ($text -eq $expected)
    #endregion

    #region E13C-05 church filter and validation
    $s2 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'GetFamilyStatistics' $null $tokens.admin "?year=2025&churchId=$parishId"
    $s3 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'GetFamilyStatistics' $null $tokens.admin "?year=2025&churchId=$missionId"
    $s4 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'GetFamilyStatistics' $null $tokens.admin "?year=2025&churchId=$parish2Id"
    $s5 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'GetFamilyStatistics' $null $tokens.admin '?year=1799'
    $s6 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'GetFamilyStatistics' $null $tokens.admin "?year=$thisYear"
    $text = "main: $(Get-Months $s2.Data); mission $($s3.Data.churchName): $(Get-Months $s3.Data); parish two: $($s4.Status) $($s4.Message); 1799: $($s5.Status) $((@($s5.Body.errors) | ForEach-Object { $_.message }) -join ' '); this year months $(@($s6.Data.months).Count)"
    $expected = "main: 1=1/1/0/0/0 2=1/2/0/0/0 3=0/2/0/0/0 5=0/1/0/1/0 7=0/1/0/0/1; mission E2E Mission ${tag}: 1=0/1/0/0/0 2=0/1/0/0/0 3=0/0/1/0/0 5=0/0/0/0/0 7=0/0/0/0/0; parish two: 422 The Selected Mission Parish Is Not Valid For This Parish.; 1799: 400 Year Must Be Between 1800 And 2200.; this year months $((Get-Date).ToUniversalTime().Month)"
    Add-Case 'E13C-05' 'Church filter: the parish only (families without a mission parish), the mission parish, another parish refused; the year range; this year lists the months started' $expected $text ($text -eq $expected)
    #endregion

    #region E13C-06 ministry options
    $m1 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'GetMinistryOptions' $null $tokens.admin '?kind=1'
    $m2 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'GetMinistryOptions' $null $tokens.admin '?kind=2'
    $m3 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'GetMinistryOptions' $null $tokens.admin '?kind=3'
    $text = "associations $((@($m1.Data) | ForEach-Object { $_.name }) -join ' / '); councils $((@($m2.Data) | ForEach-Object { $_.name }) -join ' / '); kind 3: $($m3.Status)"
    $expected = 'associations Bulk Group / Youth Group; councils Finance Council; kind 3: 400'
    Add-Case 'E13C-06' 'Ministry options: the associations of the parish by name (not the other parish''s), the councils; an unknown kind refused by the model binder' $expected $text ($text -eq $expected)
    #endregion

    #region E13C-07 ministry members
    $g1 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'GetMinistryMembers' $null $tokens.admin "?kind=1&ministryId=$youthId"
    $g2 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'GetMinistryMembers' $null $tokens.admin '?kind=1&pageSize=5'
    $g3 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'GetMinistryMembers' $null $tokens.admin "?kind=1&ministryId=$outsideId"
    $g4 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'GetMinistryMembers' $null $tokens.admin '?kind=1&search=Bet'
    $g5 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'GetMinistryMembers' $null $tokens.admin '?kind=2'
    $rows = (@($g1.Data.items) | ForEach-Object { "$($_.personName):$($_.managementRoleName):$($_.status):$(if ($_.dateTo) { 'exit' })" }) -join ' / '
    $text = "youth: $rows; every association total $($g2.Data.totalCount); other parish's association total $($g3.Data.totalCount); search: $((@($g4.Data.items) | ForEach-Object { $_.personName }) -join ' '); councils: $((@($g5.Data.items) | ForEach-Object { "$($_.ministryName)=$($_.personName)" }) -join ' ')"
    $expected = "youth: Alpha, Ann:Director:1: / Beta, Bob:President:3:exit; every association total 2003; other parish's association total 0; search: Beta, Bob; councils: Finance Council=Gamma, Gia"
    Add-Case 'E13C-07' 'Ministry members: one association with the role, status and exit; every association of the kind; another parish''s association lists nothing (the legacy leak); the search; the councils' $expected $text ($text -eq $expected)
    #endregion

    #region E13C-08 parish ministries
    $p1 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'GetMinistries' $null $tokens.admin ''
    $p2 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'GetMinistries' $null $tokens.admin '?kind=2'
    $p3 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'GetMinistries' $null $tokens.admin '?kind=5'
    $text = "all: $((@($p1.Data.items) | ForEach-Object { "$($_.name):$($_.kind):$($_.directorNames):$($_.isActive):$($_.activeMemberCount)" }) -join ' / '); councils: $((@($p2.Data.items) | ForEach-Object { $_.name }) -join ' '); kind 5: $($p3.Status)"
    $expected = 'all: Bulk Group:1::True:2001 / Youth Group:1:Alpha, Ann:True:1 / Finance Council:2:Gamma, Gia:False:1; councils: Finance Council; kind 5: 400'
    Add-Case 'E13C-08' 'Parish Ministries: every kind (the kind, then the name) with the active directors, the status and the active member count; one kind; an unknown kind refused' $expected $text ($text -eq $expected)
    #endregion

    #region E13C-09 print
    $q1 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'PrintFamilyStatistics' $null $tokens.viewer "?year=2025&churchId=$missionId"
    $q2 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'PrintMinistryMembers' $null $tokens.viewer "?kind=1&ministryId=$youthId"
    $q3 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'PrintMinistries' $null $tokens.viewer '?kind=2'
    $text = "$($q1.Status) $($q1.Data.title) | $($q1.Data.filterLines -join ' / ') | rows $(@($q1.Data.rows).Count) || $($q2.Status) $($q2.Data.title) | $($q2.Data.filterLines -join ' / ') | rows $(@($q2.Data.rows).Count) by $($q2.Data.header.printedBy) || $($q3.Status) $($q3.Data.title) | $($q3.Data.filterLines -join ' / ')"
    $expected = "200 Family Statistics Report | Year: 2025 / Parish Or Mission Parish: E2E Mission $tag | rows 12 || 200 Ministry Members Report | Ministry Type: Association / Ministry: Youth Group | rows 2 by E2E Viewer || 200 Parish Ministries Report | Ministry Type: Council"
    Add-Case 'E13C-09' 'Print: the three reports with the title and the filter lines (Read Only is enough)' $expected $text ($text -eq $expected)
    #endregion

    #region E13C-10 export
    $x1 = Invoke-Download $BaseUrl 'ParishReport' 'ExportFamilyStatistics' '?year=2025' $tokens.viewer
    $x2 = Invoke-Download $BaseUrl 'ParishReport' 'ExportMinistryMembers' "?kind=1&ministryId=$bulkId" $tokens.viewer
    $x3 = Invoke-Download $BaseUrl 'ParishReport' 'ExportMinistries' '' $tokens.admin
    $zip = { param($bytes) $bytes.Length -gt 4 -and $bytes[0] -eq 0x50 -and $bytes[1] -eq 0x4B }
    $text = "statistics $($x1.Status) $($x1.ContentType) zip=$(& $zip $x1.Bytes); 2,001 members $($x2.Status) zip=$(& $zip $x2.Bytes); ministries $($x3.Status) zip=$(& $zip $x3.Bytes)"
    $expected = 'statistics 200 application/vnd.openxmlformats-officedocument.spreadsheetml.sheet zip=True; 2,001 members 200 zip=True; ministries 200 zip=True'
    Add-Case 'E13C-10' 'Export: the .xlsx workbooks of the statistics, of the 2,001 members of one association (above the print cap) and of the ministries' $expected $text ($text -eq $expected)
    #endregion

    #region E13C-11 limits and refusals
    $l1 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'PrintMinistryMembers' $null $tokens.admin "?kind=1&ministryId=$bulkId"
    $l2 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'PrintMinistryMembers' $null $tokens.admin "?kind=1&ministryId=$outsideId"
    $l3 = Invoke-Download $BaseUrl 'ParishReport' 'ExportMinistryMembers' "?kind=1&ministryId=$outsideId" $tokens.admin
    $l4 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'GetMinistryMembers' $null $tokens.admin '?kind=1&ministryId=0'
    $text = "print 2,001: $($l1.Status) $($l1.Message); print other parish's ministry: $($l2.Status) $($l2.Message); export it: $($l3.Status) $($l3.Message); ministry 0: $($l4.Status) $((@($l4.Body.errors) | ForEach-Object { $_.message }) -join ' ')"
    $expected = "print 2,001: 422 Too Many Rows To Print. Narrow The Filters Or Export To Excel.; print other parish's ministry: 404 No record found.; export it: 404 No record found.; ministry 0: 400 The Selected Ministry Is Not Valid."
    Add-Case 'E13C-11' 'Limits and refusals: a print above 2,000 rows refused with the API message; another parish''s ministry not found by the print and the export; an invalid ministry id' $expected $text ($text -eq $expected)
    #endregion

    #region E13C-12 parish scope
    $z1 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'GetFamilyStatisticsOptions' $null $tokens.admin2
    $z2 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'GetMinistries' $null $tokens.admin2 ''
    $z3 = Invoke-Api $BaseUrl 'GET' 'ParishReport' 'GetFamilyStatistics' $null $tokens.admin2 '?year=2025'
    $text = "churches $((@($z1.Data.churches) | ForEach-Object { $_.name }) -join ' / '); ministries $((@($z2.Data.items) | ForEach-Object { $_.name }) -join ' '); 2025: $(Get-Months $z3.Data)"
    $expected = "churches E2E Parish Two $tag; ministries Outside Group; 2025: 1=0/1/0/0/0 2=0/1/0/0/0 3=0/1/0/0/0 5=0/1/0/0/0 7=0/1/0/0/0"
    Add-Case 'E13C-12' 'Parish scope: the administrator of parish two sees only the own churches, ministries and families (the received family counts as active, not as transferred out)' $expected $text ($text -eq $expected)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DECLARE @Ministries TABLE (Id int NOT NULL PRIMARY KEY);
DECLARE @MemberKeys TABLE (Id int NOT NULL PRIMARY KEY);
INSERT INTO @Ministries (Id) SELECT g.Id FROM Parish.vw_Ministry AS g INNER JOIN dbo.Parish AS p ON p.Id = g.ParishId WHERE p.DioceseId = @DioceseId;
INSERT INTO @MemberKeys (Id) SELECT m.Id FROM Parish.vw_MinistryMember AS m WHERE m.MinistryId IN (SELECT Id FROM @Ministries);
DELETE FROM Parish.AssociationMember WHERE AssociationId IN (SELECT Id FROM @Ministries);
DELETE FROM Parish.CouncilMember WHERE CouncilId IN (SELECT Id FROM @Ministries);
DELETE FROM Parish.CommunityMember WHERE CommunityId IN (SELECT Id FROM @Ministries);
DELETE FROM Parish.MinistryMemberKey WHERE Id IN (SELECT Id FROM @MemberKeys);
DELETE FROM Parish.Association WHERE Id IN (SELECT Id FROM @Ministries);
DELETE FROM Parish.Council WHERE Id IN (SELECT Id FROM @Ministries);
DELETE FROM Parish.Community WHERE Id IN (SELECT Id FROM @Ministries);
DELETE FROM Parish.MinistryKey WHERE Id IN (SELECT Id FROM @Ministries);
DELETE t FROM Parish.FamilyTransfer AS t INNER JOIN dbo.Parish AS p ON p.Id = t.FromParishId WHERE p.DioceseId = @DioceseId;
UPDATE f SET HeadMemberId = NULL FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.Member AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.Family AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @DioceseId;
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId AND MainParishId IS NOT NULL;
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.Family WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.Member WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM @Ministries AS g WHERE EXISTS (SELECT 1 FROM Parish.MinistryKey AS k WHERE k.Id = g.Id))
     + (SELECT COUNT(*) FROM @MemberKeys AS m WHERE EXISTS (SELECT 1 FROM Parish.MinistryMemberKey AS k WHERE k.Id = m.Id)) AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'E13C-99' 'Cleanup: the test diocese, parishes, roles, rights, families, transfer, members, ministries with their members and keys, and accounts' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$results | Where-Object { $_.Status -ne 'Pass' } | Format-List Id, Expected, Actual | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
