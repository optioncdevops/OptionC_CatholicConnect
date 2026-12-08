<#
End-to-end check of Job Portal phase JP0b (password sign-in, lockout, forgot / reset password) against a running JobPortal API and the development database
optionccom_parish.

What it proves (cases E0B-01 to E0B-16 of .claude/phases/JobPortal/phase-0b-password-sign-in/TEST.md):
  the validators; a right password signs in with the launch answer (no CFR values, no password) and the token works; a wrong password, an unknown e-mail and a
  locked parish-site user get the same 401 text; five wrong passwords lock the e-mail and then even the right password is refused; ForgotPassword answers the
  same text for a known and an unknown e-mail and stores only a token hash for the known one; ResetPassword refuses a weak password, an unknown token, an
  expired token and a used token, and a valid token sets the new password (the old one stops working) and removes the lockout.
The plain reset token is only mailed (mail is off; in Development the link is logged), so the reset cases insert a token whose SHA-256 the script knows.

Needs: the API running and, in this shell, the connection string in $env:ConnectionStrings__ConnString (the same value the API uses; never written to a file).
Test rows use e-mails at example.invalid and are removed at the end, also after a failure.
Usage: pwsh -File e2e-phase0b.ps1 [-BaseUrl http://localhost:5090]   (through the gateway: -BaseUrl http://localhost:5080/job-portal)
#>
param([string]$BaseUrl = 'http://localhost:5090')
$ErrorActionPreference = 'Stop'
if (-not $env:ConnectionStrings__ConnString) { throw 'Set $env:ConnectionStrings__ConnString to the development connection string first.' }
$builder = New-Object System.Data.SqlClient.SqlConnectionStringBuilder($env:ConnectionStrings__ConnString)
if ($builder.InitialCatalog -ne 'optionccom_parish') { throw "The connection string points at $($builder.InitialCatalog), not optionccom_parish." }

function Invoke-Sql([string]$sql) {
    $connection = New-Object System.Data.SqlClient.SqlConnection($env:ConnectionStrings__ConnString)
    $connection.Open()
    try {
        $command = $connection.CreateCommand(); $command.CommandText = $sql
        $table = New-Object System.Data.DataTable; $table.Load($command.ExecuteReader()); return ,$table
    } finally { $connection.Close() }
}

function Invoke-Api([string]$method, [string]$path, [string]$token, [string]$body) {
    $headers = @{}; if ($token) { $headers.Authorization = "Bearer $token" }
    $request = @{ Method = $method; Uri = "$BaseUrl/api/v1/$path"; Headers = $headers; UseBasicParsing = $true }
    if ($body) { $request.Body = $body; $request.ContentType = 'application/json' }
    try {
        $r = Invoke-WebRequest @request
        return @{ Status = [int]$r.StatusCode; Text = $r.Content; Body = ($r.Content | ConvertFrom-Json) }
    } catch {
        $response = $_.Exception.Response; if (-not $response) { throw }
        $text = (New-Object IO.StreamReader($response.GetResponseStream())).ReadToEnd()
        return @{ Status = [int]$response.StatusCode; Text = $text; Body = $(if ($text) { $text | ConvertFrom-Json } else { $null }) }
    }
}

function Get-Sha256Hex([string]$value) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try { -join ($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($value)) | ForEach-Object { $_.ToString('x2') }) } finally { $sha.Dispose() }
}

function SignIn([string]$email, [string]$password) { Invoke-Api POST 'Authentication/SignIn' $null (@{ email = $email; password = $password } | ConvertTo-Json -Compress) }

$results = New-Object System.Collections.Generic.List[object]
function Check([string]$id, [string]$case, [bool]$pass, [string]$actual) {
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Status = $(if ($pass) { 'Pass' } else { 'Fail' }); Actual = $actual })
}

