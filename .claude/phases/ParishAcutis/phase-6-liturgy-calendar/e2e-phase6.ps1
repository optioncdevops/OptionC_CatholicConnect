# End-to-end checks of phase 6 (the Liturgy Calendar of the Acutis portal: the LiturgyReading controller of ParishAcutis) against a RUNNING ParishAcutis API and a database.
# Case list: .claude/phases/ParishAcutis/phase-6-liturgy-calendar/TEST.md.
#
# Prerequisites: the ParishAcutis API is running (direct: dotnet run --project Source/Backend/src/Services/ParishAcutis/CatholicConnect.ParishAcutis.API --launch-profile http --no-build;
# behind the gateway: the same project with --launch-profile https plus the gateway, then ACUTIS_API_BASE=http://localhost:5080/parish-acutis/api/v1),
# scripts 019 to 036 and 040 and 041 are applied. No account or password of the system is needed: the script creates its own temporary fictional accounts (e-mail ending
# @e2e.catholicconnect.local, a random password made in the script, the PBKDF2 hash made like NewHash in e2e-phase0.ps1) and its own temporary readings (title starting with "E2E6",
# dates in 1901 and 2095 to 2099), and removes everything it created in the finally block. Secrets are never written in this file: the database comes from the environment of the shell
# that runs it.
#   $env:SQLCMDSERVER, $env:SQLCMDDBNAME, and for a SQL login $env:SQLCMDUSER, $env:SQLCMDPASSWORD (without them sqlcmd uses the Windows account)
# Optional: $env:ACUTIS_API_BASE (default http://localhost:5081/api/v1).
#
# What it touches besides its own rows, and puts back in the finally block: the rights rows of roles 37 to 40 of the Acutis portal (a snapshot is taken first; the rights of role 38
# (Read/Write) and role 39 (Read Only) on the Liturgy Calendar (feature 9) that the access cases need are added for the run, marked CreatedBy = -99999). The last block (DB-1) inserts
# 100,000 readings inside a transaction, times every call of the procedure and rolls the transaction back.
# The answers to the deliberately malformed bodies (API-3.11, API-3.13) are not collected for the leak check API-7.2: the framework (CatholicConnect.Core) puts the .NET type name of a body
# that does not parse into its 400 answer (defect of shared code, reported in the phase 6 TEST.md section 5).
# The script text is plain ASCII on purpose (Windows PowerShell 5.1 reads a file without a byte order mark as ANSI): every non-ASCII test character is built from its code point.
# Result: one line per case (PASS / FAIL) and a count; the exit code is the number of failures.

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$base = if ($env:ACUTIS_API_BASE) { $env:ACUTIS_API_BASE } else { 'http://localhost:5081/api/v1' }
$results = New-Object System.Collections.Generic.List[object]
$allRaw = New-Object System.Text.StringBuilder
$http = New-Object System.Net.Http.HttpClient
$http.Timeout = [TimeSpan]::FromSeconds(90)

# One call. The body is sent as UTF-8 bytes so that every character survives; the answer is read as UTF-8.
function Call([string]$Method, [string]$Path, $Body = $null, [string]$Token = $null, [string]$RawBody = $null, [bool]$Collect = $true) {
    $req = New-Object System.Net.Http.HttpRequestMessage((New-Object System.Net.Http.HttpMethod($Method)), "$base/$Path")
    if ($Token) { $req.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $Token) }
    $json = if ($RawBody) { $RawBody } elseif ($null -ne $Body) { ($Body | ConvertTo-Json -Compress -Depth 8) } else { $null }
    if ($null -ne $json) { $req.Content = New-Object System.Net.Http.StringContent($json, [Text.Encoding]::UTF8, 'application/json') }
    $resp = $http.SendAsync($req).GetAwaiter().GetResult()
    $raw = $resp.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $parsed = $null
    try { $parsed = $raw | ConvertFrom-Json } catch { }
    if ($Collect) { [void]$allRaw.AppendLine($raw) }
    return @{ Status = [int]$resp.StatusCode; Raw = $raw; Json = $parsed }
}

# Several calls started at the same moment (a concurrent double submit). Returns the answers in the order of the requests.
function CallParallel([string]$Method, [string]$Path, $Bodies, [string]$Token) {
    $tasks = New-Object System.Collections.Generic.List[object]
    foreach ($b in $Bodies) {
        $req = New-Object System.Net.Http.HttpRequestMessage((New-Object System.Net.Http.HttpMethod($Method)), "$base/$Path")
        $req.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $Token)
        $req.Content = New-Object System.Net.Http.StringContent(($b | ConvertTo-Json -Compress -Depth 8), [Text.Encoding]::UTF8, 'application/json')
        $tasks.Add($http.SendAsync($req))
    }
    [void][Threading.Tasks.Task]::WaitAll($tasks.ToArray())
    $out = @()
    foreach ($t in $tasks) {
        $raw = $t.Result.Content.ReadAsStringAsync().GetAwaiter().GetResult()
        $parsed = $null
        try { $parsed = $raw | ConvertFrom-Json } catch { }
        [void]$allRaw.AppendLine($raw)
        $out += , @{ Status = [int]$t.Result.StatusCode; Raw = $raw; Json = $parsed }
    }
    return $out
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

# The hex of the UTF-16 text as SQL Server stores it, to compare the stored value with the sent one character for character.
function HexOf([string]$Text) { return ([BitConverter]::ToString([Text.Encoding]::Unicode.GetBytes($Text))).Replace('-', '') }
function Reading([string]$Date, [string]$Title) {
    return @{ liturgyDate = $Date; liturgyTitle = $Title; firstReading = 'A reading from the Book of Isaiah.'; alleluia = 'Alleluia, alleluia.'; gospel = 'A reading from the holy Gospel according to Luke.' }
}
# A copy of a hashtable with some keys replaced (the + operator refuses a key that exists).
function With($Base, $Over) { $h = @{}; foreach ($k in $Base.Keys) { $h[$k] = $Base[$k] }; foreach ($k in $Over.Keys) { $h[$k] = $Over[$k] }; return $h }
function Items($Response) { return @($Response.Json.resultData.items) }
function Field($Response, [string]$Name) { return @($Response.Json.errors | Where-Object { $_.field -eq $Name }) }

$suffix = '@e2e.catholicconnect.local'
$tempPassword = 'E2e#Temp' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'a1'
$tempHash = NewHash $tempPassword
$messages = New-Object System.Collections.Generic.List[string]
$baseline = @()

function Cleanup() {
    Sql "DELETE FROM ParishAcutis.LiturgyReading WHERE LiturgyTitle LIKE N'E2E6%' OR CreatedBy IN (SELECT Id FROM dbo.UserDetails WHERE Email LIKE N'%$suffix') OR UpdatedBy IN (SELECT Id FROM dbo.UserDetails WHERE Email LIKE N'%$suffix');
         DELETE FROM dbo.UserRole WHERE UserId IN (SELECT Id FROM dbo.UserDetails WHERE Email LIKE N'%$suffix');
         DELETE FROM dbo.UserDetails WHERE Email LIKE N'%$suffix';" | Out-Null
}

function RestoreAcutisRights() {
    $ids = if ($baseline.Count -gt 0) { (($baseline | ForEach-Object { ($_ -split '\|')[0] }) -join ',') } else { '-1' }
    Sql "DELETE FROM ParishAcutis.ModuleRight WHERE RoleId IN (37, 38, 39, 40) AND Id NOT IN ($ids);" | Out-Null
    foreach ($line in $baseline) {
        $p = $line -split '\|'
        Sql "UPDATE ParishAcutis.ModuleRight SET AccessRight = $($p[2]) WHERE Id = $($p[0]) AND AccessRight <> $($p[2]);" | Out-Null
    }
}

