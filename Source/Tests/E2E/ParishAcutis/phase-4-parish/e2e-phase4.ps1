# End-to-end checks of phase 4 (Acutis parish management: the Parish controller of ParishAcutis, and the Diocese-name conflict of the Diocese service) against a
# RUNNING ParishAcutis API and a database. Case list: .claude/phases/ParishAcutis/phase-4-parish/TEST.md.
#
# Prerequisites: the ParishAcutis API is running (direct: dotnet run --project Source/Backend/src/Services/ParishAcutis/CatholicConnect.ParishAcutis.API --launch-profile http --no-build;
# behind the gateway: the same project with --launch-profile https plus the gateway, then ACUTIS_API_BASE=http://localhost:5080/parish-acutis/api/v1 and E2E_VIA_GATEWAY=1),
# scripts 019 to 035, 050 and 051 are applied, and ApplicationFilePath:Doc_BasePath of the API points at the folder given by $env:ACUTIS_DOC_BASE (default D:\CatholicConnectData\ParishAcutis,
# the development value). No account or password of the system is needed: the script creates its own temporary fictional accounts (e-mail ending @e2e.catholicconnect.local,
# a random password made in the script, stored through dbo.usp_Password_Encrypt as PasswordEncrypted, script 050; the Acutis accounts are rows of ParishAcutis.UserDetails, script 051,
# the Diocese and Parish accounts rows of dbo.UserDetails), its own temporary dioceses and parishes (code and name starting with "E2E4")
# and removes everything it created in the finally block (parishes, mission parishes, clergy rows, accounts, dioceses with their settings and rights, the logo files, the rights
# of the Acutis roles 2 and 3 on the Parish feature). Secrets are never written in this file: the database comes from the environment of the shell that runs it.
#   $env:SQLCMDSERVER, $env:SQLCMDDBNAME, and for a SQL login $env:SQLCMDUSER, $env:SQLCMDPASSWORD (without them sqlcmd uses the Windows account)
#   $env:E2E_CONNECTION_STRING   optional: the connection string handed to the Diocese API that the script starts on port 5083 (default: built from the SQLCMD variables)
# Optional: $env:ACUTIS_API_BASE (default http://localhost:5081/api/v1), $env:ACUTIS_DOC_BASE, $env:E2E_VIA_GATEWAY=1 (the Diocese API is then started with https and called through
# the gateway at http://localhost:5080/diocese/api/v1), $env:E2E_SKIP_DIOCESE_API=1 (do not start the Diocese API on port 5083: the Diocese portal cases are skipped).
#
# What it touches besides its own rows, and puts back in the finally block: the rights rows of the Acutis roles 2 to 5 are snapshotted first, role 2 (Read Only) and role 3
# (Read/Write) get the Parish feature (4) for the run (marked by CreatedBy = -99999) and everything is put back afterwards. Acutis roles (script 051): 1 Acutis Admin, 2 Member
# Service, 3 Developer PM, 4 Developer, 5 Clerical (the legacy 36 to 40). The last block (DB-1) inserts 100 dioceses, 100,000 parishes (and 2,000 mission parishes) and 100,000 users of one parish
# inside a transaction, times every list call of the procedure and rolls the transaction back.
# Result: one line per case (PASS / FAIL) and a count; the exit code is the number of failures.

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$base = if ($env:ACUTIS_API_BASE) { $env:ACUTIS_API_BASE } else { 'http://localhost:5081/api/v1' }
$viaGateway = [bool]$env:E2E_VIA_GATEWAY
$dioceseBase = if ($viaGateway) { 'http://localhost:5080/diocese/api/v1' } else { 'http://localhost:5083/api/v1' }
$docBase = if ($env:ACUTIS_DOC_BASE) { $env:ACUTIS_DOC_BASE } else { 'D:\CatholicConnectData\ParishAcutis' }
$logoFolder = Join-Path $docBase 'Parishes\Logos'
$results = New-Object System.Collections.Generic.List[object]
$allRaw = New-Object System.Text.StringBuilder
$http = New-Object System.Net.Http.HttpClient
$http.Timeout = [TimeSpan]::FromSeconds(90)

