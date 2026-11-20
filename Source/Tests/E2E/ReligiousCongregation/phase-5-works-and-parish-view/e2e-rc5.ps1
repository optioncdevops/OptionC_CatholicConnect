# End-to-end checks of phase RC5 (Religious Men / Women Congregations: works, kind 2 Congregation Work assignments, the presence delete guard for works, and the read-only
# Religious Congregations page of the Parish portal) against a RUNNING Diocese API and a RUNNING Parish API on the development database. Read
# .claude/phases/ReligiousCongregation/phase-5-works-and-parish-view/TEST.md for the case list.
#
# Prerequisites: both APIs are running (dotnet run --project Source/Backend/src/Services/Diocese/CatholicConnect.Diocese.API --launch-profile http, and the same for
# Source/Backend/src/Services/Parish/CatholicConnect.Parish.API); scripts 142 to 160, 300 to 307 and 330 to 336 are applied. No account or password of the system is needed:
# the script creates two fictional dioceses, one temporary diocese administrator (role 1) in each (diocese A: Read/Write on 71 and 72; diocese B: Read Only on 71, none on
# 72), two parishes in A (an institution in the first) and one in B, three parish users of parish One (the Admin role 1 with its default right on 113, a role with Read
# Only on 113, a role without it) and the Admin of parish Two (random passwords made in the script, stored through dbo.usp_Password_Encrypt), fictional religious persons,
# a men's and two women's masters with their presences in A and the memberships, and removes every row it made at the end, whatever the result.
# Secrets are never written in this file: the database comes from the environment of the shell that runs it.
#   $env:SQLCMDSERVER, $env:SQLCMDDBNAME, and for a SQL login $env:SQLCMDUSER, $env:SQLCMDPASSWORD
# Optional: $env:DIOCESE_API_BASE (default http://localhost:5083/api/v1), $env:PARISH_API_BASE (default http://localhost:5084/api/v1)
# Result: one line per case (PASS / FAIL) and a count; the exit code is the number of failures.

$ErrorActionPreference = 'Stop'
$base = if ($env:DIOCESE_API_BASE) { $env:DIOCESE_API_BASE } else { 'http://localhost:5083/api/v1' }
$parishBase = if ($env:PARISH_API_BASE) { $env:PARISH_API_BASE } else { 'http://localhost:5084/api/v1' }
$results = New-Object System.Collections.Generic.List[object]

function Call([string]$Method, [string]$Path, $Body = $null, [string]$Token = $null, [string]$Root = $base) {
    $headers = @{}
    if ($Token) { $headers['Authorization'] = "Bearer $Token" }
    $args2 = @{ Uri = "$Root/$Path"; Method = $Method; Headers = $headers; UseBasicParsing = $true; ContentType = 'application/json' }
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
        $reader = New-Object System.IO.StreamReader($resp.GetResponseStream())
        $raw = $reader.ReadToEnd()
        $json = $null
        try { $json = $raw | ConvertFrom-Json } catch { }
        return @{ Status = [int]$resp.StatusCode; Raw = $raw; Json = $json }
    }
}

function PCall([string]$Path, [string]$Token = $null) {
    return Call 'GET' $Path $null $Token $parishBase
}

function Check([string]$Id, [string]$Case, [bool]$Ok, [string]$Detail = '') {
    $results.Add([pscustomobject]@{ Id = $Id; Case = $Case; Ok = $Ok; Detail = $Detail })
    $mark = if ($Ok) { 'PASS' } else { 'FAIL' }
    Write-Output ('{0}  {1}  {2}  {3}' -f $mark, $Id, $Case, $Detail)
}

function Sql([string]$Query) {
    & sqlcmd -C -I -b -h -1 -W -Q "SET NOCOUNT ON; $Query"
}

