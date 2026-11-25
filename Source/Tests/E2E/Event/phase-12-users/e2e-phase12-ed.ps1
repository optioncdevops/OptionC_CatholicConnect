# End-to-end checks of Event phase 12 (Users: Event.usp_User_Manage of script 130 through the User controller) against the Event API running on the legacy database
# optionccom_ed (script 130 over 104 to 129). Add, update, set password, delete, get by id and the paged list of the staff of an organisation: the rules of the owner request of
# 2026-11-18 (a new e-mail only, an existing account is never taken over, the caller's organisation only, not himself, ids below 1 answer 400, a member through
# Ref_EventManagerDetails is listed and read only, no password in an answer or a log).
# Usage (the Event API must be running; direct: https://localhost:5085, through the gateway: http://localhost:5080/event):
#   powershell -File e2e-phase12-ed.ps1 [-BaseUrl https://localhost:5085] [-LogDir <folder of the API log files>] [-ShowActual]   (-ShowActual prints the actual value of passing cases too)
# Database access: ConnectionStrings:ConnString from the environment or the Event API user-secrets (Get-EventConnectionString.ps1); the password travels only in the SQLCMDPASSWORD
# environment variable of this process. Nothing secret is printed or written. DDL is never run.
# Fixtures: two fictional organisations "E2E Org P12 <tag> A/B", one Event Manager each (INSERTed by SQL), accounts <tag>.*@e2e.catholicconnect.local created through the API, one
# Ref_EventManagerDetails row (inserted and removed by this run); everything is removed by this run's own tag and the case E12-199 counts 0 rows left. No account is left for anyone to use.
# Not covered (documented): the Deny / Read Only right (does not exist on optionccom_ed: every active page is Read/Write), the last-Event-Manager refusal (the caller is always an
# Event Manager of the organisation, so through the API it cannot be reached: db-test-user-manage.sql proves it in the database), the browser page.
# Transport: curl.exe (Windows PowerShell 5.1 stops connecting to the https dev server after the first 403).
param([string]$BaseUrl = 'https://localhost:5085', [switch]$ShowActual, [string]$LogDir = '')

$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$settings = Get-Content (Join-Path $repo 'Source\Backend\src\Services\Event\CatholicConnect.Event.API\appsettings.Development.json') -Raw | ConvertFrom-Json
. (Join-Path $PSScriptRoot '..\Get-EventConnectionString.ps1')
$parts = @{}
foreach ($pair in (Get-EventConnectionString $repo).Split(';')) { if ($pair -match '^\s*([^=]+)=(.*)$') { $parts[$Matches[1].Trim().ToLower()] = $Matches[2].Trim() } }
$Server = $parts['server']; $Database = $parts['database']; $SqlUser = $parts['user id']; $env:SQLCMDPASSWORD = $parts['password']

#region Helpers
function Invoke-Sql([string]$query)
{
    $output = & sqlcmd -S $Server -U $SqlUser -d $Database -C -I -b -W -h -1 -s '|' -Q "SET NOCOUNT ON; $query"
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $output" }
    return $output
}
function Get-Scalar([string]$query) { $o = Invoke-Sql $query | Select-Object -Last 1; if ($null -eq $o) { return '' }; return "$o".Trim() }
function Cnt([string]$query) { return [int](Get-Scalar $query) }

# One HTTP call through curl.exe; returns the status, the parsed envelope, its message / data and the raw text.
function Invoke-Api([string]$method, [string]$controller, [string]$action, [string]$query, $body, [string]$token)
{
    $uri = "$BaseUrl/api/v1/$controller/$action"
    if ($query) { $uri = "${uri}?$query" }
    $out = [IO.Path]::GetTempFileName(); $temps = New-Object System.Collections.Generic.List[string]
    $curlArgs = @('-sk', '--max-time', '120', '-X', $method, '-o', $out, '-w', '%{http_code}|%{content_type}')
    if ($token) { $curlArgs += @('-H', "Authorization: Bearer $token") }
    $empty = [pscustomobject]@{ Status = 0; Raw = ''; Body = $null; Message = "transport error on $method $controller/${action}"; Data = $null }
    try
    {
        if ($null -ne $body)
        {
            $in = [IO.Path]::GetTempFileName(); $temps.Add($in)
            $json = if ($body -is [string]) { $body } else { $body | ConvertTo-Json -Compress -Depth 10 }
            [IO.File]::WriteAllText($in, $json, (New-Object Text.UTF8Encoding($false)))
            $curlArgs += @('-H', 'Content-Type: application/json', '--data-binary', "@$in")
        }
        $curlArgs += $uri
        $info = & curl.exe @curlArgs
        if ($LASTEXITCODE -ne 0) { $empty.Message = "$($empty.Message): curl exit $LASTEXITCODE"; return $empty }
        $status = [int]("$info".Split('|')[0])
        $bytes = [IO.File]::ReadAllBytes($out)
    }
    finally { Remove-Item $out -ErrorAction SilentlyContinue; foreach ($t in $temps) { Remove-Item $t -ErrorAction SilentlyContinue } }
    $raw = ''; $parsed = $null
    if ($bytes.Length -gt 0) { $raw = [Text.Encoding]::UTF8.GetString($bytes); try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = $status; Raw = $raw; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }) }
}
function Cal([string]$start, [string]$end, $type, [string]$token)
{
    $q = "startDate=$start&endDate=$end"
    if ($null -ne $type) { $q += "&eventTypeId=$type" }
    return Invoke-Api 'GET' 'Dashboard' 'GetCalendar' $q $null $token
}
function Names($r) { return @(@($r.Data) | Where-Object { $null -ne $_ } | ForEach-Object { $_.name }) }
function V($r, [string]$msg) { return ($r.Status -eq 400 -and (@($r.Body.errors | ForEach-Object { $_.message }) -ccontains $msg)) }
function VS($r) { return "$($r.Status) [$((@($r.Body.errors | ForEach-Object { $_.message })) -join '; ')]" }

