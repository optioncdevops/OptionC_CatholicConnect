# End-to-end checks of Parish phase 13 step F (the custom reports, decision P73) against a running Parish API and the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase13-custom-reports.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with two parishes, two administrators, two roles (Read Only on the Custom Reports; the Mailing Labels only) with one
# user each, families, members (one deleted), a baptism and two marriages, a religious woman (e-mails ending @e2e.catholicconnect.local, random passwords
# generated here), saves custom reports through the API, and removes everything it created in the finally block. No existing row is changed.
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
#endregion

$tag = "e13f$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passOther = New-Password
$mail = @{ admin = "$tag.admin$domain"; admin2 = "$tag.admin2$domain"; viewer = "$tag.viewer$domain"; outsider = "$tag.outsider$domain" }
$tokens = @{}

# The values of the rows of a run as "v1, v2 / v1, v2".
function Get-Values($data)
{
    return (@($data.rows) | ForEach-Object { (@($_.values) | ForEach-Object { if ($null -eq $_) { '-' } else { "$_" } }) -join ', ' }) -join ' / '
}

try
{
    #region Setup
    $setup = @"
DECLARE @StateId int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id);
DECLARE @Designation int = (SELECT TOP (1) Id FROM dbo.Designation ORDER BY Id);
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
 (@DioceseId, @ParishId,  N'$($mail.admin)',    @pa, N'E2E', N'Admin', 1, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)',   @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.viewer)',   @po, N'E2E', N'Viewer', @ViewerRoleId, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.outsider)', @po, N'E2E', N'Outsider', @OutsiderRoleId, 1, 0, 0, 1);
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @ViewerRoleId, 70, 2), (@ParishId, @OutsiderRoleId, 71, 2);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, StateId, ZipCode, CountryId, IsMailingSameAsPhysical, MailingAddressLine1, MailingCity, MailingZipCode, MailingCountryId, RegisteredOn) VALUES
 (@ParishId, N'$tag-F1', N'Alpha', N'5550001000', N'$tag.f1$domain', N'1 Main St', N'Testville', @StateId, N'12345', 1, 1, NULL, NULL, NULL, NULL, '2020-01-01'),
 (@ParishId, N'$tag-F2', N'Beta', N'5550002000', N'$tag.f2$domain', N'2 Main St', N'Testville', @StateId, N'12345', 1, 0, N'PO Box 9', N'Testville', N'12399', 1, '2021-01-01'),
 (@Parish2Id, N'$tag-F9', N'Other', N'5550009000', N'$tag.f9$domain', N'9 Main St', N'Otherville', @StateId, N'12346', 1, 1, NULL, NULL, NULL, NULL, '2021-01-01');
DECLARE @F1 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F1'), @F2 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F2'), @F9 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F9');
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, IsDeleted) VALUES
 (@ParishId, @F1, N'$tag-M1', N'Ann', N'Alpha', '1990-06-15', 1, 1, 1, N'5550001111', 1, 0),
 (@ParishId, @F2, N'$tag-M2', N'Bob', N'Beta', '1985-01-01', 0, 1, 1, N'5550002111', 1, 0),
 (@ParishId, @F2, N'$tag-M3', N'Del', N'Deleted', '1985-01-01', 0, 1, 1, N'5550002112', 1, 1),
 (@Parish2Id, @F9, N'$tag-M9', N'Oto', N'Other', '1980-01-01', 0, 1, 1, N'5550009111', 1, 0);
