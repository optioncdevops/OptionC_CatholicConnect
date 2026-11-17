# End-to-end checks of phase 3 (Acutis diocese management: the Diocese controller of ParishAcutis) against a RUNNING ParishAcutis API and the development
# database. Case list: .claude/phases/ParishAcutis/phase-3-diocese/TEST.md.
#
# Prerequisites: the API is running (direct: dotnet run --project Source/Backend/src/Services/ParishAcutis/CatholicConnect.ParishAcutis.API --launch-profile http --no-build;
# behind the gateway: the same project with --launch-profile https plus the gateway, then ACUTIS_API_BASE=http://localhost:5080/parish-acutis/api/v1),
# scripts 019 to 030, 050 and 051 are applied, and ApplicationFilePath:Doc_BasePath of the API points at the folder given by $env:ACUTIS_DOC_BASE (default
# D:\CatholicConnectData\ParishAcutis, the development value). No account or password of the system is needed: the script creates its own temporary fictional
# accounts (e-mail ending @e2e.catholicconnect.local, a random password made in the script, stored through dbo.usp_Password_Encrypt as PasswordEncrypted, script 050; the
# Acutis accounts are rows of ParishAcutis.UserDetails, script 051, the Diocese accounts rows of dbo.UserDetails), its own
# temporary dioceses (code and name starting with "E2E") and removes everything it created in the finally block (dioceses, their accounts, settings, rights,
# vicariates and parishes, the logo files, the rights of the Acutis roles 2 and 3 on the Diocese feature). Secrets are never written in this file: the database comes
# from the environment of the shell that runs it.
#   $env:SQLCMDSERVER, $env:SQLCMDDBNAME, $env:SQLCMDUSER, $env:SQLCMDPASSWORD   the development database (temporary accounts, checks of stored values, plan check)
# Optional: $env:ACUTIS_API_BASE (default http://localhost:5081/api/v1), $env:ACUTIS_DOC_BASE, $env:E2E_SKIP_DIOCESE_API=1 (do not start the Diocese API on port 5083
# for the Diocese portal sign-in case; the Diocese API is started with the connection string read from the SQLCMD variables, in the environment of that
# process only, and stopped again).
#
# What it touches besides its own rows, and puts back in the finally block: the rights rows of the Acutis roles 2 to 5 are snapshotted first, role 2 (Read Only) and
# role 3 (Read/Write) get the Diocese feature (3) for the run (marked by CreatedBy = -99999) and everything is put back afterwards. Acutis roles (script 051): 1 Acutis Admin,
# 2 Member Service, 3 Developer PM, 4 Developer, 5 Clerical (the legacy 36 to 40). The last block (DB-1) inserts 100,000 dioceses and 100,000 users of one diocese inside
# a transaction, times every list call of the procedure and rolls the transaction back.
# Result: one line per case (PASS / FAIL) and a count; the exit code is the number of failures.

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$base = if ($env:ACUTIS_API_BASE) { $env:ACUTIS_API_BASE } else { 'http://localhost:5081/api/v1' }
$docBase = if ($env:ACUTIS_DOC_BASE) { $env:ACUTIS_DOC_BASE } else { 'D:\CatholicConnectData\ParishAcutis' }
$logoFolder = Join-Path $docBase 'Dioceses\Logos'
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

# A multipart/form-data request (the diocese form). $File = @{ Name = 'a.png'; Bytes = [byte[]]; Type = 'image/png' } or $null; the part is called "logo".
function FormRequest([string]$Method, [string]$Path, [hashtable]$Fields, $File = $null, [string]$Token = $null) {
    $content = New-Object System.Net.Http.MultipartFormDataContent
    foreach ($k in $Fields.Keys) { $content.Add((New-Object System.Net.Http.StringContent([string]$Fields[$k])), $k) }
    if ($null -ne $File) {
        $bc = New-Object System.Net.Http.ByteArrayContent(, [byte[]]$File.Bytes)
        $bc.Headers.ContentType = [System.Net.Http.Headers.MediaTypeHeaderValue]::Parse($File.Type)
        $content.Add($bc, 'logo', $File.Name)
    }
    $req = New-Object System.Net.Http.HttpRequestMessage((New-Object System.Net.Http.HttpMethod($Method)), "$base/$Path")
    $req.Content = $content
    if ($Token) { $req.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $Token) }
    return $req
}

function ReadResponse($resp) {
    $raw = $resp.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $json = $null
    try { $json = $raw | ConvertFrom-Json } catch { }
    [void]$allRaw.AppendLine($raw)
    return @{ Status = [int]$resp.StatusCode; Raw = $raw; Json = $json }
}

function CallForm([string]$Method, [string]$Path, [hashtable]$Fields, $File = $null, [string]$Token = $null) {
    $req = FormRequest $Method $Path $Fields $File $Token
    return ReadResponse ($http.SendAsync($req).GetAwaiter().GetResult())
}

