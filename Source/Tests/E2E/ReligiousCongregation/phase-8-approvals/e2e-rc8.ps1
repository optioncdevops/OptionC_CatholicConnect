# End-to-end checks of phase RC8 (Diocese approvals and the read-only switch, decisions RC19 and RC20) against a RUNNING Diocese API on the development database. Read
# .claude/phases/ReligiousCongregation/phase-8-approvals/TEST.md for the case list.
#
# Prerequisites: the Diocese API is running (dotnet run --project Source/Backend/src/Services/Diocese/CatholicConnect.Diocese.API --launch-profile http, or with
# ASPNETCORE_URLS); scripts 460 to 478, 300 to 307, 330 to 336, 350 to 355, the RC7 scripts 390 and 403 (approval columns) and 370 to 374 are applied. No account or
# password of the system is needed: the script creates two fictional dioceses, one temporary diocese administrator (role 1) in each (diocese A: Read/Write on 71 and 72;
# diocese B: Read Only on 71), two parishes in A, fictional religious persons, a men's and a women's master with their presences in A, a portal account (a fictional
# dbo.UserDetails row and its dbo.CongregationUser), and seeds directly in SQL a Pending assignment (kind 4) and a Pending parish link (what the portal of RC7 writes);
# it removes every row it made at the end, whatever the result.
# Secrets are never written in this file: the database comes from the environment of the shell that runs it.
#   $env:SQLCMDSERVER, $env:SQLCMDDBNAME, and for a SQL login $env:SQLCMDUSER, $env:SQLCMDPASSWORD
# Optional: $env:DIOCESE_API_BASE (default http://localhost:5083/api/v1)
# Result: one line per case (PASS / FAIL) and a count; the exit code is the number of failures.
# RC10 (2026-11-23): the portal calls go to the Congregation API (its own service, http://localhost:5087, gateway /congregation; controllers renamed: CongregationAuthentication ->
# Authentication, Portal{X} -> {X}); the staff calls stay on the Diocese API. Optional: $env:CONGREGATION_API_BASE (default http://localhost:5087/api/v1).

$ErrorActionPreference = 'Stop'
$base = if ($env:DIOCESE_API_BASE) { $env:DIOCESE_API_BASE } else { 'http://localhost:5083/api/v1' }
$congregation = if ($env:CONGREGATION_API_BASE) { $env:CONGREGATION_API_BASE } else { 'http://localhost:5087/api/v1' }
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

