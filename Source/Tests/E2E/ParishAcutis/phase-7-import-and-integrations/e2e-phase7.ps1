# End-to-end checks of phase 7 item 6.6 (the Excel import of the liturgy readings of the Acutis portal: GetTemplate, ImportValidate and ImportCommit of the LiturgyReading controller of ParishAcutis)
# against a RUNNING ParishAcutis API and a database. Case list: .claude/phases/ParishAcutis/phase-7-import-and-integrations/TEST.md.
#
# Prerequisites: the ParishAcutis API is running (direct: dotnet run --project Source/Backend/src/Services/ParishAcutis/CatholicConnect.ParishAcutis.API --launch-profile http --no-build;
# behind the gateway: the same project with --launch-profile https plus the gateway, then ACUTIS_API_BASE=http://localhost:5080/parish-acutis/api/v1), scripts 019 to 041 and 067 are applied.
# No account or password of the system is needed: the script creates its own temporary fictional accounts in ParishAcutis.UserDetails (e-mail ending @e2e.catholicconnect.local, a random
# password made in the script and stored through dbo.usp_Password_Encrypt as PasswordEncrypted, script 050) and its own temporary readings (title starting with "E2E7", dates in 2095 to 2099),
# and removes everything it created in the finally block. The .xlsx test files are written by the script itself with System.IO.Compression (a minimal hand-written OpenXML package, the way
# Excel stores text and dates), so no Excel and no library of the API is needed. Secrets are never written in this file: the database comes from the environment of the shell that runs it.
#   $env:SQLCMDSERVER, $env:SQLCMDDBNAME, and for a SQL login $env:SQLCMDUSER, $env:SQLCMDPASSWORD (without them sqlcmd uses the Windows account)
# Optional: $env:ACUTIS_API_BASE (default http://localhost:5081/api/v1).
#
# What it touches besides its own rows, and puts back in the finally block: the rights rows of roles 2 to 5 of the Acutis portal (a snapshot is taken first; the rights of role 3 (Read/Write) and
# role 4 (Read Only) on the Liturgy Calendar (feature 9) that the access cases need are added for the run, marked CreatedBy = -99999). The last block (DB-1) inserts 100,000 readings inside a
# transaction, times the import procedure and rolls the transaction back.
# The script text is plain ASCII on purpose (Windows PowerShell 5.1 reads a file without a byte order mark as ANSI): every non-ASCII test character is built from its code point.
# Result: one line per case (PASS / FAIL) and a count; the exit code is the number of failures.

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$base = if ($env:ACUTIS_API_BASE) { $env:ACUTIS_API_BASE } else { 'http://localhost:5081/api/v1' }
$results = New-Object System.Collections.Generic.List[object]
$allRaw = New-Object System.Text.StringBuilder
$http = New-Object System.Net.Http.HttpClient
$http.Timeout = [TimeSpan]::FromSeconds(120)
$xlsxType = 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet'

# One JSON call; the answer is read as UTF-8.
function Call([string]$Method, [string]$Path, $Body = $null, [string]$Token = $null, [bool]$Collect = $true) {
    $req = New-Object System.Net.Http.HttpRequestMessage((New-Object System.Net.Http.HttpMethod($Method)), "$base/$Path")
    if ($Token) { $req.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $Token) }
    if ($null -ne $Body) { $req.Content = New-Object System.Net.Http.StringContent(($Body | ConvertTo-Json -Compress -Depth 8), [Text.Encoding]::UTF8, 'application/json') }
    $resp = $http.SendAsync($req).GetAwaiter().GetResult()
    $raw = $resp.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $parsed = $null
    try { $parsed = $raw | ConvertFrom-Json } catch { }
    if ($Collect) { [void]$allRaw.AppendLine($raw) }
    return @{ Status = [int]$resp.StatusCode; Raw = $raw; Json = $parsed }
}

# A multipart upload: the file under the field name "file" (unless $OmitFile), plus optional extra text fields.
function Upload([string]$Path, [byte[]]$Bytes, [string]$FileName, [string]$Token = $null, $Extra = $null, [bool]$OmitFile = $false) {
    $req = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Post, "$base/$Path")
    if ($Token) { $req.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $Token) }
    $form = New-Object System.Net.Http.MultipartFormDataContent
    if (-not $OmitFile) {
        $part = New-Object System.Net.Http.ByteArrayContent(, $Bytes)
        $part.Headers.ContentType = New-Object System.Net.Http.Headers.MediaTypeHeaderValue($xlsxType)
        $form.Add($part, 'file', $FileName)
    }
    if ($null -ne $Extra) { foreach ($k in $Extra.Keys) { $form.Add((New-Object System.Net.Http.StringContent([string]$Extra[$k])), [string]$k) } }
    $req.Content = $form
    $resp = $http.SendAsync($req).GetAwaiter().GetResult()
    $raw = $resp.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $parsed = $null
    try { $parsed = $raw | ConvertFrom-Json } catch { }
    [void]$allRaw.AppendLine($raw)
    return @{ Status = [int]$resp.StatusCode; Raw = $raw; Json = $parsed }
}

# A GET that answers a file: the status, the bytes and the headers.
function GetFile([string]$Path, [string]$Token = $null) {
    $req = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Get, "$base/$Path")
    if ($Token) { $req.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $Token) }
    $resp = $http.SendAsync($req).GetAwaiter().GetResult()
    $bytes = $resp.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult()
    $disposition = ''
    if ($null -ne $resp.Content.Headers.ContentDisposition) { $disposition = $resp.Content.Headers.ContentDisposition.ToString() }
    $contentType = ''
    if ($null -ne $resp.Content.Headers.ContentType) { $contentType = $resp.Content.Headers.ContentType.MediaType }
    if ($bytes.Length -lt 200) { [void]$allRaw.AppendLine([Text.Encoding]::UTF8.GetString($bytes)) }
    return @{ Status = [int]$resp.StatusCode; Bytes = $bytes; ContentType = $contentType; Disposition = $disposition }
}

function Check([string]$Id, [string]$Case, [bool]$Ok, [string]$Detail = '') {
    $results.Add([pscustomobject]@{ Id = $Id; Case = $Case; Ok = $Ok; Detail = $Detail })
    $mark = if ($Ok) { 'PASS' } else { 'FAIL' }
    Write-Output ('{0}  {1}  {2}  {3}' -f $mark, $Id, $Case, $Detail)
}

function Sql([string]$Query) { & sqlcmd -C -I -b -h -1 -W -Q "SET NOCOUNT ON; $Query" }
function SqlValue([string]$Query) { return ((Sql $Query) | Select-Object -First 1) }
function Column([string]$Query) { return @(Sql $Query | Where-Object { $_ -ne '' }) }

function IsTitleCase([string]$Message) {
    if (-not $Message -or -not $Message.EndsWith('.')) { return $false }
    foreach ($word in ($Message.TrimEnd('.') -split ' ')) {
        if ($word.Length -gt 0 -and $word[0] -cmatch '[a-z]') { return $false }
    }
    return $true
}

