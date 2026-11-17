# End-to-end checks of Diocese phase 2, item 2.7 (Import Vicariate: template, validate, commit) against a running Diocese API and a database that scripts 001 to 078 and
# 1.GoLiveScript/001 were applied to. Usage (the API must be running; direct: http://localhost:5083, through the gateway: http://localhost:5080/diocese):
#   $env:E2E_ADMIN_EMAIL = '<diocese administrator e-mail>'; $env:E2E_ADMIN_PASSWORD = '<its password>'
#   powershell -File e2e-phase2-vicariate-import.ps1 [-BaseUrl http://localhost:5083] [-SqlServer .\SQLEXPRESS] [-Database optionccom_parish_local] [-UseUserSecrets]
# The database is reached with Windows authentication (-E) unless -UseUserSecrets is given (the connection string of the Diocese API user-secrets, the shared development server). No
# password is written to a file or printed. Run it against a temporary diocese on a shared server. The script creates a fictional pastor (e-mail ending @e2e.catholicconnect.local) and
# vicariates named "E2E Import ..." in the administrator's diocese, switches the id format of that diocese for one case, and removes or restores everything in the finally block
# (the vicariates, the pastor, the diocese settings row and the vicariate code counter as found, and the access right of the administrator's role on the Vicariate feature, 9).
param(
    [string]$BaseUrl = 'http://localhost:5083',
    [string]$SqlServer = '.\SQLEXPRESS',
    [string]$Database = 'optionccom_parish_local',
    [switch]$UseUserSecrets
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
$email = $env:E2E_ADMIN_EMAIL
$password = $env:E2E_ADMIN_PASSWORD
if (-not $email -or -not $password) { throw 'Set E2E_ADMIN_EMAIL and E2E_ADMIN_PASSWORD (the Diocese administrator) in the environment.' }
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')

#region Database access
$sqlArguments = @('-S', $SqlServer, '-d', $Database, '-C', '-I', '-b', '-W', '-h', '-1', '-s', '|')
if ($UseUserSecrets)
{
    $project = Join-Path $repo 'Source\Backend\src\Services\Diocese\CatholicConnect.Diocese.API'
    $line = (dotnet user-secrets list --project $project) | Where-Object { $_ -like 'ConnectionStrings:ConnString*' } | Select-Object -First 1
    if (-not $line) { throw 'ConnectionStrings:ConnString is not in the user-secrets of the Diocese API project.' }
    $parts = @{}
    foreach ($pair in $line.Substring($line.IndexOf('=') + 1).Trim().Split(';')) { if ($pair -match '^\s*([^=]+)=(.*)$') { $parts[$Matches[1].Trim().ToLower()] = $Matches[2].Trim() } }
    $server = $parts['server']; if (-not $server) { $server = $parts['data source'] }
    $db = $parts['database']; if (-not $db) { $db = $parts['initial catalog'] }
    $user = $parts['user id']; if (-not $user) { $user = $parts['uid'] }
    $env:SQLCMDPASSWORD = $parts['password']; if (-not $env:SQLCMDPASSWORD) { $env:SQLCMDPASSWORD = $parts['pwd'] }
    $sqlArguments = @('-S', $server, '-U', $user, '-d', $db, '-C', '-I', '-b', '-W', '-h', '-1', '-s', '|')
}
else
{
    $sqlArguments += '-E'
}

function Invoke-Sql([string]$query)
{
    $output = & sqlcmd @sqlArguments -Q "SET NOCOUNT ON; $query"
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $output" }
    return $output
}
#endregion

#region Helpers
$results = New-Object System.Collections.Generic.List[object]
function Add-Case([string]$id, [string]$case, [string]$expected, [string]$actual, [bool]$pass)
{
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Expected = $expected; Actual = $actual; Status = $(if ($pass) { 'Pass' } else { 'Fail' }) })
}

function ConvertTo-Response($status, $raw, $type)
{
    $parsed = $null
    if ($raw -is [string] -and $raw) { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = $status; Raw = $raw; Type = [string]$type; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }) }
}

