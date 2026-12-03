# End-to-end checks of phase RC0 part B (the Diocese side: Religious Men / Women Congregations, Add Congregation from the master, Request New Congregation,
# My Requests, Withdraw) against a RUNNING Diocese API (and, for case T16d, a running ParishAcutis API) and the development database. Read
# .claude/phases/ReligiousCongregation/phase-0-master-and-requests/TEST.md for the case list (T8, T9, T13, T14, T15, T16 Diocese part).
#
# Prerequisites: the Diocese API is running (dotnet run --project Source/Backend/src/Services/Diocese/CatholicConnect.Diocese.API --launch-profile http), for
# T16d also the ParishAcutis API; scripts 460 to 466 are applied. No account or password of the system is needed: the script creates two fictional dioceses, one
# temporary diocese administrator (role 1) in each (a random password made in the script, stored through dbo.usp_Password_Encrypt), their rights on features 71
# and 72 (diocese A: Read/Write on both; diocese B: Read Only on 71, none on 72), two fictional masters of each type with provinces, and removes every row it
# made at the end, whatever the result.
# Secrets are never written in this file: the database comes from the environment of the shell that runs it.
#   $env:SQLCMDSERVER, $env:SQLCMDDBNAME, and for a SQL login $env:SQLCMDUSER, $env:SQLCMDPASSWORD
# Optional: $env:DIOCESE_API_BASE (default http://localhost:5083/api/v1), $env:ACUTIS_API_BASE (default http://localhost:5081/api/v1)
# Result: one line per case (PASS / FAIL) and a count; the exit code is the number of failures.

$ErrorActionPreference = 'Stop'
$base = if ($env:DIOCESE_API_BASE) { $env:DIOCESE_API_BASE } else { 'http://localhost:5083/api/v1' }
$acutis = if ($env:ACUTIS_API_BASE) { $env:ACUTIS_API_BASE } else { 'http://localhost:5081/api/v1' }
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

function Check([string]$Id, [string]$Case, [bool]$Ok, [string]$Detail = '') {
    $results.Add([pscustomobject]@{ Id = $Id; Case = $Case; Ok = $Ok; Detail = $Detail })
    $mark = if ($Ok) { 'PASS' } else { 'FAIL' }
    Write-Output ('{0}  {1}  {2}  {3}' -f $mark, $Id, $Case, $Detail)
}

function Sql([string]$Query) {
    & sqlcmd -C -I -b -h -1 -W -Q "SET NOCOUNT ON; $Query"
}

$suffix = '@e2e-rc0b.catholicconnect.local'
$tag = 'ZZ E2E RC0B'
$password = 'E2e#Rc0b' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'a1'
$cleanup = "DELETE p FROM dbo.CongregationPresence p INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE p FROM dbo.CongregationPresence p INNER JOIN dbo.Congregation c ON c.Id = p.CongregationId WHERE c.Name LIKE N'$tag%';
            DELETE r FROM dbo.CongregationRequest r INNER JOIN dbo.Diocese d ON d.Id = r.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE v FROM dbo.CongregationProvince v INNER JOIN dbo.Congregation c ON c.Id = v.CongregationId WHERE c.Name LIKE N'$tag%';
            DELETE FROM dbo.Congregation WHERE Name LIKE N'$tag%';
            DELETE FROM dbo.UserDetails WHERE Email LIKE N'%$suffix';
            DELETE mr FROM Diocese.ModuleRight mr INNER JOIN dbo.Diocese d ON d.Id = mr.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE FROM dbo.Diocese WHERE Name LIKE N'$tag%';"

