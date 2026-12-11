# End-to-end checks of Parish phase 16 step C (Certificate Requests of the Member Portal and Certificate Approvals of the issuing parish) against a running
# Parish API and the development database (script 853 applied).
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase16-certificate-requests.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with parishes P (the family's) and Q (where the father was baptised), an Admin of P, the Pastor and a Staff user of Q,
# two parishioners with sign-in (a head of family and his adult son; e-mails ending @e2e.catholicconnect.local, random passwords generated here), a third family
# and three baptisms, and removes everything it created in the finally block. No existing row is changed.
# The one-time view itself runs in the Report API's viewer (DevExpress, not scriptable here): CR-11 claims the ticket through the procedure the Report API calls
# (Parish.usp_CertificateRequest_Manage ActionId 11) and checks what the member then sees.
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

$tag = "e16c$(Get-Random -Minimum 10000 -Maximum 99999)"
$domain = '@e2e.catholicconnect.local'
$pass = @{}; foreach ($who in @('admin', 'pastor', 'staff', 'abe', 'ben')) { $pass[$who] = New-Password }
$mail = @{}; foreach ($who in @('admin', 'pastor', 'staff', 'abe', 'ben')) { $mail[$who] = "$tag.$who$domain" }

try
{
    #region Setup
    $setup = @"
DECLARE @StateId int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id);
DECLARE @p1 varbinary(512), @p2 varbinary(512), @p3 varbinary(512), @p4 varbinary(512), @p5 varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.admin)', @PasswordEncrypted = @p1 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.pastor)', @PasswordEncrypted = @p2 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.staff)', @PasswordEncrypted = @p3 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.abe)', @PasswordEncrypted = @p4 OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$($pass.ben)', @PasswordEncrypted = @p5 OUTPUT;
INSERT INTO dbo.Diocese (Code, Name, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Email, Mobile)
VALUES (N'$tag', N'E2E Diocese $tag', '1900-01-01', '1900-01-01', N'1 Cathedral Way', N'Testopolis', @StateId, N'10000', 1, N'$tag.diocese$domain', N'5550000000');
DECLARE @DioceseId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag', N'E2E Parish P $tag', N'Saint Test', '2000-01-01', '2000-01-01', N'1 Test Street', N'Testville', @StateId, N'12345', 1, N'5551234567', N'$tag.parish$domain');
DECLARE @P int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag-2', N'E2E Parish Q $tag', N'Saint Other', '2000-01-01', '2000-01-01', N'9 Other Street', N'Otherville', @StateId, N'12346', 1, N'5559876543', N'$tag.parish2$domain');
DECLARE @Q int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @P, N'$($mail.admin)',  @p1, N'Ada', N'AdminP', 1, 1, 0, 0, 1),
 (@DioceseId, @Q, N'$($mail.pastor)', @p2, N'Pat', N'PastorQ', 6, 1, 0, 0, 1),
 (@DioceseId, @Q, N'$($mail.staff)',  @p3, N'Sam', N'StaffQ', 7, 1, 0, 0, 1),
 (@DioceseId, @P, N'$($mail.abe)',    @p4, N'Abe', N'One$tag', 10, 1, 0, 0, 1),
 (@DioceseId, @P, N'$($mail.ben)',    @p5, N'Ben', N'One$tag', 10, 1, 0, 0, 1);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId) VALUES
 (@P, N'$tag-F1', N'One$tag', N'5551110000', N'$tag.f1$domain', N'1 Family Road', N'Testville', N'12345', 1),
 (@P, N'$tag-F2', N'Two$tag', N'5552220000', N'$tag.f2$domain', N'2 Family Road', N'Testville', N'12345', 1);
