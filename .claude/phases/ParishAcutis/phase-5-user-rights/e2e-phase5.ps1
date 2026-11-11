# End-to-end checks of phase 5 (the User Rights screen of the Acutis portal: the UserRight controller of ParishAcutis, and the password-must-differ rule of
# Authentication/ChangePassword) against a RUNNING ParishAcutis API and a database. Case list: .claude/phases/ParishAcutis/phase-5-user-rights/TEST.md.
#
# Prerequisites: the ParishAcutis API is running (direct: dotnet run --project Source/Backend/src/Services/ParishAcutis/CatholicConnect.ParishAcutis.API --launch-profile http --no-build;
# behind the gateway: the same project with --launch-profile https plus the gateway, then ACUTIS_API_BASE=http://localhost:5080/parish-acutis/api/v1 and E2E_VIA_GATEWAY=1),
# scripts 019 to 036 are applied. No account or password of the system is needed: the script creates its own temporary fictional accounts (e-mail ending
# @e2e.catholicconnect.local, a random password made in the script, the PBKDF2 hash made like NewHash in e2e-phase0.ps1), its own temporary dioceses (code and name starting
# with "E2E5") and one temporary diocese role, and removes everything it created in the finally block. Secrets are never written in this file: the database comes from the
# environment of the shell that runs it.
#   $env:SQLCMDSERVER, $env:SQLCMDDBNAME, and for a SQL login $env:SQLCMDUSER, $env:SQLCMDPASSWORD (without them sqlcmd uses the Windows account)
#   $env:E2E_CONNECTION_STRING   optional: the connection string handed to the Diocese API that the script starts on port 5083 (default: built from the SQLCMD variables)
# Optional: $env:ACUTIS_API_BASE (default http://localhost:5081/api/v1), $env:E2E_VIA_GATEWAY=1 (the Diocese API is then started with https and called through the gateway at
# http://localhost:5080/diocese/api/v1), $env:E2E_SKIP_DIOCESE_API=1 (do not start the Diocese API on port 5083: the cases that sign in to the Diocese portal are skipped).
#
# What it touches besides its own rows, and puts back in the finally block: the rights rows of roles 37 to 40 of the Acutis portal (a snapshot is taken first; rows added or
# changed by the run are deleted or restored; the rights of role 38 and 39 on User Rights that the access cases need are added for the run, marked CreatedBy = -99999). The
# rights of role 36 (Acutis Admin) are only read (a refused save must leave them as they were). The last block (DB-2) inserts 100,000 dioceses and 100,000 Diocese rights
# inside a transaction, times every call of the procedure and rolls the transaction back.
# Result: one line per case (PASS / FAIL) and a count; the exit code is the number of failures.

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$base = if ($env:ACUTIS_API_BASE) { $env:ACUTIS_API_BASE } else { 'http://localhost:5081/api/v1' }
$viaGateway = [bool]$env:E2E_VIA_GATEWAY
$dioceseBase = if ($viaGateway) { 'http://localhost:5080/diocese/api/v1' } else { 'http://localhost:5083/api/v1' }
$results = New-Object System.Collections.Generic.List[object]
$allRaw = New-Object System.Text.StringBuilder
$http = New-Object System.Net.Http.HttpClient
$http.Timeout = [TimeSpan]::FromSeconds(90)

function Call([string]$Method, [string]$Path, $Body = $null, [string]$Token = $null, [string]$Root = $base) {
    $headers = @{}
    if ($Token) { $headers['Authorization'] = "Bearer $Token" }
    $args2 = @{ Uri = "$Root/$Path"; Method = $Method; Headers = $headers; UseBasicParsing = $true; ContentType = 'application/json' }
    if ($null -ne $Body) { $args2['Body'] = ($Body | ConvertTo-Json -Compress -Depth 8) }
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

# A multipart/form-data request (the diocese form of phase 3, used here only to create the two temporary dioceses).
function CallForm([string]$Method, [string]$Path, [hashtable]$Fields, [string]$Token = $null) {
    $content = New-Object System.Net.Http.MultipartFormDataContent
    foreach ($k in $Fields.Keys) {
        foreach ($v in @($Fields[$k])) { $content.Add((New-Object System.Net.Http.StringContent([string]$v)), $k) }
    }
    $req = New-Object System.Net.Http.HttpRequestMessage((New-Object System.Net.Http.HttpMethod($Method)), "$base/$Path")
    $req.Content = $content
    if ($Token) { $req.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $Token) }
    $resp = $http.SendAsync($req).GetAwaiter().GetResult()
    $raw = $resp.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $json = $null
    try { $json = $raw | ConvertFrom-Json } catch { }
    [void]$allRaw.AppendLine($raw)
    return @{ Status = [int]$resp.StatusCode; Raw = $raw; Json = $json }
}

function Check([string]$Id, [string]$Case, [bool]$Ok, [string]$Detail = '') {
    $results.Add([pscustomobject]@{ Id = $Id; Case = $Case; Ok = $Ok; Detail = $Detail })
    $mark = if ($Ok) { 'PASS' } else { 'FAIL' }
    Write-Output ('{0}  {1}  {2}  {3}' -f $mark, $Id, $Case, $Detail)
}

function Sql([string]$Query) { & sqlcmd -C -I -b -h -1 -W -Q "SET NOCOUNT ON; $Query" }
function SqlValue([string]$Query) { return ((Sql $Query) | Select-Object -First 1) }
function Column([string]$Query) { return @(Sql $Query | Where-Object { $_ -ne '' }) }