function ConvertTo-Base64Url([byte[]]$bytes) { return [Convert]::ToBase64String($bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_') }
# A bearer token signed like the Event token generator signs it (HS256, ASCII key); the key is read from the Development settings into a variable and is never printed or written.
function New-ForgedToken([int]$userId, [string]$email, [int]$roleId, [int]$orgId, [string]$key = $settings.JWTSetting.SecurityKey, [int]$expireIn = 1800, [string]$alg = 'HS256')
{
    $now = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
    $payload = [ordered]@{ UserId = "$userId"; UserName = $email; Email = $email; FirstName = 'E2E'; LastName = 'Forged'; RoleId = "$roleId"; DioceseId = '0'; ParishId = "$orgId"; nbf = $now - 60; iat = $now - 60; exp = $now + $expireIn; iss = $settings.JWTSetting.Issuer; aud = $settings.JWTSetting.Audience }
    $signingInput = (ConvertTo-Base64Url ([Text.Encoding]::UTF8.GetBytes((([ordered]@{ alg = $alg; typ = 'JWT' }) | ConvertTo-Json -Compress)))) + '.' + (ConvertTo-Base64Url ([Text.Encoding]::UTF8.GetBytes(($payload | ConvertTo-Json -Compress))))
    if ($alg -eq 'none') { return $signingInput + '.' }
    $hmac = New-Object System.Security.Cryptography.HMACSHA256(, [Text.Encoding]::ASCII.GetBytes($key))
    return $signingInput + '.' + (ConvertTo-Base64Url ($hmac.ComputeHash([Text.Encoding]::ASCII.GetBytes($signingInput))))
}
function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}

$results = New-Object System.Collections.Generic.List[object]
function Add-Case([string]$id, [string]$case, [string]$expected, [string]$actual, [bool]$pass)
{
    $results.Add([pscustomobject]@{ Id = $id; Status = $(if ($pass) { 'Pass' } else { 'Fail' }); Case = $case; Expected = $expected; Actual = $actual })
}
#endregion

function Users([string]$query, [string]$token) { return Invoke-Api 'GET' 'User' 'GetUsers' $query $null $token }
function Mails($r) { return @(@($r.Data.items) | Where-Object { $null -ne $_ } | ForEach-Object { $_.email }) }
function Has([string]$text, [string]$secret) { return ($text.IndexOf($secret, [StringComparison]::Ordinal) -ge 0) }
function SignIn([string]$email, [string]$password) { return Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $email; password = $password } '' }

$tag = "e2e$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password
$passNew = New-Password
$passReset = New-Password
$mail = @{ admin = "$tag.admin$domain"; adminB = "$tag.adminb$domain"; member = "$tag.member$domain"; ann = "$tag.ann$domain"; bob = "$tag.bob$domain" }
$orgSel = "SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org P12 $tag %'"
$orgA = 0; $orgB = 0
$logDir = if ($LogDir) { $LogDir } else { Join-Path $repo 'Source\Backend\src\Services\Event\CatholicConnect.Event.API\serilogs' }
$started = Get-Date

try
{
    #region Pre-flight (read only)
    $missing = @(Invoke-Sql "SELECT n FROM (VALUES (N'Event.usp_User_Manage'), (N'Event.fn_OrganizationStaff'), (N'dbo.UserDetails'), (N'dbo.Organizations'), (N'dbo.Ref_EventManagerDetails'), (N'dbo.usp_Password_Encrypt')) AS v(n) WHERE OBJECT_ID(n) IS NULL")
    if ($missing.Count -gt 0) { throw "STOP: objects missing on $Database (script 130 not applied?): $($missing -join ', ')" }
    $apiUp = Invoke-Api 'GET' 'User' 'GetUsers' '' $null ''
    if ($apiUp.Status -ne 401) { throw "STOP: the API at $BaseUrl does not answer 401 to an anonymous GetUsers (got $($apiUp.Status)): is it a build with the User controller?" }
    #endregion

    #region Setup: two organisations, one Event Manager each (SQL, as the sign-in of script 104 reads them)
    $setup = @"
DECLARE @pm varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pm OUTPUT;
INSERT INTO dbo.Organizations (OrganizationName, IsEMSAccess, IsDMSAccess, DMSStartDate, DMSEndDate) VALUES ('E2E Org P12 $tag A', 1, 0, DATEADD(day, -1, CAST(GETDATE() AS date)), DATEADD(day, 30, CAST(GETDATE() AS date)));
DECLARE @A int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Organizations (OrganizationName, IsEMSAccess, IsDMSAccess, DMSStartDate, DMSEndDate) VALUES ('E2E Org P12 $tag B', 1, 0, DATEADD(day, -1, CAST(GETDATE() AS date)), DATEADD(day, 30, CAST(GETDATE() AS date)));
DECLARE @B int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, CreatedDate, CreatedBy, IsEMSAccess, EMSRoleId, IsDeleted) VALUES
 (@A, 0, 'E2E', 'Admin',  '$($mail.admin)',  @pm, GETDATE(), 0, 1, 2, 0),
 (@B, 0, 'E2E', 'AdminB', '$($mail.adminB)', @pm, GETDATE(), 0, 1, 2, 0);
