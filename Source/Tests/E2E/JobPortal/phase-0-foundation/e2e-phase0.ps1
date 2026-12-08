<#
End-to-end check of Job Portal phase JP0 (sign-in) against a running JobPortal API and the development database optionccom_parish.

What it proves (cases E0-01 to E0-10, E0-12 and E0-13 of .claude/phases/JobPortal/phase-0-foundation/TEST.md):
  anonymous calls refused; the launch validator; a token of another service (audience CatholicConnect.Clients) refused; GetSession and GetAccounts of a
  fictional person with two accounts (a parish Admin and an organization Admin); ChooseAccount to the other account; ChooseAccount to an account of
  another person refused; an account whose source user was locked refused without a new launch; ChooseAccount after the launch's session ended refused;
  an inactive account refused with its own token.
The CFR exchange itself is not run here (no Job Portal product in CFR yet, open question JP-Q5): the accounts are created through
JobPortal.usp_Account_Manage ActionId 1 exactly as the launch does, and the tokens are signed with the Development key of the JobPortal settings.

Needs: the API running (dotnet run --project src/Services/JobPortal/CatholicConnect.JobPortal.API --launch-profile http) and, in this shell, the
connection string in $env:ConnectionStrings__ConnString (the same value the API uses; never written to a file). Test rows use e-mails at example.invalid
and are removed at the end, also after a failure.
Usage: pwsh -File e2e-phase0.ps1 [-BaseUrl http://localhost:5090]   (through the gateway: -BaseUrl http://localhost:5080/job-portal)
#>
param([string]$BaseUrl = 'http://localhost:5090')
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$settings = Get-Content (Join-Path $root 'Source\Backend\src\Services\JobPortal\CatholicConnect.JobPortal.API\appsettings.Development.json') -Raw | ConvertFrom-Json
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

function ConvertTo-Base64Url([byte[]]$bytes) { [Convert]::ToBase64String($bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_') }

function New-Token([int]$accountId, [string]$audience) {
    $header = ConvertTo-Base64Url ([Text.Encoding]::UTF8.GetBytes('{"alg":"HS256","typ":"JWT"}'))
    $now = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
    $payload = @{ iss = $settings.JWTSetting.Issuer; aud = $audience; exp = $now + 600; nbf = $now; UserId = "$accountId"; Email = 'e2e@example.invalid'; SignInMethod = '1' } | ConvertTo-Json -Compress
    $body = ConvertTo-Base64Url ([Text.Encoding]::UTF8.GetBytes($payload))
    $hmac = New-Object System.Security.Cryptography.HMACSHA256 (, [Text.Encoding]::ASCII.GetBytes($settings.JWTSetting.SecurityKey))
    "$header.$body." + (ConvertTo-Base64Url $hmac.ComputeHash([Text.Encoding]::ASCII.GetBytes("$header.$body")))
}

function Invoke-Api([string]$method, [string]$path, [string]$token, [string]$body) {
    $headers = @{}; if ($token) { $headers.Authorization = "Bearer $token" }
    $request = @{ Method = $method; Uri = "$BaseUrl/api/v1/$path"; Headers = $headers; UseBasicParsing = $true }
    if ($body) { $request.Body = $body; $request.ContentType = 'application/json' }
    try {
        $r = Invoke-WebRequest @request
        return @{ Status = [int]$r.StatusCode; Body = ($r.Content | ConvertFrom-Json) }
    } catch {
        $response = $_.Exception.Response; if (-not $response) { throw }
        $text = (New-Object IO.StreamReader($response.GetResponseStream())).ReadToEnd()
        return @{ Status = [int]$response.StatusCode; Body = $(if ($text) { $text | ConvertFrom-Json } else { $null }) }
    }
}

$results = New-Object System.Collections.Generic.List[object]
function Check([string]$id, [string]$case, [bool]$pass, [string]$actual) {
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Status = $(if ($pass) { 'Pass' } else { 'Fail' }); Actual = $actual })
}

$email = 'jp0-e2e@example.invalid'; $other = 'jp0-e2e-other@example.invalid'
$cleanup = "DELETE FROM JobPortal.Account WHERE Email IN (N'$email', N'$other'); DELETE FROM dbo.UserDetails WHERE Email IN (N'$email', N'$other');"
try {
    Invoke-Sql $cleanup | Out-Null
    $parish = (Invoke-Sql 'SELECT TOP (1) Id, DioceseId FROM dbo.Parish WHERE IsDeleted = 0 AND VicariateId IS NOT NULL ORDER BY Id').Rows[0]
    Invoke-Sql "INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted) VALUES ($($parish.DioceseId), $($parish.Id), N'$email', 0x00, N'E2E', N'Admin', 1, 1, 0, 0), ($($parish.DioceseId), $($parish.Id), N'$other', 0x00, N'E2E', N'Other', 7, 1, 0, 0);" | Out-Null
    $orgJson = '[{"SourceId":-910001,"FirstName":"E2E","LastName":"Admin","RoleId":2,"OrganizationId":-1,"OrganizationName":"E2E Organization","IsAdult":true}]'
    $mine = Invoke-Sql "EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'$email', @OrganizationUsers = N'$orgJson';"
    $theirs = Invoke-Sql "EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'$other';"
    $first = [int]$mine.Rows[0].AccountId; $second = [int]$mine.Rows[1].AccountId; $foreign = [int]$theirs.Rows[0].AccountId

    $r = Invoke-Api GET 'Authentication/GetSession' $null $null
    Check 'E0-01' 'GetSession without a token is refused' ($r.Status -eq 401) "$($r.Status)"
    $r = Invoke-Api POST 'Authentication/AuthenticateLaunch' $null '{"code":""}'
    Check 'E0-02' 'AuthenticateLaunch with no code answers 400 with the field message' ($r.Status -eq 400 -and $r.Body.errors[0].message -eq 'Launch code is required.') "$($r.Status) $($r.Body.errors[0].message)"
    $r = Invoke-Api GET 'Authentication/GetSession' (New-Token $first 'CatholicConnect.Clients') $null
    Check 'E0-03' 'A token with the shared audience CatholicConnect.Clients is refused' ($r.Status -eq 401) "$($r.Status)"
    $token = New-Token $first $settings.JWTSetting.Audience
    $r = Invoke-Api GET 'Authentication/GetSession' $token $null
    Check 'E0-04' 'GetSession returns the account of the token, Organization Poster first' ($r.Status -eq 200 -and $r.Body.resultData.accountId -eq $first -and $r.Body.resultData.portalRole -eq 4) "$($r.Status) account $($r.Body.resultData.accountId) role $($r.Body.resultData.portalRole)"
    $r = Invoke-Api GET 'Authentication/GetAccounts' $token $null
    Check 'E0-05' 'GetAccounts returns both accounts of the e-mail and no other' ($r.Status -eq 200 -and @($r.Body.resultData).Count -eq 2) "$($r.Status) $(@($r.Body.resultData).Count) accounts"
    $r = Invoke-Api POST 'Authentication/ChooseAccount' $token "{`"accountId`":$second}"
    Check 'E0-06' 'ChooseAccount to the other account of the e-mail issues a token for it (Parish Poster)' ($r.Status -eq 200 -and $r.Body.resultData.account.accountId -eq $second -and $r.Body.resultData.account.portalRole -eq 3 -and $r.Body.resultData.token) "$($r.Status) $($r.Body.statusMessage)"
    $r = Invoke-Api POST 'Authentication/ChooseAccount' $token "{`"accountId`":$foreign}"
    Check 'E0-07' 'ChooseAccount to an account of another person answers 404 without a token' ($r.Status -eq 404 -and -not $r.Body.resultData) "$($r.Status) $($r.Body.statusMessage)"
    $r = Invoke-Api POST 'Authentication/ChooseAccount' $token '{"accountId":0}'
    Check 'E0-08' 'ChooseAccount with no account answers 400' ($r.Status -eq 400) "$($r.Status)"
    Invoke-Sql "UPDATE dbo.UserDetails SET IsLocked = 1 WHERE Email = N'$email';" | Out-Null
    $r = Invoke-Api GET 'Authentication/GetSession' (New-Token $second $settings.JWTSetting.Audience) $null
    Check 'E0-12' 'GetSession of an account whose source user was locked after the launch answers 401 (no new launch needed)' ($r.Status -eq 401 -and $r.Body.statusMessage -like 'Your account is no longer active*') "$($r.Status) $($r.Body.statusMessage)"
    Invoke-Sql "UPDATE dbo.UserDetails SET IsLocked = 0 WHERE Email = N'$email'; UPDATE JobPortal.Account SET LastSignInAt = DATEADD(DAY, -30, SYSUTCDATETIME()) WHERE Email = N'$email';" | Out-Null
    $r = Invoke-Api POST 'Authentication/ChooseAccount' $token "{`"accountId`":$second}"
    Check 'E0-13' 'ChooseAccount after the session of the launch has ended answers 401 without a token (no endless refresh)' ($r.Status -eq 401 -and -not $r.Body.resultData -and $r.Body.statusMessage -like 'Your Job Portal session has ended*') "$($r.Status) $($r.Body.statusMessage)"
    Invoke-Sql "UPDATE JobPortal.Account SET IsActive = 0 WHERE Id = $first;" | Out-Null
    $r = Invoke-Api GET 'Authentication/GetSession' $token $null
    Check 'E0-09' 'GetSession with the token of an inactive account answers 401' ($r.Status -eq 401 -and $r.Body.statusMessage -like 'Your account is no longer active*') "$($r.Status) $($r.Body.statusMessage)"
    $r = Invoke-Api POST 'Authentication/AuthenticateLaunch' $null '{"code":"not-a-real-code"}'
    Check 'E0-10' 'AuthenticateLaunch with a code CFR cannot exchange is refused (500 until the CFR product exists, JP-Q5; 401 after)' ($r.Status -in 401, 500) "$($r.Status) $($r.Body.statusMessage)"
} finally {
    Invoke-Sql $cleanup | Out-Null
    $left = (Invoke-Sql "SELECT COUNT(1) AS n FROM JobPortal.Account WHERE Email IN (N'$email', N'$other');").Rows[0].n
    Check 'E0-CL' 'Test rows removed' ($left -eq 0) "$left left"
}

$results | Format-Table -AutoSize | Out-String -Width 220 | Write-Output
$failed = @($results | Where-Object Status -ne 'Pass').Count
"$($results.Count - $failed) / $($results.Count) passed against $BaseUrl"
exit $failed
