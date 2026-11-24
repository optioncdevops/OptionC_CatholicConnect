# End-to-end checks of phase RC0 part A (the Acutis congregation master, provinces, logo and the review of the dioceses' requests) against a RUNNING
# ParishAcutis API and the development database. Read .claude/phases/ReligiousCongregation/phase-0-master-and-requests/TEST.md for the case list
# (T2 to T7, T10 to T12, T16). The Diocese side (T8, T9, T13 to T15) is part B and has its own script.
#
# Prerequisites: the API is running (dotnet run --project Source/Backend/src/Services/ParishAcutis/CatholicConnect.ParishAcutis.API --launch-profile http),
# scripts 460 to 466 are applied. No account or password of the system is needed: the script creates its own temporary fictional Acutis accounts (role 1
# Acutis Admin with the rights of script 463, role 2 without them; a random password made in the script, stored through dbo.usp_Password_Encrypt), a
# fictional diocese and its requests, and removes every row it made at the end, whatever the result.
# Secrets are never written in this file: the database comes from the environment of the shell that runs it.
#   $env:SQLCMDSERVER, $env:SQLCMDDBNAME, and for a SQL login $env:SQLCMDUSER, $env:SQLCMDPASSWORD
# Optional: $env:ACUTIS_API_BASE (default http://localhost:5081/api/v1)
# Result: one line per case (PASS / FAIL) and a count; the exit code is the number of failures.

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$base = if ($env:ACUTIS_API_BASE) { $env:ACUTIS_API_BASE } else { 'http://localhost:5081/api/v1' }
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
        return @{ Status = [int]$resp.StatusCode; Raw = $raw; Json = $json }
    }
}