$email = 'jp0b-e2e@example.invalid'; $lockedUser = 'jp0b-e2e-locked@example.invalid'; $nobody = 'jp0b-e2e-nobody@example.invalid'
$oldPassword = 'E2e#Pass1'; $newPassword = 'E2e#Pass22'
$failedText = 'The e-mail or password is incorrect.'; $lockText = 'Too many attempts. Try again in 15 minutes.'
$neutralText = 'If the e-mail belongs to an account with a password, a reset link has been sent.'; $invalidLink = 'The reset link is invalid or has expired.'
$hashes = "LOWER(CONVERT(char(64), HASHBYTES('SHA2_256', N'$email'), 2)), LOWER(CONVERT(char(64), HASHBYTES('SHA2_256', N'$lockedUser'), 2)), LOWER(CONVERT(char(64), HASHBYTES('SHA2_256', N'$nobody'), 2))"
$cleanup = "DELETE FROM JobPortal.Account WHERE Email IN (N'$email', N'$lockedUser'); DELETE FROM JobPortal.SignInThrottle WHERE EmailHash IN ($hashes); DELETE FROM dbo.UserDetails WHERE Email IN (N'$email', N'$lockedUser');"
try {
    Invoke-Sql $cleanup | Out-Null
    $parish = (Invoke-Sql 'SELECT TOP (1) Id, DioceseId FROM dbo.Parish WHERE IsDeleted = 0 AND VicariateId IS NOT NULL ORDER BY Id').Rows[0]
    Invoke-Sql @"
DECLARE @pw varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$oldPassword', @PasswordEncrypted = @pw OUTPUT;
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted)
VALUES ($($parish.DioceseId), $($parish.Id), N'$email', @pw, N'E2E', N'Seeker', 7, 1, 0, 0),
       ($($parish.DioceseId), $($parish.Id), N'$lockedUser', @pw, N'E2E', N'Locked', 7, 1, 1, 0);
