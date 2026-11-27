# Real data and end-to-end validation of the Religious Congregations module (QA pass 2026-11-23), against the RUNNING ParishAcutis (5081), Diocese (5083) and Congregation (5087)
# APIs on the development database. It covers what the phase e2e scripts (phase-0 to phase-9) do not: volume (paging, sorting, search, totals), Unicode, maximum lengths,
# whitespace, case-insensitive duplicates, two parallel saves of one record, invalid and deleted ids, edit persistence (changed and unchanged fields), tenant isolation, and the
# defects fixed in the QA pass (portal accounts block a congregation / province delete and a type change, scripts 480 / 481; e-mail with spaces; phone format; the portal
# header name; the portal Type sort).
#
# Data: every row is fictional and tagged 'ZZ QA RD' (names) or '@qa-rd.catholicconnect.local' (e-mails). The script creates them through the API where a page would (Acutis
# congregations, provinces, portal users; Diocese and portal houses) and only seeds in SQL what has no page in this module (the dioceses, their administrators and rights, a
# presence). It removes every row it made at the end, whatever the result, and checks that no row of real data changed (counts outside the tag before and after).
# Secrets are never written in this file: the database comes from the environment of the shell that runs it.
#   $env:SQLCMDSERVER, $env:SQLCMDDBNAME, and for a SQL login $env:SQLCMDUSER, $env:SQLCMDPASSWORD
# Optional: $env:ACUTIS_API_BASE (default https://localhost:5081/api/v1), $env:DIOCESE_API_BASE (https://localhost:5083/api/v1), $env:CONGREGATION_API_BASE
# (https://localhost:5087/api/v1), $env:QA_EVIDENCE (default %TEMP%\qa-real-data-evidence.csv).
# Result: one line per case (PASS / FAIL), an evidence CSV (id, case, data, record id, expected, actual, status) and a count; the exit code is the number of failures.

$ErrorActionPreference = 'Stop'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$bases = @{
    A = if ($env:ACUTIS_API_BASE) { $env:ACUTIS_API_BASE } else { 'https://localhost:5081/api/v1' }
    D = if ($env:DIOCESE_API_BASE) { $env:DIOCESE_API_BASE } else { 'https://localhost:5083/api/v1' }
    P = if ($env:CONGREGATION_API_BASE) { $env:CONGREGATION_API_BASE } else { 'https://localhost:5087/api/v1' }
}
$evidence = if ($env:QA_EVIDENCE) { $env:QA_EVIDENCE } else { Join-Path $env:TEMP 'qa-real-data-evidence.csv' }
$results = New-Object System.Collections.Generic.List[object]

function Call([string]$Api, [string]$Method, [string]$Path, $Body = $null, [string]$Token = $null) {
    $headers = @{}
    if ($Token) { $headers['Authorization'] = "Bearer $Token" }
    $req = @{ Uri = "$($bases[$Api])/$Path"; Method = $Method; Headers = $headers; UseBasicParsing = $true; ContentType = 'application/json; charset=utf-8' }
    if ($null -ne $Body) { $req['Body'] = [Text.Encoding]::UTF8.GetBytes(($Body | ConvertTo-Json -Compress -Depth 5)) }
    try {
        $r = Invoke-WebRequest @req
        $raw = [Text.Encoding]::UTF8.GetString($r.RawContentStream.ToArray())
        $json = $null
        try { $json = $raw | ConvertFrom-Json } catch { }
        return @{ Status = [int]$r.StatusCode; Raw = $raw; Json = $json }
    }
    catch {
        $resp = $_.Exception.Response
        if ($null -eq $resp) { throw }
        $reader = New-Object System.IO.StreamReader($resp.GetResponseStream(), [Text.Encoding]::UTF8)
        $raw = $reader.ReadToEnd()
        $json = $null
        try { $json = $raw | ConvertFrom-Json } catch { }
        return @{ Status = [int]$resp.StatusCode; Raw = $raw; Json = $json }
    }
}

# Sends the same POST twice at the same moment (a double click that got past the disabled button) and answers both status codes, sorted.
function Parallel-Post([string]$Api, [string]$Path, $Body, [string]$Token) {
    Add-Type -AssemblyName System.Net.Http
    $client = New-Object System.Net.Http.HttpClient
    $client.DefaultRequestHeaders.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $Token)
    $json = $Body | ConvertTo-Json -Compress
    $t1 = $client.PostAsync("$($bases[$Api])/$Path", (New-Object System.Net.Http.StringContent($json, [Text.Encoding]::UTF8, 'application/json')))
    $t2 = $client.PostAsync("$($bases[$Api])/$Path", (New-Object System.Net.Http.StringContent($json, [Text.Encoding]::UTF8, 'application/json')))
    [System.Threading.Tasks.Task]::WaitAll([System.Threading.Tasks.Task[]]@($t1, $t2))
    $codes = @([int]$t1.Result.StatusCode, [int]$t2.Result.StatusCode) | Sort-Object
    $client.Dispose()
    return ($codes -join ',')
}

function Check([string]$Id, [string]$Case, [bool]$Ok, [string]$Data = '', [string]$RecordId = '', [string]$Expected = '', [string]$Actual = '') {
    $results.Add([pscustomobject]@{ Id = $Id; Case = $Case; Data = $Data; RecordId = $RecordId; Expected = $Expected; Actual = $Actual; Status = $(if ($Ok) { 'Pass' } else { 'Fail' }) })
    $mark = if ($Ok) { 'PASS' } else { 'FAIL' }
    Write-Output ('{0}  {1}  {2}  [{3}]' -f $mark, $Id, $Case, $Actual)
}

