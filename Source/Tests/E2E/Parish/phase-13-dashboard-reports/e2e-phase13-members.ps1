# End-to-end checks of Parish phase 13 step B (the member reports and the member directory) against a running Parish API and the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase13-members.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with two parishes, a pastor and an associate pastor, two administrators, two roles (Read Only on the five reports;
# the Birthday Report only) with one user each, families, members (five named ones and 2,001 generated ones added on one day of 2001), notes, a religious man
# and a religious woman (e-mails ending @e2e.catholicconnect.local, random passwords generated here), and removes everything it created in the finally block.
# No existing row is changed.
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

function Get-Codes($page) { return (@($page.items) | ForEach-Object { $_.code.Replace("$tag-", '') }) -join ' ' }
#endregion

$tag = "e13b$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passOther = New-Password
$mail = @{ admin = "$tag.admin$domain"; admin2 = "$tag.admin2$domain"; viewer = "$tag.viewer$domain"; outsider = "$tag.outsider$domain"; pastor = "$tag.pastor$domain"; associate = "$tag.associate$domain" }
$tokens = @{}

try
{
    #region Setup
    $setup = @"
DECLARE @StateId int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id);
DECLARE @DesignationId int = (SELECT TOP (1) Id FROM dbo.Designation WHERE IsForReligious = 1 AND IsActive = 1 ORDER BY Id);
DECLARE @pa varbinary(512), @po varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pa OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passOther', @PasswordEncrypted = @po OUTPUT;
INSERT INTO dbo.Diocese (Code, Name, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Email, Mobile)
VALUES (N'$tag', N'E2E Diocese $tag', '1900-01-01', '1900-01-01', N'1 Cathedral Way', N'Testopolis', @StateId, N'10000', 1, N'$tag.diocese$domain', N'5550000000');
DECLARE @DioceseId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag', N'E2E Parish $tag', N'Saint Test', '1960-01-01', '1965-06-01', N'1 Test Street', N'Testville', @StateId, N'12345', 1, N'5551234567', N'$tag.parish$domain');
DECLARE @ParishId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag-2', N'E2E Parish Two $tag', N'Saint Other', '2000-01-01', '2000-01-01', N'9 Other Street', N'Otherville', @StateId, N'12346', 1, N'5559876543', N'$tag.parish2$domain');
DECLARE @Parish2Id int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E Viewer $tag', 2, 0, @ParishId);
DECLARE @ViewerRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E Outsider $tag', 2, 0, @ParishId);
DECLARE @OutsiderRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId,  N'$($mail.admin)',     @pa, N'E2E', N'Admin', 1, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)',    @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.viewer)',    @po, N'E2E', N'Viewer', @ViewerRoleId, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.outsider)',  @po, N'E2E', N'Outsider', @OutsiderRoleId, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.pastor)',    @po, N'Peter', N'Pastor', 6, 1, 0, 0, 0),
 (@DioceseId, @ParishId,  N'$($mail.associate)', @po, N'Alan', N'Associate', 11, 1, 0, 0, 0);
UPDATE dbo.Parish SET PastorId = (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.pastor)') WHERE Id = @ParishId;
INSERT INTO dbo.ParishClergy (ParishId, UserId, RoleId) SELECT @ParishId, Id, 11 FROM dbo.UserDetails WHERE Email = N'$($mail.associate)';
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES
 (@ParishId, @ViewerRoleId, 72, 2), (@ParishId, @ViewerRoleId, 74, 2), (@ParishId, @ViewerRoleId, 76, 2), (@ParishId, @ViewerRoleId, 77, 2), (@ParishId, @ViewerRoleId, 96, 2),
 (@ParishId, @OutsiderRoleId, 72, 2);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, RegisteredOn) VALUES
 (@ParishId, N'$tag-F1', N'Alpha', N'5550001000', N'$tag.f1$domain', N'1 St', N'Testville', N'1', 1, '2020-01-01'),
 (@ParishId, N'$tag-F2', N'Bulk', N'5550002000', N'$tag.f2$domain', N'2 St', N'Bulkville', N'1', 1, '2001-05-05'),
 (@Parish2Id, N'$tag-F9', N'Other', N'5550009000', N'$tag.f9$domain', N'9 St', N'Otherville', N'1', 1, '2020-01-01');
