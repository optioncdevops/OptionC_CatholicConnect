# End-to-end checks of phase IN0 (Institutions: the institution register of the Diocese portal, menu 73) against a RUNNING Diocese API on the development database. Read
# .claude/phases/Institution/phase-0-register-and-diocese/TEST.md for the case list.
#
# Prerequisites: the Diocese API is running (dotnet run --project Source/Backend/src/Services/Diocese/CatholicConnect.Diocese.API --launch-profile http); scripts 604 to 611 are
# applied. No account or password of the system is needed: the script creates two fictional dioceses with one temporary administrator (role 1) each (diocese A: Read/Write on
# feature 73; diocese B: Read Only on 73), two parishes in A and one in B, one parish-owned institution in A (seeded in SQL: the parish portal adds them from phase IN1), and
# removes every row it made at the end, whatever the result. The import upload needs a real workbook and is a manual case of TEST.md; the template download is checked here.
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
        return @{ Status = [int]$r.StatusCode; Raw = $r.Content; Json = $json; Type = $r.Headers['Content-Type'] }
    }
    catch {
        $resp = $_.Exception.Response
        if ($null -eq $resp) { throw }
        $reader = New-Object System.IO.StreamReader($resp.GetResponseStream())
        $raw = $reader.ReadToEnd()
        $json = $null
        try { $json = $raw | ConvertFrom-Json } catch { }
        return @{ Status = [int]$resp.StatusCode; Raw = $raw; Json = $json; Type = '' }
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

$suffix = '@e2e-in0.catholicconnect.local'
$tag = 'ZZ E2E IN0'
$password = 'E2e#In0' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'a1'
$today = (Get-Date).ToString('yyyy-MM-dd')
$future = (Get-Date).AddDays(30).ToString('yyyy-MM-dd')
$cleanup = "DELETE ip FROM dbo.InstitutionParish ip INNER JOIN dbo.Institution i ON i.Id = ip.InstitutionId INNER JOIN dbo.Diocese d ON d.Id = i.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE s FROM dbo.InstitutionStaff s INNER JOIN dbo.Institution i ON i.Id = s.InstitutionId INNER JOIN dbo.Diocese d ON d.Id = i.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE r FROM Institution.JobRole r INNER JOIN dbo.Institution i ON i.Id = r.InstitutionId INNER JOIN dbo.Diocese d ON d.Id = i.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE i FROM dbo.Institution i INNER JOIN dbo.Diocese d ON d.Id = i.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE ur FROM dbo.UserRole ur INNER JOIN dbo.UserDetails u ON u.Id = ur.UserId WHERE u.Email LIKE N'%$suffix';
            DELETE FROM dbo.UserDetails WHERE Email LIKE N'%$suffix';
            DELETE pa FROM dbo.Parish pa INNER JOIN dbo.Diocese d ON d.Id = pa.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE mr FROM Diocese.ModuleRight mr INNER JOIN dbo.Diocese d ON d.Id = mr.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE FROM dbo.Diocese WHERE Name LIKE N'$tag%';"

try {
    Sql $cleanup | Out-Null
    Sql "DECLARE @country int = (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 ORDER BY Id);
         INSERT INTO dbo.Diocese (Name, CountryId) VALUES (N'$tag A', @country), (N'$tag B', @country);
         DECLARE @a int = (SELECT Id FROM dbo.Diocese WHERE Name = N'$tag A'), @b int = (SELECT Id FROM dbo.Diocese WHERE Name = N'$tag B');
         INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
         VALUES (@a, N'ZZIN0E1', N'Zzin0e Parish One', N'Patron', '2000-01-01', '2000-01-01', N'Line', N'One Town', N'00001', @country, N'0000000000'),
                (@a, N'ZZIN0E2', N'Zzin0e Parish Two', N'Patron', '2000-01-01', '2000-01-01', N'Line', N'Two Town', N'00002', @country, N'0000000000'),
                (@b, N'ZZIN0E3', N'Zzin0e Parish Other', N'Patron', '2000-01-01', '2000-01-01', N'Line', N'Other Town', N'00003', @country, N'0000000000');
         DECLARE @p1 int = (SELECT Id FROM dbo.Parish WHERE Code = N'ZZIN0E1' AND DioceseId = @a);
         DECLARE @pw varbinary(512);
         EXEC dbo.usp_Password_Encrypt @Password = N'$password', @PasswordEncrypted = @pw OUTPUT;
         INSERT INTO dbo.UserDetails (Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, DioceseId, HasDiocesePortalAccess) VALUES
         (N'admina$suffix', @pw, N'Admin', N'A', 1, @a, 1), (N'adminb$suffix', @pw, N'Admin', N'B', 1, @b, 1);
         INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight) VALUES (@a, 1, 73, 1), (@b, 1, 73, 2);
         INSERT INTO dbo.Institution (InstitutionTypeId, Name, Code, SponsorKind, DioceseId, SponsorParishId, LocatedInParishId, EstablishedOn, CreatedBy)
         VALUES ((SELECT TOP (1) Id FROM dbo.InstitutionType WHERE IsActive = 1 ORDER BY SortOrder, Id), N'Zzin0e Parish School', N'ZZPS', 2, @a, @p1, @p1, '1990-09-01', 1);" | Out-Null
    $ids = @{}
    foreach ($line in (Sql "SELECT CONCAT(N'pa:', pa.Code, N'=', pa.Id) FROM dbo.Parish pa WHERE pa.Code LIKE N'ZZIN0E%'
                           UNION ALL SELECT CONCAT(N'i:', i.Code, N'=', i.Id) FROM dbo.Institution i WHERE i.Code = N'ZZPS' AND i.Name LIKE N'Zzin0e%';")) {
        if ($line -match '^(.+)=(\d+)$') { $ids[$Matches[1]] = [int]$Matches[2] }
    }
    $parish1 = $ids['pa:ZZIN0E1']; $parish2 = $ids['pa:ZZIN0E2']; $parishOther = $ids['pa:ZZIN0E3']; $parishOwned = $ids['i:ZZPS']

    $tokenA = (Call 'POST' 'Authentication/SignIn' @{ email = "admina$suffix"; password = $password }).Json.resultData.token
    $tokenB = (Call 'POST' 'Authentication/SignIn' @{ email = "adminb$suffix"; password = $password }).Json.resultData.token
    Check 'T0' 'The two diocese administrators sign in' ([bool]$tokenA -and [bool]$tokenB) ''

    # --- T1 options ---
    $opt = Call 'GET' 'Institution/GetInstitutionOptions' $null $tokenA
    $types = @($opt.Json.resultData.types)
    $typeId = $types[0].id
    Check 'T1' 'Options: 14 active types (no Seminary), the 2 parishes of diocese A, 10 role categories, 6 document types' ($opt.Status -eq 200 -and $types.Count -eq 14 -and -not ($types.name -contains 'Seminary') -and @($opt.Json.resultData.parishes).Count -eq 2 -and @($opt.Json.resultData.roleCategories).Count -eq 10 -and @($opt.Json.resultData.documentTypes).Count -eq 6) "types=$($types.Count) parishes=$(@($opt.Json.resultData.parishes).Count)"

    # --- T2 add ---
    $add = Call 'POST' 'Institution/SaveInstitution' @{ name = "Zzin0e Saint Mary's School"; code = 'ZZSM'; institutionTypeId = $typeId; sponsorKind = 1; locatedInParishId = $parish1; establishedOn = '1961-09-01'; adminFirstName = 'Helen'; adminLastName = 'Zzward'; adminEmail = "hward$suffix" } $tokenA
    $sm = $add.Json.resultData
    Check 'T2a' 'Add a diocesan institution with its first Admin: 201 Saved Successfully.' ($add.Status -eq 201 -and $add.Json.statusMessage -eq 'Saved Successfully.' -and $sm -gt 0) "status=$($add.Status) id=$sm"
    $roles = Sql "SELECT CONCAT((SELECT COUNT(1) FROM Institution.JobRole WHERE InstitutionId = $sm AND IsDeleted = 0), '|', (SELECT COUNT(1) FROM dbo.InstitutionStaff WHERE InstitutionId = $sm AND IsPortalAdmin = 1 AND DateTo IS NULL))" | Select-Object -Last 1
    $parts = $roles -split '\|'
    Check 'T2b' 'The starter job roles of the type are copied and the Admin is one current staff row' ([int]$parts[0] -gt 0 -and [int]$parts[1] -eq 1) "jobRoles=$($parts[0]) admins=$($parts[1])"
    $dup = Call 'POST' 'Institution/SaveInstitution' @{ name = "Zzin0e Saint Mary's School"; institutionTypeId = $typeId; sponsorKind = 1 } $tokenA
    Check 'T2c' 'The same name again: 409 with the catalog message' ($dup.Status -eq 409 -and $dup.Json.statusMessage -eq 'An Institution With This Name Already Exists In This Diocese.') "status=$($dup.Status)"
    $noRec = Call 'POST' 'Institution/SaveInstitution' @{ name = 'Zzin0e Mercy Hospital'; institutionTypeId = $typeId; sponsorKind = 4 } $tokenA
    $kind2 = Call 'POST' 'Institution/SaveInstitution' @{ name = 'Zzin0e Kind Two'; institutionTypeId = $typeId; sponsorKind = 2 } $tokenA
    $noNames = Call 'POST' 'Institution/SaveInstitution' @{ name = 'Zzin0e No Names'; institutionTypeId = $typeId; sponsorKind = 1; adminEmail = "x$suffix" } $tokenA
    Check 'T2d' 'Refused by the validator (400): Independent Catholic without recognition date, owner kind 2, Admin e-mail without names' ($noRec.Status -eq 400 -and $kind2.Status -eq 400 -and $noNames.Status -eq 400) "noRec=$($noRec.Status) kind2=$($kind2.Status) noNames=$($noNames.Status)"
    $otherParish = Call 'POST' 'Institution/SaveInstitution' @{ name = 'Zzin0e Wrong Parish'; institutionTypeId = $typeId; sponsorKind = 1; locatedInParishId = $parishOther } $tokenA
    Check 'T2e' 'A parish of another diocese: 422' ($otherParish.Status -eq 422 -and $otherParish.Json.statusMessage -eq 'The Selected Parish Is Not Valid For This Diocese.') "status=$($otherParish.Status)"
    $ind = Call 'POST' 'Institution/SaveInstitution' @{ name = 'Zzin0e Mercy Hospital'; institutionTypeId = $typeId; sponsorKind = 4; catholicRecognitionOn = '2019-03-15' } $tokenA
    $mercy = $ind.Json.resultData
    Check 'T2f' 'An Independent Catholic institution with its recognition date, without an Admin: 201' ($ind.Status -eq 201 -and $mercy -gt 0) "status=$($ind.Status)"

    # --- T3 similar names (IN26) ---
    $sim = Call 'GET' 'Institution/GetSimilarInstitutions?name=Zzin0e%20St%20Marys%20School' $null $tokenA
    $simExact = Call 'GET' ('Institution/GetSimilarInstitutions?name=' + [Uri]::EscapeDataString("Zzin0e Saint Mary's School")) $null $tokenA
    $simSelf = Call 'GET' ('Institution/GetSimilarInstitutions?name=' + [Uri]::EscapeDataString("Zzin0e Saint Mary's School") + "&id=$sm") $null $tokenA
    Check 'T3' 'Similar names: "St Marys" finds "Saint Mary''s" (not exact); the same name is exact; the edited institution is left out' ($sim.Status -eq 200 -and @($sim.Json.resultData | Where-Object { $_.id -eq $sm -and -not $_.isExact }).Count -eq 1 -and @($simExact.Json.resultData | Where-Object { $_.id -eq $sm -and $_.isExact }).Count -eq 1 -and @($simSelf.Json.resultData | Where-Object { $_.id -eq $sm }).Count -eq 0) "sim=$(@($sim.Json.resultData).Count)"

    # --- T4 list ---
    $all = Call 'GET' 'Institution/GetInstitutions?pageNumber=1&pageSize=10' $null $tokenA
    $parishOnly = Call 'GET' 'Institution/GetInstitutions?sponsorKind=2' $null $tokenA
    $search = Call 'GET' 'Institution/GetInstitutions?search=ZZSM' $null $tokenA
    $sorted = Call 'GET' 'Institution/GetInstitutions?sortBy=owner&sortDescending=true' $null $tokenA
    $badSort = Call 'GET' 'Institution/GetInstitutions?sortBy=code' $null $tokenA
    $row = @($all.Json.resultData.items | Where-Object { $_.id -eq $sm })[0]
    $rowP = @($all.Json.resultData.items | Where-Object { $_.id -eq $parishOwned })[0]
    Check 'T4a' 'List: 3 institutions of diocese A; the diocese one editable with its Admin; the parish-owned one read only' ($all.Status -eq 200 -and $all.Json.resultData.totalCount -eq 3 -and $row.canEdit -and $row.adminName -eq 'Helen Zzward' -and $row.staffCount -eq 1 -and -not $rowP.canEdit) "total=$($all.Json.resultData.totalCount)"
    Check 'T4b' 'List: owner filter, code prefix search, owner sort; an unknown sort column 400' ($parishOnly.Json.resultData.totalCount -eq 1 -and $search.Json.resultData.totalCount -eq 1 -and $sorted.Status -eq 200 -and $badSort.Status -eq 400) "parish=$($parishOnly.Json.resultData.totalCount) search=$($search.Json.resultData.totalCount) bad=$($badSort.Status)"

    # --- T5 get and update ---
    $get = Call 'GET' "Institution/GetInstitution?id=$sm" $null $tokenA
    Check 'T5a' 'Get: the owner fields, CanEdit and the counts' ($get.Status -eq 200 -and $get.Json.resultData.name -eq "Zzin0e Saint Mary's School" -and $get.Json.resultData.canEdit -and $get.Json.resultData.staffCount -eq 1) "status=$($get.Status)"
    $upd = Call 'PUT' 'Institution/UpdateInstitution' @{ id = $sm; name = "Zzin0e Saint Mary's High School"; code = 'ZZSM'; institutionTypeId = $typeId; sponsorKind = 1; locatedInParishId = $parish2; establishedOn = '1961-09-01' } $tokenA
    $updP = Call 'PUT' 'Institution/UpdateInstitution' @{ id = $parishOwned; name = 'Zzin0e Parish School'; institutionTypeId = $typeId; sponsorKind = 1 } $tokenA
    Check 'T5b' 'Update the owner fields: 200 Updated Successfully.; a parish-owned institution: 403' ($upd.Status -eq 200 -and $upd.Json.statusMessage -eq 'Updated Successfully.' -and $updP.Status -eq 403) "upd=$($upd.Status) parish=$($updP.Status)"
    $admins = Call 'GET' "Institution/GetInstitutionAdministrators?id=$sm" $null $tokenA
    Check 'T5c' 'Administrators: Helen, no account yet (phase IN2)' ($admins.Status -eq 200 -and @($admins.Json.resultData).Count -eq 1 -and -not @($admins.Json.resultData)[0].hasAccount) "count=$(@($admins.Json.resultData).Count)"

    # --- T6 supporting parishes ---
    $sp = Call 'POST' 'InstitutionParish/SaveSupportingParish' @{ institutionId = $sm; parishId = $parish1; startedOn = '2020-01-01' } $tokenA
    $spDup = Call 'POST' 'InstitutionParish/SaveSupportingParish' @{ institutionId = $sm; parishId = $parish1; startedOn = '2021-01-01' } $tokenA
    $spOther = Call 'POST' 'InstitutionParish/SaveSupportingParish' @{ institutionId = $sm; parishId = $parishOther; startedOn = '2021-01-01' } $tokenA
    $spOwned = Call 'POST' 'InstitutionParish/SaveSupportingParish' @{ institutionId = $parishOwned; parishId = $parish2; startedOn = '2021-01-01' } $tokenA
    Check 'T6a' 'Supporting parish: add 201; the same open link 409; a parish of another diocese 422; on a parish-owned institution 403' ($sp.Status -eq 201 -and $spDup.Status -eq 409 -and $spOther.Status -eq 422 -and $spOwned.Status -eq 403) "add=$($sp.Status) dup=$($spDup.Status) other=$($spOther.Status) owned=$($spOwned.Status)"
    $link = $sp.Json.resultData
    $endEarly = Call 'PUT' 'InstitutionParish/EndSupportingParish' @{ id = $link; endedOn = '2019-01-01' } $tokenA
    $end = Call 'PUT' 'InstitutionParish/EndSupportingParish' @{ id = $link; endedOn = $today } $tokenA
    $list = Call 'GET' "InstitutionParish/GetSupportingParishes?institutionId=$sm" $null $tokenA
    $del = Call 'DELETE' "InstitutionParish/DeleteSupportingParish?id=$link" $null $tokenA
    Check 'T6b' 'End before the start 400; end 200 Ended Successfully.; listed as not current; delete 200' ($endEarly.Status -eq 400 -and $end.Status -eq 200 -and $end.Json.statusMessage -eq 'Ended Successfully.' -and -not @($list.Json.resultData)[0].isCurrent -and $del.Status -eq 200) "early=$($endEarly.Status) end=$($end.Status) del=$($del.Status)"

    # --- T7 close and reopen (IN21) ---
    $closeFuture = Call 'PUT' 'Institution/CloseInstitution' @{ id = $mercy; closedOn = $future } $tokenA
    $close = Call 'PUT' 'Institution/CloseInstitution' @{ id = $mercy; closedOn = $today; closedReason = 'Merged' } $tokenA
    $closeAgain = Call 'PUT' 'Institution/CloseInstitution' @{ id = $mercy; closedOn = $today } $tokenA
    $reopen = Call 'PUT' "Institution/ReopenInstitution?id=$mercy" $null $tokenA
    $reopenAgain = Call 'PUT' "Institution/ReopenInstitution?id=$mercy" $null $tokenA
    Check 'T7' 'Close in the future 400; close 200 Closed Successfully.; again 409; reopen 200 Reopened Successfully.; again 409' ($closeFuture.Status -eq 400 -and $close.Status -eq 200 -and $close.Json.statusMessage -eq 'Closed Successfully.' -and $closeAgain.Status -eq 409 -and $reopen.Status -eq 200 -and $reopen.Json.statusMessage -eq 'Reopened Successfully.' -and $reopenAgain.Status -eq 409) "future=$($closeFuture.Status) close=$($close.Status) again=$($closeAgain.Status) reopen=$($reopen.Status) again=$($reopenAgain.Status)"

    # --- T8 delete ---
    $delP = Call 'DELETE' "Institution/DeleteInstitution?id=$parishOwned" $null $tokenA
    $delS = Call 'DELETE' "Institution/DeleteInstitution?id=$sm" $null $tokenA
    $after = Call 'GET' "Institution/GetInstitution?id=$sm" $null $tokenA
    Check 'T8' 'Delete: a parish-owned institution 403; an institution whose only staff is its Admin 200; then not found 404' ($delP.Status -eq 403 -and $delS.Status -eq 200 -and $after.Status -eq 404) "parish=$($delP.Status) del=$($delS.Status) after=$($after.Status)"

    # --- T9 import template ---
    $tpl = Call 'GET' 'InstitutionImport/GetInstitutionTemplate' $null $tokenA
    Check 'T9' 'Import template: 200 with an .xlsx workbook' ($tpl.Status -eq 200 -and $tpl.Type -like '*spreadsheetml*') "status=$($tpl.Status)"

    # --- T10 security ---
    $anon = Call 'GET' 'Institution/GetInstitutions'
    $bRead = Call 'GET' "Institution/GetInstitution?id=$mercy" $null $tokenB
    $bList = Call 'GET' 'Institution/GetInstitutions' $null $tokenB
    $bWrite = Call 'POST' 'Institution/SaveInstitution' @{ name = 'Zzin0e Nope'; institutionTypeId = $typeId; sponsorKind = 1 } $tokenB
    Check 'T10' 'Anonymous 401; diocese B (Read Only) reads its own empty list, not diocese A''s institution (404), and cannot write (403)' ($anon.Status -eq 401 -and $bList.Status -eq 200 -and $bList.Json.resultData.totalCount -eq 0 -and $bRead.Status -eq 404 -and $bWrite.Status -eq 403) "anon=$($anon.Status) bRead=$($bRead.Status) bWrite=$($bWrite.Status)"
}
finally {
    Sql $cleanup | Out-Null
    $left = (Sql "SELECT (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'$tag%') + (SELECT COUNT(1) FROM dbo.Institution WHERE Name LIKE N'Zzin0e%') + (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email LIKE N'%$suffix') + (SELECT COUNT(1) FROM dbo.InstitutionStaff WHERE Email LIKE N'%$suffix')" | Select-Object -Last 1)
    Write-Output "Rows left after cleanup: $left"
}

$failed = @($results | Where-Object { -not $_.Ok }).Count
Write-Output ''
Write-Output ('{0} cases, {1} passed, {2} failed' -f $results.Count, ($results.Count - $failed), $failed)
exit $failed