try {
    Cleanup
    Sql 'DELETE FROM ParishAcutis.ModuleRight WHERE CreatedBy = -99999;' | Out-Null
    $baseline = @(Column "SELECT CAST(Id AS varchar(10)) + '|' + CAST(FeatureId AS varchar(10)) + '|' + CAST(AccessRight AS varchar(3)) FROM ParishAcutis.ModuleRight WHERE RoleId IN (37, 38, 39, 40) ORDER BY Id")
    $adminRows0 = SqlValue "SELECT CAST(COUNT(*) AS varchar(10)) + '/' + CAST(ISNULL(SUM(AccessRight * FeatureId), 0) AS varchar(20)) FROM ParishAcutis.ModuleRight WHERE RoleId = 36"
    $readingsBefore = [int](SqlValue 'SELECT COUNT(*) FROM ParishAcutis.LiturgyReading')
    # Rights for the access cases: role 38 Read/Write and role 39 Read Only on the Liturgy Calendar (feature 9); role 36 (seeded, Read/Write) and role 40 (none) complete the set.
    Sql "INSERT INTO ParishAcutis.ModuleRight (RoleId, FeatureId, AccessRight, CreatedBy) SELECT v.RoleId, 9, v.AccessRight, -99999 FROM (VALUES (38, 1), (39, 2)) AS v (RoleId, AccessRight) WHERE NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight m WHERE m.RoleId = v.RoleId AND m.FeatureId = 9);" | Out-Null
    Sql "INSERT INTO dbo.UserDetails (Email, PasswordHash, FirstName, LastName, PrimaryRoleId, HasAcutisPortalAccess) VALUES
         (N'e2e-admin$suffix', '$tempHash', N'Admin', N'A', 36, 1), (N'e2e-readwrite$suffix', '$tempHash', N'Read', N'Write', 38, 1),
         (N'e2e-readonly$suffix', '$tempHash', N'Read', N'Only', 39, 1), (N'e2e-noright$suffix', '$tempHash', N'No', N'Right', 40, 1);" | Out-Null

    function SignIn([string]$Email) { $s = Call 'POST' 'Authentication/SignIn' @{ email = $Email; password = $tempPassword }; return $s.Json.resultData.token }
    $tokA = SignIn "e2e-admin$suffix"
    $tokRW = SignIn "e2e-readwrite$suffix"
    $tokRO = SignIn "e2e-readonly$suffix"
    $tokNo = SignIn "e2e-noright$suffix"
    $idA = [int](SqlValue "SELECT Id FROM dbo.UserDetails WHERE Email = N'e2e-admin$suffix'")
    $idRW = [int](SqlValue "SELECT Id FROM dbo.UserDetails WHERE Email = N'e2e-readwrite$suffix'")
    Check 'SETUP' 'Four temporary accounts signed in (Acutis Admin, Read/Write and Read Only on the Liturgy Calendar, no right)' ($tokA -and $tokRW -and $tokRO -and $tokNo -and $idA -gt 0 -and $idRW -gt 0) ''

    # ===================== Access (API-5) =====================
    $anon = @(
        (Call 'GET' 'LiturgyReading/GetReadings'), (Call 'GET' 'LiturgyReading/GetCalendar?from=2095-03-01&to=2095-03-31'), (Call 'GET' 'LiturgyReading/GetReading?id=1'),
        (Call 'POST' 'LiturgyReading/SaveReading' (Reading '2095-03-01' 'E2E6 Anonymous')), (Call 'PUT' 'LiturgyReading/UpdateReading' (@{ id = 1 } + (Reading '2095-03-01' 'E2E6 Anonymous'))),
        (Call 'DELETE' 'LiturgyReading/DeleteReading?id=1'), (Call 'GET' 'LiturgyReading/GetReadings' $null 'not.a.token')
    )
    Check 'API-5.1' 'Anonymous calls (all six actions and a bad token) answer 401' (@($anon | Where-Object { $_.Status -ne 401 }).Count -eq 0) (($anon | ForEach-Object { $_.Status }) -join ' ')
    $no = @(
        (Call 'GET' 'LiturgyReading/GetReadings' $null $tokNo), (Call 'GET' 'LiturgyReading/GetCalendar?from=2095-03-01&to=2095-03-31' $null $tokNo), (Call 'GET' 'LiturgyReading/GetReading?id=1' $null $tokNo),
        (Call 'POST' 'LiturgyReading/SaveReading' (Reading '2095-03-01' 'E2E6 No Right') $tokNo), (Call 'PUT' 'LiturgyReading/UpdateReading' (@{ id = 1 } + (Reading '2095-03-01' 'E2E6 No Right')) $tokNo),
        (Call 'DELETE' 'LiturgyReading/DeleteReading?id=1' $null $tokNo)
    )
    Check 'API-5.2' 'A role WITHOUT the Liturgy Calendar right gets 403 on all six actions; nothing was written' (@($no | Where-Object { $_.Status -ne 403 }).Count -eq 0 -and [int](SqlValue "SELECT COUNT(*) FROM ParishAcutis.LiturgyReading WHERE LiturgyTitle LIKE N'E2E6%'") -eq 0) (($no | ForEach-Object { $_.Status }) -join ' ')
    $messages.Add($no[0].Json.statusMessage)
    Check 'API-5.3' 'The 403 body carries the standard permission message' ($no[0].Json.statusMessage -eq 'You Do Not Have Permission To Perform This Action.') $no[0].Json.statusMessage

    # A reading made by the administrator for the Read Only cases.
    $seedRO = Call 'POST' 'LiturgyReading/SaveReading' (Reading '2095-01-10' 'E2E6 Read Only Target') $tokA
    $seedRoId = [int]$seedRO.Json.resultData
    $ro = @((Call 'GET' 'LiturgyReading/GetReadings?search=E2E6' $null $tokRO), (Call 'GET' 'LiturgyReading/GetCalendar?from=2095-01-01&to=2095-01-31' $null $tokRO), (Call 'GET' "LiturgyReading/GetReading?id=$seedRoId" $null $tokRO))
    $roW = @((Call 'POST' 'LiturgyReading/SaveReading' (Reading '2095-01-11' 'E2E6 Read Only Write') $tokRO), (Call 'PUT' 'LiturgyReading/UpdateReading' (@{ id = $seedRoId } + (Reading '2095-01-10' 'E2E6 Read Only Changed')) $tokRO), (Call 'DELETE' "LiturgyReading/DeleteReading?id=$seedRoId" $null $tokRO))
    $stillThere = Call 'GET' "LiturgyReading/GetReading?id=$seedRoId" $null $tokA
    Check 'API-5.4' 'Read Only can read all three read actions (200) but SaveReading, UpdateReading and DeleteReading answer 403 and change nothing' (@($ro | Where-Object { $_.Status -ne 200 }).Count -eq 0 -and @($roW | Where-Object { $_.Status -ne 403 }).Count -eq 0 -and $stillThere.Json.resultData.liturgyTitle -eq 'E2E6 Read Only Target' -and [int](SqlValue "SELECT COUNT(*) FROM ParishAcutis.LiturgyReading WHERE LiturgyTitle = N'E2E6 Read Only Write' OR (LiturgyTitle LIKE N'E2E6%' AND IsDeleted = 1)") -eq 0) "read=$(($ro | ForEach-Object { $_.Status }) -join ' ') write=$(($roW | ForEach-Object { $_.Status }) -join ' ')"
    $rwCreate = Call 'POST' 'LiturgyReading/SaveReading' (Reading '2095-01-12' 'E2E6 Read Write Created') $tokRW
    Check 'API-5.5' 'Read/Write (role 38) and the Acutis Admin (role 36) can both add a reading (201)' ($rwCreate.Status -eq 201 -and $seedRO.Status -eq 201) "rw=$($rwCreate.Status) admin=$($seedRO.Status)"
    [void](Call 'DELETE' "LiturgyReading/DeleteReading?id=$seedRoId" $null $tokA)

    # ===================== Create, get, update, delete (API-1) =====================
    $full = @{
        liturgyDate = '2095-03-01'; liturgyTitle = 'E2E6 Sunday 1'; firstReading = 'Genesis 2:7-9; 3:1-7'; psalms = 'Psalm 51'; secondReading = 'Romans 5:12-19'
        alleluia = 'Alleluia, alleluia. One does not live on bread alone.'; gospel = 'Matthew 4:1-11'; dayOfSpecial = 'First Sunday of Lent'; notes = 'Rite of Election'
    }
    $c1 = Call 'POST' 'LiturgyReading/SaveReading' $full $tokA
    $id1 = [int]$c1.Json.resultData
    $messages.Add($c1.Json.statusMessage)
    Check 'API-1.1' 'Add a reading: 201 "Saved Successfully." with the new id' ($c1.Status -eq 201 -and $c1.Json.statusMessage -eq 'Saved Successfully.' -and $id1 -gt 0) "id=$id1"
    $g1 = Call 'GET' "LiturgyReading/GetReading?id=$id1" $null $tokRO
    $r1 = $g1.Json.resultData
    $messages.Add($g1.Json.statusMessage)
    Check 'API-1.2' 'Get by id returns all nine content columns equal to what was saved, the date as yyyy-MM-dd, and no audit column, deleted flag or user id' ($g1.Status -eq 200 -and $r1.liturgyId -eq $id1 -and $r1.liturgyDate -eq '2095-03-01' -and $r1.liturgyTitle -eq 'E2E6 Sunday 1' -and $r1.firstReading -eq $full.firstReading -and $r1.psalms -eq 'Psalm 51' -and $r1.secondReading -eq 'Romans 5:12-19' -and $r1.alleluia -eq $full.alleluia -and $r1.gospel -eq 'Matthew 4:1-11' -and $r1.dayOfSpecial -eq 'First Sunday of Lent' -and $r1.notes -eq 'Rite of Election' -and $g1.Raw -notmatch 'createdBy|updatedBy|createdAt|isDeleted|passwordHash') $g1.Raw.Substring(0, [Math]::Min(120, $g1.Raw.Length))
    $audit1 = SqlValue "SELECT CAST(CreatedBy AS varchar(10)) + '|' + CASE WHEN CreatedAt IS NULL THEN 'null' ELSE 'set' END + '|' + ISNULL(CAST(UpdatedBy AS varchar(10)), 'null') + '|' + ISNULL(CAST(UpdatedAt AS varchar(30)), 'null') + '|' + CAST(IsDeleted AS varchar(2)) FROM ParishAcutis.LiturgyReading WHERE LiturgyId = $id1"
    Check 'API-1.3' 'The creator is the signed-in user (from the token), CreatedAt is set, no updater yet, not deleted' ($audit1 -eq "$idA|set|null|null|0") $audit1
    $c1b = Call 'POST' 'LiturgyReading/SaveReading' (@{ createdBy = 99999; updatedBy = 99999; userId = 99999; isDeleted = $true } + (Reading '2095-03-02' 'E2E6 Spoofed Audit')) $tokRW
    $audit1b = SqlValue "SELECT CAST(CreatedBy AS varchar(10)) + '|' + CAST(IsDeleted AS varchar(2)) FROM ParishAcutis.LiturgyReading WHERE LiturgyId = $([int]$c1b.Json.resultData)"
    Check 'API-1.4' 'createdBy, updatedBy, userId and isDeleted sent in the body are ignored: the creator is the token user and the row is not deleted' ($c1b.Status -eq 201 -and $audit1b -eq "$idRW|0") $audit1b
    $upd = @{ id = $id1; liturgyDate = '2095-03-01'; liturgyTitle = 'E2E6 Sunday 1 Changed'; firstReading = 'Genesis changed'; psalms = $null; secondReading = 'Romans changed'; alleluia = 'Alleluia changed'; gospel = 'Matthew changed'; dayOfSpecial = $null; notes = 'Changed notes' }
    $u1 = Call 'PUT' 'LiturgyReading/UpdateReading' $upd $tokRW
    $messages.Add($u1.Json.statusMessage)
    $g1b = Call 'GET' "LiturgyReading/GetReading?id=$id1" $null $tokRW
    $r1b = $g1b.Json.resultData
    Check 'API-1.5' 'Update (keeping its own date): 200 "Updated Successfully."; the get shows every change and a cleared optional field comes back null' ($u1.Status -eq 200 -and $u1.Json.statusMessage -eq 'Updated Successfully.' -and $r1b.liturgyTitle -eq 'E2E6 Sunday 1 Changed' -and $r1b.firstReading -eq 'Genesis changed' -and $null -eq $r1b.psalms -and $r1b.secondReading -eq 'Romans changed' -and $r1b.alleluia -eq 'Alleluia changed' -and $r1b.gospel -eq 'Matthew changed' -and $null -eq $r1b.dayOfSpecial -and $r1b.notes -eq 'Changed notes') "status=$($u1.Status)"
    $audit1c = SqlValue "SELECT CAST(CreatedBy AS varchar(10)) + '|' + CAST(UpdatedBy AS varchar(10)) + '|' + CASE WHEN UpdatedAt IS NULL THEN 'null' ELSE 'set' END FROM ParishAcutis.LiturgyReading WHERE LiturgyId = $id1"
    Check 'API-1.6' 'The updater is the signed-in user and UpdatedAt is set; the creator is untouched' ($audit1c -eq "$idA|$idRW|set") $audit1c
    $moveDate = Call 'PUT' 'LiturgyReading/UpdateReading' (With $upd @{ liturgyDate = '2095-03-03' }) $tokRW
    $g1c = Call 'GET' "LiturgyReading/GetReading?id=$id1" $null $tokRW
    Check 'API-1.7' 'Update can move the reading to another free date (200) and the get shows the new date' ($moveDate.Status -eq 200 -and $g1c.Json.resultData.liturgyDate -eq '2095-03-03') "date=$($g1c.Json.resultData.liturgyDate)"
    $d1 = Call 'DELETE' "LiturgyReading/DeleteReading?id=$id1" $null $tokRW
    $messages.Add($d1.Json.statusMessage)
    $gDel = Call 'GET' "LiturgyReading/GetReading?id=$id1" $null $tokA
    $messages.Add($gDel.Json.statusMessage)
    $auditDel = SqlValue "SELECT CAST(IsDeleted AS varchar(2)) + '|' + CAST(UpdatedBy AS varchar(10)) FROM ParishAcutis.LiturgyReading WHERE LiturgyId = $id1"
    Check 'API-1.8' 'Delete: 200 "Deleted Successfully."; the get then answers 404 "No Record Found."; the row is only marked deleted and the updater is the signed-in user (soft delete)' ($d1.Status -eq 200 -and $d1.Json.statusMessage -eq 'Deleted Successfully.' -and $gDel.Status -eq 404 -and $gDel.Json.statusMessage -eq 'No Record Found.' -and $auditDel -eq "1|$idRW") "delete=$($d1.Status) get=$($gDel.Status) row=$auditDel"
    $d2 = Call 'DELETE' "LiturgyReading/DeleteReading?id=$id1" $null $tokA
    $u2 = Call 'PUT' 'LiturgyReading/UpdateReading' $upd $tokA
    $u3 = Call 'PUT' 'LiturgyReading/UpdateReading' (With $upd @{ id = 999999999 }) $tokA
    $g3 = Call 'GET' 'LiturgyReading/GetReading?id=999999999' $null $tokA
    $d3 = Call 'DELETE' 'LiturgyReading/DeleteReading?id=999999999' $null $tokA
    $messages.Add($d2.Json.statusMessage)
    Check 'API-1.9' 'A deleted or unknown reading answers 404 "No Record Found." on delete (again), update and get (the legacy answered 200 for anything)' (@($d2, $u2, $u3, $g3, $d3 | Where-Object { $_.Status -ne 404 -or $_.Json.statusMessage -ne 'No Record Found.' }).Count -eq 0) "$($d2.Status) $($u2.Status) $($u3.Status) $($g3.Status) $($d3.Status)"
    $re = Call 'POST' 'LiturgyReading/SaveReading' (Reading '2095-03-03' 'E2E6 Date Reused') $tokA
    Check 'API-1.10' 'The date of a deleted reading can be given to a new reading (201)' ($re.Status -eq 201) "status=$($re.Status)"
    [void](Call 'DELETE' "LiturgyReading/DeleteReading?id=$([int]$c1b.Json.resultData)" $null $tokA)
    [void](Call 'DELETE' "LiturgyReading/DeleteReading?id=$([int]$re.Json.resultData)" $null $tokA)
    [void](Call 'DELETE' "LiturgyReading/DeleteReading?id=$([int]$rwCreate.Json.resultData)" $null $tokA)

    # ===================== Duplicate date (API-2) =====================
    $a = Call 'POST' 'LiturgyReading/SaveReading' (Reading '2095-04-05' 'E2E6 Dup A') $tokA
    $idDupA = [int]$a.Json.resultData
    $dupIns = Call 'POST' 'LiturgyReading/SaveReading' (Reading '2095-04-05' 'E2E6 Dup Second') $tokA
    $messages.Add($dupIns.Json.statusMessage)
    Check 'API-2.1' 'A second reading for a date that has one: 409 "A Reading Already Exists For This Date." and only one row exists for the date' ($a.Status -eq 201 -and $dupIns.Status -eq 409 -and $dupIns.Json.statusMessage -eq 'A Reading Already Exists For This Date.' -and [int](SqlValue "SELECT COUNT(*) FROM ParishAcutis.LiturgyReading WHERE LiturgyDate = '2095-04-05' AND IsDeleted = 0") -eq 1) "status=$($dupIns.Status)"
    $b = Call 'POST' 'LiturgyReading/SaveReading' (Reading '2095-04-06' 'E2E6 Dup B') $tokA
    $idDupB = [int]$b.Json.resultData
    $dupUpd = Call 'PUT' 'LiturgyReading/UpdateReading' (@{ id = $idDupB } + (Reading '2095-04-05' 'E2E6 Dup B Moved')) $tokA
    $bAfter = Call 'GET' "LiturgyReading/GetReading?id=$idDupB" $null $tokA
    Check 'API-2.2' 'UPDATE to a date another reading has: 409 with the same message (the legacy allowed it) and the reading is unchanged' ($dupUpd.Status -eq 409 -and $dupUpd.Json.statusMessage -eq 'A Reading Already Exists For This Date.' -and $bAfter.Json.resultData.liturgyDate -eq '2095-04-06' -and $bAfter.Json.resultData.liturgyTitle -eq 'E2E6 Dup B') "status=$($dupUpd.Status) date=$($bAfter.Json.resultData.liturgyDate)"
    $race = @()
    foreach ($round in 1..3) {
        $date = '2095-05-0' + $round
        $bodies = @(1..6 | ForEach-Object { Reading $date "E2E6 Race $round-$_" })
        $race += , (CallParallel 'POST' 'LiturgyReading/SaveReading' $bodies $tokA)
    }
    $raceOk = $true
    foreach ($round in $race) {
        $created = @($round | Where-Object { $_.Status -eq 201 }).Count
        $conflict = @($round | Where-Object { $_.Status -eq 409 -and $_.Json.statusMessage -eq 'A Reading Already Exists For This Date.' }).Count
        if ($created -ne 1 -or $conflict -ne 5) { $raceOk = $false }
    }
    $raceRows = [int](SqlValue "SELECT COUNT(*) FROM ParishAcutis.LiturgyReading WHERE LiturgyDate IN ('2095-05-01', '2095-05-02', '2095-05-03') AND IsDeleted = 0")
    Check 'API-2.3' 'A concurrent double submit (3 rounds of 6 simultaneous adds of the same date) gives exactly one 201 and five 409 per round, and one row per date (no 500)' ($raceOk -and $raceRows -eq 3 -and @($race | ForEach-Object { $_ } | Where-Object { $_.Status -ge 500 }).Count -eq 0) ("rows=$raceRows statuses=" + (($race | ForEach-Object { (($_ | ForEach-Object { $_.Status } | Sort-Object) -join ',') }) -join ' / '))
    $x = Call 'POST' 'LiturgyReading/SaveReading' (Reading '2095-06-01' 'E2E6 Move X') $tokA
    $y = Call 'POST' 'LiturgyReading/SaveReading' (Reading '2095-06-02' 'E2E6 Move Y') $tokA
    $mx = @{ id = [int]$x.Json.resultData } + (Reading '2095-06-09' 'E2E6 Move X')
    $my = @{ id = [int]$y.Json.resultData } + (Reading '2095-06-09' 'E2E6 Move Y')
    $tasks = New-Object System.Collections.Generic.List[object]
    foreach ($m in @($mx, $my)) {
        $req = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Put, "$base/LiturgyReading/UpdateReading")
        $req.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $tokA)
        $req.Content = New-Object System.Net.Http.StringContent(($m | ConvertTo-Json -Compress), [Text.Encoding]::UTF8, 'application/json')
        $tasks.Add($http.SendAsync($req))
    }
    [void][Threading.Tasks.Task]::WaitAll($tasks.ToArray())
    $moveStatuses = @($tasks | ForEach-Object { [int]$_.Result.StatusCode } | Sort-Object)
    Check 'API-2.4' 'Two readings moved to the same free date at the same moment: one 200 and one 409, and one reading holds the date' (($moveStatuses -join ',') -eq '200,409' -and [int](SqlValue "SELECT COUNT(*) FROM ParishAcutis.LiturgyReading WHERE LiturgyDate = '2095-06-09' AND IsDeleted = 0") -eq 1) ($moveStatuses -join ',')

    # ===================== Accepted values and validation (API-3) =====================
    $fut = Call 'POST' 'LiturgyReading/SaveReading' (Reading '2099-12-31' 'E2E6 Far Future') $tokA
    $lo = Call 'POST' 'LiturgyReading/SaveReading' (Reading '1901-01-01' 'E2E6 Old') $tokA
    $edge1 = Call 'POST' 'LiturgyReading/SaveReading' (Reading '1900-01-01' 'E2E6 First Day Allowed') $tokA
    $edge2 = Call 'POST' 'LiturgyReading/SaveReading' (Reading '2100-12-31' 'E2E6 Last Day Allowed') $tokA
    Check 'API-3.1' 'A future date (2099-12-31) and the limits 1900-01-01 and 2100-12-31 are accepted (the legacy refused a future date)' ($fut.Status -eq 201 -and $lo.Status -eq 201 -and $edge1.Status -eq 201 -and $edge2.Status -eq 201) "$($fut.Status) $($lo.Status) $($edge1.Status) $($edge2.Status)"
    $punct = 'E2E6 Sunday 2 - Ordinary Time, Week 3: (Year C) 24/06 & "quotes" #1'
    $tp = Call 'POST' 'LiturgyReading/SaveReading' (Reading '2095-07-01' $punct) $tokA
    $tpGet = Call 'GET' "LiturgyReading/GetReading?id=$([int]$tp.Json.resultData)" $null $tokA
    Check 'API-3.2' 'A title with digits and punctuation is accepted and comes back unchanged (the legacy allowed letters only and 50 characters)' ($tp.Status -eq 201 -and $tpGet.Json.resultData.liturgyTitle -eq $punct) $punct
    $title500 = 'E2E6 ' + ('T' * 495)
    $t500 = Call 'POST' 'LiturgyReading/SaveReading' (Reading '2095-07-02' $title500) $tokA
    $t500Get = Call 'GET' "LiturgyReading/GetReading?id=$([int]$t500.Json.resultData)" $null $tokA
    Check 'API-3.3' 'A title of exactly 500 characters is accepted and stored whole' ($t500.Status -eq 201 -and $t500Get.Json.resultData.liturgyTitle.Length -eq 500) "length=$($t500Get.Json.resultData.liturgyTitle.Length)"
    $nl = "Line one`r`nLine two`nLine three`tTabbed`r`n`r`nAfter a blank line"
    $nonAscii = 'Caf' + [char]0x00E9 + ' ' + [char]0x00F1 + ' ' + [char]0x00FC + ' | ' + [char]0x03A9 + [char]0x03BB + [char]0x03C6 + ' | ' + [char]0x0414 + [char]0x043E + [char]0x0431 + [char]0x0440 + [char]0x044B + [char]0x0439 + ' | ' + [char]0x05E9 + [char]0x05DC + [char]0x05D5 + [char]0x05DD + ' | ' + [char]0x65E5 + [char]0x672C + [char]0x8A9E + ' | ' + [char]::ConvertFromUtf32(0x1F54A) + ' | ' + [char]0x0B24 + [char]0x0BAE + [char]0x0BBF + [char]0x0BB4
    $textBody = @{ liturgyDate = '2095-07-03'; liturgyTitle = 'E2E6 Text Round Trip'; firstReading = $nl; psalms = $nonAscii; secondReading = "  leading and trailing spaces  "; alleluia = $nl + $nonAscii; gospel = $nonAscii + "`r`n" + $nl; dayOfSpecial = "`n"; notes = $nonAscii }
    $tt = Call 'POST' 'LiturgyReading/SaveReading' $textBody $tokA
    $ttId = [int]$tt.Json.resultData
    $ttGet = Call 'GET' "LiturgyReading/GetReading?id=$ttId" $null $tokA
    $rt = $ttGet.Json.resultData
    Check 'API-3.4' 'Line breaks (CRLF, LF, tab, blank lines) and non-ASCII text (accents, Greek, Cyrillic, Hebrew, Japanese, Tamil, an emoji from outside the BMP) come back character for character equal' ($tt.Status -eq 201 -and $rt.firstReading -ceq $nl -and $rt.psalms -ceq $nonAscii -and $rt.alleluia -ceq ($nl + $nonAscii) -and $rt.gospel -ceq ($nonAscii + "`r`n" + $nl) -and $rt.notes -ceq $nonAscii -and $rt.secondReading -ceq '  leading and trailing spaces  ') "status=$($tt.Status)"
    $sameNonAscii = SqlValue "SELECT CAST(CASE WHEN CONVERT(varbinary(max), Psalms) = CONVERT(varbinary(max), '$(HexOf $nonAscii)', 2) THEN 1 ELSE 0 END AS varchar(1)) FROM ParishAcutis.LiturgyReading WHERE LiturgyId = $ttId"
    $sameNl = SqlValue "SELECT CAST(CASE WHEN CONVERT(varbinary(max), FirstReading) = CONVERT(varbinary(max), '$(HexOf $nl)', 2) THEN 1 ELSE 0 END AS varchar(1)) FROM ParishAcutis.LiturgyReading WHERE LiturgyId = $ttId"
    Check 'API-3.5' 'The database holds the exact UTF-16 bytes that were sent (nvarchar, not varchar: no character became a question mark, no line break changed)' ($sameNonAscii -eq '1' -and $sameNl -eq '1') "nonAscii=$sameNonAscii lineBreaks=$sameNl"
    $emptyOpt = Call 'POST' 'LiturgyReading/SaveReading' (@{ psalms = ''; secondReading = '   '; dayOfSpecial = ''; notes = "  `r`n " } + (Reading '2095-07-04' 'E2E6 Empty Optionals')) $tokA
    $omitOpt = Call 'POST' 'LiturgyReading/SaveReading' (Reading '2095-07-05' 'E2E6 Omitted Optionals') $tokA
    $nullsEmpty = SqlValue "SELECT CAST(COUNT(*) AS varchar(5)) FROM ParishAcutis.LiturgyReading WHERE LiturgyId = $([int]$emptyOpt.Json.resultData) AND Psalms IS NULL AND SecondReading IS NULL AND DayOfSpecial IS NULL AND Notes IS NULL"
    $nullsOmit = SqlValue "SELECT CAST(COUNT(*) AS varchar(5)) FROM ParishAcutis.LiturgyReading WHERE LiturgyId = $([int]$omitOpt.Json.resultData) AND Psalms IS NULL AND SecondReading IS NULL AND DayOfSpecial IS NULL AND Notes IS NULL"
    Check 'API-3.6' 'The optional texts (psalms, second reading, day of special, notes) are stored as NULL when omitted, empty or only white space' ($emptyOpt.Status -eq 201 -and $omitOpt.Status -eq 201 -and $nullsEmpty -eq '1' -and $nullsOmit -eq '1') "empty=$nullsEmpty omitted=$nullsOmit"
    $big = 'B' * 20000
    $bigIns = Call 'POST' 'LiturgyReading/SaveReading' (@{ liturgyDate = '2095-07-06'; liturgyTitle = 'E2E6 Biggest Texts'; firstReading = $big; psalms = $big; secondReading = $big; alleluia = $big; gospel = $big; dayOfSpecial = $big; notes = $big }) $tokA
    $bigGet = Call 'GET' "LiturgyReading/GetReading?id=$([int]$bigIns.Json.resultData)" $null $tokA
    $bigBytes = SqlValue "SELECT DATALENGTH(FirstReading) FROM ParishAcutis.LiturgyReading WHERE LiturgyId = $([int]$bigIns.Json.resultData)"
    Check 'API-3.7' 'Every text of exactly 20,000 characters is accepted and stored whole (40,000 bytes)' ($bigIns.Status -eq 201 -and $bigGet.Json.resultData.gospel.Length -eq 20000 -and $bigGet.Json.resultData.notes.Length -eq 20000 -and $bigBytes -eq '40000') "bytes=$bigBytes"

    $over = 'B' * 20001
    $v1 = Call 'POST' 'LiturgyReading/SaveReading' (@{ liturgyDate = '2095-08-01'; liturgyTitle = 'E2E6 Invalid'; firstReading = $over; psalms = $over; secondReading = $over; alleluia = $over; gospel = $over; dayOfSpecial = $over; notes = $over }) $tokA
    Check 'API-3.8' 'Every text over 20,000 characters is refused with 400 and its own message ("... Must Be At Most 20,000 Characters.")' ($v1.Status -eq 400 -and @($v1.Json.errors).Count -eq 7 -and ($v1.Json.errors | Where-Object { $_.message -notmatch 'Must Be At Most 20,000 Characters\.$' }).Count -eq 0) "errors=$(@($v1.Json.errors).Count)"
    $v2 = Call 'POST' 'LiturgyReading/SaveReading' @{} $tokA
    $v2fields = @($v2.Json.errors | ForEach-Object { $_.message })
    Check 'API-3.9' 'An empty form is refused with 400 and one message for each required field (date, title, first reading, alleluia, gospel)' ($v2.Status -eq 400 -and $v2fields.Count -eq 5 -and $v2fields -contains 'Date Is Required.' -and $v2fields -contains 'Title Is Required.' -and $v2fields -contains 'First Reading Is Required.' -and $v2fields -contains 'Alleluia Is Required.' -and $v2fields -contains 'Gospel Is Required.') ($v2fields -join ' | ')
    $v3 = Call 'POST' 'LiturgyReading/SaveReading' (Reading '2095-08-02' '   ') $tokA
    $v4 = Call 'POST' 'LiturgyReading/SaveReading' (Reading '2095-08-02' ('E2E6 ' + ('T' * 496))) $tokA
    $v5 = Call 'POST' 'LiturgyReading/SaveReading' (@{ liturgyDate = '2095-08-02'; liturgyTitle = 'E2E6 Blank Texts'; firstReading = ' '; alleluia = "`r`n"; gospel = '   ' }) $tokA
    Check 'API-3.10' 'A blank title, a title of 501 characters and blank mandatory texts are refused with 400 (and nothing is saved)' ($v3.Status -eq 400 -and $v3.Json.errors[0].message -eq 'Title Is Required.' -and $v4.Status -eq 400 -and $v4.Json.errors[0].message -eq 'Title Must Be At Most 500 Characters.' -and $v5.Status -eq 400 -and @($v5.Json.errors).Count -eq 3 -and [int](SqlValue "SELECT COUNT(*) FROM ParishAcutis.LiturgyReading WHERE LiturgyDate = '2095-08-02'") -eq 0) "$($v3.Status) $($v4.Status) $($v5.Status)"
    $v6 = Call 'POST' 'LiturgyReading/SaveReading' (Reading '1899-12-31' 'E2E6 Too Old') $tokA
    $v7 = Call 'POST' 'LiturgyReading/SaveReading' (Reading '2101-01-01' 'E2E6 Too Late') $tokA
    $v8 = Call 'POST' 'LiturgyReading/SaveReading' $null $tokA '{"liturgyDate":"2095-13-45","liturgyTitle":"E2E6 Bad Date","firstReading":"a","alleluia":"b","gospel":"c"}' $false
    $v9 = Call 'POST' 'LiturgyReading/SaveReading' $null $tokA '{"liturgyDate":"March 1st","liturgyTitle":"E2E6 Bad Date","firstReading":"a","alleluia":"b","gospel":"c"}' $false
    $v10 = Call 'POST' 'LiturgyReading/SaveReading' $null $tokA '{"liturgyDate":"2095-03-01T10:30:00","liturgyTitle":"E2E6 Date With Time","firstReading":"a","alleluia":"b","gospel":"c"}' $false
    $messages.Add($v6.Json.errors[0].message)
    $messages.Add($v7.Json.errors[0].message)
    Check 'API-3.11' 'A date before 1900 or after 2100 is refused (400 "Date Must Be Between The Years 1900 And 2100."); a date that is not yyyy-MM-dd (impossible, words, with a time) is refused with 400 and nothing is saved' ($v6.Status -eq 400 -and $v6.Json.errors[0].message -eq 'Date Must Be Between The Years 1900 And 2100.' -and $v7.Status -eq 400 -and $v7.Json.errors[0].message -eq 'Date Must Be Between The Years 1900 And 2100.' -and $v8.Status -eq 400 -and $v9.Status -eq 400 -and $v10.Status -eq 400 -and [int](SqlValue "SELECT COUNT(*) FROM ParishAcutis.LiturgyReading WHERE LiturgyTitle IN (N'E2E6 Too Old', N'E2E6 Too Late', N'E2E6 Bad Date', N'E2E6 Date With Time')") -eq 0) "$($v6.Status) $($v7.Status) $($v8.Status) $($v9.Status) $($v10.Status)"
    $v11 = Call 'PUT' 'LiturgyReading/UpdateReading' (@{ id = 0 } + (Reading '2095-08-03' 'E2E6 No Id')) $tokA
    $v12 = Call 'PUT' 'LiturgyReading/UpdateReading' (Reading '2095-08-03' 'E2E6 No Id') $tokA
    Check 'API-3.12' 'An update without a valid identifier is refused with 400 "Reading Id Is Required."' ($v11.Status -eq 400 -and $v11.Json.errors[0].message -eq 'Reading Id Is Required.' -and $v12.Status -eq 400 -and $v12.Json.errors[0].message -eq 'Reading Id Is Required.') "$($v11.Status) $($v12.Status)"
    $v13 = Call 'POST' 'LiturgyReading/SaveReading' $null $tokA 'not json at all' $false
    Check 'API-3.13' 'A body that is not JSON is refused with 400 and no technical text in the answer' ($v13.Status -eq 400 -and $v13.Raw -notmatch 'System\.|at CatholicConnect|Exception') "status=$($v13.Status)"

    # ===================== Calendar window (API-4) =====================
    $cal = @{}
    foreach ($d in '2096-03-01', '2096-03-15', '2096-03-31', '2096-04-01', '2096-02-29') { $cal[$d] = Call 'POST' 'LiturgyReading/SaveReading' (Reading $d "E2E6 Calendar $d") $tokA }
    $delCal = Call 'POST' 'LiturgyReading/SaveReading' (Reading '2096-03-20' 'E2E6 Calendar Deleted') $tokA
    [void](Call 'DELETE' "LiturgyReading/DeleteReading?id=$([int]$delCal.Json.resultData)" $null $tokA)
    $w1 = Call 'GET' 'LiturgyReading/GetCalendar?from=2096-03-01&to=2096-03-31' $null $tokRO
    $w1items = @($w1.Json.resultData)
    $w1dates = @($w1items | ForEach-Object { $_.liturgyDate })
    $messages.Add($w1.Json.statusMessage)
    Check 'API-4.1' 'The window from 2096-03-01 to 2096-03-31 returns the readings of both end days and the day between, by date, not the day before, the day after or the deleted reading' ($w1.Status -eq 200 -and ($w1dates -join ',') -eq '2096-03-01,2096-03-15,2096-03-31') ($w1dates -join ',')
    $keys = @($w1items[0].PSObject.Properties.Name | Sort-Object)
    Check 'API-4.2' 'A calendar event carries only liturgyId, liturgyDate and liturgyTitle (no reading text, no audit column)' (($keys -join ',') -eq 'liturgyDate,liturgyId,liturgyTitle' -and $w1items[0].liturgyId -eq [int]$cal['2096-03-01'].Json.resultData -and $w1items[0].liturgyTitle -eq 'E2E6 Calendar 2096-03-01') ($keys -join ',')
    $w2 = Call 'GET' 'LiturgyReading/GetCalendar?from=2096-03-15&to=2096-03-15' $null $tokA
    $w3 = Call 'GET' 'LiturgyReading/GetCalendar?from=2096-05-01&to=2096-05-31' $null $tokA
    Check 'API-4.3' 'A one-day window returns that day; a window with no reading answers 200 with an empty list' ($w2.Status -eq 200 -and @($w2.Json.resultData).Count -eq 1 -and $w3.Status -eq 200 -and @($w3.Json.resultData).Count -eq 0 -and $w3.Raw -match '"resultData":\[\]') "oneDay=$(@($w2.Json.resultData).Count) empty=$(@($w3.Json.resultData).Count)"
    $w4 = Call 'GET' 'LiturgyReading/GetCalendar?from=2096-02-28&to=2096-04-29' $null $tokA
    $w5 = Call 'GET' 'LiturgyReading/GetCalendar?from=2096-02-28&to=2096-04-30' $null $tokA
    $messages.Add($w5.Json.statusMessage)
    Check 'API-4.4' 'The window limit is 62 days with both ends counted: 62 days (a leap-year February to April) answers 200 with all five readings, 63 days answers 400 "The Calendar Window Can Cover At Most 62 Days."' ($w4.Status -eq 200 -and @($w4.Json.resultData).Count -eq 5 -and $w5.Status -eq 400 -and $w5.Json.errors[0].message -eq 'The Calendar Window Can Cover At Most 62 Days.') "62d=$($w4.Status)/$(@($w4.Json.resultData).Count) 63d=$($w5.Status)"
    $w6 = Call 'GET' 'LiturgyReading/GetCalendar?from=2096-03-31&to=2096-03-01' $null $tokA
    $w7 = Call 'GET' 'LiturgyReading/GetCalendar' $null $tokA
    $w8 = Call 'GET' 'LiturgyReading/GetCalendar?from=2096-03-01' $null $tokA
    $w9 = Call 'GET' 'LiturgyReading/GetCalendar?from=1899-12-01&to=1899-12-31' $null $tokA
    $w10 = Call 'GET' 'LiturgyReading/GetCalendar?from=2096-13-01&to=2096-03-31' $null $tokA
    $w11 = Call 'GET' 'LiturgyReading/GetCalendar?from=yesterday&to=today' $null $tokA
    $w12 = Call 'GET' 'LiturgyReading/GetCalendar?from=2096-03-01&to=2101-03-31' $null $tokA
    Check 'API-4.5' 'A window that ends before it starts, misses a date, is outside 1900 to 2100, is not a date or is years long is refused with 400 (the procedure is never reached)' ($w6.Status -eq 400 -and $w6.Json.errors[0].message -eq 'To Date Must Not Be Before From Date.' -and $w7.Status -eq 400 -and $w8.Status -eq 400 -and $w8.Json.errors[0].message -eq 'To Date Is Required.' -and $w9.Status -eq 400 -and $w10.Status -eq 400 -and $w11.Status -eq 400 -and $w12.Status -eq 400) "$($w6.Status) $($w7.Status) $($w8.Status) $($w9.Status) $($w10.Status) $($w11.Status) $($w12.Status)"

    # ===================== Paged list (API-6) =====================
    $l1 = Call 'GET' 'LiturgyReading/GetReadings?search=E2E6&pageNumber=1&pageSize=5' $null $tokRO
    $d = $l1.Json.resultData
    $totalE2E = [int](SqlValue "SELECT COUNT(*) FROM ParishAcutis.LiturgyReading WHERE LiturgyTitle LIKE N'E2E6%' AND IsDeleted = 0")
    $messages.Add($l1.Json.statusMessage)
    Check 'API-6.1' 'The list answers a page: items (at most pageSize), totalCount of all matches (the deleted ones excluded), pageNumber, pageSize, totalPages' ($l1.Status -eq 200 -and @($d.items).Count -eq 5 -and $d.totalCount -eq $totalE2E -and $d.pageNumber -eq 1 -and $d.pageSize -eq 5 -and $d.totalPages -eq [Math]::Ceiling($totalE2E / 5)) "total=$($d.totalCount) expected=$totalE2E pages=$($d.totalPages)"
    $rowKeys = @($d.items[0].PSObject.Properties.Name | Sort-Object)
    Check 'API-6.2' 'A grid row carries only liturgyId, liturgyDate, liturgyTitle, firstReading and gospel (no psalms, second reading, alleluia, day of special, notes)' (($rowKeys -join ',') -eq 'firstReading,gospel,liturgyDate,liturgyId,liturgyTitle') ($rowKeys -join ',')
    $s1 = Call 'GET' 'LiturgyReading/GetReadings?search=E2E6%20Calendar' $null $tokA
    $s2 = Call 'GET' 'LiturgyReading/GetReadings?search=calendar' $null $tokA
    $s3 = Call 'GET' 'LiturgyReading/GetReadings?search=e2e6%20calendar%202096-03' $null $tokA
    $s4 = Call 'GET' ('LiturgyReading/GetReadings?search=' + [uri]::EscapeDataString("'; DROP TABLE ParishAcutis.LiturgyReading; --")) $null $tokA
    Check 'API-6.3' 'Search is a prefix match on the title, any letter case: "E2E6 Calendar" finds the five calendar readings, "calendar" (not a prefix) finds none, a longer prefix narrows it; a quote and an SQL fragment typed as the search are plain text (200, no row) and the table is intact' ($s1.Json.resultData.totalCount -eq 5 -and $s2.Json.resultData.totalCount -eq 0 -and $s3.Json.resultData.totalCount -eq 3 -and $s4.Status -eq 200 -and $s4.Json.resultData.totalCount -eq 0 -and (SqlValue "SELECT CAST(OBJECT_ID('ParishAcutis.LiturgyReading') AS varchar(20))") -ne 'NULL') "prefix=$($s1.Json.resultData.totalCount) notPrefix=$($s2.Json.resultData.totalCount) narrower=$($s3.Json.resultData.totalCount) injection=$($s4.Json.resultData.totalCount)"
    $o1 = Call 'GET' 'LiturgyReading/GetReadings?search=E2E6%20Calendar&sortBy=date' $null $tokA
    $o2 = Call 'GET' 'LiturgyReading/GetReadings?search=E2E6%20Calendar&sortBy=date&sortDescending=true' $null $tokA
    $o3 = Call 'GET' 'LiturgyReading/GetReadings?search=E2E6%20Calendar&sortBy=title' $null $tokA
    $o4 = Call 'GET' 'LiturgyReading/GetReadings?search=E2E6%20Calendar&sortBy=title&sortDescending=true' $null $tokA
    $o5 = Call 'GET' 'LiturgyReading/GetReadings?search=E2E6%20Calendar&sortBy=bogus' $null $tokA
    $o6 = Call 'GET' 'LiturgyReading/GetReadings?search=E2E6%20Calendar' $null $tokA
    $dAsc = @(Items $o1 | ForEach-Object { $_.liturgyDate })
    $dDesc = @(Items $o2 | ForEach-Object { $_.liturgyDate })
    $tAsc = @(Items $o3 | ForEach-Object { $_.liturgyTitle })
    $tDesc = @(Items $o4 | ForEach-Object { $_.liturgyTitle })
    $sortedDates = @($dAsc | Sort-Object)
    $sortedTitles = @($tAsc | Sort-Object)
    [array]::Reverse($sortedDates)
    [array]::Reverse($sortedTitles)
    Check 'API-6.4' 'Sort by date and by title, ascending and descending, is applied in SQL (the dates and titles come back in the right order)' (($dAsc -join ',') -eq (@($dAsc | Sort-Object) -join ',') -and ($dDesc -join ',') -eq ($sortedDates -join ',') -and ($tAsc -join ',') -eq (@($tAsc | Sort-Object) -join ',') -and ($tDesc -join ',') -eq ($sortedTitles -join ',') -and $dAsc.Count -eq 5) "date=$($dAsc[0])..$($dAsc[-1]) title=$($tAsc[0])"
    Check 'API-6.5' 'An unknown sortBy value falls back to the date order (200, same rows as the default); a sortBy that is not a plain name is refused with 400' ($o5.Status -eq 200 -and (($o5.Json.resultData.items | ForEach-Object { $_.liturgyId }) -join ',') -eq (($o6.Json.resultData.items | ForEach-Object { $_.liturgyId }) -join ',') -and (Call 'GET' 'LiturgyReading/GetReadings?sortBy=date;drop' $null $tokA).Status -eq 400 -and (Call 'GET' 'LiturgyReading/GetReadings?sortBy=1date' $null $tokA).Status -eq 400) "fallback=$($o5.Status)"
    foreach ($n in 1..3) { [void](Call 'POST' 'LiturgyReading/SaveReading' (Reading ("2097-01-0$n") 'E2E6 Same Title') $tokA) }
    $tiePages = @(1..3 | ForEach-Object { (Call 'GET' "LiturgyReading/GetReadings?search=E2E6%20Same%20Title&sortBy=title&pageNumber=$_&pageSize=1" $null $tokA).Json.resultData.items[0].liturgyId })
    $tieDesc = @(1..3 | ForEach-Object { (Call 'GET' "LiturgyReading/GetReadings?search=E2E6%20Same%20Title&sortBy=title&sortDescending=true&pageNumber=$_&pageSize=1" $null $tokA).Json.resultData.items[0].liturgyId })
    Check 'API-6.6' 'Three readings with the same title are never repeated or skipped across pages of size 1 (the identifier is the tie-breaker): ascending by id, and the exact reverse when descending' (@($tiePages | Sort-Object -Unique).Count -eq 3 -and @($tieDesc | Sort-Object -Unique).Count -eq 3 -and ($tiePages -join ',') -eq (($tiePages | Sort-Object { [int]$_ }) -join ',') -and ($tieDesc -join ',') -eq (($tieDesc | Sort-Object { [int]$_ } -Descending) -join ',')) "asc=$($tiePages -join ',') desc=$($tieDesc -join ',')"
    $p0 = Call 'GET' 'LiturgyReading/GetReadings?pageSize=0' $null $tokA
    $p1 = Call 'GET' 'LiturgyReading/GetReadings?pageSize=101' $null $tokA
    $p2 = Call 'GET' 'LiturgyReading/GetReadings?pageNumber=0' $null $tokA
    $p3 = Call 'GET' 'LiturgyReading/GetReadings?pageSize=100' $null $tokA
    $p4 = Call 'GET' 'LiturgyReading/GetReadings?search=E2E6&pageNumber=500&pageSize=5' $null $tokA
    $p5 = Call 'GET' ('LiturgyReading/GetReadings?search=' + ('x' * 101)) $null $tokA
    $totalE2E = [int](SqlValue "SELECT COUNT(*) FROM ParishAcutis.LiturgyReading WHERE LiturgyTitle LIKE N'E2E6%' AND IsDeleted = 0")
    Check 'API-6.7' 'Paging limits: page size 0 or 101 and page 0 are refused with 400, page size 100 is accepted, a page past the end answers 200 with no item and the unchanged totalCount, a search over 100 characters is refused' ($p0.Status -eq 400 -and $p1.Status -eq 400 -and $p2.Status -eq 400 -and $p3.Status -eq 200 -and $p4.Status -eq 200 -and @($p4.Json.resultData.items).Count -eq 0 -and $p4.Json.resultData.totalCount -eq $totalE2E -and $p5.Status -eq 400) "$($p0.Status) $($p1.Status) $($p2.Status) $($p3.Status) $($p4.Status) $($p5.Status)"
    $f1 = Call 'GET' 'LiturgyReading/GetReadings?search=E2E6%20Calendar&fromDate=2096-03-01&toDate=2096-03-31' $null $tokA
    $f2 = Call 'GET' 'LiturgyReading/GetReadings?search=E2E6%20Calendar&fromDate=2096-03-15' $null $tokA
    $f3 = Call 'GET' 'LiturgyReading/GetReadings?search=E2E6%20Calendar&toDate=2096-03-14' $null $tokA
    $f4 = Call 'GET' 'LiturgyReading/GetReadings?fromDate=2096-03-31&toDate=2096-03-01' $null $tokA
    $f5 = Call 'GET' 'LiturgyReading/GetReadings?fromDate=1800-01-01' $null $tokA
    Check 'API-6.8' 'The optional date range is inclusive: both ends, from only, to only; an inverted range or a date outside 1900 to 2100 is refused with 400' ($f1.Json.resultData.totalCount -eq 3 -and $f2.Json.resultData.totalCount -eq 3 -and $f3.Json.resultData.totalCount -eq 2 -and $f4.Status -eq 400 -and $f4.Json.errors[0].message -eq 'To Date Must Not Be Before From Date.' -and $f5.Status -eq 400) "both=$($f1.Json.resultData.totalCount) from=$($f2.Json.resultData.totalCount) to=$($f3.Json.resultData.totalCount)"
    $longText = ('Reading line ' + 'x' * 86 + "`r`n") * 10
    $shortText = 'A short first reading.'
    $cut = Call 'POST' 'LiturgyReading/SaveReading' @{ liturgyDate = '2097-02-01'; liturgyTitle = 'E2E6 Cut Text'; firstReading = $longText; alleluia = 'Alleluia'; gospel = $shortText } $tokA
    $cutList = Call 'GET' 'LiturgyReading/GetReadings?search=E2E6%20Cut%20Text' $null $tokA
    $cutRow = $cutList.Json.resultData.items[0]
    $cutFull = Call 'GET' "LiturgyReading/GetReading?id=$([int]$cut.Json.resultData)" $null $tokA
    $ellipsis = [string][char]0x2026
    Check 'API-6.9' 'In the grid the first reading and the gospel are cut in SQL to 200 characters ending with an ellipsis; a short text is unchanged; the by-id read has the full text' ($cutRow.firstReading.Length -eq 200 -and $cutRow.firstReading.EndsWith($ellipsis) -and $cutRow.firstReading.StartsWith('Reading line') -and $cutRow.gospel -ceq $shortText -and $cutFull.Json.resultData.firstReading -ceq $longText) "length=$($cutRow.firstReading.Length) full=$($cutFull.Json.resultData.firstReading.Length)"
    $listAll = Call 'GET' 'LiturgyReading/GetReadings?search=E2E6&pageSize=100' $null $tokA
    Check 'API-6.10' 'No row of the grid is larger than the cut texts allow (every first reading and gospel is at most 200 characters)' (@(Items $listAll | Where-Object { $_.firstReading.Length -gt 200 -or $_.gospel.Length -gt 200 }).Count -eq 0 -and @(Items $listAll).Count -gt 20) "rows=$(@(Items $listAll).Count)"

    # ===================== Answers (API-7) =====================
    $bad = @($messages | Where-Object { $_ } | Sort-Object -Unique | Where-Object { -not (IsTitleCase $_) })
    Check 'API-7.1' 'Every message collected in this run is Title Case and ends with a period' ($bad.Count -eq 0 -and $messages.Count -gt 10) "messages=$($messages.Count) notTitleCase=$($bad -join ' | ')"
    $text = $allRaw.ToString()
    $leaks = @('v1\.600000', '"passwordHash"', [regex]::Escape($tempPassword), 'System\.', 'at CatholicConnect', 'Microsoft\.Data') | Where-Object { $text -match $_ }
    Check 'API-7.2' 'No password, password hash or stack trace appears in any answer of this run' ($leaks.Count -eq 0) ($leaks -join ' | ')

    # ===================== Database: no dynamic SQL, plan on 100,000 rows (DB-1) =====================
    $scriptDir = Join-Path (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot)))) 'Source\Database\2.Script'
    $scripts = @((Join-Path $scriptDir '040_ParishAcutis_LiturgyReading.sql'), (Join-Path $scriptDir '041_ParishAcutis_LiturgyReading_Manage.sql'))
    if (@($scripts | Where-Object { Test-Path $_ }).Count -eq 2) {
        $code = @($scripts | ForEach-Object { Get-Content $_ }) | Where-Object { $_ -notmatch '^\s*--' }
        $dyn = @($code | Select-String -Pattern 'sp_executesql|EXEC\s*\(|EXECUTE\s*\(|EXEC\s+@|EXECUTE\s+@')
        Check 'DB-1.1' 'The scripts have no dynamic SQL (no sp_executesql, no EXEC of a built string), no SELECT *, no cursor, no WHILE loop, no NOLOCK and no FORMAT()' ($dyn.Count -eq 0 -and @($code | Select-String -Pattern 'SELECT\s+\*').Count -eq 0 -and @($code | Select-String -Pattern 'CURSOR|NOLOCK|\bWHILE\b|\bFORMAT\s*\(').Count -eq 0) 'scripts 040 and 041'
    }
    else { Check 'DB-1.1' 'The scripts have no dynamic SQL' $false "scripts not found in $scriptDir" }

    $rowsBeforeSeed = [int](SqlValue 'SELECT COUNT(*) FROM ParishAcutis.LiturgyReading')
    $seed = @'