DECLARE @F1 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F1'), @F2 int = (SELECT Id FROM Parish.Family WHERE Code = N'$tag-F2');
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, Email, HasPortalAccess) VALUES
 (@P, @F1, (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.abe)'), N'$tag-M1', N'Abe', N'One$tag', '1970-01-01', 1, 1, 1, N'5551110001', 1, N'$tag.abem$domain', 1),
 (@P, @F1, (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.ben)'), N'$tag-M2', N'Ben', N'One$tag', '1995-01-01', 1, 1, 8, N'5551110002', 1, N'$tag.benm$domain', 1),
 (@P, @F2, NULL, N'$tag-M3', N'Cal', N'Two$tag', '1975-01-01', 1, 1, 1, N'5552220001', 1, NULL, 0);
UPDATE Parish.Family SET HeadMemberId = (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1') WHERE Id = @F1;
UPDATE Parish.Family SET HeadMemberId = (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M3') WHERE Id = @F2;
INSERT INTO Parish.Baptism (ParishId, Code, MemberId, FirstName, LastName, Gender, FatherName, MotherName, BaptismName, BaptismDate, Place, MinisterName, GodfatherName) VALUES
 (@Q, N'$tag-B1', (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M1'), N'Abe', N'One$tag', 1, N'Old One', N'Old Two', N'Abe', '1970-03-01', N'Q', N'Fr Q', N'Tom'),
 (@P, N'$tag-B2', (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M2'), N'Ben', N'One$tag', 1, N'Abe One', N'Eve One', N'Ben', '1995-03-01', N'P', N'Fr P', N'Tom'),
 (@P, N'$tag-B3', (SELECT Id FROM Parish.Member WHERE Code = N'$tag-M3'), N'Cal', N'Two$tag', 1, N'X', N'Y', N'Cal', '1975-03-01', N'P', N'Fr P', N'Tom');
SELECT CAST((SELECT Id FROM Parish.Baptism WHERE Code = N'$tag-B1') AS varchar(12)) + '|' + CAST((SELECT Id FROM Parish.Baptism WHERE Code = N'$tag-B2') AS varchar(12))
     + '|' + CAST((SELECT Id FROM Parish.Baptism WHERE Code = N'$tag-B3') AS varchar(12)) + '|' + CAST((SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.abe)') AS varchar(12))
     + '|' + CAST(@P AS varchar(12));
"@
    $ids = (Get-Scalar $setup).Split('|')
    $bapAbe = [int]$ids[0]; $bapBen = [int]$ids[1]; $bapCal = [int]$ids[2]; $abeUserId = [int]$ids[3]; $parishP = [int]$ids[4]

    $tokens = @{}
    $signIns = @()
    foreach ($who in @('admin', 'pastor', 'staff', 'abe', 'ben'))
    {
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $pass[$who] } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'CR-01' 'Setup: the Admin of P, the Pastor and the Staff of Q, and the two parishioners sign in' '200 x5' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region Access and eligibility
    $n = Invoke-Api $BaseUrl 'GET' 'CertificateRequest' 'GetCertificateEntries' $null ''
    $s = Invoke-Api $BaseUrl 'GET' 'CertificateRequest' 'GetCertificateEntries' $null $tokens.admin
    $m = Invoke-Api $BaseUrl 'GET' 'CertificateApproval' 'GetCertificateApprovals' $null $tokens.abe
    Add-Case 'CR-02' 'No token; the Admin holds no right on the member page; a parishioner holds no right on Certificate Approvals' '401, 403, 403' "$($n.Status), $($s.Status), $($m.Status)" ($n.Status -eq 401 -and $s.Status -eq 403 -and $m.Status -eq 403)

    $e = Invoke-Api $BaseUrl 'GET' 'CertificateRequest' 'GetCertificateEntries' $null $tokens.abe
    $eIds = @($e.Data | ForEach-Object { $_.entryId })
    $eb = Invoke-Api $BaseUrl 'GET' 'CertificateRequest' 'GetCertificateEntries' $null $tokens.ben
    Add-Case 'CR-03' 'GetCertificateEntries: the head sees both baptisms of his family (his own from parish Q), never another family''s; the son sees only his own' "200; 2 (Q: E2E Parish Q $tag); 1" "$($e.Status); $($eIds.Count) ($(@($e.Data | Where-Object { $_.entryId -eq $bapAbe })[0].issuingParishName)); $(@($eb.Data).Count)" ($e.Status -eq 200 -and $eIds.Count -eq 2 -and $eIds -contains $bapAbe -and $eIds -contains $bapBen -and -not ($eIds -contains $bapCal) -and @($e.Data | Where-Object { $_.entryId -eq $bapAbe })[0].issuingParishName -eq "E2E Parish Q $tag" -and @($eb.Data).Count -eq 1)
    #endregion

    #region Request, cancel
    $v = Invoke-Api $BaseUrl 'POST' 'CertificateRequest' 'SaveCertificateRequest' @{ purpose = ''; items = @() } $tokens.abe
    $x = Invoke-Api $BaseUrl 'POST' 'CertificateRequest' 'SaveCertificateRequest' @{ purpose = 'Visa'; items = @(@{ kind = 1; entryId = $bapCal }) } $tokens.abe
    Add-Case 'CR-04' 'SaveCertificateRequest refusals: an empty form; another family''s baptism' '400, 422 A Selected Certificate Is Not Available To You.' "$($v.Status), $($x.Status) $($x.Message)" ($v.Status -eq 400 -and $x.Status -eq 422 -and $x.Message -eq 'A Selected Certificate Is Not Available To You.')

    $add = Invoke-Api $BaseUrl 'POST' 'CertificateRequest' 'SaveCertificateRequest' @{ purpose = 'Passport'; remarks = 'E2E'; items = @(@{ kind = 1; entryId = $bapAbe }, @{ kind = 1; entryId = $bapBen }) } $tokens.abe
    $dup = Invoke-Api $BaseUrl 'POST' 'CertificateRequest' 'SaveCertificateRequest' @{ purpose = 'Again'; items = @(@{ kind = 1; entryId = $bapBen }) } $tokens.ben
    $code = Get-Scalar "SELECT Code FROM Parish.CertificateRequest WHERE Id = $([int]$add.Data);"
    Add-Case 'CR-05' 'SaveCertificateRequest saves CR0001 with two certificates; the son''s baptism cannot be asked for twice' '201 Saved successfully.; CR0001; 409 A Certificate Is Already Requested For A Selected Entry.' "$($add.Status) $($add.Message); $code; $($dup.Status) $($dup.Message)" ($add.Status -eq 201 -and $add.Message -eq 'Saved successfully.' -and $code -eq 'CR0001' -and $dup.Status -eq 409 -and $dup.Message -eq 'A Certificate Is Already Requested For A Selected Entry.')

    $l = Invoke-Api $BaseUrl 'GET' 'CertificateRequest' 'GetMyCertificateRequests' $null $tokens.abe '?pageNumber=1&pageSize=10'
    $lb = Invoke-Api $BaseUrl 'GET' 'CertificateRequest' 'GetMyCertificateRequests' $null $tokens.ben '?pageNumber=1&pageSize=10'
    $itemAbe = @($l.Data.items | Where-Object { $_.entryId -eq $bapAbe })[0].id
    $itemBen = @($l.Data.items | Where-Object { $_.entryId -eq $bapBen })[0].id
    Add-Case 'CR-06' 'GetMyCertificateRequests: the requester sees two pending certificates; the son, who did not ask, sees none' '200; 2 pending; 0' "$($l.Status); $($l.Data.totalCount) ($(@($l.Data.items | Where-Object { $_.status -eq 1 }).Count) pending); $($lb.Data.totalCount)" ($l.Status -eq 200 -and $l.Data.totalCount -eq 2 -and @($l.Data.items | Where-Object { $_.status -eq 1 }).Count -eq 2 -and $lb.Data.totalCount -eq 0)

    $c1 = Invoke-Api $BaseUrl 'PUT' 'CertificateRequest' 'CancelCertificateRequestItem' @{ itemId = $itemBen } $tokens.ben
    $c2 = Invoke-Api $BaseUrl 'PUT' 'CertificateRequest' 'CancelCertificateRequestItem' @{ itemId = $itemBen } $tokens.abe
    $c3 = Invoke-Api $BaseUrl 'PUT' 'CertificateRequest' 'CancelCertificateRequestItem' @{ itemId = $itemBen } $tokens.abe
    Add-Case 'CR-07' 'Cancel: not the requester; the requester; a second time' '404, 200 Updated successfully., 409 This Certificate Request Is No Longer Pending.' "$($c1.Status), $($c2.Status) $($c2.Message), $($c3.Status) $($c3.Message)" ($c1.Status -eq 404 -and $c2.Status -eq 200 -and $c2.Message -eq 'Updated successfully.' -and $c3.Status -eq 409 -and $c3.Message -eq 'This Certificate Request Is No Longer Pending.')
    #endregion

    #region Approvals of the issuing parish
    $aq = Invoke-Api $BaseUrl 'GET' 'CertificateApproval' 'GetCertificateApprovals' $null $tokens.pastor '?pageNumber=1&pageSize=10&status=1'
    $ap = Invoke-Api $BaseUrl 'GET' 'CertificateApproval' 'GetCertificateApprovals' $null $tokens.admin '?pageNumber=1&pageSize=10'
    Add-Case 'CR-08' 'GetCertificateApprovals: parish Q sees the father''s pending baptism; parish P sees only the son''s (cancelled), never Q''s' '200; 1 pending (the father); P: 1 Cancelled' "$($aq.Status); $($aq.Data.totalCount); P: $($ap.Data.totalCount) $(@($ap.Data.items)[0].statusName)" ($aq.Status -eq 200 -and $aq.Data.totalCount -eq 1 -and @($aq.Data.items)[0].id -eq $itemAbe -and $ap.Data.totalCount -eq 1 -and @($ap.Data.items)[0].status -eq 5)

    $d1 = Invoke-Api $BaseUrl 'PUT' 'CertificateApproval' 'ApproveCertificateRequestItem' @{ itemId = $itemAbe } $tokens.admin
    $d2 = Invoke-Api $BaseUrl 'PUT' 'CertificateApproval' 'RejectCertificateRequestItem' @{ itemId = $itemAbe; note = '' } $tokens.staff
    $d3 = Invoke-Api $BaseUrl 'PUT' 'CertificateApproval' 'ApproveCertificateRequestItem' @{ itemId = $itemAbe; note = 'Ready.' } $tokens.staff
    $note = Get-Scalar "SELECT CAST(COUNT(*) AS varchar(12)) FROM Parish.Notification WHERE ToUserId = $abeUserId AND ParishId = $parishP AND Title = N'Certificate Request CR0001: Baptism Approved';"
    Add-Case 'CR-09' 'Decisions: parish P cannot approve Q''s certificate; a rejection without a reason; the Staff of Q approves and the requester is told in his parish' '404, 400, 200 Updated successfully.; 1 notification' "$($d1.Status), $($d2.Status), $($d3.Status) $($d3.Message); $note" ($d1.Status -eq 404 -and $d2.Status -eq 400 -and $d3.Status -eq 200 -and $d3.Message -eq 'Updated successfully.' -and $note -eq '1')
    #endregion

    #region One-time view (F9) and reissue (F10)
    $t1 = Invoke-Api $BaseUrl 'POST' 'CertificateRequest' 'IssueCertificateTicket' @{ itemId = $itemAbe } $tokens.ben
    $t2 = Invoke-Api $BaseUrl 'POST' 'CertificateRequest' 'IssueCertificateTicket' @{ itemId = $itemAbe } $tokens.abe
    Add-Case 'CR-10' 'IssueCertificateTicket: not the requester; the requester gets a ticket for a Baptism with the layout of parish Q' '404; 200, ticket, kind 1' "$($t1.Status); $($t2.Status), $(if ($t2.Data.ticketId) { 'ticket' } else { 'none' }), kind $($t2.Data.kind), '$($t2.Data.templateCode)'" ($t1.Status -eq 404 -and $t2.Status -eq 200 -and $t2.Data.ticketId -and $t2.Data.kind -eq 1)

    # The claim the Report API makes when the viewer asks for the data.
    $claim = Get-Scalar "DECLARE @Items Parish.CertificateItemType; DECLARE @c TABLE (Result int, IsFirstClaim bit, Kind tinyint, EntryId int, IssuingParishId int); INSERT INTO @c EXEC Parish.usp_CertificateRequest_Manage @ActionId = 11, @ParishId = $parishP, @UserId = $abeUserId, @TicketId = '$($t2.Data.ticketId)', @Kind = 1, @Items = @Items; SELECT CAST(Result AS varchar(3)) + '|' + CAST(EntryId AS varchar(12)) FROM @c;"
    $t3 = Invoke-Api $BaseUrl 'POST' 'CertificateRequest' 'IssueCertificateTicket' @{ itemId = $itemAbe } $tokens.abe
    $lv = Invoke-Api $BaseUrl 'GET' 'CertificateRequest' 'GetMyCertificateRequests' $null $tokens.abe '?pageNumber=1&pageSize=10&status=4'
    Add-Case 'CR-11' 'After the viewer claimed the ticket: no second ticket; the member''s list shows the certificate as viewed (already downloaded)' "1|$bapAbe; 422 This Certificate Is Not Available To View. It Was Already Downloaded Or Is Not Approved.; 1 viewed" "$claim; $($t3.Status) $($t3.Message); $($lv.Data.totalCount) viewed" ($claim -eq "1|$bapAbe" -and $t3.Status -eq 422 -and $t3.Message -eq 'This Certificate Is Not Available To View. It Was Already Downloaded Or Is Not Approved.' -and $lv.Data.totalCount -eq 1)

    $r1 = Invoke-Api $BaseUrl 'PUT' 'CertificateApproval' 'ReissueCertificateRequestItem' @{ itemId = $itemAbe; note = 'Lost.' } $tokens.staff
    $r2 = Invoke-Api $BaseUrl 'PUT' 'CertificateApproval' 'ReissueCertificateRequestItem' @{ itemId = $itemAbe; note = 'E2E: the printed copy was lost.' } $tokens.pastor
    $t4 = Invoke-Api $BaseUrl 'POST' 'CertificateRequest' 'IssueCertificateTicket' @{ itemId = $itemAbe } $tokens.abe
    $h = Invoke-Api $BaseUrl 'GET' 'CertificateRequest' 'GetMyCertificateRequestHistory' $null $tokens.abe "?itemId=$itemAbe"
    $hs = Invoke-Api $BaseUrl 'GET' 'CertificateApproval' 'GetCertificateApprovalHistory' $null $tokens.admin "?itemId=$itemAbe"
    Add-Case 'CR-12' 'Reissue: the Staff of Q is refused, the Pastor of Q reissues with a reason; the member gets a ticket again; the history (requester); another parish reads none' '403 Only The Pastor Or An Administrator Of The Issuing Parish Can Reissue A Certificate., 200; 200; 4 actions (latest Reissued); 404' "$($r1.Status) $($r1.Message), $($r2.Status); $($t4.Status); $(@($h.Data).Count) actions (latest $(@($h.Data)[0].action)); $($hs.Status)" ($r1.Status -eq 403 -and $r1.Message -eq 'Only The Pastor Or An Administrator Of The Issuing Parish Can Reissue A Certificate.' -and $r2.Status -eq 200 -and $t4.Status -eq 200 -and @($h.Data).Count -eq 4 -and @($h.Data)[0].action -eq 5 -and $hs.Status -eq 404)
    #endregion

    #region Return for correction and resubmit (script 859)
    $again = Invoke-Api $BaseUrl 'POST' 'CertificateRequest' 'SaveCertificateRequest' @{ purpose = 'School'; items = @(@{ kind = 1; entryId = $bapBen }) } $tokens.abe
    $benItem = [int](Get-Scalar "SELECT CAST(Id AS varchar(12)) FROM Parish.CertificateRequestItem WHERE RequestId = $([int]$again.Data);")
    $ret0 = Invoke-Api $BaseUrl 'PUT' 'CertificateApproval' 'ReturnCertificateRequestItem' @{ itemId = $benItem; note = '' } $tokens.admin
    $ret1 = Invoke-Api $BaseUrl 'PUT' 'CertificateApproval' 'ReturnCertificateRequestItem' @{ itemId = $benItem; note = 'E2E: name the school.' } $tokens.admin
    $mine = Invoke-Api $BaseUrl 'GET' 'CertificateRequest' 'GetMyCertificateRequests' $null $tokens.abe '?pageNumber=1&pageSize=10&status=6'
    $res0 = Invoke-Api $BaseUrl 'PUT' 'CertificateRequest' 'ResubmitCertificateRequestItem' @{ itemId = $benItem; purpose = '' } $tokens.abe
    $res1 = Invoke-Api $BaseUrl 'PUT' 'CertificateRequest' 'ResubmitCertificateRequestItem' @{ itemId = $benItem; purpose = 'School: St Mary High School'; remarks = 'E2E' } $tokens.abe
    $res2 = Invoke-Api $BaseUrl 'PUT' 'CertificateRequest' 'ResubmitCertificateRequestItem' @{ itemId = $benItem; purpose = 'Again' } $tokens.abe
    $state = Get-Scalar "SELECT CAST(i.Status AS varchar(3)) + '|' + r.Purpose FROM Parish.CertificateRequestItem AS i INNER JOIN Parish.CertificateRequest AS r ON r.Id = i.RequestId WHERE i.Id = $benItem;"
    Add-Case 'CR-13' 'Return for correction: without a reason; P returns it; the member sees it returned; resubmit without a purpose; corrected and resubmitted; a second resubmit is refused' '201; 400, 200; 1 returned; 400, 200, 409 This Certificate Is Not Returned For Correction.; 1|School: St Mary High School' "$($again.Status); $($ret0.Status), $($ret1.Status); $($mine.Data.totalCount) returned; $($res0.Status), $($res1.Status), $($res2.Status) $($res2.Message); $state" ($again.Status -eq 201 -and $ret0.Status -eq 400 -and $ret1.Status -eq 200 -and $mine.Data.totalCount -eq 1 -and $res0.Status -eq 400 -and $res1.Status -eq 200 -and $res2.Status -eq 409 -and $res2.Message -eq 'This Certificate Is Not Returned For Correction.' -and $state -eq '1|School: St Mary High School')
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DECLARE @Parishes TABLE (Id int PRIMARY KEY); INSERT INTO @Parishes (Id) SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE t FROM Parish.CertificateViewTicket AS t INNER JOIN Parish.CertificateRequestItem AS i ON i.Id = t.ItemId INNER JOIN Parish.CertificateRequest AS r ON r.Id = i.RequestId WHERE r.ParishId IN (SELECT Id FROM @Parishes) OR i.IssuingParishId IN (SELECT Id FROM @Parishes);
DELETE h FROM Parish.CertificateRequestHistory AS h INNER JOIN Parish.CertificateRequestItem AS i ON i.Id = h.ItemId INNER JOIN Parish.CertificateRequest AS r ON r.Id = i.RequestId WHERE r.ParishId IN (SELECT Id FROM @Parishes) OR i.IssuingParishId IN (SELECT Id FROM @Parishes);
DELETE i FROM Parish.CertificateRequestItem AS i INNER JOIN Parish.CertificateRequest AS r ON r.Id = i.RequestId WHERE r.ParishId IN (SELECT Id FROM @Parishes) OR i.IssuingParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.CertificateRequest WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.CodeCounter WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.Notification WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.Baptism WHERE ParishId IN (SELECT Id FROM @Parishes);
UPDATE Parish.Family SET HeadMemberId = NULL WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.Member WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE FROM Parish.Family WHERE ParishId IN (SELECT Id FROM @Parishes);
DELETE mr FROM Parish.ModuleRight AS mr WHERE mr.ParishId IN (SELECT Id FROM @Parishes);
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.Member WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.Family WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM Parish.Baptism WHERE Code LIKE N'$tag%') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'CR-99' 'Cleanup: the test diocese, parishes, accounts, families, members, baptisms, requests, items, history, tickets, counters and notifications are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
