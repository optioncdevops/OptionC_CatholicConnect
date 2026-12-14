# End-to-end checks of the member self-service of the Member Portal (script 860, 2026-12-10) against a running Parish API and the development database: the two
# General Settings flags, My Profile for a member (GetMyMemberProfile, UpdateMyMemberContact, the member photos), the Head of Family's update on the Family
# Profile (UpdateMyFamily), the sacrament status (GetMySacramentStatus), My Parish Profile (GetMyParishProfile) and Create As Household on Add Family
# (SaveFamily, GetFamilyHouseholds), the family e-mail rule of script 861 and the parish office timings of scripts 862 and 863 (saved on Worship Settings,
# shown on My Parish Profile and on the Parish page) and the mass schedule, ministries and staff of the Parish page (script 865). The multi-result-set reads are checked here because the database test cannot capture them.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-member-self-service.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with two parishes, an administrator (the parish priest of parish one) and three parishioners (role 10) with sign-in
# (a head of family, his adult son, and one without a member row; e-mails ending @e2e.catholicconnect.local, random passwords generated here), two families
# in parish one and two baptisms, saves the parish settings, uploads and removes one photo, adds two families through the API, and removes everything it
# created in the finally block. No existing row is changed.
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

Add-Type -AssemblyName System.Net.Http

function Invoke-Upload([string]$base, [string]$controller, [string]$action, [byte[]]$bytes, [string]$fileName, [string]$token)
{
    $client = New-Object System.Net.Http.HttpClient
    try
    {
        $client.DefaultRequestHeaders.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token)
        $form = New-Object System.Net.Http.MultipartFormDataContent
        $file = New-Object System.Net.Http.ByteArrayContent -ArgumentList (, $bytes)
        $file.Headers.ContentType = [System.Net.Http.Headers.MediaTypeHeaderValue]::Parse('image/png')
        $form.Add($file, 'photo', $fileName)
        $response = $client.PostAsync("$base/api/v1/$controller/$action", $form).GetAwaiter().GetResult()
        return ConvertTo-Answer ([int]$response.StatusCode) ($response.Content.ReadAsStringAsync().GetAwaiter().GetResult())
    }
    finally { $client.Dispose() }
}

function Invoke-Raw([string]$base, [string]$controller, [string]$action, [string]$token, [string]$query = '')
{
    try
    {
        $response = Invoke-WebRequest -Uri "$base/api/v1/$controller/$action$query" -Headers @{ Authorization = "Bearer $token" } -UseBasicParsing
        return [pscustomobject]@{ Status = [int]$response.StatusCode; Type = [string]$response.Headers['Content-Type'] }
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        return [pscustomobject]@{ Status = [int]$failure.StatusCode; Type = '' }
    }
}

function New-FamilyBody([string]$suffix, [hashtable]$changes = @{})
{
    $member = @{ code = "$tag-M$suffix"; firstName = 'Hugo'; lastName = "House$tag"; dateOfBirth = '1980-01-15'; gender = 0; ethnicityId = 1; relationshipTypeId = 1; mobile = '(555) 111-2222'; bloodGroupId = 1; isHead = $true; hasPortalAccess = $false }
    $form = @{ code = "$tag-F$suffix"; name = "House$tag"; homePhone = '(555) 123-4567'; email = "$tag.f$suffix$domain"; addressLine1 = '8 House Lane'; city = 'Testville'; stateId = $stateId; zipCode = '12345'; countryId = 1; isMailingSameAsPhysical = $true; isActive = $true; createAsHousehold = $true; members = @($member) }
    foreach ($key in $changes.Keys) { $form[$key] = $changes[$key] }
    return $form
}

function New-FamilyUpdate([hashtable]$changes = @{})
{
    $form = @{ homePhone = '(555) 777-8888'; email = "$tag.f1$domain"; addressLine1 = '77 New Road'; city = 'Newville'; stateId = $stateId; zipCode = '54321'; countryId = 1; isMailingSameAsPhysical = $true }
    foreach ($key in $changes.Keys) { $form[$key] = $changes[$key] }
    return $form
}

