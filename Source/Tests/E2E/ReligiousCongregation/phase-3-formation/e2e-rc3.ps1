# End-to-end checks of phase RC3 (Religious Men / Women Congregations: the formation stages 15 to 17, the Formation tab of Congregation Details and of Member Details)
# against a RUNNING Diocese API and the development database. Read .claude/phases/ReligiousCongregation/phase-3-formation/TEST.md for the case list.
#
# Prerequisites: the Diocese API is running (dotnet run --project Source/Backend/src/Services/Diocese/CatholicConnect.Diocese.API --launch-profile http); scripts 142 to
# 160, 300 and 301 are applied. No account or password of the system is needed: the script creates two fictional dioceses, one temporary diocese administrator (role 1) in
# each (a random password made in the script, stored through dbo.usp_Password_Encrypt), their rights (diocese A: Read/Write on 71, 72, 15 Religious Men, 16 Religious Women,
# 43 Seminarians; diocese B: Read Only on 71, none on 72), fictional religious persons in A (a brother in temporary vows, a seminarian, an ordained priest, a perpetually
# professed brother, a sister) with formation rows, a fictional pastor with formation rows, a master of each type, their presences in A and the memberships, and removes
# every row it made at the end, whatever the result.
# Secrets are never written in this file: the database comes from the environment of the shell that runs it.
#   $env:SQLCMDSERVER, $env:SQLCMDDBNAME, and for a SQL login $env:SQLCMDUSER, $env:SQLCMDPASSWORD
# Optional: $env:DIOCESE_API_BASE (default http://localhost:5083/api/v1)
# Result: one line per case (PASS / FAIL) and a count; the exit code is the number of failures.

$ErrorActionPreference = 'Stop'
$base = if ($env:DIOCESE_API_BASE) { $env:DIOCESE_API_BASE } else { 'http://localhost:5083/api/v1' }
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
        return @{ Status = [int]$r.StatusCode; Raw = $r.Content; Json = $json }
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

function Check([string]$Id, [string]$Case, [bool]$Ok, [string]$Detail = '') {
    $results.Add([pscustomobject]@{ Id = $Id; Case = $Case; Ok = $Ok; Detail = $Detail })
    $mark = if ($Ok) { 'PASS' } else { 'FAIL' }
    Write-Output ('{0}  {1}  {2}  {3}' -f $mark, $Id, $Case, $Detail)
}

function Sql([string]$Query) {
    & sqlcmd -C -I -b -h -1 -W -Q "SET NOCOUNT ON; $Query"
}

$suffix = '@e2e-rc3.catholicconnect.local'
$tag = 'ZZ E2E RC3'
$password = 'E2e#Rc3' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'a1'
$cleanup = "DELETE m FROM dbo.CongregationMember m INNER JOIN dbo.CongregationPresence p ON p.Id = m.PresenceId INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE p FROM dbo.CongregationPresence p INNER JOIN dbo.Diocese d ON d.Id = p.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE FROM dbo.Congregation WHERE Name LIKE N'$tag%';
            DELETE f FROM dbo.ReligiousPersonFormation f INNER JOIN dbo.ReligiousPerson r ON r.Id = f.PersonId WHERE r.Email LIKE N'%$suffix';
            DELETE s FROM dbo.ReligiousPersonSacrament s INNER JOIN dbo.ReligiousPerson r ON r.Id = s.PersonId WHERE r.Email LIKE N'%$suffix';
            DELETE FROM dbo.ReligiousPerson WHERE Email LIKE N'%$suffix';
            DELETE f FROM Diocese.PersonFormation f INNER JOIN dbo.UserDetails u ON u.Id = f.UserId WHERE u.Email LIKE N'%$suffix';
            DELETE pe FROM Diocese.Person pe INNER JOIN dbo.UserDetails u ON u.Id = pe.UserId WHERE u.Email LIKE N'%$suffix';
            DELETE FROM dbo.UserDetails WHERE Email LIKE N'%$suffix';
            DELETE mr FROM Diocese.ModuleRight mr INNER JOIN dbo.Diocese d ON d.Id = mr.DioceseId WHERE d.Name LIKE N'$tag%';
            DELETE FROM dbo.Diocese WHERE Name LIKE N'$tag%';"

