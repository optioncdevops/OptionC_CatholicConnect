# End-to-end checks of Diocese phase 4, item 3.9 (Import Staff: template, validate, commit with one default password) against a running Diocese API and a database that scripts 001 to 087 and
# 1.GoLiveScript/001 were applied to. Usage (the API must be running; direct: http://localhost:5083, through the gateway: http://localhost:5080/diocese):
#   $env:E2E_ADMIN_EMAIL = '<diocese administrator e-mail>'; $env:E2E_ADMIN_PASSWORD = '<its password>'
#   powershell -File e2e-phase4-staff-import.ps1 [-BaseUrl http://localhost:5083] [-SqlServer .\SQLEXPRESS] [-Database optionccom_parish_local] [-UseUserSecrets]
# The database is reached with Windows authentication (-E) unless -UseUserSecrets is given (the connection string of the Diocese API user-secrets, the shared development server). No real
# password is written to a file or printed. Run it against a temporary diocese on a shared server. The script creates fictional staff (login e-mail e2e.simp.*@e2e.catholicconnect.local), a role
# "E2E SImp Role", a parish "E2E SImp Parish" with a mission parish "E2E SImp Mission" in the administrator's diocese, switches the code format of that diocese for one case, and removes or restores
# everything in the finally block (the staff, their people, role rows and accounts, the role, the parishes, the diocese settings row, the staff code counter as found, and the access right of the
# administrator's role on the Staff feature, 17). The default password used here is made up for this test only.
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
$defaultPass = 'E2e!Staff-Imp1'
$otherPass = 'E2e!Staff-Imp2'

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

