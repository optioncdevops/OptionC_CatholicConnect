# End-to-end checks of phase 2 (Acutis Data Acquisition: the SupportData controller, node 1 Diocese Role, 2 Parish Role, 3 Country, 4 State) against a
# RUNNING ParishAcutis API and the development database. Case list: .claude/phases/ParishAcutis/phase-2-data-acquisition/TEST.md.
#
# Prerequisites: the API is running (direct: dotnet run --project Source/Backend/src/Services/ParishAcutis/CatholicConnect.ParishAcutis.API --launch-profile http --no-build;
# behind the gateway: the same project with --launch-profile https plus the gateway, then ACUTIS_API_BASE=http://localhost:5080/parish-acutis/api/v1),
# scripts 019 to 027, 050, 051 and 052 are applied. No account or password of the system is needed: the script creates its own temporary fictional accounts (e-mail ending
# @e2e.catholicconnect.local, a random password made in the script, stored through dbo.usp_Password_Encrypt as PasswordEncrypted, script 050) in ParishAcutis.UserDetails
# (script 051; two cases also use a Diocese or Parish style account row of dbo.UserDetails as the holder of a role) and removes everything it created in the finally block (accounts, rights, and every
# role, country and state whose name starts with "E2E"). Secrets are never written in this file: the database comes from the environment of the shell
# that runs it.
#   $env:SQLCMDSERVER, $env:SQLCMDDBNAME, $env:SQLCMDUSER, $env:SQLCMDPASSWORD   the development database (temporary accounts, checks of stored values, plan check)
# Optional: $env:ACUTIS_API_BASE (default http://localhost:5081/api/v1)
#
# What it touches besides its own rows, and puts back in the finally block: the rights rows of the Acutis roles 2 to 5 are snapshotted first, role 2 (Read Only) and
# role 3 (Read/Write) get the Data Acquisition feature (8) for the run (marked by CreatedBy = -99999) and everything is put back afterwards.
# Acutis roles (script 051): 1 Acutis Admin, 2 Member Service, 3 Developer PM, 4 Developer, 5 Clerical (the legacy 36 to 40). The last block (DB-2) inserts 100,000 roles, countries and
# states inside a transaction, times every list call of the procedure and rolls the transaction back.
# Result: one line per case (PASS / FAIL) and a count; the exit code is the number of failures.

$ErrorActionPreference = 'Stop'
$base = if ($env:ACUTIS_API_BASE) { $env:ACUTIS_API_BASE } else { 'http://localhost:5081/api/v1' }
$results = New-Object System.Collections.Generic.List[object]
$allRaw = New-Object System.Text.StringBuilder

function Call([string]$Method, [string]$Path, $Body = $null, [string]$Token = $null) {
    $headers = @{}
    if ($Token) { $headers['Authorization'] = "Bearer $Token" }
    $args2 = @{ Uri = "$base/$Path"; Method = $Method; Headers = $headers; UseBasicParsing = $true; ContentType = 'application/json; charset=utf-8' }
    if ($null -ne $Body) { $args2['Body'] = [Text.Encoding]::UTF8.GetBytes(($Body | ConvertTo-Json -Compress)) }
    try {
        $r = Invoke-WebRequest @args2
        $out = @{ Status = [int]$r.StatusCode; Raw = $r.Content; Json = ($r.Content | ConvertFrom-Json) }
    }
    catch {
        $resp = $_.Exception.Response
        if ($null -eq $resp) { throw }
        $reader = New-Object System.IO.StreamReader($resp.GetResponseStream())
        $raw = $reader.ReadToEnd()
        $json = $null
        try { $json = $raw | ConvertFrom-Json } catch { }
        $out = @{ Status = [int]$resp.StatusCode; Raw = $raw; Json = $json }
    }
    [void]$allRaw.AppendLine($out.Raw)
    return $out
}

function Check([string]$Id, [string]$Case, [bool]$Ok, [string]$Detail = '') {
    $results.Add([pscustomobject]@{ Id = $Id; Case = $Case; Ok = $Ok; Detail = $Detail })
    $mark = if ($Ok) { 'PASS' } else { 'FAIL' }
    Write-Output ('{0}  {1}  {2}  {3}' -f $mark, $Id, $Case, $Detail)
}

function Sql([string]$Query) {
    & sqlcmd -C -I -b -h -1 -W -Q "SET NOCOUNT ON; $Query"
}

function SqlValue([string]$Query) {
    return ((Sql $Query) | Select-Object -First 1)
}

# Title Case: every word starts with a capital letter or a digit, and the message ends with a period.
function IsTitleCase([string]$Message) {
    if (-not $Message -or -not $Message.EndsWith('.')) { return $false }
    foreach ($word in ($Message.TrimEnd('.') -split ' ')) {
        if ($word.Length -gt 0 -and $word[0] -cmatch '[a-z]') { return $false }
    }
    return $true
}

function Names($Response) { return @($Response.Json.resultData.items | ForEach-Object { $_.name }) }

$suffix = '@e2e.catholicconnect.local'
$tempPassword = 'E2e#Temp' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'a1'
$grantedRights = $false
$baseline = @()
$messages = New-Object System.Collections.Generic.List[string]

function Column([string]$Query) { return @(Sql $Query | Where-Object { $_ -ne '' }) }

# The rights rows of roles 2 to 5 as they were before the run (rows added by the run are removed, changed rights are restored).
function RestoreAcutisRights() {
    $ids = if ($baseline.Count -gt 0) { (($baseline | ForEach-Object { ($_ -split '\|')[0] }) -join ',') } else { '-1' }
    Sql "DELETE FROM ParishAcutis.ModuleRight WHERE RoleId IN (2, 3, 4, 5) AND Id NOT IN ($ids);" | Out-Null
    foreach ($line in $baseline) {
        $p = $line -split '\|'
        Sql "UPDATE ParishAcutis.ModuleRight SET AccessRight = $($p[2]) WHERE Id = $($p[0]) AND AccessRight <> $($p[2]);" | Out-Null
    }
}

function Cleanup() {
    Sql "DELETE FROM Parish.Family WHERE ParishId IN (SELECT Id FROM dbo.Parish WHERE Code LIKE N'E2E2-P%');
         DELETE FROM Parish.ModuleRight WHERE RoleId IN (SELECT Id FROM dbo.Role WHERE Name LIKE N'E2E%');
         DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM dbo.Parish WHERE Code LIKE N'E2E2-P%');
         DELETE FROM dbo.Parish WHERE Code LIKE N'E2E2-P%';
         DELETE FROM dbo.Diocese WHERE Code LIKE N'E2E2-D%';
         DELETE FROM ParishAcutis.UserDetails WHERE Email LIKE N'%$suffix';
         DELETE FROM dbo.UserDetails WHERE Email LIKE N'%$suffix';
         DELETE FROM dbo.State WHERE Name LIKE N'E2E%';
         DELETE FROM dbo.Country WHERE Name LIKE N'E2E%' OR Name LIKE N'%DROP TABLE%';
         DELETE FROM dbo.Role WHERE Name LIKE N'E2E%' OR Name LIKE N'%DROP TABLE%';
         DELETE FROM ParishAcutis.ModuleRight WHERE CreatedBy = -99999;" | Out-Null
}