try {
    Sql $cleanup | Out-Null
    Sql "INSERT INTO dbo.Diocese (Name) VALUES (N'$tag A'), (N'$tag B');
         DECLARE @a int = (SELECT Id FROM dbo.Diocese WHERE Name = N'$tag A'), @b int = (SELECT Id FROM dbo.Diocese WHERE Name = N'$tag B');
         DECLARE @pw varbinary(512);
         EXEC dbo.usp_Password_Encrypt @Password = N'$password', @PasswordEncrypted = @pw OUTPUT;
         INSERT INTO dbo.UserDetails (Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, DioceseId, HasDiocesePortalAccess) VALUES
         (N'admina$suffix', @pw, N'Admin', N'A', 1, @a, 1), (N'adminb$suffix', @pw, N'Admin', N'B', 1, @b, 1);
         INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight) VALUES (@a, 1, 71, 1), (@a, 1, 72, 1), (@b, 1, 71, 2);
         INSERT INTO dbo.Congregation (CongregationType, Name, Abbreviation, CanonicalRight, InstituteForm, IsActive, CreatedBy) VALUES
         (1, N'$tag Men One', N'ZM1', 1, 1, 1, 1), (1, N'$tag Men Two', N'ZM2', 1, 1, 1, 1), (2, N'$tag Women One', N'ZW1', 1, 1, 1, 1);
         INSERT INTO dbo.CongregationProvince (CongregationId, Name, IsActive, CreatedBy)
         SELECT Id, N'$tag Province ' + Abbreviation, 1, 1 FROM dbo.Congregation WHERE Name LIKE N'$tag%';" | Out-Null
    $ids = @{}
    foreach ($line in (Sql "SELECT CONCAT(N'c:', Abbreviation, N'=', Id) FROM dbo.Congregation WHERE Name LIKE N'$tag%'
                           UNION ALL SELECT CONCAT(N'p:', c.Abbreviation, N'=', v.Id) FROM dbo.CongregationProvince v INNER JOIN dbo.Congregation c ON c.Id = v.CongregationId WHERE c.Name LIKE N'$tag%'
                           UNION ALL SELECT CONCAT(N'd:', RIGHT(Name, 1), N'=', Id) FROM dbo.Diocese WHERE Name LIKE N'$tag%';")) {
        if ($line -match '^(.+)=(\d+)$') { $ids[$Matches[1]] = [int]$Matches[2] }
    }

    $tokenA = (Call 'POST' 'Authentication/SignIn' @{ email = "admina$suffix"; password = $password }).Json.resultData.token
    $tokenB = (Call 'POST' 'Authentication/SignIn' @{ email = "adminb$suffix"; password = $password }).Json.resultData.token
    Check 'T0' 'The two temporary diocese administrators sign in' ([bool]$tokenA -and [bool]$tokenB) ''

    # --- T16 security (Diocese part) ---
    Check 'T16d1' 'Anonymous call to a congregation endpoint answers 401' ((Call 'GET' 'MenCongregation/GetCongregations').Status -eq 401) ''
    Check 'T16d2' 'A role without the right (diocese B on Women) answers 403 on read and write' ((Call 'GET' 'WomenCongregation/GetCongregations' $null $tokenB).Status -eq 403 -and (Call 'POST' 'WomenCongregationRequest/SaveRequest' @{ name = "$tag X"; canonicalRight = 1; instituteForm = 1 } $tokenB).Status -eq 403) ''
    $roRead = Call 'GET' 'MenCongregationRequest/GetRequests' $null $tokenB
    $roWrite = Call 'POST' 'MenCongregationRequest/SaveRequest' @{ name = "$tag Read Only"; canonicalRight = 1; instituteForm = 1; isClerical = $true } $tokenB
    Check 'T16d3' 'Read Only (diocese B on Men) reads 200 but a write answers 403' ($roRead.Status -eq 200 -and $roWrite.Status -eq 403) "read=$($roRead.Status) write=$($roWrite.Status)"
    try {
        $cross = Call 'GET' 'Congregation/GetCongregations' $null $tokenA $acutis
        Check 'T16d4' 'A Diocese token on an Acutis endpoint answers 401 or 403' ($cross.Status -eq 401 -or $cross.Status -eq 403) "status=$($cross.Status)"
    }
    catch { Check 'T16d4' 'A Diocese token on an Acutis endpoint answers 401 or 403' $false "ParishAcutis API not reachable at $acutis" }

    # --- T8 send a request ---
    $req = Call 'POST' 'MenCongregationRequest/SaveRequest' @{ name = "$tag New Order"; abbreviation = 'ZNO'; provinceName = "$tag East"; website = 'https://example.org'; notes = 'E2E'; canonicalRight = 1; instituteForm = 1; isClerical = $true } $tokenA
    $rid = [int]$req.Json.resultData
    Check 'T8a' 'Send a request (Men) answers 201 "Request Sent Successfully."' ($req.Status -eq 201 -and $req.Json.statusMessage -eq 'Request Sent Successfully.' -and $rid -gt 0) "status=$($req.Status)"
    $dupReq = Call 'POST' 'MenCongregationRequest/SaveRequest' @{ name = "$tag New Order"; canonicalRight = 1; instituteForm = 1; isClerical = $true } $tokenA
    Check 'T8b' 'A second pending request of the same name answers 409' ($dupReq.Status -eq 409 -and $dupReq.Json.statusMessage -eq 'A Request For This Congregation Is Already Pending.') "status=$($dupReq.Status)"
    $badReq = Call 'POST' 'MenCongregationRequest/SaveRequest' @{ name = ''; website = 'ftp://x' } $tokenA
    Check 'T8c' 'A request without a name or with a non-http website answers 400 with the validator messages' ($badReq.Status -eq 400 -and $badReq.Raw -match 'Congregation Name Is Required' -and $badReq.Raw -match 'Valid Website') "status=$($badReq.Status)"
    $type = Sql "SELECT CONCAT(CongregationType, '|', DioceseId, '|', Status) FROM dbo.CongregationRequest WHERE Id = $rid;" | Select-Object -First 1
    Check 'T8d' 'The request is stored with the diocese of the token, the Men type and Pending' ("$type" -eq "1|$($ids['d:A'])|1") "row=$type"
    $mine = Call 'GET' "MenCongregationRequest/GetRequests?search=$([uri]::EscapeDataString($tag))" $null $tokenA
    $womenMine = Call 'GET' "WomenCongregationRequest/GetRequests?search=$([uri]::EscapeDataString($tag))" $null $tokenA
    Check 'T8e' 'My Requests lists it on the Men menu only' ($mine.Json.resultData.totalCount -eq 1 -and $mine.Json.resultData.items[0].status -eq 1 -and $womenMine.Json.resultData.totalCount -eq 0) ''

    # --- T15 another diocese cannot see or change it ---
    $otherList = Call 'GET' "MenCongregationRequest/GetRequests?search=$([uri]::EscapeDataString($tag))" $null $tokenB
    Check 'T15a' 'Diocese B does not see diocese A''s requests' ($otherList.Status -eq 200 -and $otherList.Json.resultData.totalCount -eq 0) "total=$($otherList.Json.resultData.totalCount)"

    # --- T9 withdraw ---
    $wWomen = Call 'PUT' 'WomenCongregationRequest/WithdrawRequest' @{ id = $rid } $tokenA
    Check 'T14a' 'Withdrawing a Men request through the Women menu answers 404' ($wWomen.Status -eq 404) "status=$($wWomen.Status)"
    $wd = Call 'PUT' 'MenCongregationRequest/WithdrawRequest' @{ id = $rid } $tokenA
    Check 'T9a' 'Withdraw a pending request answers 200 "Request Withdrawn Successfully."' ($wd.Status -eq 200 -and $wd.Json.statusMessage -eq 'Request Withdrawn Successfully.') "status=$($wd.Status)"
    $wd2 = Call 'PUT' 'MenCongregationRequest/WithdrawRequest' @{ id = $rid } $tokenA
    Check 'T9b' 'Withdrawing it again answers 409 "No Longer Pending"' ($wd2.Status -eq 409 -and $wd2.Json.statusMessage -eq 'This Request Is No Longer Pending.') "status=$($wd2.Status)"
    $req2 = Call 'POST' 'MenCongregationRequest/SaveRequest' @{ name = "$tag Approved Order"; canonicalRight = 1; instituteForm = 1; isClerical = $true } $tokenA
    $rid2 = [int]$req2.Json.resultData
    Sql "EXEC dbo.usp_CongregationRequest_Manage @ActionId = 3, @Id = $rid2, @UpdatedBy = 1;" | Out-Null
    $wd3 = Call 'PUT' 'MenCongregationRequest/WithdrawRequest' @{ id = $rid2 } $tokenA
    Check 'T9c' 'Withdrawing an approved request answers 409' ($wd3.Status -eq 409) "status=$($wd3.Status)"
    $req3 = Call 'POST' 'MenCongregationRequest/SaveRequest' @{ name = "$tag Approved Order"; canonicalRight = 1; instituteForm = 1; isClerical = $true } $tokenA
    Check 'T8f' 'A request for a congregation already present (approved) answers 409 "Already Added"' ($req3.Status -eq 409 -and $req3.Json.statusMessage -eq 'Congregation Already Added To The Diocese.') "status=$($req3.Status)"
    # Owner decision 2026-11-24 (scripts 483, 484): the request states the canonical right, the form and (men) Clerical Or Lay; Approve As New uses them.
    $noRight = Call 'POST' 'MenCongregationRequest/SaveRequest' @{ name = "$tag No Right"; isClerical = $true } $tokenA
    Check 'T8g' 'A request without canonical right and form answers 400 with both validator messages' ($noRight.Status -eq 400 -and $noRight.Raw -match 'Canonical Right Is Required' -and $noRight.Raw -match 'Form Is Required') "status=$($noRight.Status)"
    $menNoClerical = Call 'POST' 'MenCongregationRequest/SaveRequest' @{ name = "$tag No Clerical"; canonicalRight = 1; instituteForm = 1 } $tokenA
    Check 'T8h' 'A men request without Clerical Or Lay answers 400 "Clerical Or Lay Is Required For A Men''s Congregation."' ($menNoClerical.Status -eq 400 -and $menNoClerical.Json.statusMessage -eq "Clerical Or Lay Is Required For A Men's Congregation.") "status=$($menNoClerical.Status)"
    $womenClerical = Call 'POST' 'WomenCongregationRequest/SaveRequest' @{ name = "$tag Clerical Sisters"; canonicalRight = 1; instituteForm = 1; isClerical = $false } $tokenA
    Check 'T8i' 'A women request with Clerical Or Lay answers 400 "Clerical Or Lay Applies Only To A Men''s Congregation."' ($womenClerical.Status -eq 400 -and $womenClerical.Json.statusMessage -eq "Clerical Or Lay Applies Only To A Men's Congregation.") "status=$($womenClerical.Status)"
    $reqD = Call 'POST' 'MenCongregationRequest/SaveRequest' @{ name = "$tag Diocesan Brothers"; canonicalRight = 2; instituteForm = 2; isClerical = $false } $tokenA
    $ridD = [int]$reqD.Json.resultData
    $mineD = Call 'GET' "MenCongregationRequest/GetRequests?search=$([uri]::EscapeDataString("$tag Diocesan"))" $null $tokenA
    Check 'T8j' 'A Diocesan request is sent (201) and My Requests returns its canonical right, form and Clerical Or Lay' ($reqD.Status -eq 201 -and $ridD -gt 0 -and $mineD.Json.resultData.items[0].canonicalRight -eq 2 -and $mineD.Json.resultData.items[0].instituteForm -eq 2 -and $mineD.Json.resultData.items[0].isClerical -eq $false) "status=$($reqD.Status)"
    Sql "EXEC dbo.usp_CongregationRequest_Manage @ActionId = 3, @Id = $ridD, @UpdatedBy = 1;" | Out-Null
    $masterD = Sql "SELECT CONCAT(c.CanonicalRight, '|', c.HomeDioceseId, '|', c.InstituteForm, '|', CAST(c.IsClerical AS int)) FROM dbo.CongregationRequest r INNER JOIN dbo.Congregation c ON c.Id = r.CongregationId WHERE r.Id = $ridD;" | Select-Object -First 1
    Check 'T8k' 'Approve As New of the Diocesan request creates a Diocesan master whose Home Diocese is the requesting diocese (form 2, Lay)' ("$masterD".Trim() -eq "2|$($ids['d:A'])|2|0") "master=$masterD"
    $wdB = Call 'PUT' 'MenCongregationRequest/WithdrawRequest' @{ id = $rid2 } $tokenB
    Check 'T15b' 'Diocese B cannot withdraw diocese A''s request (403 Read Only before any lookup)' ($wdB.Status -eq 403) "status=$($wdB.Status)"

    # --- T13 add from the master ---
    $opts = Call 'GET' "MenCongregation/GetMasterOptions?search=$([uri]::EscapeDataString($tag))" $null $tokenA
    $optNames = @($opts.Json.resultData | ForEach-Object { $_.abbreviation })
    Check 'T13a' 'The master search lists the men masters not yet present (not the women one, not the approved one)' ($opts.Status -eq 200 -and ($optNames -contains 'ZM1') -and ($optNames -contains 'ZM2') -and -not ($optNames -contains 'ZW1')) "got=$($optNames -join ',')"
    $provs = Call 'GET' "MenCongregation/GetProvinceOptions?congregationId=$($ids['c:ZM1'])" $null $tokenA
    $provsOther = Call 'GET' "MenCongregation/GetProvinceOptions?congregationId=$($ids['c:ZW1'])" $null $tokenA
    Check 'T13b' 'Province options list the provinces of a men master and none of a women master on the Men menu' (@($provs.Json.resultData).Count -eq 1 -and @($provsOther.Json.resultData).Count -eq 0) ''
    $add = Call 'POST' 'MenCongregation/SaveCongregation' @{ congregationId = $ids['c:ZM1']; provinceId = $ids['p:ZM1']; arrivedOn = '2001-09-01' } $tokenA
    $pid1 = [int]$add.Json.resultData
    Check 'T13c' 'Add Congregation from the master answers 201 "Saved successfully."' ($add.Status -eq 201 -and $add.Json.statusMessage -eq 'Saved successfully.' -and $pid1 -gt 0) "status=$($add.Status)"
    $again = Call 'POST' 'MenCongregation/SaveCongregation' @{ congregationId = $ids['c:ZM1'] } $tokenA
    Check 'T13d' 'Adding it again answers 409 "Already Added"' ($again.Status -eq 409 -and $again.Json.statusMessage -eq 'Congregation Already Added To The Diocese.') "status=$($again.Status)"
    $otherType = Call 'POST' 'MenCongregation/SaveCongregation' @{ congregationId = $ids['c:ZW1'] } $tokenA
    Check 'T13e' 'Adding a women master on the Men menu answers 422' ($otherType.Status -eq 422 -and $otherType.Json.statusMessage -eq 'The Selected Congregation Is Not Available.') "status=$($otherType.Status)"
    $wrongProv = Call 'POST' 'MenCongregation/SaveCongregation' @{ congregationId = $ids['c:ZM2']; provinceId = $ids['p:ZM1'] } $tokenA
    Check 'T13f' 'A province of another congregation answers 422' ($wrongProv.Status -eq 422 -and $wrongProv.Json.statusMessage -eq 'The Selected Province Does Not Belong To The Congregation.') "status=$($wrongProv.Status)"
    $future = Call 'POST' 'MenCongregation/SaveCongregation' @{ congregationId = $ids['c:ZM2']; arrivedOn = (Get-Date).AddDays(10).ToString('yyyy-MM-dd') } $tokenA
    Check 'T13g' 'Arrived On in the future answers 400' ($future.Status -eq 400 -and $future.Raw -match 'Arrived On Cannot Be In The Future') "status=$($future.Status)"
    $list = Call 'GET' "MenCongregation/GetCongregations?search=ZM&sortBy=province&status=1" $null $tokenA
    Check 'T13h' 'The Congregations tab lists it with its province (paged, searched, filtered in SQL)' ($list.Status -eq 200 -and $list.Json.resultData.totalCount -eq 1 -and $list.Json.resultData.items[0].provinceName -eq "$tag Province ZM1") "total=$($list.Json.resultData.totalCount)"
    $wadd = Call 'POST' 'WomenCongregation/SaveCongregation' @{ congregationId = $ids['c:ZW1'] } $tokenA
    $wpid = [int]$wadd.Json.resultData
    Check 'T13i' 'Add Congregation on the Women menu answers 201' ($wadd.Status -eq 201 -and $wpid -gt 0) "status=$($wadd.Status)"

    # --- T14 the other type ---
    $menDelWomen = Call 'DELETE' "MenCongregation/DeleteCongregation?id=$wpid" $null $tokenA
    $womenList = Call 'GET' 'WomenCongregation/GetCongregations?search=Z' $null $tokenA
    Check 'T14b' 'The Men menu cannot delete a women presence (404) and the Women list shows only the women one' ($menDelWomen.Status -eq 404 -and $womenList.Json.resultData.totalCount -eq 1 -and $womenList.Json.resultData.items[0].abbreviation -eq 'ZW1') "status=$($menDelWomen.Status)"

    # --- T15 another diocese ---
    $bList = Call 'GET' 'MenCongregation/GetCongregations?search=ZM' $null $tokenB
    Check 'T15c' 'Diocese B does not see diocese A''s congregations' ($bList.Status -eq 200 -and $bList.Json.resultData.totalCount -eq 0) "total=$($bList.Json.resultData.totalCount)"
    Sql "UPDATE Diocese.ModuleRight SET AccessRight = 1 WHERE DioceseId = $($ids['d:B']) AND RoleId = 1 AND FeatureId = 71;" | Out-Null
    $bDel = Call 'DELETE' "MenCongregation/DeleteCongregation?id=$pid1" $null $tokenB
    $bWd = Call 'PUT' 'MenCongregationRequest/WithdrawRequest' @{ id = $rid2 } $tokenB
    Check 'T15d' 'With Read/Write, diocese B still cannot delete diocese A''s presence or withdraw its request (404)' ($bDel.Status -eq 404 -and $bWd.Status -eq 404) "delete=$($bDel.Status) withdraw=$($bWd.Status)"

    # --- delete ---
    $del = Call 'DELETE' "MenCongregation/DeleteCongregation?id=$pid1" $null $tokenA
    $gone = Call 'GET' 'MenCongregation/GetCongregations?search=ZM1' $null $tokenA
    Check 'T13j' 'Delete answers 200 "Deleted successfully." and the row leaves the list' ($del.Status -eq 200 -and $del.Json.statusMessage -eq 'Deleted successfully.' -and $gone.Json.resultData.totalCount -eq 0) "status=$($del.Status)"
}
finally {
    Sql $cleanup | Out-Null
    $left = Sql "SELECT (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'$tag%') + (SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'$tag%') + (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email LIKE N'%$suffix');" | Select-Object -First 1
    Write-Output "Rows left after cleanup: $left"
}

$failed = @($results | Where-Object { -not $_.Ok }).Count
Write-Output ''
Write-Output ('{0} cases, {1} passed, {2} failed' -f $results.Count, ($results.Count - $failed), $failed)
exit $failed