function Invoke-Upload([string]$action, [string]$fileName, [byte[]]$content, [string]$token, [hashtable]$fields = @{})
{
    # Windows PowerShell 5.1 has no -Form: the multipart body is built by hand (one file part named File, then the text fields).
    $boundary = "----e2e$([guid]::NewGuid().ToString('N'))"
    $stream = New-Object System.IO.MemoryStream
    $head = [Text.Encoding]::ASCII.GetBytes("--$boundary`r`nContent-Disposition: form-data; name=`"File`"; filename=`"$fileName`"`r`nContent-Type: application/octet-stream`r`n`r`n")
    $stream.Write($head, 0, $head.Length); $stream.Write($content, 0, $content.Length)
    foreach ($name in $fields.Keys)
    {
        $part = [Text.Encoding]::UTF8.GetBytes("`r`n--$boundary`r`nContent-Disposition: form-data; name=`"$name`"`r`n`r`n$($fields[$name])")
        $stream.Write($part, 0, $part.Length)
    }
    $tail = [Text.Encoding]::ASCII.GetBytes("`r`n--$boundary--`r`n")
    $stream.Write($tail, 0, $tail.Length)
    $headers = @{}
    if ($token) { $headers['Authorization'] = "Bearer $token" }
    try { $response = Invoke-WebRequest -Uri "$BaseUrl/api/v1/StaffImport/$action" -Method Post -Headers $headers -Body $stream.ToArray() -ContentType "multipart/form-data; boundary=$boundary" -UseBasicParsing; return ConvertTo-Response ([int]$response.StatusCode) $response.Content $response.Headers['Content-Type'] }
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
    # A minimal workbook with one worksheet "Staff"; every cell is a shared string, so any reader opens it.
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
        'xl/workbook.xml' = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="Staff" sheetId="1" r:id="rId1"/></sheets></workbook>'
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

$headings = @('Staff Id', 'First Name *', 'Last Name *', 'Gender *', 'Mobile Number *', 'Address Line 1 *', 'Address Line 2', 'City *', 'State *', 'Zip Code *', 'Country *', 'User Name *', 'Role', 'Birth Date', 'Contact Email', 'Blood Group', 'Parish', 'Mission Parish')
$stateName = ''; $countryName = ''

# One data row in the column order of the template: every value has a valid default, a case overrides what it wants to break.
function New-StaffRow([hashtable]$overrides)
{
    $row = [ordered]@{ code = 'E2E-X'; first = 'Pat'; last = 'Doe'; gender = 'Female'; mobile = '(555) 111-2222'; address1 = '1 Main Road'; address2 = ''; city = 'Springfield'; state = $stateName; zip = '12345'; country = $countryName; userName = 'e2e.simp.row@e2e.catholicconnect.local'; role = ''; birthDate = ''; contactEmail = ''; bloodGroup = ''; parish = ''; mission = '' }
    foreach ($key in $overrides.Keys) { $row[$key] = $overrides[$key] }
    return , @($row.Values | ForEach-Object { $_ })
}

function Get-Count([string]$where) { return [int](Invoke-Sql "SELECT COUNT(*) FROM Diocese.Staff AS s INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId WHERE s.DioceseId = $dioceseId AND s.IsDeleted = 0 AND u.IsDeleted = 0 AND $where") }
function Test-Anywhere([string]$text, [string[]]$secrets) { foreach ($s in $secrets) { if ($text -like "*$s*") { return $true } } return $false }
#endregion

$token = $null; $dioceseId = $null; $roleId = $null; $rightBefore = $null; $settingBefore = $null; $counterBefore = $null; $everything = ''
try
{
    #region Sign in and set up
    $signIn = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = $email; password = $password } $null
    Add-Case 'SI-1' 'Sign in as the diocese administrator' '200 with a token' "$($signIn.Status)" ($signIn.Status -eq 200 -and $signIn.Data.token)
    $token = $signIn.Data.token
    if (-not $token) { throw 'Cannot continue without a token.' }
    $adminId = [int](Invoke-Sql "SELECT Id FROM dbo.UserDetails WHERE Email = N'$email' AND IsDeleted = 0")
    $dioceseId = [int](Invoke-Sql "SELECT DioceseId FROM dbo.UserDetails WHERE Id = $adminId")
    $roleId = [int]$signIn.Data.roles[0].roleId
    $rightBefore = (Invoke-Sql "SELECT AccessRight FROM Diocese.ModuleRight WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = 17")
    $settingBefore = (Invoke-Sql "SELECT CONCAT(IsAutoCode, '|', ISNULL(VicariatePrefix, N''), '|', ISNULL(ParishPrefix, N''), '|', ISNULL(MissionParishPrefix, N''), '|', ISNULL(StaffPrefix, N'')) FROM Diocese.DioceseSetting WHERE DioceseId = $dioceseId")
    $counterBefore = (Invoke-Sql "SELECT LastNumber FROM Diocese.CodeCounter WHERE DioceseId = $dioceseId AND CodeKind = 4")

    $pair = @(Invoke-Sql "SELECT TOP 1 CONCAT(c.Id, '|', c.Name, '|', s.Name) FROM dbo.Country AS c INNER JOIN dbo.State AS s ON s.CountryId = c.Id WHERE c.IsActive = 1 AND s.IsActive = 1 ORDER BY c.Id, s.Id")[0].Split('|')
    $countryId = [int]$pair[0]; $countryName = $pair[1]; $stateName = $pair[2]
    $otherState = (@(Invoke-Sql "SELECT TOP 1 s.Name FROM dbo.State AS s WHERE s.CountryId <> $countryId AND s.IsActive = 1 AND s.Name <> N'$($stateName.Replace("'", "''"))' ORDER BY s.Id")[0]).Trim()
    $bloodGroup = (@(Invoke-Sql "SELECT TOP 1 Name FROM dbo.BloodGroup ORDER BY Id")[0]).Trim()

    # A role of the diocese, a parish and a mission parish of that parish.
    Invoke-Sql "INSERT INTO dbo.Role (Name, RoleType, DioceseId) VALUES (N'E2E SImp Role', 1, $dioceseId)" | Out-Null
    $extraRoleId = [int](Invoke-Sql "SELECT Id FROM dbo.Role WHERE DioceseId = $dioceseId AND Name = N'E2E SImp Role'")
    Invoke-Sql "INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled) VALUES ($dioceseId, N'E2ESIP1', N'E2E SImp Parish', N'St One', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'11111', $countryId, N'(111) 111-1111', N'e2e.simp.parish@e2e.catholicconnect.local', 0)" | Out-Null
    $parishId = [int](Invoke-Sql "SELECT Id FROM dbo.Parish WHERE DioceseId = $dioceseId AND Name = N'E2E SImp Parish' AND IsDeleted = 0")
    Invoke-Sql "INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled) VALUES ($dioceseId, $parishId, N'E2ESIM1', N'E2E SImp Mission', N'St Two', '2000-01-01', '2000-01-01', N'2 Road', N'Hamlet', N'11111', $countryId, N'(111) 111-1112', N'e2e.simp.mission@e2e.catholicconnect.local', 0)" | Out-Null
    $missionId = [int](Invoke-Sql "SELECT Id FROM dbo.Parish WHERE DioceseId = $dioceseId AND Name = N'E2E SImp Mission' AND IsDeleted = 0")
    # Typed codes for the first cases.
    Invoke-Sql "MERGE Diocese.DioceseSetting AS t USING (SELECT $dioceseId AS DioceseId) AS s ON t.DioceseId = s.DioceseId WHEN MATCHED THEN UPDATE SET IsAutoCode = 0 WHEN NOT MATCHED THEN INSERT (DioceseId, IsAutoCode) VALUES ($dioceseId, 0);" | Out-Null
    #endregion

    #region Template and access
    foreach ($call in @(@('GET', 'GetStaffTemplate'), @('POST', 'ValidateStaffImport'), @('POST', 'CommitStaffImport')))
    {
        $anonymous = Invoke-Api $call[0] 'StaffImport' $call[1] $null $null
        Add-Case "SI-2$($call[1])" "Anonymous call to $($call[1]) is refused" '401' "$($anonymous.Status)" ($anonymous.Status -eq 401)
    }

    $template = Invoke-WebRequest -Uri "$BaseUrl/api/v1/StaffImport/GetStaffTemplate" -Headers @{ Authorization = "Bearer $token" } -UseBasicParsing
    $zipStream = New-Object System.IO.MemoryStream (, $template.Content)
    $archive = New-Object System.IO.Compression.ZipArchive($zipStream, [System.IO.Compression.ZipArchiveMode]::Read)
    $workbookXml = (New-Object System.IO.StreamReader(($archive.GetEntry('xl/workbook.xml')).Open())).ReadToEnd()
    $allText = ($archive.Entries | ForEach-Object { (New-Object System.IO.StreamReader($_.Open())).ReadToEnd() }) -join ' '
    $archive.Dispose()
    $hasPasswordHeading = [bool]($allText -match '>\s*Password \*\s*<')
    $sheetsOk = $true
    foreach ($name in @('Staff', 'Role List', 'Blood Group List', 'Parish List', 'Mission Parish List', 'Country List', 'State List', 'Instructions')) { if ($workbookXml -notlike "*$name*") { $sheetsOk = $false } }
    Add-Case 'SI-3' 'The template is an xlsx with the eight worksheets and no password column' '200 xlsx, nosniff, the eight sheets, no Password heading' "$($template.StatusCode) $($template.Headers['Content-Type']) nosniff=$($template.Headers['X-Content-Type-Options']) sheets=$sheetsOk password=$hasPasswordHeading" ($template.StatusCode -eq 200 -and "$($template.Headers['Content-Type'])" -like '*spreadsheetml.sheet*' -and $template.Headers['X-Content-Type-Options'] -eq 'nosniff' -and $sheetsOk -and -not $hasPasswordHeading)
    Add-Case 'SI-3b' 'The lists of the template hold the fictional role, parish and mission parish, the blood group and the country' 'role, parish, mission, blood group, country' "role=$($allText -like '*E2E SImp Role*') parish=$($allText -like '*E2E SImp Parish*') mission=$($allText -like '*E2E SImp Mission*') blood=$($allText -like "*$bloodGroup*") country=$($allText -like "*$countryName*")" (($allText -like '*E2E SImp Role*') -and ($allText -like '*E2E SImp Parish*') -and ($allText -like '*E2E SImp Mission*') -and ($allText -like "*$countryName*"))
    #endregion

    #region Problems with the file itself
    $notXlsx = Invoke-Upload 'ValidateStaffImport' 'staff.csv' ([Text.Encoding]::ASCII.GetBytes('a,b')) $token
    Add-Case 'SI-4' 'A file not named .xlsx' '400 File Must Be An Excel Workbook (.xlsx).' "$($notXlsx.Status) $($notXlsx.Raw)" ($notXlsx.Status -eq 400 -and $notXlsx.Raw -like '*File Must Be An Excel Workbook (.xlsx).*')
    $fake = Invoke-Upload 'ValidateStaffImport' 'staff.xlsx' ([Text.Encoding]::ASCII.GetBytes('<html>not a zip</html>')) $token
    Add-Case 'SI-5' 'Text named .xlsx' '422 File Must Be An Excel Workbook (.xlsx).' "$($fake.Status) $($fake.Message)" ($fake.Status -eq 422 -and $fake.Message -eq 'File Must Be An Excel Workbook (.xlsx).')
    $wrongHeading = New-Xlsx @(, @('Id', 'First', 'Last', 'Gender', 'Mobile', 'A1', 'A2', 'City', 'State', 'Zip', 'Country', 'User', 'Role', 'Birth', 'Contact', 'Blood', 'Parish', 'Mission'))
    $heading = Invoke-Upload 'ValidateStaffImport' 'staff.xlsx' $wrongHeading $token
    Add-Case 'SI-6' 'Wrong headings' '422 Heading Of Column A Must Be Staff Id.' "$($heading.Status) $($heading.Message)" ($heading.Status -eq 422 -and $heading.Message -eq 'Heading Of Column A Must Be Staff Id.')
    $legacy = New-Xlsx @(, @(($headings[0..11]) + 'Password *'))
    $legacyAnswer = Invoke-Upload 'ValidateStaffImport' 'staff.xlsx' $legacy $token
    Add-Case 'SI-6b' 'The legacy file with a Password column in column M' '422 Heading Of Column M Must Be Role.' "$($legacyAnswer.Status) $($legacyAnswer.Message)" ($legacyAnswer.Status -eq 422 -and $legacyAnswer.Message -eq 'Heading Of Column M Must Be Role.')
    $onlyHeadings = New-Xlsx @(, $headings)
    $none = Invoke-Upload 'ValidateStaffImport' 'staff.xlsx' $onlyHeadings $token
    Add-Case 'SI-7' 'Headings only' '422 The File Has No Data Rows.' "$($none.Status) $($none.Message)" ($none.Status -eq 422 -and $none.Message -eq 'The File Has No Data Rows.')
    #endregion

    #region Validate (typed codes)
    $good = New-Xlsx @($headings,
        (New-StaffRow @{ code = 'E2E-S1'; first = 'Ann'; userName = "e2e.simp.ann$mail"; role = 'E2E SImp Role'; birthDate = '1985-04-23'; contactEmail = "e2e.simp.ann.contact$mail"; bloodGroup = $bloodGroup; parish = "$parishId`: E2E SImp Parish"; mission = "$missionId`: E2E SImp Mission" }),
        (New-StaffRow @{ code = 'E2E-S2'; first = 'Bob'; gender = 'male'; userName = "e2e.simp.bob$mail"; address2 = 'Flat 4'; zip = '12345-6789'; mobile = '(555) 111-3333' }),
        (New-StaffRow @{ code = 'E2E-S3'; first = 'Cara'; userName = "e2e.simp.cara$mail"; parish = 'E2E SImp Parish' }))
    $valid = Invoke-Upload 'ValidateStaffImport' 'staff.xlsx' $good $token
    Add-Case 'SI-8' 'Validate three good rows' '200 Data Validated Successfully., 3 rows, 0 errors' "$($valid.Status) $($valid.Message) total=$($valid.Data.totalRows) errors=$($valid.Data.errorRows)" ($valid.Status -eq 200 -and $valid.Message -eq 'Data Validated Successfully.' -and $valid.Data.totalRows -eq 3 -and $valid.Data.errorRows -eq 0)
    Add-Case 'SI-9' 'Validating saved nothing (no staff, no account)' '0 staff, 0 accounts' "staff=$(Get-Count "u.Email LIKE N'e2e.simp.%'") accounts=$([int](Invoke-Sql "SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'e2e.simp.%'"))" ((Get-Count "u.Email LIKE N'e2e.simp.%'") -eq 0 -and [int](Invoke-Sql "SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'e2e.simp.%'") -eq 0)

    $futureDate = (Get-Date).AddDays(10).ToString('yyyy-MM-dd')
    $badRows = New-Xlsx @($headings,
        (New-StaffRow @{ code = 'E2E-B1'; first = ''; userName = "e2e.simp.b1$mail" }),
        (New-StaffRow @{ code = 'E2E-B2'; zip = 'ABC'; userName = "e2e.simp.b2$mail" }),
        (New-StaffRow @{ code = 'E2E-B3'; role = 'Admin'; userName = "e2e.simp.b3$mail" }),
        (New-StaffRow @{ code = 'E2E-B4'; userName = "e2e.simp.b3$mail" }),
        (New-StaffRow @{ code = 'E2E-B5'; birthDate = $futureDate; userName = "e2e.simp.b5$mail" }),
        (New-StaffRow @{ code = 'E2E-B6'; mobile = '5551112222'; userName = "e2e.simp.b6$mail" }),
        (New-StaffRow @{ code = 'E2E-B7'; state = $otherState; userName = "e2e.simp.b7$mail" }),
        (New-StaffRow @{ code = 'E2E-B8'; gender = 'Other'; userName = "e2e.simp.b8$mail" }),
        (New-StaffRow @{ code = 'E2E-B9'; mission = '99999999: Nobody'; userName = "e2e.simp.b9$mail" }))
    $invalid = Invoke-Upload 'ValidateStaffImport' 'staff.xlsx' $badRows $token
    $messages = @($invalid.Data.errors | ForEach-Object { "$($_.rowNumber)|$($_.column)|$($_.message)" })
    Add-Case 'SI-10' 'Validate rows with errors: answered 200 with the counts' '200 Data Validated With Errors., 9 rows, 9 error rows' "$($invalid.Status) $($invalid.Message) total=$($invalid.Data.totalRows) errorRows=$($invalid.Data.errorRows)" ($invalid.Status -eq 200 -and $invalid.Message -eq 'Data Validated With Errors.' -and $invalid.Data.totalRows -eq 9 -and $invalid.Data.errorRows -eq 9)
    Add-Case 'SI-11' 'Each error names its row, column and message' 'first name, zip, role, repeated user name, future birth date, mobile format, wrong state, gender, mission parish' ($messages -join ' ; ') (($messages -contains '2|First Name|First Name Is Required.') -and ($messages -contains '3|Zip Code|Enter A Valid Zip Code.') -and ($messages -contains '4|Role|Role Must Be One Of The Role List Worksheet.') -and ($messages -contains '5|User Name|User Name Is Already Used In Row 4 Of This File.') -and ($messages -contains '6|Birth Date|Date Of Birth Cannot Be In The Future.') -and ($messages -contains '7|Mobile Number|Mobile Number Must Be In The Format (999) 999-9999.') -and ($messages -contains '9|Gender|Gender Must Be Male Or Female.') -and ($messages -contains '10|Mission Parish|Mission Parish Must Be One Of The Mission Parish List Worksheet And Belong To The Parish.') -and (@($messages | Where-Object { $_ -like '8|State|*' }).Count -eq 1))

    $refused = Invoke-Upload 'CommitStaffImport' 'staff.xlsx' $badRows $token @{ DefaultPassword = $defaultPass; ConfirmPassword = $defaultPass }
    Add-Case 'SI-12' 'Commit of a file with errors' '422 The File Has Errors. Nothing Was Imported., nothing saved' "$($refused.Status) $($refused.Message) rows=$(Get-Count "u.Email LIKE N'e2e.simp.%'")" ($refused.Status -eq 422 -and $refused.Message -eq 'The File Has Errors. Nothing Was Imported.' -and (Get-Count "u.Email LIKE N'e2e.simp.%'") -eq 0)
    $noPassword = Invoke-Upload 'CommitStaffImport' 'staff.xlsx' $good $token
    $weakPassword = Invoke-Upload 'CommitStaffImport' 'staff.xlsx' $good $token @{ DefaultPassword = 'password'; ConfirmPassword = 'password' }
    $mismatch = Invoke-Upload 'CommitStaffImport' 'staff.xlsx' $good $token @{ DefaultPassword = $defaultPass; ConfirmPassword = $otherPass }
    Add-Case 'SI-12b' 'Commit without a default password, with a weak one, or typed twice differently' '400 each, nothing saved' "$($noPassword.Status) $($weakPassword.Status) $($mismatch.Status) rows=$(Get-Count "u.Email LIKE N'e2e.simp.%'")" ($noPassword.Status -eq 400 -and $weakPassword.Status -eq 400 -and $mismatch.Status -eq 400 -and (Get-Count "u.Email LIKE N'e2e.simp.%'") -eq 0)
    Add-Case 'SI-12c' 'The password messages are the staff form messages' 'required, weak, do not match' "$($noPassword.Raw) | $($weakPassword.Raw) | $($mismatch.Raw)" (($noPassword.Raw -like '*Password Is Required.*') -and ($weakPassword.Raw -like '*New Password Must Contain*') -and ($mismatch.Raw -like '*Do Not Match*'))
    #endregion

    #region Commit (typed codes), the saved data and duplicates
    $commit = Invoke-Upload 'CommitStaffImport' 'staff.xlsx' $good $token @{ DefaultPassword = $defaultPass; ConfirmPassword = $defaultPass }
    Add-Case 'SI-13' 'Commit three good rows' '201 Imported Successfully., 3 rows' "$($commit.Status) $($commit.Message) rows=$($commit.Data.importedRows)" ($commit.Status -eq 201 -and $commit.Message -eq 'Imported Successfully.' -and $commit.Data.importedRows -eq 3)
    $saved = @(Invoke-Sql "SELECT CONCAT(s.Code, '|', u.FirstName, '|', u.Gender, '|', u.PrimaryRoleId, '|', u.HasDiocesePortalAccess, '|', ISNULL(CAST(u.ParishId AS varchar(10)), 'NULL'), '|', ISNULL(CAST(s.ParishId AS varchar(10)), 'NULL'), '|', ISNULL(CAST(p.MissionParishId AS varchar(10)), 'NULL'), '|', ISNULL(CONVERT(varchar(10), p.BirthDate, 23), 'NULL'), '|', ISNULL(p.ContactEmail, 'NULL'), '|', p.ZipCode, '|', p.Mobile) FROM Diocese.Staff AS s INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId INNER JOIN Diocese.Person AS p ON p.UserId = u.Id WHERE u.Email LIKE N'e2e.simp.%' AND s.IsDeleted = 0 ORDER BY s.Code")
    $expectedSaved = @("E2E-S1|Ann|1|$extraRoleId|1|NULL|$parishId|$missionId|1985-04-23|e2e.simp.ann.contact$mail|12345|(555) 111-2222", '', "E2E-S3|Cara|1|7|1|NULL|$parishId|NULL|NULL|NULL|12345|(555) 111-2222")
    $expectedSaved[1] = 'E2E-S2|Bob|0|7|1|NULL|NULL|NULL|NULL|NULL|12345-6789|(555) 111-3333'
    Add-Case 'SI-14' 'The saved staff hold the file values (role by name, gender, parish by id and by name, mission parish, birth date, contact e-mail); the account is a diocese account with no parish user' 'three rows as in the file' ($saved -join ' ; ') (($saved.Count -eq 3) -and ($saved[0] -eq $expectedSaved[0]) -and ($saved[1] -eq $expectedSaved[1]) -and ($saved[2] -eq $expectedSaved[2]))
    $roleRows = [int](Invoke-Sql "SELECT COUNT(*) FROM dbo.UserRole AS r INNER JOIN dbo.UserDetails AS u ON u.Id = r.UserId WHERE u.Email LIKE N'e2e.simp.%'")
    Add-Case 'SI-14b' 'Every imported account has its role row' '3 role rows' "$roleRows" ($roleRows -eq 3)
    $match = @(Invoke-Sql "SELECT CONCAT(dbo.fn_PasswordMatches(PasswordEncrypted, N'$defaultPass'), dbo.fn_PasswordMatches(PasswordEncrypted, N'$otherPass')) FROM dbo.UserDetails WHERE Email LIKE N'e2e.simp.%' AND IsDeleted = 0")
    Add-Case 'SI-15' 'Every imported account was stored with the encrypted default password, and not with any other' '10 for all three accounts' ($match -join ', ') ($match.Count -eq 3 -and @($match | Where-Object { $_ -ne '10' }).Count -eq 0)
    $everything = $valid.Raw + $invalid.Raw + $refused.Raw + $commit.Raw + $noPassword.Raw + $weakPassword.Raw + $mismatch.Raw
    Add-Case 'SI-16' 'No answer of validate or commit contains a password' 'none of the passwords appears' "default=$($everything -like "*$defaultPass*") other=$($everything -like "*$otherPass*") weak=$($everything -like '*"password"*')" ($everything -notlike "*$defaultPass*" -and $everything -notlike "*$otherPass*" -and $everything -notlike '*"password"*')
    $signAnn = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = "e2e.simp.ann$mail"; password = $defaultPass } $null
    $signBad = Invoke-Api 'POST' 'Authentication' 'SignIn' @{ email = "e2e.simp.ann$mail"; password = $otherPass } $null
    Add-Case 'SI-17' 'An imported account signs in with the default password and not with another' 'sign-in answers 200 with a token, a wrong password does not' "good=$($signAnn.Status) bad=$($signBad.Status)" (($signAnn.Status -eq 200 -and $signAnn.Data.token) -and $signBad.Status -ne 200)

    $again = Invoke-Upload 'ValidateStaffImport' 'staff.xlsx' $good $token
    $againMessages = @($again.Data.errors | ForEach-Object { "$($_.rowNumber)|$($_.column)|$($_.message)" })
    Add-Case 'SI-18' 'The same file again: every user name and code is already used' 'three rows, each with user name and code refused' ($againMessages -join ' ; ') (($again.Data.errorRows -eq 3) -and ($againMessages -contains '2|User Name|Login Email Already Exists.') -and ($againMessages -contains '2|Staff Id|Staff Id Already Exists.') -and ($againMessages -contains '4|User Name|Login Email Already Exists.'))
    $againCommit = Invoke-Upload 'CommitStaffImport' 'staff.xlsx' $good $token @{ DefaultPassword = $defaultPass; ConfirmPassword = $defaultPass }
    Add-Case 'SI-19' 'Commit of the same file again' '422 and still 3 staff' "$($againCommit.Status) rows=$(Get-Count "u.Email LIKE N'e2e.simp.%'")" ($againCommit.Status -eq 422 -and (Get-Count "u.Email LIKE N'e2e.simp.%'") -eq 3)

    $dbOnly = New-Xlsx @($headings, (New-StaffRow @{ code = 'E2E-DB'; userName = "e2e.simp.fresh$mail"; contactEmail = "e2e.simp.ann.contact$mail" }), (New-StaffRow @{ code = 'E2E-DB2'; userName = "e2e.simp.ann$mail" }))
    $dbOnlyAnswer = Invoke-Upload 'ValidateStaffImport' 'staff.xlsx' $dbOnly $token
    $dbOnlyMessages = @($dbOnlyAnswer.Data.errors | ForEach-Object { "$($_.rowNumber)|$($_.column)|$($_.message)" })
    Add-Case 'SI-20' 'Rows that only collide with saved data: the database reports the contact e-mail and the user name' '2|Contact Email, 3|User Name' ($dbOnlyMessages -join ' ; ') (($dbOnlyAnswer.Data.errorRows -eq 2) -and ($dbOnlyMessages -contains '2|Contact Email|Contact Email Already Exists.') -and ($dbOnlyMessages -contains '3|User Name|Login Email Already Exists.'))
    #endregion

    #region Automatic codes
    $auto = Invoke-Api 'PUT' 'DioceseSetting' 'SaveSetting' @{ isAutoCode = $true; vicariatePrefix = 'V'; parishPrefix = 'P'; missionParishPrefix = 'M'; staffPrefix = 'E2ESIMP' } $token
    $startNumber = [int](Invoke-Sql "SELECT ISNULL((SELECT LastNumber FROM Diocese.CodeCounter WHERE DioceseId = $dioceseId AND CodeKind = 4), 0)")
    $autoFile = New-Xlsx @($headings,
        (New-StaffRow @{ code = 'IGNORED'; first = 'Auto'; last = 'One'; userName = "e2e.simp.auto1$mail" }),
        (New-StaffRow @{ code = ''; first = 'Auto'; last = 'Two'; userName = "e2e.simp.auto2$mail" }),
        (New-StaffRow @{ code = ''; first = 'Auto'; last = 'Three'; userName = "e2e.simp.auto3$mail" }))
    $autoValidate = Invoke-Upload 'ValidateStaffImport' 'staff.xlsx' $autoFile $token
    $autoCommit = Invoke-Upload 'CommitStaffImport' 'staff.xlsx' $autoFile $token @{ DefaultPassword = $defaultPass; ConfirmPassword = $defaultPass }
    $autoCodes = @(Invoke-Sql "SELECT s.Code FROM Diocese.Staff AS s INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId WHERE s.DioceseId = $dioceseId AND u.Email LIKE N'e2e.simp.auto%' AND s.IsDeleted = 0 ORDER BY s.UserId")
    $expected = @(1, 2, 3 | ForEach-Object { "E2ESIMP$($startNumber + $_)" })
    Add-Case 'SI-21' 'Automatic codes: the Staff Id column is ignored and the codes follow the prefix in row order' "201 and codes $($expected -join ', ')" "settings $($auto.Status), $($autoValidate.Data.errorRows) errors, $($autoCommit.Status), codes $($autoCodes -join ', ')" ($auto.Status -eq 200 -and $autoValidate.Data.errorRows -eq 0 -and $autoCommit.Status -eq 201 -and ($autoCodes -join ',') -eq ($expected -join ','))
    #endregion

    #region Rights are enforced on the server
    Invoke-Sql "UPDATE Diocese.ModuleRight SET AccessRight = 2 WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = 17" | Out-Null
    $roTemplate = Invoke-WebRequest -Uri "$BaseUrl/api/v1/StaffImport/GetStaffTemplate" -Headers @{ Authorization = "Bearer $token" } -UseBasicParsing
    $roValidate = Invoke-Upload 'ValidateStaffImport' 'staff.xlsx' $good $token
    $roCommit = Invoke-Upload 'CommitStaffImport' 'staff.xlsx' $good $token @{ DefaultPassword = $defaultPass; ConfirmPassword = $defaultPass }
    Add-Case 'SI-22' 'Read Only: the template works, validating and saving are refused' 'template 200, validate 403, commit 403' "$($roTemplate.StatusCode) $($roValidate.Status) $($roCommit.Status)" ($roTemplate.StatusCode -eq 200 -and $roValidate.Status -eq 403 -and $roCommit.Status -eq 403)
    Invoke-Sql "UPDATE Diocese.ModuleRight SET AccessRight = 0 WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = 17" | Out-Null
    try { $denyTemplate = (Invoke-WebRequest -Uri "$BaseUrl/api/v1/StaffImport/GetStaffTemplate" -Headers @{ Authorization = "Bearer $token" } -UseBasicParsing).StatusCode } catch { $denyTemplate = [int]$_.Exception.Response.StatusCode }
    Add-Case 'SI-23' 'Deny: even the template is refused' '403' "$denyTemplate" ($denyTemplate -eq 403)
    #endregion
}
finally
{
    #region Clean up
    if ($dioceseId)
    {
        Invoke-Sql "UPDATE dbo.UserDetails SET CreatedBy = NULL, UpdatedBy = NULL WHERE DioceseId = $dioceseId AND Email LIKE N'e2e.simp.%$mail'" | Out-Null
        Invoke-Sql "DELETE FROM Diocese.Staff WHERE DioceseId = $dioceseId AND UserId IN (SELECT Id FROM dbo.UserDetails WHERE DioceseId = $dioceseId AND Email LIKE N'e2e.simp.%$mail')" | Out-Null
        Invoke-Sql "DELETE FROM Diocese.Person WHERE DioceseId = $dioceseId AND UserId IN (SELECT Id FROM dbo.UserDetails WHERE DioceseId = $dioceseId AND Email LIKE N'e2e.simp.%$mail')" | Out-Null
        Invoke-Sql "DELETE FROM dbo.UserRole WHERE UserId IN (SELECT Id FROM dbo.UserDetails WHERE DioceseId = $dioceseId AND Email LIKE N'e2e.simp.%$mail')" | Out-Null
        Invoke-Sql "DELETE FROM dbo.UserDetails WHERE DioceseId = $dioceseId AND Email LIKE N'e2e.simp.%$mail'" | Out-Null
        Invoke-Sql "DELETE FROM dbo.Parish WHERE DioceseId = $dioceseId AND MainParishId IS NOT NULL AND Name = N'E2E SImp Mission'" | Out-Null
        Invoke-Sql "DELETE FROM dbo.Parish WHERE DioceseId = $dioceseId AND Name = N'E2E SImp Parish'" | Out-Null
        Invoke-Sql "DELETE FROM dbo.Role WHERE DioceseId = $dioceseId AND Name = N'E2E SImp Role'" | Out-Null
        if ($null -ne $rightBefore -and "$rightBefore" -ne '') { Invoke-Sql "UPDATE Diocese.ModuleRight SET AccessRight = $rightBefore WHERE DioceseId = $dioceseId AND RoleId = $roleId AND FeatureId = 17" | Out-Null }
        if ($settingBefore)
        {
            $p = "$settingBefore".Split('|')
            $prefixes = 1..4 | ForEach-Object { if ($p[$_]) { "N'$($p[$_])'" } else { 'NULL' } }
            Invoke-Sql "UPDATE Diocese.DioceseSetting SET IsAutoCode = $($p[0]), VicariatePrefix = $($prefixes[0]), ParishPrefix = $($prefixes[1]), MissionParishPrefix = $($prefixes[2]), StaffPrefix = $($prefixes[3]) WHERE DioceseId = $dioceseId" | Out-Null
        }
        else { Invoke-Sql "DELETE FROM Diocese.DioceseSetting WHERE DioceseId = $dioceseId" | Out-Null }
        if ($counterBefore) { Invoke-Sql "UPDATE Diocese.CodeCounter SET LastNumber = $counterBefore WHERE DioceseId = $dioceseId AND CodeKind = 4" | Out-Null }
        else { Invoke-Sql "DELETE FROM Diocese.CodeCounter WHERE DioceseId = $dioceseId AND CodeKind = 4" | Out-Null }
    }
    #endregion
}

$results | Select-Object Id, Status, Case, @{ n = 'Actual'; e = { $a = [string]$_.Actual; if ($a.Length -gt 80) { $a.Substring(0, 80) + '...' } else { $a } } } | Format-Table -AutoSize | Out-String -Width 250 | Write-Host
$failed = @($results | Where-Object { $_.Status -ne 'Pass' })
Write-Host "Cases: $($results.Count), passed: $($results.Count - $failed.Count), failed: $($failed.Count)"
foreach ($f in $failed) { Write-Host ("FAIL $($f.Id): expected [$($f.Expected)] actual [$($f.Actual)]") }
if ($failed.Count -gt 0) { exit 1 }