function NewHash([string]$Plain) {
    $salt = New-Object byte[] 16
    [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($salt)
    $p = New-Object Security.Cryptography.Rfc2898DeriveBytes($Plain, $salt, 600000, [Security.Cryptography.HashAlgorithmName]::SHA256)
    $h = $p.GetBytes(32)
    return ('v1.600000.{0}.{1}' -f [Convert]::ToBase64String($salt), [Convert]::ToBase64String($h))
}

function IsTitleCase([string]$Message) {
    if (-not $Message -or -not $Message.EndsWith('.')) { return $false }
    foreach ($word in ($Message.TrimEnd('.') -split ' ')) {
        if ($word.Length -gt 0 -and $word[0] -cmatch '[a-z]') { return $false }
    }
    return $true
}

function Right([int]$FeatureId, [int]$Access) { return @{ featureId = $FeatureId; accessRight = $Access } }
function SaveBody([int]$Portal, [int]$Role, $Diocese, $Rights) {
    $b = @{ portalId = $Portal; roleId = $Role; rights = @($Rights) }
    if ($null -ne $Diocese) { $b['dioceseId'] = $Diocese }
    return $b
}
function FeatureOf($Response, [int]$FeatureId) { return @($Response.Json.resultData.features | Where-Object { $_.featureId -eq $FeatureId }) | Select-Object -First 1 }
function MenuOf($Response, [int]$FeatureId) { return @($Response.Json.resultData.menu | Where-Object { $_.featureId -eq $FeatureId }) | Select-Object -First 1 }

$suffix = '@e2e.catholicconnect.local'
$tempPassword = 'E2e#Temp' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'a1'
$tempHash = NewHash $tempPassword
$strongPassword = 'Str#' + [Guid]::NewGuid().ToString('N').Substring(0, 10) + 'Aa1'
$newPassword = 'New#' + [Guid]::NewGuid().ToString('N').Substring(0, 10) + 'Bb2'
$messages = New-Object System.Collections.Generic.List[string]
$stateA = [int](SqlValue 'SELECT TOP 1 Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id')
$baseline = @()

function DioceseForm([string]$Code, [string]$Name, [string]$AdminEmail) {
    return @{
        code = $Code; name = $Name; startedOn = '2000-01-15'; establishedOn = '2001-06-01'; addressLine1 = '1 Cathedral Square'; city = 'Springfield'; stateId = "$stateA"
        zipCode = '95014-1234'; countryId = '1'; email = "office-$Code$suffix"; mobile = '(555) 123-4567'; isClosed = 'false'
        adminFirstName = 'Ada'; adminLastName = 'Admin'; adminGender = '1'; adminEmail = $AdminEmail; password = $strongPassword; confirmPassword = $strongPassword
    }
}

function Cleanup() {
    $in = "(SELECT Id FROM dbo.Diocese WHERE Name LIKE N'E2E5%' OR Code LIKE N'E2E5%')"
    Sql "DELETE FROM Diocese.ModuleRight WHERE DioceseId IN $in;
         DELETE FROM dbo.Role WHERE Name LIKE N'E2E5%';
         UPDATE dbo.Diocese SET AdminUserId = NULL, BishopId = NULL WHERE Id IN $in;
         DELETE FROM Diocese.DioceseSetting WHERE DioceseId IN $in;
         DELETE FROM dbo.Vicariate WHERE DioceseId IN $in;
         DELETE FROM dbo.UserRole WHERE UserId IN (SELECT Id FROM dbo.UserDetails WHERE Email LIKE N'%$suffix');
         DELETE FROM dbo.UserDetails WHERE Email LIKE N'%$suffix';
         DELETE FROM dbo.Diocese WHERE Name LIKE N'E2E5%' OR Code LIKE N'E2E5%';" | Out-Null
}

function RestoreAcutisRights() {
    $ids = if ($baseline.Count -gt 0) { (($baseline | ForEach-Object { ($_ -split '\|')[0] }) -join ',') } else { '-1' }
    Sql "DELETE FROM ParishAcutis.ModuleRight WHERE RoleId IN (37, 38, 39, 40) AND Id NOT IN ($ids);" | Out-Null
    Sql 'UPDATE ParishAcutis.ModuleRight SET AccessRight = 1 WHERE RoleId = 36 AND FeatureId = 7 AND AccessRight <> 1;' | Out-Null
    foreach ($line in $baseline) {
        $p = $line -split '\|'
        Sql "UPDATE ParishAcutis.ModuleRight SET AccessRight = $($p[2]) WHERE Id = $($p[0]) AND AccessRight <> $($p[2]);" | Out-Null
    }
}

$dioceseApi = $null
try {
    Cleanup
    Sql 'DELETE FROM ParishAcutis.ModuleRight WHERE CreatedBy = -99999;' | Out-Null
    $baseline = @(Column "SELECT CAST(Id AS varchar(10)) + '|' + CAST(FeatureId AS varchar(10)) + '|' + CAST(AccessRight AS varchar(3)) FROM ParishAcutis.ModuleRight WHERE RoleId IN (37, 38, 39, 40) ORDER BY Id")
    $adminRows0 = SqlValue "SELECT CAST(COUNT(*) AS varchar(10)) + '/' + CAST(ISNULL(SUM(AccessRight * FeatureId), 0) AS varchar(20)) FROM ParishAcutis.ModuleRight WHERE RoleId = 36"
    # Rights for the access cases: role 38 Read/Write and role 39 Read Only on User Rights (feature 7); roles 36 (seeded) and 40 (none) complete the set.
    Sql "INSERT INTO ParishAcutis.ModuleRight (RoleId, FeatureId, AccessRight, CreatedBy) SELECT v.RoleId, 7, v.AccessRight, -99999 FROM (VALUES (38, 1), (39, 2)) AS v (RoleId, AccessRight) WHERE NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight m WHERE m.RoleId = v.RoleId AND m.FeatureId = 7);" | Out-Null
    Sql "INSERT INTO dbo.UserDetails (Email, PasswordHash, FirstName, LastName, PrimaryRoleId, HasAcutisPortalAccess) VALUES
         (N'e2e-admin$suffix', '$tempHash', N'Admin', N'A', 36, 1), (N'e2e-readwrite$suffix', '$tempHash', N'Read', N'Write', 38, 1),
         (N'e2e-readonly$suffix', '$tempHash', N'Read', N'Only', 39, 1), (N'e2e-noright$suffix', '$tempHash', N'No', N'Right', 40, 1),
         (N'e2e-member$suffix', '$tempHash', N'Member', N'Service', 37, 1);" | Out-Null

    function SignIn([string]$Email) { $s = Call 'POST' 'Authentication/SignIn' @{ email = $Email; password = $tempPassword }; return $s.Json.resultData.token }
    $tokA = SignIn "e2e-admin$suffix"
    $tokRW = SignIn "e2e-readwrite$suffix"
    $tokRO = SignIn "e2e-readonly$suffix"
    $tokNo = SignIn "e2e-noright$suffix"
    $tokM = SignIn "e2e-member$suffix"
    $idA = [int](SqlValue "SELECT Id FROM dbo.UserDetails WHERE Email = N'e2e-admin$suffix'")
    $idRW = [int](SqlValue "SELECT Id FROM dbo.UserDetails WHERE Email = N'e2e-readwrite$suffix'")
    Check 'SETUP' 'Five temporary accounts signed in (Acutis Admin, Read/Write and Read Only on User Rights, no right, a Member Service user)' ($tokA -and $tokRW -and $tokRO -and $tokNo -and $tokM) ''

    # Two temporary dioceses made through the Acutis diocese API (phase 3), with their Diocese portal administrators; a staff user of each; a diocese-added role of Alpha.
    $dA = CallForm 'POST' 'Diocese/SaveDiocese' (DioceseForm 'E2E5-DA' 'E2E5 Diocese Alpha' "e2e5-da-admin$suffix") $tokA
    $dB = CallForm 'POST' 'Diocese/SaveDiocese' (DioceseForm 'E2E5-DB' 'E2E5 Diocese Beta' "e2e5-db-admin$suffix") $tokA
    $dioA = [int]$dA.Json.resultData
    $dioB = [int]$dB.Json.resultData
    Check 'SETUP-2' 'Two temporary dioceses created (Alpha, Beta) with the default rights matrix of phase 3' ($dA.Status -eq 201 -and $dB.Status -eq 201 -and $dioA -gt 0 -and $dioB -gt 0 -and $dioA -ne $dioB -and [int](SqlValue "SELECT COUNT(*) FROM Diocese.ModuleRight WHERE DioceseId = $dioA") -gt 0) "alpha=$dioA beta=$dioB"
    Sql "INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordHash, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess) VALUES
         ($dioA, N'e2e5-staff-a$suffix', '$tempHash', N'Sam', N'StaffA', 7, 1), ($dioB, N'e2e5-staff-b$suffix', '$tempHash', N'Sue', N'StaffB', 7, 1);
         INSERT INTO dbo.Role (Name, RoleType, DioceseId) VALUES (N'E2E5 Alpha Role', 1, $dioA);" | Out-Null
    $alphaRole = [int](SqlValue "SELECT Id FROM dbo.Role WHERE Name = N'E2E5 Alpha Role'")
    $featureTotalAcutis = [int](SqlValue 'SELECT COUNT(*) FROM ParishAcutis.ModuleFeature WHERE IsActive = 1')
    $featureTotalDiocese = [int](SqlValue 'SELECT COUNT(*) FROM Diocese.ModuleFeature WHERE IsActive = 1')
    $dioceseRightsBeta0 = SqlValue "SELECT CAST(COUNT(*) AS varchar(10)) + '/' + CAST(ISNULL(SUM(CAST(AccessRight AS int) * FeatureId * RoleId), 0) AS varchar(20)) FROM Diocese.ModuleRight WHERE DioceseId = $dioB"
    $allDioceseRows0 = [int](SqlValue 'SELECT COUNT(*) FROM Diocese.ModuleRight')

    # ===================== Access (API-1) =====================
    $q = "UserRight/GetRights?portalId=1&roleId=37"
    $anon = @(
        (Call 'GET' 'UserRight/GetRightRoles?portalId=1'), (Call 'GET' 'UserRight/GetRightDioceses'), (Call 'GET' $q), (Call 'PUT' 'UserRight/SaveRights' (SaveBody 1 37 $null @((Right 5 1)))),
        (Call 'GET' $q $null 'not.a.token')
    )
    Check 'API-1.1' 'Anonymous calls (all four actions and a bad token) answer 401' (@($anon | Where-Object { $_.Status -ne 401 }).Count -eq 0) (($anon | ForEach-Object { $_.Status }) -join ' ')
    $no = @(
        (Call 'GET' 'UserRight/GetRightRoles?portalId=1' $null $tokNo), (Call 'GET' 'UserRight/GetRightDioceses' $null $tokNo), (Call 'GET' $q $null $tokNo),
        (Call 'PUT' 'UserRight/SaveRights' (SaveBody 1 37 $null @((Right 5 1))) $tokNo)
    )
    Check 'API-1.2' 'A role WITHOUT the User Rights right gets 403 on every action; nothing was written' (@($no | Where-Object { $_.Status -ne 403 }).Count -eq 0 -and $null -eq (SqlValue 'SELECT AccessRight FROM ParishAcutis.ModuleRight WHERE RoleId = 37 AND FeatureId = 5')) (($no | ForEach-Object { $_.Status }) -join ' ')
    $messages.Add($no[0].Json.statusMessage)
    Check 'API-1.3' 'The 403 body carries the standard permission message' ($no[0].Json.statusMessage -eq 'You Do Not Have Permission To Perform This Action.') $no[0].Json.statusMessage
    $ro = @((Call 'GET' 'UserRight/GetRightRoles?portalId=1' $null $tokRO), (Call 'GET' 'UserRight/GetRightDioceses' $null $tokRO), (Call 'GET' $q $null $tokRO))
    $roSave = Call 'PUT' 'UserRight/SaveRights' (SaveBody 1 37 $null @((Right 5 1))) $tokRO
    Check 'API-1.4' 'Read Only on User Rights can read all three lists (200) but SaveRights answers 403 and writes nothing' (@($ro | Where-Object { $_.Status -ne 200 }).Count -eq 0 -and $roSave.Status -eq 403 -and $null -eq (SqlValue 'SELECT AccessRight FROM ParishAcutis.ModuleRight WHERE RoleId = 37 AND FeatureId = 5')) "$(($ro | ForEach-Object { $_.Status }) -join ' ') save=$($roSave.Status)"

    # ===================== Lists: roles and dioceses (API-2) =====================
    $r1 = Call 'GET' 'UserRight/GetRightRoles?portalId=1' $null $tokA
    $ids1 = @($r1.Json.resultData | ForEach-Object { $_.id }) | Sort-Object
    Check 'API-2.1' 'Portal 1 (Acutis) lists exactly the five Acutis roles 36 to 40 by name' ($r1.Status -eq 200 -and ($ids1 -join ',') -eq '36,37,38,39,40' -and $r1.Json.resultData[0].name -eq 'Acutis Admin') ($ids1 -join ',')
    $r2g = Call 'GET' 'UserRight/GetRightRoles?portalId=2' $null $tokA
    $r2a = Call 'GET' "UserRight/GetRightRoles?portalId=2&dioceseId=$dioA" $null $tokA
    $r2b = Call 'GET' "UserRight/GetRightRoles?portalId=2&dioceseId=$dioB" $null $tokA
    $idsG = @($r2g.Json.resultData | ForEach-Object { $_.id })
    $idsA = @($r2a.Json.resultData | ForEach-Object { $_.id })
    $idsB = @($r2b.Json.resultData | ForEach-Object { $_.id })
    $expectedGlobal = (Column 'SELECT CAST(Id AS varchar(10)) FROM dbo.Role WHERE RoleType IN (0, 1) AND IsDeleted = 0 AND DioceseId IS NULL ORDER BY Id') -join ','
    Check 'API-2.2' 'Portal 2 (Diocese) lists the global roles of role type 0 and 1 only (no Acutis, parish or ministry role); a role a diocese added shows for that diocese and for no other' (($idsG | Sort-Object) -join ',' -eq $expectedGlobal -and $idsA -contains $alphaRole -and $idsG -notcontains $alphaRole -and $idsB -notcontains $alphaRole -and $idsA -notcontains 36 -and $idsA -notcontains 15 -and $idsA -contains 7 -and $idsB -contains 7) "global=$($idsG.Count) alpha=$($idsA.Count) beta=$($idsB.Count)"
    $d1 = Call 'GET' 'UserRight/GetRightDioceses?search=E2E5%20Diocese&pageSize=1' $null $tokA
    $d2 = Call 'GET' 'UserRight/GetRightDioceses?search=e2e5%20diocese%20al' $null $tokA
    $d3 = Call 'GET' 'UserRight/GetRightDioceses?search=Diocese%20Al&pageSize=5' $null $tokA
    $d4 = Call 'GET' 'UserRight/GetRightDioceses?pageNumber=1&pageSize=2' $null $tokA
    Check 'API-2.3' 'The diocese selector is paged and searched on the server: prefix match on the name in any letter case (not "contains"), page size honoured, total count, by name, code and name returned' ($d1.Status -eq 200 -and $d1.Json.resultData.items.Count -eq 1 -and $d1.Json.resultData.totalCount -eq 2 -and $d2.Json.resultData.totalCount -eq 1 -and $d2.Json.resultData.items[0].id -eq $dioA -and $d2.Json.resultData.items[0].name -eq 'E2E5 Diocese Alpha' -and $d3.Json.resultData.totalCount -eq 0 -and $d4.Json.resultData.items.Count -le 2 -and $d4.Json.resultData.pageSize -eq 2) "page1=$($d1.Json.resultData.items.Count)/$($d1.Json.resultData.totalCount) ci=$($d2.Json.resultData.totalCount) contains=$($d3.Json.resultData.totalCount)"
    $d5 = Call 'GET' 'UserRight/GetRightDioceses?pageSize=101' $null $tokA
    Check 'API-2.4' 'A page size over 100 answers 400 (the validator owns the limit)' ($d5.Status -eq 400) "status=$($d5.Status)"

    # ===================== Acutis portal: grant and revoke, sign in as the role (API-3) =====================
    $t0 = Call 'GET' 'UserRight/GetRights?portalId=1&roleId=37' $null $tokA
    $f0 = @($t0.Json.resultData.features)
    $grantable = @($f0 | Where-Object { $_.canGrant })
    Check 'API-3.1' 'GetRights of role 37 returns every active feature of the Acutis menu in menu order with the EFFECTIVE access: no row is Deny (0), headers are not grantable' ($t0.Status -eq 200 -and $f0.Count -eq $featureTotalAcutis -and @($f0 | Where-Object { $_.accessRight -ne 0 }).Count -eq 0 -and $grantable.Count -eq 7 -and (FeatureOf $t0 2).canGrant -eq $false -and (FeatureOf $t0 6).canGrant -eq $false -and $t0.Json.resultData.roleName -eq 'Member Service' -and $null -eq $t0.Json.resultData.dioceseId) "features=$($f0.Count) grantable=$($grantable.Count)"
    $m0 = Call 'GET' 'Authentication/GetSession' $null $tokM
    $m0users = Call 'GET' 'User/GetUsers' $null $tokM
    Check 'API-3.2' 'Before the grant: the Member Service user has no page in the menu and a guarded endpoint (User Details) answers 403' ($m0.Status -eq 200 -and @($m0.Json.resultData.menu | Where-Object { $_.routePath }).Count -eq 0 -and $m0users.Status -eq 403) "pages=$(@($m0.Json.resultData.menu | Where-Object { $_.routePath }).Count) users=$($m0users.Status)"
    $s1 = Call 'PUT' 'UserRight/SaveRights' (SaveBody 1 37 $null @((Right 5 2), (Right 8 1))) $tokA
    $messages.Add($s1.Json.statusMessage)
    $rowsAfter1 = Column 'SELECT CAST(FeatureId AS varchar(5)) + ''='' + CAST(AccessRight AS varchar(3)) + '' by '' + CAST(CreatedBy AS varchar(10)) FROM ParishAcutis.ModuleRight WHERE RoleId = 37 ORDER BY FeatureId'
    Check 'API-3.3' 'SaveRights (Read Only on User Details, Read/Write on Data Acquisition) answers 200 "Updated Successfully." with the number of rights changed (2); the rows are stored with the creator stamped from the TOKEN' ($s1.Status -eq 200 -and $s1.Json.statusMessage -eq 'Updated Successfully.' -and $s1.Json.resultData -eq 2 -and ($rowsAfter1 -join ';') -eq "5=2 by $idA;8=1 by $idA") ($rowsAfter1 -join ';')
    $m1 = Call 'GET' 'Authentication/GetSession' $null $tokM
    $m1users = Call 'GET' 'User/GetUsers' $null $tokM
    $m1del = Call 'DELETE' 'User/DeleteUser?id=2147483000' $null $tokM
    Check 'API-3.4' 'At once, with the SAME token: the menu shows User Details (Read Only 2) and Data Acquisition (Read/Write 1), GetUsers answers 200, a delete answers 403 (Read Only cannot write)' ((MenuOf $m1 5).accessRight -eq 2 -and (MenuOf $m1 8).accessRight -eq 1 -and $m1users.Status -eq 200 -and $m1del.Status -eq 403) "menu5=$((MenuOf $m1 5).accessRight) menu8=$((MenuOf $m1 8).accessRight) users=$($m1users.Status) delete=$($m1del.Status)"
    $s2 = Call 'PUT' 'UserRight/SaveRights' (SaveBody 1 37 $null @((Right 5 1))) $tokA
    $m2del = Call 'DELETE' 'User/DeleteUser?id=2147483000' $null $tokM
    Check 'API-3.5' 'Upgraded to Read/Write: the same token now passes the write check (the delete of a missing user answers 404, not 403)' ($s2.Status -eq 200 -and $s2.Json.resultData -eq 1 -and $m2del.Status -eq 404) "save=$($s2.Status) delete=$($m2del.Status)"
    $s3 = Call 'PUT' 'UserRight/SaveRights' (SaveBody 1 37 $null @((Right 5 0), (Right 8 0))) $tokA
    $m3 = Call 'GET' 'Authentication/GetSession' $null $tokM
    $m3users = Call 'GET' 'User/GetUsers' $null $tokM
    $rows3 = Column 'SELECT CAST(FeatureId AS varchar(5)) + ''='' + CAST(AccessRight AS varchar(3)) + '' upd '' + ISNULL(CAST(UpdatedBy AS varchar(10)), ''-'') FROM ParishAcutis.ModuleRight WHERE RoleId = 37 ORDER BY FeatureId'
    Check 'API-3.6' 'Revoked (Deny): the same token is refused at once (GetUsers 403), both entries are gone from the menu, the rows are kept with access 0 and the updater stamped, no extra row' ($s3.Status -eq 200 -and $m3users.Status -eq 403 -and $null -eq (MenuOf $m3 5) -and $null -eq (MenuOf $m3 8) -and ($rows3 -join ';') -eq "5=0 upd $idA;8=0 upd $idA") ($rows3 -join ';')
    $t1 = Call 'GET' 'UserRight/GetRights?portalId=1&roleId=37' $null $tokA
    Check 'API-3.7' 'GetRights after the revoke shows Deny again for every feature' (@((@($t1.Json.resultData.features) | Where-Object { $_.accessRight -ne 0 })).Count -eq 0) ''
    $tokM2 = SignIn "e2e-member$suffix"
    Check 'API-3.8' 'A fresh sign-in as the role gives the same menu as the live session (headers only) after the revoke' ($tokM2 -and @((Call 'GET' 'Authentication/GetSession' $null $tokM2).Json.resultData.menu | Where-Object { $_.routePath }).Count -eq 0) ''
    $forged = Call 'PUT' 'UserRight/SaveRights' @{ portalId = 1; roleId = 37; createdBy = 999; updatedBy = 999; userId = 999; rights = @((Right 9 2)) } $tokA
    $forgedRow = SqlValue 'SELECT CAST(CreatedBy AS varchar(10)) FROM ParishAcutis.ModuleRight WHERE RoleId = 37 AND FeatureId = 9'
    Check 'API-3.9' 'A creator or user id sent in the body is ignored: the row is stamped with the signed-in administrator' ($forged.Status -eq 200 -and $forgedRow -eq "$idA") "createdBy=$forgedRow"

    # ===================== Atomic, scoped, idempotent (DB-1) =====================
    $before = SqlValue 'SELECT CAST(COUNT(*) AS varchar(10)) + ''/'' + CAST(ISNULL(SUM(AccessRight * FeatureId), 0) AS varchar(20)) + ''/'' + CAST(ISNULL(MAX(UpdatedAt), ''1900-01-01'') AS varchar(40)) FROM ParishAcutis.ModuleRight WHERE RoleId = 37'
    $same1 = Call 'PUT' 'UserRight/SaveRights' (SaveBody 1 37 $null @((Right 5 0), (Right 8 0), (Right 9 2))) $tokA
    $same2 = Call 'PUT' 'UserRight/SaveRights' (SaveBody 1 37 $null @((Right 5 0), (Right 8 0), (Right 9 2))) $tokA
    $after = SqlValue 'SELECT CAST(COUNT(*) AS varchar(10)) + ''/'' + CAST(ISNULL(SUM(AccessRight * FeatureId), 0) AS varchar(20)) + ''/'' + CAST(ISNULL(MAX(UpdatedAt), ''1900-01-01'') AS varchar(40)) FROM ParishAcutis.ModuleRight WHERE RoleId = 37'
    Check 'DB-1.1' 'The same save repeated is idempotent: 200 with 0 rights changed, the same rows, no new timestamp' ($same1.Status -eq 200 -and $same1.Json.resultData -eq 0 -and $same2.Status -eq 200 -and $same2.Json.resultData -eq 0 -and $before -eq $after) "changed=$($same2.Json.resultData) $before -> $after"
    $stateRole37 = SqlValue 'SELECT CAST(COUNT(*) AS varchar(10)) + ''/'' + CAST(ISNULL(SUM(AccessRight * FeatureId), 0) AS varchar(20)) FROM ParishAcutis.ModuleRight WHERE RoleId = 37'
    $bad1 = Call 'PUT' 'UserRight/SaveRights' (SaveBody 1 37 $null @((Right 5 2), (Right 2 1))) $tokA
    $bad2 = Call 'PUT' 'UserRight/SaveRights' (SaveBody 1 37 $null @((Right 5 2), (Right 99999 1))) $tokA
    $bad3 = Call 'PUT' 'UserRight/SaveRights' (SaveBody 1 37 $null @((Right 8 1), (Right 6 1))) $tokA
    $messages.Add($bad1.Json.statusMessage)
    Check 'DB-1.2' 'A failing row rolls everything back: a header (feature 2 or 6) or an unknown feature among valid rights answers 422 "One Or More Features Are Not Valid For This Portal." and NOT ONE row of the save is written' ($bad1.Status -eq 422 -and $bad2.Status -eq 422 -and $bad3.Status -eq 422 -and $bad1.Json.statusMessage -eq 'One Or More Features Are Not Valid For This Portal.' -and (SqlValue 'SELECT CAST(COUNT(*) AS varchar(10)) + ''/'' + CAST(ISNULL(SUM(AccessRight * FeatureId), 0) AS varchar(20)) FROM ParishAcutis.ModuleRight WHERE RoleId = 37') -eq $stateRole37) "$($bad1.Status) $($bad2.Status) $($bad3.Status)"
    $w1 = Call 'PUT' 'UserRight/SaveRights' (SaveBody 1 4 $null @((Right 5 1))) $tokA
    $w2 = Call 'PUT' 'UserRight/SaveRights' (SaveBody 2 36 $dioA @((Right 9 1))) $tokA
    $w3 = Call 'PUT' 'UserRight/SaveRights' (SaveBody 2 15 $dioA @((Right 9 1))) $tokA
    $w4 = Call 'PUT' 'UserRight/SaveRights' (SaveBody 2 $alphaRole $dioB @((Right 9 1))) $tokA
    $w5 = Call 'PUT' 'UserRight/SaveRights' (SaveBody 2 7 2147483000 @((Right 9 1))) $tokA
    $w6 = Call 'PUT' 'UserRight/SaveRights' (SaveBody 1 99999 $null @((Right 5 1))) $tokA
    foreach ($w in @($w1, $w2, $w3, $w4, $w5)) { $messages.Add($w.Json.statusMessage) }
    Check 'DB-1.3' 'A role of the wrong portal is refused with 422 "The Selected Role Does Not Belong To This Portal." (a diocese role on the Acutis portal, an Acutis role or a ministry role on the Diocese portal, a diocese-added role of another diocese, an unknown role) and a missing diocese with 422 "The Selected Diocese Is Not Valid."' ($w1.Status -eq 422 -and $w2.Status -eq 422 -and $w3.Status -eq 422 -and $w4.Status -eq 422 -and $w6.Status -eq 422 -and $w1.Json.statusMessage -eq 'The Selected Role Does Not Belong To This Portal.' -and $w5.Status -eq 422 -and $w5.Json.statusMessage -eq 'The Selected Diocese Is Not Valid.') "$($w1.Status) $($w2.Status) $($w3.Status) $($w4.Status) diocese=$($w5.Status) unknownRole=$($w6.Status)"
    $g1 = Call 'GET' 'UserRight/GetRights?portalId=1&roleId=4' $null $tokA
    $g2 = Call 'GET' "UserRight/GetRights?portalId=2&roleId=36&dioceseId=$dioA" $null $tokA
    $g3 = Call 'GET' 'UserRight/GetRights?portalId=2&roleId=7&dioceseId=2147483000' $null $tokA
    Check 'DB-1.4' 'GetRights refuses the same mismatches with 422 and returns no tree' ($g1.Status -eq 422 -and $g2.Status -eq 422 -and $g3.Status -eq 422 -and $null -eq $g1.Json.resultData) "$($g1.Status) $($g2.Status) $($g3.Status)"

    # ===================== Diocese portal (API-4) =====================
    $ta = Call 'GET' "UserRight/GetRights?portalId=2&roleId=7&dioceseId=$dioA" $null $tokA
    $fa = @($ta.Json.resultData.features)
    $defaultStaff = [int](SqlValue "SELECT COUNT(*) FROM Diocese.ModuleRight WHERE DioceseId = $dioA AND RoleId = 7 AND AccessRight = 1")
    Check 'API-4.1' 'GetRights of the Diocese portal returns the whole Diocese menu with the access of role Staff in diocese Alpha (the default matrix: Read/Write on every page; groups and headers are not grantable)' ($ta.Status -eq 200 -and $fa.Count -eq $featureTotalDiocese -and @($fa | Where-Object { $_.accessRight -eq 1 }).Count -eq $defaultStaff -and @($fa | Where-Object { $_.canGrant -and $_.accessRight -ne 1 }).Count -eq 0 -and @($fa | Where-Object { -not $_.canGrant -and $_.accessRight -ne 0 }).Count -eq 0 -and $ta.Json.resultData.dioceseId -eq $dioA -and $ta.Json.resultData.dioceseName -eq 'E2E5 Diocese Alpha') "features=$($fa.Count) readWrite=$defaultStaff"
    $firstRole = Call 'GET' "UserRight/GetRights?portalId=2&roleId=$alphaRole&dioceseId=$dioA" $null $tokA
    Check 'API-4.2' 'A role with NO rights row yet (a new diocese-added role) shows the whole tree as Deny (the legacy inner join showed an empty grid and could not create the first rights)' ($firstRole.Status -eq 200 -and @($firstRole.Json.resultData.features | Where-Object { $_.accessRight -ne 0 }).Count -eq 0 -and $firstRole.Json.resultData.features.Count -eq $featureTotalDiocese) ''
    $tokStaffA = $null
    if (-not $env:E2E_SKIP_DIOCESE_API) {
        $connectionString = $env:E2E_CONNECTION_STRING
        if (-not $connectionString) {
            $auth = if ($env:SQLCMDUSER) { "User Id=$($env:SQLCMDUSER);Password=$($env:SQLCMDPASSWORD);" } else { 'Integrated Security=true;' }
            $connectionString = "Server=$($env:SQLCMDSERVER);Database=$($env:SQLCMDDBNAME);${auth}MultipleActiveResultSets=True;Encrypt=True;TrustServerCertificate=true;"
        }
        $env:ConnectionStrings__ConnString = $connectionString
        $env:ASPNETCORE_URLS = if ($viaGateway) { 'https://localhost:5083' } else { 'http://localhost:5083' }
        $env:ASPNETCORE_ENVIRONMENT = 'Development'
        $root = Split-Path -Parent (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot)))
        $dioceseProject = Join-Path $root 'Source\Backend\src\Services\Diocese\CatholicConnect.Diocese.API\CatholicConnect.Diocese.API.csproj'
        $dioceseApi = Start-Process -FilePath 'dotnet' -ArgumentList @('run', '--project', "`"$dioceseProject`"", '--no-launch-profile', '--no-build') -PassThru -WindowStyle Hidden
        Remove-Item Env:\ASPNETCORE_URLS -ErrorAction SilentlyContinue
        Remove-Item Env:\ASPNETCORE_ENVIRONMENT -ErrorAction SilentlyContinue
        Remove-Item Env:\ConnectionStrings__ConnString -ErrorAction SilentlyContinue
        $up = $false
        for ($i = 0; $i -lt 90 -and -not $up; $i++) { Start-Sleep -Seconds 1; try { $up = (Test-NetConnection -ComputerName localhost -Port 5083 -WarningAction SilentlyContinue).TcpTestSucceeded } catch { } }
        $signA = if ($up) { Call 'POST' 'Authentication/SignIn' @{ email = "e2e5-staff-a$suffix"; password = $tempPassword } $null $dioceseBase } else { $null }
        $tokStaffA = if ($signA) { $signA.Json.resultData.token } else { $null }
        $vic0 = if ($tokStaffA) { Call 'GET' 'Vicariate/GetVicariates' $null $tokStaffA $dioceseBase } else { $null }
        $sess0 = if ($tokStaffA) { Call 'GET' 'Authentication/GetSession' $null $tokStaffA $dioceseBase } else { $null }
        Check 'API-4.3' 'Control: the staff user of Alpha signs in to the Diocese API, sees Vicariate (feature 9) in the menu and GetVicariates answers 200' ($up -and $tokStaffA -and (MenuOf $sess0 9).accessRight -eq 1 -and $vic0.Status -eq 200) "up=$up vicariates=$($vic0.Status)"
    }
    $ds1 = Call 'PUT' 'UserRight/SaveRights' (SaveBody 2 7 $dioA @((Right 9 0))) $tokA
    $messages.Add($ds1.Json.statusMessage)
    $rowA = SqlValue "SELECT CAST(AccessRight AS varchar(3)) + ' upd ' + ISNULL(CAST(UpdatedBy AS varchar(10)), '-') FROM Diocese.ModuleRight WHERE DioceseId = $dioA AND RoleId = 7 AND FeatureId = 9"
    Check 'API-4.4' 'SaveRights for the Diocese portal updates the row of THAT diocese (Vicariate -> Deny), changed = 1, updater stamped from the token' ($ds1.Status -eq 200 -and $ds1.Json.resultData -eq 1 -and $rowA -eq "0 upd $idA") "row=$rowA"
    if ($tokStaffA) {
        $vic1 = Call 'GET' 'Vicariate/GetVicariates' $null $tokStaffA $dioceseBase
        $sess1 = Call 'GET' 'Authentication/GetSession' $null $tokStaffA $dioceseBase
        Check 'API-4.5' 'At once, with the SAME Diocese token: GetVicariates answers 403 and Vicariate is gone from the menu' ($vic1.Status -eq 403 -and $null -eq (MenuOf $sess1 9)) "vicariates=$($vic1.Status)"
        $ds2 = Call 'PUT' 'UserRight/SaveRights' (SaveBody 2 7 $dioA @((Right 9 2))) $tokA
        $vic2 = Call 'GET' 'Vicariate/GetVicariates' $null $tokStaffA $dioceseBase
        $vicDel = Call 'DELETE' 'Vicariate/DeleteVicariate?id=2147483000' $null $tokStaffA $dioceseBase
        $sess2 = Call 'GET' 'Authentication/GetSession' $null $tokStaffA $dioceseBase
        Check 'API-4.6' 'Granted Read Only: the same token reads (200), a write is refused (403), the menu shows Vicariate with access 2' ($ds2.Status -eq 200 -and $vic2.Status -eq 200 -and $vicDel.Status -eq 403 -and (MenuOf $sess2 9).accessRight -eq 2) "get=$($vic2.Status) delete=$($vicDel.Status)"
    }
    $ds3 = Call 'PUT' 'UserRight/SaveRights' (SaveBody 2 7 $dioA @((Right 9 1))) $tokA
    $betaNow = SqlValue "SELECT CAST(COUNT(*) AS varchar(10)) + '/' + CAST(ISNULL(SUM(CAST(AccessRight AS int) * FeatureId * RoleId), 0) AS varchar(20)) FROM Diocese.ModuleRight WHERE DioceseId = $dioB"
    Check 'API-4.7' 'The rights of Alpha never touch another diocese: Beta has exactly the rows it had (count and checksum)' ($ds3.Status -eq 200 -and $betaNow -eq $dioceseRightsBeta0) "$dioceseRightsBeta0 -> $betaNow"
    $firstSave = Call 'PUT' 'UserRight/SaveRights' (SaveBody 2 $alphaRole $dioA @((Right 9 1), (Right 8 2), (Right 36 0), (Right 4 0)) ) $tokA
    $firstSaveHeader = Call 'PUT' 'UserRight/SaveRights' (SaveBody 2 $alphaRole $dioA @((Right 9 1), (Right 8 2), (Right 36 0))) $tokA
    $roleRows = Column "SELECT CAST(DioceseId AS varchar(10)) + '/' + CAST(FeatureId AS varchar(5)) + '=' + CAST(AccessRight AS varchar(3)) FROM Diocese.ModuleRight WHERE RoleId = $alphaRole ORDER BY FeatureId"
    Check 'API-4.8' 'The FIRST rights of a new role are created WITH the diocese id (the legacy wrote no diocese: 302 orphan rows): a group (feature 4) in the list is refused with 422; without it the rows 8=Read Only and 9=Read/Write are written for Alpha; Deny entries write no row' ($firstSave.Status -eq 422 -and $firstSaveHeader.Status -eq 200 -and $firstSaveHeader.Json.resultData -eq 2 -and ($roleRows -join ';') -eq "$dioA/8=2;$dioA/9=1") ($roleRows -join ';')
    $orphans = [int](SqlValue 'SELECT COUNT(*) FROM Diocese.ModuleRight AS mr WHERE NOT EXISTS (SELECT 1 FROM dbo.Diocese AS d WHERE d.Id = mr.DioceseId) OR mr.DioceseId IS NULL OR mr.DioceseId = 0')
    $newRows = [int](SqlValue 'SELECT COUNT(*) FROM Diocese.ModuleRight') - $allDioceseRows0
    Check 'API-4.9' 'No orphan right exists anywhere (no row without a valid diocese), and the whole run added exactly the 2 rows of the new role to Diocese.ModuleRight' ($orphans -eq 0 -and $newRows -eq 2) "orphans=$orphans newRows=$newRows"
    $roleSame = Call 'PUT' 'UserRight/SaveRights' (SaveBody 2 $alphaRole $dioA @((Right 9 1), (Right 8 2))) $tokA
    Check 'API-4.10' 'The same Diocese save again is idempotent: 200 with 0 changed' ($roleSame.Status -eq 200 -and $roleSame.Json.resultData -eq 0) "changed=$($roleSame.Json.resultData)"
    $roleUpd = Call 'PUT' 'UserRight/SaveRights' (SaveBody 2 $alphaRole $dioA @((Right 9 0), (Right 8 1), (Right 10 2))) $tokA
    $roleRows2 = Column "SELECT CAST(FeatureId AS varchar(5)) + '=' + CAST(AccessRight AS varchar(3)) FROM Diocese.ModuleRight WHERE RoleId = $alphaRole ORDER BY FeatureId"
    Check 'API-4.11' 'A mixed save updates, inserts and denies in one call: 9 -> Deny (row kept), 8 -> Read/Write, 10 -> Read Only (new row); changed = 3' ($roleUpd.Status -eq 200 -and $roleUpd.Json.resultData -eq 3 -and ($roleRows2 -join ';') -eq '8=1;9=0;10=2') ($roleRows2 -join ';')

    # ===================== Own lock-out and the Acutis Admin floor (API-5) =====================
    $rwBefore = SqlValue 'SELECT CAST(AccessRight AS varchar(3)) FROM ParishAcutis.ModuleRight WHERE RoleId = 38 AND FeatureId = 7'
    $o1 = Call 'PUT' 'UserRight/SaveRights' (SaveBody 1 38 $null @((Right 7 2))) $tokRW
    $o2 = Call 'PUT' 'UserRight/SaveRights' (SaveBody 1 38 $null @((Right 7 0), (Right 5 1))) $tokRW
    $messages.Add($o1.Json.statusMessage)
    Check 'API-5.1' 'A user cannot remove his OWN User Rights access: lowering his role to Read Only or Deny answers 409 "You Cannot Remove Your Own Access To User Rights." and nothing (not even the other right of the save) is written' ($o1.Status -eq 409 -and $o2.Status -eq 409 -and $o1.Json.statusMessage -eq 'You Cannot Remove Your Own Access To User Rights.' -and (SqlValue 'SELECT CAST(AccessRight AS varchar(3)) FROM ParishAcutis.ModuleRight WHERE RoleId = 38 AND FeatureId = 7') -eq $rwBefore -and $null -eq (SqlValue 'SELECT AccessRight FROM ParishAcutis.ModuleRight WHERE RoleId = 38 AND FeatureId = 5')) "$($o1.Status) $($o2.Status) kept=$rwBefore"
    $o3 = Call 'PUT' 'UserRight/SaveRights' (SaveBody 1 38 $null @((Right 7 1), (Right 5 2))) $tokRW
    Check 'API-5.2' 'Keeping Read/Write on User Rights while changing other rights of his own role is allowed (200)' ($o3.Status -eq 200 -and (SqlValue 'SELECT CAST(AccessRight AS varchar(3)) FROM ParishAcutis.ModuleRight WHERE RoleId = 38 AND FeatureId = 5') -eq '2') "status=$($o3.Status)"
    $o4 = Call 'PUT' 'UserRight/SaveRights' (SaveBody 1 37 $null @((Right 7 2))) $tokRW
    $o4b = Call 'PUT' 'UserRight/SaveRights' (SaveBody 1 37 $null @((Right 7 1))) $tokRW
    Check 'API-5.3' 'The rule is about his OWN role only: a Read/Write user may change User Rights of another role (Member Service) in both directions (200)' ($o4.Status -eq 200 -and $o4b.Status -eq 200) "$($o4.Status) $($o4b.Status)"
    $f1 = Call 'PUT' 'UserRight/SaveRights' (SaveBody 1 36 $null @((Right 7 2))) $tokRW
    $f2 = Call 'PUT' 'UserRight/SaveRights' (SaveBody 1 36 $null @((Right 7 0), (Right 5 1))) $tokRW
    $f3 = Call 'PUT' 'UserRight/SaveRights' (SaveBody 1 36 $null @((Right 7 2))) $tokA
    $messages.Add($f1.Json.statusMessage)
    $adminRows1 = SqlValue "SELECT CAST(COUNT(*) AS varchar(10)) + '/' + CAST(ISNULL(SUM(AccessRight * FeatureId), 0) AS varchar(20)) FROM ParishAcutis.ModuleRight WHERE RoleId = 36"
    Check 'API-5.4' 'The Acutis Admin role (36) can never be lowered below Read/Write on User Rights (409 "The Acutis Admin Role Must Keep Read/Write Access To User Rights." for any other user; the administrator lowering his own role gets the own-access 409); the rights of role 36 are unchanged' ($f1.Status -eq 409 -and $f2.Status -eq 409 -and $f1.Json.statusMessage -eq 'The Acutis Admin Role Must Keep Read/Write Access To User Rights.' -and $f3.Status -eq 409 -and $f3.Json.statusMessage -eq 'You Cannot Remove Your Own Access To User Rights.' -and $adminRows1 -eq $adminRows0) "$($f1.Status) $($f2.Status) $($f3.Status) role36=$adminRows1"
    $f4 = Call 'PUT' 'UserRight/SaveRights' (SaveBody 1 36 $null @((Right 7 1), (Right 9 1))) $tokA
    Check 'API-5.5' 'Saving role 36 with User Rights kept at Read/Write is allowed (200, 0 changed)' ($f4.Status -eq 200 -and $f4.Json.resultData -eq 0) "status=$($f4.Status) changed=$($f4.Json.resultData)"

    # ===================== Validation (API-6) =====================
    $v = @(
        (Call 'PUT' 'UserRight/SaveRights' (SaveBody 3 37 $null @((Right 5 1))) $tokA),
        (Call 'PUT' 'UserRight/SaveRights' (SaveBody 1 0 $null @((Right 5 1))) $tokA),
        (Call 'PUT' 'UserRight/SaveRights' (SaveBody 2 7 $null @((Right 5 1))) $tokA),
        (Call 'PUT' 'UserRight/SaveRights' @{ portalId = 1; roleId = 37; rights = @() } $tokA),
        (Call 'PUT' 'UserRight/SaveRights' (SaveBody 1 37 $null @((Right 5 3))) $tokA),
        (Call 'PUT' 'UserRight/SaveRights' (SaveBody 1 37 $null @((Right 0 1))) $tokA),
        (Call 'PUT' 'UserRight/SaveRights' (SaveBody 1 37 $null @((Right 5 1), (Right 5 2))) $tokA),
        (Call 'PUT' 'UserRight/SaveRights' (SaveBody 1 37 $null @(1..201 | ForEach-Object { Right $_ 1 })) $tokA),
        (Call 'GET' 'UserRight/GetRights?portalId=1' $null $tokA),
        (Call 'GET' 'UserRight/GetRightRoles?portalId=7' $null $tokA)
    )
    $vm = @($v | ForEach-Object { $_.Json.errors[0].message })
    foreach ($x in $v) { foreach ($e in @($x.Json.errors)) { $messages.Add($e.message) } }
    Check 'API-6.1' 'Invalid requests answer 400 with the catalog message of the rule: portal 3, role 0, diocese missing for the Diocese portal, no rights, access right 3, feature 0, a feature twice, 201 rights, GetRights without a role, an unknown portal' (@($v | Where-Object { $_.Status -ne 400 }).Count -eq 0 -and $vm[0] -eq 'Portal Must Be Acutis Or Diocese.' -and $vm[1] -eq 'Role Is Required.' -and $vm[2] -eq 'Diocese Is Required For The Diocese Portal.' -and $vm[3] -eq 'At Least One Right Is Required.' -and $vm[4] -eq 'Access Right Must Be Deny, Read Only Or Read/Write.' -and $vm[5] -eq 'Feature Is Required.' -and $vm[6] -eq 'A Feature Can Appear Only Once.' -and $vm[7] -eq 'A Save Can Carry At Most 200 Rights.' -and $vm[8] -eq 'Role Is Required.' -and $vm[9] -eq 'Portal Must Be Acutis Or Diocese.') (($v | ForEach-Object { $_.Status }) -join ' ')
    $sqlI = Call 'GET' "UserRight/GetRightDioceses?search=$([uri]::EscapeDataString("'; DROP TABLE dbo.Diocese; --"))" $null $tokA
    Check 'API-6.2' 'An injection-looking search text is just text: 200, no row, the Diocese table is still there' ($sqlI.Status -eq 200 -and $sqlI.Json.resultData.totalCount -eq 0 -and [int](SqlValue 'SELECT COUNT(*) FROM dbo.Diocese') -gt 0) "status=$($sqlI.Status)"

    # ===================== Change password must differ (API-7) =====================
    $c1 = Call 'POST' 'Authentication/ChangePassword' @{ currentPassword = $tempPassword; newPassword = $tempPassword; confirmPassword = $tempPassword } $tokRW
    $stillOld = Call 'POST' 'Authentication/SignIn' @{ email = "e2e-readwrite$suffix"; password = $tempPassword }
    $messages.Add($c1.Json.statusMessage)
    Check 'API-7.1' 'A new password equal to the current one is refused: 422 "The New Password Must Be Different From The Current Password." and the old password still signs in' ($c1.Status -eq 422 -and $c1.Json.statusMessage -eq 'The New Password Must Be Different From The Current Password.' -and $stillOld.Status -eq 200) "status=$($c1.Status)"
    $c2 = Call 'POST' 'Authentication/ChangePassword' @{ currentPassword = $tempPassword; newPassword = $newPassword; confirmPassword = $newPassword } $tokRW
    $nowNew = Call 'POST' 'Authentication/SignIn' @{ email = "e2e-readwrite$suffix"; password = $newPassword }
    $nowOld = Call 'POST' 'Authentication/SignIn' @{ email = "e2e-readwrite$suffix"; password = $tempPassword }
    Check 'API-7.2' 'A different new password is accepted (200), the new one signs in and the old one no longer does' ($c2.Status -eq 200 -and $nowNew.Status -eq 200 -and $nowOld.Status -eq 401) "change=$($c2.Status) new=$($nowNew.Status) old=$($nowOld.Status)"
    $c3 = Call 'POST' 'Authentication/ChangePassword' @{ currentPassword = $newPassword; newPassword = $newPassword; confirmPassword = $newPassword } $tokRW
    $c4 = Call 'POST' 'Authentication/ChangePassword' @{ currentPassword = 'Wrong#Passw0rd'; newPassword = 'Wrong#Passw0rd'; confirmPassword = 'Wrong#Passw0rd' } $tokRW
    Check 'API-7.3' 'Again refused when it equals the current one (422); a wrong current password is reported first (422 "The Current Password Is Incorrect.")' ($c3.Status -eq 422 -and $c3.Json.statusMessage -eq 'The New Password Must Be Different From The Current Password.' -and $c4.Status -eq 422 -and $c4.Json.statusMessage -eq 'The Current Password Is Incorrect.') "$($c3.Status) $($c4.Status)"

    # ===================== Answers (API-8) =====================
    $bad = @($messages | Where-Object { $_ } | Sort-Object -Unique | Where-Object { -not (IsTitleCase $_) })
    Check 'API-8.1' 'Every message collected in this run is Title Case and ends with a period' ($bad.Count -eq 0 -and $messages.Count -gt 10) "messages=$($messages.Count) notTitleCase=$($bad -join ' | ')"
    $text = $allRaw.ToString()
    Check 'API-8.2' 'No password, password hash or stack trace appears in any answer of this run (the typed passwords, "passwordHash", a v1 hash)' ($text -notmatch 'v1\.600000' -and $text -notmatch '"passwordHash"' -and $text -notmatch [regex]::Escape($tempPassword) -and $text -notmatch [regex]::Escape($strongPassword) -and $text -notmatch [regex]::Escape($newPassword) -and $text -notmatch 'System\.' -and $text -notmatch 'at CatholicConnect') ''

    # ===================== Database: no dynamic SQL, plan on 100,000 rows (DB-2) =====================
    $scriptDir = Join-Path (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot)))) 'Source\Database\2.Script'
    $script = Join-Path $scriptDir '036_ParishAcutis_UserRight.sql'
    if (Test-Path $script) {
        $code = (Get-Content $script) | Where-Object { $_ -notmatch '^\s*--' }
        $dyn = @($code | Select-String -Pattern 'sp_executesql|EXEC\s*\(|EXECUTE\s*\(|EXEC\s+@|EXECUTE\s+@')
        Check 'DB-2.1' 'The procedure has no dynamic SQL (no sp_executesql, no EXEC of a built string), no SELECT *, no cursor, no WHILE loop and no NOLOCK' ($dyn.Count -eq 0 -and @($code | Select-String -Pattern 'SELECT\s+\*').Count -eq 0 -and @($code | Select-String -Pattern 'CURSOR|NOLOCK|\bWHILE\b').Count -eq 0) "script=$([IO.Path]::GetFileName($script))"
    }
    else { Check 'DB-2.1' 'The procedure has no dynamic SQL' $false "script not found: $script" }

    $rowsBeforeSeed = [int](SqlValue 'SELECT COUNT(*) FROM Diocese.ModuleRight')
    $seed = @'
SET NOCOUNT ON;
DECLARE @d0 int = (SELECT COUNT(*) FROM dbo.Diocese), @r0 int = (SELECT COUNT(*) FROM Diocese.ModuleRight);
BEGIN TRANSACTION;
;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b CROSS JOIN sys.all_objects c)
INSERT INTO dbo.Diocese (Code, Name, StartedOn, EstablishedOn, Mobile, AddressLine1, City, Email, IsClosed)
SELECT N'SEED5/' + CAST(i AS nvarchar(10)), N'Seed Diocese ' + CAST(i AS nvarchar(10)), DATEADD(DAY, i % 20000, '1900-01-01'), DATEADD(DAY, (i * 7) % 20000, '1900-01-01'), N'(555) 000-0000', N'1 Seed Street', N'Seedville', N'seed5@seed.local', CASE WHEN i % 10 = 0 THEN 1 ELSE 0 END FROM n;
-- 100,000 rights of other dioceses and roles: the first 2,500 seed dioceses x 10 roles x 4 pages
INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight)
SELECT TOP (100000) d.Id, r.RoleId, f.Id, CASE WHEN (d.Id + f.Id) % 3 = 0 THEN 2 ELSE 1 END
FROM (SELECT TOP (2500) Id FROM dbo.Diocese WHERE Code LIKE N'SEED5/%' ORDER BY Id) AS d
CROSS JOIN (VALUES (1), (4), (5), (6), (7), (8), (9), (10), (11), (12)) AS r (RoleId)
CROSS JOIN (SELECT TOP (4) Id FROM Diocese.ModuleFeature WHERE RoutePath IS NOT NULL ORDER BY Id) AS f;
DECLARE @sd int = (SELECT Id FROM dbo.Diocese WHERE Code = N'SEED5/1200');
UPDATE STATISTICS dbo.Diocese; UPDATE STATISTICS Diocese.ModuleRight;
CREATE TABLE #t (Label nvarchar(50), Ms int);
DECLARE @s0 datetime2, @save ParishAcutis.UserRightType;
INSERT @save (FeatureId, AccessRight) SELECT TOP (30) Id, 1 FROM Diocese.ModuleFeature WHERE RoutePath IS NOT NULL ORDER BY Id;
EXEC ParishAcutis.usp_UserRight_Manage @ActionId = 4, @PageNumber = 1, @PageSize = 5; -- warm-up: compiles the procedure
EXEC ParishAcutis.usp_UserRight_Manage @ActionId = 2, @PortalId = 2, @RoleId = 7, @DioceseId = @sd;
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_UserRight_Manage @ActionId = 2, @PortalId = 2, @RoleId = 7, @DioceseId = @sd; INSERT #t VALUES (N'tree diocese portal', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_UserRight_Manage @ActionId = 2, @PortalId = 2, @RoleId = 4, @DioceseId = @sd; INSERT #t VALUES (N'tree diocese portal role 4', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_UserRight_Manage @ActionId = 2, @PortalId = 1, @RoleId = 37; INSERT #t VALUES (N'tree acutis portal', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_UserRight_Manage @ActionId = 1, @PortalId = 1; INSERT #t VALUES (N'roles acutis', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_UserRight_Manage @ActionId = 1, @PortalId = 2, @DioceseId = @sd; INSERT #t VALUES (N'roles diocese portal', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_UserRight_Manage @ActionId = 3, @PortalId = 2, @RoleId = 7, @DioceseId = @sd, @Rights = @save, @UpdatedBy = 1, @CreatedBy = 1; INSERT #t VALUES (N'save 30 rights (insert)', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_UserRight_Manage @ActionId = 3, @PortalId = 2, @RoleId = 7, @DioceseId = @sd, @Rights = @save, @UpdatedBy = 1, @CreatedBy = 1; INSERT #t VALUES (N'save 30 rights (again, no change)', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
UPDATE @save SET AccessRight = 2;
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_UserRight_Manage @ActionId = 3, @PortalId = 2, @RoleId = 7, @DioceseId = @sd, @Rights = @save, @UpdatedBy = 1, @CreatedBy = 1; INSERT #t VALUES (N'save 30 rights (update)', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_UserRight_Manage @ActionId = 4, @PageNumber = 1, @PageSize = 20; INSERT #t VALUES (N'dioceses page 1', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_UserRight_Manage @ActionId = 4, @PageNumber = 5000, @PageSize = 20; INSERT #t VALUES (N'dioceses deep page', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_UserRight_Manage @ActionId = 4, @PageNumber = 1, @PageSize = 20, @Search = N'Seed Diocese 77'; INSERT #t VALUES (N'dioceses search prefix', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_UserRight_Manage @ActionId = 4, @PageNumber = 1, @PageSize = 20, @Search = N'Zzz'; INSERT #t VALUES (N'dioceses search no hit', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SELECT N'TIMING ' + Label + N' ' + CAST(Ms AS nvarchar(10)) FROM #t;
ROLLBACK TRANSACTION;
SELECT N'ROWS ' + CAST((SELECT COUNT(*) FROM dbo.Diocese) - @d0 AS nvarchar(10)) + N' ' + CAST((SELECT COUNT(*) FROM Diocese.ModuleRight) - @r0 AS nvarchar(10));
'@
    $seedFile = Join-Path ([IO.Path]::GetTempPath()) ('e2e-phase5-plan-' + [Guid]::NewGuid().ToString('N') + '.sql')
    Set-Content -Path $seedFile -Value $seed -Encoding UTF8
    try { $planOut = & sqlcmd -C -I -b -h -1 -W -i $seedFile } finally { Remove-Item $seedFile -Force -ErrorAction SilentlyContinue }
    $timings = @($planOut | Where-Object { $_ -like 'TIMING *' } | ForEach-Object { $p = $_.Substring(7); $i = $p.LastIndexOf(' '); [pscustomobject]@{ Label = $p.Substring(0, $i); Ms = [int]$p.Substring($i + 1) } })
    $rowsLine = @($planOut | Where-Object { $_ -like 'ROWS *' })[0]
    Check 'DB-2.2' 'Every call answers within 400 ms with 100,000 dioceses and 100,000 Diocese rights of other dioceses and roles in the tables (the trees of both portals, the role lists, saves of 30 rights as insert, no-change and update, the diocese page, a deep page and prefix searches), and the seeded rows are rolled back (row counts back to the start)' ($timings.Count -eq 12 -and @($timings | Where-Object { $_.Ms -gt 400 }).Count -eq 0 -and $rowsLine -eq 'ROWS 0 0') ((($timings | ForEach-Object { "$($_.Label)=$($_.Ms)ms" }) -join '; ') + " | $rowsLine")
    Check 'DB-2.3' 'The rolled-back seed left nothing behind (no "Seed" diocese or right)' ([int](SqlValue "SELECT COUNT(*) FROM dbo.Diocese WHERE Code LIKE N'SEED5/%'") -eq 0 -and [int](SqlValue 'SELECT COUNT(*) FROM Diocese.ModuleRight') -eq $rowsBeforeSeed) ''
}
finally {
    if ($null -ne $dioceseApi) {
        foreach ($listener in @(Get-NetTCPConnection -LocalPort 5083 -State Listen -ErrorAction SilentlyContinue)) { Stop-Process -Id $listener.OwningProcess -Force -ErrorAction SilentlyContinue }
        Stop-Process -Id $dioceseApi.Id -Force -ErrorAction SilentlyContinue
    }
    try { Cleanup; RestoreAcutisRights } catch { Write-Output "cleanup failed: $($_.Exception.Message)" }
}

$failed = @($results | Where-Object { -not $_.Ok }).Count
Write-Output ''
Write-Output ('{0} cases, {1} passed, {2} failed' -f $results.Count, ($results.Count - $failed), $failed)
exit $failed
