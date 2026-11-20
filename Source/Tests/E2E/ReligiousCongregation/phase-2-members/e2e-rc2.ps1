# End-to-end checks of phase RC2 (Religious Men / Women Congregations: members, Member Details, the Members count and delete guard of the presence, the Congregation column
# of the Religious Men / Women / Seminarians and Pastors lists) against a RUNNING Diocese API and the development database. Read
# .claude/phases/ReligiousCongregation/phase-2-members/TEST.md for the case list. The RC10 step of the request approval (pastors of a legacy institute become members) is a
# ParishAcutis action and is covered by Source/Tests/Database/ReligiousCongregation/phase-2-members/db-test-153-member.sql.
#
# Prerequisites: the Diocese API is running (dotnet run --project Source/Backend/src/Services/Diocese/CatholicConnect.Diocese.API --launch-profile http); scripts 142 to
# 160 are applied. No account or password of the system is needed: the script creates two fictional dioceses, one temporary diocese administrator (role 1) in each (a
# random password made in the script, stored through dbo.usp_Password_Encrypt), their rights (diocese A: Read/Write on 71, 72, 14 Pastors, 15 Religious Men, 16 Religious
# Women, 43 Seminarians; diocese B: Read Only on 71, none on 72), fictional religious persons (an ordained religious man, a brother, a seminarian, a sister in A; a man in
# B), a fictional pastor in A, a fictional master of each type and their presences in A, and removes every row it made at the end, whatever the result.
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

$suffix = '@e2e-rc2.catholicconnect.local'
$tag = 'ZZ E2E RC2'
$password = 'E2e#Rc2' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'a1'
$cleanup = "DELETE m FROM dbo.CongregationMember m INNER JOIN dbo.CongregationPresence p ON p.Id = m.PresenceId INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE p FROM dbo.CongregationPresence p INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE FROM dbo.Congregation WHERE Name LIKE N'$tag%';
            DELETE s FROM dbo.ReligiousPersonSacrament s INNER JOIN dbo.ReligiousPerson r ON r.Id = s.PersonId WHERE r.Email LIKE N'%$suffix';
            DELETE FROM dbo.ReligiousPerson WHERE Email LIKE N'%$suffix';
            DELETE pe FROM Diocese.Person pe INNER JOIN dbo.UserDetails u ON u.Id = pe.UserId WHERE u.Email LIKE N'%$suffix';
            DELETE FROM dbo.UserDetails WHERE Email LIKE N'%$suffix';
            DELETE mr FROM Diocese.ModuleRight mr INNER JOIN dbo.Diocese d ON d.Id = mr.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE FROM dbo.Diocese WHERE Name LIKE N'$tag%';"