function Sql([string]$Query) {
    & sqlcmd -C -I -b -h -1 -W -Q "SET NOCOUNT ON; $Query"
}

function Hex([string]$Text) { return ([BitConverter]::ToString([Text.Encoding]::Unicode.GetBytes($Text))).Replace('-', '') }

$suffix = '@qa-rd.catholicconnect.local'
$tag = 'ZZ QA RD'
$password = 'Qa#Rd' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'a1'
$cleanup = "DELETE r FROM dbo.CongregationPasswordReset r INNER JOIN dbo.UserDetails u ON u.Id = r.UserId WHERE u.Email LIKE N'%$suffix';
            DELETE cu FROM dbo.CongregationUser cu INNER JOIN dbo.UserDetails u ON u.Id = cu.UserId WHERE u.Email LIKE N'%$suffix';
            DELETE h FROM dbo.CongregationHouse h INNER JOIN dbo.CongregationPresence p ON p.Id = h.PresenceId INNER JOIN dbo.Congregation c ON c.Id = p.CongregationId WHERE c.Name LIKE N'$tag%';
            DELETE p FROM dbo.CongregationPresence p INNER JOIN dbo.Congregation c ON c.Id = p.CongregationId WHERE c.Name LIKE N'$tag%';
            DELETE v FROM dbo.CongregationProvince v INNER JOIN dbo.Congregation c ON c.Id = v.CongregationId WHERE c.Name LIKE N'$tag%';
            DELETE FROM dbo.Congregation WHERE Name LIKE N'$tag%';
            DELETE FROM dbo.UserDetails WHERE Email LIKE N'%$suffix';
            DELETE FROM ParishAcutis.UserDetails WHERE Email LIKE N'%$suffix';
            DELETE mr FROM Diocese.ModuleRight mr INNER JOIN dbo.Diocese d ON d.Id = mr.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE FROM dbo.Diocese WHERE Name LIKE N'$tag%';"
$untouched = "SELECT CONCAT((SELECT COUNT(1) FROM dbo.Congregation WHERE Name NOT LIKE N'$tag%'), '|', (SELECT COUNT(1) FROM dbo.CongregationProvince), '|', (SELECT COUNT(1) FROM dbo.CongregationHouse),
              '|', (SELECT COUNT(1) FROM dbo.CongregationPresence), '|', (SELECT COUNT(1) FROM dbo.CongregationUser), '|', (SELECT COUNT(1) FROM dbo.Diocese));"
$saints = 'Ambrose', 'Basil', 'Benedict', 'Bernard', 'Bonaventure', 'Catherine', 'Clare', 'Dominic', 'Edmund', 'Francis', 'Gregory', 'Hilda', 'Ignatius', 'Jerome', 'Joseph',
          'Kateri', 'Lucy', 'Martin', 'Monica', 'Nicholas', 'Patrick', 'Rose', 'Scholastica', 'Thomas', 'Vincent'