# A multipart PUT of the logo (Windows PowerShell 5.1 has no -Form): the congregation id and one file.
function UploadLogo([int]$Id, [byte[]]$Bytes, [string]$FileName, [string]$Token) {
    $client = New-Object System.Net.Http.HttpClient
    try {
        $client.DefaultRequestHeaders.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $Token)
        $content = New-Object System.Net.Http.MultipartFormDataContent
        $content.Add((New-Object System.Net.Http.StringContent([string]$Id)), 'id')
        $file = New-Object System.Net.Http.ByteArrayContent(, $Bytes)
        $content.Add($file, 'image', $FileName)
        $response = $client.PutAsync("$base/Congregation/SaveCongregationLogo", $content).Result
        $raw = $response.Content.ReadAsStringAsync().Result
        $json = $null
        try { $json = $raw | ConvertFrom-Json } catch { }
        return @{ Status = [int]$response.StatusCode; Raw = $raw; Json = $json }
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

$suffix = '@e2e-rc0.catholicconnect.local'
$tag = 'ZZ E2E RC0'
$adminPassword = 'E2e#Rc0' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'a1'
$cleanup = "DELETE p FROM dbo.CongregationPresence p INNER JOIN dbo.Congregation c ON c.Id = p.CongregationId WHERE c.Name LIKE N'$tag%';
            DELETE FROM dbo.CongregationRequest WHERE Name LIKE N'$tag%';
            DELETE v FROM dbo.CongregationProvince v INNER JOIN dbo.Congregation c ON c.Id = v.CongregationId WHERE c.Name LIKE N'$tag%';
            DELETE FROM dbo.Congregation WHERE Name LIKE N'$tag%';
            DELETE FROM dbo.Diocese WHERE Name LIKE N'$tag%';
            DELETE FROM ParishAcutis.UserDetails WHERE Email LIKE N'%$suffix';"
$png = [byte[]](0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3, 4)

try {
    Sql $cleanup | Out-Null
    Sql "DECLARE @pa varbinary(512);
         EXEC dbo.usp_Password_Encrypt @Password = N'$adminPassword', @PasswordEncrypted = @pa OUTPUT;
         INSERT INTO ParishAcutis.UserDetails (Email, PasswordEncrypted, FirstName, LastName, RoleId, IsActive, IsLocked, IsDeleted) VALUES
         (N'admin$suffix', @pa, N'Admin', N'Rc0', 1, 1, 0, 0), (N'norights$suffix', @pa, N'No', N'Rights', 2, 1, 0, 0);
         INSERT INTO dbo.Diocese (Name) VALUES (N'$tag Diocese');" | Out-Null
    $dioceseId = [int](Sql "SELECT Id FROM dbo.Diocese WHERE Name = N'$tag Diocese';" | Select-Object -First 1)

    $token = (Call 'POST' 'Authentication/SignIn' @{ email = "admin$suffix"; password = $adminPassword }).Json.resultData.token
    $weak = (Call 'POST' 'Authentication/SignIn' @{ email = "norights$suffix"; password = $adminPassword }).Json.resultData.token

    # --- T16 security ---
    Check 'T16a' 'Anonymous call answers 401' ((Call 'GET' 'Congregation/GetCongregations').Status -eq 401) ''
    Check 'T16b' 'A role without the right answers 403 on both features' ((Call 'GET' 'Congregation/GetCongregations' $null $weak).Status -eq 403 -and (Call 'GET' 'CongregationRequest/GetRequests' $null $weak).Status -eq 403) ''

    # --- T2, T3, T5 congregation ---
    $men = @{ congregationType = 1; name = "$tag Society"; abbreviation = 'ZER'; canonicalRight = 1; instituteForm = 1; isClerical = $true; foundedYear = 1540; website = 'https://example.org'; isActive = $true }
    $add = Call 'POST' 'Congregation/SaveCongregation' $men $token
    $cid = [int]$add.Json.resultData
    Check 'T2a' 'Add a men congregation answers 201 "Saved Successfully."' ($add.Status -eq 201 -and $add.Json.statusMessage -eq 'Saved Successfully.' -and $cid -gt 0) "status=$($add.Status)"
    $dup = Call 'POST' 'Congregation/SaveCongregation' $men $token
    Check 'T3' 'The same name in the same type answers 409 with the duplicate message' ($dup.Status -eq 409 -and $dup.Json.statusMessage -eq 'A Congregation With This Name Already Exists.') "status=$($dup.Status)"
    $women = @{ congregationType = 2; name = "$tag Society"; canonicalRight = 2; instituteForm = 1; isClerical = $true; homeDioceseId = $dioceseId; isActive = $true }
    $bad = Call 'POST' 'Congregation/SaveCongregation' $women $token
    Check 'T5a' 'A women congregation with Clerical Or Lay answers 400 with the validator message' ($bad.Status -eq 400 -and $bad.Raw -match "Applies Only To A Men") "status=$($bad.Status)"
    $women.Remove('homeDioceseId'); $women['isClerical'] = $null
    $bad2 = Call 'POST' 'Congregation/SaveCongregation' $women $token
    Check 'T5b' 'Diocesan right without a home diocese answers 400' ($bad2.Status -eq 400 -and $bad2.Raw -match 'Home Diocese Is Required') "status=$($bad2.Status)"
    $women['homeDioceseId'] = $dioceseId
    $wadd = Call 'POST' 'Congregation/SaveCongregation' $women $token
    $wid = [int]$wadd.Json.resultData
    Check 'T2b' 'The same name as a women congregation of diocesan right is accepted' ($wadd.Status -eq 201) "status=$($wadd.Status)"
    $men['id'] = $cid; $men['abbreviation'] = 'ZER1'
    $upd = Call 'PUT' 'Congregation/UpdateCongregation' $men $token
    Check 'T2c' 'Update answers 200 "Updated Successfully."' ($upd.Status -eq 200 -and $upd.Json.statusMessage -eq 'Updated Successfully.') "status=$($upd.Status)"
    $list = Call 'GET' "Congregation/GetCongregations?congregationType=1&search=$([uri]::EscapeDataString($tag))&sortBy=name&pageSize=10" $null $token
    Check 'T2d' 'The list is paged, searched and filtered by type in SQL' ($list.Status -eq 200 -and $list.Json.resultData.totalCount -eq 1 -and $list.Json.resultData.items[0].abbreviation -eq 'ZER1') "total=$($list.Json.resultData.totalCount)"
    $get = Call 'GET' "Congregation/GetCongregation?id=$cid" $null $token
    Check 'T2e' 'Get answers the congregation without a stored file name' ($get.Status -eq 200 -and $get.Json.resultData.foundedYear -eq 1540 -and $get.Raw -notmatch 'logoFileName') ''

    # --- T6 provinces ---
    $prov = Call 'POST' 'CongregationProvince/SaveProvince' @{ congregationId = $cid; name = "$tag East"; city = 'Town'; isActive = $true } $token
    $pid2 = [int]$prov.Json.resultData
    Check 'T6a' 'Add a province answers 201' ($prov.Status -eq 201 -and $pid2 -gt 0) "status=$($prov.Status)"
    $pdup = Call 'POST' 'CongregationProvince/SaveProvince' @{ congregationId = $cid; name = "$tag East"; isActive = $true } $token
    Check 'T6b' 'A duplicate province name answers 409' ($pdup.Status -eq 409 -and $pdup.Json.statusMessage -eq 'A Province With This Name Already Exists In This Congregation.') "status=$($pdup.Status)"
    $pupd = Call 'PUT' 'CongregationProvince/UpdateProvince' @{ id = $pid2; name = "$tag East"; city = 'City'; isActive = $true } $token
    $plist = Call 'GET' "CongregationProvince/GetProvinces?congregationId=$cid" $null $token
    Check 'T6c' 'Update and list the provinces' ($pupd.Status -eq 200 -and $plist.Json.resultData.totalCount -eq 1 -and $plist.Json.resultData.items[0].city -eq 'City') ''

    # --- T4 in use ---
    $inUse = Call 'DELETE' "Congregation/DeleteCongregation?id=$cid" $null $token
    Check 'T4a' 'Delete a congregation with a province answers 409 "In Use"' ($inUse.Status -eq 409 -and $inUse.Json.statusMessage -eq 'This Congregation Cannot Be Deleted Because It Still Has Dioceses, Provinces Or Active Portal Users.') "status=$($inUse.Status)"
    $pdel = Call 'DELETE' "CongregationProvince/DeleteProvince?id=$pid2" $null $token
    Check 'T6d' 'Delete the free province answers 200' ($pdel.Status -eq 200 -and $pdel.Json.statusMessage -eq 'Deleted Successfully.') ''

    # --- T7 logo ---
    $up = UploadLogo $cid $png 'crest.png' $token
    Check 'T7a' 'Upload a PNG logo answers 200' ($up.Status -eq 200 -and $up.Json.statusMessage -eq 'Updated Successfully.') "status=$($up.Status)"
    $logo = Call 'GET' "Congregation/GetCongregationLogo?id=$cid" $null $token
    Check 'T7b' 'Download the logo answers the image file' ($logo.Status -eq 200 -and "$($logo.Type)" -match 'image/png') "status=$($logo.Status)"
    $stored = Sql "SELECT LogoFileName FROM dbo.Congregation WHERE Id = $cid;" | Select-Object -First 1
    Check 'T7c' 'The stored file name is chosen by the server' ("$stored" -ne 'crest.png' -and "$stored" -match '^[0-9a-f]{32}\.png$') ''
    $wrong = UploadLogo $cid ([byte[]](1, 2, 3, 4)) 'crest.gif' $token
    Check 'T7d' 'A file that is not PNG or JPEG answers 400' ($wrong.Status -eq 400 -and $wrong.Raw -match 'PNG Or JPEG') "status=$($wrong.Status)"
    $big = New-Object byte[] (1048577); [Array]::Copy($png, $big, $png.Length)
    $large = UploadLogo $cid $big 'big.png' $token
    Check 'T7e' 'A file over 1 MB answers 400 (validator or request limit)' ($large.Status -eq 400 -or $large.Status -eq 413) "status=$($large.Status)"
    $rm = Call 'DELETE' "Congregation/DeleteCongregationLogo?id=$cid" $null $token
    Check 'T7f' 'Remove the logo answers 200 and the file is gone' ($rm.Status -eq 200 -and (Call 'GET' "Congregation/GetCongregationLogo?id=$cid" $null $token).Status -eq 404) "status=$($rm.Status)"

    # --- T10 to T12 requests (sent through the procedure, as the Diocese API will) ---
    Sql "EXEC dbo.usp_CongregationRequest_Manage @ActionId = 1, @DioceseId = $dioceseId, @CongregationType = 1, @Name = N'$tag New Order', @Abbreviation = N'ZNO', @ProvinceName = N'$tag Province', @CreatedBy = 1;
         EXEC dbo.usp_CongregationRequest_Manage @ActionId = 1, @DioceseId = $dioceseId, @CongregationType = 1, @Name = N'$tag Link Me', @CreatedBy = 1;
         EXEC dbo.usp_CongregationRequest_Manage @ActionId = 1, @DioceseId = $dioceseId, @CongregationType = 1, @Name = N'$tag Reject Me', @CreatedBy = 1;
         EXEC dbo.usp_CongregationRequest_Manage @ActionId = 1, @DioceseId = $dioceseId, @CongregationType = 1, @Name = N'$tag Diocesan Order', @CanonicalRight = 2, @InstituteForm = 1, @IsClerical = 1, @CreatedBy = 1;" | Out-Null
    $reqs = Call 'GET' "CongregationRequest/GetRequests?status=1&search=$([uri]::EscapeDataString($tag))&pageSize=20" $null $token
    $ids = @{}; foreach ($r in $reqs.Json.resultData.items) { $ids[$r.name] = $r.id }
    Check 'T10a' 'The pending requests are listed for the review' ($reqs.Status -eq 200 -and $reqs.Json.resultData.totalCount -eq 4) "total=$($reqs.Json.resultData.totalCount)"
    $review = Call 'GET' "CongregationRequest/GetRequest?id=$($ids["$tag New Order"])" $null $token
    Check 'T10b' 'The review page lists similar congregations of the same type' ($review.Status -eq 200 -and @($review.Json.resultData.similarCongregations | Where-Object { $_.id -eq $cid }).Count -eq 1) ''
    $appr = Call 'PUT' 'CongregationRequest/ApproveRequest' @{ id = $ids["$tag New Order"] } $token
    $made = Sql "SELECT CONCAT((SELECT COUNT(1) FROM dbo.Congregation WHERE Name = N'$tag New Order'), '|', (SELECT COUNT(1) FROM dbo.CongregationPresence p INNER JOIN dbo.Congregation c ON c.Id = p.CongregationId WHERE c.Name = N'$tag New Order' AND p.DioceseId = $dioceseId AND p.ProvinceId IS NOT NULL), '|', (SELECT Status FROM dbo.CongregationRequest WHERE Name = N'$tag New Order'));" | Select-Object -First 1
    Check 'T10c' 'Approve As New answers 200 and creates the master, the presence with its province and marks the request Approved' ($appr.Status -eq 200 -and $appr.Json.statusMessage -eq 'Request Approved Successfully.' -and "$made" -eq '1|1|2') "made=$made"
    $plain = Sql "SELECT CONCAT(CanonicalRight, '|', InstituteForm, '|', ISNULL(CAST(HomeDioceseId AS nvarchar(20)), N'-')) FROM dbo.Congregation WHERE Name = N'$tag New Order';" | Select-Object -First 1
    Check 'T10g' 'A request that states no canonical right or form is approved as Pontifical / Religious Institute without a home diocese (scripts 483, 484)' ("$plain".Trim() -eq '1|1|-') "master=$plain"
    # Owner decision 2026-11-24: a Diocesan request approved as new creates a Diocesan master whose Home Diocese is the requesting diocese.
    $reviewD = Call 'GET' "CongregationRequest/GetRequest?id=$($ids["$tag Diocesan Order"])" $null $token
    Check 'T10h' 'The review page returns the stated canonical right, form and Clerical Or Lay' ($reviewD.Status -eq 200 -and $reviewD.Json.resultData.request.canonicalRight -eq 2 -and $reviewD.Json.resultData.request.instituteForm -eq 1 -and $reviewD.Json.resultData.request.isClerical -eq $true) "status=$($reviewD.Status)"
    $apprD = Call 'PUT' 'CongregationRequest/ApproveRequest' @{ id = $ids["$tag Diocesan Order"] } $token
    $madeD = Sql "SELECT CONCAT(CanonicalRight, '|', HomeDioceseId, '|', InstituteForm, '|', CAST(IsClerical AS int)) FROM dbo.Congregation WHERE Name = N'$tag Diocesan Order';" | Select-Object -First 1
    Check 'T10i' 'Approve As New of a Diocesan request creates a Diocesan master whose Home Diocese is the requesting diocese' ($apprD.Status -eq 200 -and "$madeD".Trim() -eq "2|$dioceseId|1|1") "status=$($apprD.Status) master=$madeD"
    $again = Call 'PUT' 'CongregationRequest/ApproveRequest' @{ id = $ids["$tag New Order"] } $token
    Check 'T10d' 'Approving again answers 409 "No Longer Pending"' ($again.Status -eq 409 -and $again.Json.statusMessage -eq 'This Request Is No Longer Pending.') "status=$($again.Status)"
    $mismatch = Call 'PUT' 'CongregationRequest/ApproveRequest' @{ id = $ids["$tag Link Me"]; congregationId = $wid } $token
    $still = Sql "SELECT CONCAT(Status, '|', (SELECT COUNT(1) FROM dbo.CongregationPresence WHERE CongregationId = $wid)) FROM dbo.CongregationRequest WHERE Id = $($ids["$tag Link Me"]);" | Select-Object -First 1
    Check 'T11' 'Linking a congregation of the other type answers 422 and changes no row' ($mismatch.Status -eq 422 -and $mismatch.Json.statusMessage -eq 'The Selected Congregation Is Of The Other Type.' -and "$still" -eq '1|0') "still=$still"
    $link = Call 'PUT' 'CongregationRequest/ApproveRequest' @{ id = $ids["$tag Link Me"]; congregationId = $cid } $token
    Check 'T10e' 'Link To Existing of the same type answers 200 and returns the presence' ($link.Status -eq 200 -and $link.Json.resultData.congregationId -eq $cid -and $link.Json.resultData.presenceId -gt 0) "status=$($link.Status)"
    $inUse2 = Call 'DELETE' "Congregation/DeleteCongregation?id=$cid" $null $token
    Check 'T4b' 'Delete a congregation present in a diocese answers 409' ($inUse2.Status -eq 409) "status=$($inUse2.Status)"
    $noNote = Call 'PUT' 'CongregationRequest/RejectRequest' @{ id = $ids["$tag Reject Me"]; reviewNote = '  ' } $token
    Check 'T12a' 'Reject without a note answers 400' ($noNote.Status -eq 400 -and $noNote.Raw -match 'A Note Is Required') "status=$($noNote.Status)"
    $rej = Call 'PUT' 'CongregationRequest/RejectRequest' @{ id = $ids["$tag Reject Me"]; reviewNote = 'Not a religious congregation.' } $token
    $st = Sql "SELECT Status FROM dbo.CongregationRequest WHERE Id = $($ids["$tag Reject Me"]);" | Select-Object -First 1
    Check 'T12b' 'Reject with a note answers 200 and the status is Rejected' ($rej.Status -eq 200 -and $rej.Json.statusMessage -eq 'Request Rejected Successfully.' -and "$st" -eq '3') "status=$($rej.Status)"
    $ro = Call 'PUT' 'CongregationRequest/RejectRequest' @{ id = $ids["$tag Reject Me"]; reviewNote = 'x' } $weak
    Check 'T16c' 'A role without the right cannot reject (403)' ($ro.Status -eq 403) "status=$($ro.Status)"
}
finally {
    Sql $cleanup | Out-Null
}

$failed = @($results | Where-Object { -not $_.Ok }).Count
Write-Output ''
Write-Output ('{0} cases, {1} passed, {2} failed' -f $results.Count, ($results.Count - $failed), $failed)
exit $failed