function Invoke-Api([string]$method, [string]$controller, [string]$action, $body, [string]$token)
{
    $headers = @{}
    if ($token) { $headers['Authorization'] = "Bearer $token" }
    $arguments = @{ Uri = "$BaseUrl/api/v1/$controller/$action"; Method = $method; Headers = $headers; UseBasicParsing = $true }
    if ($null -ne $body) { $arguments['Body'] = ($body | ConvertTo-Json -Compress -Depth 5); $arguments['ContentType'] = 'application/json' }
    try { $response = Invoke-WebRequest @arguments; return ConvertTo-Response ([int]$response.StatusCode) $response.Content $response.Headers['Content-Type'] }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        $reader = New-Object System.IO.StreamReader($failure.GetResponseStream())
        return ConvertTo-Response ([int]$failure.StatusCode) $reader.ReadToEnd() ''
    }
}

function Invoke-Upload([string]$action, [string]$fileName, [byte[]]$content, [string]$token)
{
    # Windows PowerShell 5.1 has no -Form: the multipart body is built by hand (one file part named File).
    $boundary = "----e2e$([guid]::NewGuid().ToString('N'))"
    $head = [Text.Encoding]::ASCII.GetBytes("--$boundary`r`nContent-Disposition: form-data; name=`"File`"; filename=`"$fileName`"`r`nContent-Type: application/octet-stream`r`n`r`n")
    $tail = [Text.Encoding]::ASCII.GetBytes("`r`n--$boundary--`r`n")
    $body = New-Object byte[] ($head.Length + $content.Length + $tail.Length)
    [Array]::Copy($head, 0, $body, 0, $head.Length); [Array]::Copy($content, 0, $body, $head.Length, $content.Length); [Array]::Copy($tail, 0, $body, $head.Length + $content.Length, $tail.Length)
    $headers = @{}
    if ($token) { $headers['Authorization'] = "Bearer $token" }
    try { $response = Invoke-WebRequest -Uri "$BaseUrl/api/v1/VicariateImport/$action" -Method Post -Headers $headers -Body $body -ContentType "multipart/form-data; boundary=$boundary" -UseBasicParsing; return ConvertTo-Response ([int]$response.StatusCode) $response.Content '' }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        $reader = New-Object System.IO.StreamReader($failure.GetResponseStream())
        return ConvertTo-Response ([int]$failure.StatusCode) $reader.ReadToEnd() ''
    }
}

function New-Xlsx([object[][]]$rows)
{
    # A minimal workbook with one worksheet "Vicariate"; every cell is a shared string, so any reader opens it.
    $strings = New-Object System.Collections.Generic.List[string]
    $sheet = New-Object System.Text.StringBuilder
    [void]$sheet.Append('<?xml version="1.0" encoding="UTF-8" standalone="yes"?><worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><sheetData>')
    for ($r = 0; $r -lt $rows.Count; $r++)
    {
        [void]$sheet.Append("<row r=`"$($r + 1)`">")
        for ($c = 0; $c -lt $rows[$r].Count; $c++)
        {
            $value = $rows[$r][$c]
            if ($null -eq $value -or $value -eq '') { continue }
            $index = $strings.Count; $strings.Add([string]$value)
            [void]$sheet.Append("<c r=`"$([char](65 + $c))$($r + 1)`" t=`"s`"><v>$index</v></c>")
        }
        [void]$sheet.Append('</row>')
    }
    [void]$sheet.Append('</sheetData></worksheet>')
    $shared = New-Object System.Text.StringBuilder
    [void]$shared.Append("<?xml version=`"1.0`" encoding=`"UTF-8`" standalone=`"yes`"?><sst xmlns=`"http://schemas.openxmlformats.org/spreadsheetml/2006/main`" count=`"$($strings.Count)`" uniqueCount=`"$($strings.Count)`">")
    foreach ($s in $strings) { [void]$shared.Append('<si><t xml:space="preserve">' + [Security.SecurityElement]::Escape($s) + '</t></si>') }
    [void]$shared.Append('</sst>')
    $files = [ordered]@{
        '[Content_Types].xml' = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/><Override PartName="/xl/sharedStrings.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sharedStrings+xml"/></Types>'
        '_rels/.rels' = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>'
        'xl/workbook.xml' = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="Vicariate" sheetId="1" r:id="rId1"/></sheets></workbook>'
        'xl/_rels/workbook.xml.rels' = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/><Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/sharedStrings" Target="sharedStrings.xml"/></Relationships>'
        'xl/worksheets/sheet1.xml' = $sheet.ToString()
        'xl/sharedStrings.xml' = $shared.ToString()
    }
    $stream = New-Object System.IO.MemoryStream
    $zip = New-Object System.IO.Compression.ZipArchive($stream, [System.IO.Compression.ZipArchiveMode]::Create, $true)
    foreach ($name in $files.Keys)
    {
        $entry = $zip.CreateEntry($name)
        $writer = New-Object System.IO.StreamWriter($entry.Open(), (New-Object System.Text.UTF8Encoding $false))
        $writer.Write($files[$name]); $writer.Dispose()
    }
    $zip.Dispose()
    return , $stream.ToArray()
}