try {
    Sql $cleanup | Out-Null
    $before = Sql $untouched | Select-Object -First 1
    Sql "DECLARE @pa varbinary(512);
         EXEC dbo.usp_Password_Encrypt @Password = N'$password', @PasswordEncrypted = @pa OUTPUT;
         INSERT INTO ParishAcutis.UserDetails (Email, PasswordEncrypted, FirstName, LastName, RoleId, IsActive, IsLocked, IsDeleted) VALUES (N'acutis$suffix', @pa, N'Qa', N'Acutis', 1, 1, 0, 0);
         INSERT INTO dbo.Diocese (Name) VALUES (N'$tag Diocese Of Springfield'), (N'$tag Diocese Of Riverton');
         DECLARE @a int = (SELECT Id FROM dbo.Diocese WHERE Name = N'$tag Diocese Of Springfield'), @b int = (SELECT Id FROM dbo.Diocese WHERE Name = N'$tag Diocese Of Riverton');
         INSERT INTO dbo.UserDetails (Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, DioceseId, HasDiocesePortalAccess) VALUES
         (N'chancery.a$suffix', @pa, N'Margaret', N'Okafor', 1, @a, 1), (N'chancery.b$suffix', @pa, N'Daniel', N'Reyes', 1, @b, 1);
         INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight) VALUES (@a, 1, 71, 1), (@a, 1, 72, 1), (@b, 1, 71, 1);" | Out-Null
    $dioA = [int](Sql "SELECT Id FROM dbo.Diocese WHERE Name = N'$tag Diocese Of Springfield';" | Select-Object -First 1)
    $at = (Call 'A' 'POST' 'Authentication/SignIn' @{ email = "acutis$suffix"; password = $password }).Json.resultData.token
    $dta = (Call 'D' 'POST' 'Authentication/SignIn' @{ email = "chancery.a$suffix"; password = $password }).Json.resultData.token
    $dtb = (Call 'D' 'POST' 'Authentication/SignIn' @{ email = "chancery.b$suffix"; password = $password }).Json.resultData.token
    Check 'QA-00' 'Acutis and two diocese staff sign in' ([bool]$at -and [bool]$dta -and [bool]$dtb) '3 fictional accounts' '' 'three tokens' "$([bool]$at)/$([bool]$dta)/$([bool]$dtb)"

    # ===== A. Acutis: congregation master =====
    $ids = @{}; $created = 0
    for ($i = 0; $i -lt $saints.Count; $i++) {
        $body = @{ congregationType = 1; name = "$tag Society Of Saint $($saints[$i])"; abbreviation = ('QRD{0:D2}' -f ($i + 1)); canonicalRight = 1; instituteForm = 1 + ($i % 2); isClerical = ($i % 3 -ne 0)
                   founder = "Fr. $($saints[$i]) Founder"; foundedPlace = 'Lyon, France'; foundedYear = 1500 + ($i * 17); website = "https://society-$($saints[$i].ToLower()).example.org"; isActive = ($i -ne 24) }
        $r = Call 'A' 'POST' 'Congregation/SaveCongregation' $body $at
        if ($r.Status -eq 201) { $created++; $ids[$saints[$i]] = [int]$r.Json.resultData }
    }
    Check 'QA-A01' 'Create 25 men congregations through SaveCongregation (one inactive)' ($created -eq 25) "$tag Society Of Saint Ambrose .. Vincent" "$($ids['Ambrose'])..$($ids['Vincent'])" '25 x 201' "$created x 201"

    $q = "Congregation/GetCongregations?congregationType=1&search=$([uri]::EscapeDataString($tag))&sortBy=name&pageSize=10"
    $p1 = Call 'A' 'GET' "$q&pageNumber=1" $null $at; $p2 = Call 'A' 'GET' "$q&pageNumber=2" $null $at; $p3 = Call 'A' 'GET' "$q&pageNumber=3" $null $at
    $all = @($p1.Json.resultData.items) + @($p2.Json.resultData.items) + @($p3.Json.resultData.items)
    $distinct = @($all | ForEach-Object { $_.id } | Sort-Object -Unique).Count
    Check 'QA-A02' 'Paging: 3 pages of 10 / 10 / 5, total 25, no row twice' ($p1.Json.resultData.totalCount -eq 25 -and @($p1.Json.resultData.items).Count -eq 10 -and @($p2.Json.resultData.items).Count -eq 10 -and @($p3.Json.resultData.items).Count -eq 5 -and $distinct -eq 25) 'pageSize 10' '' 'total 25, 10/10/5, 25 distinct' "total $($p1.Json.resultData.totalCount), $(@($p1.Json.resultData.items).Count)/$(@($p2.Json.resultData.items).Count)/$(@($p3.Json.resultData.items).Count), $distinct distinct"
    $names = @($all | ForEach-Object { $_.name })
    $sorted = @($names | Sort-Object)
    Check 'QA-A03' 'Sorting by name ascending matches an ordinal sort across pages' (($names -join '|') -eq ($sorted -join '|')) 'sortBy=name' '' 'Ambrose first, Vincent last' "$($names[0]) .. $($names[-1])"
    $desc = Call 'A' 'GET' "$q&pageNumber=1&sortDescending=true" $null $at
    Check 'QA-A04' 'Sorting descending puts Vincent first' ($desc.Json.resultData.items[0].name -eq "$tag Society Of Saint Vincent") 'sortDescending=true' '' 'Vincent' "$($desc.Json.resultData.items[0].name)"
    $one = Call 'A' 'GET' "Congregation/GetCongregations?congregationType=1&search=$([uri]::EscapeDataString("$tag Society Of Saint Scholastica"))" $null $at
    Check 'QA-A05' 'Search narrows to the one record' ($one.Json.resultData.totalCount -eq 1 -and $one.Json.resultData.items[0].abbreviation -eq 'QRD23') 'search Scholastica' "$($ids['Scholastica'])" 'total 1' "total $($one.Json.resultData.totalCount)"
    $none = Call 'A' 'GET' "Congregation/GetCongregations?congregationType=1&search=$([uri]::EscapeDataString("$tag no such order xyz"))" $null $at
    Check 'QA-A06' 'A search with no match answers 200 with an empty page' ($none.Status -eq 200 -and $none.Json.resultData.totalCount -eq 0 -and @($none.Json.resultData.items).Count -eq 0) 'search no match' '' '200, total 0' "$($none.Status), total $($none.Json.resultData.totalCount)"
    $women = Call 'A' 'GET' "Congregation/GetCongregations?congregationType=2&search=$([uri]::EscapeDataString($tag))" $null $at
    Check 'QA-A07' 'The Women filter never lists a men congregation' ($women.Json.resultData.totalCount -eq 0) 'congregationType=2' '' 'total 0' "total $($women.Json.resultData.totalCount)"

    $uni = "$tag Congr$([char]0xE9)gation Notre-Dame De L$([char]0x2019)Esp$([char]0xE9)rance $([char]0x2014) Ni$([char]0xF1)o Jes$([char]0xFA)s $([char]0x8056)$([char]0x6BCD) $([char]0x271D) & <Sisters> 'O''Brien'"
    $u = Call 'A' 'POST' 'Congregation/SaveCongregation' @{ congregationType = 2; name = $uni; canonicalRight = 1; instituteForm = 1; isActive = $true } $at
    $uid = [int]$u.Json.resultData
    $ug = Call 'A' 'GET' "Congregation/GetCongregation?id=$uid" $null $at
    # Compared inside SQL Server (byte for byte): sqlcmd cuts a long column at 256 characters, so the hex is not read back.
    $udb = Sql "SELECT CASE WHEN CAST(Name AS varbinary(max)) = 0x$(Hex $uni) THEN 1 ELSE 0 END FROM dbo.Congregation WHERE Id = $uid;" | Select-Object -First 1
    Check 'QA-A08' 'Unicode, accents, Chinese, symbols, quotes and <> are saved and read back unchanged (API and database)' ($u.Status -eq 201 -and $ug.Json.resultData.name -eq $uni -and "$udb" -eq '1') 'accents, em dash, CJK, cross, & < > quote' "$uid" 'identical in API and DB' "api equal=$($ug.Json.resultData.name -eq $uni), db equal=$("$udb" -eq '1')"

    $max = "$tag Max " + ('x' * (250 - "$tag Max ".Length))
    $m1 = Call 'A' 'POST' 'Congregation/SaveCongregation' @{ congregationType = 1; name = $max; canonicalRight = 1; instituteForm = 1; isClerical = $true; isActive = $true } $at
    $m2 = Call 'A' 'POST' 'Congregation/SaveCongregation' @{ congregationType = 1; name = $max + 'y'; canonicalRight = 1; instituteForm = 1; isClerical = $true; isActive = $true } $at
    Check 'QA-A09' 'Name of 250 characters is saved; 251 answers 400' ($m1.Status -eq 201 -and $m2.Status -eq 400) 'name length 250 / 251' "$($m1.Json.resultData)" '201 / 400' "$($m1.Status) / $($m2.Status)"
    $ws = Call 'A' 'POST' 'Congregation/SaveCongregation' @{ congregationType = 1; name = '     '; canonicalRight = 1; instituteForm = 1; isClerical = $true; isActive = $true } $at
    $empty = Call 'A' 'POST' 'Congregation/SaveCongregation' @{ } $at
    Check 'QA-A10' 'Whitespace-only name and an empty form answer 400 with messages' ($ws.Status -eq 400 -and $empty.Status -eq 400 -and $empty.Raw -match 'Required') 'name 5 spaces; {}' '' '400 / 400' "$($ws.Status) / $($empty.Status)"
    $dupCase = Call 'A' 'POST' 'Congregation/SaveCongregation' @{ congregationType = 1; name = "$tag society of saint ambrose".ToUpper(); canonicalRight = 1; instituteForm = 1; isClerical = $true; isActive = $true } $at
    Check 'QA-A11' 'A duplicate in other letter case answers 409' ($dupCase.Status -eq 409 -and $dupCase.Json.statusMessage -eq 'A Congregation With This Name Already Exists.') 'UPPER CASE copy of Ambrose' '' '409' "$($dupCase.Status) $($dupCase.Json.statusMessage)"
    $codes = Parallel-Post 'A' 'Congregation/SaveCongregation' @{ congregationType = 1; name = "$tag Double Click Brothers"; canonicalRight = 1; instituteForm = 1; isClerical = $false; isActive = $true } $at
    $dc = Sql "SELECT COUNT(1) FROM dbo.Congregation WHERE Name = N'$tag Double Click Brothers';" | Select-Object -First 1
    Check 'QA-A12' 'Two parallel saves of one record: one 201, one 409, one row' ($codes -eq '201,409' -and "$dc" -eq '1') 'two POSTs at once' '' '201,409 and 1 row' "$codes and $dc row"

    $bid = $ids['Bernard']
    $g0 = (Call 'A' 'GET' "Congregation/GetCongregation?id=$bid" $null $at).Json.resultData
    $upd = @{ id = $bid; congregationType = 1; name = $g0.name; abbreviation = 'QRDB'; canonicalRight = $g0.canonicalRight; instituteForm = $g0.instituteForm; isClerical = $g0.isClerical
              founder = 'Bl. Bernard Of Clairvaux'; foundedPlace = $g0.foundedPlace; foundedYear = 1115; website = $g0.website; isActive = $g0.isActive }
    $ur = Call 'A' 'PUT' 'Congregation/UpdateCongregation' $upd $at
    $g1 = (Call 'A' 'GET' "Congregation/GetCongregation?id=$bid" $null $at).Json.resultData
    $changed = ($g1.abbreviation -eq 'QRDB' -and $g1.founder -eq 'Bl. Bernard Of Clairvaux' -and $g1.foundedYear -eq 1115)
    $kept = ($g1.website -eq $g0.website -and $g1.foundedPlace -eq $g0.foundedPlace -and $g1.instituteForm -eq $g0.instituteForm -and $g1.name -eq $g0.name)
    $dbv = Sql "SELECT CONCAT(Abbreviation, '|', FoundedYear) FROM dbo.Congregation WHERE Id = $bid;" | Select-Object -First 1
    Check 'QA-A13' 'Edit: 3 changed fields persist, the unchanged fields stay, the database agrees' ($ur.Status -eq 200 -and $ur.Json.statusMessage -eq 'Updated Successfully.' -and $changed -and $kept -and "$dbv" -like 'QRDB|1115*') 'abbreviation, founder, year' "$bid" 'changed + kept + DB' "status $($ur.Status), changed=$changed, kept=$kept, db=$dbv"

    $bad = @((Call 'A' 'GET' 'Congregation/GetCongregation?id=0' $null $at).Status, (Call 'A' 'GET' 'Congregation/GetCongregation?id=-5' $null $at).Status, (Call 'A' 'GET' 'Congregation/GetCongregation?id=2147483647' $null $at).Status)
    $upd['id'] = 2147483647; $badU = Call 'A' 'PUT' 'Congregation/UpdateCongregation' $upd $at
    Check 'QA-A14' 'Invalid ids (0, -5, max int) answer 400/404, never 500; update of an unknown id answers 404' ((@($bad | Where-Object { $_ -ge 500 -or $_ -eq 200 }).Count -eq 0) -and $badU.Status -eq 404) 'id 0, -5, 2147483647' '' 'no 200/500; 404' "$($bad -join ',') ; update $($badU.Status)"

    $did = $ids['Edmund']
    $d1 = Call 'A' 'DELETE' "Congregation/DeleteCongregation?id=$did" $null $at
    $d2 = Call 'A' 'GET' "Congregation/GetCongregation?id=$did" $null $at
    $d3 = Call 'A' 'DELETE' "Congregation/DeleteCongregation?id=$did" $null $at
    $d4 = Call 'A' 'GET' "Congregation/GetCongregations?congregationType=1&search=$([uri]::EscapeDataString($tag))&pageSize=50" $null $at
    $dbd = Sql "SELECT CONCAT(COUNT(1), '|', SUM(CASE WHEN IsDeleted = 1 THEN 1 ELSE 0 END)) FROM dbo.Congregation WHERE Id = $did;" | Select-Object -First 1
    $others = @($d4.Json.resultData.items | Where-Object { $_.id -eq $ids['Dominic'] -or $_.id -eq $ids['Francis'] }).Count
    Check 'QA-A15' 'Delete: 200, then Get and a second Delete answer 404, the list drops it, the row is soft-deleted, neighbours untouched' ($d1.Status -eq 200 -and $d2.Status -eq 404 -and $d3.Status -eq 404 -and @($d4.Json.resultData.items | Where-Object { $_.id -eq $did }).Count -eq 0 -and "$dbd" -eq '1|1' -and $others -eq 2) 'delete Edmund' "$did" '200, 404, 404, gone, soft' "$($d1.Status), $($d2.Status), $($d3.Status), db=$dbd, neighbours=$others"

    # ===== A + P. portal accounts block a delete and a type change (scripts 480 / 481) =====
    $cid = $ids['Francis']
    $east = [int](Call 'A' 'POST' 'CongregationProvince/SaveProvince' @{ congregationId = $cid; name = "$tag Province Of St. Joseph (East)"; city = 'Boston'; isActive = $true } $at).Json.resultData
    $west = [int](Call 'A' 'POST' 'CongregationProvince/SaveProvince' @{ congregationId = $cid; name = "$tag Province Of Our Lady (West)"; city = 'San Diego'; isActive = $true } $at).Json.resultData
    $spaced = Call 'A' 'POST' 'CongregationUser/SaveUser' @{ congregationId = $cid; firstName = 'Anthony'; lastName = 'Moreau'; email = " fr.moreau$suffix "; provinceId = $east; password = $password; confirmPassword = $password } $at
    Check 'QA-A16' 'A Provincial e-mail with spaces around it answers 400 (QA fix)' ($spaced.Status -eq 400) "' fr.moreau@... '" '' '400' "$($spaced.Status)"
    $u1 = Call 'A' 'POST' 'CongregationUser/SaveUser' @{ congregationId = $cid; firstName = 'Anthony'; lastName = 'Moreau'; email = "fr.moreau$suffix"; provinceId = $east; password = $password; confirmPassword = $password } $at
    $u2 = Call 'A' 'POST' 'CongregationUser/SaveUser' @{ congregationId = $cid; firstName = 'Luis'; lastName = 'Herrera'; email = "fr.herrera$suffix"; provinceId = $west; password = $password; confirmPassword = $password } $at
    $u1id = [int]$u1.Json.resultData; $u2id = [int]$u2.Json.resultData
    Check 'QA-A17' 'Create two Provincials (East, West) through the Acutis Users tab' ($u1.Status -eq 201 -and $u2.Status -eq 201) 'fr.moreau, fr.herrera' "$u1id,$u2id" '201 / 201' "$($u1.Status) / $($u2.Status)"
    $dc1 = Call 'A' 'DELETE' "Congregation/DeleteCongregation?id=$cid" $null $at
    Check 'QA-A18' 'Delete a congregation with active portal users answers 409 with the new message (480)' ($dc1.Status -eq 409 -and $dc1.Json.statusMessage -eq 'This Congregation Cannot Be Deleted Because It Still Has Dioceses, Provinces Or Active Portal Users.') "Francis" "$cid" '409' "$($dc1.Status) $($dc1.Json.statusMessage)"
    $g2 = (Call 'A' 'GET' "Congregation/GetCongregation?id=$cid" $null $at).Json.resultData
    $tc = Call 'A' 'PUT' 'Congregation/UpdateCongregation' @{ id = $cid; congregationType = 2; name = $g2.name; canonicalRight = 1; instituteForm = 1; isActive = $true } $at
    Check 'QA-A19' 'Change Men to Women with portal users answers 409 Type Locked (480)' ($tc.Status -eq 409 -and $tc.Json.statusMessage -eq 'The Type Cannot Change While The Congregation Is Present In A Diocese Or Has Portal Users.') 'type 1 -> 2' "$cid" '409' "$($tc.Status) $($tc.Json.statusMessage)"
    $pv1 = Call 'A' 'DELETE' "CongregationProvince/DeleteProvince?id=$west" $null $at
    Check 'QA-A20' 'Delete a province with an active Provincial answers 409 (481)' ($pv1.Status -eq 409 -and $pv1.Json.statusMessage -eq 'This Province Cannot Be Deleted Because It Still Has Dioceses Or Active Portal Users.') 'West' "$west" '409' "$($pv1.Status) $($pv1.Json.statusMessage)"
    $plist = Call 'A' 'GET' "CongregationProvince/GetProvinces?congregationId=$cid" $null $at
    $westRow = @($plist.Json.resultData.items | Where-Object { $_.id -eq $west })[0]
    $clist = Call 'A' 'GET' "Congregation/GetCongregations?congregationType=1&search=$([uri]::EscapeDataString("$tag Society Of Saint Francis"))" $null $at
    Check 'QA-A21' 'The lists flag both rows In Use, so the page disables Delete' ($westRow.inUse -eq $true -and $clist.Json.resultData.items[0].inUse -eq $true) 'inUse' "$west,$cid" 'true / true' "$($westRow.inUse) / $($clist.Json.resultData.items[0].inUse)"

    # Portal: the East Provincial signs in to the Congregation portal.
    Sql "INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, ProvinceId, Status, CreatedBy) VALUES ($dioA, $cid, $east, 1, 1);" | Out-Null
    $presenceF = [int](Sql "SELECT Id FROM dbo.CongregationPresence WHERE CongregationId = $cid AND DioceseId = $dioA;" | Select-Object -First 1)
    $pt = (Call 'P' 'POST' 'Authentication/SignIn' @{ email = "fr.moreau$suffix"; password = $password }).Json.resultData.token
    $sess = Call 'P' 'GET' 'Authentication/GetSession' $null $pt
    Check 'QA-P01' 'Portal header: the session names the congregation, not "All Congregation" (QA fix)' ($sess.Status -eq 200 -and $sess.Json.resultData.user.dioceseName -eq "$tag Society Of Saint Francis") 'GetSession' "$u1id" "$tag Society Of Saint Francis" "$($sess.Json.resultData.user.dioceseName)"
    $ph = Call 'P' 'POST' 'House/SaveHouse' @{ presenceId = $presenceF; name = "$tag Friary Of The Holy Cross"; houseTypeId = 2; city = 'Springfield'; phone = 'CALL-NOW'; isActive = $true } $pt
    Check 'QA-P02' 'Portal: a phone with letters answers 400 "Enter A Valid Phone Number." (QA fix)' ($ph.Status -eq 400 -and $ph.Raw -match 'Enter A Valid Phone Number') "phone 'CALL-NOW'" '' '400' "$($ph.Status)"
    $h1 = Call 'P' 'POST' 'House/SaveHouse' @{ presenceId = $presenceF; name = "$tag A Retirement House Of St. Anne"; houseTypeId = 7; city = 'Springfield'; phone = '+1 (217) 555-0142'; isActive = $true } $pt
    $h2 = Call 'P' 'POST' 'House/SaveHouse' @{ presenceId = $presenceF; name = "$tag Z Convent Of Mercy"; houseTypeId = 1; city = 'Springfield'; isActive = $true } $pt
    Check 'QA-P03' 'Portal: two houses saved with a formatted phone' ($h1.Status -eq 201 -and $h2.Status -eq 201) 'types 7 and 1' "$($h1.Json.resultData),$($h2.Json.resultData)" '201 / 201' "$($h1.Status) / $($h2.Status)"
    $byName = Call 'P' 'GET' "House/GetHouses?pageNumber=1&pageSize=10&search=$([uri]::EscapeDataString($tag))&sortBy=name" $null $pt
    $byType = Call 'P' 'GET' "House/GetHouses?pageNumber=1&pageSize=10&search=$([uri]::EscapeDataString($tag))&sortBy=type" $null $pt
    $byTypeD = Call 'P' 'GET' "House/GetHouses?pageNumber=1&pageSize=10&search=$([uri]::EscapeDataString($tag))&sortBy=type&sortDescending=true" $null $pt
    Check 'QA-P04' 'Portal: sort by Type orders by the type (Convent before Retirement), unlike sort by Name (QA fix)' ($byName.Json.resultData.items[0].name -like '*A Retirement*' -and $byType.Json.resultData.items[0].name -like '*Z Convent*' -and $byTypeD.Json.resultData.items[0].name -like '*A Retirement*') 'sortBy=name / type / type desc' '' 'A.. / Z.. / A..' "$($byName.Json.resultData.items[0].name) / $($byType.Json.resultData.items[0].name) / $($byTypeD.Json.resultData.items[0].name)"
    $ws2 = Call 'P' 'GET' 'Work/GetWorks?pageNumber=1&pageSize=10&sortBy=type' $null $pt
    $fs = Call 'P' 'GET' 'Formation/GetFormation?pageNumber=1&pageSize=10&sortBy=since&sortDescending=true' $null $pt
    Check 'QA-P05' 'Portal: Works sort by type and Formation sort by since answer 200' ($ws2.Status -eq 200 -and $fs.Status -eq 200) 'sortBy=type / since' '' '200 / 200' "$($ws2.Status) / $($fs.Status)"
    $ro = Call 'D' 'POST' 'MenCongregationHouse/SaveHouse' @{ presenceId = $presenceF; name = "$tag Diocese Tries"; houseTypeId = 2; isActive = $true } $dta
    Check 'QA-P06' 'Read-only switch: the diocese cannot add a house to a portal-managed congregation (server)' ($ro.Status -eq 409) 'Diocese SaveHouse' "$presenceF" '409' "$($ro.Status) $($ro.Json.statusMessage)"

    $deact = Call 'A' 'PUT' 'CongregationUser/DeactivateUser' @{ id = $u2id; congregationId = $cid } $at
    $pv2 = Call 'A' 'DELETE' "CongregationProvince/DeleteProvince?id=$west" $null $at
    Check 'QA-A22' 'After the West Provincial is deactivated the province can be deleted (481)' ($deact.Status -eq 200 -and $pv2.Status -eq 200) 'DeactivateUser, DeleteProvince' "$u2id,$west" '200 / 200' "$($deact.Status) / $($pv2.Status)"
    $pt2 = Call 'P' 'POST' 'Authentication/SignIn' @{ email = "fr.herrera$suffix"; password = $password }
    Check 'QA-A23' 'The deactivated Provincial cannot sign in to the portal' ($pt2.Status -eq 403 -or $pt2.Status -eq 401) 'fr.herrera' "$u2id" '401/403' "$($pt2.Status) $($pt2.Json.statusMessage)"

    # ===== D. Diocese: houses of a congregation present in the diocese =====
    $yid = $ids['Basil']
    Sql "INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, Status, CreatedBy) VALUES ($dioA, $yid, 1, 1);" | Out-Null
    $presenceY = [int](Sql "SELECT Id FROM dbo.CongregationPresence WHERE CongregationId = $yid AND DioceseId = $dioA;" | Select-Object -First 1)
    $bp = Call 'D' 'POST' 'MenCongregationHouse/SaveHouse' @{ presenceId = $presenceY; name = "$tag Basilian House"; houseTypeId = 4; phone = 'abc'; isActive = $true } $dta
    Check 'QA-D01' 'Diocese: phone "abc" answers 400 "Enter A Valid Phone Number." (QA fix)' ($bp.Status -eq 400 -and $bp.Raw -match 'Enter A Valid Phone Number') "phone 'abc'" '' '400' "$($bp.Status)"
    $hname = "$tag Maison Sainte-Th$([char]0xE9)r$([char]0xE8)se"
    $hb = Call 'D' 'POST' 'MenCongregationHouse/SaveHouse' @{ presenceId = $presenceY; name = $hname; houseTypeId = 4; establishedOn = '1987-09-14'; addressLine1 = '1200 N. Fifth Street'; city = 'Springfield'; zipCode = '62702'; phone = '(217) 555-0199'; email = 'basilians@example.org'; isActive = $true } $dta
    $hid = [int]$hb.Json.resultData
    $hg = Call 'D' 'GET' "MenCongregationHouse/GetHouse?id=$hid" $null $dta
    Check 'QA-D02' 'Diocese: a house with accents, address, dates and a formatted phone is saved and read back' ($hb.Status -eq 201 -and $hg.Json.resultData.name -eq $hname -and $hg.Json.resultData.phone -eq '(217) 555-0199' -and "$($hg.Json.resultData.establishedOn)" -like '1987-09-14*') 'Maison Sainte-Therese' "$hid" '201 and equal' "$($hb.Status), name equal=$($hg.Json.resultData.name -eq $hname), est=$($hg.Json.resultData.establishedOn)"
    $made = 0
    for ($i = 1; $i -le 12; $i++) {
        $r = Call 'D' 'POST' 'MenCongregationHouse/SaveHouse' @{ presenceId = $presenceY; name = ('{0} Residence {1:D2}' -f $tag, $i); houseTypeId = 4; city = 'Springfield'; isActive = $true } $dta
        if ($r.Status -eq 201) { $made++ }
    }
    $hq = "MenCongregationHouse/GetHouses?presenceId=$presenceY&pageSize=5&sortBy=name"
    $hp = @(1, 2, 3) | ForEach-Object { Call 'D' 'GET' "$hq&pageNumber=$_" $null $dta }
    Check 'QA-D03' 'Diocese: 13 houses page as 5 / 5 / 3 with total 13' ($made -eq 12 -and $hp[0].Json.resultData.totalCount -eq 13 -and @($hp[0].Json.resultData.items).Count -eq 5 -and @($hp[2].Json.resultData.items).Count -eq 3) '12 more houses' '' 'total 13, 5/5/3' "made $made, total $($hp[0].Json.resultData.totalCount), $(@($hp[0].Json.resultData.items).Count)/$(@($hp[1].Json.resultData.items).Count)/$(@($hp[2].Json.resultData.items).Count)"
    $hd = Call 'D' 'GET' "$hq&pageNumber=1&sortDescending=true" $null $dta
    Check 'QA-D04' 'Diocese: sort by name descending starts with the last residence' ($hd.Json.resultData.items[0].name -eq "$tag Residence 12") 'sortDescending' '' "$tag Residence 12" "$($hd.Json.resultData.items[0].name)"
    $dup = Call 'D' 'POST' 'MenCongregationHouse/SaveHouse' @{ presenceId = $presenceY; name = "$tag residence 05"; houseTypeId = 4; isActive = $true } $dta
    Check 'QA-D05' 'Diocese: a duplicate house name (other case) answers 409' ($dup.Status -eq 409) 'residence 05' '' '409' "$($dup.Status) $($dup.Json.statusMessage)"
    $other = Call 'D' 'GET' "MenCongregationHouse/GetHouse?id=$hid" $null $dtb
    $otherUpd = Call 'D' 'PUT' 'MenCongregationHouse/UpdateHouse' @{ id = $hid; presenceId = $presenceY; name = 'Hijack'; houseTypeId = 4; isActive = $true } $dtb
    Check 'QA-D06' 'Tenant: another diocese can neither read nor change the house' ($other.Status -ne 200 -and $otherUpd.Status -ne 200 -and $other.Status -lt 500 -and $otherUpd.Status -lt 500) 'token of Riverton' "$hid" '403/404, not 200/500' "$($other.Status) / $($otherUpd.Status)"
    $wrongType = Call 'D' 'GET' "WomenCongregationHouse/GetHouse?id=$hid" $null $dta
    Check 'QA-D07' 'Type isolation: a men house is not found through the Women controller' ($wrongType.Status -eq 404) 'Women GetHouse' "$hid" '404' "$($wrongType.Status)"
    $hu = Call 'D' 'PUT' 'MenCongregationHouse/UpdateHouse' @{ id = $hid; presenceId = $presenceY; name = $hname; houseTypeId = 4; establishedOn = '1987-09-14'; addressLine1 = '1200 N. Fifth Street'; city = 'Chatham'; zipCode = '62629'; phone = '(217) 555-0199'; email = 'basilians@example.org'; isActive = $true } $dta
    $hg2 = (Call 'D' 'GET' "MenCongregationHouse/GetHouse?id=$hid" $null $dta).Json.resultData
    Check 'QA-D08' 'Diocese: edit city and zip; they persist and the other fields stay' ($hu.Status -eq 200 -and $hg2.city -eq 'Chatham' -and $hg2.zipCode -eq '62629' -and $hg2.name -eq $hname -and $hg2.email -eq 'basilians@example.org') 'city, zip' "$hid" '200, changed + kept' "$($hu.Status), $($hg2.city) $($hg2.zipCode)"
    $inv = @((Call 'D' 'GET' 'MenCongregationHouse/GetHouse?id=999999999' $null $dta).Status, (Call 'D' 'GET' 'MenCongregationHouse/GetHouse?id=0' $null $dta).Status)
    Check 'QA-D09' 'Diocese: unknown and zero ids answer 400/404, never 500' (@($inv | Where-Object { $_ -ge 500 -or $_ -eq 200 }).Count -eq 0) 'id 999999999, 0' '' '400/404' ($inv -join ',')
    $hdel = Call 'D' 'DELETE' "MenCongregationHouse/DeleteHouse?id=$hid" $null $dta
    $hdel2 = Call 'D' 'DELETE' "MenCongregationHouse/DeleteHouse?id=$hid" $null $dta
    $hget = Call 'D' 'GET' "MenCongregationHouse/GetHouse?id=$hid" $null $dta
    $left = (Call 'D' 'GET' "$hq&pageNumber=1" $null $dta).Json.resultData.totalCount
    Check 'QA-D10' 'Diocese: delete answers 200, then a second delete and a get answer 404; 12 houses remain' ($hdel.Status -eq 200 -and $hdel2.Status -eq 404 -and $hget.Status -eq 404 -and $left -eq 12) 'delete Maison' "$hid" '200, 404, 404, 12' "$($hdel.Status), $($hdel2.Status), $($hget.Status), $left"
    $anon = (Call 'D' 'GET' "MenCongregationHouse/GetHouses?presenceId=$presenceY").Status
    $anonA = (Call 'A' 'GET' 'Congregation/GetCongregations').Status
    $anonP = (Call 'P' 'GET' 'House/GetHouses').Status
    Check 'QA-S01' 'Anonymous calls answer 401 on all three APIs' ($anon -eq 401 -and $anonA -eq 401 -and $anonP -eq 401) 'no token' '' '401 x3' "$anon,$anonA,$anonP"
    $cross = (Call 'D' 'GET' "MenCongregationHouse/GetHouses?presenceId=$presenceY" $null $pt).Status
    Check 'QA-S02' 'A portal token is refused by the Diocese API' ($cross -eq 401 -or $cross -eq 403) 'portal token on Diocese' '' '401/403' "$cross"
}
finally {
    Sql $cleanup | Out-Null
    $after = Sql $untouched | Select-Object -First 1
    $leftover = Sql "SELECT CONCAT((SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'$tag%'), '|', (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email LIKE N'%$suffix'), '|', (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'$tag%'));" | Select-Object -First 1
    Check 'QA-Z01' 'Cleanup: no QA row is left and no other row changed (counts before = after)' ("$leftover" -eq '0|0|0' -and "$before" -eq "$after") 'tag ZZ QA RD' '' "0|0|0 and $before" "$leftover and $after"
    $results | Export-Csv -Path $evidence -NoTypeInformation -Encoding UTF8
}

$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
Write-Output ''
Write-Output ('{0} cases, {1} passed, {2} failed. Evidence: {3}' -f $results.Count, ($results.Count - $failed), $failed, $evidence)
exit $failed