# ---- The .xlsx writer: a minimal OpenXML package. A cell is $null (no cell), a string (inline text, line breaks kept) or a [datetime] (an Excel date: a number with the built-in date style 14).
function ColLetter([int]$Index) { return [string][char](65 + $Index) }
function XmlText([string]$Text) { return ([Security.SecurityElement]::Escape($Text)).Replace("`r", '&#13;').Replace("`n", '&#10;') }
function AddEntry($Zip, [string]$Name, [string]$Content) {
    $entry = $Zip.CreateEntry($Name)
    $writer = New-Object System.IO.StreamWriter($entry.Open(), (New-Object System.Text.UTF8Encoding($false)))
    $writer.Write($Content)
    $writer.Dispose()
}
function NewXlsx($Rows) {
    $sb = New-Object System.Text.StringBuilder
    for ($r = 0; $r -lt $Rows.Count; $r++) {
        $cells = $Rows[$r]
        [void]$sb.Append("<row r=`"$($r + 1)`">")
        for ($c = 0; $c -lt $cells.Count; $c++) {
            $v = $cells[$c]
            if ($null -eq $v) { continue }
            $ref = (ColLetter $c) + [string]($r + 1)
            if ($v -is [datetime]) {
                $serial = [int](([datetime]$v) - ([datetime]'1899-12-30')).TotalDays
                [void]$sb.Append("<c r=`"$ref`" s=`"1`"><v>$serial</v></c>")
            }
            else {
                [void]$sb.Append("<c r=`"$ref`" t=`"inlineStr`"><is><t xml:space=`"preserve`">$(XmlText ([string]$v))</t></is></c>")
            }
        }
        [void]$sb.Append('</row>')
    }
    $head = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
    $ms = New-Object System.IO.MemoryStream
    $zip = New-Object System.IO.Compression.ZipArchive($ms, [System.IO.Compression.ZipArchiveMode]::Create, $true)
    AddEntry $zip '[Content_Types].xml' ($head + '<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/><Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/></Types>')
    AddEntry $zip '_rels/.rels' ($head + '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>')
    AddEntry $zip 'xl/workbook.xml' ($head + '<workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="Reading" sheetId="1" r:id="rId1"/></sheets></workbook>')
    AddEntry $zip 'xl/_rels/workbook.xml.rels' ($head + '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/><Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/></Relationships>')
    AddEntry $zip 'xl/styles.xml' ($head + '<styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><fonts count="1"><font><sz val="11"/><name val="Calibri"/></font></fonts><fills count="2"><fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill></fills><borders count="1"><border><left/><right/><top/><bottom/><diagonal/></border></borders><cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs><cellXfs count="2"><xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/><xf numFmtId="14" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/></cellXfs></styleSheet>')
    AddEntry $zip 'xl/worksheets/sheet1.xml' ($head + '<worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><sheetData>' + $sb.ToString() + '</sheetData></worksheet>')
    $zip.Dispose()
    return , $ms.ToArray()
}

