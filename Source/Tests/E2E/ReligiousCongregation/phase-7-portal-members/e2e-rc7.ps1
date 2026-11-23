# End-to-end checks of phase RC7 (Congregation portal: managing members) against a RUNNING Diocese API and the development database. Read
# .claude/phases/ReligiousCongregation/phase-7-portal-members/TEST.md for the case list.
#
# Prerequisites: the Diocese API is running (dotnet run --project Source/Backend/src/Services/Diocese/CatholicConnect.Diocese.API, here on http://localhost:5093 through
# ASPNETCORE_URLS); scripts 460 to 478, 300 to 307, 330 to 336, 350 to 355 and 390 to 403 are applied. No account or password of the system is needed: the script creates two
# fictional dioceses, a temporary diocese staff account (for the wrong-scheme check), two fictional congregations, their presences, houses, a parish with an institution, a member,
# a Provincial and a Local Superior (through dbo.usp_CongregationUser_Manage, random passwords made here), and removes every row and account it made at the end, whatever the
# result. Secrets are never written in this file: the database comes from the environment of the shell that runs it.
#   $env:SQLCMDSERVER, $env:SQLCMDDBNAME, and for a SQL login $env:SQLCMDUSER, $env:SQLCMDPASSWORD
# Optional: $env:DIOCESE_API_BASE (default http://localhost:5093/api/v1)
# Result: one line per case (PASS / FAIL) and a count; the exit code is the number of failures.
# RC10 (2026-11-23): the portal calls go to the Congregation API (its own service, http://localhost:5087, gateway /congregation; controllers renamed: CongregationAuthentication ->
# Authentication, Portal{X} -> {X}); the staff calls stay on the Diocese API. Optional: $env:CONGREGATION_API_BASE (default http://localhost:5087/api/v1).

$ErrorActionPreference = 'Stop'
$diocese = if ($env:DIOCESE_API_BASE) { $env:DIOCESE_API_BASE } else { 'http://localhost:5093/api/v1' }
$congregation = if ($env:CONGREGATION_API_BASE) { $env:CONGREGATION_API_BASE } else { 'http://localhost:5087/api/v1' }
$results = New-Object System.Collections.Generic.List[object]