function Call([string]$Method, [string]$Path, $Body = $null, [string]$Token = $null, [string]$Root = $base) {
    $headers = @{}
    if ($Token) { $headers['Authorization'] = "Bearer $Token" }
    $args2 = @{ Uri = "$Root/$Path"; Method = $Method; Headers = $headers; UseBasicParsing = $true; ContentType = 'application/json' }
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

# A multipart/form-data request (the parish and diocese forms). A field whose value is an array is sent once per item. $File = @{ Name; Bytes; Type } or $null; the part is "logo".
function FormRequest([string]$Method, [string]$Path, [hashtable]$Fields, $File = $null, [string]$Token = $null) {
    $content = New-Object System.Net.Http.MultipartFormDataContent
    foreach ($k in $Fields.Keys) {
        foreach ($v in @($Fields[$k])) { $content.Add((New-Object System.Net.Http.StringContent([string]$v)), $k) }
    }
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

function CallFormsTogether($Requests) {
    $tasks = @($Requests | ForEach-Object { $http.SendAsync($_) })
    [Threading.Tasks.Task]::WaitAll([Threading.Tasks.Task[]]$tasks)
    return @($tasks | ForEach-Object { ReadResponse $_.Result })
}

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

function Sql([string]$Query) { & sqlcmd -C -I -b -h -1 -W -Q "SET NOCOUNT ON; $Query" }
function SqlValue([string]$Query) { return ((Sql $Query) | Select-Object -First 1) }
function Row([string]$Query) {
    $line = (& sqlcmd -C -I -b -h -1 -W -s '|' -Q "SET NOCOUNT ON; $Query") | Select-Object -First 1
    if ($null -eq $line) { return @() }
    return @($line -split '\|')
}
function Column([string]$Query) { return @(Sql $Query | Where-Object { $_ -ne '' }) }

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
$dioceseLogosBefore = @()
$dioceseLogoFolder = Join-Path $docBase 'Dioceses\Logos'
if (Test-Path $dioceseLogoFolder) { $dioceseLogosBefore = @(Get-ChildItem $dioceseLogoFolder -File | ForEach-Object { $_.Name }) }

$stateA = [int](SqlValue 'SELECT TOP 1 Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id')
$stateB = [int](SqlValue "SELECT TOP 1 Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 AND Id <> $stateA ORDER BY Id")

function DioceseForm([string]$Code, [string]$Name, [string]$AdminEmail) {
    return @{
        code = $Code; name = $Name; startedOn = '2000-01-15'; establishedOn = '2001-06-01'; addressLine1 = '1 Cathedral Square'; city = 'Springfield'; stateId = "$stateA"
        zipCode = '95014-1234'; countryId = '1'; email = "office-$Code$suffix"; mobile = '(555) 123-4567'; isClosed = 'false'
        adminFirstName = 'Ada'; adminLastName = 'Admin'; adminGender = '1'; adminEmail = $AdminEmail; password = $strongPassword; confirmPassword = $strongPassword
    }
}

function ParishForm([int]$DioceseId, [string]$Code, [string]$Name, [string]$ParishEmail, [string]$AdminEmail, [hashtable]$Over = @{}) {
    $f = @{
        dioceseId = "$DioceseId"; code = $Code; name = $Name; patron = 'Our Lady of Fatima 2'; startedOn = '1990-03-01'; establishedOn = '1991-05-02'
        addressLine1 = '2 Church Road'; addressLine2 = 'Unit 3'; city = "Saint-Louis 2"; stateId = "$stateA"; zipCode = '95014-1234'; countryId = '1'
        mobile = '(555) 222-3333'; landline = '(555) 222-3334'; email = $ParishEmail; website = 'https://e2e.catholicconnect.local'; isMemberRegistrationEnabled = 'true'
        adminFirstName = 'Pat'; adminLastName = 'Parish'; adminGender = '0'; adminEmail = $AdminEmail; password = $strongPassword; confirmPassword = $strongPassword
    }
    foreach ($k in $Over.Keys) { if ($null -eq $Over[$k]) { $f.Remove($k) } else { $f[$k] = $Over[$k] } }
    return $f
}

function ParishRow([int]$Id) {
    return Row "SELECT DioceseId, Code, Name, Patron, CONVERT(varchar(10), StartedOn, 23), CONVERT(varchar(10), EstablishedOn, 23), AddressLine1, ISNULL(AddressLine2, 'NULL'), City, StateId, ZipCode, CountryId, Mobile, ISNULL(Landline, 'NULL'), Email, ISNULL(Website, 'NULL'), IsMemberRegistrationEnabled, CASE WHEN LogoFileName IS NULL THEN 0 ELSE 1 END, ISNULL(CAST(CreatedBy AS varchar(10)), 'NULL'), ISNULL(CAST(UpdatedBy AS varchar(10)), 'NULL'), IsDeleted, ISNULL(CAST(AdminUserId AS varchar(10)), 'NULL'), ISNULL(CAST(PastorId AS varchar(10)), 'NULL') FROM dbo.Parish WHERE Id = $Id"
}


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
    $in = "(SELECT Id FROM dbo.Diocese WHERE Name LIKE N'E2E4%' OR Code LIKE N'E2E4%')"
    $par = "(SELECT Id FROM dbo.Parish WHERE DioceseId IN $in)"
    Sql "DELETE FROM Parish.Family WHERE ParishId IN $par;
         DELETE FROM dbo.ParishClergy WHERE ParishId IN $par;
         UPDATE dbo.Parish SET AdminUserId = NULL, PastorId = NULL, MainParishId = NULL WHERE DioceseId IN $in;
         UPDATE dbo.UserDetails SET ParishId = NULL WHERE ParishId IN $par;
         DELETE FROM dbo.Parish WHERE DioceseId IN $in;
         UPDATE dbo.Diocese SET AdminUserId = NULL, BishopId = NULL WHERE Id IN $in;
         DELETE FROM Diocese.ModuleRight WHERE DioceseId IN $in;
         DELETE FROM Diocese.DioceseSetting WHERE DioceseId IN $in;
         DELETE FROM dbo.Vicariate WHERE DioceseId IN $in;
         DELETE FROM dbo.UserRole WHERE UserId IN (SELECT Id FROM dbo.UserDetails WHERE Email LIKE N'%$suffix');
         DELETE FROM dbo.UserDetails WHERE Email LIKE N'%$suffix';
         DELETE FROM ParishAcutis.UserDetails WHERE Email LIKE N'%$suffix';
         DELETE FROM dbo.Diocese WHERE Name LIKE N'E2E4%' OR Code LIKE N'E2E4%';
         DELETE FROM ParishAcutis.ModuleRight WHERE CreatedBy = -99999;" | Out-Null
    foreach ($name in (LogoFiles)) { Remove-Item (Join-Path $logoFolder $name) -Force -ErrorAction SilentlyContinue }
    if (Test-Path $dioceseLogoFolder) {
        foreach ($f in @(Get-ChildItem $dioceseLogoFolder -File | Where-Object { $dioceseLogosBefore -notcontains $_.Name })) { Remove-Item $f.FullName -Force -ErrorAction SilentlyContinue }
    }
}

$dioceseApi = $null
try {
    Cleanup
    $baseline = @(Column "SELECT CAST(Id AS varchar(10)) + '|' + CAST(FeatureId AS varchar(10)) + '|' + CAST(AccessRight AS varchar(3)) FROM ParishAcutis.ModuleRight WHERE RoleId IN (2, 3, 4, 5) ORDER BY Id")
    # Rights for the access cases: role 2 Read Only, role 3 Read/Write on the Parish feature (4); role 4 has none (a row it already has on this feature is removed for the run and put back).
    Sql "UPDATE ParishAcutis.ModuleRight SET AccessRight = CASE RoleId WHEN 2 THEN 2 ELSE 1 END WHERE FeatureId = 4 AND RoleId IN (2, 3);
         DELETE FROM ParishAcutis.ModuleRight WHERE FeatureId = 4 AND RoleId = 4;
         INSERT INTO ParishAcutis.ModuleRight (RoleId, FeatureId, AccessRight, CreatedBy) SELECT v.RoleId, 4, v.AccessRight, -99999 FROM (VALUES (2, 2), (3, 1)) AS v (RoleId, AccessRight) WHERE NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight m WHERE m.RoleId = v.RoleId AND m.FeatureId = 4);" | Out-Null
    $grantedRights = $true
    # The password is stored reversibly encrypted (script 050: PasswordEncrypted, no hash): dbo.usp_Password_Encrypt makes the value. The Acutis accounts are rows of ParishAcutis.UserDetails (script 051).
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

    # Two temporary dioceses made through the Acutis diocese API (phase 3), with their Diocese portal administrators.
    $dA = CallForm 'POST' 'Diocese/SaveDiocese' (DioceseForm 'E2E4-DA' 'E2E4 Diocese Alpha' "e2e4-da-admin$suffix") $null $tokA
    $dB = CallForm 'POST' 'Diocese/SaveDiocese' (DioceseForm 'E2E4-DB' 'E2E4 Diocese Beta' "e2e4-db-admin$suffix") $null $tokA
    $dioA = [int]$dA.Json.resultData
    $dioB = [int]$dB.Json.resultData
    Check 'SETUP-2' 'Two temporary dioceses created (Alpha, Beta) with their administrators' ($dA.Status -eq 201 -and $dB.Status -eq 201 -and $dioA -gt 0 -and $dioB -gt 0 -and $dioA -ne $dioB) "alpha=$dioA beta=$dioB"
    # Priests of Alpha for the clergy cases: two free pastors, an associate pastor and an assistant pastor; a pastor of Beta.
    # Also a Parish portal style account (no diocese): its e-mail is the "e-mail already taken" case of API-3.1 (an Acutis user is not a conflict since script 051).
    Sql "DECLARE @pw varbinary(512); EXEC dbo.usp_Password_Encrypt @Password = N'$tempPassword', @PasswordEncrypted = @pw OUTPUT;
         INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess) VALUES
         ($dioA, N'e2e4-pastor1$suffix', @pw, N'Paul', N'Pastor', 6, 1), ($dioA, N'e2e4-pastor2$suffix', @pw, N'Peter', N'Pastor', 6, 1),
         ($dioA, N'e2e4-assoc$suffix', @pw, N'Anne', N'Associate', 11, 1), ($dioA, N'e2e4-assist$suffix', @pw, N'Andy', N'Assistant', 12, 1),
         ($dioB, N'e2e4-pastorb$suffix', @pw, N'Bob', N'PastorB', 6, 1), (NULL, N'e2e4-parishacct$suffix', @pw, N'Parish', N'Account', 7, 0);" | Out-Null
    $pastor1 = [int](SqlValue "SELECT Id FROM dbo.UserDetails WHERE Email = N'e2e4-pastor1$suffix'")
    $pastor2 = [int](SqlValue "SELECT Id FROM dbo.UserDetails WHERE Email = N'e2e4-pastor2$suffix'")
    $assoc = [int](SqlValue "SELECT Id FROM dbo.UserDetails WHERE Email = N'e2e4-assoc$suffix'")
    $assist = [int](SqlValue "SELECT Id FROM dbo.UserDetails WHERE Email = N'e2e4-assist$suffix'")
    $pastorB = [int](SqlValue "SELECT Id FROM dbo.UserDetails WHERE Email = N'e2e4-pastorb$suffix'")
    $parishCount0 = [int](SqlValue 'SELECT COUNT(*) FROM dbo.Parish')
    $accountCount0 = [int](SqlValue 'SELECT COUNT(*) FROM dbo.UserDetails')

    # ===================== Access (API-6) =====================
    $a = @(
        (Call 'GET' 'Parish/GetParishes'), (Call 'GET' 'Parish/GetParish?id=1'), (Call 'GET' 'Parish/GetParishOptions'), (Call 'GET' 'Parish/GetParishUsers?id=1'),
        (Call 'GET' 'Parish/GetLogo?id=1'), (Call 'POST' 'Parish/SaveParish' @{ code = 'E2E4-ANON' }), (Call 'PUT' 'Parish/UpdateParish' @{ id = 1 }),
        (Call 'DELETE' 'Parish/DeleteParish?id=1'), (Call 'GET' 'Parish/GetParishes' $null 'not.a.token')
    )
    Check 'API-6.1' 'Anonymous calls (all eight actions and a bad token) answer 401' (@($a | Where-Object { $_.Status -ne 401 }).Count -eq 0) (($a | ForEach-Object { $_.Status }) -join ' ')
    $no = @(
        (Call 'GET' 'Parish/GetParishes' $null $tokNo), (Call 'GET' 'Parish/GetParish?id=1' $null $tokNo), (Call 'GET' 'Parish/GetParishOptions' $null $tokNo),
        (Call 'GET' 'Parish/GetParishUsers?id=1' $null $tokNo), (Call 'DELETE' 'Parish/DeleteParish?id=1' $null $tokNo)
    )
    $noLogo = GetFile 'Parish/GetLogo?id=1' $tokNo
    $noSave = CallForm 'POST' 'Parish/SaveParish' (ParishForm $dioA 'E2E4-NORIGHT' 'E2E4 No Right' "e2e4-noright-p$suffix" "e2e4-noright-a$suffix") $null $tokNo
    $noUpdate = CallForm 'PUT' 'Parish/UpdateParish' (ParishForm $dioA 'E2E4-NORIGHT' 'E2E4 No Right' "e2e4-noright-p$suffix" "e2e4-noright-a$suffix" @{ id = '1' }) $null $tokNo
    Check 'API-6.2' 'A role WITHOUT the Parish right gets 403 on every action; nothing was created' ((@($no | Where-Object { $_.Status -ne 403 }).Count -eq 0) -and $noLogo.Status -eq 403 -and $noSave.Status -eq 403 -and $noUpdate.Status -eq 403 -and [int](SqlValue "SELECT COUNT(*) FROM dbo.Parish WHERE Code = N'E2E4-NORIGHT'") -eq 0 -and [int](SqlValue "SELECT COUNT(*) FROM dbo.UserDetails WHERE Email = N'e2e4-noright-a$suffix'") -eq 0) "list=$($no[0].Status) get=$($no[1].Status) options=$($no[2].Status) users=$($no[3].Status) del=$($no[4].Status) logo=$($noLogo.Status) save=$($noSave.Status) update=$($noUpdate.Status)"
    Check 'API-6.3' 'The 403 body carries the standard permission message' ($no[0].Json.statusMessage -eq 'You do not have permission to perform this action.') $no[0].Json.statusMessage
    $messages.Add($no[0].Json.statusMessage)
    $roRead = @((Call 'GET' 'Parish/GetParishes' $null $tokRO), (Call 'GET' 'Parish/GetParish?id=1' $null $tokRO), (Call 'GET' 'Parish/GetParishOptions' $null $tokRO), (Call 'GET' 'Parish/GetParishUsers?id=1' $null $tokRO))
    $roLogo = GetFile 'Parish/GetLogo?id=1' $tokRO
    Check 'API-6.4' 'Read Only can read: GetParishes and GetParishOptions answer 200, GetParish and GetParishUsers are not refused (200 or 404), GetLogo is not refused (404: no logo)' ($roRead[0].Status -eq 200 -and $roRead[2].Status -eq 200 -and ($roRead[1].Status -in 200, 404) -and ($roRead[3].Status -in 200, 404) -and $roLogo.Status -eq 404) (($roRead | ForEach-Object { $_.Status }) -join ' ')
    $roSave = CallForm 'POST' 'Parish/SaveParish' (ParishForm $dioA 'E2E4-RO' 'E2E4 Read Only' "e2e4-ro-p$suffix" "e2e4-ro-a$suffix") $null $tokRO
    $roUpdate = CallForm 'PUT' 'Parish/UpdateParish' (ParishForm $dioA 'E2E4-RO' 'E2E4 Read Only' "e2e4-ro-p$suffix" "e2e4-ro-a$suffix" @{ id = '1' }) $null $tokRO
    $roDelete = Call 'DELETE' 'Parish/DeleteParish?id=1' $null $tokRO
    Check 'API-6.5' 'Read Only cannot write: SaveParish, UpdateParish, DeleteParish answer 403; nothing changed' ($roSave.Status -eq 403 -and $roUpdate.Status -eq 403 -and $roDelete.Status -eq 403 -and [int](SqlValue "SELECT COUNT(*) FROM dbo.Parish WHERE Code = N'E2E4-RO'") -eq 0) "$($roSave.Status) $($roUpdate.Status) $($roDelete.Status)"

    # ===================== Create with the administrator, the pastor and the clergy (API-2) =====================
    $logo1 = PngBytes 200
    $form1 = ParishForm $dioA 'E2E4-P1' 'E2E4 Parish One' "e2e4-p1$suffix" "e2e4-p1-admin$suffix" @{ pastorId = "$pastor1"; associatePastorIds = @("$assoc"); assistantPastorIds = @("$assist"); createdBy = '99999'; adminUserId = '1'; userId = '1'; roleId = '2'; hasDiocesePortalAccess = 'true'; isDeleted = 'true'; passwordEncrypted = 'x'; mainParishId = '1' }
    $c1 = CallForm 'POST' 'Parish/SaveParish' $form1 (Logo 'my crest.PNG' $logo1 'image/png') $tokA
    $p1 = [int]$c1.Json.resultData
    $messages.Add($c1.Json.statusMessage)
    $row = ParishRow $p1
    $adminId1 = [int]$row[21]
    Check 'API-2.1' 'Create a parish with its administrator, pastor, clergy and a logo: 201 "Saved successfully." with the new id; every form column stored INCLUDING the state and the registration switch, the diocese as chosen, CreatedBy = the signed-in user (forged createdBy, adminUserId, userId, roleId, hasDiocesePortalAccess, isDeleted, mainParishId in the body ignored), AdminUserId and PastorId set, not a mission parish' ($c1.Status -eq 201 -and $c1.Json.statusMessage -eq 'Saved successfully.' -and $p1 -gt 0 -and $row[0] -eq "$dioA" -and $row[1] -eq 'E2E4-P1' -and $row[2] -eq 'E2E4 Parish One' -and $row[3] -eq 'Our Lady of Fatima 2' -and $row[4] -eq '1990-03-01' -and $row[5] -eq '1991-05-02' -and $row[6] -eq '2 Church Road' -and $row[7] -eq 'Unit 3' -and $row[8] -eq 'Saint-Louis 2' -and $row[9] -eq "$stateA" -and $row[10] -eq '95014-1234' -and $row[11] -eq '1' -and $row[12] -eq '(555) 222-3333' -and $row[13] -eq '(555) 222-3334' -and $row[14] -eq "e2e4-p1$suffix" -and $row[15] -eq 'https://e2e.catholicconnect.local' -and $row[16] -eq '1' -and $row[17] -eq '1' -and $row[18] -eq "$idA" -and $row[19] -eq 'NULL' -and $row[20] -eq '0' -and $adminId1 -gt 0 -and $row[22] -eq "$pastor1" -and [int](SqlValue "SELECT COUNT(*) FROM dbo.Parish WHERE MainParishId = $p1") -eq 0) "status=$($c1.Status) id=$p1 row=$($row -join '|')"
    $acc = Row "SELECT u.Email, CAST(dbo.fn_PasswordMatches(u.PasswordEncrypted, N'$strongPassword') AS int), CASE WHEN u.PasswordEncrypted = CAST(N'$strongPassword' AS varbinary(512)) THEN 1 ELSE 0 END, u.PrimaryRoleId, u.IsActive, u.IsLocked, u.IsDeleted, u.HasDiocesePortalAccess, (SELECT COUNT(*) FROM ParishAcutis.UserDetails a WHERE a.Email = u.Email), u.DioceseId, ISNULL(CAST(u.ParishId AS varchar(10)), 'NULL'), u.CreatedBy, u.Gender, u.FirstName, u.LastName, DATALENGTH(u.PasswordEncrypted) FROM dbo.UserDetails u WHERE u.Id = $adminId1"
    Check 'API-2.2' 'The parish administrator account: role 1, active, not locked, NO Diocese portal access and no Acutis user with that e-mail, DioceseId = the diocese, ParishId = the new parish, CreatedBy = the signed-in user, name and gender from the form; the password is stored only as PasswordEncrypted (dbo.fn_PasswordMatches confirms the typed password; the stored value is not the typed text)' ($acc[0] -eq "e2e4-p1-admin$suffix" -and $acc[1] -eq '1' -and $acc[2] -eq '0' -and $acc[3] -eq '1' -and $acc[4] -eq '1' -and $acc[5] -eq '0' -and $acc[6] -eq '0' -and $acc[7] -eq '0' -and $acc[8] -eq '0' -and $acc[9] -eq "$dioA" -and $acc[10] -eq "$p1" -and $acc[11] -eq "$idA" -and $acc[12] -eq '0' -and $acc[13] -eq 'Pat' -and $acc[14] -eq 'Parish' -and [int]$acc[15] -gt 60) "row=$($acc -join '|')"
    $hash1 = SqlValue "SELECT CONVERT(varchar(64), HASHBYTES('SHA2_256', PasswordEncrypted), 2) FROM dbo.UserDetails WHERE Id = $adminId1"
    $clergy = Column "SELECT CAST(UserId AS varchar(10)) + ':' + CAST(RoleId AS varchar(10)) FROM dbo.ParishClergy WHERE ParishId = $p1 ORDER BY RoleId"
    $pastorAccount = Row "SELECT ISNULL(CAST(ParishId AS varchar(10)), 'NULL'), ISNULL(CAST(UpdatedBy AS varchar(10)), 'NULL') FROM dbo.UserDetails WHERE Id = $pastor1"
    Check 'API-2.3' 'The clergy rows were written in the same transaction (associate pastor role 11, assistant pastor role 12) and the pastor''s account moved to the parish (ParishId, UpdatedBy = the signed-in user)' ($clergy.Count -eq 2 -and $clergy[0] -eq "${assoc}:11" -and $clergy[1] -eq "${assist}:12" -and $pastorAccount[0] -eq "$p1" -and $pastorAccount[1] -eq "$idA") "clergy=$($clergy -join ',') pastor=$($pastorAccount -join '|')"
    $logoName1 = SqlValue "SELECT LogoFileName FROM dbo.Parish WHERE Id = $p1"
    $logoPath1 = Join-Path $logoFolder $logoName1
    $stored = $null
    if (Test-Path $logoPath1) { $stored = [IO.File]::ReadAllBytes($logoPath1) }
    $served = GetFile "Parish/GetLogo?id=$p1" $tokRO
    Check 'API-2.4' 'The logo is stored under Doc_BasePath\Parishes\Logos with a server-chosen name (32 hex characters + the validated extension, nothing of the client name), the bytes equal the upload, and GetLogo serves it as image/png with nosniff to an authorised user (never a path)' ($logoName1 -match '^[0-9a-f]{32}\.png$' -and $null -ne $stored -and $stored.Length -eq 200 -and $served.Status -eq 200 -and $served.Type -eq 'image/png' -and $served.NoSniff -eq 'nosniff' -and $served.Bytes.Length -eq 200 -and $served.Bytes[199] -eq $logo1[199]) "name=$logoName1 served=$($served.Status) $($served.Type) $($served.NoSniff)"
    $anonLogo = GetFile "Parish/GetLogo?id=$p1"
    Check 'API-2.5' 'The logo is not public: an anonymous GetLogo answers 401' ($anonLogo.Status -eq 401) "status=$($anonLogo.Status)"

    # The new parish administrator is refused by the Diocese sign-in (the Diocese service, port 5083, needs HasDiocesePortalAccess = 1).
    $out = @(& sqlcmd -C -I -b -h -1 -W -s '|' -Q "SET NOCOUNT ON; EXEC Diocese.usp_Authentication_GetUser @Email = N'e2e4-p1-admin$suffix'" | Where-Object { $_ -match '^\d+\|' })
    $outDio = @(& sqlcmd -C -I -b -h -1 -W -s '|' -Q "SET NOCOUNT ON; EXEC Diocese.usp_Authentication_GetUser @Email = N'e2e4-da-admin$suffix'" | Where-Object { $_ -match '^\d+\|' })
    Check 'API-2.6' 'Diocese.usp_Authentication_GetUser finds NO account for the parish administrator (HasDiocesePortalAccess = 0) and finds the diocese administrator (control)' ($out.Count -eq 0 -and $outDio.Count -gt 0) "parishAdminRows=$($out.Count) dioceseAdminRows=$($outDio.Count)"
    if (-not $env:E2E_SKIP_DIOCESE_API) {
        $connectionString = $env:E2E_CONNECTION_STRING
        if (-not $connectionString) {
            $auth = if ($env:SQLCMDUSER) { "User Id=$($env:SQLCMDUSER);Password=$($env:SQLCMDPASSWORD);" } else { 'Integrated Security=true;' }
            $connectionString = "Server=$($env:SQLCMDSERVER);Database=$($env:SQLCMDDBNAME);${auth}MultipleActiveResultSets=True;Encrypt=True;TrustServerCertificate=true;"
        }
        $env:ConnectionStrings__ConnString = $connectionString
        $env:ASPNETCORE_URLS = if ($viaGateway) { 'https://localhost:5083' } else { 'http://localhost:5083' }
        $env:ASPNETCORE_ENVIRONMENT = 'Development'
        $root = Split-Path -Parent (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))))
        $dioceseProject = Join-Path $root 'Source\Backend\src\Services\Diocese\CatholicConnect.Diocese.API\CatholicConnect.Diocese.API.csproj'
        $dioceseApi = Start-Process -FilePath 'dotnet' -ArgumentList @('run', '--project', "`"$dioceseProject`"", '--no-launch-profile', '--no-build') -PassThru -WindowStyle Hidden
        Remove-Item Env:\ASPNETCORE_URLS -ErrorAction SilentlyContinue
        Remove-Item Env:\ASPNETCORE_ENVIRONMENT -ErrorAction SilentlyContinue
        Remove-Item Env:\ConnectionStrings__ConnString -ErrorAction SilentlyContinue
        $up = $false
        for ($i = 0; $i -lt 90 -and -not $up; $i++) { Start-Sleep -Seconds 1; try { $up = (Test-NetConnection -ComputerName localhost -Port 5083 -WarningAction SilentlyContinue).TcpTestSucceeded } catch { } }
        $dsignParish = if ($up) { Call 'POST' 'Authentication/SignIn' @{ email = "e2e4-p1-admin$suffix"; password = $strongPassword } $null $dioceseBase } else { $null }
        $dsignDio = if ($up) { Call 'POST' 'Authentication/SignIn' @{ email = "e2e4-da-admin$suffix"; password = $strongPassword } $null $dioceseBase } else { $null }
        Check 'API-2.7' 'The Diocese API refuses the new parish administrator with the right password (401) and signs the diocese administrator in (200, control): a parish administrator has no Diocese portal access' ($up -and $dsignParish.Status -eq 401 -and $dsignDio.Status -eq 200 -and $dsignDio.Json.resultData.token) "up=$up parish=$($dsignParish.Status) diocese=$($dsignDio.Status)"
        $tokDioceseAdmin = if ($dsignDio) { $dsignDio.Json.resultData.token } else { $null }
    }

    # ===================== Duplicates (API-3) =====================
    $files1 = @(LogoFiles).Count
    $dup1 = CallForm 'POST' 'Parish/SaveParish' (ParishForm $dioA 'e2e4-p1' 'E2E4 Parish Other' "e2e4-p1b$suffix" "e2e4-p1b-admin$suffix") (Logo 'x.png' (PngBytes 100) 'image/png') $tokA
    $dup2 = CallForm 'POST' 'Parish/SaveParish' (ParishForm $dioA 'E2E4-P2' 'E2E4 Parish Two' "E2E4-P1$suffix" "e2e4-p2-admin$suffix") (Logo 'x.png' (PngBytes 100) 'image/png') $tokA
    $dup3 = CallForm 'POST' 'Parish/SaveParish' (ParishForm $dioA 'E2E4-P3' 'E2E4 Parish Three' "e2e4-p3$suffix" "E2E4-P1-ADMIN$suffix") (Logo 'x.png' (PngBytes 100) 'image/png') $tokA
    $dup4 = CallForm 'POST' 'Parish/SaveParish' (ParishForm $dioA 'E2E4-P4' 'E2E4 Parish Four' "e2e4-p4$suffix" "e2e4-parishacct$suffix") $null $tokA
    $dup5 = CallForm 'POST' 'Parish/SaveParish' (ParishForm $dioA 'E2E4-P5' 'E2E4 Parish Five' "e2e4-p5$suffix" "e2e4-da-admin$suffix") $null $tokA
    foreach ($d in @($dup1, $dup2, $dup3, $dup4, $dup5)) { $messages.Add($d.Json.statusMessage) }
    Check 'API-3.1' 'Duplicate code in the same diocese (any letter case), duplicate parish e-mail (any case) and duplicate administrator e-mail (any case, a Parish portal style account of dbo.UserDetails, a diocese administrator; an Acutis user is not a conflict since script 051: each portal has its own logins) answer 409 with the catalog message' ($dup1.Status -eq 409 -and $dup1.Json.statusMessage -eq 'A Parish Or Mission Parish With This Code Already Exists In The Diocese.' -and $dup2.Status -eq 409 -and $dup2.Json.statusMessage -eq 'A Parish Or Mission Parish With This Email Already Exists.' -and $dup3.Status -eq 409 -and $dup3.Json.statusMessage -eq 'A User With This Email Already Exists.' -and $dup4.Status -eq 409 -and $dup4.Json.statusMessage -eq 'A User With This Email Already Exists.' -and $dup5.Status -eq 409 -and $dup5.Json.statusMessage -eq 'A User With This Email Already Exists.') "$($dup1.Status) $($dup2.Status) $($dup3.Status) $($dup4.Status) $($dup5.Status)"
    Check 'API-3.2' 'The refused saves left no half-created rows (no new parish or account) and the logo files they stored were removed' ([int](SqlValue 'SELECT COUNT(*) FROM dbo.Parish') -eq ($parishCount0 + 1) -and [int](SqlValue 'SELECT COUNT(*) FROM dbo.UserDetails') -eq ($accountCount0 + 1) -and [int](SqlValue "SELECT COUNT(*) FROM dbo.Parish WHERE Code IN (N'E2E4-P2', N'E2E4-P3', N'E2E4-P4', N'E2E4-P5')") -eq 0 -and @(LogoFiles).Count -eq $files1) "logo files=$(@(LogoFiles).Count) expected=$files1"
    $sameCode = CallForm 'POST' 'Parish/SaveParish' (ParishForm $dioB 'E2E4-P1' 'E2E4 Parish In Beta' "e2e4-pb1$suffix" "e2e4-pb1-admin$suffix") $null $tokA
    $messages.Add($sameCode.Json.statusMessage)
    $pb1 = [int]$sameCode.Json.resultData
    Check 'API-3.3' 'The same parish code in ANOTHER diocese is allowed (decision DEC-6: unique per diocese)' ($sameCode.Status -eq 201 -and $pb1 -gt 0) "status=$($sameCode.Status)"
    $blankEmail = CallForm 'POST' 'Parish/SaveParish' (ParishForm $dioA 'E2E4-P6' 'E2E4 Parish Six' '' "e2e4-p6-admin$suffix") $null $tokA
    $noEmail = CallForm 'POST' 'Parish/SaveParish' (ParishForm $dioA 'E2E4-P7' 'E2E4 Parish Seven' '' "e2e4-p7-admin$suffix" @{ email = $null }) $null $tokA
    Check 'API-3.4' 'A blank or missing parish e-mail is refused with 400 (decision DEC-7: required); two blank e-mails can never collide (the legacy F-5 defect)' ($blankEmail.Status -eq 400 -and $noEmail.Status -eq 400 -and @($blankEmail.Json.errors | Where-Object { $_.message -eq 'Parish Email Is Required.' }).Count -ge 1 -and [int](SqlValue "SELECT COUNT(*) FROM dbo.Parish WHERE Code IN (N'E2E4-P6', N'E2E4-P7')") -eq 0) "$($blankEmail.Status) $($noEmail.Status)"
    $win = 0
    $conflict = 0
    $other = 0
    for ($round = 1; $round -le 3; $round++) {
        $reqs = @(
            (FormRequest 'POST' 'Parish/SaveParish' (ParishForm $dioA "E2E4-C$round" "E2E4 Concurrent $round" "e2e4-c$round$suffix" "e2e4-c$round-admin$suffix") (Logo 'c.png' (PngBytes 100) 'image/png') $tokA),
            (FormRequest 'POST' 'Parish/SaveParish' (ParishForm $dioA "E2E4-C$round" "E2E4 Concurrent $round" "e2e4-c$round$suffix" "e2e4-c$round-admin$suffix") (Logo 'c.png' (PngBytes 100) 'image/png') $tokA)
        )
        $answers = CallFormsTogether $reqs
        foreach ($x in $answers) { if ($x.Status -eq 201) { $win++ } elseif ($x.Status -eq 409) { $conflict++ } else { $other++ } }
    }
    $cRows = Row "SELECT (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'E2E4-C%' AND IsDeleted = 0), (SELECT COUNT(DISTINCT Code) FROM dbo.Parish WHERE Code LIKE N'E2E4-C%' AND IsDeleted = 0), (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'e2e4-c_-admin$suffix'), (SELECT COUNT(*) FROM dbo.UserDetails a INNER JOIN dbo.Parish p ON p.AdminUserId = a.Id WHERE p.Code LIKE N'E2E4-C%')"
    Check 'API-3.5' 'Concurrent double submit (3 rounds of two identical saves at the same moment): exactly one 201 and one 409 per round; one parish and one administrator account per code (the unique indexes and the range locks hold)' ($win -eq 3 -and $conflict -eq 3 -and $other -eq 0 -and $cRows[0] -eq '3' -and $cRows[1] -eq '3' -and $cRows[2] -eq '3' -and $cRows[3] -eq '3') "201=$win 409=$conflict other=$other rows=$($cRows -join '|')"
    $reqs2 = @(
        (FormRequest 'POST' 'Parish/SaveParish' (ParishForm $dioA 'E2E4-R1' 'E2E4 Race A' "e2e4-ra$suffix" "e2e4-race$suffix") $null $tokA),
        (FormRequest 'POST' 'Parish/SaveParish' (ParishForm $dioA 'E2E4-R2' 'E2E4 Race B' "e2e4-rb$suffix" "e2e4-race$suffix") $null $tokA)
    )
    $ans2 = CallFormsTogether $reqs2
    $raceAccounts = [int](SqlValue "SELECT COUNT(*) FROM dbo.UserDetails WHERE Email = N'e2e4-race$suffix' AND IsDeleted = 0")
    $raceParishes = [int](SqlValue "SELECT COUNT(*) FROM dbo.Parish WHERE Code IN (N'E2E4-R1', N'E2E4-R2')")
    Check 'API-3.6' 'Two different parishes saved at the same moment with the SAME administrator e-mail: one 201, one 409, one account, and the refused parish is not left behind' (@($ans2 | Where-Object { $_.Status -eq 201 }).Count -eq 1 -and @($ans2 | Where-Object { $_.Status -eq 409 }).Count -eq 1 -and $raceAccounts -eq 1 -and $raceParishes -eq 1) "$($ans2[0].Status) $($ans2[1].Status) accounts=$raceAccounts parishes=$raceParishes"
    $reqs3 = @(
        (FormRequest 'POST' 'Parish/SaveParish' (ParishForm $dioA 'E2E4-S1' 'E2E4 Same Email A' "e2e4-same$suffix" "e2e4-s1-admin$suffix") $null $tokA),
        (FormRequest 'POST' 'Parish/SaveParish' (ParishForm $dioA 'E2E4-S2' 'E2E4 Same Email B' "e2e4-same$suffix" "e2e4-s2-admin$suffix") $null $tokA)
    )
    $ans3 = CallFormsTogether $reqs3
    Check 'API-3.7' 'Two different parishes saved at the same moment with the SAME parish e-mail: one 201, one 409 (UX_Parish_Email), nothing half-created' (@($ans3 | Where-Object { $_.Status -eq 201 }).Count -eq 1 -and @($ans3 | Where-Object { $_.Status -eq 409 }).Count -eq 1 -and [int](SqlValue "SELECT COUNT(*) FROM dbo.Parish WHERE Email = N'e2e4-same$suffix'") -eq 1 -and [int](SqlValue "SELECT COUNT(*) FROM dbo.UserDetails WHERE Email IN (N'e2e4-s1-admin$suffix', N'e2e4-s2-admin$suffix')") -eq 1) "$($ans3[0].Status) $($ans3[1].Status)"

    # Reference and clergy checks (422) and the validator (400).
    $bad1 = CallForm 'POST' 'Parish/SaveParish' (ParishForm 999999999 'E2E4-B1' 'E2E4 Bad Diocese' "e2e4-b1$suffix" "e2e4-b1-admin$suffix") $null $tokA
    $bad2 = CallForm 'POST' 'Parish/SaveParish' (ParishForm $dioA 'E2E4-B2' 'E2E4 Bad Country' "e2e4-b2$suffix" "e2e4-b2-admin$suffix" @{ countryId = '999999' }) $null $tokA
    $bad3 = CallForm 'POST' 'Parish/SaveParish' (ParishForm $dioA 'E2E4-B3' 'E2E4 Bad State' "e2e4-b3$suffix" "e2e4-b3-admin$suffix" @{ stateId = '999999' }) $null $tokA
    $bad4 = CallForm 'POST' 'Parish/SaveParish' (ParishForm $dioA 'E2E4-B4' 'E2E4 Pastor Of Beta' "e2e4-b4$suffix" "e2e4-b4-admin$suffix" @{ pastorId = "$pastorB" }) $null $tokA
    $bad5 = CallForm 'POST' 'Parish/SaveParish' (ParishForm $dioA 'E2E4-B5' 'E2E4 Pastor Has Parish' "e2e4-b5$suffix" "e2e4-b5-admin$suffix" @{ pastorId = "$pastor1" }) $null $tokA
    $bad6 = CallForm 'POST' 'Parish/SaveParish' (ParishForm $dioA 'E2E4-B6' 'E2E4 Associate Is No Priest' "e2e4-b6$suffix" "e2e4-b6-admin$suffix" @{ associatePastorIds = @("$idA") }) $null $tokA
    foreach ($d in @($bad1, $bad2, $bad3, $bad4, $bad5, $bad6)) { $messages.Add($d.Json.statusMessage) }
    Check 'API-3.8' 'A diocese, country, state or clergy that is not valid answers 422 with its catalog message (an unknown diocese, an unknown country, a state outside the country, a pastor of another diocese, a pastor who already has a parish, an associate pastor who is not a priest); nothing is created' ($bad1.Status -eq 422 -and $bad1.Json.statusMessage -eq 'The Selected Diocese Is Not Valid.' -and $bad2.Status -eq 422 -and $bad2.Json.statusMessage -eq 'The Selected Country Is Not Valid.' -and $bad3.Status -eq 422 -and $bad3.Json.statusMessage -eq 'The Selected State Does Not Belong To The Country.' -and $bad4.Status -eq 422 -and $bad4.Json.statusMessage -like 'The Selected Pastor*' -and $bad5.Status -eq 422 -and $bad6.Status -eq 422 -and [int](SqlValue "SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'E2E4-B_'") -eq 0 -and [int](SqlValue "SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'e2e4-b_-admin$suffix'") -eq 0) "$($bad1.Status) $($bad2.Status) $($bad3.Status) $($bad4.Status) $($bad5.Status) $($bad6.Status)"
    $val1 = CallForm 'POST' 'Parish/SaveParish' (ParishForm $dioA 'E2E4-V1' 'E2E4 Invalid' 'not-an-email' "e2e4-v1-admin$suffix" @{ password = 'weak'; confirmPassword = 'weaker'; mobile = '123'; stateId = '0'; startedOn = '2999-01-01' }) $null $tokA
    $valMessages = @($val1.Json.errors | ForEach-Object { $_.message })
    Check 'API-3.9' 'The validator answers 400 before the action with the field messages (parish e-mail, password policy, mobile, state, future date) and nothing is created' ($val1.Status -eq 400 -and $valMessages.Count -ge 4 -and [int](SqlValue "SELECT COUNT(*) FROM dbo.Parish WHERE Code = N'E2E4-V1'") -eq 0) ($valMessages -join ' | ')
    foreach ($m in $valMessages) { $messages.Add($m) }
    $filesBeforeBad = @(LogoFiles).Count
    $badLogo1 = CallForm 'POST' 'Parish/SaveParish' (ParishForm $dioA 'E2E4-L1' 'E2E4 Bad Logo' "e2e4-l1$suffix" "e2e4-l1-admin$suffix") (Logo 'page.html' (PngBytes 100) 'text/html') $tokA
    $badLogo2 = CallForm 'POST' 'Parish/SaveParish' (ParishForm $dioA 'E2E4-L2' 'E2E4 Fake Png' "e2e4-l2$suffix" "e2e4-l2-admin$suffix") (Logo 'x.png' ([Text.Encoding]::ASCII.GetBytes('<html><script>alert(1)</script></html>')) 'image/png') $tokA
    $badLogo3 = CallForm 'POST' 'Parish/SaveParish' (ParishForm $dioA 'E2E4-L3' 'E2E4 Big Logo' "e2e4-l3$suffix" "e2e4-l3-admin$suffix") (Logo 'big.png' (PngBytes 1048577) 'image/png') $tokA
    Check 'API-3.10' 'A logo that is not a PNG or JPEG (wrong extension, HTML named .png) or is larger than 1 MB is refused with 400 and stores nothing' ($badLogo1.Status -eq 400 -and $badLogo2.Status -eq 400 -and $badLogo3.Status -eq 400 -and @(LogoFiles).Count -eq $filesBeforeBad) "$($badLogo1.Status) $($badLogo2.Status) $($badLogo3.Status)"

    # ===================== Update (API-2 continued) =====================
    $logo2 = JpegBytes 150
    $u1form = ParishForm $dioA 'E2E4-P1U' 'E2E4 Parish One Updated' "e2e4-p1u$suffix" "e2e4-p1-admin-u$suffix" @{ id = "$p1"; stateId = "$stateB"; isMemberRegistrationEnabled = 'false'; patron = 'St Joseph'; city = 'Shelbyville'; mobile = '(555) 999-8888'; landline = $null; website = $null; addressLine2 = $null; adminFirstName = 'Paula'; adminLastName = 'Updated'; adminGender = '1'; password = ''; confirmPassword = ''; dioceseId = "$dioB"; pastorId = "$pastor2"; associatePastorIds = @("$pastor2"); createdBy = '77777'; updatedBy = '88888'; userId = '1'; adminUserId = '1' }
    $u1 = CallForm 'PUT' 'Parish/UpdateParish' $u1form (Logo 'new.JPEG' $logo2 'image/jpeg') $tokRW
    $messages.Add($u1.Json.statusMessage)
    $row2 = ParishRow $p1
    $clergy2 = Column "SELECT CAST(UserId AS varchar(10)) + ':' + CAST(RoleId AS varchar(10)) FROM dbo.ParishClergy WHERE ParishId = $p1 ORDER BY RoleId"
    $logoName2 = SqlValue "SELECT LogoFileName FROM dbo.Parish WHERE Id = $p1"
    $hash2 = SqlValue "SELECT CONVERT(varchar(64), HASHBYTES('SHA2_256', PasswordEncrypted), 2) FROM dbo.UserDetails WHERE Id = $adminId1"
    Check 'API-2.8' 'Update saves the STATE and the REGISTRATION SWITCH (the legacy ignored both, F-7 and F-8), the code, name, patron, dates, address, contacts; UpdatedBy = the signed-in user, CreatedBy unchanged; the diocese, the pastor and the clergy are NOT changed even when the form carries dioceseId, pastorId and associatePastorIds' ($u1.Status -eq 200 -and $u1.Json.statusMessage -eq 'Updated successfully.' -and $row2[0] -eq "$dioA" -and $row2[1] -eq 'E2E4-P1U' -and $row2[2] -eq 'E2E4 Parish One Updated' -and $row2[3] -eq 'St Joseph' -and $row2[8] -eq 'Shelbyville' -and $row2[9] -eq "$stateB" -and $row2[12] -eq '(555) 999-8888' -and $row2[13] -eq 'NULL' -and $row2[14] -eq "e2e4-p1u$suffix" -and $row2[15] -eq 'NULL' -and $row2[7] -eq 'NULL' -and $row2[16] -eq '0' -and $row2[18] -eq "$idA" -and $row2[19] -eq "$idRW" -and $row2[22] -eq "$pastor1" -and $clergy2.Count -eq 2 -and $clergy2[0] -eq "${assoc}:11") "status=$($u1.Status) row=$($row2 -join '|') clergy=$($clergy2 -join ',')"
    $acc2 = Row "SELECT Email, FirstName, LastName, Gender, UpdatedBy, CreatedBy, PrimaryRoleId, IsActive, HasDiocesePortalAccess, ISNULL(CAST(ParishId AS varchar(10)), 'NULL'), DioceseId FROM dbo.UserDetails WHERE Id = $adminId1"
    Check 'API-2.9' 'The administrator account is updated through the parish (e-mail, name, gender, UpdatedBy), its encrypted password is UNCHANGED when the password field is empty, and its role, portal flags, parish and diocese are untouched' ($acc2[0] -eq "e2e4-p1-admin-u$suffix" -and $acc2[1] -eq 'Paula' -and $acc2[2] -eq 'Updated' -and $acc2[3] -eq '1' -and $acc2[4] -eq "$idRW" -and $acc2[5] -eq "$idA" -and $acc2[6] -eq '1' -and $acc2[7] -eq '1' -and $acc2[8] -eq '0' -and $acc2[9] -eq "$p1" -and $acc2[10] -eq "$dioA" -and $hash2 -eq $hash1) "row=$($acc2 -join '|') hashSame=$($hash2 -eq $hash1)"
    $stored2 = $null
    $path2 = Join-Path $logoFolder $logoName2
    if (Test-Path $path2) { $stored2 = [IO.File]::ReadAllBytes($path2) }
    Check 'API-2.10' 'A new logo replaces the old one: a new server-chosen name (.jpeg), the new bytes stored, the replaced file removed from the folder' ($logoName2 -match '^[0-9a-f]{32}\.jpeg$' -and $logoName2 -ne $logoName1 -and $null -ne $stored2 -and $stored2.Length -eq 150 -and -not (Test-Path $logoPath1)) "old=$logoName1 new=$logoName2"
    $u2 = CallForm 'PUT' 'Parish/UpdateParish' (ParishForm $dioA 'E2E4-P1U' 'E2E4 Parish One Updated' "e2e4-p1u$suffix" "e2e4-p1-admin-u$suffix" @{ id = "$p1"; stateId = "$stateB"; isMemberRegistrationEnabled = 'true'; adminFirstName = 'Paula'; adminLastName = 'Updated'; adminGender = '1'; password = $newPassword; confirmPassword = $newPassword }) $null $tokRW
    $hash3 = SqlValue "SELECT CONVERT(varchar(64), HASHBYTES('SHA2_256', PasswordEncrypted), 2) FROM dbo.UserDetails WHERE Id = $adminId1"
    $sw = SqlValue "SELECT IsMemberRegistrationEnabled FROM dbo.Parish WHERE Id = $p1"
    Check 'API-2.11' 'A typed new password changes the administrator encrypted password (the typed password matches through dbo.fn_PasswordMatches, the stored value is never the typed text) and the registration switch can be turned on again; the logo stays when no logo is sent' ($u2.Status -eq 200 -and $hash3 -ne $hash2 -and (SqlValue "SELECT CAST(dbo.fn_PasswordMatches(PasswordEncrypted, N'$newPassword') AS int) FROM dbo.UserDetails WHERE Id = $adminId1") -eq '1' -and $sw -eq '1' -and (SqlValue "SELECT LogoFileName FROM dbo.Parish WHERE Id = $p1") -eq $logoName2) "hashChanged=$($hash3 -ne $hash2) switch=$sw"
    $u3 = CallForm 'PUT' 'Parish/UpdateParish' (ParishForm $dioA 'E2E4-P1U' 'E2E4 Parish One Updated' "e2e4-p1u$suffix" "e2e4-p1-admin-u$suffix" @{ id = "$p1"; stateId = "$stateB"; removeLogo = 'true'; adminFirstName = 'Paula'; adminLastName = 'Updated'; adminGender = '1' }) $null $tokRW
    Check 'API-2.12' 'removeLogo removes the logo: the column is cleared, the file is deleted and GetLogo answers 404' ($u3.Status -eq 200 -and (SqlValue "SELECT COUNT(*) FROM dbo.Parish WHERE Id = $p1 AND LogoFileName IS NULL") -eq '1' -and -not (Test-Path $path2) -and (GetFile "Parish/GetLogo?id=$p1" $tokA).Status -eq 404) "status=$($u3.Status)"
    $got = Call 'GET' "Parish/GetParish?id=$p1" $null $tokA
    $gd = $got.Json.resultData
    Check 'API-2.13' 'GetParish returns the saved values (state, switch, diocese name, administrator name, gender and e-mail, mission and clergy counts, pastor name) and NO password, hash or account id' ($got.Status -eq 200 -and $gd.stateId -eq $stateB -and $gd.isMemberRegistrationEnabled -eq $true -and $gd.dioceseId -eq $dioA -and $gd.dioceseName -eq 'E2E4 Diocese Alpha' -and $gd.adminEmail -eq "e2e4-p1-admin-u$suffix" -and $gd.adminFirstName -eq 'Paula' -and $gd.adminGender -eq 1 -and $gd.clergyCount -eq 2 -and $gd.missionParishCount -eq 0 -and $gd.pastorName -eq 'Paul Pastor' -and $gd.hasLogo -eq $false -and $got.Raw -notmatch 'assword' -and $got.Raw -notmatch 'ash"' -and $got.Raw -notmatch 'adminUserId') "status=$($got.Status)"

    # A user of another parish cannot be changed through a parish (API-4).
    $victimBefore = Row "SELECT Email, FirstName, LastName, Gender, CONVERT(varchar(64), HASHBYTES('SHA2_256', PasswordEncrypted), 2), PrimaryRoleId, IsDeleted, ISNULL(CAST(ParishId AS varchar(10)), 'NULL'), ISNULL(CAST(UpdatedBy AS varchar(10)), 'NULL') FROM dbo.UserDetails WHERE Email = N'e2e4-da-admin$suffix'"
    $victimId = [int](SqlValue "SELECT Id FROM dbo.UserDetails WHERE Email = N'e2e4-da-admin$suffix'")
    $victim2Before = Row "SELECT Email, FirstName, LastName, CONVERT(varchar(64), HASHBYTES('SHA2_256', PasswordEncrypted), 2) FROM dbo.UserDetails WHERE Email = N'e2e4-pb1-admin$suffix'"
    $atk1 = CallForm 'PUT' 'Parish/UpdateParish' (ParishForm $dioA 'E2E4-P1U' 'E2E4 Parish One Updated' "e2e4-p1u$suffix" "e2e4-p1-admin-u$suffix" @{ id = "$p1"; stateId = "$stateB"; userId = "$victimId"; adminUserId = "$victimId"; id2 = "$victimId"; adminFirstName = 'Hacker'; adminLastName = 'Takeover'; password = $newPassword + 'x'; confirmPassword = $newPassword + 'x' }) $null $tokRW
    $victimAfter = Row "SELECT Email, FirstName, LastName, Gender, CONVERT(varchar(64), HASHBYTES('SHA2_256', PasswordEncrypted), 2), PrimaryRoleId, IsDeleted, ISNULL(CAST(ParishId AS varchar(10)), 'NULL'), ISNULL(CAST(UpdatedBy AS varchar(10)), 'NULL') FROM dbo.UserDetails WHERE Id = $victimId"
    $adminNow = Row "SELECT FirstName, LastName FROM dbo.UserDetails WHERE Id = $adminId1"
    Check 'API-4.1' 'A user id sent in the form (userId, adminUserId, id2) is ignored: the account of ANOTHER diocese''s administrator is not changed in any column, and only the administrator of the parish being saved received the new name and password' ($atk1.Status -eq 200 -and ($victimBefore -join '|') -eq ($victimAfter -join '|') -and $adminNow[0] -eq 'Hacker' -and $adminNow[1] -eq 'Takeover') "victim unchanged=$((($victimBefore -join '|') -eq ($victimAfter -join '|')))"
    $atk2 = CallForm 'PUT' 'Parish/UpdateParish' (ParishForm $dioA 'E2E4-P1U' 'E2E4 Parish One Updated' "e2e4-p1u$suffix" "e2e4-pb1-admin$suffix" @{ id = "$p1"; stateId = "$stateB" }) $null $tokRW
    $atk3 = CallForm 'PUT' 'Parish/UpdateParish' (ParishForm $dioA 'E2E4-P1U' 'E2E4 Parish One Updated' "e2e4-p1u$suffix" "e2e4-da-admin$suffix" @{ id = "$p1"; stateId = "$stateB" }) $null $tokRW
    $messages.Add($atk2.Json.statusMessage)
    $victim2After = Row "SELECT Email, FirstName, LastName, CONVERT(varchar(64), HASHBYTES('SHA2_256', PasswordEncrypted), 2) FROM dbo.UserDetails WHERE Id = (SELECT AdminUserId FROM dbo.Parish WHERE Id = $pb1)"
    Check 'API-4.2' 'Typing the e-mail of another parish''s administrator (or of a diocese administrator) as this parish''s administrator e-mail is a 409 conflict, not an overwrite: both accounts are unchanged' ($atk2.Status -eq 409 -and $atk3.Status -eq 409 -and $atk2.Json.statusMessage -eq 'A User With This Email Already Exists.' -and ($victim2Before -join '|') -eq ($victim2After -join '|') -and (($victimBefore -join '|') -eq ((Row "SELECT Email, FirstName, LastName, Gender, CONVERT(varchar(64), HASHBYTES('SHA2_256', PasswordEncrypted), 2), PrimaryRoleId, IsDeleted, ISNULL(CAST(ParishId AS varchar(10)), 'NULL'), ISNULL(CAST(UpdatedBy AS varchar(10)), 'NULL') FROM dbo.UserDetails WHERE Id = $victimId") -join '|'))) "$($atk2.Status) $($atk3.Status)"
    $upDup1 = CallForm 'PUT' 'Parish/UpdateParish' (ParishForm $dioA 'E2E4-P1U' 'E2E4 Parish One Updated' "e2e4-pb1$suffix" "e2e4-p1-admin-u$suffix" @{ id = "$p1"; stateId = "$stateB" }) $null $tokRW
    $upDupCode = CallForm 'PUT' 'Parish/UpdateParish' (ParishForm $dioA 'E2E4-C1' 'E2E4 Parish One Updated' "e2e4-p1u$suffix" "e2e4-p1-admin-u$suffix" @{ id = "$p1"; stateId = "$stateB" }) $null $tokRW
    $upUnknown = CallForm 'PUT' 'Parish/UpdateParish' (ParishForm $dioA 'E2E4-NX' 'E2E4 Nobody' "e2e4-nx$suffix" "e2e4-nx-admin$suffix" @{ id = '999999999' }) $null $tokRW
    $upState = CallForm 'PUT' 'Parish/UpdateParish' (ParishForm $dioA 'E2E4-P1U' 'E2E4 Parish One Updated' "e2e4-p1u$suffix" "e2e4-p1-admin-u$suffix" @{ id = "$p1"; stateId = '999999' }) $null $tokRW
    foreach ($d in @($upDup1, $upDupCode, $upUnknown, $upState)) { $messages.Add($d.Json.statusMessage) }
    Check 'API-4.3' 'Update refusals: another parish''s e-mail 409, another parish''s code in the same diocese 409, an unknown parish 404 "No record found.", a state outside the country 422; the parish was not changed' ($upDup1.Status -eq 409 -and $upDup1.Json.statusMessage -eq 'A Parish Or Mission Parish With This Email Already Exists.' -and $upDupCode.Status -eq 409 -and $upDupCode.Json.statusMessage -eq 'A Parish Or Mission Parish With This Code Already Exists In The Diocese.' -and $upUnknown.Status -eq 404 -and $upUnknown.Json.statusMessage -eq 'No record found.' -and $upState.Status -eq 422 -and (SqlValue "SELECT Email FROM dbo.Parish WHERE Id = $p1") -eq "e2e4-p1u$suffix") "$($upDup1.Status) $($upDupCode.Status) $($upUnknown.Status) $($upState.Status)"
    # A parish with no administrator account needs a password on update; a mission parish is not editable here.
    Sql "UPDATE dbo.Parish SET AdminUserId = NULL WHERE Id = $pb1; UPDATE dbo.UserDetails SET IsDeleted = 1 WHERE Email = N'e2e4-pb1-admin$suffix';" | Out-Null
    $noAdmin = CallForm 'PUT' 'Parish/UpdateParish' (ParishForm $dioB 'E2E4-P1' 'E2E4 Parish In Beta' "e2e4-pb1$suffix" "e2e4-pb1-admin$suffix" @{ id = "$pb1"; password = ''; confirmPassword = '' }) $null $tokRW
    $recreate = CallForm 'PUT' 'Parish/UpdateParish' (ParishForm $dioB 'E2E4-P1' 'E2E4 Parish In Beta' "e2e4-pb1$suffix" "e2e4-pb1-admin$suffix" @{ id = "$pb1" }) $null $tokRW
    $messages.Add($noAdmin.Json.statusMessage)
    Check 'API-4.4' 'A parish whose administrator account is gone: an update without a password answers 422 "A Password Is Required To Create The Administrator Account Of This Parish."; with a password the account is created again and linked' ($noAdmin.Status -eq 422 -and $noAdmin.Json.statusMessage -eq 'A Password Is Required To Create The Administrator Account Of This Parish.' -and $recreate.Status -eq 200 -and [int](SqlValue "SELECT COUNT(*) FROM dbo.Parish p INNER JOIN dbo.UserDetails a ON a.Id = p.AdminUserId AND a.IsDeleted = 0 WHERE p.Id = $pb1 AND a.ParishId = $pb1 AND a.Email = N'e2e4-pb1-admin$suffix'") -eq 1) "$($noAdmin.Status) $($recreate.Status)"
    Sql "INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email) VALUES ($dioA, $p1, N'E2E4-M1', N'E2E4 Mission One', N'Patron', '2000-01-01', '2000-01-01', N'1 Road', N'Town', $stateA, N'12345', 1, N'(555) 000-0000', N'e2e4-m1$suffix');" | Out-Null
    $mission1 = [int](SqlValue "SELECT Id FROM dbo.Parish WHERE Code = N'E2E4-M1'")
    $missionUpdate = CallForm 'PUT' 'Parish/UpdateParish' (ParishForm $dioA 'E2E4-M1' 'E2E4 Mission One' "e2e4-m1$suffix" "e2e4-m1-admin$suffix" @{ id = "$mission1" }) $null $tokRW
    $missionGet = Call 'GET' "Parish/GetParish?id=$mission1" $null $tokA
    $missionDelete = Call 'DELETE' "Parish/DeleteParish?id=$mission1" $null $tokRW
    Check 'API-4.5' 'A mission parish (administered in the Diocese portal) is not reachable here: GetParish, UpdateParish and DeleteParish answer 404' ($missionUpdate.Status -eq 404 -and $missionGet.Status -eq 404 -and $missionDelete.Status -eq 404 -and (SqlValue "SELECT IsDeleted FROM dbo.Parish WHERE Id = $mission1") -eq '0') "$($missionUpdate.Status) $($missionGet.Status) $($missionDelete.Status)"

    # ===================== Delete guards (API-5) =====================
    $g1 = Call 'DELETE' "Parish/DeleteParish?id=$p1" $null $tokRW
    $messages.Add($g1.Json.statusMessage)
    Check 'API-5.1' 'Delete is refused with 409 "This Parish Has Mission Parishes And Cannot Be Deleted." while the parish has a mission parish; nothing was deleted' ($g1.Status -eq 409 -and $g1.Json.statusMessage -eq 'This Parish Has Mission Parishes And Cannot Be Deleted.' -and (SqlValue "SELECT IsDeleted FROM dbo.Parish WHERE Id = $p1") -eq '0' -and (SqlValue "SELECT IsDeleted FROM dbo.UserDetails WHERE Id = $adminId1") -eq '0') "status=$($g1.Status)"
    Sql "DELETE FROM dbo.Parish WHERE Id = $mission1;" | Out-Null
    $g2 = Call 'DELETE' "Parish/DeleteParish?id=$p1" $null $tokRW
    $messages.Add($g2.Json.statusMessage)
    Check 'API-5.2' 'Delete is refused with 409 "This Parish Has A Pastor Or Clergy And Cannot Be Deleted." while the parish has a pastor and clergy rows' ($g2.Status -eq 409 -and $g2.Json.statusMessage -eq 'This Parish Has A Pastor Or Clergy And Cannot Be Deleted.' -and (SqlValue "SELECT IsDeleted FROM dbo.Parish WHERE Id = $p1") -eq '0') "status=$($g2.Status)"
    # The pastor transfer of the Diocese portal moves the pastor away: the clergy rows go, the pastor column is cleared and the priest's account leaves the parish.
    Sql "DELETE FROM dbo.ParishClergy WHERE ParishId = $p1; UPDATE dbo.Parish SET PastorId = NULL WHERE Id = $p1; UPDATE dbo.UserDetails SET ParishId = NULL WHERE Id = $pastor1;" | Out-Null
    Sql "DECLARE @pw varbinary(512); EXEC dbo.usp_Password_Encrypt @Password = N'$tempPassword', @PasswordEncrypted = @pw OUTPUT;
         INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES ($dioA, $p1, N'e2e4-member$suffix', @pw, N'Mia', N'Member', 10);" | Out-Null
    $memberId = [int](SqlValue "SELECT Id FROM dbo.UserDetails WHERE Email = N'e2e4-member$suffix'")
    $g3 = Call 'DELETE' "Parish/DeleteParish?id=$p1" $null $tokRW
    $messages.Add($g3.Json.statusMessage)
    $listInUse = Call 'GET' "Parish/GetParishes?search=E2E4-P1" $null $tokA
    Check 'API-5.3' 'Delete is refused with 409 "This Parish Still Has Users Other Than Its Administrator And Cannot Be Deleted." while a member or staff account belongs to the parish; the list marks the parish InUse = true' ($g3.Status -eq 409 -and $g3.Json.statusMessage -eq 'This Parish Still Has Users Other Than Its Administrator And Cannot Be Deleted.' -and @($listInUse.Json.resultData.items | Where-Object { $_.id -eq $p1 })[0].inUse -eq $true) "status=$($g3.Status)"
    Sql "UPDATE dbo.UserDetails SET IsDeleted = 1 WHERE Id = $memberId;" | Out-Null
    # Script 070: a parish that still has families (or members) of the Parish portal is "referred" and is not deleted.
    Sql "INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId) VALUES ($p1, N'E2E4-F1', N'E2E4 Family', N'5550000000', N'e2e4f$suffix', N'1 Test Street', N'Testville', N'12345', 1);" | Out-Null
    $gRec = Call 'DELETE' "Parish/DeleteParish?id=$p1" $null $tokRW
    $gRecList = Call 'GET' 'Parish/GetParishes?search=E2E4-P1' $null $tokA
    $messages.Add($gRec.Json.statusMessage)
    $stillThere = SqlValue "SELECT IsDeleted FROM dbo.Parish WHERE Id = $p1"
    Sql "UPDATE Parish.Family SET IsDeleted = 1 WHERE Code = N'E2E4-F1';" | Out-Null
    $gListAfter = Call 'GET' 'Parish/GetParishes?search=E2E4-P1' $null $tokA
    $gItemIn = @($gRecList.Json.resultData.items) | Where-Object { $_.id -eq $p1 } | Select-Object -First 1
    $gItemAfter = @($gListAfter.Json.resultData.items) | Where-Object { $_.id -eq $p1 } | Select-Object -First 1
    Check 'API-5.9' 'Delete is refused with 409 "This Parish Still Has Families Or Members And Cannot Be Deleted." while a family of the Parish portal belongs to the parish, the list marks it InUse = true and nothing is deleted; once the family is deleted the parish is no longer InUse' ($gRec.Status -eq 409 -and $gRec.Json.statusMessage -eq 'This Parish Still Has Families Or Members And Cannot Be Deleted.' -and $stillThere -eq '0' -and $gItemIn.inUse -eq $true -and $gItemAfter.inUse -eq $false) "status=$($gRec.Status) inUse=$($gItemIn.inUse)/$($gItemAfter.inUse)"
    $untouched0 = [int](SqlValue "SELECT COUNT(*) FROM dbo.UserDetails WHERE IsDeleted = 0 AND Id NOT IN ($adminId1)")
    $parishLogoBefore = CallForm 'PUT' 'Parish/UpdateParish' (ParishForm $dioA 'E2E4-P1U' 'E2E4 Parish One Updated' "e2e4-p1u$suffix" "e2e4-p1-admin-u$suffix" @{ id = "$p1"; stateId = "$stateB" }) (Logo 'again.png' (PngBytes 90) 'image/png') $tokRW
    $logoG = SqlValue "SELECT LogoFileName FROM dbo.Parish WHERE Id = $p1"
    $logoGPath = Join-Path $logoFolder $logoG
    $del1 = Call 'DELETE' "Parish/DeleteParish?id=$p1" $null $tokRW
    $messages.Add($del1.Json.statusMessage)
    $delRow = Row "SELECT p.IsDeleted, CASE WHEN p.LogoFileName IS NULL THEN 0 ELSE 1 END, p.UpdatedBy, a.IsDeleted, a.UpdatedBy FROM dbo.Parish p INNER JOIN dbo.UserDetails a ON a.Id = $adminId1 WHERE p.Id = $p1"
    $after = Call 'GET' "Parish/GetParish?id=$p1" $null $tokA
    $afterUsers = Call 'GET' "Parish/GetParishUsers?id=$p1" $null $tokA
    $afterLogo = GetFile "Parish/GetLogo?id=$p1" $tokA
    $afterList = Call 'GET' 'Parish/GetParishes?search=E2E4-P1' $null $tokA
    Check 'API-5.4' 'A parish with only its administrator (a deleted member does not count) is deleted: 200 "Deleted successfully."; the parish and its administrator account are soft deleted by the signed-in user, the logo file is removed, GetParish / GetParishUsers / GetLogo answer 404, the list no longer shows it, and no other account was touched' ($parishLogoBefore.Status -eq 200 -and $del1.Status -eq 200 -and $del1.Json.statusMessage -eq 'Deleted successfully.' -and $delRow[0] -eq '1' -and $delRow[1] -eq '0' -and $delRow[2] -eq "$idRW" -and $delRow[3] -eq '1' -and $delRow[4] -eq "$idRW" -and -not (Test-Path $logoGPath) -and $after.Status -eq 404 -and $afterUsers.Status -eq 404 -and $afterLogo.Status -eq 404 -and @($afterList.Json.resultData.items | Where-Object { $_.id -eq $p1 }).Count -eq 0 -and [int](SqlValue "SELECT COUNT(*) FROM dbo.UserDetails WHERE IsDeleted = 0 AND Id NOT IN ($adminId1)") -eq $untouched0) "status=$($del1.Status) row=$($delRow -join '|')"
    $del1again = Call 'DELETE' "Parish/DeleteParish?id=$p1" $null $tokA
    $delUnknown = Call 'DELETE' 'Parish/DeleteParish?id=999999999' $null $tokA
    $messages.Add($del1again.Json.statusMessage)
    Check 'API-5.5' 'Deleting a parish that is already deleted, or does not exist, answers 404 "No record found." (the legacy always said success)' ($del1again.Status -eq 404 -and $del1again.Json.statusMessage -eq 'No record found.' -and $delUnknown.Status -eq 404) "$($del1again.Status) $($delUnknown.Status)"
    $reuse = CallForm 'POST' 'Parish/SaveParish' (ParishForm $dioA 'E2E4-P1U' 'E2E4 Parish One Again' "e2e4-p1u$suffix" "e2e4-p1-admin-u$suffix") $null $tokA
    Check 'API-5.6' 'The code, the parish e-mail and the administrator e-mail of a deleted parish can be used again (the unique indexes cover live rows only)' ($reuse.Status -eq 201) "status=$($reuse.Status)"
    $p1b = [int]$reuse.Json.resultData
    $pastorFree = Call 'GET' "Parish/GetParishOptions?dioceseId=$dioA" $null $tokA
    $od = $pastorFree.Json.resultData
    Check 'API-5.7' 'The parish was deleted without touching the rest: the pastor account of the deleted parish kept its record (not deleted), and the options list the free pastors of the diocese (Peter and Paul, not the priests who hold a place) with the dioceses, countries and states' ($pastorFree.Status -eq 200 -and @($od.dioceses | Where-Object { $_.dioceseId -eq $dioA }).Count -eq 1 -and $od.countries.Count -gt 100 -and $od.states.Count -gt 50 -and @($od.pastors | Where-Object { $_.personId -eq $pastor1 }).Count -eq 1 -and @($od.pastors | Where-Object { $_.personId -eq $pastor2 }).Count -eq 1 -and @($od.pastors | Where-Object { $_.personId -eq $pastorB }).Count -eq 0 -and @($od.clergy | Where-Object { $_.personId -eq $assoc }).Count -eq 1 -and (SqlValue "SELECT IsDeleted FROM dbo.UserDetails WHERE Id = $pastor1") -eq '0') "pastors=$(@($od.pastors).Count) clergy=$(@($od.clergy).Count)"
    $optNone = Call 'GET' 'Parish/GetParishOptions' $null $tokA
    Check 'API-5.8' 'Without a diocese the options carry the dioceses, countries and states and EMPTY pastor and clergy lists' ($optNone.Status -eq 200 -and @($optNone.Json.resultData.pastors).Count -eq 0 -and @($optNone.Json.resultData.clergy).Count -eq 0 -and @($optNone.Json.resultData.dioceses).Count -ge 2) ''

    # ===================== Lists: paging, sort whitelist, search, diocese filter (API-7) =====================
    foreach ($i in 1..6) {
        Sql "INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email) VALUES ($(if ($i % 2 -eq 0) { $dioB } else { $dioA }), N'E2E4-L$i', N'E2E4 List $(7 - $i)', N'Patron', DATEADD(DAY, $i * 100, '1980-01-01'), DATEADD(DAY, $i * 50, '1985-01-01'), N'1 Road', N'Town', $stateA, N'12345', 1, N'(555) 000-0000', N'e2e4-l$i$suffix');" | Out-Null
    }
    $all = Call 'GET' 'Parish/GetParishes?search=E2E4&pageSize=100' $null $tokA
    $expectedCount = [int](SqlValue "SELECT COUNT(*) FROM dbo.Parish WHERE MainParishId IS NULL AND IsDeleted = 0 AND (Name LIKE N'E2E4%' OR Code LIKE N'E2E4%')")
    $pg1 = Call 'GET' 'Parish/GetParishes?search=E2E4&pageSize=3&pageNumber=1' $null $tokA
    $pg2 = Call 'GET' 'Parish/GetParishes?search=E2E4&pageSize=3&pageNumber=2' $null $tokA
    $ids1 = @($pg1.Json.resultData.items | ForEach-Object { $_.id })
    $ids2 = @($pg2.Json.resultData.items | ForEach-Object { $_.id })
    Check 'API-7.1' 'The list is server-paged: pageSize and pageNumber are applied in SQL, totalCount is the count of all matches, pages do not overlap, no mission parish is listed and the page carries only the legacy grid columns (no password, hash or account id)' ($all.Status -eq 200 -and $all.Json.resultData.totalCount -eq $expectedCount -and @($all.Json.resultData.items).Count -eq $expectedCount -and $pg1.Json.resultData.items.Count -eq 3 -and $pg2.Json.resultData.items.Count -eq 3 -and @($ids1 | Where-Object { $ids2 -contains $_ }).Count -eq 0 -and $pg1.Json.resultData.pageNumber -eq 1 -and $pg1.Json.resultData.pageSize -eq 3 -and $all.Raw -notmatch 'assword' -and $all.Raw -notmatch 'adminUserId' -and @($all.Json.resultData.items | Where-Object { $_.code -eq 'E2E4-M1' }).Count -eq 0) "total=$($all.Json.resultData.totalCount) expected=$expectedCount"
    $sorts = @(
        @{ By = 'name'; Desc = $false; Order = 'p.Name, p.Id' }, @{ By = 'name'; Desc = $true; Order = 'p.Name DESC, p.Id DESC' }, @{ By = 'code'; Desc = $false; Order = 'p.Code, p.Id' }, @{ By = 'code'; Desc = $true; Order = 'p.Code DESC, p.Id DESC' },
        @{ By = 'startedOn'; Desc = $false; Order = 'p.StartedOn, p.Id' }, @{ By = 'startedOn'; Desc = $true; Order = 'p.StartedOn DESC, p.Id DESC' }, @{ By = 'establishedOn'; Desc = $false; Order = 'p.EstablishedOn, p.Id' },
        @{ By = 'establishedOn'; Desc = $true; Order = 'p.EstablishedOn DESC, p.Id DESC' }, @{ By = 'dioceseName'; Desc = $false; Order = 'd.Name, p.Name, p.Id' }, @{ By = 'dioceseName'; Desc = $true; Order = 'd.Name DESC, p.Name, p.Id' }
    )
    $sortOk = $true
    $sortDetail = ''
    foreach ($s in $sorts) {
        $r = Call 'GET' "Parish/GetParishes?search=E2E4&pageSize=100&sortBy=$($s.By)&sortDescending=$($s.Desc.ToString().ToLower())" $null $tokA
        $expected = Column "SELECT CAST(p.Id AS varchar(10)) FROM dbo.Parish p INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE p.MainParishId IS NULL AND p.IsDeleted = 0 AND (p.Name LIKE N'E2E4%' OR p.Code LIKE N'E2E4%') ORDER BY $($s.Order)"
        $got2 = @($r.Json.resultData.items | ForEach-Object { "$($_.id)" })
        if ($r.Status -ne 200 -or ($expected -join ',') -ne ($got2 -join ',')) { $sortOk = $false; $sortDetail += " $($s.By)/$($s.Desc)" }
    }
    Check 'API-7.2' 'Every sort of the whitelist (name, code, dioceseName, startedOn, establishedOn, both directions) returns exactly the order SQL gives, with the Id as the unique tie-breaker' $sortOk $sortDetail
    $unknownSort = Call 'GET' 'Parish/GetParishes?search=E2E4&pageSize=100&sortBy=PasswordHash' $null $tokA
    $injectSort = Call 'GET' "Parish/GetParishes?sortBy=name;DROP TABLE dbo.Parish" $null $tokA
    $defaultSort = Call 'GET' 'Parish/GetParishes?search=E2E4&pageSize=100' $null $tokA
    Check 'API-7.3' 'A sort name outside the whitelist is never put into SQL: it falls back to the default order (name) or is refused with 400; the parish table is intact' (($unknownSort.Status -eq 200 -and (@($unknownSort.Json.resultData.items | ForEach-Object { $_.id }) -join ',') -eq (@($defaultSort.Json.resultData.items | ForEach-Object { $_.id }) -join ',') -or $unknownSort.Status -eq 400) -and ($injectSort.Status -in 200, 400) -and [int](SqlValue 'SELECT COUNT(*) FROM dbo.Parish') -gt 0) "unknown=$($unknownSort.Status) inject=$($injectSort.Status)"
    $s1 = Call 'GET' 'Parish/GetParishes?search=E2E4 List 1' $null $tokA
    $s2 = Call 'GET' 'Parish/GetParishes?search=e2e4-l3' $null $tokA
    $s3 = Call 'GET' 'Parish/GetParishes?search=List 1' $null $tokA
    $f1 = Call 'GET' "Parish/GetParishes?search=E2E4&dioceseId=$dioB&pageSize=100" $null $tokA
    $f1Expected = [int](SqlValue "SELECT COUNT(*) FROM dbo.Parish WHERE DioceseId = $dioB AND MainParishId IS NULL AND IsDeleted = 0 AND (Name LIKE N'E2E4%' OR Code LIKE N'E2E4%')")
    Check 'API-7.4' 'Search is a prefix match on the name or the code (case-insensitive); a middle-of-the-name text finds nothing; the diocese filter limits the list to that diocese' ($s1.Json.resultData.totalCount -eq 1 -and $s1.Json.resultData.items[0].name -eq 'E2E4 List 1' -and $s2.Json.resultData.totalCount -eq 1 -and $s2.Json.resultData.items[0].code -eq 'E2E4-L3' -and $s3.Json.resultData.totalCount -eq 0 -and $f1.Json.resultData.totalCount -eq $f1Expected -and @($f1.Json.resultData.items | Where-Object { $_.dioceseId -ne $dioB }).Count -eq 0) "s1=$($s1.Json.resultData.totalCount) s2=$($s2.Json.resultData.totalCount) s3=$($s3.Json.resultData.totalCount) filter=$($f1.Json.resultData.totalCount)/$f1Expected"
    Sql "INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email) VALUES ($dioA, $p1b, N'E2E4-M2', N'E2E4 Mission Two', N'Patron', '2000-01-01', '2000-01-01', N'1 Road', N'Town', $stateA, N'12345', 1, N'(555) 000-0000', N'e2e4-m2$suffix'), ($dioA, $p1b, N'E2E4-M3', N'E2E4 Mission Three', N'Patron', '2000-01-01', '2000-01-01', N'1 Road', N'Town', $stateA, N'12345', 1, N'(555) 000-0000', N'e2e4-m3$suffix');" | Out-Null
    $withMission = Call 'GET' 'Parish/GetParishes?search=E2E4-P1U' $null $tokA
    $mRow = @($withMission.Json.resultData.items)[0]
    Check 'API-7.5' 'The list row shows the diocese name and the number of mission parishes (2) and InUse = true for a parish with mission parishes; the mission parishes themselves are not rows' ($mRow.id -eq $p1b -and $mRow.missionParishCount -eq 2 -and $mRow.inUse -eq $true -and $mRow.dioceseName -eq 'E2E4 Diocese Alpha' -and $mRow.dioceseId -eq $dioA -and $withMission.Json.resultData.totalCount -eq 1) "row=$($mRow | ConvertTo-Json -Compress)"
    $bad = @(
        (Call 'GET' 'Parish/GetParishes?pageNumber=0' $null $tokA), (Call 'GET' 'Parish/GetParishes?pageSize=0' $null $tokA), (Call 'GET' 'Parish/GetParishes?pageSize=100000' $null $tokA),
        (Call 'GET' 'Parish/GetParishes?dioceseId=0' $null $tokA), (Call 'GET' 'Parish/GetParishUsers?id=0' $null $tokA), (Call 'GET' ('Parish/GetParishes?search=' + ('x' * 500)) $null $tokA)
    )
    Check 'API-7.6' 'Out-of-range paging, a diocese filter of 0, a parish id of 0 and a search text that is too long answer 400 before the action runs' (@($bad | Where-Object { $_.Status -ne 400 }).Count -eq 0) (($bad | ForEach-Object { $_.Status }) -join ' ')
    foreach ($b in $bad) { foreach ($e in @($b.Json.errors)) { $messages.Add($e.message) } }

    # Users of a parish (API-7 continued)
    Sql "DECLARE @pw varbinary(512); EXEC dbo.usp_Password_Encrypt @Password = N'$tempPassword', @PasswordEncrypted = @pw OUTPUT;
         INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive) VALUES
         ($dioA, $p1b, N'e2e4-u1$suffix', @pw, N'Zed', N'Alpha', 7, 1), ($dioA, $p1b, N'e2e4-u2$suffix', @pw, N'Yan', N'Bravo', 10, 0), ($dioA, $p1b, N'e2e4-u3$suffix', @pw, N'Xia', N'Charlie', 7, 1),
         ($dioA, $p1b, N'e2e4-u4$suffix', @pw, N'Wes', N'Delta', 10, 1), ($dioA, $p1b, N'e2e4-gone$suffix', @pw, N'Gone', N'Deleted', 10, 1);
         UPDATE dbo.UserDetails SET IsDeleted = 1 WHERE Email = N'e2e4-gone$suffix';" | Out-Null
    $us = Call 'GET' "Parish/GetParishUsers?id=$p1b&pageSize=100" $null $tokA
    $usExpected = [int](SqlValue "SELECT COUNT(*) FROM dbo.UserDetails WHERE ParishId = $p1b AND IsDeleted = 0")
    $usItems = @($us.Json.resultData.items)
    $usNames = @($usItems | ForEach-Object { "$($_.lastName)" })
    Check 'API-7.7' 'GetParishUsers lists the live accounts of the parish (the administrator flagged IsAdministrator, a deleted account excluded), names the parish and its diocese, orders by last name then first name, and has NO password, hash or account-state secret in any row' ($us.Status -eq 200 -and $us.Json.resultData.totalCount -eq $usExpected -and $usItems.Count -eq $usExpected -and $us.Json.resultData.parishName -eq 'E2E4 Parish One Again' -and $us.Json.resultData.dioceseName -eq 'E2E4 Diocese Alpha' -and @($usItems | Where-Object { $_.isAdministrator }).Count -eq 1 -and (@($usItems | Where-Object { $_.email -like '*gone*' }).Count -eq 0) -and (($usNames -join ',') -eq (@($usNames | Sort-Object) -join ',')) -and $us.Raw -notmatch 'assword' -and $us.Raw -notmatch 'ash"') "total=$($us.Json.resultData.totalCount) expected=$usExpected names=$($usNames -join ',')"
    $usRole = Call 'GET' "Parish/GetParishUsers?id=$p1b&pageSize=100&sortBy=role" $null $tokA
    $usEmail = Call 'GET' "Parish/GetParishUsers?id=$p1b&pageSize=100&sortBy=email&sortDescending=true" $null $tokA
    $usStatus = Call 'GET' "Parish/GetParishUsers?id=$p1b&pageSize=100&sortBy=status" $null $tokA
    $usSearch = Call 'GET' "Parish/GetParishUsers?id=$p1b&search=Br" $null $tokA
    $usPage = Call 'GET' "Parish/GetParishUsers?id=$p1b&pageSize=2&pageNumber=2" $null $tokA
    $usUnknown = Call 'GET' 'Parish/GetParishUsers?id=999999999' $null $tokA
    $usDeleted = Call 'GET' "Parish/GetParishUsers?id=$p1" $null $tokA
    $emailsDesc = @($usEmail.Json.resultData.items | ForEach-Object { $_.email })
    Check 'API-7.8' 'GetParishUsers sorts by role, e-mail (descending) and status, searches by the start of the last name, first name or e-mail, pages in SQL (page 2 of size 2), and answers 404 for an unknown or deleted parish' ($usRole.Status -eq 200 -and $usEmail.Status -eq 200 -and (($emailsDesc -join ',') -eq (@($emailsDesc | Sort-Object -Descending) -join ',')) -and $usStatus.Status -eq 200 -and $usSearch.Json.resultData.totalCount -eq 1 -and $usSearch.Json.resultData.items[0].lastName -eq 'Bravo' -and $usPage.Json.resultData.items.Count -eq 2 -and $usPage.Json.resultData.totalCount -eq $usExpected -and $usUnknown.Status -eq 404 -and $usDeleted.Status -eq 404) "$($usRole.Status) $($usEmail.Status) $($usStatus.Status) search=$($usSearch.Json.resultData.totalCount) page=$($usPage.Json.resultData.items.Count) unknown=$($usUnknown.Status) deleted=$($usDeleted.Status)"

    # ===================== The Diocese service: duplicate diocese name is a 409 (regression of phase 3) =====================
    if (-not $env:E2E_SKIP_DIOCESE_API -and $tokDioceseAdmin) {
        $dBody = @{ name = 'E2E4 Diocese Alpha'; startedOn = '2000-01-15'; establishedOn = '2001-06-01'; addressLine1 = '1 Cathedral Square'; city = 'Springfield'; stateId = $stateA; zipCode = '95014-1234'; countryId = 1; email = "office-e2e4-da$suffix"; mobile = '(555) 123-4567' }
        $own = Call 'PUT' 'Diocese/UpdateDiocese' $dBody $tokDioceseAdmin $dioceseBase
        $dBody['name'] = 'e2e4 diocese beta'
        $dup = Call 'PUT' 'Diocese/UpdateDiocese' $dBody $tokDioceseAdmin $dioceseBase
        $messages.Add($dup.Json.statusMessage)
        $nameNow = SqlValue "SELECT Name FROM dbo.Diocese WHERE Id = $dioA"
        $dBody['name'] = 'E2E4 Diocese Alpha Renamed'
        $ren = Call 'PUT' 'Diocese/UpdateDiocese' $dBody $tokDioceseAdmin $dioceseBase
        Check 'DIO-1' 'Diocese service: the Diocese portal''s profile update answers 409 "A Diocese With This Name Already Exists." for a name another diocese holds (any letter case; it was HTTP 500 at the unique index after script 028), 200 for its own unchanged name and for a new unique name; the 409 changed nothing' ($own.Status -eq 200 -and $dup.Status -eq 409 -and $dup.Json.statusMessage -eq 'A Diocese With This Name Already Exists.' -and $nameNow -eq 'E2E4 Diocese Alpha' -and $ren.Status -eq 200 -and (SqlValue "SELECT Name FROM dbo.Diocese WHERE Id = $dioA") -eq 'E2E4 Diocese Alpha Renamed') "own=$($own.Status) dup=$($dup.Status) renamed=$($ren.Status)"
    }

    # ===================== A country without states (API-3.11) =====================
    # The state is required only when the country has states; a state that is given must belong to the country (decision of 2026-11-10; script 037 made dbo.Parish.StateId nullable).
    $noStateCountry = [int](SqlValue "SELECT TOP 1 c.Id FROM dbo.Country c WHERE c.IsActive = 1 AND NOT EXISTS (SELECT 1 FROM dbo.State s WHERE s.CountryId = c.Id AND s.IsActive = 1) ORDER BY c.Id")
    $ns1 = CallForm 'POST' 'Parish/SaveParish' (ParishForm $dioA 'E2E4-NS1' 'E2E4 No States One' "e2e4-ns1$suffix" "e2e4-ns1-admin$suffix" @{ stateId = $null; countryId = "$noStateCountry"; zipCode = 'AB12 3CD' }) $null $tokA
    $ns2 = CallForm 'POST' 'Parish/SaveParish' (ParishForm $dioA 'E2E4-NS2' 'E2E4 No States Two' "e2e4-ns2$suffix" "e2e4-ns2-admin$suffix" @{ stateId = "$stateA"; countryId = "$noStateCountry"; zipCode = 'AB12 3CD' }) $null $tokA
    $ns3 = CallForm 'POST' 'Parish/SaveParish' (ParishForm $dioA 'E2E4-NS3' 'E2E4 States Required' "e2e4-ns3$suffix" "e2e4-ns3-admin$suffix" @{ stateId = $null }) $null $tokA
    $nsId = [int]$ns1.Json.resultData
    $ns4 = CallForm 'PUT' 'Parish/UpdateParish' (ParishForm $dioA 'E2E4-NS1' 'E2E4 No States One' "e2e4-ns1$suffix" "e2e4-ns1-admin$suffix" @{ id = "$nsId"; stateId = $null; countryId = "$noStateCountry"; zipCode = 'AB12 3CD'; city = 'Hamilton'; password = $null; confirmPassword = $null }) $null $tokA
    $ns5 = CallForm 'PUT' 'Parish/UpdateParish' (ParishForm $dioA 'E2E4-NS1' 'E2E4 No States One' "e2e4-ns1$suffix" "e2e4-ns1-admin$suffix" @{ id = "$nsId"; stateId = $null; password = $null; confirmPassword = $null }) $null $tokA
    $nsGet = Call 'GET' "Parish/GetParish?id=$nsId" $null $tokA
    $nsRow = SqlValue "SELECT CAST(ISNULL(StateId, 0) AS varchar(10)) + '/' + CAST(CountryId AS varchar(10)) + '/' + City FROM dbo.Parish WHERE Id = $nsId"
    foreach ($x in @($ns2, $ns3, $ns5)) { $messages.Add($x.Json.statusMessage) }
    Check 'API-3.11' 'A parish of a country WITHOUT states saves without a state (201, StateId NULL in the table) and the update keeps it (200, GetParish answers a null state); a state of another country given with it answers 422 "The Selected State Does Not Belong To The Country."; a country WITH states and no state answers 422 "State Is Required For The Selected Country."; nothing was created by the refusals' ($noStateCountry -gt 0 -and $ns1.Status -eq 201 -and $nsId -gt 0 -and $ns4.Status -eq 200 -and $nsRow -eq "0/$noStateCountry/Hamilton" -and $nsGet.Status -eq 200 -and $null -eq $nsGet.Json.resultData.stateId -and $ns2.Status -eq 422 -and $ns2.Json.statusMessage -eq 'The Selected State Does Not Belong To The Country.' -and $ns3.Status -eq 422 -and $ns3.Json.statusMessage -eq 'State Is Required For The Selected Country.' -and $ns5.Status -eq 422 -and $ns5.Json.statusMessage -eq 'State Is Required For The Selected Country.' -and [int](SqlValue "SELECT COUNT(*) FROM dbo.Parish WHERE Code IN (N'E2E4-NS2', N'E2E4-NS3')") -eq 0) "country=$noStateCountry create=$($ns1.Status) update=$($ns4.Status) row=$nsRow wrongState=$($ns2.Status) needed=$($ns3.Status) noStateUpdateNoCountry=$($ns5.Status)"
    if (-not $env:E2E_SKIP_DIOCESE_API -and $tokDioceseAdmin) {
        $nsDio = Call 'GET' "Parish/GetParish?id=$nsId" $null $tokDioceseAdmin $dioceseBase
        Check 'API-3.12' 'The Diocese portal still finds a parish saved without a state (its read joins the state with a LEFT JOIN, script 039): GetParish answers 200' ($nsDio.Status -eq 200 -and $nsDio.Json.resultData.parish.code -eq 'E2E4-NS1') "status=$($nsDio.Status)"
    }
    [void](Call 'DELETE' "Parish/DeleteParish?id=$nsId" $null $tokA)

    # ===================== Messages and secrets (API-8) =====================
    Check 'API-8.1' 'Every message the API sent in this run is Title Case and ends with a period' (@($messages | Where-Object { -not (IsTitleCase $_) }).Count -eq 0) ((($messages | Where-Object { -not (IsTitleCase $_) }) | Select-Object -Unique) -join ' | ')
    $text = $allRaw.ToString()
    Check 'API-8.2' 'No password, encrypted password or hash, or stack trace appears in any answer of this run (the typed passwords, "passwordHash", "passwordEncrypted")' ($text -notmatch '"passwordEncrypted"' -and $text -notmatch '"passwordHash"' -and $text -notmatch [regex]::Escape($tempPassword) -and $text -notmatch [regex]::Escape($strongPassword) -and $text -notmatch [regex]::Escape($newPassword) -and $text -notmatch 'System\.' -and $text -notmatch 'at CatholicConnect') ''
    $docs = Call 'GET' '../../swagger/docs.json'
    Check 'API-8.3' 'The Swagger document list answers 200' ($docs.Status -eq 200 -or $viaGateway) "status=$($docs.Status)"

    # ===================== Database: no dynamic SQL, plan on 100,000 rows (DB-1) =====================
    $scriptDir = Join-Path (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))))) 'Source\Database\2.Script'
    $script = Join-Path $scriptDir '048_ParishAcutis_Parish_PasswordEncrypted.sql'
    if (Test-Path $script) {
        $code = (Get-Content $script) | Where-Object { $_ -notmatch '^\s*--' }
        $dyn = @($code | Select-String -Pattern 'sp_executesql|EXEC\s*\(|EXECUTE\s*\(|EXEC\s+@|EXECUTE\s+@')
        Check 'DB-1.1' 'The procedure has no dynamic SQL (no sp_executesql, no EXEC of a built string), no SELECT *, no cursor and no NOLOCK' ($dyn.Count -eq 0 -and @($code | Select-String -Pattern 'SELECT\s+\*').Count -eq 0 -and @($code | Select-String -Pattern 'CURSOR|NOLOCK').Count -eq 0) "script=$([IO.Path]::GetFileName($script))"
    }
    else { Check 'DB-1.1' 'The procedure has no dynamic SQL' $false "script not found: $script" }

    $seed = @'
SET NOCOUNT ON;
DECLARE @p0 int = (SELECT COUNT(*) FROM dbo.Parish), @u0 int = (SELECT COUNT(*) FROM dbo.UserDetails), @d0 int = (SELECT COUNT(*) FROM dbo.Diocese);
BEGIN TRANSACTION;
DECLARE @s int = (SELECT TOP 1 Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id);
;WITH n AS (SELECT TOP (100) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects)
INSERT INTO dbo.Diocese (Code, Name, StartedOn, EstablishedOn, Mobile, AddressLine1, City, Email)
SELECT N'SEEDD/' + CAST(i AS nvarchar(10)), N'Seed Diocese ' + CAST(i AS nvarchar(10)), '1900-01-01', '1900-01-01', N'(555) 000-0000', N'1 Seed Street', N'Seedville', N'seedd' + CAST(i AS nvarchar(10)) + N'@seed.local' FROM n;
;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b CROSS JOIN sys.all_objects c)
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
SELECT d.Id, N'SEED/' + CAST(n.i AS nvarchar(10)), N'Seed Parish ' + CAST(n.i AS nvarchar(10)), N'Patron', DATEADD(DAY, n.i % 20000, '1900-01-01'), DATEADD(DAY, (n.i * 7) % 20000, '1900-01-01'), N'1 Seed Street', N'Seedville', @s, N'12345', 1, N'(555) 000-0000', N'seedp' + CAST(n.i AS nvarchar(10)) + N'@seed.local'
FROM n INNER JOIN (SELECT Id, ROW_NUMBER() OVER (ORDER BY Id) AS rn FROM dbo.Diocese WHERE Code LIKE N'SEEDD/%') AS d ON d.rn = (n.i % 100) + 1;
INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
SELECT TOP (2000) p.DioceseId, p.Id, N'SEEDM/' + CAST(p.Id AS nvarchar(10)), N'Seed Mission ' + CAST(p.Id AS nvarchar(10)), N'Patron', '1900-01-01', '1900-01-01', N'1 Seed Street', N'Seedville', @s, N'12345', 1, N'(555) 000-0000', N'seedm' + CAST(p.Id AS nvarchar(10)) + N'@seed.local'
FROM dbo.Parish AS p WHERE p.Code LIKE N'SEED/%' ORDER BY p.Id;
-- script 070: a family for every other seeded parish (the list reads Parish.Family and Parish.Member for the InUse flag of the 20 rows of a page)
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId)
SELECT p.Id, N'SF' + CAST(p.Id AS nvarchar(10)), N'Seed Family', N'5550000000', N'seedf' + CAST(p.Id AS nvarchar(10)) + N'@seed.local', N'1 Seed Street', N'Seedville', N'12345', 1 FROM dbo.Parish AS p WHERE p.Code LIKE N'SEED/%' AND p.Id % 2 = 0;
DECLARE @sp int = (SELECT Id FROM dbo.Parish WHERE Code = N'SEED/50000'), @sd int = (SELECT DioceseId FROM dbo.Parish WHERE Code = N'SEED/50000');
;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b CROSS JOIN sys.all_objects c)
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive)
SELECT @sd, @sp, N'seedu' + CAST(i AS nvarchar(10)) + N'@seed.local', 0x00, N'First' + CAST(i % 5000 AS nvarchar(10)), N'Last' + CAST(i % 7000 AS nvarchar(10)), CASE WHEN i % 3 = 0 THEN 6 ELSE 7 END, CASE WHEN i % 9 = 0 THEN 0 ELSE 1 END FROM n;
DECLARE @sdd int = (SELECT TOP 1 DioceseId FROM dbo.Parish WHERE Code = N'SEED/777');
UPDATE STATISTICS dbo.Parish; UPDATE STATISTICS dbo.UserDetails; UPDATE STATISTICS dbo.Diocese; UPDATE STATISTICS Parish.Family;
CREATE TABLE #t (Label nvarchar(50), Ms int);
DECLARE @s0 datetime2;
EXEC ParishAcutis.usp_Parish_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 5; -- warm-up: compiles the procedure
EXEC ParishAcutis.usp_Parish_Manage @ActionId = 7, @Id = @sp, @PageNumber = 1, @PageSize = 5;
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Parish_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20; INSERT #t VALUES (N'list name page 1', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Parish_Manage @ActionId = 5, @PageNumber = 5000, @PageSize = 20; INSERT #t VALUES (N'list name deep page', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Parish_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20, @SortDescending = 1; INSERT #t VALUES (N'list name desc', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Parish_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20, @SortBy = N'code'; INSERT #t VALUES (N'list code', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Parish_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20, @SortBy = N'startedOn', @SortDescending = 1; INSERT #t VALUES (N'list startedOn desc', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Parish_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20, @SortBy = N'establishedOn'; INSERT #t VALUES (N'list establishedOn', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Parish_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20, @SortBy = N'dioceseName'; INSERT #t VALUES (N'list dioceseName', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Parish_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20, @SortBy = N'dioceseName', @SortDescending = 1; INSERT #t VALUES (N'list dioceseName desc', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Parish_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20, @Search = N'Seed Parish 77'; INSERT #t VALUES (N'list name search', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Parish_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20, @Search = N'SEED/123'; INSERT #t VALUES (N'list code search', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Parish_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20, @DioceseId = @sdd; INSERT #t VALUES (N'list diocese filter', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Parish_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20, @DioceseId = @sdd, @SortBy = N'code', @SortDescending = 1; INSERT #t VALUES (N'list diocese filter code desc', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Parish_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20, @DioceseId = @sdd, @SortBy = N'startedOn'; INSERT #t VALUES (N'list diocese filter startedOn', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Parish_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20, @Search = N'Seed', @SortBy = N'code', @DioceseId = @sdd; INSERT #t VALUES (N'list search+sort+filter', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Parish_Manage @ActionId = 7, @Id = @sp, @PageNumber = 1, @PageSize = 20; INSERT #t VALUES (N'users name page 1', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Parish_Manage @ActionId = 7, @Id = @sp, @PageNumber = 500, @PageSize = 20; INSERT #t VALUES (N'users name deep page', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Parish_Manage @ActionId = 7, @Id = @sp, @PageNumber = 1, @PageSize = 20, @SortBy = N'email', @SortDescending = 1; INSERT #t VALUES (N'users email desc', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Parish_Manage @ActionId = 7, @Id = @sp, @PageNumber = 1, @PageSize = 20, @SortBy = N'role'; INSERT #t VALUES (N'users role', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Parish_Manage @ActionId = 7, @Id = @sp, @PageNumber = 1, @PageSize = 20, @SortBy = N'status'; INSERT #t VALUES (N'users status', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Parish_Manage @ActionId = 7, @Id = @sp, @PageNumber = 1, @PageSize = 20, @Search = N'Last123'; INSERT #t VALUES (N'users search last name', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Parish_Manage @ActionId = 7, @Id = @sp, @PageNumber = 1, @PageSize = 20, @Search = N'seedu99'; INSERT #t VALUES (N'users search e-mail', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SET @s0 = SYSUTCDATETIME(); EXEC ParishAcutis.usp_Parish_Manage @ActionId = 4, @Id = @sp; INSERT #t VALUES (N'get by id', DATEDIFF(MILLISECOND, @s0, SYSUTCDATETIME()));
SELECT N'TIMING ' + Label + N' ' + CAST(Ms AS nvarchar(10)) FROM #t;
ROLLBACK TRANSACTION;
SELECT N'ROWS ' + CAST((SELECT COUNT(*) FROM dbo.Parish) - @p0 AS nvarchar(10)) + N' ' + CAST((SELECT COUNT(*) FROM dbo.UserDetails) - @u0 AS nvarchar(10)) + N' ' + CAST((SELECT COUNT(*) FROM dbo.Diocese) - @d0 AS nvarchar(10));
'@
    $seedFile = Join-Path ([IO.Path]::GetTempPath()) ('e2e-phase4-plan-' + [Guid]::NewGuid().ToString('N') + '.sql')
    Set-Content -Path $seedFile -Value $seed -Encoding UTF8
    try { $planOut = & sqlcmd -C -I -b -h -1 -W -i $seedFile } finally { Remove-Item $seedFile -Force -ErrorAction SilentlyContinue }
    $timings = @($planOut | Where-Object { $_ -like 'TIMING *' } | ForEach-Object { $p = $_.Substring(7); $i = $p.LastIndexOf(' '); [pscustomobject]@{ Label = $p.Substring(0, $i); Ms = [int]$p.Substring($i + 1) } })
    $rowsLine = @($planOut | Where-Object { $_ -like 'ROWS *' })[0]
    Check 'DB-1.2' 'Every list and read call answers within 400 ms with 100 dioceses, 100,000 parishes (2,000 mission parishes) and 100,000 users of one parish in the tables (sorts in both directions, searches, diocese filter, deep pages), and the seeded rows are rolled back (row counts back to the start)' ($timings.Count -eq 22 -and @($timings | Where-Object { $_.Ms -gt 400 }).Count -eq 0 -and $rowsLine -eq 'ROWS 0 0 0') ((($timings | ForEach-Object { "$($_.Label)=$($_.Ms)ms" }) -join '; ') + " | $rowsLine")
    Check 'DB-1.3' 'The rolled-back seed left nothing behind (no "Seed" parish, diocese or user)' ([int](SqlValue "SELECT (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'SEED%') + (SELECT COUNT(*) FROM dbo.Diocese WHERE Code LIKE N'SEEDD/%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'%@seed.local')") -eq 0) ''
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