DECLARE @F1 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F1');
DECLARE @F2 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F2');
DECLARE @F9 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F9');
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, MaritalStatus, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, IsActive, IsArchived, CreatedAt) VALUES
 (@ParishId, @F1, N'$tag-M1', N'Ann', N'Alpha', '1980-12-25', 1, 2, 1, 1, N'5550001111', 1, 1, 0, '2026-02-10T10:00:00'),
 (@ParishId, @F1, N'$tag-M2', N'Bob', N'Beta', '1985-01-05', 0, 1, 1, 1, N'5550001112', 1, 1, 0, '2026-03-15T10:00:00'),
 (@ParishId, @F1, N'$tag-M3', N'Gia', N'Gamma', '1990-06-15', 1, 1, 1, 1, N'5550001113', 1, 1, 0, '2025-01-01T10:00:00'),
 (@ParishId, @F1, N'$tag-I1', N'Dan', N'Delta', '1970-12-28', 0, 2, 1, 1, N'5550001114', 1, 0, 0, '2025-06-01T10:00:00'),
 (@ParishId, @F1, N'$tag-A1', N'Eve', N'Echo', '1975-01-02', 1, 1, 1, 1, N'5550001115', 1, 1, 1, '2025-06-01T10:00:00'),
 (@Parish2Id, @F9, N'$tag-O1', N'Oto', N'Other', '1980-12-26', 0, 1, 1, 1, N'5550009111', 1, 1, 0, '2026-02-10T10:00:00');
