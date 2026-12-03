# End-to-end checks of Parish phase 12 step B (the Survey Form and the survey results) against a running Parish API and the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase12-survey-form.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with two parishes, a parishioner role with Read Only on Survey Form (90) only, two administrators and two parishioners with sign-in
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

$tag = "e12b$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passReader = New-Password
$mail = @{ admin = "$tag.admin$domain"; admin2 = "$tag.admin2$domain"; reader = "$tag.reader$domain"; reader2 = "$tag.reader2$domain" }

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
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E Parishioner $tag', 2, 0, @ParishId);
DECLARE @ReaderRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId,  N'$($mail.admin)',   @pa, N'E2E', N'Admin', 1, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)',  @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.reader)',  @pr, N'E2E', N'Reader', @ReaderRoleId, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.reader2)', @pr, N'E2E', N'Reader2', @ReaderRoleId, 1, 0, 0, 1);
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @ReaderRoleId, 90, 2);
SELECT 1;
"@
    $null = Get-Scalar $setup

    $tokens = @{}
    $signIns = @()
    foreach ($who in @('admin', 'admin2', 'reader', 'reader2'))
    {
        $password = if ($who -like 'reader*') { $passReader } else { $passAdmin }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }

    $life = [int](Invoke-Api $BaseUrl 'POST' 'Survey' 'SaveSurvey' @{ name = "Parish Life $tag"; description = 'How we live our faith.'; isActive = $true } $tokens.admin).Data
    $closed = [int](Invoke-Api $BaseUrl 'POST' 'Survey' 'SaveSurvey' @{ name = "Closed $tag"; isActive = $false } $tokens.admin).Data
    $empty = [int](Invoke-Api $BaseUrl 'POST' 'Survey' 'SaveSurvey' @{ name = "Empty $tag"; isActive = $true } $tokens.admin).Data
    $qServe = [int](Invoke-Api $BaseUrl 'POST' 'Survey' 'SaveSurveyQuestion' @{ surveyId = $life; questionText = 'Do you serve in a ministry?'; fieldType = 2; isRequired = $true; options = @('Yes', 'No') } $tokens.admin).Data
    $qIdeas = [int](Invoke-Api $BaseUrl 'POST' 'Survey' 'SaveSurveyQuestion' @{ surveyId = $life; questionText = 'Your ideas'; fieldType = 1; isRequired = $false; options = @() } $tokens.admin).Data
    $qGroups = [int](Invoke-Api $BaseUrl 'POST' 'Survey' 'SaveSurveyQuestion' @{ surveyId = $life; questionText = 'Which groups interest you?'; fieldType = 3; isRequired = $false; options = @('Choir', 'Youth', 'Altar') } $tokens.admin).Data
    $null = Invoke-Api $BaseUrl 'POST' 'Survey' 'SaveSurveyQuestion' @{ surveyId = $closed; questionText = 'Closed question'; fieldType = 1; isRequired = $false; options = @() } $tokens.admin
    $setupOk = $life -gt 0 -and $closed -gt 0 -and $empty -gt 0 -and $qServe -gt 0 -and $qIdeas -gt 0 -and $qGroups -gt 0
    Add-Case 'E12B-01' 'Setup: two administrators and two parishioners (Read Only on Survey Form only) sign in; the administrator adds an open survey of three questions, a closed one and an empty one' '200 x4; surveys and questions added' "$($signIns -join ', '); $(if ($setupOk) { 'surveys and questions added' } else { 'setup failed' })" ((@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0) -and $setupOk)
    #endregion

    #region E12B-02 rights
    $r0 = Invoke-Api $BaseUrl 'GET' 'SurveyResponse' 'GetOpenSurveys' $null ''
    $r1 = Invoke-Api $BaseUrl 'GET' 'SurveyResponse' 'GetOpenSurveys' $null $tokens.reader
    $r2 = Invoke-Api $BaseUrl 'GET' 'Survey' 'GetSurveys' $null $tokens.reader
    $r3 = Invoke-Api $BaseUrl 'GET' 'Survey' 'GetSurveyResults' $null $tokens.reader "?surveyId=$life"
    $openRows = @($r1.Data.items)
    Add-Case 'E12B-02' 'Rights and the open list: no token; the parishioner lists the open surveys (only the active one with questions, not answered); the surveys grid and the results (Survey right only)' "401; 200, 1 open survey Parish Life, not answered; 403; 403" "$($r0.Status); $($r1.Status), $($r1.Data.totalCount) open survey $(if ($openRows.Count -gt 0) { $openRows[0].name.Replace(" $tag", '') }), $(if ($openRows.Count -gt 0 -and -not $openRows[0].answered) { 'not answered' } else { 'answered' }); $($r2.Status); $($r3.Status)" ($r0.Status -eq 401 -and $r1.Status -eq 200 -and $r1.Data.totalCount -eq 1 -and $openRows[0].id -eq $life -and -not $openRows[0].answered -and $r2.Status -eq 403 -and $r3.Status -eq 403)
    #endregion

    #region E12B-03 form
    $f1 = Invoke-Api $BaseUrl 'GET' 'SurveyResponse' 'GetSurveyForm' $null $tokens.reader "?surveyId=$life"
    $questions = @($f1.Data.questions)
    $serveOptions = @(($questions | Where-Object { $_.id -eq $qServe }).options)
    $groupOptions = @(($questions | Where-Object { $_.id -eq $qGroups }).options)
    $f2 = Invoke-Api $BaseUrl 'GET' 'SurveyResponse' 'GetSurveyForm' $null $tokens.reader "?surveyId=$closed"
    $f3 = Invoke-Api $BaseUrl 'GET' 'SurveyResponse' 'GetSurveyForm' $null $tokens.reader "?surveyId=$empty"
    $f4 = Invoke-Api $BaseUrl 'GET' 'SurveyResponse' 'GetSurveyForm' $null $tokens.admin2 "?surveyId=$life"
    Add-Case 'E12B-03' 'Form: the open survey (three questions by order, the options of each choice question); the closed survey; the survey without questions; the survey read by parish two' '200, 3 questions, 2 + 3 options; 404 This Survey Is Not Open For Answers.; 404; 404' "$($f1.Status), $($questions.Count) questions, $($serveOptions.Count) + $($groupOptions.Count) options; $($f2.Status) $($f2.Message); $($f3.Status); $($f4.Status)" ($f1.Status -eq 200 -and $questions.Count -eq 3 -and $questions[0].id -eq $qServe -and $serveOptions.Count -eq 2 -and $groupOptions.Count -eq 3 -and $f2.Status -eq 404 -and $f2.Message -eq 'This Survey Is Not Open For Answers.' -and $f3.Status -eq 404 -and $f4.Status -eq 404)
    #endregion

    $yes = ($serveOptions | Where-Object { $_.optionText -eq 'Yes' }).id
    $no = ($serveOptions | Where-Object { $_.optionText -eq 'No' }).id
    $choir = ($groupOptions | Where-Object { $_.optionText -eq 'Choir' }).id
    $youth = ($groupOptions | Where-Object { $_.optionText -eq 'Youth' }).id

    #region E12B-04 refused answers
    $s1 = Invoke-Api $BaseUrl 'POST' 'SurveyResponse' 'SaveSurveyResponse' @{ surveyId = $life; answers = @(@{ questionId = $qIdeas; answerText = 'Only ideas' }) } $tokens.reader
    $s2 = Invoke-Api $BaseUrl 'POST' 'SurveyResponse' 'SaveSurveyResponse' @{ surveyId = $life; answers = @(@{ questionId = $qServe; optionId = $yes }, @{ questionId = $qServe; optionId = $no }) } $tokens.reader
    $s3 = Invoke-Api $BaseUrl 'POST' 'SurveyResponse' 'SaveSurveyResponse' @{ surveyId = $life; answers = @(@{ questionId = $qServe; optionId = $choir }) } $tokens.reader
    $s4 = Invoke-Api $BaseUrl 'POST' 'SurveyResponse' 'SaveSurveyResponse' @{ surveyId = $life; answers = @() } $tokens.reader
    $s5 = Invoke-Api $BaseUrl 'POST' 'SurveyResponse' 'SaveSurveyResponse' @{ surveyId = $life; answers = @(@{ questionId = $qServe; optionId = $yes; answerText = 'Both' }) } $tokens.reader
    $s6 = Invoke-Api $BaseUrl 'POST' 'SurveyResponse' 'SaveSurveyResponse' @{ surveyId = $closed; answers = @(@{ questionId = $qIdeas; answerText = 'x' }) } $tokens.reader
    Add-Case 'E12B-04' 'Refused answers: the required question unanswered; two options on a single choice; an option of another question; no answer; an option and a text together; a closed survey' "422 Answer Every Required Question.; 422 The Answers Do Not Fit The Questions.; 422; 400 Answer At Least One Question.; 400; 404" "$($s1.Status) $($s1.Message); $($s2.Status) $($s2.Message); $($s3.Status); $($s4.Status) $(if ($s4.Raw -like '*Answer At Least One Question.*') { 'Answer At Least One Question.' }); $($s5.Status); $($s6.Status)" ($s1.Status -eq 422 -and $s1.Message -eq 'Answer Every Required Question.' -and $s2.Status -eq 422 -and $s2.Message -eq 'The Answers Do Not Fit The Questions.' -and $s3.Status -eq 422 -and $s4.Status -eq 400 -and $s4.Raw -like '*Answer At Least One Question.*' -and $s5.Status -eq 400 -and $s6.Status -eq 404)
    #endregion

    #region E12B-05 answers
    $a1 = Invoke-Api $BaseUrl 'POST' 'SurveyResponse' 'SaveSurveyResponse' @{ surveyId = $life; answers = @(@{ questionId = $qServe; optionId = $yes }, @{ questionId = $qIdeas; answerText = '  More youth events  ' }, @{ questionId = $qGroups; optionId = $choir }, @{ questionId = $qGroups; optionId = $youth }) } $tokens.reader
    $a2 = Invoke-Api $BaseUrl 'POST' 'SurveyResponse' 'SaveSurveyResponse' @{ surveyId = $life; answers = @(@{ questionId = $qServe; optionId = $no }) } $tokens.reader
    $a3 = Invoke-Api $BaseUrl 'POST' 'SurveyResponse' 'SaveSurveyResponse' @{ surveyId = $life; answers = @(@{ questionId = $qServe; optionId = $no }, @{ questionId = $qGroups; optionId = $choir }) } $tokens.reader2
    $a4 = Invoke-Api $BaseUrl 'GET' 'SurveyResponse' 'GetOpenSurveys' $null $tokens.reader
    $a5 = Invoke-Api $BaseUrl 'GET' 'SurveyResponse' 'GetSurveyForm' $null $tokens.reader "?surveyId=$life"
    $listed = @($a4.Data.items)[0]
    Add-Case 'E12B-05' 'Answers: the parishioner answers (Read Only is enough); again; a second parishioner answers; the open list and the form show the survey answered with its date' '201 Saved successfully.; 409 You Have Already Answered This Survey.; 201; answered with a date; answered' "$($a1.Status) $($a1.Message); $($a2.Status) $($a2.Message); $($a3.Status); $(if ($listed.answered -and $listed.submittedAt) { 'answered with a date' } else { 'not answered' }); $(if ($a5.Data.answered) { 'answered' } else { 'not answered' })" ($a1.Status -eq 201 -and $a1.Message -eq 'Saved successfully.' -and $a2.Status -eq 409 -and $a2.Message -eq 'You Have Already Answered This Survey.' -and $a3.Status -eq 201 -and $listed.answered -and $listed.submittedAt -and $a5.Data.answered)
    #endregion

    #region E12B-06 results
    $res = Invoke-Api $BaseUrl 'GET' 'Survey' 'GetSurveyResults' $null $tokens.admin "?surveyId=$life"
    $rq = @($res.Data.questions)
    $serve = $rq | Where-Object { $_.id -eq $qServe }
    $groups = $rq | Where-Object { $_.id -eq $qGroups }
    $ideas = $rq | Where-Object { $_.id -eq $qIdeas }
    $counts = "Yes $((@($serve.options) | Where-Object { $_.optionText -eq 'Yes' }).answerCount), No $((@($serve.options) | Where-Object { $_.optionText -eq 'No' }).answerCount), Choir $((@($groups.options) | Where-Object { $_.optionText -eq 'Choir' }).answerCount), Youth $((@($groups.options) | Where-Object { $_.optionText -eq 'Youth' }).answerCount), Altar $((@($groups.options) | Where-Object { $_.optionText -eq 'Altar' }).answerCount)"
    $txt = Invoke-Api $BaseUrl 'GET' 'Survey' 'GetSurveyTextAnswers' $null $tokens.admin "?questionId=$qIdeas"
    $other = Invoke-Api $BaseUrl 'GET' 'Survey' 'GetSurveyResults' $null $tokens.admin2 "?surveyId=$life"
    $otherText = Invoke-Api $BaseUrl 'GET' 'Survey' 'GetSurveyTextAnswers' $null $tokens.admin2 "?questionId=$qIdeas"
    $grid = Invoke-Api $BaseUrl 'GET' 'Survey' 'GetSurveys' $null $tokens.admin "?search=Parish%20Life"
    $noName = $res.Raw -notlike "*$($mail.reader)*" -and $res.Raw -notlike '*Reader*' -and $txt.Raw -notlike '*Reader*'
    Add-Case 'E12B-06' 'Results: the counts (2 responses; serve 2, ideas 1, groups 2; each option); the text answers (trimmed); the results and text answers by parish two; the survey grid response count; no name in the answers' "2 responses; 2 / 1 / 2; Yes 1, No 1, Choir 2, Youth 1, Altar 0; 1 text: More youth events; 404; 0 rows; 2; no name" "$($res.Data.responseCount) responses; $($serve.answerCount) / $($ideas.answerCount) / $($groups.answerCount); $counts; $($txt.Data.totalCount) text: $(@($txt.Data.items)[0].answerText); $($other.Status); $($otherText.Data.totalCount) rows; $(@($grid.Data.items)[0].responseCount); $(if ($noName) { 'no name' } else { 'a name is shown' })" ($res.Data.responseCount -eq 2 -and $serve.answerCount -eq 2 -and $ideas.answerCount -eq 1 -and $groups.answerCount -eq 2 -and $counts -eq 'Yes 1, No 1, Choir 2, Youth 1, Altar 0' -and $txt.Data.totalCount -eq 1 -and @($txt.Data.items)[0].answerText -eq 'More youth events' -and $other.Status -eq 404 -and $otherText.Data.totalCount -eq 0 -and @($grid.Data.items)[0].responseCount -eq 2 -and $noName)
    #endregion

    #region E12B-07 an option removed after answers
    $e1 = Invoke-Api $BaseUrl 'PUT' 'Survey' 'UpdateSurveyQuestion' @{ id = $qGroups; surveyId = $life; questionText = 'Which groups interest you?'; fieldType = 3; isRequired = $false; options = @('Youth', 'Altar', 'Readers') } $tokens.admin
    $res2 = Invoke-Api $BaseUrl 'GET' 'Survey' 'GetSurveyResults' $null $tokens.admin "?surveyId=$life"
    $g2 = @((@($res2.Data.questions) | Where-Object { $_.id -eq $qGroups }).options)
    $choirRow = $g2 | Where-Object { $_.optionText -eq 'Choir' }
    $form2 = Invoke-Api $BaseUrl 'GET' 'SurveyResponse' 'GetSurveyForm' $null $tokens.reader "?surveyId=$life"
    $formGroups = @((@($form2.Data.questions) | Where-Object { $_.id -eq $qGroups }).options | ForEach-Object { $_.optionText })
    Add-Case 'E12B-07' 'An option removed after answers: the results keep Choir as removed with its 2 answers; the form offers Youth, Altar, Readers' "200; Choir removed 2; Youth, Altar, Readers" "$($e1.Status); Choir $(if ($choirRow.isRemoved) { 'removed' } else { 'live' }) $($choirRow.answerCount); $($formGroups -join ', ')" ($e1.Status -eq 200 -and $choirRow.isRemoved -and $choirRow.answerCount -eq 2 -and ($formGroups -join ', ') -eq 'Youth, Altar, Readers')
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DELETE a FROM Parish.SurveyAnswer AS a INNER JOIN Parish.SurveyResponse AS r ON r.Id = a.ResponseId INNER JOIN Parish.Survey AS s ON s.Id = r.SurveyId INNER JOIN dbo.Parish AS p ON p.Id = s.ParishId WHERE p.DioceseId = @DioceseId;
DELETE r FROM Parish.SurveyResponse AS r INNER JOIN Parish.Survey AS s ON s.Id = r.SurveyId INNER JOIN dbo.Parish AS p ON p.Id = s.ParishId WHERE p.DioceseId = @DioceseId;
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
    Add-Case 'E12B-99' 'Cleanup: the test diocese, parishes, role, rights, surveys, questions, options, responses, answers and accounts are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 260
$results | Where-Object { $_.Status -ne 'Pass' } | Format-List Id, Expected, Actual | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
