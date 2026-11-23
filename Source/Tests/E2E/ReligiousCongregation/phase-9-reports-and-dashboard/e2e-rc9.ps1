# End-to-end checks of phase RC9 (Reports and dashboard: the Diocese Congregation Report on feature 37, the two new Dashboard counts, the Congregation Report menu row, the
# Institute Report endpoints that stay, and the reports of the Congregation portal) against a RUNNING Diocese API and the development database. Read
# .claude/phases/ReligiousCongregation/phase-9-reports-and-dashboard/TEST.md for the case list.
#
# Prerequisites: the Diocese API is running (dotnet run --project Source/Backend/src/Services/Diocese/CatholicConnect.Diocese.API --launch-profile http, port 5083); scripts 460 to
# 478, 300 to 307, 330 to 336, 350 to 355 and 420 to 423 are applied. No account or password of the system is needed: the script creates two fictional dioceses, two staff accounts
# (one with Read Only on feature 37, one without), two fictional congregations (men with two provinces, women), their presences, houses, members, absences, assignments and a work,
# a Provincial and a Local Superior of the portal, and removes every row and account it made at the end, whatever the result. Passwords are random values made in the script.
# Secrets are never written in this file: the database comes from the environment of the shell that runs it.
#   $env:SQLCMDSERVER, $env:SQLCMDDBNAME, and for a SQL login $env:SQLCMDUSER, $env:SQLCMDPASSWORD
# Optional: $env:DIOCESE_API_BASE (default http://localhost:5083/api/v1)
# Result: one line per case (PASS / FAIL) and a count; the exit code is the number of failures.
# RC10 (2026-11-23): the portal calls go to the Congregation API (its own service, http://localhost:5087, gateway /congregation; controllers renamed: CongregationAuthentication ->
# Authentication, Portal{X} -> {X}); the staff calls stay on the Diocese API. Optional: $env:CONGREGATION_API_BASE (default http://localhost:5087/api/v1).

$ErrorActionPreference = 'Stop'
$diocese = if ($env:DIOCESE_API_BASE) { $env:DIOCESE_API_BASE } else { 'http://localhost:5083/api/v1' }
$congregation = if ($env:CONGREGATION_API_BASE) { $env:CONGREGATION_API_BASE } else { 'http://localhost:5087/api/v1' }
$results = New-Object System.Collections.Generic.List[object]

function D([string]$Method, [string]$Path, $Body = $null, [string]$Token = $null) {
    $headers = @{}
    if ($Token) { $headers['Authorization'] = "Bearer $Token" }
    $args2 = @{ Uri = "$diocese/$Path"; Method = $Method; Headers = $headers; UseBasicParsing = $true; ContentType = 'application/json' }
    if ($null -ne $Body) { $args2['Body'] = ($Body | ConvertTo-Json -Compress) }
    try {
        $r = Invoke-WebRequest @args2
        $json = $null
        try { $json = $r.Content | ConvertFrom-Json } catch { }
        return @{ Status = [int]$r.StatusCode; Raw = $r.Content; Json = $json }
    }
    catch {
        $resp = $_.Exception.Response
        if ($null -eq $resp) { throw }
        $raw = ''
        try { $reader = New-Object System.IO.StreamReader($resp.GetResponseStream()); $raw = $reader.ReadToEnd() } catch { }
        $json = $null
        try { $json = $raw | ConvertFrom-Json } catch { }
        return @{ Status = [int]$resp.StatusCode; Raw = $raw; Json = $json }
    }
}