function P([string]$Method, [string]$Path, $Body = $null, [string]$Token = $null) {
    $headers = @{}
    if ($Token) { $headers['Authorization'] = "Bearer $Token" }
    $args2 = @{ Uri = "$congregation/$Path"; Method = $Method; Headers = $headers; UseBasicParsing = $true; ContentType = 'application/json' }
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

$suffix = '@e2e-rc8.catholicconnect.local'
$tag = 'ZZ E2E RC8'
$password = 'E2e#Rc8' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'a1'
$cleanup = "DELETE cu FROM dbo.CongregationUser cu INNER JOIN dbo.UserDetails u ON u.Id = cu.UserId WHERE u.Email LIKE N'%$suffix';
            DELETE a FROM dbo.CongregationAssignment a INNER JOIN dbo.CongregationMember m ON m.Id = a.MemberId INNER JOIN dbo.CongregationPresence p ON p.Id = m.PresenceId INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE l FROM dbo.CongregationParish l INNER JOIN dbo.CongregationPresence p ON p.Id = l.PresenceId INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE m FROM dbo.CongregationMember m INNER JOIN dbo.CongregationPresence p ON p.Id = m.PresenceId INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE h FROM dbo.CongregationHouse h INNER JOIN dbo.CongregationPresence p ON p.Id = h.PresenceId INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE p FROM dbo.CongregationPresence p INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE FROM dbo.Congregation WHERE Name LIKE N'$tag%';
            DELETE FROM dbo.ReligiousPerson WHERE Email LIKE N'%$suffix';
            DELETE ur FROM dbo.UserRole ur INNER JOIN dbo.UserDetails u ON u.Id = ur.UserId WHERE u.Email LIKE N'%$suffix';
            DELETE FROM dbo.UserDetails WHERE Email LIKE N'%$suffix';
            DELETE pa FROM dbo.Parish pa INNER JOIN dbo.Diocese d ON d.Id = pa.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE mr FROM Diocese.ModuleRight mr INNER JOIN dbo.Diocese d ON d.Id = mr.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE FROM dbo.Diocese WHERE Name LIKE N'$tag%';"

try {
    Sql $cleanup | Out-Null
    Sql "DECLARE @country int = (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 ORDER BY Id), @desig int = (SELECT TOP (1) Id FROM dbo.Designation ORDER BY Id);
         INSERT INTO dbo.Diocese (Name, CountryId) VALUES (N'$tag A', @country), (N'$tag B', @country);
         DECLARE @a int = (SELECT Id FROM dbo.Diocese WHERE Name = N'$tag A'), @b int = (SELECT Id FROM dbo.Diocese WHERE Name = N'$tag B');
         INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
         VALUES (@a, N'ZZRC8E1', N'Zzrc8e Parish One', N'Patron', '2000-01-01', '2000-01-01', N'Line', N'One Town', N'00001', @country, N'0000000000'),
                (@a, N'ZZRC8E2', N'Zzrc8e Parish Two', N'Patron', '2000-01-01', '2000-01-01', N'Line', N'Two Town', N'00002', @country, N'0000000000');
         DECLARE @pw varbinary(512);
         EXEC dbo.usp_Password_Encrypt @Password = N'$password', @PasswordEncrypted = @pw OUTPUT;
         INSERT INTO dbo.UserDetails (Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, DioceseId, HasDiocesePortalAccess) VALUES
         (N'admina$suffix', @pw, N'Admin', N'A', 1, @a, 1), (N'adminb$suffix', @pw, N'Admin', N'B', 1, @b, 1);
         INSERT INTO dbo.UserDetails (Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (N'provincial$suffix', @pw, N'Portal', N'Provincial', 8);
         INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight) VALUES (@a, 1, 71, 1), (@a, 1, 72, 1), (@b, 1, 71, 2);
         INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId) VALUES
         (8, @a, N'Zzadam', N'Zzrc8e Brother', '1980-01-01', @desig, N'0000000000', N'brother$suffix', N'Line', N'Town', N'00001', @country);
         INSERT INTO dbo.Congregation (CongregationType, Name, Abbreviation, CanonicalRight, InstituteForm, IsActive, CreatedBy) VALUES
         (1, N'$tag Men One', N'ZR8M', 1, 1, 1, 1), (2, N'$tag Women One', N'ZR8W', 1, 1, 1, 1);
         INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, Status, CreatedBy) SELECT @a, Id, 1, 1 FROM dbo.Congregation WHERE Name LIKE N'$tag%';
         INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, MemberStatus, CreatedBy)
         SELECT p.Id, r.Id, 1, 1 FROM dbo.ReligiousPerson r INNER JOIN dbo.CongregationPresence p ON p.DioceseId = @a INNER JOIN dbo.Congregation c ON c.Id = p.CongregationId
         WHERE r.Email = N'brother$suffix' AND c.Abbreviation = N'ZR8M';
         DECLARE @pm int = (SELECT p.Id FROM dbo.CongregationPresence p INNER JOIN dbo.Congregation c ON c.Id = p.CongregationId WHERE c.Abbreviation = N'ZR8M' AND c.Name LIKE N'$tag%');
         DECLARE @m int = (SELECT m.Id FROM dbo.CongregationMember m WHERE m.PresenceId = @pm);
         DECLARE @p1 int = (SELECT Id FROM dbo.Parish WHERE Code = N'ZZRC8E1' AND DioceseId = @a), @p2 int = (SELECT Id FROM dbo.Parish WHERE Code = N'ZZRC8E2' AND DioceseId = @a);
         INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, ParishId, RoleId, StartDate, ApprovalStatus, CreatedBy) VALUES (@m, 4, @p1, 9, '2026-01-01', 1, 1);
         INSERT INTO dbo.CongregationParish (PresenceId, ParishId, LinkKind, StartedOn, ApprovalStatus, CreatedBy) VALUES (@pm, @p2, 1, '2026-01-01', 1, 1);" | Out-Null
    $ids = @{}
    foreach ($line in (Sql "SELECT CONCAT(N'p:', c.Abbreviation, N'=', p.Id) FROM dbo.CongregationPresence p INNER JOIN dbo.Congregation c ON c.Id = p.CongregationId WHERE c.Name LIKE N'$tag%'
                           UNION ALL SELECT CONCAT(N'a=', a.Id) FROM dbo.CongregationAssignment a INNER JOIN dbo.CongregationMember m ON m.Id = a.MemberId INNER JOIN dbo.ReligiousPerson r ON r.Id = m.ReligiousPersonId WHERE r.Email = N'brother$suffix'
                           UNION ALL SELECT CONCAT(N'm=', m.Id) FROM dbo.CongregationMember m INNER JOIN dbo.ReligiousPerson r ON r.Id = m.ReligiousPersonId WHERE r.Email = N'brother$suffix'
                           UNION ALL SELECT CONCAT(N'l=', l.Id) FROM dbo.CongregationParish l INNER JOIN dbo.Parish pa ON pa.Id = l.ParishId WHERE pa.Code = N'ZZRC8E2'
                           UNION ALL SELECT CONCAT(N'pa1=', pa.Id) FROM dbo.Parish pa WHERE pa.Code = N'ZZRC8E1'
                           UNION ALL SELECT CONCAT(N'u=', u.Id) FROM dbo.UserDetails u WHERE u.Email = N'provincial$suffix';")) {
        if ($line -match '^(.+)=(\d+)$') { $ids[$Matches[1]] = [int]$Matches[2] }
    }
    $pm = $ids['p:ZR8M']; $pw = $ids['p:ZR8W']; $aId = $ids['a']; $lId = $ids['l']; $mId = $ids['m']; $parish1 = $ids['pa1']; $portalUser = $ids['u']

    $tokenA = (Call 'POST' 'Authentication/SignIn' @{ email = "admina$suffix"; password = $password }).Json.resultData.token
    $tokenB = (Call 'POST' 'Authentication/SignIn' @{ email = "adminb$suffix"; password = $password }).Json.resultData.token
    Check 'T0' 'The two diocese administrators sign in; the seed has a Pending assignment and a Pending parish link' ([bool]$tokenA -and [bool]$tokenB -and $aId -gt 0 -and $lId -gt 0) "a=$aId l=$lId"

    # --- T1 the inbox ---
    $list = Call 'GET' 'MenCongregationApproval/GetApprovals?approvalStatus=1' $null $tokenA
    $items = @($list.Json.resultData.items)
    Check 'T1a' 'Approvals list, Pending: the assignment and the link of the men congregation' ($list.Status -eq 200 -and $list.Json.resultData.totalCount -eq 2 -and @($items | Where-Object { $_.itemKind -eq 1 -and $_.id -eq $aId -and $_.placeName -eq 'Zzrc8e Parish One' -and $_.lastName -eq 'Zzrc8e Brother' }).Count -eq 1) "status=$($list.Status) total=$($list.Json.resultData.totalCount)"
    $tab = Call 'GET' "MenCongregationApproval/GetApprovals?presenceId=$pm&itemKind=2" $null $tokenA
    $search = Call 'GET' 'MenCongregationApproval/GetApprovals?search=Zzrc8e%20Brother' $null $tokenA
    Check 'T1b' 'Approvals tab of the congregation, kind Parish Link: 1; search by member: 1' ($tab.Status -eq 200 -and $tab.Json.resultData.totalCount -eq 1 -and $search.Json.resultData.totalCount -eq 1) "tab=$($tab.Json.resultData.totalCount) search=$($search.Json.resultData.totalCount)"
    $women = Call 'GET' 'WomenCongregationApproval/GetApprovals' $null $tokenA
    $wGet = Call 'GET' "WomenCongregationApproval/GetApproval?itemKind=1&id=$aId" $null $tokenA
    Check 'T1c' 'The Women controller sees no men item (list 0, get 404)' ($women.Status -eq 200 -and $women.Json.resultData.totalCount -eq 0 -and $wGet.Status -eq 404) "list=$($women.Json.resultData.totalCount) get=$($wGet.Status)"
    $badQuery = Call 'GET' 'MenCongregationApproval/GetApprovals?approvalStatus=9' $null $tokenA
    Check 'T1d' 'An invalid status filter 400' ($badQuery.Status -eq 400) "status=$($badQuery.Status)"
    $counts = Call 'GET' 'MenCongregationApproval/GetPendingCounts' $null $tokenA
    Check 'T2' 'Pending counts: 2 for the men congregation' ($counts.Status -eq 200 -and @($counts.Json.resultData | Where-Object { $_.presenceId -eq $pm -and $_.pendingCount -eq 2 }).Count -eq 1) "status=$($counts.Status)"
    $get = Call 'GET' "MenCongregationApproval/GetApproval?itemKind=1&id=$aId" $null $tokenA
    Check 'T3' 'Get the assignment item: parish, role, Pending' ($get.Status -eq 200 -and $get.Json.resultData.placeName -eq 'Zzrc8e Parish One' -and $get.Json.resultData.approvalStatus -eq 1 -and [bool]$get.Json.resultData.roleName) "status=$($get.Status)"

    # --- T4 approve, T5 decline ---
    $roApprove = Call 'PUT' 'MenCongregationApproval/ApproveItem' @{ itemKind = 1; id = $aId } $tokenB
    $anon = Call 'PUT' 'MenCongregationApproval/ApproveItem' @{ itemKind = 1; id = $aId }
    Check 'T4a' 'Read Only on 71: approve 403; anonymous 401' ($roApprove.Status -eq 403 -and $anon.Status -eq 401) "ro=$($roApprove.Status) anon=$($anon.Status)"
    $approve = Call 'PUT' 'MenCongregationApproval/ApproveItem' @{ itemKind = 1; id = $aId; approvalNote = 'Welcome to the parish.' } $tokenA
    $again = Call 'PUT' 'MenCongregationApproval/ApproveItem' @{ itemKind = 1; id = $aId } $tokenA
    $row = Sql "SELECT CONCAT(ApprovalStatus, N'|', ApprovalNote, N'|', CASE WHEN ApprovedBy IS NOT NULL AND ApprovedAt IS NOT NULL THEN 1 ELSE 0 END) FROM dbo.CongregationAssignment WHERE Id = $aId" | Select-Object -Last 1
    Check 'T4b' 'Approve 200 "Approved Successfully." (status 2, note, by, at); again 409 "This Item Is No Longer Pending."' ($approve.Status -eq 200 -and $approve.Json.statusMessage -eq 'Approved Successfully.' -and $row -eq '2|Welcome to the parish.|1' -and $again.Status -eq 409 -and $again.Json.statusMessage -eq 'This Item Is No Longer Pending.') "approve=$($approve.Status) row=$row again=$($again.Status)"
    $noNote = Call 'PUT' 'MenCongregationApproval/DeclineItem' @{ itemKind = 2; id = $lId } $tokenA
    $decline = Call 'PUT' 'MenCongregationApproval/DeclineItem' @{ itemKind = 2; id = $lId; approvalNote = 'Another congregation serves there.' } $tokenA
    $lrow = Sql "SELECT CONCAT(ApprovalStatus, N'|', IsDeleted) FROM dbo.CongregationParish WHERE Id = $lId" | Select-Object -Last 1
    Check 'T5' 'Decline without a note 400; with a note 200 "Declined Successfully." (status 3, row kept)' ($noNote.Status -eq 400 -and $decline.Status -eq 200 -and $decline.Json.statusMessage -eq 'Declined Successfully.' -and $lrow -eq '3|0') "noNote=$($noNote.Status) decline=$($decline.Status) row=$lrow"
    $plinks = Call 'GET' "MenCongregationParish/GetParishes?presenceId=$pm" $null $tokenA
    $plink = @($plinks.Json.resultData.items | Where-Object { $_.id -eq $lId })[0]
    $assigns = Call 'GET' "MenCongregationAssignment/GetAssignments?presenceId=$pm" $null $tokenA
    $assign = @($assigns.Json.resultData.items | Where-Object { $_.id -eq $aId })[0]
    Check 'T5b' 'Diocese lists show the approval: the declined link is ended (approvalStatus 3, endedOn set), the approved assignment approvalStatus 2' ($plink.approvalStatus -eq 3 -and [bool]$plink.endedOn -and $plink.approvalNote -eq 'Another congregation serves there.' -and $assign.approvalStatus -eq 2) "link=$($plink.approvalStatus)/$($plink.endedOn) assignment=$($assign.approvalStatus)"
    $after = Call 'GET' 'MenCongregationApproval/GetPendingCounts' $null $tokenA
    Check 'T6' 'No pending item left' ($after.Status -eq 200 -and @($after.Json.resultData | Where-Object { $_.presenceId -eq $pm }).Count -eq 0) ''

    # --- T7 read-only switch ---
    $sw0 = Call 'GET' "MenCongregationApproval/GetPortalManaged?presenceId=$pm" $null $tokenA
    $house0 = Call 'POST' 'MenCongregationHouse/SaveHouse' @{ presenceId = $pm; name = 'Zzrc8e House Before'; houseTypeId = 1; isActive = $true } $tokenA
    Check 'T7a' 'No portal user: switch off; the diocese adds a house (201)' ($sw0.Status -eq 200 -and $sw0.Json.resultData.isPortalManaged -eq $false -and $house0.Status -eq 201) "switch=$($sw0.Json.resultData.isPortalManaged) house=$($house0.Status)"
    Sql "INSERT INTO dbo.CongregationUser (UserId, CongregationId, PortalRole, IsActive) SELECT $portalUser, c.Id, 1, 1 FROM dbo.Congregation c WHERE c.Abbreviation = N'ZR8M' AND c.Name LIKE N'$tag%';" | Out-Null
    $sw1 = Call 'GET' "MenCongregationApproval/GetPortalManaged?presenceId=$pm" $null $tokenA
    $house1 = Call 'POST' 'MenCongregationHouse/SaveHouse' @{ presenceId = $pm; name = 'Zzrc8e House After'; houseTypeId = 1; isActive = $true } $tokenA
    $delHouse = Call 'DELETE' "MenCongregationHouse/DeleteHouse?id=$([int]$house0.Json.resultData)" $null $tokenA
    $delAssign = Call 'DELETE' "MenCongregationAssignment/DeleteAssignment?id=$aId" $null $tokenA
    $readMembers = Call 'GET' "MenCongregationMember/GetMembers?presenceId=$pm" $null $tokenA
    $msg = 'This Congregation Manages These Records In Its Portal.'
    Check 'T7b' 'Active Provincial: switch on; add house, delete house, delete assignment 409 with the message; members still read 200' ($sw1.Json.resultData.isPortalManaged -eq $true -and $house1.Status -eq 409 -and $house1.Json.statusMessage -eq $msg -and $delHouse.Status -eq 409 -and $delAssign.Status -eq 409 -and $readMembers.Status -eq 200) "switch=$($sw1.Json.resultData.isPortalManaged) add=$($house1.Status) delHouse=$($delHouse.Status) delAssign=$($delAssign.Status) read=$($readMembers.Status)"
    $link = Call 'POST' 'MenCongregationParish/SaveParish' @{ presenceId = $pm; parishId = $parish1; linkKind = 1; startedOn = '2026-02-01' } $tokenA
    $other = Call 'GET' "WomenCongregationApproval/GetPortalManaged?presenceId=$pw" $null $tokenA
    Check 'T7c' 'The diocese keeps its own items: a parish link is saved (201); the women congregation (no portal user) stays editable' ($link.Status -eq 201 -and $other.Json.resultData.isPortalManaged -eq $false) "link=$($link.Status) women=$($other.Json.resultData.isPortalManaged)"
    Sql "UPDATE dbo.CongregationUser SET IsActive = 0 WHERE UserId = $portalUser;" | Out-Null
    $sw2 = Call 'GET' "MenCongregationApproval/GetPortalManaged?presenceId=$pm" $null $tokenA
    $house2 = Call 'POST' 'MenCongregationHouse/SaveHouse' @{ presenceId = $pm; name = 'Zzrc8e House Again'; houseTypeId = 1; isActive = $true } $tokenA
    Check 'T7d' 'The portal account deactivated: switch off, the diocese writes again (201)' ($sw2.Json.resultData.isPortalManaged -eq $false -and $house2.Status -eq 201) "switch=$($sw2.Json.resultData.isPortalManaged) house=$($house2.Status)"
    $swOther = Call 'GET' "MenCongregationApproval/GetPortalManaged?presenceId=$pw" $null $tokenA
    Check 'T7e' 'The switch of a presence of the other type: 404' ($swOther.Status -eq 404) "status=$($swOther.Status)"
}
finally {
    Sql $cleanup | Out-Null
    $left = (Sql "SELECT (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'$tag%') + (SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'$tag%') + (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email LIKE N'%$suffix') + (SELECT COUNT(1) FROM dbo.ReligiousPerson WHERE Email LIKE N'%$suffix')" | Select-Object -Last 1)
    Write-Output "Rows left after cleanup: $left"
}

$failed = @($results | Where-Object { -not $_.Ok }).Count
Write-Output ''
Write-Output ('{0} cases, {1} passed, {2} failed' -f $results.Count, ($results.Count - $failed), $failed)
exit $failed