SELECT CAST(@A AS varchar(12)) + '|' + CAST(@B AS varchar(12));
"@
    $ids = (Invoke-Sql $setup | Select-Object -Last 1).Split('|')
    $orgA = [int]$ids[0]; $orgB = [int]$ids[1]
    $adminToken = (SignIn $mail.admin $passAdmin).Data.token
    $adminBToken = (SignIn $mail.adminB $passAdmin).Data.token
    $adminId = Cnt "SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.admin)'"
    $adminBId = Cnt "SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.adminB)'"
    Add-Case 'E12-00' 'Setup: two organisations with one Event Manager each, inserted by SQL; both sign in' 'two tokens' "tokens=$([bool]$adminToken)/$([bool]$adminBToken) org=$orgA,$orgB" ($adminToken -and $adminBToken -and $orgA -gt 0 -and $orgB -gt 0)
    $refBefore = Cnt "SELECT COUNT(*) FROM dbo.Ref_EventManagerDetails"
    function Row([string]$email) { return Get-Scalar "SELECT CAST(OrgId AS varchar(12)) + '|' + CAST(ISNULL(IsEMSAccess, 9) AS varchar(2)) + '|' + CAST(ISNULL(EMSRoleId, 9) AS varchar(2)) + '|' + CAST(ISNULL(IsDMSAccess, 9) AS varchar(2)) + '|' + CAST(ISNULL(DMSRoleId, 9) AS varchar(2)) + '|' + CAST(ISNULL(IsDeleted, 9) AS varchar(2)) + '|' + CAST(CreatedBy AS varchar(12)) + '|' + FirstName + '|' + ISNULL(LastName, '') + '|' + ISNULL(PhoneNumber, '') FROM dbo.UserDetails WHERE Email = '$email'" }
    $rowB0 = Row $mail.adminB
    #endregion

    #region Anonymous and forged tokens, every endpoint
    $calls = @(
        (Invoke-Api 'GET' 'User' 'GetUsers' '' $null ''), (Invoke-Api 'GET' 'User' 'GetUserById' 'id=1' $null ''),
        (Invoke-Api 'POST' 'User' 'SaveUser' '' @{ firstName = 'X'; email = 'x@e2e.catholicconnect.local'; password = $passNew } ''),
        (Invoke-Api 'PUT' 'User' 'UpdateUser' 'id=1' @{ firstName = 'X' } ''), (Invoke-Api 'PUT' 'User' 'SetUserPassword' 'id=1' @{ password = $passNew } ''),
        (Invoke-Api 'DELETE' 'User' 'DeleteUser' 'id=1' $null ''))
    Add-Case 'E12-01' 'All six User endpoints without a token' '401 x6' (($calls | ForEach-Object { $_.Status }) -join ' ') (@($calls | Where-Object { $_.Status -ne 401 }).Count -eq 0)
    $forged = [ordered]@{
        'other key' = (New-ForgedToken $adminId $mail.admin 2 $orgA 'a-completely-different-signing-key-0123456789')
        'expired'   = (New-ForgedToken $adminId $mail.admin 2 $orgA $settings.JWTSetting.SecurityKey -3600)
        'alg none'  = (New-ForgedToken $adminId $mail.admin 2 $orgA $settings.JWTSetting.SecurityKey 1800 'none')
        'garbage'   = 'not.a.jwt'
    }
    $fs = foreach ($k in $forged.Keys) { "$k=$((Users '' $forged[$k]).Status)" }
    Add-Case 'E12-02' 'GetUsers with a token signed with another key, an expired token, an unsigned token and garbage' '401 x4' ($fs -join ' ') (@($fs | Where-Object { $_ -notlike '*=401' }).Count -eq 0)
    #endregion

    #region List of a fresh organisation
    $l0 = Users '' $adminToken
    Add-Case 'E12-10' 'The list of organisation A holds the Event Manager only, with the paged envelope and no password field' '200 Data Retrieved Successfully.; 1 row; totalCount 1; no password key' "$($l0.Status) $($l0.Message); $(@($l0.Data.items).Count) rows; total $($l0.Data.totalCount); $($l0.Raw.ToLower().Contains('password'))" ($l0.Status -eq 200 -and $l0.Message -ceq 'Data Retrieved Successfully.' -and @($l0.Data.items).Count -eq 1 -and $l0.Data.totalCount -eq 1 -and $l0.Data.items[0].isCurrentUser -eq $true -and $l0.Data.items[0].isHomeOrganization -eq $true -and -not $l0.Raw.ToLower().Contains('password'))
    #endregion

    #region Create
    $c1 = Invoke-Api 'POST' 'User' 'SaveUser' '' @{ firstName = 'Ann-Marie'; lastName = "O'Brien Jr."; phone = '+91 (98765) 432-10'; email = $mail.ann; password = $passNew } $adminToken
    $annId = [int]$c1.Data
    Add-Case 'E12-20' 'Add a user: 201, "Saved Successfully.", the new id; the password is not in the answer' '201; Saved Successfully.; id > 0' "$($c1.Status) $($c1.Message); $annId" ($c1.Status -eq 201 -and $c1.Message -ceq 'Saved Successfully.' -and $annId -gt 0 -and -not (Has $c1.Raw $passNew))
    $ra = Row $mail.ann
    Add-Case 'E12-21' 'The row: OrgId of the caller (not a value of the request), IsEMSAccess 1, EMSRoleId 2, IsDMSAccess 0, DMSRoleId 0, not deleted, CreatedBy the caller, the names and the phone as sent' "$orgA|1|2|0|0|0|$adminId|Ann-Marie|O'Brien Jr.|+91 (98765) 432-10" $ra ($ra -ceq "$orgA|1|2|0|0|0|$adminId|Ann-Marie|O'Brien Jr.|+91 (98765) 432-10")
    $stored = Get-Scalar "SELECT CAST(CASE WHEN PasswordEncrypted IS NOT NULL AND dbo.fn_PasswordMatches(PasswordEncrypted, N'$passNew') = 1 AND Password IS NULL THEN 1 ELSE 0 END AS varchar(2)) FROM dbo.UserDetails WHERE Email = '$($mail.ann)'"
    $si = SignIn $mail.ann $passNew
    Add-Case 'E12-22' 'The password is stored encrypted (dbo.fn_PasswordMatches) and the new user signs in to the Event portal with it' 'stored 1; sign-in 200 with a token' "stored $stored; $($si.Status) token=$([bool]$si.Data.token)" ($stored -eq '1' -and $si.Status -eq 200 -and [bool]$si.Data.token)
    $dup1 = Invoke-Api 'POST' 'User' 'SaveUser' '' @{ firstName = 'Ann'; email = $mail.ann; password = $passNew } $adminToken
    $dup2 = Invoke-Api 'POST' 'User' 'SaveUser' '' @{ firstName = 'Ann'; email = $mail.ann.ToUpper(); password = $passNew } $adminToken
    Add-Case 'E12-23' 'The same e-mail again, in the same and in another letter case: 409 with the message, no second row' '409 x2 "An Account With This Email Already Exists."; 1 row' "$($dup1.Status) $($dup1.Message) | $($dup2.Status) $($dup2.Message); rows $(Cnt "SELECT COUNT(*) FROM dbo.UserDetails WHERE Email = '$($mail.ann)'")" ($dup1.Status -eq 409 -and $dup2.Status -eq 409 -and $dup1.Message -ceq 'An Account With This Email Already Exists.' -and $dup2.Message -ceq $dup1.Message -and (Cnt "SELECT COUNT(*) FROM dbo.UserDetails WHERE Email = '$($mail.ann)'") -eq 1)
    $dup3 = Invoke-Api 'POST' 'User' 'SaveUser' '' @{ firstName = 'Hijack'; lastName = 'Try'; email = $mail.adminB; password = $passNew } $adminToken
    $rowB1 = Row $mail.adminB
    $sib = SignIn $mail.adminB $passAdmin
    Add-Case 'E12-24' 'The e-mail of an account of ANOTHER organisation: 409, the account is not taken over (same organisation, name, flags and password as before)' '409 "An Account With This Email Already Exists."; row unchanged; its owner still signs in' "$($dup3.Status) $($dup3.Message); same=$($rowB1 -ceq $rowB0); owner sign-in $($sib.Status)" ($dup3.Status -eq 409 -and $dup3.Message -ceq 'An Account With This Email Already Exists.' -and $rowB1 -ceq $rowB0 -and $sib.Status -eq 200)
    $mailBody = @{ firstName = 'Bob'; lastName = 'Stone'; phone = ''; email = $mail.bob; password = $passNew }
    $c2 = Invoke-Api 'POST' 'User' 'SaveUser' '' $mailBody $adminToken
    $bobId = [int]$c2.Data
    $rb = Row $mail.bob
    Add-Case 'E12-25' 'A user with no phone is saved (the phone is optional, the last name is required); the row holds NULL, not text' '201; phone empty' "$($c2.Status); $rb" ($c2.Status -eq 201 -and $rb -ceq "$orgA|1|2|0|0|0|$adminId|Bob|Stone|")
    $spoof = Invoke-Api 'POST' 'User' 'SaveUser' '' '{"firstName":"Spoof","lastName":"Spoof","email":"SPOOFMAIL","password":"PASSWORD","orgId":999999,"parishId":999999,"roleId":1,"isDMSAccess":true,"isEMSAccess":false,"eMSRoleId":9,"createdBy":1,"isDeleted":true}'.Replace('SPOOFMAIL', "$tag.spoof$domain").Replace('PASSWORD', $passNew) $adminToken
    $rs = Row "$tag.spoof$domain"
    Add-Case 'E12-26' 'Extra fields in the body (organisation, role, access flags, creator, IsDeleted) are ignored: the row is the organiser of the caller''s organisation' "201; row $orgA|1|2|0|0|0|$adminId" "$($spoof.Status); $rs" ($spoof.Status -eq 201 -and $rs -ceq "$orgA|1|2|0|0|0|$adminId|Spoof||")
    #endregion

    #region Validation (400, nothing saved)
    $rowsBefore = Cnt "SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain'"
    function Bad([string]$name, $body, [string]$message)
    {
        $r = Invoke-Api 'POST' 'User' 'SaveUser' '' $body $adminToken
        return [pscustomobject]@{ Name = $name; Pass = (V $r $message); Actual = (VS $r) }
    }
    function Good() { return @{ firstName = 'Val'; lastName = 'Idator'; phone = '9876543210'; email = "$tag.val$domain"; password = $passNew } }
    function With([string]$key, $value) { $b = Good; $b[$key] = $value; return $b }
    $bad = @(
        (Bad 'first name empty' (With 'firstName' '') 'First Name Is Required And Must Be At Most 50 Characters.'),
        (Bad 'first name 51' (With 'firstName' ('a' * 51)) 'First Name Is Required And Must Be At Most 50 Characters.'),
        (Bad 'first name digits' (With 'firstName' 'Ann2') 'Names Can Contain Letters, Spaces, Apostrophes, Hyphens And Dots Only.'),
        (Bad 'last name empty' (With 'lastName' '') 'Last Name Is Required And Must Be At Most 50 Characters.'),
        (Bad 'last name 51' (With 'lastName' ('b' * 51)) 'Last Name Is Required And Must Be At Most 50 Characters.'),
        (Bad 'last name symbol' (With 'lastName' 'Lee@') 'Names Can Contain Letters, Spaces, Apostrophes, Hyphens And Dots Only.'),
        (Bad 'email empty' (With 'email' '') 'Email Must Be A Valid Email Address Of At Most 50 Characters.'),
        (Bad 'email no at' (With 'email' 'not-an-email') 'Email Must Be A Valid Email Address Of At Most 50 Characters.'),
        (Bad 'email 51' (With 'email' (('c' * 39) + '@example.com')) 'Email Must Be A Valid Email Address Of At Most 50 Characters.'),
        (Bad 'phone 9 digits' (With 'phone' '987654321') 'Phone Number Must Have 10 To 15 Digits.'),
        (Bad 'phone 16 digits' (With 'phone' '9876543210123456') 'Phone Number Must Have 10 To 15 Digits.'),
        (Bad 'phone letters' (With 'phone' '98765x43210') 'Phone Number Must Have 10 To 15 Digits.'),
        (Bad 'password empty' (With 'password' '') 'Password Is Required.'),
        (Bad 'password 7' (With 'password' 'Abc1!ef') 'Password Must Be At Least 8 Characters.'),
        (Bad 'password 41' (With 'password' ('Abc1!' + ('x' * 36))) 'Password Must Be At Most 40 Characters.'),
        (Bad 'password no upper' (With 'password' 'abcdef1!x') 'Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.'),
        (Bad 'password no lower' (With 'password' 'ABCDEF1!X') 'Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.'),
        (Bad 'password no digit' (With 'password' 'Abcdefg!x') 'Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.'),
        (Bad 'password no special' (With 'password' 'Abcdefg1x') 'Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.'))
    $badFailed = @($bad | Where-Object { -not $_.Pass })
    $rowsAfter = Cnt "SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain'"
    Add-Case 'E12-30' 'Add: 19 invalid bodies (first name, last name, e-mail, phone, password rules) each answer 400 with the exact message of the rule; no row is written' '19 x 400 with the message; rows unchanged' "failed: $(($badFailed | ForEach-Object { "$($_.Name) -> $($_.Actual)" }) -join '; '); rows $rowsBefore -> $rowsAfter" ($badFailed.Count -eq 0 -and $rowsBefore -eq $rowsAfter)
    $upd400 = Invoke-Api 'PUT' 'User' 'UpdateUser' "id=$annId" @{ firstName = ''; phone = '12' } $adminToken
    $pw400 = Invoke-Api 'PUT' 'User' 'SetUserPassword' "id=$annId" @{ password = 'weakpass' } $adminToken
    $pw400b = Invoke-Api 'PUT' 'User' 'SetUserPassword' "id=$annId" @{ password = '' } $adminToken
    Add-Case 'E12-31' 'Update with an empty first name and a short phone, and Set Password with a weak and an empty password: 400 with the rule messages' '400 x3' "$($upd400.Status) [$($upd400.Message)] $(VS $pw400) $(VS $pw400b)" ($upd400.Status -eq 400 -and (V $pw400 'Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.') -and (V $pw400b 'Password Is Required.'))
    $paging = @((Users 'pageNumber=0' $adminToken), (Users 'pageSize=0' $adminToken), (Users 'pageSize=101' $adminToken), (Users 'sortBy=a;drop' $adminToken))
    Add-Case 'E12-32' 'List: page 0, page size 0, page size 101 and a sort column with a semicolon answer 400' '400 x4' (($paging | ForEach-Object { $_.Status }) -join ' ') (@($paging | Where-Object { $_.Status -ne 400 }).Count -eq 0)
    $ids = @((Invoke-Api 'GET' 'User' 'GetUserById' 'id=0' $null $adminToken), (Invoke-Api 'GET' 'User' 'GetUserById' 'id=-5' $null $adminToken),
        (Invoke-Api 'PUT' 'User' 'UpdateUser' 'id=0' @{ firstName = 'Ok'; lastName = 'Ok' } $adminToken), (Invoke-Api 'PUT' 'User' 'SetUserPassword' 'id=-1' @{ password = $passReset } $adminToken), (Invoke-Api 'DELETE' 'User' 'DeleteUser' 'id=0' $null $adminToken))
    Add-Case 'E12-33' 'An id below 1 (0 or negative) on GetUserById, UpdateUser, SetUserPassword and DeleteUser answers 400 "User Is Invalid."' '400 x5 with the message' (($ids | ForEach-Object { "$($_.Status) $($_.Message)" }) -join ' | ') (@($ids | Where-Object { $_.Status -ne 400 -or $_.Message -cne 'User Is Invalid.' }).Count -eq 0)
    #endregion

    #region Read, update, set password
    $g = Invoke-Api 'GET' 'User' 'GetUserById' "id=$annId" $null $adminToken
    $gKeys = @($g.Data.PSObject.Properties | ForEach-Object { $_.Name }) -join ','
    Add-Case 'E12-40' 'GetUserById of a user of the organisation: the fields of the form, no password' '200; userId,firstName,lastName,email,phone,isHomeOrganization,isCurrentUser,createdDate' "$($g.Status) $($g.Message); $gKeys" ($g.Status -eq 200 -and $gKeys -ceq 'userId,firstName,lastName,email,phone,isHomeOrganization,isCurrentUser,createdDate' -and $g.Data.email -ceq $mail.ann -and $g.Data.isCurrentUser -eq $false -and -not $g.Raw.ToLower().Contains('password'))
    $gb = Invoke-Api 'GET' 'User' 'GetUserById' "id=$adminBId" $null $adminToken
    $gn = Invoke-Api 'GET' 'User' 'GetUserById' 'id=2147483647' $null $adminToken
    Add-Case 'E12-41' 'GetUserById of a user of another organisation, and of an id that does not exist: 404 "No Record Found." (never the data)' '404 x2' "$($gb.Status) $($gb.Message) | $($gn.Status) $($gn.Message)" ($gb.Status -eq 404 -and $gn.Status -eq 404 -and $gb.Message -ceq 'No Record Found.' -and $null -eq $gb.Data)
    $u1 = Invoke-Api 'PUT' 'User' 'UpdateUser' "id=$annId" @{ firstName = 'Anne'; lastName = 'Lee-Smith'; phone = '9876500000' } $adminToken
    $g2 = Invoke-Api 'GET' 'User' 'GetUserById' "id=$annId" $null $adminToken
    Add-Case 'E12-42' 'Update the name and the phone: 200 "Updated Successfully."; read back; the e-mail and the organisation are unchanged' '200; Anne|Lee-Smith|9876500000; same e-mail' "$($u1.Status) $($u1.Message); $($g2.Data.firstName)|$($g2.Data.lastName)|$($g2.Data.phone) $($g2.Data.email)" ($u1.Status -eq 200 -and $u1.Message -ceq 'Updated Successfully.' -and $g2.Data.firstName -ceq 'Anne' -and $g2.Data.lastName -ceq 'Lee-Smith' -and $g2.Data.phone -ceq '9876500000' -and $g2.Data.email -ceq $mail.ann -and (Row $mail.ann).StartsWith("$orgA|1|2|0|0|0|"))
    $u2 = Invoke-Api 'PUT' 'User' 'UpdateUser' "id=$annId" '{"firstName":"Anne","lastName":"Lee-Smith","phone":"9876500000","email":"changed@e2e.catholicconnect.local","orgId":999999}' $adminToken
    Add-Case 'E12-43' 'An e-mail or organisation in an update body is ignored (the e-mail never changes)' '200; e-mail unchanged' "$($u2.Status); $((Row $mail.ann)) / $(Get-Scalar "SELECT Email FROM dbo.UserDetails WHERE UserId = $annId")" ($u2.Status -eq 200 -and (Get-Scalar "SELECT Email FROM dbo.UserDetails WHERE UserId = $annId") -ceq $mail.ann)
    $ub = Invoke-Api 'PUT' 'User' 'UpdateUser' "id=$adminBId" @{ firstName = 'Hacked'; lastName = 'Hacked' } $adminToken
    Add-Case 'E12-44' 'Update of a user of another organisation: 404 and its row is unchanged' '404; row unchanged' "$($ub.Status) $($ub.Message); same=$((Row $mail.adminB) -ceq $rowB0)" ($ub.Status -eq 404 -and (Row $mail.adminB) -ceq $rowB0)
    $p1 = Invoke-Api 'PUT' 'User' 'SetUserPassword' "id=$annId" @{ password = $passReset } $adminToken
    $oldIn = SignIn $mail.ann $passNew
    $newIn = SignIn $mail.ann $passReset
    Add-Case 'E12-45' 'Set Password: 200 "Password Changed Successfully."; the old password no longer signs in, the new one does; the password is not in the answer' '200; old 401; new 200' "$($p1.Status) $($p1.Message); old $($oldIn.Status); new $($newIn.Status)" ($p1.Status -eq 200 -and $p1.Message -ceq 'Password Changed Successfully.' -and $oldIn.Status -eq 401 -and $newIn.Status -eq 200 -and -not (Has $p1.Raw $passReset))
    $pb = Invoke-Api 'PUT' 'User' 'SetUserPassword' "id=$adminBId" @{ password = $passReset } $adminToken
    $stillB = SignIn $mail.adminB $passAdmin
    $hijack = SignIn $mail.adminB $passReset
    Add-Case 'E12-46' 'Set Password of a user of another organisation: 404; its owner still signs in with the old password and the new one does not work' '404; owner 200; new password 401' "$($pb.Status); owner $($stillB.Status); new $($hijack.Status)" ($pb.Status -eq 404 -and $stillB.Status -eq 200 -and $hijack.Status -eq 401)
    #endregion

    #region List: search, sort, paging, isolation
    $ls = Users "search=$tag.ann&pageSize=10" $adminToken
    $lAll = Users 'pageSize=100&sortBy=email&sortDescending=true' $adminToken
    $sorted = @(Mails $lAll)
    $expect = @($sorted | Sort-Object -Descending { $_.ToLower() })
    $p1l = Users 'pageNumber=1&pageSize=2&sortBy=email' $adminToken
    $p2l = Users 'pageNumber=2&pageSize=2&sortBy=email' $adminToken
    $p9 = Users 'pageNumber=9&pageSize=2' $adminToken
    $lb = Users '' $adminBToken
    Add-Case 'E12-50' 'Search (prefix on the e-mail), sort by e-mail descending, paging (2 per page, total count in the same call, a page past the end is empty), and organisation B sees only its own Event Manager' 'search: ann only; descending order; page 1 and 2 of 4 users; page 9 empty with total 4; B: 1 row' "search $((Mails $ls) -join ','); sorted=$($sorted -join ',') expected=$($expect -join ','); p1 $((Mails $p1l).Count)/$($p1l.Data.totalCount) p2 $((Mails $p2l).Count); p9 $(@($p9.Data.items).Count)/$($p9.Data.totalCount); B $((Mails $lb) -join ',')" (@(Mails $ls).Count -eq 1 -and @(Mails $ls)[0] -ceq $mail.ann -and ($sorted -join '|') -ceq ($expect -join '|') -and $sorted.Count -eq 4 -and (Mails $p1l).Count -eq 2 -and (Mails $p2l).Count -eq 2 -and $p1l.Data.totalCount -eq 4 -and @($p9.Data.items).Count -eq 0 -and $p9.Data.totalCount -eq 4 -and @(Mails $lb).Count -eq 1 -and @(Mails $lb)[0] -ceq $mail.adminB)
    #endregion

    #region A member through Ref_EventManagerDetails: listed, read only
    Invoke-Sql "INSERT INTO dbo.Ref_EventManagerDetails (UserId, OrgId, IsEMSAccess, EMSRoleId) VALUES ($adminBId, $orgA, 1, 2)" | Out-Null
    $lm = Users 'pageSize=100' $adminToken
    $member = @($lm.Data.items | Where-Object { $_.email -ceq $mail.adminB })[0]
    $mu = Invoke-Api 'PUT' 'User' 'UpdateUser' "id=$adminBId" @{ firstName = 'Hacked'; lastName = 'Hacked' } $adminToken
    $mp = Invoke-Api 'PUT' 'User' 'SetUserPassword' "id=$adminBId" @{ password = $passReset } $adminToken
    $md = Invoke-Api 'DELETE' 'User' 'DeleteUser' "id=$adminBId" $null $adminToken
    $mg = Invoke-Api 'GET' 'User' 'GetUserById' "id=$adminBId" $null $adminToken
    Add-Case 'E12-55' 'A user who belongs to organisation A through a Ref_EventManagerDetails row (the sign-in of script 104 honours it) is listed with isHomeOrganization false; update, set password and delete answer 403 and change nothing; the form can read it' 'listed; 403 x3 "This User Belongs To Another Organization And Cannot Be Changed Here."; 200 read; row unchanged; its owner still signs in' "member=$([bool]$member) home=$($member.isHomeOrganization); $($mu.Status) $($mp.Status) $($md.Status); get $($mg.Status); same=$((Row $mail.adminB) -ceq $rowB0); owner $((SignIn $mail.adminB $passAdmin).Status)" ($member -and $member.isHomeOrganization -eq $false -and $mu.Status -eq 403 -and $mp.Status -eq 403 -and $md.Status -eq 403 -and $mu.Message -ceq 'This User Belongs To Another Organization And Cannot Be Changed Here.' -and $mg.Status -eq 200 -and $mg.Data.isHomeOrganization -eq $false -and (Row $mail.adminB) -ceq $rowB0 -and (SignIn $mail.adminB $passAdmin).Status -eq 200)
    Invoke-Sql "DELETE FROM dbo.Ref_EventManagerDetails WHERE UserId = $adminBId AND OrgId = $orgA" | Out-Null
    $gone = Users 'pageSize=100' $adminToken
    Add-Case 'E12-56' 'Without the membership row the user of the other organisation is no longer listed in A and GetUserById answers 404' 'not listed; 404' "listed=$(@(Mails $gone) -contains $mail.adminB); $((Invoke-Api 'GET' 'User' 'GetUserById' "id=$adminBId" $null $adminToken).Status)" (@(Mails $gone) -notcontains $mail.adminB -and (Invoke-Api 'GET' 'User' 'GetUserById' "id=$adminBId" $null $adminToken).Status -eq 404)
    #endregion

    #region Delete
    $self = Invoke-Api 'DELETE' 'User' 'DeleteUser' "id=$adminId" $null $adminToken
    Add-Case 'E12-60' 'The caller cannot delete himself: 409 "You Cannot Delete Your Own Account."; he is not deleted and still signs in' '409; row not deleted; sign-in 200' "$($self.Status) $($self.Message); $((Row $mail.admin).Split('|')[5]); $((SignIn $mail.admin $passAdmin).Status)" ($self.Status -eq 409 -and $self.Message -ceq 'You Cannot Delete Your Own Account.' -and (Row $mail.admin).Split('|')[5] -eq '0' -and (SignIn $mail.admin $passAdmin).Status -eq 200)
    $db = Invoke-Api 'DELETE' 'User' 'DeleteUser' "id=$adminBId" $null $adminToken
    Add-Case 'E12-61' 'Delete of a user of another organisation: 404, nothing deleted' '404; row unchanged' "$($db.Status) $($db.Message); same=$((Row $mail.adminB) -ceq $rowB0)" ($db.Status -eq 404 -and (Row $mail.adminB) -ceq $rowB0)
    $d1 = Invoke-Api 'DELETE' 'User' 'DeleteUser' "id=$bobId" $null $adminToken
    $d1row = Row $mail.bob
    $d1in = SignIn $mail.bob $passNew
    $d1list = Users 'pageSize=100' $adminToken
    $d1get = Invoke-Api 'GET' 'User' 'GetUserById' "id=$bobId" $null $adminToken
    Add-Case 'E12-62' 'Delete a user: 200 "Deleted Successfully."; soft delete (IsDeleted 1, the row stays); he no longer signs in, is no longer listed and GetUserById answers 404' '200; IsDeleted 1; sign-in 401; not listed; 404' "$($d1.Status) $($d1.Message); deleted=$($d1row.Split('|')[5]); sign-in $($d1in.Status); listed=$(@(Mails $d1list) -contains $mail.bob); get $($d1get.Status)" ($d1.Status -eq 200 -and $d1.Message -ceq 'Deleted Successfully.' -and $d1row.Split('|')[5] -eq '1' -and $d1in.Status -eq 401 -and @(Mails $d1list) -notcontains $mail.bob -and $d1get.Status -eq 404)
    $d2 = Invoke-Api 'DELETE' 'User' 'DeleteUser' "id=$bobId" $null $adminToken
    Add-Case 'E12-63' 'Delete of an already deleted user: 404 "No Record Found."' '404' "$($d2.Status) $($d2.Message)" ($d2.Status -eq 404 -and $d2.Message -ceq 'No Record Found.')
    $dd = Invoke-Api 'POST' 'User' 'SaveUser' '' $mailBody $adminToken
    Add-Case 'E12-64' 'Add with the e-mail of a deleted account: 409 "A Removed Account Uses This Email. Contact Support To Restore It."; no new row' '409; 1 row for the e-mail' "$($dd.Status) $($dd.Message); rows $(Cnt "SELECT COUNT(*) FROM dbo.UserDetails WHERE Email = '$($mail.bob)'")" ($dd.Status -eq 409 -and $dd.Message -ceq 'A Removed Account Uses This Email. Contact Support To Restore It.' -and (Cnt "SELECT COUNT(*) FROM dbo.UserDetails WHERE Email = '$($mail.bob)'") -eq 1)
    $pd = Invoke-Api 'PUT' 'User' 'SetUserPassword' "id=$bobId" @{ password = $passReset } $adminToken
    Add-Case 'E12-65' 'Set Password of a deleted user: 404' '404' "$($pd.Status)" ($pd.Status -eq 404)
    #endregion

    #region Isolation of the rest, side effects and logs
    Add-Case 'E12-70' 'No Ref_EventManagerDetails row was created or changed by the API (the count is the one before the run)' "$refBefore rows" "$(Cnt 'SELECT COUNT(*) FROM dbo.Ref_EventManagerDetails') rows" ((Cnt 'SELECT COUNT(*) FROM dbo.Ref_EventManagerDetails') -eq $refBefore)
    $leak = @()
    if (Test-Path $logDir)
    {
        foreach ($f in (Get-ChildItem $logDir -Filter '*.log' | Where-Object { $_.LastWriteTime -ge $started.AddMinutes(-1) }))
        {
            $text = try { (New-Object IO.StreamReader($f.FullName, $true)).ReadToEnd() } catch { try { [IO.File]::ReadAllText($f.FullName) } catch { '' } }
            foreach ($p in @($passAdmin, $passNew, $passReset)) { if (Has $text $p) { $leak += "$($f.Name) holds a password" } }
        }
    }
    Add-Case 'E12-71' 'No password typed in this run (the first password of an add, a Set Password, the sign-ins) appears in the API log files written during the run' 'no match' "$(if ($leak.Count -eq 0) { 'no match' } else { $leak -join '; ' })" ($leak.Count -eq 0)
    #endregion
}
catch
{
    Add-Case 'E12-ERR' 'The script stopped on an error' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false
}
finally
{
    #region Cleanup: rows by this run's own organisations and e-mails
    $left = '?'
    try
    {
        $cleanup = @"
DELETE FROM dbo.Ref_EventManagerDetails WHERE OrgId IN ($orgSel);
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org P12 $tag %';
SELECT CAST((SELECT COUNT(*) FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org P12 $tag %') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain') + (SELECT COUNT(*) FROM dbo.Ref_EventManagerDetails WHERE OrgId IN ($orgSel)) AS varchar(12));
"@
        $left = Get-Scalar $cleanup
    }
    catch { $left = "cleanup failed: $($_.Exception.Message)" }
    Add-Case 'E12-199' 'Cleanup: the test organisations, accounts (also the ones the API created and the soft-deleted ones) and membership rows are removed and no row of this run is left' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

foreach ($c in $results) { if ($c.Status -eq 'Pass') { "{0,-8} Pass  {1}" -f $c.Id, $c.Case; if ($ShowActual) { "           actual:   $($c.Actual)" } } else { "{0,-8} {1}  {2}`n           expected: {3}`n           actual:   {4}" -f $c.Id, $c.Status, $c.Case, $c.Expected, $c.Actual } }
$failed = @($results | Where-Object { $_.Status -eq 'Fail' }).Count
"Base URL: $BaseUrl    Tag: $tag    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
