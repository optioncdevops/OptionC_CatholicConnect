# End-to-end checks of phase RC6 (Congregation portal foundation: the Acutis onboarding of a Provincial, the Congregation JWT scheme of the Diocese API, the portal
# sign-in, profile, password flows, dashboard, presences, house picker and the users a Provincial manages) against a RUNNING Diocese API and a RUNNING ParishAcutis API and
# the development database. Read .claude/phases/ReligiousCongregation/phase-6-portal-foundation/TEST.md for the case list.
#
# Prerequisites: both APIs are running (dotnet run --project Source/Backend/src/Services/Diocese/CatholicConnect.Diocese.API --launch-profile http, and the same for
# ParishAcutis); scripts 142 to 160, 300 to 307 and 350 to 355 are applied. No account or password of the system is needed: the script creates two fictional dioceses, a
# temporary diocese administrator (staff token for the wrong-scheme checks), a temporary Acutis administrator, two fictional congregations (one with two provinces), their
# presences, houses, a parish and a member, and removes every row and account it made at the end, whatever the result. Passwords are random values made in the script.
# Mail is off in Development: the invite link of a Local Superior is replaced by a token the script stores itself (only its SHA-256 hash, as the API does).
# Secrets are never written in this file: the database comes from the environment of the shell that runs it.
#   $env:SQLCMDSERVER, $env:SQLCMDDBNAME, and for a SQL login $env:SQLCMDUSER, $env:SQLCMDPASSWORD
# Optional: $env:DIOCESE_API_BASE (default http://localhost:5093/api/v1), $env:ACUTIS_API_BASE (default http://localhost:5091/api/v1)
# Result: one line per case (PASS / FAIL) and a count; the exit code is the number of failures.
# RC10 (2026-11-23): the portal calls go to the Congregation API (its own service, http://localhost:5087, gateway /congregation; controllers renamed: CongregationAuthentication ->
# Authentication, Portal{X} -> {X}); the staff calls stay on the Diocese API. Optional: $env:CONGREGATION_API_BASE (default http://localhost:5087/api/v1).

$ErrorActionPreference = 'Stop'
$diocese = if ($env:DIOCESE_API_BASE) { $env:DIOCESE_API_BASE } else { 'http://localhost:5093/api/v1' }
$congregation = if ($env:CONGREGATION_API_BASE) { $env:CONGREGATION_API_BASE } else { 'http://localhost:5087/api/v1' }
$acutis = if ($env:ACUTIS_API_BASE) { $env:ACUTIS_API_BASE } else { 'http://localhost:5091/api/v1' }
$results = New-Object System.Collections.Generic.List[object]

function Call([string]$Base, [string]$Method, [string]$Path, $Body = $null, [string]$Token = $null) {
    $headers = @{}
    if ($Token) { $headers['Authorization'] = "Bearer $Token" }
    $args2 = @{ Uri = "$Base/$Path"; Method = $Method; Headers = $headers; UseBasicParsing = $true; ContentType = 'application/json' }
    if ($null -ne $Body) { $args2['Body'] = ($Body | ConvertTo-Json -Compress) }
    try {
        $r = Invoke-WebRequest @args2
        $json = $null
        try { $json = $r.Content | ConvertFrom-Json } catch { }
        return @{ Status = [int]$r.StatusCode; Raw = $r.Content; Json = $json }
    }
    catch {
        $resp = $_.Exception.Response
        if ($null -eq $resp) { throw }
        $raw = ''
        try { $reader = New-Object System.IO.StreamReader($resp.GetResponseStream()); $raw = $reader.ReadToEnd() } catch { }
        $json = $null
        try { $json = $raw | ConvertFrom-Json } catch { }
        return @{ Status = [int]$resp.StatusCode; Raw = $raw; Json = $json }
    }
}

function D([string]$Method, [string]$Path, $Body = $null, [string]$Token = $null) { Call $diocese $Method $Path $Body $Token }
function P([string]$Method, [string]$Path, $Body = $null, [string]$Token = $null) { Call $congregation $Method $Path $Body $Token }
function A([string]$Method, [string]$Path, $Body = $null, [string]$Token = $null) { Call $acutis $Method $Path $Body $Token }

function Check([string]$Id, [string]$Case, [bool]$Ok, [string]$Detail = '') {
    $results.Add([pscustomobject]@{ Id = $Id; Case = $Case; Ok = $Ok; Detail = $Detail })
    $mark = if ($Ok) { 'PASS' } else { 'FAIL' }
    Write-Output ('{0}  {1}  {2}  {3}' -f $mark, $Id, $Case, $Detail)
}

function Sql([string]$Query) {
    & sqlcmd -C -I -b -h -1 -W -Q "SET NOCOUNT ON; $Query"
}

function Sha256Hex([string]$Text) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try { return (($sha.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($Text)) | ForEach-Object { $_.ToString('x2') }) -join '') } finally { $sha.Dispose() }
}