SET NOCOUNT ON;
DECLARE @r0 int = (SELECT COUNT(*) FROM ParishAcutis.LiturgyReading);
BEGIN TRANSACTION;
;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_columns a CROSS JOIN sys.all_columns b)
INSERT INTO ParishAcutis.LiturgyReading (LiturgyDate, LiturgyTitle, FirstReading, Psalms, Alleluia, Gospel, CreatedBy)
SELECT DATEADD(DAY, i, CAST('1000-01-01' AS date)),
       CHOOSE((i % 7) + 1, N'Sunday', N'Monday', N'Tuesday', N'Wednesday', N'Thursday', N'Friday', N'Saturday') + N' of Week ' + CAST(i % 53 AS nvarchar(10)) + N' in Ordinary Time ' + CAST(i AS nvarchar(10)),
       REPLICATE(CAST(N'A reading from the Book of Isaiah. ' AS nvarchar(max)), 40) + CAST(i AS nvarchar(10)),
       N'Psalm 23', N'Alleluia, alleluia.', REPLICATE(CAST(N'A reading from the holy Gospel. ' AS nvarchar(max)), 40) + CAST(i AS nvarchar(10)), 1
FROM n;
UPDATE STATISTICS ParishAcutis.LiturgyReading;
CREATE TABLE #t (Label nvarchar(60), Ms int);
DECLARE @s0 datetime2, @mid int = (SELECT TOP (1) LiturgyId FROM ParishAcutis.LiturgyReading WHERE LiturgyDate = '1137-04-02');
EXEC ParishAcutis.usp_LiturgyReading_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20; -- warm-up: compiles the procedure
EXEC ParishAcutis.usp_LiturgyReading_Manage @ActionId = 6, @FromDate = '1100-03-01', @ToDate = '1100-04-30';
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_LiturgyReading_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20; INSERT #t VALUES (N'list by date page 1', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_LiturgyReading_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 100; INSERT #t VALUES (N'list by date page 1 size 100', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_LiturgyReading_Manage @ActionId = 5, @PageNumber = 4000, @PageSize = 20, @SortDescending = 1; INSERT #t VALUES (N'list by date desc deep page', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_LiturgyReading_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20, @SortBy = N'title'; INSERT #t VALUES (N'list by title page 1', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_LiturgyReading_Manage @ActionId = 5, @PageNumber = 3000, @PageSize = 20, @SortBy = N'title', @SortDescending = 1; INSERT #t VALUES (N'list by title desc deep page', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_LiturgyReading_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20, @Search = N'Sunday of Week 5'; INSERT #t VALUES (N'search prefix, sort date', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_LiturgyReading_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20, @Search = N'Sunday of Week 5', @SortBy = N'title'; INSERT #t VALUES (N'search prefix, sort title', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_LiturgyReading_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20, @Search = N'Zzz'; INSERT #t VALUES (N'search no hit', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_LiturgyReading_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20, @FromDate = '1100-01-01', @ToDate = '1100-12-31'; INSERT #t VALUES (N'list with a date range', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_LiturgyReading_Manage @ActionId = 6, @FromDate = '1100-03-01', @ToDate = '1100-04-30'; INSERT #t VALUES (N'calendar window of 62 days', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_LiturgyReading_Manage @ActionId = 4, @Id = @mid; INSERT #t VALUES (N'get by id', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SELECT N'TIMING ' + Label + N' ' + CAST(Ms AS nvarchar(10)) FROM #t;
-- the plan of the two read shapes, to be read in the log of the run: index seek / ordered scan, no sort, no key lookup of the long texts for more than the page rows
SELECT N'PLANROWS ' + CAST(COUNT(*) AS nvarchar(10)) FROM ParishAcutis.LiturgyReading;
ROLLBACK TRANSACTION;
SELECT N'ROWS ' + CAST((SELECT COUNT(*) FROM ParishAcutis.LiturgyReading) - @r0 AS nvarchar(10));
'@
    $seedFile = Join-Path ([IO.Path]::GetTempPath()) ('e2e-phase6-plan-' + [Guid]::NewGuid().ToString('N') + '.sql')
    Set-Content -Path $seedFile -Value $seed -Encoding UTF8
    try { $planOut = & sqlcmd -C -I -b -h -1 -W -i $seedFile } finally { Remove-Item $seedFile -Force -ErrorAction SilentlyContinue }
    $timings = @($planOut | Where-Object { $_ -like 'TIMING *' } | ForEach-Object { $p = $_.Substring(7); $i = $p.LastIndexOf(' '); [pscustomobject]@{ Label = $p.Substring(0, $i); Ms = [int]$p.Substring($i + 1) } })
    $rowsLine = @($planOut | Where-Object { $_ -like 'ROWS *' })[0]
    $sqlErrors = @($planOut | Where-Object { $_ -match '^Msg [0-9]+' })
    $seeded = @($planOut | Where-Object { $_ -like 'PLANROWS *' })[0]
    Check 'DB-1.2' 'Every call answers within 400 ms with 100,000 readings (about 3 KB of text each) in the table: the grid by date and by title (first page, a deep page, descending), prefix searches, a date range, the 62-day calendar window and the get by id; the seeded rows are rolled back (row count back to the start)' ($sqlErrors.Count -eq 0 -and $timings.Count -eq 11 -and @($timings | Where-Object { $_.Ms -gt 400 }).Count -eq 0 -and $rowsLine -eq 'ROWS 0' -and $seeded -eq ('PLANROWS ' + ($rowsBeforeSeed + 100000))) ((($timings | ForEach-Object { "$($_.Label)=$($_.Ms)ms" }) -join '; ') + " | $seeded | $rowsLine")
    Check 'DB-1.3' 'The rolled-back seed left nothing behind (the row count equals the count before the seed and no seeded date remains)' ([int](SqlValue 'SELECT COUNT(*) FROM ParishAcutis.LiturgyReading') -eq $rowsBeforeSeed -and [int](SqlValue "SELECT COUNT(*) FROM ParishAcutis.LiturgyReading WHERE LiturgyDate < '1900-01-01'") -eq 0) ''
}
finally {
    try { Cleanup; RestoreAcutisRights } catch { Write-Output "cleanup failed: $($_.Exception.Message)" }
}