function D([string]$Method, [string]$Path, $Body = $null, [string]$Token = $null) {
    $headers = @{}
    if ($Token) { $headers['Authorization'] = "Bearer $Token" }
    $args2 = @{ Uri = "$diocese/$Path"; Method = $Method; Headers = $headers; UseBasicParsing = $true; ContentType = 'application/json' }
    if ($null -ne $Body) { $args2['Body'] = ($Body | ConvertTo-Json -Compress -Depth 5) }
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

function P([string]$Method, [string]$Path, $Body = $null, [string]$Token = $null) {
    $headers = @{}
    if ($Token) { $headers['Authorization'] = "Bearer $Token" }
    $args2 = @{ Uri = "$congregation/$Path"; Method = $Method; Headers = $headers; UseBasicParsing = $true; ContentType = 'application/json' }
    if ($null -ne $Body) { $args2['Body'] = ($Body | ConvertTo-Json -Compress -Depth 5) }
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

function Check([string]$Id, [string]$Case, [bool]$Ok, [string]$Detail = '') {
    $results.Add([pscustomobject]@{ Id = $Id; Case = $Case; Ok = $Ok; Detail = $Detail })
    $mark = if ($Ok) { 'PASS' } else { 'FAIL' }
    Write-Output ('{0}  {1}  {2}  {3}' -f $mark, $Id, $Case, $Detail)
}

function Sql([string]$Query) {
    & sqlcmd -C -I -b -h -1 -W -Q "SET NOCOUNT ON; $Query"
}

$suffix = '@e2e-rc7.catholicconnect.local'
$tag = 'ZZ E2E RC7'
$today = (Get-Date).ToString('yyyy-MM-dd')
$staffPassword = 'E2e#Rc7' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'a1'
$provincialPassword = 'Prov#Rc7' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'b2'
$localPassword = 'Local#Rc7' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'c3'
$scopeDioceses = "SELECT Id FROM dbo.Diocese WHERE Name LIKE N'$tag%'"
$scopeMembers = "SELECT m.Id FROM dbo.CongregationMember m INNER JOIN dbo.CongregationPresence p ON p.Id = m.PresenceId WHERE p.DioceseId IN ($scopeDioceses)"
$cleanup = "DELETE r FROM dbo.CongregationPasswordReset r INNER JOIN dbo.UserDetails u ON u.Id = r.UserId WHERE u.Email LIKE N'%$suffix';
            DELETE cu FROM dbo.CongregationUser cu INNER JOIN dbo.UserDetails u ON u.Id = cu.UserId WHERE u.Email LIKE N'%$suffix';
            DELETE FROM dbo.CongregationMemberTransfer WHERE MemberId IN ($scopeMembers);
            DELETE FROM dbo.CongregationAbsence WHERE MemberId IN ($scopeMembers);
            DELETE FROM dbo.CongregationAssignment WHERE MemberId IN ($scopeMembers);
            DELETE f FROM dbo.ReligiousPersonFormation f INNER JOIN dbo.ReligiousPerson rp ON rp.Id = f.PersonId WHERE rp.Email LIKE N'%$suffix';
            DELETE FROM dbo.CongregationMember WHERE Id IN ($scopeMembers);
            DELETE FROM dbo.ReligiousPerson WHERE Email LIKE N'%$suffix';
            DELETE w FROM dbo.CongregationWork w INNER JOIN dbo.CongregationPresence p ON p.Id = w.PresenceId WHERE p.DioceseId IN ($scopeDioceses);
            DELETE l FROM dbo.CongregationParish l INNER JOIN dbo.CongregationPresence p ON p.Id = l.PresenceId WHERE p.DioceseId IN ($scopeDioceses);
            DELETE h FROM dbo.CongregationHouse h INNER JOIN dbo.CongregationPresence p ON p.Id = h.PresenceId WHERE p.DioceseId IN ($scopeDioceses);
            DELETE FROM dbo.CongregationPresence WHERE DioceseId IN ($scopeDioceses);
            DELETE v FROM dbo.CongregationProvince v INNER JOIN dbo.Congregation c ON c.Id = v.CongregationId WHERE c.Name LIKE N'$tag%';
            DELETE FROM dbo.Congregation WHERE Name LIKE N'$tag%';
            DELETE i FROM Parish.Institution i INNER JOIN dbo.Parish pa ON pa.Id = i.ParishId WHERE pa.DioceseId IN ($scopeDioceses);
            DELETE FROM dbo.Parish WHERE DioceseId IN ($scopeDioceses);
            DELETE FROM dbo.UserDetails WHERE Email LIKE N'%$suffix';
            DELETE FROM dbo.Diocese WHERE Name LIKE N'$tag%';"

try {
    Sql $cleanup | Out-Null
    Sql "DECLARE @country int = (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 ORDER BY Id), @desig int = (SELECT TOP (1) Id FROM dbo.Designation ORDER BY Id);
         INSERT INTO dbo.Diocese (Name, CountryId) VALUES (N'$tag A', @country), (N'$tag B', @country);
         DECLARE @a int = (SELECT Id FROM dbo.Diocese WHERE Name = N'$tag A'), @b int = (SELECT Id FROM dbo.Diocese WHERE Name = N'$tag B');
         DECLARE @pw varbinary(512);
         EXEC dbo.usp_Password_Encrypt @Password = N'$staffPassword', @PasswordEncrypted = @pw OUTPUT;
         INSERT INTO dbo.UserDetails (Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, DioceseId, HasDiocesePortalAccess) VALUES (N'staff$suffix', @pw, N'Staff', N'A', 1, @a, 1);
         INSERT INTO dbo.Congregation (CongregationType, Name, Abbreviation, CanonicalRight, InstituteForm, IsActive, CreatedBy) VALUES (1, N'$tag Men', N'ZR7M', 1, 1, 1, 1), (2, N'$tag Women', N'ZR7W', 1, 1, 1, 1);
         DECLARE @c int = (SELECT Id FROM dbo.Congregation WHERE Name = N'$tag Men'), @x int = (SELECT Id FROM dbo.Congregation WHERE Name = N'$tag Women');
         INSERT INTO dbo.CongregationProvince (CongregationId, Name) VALUES (@c, N'Zz Province East');
         DECLARE @east int = (SELECT Id FROM dbo.CongregationProvince WHERE CongregationId = @c);
         INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, ProvinceId, Status, CreatedBy) VALUES (@a, @c, @east, 1, 1), (@b, @c, @east, 1, 1), (@a, @x, NULL, 1, 1);
         DECLARE @pa int = (SELECT Id FROM dbo.CongregationPresence WHERE DioceseId = @a AND CongregationId = @c), @px int = (SELECT Id FROM dbo.CongregationPresence WHERE CongregationId = @x);
         INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId, City, CreatedBy) VALUES (@pa, N'Zz House East', 2, N'East Town', 1), (@px, N'Zz House Women', 1, N'Women Town', 1);
         INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
         VALUES (@a, N'ZZRC7E1', N'Zzrc7e Parish', N'Patron', '2000-01-01', '2000-01-01', N'Line', N'Parish Town', N'00001', @country, N'0000000000');
         INSERT INTO Parish.Institution (ParishId, Code, Name, IsManagedByParish, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email)
         SELECT Id, N'ZZRC7E1I', N'Zzrc7e School', 1, '2000-01-01', '2000-01-01', N'Line', N'Town', N'00001', @country, N'0000000000', N'school$suffix' FROM dbo.Parish WHERE Code = N'ZZRC7E1' AND DioceseId = @a;
         INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId) VALUES
         (8, @a, N'Zzadam', N'Zzrc7e Brother', '1980-01-01', @desig, N'0000000000', N'brother$suffix', N'Line', N'Town', N'00001', @country),
         (9, @a, N'Zzanna', N'Zzrc7e Sister', '1981-01-01', @desig, N'0000000000', N'sister$suffix', N'Line', N'Town', N'00001', @country);
         INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, PerpetualProfessionDate) SELECT @pa, Id, '2005-01-01' FROM dbo.ReligiousPerson WHERE Email = N'brother$suffix';
         INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, PerpetualProfessionDate) SELECT @px, Id, '2005-01-01' FROM dbo.ReligiousPerson WHERE Email = N'sister$suffix';
         INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, HouseId, RoleId, StartDate)
         SELECT m.Id, 1, (SELECT Id FROM dbo.CongregationHouse WHERE PresenceId = @pa), 7, '2020-01-01' FROM dbo.CongregationMember m WHERE m.PresenceId = @pa;
         DECLARE @r TABLE (Result int); DECLARE @he int = (SELECT Id FROM dbo.CongregationHouse WHERE PresenceId = @pa);
         INSERT INTO @r EXEC dbo.usp_CongregationUser_Manage @ActionId = 1, @CongregationId = @c, @PortalRole = 1, @ProvinceId = @east, @FirstName = N'Zzprov', @LastName = N'Rc7', @Email = N'provincial$suffix', @Password = N'$provincialPassword', @CreatedBy = 1;
         INSERT INTO @r EXEC dbo.usp_CongregationUser_Manage @ActionId = 1, @CongregationId = @c, @ScopeProvinceId = @east, @PortalRole = 2, @HouseId = @he, @FirstName = N'Zzlocal', @LastName = N'Rc7', @Email = N'local$suffix', @Password = N'$localPassword', @TokenHash = '$(('0' * 64))', @ExpiryMinutes = 10080, @CreatedBy = 1;" | Out-Null

    $ids = Sql "SELECT CONCAT((SELECT p.Id FROM dbo.CongregationPresence p INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId INNER JOIN dbo.Congregation c ON c.Id = p.CongregationId WHERE d.Name = N'$tag A' AND c.Name = N'$tag Men'), '|',
                (SELECT p.Id FROM dbo.CongregationPresence p INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId INNER JOIN dbo.Congregation c ON c.Id = p.CongregationId WHERE d.Name = N'$tag B' AND c.Name = N'$tag Men'), '|',
                (SELECT p.Id FROM dbo.CongregationPresence p INNER JOIN dbo.Congregation c ON c.Id = p.CongregationId WHERE c.Name = N'$tag Women'), '|',
                (SELECT h.Id FROM dbo.CongregationHouse h INNER JOIN dbo.CongregationPresence p ON p.Id = h.PresenceId INNER JOIN dbo.Congregation c ON c.Id = p.CongregationId WHERE c.Name = N'$tag Men'), '|',
                (SELECT m.Id FROM dbo.CongregationMember m INNER JOIN dbo.ReligiousPerson rp ON rp.Id = m.ReligiousPersonId WHERE rp.Email = N'brother$suffix'), '|',
                (SELECT m.Id FROM dbo.CongregationMember m INNER JOIN dbo.ReligiousPerson rp ON rp.Id = m.ReligiousPersonId WHERE rp.Email = N'sister$suffix'), '|',
                (SELECT pa.Id FROM dbo.Parish pa WHERE pa.Code = N'ZZRC7E1' AND pa.DioceseId IN ($scopeDioceses)), '|',
                (SELECT i.Id FROM Parish.Institution i WHERE i.Code = N'ZZRC7E1I'), '|',
                (SELECT Id FROM dbo.Diocese WHERE Name = N'$tag B'));" | Select-Object -First 1
    $presenceA, $presenceB, $presenceX, $houseEast, $brother, $sister, $parish, $institution, $dioceseB = ("$ids".Trim() -split '\|') | ForEach-Object { [int]$_ }

    $staffToken = (D 'POST' 'Authentication/SignIn' @{ email = "staff$suffix"; password = $staffPassword }).Json.resultData.token
    $pt = (P 'POST' 'Authentication/SignIn' @{ email = "provincial$suffix"; password = $provincialPassword }).Json.resultData.token
    $lt = (P 'POST' 'Authentication/SignIn' @{ email = "local$suffix"; password = $localPassword }).Json.resultData.token
    Check 'T0' 'Setup: staff, Provincial and Local Superior tokens issued' ([bool]$staffToken -and [bool]$pt -and [bool]$lt)

    # ----- security
    $r = P 'GET' 'Member/GetMembers?pageNumber=1&pageSize=10' $null $staffToken
    Check 'S1' 'A staff token is refused by PortalMember (401)' ($r.Status -eq 401) "status=$($r.Status)"
    $r = P 'GET' 'Assignment/GetAssignments?pageNumber=1&pageSize=10'
    Check 'S2' 'Anonymous is refused by PortalAssignment (401)' ($r.Status -eq 401) "status=$($r.Status)"
    $r = P 'GET' "Member/GetMember?id=$sister" $null $pt
    Check 'S3' 'A member of another congregation is not found (404)' ($r.Status -eq 404) "status=$($r.Status)"
    $r = P 'GET' "House/GetHouse?id=$(Sql "SELECT Id FROM dbo.CongregationHouse WHERE Name = N'Zz House Women' AND PresenceId = $presenceX;" | Select-Object -First 1)" $null $pt
    Check 'S4' 'A house of another congregation is not found (404)' ($r.Status -eq 404) "status=$($r.Status)"

    # ----- Provincial: houses
    $r = P 'GET' 'House/GetHouses?pageNumber=1&pageSize=10&sortBy=diocese' $null $pt
    Check 'P1' 'Provincial: GetHouses lists House East with its diocese and resident count' ($r.Status -eq 200 -and $r.Json.resultData.totalCount -eq 1 -and $r.Json.resultData.items[0].dioceseName -eq "$tag A" -and $r.Json.resultData.items[0].residentCount -eq 1) "total=$($r.Json.resultData.totalCount)"
    $h = P 'POST' 'House/SaveHouse' @{ presenceId = $presenceB; name = 'Zz House New'; houseTypeId = 2; city = 'New Town'; isActive = $true } $pt
    $newHouse = [int]$h.Json.resultData
    Check 'P2' 'Provincial: SaveHouse in diocese B answers 201 "Saved Successfully."' ($h.Status -eq 201 -and $h.Json.statusMessage -eq 'Saved Successfully.' -and $newHouse -gt 0) "status=$($h.Status)"
    $r = P 'PUT' 'House/UpdateHouse' @{ id = $newHouse; name = 'Zz House New B'; houseTypeId = 2; city = 'New Town'; isActive = $true } $pt
    $g = P 'GET' "House/GetHouse?id=$newHouse" $null $pt
    Check 'P3' 'Provincial: UpdateHouse 200, GetHouse shows the new name' ($r.Status -eq 200 -and $g.Status -eq 200 -and $g.Json.resultData.name -eq 'Zz House New B') "update=$($r.Status) get=$($g.Status)"

    # ----- Provincial: members
    $m = P 'POST' 'Member/SaveMember' @{ presenceId = $presenceA; memberKind = 2; firstName = 'Zznew'; lastName = 'Zzrc7e New'; dateOfBirth = '1990-05-05'; email = "new$suffix"; mobile = '5550001111'; city = 'Member Town'; entryDate = '2010-01-01'; memberStatus = 1 } $pt
    $newMember = [int]$m.Json.resultData
    Check 'P4' 'Provincial: SaveMember creates the person and the membership (201)' ($m.Status -eq 201 -and $newMember -gt 0) "status=$($m.Status) $($m.Json.statusMessage)"
    $row = Sql "SELECT CONCAT(rp.RoleId, '|', d.Name) FROM dbo.CongregationMember m INNER JOIN dbo.ReligiousPerson rp ON rp.Id = m.ReligiousPersonId INNER JOIN dbo.Diocese d ON d.Id = rp.DioceseId WHERE m.Id = $newMember;" | Select-Object -First 1
    Check 'P4b' 'The new person is a religious man (role 8) of diocese A' ("$row".Trim() -eq "8|$tag A") "row=$row"
    $dup = P 'POST' 'Member/SaveMember' @{ presenceId = $presenceA; memberKind = 2; firstName = 'Zzdup'; lastName = 'Zzrc7e Dup'; dateOfBirth = '1990-05-05'; email = "new$suffix"; memberStatus = 1 } $pt
    Check 'P5' 'Provincial: an e-mail of another religious person answers 409' ($dup.Status -eq 409 -and $dup.Json.statusMessage -eq 'This Email Is Already Used By Another Religious Person.') "status=$($dup.Status)"
    $kind = P 'POST' 'Member/SaveMember' @{ presenceId = $presenceA; memberKind = 4; firstName = 'Zzk'; lastName = 'Zzrc7e Kind'; dateOfBirth = '1990-05-05'; email = "kind$suffix"; memberStatus = 1 } $pt
    Check 'P5b' 'Provincial: a Sister on a men''s congregation answers 422' ($kind.Status -eq 422) "status=$($kind.Status)"
    $g = P 'GET' "Member/GetMember?id=$newMember" $null $pt
    Check 'P6' 'Provincial: GetMember answers the person fields, diocese A, kind Brother' ($g.Status -eq 200 -and $g.Json.resultData.email -eq "new$suffix" -and $g.Json.resultData.city -eq 'Member Town' -and $g.Json.resultData.dioceseName -eq "$tag A" -and $g.Json.resultData.memberKind -eq 2 -and $g.Json.resultData.congregationName -eq "$tag Men") "status=$($g.Status)"
    $l = P 'GET' "Member/GetMembers?pageNumber=1&pageSize=10&presenceId=$presenceA" $null $pt
    Check 'P7' 'Provincial: GetMembers of diocese A lists two members' ($l.Status -eq 200 -and $l.Json.resultData.totalCount -eq 2) "total=$($l.Json.resultData.totalCount)"
    $u = P 'PUT' 'Member/UpdateMember' @{ id = $newMember; memberKind = 3; firstName = 'Zznew'; lastName = 'Zzrc7e New'; dateOfBirth = '1990-05-05'; email = "new$suffix"; city = 'Seminary Town'; memberStatus = 2 } $pt
    $g = P 'GET' "Member/GetMember?id=$newMember" $null $pt
    Check 'P8' 'Provincial: UpdateMember to Seminarian, In Formation (200)' ($u.Status -eq 200 -and $g.Json.resultData.memberKind -eq 3 -and $g.Json.resultData.memberStatus -eq 2 -and $g.Json.resultData.city -eq 'Seminary Town') "status=$($u.Status)"

    # ----- formation
    $stages = P 'GET' 'Formation/GetFormationStageOptions' $null $pt
    $stage = [int]$stages.Json.resultData[0].id
    $f = P 'POST' 'Formation/SaveMemberFormation' @{ memberId = $newMember; id = $null; formationStageId = $stage; institution = 'Zz Seminary'; headOfInstitution = 'Rector'; dateFrom = '2010-01-01'; dateTo = '2011-01-01' } $pt
    $row = [int]$f.Json.resultData
    $h2 = P 'GET' "Formation/GetMemberFormation?id=$newMember" $null $pt
    Check 'P9' 'Provincial: SaveMemberFormation 201; GetMemberFormation shows the row' ($f.Status -eq 201 -and @($h2.Json.resultData.stages).Count -eq 1 -and $h2.Json.resultData.stages[0].institution -eq 'Zz Seminary') "save=$($f.Status)"
    $fl = P 'GET' 'Formation/GetFormation?pageNumber=1&pageSize=10' $null $pt
    Check 'P10' 'Provincial: GetFormation lists the member in formation with the diocese' ($fl.Status -eq 200 -and @($fl.Json.resultData.items | Where-Object { $_.id -eq $newMember -and $_.dioceseName -eq "$tag A" }).Count -eq 1) "total=$($fl.Json.resultData.totalCount)"
    $fd = P 'DELETE' "Formation/DeleteMemberFormation?id=$row" $null $pt
    Check 'P11' 'Provincial: DeleteMemberFormation 200' ($fd.Status -eq 200) "status=$($fd.Status)"

    # ----- assignments and approval (RC19)
    $o = P 'GET' "Assignment/GetTargetOptions?presenceId=$presenceA&assignmentKind=3&search=Zzrc7e" $null $pt
    Check 'P12' 'Provincial: GetTargetOptions kind 3 offers the parish institution of diocese A' ($o.Status -eq 200 -and @($o.Json.resultData.targets | Where-Object { $_.id -eq $institution }).Count -eq 1) "status=$($o.Status)"
    $roleId = [int]$o.Json.resultData.roles[0].id
    $a3 = P 'POST' 'Assignment/SaveAssignment' @{ memberId = $newMember; assignmentKind = 3; parishInstitutionId = $institution; roleId = $roleId; isTemporary = $false; startDate = '2021-09-01' } $pt
    Check 'P13' 'Provincial: an assignment to a parish institution answers 201 "Saved Successfully. The Diocese Will Review It."' ($a3.Status -eq 201 -and $a3.Json.statusMessage -eq 'Saved Successfully. The Diocese Will Review It.') "status=$($a3.Status) $($a3.Json.statusMessage)"
    $pending = P 'GET' 'Assignment/GetAssignments?pageNumber=1&pageSize=10&approvalStatus=1' $null $pt
    Check 'P14' 'Provincial: GetAssignments approvalStatus=1 lists it as Pending' ($pending.Status -eq 200 -and $pending.Json.resultData.totalCount -eq 1 -and $pending.Json.resultData.items[0].approvalStatus -eq 1 -and $pending.Json.resultData.items[0].dioceseName -eq "$tag A") "total=$($pending.Json.resultData.totalCount)"
    $col = Sql "SELECT ApprovalStatus FROM dbo.CongregationAssignment WHERE MemberId = $newMember AND AssignmentKind = 3;" | Select-Object -First 1
    Check 'P14b' 'The row carries ApprovalStatus 1 in dbo.CongregationAssignment' ("$col".Trim() -eq '1') "col=$col"
    $a1 = P 'POST' 'Assignment/SaveAssignment' @{ memberId = $newMember; assignmentKind = 1; houseId = $houseEast; roleId = 7; isTemporary = $false; startDate = '2021-09-01' } $pt
    Check 'P15' 'Provincial: a residence answers 201 "Saved Successfully." (no approval)' ($a1.Status -eq 201 -and $a1.Json.statusMessage -eq 'Saved Successfully.') "status=$($a1.Status) $($a1.Json.statusMessage)"

    # ----- parish proposal (RC19)
    $pp = P 'POST' 'Parish/ProposeParish' @{ presenceId = $presenceA; parishId = $parish; linkKind = 1; startedOn = '2022-01-01'; notes = 'Zz proposal' } $pt
    $pl = P 'GET' 'Parish/GetParishes?pageNumber=1&pageSize=10' $null $pt
    Check 'P16' 'Provincial: ProposeParish 201 "Proposed Successfully. ..." and GetParishes shows it Pending' ($pp.Status -eq 201 -and $pp.Json.statusMessage -eq 'Proposed Successfully. The Diocese Will Review It.' -and $pl.Json.resultData.items[0].approvalStatus -eq 1) "status=$($pp.Status)"
    $pp2 = P 'POST' 'Parish/ProposeParish' @{ presenceId = $presenceA; parishId = $parish; linkKind = 1; startedOn = '2022-01-01' } $pt
    Check 'P17' 'Provincial: the same parish again answers 409' ($pp2.Status -eq 409) "status=$($pp2.Status)"

    # ----- absences and works
    $ab = P 'POST' 'Absence/SaveAbsence' @{ memberId = $newMember; absencePurposeId = 1; countryId = (Sql "SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 ORDER BY Id;" | Select-Object -First 1).Trim(); city = 'Rome'; startDate = '2022-02-01'; expectedReturnDate = '2022-03-01' } $pt
    $rr = P 'PUT' 'Absence/RecordReturn' @{ id = [int]$ab.Json.resultData; returnDate = '2022-02-20' } $pt
    Check 'P18' 'Provincial: SaveAbsence 201, RecordReturn 200 "Return Recorded Successfully."' ($ab.Status -eq 201 -and $rr.Status -eq 200 -and $rr.Json.statusMessage -eq 'Return Recorded Successfully.') "save=$($ab.Status) return=$($rr.Status)"
    $w = P 'POST' 'Work/SaveWork' @{ presenceId = $presenceA; name = 'Zz School Work'; workTypeId = 1; isActive = $true } $pt
    $wl = P 'GET' 'Work/GetWorks?pageNumber=1&pageSize=10' $null $pt
    $wd = P 'DELETE' "Work/DeleteWork?id=$([int]$w.Json.resultData)" $null $pt
    Check 'P19' 'Provincial: SaveWork 201, GetWorks lists it with the diocese, DeleteWork 200' ($w.Status -eq 201 -and $wl.Json.resultData.items[0].dioceseName -eq "$tag A" -and $wd.Status -eq 200) "save=$($w.Status) delete=$($wd.Status)"

    # ----- transfer (RC18)
    $tx = P 'PUT' 'Member/TransferMember' @{ id = $newMember; presenceId = $presenceX; transferDate = $today } $pt
    Check 'P20' 'Provincial: a transfer to another congregation''s presence answers 422' ($tx.Status -eq 422) "status=$($tx.Status)"
    $t = P 'PUT' 'Member/TransferMember' @{ id = $newMember; presenceId = $presenceB; transferDate = $today; notes = 'Zz move' } $pt
    Check 'P21' 'Provincial: TransferMember to diocese B answers 200 "Transferred Successfully."' ($t.Status -eq 200 -and $t.Json.statusMessage -eq 'Transferred Successfully.') "status=$($t.Status) $($t.Json.statusMessage)"
    $state = Sql "SELECT CONCAT(m.PresenceId, '|', rp.DioceseId, '|', (SELECT COUNT(1) FROM dbo.CongregationAssignment a WHERE a.MemberId = m.Id AND a.EndDate IS NULL AND a.IsDeleted = 0)) FROM dbo.CongregationMember m INNER JOIN dbo.ReligiousPerson rp ON rp.Id = m.ReligiousPersonId WHERE m.Id = $newMember;" | Select-Object -First 1
    Check 'P22' 'Same person row in diocese B, membership in presence B, no open assignment left' ("$state".Trim() -eq "$presenceB|$dioceseB|0") "state=$state"
    $th = P 'GET' "Member/GetTransferHistory?memberId=$newMember" $null $pt
    Check 'P23' 'Provincial: GetTransferHistory lists A to B with the Provincial''s name' ($th.Status -eq 200 -and @($th.Json.resultData).Count -eq 1 -and $th.Json.resultData[0].fromDioceseName -eq "$tag A" -and $th.Json.resultData[0].toDioceseName -eq "$tag B" -and $th.Json.resultData[0].transferredByName -eq 'Zzprov Rc7') "count=$(@($th.Json.resultData).Count)"

    # ----- Local Superior: the own house
    $r = P 'GET' 'House/GetHouses?pageNumber=1&pageSize=10' $null $lt
    Check 'L1' 'Local Superior: GetHouses lists the own house only' ($r.Status -eq 200 -and $r.Json.resultData.totalCount -eq 1 -and $r.Json.resultData.items[0].id -eq $houseEast) "total=$($r.Json.resultData.totalCount)"
    $r = P 'POST' 'House/SaveHouse' @{ presenceId = $presenceA; name = 'Zz House Local'; houseTypeId = 2; isActive = $true } $lt
    Check 'L2' 'Local Superior: SaveHouse answers 403 "Only A Provincial May Perform This Action."' ($r.Status -eq 403 -and $r.Json.statusMessage -eq 'Only A Provincial May Perform This Action.') "status=$($r.Status)"
    $r = P 'PUT' 'House/UpdateHouse' @{ id = $houseEast; name = 'Zz House East'; houseTypeId = 2; city = 'East Town Two'; isActive = $true } $lt
    $r2 = P 'PUT' 'House/UpdateHouse' @{ id = $newHouse; name = 'Zz Steal'; houseTypeId = 2; isActive = $true } $lt
    Check 'L3' 'Local Superior: updates the own house (200), another house is not found (404)' ($r.Status -eq 200 -and $r2.Status -eq 404) "own=$($r.Status) other=$($r2.Status)"
    $r = P 'GET' 'Member/GetMembers?pageNumber=1&pageSize=10' $null $lt
    Check 'L4' 'Local Superior: GetMembers lists the current resident only' ($r.Status -eq 200 -and $r.Json.resultData.totalCount -eq 1 -and $r.Json.resultData.items[0].id -eq $brother) "total=$($r.Json.resultData.totalCount)"
    $r = P 'GET' "Member/GetMember?id=$newMember" $null $lt
    Check 'L5' 'Local Superior: a member who is not a resident is not found (404)' ($r.Status -eq 404) "status=$($r.Status)"
    $codes = @(
        (P 'POST' 'Member/SaveMember' @{ presenceId = $presenceA; memberKind = 2; firstName = 'Zzl'; lastName = 'Zzrc7e L'; dateOfBirth = '1990-01-01'; email = "l$suffix"; memberStatus = 1 } $lt).Status,
        (P 'PUT' 'Member/TransferMember' @{ id = $brother; presenceId = $presenceB; transferDate = $today } $lt).Status,
        (P 'DELETE' "Member/DeleteMember?id=$brother" $null $lt).Status,
        (P 'POST' 'Assignment/SaveAssignment' @{ memberId = $brother; assignmentKind = 6; placeName = 'Zz'; roleId = $roleId; isTemporary = $false; startDate = '2021-01-01' } $lt).Status,
        (P 'GET' 'Work/GetWorks?pageNumber=1&pageSize=10' $null $lt).Status,
        (P 'GET' 'Parish/GetParishes?pageNumber=1&pageSize=10' $null $lt).Status)
    Check 'L6' 'Local Superior: add / transfer / delete member, add assignment, works, parishes answer 403' (@($codes | Where-Object { $_ -ne 403 }).Count -eq 0) ("codes=" + ($codes -join ','))
    $r = P 'GET' "Assignment/GetAssignments?pageNumber=1&pageSize=10&memberId=$brother" $null $lt
    Check 'L7' 'Local Superior: reads the resident''s assignments (200)' ($r.Status -eq 200 -and $r.Json.resultData.totalCount -eq 1) "total=$($r.Json.resultData.totalCount)"
    $r = P 'POST' 'Absence/SaveAbsence' @{ memberId = $brother; absencePurposeId = 1; countryId = (Sql "SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 ORDER BY Id;" | Select-Object -First 1).Trim(); city = 'Lourdes'; startDate = '2023-05-01'; expectedReturnDate = '2023-05-10' } $lt
    Check 'L8' 'Local Superior: records an absence of a resident (201)' ($r.Status -eq 201) "status=$($r.Status)"
    $r = P 'POST' 'Formation/SaveMemberFormation' @{ memberId = $newMember; formationStageId = $stage; institution = 'Zz'; headOfInstitution = 'Zz'; dateFrom = '2010-01-01'; dateTo = '2011-01-01' } $lt
    Check 'L9' 'Local Superior: a formation row of a non-resident is not found (404)' ($r.Status -eq 404) "status=$($r.Status)"

    # ----- the Provincial deletes the transferred member
    $d = P 'DELETE' "Member/DeleteMember?id=$newMember" $null $pt
    Check 'P24' 'Provincial: DeleteMember 200 (unlink; the person row stays)' ($d.Status -eq 200 -and ("$(Sql "SELECT COUNT(1) FROM dbo.ReligiousPerson WHERE Email = N'new$suffix' AND IsDeleted = 0;" | Select-Object -First 1)".Trim() -eq '1')) "status=$($d.Status)"
}
finally {
    Sql $cleanup | Out-Null
    $left = Sql "SELECT CONCAT((SELECT COUNT(1) FROM dbo.UserDetails WHERE Email LIKE N'%$suffix'), '|', (SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'$tag%'), '|', (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'$tag%'), '|', (SELECT COUNT(1) FROM dbo.ReligiousPerson WHERE Email LIKE N'%$suffix'));" | Select-Object -First 1
    Write-Output "Rows left (accounts|congregations|dioceses|persons): $left"
}

$failed = @($results | Where-Object { -not $_.Ok }).Count
Write-Output ''
Write-Output ('{0} cases, {1} passed, {2} failed' -f $results.Count, ($results.Count - $failed), $failed)
exit $failed
