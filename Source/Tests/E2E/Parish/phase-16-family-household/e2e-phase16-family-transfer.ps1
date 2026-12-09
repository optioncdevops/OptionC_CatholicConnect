# End-to-end checks of Parish phase 16 step E (the family transfer workflow: Family Transfer of the Member Portal, Family Transfers of the parishes, the
# Request Transfer of the Families page and the Transfer History) against a running Parish API and the development database (script 855 applied).
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase16-family-transfer.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates two fictional dioceses, parish P in the first (the family's) and parish Q in the second (the destination, decision F7), an Admin and a
# Staff user of P, the Pastor of Q, a family of P with two parishioners who sign in (the head and his adult son; e-mails ending @e2e.catholicconnect.local,
# random passwords generated here), and removes everything it created in the finally block. No existing row is changed.
param([string]$BaseUrl = 'http://localhost:5084')

$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$project = Join-Path $repo 'Source\Backend\src\Services\Parish\CatholicConnect.Parish.API'

#region Database access
$line = (dotnet user-secrets list --project $project) | Where-Object { $_ -like 'ConnectionStrings:ConnString*' } | Select-Object -First 1
if (-not $line) { throw 'ConnectionStrings:ConnString is not in the user-secrets of the Parish API project.' }
$parts = @{}
foreach ($pair in $line.Substring($line.IndexOf('=') + 1).Trim().Split(';')) { if ($pair -match '^\s*([^=]+)=(.*)$') { $parts[$Matches[1].Trim().ToLower()] = $Matches[2].Trim() } }
$server = $parts['server']; if (-not $server) { $server = $parts['data source'] }
$database = $parts['database']; if (-not $database) { $database = $parts['initial catalog'] }
$user = $parts['user id']; if (-not $user) { $user = $parts['uid'] }
$env:SQLCMDPASSWORD = $parts['password']; if (-not $env:SQLCMDPASSWORD) { $env:SQLCMDPASSWORD = $parts['pwd'] }

function Invoke-Sql([string]$query)
{
    $output = & sqlcmd -S $server -U $user -d $database -C -I -b -W -h -1 -s '|' -Q "SET NOCOUNT ON; $query"
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $output" }
    return $output
}

function Get-Scalar([string]$query) { return (Invoke-Sql $query | Where-Object { $_ -and $_.Trim() } | Select-Object -Last 1).Trim() }
#endregion

#region Helpers
$results = New-Object System.Collections.Generic.List[object]
function Add-Case([string]$id, [string]$case, [string]$expected, [string]$actual, [bool]$pass)
{
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Expected = $expected; Actual = $actual; Status = $(if ($pass) { 'Pass' } else { 'Fail' }) })
}

function ConvertTo-Answer([int]$status, [string]$raw)
{
    $parsed = $null
    if ($raw) { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = $status; Raw = $raw; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }) }
}

function Invoke-Api([string]$base, [string]$method, [string]$controller, [string]$action, $body, [string]$token, [string]$query = '')
{
    $headers = @{}
    if ($token) { $headers['Authorization'] = "Bearer $token" }
    $arguments = @{ Uri = "$base/api/v1/$controller/$action$query"; Method = $method; Headers = $headers; UseBasicParsing = $true }
    if ($null -ne $body) { $arguments['Body'] = [Text.Encoding]::UTF8.GetBytes(($body | ConvertTo-Json -Compress -Depth 8)); $arguments['ContentType'] = 'application/json; charset=utf-8' }
    try
    {
        $response = Invoke-WebRequest @arguments
        return ConvertTo-Answer ([int]$response.StatusCode) $response.Content
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        return ConvertTo-Answer ([int]$failure.StatusCode) ((New-Object System.IO.StreamReader($failure.GetResponseStream())).ReadToEnd())
    }
}

function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}
#endregion