# Sends the requests at the same moment and returns their answers in order.
function CallFormsTogether($Requests) {
    $tasks = @($Requests | ForEach-Object { $http.SendAsync($_) })
    [Threading.Tasks.Task]::WaitAll([Threading.Tasks.Task[]]$tasks)
    return @($tasks | ForEach-Object { ReadResponse $_.Result })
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

# The first row of a query as an array of its columns (separated by "|").
function Row([string]$Query) {
    $line = (& sqlcmd -C -I -b -h -1 -W -s '|' -Q "SET NOCOUNT ON; $Query") | Select-Object -First 1
    if ($null -eq $line) { return @() }
    return @($line -split '\|')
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
function Logo([string]$Name, [byte[]]$Bytes, [string]$Type) { return @{ Name = $Name; Bytes = $Bytes; Type = $Type } }

$suffix = '@e2e.catholicconnect.local'
$tempPassword = 'E2e#Temp' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'a1'
$strongPassword = 'Str#' + [Guid]::NewGuid().ToString('N').Substring(0, 10) + 'Aa1'
$newPassword = 'New#' + [Guid]::NewGuid().ToString('N').Substring(0, 10) + 'Bb2'
$messages = New-Object System.Collections.Generic.List[string]
$logosBefore = @()
if (Test-Path $logoFolder) { $logosBefore = @(Get-ChildItem $logoFolder -File | ForEach-Object { $_.Name }) }
function LogoFiles() { if (Test-Path $logoFolder) { return @(Get-ChildItem $logoFolder -File | ForEach-Object { $_.Name } | Where-Object { $logosBefore -notcontains $_ }) } else { return @() } }

function DioceseForm([string]$Code, [string]$Name, [string]$AdminEmail, [hashtable]$Over = @{}) {
    $f = @{
        code = $Code; name = $Name; motto = 'Ut Unum Sint'; startedOn = '2000-01-15'; establishedOn = '2001-06-01'
        addressLine1 = '1 Cathedral Square'; addressLine2 = 'Suite 2'; city = 'Springfield'; stateId = '5'; zipCode = '95014-1234'; countryId = '1'
        email = "office$suffix"; mobile = '(555) 123-4567'; phone = '(555) 123-4568'; fax = '5551234569'; website = 'https://e2e.catholicconnect.local'; isClosed = 'false'
        adminFirstName = 'Ada'; adminLastName = 'Admin'; adminGender = '1'; adminEmail = $AdminEmail; password = $strongPassword; confirmPassword = $strongPassword
    }
    foreach ($k in $Over.Keys) { if ($null -eq $Over[$k]) { $f.Remove($k) } else { $f[$k] = $Over[$k] } }
    return $f
}

function Column([string]$Query) { return @(Sql $Query | Where-Object { $_ -ne '' }) }
$baseline = @()
$grantedRights = $false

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
    $in = "(SELECT Id FROM dbo.Diocese WHERE Name LIKE N'E2E%' OR Code LIKE N'E2E%')"
    Sql "UPDATE dbo.Diocese SET AdminUserId = NULL, BishopId = NULL WHERE Id IN $in;
         DELETE FROM Diocese.ModuleRight WHERE DioceseId IN $in;
         DELETE FROM Diocese.DioceseSetting WHERE DioceseId IN $in;
         DELETE FROM dbo.Parish WHERE MainParishId IS NOT NULL AND DioceseId IN $in;
         DELETE FROM dbo.Parish WHERE DioceseId IN $in;
         DELETE FROM dbo.Vicariate WHERE DioceseId IN $in;
         DELETE FROM dbo.UserRole WHERE UserId IN (SELECT Id FROM dbo.UserDetails WHERE Email LIKE N'%$suffix');
         DELETE FROM dbo.UserDetails WHERE Email LIKE N'%$suffix';
         DELETE FROM ParishAcutis.UserDetails WHERE Email LIKE N'%$suffix';
         DELETE FROM dbo.Diocese WHERE Name LIKE N'E2E%' OR Code LIKE N'E2E%';
         DELETE FROM ParishAcutis.ModuleRight WHERE CreatedBy = -99999;" | Out-Null
    foreach ($name in (LogoFiles)) { Remove-Item (Join-Path $logoFolder $name) -Force -ErrorAction SilentlyContinue }
}

$dioceseApi = $null
try {
    Cleanup
    $baseline = @(Column "SELECT CAST(Id AS varchar(10)) + '|' + CAST(FeatureId AS varchar(10)) + '|' + CAST(AccessRight AS varchar(3)) FROM ParishAcutis.ModuleRight WHERE RoleId IN (2, 3, 4, 5) ORDER BY Id")
    # Rights for the access cases: role 2 Read Only, role 3 Read/Write on the Diocese feature (3); role 4 has none (a row it already has on this feature is removed for the run and put back).
    Sql "UPDATE ParishAcutis.ModuleRight SET AccessRight = CASE RoleId WHEN 2 THEN 2 ELSE 1 END WHERE FeatureId = 3 AND RoleId IN (2, 3);
         DELETE FROM ParishAcutis.ModuleRight WHERE FeatureId = 3 AND RoleId = 4;
         INSERT INTO ParishAcutis.ModuleRight (RoleId, FeatureId, AccessRight, CreatedBy) SELECT v.RoleId, 3, v.AccessRight, -99999 FROM (VALUES (2, 2), (3, 1)) AS v (RoleId, AccessRight) WHERE NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight m WHERE m.RoleId = v.RoleId AND m.FeatureId = 3);" | Out-Null
    $grantedRights = $true
    # The password is stored reversibly encrypted (script 050: PasswordEncrypted, no hash): dbo.usp_Password_Encrypt makes the value. The Acutis accounts are rows of
    # ParishAcutis.UserDetails (script 051). Two rows of dbo.UserDetails (a Parish portal style account without a diocese, and an account of another diocese) are the
    # "e-mail already taken" cases of API-3.1.
    Sql "DECLARE @pw varbinary(512); EXEC dbo.usp_Password_Encrypt @Password = N'$tempPassword', @PasswordEncrypted = @pw OUTPUT;
         INSERT INTO ParishAcutis.UserDetails (Email, PasswordEncrypted, FirstName, LastName, RoleId, IsActive, IsLocked) VALUES
         (N'e2e-admin$suffix', @pw, N'Admin', N'A', 1, 1, 0), (N'e2e-readonly$suffix', @pw, N'Read', N'Only', 2, 1, 0),
         (N'e2e-readwrite$suffix', @pw, N'Read', N'Write', 3, 1, 0), (N'e2e-noright$suffix', @pw, N'No', N'Right', 4, 1, 0);
         DECLARE @OtherDiocese int = (SELECT TOP (1) Id FROM dbo.Diocese WHERE IsDeleted = 0 AND Code NOT LIKE N'E2E%' ORDER BY Id);
         INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES
         (NULL, N'e2e-parishacct$suffix', @pw, N'Parish', N'Account', 7), (@OtherDiocese, N'e2e-otherdiocese$suffix', @pw, N'Other', N'Diocese', 7);" | Out-Null

    function SignIn([string]$Email) { $s = Call 'POST' 'Authentication/SignIn' @{ email = $Email; password = $tempPassword }; return $s.Json.resultData.token }
    $tokA = SignIn "e2e-admin$suffix"
    $tokRO = SignIn "e2e-readonly$suffix"
    $tokRW = SignIn "e2e-readwrite$suffix"
    $tokNo = SignIn "e2e-noright$suffix"
    $idA = [int](SqlValue "SELECT Id FROM ParishAcutis.UserDetails WHERE Email = N'e2e-admin$suffix'")
    $idRW = [int](SqlValue "SELECT Id FROM ParishAcutis.UserDetails WHERE Email = N'e2e-readwrite$suffix'")
    Check 'SETUP' 'Four temporary accounts signed in (administrator, Read Only, Read/Write, no right)' ($tokA -and $tokRO -and $tokRW -and $tokNo) ''
    $dioceseCount0 = [int](SqlValue 'SELECT COUNT(*) FROM dbo.Diocese')
    $accountCount0 = [int](SqlValue 'SELECT COUNT(*) FROM dbo.UserDetails')

    # ===================== Access (API-6) =====================
    $a = @(
        (Call 'GET' 'Diocese/GetDioceses'), (Call 'GET' 'Diocese/GetDiocese?id=1'), (Call 'GET' 'Diocese/GetDioceseOptions'), (Call 'GET' 'Diocese/GetDioceseUsers?id=1'),
        (Call 'GET' 'Diocese/GetLogo?id=1'), (Call 'POST' 'Diocese/SaveDiocese' @{ code = 'E2E-ANON' }), (Call 'PUT' 'Diocese/UpdateDiocese' @{ id = 1 }),
        (Call 'DELETE' 'Diocese/DeleteDiocese?id=1'), (Call 'GET' 'Diocese/GetDioceses' $null 'not.a.token')
    )
    Check 'API-6.1' 'Anonymous calls (all eight actions and a bad token) answer 401' (@($a | Where-Object { $_.Status -ne 401 }).Count -eq 0) (($a | ForEach-Object { $_.Status }) -join ' ')
    $no = @(
        (Call 'GET' 'Diocese/GetDioceses' $null $tokNo), (Call 'GET' 'Diocese/GetDiocese?id=1' $null $tokNo), (Call 'GET' 'Diocese/GetDioceseOptions' $null $tokNo),
        (Call 'GET' 'Diocese/GetDioceseUsers?id=1' $null $tokNo), (Call 'DELETE' 'Diocese/DeleteDiocese?id=1' $null $tokNo)
    )
    $noLogo = GetFile 'Diocese/GetLogo?id=1' $tokNo
    $noSave = CallForm 'POST' 'Diocese/SaveDiocese' (DioceseForm 'E2E-NORIGHT' 'E2E No Right' "e2e-norights-new$suffix") $null $tokNo
    $noUpdate = CallForm 'PUT' 'Diocese/UpdateDiocese' (DioceseForm 'E2E-NORIGHT' 'E2E No Right' "e2e-norights-new$suffix" @{ id = '1' }) $null $tokNo
    Check 'API-6.2' 'A role WITHOUT the Diocese right gets 403 on every action; nothing was created' ((@($no | Where-Object { $_.Status -ne 403 }).Count -eq 0) -and $noLogo.Status -eq 403 -and $noSave.Status -eq 403 -and $noUpdate.Status -eq 403 -and [int](SqlValue "SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'E2E-NORIGHT'") -eq 0 -and [int](SqlValue "SELECT COUNT(*) FROM dbo.UserDetails WHERE Email = N'e2e-norights-new$suffix'") -eq 0) "list=$($no[0].Status) get=$($no[1].Status) options=$($no[2].Status) users=$($no[3].Status) del=$($no[4].Status) logo=$($noLogo.Status) save=$($noSave.Status) update=$($noUpdate.Status)"
    Check 'API-6.3' 'The 403 body carries the standard permission message' ($no[0].Json.statusMessage -eq 'You Do Not Have Permission To Perform This Action.') $no[0].Json.statusMessage
    $messages.Add($no[0].Json.statusMessage)
    $roRead = @((Call 'GET' 'Diocese/GetDioceses' $null $tokRO), (Call 'GET' 'Diocese/GetDiocese?id=1' $null $tokRO), (Call 'GET' 'Diocese/GetDioceseOptions' $null $tokRO), (Call 'GET' 'Diocese/GetDioceseUsers?id=1' $null $tokRO))
    $roLogo = GetFile 'Diocese/GetLogo?id=1' $tokRO
    Check 'API-6.4' 'Read Only can read: GetDioceses, GetDiocese, GetDioceseOptions, GetDioceseUsers answer 200 and GetLogo is not refused (404: no logo)' (@($roRead | Where-Object { $_.Status -ne 200 }).Count -eq 0 -and $roLogo.Status -eq 404) (($roRead | ForEach-Object { $_.Status }) -join ' ')
    $roSave = CallForm 'POST' 'Diocese/SaveDiocese' (DioceseForm 'E2E-RO' 'E2E Read Only' "e2e-ro-new$suffix") $null $tokRO
    $roUpdate = CallForm 'PUT' 'Diocese/UpdateDiocese' (DioceseForm 'E2E-RO' 'E2E Read Only' "e2e-ro-new$suffix" @{ id = '1' }) $null $tokRO
    $roDelete = Call 'DELETE' 'Diocese/DeleteDiocese?id=1' $null $tokRO
    Check 'API-6.5' 'Read Only cannot write: SaveDiocese, UpdateDiocese, DeleteDiocese answer 403; nothing changed' ($roSave.Status -eq 403 -and $roUpdate.Status -eq 403 -and $roDelete.Status -eq 403 -and [int](SqlValue "SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'E2E-RO'") -eq 0 -and [int](SqlValue "SELECT COUNT(*) FROM dbo.Diocese WHERE Id = 1 AND IsDeleted = 0") -eq 1) "$($roSave.Status) $($roUpdate.Status) $($roDelete.Status)"

    # ===================== Create with the administrator (API-2) =====================
    $form1 = DioceseForm 'E2E-001' 'E2E Diocese One' "e2e-d1-admin$suffix" @{ createdBy = '99999'; adminUserId = '1'; userId = '1'; roleId = '2'; dioceseId = '1'; hasDiocesePortalAccess = 'false'; isDeleted = 'true'; passwordEncrypted = 'x' }
    $logo1 = PngBytes 200
    $c1 = CallForm 'POST' 'Diocese/SaveDiocese' $form1 (Logo 'my crest.PNG' $logo1 'image/png') $tokA
    $d1 = [int]$c1.Json.resultData
    $messages.Add($c1.Json.statusMessage)
    $row = Row "SELECT Code, Name, Motto, CONVERT(varchar(10), StartedOn, 23), CONVERT(varchar(10), EstablishedOn, 23), AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId, Email, Mobile, Phone, Fax, Website, IsClosed, CASE WHEN LogoFileName IS NULL THEN 0 ELSE 1 END, CreatedBy, IsDeleted, ISNULL(CAST(AdminUserId AS varchar(10)), 'NULL') FROM dbo.Diocese WHERE Id = $d1"
    $adminId1 = [int]$row[20]
    Check 'API-2.1' 'Create a diocese with its administrator and a logo: 201 "Saved Successfully." with the new id; every form column stored, CreatedBy = the signed-in user (forged createdBy, adminUserId, userId, roleId, dioceseId, isDeleted in the body ignored), AdminUserId set' ($c1.Status -eq 201 -and $c1.Json.statusMessage -eq 'Saved Successfully.' -and $d1 -gt 0 -and $row[0] -eq 'E2E-001' -and $row[1] -eq 'E2E Diocese One' -and $row[2] -eq 'Ut Unum Sint' -and $row[3] -eq '2000-01-15' -and $row[4] -eq '2001-06-01' -and $row[5] -eq '1 Cathedral Square' -and $row[6] -eq 'Suite 2' -and $row[7] -eq 'Springfield' -and $row[8] -eq '5' -and $row[9] -eq '95014-1234' -and $row[10] -eq '1' -and $row[11] -eq "office$suffix" -and $row[12] -eq '(555) 123-4567' -and $row[13] -eq '(555) 123-4568' -and $row[14] -eq '5551234569' -and $row[15] -eq 'https://e2e.catholicconnect.local' -and $row[16] -eq '0' -and $row[17] -eq '1' -and $row[18] -eq "$idA" -and $row[19] -eq '0' -and $adminId1 -gt 0) "status=$($c1.Status) id=$d1 row=$($row -join '|')"
    $acc = Row "SELECT u.Email, CAST(dbo.fn_PasswordMatches(u.PasswordEncrypted, N'$strongPassword') AS int), CASE WHEN u.PasswordEncrypted = CAST(N'$strongPassword' AS varbinary(512)) THEN 1 ELSE 0 END, u.PrimaryRoleId, u.IsActive, u.IsLocked, u.IsDeleted, u.HasDiocesePortalAccess, (SELECT COUNT(*) FROM ParishAcutis.UserDetails a WHERE a.Email = u.Email), u.DioceseId, ISNULL(CAST(u.ParishId AS varchar(10)), 'NULL'), u.CreatedBy, u.Gender, u.FirstName, u.LastName, DATALENGTH(u.PasswordEncrypted) FROM dbo.UserDetails u WHERE u.Id = $adminId1"
    Check 'API-2.2' 'The administrator account: role 1, active, not locked, Diocese portal access, no Acutis user with that e-mail, no parish, DioceseId = the new diocese, CreatedBy = the signed-in user, name and gender from the form; the password is stored only as PasswordEncrypted (dbo.fn_PasswordMatches confirms the typed password; the stored value is not the typed text)' ($acc[0] -eq "e2e-d1-admin$suffix" -and $acc[1] -eq '1' -and $acc[2] -eq '0' -and $acc[3] -eq '1' -and $acc[4] -eq '1' -and $acc[5] -eq '0' -and $acc[6] -eq '0' -and $acc[7] -eq '1' -and $acc[8] -eq '0' -and $acc[9] -eq "$d1" -and $acc[10] -eq 'NULL' -and $acc[11] -eq "$idA" -and $acc[12] -eq '1' -and $acc[13] -eq 'Ada' -and $acc[14] -eq 'Admin' -and [int]$acc[15] -gt 60) "row=$($acc -join '|')"
    $hash1 = SqlValue "SELECT CONVERT(varchar(64), HASHBYTES('SHA2_256', PasswordEncrypted), 2) FROM dbo.UserDetails WHERE Id = $adminId1"
    $defaultRows = [int](SqlValue 'SELECT COUNT(*) FROM ParishAcutis.DioceseDefaultRight')
    $rights = Row "SELECT COUNT(*), SUM(CASE WHEN RoleId = 1 AND AccessRight = 1 THEN 1 ELSE 0 END), SUM(CASE WHEN RoleId IN (11, 12) AND AccessRight = 2 THEN 1 ELSE 0 END), COUNT(DISTINCT RoleId), SUM(CASE WHEN CreatedBy = $idA THEN 1 ELSE 0 END) FROM Diocese.ModuleRight WHERE DioceseId = $d1"
    $missing = [int](SqlValue "SELECT COUNT(*) FROM ParishAcutis.DioceseDefaultRight d WHERE NOT EXISTS (SELECT 1 FROM Diocese.ModuleRight m WHERE m.DioceseId = $d1 AND m.RoleId = d.RoleId AND m.FeatureId = d.FeatureId AND m.AccessRight = d.AccessRight)")
    $role1Gap = [int](SqlValue "SELECT COUNT(*) FROM Diocese.ModuleFeature f WHERE f.RoutePath IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Diocese.ModuleRight m WHERE m.DioceseId = $d1 AND m.RoleId = 1 AND m.FeatureId = f.Id AND m.AccessRight = 1)")
    $setting = Row "SELECT COUNT(*), MIN(CAST(IsAutoCode AS int)) FROM Diocese.DioceseSetting WHERE DioceseId = $d1"
    Check 'API-2.3' 'The default rights matrix and the settings row were created in the same transaction: every row of ParishAcutis.DioceseDefaultRight is in Diocese.ModuleRight for the new diocese (roles 1, 4, 5, 6, 7, 8, 9, 35 Read/Write and 11, 12 Read Only, 10 roles), role 1 has Read/Write on every routed feature (the go-live matrix), CreatedBy = the signed-in user, and one Diocese.DioceseSetting row (codes typed by hand)' ($defaultRows -gt 0 -and [int]$rights[0] -eq $defaultRows -and $missing -eq 0 -and $role1Gap -eq 0 -and [int]$rights[3] -eq 10 -and [int]$rights[1] -gt 0 -and [int]$rights[2] -gt 0 -and [int]$rights[4] -eq $defaultRows -and $setting[0] -eq '1' -and $setting[1] -eq '0') "rights=$($rights -join '|') defaults=$defaultRows setting=$($setting -join '|')"
    $logoName1 = SqlValue "SELECT LogoFileName FROM dbo.Diocese WHERE Id = $d1"
    $logoPath1 = Join-Path $logoFolder $logoName1
    $stored = $null
    if (Test-Path $logoPath1) { $stored = [IO.File]::ReadAllBytes($logoPath1) }
    Check 'API-2.4' 'The logo is stored under Doc_BasePath\Dioceses\Logos with a server-chosen name (32 hex characters + the validated extension, nothing of the client name) and the stored bytes equal the upload' ($logoName1 -match '^[0-9a-f]{32}\.png$' -and $null -ne $stored -and $stored.Length -eq 200 -and $stored[0] -eq 0x89 -and $stored[199] -eq $logo1[199]) "name=$logoName1"

    # The Diocese portal accepts the new administrator: the Diocese sign-in procedure finds the account with its role, its diocese and its menu rows.
    $out = @(& sqlcmd -C -I -b -h -1 -W -s '|' -Q "SET NOCOUNT ON; EXEC Diocese.usp_Authentication_GetUser @Email = N'e2e-d1-admin$suffix', @Password = N'$strongPassword'")
    $first = @($out | Where-Object { $_ -match '^\d+\|' })[0]
    $menuLines = @($out | Where-Object { ($_.ToCharArray() | Where-Object { $_ -eq '|' }).Count -eq 7 -and $_ -match '^\d+\|' })
    $expectedMenu = [int](SqlValue "SELECT COUNT(*) FROM Diocese.ModuleFeature f LEFT JOIN Diocese.ModuleRight mr ON mr.FeatureId = f.Id AND mr.DioceseId = $d1 AND mr.RoleId = 1 WHERE f.IsActive = 1 AND (f.RoutePath IS NULL OR mr.AccessRight IN (1, 2))")
    $fields = @($first -split '\|')
    $accessRow = SqlValue "EXEC Diocese.usp_ModuleRight_GetAccess @DioceseId = $d1, @UserId = $adminId1, @RoleId = 1, @FeatureId = 8"
    Check 'API-2.5' 'The Diocese portal accepts the new administrator: Diocese.usp_Authentication_GetUser finds the account by its e-mail (user, new diocese, e-mail, the typed password matches, role Admin, active, not locked) and returns its whole menu (header, group and routed rows), and the access check of the Diocese feature "Diocese" answers Read/Write (1)' ($fields[0] -eq "$adminId1" -and $fields[1] -eq "$d1" -and $fields[3] -eq "e2e-d1-admin$suffix" -and $fields[6] -eq '1' -and $fields[7] -eq '1' -and $fields[8] -eq 'Admin' -and $fields[9] -eq '1' -and $fields[10] -eq '0' -and $menuLines.Count -eq $expectedMenu -and $expectedMenu -gt 34 -and $accessRow -eq '1') "menuRows=$($menuLines.Count) expected=$expectedMenu access=$accessRow"
    if (-not $env:E2E_SKIP_DIOCESE_API) {
        $connectionString = "Server=$($env:SQLCMDSERVER);Database=$($env:SQLCMDDBNAME);User Id=$($env:SQLCMDUSER);Password=$($env:SQLCMDPASSWORD);MultipleActiveResultSets=True;Encrypt=True;TrustServerCertificate=true;"
        $env:ConnectionStrings__ConnString = $connectionString
        $env:ASPNETCORE_URLS = 'http://localhost:5083'
        $env:ASPNETCORE_ENVIRONMENT = 'Development'
        $root = Split-Path -Parent (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))))
        $dioceseProject = Join-Path $root 'Source\Backend\src\Services\Diocese\CatholicConnect.Diocese.API\CatholicConnect.Diocese.API.csproj'
        $dioceseApi = Start-Process -FilePath 'dotnet' -ArgumentList @('run', '--project', "`"$dioceseProject`"", '--no-launch-profile', '--no-build') -PassThru -WindowStyle Hidden
        Remove-Item Env:\ASPNETCORE_URLS -ErrorAction SilentlyContinue
        Remove-Item Env:\ASPNETCORE_ENVIRONMENT -ErrorAction SilentlyContinue
        Remove-Item Env:\ConnectionStrings__ConnString -ErrorAction SilentlyContinue
        $up = $false
        for ($i = 0; $i -lt 60 -and -not $up; $i++) { Start-Sleep -Seconds 1; try { $up = (Test-NetConnection -ComputerName localhost -Port 5083 -WarningAction SilentlyContinue).TcpTestSucceeded } catch { } }
        $dsign = $null
        $dbad = $null
        if ($up) {
            $dsign = Invoke-WebRequest -Uri 'http://localhost:5083/api/v1/Authentication/SignIn' -Method POST -ContentType 'application/json' -Body (@{ email = "e2e-d1-admin$suffix"; password = $strongPassword } | ConvertTo-Json -Compress) -UseBasicParsing
            try { $dbad = Invoke-WebRequest -Uri 'http://localhost:5083/api/v1/Authentication/SignIn' -Method POST -ContentType 'application/json' -Body (@{ email = "e2e-d1-admin$suffix"; password = 'Wrong#Password1' } | ConvertTo-Json -Compress) -UseBasicParsing } catch { $dbad = $_.Exception.Response }
        }
        $dj = if ($dsign) { $dsign.Content | ConvertFrom-Json } else { $null }
        Check 'API-2.6' 'The Diocese API (port 5083) signs the new administrator in with the typed password (password encrypted by ParishAcutis, checked by the Diocese service): 200 with a token, the diocese and the menu; a wrong password is refused' ($up -and $dsign.StatusCode -eq 200 -and $dj.resultData.token -and $null -ne $dbad -and [int]$dbad.StatusCode -eq 401) "up=$up status=$(if ($dsign) { $dsign.StatusCode })"
    }

    # The form refusals leave nothing behind.
    $files1 = @(LogoFiles).Count
    $dup1 = CallForm 'POST' 'Diocese/SaveDiocese' (DioceseForm 'e2e-001' 'E2E Diocese Other' "e2e-d1b-admin$suffix") (Logo 'x.png' (PngBytes 100) 'image/png') $tokA
    $dup2 = CallForm 'POST' 'Diocese/SaveDiocese' (DioceseForm 'E2E-002' 'e2e diocese one' "e2e-d1c-admin$suffix") (Logo 'x.png' (PngBytes 100) 'image/png') $tokA
    $dup3 = CallForm 'POST' 'Diocese/SaveDiocese' (DioceseForm 'E2E-003' 'E2E Diocese Three' "E2E-D1-ADMIN$suffix") (Logo 'x.png' (PngBytes 100) 'image/png') $tokA
    $dup4 = CallForm 'POST' 'Diocese/SaveDiocese' (DioceseForm 'E2E-004' 'E2E Diocese Four' "e2e-parishacct$suffix") $null $tokA
    $dup5 = CallForm 'POST' 'Diocese/SaveDiocese' (DioceseForm 'E2E-005' 'E2E Diocese Five' "e2e-otherdiocese$suffix") $null $tokA
    foreach ($d in @($dup1, $dup2, $dup3, $dup4, $dup5)) { $messages.Add($d.Json.statusMessage) }
    Check 'API-3.1' 'Duplicate code (any letter case), duplicate name (any case) and duplicate administrator e-mail (any case, a Parish portal style account of dbo.UserDetails without a diocese, an account of another diocese; an Acutis user is not a conflict since script 051: each portal has its own logins) answer 409 with the catalog message' ($dup1.Status -eq 409 -and $dup1.Json.statusMessage -eq 'A Diocese With This Code Already Exists.' -and $dup2.Status -eq 409 -and $dup2.Json.statusMessage -eq 'A Diocese With This Name Already Exists.' -and $dup3.Status -eq 409 -and $dup3.Json.statusMessage -eq 'A User With This Email Already Exists.' -and $dup4.Status -eq 409 -and $dup4.Json.statusMessage -eq 'A User With This Email Already Exists.' -and $dup5.Status -eq 409 -and $dup5.Json.statusMessage -eq 'A User With This Email Already Exists.') "$($dup1.Status) $($dup2.Status) $($dup3.Status) $($dup4.Status) $($dup5.Status)"
    Check 'API-3.2' 'The refused saves left no half-created rows: no new diocese, account, settings or rights row for them, and the logo files they stored were removed' ([int](SqlValue 'SELECT COUNT(*) FROM dbo.Diocese') -eq ($dioceseCount0 + 1) -and [int](SqlValue 'SELECT COUNT(*) FROM dbo.UserDetails') -eq ($accountCount0 + 1) -and [int](SqlValue "SELECT COUNT(*) FROM dbo.Diocese WHERE Code IN (N'E2E-002', N'E2E-003', N'E2E-004', N'E2E-005')") -eq 0 -and @(LogoFiles).Count -eq $files1) "logo files=$(@(LogoFiles).Count) expected=$files1"

    # Concurrent double submit: two identical saves at the same moment; exactly one wins, the other is a 409, nothing is duplicated.
    $win = 0
    $conflict = 0
    $other = 0
    for ($round = 1; $round -le 3; $round++) {
        $reqs = @(
            (FormRequest 'POST' 'Diocese/SaveDiocese' (DioceseForm "E2E-C$round" "E2E Concurrent $round" "e2e-c$round-admin$suffix") (Logo 'c.png' (PngBytes 100) 'image/png') $tokA),
            (FormRequest 'POST' 'Diocese/SaveDiocese' (DioceseForm "E2E-C$round" "E2E Concurrent $round" "e2e-c$round-admin$suffix") (Logo 'c.png' (PngBytes 100) 'image/png') $tokA)
        )
        $answers = CallFormsTogether $reqs
        foreach ($x in $answers) { if ($x.Status -eq 201) { $win++ } elseif ($x.Status -eq 409) { $conflict++ } else { $other++ } }
    }
    $cRows = Row "SELECT (SELECT COUNT(*) FROM dbo.Diocese WHERE Code LIKE N'E2E-C%' AND IsDeleted = 0), (SELECT COUNT(DISTINCT Code) FROM dbo.Diocese WHERE Code LIKE N'E2E-C%' AND IsDeleted = 0), (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'e2e-c_-admin$suffix'), (SELECT COUNT(*) FROM Diocese.DioceseSetting s INNER JOIN dbo.Diocese d ON d.Id = s.DioceseId WHERE d.Code LIKE N'E2E-C%'), (SELECT COUNT(*) FROM Diocese.ModuleRight m INNER JOIN dbo.Diocese d ON d.Id = m.DioceseId WHERE d.Code LIKE N'E2E-C%')"
    Check 'API-3.3' 'Concurrent double submit (3 rounds of two identical saves at the same moment): exactly one 201 and one 409 per round; one diocese, one administrator account, one settings row and one set of rights per code (the unique indexes and the range locks hold)' ($win -eq 3 -and $conflict -eq 3 -and $other -eq 0 -and $cRows[0] -eq '3' -and $cRows[1] -eq '3' -and $cRows[2] -eq '3' -and $cRows[3] -eq '3' -and [int]$cRows[4] -eq (3 * $defaultRows)) "201=$win 409=$conflict other=$other rows=$($cRows -join '|')"
    $reqs2 = @(
        (FormRequest 'POST' 'Diocese/SaveDiocese' (DioceseForm 'E2E-D1' 'E2E Race Name A' "e2e-race$suffix") $null $tokA),
        (FormRequest 'POST' 'Diocese/SaveDiocese' (DioceseForm 'E2E-D2' 'E2E Race Name B' "e2e-race$suffix") $null $tokA)
    )
    $ans2 = CallFormsTogether $reqs2
    $raceAccounts = [int](SqlValue "SELECT COUNT(*) FROM dbo.UserDetails WHERE Email = N'e2e-race$suffix' AND IsDeleted = 0")
    $raceDioceses = [int](SqlValue "SELECT COUNT(*) FROM dbo.Diocese WHERE Code IN (N'E2E-D1', N'E2E-D2')")
    Check 'API-3.4' 'Two different dioceses saved at the same moment with the SAME administrator e-mail: one 201, one 409, one account, and the refused diocese is not left behind' (@($ans2 | Where-Object { $_.Status -eq 201 }).Count -eq 1 -and @($ans2 | Where-Object { $_.Status -eq 409 }).Count -eq 1 -and $raceAccounts -eq 1 -and $raceDioceses -eq 1) "$($ans2[0].Status) $($ans2[1].Status) accounts=$raceAccounts dioceses=$raceDioceses"

    # ===================== Validation (API-2) =====================
    $bad = @(
        @('code empty', @{ code = '' }, 'Diocese Code Is Required.'), @('code 21', @{ code = ('E2E-' + ('x' * 17)) }, 'Diocese Code Is Too Long.'),
        @('name empty', @{ name = '' }, 'Diocese Name Is Required.'), @('name 251', @{ name = ('E2E ' + ('x' * 247)) }, 'Diocese Name Is Too Long.'),
        @('motto 51', @{ motto = ('x' * 51) }, 'Motto Is Too Long.'), @('start future', @{ startedOn = '2999-01-01'; establishedOn = '2999-01-02' }, 'Start Date Cannot Be In The Future.'),
        @('establishment before start', @{ startedOn = '2010-01-01'; establishedOn = '2009-12-31' }, 'Establishment Date Must Be On Or After The Start Date.'),
        @('start missing', @{ startedOn = $null }, 'Start Date Is Required.'), @('address empty', @{ addressLine1 = '' }, 'Address Line 1 Is Required.'),
        @('city 51', @{ city = ('x' * 51) }, 'City Is Too Long.'), @('country 0', @{ countryId = '0' }, 'Country Is Required.'),
        @('zip US', @{ zipCode = '1234' }, 'Zip Code Must Be 5 Digits Or In The Format Of ZIP+4.'), @('diocese email', @{ email = 'nope' }, 'Enter A Valid Diocese Email Address.'),
        @('mobile short', @{ mobile = '12345' }, 'Enter A Valid Mobile Number With At Least 10 Digits.'), @('phone short', @{ phone = '12345' }, 'Enter A Valid Phone Number With At Least 10 Digits.'),
        @('fax letters', @{ fax = '12ab' }, 'Fax Must Contain Digits Only And At Most 15 Characters.'), @('website ftp', @{ website = 'ftp://x.org' }, 'Enter A Valid Website Address Starting With Http Or Https.'),
        @('admin first name', @{ adminFirstName = '' }, 'First Name Is Required.'), @('admin gender', @{ adminGender = '7' }, 'Gender Is Required.'),
        @('admin email', @{ adminEmail = 'nope' }, 'Enter A Valid Email Address.'), @('password weak', @{ password = 'alllowercase1'; confirmPassword = 'alllowercase1' }, 'Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.'),
        @('password short', @{ password = 'Ab1!'; confirmPassword = 'Ab1!' }, 'Password Must Be At Least 8 Characters.'), @('password mismatch', @{ confirmPassword = 'Different#1a' }, 'Password And Confirm Password Do Not Match.'),
        @('password missing', @{ password = $null; confirmPassword = $null }, 'Password Is Required.')
    )
    $badFail = @()
    $before = [int](SqlValue 'SELECT COUNT(*) FROM dbo.Diocese')
    $n = 0
    foreach ($b in $bad) {
        $n++
        $r = CallForm 'POST' 'Diocese/SaveDiocese' (DioceseForm "E2E-V$n" "E2E Validation $n" "e2e-v$n-admin$suffix" $b[1]) $null $tokA
        if ($r.Status -ne 400 -or (@($r.Json.errors | ForEach-Object { $_.message }) -notcontains $b[2])) { $badFail += "$($b[0]): $($r.Status)" }
    }
    Check 'API-2.7' 'Every field rule of the form answers 400 with its catalog message (code, name, motto, dates, address, city, country, zip, e-mail, mobile, landline, fax, website, administrator name, gender, e-mail and password policy); nothing was created' ($badFail.Count -eq 0 -and [int](SqlValue 'SELECT COUNT(*) FROM dbo.Diocese') -eq $before) ($badFail -join ' | ')
    $filesBefore = @(LogoFiles).Count
    $badLogo = @(
        (CallForm 'POST' 'Diocese/SaveDiocese' (DioceseForm 'E2E-L1' 'E2E Logo One' "e2e-l1$suffix") (Logo 'evil.png' ([Text.Encoding]::ASCII.GetBytes('<html><script>alert(1)</script></html>')) 'image/png') $tokA),
        (CallForm 'POST' 'Diocese/SaveDiocese' (DioceseForm 'E2E-L2' 'E2E Logo Two' "e2e-l2$suffix") (Logo 'evil.html' (PngBytes 100) 'text/html') $tokA),
        (CallForm 'POST' 'Diocese/SaveDiocese' (DioceseForm 'E2E-L3' 'E2E Logo Three' "e2e-l3$suffix") (Logo 'big.png' (PngBytes (1048576 + 1)) 'image/png') $tokA),
        (CallForm 'POST' 'Diocese/SaveDiocese' (DioceseForm 'E2E-L4' 'E2E Logo Four' "e2e-l4$suffix") (Logo 'fake.jpg' (PngBytes 100) 'image/jpeg') $tokA)
    )
    Check 'API-2.8' 'A logo that is not a PNG or JPEG by its signature and extension (HTML in a .png, an .html file, a PNG named .jpg) or is larger than 1 MB answers 400; nothing is stored or created' (@($badLogo | Where-Object { $_.Status -ne 400 }).Count -eq 0 -and $badLogo[0].Raw -like '*Logo Must Be A PNG Or JPEG Image.*' -and $badLogo[2].Raw -like '*Logo Must Be 1 MB Or Smaller.*' -and @(LogoFiles).Count -eq $filesBefore -and [int](SqlValue "SELECT COUNT(*) FROM dbo.Diocese WHERE Code LIKE N'E2E-L_'") -eq 0) (($badLogo | ForEach-Object { $_.Status }) -join ' ')
    $biz = @(
        (CallForm 'POST' 'Diocese/SaveDiocese' (DioceseForm 'E2E-B1' 'E2E Business One' "e2e-b1$suffix" @{ countryId = '999999' }) $null $tokA),
        (CallForm 'POST' 'Diocese/SaveDiocese' (DioceseForm 'E2E-B2' 'E2E Business Two' "e2e-b2$suffix" @{ stateId = $null }) $null $tokA)
    )
    $otherCountryState = [int](SqlValue "SELECT TOP 1 s.Id FROM dbo.State s WHERE s.IsActive = 1 AND s.CountryId <> 1")
    $biz += (CallForm 'POST' 'Diocese/SaveDiocese' (DioceseForm 'E2E-B3' 'E2E Business Three' "e2e-b3$suffix" @{ stateId = "$otherCountryState"; zipCode = '95014' }) $null $tokA)
    foreach ($x in $biz) { $messages.Add($x.Json.statusMessage) }
    Check 'API-2.9' 'Business rules of the procedure answer 422 with the catalog message: unknown country, a country with states and no state, a state of another country; nothing is created' ($biz[0].Status -eq 422 -and $biz[0].Json.statusMessage -eq 'The Selected Country Is Not Valid.' -and $biz[1].Status -eq 422 -and $biz[1].Json.statusMessage -eq 'State Is Required For The Selected Country.' -and $biz[2].Status -eq 422 -and $biz[2].Json.statusMessage -eq 'The Selected State Does Not Belong To The Country.' -and [int](SqlValue "SELECT COUNT(*) FROM dbo.Diocese WHERE Code LIKE N'E2E-B_'") -eq 0) "$($biz[0].Status) $($biz[1].Status) $($biz[2].Status)"

    # A country WITHOUT states: the state is optional there (required only when the country has states); a state that is given must still belong to the country (decision of 2026-11-10).
    $noStateCountry = [int](SqlValue "SELECT TOP 1 c.Id FROM dbo.Country c WHERE c.IsActive = 1 AND NOT EXISTS (SELECT 1 FROM dbo.State s WHERE s.CountryId = c.Id AND s.IsActive = 1) ORDER BY c.Id")
    $ns1 = CallForm 'POST' 'Diocese/SaveDiocese' (DioceseForm 'E2E-NS1' 'E2E No States One' "e2e-ns1$suffix" @{ stateId = $null; countryId = "$noStateCountry"; zipCode = 'AB12 3CD' }) $null $tokA
    $ns2 = CallForm 'POST' 'Diocese/SaveDiocese' (DioceseForm 'E2E-NS2' 'E2E No States Two' "e2e-ns2$suffix" @{ stateId = "$otherCountryState"; countryId = "$noStateCountry"; zipCode = 'AB12 3CD' }) $null $tokA
    $nsId = [int]$ns1.Json.resultData
    $ns3 = CallForm 'PUT' 'Diocese/UpdateDiocese' (DioceseForm 'E2E-NS1' 'E2E No States One' "e2e-ns1$suffix" @{ id = "$nsId"; stateId = $null; countryId = "$noStateCountry"; zipCode = 'AB12 3CD'; password = $null; confirmPassword = $null }) $null $tokA
    $nsGet = Call 'GET' "Diocese/GetDiocese?id=$nsId" $null $tokA
    $nsRow = SqlValue "SELECT CAST(ISNULL(StateId, 0) AS varchar(10)) + '/' + CAST(CountryId AS varchar(10)) FROM dbo.Diocese WHERE Id = $nsId"
    foreach ($x in @($ns2)) { $messages.Add($x.Json.statusMessage) }
    Check 'API-2.10' 'A diocese of a country WITHOUT states saves without a state (201, StateId NULL in the table) and the update keeps it (200, GetDiocese answers a null state); a state of another country given with it answers 422 "The Selected State Does Not Belong To The Country."' ($noStateCountry -gt 0 -and $ns1.Status -eq 201 -and $nsId -gt 0 -and $nsRow -eq "0/$noStateCountry" -and $ns3.Status -eq 200 -and $nsGet.Status -eq 200 -and $null -eq $nsGet.Json.resultData.stateId -and $ns2.Status -eq 422 -and $ns2.Json.statusMessage -eq 'The Selected State Does Not Belong To The Country.') "country=$noStateCountry create=$($ns1.Status) update=$($ns3.Status) row=$nsRow other=$($ns2.Status)"
    [void](Call 'DELETE' "Diocese/DeleteDiocese?id=$nsId" $null $tokA)

    # ===================== Read (API-1) =====================
    $g1 = Call 'GET' "Diocese/GetDiocese?id=$d1" $null $tokRO
    $g1d = $g1.Json.resultData
    Check 'API-1.1' 'GetDiocese: 200 with the diocese columns, hasLogo, and the administrator name, gender and e-mail; no password, no hash, no account id, no file name' ($g1.Status -eq 200 -and $g1d.code -eq 'E2E-001' -and $g1d.name -eq 'E2E Diocese One' -and $g1d.motto -eq 'Ut Unum Sint' -and $g1d.startedOn -like '2000-01-15*' -and $g1d.establishedOn -like '2001-06-01*' -and $g1d.stateId -eq 5 -and $g1d.countryId -eq 1 -and $g1d.hasLogo -eq $true -and $g1d.adminEmail -eq "e2e-d1-admin$suffix" -and $g1d.adminFirstName -eq 'Ada' -and $g1d.adminLastName -eq 'Admin' -and $g1d.adminGender -eq 1 -and $g1.Raw -notmatch '(?i)password|hash|adminUserId|logoFileName|v1\.') "status=$($g1.Status)"
    $g404 = Call 'GET' 'Diocese/GetDiocese?id=999999999' $null $tokA
    $messages.Add($g404.Json.statusMessage)
    Check 'API-1.2' 'GetDiocese of an unknown id answers 404 "No Record Found."' ($g404.Status -eq 404 -and $g404.Json.statusMessage -eq 'No Record Found.') "status=$($g404.Status)"
    $opt = Call 'GET' 'Diocese/GetDioceseOptions' $null $tokA
    $us = @($opt.Json.resultData.countries | Where-Object { $_.countryId -eq 1 })[0]
    $alabama = @($opt.Json.resultData.states | Where-Object { $_.stateName -eq 'Alabama' })[0]
    Check 'API-1.3' 'GetDioceseOptions: the active countries (with hasStates) and every active state with its country, in one call' ($opt.Status -eq 200 -and $opt.Json.resultData.countries.Count -ge 200 -and $us.countryName -eq 'United States' -and $us.hasStates -eq $true -and $opt.Json.resultData.states.Count -ge 69 -and $alabama.countryId -eq 1) "countries=$($opt.Json.resultData.countries.Count) states=$($opt.Json.resultData.states.Count)"
    $pic = GetFile "Diocese/GetLogo?id=$d1" $tokA
    Check 'API-1.4' 'GetLogo returns the stored bytes as image/png with X-Content-Type-Options nosniff; a diocese without a logo and an unknown id answer 404' ($pic.Status -eq 200 -and $pic.Type -eq 'image/png' -and $pic.NoSniff -eq 'nosniff' -and $pic.Bytes.Length -eq 200 -and $pic.Bytes[0] -eq 0x89 -and (GetFile 'Diocese/GetLogo?id=1' $tokA).Status -eq 404 -and (GetFile 'Diocese/GetLogo?id=999999999' $tokA).Status -eq 404) "status=$($pic.Status) type=$($pic.Type) len=$($pic.Bytes.Length) nosniff=$($pic.NoSniff)"
    # Three more dioceses with different codes, names, dates and closed flags for the list cases (made by SQL, with their administrators left out).
    Sql "INSERT INTO dbo.Diocese (Code, Name, StartedOn, EstablishedOn, Mobile, AddressLine1, City, IsClosed) VALUES
         (N'E2E-L-B', N'E2E List Bravo', '1990-03-01', '1995-01-01', N'(555) 000-0002', N'2 List Street', N'Bravoville', 1),
         (N'E2E-L-A', N'E2E List Alpha', '1980-01-01', '1999-05-05', N'(555) 000-0001', N'1 List Street', N'Alphaville', 0),
         (N'E2E-L-C', N'E2E List Charlie', '2005-07-07', '2006-06-06', N'(555) 000-0003', N'3 List Street', N'Charlietown', 0);" | Out-Null
    $list = Call 'GET' 'Diocese/GetDioceses?search=E2E-L&pageSize=100' $null $tokA
    $byName = @(($list.Json.resultData.items | ForEach-Object { $_.name }))
    Check 'API-1.5' 'GetDioceses is the standard paged envelope (items, totalCount, pageNumber, pageSize, "Data Retrieved Successfully."); the prefix search on the code finds the three list dioceses sorted by name by default; no password anywhere' ($list.Status -eq 200 -and $list.Json.statusMessage -eq 'Data Retrieved Successfully.' -and $list.Json.resultData.totalCount -eq 3 -and $list.Json.resultData.pageNumber -eq 1 -and $list.Json.resultData.pageSize -eq 100 -and ($byName -join '|') -eq 'E2E List Alpha|E2E List Bravo|E2E List Charlie' -and $list.Raw -notmatch '(?i)password|hash') ($byName -join '|')
    $messages.Add($list.Json.statusMessage)
    $s1 = Call 'GET' 'Diocese/GetDioceses?search=E2E List&sortBy=code&sortDescending=true&pageSize=100' $null $tokA
    $s2 = Call 'GET' 'Diocese/GetDioceses?search=E2E-L&sortBy=startedOn&pageSize=100' $null $tokA
    $s3 = Call 'GET' 'Diocese/GetDioceses?search=E2E-L&sortBy=establishedOn&sortDescending=true&pageSize=100' $null $tokA
    $s4 = Call 'GET' 'Diocese/GetDioceses?search=E2E-L&sortBy=name&sortDescending=true&pageSize=100' $null $tokA
    $s5 = Call 'GET' 'Diocese/GetDioceses?search=E2E-L&sortBy=NotAColumn&pageSize=100' $null $tokA
    $s6 = Call 'GET' 'Diocese/GetDioceses?search=E2E-L&sortBy=name;DROP' $null $tokA
    function NamesOf($r) { return (@($r.Json.resultData.items | ForEach-Object { $_.name -replace 'E2E List ', '' }) -join '|') }
    Check 'API-1.6' 'Sort whitelist: name (default, ascending and descending), code, startedOn, establishedOn each order correctly in both directions; an unknown column falls back to name; an unsafe column name is refused by the validator (400); the search is a prefix match on the code or the name ("E2E List" finds none by code but all by name)' ((NamesOf $s1) -eq 'Charlie|Bravo|Alpha' -and (NamesOf $s2) -eq 'Alpha|Bravo|Charlie' -and (NamesOf $s3) -eq 'Charlie|Alpha|Bravo' -and (NamesOf $s4) -eq 'Charlie|Bravo|Alpha' -and (NamesOf $s5) -eq 'Alpha|Bravo|Charlie' -and $s6.Status -eq 400 -and $s1.Json.resultData.totalCount -eq 3) "code desc=$(NamesOf $s1) started=$(NamesOf $s2) established desc=$(NamesOf $s3) name desc=$(NamesOf $s4) unknown=$(NamesOf $s5) unsafe=$($s6.Status)"
    $closed = Call 'GET' 'Diocese/GetDioceses?search=E2E-L&isClosed=true' $null $tokA
    $open = Call 'GET' 'Diocese/GetDioceses?search=E2E-L&isClosed=false&pageSize=100' $null $tokA
    $inner = Call 'GET' 'Diocese/GetDioceses?search=List' $null $tokA
    $page2 = Call 'GET' 'Diocese/GetDioceses?search=E2E-L&pageSize=2&pageNumber=2' $null $tokA
    Check 'API-1.7' 'The closed filter (true: only the closed, false: only the open), the prefix rule (a word inside the name finds nothing) and the server-side page (page 2 of size 2 holds the third row, total 3)' ($closed.Json.resultData.totalCount -eq 1 -and (NamesOf $closed) -eq 'Bravo' -and $open.Json.resultData.totalCount -eq 2 -and $inner.Json.resultData.totalCount -eq 0 -and $page2.Json.resultData.items.Count -eq 1 -and $page2.Json.resultData.totalCount -eq 3 -and (NamesOf $page2) -eq 'Charlie') "closed=$(NamesOf $closed) open=$(NamesOf $open) page2=$(NamesOf $page2)"
    $bp = @((Call 'GET' 'Diocese/GetDioceses?pageSize=0' $null $tokA), (Call 'GET' 'Diocese/GetDioceses?pageSize=101' $null $tokA), (Call 'GET' 'Diocese/GetDioceses?pageNumber=0' $null $tokA), (Call 'GET' ('Diocese/GetDioceses?search=' + ('a' * 101)) $null $tokA), (Call 'GET' 'Diocese/GetDioceseUsers?id=0' $null $tokA), (Call 'GET' 'Diocese/GetDioceseUsers?id=1&pageSize=0' $null $tokA))
    Check 'API-1.8' 'Out-of-range paging and a missing diocese id are refused by the validators: 400' (@($bp | Where-Object { $_.Status -ne 400 }).Count -eq 0) (($bp | ForEach-Object { $_.Status }) -join ' ')
    $inUseList = Call 'GET' 'Diocese/GetDioceses?search=E2E-001' $null $tokA
    Check 'API-1.9' 'A new diocese with only its administrator is not InUse (the grid may offer Delete)' ($inUseList.Json.resultData.items[0].inUse -eq $false -and $inUseList.Json.resultData.items[0].id -eq $d1) ''

    # ===================== Users of a diocese (API-1, API-5) =====================
    Sql "DECLARE @pw varbinary(512); EXEC dbo.usp_Password_Encrypt @Password = N'$tempPassword', @PasswordEncrypted = @pw OUTPUT;
         INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, IsDeleted) VALUES
         ($d1, N'e2e-u-bravo$suffix', @pw, N'Bravo', N'Beta', 6, 1, 0, 1, 0), ($d1, N'e2e-u-alpha$suffix', @pw, N'Alpha', N'Zeta', 7, 0, 1, 1, 0),
         ($d1, N'e2e-u-noportal$suffix', @pw, N'No', N'Portal', 7, 1, 0, 0, 0), ($d1, N'e2e-u-deleted$suffix', @pw, N'Del', N'Eted', 7, 1, 0, 1, 1);" | Out-Null
    $u = Call 'GET' "Diocese/GetDioceseUsers?id=$d1&pageSize=100" $null $tokRO
    $uItems = @($u.Json.resultData.items)
    $adminItem = @($uItems | Where-Object { $_.isAdministrator -eq $true })
    Check 'API-1.10' 'GetDioceseUsers: the portal users of the diocese only (the administrator, Bravo and Alpha; not the account without portal access and not the deleted one), the administrator is flagged, with name, role, e-mail, active and locked; the diocese name is returned; NO password or hash column in any row' ($u.Status -eq 200 -and $u.Json.resultData.dioceseName -eq 'E2E Diocese One' -and $u.Json.resultData.totalCount -eq 3 -and $uItems.Count -eq 3 -and $adminItem.Count -eq 1 -and $adminItem[0].email -eq "e2e-d1-admin$suffix" -and $adminItem[0].roleName -eq 'Admin' -and $u.Raw -notmatch '(?i)password|hash' -and $null -eq $uItems[0].passwordDecryp) "total=$($u.Json.resultData.totalCount)"
    function UserNames($r) { return (@($r.Json.resultData.items | ForEach-Object { $_.firstName }) -join '|') }
    $us1 = Call 'GET' "Diocese/GetDioceseUsers?id=$d1" $null $tokA
    $us2 = Call 'GET' "Diocese/GetDioceseUsers?id=$d1&sortBy=email&sortDescending=true" $null $tokA
    $us3 = Call 'GET' "Diocese/GetDioceseUsers?id=$d1&sortBy=role" $null $tokA
    $us4 = Call 'GET' "Diocese/GetDioceseUsers?id=$d1&sortBy=status" $null $tokA
    $us5 = Call 'GET' "Diocese/GetDioceseUsers?id=$d1&search=Zeta" $null $tokA
    $us6 = Call 'GET' "Diocese/GetDioceseUsers?id=$d1&search=e2e-u-b" $null $tokA
    $us7 = Call 'GET' "Diocese/GetDioceseUsers?id=$d1&pageSize=2&pageNumber=2" $null $tokA
    Check 'API-1.11' 'GetDioceseUsers sort (name by last name by default, email, role, status), prefix search on last name / first name / e-mail, and the server-side page (page 2 of size 2 holds one row of 3)' ((UserNames $us1) -eq 'Ada|Bravo|Alpha' -and (UserNames $us2) -eq 'Bravo|Alpha|Ada' -and (UserNames $us3) -eq 'Ada|Bravo|Alpha' -and (UserNames $us4) -eq 'Alpha|Ada|Bravo' -and (UserNames $us5) -eq 'Alpha' -and (UserNames $us6) -eq 'Bravo' -and $us7.Json.resultData.items.Count -eq 1 -and $us7.Json.resultData.totalCount -eq 3) "name=$(UserNames $us1) emailDesc=$(UserNames $us2) role=$(UserNames $us3) status=$(UserNames $us4) zeta=$(UserNames $us5) bravo=$(UserNames $us6)"
    $u404 = Call 'GET' 'Diocese/GetDioceseUsers?id=999999999' $null $tokA
    $messages.Add($u404.Json.statusMessage)
    Check 'API-1.12' 'GetDioceseUsers of an unknown diocese answers 404 "No Record Found."' ($u404.Status -eq 404 -and $u404.Json.statusMessage -eq 'No Record Found.') "status=$($u404.Status)"

    # ===================== Update (API-4) =====================
    Sql "UPDATE dbo.Diocese SET Category = 3, History = N'E2E history', Notes = N'E2E notes', BishopId = (SELECT Id FROM dbo.UserDetails WHERE Email = N'e2e-u-bravo$suffix') WHERE Id = $d1;" | Out-Null
    $u1 = CallForm 'PUT' 'Diocese/UpdateDiocese' (DioceseForm 'E2E-001B' 'E2E Diocese One Renamed' "e2e-d1-admin$suffix" @{ id = "$d1"; motto = 'Changed'; city = 'Shelbyville'; isClosed = 'true'; adminFirstName = 'Eva'; adminLastName = 'Edited'; adminGender = '0'; password = $null; confirmPassword = $null; createdBy = '5'; updatedBy = '6'; adminUserId = '1'; userId = '1' }) $null $tokRW
    $messages.Add($u1.Json.statusMessage)
    $uRow = Row "SELECT Code, Name, Motto, City, IsClosed, CreatedBy, UpdatedBy, CASE WHEN UpdatedAt IS NULL THEN 0 ELSE 1 END, Category, History, Notes, CASE WHEN BishopId IS NULL THEN 0 ELSE 1 END, CASE WHEN LogoFileName IS NULL THEN 0 ELSE 1 END, AdminUserId FROM dbo.Diocese WHERE Id = $d1"
    $uAcc = Row "SELECT Email, FirstName, LastName, Gender, CONVERT(varchar(64), HASHBYTES('SHA2_256', PasswordEncrypted), 2), UpdatedBy, PrimaryRoleId, HasDiocesePortalAccess, IsActive FROM dbo.UserDetails WHERE Id = $adminId1"
    Check 'API-4.1' 'Update as the Read/Write user: 200 "Updated Successfully."; the form columns changed, UpdatedBy = that user (forged createdBy / updatedBy ignored), CreatedBy unchanged, the logo kept (none sent), and the columns the form does not edit (category, history, notes, bishop) untouched' ($u1.Status -eq 200 -and $u1.Json.statusMessage -eq 'Updated Successfully.' -and $uRow[0] -eq 'E2E-001B' -and $uRow[1] -eq 'E2E Diocese One Renamed' -and $uRow[2] -eq 'Changed' -and $uRow[3] -eq 'Shelbyville' -and $uRow[4] -eq '1' -and $uRow[5] -eq "$idA" -and $uRow[6] -eq "$idRW" -and $uRow[7] -eq '1' -and $uRow[8] -eq '3' -and $uRow[9] -eq 'E2E history' -and $uRow[10] -eq 'E2E notes' -and $uRow[11] -eq '1' -and $uRow[12] -eq '1' -and $uRow[13] -eq "$adminId1") "status=$($u1.Status) row=$($uRow -join '|')"
    Check 'API-4.2' 'The administrator account is changed THROUGH the diocese (same account id, forged adminUserId / userId ignored): name and gender updated, UpdatedBy = the signed-in user, role and portal access kept; the stored encrypted password is UNCHANGED because no new password was typed' ($uAcc[0] -eq "e2e-d1-admin$suffix" -and $uAcc[1] -eq 'Eva' -and $uAcc[2] -eq 'Edited' -and $uAcc[3] -eq '0' -and $uAcc[4] -eq $hash1 -and $uAcc[5] -eq "$idRW" -and $uAcc[6] -eq '1' -and $uAcc[7] -eq '1' -and $uAcc[8] -eq '1') "row=$($uAcc[0..3] -join '|') sameHash=$($uAcc[4] -eq $hash1)"
    $u2 = CallForm 'PUT' 'Diocese/UpdateDiocese' (DioceseForm 'E2E-001B' 'E2E Diocese One Renamed' "e2e-d1-new-admin$suffix" @{ id = "$d1"; password = $newPassword; confirmPassword = $newPassword }) $null $tokA
    $hash2 = SqlValue "SELECT CONVERT(varchar(64), HASHBYTES('SHA2_256', PasswordEncrypted), 2) FROM dbo.UserDetails WHERE Id = $adminId1"
    $acc2 = Row "SELECT Email, CASE WHEN PasswordEncrypted = CAST(N'$newPassword' AS varbinary(512)) THEN 1 ELSE 0 END, CAST(dbo.fn_PasswordMatches(PasswordEncrypted, N'$newPassword') AS int) FROM dbo.UserDetails WHERE Id = $adminId1"
    $accCount = [int](SqlValue "SELECT COUNT(*) FROM dbo.UserDetails WHERE DioceseId = $d1 AND PrimaryRoleId = 1 AND IsDeleted = 0")
    $oldMail = [int](SqlValue "SELECT COUNT(*) FROM dbo.UserDetails WHERE Email = N'e2e-d1-admin$suffix' AND IsDeleted = 0")
    Check 'API-4.3' 'A new password typed (twice) changes only the encrypted password (the new typed password matches through dbo.fn_PasswordMatches, the stored value is never the typed text); the e-mail change updates the same account (no second administrator, the old e-mail is free)' ($u2.Status -eq 200 -and $hash2 -ne $hash1 -and $acc2[0] -eq "e2e-d1-new-admin$suffix" -and $acc2[1] -eq '0' -and $acc2[2] -eq '1' -and $accCount -eq 1 -and $oldMail -eq 0) "status=$($u2.Status) hashChanged=$($hash2 -ne $hash1)"
    if ($up) {
        $dsign2 = Invoke-WebRequest -Uri 'http://localhost:5083/api/v1/Authentication/SignIn' -Method POST -ContentType 'application/json' -Body (@{ email = "e2e-d1-new-admin$suffix"; password = $newPassword } | ConvertTo-Json -Compress) -UseBasicParsing
        $dold = $null
        try { $dold = Invoke-WebRequest -Uri 'http://localhost:5083/api/v1/Authentication/SignIn' -Method POST -ContentType 'application/json' -Body (@{ email = "e2e-d1-new-admin$suffix"; password = $strongPassword } | ConvertTo-Json -Compress) -UseBasicParsing } catch { $dold = $_.Exception.Response }
        Check 'API-4.4' 'The Diocese API signs in with the NEW e-mail and the NEW password; the old password is refused' ($dsign2.StatusCode -eq 200 -and [int]$dold.StatusCode -eq 401) "new=$($dsign2.StatusCode) old=$([int]$dold.StatusCode)"
    }
    $uDupCode = CallForm 'PUT' 'Diocese/UpdateDiocese' (DioceseForm 'E2E-C1' 'E2E Diocese One Renamed' "e2e-d1-new-admin$suffix" @{ id = "$d1"; password = $null; confirmPassword = $null }) $null $tokA
    $uDupName = CallForm 'PUT' 'Diocese/UpdateDiocese' (DioceseForm 'E2E-001B' 'e2e concurrent 1' "e2e-d1-new-admin$suffix" @{ id = "$d1"; password = $null; confirmPassword = $null }) $null $tokA
    $uDupMail = CallForm 'PUT' 'Diocese/UpdateDiocese' (DioceseForm 'E2E-001B' 'E2E Diocese One Renamed' "e2e-c1-admin$suffix" @{ id = "$d1"; password = $null; confirmPassword = $null }) $null $tokA
    $uDupAcutis = CallForm 'PUT' 'Diocese/UpdateDiocese' (DioceseForm 'E2E-001B' 'E2E Diocese One Renamed' "e2e-parishacct$suffix" @{ id = "$d1"; password = $null; confirmPassword = $null }) $null $tokA
    foreach ($x in @($uDupCode, $uDupName, $uDupMail, $uDupAcutis)) { $messages.Add($x.Json.statusMessage) }
    Check 'API-4.5' 'Update with the code, the name or the administrator e-mail of ANOTHER diocese or account answers 409 with the catalog message (the account of the third case is a Parish portal style account of dbo.UserDetails; an Acutis user is not a conflict since script 051); saving the same values again is fine; nothing changed' ($uDupCode.Status -eq 409 -and $uDupCode.Json.statusMessage -eq 'A Diocese With This Code Already Exists.' -and $uDupName.Status -eq 409 -and $uDupName.Json.statusMessage -eq 'A Diocese With This Name Already Exists.' -and $uDupMail.Status -eq 409 -and $uDupMail.Json.statusMessage -eq 'A User With This Email Already Exists.' -and $uDupAcutis.Status -eq 409 -and [int](SqlValue "SELECT COUNT(*) FROM dbo.Diocese WHERE Id = $d1 AND Code = N'E2E-001B' AND Name = N'E2E Diocese One Renamed'") -eq 1) "$($uDupCode.Status) $($uDupName.Status) $($uDupMail.Status) $($uDupAcutis.Status)"
    $logo2 = JpegBytes 150
    $oldLogoPath = Join-Path $logoFolder (SqlValue "SELECT LogoFileName FROM dbo.Diocese WHERE Id = $d1")
    $uLogo = CallForm 'PUT' 'Diocese/UpdateDiocese' (DioceseForm 'E2E-001B' 'E2E Diocese One Renamed' "e2e-d1-new-admin$suffix" @{ id = "$d1"; password = $null; confirmPassword = $null }) (Logo 'new.jpeg' $logo2 'image/jpeg') $tokA
    $newName = SqlValue "SELECT LogoFileName FROM dbo.Diocese WHERE Id = $d1"
    $pic2 = GetFile "Diocese/GetLogo?id=$d1" $tokA
    Check 'API-4.6' 'A new logo replaces the old one: the new file is stored under a new server-chosen name, the replaced file is removed from the folder, GetLogo serves the new image as image/jpeg' ($uLogo.Status -eq 200 -and $newName -match '^[0-9a-f]{32}\.jpeg$' -and (Test-Path (Join-Path $logoFolder $newName)) -and -not (Test-Path $oldLogoPath) -and $pic2.Type -eq 'image/jpeg' -and $pic2.Bytes.Length -eq 150) "name=$newName old removed=$(-not (Test-Path $oldLogoPath))"
    $uRemove = CallForm 'PUT' 'Diocese/UpdateDiocese' (DioceseForm 'E2E-001B' 'E2E Diocese One Renamed' "e2e-d1-new-admin$suffix" @{ id = "$d1"; removeLogo = 'true'; password = $null; confirmPassword = $null }) $null $tokA
    Check 'API-4.7' 'RemoveLogo clears the column and removes the file; GetLogo then answers 404' ($uRemove.Status -eq 200 -and [string](SqlValue "SELECT ISNULL(LogoFileName, 'NULL') FROM dbo.Diocese WHERE Id = $d1") -eq 'NULL' -and -not (Test-Path (Join-Path $logoFolder $newName)) -and (GetFile "Diocese/GetLogo?id=$d1" $tokA).Status -eq 404) ''
    $files2 = @(LogoFiles).Count
    $uBadLogo = CallForm 'PUT' 'Diocese/UpdateDiocese' (DioceseForm 'E2E-001B' 'E2E Diocese One Renamed' "e2e-d1-new-admin$suffix" @{ id = "$d1"; password = $null; confirmPassword = $null }) (Logo 'evil.png' ([Text.Encoding]::ASCII.GetBytes('<html></html>')) 'image/png') $tokA
    $uConflictLogo = CallForm 'PUT' 'Diocese/UpdateDiocese' (DioceseForm 'E2E-C1' 'E2E Diocese One Renamed' "e2e-d1-new-admin$suffix" @{ id = "$d1"; password = $null; confirmPassword = $null }) (Logo 'ok.png' (PngBytes 90) 'image/png') $tokA
    Check 'API-4.8' 'A refused update (invalid logo 400, duplicate code 409 with a logo attached) stores no file' ($uBadLogo.Status -eq 400 -and $uConflictLogo.Status -eq 409 -and @(LogoFiles).Count -eq $files2) "files=$(@(LogoFiles).Count) expected=$files2"
    $u404 = CallForm 'PUT' 'Diocese/UpdateDiocese' (DioceseForm 'E2E-X1' 'E2E Unknown' "e2e-x1$suffix" @{ id = '999999999'; password = $null; confirmPassword = $null }) $null $tokA
    $u422 = CallForm 'PUT' 'Diocese/UpdateDiocese' (DioceseForm 'E2E-001B' 'E2E Diocese One Renamed' "e2e-d1-new-admin$suffix" @{ id = "$d1"; stateId = $null; password = $null; confirmPassword = $null }) $null $tokA
    $u400 = CallForm 'PUT' 'Diocese/UpdateDiocese' (DioceseForm 'E2E-001B' 'E2E Diocese One Renamed' "e2e-d1-new-admin$suffix" @{ id = '0'; password = $null; confirmPassword = $null }) $null $tokA
    $u400pw = CallForm 'PUT' 'Diocese/UpdateDiocese' (DioceseForm 'E2E-001B' 'E2E Diocese One Renamed' "e2e-d1-new-admin$suffix" @{ id = "$d1"; password = 'weak'; confirmPassword = 'weak' }) $null $tokA
    $messages.Add($u404.Json.statusMessage)
    $messages.Add($u422.Json.statusMessage)
    Check 'API-4.9' 'Update of an unknown id answers 404 "No Record Found."; a country with states and no state 422; id 0 and a weak new password 400' ($u404.Status -eq 404 -and $u404.Json.statusMessage -eq 'No Record Found.' -and $u422.Status -eq 422 -and $u422.Json.statusMessage -eq 'State Is Required For The Selected Country.' -and $u400.Status -eq 400 -and $u400pw.Status -eq 400) "$($u404.Status) $($u422.Status) $($u400.Status) $($u400pw.Status)"
    # A diocese with no administrator account (made by SQL, like one created before script 028 with no portal account).
    $noAdmin = [int](SqlValue "INSERT INTO dbo.Diocese (Code, Name) OUTPUT INSERTED.Id VALUES (N'E2E-NA', N'E2E No Admin Diocese')")
    $naForm = DioceseForm 'E2E-NA' 'E2E No Admin Diocese' "e2e-na-admin$suffix" @{ id = "$noAdmin"; password = $null; confirmPassword = $null }
    $na1 = CallForm 'PUT' 'Diocese/UpdateDiocese' $naForm $null $tokA
    $naForm2 = DioceseForm 'E2E-NA' 'E2E No Admin Diocese' "e2e-na-admin$suffix" @{ id = "$noAdmin" }
    $na2 = CallForm 'PUT' 'Diocese/UpdateDiocese' $naForm2 $null $tokA
    $naRow = Row "SELECT ISNULL(CAST(d.AdminUserId AS varchar(10)), 'NULL'), u.Email, u.PrimaryRoleId, u.HasDiocesePortalAccess, u.DioceseId FROM dbo.Diocese d LEFT JOIN dbo.UserDetails u ON u.Id = d.AdminUserId WHERE d.Id = $noAdmin"
    $messages.Add($na1.Json.statusMessage)
    Check 'API-4.10' 'A diocese without an administrator account: an update without a password answers 422 "A Password Is Required To Create The Administrator Account Of This Diocese." (nothing changes); with a password it creates the account (role 1, portal access) and links it' ($na1.Status -eq 422 -and $na1.Json.statusMessage -eq 'A Password Is Required To Create The Administrator Account Of This Diocese.' -and $na2.Status -eq 200 -and $naRow[0] -ne 'NULL' -and $naRow[1] -eq "e2e-na-admin$suffix" -and $naRow[2] -eq '1' -and $naRow[3] -eq '1' -and $naRow[4] -eq "$noAdmin") "$($na1.Status) $($na2.Status) row=$($naRow -join '|')"

    # ===================== Delete (API-5) =====================
    $secondUserDel = Call 'DELETE' "Diocese/DeleteDiocese?id=$d1" $null $tokRW
    $messages.Add($secondUserDel.Json.statusMessage)
    Check 'API-5.1' 'Delete is refused (409, the catalog message) while the diocese has users other than its administrator; the diocese and every account are unchanged' ($secondUserDel.Status -eq 409 -and $secondUserDel.Json.statusMessage -eq 'This Diocese Cannot Be Deleted Because It Still Has Parishes, Vicariates, Mission Parishes Or Users.' -and [int](SqlValue "SELECT COUNT(*) FROM dbo.UserDetails WHERE DioceseId = $d1 AND IsDeleted = 0") -eq 4 -and [int](SqlValue "SELECT COUNT(*) FROM dbo.Diocese WHERE Id = $d1 AND IsDeleted = 0") -eq 1) "status=$($secondUserDel.Status)"
    $guardList = Call 'GET' "Diocese/GetDioceses?search=E2E-001B" $null $tokA
    Check 'API-5.2' 'The list marks that diocese InUse (the grid disables Delete)' ($guardList.Json.resultData.items[0].inUse -eq $true) ''
    # a diocese with a vicariate, one with a parish and one with a mission parish (SQL), each with only its administrator
    $gd = @()
    foreach ($k in 1..3) {
        $r = CallForm 'POST' 'Diocese/SaveDiocese' (DioceseForm "E2E-G$k" "E2E Guard $k" "e2e-g$k-admin$suffix") (Logo 'g.png' (PngBytes 80) 'image/png') $tokA
        $gd += [int]$r.Json.resultData
    }
    Sql "INSERT INTO dbo.Vicariate (DioceseId, Code, Name, StartedOn, EstablishedOn, Mobile, Email) VALUES ($($gd[0]), N'E2E-V1', N'E2E Vicariate', '2000-01-01', '2000-01-01', N'(555) 000-0000', N'v$suffix');
         INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email) VALUES
           ($($gd[1]), N'E2E-P1', N'E2E Parish', N'St E2E', '2000-01-01', '2000-01-01', N'1 Parish Road', N'Parishville', 5, N'95014', 1, N'(555) 000-0000', N'p1$suffix'),
           ($($gd[2]), N'E2E-P2', N'E2E Main Parish', N'St E2E', '2000-01-01', '2000-01-01', N'1 Parish Road', N'Parishville', 5, N'95014', 1, N'(555) 000-0000', N'p2$suffix');
         INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email) SELECT $($gd[2]), Id, N'E2E-M1', N'E2E Mission', N'St E2E', '2000-01-01', '2000-01-01', N'1 Parish Road', N'Parishville', 5, N'95014', 1, N'(555) 000-0000', N'm1$suffix' FROM dbo.Parish WHERE Code = N'E2E-P2' AND DioceseId = $($gd[2]);
" | Out-Null
    $gdel = @((Call 'DELETE' "Diocese/DeleteDiocese?id=$($gd[0])" $null $tokA), (Call 'DELETE' "Diocese/DeleteDiocese?id=$($gd[1])" $null $tokA), (Call 'DELETE' "Diocese/DeleteDiocese?id=$($gd[2])" $null $tokA))
    Check 'API-5.3' 'Delete is refused (409) for a diocese with a vicariate, with a parish, and with a mission parish; the diocese and its administrator are not deleted, the logo file is kept' (@($gdel | Where-Object { $_.Status -ne 409 }).Count -eq 0 -and [int](SqlValue "SELECT COUNT(*) FROM dbo.Diocese WHERE Id IN ($($gd -join ',')) AND IsDeleted = 0") -eq 3 -and [int](SqlValue "SELECT COUNT(*) FROM dbo.UserDetails WHERE DioceseId IN ($($gd -join ',')) AND IsDeleted = 0") -eq 3 -and [int](SqlValue "SELECT COUNT(*) FROM dbo.Diocese WHERE Id IN ($($gd -join ',')) AND LogoFileName IS NOT NULL") -eq 3) (($gdel | ForEach-Object { $_.Status }) -join ' ')
    # the parish guard ignores deleted rows: soft delete the vicariate and the parishes, then the delete goes through
    Sql "UPDATE dbo.Vicariate SET IsDeleted = 1 WHERE DioceseId = $($gd[0]); UPDATE dbo.Parish SET IsDeleted = 1 WHERE DioceseId IN ($($gd[1]), $($gd[2]));" | Out-Null
    $untouched0 = [int](SqlValue "SELECT COUNT(*) FROM dbo.UserDetails WHERE IsDeleted = 0 AND Email NOT LIKE N'%$suffix'")
    $logoG1 = Join-Path $logoFolder (SqlValue "SELECT LogoFileName FROM dbo.Diocese WHERE Id = $($gd[0])")
    $adminG1 = [int](SqlValue "SELECT AdminUserId FROM dbo.Diocese WHERE Id = $($gd[0])")
    $del1 = Call 'DELETE' "Diocese/DeleteDiocese?id=$($gd[0])" $null $tokRW
    $messages.Add($del1.Json.statusMessage)
    $delRow = Row "SELECT d.IsDeleted, CASE WHEN d.LogoFileName IS NULL THEN 0 ELSE 1 END, d.UpdatedBy, u.IsDeleted, u.UpdatedBy FROM dbo.Diocese d INNER JOIN dbo.UserDetails u ON u.Id = $adminG1 WHERE d.Id = $($gd[0])"
    $after = Call 'GET' "Diocese/GetDiocese?id=$($gd[0])" $null $tokA
    $afterUsers = Call 'GET' "Diocese/GetDioceseUsers?id=$($gd[0])" $null $tokA
    $afterLogo = GetFile "Diocese/GetLogo?id=$($gd[0])" $tokA
    $afterList = Call 'GET' 'Diocese/GetDioceses?search=E2E-G1' $null $tokA
    $signInRows = @(& sqlcmd -C -I -b -h -1 -W -s '|' -Q "SET NOCOUNT ON; EXEC Diocese.usp_Authentication_GetUser @Email = N'e2e-g1-admin$suffix'" | Where-Object { $_ -match '^\d+\|' })
    Check 'API-5.4' 'A diocese with only its administrator (deleted vicariate and parishes do not count) is deleted: 200 "Deleted Successfully."; the diocese and its administrator account are soft deleted by the signed-in user, the logo file is removed, GetDiocese / GetDioceseUsers / GetLogo answer 404, the list no longer shows it, the Diocese portal no longer finds the account, and no other account was touched' ($del1.Status -eq 200 -and $del1.Json.statusMessage -eq 'Deleted Successfully.' -and $delRow[0] -eq '1' -and $delRow[1] -eq '0' -and $delRow[2] -eq "$idRW" -and $delRow[3] -eq '1' -and $delRow[4] -eq "$idRW" -and -not (Test-Path $logoG1) -and $after.Status -eq 404 -and $afterUsers.Status -eq 404 -and $afterLogo.Status -eq 404 -and $afterList.Json.resultData.totalCount -eq 0 -and $signInRows.Count -eq 0 -and [int](SqlValue "SELECT COUNT(*) FROM dbo.UserDetails WHERE IsDeleted = 0 AND Email NOT LIKE N'%$suffix'") -eq $untouched0) "status=$($del1.Status) row=$($delRow -join '|') signInRows=$($signInRows.Count)"
    $del1again = Call 'DELETE' "Diocese/DeleteDiocese?id=$($gd[0])" $null $tokA
    $delUnknown = Call 'DELETE' 'Diocese/DeleteDiocese?id=999999999' $null $tokA
    $messages.Add($del1again.Json.statusMessage)
    Check 'API-5.5' 'Deleting a diocese that is already deleted, or does not exist, answers 404 "No Record Found." (the legacy always said success)' ($del1again.Status -eq 404 -and $del1again.Json.statusMessage -eq 'No Record Found.' -and $delUnknown.Status -eq 404) "$($del1again.Status) $($delUnknown.Status)"
    $reuse = CallForm 'POST' 'Diocese/SaveDiocese' (DioceseForm 'E2E-G1' 'E2E Guard 1' "e2e-g1-admin$suffix") $null $tokA
    Check 'API-5.6' 'The code, the name and the administrator e-mail of a deleted diocese can be used again (the unique indexes cover live rows only)' ($reuse.Status -eq 201) "status=$($reuse.Status)"
    $noRightsLeft = [int](SqlValue "SELECT COUNT(*) FROM Diocese.ModuleRight WHERE DioceseId = $($gd[0])")
    Check 'API-5.7' 'The default rights, settings and the diocese row of the deleted diocese are kept (soft delete: nothing hard-deleted behind the diocese)' ($noRightsLeft -eq $defaultRows -and [int](SqlValue "SELECT COUNT(*) FROM Diocese.DioceseSetting WHERE DioceseId = $($gd[0])") -eq 1) "rights=$noRightsLeft"

    # ===================== Messages and secrets (API-7) =====================
    $messages.Add($c1.Json.statusMessage)
    Check 'API-7.1' 'Every message the API sent in this run is Title Case and ends with a period' (@($messages | Where-Object { -not (IsTitleCase $_) }).Count -eq 0) ((($messages | Where-Object { -not (IsTitleCase $_) }) | Select-Object -Unique) -join ' | ')
    $text = $allRaw.ToString()
    Check 'API-7.2' 'No password, encrypted password or hash, or stack trace appears in any answer of this run (the typed passwords, "passwordHash", "passwordEncrypted")' ($text -notmatch '"passwordEncrypted"' -and $text -notmatch '"passwordHash"' -and $text -notmatch [regex]::Escape($tempPassword) -and $text -notmatch [regex]::Escape($strongPassword) -and $text -notmatch [regex]::Escape($newPassword) -and $text -notmatch 'System\.' -and $text -notmatch 'at CatholicConnect') ''
    $docs = Call 'GET' '../../swagger/docs.json'
    Check 'API-7.3' 'The Swagger document list answers 200' ($docs.Status -eq 200) "status=$($docs.Status)"

    # ===================== Database: no dynamic SQL, plan on 100,000 rows (DB-1) =====================
    $script = Join-Path (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))))) 'Source\Database\2.Script\047_ParishAcutis_Diocese_PasswordEncrypted.sql'
    if (Test-Path $script) {
        $code = (Get-Content $script) | Where-Object { $_ -notmatch '^\s*--' }
        $dyn = @($code | Select-String -Pattern 'sp_executesql|EXEC\s*\(|EXECUTE\s*\(|EXEC\s+@|EXECUTE\s+@')
        Check 'DB-1.1' 'The procedure has no dynamic SQL (no sp_executesql, no EXEC of a built string) and no SELECT *' ($dyn.Count -eq 0 -and @($code | Select-String -Pattern 'SELECT\s+\*').Count -eq 0) "script=$([IO.Path]::GetFileName($script))"
    }
    else { Check 'DB-1.1' 'The procedure has no dynamic SQL' $false "script not found: $script" }

    $seed = @'
SET NOCOUNT ON;
DECLARE @d0 int = (SELECT COUNT(*) FROM dbo.Diocese), @u0 int = (SELECT COUNT(*) FROM dbo.UserDetails);
BEGIN TRANSACTION;
;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b CROSS JOIN sys.all_objects c)
INSERT INTO dbo.Diocese (Code, Name, StartedOn, EstablishedOn, Mobile, AddressLine1, City, Email, IsClosed)
SELECT N'SEED/' + CAST(i AS nvarchar(10)), N'Seed Diocese ' + CAST(i AS nvarchar(10)), DATEADD(DAY, i % 20000, '1900-01-01'), DATEADD(DAY, (i * 7) % 20000, '1900-01-01'), N'(555) 000-0000', N'1 Seed Street', N'Seedville', N'seed@seed.local', CASE WHEN i % 10 = 0 THEN 1 ELSE 0 END FROM n;
DECLARE @sd int = (SELECT Id FROM dbo.Diocese WHERE Code = N'SEED/50000');
;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b CROSS JOIN sys.all_objects c)
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, HasDiocesePortalAccess)
SELECT @sd, N'seed' + CAST(i AS nvarchar(10)) + N'@seed.local', 0x00, N'First' + CAST(i % 5000 AS nvarchar(10)), N'Last' + CAST(i % 7000 AS nvarchar(10)), CASE WHEN i % 3 = 0 THEN 6 ELSE 7 END, CASE WHEN i % 9 = 0 THEN 0 ELSE 1 END, 1 FROM n;
UPDATE STATISTICS dbo.Diocese; UPDATE STATISTICS dbo.UserDetails;
CREATE TABLE #t (Label nvarchar(40), Ms int);
DECLARE @s datetime2;
EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 5; -- warm-up: compiles the procedure
EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 7, @Id = @sd, @PageNumber = 1, @PageSize = 5;
SET @s = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20; INSERT #t VALUES (N'list name page 1', DATEDIFF(MILLISECOND, @s, SYSUTCDATETIME()));
SET @s = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 5, @PageNumber = 5000, @PageSize = 20; INSERT #t VALUES (N'list name deep page', DATEDIFF(MILLISECOND, @s, SYSUTCDATETIME()));
SET @s = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20, @SortDescending = 1; INSERT #t VALUES (N'list name desc', DATEDIFF(MILLISECOND, @s, SYSUTCDATETIME()));
SET @s = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20, @SortBy = N'code'; INSERT #t VALUES (N'list code', DATEDIFF(MILLISECOND, @s, SYSUTCDATETIME()));
SET @s = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20, @SortBy = N'startedOn', @SortDescending = 1; INSERT #t VALUES (N'list startedOn desc', DATEDIFF(MILLISECOND, @s, SYSUTCDATETIME()));
SET @s = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20, @SortBy = N'establishedOn'; INSERT #t VALUES (N'list establishedOn', DATEDIFF(MILLISECOND, @s, SYSUTCDATETIME()));
SET @s = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20, @Search = N'Seed Diocese 77'; INSERT #t VALUES (N'list name search', DATEDIFF(MILLISECOND, @s, SYSUTCDATETIME()));
SET @s = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20, @Search = N'SEED/123'; INSERT #t VALUES (N'list code search', DATEDIFF(MILLISECOND, @s, SYSUTCDATETIME()));
SET @s = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20, @IsClosed = 1; INSERT #t VALUES (N'list closed filter', DATEDIFF(MILLISECOND, @s, SYSUTCDATETIME()));
SET @s = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20, @Search = N'Seed', @SortBy = N'code', @IsClosed = 0; INSERT #t VALUES (N'list search+sort+filter', DATEDIFF(MILLISECOND, @s, SYSUTCDATETIME()));
SET @s = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 7, @Id = @sd, @PageNumber = 1, @PageSize = 20; INSERT #t VALUES (N'users name page 1', DATEDIFF(MILLISECOND, @s, SYSUTCDATETIME()));
SET @s = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 7, @Id = @sd, @PageNumber = 500, @PageSize = 20; INSERT #t VALUES (N'users name deep page', DATEDIFF(MILLISECOND, @s, SYSUTCDATETIME()));
SET @s = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 7, @Id = @sd, @PageNumber = 1, @PageSize = 20, @SortBy = N'email', @SortDescending = 1; INSERT #t VALUES (N'users email desc', DATEDIFF(MILLISECOND, @s, SYSUTCDATETIME()));
SET @s = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 7, @Id = @sd, @PageNumber = 1, @PageSize = 20, @SortBy = N'role'; INSERT #t VALUES (N'users role', DATEDIFF(MILLISECOND, @s, SYSUTCDATETIME()));
SET @s = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 7, @Id = @sd, @PageNumber = 1, @PageSize = 20, @SortBy = N'status'; INSERT #t VALUES (N'users status', DATEDIFF(MILLISECOND, @s, SYSUTCDATETIME()));
SET @s = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 7, @Id = @sd, @PageNumber = 1, @PageSize = 20, @Search = N'Last123'; INSERT #t VALUES (N'users search last name', DATEDIFF(MILLISECOND, @s, SYSUTCDATETIME()));
SET @s = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 7, @Id = @sd, @PageNumber = 1, @PageSize = 20, @Search = N'seed99'; INSERT #t VALUES (N'users search e-mail', DATEDIFF(MILLISECOND, @s, SYSUTCDATETIME()));
SELECT N'TIMING ' + Label + N' ' + CAST(Ms AS nvarchar(10)) FROM #t;
ROLLBACK TRANSACTION;
SELECT N'ROWS ' + CAST((SELECT COUNT(*) FROM dbo.Diocese) - @d0 AS nvarchar(10)) + N' ' + CAST((SELECT COUNT(*) FROM dbo.UserDetails) - @u0 AS nvarchar(10));
'@
    $seedFile = Join-Path ([IO.Path]::GetTempPath()) ('e2e-phase3-plan-' + [Guid]::NewGuid().ToString('N') + '.sql')
    Set-Content -Path $seedFile -Value $seed -Encoding UTF8
    try { $planOut = & sqlcmd -C -I -b -h -1 -W -i $seedFile } finally { Remove-Item $seedFile -Force -ErrorAction SilentlyContinue }
    $timings = @($planOut | Where-Object { $_ -like 'TIMING *' } | ForEach-Object { $p = $_.Substring(7); $i = $p.LastIndexOf(' '); [pscustomobject]@{ Label = $p.Substring(0, $i); Ms = [int]$p.Substring($i + 1) } })
    $rowsLine = @($planOut | Where-Object { $_ -like 'ROWS *' })[0]
    Check 'DB-1.2' 'Every list call answers within 400 ms with 100,000 dioceses and 100,000 users of one diocese in the tables (sorts in both directions, searches, filters, deep pages), and the 200,000 seeded rows are rolled back (row counts back to the start)' ($timings.Count -eq 17 -and @($timings | Where-Object { $_.Ms -gt 400 }).Count -eq 0 -and $rowsLine -eq 'ROWS 0 0') ((($timings | ForEach-Object { "$($_.Label)=$($_.Ms)ms" }) -join '; ') + " | $rowsLine")
    Check 'DB-1.3' 'The rolled-back seed left nothing behind (no "Seed" diocese or user)' ([int](SqlValue "SELECT (SELECT COUNT(*) FROM dbo.Diocese WHERE Code LIKE N'SEED/%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'%@seed.local')") -eq 0) ''
}
finally {
    if ($null -ne $dioceseApi) {
        foreach ($listener in @(Get-NetTCPConnection -LocalPort 5083 -State Listen -ErrorAction SilentlyContinue)) { Stop-Process -Id $listener.OwningProcess -Force -ErrorAction SilentlyContinue }
        Stop-Process -Id $dioceseApi.Id -Force -ErrorAction SilentlyContinue
    }
    try { Cleanup; if ($grantedRights) { RestoreAcutisRights } } catch { Write-Output "cleanup failed: $($_.Exception.Message)" }
}

$failed = @($results | Where-Object { -not $_.Ok }).Count
Write-Output ''
Write-Output ('{0} cases, {1} passed, {2} failed' -f $results.Count, ($results.Count - $failed), $failed)
exit $failed
