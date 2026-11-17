# End-to-end checks of the audit corrections of phase 8 that belong to the ParishAcutis API itself: the own profile and the own photo of the signed-in user
# (Authentication/GetProfile and GetMyPhoto, script 071) and the country order of the Lookup controller (script 072), against a RUNNING ParishAcutis API and the
# development database. The User Rights of the Parish portal (script 068), the Data Acquisition guards (069) and the parish delete guard (070) are covered by
# e2e-phase5.ps1, e2e-phase2.ps1 and e2e-phase4.ps1. Case list: .claude/phases/ParishAcutis/phase-8-audit-corrections/TEST.md.
#
# Prerequisites: the ParishAcutis API is running (dotnet run --project Source/Backend/src/Services/ParishAcutis/CatholicConnect.ParishAcutis.API --launch-profile http --no-build),
# scripts 019 to 025, 050, 051, 071 and 072 are applied, and ApplicationFilePath:Doc_BasePath of the API points at the folder given by $env:ACUTIS_DOC_BASE
# (default D:\CatholicConnectData\ParishAcutis, the development value). No account or password of the system is needed: the script creates its own temporary fictional
# accounts (e-mail ending @e2e.catholicconnect.local, a random password made in the script, stored through dbo.usp_Password_Encrypt as PasswordEncrypted, script 050) in
# ParishAcutis.UserDetails, writes one small PNG file into the photo folder, and removes everything it created in the finally block. Every account has the role Clerical
# (5), which has NO right on any page: the own profile and the own photo need no feature right. Secrets are never written in this file: the database comes from the
# environment of the shell that runs it.
#   $env:SQLCMDSERVER, $env:SQLCMDDBNAME, and for a SQL login $env:SQLCMDUSER, $env:SQLCMDPASSWORD (without them sqlcmd uses the Windows account)
# Optional: $env:ACUTIS_API_BASE (default http://localhost:5081/api/v1), $env:ACUTIS_DOC_BASE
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
    $req = New-Object System.Net.Http.HttpRequestMessage((New-Object System.Net.Http.HttpMethod($Method)), "$base/$Path")
    if ($Token) { $req.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $Token) }
    if ($null -ne $Body) { $req.Content = New-Object System.Net.Http.StringContent(($Body | ConvertTo-Json -Compress -Depth 8), [Text.Encoding]::UTF8, 'application/json') }
    $resp = $http.SendAsync($req).GetAwaiter().GetResult()
    $raw = $resp.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $parsed = $null
    try { $parsed = $raw | ConvertFrom-Json } catch { }
    [void]$allRaw.AppendLine($raw)
    return @{ Status = [int]$resp.StatusCode; Raw = $raw; Json = $parsed }
}

function GetFile([string]$Path, [string]$Token = $null) {
    $req = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Get, "$base/$Path")
    if ($Token) { $req.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $Token) }
    $resp = $http.SendAsync($req).GetAwaiter().GetResult()
    $bytes = $resp.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult()
    $type = if ($null -ne $resp.Content.Headers.ContentType) { $resp.Content.Headers.ContentType.MediaType } else { '' }
    $text = ''
    if ($type -like 'application/json*') { $text = [Text.Encoding]::UTF8.GetString($bytes); [void]$allRaw.AppendLine($text) }
    return @{ Status = [int]$resp.StatusCode; Bytes = $bytes; Type = $type; Raw = $text; Json = $(if ($text) { $text | ConvertFrom-Json } else { $null }) }
}

function Check([string]$Id, [string]$Case, [bool]$Ok, [string]$Detail = '') {
    $results.Add([pscustomobject]@{ Id = $Id; Case = $Case; Ok = $Ok; Detail = $Detail })
    $mark = if ($Ok) { 'PASS' } else { 'FAIL' }
    Write-Output ('{0}  {1}  {2}  {3}' -f $mark, $Id, $Case, $Detail)
}