$headings = @('Vicariate Id', 'Vicariate Name *', 'Vicar General *', 'Start Date', 'Establishment Date *', 'Mobile Number *', 'Email *', 'Notes')
function Get-Count([string]$where) { return [int](Invoke-Sql "SELECT COUNT(*) FROM dbo.Vicariate WHERE DioceseId = $dioceseId AND IsDeleted = 0 AND $where") }
#endregion

$token = $null; $dioceseId = $null; $roleId = $null; $rightBefore = $null; $pastorId = $null; $settingBefore = $null; $counterBefore = $null
try
{
    #region Sign in and set up
    $signIn = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $email; password = $password } $null
    Add-Case 'IM-1' 'Sign in as the diocese administrator' '200 with a token' "$($signIn.Status)" ($signIn.Status -eq 200 -and $signIn.Data.token)
    $token = $signIn.Data.token
    if (-not $token) { throw 'Cannot continue without a token.' }
    $adminId = [int](Invoke-Sql "SELECT Id FROM dbo.UserDetails WHERE Email = N'$email' AND IsDeleted = 0")
    $dioceseId = [int](Invoke-Sql "SELECT DioceseId FROM dbo.UserDetails WHERE Id = $adminId")
    $roleId = [int]$signIn.Data.roles[0].roleId
    $rightBefore = (Invoke-Sql "SELECT AccessRight FROM Diocese.ModuleRight WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = 9")
    $settingBefore = (Invoke-Sql "SELECT CONCAT(IsAutoCode, '|', ISNULL(VicariatePrefix, N'')) FROM Diocese.DioceseSetting WHERE DioceseId = $dioceseId")
    $counterBefore = (Invoke-Sql "SELECT LastNumber FROM Diocese.CodeCounter WHERE DioceseId = $dioceseId AND CodeKind = 1")
    # A fictional pastor the vicariates can be given to.
    Invoke-Sql "DECLARE @pw varbinary(512); EXEC dbo.usp_Password_Encrypt @Password = N'E2e1!Pastor-Pass', @PasswordEncrypted = @pw OUTPUT; INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess) VALUES ($dioceseId, N'e2e.import.pastor@e2e.catholicconnect.local', @pw, N'E2E', N'Pastor', 6, 0)" | Out-Null
    $pastorId = [int](Invoke-Sql "SELECT Id FROM dbo.UserDetails WHERE Email = N'e2e.import.pastor@e2e.catholicconnect.local' AND DioceseId = $dioceseId")
    # Typed ids for the first cases.
    Invoke-Sql "MERGE Diocese.DioceseSetting AS t USING (SELECT $dioceseId AS DioceseId) AS s ON t.DioceseId = s.DioceseId WHEN MATCHED THEN UPDATE SET IsAutoCode = 0, VicariatePrefix = NULL WHEN NOT MATCHED THEN INSERT (DioceseId, IsAutoCode) VALUES ($dioceseId, 0);" | Out-Null
    #endregion

    #region Template and access
    foreach ($call in @(@('GET', 'GetVicariateTemplate'), @('POST', 'ValidateVicariateImport'), @('POST', 'CommitVicariateImport')))
    {
        $anonymous = Invoke-Api $call[0] 'VicariateImport' $call[1] $null $null
        Add-Case "IM-2$($call[1])" "Anonymous call to $($call[1]) is refused" '401' "$($anonymous.Status)" ($anonymous.Status -eq 401)
    }

    $template = Invoke-WebRequest -Uri "$BaseUrl/api/v1/VicariateImport/GetVicariateTemplate" -Headers @{ Authorization = "Bearer $token" } -UseBasicParsing
    $templateBytes = $template.Content
    $zipStream = New-Object System.IO.MemoryStream (, $templateBytes)
    $archive = New-Object System.IO.Compression.ZipArchive($zipStream, [System.IO.Compression.ZipArchiveMode]::Read)
    $workbookXml = (New-Object System.IO.StreamReader(($archive.GetEntry('xl/workbook.xml')).Open())).ReadToEnd()
    $archive.Dispose()
    Add-Case 'IM-3' 'The template is an xlsx with the three worksheets' '200 xlsx, nosniff, sheets Vicariate / Vicar General List / Instructions' "$($template.StatusCode) $($template.Headers['Content-Type']) nosniff=$($template.Headers['X-Content-Type-Options'])" ($template.StatusCode -eq 200 -and $template.Headers['Content-Type'] -like '*spreadsheetml.sheet*' -and $template.Headers['X-Content-Type-Options'] -eq 'nosniff' -and $workbookXml -like '*Vicariate*' -and $workbookXml -like '*Vicar General List*' -and $workbookXml -like '*Instructions*')
    #endregion

    #region Problems with the file itself
    $notXlsx = Invoke-Upload 'ValidateVicariateImport' 'vicariates.csv' ([Text.Encoding]::ASCII.GetBytes('a,b')) $token
    Add-Case 'IM-4' 'A file not named .xlsx' '400 File Must Be An Excel Workbook (.xlsx).' "$($notXlsx.Status) $($notXlsx.Raw)" ($notXlsx.Status -eq 400 -and $notXlsx.Raw -like '*File Must Be An Excel Workbook (.xlsx).*')
    $fake = Invoke-Upload 'ValidateVicariateImport' 'vicariates.xlsx' ([Text.Encoding]::ASCII.GetBytes('<html>not a zip</html>')) $token
    Add-Case 'IM-5' 'Text named .xlsx' '422 File Must Be An Excel Workbook (.xlsx).' "$($fake.Status) $($fake.Message)" ($fake.Status -eq 422 -and $fake.Message -eq 'File Must Be An Excel Workbook (.xlsx).')
    $wrongHeading = New-Xlsx @(, @('Id', 'Name', 'Vicar', 'Start', 'Est', 'Mobile', 'Email', 'Notes'))
    $heading = Invoke-Upload 'ValidateVicariateImport' 'vicariates.xlsx' $wrongHeading $token
    Add-Case 'IM-6' 'Wrong headings' '422 Heading Of Column A Must Be Vicariate Id.' "$($heading.Status) $($heading.Message)" ($heading.Status -eq 422 -and $heading.Message -eq 'Heading Of Column A Must Be Vicariate Id.')
    $onlyHeadings = New-Xlsx @(, $headings)
    $none = Invoke-Upload 'ValidateVicariateImport' 'vicariates.xlsx' $onlyHeadings $token
    Add-Case 'IM-7' 'Headings only' '422 The File Has No Data Rows.' "$($none.Status) $($none.Message)" ($none.Status -eq 422 -and $none.Message -eq 'The File Has No Data Rows.')
    #endregion

    #region Validate (typed ids)
    $good = New-Xlsx @($headings, @('E2E-V1', 'E2E Import North', "$pastorId`: E2E Pastor", '', '2001-02-03', '(555) 111-2222', 'e2e.import.north@e2e.catholicconnect.local', 'first'), @('E2E-V2', 'E2E Import South', "$pastorId", '1999-12-31', '2001-02-03', '(555) 111-3333', 'e2e.import.south@e2e.catholicconnect.local', ''))
    $valid = Invoke-Upload 'ValidateVicariateImport' 'vicariates.xlsx' $good $token
    Add-Case 'IM-8' 'Validate two good rows' '200 Data Validated Successfully., 2 rows, 0 errors' "$($valid.Status) $($valid.Message) total=$($valid.Data.totalRows) errors=$($valid.Data.errorRows)" ($valid.Status -eq 200 -and $valid.Message -eq 'Data Validated Successfully.' -and $valid.Data.totalRows -eq 2 -and $valid.Data.errorRows -eq 0)
    Add-Case 'IM-9' 'Validating saved nothing' '0 vicariates' "$(Get-Count "Name LIKE N'E2E Import%'")" ((Get-Count "Name LIKE N'E2E Import%'") -eq 0)

    $badRows = New-Xlsx @($headings, @('E2E-B1', '', "$pastorId", '', '2001-02-03', '(555) 111-2222', 'e2e.import.b1@e2e.catholicconnect.local', ''), @('E2E-B2', 'E2E Import Bad Phone', "$pastorId", '', '2001-02-03', '5551112222', 'e2e.import.b2@e2e.catholicconnect.local', ''), @('E2E-B3', 'E2E Import Bad Vicar', '99999999: Nobody', '', '2001-02-03', '(555) 111-2222', 'e2e.import.b3@e2e.catholicconnect.local', ''), @('E2E-B4', 'E2E Import Same Email', "$pastorId", '', '2001-02-03', '(555) 111-2222', 'e2e.import.b3@e2e.catholicconnect.local', ''), @('E2E-B5', 'E2E Import Future', "$pastorId", '', ((Get-Date).AddDays(10).ToString('yyyy-MM-dd')), '(555) 111-2222', 'e2e.import.b5@e2e.catholicconnect.local', ''))
    $invalid = Invoke-Upload 'ValidateVicariateImport' 'vicariates.xlsx' $badRows $token
    $messages = @($invalid.Data.errors | ForEach-Object { "$($_.rowNumber)|$($_.column)|$($_.message)" })
    Add-Case 'IM-10' 'Validate rows with errors: answered 200 with the counts' '200 Data Validated With Errors., 5 rows, 5 error rows' "$($invalid.Status) $($invalid.Message) total=$($invalid.Data.totalRows) errorRows=$($invalid.Data.errorRows)" ($invalid.Status -eq 200 -and $invalid.Message -eq 'Data Validated With Errors.' -and $invalid.Data.totalRows -eq 5 -and $invalid.Data.errorRows -eq 5)
    Add-Case 'IM-11' 'Each error names its row, column and message' 'name required, phone format, unknown vicar, repeated email, future date' ($messages -join ' ; ') (($messages -contains '2|Vicariate Name|Name Is Required.') -and ($messages -contains '3|Mobile Number|Mobile Number Must Be In The Format (999) 999-9999.') -and ($messages -contains '4|Vicar General|Vicar General Must Be A Pastor Of The Vicar General List Worksheet.') -and ($messages -contains '5|Email|Email Is Already Used In Row 4 Of This File.') -and ($messages -contains '6|Establishment Date|Establishment Date Cannot Be In The Future.'))

    $refused = Invoke-Upload 'CommitVicariateImport' 'vicariates.xlsx' $badRows $token
    Add-Case 'IM-12' 'Commit of a file with errors' '422 The File Has Errors. Nothing Was Imported., nothing saved' "$($refused.Status) $($refused.Message) rows=$(Get-Count "Name LIKE N'E2E Import%'")" ($refused.Status -eq 422 -and $refused.Message -eq 'The File Has Errors. Nothing Was Imported.' -and (Get-Count "Name LIKE N'E2E Import%'") -eq 0)
    #endregion

    #region Commit (typed ids) and duplicates
    $commit = Invoke-Upload 'CommitVicariateImport' 'vicariates.xlsx' $good $token
    Add-Case 'IM-13' 'Commit two good rows' '201 Imported Successfully., 2 rows' "$($commit.Status) $($commit.Message) rows=$($commit.Data.importedRows)" ($commit.Status -eq 201 -and $commit.Message -eq 'Imported Successfully.' -and $commit.Data.importedRows -eq 2)
    $saved = (Invoke-Sql "SELECT CONCAT(Code, '|', Name, '|', VicarId, '|', CONVERT(varchar(10), StartedOn, 23), '|', CONVERT(varchar(10), EstablishedOn, 23), '|', Mobile, '|', Email, '|', ISNULL(Notes, N'')) FROM dbo.Vicariate WHERE DioceseId = $dioceseId AND Name LIKE N'E2E Import%' AND IsDeleted = 0 ORDER BY Code")
    $savedText = ($saved -join ' ; ')
    Add-Case 'IM-14' 'The saved rows hold the file values (start date defaults to the establishment date)' "E2E-V1 North $pastorId 2001-02-03 2001-02-03; E2E-V2 South 1999-12-31" $savedText (($saved[0] -eq "E2E-V1|E2E Import North|$pastorId|2001-02-03|2001-02-03|(555) 111-2222|e2e.import.north@e2e.catholicconnect.local|first") -and ($saved[1] -like "E2E-V2|E2E Import South|$pastorId|1999-12-31|2001-02-03|(555) 111-3333|*"))

    $again = Invoke-Upload 'ValidateVicariateImport' 'vicariates.xlsx' $good $token
    $againMessages = @($again.Data.errors | ForEach-Object { "$($_.rowNumber)|$($_.column)|$($_.message)" })
    Add-Case 'IM-15' 'The same file again: id, name and e-mail already exist' 'both rows refused with the three messages' ($againMessages -join ' ; ') (($again.Data.errorRows -eq 2) -and ($againMessages -contains '2|Vicariate Id|A Vicariate With This Id Already Exists.') -and ($againMessages -contains '2|Vicariate Name|A Vicariate With This Name Already Exists.') -and ($againMessages -contains '3|Email|A Vicariate With This Email Already Exists.'))
    $againCommit = Invoke-Upload 'CommitVicariateImport' 'vicariates.xlsx' $good $token
    Add-Case 'IM-16' 'Commit of the same file again' '422 and still 2 vicariates' "$($againCommit.Status) rows=$(Get-Count "Name LIKE N'E2E Import%'")" ($againCommit.Status -eq 422 -and (Get-Count "Name LIKE N'E2E Import%'") -eq 2)
    #endregion

    #region Automatic ids
    $auto = Invoke-Api 'PUT' 'DioceseSetting' 'SaveSetting' @{ isAutoCode = $true; vicariatePrefix = 'E2EIMP'; parishPrefix = 'P'; missionParishPrefix = 'M'; staffPrefix = 'S' } $token
    $startNumber = [int](Invoke-Sql "SELECT ISNULL((SELECT LastNumber FROM Diocese.CodeCounter WHERE DioceseId = $dioceseId AND CodeKind = 1), 0)")
    $autoFile = New-Xlsx @($headings, @('IGNORED', 'E2E Import Auto One', "$pastorId", '', '2001-02-03', '(555) 111-4444', 'e2e.import.auto1@e2e.catholicconnect.local', ''), @('', 'E2E Import Auto Two', "$pastorId", '', '2001-02-03', '(555) 111-5555', 'e2e.import.auto2@e2e.catholicconnect.local', ''), @('', 'E2E Import Auto Three', "$pastorId", '', '2001-02-03', '(555) 111-6666', 'e2e.import.auto3@e2e.catholicconnect.local', ''))
    $autoValidate = Invoke-Upload 'ValidateVicariateImport' 'vicariates.xlsx' $autoFile $token
    $autoCommit = Invoke-Upload 'CommitVicariateImport' 'vicariates.xlsx' $autoFile $token
    $autoCodes = @(Invoke-Sql "SELECT Code FROM dbo.Vicariate WHERE DioceseId = $dioceseId AND Name LIKE N'E2E Import Auto%' AND IsDeleted = 0 ORDER BY Id")
    $expected = @(1, 2, 3 | ForEach-Object { "E2EIMP$($startNumber + $_)" })
    Add-Case 'IM-17' 'Automatic ids: the Id column is ignored and the ids follow the prefix in row order' "201 and codes $($expected -join ', ')" "$($autoValidate.Data.errorRows) errors, $($autoCommit.Status), codes $($autoCodes -join ', ')" ($autoValidate.Data.errorRows -eq 0 -and $autoCommit.Status -eq 201 -and (($autoCodes -join ',') -eq ($expected -join ',')))
    #endregion

    #region Rights are enforced on the server
    Invoke-Sql "UPDATE Diocese.ModuleRight SET AccessRight = 2 WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = 9" | Out-Null
    $roTemplate = Invoke-WebRequest -Uri "$BaseUrl/api/v1/VicariateImport/GetVicariateTemplate" -Headers @{ Authorization = "Bearer $token" } -UseBasicParsing
    $roValidate = Invoke-Upload 'ValidateVicariateImport' 'vicariates.xlsx' $good $token
    $roCommit = Invoke-Upload 'CommitVicariateImport' 'vicariates.xlsx' $good $token
    Add-Case 'IM-18' 'Read Only: the template works, validating and saving are refused' 'template 200, validate 403, commit 403' "$($roTemplate.StatusCode) $($roValidate.Status) $($roCommit.Status)" ($roTemplate.StatusCode -eq 200 -and $roValidate.Status -eq 403 -and $roCommit.Status -eq 403)
    Invoke-Sql "UPDATE Diocese.ModuleRight SET AccessRight = 0 WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = 9" | Out-Null
    try { $denyTemplate = (Invoke-WebRequest -Uri "$BaseUrl/api/v1/VicariateImport/GetVicariateTemplate" -Headers @{ Authorization = "Bearer $token" } -UseBasicParsing).StatusCode } catch { $denyTemplate = [int]$_.Exception.Response.StatusCode }
    Add-Case 'IM-19' 'Deny: even the template is refused' '403' "$denyTemplate" ($denyTemplate -eq 403)
    #endregion
}
finally
{
    #region Clean up
    if ($dioceseId)
    {
        Invoke-Sql "DELETE FROM dbo.Vicariate WHERE DioceseId = $dioceseId AND Name LIKE N'E2E Import%'" | Out-Null
        if ($pastorId) { Invoke-Sql "DELETE FROM dbo.UserDetails WHERE Id = $pastorId AND Email = N'e2e.import.pastor@e2e.catholicconnect.local'" | Out-Null }
        if ($null -ne $rightBefore -and "$rightBefore" -ne '') { Invoke-Sql "UPDATE Diocese.ModuleRight SET AccessRight = $rightBefore WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = 9" | Out-Null }
        if ($settingBefore) { $p = "$settingBefore".Split('|'); $prefix = if ($p[1]) { "N'$($p[1])'" } else { 'NULL' }; Invoke-Sql "UPDATE Diocese.DioceseSetting SET IsAutoCode = $($p[0]), VicariatePrefix = $prefix WHERE DioceseId = $dioceseId" | Out-Null }
        else { Invoke-Sql "DELETE FROM Diocese.DioceseSetting WHERE DioceseId = $dioceseId" | Out-Null }
        if ($counterBefore) { Invoke-Sql "UPDATE Diocese.CodeCounter SET LastNumber = $counterBefore WHERE DioceseId = $dioceseId AND CodeKind = 1" | Out-Null }
        else { Invoke-Sql "DELETE FROM Diocese.CodeCounter WHERE DioceseId = $dioceseId AND CodeKind = 1" | Out-Null }
    }
    #endregion
}

$results | Select-Object Id, Status, Case, @{ n = 'Actual'; e = { $a = [string]$_.Actual; if ($a.Length -gt 80) { $a.Substring(0, 80) + '...' } else { $a } } } | Format-Table -AutoSize | Out-String -Width 250 | Write-Host
$failed = @($results | Where-Object { $_.Status -ne 'Pass' })
Write-Host "Cases: $($results.Count), passed: $($results.Count - $failed.Count), failed: $($failed.Count)"
foreach ($f in $failed) { Write-Host ("FAIL $($f.Id): expected [$($f.Expected)] actual [$($f.Actual)]") }
if ($failed.Count -gt 0) { exit 1 }
