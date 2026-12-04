# End-to-end checks of phase 11 steps 2 and 3 (the Organization features moved from the Donor SuperAdmin to the Acutis portal): OrganizationController (list, get,
# form options, add, edit) and OrganizationAccessRightController (list, save) of the ParishAcutis API, which read and write optionccom_ed through the second connection
# ConnectionStrings:EdConnString (scripts Optionccom_ed/062 and 063), with the menu features 14 and 15 of scripts 578 and 579 (optionccom_parish).
# Case list: .claude/phases/ParishAcutis/phase-11-organizations/TEST.md.
#
# The script starts the ParishAcutis API itself on port 5091 (--no-build: build the solution first; or set $env:E2E_API_DLL to a built
# CatholicConnect.ParishAcutis.API.dll, which then runs from its own folder, for example a copy built elsewhere while the normal one is in use). Its two connection strings are made from the SQLCMD variables of this shell
# (ConnString on $env:SQLCMDDBNAME, EdConnString on $env:E2E_ED_DBNAME, default optionccom_ed), put in the environment of that child process only and removed again; nothing
# is stored anywhere. No account or password of the system is needed: the script creates its own temporary fictional Acutis accounts (e-mail ending
# @e2e.catholicconnect.local, a random password made here, stored through dbo.usp_Password_Encrypt) in ParishAcutis.UserDetails of optionccom_parish: an administrator (role 1,
# Read/Write on feature 14 from script 578), a Read Only user (role 4, its right on feature 14 added for the run, marked CreatedBy = -99999) and a user without the right (role 5).
# The step 3 cases add ONE fictional organisation (e-mail e2e11-org-...@e2e.catholicconnect.local) through the API, edit it and save its access; every expected value
# is read from optionccom_ed directly. Existing organisations are only read. Everything the script created, in both databases, is removed in the finally block.
#   $env:SQLCMDSERVER, $env:SQLCMDDBNAME (optionccom_parish), and for a SQL login $env:SQLCMDUSER, $env:SQLCMDPASSWORD
# The script text is plain ASCII on purpose (Windows PowerShell 5.1 reads a file without a byte order mark as ANSI).
# Result: one line per case (PASS / FAIL) and a count; the exit code is the number of failures.

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$port = 5091
$base = "http://localhost:$port/api/v1"
$edDb = if ($env:E2E_ED_DBNAME) { $env:E2E_ED_DBNAME } else { 'optionccom_ed' }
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

function Check([string]$Id, [string]$Case, [bool]$Ok, [string]$Detail = '') {
    $results.Add([pscustomobject]@{ Id = $Id; Case = $Case; Ok = $Ok; Detail = $Detail })
    $mark = if ($Ok) { 'PASS' } else { 'FAIL' }
    Write-Output ('{0}  {1}  {2}  {3}' -f $mark, $Id, $Case, $Detail)
}

function Sql([string]$Query) { & sqlcmd -C -I -b -h -1 -W -Q "SET NOCOUNT ON; $Query" }
function SqlValue([string]$Query) { return ((Sql $Query) | Select-Object -First 1) }
function EdValue([string]$Query) { return ((& sqlcmd -C -I -b -h -1 -W -d $edDb -Q "SET NOCOUNT ON; $Query") | Select-Object -First 1) }

$suffix = '@e2e.catholicconnect.local'
$tempPassword = 'E2e#Temp' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'a1'
$api = $null

function Cleanup() {
    & sqlcmd -C -I -b -h -1 -W -d $edDb -Q "SET NOCOUNT ON; SET XACT_ABORT ON; BEGIN TRAN;
         DECLARE @Org TABLE (Id int PRIMARY KEY); INSERT INTO @Org SELECT OrganizationId FROM dbo.Organizations WHERE SchoolEMail LIKE 'e2e11-org-%@e2e.catholicconnect.local';
         DELETE FROM Donor.Ref_DonorDetails WHERE OrgId IN (SELECT Id FROM @Org) OR DonorId IN (SELECT UserId FROM dbo.UserDetails WHERE Email LIKE 'e2e11-org-%@e2e.catholicconnect.local');
         DELETE FROM dbo.Ref_EventManagerDetails WHERE OrgId IN (SELECT Id FROM @Org);
         DELETE FROM dbo.UserDetails WHERE Email LIKE 'e2e11-org-%@e2e.catholicconnect.local';
         DELETE FROM dbo.Organizations WHERE OrganizationId IN (SELECT Id FROM @Org); COMMIT;" | Out-Null
    Sql "DELETE FROM ParishAcutis.ModuleRight WHERE CreatedBy = -99999;
         DELETE FROM ParishAcutis.PasswordReset WHERE UserId IN (SELECT Id FROM ParishAcutis.UserDetails WHERE Email LIKE N'e2e11-%$suffix');
         DELETE FROM ParishAcutis.UserDetails WHERE Email LIKE N'e2e11-%$suffix';" | Out-Null
}