DECLARE @M1 int = (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1');
UPDATE Parish.Family SET HeadMemberId = @M1 WHERE Id = @F1;
INSERT INTO Parish.Baptism (ParishId, Code, MemberId, FirstName, LastName, Gender, FatherName, MotherName, BaptismName, BaptismDate, Place, MinisterName, GodfatherName)
VALUES (@ParishId, N'$tag-B1', @M1, N'Ann', N'Alpha', 1, N'F', N'M', N'Anna', '1990-07-01', N'Saint Test Church', N'Fr Zed', N'G');
INSERT INTO Parish.Matrimony (ParishId, Code, GroomFirstName, GroomLastName, BrideMemberId, BrideFirstName, BrideLastName, MarriageDate, FirstWitnessName, SecondWitnessName, Place, MinisterName) VALUES
 (@ParishId, N'$tag-X1', N'Gus', N'Groom', @M1, N'Ann', N'Alpha', '2015-05-05', N'W1', N'W2', N'Saint Test Church', N'Fr Zed'),
 (@ParishId, N'$tag-X0', N'Old', N'Groom', @M1, N'Ann', N'Alpha', '2012-05-05', N'W1', N'W2', N'Old Church', N'Fr Zed');
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, ParishId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, StateId, ZipCode, CountryId, IsMailingSameAsPhysical, HasPortalAccess) VALUES
 (9, @DioceseId, @ParishId, N'Sara', N'Sister', '1971-01-01', @Designation, N'555', N'$tag.r1$domain', N'8 Convent Rd', N'Testville', @StateId, N'12345', 1, 1, 0);