$tag = "ems$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passMember = New-Password
$mail = @{ admin = "$tag.admin$domain"; head = "$tag.head$domain"; kid = "$tag.kid$domain"; lone = "$tag.lone$domain" }
# A 1 x 1 PNG.
$png = [Convert]::FromBase64String('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNkYAAAAAYAAjCB0C8AAAAASUVORK5CYII=')
$tokens = @{}
$stateId = 0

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
VALUES (@DioceseId, N'$tag-2', N'E2E Old Parish $tag', N'Saint Other', '2000-01-01', '2000-01-01', N'9 Other Street', N'Otherville', @StateId, N'12346', 1, N'5559876543', N'$tag.parish2$domain');
DECLARE @Parish2Id int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId, N'$($mail.admin)', @pa, N'E2E',  N'Admin$tag', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId, N'$($mail.head)',  @pm, N'Hank', N'One$tag', 10, 1, 0, 0, 1),
 (@DioceseId, @ParishId, N'$($mail.kid)',   @pm, N'Kurt', N'One$tag', 10, 1, 0, 0, 1),
 (@DioceseId, @ParishId, N'$($mail.lone)',  @pm, N'Lone', N'User$tag', 10, 1, 0, 0, 1);
-- The administrator is the parish priest of parish one (the clergy list of My Parish Profile).
UPDATE dbo.Parish SET PastorId = (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.admin)') WHERE Id = @ParishId;
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, StateId, ZipCode, CountryId) VALUES
 (@ParishId, N'$tag-F1', N'One$tag', N'5551110000', N'$tag.f1$domain', N'1 Family Road', N'Testville', @StateId, N'12345', 1),
 (@ParishId, N'$tag-F2', N'Two$tag', N'5552220000', N'$tag.f2$domain', N'2 Family Road', N'Testville', @StateId, N'12345', 1);
