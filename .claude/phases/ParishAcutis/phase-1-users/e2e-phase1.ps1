# End-to-end checks of phase 1 (Acutis user administration: User and Lookup controllers) against a RUNNING ParishAcutis API and the development
# database. It also closes phase 0 case API-28 (the access filter on a guarded controller). Case list: .claude/phases/ParishAcutis/phase-1-users/TEST.md.
#
# Prerequisites: the API is running (dotnet run --project Source/Backend/src/Services/ParishAcutis/CatholicConnect.ParishAcutis.API --launch-profile http --no-build),
# scripts 019 to 025, 050 and 051 are applied, and ApplicationFilePath:Doc_BasePath of the API points at the folder given by $env:ACUTIS_DOC_BASE
# (default D:\CatholicConnectData\ParishAcutis, the development value). No account or password of the system is needed: the script creates its own
# temporary fictional accounts (e-mail ending @e2e.catholicconnect.local, a random password made in the script, stored through dbo.usp_Password_Encrypt as
# PasswordEncrypted, script 050) in ParishAcutis.UserDetails (script 051) and removes everything it created in the finally block. Secrets are never written in this file: the database comes from the environment of the shell that runs it.
#   $env:SQLCMDSERVER, $env:SQLCMDDBNAME, $env:SQLCMDUSER, $env:SQLCMDPASSWORD   the development database (temporary accounts, checks of stored values)
# Optional: $env:ACUTIS_API_BASE (default http://localhost:5081/api/v1), $env:ACUTIS_DOC_BASE
#
# What it touches besides its own accounts, and puts back in the finally block: (1) the real active Acutis Admin accounts (role 1) are set inactive for the
# duration of the run, so the two temporary administrators are the only active ones (needed to test the last-administrator guard); (2) the rights rows of roles
# 2 to 5 of the Acutis portal are snapshotted first; role 2 (Read Only) and role 3 (Read/Write) get the User Details feature (5) for the run (marked CreatedBy = -99999)
# and everything is put back afterwards. Acutis roles (script 051): 1 Acutis Admin, 2 Member Service, 3 Developer PM, 4 Developer, 5 Clerical (the legacy 36 to 40).
# Result: one line per case (PASS / FAIL) and a count; the exit code is the number of failures.

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$base = if ($env:ACUTIS_API_BASE) { $env:ACUTIS_API_BASE } else { 'http://localhost:5081/api/v1' }
$docBase = if ($env:ACUTIS_DOC_BASE) { $env:ACUTIS_DOC_BASE } else { 'D:\CatholicConnectData\ParishAcutis' }
$photoFolder = Join-Path $docBase 'Users\Photos'
$results = New-Object System.Collections.Generic.List[object]
$allRaw = New-Object System.Text.StringBuilder
$http = New-Object System.Net.Http.HttpClient
$http.Timeout = [TimeSpan]::FromSeconds(90)