try {
    Cleanup
    Sql "DECLARE @pw varbinary(512); EXEC dbo.usp_Password_Encrypt @Password = N'$tempPassword', @PasswordEncrypted = @pw OUTPUT;
         INSERT INTO ParishAcutis.UserDetails (Email, PasswordEncrypted, FirstName, LastName, RoleId, IsActive, IsLocked) VALUES
         (N'e2e11-admin$suffix', @pw, N'Admin', N'A', 1, 1, 0), (N'e2e11-readonly$suffix', @pw, N'Read', N'Only', 4, 1, 0), (N'e2e11-noright$suffix', @pw, N'No', N'Right', 5, 1, 0);
         INSERT INTO ParishAcutis.ModuleRight (RoleId, FeatureId, AccessRight, CreatedBy)
         SELECT v.RoleId, v.FeatureId, 2, -99999 FROM (VALUES (4, 14), (4, 15)) AS v (RoleId, FeatureId)
         WHERE NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight AS m WHERE m.RoleId = v.RoleId AND m.FeatureId = v.FeatureId);" | Out-Null
    $role5Right = [int](SqlValue 'SELECT COUNT(*) FROM ParishAcutis.ModuleRight WHERE RoleId = 5 AND FeatureId = 14 AND AccessRight > 0')

    # The API, with both connection strings in the environment of the child process only.
    $login = "Server=$($env:SQLCMDSERVER);User Id=$($env:SQLCMDUSER);Password=$($env:SQLCMDPASSWORD);MultipleActiveResultSets=True;Encrypt=True;TrustServerCertificate=true;"
    $env:ConnectionStrings__ConnString = "$login;Database=$($env:SQLCMDDBNAME)"
    $env:ConnectionStrings__EdConnString = "$login;Database=$edDb"
    $env:ASPNETCORE_URLS = "http://localhost:$port"
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $root = Split-Path -Parent (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))))
    $csproj = Join-Path $root 'Source\Backend\src\Services\ParishAcutis\CatholicConnect.ParishAcutis.API\CatholicConnect.ParishAcutis.API.csproj'
    if ($env:E2E_API_DLL) {
        $api = Start-Process -FilePath 'dotnet' -ArgumentList @("`"$($env:E2E_API_DLL)`"") -WorkingDirectory (Split-Path -Parent $env:E2E_API_DLL) -PassThru -WindowStyle Hidden
    } else {
        $api = Start-Process -FilePath 'dotnet' -ArgumentList @('run', '--project', "`"$csproj`"", '--no-launch-profile', '--no-build') -PassThru -WindowStyle Hidden
    }
    foreach ($name in 'ConnectionStrings__ConnString', 'ConnectionStrings__EdConnString', 'ASPNETCORE_URLS', 'ASPNETCORE_ENVIRONMENT') { Remove-Item "Env:\$name" -ErrorAction SilentlyContinue }
    $up = $false
    for ($i = 0; $i -lt 90 -and -not $up; $i++) { Start-Sleep -Seconds 1; try { $up = (Test-NetConnection -ComputerName localhost -Port $port -WarningAction SilentlyContinue).TcpTestSucceeded } catch { } }
    if (-not $up) { throw "The ParishAcutis API did not start on port $port." }

    function SignIn([string]$Email) { return (Call 'POST' 'Authentication/SignIn' @{ email = $Email; password = $tempPassword }).Json.resultData.token }
    $tokAdmin = SignIn "e2e11-admin$suffix"
    $tokRO = SignIn "e2e11-readonly$suffix"
    $tokNo = SignIn "e2e11-noright$suffix"
    Check 'SETUP' 'The three temporary accounts sign in; role 5 has no right on feature 14' ([bool]$tokAdmin -and [bool]$tokRO -and [bool]$tokNo -and $role5Right -eq 0) "role5Right=$role5Right"

    $total = [int](EdValue 'SELECT COUNT(*) FROM dbo.Organizations')
    $maxId = [int](EdValue 'SELECT MAX(OrganizationId) FROM dbo.Organizations')
    $anyId = [int](EdValue 'SELECT MIN(OrganizationId) FROM dbo.Organizations')
    $anyName = EdValue "SELECT OrganizationName FROM dbo.Organizations WHERE OrganizationId = $anyId"
    $anyCity = EdValue "SELECT ISNULL(OrgCity, '') FROM dbo.Organizations WHERE OrganizationId = $anyId"
    $unknownId = $maxId + 1000

    $a1 = Call 'GET' 'Organization/GetOrganizations'
    Check 'API-1' 'Without a token the list answers 401' ($a1.Status -eq 401) "status=$($a1.Status)"

    $l1 = Call 'GET' 'Organization/GetOrganizations?pageNumber=1&pageSize=10' $null $tokAdmin
    $items = @($l1.Json.resultData.items)
    Check 'API-2' 'Read/Write: 200 "Data retrieved successfully.", one page of 10, TotalCount = every row of dbo.Organizations in optionccom_ed' ($l1.Status -eq 200 -and $l1.Json.statusMessage -eq 'Data retrieved successfully.' -and $items.Count -eq [Math]::Min(10, $total) -and [int]$l1.Json.resultData.totalCount -eq $total) "status=$($l1.Status) items=$($items.Count) total=$($l1.Json.resultData.totalCount)/$total"

    $l2 = Call 'GET' 'Organization/GetOrganizations?pageNumber=1&pageSize=3&sortBy=id&sortDescending=true' $null $tokAdmin
    Check 'API-3' 'Sort by Org ID descending: the first row is the highest id' ($l2.Status -eq 200 -and [int]@($l2.Json.resultData.items)[0].organizationId -eq $maxId) "first=$(@($l2.Json.resultData.items)[0].organizationId) expected=$maxId"

    $l3 = Call 'GET' "Organization/GetOrganizations?pageNumber=1&pageSize=5&search=$anyId" $null $tokAdmin
    Check 'API-4' 'Search by the Org ID finds that organisation' ($l3.Status -eq 200 -and @($l3.Json.resultData.items | Where-Object { [int]$_.organizationId -eq $anyId }).Count -eq 1) "total=$($l3.Json.resultData.totalCount)"

    $l4 = Call 'GET' 'Organization/GetOrganizations?pageNumber=1&pageSize=101' $null $tokAdmin
    $l5 = Call 'GET' 'Organization/GetOrganizations?pageNumber=1&pageSize=10&sortBy=name%3BDROP' $null $tokAdmin
    Check 'API-5' 'A page size above 100 and a sort value that is not a name answer 400 before the action' ($l4.Status -eq 400 -and $l5.Status -eq 400) "size=$($l4.Status) sort=$($l5.Status)"

    $g1 = Call 'GET' "Organization/GetOrganization?organizationId=$anyId" $null $tokAdmin
    Check 'API-6' 'GetOrganization: 200 with the row of optionccom_ed (id, name, city)' ($g1.Status -eq 200 -and [int]$g1.Json.resultData.organizationId -eq $anyId -and $g1.Json.resultData.organizationName -eq $anyName -and $g1.Json.resultData.city -eq $anyCity) "status=$($g1.Status)"

    $g2 = Call 'GET' "Organization/GetOrganization?organizationId=$unknownId" $null $tokAdmin
    $g3 = Call 'GET' 'Organization/GetOrganization?organizationId=0' $null $tokAdmin
    Check 'API-7' 'Unknown id: 404 "No record found."; id 0: 400' ($g2.Status -eq 404 -and $g2.Json.statusMessage -eq 'No record found.' -and $g3.Status -eq 400) "unknown=$($g2.Status) zero=$($g3.Status)"

    $r1 = Call 'GET' 'Organization/GetOrganizations' $null $tokRO
    $r2 = Call 'GET' "Organization/GetOrganization?organizationId=$anyId" $null $tokRO
    Check 'API-8' 'Read Only on feature 14 reads both' ($r1.Status -eq 200 -and $r2.Status -eq 200) "list=$($r1.Status) one=$($r2.Status)"

    $n1 = Call 'GET' 'Organization/GetOrganizations' $null $tokNo
    $n2 = Call 'GET' "Organization/GetOrganization?organizationId=$anyId" $null $tokNo
    Check 'API-9' 'A role without the right gets 403 on both' ($n1.Status -eq 403 -and $n2.Status -eq 403) "list=$($n1.Status) one=$($n2.Status)"

    # Step 3: form options, add, edit, access rights (one fictional organisation, removed at the end).
    $o1 = Call 'GET' 'Organization/GetOrganizationOptions' $null $tokAdmin
    $firstCountry = @($o1.Json.resultData.countries)[0].name
    Check 'W-1' 'Form options: 200 with the states (Alabama = AL) and the countries of optionccom_ed, United States first' ($o1.Status -eq 200 -and @($o1.Json.resultData.states | Where-Object { $_.code -eq 'AL' }).Count -eq 1 -and $firstCountry -eq 'United States') "status=$($o1.Status) first=$firstCountry"

    $orgEmail = 'e2e11-org-' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + $suffix
    $adminPassword = 'E2e#Org' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'a1'
    $today = (Get-Date).ToString('yyyy-MM-dd')
    $nextYear = (Get-Date).AddYears(1).ToString('yyyy-MM-dd')
    $form = @{ organizationName = 'E2E11 Organization'; address = '1 Test Street'; city = 'Testville'; state = 'AL'; zipCode = '12345'; country = 'United States'; phoneNumber = '5550000000'; fax = '5550000001'; isDmsAccess = $true; isEventAccess = $false; dmsStartDate = $today; dmsEndDate = $nextYear; email = $orgEmail; adminPassword = $adminPassword }
    $c1 = Call 'POST' 'Organization/SaveOrganization' $form $tokAdmin
    $newId = [int]$c1.Json.resultData.organizationId
    $row = EdValue "SELECT CONCAT(OrganizationName, '|', OrgState, '|', OrgCountry, '|', CAST(IsDMSAccess AS int), '|', CAST(ISNULL(IsEMSAccess, 0) AS int)) FROM dbo.Organizations WHERE OrganizationId = $newId AND SchoolEMail = '$orgEmail'"
    $account = EdValue "SELECT CONCAT(COUNT(*), '|', MAX(DMSRoleId), '|', MAX(CreatedBy), '|', MAX(CAST(dbo.fn_PasswordMatches(PasswordEncrypted, N'$adminPassword') AS int))) FROM dbo.UserDetails WHERE Email = '$orgEmail' AND OrgId = $newId"
    Check 'W-2' 'Add: 201 "Saved successfully." with the new id; the organisation is in optionccom_ed as sent' ($c1.Status -eq 201 -and $c1.Json.statusMessage -eq 'Saved successfully.' -and $newId -gt 0 -and $row -eq 'E2E11 Organization|AL|United States|1|0') "status=$($c1.Status) id=$newId row=$row"
    Check 'W-3' 'The first Admin: one account of the organisation, Donor role 2, CreatedBy -1 (the legacy EDV Super Admin, script 064), and the typed password matches as Donor sign-in checks it' ($account -eq '1|2|-1|1') "account=$account"

    $c2 = Call 'POST' 'Organization/SaveOrganization' $form $tokAdmin
    Check 'W-4' 'Add with the same e-mail: 409 with the Donor text' ($c2.Status -eq 409 -and $c2.Json.statusMessage -eq 'This Email Is Already Used By Another Organization.') "status=$($c2.Status) message=$($c2.Json.statusMessage)"

    $bad = $form.Clone(); $bad.organizationName = ''; $bad.email = 'e2e11-org-bad' + $suffix
    $c3 = Call 'POST' 'Organization/SaveOrganization' $bad $tokAdmin
    $badState = $form.Clone(); $badState.state = 'ZZ'; $badState.email = 'e2e11-org-zz' + $suffix
    $c4 = Call 'POST' 'Organization/SaveOrganization' $badState $tokAdmin
    Check 'W-5' 'An empty name answers 400 before the action; an unknown state answers 422 "Select A Valid State And Country."' ($c3.Status -eq 400 -and $c4.Status -eq 422 -and $c4.Json.statusMessage -eq 'Select A Valid State And Country.') "empty=$($c3.Status) state=$($c4.Status)"

    $c5 = Call 'POST' 'Organization/SaveOrganization' $form $tokRO
    Check 'W-6' 'Read Only on feature 14 cannot add (403)' ($c5.Status -eq 403) "status=$($c5.Status)"

    $edit = $form.Clone(); $edit.Remove('email'); $edit.Remove('adminPassword'); $edit.organizationId = $newId; $edit.organizationName = 'E2E11 Renamed'; $edit.city = 'Newtown'
    $u1 = Call 'PUT' 'Organization/UpdateOrganization' $edit $tokAdmin
    $renamed = EdValue "SELECT CONCAT(OrganizationName, '|', OrgCity, '|', SchoolEMail) FROM dbo.Organizations WHERE OrganizationId = $newId"
    $g4 = Call 'GET' "Organization/GetOrganization?organizationId=$newId" $null $tokAdmin
    Check 'W-7' 'Edit: 200 "Updated successfully."; the name and city change, the e-mail stays; GetOrganization reads them back' ($u1.Status -eq 200 -and $u1.Json.statusMessage -eq 'Updated successfully.' -and $renamed -eq "E2E11 Renamed|Newtown|$orgEmail" -and $g4.Json.resultData.organizationName -eq 'E2E11 Renamed') "status=$($u1.Status) row=$renamed"

    $edit2 = $edit.Clone(); $edit2.organizationId = $unknownId
    $u2 = Call 'PUT' 'Organization/UpdateOrganization' $edit2 $tokAdmin
    Check 'W-8' 'Edit of an unknown organisation: 404 "No record found."' ($u2.Status -eq 404 -and $u2.Json.statusMessage -eq 'No record found.') "status=$($u2.Status)"

    $a2 = Call 'GET' 'OrganizationAccessRight/GetOrganizationAccessRights?pageNumber=1&pageSize=5&search=E2E11%20Renamed' $null $tokAdmin
    Check 'W-9' 'Access-rights list: 200, the new organisation (licence not ended) is found by its name' ($a2.Status -eq 200 -and [int]$a2.Json.resultData.totalCount -eq 1 -and [int]@($a2.Json.resultData.items)[0].organizationId -eq $newId) "status=$($a2.Status) total=$($a2.Json.resultData.totalCount)"

    $s1 = Call 'PUT' 'OrganizationAccessRight/SaveOrganizationAccessRights' @{ items = @(@{ organizationId = $newId; isDmsAccess = $false; isEventAccess = $true }) } $tokAdmin
    $flags = EdValue "SELECT CONCAT(CAST(IsDMSAccess AS int), '|', CAST(IsEMSAccess AS int)) FROM dbo.Organizations WHERE OrganizationId = $newId"
    Check 'W-10' 'Access-rights save: 200 "Updated successfully." with RowsAffected 1; both flags are stored' ($s1.Status -eq 200 -and $s1.Json.statusMessage -eq 'Updated successfully.' -and [int]$s1.Json.resultData.rowsAffected -eq 1 -and $flags -eq '0|1') "status=$($s1.Status) flags=$flags"

    $s2 = Call 'PUT' 'OrganizationAccessRight/SaveOrganizationAccessRights' @{ items = @() } $tokAdmin
    Check 'W-11' 'Access-rights save without a row: 400 before the action' ($s2.Status -eq 400) "status=$($s2.Status)"

    $r3 = Call 'GET' 'OrganizationAccessRight/GetOrganizationAccessRights' $null $tokRO
    $r4 = Call 'PUT' 'OrganizationAccessRight/SaveOrganizationAccessRights' @{ items = @(@{ organizationId = $newId; isDmsAccess = $true; isEventAccess = $true }) } $tokRO
    $n3 = Call 'GET' 'OrganizationAccessRight/GetOrganizationAccessRights' $null $tokNo
    Check 'W-12' 'Feature 15: Read Only reads (200) but cannot save (403); a role without the right gets 403' ($r3.Status -eq 200 -and $r4.Status -eq 403 -and $n3.Status -eq 403) "ro-read=$($r3.Status) ro-save=$($r4.Status) none=$($n3.Status)"

    $text = $allRaw.ToString()
    Check 'SEC-1' 'No answer carries a password, an encrypted password or a logo file name' (-not ($text -match '(?i)"password|passwordEncrypted|"logo|fileName')) ''
    Check 'SEC-2' 'The typed Admin password appears in no answer' (-not $text.Contains($adminPassword)) ''
}
finally {
    if ($api) {
        # dotnet run starts the API as a child process: stop the one listening on the test port, then the launcher.
        Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue | ForEach-Object { Stop-Process -Id $_.OwningProcess -Force -ErrorAction SilentlyContinue }
        Stop-Process -Id $api.Id -Force -ErrorAction SilentlyContinue
    }
    Cleanup
    $left = [int](SqlValue "SELECT COUNT(*) FROM ParishAcutis.UserDetails WHERE Email LIKE N'e2e11-%$suffix'") + [int](SqlValue 'SELECT COUNT(*) FROM ParishAcutis.ModuleRight WHERE CreatedBy = -99999') +
            [int](EdValue "SELECT COUNT(*) FROM dbo.Organizations WHERE SchoolEMail LIKE 'e2e11-org-%@e2e.catholicconnect.local'") + [int](EdValue "SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE 'e2e11-org-%@e2e.catholicconnect.local'")
    Check 'CLEAN' 'Every temporary account, right, organisation and Admin account is removed (both databases)' ($left -eq 0) "left=$left"
}

$failed = @($results | Where-Object { -not $_.Ok }).Count
Write-Output ('{0} cases, {1} passed, {2} failed' -f $results.Count, ($results.Count - $failed), $failed)
exit $failed