$suffix = '@e2e-rc5.catholicconnect.local'
$tag = 'ZZ E2E RC5'
$password = 'E2e#Rc5' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'a1'
$start = (Get-Date).Date.AddYears(-1).ToString('yyyy-MM-dd')
$cleanup = "DELETE a FROM dbo.CongregationAssignment a INNER JOIN dbo.CongregationMember m ON m.Id = a.MemberId INNER JOIN dbo.CongregationPresence p ON p.Id = m.PresenceId INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE w FROM dbo.CongregationWork w INNER JOIN dbo.CongregationPresence p ON p.Id = w.PresenceId INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE l FROM dbo.CongregationParish l INNER JOIN dbo.CongregationPresence p ON p.Id = l.PresenceId INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE m FROM dbo.CongregationMember m INNER JOIN dbo.CongregationPresence p ON p.Id = m.PresenceId INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE h FROM dbo.CongregationHouse h INNER JOIN dbo.CongregationPresence p ON p.Id = h.PresenceId INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE p FROM dbo.CongregationPresence p INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE FROM dbo.Congregation WHERE Name LIKE N'$tag%';
            DELETE i FROM Parish.Institution i INNER JOIN dbo.Parish pa ON pa.Id = i.ParishId INNER JOIN dbo.Diocese d ON d.Id = pa.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE mr FROM Parish.ModuleRight mr INNER JOIN dbo.Parish pa ON pa.Id = mr.ParishId INNER JOIN dbo.Diocese d ON d.Id = pa.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE FROM dbo.ReligiousPerson WHERE Email LIKE N'%$suffix';
            DELETE ur FROM dbo.UserRole ur INNER JOIN dbo.UserDetails u ON u.Id = ur.UserId WHERE u.Email LIKE N'%$suffix';
            DELETE FROM dbo.UserDetails WHERE Email LIKE N'%$suffix';
            DELETE r FROM dbo.Role r INNER JOIN dbo.Parish pa ON pa.Id = r.ParishId INNER JOIN dbo.Diocese d ON d.Id = pa.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE pa FROM dbo.Parish pa INNER JOIN dbo.Diocese d ON d.Id = pa.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE mr FROM Diocese.ModuleRight mr INNER JOIN dbo.Diocese d ON d.Id = mr.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE FROM dbo.Diocese WHERE Name LIKE N'$tag%';"

