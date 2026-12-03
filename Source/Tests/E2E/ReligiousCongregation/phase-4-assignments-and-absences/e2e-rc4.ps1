# End-to-end checks of phase RC4 (Religious Men / Women Congregations: assignments and away / abroad, the house delete guard, the Members tab House / Away columns, the Away Now
# count, the unlink that ends open assignments) against a RUNNING Diocese API and the development database. Read
# .claude/phases/ReligiousCongregation/phase-4-assignments-and-absences/TEST.md for the case list.
#
# Prerequisites: the Diocese API is running (dotnet run --project Source/Backend/src/Services/Diocese/CatholicConnect.Diocese.API --launch-profile http); scripts 460 to
# 478 and 300 to 307 are applied. No account or password of the system is needed: the script creates two fictional dioceses, one temporary diocese administrator (role 1) in
# each (a random password made in the script, stored through dbo.usp_Password_Encrypt), their rights (diocese A: Read/Write on 71 and 72; diocese B: Read Only on 71, none on
# 72), fictional religious persons, a men's and a women's master with their presences in A, two houses, a parish with an institution and the memberships, and removes every
# row it made at the end, whatever the result.
# Secrets are never written in this file: the database comes from the environment of the shell that runs it.
#   $env:SQLCMDSERVER, $env:SQLCMDDBNAME, and for a SQL login $env:SQLCMDUSER, $env:SQLCMDPASSWORD
# Optional: $env:DIOCESE_API_BASE (default http://localhost:5083/api/v1)
# Result: one line per case (PASS / FAIL) and a count; the exit code is the number of failures.

$ErrorActionPreference = 'Stop'
$base = if ($env:DIOCESE_API_BASE) { $env:DIOCESE_API_BASE } else { 'http://localhost:5083/api/v1' }
$results = New-Object System.Collections.Generic.List[object]

