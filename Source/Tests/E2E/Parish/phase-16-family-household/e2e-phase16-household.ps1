# End-to-end checks of Parish phase 16 step D (Households: list, details, options, family choices, head candidates, add, update, associate, remove,
# change head, deactivate and the freeze, activate, delete, the Member Portal Family Profile) against a running Parish API and the development database
# (script 852 applied).
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase16-household.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with two parishes, an administrator, a reader role with Read Only on Households, a parishioner (role 10) with
# sign-in (e-mails ending @e2e.catholicconnect.local, random passwords generated here), four families in parish one and one in parish two, and removes
# everything it created in the finally block. No existing row is changed.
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

$tag = "e16h$(Get-Random -Minimum 10000 -Maximum 99999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passReader = New-Password; $passMember = New-Password
$mail = @{ admin = "$tag.admin$domain"; reader = "$tag.reader$domain"; member = "$tag.member$domain" }

try
{
    #region Setup
    $setup = @"
DECLARE @StateId int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id);
DECLARE @pa varbinary(512), @pr varbinary(512), @pm varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pa OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passReader', @PasswordEncrypted = @pr OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passMember', @PasswordEncrypted = @pm OUTPUT;
INSERT INTO dbo.Diocese (Code, Name, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Email, Mobile)
VALUES (N'$tag', N'E2E Diocese $tag', '1900-01-01', '1900-01-01', N'1 Cathedral Way', N'Testopolis', @StateId, N'10000', 1, N'$tag.diocese$domain', N'5550000000');
DECLARE @DioceseId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag', N'E2E Parish $tag', N'Saint Test', '2000-01-01', '2000-01-01', N'1 Test Street', N'Testville', @StateId, N'12345', 1, N'5551234567', N'$tag.parish$domain');
DECLARE @ParishId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag-2', N'E2E Other Parish $tag', N'Saint Other', '2000-01-01', '2000-01-01', N'9 Other Street', N'Otherville', @StateId, N'12346', 1, N'5559876543', N'$tag.parish2$domain');
DECLARE @Parish2Id int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E Reader $tag', 2, 0, @ParishId);
DECLARE @ReaderRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId, N'$($mail.admin)',  @pa, N'E2E',  N'Admin',  1, 1, 0, 0, 1),
 (@DioceseId, @ParishId, N'$($mail.reader)', @pr, N'E2E',  N'Reader', @ReaderRoleId, 1, 0, 0, 1),
 (@DioceseId, @ParishId, N'$($mail.member)', @pm, N'Mia',  N'One$tag', 10, 1, 0, 0, 1);
-- The reader role: Read Only on Households (131) in parish one.
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @ReaderRoleId, 303, 2);  -- Households: 303 since script 854 (131 before)
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId) VALUES
 (@ParishId, N'$tag-F1', N'One$tag', N'5551110000', N'$tag.f1$domain', N'1 Family Road', N'Testville', N'12345', 1),
 (@ParishId, N'$tag-F2', N'Two$tag', N'5552220000', N'$tag.f2$domain', N'2 Family Road', N'Testville', N'12345', 1),
 (@ParishId, N'$tag-F3', N'Three$tag', N'5553330000', N'$tag.f3$domain', N'3 Family Road', N'Testville', N'12345', 1),
 (@ParishId, N'$tag-F4', N'Four$tag', N'5554440000', N'$tag.f4$domain', N'4 Family Road', N'Testville', N'12345', 1),
 (@Parish2Id, N'$tag-F5', N'Five$tag', N'5555550000', N'$tag.f5$domain', N'5 Family Road', N'Otherville', N'12346', 1);
DECLARE @F1 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F1'), @F2 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F2'),
        @F3 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F3'), @F4 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F4'),
        @F5 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F5');