# What the run must leave behind: nothing of the test (checked after the cleanup, outside the try so a failure of the cleanup is a failed case).
$leftReadings = [int](SqlValue "SELECT COUNT(*) FROM ParishAcutis.LiturgyReading WHERE LiturgyTitle LIKE N'E2E6%'")
$leftAccounts = [int](SqlValue "SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'%$suffix'")
$leftRights = [int](SqlValue 'SELECT COUNT(*) FROM ParishAcutis.ModuleRight WHERE CreatedBy = -99999')
$adminRows1 = SqlValue "SELECT CAST(COUNT(*) AS varchar(10)) + '/' + CAST(ISNULL(SUM(AccessRight * FeatureId), 0) AS varchar(20)) FROM ParishAcutis.ModuleRight WHERE RoleId = 36"
Check 'CLEAN' 'After the run no temporary reading, account or right is left, and the rights of the Acutis Admin role are as they were' ($leftReadings -eq 0 -and $leftAccounts -eq 0 -and $leftRights -eq 0 -and $adminRows1 -eq $adminRows0 -and [int](SqlValue 'SELECT COUNT(*) FROM ParishAcutis.LiturgyReading') -eq $readingsBefore) "readings=$leftReadings accounts=$leftAccounts rights=$leftRights admin=$adminRows0->$adminRows1"

$failed = @($results | Where-Object { -not $_.Ok }).Count
Write-Output ''
Write-Output ('{0} cases, {1} passed, {2} failed' -f $results.Count, ($results.Count - $failed), $failed)
exit $failed