$suffix = '@e2e-rc6.catholicconnect.local'
$tag = 'ZZ E2E RC6'
$staffPassword = 'E2e#Rc6' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'a1'
$provincialPassword = 'Prov#Rc6' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'b2'
$localPassword = 'Local#Rc6' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'c3'
$cleanup = "DELETE r FROM dbo.CongregationPasswordReset r INNER JOIN dbo.UserDetails u ON u.Id = r.UserId WHERE u.Email LIKE N'%$suffix';
            DELETE cu FROM dbo.CongregationUser cu INNER JOIN dbo.UserDetails u ON u.Id = cu.UserId WHERE u.Email LIKE N'%$suffix';
            DELETE a FROM dbo.CongregationAssignment a INNER JOIN dbo.CongregationMember m ON m.Id = a.MemberId INNER JOIN dbo.CongregationPresence p ON p.Id = m.PresenceId INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE m FROM dbo.CongregationMember m INNER JOIN dbo.CongregationPresence p ON p.Id = m.PresenceId INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE h FROM dbo.CongregationHouse h INNER JOIN dbo.CongregationPresence p ON p.Id = h.PresenceId INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE p FROM dbo.CongregationPresence p INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE v FROM dbo.CongregationProvince v INNER JOIN dbo.Congregation c ON c.Id = v.CongregationId WHERE c.Name LIKE N'$tag%';
            DELETE FROM dbo.Congregation WHERE Name LIKE N'$tag%';
            DELETE pa FROM dbo.Parish pa INNER JOIN dbo.Diocese d ON d.Id = pa.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE FROM dbo.ReligiousPerson WHERE Email LIKE N'%$suffix';
            DELETE FROM dbo.UserDetails WHERE Email LIKE N'%$suffix';
            DELETE FROM ParishAcutis.UserDetails WHERE Email LIKE N'%$suffix';
            DELETE mr FROM Diocese.ModuleRight mr INNER JOIN dbo.Diocese d ON d.Id = mr.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE FROM dbo.Diocese WHERE Name LIKE N'$tag%';"

