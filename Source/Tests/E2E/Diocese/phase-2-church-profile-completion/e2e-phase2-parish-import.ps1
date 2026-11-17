# End-to-end checks of Diocese phase 2, item 2.11 (Import Parish: template, validate, commit) against a running Diocese API and a database that scripts 001 to 079 and
# 1.GoLiveScript/001 were applied to. Usage (the API must be running; direct: http://localhost:5083, through the gateway: http://localhost:5080/diocese):
#   $env:E2E_ADMIN_EMAIL = '<diocese administrator e-mail>'; $env:E2E_ADMIN_PASSWORD = '<its password>'
#   powershell -File e2e-phase2-parish-import.ps1 [-BaseUrl http://localhost:5083] [-SqlServer .\SQLEXPRESS] [-Database optionccom_parish_local] [-UseUserSecrets]
# The database is reached with Windows authentication (-E) unless -UseUserSecrets is given (the connection string of the Diocese API user-secrets, the shared development server). No
# real password is written to a file or printed. Run it against a temporary diocese on a shared server. The script creates three fictional pastors (e-mail e2e.pimp.pastorN@e2e.catholicconnect.local),
# one vicariate "E2E PImp Vicariate" and parishes named "E2E PImp ..." with their administrator accounts (e2e.pimp.*@e2e.catholicconnect.local) in the administrator's diocese, switches the id
# format of that diocese for one case, and removes or restores everything in the finally block (the parishes, the accounts, the vicariate, the pastors, the diocese settings row, the parish code
# counter as found, and the access right of the administrator's role on the Parish feature, 10). The passwords used in the files are made up for this test only.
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
$mail = '@e2e.catholicconnect.local'
$pass1 = 'E2e!Pimp-Pass1'
$pass2 = 'E2e!Pimp-Pass2'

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
    try { $response = Invoke-WebRequest -Uri "$BaseUrl/api/v1/ParishImport/$action" -Method Post -Headers $headers -Body $body -ContentType "multipart/form-data; boundary=$boundary" -UseBasicParsing; return ConvertTo-Response ([int]$response.StatusCode) $response.Content '' }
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
    # A minimal workbook with one worksheet "Parish"; every cell is a shared string, so any reader opens it.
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
        'xl/workbook.xml' = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="Parish" sheetId="1" r:id="rId1"/></sheets></workbook>'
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

$headings = @('Parish Id', 'Parish Name *', 'Patron *', 'Vicariate Name', 'Establishment Date *', 'Pastor', 'Address Line 1 *', 'Address Line 2', 'City *', 'State *', 'Country *', 'Zip Code *', 'Mobile Number *', 'Email *', 'Administrator First Name *', 'Administrator Last Name *', 'Administrator Email *', 'Administrator Password *')
$stateName = ''; $countryName = ''

# One data row: every value has a valid default, a case overrides what it wants to break.
function New-ParishRow([hashtable]$overrides)
{
    $row = [ordered]@{ code = 'E2E-X'; name = 'E2E PImp Row'; patron = 'Saint Joseph'; vicariate = ''; established = '2001-02-03'; pastor = ''; address1 = '1 Main Road'; address2 = ''; city = 'Springfield'; state = $stateName; country = $countryName; zip = '12345'; mobile = '5551112222'; email = "e2e.pimp.x$mail"; adminFirst = 'Anna'; adminLast = 'Lee'; adminEmail = "e2e.pimp.x.admin$mail"; adminPassword = $pass1 }
    foreach ($key in $overrides.Keys) { $row[$key] = $overrides[$key] }
    return , @($row.Values | ForEach-Object { $_ })
}

function Get-Count([string]$where) { return [int](Invoke-Sql "SELECT COUNT(*) FROM dbo.Parish WHERE DioceseId = $dioceseId AND IsDeleted = 0 AND $where") }
#endregion