function P([string]$Method, [string]$Path, $Body = $null, [string]$Token = $null) {
    $headers = @{}
    if ($Token) { $headers['Authorization'] = "Bearer $Token" }
    $args2 = @{ Uri = "$congregation/$Path"; Method = $Method; Headers = $headers; UseBasicParsing = $true; ContentType = 'application/json' }
    if ($null -ne $Body) { $args2['Body'] = ($Body | ConvertTo-Json -Compress) }
    try {
        $r = Invoke-WebRequest @args2
        $json = $null
        try { $json = $r.Content | ConvertFrom-Json } catch { }
        return @{ Status = [int]$r.StatusCode; Raw = $r.Content; Json = $json }
    }
    catch {
        $resp = $_.Exception.Response
        if ($null -eq $resp) { throw }
        $raw = ''
        try { $reader = New-Object System.IO.StreamReader($resp.GetResponseStream()); $raw = $reader.ReadToEnd() } catch { }
        $json = $null
        try { $json = $raw | ConvertFrom-Json } catch { }
        return @{ Status = [int]$resp.StatusCode; Raw = $raw; Json = $json }
    }
}

function Check([string]$Id, [string]$Case, [bool]$Ok, [string]$Detail = '') {
    $results.Add([pscustomobject]@{ Id = $Id; Case = $Case; Ok = $Ok; Detail = $Detail })
    $mark = if ($Ok) { 'PASS' } else { 'FAIL' }
    Write-Output ('{0}  {1}  {2}  {3}' -f $mark, $Id, $Case, $Detail)
}

function Sql([string]$Query) {
    & sqlcmd -C -I -b -h -1 -W -Q "SET NOCOUNT ON; $Query"
}

function Total($Response) { if ($Response.Json -and $Response.Json.resultData) { return [int]$Response.Json.resultData.totalCount } return -1 }

$suffix = '@e2e-rc9.catholicconnect.local'
$tag = 'ZZ E2E RC9'
$password = 'E2e#Rc9' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'a1'
$cleanup = "DELETE cu FROM dbo.CongregationUser cu INNER JOIN dbo.UserDetails u ON u.Id = cu.UserId WHERE u.Email LIKE N'%$suffix';
            DELETE a FROM dbo.CongregationAbsence a INNER JOIN dbo.CongregationMember m ON m.Id = a.MemberId INNER JOIN dbo.CongregationPresence p ON p.Id = m.PresenceId INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE a FROM dbo.CongregationAssignment a INNER JOIN dbo.CongregationMember m ON m.Id = a.MemberId INNER JOIN dbo.CongregationPresence p ON p.Id = m.PresenceId INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE m FROM dbo.CongregationMember m INNER JOIN dbo.CongregationPresence p ON p.Id = m.PresenceId INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE w FROM dbo.CongregationWork w INNER JOIN dbo.CongregationPresence p ON p.Id = w.PresenceId INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE h FROM dbo.CongregationHouse h INNER JOIN dbo.CongregationPresence p ON p.Id = h.PresenceId INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE p FROM dbo.CongregationPresence p INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE v FROM dbo.CongregationProvince v INNER JOIN dbo.Congregation c ON c.Id = v.CongregationId WHERE c.Name LIKE N'$tag%';
            DELETE FROM dbo.Congregation WHERE Name LIKE N'$tag%';
            DELETE FROM dbo.ReligiousPerson WHERE Email LIKE N'%$suffix';
            DELETE FROM dbo.UserDetails WHERE Email LIKE N'%$suffix';
            DELETE mr FROM Diocese.ModuleRight mr INNER JOIN dbo.Diocese d ON d.Id = mr.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE FROM dbo.Diocese WHERE Name LIKE N'$tag%';"