try {
    Sql $cleanup | Out-Null
    Sql "DECLARE @country int = (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 ORDER BY Id), @desig int = (SELECT TOP (1) Id FROM dbo.Designation ORDER BY Id);
         INSERT INTO dbo.Diocese (Name, CountryId) VALUES (N'$tag A', @country), (N'$tag B', @country);
         DECLARE @a int = (SELECT Id FROM dbo.Diocese WHERE Name = N'$tag A'), @b int = (SELECT Id FROM dbo.Diocese WHERE Name = N'$tag B');
         INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
         VALUES (@a, N'ZZRC5E1', N'Zzrc5e Parish One', N'Patron', '2000-01-01', '2000-01-01', N'Line', N'One Town', N'00001', @country, N'0000000000'),
                (@a, N'ZZRC5E2', N'Zzrc5e Parish Two', N'Patron', '2000-01-01', '2000-01-01', N'Line', N'Two Town', N'00002', @country, N'0000000000'),
                (@b, N'ZZRC5E3', N'Zzrc5e Parish Other', N'Patron', '2000-01-01', '2000-01-01', N'Line', N'Other Town', N'00003', @country, N'0000000000');
         DECLARE @p1 int = (SELECT Id FROM dbo.Parish WHERE Code = N'ZZRC5E1' AND DioceseId = @a), @p2 int = (SELECT Id FROM dbo.Parish WHERE Code = N'ZZRC5E2' AND DioceseId = @a);
         INSERT INTO Parish.Institution (ParishId, Code, Name, IsManagedByParish, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email)
         VALUES (@p1, N'ZZRC5EI', N'Zzrc5e School', 1, '2000-01-01', '2000-01-01', N'Line', N'Town', N'00001', @country, N'0000000000', N'school$suffix');
         INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'$tag Viewer', 2, 0, @p1), (N'$tag Outsider', 2, 0, @p1);
         DECLARE @viewer int = (SELECT Id FROM dbo.Role WHERE Name = N'$tag Viewer'), @outsider int = (SELECT Id FROM dbo.Role WHERE Name = N'$tag Outsider');
         INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@p1, @viewer, 113, 2), (@p1, @outsider, 1, 2);
         DECLARE @pw varbinary(512);
         EXEC dbo.usp_Password_Encrypt @Password = N'$password', @PasswordEncrypted = @pw OUTPUT;
         INSERT INTO dbo.UserDetails (Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, DioceseId, HasDiocesePortalAccess) VALUES
         (N'admina$suffix', @pw, N'Admin', N'A', 1, @a, 1), (N'adminb$suffix', @pw, N'Admin', N'B', 1, @b, 1);
         INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
         (@a, @p1, N'padmin$suffix', @pw, N'Parish', N'Admin', 1, 1, 0, 0, 1), (@a, @p1, N'pviewer$suffix', @pw, N'Parish', N'Viewer', @viewer, 1, 0, 0, 1),
         (@a, @p1, N'poutsider$suffix', @pw, N'Parish', N'Outsider', @outsider, 1, 0, 0, 1), (@a, @p2, N'padmin2$suffix', @pw, N'Parish', N'Admin Two', 1, 1, 0, 0, 1);
         INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight) VALUES (@a, 1, 71, 1), (@a, 1, 72, 1), (@b, 1, 71, 2);
         INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId) VALUES
         (8, @a, N'Zzadam', N'Zzrc5e Brother', '1980-01-01', @desig, N'0000000000', N'brother$suffix', N'Line', N'Town', N'00001', @country),
         (9, @a, N'Zzirene', N'Zzrc5e Sister', '1990-01-01', @desig, N'0000000000', N'sister$suffix', N'Line', N'Town', N'00001', @country);
         INSERT INTO dbo.Congregation (CongregationType, Name, Abbreviation, CanonicalRight, InstituteForm, IsActive, CreatedBy) VALUES
         (1, N'$tag Men One', N'ZR5M', 1, 1, 1, 1), (2, N'$tag Women One', N'ZR5W', 1, 1, 1, 1), (2, N'$tag Women Two', N'ZR5X', 1, 1, 1, 1);
         INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, Status, CreatedBy) SELECT @a, Id, 1, 1 FROM dbo.Congregation WHERE Name LIKE N'$tag%';
         INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, MemberStatus, CreatedBy)
         SELECT p.Id, r.Id, 1, 1 FROM dbo.ReligiousPerson r INNER JOIN dbo.CongregationPresence p ON p.DioceseId = @a INNER JOIN dbo.Congregation c ON c.Id = p.CongregationId
         WHERE r.Email LIKE N'%$suffix' AND c.Abbreviation = CASE WHEN r.RoleId = 9 THEN N'ZR5W' ELSE N'ZR5M' END AND c.Name LIKE N'$tag%';" | Out-Null
    $ids = @{}
    foreach ($line in (Sql "SELECT CONCAT(N'p:', c.Abbreviation, N'=', p.Id) FROM dbo.CongregationPresence p INNER JOIN dbo.Congregation c ON c.Id = p.CongregationId WHERE c.Name LIKE N'$tag%'
                           UNION ALL SELECT CONCAT(N'm:', LEFT(r.Email, CHARINDEX(N'@', r.Email) - 1), N'=', m.Id) FROM dbo.CongregationMember m INNER JOIN dbo.ReligiousPerson r ON r.Id = m.ReligiousPersonId WHERE r.Email LIKE N'%$suffix'
                           UNION ALL SELECT CONCAT(N'pa:', pa.Code, N'=', pa.Id) FROM dbo.Parish pa WHERE pa.Code LIKE N'ZZRC5E%'
                           UNION ALL SELECT CONCAT(N'i:school=', i.Id) FROM Parish.Institution i WHERE i.Email = N'school$suffix';")) {
        if ($line -match '^(.+)=(\d+)$') { $ids[$Matches[1]] = [int]$Matches[2] }
    }
    $pm = $ids['p:ZR5M']; $pw = $ids['p:ZR5W']; $px = $ids['p:ZR5X']; $mBrother = $ids['m:brother']; $mSister = $ids['m:sister']
    $parish1 = $ids['pa:ZZRC5E1']; $parish2 = $ids['pa:ZZRC5E2']; $parishOther = $ids['pa:ZZRC5E3']; $school = $ids['i:school']

    $tokenA = (Call 'POST' 'Authentication/SignIn' @{ email = "admina$suffix"; password = $password }).Json.resultData.token
    $tokenB = (Call 'POST' 'Authentication/SignIn' @{ email = "adminb$suffix"; password = $password }).Json.resultData.token
    $pAdmin = (Call 'POST' 'Authentication/SignIn' @{ email = "padmin$suffix"; password = $password } $null $parishBase).Json.resultData.token
    $pViewer = (Call 'POST' 'Authentication/SignIn' @{ email = "pviewer$suffix"; password = $password } $null $parishBase).Json.resultData.token
    $pOutsider = (Call 'POST' 'Authentication/SignIn' @{ email = "poutsider$suffix"; password = $password } $null $parishBase).Json.resultData.token
    $pAdmin2 = (Call 'POST' 'Authentication/SignIn' @{ email = "padmin2$suffix"; password = $password } $null $parishBase).Json.resultData.token
    Check 'T0' 'The two diocese administrators and the four parish users sign in' ([bool]$tokenA -and [bool]$tokenB -and [bool]$pAdmin -and [bool]$pViewer -and [bool]$pOutsider -and [bool]$pAdmin2) ''

    # --- T1 works (Diocese) ---
    $opt = Call 'GET' 'MenCongregationWork/GetWorkOptions' $null $tokenA
    Check 'T1a' 'Work options: the 11 work types' ($opt.Status -eq 200 -and @($opt.Json.resultData.workTypes).Count -eq 11) "types=$(@($opt.Json.resultData.workTypes).Count)"
    $w1 = Call 'POST' 'MenCongregationWork/SaveWork' @{ presenceId = $pm; name = 'Zzrc5e High School'; workTypeId = 2; parishInstitutionId = $school; startedOn = '2001-09-01'; city = 'One Town'; website = 'https://school.example.org'; isActive = $true } $tokenA
    $workMen = [int]$w1.Json.resultData
    $dup = Call 'POST' 'MenCongregationWork/SaveWork' @{ presenceId = $pm; name = 'Zzrc5e High School'; workTypeId = 1; isActive = $true } $tokenA
    Check 'T1b' 'Save Work 201 "Saved Successfully."; the same name again 409' ($w1.Status -eq 201 -and $w1.Json.statusMessage -eq 'Saved Successfully.' -and $workMen -gt 0 -and $dup.Status -eq 409 -and $dup.Json.statusMessage -eq 'A Work With This Name Already Exists In This Congregation.') "save=$($w1.Status) dup=$($dup.Status)"
    $wOther = Call 'POST' 'MenCongregationWork/SaveWork' @{ presenceId = $pm; name = 'Zzrc5e Elsewhere'; workTypeId = 1; parishId = $parishOther; isActive = $true } $tokenA
    $wNoName = Call 'POST' 'MenCongregationWork/SaveWork' @{ presenceId = $pm; name = ''; workTypeId = 1; isActive = $true } $tokenA
    $wBadSite = Call 'POST' 'MenCongregationWork/SaveWork' @{ presenceId = $pm; name = 'Zzrc5e Bad'; workTypeId = 1; website = 'school.example.org'; isActive = $true } $tokenA
    Check 'T1c' 'A parish of another diocese 422; no name 400; a website without http 400' ($wOther.Status -eq 422 -and $wOther.Json.statusMessage -eq 'The Selected Parish Or Parish Institution Is Not Valid For This Diocese.' -and $wNoName.Status -eq 400 -and $wBadSite.Status -eq 400) "other=$($wOther.Status) name=$($wNoName.Status) site=$($wBadSite.Status)"
    $list = Call 'GET' "MenCongregationWork/GetWorks?presenceId=$pm" $null $tokenA
    $row = @($list.Json.resultData.items)[0]
    $one = Call 'GET' "MenCongregationWork/GetWork?id=$workMen" $null $tokenA
    Check 'T1d' 'Works list: the school located in Parish One (set from the institution), and the detail' ($list.Status -eq 200 -and $list.Json.resultData.totalCount -eq 1 -and $row.parishName -eq 'Zzrc5e Parish One' -and $row.parishInstitutionName -eq 'Zzrc5e School' -and $row.workTypeName -eq 'High School' -and $one.Json.resultData.website -eq 'https://school.example.org') "total=$($list.Json.resultData.totalCount) parish=$($row.parishName)"
    $up = Call 'PUT' 'MenCongregationWork/UpdateWork' @{ id = $workMen; name = 'Zzrc5e High School'; workTypeId = 2; parishInstitutionId = $school; startedOn = '2001-09-01'; city = 'One Town'; phone = '5550101'; isActive = $true } $tokenA
    $wrongType = Call 'GET' "WomenCongregationWork/GetWork?id=$workMen" $null $tokenA
    Check 'T1e' 'Update Work 200 "Updated Successfully."; the work from the Women menu 404' ($up.Status -eq 200 -and $up.Json.statusMessage -eq 'Updated Successfully.' -and $wrongType.Status -eq 404) "update=$($up.Status) women=$($wrongType.Status)"
    $w2 = Call 'POST' 'WomenCongregationWork/SaveWork' @{ presenceId = $pw; name = 'Zzrc5e Clinic'; workTypeId = 5; parishId = $parish2; isActive = $true } $tokenA
    $workWomen = [int]$w2.Json.resultData
    $w3 = Call 'POST' 'WomenCongregationWork/SaveWork' @{ presenceId = $px; name = 'Zzrc5e Retreat'; workTypeId = 6; isActive = $true } $tokenA
    $workOnly = [int]$w3.Json.resultData
    Check 'T1f' 'Women menu: two works saved (201)' ($w2.Status -eq 201 -and $w3.Status -eq 201) "clinic=$($w2.Status) retreat=$($w3.Status)"

    # --- T2 kind 2 assignments (open item 15) ---
    $t2 = Call 'GET' "MenCongregationAssignment/GetTargetOptions?presenceId=$pm&assignmentKind=2&search=Zzrc5e" $null $tokenA
    $names = @($t2.Json.resultData.targets | ForEach-Object { $_.name })
    Check 'T2a' 'Target options of kind 2: the works of every congregation of the diocese (both menus), the 12 Ministry roles' ($t2.Status -eq 200 -and $names -contains 'Zzrc5e High School' -and $names -contains 'Zzrc5e Clinic' -and @($t2.Json.resultData.roles).Count -eq 12) "targets=$($names -join ', ')"
    $a1 = Call 'POST' 'MenCongregationAssignment/SaveAssignment' @{ memberId = $mBrother; assignmentKind = 2; workId = $workMen; roleId = 11; startDate = $start; isTemporary = $false } $tokenA
    $a2 = Call 'POST' 'WomenCongregationAssignment/SaveAssignment' @{ memberId = $mSister; assignmentKind = 2; workId = $workWomen; roleId = 14; startDate = $start; isTemporary = $false } $tokenA
    $a3 = Call 'POST' 'MenCongregationAssignment/SaveAssignment' @{ memberId = $mBrother; assignmentKind = 4; parishId = $parish1; roleId = 9; startDate = $start; isTemporary = $false } $tokenA
    Check 'T2b' 'Kind 2 is accepted (201) on both menus; a parish ministry is added for the Parish view' ($a1.Status -eq 201 -and $a2.Status -eq 201 -and $a3.Status -eq 201) "men=$($a1.Status) women=$($a2.Status) ministry=$($a3.Status)"
    $bad = Call 'POST' 'MenCongregationAssignment/SaveAssignment' @{ memberId = $mBrother; assignmentKind = 2; workId = 2147483000; roleId = 12; startDate = $start; isTemporary = $false } $tokenA
    Check 'T2c' 'Kind 2 to an unknown work 422 "The Selected Place Is Not Valid For This Congregation."' ($bad.Status -eq 422 -and $bad.Json.statusMessage -eq 'The Selected Place Is Not Valid For This Congregation.') "status=$($bad.Status)"
    $asg = Call 'GET' "MenCongregationAssignment/GetAssignments?memberId=$mBrother&assignmentKind=2" $null $tokenA
    $arow = @($asg.Json.resultData.items)[0]
    $head = @((Call 'GET' "MenCongregationWork/GetWorks?presenceId=$pm" $null $tokenA).Json.resultData.items)[0].headName
    Check 'T2d' 'The assignment shows the work name and its congregation; the work shows its head (the Principal)' ($arow.targetName -eq 'Zzrc5e High School' -and $arow.targetDetail -eq 'ZR5M' -and $head -eq 'Zzadam Zzrc5e Brother') "target=$($arow.targetName) detail=$($arow.targetDetail) head=$head"
    $delBusy = Call 'DELETE' "MenCongregationWork/DeleteWork?id=$workMen" $null $tokenA
    Check 'T2e' 'Delete a work with a current assignment 409 "This Work Has Current Assignments And Cannot Be Deleted."' ($delBusy.Status -eq 409 -and $delBusy.Json.statusMessage -eq 'This Work Has Current Assignments And Cannot Be Deleted.') "status=$($delBusy.Status)"

    # --- T3 presence ---
    $prof = Call 'GET' "MenCongregation/GetCongregation?id=$pm" $null $tokenA
    $delPresence = Call 'DELETE' "WomenCongregation/DeleteCongregation?id=$px" $null $tokenA
    Check 'T3a' 'The profile counts 1 work; a presence with only a work cannot be deleted (409, the works text)' ($prof.Json.resultData.workCount -eq 1 -and $delPresence.Status -eq 409 -and $delPresence.Json.statusMessage -eq 'This Congregation Has Houses, Members, Parishes, Documents Or Works And Cannot Be Deleted.') "works=$($prof.Json.resultData.workCount) delete=$($delPresence.Status)"
    $delWork = Call 'DELETE' "WomenCongregationWork/DeleteWork?id=$workOnly" $null $tokenA
    $delPresence2 = Call 'DELETE' "WomenCongregation/DeleteCongregation?id=$px" $null $tokenA
    Check 'T3b' 'After the work is deleted (200 "Deleted Successfully.") the presence delete succeeds' ($delWork.Status -eq 200 -and $delWork.Json.statusMessage -eq 'Deleted Successfully.' -and $delPresence2.Status -eq 200) "work=$($delWork.Status) presence=$($delPresence2.Status)"

    # --- T4 Parish view (RC12) ---
    $link = Call 'POST' 'WomenCongregationParish/SaveParish' @{ presenceId = $pw; parishId = $parish1; linkKind = 1; startedOn = $start } $tokenA
    $c1 = PCall 'ParishCongregation/GetCongregations' $pAdmin
    $items = @($c1.Json.resultData.items)
    $men = $items | Where-Object { $_.abbreviation -eq 'ZR5M' }
    $women = $items | Where-Object { $_.abbreviation -eq 'ZR5W' }
    Check 'T4a' 'Parish One: Men One (works 1, serving 2) and Women One (Serves In) related; nothing else' ($link.Status -eq 201 -and $c1.Status -eq 200 -and $c1.Json.resultData.totalCount -eq 2 -and $men.workCount -eq 1 -and $men.servingCount -eq 2 -and $null -eq $men.linkKind -and $women.linkKind -eq 1) "link=$($link.Status) total=$($c1.Json.resultData.totalCount) menServing=$($men.servingCount) womenLink=$($women.linkKind)"
    $c2 = PCall 'ParishCongregation/GetCongregations?congregationType=2' $pAdmin
    $c3 = PCall 'ParishCongregation/GetCongregations?congregationType=3' $pAdmin
    Check 'T4b' 'Type filter Women: 1 row; an unknown type 400' ($c2.Json.resultData.totalCount -eq 1 -and $c3.Status -eq 400) "women=$($c2.Json.resultData.totalCount) bad=$($c3.Status)"
    $s1 = PCall 'ParishCongregation/GetReligiousServing?sortBy=place' $pAdmin
    $places = @($s1.Json.resultData.items | ForEach-Object { $_.placeName })
    Check 'T4c' 'Religious serving in Parish One: the brother at the parish and at the school work (the sister''s clinic is in Parish Two)' ($s1.Status -eq 200 -and $s1.Json.resultData.totalCount -eq 2 -and $places -contains 'Zzrc5e Parish One' -and $places -contains 'Zzrc5e High School') "places=$($places -join ', ')"
    $v1 = PCall "ParishCongregation/GetCongregation?id=$pm" $pAdmin
    $v2 = PCall "ParishCongregation/GetCongregation?id=$pw" $pAdmin2
    $v3 = PCall "ParishCongregation/GetCongregation?id=$pm" $pAdmin2
    Check 'T4d' 'View: Men One from Parish One with its work; Women One from Parish Two (its clinic); Men One from Parish Two 404' ($v1.Status -eq 200 -and $v1.Json.resultData.profile.abbreviation -eq 'ZR5M' -and @($v1.Json.resultData.works).Count -eq 1 -and $v2.Status -eq 200 -and @($v2.Json.resultData.works).Count -eq 1 -and $v3.Status -eq 404) "v1=$($v1.Status) v2=$($v2.Status) v3=$($v3.Status)"
    $s2 = PCall 'ParishCongregation/GetReligiousServing' $pAdmin2
    Check 'T4e' 'Parish Two serving: the sister at the clinic (Nurse)' ($s2.Json.resultData.totalCount -eq 1 -and @($s2.Json.resultData.items)[0].roleName -eq 'Nurse' -and @($s2.Json.resultData.items)[0].assignmentKind -eq 2) "total=$($s2.Json.resultData.totalCount)"

    # --- T5 security ---
    $anonP = PCall 'ParishCongregation/GetCongregations'
    $outsider = PCall 'ParishCongregation/GetCongregations' $pOutsider
    $viewer = PCall 'ParishCongregation/GetReligiousServing' $pViewer
    Check 'T5a' 'Parish: anonymous 401, a role without feature 113 403, Read Only on 113 reads 200' ($anonP.Status -eq 401 -and $outsider.Status -eq 403 -and $viewer.Status -eq 200) "anon=$($anonP.Status) outsider=$($outsider.Status) viewer=$($viewer.Status)"
    $anonD = Call 'GET' "MenCongregationWork/GetWorks?presenceId=$pm"
    $noRight = Call 'GET' "WomenCongregationWork/GetWorks?presenceId=$pw" $null $tokenB
    $readOnly = Call 'GET' "MenCongregationWork/GetWorks?presenceId=$pm" $null $tokenB
    $readOnlyWrite = Call 'POST' 'MenCongregationWork/SaveWork' @{ presenceId = $pm; name = 'Zzrc5e Nope'; workTypeId = 1; isActive = $true } $tokenB
    Check 'T5b' 'Diocese works: anonymous 401; no right on 72 403; Read Only on 71 reads (200, nothing of diocese A) and cannot write (403)' ($anonD.Status -eq 401 -and $noRight.Status -eq 403 -and $readOnly.Status -eq 200 -and $readOnly.Json.resultData.totalCount -eq 0 -and $readOnlyWrite.Status -eq 403) "anon=$($anonD.Status) noRight=$($noRight.Status) read=$($readOnly.Status) write=$($readOnlyWrite.Status)"
}
finally {
    Sql $cleanup | Out-Null
    $left = (Sql "SELECT (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'$tag%') + (SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'$tag%') + (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email LIKE N'%$suffix') + (SELECT COUNT(1) FROM dbo.ReligiousPerson WHERE Email LIKE N'%$suffix') + (SELECT COUNT(1) FROM dbo.CongregationWork WHERE Name LIKE N'Zzrc5e%')" | Select-Object -Last 1)
    Write-Output "Rows left after cleanup: $left"
}

$failed = @($results | Where-Object { -not $_.Ok }).Count
Write-Output ''
Write-Output ('{0} cases, {1} passed, {2} failed' -f $results.Count, ($results.Count - $failed), $failed)
exit $failed