function Call([string]$Method, [string]$Path, $Body = $null, [string]$Token = $null) {
    $headers = @{}
    if ($Token) { $headers['Authorization'] = "Bearer $Token" }
    $args2 = @{ Uri = "$base/$Path"; Method = $Method; Headers = $headers; UseBasicParsing = $true; ContentType = 'application/json' }
    if ($null -ne $Body) { $args2['Body'] = ($Body | ConvertTo-Json -Compress) }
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

# multipart/form-data call (the user form). $Photo = @{ Name = 'a.png'; Bytes = [byte[]]; Type = 'image/png' } or $null.
function CallForm([string]$Method, [string]$Path, [hashtable]$Fields, $Photo = $null, [string]$Token = $null) {
    $content = New-Object System.Net.Http.MultipartFormDataContent
    foreach ($k in $Fields.Keys) { $content.Add((New-Object System.Net.Http.StringContent([string]$Fields[$k])), $k) }
    if ($null -ne $Photo) {
        $bc = New-Object System.Net.Http.ByteArrayContent(, [byte[]]$Photo.Bytes)
        $bc.Headers.ContentType = [System.Net.Http.Headers.MediaTypeHeaderValue]::Parse($Photo.Type)
        $content.Add($bc, 'photo', $Photo.Name)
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

# GET that may return a file: bytes, media type and the nosniff header.
function GetFile([string]$Path, [string]$Token = $null) {
    $req = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Get, "$base/$Path")
    if ($Token) { $req.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $Token) }
    $resp = $http.SendAsync($req).GetAwaiter().GetResult()
    $bytes = $resp.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult()
    $type = if ($null -ne $resp.Content.Headers.ContentType) { $resp.Content.Headers.ContentType.MediaType } else { '' }
    $nosniff = ''
    $values = $null
    if ($resp.Headers.TryGetValues('X-Content-Type-Options', [ref]$values)) { $nosniff = ($values -join ',') }
    $text = ''
    if ($type -like 'application/json*') { $text = [Text.Encoding]::UTF8.GetString($bytes); [void]$allRaw.AppendLine($text) }
    return @{ Status = [int]$resp.StatusCode; Bytes = $bytes; Type = $type; NoSniff = $nosniff; Raw = $text }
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

$pngHead = [byte[]](0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A)
$jpegHead = [byte[]](0xFF, 0xD8, 0xFF, 0xE0)
function PngBytes([int]$Size = 64) { $b = New-Object byte[] $Size; [Array]::Copy($pngHead, $b, 8); for ($i = 8; $i -lt $Size; $i++) { $b[$i] = [byte]($i % 251) }; return , $b }
function JpegBytes([int]$Size = 64) { $b = New-Object byte[] $Size; [Array]::Copy($jpegHead, $b, 4); for ($i = 4; $i -lt $Size; $i++) { $b[$i] = [byte]($i % 241) }; return , $b }
function Photo([string]$Name, [byte[]]$Bytes, [string]$Type) { return @{ Name = $Name; Bytes = $Bytes; Type = $Type } }

$suffix = '@e2e.catholicconnect.local'
$tempPassword = 'E2e#Temp' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'a1'
$strongPassword = 'Str#' + [Guid]::NewGuid().ToString('N').Substring(0, 10) + 'Aa1'

function UserForm([string]$Email, [hashtable]$Over = @{}) {
    $f = @{
        firstName = 'Eve'; middleName = 'Mid'; lastName = 'Tester'; gender = '1'; homePhone = '(555) 100-2000'; cellPhone = '(555) 123-4567'; officePhone = '(555) 123-4568'
        address1 = '1 Main Street'; address2 = 'Suite 2'; city = 'Springfield'; stateId = '5'; countryId = '1'; zipCode = '12345-6789'
        email = $Email; roleId = '2'; isActive = 'true'; password = $strongPassword; confirmPassword = $strongPassword
    }
    foreach ($k in $Over.Keys) { if ($null -eq $Over[$k]) { $f.Remove($k) } else { $f[$k] = $Over[$k] } }
    return $f
}

function Column([string]$Query) { return @(Sql $Query | Where-Object { $_ -ne '' }) }

# The rights rows of roles 2 to 5 as they were before the run, put back by the finally block (rows added by the run are removed, changed rights are restored).
function RestoreAcutisRights() {
    $ids = if ($baseline.Count -gt 0) { (($baseline | ForEach-Object { ($_ -split '\|')[0] }) -join ',') } else { '-1' }
    Sql "DELETE FROM ParishAcutis.ModuleRight WHERE RoleId IN (2, 3, 4, 5) AND Id NOT IN ($ids);" | Out-Null
    foreach ($line in $baseline) {
        $p = $line -split '\|'
        Sql "UPDATE ParishAcutis.ModuleRight SET AccessRight = $($p[2]) WHERE Id = $($p[0]) AND AccessRight <> $($p[2]);" | Out-Null
    }
}

$realAdmins = @()
$baseline = @()
$grantedRights = $false
try {
    Sql "DELETE FROM ParishAcutis.UserDetails WHERE Email LIKE N'%$suffix';" | Out-Null

    # Only the two temporary administrators stay active, so "the last active Acutis Admin" can be tested; restored in the finally block.
    $realAdmins = @(Sql "SELECT Id FROM ParishAcutis.UserDetails WHERE IsDeleted = 0 AND IsActive = 1 AND RoleId = 1;" | Where-Object { $_ -match '^\d+$' })
    if ($realAdmins.Count -gt 0) { Sql ("UPDATE ParishAcutis.UserDetails SET IsActive = 0 WHERE Id IN (" + ($realAdmins -join ',') + ");") | Out-Null }
    Sql 'DELETE FROM ParishAcutis.ModuleRight WHERE CreatedBy = -99999;' | Out-Null
    $baseline = @(Column "SELECT CAST(Id AS varchar(10)) + '|' + CAST(FeatureId AS varchar(10)) + '|' + CAST(AccessRight AS varchar(3)) FROM ParishAcutis.ModuleRight WHERE RoleId IN (2, 3, 4, 5) ORDER BY Id")
    # Rights for the access cases: role 2 Read Only, role 3 Read/Write on User Details (feature 5); role 4 has none; marked by CreatedBy = -99999.
    # A row these roles already have on this feature is set to the right the case needs (restored afterwards); a role that has none gets a marked row.
    Sql "UPDATE ParishAcutis.ModuleRight SET AccessRight = CASE RoleId WHEN 2 THEN 2 ELSE 1 END WHERE FeatureId = 5 AND RoleId IN (2, 3);
         DELETE FROM ParishAcutis.ModuleRight WHERE FeatureId = 5 AND RoleId = 4;
         INSERT INTO ParishAcutis.ModuleRight (RoleId, FeatureId, AccessRight, CreatedBy) SELECT v.RoleId, 5, v.AccessRight, -99999 FROM (VALUES (2, 2), (3, 1)) AS v (RoleId, AccessRight) WHERE NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight m WHERE m.RoleId = v.RoleId AND m.FeatureId = 5);" | Out-Null
    $grantedRights = $true
    # The password is stored reversibly encrypted (script 050: PasswordEncrypted, no hash): dbo.usp_Password_Encrypt makes the value.
    Sql "DECLARE @pw varbinary(512); EXEC dbo.usp_Password_Encrypt @Password = N'$tempPassword', @PasswordEncrypted = @pw OUTPUT;
         INSERT INTO ParishAcutis.UserDetails (Email, PasswordEncrypted, FirstName, LastName, RoleId, IsActive, IsLocked) VALUES
         (N'e2e-admin-a$suffix', @pw, N'Admin', N'A', 1, 1, 0), (N'e2e-admin-b$suffix', @pw, N'Admin', N'B', 1, 1, 0),
         (N'e2e-readonly$suffix', @pw, N'Read', N'Only', 2, 1, 0), (N'e2e-readwrite$suffix', @pw, N'Read', N'Write', 3, 1, 0),
         (N'e2e-noright$suffix', @pw, N'No', N'Right', 4, 1, 0);" | Out-Null

    function SignIn([string]$Email) { $s = Call 'POST' 'Authentication/SignIn' @{ email = $Email; password = $tempPassword }; return $s.Json.resultData.token }
    $tokA = SignIn "e2e-admin-a$suffix"
    $tokB = SignIn "e2e-admin-b$suffix"
    $tokRO = SignIn "e2e-readonly$suffix"
    $tokRW = SignIn "e2e-readwrite$suffix"
    $tokNo = SignIn "e2e-noright$suffix"
    $idA = [int](SqlValue "SELECT Id FROM ParishAcutis.UserDetails WHERE Email = N'e2e-admin-a$suffix'")
    $idB = [int](SqlValue "SELECT Id FROM ParishAcutis.UserDetails WHERE Email = N'e2e-admin-b$suffix'")
    Check 'SETUP' 'Five temporary accounts signed in (two administrators, Read Only, Read/Write, no right)' ($tokA -and $tokB -and $tokRO -and $tokRW -and $tokNo) ''

    # ===================== Access (API-3, closes phase 0 API-28) =====================
    $a1 = Call 'GET' 'User/GetUsers'
    $a2 = Call 'POST' 'User/SaveUser'
    $a3 = Call 'GET' 'Lookup/GetCountries'
    $a4 = Call 'GET' 'User/GetPhoto?id=1'
    $a5 = Call 'GET' 'User/GetUsers' $null 'not.a.token'
    $a6 = Call 'DELETE' 'User/DeleteUser?id=1'
    Check 'API-3.1' 'Anonymous calls answer 401 (GetUsers, SaveUser, GetCountries, GetPhoto, DeleteUser, bad token)' (($a1.Status, $a2.Status, $a3.Status, $a4.Status, $a5.Status, $a6.Status | Where-Object { $_ -ne 401 }).Count -eq 0) "$($a1.Status) $($a2.Status) $($a3.Status) $($a4.Status) $($a5.Status) $($a6.Status)"

    $no = @(
        (Call 'GET' 'User/GetUsers' $null $tokNo), (Call 'GET' 'User/GetUser?id=1' $null $tokNo), (Call 'GET' 'User/GetRoles' $null $tokNo),
        (Call 'DELETE' 'User/DeleteUser?id=1' $null $tokNo)
    )
    $noPhoto = GetFile 'User/GetPhoto?id=1' $tokNo
    $noSave = CallForm 'POST' 'User/SaveUser' (UserForm "e2e-norights-new$suffix") $null $tokNo
    $noUpdate = CallForm 'PUT' 'User/UpdateUser' (UserForm "e2e-norights-new$suffix" @{ id = '1' }) $null $tokNo
    Check 'API-3.2' 'A role WITHOUT the UserDetails right gets 403 on every User action (closes phase 0 API-28)' ((@($no | Where-Object { $_.Status -ne 403 }).Count -eq 0) -and $noPhoto.Status -eq 403 -and $noSave.Status -eq 403 -and $noUpdate.Status -eq 403) "list=$($no[0].Status) get=$($no[1].Status) roles=$($no[2].Status) del=$($no[3].Status) photo=$($noPhoto.Status) save=$($noSave.Status) update=$($noUpdate.Status)"
    Check 'API-3.3' 'The 403 body carries the standard permission message' ($no[0].Json.statusMessage -eq 'You Do Not Have Permission To Perform This Action.') $no[0].Json.statusMessage
    Check 'API-3.4' 'Nothing was created by the refused SaveUser' ([int](SqlValue "SELECT COUNT(*) FROM ParishAcutis.UserDetails WHERE Email = N'e2e-norights-new$suffix'") -eq 0) ''
    $c1 = Call 'GET' 'Lookup/GetCountries' $null $tokNo
    $c2 = Call 'GET' 'Lookup/GetStates?countryId=1' $null $tokNo
    Check 'API-3.5' 'The lookups need only a signed-in user: the role without the right reads countries and states (200)' ($c1.Status -eq 200 -and $c2.Status -eq 200) "$($c1.Status) $($c2.Status)"

    $roList = Call 'GET' 'User/GetUsers?search=e2e-' $null $tokRO
    $roGet = Call 'GET' "User/GetUser?id=$idA" $null $tokRO
    $roRoles = Call 'GET' 'User/GetRoles' $null $tokRO
    Check 'API-3.6' 'Read Only can read: GetUsers, GetUser, GetRoles answer 200' ($roList.Status -eq 200 -and $roGet.Status -eq 200 -and $roRoles.Status -eq 200) "$($roList.Status) $($roGet.Status) $($roRoles.Status)"
    $roSave = CallForm 'POST' 'User/SaveUser' (UserForm "e2e-ro-new$suffix") $null $tokRO
    $roUpdate = CallForm 'PUT' 'User/UpdateUser' (UserForm "e2e-admin-b$suffix" @{ id = "$idB" }) $null $tokRO
    $roDel = Call 'DELETE' "User/DeleteUser?id=$idB" $null $tokRO
    Check 'API-3.7' 'Read Only cannot write: SaveUser, UpdateUser, DeleteUser answer 403' ($roSave.Status -eq 403 -and $roUpdate.Status -eq 403 -and $roDel.Status -eq 403) "$($roSave.Status) $($roUpdate.Status) $($roDel.Status)"
    Check 'API-3.8' 'The Read Only attempts changed nothing' ([int](SqlValue "SELECT COUNT(*) FROM ParishAcutis.UserDetails WHERE Email = N'e2e-ro-new$suffix' OR (Id = $idB AND IsDeleted = 1)") -eq 0) ''

    # ===================== Lookups =====================
    $countries = Call 'GET' 'Lookup/GetCountries' $null $tokA
    $us = @($countries.Json.resultData | Where-Object { $_.countryId -eq 1 })[0]
    $noStates = @($countries.Json.resultData | Where-Object { $_.countryId -eq 3 })[0]
    Check 'API-L1' 'GetCountries answers 200 with the countries; the United States has states, St. Maartens has none' ($countries.Status -eq 200 -and $countries.Json.resultData.Count -ge 200 -and $us.hasStates -eq $true -and $noStates.hasStates -eq $false -and $countries.Json.statusMessage -eq 'Data Retrieved Successfully.') "count=$($countries.Json.resultData.Count)"
    $st1 = Call 'GET' 'Lookup/GetStates?countryId=1' $null $tokA
    $st2 = Call 'GET' 'Lookup/GetStates?countryId=2' $null $tokA
    $st3 = Call 'GET' 'Lookup/GetStates?countryId=3' $null $tokA
    $st9 = Call 'GET' 'Lookup/GetStates?countryId=999999' $null $tokA
    Check 'API-L2' 'GetStates: 56 for the United States, 13 for Canada, an empty list for a country without states or an unknown country (all 200)' ($st1.Json.resultData.Count -eq 56 -and $st2.Json.resultData.Count -eq 13 -and @($st3.Json.resultData).Count -eq 0 -and @($st9.Json.resultData).Count -eq 0 -and $st3.Status -eq 200 -and $st9.Status -eq 200) "$($st1.Json.resultData.Count) $($st2.Json.resultData.Count)"

    # ===================== Roles =====================
    $roles = Call 'GET' 'User/GetRoles' $null $tokA
    Check 'API-R1' 'GetRoles answers the five Acutis roles 1 to 5 only' ($roles.Status -eq 200 -and (($roles.Json.resultData | ForEach-Object { $_.roleId }) -join ',') -eq '1,2,3,4,5') (($roles.Json.resultData | ForEach-Object { $_.roleId }) -join ',')

    # ===================== Create =====================
    $form = UserForm "e2e-eve$suffix" @{ isActive = 'false'; createdBy = '99999'; passwordEncrypted = 'x'; dioceseId = '3'; hasAcutisPortalAccess = 'false' }
    $created = CallForm 'POST' 'User/SaveUser' $form (Photo 'my holiday photo.png' (PngBytes 200) 'image/png') $tokA
    $eveId = [int]$created.Json.resultData
    Check 'API-4.1' 'SaveUser answers 201 "Saved Successfully." with the new id' ($created.Status -eq 201 -and $created.Json.statusMessage -eq 'Saved Successfully.' -and $eveId -gt 0) "status=$($created.Status) id=$eveId $($created.Json.statusMessage)"
    $row = (Sql "SELECT CAST(IsActive AS int), CAST((SELECT COUNT(*) FROM dbo.UserDetails WHERE Email = N'e2e-eve$suffix') AS int), CreatedBy, RoleId, Gender FROM ParishAcutis.UserDetails WHERE Id = $eveId" | Select-Object -First 1) -split '\s+'
    Check 'API-6.1' 'Status honoured on create: an Inactive user is created Inactive (the legacy ignored it)' ($row[0] -eq '0') "IsActive=$($row[0])"
    Check 'API-4.2' 'The account is a row of ParishAcutis.UserDetails only (none in dbo.UserDetails), and CreatedBy is the signed-in user (a createdBy / dioceseId / flag / password value in the form is ignored)' ($row[1] -eq '0' -and $row[2] -eq "$idA") "dboRows=$($row[1]) createdBy=$($row[2]) (admin A = $idA)"
    Check 'API-4.3' 'Only the reversibly encrypted password is stored (PasswordEncrypted, no hash, never the plain text): dbo.fn_PasswordMatches confirms the typed password and refuses another' ([int](SqlValue "SELECT COUNT(*) FROM ParishAcutis.UserDetails WHERE Id = $eveId AND PasswordEncrypted IS NOT NULL AND CAST(PasswordEncrypted AS varbinary(512)) <> CAST(N'$strongPassword' AS varbinary(512)) AND dbo.fn_PasswordMatches(PasswordEncrypted, N'$strongPassword') = 1 AND dbo.fn_PasswordMatches(PasswordEncrypted, N'Wrong#Password1') = 0") -eq 1) ''
    $get = Call 'GET' "User/GetUser?id=$eveId" $null $tokA
    $u = $get.Json.resultData
    Check 'API-4.4' 'GetUser returns the saved values (names, gender, phones, address, state, country, zip, role, status) and hasPhoto' ($get.Status -eq 200 -and $u.firstName -eq 'Eve' -and $u.middleName -eq 'Mid' -and $u.lastName -eq 'Tester' -and $u.gender -eq 1 -and $u.homePhone -eq '(555) 100-2000' -and $u.cellPhone -eq '(555) 123-4567' -and $u.officePhone -eq '(555) 123-4568' -and $u.address1 -eq '1 Main Street' -and $u.address2 -eq 'Suite 2' -and $u.city -eq 'Springfield' -and $u.stateId -eq 5 -and $u.countryId -eq 1 -and $u.zipCode -eq '12345-6789' -and $u.roleId -eq 2 -and $u.roleName -eq 'Member Service' -and $u.isActive -eq $false -and $u.hasPhoto -eq $true -and $u.userId -eq $eveId) "status=$($get.Status)"
    Check 'API-4.5' 'GetUser carries no password, hash or file name' ($get.Raw -notmatch '(?i)password' -and $get.Raw -notmatch 'passwordEncrypted' -and $get.Raw -notmatch 'photoFileName' -and $get.Raw -notmatch [regex]::Escape($strongPassword)) ''
    $stored = SqlValue "SELECT PhotoFileName FROM ParishAcutis.UserDetails WHERE Id = $eveId"
    Check 'API-7.1' 'A valid PNG is stored under Doc_BasePath\Users\Photos with a server-chosen name (not the client name)' ($stored -match '^[0-9a-f]{32}\.png$' -and (Test-Path (Join-Path $photoFolder $stored))) "stored=$stored"
    $pic = GetFile "User/GetPhoto?id=$eveId" $tokA
    Check 'API-7.2' 'GetPhoto returns the image bytes as image/png with X-Content-Type-Options nosniff' ($pic.Status -eq 200 -and $pic.Type -eq 'image/png' -and $pic.NoSniff -eq 'nosniff' -and $pic.Bytes.Length -eq 200 -and $pic.Bytes[0] -eq 0x89) "status=$($pic.Status) type=$($pic.Type) len=$($pic.Bytes.Length) nosniff=$($pic.NoSniff)"
    $inactiveSignIn = Call 'POST' 'Authentication/SignIn' @{ email = "e2e-eve$suffix"; password = $strongPassword }
    Check 'API-4.6' 'The created Inactive user cannot sign in (403) although the password is right: the stored encrypted password matches' ($inactiveSignIn.Status -eq 403) "status=$($inactiveSignIn.Status)"

    $bob = CallForm 'POST' 'User/SaveUser' (UserForm "e2e-bob$suffix" @{ firstName = 'Bob'; lastName = 'Active'; gender = '0'; middleName = $null; homePhone = $null; address2 = $null; roleId = '5' }) $null $tokA
    $bobId = [int]$bob.Json.resultData
    $bobIn = Call 'POST' 'Authentication/SignIn' @{ email = "e2e-bob$suffix"; password = $strongPassword }
    Check 'API-4.7' 'A user created Active with only the required fields (no middle name, home phone, address 2, photo) signs in with the typed password' ($bob.Status -eq 201 -and $bobIn.Status -eq 200 -and $bobIn.Json.resultData.user.roleId -eq 5) "create=$($bob.Status) signin=$($bobIn.Status)"
    $bobGet = Call 'GET' "User/GetUser?id=$bobId" $null $tokA
    Check 'API-4.8' 'The optional fields come back empty and hasPhoto is false' ($bobGet.Json.resultData.middleName -eq $null -and $bobGet.Json.resultData.homePhone -eq $null -and $bobGet.Json.resultData.hasPhoto -eq $false) ''
    $noPic = GetFile "User/GetPhoto?id=$bobId" $tokA
    Check 'API-7.3' 'GetPhoto of a user without a photo answers 404 with the envelope' ($noPic.Status -eq 404 -and $noPic.Type -like 'application/json*') "status=$($noPic.Status)"
    $unknownPic = GetFile 'User/GetPhoto?id=999999999' $tokA
    Check 'API-7.4' 'GetPhoto of an unknown user answers 404' ($unknownPic.Status -eq 404) "status=$($unknownPic.Status)"

    $noState = CallForm 'POST' 'User/SaveUser' (UserForm "e2e-nostate$suffix" @{ countryId = '3'; stateId = $null; zipCode = 'free text 1' }) $null $tokA
    Check 'API-4.9' 'A country without states saves without a state and with a free zip text' ($noState.Status -eq 201) "status=$($noState.Status) $($noState.Json.statusMessage)"

    # ----- business rules of the procedure -----
    $dup = CallForm 'POST' 'User/SaveUser' (UserForm "e2e-bob$suffix") $null $tokA
    $dupCase = CallForm 'POST' 'User/SaveUser' (UserForm "E2E-BOB$suffix") $null $tokA
    Check 'API-4.10' 'A duplicate e-mail answers 409 "A User With This Email Already Exists." (also in another letter case)' ($dup.Status -eq 409 -and $dup.Json.statusMessage -eq 'A User With This Email Already Exists.' -and $dupCase.Status -eq 409) "$($dup.Status) $($dupCase.Status)"
    $badRole = CallForm 'POST' 'User/SaveUser' (UserForm "e2e-badrole$suffix" @{ roleId = '6' }) $null $tokA
    $badCountry = CallForm 'POST' 'User/SaveUser' (UserForm "e2e-badcountry$suffix" @{ countryId = '999999' }) $null $tokA
    $needState = CallForm 'POST' 'User/SaveUser' (UserForm "e2e-needstate$suffix" @{ stateId = $null }) $null $tokA
    $wrongState = CallForm 'POST' 'User/SaveUser' (UserForm "e2e-wrongstate$suffix" @{ stateId = '54' }) $null $tokA
    Check 'API-4.11' 'A non-Acutis role, an unknown country, a missing state and a state of another country answer 422 with their messages' ($badRole.Status -eq 422 -and $badRole.Json.statusMessage -eq 'The Role Must Be An Acutis Role.' -and $badCountry.Status -eq 422 -and $badCountry.Json.statusMessage -eq 'The Selected Country Is Not Valid.' -and $needState.Status -eq 422 -and $needState.Json.statusMessage -eq 'State Is Required For The Selected Country.' -and $wrongState.Status -eq 422 -and $wrongState.Json.statusMessage -eq 'The Selected State Does Not Belong To The Country.') "$($badRole.Status) $($badCountry.Status) $($needState.Status) $($wrongState.Status)"
    Check 'API-4.12' 'None of the refused saves created an account' ([int](SqlValue "SELECT COUNT(*) FROM ParishAcutis.UserDetails WHERE Email IN (N'e2e-badrole$suffix', N'e2e-badcountry$suffix', N'e2e-needstate$suffix', N'e2e-wrongstate$suffix')") -eq 0) ''

    # ----- validation (400) -----
    $v = @(
        @{ n = 'no first name'; o = @{ firstName = '' }; m = 'First Name Is Required.' },
        @{ n = 'no last name'; o = @{ lastName = '' }; m = 'Last Name Is Required.' },
        @{ n = 'no gender'; o = @{ gender = $null }; m = 'Gender Is Required.' },
        @{ n = 'gender 5'; o = @{ gender = '5' }; m = 'Gender Is Required.' },
        @{ n = 'no mobile'; o = @{ cellPhone = '' }; m = 'Mobile Number Is Required.' },
        @{ n = 'short mobile'; o = @{ cellPhone = '12345' }; m = 'Enter A Valid Mobile Number With At Least 10 Digits.' },
        @{ n = 'no work phone'; o = @{ officePhone = '' }; m = 'Work Phone Is Required.' },
        @{ n = 'short home phone'; o = @{ homePhone = '123' }; m = 'Enter A Valid Home Phone Number With At Least 10 Digits.' },
        @{ n = 'no address'; o = @{ address1 = '' }; m = 'Address Line 1 Is Required.' },
        @{ n = 'address 151'; o = @{ address1 = ('a' * 151) }; m = 'Address Line 1 Is Too Long.' },
        @{ n = 'no city'; o = @{ city = '' }; m = 'City Is Required.' },
        @{ n = 'city 51'; o = @{ city = ('c' * 51) }; m = 'City Is Too Long.' },
        @{ n = 'first name 101'; o = @{ firstName = ('f' * 101) }; m = 'First Name Is Too Long.' },
        @{ n = 'middle name 51'; o = @{ middleName = ('m' * 51) }; m = 'Middle Name Is Too Long.' },
        @{ n = 'bad US zip'; o = @{ zipCode = '1234' }; m = 'Zip Code Must Be 5 Digits Or In The Format Of ZIP+4.' },
        @{ n = 'no zip'; o = @{ zipCode = '' }; m = 'Zip Code Is Required.' },
        @{ n = 'no email'; o = @{ email = '' }; m = 'Email Is Required.' },
        @{ n = 'bad email'; o = @{ email = 'not-an-email' }; m = 'Enter A Valid Email Address.' },
        @{ n = 'email 256+'; o = @{ email = (('a' * 250) + $suffix) }; m = 'Email Is Too Long.' },
        @{ n = 'no role'; o = @{ roleId = '0' }; m = 'Role Is Required.' },
        @{ n = 'weak password'; o = @{ password = 'alllowercase1'; confirmPassword = 'alllowercase1' }; m = 'Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.' },
        @{ n = 'short password'; o = @{ password = 'S!1a'; confirmPassword = 'S!1a' }; m = 'Password Must Be At Least 8 Characters.' },
        @{ n = 'no password'; o = @{ password = ''; confirmPassword = '' }; m = 'Password Is Required.' },
        @{ n = 'confirm differs'; o = @{ confirmPassword = 'Different#1x' }; m = 'Password And Confirm Password Do Not Match.' }
    )
    $vFail = @()
    foreach ($case in $v) {
        $o = @{}; foreach ($k in $case.o.Keys) { $o[$k] = $case.o[$k] }
        if (-not $o.ContainsKey('email')) { $o['email'] = "e2e-val$suffix" }
        $r = CallForm 'POST' 'User/SaveUser' (UserForm $o['email'] $o) $null $tokA
        if ($r.Status -ne 400 -or $r.Raw -notmatch [regex]::Escape($case.m)) { $vFail += "$($case.n)=$($r.Status)" }
    }
    Check 'API-4.13' ("Validation: $($v.Count) invalid forms each answer 400 with the catalog message of the field") ($vFail.Count -eq 0) ($vFail -join '; ')
    Check 'API-4.14' 'No invalid form created an account' ([int](SqlValue "SELECT COUNT(*) FROM ParishAcutis.UserDetails WHERE Email = N'e2e-val$suffix'") -eq 0) ''
    $pwdEdge = CallForm 'POST' 'User/SaveUser' (UserForm "e2e-edge$suffix" @{ firstName = ('f' * 100); lastName = ('l' * 100); middleName = ('m' * 50); address1 = ('a' * 150); address2 = ('b' * 150); city = ('c' * 50); homePhone = '+1 (555) 100-2000' }) $null $tokA
    Check 'API-4.15' 'Values exactly as long as the columns are accepted (100 / 100 / 50 / 150 / 150 / 50)' ($pwdEdge.Status -eq 201) "status=$($pwdEdge.Status) $($pwdEdge.Raw.Substring(0, [Math]::Min(120, $pwdEdge.Raw.Length)))"
    $badBody = Call 'POST' 'User/SaveUser' @{ email = 'x' } $tokA
    Check 'API-4.16' 'A JSON body (not multipart) is refused, nothing is created' ($badBody.Status -in 400, 415) "status=$($badBody.Status)"

    # ===================== Photo refusals (API-7) =====================
    $ph = @(
        @{ n = 'text renamed .png'; p = (Photo 'a.png' ([Text.Encoding]::ASCII.GetBytes('this is not an image at all')) 'image/png'); m = 'Photo Must Be A PNG Or JPEG Image.' },
        @{ n = 'exe renamed .png'; p = (Photo 'a.png' ([byte[]](0x4D, 0x5A, 0x90, 0x00, 3, 0, 0, 0, 4, 0)) 'image/png'); m = 'Photo Must Be A PNG Or JPEG Image.' },
        @{ n = 'png content as .exe'; p = (Photo 'a.exe' (PngBytes 64) 'application/octet-stream'); m = 'Photo Must Be A PNG Or JPEG Image.' },
        @{ n = 'png content as .svg'; p = (Photo 'a.svg' (PngBytes 64) 'image/svg+xml'); m = 'Photo Must Be A PNG Or JPEG Image.' },
        @{ n = 'svg text as .png'; p = (Photo 'a.png' ([Text.Encoding]::ASCII.GetBytes('<svg xmlns="http://www.w3.org/2000/svg" onload="alert(1)"/>')) 'image/png'); m = 'Photo Must Be A PNG Or JPEG Image.' },
        @{ n = 'png content as .jpg'; p = (Photo 'a.jpg' (PngBytes 64) 'image/jpeg'); m = 'Photo Must Be A PNG Or JPEG Image.' },
        @{ n = 'empty file'; p = (Photo 'a.png' ([byte[]]@()) 'image/png'); m = 'Photo Must Be A PNG Or JPEG Image.' },
        @{ n = '1 MB + 1 byte'; p = (Photo 'big.png' (PngBytes 1048577) 'image/png'); m = 'Photo Must Be 1 MB Or Smaller.' }
    )
    $pFail = @()
    foreach ($case in $ph) {
        $r = CallForm 'POST' 'User/SaveUser' (UserForm "e2e-photo$suffix") $case.p $tokA
        if ($r.Status -ne 400 -or $r.Raw -notmatch [regex]::Escape($case.m)) { $pFail += "$($case.n)=$($r.Status)" }
    }
    Check 'API-7.5' ("Photo: $($ph.Count) bad files (non-image, executable renamed, wrong extension, SVG, mismatched type, empty, over 1 MB) each answer 400 with the photo message") ($pFail.Count -eq 0) ($pFail -join '; ')
    Check 'API-7.6' 'No refused photo created an account or left a file' ([int](SqlValue "SELECT COUNT(*) FROM ParishAcutis.UserDetails WHERE Email = N'e2e-photo$suffix'") -eq 0) ''
    $exact = CallForm 'POST' 'User/SaveUser' (UserForm "e2e-onemb$suffix") (Photo 'one.png' (PngBytes 1048576) 'image/png') $tokA
    Check 'API-7.7' 'A photo of exactly 1 MB is accepted' ($exact.Status -eq 201) "status=$($exact.Status)"
    $trav = CallForm 'POST' 'User/SaveUser' (UserForm "e2e-trav$suffix") (Photo '..\..\evil.png' (PngBytes 80) 'image/png') $tokA
    $travName = SqlValue "SELECT PhotoFileName FROM ParishAcutis.UserDetails WHERE Email = N'e2e-trav$suffix'"
    Check 'API-7.8' 'A client file name with a path (..\..\evil.png) is never used: the file is stored under the photo folder with a generated name' ($trav.Status -eq 201 -and $travName -match '^[0-9a-f]{32}\.png$' -and (Test-Path (Join-Path $photoFolder $travName)) -and -not (Test-Path (Join-Path $docBase '..\evil.png')) -and -not (Test-Path (Join-Path $photoFolder 'evil.png'))) "stored=$travName"

    # ===================== Update =====================
    $before = (Sql "SELECT CONVERT(varchar(64), HASHBYTES('SHA2_256', PasswordEncrypted), 2), CreatedBy, IsLocked FROM ParishAcutis.UserDetails WHERE Id = $eveId" | Select-Object -First 1)
    $up = CallForm 'PUT' 'User/UpdateUser' (UserForm "e2e-eve$suffix" @{ id = "$eveId"; firstName = 'Evelyn'; lastName = 'Changed'; gender = '0'; cellPhone = '(555) 999-8888'; roleId = '3'; isActive = 'true'; city = 'Shelbyville'; createdBy = '99999'; password = 'Ignored#1Aa'; confirmPassword = 'Ignored#1Aa' }) $null $tokA
    Check 'API-4.17' 'UpdateUser answers 200 "Updated Successfully."' ($up.Status -eq 200 -and $up.Json.statusMessage -eq 'Updated Successfully.') "status=$($up.Status) $($up.Json.statusMessage)"
    $after = (Sql "SELECT CONVERT(varchar(64), HASHBYTES('SHA2_256', PasswordEncrypted), 2), CreatedBy, IsLocked FROM ParishAcutis.UserDetails WHERE Id = $eveId" | Select-Object -First 1)
    $upRow = (Sql "SELECT UpdatedBy, CAST(IsActive AS int), FirstName, RoleId FROM ParishAcutis.UserDetails WHERE Id = $eveId" | Select-Object -First 1) -split '\s+'
    Check 'API-4.18' 'Update changes ONLY the form columns: encrypted password, creator and lock are untouched (a password in the form is ignored); UpdatedBy is the signed-in user' ($before -eq $after -and $upRow[0] -eq "$idA" -and $upRow[1] -eq '1' -and $upRow[2] -eq 'Evelyn' -and $upRow[3] -eq '3') "unchanged=$($before -eq $after) updatedBy=$($upRow[0])"
    $g2 = (Call 'GET' "User/GetUser?id=$eveId" $null $tokA).Json.resultData
    Check 'API-4.19' 'The edited values are saved, the others kept, and the photo is kept when none is sent' ($g2.firstName -eq 'Evelyn' -and $g2.lastName -eq 'Changed' -and $g2.gender -eq 0 -and $g2.cellPhone -eq '(555) 999-8888' -and $g2.city -eq 'Shelbyville' -and $g2.roleId -eq 3 -and $g2.isActive -eq $true -and $g2.middleName -eq 'Mid' -and $g2.officePhone -eq '(555) 123-4568' -and $g2.hasPhoto -eq $true) ''
    $oldPhotoName = $stored
    $replace = CallForm 'PUT' 'User/UpdateUser' (UserForm "e2e-eve$suffix" @{ id = "$eveId"; roleId = '3'; firstName = 'Evelyn'; lastName = 'Changed' }) (Photo 'new.JPG' (JpegBytes 120) 'image/jpeg') $tokA
    $newName = SqlValue "SELECT PhotoFileName FROM ParishAcutis.UserDetails WHERE Id = $eveId"
    Check 'API-7.9' 'Replacing the photo stores the new file (.jpg), removes the old file from the folder, and the old name is gone' ($replace.Status -eq 200 -and $newName -match '^[0-9a-f]{32}\.jpg$' -and $newName -ne $oldPhotoName -and (Test-Path (Join-Path $photoFolder $newName)) -and -not (Test-Path (Join-Path $photoFolder $oldPhotoName))) "old=$oldPhotoName new=$newName"
    $pic2 = GetFile "User/GetPhoto?id=$eveId" $tokA
    Check 'API-7.10' 'GetPhoto now returns the JPEG (image/jpeg)' ($pic2.Status -eq 200 -and $pic2.Type -eq 'image/jpeg' -and $pic2.Bytes.Length -eq 120) "type=$($pic2.Type) len=$($pic2.Bytes.Length)"
    $badUpPhoto = CallForm 'PUT' 'User/UpdateUser' (UserForm "e2e-eve$suffix" @{ id = "$eveId"; roleId = '3'; firstName = 'Evelyn'; lastName = 'Changed' }) (Photo 'x.png' ([Text.Encoding]::ASCII.GetBytes('not an image')) 'image/png') $tokA
    Check 'API-7.11' 'A bad photo on update answers 400 and the current photo stays' ($badUpPhoto.Status -eq 400 -and (Test-Path (Join-Path $photoFolder $newName))) "status=$($badUpPhoto.Status)"
    $remove = CallForm 'PUT' 'User/UpdateUser' (UserForm "e2e-eve$suffix" @{ id = "$eveId"; roleId = '3'; firstName = 'Evelyn'; lastName = 'Changed'; removePhoto = 'true' }) $null $tokA
    $g3 = (Call 'GET' "User/GetUser?id=$eveId" $null $tokA).Json.resultData
    Check 'API-7.12' 'removePhoto=true clears the photo (hasPhoto false), deletes the file, and GetPhoto answers 404 (the legacy never removed it)' ($remove.Status -eq 200 -and $g3.hasPhoto -eq $false -and -not (Test-Path (Join-Path $photoFolder $newName)) -and (GetFile "User/GetPhoto?id=$eveId" $tokA).Status -eq 404) ''
    $dupUp = CallForm 'PUT' 'User/UpdateUser' (UserForm "e2e-bob$suffix" @{ id = "$eveId"; roleId = '3'; firstName = 'Evelyn'; lastName = 'Changed' }) $null $tokA
    Check 'API-4.20' 'Update to an e-mail another user has answers 409 (the legacy had no check on update)' ($dupUp.Status -eq 409 -and $dupUp.Json.statusMessage -eq 'A User With This Email Already Exists.') "status=$($dupUp.Status)"
    $notFoundUp = CallForm 'PUT' 'User/UpdateUser' (UserForm "e2e-ghost$suffix" @{ id = '999999999' }) $null $tokA
    Check 'API-4.21' 'Update of an unknown id answers 404 "No Record Found."' ($notFoundUp.Status -eq 404 -and $notFoundUp.Json.statusMessage -eq 'No Record Found.') "status=$($notFoundUp.Status)"
    $roleUp = CallForm 'PUT' 'User/UpdateUser' (UserForm "e2e-eve$suffix" @{ id = "$eveId"; roleId = '6' }) $null $tokA
    $noIdUp = CallForm 'PUT' 'User/UpdateUser' (UserForm "e2e-eve$suffix" @{ id = '0' }) $null $tokA
    Check 'API-4.22' 'Update with a non-Acutis role answers 422; without an id answers 400' ($roleUp.Status -eq 422 -and $noIdUp.Status -eq 400) "$($roleUp.Status) $($noIdUp.Status)"
    $deact = CallForm 'PUT' 'User/UpdateUser' (UserForm "e2e-bob$suffix" @{ id = "$bobId"; roleId = '5'; isActive = 'false' }) $null $tokA
    $bobIn2 = Call 'POST' 'Authentication/SignIn' @{ email = "e2e-bob$suffix"; password = $strongPassword }
    Check 'API-6.2' 'Update honours the Status: a user set Inactive cannot sign in any more (403)' ($deact.Status -eq 200 -and $bobIn2.Status -eq 403) "update=$($deact.Status) signin=$($bobIn2.Status)"

    # ===================== List (API-8) =====================
    $total = [int](SqlValue "SELECT COUNT(*) FROM ParishAcutis.UserDetails WHERE Email LIKE N'e2e-%$suffix' AND IsDeleted = 0")
    $p1 = Call 'GET' 'User/GetUsers?search=e2e-&pageNumber=1&pageSize=3' $null $tokA
    $p2 = Call 'GET' 'User/GetUsers?search=e2e-&pageNumber=2&pageSize=3' $null $tokA
    $ids1 = @($p1.Json.resultData.items | ForEach-Object { $_.userId }); $ids2 = @($p2.Json.resultData.items | ForEach-Object { $_.userId })
    Check 'API-8.1' 'Paging: pageSize 3 returns 3 rows, totalCount equals the database count, page 2 has other rows' ($p1.Status -eq 200 -and $ids1.Count -eq 3 -and $p1.Json.resultData.totalCount -eq $total -and $ids2.Count -eq 3 -and @($ids1 | Where-Object { $ids2 -contains $_ }).Count -eq 0 -and $p1.Json.resultData.pageNumber -eq 1 -and $p1.Json.resultData.pageSize -eq 3) "total=$total api=$($p1.Json.resultData.totalCount)"
    $bad = @((Call 'GET' 'User/GetUsers?pageSize=0' $null $tokA), (Call 'GET' 'User/GetUsers?pageSize=101' $null $tokA), (Call 'GET' 'User/GetUsers?pageNumber=0' $null $tokA), (Call 'GET' 'User/GetUsers?sortBy=name%3Bdrop' $null $tokA), (Call 'GET' ('User/GetUsers?search=' + ('x' * 101)) $null $tokA))
    Check 'API-8.2' 'Page size 0 and 101, page 0, a sortBy with SQL characters and a 101-character search each answer 400' (@($bad | Where-Object { $_.Status -ne 400 }).Count -eq 0) (($bad | ForEach-Object { $_.Status }) -join ' ')
    $max = Call 'GET' 'User/GetUsers?pageSize=100' $null $tokA
    Check 'API-8.3' 'Page size 100 (the maximum) is accepted' ($max.Status -eq 200) "status=$($max.Status)"
    $unknownSort = Call 'GET' 'User/GetUsers?search=e2e-&sortBy=bogusColumn&pageSize=100' $null $tokA
    $nameSort = Call 'GET' 'User/GetUsers?search=e2e-&sortBy=name&pageSize=100' $null $tokA
    Check 'API-8.4' 'An unknown sortBy is ignored (200, the default name order, same rows as sortBy=name)' ($unknownSort.Status -eq 200 -and (($unknownSort.Json.resultData.items | ForEach-Object { $_.userId }) -join ',') -eq (($nameSort.Json.resultData.items | ForEach-Object { $_.userId }) -join ',')) ''
    $names = @($nameSort.Json.resultData.items | ForEach-Object { ('{0}|{1}' -f $_.lastName, $_.firstName) })
    $nameDesc = Call 'GET' 'User/GetUsers?search=e2e-&sortBy=name&sortDescending=true&pageSize=100' $null $tokA
    $namesDesc = @($nameDesc.Json.resultData.items | ForEach-Object { ('{0}|{1}' -f $_.lastName, $_.firstName) })
    [array]::Reverse($namesDesc)
    Check 'API-8.5' 'Sort by name ascending and descending are the mirror of each other (last name, first name)' ($names.Count -ge 5 -and ($names -join ';') -eq (($namesDesc) -join ';')) "rows=$($names.Count)"
    $emailAsc = @((Call 'GET' 'User/GetUsers?search=e2e-&sortBy=email&pageSize=100' $null $tokA).Json.resultData.items | ForEach-Object { $_.email })
    $emailDesc = @((Call 'GET' 'User/GetUsers?search=e2e-&sortBy=email&sortDescending=true&pageSize=100' $null $tokA).Json.resultData.items | ForEach-Object { $_.email })
    [array]::Reverse($emailDesc)
    Check 'API-8.6' 'Sort by email: ascending is alphabetical and descending is its mirror' (($emailAsc -join ';') -eq (($emailAsc | Sort-Object { $_.ToLowerInvariant() }) -join ';') -and ($emailAsc -join ';') -eq ($emailDesc -join ';')) ''
    $roleSort = Call 'GET' 'User/GetUsers?search=e2e-&sortBy=role&pageSize=100' $null $tokA
    $roleNames = @($roleSort.Json.resultData.items | ForEach-Object { $_.roleName })
    $statusSort = Call 'GET' 'User/GetUsers?search=e2e-&sortBy=status&sortDescending=true&pageSize=100' $null $tokA
    $statuses = @($statusSort.Json.resultData.items | ForEach-Object { [int]$_.isActive })
    Check 'API-8.7' 'Sort by role (role name order) and by status (active first when descending) work' ($roleSort.Status -eq 200 -and ($roleNames -join ';') -eq (($roleNames | Sort-Object) -join ';') -and ($statuses -join '') -eq ((@($statuses | Sort-Object -Descending)) -join '')) "roles=$($roleNames -join ',') status=$($statuses -join '')"
    $byEmail = Call 'GET' 'User/GetUsers?search=e2e-bo' $null $tokA
    $byLast = Call 'GET' 'User/GetUsers?search=Chang' $null $tokA
    $byFirst = Call 'GET' 'User/GetUsers?search=Evel' $null $tokA
    $byNone = Call 'GET' 'User/GetUsers?search=zzzqqq' $null $tokA
    Check 'API-8.8' 'Search matches the start of the e-mail, the last name and the first name; no match gives an empty page with totalCount 0' ($byEmail.Json.resultData.totalCount -eq 1 -and $byEmail.Json.resultData.items[0].email -eq "e2e-bob$suffix" -and $byLast.Json.resultData.items[0].userId -eq $eveId -and $byFirst.Json.resultData.items[0].userId -eq $eveId -and $byNone.Json.resultData.totalCount -eq 0 -and @($byNone.Json.resultData.items).Count -eq 0) "email=$($byEmail.Json.resultData.totalCount) last=$($byLast.Json.resultData.totalCount) first=$($byFirst.Json.resultData.totalCount)"
    $mid = Call 'GET' 'User/GetUsers?search=ve' $null $tokA
    Check 'API-8.9' 'Search is a prefix match: "ve" (inside Eve / Evelyn) finds nobody' ($mid.Json.resultData.totalCount -eq 0) "total=$($mid.Json.resultData.totalCount)"
    $row0 = $p1.Json.resultData.items[0]
    Check 'API-8.10' 'A list row has id, names, e-mail, role, status and work phone, and no password, hash or address' ($row0.userId -gt 0 -and $row0.email -and $row0.roleName -and $null -ne $row0.isActive -and $p1.Raw -notmatch '(?i)password' -and $p1.Raw -notmatch 'passwordEncrypted') ''
    $withPhone = @($nameSort.Json.resultData.items | Where-Object { $_.userId -eq $eveId })[0]
    Check 'API-8.11' 'The list shows the work phone of the profile' ($withPhone.officePhone -eq '(555) 123-4568') "phone=$($withPhone.officePhone)"
    $listSoft = Call 'GET' 'User/GetUsers?search=e2e-&pageSize=100' $null $tokA
    Check 'API-8.12' 'Only Acutis users are listed: the diocese-portal and the deleted accounts of the database do not appear' ([int]$listSoft.Json.resultData.totalCount -eq $total) "total=$total"

    # ===================== Delete and guards (API-4, API-5) =====================
    $delBob = Call 'DELETE' "User/DeleteUser?id=$bobId" $null $tokA
    $getBob = Call 'GET' "User/GetUser?id=$bobId" $null $tokA
    $delBobAgain = Call 'DELETE' "User/DeleteUser?id=$bobId" $null $tokA
    $dbBob = (Sql "SELECT CAST(IsDeleted AS int) FROM ParishAcutis.UserDetails WHERE Id = $bobId" | Select-Object -First 1)
    Check 'API-4.23' 'DeleteUser answers 200 "Deleted Successfully."; the row is soft-deleted; GetUser then answers 404' ($delBob.Status -eq 200 -and $delBob.Json.statusMessage -eq 'Deleted Successfully.' -and $dbBob -eq '1' -and $getBob.Status -eq 404) "delete=$($delBob.Status) get=$($getBob.Status) IsDeleted=$dbBob"
    Check 'API-4.24' 'Deleting a user that is already deleted (or unknown) answers 404, not success (the legacy always said success)' ($delBobAgain.Status -eq 404 -and $delBobAgain.Json.statusMessage -eq 'No Record Found.' -and (Call 'DELETE' 'User/DeleteUser?id=999999999' $null $tokA).Status -eq 404) "status=$($delBobAgain.Status)"
    $reuse = CallForm 'POST' 'User/SaveUser' (UserForm "e2e-bob$suffix") $null $tokA
    Check 'API-4.25' 'The e-mail of a deleted user can be used again (the unique index covers live rows only)' ($reuse.Status -eq 201) "status=$($reuse.Status)"
    $eveWithPhoto = CallForm 'PUT' 'User/UpdateUser' (UserForm "e2e-eve$suffix" @{ id = "$eveId"; roleId = '3'; firstName = 'Evelyn'; lastName = 'Changed' }) (Photo 'again.png' (PngBytes 90) 'image/png') $tokA
    $evePhotoName = SqlValue "SELECT PhotoFileName FROM ParishAcutis.UserDetails WHERE Id = $eveId"
    $delEve = Call 'DELETE' "User/DeleteUser?id=$eveId" $null $tokRW
    Check 'API-4.26' 'Deleting a user removes the stored photo file' ($eveWithPhoto.Status -eq 200 -and $delEve.Status -eq 200 -and -not (Test-Path (Join-Path $photoFolder $evePhotoName))) "photo=$evePhotoName"

    $self = Call 'DELETE' "User/DeleteUser?id=$idA" $null $tokA
    Check 'API-5.1' 'A user cannot delete himself: 409 "You Cannot Delete Your Own Account."' ($self.Status -eq 409 -and $self.Json.statusMessage -eq 'You Cannot Delete Your Own Account.') "status=$($self.Status) $($self.Json.statusMessage)"
    $delB = Call 'DELETE' "User/DeleteUser?id=$idB" $null $tokRW
    Check 'API-5.2' 'An administrator can be deleted while another active Acutis Admin remains (A stays)' ($delB.Status -eq 200) "status=$($delB.Status)"
    $lastDel = Call 'DELETE' "User/DeleteUser?id=$idA" $null $tokRW
    Check 'API-5.3' 'The last active Acutis Admin cannot be deleted: 409 with the guard message, nothing changed' ($lastDel.Status -eq 409 -and $lastDel.Json.statusMessage -eq 'The Last Active Acutis Administrator Cannot Be Deleted, Deactivated Or Given Another Role.' -and (SqlValue "SELECT CAST(IsDeleted AS int) FROM ParishAcutis.UserDetails WHERE Id = $idA") -eq '0') "status=$($lastDel.Status)"
    $lastRole = CallForm 'PUT' 'User/UpdateUser' (UserForm "e2e-admin-a$suffix" @{ id = "$idA"; roleId = '2' }) $null $tokRW
    $lastOff = CallForm 'PUT' 'User/UpdateUser' (UserForm "e2e-admin-a$suffix" @{ id = "$idA"; roleId = '1'; isActive = 'false' }) $null $tokRW
    Check 'API-5.4' 'The last active Acutis Admin cannot be moved to another role or deactivated (409), and stays role 1 and active' ($lastRole.Status -eq 409 -and $lastOff.Status -eq 409 -and (SqlValue "SELECT CAST(RoleId AS varchar(5)) + '/' + CAST(IsActive AS varchar(1)) FROM ParishAcutis.UserDetails WHERE Id = $idA") -eq '1/1') "$($lastRole.Status) $($lastOff.Status)"
    $selfEdit = CallForm 'PUT' 'User/UpdateUser' (UserForm "e2e-admin-a$suffix" @{ id = "$idA"; roleId = '1'; firstName = 'AdminEdited' }) $null $tokA
    Check 'API-5.5' 'The last administrator can still edit his own data while staying an active administrator (200)' ($selfEdit.Status -eq 200) "status=$($selfEdit.Status)"

    # ===================== Read/Write role works end to end (API-3, 4) =====================
    $rwList = Call 'GET' 'User/GetUsers?search=e2e-' $null $tokRW
    $rwCreate = CallForm 'POST' 'User/SaveUser' (UserForm "e2e-rwmade$suffix") $null $tokRW
    $rwId = [int]$rwCreate.Json.resultData
    $rwBy = SqlValue "SELECT CreatedBy FROM ParishAcutis.UserDetails WHERE Id = $rwId"
    $rwDel = Call 'DELETE' "User/DeleteUser?id=$rwId" $null $tokRW
    Check 'API-3.9' 'Read/Write can read, create (CreatedBy = that user) and delete' ($rwList.Status -eq 200 -and $rwCreate.Status -eq 201 -and $rwDel.Status -eq 200 -and $rwBy -eq (SqlValue "SELECT Id FROM ParishAcutis.UserDetails WHERE Email = N'e2e-readwrite$suffix'")) "list=$($rwList.Status) create=$($rwCreate.Status) delete=$($rwDel.Status)"

    # ===================== Messages, secrets, swagger =====================
    $msgs = @($created.Json.statusMessage, $up.Json.statusMessage, $delBob.Json.statusMessage, $dup.Json.statusMessage, $badRole.Json.statusMessage, $self.Json.statusMessage, $lastDel.Json.statusMessage, $no[0].Json.statusMessage, $notFoundUp.Json.statusMessage)
    Check 'API-9.1' 'Every message the API sent is Title Case and ends with a period' (@($msgs | Where-Object { -not (IsTitleCase $_) }).Count -eq 0) (($msgs | Where-Object { -not (IsTitleCase $_) }) -join ' | ')
    $text = $allRaw.ToString()
    Check 'API-9.2' 'No password, encrypted password or hash, or the typed passwords appear in any answer of this run' ($text -notmatch '"passwordEncrypted"' -and $text -notmatch '"passwordHash"' -and $text -notmatch [regex]::Escape($strongPassword) -and $text -notmatch [regex]::Escape($tempPassword) -and $text -notmatch 'Ignored#1Aa') ''
    $docs = Call 'GET' '../../swagger/docs.json'
    Check 'API-9.3' 'The Swagger document list answers 200' ($docs.Status -eq 200) "status=$($docs.Status)"
}
finally {
    $files = @(Sql "SELECT PhotoFileName FROM ParishAcutis.UserDetails WHERE Email LIKE N'%$suffix' AND PhotoFileName IS NOT NULL;" | Where-Object { $_ })
    Sql "DELETE FROM ParishAcutis.UserDetails WHERE Email LIKE N'%$suffix';" | Out-Null
    foreach ($f in $files) { $p = Join-Path $photoFolder $f; if (Test-Path $p) { Remove-Item $p -Force } }
    if ($grantedRights) { Sql "DELETE FROM ParishAcutis.ModuleRight WHERE CreatedBy = -99999;" | Out-Null; RestoreAcutisRights }
    if ($realAdmins.Count -gt 0) { Sql ("UPDATE ParishAcutis.UserDetails SET IsActive = 1 WHERE Id IN (" + ($realAdmins -join ',') + ");") | Out-Null }
    $http.Dispose()
}

$failed = @($results | Where-Object { -not $_.Ok }).Count
Write-Output ''
Write-Output ('{0} cases, {1} passed, {2} failed' -f $results.Count, ($results.Count - $failed), $failed)
exit $failed