try {
    Sql $cleanup | Out-Null
    Sql "INSERT INTO dbo.Diocese (Name) VALUES (N'$tag A'), (N'$tag B');
         DECLARE @a int = (SELECT Id FROM dbo.Diocese WHERE Name = N'$tag A'), @b int = (SELECT Id FROM dbo.Diocese WHERE Name = N'$tag B');
         DECLARE @country int = (SELECT TOP (1) Id FROM dbo.Country ORDER BY Id), @desig int = (SELECT TOP (1) Id FROM dbo.Designation ORDER BY Id);
         DECLARE @pw varbinary(512);
         EXEC dbo.usp_Password_Encrypt @Password = N'$password', @PasswordEncrypted = @pw OUTPUT;
         INSERT INTO dbo.UserDetails (Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, DioceseId, HasDiocesePortalAccess) VALUES
         (N'admina$suffix', @pw, N'Admin', N'A', 1, @a, 1), (N'adminb$suffix', @pw, N'Admin', N'B', 1, @b, 1), (N'pastor$suffix', @pw, N'Zzpeter', N'Zzrc3e Pastor', 6, @a, 0);
         INSERT INTO Diocese.Person (UserId, DioceseId) SELECT Id, @a FROM dbo.UserDetails WHERE Email = N'pastor$suffix';
         INSERT INTO Diocese.PersonFormation (UserId, FormationStageId, Institution, DateFrom, DateTo, Head) SELECT Id, 4, N'Major Seminary', '1990-06-01', '1994-04-30', N'Rector' FROM dbo.UserDetails WHERE Email = N'pastor$suffix';
         INSERT INTO Diocese.PersonFormation (UserId, FormationStageId, Institution, DateFrom, DateTo, Head) SELECT Id, 17, N'Cathedral', '1994-05-01', '1995-05-01', N'Bishop' FROM dbo.UserDetails WHERE Email = N'pastor$suffix';
         INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight) VALUES (@a, 1, 71, 1), (@a, 1, 72, 1), (@a, 1, 15, 1), (@a, 1, 16, 1), (@a, 1, 43, 1), (@b, 1, 71, 2);
         INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId) VALUES
         (8, @a, N'Zzadam', N'Zzrc3e A Brother', '1995-01-01', @desig, N'0000000000', N'brother$suffix', N'Line', N'Town', N'00001', @country),
         (35, @a, N'Zzbasil', N'Zzrc3e B Seminarian', '2000-01-01', @desig, N'0000000000', N'sem$suffix', N'Line', N'Town', N'00001', @country),
         (8, @a, N'Zzgreg', N'Zzrc3e C Priest', '1975-01-01', @desig, N'0000000000', N'priest$suffix', N'Line', N'Town', N'00001', @country),
         (8, @a, N'Zzeli', N'Zzrc3e D Professed', '1980-01-01', @desig, N'0000000000', N'professed$suffix', N'Line', N'Town', N'00001', @country),
         (9, @a, N'Zzirene', N'Zzrc3e E Sister', '1999-01-01', @desig, N'0000000000', N'sister$suffix', N'Line', N'Town', N'00001', @country);
         INSERT INTO dbo.ReligiousPersonSacrament (PersonId, OrdinationDate) SELECT Id, '2005-06-01' FROM dbo.ReligiousPerson WHERE Email = N'priest$suffix';
         INSERT INTO dbo.ReligiousPersonFormation (PersonId, FormationStageId, Institution, HeadOfInstitution, DateFrom, DateTo, SortOrder)
         SELECT r.Id, v.StageId, N'Institution', N'Head', v.DateFrom, v.DateTo, v.SortOrder
         FROM dbo.ReligiousPerson r INNER JOIN (VALUES (N'brother', 7, '2016-08-01', '2017-08-01', 2), (N'brother', 5, '2015-08-01', '2016-07-31', 1), (N'brother', 15, '2017-08-15', '2024-08-15', 3),
                                                       (N'sem', 2, '2019-06-01', '2022-04-30', 1), (N'sem', 17, '2024-02-01', '2024-06-01', 2),
                                                       (N'professed', 16, '2012-01-01', '2012-01-01', 1), (N'sister', 12, '2021-02-01', '2025-02-01', 1)) AS v (Who, StageId, DateFrom, DateTo, SortOrder)
              ON r.Email = v.Who + N'$suffix';
         INSERT INTO dbo.Congregation (CongregationType, Name, Abbreviation, CanonicalRight, InstituteForm, IsActive, CreatedBy) VALUES
         (1, N'$tag Men One', N'ZR3M', 1, 1, 1, 1), (2, N'$tag Women One', N'ZR3W', 1, 1, 1, 1);
         INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, Status, CreatedBy) SELECT @a, Id, 1, 1 FROM dbo.Congregation WHERE Name LIKE N'$tag%';
         DECLARE @pm int = (SELECT p.Id FROM dbo.CongregationPresence p INNER JOIN dbo.Congregation c ON c.Id = p.CongregationId WHERE c.Abbreviation = N'ZR3M' AND c.Name LIKE N'$tag%');
         DECLARE @pwo int = (SELECT p.Id FROM dbo.CongregationPresence p INNER JOIN dbo.Congregation c ON c.Id = p.CongregationId WHERE c.Abbreviation = N'ZR3W' AND c.Name LIKE N'$tag%');
         INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, EntryDate, FirstProfessionDate, PerpetualProfessionDate, MemberStatus, CreatedBy)
         SELECT CASE WHEN r.RoleId = 9 THEN @pwo ELSE @pm END, r.Id, '2015-08-01', CASE WHEN r.Email LIKE N'professed%' OR r.Email LIKE N'brother%' THEN '2017-08-15' END,
                CASE WHEN r.Email LIKE N'professed%' THEN '2020-01-01' END, 1, 1
         FROM dbo.ReligiousPerson r WHERE r.Email LIKE N'%$suffix';
         INSERT INTO dbo.CongregationMember (PresenceId, UserId, MemberStatus, CreatedBy) SELECT @pm, Id, 2, 1 FROM dbo.UserDetails WHERE Email = N'pastor$suffix';" | Out-Null
    $ids = @{}
    foreach ($line in (Sql "SELECT CONCAT(N'p:', c.Abbreviation, N'=', p.Id) FROM dbo.CongregationPresence p INNER JOIN dbo.Congregation c ON c.Id = p.CongregationId WHERE c.Name LIKE N'$tag%'
                           UNION ALL SELECT CONCAT(N'm:', LEFT(r.Email, CHARINDEX(N'@', r.Email) - 1), N'=', m.Id) FROM dbo.CongregationMember m INNER JOIN dbo.ReligiousPerson r ON r.Id = m.ReligiousPersonId WHERE r.Email LIKE N'%$suffix'
                           UNION ALL SELECT CONCAT(N'm:pastor=', m.Id) FROM dbo.CongregationMember m INNER JOIN dbo.UserDetails u ON u.Id = m.UserId WHERE u.Email = N'pastor$suffix';")) {
        if ($line -match '^(.+)=(\d+)$') { $ids[$Matches[1]] = [int]$Matches[2] }
    }
    $pm = $ids['p:ZR3M']; $pw = $ids['p:ZR3W']

    $tokenA = (Call 'POST' 'Authentication/SignIn' @{ email = "admina$suffix"; password = $password }).Json.resultData.token
    $tokenB = (Call 'POST' 'Authentication/SignIn' @{ email = "adminb$suffix"; password = $password }).Json.resultData.token
    Check 'T0' 'The two temporary diocese administrators sign in' ([bool]$tokenA -and [bool]$tokenB) ''

    # --- T1 stage options of the Formation tab ---
    $menStages = Call 'GET' 'MenCongregationFormation/GetFormationStageOptions' $null $tokenA
    $menIds = @($menStages.Json.resultData | ForEach-Object { [int]$_.id })
    Check 'T1a' 'Men stages: 10 stages with 15, 16, 17 and no women stage' ($menStages.Status -eq 200 -and $menIds.Count -eq 10 -and ($menIds -contains 15) -and ($menIds -contains 16) -and ($menIds -contains 17) -and -not ($menIds | Where-Object { $_ -ge 8 -and $_ -le 14 })) "ids=$($menIds -join ',')"
    $womenStages = Call 'GET' 'WomenCongregationFormation/GetFormationStageOptions' $null $tokenA
    $womenIds = (@($womenStages.Json.resultData | ForEach-Object { [int]$_.id })) -join ','
    Check 'T1b' 'Women stages: 8 to 14 only' ($womenStages.Status -eq 200 -and $womenIds -eq '8,9,10,11,12,13,14') "ids=$womenIds"

    # --- T2 the person forms offer the new stages for their type ---
    $menForm = Call 'GET' 'ReligiousMen/GetPersonOptions' $null $tokenA
    $semForm = Call 'GET' 'Seminarians/GetPersonOptions' $null $tokenA
    $womenForm = Call 'GET' 'ReligiousWomen/GetPersonOptions' $null $tokenA
    $menFormIds = @($menForm.Json.resultData.formationStages | ForEach-Object { [int]$_.id })
    $semFormIds = @($semForm.Json.resultData.formationStages | ForEach-Object { [int]$_.id })
    $womenFormIds = @($womenForm.Json.resultData.formationStages | ForEach-Object { [int]$_.id })
    Check 'T2a' 'Religious Men and Seminarians forms offer 15, 16, 17; Religious Women does not' (($menFormIds -contains 17) -and ($menFormIds -contains 15) -and ($semFormIds -contains 16) -and ($semFormIds -contains 17) -and -not ($womenFormIds | Where-Object { $_ -ge 15 })) "men=$($menFormIds -join ',') sem=$($semFormIds -join ',') women=$($womenFormIds -join ',')"

    # --- T3 formation list ---
    $list = Call 'GET' "MenCongregationFormation/GetFormation?presenceId=$pm" $null $tokenA
    $rows = ($list.Json.resultData.items | ForEach-Object { "$($_.lastName):$($_.memberKind):$($_.formationStageId)" }) -join ','
    Check 'T3a' 'Men formation list: the brother (Temporary Professed) and the religious seminarian (Diaconate); not the priest, the professed brother or the pastor' ($list.Status -eq 200 -and $list.Json.resultData.totalCount -eq 2 -and $rows -eq 'Zzrc3e A Brother:2:15,Zzrc3e B Seminarian:3:17') "rows=$rows"
    $first = $list.Json.resultData.items[0]
    Check 'T3b' 'The row carries the stage name, since and the profession dates' ($first.formationStageName -eq 'Temporary Professed' -and "$($first.stageSince)" -like '2017-08-15*' -and "$($first.firstProfessionDate)" -like '2017-08-15*' -and $null -eq $first.perpetualProfessionDate) "stage=$($first.formationStageName) since=$($first.stageSince)"
    $filtered = Call 'GET' "MenCongregationFormation/GetFormation?presenceId=$pm&formationStageId=17" $null $tokenA
    $sorted = Call 'GET' "MenCongregationFormation/GetFormation?presenceId=$pm&sortBy=since&sortDescending=true&pageSize=1" $null $tokenA
    $searched = Call 'GET' "MenCongregationFormation/GetFormation?presenceId=$pm&search=Zzadam" $null $tokenA
    Check 'T3c' 'Stage filter, sort by since descending with paging, and the name search work on the server' ($filtered.Json.resultData.totalCount -eq 1 -and $filtered.Json.resultData.items[0].lastName -eq 'Zzrc3e B Seminarian' -and @($sorted.Json.resultData.items).Count -eq 1 -and $sorted.Json.resultData.items[0].lastName -eq 'Zzrc3e B Seminarian' -and $sorted.Json.resultData.totalCount -eq 2 -and $searched.Json.resultData.totalCount -eq 1) "filter=$($filtered.Json.resultData.totalCount) search=$($searched.Json.resultData.totalCount)"
    $women = Call 'GET' "WomenCongregationFormation/GetFormation?presenceId=$pw" $null $tokenA
    Check 'T3d' 'Women formation list: the sister with stage 12' ($women.Status -eq 200 -and $women.Json.resultData.totalCount -eq 1 -and $women.Json.resultData.items[0].memberKind -eq 4 -and $women.Json.resultData.items[0].formationStageId -eq 12) "total=$($women.Json.resultData.totalCount)"
    $crossType = Call 'GET' "WomenCongregationFormation/GetFormation?presenceId=$pm" $null $tokenA
    $crossDiocese = Call 'GET' "MenCongregationFormation/GetFormation?presenceId=$pm" $null $tokenB
    Check 'T3e' 'The men presence through the Women menu, or read by diocese B, is an empty page' ($crossType.Status -eq 200 -and $crossType.Json.resultData.totalCount -eq 0 -and $crossDiocese.Status -eq 200 -and $crossDiocese.Json.resultData.totalCount -eq 0) "type=$($crossType.Json.resultData.totalCount) dioceseB=$($crossDiocese.Json.resultData.totalCount)"
    $badStage = Call 'GET' "MenCongregationFormation/GetFormation?presenceId=$pm&formationStageId=0" $null $tokenA
    $noPresence = Call 'GET' 'MenCongregationFormation/GetFormation' $null $tokenA
    Check 'T3f' 'A stage filter of 0 and a missing presence answer 400' ($badStage.Status -eq 400 -and $noPresence.Status -eq 400) "stage=$($badStage.Status) presence=$($noPresence.Status)"

    # --- T4 member history ---
    $h = Call 'GET' "MenCongregationFormation/GetMemberFormation?id=$($ids['m:brother'])" $null $tokenA
    $stages = ($h.Json.resultData.stages | ForEach-Object { $_.formationStageId }) -join ','
    Check 'T4a' 'Brother history: Postulancy, Novitiate, Temporary Professed in date order, with the religious person id' ($h.Status -eq 200 -and $stages -eq '5,7,15' -and $h.Json.resultData.religiousPersonId -gt 0 -and $h.Json.resultData.memberKind -eq 2) "stages=$stages"
    $hp = Call 'GET' "MenCongregationFormation/GetMemberFormation?id=$($ids['m:pastor'])" $null $tokenA
    $pstages = ($hp.Json.resultData.stages | ForEach-Object { "$($_.formationStageId):$($_.headOfInstitution)" }) -join ','
    Check 'T4b' 'Pastor history from the Pastors form rows (Theology, Diaconate), with the user id' ($hp.Status -eq 200 -and $pstages -eq '4:Rector,17:Bishop' -and $hp.Json.resultData.userId -gt 0 -and $hp.Json.resultData.memberKind -eq 1) "stages=$pstages"
    $hw = Call 'GET' "WomenCongregationFormation/GetMemberFormation?id=$($ids['m:brother'])" $null $tokenA
    $hb = Call 'GET' "MenCongregationFormation/GetMemberFormation?id=$($ids['m:brother'])" $null $tokenB
    Check 'T4c' 'The history through the Women menu, or read by diocese B, answers 404' ($hw.Status -eq 404 -and $hb.Status -eq 404) "women=$($hw.Status) dioceseB=$($hb.Status)"

    # --- T5 security ---
    Check 'T5a' 'Anonymous calls to the formation endpoints answer 401' ((Call 'GET' "MenCongregationFormation/GetFormation?presenceId=$pm").Status -eq 401 -and (Call 'GET' 'MenCongregationFormation/GetFormationStageOptions').Status -eq 401) ''
    $noRight = Call 'GET' "WomenCongregationFormation/GetFormation?presenceId=$pw" $null $tokenB
    $readOnly = Call 'GET' 'MenCongregationFormation/GetFormationStageOptions' $null $tokenB
    Check 'T5b' 'No right on 72 answers 403; Read Only on 71 reads (200)' ($noRight.Status -eq 403 -and $readOnly.Status -eq 200) "noRight=$($noRight.Status) readOnly=$($readOnly.Status)"
}
finally {
    Sql $cleanup | Out-Null
    $left = Sql "SELECT (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'$tag%') + (SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'$tag%') + (SELECT COUNT(1) FROM dbo.ReligiousPerson WHERE Email LIKE N'%$suffix') + (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email LIKE N'%$suffix');" | Select-Object -First 1
    Write-Output "Rows left after cleanup: $left"
}

$failed = @($results | Where-Object { -not $_.Ok }).Count
Write-Output ''
Write-Output ('{0} cases, {1} passed, {2} failed' -f $results.Count, ($results.Count - $failed), $failed)
exit $failed