function Sql([string]$Query) { & sqlcmd -C -I -b -h -1 -W -Q "SET NOCOUNT ON; $Query" }
function SqlValue([string]$Query) { return ((Sql $Query) | Select-Object -First 1) }
function Column([string]$Query) { return @(Sql $Query | Where-Object { $_ -ne '' }) }

function IsTitleCase([string]$Message) {
    if (-not $Message -or -not $Message.EndsWith('.')) { return $false }
    foreach ($word in ($Message.TrimEnd('.') -split ' ')) {
        if ($word.Length -gt 0 -and $word[0] -cmatch '[a-z]') { return $false }
    }
    return $true
}

$suffix = '@e2e.catholicconnect.local'
$tempPassword = 'E2e#Temp' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'a1'
$messages = New-Object System.Collections.Generic.List[string]
$photoName = 'e2e8' + [Guid]::NewGuid().ToString('N') + '.png'
$missingName = 'e2e8' + [Guid]::NewGuid().ToString('N') + '.png'
$pngHead = [byte[]](0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A)
$png = New-Object byte[] 120
[Array]::Copy($pngHead, $png, 8)
for ($i = 8; $i -lt 120; $i++) { $png[$i] = [byte]($i % 251) }

function Cleanup() {
    Sql "DELETE FROM ParishAcutis.UserDetails WHERE Email LIKE N'%$suffix';" | Out-Null
    foreach ($n in @($photoName, $missingName)) { $p = Join-Path $photoFolder $n; if (Test-Path $p) { Remove-Item $p -Force } }
}