try {
    Sql $cleanup | Out-Null
    Sql "DECLARE @country int = (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 ORDER BY Id), @desig int = (SELECT TOP (1) Id FROM dbo.Designation ORDER BY Id);
         INSERT INTO dbo.Diocese (Name, CountryId) VALUES (N'$tag A', @country), (N'$tag B', @country);
         DECLARE @a int = (SELECT Id FROM dbo.Diocese WHERE Name = N'$tag A'), @b int = (SELECT Id FROM dbo.Diocese WHERE Name = N'$tag B');
         DECLARE @pw varbinary(512);
         EXEC dbo.usp_Password_Encrypt @Password = N'$staffPassword', @PasswordEncrypted = @pw OUTPUT;
         INSERT INTO dbo.UserDetails (Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, DioceseId, HasDiocesePortalAccess) VALUES (N'staff$suffix', @pw, N'Staff', N'A', 1, @a, 1);
         INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight) VALUES (@a, 1, 71, 1);
         INSERT INTO ParishAcutis.UserDetails (Email, PasswordEncrypted, FirstName, LastName, RoleId, IsActive, IsLocked, IsDeleted) VALUES (N'acutis$suffix', @pw, N'Acutis', N'Rc6', 1, 1, 0, 0);
         INSERT INTO dbo.Congregation (CongregationType, Name, Abbreviation, CanonicalRight, InstituteForm, IsActive, CreatedBy) VALUES (1, N'$tag Men', N'ZR6M', 1, 1, 1, 1), (2, N'$tag Women', N'ZR6W', 1, 1, 1, 1);
         DECLARE @c int = (SELECT Id FROM dbo.Congregation WHERE Name = N'$tag Men'), @x int = (SELECT Id FROM dbo.Congregation WHERE Name = N'$tag Women');
         INSERT INTO dbo.CongregationProvince (CongregationId, Name) VALUES (@c, N'Zz Province East'), (@c, N'Zz Province West');
         DECLARE @east int = (SELECT Id FROM dbo.CongregationProvince WHERE CongregationId = @c AND Name = N'Zz Province East'), @west int = (SELECT Id FROM dbo.CongregationProvince WHERE CongregationId = @c AND Name = N'Zz Province West');
         INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, ProvinceId, ArrivedOn, Status, CreatedBy) VALUES (@a, @c, @east, '2001-02-03', 1, 1), (@b, @c, @west, NULL, 1, 1), (@a, @x, NULL, NULL, 1, 1);
         DECLARE @pa int = (SELECT Id FROM dbo.CongregationPresence WHERE DioceseId = @a AND CongregationId = @c), @pb int = (SELECT Id FROM dbo.CongregationPresence WHERE DioceseId = @b AND CongregationId = @c), @px int = (SELECT Id FROM dbo.CongregationPresence WHERE CongregationId = @x);
         INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId, City, CreatedBy) VALUES (@pa, N'Zz House East', 2, N'East Town', 1), (@pb, N'Zz House West', 2, N'West Town', 1), (@px, N'Zz House Women', 1, N'Women Town', 1);
         INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
         VALUES (@a, N'ZZRC6E1', N'Zzrc6e Parish', N'Patron', '2000-01-01', '2000-01-01', N'Line', N'Parish Town', N'00001', @country, N'0000000000');
         INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId) VALUES
         (8, @a, N'Zzadam', N'Zzrc6e Brother', '1980-01-01', @desig, N'0000000000', N'brother$suffix', N'Line', N'Town', N'00001', @country);
         INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, PerpetualProfessionDate) SELECT @pa, Id, '2005-01-01' FROM dbo.ReligiousPerson WHERE Email = N'brother$suffix';
         INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, HouseId, RoleId, StartDate)
         SELECT m.Id, 1, (SELECT Id FROM dbo.CongregationHouse WHERE PresenceId = @pa), 7, '2020-01-01' FROM dbo.CongregationMember m WHERE m.PresenceId = @pa;" | Out-Null

    $ids = Sql "SELECT CONCAT((SELECT Id FROM dbo.Congregation WHERE Name = N'$tag Men'), '|', (SELECT Id FROM dbo.CongregationProvince WHERE Name = N'Zz Province East' AND CongregationId = (SELECT Id FROM dbo.Congregation WHERE Name = N'$tag Men')), '|',
                (SELECT Id FROM dbo.CongregationProvince WHERE Name = N'Zz Province West' AND CongregationId = (SELECT Id FROM dbo.Congregation WHERE Name = N'$tag Men')), '|',
                (SELECT h.Id FROM dbo.CongregationHouse h WHERE h.Name = N'Zz House East' AND h.PresenceId IN (SELECT p.Id FROM dbo.CongregationPresence p INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%')), '|',
                (SELECT h.Id FROM dbo.CongregationHouse h WHERE h.Name = N'Zz House West' AND h.PresenceId IN (SELECT p.Id FROM dbo.CongregationPresence p INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%')), '|',
                (SELECT h.Id FROM dbo.CongregationHouse h WHERE h.Name = N'Zz House Women' AND h.PresenceId IN (SELECT p.Id FROM dbo.CongregationPresence p INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%')), '|',
                (SELECT p.Id FROM dbo.CongregationPresence p INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId INNER JOIN dbo.Congregation c ON c.Id = p.CongregationId WHERE d.Name = N'$tag A' AND c.Name = N'$tag Men'), '|',
                (SELECT p.Id FROM dbo.CongregationPresence p INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId INNER JOIN dbo.Congregation c ON c.Id = p.CongregationId WHERE d.Name = N'$tag B' AND c.Name = N'$tag Men'), '|',
                (SELECT p.Id FROM dbo.CongregationPresence p INNER JOIN dbo.Congregation c ON c.Id = p.CongregationId WHERE c.Name = N'$tag Women'));" | Select-Object -First 1
    $cid, $east, $west, $houseEast, $houseWest, $houseWomen, $presenceA, $presenceB, $presenceX = ("$ids".Trim() -split '\|') | ForEach-Object { [int]$_ }

    $acutisToken = (A 'POST' 'Authentication/SignIn' @{ email = "acutis$suffix"; password = $staffPassword }).Json.resultData.token
    $staffToken = (D 'POST' 'Authentication/SignIn' @{ email = "staff$suffix"; password = $staffPassword }).Json.resultData.token
    Check 'T0' 'Setup: Acutis and staff tokens issued' ([bool]$acutisToken -and [bool]$staffToken)

    # ----- Acutis onboarding (feature 10)
    $noProvince = A 'POST' 'CongregationUser/SaveUser' @{ congregationId = $cid; firstName = 'Zzprov'; lastName = 'Rc6'; email = "provincial$suffix"; provinceId = $null; password = $provincialPassword; confirmPassword = $provincialPassword } $acutisToken
    Check 'T1' 'Acutis: a Provincial without a province of a congregation with provinces answers 422' ($noProvince.Status -eq 422 -and $noProvince.Json.statusMessage -eq 'Select A Province Of This Congregation.') "status=$($noProvince.Status)"
    $weakPw = A 'POST' 'CongregationUser/SaveUser' @{ congregationId = $cid; firstName = 'Zzprov'; lastName = 'Rc6'; email = "provincial$suffix"; provinceId = $east; password = 'weak'; confirmPassword = 'weak' } $acutisToken
    Check 'T1b' 'Acutis: a weak starting password answers 400' ($weakPw.Status -eq 400) "status=$($weakPw.Status)"
    $prov = A 'POST' 'CongregationUser/SaveUser' @{ congregationId = $cid; firstName = 'Zzprov'; lastName = 'Rc6'; email = "provincial$suffix"; provinceId = $east; password = $provincialPassword; confirmPassword = $provincialPassword } $acutisToken
    $provincialId = [int]$prov.Json.resultData
    Check 'T2' 'Acutis: SaveUser of the Provincial of province East answers 201 with the id' ($prov.Status -eq 201 -and $prov.Json.statusMessage -eq 'Saved Successfully.' -and $provincialId -gt 0) "status=$($prov.Status)"
    $dup = A 'POST' 'CongregationUser/SaveUser' @{ congregationId = $cid; firstName = 'Zzdup'; lastName = 'Rc6'; email = "provincial$suffix"; provinceId = $east; password = $provincialPassword; confirmPassword = $provincialPassword } $acutisToken
    Check 'T3' 'Acutis: the same e-mail again answers 409' ($dup.Status -eq 409 -and $dup.Json.statusMessage -eq 'An Account With This Email Already Exists.') "status=$($dup.Status)"
    $list = A 'GET' "CongregationUser/GetUsers?congregationId=$cid&pageNumber=1&pageSize=10" $null $acutisToken
    $row = @($list.Json.resultData.items | Where-Object { $_.id -eq $provincialId })[0]
    Check 'T4' 'Acutis: GetUsers lists the Provincial (role 1, province East, active, no sign-in yet)' ($list.Status -eq 200 -and $list.Json.resultData.totalCount -eq 1 -and $row.role -eq 1 -and $row.provinceName -eq 'Zz Province East' -and $row.isActive -and $null -eq $row.lastSignInAt) "total=$($list.Json.resultData.totalCount)"
    $flag = Sql "SELECT CONCAT(HasCongregationPortalAccess, '|', HasDiocesePortalAccess, '|', ISNULL(DioceseId, 0), '|', PrimaryRoleId) FROM dbo.UserDetails WHERE Id = $provincialId;" | Select-Object -First 1
    Check 'T4b' 'The account has the congregation portal flag only, no diocese, role 8 (Religious Men)' ("$flag".Trim() -eq '1|0|0|8') "flag=$flag"

    # ----- Portal sign-in and the audience rule
    $wrong = P 'POST' 'Authentication/SignIn' @{ email = "provincial$suffix"; password = 'Wrong#Pass1' }
    Check 'T5a' 'Portal: a wrong password answers 401 "Invalid Email Or Password."' ($wrong.Status -eq 401 -and $wrong.Json.statusMessage -eq 'Invalid Email Or Password.') "status=$($wrong.Status)"
    $staffOnPortal = P 'POST' 'Authentication/SignIn' @{ email = "staff$suffix"; password = $staffPassword }
    Check 'T5b' 'Portal: a diocese staff account cannot sign in to the portal (401)' ($staffOnPortal.Status -eq 401) "status=$($staffOnPortal.Status)"
    $portalOnStaff = D 'POST' 'Authentication/SignIn' @{ email = "provincial$suffix"; password = $provincialPassword }
    Check 'T5c' 'Diocese portal: a congregation account cannot sign in to the staff portal (401)' ($portalOnStaff.Status -eq 401) "status=$($portalOnStaff.Status)"
    $signIn = P 'POST' 'Authentication/SignIn' @{ email = "provincial$suffix"; password = $provincialPassword }
    $pt = $signIn.Json.resultData.token
    $u = $signIn.Json.resultData.user
    Check 'T5' 'Portal: SignIn answers { token, user } with role 1, congregation, type 1, province East, no house' ($signIn.Status -eq 200 -and [bool]$pt -and $u.userId -eq $provincialId -and $u.roleId -eq 1 -and $u.roleName -eq 'Provincial' -and $u.congregationId -eq $cid -and $u.congregationName -eq "$tag Men" -and $u.congregationType -eq 1 -and $u.provinceId -eq $east -and $u.provinceName -eq 'Zz Province East' -and $null -eq $u.houseId -and $u.firstName -eq 'Zzprov' -and $u.email -eq "provincial$suffix") "status=$($signIn.Status)"
    $menuIds = @($signIn.Json.resultData.menu | ForEach-Object { $_.featureId })
    Check 'T5m' 'RC10: the sign-in answers the server menu of the Provincial (13 entries with Users 10, without the inactive Reports 14) and one role' ($menuIds.Count -eq 13 -and $menuIds -contains 10 -and -not ($menuIds -contains 14) -and @($signIn.Json.resultData.roles).Count -eq 1) "menu=$($menuIds -join ',')"
    $sess = P 'GET' 'Authentication/GetSession' $null $pt
    Check 'T5s' 'RC10: GetSession answers the same user and menu' ($sess.Status -eq 200 -and $sess.Json.resultData.user.roleId -eq 1 -and @($sess.Json.resultData.menu).Count -eq 13) "status=$($sess.Status)"
    $r = D 'GET' 'Authentication/GetSession' $null $pt
    Check 'T6a' 'A congregation token is refused by a staff endpoint of the Diocese API (401)' ($r.Status -eq 401) "status=$($r.Status)"
    $r = A 'GET' "CongregationUser/GetUsers?congregationId=$cid" $null $pt
    Check 'T6b' 'A congregation token is refused by the ParishAcutis API (401)' ($r.Status -eq 401) "status=$($r.Status)"
    $r = P 'GET' 'Dashboard/GetDashboard' $null $staffToken
    Check 'T6c' 'A staff token is refused by the portal (401)' ($r.Status -eq 401) "status=$($r.Status)"
    $r = P 'GET' 'Dashboard/GetDashboard'
    Check 'T6d' 'An anonymous request is refused by the portal (401)' ($r.Status -eq 401) "status=$($r.Status)"
    $r = P 'GET' 'Authentication/GetProfile' $null $staffToken
    Check 'T6e' 'A staff token is refused by GetProfile of the portal (401)' ($r.Status -eq 401) "status=$($r.Status)"
    $men = D 'GET' "MenCongregation/GetCongregations?pageNumber=1&pageSize=10" $null $pt
    Check 'T6f' 'A congregation token is refused by the diocese congregation pages (401)' ($men.Status -eq 401) "status=$($men.Status)"

    $profile = P 'GET' 'Authentication/GetProfile' $null $pt
    Check 'T7' 'GetProfile answers the same user object as SignIn' ($profile.Status -eq 200 -and $profile.Json.resultData.userId -eq $provincialId -and $profile.Json.resultData.role -eq 1 -and $profile.Json.resultData.provinceId -eq $east) "status=$($profile.Status)"

    # ----- Dashboard, presences, house picker (Provincial of East: diocese A only)
    $dash = P 'GET' 'Dashboard/GetDashboard' $null $pt
    $dd = $dash.Json.resultData
    Check 'T8' 'GetDashboard of province East: 1 diocese, 1 house, 1 member, 0 pending approvals, every *Count field present' ($dash.Status -eq 200 -and $dd.dioceseCount -eq 1 -and $dd.houseCount -eq 1 -and $dd.memberCount -eq 1 -and $dd.inFormationCount -eq 0 -and $dd.awayNowCount -eq 0 -and $dd.overdueCount -eq 0 -and $dd.pendingApprovalCount -eq 0) "raw=$($dash.Raw)"
    $pres = P 'GET' 'Presence/GetPresences?pageNumber=1&pageSize=100&sortBy=diocese' $null $pt
    $p0 = @($pres.Json.resultData.items)[0]
    Check 'T9a' 'GetPresences (page size 100, sortBy=diocese) answers the presence of diocese A only, with the 10.2 / shapes fields' ($pres.Status -eq 200 -and $pres.Json.resultData.totalCount -eq 1 -and $p0.id -eq $presenceA -and $p0.dioceseName -eq "$tag A" -and $p0.provinceId -eq $east -and $p0.houseCount -eq 1 -and $p0.memberCount -eq 1 -and $p0.status -eq 1 -and ($p0.PSObject.Properties.Name -contains 'agreementValidTo') -and ($p0.PSObject.Properties.Name -contains 'awayNowCount')) "total=$($pres.Json.resultData.totalCount)"
    $one = P 'GET' "Presence/GetPresence?id=$presenceA" $null $pt
    Check 'T9b' 'GetPresence of diocese A answers the detail (parishCount, contact, notes)' ($one.Status -eq 200 -and $one.Json.resultData.id -eq $presenceA -and ($one.Json.resultData.PSObject.Properties.Name -contains 'parishCount') -and ($one.Json.resultData.PSObject.Properties.Name -contains 'contactName')) "status=$($one.Status)"
    $other = P 'GET' "Presence/GetPresence?id=$presenceB" $null $pt
    Check 'T9c' 'GetPresence of a presence of province West answers 404' ($other.Status -eq 404) "status=$($other.Status)"
    $foreign = P 'GET' "Presence/GetPresence?id=$presenceX" $null $pt
    Check 'T9d' 'GetPresence of another congregation answers 404' ($foreign.Status -eq 404) "status=$($foreign.Status)"
    $bad = P 'GET' 'Presence/GetPresences?pageNumber=1&pageSize=101' $null $pt
    Check 'T9e' 'GetPresences with a page size above 100 answers 400' ($bad.Status -eq 400) "status=$($bad.Status)"
    $houses = P 'GET' 'House/GetHouseOptions' $null $pt
    $hIds = @($houses.Json.resultData.houses | ForEach-Object { $_.id })
    Check 'T10a' 'GetHouseOptions without presenceId: the houses in scope only (East), house types, no parishes' ($houses.Status -eq 200 -and $hIds.Count -eq 1 -and $hIds[0] -eq $houseEast -and @($houses.Json.resultData.houseTypes).Count -gt 0 -and @($houses.Json.resultData.parishes).Count -eq 0) "houses=$($hIds -join ',')"
    $withParish = P 'GET' "House/GetHouseOptions?presenceId=$presenceA&search=Zzrc6e" $null $pt
    Check 'T10b' 'GetHouseOptions of diocese A with a parish prefix: the parish of the diocese' ($withParish.Status -eq 200 -and @($withParish.Json.resultData.parishes | Where-Object { $_.name -eq 'Zzrc6e Parish' }).Count -eq 1) "status=$($withParish.Status)"
    $outParish = P 'GET' "House/GetHouseOptions?presenceId=$presenceB" $null $pt
    Check 'T10c' 'GetHouseOptions of a presence outside the scope: no house, no parish' ($outParish.Status -eq 200 -and @($outParish.Json.resultData.houses).Count -eq 0 -and @($outParish.Json.resultData.parishes).Count -eq 0) "status=$($outParish.Status)"

    # ----- Users (Provincial)
    $west1 = P 'POST' 'User/SaveUser' @{ firstName = 'Zzlocal'; lastName = 'West'; email = "localwest$suffix"; houseId = $houseWest } $pt
    Check 'T11a' 'SaveUser for a house of province West answers 422' ($west1.Status -eq 422 -and $west1.Json.statusMessage -eq 'The House Is Not A House Of Your Congregation In Your Province.') "status=$($west1.Status)"
    $women = P 'POST' 'User/SaveUser' @{ firstName = 'Zzlocal'; lastName = 'Women'; email = "localwomen$suffix"; houseId = $houseWomen } $pt
    Check 'T11b' 'SaveUser for a house of another congregation answers 422' ($women.Status -eq 422) "status=$($women.Status)"
    $invite = P 'POST' 'User/SaveUser' @{ firstName = 'Zzlocal'; lastName = 'East'; email = "local$suffix"; houseId = $houseEast } $pt
    $localId = [int]$invite.Json.resultData
    Check 'T11' 'SaveUser invites the Local Superior of house East (201, "Saved Successfully.", the id)' ($invite.Status -eq 201 -and $invite.Json.statusMessage -eq 'Saved Successfully.' -and $localId -gt 0) "status=$($invite.Status)"
    $tokens = Sql "SELECT COUNT(1) FROM dbo.CongregationPasswordReset WHERE UserId = $localId AND UsedAt IS NULL AND ExpiresAt > DATEADD(DAY, 6, SYSUTCDATETIME());" | Select-Object -First 1
    Check 'T11c' 'The invite stored one usable 7-day token hash' ("$tokens".Trim() -eq '1') "tokens=$tokens"
    $users = P 'GET' 'User/GetUsers?pageNumber=1&pageSize=10' $null $pt
    $lr = @($users.Json.resultData.items | Where-Object { $_.id -eq $localId })[0]
    $pr = @($users.Json.resultData.items | Where-Object { $_.id -eq $provincialId })[0]
    Check 'T12' 'GetUsers: the Provincial (with lastSignInAt) and the Local Superior (role 2, house East, diocese A)' ($users.Status -eq 200 -and $users.Json.resultData.totalCount -eq 2 -and $lr.role -eq 2 -and $lr.houseId -eq $houseEast -and $lr.houseName -eq 'Zz House East' -and $lr.dioceseName -eq "$tag A" -and $lr.isActive -and $null -ne $pr.lastSignInAt) "total=$($users.Json.resultData.totalCount)"
    $roleFilter = P 'GET' 'User/GetUsers?pageNumber=1&pageSize=10&role=2' $null $pt
    Check 'T12b' 'GetUsers role=2: the Local Superior only' ($roleFilter.Status -eq 200 -and $roleFilter.Json.resultData.totalCount -eq 1) "total=$($roleFilter.Json.resultData.totalCount)"
    $getOne = P 'GET' "User/GetUser?id=$localId" $null $pt
    Check 'T12c' 'GetUser answers the row shape' ($getOne.Status -eq 200 -and $getOne.Json.resultData.id -eq $localId -and $getOne.Json.resultData.email -eq "local$suffix") "status=$($getOne.Status)"
    $selfDeactivate = P 'PUT' 'User/DeactivateUser' @{ id = $provincialId } $pt
    Check 'T12d' 'DeactivateUser of a Provincial (not a Local Superior) answers 404' ($selfDeactivate.Status -eq 404) "status=$($selfDeactivate.Status)"

    # ----- The invite link (mail is off: the script stores a token of its own, only its hash)
    $linkToken = [Guid]::NewGuid().ToString('N') + [Guid]::NewGuid().ToString('N')
    Sql "UPDATE dbo.CongregationPasswordReset SET UsedAt = SYSUTCDATETIME() WHERE UserId = $localId AND UsedAt IS NULL; INSERT INTO dbo.CongregationPasswordReset (UserId, TokenHash, ExpiresAt) VALUES ($localId, '$(Sha256Hex $linkToken)', DATEADD(DAY, 7, SYSUTCDATETIME()));" | Out-Null
    $reset = P 'POST' 'Authentication/ResetPassword' @{ token = $linkToken; newPassword = $localPassword; confirmPassword = $localPassword }
    Check 'T13a' 'ResetPassword with the invite token answers 200 "Password Reset Successfully."' ($reset.Status -eq 200 -and $reset.Json.statusMessage -eq 'Password Reset Successfully.') "status=$($reset.Status)"
    $again = P 'POST' 'Authentication/ResetPassword' @{ token = $linkToken; newPassword = $localPassword; confirmPassword = $localPassword }
    Check 'T13b' 'The same token again answers 422' ($again.Status -eq 422) "status=$($again.Status)"
    $neutral = P 'POST' 'Authentication/ForgotPassword' @{ email = "nobody$suffix" }
    Check 'T13c' 'ForgotPassword of an unknown e-mail answers 200 with the neutral text' ($neutral.Status -eq 200 -and $neutral.Json.statusMessage -eq 'If The E-Mail Belongs To An Account, A Reset Link Has Been Sent.') "status=$($neutral.Status) msg=$($neutral.Json.statusMessage)"

    # ----- Local Superior
    $ls = P 'POST' 'Authentication/SignIn' @{ email = "local$suffix"; password = $localPassword }
    $lt = $ls.Json.resultData.token
    Check 'T14' 'The Local Superior signs in: role 2, house East, province East' ($ls.Status -eq 200 -and $ls.Json.resultData.user.roleId -eq 2 -and $ls.Json.resultData.user.houseId -eq $houseEast -and $ls.Json.resultData.user.houseName -eq 'Zz House East' -and $ls.Json.resultData.user.provinceId -eq $east) "status=$($ls.Status)"
    $lmenu = @($ls.Json.resultData.menu | ForEach-Object { $_.featureId })
    Check 'T14m' 'RC10: the Local Superior menu has 9 entries and no Dioceses, Works, Parishes, Users' ($lmenu.Count -eq 9 -and -not ($lmenu | Where-Object { $_ -in 2, 8, 9, 10 })) "menu=$($lmenu -join ',')"
    $r = P 'GET' 'User/GetUsers?pageNumber=1&pageSize=10' $null $lt
    Check 'T15a' 'A Local Superior is refused on GetUsers (403 "Only A Provincial May Perform This Action.")' ($r.Status -eq 403 -and $r.Json.statusMessage -eq 'Only A Provincial May Perform This Action.') "status=$($r.Status)"
    $r = P 'POST' 'User/SaveUser' @{ firstName = 'Zz'; lastName = 'Zz'; email = "other$suffix"; houseId = $houseEast } $lt
    Check 'T15b' 'A Local Superior is refused on SaveUser (403, before validation)' ($r.Status -eq 403) "status=$($r.Status)"
    $r = P 'PUT' 'User/ResetUserPassword' @{ id = $localId } $lt
    Check 'T15c' 'A Local Superior is refused on ResetUserPassword (403)' ($r.Status -eq 403) "status=$($r.Status)"
    $ldash = P 'GET' 'Dashboard/GetDashboard' $null $lt
    Check 'T16a' 'Dashboard of the Local Superior: 1 house, 1 resident' ($ldash.Status -eq 200 -and $ldash.Json.resultData.houseCount -eq 1 -and $ldash.Json.resultData.memberCount -eq 1) "raw=$($ldash.Raw)"
    $lp = P 'GET' 'Presence/GetPresences?pageNumber=1&pageSize=100' $null $lt
    Check 'T16b' 'Presences of the Local Superior: the presence of the house only' ($lp.Status -eq 200 -and $lp.Json.resultData.totalCount -eq 1 -and @($lp.Json.resultData.items)[0].id -eq $presenceA) "total=$($lp.Json.resultData.totalCount)"
    $lh = P 'GET' 'House/GetHouseOptions' $null $lt
    Check 'T16c' 'House options of the Local Superior: the own house only' ($lh.Status -eq 200 -and @($lh.Json.resultData.houses).Count -eq 1 -and @($lh.Json.resultData.houses)[0].id -eq $houseEast) "status=$($lh.Status)"
    $wrongCur = P 'POST' 'Authentication/ChangePassword' @{ currentPassword = 'Wrong#Pass1'; newPassword = 'Changed#Rc6x1'; confirmPassword = 'Changed#Rc6x1' } $lt
    Check 'T17a' 'ChangePassword with a wrong current password answers 422' ($wrongCur.Status -eq 422 -and $wrongCur.Json.statusMessage -eq 'The Current Password Is Incorrect.') "status=$($wrongCur.Status)"
    $newLocal = 'Changed#Rc6' + [Guid]::NewGuid().ToString('N').Substring(0, 6) + 'd4'
    $changed = P 'POST' 'Authentication/ChangePassword' @{ currentPassword = $localPassword; newPassword = $newLocal; confirmPassword = $newLocal } $lt
    Check 'T17b' 'ChangePassword answers 200 "Password Changed Successfully."' ($changed.Status -eq 200 -and $changed.Json.statusMessage -eq 'Password Changed Successfully.') "status=$($changed.Status)"

    # ----- The Provincial manages the Local Superior
    $upd = P 'PUT' 'User/UpdateUser' @{ id = $localId; firstName = 'Zzlocal'; lastName = 'East Renamed'; email = "local$suffix"; houseId = $houseEast } $pt
    Check 'T18a' 'UpdateUser answers 200 "Updated Successfully."' ($upd.Status -eq 200 -and $upd.Json.statusMessage -eq 'Updated Successfully.') "status=$($upd.Status)"
    $updWest = P 'PUT' 'User/UpdateUser' @{ id = $localId; firstName = 'Zzlocal'; lastName = 'East'; email = "local$suffix"; houseId = $houseWest } $pt
    Check 'T18b' 'UpdateUser to a house outside the province answers 422' ($updWest.Status -eq 422) "status=$($updWest.Status)"
    $rup = P 'PUT' 'User/ResetUserPassword' @{ id = $localId } $pt
    Check 'T18c' 'ResetUserPassword answers 200 with the reset-link message' ($rup.Status -eq 200 -and $rup.Json.statusMessage -eq 'A Password Reset Link Has Been Sent To The User.') "status=$($rup.Status)"
    $deact = P 'PUT' 'User/DeactivateUser' @{ id = $localId } $pt
    Check 'T19a' 'DeactivateUser answers 200 "User Deactivated Successfully."' ($deact.Status -eq 200 -and $deact.Json.statusMessage -eq 'User Deactivated Successfully.') "status=$($deact.Status)"
    $r = P 'GET' 'Dashboard/GetDashboard' $null $lt
    Check 'T19b' 'The open token of the deactivated Local Superior is refused at once (401)' ($r.Status -eq 401) "status=$($r.Status)"
    $r = P 'POST' 'Authentication/SignIn' @{ email = "local$suffix"; password = $newLocal }
    Check 'T19c' 'The deactivated Local Superior cannot sign in (403 "Your Account Is Disabled...")' ($r.Status -eq 403) "status=$($r.Status)"

    # ----- Acutis changes the Provincial: the stale token is refused, then deactivation
    $move = A 'PUT' 'CongregationUser/UpdateUser' @{ id = $provincialId; congregationId = $cid; firstName = 'Zzprov'; lastName = 'Rc6'; email = "provincial$suffix"; provinceId = $west; isActive = $true } $acutisToken
    Check 'T20a' 'Acutis: UpdateUser moves the Provincial to province West (200)' ($move.Status -eq 200) "status=$($move.Status)"
    $r = P 'GET' 'Dashboard/GetDashboard' $null $pt
    Check 'T20b' 'The token with the old province is refused (401 "Your Access Has Changed. Please Sign In Again.")' ($r.Status -eq 401 -and $r.Json.statusMessage -eq 'Your Access Has Changed. Please Sign In Again.') "status=$($r.Status)"
    $newProv = 'Reset#Rc6' + [Guid]::NewGuid().ToString('N').Substring(0, 6) + 'e5'
    $ar = A 'PUT' 'CongregationUser/ResetUserPassword' @{ id = $provincialId; congregationId = $cid; newPassword = $newProv; confirmPassword = $newProv } $acutisToken
    $si = P 'POST' 'Authentication/SignIn' @{ email = "provincial$suffix"; password = $newProv }
    Check 'T20c' 'Acutis: ResetUserPassword answers 200 and the Provincial signs in with it (province West now)' ($ar.Status -eq 200 -and $si.Status -eq 200 -and $si.Json.resultData.user.provinceId -eq $west) "reset=$($ar.Status) signIn=$($si.Status)"
    $wrongCong = A 'PUT' 'CongregationUser/DeactivateUser' @{ id = $provincialId; congregationId = $cid + 100000 } $acutisToken
    Check 'T20d' 'Acutis: DeactivateUser with another congregation answers 404' ($wrongCong.Status -eq 404) "status=$($wrongCong.Status)"
    $ad = A 'PUT' 'CongregationUser/DeactivateUser' @{ id = $provincialId; congregationId = $cid } $acutisToken
    $si2 = P 'POST' 'Authentication/SignIn' @{ email = "provincial$suffix"; password = $newProv }
    Check 'T20e' 'Acutis: DeactivateUser answers 200 and the Provincial can no longer sign in (403)' ($ad.Status -eq 200 -and $si2.Status -eq 403) "deactivate=$($ad.Status) signIn=$($si2.Status)"
}
finally {
    Sql $cleanup | Out-Null
    $left = Sql "SELECT CONCAT((SELECT COUNT(1) FROM dbo.UserDetails WHERE Email LIKE N'%$suffix'), '|', (SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'$tag%'), '|', (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'$tag%'), '|', (SELECT COUNT(1) FROM ParishAcutis.UserDetails WHERE Email LIKE N'%$suffix'));" | Select-Object -First 1
    Write-Output "Rows left (accounts|congregations|dioceses|acutis accounts): $left"
}

$failed = @($results | Where-Object { -not $_.Ok }).Count
Write-Output ''
Write-Output ('{0} cases, {1} passed, {2} failed' -f $results.Count, ($results.Count - $failed), $failed)
exit $failed