function Call([string]$Method, [string]$Path, $Body = $null, [string]$Token = $null) {
    $headers = @{}
    if ($Token) { $headers['Authorization'] = "Bearer $Token" }
    $args2 = @{ Uri = "$base/$Path"; Method = $Method; Headers = $headers; UseBasicParsing = $true; ContentType = 'application/json' }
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

function Check([string]$Id, [string]$Case, [bool]$Ok, [string]$Detail = '') {
    $results.Add([pscustomobject]@{ Id = $Id; Case = $Case; Ok = $Ok; Detail = $Detail })
    $mark = if ($Ok) { 'PASS' } else { 'FAIL' }
    Write-Output ('{0}  {1}  {2}  {3}' -f $mark, $Id, $Case, $Detail)
}

function Sql([string]$Query) {
    & sqlcmd -C -I -b -h -1 -W -Q "SET NOCOUNT ON; $Query"
}

$suffix = '@e2e-rc4.catholicconnect.local'
$tag = 'ZZ E2E RC4'
$password = 'E2e#Rc4' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'a1'
$today = (Get-Date).Date
$iso = { param([datetime]$d) $d.ToString('yyyy-MM-dd') }
$cleanup = "DELETE a FROM dbo.CongregationAssignment a INNER JOIN dbo.CongregationMember m ON m.Id = a.MemberId INNER JOIN dbo.CongregationPresence p ON p.Id = m.PresenceId INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE a FROM dbo.CongregationAbsence a INNER JOIN dbo.CongregationMember m ON m.Id = a.MemberId INNER JOIN dbo.CongregationPresence p ON p.Id = m.PresenceId INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE m FROM dbo.CongregationMember m INNER JOIN dbo.CongregationPresence p ON p.Id = m.PresenceId INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE h FROM dbo.CongregationHouse h INNER JOIN dbo.CongregationPresence p ON p.Id = h.PresenceId INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE p FROM dbo.CongregationPresence p INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE FROM dbo.Congregation WHERE Name LIKE N'$tag%';
            DELETE i FROM Parish.Institution i INNER JOIN dbo.Parish pa ON pa.Id = i.ParishId INNER JOIN dbo.Diocese d ON d.Id = pa.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE pa FROM dbo.Parish pa INNER JOIN dbo.Diocese d ON d.Id = pa.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE FROM dbo.ReligiousPerson WHERE Email LIKE N'%$suffix';
            DELETE FROM dbo.UserDetails WHERE Email LIKE N'%$suffix';
            DELETE mr FROM Diocese.ModuleRight mr INNER JOIN dbo.Diocese d ON d.Id = mr.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE FROM dbo.Diocese WHERE Name LIKE N'$tag%';"

try {
    Sql $cleanup | Out-Null
    Sql "DECLARE @country int = (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 ORDER BY Id), @desig int = (SELECT TOP (1) Id FROM dbo.Designation ORDER BY Id);
         INSERT INTO dbo.Diocese (Name, CountryId) VALUES (N'$tag A', @country), (N'$tag B', @country);
         DECLARE @a int = (SELECT Id FROM dbo.Diocese WHERE Name = N'$tag A'), @b int = (SELECT Id FROM dbo.Diocese WHERE Name = N'$tag B');
         DECLARE @pw varbinary(512);
         EXEC dbo.usp_Password_Encrypt @Password = N'$password', @PasswordEncrypted = @pw OUTPUT;
         INSERT INTO dbo.UserDetails (Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, DioceseId, HasDiocesePortalAccess) VALUES
         (N'admina$suffix', @pw, N'Admin', N'A', 1, @a, 1), (N'adminb$suffix', @pw, N'Admin', N'B', 1, @b, 1);
         INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight) VALUES (@a, 1, 71, 1), (@a, 1, 72, 1), (@b, 1, 71, 2);
         INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId) VALUES
         (8, @a, N'Zzadam', N'Zzrc4e A Brother', '1980-01-01', @desig, N'0000000000', N'brother$suffix', N'Line', N'Town', N'00001', @country),
         (35, @a, N'Zzbasil', N'Zzrc4e B Seminarian', '2000-01-01', @desig, N'0000000000', N'sem$suffix', N'Line', N'Town', N'00001', @country),
         (9, @a, N'Zzirene', N'Zzrc4e C Sister', '1990-01-01', @desig, N'0000000000', N'sister$suffix', N'Line', N'Town', N'00001', @country);
         INSERT INTO dbo.Congregation (CongregationType, Name, Abbreviation, CanonicalRight, InstituteForm, IsActive, CreatedBy) VALUES
         (1, N'$tag Men One', N'ZR4M', 1, 1, 1, 1), (2, N'$tag Women One', N'ZR4W', 1, 1, 1, 1);
         INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, Status, CreatedBy) SELECT @a, Id, 1, 1 FROM dbo.Congregation WHERE Name LIKE N'$tag%';
         DECLARE @pm int = (SELECT p.Id FROM dbo.CongregationPresence p INNER JOIN dbo.Congregation c ON c.Id = p.CongregationId WHERE c.Abbreviation = N'ZR4M' AND c.Name LIKE N'$tag%');
         DECLARE @pwo int = (SELECT p.Id FROM dbo.CongregationPresence p INNER JOIN dbo.Congregation c ON c.Id = p.CongregationId WHERE c.Abbreviation = N'ZR4W' AND c.Name LIKE N'$tag%');
         INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId, City, CreatedBy) VALUES (@pm, N'Zz House One', 2, N'One Town', 1), (@pm, N'Zz House Two', 2, N'Two Town', 1);
         INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
         VALUES (@a, N'ZZRC4E1', N'Zzrc4e Parish', N'Patron', '2000-01-01', '2000-01-01', N'Line', N'Parish Town', N'00001', @country, N'0000000000'),
                (@b, N'ZZRC4E2', N'Zzrc4e Parish Other', N'Patron', '2000-01-01', '2000-01-01', N'Line', N'Other Town', N'00001', @country, N'0000000000');
         INSERT INTO Parish.Institution (ParishId, Code, Name, IsManagedByParish, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email)
         SELECT Id, N'ZZRC4EI', N'Zzrc4e School', 1, '2000-01-01', '2000-01-01', N'Line', N'Town', N'00001', @country, N'0000000000', N'school$suffix' FROM dbo.Parish WHERE Code = N'ZZRC4E1' AND DioceseId = @a;
         INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, MemberStatus, CreatedBy)
         SELECT CASE WHEN r.RoleId = 9 THEN @pwo ELSE @pm END, r.Id, 1, 1 FROM dbo.ReligiousPerson r WHERE r.Email LIKE N'%$suffix';" | Out-Null
    $ids = @{}
    foreach ($line in (Sql "SELECT CONCAT(N'p:', c.Abbreviation, N'=', p.Id) FROM dbo.CongregationPresence p INNER JOIN dbo.Congregation c ON c.Id = p.CongregationId WHERE c.Name LIKE N'$tag%'
                           UNION ALL SELECT CONCAT(N'm:', LEFT(r.Email, CHARINDEX(N'@', r.Email) - 1), N'=', m.Id) FROM dbo.CongregationMember m INNER JOIN dbo.ReligiousPerson r ON r.Id = m.ReligiousPersonId WHERE r.Email LIKE N'%$suffix'
                           UNION ALL SELECT CONCAT(N'h:', RIGHT(h.Name, 3), N'=', h.Id) FROM dbo.CongregationHouse h WHERE h.Name LIKE N'Zz House %'
                           UNION ALL SELECT CONCAT(N'pa:', pa.Code, N'=', pa.Id) FROM dbo.Parish pa WHERE pa.Code LIKE N'ZZRC4E%'
                           UNION ALL SELECT CONCAT(N'c:', CountryId, N'=', CountryId) FROM dbo.Diocese WHERE Name = N'$tag A'
                           UNION ALL SELECT CONCAT(N'abroad=', (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 AND Id <> (SELECT CountryId FROM dbo.Diocese WHERE Name = N'$tag A') ORDER BY Id));")) {
        if ($line -match '^(.+)=(\d+)$') { $ids[$Matches[1]] = [int]$Matches[2] }
    }
    $pm = $ids['p:ZR4M']; $pw = $ids['p:ZR4W']; $mBrother = $ids['m:brother']; $mSem = $ids['m:sem']; $mSister = $ids['m:sister']
    $h1 = $ids['h:One']; $h2 = $ids['h:Two']; $parish = $ids['pa:ZZRC4E1']; $otherParish = $ids['pa:ZZRC4E2']; $abroad = $ids['abroad']

    $tokenA = (Call 'POST' 'Authentication/SignIn' @{ email = "admina$suffix"; password = $password }).Json.resultData.token
    $tokenB = (Call 'POST' 'Authentication/SignIn' @{ email = "adminb$suffix"; password = $password }).Json.resultData.token
    Check 'T0' 'The two temporary diocese administrators sign in' ([bool]$tokenA -and [bool]$tokenB) ''

    # --- T1 target options ---
    $o1 = Call 'GET' "MenCongregationAssignment/GetTargetOptions?presenceId=$pm&assignmentKind=1" $null $tokenA
    Check 'T1a' 'Kind 1: the two houses of the congregation and the 7 House roles, no country' ($o1.Status -eq 200 -and @($o1.Json.resultData.targets).Count -eq 2 -and @($o1.Json.resultData.roles).Count -eq 7 -and @($o1.Json.resultData.countries).Count -eq 0) "targets=$(@($o1.Json.resultData.targets).Count) roles=$(@($o1.Json.resultData.roles).Count)"
    $o3 = Call 'GET' "MenCongregationAssignment/GetTargetOptions?presenceId=$pm&assignmentKind=3&search=Zzrc4e" $null $tokenA
    $o4 = Call 'GET' "MenCongregationAssignment/GetTargetOptions?presenceId=$pm&assignmentKind=4&search=Zzrc4e" $null $tokenA
    $o6 = Call 'GET' "MenCongregationAssignment/GetTargetOptions?presenceId=$pm&assignmentKind=6" $null $tokenA
    Check 'T1b' 'Kind 3: the school of the parish of the diocese; kind 4: only the parish of the diocese (12 Ministry roles); kind 6: the countries' ($o3.Json.resultData.targets[0].name -eq 'Zzrc4e School' -and $o3.Json.resultData.targets[0].detail -eq 'Zzrc4e Parish' -and @($o4.Json.resultData.targets).Count -eq 1 -and @($o4.Json.resultData.roles).Count -eq 12 -and @($o6.Json.resultData.countries).Count -gt 100) "kind4=$(@($o4.Json.resultData.targets).Count) countries=$(@($o6.Json.resultData.countries).Count)"
    $oBad = Call 'GET' "MenCongregationAssignment/GetTargetOptions?presenceId=$pm&assignmentKind=9" $null $tokenA
    Check 'T1c' 'A kind out of range answers 400' ($oBad.Status -eq 400) "status=$($oBad.Status)"

    # --- T2 add ---
    $start = & $iso $today.AddDays(-100)
    $a1 = Call 'POST' 'MenCongregationAssignment/SaveAssignment' @{ memberId = $mBrother; assignmentKind = 1; houseId = $h1; roleId = 1; startDate = $start; isTemporary = $false } $tokenA
    Check 'T2a' 'Residence of the brother in House One as Local Superior: 201 "Saved successfully."' ($a1.Status -eq 201 -and $a1.Json.statusMessage -eq 'Saved successfully.' -and [int]$a1.Json.resultData -gt 0) "status=$($a1.Status)"
    $aId = [int]$a1.Json.resultData
    $a1b = Call 'POST' 'MenCongregationAssignment/SaveAssignment' @{ memberId = $mBrother; assignmentKind = 1; houseId = $h2; roleId = 7; startDate = $start; isTemporary = $false } $tokenA
    Check 'T2b' 'A second current residence answers 409 "This Member Already Has A Current Residence."' ($a1b.Status -eq 409 -and $a1b.Json.statusMessage -eq 'This Member Already Has A Current Residence.') "status=$($a1b.Status)"
    $a2 = Call 'POST' 'MenCongregationAssignment/SaveAssignment' @{ memberId = $mBrother; assignmentKind = 2; workId = 2147483000; roleId = 11; startDate = $start; isTemporary = $false } $tokenA
    Check 'T2c' 'Kind 2 to a work that is not a work of the diocese answers 422 "The Selected Place Is Not Valid For This Congregation." (RC5: kind 2 accepted, script 333)' ($a2.Status -eq 422 -and $a2.Json.statusMessage -eq 'The Selected Place Is Not Valid For This Congregation.') "status=$($a2.Status)"
    $aOther = Call 'POST' 'MenCongregationAssignment/SaveAssignment' @{ memberId = $mBrother; assignmentKind = 4; parishId = $otherParish; roleId = 8; startDate = $start; isTemporary = $false } $tokenA
    $aWrongRole = Call 'POST' 'MenCongregationAssignment/SaveAssignment' @{ memberId = $mBrother; assignmentKind = 4; parishId = $parish; roleId = 1; startDate = $start; isTemporary = $false } $tokenA
    $aNoPlace = Call 'POST' 'MenCongregationAssignment/SaveAssignment' @{ memberId = $mBrother; assignmentKind = 4; roleId = 8; startDate = $start; isTemporary = $false } $tokenA
    Check 'T2d' 'A parish of another diocese 422, a House role on a ministry 422, a missing place 400' ($aOther.Status -eq 422 -and $aWrongRole.Status -eq 422 -and $aNoPlace.Status -eq 400) "other=$($aOther.Status) role=$($aWrongRole.Status) place=$($aNoPlace.Status)"
    $soon = & $iso $today.AddDays(10)
    $aSem = Call 'POST' 'MenCongregationAssignment/SaveAssignment' @{ memberId = $mSem; assignmentKind = 4; parishId = $parish; roleId = 17; startDate = $start; isTemporary = $true; expectedEndDate = $soon } $tokenA
    $aSemId = [int]$aSem.Json.resultData
    $aWomen = Call 'POST' 'WomenCongregationAssignment/SaveAssignment' @{ memberId = $mBrother; assignmentKind = 4; parishId = $parish; roleId = 8; startDate = $start; isTemporary = $false } $tokenA
    Check 'T2e' 'A temporary ministry of the seminarian 201; the brother through the Women menu 404' ($aSem.Status -eq 201 -and $aWomen.Status -eq 404) "sem=$($aSem.Status) women=$($aWomen.Status)"

    # --- T3 lists and get ---
    $l = Call 'GET' "MenCongregationAssignment/GetAssignments?presenceId=$pm" $null $tokenA
    $lSoon = Call 'GET' "MenCongregationAssignment/GetAssignments?presenceId=$pm&status=2" $null $tokenA
    $lMember = Call 'GET' "MenCongregationAssignment/GetAssignments?memberId=$mBrother" $null $tokenA
    Check 'T3a' 'Presence list 2 rows; Ending In 30 Days 1 (the seminarian, status 2); member list 1' ($l.Status -eq 200 -and $l.Json.resultData.totalCount -eq 2 -and $lSoon.Json.resultData.totalCount -eq 1 -and $lSoon.Json.resultData.items[0].assignmentStatus -eq 2 -and $lMember.Json.resultData.totalCount -eq 1) "all=$($l.Json.resultData.totalCount) soon=$($lSoon.Json.resultData.totalCount)"
    $g = Call 'GET' "MenCongregationAssignment/GetAssignment?id=$aId" $null $tokenA
    $gB = Call 'GET' "MenCongregationAssignment/GetAssignment?id=$aId" $null $tokenB
    Check 'T3b' 'GetAssignment: House One, One Town, Local Superior, Current; diocese B 404' ($g.Status -eq 200 -and $g.Json.resultData.targetName -eq 'Zz House One' -and $g.Json.resultData.targetDetail -eq 'One Town' -and $g.Json.resultData.roleName -eq 'Local Superior' -and $g.Json.resultData.assignmentStatus -eq 1 -and $gB.Status -eq 404) "place=$($g.Json.resultData.targetName) b=$($gB.Status)"
    $both = Call 'GET' "MenCongregationAssignment/GetAssignments?presenceId=$pm&memberId=$mBrother" $null $tokenA
    Check 'T3c' 'A list query with both a presence and a member answers 400' ($both.Status -eq 400) "status=$($both.Status)"

    # --- T4 update and end ---
    $u = Call 'PUT' 'MenCongregationAssignment/UpdateAssignment' @{ id = $aId; assignmentKind = 1; houseId = $h2; roleId = 2; startDate = $start; isTemporary = $false } $tokenA
    Check 'T4a' 'UpdateAssignment moves the brother to House Two as Assistant Superior: 200 "Updated successfully."' ($u.Status -eq 200 -and $u.Json.statusMessage -eq 'Updated successfully.') "status=$($u.Status)"
    $eFuture = Call 'PUT' 'MenCongregationAssignment/EndAssignment' @{ id = $aSemId; endDate = (& $iso $today.AddDays(5)) } $tokenA
    $e = Call 'PUT' 'MenCongregationAssignment/EndAssignment' @{ id = $aSemId; endDate = (& $iso $today) } $tokenA
    $eAgain = Call 'PUT' 'MenCongregationAssignment/EndAssignment' @{ id = $aSemId; endDate = (& $iso $today) } $tokenA
    Check 'T4b' 'End in the future 400; end today 200 "Assignment Ended Successfully."; again 409' ($eFuture.Status -eq 400 -and $e.Status -eq 200 -and $e.Json.statusMessage -eq 'Assignment Ended Successfully.' -and $eAgain.Status -eq 409) "future=$($eFuture.Status) end=$($e.Status) again=$($eAgain.Status)"

    # --- T5 Members tab and houses ---
    $mem = Call 'GET' "MenCongregationMember/GetMembers?presenceId=$pm" $null $tokenA
    $bro = $mem.Json.resultData.items | Where-Object { $_.id -eq $mBrother }
    $memHouse = Call 'GET' "MenCongregationMember/GetMembers?presenceId=$pm&houseId=$h2" $null $tokenA
    Check 'T5a' 'Members tab: the brother in House Two as Assistant Superior; the House filter keeps him only' ($bro.houseName -eq 'Zz House Two' -and $bro.houseRoleName -eq 'Assistant Superior' -and $memHouse.Json.resultData.totalCount -eq 1) "house=$($bro.houseName) filtered=$($memHouse.Json.resultData.totalCount)"
    $houses = Call 'GET' "MenCongregationHouse/GetHouses?presenceId=$pm" $null $tokenA
    $two = $houses.Json.resultData.items | Where-Object { $_.id -eq $h2 }
    Check 'T5b' 'Houses tab: House Two has 1 resident (no local superior now)' ($two.residentCount -eq 1 -and $null -eq $two.localSuperiorName) "residents=$($two.residentCount)"
    $hDel = Call 'DELETE' "MenCongregationHouse/DeleteHouse?id=$h2" $null $tokenA
    $hDel1 = Call 'DELETE' "MenCongregationHouse/DeleteHouse?id=$h1" $null $tokenA
    Check 'T5c' 'DeleteHouse with a current resident 409 "This House Has Current Residents And Cannot Be Deleted."; House One (no resident) 200' ($hDel.Status -eq 409 -and $hDel.Json.statusMessage -eq 'This House Has Current Residents And Cannot Be Deleted.' -and $hDel1.Status -eq 200) "two=$($hDel.Status) one=$($hDel1.Status)"

    # --- T6 absences ---
    $opt = Call 'GET' 'MenCongregationAbsence/GetAbsenceOptions' $null $tokenA
    Check 'T6a' 'Absence options: 8 purposes, the countries and the diocese country' ($opt.Status -eq 200 -and @($opt.Json.resultData.purposes).Count -eq 8 -and @($opt.Json.resultData.countries).Count -gt 100 -and [int]$opt.Json.resultData.dioceseCountryId -eq $ids["c:$($opt.Json.resultData.dioceseCountryId)"]) "country=$($opt.Json.resultData.dioceseCountryId)"
    $b1 = Call 'POST' 'MenCongregationAbsence/SaveAbsence' @{ memberId = $mBrother; absencePurposeId = 1; countryId = $abroad; city = 'Rome'; hostInstitution = 'University'; contactEmail = 'host@example.org'; startDate = (& $iso $today.AddDays(-5)); expectedReturnDate = (& $iso $today.AddDays(10)) } $tokenA
    $bId = [int]$b1.Json.resultData
    $bOver = Call 'POST' 'MenCongregationAbsence/SaveAbsence' @{ memberId = $mBrother; absencePurposeId = 6; countryId = $abroad; city = 'Home'; startDate = (& $iso $today) } $tokenA
    $bBad = Call 'POST' 'MenCongregationAbsence/SaveAbsence' @{ memberId = $mBrother; absencePurposeId = 1; countryId = $abroad; city = ''; startDate = (& $iso $today) } $tokenA
    Check 'T6b' 'SaveAbsence 201; an overlapping one 409 "This Absence Overlaps Another Absence Of The Member."; a missing city 400' ($b1.Status -eq 201 -and $bOver.Status -eq 409 -and $bOver.Json.statusMessage -eq 'This Absence Overlaps Another Absence Of The Member.' -and $bBad.Status -eq 400) "save=$($b1.Status) overlap=$($bOver.Status) bad=$($bBad.Status)"
    $away = Call 'GET' "MenCongregationAbsence/GetAbsences?presenceId=$pm&status=2" $null $tokenA
    Check 'T6c' 'Away Now lists the brother: status 2 Away, abroad' ($away.Json.resultData.totalCount -eq 1 -and $away.Json.resultData.items[0].absenceStatus -eq 2 -and $away.Json.resultData.items[0].isAbroad -eq $true) "total=$($away.Json.resultData.totalCount)"
    $list = Call 'GET' "MenCongregation/GetCongregations?search=$([Uri]::EscapeDataString($tag))" $null $tokenA
    $presRow = $list.Json.resultData.items | Where-Object { $_.id -eq $pm }
    $mem2 = Call 'GET' "MenCongregationMember/GetMembers?presenceId=$pm" $null $tokenA
    $bro2 = $mem2.Json.resultData.items | Where-Object { $_.id -eq $mBrother }
    Check 'T6d' 'The congregations list shows Away Now 1; the Members tab shows the brother Away' ($presRow.awayNowCount -eq 1 -and $bro2.isAway -eq $true) "awayNow=$($presRow.awayNowCount) isAway=$($bro2.isAway)"
    $bu = Call 'PUT' 'MenCongregationAbsence/UpdateAbsence' @{ id = $bId; absencePurposeId = 2; countryId = $abroad; city = 'Rome'; hostInstitution = 'Mission'; startDate = (& $iso $today.AddDays(-5)); expectedReturnDate = (& $iso $today.AddDays(20)) } $tokenA
    $bg = Call 'GET' "MenCongregationAbsence/GetAbsence?id=$bId" $null $tokenA
    Check 'T6e' 'UpdateAbsence 200; GetAbsence shows the new purpose and host' ($bu.Status -eq 200 -and $bg.Json.resultData.absencePurposeId -eq 2 -and $bg.Json.resultData.hostInstitution -eq 'Mission') "update=$($bu.Status)"
    $r = Call 'PUT' 'MenCongregationAbsence/RecordReturn' @{ id = $bId; returnDate = (& $iso $today) } $tokenA
    $rAgain = Call 'PUT' 'MenCongregationAbsence/RecordReturn' @{ id = $bId; returnDate = (& $iso $today) } $tokenA
    $returned = Call 'GET' "MenCongregationAbsence/GetAbsences?memberId=$mBrother&status=4" $null $tokenA
    Check 'T6f' 'RecordReturn 200 "Return Recorded Successfully."; again 409; the Returned filter lists it' ($r.Status -eq 200 -and $r.Json.statusMessage -eq 'Return Recorded Successfully.' -and $rAgain.Status -eq 409 -and $returned.Json.resultData.totalCount -eq 1) "return=$($r.Status) again=$($rAgain.Status)"
    $bWomen = Call 'POST' 'WomenCongregationAbsence/SaveAbsence' @{ memberId = $mSister; absencePurposeId = 5; countryId = $ids["c:$($opt.Json.resultData.dioceseCountryId)"]; city = 'Clinic Town'; startDate = (& $iso $today.AddDays(30)) } $tokenA
    $wl = Call 'GET' "WomenCongregationAbsence/GetAbsences?presenceId=$pw" $null $tokenA
    Check 'T6g' 'The women menu records a planned absence of the sister (status 1, not abroad)' ($bWomen.Status -eq 201 -and $wl.Json.resultData.items[0].absenceStatus -eq 1 -and $wl.Json.resultData.items[0].isAbroad -eq $false) "save=$($bWomen.Status)"
    $bDel = Call 'DELETE' "WomenCongregationAbsence/DeleteAbsence?id=$([int]$bWomen.Json.resultData)" $null $tokenA
    $bDelAgain = Call 'DELETE' "WomenCongregationAbsence/DeleteAbsence?id=$([int]$bWomen.Json.resultData)" $null $tokenA
    Check 'T6h' 'DeleteAbsence 200, again 404' ($bDel.Status -eq 200 -and $bDelAgain.Status -eq 404) "delete=$($bDel.Status) again=$($bDelAgain.Status)"

    # --- T7 delete assignment, unlink ends open assignments ---
    $ad = Call 'DELETE' "MenCongregationAssignment/DeleteAssignment?id=$aSemId" $null $tokenA
    $adAgain = Call 'DELETE' "MenCongregationAssignment/DeleteAssignment?id=$aSemId" $null $tokenA
    Check 'T7a' 'DeleteAssignment 200 "Deleted successfully.", again 404' ($ad.Status -eq 200 -and $ad.Json.statusMessage -eq 'Deleted successfully.' -and $adAgain.Status -eq 404) "delete=$($ad.Status) again=$($adAgain.Status)"
    $un = Call 'DELETE' "MenCongregationMember/DeleteMember?id=$mBrother" $null $tokenA
    $ended = Sql "SELECT COUNT(1) FROM dbo.CongregationAssignment WHERE MemberId = $mBrother AND EndDate = CAST(GETDATE() AS date) AND IsDeleted = 0;" | Select-Object -First 1
    $kept = Sql "SELECT COUNT(1) FROM dbo.CongregationAbsence WHERE MemberId = $mBrother AND IsDeleted = 0;" | Select-Object -First 1
    Check 'T7b' 'Unlinking the brother 200 ends his open residence today and keeps his absence' ($un.Status -eq 200 -and [int]$ended -eq 1 -and [int]$kept -eq 1) "ended=$ended kept=$kept"

    # --- T8 security ---
    Check 'T8a' 'Anonymous calls answer 401' ((Call 'GET' "MenCongregationAssignment/GetAssignments?presenceId=$pm").Status -eq 401 -and (Call 'GET' 'MenCongregationAbsence/GetAbsenceOptions').Status -eq 401) ''
    $noRight = Call 'GET' "WomenCongregationAbsence/GetAbsences?presenceId=$pw" $null $tokenB
    $readOnly = Call 'GET' 'MenCongregationAbsence/GetAbsenceOptions' $null $tokenB
    $readOnlyWrite = Call 'POST' 'MenCongregationAssignment/SaveAssignment' @{ memberId = $mSem; assignmentKind = 4; parishId = $parish; roleId = 8; startDate = $start } $tokenB
    Check 'T8b' 'No right on 72 answers 403; Read Only on 71 reads (200) and cannot write (403)' ($noRight.Status -eq 403 -and $readOnly.Status -eq 200 -and $readOnlyWrite.Status -eq 403) "noRight=$($noRight.Status) read=$($readOnly.Status) write=$($readOnlyWrite.Status)"
}
finally {
    Sql $cleanup | Out-Null
    $left = Sql "SELECT (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'$tag%') + (SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'$tag%') + (SELECT COUNT(1) FROM dbo.ReligiousPerson WHERE Email LIKE N'%$suffix') + (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email LIKE N'%$suffix') + (SELECT COUNT(1) FROM dbo.Parish WHERE Code LIKE N'ZZRC4E%');" | Select-Object -First 1
    Write-Output "Rows left after cleanup: $left"
}

$failed = @($results | Where-Object { -not $_.Ok }).Count
Write-Output ''
Write-Output ('{0} cases, {1} passed, {2} failed' -f $results.Count, ($results.Count - $failed), $failed)
exit $failed
