# End-to-end checks of phase RC1 (Religious Men / Women Congregations: presence details and edit, houses, parish links (RC13), documents, the presence delete guard)
# against a RUNNING Diocese API and the development database. Read .claude/phases/ReligiousCongregation/phase-1-details-houses-parishes-documents/TEST.md for the
# case list.
#
# Prerequisites: the Diocese API is running (dotnet run --project Source/Backend/src/Services/Diocese/CatholicConnect.Diocese.API --launch-profile http); scripts 460 to
# 470 are applied. No account or password of the system is needed: the script creates two fictional dioceses, one temporary diocese administrator (role 1) in each (a
# random password made in the script, stored through dbo.usp_Password_Encrypt), their rights on features 71 and 72 (diocese A: Read/Write on both; diocese B: Read Only
# on 71, none on 72), three fictional parishes (two in A, one in B), fictional masters of each type and their presences in diocese A, and removes every row it made at the
# end, whatever the result. A document file left by a failed run is named in the last output line.
# Secrets are never written in this file: the database comes from the environment of the shell that runs it.
#   $env:SQLCMDSERVER, $env:SQLCMDDBNAME, and for a SQL login $env:SQLCMDUSER, $env:SQLCMDPASSWORD
# Optional: $env:DIOCESE_API_BASE (default http://localhost:5083/api/v1)
# Result: one line per case (PASS / FAIL) and a count; the exit code is the number of failures.

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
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
        return @{ Status = [int]$r.StatusCode; Raw = $r.Content; Json = $json; Type = $r.Headers['Content-Type']; Bytes = $r.RawContentStream }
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

function Upload([string]$Path, [hashtable]$Fields, [byte[]]$Content, [string]$FileName, [string]$Token) {
    $client = New-Object System.Net.Http.HttpClient
    try {
        $client.DefaultRequestHeaders.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $Token)
        $form = New-Object System.Net.Http.MultipartFormDataContent
        foreach ($key in $Fields.Keys) { $form.Add((New-Object System.Net.Http.StringContent([string]$Fields[$key])), $key) }
        $file = New-Object System.Net.Http.ByteArrayContent(, $Content)
        $file.Headers.ContentType = [System.Net.Http.Headers.MediaTypeHeaderValue]::Parse('application/octet-stream')
        $form.Add($file, 'file', $FileName)
        $response = $client.PostAsync("$base/$Path", $form).Result
        $raw = $response.Content.ReadAsStringAsync().Result
        $json = $null
        try { $json = $raw | ConvertFrom-Json } catch { }
        return @{ Status = [int]$response.StatusCode; Raw = $raw; Json = $json }
    }
    finally { $client.Dispose() }
}

function Download([string]$Path, [string]$Token) {
    $client = New-Object System.Net.Http.HttpClient
    try {
        $client.DefaultRequestHeaders.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $Token)
        $response = $client.GetAsync("$base/$Path").Result
        $bytes = $response.Content.ReadAsByteArrayAsync().Result
        $type = if ($response.Content.Headers.ContentType) { $response.Content.Headers.ContentType.MediaType } else { '' }
        $name = if ($response.Content.Headers.ContentDisposition) { $response.Content.Headers.ContentDisposition.FileName } else { '' }
        $nosniff = $response.Headers.Contains('X-Content-Type-Options')
        return @{ Status = [int]$response.StatusCode; Bytes = $bytes; Type = $type; Name = "$name".Trim('"'); NoSniff = $nosniff }
    }
    finally { $client.Dispose() }
}

function Check([string]$Id, [string]$Case, [bool]$Ok, [string]$Detail = '') {
    $results.Add([pscustomobject]@{ Id = $Id; Case = $Case; Ok = $Ok; Detail = $Detail })
    $mark = if ($Ok) { 'PASS' } else { 'FAIL' }
    Write-Output ('{0}  {1}  {2}  {3}' -f $mark, $Id, $Case, $Detail)
}

function Sql([string]$Query) {
    & sqlcmd -C -I -b -h -1 -W -Q "SET NOCOUNT ON; $Query"
}