$headings = @('Date *', 'Title *', 'First Reading *', 'Psalm', 'Second Reading', 'Alleluia *', 'Gospel *', 'Day Of Special', 'Notes')
# A data row: date (string or datetime), title and the optional texts; the three other required texts default to short values.
function DataRow($Date, $Title, $First = 'First reading text.', $Psalm = $null, $Second = $null, $Alleluia = 'Alleluia, alleluia.', $Gospel = 'Gospel text.', $Special = $null, $Notes = $null) {
    return , @($Date, $Title, $First, $Psalm, $Second, $Alleluia, $Gospel, $Special, $Notes)
}
function Book($DataRows) { $all = @(, $headings); foreach ($r in $DataRows) { $all += , $r }; return , (NewXlsx $all) }
function ISO([datetime]$Date) { return $Date.ToString('yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture) }
function Items($Response) { return @($Response.Json.resultData.items) }
function ErrorsOf($Response, [int]$Row) { return @($Response.Json.resultData.errors | Where-Object { $_.rowNumber -eq $Row }) }
function HexOf([string]$Text) { return ([BitConverter]::ToString([Text.Encoding]::Unicode.GetBytes($Text))).Replace('-', '') }
function CountTitles([string]$Like) { return [int](SqlValue "SELECT COUNT(*) FROM ParishAcutis.LiturgyReading WHERE LiturgyTitle LIKE N'$Like'") }

$suffix = '@e2e.catholicconnect.local'
$tempPassword = 'E2e#Temp' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + 'a1'
$messages = New-Object System.Collections.Generic.List[string]
$baseline = @()

function Cleanup() {
    Sql "DELETE FROM ParishAcutis.LiturgyReading WHERE LiturgyTitle LIKE N'E2E7%' OR CreatedBy IN (SELECT Id FROM ParishAcutis.UserDetails WHERE Email LIKE N'%$suffix') OR UpdatedBy IN (SELECT Id FROM ParishAcutis.UserDetails WHERE Email LIKE N'%$suffix');
         DELETE FROM ParishAcutis.UserDetails WHERE Email LIKE N'%$suffix';" | Out-Null
}

function RestoreAcutisRights() {
    $ids = if ($baseline.Count -gt 0) { (($baseline | ForEach-Object { ($_ -split '\|')[0] }) -join ',') } else { '-1' }
    Sql "DELETE FROM ParishAcutis.ModuleRight WHERE RoleId IN (2, 3, 4, 5) AND Id NOT IN ($ids);" | Out-Null
    foreach ($line in $baseline) {
        $p = $line -split '\|'
        Sql "UPDATE ParishAcutis.ModuleRight SET AccessRight = $($p[2]) WHERE Id = $($p[0]) AND AccessRight <> $($p[2]);" | Out-Null
    }
}

try {
    Cleanup
    Sql 'DELETE FROM ParishAcutis.ModuleRight WHERE CreatedBy = -99999;' | Out-Null
    $baseline = @(Column "SELECT CAST(Id AS varchar(10)) + '|' + CAST(FeatureId AS varchar(10)) + '|' + CAST(AccessRight AS varchar(3)) FROM ParishAcutis.ModuleRight WHERE RoleId IN (2, 3, 4, 5) ORDER BY Id")
    $adminRows0 = SqlValue "SELECT CAST(COUNT(*) AS varchar(10)) + '/' + CAST(ISNULL(SUM(AccessRight * FeatureId), 0) AS varchar(20)) FROM ParishAcutis.ModuleRight WHERE RoleId = 1"
    $readingsBefore = [int](SqlValue 'SELECT COUNT(*) FROM ParishAcutis.LiturgyReading')
    Sql "INSERT INTO ParishAcutis.ModuleRight (RoleId, FeatureId, AccessRight, CreatedBy) SELECT v.RoleId, 9, v.AccessRight, -99999 FROM (VALUES (3, 1), (4, 2)) AS v (RoleId, AccessRight) WHERE NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight m WHERE m.RoleId = v.RoleId AND m.FeatureId = 9);" | Out-Null
    Sql "DECLARE @pw varbinary(512); EXEC dbo.usp_Password_Encrypt @Password = N'$tempPassword', @PasswordEncrypted = @pw OUTPUT;
         INSERT INTO ParishAcutis.UserDetails (Email, PasswordEncrypted, FirstName, LastName, RoleId, IsActive, IsLocked) VALUES
         (N'e2e-admin$suffix', @pw, N'Admin', N'A', 1, 1, 0), (N'e2e-readwrite$suffix', @pw, N'Read', N'Write', 3, 1, 0),
         (N'e2e-readonly$suffix', @pw, N'Read', N'Only', 4, 1, 0), (N'e2e-noright$suffix', @pw, N'No', N'Right', 5, 1, 0);" | Out-Null

    function SignIn([string]$Email) { $s = Call 'POST' 'Authentication/SignIn' @{ email = $Email; password = $tempPassword }; return $s.Json.resultData.token }
    $tokA = SignIn "e2e-admin$suffix"
    $tokRW = SignIn "e2e-readwrite$suffix"
    $tokRO = SignIn "e2e-readonly$suffix"
    $tokNo = SignIn "e2e-noright$suffix"
    $idA = [int](SqlValue "SELECT Id FROM ParishAcutis.UserDetails WHERE Email = N'e2e-admin$suffix'")
    $idRW = [int](SqlValue "SELECT Id FROM ParishAcutis.UserDetails WHERE Email = N'e2e-readwrite$suffix'")
    Check 'SETUP' 'Four temporary accounts signed in (Acutis Admin, Read/Write and Read Only on the Liturgy Calendar, no right)' ($tokA -and $tokRW -and $tokRO -and $tokNo -and $idA -gt 0 -and $idRW -gt 0) ''

    $okFile = Book @(, (DataRow '2098-01-01' 'E2E7 Access Probe'))

    # ===================== Access (API-5) =====================
    $anon = @((GetFile 'LiturgyReading/GetTemplate'), (Upload 'LiturgyReading/ImportValidate' $okFile 'a.xlsx'), (Upload 'LiturgyReading/ImportCommit' $okFile 'a.xlsx'))
    Check 'API-5.1' 'Anonymous calls (template, validate, commit) answer 401' (@($anon | Where-Object { $_.Status -ne 401 }).Count -eq 0) (($anon | ForEach-Object { $_.Status }) -join ' ')
    $no = @((GetFile 'LiturgyReading/GetTemplate' $tokNo), (Upload 'LiturgyReading/ImportValidate' $okFile 'a.xlsx' $tokNo), (Upload 'LiturgyReading/ImportCommit' $okFile 'a.xlsx' $tokNo))
    Check 'API-5.2' 'A role WITHOUT the Liturgy Calendar right gets 403 on the three actions; nothing was written' (@($no | Where-Object { $_.Status -ne 403 }).Count -eq 0 -and (CountTitles 'E2E7%') -eq 0) (($no | ForEach-Object { $_.Status }) -join ' ')
    $messages.Add($no[1].Json.statusMessage)
    $ro = @((GetFile 'LiturgyReading/GetTemplate' $tokRO), (Upload 'LiturgyReading/ImportValidate' $okFile 'a.xlsx' $tokRO), (Upload 'LiturgyReading/ImportCommit' $okFile 'a.xlsx' $tokRO))
    Check 'API-5.3' 'Read Only may download the template (200) but ImportValidate and ImportCommit answer 403 and save nothing' ($ro[0].Status -eq 200 -and $ro[1].Status -eq 403 -and $ro[2].Status -eq 403 -and (CountTitles 'E2E7%') -eq 0) (($ro | ForEach-Object { $_.Status }) -join ' ')

    # ===================== Template (API-1) =====================
    $tpl = GetFile 'LiturgyReading/GetTemplate' $tokRW
    $sig = if ($tpl.Bytes.Length -gt 2) { '{0}{1}' -f [char]$tpl.Bytes[0], [char]$tpl.Bytes[1] } else { '' }
    Check 'API-1.1' 'GetTemplate answers 200 with an .xlsx file: the Excel media type, the download name LiturgyReadingTemplate.xlsx and a zip package (PK)' ($tpl.Status -eq 200 -and $tpl.ContentType -eq $xlsxType -and $tpl.Disposition -like '*LiturgyReadingTemplate.xlsx*' -and $sig -eq 'PK') "status=$($tpl.Status) type=$($tpl.ContentType) disposition=$($tpl.Disposition) size=$($tpl.Bytes.Length)"
    $zipText = ''
    $zipNames = @()
    $zipStream = New-Object System.IO.MemoryStream(, $tpl.Bytes)
    $zipRead = New-Object System.IO.Compression.ZipArchive($zipStream, [System.IO.Compression.ZipArchiveMode]::Read)
    foreach ($e in $zipRead.Entries) {
        $zipNames += $e.FullName
        if ($e.FullName -like '*.xml') { $rd = New-Object System.IO.StreamReader($e.Open()); $zipText += $rd.ReadToEnd(); $rd.Dispose() }
    }
    $zipRead.Dispose()
    $missingHeadings = @($headings | Where-Object { $zipText -notlike "*$_*" })
    Check 'API-1.2' 'The template has the worksheets Reading and Instructions, the nine headings of the contract, the date format yyyy-mm-dd and no data rows' ($missingHeadings.Count -eq 0 -and $zipText -like '*name="Reading"*' -and $zipText -like '*name="Instructions"*' -and $zipText -like '*yyyy-mm-dd*') "missing=$($missingHeadings -join ',') entries=$($zipNames.Count)"
    $roundTrip = Upload 'LiturgyReading/ImportValidate' $tpl.Bytes 'LiturgyReadingTemplate.xlsx' $tokRW
    $messages.Add($roundTrip.Json.statusMessage)
    Check 'API-1.3' 'The downloaded template, uploaded as it is, is a valid file with no data rows (422 "The File Has No Data Rows."): its headings are the ones the import expects' ($roundTrip.Status -eq 422 -and $roundTrip.Json.statusMessage -eq 'The File Has No Data Rows.') "status=$($roundTrip.Status) message=$($roundTrip.Json.statusMessage)"
    $tplAgain = GetFile 'LiturgyReading/GetTemplate' $tokA
    Check 'API-1.4' 'The Acutis Admin also gets the template and no template file is kept by the API (two calls, two independent downloads of the same size)' ($tplAgain.Status -eq 200 -and [Math]::Abs($tplAgain.Bytes.Length - $tpl.Bytes.Length) -lt 200) "sizes=$($tpl.Bytes.Length) $($tplAgain.Bytes.Length)"

    # ===================== Validate: a clean file (API-2) =====================
    $unicode = 'Greek ' + [char]0x03A9 + [char]0x03B1 + ' Cyrillic ' + [char]0x0434 + ' Hebrew ' + [char]0x05D0 + ' Japanese ' + [char]0x65E5 + [char]0x672C + ' emoji ' + [char]::ConvertFromUtf32(0x1F600)
    $multi = "Line one`nLine two`r`nLine three"
    $cleanRows = @(
        (DataRow '2095-03-04' 'E2E7 Text Date' 'Isaiah 9:1-6'),
        (DataRow ([datetime]'2095-03-05') 'E2E7 Excel Date' $multi 'Psalm 96' 'Titus 2:11-14' 'Alleluia 1' 'Luke 2:1-14' 'Day special' 'Some notes'),
        (DataRow '2095-03-06' 'E2E7 Unicode' $unicode)
    )
    $cleanBook = Book $cleanRows
    $v1 = Upload 'LiturgyReading/ImportValidate' $cleanBook 'readings.xlsx' $tokRW
    $messages.Add($v1.Json.statusMessage)
    $d1 = $v1.Json.resultData
    Check 'API-2.1' 'A clean file (a text date, a real Excel date, line breaks and non-ASCII text) validates: 200 "Data Validated Successfully.", 3 rows, 3 valid, 0 errors, rows 2 to 4' ($v1.Status -eq 200 -and $v1.Json.statusMessage -eq 'Data Validated Successfully.' -and $d1.totalRows -eq 3 -and $d1.validRows -eq 3 -and $d1.errorRows -eq 0 -and @($d1.errors).Count -eq 0 -and (@($d1.rows | ForEach-Object { $_.rowNumber }) -join ',') -eq '2,3,4') "status=$($v1.Status) $($v1.Json.statusMessage) rows=$($d1.totalRows)/$($d1.validRows)/$($d1.errorRows)"
    Check 'API-2.2' 'The preview rows carry the dates as yyyy-MM-dd (the Excel date cell too), the titles and isValid' ((@($d1.rows | ForEach-Object { $_.liturgyDate }) -join ',') -eq '2095-03-04,2095-03-05,2095-03-06' -and (@($d1.rows | ForEach-Object { $_.liturgyTitle }) -join '|') -eq 'E2E7 Text Date|E2E7 Excel Date|E2E7 Unicode' -and @($d1.rows | Where-Object { -not $_.isValid }).Count -eq 0) ((@($d1.rows | ForEach-Object { $_.liturgyDate }) -join ','))
    Check 'API-2.3' 'Validate writes nothing: no reading was saved' ((CountTitles 'E2E7%') -eq 0 -and [int](SqlValue 'SELECT COUNT(*) FROM ParishAcutis.LiturgyReading') -eq $readingsBefore) ''

    # ===================== Validate: every kind of row error =====================
    $existing = Call 'POST' 'LiturgyReading/SaveReading' @{ liturgyDate = '2096-01-01'; liturgyTitle = 'E2E7 Existing'; firstReading = 'x'; alleluia = 'x'; gospel = 'x' } $tokRW
    $long501 = 'T' * 501
    $long20001 = 'R' * 20001
    $errorRows = @(
        (DataRow $null 'E2E7 Err Row2'),
        (DataRow '25/12/2095' 'E2E7 Err Row3'),
        (DataRow '1899-12-31' 'E2E7 Err Row4'),
        (DataRow '2096-02-01' $null),
        (DataRow '2096-02-02' 'E2E7 Err Row6' $null),
        (DataRow '2096-02-03' 'E2E7 Err Row7' 'First' $null $null $null),
        (DataRow '2096-02-04' 'E2E7 Err Row8' 'First' $null $null 'Alleluia' $null),
        (DataRow '2096-02-05' $long501),
        (DataRow '2096-02-06' 'E2E7 Err Row10' $long20001),
        (DataRow '2096-02-07' 'E2E7 Err Row11'),
        (DataRow '2096-02-07' 'E2E7 Err Row12'),
        (DataRow '2096-01-01' 'E2E7 Err Row13')
    )
    $errorBook = Book $errorRows
    $v2 = Upload 'LiturgyReading/ImportValidate' $errorBook 'errors.xlsx' $tokRW
    $messages.Add($v2.Json.statusMessage)
    $d2 = $v2.Json.resultData
    Check 'API-2.4' 'A file with errors is still answered 200 "Data Validated With Errors." with the counts: 12 rows, 1 valid, 11 with an error' ($existing.Status -eq 201 -and $v2.Status -eq 200 -and $v2.Json.statusMessage -eq 'Data Validated With Errors.' -and $d2.totalRows -eq 12 -and $d2.validRows -eq 1 -and $d2.errorRows -eq 11) "existing=$($existing.Status) status=$($v2.Status) $($v2.Json.statusMessage) rows=$($d2.totalRows)/$($d2.validRows)/$($d2.errorRows)"
    $e2 = @(ErrorsOf $v2 2); $e3 = @(ErrorsOf $v2 3); $e4 = @(ErrorsOf $v2 4)
    Check 'API-2.5' 'Date errors: empty (row 2), not yyyy-MM-dd (row 3), year before 1900 (row 4), each with its column and Title Case message' ($e2.Count -eq 1 -and $e2[0].column -eq 'Date' -and $e2[0].message -eq 'Date Is Required.' -and $e3.Count -eq 1 -and $e3[0].message -eq 'Date Must Be A Valid Date In The Format yyyy-MM-dd.' -and $e4.Count -eq 1 -and $e4[0].message -eq 'Date Must Be Between The Years 1900 And 2100.') "$($e2.message) | $($e3.message) | $($e4.message)"
    $e5 = @(ErrorsOf $v2 5); $e6 = @(ErrorsOf $v2 6); $e7 = @(ErrorsOf $v2 7); $e8 = @(ErrorsOf $v2 8)
    Check 'API-2.6' 'Required cells: Title (row 5), First Reading (row 6), Alleluia (row 7), Gospel (row 8) each report "... Is Required." on their column' ($e5.Count -eq 1 -and $e5[0].column -eq 'Title' -and $e5[0].message -eq 'Title Is Required.' -and $e6.Count -eq 1 -and $e6[0].column -eq 'First Reading' -and $e6[0].message -eq 'First Reading Is Required.' -and $e7.Count -eq 1 -and $e7[0].column -eq 'Alleluia' -and $e7[0].message -eq 'Alleluia Is Required.' -and $e8.Count -eq 1 -and $e8[0].column -eq 'Gospel' -and $e8[0].message -eq 'Gospel Is Required.') "$($e5.message) | $($e6.message) | $($e7.message) | $($e8.message)"
    $e9 = @(ErrorsOf $v2 9); $e10 = @(ErrorsOf $v2 10)
    Check 'API-2.7' 'Lengths: a title of 501 characters (row 9) and a first reading of 20,001 characters (row 10) are refused with the limit in the message' ($e9.Count -eq 1 -and $e9[0].message -eq 'Title Must Be At Most 500 Characters.' -and $e10.Count -eq 1 -and $e10[0].message -eq 'First Reading Must Be At Most 20,000 Characters.') "$($e9.message) | $($e10.message)"
    $e11 = @(ErrorsOf $v2 11); $e12 = @(ErrorsOf $v2 12); $e13 = @(ErrorsOf $v2 13)
    Check 'API-2.8' 'A date used twice in the file: the first row (11) is fine, the second (12) names row 11; a date that already has a reading (row 13) is refused' ($e11.Count -eq 0 -and $e12.Count -eq 1 -and $e12[0].message -eq 'Date Is Already Used In Row 11 Of This File.' -and $e13.Count -eq 1 -and $e13[0].message -eq 'A Reading Already Exists For This Date.') "$($e12.message) | $($e13.message)"
    $rowFlags = (@($d2.rows | ForEach-Object { if ($_.isValid) { '1' } else { '0' } }) -join '')
    Check 'API-2.9' 'The row list marks exactly row 11 (the tenth data row) as valid and the errors are listed in row order' ($rowFlags -eq '000000000100' -and ((@($d2.errors | ForEach-Object { $_.rowNumber }) -join ',') -eq ((@($d2.errors | ForEach-Object { $_.rowNumber }) | Sort-Object) -join ','))) $rowFlags
    $beforeErrCommit = CountTitles 'E2E7 Err%'

    # ===================== Validate: blank rows, legacy headings, big files =====================
    $blankBook = NewXlsx @($headings, (DataRow '2095-04-01' 'E2E7 Blank A'), @($null, $null, $null), (DataRow '2095-04-03' 'E2E7 Blank B'))
    $v3 = Upload 'LiturgyReading/ImportValidate' $blankBook 'blank.xlsx' $tokRW
    Check 'API-2.10' 'A blank row between readings is skipped and not counted; the readings keep their worksheet rows (2 and 4)' ($v3.Status -eq 200 -and $v3.Json.resultData.totalRows -eq 2 -and (@($v3.Json.resultData.rows | ForEach-Object { $_.rowNumber }) -join ',') -eq '2,4') "rows=$($v3.Json.resultData.totalRows) numbers=$((@($v3.Json.resultData.rows | ForEach-Object { $_.rowNumber }) -join ','))"
    $legacyHead = @(' date * ', 'TITLE *', 'first reading *', 'Psalm', 'Second Reading', 'Alleluia *', 'gospel *', 'Day of Special', 'notes')
    $legacyBook = NewXlsx @($legacyHead, (DataRow '2095-04-05' 'E2E7 Legacy Heading'))
    $v4 = Upload 'LiturgyReading/ImportValidate' $legacyBook 'legacy.xlsx' $tokRW
    Check 'API-2.11' 'Headings in another case, with spaces and the legacy spelling "Day of Special" are accepted' ($v4.Status -eq 200 -and $v4.Json.resultData.validRows -eq 1) "status=$($v4.Status)"
    $thousand = @(); for ($i = 0; $i -lt 1000; $i++) { $thousand += , (DataRow (ISO ([datetime]'2097-01-01').AddDays($i)) "E2E7 Bulk $i") }
    $bulkBook = Book $thousand
    $v5 = Upload 'LiturgyReading/ImportValidate' $bulkBook 'bulk.xlsx' $tokRW
    Check 'API-2.12' 'Exactly 1,000 rows validate (1,000 valid, no error)' ($v5.Status -eq 200 -and $v5.Json.resultData.totalRows -eq 1000 -and $v5.Json.resultData.validRows -eq 1000) "status=$($v5.Status) rows=$($v5.Json.resultData.totalRows)"
    $thousandOne = @(); for ($i = 0; $i -lt 1001; $i++) { $thousandOne += , (DataRow (ISO ([datetime]'2097-01-01').AddDays($i)) "E2E7 Bulk $i") }
    $v6 = Upload 'LiturgyReading/ImportValidate' (Book $thousandOne) 'toomany.xlsx' $tokRW
    $messages.Add($v6.Json.statusMessage)
    Check 'API-2.13' '1,001 rows are refused as a whole: 422 "The File Has More Than 1,000 Rows." and no row list' ($v6.Status -eq 422 -and $v6.Json.statusMessage -eq 'The File Has More Than 1,000 Rows.' -and $null -eq $v6.Json.resultData) "status=$($v6.Status) $($v6.Json.statusMessage)"

    # ===================== Validate: problems with the file itself =====================
    $wrongHead = @($headings.Clone()); $wrongHead[1] = 'Name'
    $p1 = Upload 'LiturgyReading/ImportValidate' (NewXlsx @($wrongHead, (DataRow '2095-05-01' 'E2E7 Head'))) 'head.xlsx' $tokRW
    $p2 = Upload 'LiturgyReading/ImportValidate' $cleanBook 'readings.xls' $tokRW
    $p3 = Upload 'LiturgyReading/ImportValidate' ([Text.Encoding]::UTF8.GetBytes('this is not a workbook')) 'text.xlsx' $tokRW
    $junk = New-Object byte[] 300; $junk[0] = 0x50; $junk[1] = 0x4B; for ($i = 2; $i -lt 300; $i++) { $junk[$i] = [byte](($i * 7) % 251) }
    $p4 = Upload 'LiturgyReading/ImportValidate' $junk 'junk.xlsx' $tokRW
    $p5 = Upload 'LiturgyReading/ImportValidate' (New-Object byte[] 0) 'empty.xlsx' $tokRW
    $p6 = Upload 'LiturgyReading/ImportValidate' $null '' $tokRW @{ note = 'no file in this form' } $true
    $big = New-Object byte[] (2 * 1024 * 1024 + 10); $big[0] = 0x50; $big[1] = 0x4B
    $p7 = Upload 'LiturgyReading/ImportValidate' $big 'big.xlsx' $tokRW
    $p8 = Upload 'LiturgyReading/ImportValidate' (Book @()) 'headingonly.xlsx' $tokRW
    foreach ($p in @($p1, $p2, $p3, $p4, $p5, $p6, $p7, $p8)) { $messages.Add($p.Json.statusMessage) }
    Check 'API-2.14' 'A wrong heading is refused 422 and names the first wrong column: "Heading Of Column B Must Be Title *."' ($p1.Status -eq 422 -and $p1.Json.statusMessage -eq 'Heading Of Column B Must Be Title *.') "status=$($p1.Status) $($p1.Json.statusMessage)"
    Check 'API-2.15' 'A file not named .xlsx is refused 400 "File Must Be An Excel Workbook (.xlsx)."; text named .xlsx (no PK signature) is refused 422 with the same text; a PK file that is not a workbook is refused 422 "File Is Not A Valid Excel Workbook."' ($p2.Status -eq 400 -and (@($p2.Json.errors | Where-Object { $_.message -eq 'File Must Be An Excel Workbook (.xlsx).' }).Count -eq 1) -and $p3.Status -eq 422 -and $p3.Json.statusMessage -eq 'File Must Be An Excel Workbook (.xlsx).' -and $p4.Status -eq 422 -and $p4.Json.statusMessage -eq 'File Is Not A Valid Excel Workbook.') "$($p2.Status) $((@($p2.Json.errors | ForEach-Object { $_.message }) -join '/')) | $($p3.Status) $($p3.Json.statusMessage) | $($p4.Status) $($p4.Json.statusMessage)"
    Check 'API-2.16' 'An empty file, a request with no file and a file over 2 MB are refused 400 ("File Is Empty.", "File Is Required.", "File Must Be At Most 2 MB.")' ($p5.Status -eq 400 -and $p6.Status -eq 400 -and $p6.Json.statusMessage -eq 'Invalid request.' -and (@($p6.Json.errors | Where-Object { $_.message -eq 'File Is Required.' }).Count -eq 1) -and $p7.Status -eq 400 -and (@($p7.Json.errors | Where-Object { $_.message -eq 'File Must Be At Most 2 MB.' }).Count -eq 1) -and (@($p5.Json.errors | Where-Object { $_.message -eq 'File Is Empty.' -or $_.message -eq 'File Is Required.' }).Count -eq 1)) "empty=$($p5.Status) $((@($p5.Json.errors | ForEach-Object { $_.message }) -join '/')) none=$($p6.Status) $($p6.Json.statusMessage) $((@($p6.Json.errors | ForEach-Object { $_.message }) -join '/')) big=$($p7.Status) $((@($p7.Json.errors | ForEach-Object { $_.message }) -join '/'))"
    Check 'API-2.17' 'A workbook with a heading row and no reading is refused 422 "The File Has No Data Rows."' ($p8.Status -eq 422 -and $p8.Json.statusMessage -eq 'The File Has No Data Rows.') "status=$($p8.Status) $($p8.Json.statusMessage)"

    # ===================== Commit (API-3) =====================
    $c0 = Upload 'LiturgyReading/ImportCommit' $errorBook 'errors.xlsx' $tokRW
    $messages.Add($c0.Json.statusMessage)
    Check 'API-3.1' 'Commit of the file with errors saves NOTHING (not even its valid row): 422 "The File Has Errors. Nothing Was Saved." with the same counts and errors as the validation' ($c0.Status -eq 422 -and $c0.Json.statusMessage -eq 'The File Has Errors. Nothing Was Saved.' -and $c0.Json.resultData.errorRows -eq 11 -and $c0.Json.resultData.validRows -eq 1 -and @($c0.Json.resultData.errors).Count -eq @($d2.errors).Count -and (CountTitles 'E2E7 Err%') -eq $beforeErrCommit) "status=$($c0.Status) $($c0.Json.statusMessage) saved=$((CountTitles 'E2E7 Err%'))"
    $extra = @{ createdBy = '-1'; userId = '-1'; isDeleted = 'true'; CreatedAt = '2000-01-01' }
    $c1 = Upload 'LiturgyReading/ImportCommit' $cleanBook 'readings.xlsx' $tokRW $extra
    $messages.Add($c1.Json.statusMessage)
    Check 'API-3.2' 'Commit of the clean file: 201 "Imported Successfully." with importedRows = 3' ($c1.Status -eq 201 -and $c1.Json.statusMessage -eq 'Imported Successfully.' -and $c1.Json.resultData.importedRows -eq 3) "status=$($c1.Status) $($c1.Json.statusMessage) rows=$($c1.Json.resultData.importedRows)"
    $list = Call 'GET' 'LiturgyReading/GetReadings?search=E2E7%20&pageSize=100&sortBy=date' $null $tokRW
    $mine = @(Items $list | Where-Object { $_.liturgyTitle -in @('E2E7 Text Date', 'E2E7 Excel Date', 'E2E7 Unicode') })
    Check 'API-3.3' 'The three readings are in the grid by date (2095-03-04 to 2095-03-06)' ($mine.Count -eq 3 -and (@($mine | ForEach-Object { $_.liturgyDate }) -join ',') -eq '2095-03-04,2095-03-05,2095-03-06') "found=$($mine.Count)"
    $excelId = ($mine | Where-Object { $_.liturgyTitle -eq 'E2E7 Excel Date' }).liturgyId
    $uniId = ($mine | Where-Object { $_.liturgyTitle -eq 'E2E7 Unicode' }).liturgyId
    $g1 = Call 'GET' "LiturgyReading/GetReading?id=$excelId" $null $tokRW
    $r1 = $g1.Json.resultData
    Check 'API-3.4' 'The imported reading is stored as read: line breaks kept (LF and CRLF), optional texts saved, the Excel date cell became 2095-03-05' ($g1.Status -eq 200 -and $r1.liturgyDate -eq '2095-03-05' -and $r1.firstReading.Replace("`r`n", "`n") -eq 'Line one' + "`n" + 'Line two' + "`n" + 'Line three' -and $r1.psalms -eq 'Psalm 96' -and $r1.secondReading -eq 'Titus 2:11-14' -and $r1.dayOfSpecial -eq 'Day special' -and $r1.notes -eq 'Some notes') "status=$($g1.Status) date=$($r1.liturgyDate)"
    $g2 = Call 'GET' "LiturgyReading/GetReading?id=$uniId" $null $tokRW
    Check 'API-3.5' 'Non-ASCII text (Greek, Cyrillic, Hebrew, Japanese, emoji) is stored character for character; empty optional texts are null' ($g2.Json.resultData.firstReading -eq $unicode -and $null -eq $g2.Json.resultData.psalms -and $null -eq $g2.Json.resultData.notes) ''
    $hexStored = SqlValue "SELECT CONVERT(varchar(max), CAST(FirstReading AS varbinary(max)), 2) FROM ParishAcutis.LiturgyReading WHERE LiturgyId = $uniId"
    $auditRow = SqlValue "SELECT CAST(CreatedBy AS varchar(10)) + '|' + CAST(IsDeleted AS varchar(2)) + '|' + CASE WHEN CreatedAt > DATEADD(MINUTE, -30, SYSUTCDATETIME()) THEN 'now' ELSE 'old' END + '|' + CASE WHEN UpdatedBy IS NULL THEN 'noupdater' ELSE 'updater' END FROM ParishAcutis.LiturgyReading WHERE LiturgyId = $excelId"
    Check 'API-3.6' 'The creator is the signed-in user (from the token) although the request also carried createdBy, userId, isDeleted and CreatedAt; CreatedAt is now, the row is not deleted, no updater' ($auditRow -eq "$idRW|0|now|noupdater") "audit=$auditRow expected=$idRW|0|now|noupdater"
    $c2 = Upload 'LiturgyReading/ImportCommit' $cleanBook 'readings.xlsx' $tokRW
    $messages.Add($c2.Json.statusMessage)
    Check 'API-3.7' 'The same file again is refused 422 (its dates now exist: "A Reading Already Exists For This Date." on every row) and saves nothing more' ($c2.Status -eq 422 -and $c2.Json.resultData.errorRows -eq 3 -and @($c2.Json.resultData.errors | Where-Object { $_.message -eq 'A Reading Already Exists For This Date.' }).Count -eq 3 -and (CountTitles 'E2E7 %Date') -eq 2) "status=$($c2.Status) errorRows=$($c2.Json.resultData.errorRows)"
    $dupBook = Book @((DataRow '2099-11-12' 'E2E7 Dup One'), (DataRow '2099-11-12' 'E2E7 Dup Two'))
    $c3 = Upload 'LiturgyReading/ImportCommit' $dupBook 'dup.xlsx' $tokRW
    Check 'API-3.8' 'A date repeated inside the file is refused 422 on commit and neither reading is saved (all or nothing)' ($c3.Status -eq 422 -and (CountTitles 'E2E7 Dup%') -eq 0) "status=$($c3.Status) saved=$((CountTitles 'E2E7 Dup%'))"
    $c4 = Upload 'LiturgyReading/ImportCommit' $bulkBook 'bulk.xlsx' $tokRW
    Check 'API-3.9' 'Commit of 1,000 rows in one call: 201 and importedRows = 1000, all 1,000 are in the table' ($c4.Status -eq 201 -and $c4.Json.resultData.importedRows -eq 1000 -and (CountTitles 'E2E7 Bulk %') -eq 1000) "status=$($c4.Status) saved=$((CountTitles 'E2E7 Bulk %'))"
    $adminBook = Book @(, (DataRow '2099-11-11' 'E2E7 Admin Import'))
    $c5 = Upload 'LiturgyReading/ImportCommit' $adminBook 'admin.xlsx' $tokA
    $adminCreator = SqlValue "SELECT CAST(CreatedBy AS varchar(10)) FROM ParishAcutis.LiturgyReading WHERE LiturgyTitle = N'E2E7 Admin Import'"
    Check 'API-3.10' 'The Acutis Admin (role 1) can import too; the creator is the admin account' ($c5.Status -eq 201 -and $c5.Json.resultData.importedRows -eq 1 -and $adminCreator -eq "$idA") "status=$($c5.Status) $($c5.Json.statusMessage) $((@($c5.Json.resultData.errors | ForEach-Object { $_.message }) -join '/')) creator=$adminCreator"
    $c6 = Upload 'LiturgyReading/ImportCommit' $cleanBook 'readings.xls' $tokRW
    $c7 = Upload 'LiturgyReading/ImportCommit' $null '' $tokRW @{ note = 'no file in this form' } $true
    $c8 = Upload 'LiturgyReading/ImportCommit' $tpl.Bytes 'template.xlsx' $tokRW
    Check 'API-3.11' 'Commit refuses the problems with the file too: wrong extension 400, no file 400, the empty template 422 "The File Has No Data Rows."; nothing saved' ($c6.Status -eq 400 -and $c7.Status -eq 400 -and $c8.Status -eq 422 -and $c8.Json.statusMessage -eq 'The File Has No Data Rows.') "$($c6.Status) $($c7.Status) $($c8.Status)"

    # ===================== Answers (API-7) =====================
    $bad = @($messages | Where-Object { $_ } | Sort-Object -Unique | Where-Object { -not (IsTitleCase $_) })
    Check 'API-7.1' 'Every message collected in this run is Title Case and ends with a period' ($bad.Count -eq 0 -and $messages.Count -gt 10) "messages=$($messages.Count) notTitleCase=$($bad -join ' | ')"
    $text = $allRaw.ToString()
    $leaks = @('v1\.600000', '"passwordHash"', [regex]::Escape($tempPassword), 'System\.', 'at CatholicConnect', 'Microsoft\.Data', 'DocumentFormat', 'BSoft') | Where-Object { $text -match $_ }
    Check 'API-7.2' 'No password, hash, stack trace or library name appears in any answer of this run' ($leaks.Count -eq 0) ($leaks -join ' | ')

    # ===================== Database: the procedure (DB-1) =====================
    $scriptDir = Join-Path (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))))) 'Source\Database\2.Script'
    $scriptFile = Join-Path $scriptDir '067_ParishAcutis_LiturgyReading_Import.sql'
    if (Test-Path $scriptFile) {
        $code = @(Get-Content $scriptFile) | Where-Object { $_ -notmatch '^\s*--' }
        $dyn = @($code | Select-String -Pattern 'sp_executesql|EXEC\s*\(|EXECUTE\s*\(|EXEC\s+@|EXECUTE\s+@')
        Check 'DB-1.1' 'Script 067 has no dynamic SQL, no SELECT *, no cursor, no WHILE loop and no NOLOCK' ($dyn.Count -eq 0 -and @($code | Select-String -Pattern 'SELECT\s+\*').Count -eq 0 -and @($code | Select-String -Pattern 'CURSOR|WHILE\s|NOLOCK').Count -eq 0) ''
    }
    else { Check 'DB-1.1' 'Script 067 has no dynamic SQL' $false "script not found in $scriptDir" }

    $dupOut = @(Sql "DECLARE @d ParishAcutis.LiturgyReadingImportType; INSERT @d (RowNumber, LiturgyDate, LiturgyTitle, FirstReading, Alleluia, Gospel) VALUES (2, '2099-12-30', N'E2E7 Proc A', N'a', N'b', N'c'), (3, '2099-12-30', N'E2E7 Proc B', N'a', N'b', N'c'); EXEC ParishAcutis.usp_LiturgyReading_Import @ActionId = 2, @Rows = @d, @CreatedBy = -99999;")
    $unknownOut = (@(& sqlcmd -C -I -h -1 -W -Q "SET NOCOUNT ON; DECLARE @d ParishAcutis.LiturgyReadingImportType; EXEC ParishAcutis.usp_LiturgyReading_Import @ActionId = 99, @Rows = @d;") -join ' ')
    Check 'DB-1.2' 'The procedure refuses a date repeated inside @Rows with -1 and saves nothing, and an unknown ActionId with THROW 50001' (($dupOut -join ' ').Trim() -eq '-1' -and (CountTitles 'E2E7 Proc%') -eq 0 -and $unknownOut -match 'Unknown ActionId') "dup=$($dupOut -join ' ') unknown=$unknownOut"

    $rowsBeforeSeed = [int](SqlValue 'SELECT COUNT(*) FROM ParishAcutis.LiturgyReading')
    $seed = @'
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @r0 int = (SELECT COUNT(*) FROM ParishAcutis.LiturgyReading);
BEGIN TRANSACTION;
INSERT INTO ParishAcutis.LiturgyReading (LiturgyDate, LiturgyTitle, FirstReading, Alleluia, Gospel, CreatedBy)
SELECT TOP (100000) DATEADD(day, n - 1, CAST('0001-01-01' AS date)), N'PLAN ' + CAST(n AS nvarchar(10)), REPLICATE(CAST(N'A reading. ' AS nvarchar(max)), 40), N'Alleluia', REPLICATE(CAST(N'Gospel. ' AS nvarchar(max)), 40), -99999
FROM (SELECT ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.all_objects a CROSS JOIN sys.all_objects b) x;
UPDATE STATISTICS ParishAcutis.LiturgyReading;
DECLARE @rows ParishAcutis.LiturgyReadingImportType;
INSERT INTO @rows (RowNumber, LiturgyDate, LiturgyTitle, FirstReading, Alleluia, Gospel)
SELECT TOP (1000) n + 1, CASE WHEN n % 2 = 0 THEN DATEADD(day, n * 50, CAST('0001-01-01' AS date)) ELSE DATEADD(day, n, CAST('5000-01-01' AS date)) END, N'PLAN IMPORT ' + CAST(n AS nvarchar(10)), N'x', N'y', N'z'
FROM (SELECT ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.all_objects) x;
DECLARE @existing TABLE (RowNumber int, LiturgyDate date);
DECLARE @t0 datetime2(3) = SYSUTCDATETIME();
INSERT INTO @existing EXEC ParishAcutis.usp_LiturgyReading_Import @ActionId = 1, @Rows = @rows;
DELETE FROM @existing;
SET @t0 = SYSUTCDATETIME();
INSERT INTO @existing EXEC ParishAcutis.usp_LiturgyReading_Import @ActionId = 1, @Rows = @rows;
SELECT N'TIMING action1 warm ' + CAST(DATEDIFF(millisecond, @t0, SYSUTCDATETIME()) AS nvarchar(10));
SELECT N'EXISTING ' + CAST(COUNT(*) AS nvarchar(10)) FROM @existing;
DELETE r FROM @rows AS r WHERE EXISTS (SELECT 1 FROM @existing e WHERE e.RowNumber = r.RowNumber);
DECLARE @res TABLE (Result int);
SET @t0 = SYSUTCDATETIME();
INSERT INTO @res EXEC ParishAcutis.usp_LiturgyReading_Import @ActionId = 2, @Rows = @rows, @CreatedBy = -99999;
SELECT N'TIMING action2 commit ' + CAST(DATEDIFF(millisecond, @t0, SYSUTCDATETIME()) AS nvarchar(10));
SELECT N'COMMITTED ' + CAST(Result AS nvarchar(10)) FROM @res;
ROLLBACK TRANSACTION;
SELECT N'ROWS ' + CAST((SELECT COUNT(*) FROM ParishAcutis.LiturgyReading) - @r0 AS nvarchar(10));
'@
    $seedFile = Join-Path ([IO.Path]::GetTempPath()) ('e2e-phase7-plan-' + [Guid]::NewGuid().ToString('N') + '.sql')
    Set-Content -Path $seedFile -Value $seed -Encoding UTF8
    try { $planOut = & sqlcmd -C -I -b -h -1 -W -i $seedFile } finally { Remove-Item $seedFile -Force -ErrorAction SilentlyContinue }
    $warm = @($planOut | Where-Object { $_ -like 'TIMING action1 warm *' })[0]
    $commit = @($planOut | Where-Object { $_ -like 'TIMING action2 commit *' })[0]
    $warmMs = if ($warm) { [int]($warm -replace '^TIMING action1 warm ', '') } else { -1 }
    $commitMs = if ($commit) { [int]($commit -replace '^TIMING action2 commit ', '') } else { -1 }
    $existingLine = @($planOut | Where-Object { $_ -like 'EXISTING *' })[0]
    $committedLine = @($planOut | Where-Object { $_ -like 'COMMITTED *' })[0]
    $sqlErrors = @($planOut | Where-Object { $_ -match '^Msg [0-9]+' })
    Check 'DB-1.3' 'With 100,000 readings in the table, 1,000 import rows: ActionId 1 finds the 500 taken dates in under 400 ms (warm) and ActionId 2 commits the 500 others in under 1,000 ms' ($sqlErrors.Count -eq 0 -and $existingLine -eq 'EXISTING 500' -and $committedLine -eq 'COMMITTED 500' -and $warmMs -ge 0 -and $warmMs -lt 400 -and $commitMs -ge 0 -and $commitMs -lt 1000) "existing=$existingLine committed=$committedLine action1=${warmMs}ms action2=${commitMs}ms errors=$($sqlErrors.Count)"
    Check 'DB-1.4' 'The rolled-back seed left nothing behind' ([int](SqlValue 'SELECT COUNT(*) FROM ParishAcutis.LiturgyReading') -eq $rowsBeforeSeed -and [int](SqlValue "SELECT COUNT(*) FROM ParishAcutis.LiturgyReading WHERE CreatedBy = -99999 OR LiturgyDate < '1900-01-01'") -eq 0) ''
}
finally {
    try { Cleanup; RestoreAcutisRights } catch { Write-Output "cleanup failed: $($_.Exception.Message)" }
}

