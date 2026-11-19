# End-to-end checks of Donor phase 1 (slice A: Lookup, Organization, Donor, Profile; slice B: Group, Membership, Subscription, DonorImport) against a running Donor API and the development
# database optionccom_ed. Usage (the API must be running; direct: http://localhost:5086, through the gateway: http://localhost:5080/donor):
#   powershell -File e2e-phase1.ps1 [-BaseUrl http://localhost:5086]
# The connection string is read from the user-secrets of the Donor API project (ConnectionStrings:ConnString) and the file root from its
# appsettings.Development.json (ApplicationFilePath:Doc_BasePath); nothing secret is printed or written. The script creates fictional
# organisations, accounts and groups (e-mails ending @e2e.catholicconnect.local, organisation names 'E2E Org ... <tag>', random passwords
# generated here and encrypted with dbo.usp_Password_Encrypt) and removes everything it created, the uploaded photo and logo files included,
# in the finally block. Script 007 disabled the trigger dbo.EDV_SSOUserInsert, so profile, delete and reactivation updates stay in optionccom_ed.
# One region per controller; slice B part 1 added Group, Membership and Subscription (a fictional group 'E2E Group C <tag>', invitations of
# the '<tag>.pending' and '<tag>.signup' e-mails, organisation invitations as Ref rows of donor A); part 2 added DonorImport (a small
# workbook built in memory as a raw .xlsx package with the '<tag>.imp1..3' e-mails, validate, commit, revert list, revert; the cleanup also
# removes the revert-list rows of the test organisations).
param([string]$BaseUrl = 'http://localhost:5086')

$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$project = Join-Path $repo 'Source\Backend\src\Services\Donor\CatholicConnect.Donor.API'

#region Database access
$line = (dotnet user-secrets list --project $project) | Where-Object { $_ -like 'ConnectionStrings:ConnString*' } | Select-Object -First 1
if (-not $line) { throw 'ConnectionStrings:ConnString is not in the user-secrets of the Donor API project.' }
$parts = @{}
foreach ($pair in $line.Substring($line.IndexOf('=') + 1).Trim().Split(';')) { if ($pair -match '^\s*([^=]+)=(.*)$') { $parts[$Matches[1].Trim().ToLower()] = $Matches[2].Trim() } }
$server = $parts['server']; if (-not $server) { $server = $parts['data source'] }
$database = $parts['database']; if (-not $database) { $database = $parts['initial catalog'] }
$user = $parts['user id']; if (-not $user) { $user = $parts['uid'] }
$env:SQLCMDPASSWORD = $parts['password']; if (-not $env:SQLCMDPASSWORD) { $env:SQLCMDPASSWORD = $parts['pwd'] }
if ($database -ne 'optionccom_ed') { throw "The Donor connection string points at $database, not optionccom_ed." }
$fileRoot = (Get-Content (Join-Path $project 'appsettings.Development.json') -Raw | ConvertFrom-Json).ApplicationFilePath.Doc_BasePath

function Invoke-Sql([string]$query)
{
    $output = & sqlcmd -S $server -U $user -d $database -C -I -b -W -h -1 -s '|' -Q "SET NOCOUNT ON; $query"
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $output" }
    return $output
}

function Get-SqlValue([string]$query)
{
    return "$(Invoke-Sql $query | Where-Object { $_ -ne '' } | Select-Object -Last 1)".Trim()
}
#endregion

#region Helpers
Add-Type -AssemblyName System.Net.Http
$http = New-Object System.Net.Http.HttpClient
$results = New-Object System.Collections.Generic.List[object]
function Add-Case([string]$id, [string]$case, [string]$expected, [string]$actual, [bool]$pass)
{
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Expected = $expected; Actual = $actual; Status = $(if ($pass) { 'Pass' } else { 'Fail' }) })
}

function Invoke-Api([string]$method, [string]$path, $body, [string]$token)
{
    $headers = @{}
    if ($token) { $headers['Authorization'] = "Bearer $token" }
    $arguments = @{ Uri = "$BaseUrl/api/v1/$path"; Method = $method; Headers = $headers; UseBasicParsing = $true }
    if ($null -ne $body) { $arguments['Body'] = ($body | ConvertTo-Json -Compress -Depth 6); $arguments['ContentType'] = 'application/json' }
    try
    {
        $response = Invoke-WebRequest @arguments
        $raw = $response.Content
        $status = [int]$response.StatusCode
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        $status = [int]$failure.StatusCode
        $reader = New-Object System.IO.StreamReader($failure.GetResponseStream())
        $raw = $reader.ReadToEnd()
    }
    $parsed = $null
    if ($raw) { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = $status; Raw = $raw; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }) }
}

function Invoke-Upload([string]$path, [hashtable]$fields, [string]$fileName, [byte[]]$content, [string]$token)
{
    $form = New-Object System.Net.Http.MultipartFormDataContent
    foreach ($key in $fields.Keys) { $form.Add((New-Object System.Net.Http.StringContent([string]$fields[$key])), $key) }
    $file = New-Object System.Net.Http.ByteArrayContent(, $content)
    $form.Add($file, 'file', $fileName)
    $request = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Post, "$BaseUrl/api/v1/$path")
    if ($token) { $request.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
    $request.Content = $form
    $response = $http.SendAsync($request).GetAwaiter().GetResult()
    $raw = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $parsed = $null
    if ($raw) { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = [int]$response.StatusCode; Raw = $raw; Message = $(if ($parsed) { $parsed.statusMessage } else { "" }) }
}

function Get-File([string]$path, [string]$token)
{
    $request = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Get, "$BaseUrl/api/v1/$path")
    if ($token) { $request.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
    $response = $http.SendAsync($request).GetAwaiter().GetResult()
    $bytes = $response.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult()
    $type = if ($response.Content.Headers.ContentType) { $response.Content.Headers.ContentType.MediaType } else { '' }
    return [pscustomobject]@{ Status = [int]$response.StatusCode; ContentType = $type; Bytes = $bytes }
}

function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}

function Get-Token([string]$email, [string]$password)
{
    return (Invoke-Api 'POST' 'Authentication/SignIn' @{ email = $email; password = $password } '').Data.token
}

[byte[]]$png = 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52, 0x01, 0x02, 0x03
[byte[]]$gif = 0x47, 0x49, 0x46, 0x38, 0x39, 0x61, 0x01, 0x00, 0x01, 0x00, 0x00, 0x00, 0x00
[byte[]]$pdf = 0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x34
[byte[]]$large = New-Object byte[] (1024 * 1024 + 10); $png.CopyTo($large, 0)
#endregion

$tag = "e2e$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$pass = @{ sa = New-Password; admin = New-Password; adminB = New-Password; admin2 = New-Password; donor = New-Password; donorB = New-Password; existing = New-Password }
$passNewDonor = New-Password; $passSet = New-Password; $passNewOrgAdmin = New-Password
$mail = @{ sa = "$tag.sa$domain"; admin = "$tag.admin$domain"; adminB = "$tag.adminb$domain"; admin2 = "$tag.admin2$domain"; donor = "$tag.donor$domain"; donorB = "$tag.donorb$domain"; existing = "$tag.existing$domain"; newDonor = "$tag.newdonor$domain"; orgA = "$tag.orga$domain"; newOrg = "$tag.neworg$domain" }

try
{
    #region Setup
    $setup = @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @Today date = CAST(GETDATE() AS date);
INSERT INTO dbo.Organizations (OrganizationName, IsDMSAccess, DMSStartDate, DMSEndDate, CreatedDate, SchoolEMail, OrgState, OrgCountry) VALUES
 ('E2E Org A $tag', 1, DATEADD(DAY, -1, @Today), DATEADD(YEAR, 1, @Today), @Today, '$($mail.orgA)', 'NY', 'United States'),
 ('E2E Org B $tag', 1, DATEADD(DAY, -1, @Today), DATEADD(YEAR, 1, @Today), @Today, NULL, 'NY', 'United States');
DECLARE @A int = (SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName = 'E2E Org A $tag');
DECLARE @B int = (SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName = 'E2E Org B $tag');
DECLARE @p1 varbinary(512), @p2 varbinary(512), @p3 varbinary(512), @p4 varbinary(512), @p5 varbinary(512), @p6 varbinary(512), @p7 varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.sa)', @PasswordEncrypted = @p1 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.admin)', @PasswordEncrypted = @p2 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.adminB)', @PasswordEncrypted = @p3 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.admin2)', @PasswordEncrypted = @p4 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.donor)', @PasswordEncrypted = @p5 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.donorB)', @PasswordEncrypted = @p6 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.existing)', @PasswordEncrypted = @p7 OUTPUT;
INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, CreatedDate, CreatedBy, DMSRoleId, IsDMSAccess, IsDeleted, IsLastInsertedRow, JoinedDate, PhoneNumber, Gender) VALUES
 (@A, 0, 'E2E', 'Super',    '$($mail.sa)',       @p1, GETDATE(), 0, 1, 1, 0, 0, GETDATE(), '5550000001', 1),
 (@A, 0, 'E2E', 'Admin',    '$($mail.admin)',    @p2, GETDATE(), 0, 2, 1, 0, 0, GETDATE(), '5550000002', 1),
 (@B, 0, 'E2E', 'AdminB',   '$($mail.adminB)',   @p3, GETDATE(), 0, 2, 1, 0, 0, GETDATE(), '5550000003', 1),
 (@A, 0, 'E2E', 'Admin2',   '$($mail.admin2)',   @p4, GETDATE(), 0, 2, 1, 0, 0, GETDATE(), '5550000004', 2),
 (@A, 0, 'E2E', 'Donor',    '$($mail.donor)',    @p5, GETDATE(), 0, 3, 1, 0, 0, GETDATE(), '5550000005', 2),
 (@B, 0, 'E2E', 'DonorB',   '$($mail.donorB)',   @p6, GETDATE(), 0, 3, 1, 0, 0, GETDATE(), '5550000006', 1),
 (@B, 0, 'E2E', 'Existing', '$($mail.existing)', @p7, GETDATE(), 0, 3, 1, 0, 0, GETDATE(), '5550000007', 1);
DECLARE @DonorA int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.donor)');
DECLARE @DonorB int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.donorB)');
INSERT INTO Donor.GroupsDetails (GroupName, CreatedBy, CreatedDate, IsDeleted, OrgId, Purpose, IsFamilyGroup) VALUES
 ('E2E Group A $tag', @DonorA, GETDATE(), 0, @A, 'E2E', 1), ('E2E Group B $tag', @DonorB, GETDATE(), 0, @B, 'E2E', 0);
DECLARE @GA int = (SELECT GroupId FROM Donor.GroupsDetails WHERE GroupName = 'E2E Group A $tag');
DECLARE @GB int = (SELECT GroupId FROM Donor.GroupsDetails WHERE GroupName = 'E2E Group B $tag');
INSERT INTO Donor.DonorGroupMembers (GroupId, DonorId, IsGroupAdmin, StatusId, AcceptedDate, IsDeleted, Email, Issubscribed) VALUES
 (@GA, @DonorA, 1, 2, GETDATE(), 0, '$($mail.donor)', 1), (@GB, @DonorB, 1, 2, GETDATE(), 0, '$($mail.donorB)', 1);