$suffix = '@e2e-rc1.catholicconnect.local'
$tag = 'ZZ E2E RC1'
$password = 'E2e#Rc1' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'a1'
$cleanup = "DELETE x FROM dbo.CongregationDocument x INNER JOIN dbo.CongregationPresence p ON p.Id = x.PresenceId INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE x FROM dbo.CongregationParish x INNER JOIN dbo.CongregationPresence p ON p.Id = x.PresenceId INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE x FROM dbo.CongregationHouse x INNER JOIN dbo.CongregationPresence p ON p.Id = x.PresenceId INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE p FROM dbo.CongregationPresence p INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE v FROM dbo.CongregationProvince v INNER JOIN dbo.Congregation c ON c.Id = v.CongregationId WHERE c.Name LIKE N'$tag%';
            DELETE FROM dbo.Congregation WHERE Name LIKE N'$tag%';
            DELETE pa FROM dbo.Parish pa INNER JOIN dbo.Diocese d ON d.Id = pa.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE FROM dbo.UserDetails WHERE Email LIKE N'%$suffix';
            DELETE mr FROM Diocese.ModuleRight mr INNER JOIN dbo.Diocese d ON d.Id = mr.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE FROM dbo.Diocese WHERE Name LIKE N'$tag%';"
$pdf = [System.Text.Encoding]::ASCII.GetBytes("%PDF-1.4`n% RC1 e2e test document`n%%EOF`n")
$gif = [System.Text.Encoding]::ASCII.GetBytes('GIF89a test')

