# End-to-end checks of Parish phase 12 step A (the surveys and their questions) against a running Parish API and the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase12-surveys.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with two parishes, a reader role with Read Only on Survey (87) only, two administrators and a reader with sign-in
# (e-mails ending @e2e.catholicconnect.local, random passwords generated here), and removes everything it created in the finally block. No existing row is
# changed.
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

function Get-Scalar([string]$query)
{
    $last = Invoke-Sql $query | Where-Object { $_ -and $_.Trim() } | Select-Object -Last 1
    if ($null -eq $last) { return '' }
    return $last.Trim()
}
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

$tag = "e12a$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passReader = New-Password
$mail = @{ admin = "$tag.admin$domain"; admin2 = "$tag.admin2$domain"; reader = "$tag.reader$domain" }

try
{
    #region Setup
    $setup = @"
DECLARE @StateId int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id);
DECLARE @pa varbinary(512), @pr varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pa OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passReader', @PasswordEncrypted = @pr OUTPUT;
INSERT INTO dbo.Diocese (Code, Name, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Email, Mobile)
VALUES (N'$tag', N'E2E Diocese $tag', '1900-01-01', '1900-01-01', N'1 Cathedral Way', N'Testopolis', @StateId, N'10000', 1, N'$tag.diocese$domain', N'5550000000');
DECLARE @DioceseId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag', N'E2E Parish $tag', N'Saint Test', '2000-01-01', '2000-01-01', N'1 Test Street', N'Testville', @StateId, N'12345', 1, N'5551234567', N'$tag.parish$domain');
DECLARE @ParishId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag-2', N'E2E Parish Two $tag', N'Saint Other', '2000-01-01', '2000-01-01', N'9 Other Street', N'Otherville', @StateId, N'12346', 1, N'5559876543', N'$tag.parish2$domain');
DECLARE @Parish2Id int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E Reader $tag', 2, 0, @ParishId);
DECLARE @ReaderRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId,  N'$($mail.admin)',  @pa, N'E2E', N'Admin', 1, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)', @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.reader)', @pr, N'E2E', N'Reader', @ReaderRoleId, 1, 0, 0, 1);
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @ReaderRoleId, 87, 2);
SELECT 1;
"@
    $null = Get-Scalar $setup

    $tokens = @{}
    $signIns = @()
    foreach ($who in @('admin', 'admin2', 'reader'))
    {
        $password = if ($who -eq 'reader') { $passReader } else { $passAdmin }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'E12A-01' 'Setup: the two administrators and the reader (Read Only on Survey only) sign in' '200 x3' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region E12A-02 rights
    $r0 = Invoke-Api $BaseUrl 'GET' 'Survey' 'GetSurveys' $null ''
    $r1 = Invoke-Api $BaseUrl 'GET' 'Survey' 'GetSurveys' $null $tokens.reader
    $r2 = Invoke-Api $BaseUrl 'POST' 'Survey' 'SaveSurvey' @{ name = "Nope $tag"; isActive = $true } $tokens.reader
    Add-Case 'E12A-02' 'Rights: no token; the reader lists the surveys (Read Only); the reader adds a survey' '401; 200; 403' "$($r0.Status); $($r1.Status); $($r2.Status)" ($r0.Status -eq 401 -and $r1.Status -eq 200 -and $r2.Status -eq 403)
    #endregion

    #region E12A-03 surveys
    $survey = @{ name = "Parish Life $tag"; description = 'How we live our faith.'; isActive = $true }
    $a1 = Invoke-Api $BaseUrl 'POST' 'Survey' 'SaveSurvey' $survey $tokens.admin
    $surveyId = [int]$a1.Data
    $a2 = Invoke-Api $BaseUrl 'POST' 'Survey' 'SaveSurvey' $survey $tokens.admin
    $a3 = Invoke-Api $BaseUrl 'POST' 'Survey' 'SaveSurvey' $survey $tokens.admin2
    $otherSurveyId = [int]$a3.Data
    $a4 = Invoke-Api $BaseUrl 'POST' 'Survey' 'SaveSurvey' @{ name = ''; isActive = $true } $tokens.admin
    $a5 = Invoke-Api $BaseUrl 'PUT' 'Survey' 'UpdateSurvey' @{ id = $surveyId; name = "Parish Life $tag"; isActive = $false } $tokens.admin
    $a6 = Invoke-Api $BaseUrl 'GET' 'Survey' 'GetSurvey' $null $tokens.reader "?id=$surveyId"
    $a7 = Invoke-Api $BaseUrl 'GET' 'Survey' 'GetSurveys' $null $tokens.admin '?search=Parish%20Li&sortBy=status'
    $a8 = Invoke-Api $BaseUrl 'GET' 'Survey' 'GetSurvey' $null $tokens.admin2 "?id=$surveyId"
    Add-Case 'E12A-03' 'Surveys: add; the same name; the same name in parish two; an empty name; update (inactive, no description); read by the reader; prefix search; read by parish two' "201; 409 Survey Name Already Exists.; 201; 400 Survey Name Is Required.; 200 Updated successfully.; inactive, no description, 0 questions; 1 row; 404" "$($a1.Status); $($a2.Status) $($a2.Message); $($a3.Status); $($a4.Status) $(if ($a4.Raw -like '*Survey Name Is Required.*') { 'Survey Name Is Required.' }); $($a5.Status) $($a5.Message); $(if ($a6.Data.isActive) { 'active' } else { 'inactive' }), $(if ($a6.Data.description) { 'description' } else { 'no description' }), $($a6.Data.questionCount) questions; $($a7.Data.totalCount) row; $($a8.Status)" ($a1.Status -eq 201 -and $a2.Status -eq 409 -and $a2.Message -eq 'Survey Name Already Exists.' -and $a3.Status -eq 201 -and $a4.Status -eq 400 -and $a4.Raw -like '*Survey Name Is Required.*' -and $a5.Status -eq 200 -and $a5.Message -eq 'Updated successfully.' -and $a6.Data.isActive -eq $false -and -not $a6.Data.description -and $a6.Data.questionCount -eq 0 -and $a7.Data.totalCount -eq 1 -and $a8.Status -eq 404)
    #endregion

    #region E12A-04 questions
    $q1 = Invoke-Api $BaseUrl 'POST' 'Survey' 'SaveSurveyQuestion' @{ surveyId = $surveyId; questionText = 'Any suggestions?'; fieldType = 1; isRequired = $false; options = @() } $tokens.admin
    $textId = [int]$q1.Data
    $q2 = Invoke-Api $BaseUrl 'POST' 'Survey' 'SaveSurveyQuestion' @{ surveyId = $surveyId; questionText = 'How often do you attend Mass?'; fieldType = 2; isRequired = $true; options = @('Weekly', 'Monthly') } $tokens.admin
    $choiceId = [int]$q2.Data
    $q3 = Invoke-Api $BaseUrl 'POST' 'Survey' 'SaveSurveyQuestion' @{ surveyId = $surveyId; questionText = 'Any suggestions?'; fieldType = 1; isRequired = $false; options = @() } $tokens.admin
    $q4 = Invoke-Api $BaseUrl 'POST' 'Survey' 'SaveSurveyQuestion' @{ surveyId = $surveyId; questionText = 'One option'; fieldType = 3; isRequired = $false; options = @('Only') } $tokens.admin
    $q5 = Invoke-Api $BaseUrl 'POST' 'Survey' 'SaveSurveyQuestion' @{ surveyId = $otherSurveyId; questionText = 'Not mine'; fieldType = 1; isRequired = $false; options = @() } $tokens.admin
    $q6 = Invoke-Api $BaseUrl 'GET' 'Survey' 'GetSurveyQuestions' $null $tokens.reader "?surveyId=$surveyId"
    $rows = @($q6.Data)
    Add-Case 'E12A-04' 'Questions: add a text question; a single choice with two options; the same text; a multiple choice with one option; a question in a survey of parish two; the list read by the reader' "201; 201; 409 This Question Already Exists In The Survey.; 400 The Options Do Not Fit The Field Type.; 404; 2 rows: order 1 text, order 2 Weekly, Monthly" "$($q1.Status); $($q2.Status); $($q3.Status) $($q3.Message); $($q4.Status) $(if ($q4.Raw -like '*The Options Do Not Fit The Field Type.*') { 'The Options Do Not Fit The Field Type.' }); $($q5.Status); $($rows.Count) rows: order $($rows[0].sortOrder) $(if ($rows[0].fieldType -eq 1) { 'text' }), order $($rows[1].sortOrder) $($rows[1].options)" ($q1.Status -eq 201 -and $q2.Status -eq 201 -and $q3.Status -eq 409 -and $q3.Message -eq 'This Question Already Exists In The Survey.' -and $q4.Status -eq 400 -and $q4.Raw -like '*The Options Do Not Fit The Field Type.*' -and $q5.Status -eq 404 -and $rows.Count -eq 2 -and $rows[0].sortOrder -eq 1 -and $rows[0].fieldType -eq 1 -and $rows[1].sortOrder -eq 2 -and $rows[1].options -eq 'Weekly, Monthly')
    #endregion

    #region E12A-05 option edit
    $before = Invoke-Api $BaseUrl 'GET' 'Survey' 'GetSurveyQuestion' $null $tokens.admin "?id=$choiceId"
    $monthlyId = (@($before.Data.options) | Where-Object { $_.optionText -eq 'Monthly' }).id
    $e1 = Invoke-Api $BaseUrl 'PUT' 'Survey' 'UpdateSurveyQuestion' @{ id = $choiceId; surveyId = $surveyId; questionText = 'How often do you attend Mass?'; fieldType = 3; isRequired = $true; options = @('Monthly', 'Daily') } $tokens.admin
    $after = Invoke-Api $BaseUrl 'GET' 'Survey' 'GetSurveyQuestion' $null $tokens.admin "?id=$choiceId"
    $options = @($after.Data.options)
    $e2 = Invoke-Api $BaseUrl 'PUT' 'Survey' 'UpdateSurveyQuestion' @{ id = $choiceId; surveyId = $surveyId; questionText = 'Any suggestions?'; fieldType = 3; isRequired = $true; options = @('Monthly', 'Daily') } $tokens.admin
    $e3 = Invoke-Api $BaseUrl 'PUT' 'Survey' 'UpdateSurveyQuestion' @{ id = $choiceId; surveyId = $surveyId; questionText = 'Changed'; fieldType = 1; isRequired = $false; options = @() } $tokens.reader
    $e4 = Invoke-Api $BaseUrl 'GET' 'Survey' 'GetSurveyQuestion' $null $tokens.admin2 "?id=$choiceId"
    $e5 = Invoke-Api $BaseUrl 'GET' 'Survey' 'GetSurvey' $null $tokens.admin "?id=$surveyId"
    $e6 = [int](Get-Scalar "SELECT COUNT(1) FROM Parish.SurveyQuestionOption WHERE QuestionId = $choiceId AND IsDeleted = 1 AND OptionText = N'Weekly';")
    Add-Case 'E12A-05' 'Option edit: change to multiple choice with Monthly, Daily (Monthly kept by its text, Weekly soft deleted); the text of the other question; the reader changes; parish two reads; the survey count' "200; Monthly (same id), Daily; Weekly soft deleted; 409; 403; 404; 2 questions" "$($e1.Status); $($options[0].optionText) ($(if ($options[0].id -eq $monthlyId) { 'same id' } else { 'new id' })), $($options[1].optionText); $(if ($e6 -eq 1) { 'Weekly soft deleted' } else { 'Weekly not soft deleted' }); $($e2.Status); $($e3.Status); $($e4.Status); $($e5.Data.questionCount) questions" ($e1.Status -eq 200 -and $options.Count -eq 2 -and $options[0].optionText -eq 'Monthly' -and $options[0].id -eq $monthlyId -and $options[1].optionText -eq 'Daily' -and $e6 -eq 1 -and $e2.Status -eq 409 -and $e3.Status -eq 403 -and $e4.Status -eq 404 -and $e5.Data.questionCount -eq 2)
    #endregion

    #region E12A-06 deletes
    $d1 = Invoke-Api $BaseUrl 'DELETE' 'Survey' 'DeleteSurveyQuestion' $null $tokens.admin2 "?id=$textId"
    $d2 = Invoke-Api $BaseUrl 'DELETE' 'Survey' 'DeleteSurveyQuestion' $null $tokens.admin "?id=$textId"
    $d3 = Invoke-Api $BaseUrl 'DELETE' 'Survey' 'DeleteSurvey' $null $tokens.admin2 "?id=$surveyId"
    $d4 = Invoke-Api $BaseUrl 'DELETE' 'Survey' 'DeleteSurvey' $null $tokens.admin "?id=$surveyId"
    $d5 = Invoke-Api $BaseUrl 'GET' 'Survey' 'GetSurveyQuestion' $null $tokens.admin "?id=$choiceId"
    $d6 = Invoke-Api $BaseUrl 'GET' 'Survey' 'GetSurvey' $null $tokens.admin "?id=$surveyId"
    $d7 = Invoke-Api $BaseUrl 'POST' 'Survey' 'SaveSurvey' $survey $tokens.admin
    Add-Case 'E12A-06' 'Deletes: a question by parish two; by the admin; the survey by parish two; by the admin; its remaining question read after; the survey read after; the deleted name used again' '404; 200 Deleted successfully.; 404; 200; 404; 404; 201' "$($d1.Status); $($d2.Status) $($d2.Message); $($d3.Status); $($d4.Status); $($d5.Status); $($d6.Status); $($d7.Status)" ($d1.Status -eq 404 -and $d2.Status -eq 200 -and $d2.Message -eq 'Deleted successfully.' -and $d3.Status -eq 404 -and $d4.Status -eq 200 -and $d5.Status -eq 404 -and $d6.Status -eq 404 -and $d7.Status -eq 201)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DELETE o FROM Parish.SurveyQuestionOption AS o INNER JOIN Parish.SurveyQuestion AS q ON q.Id = o.QuestionId INNER JOIN Parish.Survey AS s ON s.Id = q.SurveyId INNER JOIN dbo.Parish AS p ON p.Id = s.ParishId WHERE p.DioceseId = @DioceseId;
DELETE q FROM Parish.SurveyQuestion AS q INNER JOIN Parish.Survey AS s ON s.Id = q.SurveyId INNER JOIN dbo.Parish AS p ON p.Id = s.ParishId WHERE p.DioceseId = @DioceseId;
DELETE s FROM Parish.Survey AS s INNER JOIN dbo.Parish AS p ON p.Id = s.ParishId WHERE p.DioceseId = @DioceseId;
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @DioceseId;
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.Survey WHERE Name LIKE N'%$tag') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'E12A-99' 'Cleanup: the test diocese, parishes, role, rights, surveys, questions, options and accounts are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$results | Where-Object { $_.Status -ne 'Pass' } | Format-List Id, Expected, Actual | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