$tag = "e16e$(Get-Random -Minimum 10000 -Maximum 99999)"
$domain = '@e2e.catholicconnect.local'
$who = @('admin', 'staff', 'pastor', 'hal', 'ned')
$pass = @{}; foreach ($w in $who) { $pass[$w] = New-Password }
$mail = @{}; foreach ($w in $who) { $mail[$w] = "$tag.$w$domain" }

try
{
    #region Setup
    $setup = @"
DECLARE @StateId int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id);
DECLARE @p1 varbinary(512), @p2 varbinary(512), @p3 varbinary(512), @p4 varbinary(512), @p5 varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.admin)', @PasswordEncrypted = @p1 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.staff)', @PasswordEncrypted = @p2 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.pastor)', @PasswordEncrypted = @p3 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.hal)', @PasswordEncrypted = @p4 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.ned)', @PasswordEncrypted = @p5 OUTPUT;
INSERT INTO dbo.Diocese (Code, Name, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Email, Mobile)
VALUES (N'$tag', N'E2E Diocese One $tag', '1900-01-01', '1900-01-01', N'1 Cathedral Way', N'Testopolis', @StateId, N'10000', 1, N'$tag.diocese$domain', N'5550000000');
DECLARE @D1 int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Diocese (Code, Name, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Email, Mobile)
VALUES (N'$tag-2', N'E2E Diocese Two $tag', '1900-01-01', '1900-01-01', N'2 Cathedral Way', N'Otheropolis', @StateId, N'10001', 1, N'$tag.diocese2$domain', N'5550000001');
DECLARE @D2 int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@D1, N'$tag', N'E2E Parish P $tag', N'Saint Test', '2000-01-01', '2000-01-01', N'1 Test Street', N'Testville', @StateId, N'12345', 1, N'5551234567', N'$tag.parish$domain');
DECLARE @P int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@D2, N'$tag-2', N'E2E Parish Q $tag', N'Saint Other', '2000-01-01', '2000-01-01', N'9 Other Street', N'Otherville', @StateId, N'12346', 1, N'5559876543', N'$tag.parish2$domain');
DECLARE @Q int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@D1, @P, N'$($mail.admin)',  @p1, N'Ada', N'AdminP', 1, 1, 0, 0, 1),
 (@D1, @P, N'$($mail.staff)',  @p2, N'Sam', N'StaffP', 7, 1, 0, 0, 1),
 (@D2, @Q, N'$($mail.pastor)', @p3, N'Pat', N'PastorQ', 6, 1, 0, 0, 1),
 (@D1, @P, N'$($mail.hal)',    @p4, N'Hal', N'Move$tag', 10, 1, 0, 0, 1),
 (@D1, @P, N'$($mail.ned)',    @p5, N'Ned', N'Move$tag', 10, 1, 0, 0, 1);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (@P, N'$tag-F1', N'Move$tag', N'5551110000', N'$tag.f1$domain', N'1 Family Road', N'Testville', N'12345', 1);