$token = $null; $dioceseId = $null; $roleId = $null; $rightBefore = $null; $settingBefore = $null; $counterBefore = $null; $pastorIds = @()
try
{
    #region Sign in and set up
    $signIn = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $email; password = $password } $null
    Add-Case 'PI-1' 'Sign in as the diocese administrator' '200 with a token' "$($signIn.Status)" ($signIn.Status -eq 200 -and $signIn.Data.token)
    $token = $signIn.Data.token
    if (-not $token) { throw 'Cannot continue without a token.' }
    $adminId = [int](Invoke-Sql "SELECT Id FROM dbo.UserDetails WHERE Email = N'$email' AND IsDeleted = 0")
    $dioceseId = [int](Invoke-Sql "SELECT DioceseId FROM dbo.UserDetails WHERE Id = $adminId")
    $roleId = [int]$signIn.Data.roles[0].roleId
    $rightBefore = (Invoke-Sql "SELECT AccessRight FROM Diocese.ModuleRight WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = 10")
    $settingBefore = (Invoke-Sql "SELECT CONCAT(IsAutoCode, '|', ISNULL(VicariatePrefix, N''), '|', ISNULL(ParishPrefix, N''), '|', ISNULL(MissionParishPrefix, N''), '|', ISNULL(StaffPrefix, N'')) FROM Diocese.DioceseSetting WHERE DioceseId = $dioceseId")
    $counterBefore = (Invoke-Sql "SELECT LastNumber FROM Diocese.CodeCounter WHERE DioceseId = $dioceseId AND CodeKind = 2")

    # Country, state and a state of another country (the lists of the template).
    $pair = @(Invoke-Sql "SELECT TOP 1 CONCAT(c.Id, '|', c.Name, '|', s.Name) FROM dbo.Country AS c INNER JOIN dbo.State AS s ON s.CountryId = c.Id WHERE c.IsActive = 1 AND s.IsActive = 1 ORDER BY c.Id, s.Id")[0].Split('|')
    $countryId = [int]$pair[0]; $countryName = $pair[1]; $stateName = $pair[2]
    $otherState = (@(Invoke-Sql "SELECT TOP 1 s.Name FROM dbo.State AS s WHERE s.CountryId <> $countryId AND s.IsActive = 1 AND s.Name <> N'$($stateName.Replace("'", "''"))' ORDER BY s.Id")[0]).Trim()

    # Three fictional pastors (two lead the imported parishes, one is the vicar of the fictional vicariate) and the vicariate.
    Invoke-Sql "DECLARE @pw varbinary(512); EXEC dbo.usp_Password_Encrypt @Password = N'E2e1!Pastor-Pass', @PasswordEncrypted = @pw OUTPUT; INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess) VALUES ($dioceseId, N'e2e.pimp.pastor1$mail', @pw, N'E2E', N'Pastor1', 6, 0), ($dioceseId, N'e2e.pimp.pastor2$mail', @pw, N'E2E', N'Pastor2', 6, 0), ($dioceseId, N'e2e.pimp.pastor3$mail', @pw, N'E2E', N'Pastor3', 6, 0)" | Out-Null
    $pastorIds = @(1, 2, 3 | ForEach-Object { [int](Invoke-Sql "SELECT Id FROM dbo.UserDetails WHERE Email = N'e2e.pimp.pastor$_$mail' AND DioceseId = $dioceseId") })
    $p1 = $pastorIds[0]; $p2 = $pastorIds[1]; $p3 = $pastorIds[2]
    Invoke-Sql "INSERT INTO dbo.Vicariate (DioceseId, Code, Name, VicarId, StartedOn, EstablishedOn, Mobile, Email) VALUES ($dioceseId, N'E2EPV1', N'E2E PImp Vicariate', $p3, '2000-01-01', '2000-01-01', N'(555) 000-0000', N'e2e.pimp.vic$mail')" | Out-Null
    $vicId = [int](Invoke-Sql "SELECT Id FROM dbo.Vicariate WHERE DioceseId = $dioceseId AND Name = N'E2E PImp Vicariate' AND IsDeleted = 0")
    # Typed ids for the first cases.
    Invoke-Sql "MERGE Diocese.DioceseSetting AS t USING (SELECT $dioceseId AS DioceseId) AS s ON t.DioceseId = s.DioceseId WHEN MATCHED THEN UPDATE SET IsAutoCode = 0 WHEN NOT MATCHED THEN INSERT (DioceseId, IsAutoCode) VALUES ($dioceseId, 0);" | Out-Null
    #endregion

    #region Template and access
    foreach ($call in @(@('GET', 'GetParishTemplate'), @('POST', 'ValidateParishImport'), @('POST', 'CommitParishImport')))
    {
        $anonymous = Invoke-Api $call[0] 'ParishImport' $call[1] $null $null
        Add-Case "PI-2$($call[1])" "Anonymous call to $($call[1]) is refused" '401' "$($anonymous.Status)" ($anonymous.Status -eq 401)
    }

    $template = Invoke-WebRequest -Uri "$BaseUrl/api/v1/ParishImport/GetParishTemplate" -Headers @{ Authorization = "Bearer $token" } -UseBasicParsing
    $zipStream = New-Object System.IO.MemoryStream (, $template.Content)
    $archive = New-Object System.IO.Compression.ZipArchive($zipStream, [System.IO.Compression.ZipArchiveMode]::Read)
    $workbookXml = (New-Object System.IO.StreamReader(($archive.GetEntry('xl/workbook.xml')).Open())).ReadToEnd()
    $allText = ($archive.Entries | ForEach-Object { (New-Object System.IO.StreamReader($_.Open())).ReadToEnd() }) -join ' '
    $archive.Dispose()
    $sheetsOk = $true
    foreach ($name in @('Parish', 'Vicariate List', 'Pastor List', 'Country List', 'State List', 'Instructions')) { if ($workbookXml -notlike "*$name*") { $sheetsOk = $false } }
    Add-Case 'PI-3' 'The template is an xlsx with the six worksheets' '200 xlsx, nosniff, the six sheets' "$($template.StatusCode) $($template.Headers['Content-Type']) nosniff=$($template.Headers['X-Content-Type-Options']) sheets=$sheetsOk" ($template.StatusCode -eq 200 -and $template.Headers['Content-Type'] -like '*spreadsheetml.sheet*' -and $template.Headers['X-Content-Type-Options'] -eq 'nosniff' -and $sheetsOk)
    Add-Case 'PI-3b' 'The lists of the template hold the fictional vicariate, the free pastors and the country' 'E2E PImp Vicariate, E2E Pastor1, E2E Pastor2, the country' "vicariate=$($allText -like '*E2E PImp Vicariate*') pastor1=$($allText -like '*E2E Pastor1*') country=$($allText -like "*$countryName*")" ($allText -like '*E2E PImp Vicariate*' -and $allText -like '*E2E Pastor1*' -and $allText -like '*E2E Pastor2*' -and $allText -like "*$countryName*")
    #endregion

    #region Problems with the file itself
    $notXlsx = Invoke-Upload 'ValidateParishImport' 'parishes.csv' ([Text.Encoding]::ASCII.GetBytes('a,b')) $token
    Add-Case 'PI-4' 'A file not named .xlsx' '400 File Must Be An Excel Workbook (.xlsx).' "$($notXlsx.Status) $($notXlsx.Raw)" ($notXlsx.Status -eq 400 -and $notXlsx.Raw -like '*File Must Be An Excel Workbook (.xlsx).*')
    $fake = Invoke-Upload 'ValidateParishImport' 'parishes.xlsx' ([Text.Encoding]::ASCII.GetBytes('<html>not a zip</html>')) $token
    Add-Case 'PI-5' 'Text named .xlsx' '422 File Must Be An Excel Workbook (.xlsx).' "$($fake.Status) $($fake.Message)" ($fake.Status -eq 422 -and $fake.Message -eq 'File Must Be An Excel Workbook (.xlsx).')
    $wrongHeading = New-Xlsx @(, @('Id', 'Name', 'Patron', 'Vicariate', 'Est', 'Pastor', 'A1', 'A2', 'City', 'State', 'Country', 'Zip', 'Mobile', 'Email', 'F', 'L', 'E', 'P'))
    $heading = Invoke-Upload 'ValidateParishImport' 'parishes.xlsx' $wrongHeading $token
    Add-Case 'PI-6' 'Wrong headings' '422 Heading Of Column A Must Be Parish Id.' "$($heading.Status) $($heading.Message)" ($heading.Status -eq 422 -and $heading.Message -eq 'Heading Of Column A Must Be Parish Id.')
    $legacy = New-Xlsx @(, @($headings[0..13]))
    $legacyAnswer = Invoke-Upload 'ValidateParishImport' 'parishes.xlsx' $legacy $token
    Add-Case 'PI-6b' 'The legacy 14-column file (no administrator columns)' '422 Heading Of Column O Must Be Administrator First Name *.' "$($legacyAnswer.Status) $($legacyAnswer.Message)" ($legacyAnswer.Status -eq 422 -and $legacyAnswer.Message -eq 'Heading Of Column O Must Be Administrator First Name *.')
    $onlyHeadings = New-Xlsx @(, $headings)
    $none = Invoke-Upload 'ValidateParishImport' 'parishes.xlsx' $onlyHeadings $token
    Add-Case 'PI-7' 'Headings only' '422 The File Has No Data Rows.' "$($none.Status) $($none.Message)" ($none.Status -eq 422 -and $none.Message -eq 'The File Has No Data Rows.')
    #endregion

    #region Validate (typed ids)
    $good = New-Xlsx @($headings,
        (New-ParishRow @{ code = 'E2E-P1'; name = 'E2E PImp North'; vicariate = "$vicId`: E2E PImp Vicariate"; pastor = "$p1`: E2E Pastor1"; email = "e2e.pimp.north$mail"; adminEmail = "e2e.pimp.admin1$mail"; adminPassword = $pass1 }),
        (New-ParishRow @{ code = 'E2E-P2'; name = 'E2E PImp South'; patron = 'Saint Mary'; vicariate = 'E2E PImp Vicariate'; established = '1999-12-31'; pastor = "$p2"; address2 = 'Flat 4'; zip = '12345-6789'; mobile = '(555) 111-3333'; email = "e2e.pimp.south$mail"; adminFirst = 'Ben'; adminEmail = "e2e.pimp.admin2$mail"; adminPassword = $pass2 }),
        (New-ParishRow @{ code = 'E2E-P3'; name = 'E2E PImp East'; email = "e2e.pimp.east$mail"; adminFirst = 'Cara'; adminEmail = "e2e.pimp.admin3$mail"; adminPassword = $pass1 }))
    $valid = Invoke-Upload 'ValidateParishImport' 'parishes.xlsx' $good $token
    Add-Case 'PI-8' 'Validate three good rows' '200 Data Validated Successfully., 3 rows, 0 errors' "$($valid.Status) $($valid.Message) total=$($valid.Data.totalRows) errors=$($valid.Data.errorRows)" ($valid.Status -eq 200 -and $valid.Message -eq 'Data Validated Successfully.' -and $valid.Data.totalRows -eq 3 -and $valid.Data.errorRows -eq 0)
    Add-Case 'PI-9' 'Validating saved nothing (no parish, no account)' '0 parishes, 0 accounts' "parishes=$(Get-Count "Name LIKE N'E2E PImp%'") accounts=$([int](Invoke-Sql "SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'e2e.pimp.admin%'"))" ((Get-Count "Name LIKE N'E2E PImp%'") -eq 0 -and [int](Invoke-Sql "SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'e2e.pimp.admin%'") -eq 0)

    $badRows = New-Xlsx @($headings,
        (New-ParishRow @{ code = 'E2E-B1'; name = ''; email = "e2e.pimp.b1$mail"; adminEmail = "e2e.pimp.b1.admin$mail" }),
        (New-ParishRow @{ code = 'E2E-B2'; name = 'E2E PImp Bad Zip'; zip = 'ABC'; email = "e2e.pimp.b2$mail"; adminEmail = "e2e.pimp.b2.admin$mail" }),
        (New-ParishRow @{ code = 'E2E-B3'; name = 'E2E PImp Bad Vicariate'; vicariate = '99999999: Nobody'; email = "e2e.pimp.b3$mail"; adminEmail = "e2e.pimp.b3.admin$mail" }),
        (New-ParishRow @{ code = 'E2E-B4'; name = 'E2E PImp Same Email'; email = "e2e.pimp.b3$mail"; adminEmail = "e2e.pimp.b4.admin$mail" }),
        (New-ParishRow @{ code = 'E2E-B5'; name = 'E2E PImp Future'; established = ((Get-Date).AddDays(10).ToString('yyyy-MM-dd')); email = "e2e.pimp.b5$mail"; adminEmail = "e2e.pimp.b5.admin$mail" }),
        (New-ParishRow @{ code = 'E2E-B6'; name = 'E2E PImp Weak Password'; email = "e2e.pimp.b6$mail"; adminEmail = "e2e.pimp.b6.admin$mail"; adminPassword = 'password' }),
        (New-ParishRow @{ code = 'E2E-B7'; name = 'E2E PImp Wrong State'; state = $otherState; email = "e2e.pimp.b7$mail"; adminEmail = "e2e.pimp.b7.admin$mail" }),
        (New-ParishRow @{ code = 'E2E-B8'; name = 'E2E PImp Bad Pastor'; pastor = '99999999'; email = "e2e.pimp.b8$mail"; adminEmail = "e2e.pimp.b8.admin$mail" }))
    $invalid = Invoke-Upload 'ValidateParishImport' 'parishes.xlsx' $badRows $token
    $messages = @($invalid.Data.errors | ForEach-Object { "$($_.rowNumber)|$($_.column)|$($_.message)" })
    Add-Case 'PI-10' 'Validate rows with errors: answered 200 with the counts' '200 Data Validated With Errors., 8 rows, 8 error rows' "$($invalid.Status) $($invalid.Message) total=$($invalid.Data.totalRows) errorRows=$($invalid.Data.errorRows)" ($invalid.Status -eq 200 -and $invalid.Message -eq 'Data Validated With Errors.' -and $invalid.Data.totalRows -eq 8 -and $invalid.Data.errorRows -eq 8)
    Add-Case 'PI-11' 'Each error names its row, column and message' 'name, zip, vicariate, repeated email, future date, weak password, wrong state, unknown pastor' ($messages -join ' ; ') (($messages -contains '2|Parish Name|Name Is Required.') -and ($messages -contains '3|Zip Code|Enter A Valid Zip Code.') -and ($messages -contains '4|Vicariate Name|Vicariate Must Be One Of The Vicariate List Worksheet.') -and ($messages -contains '5|Email|Email Is Already Used In Row 4 Of This File.') -and ($messages -contains '6|Establishment Date|Establishment Date Cannot Be In The Future.') -and ($messages -contains '7|Administrator Password|New Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.') -and ($messages -contains '8|State|State Must Be A State Of The Selected Country In The State List Worksheet.') -and ($messages -contains '9|Pastor|Pastor Must Be One Of The Pastor List Worksheet.'))

    $refused = Invoke-Upload 'CommitParishImport' 'parishes.xlsx' $badRows $token
    Add-Case 'PI-12' 'Commit of a file with errors' '422 The File Has Errors. Nothing Was Imported., nothing saved' "$($refused.Status) $($refused.Message) rows=$(Get-Count "Name LIKE N'E2E PImp%'")" ($refused.Status -eq 422 -and $refused.Message -eq 'The File Has Errors. Nothing Was Imported.' -and (Get-Count "Name LIKE N'E2E PImp%'") -eq 0)
    #endregion

    #region Commit (typed ids), the saved data and duplicates
    $commit = Invoke-Upload 'CommitParishImport' 'parishes.xlsx' $good $token
    Add-Case 'PI-13' 'Commit three good rows' '201 Imported Successfully., 3 rows' "$($commit.Status) $($commit.Message) rows=$($commit.Data.importedRows)" ($commit.Status -eq 201 -and $commit.Message -eq 'Imported Successfully.' -and $commit.Data.importedRows -eq 3)
    $saved = @(Invoke-Sql "SELECT CONCAT(p.Code, '|', p.Name, '|', p.Patron, '|', ISNULL(p.VicariateId, 0), '|', ISNULL(p.PastorId, 0), '|', CONVERT(varchar(10), p.StartedOn, 23), '|', CONVERT(varchar(10), p.EstablishedOn, 23), '|', p.ZipCode, '|', a.Email, '|', a.PrimaryRoleId, '|', a.ParishId - p.Id, '|', ISNULL(CAST(a.Gender AS varchar(4)), 'null')) FROM dbo.Parish AS p INNER JOIN dbo.UserDetails AS a ON a.Id = p.AdminUserId WHERE p.DioceseId = $dioceseId AND p.Name LIKE N'E2E PImp%' AND p.IsDeleted = 0 ORDER BY p.Code")
    Add-Case 'PI-14' 'The saved parishes hold the file values; the start date is the establishment date; the account is the administrator of its parish with no gender' "three rows as in the file" ($saved -join ' ; ') (($saved.Count -eq 3) -and ($saved[0] -eq "E2E-P1|E2E PImp North|Saint Joseph|$vicId|$p1|2001-02-03|2001-02-03|12345|e2e.pimp.admin1$mail|1|0|null") -and ($saved[1] -eq "E2E-P2|E2E PImp South|Saint Mary|$vicId|$p2|1999-12-31|1999-12-31|12345-6789|e2e.pimp.admin2$mail|1|0|null") -and ($saved[2] -eq "E2E-P3|E2E PImp East|Saint Joseph|0|0|2001-02-03|2001-02-03|12345|e2e.pimp.admin3$mail|1|0|null"))
    $match = @(Invoke-Sql "SELECT CONCAT(dbo.fn_PasswordMatches(PasswordEncrypted, N'$pass1'), dbo.fn_PasswordMatches(PasswordEncrypted, N'$pass2'), dbo.fn_PasswordMatches(PasswordEncrypted, N'wrong')) FROM dbo.UserDetails WHERE Email IN (N'e2e.pimp.admin1$mail', N'e2e.pimp.admin2$mail') ORDER BY Email")
    Add-Case 'PI-15' 'The administrators passwords were stored encrypted and match what the file held (admin1 = pass 1, admin2 = pass 2, a wrong one never)' '100 then 010' ($match -join ' ; ') (($match.Count -eq 2) -and $match[0] -eq '100' -and $match[1] -eq '010')
    $pastorLink = @(Invoke-Sql "SELECT CAST(u.ParishId - p.Id AS varchar(10)) FROM dbo.UserDetails AS u INNER JOIN dbo.Parish AS p ON p.PastorId = u.Id WHERE u.Id IN ($p1, $p2) AND p.IsDeleted = 0 ORDER BY u.Id")
    Add-Case 'PI-16' 'The pastors are linked to their parishes (UserDetails.ParishId)' '0, 0' ($pastorLink -join ', ') ($pastorLink.Count -eq 2 -and $pastorLink[0] -eq '0' -and $pastorLink[1] -eq '0')
    $leak = ($valid.Raw + $invalid.Raw + $refused.Raw + $commit.Raw)
    Add-Case 'PI-17' 'No answer of validate or commit contains an administrator password' 'none of the passwords appears' "pass1=$($leak -like "*$pass1*") pass2=$($leak -like "*$pass2*") weak=$($leak -like '*"password"*')" ($leak -notlike "*$pass1*" -and $leak -notlike "*$pass2*" -and $leak -notlike '*"password"*')

    $again = Invoke-Upload 'ValidateParishImport' 'parishes.xlsx' $good $token
    $againMessages = @($again.Data.errors | ForEach-Object { "$($_.rowNumber)|$($_.column)|$($_.message)" })
    Add-Case 'PI-18' 'The same file again: the pastors are no longer free, id, e-mail and login already exist' 'rows 2 and 3 pastor refused; row 4 id, email and administrator email refused' ($againMessages -join ' ; ') (($again.Data.errorRows -eq 3) -and ($againMessages -contains '2|Pastor|Pastor Must Be One Of The Pastor List Worksheet.') -and ($againMessages -contains '3|Pastor|Pastor Must Be One Of The Pastor List Worksheet.') -and ($againMessages -contains '4|Parish Id|A Parish Or Mission Parish With This Id Already Exists.') -and ($againMessages -contains '4|Email|A Parish Or Mission Parish With This Email Already Exists.') -and ($againMessages -contains '4|Administrator Email|An Account With This Login Email Already Exists.'))
    $againCommit = Invoke-Upload 'CommitParishImport' 'parishes.xlsx' $good $token
    Add-Case 'PI-19' 'Commit of the same file again' '422 and still 3 parishes' "$($againCommit.Status) rows=$(Get-Count "Name LIKE N'E2E PImp%'")" ($againCommit.Status -eq 422 -and (Get-Count "Name LIKE N'E2E PImp%'") -eq 3)

    $dbOnly = New-Xlsx @($headings, (New-ParishRow @{ code = 'E2E-P1'; name = 'E2E PImp Db Duplicates'; email = "e2e.pimp.north$mail"; adminEmail = "e2e.pimp.admin1$mail" }))
    $dbOnlyAnswer = Invoke-Upload 'ValidateParishImport' 'parishes.xlsx' $dbOnly $token
    $dbOnlyMessages = @($dbOnlyAnswer.Data.errors | ForEach-Object { "$($_.rowNumber)|$($_.column)|$($_.message)" })
    Add-Case 'PI-20' 'A row that only collides with saved data: the database reports id, e-mail and login' '2|Parish Id, 2|Email, 2|Administrator Email' ($dbOnlyMessages -join ' ; ') (($dbOnlyAnswer.Data.errorRows -eq 1) -and ($dbOnlyMessages -contains '2|Parish Id|A Parish Or Mission Parish With This Id Already Exists.') -and ($dbOnlyMessages -contains '2|Email|A Parish Or Mission Parish With This Email Already Exists.') -and ($dbOnlyMessages -contains '2|Administrator Email|An Account With This Login Email Already Exists.'))
    #endregion

    #region Automatic ids
    $auto = Invoke-Api 'PUT' 'DioceseSetting' 'SaveSetting' @{ isAutoCode = $true; vicariatePrefix = 'V'; parishPrefix = 'E2EPIMP'; missionParishPrefix = 'M'; staffPrefix = 'S' } $token
    $startNumber = [int](Invoke-Sql "SELECT ISNULL((SELECT LastNumber FROM Diocese.CodeCounter WHERE DioceseId = $dioceseId AND CodeKind = 2), 0)")
    $autoFile = New-Xlsx @($headings,
        (New-ParishRow @{ code = 'IGNORED'; name = 'E2E PImp Auto One'; email = "e2e.pimp.auto1$mail"; adminEmail = "e2e.pimp.auto1.admin$mail" }),
        (New-ParishRow @{ code = ''; name = 'E2E PImp Auto Two'; email = "e2e.pimp.auto2$mail"; adminEmail = "e2e.pimp.auto2.admin$mail" }),
        (New-ParishRow @{ code = ''; name = 'E2E PImp Auto Three'; email = "e2e.pimp.auto3$mail"; adminEmail = "e2e.pimp.auto3.admin$mail" }))
    $autoValidate = Invoke-Upload 'ValidateParishImport' 'parishes.xlsx' $autoFile $token
    $autoCommit = Invoke-Upload 'CommitParishImport' 'parishes.xlsx' $autoFile $token
    $autoCodes = @(Invoke-Sql "SELECT Code FROM dbo.Parish WHERE DioceseId = $dioceseId AND Name LIKE N'E2E PImp Auto%' AND IsDeleted = 0 ORDER BY Id")
    $expected = @(1, 2, 3 | ForEach-Object { "E2EPIMP$($startNumber + $_)" })
    Add-Case 'PI-21' 'Automatic ids: the Id column is ignored and the ids follow the prefix in row order' "201 and codes $($expected -join ', ')" "settings $($auto.Status), $($autoValidate.Data.errorRows) errors, $($autoCommit.Status), codes $($autoCodes -join ', ')" ($auto.Status -eq 200 -and $autoValidate.Data.errorRows -eq 0 -and $autoCommit.Status -eq 201 -and (($autoCodes -join ',') -eq ($expected -join ',')))
    #endregion

    #region Rights are enforced on the server
    Invoke-Sql "UPDATE Diocese.ModuleRight SET AccessRight = 2 WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = 10" | Out-Null
    $roTemplate = Invoke-WebRequest -Uri "$BaseUrl/api/v1/ParishImport/GetParishTemplate" -Headers @{ Authorization = "Bearer $token" } -UseBasicParsing
    $roValidate = Invoke-Upload 'ValidateParishImport' 'parishes.xlsx' $good $token
    $roCommit = Invoke-Upload 'CommitParishImport' 'parishes.xlsx' $good $token
    Add-Case 'PI-22' 'Read Only: the template works, validating and saving are refused' 'template 200, validate 403, commit 403' "$($roTemplate.StatusCode) $($roValidate.Status) $($roCommit.Status)" ($roTemplate.StatusCode -eq 200 -and $roValidate.Status -eq 403 -and $roCommit.Status -eq 403)
    Invoke-Sql "UPDATE Diocese.ModuleRight SET AccessRight = 0 WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = 10" | Out-Null
    try { $denyTemplate = (Invoke-WebRequest -Uri "$BaseUrl/api/v1/ParishImport/GetParishTemplate" -Headers @{ Authorization = "Bearer $token" } -UseBasicParsing).StatusCode } catch { $denyTemplate = [int]$_.Exception.Response.StatusCode }
    Add-Case 'PI-23' 'Deny: even the template is refused' '403' "$denyTemplate" ($denyTemplate -eq 403)
    #endregion
}
finally
{
    #region Clean up
    if ($dioceseId)
    {
        Invoke-Sql "UPDATE dbo.UserDetails SET ParishId = NULL WHERE ParishId IN (SELECT Id FROM dbo.Parish WHERE DioceseId = $dioceseId AND Name LIKE N'E2E PImp%')" | Out-Null
        Invoke-Sql "UPDATE dbo.Parish SET AdminUserId = NULL, PastorId = NULL WHERE DioceseId = $dioceseId AND Name LIKE N'E2E PImp%'" | Out-Null
        Invoke-Sql "DELETE FROM dbo.Parish WHERE DioceseId = $dioceseId AND Name LIKE N'E2E PImp%'" | Out-Null
        Invoke-Sql "DELETE FROM dbo.Vicariate WHERE DioceseId = $dioceseId AND Name = N'E2E PImp Vicariate'" | Out-Null
        Invoke-Sql "DELETE FROM dbo.UserDetails WHERE DioceseId = $dioceseId AND Email LIKE N'e2e.pimp.%$mail'" | Out-Null
        if ($null -ne $rightBefore -and "$rightBefore" -ne '') { Invoke-Sql "UPDATE Diocese.ModuleRight SET AccessRight = $rightBefore WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = 10" | Out-Null }
        if ($settingBefore)
        {
            $p = "$settingBefore".Split('|')
            $prefixes = 1..4 | ForEach-Object { if ($p[$_]) { "N'$($p[$_])'" } else { 'NULL' } }
            Invoke-Sql "UPDATE Diocese.DioceseSetting SET IsAutoCode = $($p[0]), VicariatePrefix = $($prefixes[0]), ParishPrefix = $($prefixes[1]), MissionParishPrefix = $($prefixes[2]), StaffPrefix = $($prefixes[3]) WHERE DioceseId = $dioceseId" | Out-Null
        }
        else { Invoke-Sql "DELETE FROM Diocese.DioceseSetting WHERE DioceseId = $dioceseId" | Out-Null }
        if ($counterBefore) { Invoke-Sql "UPDATE Diocese.CodeCounter SET LastNumber = $counterBefore WHERE DioceseId = $dioceseId AND CodeKind = 2" | Out-Null }
        else { Invoke-Sql "DELETE FROM Diocese.CodeCounter WHERE DioceseId = $dioceseId AND CodeKind = 2" | Out-Null }
    }
    #endregion
}

$results | Select-Object Id, Status, Case, @{ n = 'Actual'; e = { $a = [string]$_.Actual; if ($a.Length -gt 80) { $a.Substring(0, 80) + '...' } else { $a } } } | Format-Table -AutoSize | Out-String -Width 250 | Write-Host
$failed = @($results | Where-Object { $_.Status -ne 'Pass' })
Write-Host "Cases: $($results.Count), passed: $($results.Count - $failed.Count), failed: $($failed.Count)"
foreach ($f in $failed) { Write-Host ("FAIL $($f.Id): expected [$($f.Expected)] actual [$($f.Actual)]") }
if ($failed.Count -gt 0) { exit 1 }