UPDATE Parish.Family SET HeadMemberId = (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1') WHERE Id = @F1;
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedAt)
SELECT TOP (2001) @ParishId, @F2, N'$tag-X' + CAST(ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS nvarchar(10)), N'Bulk', N'Zulu', '2000-03-03', 0, 1, 1, N'5550002222', 1, '2001-05-05T10:00:00'
FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b;
INSERT INTO Parish.MemberNote (MemberId, NoteDate, Title, Notes, IsDeleted) VALUES
 ((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1'), '2026-04-01', N'Visit', N'Visited the family.', 0),
 ((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M2'), '2026-04-05', N'Call', N'Called about the choir.', 0),
 ((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M2'), '2026-04-03', N'Gone', N'A deleted note.', 1),
 ((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M3'), '2026-07-01', N'Later', N'Outside the range.', 0);
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, ParishId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId) VALUES
 (8, @DioceseId, @ParishId, N'Mark', N'Monk', '1960-01-01', @DesignationId, N'5550003001', N'$tag.rm$domain', N'3 Abbey Road', N'Testville', N'12345', 1),
 (9, @DioceseId, @ParishId, N'Mary', N'Nun', '1965-01-01', @DesignationId, N'5550003002', N'$tag.rw$domain', N'4 Convent Road', N'Testville', N'12345', 1);
SELECT 1;
"@
    $null = Get-Scalar $setup

    $signIns = @()
    foreach ($who in @('admin', 'admin2', 'viewer', 'outsider'))
    {
        $password = if ($who -like 'admin*') { $passAdmin } else { $passOther }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'E13B-01' 'Setup: two administrators, a Read Only role on the five reports and a Birthday Report only role sign in' '200 x4' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region E13B-02 rights
    $range = '?fromDate=2025-12-20&toDate=2026-01-10'
    $r0 = Invoke-Api $BaseUrl 'GET' 'MemberReport' 'GetBirthdays' $null '' $range
    $r1 = Invoke-Api $BaseUrl 'GET' 'MemberReport' 'GetBirthdays' $null $tokens.outsider $range
    $r2 = Invoke-Api $BaseUrl 'GET' 'MemberReport' 'GetRegisteredMembers' $null $tokens.outsider $range
    $r3 = Invoke-Api $BaseUrl 'GET' 'DirectoryReport' 'GetDirectory' $null $tokens.outsider '?type=1'
    $r4 = Invoke-Api $BaseUrl 'GET' 'MemberReport' 'GetMemberNotes' $null $tokens.viewer $range
    $r5 = Invoke-Api $BaseUrl 'GET' 'DirectoryReport' 'GetDirectory' $null $tokens.viewer '?type=6'
    $text = "$($r0.Status); $($r1.Status); $($r2.Status); $($r3.Status); $($r4.Status); $($r5.Status)"
    Add-Case 'E13B-02' 'Rights: no token; the Birthday Report only role on the birthdays, the member statistics and the directory; Read Only on the notes and the directory' '401; 200; 403; 403; 200; 200' $text ($text -eq '401; 200; 403; 403; 200; 200')
    #endregion

    #region E13B-03 birthdays
    $b1 = Invoke-Api $BaseUrl 'GET' 'MemberReport' 'GetBirthdays' $null $tokens.admin "$range&pageSize=50"
    $b2 = Invoke-Api $BaseUrl 'GET' 'MemberReport' 'GetBirthdays' $null $tokens.admin '?fromDate=2026-01-01&toDate=2026-12-31&pageSize=5'
    $b3 = Invoke-Api $BaseUrl 'GET' 'MemberReport' 'GetBirthdays' $null $tokens.admin '?fromDate=2026-06-01&toDate=2026-06-30'
    $text = "cross year: $(Get-Codes $b1.Data) total $($b1.Data.totalCount); full year total $($b2.Data.totalCount); june: $(Get-Codes $b3.Data)"
    Add-Case 'E13B-03' 'Birthdays: a range across the new year in birthday order (inactive, archived and parish two left out); a whole year lists every active member; one month' 'cross year: M1 M2 total 2; full year total 2004; june: M3' $text ($text -eq 'cross year: M1 M2 total 2; full year total 2004; june: M3')
    #endregion

    #region E13B-04 registered members
    $g1 = Invoke-Api $BaseUrl 'GET' 'MemberReport' 'GetRegisteredMembers' $null $tokens.admin '?fromDate=2026-02-01&toDate=2026-03-31'
    $g2 = Invoke-Api $BaseUrl 'GET' 'MemberReport' 'GetRegisteredMembers' $null $tokens.admin '?fromDate=2026-02-10&toDate=2026-02-10'
    $first = @($g1.Data.items)[0]
    $text = "range: $(Get-Codes $g1.Data); one day: $(Get-Codes $g2.Data); city $($first.city); active $($first.isActive)"
    Add-Case 'E13B-04' 'Member Statistics: the members added in the range, latest first, with the family city; a one-day range includes the whole day' 'range: M2 M1; one day: M1; city Testville; active True' $text ($text -eq 'range: M2 M1; one day: M1; city Testville; active True')
    #endregion

    #region E13B-05 parish members
    $base5 = '?fromDate=2025-01-01&toDate=2026-12-31'
    $p1 = Invoke-Api $BaseUrl 'GET' 'MemberReport' 'GetParishMembers' $null $tokens.admin $base5
    $p2 = Invoke-Api $BaseUrl 'GET' 'MemberReport' 'GetParishMembers' $null $tokens.admin "$base5&gender=1"
    $p3 = Invoke-Api $BaseUrl 'GET' 'MemberReport' 'GetParishMembers' $null $tokens.admin "$base5&maritalStatus=2"
    $p4 = Invoke-Api $BaseUrl 'GET' 'MemberReport' 'GetParishMembers' $null $tokens.admin "$base5&birthFromDate=1979-01-01&birthToDate=1986-01-01"
    $p5 = Invoke-Api $BaseUrl 'GET' 'MemberReport' 'GetParishMembers' $null $tokens.admin "$base5&gender=0&sortBy=dateOfBirth&sortDescending=true"
    $text = "all: $(Get-Codes $p1.Data); female: $(Get-Codes $p2.Data); married: $(Get-Codes $p3.Data); born 1979-1985: $(Get-Codes $p4.Data); male by birth desc: $(Get-Codes $p5.Data)"
    $expected = 'all: M1 M2 I1 M3; female: M1 M3; married: M1 I1; born 1979-1985: M1 M2; male by birth desc: M2 I1'
    Add-Case 'E13B-05' 'Parish Member Report: every filter optional (all genders really all), gender, marital status, the date of birth range, a sort; the archived member left out' $expected $text ($text -eq $expected)
    #endregion

    #region E13B-06 member notes
    $n1 = Invoke-Api $BaseUrl 'GET' 'MemberReport' 'GetMemberNotes' $null $tokens.admin '?fromDate=2026-04-01&toDate=2026-04-30'
    $n2 = Invoke-Api $BaseUrl 'GET' 'MemberReport' 'GetMemberNotes' $null $tokens.admin '?fromDate=2026-04-01&toDate=2026-04-30&search=Vis'
    $text = "range: $((@($n1.Data.items) | ForEach-Object { $_.title }) -join ' '); search: $((@($n2.Data.items) | ForEach-Object { "$($_.title)=$($_.notes)" }) -join ' ')"
    Add-Case 'E13B-06' 'Member Notes: the live notes dated in the range, latest first (a deleted note and one outside the range left out); the search matches the title' 'range: Call Visit; search: Visit=Visited the family.' $text ($text -eq 'range: Call Visit; search: Visit=Visited the family.')
    #endregion

    #region E13B-07 directory
    $counts = @()
    foreach ($type in 1..6) { $d = Invoke-Api $BaseUrl 'GET' 'DirectoryReport' 'GetDirectory' $null $tokens.admin "?type=$type&pageSize=5"; $counts += "$type=$($d.Data.totalCount)" }
    $clergy = Invoke-Api $BaseUrl 'GET' 'DirectoryReport' 'GetDirectory' $null $tokens.admin '?type=5'
    $families = Invoke-Api $BaseUrl 'GET' 'DirectoryReport' 'GetDirectory' $null $tokens.admin '?type=6'
    $men = Invoke-Api $BaseUrl 'GET' 'DirectoryReport' 'GetDirectory' $null $tokens.admin '?type=3'
    $bad = Invoke-Api $BaseUrl 'GET' 'DirectoryReport' 'GetDirectory' $null $tokens.admin '?type=9'
    $text = "$($counts -join ' '); clergy $((@($clergy.Data.items) | ForEach-Object { $_.name }) -join ' / '); families $((@($families.Data.items) | ForEach-Object { "$($_.name):$($_.memberCount):$($_.headName)" }) -join ' / '); men $(@($men.Data.items)[0].name) $(if (@($men.Data.items)[0].position) { 'has position' }); type 9 $($bad.Status)"
    $expected = '1=2004 2=1 3=1 4=1 5=2 6=2; clergy Pastor, Peter / Associate, Alan; families Alpha:4:Alpha, Ann / Bulk:2001:; men Monk, Mark has position; type 9 400'
    Add-Case 'E13B-07' 'Member Directory: the six types (active, inactive, religious men, religious women, clergy with the pastor first, families with their live member counts and heads); an unknown type refused' $expected $text ($text -eq $expected)
    #endregion

    #region E13B-08 family drill-down
    $f1 = [int](Get-Scalar "SELECT Id FROM Parish.Family WHERE Code = N'$tag-F1'")
    $f9 = [int](Get-Scalar "SELECT Id FROM Parish.Family WHERE Code = N'$tag-F9'")
    $fam = Invoke-Api $BaseUrl 'GET' 'DirectoryReport' 'GetDirectoryFamily' $null $tokens.admin "?id=$f1"
    $other = Invoke-Api $BaseUrl 'GET' 'DirectoryReport' 'GetDirectoryFamily' $null $tokens.admin "?id=$f9"
    $text = "$($fam.Status) $($fam.Data.name) head $($fam.Data.headName): $((@($fam.Data.members) | ForEach-Object { "$($_.code.Replace("$tag-", ''))$(if ($_.isHead) { '*' })" }) -join ' '); parish two family $($other.Status)"
    Add-Case 'E13B-08' 'Family drill-down: the live members of the family, the head first then by date of birth (the archived member left out); a family of another parish is not found' "200 Alpha head Alpha, Ann: M1* I1 M2 M3; parish two family 404" $text ($text -eq '200 Alpha head Alpha, Ann: M1* I1 M2 M3; parish two family 404')
    #endregion

    #region E13B-09 print
    $pr = Invoke-Api $BaseUrl 'GET' 'MemberReport' 'PrintBirthdays' $null $tokens.viewer $range
    $text = "$($pr.Status) $($pr.Data.header.parishName) | $($pr.Data.title) | $($pr.Data.filterLines -join ' / ') | rows $(@($pr.Data.rows).Count) of $($pr.Data.totalCount) | by $($pr.Data.header.printedBy)$(if ($pr.Raw -like '*logoFileName*') { ' | logoFileName sent' })"
    $expected = "200 E2E Parish $tag | Birthday Report | Birthday From 20/12/2025 To 10/01/2026 | rows 2 of 2 | by E2E Viewer"
    Add-Case 'E13B-09' 'Print: the rows with the letterhead, the title, the filter line and the caller (Read Only is enough); no file name sent' $expected $text ($text -eq $expected)
    #endregion

    #region E13B-10 export
    $x1 = Invoke-Download $BaseUrl 'MemberReport' 'ExportParishMembers' $base5 $tokens.viewer
    $x2 = Invoke-Download $BaseUrl 'DirectoryReport' 'ExportDirectory' '?type=6' $tokens.admin
    $zip = { param($bytes) $bytes.Length -gt 4 -and $bytes[0] -eq 0x50 -and $bytes[1] -eq 0x4B }
    $text = "parish members $($x1.Status) $($x1.ContentType) zip=$(& $zip $x1.Bytes); families $($x2.Status) zip=$(& $zip $x2.Bytes)"
    Add-Case 'E13B-10' 'Export: the .xlsx workbook of the parish member report (Read Only) and of the family directory' 'parish members 200 application/vnd.openxmlformats-officedocument.spreadsheetml.sheet zip=True; families 200 zip=True' $text ($text -eq 'parish members 200 application/vnd.openxmlformats-officedocument.spreadsheetml.sheet zip=True; families 200 zip=True')
    #endregion

    #region E13B-11 limits and validation
    $bulk = '?fromDate=2001-05-01&toDate=2001-05-31'
    $l1 = Invoke-Api $BaseUrl 'GET' 'MemberReport' 'PrintRegisteredMembers' $null $tokens.admin $bulk
    $l2 = Invoke-Download $BaseUrl 'MemberReport' 'ExportRegisteredMembers' $bulk $tokens.admin
    $v1 = Invoke-Api $BaseUrl 'GET' 'MemberReport' 'GetBirthdays' $null $tokens.admin ''
    $v2 = Invoke-Api $BaseUrl 'GET' 'MemberReport' 'GetMemberNotes' $null $tokens.admin '?fromDate=2026-04-30&toDate=2026-04-01'
    $v3 = Invoke-Api $BaseUrl 'GET' 'MemberReport' 'GetParishMembers' $null $tokens.admin '?gender=2'
    $messages = { param($a) (@($a.Body.errors) | ForEach-Object { $_.message } | Sort-Object) -join ' ' }
    $text = "print 2,001: $($l1.Status) $($l1.Message); export 2,001: $($l2.Status); no range: $($v1.Status) $(& $messages $v1); reversed: $($v2.Status) $(& $messages $v2); gender 2: $($v3.Status) $(& $messages $v3)"
    $expected = 'print 2,001: 422 Too Many Rows To Print. Narrow The Filters Or Export To Excel.; export 2,001: 200; no range: 400 Date From Is Required. Date To Is Required.; reversed: 400 Date To Cannot Be Before Date From.; gender 2: 400 The Selected Gender Is Not Valid.'
    Add-Case 'E13B-11' 'Limits and rules: a print above 2,000 rows refused with the API message while the export of the same rows works; the range required and in order; an unknown gender' $expected $text ($text -eq $expected)
    #endregion

    #region E13B-12 parish scope
    $o1 = Invoke-Api $BaseUrl 'GET' 'MemberReport' 'GetBirthdays' $null $tokens.admin2 $range
    $o2 = Invoke-Api $BaseUrl 'GET' 'DirectoryReport' 'GetDirectory' $null $tokens.admin2 '?type=6'
    $text = "birthdays $(Get-Codes $o1.Data); families $((@($o2.Data.items) | ForEach-Object { $_.name }) -join ' ')"
    Add-Case 'E13B-12' 'Parish scope: the administrator of parish two sees only the own parish (the legacy took the parish from the browser)' 'birthdays O1; families Other' $text ($text -eq 'birthdays O1; families Other')
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DELETE n FROM Parish.MemberNote AS n INNER JOIN Parish.Member AS m ON m.Id = n.MemberId INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId WHERE p.DioceseId = @DioceseId;
UPDATE f SET HeadMemberId = NULL FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.Member AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.Family AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE FROM dbo.ReligiousPerson WHERE DioceseId = @DioceseId;
DELETE pc FROM dbo.ParishClergy AS pc INNER JOIN dbo.Parish AS p ON p.Id = pc.ParishId WHERE p.DioceseId = @DioceseId;
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @DioceseId;
UPDATE dbo.Parish SET PastorId = NULL WHERE DioceseId = @DioceseId;
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.Family WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.Member WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.ReligiousPerson WHERE Email LIKE N'$tag.%$domain') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'E13B-99' 'Cleanup: the test diocese, parishes, roles, rights, clergy, families, members, notes, religious people and accounts' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$results | Where-Object { $_.Status -ne 'Pass' } | Format-List Id, Expected, Actual | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