try {
    Cleanup
    if (-not (Test-Path $photoFolder)) { New-Item -ItemType Directory -Path $photoFolder -Force | Out-Null }
    [IO.File]::WriteAllBytes((Join-Path $photoFolder $photoName), $png)
    $stateId = [int](SqlValue 'SELECT TOP 1 Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Name')
    $stateName = SqlValue "SELECT Name FROM dbo.State WHERE Id = $stateId"
    $countryName = SqlValue 'SELECT Name FROM dbo.Country WHERE Id = 1'
    Sql "DECLARE @pw varbinary(512); EXEC dbo.usp_Password_Encrypt @Password = N'$tempPassword', @PasswordEncrypted = @pw OUTPUT;
         INSERT INTO ParishAcutis.UserDetails (Email, PasswordEncrypted, FirstName, MiddleName, LastName, Gender, RoleId, HomePhone, CellPhone, OfficePhone, Address1, Address2, City, StateId, CountryId, ZipCode, PhotoFileName, IsActive, IsLocked) VALUES
         (N'e2e8-full$suffix', @pw, N'Ada', N'Marie', N'Lovelace', 1, 5, N'5550000001', N'5550000002', N'5550000003', N'1 Analytical Way', N'Suite 2', N'Londonville', $stateId, 1, N'12345', N'$photoName', 1, 0),
         (N'e2e8-bare$suffix', @pw, N'Bare', NULL, N'User', NULL, 5, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, 1, 0),
         (N'e2e8-missing$suffix', @pw, N'Missing', NULL, N'File', 0, 5, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, N'$missingName', 1, 0),
         (N'e2e8-other$suffix', @pw, N'Other', N'Person', N'Secret', 0, 4, N'5559999991', N'5559999992', N'5559999993', N'9 Other Road', NULL, N'Otherton', $stateId, 1, N'99999', NULL, 1, 0),
         (N'e2e8-inactive$suffix', @pw, N'In', NULL, N'Active', 0, 5, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, 1, 0);" | Out-Null
    function SignIn([string]$Email) { $s = Call 'POST' 'Authentication/SignIn' @{ email = $Email; password = $tempPassword }; return $s.Json.resultData.token }
    $tokFull = SignIn "e2e8-full$suffix"
    $tokBare = SignIn "e2e8-bare$suffix"
    $tokMissing = SignIn "e2e8-missing$suffix"
    $tokInactive = SignIn "e2e8-inactive$suffix"
    Check 'SETUP' 'Temporary accounts (full profile with a photo, bare profile, photo recorded but file missing, another user, one that is deactivated later) signed in' ($tokFull -and $tokBare -and $tokMissing -and $tokInactive -and $stateId -gt 0) "state=$stateName"

    # ===================== Own profile (API-1) =====================
    $anon = @((Call 'GET' 'Authentication/GetProfile'), (Call 'GET' 'Authentication/GetMyPhoto'), (Call 'GET' 'Authentication/GetProfile' $null 'not.a.token'))
    Check 'API-1.1' 'Anonymous calls (GetProfile, GetMyPhoto and a bad token) answer 401' (@($anon | Where-Object { $_.Status -ne 401 }).Count -eq 0) (($anon | ForEach-Object { $_.Status }) -join ' ')

    $guarded = Call 'GET' 'User/GetUsers' $null $tokFull
    $pf = Call 'GET' 'Authentication/GetProfile' $null $tokFull
    $p = $pf.Json.resultData
    $messages.Add($pf.Json.statusMessage)
    Check 'API-1.2' 'A user whose role has NO right on any page (User Details answers 403) reads the own profile: 200 "Data Retrieved Successfully." with names, gender, e-mail, role name, three phones, address, state and country names, zip code and hasPhoto' ($guarded.Status -eq 403 -and $pf.Status -eq 200 -and $pf.Json.statusMessage -eq 'Data Retrieved Successfully.' -and $p.firstName -eq 'Ada' -and $p.middleName -eq 'Marie' -and $p.lastName -eq 'Lovelace' -and $p.gender -eq 1 -and $p.email -eq "e2e8-full$suffix" -and $p.roleName -eq 'Clerical' -and $p.homePhone -eq '5550000001' -and $p.cellPhone -eq '5550000002' -and $p.officePhone -eq '5550000003' -and $p.address1 -eq '1 Analytical Way' -and $p.address2 -eq 'Suite 2' -and $p.city -eq 'Londonville' -and $p.stateName -eq $stateName -and $p.countryName -eq $countryName -and $p.zipCode -eq '12345' -and $p.hasPhoto -eq $true) "guarded=$($guarded.Status) status=$($pf.Status) role=$($p.roleName) state=$($p.stateName)"

    $expectedKeys = 'address1,address2,cellPhone,city,countryName,email,firstName,gender,hasPhoto,homePhone,lastName,middleName,officePhone,roleName,stateName,zipCode'
    $keys = (($p.PSObject.Properties.Name) | Sort-Object) -join ','
    Check 'API-1.3' 'The profile has exactly the contract fields: no password, encrypted password, hash, photo file name, identifier or audit column' ($keys -eq $expectedKeys -and $pf.Raw -notmatch '(?i)password' -and $pf.Raw -notmatch '(?i)photoFileName' -and $pf.Raw -notmatch $photoName -and $pf.Raw -notmatch '(?i)"(userId|id|createdBy|updatedBy|isActive|isLocked|isDeleted)"') $keys

    $other = Call 'GET' "Authentication/GetProfile?userId=0&id=0&email=e2e8-other$suffix" $null $tokFull
    Check 'API-1.4' 'The user is never taken from the request: userId, id and e-mail in the query string are ignored, the answer is still the own profile and nothing of another user (name, phone, address) appears' ($other.Status -eq 200 -and $other.Json.resultData.email -eq "e2e8-full$suffix" -and $other.Raw -notmatch 'Secret' -and $other.Raw -notmatch '5559999991' -and $other.Raw -notmatch 'Otherton') "email=$($other.Json.resultData.email)"

    $bare = Call 'GET' 'Authentication/GetProfile' $null $tokBare
    $b = $bare.Json.resultData
    Check 'API-1.5' 'A user whose profile columns were never saved gets nulls (middle name, gender, phones, address, state, country, zip), the names, e-mail and role, and hasPhoto false' ($bare.Status -eq 200 -and $b.firstName -eq 'Bare' -and $b.lastName -eq 'User' -and $b.roleName -eq 'Clerical' -and $null -eq $b.middleName -and $null -eq $b.gender -and $null -eq $b.homePhone -and $null -eq $b.cellPhone -and $null -eq $b.address1 -and $null -eq $b.stateName -and $null -eq $b.countryName -and $null -eq $b.zipCode -and $b.hasPhoto -eq $false) "status=$($bare.Status) hasPhoto=$($b.hasPhoto)"

    # ===================== Own photo (API-2) =====================
    $ph = GetFile 'Authentication/GetMyPhoto' $tokFull
    $same = ($ph.Bytes.Length -eq $png.Length) -and (-not (Compare-Object $ph.Bytes $png))
    Check 'API-2.1' 'GetMyPhoto returns the own photo file (200, image/png, the bytes that are stored) without any feature right' ($ph.Status -eq 200 -and $ph.Type -eq 'image/png' -and $same) "status=$($ph.Status) type=$($ph.Type) bytes=$($ph.Bytes.Length)"
    $noPic = GetFile 'Authentication/GetMyPhoto' $tokBare
    $noFile = GetFile 'Authentication/GetMyPhoto' $tokMissing
    $messages.Add($noPic.Json.statusMessage)
    Check 'API-2.2' 'No photo, or a photo recorded whose file is missing, answers 404 "No Record Found." with the envelope (never a path or a stack trace)' ($noPic.Status -eq 404 -and $noPic.Json.statusMessage -eq 'No Record Found.' -and $noFile.Status -eq 404 -and $noFile.Json.statusMessage -eq 'No Record Found.' -and $noFile.Raw -notmatch 'e2e8' -and $noFile.Raw -notmatch '(?i)D:\\') "none=$($noPic.Status) missing=$($noFile.Status)"
    $guardedPhoto = GetFile "User/GetPhoto?id=1" $tokFull
    Check 'API-2.3' 'The photo of ANOTHER user still needs the User Details right: the same user gets 403 from User/GetPhoto' ($guardedPhoto.Status -eq 403) "status=$($guardedPhoto.Status)"

    # ===================== A deactivated account (API-3) =====================
    Sql "UPDATE ParishAcutis.UserDetails SET IsActive = 0 WHERE Email = N'e2e8-inactive$suffix';" | Out-Null
    $inactive = @((Call 'GET' 'Authentication/GetProfile' $null $tokInactive), (GetFile 'Authentication/GetMyPhoto' $tokInactive))
    Sql "UPDATE ParishAcutis.UserDetails SET IsActive = 1, IsLocked = 1 WHERE Email = N'e2e8-inactive$suffix';" | Out-Null
    $locked = @((Call 'GET' 'Authentication/GetProfile' $null $tokInactive), (GetFile 'Authentication/GetMyPhoto' $tokInactive))
    Check 'API-3.1' 'A token of an account that was deactivated, or locked, after sign-in is refused with 401 by both actions (the account is re-read from the database)' (@($inactive + $locked | Where-Object { $_.Status -ne 401 }).Count -eq 0) "inactive=$(($inactive | ForEach-Object { $_.Status }) -join ' ') locked=$(($locked | ForEach-Object { $_.Status }) -join ' ')"

    # ===================== Country order (API-4; script 072) =====================
    $c = Call 'GET' 'Lookup/GetCountries' $null $tokFull
    $items = @($c.Json.resultData)
    $names = @($items | ForEach-Object { $_.countryName })
    $rest = @(Column 'SELECT Name FROM dbo.Country WHERE IsActive = 1 AND Id <> 1 ORDER BY Name, Id')
    $activeCount = [int](SqlValue 'SELECT COUNT(*) FROM dbo.Country WHERE IsActive = 1')
    $sameOrder = $true
    for ($i = 0; $i -lt 8; $i++) { if ($names[$i + 1] -ne $rest[$i]) { $sameOrder = $false } }
    Check 'API-4.1' 'The country list puts the United States (id 1) first and the other active countries after it by name (the first 8 compared with the database order); every active country is listed once' ($c.Status -eq 200 -and $items[0].countryId -eq 1 -and $items[0].countryName -eq $countryName -and $sameOrder -and $items.Count -eq $activeCount) "first=$($names[0]) second=$($names[1]) count=$($items.Count)/$activeCount"
    $s = Call 'GET' 'Lookup/GetStates?countryId=1' $null $tokFull
    $stateCount = [int](SqlValue 'SELECT COUNT(*) FROM dbo.State WHERE CountryId = 1 AND IsActive = 1')
    $sNames = @(@($s.Json.resultData) | ForEach-Object { $_.stateName })
    $sExpected = @(Column 'SELECT TOP 5 Name FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Name, Id')
    $sOk = $true
    for ($i = 0; $i -lt 5; $i++) { if ($sNames[$i] -ne $sExpected[$i]) { $sOk = $false } }
    Check 'API-4.2' 'The states of a country are unchanged: all active states by name (the first 5 compared with the database order)' ($s.Status -eq 200 -and @($s.Json.resultData).Count -eq $stateCount -and $sOk) "states=$(@($s.Json.resultData).Count)/$stateCount"

    # ===================== Answers (API-5) =====================
    $bad = @($messages | Where-Object { $_ } | Sort-Object -Unique | Where-Object { -not (IsTitleCase $_) })
    Check 'API-5.1' 'Every message of this run is Title Case and ends with a period' ($bad.Count -eq 0 -and $messages.Count -ge 2) "messages=$($messages.Count) notTitleCase=$($bad -join ' | ')"
    $text = $allRaw.ToString()
    Check 'API-5.2' 'No password, encrypted password, hash or stack trace appears in any answer of this run' ($text -notmatch '"passwordEncrypted"' -and $text -notmatch '"passwordHash"' -and $text -notmatch [regex]::Escape($tempPassword) -and $text -notmatch 'StackTrace' -and $text -notmatch ' at CatholicConnect\.') ''

    # ===================== Database (DB-1) =====================
    $scriptDir = Join-Path (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))))) 'Source\Database\2.Script'
    $static = @()
    foreach ($name in @('071_ParishAcutis_Authentication_Profile.sql', '072_ParishAcutis_Lookup_V2.sql')) {
        $script = Join-Path $scriptDir $name
        if (-not (Test-Path $script)) { $static += "missing $name"; continue }
        $code = (Get-Content $script) | Where-Object { $_ -notmatch '^\s*--' }
        if (@($code | Select-String -Pattern 'sp_executesql|EXEC\s*\(|EXECUTE\s*\(|EXEC\s+@|EXECUTE\s+@|SELECT\s+\*|CURSOR|NOLOCK|\bWHILE\b').Count -gt 0) { $static += "pattern in $name" }
    }
    Check 'DB-1.1' 'Scripts 071 and 072 have no dynamic SQL, no SELECT *, no cursor, no WHILE loop and no NOLOCK' ($static.Count -eq 0) ($static -join '; ')
}
finally {
    try { Cleanup } catch { Write-Output "cleanup failed: $($_.Exception.Message)" }
}

$left = [int](SqlValue "SELECT COUNT(*) FROM ParishAcutis.UserDetails WHERE Email LIKE N'%$suffix'")
$files = @(Get-ChildItem $photoFolder -Filter 'e2e8*' -ErrorAction SilentlyContinue).Count
Check 'CLEAN' 'After the run no temporary account and no temporary photo file is left' ($left -eq 0 -and $files -eq 0) "accounts=$left files=$files"

$failed = @($results | Where-Object { -not $_.Ok }).Count
Write-Output ''
Write-Output ('{0} cases, {1} passed, {2} failed' -f $results.Count, ($results.Count - $failed), $failed)
exit $failed