-- Family one: Mia (mother, head, sign-in), Sam (adult son). Family two: Greg (father, head). Family three: Tim (father, 10 years old). Family four: Ann (mother).
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, Email, HasPortalAccess) VALUES
 (@ParishId,  @F1, (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.member)'), N'$tag-M1', N'Mia', N'One$tag', '1975-01-01', 0, 1, 2, N'5551110001', 1, N'$tag.mia$domain', 1),
 (@ParishId,  @F1, NULL, N'$tag-M2', N'Sam',  N'One$tag',   '1998-01-01', 1, 1, 8, N'5551110002', 1, NULL, 0),
 (@ParishId,  @F2, NULL, N'$tag-M3', N'Greg', N'Two$tag',   '1970-01-01', 1, 1, 1, N'5552220001', 1, NULL, 0),
 (@ParishId,  @F3, NULL, N'$tag-M4', N'Tim',  N'Three$tag', DATEADD(YEAR, -10, CAST(SYSUTCDATETIME() AS date)), 1, 1, 1, N'5553330001', 1, NULL, 0),
 (@ParishId,  @F4, NULL, N'$tag-M5', N'Ann',  N'Four$tag',  '1980-01-01', 0, 1, 2, N'5554440001', 1, NULL, 0),
 (@Parish2Id, @F5, NULL, N'$tag-M6', N'Otto', N'Five$tag',  '1975-01-01', 1, 1, 1, N'5555550001', 1, NULL, 0);
UPDATE Parish.Family SET HeadMemberId = (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1') WHERE Id = @F1;
UPDATE Parish.Family SET HeadMemberId = (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M3') WHERE Id = @F2;
SELECT CAST(@ParishId AS varchar(12)) + '|' + CAST(@F1 AS varchar(12)) + '|' + CAST(@F2 AS varchar(12)) + '|' + CAST(@F3 AS varchar(12)) + '|' + CAST(@F4 AS varchar(12))
     + '|' + CAST(@F5 AS varchar(12)) + '|' + CAST(@StateId AS varchar(12))
     + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1') AS varchar(12)) + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M2') AS varchar(12))
     + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M3') AS varchar(12)) + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M4') AS varchar(12))
     + '|' + CAST((SELECT Id FROM Parish.Member WHERE Code = N'$tag-M5') AS varchar(12));