DECLARE @F1 int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, Email, HasPortalAccess) VALUES
 (@P, @F1, (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.hal)'), N'$tag-M1', N'Hal', N'Move$tag', '1970-01-01', 1, 1, 1, N'5551110001', 1, N'$tag.halm$domain', 1),
 (@P, @F1, (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.ned)'), N'$tag-M2', N'Ned', N'Move$tag', '1995-01-01', 1, 1, 8, N'5551110002', 1, N'$tag.nedm$domain', 1);
UPDATE Parish.Family SET HeadMemberId = (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1') WHERE Id = @F1;
SELECT CAST(@F1 AS varchar(12)) + '|' + CAST(@P AS varchar(12)) + '|' + CAST(@Q AS varchar(12)) + '|' + CAST(@D2 AS varchar(12))
     + '|' + CAST((SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.hal)') AS varchar(12));
"@
    $ids = (Get-Scalar $setup).Split('|')
    $family = [int]$ids[0]; $parishP = [int]$ids[1]; $parishQ = [int]$ids[2]; $dioceseTwo = [int]$ids[3]; $halUserId = [int]$ids[4]

    $tokens = @{}
    $signIns = @()
    foreach ($w in $who)
    {
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$w]; password = $pass[$w] } ''
        $tokens[$w] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'FT-01' 'Setup: the Admin and the Staff of P, the Pastor of Q, the head and his son sign in' '200 x5' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region Access and the destinations
    $n = Invoke-Api $BaseUrl 'GET' 'MyFamilyTransfer' 'GetMyFamilyTransfers' $null ''
    $m = Invoke-Api $BaseUrl 'GET' 'FamilyTransfer' 'GetFamilyTransfers' $null $tokens.hal '?pageNumber=1&pageSize=10&box=1'
    $s = Invoke-Api $BaseUrl 'GET' 'MyFamilyTransfer' 'GetMyFamilyTransfers' $null $tokens.admin
    Add-Case 'FT-02' 'No token; a parishioner holds no right on Family Transfers; the Admin holds no right on the member page' '401, 403, 403' "$($n.Status), $($m.Status), $($s.Status)" ($n.Status -eq 401 -and $m.Status -eq 403 -and $s.Status -eq 403)

    $dq = Invoke-Api $BaseUrl 'GET' 'MyFamilyTransfer' 'GetMyFamilyTransferDestinations' $null $tokens.hal "?pageNumber=1&pageSize=20&search=$tag"
    $names = @($dq.Data.items | ForEach-Object { $_.name })
    Add-Case 'FT-03' 'GetMyFamilyTransferDestinations: parish Q of the other diocese is offered, the family''s own parish is not' "200; E2E Parish Q $tag (E2E Diocese Two $tag); 1" "$($dq.Status); $(@($dq.Data.items)[0].name) ($(@($dq.Data.items)[0].dioceseName)); $($dq.Data.totalCount)" ($dq.Status -eq 200 -and $names -contains "E2E Parish Q $tag" -and -not ($names -contains "E2E Parish P $tag") -and $dq.Data.totalCount -eq 1)
    #endregion

    #region Request
    $v = Invoke-Api $BaseUrl 'POST' 'MyFamilyTransfer' 'SaveMyFamilyTransfer' @{ toParishId = 0; reason = '' } $tokens.hal
    $past = Invoke-Api $BaseUrl 'POST' 'MyFamilyTransfer' 'SaveMyFamilyTransfer' @{ toParishId = $parishQ; reason = 'Move'; proposedOn = '2000-01-01' } $tokens.hal
    $son = Invoke-Api $BaseUrl 'POST' 'MyFamilyTransfer' 'SaveMyFamilyTransfer' @{ toParishId = $parishQ; reason = 'Move' } $tokens.ned
    $own = Invoke-Api $BaseUrl 'POST' 'MyFamilyTransfer' 'SaveMyFamilyTransfer' @{ toParishId = $parishP; reason = 'Move' } $tokens.hal
    Add-Case 'FT-04' 'SaveMyFamilyTransfer refusals: an empty form; a past date; the son (not the head); the family''s own parish' '400, 400, 403 Only The Head Of Family Can Request A Family Transfer., 422 A Family Cannot Be Transferred To Its Own Parish.' "$($v.Status), $($past.Status), $($son.Status) $($son.Message), $($own.Status) $($own.Message)" ($v.Status -eq 400 -and $past.Status -eq 400 -and $son.Status -eq 403 -and $son.Message -eq 'Only The Head Of Family Can Request A Family Transfer.' -and $own.Status -eq 422 -and $own.Message -eq 'A Family Cannot Be Transferred To Its Own Parish.')

    $add = Invoke-Api $BaseUrl 'POST' 'MyFamilyTransfer' 'SaveMyFamilyTransfer' @{ toParishId = $parishQ; reason = 'E2E: a new job in the other town.'; remarks = 'E2E' } $tokens.hal
    $request = [int]$add.Data
    $code = Get-Scalar "SELECT Code FROM Parish.FamilyTransferRequest WHERE Id = $request;"
    $dup = Invoke-Api $BaseUrl 'POST' 'FamilyTransfer' 'SaveFamilyTransfer' @{ familyId = $family; toParishId = $parishQ; reason = 'Again' } $tokens.staff
    Add-Case 'FT-05' 'The head asks: FT0001; the staff cannot ask again while it is open' '201 Saved successfully.; FT0001; 409 This Family Already Has An Active Transfer Request.' "$($add.Status) $($add.Message); $code; $($dup.Status) $($dup.Message)" ($add.Status -eq 201 -and $add.Message -eq 'Saved successfully.' -and $code -eq 'FT0001' -and $dup.Status -eq 409 -and $dup.Message -eq 'This Family Already Has An Active Transfer Request.')

    $lh = Invoke-Api $BaseUrl 'GET' 'MyFamilyTransfer' 'GetMyFamilyTransfers' $null $tokens.hal
    $ln = Invoke-Api $BaseUrl 'GET' 'MyFamilyTransfer' 'GetMyFamilyTransfers' $null $tokens.ned
    Add-Case 'FT-06' 'GetMyFamilyTransfers: the head sees it as the requester; the son sees it, not as the requester' '200 1 requester; 200 1 not requester' "$($lh.Status) $(@($lh.Data).Count) $(@($lh.Data)[0].isRequester); $($ln.Status) $(@($ln.Data).Count) $(@($ln.Data)[0].isRequester)" ($lh.Status -eq 200 -and @($lh.Data).Count -eq 1 -and @($lh.Data)[0].isRequester -eq $true -and $ln.Status -eq 200 -and @($ln.Data)[0].isRequester -eq $false)

    $out = Invoke-Api $BaseUrl 'GET' 'FamilyTransfer' 'GetFamilyTransfers' $null $tokens.admin '?pageNumber=1&pageSize=10&box=1&status=1'
    $inc = Invoke-Api $BaseUrl 'GET' 'FamilyTransfer' 'GetFamilyTransfers' $null $tokens.pastor '?pageNumber=1&pageSize=10&box=2'
    $bad = Invoke-Api $BaseUrl 'GET' 'FamilyTransfer' 'GetFamilyTransfers' $null $tokens.admin '?pageNumber=1&pageSize=10&box=3'
    Add-Case 'FT-07' 'GetFamilyTransfers: P sees it as outgoing; Q does not see it before P approved; an unknown box' '200 1; 200 0; 400' "$($out.Status) $($out.Data.totalCount); $($inc.Status) $($inc.Data.totalCount); $($bad.Status)" ($out.Status -eq 200 -and $out.Data.totalCount -eq 1 -and @($out.Data.items)[0].id -eq $request -and $inc.Status -eq 200 -and $inc.Data.totalCount -eq 0 -and $bad.Status -eq 400)

    $det = Invoke-Api $BaseUrl 'GET' 'FamilyTransfer' 'GetFamilyTransfer' $null $tokens.admin "?id=$request"
    $detMine = Invoke-Api $BaseUrl 'GET' 'MyFamilyTransfer' 'GetMyFamilyTransfer' $null $tokens.ned "?id=$request"
    Add-Case 'FT-08' 'GetFamilyTransfer: the request, its two members and the history; the son reads it on the member page' '200; 2 members; 1 action; 200' "$($det.Status); $(@($det.Data.members).Count) members; $(@($det.Data.history).Count) action; $($detMine.Status)" ($det.Status -eq 200 -and $det.Data.request.code -eq 'FT0001' -and @($det.Data.members).Count -eq 2 -and @($det.Data.history).Count -eq 1 -and $detMine.Status -eq 200)
    #endregion

    #region Return, correction, approval
    $r0 = Invoke-Api $BaseUrl 'PUT' 'FamilyTransfer' 'ReturnFamilyTransfer' @{ id = $request; note = '' } $tokens.admin
    $r1 = Invoke-Api $BaseUrl 'PUT' 'FamilyTransfer' 'ReturnFamilyTransfer' @{ id = $request; note = 'E2E: add the proposed date.' } $tokens.admin
    $u1 = Invoke-Api $BaseUrl 'PUT' 'MyFamilyTransfer' 'UpdateMyFamilyTransfer' @{ id = $request; toParishId = $parishQ; reason = 'E2E: a new job.' } $tokens.ned
    $u2 = Invoke-Api $BaseUrl 'PUT' 'MyFamilyTransfer' 'UpdateMyFamilyTransfer' @{ id = $request; toParishId = $parishQ; reason = 'E2E: a new job in the other town.'; proposedOn = '2099-06-01' } $tokens.hal
    $st = Get-Scalar "SELECT CAST(Status AS varchar(3)) + '|' + CONVERT(varchar(10), ProposedOn, 23) FROM Parish.FamilyTransferRequest WHERE Id = $request;"
    Add-Case 'FT-09' 'Return without a reason; P returns it; the son cannot correct it; the head corrects and resubmits it' '400, 200, 404, 200; 1|2099-06-01' "$($r0.Status), $($r1.Status), $($u1.Status), $($u2.Status); $st" ($r0.Status -eq 400 -and $r1.Status -eq 200 -and $u1.Status -eq 404 -and $u2.Status -eq 200 -and $st -eq '1|2099-06-01')

    $a0 = Invoke-Api $BaseUrl 'PUT' 'FamilyTransfer' 'ApproveFamilyTransfer' @{ id = $request } $tokens.pastor
    $a1 = Invoke-Api $BaseUrl 'PUT' 'FamilyTransfer' 'AcceptFamilyTransfer' @{ id = $request } $tokens.pastor
    $a2 = Invoke-Api $BaseUrl 'PUT' 'FamilyTransfer' 'ApproveFamilyTransfer' @{ id = $request; note = 'E2E: approved.' } $tokens.staff
    $c1 = Invoke-Api $BaseUrl 'PUT' 'MyFamilyTransfer' 'CancelMyFamilyTransfer' @{ id = $request } $tokens.hal
    $inc = Invoke-Api $BaseUrl 'GET' 'FamilyTransfer' 'GetFamilyTransfers' $null $tokens.pastor '?pageNumber=1&pageSize=10&box=2&status=2'
    $note = Get-Scalar "SELECT CAST(COUNT(*) AS varchar(12)) FROM Parish.Notification WHERE ToUserId = $halUserId AND LinkPath = N'/family-transfer' AND Title = N'Family Transfer Request FT0001 Approved By The Source Parish';"
    Add-Case 'FT-10' 'Q cannot approve for P nor accept early; the Staff of P approves; the head can no longer cancel; Q now sees it incoming; the head is told' '404, 409, 200, 409; 1; 1 notification' "$($a0.Status), $($a1.Status), $($a2.Status), $($c1.Status); $($inc.Data.totalCount); $note notification" ($a0.Status -eq 404 -and $a1.Status -eq 409 -and $a2.Status -eq 200 -and $c1.Status -eq 409 -and $inc.Data.totalCount -eq 1 -and $note -eq '1')
    #endregion

    #region Acceptance (F21) and the history
    $b = Invoke-Api $BaseUrl 'PUT' 'FamilyTransfer' 'AcceptFamilyTransfer' @{ id = $request } $tokens.admin
    $acc = Invoke-Api $BaseUrl 'PUT' 'FamilyTransfer' 'AcceptFamilyTransfer' @{ id = $request; note = 'E2E: welcome.' } $tokens.pastor
    $moved = Get-Scalar "SELECT CAST((SELECT ParishId FROM Parish.Family WHERE Id = $family) AS varchar(12)) + '|' + CAST((SELECT COUNT(*) FROM Parish.Member WHERE FamilyId = $family AND ParishId = $parishQ) AS varchar(3)) + '|' + CAST((SELECT COUNT(*) FROM dbo.UserDetails WHERE Email IN (N'$($mail.hal)', N'$($mail.ned)') AND ParishId = $parishQ AND DioceseId = $dioceseTwo) AS varchar(3));"
    Add-Case 'FT-11' 'P cannot accept; Q accepts: the family, both members and both sign-ins move to Q and its diocese' "404; 200 Transferred Successfully.; $parishQ|2|2" "$($b.Status); $($acc.Status) $($acc.Message); $moved" ($b.Status -eq 404 -and $acc.Status -eq 200 -and $acc.Message -eq 'Transferred Successfully.' -and $moved -eq "$parishQ|2|2")

    $hq = Invoke-Api $BaseUrl 'GET' 'FamilyTransferHistory' 'GetFamilyTransferHistory' $null $tokens.pastor "?familyId=$family"
    $hp = Invoke-Api $BaseUrl 'GET' 'FamilyTransferHistory' 'GetFamilyTransferHistory' $null $tokens.admin "?familyId=$family"
    $row = @($hq.Data)[0]
    Add-Case 'FT-12' 'GetFamilyTransferHistory: the new parish sees the completed request with who asked, approved and accepted; the old parish sees none' "200 1 Completed (Move$tag, Hal / StaffP, Sam / PastorQ, Pat); none" "$($hq.Status) $(@($hq.Data).Count) $($row.statusName) ($($row.initiatedByName) / $($row.approvedByName) / $($row.acceptedByName)); $($hp.Status) $(@($hp.Data).Count)" ($hq.Status -eq 200 -and @($hq.Data).Count -eq 1 -and $row.status -eq 6 -and $row.initiatedByName -eq "Move$tag, Hal" -and $row.approvedByName -eq 'StaffP, Sam' -and $row.acceptedByName -eq 'PastorQ, Pat' -and @($hp.Data).Count -eq 0)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @Parishes TABLE (Id int PRIMARY KEY); INSERT INTO @Parishes (Id) SELECT p.Id FROM dbo.Parish AS p INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId WHERE d.Code IN (N'$tag', N'$tag-2');
DECLARE @Families TABLE (Id int PRIMARY KEY); INSERT INTO @Families (Id) SELECT Id FROM Parish.Family WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.FamilyTransfer WHERE FamilyId IN (SELECT Id FROM @Families);
DELETE h FROM Parish.FamilyTransferRequestHistory AS h INNER JOIN Parish.FamilyTransferRequest AS r ON r.Id = h.RequestId WHERE r.FamilyId IN (SELECT Id FROM @Families);
DELETE FROM Parish.FamilyTransferRequest WHERE FamilyId IN (SELECT Id FROM @Families);
DELETE FROM Parish.CodeCounter WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.Notification WHERE ParishId IN (SELECT Id FROM @Parishes);
UPDATE Parish.Family SET HeadMemberId = NULL WHERE Id IN (SELECT Id FROM @Families);
DELETE FROM Parish.FamilyMembership WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.Member WHERE FamilyId IN (SELECT Id FROM @Families);
DELETE FROM Parish.Family WHERE Id IN (SELECT Id FROM @Families);
DELETE FROM Parish.ModuleRight WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Parish WHERE Id IN (SELECT Id FROM @Parishes);
DELETE FROM dbo.Diocese WHERE Code IN (N'$tag', N'$tag-2');
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.Member WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.Family WHERE Code LIKE N'$tag%') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'FT-99' 'Cleanup: the test dioceses, parishes, accounts, family, members, requests, history, transfer log, counters and notifications are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