try {
    Sql $cleanup | Out-Null
    Sql "DECLARE @country int = (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 ORDER BY Id), @desig int = (SELECT TOP (1) Id FROM dbo.Designation ORDER BY Id);
         DECLARE @abroad int = (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 AND Id <> @country ORDER BY Id);
         DECLARE @purpose int = (SELECT TOP (1) Id FROM dbo.AbsencePurpose ORDER BY Id), @t date = CAST(GETDATE() AS date);
         INSERT INTO dbo.Diocese (Name, CountryId) VALUES (N'$tag A', @country), (N'$tag B', @country);
         DECLARE @a int = (SELECT Id FROM dbo.Diocese WHERE Name = N'$tag A'), @b int = (SELECT Id FROM dbo.Diocese WHERE Name = N'$tag B');
         DECLARE @pw varbinary(512);
         EXEC dbo.usp_Password_Encrypt @Password = N'$password', @PasswordEncrypted = @pw OUTPUT;
         INSERT INTO dbo.UserDetails (Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, DioceseId, HasDiocesePortalAccess) VALUES (N'staff$suffix', @pw, N'Staff', N'Rc9', 1, @a, 1), (N'noright$suffix', @pw, N'Noright', N'Rc9', 7, @a, 1);
         INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight) VALUES (@a, 1, 37, 2), (@a, 1, 1, 1);
         INSERT INTO dbo.Congregation (CongregationType, Name, Abbreviation, CanonicalRight, InstituteForm, IsActive, CreatedBy) VALUES (1, N'$tag Men', N'ZR9M', 1, 1, 1, 1), (2, N'$tag Women', N'ZR9W', 1, 1, 1, 1);
         DECLARE @c int = (SELECT Id FROM dbo.Congregation WHERE Name = N'$tag Men'), @x int = (SELECT Id FROM dbo.Congregation WHERE Name = N'$tag Women');
         INSERT INTO dbo.CongregationProvince (CongregationId, Name) VALUES (@c, N'Zz Province East'), (@c, N'Zz Province West');
         DECLARE @east int = (SELECT Id FROM dbo.CongregationProvince WHERE CongregationId = @c AND Name = N'Zz Province East'), @west int = (SELECT Id FROM dbo.CongregationProvince WHERE CongregationId = @c AND Name = N'Zz Province West');
         INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, ProvinceId, Status, CreatedBy) VALUES (@a, @c, @east, 1, 1), (@b, @c, @west, 1, 1), (@a, @x, NULL, 1, 1);
         DECLARE @pa int = (SELECT Id FROM dbo.CongregationPresence WHERE DioceseId = @a AND CongregationId = @c), @pb int = (SELECT Id FROM dbo.CongregationPresence WHERE DioceseId = @b AND CongregationId = @c), @px int = (SELECT Id FROM dbo.CongregationPresence WHERE CongregationId = @x);
         INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId, City, CreatedBy) VALUES (@pa, N'Zz House East', 2, N'East Town', 1), (@pa, N'Zz House East Two', 2, N'East Town', 1), (@pb, N'Zz House West', 2, N'West Town', 1), (@px, N'Zz House Women', 1, N'Women Town', 1);
         DECLARE @h1 int = (SELECT Id FROM dbo.CongregationHouse WHERE PresenceId = @pa AND Name = N'Zz House East'), @h2 int = (SELECT Id FROM dbo.CongregationHouse WHERE PresenceId = @pa AND Name = N'Zz House East Two');
         INSERT INTO dbo.CongregationWork (PresenceId, WorkTypeId, Name, City) VALUES (@pa, 1, N'Zz School East', N'East Town');
         INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId) VALUES
         (8, @a, N'Zzone', N'Zzrc9e One', '1980-01-01', @desig, N'0000000000', N'one$suffix', N'Line', N'Town', N'00001', @country),
         (8, @a, N'Zztwo', N'Zzrc9e Two', '1981-01-01', @desig, N'0000000000', N'two$suffix', N'Line', N'Town', N'00001', @country),
         (8, @b, N'Zzthree', N'Zzrc9e Three', '1982-01-01', @desig, N'0000000000', N'three$suffix', N'Line', N'Town', N'00001', @country),
         (9, @a, N'Zzfour', N'Zzrc9e Four', '1983-01-01', @desig, N'0000000000', N'four$suffix', N'Line', N'Town', N'00001', @country);
         INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, PerpetualProfessionDate)
         SELECT CASE r.Email WHEN N'three$suffix' THEN @pb WHEN N'four$suffix' THEN @px ELSE @pa END, r.Id, '2005-01-01' FROM dbo.ReligiousPerson r WHERE r.Email LIKE N'%$suffix';
         DECLARE @m1 int = (SELECT m.Id FROM dbo.CongregationMember m INNER JOIN dbo.ReligiousPerson r ON r.Id = m.ReligiousPersonId WHERE r.Email = N'one$suffix'),
                 @m2 int = (SELECT m.Id FROM dbo.CongregationMember m INNER JOIN dbo.ReligiousPerson r ON r.Id = m.ReligiousPersonId WHERE r.Email = N'two$suffix'),
                 @m3 int = (SELECT m.Id FROM dbo.CongregationMember m INNER JOIN dbo.ReligiousPerson r ON r.Id = m.ReligiousPersonId WHERE r.Email = N'three$suffix'),
                 @m4 int = (SELECT m.Id FROM dbo.CongregationMember m INNER JOIN dbo.ReligiousPerson r ON r.Id = m.ReligiousPersonId WHERE r.Email = N'four$suffix');
         INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, HouseId, RoleId, StartDate) VALUES (@m1, 1, @h1, 1, '2020-01-01'), (@m2, 1, @h2, 7, '2020-01-01');
         INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, PlaceName, RoleId, StartDate, IsTemporary, ExpectedEndDate) VALUES (@m1, 5, N'Zz Hospital', 10, '2024-01-01', 1, DATEADD(DAY, 10, @t)), (@m3, 5, N'Zz Clinic', 10, '2024-01-01', 1, DATEADD(DAY, -3, @t));
         INSERT INTO dbo.CongregationAbsence (MemberId, AbsencePurposeId, CountryId, City, StartDate) VALUES (@m1, @purpose, @abroad, N'Rome', DATEADD(DAY, -2, @t)), (@m4, @purpose, @country, N'Home', DATEADD(DAY, -1, @t));
         INSERT INTO dbo.CongregationAbsence (MemberId, AbsencePurposeId, CountryId, City, StartDate, ExpectedReturnDate) VALUES (@m2, @purpose, @country, N'Retreat', DATEADD(DAY, -20, @t), DATEADD(DAY, -4, @t));
         INSERT INTO dbo.UserDetails (Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasCongregationPortalAccess) VALUES (N'provincial$suffix', @pw, N'Zzprov', N'Rc9', 8, 1), (N'west$suffix', @pw, N'Zzwest', N'Rc9', 8, 1), (N'local$suffix', @pw, N'Zzlocal', N'Rc9', 8, 1);
         INSERT INTO dbo.CongregationUser (UserId, CongregationId, ProvinceId, HouseId, PortalRole) SELECT Id, @c, @east, NULL, 1 FROM dbo.UserDetails WHERE Email = N'provincial$suffix';
         INSERT INTO dbo.CongregationUser (UserId, CongregationId, ProvinceId, HouseId, PortalRole) SELECT Id, @c, @west, NULL, 1 FROM dbo.UserDetails WHERE Email = N'west$suffix';
         INSERT INTO dbo.CongregationUser (UserId, CongregationId, ProvinceId, HouseId, PortalRole) SELECT Id, @c, @east, @h1, 2 FROM dbo.UserDetails WHERE Email = N'local$suffix';" | Out-Null

    $staffSignIn = D 'POST' 'Authentication/SignIn' @{ email = "staff$suffix"; password = $password }
    $staff = $staffSignIn.Json.resultData.token
    $noRight = (D 'POST' 'Authentication/SignIn' @{ email = "noright$suffix"; password = $password }).Json.resultData.token
    $provincial = (P 'POST' 'Authentication/SignIn' @{ email = "provincial$suffix"; password = $password }).Json.resultData.token
    $westToken = (P 'POST' 'Authentication/SignIn' @{ email = "west$suffix"; password = $password }).Json.resultData.token
    $local = (P 'POST' 'Authentication/SignIn' @{ email = "local$suffix"; password = $password }).Json.resultData.token
    Check 'T0' 'Setup: staff, no-right staff, two Provincials and a Local Superior signed in' ([bool]$staff -and [bool]$noRight -and [bool]$provincial -and [bool]$westToken -and [bool]$local) "staff sign-in $($staffSignIn.Status) $($staffSignIn.Json.statusMessage)"

    # ----- Diocese Congregation Report (feature 37)
    $r = D 'GET' 'CongregationReport/GetSummary?pageNumber=1&pageSize=10&sortBy=congregation' $null $staff
    $men = @($r.Json.resultData.items | Where-Object { $_.congregationName -eq "$tag Men" })[0]
    Check 'T1' 'GetSummary: the two congregations of diocese A, message from the API' ($r.Status -eq 200 -and (Total $r) -eq 2 -and $r.Json.statusMessage -eq 'Data Retrieved Successfully.') "status $($r.Status) total $(Total $r)"
    Check 'T2' 'GetSummary: men row counts (houses 2, members 2, away 2, overdue 1, works 1)' ($men.houseCount -eq 2 -and $men.memberCount -eq 2 -and $men.awayNowCount -eq 2 -and $men.overdueCount -eq 1 -and $men.workCount -eq 1) "$($men.houseCount)/$($men.memberCount)/$($men.awayNowCount)/$($men.overdueCount)/$($men.workCount)"
    $r = D 'GET' 'CongregationReport/GetSummary?congregationType=2' $null $staff
    Check 'T3' 'GetSummary: type Women gives one row' ((Total $r) -eq 1) "total $(Total $r)"
    $r = D 'GET' 'CongregationReport/GetAwayMembers' $null $staff
    Check 'T4' 'GetAwayMembers: away now in diocese A (one, two, four; diocese B not listed)' ((Total $r) -eq 3) "total $(Total $r)"
    $r = D 'GET' 'CongregationReport/GetAwayMembers?status=2' $null $staff
    Check 'T5' 'GetAwayMembers: overdue only, 4 days overdue' ((Total $r) -eq 1 -and $r.Json.resultData.items[0].daysOverdue -eq 4) "total $(Total $r)"
    $r = D 'GET' 'CongregationReport/GetAwayMembers?isAbroad=true' $null $staff
    Check 'T6' 'GetAwayMembers: abroad only (Rome)' ((Total $r) -eq 1 -and $r.Json.resultData.items[0].isAbroad -eq $true) "total $(Total $r)"
    $r = D 'GET' 'CongregationReport/GetAssignmentsEnding' $null $staff
    Check 'T7' 'GetAssignmentsEnding: 30 days in diocese A (10 days left; the overdue one of diocese B not listed)' ((Total $r) -eq 1 -and $r.Json.resultData.items[0].daysLeft -eq 10) "total $(Total $r)"
    $r = D 'GET' 'CongregationReport/GetHouses?sortBy=name' $null $staff
    Check 'T8' 'GetHouses: three houses of diocese A' ((Total $r) -eq 3) "total $(Total $r)"
    $r = D 'GET' 'CongregationReport/GetWorks' $null $staff
    Check 'T9' 'GetWorks: one work' ((Total $r) -eq 1) "total $(Total $r)"
    $r = D 'GET' 'CongregationReport/GetAssignmentsEnding?days=0' $null $staff
    $r2 = D 'GET' 'CongregationReport/GetSummary?congregationType=3' $null $staff
    Check 'T10' 'Validation: days 0 and type 3 answer 400' ($r.Status -eq 400 -and $r2.Status -eq 400 -and $r.Raw -like '*Days Must Be Between 1 And 365.*') "$($r.Status) / $($r2.Status)"
    $r = D 'GET' 'CongregationReport/GetSummary' $null $noRight
    Check 'T11' 'A role without feature 37 is refused (403)' ($r.Status -eq 403) "status $($r.Status)"
    $r = D 'GET' 'CongregationReport/GetSummary'
    $r2 = D 'GET' 'CongregationReport/GetSummary' $null $provincial
    Check 'T12' 'No token and a Congregation token are refused on the staff report (401)' ($r.Status -eq 401 -and $r2.Status -eq 401) "$($r.Status) / $($r2.Status)"
    $r = D 'GET' 'Report/GetInstituteReport' $null $staff
    Check 'T13' 'The old Institute Report endpoint still answers on feature 37' ($r.Status -eq 200) "status $($r.Status)"
    $r = D 'GET' 'Dashboard/GetDashboard' $null $staff
    Check 'T14' 'Dashboard: congregations 2, religious away now 3' ($r.Status -eq 200 -and $r.Json.resultData.counts.congregations -eq 2 -and $r.Json.resultData.counts.religiousAwayNow -eq 3) "$($r.Json.resultData.counts.congregations)/$($r.Json.resultData.counts.religiousAwayNow)"
    $menu = Sql "SELECT CONCAT(Title, '|', RoutePath) FROM Diocese.ModuleFeature WHERE Id = 37;" | Select-Object -First 1
    Check 'T15' 'Menu 37 is the Congregation Report at /reports/congregations' ("$menu".Trim() -eq 'Congregation Report|/reports/congregations') "$menu"

    # ----- Portal reports (Congregation scheme, token scope)
    $r = P 'GET' 'Report/GetSummary' $null $provincial
    Check 'P1' 'Portal GetSummary, Provincial of East: diocese A only' ($r.Status -eq 200 -and (Total $r) -eq 1 -and $r.Json.resultData.items[0].dioceseName -eq "$tag A") "total $(Total $r)"
    $r = P 'GET' 'Report/GetAwayMembers' $null $provincial
    Check 'P2' 'Portal GetAwayMembers, Provincial of East: one and two (not the women)' ((Total $r) -eq 2) "total $(Total $r)"
    $r = P 'GET' 'Report/GetAssignmentsEnding' $null $westToken
    Check 'P3' 'Portal GetAssignmentsEnding, Provincial of West: the overdue one of diocese B' ((Total $r) -eq 1 -and $r.Json.resultData.items[0].assignmentStatus -eq 3) "total $(Total $r)"
    $r = P 'GET' 'Report/GetAwayMembers' $null $westToken
    Check 'P4' 'Portal GetAwayMembers, Provincial of West: none' ((Total $r) -eq 0) "total $(Total $r)"
    $r = P 'GET' 'Report/GetAwayMembers' $null $local
    $r2 = P 'GET' 'Report/GetSummary' $null $local
    Check 'P5' 'Portal, Local Superior of House East: one away, one house, one resident' ((Total $r) -eq 1 -and $r2.Json.resultData.items[0].houseCount -eq 1 -and $r2.Json.resultData.items[0].memberCount -eq 1) "away $(Total $r)"
    $r = P 'GET' 'Report/GetSummary?congregationType=1' $null $provincial
    Check 'P6' 'Portal refuses a congregation type (400)' ($r.Status -eq 400) "status $($r.Status)"
    $r = P 'GET' 'Report/GetSummary' $null $staff
    $r2 = P 'GET' 'Report/GetSummary'
    Check 'P7' 'A staff token and no token are refused on the portal report (401)' ($r.Status -eq 401 -and $r2.Status -eq 401) "$($r.Status) / $($r2.Status)"
    Sql "UPDATE cu SET IsActive = 0 FROM dbo.CongregationUser cu INNER JOIN dbo.UserDetails u ON u.Id = cu.UserId WHERE u.Email = N'provincial$suffix';" | Out-Null
    $r = P 'GET' 'Report/GetSummary' $null $provincial
    Check 'P8' 'A deactivated account is refused at once (401, fresh account check)' ($r.Status -eq 401) "status $($r.Status)"
}
finally {
    Sql $cleanup | Out-Null
    $left = Sql "SELECT CONCAT((SELECT COUNT(1) FROM dbo.UserDetails WHERE Email LIKE N'%$suffix'), '|', (SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'$tag%'), '|', (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'$tag%'));" | Select-Object -First 1
    Write-Output "Rows left (accounts|congregations|dioceses): $left"
}

$failed = @($results | Where-Object { -not $_.Ok }).Count
Write-Output ''
Write-Output ('{0} cases, {1} passed, {2} failed' -f $results.Count, ($results.Count - $failed), $failed)
exit $failed