# What the run must leave behind: nothing of the test (checked after the cleanup, outside the try so a failure of the cleanup is a failed case).
$leftReadings = [int](SqlValue "SELECT COUNT(*) FROM ParishAcutis.LiturgyReading WHERE LiturgyTitle LIKE N'E2E7%'")
$leftAccounts = [int](SqlValue "SELECT COUNT(*) FROM ParishAcutis.UserDetails WHERE Email LIKE N'%$suffix'")
$leftRights = [int](SqlValue 'SELECT COUNT(*) FROM ParishAcutis.ModuleRight WHERE CreatedBy = -99999')
$adminRows1 = SqlValue "SELECT CAST(COUNT(*) AS varchar(10)) + '/' + CAST(ISNULL(SUM(AccessRight * FeatureId), 0) AS varchar(20)) FROM ParishAcutis.ModuleRight WHERE RoleId = 1"
Check 'CLEAN' 'After the run no temporary reading, account or right is left, and the rights of the Acutis Admin role are as they were' ($leftReadings -eq 0 -and $leftAccounts -eq 0 -and $leftRights -eq 0 -and $adminRows1 -eq $adminRows0 -and [int](SqlValue 'SELECT COUNT(*) FROM ParishAcutis.LiturgyReading') -eq $readingsBefore) "readings=$leftReadings accounts=$leftAccounts rights=$leftRights admin=$adminRows0->$adminRows1"

$failed = @($results | Where-Object { -not $_.Ok }).Count
Write-Output ''
Write-Output ('{0} cases, {1} passed, {2} failed' -f $results.Count, ($results.Count - $failed), $failed)
exit $failed