"@
    $ids = (Get-Scalar $setup).Split('|')
    $parishId = [int]$ids[0]; $f1 = [int]$ids[1]; $f2 = [int]$ids[2]; $f3 = [int]$ids[3]; $f4 = [int]$ids[4]; $f5 = [int]$ids[5]; $stateId = [int]$ids[6]
    $mia = [int]$ids[7]; $sam = [int]$ids[8]; $greg = [int]$ids[9]; $tim = [int]$ids[10]; $ann = [int]$ids[11]

    $tokens = @{}
    $signIns = @()
    foreach ($who in @('admin', 'reader', 'member'))
    {
        $password = switch ($who) { 'admin' { $passAdmin } 'reader' { $passReader } default { $passMember } }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'HH-01' 'Setup: the administrator, the reader and the parishioner sign in' '200 x3' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    $address = @{ addressLine1 = '7 Household Lane'; addressLine2 = $null; city = 'Testville'; stateId = $stateId; zipCode = '12345'; countryId = 1 }
    #endregion

    #region Reads and access
    $a = Invoke-Api $BaseUrl 'GET' 'Household' 'GetHouseholds' $null ''
    $m = Invoke-Api $BaseUrl 'GET' 'Household' 'GetHouseholds' $null $tokens.member
    $o = Invoke-Api $BaseUrl 'GET' 'Household' 'GetHouseholdOptions' $null $tokens.admin
    Add-Case 'HH-02' 'GetHouseholds without a token; a parishioner holds no right on Households; GetHouseholdOptions' '401, 403, 200 with countries and the parish country' "$($a.Status), $($m.Status), $($o.Status) parish country $($o.Data.setting.parishCountryId)" ($a.Status -eq 401 -and $m.Status -eq 403 -and $o.Status -eq 200 -and @($o.Data.countries).Count -gt 0 -and $o.Data.setting.parishCountryId -eq 1)

    $c = Invoke-Api $BaseUrl 'GET' 'Household' 'GetHouseholdFamilyChoices' $null $tokens.admin '?pageNumber=1&pageSize=20'
    $cIds = @($c.Data.items | ForEach-Object { $_.id })
    $cs = Invoke-Api $BaseUrl 'GET' 'Household' 'GetHouseholdFamilyChoices' $null $tokens.admin "?pageNumber=1&pageSize=20&search=Four$tag"
    Add-Case 'HH-03' 'GetHouseholdFamilyChoices: the four free families of the parish (never the other parish''s); the search' '200; 4, no F5; 1 (F4)' "$($c.Status); $($c.Data.totalCount), F5=$($cIds -contains $f5); $($cs.Data.totalCount)" ($c.Status -eq 200 -and $c.Data.totalCount -eq 4 -and -not ($cIds -contains $f5) -and $cs.Data.totalCount -eq 1 -and @($cs.Data.items)[0].id -eq $f4)

    $hc = Invoke-Api $BaseUrl 'GET' 'Household' 'GetHouseholdHeadCandidates' $null $tokens.admin "?familyIds=$f1&familyIds=$f2&familyIds=$f3"
    $hcIds = @($hc.Data | ForEach-Object { $_.id })
    Add-Case 'HH-04' 'GetHouseholdHeadCandidates of three chosen families: Mia and Greg; never the adult son or the 10-year-old father (F17)' '200; 2 (Mia, Greg)' "$($hc.Status); $($hcIds.Count)" ($hc.Status -eq 200 -and $hcIds.Count -eq 2 -and $hcIds -contains $mia -and $hcIds -contains $greg -and -not ($hcIds -contains $sam) -and -not ($hcIds -contains $tim))
    #endregion

    #region Add
    $base = @{ name = "E2E House $tag"; familyIds = @($f1, $f2); headMemberId = $mia } + $address
    $v = Invoke-Api $BaseUrl 'POST' 'Household' 'SaveHousehold' (@{ name = ''; familyIds = @(); headMemberId = 0 } + $address) $tokens.admin
    $son = Invoke-Api $BaseUrl 'POST' 'Household' 'SaveHousehold' (@{ name = "E2E House $tag"; familyIds = @($f1, $f2); headMemberId = $sam } + $address) $tokens.admin
    $oth = Invoke-Api $BaseUrl 'POST' 'Household' 'SaveHousehold' (@{ name = "E2E House $tag"; familyIds = @($f1, $f5); headMemberId = $mia } + $address) $tokens.admin
    $rd = Invoke-Api $BaseUrl 'POST' 'Household' 'SaveHousehold' $base $tokens.reader
    Add-Case 'HH-05' 'SaveHousehold refusals: empty form, an adult son as head, a family of another parish, the reader (Read Only)' '400, 422 The Selected Member Is Not Eligible To Be The Head Of Household., 422 The Selected Family Is Not Available Or Already Belongs To A Household., 403' "$($v.Status), $($son.Status) $($son.Message), $($oth.Status) $($oth.Message), $($rd.Status)" ($v.Status -eq 400 -and $son.Status -eq 422 -and $son.Message -eq 'The Selected Member Is Not Eligible To Be The Head Of Household.' -and $oth.Status -eq 422 -and $oth.Message -eq 'The Selected Family Is Not Available Or Already Belongs To A Household.' -and $rd.Status -eq 403)

    $add = Invoke-Api $BaseUrl 'POST' 'Household' 'SaveHousehold' $base $tokens.admin
    $hid = [int]$add.Data
    $code = Get-Scalar "SELECT Code FROM Parish.Household WHERE Id = $hid AND ParishId = $parishId;"
    $dup = Invoke-Api $BaseUrl 'POST' 'Household' 'SaveHousehold' (@{ name = "E2E House B $tag"; familyIds = @($f2, $f4); headMemberId = $ann } + $address) $tokens.admin
    Add-Case 'HH-06' 'SaveHousehold saves the household with the code HH0001 and returns its id; a family already in a household is refused' '201 Saved successfully.; HH0001; 422' "$($add.Status) $($add.Message); $code; $($dup.Status)" ($add.Status -eq 201 -and $add.Message -eq 'Saved successfully.' -and $hid -gt 0 -and $code -eq 'HH0001' -and $dup.Status -eq 422)
    #endregion

    #region Details, list, change head, associate, remove
    $d = Invoke-Api $BaseUrl 'GET' 'Household' 'GetHousehold' $null $tokens.reader "?id=$hid"
    Add-Case 'HH-07' 'GetHousehold (the reader): household, head, two families, three members, two history rows' '200; head Mia; 2 families; 3 members; 2 history' "$($d.Status); head $($d.Data.household.headMemberId); $(@($d.Data.families).Count) families; $(@($d.Data.members).Count) members; $(@($d.Data.history).Count) history" ($d.Status -eq 200 -and $d.Data.household.headMemberId -eq $mia -and @($d.Data.families).Count -eq 2 -and @($d.Data.members).Count -eq 3 -and @($d.Data.history).Count -eq 2 -and @($d.Data.members | Where-Object { $_.isHouseholdHead -and $_.id -eq $mia }).Count -eq 1)

    $l = Invoke-Api $BaseUrl 'GET' 'Household' 'GetHouseholds' $null $tokens.admin '?pageNumber=1&pageSize=10&sortBy=name'
    $li = Invoke-Api $BaseUrl 'GET' 'Household' 'GetHouseholds' $null $tokens.admin '?pageNumber=1&pageSize=10&isActive=false'
    $lb = Invoke-Api $BaseUrl 'GET' 'Household' 'GetHouseholds' $null $tokens.admin '?pageNumber=1&pageSize=10&sortBy=name%3Bdrop'
    $row = @($l.Data.items)[0]
    Add-Case 'HH-08' 'GetHouseholds: one row with the counts; the inactive filter; a malformed sort value' '200; 1 row, 2 families, 3 members; 0; 400' "$($l.Status); $($l.Data.totalCount) row, $($row.familyCount) families, $($row.memberCount) members; $($li.Data.totalCount); $($lb.Status)" ($l.Status -eq 200 -and $l.Data.totalCount -eq 1 -and $row.familyCount -eq 2 -and $row.memberCount -eq 3 -and $li.Data.totalCount -eq 0 -and $lb.Status -eq 400)

    $same = Invoke-Api $BaseUrl 'POST' 'Household' 'ChangeHouseholdHead' @{ householdId = $hid; memberId = $mia } $tokens.admin
    $out = Invoke-Api $BaseUrl 'POST' 'Household' 'ChangeHouseholdHead' @{ householdId = $hid; memberId = $ann } $tokens.admin
    $ok = Invoke-Api $BaseUrl 'POST' 'Household' 'ChangeHouseholdHead' @{ householdId = $hid; memberId = $greg } $tokens.admin
    $famHead = Get-Scalar "SELECT CAST(HeadMemberId AS varchar(12)) FROM Parish.Family WHERE Id = $f1;"
    Add-Case 'HH-09' 'ChangeHouseholdHead: the current head, a member outside the household, then Greg; the families keep their own heads' '422 The Selected Member Is Already The Head Of Household., 422, 200 Updated successfully.; family one head Mia' "$($same.Status) $($same.Message), $($out.Status), $($ok.Status) $($ok.Message); $famHead" ($same.Status -eq 422 -and $same.Message -eq 'The Selected Member Is Already The Head Of Household.' -and $out.Status -eq 422 -and $ok.Status -eq 200 -and $ok.Message -eq 'Updated successfully.' -and $famHead -eq "$mia")

    $as = Invoke-Api $BaseUrl 'POST' 'Household' 'AssociateHouseholdFamily' @{ householdId = $hid; familyId = $f4 } $tokens.admin
    $hf = Invoke-Api $BaseUrl 'POST' 'Household' 'RemoveHouseholdFamily' @{ householdId = $hid; familyId = $f2; reason = 'E2E' } $tokens.admin
    $nr = Invoke-Api $BaseUrl 'POST' 'Household' 'RemoveHouseholdFamily' @{ householdId = $hid; familyId = $f4; reason = '' } $tokens.admin
    $rm = Invoke-Api $BaseUrl 'POST' 'Household' 'RemoveHouseholdFamily' @{ householdId = $hid; familyId = $f4; reason = 'E2E: moved in with relatives.' } $tokens.admin
    $hist = Get-Scalar "SELECT CAST(EndReason AS varchar(3)) + '|' + Reason FROM Parish.HouseholdFamily WHERE HouseholdId = $hid AND FamilyId = $f4;"
    Add-Case 'HH-10' 'Associate family four; removing the head''s family is refused; a removal without a reason; remove family four with the reason (kept in the history)' '200 Saved successfully., 422 Choose Another Head..., 400, 200; 1|reason' "$($as.Status) $($as.Message), $($hf.Status) $($hf.Message), $($nr.Status), $($rm.Status); $hist" ($as.Status -eq 200 -and $as.Message -eq 'Saved successfully.' -and $hf.Status -eq 422 -and $hf.Message -eq 'Choose Another Head Of Household Before Removing The Family Of The Current Head.' -and $nr.Status -eq 400 -and $rm.Status -eq 200 -and $hist -eq '1|E2E: moved in with relatives.')
    #endregion

    #region Member Portal Family Profile (F20)
    $p = Invoke-Api $BaseUrl 'GET' 'FamilyProfile' 'GetMyFamilyProfile' $null $tokens.member
    Add-Case 'HH-11' 'GetMyFamilyProfile (Mia): the household reference, name and Head of Household' "200; HH0001, E2E House $tag, Two$tag, Greg" "$($p.Status); $($p.Data.family.householdCode), $($p.Data.family.householdName), $($p.Data.family.householdHeadName)" ($p.Status -eq 200 -and $p.Data.family.householdCode -eq 'HH0001' -and $p.Data.family.householdName -eq "E2E House $tag" -and $p.Data.family.householdHeadName -eq "Two$tag, Greg")
    #endregion

    #region Update, deactivate (F18, script 883), delete (F19)
    $up = Invoke-Api $BaseUrl 'PUT' 'Household' 'UpdateHousehold' (@{ id = $hid; name = "E2E House Renamed $tag" } + $address) $tokens.admin
    # Script 883: a household with families cannot be deactivated (409). The frozen rules of F18 still hold for an inactive household that kept its families
    # (made inactive before script 883), so the test makes it inactive in the database.
    $st = Invoke-Api $BaseUrl 'PUT' 'Household' 'SetHouseholdStatus' @{ householdId = $hid; isActive = $false } $tokens.admin
    Invoke-Sql "UPDATE Parish.Household SET IsActive = 0, InactiveOn = CAST(SYSUTCDATETIME() AS date) WHERE Id = $hid;" | Out-Null
    $fe = Invoke-Api $BaseUrl 'PUT' 'Household' 'UpdateHousehold' (@{ id = $hid; name = 'Frozen' } + $address) $tokens.admin
    $fa = Invoke-Api $BaseUrl 'POST' 'Household' 'AssociateHouseholdFamily' @{ householdId = $hid; familyId = $f3 } $tokens.admin
    $fh = Invoke-Api $BaseUrl 'POST' 'Household' 'ChangeHouseholdHead' @{ householdId = $hid; memberId = $mia } $tokens.admin
    Add-Case 'HH-12' 'Update; deactivate with families is refused (409, script 883); an inactive household refuses edit, associate and head change' '200, 409 This Household Has Families And Cannot Be Made Inactive., 422 This Household Is Inactive... x3' "$($up.Status), $($st.Status) $($st.Message), $($fe.Status) $($fe.Message), $($fa.Status), $($fh.Status)" ($up.Status -eq 200 -and $st.Status -eq 409 -and $st.Message -eq 'This Household Has Families And Cannot Be Made Inactive.' -and $fe.Status -eq 422 -and $fe.Message -eq 'This Household Is Inactive. Activate It Before Making Changes.' -and $fa.Status -eq 422 -and $fh.Status -eq 422)

    $del = Invoke-Api $BaseUrl 'DELETE' 'Household' 'DeleteHousehold' $null $tokens.admin "?id=$hid"
    $r1 = Invoke-Api $BaseUrl 'POST' 'Household' 'ChangeHouseholdHead' @{ householdId = $hid; memberId = $mia } $tokens.admin
    $on = Invoke-Api $BaseUrl 'PUT' 'Household' 'SetHouseholdStatus' @{ householdId = $hid; isActive = $true } $tokens.admin
    $c1 = Invoke-Api $BaseUrl 'POST' 'Household' 'ChangeHouseholdHead' @{ householdId = $hid; memberId = $mia } $tokens.admin
    $c2 = Invoke-Api $BaseUrl 'POST' 'Household' 'RemoveHouseholdFamily' @{ householdId = $hid; familyId = $f2; reason = 'E2E: emptying.' } $tokens.admin
    $c3 = Invoke-Api $BaseUrl 'POST' 'Household' 'RemoveHouseholdFamily' @{ householdId = $hid; familyId = $f1; reason = 'E2E: emptying.' } $tokens.admin
    Add-Case 'HH-13' 'Delete with families is refused (409); activate; move the head to Mia, then remove family two; the head''s family one is refused while she is head' '409 This Household Has Families And Cannot Be Deleted., 422, 200, 200, 200, 422' "$($del.Status) $($del.Message), $($r1.Status), $($on.Status), $($c1.Status), $($c2.Status), $($c3.Status)" ($del.Status -eq 409 -and $del.Message -eq 'This Household Has Families And Cannot Be Deleted.' -and $r1.Status -eq 422 -and $on.Status -eq 200 -and $c1.Status -eq 200 -and $c2.Status -eq 200 -and $c3.Status -eq 422)

    # Family one moves to the other parish: the trigger ends its association and clears the head (F12); the household is then empty and can be deleted.
    Invoke-Sql "UPDATE Parish.Family SET ParishId = (SELECT Id FROM dbo.Parish WHERE Code = N'$tag-2') WHERE Id = $f1;" | Out-Null
    $t = Get-Scalar "SELECT CAST(EndReason AS varchar(3)) + '|' + ISNULL(CAST((SELECT HeadMemberId FROM Parish.Household WHERE Id = $hid) AS varchar(12)), 'null') FROM Parish.HouseholdFamily WHERE HouseholdId = $hid AND FamilyId = $f1;"
    $del2 = Invoke-Api $BaseUrl 'DELETE' 'Household' 'DeleteHousehold' $null $tokens.admin "?id=$hid"
    $gone = Invoke-Api $BaseUrl 'GET' 'Household' 'GetHousehold' $null $tokens.admin "?id=$hid"
    $kept = Get-Scalar "SELECT CAST(COUNT(*) AS varchar(12)) FROM Parish.HouseholdFamily WHERE HouseholdId = $hid;"
    Add-Case 'HH-14' 'A transferred family leaves (reason 2, head cleared); the empty household is deleted; its details are gone; its history stays' '2|null; 200 Deleted successfully.; 404; 3 rows' "$t; $($del2.Status) $($del2.Message); $($gone.Status); $kept rows" ($t -eq '2|null' -and $del2.Status -eq 200 -and $del2.Message -eq 'Deleted successfully.' -and $gone.Status -eq 404 -and $kept -eq '3')
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DELETE hf FROM Parish.HouseholdFamily AS hf INNER JOIN Parish.Household AS h ON h.Id = hf.HouseholdId INNER JOIN dbo.Parish AS p ON p.Id = h.ParishId WHERE p.DioceseId = @DioceseId;
DELETE h FROM Parish.Household AS h INNER JOIN dbo.Parish AS p ON p.Id = h.ParishId WHERE p.DioceseId = @DioceseId;
DELETE cc FROM Parish.CodeCounter AS cc INNER JOIN dbo.Parish AS p ON p.Id = cc.ParishId WHERE p.DioceseId = @DioceseId;
DELETE n FROM Parish.Notification AS n INNER JOIN dbo.Parish AS p ON p.Id = n.ParishId WHERE p.DioceseId = @DioceseId;
UPDATE f SET f.HeadMemberId = NULL FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE m FROM Parish.Member AS m INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId WHERE p.DioceseId = @DioceseId;
DELETE f FROM Parish.Family AS f INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId WHERE p.DioceseId = @DioceseId;
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @DioceseId;
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.Member WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.Family WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.Household WHERE Name LIKE N'E2E House%$tag') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'HH-99' 'Cleanup: the test diocese, parishes, role, rights, accounts, families, members, households, associations and counters are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