SELECT 1 AS Done;
"@ | Out-Null
    $userId = [int](Invoke-Sql "SELECT Id FROM dbo.UserDetails WHERE Email = N'$email' AND IsDeleted = 0").Rows[0].Id

    $r = Invoke-Api POST 'Authentication/SignIn' $null '{"email":"","password":""}'
    Check 'E0B-01' 'SignIn with an empty body answers 400 with the field texts' ($r.Status -eq 400 -and ($r.Text -like '*E-mail is required.*') -and ($r.Text -like '*Password is required.*')) "$($r.Status)"

    $r = SignIn $email $oldPassword
    $token = $r.Body.resultData.token
    $noSecrets = ($r.Text -notmatch '(?i)password') -and ($r.Text -notmatch 'cfrLaunchToken')
    Check 'E0B-02' 'The right password signs in with the launch answer (token, account, requiresChoice), no password and no CFR values in it' ($r.Status -eq 200 -and $token -and $r.Body.resultData.account.email -eq $email -and $r.Body.resultData.requiresChoice -eq $false -and $noSecrets) "$($r.Status) $($r.Body.statusMessage)"
    $s = Invoke-Api GET 'Authentication/GetSession' $token $null
    Check 'E0B-03' 'The token of a password sign-in works (GetSession)' ($s.Status -eq 200 -and $s.Body.resultData.email -eq $email) "$($s.Status)"

    # An organization account of the same e-mail (as a CFR launch would make it): a password proves only the dbo.UserDetails user, never this account.
    $org = (Invoke-Sql "DECLARE @a TABLE (AccountId int, Email nvarchar(255), FirstName nvarchar(100), LastName nvarchar(100), SourceKind tinyint, SourceRoleId int, PortalRole tinyint, DioceseId int, DioceseName nvarchar(400), VicariateId int, VicariateName nvarchar(400), ParishId int, ParishName nvarchar(400), OrganizationId int, OrganizationName nvarchar(200), IsAdult bit, SessionStartedAt datetime2(3)); INSERT INTO @a EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'$email', @OrganizationUsers = N'[{""SourceId"":-990702,""FirstName"":""Org"",""LastName"":""Admin"",""RoleId"":2,""OrganizationId"":-1,""OrganizationName"":""JP0b e2e"",""IsAdult"":true}]'; SELECT AccountId FROM @a WHERE SourceKind = 3;").Rows
    $orgAccount = [int]$org[0].AccountId
    $again = SignIn $email $oldPassword
    $token = $again.Body.resultData.token
    Check 'E0B-17' 'With an organization account on the same e-mail, the password sign-in still answers only the parish-site account, no choice' ($again.Status -eq 200 -and @($again.Body.resultData.accounts).Count -eq 1 -and $again.Body.resultData.account.accountId -ne $orgAccount -and $again.Body.resultData.requiresChoice -eq $false) "$($again.Status) accounts $(@($again.Body.resultData.accounts).Count)"
    $list = Invoke-Api GET 'Authentication/GetAccounts' $token $null
    Check 'E0B-18' 'GetAccounts of a password session lists only its own account' ($list.Status -eq 200 -and @($list.Body.resultData).Count -eq 1 -and @($list.Body.resultData)[0].accountId -ne $orgAccount) "$($list.Status) $(@($list.Body.resultData).Count)"
    $choose = Invoke-Api POST 'Authentication/ChooseAccount' $token (@{ accountId = $orgAccount } | ConvertTo-Json -Compress)
    Check 'E0B-19' 'ChooseAccount of a password session to the organization account of the e-mail answers 404 without a token' ($choose.Status -eq 404 -and -not $choose.Body.resultData) "$($choose.Status) $($choose.Body.statusMessage)"

    $wrong = SignIn $email 'Wrong#Pass9'
    $unknown = SignIn $nobody 'Wrong#Pass9'
    $locked = SignIn $lockedUser $oldPassword
    Check 'E0B-04' 'A wrong password answers 401 with the one refusal text' ($wrong.Status -eq 401 -and $wrong.Body.statusMessage -eq $failedText -and -not $wrong.Body.resultData) "$($wrong.Status) $($wrong.Body.statusMessage)"
    Check 'E0B-05' 'An unknown e-mail answers exactly as a wrong password' ($unknown.Status -eq 401 -and $unknown.Body.statusMessage -eq $failedText) "$($unknown.Status) $($unknown.Body.statusMessage)"
    Check 'E0B-06' 'A locked parish-site user with the right password answers exactly as a wrong password' ($locked.Status -eq 401 -and $locked.Body.statusMessage -eq $failedText) "$($locked.Status) $($locked.Body.statusMessage)"

    $answers = @(1..4 | ForEach-Object { (SignIn $email 'Wrong#Pass9').Body.statusMessage })
    $afterLock = SignIn $email $oldPassword
    Check 'E0B-07' 'The fifth wrong password within 15 minutes locks the e-mail (lock text), then the right password is refused too' ($answers[2] -eq $failedText -and $answers[3] -eq $lockText -and $afterLock.Status -eq 401 -and $afterLock.Body.statusMessage -eq $lockText) "$($answers -join ' | ') / $($afterLock.Status) $($afterLock.Body.statusMessage)"

    $r1 = Invoke-Api POST 'Authentication/ForgotPassword' $null (@{ email = $nobody } | ConvertTo-Json -Compress)
    $r2 = Invoke-Api POST 'Authentication/ForgotPassword' $null (@{ email = $email } | ConvertTo-Json -Compress)
    $tokens = (Invoke-Sql "SELECT COUNT(1) AS n, MAX(CASE WHEN LEN(TokenHash) = 64 AND TokenHash NOT LIKE '%[^0-9a-f]%' THEN 1 ELSE 0 END) AS hexOnly FROM JobPortal.PasswordReset WHERE UserId = $userId AND UsedAt IS NULL").Rows[0]
    Check 'E0B-08' 'ForgotPassword answers the same 200 text for an unknown and a known e-mail' ($r1.Status -eq 200 -and $r2.Status -eq 200 -and $r1.Body.statusMessage -eq $neutralText -and $r2.Body.statusMessage -eq $neutralText) "$($r1.Status) / $($r2.Status)"
    Check 'E0B-09' 'ForgotPassword for a known e-mail stores one unused token, as a 64-character hexadecimal hash only' ([int]$tokens.n -eq 1 -and [int]$tokens.hexOnly -eq 1) "$($tokens.n) token(s)"
    $r = Invoke-Api POST 'Authentication/ForgotPassword' $null '{"email":"not-an-email"}'
    Check 'E0B-10' 'ForgotPassword with an invalid e-mail answers 400' ($r.Status -eq 400 -and $r.Text -like '*Enter a valid e-mail address.*') "$($r.Status)"

    $plain = -join ((1..64) | ForEach-Object { '{0:x}' -f (Get-Random -Maximum 16) })
    $expired = -join ((1..64) | ForEach-Object { '{0:x}' -f (Get-Random -Maximum 16) })
    Invoke-Sql "INSERT INTO JobPortal.PasswordReset (UserId, TokenHash, ExpiresAt) VALUES ($userId, '$(Get-Sha256Hex $plain)', DATEADD(HOUR, 1, SYSUTCDATETIME())), ($userId, '$(Get-Sha256Hex $expired)', DATEADD(MINUTE, -1, SYSUTCDATETIME())); SELECT 1 AS Done;" | Out-Null

    $r = Invoke-Api POST 'Authentication/ResetPassword' $null (@{ token = $plain; newPassword = 'weakpassword' } | ConvertTo-Json -Compress)
    Check 'E0B-11' 'ResetPassword with a weak password answers 400 and does not use the token' ($r.Status -eq 400 -and $r.Text -like '*New password must contain*') "$($r.Status)"
    $r = Invoke-Api POST 'Authentication/ResetPassword' $null (@{ token = ('f' * 64); newPassword = $newPassword } | ConvertTo-Json -Compress)
    Check 'E0B-12' 'ResetPassword with an unknown token answers 422' ($r.Status -eq 422 -and $r.Body.statusMessage -eq $invalidLink) "$($r.Status) $($r.Body.statusMessage)"
    $r = Invoke-Api POST 'Authentication/ResetPassword' $null (@{ token = $expired; newPassword = $newPassword } | ConvertTo-Json -Compress)
    Check 'E0B-13' 'ResetPassword with an expired token answers 422' ($r.Status -eq 422 -and $r.Body.statusMessage -eq $invalidLink) "$($r.Status) $($r.Body.statusMessage)"

    $r = Invoke-Api POST 'Authentication/ResetPassword' $null (@{ token = $plain; newPassword = $newPassword } | ConvertTo-Json -Compress)
    $newSignIn = SignIn $email $newPassword
    $oldSignIn = SignIn $email $oldPassword
    Check 'E0B-14' 'ResetPassword with a valid token answers 200, removes the lockout, and the new password signs in' ($r.Status -eq 200 -and $newSignIn.Status -eq 200 -and $newSignIn.Body.resultData.token) "$($r.Status) $($r.Body.statusMessage) / $($newSignIn.Status)"
    Check 'E0B-15' 'After the reset the old password is refused' ($oldSignIn.Status -eq 401 -and $oldSignIn.Body.statusMessage -eq $failedText) "$($oldSignIn.Status)"
    $r = Invoke-Api POST 'Authentication/ResetPassword' $null (@{ token = $plain; newPassword = 'Other#Pass3' } | ConvertTo-Json -Compress)
    Check 'E0B-16' 'The same token works once (second use 422)' ($r.Status -eq 422 -and $r.Body.statusMessage -eq $invalidLink) "$($r.Status)"
} finally {
    Invoke-Sql $cleanup | Out-Null
    $left = (Invoke-Sql "SELECT (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email LIKE N'jp0b-e2e%') + (SELECT COUNT(1) FROM JobPortal.Account WHERE Email LIKE N'jp0b-e2e%') + (SELECT COUNT(1) FROM JobPortal.SignInThrottle WHERE EmailHash IN ($hashes)) AS n").Rows[0].n
    Check 'E0B-CL' 'Test rows removed' ($left -eq 0) "$left left"
}

$results | Format-Table -AutoSize | Out-String -Width 220 | Write-Output
$failed = @($results | Where-Object Status -ne 'Pass').Count
"$($results.Count - $failed) / $($results.Count) passed against $BaseUrl"
exit $failed