COMMIT TRANSACTION;
SELECT CONCAT(@A, '|', @B, '|', @DonorA, '|', @DonorB, '|', (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.admin)'), '|', (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.admin2)'), '|', @GA, '|', @GB, '|', (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.existing)'));
"@
    $ids = (Get-SqlValue $setup).Split('|')
    $orgA = [int]$ids[0]; $orgB = [int]$ids[1]; $donorA = [int]$ids[2]; $donorB = [int]$ids[3]; $adminA = [int]$ids[4]; $admin2 = [int]$ids[5]; $groupA = [int]$ids[6]; $groupB = [int]$ids[7]; $existingId = [int]$ids[8]

    $saToken = Get-Token $mail.sa $pass.sa
    $adminToken = Get-Token $mail.admin $pass.admin
    $donorToken = Get-Token $mail.donor $pass.donor
    Add-Case 'D1-00' 'Setup: the SuperAdmin, the Admin of organisation A and its donor sign in' 'three tokens' "sa=$([bool]$saToken) admin=$([bool]$adminToken) donor=$([bool]$donorToken)" ([bool]$saToken -and [bool]$adminToken -and [bool]$donorToken)
    #endregion

    #region Lookup
    $r = Invoke-Api 'GET' 'Lookup/GetStates' $null ''
    Add-Case 'D1-L01' 'GetStates without a token' '401' "$($r.Status)" ($r.Status -eq 401)

    $r = Invoke-Api 'GET' 'Lookup/GetStates' $null $donorToken
    $ny = @($r.Data | Where-Object { $_.code -eq 'NY' })
    Add-Case 'D1-L02' 'GetStates as a donor: { id, name, code }, New York present, Alabama offered (legacy skipped it)' '200, NY, AL' "$($r.Status) NY=$($ny.Count) AL=$(@($r.Data | Where-Object { $_.code -eq 'AL' }).Count)" ($r.Status -eq 200 -and $ny.Count -eq 1 -and $ny[0].name -eq 'New York' -and @($r.Data | Where-Object { $_.code -eq 'AL' }).Count -eq 1)

    $r = Invoke-Api 'GET' 'Lookup/GetCountries' $null $saToken
    Add-Case 'D1-L03' 'GetCountries as the SuperAdmin: United States first' '200 United States' "$($r.Status) $(@($r.Data)[0].name)" ($r.Status -eq 200 -and @($r.Data)[0].name -eq 'United States' -and @($r.Data)[0].id -eq 1)

    $r = Invoke-Api 'GET' 'Lookup/GetRelationTypes' $null $adminToken
    Add-Case 'D1-L04' 'GetRelationTypes as an Admin: Mother, Father' '200 101,102' "$($r.Status) $((@($r.Data) | ForEach-Object { $_.id }) -join ',')" ($r.Status -eq 200 -and ((@($r.Data) | ForEach-Object { $_.id }) -join ',') -eq '101,102')
    #endregion

    #region Organization
    $r = Invoke-Api 'GET' 'Organization/GetList?pageSize=5' $null ''
    Add-Case 'D1-O01' 'Organization list without a token' '401' "$($r.Status)" ($r.Status -eq 401)

    $r = Invoke-Api 'GET' 'Organization/GetList?pageSize=5' $null $adminToken
    Add-Case 'D1-O02' 'Organization list as an Admin (wrong role)' '403' "$($r.Status)" ($r.Status -eq 403)

    $r = Invoke-Api 'GET' "Organization/GetList?search=E2E%20Org%20A%20$tag&pageSize=10" $null $saToken
    Add-Case 'D1-O03' 'Organization list as the SuperAdmin, searched by name' '200, organisation A, total 1' "$($r.Status) total=$($r.Data.totalCount) id=$(@($r.Data.items)[0].organizationId)" ($r.Status -eq 200 -and $r.Data.totalCount -eq 1 -and @($r.Data.items)[0].organizationId -eq $orgA -and @($r.Data.items)[0].activeDonorCount -ge 3)

    $r = Invoke-Api 'GET' "Organization/GetList?search=$orgA&sortBy=endDate&sortDescending=true" $null $saToken
    Add-Case 'D1-O04' 'Organization list searched by the exact id, sorted by end date' "200, $orgA" "$($r.Status) $(@($r.Data.items | ForEach-Object { $_.organizationId }) -join ',')" ($r.Status -eq 200 -and @($r.Data.items | Where-Object { $_.organizationId -eq $orgA }).Count -eq 1)

    $r = Invoke-Api 'GET' 'Organization/GetList?pageSize=1000' $null $saToken
    Add-Case 'D1-O05' 'Organization list with a page size above the maximum' '400' "$($r.Status)" ($r.Status -eq 400)

    $today = (Get-Date).ToString('yyyy-MM-dd'); $nextYear = (Get-Date).AddYears(1).ToString('yyyy-MM-dd')
    $orgForm = @{ organizationName = "E2E Org N $tag"; address = '1 Main St'; city = 'Albany'; state = 'NY'; zipCode = '12207'; country = 'United States'; phoneNumber = '5551234567'; fax = '5551234568'; email = $mail.newOrg; isDmsAccess = $true; isEventAccess = $false; dmsStartDate = $today; dmsEndDate = $nextYear; adminPassword = $passNewOrgAdmin }

    $bad = $orgForm.Clone(); $bad.zipCode = '12'; $bad.fax = ''; $bad.dmsStartDate = (Get-Date).AddDays(-3).ToString('yyyy-MM-dd'); $bad.adminPassword = 'weak'
    $r = Invoke-Api 'POST' 'Organization/Create' $bad $saToken
    Add-Case 'D1-O06' 'Create organisation with an invalid body (zip, fax, start in the past, weak password)' '400 with 4 field errors' "$($r.Status) errors=$(@($r.Body.errors).Count)" ($r.Status -eq 400 -and @($r.Body.errors).Count -ge 4)

    $r = Invoke-Api 'POST' 'Organization/Create' $orgForm $saToken
    $newOrg = [int]$r.Data.organizationId
    $row = Get-SqlValue "SELECT CONCAT(u.FirstName, ' ', u.LastName, '|', u.DMSRoleId, '|', u.IsDMSAccess, '|', CASE WHEN u.PasswordEncrypted IS NULL THEN 0 ELSE 1 END, '|', o.Dms_OrgId) FROM dbo.UserDetails AS u INNER JOIN dbo.Organizations AS o ON o.OrganizationId = u.OrgId WHERE u.Email = '$($mail.newOrg)'"
    Add-Case 'D1-O07' 'Create organisation: 201, first Admin "Admin Admin" with role 2 and an encrypted password; no password in the answer' "201, Admin Admin|2|1|1|$newOrg" "$($r.Status) $($r.Message), $row, password=$($r.Raw -match '(?i)password')" ($r.Status -eq 201 -and $r.Message -eq 'Saved Successfully.' -and $newOrg -gt 0 -and $row -eq "Admin Admin|2|1|1|$newOrg" -and -not ($r.Raw -match '(?i)password'))

    $s = Invoke-Api 'POST' 'Authentication/SignIn' @{ email = $mail.newOrg; password = $passNewOrgAdmin } ''
    Add-Case 'D1-O08' 'The first Admin signs in with the password the SuperAdmin typed' "200 role 2 org $newOrg" "$($s.Status) role=$($s.Data.user.roleId) org=$($s.Data.user.organizationId)" ($s.Status -eq 200 -and $s.Data.user.roleId -eq 2 -and $s.Data.user.organizationId -eq $newOrg)

    $dup = $orgForm.Clone(); $dup.organizationName = "E2E Org D $tag"; $dup.email = $mail.orgA
    $r = Invoke-Api 'POST' 'Organization/Create' $dup $saToken
    Add-Case 'D1-O09' 'Create organisation with the e-mail of another organisation' '409 This Email Is Already Used By Another Organization.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'This Email Is Already Used By Another Organization.')

    $zz = $orgForm.Clone(); $zz.organizationName = "E2E Org Z $tag"; $zz.email = "$tag.orgz$domain"; $zz.state = 'ZZ'
    $r = Invoke-Api 'POST' 'Organization/Create' $zz $saToken
    Add-Case 'D1-O10' 'Create organisation with an unknown state abbreviation' '422 Select A Valid State And Country.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'Select A Valid State And Country.')

    $r = Invoke-Api 'GET' "Organization/GetById?organizationId=$newOrg" $null $saToken
    $u = Invoke-Api 'GET' 'Organization/GetById?organizationId=0' $null $saToken
    Add-Case 'D1-O11' 'GetById of the new organisation; of an unknown one' '200 with the e-mail, Event access off; 404' "$($r.Status) $($r.Data.email) hasLogo=$($r.Data.hasLogo) eventAccess=$($r.Data.isEventAccess); $($u.Status)" ($r.Status -eq 200 -and $r.Data.email -eq $mail.newOrg -and $r.Data.state -eq 'NY' -and $r.Data.hasLogo -eq $false -and $r.Data.isEventAccess -eq $false -and $u.Status -eq 404)

    $upd = @{ organizationId = $newOrg; organizationName = "E2E Org N $tag"; address = '2 Main St'; city = 'Troy'; state = 'NY'; zipCode = '12180-1234'; country = 'United States'; phoneNumber = '5551234567'; fax = '5551234568'; isDmsAccess = $true; isEventAccess = $false; dmsStartDate = (Get-Date).AddDays(-10).ToString('yyyy-MM-dd'); dmsEndDate = $nextYear }
    $r = Invoke-Api 'PUT' 'Organization/Update' $upd $saToken
    $city = Get-SqlValue "SELECT CONCAT(OrgCity, '|', OrgPostalCode, '|', SchoolEMail) FROM dbo.Organizations WHERE OrganizationId = $newOrg"
    $upd2 = $upd.Clone(); $upd2.organizationId = 2147483000
    $u = Invoke-Api 'PUT' 'Organization/Update' $upd2 $saToken
    Add-Case 'D1-O12' 'Update the organisation (past start allowed on edit, e-mail unchanged); an unknown one' "200 Troy|12180-1234|$($mail.newOrg); 404" "$($r.Status) $($r.Message) $city; $($u.Status)" ($r.Status -eq 200 -and $r.Message -eq 'Updated Successfully.' -and $city -eq "Troy|12180-1234|$($mail.newOrg)" -and $u.Status -eq 404)

    $r = Invoke-Upload 'Organization/UploadLogo' @{ organizationId = $newOrg } 'logo.png' $png $saToken
    $f = Get-File "Organization/GetLogo?organizationId=$newOrg" $saToken
    $stored = Get-SqlValue "SELECT Logo FROM dbo.Organizations WHERE OrganizationId = $newOrg"
    Add-Case 'D1-O13' 'Upload a PNG logo, read it back; the stored name is server-generated' "200; 200 image/png same bytes; ${newOrg}_<guid>.png" "$($r.Status) $($r.Message); $($f.Status) $($f.ContentType) same=$([Convert]::ToBase64String($f.Bytes) -eq [Convert]::ToBase64String($png)); $stored" ($r.Status -eq 200 -and $f.Status -eq 200 -and $f.ContentType -eq 'image/png' -and [Convert]::ToBase64String($f.Bytes) -eq [Convert]::ToBase64String($png) -and $stored -match "^${newOrg}_[0-9a-f]{32}\.png$")

    $r = Invoke-Upload 'Organization/UploadLogo' @{ organizationId = $newOrg } 'logo2.gif' $gif $saToken
    $stored2 = Get-SqlValue "SELECT Logo FROM dbo.Organizations WHERE OrganizationId = $newOrg"
    Add-Case 'D1-O14' 'Replace the logo with a GIF: the old file is deleted after the new one is recorded' '200, old file gone, new file present' "$($r.Status) oldExists=$(Test-Path (Join-Path $fileRoot "OrganizationLogo\$stored")) newExists=$(Test-Path (Join-Path $fileRoot "OrganizationLogo\$stored2"))" ($r.Status -eq 200 -and -not (Test-Path (Join-Path $fileRoot "OrganizationLogo\$stored")) -and (Test-Path (Join-Path $fileRoot "OrganizationLogo\$stored2")))

    $t1 = Invoke-Upload 'Organization/UploadLogo' @{ organizationId = $newOrg } 'logo.txt' $png $saToken
    $t2 = Invoke-Upload 'Organization/UploadLogo' @{ organizationId = $newOrg } 'renamed.png' $pdf $saToken
    $t3 = Invoke-Upload 'Organization/UploadLogo' @{ organizationId = $newOrg } 'big.png' $large $saToken
    Add-Case 'D1-O15' 'Logo refused: wrong extension, renamed PDF, larger than 1 MB' '400 x3 with the catalog messages' "$($t1.Status) $($t1.Message) / $($t2.Status) / $($t3.Status) $($t3.Message)" ($t1.Status -eq 400 -and $t1.Message -eq 'Invalid Request.' -and $t2.Status -eq 400 -and $t3.Status -eq 400 -and $t3.Raw -match 'Image Must Be At Most 1 MB.')

    $r = Invoke-Upload 'Organization/UploadLogo' @{ organizationId = 2147483000 } 'logo.png' $png $saToken
    Add-Case 'D1-O16' 'Logo for an unknown organisation' '404' "$($r.Status)" ($r.Status -eq 404)

    $r = Invoke-Api 'GET' "Organization/GetAccessRights?search=E2E%20Org%20N%20$tag" $null $saToken
    Add-Case 'D1-O17' 'Access rights list (licence not ended) shows the new organisation' '200, 1 row, isDmsAccess true' "$($r.Status) total=$($r.Data.totalCount) access=$(@($r.Data.items)[0].isDmsAccess)" ($r.Status -eq 200 -and $r.Data.totalCount -eq 1 -and @($r.Data.items)[0].isDmsAccess -eq $true)

    $r = Invoke-Api 'PUT' 'Organization/SaveAccessRights' @{ items = @(@{ organizationId = $newOrg; isDmsAccess = $false; isEventAccess = $false }) } $saToken
    $flag = Get-SqlValue "SELECT CAST(IsDMSAccess AS int) FROM dbo.Organizations WHERE OrganizationId = $newOrg"
    $back = Invoke-Api 'PUT' 'Organization/SaveAccessRights' @{ items = @(@{ organizationId = $newOrg; isDmsAccess = $true; isEventAccess = $false }) } $saToken
    Add-Case 'D1-O18' 'Save access rights: switch the licence off, then on' '200, flag 0, 200' "$($r.Status) $($r.Message) flag=$flag $($back.Status)" ($r.Status -eq 200 -and $r.Message -eq 'Updated Successfully.' -and $flag -eq '0' -and $back.Status -eq 200)

    $r = Invoke-Api 'PUT' 'Organization/SaveAccessRights' @{ items = @() } $saToken
    Add-Case 'D1-O19' 'Save access rights without rows' '400' "$($r.Status)" ($r.Status -eq 400)
    #endregion

    #region Donor
    $r = Invoke-Api 'GET' 'Donor/GetList' $null ''
    Add-Case 'D1-D01' 'Donor list without a token' '401' "$($r.Status)" ($r.Status -eq 401)

    $r = Invoke-Api 'GET' 'Donor/GetList' $null $donorToken
    $s = Invoke-Api 'GET' 'Donor/GetList' $null $saToken
    Add-Case 'D1-D02' 'Donor list as a Donor and as the SuperAdmin (wrong roles)' '403, 403' "$($r.Status), $($s.Status)" ($r.Status -eq 403 -and $s.Status -eq 403)

    $r = Invoke-Api 'GET' "Donor/GetList?search=$tag&pageSize=50" $null $adminToken
    $listed = @($r.Data.items | ForEach-Object { $_.userId })
    Add-Case 'D1-D03' 'Donor list of organisation A: its Admins and donors, not organisation B''s donor, no SuperAdmin' "200 donor+admin, not $donorB" "$($r.Status) total=$($r.Data.totalCount) donorA=$($listed -contains $donorA) admin=$($listed -contains $adminA) donorB=$($listed -contains $donorB)" ($r.Status -eq 200 -and $listed -contains $donorA -and $listed -contains $adminA -and -not ($listed -contains $donorB) -and -not ($r.Raw -match '(?i)password'))

    $from = (Get-Date).AddDays(1).ToString('yyyy-MM-dd'); $to = (Get-Date).AddDays(2).ToString('yyyy-MM-dd')
    $r = Invoke-Api 'GET' "Donor/GetList?search=$tag&dateFrom=$from&dateTo=$to" $null $adminToken
    $bad = Invoke-Api 'GET' "Donor/GetList?dateFrom=$to&dateTo=$from" $null $adminToken
    Add-Case 'D1-D04' 'Donor list filtered on a future join date; dateTo before dateFrom' '200 total 0; 400' "$($r.Status) total=$($r.Data.totalCount); $($bad.Status)" ($r.Status -eq 200 -and $r.Data.totalCount -eq 0 -and $bad.Status -eq 400)

    $r = Invoke-Api 'GET' "Donor/GetById?donorId=$donorA" $null $adminToken
    $o = Invoke-Api 'GET' "Donor/GetById?donorId=$donorB" $null $adminToken
    Add-Case 'D1-D05' 'Donor detail of a member; of another organisation''s donor' '200 with history; 404' "$($r.Status) $($r.Data.email) through=$($r.Data.referredThrough); $($o.Status)" ($r.Status -eq 200 -and $r.Data.email -eq $mail.donor -and $r.Data.referredThrough -like 'Organization - *' -and $o.Status -eq 404)

    $donorForm = @{ firstName = 'E2E'; lastName = 'NewDonor'; email = $mail.newDonor; phoneNumber = '5551112222'; gender = 3; homeNumber = '5553334444'; dateOfBirth = '1980-05-01'; physicalAddress1 = '1 Elm St'; physicalCity = 'Albany'; physicalState = 33; physicalZipCode = '12207'; physicalCountry = 1; sameAsPhysicalAddress = $true; educationLevel = 'BA'; password = $passNewDonor }
    $r = Invoke-Api 'POST' 'Donor/Create' $donorForm $adminToken
    $newDonor = [int]$r.Data.userId
    $row = Get-SqlValue "SELECT CONCAT(OrgId, '|', DMSRoleId, '|', IsDMSAccess, '|', Sharedthrough, '|', CreatedBy, '|', PhysicalCountry, '|', MailingCity, '|', Gender, '|', CASE WHEN JoinedDate IS NULL THEN 'null' ELSE 'set' END) FROM dbo.UserDetails WHERE UserId = $newDonor"
    Add-Case 'D1-D06' 'Add Donor: a new account in organisation A, role 3, Sharedthrough 5, the posted country, mailing copied, gender Others kept' "201, $orgA|3|1|5|$adminA|1|Albany|3|null" "$($r.Status) $($r.Message), $row" ($r.Status -eq 201 -and $r.Message -eq 'Saved Successfully.' -and $row -eq "$orgA|3|1|5|$adminA|1|Albany|3|null")

    $s = Invoke-Api 'POST' 'Authentication/SignIn' @{ email = $mail.newDonor; password = $passNewDonor } ''
    Add-Case 'D1-D07' 'The new donor signs in with the password the Admin typed' "200 role 3 org $orgA" "$($s.Status) role=$($s.Data.user.roleId) org=$($s.Data.user.organizationId)" ($s.Status -eq 200 -and $s.Data.user.roleId -eq 3 -and $s.Data.user.organizationId -eq $orgA)

    $r = Invoke-Api 'POST' 'Donor/Create' $donorForm $adminToken
    Add-Case 'D1-D08' 'Add Donor again with the same e-mail' '409 This Email Is Already A Member Of The Organization.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'This Email Is Already A Member Of The Organization.')

    $joinForm = $donorForm.Clone(); $joinForm.email = $mail.existing; $joinForm.firstName = 'Ignored'
    $r = Invoke-Api 'POST' 'Donor/Create' $joinForm $adminToken
    $ref = Get-SqlValue "SELECT CONCAT(COUNT(*), '|', MAX(DMSRoleId), '|', MAX(CAST(IsDMSAccess AS int)), '|', MAX(Isaccepted)) FROM Donor.Ref_DonorDetails WHERE DonorId = $existingId AND OrgId = $orgA"
    $name = Get-SqlValue "SELECT FirstName FROM dbo.UserDetails WHERE UserId = $existingId"
    Add-Case 'D1-D09' 'Add Donor with the e-mail of another organisation''s account: joins (Ref row role 3), keeps its own profile' '200, 1|3|1|1, name E2E' "$($r.Status) $($r.Message), $ref, name=$name" ($r.Status -eq 200 -and $r.Message -eq 'The Existing Account Was Added To The Organization.' -and $ref -eq '1|3|1|1' -and $name -eq 'E2E' -and [int]$r.Data.userId -eq $existingId)

    $badForm = $donorForm.Clone(); $badForm.email = "$tag.bad$domain"; $badForm.phoneNumber = '(555) 111-2222'; $badForm.physicalZipCode = '1'; $badForm.gender = 5
    $r = Invoke-Api 'POST' 'Donor/Create' $badForm $adminToken
    Add-Case 'D1-D10' 'Add Donor with an invalid body (masked phone, zip, gender)' '400 with 3 field errors' "$($r.Status) errors=$(@($r.Body.errors).Count)" ($r.Status -eq 400 -and @($r.Body.errors).Count -ge 3)

    $lookupForm = $donorForm.Clone(); $lookupForm.email = "$tag.lookup$domain"; $lookupForm.physicalState = 99999
    $r = Invoke-Api 'POST' 'Donor/Create' $lookupForm $adminToken
    Add-Case 'D1-D11' 'Add Donor with a state id that is not in the look-up list' '422 Select A Valid State And Country.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'Select A Valid State And Country.')

    $edit = @{ donorId = $donorA; firstName = 'E2E'; lastName = 'Donor'; phoneNumber = '5550000005'; gender = 3; workNumber = '5559998888'; interests = 'Choir'; sameAsPhysicalAddress = $false; mailingCity = 'Troy'; mailingState = 33; mailingCountry = 1 }
    $r = Invoke-Api 'PUT' 'Donor/Update' $edit $adminToken
    $row = Get-SqlValue "SELECT CONCAT(Gender, '|', WorkNumber, '|', Interests, '|', MailingCity, '|', Email) FROM dbo.UserDetails WHERE UserId = $donorA"
    $other = $edit.Clone(); $other.donorId = $donorB
    $o = Invoke-Api 'PUT' 'Donor/Update' $other $adminToken
    Add-Case 'D1-D12' 'Admin edits a donor (e-mail never changed); another organisation''s donor' "200 3|5559998888|Choir|Troy|$($mail.donor); 404" "$($r.Status) $row; $($o.Status)" ($r.Status -eq 200 -and $r.Message -eq 'Updated Successfully.' -and $row -eq "3|5559998888|Choir|Troy|$($mail.donor)" -and $o.Status -eq 404)

    $r = Invoke-Api 'PUT' 'Donor/SetPassword' @{ donorId = $newDonor; newPassword = $passSet } $adminToken
    $s = Invoke-Api 'POST' 'Authentication/SignIn' @{ email = $mail.newDonor; password = $passSet } ''
    $a = Invoke-Api 'PUT' 'Donor/SetPassword' @{ donorId = $admin2; newPassword = $passSet } $adminToken
    $w = Invoke-Api 'PUT' 'Donor/SetPassword' @{ donorId = $newDonor; newPassword = 'weakpassword' } $adminToken
    $x = Invoke-Api 'PUT' 'Donor/SetPassword' @{ donorId = $donorB; newPassword = $passSet } $adminToken
    Add-Case 'D1-D13' 'Set Password: a donor (then signs in with it); an Admin; a weak password; another organisation''s donor' '200 + 200; 422; 400; 404' "$($r.Status) $($r.Message) + $($s.Status); $($a.Status); $($w.Status); $($x.Status)" ($r.Status -eq 200 -and $r.Message -eq 'Password Set Successfully.' -and $s.Status -eq 200 -and $a.Status -eq 422 -and $w.Status -eq 400 -and $x.Status -eq 404 -and -not ($r.Raw -match [regex]::Escape($passSet)))

    $r = Invoke-Api 'PUT' 'Donor/ChangeRole' @{ donorId = $donorA; roleId = 2 } $adminToken
    $flag = Get-SqlValue "SELECT CONCAT(DMSRoleId, '|', CAST(IsDMSRoleChanged AS int)) FROM dbo.UserDetails WHERE UserId = $donorA"
    $again = Invoke-Api 'PUT' 'Donor/ChangeRole' @{ donorId = $donorA; roleId = 2 } $adminToken
    $d = Invoke-Api 'PUT' 'Donor/ChangeRole' @{ donorId = $donorA; roleId = 3 } $adminToken
    Add-Case 'D1-D14' 'Promote a donor; promote again (already Admin); demote the promoted Admin' '200 2|1; 422; 200' "$($r.Status) $($r.Message) $flag; $($again.Status) $($again.Message); $($d.Status)" ($r.Status -eq 200 -and $r.Message -eq 'Permission Updated Successfully.' -and $flag -eq '2|1' -and $again.Status -eq 422 -and $again.Message -eq 'Only A Donor Can Be Promoted.' -and $d.Status -eq 200)

    $n = Invoke-Api 'PUT' 'Donor/ChangeRole' @{ donorId = $admin2; roleId = 3 } $adminToken
    $self = Invoke-Api 'PUT' 'Donor/ChangeRole' @{ donorId = $adminA; roleId = 3 } $adminToken
    $role1 = Invoke-Api 'PUT' 'Donor/ChangeRole' @{ donorId = $donorA; roleId = 1 } $adminToken
    $o = Invoke-Api 'PUT' 'Donor/ChangeRole' @{ donorId = $donorB; roleId = 2 } $adminToken
    Add-Case 'D1-D15' 'Demote rules: an Admin not promoted from donor; oneself; role 1 asked; another organisation''s donor' '422; 422; 400; 404' "$($n.Status) $($n.Message); $($self.Status) $($self.Message); $($role1.Status); $($o.Status)" ($n.Status -eq 422 -and $n.Message -eq 'Only An Admin Promoted From Donor Can Be Demoted.' -and $self.Status -eq 422 -and $self.Message -eq 'You Cannot Demote Yourself.' -and $role1.Status -eq 400 -and $o.Status -eq 404)

    $r = Invoke-Upload 'Donor/UploadPhoto' @{ donorId = $donorA } 'me.png' $png $adminToken
    $f = Get-File "Donor/GetPhoto?donorId=$donorA" $adminToken
    $t1 = Invoke-Upload 'Donor/UploadPhoto' @{ donorId = $donorA } 'renamed.jpg' $gif $adminToken
    $t2 = Invoke-Upload 'Donor/UploadPhoto' @{ donorId = $donorA } 'big.png' $large $adminToken
    $o = Invoke-Upload 'Donor/UploadPhoto' @{ donorId = $donorB } 'me.png' $png $adminToken
    $of = Get-File "Donor/GetPhoto?donorId=$donorB" $adminToken
    Add-Case 'D1-D16' 'Donor photo: upload and read back; a GIF named .jpg; over 1 MB; another organisation''s donor (upload and read)' '200 + 200 image/png; 400; 400; 404; 404' "$($r.Status) + $($f.Status) $($f.ContentType); $($t1.Status); $($t2.Status); $($o.Status); $($of.Status)" ($r.Status -eq 200 -and $f.Status -eq 200 -and $f.ContentType -eq 'image/png' -and $t1.Status -eq 400 -and $t2.Status -eq 400 -and $o.Status -eq 404 -and $of.Status -eq 404)

    $r = Invoke-Api 'GET' "Donor/GetGroups?search=E2E%20Group" $null $adminToken
    $groups = @($r.Data.items | ForEach-Object { $_.groupId })
    $m = Invoke-Api 'GET' "Donor/GetGroupMembers?groupId=$groupA" $null $adminToken
    $o = Invoke-Api 'GET' "Donor/GetGroupMembers?groupId=$groupB" $null $adminToken
    Add-Case 'D1-D17' 'Groups of the organisation and the members of one; a group of another organisation' '200 group A only, 1 joined member; 404' "$($r.Status) A=$($groups -contains $groupA) B=$($groups -contains $groupB); $($m.Status) $(@($m.Data)[0].statusName) $(@($m.Data)[0].name); $($o.Status)" ($r.Status -eq 200 -and $groups -contains $groupA -and -not ($groups -contains $groupB) -and $m.Status -eq 200 -and @($m.Data).Count -eq 1 -and @($m.Data)[0].statusName -eq 'Joined' -and @($m.Data)[0].name -eq 'Donor, E2E' -and $o.Status -eq 404)

    $r = Invoke-Api 'GET' "Donor/GetRights?search=$tag&pageSize=50" $null $adminToken
    $rights = @($r.Data.items | ForEach-Object { $_.userId })
    Add-Case 'D1-D18' 'Donor rights: role-3 members who signed in once (not the Admins, not the never-signed-in new donor)' '200 donor A listed, Admin not' "$($r.Status) donorA=$($rights -contains $donorA) admin=$($rights -contains $adminA)" ($r.Status -eq 200 -and $rights -contains $donorA -and -not ($rights -contains $adminA))

    $r = Invoke-Api 'PUT' 'Donor/SaveRights' @{ items = @(@{ userId = $donorA; isDmsAccess = $false }, @{ userId = $donorB; isDmsAccess = $false }, @{ userId = $admin2; isDmsAccess = $false }) } $adminToken
    $flags = Get-SqlValue "SELECT CONCAT((SELECT CAST(IsDMSAccess AS int) FROM dbo.UserDetails WHERE UserId = $donorA), '|', (SELECT CAST(IsDMSAccess AS int) FROM dbo.UserDetails WHERE UserId = $donorB), '|', (SELECT CAST(IsDMSAccess AS int) FROM dbo.UserDetails WHERE UserId = $admin2))"
    $l = Invoke-Api 'GET' "Donor/GetList?search=$tag&pageSize=50" $null $adminToken
    $back = Invoke-Api 'PUT' 'Donor/SaveRights' @{ items = @(@{ userId = $donorA; isDmsAccess = $true }) } $adminToken
    Add-Case 'D1-D19' 'Save rights: only the role-3 member of the organisation is switched off (not another organisation''s donor, not an Admin); it leaves the donor list' '200 0|1|1, not listed, 200' "$($r.Status) $flags listed=$(@($l.Data.items | ForEach-Object { $_.userId }) -contains $donorA) $($back.Status)" ($r.Status -eq 200 -and $flags -eq '0|1|1' -and -not (@($l.Data.items | ForEach-Object { $_.userId }) -contains $donorA) -and $back.Status -eq 200)

    $a = Invoke-Api 'DELETE' "Donor/Delete?donorId=$admin2" $null $adminToken
    $o = Invoke-Api 'DELETE' "Donor/Delete?donorId=$donorB" $null $adminToken
    $r = Invoke-Api 'DELETE' "Donor/Delete?donorId=$newDonor" $null $adminToken
    $g = Invoke-Api 'GET' "Donor/GetById?donorId=$newDonor" $null $adminToken
    $flag = Get-SqlValue "SELECT CAST(IsDeleted AS int) FROM dbo.UserDetails WHERE UserId = $newDonor"
    Add-Case 'D1-D20' 'Delete: an Admin (not a donor); another organisation''s donor; a donor (soft delete, then 404)' '422; 404; 200 + 404, IsDeleted 1' "$($a.Status) $($a.Message); $($o.Status); $($r.Status) $($r.Message) + $($g.Status) flag=$flag" ($a.Status -eq 422 -and $a.Message -eq 'Only Donors Can Be Deleted.' -and $o.Status -eq 404 -and $r.Status -eq 200 -and $r.Message -eq 'Deleted Successfully.' -and $g.Status -eq 404 -and $flag -eq '1')

    $r = Invoke-Api 'POST' 'Donor/Create' $donorForm $adminToken
    $flag = Get-SqlValue "SELECT CAST(IsDeleted AS int) FROM dbo.UserDetails WHERE UserId = $newDonor"
    Add-Case 'D1-D21' 'Add Donor with the e-mail of the deleted donor: restored (legacy reactivation)' '200 The Donor Was Restored To The Organization., IsDeleted 0' "$($r.Status) $($r.Message) flag=$flag" ($r.Status -eq 200 -and $r.Message -eq 'The Donor Was Restored To The Organization.' -and $flag -eq '0')

    $j = Invoke-Api 'DELETE' "Donor/Delete?donorId=$existingId" $null $adminToken
    $ref = Get-SqlValue "SELECT CONCAT((SELECT CAST(IsDeleted AS int) FROM dbo.UserDetails WHERE UserId = $existingId), '|', (SELECT MAX(CAST(IsDeleted AS int)) FROM Donor.Ref_DonorDetails WHERE DonorId = $existingId AND OrgId = $orgA))"
    Add-Case 'D1-D22' 'Delete a donor whose home is another organisation: only the membership of organisation A is removed' '200, account 0, membership 1' "$($j.Status) $ref" ($j.Status -eq 200 -and $ref -eq '0|1')
    #endregion

    #region Profile
    $r = Invoke-Api 'GET' 'Profile/Get' $null ''
    Add-Case 'D1-P01' 'Profile without a token' '401' "$($r.Status)" ($r.Status -eq 401)

    $r = Invoke-Api 'GET' 'Profile/Get' $null $saToken
    Add-Case 'D1-P02' 'Profile as the SuperAdmin (wrong role)' '403' "$($r.Status)" ($r.Status -eq 403)

    $r = Invoke-Api 'GET' 'Profile/Get' $null $donorToken
    Add-Case 'D1-P03' 'My Profile of the donor: own account, history, no password' "200 $($mail.donor)" "$($r.Status) $($r.Data.email) user=$($r.Data.userId) joined=$([bool]$r.Data.joinedOn)" ($r.Status -eq 200 -and $r.Data.email -eq $mail.donor -and $r.Data.userId -eq $donorA -and [bool]$r.Data.joinedOn -and -not ($r.Raw -match '(?i)password'))

    $mine = @{ firstName = 'E2E'; lastName = 'Donor'; phoneNumber = '5550000005'; gender = 3; occupation = 'Teacher'; physicalState = 33; physicalCountry = 1; sameAsPhysicalAddress = $true; physicalCity = 'Albany'; email = 'hijack@example.org'; userId = $donorB }
    $r = Invoke-Api 'PUT' 'Profile/Update' $mine $donorToken
    $row = Get-SqlValue "SELECT CONCAT(Gender, '|', Occupation, '|', MailingCity, '|', Email) FROM dbo.UserDetails WHERE UserId = $donorA"
    $other = Get-SqlValue "SELECT ISNULL(Occupation, '') FROM dbo.UserDetails WHERE UserId = $donorB"
    Add-Case 'D1-P04' 'Save My Profile: an e-mail or user id in the body is ignored; gender Others kept' "200 3|Teacher|Albany|$($mail.donor), other untouched" "$($r.Status) $row other='$other'" ($r.Status -eq 200 -and $r.Message -eq 'Updated Successfully.' -and $row -eq "3|Teacher|Albany|$($mail.donor)" -and $other -eq '')

    $bad = $mine.Clone(); $bad.firstName = ''; $bad.phoneNumber = '12'
    $r = Invoke-Api 'PUT' 'Profile/Update' $bad $donorToken
    $lk = $mine.Clone(); $lk.physicalCountry = 99999
    $l = Invoke-Api 'PUT' 'Profile/Update' $lk $donorToken
    Add-Case 'D1-P05' 'Save My Profile: invalid body; unknown country id' '400; 422' "$($r.Status); $($l.Status) $($l.Message)" ($r.Status -eq 400 -and $l.Status -eq 422)

    $r = Invoke-Upload 'Profile/UploadPhoto' @{} 'me.gif' $gif $donorToken
    $f = Get-File 'Profile/GetPhoto' $donorToken
    $t = Invoke-Upload 'Profile/UploadPhoto' @{} 'me.png' $pdf $donorToken
    $stored = Get-SqlValue "SELECT Image FROM dbo.UserDetails WHERE UserId = $donorA"
    Add-Case 'D1-P06' 'My photo: upload a GIF and read it back (named after the token user); a renamed PDF' "200 + 200 image/gif, ${donorA}_<guid>.gif; 400" "$($r.Status) + $($f.Status) $($f.ContentType) $stored; $($t.Status)" ($r.Status -eq 200 -and $f.Status -eq 200 -and $f.ContentType -eq 'image/gif' -and $stored -match "^${donorA}_[0-9a-f]{32}\.gif$" -and $t.Status -eq 400)

    $r = Invoke-Api 'GET' 'Profile/Get' $null $adminToken
    Add-Case 'D1-P07' 'My Profile of an Admin' "200 $($mail.admin)" "$($r.Status) $($r.Data.email)" ($r.Status -eq 200 -and $r.Data.email -eq $mail.admin)
    #endregion

    #region Group
    $donorBToken = Get-Token $mail.donorB $pass.donorB
    $existingToken = Get-Token $mail.existing $pass.existing
    $mail.pending = "$tag.pending$domain"; $mail.signup = "$tag.signup$domain"; $passSignup = New-Password

    $r = Invoke-Api 'GET' 'Group/GetCreated' $null ''
    $a = Invoke-Api 'GET' 'Group/GetCreated' $null $adminToken
    Add-Case 'D1-G01' 'Created groups without a token; as an Admin (wrong role)' '401; 403' "$($r.Status); $($a.Status)" ($r.Status -eq 401 -and $a.Status -eq 403)

    $r = Invoke-Api 'POST' 'Group/Create' @{ groupName = "E2E Group C $tag"; purpose = 'E2E family'; isFamilyGroup = $true; createdBy = $donorB; orgId = $orgB } $donorToken
    $groupC = [int]$r.Data.groupId
    $row = Get-SqlValue "SELECT CONCAT(g.CreatedBy, '|', g.OrgId, '|', CAST(g.IsFamilyGroup AS int), '|', m.DonorId, '|', CAST(m.IsGroupAdmin AS int), '|', m.StatusId, '|', m.IsSuperAdmin) FROM Donor.GroupsDetails AS g INNER JOIN Donor.DonorGroupMembers AS m ON m.GroupId = g.GroupId WHERE g.GroupId = $groupC"
    Add-Case 'D1-G02' 'Create a family group: creator and organisation from the token (body ids ignored), creator joined as admin' "201, $donorA|$orgA|1|$donorA|1|2|1" "$($r.Status) $($r.Message), $row" ($r.Status -eq 201 -and $r.Message -eq 'Saved Successfully.' -and $row -eq "$donorA|$orgA|1|$donorA|1|2|1")

    $r = Invoke-Api 'POST' 'Group/Create' @{ groupName = ''; purpose = '' } $donorToken
    Add-Case 'D1-G03' 'Create a group without name and purpose' '400 with 2 field errors' "$($r.Status) errors=$(@($r.Body.errors).Count)" ($r.Status -eq 400 -and @($r.Body.errors).Count -eq 2)

    $r = Invoke-Api 'GET' "Group/GetCreated?search=E2E%20Group&pageSize=50" $null $donorToken
    $created = @($r.Data.items | ForEach-Object { $_.groupId })
    Add-Case 'D1-G04' 'Created groups of donor A: groups A and C, not B' '200 A, C' "$($r.Status) A=$($created -contains $groupA) C=$($created -contains $groupC) B=$($created -contains $groupB)" ($r.Status -eq 200 -and $created -contains $groupA -and $created -contains $groupC -and -not ($created -contains $groupB))

    $r = Invoke-Api 'PUT' 'Group/Update' @{ groupId = $groupC; groupName = "E2E Group C $tag"; purpose = 'E2E renamed' } $donorToken
    $o = Invoke-Api 'PUT' 'Group/Update' @{ groupId = $groupB; groupName = "E2E Group B $tag"; purpose = 'hijack' } $donorToken
    $purpose = Get-SqlValue "SELECT Purpose FROM Donor.GroupsDetails WHERE GroupId = $groupC"
    Add-Case 'D1-G05' 'Update the group; a group of another donor (not a member)' '200 E2E renamed; 404' "$($r.Status) $purpose; $($o.Status)" ($r.Status -eq 200 -and $r.Message -eq 'Updated Successfully.' -and $purpose -eq 'E2E renamed' -and $o.Status -eq 404)

    $r = Invoke-Api 'POST' 'Group/Invite' @{ groupId = $groupC; emails = @($mail.donorB, $mail.pending, $mail.donor) } $donorToken
    $rows = Get-SqlValue "SELECT CONCAT((SELECT CONCAT(StatusId, ':', InvitedBy) FROM Donor.DonorGroupMembers WHERE GroupId = $groupC AND DonorId = $donorB), '|', (SELECT COUNT(*) FROM Donor.Ref_NewGroupMemberDetails WHERE GroupId = $groupC AND Email = '$($mail.pending)'), '|', (SELECT COUNT(*) FROM Donor.DonorGroupMembers WHERE GroupId = $groupC AND DonorId = 0 AND IsNewToSystem = 1 AND Email = '$($mail.pending)'))"
    Add-Case 'D1-G06' 'Invite an account, an unknown e-mail and oneself: 1 invited, 1 pending (invitation + placeholder), oneself listed as already a member' "200 1/1 [$($mail.donor)], 1:$donorA|1|1" "$($r.Status) $($r.Data.invited)/$($r.Data.pending) [$(@($r.Data.alreadyMembers) -join ',')], $rows" ($r.Status -eq 200 -and $r.Data.invited -eq 1 -and $r.Data.pending -eq 1 -and (@($r.Data.alreadyMembers) -join ',') -eq $mail.donor -and $rows -eq "1:$donorA|1|1")

    $r = Invoke-Api 'POST' 'Group/Invite' @{ groupId = $groupC; emails = @($mail.donorB, $mail.pending) } $donorToken
    $bad = Invoke-Api 'POST' 'Group/Invite' @{ groupId = $groupC; emails = @('not-an-email') } $donorToken
    Add-Case 'D1-G07' 'Invite the same e-mails again; an invalid e-mail' '409 Group Member Exists Already.; 400' "$($r.Status) $($r.Message); $($bad.Status)" ($r.Status -eq 409 -and $r.Message -eq 'Group Member Exists Already.' -and $bad.Status -eq 400)

    $u = Invoke-Api 'PUT' 'Group/Update' @{ groupId = $groupC; groupName = 'Hijack'; purpose = 'Hijack' } $donorBToken
    $i = Invoke-Api 'POST' 'Group/Invite' @{ groupId = $groupC; emails = @($mail.existing) } $donorBToken
    $p = Invoke-Api 'GET' "Group/GetPendingInvitations?groupId=$groupC" $null $donorBToken
    Add-Case 'D1-G08' 'A group the caller does not administer (invited member B): update, invite, pending list refused' '403 x3 Only A Group Admin Can Change This Group.' "$($u.Status) $($u.Message); $($i.Status); $($p.Status)" ($u.Status -eq 403 -and $u.Message -eq 'Only A Group Admin Can Change This Group.' -and $i.Status -eq 403 -and $p.Status -eq 403)

    $r = Invoke-Api 'GET' "Group/GetReferred?search=E2E%20Group" $null $donorBToken
    $ref = @($r.Data.items | Where-Object { $_.groupId -eq $groupC })
    $g = Invoke-Api 'GET' "Group/GetById?groupId=$groupC" $null $donorBToken
    $x = Invoke-Api 'GET' "Group/GetById?groupId=$groupA" $null $donorBToken
    Add-Case 'D1-G09' 'Referred groups of B: the invitation (status 1, invited by Donor, E2E); B reads the group (2 members, no placeholder); a group B is not in' '200 1 Donor, E2E; 200 2; 404' "$($r.Status) $($ref[0].myStatusId) $($ref[0].invitedBy); $($g.Status) $(@($g.Data.members).Count); $($x.Status)" ($r.Status -eq 200 -and $ref.Count -eq 1 -and $ref[0].myStatusId -eq 1 -and $ref[0].invitedBy -eq 'Donor, E2E' -and $g.Status -eq 200 -and @($g.Data.members).Count -eq 2 -and $x.Status -eq 404)

    $m = Invoke-Api 'PUT' 'Group/MarkRead' @{ groupId = $groupC } $donorBToken
    $read = Get-SqlValue "SELECT CAST(IsReaded AS int) FROM Donor.DonorGroupMembers WHERE GroupId = $groupC AND DonorId = $donorB"
    $r = Invoke-Api 'PUT' 'Group/Respond' @{ groupId = $groupC; accept = $true } $donorBToken
    $again = Invoke-Api 'PUT' 'Group/Respond' @{ groupId = $groupC; accept = $true } $donorBToken
    $status = Get-SqlValue "SELECT CONCAT(StatusId, '|', CASE WHEN AcceptedDate IS NULL THEN 'null' ELSE 'set' END) FROM Donor.DonorGroupMembers WHERE GroupId = $groupC AND DonorId = $donorB"
    Add-Case 'D1-G10' 'B marks the invitation read, joins; answering again' '200 read 1; 200 Joined Successfully. 2|set; 404' "$($m.Status) read=$read; $($r.Status) $($r.Message) $status; $($again.Status)" ($m.Status -eq 200 -and $read -eq '1' -and $r.Status -eq 200 -and $r.Message -eq 'Joined Successfully.' -and $status -eq '2|set' -and $again.Status -eq 404)

    $memberB = [int](Get-SqlValue "SELECT GMemberId FROM Donor.DonorGroupMembers WHERE GroupId = $groupC AND DonorId = $donorB")
    $memberA = [int](Get-SqlValue "SELECT GMemberId FROM Donor.DonorGroupMembers WHERE GroupId = $groupC AND DonorId = $donorA")
    $r = Invoke-Api 'PUT' 'Group/UpdateMembers' @{ groupId = $groupC; members = @(@{ memberId = $memberB; isGroupAdmin = $false; relationType = 102 }, @{ memberId = $memberA; isGroupAdmin = $false; relationType = $null }) } $donorToken
    $row = Get-SqlValue "SELECT CONCAT((SELECT CONCAT(CAST(IsGroupAdmin AS int), ':', RelationType) FROM Donor.DonorGroupMembers WHERE GMemberId = $memberB), '|', (SELECT CAST(IsGroupAdmin AS int) FROM Donor.DonorGroupMembers WHERE GMemberId = $memberA))"
    $bad = Invoke-Api 'PUT' 'Group/UpdateMembers' @{ groupId = $groupC; members = @(@{ memberId = $memberB; isGroupAdmin = $false; relationType = 121 }) } $donorToken
    Add-Case 'D1-G11' 'Save members: B Father (102), not admin; the creator stays admin; relation type 121' '200 0:102|1; 400' "$($r.Status) $row; $($bad.Status)" ($r.Status -eq 200 -and $row -eq '0:102|1' -and $bad.Status -eq 400)

    $p = Invoke-Api 'GET' "Group/GetPendingInvitations?groupId=$groupC" $null $donorToken
    Add-Case 'D1-G12' 'Pending invitations of the group (admin)' "200 [$($mail.pending)] invited by Donor, E2E" "$($p.Status) [$(@($p.Data | ForEach-Object { $_.email }) -join ',')] $(@($p.Data)[0].invitedBy)" ($p.Status -eq 200 -and (@($p.Data | ForEach-Object { $_.email }) -join ',') -eq $mail.pending -and @($p.Data)[0].invitedBy -eq 'Donor, E2E')
    $pendingId = [int]@($p.Data)[0].invitationId

    $r = Invoke-Api 'POST' 'Group/Invite' @{ groupId = $groupC; emails = @($mail.signup) } $donorToken
    $s = Invoke-Api 'POST' 'Registration/SignUp' @{ organizationId = $orgA; firstName = 'E2E'; lastName = 'Signup'; email = $mail.signup; password = $passSignup } ''
    $signupId = [int](Get-SqlValue "SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.signup)'")
    $link = Get-SqlValue "SELECT CONCAT(StatusId, '|', CAST(IsNewToSystem AS int), '|', (SELECT COUNT(*) FROM Donor.DonorGroupMembers WHERE GroupId = $groupC AND DonorId = 0 AND Email = '$($mail.signup)')) FROM Donor.DonorGroupMembers WHERE GroupId = $groupC AND DonorId = $signupId"
    $signupToken = Get-Token $mail.signup $passSignup
    $l = Invoke-Api 'GET' 'Group/GetReferred' $null $signupToken
    Add-Case 'D1-G13' 'Sign-up of an invited e-mail links the pending invitation (stays Invited; listed in Referred Groups of the new donor)' '200 pending 1; 201; 1|0|0; listed' "$($r.Status) pending=$($r.Data.pending); $($s.Status); $link; listed=$(@($l.Data.items | Where-Object { $_.groupId -eq $groupC }).Count)" ($r.Status -eq 200 -and $r.Data.pending -eq 1 -and $s.Status -eq 201 -and $link -eq '1|0|0' -and @($l.Data.items | Where-Object { $_.groupId -eq $groupC -and $_.myStatusId -eq 1 }).Count -eq 1)

    $memberS = [int](Get-SqlValue "SELECT GMemberId FROM Donor.DonorGroupMembers WHERE GroupId = $groupC AND DonorId = $signupId")
    $self = Invoke-Api 'DELETE' "Group/RemoveMember?groupId=$groupC&memberId=$memberA" $null $donorToken
    $r = Invoke-Api 'DELETE' "Group/RemoveMember?groupId=$groupC&memberId=$memberS" $null $donorToken
    $status = Get-SqlValue "SELECT CONCAT(StatusId, '|', CAST(IsDeleted AS int), '|', Deletedby) FROM Donor.DonorGroupMembers WHERE GMemberId = $memberS"
    Add-Case 'D1-G14' 'Remove members: oneself; the signed-up member' "422 Use Exit To Leave The Group.; 200 5|1|$donorA" "$($self.Status) $($self.Message); $($r.Status) $status" ($self.Status -eq 422 -and $self.Message -eq 'Use Exit To Leave The Group.' -and $r.Status -eq 200 -and $status -eq "5|1|$donorA")

    $r = Invoke-Api 'PUT' 'Group/Exit' @{ groupId = $groupC } $donorToken
    $rows = Get-SqlValue "SELECT CONCAT((SELECT CONCAT(StatusId, ':', IsSuperAdmin) FROM Donor.DonorGroupMembers WHERE GMemberId = $memberA), '|', (SELECT CAST(IsGroupAdmin AS int) FROM Donor.DonorGroupMembers WHERE GMemberId = $memberB))"
    $u = Invoke-Api 'PUT' 'Group/Update' @{ groupId = $groupC; groupName = "E2E Group C $tag"; purpose = 'After exit' } $donorToken
    $c = Invoke-Api 'DELETE' "Group/RemoveMember?groupId=$groupC&memberId=$memberA" $null $donorBToken
    Add-Case 'D1-G15' 'The creator (admin) exits: admin handed to B (legacy); the creator can no longer edit; B cannot remove the exited row of the creator (only invited or joined rows, legacy edit form)' '200 Exited Successfully. 4:0|1; 403; 404' "$($r.Status) $($r.Message) $rows; $($u.Status); $($c.Status) $($c.Message)" ($r.Status -eq 200 -and $r.Message -eq 'Exited Successfully.' -and $rows -eq '4:0|1' -and $u.Status -eq 403 -and $c.Status -eq 404)

    $r = Invoke-Api 'DELETE' "Group/DeletePendingInvitation?groupId=$groupC&invitationId=$pendingId" $null $donorBToken
    $left = Get-SqlValue "SELECT CONCAT((SELECT COUNT(*) FROM Donor.Ref_NewGroupMemberDetails WHERE GroupId = $groupC AND Email = '$($mail.pending)'), '|', (SELECT COUNT(*) FROM Donor.DonorGroupMembers WHERE GroupId = $groupC AND Email = '$($mail.pending)'))"
    Add-Case 'D1-G16' 'B (admin now) deletes the pending invitation: the invitation and its placeholder are gone' '200 0|0' "$($r.Status) $($r.Message) $left" ($r.Status -eq 200 -and $r.Message -eq 'Deleted Successfully.' -and $left -eq '0|0')

    $r = Invoke-Api 'PUT' 'Group/Exit' @{ groupId = $groupC } $donorBToken
    $again = Invoke-Api 'PUT' 'Group/Exit' @{ groupId = $groupC } $donorBToken
    $d = Invoke-Api 'DELETE' "Group/Delete?groupId=$groupC" $null $donorBToken
    Add-Case 'D1-G17' 'B exits; exits again; deletes the group (neither creator nor admin)' '200; 422 Only A Joined Member Can Exit The Group.; 403' "$($r.Status); $($again.Status) $($again.Message); $($d.Status)" ($r.Status -eq 200 -and $again.Status -eq 422 -and $again.Message -eq 'Only A Joined Member Can Exit The Group.' -and $d.Status -eq 403)

    $r = Invoke-Api 'DELETE' "Group/Delete?groupId=$groupC" $null $donorToken
    $flag = Get-SqlValue "SELECT CONCAT(CAST(IsDeleted AS int), '|', DeletedBy) FROM Donor.GroupsDetails WHERE GroupId = $groupC"
    $g = Invoke-Api 'GET' "Group/GetById?groupId=$groupC" $null $donorToken
    Add-Case 'D1-G18' 'The creator deletes the group (soft delete); it is no longer found' "200 1|$donorA; 404" "$($r.Status) $($r.Message) $flag; $($g.Status)" ($r.Status -eq 200 -and $r.Message -eq 'Deleted Successfully.' -and $flag -eq "1|$donorA" -and $g.Status -eq 404)

    $i = Invoke-Api 'POST' 'Group/Invite' @{ groupId = $groupA; emails = @($mail.existing) } $donorToken
    $r = Invoke-Api 'PUT' 'Group/Respond' @{ groupId = $groupA; accept = $false } $existingToken
    $status = Get-SqlValue "SELECT CONCAT(StatusId, '|', CASE WHEN RejectedDate IS NULL THEN 'null' ELSE 'set' END) FROM Donor.DonorGroupMembers WHERE GroupId = $groupA AND DonorId = $existingId"
    $re = Invoke-Api 'POST' 'Group/Invite' @{ groupId = $groupA; emails = @($mail.existing) } $donorToken
    $status2 = Get-SqlValue "SELECT CONCAT(StatusId, '|', CASE WHEN RejectedDate IS NULL THEN 'null' ELSE 'set' END, '|', (SELECT COUNT(*) FROM Donor.DonorGroupMembers WHERE GroupId = $groupA AND DonorId = $existingId)) FROM Donor.DonorGroupMembers WHERE GroupId = $groupA AND DonorId = $existingId"
    Add-Case 'D1-G19' 'An account of another organisation is invited and rejects; invited again (legacy re-invite of the same row)' '200; 200 Rejected Successfully. 3|set; 200 1|null|1' "$($i.Status); $($r.Status) $($r.Message) $status; $($re.Status) $status2" ($i.Status -eq 200 -and $r.Status -eq 200 -and $r.Message -eq 'Rejected Successfully.' -and $status -eq '3|set' -and $re.Status -eq 200 -and $re.Data.invited -eq 1 -and $status2 -eq '1|null|1')
    #endregion

    #region Membership
    $adminBId = [int](Get-SqlValue "SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.adminB)'")
    $refs = Get-SqlValue @"