SELECT 1;
"@
    $null = Get-Scalar $setup
    $columnIds = @{}
    foreach ($line in (Invoke-Sql "SELECT CONCAT(ReportType, ':', ColumnName, '=', Id) FROM Parish.CustomReportColumn") | Where-Object { $_ -and $_.Trim() })
    {
        $key, $value = $line.Trim().Split('=')
        $columnIds[$key] = $value
    }
    $m = @{ Last = $columnIds['1:LastName']; First = $columnIds['1:FirstName']; Family = $columnIds['1:FamilyName']; Age = $columnIds['1:Age']; Baptism = $columnIds['1:BaptismDate']; Marriage = $columnIds['1:MarriageDate']; MailCity = $columnIds['1:MailingCity'] }
    $staffColumn = $columnIds['2:FirstName']

    $signIns = @()
    foreach ($who in @('admin', 'admin2', 'viewer', 'outsider'))
    {
        $password = if ($who -like 'admin*') { $passAdmin } else { $passOther }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'E13F-01' 'Setup: two administrators, a Read Only role on the Custom Reports and a role with the Mailing Labels only sign in' '200 x4' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region E13F-02 rights
    $r0 = Invoke-Api $BaseUrl 'GET' 'CustomReport' 'GetCustomReports' $null '' ''
    $r1 = Invoke-Api $BaseUrl 'GET' 'CustomReport' 'GetCustomReports' $null $tokens.outsider ''
    $r2 = Invoke-Api $BaseUrl 'GET' 'CustomReport' 'GetCustomReports' $null $tokens.viewer ''
    $r3 = Invoke-Api $BaseUrl 'POST' 'CustomReport' 'SaveCustomReport' @{ reportType = 1; name = 'Viewer Report'; columnIds = @([int]$m.Last) } $tokens.viewer
    $text = "$($r0.Status); $($r1.Status); $($r2.Status); $($r3.Status)"
    Add-Case 'E13F-02' 'Rights: no token; a right on another feature; Read Only lists; Read Only cannot save' '401; 403; 200; 403' $text ($text -eq '401; 403; 200; 403')
    #endregion

    #region E13F-03 catalogue
    $c1 = Invoke-Api $BaseUrl 'GET' 'CustomReport' 'GetCustomReportColumns' $null $tokens.viewer '?reportType=1'
    $c6 = Invoke-Api $BaseUrl 'GET' 'CustomReport' 'GetCustomReportColumns' $null $tokens.viewer '?reportType=6'
    $c4 = Invoke-Api $BaseUrl 'GET' 'CustomReport' 'GetCustomReportColumns' $null $tokens.viewer '?reportType=4'
    $categories = (@($c1.Data) | ForEach-Object { $_.category } | Select-Object -Unique) -join ' / '
    $text = "member $(@($c1.Data).Count): $categories; religious men $(@($c6.Data).Count); type 4: $($c4.Status)"
    $expected = 'member 50: Family Details / Member Details / Physical Address / Mailing Address / Sacraments; religious men 23; type 4: 400'
    Add-Case 'E13F-03' 'Catalogue: the member columns by category, the religious men columns; the diocese type 4 refused' $expected $text ($text -eq $expected)
    #endregion

    #region E13F-04 preview
    $q = "?reportType=1&columnIds=$($m.Last)&columnIds=$($m.First)&columnIds=$($m.Baptism)&columnIds=$($m.Marriage)&columnIds=$($m.MailCity)&pageNumber=1&pageSize=10"
    $p1 = Invoke-Api $BaseUrl 'GET' 'CustomReport' 'PreviewCustomReport' $null $tokens.viewer $q
    $text = "$($p1.Status) $((@($p1.Data.columns) | ForEach-Object { $_.label }) -join ' | ') || $(Get-Values $p1.Data) || $($p1.Data.totalCount)"
    $expected = '200 Last Name | First Name | Baptism Date | Marriage Date | Mailing City || Alpha, Ann, 1990-07-01T00:00:00, 2015-05-05T00:00:00, Testville / Beta, Bob, -, -, Testville || 2'
    Add-Case 'E13F-04' 'Preview before a save: the chosen columns in order, one row per live member of the parish (the latest of two marriages; a deleted member and another parish left out), Read Only is enough' $expected $text ($text -eq $expected)
    #endregion

    #region E13F-05 save and refusals
    $s1 = Invoke-Api $BaseUrl 'POST' 'CustomReport' 'SaveCustomReport' @{ reportType = 1; name = 'Member Sacraments'; description = 'Baptisms and marriages'; columnIds = @([int]$m.Last, [int]$m.First, [int]$m.Baptism, [int]$m.Marriage) } $tokens.admin
    $reportId = $s1.Data
    $s2 = Invoke-Api $BaseUrl 'POST' 'CustomReport' 'SaveCustomReport' @{ reportType = 1; name = 'Member Sacraments'; columnIds = @([int]$m.Last) } $tokens.admin
    $s3 = Invoke-Api $BaseUrl 'POST' 'CustomReport' 'SaveCustomReport' @{ reportType = 1; name = 'Mixed'; columnIds = @([int]$m.Last, [int]$staffColumn) } $tokens.admin
    $s4 = Invoke-Api $BaseUrl 'POST' 'CustomReport' 'SaveCustomReport' @{ reportType = 1; name = ''; columnIds = @() } $tokens.admin
    $code = Get-Scalar "SELECT Code FROM Parish.CustomReport WHERE Id = $([int]$reportId)"
    $text = "$($s1.Status) $($s1.Message) $code; same name: $($s2.Status) $($s2.Message); staff column: $($s3.Status) $($s3.Message); empty: $($s4.Status) $((@($s4.Body.errors) | ForEach-Object { $_.message }) -join ' ')"
    $expected = "201 Saved Successfully. CR/MR/0001; same name: 409 A Report With This Name Already Exists.; staff column: 422 A Selected Column Is Not Valid For The Report Type.; empty: 400 Report Name Is Required. Choose At Least One Column."
    Add-Case 'E13F-05' 'Save: the code from the counter; a used name, a column of another type and an empty form refused with their messages' $expected $text ($text -eq $expected)
    #endregion

    #region E13F-06 read, list and run
    $g1 = Invoke-Api $BaseUrl 'GET' 'CustomReport' 'GetCustomReport' $null $tokens.viewer "?id=$reportId"
    $l1 = Invoke-Api $BaseUrl 'GET' 'CustomReport' 'GetCustomReports' $null $tokens.viewer '?search=Mem'
    $u1 = Invoke-Api $BaseUrl 'GET' 'CustomReport' 'RunCustomReport' $null $tokens.viewer "?id=$reportId&pageNumber=2&pageSize=1"
    $text = "$($g1.Data.name) [$((@($g1.Data.columns) | ForEach-Object { $_.label }) -join ', ')]; list: $((@($l1.Data.items) | ForEach-Object { "$($_.code) $($_.name) $($_.columnCount)" }) -join ' / '); page 2 of 1: $(Get-Values $u1.Data) ($($u1.Data.totalCount))"
    $expected = 'Member Sacraments [Last Name, First Name, Baptism Date, Marriage Date]; list: CR/MR/0001 Member Sacraments 4; page 2 of 1: Beta, Bob, -, - (2)'
    Add-Case 'E13F-06' 'Read the report with its columns in order, the list with the search, a page of the saved report' $expected $text ($text -eq $expected)
    #endregion

    #region E13F-07 update and the other types
    $e1 = Invoke-Api $BaseUrl 'PUT' 'CustomReport' 'UpdateCustomReport' @{ id = [int]$reportId; name = 'Member Ages'; description = 'Ages'; columnIds = @([int]$m.Family, [int]$m.First, [int]$m.Age) } $tokens.admin
    $u2 = Invoke-Api $BaseUrl 'GET' 'CustomReport' 'RunCustomReport' $null $tokens.admin "?id=$reportId&pageNumber=1&pageSize=10"
    $famIds = @([int]$columnIds['3:FamilyName'], [int]$columnIds['3:HeadOfFamily'], [int]$columnIds['3:MemberCount'], [int]$columnIds['3:MailingAddressLine1'])
    $f1 = Invoke-Api $BaseUrl 'POST' 'CustomReport' 'SaveCustomReport' @{ reportType = 3; name = 'Families'; columnIds = $famIds } $tokens.admin
    $f2 = Invoke-Api $BaseUrl 'GET' 'CustomReport' 'RunCustomReport' $null $tokens.admin "?id=$($f1.Data)&pageNumber=1&pageSize=10"
    $w1 = Invoke-Api $BaseUrl 'GET' 'CustomReport' 'PreviewCustomReport' $null $tokens.admin "?reportType=7&columnIds=$($columnIds['7:FirstName'])&columnIds=$($columnIds['7:City'])&pageNumber=1&pageSize=10"
    $age = [int]((Get-Scalar "SELECT DATEDIFF(YEAR, '1990-06-15', CAST(SYSUTCDATETIME() AS date)) - CASE WHEN DATEADD(YEAR, DATEDIFF(YEAR, '1990-06-15', CAST(SYSUTCDATETIME() AS date)), '1990-06-15') > CAST(SYSUTCDATETIME() AS date) THEN 1 ELSE 0 END"))
    $text = "update $($e1.Status) $($e1.Message): $(Get-Values $u2.Data) || family $($f1.Status): $(Get-Values $f2.Data) || women: $(Get-Values $w1.Data)"
    $expected = "update 200 Updated Successfully.: Alpha, Ann, $age / Beta, Bob, 41 || family 201: Alpha, Ann Alpha, 1, 1 Main St / Beta, -, 1, PO Box 9 || women: Sara, Testville"
    Add-Case 'E13F-07' 'Update (rename, other columns, the age in completed years); a family report (the head, the live member count, the mailing address); religious women' $expected $text ($text -match '^update 200 Updated Successfully\.: Alpha, Ann, \d+ / Beta, Bob, \d+ \|\| family 201: Alpha, Ann Alpha, 1, 1 Main St / Beta, -, 1, PO Box 9 \|\| women: Sara, Testville$' -and $text -like "*Alpha, Ann, $age*")
    #endregion

    #region E13F-08 print and export
    $pr = Invoke-Api $BaseUrl 'GET' 'CustomReport' 'PrintCustomReport' $null $tokens.viewer "?id=$reportId"
    $ex = Invoke-Download $BaseUrl 'CustomReport' 'ExportCustomReport' "?id=$reportId" $tokens.viewer
    $zip = $ex.Bytes.Length -gt 4 -and $ex.Bytes[0] -eq 0x50 -and $ex.Bytes[1] -eq 0x4B
    $text = "$($pr.Status) $($pr.Data.title) | $($pr.Data.filterLines -join ' / ') | rows $(@($pr.Data.rows).Count) | $($pr.Data.header.parishName) by $($pr.Data.header.printedBy); export $($ex.Status) zip=$zip"
    $expected = "200 Member Ages | Report Type: Member / Ages | rows 2 | E2E Parish $tag by E2E Viewer; export 200 zip=True"
    Add-Case 'E13F-08' 'Print: the letterhead, the report name, the type and description lines and the rows; the .xlsx export (Read Only is enough)' $expected $text ($text -eq $expected)
    #endregion

    #region E13F-09 parish scope and the whitelist
    $z1 = Invoke-Api $BaseUrl 'GET' 'CustomReport' 'GetCustomReport' $null $tokens.admin2 "?id=$reportId"
    $z2 = Invoke-Api $BaseUrl 'GET' 'CustomReport' 'RunCustomReport' $null $tokens.admin2 "?id=$reportId&pageNumber=1&pageSize=10"
    $z3 = Invoke-Api $BaseUrl 'GET' 'CustomReport' 'PreviewCustomReport' $null $tokens.admin2 "?reportType=1&columnIds=$($m.Last)&pageNumber=1&pageSize=10"
    $z4 = Invoke-Api $BaseUrl 'GET' 'CustomReport' 'PreviewCustomReport' $null $tokens.admin "?reportType=1&columnIds=$staffColumn&pageNumber=1&pageSize=10"
    $z5 = Invoke-Api $BaseUrl 'GET' 'CustomReport' 'PreviewCustomReport' $null $tokens.admin "?reportType=1&columnIds=0&pageNumber=1&pageSize=10"
    $text = "other parish get $($z1.Status), run $($z2.Status); its preview: $(Get-Values $z3.Data); staff column in a member preview: $(@($z4.Data.columns).Count) columns, $(@($z4.Data.rows).Count) rows; column 0: $($z5.Status)"
    $expected = 'other parish get 404, run 404; its preview: Other; staff column in a member preview: 0 columns, 0 rows; column 0: 400'
    Add-Case 'E13F-09' 'Parish scope and the whitelist: another parish cannot read or run the report and previews its own people only; a column of another type is left out; an invalid id refused' $expected $text ($text -eq $expected)
    #endregion

    #region E13F-10 delete and the code
    $d1 = Invoke-Api $BaseUrl 'DELETE' 'CustomReport' 'DeleteCustomReport' $null $tokens.admin "?id=$reportId"
    $d2 = Invoke-Api $BaseUrl 'GET' 'CustomReport' 'GetCustomReport' $null $tokens.admin "?id=$reportId"
    $n1 = Invoke-Api $BaseUrl 'POST' 'CustomReport' 'SaveCustomReport' @{ reportType = 1; name = 'Member Ages'; columnIds = @([int]$m.Last) } $tokens.admin
    $codes = (Invoke-Sql "SELECT r.Code FROM Parish.CustomReport r INNER JOIN dbo.Parish p ON p.Id = r.ParishId WHERE p.Code = N'$tag' ORDER BY r.Id" | Where-Object { $_ -and $_.Trim() } | ForEach-Object { $_.Trim() }) -join ', '
    $text = "delete $($d1.Status) $($d1.Message); read again $($d2.Status); the name again $($n1.Status); codes $codes"
    $expected = 'delete 200 Deleted Successfully.; read again 404; the name again 201; codes CR/MR/0001, CR/FR/0002, CR/MR/0003'
    Add-Case 'E13F-10' 'Delete: the report is gone, its name is free again and its code is never given again (the legacy reused the number)' $expected $text ($text -eq $expected)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DELETE x FROM Parish.CustomReportColumnRef AS x INNER JOIN Parish.CustomReport AS r ON r.Id = x.ReportId INNER JOIN dbo.Parish AS p ON p.Id = r.ParishId WHERE p.DioceseId = @DioceseId;
DELETE r FROM Parish.CustomReport AS r INNER JOIN dbo.Parish AS p ON p.Id = r.ParishId WHERE p.DioceseId = @DioceseId;
DELETE c FROM Parish.CodeCounter AS c INNER JOIN dbo.Parish AS p ON p.Id = c.ParishId WHERE p.DioceseId = @DioceseId;
DELETE FROM dbo.ReligiousPerson WHERE DioceseId = @DioceseId;
DELETE x FROM Parish.Baptism AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.Matrimony AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
UPDATE f SET HeadMemberId = NULL FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.Member AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE x FROM Parish.Family AS x INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId WHERE p.DioceseId = @DioceseId;
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @DioceseId;
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.Family WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.Member WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.Baptism WHERE Code LIKE N'$tag%')
     + (SELECT COUNT(*) FROM Parish.Matrimony WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.ReligiousPerson WHERE Email LIKE N'$tag.%$domain') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'E13F-99' 'Cleanup: the test diocese, parishes, roles, rights, families, members, register entries, religious person, custom reports with their columns and counter, and accounts' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$results | Where-Object { $_.Status -ne 'Pass' } | Format-List Id, Expected, Actual | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