try {
    Cleanup
    $baseline = @(Column "SELECT CAST(Id AS varchar(10)) + '|' + CAST(FeatureId AS varchar(10)) + '|' + CAST(AccessRight AS varchar(3)) FROM ParishAcutis.ModuleRight WHERE RoleId IN (2, 3, 4, 5) ORDER BY Id")
    # Rights for the access cases: role 2 Read Only, role 3 Read/Write on Data Acquisition (feature 8); role 4 has none (a row it already has on this feature is removed for the run and put back).
    Sql "UPDATE ParishAcutis.ModuleRight SET AccessRight = CASE RoleId WHEN 2 THEN 2 ELSE 1 END WHERE FeatureId = 8 AND RoleId IN (2, 3);
         DELETE FROM ParishAcutis.ModuleRight WHERE FeatureId = 8 AND RoleId = 4;
         INSERT INTO ParishAcutis.ModuleRight (RoleId, FeatureId, AccessRight, CreatedBy) SELECT v.RoleId, 8, v.AccessRight, -99999 FROM (VALUES (2, 2), (3, 1)) AS v (RoleId, AccessRight) WHERE NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight m WHERE m.RoleId = v.RoleId AND m.FeatureId = 8);" | Out-Null
    $grantedRights = $true
    # The password is stored reversibly encrypted (script 050: PasswordEncrypted, no hash): dbo.usp_Password_Encrypt makes the value.
    Sql "DECLARE @pw varbinary(512); EXEC dbo.usp_Password_Encrypt @Password = N'$tempPassword', @PasswordEncrypted = @pw OUTPUT;
         INSERT INTO ParishAcutis.UserDetails (Email, PasswordEncrypted, FirstName, LastName, RoleId, IsActive, IsLocked) VALUES
         (N'e2e-admin$suffix', @pw, N'Admin', N'A', 1, 1, 0), (N'e2e-readonly$suffix', @pw, N'Read', N'Only', 2, 1, 0),
         (N'e2e-readwrite$suffix', @pw, N'Read', N'Write', 3, 1, 0), (N'e2e-noright$suffix', @pw, N'No', N'Right', 4, 1, 0);" | Out-Null

    function SignIn([string]$Email) { $s = Call 'POST' 'Authentication/SignIn' @{ email = $Email; password = $tempPassword }; return $s.Json.resultData.token }
    $tokA = SignIn "e2e-admin$suffix"
    $tokRO = SignIn "e2e-readonly$suffix"
    $tokRW = SignIn "e2e-readwrite$suffix"
    $tokNo = SignIn "e2e-noright$suffix"
    $idA = [int](SqlValue "SELECT Id FROM ParishAcutis.UserDetails WHERE Email = N'e2e-admin$suffix'")
    $idRW = [int](SqlValue "SELECT Id FROM ParishAcutis.UserDetails WHERE Email = N'e2e-readwrite$suffix'")
    Check 'SETUP' 'Four temporary accounts signed in (administrator, Read Only, Read/Write, no right)' ($tokA -and $tokRO -and $tokRW -and $tokNo) ''

    # ===================== Access (API-3) =====================
    $a = @(
        (Call 'GET' 'SupportData/GetSupportData?supportDataId=1'), (Call 'GET' 'SupportData/GetSupportDataById?supportDataId=1&id=6'), (Call 'GET' 'SupportData/GetCountryOptions'),
        (Call 'POST' 'SupportData/SaveSupportData' @{ supportDataId = 1; name = 'E2E Anon' }), (Call 'PUT' 'SupportData/UpdateSupportData' @{ supportDataId = 1; id = 6; name = 'E2E Anon' }),
        (Call 'DELETE' 'SupportData/DeleteSupportData?supportDataId=1&id=6'), (Call 'GET' 'SupportData/GetSupportData?supportDataId=1' $null 'not.a.token')
    )
    Check 'API-3.1' 'Anonymous calls (all six actions and a bad token) answer 401' (@($a | Where-Object { $_.Status -ne 401 }).Count -eq 0) (($a | ForEach-Object { $_.Status }) -join ' ')
    $no = @(
        (Call 'GET' 'SupportData/GetSupportData?supportDataId=1' $null $tokNo), (Call 'GET' 'SupportData/GetSupportDataById?supportDataId=1&id=6' $null $tokNo), (Call 'GET' 'SupportData/GetCountryOptions' $null $tokNo),
        (Call 'POST' 'SupportData/SaveSupportData' @{ supportDataId = 1; name = 'E2E NoRight' } $tokNo), (Call 'PUT' 'SupportData/UpdateSupportData' @{ supportDataId = 1; id = 6; name = 'E2E NoRight' } $tokNo),
        (Call 'DELETE' 'SupportData/DeleteSupportData?supportDataId=1&id=6' $null $tokNo)
    )
    Check 'API-3.2' 'A role WITHOUT the DataAcquisition right gets 403 on every action' (@($no | Where-Object { $_.Status -ne 403 }).Count -eq 0) (($no | ForEach-Object { $_.Status }) -join ' ')
    Check 'API-3.3' 'The 403 body carries the standard permission message; nothing was created by the refused SaveSupportData' ($no[0].Json.statusMessage -eq 'You Do Not Have Permission To Perform This Action.' -and [int](SqlValue "SELECT COUNT(*) FROM dbo.Role WHERE Name = N'E2E NoRight'") -eq 0) $no[0].Json.statusMessage
    $roRead = @((Call 'GET' 'SupportData/GetSupportData?supportDataId=1' $null $tokRO), (Call 'GET' 'SupportData/GetSupportDataById?supportDataId=1&id=6' $null $tokRO), (Call 'GET' 'SupportData/GetCountryOptions' $null $tokRO))
    Check 'API-3.4' 'Read Only can read: GetSupportData, GetSupportDataById, GetCountryOptions answer 200' (@($roRead | Where-Object { $_.Status -ne 200 }).Count -eq 0) (($roRead | ForEach-Object { $_.Status }) -join ' ')
    $roWrite = @((Call 'POST' 'SupportData/SaveSupportData' @{ supportDataId = 1; name = 'E2E ReadOnly' } $tokRO), (Call 'PUT' 'SupportData/UpdateSupportData' @{ supportDataId = 1; id = 6; name = 'E2E ReadOnly' } $tokRO), (Call 'DELETE' 'SupportData/DeleteSupportData?supportDataId=3&id=1' $null $tokRO))
    Check 'API-3.5' 'Read Only cannot write: SaveSupportData, UpdateSupportData, DeleteSupportData answer 403; nothing changed' (@($roWrite | Where-Object { $_.Status -ne 403 }).Count -eq 0 -and [int](SqlValue "SELECT COUNT(*) FROM dbo.Role WHERE Name = N'E2E ReadOnly'") -eq 0) (($roWrite | ForEach-Object { $_.Status }) -join ' ')

    # ===================== Lists: content of the four nodes (API-1) =====================
    $n1 = Call 'GET' 'SupportData/GetSupportData?supportDataId=1&pageSize=100' $null $tokA
    $n2 = Call 'GET' 'SupportData/GetSupportData?supportDataId=2&pageSize=100' $null $tokA
    $n1names = Names $n1
    $n2names = Names $n2
    $pastor1 = @($n1.Json.resultData.items | Where-Object { $_.id -eq 6 })[0]
    $bishop1 = @($n1.Json.resultData.items | Where-Object { $_.id -eq 4 })[0]
    Check 'API-1.1' 'Node 1 (Diocese Role) lists the type 1 and type 0 roles, all read only (IsSystem); ministry (3) and Acutis (4) roles are not listed' ($n1.Status -eq 200 -and $pastor1.isSystem -eq $true -and $bishop1.isSystem -eq $true -and ($n1names -contains 'Bishop') -and ($n1names -contains 'Pastor') -and -not ($n1names -contains 'Director') -and -not ($n1names -contains 'Acutis Admin')) "count=$($n1.Json.resultData.totalCount)"
    Check 'API-1.2' 'Node 2 (Parish Role) lists the type 0 roles but not the diocese-only roles (Bishop, Vicar General)' ($n2.Status -eq 200 -and ($n2names -contains 'Pastor') -and -not ($n2names -contains 'Bishop') -and -not ($n2names -contains 'Vicar General')) "count=$($n2.Json.resultData.totalCount)"
    Check 'API-1.3' 'The answer is the standard paged envelope (items, totalCount, pageNumber, pageSize) with "Data Retrieved Successfully."' ($null -ne $n1.Json.resultData.totalCount -and $null -ne $n1.Json.resultData.pageNumber -and $null -ne $n1.Json.resultData.pageSize -and $n1.Json.statusMessage -eq 'Data Retrieved Successfully.') ''
    $n3 = Call 'GET' 'SupportData/GetSupportData?supportDataId=3&pageSize=100&search=United' $null $tokA
    $n3all = Call 'GET' 'SupportData/GetSupportData?supportDataId=3&pageSize=1' $null $tokA
    $us = @($n3.Json.resultData.items | Where-Object { $_.id -eq 1 })[0]
    Check 'API-1.4' 'Node 3 (Country) lists the countries by name; the United States is InUse (states refer to it) and not IsSystem' ($n3.Status -eq 200 -and $n3all.Json.resultData.totalCount -ge 200 -and $us.inUse -eq $true -and $us.isSystem -eq $false -and $null -eq $us.countryId) "total=$($n3all.Json.resultData.totalCount)"
    $n4 = Call 'GET' 'SupportData/GetSupportData?supportDataId=4&pageSize=100&countryId=1' $null $tokA
    $alabama = @($n4.Json.resultData.items | Where-Object { $_.name -eq 'Alabama' })[0]
    Check 'API-1.5' 'Node 4 (State) with the country filter lists the 56 states of the United States, each with its country' ($n4.Status -eq 200 -and $n4.Json.resultData.totalCount -eq 56 -and $alabama.countryId -eq 1 -and $alabama.countryName -eq 'United States') "total=$($n4.Json.resultData.totalCount)"
    $n4all = Call 'GET' 'SupportData/GetSupportData?supportDataId=4&pageSize=100' $null $tokA
    Check 'API-1.6' 'Node 4 without a filter lists the states of every country (at least 69)' ($n4all.Json.resultData.totalCount -ge 69) "total=$($n4all.Json.resultData.totalCount)"
    $opts = Call 'GET' 'SupportData/GetCountryOptions' $null $tokA
    Check 'API-1.7' 'GetCountryOptions answers the active countries by name with id and name only' ($opts.Status -eq 200 -and $opts.Json.resultData.Count -ge 200 -and $opts.Json.resultData[0].id -gt 0 -and $opts.Json.resultData[0].name -and $null -eq $opts.Json.resultData[0].inUse) "count=$($opts.Json.resultData.Count)"

    # ===================== Node 1 and 2: create, rename, delete (API-2) =====================
    $r1 = Call 'POST' 'SupportData/SaveSupportData' @{ supportDataId = 1; name = '  E2E Diocese Role  '; createdBy = 99999; roleType = 3; isSystem = $true } $tokA
    $r1Id = [int]$r1.Json.resultData
    $r1db = (Sql "SELECT RoleType, IsSystem, IsDeleted, ISNULL(CAST(DioceseId AS varchar(10)), 'NULL'), CreatedBy, Name FROM dbo.Role WHERE Id = $r1Id" | Select-Object -First 1) -split '\s{1,}', 6
    Check 'API-2.1' 'Create a Diocese Role: 201 "Saved Successfully." with the new id; stored as type 1, not system, global, trimmed name, CreatedBy = the signed-in user (forged createdBy / roleType / isSystem in the body ignored)' ($r1.Status -eq 201 -and $r1.Json.statusMessage -eq 'Saved Successfully.' -and $r1Id -gt 0 -and $r1db[0] -eq '1' -and $r1db[1] -eq '0' -and $r1db[3] -eq 'NULL' -and $r1db[4] -eq "$idA" -and $r1db[5] -eq 'E2E Diocese Role') "status=$($r1.Status) id=$r1Id db=$($r1db -join '|')"
    $messages.Add($r1.Json.statusMessage)
    $r1get = Call 'GET' "SupportData/GetSupportDataById?supportDataId=1&id=$r1Id" $null $tokA
    Check 'API-2.2' 'GetSupportDataById returns the new role: name, not system, not in use' ($r1get.Status -eq 200 -and $r1get.Json.resultData.name -eq 'E2E Diocese Role' -and $r1get.Json.resultData.isSystem -eq $false -and $r1get.Json.resultData.inUse -eq $false) ''
    $r1up = Call 'PUT' 'SupportData/UpdateSupportData' @{ supportDataId = 1; id = $r1Id; name = 'E2E Diocese Role Renamed' } $tokRW
    $r1upDb = (Sql "SELECT Name, UpdatedBy, CASE WHEN UpdatedAt IS NULL THEN 0 ELSE 1 END, CreatedBy FROM dbo.Role WHERE Id = $r1Id" | Select-Object -First 1)
    $messages.Add($r1up.Json.statusMessage)
    Check 'API-2.3' 'Rename it as the Read/Write user: 200 "Updated Successfully."; UpdatedBy is that user, UpdatedAt set, CreatedBy unchanged' ($r1up.Status -eq 200 -and $r1up.Json.statusMessage -eq 'Updated Successfully.' -and $r1upDb -match '^E2E Diocese Role Renamed\s+' + $idRW + '\s+1\s+' + $idA) "status=$($r1up.Status) db=$r1upDb"
    $r1dupNode = Call 'POST' 'SupportData/SaveSupportData' @{ supportDataId = 1; name = 'e2e diocese role renamed' } $tokA
    $r1dupSys = Call 'POST' 'SupportData/SaveSupportData' @{ supportDataId = 1; name = 'Pastor' } $tokA
    $messages.Add($r1dupNode.Json.statusMessage)
    Check 'API-2.4' 'A duplicate Diocese Role name (any letter case, and the name of a type 0 system role) answers 409 "Diocese Role Already Exists."' ($r1dupNode.Status -eq 409 -and $r1dupNode.Json.statusMessage -eq 'Diocese Role Already Exists.' -and $r1dupSys.Status -eq 409 -and $r1dupSys.Json.statusMessage -eq 'Diocese Role Already Exists.') "$($r1dupNode.Status) $($r1dupSys.Status)"
    $p1 = Call 'POST' 'SupportData/SaveSupportData' @{ supportDataId = 2; name = 'E2E Diocese Role Renamed' } $tokA
    $p1Id = [int]$p1.Json.resultData
    $p1db = (Sql "SELECT RoleType, IsSystem FROM dbo.Role WHERE Id = $p1Id" | Select-Object -First 1) -split '\s+'
    Check 'API-2.5' 'The same name can be used in the Parish Role node (names are unique per node): 201, stored as type 2' ($p1.Status -eq 201 -and $p1db[0] -eq '2' -and $p1db[1] -eq '0') "status=$($p1.Status) type=$($p1db[0])"
    $p1dup = Call 'POST' 'SupportData/SaveSupportData' @{ supportDataId = 2; name = 'E2E DIOCESE ROLE RENAMED' } $tokA
    $p1dupSys = Call 'POST' 'SupportData/SaveSupportData' @{ supportDataId = 2; name = 'Staff' } $tokA
    $messages.Add($p1dup.Json.statusMessage)
    Check 'API-2.6' 'A duplicate Parish Role name answers 409 "Parish Role Already Exists."' ($p1dup.Status -eq 409 -and $p1dup.Json.statusMessage -eq 'Parish Role Already Exists.' -and $p1dupSys.Status -eq 409) "$($p1dup.Status) $($p1dupSys.Status)"
    $p1n2 = Call 'GET' 'SupportData/GetSupportData?supportDataId=2&search=E2E' $null $tokA
    $p1n1 = Call 'GET' 'SupportData/GetSupportData?supportDataId=1&search=E2E' $null $tokA
    Check 'API-2.7' 'Each role appears only in its own node: the diocese role in node 1, the parish role in node 2' ($p1n1.Json.resultData.totalCount -eq 1 -and $p1n2.Json.resultData.totalCount -eq 1 -and @(Names $p1n1)[0] -eq 'E2E Diocese Role Renamed') "node1=$((Names $p1n1) -join '|') total $($p1n1.Json.resultData.totalCount); node2=$((Names $p1n2) -join '|') total $($p1n2.Json.resultData.totalCount)"
    $r1del = Call 'DELETE' "SupportData/DeleteSupportData?supportDataId=1&id=$r1Id" $null $tokRW
    $r1delDb = (Sql "SELECT IsDeleted, UpdatedBy FROM dbo.Role WHERE Id = $r1Id" | Select-Object -First 1) -split '\s+'
    $r1after = Call 'GET' "SupportData/GetSupportDataById?supportDataId=1&id=$r1Id" $null $tokA
    $messages.Add($r1del.Json.statusMessage)
    Check 'API-2.8' 'Delete a Diocese Role: 200 "Deleted Successfully."; the row is soft deleted by that user; GetSupportDataById then answers 404' ($r1del.Status -eq 200 -and $r1del.Json.statusMessage -eq 'Deleted Successfully.' -and $r1delDb[0] -eq '1' -and $r1delDb[1] -eq "$idRW" -and $r1after.Status -eq 404) "delete=$($r1del.Status) IsDeleted=$($r1delDb[0]) get=$($r1after.Status)"
    $r1again = Call 'POST' 'SupportData/SaveSupportData' @{ supportDataId = 1; name = 'E2E Diocese Role Renamed' } $tokA
    Check 'API-2.9' 'The name of a deleted role can be used again (the unique index covers live rows only)' ($r1again.Status -eq 201) "status=$($r1again.Status)"
    $r1delAgain = Call 'DELETE' "SupportData/DeleteSupportData?supportDataId=1&id=$r1Id" $null $tokA
    $messages.Add($r1delAgain.Json.statusMessage)
    Check 'API-2.10' 'Deleting a role that is already deleted answers 404 "No Record Found." (the legacy always said success)' ($r1delAgain.Status -eq 404 -and $r1delAgain.Json.statusMessage -eq 'No Record Found.') "status=$($r1delAgain.Status)"
    $p1del = Call 'DELETE' "SupportData/DeleteSupportData?supportDataId=2&id=$p1Id" $null $tokA
    Check 'API-2.11' 'Delete a Parish Role: 200' ($p1del.Status -eq 200) "status=$($p1del.Status)"

    # ===================== Node 3: country (API-2) =====================
    $c1 = Call 'POST' 'SupportData/SaveSupportData' @{ supportDataId = 3; name = 'E2E Country One' } $tokA
    $c1Id = [int]$c1.Json.resultData
    $c1db = (Sql "SELECT Name, IsActive, CreatedBy, ISNULL(Code, 'NULL') FROM dbo.Country WHERE Id = $c1Id" | Select-Object -First 1)
    Check 'API-2.12' 'Create a Country: 201 "Saved Successfully."; stored active with the next free id and CreatedBy = the signed-in user' ($c1.Status -eq 201 -and $c1Id -gt 400 -and $c1db -match "^E2E Country One\s+1\s+$idA\s+NULL") "status=$($c1.Status) id=$c1Id db=$c1db"
    $c1dup = Call 'POST' 'SupportData/SaveSupportData' @{ supportDataId = 3; name = 'e2e country one' } $tokA
    $c1dupSeed = Call 'POST' 'SupportData/SaveSupportData' @{ supportDataId = 3; name = 'United States' } $tokA
    $messages.Add($c1dup.Json.statusMessage)
    Check 'API-2.13' 'A duplicate Country name (any case, and a seeded country) answers 409 "Country Already Exists."' ($c1dup.Status -eq 409 -and $c1dup.Json.statusMessage -eq 'Country Already Exists.' -and $c1dupSeed.Status -eq 409) "$($c1dup.Status) $($c1dupSeed.Status)"
    $c1up = Call 'PUT' 'SupportData/UpdateSupportData' @{ supportDataId = 3; id = $c1Id; name = 'E2E Country Uno' } $tokA
    $c1upDb = (Sql "SELECT Name, UpdatedBy FROM dbo.Country WHERE Id = $c1Id" | Select-Object -First 1)
    Check 'API-2.14' 'Rename a Country: 200 "Updated Successfully."; UpdatedBy set' ($c1up.Status -eq 200 -and $c1up.Json.statusMessage -eq 'Updated Successfully.' -and $c1upDb -match "^E2E Country Uno\s+$idA") "status=$($c1up.Status) db=$c1upDb"
    $c1upDup = Call 'PUT' 'SupportData/UpdateSupportData' @{ supportDataId = 3; id = $c1Id; name = 'Canada' } $tokA
    $c1upSelf = Call 'PUT' 'SupportData/UpdateSupportData' @{ supportDataId = 3; id = $c1Id; name = 'E2E Country Uno' } $tokA
    Check 'API-2.15' 'Renaming a Country to an existing name answers 409; saving it with its own name unchanged answers 200' ($c1upDup.Status -eq 409 -and $c1upSelf.Status -eq 200) "$($c1upDup.Status) $($c1upSelf.Status)"
    $c1cap = Call 'GET' "SupportData/GetSupportDataById?supportDataId=3&id=$c1Id" $null $tokA
    Check 'API-2.16' 'GetSupportDataById of a country returns name, no country columns, not in use' ($c1cap.Status -eq 200 -and $c1cap.Json.resultData.name -eq 'E2E Country Uno' -and $c1cap.Json.resultData.inUse -eq $false -and $c1cap.Json.resultData.isSystem -eq $false) ''

    # ===================== Node 4: state (API-2) =====================
    $s1 = Call 'POST' 'SupportData/SaveSupportData' @{ supportDataId = 4; name = 'E2E State One'; countryId = $c1Id } $tokA
    $s1Id = [int]$s1.Json.resultData
    $s1db = (Sql "SELECT Name, CountryId, IsState, IsActive, CreatedBy FROM dbo.State WHERE Id = $s1Id" | Select-Object -First 1)
    Check 'API-2.17' 'Create a State in a country: 201 "Saved Successfully."; stored active in that country with CreatedBy = the signed-in user' ($s1.Status -eq 201 -and $s1Id -gt 72 -and $s1db -match "^E2E State One\s+$c1Id\s+1\s+1\s+$idA") "status=$($s1.Status) id=$s1Id db=$s1db"
    $s1dup = Call 'POST' 'SupportData/SaveSupportData' @{ supportDataId = 4; name = 'e2e state one'; countryId = $c1Id } $tokA
    $messages.Add($s1dup.Json.statusMessage)
    Check 'API-2.18' 'A duplicate State name in the same country answers 409 "State Already Exists In This Country."' ($s1dup.Status -eq 409 -and $s1dup.Json.statusMessage -eq 'State Already Exists In This Country.') "status=$($s1dup.Status)"
    $c2 = Call 'POST' 'SupportData/SaveSupportData' @{ supportDataId = 3; name = 'E2E Country Two' } $tokA
    $c2Id = [int]$c2.Json.resultData
    $s2 = Call 'POST' 'SupportData/SaveSupportData' @{ supportDataId = 4; name = 'E2E State One'; countryId = $c2Id } $tokA
    $s2Id = [int]$s2.Json.resultData
    Check 'API-2.19' 'The same State name can exist in another country (the legacy blocked it across countries)' ($s2.Status -eq 201 -and $s2Id -gt $s1Id) "status=$($s2.Status)"
    $s1up = Call 'PUT' 'SupportData/UpdateSupportData' @{ supportDataId = 4; id = $s1Id; name = 'E2E State Uno'; countryId = $c1Id } $tokA
    $s1get = Call 'GET' "SupportData/GetSupportDataById?supportDataId=4&id=$s1Id" $null $tokA
    Check 'API-2.20' 'Rename a State: 200; GetSupportDataById returns the name, country id and country name' ($s1up.Status -eq 200 -and $s1get.Json.resultData.name -eq 'E2E State Uno' -and $s1get.Json.resultData.countryId -eq $c1Id -and $s1get.Json.resultData.countryName -eq 'E2E Country Uno') "status=$($s1up.Status)"
    $s1move = Call 'PUT' 'SupportData/UpdateSupportData' @{ supportDataId = 4; id = $s1Id; name = 'E2E State Uno'; countryId = $c2Id } $tokA
    $s1moveDb = SqlValue "SELECT CountryId FROM dbo.State WHERE Id = $s1Id"
    Check 'API-2.21' 'A State that is not in use can move to another country (200, stored)' ($s1move.Status -eq 200 -and $s1moveDb -eq "$c2Id") "status=$($s1move.Status) country=$s1moveDb"
    $s1back = Call 'PUT' 'SupportData/UpdateSupportData' @{ supportDataId = 4; id = $s1Id; name = 'E2E State Uno'; countryId = $c1Id } $tokA
    $sBad = Call 'POST' 'SupportData/SaveSupportData' @{ supportDataId = 4; name = 'E2E State Bad'; countryId = 999999 } $tokA
    $messages.Add($sBad.Json.statusMessage)
    Check 'API-2.22' 'A State with an unknown country answers 422 "The Selected Country Is Not Valid." and nothing is stored' ($sBad.Status -eq 422 -and $sBad.Json.statusMessage -eq 'The Selected Country Is Not Valid.' -and [int](SqlValue "SELECT COUNT(*) FROM dbo.State WHERE Name = N'E2E State Bad'") -eq 0) "status=$($sBad.Status)"
    $sBadUp = Call 'PUT' 'SupportData/UpdateSupportData' @{ supportDataId = 4; id = $s1Id; name = 'E2E State Uno'; countryId = 999999 } $tokA
    Check 'API-2.23' 'Updating a State to an unknown country answers 422' ($sBadUp.Status -eq 422) "status=$($sBadUp.Status)"
    $sNoCountry = Call 'POST' 'SupportData/SaveSupportData' @{ supportDataId = 4; name = 'E2E State NoCountry' } $tokA
    Check 'API-2.24' 'A State without a country answers 400 "Country Is Required For A State." (the legacy accepted CountryID 0)' ($sNoCountry.Status -eq 400 -and $sNoCountry.Raw -match 'Country Is Required For A State\.') "status=$($sNoCountry.Status)"
    $sDel = Call 'DELETE' "SupportData/DeleteSupportData?supportDataId=4&id=$s2Id" $null $tokA
    Check 'API-2.25' 'Delete a State that is not in use: 200 "Deleted Successfully."; the row is gone' ($sDel.Status -eq 200 -and $sDel.Json.statusMessage -eq 'Deleted Successfully.' -and [int](SqlValue "SELECT COUNT(*) FROM dbo.State WHERE Id = $s2Id") -eq 0) "status=$($sDel.Status)"
    $sDelAgain = Call 'DELETE' "SupportData/DeleteSupportData?supportDataId=4&id=$s2Id" $null $tokA
    Check 'API-2.26' 'Deleting an unknown State answers 404 "No Record Found."' ($sDelAgain.Status -eq 404 -and $sDelAgain.Json.statusMessage -eq 'No Record Found.') "status=$($sDelAgain.Status)"
    $c2Del = Call 'DELETE' "SupportData/DeleteSupportData?supportDataId=3&id=$c2Id" $null $tokA
    Check 'API-2.27' 'Delete a Country with no states and no references: 200; the row is gone and the name can be created again' ($c2Del.Status -eq 200 -and [int](SqlValue "SELECT COUNT(*) FROM dbo.Country WHERE Id = $c2Id") -eq 0 -and (Call 'POST' 'SupportData/SaveSupportData' @{ supportDataId = 3; name = 'E2E Country Two' } $tokA).Status -eq 201) "status=$($c2Del.Status)"

    # ===================== System roles and other types (API-3 of TEST.md: protected rows) =====================
    $sysBefore = SqlValue "SELECT Name FROM dbo.Role WHERE Id = 6"
    $sysUp1 = Call 'PUT' 'SupportData/UpdateSupportData' @{ supportDataId = 1; id = 6; name = 'E2E Hacked' } $tokA
    $sysUp2 = Call 'PUT' 'SupportData/UpdateSupportData' @{ supportDataId = 2; id = 6; name = 'E2E Hacked' } $tokA
    $sysUp3 = Call 'PUT' 'SupportData/UpdateSupportData' @{ supportDataId = 1; id = 4; name = 'E2E Hacked' } $tokA
    $messages.Add($sysUp1.Json.statusMessage)
    Check 'API-3.6' 'A system role cannot be renamed: Pastor (type 0) through node 1 and node 2, Bishop (type 1, system) through node 1 all answer 403 with the read-only message; the name is unchanged' ($sysUp1.Status -eq 403 -and $sysUp2.Status -eq 403 -and $sysUp3.Status -eq 403 -and $sysUp1.Json.statusMessage -eq 'A System Role Is Read Only And Cannot Be Renamed Or Deleted.' -and (SqlValue "SELECT Name FROM dbo.Role WHERE Id = 6") -eq $sysBefore -and (SqlValue "SELECT Name FROM dbo.Role WHERE Id = 4") -eq 'Bishop') "$($sysUp1.Status) $($sysUp2.Status) $($sysUp3.Status)"
    $sysDel = @((Call 'DELETE' 'SupportData/DeleteSupportData?supportDataId=1&id=6' $null $tokA), (Call 'DELETE' 'SupportData/DeleteSupportData?supportDataId=2&id=7' $null $tokA), (Call 'DELETE' 'SupportData/DeleteSupportData?supportDataId=1&id=4' $null $tokA), (Call 'DELETE' 'SupportData/DeleteSupportData?supportDataId=1&id=1' $null $tokA))
    Check 'API-3.7' 'A system role cannot be deleted (Pastor, Staff, Bishop, Admin): 403 each; all four rows still exist and are not deleted' (@($sysDel | Where-Object { $_.Status -ne 403 }).Count -eq 0 -and [int](SqlValue "SELECT COUNT(*) FROM dbo.Role WHERE Id IN (1, 4, 6, 7) AND IsDeleted = 0") -eq 4) (($sysDel | ForEach-Object { $_.Status }) -join ' ')
    $oth1 = Call 'PUT' 'SupportData/UpdateSupportData' @{ supportDataId = 1; id = 22; name = 'E2E Hacked' } $tokA
    $oth2 = Call 'PUT' 'SupportData/UpdateSupportData' @{ supportDataId = 2; id = 15; name = 'E2E Hacked' } $tokA
    $oth3 = Call 'PUT' 'SupportData/UpdateSupportData' @{ supportDataId = 2; id = 4; name = 'E2E Hacked' } $tokA
    $pRole = Call 'POST' 'SupportData/SaveSupportData' @{ supportDataId = 2; name = 'E2E Parish Only' } $tokA
    $pRoleId = [int]$pRole.Json.resultData
    $oth4 = Call 'PUT' 'SupportData/UpdateSupportData' @{ supportDataId = 1; id = $pRoleId; name = 'E2E Hacked' } $tokA
    $oth5 = Call 'DELETE' "SupportData/DeleteSupportData?supportDataId=1&id=$pRoleId" $null $tokA
    $messages.Add($oth1.Json.statusMessage)
    Check 'API-3.8' 'A role of another type cannot be renamed or deleted through a node: ministry role 22 and parish role through node 1, ministry role 15 and diocese role Bishop through node 2: 422 "This Role Belongs To Another Role Type And Cannot Be Changed Here."; nothing changed' (@($oth1, $oth2, $oth3, $oth4, $oth5 | Where-Object { $_.Status -ne 422 }).Count -eq 0 -and $oth1.Json.statusMessage -eq 'This Role Belongs To Another Role Type And Cannot Be Changed Here.' -and (SqlValue "SELECT Name FROM dbo.Role WHERE Id = $pRoleId") -eq 'E2E Parish Only' -and (SqlValue "SELECT Name FROM dbo.Role WHERE Id = 22") -eq 'Member') "$($oth1.Status) $($oth2.Status) $($oth3.Status) $($oth4.Status) $($oth5.Status)"
    $othGet = @((Call 'GET' 'SupportData/GetSupportDataById?supportDataId=1&id=22' $null $tokA), (Call 'GET' 'SupportData/GetSupportDataById?supportDataId=2&id=15' $null $tokA), (Call 'GET' "SupportData/GetSupportDataById?supportDataId=1&id=$pRoleId" $null $tokA))
    Check 'API-3.9' 'GetSupportDataById does not show a role of another type (404)' (@($othGet | Where-Object { $_.Status -ne 404 }).Count -eq 0) (($othGet | ForEach-Object { $_.Status }) -join ' ')
    $sysGet = Call 'GET' 'SupportData/GetSupportDataById?supportDataId=1&id=6' $null $tokA
    Check 'API-3.10' 'GetSupportDataById of a system role returns it with isSystem true (the screen shows it read only)' ($sysGet.Status -eq 200 -and $sysGet.Json.resultData.isSystem -eq $true -and $sysGet.Json.resultData.name -eq 'Pastor') ''
    Call 'DELETE' "SupportData/DeleteSupportData?supportDataId=2&id=$pRoleId" $null $tokA | Out-Null

    # ===================== In use (API-4) =====================
    $uRole = Call 'POST' 'SupportData/SaveSupportData' @{ supportDataId = 1; name = 'E2E Role In Use' } $tokA
    $uRoleId = [int]$uRole.Json.resultData
    Sql "DECLARE @pw varbinary(512); EXEC dbo.usp_Password_Encrypt @Password = N'$tempPassword', @PasswordEncrypted = @pw OUTPUT;
         INSERT INTO dbo.UserDetails (Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (N'e2e-holder$suffix', @pw, N'Role', N'Holder', $uRoleId);" | Out-Null
    $uList = Call 'GET' 'SupportData/GetSupportData?supportDataId=1&search=E2E Role In' $null $tokA
    $uDel = Call 'DELETE' "SupportData/DeleteSupportData?supportDataId=1&id=$uRoleId" $null $tokA
    $messages.Add($uDel.Json.statusMessage)
    Check 'API-4.1' 'A role held by a user shows InUse and its delete is refused: 409 "This Role Is In Use And Cannot Be Deleted."; the row stays' ($uList.Json.resultData.items[0].inUse -eq $true -and $uDel.Status -eq 409 -and $uDel.Json.statusMessage -eq 'This Role Is In Use And Cannot Be Deleted.' -and [int](SqlValue "SELECT COUNT(*) FROM dbo.Role WHERE Id = $uRoleId AND IsDeleted = 0") -eq 1) "status=$($uDel.Status)"
    $uRen = Call 'PUT' 'SupportData/UpdateSupportData' @{ supportDataId = 1; id = $uRoleId; name = 'E2E Role In Use Renamed' } $tokA
    Check 'API-4.2' 'A role that is in use can still be renamed (200)' ($uRen.Status -eq 200) "status=$($uRen.Status)"
    Sql "DELETE FROM dbo.UserDetails WHERE Email = N'e2e-holder$suffix';" | Out-Null
    $uDel2 = Call 'DELETE' "SupportData/DeleteSupportData?supportDataId=1&id=$uRoleId" $null $tokA
    Check 'API-4.3' 'Once nobody holds the role, the delete succeeds (200)' ($uDel2.Status -eq 200) "status=$($uDel2.Status)"

    $cDel = Call 'DELETE' "SupportData/DeleteSupportData?supportDataId=3&id=$c1Id" $null $tokA
    $messages.Add($cDel.Json.statusMessage)
    Check 'API-4.4' 'A country that has a state is in use: the list shows InUse and the delete is refused with 409 "This Country Is In Use And Cannot Be Deleted."' ($cDel.Status -eq 409 -and $cDel.Json.statusMessage -eq 'This Country Is In Use And Cannot Be Deleted.' -and (Call 'GET' 'SupportData/GetSupportData?supportDataId=3&search=E2E Country Uno' $null $tokA).Json.resultData.items[0].inUse -eq $true) "status=$($cDel.Status)"
    $usDel = Call 'DELETE' 'SupportData/DeleteSupportData?supportDataId=3&id=1' $null $tokA
    Check 'API-4.5' 'A seeded country that states refer to (United States) cannot be deleted by a direct call (the legacy had no server check)' ($usDel.Status -eq 409 -and [int](SqlValue "SELECT COUNT(*) FROM dbo.Country WHERE Id = 1") -eq 1) "status=$($usDel.Status)"
    # an Acutis user (ParishAcutis.UserDetails, script 051 merged the profile into it) whose address refers to the state and the country
    Sql "DECLARE @pw varbinary(512); EXEC dbo.usp_Password_Encrypt @Password = N'$tempPassword', @PasswordEncrypted = @pw OUTPUT;
         INSERT INTO ParishAcutis.UserDetails (Email, PasswordEncrypted, FirstName, LastName, RoleId, CellPhone, OfficePhone, Address1, City, StateId, CountryId, ZipCode) VALUES (N'e2e-addr$suffix', @pw, N'Addr', N'Holder', 4, N'1', N'1', N'1', N'1', $s1Id, $c1Id, N'1');" | Out-Null
    $sUse = Call 'GET' 'SupportData/GetSupportData?supportDataId=4&search=E2E State Uno' $null $tokA
    $sDelUse = Call 'DELETE' "SupportData/DeleteSupportData?supportDataId=4&id=$s1Id" $null $tokA
    $messages.Add($sDelUse.Json.statusMessage)
    Check 'API-4.6' 'A state an Acutis user refers to shows InUse and its delete is refused: 409 "This State Is In Use And Cannot Be Deleted."' ($sUse.Json.resultData.items[0].inUse -eq $true -and $sDelUse.Status -eq 409 -and $sDelUse.Json.statusMessage -eq 'This State Is In Use And Cannot Be Deleted.' -and [int](SqlValue "SELECT COUNT(*) FROM dbo.State WHERE Id = $s1Id") -eq 1) "status=$($sDelUse.Status)"
    $sMoveUse = Call 'PUT' 'SupportData/UpdateSupportData' @{ supportDataId = 4; id = $s1Id; name = 'E2E State Uno'; countryId = $c2Id } $tokA
    $messages.Add($sMoveUse.Json.statusMessage)
    Check 'API-4.7' 'A state in use cannot move to another country (409 "The Country Of A State That Is In Use Cannot Be Changed.") but can be renamed (200)' ($sMoveUse.Status -eq 409 -and $sMoveUse.Json.statusMessage -eq 'The Country Of A State That Is In Use Cannot Be Changed.' -and (Call 'PUT' 'SupportData/UpdateSupportData' @{ supportDataId = 4; id = $s1Id; name = 'E2E State Uno Renamed'; countryId = $c1Id } $tokA).Status -eq 200) "status=$($sMoveUse.Status)"
    Sql "DELETE FROM ParishAcutis.UserDetails WHERE Email = N'e2e-addr$suffix';" | Out-Null
    $sDelFree = Call 'DELETE' "SupportData/DeleteSupportData?supportDataId=4&id=$s1Id" $null $tokA
    $cDelFree = Call 'DELETE' "SupportData/DeleteSupportData?supportDataId=3&id=$c1Id" $null $tokA
    Check 'API-4.8' 'Once nothing refers to them, the state and then its country can be deleted (200, 200)' ($sDelFree.Status -eq 200 -and $cDelFree.Status -eq 200) "$($sDelFree.Status) $($cDelFree.Status)"

    # ===================== The Parish portal's data in the Acutis grid (API-9; script 069) =====================
    Sql "INSERT INTO dbo.Diocese (Code, Name, StartedOn, EstablishedOn, Mobile, AddressLine1, City, Email) VALUES (N'E2E2-D1', N'E2E2 Diocese', '2000-01-01', '2000-01-01', N'(555) 000-0000', N'1 Test Street', N'Testville', N'e2e2d$suffix');
         INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email)
         SELECT Id, N'E2E2-P1', N'E2E2 Parish', N'Patron', '2000-01-01', '2000-01-01', N'1 Test Street', N'Testville', N'12345', 1, N'(555) 000-0000', N'e2e2p$suffix' FROM dbo.Diocese WHERE Code = N'E2E2-D1';
         INSERT INTO dbo.Role (Name, RoleType, ParishId) SELECT N'E2E Parish Added Role', 2, Id FROM dbo.Parish WHERE Code = N'E2E2-P1';" | Out-Null
    $pRoleId = [int](SqlValue "SELECT Id FROM dbo.Role WHERE Name = N'E2E Parish Added Role'")
    $pl1 = Call 'GET' 'SupportData/GetSupportData?supportDataId=2&search=E2E Parish Added&pageSize=100' $null $tokA
    $pl2 = Call 'GET' 'SupportData/GetSupportData?supportDataId=1&search=E2E Parish Added&pageSize=100' $null $tokA
    $pg1 = Call 'GET' "SupportData/GetSupportDataById?supportDataId=2&id=$pRoleId" $null $tokA
    $pu1 = Call 'PUT' 'SupportData/UpdateSupportData' @{ supportDataId = 2; id = $pRoleId; name = 'E2E Parish Renamed' } $tokA
    $pd1 = Call 'DELETE' "SupportData/DeleteSupportData?supportDataId=2&id=$pRoleId" $null $tokA
    $pRoleRow = SqlValue "SELECT Name + '/' + CAST(IsDeleted AS varchar(2)) FROM dbo.Role WHERE Id = $pRoleId"
    foreach ($x in @($pg1, $pu1, $pd1)) { $messages.Add($x.Json.statusMessage) }
    Check 'API-9.1' 'A role a PARISH added in the Parish portal (RoleType 2 with a ParishId) is not listed in the Parish Role or the Diocese Role node, is not found by id, and can be neither renamed nor deleted from the Acutis screen (404 "No Record Found."): the row is untouched' (@($pl1.Json.resultData.items).Count -eq 0 -and $pl1.Json.resultData.totalCount -eq 0 -and @($pl2.Json.resultData.items).Count -eq 0 -and $pg1.Status -eq 404 -and $pu1.Status -eq 404 -and $pd1.Status -eq 404 -and $pRoleRow -eq 'E2E Parish Added Role/0') "list=$(@($pl1.Json.resultData.items).Count)/$($pl1.Json.resultData.totalCount) byId=$($pg1.Status) rename=$($pu1.Status) delete=$($pd1.Status) row=$pRoleRow"
    $pn = Call 'POST' 'SupportData/SaveSupportData' @{ supportDataId = 2; name = 'E2E Parish Added Role' } $tokA
    $pnId = [int]$pn.Json.resultData
    Check 'API-9.2' 'The name of a parish role no longer blocks a global role of the same name: the Acutis screen creates it (201) and the parish role is still there' ($pn.Status -eq 201 -and $pnId -gt 0 -and $pnId -ne $pRoleId -and [int](SqlValue "SELECT COUNT(*) FROM dbo.Role WHERE Name = N'E2E Parish Added Role' AND IsDeleted = 0") -eq 2 -and (SqlValue "SELECT ISNULL(CAST(ParishId AS varchar(10)), 'NULL') FROM dbo.Role WHERE Id = $pnId") -eq 'NULL') "status=$($pn.Status) new=$pnId"

    $rf = [int](SqlValue 'SELECT TOP 1 Id FROM Parish.ModuleFeature ORDER BY Id')
    $rr = Call 'POST' 'SupportData/SaveSupportData' @{ supportDataId = 2; name = 'E2E Role Parish Right' } $tokA
    $rrId = [int]$rr.Json.resultData
    Sql "INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight, CreatedBy) VALUES (NULL, $rrId, $rf, 1, -99999);" | Out-Null
    $rrList = Call 'GET' 'SupportData/GetSupportData?supportDataId=2&search=E2E Role Parish Right' $null $tokA
    $rrDel = Call 'DELETE' "SupportData/DeleteSupportData?supportDataId=2&id=$rrId" $null $tokA
    $messages.Add($rrDel.Json.statusMessage)
    Sql "DELETE FROM Parish.ModuleRight WHERE RoleId = $rrId;" | Out-Null
    $rrDel2 = Call 'DELETE' "SupportData/DeleteSupportData?supportDataId=2&id=$rrId" $null $tokA
    Check 'API-9.3' 'A role that the Parish portal grants rights to (Parish.ModuleRight) is in use: the list shows InUse and the delete is refused with 409 "This Role Is In Use And Cannot Be Deleted."; once the rights are gone the delete succeeds' ($rrList.Json.resultData.items[0].inUse -eq $true -and $rrDel.Status -eq 409 -and $rrDel.Json.statusMessage -eq 'This Role Is In Use And Cannot Be Deleted.' -and $rrDel2.Status -eq 200) "inUse=$($rrList.Json.resultData.items[0].inUse) refused=$($rrDel.Status) after=$($rrDel2.Status)"

    $fc = Call 'POST' 'SupportData/SaveSupportData' @{ supportDataId = 3; name = 'E2E Country Family' } $tokA
    $fcId = [int]$fc.Json.resultData
    $fs = Call 'POST' 'SupportData/SaveSupportData' @{ supportDataId = 4; name = 'E2E State Family'; countryId = 1 } $tokA
    $fsId = [int]$fs.Json.resultData
    Sql "INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, StateId)
         SELECT Id, N'E2E2-F1', N'E2E2 Family', N'5550000000', N'e2e2f$suffix', N'1 Test Street', N'Testville', N'12345', $fcId, $fsId FROM dbo.Parish WHERE Code = N'E2E2-P1';" | Out-Null
    $fcList = Call 'GET' 'SupportData/GetSupportData?supportDataId=3&search=E2E Country Family' $null $tokA
    $fsList = Call 'GET' 'SupportData/GetSupportData?supportDataId=4&search=E2E State Family' $null $tokA
    $fcDel = Call 'DELETE' "SupportData/DeleteSupportData?supportDataId=3&id=$fcId" $null $tokA
    $fsDel = Call 'DELETE' "SupportData/DeleteSupportData?supportDataId=4&id=$fsId" $null $tokA
    foreach ($x in @($fcDel, $fsDel)) { $messages.Add($x.Json.statusMessage) }
    Sql "DELETE FROM Parish.Family WHERE Code = N'E2E2-F1';" | Out-Null
    $fsDel2 = Call 'DELETE' "SupportData/DeleteSupportData?supportDataId=4&id=$fsId" $null $tokA
    $fcDel2 = Call 'DELETE' "SupportData/DeleteSupportData?supportDataId=3&id=$fcId" $null $tokA
    Check 'API-9.4' 'A country and a state that a family of the Parish portal (Parish.Family) lives in are in use: the lists show InUse and both deletes are refused with 409; once the family is gone both deletes succeed' ($fcList.Json.resultData.items[0].inUse -eq $true -and $fsList.Json.resultData.items[0].inUse -eq $true -and $fcDel.Status -eq 409 -and $fcDel.Json.statusMessage -eq 'This Country Is In Use And Cannot Be Deleted.' -and $fsDel.Status -eq 409 -and $fsDel2.Status -eq 200 -and $fcDel2.Status -eq 200) "country inUse=$($fcList.Json.resultData.items[0].inUse) state inUse=$($fsList.Json.resultData.items[0].inUse) refused=$($fcDel.Status)/$($fsDel.Status) after=$($fcDel2.Status)/$($fsDel2.Status)"

    # ===================== Injection (API-5) =====================
    $inj1 = "'; DROP TABLE dbo.Role; --"
    $inj2 = "Robert'); DROP TABLE dbo.Country;--"
    $injRole = Call 'POST' 'SupportData/SaveSupportData' @{ supportDataId = 1; name = $inj1 } $tokA
    $injCountry = Call 'POST' 'SupportData/SaveSupportData' @{ supportDataId = 3; name = $inj2 } $tokA
    $injRoleId = [int]$injRole.Json.resultData
    $injCountryId = [int]$injCountry.Json.resultData
    $injRoleName = SqlValue "SELECT Name FROM dbo.Role WHERE Id = $injRoleId"
    $injCountryName = SqlValue "SELECT Name FROM dbo.Country WHERE Id = $injCountryId"
    Check 'API-5.1' 'An injection attempt in a name is stored as plain text and nothing is executed (dbo.Role and dbo.Country still exist, the names are stored verbatim)' ($injRole.Status -eq 201 -and $injCountry.Status -eq 201 -and $injRoleName -eq $inj1 -and $injCountryName -eq $inj2 -and [int](SqlValue "SELECT COUNT(*) FROM dbo.Role") -gt 20 -and [int](SqlValue "SELECT COUNT(*) FROM dbo.Country") -gt 200) "role=[$injRoleName] country=[$injCountryName]"
    $injSearch = Call 'GET' ('SupportData/GetSupportData?supportDataId=1&search=' + [uri]::EscapeDataString("' OR 1=1; DROP TABLE dbo.Role; --")) $null $tokA
    Check 'API-5.2' 'An injection attempt in the search text is only a prefix that matches nothing (200, 0 rows, tables intact)' ($injSearch.Status -eq 200 -and $injSearch.Json.resultData.totalCount -eq 0 -and [int](SqlValue "SELECT COUNT(*) FROM dbo.Role") -gt 20) "status=$($injSearch.Status) total=$($injSearch.Json.resultData.totalCount)"
    $injSort = Call 'GET' ('SupportData/GetSupportData?supportDataId=1&sortBy=' + [uri]::EscapeDataString('name; DROP TABLE dbo.Role')) $null $tokA
    $injSort2 = Call 'GET' 'SupportData/GetSupportData?supportDataId=1&sortBy=Id%20DESC' $null $tokA
    Check 'API-5.3' 'An injection attempt in the sort column is refused by the validator (400)' ($injSort.Status -eq 400 -and $injSort2.Status -eq 400) "$($injSort.Status) $($injSort2.Status)"
    $injFound = Call 'GET' ('SupportData/GetSupportData?supportDataId=1&search=' + [uri]::EscapeDataString("'; DROP")) $null $tokA
    Check 'API-5.4' 'The injection text is found again by its own prefix (it really is stored as text)' ($injFound.Json.resultData.totalCount -eq 1) "total=$($injFound.Json.resultData.totalCount)"
    Call 'DELETE' "SupportData/DeleteSupportData?supportDataId=1&id=$injRoleId" $null $tokA | Out-Null
    Call 'DELETE' "SupportData/DeleteSupportData?supportDataId=3&id=$injCountryId" $null $tokA | Out-Null

    # ===================== Validation and not found (API-6) =====================
    $v = @(
        @{ n = 'no name'; b = @{ supportDataId = 1; name = '' }; m = 'Name Is Required.' },
        @{ n = 'blank name'; b = @{ supportDataId = 3; name = '   ' }; m = 'Name Is Required.' },
        @{ n = 'role name 51'; b = @{ supportDataId = 1; name = ('a' * 51) }; m = 'Name Is Too Long.' },
        @{ n = 'parish role name 51'; b = @{ supportDataId = 2; name = ('a' * 51) }; m = 'Name Is Too Long.' },
        @{ n = 'country name 61'; b = @{ supportDataId = 3; name = ('a' * 61) }; m = 'Name Is Too Long.' },
        @{ n = 'state name 61'; b = @{ supportDataId = 4; name = ('a' * 61); countryId = 1 }; m = 'Name Is Too Long.' },
        @{ n = 'node 0'; b = @{ supportDataId = 0; name = 'x' }; m = 'Support Data Type Is Invalid.' },
        @{ n = 'node 5'; b = @{ supportDataId = 5; name = 'x' }; m = 'Support Data Type Is Invalid.' },
        @{ n = 'state country 0'; b = @{ supportDataId = 4; name = 'x'; countryId = 0 }; m = 'Country Is Required For A State.' }
    )
    $vBad = @()
    foreach ($case in $v) {
        $r = Call 'POST' 'SupportData/SaveSupportData' $case.b $tokA
        $messages.Add($case.m)
        if (-not ($r.Status -eq 400 -and $r.Raw -match [regex]::Escape($case.m))) { $vBad += "$($case.n): $($r.Status)" }
    }
    Check 'API-6.1' 'Validation answers 400 with the catalog message: no name, blank name, role name 51, country / state name 61, node 0 and 5, state with country 0' ($vBad.Count -eq 0) ($vBad -join '; ')
    $atMax = @((Call 'POST' 'SupportData/SaveSupportData' @{ supportDataId = 1; name = ('E2E' + ('a' * 47)) } $tokA), (Call 'POST' 'SupportData/SaveSupportData' @{ supportDataId = 3; name = ('E2E' + ('b' * 57)) } $tokA))
    Check 'API-6.2' 'A name exactly at the column size is saved (role 50, country 60)' ($atMax[0].Status -eq 201 -and $atMax[1].Status -eq 201) "$($atMax[0].Status) $($atMax[1].Status)"
    $keyBad = @((Call 'GET' 'SupportData/GetSupportDataById?supportDataId=9&id=1' $null $tokA), (Call 'GET' 'SupportData/GetSupportDataById?supportDataId=1&id=0' $null $tokA), (Call 'DELETE' 'SupportData/DeleteSupportData?supportDataId=0&id=1' $null $tokA), (Call 'DELETE' 'SupportData/DeleteSupportData?supportDataId=1' $null $tokA), (Call 'PUT' 'SupportData/UpdateSupportData' @{ supportDataId = 1; id = 0; name = 'E2E X' } $tokA), (Call 'GET' 'SupportData/GetSupportData?supportDataId=7' $null $tokA), (Call 'GET' 'SupportData/GetSupportData' $null $tokA))
    Check 'API-6.3' 'A bad node or identifier in GetSupportDataById, DeleteSupportData, UpdateSupportData and GetSupportData answers 400' (@($keyBad | Where-Object { $_.Status -ne 400 }).Count -eq 0) (($keyBad | ForEach-Object { $_.Status }) -join ' ')
    $nf = @((Call 'GET' 'SupportData/GetSupportDataById?supportDataId=3&id=999999' $null $tokA), (Call 'GET' 'SupportData/GetSupportDataById?supportDataId=4&id=999999' $null $tokA), (Call 'PUT' 'SupportData/UpdateSupportData' @{ supportDataId = 3; id = 999999; name = 'E2E X' } $tokA), (Call 'PUT' 'SupportData/UpdateSupportData' @{ supportDataId = 4; id = 999999; name = 'E2E X'; countryId = 1 } $tokA), (Call 'PUT' 'SupportData/UpdateSupportData' @{ supportDataId = 1; id = 999999; name = 'E2E X' } $tokA), (Call 'DELETE' 'SupportData/DeleteSupportData?supportDataId=1&id=999999' $null $tokA), (Call 'DELETE' 'SupportData/DeleteSupportData?supportDataId=3&id=999999' $null $tokA))
    Check 'API-6.4' 'An unknown id answers 404 "No Record Found." on get, update and delete of every node' (@($nf | Where-Object { $_.Status -ne 404 }).Count -eq 0 -and $nf[2].Json.statusMessage -eq 'No Record Found.') (($nf | ForEach-Object { $_.Status }) -join ' ')

    # ===================== Paging, sort, search (API-7) =====================
    foreach ($i in 1..5) { Call 'POST' 'SupportData/SaveSupportData' @{ supportDataId = 1; name = "E2E Page $i" } $tokA | Out-Null }
    $pg1 = Call 'GET' 'SupportData/GetSupportData?supportDataId=1&search=E2E Page&pageNumber=1&pageSize=2' $null $tokA
    $pg2 = Call 'GET' 'SupportData/GetSupportData?supportDataId=1&search=E2E Page&pageNumber=2&pageSize=2' $null $tokA
    $pg3 = Call 'GET' 'SupportData/GetSupportData?supportDataId=1&search=E2E Page&pageNumber=3&pageSize=2' $null $tokA
    Check 'API-7.1' 'Paging in SQL: page size 2 of 5 matches gives pages of 2, 2, 1 rows, totalCount 5 each time, no overlap, in name order' ((Names $pg1) -join ',' -eq 'E2E Page 1,E2E Page 2' -and (Names $pg2) -join ',' -eq 'E2E Page 3,E2E Page 4' -and (Names $pg3) -join ',' -eq 'E2E Page 5' -and $pg1.Json.resultData.totalCount -eq 5 -and $pg3.Json.resultData.totalCount -eq 5 -and $pg2.Json.resultData.pageNumber -eq 2 -and $pg2.Json.resultData.pageSize -eq 2) (($pg1, $pg2, $pg3 | ForEach-Object { (Names $_) -join '+' }) -join ' / ')
    $desc = Call 'GET' 'SupportData/GetSupportData?supportDataId=1&search=E2E Page&pageSize=5&sortDescending=true&sortBy=name' $null $tokA
    Check 'API-7.2' 'sortBy=name with sortDescending=true reverses the order' ((Names $desc) -join ',' -eq 'E2E Page 5,E2E Page 4,E2E Page 3,E2E Page 2,E2E Page 1') ((Names $desc) -join ',')
    $unk = Call 'GET' 'SupportData/GetSupportData?supportDataId=1&search=E2E Page&pageSize=5&sortBy=bogus' $null $tokA
    $ctryOnRole = Call 'GET' 'SupportData/GetSupportData?supportDataId=1&search=E2E Page&pageSize=5&sortBy=country' $null $tokA
    Check 'API-7.3' 'The sort whitelist: an unknown column name (or "country" on a role list) falls back to name order, 200' ($unk.Status -eq 200 -and (Names $unk) -join ',' -eq 'E2E Page 1,E2E Page 2,E2E Page 3,E2E Page 4,E2E Page 5' -and $ctryOnRole.Status -eq 200 -and @(Names $ctryOnRole)[0] -eq 'E2E Page 1') ''
    $mid = Call 'GET' 'SupportData/GetSupportData?supportDataId=1&search=age' $null $tokA
    Check 'API-7.4' 'Search is a prefix match on the name: "E2E Page 3" is found, "age" (inside the name) finds nothing, no match gives an empty page' ((Call 'GET' 'SupportData/GetSupportData?supportDataId=1&search=E2E Page 3' $null $tokA).Json.resultData.totalCount -eq 1 -and $mid.Json.resultData.totalCount -eq 0 -and @($mid.Json.resultData.items).Count -eq 0) ''
    $badPage = @((Call 'GET' 'SupportData/GetSupportData?supportDataId=1&pageSize=0' $null $tokA), (Call 'GET' 'SupportData/GetSupportData?supportDataId=1&pageSize=101' $null $tokA), (Call 'GET' 'SupportData/GetSupportData?supportDataId=1&pageNumber=0' $null $tokA), (Call 'GET' ('SupportData/GetSupportData?supportDataId=1&search=' + ('a' * 101)) $null $tokA))
    Check 'API-7.5' 'Out-of-range paging is refused by the validator (page size 0 and 101, page 0, search longer than 100): 400' (@($badPage | Where-Object { $_.Status -ne 400 }).Count -eq 0) (($badPage | ForEach-Object { $_.Status }) -join ' ')
    $st = Call 'GET' 'SupportData/GetSupportData?supportDataId=4&sortBy=country&pageSize=100&countryId=1' $null $tokA
    $stAll = Call 'GET' 'SupportData/GetSupportData?supportDataId=4&sortBy=country&pageSize=100' $null $tokA
    $countries = @($stAll.Json.resultData.items | ForEach-Object { $_.countryName })
    $sorted = @($countries | Sort-Object -CaseSensitive:$false)
    Check 'API-7.6' 'States: sortBy=country orders by country name then state name; the country filter limits the list; the list is paged on the server (pageSize 100 of 69+)' ($st.Json.resultData.totalCount -eq 56 -and (($countries -join '|') -eq ($sorted -join '|')) -and $stAll.Json.resultData.items.Count -eq [Math]::Min(100, $stAll.Json.resultData.totalCount)) "total=$($stAll.Json.resultData.totalCount)"
    $stSearch = Call 'GET' 'SupportData/GetSupportData?supportDataId=4&search=New&countryId=1' $null $tokA
    Check 'API-7.7' 'States: prefix search inside a country (New: Hampshire, Jersey, Mexico, York)' ($stSearch.Json.resultData.totalCount -eq 4) "total=$($stSearch.Json.resultData.totalCount)"
    $ctrySearch = Call 'GET' 'SupportData/GetSupportData?supportDataId=3&search=United&pageSize=50' $null $tokA
    Check 'API-7.8' 'Countries: prefix search "United" finds the United States, Kingdom, Arab Emirates ... and is paged' ($ctrySearch.Status -eq 200 -and $ctrySearch.Json.resultData.totalCount -ge 3 -and (Names $ctrySearch) -contains 'United States') "total=$($ctrySearch.Json.resultData.totalCount)"

    # ===================== Messages, secrets, swagger =====================
    $messages.Add($no[0].Json.statusMessage)
    Check 'API-8.1' 'Every message the API sent in this run is Title Case and ends with a period' (@($messages | Where-Object { -not (IsTitleCase $_) }).Count -eq 0) (($messages | Where-Object { -not (IsTitleCase $_) }) -join ' | ')
    $text = $allRaw.ToString()
    Check 'API-8.2' 'No password, encrypted password or hash, or stack trace appears in any answer of this run' ($text -notmatch '"passwordEncrypted"' -and $text -notmatch '"passwordHash"' -and $text -notmatch [regex]::Escape($tempPassword) -and $text -notmatch 'System\.' -and $text -notmatch 'at CatholicConnect') ''
    $docs = Call 'GET' '../../swagger/docs.json'
    Check 'API-8.3' 'The Swagger document list answers 200' ($docs.Status -eq 200) "status=$($docs.Status)"

    # ===================== Database: no dynamic SQL, plan on 100,000 rows (DB-1, DB-2) =====================
    $script = Join-Path (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))))) 'Source\Database\2.Script\052_ParishAcutis_SupportData_V2.sql'
    if (Test-Path $script) {
        $code = (Get-Content $script) | Where-Object { $_ -notmatch '^\s*--' }
        $dyn = @($code | Select-String -Pattern 'sp_executesql|EXEC\s*\(|EXECUTE\s*\(|EXEC\s+@|EXECUTE\s+@')
        Check 'DB-1' 'The procedure has no dynamic SQL (no sp_executesql, no EXEC of a built string)' ($dyn.Count -eq 0) "script=$([IO.Path]::GetFileName($script))"
    }
    else { Check 'DB-1' 'The procedure has no dynamic SQL' $false "script not found: $script" }

    $seed = @'