try {
    Sql $cleanup | Out-Null
    Sql "INSERT INTO dbo.Diocese (Name) VALUES (N'$tag A'), (N'$tag B');
         DECLARE @a int = (SELECT Id FROM dbo.Diocese WHERE Name = N'$tag A'), @b int = (SELECT Id FROM dbo.Diocese WHERE Name = N'$tag B');
         DECLARE @country int = (SELECT TOP (1) Id FROM dbo.Country ORDER BY Id), @desig int = (SELECT TOP (1) Id FROM dbo.Designation ORDER BY Id);
         DECLARE @pw varbinary(512);
         EXEC dbo.usp_Password_Encrypt @Password = N'$password', @PasswordEncrypted = @pw OUTPUT;
         INSERT INTO dbo.UserDetails (Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, DioceseId, HasDiocesePortalAccess) VALUES
         (N'admina$suffix', @pw, N'Admin', N'A', 1, @a, 1), (N'adminb$suffix', @pw, N'Admin', N'B', 1, @b, 1), (N'pastor$suffix', @pw, N'Zzpeter', N'Zzrc2e Pastor', 6, @a, 0);
         INSERT INTO Diocese.Person (UserId, DioceseId) SELECT Id, @a FROM dbo.UserDetails WHERE Email = N'pastor$suffix';
         INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight) VALUES (@a, 1, 71, 1), (@a, 1, 72, 1), (@a, 1, 14, 1), (@a, 1, 15, 1), (@a, 1, 16, 1), (@a, 1, 43, 1), (@b, 1, 71, 2);
         INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId) VALUES
         (8, @a, N'Zzpaul', N'Zzrc2e Priest', '1970-01-01', @desig, N'0000000000', N'priest$suffix', N'Line', N'Town', N'00001', @country),
         (8, @a, N'Zzbob', N'Zzrc2e Brother', '1975-01-01', @desig, N'0000000000', N'brother$suffix', N'Line', N'Town', N'00001', @country),
         (35, @a, N'Zzsam', N'Zzrc2e Seminarian', '2000-01-01', @desig, N'0000000000', N'sem$suffix', N'Line', N'Town', N'00001', @country),
         (9, @a, N'Zzmary', N'Zzrc2e Sister', '1980-01-01', @desig, N'0000000000', N'sister$suffix', N'Line', N'Town', N'00001', @country),
         (8, @b, N'Zzoscar', N'Zzrc2e Other', '1970-01-01', @desig, N'0000000000', N'other$suffix', N'Line', N'Town', N'00001', @country);
         INSERT INTO dbo.ReligiousPersonSacrament (PersonId, OrdinationDate) SELECT Id, '1998-06-01' FROM dbo.ReligiousPerson WHERE Email = N'priest$suffix';
         INSERT INTO dbo.Congregation (CongregationType, Name, Abbreviation, CanonicalRight, InstituteForm, IsActive, CreatedBy) VALUES
         (1, N'$tag Men One', N'ZR2M', 1, 1, 1, 1), (2, N'$tag Women One', N'ZR2W', 1, 1, 1, 1);
         INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, Status, CreatedBy) SELECT @a, Id, 1, 1 FROM dbo.Congregation WHERE Name LIKE N'$tag%';" | Out-Null
    $ids = @{}
    foreach ($line in (Sql "SELECT CONCAT(N'p:', c.Abbreviation, N'=', p.Id) FROM dbo.CongregationPresence p INNER JOIN dbo.Congregation c ON c.Id = p.CongregationId WHERE c.Name LIKE N'$tag%'
                           UNION ALL SELECT CONCAT(N'r:', LEFT(Email, CHARINDEX(N'@', Email) - 1), N'=', Id) FROM dbo.ReligiousPerson WHERE Email LIKE N'%$suffix'
                           UNION ALL SELECT CONCAT(N'u:', LEFT(Email, CHARINDEX(N'@', Email) - 1), N'=', Id) FROM dbo.UserDetails WHERE Email LIKE N'%$suffix';")) {
        if ($line -match '^(.+)=(\d+)$') { $ids[$Matches[1]] = [int]$Matches[2] }
    }
    $pm = $ids['p:ZR2M']; $pw = $ids['p:ZR2W']

    $tokenA = (Call 'POST' 'Authentication/SignIn' @{ email = "admina$suffix"; password = $password }).Json.resultData.token
    $tokenB = (Call 'POST' 'Authentication/SignIn' @{ email = "adminb$suffix"; password = $password }).Json.resultData.token
    Check 'T0' 'The two temporary diocese administrators sign in' ([bool]$tokenA -and [bool]$tokenB) ''

    # --- T1 person search ---
    $men = Call 'GET' 'MenCongregationMember/GetPersonOptions?search=Zz' $null $tokenA
    $menRows = @($men.Json.resultData)
    $kinds = ($menRows | Where-Object { $_.lastName -like 'Zzrc2e*' } | Sort-Object lastName | ForEach-Object { "$($_.lastName):$($_.memberKind)" }) -join ','
    Check 'T1a' 'Men person search: brother 2, pastor 1, priest 1, seminarian 3 (no sister, nothing of diocese B)' ($men.Status -eq 200 -and $kinds -eq 'Zzrc2e Brother:2,Zzrc2e Pastor:1,Zzrc2e Priest:1,Zzrc2e Seminarian:3') "kinds=$kinds"
    $women = Call 'GET' 'WomenCongregationMember/GetPersonOptions?search=Zzrc2e' $null $tokenA
    Check 'T1b' 'Women person search: the sister only (kind 4)' ($women.Status -eq 200 -and @($women.Json.resultData).Count -eq 1 -and $women.Json.resultData[0].memberKind -eq 4) "count=$(@($women.Json.resultData).Count)"
    $long = Call 'GET' ("MenCongregationMember/GetPersonOptions?search=" + ('s' * 101)) $null $tokenA
    Check 'T1c' 'A search longer than 100 characters answers 400' ($long.Status -eq 400) "status=$($long.Status)"

    # --- T2 add ---
    $add1 = Call 'POST' 'MenCongregationMember/SaveMember' @{ presenceId = $pm; religiousPersonId = $ids['r:priest']; entryDate = '1990-09-01'; firstProfessionDate = '1992-09-01'; perpetualProfessionDate = '1996-09-01'; memberStatus = 1; notes = 'E2E' } $tokenA
    $mPriest = [int]$add1.Json.resultData
    Check 'T2a' 'SaveMember of a religious man answers 201 "Saved Successfully."' ($add1.Status -eq 201 -and $add1.Json.statusMessage -eq 'Saved Successfully.' -and $mPriest -gt 0) "status=$($add1.Status) $($add1.Raw)"
    $add2 = Call 'POST' 'MenCongregationMember/SaveMember' @{ presenceId = $pm; userId = $ids['u:pastor']; memberStatus = 1 } $tokenA
    $add3 = Call 'POST' 'MenCongregationMember/SaveMember' @{ presenceId = $pm; religiousPersonId = $ids['r:sem']; memberStatus = 2 } $tokenA
    $add4 = Call 'POST' 'WomenCongregationMember/SaveMember' @{ presenceId = $pw; religiousPersonId = $ids['r:sister']; memberStatus = 1 } $tokenA
    $mPastor = [int]$add2.Json.resultData; $mSister = [int]$add4.Json.resultData
    Check 'T2b' 'A pastor and a seminarian on Men, a sister on Women answer 201' ($add2.Status -eq 201 -and $add3.Status -eq 201 -and $add4.Status -eq 201) "pastor=$($add2.Status) sem=$($add3.Status) sister=$($add4.Status)"
    $dup = Call 'POST' 'MenCongregationMember/SaveMember' @{ presenceId = $pm; religiousPersonId = $ids['r:priest']; memberStatus = 1 } $tokenA
    Check 'T2c' 'The same person again answers 409 "Already A Member"' ($dup.Status -eq 409 -and $dup.Json.statusMessage -eq 'This Person Is Already A Member Of A Congregation.') "status=$($dup.Status)"
    $sisterOnMen = Call 'POST' 'MenCongregationMember/SaveMember' @{ presenceId = $pm; religiousPersonId = $ids['r:sister']; memberStatus = 1 } $tokenA
    $pastorOnWomen = Call 'POST' 'WomenCongregationMember/SaveMember' @{ presenceId = $pw; userId = $ids['u:pastor']; memberStatus = 1 } $tokenA
    $manOnWomen = Call 'POST' 'WomenCongregationMember/SaveMember' @{ presenceId = $pw; religiousPersonId = $ids['r:brother']; memberStatus = 1 } $tokenA
    Check 'T2d' 'A sister on Men, a pastor or a man on Women answer 422 (type match, RC5)' ($sisterOnMen.Status -eq 422 -and $pastorOnWomen.Status -eq 422 -and $manOnWomen.Status -eq 422 -and $manOnWomen.Json.statusMessage -eq 'The Selected Person Cannot Be A Member Of This Congregation.') "sister=$($sisterOnMen.Status) pastor=$($pastorOnWomen.Status) man=$($manOnWomen.Status)"
    $otherDiocesePerson = Call 'POST' 'MenCongregationMember/SaveMember' @{ presenceId = $pm; religiousPersonId = $ids['r:other']; memberStatus = 1 } $tokenA
    Check 'T2e' 'A person of another diocese answers 422 "Not In The Diocese"' ($otherDiocesePerson.Status -eq 422 -and $otherDiocesePerson.Json.statusMessage -eq 'The Selected Person Is Not In The Diocese.') "status=$($otherDiocesePerson.Status)"
    $badDates = Call 'POST' 'MenCongregationMember/SaveMember' @{ presenceId = $pm; religiousPersonId = $ids['r:brother']; entryDate = '2000-01-02'; firstProfessionDate = '2000-01-01'; memberStatus = 1 } $tokenA
    $noPerson = Call 'POST' 'MenCongregationMember/SaveMember' @{ presenceId = $pm; memberStatus = 1 } $tokenA
    $badStatus = Call 'POST' 'MenCongregationMember/SaveMember' @{ presenceId = $pm; religiousPersonId = $ids['r:brother']; memberStatus = 9 } $tokenA
    Check 'T2f' 'Dates out of order, no person, a status of 9 answer 400 with the validator texts' ($badDates.Status -eq 400 -and $badDates.Raw -match 'First Profession Date Cannot Be Before Entry Date' -and $noPerson.Status -eq 400 -and $noPerson.Raw -match 'Person Is Required' -and $badStatus.Status -eq 400 -and $badStatus.Raw -match 'Select A Valid Status') "dates=$($badDates.Status) person=$($noPerson.Status) status=$($badStatus.Status)"
    $otherType = Call 'POST' 'WomenCongregationMember/SaveMember' @{ presenceId = $pm; religiousPersonId = $ids['r:sister']; memberStatus = 1 } $tokenA
    Check 'T2g' 'A men presence through the Women menu answers 404' ($otherType.Status -eq 404 -and $otherType.Json.statusMessage -ne $null) "status=$($otherType.Status)"

    # --- T3 list, get, update ---
    $list = Call 'GET' "MenCongregationMember/GetMembers?presenceId=$pm" $null $tokenA
    $names = ($list.Json.resultData.items | ForEach-Object { "$($_.lastName):$($_.memberKind):$($_.memberStatus)" }) -join ','
    Check 'T3a' 'GetMembers lists the three men by last name with kind and status' ($list.Status -eq 200 -and $list.Json.resultData.totalCount -eq 3 -and $names -eq 'Zzrc2e Pastor:1:1,Zzrc2e Priest:1:1,Zzrc2e Seminarian:3:2') "rows=$names"
    $filtered = Call 'GET' "MenCongregationMember/GetMembers?presenceId=$pm&memberStatus=2&sortBy=entryDate&sortDescending=true" $null $tokenA
    $searched = Call 'GET' "MenCongregationMember/GetMembers?presenceId=$pm&search=Zzpaul" $null $tokenA
    Check 'T3b' 'The status filter and the name search work on the server' ($filtered.Json.resultData.totalCount -eq 1 -and $filtered.Json.resultData.items[0].lastName -eq 'Zzrc2e Seminarian' -and $searched.Json.resultData.totalCount -eq 1) "status=$($filtered.Json.resultData.totalCount) search=$($searched.Json.resultData.totalCount)"
    $get = Call 'GET' "MenCongregationMember/GetMember?id=$mPriest" $null $tokenA
    $g = $get.Json.resultData
    Check 'T3c' 'GetMember answers the person summary, the dates and the congregation' ($get.Status -eq 200 -and $g.firstName -eq 'Zzpaul' -and $g.memberKind -eq 1 -and $g.email -eq "priest$suffix" -and $g.congregationName -eq "$tag Men One" -and $g.abbreviation -eq 'ZR2M' -and "$($g.perpetualProfessionDate)" -like '1996-09-01*') "status=$($get.Status)"
    $getWomen = Call 'GET' "WomenCongregationMember/GetMember?id=$mPriest" $null $tokenA
    $getB = Call 'GET' "MenCongregationMember/GetMember?id=$mPriest" $null $tokenB
    Check 'T3d' 'The member read through the Women menu, or by diocese B, answers 404' ($getWomen.Status -eq 404 -and $getB.Status -eq 404) "women=$($getWomen.Status) dioceseB=$($getB.Status)"
    $upd = Call 'PUT' 'MenCongregationMember/UpdateMember' @{ id = $mPriest; entryDate = '1990-09-01'; firstProfessionDate = '1992-09-01'; perpetualProfessionDate = '1996-09-01'; memberStatus = 3; statusDate = '2024-01-01'; notes = 'Retired' } $tokenA
    $row = Sql "SELECT CONCAT(MemberStatus, '|', CONVERT(char(10), StatusDate, 23), '|', Notes) FROM dbo.CongregationMember WHERE Id = $mPriest;" | Select-Object -First 1
    Check 'T3e' 'UpdateMember answers 200 "Updated Successfully." and stores the fields' ($upd.Status -eq 200 -and $upd.Json.statusMessage -eq 'Updated Successfully.' -and "$row" -eq '3|2024-01-01|Retired') "row=$row"
    $updBad = Call 'PUT' 'MenCongregationMember/UpdateMember' @{ id = $mPriest; firstProfessionDate = '2000-01-01'; perpetualProfessionDate = '1999-01-01'; memberStatus = 1 } $tokenA
    $updWomen = Call 'PUT' 'WomenCongregationMember/UpdateMember' @{ id = $mPriest; memberStatus = 1 } $tokenA
    Check 'T3f' 'UpdateMember with dates out of order answers 400; through the Women menu 404' ($updBad.Status -eq 400 -and $updWomen.Status -eq 404) "bad=$($updBad.Status) women=$($updWomen.Status)"

    # --- T4 presence: Members count and delete guard ---
    $plist = Call 'GET' "MenCongregation/GetCongregations?search=$([uri]::EscapeDataString($tag))" $null $tokenA
    $pdetail = Call 'GET' "MenCongregation/GetCongregation?id=$pm" $null $tokenA
    Check 'T4a' 'The congregations list and the details carry the Members count (3)' ($plist.Json.resultData.items[0].memberCount -eq 3 -and $pdetail.Json.resultData.memberCount -eq 3) "list=$($plist.Json.resultData.items[0].memberCount) detail=$($pdetail.Json.resultData.memberCount)"
    $pdel = Call 'DELETE' "MenCongregation/DeleteCongregation?id=$pm" $null $tokenA
    Check 'T4b' 'Deleting a presence with members answers 409 with the members text' ($pdel.Status -eq 409 -and $pdel.Json.statusMessage -eq 'This Congregation Has Houses, Members, Parishes, Documents Or Works And Cannot Be Deleted.') "status=$($pdel.Status)"

    # --- T5 Congregation column on the person lists ---
    $rm = Call 'GET' 'ReligiousMen/GetPeople?search=Zzrc2e&pageSize=50' $null $tokenA
    $priestRow = @($rm.Json.resultData.items | Where-Object { $_.lastName -eq 'Zzrc2e Priest' })[0]
    $brotherRow = @($rm.Json.resultData.items | Where-Object { $_.lastName -eq 'Zzrc2e Brother' })[0]
    Check 'T5a' 'Religious Men list: the member carries the congregation, the brother none (Diocesan)' ($rm.Status -eq 200 -and $priestRow.congregationName -eq "$tag Men One" -and $priestRow.congregationAbbreviation -eq 'ZR2M' -and $null -eq $brotherRow.congregationName) "status=$($rm.Status)"
    $sem = Call 'GET' 'Seminarians/GetPeople?search=Zzrc2e' $null $tokenA
    $rw = Call 'GET' 'ReligiousWomen/GetPeople?search=Zzrc2e' $null $tokenA
    Check 'T5b' 'Seminarians and Religious Women lists carry the congregation' ($sem.Json.resultData.items[0].congregationAbbreviation -eq 'ZR2M' -and $rw.Json.resultData.items[0].congregationAbbreviation -eq 'ZR2W') "sem=$($sem.Status) women=$($rw.Status)"
    $pastors = Call 'GET' 'Priest/GetPriests?search=Zzpeter' $null $tokenA
    Check 'T5c' 'Pastors list: the pastor member carries the congregation' ($pastors.Status -eq 200 -and $pastors.Json.resultData.items[0].congregationAbbreviation -eq 'ZR2M') "status=$($pastors.Status)"

    # --- T6 security ---
    Check 'T6a' 'Anonymous calls to the member endpoints answer 401' ((Call 'GET' "MenCongregationMember/GetMembers?presenceId=$pm").Status -eq 401 -and (Call 'GET' 'MenCongregationMember/GetPersonOptions').Status -eq 401) ''
    $noRight = Call 'GET' "WomenCongregationMember/GetMembers?presenceId=$pw" $null $tokenB
    $roWrite = Call 'POST' 'MenCongregationMember/SaveMember' @{ presenceId = $pm; religiousPersonId = $ids['r:other']; memberStatus = 1 } $tokenB
    $bList = Call 'GET' "MenCongregationMember/GetMembers?presenceId=$pm" $null $tokenB
    Check 'T6b' 'No right on 72 answers 403; Read Only on 71 answers 403 on a write; diocese B reads an empty page of A' ($noRight.Status -eq 403 -and $roWrite.Status -eq 403 -and $bList.Status -eq 200 -and $bList.Json.resultData.totalCount -eq 0) "noRight=$($noRight.Status) roWrite=$($roWrite.Status) bList=$($bList.Json.resultData.totalCount)"

    # --- T7 unlink ---
    $del = Call 'DELETE' "WomenCongregationMember/DeleteMember?id=$mSister" $null $tokenA
    $delAgain = Call 'DELETE' "WomenCongregationMember/DeleteMember?id=$mSister" $null $tokenA
    $womenAgain = Call 'GET' 'WomenCongregationMember/GetPersonOptions?search=Zzmary' $null $tokenA
    Check 'T7a' 'DeleteMember answers 200 "Deleted Successfully.", again 404; the sister is offered again' ($del.Status -eq 200 -and $del.Json.statusMessage -eq 'Deleted Successfully.' -and $delAgain.Status -eq 404 -and @($womenAgain.Json.resultData).Count -eq 1) "delete=$($del.Status) again=$($delAgain.Status)"
    $wdel = Call 'DELETE' "WomenCongregation/DeleteCongregation?id=$pw" $null $tokenA
    Check 'T7b' 'With its only member unlinked, the women presence delete answers 200' ($wdel.Status -eq 200) "status=$($wdel.Status)"
    $null = Call 'DELETE' "MenCongregationMember/DeleteMember?id=$mPastor" $null $tokenA
}
finally {
    Sql $cleanup | Out-Null
    $left = Sql "SELECT (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'$tag%') + (SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'$tag%') + (SELECT COUNT(1) FROM dbo.ReligiousPerson WHERE Email LIKE N'%$suffix') + (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email LIKE N'%$suffix');" | Select-Object -First 1
    Write-Output "Rows left after cleanup: $left"
}

$failed = @($results | Where-Object { -not $_.Ok }).Count
Write-Output ''
Write-Output ('{0} cases, {1} passed, {2} failed' -f $results.Count, ($results.Count - $failed), $failed)
exit $failed