DECLARE @Family1 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F1'), @Family2 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F2');
-- Family one: Hank (father, head, sign-in), Kurt (adult son, sign-in), Wendy (wife). Family two: Olga.
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, Email, HasPortalAccess) VALUES
 (@ParishId, @Family1, (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.head)'), N'$tag-M1', N'Hank',  N'One$tag', '1970-01-01', 1, 1, 1,  N'5551110001', 1, N'$tag.hank$domain', 1),
 (@ParishId, @Family1, (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.kid)'),  N'$tag-M2', N'Kurt',  N'One$tag', '1995-01-01', 1, 1, 8,  N'5551110002', 1, N'$tag.kurt$domain', 1),
 (@ParishId, @Family1, NULL, N'$tag-M3', N'Wendy', N'One$tag', '1972-01-01', 0, 1, 13, N'5551110003', 1, N'$tag.wendy$domain', 0),
 (@ParishId, @Family2, NULL, N'$tag-M4', N'Olga',  N'Two$tag', '1975-01-01', 0, 1, 2,  N'5552220001', 1, NULL, 0);
UPDATE Parish.Family SET HeadMemberId = (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1') WHERE Id = @Family1;
-- The son was baptised in parish one, the father in parish two.
INSERT INTO Parish.Baptism (ParishId, Code, MemberId, FirstName, LastName, Gender, FatherName, MotherName, BaptismName, BaptismDate, Place, MinisterName, GodfatherName, BookNumber, BookPage, EntryNumber) VALUES
 (@ParishId,  N'$tag-B1', (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M2'), N'Kurt', N'One$tag', 1, N'Hank One', N'Wendy One', N'Kurt', '1995-03-01', N'E2E Parish $tag', N'Fr Test', N'Tom Sponsor', N'3', N'12', N'45'),
 (@Parish2Id, N'$tag-B2', (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1'), N'Hank', N'One$tag', 1, N'Old One', N'Old Two', N'Hank', '1970-03-01', N'E2E Old Parish $tag', N'Fr Old', N'Tom Sponsor', NULL, NULL, NULL);
SELECT CAST(@ParishId AS varchar(12)) + '|' + CAST(@Family1 AS varchar(12)) + '|' + CAST(@StateId AS varchar(12))
     + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1') AS varchar(12)) + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M2') AS varchar(12))
     + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M3') AS varchar(12)) + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M4') AS varchar(12));
"@
    $ids = (Get-Scalar $setup).Split('|')
    $parishId = [int]$ids[0]; $family1 = [int]$ids[1]; $stateId = [int]$ids[2]
    $hank = [int]$ids[3]; $kurt = [int]$ids[4]; $wendy = [int]$ids[5]; $olga = [int]$ids[6]

    $signIns = @()
    foreach ($who in @('admin', 'head', 'kid', 'lone'))
    {
        $password = if ($who -eq 'admin') { $passAdmin } else { $passMember }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'MS-01' 'Setup: the administrator and the three parishioners (role 10) sign in' '200 x4' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region Flags off: read only
    $a = Invoke-Api $BaseUrl 'GET' 'MemberProfile' 'GetMyMemberProfile' $null ''
    $b = Invoke-Api $BaseUrl 'GET' 'MyParishProfile' 'GetMyParishProfile' $null ''
    $c = Invoke-Api $BaseUrl 'PUT' 'FamilyProfile' 'UpdateMyFamily' (New-FamilyUpdate) ''
    Add-Case 'MS-02' 'The new endpoints without a token' '401, 401, 401' "$($a.Status), $($b.Status), $($c.Status)" ($a.Status -eq 401 -and $b.Status -eq 401 -and $c.Status -eq 401)

    $g = Invoke-Api $BaseUrl 'GET' 'ParishSetting' 'GetSetting' $null $tokens.admin
    Add-Case 'MS-03' 'GetSetting of a new parish: both Member Portal flags off' '200; False, False' "$($g.Status); $($g.Data.setting.allowFamilyHeadUpdate), $($g.Data.setting.allowMemberContactUpdate)" ($g.Status -eq 200 -and $g.Data.setting.allowFamilyHeadUpdate -eq $false -and $g.Data.setting.allowMemberContactUpdate -eq $false)

    $p = Invoke-Api $BaseUrl 'GET' 'MemberProfile' 'GetMyMemberProfile' $null $tokens.kid
    $others = @($p.Data.members | Where-Object { -not $_.isSelf })
    $leak = @($others | Where-Object { $_.PSObject.Properties.Name -contains 'email' -or $_.PSObject.Properties.Name -contains 'mobile' }).Count
    Add-Case 'MS-04' 'GetMyMemberProfile (the son): his own details, family and parish; read only; three family members, none with contact columns (F16)' "200; $tag-M2, Kurt, $tag-F1, E2E Parish $tag, canEditContact False, isHead False; 3 members; 0 with contact" "$($p.Status); $($p.Data.member.code), $($p.Data.member.firstName), $($p.Data.member.familyCode), $($p.Data.member.parishName), canEditContact $($p.Data.member.canEditContact), isHead $($p.Data.member.isHead); $(@($p.Data.members).Count) members; $leak with contact" ($p.Status -eq 200 -and $p.Data.member.code -eq "$tag-M2" -and $p.Data.member.familyCode -eq "$tag-F1" -and $p.Data.member.parishName -eq "E2E Parish $tag" -and $p.Data.member.canEditContact -eq $false -and $p.Data.member.isHead -eq $false -and @($p.Data.members).Count -eq 3 -and $leak -eq 0)

    $u = Invoke-Api $BaseUrl 'PUT' 'MemberProfile' 'UpdateMyMemberContact' @{ mobile = '(555) 999-0000'; email = "$tag.kurt2$domain" } $tokens.kid
    $up = Invoke-Upload $BaseUrl 'MemberProfile' 'UploadMyMemberPhoto' $png 'me.png' $tokens.kid
    $hp = Invoke-Api $BaseUrl 'GET' 'FamilyProfile' 'GetMyFamilyProfile' $null $tokens.head
    $hu = Invoke-Api $BaseUrl 'PUT' 'FamilyProfile' 'UpdateMyFamily' (New-FamilyUpdate) $tokens.head
    $stored = Get-Scalar "SELECT m.Mobile + '|' + ISNULL(m.PhotoFileName, N'none') + '|' + f.HomePhone FROM Parish.Member AS m INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId WHERE m.Id = $kurt;"
    Add-Case 'MS-05' 'Flags off: the son cannot change his contact or photo; the head sees no edit and cannot update the family; nothing is stored' '403 Your Parish Does Not Allow Members To Update Their Contact Details., 403; canEditFamily False; 403 Your Parish Does Not Allow The Family Information To Be Updated From The Member Portal.; 5551110002|none|5551110000' "$($u.Status) $($u.Message), $($up.Status); canEditFamily $($hp.Data.family.canEditFamily); $($hu.Status) $($hu.Message); $stored" ($u.Status -eq 403 -and $u.Message -eq 'Your Parish Does Not Allow Members To Update Their Contact Details.' -and $up.Status -eq 403 -and $hp.Data.family.canEditFamily -eq $false -and $hu.Status -eq 403 -and $hu.Message -eq 'Your Parish Does Not Allow The Family Information To Be Updated From The Member Portal.' -and $stored -eq '5551110002|none|5551110000')

    $l = Invoke-Api $BaseUrl 'GET' 'MemberProfile' 'GetMyMemberProfile' $null $tokens.lone
    $ad = Invoke-Api $BaseUrl 'GET' 'MemberProfile' 'GetMyMemberProfile' $null $tokens.admin
    Add-Case 'MS-06' 'GetMyMemberProfile for accounts without a member row (a parishioner, the administrator): My Profile keeps the account view' '404 Your Account Is Not Linked To A Member Of The Parish., 404' "$($l.Status) $($l.Message), $($ad.Status)" ($l.Status -eq 404 -and $l.Message -eq 'Your Account Is Not Linked To A Member Of The Parish.' -and $ad.Status -eq 404)
    #endregion

    #region Flags on
    $s = Invoke-Api $BaseUrl 'PUT' 'ParishSetting' 'SaveSetting' @{ isAutomaticCode = $false; isMemberRegistrationEnabled = $false; allowFamilyHeadUpdate = $true; allowMemberContactUpdate = $true } $tokens.admin
    $g = Invoke-Api $BaseUrl 'GET' 'ParishSetting' 'GetSetting' $null $tokens.admin
    Add-Case 'MS-07' 'SaveSetting turns both Member Portal flags on' '200; True, True' "$($s.Status) $($s.Message); $($g.Data.setting.allowFamilyHeadUpdate), $($g.Data.setting.allowMemberContactUpdate)" ($s.Status -eq 200 -and $g.Data.setting.allowFamilyHeadUpdate -eq $true -and $g.Data.setting.allowMemberContactUpdate -eq $true)

    $bad = Invoke-Api $BaseUrl 'PUT' 'MemberProfile' 'UpdateMyMemberContact' @{ mobile = '123'; email = 'not-an-email' } $tokens.kid
    $ok = Invoke-Api $BaseUrl 'PUT' 'MemberProfile' 'UpdateMyMemberContact' @{ mobile = '(555) 999-0000'; email = "$tag.kurt2$domain" } $tokens.kid
    $row = Get-Scalar "SELECT m.Mobile + '|' + ISNULL(m.Email, N'') + '|' + u.Email FROM Parish.Member AS m INNER JOIN dbo.UserDetails AS u ON u.Id = m.UserId WHERE m.Id = $kurt;"
    $p = Invoke-Api $BaseUrl 'GET' 'MemberProfile' 'GetMyMemberProfile' $null $tokens.kid
    Add-Case 'MS-08' 'The son updates his own mobile and e-mail (an invalid one is refused); the sign-in e-mail does not change' "400; 200 Updated successfully.; (555) 999-0000|$tag.kurt2$domain|$($mail.kid); canEditContact True" "$($bad.Status); $($ok.Status) $($ok.Message); $row; canEditContact $($p.Data.member.canEditContact)" ($bad.Status -eq 400 -and $ok.Status -eq 200 -and $row -eq "(555) 999-0000|$tag.kurt2$domain|$($mail.kid)" -and $p.Data.member.canEditContact -eq $true)

    $kp = Invoke-Api $BaseUrl 'GET' 'FamilyProfile' 'GetMyFamilyProfile' $null $tokens.kid
    $ku = Invoke-Api $BaseUrl 'PUT' 'FamilyProfile' 'UpdateMyFamily' (New-FamilyUpdate) $tokens.kid
    $hp = Invoke-Api $BaseUrl 'GET' 'FamilyProfile' 'GetMyFamilyProfile' $null $tokens.head
    $dup = Invoke-Api $BaseUrl 'PUT' 'FamilyProfile' 'UpdateMyFamily' (New-FamilyUpdate @{ email = "$tag.f2$domain" }) $tokens.head
    $noState = New-FamilyUpdate; $noState.Remove('stateId')
    $ns = Invoke-Api $BaseUrl 'PUT' 'FamilyProfile' 'UpdateMyFamily' $noState $tokens.head
    $hu = Invoke-Api $BaseUrl 'PUT' 'FamilyProfile' 'UpdateMyFamily' (New-FamilyUpdate @{ email = "$tag.f1new$domain"; isMailingSameAsPhysical = $false; mailingAddressLine1 = 'PO Box 9'; mailingCity = 'Mailtown'; mailingStateId = $stateId; mailingZipCode = '54322'; mailingCountryId = 1 }) $tokens.head
    $fam = Get-Scalar "SELECT Name + '|' + HomePhone + '|' + Email + '|' + AddressLine1 + '|' + ISNULL(MailingCity, N'') FROM Parish.Family WHERE Id = $family1;"
    $hp2 = Invoke-Api $BaseUrl 'GET' 'FamilyProfile' 'GetMyFamilyProfile' $null $tokens.head
    Add-Case 'MS-09' 'The son is not the head (no edit, 403); the head may edit; another family''s e-mail 409; a missing state 422; the update keeps the name and stores the mailing address' "canEdit False, 403 Only The Head Of Family Can Update The Family Information.; canEdit True; 409; 422; 200; One$tag|(555) 777-8888|$tag.f1new$domain|77 New Road|Mailtown; mailingCity Mailtown" "canEdit $($kp.Data.family.canEditFamily), $($ku.Status) $($ku.Message); canEdit $($hp.Data.family.canEditFamily); $($dup.Status); $($ns.Status); $($hu.Status); $fam; mailingCity $($hp2.Data.family.mailingCity)" ($kp.Data.family.canEditFamily -eq $false -and $ku.Status -eq 403 -and $ku.Message -eq 'Only The Head Of Family Can Update The Family Information.' -and $hp.Data.family.canEditFamily -eq $true -and $dup.Status -eq 409 -and $ns.Status -eq 422 -and $hu.Status -eq 200 -and $fam -eq "One$tag|(555) 777-8888|$tag.f1new$domain|77 New Road|Mailtown" -and $hp2.Data.family.mailingCity -eq 'Mailtown')

    $signIn = Invoke-Api $BaseUrl 'PUT' 'FamilyProfile' 'UpdateMyFamily' (New-FamilyUpdate @{ email = $mail.admin }) $tokens.head
    $otherFamily = Invoke-Api $BaseUrl 'PUT' 'FamilyProfile' 'UpdateMyFamily' (New-FamilyUpdate @{ email = "$tag.f2$domain" }) $tokens.head
    $ownSignIn = Invoke-Api $BaseUrl 'PUT' 'FamilyProfile' 'UpdateMyFamily' (New-FamilyUpdate @{ email = $mail.head }) $tokens.head
    $kept = Get-Scalar "SELECT Email FROM Parish.Family WHERE Id = $family1;"
    $neutral = 'This Email Cannot Be Used For The Family. Please Enter Another Email.'
    Add-Case 'MS-10' 'Script 861: another user''s sign-in e-mail and another family''s e-mail get the same neutral 409; the head''s own sign-in e-mail is allowed' "409 $neutral (both); 200; $($mail.head)" "$($signIn.Status) $($signIn.Message); $($otherFamily.Status) $($otherFamily.Message); $($ownSignIn.Status); $kept" ($signIn.Status -eq 409 -and $signIn.Message -eq $neutral -and $otherFamily.Status -eq 409 -and $otherFamily.Message -eq $neutral -and $ownSignIn.Status -eq 200 -and $kept -eq $mail.head)

    $up = Invoke-Upload $BaseUrl 'MemberProfile' 'UploadMyMemberPhoto' $png 'me.png' $tokens.kid
    $own = Invoke-Raw $BaseUrl 'MemberProfile' 'GetMyMemberPhoto' $tokens.kid
    $byHead = Invoke-Raw $BaseUrl 'MemberProfile' 'GetMyMemberPhoto' $tokens.head "?memberId=$kurt"
    $none = Invoke-Raw $BaseUrl 'MemberProfile' 'GetMyMemberPhoto' $tokens.head "?memberId=$wendy"
    $other = Invoke-Raw $BaseUrl 'MemberProfile' 'GetMyMemberPhoto' $tokens.head "?memberId=$olga"
    $hp = Invoke-Api $BaseUrl 'GET' 'FamilyProfile' 'GetMyFamilyProfile' $null $tokens.head
    $flag = @($hp.Data.members | Where-Object { $_.id -eq $kurt })[0].hasPhoto
    Add-Case 'MS-11' 'The son uploads a photo; he and his father read it; a member without a photo and a member of another family give 404; the Family Profile shows hasPhoto' '200; 200 image/png; 200; 404; 404; hasPhoto True' "$($up.Status); $($own.Status) $($own.Type); $($byHead.Status); $($none.Status); $($other.Status); hasPhoto $flag" ($up.Status -eq 200 -and $own.Status -eq 200 -and $own.Type -like 'image/png*' -and $byHead.Status -eq 200 -and $none.Status -eq 404 -and $other.Status -eq 404 -and $flag -eq $true)

    $rm = Invoke-Api $BaseUrl 'DELETE' 'MemberProfile' 'RemoveMyMemberPhoto' $null $tokens.kid
    $rm2 = Invoke-Api $BaseUrl 'DELETE' 'MemberProfile' 'RemoveMyMemberPhoto' $null $tokens.kid
    $gone = Invoke-Raw $BaseUrl 'MemberProfile' 'GetMyMemberPhoto' $tokens.kid
    Add-Case 'MS-12' 'The son removes his photo; a second remove and the read give 404' '200; 404; 404' "$($rm.Status) $($rm.Message); $($rm2.Status); $($gone.Status)" ($rm.Status -eq 200 -and $rm2.Status -eq 404 -and $gone.Status -eq 404)
    #endregion

    #region Sacrament status and My Parish Profile
    $hs = Invoke-Api $BaseUrl 'GET' 'SacramentalRecord' 'GetMySacramentStatus' $null $tokens.head
    $ks = Invoke-Api $BaseUrl 'GET' 'SacramentalRecord' 'GetMySacramentStatus' $null $tokens.kid
    $ls = Invoke-Api $BaseUrl 'GET' 'SacramentalRecord' 'GetMySacramentStatus' $null $tokens.lone
    $sh = @($hs.Data | Where-Object { $_.id -eq $hank })[0]; $sk = @($hs.Data | Where-Object { $_.id -eq $kurt })[0]; $sw = @($hs.Data | Where-Object { $_.id -eq $wendy })[0]
    Add-Case 'MS-13' 'GetMySacramentStatus: the head sees three members (his baptism from the old parish, the son''s, none for the wife); the son only himself; no member 404' '3; Hank True, Kurt True, Wendy False; 1 (self True); 404' "$(@($hs.Data).Count); Hank $($sh.hasBaptism), Kurt $($sk.hasBaptism), Wendy $($sw.hasBaptism); $(@($ks.Data).Count) (self $(@($ks.Data)[0].isSelf)); $($ls.Status)" (@($hs.Data).Count -eq 3 -and $sh.hasBaptism -eq $true -and $sk.hasBaptism -eq $true -and $sw.hasBaptism -eq $false -and @($ks.Data).Count -eq 1 -and @($ks.Data)[0].isSelf -eq $true -and $ls.Status -eq 404)

    $mp = Invoke-Api $BaseUrl 'GET' 'MyParishProfile' 'GetMyParishProfile' $null $tokens.kid
    $ma = Invoke-Api $BaseUrl 'GET' 'MyParishProfile' 'GetMyParishProfile' $null $tokens.admin
    $priest = @($mp.Data.clergy)[0]
    Add-Case 'MS-14' 'GetMyParishProfile (a parishioner): the parish with its diocese, the parish priest first, no mass schedule; the administrator holds no right on the Member Portal page' "200; E2E Parish $tag, E2E Diocese $tag; Parish Priest E2E Admin$tag; 0 mass times; 403" "$($mp.Status); $($mp.Data.parish.name), $($mp.Data.parish.dioceseName); $($priest.roleName) $($priest.name); $(@($mp.Data.massSchedule).Count) mass times; $($ma.Status)" ($mp.Status -eq 200 -and $mp.Data.parish.name -eq "E2E Parish $tag" -and $mp.Data.parish.dioceseName -eq "E2E Diocese $tag" -and $priest.roleName -eq 'Parish Priest' -and $priest.name -eq "E2E Admin$tag" -and @($mp.Data.massSchedule).Count -eq 0 -and $ma.Status -eq 403)

    # Script 862: the office timings are saved with the worship settings (feature 89) and shown on My Parish Profile, by day and time.
    $timings = @(@{ dayId = 6; opensAt = '10:00:00'; closesAt = '13:00:00' }, @{ dayId = 1; opensAt = '15:00:00'; closesAt = '18:00:00' }, @{ dayId = 1; opensAt = '09:00:00'; closesAt = '12:30:00' })
    $ws = Invoke-Api $BaseUrl 'POST' 'WorshipSetting' 'SaveWorshipSetting' @{ weekdayMassStartsAt = '07:00:00'; weekdayMassEndsAt = '08:00:00'; officeTimings = $timings } $tokens.admin
    $overlap = Invoke-Api $BaseUrl 'POST' 'WorshipSetting' 'SaveWorshipSetting' @{ officeTimings = @(@{ dayId = 4; opensAt = '09:00:00'; closesAt = '13:00:00' }, @{ dayId = 4; opensAt = '12:00:00'; closesAt = '17:00:00' }) } $tokens.admin
    $byKid = Invoke-Api $BaseUrl 'POST' 'WorshipSetting' 'SaveWorshipSetting' @{ officeTimings = @() } $tokens.kid
    $wg = Invoke-Api $BaseUrl 'GET' 'WorshipSetting' 'GetWorshipSetting' $null $tokens.admin
    $mp2 = Invoke-Api $BaseUrl 'GET' 'MyParishProfile' 'GetMyParishProfile' $null $tokens.kid
    $order = (@($wg.Data.officeTimings) | ForEach-Object { "$($_.dayName) $($_.opensAt)-$($_.closesAt)" }) -join ', '
    $shown = (@($mp2.Data.officeTimings) | ForEach-Object { "$($_.dayName) $($_.opensAt)-$($_.closesAt)" }) -join ', '
    $expectedOrder = 'Monday 09:00:00-12:30:00, Monday 15:00:00-18:00:00, Saturday 10:00:00-13:00:00'
    Add-Case 'MS-18' 'Script 862: the administrator saves three office timings with the worship settings; an overlap in a day 400; a parishioner cannot save (403); both reads answer them by day and time' "200; 400 overlap; 403; $expectedOrder (settings and My Parish Profile); 07:00:00 kept" "$($ws.Status); $($overlap.Status) $(if ($overlap.Raw -like '*Must Not Overlap*') { 'overlap' } else { $overlap.Raw }); $($byKid.Status); $order | $shown; $($wg.Data.weekdayMassStartsAt)" ($ws.Status -eq 200 -and $overlap.Status -eq 400 -and $overlap.Raw -like '*Office Timings Of The Same Day Must Not Overlap.*' -and $byKid.Status -eq 403 -and $order -eq $expectedOrder -and $shown -eq $expectedOrder -and $wg.Data.weekdayMassStartsAt -eq '07:00:00')

    # Script 863: the Parish page (ParishProfile/GetParishProfile, feature 33) answers the same office timings.
    $pp = Invoke-Api $BaseUrl 'GET' 'ParishProfile' 'GetParishProfile' $null $tokens.admin
    $onParish = (@($pp.Data.officeTimings) | ForEach-Object { "$($_.dayName) $($_.opensAt)-$($_.closesAt)" }) -join ', '
    Add-Case 'MS-19' 'Script 863: GetParishProfile (the Parish page) answers the office timings by day and time' "200; $expectedOrder" "$($pp.Status); $onParish" ($pp.Status -eq 200 -and $onParish -eq $expectedOrder)

    $names = @('massSchedule', 'ministries', 'staff') | Where-Object { $pp.Data.PSObject.Properties.Name -contains $_ }
    $same = @('massSchedule', 'ministries', 'staff') | Where-Object { (@($pp.Data.$_) | ConvertTo-Json -Compress -Depth 4) -eq (@($mp2.Data.$_) | ConvertTo-Json -Compress -Depth 4) }
    Add-Case 'MS-20' 'Script 865: GetParishProfile (the redesigned Parish page) answers the mass schedule, the ministries and the staff, the same rows as My Parish Profile' 'massSchedule, ministries, staff present; the same 3 lists' "$($names -join ', ') present; the same $(@($same).Count) lists" (@($names).Count -eq 3 -and @($same).Count -eq 3)
    #endregion

    #region Add Family: Create As Household
    $first = Invoke-Api $BaseUrl 'POST' 'Family' 'SaveFamily' (New-FamilyBody '8') $tokens.admin
    $hh = (Get-Scalar "SELECT CAST(h.Id AS varchar(12)) + '|' + h.Name + '|' + CAST(ISNULL(h.HeadMemberId, 0) AS varchar(12)) + '|' + CAST((SELECT COUNT(*) FROM Parish.HouseholdFamily WHERE HouseholdId = h.Id AND EndedOn IS NULL) AS varchar(12)) + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M8') AS varchar(12)) FROM Parish.Household AS h WHERE h.ParishId = $parishId;").Split('|')
    $householdId = [int]$hh[0]
    Add-Case 'MS-15' 'SaveFamily with Create As Household: one household named after the family, the adult head its Head of Household, the family linked' "201; House$tag, head = the new head, 1 family" "$($first.Status) $($first.Message); $($hh[1]), head $($hh[2]) (member $($hh[4])), $($hh[3]) family" ($first.Status -in @(200, 201) -and $hh[1] -eq "House$tag" -and $hh[2] -eq $hh[4] -and $hh[3] -eq '1')

    $list = Invoke-Api $BaseUrl 'GET' 'Family' 'GetFamilyHouseholds' $null $tokens.admin "?pageNumber=1&pageSize=20&search=House$tag"
    $kl = Invoke-Api $BaseUrl 'GET' 'Family' 'GetFamilyHouseholds' $null $tokens.kid
    $item = @($list.Data.items)[0]
    Add-Case 'MS-16' 'GetFamilyHouseholds: the new household with its code; a parishioner holds no right on Families' "200; 1 item House$tag with a code; 403" "$($list.Status); $(@($list.Data.items).Count) item $($item.name) code $($item.code); $($kl.Status)" ($list.Status -eq 200 -and @($list.Data.items).Count -eq 1 -and $item.name -eq "House$tag" -and $item.code -and $kl.Status -eq 403)

    $missing = Invoke-Api $BaseUrl 'POST' 'Family' 'SaveFamily' (New-FamilyBody '9' @{ name = "Join$tag"; createAsHousehold = $false }) $tokens.admin
    $unknown = Invoke-Api $BaseUrl 'POST' 'Family' 'SaveFamily' (New-FamilyBody '9' @{ name = "Join$tag"; createAsHousehold = $false; householdId = 2147480000 }) $tokens.admin
    $both = Invoke-Api $BaseUrl 'POST' 'Family' 'SaveFamily' (New-FamilyBody '9' @{ name = "Join$tag"; createAsHousehold = $true; householdId = $householdId }) $tokens.admin
    $join = Invoke-Api $BaseUrl 'POST' 'Family' 'SaveFamily' (New-FamilyBody '9' @{ name = "Join$tag"; createAsHousehold = $false; householdId = $householdId }) $tokens.admin
    $count = Get-Scalar "SELECT CAST(COUNT(*) AS varchar(12)) + '|' + CAST((SELECT COUNT(*) FROM Parish.Household WHERE ParishId = $parishId) AS varchar(12)) FROM Parish.HouseholdFamily WHERE HouseholdId = $householdId AND EndedOn IS NULL;"
    Add-Case 'MS-17' 'SaveFamily without Create As Household: no household 400, an unknown household 422, both given 400; the chosen household gains the family, no new household' '400; 422 The Selected Household Is Not Valid.; 400; 201; 2|1 (families|households)' "$($missing.Status); $($unknown.Status) $($unknown.Message); $($both.Status); $($join.Status); $count" ($missing.Status -eq 400 -and $unknown.Status -eq 422 -and $unknown.Message -eq 'The Selected Household Is Not Valid.' -and $both.Status -eq 400 -and $join.Status -in @(200, 201) -and $count -eq '2|1')
    #endregion
}
finally
{
    #region Cleanup
    if ($tokens.kid) { Invoke-Api $BaseUrl 'DELETE' 'MemberProfile' 'RemoveMyMemberPhoto' $null $tokens.kid | Out-Null }
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DELETE hf FROM Parish.HouseholdFamily AS hf INNER JOIN Parish.Household AS h ON h.Id = hf.HouseholdId INNER JOIN dbo.Parish AS p ON p.Id = h.ParishId WHERE p.DioceseId = @DioceseId;
DELETE h FROM Parish.Household AS h INNER JOIN dbo.Parish AS p ON p.Id = h.ParishId WHERE p.DioceseId = @DioceseId;
DELETE cc FROM Parish.CodeCounter AS cc INNER JOIN dbo.Parish AS p ON p.Id = cc.ParishId WHERE p.DioceseId = @DioceseId;
DELETE n FROM Parish.Notification AS n INNER JOIN dbo.Parish AS p ON p.Id = n.ParishId WHERE p.DioceseId = @DioceseId;
DELETE b FROM Parish.Baptism AS b INNER JOIN dbo.Parish AS p ON p.Id = b.ParishId WHERE p.DioceseId = @DioceseId;
UPDATE f SET f.HeadMemberId = NULL FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE s FROM Parish.MemberSacrament AS s INNER JOIN Parish.Member AS m ON m.Id = s.MemberId INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId WHERE p.DioceseId = @DioceseId;
DELETE fm FROM Parish.FamilyMembership AS fm INNER JOIN dbo.Parish AS p ON p.Id = fm.ParishId WHERE p.DioceseId = @DioceseId;
DELETE m FROM Parish.Member AS m INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId WHERE p.DioceseId = @DioceseId;
DELETE f FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE s FROM Parish.ParishSetting AS s INNER JOIN dbo.Parish AS p ON p.Id = s.ParishId WHERE p.DioceseId = @DioceseId;
DELETE ot FROM Parish.ParishOfficeTiming AS ot INNER JOIN dbo.Parish AS p ON p.Id = ot.ParishId WHERE p.DioceseId = @DioceseId;
DELETE ws FROM Parish.WorshipSetting AS ws INNER JOIN dbo.Parish AS p ON p.Id = ws.ParishId WHERE p.DioceseId = @DioceseId;
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @DioceseId;
UPDATE dbo.Parish SET PastorId = NULL WHERE DioceseId = @DioceseId;
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.Member WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.Family WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.Household WHERE Name LIKE N'%$tag')
     + (SELECT COUNT(*) FROM Parish.Baptism WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.ParishOfficeTiming AS ot INNER JOIN dbo.Parish AS p ON p.Id = ot.ParishId WHERE p.Code LIKE N'$tag%') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'MS-99' 'Cleanup: the test diocese, parishes, settings (worship settings and office timings included), accounts, families, members, households, counters and baptisms are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