try {
    Sql $cleanup | Out-Null
    Sql "INSERT INTO dbo.Diocese (Name) VALUES (N'$tag A'), (N'$tag B');
         DECLARE @a int = (SELECT Id FROM dbo.Diocese WHERE Name = N'$tag A'), @b int = (SELECT Id FROM dbo.Diocese WHERE Name = N'$tag B');
         DECLARE @country int = (SELECT TOP (1) Id FROM dbo.Country ORDER BY Id);
         DECLARE @pw varbinary(512);
         EXEC dbo.usp_Password_Encrypt @Password = N'$password', @PasswordEncrypted = @pw OUTPUT;
         INSERT INTO dbo.UserDetails (Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, DioceseId, HasDiocesePortalAccess) VALUES
         (N'admina$suffix', @pw, N'Admin', N'A', 1, @a, 1), (N'adminb$suffix', @pw, N'Admin', N'B', 1, @b, 1);
         INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight) VALUES (@a, 1, 71, 1), (@a, 1, 72, 1), (@b, 1, 71, 2);
         INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile) VALUES
         (@a, N'ZZRC1A1', N'$tag Parish A1', N'St Test', '2000-01-01', '2000-01-01', N'1 Test St', N'Testville', N'00001', @country, N'0000000000'),
         (@a, N'ZZRC1A2', N'$tag Parish A2', N'St Test', '2000-01-01', '2000-01-01', N'2 Test St', N'Testville', N'00001', @country, N'0000000000'),
         (@b, N'ZZRC1B1', N'$tag Parish B1', N'St Test', '2000-01-01', '2000-01-01', N'3 Test St', N'Testville', N'00001', @country, N'0000000000');
         INSERT INTO dbo.Congregation (CongregationType, Name, Abbreviation, CanonicalRight, InstituteForm, IsClerical, Founder, IsActive, CreatedBy) VALUES
         (1, N'$tag Men One', N'ZM1', 1, 1, 1, N'Founder One', 1, 1), (1, N'$tag Men Two', N'ZM2', 1, 2, 0, NULL, 1, 1), (2, N'$tag Women One', N'ZW1', 1, 1, NULL, NULL, 1, 1);
         INSERT INTO dbo.CongregationProvince (CongregationId, Name, IsActive, CreatedBy)
         SELECT Id, N'$tag Province ' + Abbreviation, 1, 1 FROM dbo.Congregation WHERE Name LIKE N'$tag%';
         INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, Status, CreatedBy) SELECT @a, Id, 1, 1 FROM dbo.Congregation WHERE Name LIKE N'$tag%';" | Out-Null
    $ids = @{}
    foreach ($line in (Sql "SELECT CONCAT(N'c:', Abbreviation, N'=', Id) FROM dbo.Congregation WHERE Name LIKE N'$tag%'
                           UNION ALL SELECT CONCAT(N'v:', c.Abbreviation, N'=', v.Id) FROM dbo.CongregationProvince v INNER JOIN dbo.Congregation c ON c.Id = v.CongregationId WHERE c.Name LIKE N'$tag%'
                           UNION ALL SELECT CONCAT(N'p:', c.Abbreviation, N'=', p.Id) FROM dbo.CongregationPresence p INNER JOIN dbo.Congregation c ON c.Id = p.CongregationId WHERE c.Name LIKE N'$tag%'
                           UNION ALL SELECT CONCAT(N'pa:', RIGHT(Code, 2), N'=', Id) FROM dbo.Parish WHERE Code LIKE N'ZZRC1%'
                           UNION ALL SELECT CONCAT(N'd:', RIGHT(Name, 1), N'=', Id) FROM dbo.Diocese WHERE Name LIKE N'$tag%';")) {
        if ($line -match '^(.+)=(\d+)$') { $ids[$Matches[1]] = [int]$Matches[2] }
    }
    $m1 = $ids['p:ZM1']; $m2 = $ids['p:ZM2']; $w1 = $ids['p:ZW1']

    $tokenA = (Call 'POST' 'Authentication/SignIn' @{ email = "admina$suffix"; password = $password }).Json.resultData.token
    $tokenB = (Call 'POST' 'Authentication/SignIn' @{ email = "adminb$suffix"; password = $password }).Json.resultData.token
    Check 'T0' 'The two temporary diocese administrators sign in' ([bool]$tokenA -and [bool]$tokenB) ''

    # --- T1 presence details ---
    $detail = Call 'GET' "MenCongregation/GetCongregation?id=$m1" $null $tokenA
    $d = $detail.Json.resultData
    Check 'T1a' 'GetCongregation answers the presence with the master card and zero counts' ($detail.Status -eq 200 -and $d.congregationName -eq "$tag Men One" -and $d.canonicalRight -eq 1 -and $d.isClerical -eq $true -and $d.founder -eq 'Founder One' -and $d.houseCount -eq 0 -and $d.documentCount -eq 0) "status=$($detail.Status)"
    $otherType = Call 'GET' "WomenCongregation/GetCongregation?id=$m1" $null $tokenA
    $otherDiocese = Call 'GET' "MenCongregation/GetCongregation?id=$m1" $null $tokenB
    Check 'T1b' 'A men presence read through the Women menu, or by diocese B, answers 404' ($otherType.Status -eq 404 -and $otherDiocese.Status -eq 404) "women=$($otherType.Status) dioceseB=$($otherDiocese.Status)"
    $opts = Call 'GET' 'MenCongregation/GetCongregationOptions' $null $tokenA
    Check 'T1c' 'GetCongregationOptions lists the two men presences of the diocese' ($opts.Status -eq 200 -and @($opts.Json.resultData | Where-Object { $_.congregationName -like "$tag*" }).Count -eq 2) ''

    # --- T2 edit ---
    $upd = Call 'PUT' 'MenCongregation/UpdateCongregation' @{ id = $m1; provinceId = $ids['v:ZM1']; arrivedOn = '1999-05-01'; status = 1; agreementSignedOn = '2000-01-01'; agreementValidTo = '2030-01-01'; contactName = 'Fr Contact'; contactEmail = 'contact@example.org'; contactPhone = '5550100'; notes = 'E2E notes' } $tokenA
    $row = Sql "SELECT CONCAT(ProvinceId, '|', ContactName, '|', CONVERT(char(10), AgreementValidTo, 23)) FROM dbo.CongregationPresence WHERE Id = $m1;" | Select-Object -First 1
    Check 'T2a' 'UpdateCongregation answers 200 "Updated Successfully." and stores the fields' ($upd.Status -eq 200 -and $upd.Json.statusMessage -eq 'Updated Successfully.' -and "$row" -eq "$($ids['v:ZM1'])|Fr Contact|2030-01-01") "row=$row"
    $noDate = Call 'PUT' 'MenCongregation/UpdateCongregation' @{ id = $m1; status = 2 } $tokenA
    $badAgreement = Call 'PUT' 'MenCongregation/UpdateCongregation' @{ id = $m1; status = 1; agreementSignedOn = '2020-01-02'; agreementValidTo = '2020-01-01' } $tokenA
    Check 'T2b' 'Withdrawn without a date and an agreement ending before signing answer 400 with the validator texts' ($noDate.Status -eq 400 -and $noDate.Raw -match 'Withdrawn On Is Required' -and $badAgreement.Status -eq 400 -and $badAgreement.Raw -match 'Agreement Valid To Cannot Be Before') ''
    $wrongProv = Call 'PUT' 'MenCongregation/UpdateCongregation' @{ id = $m1; status = 1; provinceId = $ids['v:ZM2'] } $tokenA
    Check 'T2c' 'A province of another congregation answers 422' ($wrongProv.Status -eq 422 -and $wrongProv.Json.statusMessage -eq 'The Selected Province Does Not Belong To The Congregation.') "status=$($wrongProv.Status)"
    $roUpd = Call 'PUT' 'MenCongregation/UpdateCongregation' @{ id = $m1; status = 1 } $tokenB
    $womenUpd = Call 'PUT' 'WomenCongregation/UpdateCongregation' @{ id = $m1; status = 1 } $tokenA
    Check 'T2d' 'Read Only (diocese B) answers 403; the Women menu updating a men presence answers 404' ($roUpd.Status -eq 403 -and $womenUpd.Status -eq 404) "ro=$($roUpd.Status) women=$($womenUpd.Status)"

    # --- T3 houses ---
    $hopts = Call 'GET' "MenCongregationHouse/GetHouseOptions?presenceId=$m1" $null $tokenA
    Check 'T3a' 'GetHouseOptions answers the 9 house types and no house yet' ($hopts.Status -eq 200 -and @($hopts.Json.resultData.houseTypes).Count -eq 9 -and @($hopts.Json.resultData.houses).Count -eq 0) ''
    $house = Call 'POST' 'MenCongregationHouse/SaveHouse' @{ presenceId = $m1; name = "$tag House"; houseTypeId = 2; parishId = $ids['pa:A1']; establishedOn = '1990-01-01'; city = 'Testville'; email = 'house@example.org'; isActive = $true } $tokenA
    $hid = [int]$house.Json.resultData
    Check 'T3b' 'SaveHouse answers 201 "Saved Successfully."' ($house.Status -eq 201 -and $house.Json.statusMessage -eq 'Saved Successfully.' -and $hid -gt 0) "status=$($house.Status) $($house.Raw)"
    $dupHouse = Call 'POST' 'MenCongregationHouse/SaveHouse' @{ presenceId = $m1; name = "$tag House"; houseTypeId = 2; isActive = $true } $tokenA
    Check 'T3c' 'A second house with the same name answers 409' ($dupHouse.Status -eq 409 -and $dupHouse.Json.statusMessage -eq 'A House With This Name Already Exists In This Congregation.') "status=$($dupHouse.Status)"
    $otherParish = Call 'POST' 'MenCongregationHouse/SaveHouse' @{ presenceId = $m1; name = "$tag House B"; houseTypeId = 2; parishId = $ids['pa:B1']; isActive = $true } $tokenA
    Check 'T3d' 'A parish of another diocese answers 422 "Not In The Diocese"' ($otherParish.Status -eq 422 -and $otherParish.Json.statusMessage -eq 'The Selected Parish Is Not In The Diocese.') "status=$($otherParish.Status)"
    $badDates = Call 'POST' 'MenCongregationHouse/SaveHouse' @{ presenceId = $m1; name = "$tag House C"; houseTypeId = 2; establishedOn = '2000-01-02'; closedOn = '2000-01-01'; isActive = $true } $tokenA
    Check 'T3e' 'Closed before established answers 400' ($badDates.Status -eq 400 -and $badDates.Raw -match 'Closed On Cannot Be Before Established On') "status=$($badDates.Status)"
    $hlist = Call 'GET' "MenCongregationHouse/GetHouses?presenceId=$m1&sortBy=parish" $null $tokenA
    Check 'T3f' 'GetHouses lists the house with its type and parish' ($hlist.Status -eq 200 -and $hlist.Json.resultData.totalCount -eq 1 -and $hlist.Json.resultData.items[0].houseTypeName -eq 'Friary' -and $hlist.Json.resultData.items[0].parishName -eq "$tag Parish A1") ''
    $hget = Call 'GET' "MenCongregationHouse/GetHouse?id=$hid" $null $tokenA
    $hupd = Call 'PUT' 'MenCongregationHouse/UpdateHouse' @{ id = $hid; name = "$tag House Renamed"; houseTypeId = 1; isActive = $true } $tokenA
    Check 'T3g' 'GetHouse answers the house; UpdateHouse answers 200 "Updated Successfully."' ($hget.Status -eq 200 -and $hget.Json.resultData.email -eq 'house@example.org' -and $hupd.Status -eq 200 -and $hupd.Json.statusMessage -eq 'Updated Successfully.') "get=$($hget.Status) update=$($hupd.Status)"
    $hWomen = Call 'GET' "WomenCongregationHouse/GetHouse?id=$hid" $null $tokenA
    $hB = Call 'GET' "MenCongregationHouse/GetHouse?id=$hid" $null $tokenB
    Check 'T3h' 'The house read through the Women menu, or by diocese B, answers 404' ($hWomen.Status -eq 404 -and $hB.Status -eq 404) "women=$($hWomen.Status) dioceseB=$($hB.Status)"

    # --- T4 list count and delete guard ---
    $plist = Call 'GET' "MenCongregation/GetCongregations?search=ZM1" $null $tokenA
    Check 'T4a' 'The Congregations list shows Houses = 1' ($plist.Json.resultData.items[0].houseCount -eq 1) "houses=$($plist.Json.resultData.items[0].houseCount)"
    $pdel = Call 'DELETE' "MenCongregation/DeleteCongregation?id=$m1" $null $tokenA
    Check 'T4b' 'Deleting a presence with a house answers 409 "In Use"' ($pdel.Status -eq 409 -and $pdel.Json.statusMessage -eq 'This Congregation Has Houses, Members, Parishes, Documents Or Works And Cannot Be Deleted.') "status=$($pdel.Status)"

    # --- T5 parish links (RC13) ---
    $popts = Call 'GET' "MenCongregationParish/GetParishOptions?presenceId=$m1&search=$([uri]::EscapeDataString($tag))" $null $tokenA
    $pnames = @($popts.Json.resultData | ForEach-Object { $_.name })
    Check 'T5a' 'Parish search lists the two parishes of the diocese only' ($popts.Status -eq 200 -and $pnames.Count -eq 2 -and -not ($pnames -contains "$tag Parish B1")) "got=$($pnames -join ',')"
    $link = Call 'POST' 'MenCongregationParish/SaveParish' @{ presenceId = $m1; parishId = $ids['pa:A1']; linkKind = 1; startedOn = '2010-01-01'; notes = 'Serves' } $tokenA
    $lid = [int]$link.Json.resultData
    Check 'T5b' 'Link Serves In answers 201' ($link.Status -eq 201 -and $lid -gt 0) "status=$($link.Status) $($link.Raw)"
    $popts2 = Call 'GET' "MenCongregationParish/GetParishOptions?presenceId=$m1&search=$([uri]::EscapeDataString($tag))" $null $tokenA
    $popts3 = Call 'GET' "MenCongregationParish/GetParishOptions?search=$([uri]::EscapeDataString($tag))" $null $tokenA
    Check 'T5c' 'The linked parish leaves the search of that congregation but stays in the house-form search' (@($popts2.Json.resultData).Count -eq 1 -and @($popts3.Json.resultData).Count -eq 2) ''
    $dupLink = Call 'POST' 'MenCongregationParish/SaveParish' @{ presenceId = $m1; parishId = $ids['pa:A1']; linkKind = 1; startedOn = '2011-01-01' } $tokenA
    Check 'T5d' 'A second open link to the same parish answers 409 "Already Linked"' ($dupLink.Status -eq 409 -and $dupLink.Json.statusMessage -eq 'This Congregation Is Already Linked To The Parish.') "status=$($dupLink.Status)"
    $ent = Call 'POST' 'MenCongregationParish/SaveParish' @{ presenceId = $m1; parishId = $ids['pa:A2']; linkKind = 2; startedOn = '2012-01-01'; agreementValidTo = '2032-01-01' } $tokenA
    $eid = [int]$ent.Json.resultData
    Check 'T5e' 'Entrusted on the Men menu answers 201' ($ent.Status -eq 201 -and $eid -gt 0) "status=$($ent.Status) $($ent.Raw)"
    $ent2 = Call 'POST' 'MenCongregationParish/SaveParish' @{ presenceId = $m2; parishId = $ids['pa:A2']; linkKind = 2; startedOn = '2013-01-01' } $tokenA
    Check 'T5f' 'A second congregation entrusted with the same parish answers 409 "Already Entrusted"' ($ent2.Status -eq 409 -and $ent2.Json.statusMessage -eq 'This Parish Is Already Entrusted To A Congregation.') "status=$($ent2.Status)"
    $wEnt = Call 'POST' 'WomenCongregationParish/SaveParish' @{ presenceId = $w1; parishId = $ids['pa:A1']; linkKind = 2; startedOn = '2013-01-01' } $tokenA
    Check 'T5g' 'Entrusted on the Women menu answers 422 "Only A Men''s Congregation"' ($wEnt.Status -eq 422 -and $wEnt.Json.statusMessage -eq "Only A Men's Congregation Can Be Entrusted With A Parish.") "status=$($wEnt.Status)"
    $wServe = Call 'POST' 'WomenCongregationParish/SaveParish' @{ presenceId = $w1; parishId = $ids['pa:A1']; linkKind = 1; startedOn = '2013-01-01' } $tokenA
    $agreeServe = Call 'POST' 'MenCongregationParish/SaveParish' @{ presenceId = $m2; parishId = $ids['pa:A1']; linkKind = 1; startedOn = '2013-01-01'; agreementValidTo = '2020-01-01' } $tokenA
    Check 'T5h' 'Serves In on the Women menu answers 201; an agreement on a Serves In link answers 400' ($wServe.Status -eq 201 -and $agreeServe.Status -eq 400 -and $agreeServe.Raw -match 'Applies Only To An Entrusted Parish') "women=$($wServe.Status) agreement=$($agreeServe.Status)"
    $lupd = Call 'PUT' 'MenCongregationParish/UpdateParish' @{ id = $lid; linkKind = 1; startedOn = '2009-01-01'; notes = 'Updated' } $tokenA
    Check 'T5i' 'UpdateParish answers 200 "Updated Successfully."' ($lupd.Status -eq 200 -and $lupd.Json.statusMessage -eq 'Updated Successfully.') "status=$($lupd.Status)"
    $early = Call 'PUT' 'MenCongregationParish/EndParish' @{ id = $eid; endedOn = '2011-01-01' } $tokenA
    $end = Call 'PUT' 'MenCongregationParish/EndParish' @{ id = $eid; endedOn = '2020-06-30' } $tokenA
    $end2 = Call 'PUT' 'MenCongregationParish/EndParish' @{ id = $eid; endedOn = '2020-07-01' } $tokenA
    Check 'T5j' 'End before the start 400; EndParish 200 "Parish Link Ended Successfully."; ending again 409' ($early.Status -eq 400 -and $end.Status -eq 200 -and $end.Json.statusMessage -eq 'Parish Link Ended Successfully.' -and $end2.Status -eq 409) "early=$($early.Status) end=$($end.Status) again=$($end2.Status)"
    $ent3 = Call 'POST' 'MenCongregationParish/SaveParish' @{ presenceId = $m2; parishId = $ids['pa:A2']; linkKind = 2; startedOn = '2020-07-01' } $tokenA
    Check 'T5k' 'Once the Entrusted link has ended, another men congregation can be entrusted with the parish' ($ent3.Status -eq 201) "status=$($ent3.Status)"
    $ended = Call 'GET' "MenCongregationParish/GetParishes?presenceId=$m1&status=2" $null $tokenA
    $current = Call 'GET' "MenCongregationParish/GetParishes?presenceId=$m1&status=1&linkKind=1" $null $tokenA
    Check 'T5l' 'GetParishes filters ended (1) and current Serves In (1) links' ($ended.Json.resultData.totalCount -eq 1 -and $ended.Json.resultData.items[0].endedOn -like '2020-06-30*' -and $current.Json.resultData.totalCount -eq 1 -and $current.Json.resultData.items[0].notes -eq 'Updated') ''
    $bLinks = Call 'GET' "MenCongregationParish/GetParishes?presenceId=$m1" $null $tokenB
    Check 'T5m' 'Diocese B sees no link of diocese A''s presence' ($bLinks.Status -eq 200 -and $bLinks.Json.resultData.totalCount -eq 0) "total=$($bLinks.Json.resultData.totalCount)"

    # --- T6 documents ---
    $types = Call 'GET' 'MenCongregationDocument/GetDocumentTypeOptions' $null $tokenA
    Check 'T6a' 'GetDocumentTypeOptions answers the 5 document types' ($types.Status -eq 200 -and @($types.Json.resultData).Count -eq 5) ''
    $doc = Upload 'MenCongregationDocument/SaveDocument' @{ presenceId = $m1; documentTypeId = 2; houseId = $hid; title = "$tag Consent"; documentDate = '2001-01-01'; validTo = '2031-01-01' } $pdf 'Bishop Consent.pdf' $tokenA
    $docId = [int]$doc.Json.resultData
    Check 'T6b' 'Upload a PDF answers 201 "Saved Successfully."' ($doc.Status -eq 201 -and $doc.Json.statusMessage -eq 'Saved Successfully.' -and $docId -gt 0) "status=$($doc.Status) $($doc.Raw)"
    $stored = Sql "SELECT CONCAT(FileName, '|', ContentType, '|', SizeBytes) FROM dbo.CongregationDocument WHERE Id = $docId;" | Select-Object -First 1
    Check 'T6c' 'The row holds a server-chosen name, application/pdf and the size' ("$stored" -match '^[0-9a-f]{32}\.pdf\|application/pdf\|' + $pdf.Length + '$') "row=$stored"
    $fake = Upload 'MenCongregationDocument/SaveDocument' @{ presenceId = $m1; documentTypeId = 2; title = "$tag Fake" } $gif 'fake.pdf' $tokenA
    $big = New-Object byte[] (5 * 1024 * 1024 + 1)
    [Array]::Copy($pdf, $big, $pdf.Length)
    $tooBig = Upload 'MenCongregationDocument/SaveDocument' @{ presenceId = $m1; documentTypeId = 2; title = "$tag Big" } $big 'big.pdf' $tokenA
    Check 'T6d' 'A GIF renamed .pdf and a file over 5 MB answer 400 with the validator texts' ($fake.Status -eq 400 -and $fake.Raw -match 'Must Be A PDF, JPEG Or PNG' -and $tooBig.Status -eq 400 -and $tooBig.Raw -match '5 MB Or Smaller') "fake=$($fake.Status) big=$($tooBig.Status)"
    $otherHouse = Upload 'WomenCongregationDocument/SaveDocument' @{ presenceId = $w1; documentTypeId = 2; houseId = $hid; title = "$tag Wrong House" } $pdf 'w.pdf' $tokenA
    Check 'T6e' 'A house of another congregation answers 422' ($otherHouse.Status -eq 422 -and $otherHouse.Json.statusMessage -eq 'The Selected House Does Not Belong To The Congregation.') "status=$($otherHouse.Status)"
    $dlist = Call 'GET' "MenCongregationDocument/GetDocuments?presenceId=$m1&documentTypeId=2" $null $tokenA
    Check 'T6f' 'GetDocuments lists the document with its type and house' ($dlist.Status -eq 200 -and $dlist.Json.resultData.totalCount -eq 1 -and $dlist.Json.resultData.items[0].houseName -eq "$tag House Renamed" -and $dlist.Json.resultData.items[0].documentTypeName -like 'Bishop*') ''
    $dl = Download "MenCongregationDocument/GetDocumentFile?id=$docId" $tokenA
    Check 'T6g' 'Download answers the same bytes as application/pdf with the original name and nosniff' ($dl.Status -eq 200 -and $dl.Type -eq 'application/pdf' -and $dl.Name -eq 'Bishop Consent.pdf' -and $dl.NoSniff -and [System.Linq.Enumerable]::SequenceEqual([byte[]]$dl.Bytes, [byte[]]$pdf)) "status=$($dl.Status) type=$($dl.Type) name=$($dl.Name)"
    $dlWomen = Download "WomenCongregationDocument/GetDocumentFile?id=$docId" $tokenA
    $dlB = Download "MenCongregationDocument/GetDocumentFile?id=$docId" $tokenB
    Check 'T6h' 'The file through the Women menu, or for diocese B, answers 404' ($dlWomen.Status -eq 404 -and $dlB.Status -eq 404) "women=$($dlWomen.Status) dioceseB=$($dlB.Status)"

    # --- T7 security ---
    Check 'T7a' 'Anonymous calls to the house, parish and document endpoints answer 401' ((Call 'GET' "MenCongregationHouse/GetHouses?presenceId=$m1").Status -eq 401 -and (Call 'GET' "MenCongregationParish/GetParishes?presenceId=$m1").Status -eq 401 -and (Download "MenCongregationDocument/GetDocumentFile?id=$docId" $null).Status -eq 401) ''
    $noRight = Call 'GET' "WomenCongregationParish/GetParishes?presenceId=$w1" $null $tokenB
    $roWrite = Call 'POST' 'MenCongregationHouse/SaveHouse' @{ presenceId = $m1; name = 'X'; houseTypeId = 1 } $tokenB
    Check 'T7b' 'No right on 72 answers 403; Read Only on 71 answers 403 on a write' ($noRight.Status -eq 403 -and $roWrite.Status -eq 403) "noRight=$($noRight.Status) roWrite=$($roWrite.Status)"

    # --- T8 deletes and the guard released ---
    $ddel = Call 'DELETE' "MenCongregationDocument/DeleteDocument?id=$docId" $null $tokenA
    $dlAfter = Download "MenCongregationDocument/GetDocumentFile?id=$docId" $tokenA
    Check 'T8a' 'DeleteDocument answers 200 "Deleted Successfully." and the file is gone (404)' ($ddel.Status -eq 200 -and $ddel.Json.statusMessage -eq 'Deleted Successfully.' -and $dlAfter.Status -eq 404) "delete=$($ddel.Status) after=$($dlAfter.Status)"
    $hdel = Call 'DELETE' "MenCongregationHouse/DeleteHouse?id=$hid" $null $tokenA
    $stillLinked = Call 'DELETE' "MenCongregation/DeleteCongregation?id=$m1" $null $tokenA
    Check 'T8b' 'DeleteHouse answers 200; the presence is still refused while parish links remain (409)' ($hdel.Status -eq 200 -and $stillLinked.Status -eq 409) "house=$($hdel.Status) presence=$($stillLinked.Status)"
    $l1 = Call 'DELETE' "MenCongregationParish/DeleteParish?id=$lid" $null $tokenA
    $l2 = Call 'DELETE' "MenCongregationParish/DeleteParish?id=$eid" $null $tokenA
    $pdel2 = Call 'DELETE' "MenCongregation/DeleteCongregation?id=$m1" $null $tokenA
    Check 'T8c' 'DeleteParish answers 200 twice; with no child left the presence delete answers 200' ($l1.Status -eq 200 -and $l2.Status -eq 200 -and $pdel2.Status -eq 200 -and $pdel2.Json.statusMessage -eq 'Deleted Successfully.') "links=$($l1.Status),$($l2.Status) presence=$($pdel2.Status)"
}
finally {
    $files = Sql "SELECT FileName FROM dbo.CongregationDocument x INNER JOIN dbo.CongregationPresence p ON p.Id = x.PresenceId INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%' AND x.IsDeleted = 0;"
    Sql $cleanup | Out-Null
    $left = Sql "SELECT (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'$tag%') + (SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'$tag%') + (SELECT COUNT(1) FROM dbo.Parish WHERE Code LIKE N'ZZRC1%') + (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email LIKE N'%$suffix');" | Select-Object -First 1
    Write-Output "Rows left after cleanup: $left"
    if ($files) { Write-Output "Document files of undeleted rows under Doc_BasePath/Congregations/Documents: $($files -join ', ')" }
}

$failed = @($results | Where-Object { -not $_.Ok }).Count
Write-Output ''
Write-Output ('{0} cases, {1} passed, {2} failed' -f $results.Count, ($results.Count - $failed), $failed)
exit $failed