SET NOCOUNT ON;
DECLARE @r0 int = (SELECT COUNT(*) FROM dbo.Role), @c0 int = (SELECT COUNT(*) FROM dbo.Country), @s0 int = (SELECT COUNT(*) FROM dbo.State);
BEGIN TRANSACTION;
;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b CROSS JOIN sys.all_objects c)
INSERT INTO dbo.Role (Name, RoleType, IsSystem) SELECT N'Seed Role ' + CAST(i AS nvarchar(10)), CASE WHEN i % 2 = 0 THEN 1 ELSE 2 END, 0 FROM n;
;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b CROSS JOIN sys.all_objects c)
INSERT INTO dbo.Country (Id, Name, IsActive) SELECT 1000000 + i, N'Seed Country ' + CAST(i AS nvarchar(10)), 1 FROM n;
;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b CROSS JOIN sys.all_objects c)
INSERT INTO dbo.State (Id, CountryId, Name, IsState, IsActive) SELECT 2000000 + i, 1000000 + ((i - 1) % 2000) + 1, N'Seed State ' + CAST(i AS nvarchar(10)), 1, 1 FROM n;
UPDATE STATISTICS dbo.Role; UPDATE STATISTICS dbo.Country; UPDATE STATISTICS dbo.State;
CREATE TABLE #t (Label nvarchar(40), Ms int);
DECLARE @s datetime2;
EXEC ParishAcutis.usp_SupportData_Manage @ActionId = 5, @SupportDataId = 1, @PageNumber = 1, @PageSize = 5; -- warm-up: compiles the procedure
SET @s = SYSUTCDATETIME(); EXEC ParishAcutis.usp_SupportData_Manage @ActionId = 5, @SupportDataId = 1, @PageNumber = 1, @PageSize = 20; INSERT #t VALUES (N'node1 page 1', DATEDIFF(MILLISECOND, @s, SYSUTCDATETIME()));
SET @s = SYSUTCDATETIME(); EXEC ParishAcutis.usp_SupportData_Manage @ActionId = 5, @SupportDataId = 1, @PageNumber = 1, @PageSize = 20, @Search = N'Seed Role 99'; INSERT #t VALUES (N'node1 search', DATEDIFF(MILLISECOND, @s, SYSUTCDATETIME()));
SET @s = SYSUTCDATETIME(); EXEC ParishAcutis.usp_SupportData_Manage @ActionId = 5, @SupportDataId = 1, @PageNumber = 1, @PageSize = 20, @SortDescending = 1; INSERT #t VALUES (N'node1 descending', DATEDIFF(MILLISECOND, @s, SYSUTCDATETIME()));
SET @s = SYSUTCDATETIME(); EXEC ParishAcutis.usp_SupportData_Manage @ActionId = 5, @SupportDataId = 2, @PageNumber = 1, @PageSize = 20; INSERT #t VALUES (N'node2 page 1', DATEDIFF(MILLISECOND, @s, SYSUTCDATETIME()));
SET @s = SYSUTCDATETIME(); EXEC ParishAcutis.usp_SupportData_Manage @ActionId = 5, @SupportDataId = 3, @PageNumber = 1, @PageSize = 20; INSERT #t VALUES (N'node3 page 1', DATEDIFF(MILLISECOND, @s, SYSUTCDATETIME()));
SET @s = SYSUTCDATETIME(); EXEC ParishAcutis.usp_SupportData_Manage @ActionId = 5, @SupportDataId = 3, @PageNumber = 1, @PageSize = 20, @Search = N'Seed Country 77'; INSERT #t VALUES (N'node3 search', DATEDIFF(MILLISECOND, @s, SYSUTCDATETIME()));
SET @s = SYSUTCDATETIME(); EXEC ParishAcutis.usp_SupportData_Manage @ActionId = 5, @SupportDataId = 4, @PageNumber = 1, @PageSize = 20; INSERT #t VALUES (N'node4 page 1', DATEDIFF(MILLISECOND, @s, SYSUTCDATETIME()));
SET @s = SYSUTCDATETIME(); EXEC ParishAcutis.usp_SupportData_Manage @ActionId = 5, @SupportDataId = 4, @PageNumber = 1, @PageSize = 20, @CountryId = 1000005; INSERT #t VALUES (N'node4 country filter', DATEDIFF(MILLISECOND, @s, SYSUTCDATETIME()));
SET @s = SYSUTCDATETIME(); EXEC ParishAcutis.usp_SupportData_Manage @ActionId = 5, @SupportDataId = 4, @PageNumber = 1, @PageSize = 20, @Search = N'Seed State 5'; INSERT #t VALUES (N'node4 search', DATEDIFF(MILLISECOND, @s, SYSUTCDATETIME()));
SET @s = SYSUTCDATETIME(); EXEC ParishAcutis.usp_SupportData_Manage @ActionId = 5, @SupportDataId = 4, @PageNumber = 1, @PageSize = 20, @SortBy = N'country'; INSERT #t VALUES (N'node4 sort country', DATEDIFF(MILLISECOND, @s, SYSUTCDATETIME()));
SELECT N'TIMING ' + Label + N' ' + CAST(Ms AS nvarchar(10)) FROM #t;
ROLLBACK TRANSACTION;
SELECT N'ROWS ' + CAST((SELECT COUNT(*) FROM dbo.Role) - @r0 AS nvarchar(10)) + N' ' + CAST((SELECT COUNT(*) FROM dbo.Country) - @c0 AS nvarchar(10)) + N' ' + CAST((SELECT COUNT(*) FROM dbo.State) - @s0 AS nvarchar(10));
'@
    $seedFile = Join-Path ([IO.Path]::GetTempPath()) ('e2e-phase2-plan-' + [Guid]::NewGuid().ToString('N') + '.sql')
    Set-Content -Path $seedFile -Value $seed -Encoding UTF8
    try { $planOut = & sqlcmd -C -I -b -h -1 -W -i $seedFile } finally { Remove-Item $seedFile -Force -ErrorAction SilentlyContinue }
    $timings = @($planOut | Where-Object { $_ -like 'TIMING *' } | ForEach-Object { $p = $_.Substring(7); $i = $p.LastIndexOf(' '); [pscustomobject]@{ Label = $p.Substring(0, $i); Ms = [int]$p.Substring($i + 1) } })
    $rowsLine = @($planOut | Where-Object { $_ -like 'ROWS *' })[0]
    Check 'DB-2' 'Every list call answers within 400 ms with 100,000 roles, countries and states in the tables, and the 300,000 seeded rows are rolled back (row counts back to the start)' ($timings.Count -eq 10 -and @($timings | Where-Object { $_.Ms -gt 400 }).Count -eq 0 -and $rowsLine -eq 'ROWS 0 0 0') ((($timings | ForEach-Object { "$($_.Label)=$($_.Ms)ms" }) -join '; ') + " | $rowsLine")
    Check 'DB-3' 'The rolled-back seed left nothing behind (no "Seed" role, country or state)' ([int](SqlValue "SELECT (SELECT COUNT(*) FROM dbo.Role WHERE Name LIKE N'Seed%') + (SELECT COUNT(*) FROM dbo.Country WHERE Name LIKE N'Seed%') + (SELECT COUNT(*) FROM dbo.State WHERE Name LIKE N'Seed%')") -eq 0) ''
}
finally {
    try { Cleanup; if ($grantedRights) { RestoreAcutisRights } } catch { Write-Output "cleanup failed: $($_.Exception.Message)" }
}

$failed = @($results | Where-Object { -not $_.Ok }).Count
Write-Output ''
Write-Output ('{0} cases, {1} passed, {2} failed' -f $results.Count, ($results.Count - $failed), $failed)
exit $failed