INSERT INTO Donor.Ref_DonorDetails (DonorId, OrgId, InvitedBy, InvitedOn, IsDeleted, Createdby, IsLastInsertedRow, Isaccepted, Issubscribed, DMSRoleId, IsDMSAccess, IsOptionCUser, OptionCUserId)
VALUES ($donorA, $orgB, $adminBId, GETDATE(), 0, $adminBId, 0, 0, 1, 3, 1, 0, 0), ($donorA, $newOrg, $adminA, GETDATE(), 0, $adminA, 0, 0, 1, 3, 1, 0, 0);
SELECT CONCAT((SELECT Ref_DonorId FROM Donor.Ref_DonorDetails WHERE DonorId = $donorA AND OrgId = $orgB), '|', (SELECT Ref_DonorId FROM Donor.Ref_DonorDetails WHERE DonorId = $donorA AND OrgId = $newOrg));
"@
    $refB = [int]$refs.Split('|')[0]; $refN = [int]$refs.Split('|')[1]

    $r = Invoke-Api 'GET' 'Membership/GetList?status=Referred' $null ''
    $a = Invoke-Api 'GET' 'Membership/GetList?status=Referred' $null $adminToken
    Add-Case 'D1-M01' 'Organisation view without a token; as an Admin (wrong role)' '401; 403' "$($r.Status); $($a.Status)" ($r.Status -eq 401 -and $a.Status -eq 403)

    $r = Invoke-Api 'GET' 'Membership/GetList?status=Referred&pageSize=50' $null $donorToken
    $homeRow = @($r.Data.items | Where-Object { $_.organizationId -eq $orgA })
    $i = Invoke-Api 'GET' "Membership/GetList?status=Invited&search=E2E%20Org&pageSize=50" $null $donorToken
    $inv = @($i.Data.items | ForEach-Object { $_.organizationId })
    $invB = @($i.Data.items | Where-Object { $_.organizationId -eq $orgB })
    $bad = Invoke-Api 'GET' 'Membership/GetList?status=Other' $null $donorToken
    Add-Case 'D1-M02' 'Referred: the home organisation (membership 0); Invited: organisations B and N, B invited by AdminB, E2E; an unknown list' '200 home; 200 B, N; 400' "$($r.Status) home=$($homeRow.Count) id=$($homeRow[0].membershipId); $($i.Status) [$($inv -join ',')] $($invB[0].referredBy); $($bad.Status)" ($r.Status -eq 200 -and $homeRow.Count -eq 1 -and $homeRow[0].membershipId -eq 0 -and $i.Status -eq 200 -and $inv -contains $orgB -and $inv -contains $newOrg -and $invB[0].referredBy -eq 'AdminB, E2E' -and $bad.Status -eq 400)

    $r = Invoke-Api 'PUT' 'Membership/Respond' @{ membershipId = $refB; accept = $true } $donorToken
    $row = Get-SqlValue "SELECT CONCAT(Isaccepted, '|', CASE WHEN JoinedOn IS NULL THEN 'null' ELSE 'set' END) FROM Donor.Ref_DonorDetails WHERE Ref_DonorId = $refB"
    $l = Invoke-Api 'GET' 'Membership/GetList?status=Referred&pageSize=50' $null $donorToken
    Add-Case 'D1-M03' 'Join the invitation of organisation B: accepted, now in Referred' '200 Joined Successfully. 1|set, listed' "$($r.Status) $($r.Message) $row listed=$(@($l.Data.items | Where-Object { $_.organizationId -eq $orgB }).Count)" ($r.Status -eq 200 -and $r.Message -eq 'Joined Successfully.' -and $row -eq '1|set' -and @($l.Data.items | Where-Object { $_.organizationId -eq $orgB }).Count -eq 1)

    $o = Invoke-Api 'PUT' 'Membership/Respond' @{ membershipId = $refN; accept = $true } $donorBToken
    $r = Invoke-Api 'PUT' 'Membership/Respond' @{ membershipId = $refN; accept = $false } $donorToken
    $row = Get-SqlValue "SELECT Isaccepted FROM Donor.Ref_DonorDetails WHERE Ref_DonorId = $refN"
    $again = Invoke-Api 'PUT' 'Membership/Respond' @{ membershipId = $refN; accept = $true } $donorToken
    Add-Case 'D1-M04' 'Another donor answers the invitation of A; A rejects organisation N; answers again' '404; 200 Rejected Successfully. 2; 404' "$($o.Status); $($r.Status) $($r.Message) $row; $($again.Status)" ($o.Status -eq 404 -and $r.Status -eq 200 -and $r.Message -eq 'Rejected Successfully.' -and $row -eq '2' -and $again.Status -eq 404)
    #endregion

    #region Subscription
    $r = Invoke-Api 'GET' 'Subscription/GetList' $null ''
    $a = Invoke-Api 'GET' 'Subscription/GetList' $null $saToken
    Add-Case 'D1-S01' 'Subscriptions without a token; as the SuperAdmin (wrong role)' '401; 403' "$($r.Status); $($a.Status)" ($r.Status -eq 401 -and $a.Status -eq 403)

    $r = Invoke-Api 'GET' 'Subscription/GetList' $null $donorToken
    $orgs = @($r.Data.organizations | ForEach-Object { $_.organizationId }); $groups = @($r.Data.groups | ForEach-Object { $_.groupId })
    Add-Case 'D1-S02' 'Subscribe page of A: organisations A and B (not the rejected N), group A (not the deleted C)' '200 A, B; A' "$($r.Status) orgs=[$($orgs -join ',')] groups=[$($groups -join ',')]" ($r.Status -eq 200 -and $orgs -contains $orgA -and $orgs -contains $orgB -and -not ($orgs -contains $newOrg) -and $groups -contains $groupA -and -not ($groups -contains $groupC))

    $r = Invoke-Api 'PUT' 'Subscription/SetOrganization' @{ organizationId = $orgA; isSubscribed = $false } $donorToken
    $s = Invoke-Api 'PUT' 'Subscription/SetOrganization' @{ organizationId = $orgB; isSubscribed = $false } $donorToken
    $flags = Get-SqlValue "SELECT CONCAT((SELECT CAST(Issubscribed AS int) FROM dbo.UserDetails WHERE UserId = $donorA), '|', (SELECT CAST(Issubscribed AS int) FROM Donor.Ref_DonorDetails WHERE Ref_DonorId = $refB))"
    $back = Invoke-Api 'PUT' 'Subscription/SetOrganization' @{ organizationId = $orgA; isSubscribed = $true } $donorToken
    Add-Case 'D1-S03' 'Unsubscribe the home organisation and organisation B (the value sent is the new value); subscribe again' '200 Unsubscribed Successfully. x2, 0|0; 200 Subscribed Successfully.' "$($r.Status) $($r.Message) $($s.Status) $flags; $($back.Status) $($back.Message)" ($r.Status -eq 200 -and $r.Message -eq 'Unsubscribed Successfully.' -and $s.Status -eq 200 -and $flags -eq '0|0' -and $back.Status -eq 200 -and $back.Message -eq 'Subscribed Successfully.')

    $n = Invoke-Api 'PUT' 'Subscription/SetOrganization' @{ organizationId = $newOrg; isSubscribed = $false } $donorToken
    $g = Invoke-Api 'PUT' 'Subscription/SetGroup' @{ groupId = $groupA; isSubscribed = $false } $donorToken
    $flag = Get-SqlValue "SELECT CAST(Issubscribed AS int) FROM Donor.DonorGroupMembers WHERE GroupId = $groupA AND DonorId = $donorA"
    $o = Invoke-Api 'PUT' 'Subscription/SetGroup' @{ groupId = $groupB; isSubscribed = $false } $donorToken
    Add-Case 'D1-S04' 'Unsubscribe a rejected organisation; unsubscribe group A; a group of another donor' '404; 200 flag 0; 404' "$($n.Status); $($g.Status) flag=$flag; $($o.Status)" ($n.Status -eq 404 -and $g.Status -eq 200 -and $flag -eq '0' -and $o.Status -eq 404)

    $h = Invoke-Api 'GET' "Subscription/GetOrganizationHistory?organizationId=$orgB" $null $donorToken
    $n = Invoke-Api 'GET' "Subscription/GetOrganizationHistory?organizationId=$newOrg" $null $donorToken
    $gh = Invoke-Api 'GET' "Subscription/GetGroupHistory?groupId=$groupA" $null $donorToken
    $go = Invoke-Api 'GET' "Subscription/GetGroupHistory?groupId=$groupB" $null $donorToken
    Add-Case 'D1-S05' 'History of organisation B (referred by AdminB, E2E, joined); of the rejected N; of group A; of a group of another donor' '200 AdminB, E2E joined; 404; 200; 404' "$($h.Status) $($h.Data.referredBy) joined=$([bool]$h.Data.joinedOn); $($n.Status); $($gh.Status); $($go.Status)" ($h.Status -eq 200 -and $h.Data.referredBy -eq 'AdminB, E2E' -and [bool]$h.Data.joinedOn -and $n.Status -eq 404 -and $gh.Status -eq 200 -and $go.Status -eq 404)

    $up = Invoke-Upload 'Organization/UploadLogo' @{ organizationId = $orgB } 'logo.png' $png $saToken
    $f = Get-File "Subscription/GetLogo?organizationId=$orgB" $donorToken
    $none = Get-File "Subscription/GetLogo?organizationId=$orgA" $donorToken
    $other = Get-File "Subscription/GetLogo?organizationId=$newOrg" $donorToken
    Add-Case 'D1-S06' 'Logo of organisation B for the donor; organisation A has none; the rejected N (has a logo) is not an organisation of the donor' '200 image/png; 404; 404' "$($up.Status) / $($f.Status) $($f.ContentType); $($none.Status); $($other.Status)" ($up.Status -eq 200 -and $f.Status -eq 200 -and $f.ContentType -eq 'image/png' -and $none.Status -eq 404 -and $other.Status -eq 404)
    #endregion

    #region DonorImport
    # A small fictional workbook built here as a raw .xlsx package (shared strings; one Date of Birth cell is a real Excel date: a number with a date format)
    function New-Xlsx([object[]]$rows)
    {
        Add-Type -AssemblyName System.IO.Compression
        $strings = New-Object System.Collections.Generic.List[string]
        $sheet = New-Object System.Text.StringBuilder
        [void]$sheet.Append('<?xml version="1.0" encoding="UTF-8" standalone="yes"?><worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><sheetData>')
        for ($r = 0; $r -lt $rows.Count; $r++)
        {
            [void]$sheet.Append("<row r=`"$($r + 1)`">")
            $cells = $rows[$r]
            for ($c = 0; $c -lt $cells.Count; $c++)
            {
                $ref = "$([char](65 + $c))$($r + 1)"
                $value = $cells[$c]
                if ($value -is [int]) { [void]$sheet.Append("<c r=`"$ref`" s=`"1`"><v>$value</v></c>") }
                elseif ("$value" -ne '') { $strings.Add("$value"); [void]$sheet.Append("<c r=`"$ref`" t=`"s`"><v>$($strings.Count - 1)</v></c>") }
            }
            [void]$sheet.Append('</row>')
        }
        [void]$sheet.Append('</sheetData></worksheet>')
        $shared = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><sst xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" count="' + $strings.Count + '" uniqueCount="' + $strings.Count + '">' + (($strings | ForEach-Object { '<si><t xml:space="preserve">' + [System.Security.SecurityElement]::Escape($_) + '</t></si>' }) -join '') + '</sst>'
        $parts = [ordered]@{
            '[Content_Types].xml' = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/><Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/><Override PartName="/xl/sharedStrings.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sharedStrings+xml"/></Types>'
            '_rels/.rels' = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>'
            'xl/workbook.xml' = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="Donors" sheetId="1" r:id="rId1"/></sheets></workbook>'
            'xl/_rels/workbook.xml.rels' = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/><Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/><Relationship Id="rId3" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/sharedStrings" Target="sharedStrings.xml"/></Relationships>'
            'xl/styles.xml' = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><numFmts count="1"><numFmt numFmtId="164" formatCode="mm/dd/yyyy"/></numFmts><fonts count="1"><font><sz val="11"/><name val="Calibri"/></font></fonts><fills count="2"><fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill></fills><borders count="1"><border><left/><right/><top/><bottom/><diagonal/></border></borders><cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs><cellXfs count="2"><xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/><xf numFmtId="164" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/></cellXfs></styleSheet>'
            'xl/sharedStrings.xml' = $shared
            'xl/worksheets/sheet1.xml' = $sheet.ToString()
        }
        $buffer = New-Object System.IO.MemoryStream
        $zip = New-Object System.IO.Compression.ZipArchive($buffer, [System.IO.Compression.ZipArchiveMode]::Create, $true)
        $utf8 = New-Object System.Text.UTF8Encoding($false)
        foreach ($name in $parts.Keys)
        {
            $writer = New-Object System.IO.StreamWriter($zip.CreateEntry($name).Open(), $utf8)
            $writer.Write($parts[$name]); $writer.Dispose()
        }
        $zip.Dispose()
        return , $buffer.ToArray()
    }

    $headers = @('First Name *', 'Last Name *', 'Gender * (M/F/O)', 'Email *', 'Date of Birth * (mm/dd/yyyy)', 'Phone Number * (numbers only)', 'Join Date (mm/dd/yyyy)', 'Physical Address 1', 'Physical Address 2', 'Physical City', 'Physical State (e.g. NY)', 'Physical Zip Code', 'Home Number', 'Work Number', 'Education Level', 'College Attended', 'High School Attended', 'Occupation', 'Interests')
    $imp1 = "$tag.imp1$domain"; $imp2 = "$tag.imp2$domain"; $imp3 = "$tag.imp3$domain"
    $blank = @('') * 19
    $book = @(
        , @($headers | ForEach-Object { $_.ToUpper() })
        , @('Ima', 'Port', 'Female', $imp1, '01/02/1990', '(555) 100-0001', '03/04/2020', '1 Main St', '', 'Albany', 'ny', '12207', '555-100-0002', '', 'College', '', '', 'Teacher', 'Music')
        , @('Imo', 'Port', 'M', $imp2, 32874, '5551000003', '', '', '', '', 'CA', '', '', '', '', '', '', '', '')
        , @('Exi', 'Sting', 'O', $mail.existing, '05/06/1970', '5551000004', '', '', '', '', '', '', '', '', '', '', '', '', '')
        , @('Mem', 'Ber', '2', $mail.donor, '07/08/1980', '5551000005', '', '', '', '', '', '', '', '', '', '', '', '', '')
        , @('Adm', 'Inb', 'M', $mail.adminB, '09/10/1975', '5551000007', '', '', '', '', '', '', '', '', '', '', '', '', '')
        , $blank
        , @('Bad', 'Row', 'F', $imp1.ToUpper(), '13/45/1990', '555100', '', '', '', '', 'ZZ', '', '', '', '', '', '', '', '')
    )
    [byte[]]$xlsx = New-Xlsx $book
    $wrongHeaders = $headers.Clone(); $wrongHeaders[2] = 'Gender * (M/F)'
    $wrongBook = New-Object System.Collections.ArrayList; [void]$wrongBook.Add($wrongHeaders); [void]$wrongBook.Add($book[1])
    [byte[]]$wrong = New-Xlsx $wrongBook.ToArray()

    $t = Get-File 'DonorImport/GetTemplate' ''
    $d = Get-File 'DonorImport/GetTemplate' $donorToken
    $f = Get-File 'DonorImport/GetTemplate' $adminToken
    Add-Case 'D1-I01' 'Import template: without a token; as a Donor (wrong role); as the Admin (an .xlsx zip package)' '401; 403; 200 xlsx PK' "$($t.Status); $($d.Status); $($f.Status) $($f.ContentType) $([char]$f.Bytes[0])$([char]$f.Bytes[1])" ($t.Status -eq 401 -and $d.Status -eq 403 -and $f.Status -eq 200 -and $f.ContentType -eq 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet' -and $f.Bytes[0] -eq 0x50 -and $f.Bytes[1] -eq 0x4B)

    $w = Invoke-Upload 'DonorImport/Validate' @{} 'donors.xlsx' $wrong $adminToken
    $c = Invoke-Upload 'DonorImport/Validate' @{} 'donors.csv' $xlsx $adminToken
    $p = Invoke-Upload 'DonorImport/Validate' @{} 'donors.xlsx' $png $adminToken
    $dn = Invoke-Upload 'DonorImport/Validate' @{} 'donors.xlsx' $xlsx $donorToken
    Add-Case 'D1-I02' 'Validate: a wrong header set; a .csv name; a PNG named .xlsx; as a Donor' '400 template message; 400; 400; 403' "$($w.Status) $($w.Message); $($c.Status); $($p.Status); $($dn.Status)" ($w.Status -eq 400 -and $w.Message -like 'The Workbook Does Not Match The Import Template*' -and $c.Status -eq 400 -and $p.Status -eq 400 -and $dn.Status -eq 403)

    $v = Invoke-Upload 'DonorImport/Validate' @{} 'donors.xlsx' $xlsx $adminToken
    $preview = ($v.Raw | ConvertFrom-Json).resultData
    $rows = @($preview.rows)
    $statuses = ($rows | ForEach-Object { "$($_.rowNumber):$($_.emailStatus)" }) -join ','
    $badFields = (@($rows | Where-Object { $_.rowNumber -eq 8 })[0].errors | ForEach-Object { $_.field }) -join ','
    $summary = "$($rows[0].phoneNumber) $($rows[0].physicalState) $($rows[0].gender) $($rows[1].dateOfBirth) $($rows[2].gender)"
    Add-Case 'D1-I03' 'Validate the workbook (upper-case headers, a real Excel date, an empty row, a member deleted in A by the Donor cases, a member, an account of B, a bad row)' '200 6 rows (empty skipped), 5 valid; New, New, Deleted, Member, Existing; row 8: date, phone, state, repeated e-mail' "$($v.Status) $($v.Message) rows=$($rows.Count) valid=$($preview.validCount) [$statuses] bad=[$badFields] $summary" ($v.Status -eq 200 -and $rows.Count -eq 6 -and $preview.validCount -eq 5 -and $preview.errorCount -eq 1 -and $statuses -eq '2:New,3:New,4:Deleted,5:Member,6:Existing,8:' -and $badFields -eq 'dateOfBirth,phoneNumber,physicalState,email' -and $summary -eq '5551000001 NY F 01/01/1990 O')

    $commitRows = @($rows | ForEach-Object { [ordered]@{ rowNumber = $_.rowNumber; firstName = $_.firstName; lastName = $_.lastName; gender = $_.gender; email = $_.email; dateOfBirth = $_.dateOfBirth; phoneNumber = $_.phoneNumber; joinDate = $_.joinDate; physicalAddress1 = $_.physicalAddress1; physicalAddress2 = $_.physicalAddress2; physicalCity = $_.physicalCity; physicalState = $_.physicalState; physicalZipCode = $_.physicalZipCode; homeNumber = $_.homeNumber; workNumber = $_.workNumber; educationLevel = $_.educationLevel; collegeAttended = $_.collegeAttended; highSchoolAttended = $_.highSchoolAttended; occupation = $_.occupation; interests = $_.interests } })
    $r = Invoke-Api 'POST' 'DonorImport/Commit' @{ rows = $commitRows } $adminToken
    $made = Get-SqlValue "SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE '$tag.imp%$domain'"
    Add-Case 'D1-I04' 'Commit the preview unchanged (row 8 still wrong): validated again, nothing saved' '422 Correct The Rows... row 8 errors; 0 accounts' "$($r.Status) $($r.Message) errors=$($r.Data.errorCount); $made accounts" ($r.Status -eq 422 -and $r.Message -eq 'Correct The Rows With Errors Before Saving.' -and $r.Data.errorCount -eq 1 -and $made -eq '0')

    $last = $commitRows[5]; $last.email = $imp3; $last.dateOfBirth = '1990-12-13'; $last.phoneNumber = '555 100 0006'; $last.physicalState = 'NY'
    $r = Invoke-Api 'POST' 'DonorImport/Commit' @{ rows = $commitRows } $adminToken
    $account = Get-SqlValue "SELECT CONCAT(COUNT(*), '|', SUM(CASE WHEN u.PasswordEncrypted IS NULL AND u.DMSRoleId = 3 AND u.IsDMSAccess = 1 AND u.OrgId = $orgA AND u.IsDeleted = 0 THEN 1 ELSE 0 END), '|', MAX(CASE WHEN u.Email = '$imp1' THEN CONCAT(u.Gender, '/', CONVERT(char(10), u.DOB, 120), '/', CONVERT(char(10), u.JoinedDate, 120), '/', s.StateAbbr, '/', u.HomeNumber) END)) FROM dbo.UserDetails AS u LEFT JOIN dbo.States_Full AS s ON s.ID = u.PhysicalState WHERE u.Email LIKE '$tag.imp%$domain'"
    $ref = Get-SqlValue "SELECT CONCAT(COUNT(*), '|', MIN(DMSRoleId), '|', MIN(CAST(IsDMSAccess AS int)), '|', MIN(Isaccepted), '|', (SELECT COUNT(*) FROM Donor.Ref_DonorDetails WHERE DonorId = $existingId AND OrgId = $orgA AND IsDeleted = 0)) FROM Donor.Ref_DonorDetails WHERE DonorId = $adminBId AND OrgId = $orgA AND IsDeleted = 0"
    $noHomeRef = Get-SqlValue "SELECT COUNT(*) FROM Donor.Ref_DonorDetails AS r INNER JOIN dbo.UserDetails AS u ON u.UserId = r.DonorId WHERE u.Email LIKE '$tag.imp%$domain'"
    Add-Case 'D1-I05' 'Commit the edited rows: 3 new accounts without a password (role 3, access 1), the account of B joins (role 3, access 1, accepted), the deleted member is restored, the member is skipped; no second home membership' '200 3/2/1; 3|3|2/1990-01-02/2020-03-04/NY/5551000002; 1|3|1|1|1; 0' "$($r.Status) $($r.Message) $($r.Data.createdCount)/$($r.Data.joinedCount)/$($r.Data.skippedCount); $account; $ref; $noHomeRef" ($r.Status -eq 200 -and $r.Message -eq 'Imported Successfully.' -and $r.Data.createdCount -eq 3 -and $r.Data.joinedCount -eq 2 -and $r.Data.skippedCount -eq 1 -and $account -eq '3|3|2/1990-01-02/2020-03-04/NY/5551000002' -and $ref -eq '1|3|1|1|1' -and $noHomeRef -eq '0')

    $l = Invoke-Api 'GET' 'DonorImport/GetRevertList?pageSize=50' $null $adminToken
    $listed = @($l.Data.items | ForEach-Object { $_.email }) | Sort-Object
    $s = Invoke-Api 'GET' "DonorImport/GetRevertList?search=$tag.imp2" $null $adminToken
    $dl = Invoke-Api 'GET' 'DonorImport/GetRevertList' $null $donorToken
    Add-Case 'D1-I06' 'Revert list: the 3 new accounts and the account of B that joined (not the restored or the skipped member, legacy); a search; as a Donor' '200 4; 1; 403' "$($l.Status) $($l.Data.totalCount) [$($listed -join ',')]; $($s.Data.totalCount); $($dl.Status)" ($l.Status -eq 200 -and $l.Data.totalCount -eq 4 -and $listed -contains $mail.adminB -and -not ($listed -contains $mail.existing) -and -not ($listed -contains $mail.donor) -and $s.Data.totalCount -eq 1 -and $dl.Status -eq 403)

    $dr = Invoke-Api 'POST' 'DonorImport/Revert' $null $donorToken
    $r = Invoke-Api 'POST' 'DonorImport/Revert' $null $adminToken
    $state = Get-SqlValue "SELECT CONCAT((SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE '$tag.imp%$domain' AND IsDeleted = 1), '|', (SELECT COUNT(*) FROM Donor.Ref_DonorDetails WHERE DonorId = $adminBId AND OrgId = $orgA AND IsDeleted = 1), '|', (SELECT CAST(ISNULL(IsDeleted, 0) AS int) FROM dbo.UserDetails WHERE UserId = $adminBId), '|', (SELECT CAST(ISNULL(IsDeleted, 0) AS int) FROM dbo.UserDetails WHERE UserId = $donorA), '|', (SELECT COUNT(*) FROM Donor.LastImporteddonors WHERE OrgId = $orgA))"
    $again = Invoke-Api 'POST' 'DonorImport/Revert' $null $adminToken
    $empty = Invoke-Api 'GET' 'DonorImport/GetRevertList' $null $adminToken
    Add-Case 'D1-I07' 'Revert as a Donor; as the Admin (one transaction: imported accounts and the membership of B soft-deleted, the account of B and the skipped member untouched, list cleared); again' '403; 200 Reverted Successfully. 4, 3|1|0|0|0; 404; empty list' "$($dr.Status); $($r.Status) $($r.Message) $($r.Data.revertedCount), $state; $($again.Status); $($empty.Data.totalCount)" ($dr.Status -eq 403 -and $r.Status -eq 200 -and $r.Message -eq 'Reverted Successfully.' -and $r.Data.revertedCount -eq 4 -and $state -eq '3|1|0|0|0' -and $again.Status -eq 404 -and $empty.Data.totalCount -eq 0)

    $r = Invoke-Api 'POST' 'DonorImport/Commit' @{ rows = @() } $adminToken
    $other = Get-SqlValue "SELECT COUNT(*) FROM Donor.LastImporteddonors WHERE Email LIKE '$tag.%$domain' AND OrgId <> $orgA"
    Add-Case 'D1-I08' 'Commit without rows; no revert row of the test written to another organisation' '400; 0' "$($r.Status); $other" ($r.Status -eq 400 -and $other -eq '0')
    #endregion
}
finally
{
    #region Cleanup
    $files = Invoke-Sql "SELECT 'DonorProfile\' + Image FROM dbo.UserDetails WHERE Email LIKE '$tag.%$domain' AND ISNULL(Image, '') <> '' UNION ALL SELECT 'OrganizationLogo\' + Logo FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org % $tag' AND ISNULL(Logo, '') <> ''"
    foreach ($file in @($files | Where-Object { $_ -and $_.Trim() })) { $full = Join-Path $fileRoot $file.Trim(); if (Test-Path $full) { Remove-Item $full -Force } }
    $cleanup = @"
DELETE l FROM Donor.LastImporteddonors AS l WHERE l.Email LIKE '$tag.%$domain' OR l.OrgId IN (SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org % $tag');
DELETE n FROM Donor.Ref_NewGroupMemberDetails AS n INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = n.GroupId WHERE g.GroupName LIKE 'E2E Group _ $tag';
DELETE m FROM Donor.DonorGroupMembers AS m INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = m.GroupId WHERE g.GroupName LIKE 'E2E Group _ $tag';
DELETE FROM Donor.GroupsDetails WHERE GroupName LIKE 'E2E Group _ $tag';
DELETE p FROM Access.PasswordResetRequests AS p INNER JOIN dbo.UserDetails AS u ON u.UserId = p.UserID WHERE u.Email LIKE '$tag.%$domain';
DELETE r FROM Donor.Ref_DonorDetails AS r INNER JOIN dbo.UserDetails AS u ON u.UserId = r.DonorId WHERE u.Email LIKE '$tag.%$domain';
DELETE r FROM Donor.Ref_DonorDetails AS r INNER JOIN dbo.Organizations AS o ON o.OrganizationId = r.OrgId WHERE o.OrganizationName LIKE 'E2E Org % $tag';
DELETE FROM dbo.UserDetails WHERE Email LIKE '$tag.%$domain';
DELETE FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org % $tag';
SELECT CAST((SELECT COUNT(*) FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org % $tag') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE '$tag.%$domain') + (SELECT COUNT(*) FROM Donor.GroupsDetails WHERE GroupName LIKE 'E2E Group _ $tag') + (SELECT COUNT(*) FROM Donor.Ref_NewGroupMemberDetails WHERE Email LIKE '$tag.%$domain') + (SELECT COUNT(*) FROM Donor.DonorGroupMembers WHERE Email LIKE '$tag.%$domain') + (SELECT COUNT(*) FROM Donor.LastImporteddonors WHERE Email LIKE '$tag.%$domain') AS varchar(12));
"@
    $left = Get-SqlValue $cleanup
    $leftFiles = @($files | Where-Object { $_ -and $_.Trim() -and (Test-Path (Join-Path $fileRoot $_.Trim())) }).Count
    Add-Case 'D1-99' 'Cleanup: the test organisations, accounts (imported ones included), memberships, groups, revert-list rows and uploaded files are removed' '0 rows, 0 files left' "$left rows, $leftFiles files left" ($left -eq '0' -and $leftFiles -eq 0)
    $env:SQLCMDPASSWORD = $null
    $http.Dispose()
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$results | Where-Object { $_.Status -ne 'Pass' } | Format-List Id, Case, Expected, Actual | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
